using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// A fight that is not won by hitting something often enough. The one in the middle of it changes twice; every time it goes about it differently and
    /// the room gets worse. What is around it was built to hold it, and still works. Nobody needs a weapon for this, but whoever has one uses the moments
    /// in which it lies open.
    /// </summary>
    public sealed class Boss
    {
        /// <summary>A machine that can be used against it. A lever sends the current through at once; what is wound up holds it until something heavy steps into it.</summary>
        public sealed class Machine { public int device; public Vec3 field; public Harm harm; public float rest, fires = -1, crackle; public bool set, winds; public bool Ready => rest <= 0 && fires < 0; }
        public const float Field = 2.7f, Share = 17;

        readonly Solo s; readonly Match m; readonly HashSet<int> rooms = new HashSet<int>(); public readonly List<Machine> machines = new List<Machine>(); public readonly Variant kind; readonly bool tears;
        public Actor Body { get; private set; } HunterBrain Mind => s.Brain(Body);
        /// <summary>0 it only knows its strength, 1 it runs or leaps, 2 it does not care any more.</summary>
        public int Phase { get; private set; } /// <summary>It has noticed somebody; it is dead.</summary>
        public bool Awake { get; private set; } public bool Dead { get; private set; } public float Time { get; private set; } public int Fired { get; private set; } public int Missed { get; private set; }
        /// <summary>How much of it is left (0..1).</summary>
        public float Left => Dead || Body == null ? 0 : Mathx.Clamp01(Body.health / 100); float worst = 100, pause, brood, ruin, seek; int told;

        public Boss(Solo s, Variant kind, params string[] rooms) { this.s = s; m = s.m; this.kind = kind; tears = kind == Variant.Abomination; foreach (string r in rooms) this.rooms.Add(s.level.Find(r).id); }
        /// <summary>That machine reaches so far in front of itself.</summary>
        public Boss With(string device, Harm harm = Harm.Shock)
        {
            int i = s.Dev(device); DeviceDef d = s.level.devices[i]; if (d.kind == DeviceKind.Crank && d.group >= 0) foreach (DeviceDef o in s.level.devices) if (o.group == d.group && o.kind == DeviceKind.Socket) { DeviceNow n = m.state.devices[o.id]; n.holds = o.accepts; n.Set(DeviceFlags.Done, true); } Vec3 at = d.position + d.Facing * 2.1f; Room r = s.level.RoomAt(at) ?? s.level.rooms[d.room]; machines.Add(new Machine { device = i, field = at.WithY(r.box.min.y + 0.1f), harm = harm, winds = d.kind == DeviceKind.Crank || d.kind == DeviceKind.Valve }); return this;
        }
        /// <summary>Whatever there is in its rooms that can be pulled or wound up, at most so many.</summary>
        public Boss WithAll(int most) { foreach (DeviceDef d in s.level.devices) if (machines.Count < most && rooms.Contains(d.room) && (d.kind == DeviceKind.Breaker || d.kind == DeviceKind.Crank || d.kind == DeviceKind.Valve || d.kind == DeviceKind.Lever) && !m.state.devices[d.id].Has(DeviceFlags.Broken) && !machines.Exists(k => Vec3.Distance(k.field, d.position) < 4)) With(d.name, tears && machines.Count % 2 == 1 ? Harm.Fire : Harm.Shock); return this; }
        /// <summary>It stands there. It has been standing there for a long time.</summary>
        public Boss Stand(Vec3 at, float yaw) { if (Body != null || Dead) return this; at = Room_(at); Body = s.Release(Creature.None, at, yaw, true, kind); if (Body == null) return this; HunterBrain h = Mind; h.Grounds = rooms; Quiet(Body, 99); return this; }
        /// <summary>The nearest place from which something of that size can get about in here at all.</summary>
        Vec3 Room_(Vec3 at)
        {
            NavGraph g = m.place.nav; var l = new List<int>(); for (int i = 0; i < g.Count; i++) if (rooms.Contains(g.nodes[i].room) && g.nodes[i].headroom > 1.5f) l.Add(i); l.Sort((a, b) => Vec3.SqrDistance(g.nodes[a].position, at).CompareTo(Vec3.SqrDistance(g.nodes[b].position, at))); var legs = new PathAgent { height = 1.35f, radius = 0.46f };
            for (int k = 0; k < l.Count && k < 60; k++) { m.Finder.Flood(l[k], legs, 14); int way = 0; foreach (int i in l) if (!float.IsInfinity(m.Finder.CostTo(i))) way++; if (way > l.Count / 3) return g.nodes[l[k]].position; } return l.Count > 0 ? g.nodes[l[0]].position : at;
        }
        /// <summary>It was outlasted: the machines have no more to give, and leaving is all that counts.</summary>
        public bool past;
        public void Wake()
        {
            if (Awake || Dead || Body == null) return; Awake = true; pause = 2.6f; foreach (Machine k in machines) Reset(k); Roar(0.9f); s.News(Beast.All[Beast.Index(Body)].name, tears ? "crown" : "brute"); Tell();
        }
        static void Quiet(Actor a, float seconds) { a.cool0 = Math.Max(a.cool0, seconds); a.cool1 = Math.Max(a.cool1, seconds); a.cool2 = Math.Max(a.cool2, seconds); }
        void Roar(float loud) { s.Sound("brute_roar", Body.pose.head, loud, 70, tears ? 0.7f : 0.62f); m.MakeNoise(Body.pose.head, 40, Body.index); }
        void Reset(Machine k) { DeviceNow n = m.state.devices[k.device]; n.value = 0; n.goal = -1; n.Set(DeviceFlags.Done, false); n.Set(DeviceFlags.Locked, false); k.set = false; k.rest = 0; k.fires = -1; }
        /// <summary>What the wrist says, and what glows.</summary>
        public string Hint => Phase == 0 ? tears ? "It holds its arms before it. Current goes through arms." : "Stand by a machine, let it come, and send the current through it. Then the plates on its back stand open."
            : Phase == 1 ? tears ? "It has grown a hide. Hides burn." : "It runs now. It can not turn while it runs, and walls are hard."
            : tears ? "Nothing holds it together any more. Hit it with whatever is heavy." : "It does not feel anything any more. Its back does not close now.";
        public void Renew() => Tell(); void Tell() { told = Phase; Hinted?.Invoke(Hint); } public Action<string> Hinted;

        /// <summary>How well it stands a thing just now, on top of what it is made of.</summary>
        public float Bears(Harm h, HitZone zone)
        {
            if (!Awake || pause > 0) return 0.15f; bool open = Body.act == Act.Stunned; if (!tears) return zone == HitZone.Weak ? open || Phase == 2 ? 1.4f : 0.12f : open ? 1.3f : 1;
            bool fits = Phase == 0 ? h == Harm.Shock || h == Harm.Pulse : Phase == 1 ? h == Harm.Fire || h == Harm.Chem : h == Harm.Blunt || h == Harm.Bolt || h == Harm.Crush || h == Harm.Edge; return fits ? 2.4f : open ? 1.1f : 0.4f;
        }
        /// <summary>It has been hurt. It never loses more than one of its three lives at a time.</summary>
        public void Hurt(float before) { if (Dead || Phase > 1) return; float end = Phase == 0 ? 66 : 33; if (Body.health > end) return; Body.health = end; Turn(); }
        void Turn()
        {
            Phase++; pause = 3; worst = Body.health; Body.act = Act.None; Body.poise = 0; Body.reels = 0; Body.slow = 0; Body.burn = 0; Quiet(Body, 3.5f); m.Rage(Body, 4); Roar(1); s.Learn_(Body, Phase == 1 ? Insight.Strength : Insight.Weakness); Room r = s.level.RoomAt(Body.pose.head); if (r != null) { s.Blink(r.zone, 1.1f); }
            foreach (Machine k in machines) if (k.rest > 0) k.rest = Math.Min(k.rest, 4); brood = 4; ruin = 6; Tell(); s.News(Phase == 1 ? "Something in it has changed" : "It will not stop now", "warn"); if (tears) m.AddHazard(HazardKind.SporeCloud, Body.pose.head, 2.4f, 5, Body.index);
        }

        public void Step(float dt)
        {
            if (Dead || Body == null) return; Time += dt; if (!Body.Up || !Body.used) { Dead = true; Over(); return; } if (!Awake) { Body.health = 100; Quiet(Body, 5); return; }
            worst = Math.Min(worst, Body.health); Body.health = worst; Body.hidden = 0; if (pause > 0) { pause -= dt; Body.immune = Math.Max(Body.immune, 0.1f); HunterBrain w = Mind; if (w != null) { w.passive = true; if (pause <= 0) { w.passive = false; w.Set(s.me); Body.immune = 0; } } return; }
            // every one of the three goes about it in its own way
            if (tears) { if (Phase == 0) Body.cool1 = Math.Max(Body.cool1, 1); else if (Phase == 1) Body.cool0 = Math.Max(Body.cool0, 1); } else { if (Phase == 0) Body.cool1 = Math.Max(Body.cool1, 1); if (Phase == 2) Body.fury = Math.Max(Body.fury, 0.5f); } Body.cool2 = 9;
            HunterBrain h = Mind; bool here = rooms.Contains(s.level.RoomAt(s.me.pose.head)?.id ?? -1); if (h != null && s.me.Up) { if (!here) { if (h.State >= HunterState.Chase) h.Calm(2); } else if ((seek -= dt) <= 0) { seek = 2.5f; if (h.State < HunterState.Chase && h.SeenAgo > 2) h.Set(s.me); } }
            foreach (Machine k in machines) Work(k, dt); if (here) Ruin(dt);
        }

        void Work(Machine k, float dt)
        {
            DeviceNow n = m.state.devices[k.device]; if (k.rest > 0) { k.rest -= dt; n.value = Math.Max(0, n.value - dt * 0.8f); n.Set(DeviceFlags.Done, false); n.Set(DeviceFlags.Locked, true); if (k.rest <= 0) { Reset(k); s.Sound("power_up", k.field, 0.5f, 24, 1.2f); } return; }
            bool stands = Vec3.FlatDistance(Body.pose.head, k.field) < Field + 0.5f && Math.Abs(Body.pose.head.y - k.field.y) < 3.5f;
            if (k.fires >= 0) { k.fires -= dt; if (k.fires < 0) Fire(k, stands); return; }
            if ((k.crackle -= dt) <= 0) { k.crackle = k.set ? 0.9f : 2.6f; float a = s.rng.Range(0, Mathx.Tau), r = s.rng.Range(0.3f, Field * 0.7f); m.Say(EventKind.Zap, -1, -1, k.field + new Vec3((float)Math.Cos(a) * r, 0.05f, (float)Math.Sin(a) * r)); }
            bool pulled = n.value > 0.9f; if (!pulled) return; if (k.winds && !k.set) { k.set = true; s.Sound("device_ok", s.level.devices[k.device].position, 0.8f, 20); s.News("It is wound up. Now it has to step there", "power"); } if (k.winds && !stands) return; k.fires = 0.55f; s.Sound("arc", k.field, 0.5f, 30, 1.5f);
        }
        void Fire(Machine k, bool stands)
        {
            Fired++; k.rest = Phase == 2 ? 10 : 14; k.set = false; m.Say(EventKind.ArcFired, -1, s.level.RoomAt(k.field + Vec3.Up)?.id ?? -1, k.field + Vec3.Up * 0.4f); m.MakeNoise(k.field, 26, -1); if (k.harm == Harm.Fire) for (int i = 0; i < 3; i++) m.AddHazard(HazardKind.Fire, k.field + new Vec3((float)Math.Cos(i * 2.1f), 0.1f, (float)Math.Sin(i * 2.1f)) * 1.1f, 0.7f, 2.6f);
            if (s.me.Up && Vec3.FlatDistance(s.me.pose.head, k.field) < 1.3f && s.me.pose.head.y - k.field.y < 1.6f && k.harm != Harm.Fire && s.me.immune <= 0) { m.Hurt(s.me, null, 12, (s.me.pose.head - k.field).Flat.Normalized * 2 + Vec3.Up * 2); s.me.immune = 1; }
            if (!stands) { Missed++; return; } bool fits = !tears || Phase == 2 || Phase == 0 == (k.harm == Harm.Shock); float before = Body.health; Body.health = Math.Max(1, before - Share * (fits ? 1 : 0.5f)); Body.act = Act.None; Body.immune = 0; m.Say(EventKind.Wounded, Body.index, -1, Body.pose.Chest, 60, (int)HitZone.Body | (int)k.harm << 4); s.Learn_(Body, Insight.Weakness);
            if (Phase == 2 && before - Share <= 0.5f) { m.Die(Body, s.me, k.harm); return; } int was = Phase; Hurt(before); if (Phase == was) { m.Stun(Body, Phase == 2 ? 3.4f : 4.6f, null); worst = Math.Min(worst, Body.health); }
        }

        /// <summary>The longer it goes on, the less of the floor is safe.</summary>
        void Ruin(float dt)
        {
            if (Phase == 0 || (ruin -= dt) > 0) return; ruin = (Phase == 1 ? 11 : 7) * (s.plan.difficulty == Difficulty.Story ? 1.8f : 1); Vec3 e = s.me.pose.head; Vec3 at = Free(e, 1.8f, 5); if (at.y < -900) return;
            if (tears) { if (Phase == 1) { m.AddHazard(HazardKind.SporePatch, at + Vec3.Up * 0.05f, 1.6f, 22, Body.index); m.Say(EventKind.SporePatch, Body.index, -1, at, 1.6f); } else { int small = 0; foreach (Actor o in m.Actors) if (o.Up && o.Kin == Variant.Spawn) small++; if (small < 2 && s.plan.difficulty > Difficulty.Story) { Vec3 p = Free(Body.pose.head, 0.6f, 2.5f); if (p.y > -900) { Actor a = s.Release(Creature.Stalker, p, 0, false, Variant.Spawn); if (a != null) { s.Sound("flesh", p, 1, 26); s.Brain(a).Grounds = rooms; s.Brain(a).Set(s.me); } } } else { m.AddHazard(HazardKind.SporeCloud, at + Vec3.Up, 1.9f, 7, Body.index); m.Say(EventKind.SporeBurst, Body.index, -1, at + Vec3.Up, 1.9f); } } return; }
            // loose cables: they spit for a good second, and then the spot burns
            s.Sound("arc", at, 0.6f, 24, 1.4f); m.Say(EventKind.Zap, -1, -1, at); m.Say(EventKind.ElectricFault, -1, -1, at + Vec3.Up * 2.4f); burns.Add((s.Time + 1.3f, at));
        }
        readonly List<(float at, Vec3 where)> burns = new List<(float, Vec3)>(); public void Late() { for (int i = burns.Count - 1; i >= 0; i--) if (s.Time >= burns[i].at) { if (!Dead) m.AddHazard(HazardKind.Fire, burns[i].where + Vec3.Up * 0.1f, 0.8f, 5); burns.RemoveAt(i); } }
        /// <summary>A spot on the floor of the arena, that far from there. y below -900: none.</summary>
        Vec3 Free(Vec3 from, float least, float most) { NavGraph g = m.place.nav; for (int i = 0; i < 40; i++) { int n = s.rng.Range(0, g.Count); if (!rooms.Contains(g.nodes[n].room) || g.nodes[n].headroom < 1.4f) continue; float d = Vec3.FlatDistance(g.nodes[n].position, from); if (d >= least && d <= most && Math.Abs(g.nodes[n].position.y - from.y) < 2.2f) return g.nodes[n].position; } var l = new List<int>(); g.Around(from, most, 1, 2, l); foreach (int n in l) if (rooms.Contains(g.nodes[n].room) && Vec3.FlatDistance(g.nodes[n].position, from) >= least) return g.nodes[n].position; return new Vec3(0, -999, 0); }
        void Over() { foreach (Machine k in machines) { Reset(k); } foreach (Actor a in m.Actors) if (a.Up && a.Kin == Variant.Spawn) m.Die(a, null, Harm.Chem); s.Sound("sting_victory", s.me.pose.head, 0.5f, 20, 0.8f, 1.2f); }
        /// <summary>It has had enough of this place, or the place of it.</summary>
        public void End() { if (Body != null && Body.Up) { HunterBrain h = Mind; if (h != null) h.Leave(s.me.pose.head, 9999); } foreach (Machine k in machines) Reset(k); Dead = true; }
    }

    public abstract partial class Solo
    {
        /// <summary>The large one that is here now, or null.</summary>
        public Boss boss; public void Learn_(Actor a, Insight i) => Learn(a, i);
        /// <summary>The lights go for a moment.</summary>
        public void Blink(Zone z, float seconds) { if (!mayBlink || !S.Powered(z)) return; Power(z, false); blinks.Add((clock + seconds, z)); } readonly List<(float at, Zone z)> blinks = new List<(float, Zone)>();
        void Large(float dt) { for (int i = blinks.Count - 1; i >= 0; i--) if (blinks[i].at <= clock) { Power(blinks[i].z, true); blinks.RemoveAt(i); } boss?.Step(dt); boss?.Late(); }
        public float Bears(Actor v, Harm harm, HitZone zone) => boss != null && v == boss.Body ? boss.Bears(harm, zone) : 1;
    }
}
