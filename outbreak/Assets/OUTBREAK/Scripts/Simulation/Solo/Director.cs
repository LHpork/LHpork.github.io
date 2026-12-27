using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    public enum Dread : byte { Calm, Unease, Suspicion, Threat, Hunt, Chase, Relief }

    /// <summary>What the creatures have learned about how this player gets away. It fades.</summary>
    public sealed class Habits
    {
        /// <summary>How often somebody hid in a locker, used a duct, or threw something to be heard, while they were looking.</summary>
        public float lockers, ducts, lures; public readonly Dictionary<int, float> ways = new Dictionary<int, float>();
        public void Fade(float dt, float memory) { float k = (float)Math.Pow(0.5, dt / (200 * memory)); lockers *= k; ducts *= k; lures *= k; foreach (int r in new List<int>(ways.Keys)) if ((ways[r] *= k) < 0.2f) ways.Remove(r); }
        public void Went(int room) { ways.TryGetValue(room, out float v); ways[room] = Math.Min(4, v + 1); }
        public float Way(int room) => ways.TryGetValue(room, out float v) ? v : 0;
    }

    /// <summary>Something the player has changed: a door that stood otherwise, a thing that lies elsewhere.</summary>
    public sealed class Trace { public Vec3 at; public float time; public readonly HashSet<int> known = new HashSet<int>(); }

    /// <summary>
    /// Decides when it gets worse and when it lets go. It watches how long somebody has been in danger and what state they are in; it brings creatures
    /// into the area, always out of sight and never close, and calls them off again. It tells them at most in which part of the building to look.
    /// </summary>
    public sealed class Director
    {
        readonly Solo s; Match m => s.m; public Dread Dread { get; private set; } public float Stress { get; private set; } public readonly Habits habits = new Habits(); public readonly List<Trace> traces = new List<Trace>();
        /// <summary>0 = leave them alone, 1 = as a rule, 2 = no peace.</summary>
        public float pressure = 1; /// <summary>Whether the building makes noises of its own.</summary>
        public bool ambient = true; /// <summary>Asked for in the settings: it lets go sooner and for longer, and the building keeps quieter.</summary>
        public bool gentle; public float Since { get; private set; } public float TimeInDanger { get; private set; } public int Escapes { get; private set; }

        /// <summary>A creature that belongs to a part of the building.</summary>
        public sealed class Role { public Creature kind; public HashSet<int> grounds; public float wait; public Actor actor; public string from; public byte look; /// <summary>Which of its kind it is, and how many of them have come already.</summary>
            public Variant kin; public int came; /// <summary>It does not come back once it has gone.</summary>
            public bool once; public bool Here => actor != null && actor.used && actor.Up; /// <summary>This one plays the part from now on.</summary>
            public void Take(Actor a) { actor = a; } }
        public readonly List<Role> cast = new List<Role>(); public readonly HashSet<int> safe = new HashSet<int>(); readonly List<Actor> leaving = new List<Actor>(); float relief, nudgeIn = 30, scareIn = 14, thinkIn, hidFor, calm, blink; Zone blinked; bool wasHunted; float hunted;

        public Director(Solo s) { this.s = s; }

        // ---- what a mission asks for

        HashSet<int> Rooms(string[] names) { if (names == null || names.Length == 0) return null; var h = new HashSet<int>(); foreach (string n in names) h.Add(s.level.Find(n).id); return h; }
        /// <summary>From now on one of these lives in these rooms. wait: seconds until it comes; from: a spot it comes from, or null.</summary>
        public Role Cast(Creature c, float wait, string from, params string[] rooms) { var r = new Role { kind = c, wait = wait, from = from, grounds = Rooms(rooms) }; cast.Add(r); return r; }
        /// <summary>One that is already there belongs to the area from now on.</summary>
        public Role Adopt(Actor a, params string[] rooms) { var r = new Role { kind = a.creature, actor = a, grounds = Rooms(rooms) }; cast.Add(r); HunterBrain h = s.Brain(a); if (h != null) { h.Grounds = r.grounds; h.passive = false; } return r; }
        /// <summary>Everybody leaves. Those that can be seen walk away first.</summary>
        public void Dismiss(bool atOnce = false) { foreach (Role r in cast) if (r.actor != null && r.actor.used) { if (atOnce) s.Remove(r.actor); else { leaving.Add(r.actor); s.Brain(r.actor)?.Leave(s.me.pose.head, 60); } } cast.Clear(); Stress = 0; }
        /// <summary>Nothing goes in there.</summary>
        public void Safe(params string[] rooms) { safe.Clear(); foreach (string r in rooms) safe.Add(s.level.Find(r).id); }
        public bool Taboo(int room) => room >= 0 && safe.Contains(room);
        public bool Hunted => Dread == Dread.Chase || Dread == Dread.Hunt;

        // ---- what it hears about

        public void Mark(Vec3 at) { foreach (Trace t in traces) if (Vec3.Distance(t.at, at) < 2) { t.at = at; t.time = m.time; t.known.Clear(); return; } if (traces.Count > 24) traces.RemoveAt(0); traces.Add(new Trace { at = at, time = m.time }); }
        public void Fooled() => habits.lures += 1; public void Beaten(Actor a) => Stress = Math.Max(0, Stress - 0.1f);
        /// <summary>One of them is dead. That is worth something: it stays quiet for a good while, and longer the easier it is meant to be.</summary>
        public void Killed(Actor a) { Stress = Math.Max(0, Stress - 0.5f); if (!relentless) relief = Math.Max(relief, hard_ * 0.7f); foreach (Role r in cast) if (r.actor == a) { r.actor = null; r.wait = relentless ? 14 : 45 + hard_ * 1.5f; } } float hard_ => s.hard.relief;
        public bool Relief => relief > 0;
        public void Fell() { Stress = 0; relief = 14; Dread = Dread.Relief; hunted = 0; wasHunted = false; }
        /// <summary>No peace until it is over: for a scripted flight.</summary>
        public bool relentless; /// <summary>It is at least as bad as this, whatever the creatures do: for what is no ordinary creature.</summary>
        public Dread least;

        // ---- time passes

        public void Step(float dt)
        {
            Since += dt; if (blink > 0 && (blink -= dt) <= 0) m.state.Power(blinked, true); habits.Fade(dt, s.hard.memory); traces.RemoveAll(t => m.time - t.time > 70 * s.hard.memory); relief = Math.Max(0, relief - dt); Hiding(dt); if ((thinkIn -= dt) > 0) return; float step = 0.25f; thinkIn = step;
            for (int i = leaving.Count - 1; i >= 0; i--) { Actor a = leaving[i]; if (!a.used || s.Hidden(a.pose.head) && Vec3.Distance(a.pose.head, s.me.pose.head) > 9) { s.Remove(a); leaving.RemoveAt(i); } }
            Judge(step); foreach (Role r in cast) Fill(r, step); Nudge(step); if (ambient) { Building(step); Watch(step); }
        }

        void Judge(float dt)
        {
            Dread now = Dread.Calm; float near = 99; foreach (HunterBrain h in s.Hunters)
            {
                if (h.passive) continue; float d = Vec3.Distance(h.Body.pose.head, s.me.pose.head); if (d < 30) d = m.place.acoustics.Distance(h.Body.pose.head, s.me.pose.head, 40); near = Math.Min(near, d); Dread one = Dread.Calm;
                if (h.Target == s.me.index && (h.State == HunterState.Chase || h.State == HunterState.Attack || h.State == HunterState.Recover)) one = h.SeenAgo < 2.5f ? Dread.Chase : Dread.Hunt; else if (h.State == HunterState.Search && h.SeenAgo < 40) one = Dread.Hunt; else if (d < 13 && (h.State == HunterState.Investigate || h.State == HunterState.Search || h.Awareness > 0.4f)) one = Dread.Threat; else if (h.State == HunterState.Investigate || h.State == HunterState.Search || d < 11) one = Dread.Suspicion; else if (d < 24) one = Dread.Unease; if (one > now) now = one;
            }
            if (now == Dread.Chase || now == Dread.Hunt) { hunted += dt; TimeInDanger += dt; if (now == Dread.Chase) wasHunted = true; } else { if (wasHunted) { wasHunted = false; Escapes++; s.Escaped(near); Room r = s.level.RoomAt(s.me.pose.head); if (r != null) { habits.Went(r.id); if (r.style == RoomStyle.Duct) habits.ducts++; } } hunted = 0; }
            float up = now == Dread.Chase ? 0.045f : now == Dread.Hunt ? 0.028f : now == Dread.Threat ? 0.012f : now == Dread.Suspicion ? 0.002f : -0.02f; if ((s.me.health < 45 || gentle) && up > 0) up *= 1.5f; Stress = Mathx.Clamp01(Stress + up * dt / Math.Max(0.3f, pressure));
            if (Stress >= 1 && !relentless && relief <= 0) { relief = s.hard.relief / Math.Max(0.5f, pressure) * (gentle ? 1.6f : 1); Stress = 0.25f; foreach (HunterBrain h in s.Hunters) if (!h.passive && h.SeenAgo > 1.2f) h.Leave(s.me.pose.head, relief * 0.8f); else if (!h.passive) h.Tire(); }
            if (now < least) { now = least; if (now >= Dread.Hunt) TimeInDanger += dt; }
            Dread = relief > 0 && now < Dread.Hunt ? Dread.Relief : now; calm = Dread <= Dread.Unease ? calm + dt : 0;
        }

        /// <summary>Brings somebody in where nobody can see it and where it is far enough to be heard first.</summary>
        void Fill(Role r, float dt)
        {
            if (r.Here) return; r.actor = null; if (r.once) return; if (relief > 0 && !relentless) return; if ((r.wait -= dt) > 0) return; Vec3 at; float yaw = 0; if (r.from != null) { Spot f = s.SpotOf(r.from); if (f != null && !s.Hidden(f.position)) { r.wait = 1; return; } if (f == null) return; at = f.position; yaw = f.yaw; } else if (!Entrance(r, out at)) { r.wait = 2; return; }
            Variant kin = r.kin != Variant.None ? r.kin : s.Strange(r); Actor a = s.Release(r.kind, at, yaw, false, kin); if (a == null) { r.wait = 4; return; } r.actor = a; r.came++; r.wait = 30; a.look = r.look; HunterBrain h = s.Brain(a); if (h != null) h.Grounds = r.grounds; s.Sound(r.kind == Creature.Brute ? "groan" : "vent", at, 1, 34, r.kind == Creature.Brute ? 0.8f : 1);
        }
        readonly PathAgent legs = new PathAgent { radius = 0.2f, height = 0.7f };
        bool Entrance(Role r, out Vec3 at)
        {
            at = default; Vec3 e = s.me.pose.head; float top = -99; legs.device = _ => 0.5f; m.Finder.Flood(m.place.nav.Nearest(e, 3, 2, 4), legs, 70); foreach (Spot p in s.level.spots)
            {
                if (p.kind != SpotKind.Patrol && p.kind != SpotKind.Alpha && p.kind != SpotKind.Hide || p.room < 0 || r.grounds != null && !r.grounds.Contains(p.room) || safe.Contains(p.room)) continue; float d = Vec3.Distance(p.position, e); if (d < 9 || !s.Hidden(p.position)) continue; int n = m.place.nav.Nearest(p.position, 2.4f, 1, 3); if (n < 0) continue; float way = m.Finder.CostTo(n); if (way < 16) continue; if (float.IsInfinity(way)) way = 60;
                float v = -Math.Abs(way - 28) * 0.1f + s.rng.Range(0f, 2f) + (Vec3.Dot((p.position - e).Normalized, s.me.pose.headRot.Forward) > 0 ? 1 : 0); if (v > top) { top = v; at = p.position; }
            }
            return top > -99;
        }

        /// <summary>If it has been quiet for long, one of them happens to look in a room nearby. Never the very place.</summary>
        void Nudge(float dt)
        {
            if (relief > 0 || pressure <= 0 || Dread > Dread.Unease) { nudgeIn = 22 / Math.Max(0.4f, pressure); return; } if ((nudgeIn -= dt) > 0) return; nudgeIn = s.rng.Range(24f, 44f) / pressure; Room here = s.level.RoomAt(s.me.pose.head); if (here == null) return; HunterBrain best = null; float far = 0; foreach (HunterBrain h in s.Hunters) { if (h.passive || h.State > HunterState.Listen) continue; float d = Vec3.Distance(h.Body.pose.head, s.me.pose.head); if (d > far) { far = d; best = h; } } if (best == null || far < 14) return;
            var next = new List<int>(); foreach (Hole o in here.holes) if (o.other >= 0 && !safe.Contains(o.other) && (best.Grounds == null || best.Grounds.Contains(o.other))) next.Add(o.other); if (next.Count == 0) { if (best.Grounds == null || best.Grounds.Contains(here.id)) next.Add(here.id); else return; } Room go = s.level.rooms[next[s.rng.Range(0, next.Count)]]; Box b = go.box; best.Nudge(new Vec3(s.rng.Range(b.min.x + 0.6f, b.max.x - 0.6f), b.min.y + 0.8f, s.rng.Range(b.min.z + 0.6f, b.max.z - 0.6f)));
        }

        void Hiding(float dt)
        {
            bool inside = false; foreach (Spot p in s.level.spots) if (p.kind == SpotKind.Hide && p.tag != null && Vec3.Distance(p.position, s.me.pose.head) < 0.75f) { DeviceDef d = s.level.Device(p.tag); if (d != null && m.state.devices[d.id].value < 0.4f && !m.state.devices[d.id].Has(DeviceFlags.Broken)) inside = true; } bool was = hidFor > 3; hidFor = inside ? hidFor + dt : 0; Hidden = inside; if (inside && !was && hidFor > 3 && Dread >= Dread.Threat) { habits.lockers++; s.save.Count(SoloStat.Hidden); }
        }
        /// <summary>In a locker, with the door shut.</summary>
        public bool Hidden { get; private set; }

        // ---- the building

        static readonly string[] far = { "distant", "groan", "vent", "distant", "door" }, hidden = { "scratch", "crawl", "breath_near", "wet_move", "steps_far", "metal_fall" }; readonly string[] lately = new string[4]; int late; float silence;
        bool Fresh(string what) { if (Array.IndexOf(lately, what) >= 0) return false; lately[late++ % lately.Length] = what; return true; }
        /// <summary>A point about that far off that somebody standing here cannot see: behind a wall, above the ceiling.</summary>
        bool Behind(Vec3 e, float least, float most, out Vec3 at) { for (int i = 0; i < 8; i++) { float a = s.rng.Range(0, Mathx.Tau), r = s.rng.Range(least, most); at = e + new Vec3((float)Math.Cos(a) * r, s.rng.Range(-0.4f, 0.8f), (float)Math.Sin(a) * r); if (s.Hidden(at)) return true; } at = default; return false; }

        /// <summary>Things that have nothing to do with anybody, and things that might have. When somebody is about, one hears more, and closer, and never what it was. Never loud, never the same soon again, and now and then nothing at all for a long while.</summary>
        void Building(float dt)
        {
            if (Dread > Dread.Suspicion && Dread != Dread.Relief || (scareIn -= dt) > 0) return; bool near = Dread == Dread.Unease || Dread == Dread.Suspicion; scareIn = s.rng.Range(near ? 11f : 18f, near ? 30f : 46f) * (gentle ? 2 : 1); if (s.rng.Chance(0.14f)) scareIn += s.rng.Range(30f, 60f); Vec3 e = s.me.pose.head;
            if (Dread != Dread.Relief && !gentle && s.rng.Chance(near ? 0.62f : 0.25f))
            {
                string k = hidden[s.rng.Range(near ? 0 : 3, hidden.Length)]; if (Fresh(k) && Behind(e, k == "breath_near" ? 1.8f : k == "steps_far" || k == "metal_fall" ? 8 : 3, k == "breath_near" ? 3.2f : k == "steps_far" || k == "metal_fall" ? 18 : 6.5f, out Vec3 q)) { if (k == "crawl") { Room h = s.level.RoomAt(e); if (h == null) return; q = new Vec3(q.x, h.box.max.y + 0.2f, q.z); } s.Sound(k, q, k == "breath_near" ? 0.5f : 0.75f, 26, s.rng.Range(0.92f, 1.06f)); return; }
                if (near && Close(e)) return;
            }
            float a = s.rng.Range(0, Mathx.Tau), r = s.rng.Range(9f, 18f); Vec3 at = e + new Vec3((float)Math.Cos(a) * r, s.rng.Range(-1f, 2.5f), (float)Math.Sin(a) * r); int what = s.rng.Range(0, 11); if (what == 9) { if (Fresh("far_scream")) s.Sound("far_scream", e + (at - e) * 2, 0.55f, 60); return; } if (what == 10) { if (Fresh("radio_wrong")) s.Sound("radio_wrong", e + (at - e) * 0.5f, 0.45f, 20); return; }
            if (what < 5) { s.Sound(far[what], at, 0.6f, 40, s.rng.Range(0.8f, 1.1f)); return; }
            if (what == 5) { for (int i = 0; i < 4; i++) s.Sound("hand_metal", at + new Vec3(i * 0.8f, 0, 0), 0.5f, 30, 0.8f, i * 0.42f); return; }      // steps on metal, somewhere above
            if (what == 6) { Room h = s.level.RoomAt(e); if (h != null && m.state.Powered(h.zone) && blink <= 0 && s.mayBlink && !gentle) { blinked = h.zone; m.state.Power(h.zone, false); blink = 0.45f; s.Sound("spark", at.WithY(h.box.max.y - 0.3f), 0.5f, 20); } return; }
            if (what == 7) { foreach (Item i in m.state.items) if (i.where == ItemWhere.World && i.asleep && (i.kind == ItemKind.Can || i.kind == ItemKind.Bottle || i.kind == ItemKind.Mug)) { float d = Vec3.Distance(i.position, e); if (d < 6 || d > 16 || !s.Hidden(i.position)) continue; i.asleep = false; i.velocity = new Vec3(s.rng.Range(-1f, 1f), 0.6f, s.rng.Range(-1f, 1f)); s.Sound("hand_plastic", i.position, 0.8f, 20); return; } }
            s.Sound("drop", at, 0.6f, 22);
        }
        /// <summary>A door that stood open is shut now. Never one that is needed, never one that is seen, and it opens again like any other.</summary>
        bool Close(Vec3 e)
        {
            foreach (DeviceDef d in s.level.devices) { if (d.kind != DeviceKind.Door) continue; DeviceNow n = m.state.devices[d.id]; float far = Vec3.Distance(d.position, e); if (n.value < 0.6f || far < 5 || far > 14 || n.Has(DeviceFlags.Broken) || n.Has(DeviceFlags.Locked) || n.Has(DeviceFlags.Jammed) || s.IsWanted(d.id) || !s.Hidden(d.position)) continue; if (!Fresh("door!")) return false; n.goal = 0; n.rate = 0.5f; return true; }
            return false;
        }

        // ---- somebody at the end of the corridor

        Actor watcher; float watchIn = 150, watchedFor, stood; bool going; /// <summary>One that only stands there and looks.</summary>
        public Actor Watcher => watcher;
        /// <summary>Now and then one of them stands far off, quite still, and looks. It does nothing. Once it has been looked at, it goes back into the dark, slowly, with its face to whoever it is.</summary>
        void Watch(float dt)
        {
            if (watcher != null)
            {
                HunterBrain h = s.Brain(watcher); if (h == null || !watcher.Up || !h.passive && !going) { watcher = null; return; } stood += dt; float d = Vec3.Distance(watcher.pose.head, s.me.pose.head); if (s.Sees(watcher.pose.head, 30)) watchedFor += dt; if (Dread >= Dread.Hunt) stood = 99;
                if (!going && (watchedFor > 2.4f || d < 6.5f || stood > 40)) { going = true; int n = Away(watcher.pose.head); if (n >= 0) h.Send(m.place.nav.nodes[n].position, d < 6.5f ? 4.2f : 1.3f); h.stares = true; if (watchedFor > 1) Stress = Math.Min(0.95f, Stress + 0.05f); } if (going && (s.Hidden(watcher.pose.head) && s.Hidden(watcher.pose.Chest) || stood > 70 && d > 12)) { s.Remove(watcher); watcher = null; } return;
            }
            if (pressure <= 0 || gentle || relentless || relief > 0 || Dread > Dread.Unease || !s.MayWatch || (watchIn -= dt) > 0) return; watchIn = 5; int up = 0; foreach (HunterBrain h in s.Hunters) up++; if (up > 2) return; Vec3 e = s.me.pose.head, f = s.me.pose.headRot.Forward; float top = -99; Vec3 at = default;
            foreach (Spot p in s.level.spots) { if (p.kind != SpotKind.Patrol && p.kind != SpotKind.Hide || p.room < 0 || safe.Contains(p.room)) continue; Vec3 eye = p.position + Vec3.Up * 0.5f; float d = Vec3.Distance(p.position, e); if (d < 11 || d > 26 || Vec3.Dot((eye - e).Normalized, f) > 0.15f || !m.place.world.CanSee(e, eye)) continue; float v = s.rng.Range(0f, 1f) - m.place.Light(eye) * 1.5f + d * 0.03f; if (v > top) { top = v; at = p.position; } }
            if (top < -90) return; Vec3 way = e - at; Actor a = s.Release(s.rng.Chance(0.75f) ? Creature.Stalker : Creature.Howler, at, (float)Math.Atan2(way.x, way.z), true); if (a == null) return; watcher = a; watchIn = s.rng.Range(240f, 420f); watchedFor = stood = 0; going = false; Watched++;
        }
        /// <summary>How often that has happened.</summary>
        public int Watched { get; private set; }
        int Away(Vec3 from) { legs.device = i => m.state.devices[i].value > 0.6f ? 0 : 8; m.Finder.Flood(m.place.nav.Nearest(from, 3, 2, 4), legs, 26); int best = -1; float top = 1e9f; for (int i = 0; i < m.place.nav.Count; i += 3) { float c = m.Finder.CostTo(i); if (float.IsInfinity(c) || c >= top || c < 1.5f) continue; if (!s.Hidden(m.place.nav.nodes[i].position + Vec3.Up * 0.6f)) continue; top = c; best = i; } return best; }
    }
}
