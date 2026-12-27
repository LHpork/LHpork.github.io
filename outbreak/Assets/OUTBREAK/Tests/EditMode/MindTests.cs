using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
/// <summary>What is remembered, what is forgotten, who can know what, and that it is all still there the next day.</summary>
public class MindTests
{
    const ushort You = Chronicle.You, Mara = Chronicle.Mara, Ines = Chronicle.Ines; static ushort At(int room = 3) => Places.Of("quarters", room);

    [Test] public void Unimportant_Things_Fade_And_Important_Ones_Do_Not()
    {
        var m = new Mind(); m.Live(Deed.Talked, 100, You, Mara, At(), 12); m.Live(Deed.Freed, 100, You, Mara, At(), 95, 80); m.Live(Deed.HurtBy, 100, You, Mara, At(), 50, -40); m.Settle(400); Assert.AreEqual(3, m.episodes.Count, "a few minutes later all of it is there"); m.Settle(100 + 3600); Assert.IsFalse(m.Remembers(Deed.Talked), "an hour later the small talk is gone"); Assert.IsTrue(m.Remembers(Deed.HurtBy)); m.Settle(100 + 3600 * 30); Assert.IsFalse(m.Remembers(Deed.HurtBy)); Assert.IsTrue(m.Remembers(Deed.Freed), "that one stays"); Assert.IsTrue(m.Knows(Known.FightsBack), "what remains of the scene is a fact");
    }
    [Test] public void The_Same_Thing_Again_Is_One_Memory_And_Then_A_Habit()
    {
        var m = new Mind(); for (int i = 0; i < 5; i++) m.Live(Deed.Hid, (uint)(100 + i * 60), You, 1000, At(3 + i % 2), 60); Assert.AreEqual(1, m.episodes.Count(e => e.place == At(3)) + 0, "not five scenes"); Assert.That(m.episodes.Sum(e => e.times), Is.EqualTo(5)); Assert.IsFalse(m.Knows(Known.HidesInLockers)); m.Settle(600); Assert.IsTrue(m.Knows(Known.HidesInLockers));
    }
    [Test] public void A_Head_Is_Not_Endless()
    {
        var m = new Mind(); m.Live(Deed.Rescued, 1, You, Mara, At(), 95); for (int i = 0; i < 400; i++) { m.Live((Deed)(1 + i % 30), (uint)(10 + i * 7), (ushort)(i % 9), (ushort)(i % 7), At(i % 20), 20 + i % 40); m.Believe((Known)(1 + i % 20), (ushort)(i % 9), (ushort)(i % 5), 0.5f, (uint)i); m.With((ushort)(i % 40)); m.Say("line" + i, (uint)i); m.now.Hold((Deed)(1 + i % 30), 0, Vec3.Zero, i, 9); } Assert.That(m.episodes.Count, Is.LessThanOrEqualTo(28)); Assert.That(m.facts.Count, Is.LessThanOrEqualTo(Mind.MostFacts)); Assert.That(m.bonds.Count, Is.LessThanOrEqualTo(Mind.MostBonds)); Assert.That(m.now.All.Count, Is.LessThanOrEqualTo(WorkingMemory.Size)); Assert.IsTrue(m.Remembers(Deed.Rescued)); Wire w = Wire.Writer(64); m.Io(w); Assert.That(w.pos, Is.LessThan(2000), "and it is small");
    }
    [Test] public void Hearsay_Is_Less_Than_Having_Been_There()
    {
        var a = new Mind(); var b = new Mind(); Episode e = a.Live(Deed.SawBeast, 100, 1000, Nobody, At(), 60); b.With(Mara).Set(Tie.Trust, 0.9f); Episode t = b.Told(e, Mara, 160); Assert.IsTrue(t.told); Assert.AreEqual(Mara, t.teller); Assert.That(t.Strength(160), Is.LessThan(e.Strength(160))); var c = new Mind(); c.With(Mara).Set(Tie.Trust, 0); Assert.That(c.Told(e, Mara, 160).weight, Is.LessThan(t.weight), "less from somebody one does not trust"); Assert.IsNull(b.Told(t, Mara, 170), "nobody is told what they have told"); var own = new Mind(); own.Live(Deed.SawBeast, 110, 1000, Nobody, At(), 30); Assert.IsNull(own.Told(e, Mara, 200), "who was there needs no telling");
    }
    const ushort Nobody = Chronicle.Nobody;
    [Test] public void Nobody_Is_Dead_And_Alive()
    {
        var m = new Mind(); m.Believe(Known.IsDead, Ines, 0, 0.6f, 10, true); Assert.IsTrue(m.Knows(Known.IsDead, Ines)); m.Believe(Known.IsAlive, Ines, 0, 1, 20); Assert.IsFalse(m.Knows(Known.IsDead, Ines)); Assert.IsTrue(m.Knows(Known.IsAlive, Ines)); m.Believe(Known.IsAt, Ines, At(1), 1, 30); m.Believe(Known.IsAt, Ines, At(2), 1, 40); Assert.AreEqual(1, m.facts.Count(f => f.what == Known.IsAt)); Assert.AreEqual(At(2), m.Of(Known.IsAt, Ines).where);
    }
    [Test] public void Sides_Of_A_Relationship_Move_On_Their_Own()
    {
        var kind = new Mind { temper = Temper.Make(50, 20, 80, 50, 20, 80, 50, 50, 50, 80, 50, 50) }; var hard = new Mind { temper = Temper.Make(50, 80, 10, 50, 80, 20, 50, 50, 50, 20, 50, 50) }; foreach (Mind m in new[] { kind, hard }) { m.Feel(You, Tie.Fear, 0.3f); m.Feel(You, Tie.Loyalty, 0.3f); m.Feel(You, Tie.Trust, 0.2f); } Assert.That(hard.With(You)[Tie.Fear], Is.GreaterThan(kind.With(You)[Tie.Fear])); Assert.That(kind.With(You)[Tie.Loyalty], Is.GreaterThan(hard.With(You)[Tie.Loyalty])); Assert.That(kind.With(You)[Tie.Loyalty], Is.GreaterThan(0), "afraid and loyal at once"); Assert.That(kind.With(You)[Tie.Fear], Is.GreaterThan(0)); float t = kind.With(You)[Tie.Trust]; kind.Feel(You, Tie.Trust, -0.3f); Assert.That(kind.With(You)[Tie.Trust], Is.LessThan(t));
    }

    internal static byte[] Written(SoloSave a) { Wire w = Wire.Writer(64); a.Io(w); return w.ToArray(); }
    internal static SoloSave ReadBack(byte[] d) { var b = new SoloSave(); Wire r = Wire.Reader(d); b.Io(r); Assert.IsFalse(r.Bad); return b; }
    static SoloSave Lived()
    {
        var a = new SoloSave { xp = 777 }; Soul s = a.book.Person(Mara); s.fate = Fate.Refuge; s.mind.Live(Deed.Freed, 50, You, Mara, At(), 95, 70, 3); s.mind.Feel(You, Tie.Gratitude, 0.6f); s.mind.Say("m_x", 60); s.mind.Believe(Known.IsAlive, Ines, At(4), 0.8f, 61); Soul b = a.book.Beast(Creature.Stalker, Variant.None, "site09"); b.maim = (byte)Maim.LostLeft; b.whole = 40; b.met = 3; b.mind.Live(Deed.Hid, 70, You, b.id, At(), 60); a.book.Site("site09").Set(Change.Broken, 7, new Vec3(1, 2, 3), 80); a.book.clock = 90; return a;
    }
    [Test] public void It_Is_All_There_The_Next_Day()
    {
        SoloSave a = Lived(), b = ReadBack(Written(a)); Assert.AreEqual(777, b.xp); Assert.IsFalse(b.bookLost); Soul s = b.book.Find(Mara); Assert.AreEqual(Fate.Refuge, s.fate); Episode e = s.mind.episodes.Single(); Assert.AreEqual(Deed.Freed, e.what); Assert.AreEqual(70, e.feeling); Assert.AreEqual(3, e.detail); Assert.AreEqual(a.book.Find(Mara).mind.With(You)[Tie.Gratitude], s.mind.With(You)[Tie.Gratitude]); Assert.AreEqual(1, s.mind.Said("m_x")); Assert.AreEqual(At(4), s.mind.Of(Known.IsAlive, Ines).where); Assert.AreEqual(s.mind.temper[Trait.Loyalty], a.book.Find(Mara).mind.temper[Trait.Loyalty]);
        Soul k = b.book.souls.Single(x => x.Beast); Assert.AreEqual((byte)Maim.LostLeft, k.maim); Assert.AreEqual(40, k.whole); Assert.AreSame(k, b.book.Beast(Creature.Stalker, Variant.None, "site09"), "the same one comes back"); Assert.AreNotSame(k, b.book.Beast(Creature.Brute, Variant.None, "site09")); Assert.IsTrue(b.book.Site("site09").Has(Change.Broken, 7)); CollectionAssert.AreEqual(Written(a), Written(ReadBack(Written(a))), "the same again, byte for byte");
    }
    /// <summary>If the part with the memories is damaged, the career is not.</summary>
    [Test] public void A_Damaged_Memory_Does_Not_Cost_The_Career()
    {
        SoloSave a = Lived(); a.missions[7].done = 2; a.Decide(Decision.SavedOfficer); byte[] d = Written(a); d[d.Length - 30] ^= 0x55; SoloSave b = ReadBack(d); Assert.IsTrue(b.bookLost); Assert.AreEqual(777, b.xp); Assert.AreEqual(Fate.Refuge, b.book.Find(Mara).fate, "what was decided is known from elsewhere");
    }
    [Test] public void A_Career_From_Before_Has_A_Past()
    {
        var a = new SoloSave(); for (int i = 0; i < 8; i++) a.missions[i].done = 2; a.Decide(Decision.SavedOfficer); a.xp = 5; byte[] d = Written(a); Wire l = Wire.Writer(64); byte[] seal = a.book.Seal(); l.Blob(ref seal, 1 << 20); d = d.Take(d.Length - l.pos).ToArray(); d[0] = 2; SoloSave b = ReadBack(d); Assert.AreEqual(5, b.xp); Assert.IsTrue(b.book.Find(Mara).mind.Remembers(Deed.Freed)); Assert.AreEqual(Fate.Lost, b.book.Find(Ines).fate, "nobody went to get them"); Assert.AreEqual(Fate.Refuge, b.book.Find(Chronicle.Tomas).fate);
    }
    [Test] public void What_Is_Broken_Off_Did_Not_Happen_To_People_But_Creatures_Remember()
    {
        SoloSave a = Lived(); a.book.Keep(); Soul b = a.book.souls.Single(x => x.Beast); a.book.Find(Mara).fate = Fate.Dead; b.mind.Live(Deed.UsedDuct, 99, You, b.id, At(), 60); a.book.Back(); Assert.AreEqual(Fate.Refuge, a.book.Find(Mara).fate); Assert.IsTrue(a.book.souls.Single(x => x.Beast).mind.Remembers(Deed.UsedDuct));
    }

    // ---- one creature, one player, one kitchen

    internal static Match Kitchen(SoloSave save = null, uint seed = 0, Difficulty d = Difficulty.Normal)
    {
        var c = new Contract { route = Route.Containment, depth = 1, seed = 1 }; while (c.Where.level != "quarters") c.seed++; c.seed += 0; var plan = new SoloPlan { mode = GameMode.Expedition, contract = c, seed = c.seed + seed, difficulty = d, level = "quarters", save = save ?? new SoloSave() }; MatchRules rules = MatchRules.For(plan.mode); rules.level = plan.level; rules.botSkill = 1; var m = new Match(rules, null, plan.seed); plan.Attach(m); Actor a = m.Join(0, "YOU", true); a.connected = true; m.Begin(Array.Empty<int>()); m.brains[0] = null; m.Step(1 / 30f); m.solo.director.cast.Clear(); m.solo.director.pressure = 0; m.solo.director.relentless = true; m.solo.director.ambient = false; return m;
    }
    internal static void Put(Match m, Vec3 head, float yaw = 0) { Actor a = m.solo.me; a.pose = Pose.At(head, yaw); a.history.Clear(); }
    internal static void Run(Match m, float seconds, Action each = null, Func<bool> until = null) { for (float t = 0; t < seconds && (until == null || !until()); t += 1 / 30f) { m.solo.me.health = 100; m.solo.me.infection = 0; m.solo.me.immune = 1; m.Step(1 / 30f); each?.Invoke(); m.solo.speeches.Clear(); m.solo.cues.Clear(); m.solo.news.Clear(); m.events.Clear(); } }
    static int Dev(Match m, string n) => m.level.Device(n).id;
    internal static string Thoughts(HunterBrain h) => string.Join(" | ", h.Reasons.Select(r => $"{r.at:0.0} {r.text}")) + " // " + string.Join(", ", h.soul.mind.episodes) + " // " + string.Join(", ", h.soul.mind.facts);

    /// <summary>It sees somebody get into a locker, looks there, and they are gone through the duct. What it finds out, it finds out by looking; and the next time it knows what to look for.</summary>
    [Test] public void It_Remembers_The_Locker_And_The_Duct()
    {
        var save = new SoloSave(); Match m = Kitchen(save); DeviceDef locker = m.level.Device("q_hide3"), vent = m.level.Device("q_vent"); Vec3 inside = m.level.spots.Find(s => s.tag == "q_hide3").position; inside.y = locker.position.y + 0.1f; Vec3 front = locker.position + locker.Facing * 1.3f;
        Put(m, front); m.state.devices[locker.id].value = 1; Actor a = m.solo.Release(Creature.Stalker, front + locker.Facing * 3.5f, 0); HunterBrain h = m.solo.Brain(a); h.Set(m.solo.me); a.cool0 = 99; Run(m, 0.5f, () => { a.cool0 = 99; }); Put(m, inside); m.state.devices[locker.id].value = 0; Run(m, 0.6f, () => a.cool0 = 99); Assert.IsTrue(h.soul.mind.Remembers(Deed.Hid), "it saw that: " + Thoughts(h));
        // away, while it comes for the locker: the cover of the duct is open now, and nobody has seen who did that; somebody in there makes a noise
        m.state.devices[vent.id].value = 1; m.Say(EventKind.DeviceUsed, 0, vent.id, vent.position); Put(m, new Vec3(0, 1, 4)); float t0 = 0; bool rattled = false; Assert.IsFalse(h.soul.mind.Remembers(Deed.UsedDuct), "nothing it could know yet"); bool opened = false; Run(m, 60, () => { opened |= m.state.devices[locker.id].Has(DeviceFlags.Broken) || m.state.devices[locker.id].value > 0.5f; if (opened && !rattled && (t0 += 1 / 30f) > 1) { rattled = true; m.MakeNoise(vent.position - vent.Facing * 0.5f, 34, 0); } }, () => h.soul.mind.Remembers(Deed.UsedDuct)); Assert.IsTrue(opened, "it looks into the locker first: " + Thoughts(h)); Assert.IsTrue(h.soul.mind.Remembers(Deed.UsedDuct), "then it finds the duct: " + Thoughts(h)); Assert.IsFalse(h.soul.mind.Remembers(Deed.FoundHidden)); Assert.That(h.SeenAgo, Is.GreaterThan(3), "it has not seen them");
        m.solo.Leave(); ushort id = h.soul.id; save = ReadBack(Written(save)); Soul s = save.book.Find(id); Assert.IsTrue(s.mind.Remembers(Deed.Hid) && s.mind.Knows(Known.UsesDucts) | s.mind.Remembers(Deed.UsedDuct));
        // another day, the same creature, the same kitchen: nobody is seen getting in anywhere, and nothing has been moved
        Match n = Kitchen(save, 9); Actor b = n.solo.Release(Creature.Stalker, front + locker.Facing * 2.5f, 0); HunterBrain k = n.solo.Brain(b); Assert.AreEqual(id, k.soul.id, "the same one"); Assert.That(k.soul.mind.Sure(Known.UsesDucts, You), Is.GreaterThan(0.3f)); Put(n, new Vec3(0, 1, 4)); Assert.That(k.Awareness, Is.EqualTo(0), "it does not know where anybody is"); k.Heard(n.solo.me, vent.position + vent.Facing); bool sniffs = false; Run(n, 45, () => sniffs |= k.Reasons.Any(r => r.text.Contains("duct")), () => sniffs); Assert.IsTrue(sniffs, "this time it thinks of the duct: " + Thoughts(k)); Assert.That(k.SeenAgo, Is.GreaterThan(5));
    }
    /// <summary>A creature that has seen and heard nothing knows nothing, wherever the player hides.</summary>
    [Test] public void It_Knows_Nothing_That_It_Could_Not_Know()
    {
        Match m = Kitchen(); DeviceDef locker = m.level.Device("q_hide3"); Vec3 inside = m.level.spots.Find(s => s.tag == "q_hide3").position; inside.y = locker.position.y + 0.1f; Put(m, inside); m.state.devices[locker.id].value = 0; Actor a = m.solo.Release(Creature.Stalker, m.solo.Mid("STREET", 0.2f), 0); HunterBrain h = m.solo.Brain(a); Run(m, 20); Assert.IsEmpty(h.soul.mind.episodes, Thoughts(h)); Assert.IsEmpty(h.soul.mind.facts); Assert.That(h.SeenAgo, Is.GreaterThan(15));
    }
}
}
