using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;
using Finding = Outbreak.Simulation.Find;

namespace Outbreak.Tests
{
/// <summary>The campaign, the expeditions and the arenas themselves, without a headset.</summary>
public class DescentTests
{
    static SoundBank bank; static SoundBank Bank => bank ??= SoundBank.Parse(File.ReadAllText(Path.Combine(Baked.Resources, "Sound", "bank.txt")));
    /// <summary>One run by the understudy. watch sees every step.</summary>
    internal static Match Mission(int mission, SoloSave save, uint seed) => Play(new SoloPlan { mission = mission, level = MissionInfo.Of(mission).level, seed = seed, save = save }, true, 2400);
    static Match Play(SoloPlan plan, bool brave, float limit, Action<Match> watch = null, bool keeps = false)
    {
        MatchRules rules = MatchRules.For(plan.mode); rules.level = plan.level; rules.botSkill = Hardness.Of(plan.difficulty).skill; var m = new Match(rules, null, plan.seed); plan.Attach(m); Actor a = m.Join(0, "YOU", true); a.connected = true; m.Begin(Array.Empty<int>()); var u = new Understudy(m, a); m.brains[0] = u; u.Placed(a.pose.head, a.pose.headRot.Yaw); int beat = -1;
        while (!m.Over && m.time < limit && (keeps || m.solo.Result == Outcome.None)) { if (brave) { a.health = Math.Max(a.health, 60); a.infection = 0; a.immune = 1; } m.Step(1 / 30f); watch?.Invoke(m); if (m.solo is Story s && s.At != beat) { beat = s.At; u.Onward(); } m.solo.speeches.Clear(); m.solo.cues.Clear(); m.solo.news.Clear(); m.events.Clear(); } return m;
    }

    [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)] public void Every_Mission_Can_Be_Finished(int i) { var plan = new SoloPlan { mission = i, level = MissionInfo.Of(i).level, seed = 3 }; var silent = new HashSet<string>(); Match m = Play(plan, true, 2400, x => { foreach (Cue c in x.solo.cues) if (!Bank.Has(c.sound)) silent.Add(c.sound); }); Assert.That(silent, Is.Empty, "sounds that do not exist"); Assert.AreEqual(Outcome.Won, m.solo.Result, $"{m.solo.Order} after {m.solo.Time:0} s at {m.level.RoomAt(m.solo.me.pose.head)?.name}"); Assert.IsTrue(plan.save.Did(i)); Assert.That(plan.save.xp, Is.GreaterThan(0)); Assert.IsNull(plan.save.going, "nothing is left to go on with"); TestContext.WriteLine($"{m.solo.Time:0} s"); }
    [TestCase("burn", 0)] [TestCase("lock", 1)] [TestCase("hand", 2)] public void It_Ends_In_Three_Ways(string wish, int ending)
    {
        string was = Understudy.Wish; Understudy.Wish = wish; try { var plan = new SoloPlan { mission = 9, level = MissionInfo.Of(9).level, seed = 3 }; Match m = Play(plan, true, 2400); var s = (Story)m.solo; Assert.AreEqual(Outcome.Won, s.Result, s.Order + " " + s.Time); Assert.AreEqual(1, SoloSave.CountBits(plan.save.endings)); TestContext.WriteLine(s.Ending + " " + Story.Endings[s.Ending].name + ": " + Story.Endings[s.Ending].line); seen.Add(s.Ending); if (seen.Count > 1) Assert.AreEqual(seen.Count, seen.Distinct().Count(), "each way is another ending"); } finally { Understudy.Wish = was; }
    }
    static readonly List<int> seen = new List<int>();

    /// <summary>From every place that is written down one can go on to the end.</summary>
    [TestCase(1)] [TestCase(4)] [TestCase(7)] public void Every_Saved_Place_Leads_On(int i)
    {
        var saves = new List<byte[]>(); int last = -1; var plan = new SoloPlan { mission = i, level = MissionInfo.Of(i).level, seed = 5 }; Match m = Play(plan, true, 2400, x => { if (plan.save.going != null && plan.save.going.beat != last) { last = plan.save.going.beat; Wire w = Wire.Writer(4096); plan.save.Io(w); saves.Add(w.ToArray()); } }); Assert.AreEqual(Outcome.Won, m.solo.Result); Assert.That(saves.Count, Is.GreaterThan(1));
        byte[] mid = saves[saves.Count / 2]; var save = new SoloSave(); save.Io(Wire.Reader(mid)); Assert.IsNotNull(save.going); var again = new SoloPlan { mission = i, level = plan.level, seed = 6, save = save, from = save.going }; Match n = Play(again, true, 2400); Assert.AreEqual(Outcome.Won, n.solo.Result, $"{n.solo.Order} at {n.level.RoomAt(n.solo.me.pose.head)?.name}"); Assert.That(n.solo.Time, Is.GreaterThan(save.going?.time ?? 0));
    }

    /// <summary>Nothing appears beside somebody or before their eyes, and after a chase there is always peace again.</summary>
    [TestCase(2, Difficulty.Normal)] [TestCase(4, Difficulty.Hard)] [TestCase(6, Difficulty.Nightmare)] public void It_Is_Fair(int mission, Difficulty d)
    {
        var wrong = new List<string>(); var known = new Dictionary<int, (Vec3 at, bool used)>(); float chased = 0, longest = 0, calm = 0, all = 0; Match m = Play(new SoloPlan { mission = mission, level = MissionInfo.Of(mission).level, difficulty = d, seed = 8 }, true, 1500, x =>
        {
            Vec3 eye = x.solo.me.pose.head; foreach (Actor a in x.Actors) { if (a.index == x.solo.me.index || a.creature == Creature.None || a.creature == Creature.Origin) continue; known.TryGetValue(a.index, out var k); bool jumped = a.used && a.Up && (!k.used || Vec3.Distance(k.at, a.pose.head) > 3); if (jumped && x.solo.Brain(a)?.passive == false && x.time > 1) { float far = Vec3.Distance(a.pose.head, eye); if (far < 6 || far < 22 && x.solo.Sees(a.pose.head, 22)) wrong.Add($"{a.creature} at {x.solo.Time:0} s, {far:0.0} m away in {x.level.RoomAt(a.pose.head)?.name}: {x.solo.Order}"); } known[a.index] = (a.pose.head, a.used && a.Up); }
            Dread f = x.solo.director.Dread; all += 1 / 30f; if (f == Dread.Chase || f == Dread.Hunt) chased += 1 / 30f; else { longest = Math.Max(longest, chased); chased = 0; } if (f <= Dread.Suspicion || f == Dread.Relief) calm += 1 / 30f;
        }); TestContext.WriteLine($"{m.solo.Result} {m.solo.Time:0} s, longest hunt {Math.Max(longest, chased):0} s, calm {calm / all:P0}"); Assert.That(wrong, Is.Empty, string.Join("\n", wrong)); Assert.That(calm / all, Is.GreaterThan(0.25f), "it is not always at its worst");
    }

    /// <summary>Whatever is drawn, everything an assignment asks for can be reached, and the way out too.</summary>
    [TestCase(Route.Maintenance, 0)] [TestCase(Route.Laboratory, 0)] [TestCase(Route.Containment, 0)] [TestCase(Route.Laboratory, 63)] public void An_Expedition_Can_Always_Be_Done(Route route, int mods)
    {
        var c = new Contract { route = route, seed = 11, modifiers = (Modifier)mods, difficulty = 1 }; var save = new SoloSave(); for (int depth = 1; depth <= 4; depth++) { var plan = new SoloPlan { mode = GameMode.Expedition, contract = c, level = c.Where.level, seed = (uint)depth + 40, save = save }; Match m = Play(plan, true, 1500); var x = (Expedition)m.solo; Assert.AreEqual(Outcome.Won, x.Result, $"depth {depth} {c.Where.name} {string.Join("+", c.Tasks)}: {x.Order} at {m.level.RoomAt(x.me.pose.head)?.name}"); Assert.AreEqual(depth, save.contract.finished); c = save.contract; } Assert.That(c.xp, Is.GreaterThan(0)); c.Bank(save, 1); Assert.That(save.xp, Is.GreaterThanOrEqualTo(c.xp));
    }

    /// <summary>The easy one forgives, the hard one does not: the same person, unprotected, lasts longer where it is easier.</summary>
    [Test] public void How_Hard_It_Is_Makes_A_Difference()
    {
        var held = new float[4]; for (int d = 0; d < 4; d += 3) for (uint k = 1; k <= 3; k++) { var plan = new SoloPlan { mode = GameMode.LastStand, arena = 0, level = Arena.All[0].level, difficulty = (Difficulty)d, seed = k }; Match m = Play(plan, false, 900); held[d] += ((LastStand)m.solo).Held; } TestContext.WriteLine($"{held[0]} against {held[3]}"); Assert.That(held[0], Is.GreaterThan(held[3])); for (int d = 1; d < 4; d++) { Hardness a = Hardness.Of((Difficulty)(d - 1)), b = Hardness.Of((Difficulty)d); Assert.IsTrue(b.sight > a.sight && b.hearing > a.hearing && b.memory > a.memory && b.adapts > a.adapts && b.relief < a.relief && b.supplies < a.supplies && b.xp > a.xp); }
    }

    /// <summary>Everything that is written, said or found is there: no line without words, no page without a place.</summary>
    /// <summary>The Warden and the Origin were once missing from the final count, which ended the game with an error.</summary>
    [Test] public void Any_Creature_Can_Stand_There_At_The_End()
    {
        foreach (Creature c in Enum.GetValues(typeof(Creature)))
        {
            var rules = MatchRules.For(GameMode.Outbreak); var m = new Match(rules, null, 3); Actor a = m.Join(0, "YOU", true); a.connected = true; m.Begin(Array.Empty<int>()); a.creature = c;
            Assert.DoesNotThrow(() => m.FinishSolo(), c.ToString()); if (c != Creature.None) Assert.AreEqual(1, m.report.classes[(int)c], c.ToString());
        }
    }
    [Test] public void Every_Line_Is_Spoken()
    {
        var spoken = new HashSet<string>(File.ReadAllLines(Path.Combine(Baked.Resources, "Sound", "bank.txt")).Select(l => l.Split(' ')[0]));
        foreach (string line in Script.All.Select(l => l.Key)) Assert.IsTrue(spoken.Contains("vo_" + line), "nobody says " + line);
        foreach (Finding f in Finding.All) if (f.kind == FindKind.Recording) Assert.IsTrue(spoken.Contains("log_" + f.id), "the tape is empty: " + f.text);
    }
    [Test] public void Nothing_In_The_Story_Is_Missing()
    {
        for (int i = 0; i < SoloSave.Missions; i++) { MissionInfo m = MissionInfo.Of(i); Assert.AreEqual(i, m.index); Assert.That(Levels.Ids, Does.Contain(m.level)); Assert.That(m.name, Is.Not.Empty); Assert.That(Finding.In(i).Count, Is.InRange(3, 8), m.name); } Assert.AreEqual(Finding.Total, Finding.All.Select(f => f.id).Distinct().Count()); Assert.That(Finding.Total, Is.LessThanOrEqualTo(128)); foreach (Finding f in Finding.All) { Assert.That(f.title, Is.Not.Empty); Assert.That(f.text.Length, Is.InRange(20, 900), f.title); }
        foreach (var l in Script.All) { Assert.That(l.Value.who, Is.Not.Empty, l.Key); Assert.That(l.Value.text, Is.Not.Empty, l.Key); } Assert.AreEqual(3, Story.Endings.Length); for (int i = 1; i < SoloSave.Beasts; i++) for (int k = 0; k < 6; k++) Assert.That(Beast.All[i].Text((Insight)k), i >= SoloSave.Kinds && k == 5 ? Is.Not.Null : Is.Not.Empty); Assert.AreEqual(5, AbilityInfo.All.Length); foreach (AbilityInfo a in AbilityInfo.All) Assert.That(a.cooldown, Is.GreaterThan(a.seconds), a.name);
    }

    /// <summary>Recipes cost what they say, once.</summary>
    [Test] public void Things_Are_Made_Out_Of_Other_Things()
    {
        var plan = new SoloPlan { seed = 2 }; Match m = Play(plan, true, 0.5f); foreach (Recipe r in Recipe.All) { SoloSave a = plan.save; a.recipes = 0xFFFFFFFF; m.solo.belt.Clear(); for (int i = 0; i < 6; i++) a.materials[i] = 10; Assert.AreEqual("", m.solo.Make(r), r.line); Assert.AreEqual(r.makes, m.solo.belt.Last().kind); foreach ((Matter what, int n) in r.needs) Assert.AreEqual(10 - n, a.materials[(int)what]); for (int i = 0; i < 6; i++) a.materials[i] = 0; Assert.AreNotEqual("", m.solo.Make(r)); Assert.AreEqual(1, m.solo.belt.Count); }
    }

    /// <summary>Every ability does something, for a while, and then not again at once.</summary>
    [Test] public void What_The_Infection_Gives_Works()
    {
        for (int i = 0; i < 5; i++) { var plan = new SoloPlan { seed = 2 }; plan.save.abilities = 31; plan.save.ability = (byte)i; Match m = Play(plan, true, 0.5f); Solo s = m.solo; s.me.health = 40; float before = s.Pace; Assert.IsTrue(s.Unleash(s.me.pose.head, Vec3.Forward), AbilityInfo.All[i].name); Assert.IsTrue(s.Running((SoloAbility)i)); Assert.IsFalse(s.Unleash(s.me.pose.head, Vec3.Forward), "not twice"); if (i == (int)SoloAbility.Adrenaline) Assert.That(s.Pace, Is.GreaterThan(before)); if (i == (int)SoloAbility.Resistant) Assert.AreEqual(0, s.InfectionPace); m.brains[0] = null; for (float t = 0; t < AbilityInfo.All[i].seconds + 1; t += 1 / 30f) m.Step(1 / 30f); Assert.IsFalse(s.Running((SoloAbility)i)); if (i == (int)SoloAbility.Rapid) Assert.That(s.me.health, Is.GreaterThan(45)); Assert.That(s.AbilityCool, Is.GreaterThan(0)); }
    }
}
}
