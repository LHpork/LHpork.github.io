using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
/// <summary>Looking into a head shows what is there, and changes nothing.</summary>
public sealed class InspectorTests
{
    static Match Alone(uint seed) { var plan = new SoloPlan { mission = 3, level = MissionInfo.Of(3).level, difficulty = Difficulty.Normal, seed = seed }; MatchRules rules = MatchRules.For(plan.mode); rules.level = plan.level; rules.botSkill = 1; var m = new Match(rules, null, seed); plan.Attach(m); m.Join(0, "YOU", true); m.Begin(new int[0]); return m; }
    [Test] public void It_Tells_What_A_Creature_Knows_Wants_And_Why()
    {
        Match m = Alone(3); for (int i = 0; i < 1800; i++) { m.Step(1 / 30f); m.events.Clear(); } Actor me = m.solo.me; Actor beast = Inspector.Heads(m).First(a => a.Infected); var h = (HunterBrain)m.brains[beast.index]; h.Set(me); for (int i = 0; i < 30; i++) m.Step(1 / 30f);
        string t = string.Join("\n", Inspector.Of(m, beast)); foreach (string k in new[] { "GOAL", "STATE", "AFTER", "NATURE", "BECAUSE", "thinks they are in" }) StringAssert.Contains(k, t); foreach (Actor a in m.Actors) if (a.used) Assert.IsNotEmpty(Inspector.Of(m, a));
    }
    [Test] public void Looking_Changes_Nothing()
    {
        Match a = Alone(4), b = Alone(4); for (int i = 0; i < 900; i++) { a.Step(1 / 30f); b.Step(1 / 30f); a.events.Clear(); b.events.Clear(); if (i % 10 == 0) foreach (Actor x in Inspector.Heads(a)) Inspector.Of(a, x); } foreach (Actor x in a.Actors) if (x.used) Assert.AreEqual(0, Vec3.Distance(x.pose.head, b.Actors[x.index].pose.head), 1e-5f, x.name);
    }
}
}
