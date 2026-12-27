using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;
using Finding = Outbreak.Simulation.Find;

namespace Outbreak.Tests
{
/// <summary>Playing alone, through the whole game: the machine in the holding area, the way down, the pause, getting caught, and how it ends.</summary>
public class SoloTests
{
    string dir; [SetUp] public void Here() { dir = Path.Combine(Path.GetTempPath(), "outbreak-solo-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); } [TearDown] public void Gone() { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    const string T = "term_solo";

    /// <summary>Somebody who has seen everything.</summary>
    static void Fill(SoloSave a) { a.xp = 60000; a.abilities = 31; a.recipes = 0xFFFFFFFF; a.endings = 7; a.plus = 1; a.secrets = 1023; for (int i = 0; i < 4; i++) a.finds[i] = 0xFFFFFFFF; for (int i = 0; i < SoloSave.Missions; i++) { a.missions[i].done = 15; a.missions[i].grade = (byte)(1 + i % 5); a.missions[i].challenges = 31; a.missions[i].best = 3599; } for (int i = 1; i < SoloSave.Beasts; i++) { a.insights[i] = 63; a.met[i] = 999; a.escaped[i] = 99; a.stunned[i] = 99; } a.variants = 0xFFFF; for (int i = 0; i < 6; i++) a.materials[i] = 99; for (int k = 0; k < SoloSave.Arenas; k++) for (int i = 0; i < 7; i++) a.Enter(new StandRecord { arena = (byte)k, wave = (byte)(20 + i), downed = 999, time = 3599, unhurt = 999, difficulty = 3 }); for (int i = 0; i < a.stats.Length; i++) a.stats[i] = 123456; }

    /// <summary>Lets the understudy walk, and the headset go where they go.</summary>
    static void Ride(Headset h, Func<bool> until, float most, bool brave = true, Action each = null)
    {
        Solo run = null; Understudy u = null; int beat = -2; for (float t = 0; t < most && !until(); t += h.dt)
        {
            Solo s = h.g.Run; if (s != null && s != run) { run = s; if (s.me == null) { run = null; h.Frame(); continue; } u = new Understudy(s.m, s.me); s.m.brains[s.me.index] = u; u.Placed(s.me.pose.head, s.me.pose.headRot.Yaw); beat = -2; }
            if (run != null && run.Result == Outcome.None) { if (run is Story y && y.At != beat) { beat = y.At; u.Onward(); } if (brave) { run.me.health = Math.Max(60, run.me.health); run.me.infection = 0; run.me.immune = 1; } h.rig.body.leftGrip = run.me.item0 >= 0; h.rig.body.rightGrip = run.me.item1 >= 0; run.me.warp++; run.me.warpTo = run.me.pose.head; run.me.warpYaw = run.me.pose.headRot.Yaw; } h.Frame(); each?.Invoke();
        }
        h.rig.body.leftGrip = h.rig.body.rightGrip = false; if (run != null && run.m.brains[run.me.index] == u) run.m.brains[run.me.index] = null;
    }
    static void Menu(Headset h) { h.rig.menu = true; h.Frame(); h.rig.menu = false; h.Run(0.3f); }

    [Test] public void Every_Page_Of_The_Machine_Is_In_Place()
    {
        using var h = new Headset(dir); h.Run(0.3f); var wrong = new List<string>(); int looked = 0; void Look(string page) { Panel p = h.Panel(T); p.Fresh(); h.Frame(); looked++; Layout.Check(p, page, wrong); } h.Before(T);
        for (int full = 0; full < 2; full++)
        {
            if (full == 1) Fill(h.g.alone); string f = full + " "; Look(f + "first"); h.Press(T, "d0"); Look(f + "campaign"); for (int i = 0; i < 10; i++) { h.Press(T, "m" + i); Look(f + "mission " + i); if (full == 0 && i > 0) Assert.IsFalse(h.Has(T, "new"), "a mission that is not open yet cannot be started"); else Assert.IsTrue(h.Has(T, "new")); } h.Press(T, "m0"); for (int i = 0; i < 4; i++) { h.Press(T, "hard" + i); Assert.AreEqual(i, h.g.alone.difficulty); Look(f + "hard " + i); } h.Press(T, "hard1"); if (full == 1) { h.Press(T, "plus"); Look(f + "plus"); h.Press(T, "plus"); }
            h.g.alone.going = new Checkpoint { mission = 0, beat = 2, time = 300 }; Look(f + "going"); Assert.IsTrue(h.Has(T, "on")); if (full == 1) { h.Press(T, "m3"); h.Press(T, "new"); Look(f + "sure"); Assert.IsFalse(h.g.InMatch, "it asks before a saved place is given up"); h.Press(T, "no"); Assert.IsNotNull(h.g.alone.going); } h.Press(T, "back"); Look(f + "first going"); h.g.alone.going = null;
            h.Press(T, "d1"); for (int i = 0; i < 3; i++) h.Press(T, "r" + i); for (int i = 0; i < 6; i++) h.Press(T, "x" + i); Look(f + "expedition"); for (int i = 0; i < 6; i++) h.Press(T, "x" + i); h.Press(T, "r0"); foreach (byte done in new byte[] { 0, 7 }) { h.g.alone.contract = new Contract { route = Route.Laboratory, depth = (byte)(done + 1), finished = done, seed = 5, modifiers = (Modifier)63, xp = 12345, difficulty = 3 }; for (int i = 0; i < 6; i++) h.g.alone.contract.haul[i] = 88; Look(f + "camp " + done); Assert.IsTrue(h.Has(T, "deep")); Assert.IsTrue(h.Has(T, done > 0 ? "up" : "drop")); } int xp = h.g.alone.xp; h.Press(T, "up"); Assert.IsNull(h.g.alone.contract); Assert.AreEqual(xp + 12345, h.g.alone.xp, "what was carried up counts"); h.Press(T, "back");
            h.Press(T, "d2"); for (int i = 0; i < 5; i++) { h.Press(T, "a" + i); Look(f + "arena " + i); } h.Press(T, "back"); h.Press(T, "grow"); for (int i = 0; i < 5; i++) { h.Press(T, "br" + i); Look(f + "branch " + i); } if (full == 1) for (int i = 0; i < 5; i++) { h.Press(T, "g" + i); Assert.AreEqual(i, h.g.alone.ability); } h.Press(T, "back");
            h.Press(T, "d4"); for (int i = 0; i < 4; i++) { h.Press(T, "ar" + i); Look(f + "shelf " + i); } h.Press(T, "ar0"); for (int i = 1; i < 7; i++) { h.Press(T, "c" + i); Look(f + "creature " + i); } h.Press(T, "ar1"); for (int v = 0; v < 13; v++) { if (v > 0) h.Press(T, "v>"); Look(f + "files " + v); if (full == 1) for (int i = 0; i < Math.Min(8, Finding.In(v).Count); i++) { h.Press(T, "f" + i); Look(f + "file " + v + " " + i); } } for (int v = 0; v < 12; v++) h.Press(T, "v<"); h.Press(T, "back");
        }
        Assert.That(h.missing, Is.Empty, "signs that are not in the picture"); Assert.That(wrong, Is.Empty, string.Join("\n", wrong.Take(60))); TestContext.WriteLine(looked + " pages");
    }

    /// <summary>Points are earned, spent once, and what they bought is there the next time.</summary>
    [Test] public void Points_Are_Spent_And_Kept()
    {
        using (var h = new Headset(dir)) { h.Run(0.2f); h.g.alone.xp = 5000; int had = h.g.alone.Points; Assert.That(had, Is.GreaterThan(4)); h.Before(T); h.Press(T, "grow"); SkillInfo first = SkillInfo.All.First(k => (int)k.branch == 0 && SkillInfo.May(h.g.alone, k.skill)); h.Press(T, "k" + (int)first.skill); Assert.AreEqual(1, h.g.alone.Rank(first.skill)); Assert.AreEqual(had - 1, h.g.alone.Points); h.Run(1); }
        using (var h = new Headset(dir)) Assert.AreEqual(1, h.g.alone.skills.Sum(b => b));
        foreach (SkillInfo k in SkillInfo.All) { var a = new SoloSave { xp = 1000000 }; var line = new List<SkillInfo>(); for (SkillInfo q = k; q != null; q = q.needs == null ? null : SkillInfo.Of(q.needs.Value)) line.Insert(0, q); foreach (SkillInfo q in line) SkillInfo.Learn(a, q.skill); Assert.That(a.Rank(k.skill), Is.GreaterThan(0), k.name + " can be reached"); for (int i = 0; i < 9; i++) SkillInfo.Learn(a, k.skill); Assert.AreEqual(k.ranks, a.Rank(k.skill), k.name); }
    }

    /// <summary>The file survives damage, and what does not fit is thrown away rather than believed.</summary>
    [Test] public void What_Was_Done_Alone_Survives_A_Damaged_File()
    {
        string f = Path.Combine(dir, "descent.sav"); using (var h = new Headset(dir)) { h.Run(0.2f); Fill(h.g.alone); h.g.alone.going = new Checkpoint { mission = 4, beat = 3, time = 77 }; h.g.alone.going.kit.Add((ItemKind.Flare, 1)); h.g.alone.contract = new Contract { depth = 3, finished = 2, seed = 9 }; h.g.Kept(0); h.Run(0.3f); h.g.alone.xp++; h.g.Kept(0); h.Run(0.3f); } Assert.IsTrue(File.Exists(f));
        byte[] b = File.ReadAllBytes(f); b[b.Length / 2] ^= 0x41; File.WriteAllBytes(f, b); using (var h = new Headset(dir)) { Assert.AreEqual(60000, h.g.alone.xp, "the version before"); Assert.AreEqual(4, h.g.alone.going.mission); Assert.AreEqual(ItemKind.Flare, h.g.alone.going.kit[0].kind); Assert.AreEqual(3, h.g.alone.contract.depth); Assert.AreEqual(25, h.g.alone.board.Count); }
        foreach (string s in Directory.GetFiles(dir, "descent*")) File.WriteAllBytes(s, new byte[] { 1, 2, 3 }); using (var h = new Headset(dir)) { Assert.AreEqual(0, h.g.alone.xp); Assert.IsFalse(h.g.SaveFailed); h.Run(0.2f); h.Before(T); Assert.IsTrue(h.Has(T, "go"), "one can always begin again"); }
    }

    /// <summary>The first mission from the red button to the next one, with everything a person might do on the way.</summary>
    [Test] public void A_Mission_From_The_Terminal_To_The_Next_One()
    {
        using var h = new Headset(dir) { dt = 1 / 30f }; h.Run(0.3f); var wrong = new List<string>(); h.g.online.Leave(); h.Before(T); h.Press(T, "go"); Assert.IsTrue(h.Until(() => h.g.InMatch, 6), "it begins"); Assert.AreEqual("ward", h.g.State.level); Assert.AreEqual(GameMode.Story, h.g.State.mode); Assert.IsNotNull(h.g.Run); h.Run(1.5f); Assert.AreEqual(0, h.g.Dark, 0.4f, "one can see"); Assert.AreEqual(1, h.g.State.actors.Count(a => a.used && a.index < MatchState.Players), "nobody else is there"); Assert.IsFalse(h.g.Shared, "nobody can look for it");
        void Look(string page) { foreach (Panel p in h.g.screens.panels) if (p.shown) Layout.Check(p, page, wrong); } h.Run(3); Assert.That(h.Reads("wrist"), Does.Contain(h.g.Run.Order.Split(' ')[0])); Look("begin");
        // the wrist: making something
        h.Wrist(true); Assert.IsTrue(h.Panel("wrist").shown); h.Press("wrist", "mk"); Look("make"); h.Press("wrist", "mb"); h.g.alone.recipes = 0xFFFFFFFF; for (int i = 0; i < 6; i++) h.g.alone.materials[i] = 20; h.Press("wrist", "mk"); Look("make all"); h.Press("wrist", "q0"); Assert.AreEqual(1, h.g.Run.belt.Count, "it hangs on the belt"); h.Press("wrist", "mb"); Look("belt"); h.Wrist(false);
        // the pause: the world stands still, and the body with it
        Menu(h); Assert.IsTrue(h.Panel("front").shown); Look("pause"); float at = h.g.Run.Time; Vec3 stood = h.g.body.arms.head; h.hand[0] += Vec3.Down * 0.4f; h.Run(1.5f); h.hand[0] -= Vec3.Down * 0.4f; h.Run(0.5f); Assert.AreEqual(at, h.g.Run.Time, 0.05f, "time stands still"); Assert.AreEqual(0, Vec3.Distance(stood, h.g.body.arms.head), 0.05f); h.Press("front", "mt1"); for (int i = 0; i < 6; i++) { if (i > 0) h.Press("front", "st" + i); Look("pause settings " + i); } h.Press("front", "mt2"); Look("pause hands"); h.Press("front", "mt0"); Assert.IsTrue(h.Has("front", "sv"), "it is quiet here: one can save"); h.Press("front", "sv"); Assert.IsNotNull(h.g.alone.going); Look("pause saved"); h.Press("front", "m2"); Look("sure"); h.Press("front", "m4"); h.Press("front", "m0"); h.Run(0.5f); Assert.That(h.g.Run.Time, Is.GreaterThan(at), "and goes on");
        var pages = new HashSet<string>(); int n = 0; Ride(h, () => h.g.State.phase == MatchPhase.Results, 1200, true, () => { if (++n % 40 != 0) return; foreach (Panel p in h.g.screens.panels) if (p.shown) { Layout.Check(p, "on the way", wrong); pages.Add(p.id); } }); Assert.AreEqual(MatchPhase.Results, h.g.State.phase, $"it ends: {h.g.Run?.Order} after {h.g.Run?.Time}"); Assert.AreEqual(Outcome.Won, h.g.Run.Result); h.Run(4); Look("told"); string said = h.Reads("front"); Assert.That(said, Does.Contain("XP").And.Contain("WAKE UP")); int xp = h.g.alone.xp; Assert.That(xp, Is.GreaterThan(200)); Assert.IsTrue(h.g.alone.Did(0)); Assert.IsNull(h.g.alone.going); h.Run(30); Assert.AreEqual(MatchPhase.Results, h.g.State.phase, "nobody is hurried"); Assert.AreEqual(xp, h.g.alone.xp, "counted once");
        Assert.AreEqual(0, h.g.profile.career[(int)Stat.Matches], "it is not a match against others"); h.Press("front", "n1"); Assert.IsTrue(h.Until(() => h.g.Run is Story s && s.info.index == 1 && s.Result == Outcome.None, 6), "straight on"); Assert.AreEqual(MissionInfo.Of(1).level, h.g.State.level); h.Run(2); Menu(h); h.Press("front", "m2"); h.Press("front", "m3"); Assert.IsTrue(h.Until(() => !h.g.InMatch, 4), "back up"); h.Run(0.5f); Assert.AreEqual("lobby", h.g.place.level.id); Assert.AreEqual(GameMode.Outbreak, h.g.Lobby.rules.mode, "the lobby has its rules back"); h.Before(T); Assert.That(h.Reads(T), Does.Contain("FIRST CONTACT"));
        Assert.That(h.missing, Is.Empty); Assert.That(h.g.sound.Missing.Where(s => !s.StartsWith("vo_") && !s.StartsWith("log_")), Is.Empty); Assert.That(wrong, Is.Empty, string.Join("\n", wrong.Take(40))); TestContext.WriteLine(string.Join(",", pages) + ": " + said);
    }

    [Test] public void Things_Hang_On_The_Belt_By_Hand()
    {
        using var h = new Headset(dir) { dt = 1 / 60f }; h.Run(0.3f); h.g.Go(0, Difficulty.Normal, false, true); Assert.IsTrue(h.Until(() => h.g.InMatch, 6)); h.Run(1.5f); Solo s = h.g.Run; Actor me = s.me; h.rig.body.rightGrip = true; h.Run(0.2f); Assert.IsTrue(s.Give(1, ItemKind.Flare, 1)); h.Run(0.4f); Assert.That(me.Item(1), Is.GreaterThanOrEqualTo(0)); Vec3 belt = new Vec3(0.02f, -0.34f, 0.05f), was = h.hand[1]; h.hand[1] = belt; h.Run(0.4f); Assert.IsTrue(h.g.body.AtBelt(1)); h.rig.body.rightGrip = false; h.Run(0.4f); Assert.Less(me.Item(1), 0, "let go of"); Assert.AreEqual(1, s.belt.Count, "and there it hangs"); Assert.AreEqual(ItemKind.Flare, s.belt[0].kind);
        h.hand[1] = was; h.Run(0.4f); h.hand[1] = belt; h.Run(0.3f); h.rig.body.rightGrip = true; h.Run(0.4f); Assert.That(me.Item(1), Is.GreaterThanOrEqualTo(0), "taken back"); Assert.AreEqual(ItemKind.Flare, h.g.State.items[me.Item(1)].kind); Assert.AreEqual(0, s.belt.Count); h.hand[1] = was; h.Run(0.3f); h.rig.body.rightGrip = false; h.Run(0.4f); Assert.AreEqual(0, s.belt.Count, "away from the belt it falls");
    }

    /// <summary>Down, up again by one's own hands, down for good, and once more from where it was written down.</summary>
    [Test] public void Caught_And_Once_More()
    {
        using var h = new Headset(dir) { dt = 1 / 30f }; h.Run(0.3f); var wrong = new List<string>(); void Look(string page) { foreach (Panel p in h.g.screens.panels) if (p.shown) Layout.Check(p, page, wrong); } h.g.Go(1, Difficulty.Hard, false, true); Assert.IsTrue(h.Until(() => h.g.InMatch, 6)); h.Run(2); Ride(h, () => h.g.alone.going != null && h.g.Run.Time > 20, 300); Assert.IsNotNull(h.g.alone.going, "a place was written down"); int beat = h.g.alone.going.beat; Solo s = h.g.Run; int left = s.Recoveries; Assert.That(left, Is.GreaterThan(0));
        s.me.immune = 0; s.m.Hurt(s.me, null, 500, Vec3.Zero); h.Run(0.5f); Assert.AreEqual(Life.Downed, s.me.life); Look("down"); Assert.That(h.Reads("front"), Does.Contain("HOLD BOTH GRIPS")); h.rig.body.leftGrip = h.rig.body.rightGrip = true; Assert.IsTrue(h.Until(() => s.me.Up, 12), "one gets up by oneself"); h.rig.body.leftGrip = h.rig.body.rightGrip = false; Assert.AreEqual(left - 1, s.Recoveries); Assert.AreEqual(1, s.Caught); h.Run(4);
        for (int i = 0; i < 6 && s.Result == Outcome.None; i++) { s.me.immune = 0; s.m.Hurt(s.me, null, 500, Vec3.Zero); h.Run(1); if (s.Result == Outcome.None) { h.rig.body.leftGrip = h.rig.body.rightGrip = true; h.Until(() => s.me.Up || s.Result != Outcome.None, 30); h.rig.body.leftGrip = h.rig.body.rightGrip = false; h.Run(4); } } Assert.AreEqual(Outcome.Caught, s.Result); h.Run(1); Look("gone"); Assert.IsTrue(h.Until(() => h.g.State.phase == MatchPhase.Results, 12)); h.Run(1); Look("caught"); Assert.IsTrue(h.Has("front", "t2")); h.Press("front", "t1"); Assert.IsTrue(h.Until(() => h.g.Run != null && h.g.Run != s, 6)); h.Run(2); Assert.AreEqual(beat, ((Story)h.g.Run).At, "from the place that was written down"); Assert.IsTrue(h.g.Run.me.Up);
        h.g.Run.Leave(); Assert.IsTrue(h.Until(() => h.g.State.phase == MatchPhase.Results, 12)); h.Run(1); Look("left"); h.Press("front", "t3"); Assert.IsTrue(h.Until(() => !h.g.InMatch, 4)); h.Before(T); Assert.IsTrue(h.Has(T, "go")); Assert.IsNotNull(h.g.alone.going, "it is still there"); Assert.That(wrong, Is.Empty, string.Join("\n", wrong.Take(40)));
    }

    [Test] public void An_Expedition_Deeper_And_Up()
    {
        using var h = new Headset(dir) { dt = 1 / 30f }; h.Run(0.3f); var wrong = new List<string>(); void Look(string page) { foreach (Panel p in h.g.screens.panels) if (p.shown) Layout.Check(p, page, wrong); } h.Before(T); h.Press(T, "d1"); h.Press(T, "r0"); h.g.alone.difficulty = 0; h.Press(T, "dive"); Assert.IsTrue(h.Until(() => h.g.InMatch, 6)); Assert.AreEqual(GameMode.Expedition, h.g.State.mode); h.Run(4); Look("way"); Menu(h); Look("pause"); h.Press("front", "m0");
        for (int depth = 1; depth <= 2; depth++) { Ride(h, () => h.g.State.phase == MatchPhase.Results, 1500); var x = (Expedition)h.g.Run; Assert.AreEqual(Outcome.Won, x.Result, $"depth {depth}, {x.contract.Where.name}: {x.Order} {x.Reason}"); h.Run(1.5f); Look("camp " + depth); Assert.AreEqual(depth, h.g.alone.contract.finished); if (depth == 1) { h.Press("front", "deep"); Assert.IsTrue(h.Until(() => h.g.Run is Expedition y && y != x && y.contract.depth == 2, 6), "deeper"); h.Run(1); } }
        int xp = h.g.alone.xp, carried = h.g.alone.contract.xp; h.Press("front", "up"); Assert.AreEqual(xp + carried, h.g.alone.xp); Assert.IsNull(h.g.alone.contract); Assert.IsTrue(h.Until(() => !h.g.InMatch, 5), "and up"); Assert.That(wrong, Is.Empty, string.Join("\n", wrong.Take(40)));
    }

    [Test] public void Holding_Out_Until_It_Is_Over()
    {
        using var h = new Headset(dir) { dt = 1 / 30f }; h.Run(0.3f); var wrong = new List<string>(); void Look(string page) { foreach (Panel p in h.g.screens.panels) if (p.shown) Layout.Check(p, page, wrong); } h.Before(T); h.Press(T, "d2"); h.Press(T, "a0"); h.Press(T, "hold"); Assert.IsTrue(h.Until(() => h.g.InMatch, 6)); Assert.AreEqual(GameMode.LastStand, h.g.State.mode); Ride(h, () => h.g.Run is LastStand l && l.Held >= 2, 600, true, null); Look("held"); var s = (LastStand)h.g.Run; Assert.That(s.Held, Is.GreaterThanOrEqualTo(2), $"wave {s.Wave}"); for (int i = 0; i < 9 && s.Result == Outcome.None; i++) { s.me.immune = 0; s.m.Hurt(s.me, null, 500, Vec3.Zero); h.Run(26); } Assert.IsTrue(h.Until(() => h.g.State.phase == MatchPhase.Results, 12), s.Result + " " + s.Reason); h.Run(1); Look("stood"); Assert.That(h.Reads("front"), Does.Contain("WAVES").And.Contain("THE BEST ON THIS HEADSET")); Assert.AreEqual(1, h.g.alone.board.Count); h.Press("front", "t1"); Assert.IsTrue(h.Until(() => h.g.Run is LastStand n && n != s && n.Result == Outcome.None, 6), "once more"); h.g.Ascend(); Assert.IsTrue(h.Until(() => !h.g.InMatch, 5)); h.Before(T); Look("board"); Assert.That(wrong, Is.Empty, string.Join("\n", wrong.Take(40)));
    }

    /// <summary>Being hurt shows at the edge of the view, goes away again, and does not show at all for whoever has said so.</summary>
    [Test] public void Being_Hurt_Shows_Only_To_Those_Who_Want_It()
    {
        using var h = new Headset(dir) { dt = 1 / 30f }; h.Run(0.3f); h.Before(T); h.Press(T, "go"); Assert.IsTrue(h.Until(() => h.g.InMatch, 6)); h.Run(1); Solo r = h.g.Run; Assert.AreEqual(0, h.g.Pain, 0.01f); r.me.immune = 0; r.m.Hurt(r.me, null, 30, Vec3.Zero); h.Run(0.1f); Assert.That(h.g.Pain, Is.InRange(0.3f, 0.81f)); h.Run(2); Assert.AreEqual(0, h.g.Pain, 0.01f); h.g.settings.calm = true; r.me.immune = 0; r.m.Hurt(r.me, null, 30, Vec3.Zero); h.Run(0.1f); Assert.Less(r.me.health, 75); Assert.AreEqual(0, h.g.Pain);
    }

    /// <summary>No network at all: nothing about playing alone asks for one, waits for one or says a word about it.</summary>
    [Test] public void It_Needs_No_Network_And_Lets_Nobody_In()
    {
        using var h = new Headset(dir, null, new Broken()); h.Run(0.3f); h.Before(T); Assert.IsTrue(h.Has(T, "go")); h.Press(T, "go"); Assert.IsTrue(h.Until(() => h.g.InMatch, 6)); h.Run(2); Assert.IsNotNull(h.g.Run); int port = int.Parse(h.g.Address.Split(':')[1]);
        using var q = new Headset(""); q.g.openFinder = c => new Finder(c, "127.0.0.1:" + port); q.g.Join(h.g.Lobby.code); for (int i = 0; i < 400; i++) { h.Frame(); q.Frame(); System.Threading.Thread.Sleep(1); } Assert.AreEqual(1, h.g.Lobby.Count, "somebody who plays alone stays alone"); Assert.IsNotNull(h.g.Run); h.g.Ascend(); Assert.IsTrue(h.Until(() => !h.g.InMatch, 5));
    }
    /// <summary>A service that is never there.</summary>
    sealed class Broken : IOnline
    {
        public bool Ready => false; public string Status => "No network"; public string Account => ""; public string Tag => ""; public bool Keeps => false; public void Update(float dt) { } public IReadOnlyList<Friend> Friends { get; } = new List<Friend>(); public event Action<string, string> Invited { add { } remove { } } public void Host(bool p, GameMode m, string n, Action<OnlineRoom> done) => done(new OnlineRoom { error = "No network" }); public void Join(string c, Action<OnlineRoom> done) => done(new OnlineRoom { error = "No network" }); public void Quick(GameMode? m, Action<OnlineRoom> done) => done(null); public void Describe(int n, GameMode m, bool p, bool playing) { } public void Leave() { } public void AddFriend(string n, Action<string> d) => d("No network"); public void Accept(Friend f) { } public void Remove(Friend f) { } public void Invite(Friend f, string c) { }
        public void Report(string a, string n, string c, string x, Action<bool> done) => done(false); public void Save(string k, byte[] d) { } public void Load(string k, Action<byte[]> done) => done(null); public void Score(string b, int v) { } public void Board(string b, Action<List<(string, int)>> done) => done(null); public void Dispose() { }
    }
}
}
