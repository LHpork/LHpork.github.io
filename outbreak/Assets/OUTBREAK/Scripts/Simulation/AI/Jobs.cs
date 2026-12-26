using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    public enum JobKind : byte { Bring, Turn, Hold, Press, Pull, Read, Wait, Find }

    /// <summary>One thing that has to be done next. Bots work through these; players see the first of them on the wrist.</summary>
    public struct Job { public JobKind kind; public int task, device, item; public float value; public Vec3 at; public string text; public long Key => (long)kind << 40 | (long)(device + 200) << 20 | (uint)(item + 1); }

    public sealed partial class Match
    {
        /// <summary>What the survivors have come across so far. Nobody is told where things lie: somebody has to go and look.</summary>
        readonly HashSet<int> found = new HashSet<int>(); readonly HashSet<Spot> looked = new HashSet<Spot>(); int looker, exitsSeen;
        public bool Found(int item) => found.Contains(item);
        void StepKnowledge()
        {
            Actor a = state.actors[looker++ % MatchState.Players]; if (!a.Up || !a.Survivor) return; Vec3 e = a.pose.head;
            bool Sees(Vec3 p) { float d = Vec3.SqrDistance(e, p); return d < 4 && Math.Abs(p.y - e.y) < 1.6f || d < 64 && W.CanSee(e, p + Vec3.Up * 0.12f); }
            foreach (Item i in state.items) if (i.where == ItemWhere.Held && state.actors[i.holder].Survivor || i.where == ItemWhere.World && Precious(i.kind) && !found.Contains(i.index) && Sees(i.position)) found.Add(i.index);
            for (int i = 0; i < level.extractions.Count; i++) if (state.phase == MatchPhase.Extraction && !state.exitKnown) { int l = level.extractions[i].lever; if (Vec3.Distance(e, level.devices[l].position) < 7 && W.CanSee(e, level.devices[l].position + level.devices[l].Facing * 0.3f)) { if (i == state.extraction) { state.exitKnown = true; Say(EventKind.TasksDone, a.index, i, level.extractions[i].call, 0); } else exitsSeen |= 1 << i; } }
            foreach (Spot s in level.spots) if (s.kind == SpotKind.Item && !looked.Contains(s) && Sees(s.position)) looked.Add(s);
        }
        static string TagOf(ItemKind k) => k == ItemKind.FuelCell ? "cell" : k <= ItemKind.SampleC ? "sample" : k <= ItemKind.KeycardTeal ? "card" : k <= ItemKind.Board ? "part" : "chem";

        bool formulaRead, boardRead;
        public void KnowFormula() => formulaRead = true; public void KnowBoard() => boardRead = true;
        public static string ZoneName(Zone z) => z switch { Zone.Security => "SECURITY", Zone.Labs => "THE LABS", Zone.Containment => "CONTAINMENT", Zone.Tunnels => "THE TUNNELS", Zone.Reactor => "THE REACTOR", Zone.Extraction => "FREIGHT", _ => "" };
        public static string ItemName(ItemKind k) => k switch { ItemKind.FuelCell => "A FUEL CELL", ItemKind.SampleA => "SAMPLE A", ItemKind.SampleB => "SAMPLE B", ItemKind.SampleC => "SAMPLE C", ItemKind.KeycardAmber => "THE AMBER CARD", ItemKind.KeycardTeal => "THE TEAL CARD", ItemKind.Gear => "THE GEAR", ItemKind.Pump => "THE PUMP", ItemKind.Board => "THE BOARD", ItemKind.ChemRed => "RED CHEMICAL", ItemKind.ChemGreen => "GREEN CHEMICAL", ItemKind.ChemBlue => "BLUE CHEMICAL", ItemKind.Decoy => "NOISE DECOY", ItemKind.Flare => "FLARE", ItemKind.Stabiliser => "STABILISER", ItemKind.MotionDetector => "MOTION DETECTOR", ItemKind.Lockdown => "DOOR LOCK", ItemKind.Distraction => "DISTRACTION GRENADE", ItemKind.Medkit => "MEDICAL KIT", _ => k.ToString().ToUpperInvariant() };
        readonly List<Job> jobs = new List<Job>(); float jobsAt = -9;

        /// <summary>What is left to do, worked out from the state at most twice a second.</summary>
        public List<Job> Jobs()
        {
            if (time - jobsAt < 0.5f) return jobs; jobsAt = time; jobs.Clear();
            Item Find(ItemKind k, HashSet<int> taken) { Item best = null; foreach (Item i in state.items) if (i.kind == k && (i.where == ItemWhere.World || i.where == ItemWhere.Held) && !taken.Contains(i.index)) { if (best == null || i.where == ItemWhere.Held && best.where != ItemWhere.Held) best = i; } if (best != null) taken.Add(best.index); return best; }
            var used = new HashSet<int>(); void Add(JobKind k, int t, int d, int item, float v, string text) => jobs.Add(new Job { kind = k, task = t, device = d, item = item, value = v, at = item >= 0 && state.items[item].where == ItemWhere.World ? state.items[item].position : d >= 0 ? level.devices[d].position : Vec3.Zero, text = text });
            var hunted = new HashSet<string>(); void Bring(int t, int d, ItemKind k, string text)
            {
                Item i = Find(k, used); if (i == null) return; if (found.Contains(i.index)) { Add(JobKind.Bring, t, d, i.index, 0, text); return; }
                string tag = TagOf(k), where = level.RoomAt(i.position) is Room r ? ZoneName(r.zone) : ""; bool first = true, any = false; foreach (Spot s in level.spots) { if (s.kind != SpotKind.Item || s.tag != tag || looked.Contains(s)) continue; any = true; if (hunted.Contains(tag) && !first) break; jobs.Add(new Job { kind = JobKind.Find, task = t, device = level.spots.IndexOf(s), item = -1, at = s.position, text = "FIND " + ItemName(k) + (where != "" ? " IN " + where : "") }); if (hunted.Contains(tag)) break; first = false; } hunted.Add(tag); if (!any) looked.RemoveWhere(s => s.tag == tag);
            }
            for (int t = 0; t < state.taskCount; t++)
            {
                TaskNow n = state.tasks[t]; if (n.done || !n.open) continue;
                switch (n.kind)
                {
                    case TaskKind.Power: foreach (ushort s in new[] { n.d0, n.d1, n.d2 }) { bool fuelled = state.devices[s].Has(DeviceFlags.Done); if (!fuelled) Bring(t, s, ItemKind.FuelCell, "FUEL CELL TO GENERATOR"); else foreach (DeviceDef d in level.Group(level.devices[s].group)) if (d.kind == DeviceKind.Crank && !state.devices[d.id].Has(DeviceFlags.Done)) Add(JobKind.Turn, t, d.id, -1, 1, "CRANK THE GENERATOR"); } break;
                    case TaskKind.Samples: for (int k = 0; k < 3; k++) { int s = k == 0 ? n.d0 : k == 1 ? n.d1 : n.d2; if (!state.devices[s].Has(DeviceFlags.Done)) Bring(t, s, Nth(ItemKind.SampleA, k), "SAMPLE " + (char)('A' + k) + " TO THE VAULT"); } break;
                    case TaskKind.Repair: bool parts = true; for (int k = 0; k < 3; k++) { int s = k == 0 ? n.d0 : k == 1 ? n.d1 : n.d2; if (!state.devices[s].Has(DeviceFlags.Done)) { parts = false; Bring(t, s, Nth(ItemKind.Gear, k), Nth(ItemKind.Gear, k).ToString().ToUpperInvariant() + " TO THE REPAIR BAY"); } } if (parts) Add(JobKind.Turn, t, Dev("repair_valve"), -1, 1, "TURN THE PRESSURE VALVE"); break;
                    case TaskKind.Access:
                        int amber = Dev("reader_amber"), teal = Dev("reader_teal"); if (!state.devices[amber].Has(DeviceFlags.Done)) Bring(t, amber, ItemKind.KeycardAmber, "AMBER CARD TO ITS READER"); if (!state.devices[teal].Has(DeviceFlags.Done)) Bring(t, teal, ItemKind.KeycardTeal, "TEAL CARD TO ITS READER");
                        if (state.devices[amber].Has(DeviceFlags.Done) && state.devices[teal].Has(DeviceFlags.Done)) { if (state.devices[n.d1].value < 0.95f) Add(JobKind.Hold, t, n.d1, -1, 1, "HOLD THE WEST PALM"); if (state.devices[n.d2].value < 0.95f) Add(JobKind.Hold, t, n.d2, -1, 1, "HOLD THE EAST PALM"); } break;
                    case TaskKind.Synthesis:
                        if (!formulaRead) { Add(JobKind.Read, t, Dev("synth_screen"), -1, 0, "READ THE FORMULA IN IMAGING"); break; } bool full = true; for (int k = 0; k < 3; k++) { int s = k == 0 ? n.d0 : k == 1 ? n.d1 : n.d2; if (state.devices[s].holds == ItemKind.None) { full = false; Bring(t, s, ChemAt(n.code, k), "CHEMICAL TO SLOT " + (k + 1)); } } if (full) Add(JobKind.Press, t, Dev("synth_start"), -1, 0, "START THE MIX"); break;
                    case TaskKind.Lockdown:
                        if (!boardRead) { Add(JobKind.Read, t, Dev("lockdown_board"), -1, 0, "READ THE LOCKDOWN BOARD"); break; } bool right = true; for (int k = 0; k < 4; k++) { int d = Dev("breaker_" + "abcd"[k]); bool up = (n.code >> k & 1) == 1; if (state.devices[d].value > 0.5f != up) { right = false; Add(JobKind.Turn, t, d, -1, up ? 1 : 0, "BREAKER " + (char)('A' + k) + (up ? " UP" : " DOWN")); } } if (right) Add(JobKind.Pull, t, n.d0, -1, 1, "PULL THE RESET"); break;
                }
            }
            if (state.phase == MatchPhase.Extraction && !state.exitKnown) { for (int i = 0; i < level.extractions.Count; i++) if ((exitsSeen & 1 << i) == 0) jobs.Add(new Job { kind = JobKind.Find, task = -1, device = -100 - i, item = -1, at = level.devices[level.extractions[i].lever].position, text = "FIND THE WAY OUT" }); }
            else if (state.phase == MatchPhase.Extraction && state.extraction >= 0) { ExtractionDef e = level.extractions[state.extraction]; if (!state.called && !state.doorsOpen) Add(JobKind.Pull, -1, e.lever, -1, 1, "CALL THE " + e.name); else jobs.Add(new Job { kind = JobKind.Wait, task = -1, device = e.lever, item = -1, at = state.doorsOpen ? e.inside.Center : e.call, text = state.doorsOpen ? "GET INSIDE" : "HOLD OUT NEAR THE " + e.name }); }
            return jobs;
        }
    }
}
