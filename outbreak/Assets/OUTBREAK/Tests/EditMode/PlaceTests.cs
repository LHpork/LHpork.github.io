using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
/// <summary>The building remembers: what is broken stays broken, what is torn out stays out for a while, and nobody is ever shut in by it.</summary>
public class PlaceTests
{
    static Contract Of(string level, Route route, byte depth = 1, Modifier with = 0) { var c = new Contract { route = route, depth = depth, seed = 1, modifiers = with }; while (c.Where.level != level) c.seed++; return c; }
    static Match Down(SoloSave save, Contract c, uint seed = 7)
    {
        var plan = new SoloPlan { mode = GameMode.Expedition, contract = c, level = c.Where.level, seed = seed, save = save }; MatchRules rules = MatchRules.For(plan.mode); rules.level = plan.level; var m = new Match(rules, null, plan.seed); plan.Attach(m); Actor me = m.Join(0, "YOU", true); me.connected = true; m.Begin(Array.Empty<int>()); m.brains[0] = null; m.solo.director.ambient = false; Step(m); return m;
    }
    static Match Tell(SoloSave save, int mission, bool plus = false) { var plan = new SoloPlan { mode = GameMode.Story, mission = mission, level = MissionInfo.Of(mission).level, seed = 7, save = save, plus = plus }; MatchRules rules = MatchRules.For(plan.mode); rules.level = plan.level; var m = new Match(rules, null, plan.seed); plan.Attach(m); Actor me = m.Join(0, "YOU", true); me.connected = true; m.Begin(Array.Empty<int>()); m.brains[0] = null; Step(m); return m; }
    static void Step(Match m, float seconds = 0.1f) { for (float t = 0; t < seconds; t += 1 / 30f) m.Step(1 / 30f); }
    static int[] All(Match m, DeviceKind k) => m.level.devices.Where(d => d.kind == k && d.breakable && !m.state.devices[d.id].Has(DeviceFlags.Locked)).Select(d => d.id).ToArray();

    [Test] public void What_Is_Broken_Is_Still_Broken_The_Next_Time()
    {
        var save = new SoloSave(); Contract c = Of("quarters", Route.Containment); Match m = Down(save, c); int glass = All(m, DeviceKind.Pane).Append(-1).First(), door = All(m, DeviceKind.Door).First(), locker = All(m, DeviceKind.Cabinet).First(); foreach (int i in new[] { glass, door, locker }) if (i >= 0) m.Break(i, m.solo.me, 99); Step(m); m.solo.Leave();
        save = MindTests.ReadBack(MindTests.Written(save)); Match n = Down(save, c, 9); foreach (int i in new[] { glass, door, locker }) if (i >= 0) Assert.IsTrue(n.state.devices[i].Has(DeviceFlags.Broken), n.level.devices[i].name); Assert.IsFalse(n.state.devices[All(n, DeviceKind.Door).First(i => i != door)].Has(DeviceFlags.Broken), "the others are whole"); Assert.AreEqual(2, n.solo.Visits); Assert.IsFalse(n.place.panels[door].enabled, "one can walk through where the door was");
    }
    [Test] public void Half_Of_The_Lockers_Always_Stand()
    {
        var save = new SoloSave(); Contract c = Of("quarters", Route.Containment); Match m = Down(save, c); int[] all = m.level.devices.Where(d => d.kind == DeviceKind.Cabinet).Select(d => d.id).ToArray(); foreach (int i in all) { save.book.clock += 5; m.solo.book.Site("quarters").Set(Change.Broken, i, m.level.devices[i].position, m.solo.book.Now); } m.solo.Leave(); Match n = Down(save, c); int broken = all.Count(i => n.state.devices[i].Has(DeviceFlags.Broken)); Assert.That(broken, Is.LessThanOrEqualTo(all.Length / 2)); Assert.That(broken, Is.GreaterThan(0)); Assert.IsTrue(n.state.devices[all.Last()].Has(DeviceFlags.Broken), "the last one is still down");
    }
    [Test] public void Growth_Comes_On_With_Every_Visit_And_Begins_Again_When_It_Is_Torn_Out()
    {
        var save = new SoloSave(); Contract c = Of("bloom", Route.Containment); var seen = new List<int[]>(); int[] nodes = null; for (int visit = 0; visit < 6; visit++) { Match m = Down(save, c, 7); nodes ??= m.level.devices.Where(d => d.kind == DeviceKind.GrowthNode).Select(d => d.id).ToArray(); Step(m, 3); seen.Add(nodes.Select(i => Solo.StageOf(m.state.devices[i].value)).ToArray()); if (visit < 5) { m.solo.Leave(); save.book.Done(); } if (visit == 5) { int k = nodes.OrderByDescending(i => m.state.devices[i].value).First(); m.Break(k, m.solo.me, 99); Step(m); Assert.AreEqual(0, m.state.devices[k].value); m.solo.Leave(); Match n = Down(save, c, 7); Assert.AreEqual(0, Solo.StageOf(n.state.devices[k].value), "torn out"); n.solo.Leave(); n = Down(save, c, 7); Assert.AreEqual(1, Solo.StageOf(n.state.devices[k].value), "and there it is again"); } }
        string all = string.Join(" | ", seen.Select(s => string.Join(",", s))); for (int i = 1; i < seen.Count; i++) for (int k = 0; k < nodes.Length; k++) Assert.That(seen[i][k], Is.GreaterThanOrEqualTo(Math.Min(2, seen[i - 1][k])), all); Assert.That(seen[5].Max(), Is.GreaterThanOrEqualTo(2), all); Assert.That(seen[0].Max(), Is.LessThanOrEqualTo(2), all);
    }
    [Test] public void Fire_Drives_A_Growth_Back()
    {
        var save = new SoloSave(); Contract c = Of("bloom", Route.Containment); Match m = Down(save, c); int k = m.level.devices.First(d => d.kind == DeviceKind.GrowthNode).id; DeviceNow n = m.state.devices[k]; n.value = n.goal = 0.62f; n.timer = 30; n.health = 4; Step(m, 5); Assert.That(n.value, Is.EqualTo(0.62f).Within(0.01f), "it stays as it is by itself"); Item f = m.Spawn(ItemKind.Flare, m.level.devices[k].position + new Vec3(0.3f, 0, 0.6f), 0); f.active = true; f.timer = 60; Step(m, 7); Assert.That(n.value, Is.LessThan(0.3f));
    }
    [Test] public void Burns_And_Bodies_Leave_Marks_Where_They_Were()
    {
        var save = new SoloSave(); Contract c = Of("quarters", Route.Containment); Match m = Down(save, c); Vec3 at = m.solo.me.pose.head + new Vec3(0, -0.8f, 1.5f); m.Say(EventKind.ShotHit, 0, -1, at, 0, (int)Ammo.Shell); m.Say(EventKind.ShotHit, 0, -1, at + new Vec3(2, 0, 0), 0, (int)Ammo.Shell); m.Say(EventKind.ShotHit, 0, -1, at + new Vec3(0.1f, 0, 0), 0, (int)Ammo.Shell); Actor a = m.solo.Release(Creature.Stalker, at + Vec3.Up * 0.8f); m.Die(a, m.solo.me, Harm.Fire); Step(m); m.solo.Leave();
        Match n = Down(MindTests.ReadBack(MindTests.Written(save)), c); Assert.AreEqual(2, n.solo.scars.Count(s => s.what == Change.Burnt), "two places, not three"); Assert.AreEqual(1, n.solo.scars.Count(s => s.what == Change.Remains && s.detail == (int)Creature.Stalker));
    }
    [Test] public void What_Was_Repaired_Holds_And_What_Was_Left_Dark_Is_Dark_Once()
    {
        var save = new SoloSave(); Contract c = Of("quarters", Route.Containment); Match m = Down(save, c); Room here = m.level.RoomAt(m.solo.me.pose.head); m.solo.Power(here.zone, false); m.solo.Leave(); Match n = Down(save, c); Assert.IsFalse(n.state.Powered(here.zone), "nobody has been here since"); n.solo.Power(here.zone, true); n.solo.Leave(); n = Down(save, c); Assert.IsTrue(n.state.Powered(here.zone));
        int gen = n.level.devices.First(d => d.room >= 0 && d.kind != DeviceKind.Pane).id; Zone z = n.level.rooms[n.level.devices[gen].room].zone; n.Say(EventKind.GeneratorOn, 0, gen, n.level.devices[gen].position); Step(n); Assert.IsTrue(n.solo.Repaired(z)); n.solo.Power(z, false); n.solo.Leave(); n = Down(save, c); Assert.IsTrue(n.state.Powered(z), "what runs keeps running");
    }
    [Test] public void Breaking_Off_A_Mission_Takes_Back_What_Was_Broken_In_It()
    {
        var save = new SoloSave(); Match m = Tell(save, 1); int pane = All(m, DeviceKind.Pane).First(); m.Break(pane, m.solo.me, 99); Step(m); Assert.IsTrue(save.book.Site(m.level.id).Has(Change.Broken, pane)); save = MindTests.ReadBack(MindTests.Written(save)); Match n = Tell(save, 1); Assert.IsFalse(n.state.devices[pane].Has(DeviceFlags.Broken), "that never happened");
    }
    [Test] public void Playing_Again_Finds_The_Place_As_It_Is_And_Writes_Only_When_Done()
    {
        var save = new SoloSave(); Match m = Tell(save, 1, true); int[] panes = All(m, DeviceKind.Pane); save.book.Site(m.level.id).Set(Change.Broken, panes[0], m.level.devices[panes[0]].position, 5); m = Tell(save, 1, true); Assert.IsTrue(m.state.devices[panes[0]].Has(DeviceFlags.Broken)); m.Break(panes[1], m.solo.me, 99); Step(m); Assert.IsFalse(save.book.Site(m.level.id).Has(Change.Broken, panes[1])); Assert.IsTrue(m.solo.book.Site(m.level.id).Has(Change.Broken, panes[1]));
    }
    /// <summary>The worst that anybody can have done to the place: everything that breaks is broken, everywhere, and all growth is as thick as it gets.</summary>
    static SoloSave Wrecked()
    {
        var s = new SoloSave(); s.book.clock = 5000; foreach (string id in new[] { "ward", "site09", "under", "relay", "bloom", "quarters", "core" }) { SiteRecord r = s.book.Site(id); LevelDef l = Levels.Get(id); foreach (DeviceDef d in l.devices) if (d.breakable && r.marks.Count < SiteRecord.Most - 4) r.Set(d.kind == DeviceKind.GrowthNode ? Change.Grown : Change.Broken, d.id, d.position, 100, d.kind == DeviceKind.GrowthNode ? 4 : 0); } return s;
    }
    [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)] [TestCase(9)]
    public void A_Wrecked_Place_Can_Still_Be_Finished(int mission)
    {
        SoloSave save = Wrecked(); int won = 0; for (uint seed = 3; seed < 6 && won == 0; seed++) { Match m = DescentTests.Mission(mission, save, seed); if (m.solo.Result == Outcome.Won) won++; } Assert.AreEqual(1, won);
    }
    [TestCase(Route.Maintenance)] [TestCase(Route.Laboratory)] [TestCase(Route.Containment)] public void Nobody_Is_Shut_In_On_An_Expedition(Route route)
    {
        for (uint seed = 1; seed < 7; seed++) { SoloSave save = Wrecked(); var c = new Contract { route = route, depth = (byte)(1 + seed % 3), seed = seed }; Match m = Down(save, c, seed); var x = (Expedition)m.solo; var legs = new PathAgent { height = 0.7f, device = i => m.level.devices[i].kind == DeviceKind.Pane && !m.state.devices[i].Has(DeviceFlags.Broken) || m.level.devices[i].kind == DeviceKind.GrowthNode && m.state.devices[i].value > 0.35f || m.state.devices[i].Has(DeviceFlags.Locked) && m.state.devices[i].value < 0.6f ? float.PositiveInfinity : 0 }; var p = new PathFinder(m.place.nav); p.Flood(m.place.nav.Nearest(x.me.pose.head, 2, 1, 2), legs, 500); Assert.IsFalse(float.IsInfinity(p.CostTo(m.place.nav.Nearest(x.Out, 2, 1, 2))), route + " " + seed + " " + c.Where.name); }
    }
}
}
