using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
    public sealed class MatchTests
    {
        /// <summary>Seven survivors and one creature, none of them moving by themselves: the test puts them where it wants them.</summary>
        static Match Still(MatchRules rules = null, uint seed = 5, int alpha = 7)
        {
            rules = rules ?? new MatchRules { events = false }; var m = new Match(rules, new Balance(), seed); for (int i = 0; i < 8; i++) m.Join(i, "P" + i, false); m.Begin(new[] { alpha }); for (int i = 0; i < 8; i++) m.brains[i] = null; Run(m, m.balance.headStart + 0.1f); return m;
        }
        static List<GameEvent> Run(Match m, float seconds) { var all = new List<GameEvent>(); for (float t = 0; t < seconds; t += 1 / 30f) { m.Step(1 / 30f); all.AddRange(m.events); m.events.Clear(); } return all; }
        static void Put(Match m, int who, Vec3 head, Vec3? hand = null) { Actor a = m.Actors[who]; a.pose = Pose.At(head, 0); if (hand.HasValue) a.pose.right = a.pose.left = hand.Value; a.history.Clear(); }
        static void Ask(Match m, int who, CommandKind k, int target = -1, float value = 0, int hand = 1, Vec3 at = default, Vec3 dir = default) => m.Apply(who, new Command { kind = k, target = target, value = value, hand = hand, position = at, direction = dir, time = (uint)(m.time * 1000) });
        static readonly Vec3 Floor = new Vec3(4, 0.9f, 20);     // open floor in the cells

        [Test] public void Claws_hurt_then_down_then_turn_a_survivor()
        {
            Match m = Still(); Actor v = m.Actors[0]; m.Actors[7].creature = Creature.Stalker; Put(m, 0, Floor); Put(m, 7, Floor + new Vec3(0, 0, -0.9f), Floor + new Vec3(0, -0.3f, -0.15f)); int blows = 0;
            while (v.life == Life.Active && blows < 9) { Ask(m, 7, CommandKind.Strike, 0); blows++; Run(m, 1.1f); }
            Assert.AreEqual(3, blows); Assert.AreEqual(Life.Downed, v.life); Assert.AreEqual(Team.Survivor, v.team); Run(m, m.balance.bleed + 0.5f); Assert.AreEqual(Life.Turning, v.life); Assert.AreEqual(Team.Infected, v.team);
            Ask(m, 0, CommandKind.Class, -1, (int)Creature.Howler); Run(m, m.balance.turning + 0.2f); Assert.AreEqual(Life.Active, v.life); Assert.AreEqual(Creature.Howler, v.creature); Assert.AreEqual(1, m.Actors[7].infections);
        }

        [Test] public void A_blow_from_too_far_away_or_through_a_wall_does_nothing()
        {
            Match m = Still(); Put(m, 0, Floor); Put(m, 7, Floor + new Vec3(0, 0, -3)); Ask(m, 7, CommandKind.Strike, 0); Assert.AreEqual(100, m.Actors[0].health);
            Put(m, 7, new Vec3(4, 0.9f, 17.5f), new Vec3(4, 0.7f, 17.8f)); Put(m, 0, new Vec3(4, 0.9f, 18.45f)); m.Actors[7].pose.right = new Vec3(4, 0.7f, 18.2f); Ask(m, 7, CommandKind.Strike, 0); Assert.AreEqual(100, m.Actors[0].health, "There is a wall between decontamination and the cells");
        }

        [Test] public void A_blow_counts_if_it_hit_what_the_attacker_saw()
        {
            Match m = Still(); m.Actors[7].creature = Creature.Stalker; Put(m, 7, Floor + new Vec3(0, 0, -0.9f), Floor + new Vec3(0, -0.3f, -0.2f));
            for (int i = 0; i < 12; i++) { m.Actors[0].pose = Pose.At(Floor + new Vec3(i * 0.17f, 0, 0), 0); m.Step(1 / 30f); }     // it runs away at 5 m/s
            var late = new Command { kind = CommandKind.Strike, target = 0, hand = 1, time = (uint)((m.time - 0.3f) * 1000) }; Command onTime = late; onTime.time = (uint)(m.time * 1000);
            m.Apply(7, onTime); Assert.AreEqual(100, m.Actors[0].health, "Where it is now it is out of reach"); m.Apply(7, late); Assert.Less(m.Actors[0].health, 100);
        }

        [Test] public void A_friend_can_bring_somebody_back_but_not_for_ever()
        {
            Match m = Still(); Actor v = m.Actors[0]; for (int round = 0; round < 3; round++)
            {
                Put(m, 0, Floor); m.Hurt(v, m.Actors[7], 200, Vec3.Zero); if (round == 2) { Assert.AreEqual(Life.Turning, v.life, "The third time there is no coming back"); break; } Assert.AreEqual(Life.Downed, v.life); Put(m, 1, Floor + new Vec3(0.8f, 0, 0)); float t = 0;
                while (v.life == Life.Downed && t < 12) { Ask(m, 1, CommandKind.Rescue, 0, 2); Run(m, 0.2f); t += 0.2f; } Assert.AreEqual(Life.Active, v.life); Assert.Less(t, m.balance.rescueTime); Run(m, 3);
            }
            Assert.AreEqual(2, m.Actors[1].rescues);
        }

        [Test] public void The_stabiliser_works_only_after_it_has_been_held_long_enough()
        {
            Match m = Still(); Put(m, 0, Floor); Put(m, 1, Floor + new Vec3(0.7f, 0, 0), Floor + new Vec3(0.2f, -0.3f, 0)); m.Hurt(m.Actors[0], null, 200, Vec3.Zero); Item s = m.Spawn(ItemKind.Stabiliser, m.Actors[1].pose.right); Ask(m, 1, CommandKind.Take, s.index); Assert.AreEqual(s.index, m.Actors[1].item1);
            Ask(m, 1, CommandKind.Use, 0, 1); Assert.AreEqual(Life.Downed, m.Actors[0].life); Ask(m, 1, CommandKind.Use, 0, 0); Run(m, m.balance.stabiliserTime); Ask(m, 1, CommandKind.Use, 0, 1); Assert.AreEqual(Life.Active, m.Actors[0].life); Assert.AreEqual(-1, m.Actors[1].item1); Assert.AreEqual(ItemWhere.Gone, s.where);
        }

        [Test] public void Abilities_need_their_wind_up_and_their_rest()
        {
            Match m = Still(); Actor h = m.Actors[7]; h.creature = Creature.Howler; Put(m, 7, Floor); Put(m, 0, Floor + new Vec3(0, 0, 5)); Item held = m.Spawn(ItemKind.Can, m.Actors[0].pose.right); Ask(m, 0, CommandKind.Take, held.index);
            Ask(m, 7, CommandKind.Ability, 0, 0, 1, default, Vec3.Forward); Assert.AreEqual(0, m.Actors[0].slow); Ask(m, 7, CommandKind.Charge, 0, 1); Assert.AreEqual(Act.Inhale, h.act); Run(m, 1); Ask(m, 7, CommandKind.Ability, 0, 0, 1, default, Vec3.Forward);
            Assert.Greater(m.Actors[0].slow, 1); Assert.AreEqual(-1, m.Actors[0].item1, "It drops what it holds"); Assert.Greater(h.cool0, 10); Run(m, 2); Ask(m, 7, CommandKind.Charge, 0, 1); Assert.AreEqual(Act.None, h.act, "Not again so soon");
        }

        [Test] public void The_Brute_breaks_a_sealed_door_and_others_take_longer()
        {
            foreach (Creature c in new[] { Creature.Brute, Creature.Howler })
            {
                Match m = Still(); int door = m.level.Device("door_chem").id; DeviceNow n = m.state.devices[door]; n.value = 0; n.flags = DeviceFlags.Locked; m.place.Follow(m.state, true); Vec3 p = m.level.devices[door].position; m.Actors[7].creature = c; Put(m, 7, p + new Vec3(1, 0, 0), p + new Vec3(0.2f, 0, 0)); float t = 0;
                while (!n.Has(DeviceFlags.Broken) && t < 30) { if (c == Creature.Brute && m.Actors[7].cool0 <= 0) { Ask(m, 7, CommandKind.Charge, 0, 1); Run(m, 0.9f); Ask(m, 7, CommandKind.Ability, 0, 0, 1, p); t += 0.9f; } else { Ask(m, 7, CommandKind.Hit, door, 6, 1, p); Run(m, 0.2f); t += 0.2f; } }
                if (c == Creature.Brute) Assert.Less(t, 4); else Assert.Greater(t, 3.4f); Assert.Less(t, 12); Assert.IsFalse(m.place.panels[door].enabled);
            }
        }

        [Test] public void Every_task_can_be_done_by_hand()
        {
            foreach (TaskKind kind in new[] { TaskKind.Power, TaskKind.Samples, TaskKind.Access, TaskKind.Repair, TaskKind.Synthesis, TaskKind.Lockdown })
            {
                Match m = null; int at = -1; for (uint seed = 1; at < 0 && seed < 60; seed++) { m = Still(null, seed); for (int i = 0; i < 2; i++) if (m.state.tasks[i].kind == kind) at = i; } Assert.GreaterOrEqual(at, 0); TaskNow t = m.state.tasks[at]; m.KnowFormula(); m.KnowBoard(); foreach (Item i in m.state.items) if (Match.Precious(i.kind)) m.Reveal(i.index); int guard = 0;
                while (!t.done && guard++ < 400)
                {
                    Run(m, 0.55f); foreach (Job j in m.Jobs().Where(j => j.task == at).ToList())
                    {
                        int who = j.kind == JobKind.Hold ? (j.device == t.d1 ? 1 : 2) : 0; if (j.kind == JobKind.Bring) { Item it = m.state.items[j.item]; if (it.where == ItemWhere.World) { Put(m, 0, it.position + Vec3.Up * 0.4f, it.position); Ask(m, 0, CommandKind.Take, j.item); } Vec3 d = m.level.devices[j.device].position; Put(m, 0, d + m.level.devices[j.device].Facing * 0.5f, d); Ask(m, 0, CommandKind.Plug, j.device); break; }
                        Vec3 p = m.level.devices[j.device].position; Put(m, who, p + m.level.devices[j.device].Facing * 0.5f, p);
                        if (j.kind == JobKind.Hold) Ask(m, who, CommandKind.Grip, j.device); else if (j.kind == JobKind.Press) { Ask(m, 0, CommandKind.Grip, j.device); break; } else { for (int k = 0; k < 6; k++) { Ask(m, 0, CommandKind.Turn, j.device, j.value > 0.5f ? 1 : 0); Run(m, 0.2f); } break; }
                    }
                }
                Assert.IsTrue(t.done, kind.ToString()); Assert.Greater(m.Actors.Sum(a => a.tasks), 0);
            }
        }

        [Test] public void Those_inside_when_the_doors_are_open_get_away_and_the_rest_do_not()
        {
            Match m = Still(new MatchRules { events = false, length = 180 }); m.state.finished = m.state.goal; foreach (TaskNow t in m.state.tasks) t.done = true; m.ForceExtraction(); ExtractionDef e = m.level.extractions[m.state.extraction]; Vec3 lever = m.level.devices[e.lever].position; Put(m, 0, lever + m.level.devices[e.lever].Facing * 0.5f, lever);
            for (int i = 0; i < 12; i++) { Ask(m, 0, CommandKind.Turn, e.lever, 1); Run(m, 0.1f); } Assert.IsTrue(m.state.called); Run(m, m.balance.callWait + 3); Assert.IsTrue(m.state.doorsOpen); Assert.Greater(m.state.devices[e.door].value, 0.9f); Put(m, 0, e.inside.Center.WithY(e.inside.min.y + 0.9f)); Put(m, 1, e.inside.Center.WithY(e.inside.min.y + 0.9f)); Run(m, 3); Assert.AreEqual(Life.Escaped, m.Actors[0].life); Assert.AreEqual(Life.Active, m.Actors[2].life);
            Run(m, 200); Assert.IsTrue(m.Over); Assert.AreEqual(2, m.report.escaped); Assert.IsFalse(m.report.outbreak);
        }

        [Test] public void Every_match_can_be_won()
        {
            var tasks = new HashSet<string>(); for (uint seed = 1; seed <= 160; seed++)
            {
                var m = new Match(new MatchRules(), null, seed); for (int i = 0; i < 8; i++) m.Join(i, "P", false); m.Begin(new[] { 0 }); Assert.IsTrue(m.CheckSolvable(), "Seed " + seed); tasks.Add(string.Join(",", m.state.tasks.Take(3).Select(t => t.kind).OrderBy(k => k)) + m.state.extraction);
                foreach (TaskNow t in m.state.tasks.Take(m.state.taskCount)) { int need = t.kind == TaskKind.Power ? 3 : 0; if (need > 0) Assert.GreaterOrEqual(m.state.items.Count(i => i.kind == ItemKind.FuelCell), need); if (t.kind == TaskKind.Samples) Assert.AreEqual(3, m.state.items.Count(i => i.kind >= ItemKind.SampleA && i.kind <= ItemKind.SampleC)); }
            }
            Assert.Greater(tasks.Count, 30, "and they are not all the same");
        }

        [Test] public void Nobody_waits_long_to_be_first()
        {
            var q = new AlphaQueue(); var lobby = Enumerable.Range(0, 8).Select(i => "p" + i).ToList(); var since = lobby.ToDictionary(p => p, p => 0); var count = lobby.ToDictionary(p => p, p => 0);
            for (uint k = 0; k < 400; k++) { foreach (string p in lobby) Assert.LessOrEqual(q.LongestWait(p, lobby), 7); string first = q.Pick(lobby, 1, k)[0]; count[first]++; foreach (string p in lobby) { since[p] = p == first ? 0 : since[p] + 1; Assert.LessOrEqual(since[p], 8); } }
            foreach (string p in lobby) Assert.That(count[p], Is.InRange(47, 53)); q.Decline("p3", true); for (uint k = 0; k < 40; k++) Assert.AreNotEqual("p3", q.Pick(lobby, 1, k)[0]);
        }

        [Test] public void Impossible_movement_is_not_believed()
        {
            Match m = Still(); Actor a = m.Actors[0]; Put(m, 0, Floor); byte warp = a.warp; Pose p = a.pose; for (int i = 0; i < 40; i++) { p.head += new Vec3(0, 0, 0.2f); p.left += new Vec3(0, 0, 0.2f); p.right += new Vec3(0, 0, 0.2f); Assert.IsTrue(m.SetPose(0, p, a.warp, 1 / 30f)); } Vec3 was = a.pose.head;
            p.head += new Vec3(9, 0, 0); p.left = p.right = p.head; Assert.IsFalse(m.SetPose(0, p, a.warp, 1 / 30f)); Assert.AreEqual(warp + 1, a.warp); Assert.AreEqual(was, a.pose.head); Assert.IsTrue(m.SetPose(0, p, warp, 1 / 30f)); Assert.AreEqual(was, a.pose.head, "and what was sent before the correction arrived is ignored");
        }

        [Test] public void Bots_play_whole_matches_on_both_sides()
        {
            int escaped = 0, infected = 0; var lengths = new List<float>(); var gate = new object(); System.Threading.Tasks.Parallel.For(0, 4, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 4 }, s =>
            {
                var m = new Match(new MatchRules(), null, (uint)(s + 40)); for (int i = 0; i < 8; i++) m.Join(i, "B" + i, true); m.Begin(new[] { s }); while (!m.Over && m.time < 640) { m.Step(1 / 30f); foreach (Actor a in m.Actors) if (a.InPlay && !a.pose.IsFinite) throw new Exception("A body has come apart"); m.events.Clear(); } lock (gate) { Assert.IsTrue(m.Over); escaped += m.report.escaped; infected += m.report.infections; lengths.Add(m.report.length); }
            });
            Assert.Greater(escaped, 2); Assert.Greater(infected, 6); Assert.Greater(lengths.Average(), 120);
        }

        [Test] public void State_survives_the_wire()
        {
            Match m = Still(null, 9); Run(m, 5); Put(m, 0, Floor); m.Hurt(m.Actors[0], m.Actors[7], 200, Vec3.Zero); m.AddHazard(HazardKind.SporeCloud, Floor, 2, 5, 7); var copy = new MatchState(); copy.Fit(m.state.devices.Length); Wire w = Wire.Writer(); for (int i = 0; i < m.state.RecordCount; i++) m.state.Record(i, w); Wire r = Wire.Reader(w.ToArray()); for (int i = 0; i < copy.RecordCount; i++) copy.Record(i, r); Assert.IsFalse(r.Bad); Assert.AreEqual(0, r.Left);
            Wire again = Wire.Writer(); for (int i = 0; i < copy.RecordCount; i++) copy.Record(i, again); CollectionAssert.AreEqual(w.ToArray(), again.ToArray(), "What was read can be written again, unchanged"); Assert.AreEqual(Life.Downed, copy.actors[0].life); Assert.AreEqual("P3", copy.actors[3].name);
        }

        [Test] public void Rubbish_from_the_network_does_no_harm()
        {
            var r = new Rng(3); Match m = Still(); for (int k = 0; k < 4000; k++) { var b = new byte[r.Range(1, 40)]; for (int i = 0; i < b.Length; i++) b[i] = (byte)r.Next(); var c = new Command(); c.Io(Wire.Reader(b)); m.Apply(r.Range(0, 8), c); if (k % 50 == 0) Run(m, 0.05f); } for (int k = 0; k < 400; k++) { var b = new byte[600]; for (int i = 0; i < b.Length; i++) b[i] = (byte)r.Next(); var s = new MatchState(); s.Fit(20); Wire w = Wire.Reader(b); for (int i = 0; i < s.RecordCount && !w.Bad; i++) s.Record(i, w); }
            foreach (Actor a in m.Actors) if (a.used) Assert.IsTrue(a.pose.IsFinite);
        }
    }
}
