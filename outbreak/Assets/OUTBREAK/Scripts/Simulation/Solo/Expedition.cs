using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// One depth of an expedition. The place is built, the rest is laid out afresh: where one comes in, what has to be done and where, which doors are
    /// barred, what goes wrong on the way. Only places that somebody on foot can reach from the entrance are ever used, and no door is barred that
    /// would cut one of them off.
    /// </summary>
    public sealed partial class Expedition : Solo
    {
        public readonly Contract contract; public readonly Sector sector; readonly HashSet<int> rooms = new HashSet<int>(); readonly List<int> open = new List<int>(); readonly PathAgent legs = new PathAgent { height = 0.7f }; PathFinder paths; NavGraph Nav => m.place.nav;
        /// <summary>What there is to do here, and at which of it one is.</summary>
        public readonly Assignment[] tasks; public int Step_ { get; private set; } public int Count { get; private set; } public int Need_ { get; private set; } public bool BonusDone { get; private set; } public int Gained { get; private set; } public Vec3 Out { get; private set; } public string OutName { get; private set; } = "";
        readonly List<Vec3> marks = new List<Vec3>(); readonly List<int> things = new List<int>(); Actor prey; public Actor Prey => Step_ < tasks.Length && tasks[Step_] == Assignment.Organism ? prey : null; Vec3 trail; float shy, trailIn, hum, eventIn = 75, stay, lowest = 100; float askIn, late, armIn; string OutNode = ""; int hits; Companion lost; bool found, cacheTaken; int cache = -1, beacon = -1; string[] switches = new string[0];

        public Expedition(Match m, SoloPlan plan) : base(m, plan) { contract = plan.contract ?? new Contract(); sector = contract.Where; tasks = contract.Tasks; rng = new Rng(contract.seed * 7 + contract.depth * 977u + 11); }

        protected override float Odd(Director.Role r) => contract.Has(Modifier.Unknown) && r == director.cast[0] ? 1 : contract.depth < 2 ? 0 : Math.Min(0.7f, 0.15f + 0.08f * contract.depth + 0.06f * contract.difficulty);

        protected override bool Wild => true;
        protected override bool Cuts(int device) { if (paths == null || begun < 0) return true; DeviceNow n = S.devices[device]; float was = n.value; int all = open.Count; n.value = 1; Reachable(begun); bool cut = float.IsInfinity(paths.CostTo(ends)) || open.Count < all * 0.985f; n.value = was; Reachable(begun); return cut; }
        int begun = -1, ends = -1;

        // ---- laying it out

        public override void Prepare() { base.Prepare(); S.tasks[0].code = 20; if (contract.Has(Modifier.Blackout)) S.power = 0; }
        public override void Begin()
        {
            base.Begin(); foreach (string r in sector.rooms) rooms.Add(level.Find(r).id); me.health = Math.Max(45, contract.health); me.infection = Math.Min(0.6f, contract.infection); Equip(contract.kit);
            // Everything within stands as if somebody had left in a hurry; everything around it is shut.
            foreach (DeviceDef d in level.devices)
            {
                bool inside = rooms.Contains(d.room), both = inside && (d.room2 < 0 || rooms.Contains(d.room2)); DeviceNow n = S.devices[d.id]; switch (d.kind)
                {
                    case DeviceKind.Shutter: n.Set(DeviceFlags.Locked, !both); n.value = both ? rng.Chance(0.25f) && d.name != "hatch_alpha" ? 0.55f : 1 : 0; n.goal = -1; break;
                    case DeviceKind.Door: n.Set(DeviceFlags.Locked, d.room >= 0 && d.room2 >= 0 && rooms.Contains(d.room) != rooms.Contains(d.room2)); n.value = both && rng.Chance(0.3f) ? 1 : 0; break;
                    case DeviceKind.VentCover: n.Set(DeviceFlags.Locked, false); break; case DeviceKind.BlastDoor: n.value = 0; n.Set(DeviceFlags.Locked, true); break;
                    case DeviceKind.Socket: if (d.group >= 0 && d.name.StartsWith("gen_", StringComparison.Ordinal)) { n.holds = d.accepts; n.Set(DeviceFlags.Done, true); } break;
                }
            }
            m.place.Follow(S, true); paths = new PathFinder(Nav); legs.device = i => { DeviceNow n = S.devices[i]; if (level.devices[i].kind == DeviceKind.Pane || level.devices[i].kind == DeviceKind.GrowthNode && n.value > 0.3f) return float.PositiveInfinity; return n.Has(DeviceFlags.Locked) && n.value < 0.6f ? float.PositiveInfinity : 0; };
            string from = sector.starts[rng.Range(0, sector.starts.Length)]; int start = Middle(from); var outs = new List<string>(sector.exits); outs.Remove(from); rng.Shuffle(outs); string to = outs[0]; Reachable(start); int end = -1; foreach (string e in outs) { int k = Middle(e); if (k >= 0 && !float.IsInfinity(paths.CostTo(k))) { end = k; to = e; break; } } if (end < 0) { end = Farthest(start); to = level.rooms[Nav.nodes[end].room].name; }
            begun = start; ends = end; Bar(start, end); Reachable(start); Out = Nav.nodes[end].position + Vec3.Up * 0.9f; OutName = level.Find(to).title; OutNode = to; Vec3 at = Nav.nodes[start].position + Vec3.Up * 0.9f; m.Warp(me, at, Toward(start, end)); Item b = m.Spawn(ItemKind.Flare, Out + Vec3.Down * 0.8f, 0); if (b != null) { b.active = true; b.timer = 60000; b.asleep = true; beacon = b.index; }
            int hunters = 1 + (contract.depth - 1) / 2 + hard.hunters + (contract.Has(Modifier.Failure) ? 2 : 0); hunters = Math.Min(5, hunters); director.pressure = 0.75f + 0.12f * Math.Min(6, (int)contract.depth); var kinds = new List<Creature>(sector.kinds); string[] names = sector.rooms; for (int i = 0; i < hunters; i++) { Creature c = contract.depth >= 4 && i == hunters - 1 && rng.Chance(0.5f) ? Creature.Warden : kinds[(i + rng.Range(0, kinds.Count)) % kinds.Count]; Director.Role r = director.Cast(c, 18 + i * 32 + rng.Range(0f, 14f), null, names); if (rng.Chance(0.1f) || contract.Has(Modifier.Unknown) && i == 0) r.look = (byte)rng.Range(1, 3); }
            if (contract.Has(Modifier.Silent)) director.ambient = false; mayBlink = !contract.Has(Modifier.Blackout); Supply((int)((8 + rooms.Count / 2) * (contract.Has(Modifier.Low) ? 0.35f : 1)), r => rooms.Contains(r.id)); if (contract.Extra == Bonus.Cache) { int c = Place_(2.5f, 14, true); if (c >= 0) { Item it = m.Spawn(ItemKind.Module, Nav.nodes[c].position + Vec3.Up * 0.2f, rng.Range(0, 6f), 9); if (it != null) cache = it.index; } }
            Rack(start); if (contract.Meets) Cage(start, end); Along(start); News("DEPTH " + contract.depth + ": " + sector.name, "down"); Next();
        }
        /// <summary>Somebody has left something to fight with where one comes in, another one with every depth, and rounds for what one has.</summary>
        void Rack(int start)
        {
            var kinds = new List<ItemKind> { ItemKind.Pipe, ItemKind.Baton, ItemKind.FlareGun, ItemKind.Disperser, ItemKind.BoltGun, ItemKind.Axe }; if (contract.depth >= 3) kinds.Add(ItemKind.Staff); if (contract.depth >= 4) kinds.Add(ItemKind.Pulser); kinds.RemoveAll(k => me.hip[0].kind == k || me.hip[1].kind == k || m.Carries(me, k) >= 0); ItemKind w = contract.depth == 1 ? new[] { ItemKind.FlareGun, ItemKind.Baton, ItemKind.BoltGun }[rng.Range(0, 3)] : kinds[rng.Range(0, kinds.Count)];
            var near = new List<int>(); Nav.Around(Nav.nodes[start].position, 2.6f, 0.6f, 1.4f, near); near.RemoveAll(i => float.IsInfinity(paths.CostTo(i)) || Vec3.Distance(Nav.nodes[i].position, Nav.nodes[start].position) < 0.8f); rng.Shuffle(near); var give = new List<ItemKind> { w }; void Rounds_(ItemKind k) { Weapon x = Weapon.Of(k); if (x == null || !x.Fires || x.ammo < 0 || k == ItemKind.Pulser) return; give.Add(k == ItemKind.Disperser ? (ItemKind)((int)ItemKind.CartDaze + rng.Range(0, 4)) : Weapon.ItemOf((Ammo)x.ammo)); } Rounds_(w); foreach (var h in me.hip) if (h.kind != w) Rounds_(h.kind); for (int i = 0; i < give.Count && i < near.Count; i++) m.Spawn(give[i], Nav.nodes[near[i]].position + Vec3.Up * 0.1f, rng.Range(0, 6f), Match.Charges(give[i]));
        }
        int Middle(string room) { Room r = level.Find(room); Vec3 c = r.box.Center.WithY(r.box.min.y + 0.2f); int best = -1; float d = 1e9f; for (int i = 0; i < Nav.Count; i++) if (Nav.nodes[i].room == r.id) { float x = Vec3.SqrDistance(Nav.nodes[i].position, c) + Math.Abs(Nav.nodes[i].position.y - c.y) * 4; if (x < d && Nav.nodes[i].headroom > 1) { d = x; best = i; } } return best; }
        void Reachable(int start) { open.Clear(); paths.Flood(start, legs, 400); for (int i = 0; i < Nav.Count; i++) if (rooms.Contains(Nav.nodes[i].room) && !float.IsInfinity(paths.CostTo(i)) && Nav.nodes[i].headroom > 0.9f) open.Add(i); }
        int Farthest(int start) { int best = start; float d = -1; foreach (int i in open) if (paths.CostTo(i) > d) { d = paths.CostTo(i); best = i; } return best; }
        float Toward(int a, int b) { Vec3 d = Nav.nodes[b].position - Nav.nodes[a].position; var way = new List<int>(); Nav.Around(Nav.nodes[a].position, 5, 1, 1, way); float top = -99; Vec3 best = d; foreach (int i in way) { float s = paths.CostTo(i); if (float.IsInfinity(s) || !m.place.world.CanSee(Nav.nodes[a].position + Vec3.Up * 0.8f, Nav.nodes[i].position + Vec3.Up * 0.8f)) continue; if (s > top) { top = s; best = Nav.nodes[i].position - Nav.nodes[a].position; } } return (float)Math.Atan2(best.x, best.z); }
        /// <summary>Some doors do not open today. Never one that is needed.</summary>
        void Bar(int start, int end)
        {
            var doors = new List<DeviceDef>(); foreach (DeviceDef d in level.devices) if (d.kind == DeviceKind.Door && rooms.Contains(d.room) && rooms.Contains(d.room2)) doors.Add(d); rng.Shuffle(doors); Reachable(start); HashSet<int> Halls() { var h = new HashSet<int>(); foreach (int i in open) h.Add(Nav.nodes[i].room); return h; } int all = open.Count, halls = Halls().Count, bars = Math.Min(3, doors.Count / 3 + 1); foreach (DeviceDef d in doors) { if (bars <= 0) break; DeviceNow n = S.devices[d.id]; float was = n.value; n.value = 0; n.Set(DeviceFlags.Locked, true); Reachable(start); if (float.IsInfinity(paths.CostTo(end)) || open.Count < all * 0.985f || Halls().Count < halls) { n.Set(DeviceFlags.Locked, false); n.value = was; } else bars--; }
        }
        /// <summary>A place on the floor that can be reached: away from everything already chosen, at least so many metres of way from the entrance. -1 if there is none.</summary>
        int Place_(float apart, float way, bool far = false) { int best = -1; float top = -1e9f; for (int k = 0; k < 90 && open.Count > 0; k++) { int i = open[rng.Range(0, open.Count)]; float c = paths.CostTo(i); Vec3 p = Nav.nodes[i].position; if (c < way && k < 60 || Nav.nodes[i].headroom < 1.2f && k < 60) continue; float near = Vec3.Distance(p, Out) < 3 ? -20 : 0; foreach (Vec3 q in marks) near += Math.Min(0, (Vec3.Distance(p, q) - 9) * 2); Room r = level.rooms[Nav.nodes[i].room]; Vec3 mid = r.box.Center; float wall = Math.Min(3, Vec3.FlatDistance(p, mid)); if (r.id == caged) near -= 60; float s = near + rng.Range(0f, 6f) + (far ? c * 0.3f : 0) + wall * 0.4f - (r.style == RoomStyle.Duct ? 4 : 0); if (s > top) { top = s; best = i; } } if (best >= 0) marks.Add(Nav.nodes[best].position); return best; }

        // ---- somebody who has said yes

        /// <summary>Whoever has agreed to come along stands beside the player. They can be hurt, and they can be left behind.</summary>
        void Along(int start) { Soul s = book.souls.Find(x => !x.Beast && x.fate == Fate.Along); if (s == null) return; (uint look, ushort head, ushort back) = Story.LookOf(s); int n = Nav.Nearest(Nav.nodes[start].position - Vec3.FromYaw(me.pose.headRot.Yaw) * 1.3f, 2, 0.6f, 1.5f); Companion c = Meet(s.name, look, head, back, Nav.nodes[n >= 0 ? n : start].position + Vec3.Up * 0.9f, me.pose.headRot.Yaw); if (c == null) return; Ensoul(c, s); c.exposed = c.mayWait = true; c.Follow(); }
        /// <summary>Who went with the player into the dark, and who came out of it. The others will hear of it.</summary>
        void Reckon(bool won)
        {
            foreach (Companion c in people) { Soul s = c.soul; if (s == null) continue; bool up = c.Body.life == Life.Active, near = Vec3.Distance(c.Body.pose.head, me.pose.head) < 12; if (won && !up) { s.fate = Fate.Lost; News(s.name + " did not come back", "skull"); foreach (Soul o in book.souls) if (!o.Beast && o != s && (o.fate == Fate.Refuge || o.fate == Fate.Along)) { o.mind.Told(new Episode { what = Deed.LeftBehind, who = You, whom = s.id, place = Here, when = book.Now, weight = 90, feeling = -70 }, Chronicle.Nobody, book.Now); o.mind.Feel(You, Tie.Trust, -0.08f); } continue; }
                if (won) { s.mind.Live(Deed.Explored, book.Now, You, s.id, Here, 45, 30, contract.depth); s.mind.Feel(You, Tie.Trust, near ? 0.08f : 0.02f); s.mind.Feel(You, Tie.Loyalty, 0.08f); s.mind.Feel(You, Tie.Familiarity, 0.1f); if (c == lost) s.fate = book.souls.Exists(o => o != s && !o.Beast && o.fate == Fate.Along) ? Fate.Refuge : s.fate; } else { s.fate = Fate.Refuge; s.mind.Live(Deed.SawFall, book.Now, You, s.id, Here, 60, -50); } }
        }

        // ---- what has to be done

        void Next()
        {
            Count = 0; Brings = ItemKind.None; Mark = null; Want(); if (Step_ >= tasks.Length) { Order = "Go to the signal light: " + OutName + "."; Help = "Nothing else to do here. Unless you want to look round."; Mark = Out; m.Say(EventKind.TaskOpened, -1, 0, Vec3.Zero, (int)TaskKind.Story, 9); return; }
            things.Clear(); marks.Clear(); Assignment a = tasks[Step_]; int n = 3; float way = 10; switch (a)
            {
                case Assignment.Samples: { Order = "Take three samples."; Help = "Tubes, about as long as a finger. They glow a little."; ItemKind[] k = { ItemKind.SampleA, ItemKind.SampleB, ItemKind.SampleC }; for (int i = 0; i < 3; i++) Lay(k[i], way); n = things.Count; break; }
                case Assignment.Files: { Order = "Find three files."; Help = "Paper, mostly. Somebody left in a hurry."; var l = new List<Find>(Outbreak.Simulation.Find.In(10 + (int)contract.route)); rng.Shuffle(l); l.Sort((x, y) => save.Found(x.id).CompareTo(save.Found(y.id))); for (int i = 0; i < 3; i++) Lay(ItemKind.Note, way, l[i % l.Count].id); n = things.Count; break; }
                case Assignment.Prototype: Order = "Find the prototype and bring it to the signal light."; Help = "It hums. They can hear that."; Lay(ItemKind.Module, 16, 1); n = 1; break;
                case Assignment.Power: { Order = "Bring the power back."; Help = "It takes time, and it is loud."; var l = new List<string>(); foreach (string s in sector.power) { DeviceDef d = level.Device(s); int k = Nav.Nearest(d.position + d.Facing * 0.5f, 1.4f, 1, 2.6f); if (k >= 0 && !float.IsInfinity(paths.CostTo(k)) && !Done(s)) l.Add(s); } if (l.Count == 0) { Step_++; Next(); return; } switches = l.ToArray(); if (l.Count > 0) foreach (int r in rooms) Power(level.rooms[r].zone, false); foreach (string s in switches) if (level.devices[Dev(s)].kind == DeviceKind.Breaker) S.devices[Dev(s)].value = 0;
                    foreach (string s in switches) if (s.StartsWith("gen_", StringComparison.Ordinal)) { DeviceNow sock = Now(s.Replace("_crank", "_socket")); sock.holds = ItemKind.None; sock.Set(DeviceFlags.Done, false); Lay(ItemKind.FuelCell, 8); Help = "One of the generators is empty. A cell for it lies somewhere here."; break; } n = switches.Length; Ask(); break; }
                case Assignment.Sensors: Order = "Put a motion sensor on each of the three marks."; Help = "They lie where you came in. Set one down close to the mark."; for (int i = 0; i < 3; i++) Place_(4, way); while (marks.Count > 3) marks.RemoveAt(0); n = marks.Count; for (int i = 0; i < n; i++) if (belt.Count < Pockets) belt.Add((ItemKind.MotionDetector, Match.Charges(ItemKind.MotionDetector))); else m.Spawn(ItemKind.MotionDetector, me.pose.head + me.pose.headRot.Forward.Flat.Normalized * 0.7f + Vec3.Down * 0.4f, 0); Help = "They are on your belt. Set one down close to the mark."; Brings = ItemKind.MotionDetector; break;
                case Assignment.Rescue: { Order = "Somebody is still down here. Find them."; Help = "They will come along on their own feet."; int k = Place_(2, 18, true); var names = new List<string> { "DR. HALE", "PIOTR", "NURSE ADEYEMI", "SAMIRA", "OLD KONRAD", "DR. LINDEN", "YUSUF", "MR. BRANDL", "KATYA", "JONAS" }; names.RemoveAll(x => book.souls.Exists(s => s.name == x)); if (names.Count == 0) names.Add("SOMEBODY"); if (k < 0) { Step_++; Next(); return; } lost = Meet(names[rng.Range(0, names.Count)], (uint)rng.Range(1, 1 << 24), (ushort)rng.Range(0, 6), (ushort)rng.Range(0, 5), Nav.nodes[k].position + Vec3.Up * 0.9f, rng.Range(0, 6f)); found = false; if (lost == null) { Step_++; Next(); return; } lost.Stay(); lost.exposed = false; n = 1; break; }
                default: { Order = "One of them has to go."; Help = "Stun it three times: fire, a flash, anything heavy thrown hard, a charge into a wall."; hits = 0; prey = null; n = 3; foreach (ItemKind k in new[] { ItemKind.Flare, ItemKind.Distraction, ItemKind.Distraction, ItemKind.Flare }) if (belt.Count < Pockets) belt.Add((k, Match.Charges(k))); foreach (ItemKind k in new[] { ItemKind.Flare, ItemKind.Distraction, ItemKind.Decoy }) { int at = Place_(3, 6); if (at >= 0) m.Spawn(k, Nav.nodes[at].position + Vec3.Up * 0.1f, 0); } break; }
            }
            Need_ = Math.Max(1, n); m.Say(EventKind.TaskOpened, -1, 0, Vec3.Zero, (int)TaskKind.Story, Step_);
        }
        void Lay(ItemKind k, float way, int charge = -1) { int i = Place_(4, way); if (i < 0) return; Item it = m.Spawn(k, Nav.nodes[i].position + Vec3.Up * 0.12f, rng.Range(0, 6f), charge >= 0 ? (byte)charge : Match.Charges(k)); if (it != null) things.Add(it.index); }
        /// <summary>The machines that are still to be worked: first the empty socket, then its crank.</summary>
        void Ask() { var l = new List<string>(); foreach (string s in switches) if (!Done(s)) { string k = s.Replace("_crank", "_socket"); l.Add(s.StartsWith("gen_", StringComparison.Ordinal) && !Done(k) ? k : s); } Want(l.ToArray()); }
        void Complete() { m.Say(EventKind.TaskDone, me.index, 0, me.pose.head, 1); Sound("sting_task", me.pose.head, 0.8f, 20); News(Contract.Name(tasks[Step_]) + ": done", "check"); Step_++; director.Mark(me.pose.head); Next(); }

        public override bool Pick(Actor a, Item it)
        {
            if (a != me) return false; if (it.index == beacon) return true; if (it.index == cache) { cacheTaken = true; cache = -1; for (int i = 0; i < 4; i++) contract.haul[rng.Range(0, 6)]++; contract.xp += 60; News("A case of supplies", "star"); m.Say(EventKind.ItemTaken, a.index, it.index, it.position); Vanish(it); return true; }
            if (Recipe.IsMaterial(it.kind)) { Matter w = Recipe.Of(it.kind); int n = 1 + save.Rank(Skill.Scanner); contract.haul[(int)w] += n; News("+" + n + " " + Recipe.NameOf(w), "cell"); m.Say(EventKind.ItemTaken, a.index, it.index, it.position); Vanish(it); return true; }
            if (things.Contains(it.index) && it.kind >= ItemKind.SampleA && it.kind <= ItemKind.SampleC) { things.Remove(it.index); Count++; m.Say(EventKind.ItemTaken, a.index, it.index, it.position); Sound("socket_in", it.position); Vanish(it); return true; }
            if (it.kind == ItemKind.Note) { bool mine = things.Remove(it.index); if (mine) Count++; int f = it.charge; Vec3 at = it.position; Vanish(it); Read(f, at); return true; } return base.Pick(a, it);
        }

        public override void Pulled(string name) { int i = Dev(name); if (Wants(i)) S.devices[i].Set(DeviceFlags.Done, true); }

        // ---- while it runs

        protected override void Run(float dt)
        {
            Caged(dt); Pincer(dt); if (me.life == Life.Active) lowest = Math.Min(lowest, me.health); if (contract.Has(Modifier.Rapid) && me.Up) me.infection = Math.Min(0.97f, me.infection + dt * 0.0022f * InfectionPace); if ((eventIn -= dt) <= 0) { eventIn = rng.Range(70f, 130f) / (0.8f + contract.depth * 0.1f); Trouble(); }
            bool hums = false; foreach (Item i in S.items) if (i.kind == ItemKind.Module && i.charge == 1 && i.where != ItemWhere.Gone && i.holder == me.index) hums = true; foreach (var b in belt) if (b.kind == ItemKind.Module) hums = true; if (hums && (hum -= dt) <= 0) { hum = 4.5f; m.MakeNoise(me.pose.head, 13, me.index); Sound("arc", me.pose.head, 0.35f, 16, 0.6f); }
            if (Step_ >= tasks.Length) { Mark = Out; bool with = lost == null || !lost.Body.used || Vec3.Distance(lost.Body.pose.head, me.pose.head) < 9 || lost.Body.life != Life.Active; if (me.life == Life.Active && Vec3.Distance(me.pose.head, Out) < 2.4f && with) stay += dt; else stay = 0; Progress = stay > 0 ? Mathx.Clamp01(stay / 2) : -1; if (lost != null) { lost.careful = false; if (!with && Vec3.Distance(me.pose.head, Out) < 3) { Help = "Wait for " + lost.Body.name + "."; if ((late += dt) > 8 && (Hidden(lost.Body.pose.head) || late > 20)) { late = 0; Vec3 p = Nav.nodes[Middle(level.RoomAt(me.pose.head)?.name ?? OutNode)].position; m.Warp(lost.Body, p + Vec3.Up * 0.9f, 0); lost.Follow(); } } } if (stay >= 2) End(Outcome.Won, ""); return; }
            Progress = Need_ > 1 ? (float)Count / Need_ : -1; switch (tasks[Step_])
            {
                case Assignment.Samples: case Assignment.Files: Mark = Nearest(); if (Count >= Need_) Complete(); break;
                case Assignment.Prototype: if (Carries(ItemKind.Module)) { Mark = Out; if (Near(Out, 3)) { TakeAway(ItemKind.Module); Complete(); } } else Mark = Nearest(); break;
                case Assignment.Power: Count = 0; foreach (string s in switches) if (Done(s)) Count++; if ((askIn -= dt) <= 0) { askIn = 0.5f; Ask(); } if (Count >= Need_) { if (!contract.Has(Modifier.Blackout)) foreach (int r in rooms) Power(level.rooms[r].zone, true); Complete(); } break;
                case Assignment.Sensors: { Vec3? next = null; float near = 1e9f; Count = 0; foreach (Vec3 p in marks) { bool set = false; foreach (Item i in S.items) if (i.kind == ItemKind.MotionDetector && i.where == ItemWhere.World && Vec3.Distance(i.position, p) < 1.9f) set = true; if (set) { Count++; continue; } float d = Vec3.Distance(p, me.pose.head); if (d < near) { near = d; next = p + Vec3.Up * 0.3f; } } 
                    if (next != null && !Carries(ItemKind.MotionDetector)) { Item loose = null; foreach (Item i in S.items) if (i.kind == ItemKind.MotionDetector && i.where == ItemWhere.World && !marks.Exists(p => Vec3.Distance(i.position, p) < 1.9f)) loose = i; Brings = ItemKind.None; if (loose == null) { if (belt.Count < Pockets) belt.Add((ItemKind.MotionDetector, Match.Charges(ItemKind.MotionDetector))); else m.Spawn(ItemKind.MotionDetector, me.pose.head + me.pose.headRot.Forward.Flat.Normalized * 0.6f + Vec3.Down * 0.3f, 0); } else next = loose.position; Help = "One of the sensors is still lying about."; } else Brings = ItemKind.MotionDetector;
                    Mark = next; if (Count >= Need_) Complete(); break; }
                case Assignment.Rescue: Mark = lost.Body.pose.head; if (!found && Near(lost.Body.pose.head, 2.4f) && m.place.world.CanSee(me.pose.head, lost.Body.pose.head)) { found = true; lost.mayWait = true; lost.Follow(); string[] said = { "You are real. You are real, aren't you? Go on, I'm right behind you.", "I counted the footsteps. Yours are different. Please, go first.", "Don't talk. It listens. Just walk, I'll keep up.", "I had stopped listening for people. Lead the way." }; Speak("", said[rng.Range(0, said.Length)], lost.Body.name, () => lost.Body.pose.head); save.Count(SoloStat.Rescues); Count = 1; Soul who = Ensoul(lost, book.Stranger(lost.Body.name, contract.seed * 13 + contract.depth, lost.Body.look, lost.Body.lookHead, lost.Body.lookBack)); who.fate = Fate.Along; Mark_(who, Deed.Rescued, 95, 80, 0.25f, 0.6f); Complete(); } break;
                default: Hunt(dt); break;
            }
        }
        Vec3? Nearest() { Vec3? best = null; float d = 1e9f; foreach (int i in things) { Item it = S.items[i]; if (it.where == ItemWhere.Gone) continue; float x = Vec3.Distance(it.position, me.pose.head); if (x < d) { d = x; best = it.position; } } return best; }

        /// <summary>One of the creatures is the one. The wrist knows roughly where it was a moment ago.</summary>
        void Hunt(float dt)
        {
            Count = hits; if (prey == null || !prey.used) { foreach (HunterBrain h in Hunters) if (!h.passive) { prey = h.Body; prey.look = prey.look == 0 ? (byte)1 : prey.look; break; } if (prey == null) { foreach (Director.Role r in director.cast) if (!r.Here) { r.wait = Math.Min(r.wait, 4); break; } return; } trailIn = 0; }
            if ((armIn -= dt) <= 0) { armIn = 12; int left = 0; foreach (Item i in S.items) if (i.where != ItemWhere.Gone && !i.active && (i.kind == ItemKind.Distraction || i.kind == ItemKind.Flare || i.kind == ItemKind.Wrench) && (i.holder == me.index || rooms.Contains(level.RoomAt(i.position)?.id ?? -1))) left++; foreach (var k in belt) if (k.kind == ItemKind.Distraction || k.kind == ItemKind.Flare) left++; if (left < 3) { int at = Place_(3, 0); if (at >= 0 && !Sees(Nav.nodes[at].position + Vec3.Up * 0.3f)) m.Spawn(rng.Chance(0.5f) ? ItemKind.Distraction : ItemKind.Flare, Nav.nodes[at].position + Vec3.Up * 0.1f, 0); } }
            if ((trailIn -= dt) <= 0) { trailIn = 7; trail = prey.pose.head; if (director.Dread <= Dread.Unease && (shy += 7) > 42) { shy = 0; Brain(prey)?.Nudge(me.pose.head); } } Mark = trail; if (hits < 3) return; Actor dead = prey; prey = null; Sound("groan", dead.pose.head, 1, 50, 0.7f); m.Say(EventKind.GrowthUp, dead.index, -1, dead.pose.head); Director.Role role = director.cast.Find(r => r.actor == dead); if (role != null) role.wait = 140; Remove(dead); Complete();
        }
        protected override void Happened(in GameEvent e)
        {
            base.Happened(e); if (e.kind == EventKind.Died && prey != null && e.actor == prey.index) hits = 3; if (e.kind == EventKind.Stunned && prey != null && e.actor == prey.index && e.actor >= 0 && Step_ < tasks.Length && tasks[Step_] == Assignment.Organism) { hits++; if (hits < 3) News(hits + " of 3", "check"); }
            if (e.kind == EventKind.DeviceUsed && e.actor == me.index && e.target >= 0 && level.devices[e.target].kind == DeviceKind.Door) director.Mark(level.devices[e.target].position);
        }

        /// <summary>Now and then something fails that has nothing to do with anybody.</summary>
        void Trouble()
        {
            if (director.Hunted) return; Room here = level.RoomAt(me.pose.head); int other = -1; if (here != null) { var l = new List<int>(); foreach (Hole h in here.holes) if (h.other >= 0 && rooms.Contains(h.other)) l.Add(h.other); if (l.Count > 0) other = l[rng.Range(0, l.Count)]; } if (other < 0) return; Room r = level.rooms[other]; Vec3 at = r.box.Center.WithY(r.box.min.y + 0.4f); switch (rng.Range(0, 5))
            {
                case 0: if (S.Powered(here.zone) && !contract.Has(Modifier.Blackout) && !Repaired(here.zone)) { Zone z = here.zone; Power(z, false); back.Add((clock + rng.Range(20f, 40f), z)); News("Power failure", "power"); } break;
                case 1: m.AddHazard(HazardKind.Gas, at.WithY(r.box.max.y - 0.5f), 2, 26, -1, r.id); m.Say(EventKind.GasLeak, -1, r.id, at, 26); break; case 2: m.AddHazard(HazardKind.Alarm, at.WithY(r.box.max.y - 0.4f), 1, 16, -1, r.id); m.Say(EventKind.Alarm, -1, r.id, at, 16); break;
                case 3: m.AddHazard(HazardKind.SporePatch, at.WithY(r.box.min.y + 0.05f), 1.8f, 60, -1, r.id); break; default: foreach (DeviceDef d in level.devices) if (d.kind == DeviceKind.Door && d.room == here.id && rooms.Contains(d.room2) && !S.devices[d.id].Has(DeviceFlags.Locked) && S.devices[d.id].value > 0.5f) { S.devices[d.id].goal = 0; Sound("slam", d.position, 1, 30); break; } break;
            }
        }
        readonly List<(float at, Zone z)> back = new List<(float, Zone)>(); protected override void Ticks() { for (int i = back.Count - 1; i >= 0; i--) if (back[i].at <= clock) { Power(back[i].z, true); back.RemoveAt(i); } }

        protected override void End(Outcome o, string why)
        {
            if (Result != Outcome.None) return; Reckon(o == Outcome.Won); base.End(o, why); contract.time += clock; contract.caught += (ushort)Caught; int before = save.xp; if (o == Outcome.Won)
            {
                BonusDone = contract.Extra switch { Bonus.Unseen => Noticed == 0 && director.TimeInDanger < 0.5f, Bonus.Quick => clock < 360, Bonus.Unhurt => lowest >= Math.Min(99, contract.health) - 0.5f && Caught == 0, _ => cacheTaken }; Gained = contract.Worth + (BonusDone ? (int)(90 * contract.Factor) : 0); contract.xp += Gained; contract.finished++; contract.health = Math.Max(45, me.health); contract.infection = me.infection; contract.kit.Clear(); foreach (var k in belt) if (k.kind != ItemKind.Module) contract.kit.Add(k); for (int h = 0; h < 2; h++) { int i = me.Item(h); if (i >= 0 && (Pocketable(S.items[i].kind) || Weapon.Is(S.items[i].kind)) && S.items[i].kind != ItemKind.Module && contract.kit.Count < 12) contract.kit.Add((S.items[i].kind, S.items[i].charge)); } foreach (var q in me.hip) if (q.kind != ItemKind.None) contract.kit.Add(q); for (int i = 0; i < me.ammo.Length; i++) if (me.ammo[i] > 0) contract.kit.Add((Weapon.ItemOf((Ammo)i), me.ammo[i]));
                save.Count(SoloStat.Expeditions); save.stats[(int)SoloStat.Depths] = Math.Max(save.stats[(int)SoloStat.Depths], contract.depth); save.contract = contract.Deeper();
            }
            else { save.contract = null; contract.Bank(save, 0.5f); save.Count(SoloStat.Failed); Gained = save.xp - before; } save.Count(SoloStat.Time, (int)clock);
        }
        public override void Escaped(float near) { base.Escaped(near); Noticed++; }
        protected override void Over(float dt) { if (Since > (Result == Outcome.Won ? 2 : 3.5f)) m.FinishSolo(); }
    }
}
