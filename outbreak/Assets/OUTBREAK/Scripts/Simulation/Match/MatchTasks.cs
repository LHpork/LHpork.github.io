using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    public sealed partial class Match
    {
        // ---- setting the stage

        PathFinder checker; readonly List<int> around = new List<int>(64); byte darkZones;
        readonly bool[] sealedDoor = new bool[256];
        readonly PathAgent survivorLegs = new PathAgent { radius = 0.2f, height = 0.7f };

        public int Dev(string name) => level.Device(name)?.id ?? -1;
        ushort Ref(string name) { int i = Dev(name); return i < 0 ? (ushort)0xFFFF : (ushort)i; }

        /// <summary>Where the players stand is known: work out what can be reached from there past the doors that are sealed now.</summary>
        void Flood(Vec3 from)
        {
            checker ??= new PathFinder(place.nav); survivorLegs.device = d => state.devices[d].Has(DeviceFlags.Locked) && !state.devices[d].Has(DeviceFlags.Broken) || level.devices[d].name == "shutter_alpha" || level.devices[d].name == "hatch_alpha" ? float.PositiveInfinity : 0; checker.Flood(place.nav.Nearest(from, 4, 2, 4), survivorLegs, 2000);
        }
        bool CanReach(Vec3 p) { place.nav.Around(p, 1.5f, 0.75f, 2.35f, around); foreach (int i in around) if (!float.IsInfinity(checker.CostTo(i))) return true; return false; }
        float CostTo(Vec3 p) { place.nav.Around(p, 1.5f, 0.75f, 2.35f, around); float best = float.PositiveInfinity; foreach (int i in around) best = Math.Min(best, checker.CostTo(i)); return best; }

        void Prepare()
        {
            if (rules.Solo && solo == null) new SoloPlan { mode = rules.mode, level = rules.level }.Attach(this);
            foreach (DeviceDef d in level.devices) { DeviceNow n = state.devices[d.id]; n.value = d.startsOpen ? 1 : 0; n.flags = 0; n.health = Toughness(d.kind); n.holds = ItemKind.None; n.goal = -1; if (d.kind == DeviceKind.GrowthNode) n.value = 0; }
            if (rules.mode == GameMode.Training) { state.power = 0xFF; PrepareTraining(); return; } if (rules.Seek) { PrepareSeek(); return; } if (rules.Solo) { solo?.Prepare(); return; }
            // Which doors stand open and which will not open at all is different every time.
            var closed = new List<int>(); foreach (DeviceDef d in level.devices) if (d.lockable && (d.kind == DeviceKind.Door || d.kind == DeviceKind.Shutter)) { if (rng.Chance(0.3f)) state.devices[d.id].value = 1 - state.devices[d.id].value; closed.Add(d.id); }
            Vec3 home = level.Spots(SpotKind.Survivor)[0].position; state.extraction = rng.Range(0, level.extractions.Count); PickTasks(); rng.Shuffle(closed); int seals = 0;
            foreach (int id in closed)
            {
                if (seals >= 6) break; DeviceNow n = state.devices[id]; float was = n.value; n.value = 0; n.Set(DeviceFlags.Locked, true); Flood(home); if (Solvable()) { seals++; continue; } n.Set(DeviceFlags.Locked, false); n.value = was;
            }
            Flood(home); PlaceItems();
            state.power = 0xFF; darkZones = 0; if (rules.mode == GameMode.Blackout) darkZones = 0xFF; else if (Has(TaskKind.Power)) { var z = new List<Zone> { Zone.Labs, Zone.Containment, Zone.Tunnels, Zone.Reactor, Zone.Extraction, Zone.Security }; rng.Shuffle(z); for (int i = 0; i < 3; i++) darkZones |= (byte)(1 << (int)z[i]); } else if (rng.Chance(0.6f)) darkZones = (byte)(1 << rng.Range(1, 5));
            state.power = (byte)~darkZones; nextEvent = balance.firstEvent + rng.Range(-10f, 25f);
        }

        bool Has(TaskKind k) { for (int i = 0; i < state.taskCount; i++) if (state.tasks[i].kind == k) return true; return false; }

        void PickTasks()
        {
            var kinds = new List<TaskKind> { TaskKind.Power, TaskKind.Samples, TaskKind.Access, TaskKind.Repair, TaskKind.Synthesis, TaskKind.Lockdown }; rng.Shuffle(kinds); if (rules.mode == GameMode.Blackout) { kinds.Remove(TaskKind.Power); kinds.Insert(0, TaskKind.Power); }
            state.taskCount = rules.mode == GameMode.Hunt ? 0 : rules.tasks;
            for (int i = 0; i < state.taskCount; i++)
            {
                TaskNow t = state.tasks[i]; t.kind = kinds[i]; t.done = false; t.open = i < balance.openTasks; t.progress = 0; t.d0 = t.d1 = t.d2 = 0xFFFF; t.code = 0;
                switch (t.kind)
                {
                    case TaskKind.Power:
                        var g = new List<string> { "gen_turbine", "gen_sub", "gen_hub", "gen_freight", "gen_stairs", "gen_server" }; rng.Shuffle(g); t.d0 = Ref(g[0] + "_socket"); t.d1 = Ref(g[1] + "_socket"); t.d2 = Ref(g[2] + "_socket"); t.hint = "Fit fuel cells and crank three generators"; break;
                    case TaskKind.Samples: t.d0 = Ref("vault_SampleA"); t.d1 = Ref("vault_SampleB"); t.d2 = Ref("vault_SampleC"); t.hint = "Bring samples A, B and C to the vault"; break;
                    case TaskKind.Access: t.d0 = Ref("reader_amber"); t.d1 = Ref("palm_west"); t.d2 = Ref("palm_east"); t.hint = "Use both keycards, then hold both palms"; break;
                    case TaskKind.Repair: t.d0 = Ref("repair_Gear"); t.d1 = Ref("repair_Pump"); t.d2 = Ref("repair_Board"); t.hint = "Repair the lift, then turn the valve"; break;
                    case TaskKind.Synthesis: t.d0 = Ref("synth_1"); t.d1 = Ref("synth_2"); t.d2 = Ref("synth_3"); t.code = (byte)rng.Range(0, 6); t.hint = "Read the formula and mix the serum"; break;
                    case TaskKind.Lockdown: t.d0 = Ref("lockdown_reset"); t.code = (byte)rng.Range(1, 15); t.hint = "Set four breakers, then pull RESET"; int mask = t.code; for (int b = 0; b < 4; b++) state.devices[Dev("breaker_" + "abcd"[b])].value = rng.Chance(0.5f) ? 1 : 0; if (BreakerCode() == mask) { int k = Dev("breaker_a"); state.devices[k].value = 1 - state.devices[k].value; } break;
                }
            }
        }
        int BreakerCode() { int c = 0; for (int b = 0; b < 4; b++) if (state.devices[Dev("breaker_" + "abcd"[b])].value > 0.5f) c |= 1 << b; return c; }
        public static ItemKind Nth(ItemKind first, int n) => (ItemKind)((int)first + n);
        /// <summary>The order of the three chemicals: a number from 0 to 5.</summary>
        public static ItemKind ChemAt(int code, int place) { int a = code / 2, b = (a + 1 + code % 2) % 3, c = 3 - a - b; return Nth(ItemKind.ChemRed, place == 0 ? a : place == 1 ? b : c); }

        /// <summary>Everything this match asks for can be reached from where the survivors start.</summary>
        public bool Solvable()
        {
            ExtractionDef e = level.extractions[state.extraction]; if (!CanReach(e.call + Vec3.Up)) return false;
            for (int i = 0; i < state.taskCount; i++) foreach (int d in DevicesOf(state.tasks[i])) if (!CanReach(level.devices[d].position)) return false;
            foreach (string tag in TagsNeeded()) { int n = 0; foreach (Spot s in level.Spots(SpotKind.Item, tag)) if (CanReach(s.position)) n++; if (n < 4) return false; } return true;
        }
        // for tests, for the console of a private match, and for the training
        public bool CheckSolvable() { Flood(level.Spots(SpotKind.Survivor)[0].position); return Solvable(); }
        public void ForceExtraction() => BeginExtraction(false);
        public void Reveal(int item) => found.Add(item);
        IEnumerable<string> TagsNeeded() { if (Has(TaskKind.Power)) yield return "cell"; if (Has(TaskKind.Samples)) yield return "sample"; if (Has(TaskKind.Access)) yield return "card"; if (Has(TaskKind.Repair)) yield return "part"; if (Has(TaskKind.Synthesis)) yield return "chem"; }
        /// <summary>Every machine that belongs to a task.</summary>
        public IEnumerable<int> DevicesOf(TaskNow t)
        {
            if (t.kind == TaskKind.Power) { foreach (ushort d in new[] { t.d0, t.d1, t.d2 }) if (d != 0xFFFF) foreach (DeviceDef x in level.Group(level.devices[d].group)) yield return x.id; }
            else if (t.d0 != 0xFFFF) foreach (DeviceDef x in level.Group(level.devices[t.d0].group)) yield return x.id;
        }

        void PlaceItems()
        {
            List<Spot> Open(SpotKind k, string tag) { List<Spot> l = tag == null ? level.spots.FindAll(s => s.kind == k && s.tag == null) : level.Spots(k, tag); l.RemoveAll(s => !CanReach(s.position)); rng.Shuffle(l); return l; }
            void Lay(List<Spot> at, ref int k, ItemKind kind, byte charge = 1) { if (at.Count == 0) return; Spot s = at[k++ % at.Count]; Spawn(kind, s.position + Vec3.Up * 0.04f, rng.Range(0, Mathx.Tau), charge); }
            // what is needed together never lies together
            List<Spot> Spread(List<Spot> l, int n) { var pick = new List<Spot>(); while (pick.Count < n && l.Count > 0) { Spot best = l[0]; float far = -1; foreach (Spot s in l) { float d = 99; foreach (Spot p in pick) d = Math.Min(d, Vec3.Distance(p.position, s.position)); if (d > far + rng.Range(0f, 14f)) { far = d; best = s; } } pick.Add(best); l.Remove(best); } return pick; }
            int c = 0;
            if (Has(TaskKind.Power)) { var l = Spread(Open(SpotKind.Item, "cell"), 5); c = 0; for (int i = 0; i < 5; i++) Lay(l, ref c, ItemKind.FuelCell); }
            if (Has(TaskKind.Samples)) { var l = Spread(Open(SpotKind.Item, "sample"), 3); c = 0; for (int i = 0; i < 3; i++) Lay(l, ref c, Nth(ItemKind.SampleA, i)); }
            if (Has(TaskKind.Access)) { var l = Spread(Open(SpotKind.Item, "card"), 2); c = 0; for (int i = 0; i < 2; i++) Lay(l, ref c, Nth(ItemKind.KeycardAmber, i)); }
            if (Has(TaskKind.Repair)) { var l = Spread(Open(SpotKind.Item, "part"), 3); c = 0; for (int i = 0; i < 3; i++) Lay(l, ref c, Nth(ItemKind.Gear, i)); }
            if (Has(TaskKind.Synthesis)) { var l = Spread(Open(SpotKind.Item, "chem"), 4); c = 0; for (int i = 0; i < 4; i++) Lay(l, ref c, Nth(ItemKind.ChemRed, i % 3)); }
            List<Spot> gear = Open(SpotKind.Equipment, null), junk = Open(SpotKind.Equipment, "junk"); ItemKind[] kinds = { ItemKind.Stabiliser, ItemKind.Decoy, ItemKind.Flare, ItemKind.Medkit, ItemKind.MotionDetector, ItemKind.Distraction, ItemKind.Lockdown, ItemKind.Flare, ItemKind.Decoy, ItemKind.Stabiliser, ItemKind.Distraction, ItemKind.Medkit };
            // something to fight with: few, never enough for everybody, and always a box of what goes into it
            if (state.mode < GameMode.Story) Racks(gear, junk);
            var used = new HashSet<Vec3>(); foreach (Item it in state.items) if (it.where != ItemWhere.Gone) used.Add(it.position); gear.RemoveAll(s => { foreach (Vec3 u in used) if (Vec3.Distance(u, s.position) < 0.3f) return true; return false; });
            c = 0; for (int i = 0; i < Math.Min(balance.equipment, gear.Count); i++) { ItemKind k = kinds[i % kinds.Length]; Lay(gear, ref c, k, Charges(k)); } c = 0; for (int i = 0; i < Math.Min(balance.junk, junk.Count); i++) Lay(junk, ref c, Nth(ItemKind.Bottle, rng.Range(0, 5)));
            foreach (Spot s in level.spots) if (s.kind == SpotKind.Note) Spawn(ItemKind.Note, s.position, 0, byte.Parse(s.tag.Substring(4)));
        }

        void Racks(List<Spot> gear, List<Spot> junk)
        {
            ItemKind[] arms = { ItemKind.Baton, ItemKind.FlareGun, ItemKind.BoltGun, ItemKind.Disperser }, rounds = { ItemKind.Shells, ItemKind.Bolts, ItemKind.CartDaze, ItemKind.CartClean, ItemKind.Shells, ItemKind.CartSlow, ItemKind.Bolts, ItemKind.Cell }; int people = 0; foreach (Actor a in state.actors) if (a.used) people++; int n = Mathx.Clamp(people / 2, 2, arms.Length); int first = rng.Range(0, arms.Length);
            void Put(ItemKind k, List<Spot> from) { if (from.Count == 0) return; Spot s = from[from.Count - 1]; from.RemoveAt(from.Count - 1); Spawn(k, s.position + Vec3.Up * 0.05f, rng.Range(0, Mathx.Tau), Charges(k)); }
            for (int i = 0; i < n; i++) Put(arms[(first + i) % arms.Length], gear); Put(ItemKind.Pipe, junk); Put(rng.Chance(0.5f) ? ItemKind.Axe : ItemKind.Pipe, junk); for (int i = 0; i < n + 2; i++) Put(rounds[i % rounds.Length], i % 2 == 0 ? junk : gear);
        }

        void OpenChamber() { foreach (string s in new[] { "shutter_alpha", "hatch_alpha" }) { int d = Dev(s); if (d >= 0) { state.devices[d].goal = 1; state.devices[d].rate = 0.45f; } } int g = Dev("shutter_alpha"); if (g >= 0) MakeNoise(level.devices[g].position, 60, -1); }

        // ---- the work

        /// <summary>Puts what a hand holds into a socket, or a card to its reader.</summary>
        void Plug(Actor a, int hand, int i)
        {
            int k = a.Item(hand); if (k < 0 || !InReach(a, i, 0.6f)) return; Item it = state.items[k]; DeviceDef d = level.devices[i]; DeviceNow n = state.devices[i]; if (d.kind != DeviceKind.Socket && d.kind != DeviceKind.CardReader || n.Has(DeviceFlags.Done) || n.holds != ItemKind.None) return; bool chem = d.accepts == ItemKind.ChemRed;
            if (!(chem ? it.kind >= ItemKind.ChemRed && it.kind <= ItemKind.ChemBlue : it.kind == d.accepts) || !Wanted(i)) { Say(EventKind.SocketWrong, a.index, i, d.position); return; }
            a.tasks++; Say(EventKind.SocketFilled, a.index, i, d.position, (int)it.kind); MakeNoise(d.position, balance.noiseDevice, a.index); n.holds = it.kind; if (d.kind == DeviceKind.CardReader) { n.Set(DeviceFlags.Done, true); n.value = 1; Spend(it); CardRead(i); return; }
            a.Hold(hand, -1); it.where = ItemWhere.Socket; it.holder = -1; it.socket = i; it.position = d.position; it.rotation = Quat.FromYaw(d.yaw); it.active = false; n.item = k; if (!chem) n.Set(DeviceFlags.Done, true);
        }
        /// <summary>Whether a socket has a purpose in this match: some generators are only wrecks.</summary>
        public bool Wanted(int device) { if (solo != null) return solo.Wants(device); for (int i = 0; i < state.taskCount; i++) if (!state.tasks[i].done && state.tasks[i].open) foreach (int d in DevicesOf(state.tasks[i])) if (d == device) return true; return rules.mode == GameMode.Training; }

        void CardRead(int i) { if (solo == null && level.devices[i].name == "reader_teal") { int s = Dev("shutter_cells"); if (s >= 0) { state.devices[s].Set(DeviceFlags.Locked, false); state.devices[s].goal = 1; } } }
        bool CrankReady(int crank) { if (level.devices[crank].group < 0) return true; foreach (DeviceDef d in level.Group(level.devices[crank].group)) if (d.kind == DeviceKind.Socket) return state.devices[d.id].Has(DeviceFlags.Done); return true; }

        void Pulled(Actor a, int i)
        {
            string name = level.devices[i].name; if (solo != null) { solo.Pulled(name); return; } if (rules.Seek) { PulledSeek(a, i, name); return; }
            if (name == "lockdown_reset") for (int k = 0; k < state.taskCount; k++) { TaskNow t = state.tasks[k]; if (t.kind != TaskKind.Lockdown || t.done || !t.open) continue; if (BreakerCode() == t.code) { state.devices[i].Set(DeviceFlags.Done, true); a.tasks++; Complete(t, a); foreach (DeviceNow n in state.devices) n.Set(DeviceFlags.Locked, false); } else { Say(EventKind.SocketWrong, a.index, i, level.devices[i].position); AddHazard(HazardKind.Alarm, level.devices[i].position, 1, 8, -1, level.devices[i].room); Say(EventKind.Alarm, -1, level.devices[i].room, level.devices[i].position, 8); } }
            if (state.phase == MatchPhase.Extraction && state.extraction >= 0 && level.extractions[state.extraction].lever == i && !state.called && !state.doorsOpen) { state.called = true; state.exitKnown = true; state.callTimer = rules.mode == GameMode.Hunt ? balance.callWait * 0.7f : balance.callWait; a.tasks++; Say(EventKind.ExtractionCalled, a.index, state.extraction, level.devices[i].position, state.callTimer); MakeNoise(level.devices[i].position, 60, -1); }
            else foreach (ExtractionDef e in level.extractions) if (e.lever == i && !state.called && !state.doorsOpen) Say(EventKind.DeviceDenied, a.index, i, level.devices[i].position);
            TrainingPulled(a, i);
        }

        void Pressed(Actor a, int i)
        {
            if (solo != null) { solo.Pressed(level.devices[i].name); return; }
            if (level.devices[i].name != "synth_start") return; for (int k = 0; k < state.taskCount; k++)
            {
                TaskNow t = state.tasks[k]; if (t.kind != TaskKind.Synthesis || t.done || !t.open) continue; bool right = true, full = true; int[] s = { t.d0, t.d1, t.d2 }; for (int p = 0; p < 3; p++) { if (state.devices[s[p]].holds == ItemKind.None) full = false; if (state.devices[s[p]].holds != ChemAt(t.code, p)) right = false; }
                if (!full) { Say(EventKind.DeviceDenied, a.index, i, level.devices[i].position); return; }
                if (right) { foreach (int d in s) { state.devices[d].Set(DeviceFlags.Done, true); if (state.devices[d].item >= 0) Spend(state.items[state.devices[d].item]); } a.tasks++; Complete(t, a); foreach (Actor v in state.actors) if (v.Survivor && v.Up) v.infection = 0; Vec3 at = level.devices[i].position + level.devices[i].Facing * 0.25f + Vec3.Up * 0.1f; Item gift = Spawn(ItemKind.Stabiliser, at); if (gift != null) gift.asleep = false; }
                else { foreach (int d in s) { DeviceNow n = state.devices[d]; n.holds = ItemKind.None; if (n.item >= 0) { Item it = state.items[n.item]; n.item = -1; it.where = ItemWhere.World; it.socket = -1; it.asleep = false; it.velocity = level.devices[d].Facing * 1.6f + Vec3.Up * 2; it.position += level.devices[d].Facing * 0.2f; } } Say(EventKind.SocketWrong, a.index, i, level.devices[i].position); MakeNoise(level.devices[i].position, 28, -1, true); }
            }
        }

        void Complete(TaskNow t, Actor by)
        {
            t.done = true; t.progress = 1; state.finished++; report.tasks.Add((t.kind, rules.length - state.clock)); Vec3 at = t.d0 != 0xFFFF ? level.devices[t.d0].position : Vec3.Zero; Say(EventKind.TaskDone, by?.index ?? -1, t.index, at, (int)t.kind); foreach (Actor m in state.actors) if (m.used && m.Survivor && m.InPlay) Lore(m, m == by ? 60 : 35); for (int i = 0; i < state.taskCount; i++) if (!state.tasks[i].open) { state.tasks[i].open = true; Say(EventKind.TaskOpened, -1, i, Vec3.Zero, (int)state.tasks[i].kind); break; } if (state.phase == MatchPhase.Hunt && state.finished >= state.goal) BeginExtraction(false);
        }

        void StepTasks(float dt)
        {
            for (int i = 0; i < state.taskCount; i++)
            {
                TaskNow t = state.tasks[i]; if (t.done || !t.open) continue; float p = 0;
                switch (t.kind)
                {
                    case TaskKind.Power:
                        int on = 0; foreach (ushort s in new[] { t.d0, t.d1, t.d2 })
                            foreach (DeviceDef d in level.Group(level.devices[s].group))
                            {
                                if (d.kind != DeviceKind.Crank) { if (state.devices[d.id].Has(DeviceFlags.Done)) p += 0.4f; continue; } DeviceNow n = state.devices[d.id]; if (n.value >= 0.995f && !n.Has(DeviceFlags.Done)) { n.Set(DeviceFlags.Done, true); n.value = 1; Actor by = n.holder >= 0 ? state.actors[n.holder] : null; if (by != null) by.tasks++; Say(EventKind.GeneratorOn, by?.index ?? -1, d.id, d.position); MakeNoise(d.position, 34, -1); Restore(); }
                                p += (n.Has(DeviceFlags.Done) ? 1 : n.value * 0.9f) * 0.6f; if (n.Has(DeviceFlags.Done)) on++;
                            }
                        t.progress = p / 3; if (on == 3) { darkZones = 0; if (outage <= 0) state.power = 0xFF; Complete(t, null); } break;
                    case TaskKind.Samples: foreach (ushort s in new[] { t.d0, t.d1, t.d2 }) if (state.devices[s].Has(DeviceFlags.Done)) p++; t.progress = p / 3; if (p >= 3) Complete(t, null); break;
                    case TaskKind.Repair: foreach (ushort s in new[] { t.d0, t.d1, t.d2 }) if (state.devices[s].Has(DeviceFlags.Done)) p++; int valve = Dev("repair_valve"); bool parts = p >= 3; if (!parts) state.devices[valve].value = 0; t.progress = p / 4 + state.devices[valve].value / 4; if (parts && state.devices[valve].value >= 0.995f) { state.devices[valve].Set(DeviceFlags.Done, true); int h = state.devices[valve].holder; if (h >= 0) state.actors[h].tasks++; Complete(t, h >= 0 ? state.actors[h] : null); } break;
                    case TaskKind.Access:
                        bool a = state.devices[Dev("reader_amber")].Has(DeviceFlags.Done), b = state.devices[Dev("reader_teal")].Has(DeviceFlags.Done); DeviceNow w = state.devices[t.d1], e = state.devices[t.d2]; if (!a || !b) { w.value = Math.Min(w.value, 0.2f); e.value = Math.Min(e.value, 0.2f); }
                        t.progress = (a ? 0.3f : 0) + (b ? 0.3f : 0) + (w.value > 0.02f ? 0.2f : 0) + (e.value > 0.02f ? 0.2f : 0); t.progress = Math.Min(t.progress, 0.98f);
                        if (a && b && w.value > 0.02f && e.value > 0.02f && (w.value > 0.9f || e.value > 0.9f)) { w.Set(DeviceFlags.Done, true); e.Set(DeviceFlags.Done, true); foreach (DeviceNow n in new[] { w, e }) if (n.holder >= 0) state.actors[n.holder].tasks++; foreach (DeviceDef d in level.devices) if (d.name != null && d.name.StartsWith("cell_")) state.devices[d.id].goal = 1; Complete(t, null); } break;
                    case TaskKind.Synthesis: foreach (ushort s in new[] { t.d0, t.d1, t.d2 }) if (state.devices[s].holds != ItemKind.None) p++; t.progress = p / 4; break;
                    case TaskKind.Lockdown: int want = t.code, have = BreakerCode(); for (int k = 0; k < 4; k++) if ((want >> k & 1) == (have >> k & 1)) p++; t.progress = p / 5; break;
                }
            }
        }
        /// <summary>One more generator runs: one more dark zone gets its light back.</summary>
        void Restore() { for (int z = 0; z < 6; z++) if ((darkZones & 1 << z) != 0) { darkZones &= (byte)~(1 << z); if (rules.mode == GameMode.Blackout && z < 5) darkZones &= (byte)~(1 << (z + 1)); if (outage <= 0) state.power = (byte)~darkZones; Say(EventKind.PowerBack, -1, z, Vec3.Zero); return; } }

        void BeginExtraction(bool hidden)
        {
            state.phase = MatchPhase.Extraction; state.exitKnown = !hidden; state.called = state.doorsOpen = false; state.callTimer = 0; report.extractionAt = rules.length - state.clock; Say(EventKind.TasksDone, -1, hidden ? -1 : state.extraction, level.extractions[state.extraction].call, hidden ? 1 : 0); Say(EventKind.Phase, -1, -1, Vec3.Zero, (int)state.phase);
        }

        void StepExtraction(float dt)
        {
            if (state.extraction < 0) return; ExtractionDef e = level.extractions[state.extraction];
            if (state.called) { float was = state.callTimer; state.callTimer = Math.Max(0, state.callTimer - dt); if ((int)(was / 3) != (int)(state.callTimer / 3)) MakeNoise(e.call + Vec3.Up, 30, -1); if (state.callTimer <= 0) { state.called = false; state.doorsOpen = true; state.callTimer = Math.Min(balance.doorsOpen, Math.Max(20, state.clock)); state.devices[e.door].goal = 1; state.devices[e.door].rate = 0.5f; Say(EventKind.ExtractionOpen, -1, state.extraction, e.call, state.callTimer); MakeNoise(e.call, 50, -1); } }
            else if (state.doorsOpen) { state.callTimer -= dt; if (state.callTimer <= 0) { state.doorsOpen = false; state.callTimer = 0; state.devices[e.door].goal = 0; Say(EventKind.ExtractionClosed, -1, state.extraction, e.call); foreach (Actor a in state.actors) a.secured = 0; } }
        }

        // ---- things go wrong

        float nextEvent, outage, flooding; int lastEvent = -1; float breachLeft; int breached = -1;

        void StepDirector(float dt)
        {
            if (outage > 0 && (outage -= dt) <= 0) { state.power = (byte)~darkZones; Say(EventKind.PowerBack, -1, -1, Vec3.Zero); }
            if (flooding > 0)
            {
                state.flood = Math.Min(1, state.flood + dt / 9); flooding -= dt; int s = Dev("sluice"); if (s >= 0 && state.devices[s].value > 0.98f) { flooding = 0; Actor by = state.devices[s].holder >= 0 ? state.actors[state.devices[s].holder] : null; if (by != null) by.tasks++; } if (flooding <= 0) { Say(EventKind.FloodOver); }
            }
            else if (state.flood > 0) { state.flood = Math.Max(0, state.flood - dt / 7); if (state.flood <= 0 && Dev("sluice") >= 0) state.devices[Dev("sluice")].value = 0; }
            if (breached >= 0 && ((breachLeft -= dt) <= 0)) { Actor c = state.actors[breached]; Say(EventKind.Stunned, c.index, -1, c.pose.head, 9); c.life = Life.Out; c.used = false; brains[breached] = null; breached = -1; }
            nextEvent -= dt; if (nextEvent > 0 || state.clock < 25) return; nextEvent = balance.eventEvery + rng.Range(-balance.eventSpread, balance.eventSpread); for (int tries = 0; tries < 6; tries++) { int e = rng.Range(0, 7); if (e == lastEvent) continue; if (RunEvent(e)) { lastEvent = e; break; } }
        }

        /// <summary>0 power, 1 lockdown, 2 gas, 3 flood, 4 electricity, 5 alarm, 6 breach. Returns false if it makes no sense now.</summary>
        public bool RunEvent(int e)
        {
            if (rules.mode == GameMode.Training && e != 2 && e != 5) return false; var near = new List<Room>(); foreach (Actor a in state.actors) if (a.Up && a.Survivor) { Room r = level.RoomAt(a.pose.head); if (r != null) near.Add(r); } if (near.Count == 0) return false; Room at = near[rng.Range(0, near.Count)];
            switch (e)
            {
                case 0: if (rules.mode == GameMode.Blackout || outage > 0) return false; outage = balance.powerOutTime; state.power = 0; report.eventsRun.Add("power"); Say(EventKind.PowerOut, -1, -1, Vec3.Zero, outage); MakeNoise(at.box.Center, 20, -1); return true;
                case 1:
                    int shut = 0; foreach (DeviceDef d in level.devices) if ((d.kind == DeviceKind.Door || d.kind == DeviceKind.Shutter) && d.room >= 0 && level.rooms[d.room].zone == at.zone && d.name != "shutter_alpha" && d.name != "hatch_alpha" && !state.devices[d.id].Has(DeviceFlags.Broken) && rng.Chance(0.75f)) { Bolt(d.id, balance.lockdownEvent); shut++; }
                    if (shut < 2) return false; report.eventsRun.Add("lockdown"); Say(EventKind.Lockdown, -1, -1, at.box.Center, balance.lockdownEvent, (int)at.zone); return true;
                case 2: if (at.style == RoomStyle.Reactor || at.style == RoomStyle.Freight || at.box.Size.x * at.box.Size.z > 260) return false; report.eventsRun.Add("gas"); AddHazard(HazardKind.Gas, at.box.Center, Math.Min(15, at.box.Size.Length / 2), balance.gasTime, -1, at.id); Say(EventKind.GasLeak, -1, at.id, at.box.Center, balance.gasTime); return true;
                case 3: if (state.flood > 0 || flooding > 0 || W.water.Count == 0) return false; flooding = balance.floodTime; report.eventsRun.Add("flood"); Say(EventKind.Flood, -1, -1, Vec3.Zero, flooding); return true;
                case 4: if (at.box.Size.x * at.box.Size.z < 14 || at.style == RoomStyle.Reactor) return false; report.eventsRun.Add("fault"); AddHazard(HazardKind.Arc, at.box.Center, 0.1f, balance.faultTime, -1, at.id).beat = 2; Say(EventKind.ElectricFault, -1, at.id, at.box.Center, balance.faultTime); return true;
                case 5: report.eventsRun.Add("alarm"); AddHazard(HazardKind.Alarm, at.box.Center.WithY(at.box.min.y + 2), 1, balance.alarmTime, -1, at.id); Say(EventKind.Alarm, -1, at.id, at.box.Center, balance.alarmTime); return true;
                case 6:
                    if (breached >= 0 || state.Count(a => a.Infected && a.InPlay) > 2) return false; int slot = -1; for (int i = MatchState.Players; i < MatchState.Actors; i++) if (!state.actors[i].used) { slot = i; break; } List<Spot> cells = level.Spots(SpotKind.Alpha); if (slot < 0 || cells.Count == 0) return false;
                    Actor c = Join(slot, "SPECIMEN", true); c.team = Team.Infected; c.life = Life.Active; c.creature = rng.Chance(0.5f) ? Creature.Stalker : Creature.Howler; c.health = 100; c.points = 0; c.upgrades = c.picks = 0; c.cool0 = c.cool1 = c.cool2 = 3; Spot from = cells[rng.Range(0, cells.Count)]; Warp(c, from.position, from.yaw); GiveBrain(c); breached = slot; breachLeft = balance.breachTime; report.eventsRun.Add("breach"); Say(EventKind.Breach, slot, -1, from.position, breachLeft); return true;
            }
            return false;
        }
        public string Outlook => $"dark {darkZones:X2} outage {outage:0} flood {flooding:0} next {nextEvent:0}";
    }
}
