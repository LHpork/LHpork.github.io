using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>A part of the site that somebody can try to hold.</summary>
    public sealed class Arena
    {
        public string name, level, line, start; public string[] rooms; public bool water, wizard;
        public static readonly Arena[] All =
        {
            new Arena { name = "LABORATORY", level = "site09", start = "SPINE", line = "Five rooms, many doors, glass.", rooms = new[] { "SPINE", "LAB_A", "LAB_B", "LAB_C", "LAB_D", "WARD", "C_W", "NW1", "V2", "V3" } },
            new Arena { name = "MAINTENANCE TUNNELS", level = "site09", start = "T_HUB", line = "Everything can be heard from everywhere.", rooms = new[] { "T_HUB", "T_W", "T_E", "T_N", "T_S", "T_WN", "T_NW", "T_SW", "T_SE", "T_SEN", "T_CELL", "T_GEN" } },
            new Arena { name = "CONTAINMENT CHAMBER", level = "site09", start = "CELLS", line = "One hall, two floors, six cells to hide in.", rooms = new[] { "CELLS", "CW1", "CE1", "CW2", "CE2", "CW3", "CE3", "OBS", "CTRL", "ST_NW", "ST_NE", "PRE", "NW1", "NE1", "ALPHA", "T_CELL" } },
            new Arena { name = "FLOODED REACTOR", level = "site09", start = "TURB", line = "The water comes up with every wave.", water = true, rooms = new[] { "REACTOR", "TURB", "SEC", "NE1", "SE1", "C_E", "SUMP", "T_SEN", "T_E" } },
            new Arena { name = "ABANDONED WARD", level = "ward", start = "WARD", line = "Curtains, a gallery, and a theatre at the end of it.", rooms = new[] { "CHAMBER", "ISO", "DUCT", "PROC", "WARD", "LINEN", "NURSE", "GALLERY", "THEATRE", "STAIRS", "CORR" } },
            new Arena { name = "THE WIZARD'S TRIAL", level = "site09", start = "CELLS", line = "You hold a staff and five spells. More of them come.", wizard = true, rooms = new[] { "CELLS", "CW1", "CE1", "CW2", "CE2", "CW3", "CE3", "OBS", "CTRL", "ST_NW", "ST_NE", "PRE", "NW1", "NE1", "ALPHA", "T_CELL" } },
        };
    }

    /// <summary>
    /// Wave after wave, until it is over. They can not be killed, but they can be driven off; who holds out until the time is up has held the wave as
    /// well. Between two waves there is a moment to breathe and a crate, and with every wave something in the building breaks for good.
    /// </summary>
    public sealed class LastStand : Solo
    {
        public enum Manner : byte { Ordinary, Rush, Ambush, Dark, Garden, Siege, Pack, Warden, Prototype, Abomination }
        public readonly Arena arena; public int Wave { get; private set; } public int Beaten { get; private set; } public float Unhurt { get; private set; } public new int Place { get; private set; } = -1; public int Gained { get; private set; } public Manner How { get; private set; } public bool Resting { get; private set; } = true; public float Left { get; private set; }
        readonly HashSet<int> rooms = new HashSet<int>(); readonly Dictionary<int, int> tough = new Dictionary<int, int>(); readonly List<Creature> coming = new List<Creature>(); float nextIn, calm, health = 100, outside, tellIn; int crate = -1, broken; readonly List<Actor> fleeing = new List<Actor>(); readonly List<int> floor = new List<int>(); bool cleared; float topSpeed; NavGraph Nav => m.place.nav;

        public LastStand(Match m, SoloPlan plan) : base(m, plan) { arena = Arena.All[Mathx.Clamp(plan.arena, 0, Arena.All.Length - 1)]; rng = new Rng(plan.seed * 131 + 9); }
        protected override bool Lasting => false; public bool Inside(int room) => rooms.Contains(room);

        public override void Prepare() { base.Prepare(); S.tasks[0].code = 21; }
        public override void Begin()
        {
            base.Begin(); foreach (string r in arena.rooms) rooms.Add(level.Find(r).id); foreach (DeviceDef d in level.devices) { DeviceNow n = S.devices[d.id]; bool a = rooms.Contains(d.room), b = d.room2 >= 0 && rooms.Contains(d.room2); if (d.kind == DeviceKind.Door) { n.value = a && b ? 1 : 0; n.Set(DeviceFlags.Locked, a != b); } else if (d.kind == DeviceKind.Shutter) { n.value = a && b ? 1 : 0; n.Set(DeviceFlags.Locked, !(a && b)); } else if (d.kind == DeviceKind.BlastDoor) n.Set(DeviceFlags.Locked, true); }
            m.place.Follow(S, true); int start = Middle(arena.start); var legs = new PathAgent { height = 0.7f, device = i => S.devices[i].Has(DeviceFlags.Locked) && S.devices[i].value < 0.6f || level.devices[i].kind == DeviceKind.Pane ? float.PositiveInfinity : 0 }; var paths = new PathFinder(Nav); paths.Flood(start, legs, 300); for (int i = 0; i < Nav.Count; i++) if (rooms.Contains(Nav.nodes[i].room) && Nav.nodes[i].headroom > 1.2f && !float.IsInfinity(paths.CostTo(i))) floor.Add(i);
            m.Warp(me, Nav.nodes[start].position + Vec3.Up * 0.9f, 0); if (arena.wizard) me.hip[1] = (ItemKind.Staff, 100); belt.Add((ItemKind.Flare, 1)); belt.Add((ItemKind.Decoy, 1)); if (Pockets > 3) belt.Add((ItemKind.Medkit, 2)); director.pressure = 0; director.relentless = true; Supply(10, r => rooms.Contains(r.id)); Rest(18);
        }
        int Middle(string room) { Room r = level.Find(room); Vec3 c = r.box.Center.WithY(r.box.min.y); int best = 0; float d = 1e9f; for (int i = 0; i < Nav.Count; i++) if (Nav.nodes[i].room == r.id && Nav.nodes[i].headroom > 1) { float x = Vec3.SqrDistance(Nav.nodes[i].position, c); if (x < d) { d = x; best = i; } } return best; }

        protected override float Odd(Director.Role r) => Math.Min(0.6f, 0.2f + 0.04f * Wave); public override bool MayWatch => false;

        // ---- waves

        /// <summary>What comes, and how it goes about it. The special ones are always the same, so that one can prepare for them.</summary>
        public static Manner Kind(int wave) => wave % 20 == 0 ? Manner.Abomination : wave % 20 == 14 ? Manner.Prototype : wave % 10 == 0 ? Manner.Warden : wave % 10 == 4 ? Manner.Siege : wave % 10 == 5 ? Manner.Dark : wave % 10 == 7 ? Manner.Pack : wave % 10 == 6 ? Manner.Garden : wave % 10 == 3 ? Manner.Ambush : wave % 10 == 8 ? Manner.Rush : Manner.Ordinary;
        public static string NameOf(Manner k) => k switch { Manner.Rush => "THEY KNOW WHERE YOU ARE", Manner.Ambush => "IT IS QUIET", Manner.Dark => "LIGHTS OUT", Manner.Garden => "IT GROWS", Manner.Siege => "SOMETHING LARGE", Manner.Pack => "THEY COME TOGETHER", Manner.Warden => "THE WARDEN", Manner.Prototype => "THE FIRST ONE", Manner.Abomination => "ALL OF THEM AT ONCE", _ => "THEY ARE COMING" };
        public static string LineOf(Manner k) => k switch { Manner.Rush => "Do not stand still. Close doors behind you.", Manner.Ambush => "They wait above the ways. Look up.", Manner.Dark => "No mains. Use fire.", Manner.Garden => "The ways are closing. Burn them open.", Manner.Siege => "Doors do not hold it. Walls do. Let it run into one.", Manner.Pack => "What one of them sees, all of them know.", Manner.Warden => "It has to be driven off three times.", Manner.Prototype => "Use what is built into the walls. Current brings it down.", Manner.Abomination => "What hurts it is another thing every time.", _ => "Drive them off, or hold out." };
        List<Creature> Coming(int w)
        {
            var l = new List<Creature>(); int n = Math.Min(5, 1 + (w + 1) / 3 + (w > 2 ? hard.hunters : 0) + (arena.wizard ? 1 : 0)); switch (Kind(w))
            {
                case Manner.Prototype: l.Add(Creature.Brute); break; case Manner.Abomination: l.Add(Creature.Warden); break;
                case Manner.Warden: l.Add(Creature.Warden); for (int i = 2; i < n; i++) l.Add(Creature.Stalker); break; case Manner.Siege: l.Add(Creature.Brute); if (w > 10) l.Add(Creature.Brute); for (int i = 2; i < n; i++) l.Add(Creature.Howler); break;
                case Manner.Ambush: for (int i = 0; i < Math.Max(2, n); i++) l.Add(Creature.Stalker); break; case Manner.Garden: l.Add(Creature.Spore); l.Add(Creature.Spore); for (int i = 2; i < n; i++) l.Add(Creature.Stalker); break;
                case Manner.Dark: l.Add(Creature.Howler); l.Add(Creature.Howler); for (int i = 2; i < n; i++) l.Add(Creature.Stalker); break; case Manner.Pack: l.Add(Creature.Howler); for (int i = 1; i < Math.Max(3, n); i++) l.Add(i % 2 == 0 ? Creature.Brute : Creature.Stalker); break;
                default: Creature[] k = { Creature.Stalker, Creature.Howler, Creature.Spore, Creature.Brute }; for (int i = 0; i < n; i++) l.Add(k[(w * 3 + i * 5) % (w < 3 ? 2 : 4)]); break;
            }
            return l;
        }
        void Start()
        {
            Resting = false; Wave++; How = Kind(Wave); Left = Whole; coming.Clear(); coming.AddRange(Coming(Wave)); nextIn = 3; cleared = false; Order = "Wave " + Wave + ": " + NameOf(How).ToLowerInvariant() + "."; Help = LineOf(How); Mark = null; m.Say(EventKind.TaskOpened, -1, 0, Vec3.Zero, (int)TaskKind.Story, Wave); Sound(How >= Manner.Siege ? "sting_outbreak" : "sting_start", me.pose.head, 0.8f, 20); m.Say(EventKind.Alarm, -1, -1, me.pose.head, 3);
            if (How == Manner.Dark) foreach (int r in rooms) Power(level.rooms[r].zone, false); if (How == Manner.Garden) { int n = 0; foreach (DeviceDef d in level.devices) if (d.kind == DeviceKind.GrowthNode && rooms.Contains(d.room) && n++ < 2) Grow(d.name, false); for (int i = 0; i < 4; i++) m.AddHazard(HazardKind.SporePatch, Nav.nodes[floor[rng.Range(0, floor.Count)]].position + Vec3.Up * 0.05f, 1.7f, 80); }
        }
        /// <summary>How long this wave has to be held.</summary>
        float Whole => How >= Manner.Prototype ? 170 : Math.Min(110, 52 + Wave * 6);
        void Rest(float seconds)
        {
            if (boss != null) { boss.End(); boss = null; }
            Resting = true; calm = seconds; Order = Wave == 0 ? "They are on their way. Look round." : "Wave " + Wave + " is over. Breathe."; Help = "A crate has come down. Take what you can use, and close some doors."; foreach (HunterBrain h in Hunters) { h.Leave(me.pose.head, 60); fleeing.Add(h.Body); } tough.Clear(); coming.Clear(); director.cast.Clear(); if (Wave > 0) { m.Say(EventKind.TaskDone, me.index, 0, me.pose.head, 1); if (How == Manner.Dark) foreach (int r in rooms) if (!dark.Contains(level.rooms[r].zone)) Power(level.rooms[r].zone, true); Decay(); if (Wave % 3 == 0) { Recoveries++; News("One more time to get up", "heart"); } save.xp += 25 + Wave * 8; Gained += 25 + Wave * 8; save.Count(SoloStat.Waves); wantsSave = true; }
            Crate();
        }
        /// <summary>What comes down between two waves. Less of it on the harder settings.</summary>
        void Crate()
        {
            Vec3 e = me.pose.head; int best = floor[0]; float top = -99; for (int k = 0; k < 40; k++) { int i = floor[rng.Range(0, floor.Count)]; float d = Vec3.Distance(Nav.nodes[i].position, e), s = -Math.Abs(d - 9) + rng.Range(0f, 4f); if (s > top) { top = s; best = i; } } crate = best; Vec3 at = Nav.nodes[best].position; Mark = at + Vec3.Up * 0.5f; Sound("slam", at + Vec3.Up * 2, 0.8f, 40, 0.8f); int n = Math.Max(2, (int)Math.Round((3 + Math.Min(3, Wave / 3)) * hard.supplies)); ItemKind[] all = { ItemKind.Flare, ItemKind.Distraction, ItemKind.Lockdown, ItemKind.Decoy, ItemKind.Medkit, ItemKind.Stabiliser, ItemKind.MotionDetector };
            Arms(at); for (int i = 0; i < n; i++) { float a = i * Mathx.Tau / n; m.Spawn(i == 0 ? ItemKind.Distraction : i == 1 && me.health < 60 ? ItemKind.Medkit : all[rng.Range(0, all.Length)], at + new Vec3((float)Math.Cos(a) * 0.35f, 0.5f, (float)Math.Sin(a) * 0.35f), a); } for (int i = 0; i < 3; i++) { float a = i * 2.1f + 1; m.Spawn((ItemKind)((int)ItemKind.MatParts + rng.Range(0, 6)), at + new Vec3((float)Math.Cos(a) * 0.6f, 0.4f, (float)Math.Sin(a) * 0.6f), a); }
        }
        /// <summary>Something to fight with: another one every third time, and rounds every time.</summary>
        void Arms(Vec3 at)
        {
            ItemKind[] order = { ItemKind.FlareGun, ItemKind.Baton, ItemKind.BoltGun, ItemKind.Axe, ItemKind.Disperser, ItemKind.Pulser, ItemKind.Pipe, ItemKind.Staff }; var give = new List<ItemKind>(); if (Wave % 2 == 0) give.Add(order[Wave / 2 % order.Length]); foreach (var h in me.hip) Rounds_(h.kind); for (int h = 0; h < 2; h++) if (me.Item(h) >= 0) Rounds_(S.items[me.Item(h)].kind); if (Wave % 2 == 0) Rounds_(give[0]);
            void Rounds_(ItemKind k) { Weapon w = Weapon.Of(k); if (w == null || !w.Fires || w.ammo < 0 || give.Count > 4) return; give.Add(k == ItemKind.Disperser ? (ItemKind)((int)ItemKind.CartDaze + rng.Range(0, 4)) : Weapon.ItemOf((Ammo)w.ammo)); }
            for (int i = 0; i < give.Count; i++) { float a = i * 1.25f + 0.4f; m.Spawn(give[i], at + new Vec3((float)Math.Cos(a) * 0.8f, 0.35f, (float)Math.Sin(a) * 0.8f), a, Match.Charges(give[i])); }
        }
        /// <summary>With every wave something breaks for good.</summary>
        readonly HashSet<Zone> dark = new HashSet<Zone>(); float water; void Decay()
        {
            if (arena.water) water = Math.Min(1, water + 0.2f); broken++; var doors = level.devices.FindAll(d => d.kind == DeviceKind.Door && rooms.Contains(d.room) && !S.devices[d.id].Has(DeviceFlags.Broken) && !S.devices[d.id].Has(DeviceFlags.Locked)); Room r = level.rooms[Nav.nodes[floor[rng.Range(0, floor.Count)]].room]; Vec3 top = r.box.Center.WithY(r.box.max.y - 0.4f); switch (broken % 5)
            {
                case 1: if (doors.Count > 0) { DeviceDef d = doors[rng.Range(0, doors.Count)]; S.devices[d.id].Set(DeviceFlags.Broken, true); m.Say(EventKind.DoorBroken, -1, d.id, d.position); News("A door has given way", "door"); } break;
                case 2: { Zone z = level.Find(arena.start).zone; foreach (int x in rooms) if (!dark.Contains(level.rooms[x].zone)) { z = level.rooms[x].zone; break; } if (dark.Add(z)) { Power(z, false); News("The mains are gone here", "power"); } break; }
                case 3: m.AddHazard(HazardKind.Gas, top, 2.2f, 400, -1, r.id); m.Say(EventKind.GasLeak, -1, r.id, top, 400); News("Gas in " + r.title, "warn"); break; case 4: m.AddHazard(HazardKind.Arc, r.box.Center.WithY(r.box.min.y + 0.6f), 1, 400, -1, r.id); News("Live cables in " + r.title, "power"); break;
                default: for (int i = 0; i < 3; i++) m.AddHazard(HazardKind.SporePatch, Nav.nodes[floor[rng.Range(0, floor.Count)]].position + Vec3.Up * 0.05f, 1.6f, 400); News("It has begun to grow in here", "spore"); break;
            }
        }

        protected override void Run(float dt)
        {
            S.flood = Mathx.MoveTowards(S.flood, water, dt / 30); if (me.life == Life.Active) { Unhurt = me.health < health - 0.5f ? 0 : Unhurt + dt; best = Math.Max(best, Unhurt); } health = me.health; topSpeed = Math.Max(topSpeed, me.pose.velocity.FlatLength); for (int i = fleeing.Count - 1; i >= 0; i--) { Actor a = fleeing[i]; if (!a.used || Hidden(a.pose.head) && Vec3.Distance(a.pose.head, me.pose.head) > 7 || (gone.TryGetValue(a.index, out float t) ? gone[a.index] = t - dt : gone[a.index] = 14) <= 0) { Remove(a); gone.Remove(a.index); fleeing.RemoveAt(i); } }
            if (Resting) { calm -= dt; Progress = Mathx.Clamp01(calm / 24); if (Mark != null && Near(Mark.Value, 1.4f)) Mark = null; if (calm <= 0 && me.life == Life.Active) Start(); return; }
            Left -= dt; Progress = boss != null && !boss.Dead ? boss.Left : Mathx.Clamp01(Left / Whole); int here = 0; foreach (HunterBrain h in Hunters) if (!fleeing.Contains(h.Body)) here++;
            if (coming.Count > 0 && (nextIn -= dt) <= 0 && here < 5 && me.life == Life.Active) { if (Enter(coming[0])) { here++; coming.RemoveAt(0); nextIn = How == Manner.Pack ? 0.5f : Mathx.Lerp(9, 4, Mathx.Clamp01(Wave / 12f)); } else nextIn = 1; }
            // Nobody gets away from this by leaving: whoever is outside is known.
            Room r = level.RoomAt(me.pose.head); outside = r != null && !rooms.Contains(r.id) ? outside + dt : 0; if ((tellIn -= dt) <= 0) { tellIn = How == Manner.Rush ? 5 : How == Manner.Ambush ? 24 : 13; foreach (HunterBrain h in Hunters) { if (fleeing.Contains(h.Body) || h.State >= HunterState.Chase) continue; if (How == Manner.Rush || outside > 6) h.Set(me); else if (h.SeenAgo > 9) h.Nudge(me.pose.head + new Vec3(rng.Range(-4f, 4f), 0, rng.Range(-4f, 4f))); } }
            if (coming.Count == 0 && here == 0 && !cleared) { cleared = true; News("Wave " + Wave + ": driven off", "star"); save.xp += 30; Gained += 30; Rest(26); } else if (Left <= 0 && me.life == Life.Active) Rest(20);
        }
        readonly Dictionary<int, float> gone = new Dictionary<int, float>(); float best;
        /// <summary>One of them comes in: out of sight, and not from right behind.</summary>
        bool Enter(Creature c)
        {
            if (How >= Manner.Prototype) { Vec3 to = me.pose.head; float far = -1; foreach (int i in floor) { Vec3 p = Nav.nodes[i].position + Vec3.Up; float d = Vec3.Distance(p, me.pose.head); if (d > far && d < 30 && Nav.nodes[i].headroom > 1.5f && Nav.nodes[i].clear > 0.4f && Hidden(p)) { far = d; to = Nav.nodes[i].position; } } if (far < 8) return false; boss = new Boss(this, How == Manner.Prototype ? Variant.Prototype : Variant.Abomination, arena.rooms).WithAll(3).Stand(to, 0); if (boss.Body == null) { boss = null; return false; } boss.Hinted = h => Help = h; boss.Wake(); return true; }
            Vec3 e = me.pose.head; int at = -1; float top = -99; for (int k = 0; k < 60; k++) { int i = floor[rng.Range(0, floor.Count)]; Vec3 p = Nav.nodes[i].position + Vec3.Up * 0.8f; float d = Vec3.Distance(p, e); if (d < 9 || !Hidden(p) || c == Creature.Brute && (Nav.nodes[i].clear < 0.4f || Nav.nodes[i].headroom < 1.4f)) continue; float s = -Math.Abs(d - 20) * 0.2f + rng.Range(0f, 3f) + (Vec3.Dot((p - e).Normalized, me.pose.headRot.Forward) > -0.2f ? 2 : 0); if (s > top) { top = s; at = i; } } if (at < 0) return false;
            Variant kin = Wave < 5 || How == Manner.Warden ? Variant.None : Strange(new Director.Role { kind = c }); Actor a = Release(c, Nav.nodes[at].position, rng.Range(0, 6f), false, kin); if (a == null) return false; a.look = Wave > 6 && rng.Chance(0.12f) ? (byte)rng.Range(1, 3) : (byte)0; tough[a.index] = c == Creature.Warden ? 3 : c == Creature.Brute || Wave > 6 ? 2 : 1; HunterBrain h = Brain(a); if (How == Manner.Rush || How == Manner.Pack || How == Manner.Siege && c == Creature.Brute) h?.Set(me); Sound(c == Creature.Brute ? "groan" : "vent", Nav.nodes[at].position, 1, 40); return true;
        }
        protected override void Happened(in GameEvent e)
        {
            base.Happened(e); if (e.kind == EventKind.Died && e.actor >= 0 && (tough.Remove(e.actor) || boss != null && boss.Body == m.Actors[e.actor])) { Beaten++; save.xp += 25; Gained += 25; return; } if (e.kind != EventKind.Stunned || e.actor < 0 || !tough.TryGetValue(e.actor, out int left)) return; Actor a = m.Actors[e.actor]; if (!a.used || fleeing.Contains(a)) return; if (left > 1) { tough[e.actor] = left - 1; return; }
            tough.Remove(e.actor); Beaten++; save.xp += 15; Gained += 15; HunterBrain h = Brain(a); h?.Leave(me.pose.head, 60); fleeing.Add(a); News(Beast.Of(a.creature).name + " driven off", "check");
        }
        protected override void End(Outcome o, string why)
        {
            if (Result != Outcome.None) return; base.End(o, why); Unhurt = best; int held_ = Math.Max(0, Resting ? Wave : Wave - 1); save.Count(SoloStat.Stands); save.Count(SoloStat.Time, (int)clock); if (Wave > 0) Place = save.Enter(new StandRecord { arena = (byte)Math.Min(plan.arena, 255), wave = (byte)Math.Min(held_, 255), difficulty = (byte)plan.difficulty, downed = (ushort)Beaten, time = clock, unhurt = best }); wantsSave = true;
        }
        /// <summary>How many waves were held to the end; how many were driven off for each thing that was used; how fast one ran at best.</summary>
        public int Held => Math.Max(0, Resting ? Wave : Wave - 1); public float Thrift => Used == 0 ? Beaten : (float)Beaten / Used; public float Fastest => topSpeed;
        public override void Escaped(float near) { base.Escaped(near); Noticed++; }
        protected override void Over(float dt) { if (Since > 3.5f) m.FinishSolo(); }
    }
}
