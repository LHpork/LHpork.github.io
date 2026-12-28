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

    /// <summary>In a match with others something to fight with lies about, and those nobody plays know what to do with it.</summary>
    [Test] public void Nobody_Is_Helpless_Among_Others()
    {
        int shots = 0, blows = 0, taken = 0, loaded = 0; for (uint seed = 1; seed <= 4; seed++) { var m = new Match(new MatchRules(), null, seed); for (int i = 0; i < 8; i++) m.Join(i, "B" + i, true); m.Begin(new[] { 7 }); var arms = m.state.items.Where(x => x.where == ItemWhere.World && Weapon.Is(x.kind)).ToList(); Assert.That(arms.Count, Is.InRange(3, 7)); Assert.That(m.state.items.Count(x => x.kind != ItemKind.None && x.where != ItemWhere.Gone), Is.LessThan(MatchState.MaxItems)); while (!m.Over && m.time < 420) { m.Step(1 / 30f); foreach (GameEvent e in m.events) { if (e.kind == EventKind.Shot) shots++; if (e.kind == EventKind.Stowed && e.value > 0 && Weapon.Is((ItemKind)e.extra)) taken++; if (e.kind == EventKind.Wounded && e.actor >= 0 && e.actor < 8) blows++; if (e.kind == EventKind.Opened) loaded++; } m.events.Clear(); } }
        TestContext.WriteLine($"{taken} put away, {shots} shots, {loaded} opened, {blows} wounds"); Assert.That(taken, Is.GreaterThan(2)); Assert.That(shots + blows, Is.GreaterThan(2));
    }

    static Match Depth(Route route, uint seed, byte depth, Action<Match, Expedition> watch, float limit)
    {
        var c = new Contract { route = route, seed = seed, depth = depth, difficulty = 1 }; var plan = new SoloPlan { mode = GameMode.Expedition, contract = c, level = c.Where.level, seed = seed + 40, save = new SoloSave() }; MatchRules rules = MatchRules.For(plan.mode); rules.level = plan.level; rules.botSkill = 1; var m = new Match(rules, null, plan.seed); plan.Attach(m); Actor a = m.Join(0, "YOU", true); a.connected = true; m.Begin(Array.Empty<int>()); var x = (Expedition)m.solo; var u = new Understudy(m, a); m.brains[0] = u; u.Placed(a.pose.head, a.pose.headRot.Yaw);
        while (!m.Over && m.time < limit && x.Result == Outcome.None) { a.health = Math.Max(a.health, 60); a.infection = 0; watch(m, x); m.Step(1 / 30f); x.speeches.Clear(); x.cues.Clear(); x.news.Clear(); m.events.Clear(); } return m;
    }
    /// <summary>What stands behind glass stays there as long as nobody goes in, wakes when somebody does, and nobody ever has to.</summary>
    [Test] public void What_Stands_Behind_Glass_Is_Left_Alone_Or_Not()
    {
        int cages = 0, woke = 0; for (uint seed = 1; seed < 30 && cages < 6; seed++) { bool had = false; Match m = Depth((Route)(seed % 3), seed, 3, (x, e) => { if (e.CagedIn >= 0 && !had) { had = true; cages++; } }, 0.2f); var run = (Expedition)m.solo; if (!had) continue; Actor v = run.Inmate; Assert.IsTrue(run.Brain(v).passive); Assert.Greater(m.state.items.Count(i => i.where == ItemWhere.World && Vec3.Distance(i.position, v.pose.head) < 3), 1, "something worth having lies there"); m.brains[0] = null; Vec3 was = v.pose.head; for (int i = 0; i < 300; i++) { m.Step(1 / 30f); m.events.Clear(); } if (run.Inmate == null) continue; Assert.Less(Vec3.Distance(was, v.pose.head), 0.5f, "it waits"); m.Warp(run.me, v.pose.head + new Vec3(1.6f, 0, 0), 0); for (int i = 0; i < 120; i++) { run.me.health = 100; m.Step(1 / 30f); m.events.Clear(); } if (run.Inmate == null) woke++; }
        TestContext.WriteLine($"{cages} cages, {woke} opened"); Assert.GreaterOrEqual(cages, 3); Assert.Greater(woke, 1);
    }
    /// <summary>From two sides: never out of thin air, and one gets out of it.</summary>
    [Test] public void They_Come_From_Two_Sides_And_One_Gets_Out()
    {
        int pinned = 0, won = 0, runs = 0; var bad = new List<string>(); for (uint seed = 3; seed < 40 && pinned < 3 && runs < 9; seed++) { var c = new Contract { seed = seed, depth = 6, route = (Route)(seed % 3) }; if (!c.Pincers) continue; runs++; bool pin = false; Match m = Depth(c.route, seed, 6, (x, e) => { if (e.Pinned && !pin) { pin = true; foreach (Actor a in x.Actors) if (a.used && a.Infected && x.solo.Brain(a) is HunterBrain h && h.OnErrand && x.solo.Sees(a.pose.head)) bad.Add($"seed {seed}: seen when it came, {a.creature} at {a.pose.head} from {x.solo.me.pose.head}"); } }, 700); if (pin) { pinned++; if (m.solo.Result == Outcome.Won) won++; } }
        TestContext.WriteLine($"{runs} depths, {pinned} times between two, {won} got out"); Assert.IsEmpty(bad, string.Join("\n", bad)); Assert.Greater(pinned, 0); Assert.Greater(won, 0);
    }

    /// <summary>In the arenas they come as well, late, and each of them can be beaten or outlasted.</summary>
    [TestCase(14, Variant.Prototype)] [TestCase(20, Variant.Abomination)] public void They_Come_To_The_Arena(int wave, Variant kind)
    {
        for (int arena = 0; arena < Outbreak.Simulation.Arena.All.Length; arena++)
        {
            var plan = new SoloPlan { mode = GameMode.LastStand, arena = arena, level = Outbreak.Simulation.Arena.All[arena].level, seed = 4 }; MatchRules rules = MatchRules.For(plan.mode); rules.level = plan.level; rules.botSkill = 1; var m = new Match(rules, null, plan.seed); plan.Attach(m); Actor a = m.Join(0, "YOU", true); a.connected = true; m.Begin(Array.Empty<int>()); var l = (LastStand)m.solo; var u = new Understudy(m, a); m.brains[0] = u; u.Placed(a.pose.head, a.pose.headRot.Yaw); typeof(LastStand).GetProperty("Wave").SetValue(l, wave - 1); Boss b = null; float t = 0;
            while (l.Wave <= wave && t < 330 && !m.Over) { a.health = 100; a.infection = 0; m.Step(1 / 30f); t += 1 / 30f; b ??= l.boss; if (l.Wave == wave && l.Resting) break; l.speeches.Clear(); l.cues.Clear(); l.news.Clear(); m.events.Clear(); }
            Assert.IsNotNull(b, $"arena {arena} wave {l.Wave} {l.How} t {t} resting {l.Resting} left {l.Left} me {a.pose.head} over {m.Over} {l.Result}"); Assert.AreEqual(kind, b.kind); TestContext.WriteLine($"arena {arena}: {b.machines.Count} machines, fired {b.Fired}, dead {b.Dead}, after {t:0} s"); Assert.IsTrue(l.Resting, "arena " + arena + " goes on after it"); Assert.IsNull(l.boss);
        }
    }
    /// <summary>The last of them finds its voice once it has been hurt. It can be cut short while it draws breath, and not otherwise.</summary>
    [Test] public void The_Last_One_Can_Be_Cut_Short()
    {
        var plan = new SoloPlan { mission = 9, level = MissionInfo.Of(9).level, seed = 3 }; MatchRules rules = MatchRules.For(plan.mode); rules.level = plan.level; var m = new Match(rules, null, 3); plan.Attach(m); Actor me = m.Join(0, "YOU", true); me.connected = true; m.Begin(Array.Empty<int>()); m.brains[0] = null; m.Step(1 / 30f); foreach (Actor o in m.Actors) if (o.used && o != me) m.solo.Remove(o); Vec3 at = new Vec3(0, 10, 21); Actor v = m.solo.Release(Creature.Origin, at); var b = m.brains[v.index] as OriginBrain; Assert.IsNotNull(b); b.Placed(at, 0); b.mode = OriginBrain.Mode.Awake;
        void Hit(HitZone z, float n) => m.Wound(v, me, Harm.Bolt, n, 0, z, v.pose.Chest, Vec3.Zero); Hit(HitZone.Weak, 600); Assert.AreEqual(1, b.Phase); int cries = 0; bool cut = false; for (float t = 0; t < 140 && !(cut && b.Cries > cries); t += 1 / 30f) { me.health = 100; me.infection = 0; m.Step(1 / 30f); m.events.Clear(); if (b.DrawsBreath && !cut) { Hit(HitZone.Body, 5); Assert.IsTrue(b.DrawsBreath, "that is not where its breath is"); Hit(HitZone.Weak, 12); Assert.IsFalse(b.DrawsBreath); Assert.AreEqual(1, b.Cut); Assert.AreEqual(Act.Stunned, v.act); cut = true; cries = b.Cries; } } Assert.IsTrue(cut); Assert.Greater(b.Cries, cries, "left alone it cries out");
    }
}
}
