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
        public sealed class Role { public Creature kind; public HashSet<int> grounds; public float wait; public Actor actor; public string from; public byte look; public bool Here => actor != null && actor.used && actor.Up; /// <summary>This one plays the part from now on.</summary>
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
        public void Fell() { Stress = 0; relief = 14; Dread = Dread.Relief; hunted = 0; wasHunted = false; }
        /// <summary>No peace until it is over: for a scripted flight.</summary>
        public bool relentless; /// <summary>It is at least as bad as this, whatever the creatures do: for what is no ordinary creature.</summary>
        public Dread least;

        // ---- time passes

        public void Step(float dt)
        {
            Since += dt; if (blink > 0 && (blink -= dt) <= 0) m.state.Power(blinked, true); habits.Fade(dt, s.hard.memory); traces.RemoveAll(t => m.time - t.time > 70 * s.hard.memory); relief = Math.Max(0, relief - dt); Hiding(dt); if ((thinkIn -= dt) > 0) return; float step = 0.25f; thinkIn = step;
            for (int i = leaving.Count - 1; i >= 0; i--) { Actor a = leaving[i]; if (!a.used || s.Hidden(a.pose.head) && Vec3.Distance(a.pose.head, s.me.pose.head) > 9) { s.Remove(a); leaving.RemoveAt(i); } }
            Judge(step); foreach (Role r in cast) Fill(r, step); Nudge(step); if (ambient) Building(step);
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
            if (r.Here) return; r.actor = null; if (relief > 0 && !relentless) return; if ((r.wait -= dt) > 0) return; Vec3 at; float yaw = 0; if (r.from != null) { Spot f = s.SpotOf(r.from); if (f != null && !s.Hidden(f.position)) { r.wait = 1; return; } if (f == null) return; at = f.position; yaw = f.yaw; } else if (!Entrance(r, out at)) { r.wait = 2; return; }
            Actor a = s.Release(r.kind, at, yaw); if (a == null) { r.wait = 4; return; } r.actor = a; r.wait = 30; a.look = r.look; HunterBrain h = s.Brain(a); if (h != null) h.Grounds = r.grounds; s.Sound(r.kind == Creature.Brute ? "groan" : "vent", at, 1, 34, r.kind == Creature.Brute ? 0.8f : 1);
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

        static readonly string[] far = { "distant", "groan", "vent", "distant", "door" };
        /// <summary>Things that have nothing to do with anybody. Never close, never loud, never twice in a row.</summary>
        void Building(float dt)
        {
            if (Dread > Dread.Suspicion || (scareIn -= dt) > 0) return; scareIn = s.rng.Range(16f, 46f) * (gentle ? 2 : 1); Vec3 e = s.me.pose.head; float a = s.rng.Range(0, Mathx.Tau), r = s.rng.Range(9f, 18f); Vec3 at = e + new Vec3((float)Math.Cos(a) * r, s.rng.Range(-1f, 2.5f), (float)Math.Sin(a) * r); int what = s.rng.Range(0, 9);
            if (what < 5) { s.Sound(far[what], at, 0.6f, 40, s.rng.Range(0.8f, 1.1f)); return; }
            if (what == 5) { for (int i = 0; i < 4; i++) s.Sound("hand_metal", at + new Vec3(i * 0.8f, 0, 0), 0.5f, 30, 0.8f, i * 0.42f); return; }      // steps on metal, somewhere above
            if (what == 6) { Room h = s.level.RoomAt(e); if (h != null && m.state.Powered(h.zone) && blink <= 0 && s.mayBlink && !gentle) { blinked = h.zone; m.state.Power(h.zone, false); blink = 0.45f; s.Sound("spark", at.WithY(h.box.max.y - 0.3f), 0.5f, 20); } return; }
            if (what == 7) { foreach (Item i in m.state.items) if (i.where == ItemWhere.World && i.asleep && (i.kind == ItemKind.Can || i.kind == ItemKind.Bottle || i.kind == ItemKind.Mug)) { float d = Vec3.Distance(i.position, e); if (d < 6 || d > 16 || !s.Hidden(i.position)) continue; i.asleep = false; i.velocity = new Vec3(s.rng.Range(-1f, 1f), 0.6f, s.rng.Range(-1f, 1f)); s.Sound("hand_plastic", i.position, 0.8f, 20); return; } }
            s.Sound("drop", at, 0.6f, 22);
        }
    }
}
