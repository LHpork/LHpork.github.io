using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
/// <summary>The large ones, and what is there to fight them with.</summary>
public class BossTests
{
    static Match Run(int mission, float limit, Action<Match, Boss> watch, bool plays = true, Difficulty d = Difficulty.Normal)
    {
        var plan = new SoloPlan { mission = mission, level = MissionInfo.Of(mission).level, seed = 3, difficulty = d }; MatchRules rules = MatchRules.For(plan.mode); rules.level = plan.level; rules.botSkill = 1; var m = new Match(rules, null, plan.seed); plan.Attach(m); Actor a = m.Join(0, "YOU", true); a.connected = true; m.Begin(Array.Empty<int>()); var u = new Understudy(m, a); m.brains[0] = u; u.Placed(a.pose.head, a.pose.headRot.Yaw); int beat = -1;
        while (!m.Over && m.time < limit && m.solo.Result == Outcome.None) { a.health = Math.Max(a.health, 60); a.infection = 0; a.immune = 1; m.Step(1 / 30f); if (m.solo.boss != null) watch(m, m.solo.boss); if (m.solo is Story s && s.At != beat) { beat = s.At; u.Onward(); } if (!plays && m.solo.boss != null && m.solo.Order.StartsWith("The lift takes", StringComparison.Ordinal)) { a.health = 100; m.brains[0] = null; } else m.brains[0] = u; m.solo.speeches.Clear(); m.solo.cues.Clear(); m.solo.news.Clear(); m.events.Clear(); } return m;
    }

    /// <summary>Without a single weapon: the machines are enough. It goes through all three of its lives, and each time somebody is told what is different.</summary>
    [TestCase(4, Variant.Prototype)] [TestCase(8, Variant.Abomination)] public void The_Machines_Are_Enough(int mission, Variant kind)
    {
        var phases = new HashSet<int>(); var orders = new HashSet<string>(); float woke = -1, last = 0, tell = 0, least = 100, stood = 0; int fired = 0; Boss b = null; Match m = Run(mission, 700, (x, k) => { b = k; Assert.AreEqual(kind, k.kind); if (!k.Awake) { stood = x.time; return; } if (woke < 0) woke = x.time; phases.Add(k.Phase); orders.Add(x.solo.Help); fired = k.Fired; last = x.time; if (x.time > tell && x.time < woke + 90) { tell = x.time + 4; TestContext.WriteLine($"{x.time - woke:0} {k.Phase} {k.Left:0.00} at {k.Body.pose.head} {k.Body.act} {x.solo.Brain(k.Body)?.Mood} me {x.solo.me.pose.head} {x.brains[0]?.Mood} " + string.Join(" ", k.machines.Select(q => $"[{q.device} {q.field} {x.state.devices[q.device].value:0.0} {q.rest:0} {q.set}]"))); } if (!k.Dead) { Assert.That(k.Body.health, Is.LessThanOrEqualTo(least + 0.01f), "it does not heal"); least = k.Body.health; } });
        TestContext.WriteLine($"{last - woke:0} s, {fired} times, {b?.Missed} beside it; {string.Join(" | ", orders)}"); Assert.That(phases, Is.EquivalentTo(new[] { 0, 1, 2 })); Assert.IsTrue(b.Dead && b.Left <= 0, "it is dead"); float dead = last; Assert.That(dead - woke, Is.InRange(40, 420)); Assert.That(orders.Count, Is.GreaterThanOrEqualTo(3)); Assert.AreEqual(Outcome.Won, m.solo.Result, m.solo.Order);
    }
    /// <summary>One need not beat it: whoever stays alive until the lift is there may leave.</summary>
    [Test] public void Holding_Out_Is_Enough() { bool died = false; Match m = Run(8, 2400, (x, k) => died |= k.Dead && k.Left <= 0 && x.solo is Story s && k.Awake && k.Time < 90, false); Assert.IsFalse(died); Assert.AreEqual(Outcome.Won, m.solo.Result, m.solo.Order + " at " + m.solo.me.pose.head + " " + m.brains[0]?.Mood + " lift " + m.solo.Value("exit_lift") + " boss " + m.solo.boss?.Body?.pose.head + " " + m.solo.boss?.Dead); }

    static Match Arena(Variant v, out Boss b)
    {
        var plan = new SoloPlan { mode = GameMode.LastStand, arena = 3, level = "site09", seed = 4 }; MatchRules rules = MatchRules.For(plan.mode); rules.level = plan.level; var m = new Match(rules, null, plan.seed); plan.Attach(m); Actor a = m.Join(0, "YOU", true); a.connected = true; m.Begin(Array.Empty<int>()); m.brains[0] = null; m.Step(1 / 30f); b = m.solo.boss = new Boss(m.solo, v, "TURB").WithAll(2).Stand(new Vec3(33, 0, -11), 0); b.Wake(); for (int i = 0; i < 90; i++) { m.solo.me.health = 100; m.Step(1 / 30f); } return m;
    }
    /// <summary>Whatever hits it, it never loses two of its lives at once, and what hurts it is another thing each time.</summary>
    [Test] public void It_Changes_When_It_Has_To()
    {
        Match m = Arena(Variant.Abomination, out Boss b); Actor me = m.solo.me; float With(Harm h) => m.Wound(b.Body, me, h, 20, 0, HitZone.Body, b.Body.pose.Chest, Vec3.Zero); void Wait(float s) { for (float t = 0; t < s; t += 1 / 30f) { me.health = 100; m.Warp(me, new Vec3(27, 0.9f, -2), 0); m.Step(1 / 30f); } } b.Body.act = Act.None; Assert.That(With(Harm.Shock), Is.GreaterThan(With(Harm.Fire) * 1.2f)); m.Wound(b.Body, me, Harm.Shock, 90000, 0, HitZone.Body, b.Body.pose.Chest, Vec3.Zero); Assert.AreEqual(1, b.Phase); Assert.AreEqual(66, b.Body.health, 0.1f); Assert.That(With(Harm.Fire), Is.LessThan(8), "while it changes nothing gets through"); Wait(3.4f);
        b.Body.act = Act.None; b.Body.fury = 0; Assert.That(With(Harm.Fire), Is.GreaterThan(With(Harm.Shock) * 2)); m.Wound(b.Body, me, Harm.Fire, 90000, 0, HitZone.Body, b.Body.pose.Chest, Vec3.Zero); Assert.AreEqual(2, b.Phase); Wait(3.4f); b.Body.act = Act.None; b.Body.fury = 0; Assert.That(With(Harm.Blunt), Is.GreaterThan(With(Harm.Fire))); Assert.IsTrue(b.Body.Up); m.Wound(b.Body, me, Harm.Bolt, 90000, 0, HitZone.Body, b.Body.pose.Chest, Vec3.Zero); m.Step(1 / 30f); Assert.IsTrue(b.Dead); Assert.IsFalse(b.Body.Up);
    }
    /// <summary>Its back is shut until it has been brought down.</summary>
    [Test] public void The_Plates_Open_When_It_Is_Down() { Match m = Arena(Variant.Prototype, out Boss b); Actor me = m.solo.me; b.Body.act = Act.None; b.Body.fury = 0; float shut = m.Wound(b.Body, me, Harm.Bolt, 10, 0, HitZone.Weak, b.Body.pose.Chest, Vec3.Zero); m.Stun(b.Body, 4, me); Assert.AreEqual(Act.Stunned, b.Body.act); float open = m.Wound(b.Body, me, Harm.Bolt, 10, 0, HitZone.Weak, b.Body.pose.Chest, Vec3.Zero); Assert.That(open, Is.GreaterThan(shut * 6)); }

    /// <summary>In every mission after the first there is something to fight with, and it can be reached.</summary>
    [Test] public void There_Is_Something_To_Fight_With()
    {
        for (int i = 1; i < SoloSave.Missions; i++) { var plan = new SoloPlan { mission = i, level = MissionInfo.Of(i).level, seed = 3 }; MatchRules rules = MatchRules.For(plan.mode); rules.level = plan.level; var m = new Match(rules, null, 3); plan.Attach(m); m.Join(0, "YOU", true).connected = true; m.Begin(Array.Empty<int>()); var arms = m.state.items.Where(x => x.where == ItemWhere.World && Weapon.Is(x.kind)).ToList(); Assert.That(arms, Is.Not.Empty, "mission " + (i + 1)); foreach (Item x in arms) { Assert.IsNotNull(m.level.RoomAt(x.position), x.kind + " in mission " + (i + 1)); if (Weapon.Of(x.kind).Fires && x.kind != ItemKind.Pulser) Assert.IsTrue(m.state.items.Any(y => y.where == ItemWhere.World && Weapon.IsAmmo(y.kind) && Weapon.Of(x.kind).Takes(Weapon.AmmoOf(y.kind))), "nothing to load " + x.kind + " with in mission " + (i + 1)); } Assert.That(m.state.items.Count(x => x.where != ItemWhere.Gone && x.kind != ItemKind.None), Is.LessThan(MatchState.MaxItems)); }
    }
}
}
