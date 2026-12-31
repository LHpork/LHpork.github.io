using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
    public sealed class ProgressTests
    {
        static readonly DateTime Day = new DateTime(2026, 3, 4, 10, 0, 0, DateTimeKind.Utc);
        static (Match m, Tally t) Finished(Action<Actor> with)
        {
            var m = new Match(new MatchRules { events = false }, null, 3); for (int i = 0; i < 8; i++) m.Join(i, "P" + i, false); m.Begin(new[] { 7 }); Actor a = m.Actors[0]; with(a); var t = new Tally(); t.Passed(400, null); t.Event(new GameEvent { kind = EventKind.NoteFound, actor = 0, value = 4 }, 0); t.Event(new GameEvent { kind = EventKind.ItemUsed, actor = 0 }, 0); t.Event(new GameEvent { kind = EventKind.ItemUsed, actor = 3 }, 0); m.state.phase = MatchPhase.Results; t.Close(m.state, 0); return (m, t);
        }

        [Test] public void A_match_pays_and_levels_unlock_things()
        {
            var p = new Profile { token = 5 }; (Match m, Tally t) = Finished(a => { a.life = Life.Escaped; a.rescues = 2; a.tasks = 3; }); Profile.Gain g = p.Book(t, m.state, 0, Day); Assert.AreEqual(1, t[Stat.Gear], "Only one's own"); Assert.That(g.xp, Is.InRange(400, 1200)); Assert.AreEqual(g.xp, g.lines.Sum(l => l.xp)); Assert.Greater(g.levelAfter, 1); Assert.AreEqual(p.Level, g.levelAfter); Assert.AreEqual(1 << 3, p.notes); Assert.Greater(p.tokens, 0); Assert.IsNotEmpty(g.unlocked);
            int losing = 0; (m, t) = Finished(a => { a.life = Life.Out; }); foreach (Tally.Line l in t.Reward(m.state, 0)) losing += l.xp; Assert.That(losing, Is.InRange(80, 200), "Losing is not worth nothing");
        }

        [Test] public void Nothing_can_be_worn_that_was_not_earned()
        {
            var p = new Profile(); Cosmetic dear = Cosmetics.All.First(c => c.price > 0), feat = Cosmetics.All.First(c => c.feat != null), late = Cosmetics.All.First(c => c.level > 10); Assert.IsFalse(p.Wear(dear)); Assert.IsFalse(p.Buy(dear)); p.tokens = dear.price; Assert.IsTrue(p.Buy(dear)); Assert.AreEqual(0, p.tokens); Assert.IsFalse(p.Buy(dear), "Nobody pays twice"); Assert.IsTrue(p.Wear(dear)); Assert.AreEqual(dear.index, p.outfit[dear.slot]); Assert.IsFalse(p.Buy(feat)); Assert.IsFalse(p.Has(late)); p.feats.Add(feat.feat); Assert.IsTrue(p.Has(feat)); foreach (LookSlot s in Enum.GetValues(typeof(LookSlot))) { Assert.IsTrue(Cosmetics.Of(s)[0].Free); Assert.LessOrEqual(Cosmetics.Of(s).Count, 16); }
            Assert.AreEqual(Cosmetics.All.Count, Cosmetics.All.Select(c => c.id).Distinct().Count()); foreach (Cosmetic c in Cosmetics.All.Where(c => c.feat != null)) Assert.IsTrue(Feats.All.Any(f => f.name == c.feat) || Deeds.Line(c.feat) != null, c.name + " wants a feat that does not exist");
        }

        [Test] public void An_outfit_survives_the_wire_and_rubbish_becomes_something_harmless()
        {
            var o = new Cosmetics.Outfit { suit = 9, trim = 3, glow = 8, pattern = 7, eyes = 4, head = 6, back = 5, gloves = 2, number = 417 }; var q = Cosmetics.Outfit.From(o.Look, o.LookHead, o.LookBack); Assert.AreEqual(o, q); var r = new Rng(3); for (int i = 0; i < 500; i++) { var x = Cosmetics.Outfit.From(r.Next(), (ushort)r.Next(), (ushort)r.Next()); foreach (LookSlot s in Enum.GetValues(typeof(LookSlot))) Assert.Less(x[s], Cosmetics.Of(s).Count); Assert.Less(x.number, 1000); }
        }

        [Test] public void Missions_change_with_the_day_and_pay_once()
        {
            var a = Missions.Today(Day); Assert.AreEqual(5, a.Count); CollectionAssert.AreEqual(a.Select(m => m.id), Missions.Today(Day.AddHours(9)).Select(m => m.id)); CollectionAssert.AreNotEqual(a.Take(3).Select(m => m.text), Missions.Today(Day.AddDays(1)).Take(3).Select(m => m.text)); var p = new Profile(); int done = 0; for (int i = 0; i < 12; i++) { (Match m, Tally t) = Finished(x => { x.life = Life.Escaped; x.rescues = 3; x.tasks = 6; x.hits = 9; x.breaks = 5; x.infections = 3; }); done += p.Book(t, m.state, 0, Day).missionsDone.Count; } int can = a.Count(x => x.stat < Stat.Rounds); Assert.That(done, Is.InRange(Math.Max(1, can - 2), can)); p.Book(Finished(x => { }).t, Finished(x => { }).m.state, 0, Day.AddDays(20)); Assert.IsFalse(a.Any(m => p.missions.ContainsKey(m.id)), "Old ones are cleared away");
        }

        [Test] public void A_save_survives_damage_and_a_crash_in_the_middle()
        {
            string dir = Path.Combine(TestContext.CurrentContext.WorkDirectory, "save-" + Guid.NewGuid().ToString("N")), file = Path.Combine(dir, "profile.sav"); try
            {
                Profile Load() => SaveFile.Read(file, () => new Profile(), p => p.Io); Assert.AreEqual(0, Load().xp); var a = new Profile { name = "ANNA", xp = 900, token = 77, notes = 5, trained = true }; a.owned.Add(40); a.blocked["bad"] = "BEN"; a.missions[33] = 2; a.outfit.suit = 4; Assert.IsTrue(SaveFile.Write(file, a.Io)); Profile b = Load(); Assert.AreEqual(900, b.xp); Assert.AreEqual("BEN", b.blocked["bad"]); Assert.AreEqual(2, b.missions[33]); Assert.IsTrue(b.owned.Contains(40)); Assert.AreEqual(4, b.outfit.suit); CollectionAssert.AreEqual(SaveFile.Seal(a.Io), SaveFile.Seal(b.Io));
                a.xp = 1000; SaveFile.Write(file, a.Io); byte[] d = File.ReadAllBytes(file); d[30] ^= 4; File.WriteAllBytes(file, d); Assert.AreEqual(900, Load().xp, "Damaged: the one before it is taken"); File.Delete(file); File.WriteAllBytes(file + ".new", new byte[] { 1, 2, 3 }); Assert.AreEqual(900, Load().xp); a.xp = 1100; Assert.IsTrue(SaveFile.Write(file, a.Io)); Assert.AreEqual(1100, Load().xp); for (int n = 0; n < d.Length; n += 7) Assert.IsFalse(SaveFile.Open(d.Take(n).ToArray(), new Profile().Io));
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        [Test] public void Every_feat_that_clothes_ask_for_exists()
        {
            foreach (Cosmetic c in Cosmetics.All) if (c.feat != null) Assert.IsTrue(Deeds.Line(c.feat) != null || System.Array.Exists(Feats.All, f => f.name == c.feat), c.name + " asks for " + c.feat); foreach (var d in Deeds.All) { Assert.IsTrue(Cosmetics.All.Exists(c => c.feat == d.name), d.name); Assert.IsFalse(d.done(new SoloSave()), d.name); }
            int[] most = { 16, 16, 16, 16, 16, 32, 32, 32, 16, 8, 16, 32 }; for (int i = 0; i < Cosmetics.Slots; i++) Assert.LessOrEqual(Cosmetics.Of((LookSlot)i).Count, most[i], ((LookSlot)i).ToString());
        }
        /// <summary>A file from before there were these two settings: the version, then everything but the last five bytes.</summary>
        [Test] public void Settings_from_before_are_still_read()
        {
            var s = new Settings { snapAngle = 60, reach = 0.5f, gentle = true }; var w = Wire.Writer(); s.Io(w); byte[] now = w.ToArray(), old = new byte[now.Length - 5]; System.Array.Copy(now, old, old.Length); old[0] = 1;
            var t = new Settings(); var r = Wire.Reader(old); t.Io(r); Assert.IsFalse(r.Bad); Assert.AreEqual(60, t.snapAngle); Assert.AreEqual(0, t.reach); Assert.IsFalse(t.gentle);
            var u = new Settings(); Assert.IsTrue(SaveFile.Open(SaveFile.Seal(s.Io), u.Io)); Assert.AreEqual(0.5f, u.reach); Assert.IsTrue(u.gentle);
        }
        [Test] public void Settings_stay_within_what_is_comfortable() { var s = new Settings { snapAngle = 900, armScale = 9, rate = 13, master = -4, textSize = 1.2f, vision = VisionMode.BlueYellow }; var t = new Settings(); Assert.IsTrue(SaveFile.Open(SaveFile.Seal(s.Io), t.Io)); Assert.AreEqual(90, t.snapAngle); Assert.AreEqual(1.25f, t.armScale); Assert.AreEqual(72, t.rate); Assert.AreEqual(0, t.master); Assert.AreEqual(1.2f, t.textSize, 1e-4f); Assert.AreEqual(VisionMode.BlueYellow, t.vision); }

        [Test] public void The_orientation_leads_from_the_first_push_to_the_lift()
        {
            var m = new Match(MatchRules.For(GameMode.Training), null, 2); m.Join(0, "ANNA", false); m.Begin(new int[0]); Actor a = m.Actors[0]; void Run(float s) { for (float t = 0; t < s; t += 1 / 30f) { m.Step(1 / 30f); m.events.Clear(); } } void At(float x, float y, float z, Vec3? hand = null) { a.pose = Pose.At(new Vec3(x, y, z), 0); if (hand.HasValue) a.pose.left = a.pose.right = hand.Value; } void Ask(CommandKind k, int target = -1, float value = 0, Vec3 dir = default) => m.Apply(0, new Command { kind = k, target = target, value = value, hand = 1, direction = dir, time = (uint)(m.time * 1000) }); int Dev(string n) => m.level.Device(n).id; void Is(Lesson l) => Assert.AreEqual(l, m.Lesson);
            Run(0.5f); Is(Lesson.Push); Assert.AreEqual(Life.Downed, m.Actors[1].life); At(0, 0.86f, 16); Run(0.1f); Is(Lesson.Climb); At(0, 5.86f, 22); Run(0.1f); Is(Lesson.Leap); At(0, 5.86f, 32); Run(0.1f); Is(Lesson.Crawl); At(0, 5.5f, 45); Run(0.1f); Is(Lesson.Take); Item cell = m.state.items.First(i => i.kind == ItemKind.FuelCell); At(-5, 3.2f, 49, cell.position); Ask(CommandKind.Take, cell.index); Run(0.1f); Is(Lesson.Plug);
            Vec3 s = m.level.devices[Dev("gen_training_socket")].position; At(s.x, 2.9f, s.z - 0.5f, s); Ask(CommandKind.Plug, Dev("gen_training_socket")); Run(0.1f); Is(Lesson.Crank); s = m.level.devices[Dev("gen_training_crank")].position; At(s.x, 2.9f, s.z - 0.5f, s); for (int i = 0; i < 60; i++) { Ask(CommandKind.Turn, Dev("gen_training_crank"), 1); Run(0.2f); } Is(Lesson.Lure); Run(2); Assert.Greater(m.state.devices[Dev("t_power")].value, 0.9f);
            Item decoy = m.state.items.First(i => i.kind == ItemKind.Decoy); At(-4.9f, 2.95f, 57, decoy.position); Ask(CommandKind.Take, decoy.index); Assert.AreEqual(decoy.index, a.item1); Ask(CommandKind.Use); Ask(CommandKind.Throw, -1, 0, new Vec3(6, 2, 2)); Run(8); Is(Lesson.Rescue); At(0.6f, 2.9f, 73.3f, new Vec3(0.6f, 2.5f, 74)); for (int i = 0; i < 40; i++) { Ask(CommandKind.Rescue, 1, 2); Run(0.2f); }
            Is(Lesson.Turn); Assert.AreEqual(Life.Turning, a.life); Ask(CommandKind.Class, -1, (int)Creature.Stalker); Run(5.5f); Is(Lesson.Hunt); Assert.AreEqual(Creature.Stalker, a.creature); Vec3 p = m.Actors[1].pose.head; At(p.x, p.y, p.z - 0.6f, p + new Vec3(0, -0.3f, -0.1f)); for (int i = 0; i < 6; i++) { Ask(CommandKind.Strike, 1); Run(1.1f); } Is(Lesson.Lever); Assert.AreEqual(Team.Survivor, a.team); s = m.level.devices[Dev("t_call")].position; At(s.x, 2.9f, s.z - 0.5f, s); for (int i = 0; i < 10; i++) { Ask(CommandKind.Turn, Dev("t_call"), 1); Run(0.1f); } Is(Lesson.Lift); Run(12); At(0, 2.9f, 92.5f); Run(3.5f); Assert.IsTrue(m.Over); Assert.AreEqual(Life.Escaped, a.life);
        }
    }
}
