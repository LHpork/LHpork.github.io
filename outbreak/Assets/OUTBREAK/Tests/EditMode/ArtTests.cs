using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{

/// <summary>The magic of the wand: every spell does what it says, the host lets nobody do what they can not, and what was learned stays.</summary>
public class ArtTests
{
    static Match Ring(int level, Creature c = Creature.Brute, int foes = 2, bool mate = false)
    {
        var m = new Match(new MatchRules { events = false, tasks = 1 }, null, 11); m.Join(0, "MAGE", false); if (mate) m.Join(1, "MATE", false); for (int i = 0; i < foes; i++) m.Join(7 - i, "S" + i, false); m.Begin(Enumerable.Range(8 - foes, foes).ToArray());
        foreach (Actor a in m.Actors) if (a.used && a.Infected) { a.creature = c; a.health = 100; } m.Teach(m.Actors[0], ArtInfo.Total(level), null, 255); Run(m, 0.1f); m.state.phase = MatchPhase.Hunt; m.state.phaseTime = 400; Stand(m); m.events.Clear(); return m;
    }
    static void Stand(Match m) { Put(m, 0, new Vec3(0, 0.95f, 14.5f), 0); if (m.Actors[1].used && m.Actors[1].Survivor) Put(m, 1, new Vec3(1.2f, 0.95f, 14.2f), 0); for (int i = 2; i < 8; i++) if (m.Actors[i].used && m.Actors[i].Up) Put(m, i, new Vec3((i - 7) * 1.2f, 0.95f, 17.4f), Mathx.Pi); }
    static void Put(Match m, int who, Vec3 head, float yaw) { Actor a = m.Actors[who]; a.pose = Pose.At(head, yaw); a.history.Clear(); }
    static void Run(Match m, float s, bool stand = false) { for (float t = 0; t < s; t += 1 / 30f) { if (stand) Stand(m); m.Step(1 / 30f); } }
    static void Cast(Match m, Art art, Vec3 at, int who = 0) { Actor a = m.Actors[who]; a.pose.right = a.pose.head + (at - a.pose.head).Normalized * 0.35f; Vec3 from = a.pose.Hand(1); m.Apply(who, new Command { kind = CommandKind.Art, hand = 1, target = (int)art, position = from, direction = (at - from).Normalized, time = (uint)(m.time * 1000) }); }
    static void Hit(Match m, Actor a, float d) => m.Hurt(a, m.Actors[7], d, Vec3.Zero);
    static Vec3 Foe(Match m) => m.Actors[7].pose.Chest; static int Count(Match m, EventKind k) => m.events.Count(e => e.kind == k);
    static int Denied(Match m) => m.events.Where(e => e.kind == EventKind.ArtDenied).Select(e => (int)e.extra).LastOrDefault();

    [Test] public void Every_Spell_Can_Be_Cast_And_Does_What_It_Says([Values] Art art)
    {
        ArtInfo k = ArtInfo.Of(art); Match m = Ring(250); Actor a = m.Actors[0]; a.health = 50; float mana = a.mana; Cast(m, art, Foe(m)); Assert.AreEqual(1, a.wand == 2 ? 1 : 0, "the wand comes by itself"); Assert.AreEqual(mana - k.mana, a.mana, 0.1f); Run(m, k.wind + 0.05f, true);
        Assert.AreEqual(1, Count(m, EventKind.ArtCast), "it leaves the wand"); Assert.Greater(a.rests[(int)art], k.cool * 0.3f); Guise on = a.guise; Run(m, k.lasts * 1.6f + 2.2f, true); bool hurt = m.Actors[7].health < 100 || !m.Actors[7].Up || m.events.Any(e => e.kind == EventKind.Died);
        if (!k.Kind) Assert.IsTrue(hurt, "it hurts"); else Assert.IsFalse(hurt, "it hurts nobody"); Assert.IsTrue(m.events.Any(e => e.kind == EventKind.ArtHit) || on != 0, "something is to be seen of it");
        if (art == Art.MinorHeal) Assert.Greater(a.health, 70); if (art == Art.Blink) Assert.AreEqual(1, a.warp > 0 ? 1 : 0); if (art == Art.Resurrection) Assert.IsTrue((a.guise & Guise.Phoenix) != 0); if (art == Art.TimeStop || art == Art.IcePrison) Assert.IsTrue(m.events.Any(e => e.kind == EventKind.ArtHit && e.target == 7));
        foreach (Weave w in m.state.weaves) Assert.IsFalse(w.On && w.Art == art, "it ends by itself"); foreach (Actor o in m.Actors) Assert.IsTrue(o.pose.IsFinite && !float.IsNaN(o.health));
    }
    [Test] public void Whoever_Can_Draw_It_Can_Cast_It([Values] Art art)
    {
        ArtInfo k = ArtInfo.Of(art); Match m = Ring(1); Assert.GreaterOrEqual(ArtInfo.Mana(1), k.mana, "a beginner can pay for it"); Cast(m, art, Foe(m)); Run(m, k.wind + 0.2f, true); Assert.AreEqual(1, Count(m, EventKind.ArtCast)); Actor a = m.Actors[0]; Assert.AreEqual(k.power, k.Power(1, 0), 0.01f, "as strong as it is written"); Assert.Less(k.Power(1, 0) + k.Worth(1, 0), k.Power(250, ArtInfo.Skill(5, 5)) + k.Worth(250, ArtInfo.Skill(5, 5)), "a master makes more of it");
        if (k.mana > 260 && art != Art.GodForm) { Array.Clear(a.rests, 0, a.rests.Length); a.weaving = 0; Cast(m, art, Foe(m)); Assert.AreEqual(3, Denied(m), "but not twice"); }
    }
    [Test] public void It_Takes_Mana_And_Time()
    {
        Match m = Ring(60); Actor a = m.Actors[0]; Cast(m, Art.MeteorStrike, Foe(m)); Cast(m, Art.ArcaneBolt, Foe(m)); Run(m, 1, true); Assert.AreEqual(1, Count(m, EventKind.ArtCast), "one after the other"); Cast(m, Art.MeteorStrike, Foe(m)); Assert.AreEqual(2, Denied(m)); a.mana = 5; Cast(m, Art.Fireball, Foe(m)); Assert.AreEqual(3, Denied(m)); Run(m, 3, true); Assert.Greater(a.mana, 20, "it comes back"); a.mana = 300; for (int i = 0; i < 60; i++) { Cast(m, Art.ArcaneBolt, Foe(m)); Run(m, 1 / 30f, true); } Assert.LessOrEqual(Count(m, EventKind.ArtCast), 7);
    }
    [Test] public void A_Wand_Needs_A_Hand_And_A_Body_That_Is_There()
    {
        Match m = Ring(20); Actor a = m.Actors[0]; Cast(m, Art.ArcaneBolt, Foe(m)); Run(m, 0.3f, true); m.events.Clear(); m.Apply(0, new Command { kind = CommandKind.Art, hand = 1, target = 0, position = new Vec3(40, 1, 40), direction = Vec3.Forward }); Assert.Less(Vec3.Distance(a.artFrom, a.pose.head), 2, "from where the body is"); m.Apply(0, new Command { kind = CommandKind.Art, hand = 1, target = 200, position = a.pose.head, direction = Vec3.Forward }); m.Apply(0, new Command { kind = CommandKind.Art, hand = 1, target = 0, position = a.pose.head, direction = new Vec3(float.NaN, 0, 0) }); Run(m, 0.5f, true); Assert.IsTrue(a.artDir.SqrLength > 0.9f);
        foreach (int h in new[] { 0, 1 }) { Item it = m.Spawn(ItemKind.FuelCell, a.pose.Hand(h), 0, 0); m.Apply(0, new Command { kind = CommandKind.Take, target = it.index, hand = h, time = (uint)(m.time * 1000) }); } Run(m, 0.1f, true); Assert.AreEqual(0, a.wand, "back to the belt"); m.events.Clear(); Run(m, 0.6f, true); Cast(m, Art.ArcaneBolt, Foe(m)); Assert.AreEqual(4, Denied(m));
    }
    [Test] public void Nothing_Is_Learned_From_Casting_At_Nothing()
    {
        Match m = Ring(250); Actor a = m.Actors[0]; for (int i = 2; i < 8; i++) if (m.Actors[i].used) { m.Actors[i].life = Life.Out; } foreach (ArtInfo k in ArtInfo.All) { a.mana = 600; Array.Clear(a.rests, 0, a.rests.Length); a.health = 100; Cast(m, k.art, a.pose.head + Vec3.Forward * 5); Run(m, k.wind + k.lasts + 0.5f); Put(m, 0, new Vec3(0, 0.95f, 14.5f), 0); } Assert.AreEqual(0, a.lore);
    }
    [Test] public void Hurting_And_Felling_Teaches_But_Not_Forever()
    {
        Match m = Ring(1, Creature.Stalker, 1); Actor a = m.Actors[0], v = m.Actors[7]; for (int i = 0; i < 60 && v.Up; i++) { a.mana = 100; Cast(m, Art.ArcaneBolt, Foe(m)); Run(m, 0.5f, true); } Assert.IsFalse(v.Up); int first = a.lore; Assert.Greater(first, 50); Assert.Less(first, 200); Assert.Greater(a.mage, 1); Assert.Greater(Count(m, EventKind.ArtLevel), 0);
        // one who is healed again and again gives no more than one body holds
        Match n = Ring(1, Creature.Brute, 1); Actor b = n.Actors[0]; for (int i = 0; i < 120; i++) { b.mana = 100; n.Actors[7].health = 100; Cast(n, Art.ArcaneBolt, Foe(n)); Run(n, 0.5f, true); } Assert.Less(b.lore, n.balance.Of(Creature.Brute).tough * 0.5f);
    }
    [Test] public void From_The_First_Spark_To_A_God()
    {
        Match m = Ring(1, Creature.Stalker, 1); Actor a = m.Actors[0]; int ups = 0, ranks = 0; while (a.mage < ArtInfo.Top) { m.Lore(a, 900); ups++; Assert.Less(ups, 400); } foreach (GameEvent e in m.events) if (e.kind == EventKind.ArtLevel && (e.target & 1) != 0) ranks++; Assert.AreEqual(7, ranks); Assert.AreEqual(MageRank.God, ArtInfo.RankOf(a.mage)); a.mana = 600; Cast(m, Art.GodForm, a.pose.head + Vec3.Forward); Run(m, 1.4f, true); Assert.IsTrue((a.guise & Guise.God) != 0); Run(m, 40, true); Assert.IsFalse((a.guise & Guise.God) != 0, "it ends");
        for (int l = 1; l < 250; l++) Assert.AreEqual(l, ArtInfo.LevelOf(ArtInfo.Total(l)).level); foreach (ArtInfo k in ArtInfo.All) { Assert.Greater(k.Power(250, ArtInfo.Skill(5, 5)) + k.Worth(250, ArtInfo.Skill(5, 5)), k.Power(k.level, 0) + k.Worth(k.level, 0) - 0.001f); }
    }
    [Test] public void Elements_Answer_Each_Other()
    {
        Reaction After(Art one, Art two) { Match m = Ring(250, Creature.Brute, 1); m.Actors[0].mana = 600; Cast(m, one, Foe(m)); Run(m, ArtInfo.Of(one).wind + 1, true); m.Actors[7].health = 100; Cast(m, two, Foe(m)); Run(m, ArtInfo.Of(two).wind + 1, true); return m.events.Where(e => e.kind == EventKind.ArtReaction).Select(e => (Reaction)e.extra).FirstOrDefault(); }
        Assert.AreEqual(Reaction.Shatter, After(Art.IcePrison, Art.Push)); Assert.AreEqual(Reaction.Steam, After(Art.FrostSpike, Art.Ember)); Assert.AreEqual(Reaction.Overload, After(Art.Ember, Art.LightningStrike)); Assert.AreEqual(Reaction.Conduct, After(Art.FrostSpike, Art.LightningStrike)); Assert.AreEqual(Reaction.Firestorm, After(Art.ArcaneTornado, Art.Ember));
    }
    [Test] public void Shields_And_Gods_Hold()
    {
        Match m = Ring(140); Actor a = m.Actors[0]; Cast(m, Art.MagicShield, Foe(m)); Run(m, 0.5f, true); Hit(m, a, 20); Assert.AreEqual(100, a.health); Assert.Less(a.shield, 70); Run(m, 1, true); Hit(m, a, 200); Assert.Less(a.health, 100, "it does not hold everything");
        Match n = Ring(140, Creature.Brute, 1, true); Cast(n, Art.DivineProtection, Foe(n)); Run(n, 0.6f, true); Hit(n, n.Actors[1], 500); Assert.IsTrue(n.Actors[1].Up, "friends too"); Run(n, 12, true); Assert.AreEqual((Guise)0, n.Actors[1].guise & Guise.Divine);
    }
    [Test] public void The_Fallen_Rise()
    {
        Match m = Ring(100, Creature.Brute, 1, true); Hit(m, m.Actors[1], 500); Assert.AreEqual(Life.Downed, m.Actors[1].life); Cast(m, Art.Resurrection, Foe(m)); Run(m, 1.4f, true); Assert.AreEqual(Life.Active, m.Actors[1].life); Assert.AreEqual(Team.Survivor, m.Actors[1].team); Assert.Greater(m.Actors[0].lore, 50);
        Match n = Ring(100); Cast(n, Art.Resurrection, Foe(n)); Run(n, 1.4f, true); n.Actors[0].immune = 0; Hit(n, n.Actors[0], 500); Assert.IsTrue(n.Actors[0].Up, "once"); Run(n, 3, true); Hit(n, n.Actors[0], 500); Assert.IsFalse(n.Actors[0].Up, "and not twice");
    }
    [Test] public void Great_Ones_Are_Held_For_A_Moment_Only()
    {
        Match m = Ring(250, Creature.Warden, 1); m.Actors[0].mana = 600; Cast(m, Art.TimeStop, Foe(m)); Run(m, 0.8f, true); Assert.AreEqual(Bound.Time, m.Actors[7].bound); Run(m, 1.6f, true); Assert.AreEqual(Bound.None, m.Actors[7].bound); Match n = Ring(250, Creature.Brute, 1); n.Actors[0].mana = 600; Cast(n, Art.TimeStop, Foe(n)); Run(n, 2.4f, true); Assert.AreEqual(Bound.Time, n.Actors[7].bound);
    }
    [Test] public void In_Hide_And_Seek_And_Where_It_Is_Forbidden_The_Wands_Sleep()
    {
        var m = new Match(new MatchRules { magic = false }, null, 3); m.Join(0, "A", false); m.Join(7, "B", true); m.Begin(new[] { 7 }); m.Teach(m.Actors[0], 90000, null, 255); Cast(m, Art.ArcaneBolt, Vec3.Zero); Run(m, 1); Assert.AreEqual(0, m.Actors[0].wand); Assert.IsFalse(new Match(MatchRules.For(SeekKind.Classic), null, 3).Magic);
    }
    [Test] public void Everybody_Is_Sent_The_Same()
    {
        Match m = Ring(250); m.Actors[0].mana = 600; Cast(m, Art.BlackHole, Foe(m)); Run(m, 1.5f, true); var w = Wire.Writer(16384); for (int i = 0; i < m.state.RecordCount; i++) m.state.Record(i, w); var s = new MatchState { level = m.state.level }; s.Fit(m.state.devices.Length); Wire r = Wire.Reader(w.ToArray()); for (int i = 0; i < s.RecordCount; i++) s.Record(i, r); Assert.IsFalse(r.Bad); Actor a = m.Actors[0], b = s.actors[0];
        Assert.AreEqual(250, b.mage); Assert.AreEqual(a.artBase, b.artBase); Assert.AreEqual(a.lore, b.lore); Assert.AreEqual(a.wand, b.wand); Assert.AreEqual(a.mana, b.mana, 3); Assert.AreEqual(Art.BlackHole, s.weaves.First(x => x.On).Art); for (int v = 0; v < 33; v++) foreach (float p in new[] { -1.5f, 0, 1.2f }) { Assert.AreEqual((Art)v, ArtInfo.Unpack((short)ArtInfo.Pack((Art)v, p), out float q)); Assert.AreEqual(p, q, 0.01f); }
    }
    [Test] public void Points_Are_Counted_By_The_Host() { var k = new byte[ArtInfo.Count]; for (int i = 0; i < k.Length; i++) k[i] = ArtInfo.Skill(5, 5); ArtInfo.Clean(20, k); Assert.AreEqual(0, k.Sum(b => ArtInfo.Up(b))); k[0] = ArtInfo.Skill(3, 2); ArtInfo.Clean(20, k); Assert.AreEqual(3, ArtInfo.Up(k[0])); }

    // ---- what stays

    static string Folder() { string d = Path.Combine(Path.GetTempPath(), "art" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d); return Path.Combine(d, "grimoire.sav"); }
    static void Pass(GrimoireShelf s, float t) { for (float x = 0; x < t; x += 0.5f) s.Update(0.5f); }
    [Test] public void A_Grimoire_Comes_Back_As_It_Was()
    {
        string p = Folder(); var s = new GrimoireShelf(p); Assert.AreEqual(GrimoireShelf.State.Whole, s.state); Grimoire b = s.book; b.Book(5, 0, ArtInfo.Total(60)); Assert.AreEqual(60, b.Level); Assert.IsTrue(Enumerable.Range(0, ArtInfo.Count).All(i => new Grimoire().Has(i)), "all spells stand in every grimoire"); Assert.IsTrue(b.bar.All(x => x > 0), "some lie ready"); Assert.IsTrue(b.Better(4)); Assert.IsTrue(b.Better(4)); b.practice[4] = 130; b.Lay(7, 12); b.slot = 7; b.wand = 2; s.dirty = true; Assert.IsTrue(s.Save());
        Grimoire c = new GrimoireShelf(p).book; Assert.AreEqual(b.xp, c.xp); Assert.AreEqual(2, c.up[4]); Assert.AreEqual(3, c.Known(4)); Assert.AreEqual(12, c.Ready); Assert.AreEqual(2, c.Look); Assert.AreEqual(56, c.Points); CollectionAssert.AreEqual(b.bar, c.bar); Assert.AreEqual(0, c.Book(5, 0, ArtInfo.Total(60)), "coming back into the same match counts nothing twice"); Assert.AreEqual(100, c.Book(5, 0, ArtInfo.Total(60) + 100)); Assert.AreEqual(40, c.Book(6, 0, 40));
    }
    [Test] public void A_Damaged_Grimoire_Is_Never_Written_Over()
    {
        string p = Folder(); var s = new GrimoireShelf(p); s.book.xp = 5000; s.dirty = true; s.Save(); s.book.xp = 5100; s.dirty = true; s.Save(); byte[] good = File.ReadAllBytes(p); byte[] bad = (byte[])good.Clone(); bad[20] ^= 0x55; File.WriteAllBytes(p, bad); Assert.AreEqual(5000, new GrimoireShelf(p).book.xp, "the one before it");
        File.WriteAllBytes(p + ".old", bad); var t = new GrimoireShelf(p); Assert.AreEqual(GrimoireShelf.State.Trying, t.state); t.book.Book(9, 0, 70); t.dirty = true; Assert.IsFalse(t.Save()); CollectionAssert.AreEqual(bad, File.ReadAllBytes(p)); Pass(t, 2); File.WriteAllBytes(p, good); Pass(t, 6); Assert.AreEqual(GrimoireShelf.State.Whole, t.state); Assert.AreEqual(5170, t.book.xp, "and what was learned meanwhile"); Assert.IsTrue(t.Save());
        File.WriteAllBytes(p, bad); File.WriteAllBytes(p + ".old", bad); var u = new GrimoireShelf(p); string told = ""; u.tell = (x, b) => told = x; Pass(u, 60); Assert.AreEqual(GrimoireShelf.State.SetAside, u.state); CollectionAssert.AreEqual(bad, File.ReadAllBytes(p + ".bad")); StringAssert.Contains("set aside", told); u.Offer(good); Assert.AreEqual(5100, new GrimoireShelf(p) is var z ? u.book.xp : 0);
    }
    [Test] public void Nonsense_Is_Put_Right() { var b = new Grimoire { xp = ArtInfo.Total(10) }; b.up[0] = 9; b.up[30] = 5; b.bar[1] = 200; b.bar[2] = 33; b.bar[3] = 1; b.slot = 40; b.wand = 7; b.Clean(); Assert.AreEqual(0, b.Spent); Assert.AreEqual(1, b.bar[0]); Assert.AreEqual(0, b.bar[1] + b.bar[3]); Assert.AreEqual(33, b.bar[2]); Assert.AreEqual(0, b.slot); Assert.AreEqual(0, b.Look); }
    [Test] public void Keys_Change_Places() { byte[] k = MagicKeys.Standard(); MagicKeys.Give(k, MagicKey.Wand, k[(int)MagicKey.Book]); Assert.AreEqual(1, k[(int)MagicKey.Book]); var t = (byte[])k.Clone(); MagicKeys.Clean(k); CollectionAssert.AreEqual(t, k); k[1] = k[0]; MagicKeys.Clean(k); CollectionAssert.AreEqual(MagicKeys.Standard(), k); }
}
}
