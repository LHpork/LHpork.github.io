using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;
using static Outbreak.Tests.MindTests;

namespace Outbreak.Tests
{
/// <summary>Creatures that are met more than once: what stays on them, what they make of it, and what they do about one another.</summary>
public class BeastTests
{
    const ushort You = Chronicle.You; static Vec3 Street(Match m, float along) => m.solo.Mid("STREET", 0.3f) + new Vec3(0, 0, along);
    static void Afar(Match m) => Put(m, new Vec3(0, 1, 4));
    static bool Thought(HunterBrain h, string what) => h.Reasons.Any(r => r.text.Contains(what));

    [Test] public void What_It_Has_Lost_Stays_Lost()
    {
        var save = new SoloSave(); Match m = Kitchen(save); Afar(m); Actor a = m.solo.Release(Creature.Stalker, Street(m, 0)), other = m.solo.Release(Creature.Stalker, Street(m, 2)); ushort id = m.solo.SoulOf(a).id, second = m.solo.SoulOf(other).id; Assert.AreNotEqual(id, second, "two are two"); a.maim |= Maim.LostLeft | Maim.HurtLegs; a.health = 40; m.solo.Leave();
        save = ReadBack(Written(save)); Soul s = save.book.Find(id); Assert.IsTrue(((Maim)s.maim & Maim.LostLeft) != 0); Assert.That(s.whole, Is.InRange(40, 70), "rest helps a little"); Assert.AreEqual(0, save.book.Find(second).maim, "the other one was not hurt");
        Match n = Kitchen(save, 9); Afar(n); var bodies = new[] { n.solo.Release(Creature.Stalker, Street(n, 0)), n.solo.Release(Creature.Stalker, Street(n, 2)) }; Actor b = bodies.Single(x => n.solo.SoulOf(x).id == id), c = bodies.Single(x => x != b); Assert.IsTrue((b.maim & Maim.LostLeft) != 0, "it comes back without its arm"); Assert.AreEqual(Maim.LostLeft & 0, c.maim, "and the other one with both"); Assert.AreEqual(s.name, b.name); Assert.That(n.solo.Release(Creature.Howler, Street(n, 4)).maim, Is.EqualTo((Maim)0));
        save.book.Pass(3600, true); Assert.IsTrue(((Maim)s.maim & Maim.LostLeft) != 0, "that does not grow back"); Assert.That(s.whole, Is.GreaterThanOrEqualTo(65), "but wounds close");
    }
    [Test] public void Who_Is_Dead_Does_Not_Come_Back()
    {
        var save = new SoloSave(); Match m = Kitchen(save); Afar(m); Actor a = m.solo.Release(Creature.Stalker, Street(m, 0)); Soul s = m.solo.SoulOf(a); s.mind.Live(Deed.UsedDuct, 1, You, s.id, m.solo.Here, 60); m.Die(a, m.solo.me, Harm.Fire); Run(m, 1); Assert.AreEqual(Fate.Dead, s.fate); m.solo.Leave(); save = ReadBack(Written(save));
        Match n = Kitchen(save, 5); Afar(n); Soul t = n.solo.SoulOf(n.solo.Release(Creature.Stalker, Street(n, 0))); Assert.AreNotEqual(s.id, t.id); Assert.AreNotEqual(s.name, t.name); Assert.IsEmpty(t.mind.episodes, "somebody new knows nothing"); Assert.IsTrue(save.book.Site("quarters").marks.Any(x => x.what == Change.Remains), "what is left of the old one is written down");
    }
    /// <summary>Burnt, shot and stunned by the same person, it respects them: it does not walk into the weapon. The same kind without that past does.</summary>
    [Test] public void Pain_Makes_It_Careful()
    {
        (bool, Stance) Meet(bool past) { var save = new SoloSave(); Match m = Kitchen(save); Afar(m); Vec3 at = Street(m, -3); Actor a = m.solo.Release(Creature.Stalker, at + new Vec3(0, 0, 7), 3.14f); HunterBrain h = m.solo.Brain(a); h.soul.mind.temper = Temper.Make(40, 60, 30, 50, 30, 10, 30, 0, 50, 0, 60, 60); if (past) for (int i = 0; i < 5; i++) { h.Suffered(Harm.Fire, 60); h.Suffered(Harm.Bolt, 60); h.WasStunned(); save.book.clock += 90; } Put(m, at + Vec3.Up * 0.8f, 0); Actor me = m.solo.me; Item gun = m.Spawn(ItemKind.BoltGun, me.pose.right, 0, 2); gun.where = ItemWhere.Held; gun.holder = me.index; me.Hold(1, gun.index); h.Set(me); var seen = new List<Stance>(); bool flank = false; Run(m, 5, () => { me.immune = 1; seen.Add(h.Stance); flank |= Thought(h, "weapon it knows"); a.cool0 = 1; }); TestContext.WriteLine(Thoughts(h)); return (flank, seen.Contains(Stance.Cautious) ? Stance.Cautious : seen.Last()); }
        var (with, how) = Meet(true); var (without, plain) = Meet(false); Assert.IsTrue(with, "it goes round"); Assert.AreEqual(Stance.Cautious, how); Assert.IsFalse(without); Assert.AreNotEqual(Stance.Cautious, plain);
    }
    [Test] public void Losing_Somebody_Again_And_Again_Makes_It_Furious_And_Careless()
    {
        Match m = Kitchen(); Afar(m); Actor a = m.solo.Release(Creature.Stalker, Street(m, 0)); HunterBrain h = m.solo.Brain(a); bool frustrated = false; for (int i = 0; i < 4 && !frustrated; i++) { h.Set(m.solo.me); h.Heard(m.solo.me, a.pose.head + Vec3.Forward); Run(m, 45, () => frustrated |= h.Stance == Stance.Frustrated, () => frustrated || h.State == HunterState.Patrol); } Assert.IsTrue(frustrated, Thoughts(h)); Assert.IsTrue(h.soul.mind.Remembers(Deed.Slipped)); Assert.That(h.Frustration, Is.GreaterThan(0.6f));
        float calm = h.Frustration; Run(m, 60); Assert.That(h.Frustration, Is.LessThan(calm), "that passes");
    }
    [Test] public void A_Scream_Brings_The_Others_But_Not_Those_Who_Cannot_Hear_It()
    {
        Match m = Kitchen(); Afar(m); Actor howler = m.solo.Release(Creature.Howler, Street(m, 0)), near = m.solo.Release(Creature.Stalker, Street(m, 6)); HunterBrain h = m.solo.Brain(near); m.Say(EventKind.Scream, howler.index, -1, howler.pose.head); Run(m, 0.2f); Assert.IsTrue(Thought(h, "follows a scream"), Thoughts(h)); Assert.AreEqual(HunterState.Investigate, h.State); Assert.That(h.Awareness, Is.EqualTo(0), "it knows where the scream was, not where anybody is");
        Match n = Kitchen(); Afar(n); Actor q = n.solo.Release(Creature.Stalker, Street(n, 0)); n.Say(EventKind.Scream, 0, -1, q.pose.head + new Vec3(0, 0, 200)); HunterBrain k = n.solo.Brain(q); Run(n, 0.2f); Assert.IsFalse(Thought(k, "scream"));
    }
    [Test] public void It_Looks_At_Its_Dead()
    {
        Match m = Kitchen(); Afar(m); Actor dead = m.solo.Release(Creature.Howler, Street(m, 0)), a = m.solo.Release(Creature.Stalker, Street(m, 4), 3.14f); HunterBrain h = m.solo.Brain(a); m.Die(dead, m.solo.me, Harm.Bolt); bool found = false; float near = 99; Run(m, 20, () => { found |= Thought(h, "its own dead"); near = Math.Min(near, Vec3.Distance(dead.pose.head, a.pose.head)); }); Assert.IsTrue(found, Thoughts(h)); Assert.IsTrue(h.soul.mind.episodes.Exists(e => e.what == Deed.SawBody)); Assert.That(near, Is.LessThan(2.2f), "it goes there");
    }
    /// <summary>One has seen the player use the ducts. After it has met another one, that one has heard of it, and believes it less.</summary>
    [Test] public void They_Learn_From_Each_Other_When_They_Meet()
    {
        Match m = Kitchen(); Afar(m); Actor a = m.solo.Release(Creature.Stalker, Street(m, 0)), b = m.solo.Release(Creature.Stalker, Street(m, 2)), far = m.solo.Release(Creature.Howler, m.solo.Mid("KITCHEN", 0.3f)); HunterBrain x = m.solo.Brain(a), y = m.solo.Brain(b), z = m.solo.Brain(far); foreach (HunterBrain h in new[] { x, y, z }) h.soul.mind.temper = Temper.Make(50, 40, 50, 50, 20, 50, 30, 0, 50, 0, 50, 60); x.soul.mind.Live(Deed.UsedDuct, m.solo.book.Now, You, x.soul.id, m.solo.Here, 70); Run(m, 30, () => { if (Vec3.Distance(a.pose.head, b.pose.head) > 4) { m.Warp(b, a.pose.head + Vec3.Up * 0.2f, 0); } }, () => y.soul.mind.Remembers(Deed.UsedDuct)); Episode e = y.soul.mind.episodes.Find(q => q.what == Deed.UsedDuct); Assert.IsNotNull(e, Thoughts(y)); Assert.IsTrue(e.told); Assert.IsFalse(z.soul.mind.Remembers(Deed.UsedDuct) && !Thought(z, "learns"), "nobody has told that one");
    }
    [Test] public void An_Arena_Is_Not_Remembered()
    {
        var save = new SoloSave(); var plan = new SoloPlan { mode = GameMode.LastStand, arena = 0, seed = 4, save = save, level = Arena.All[0].level }; MatchRules rules = MatchRules.For(plan.mode); rules.level = plan.level; var m = new Match(rules, null, plan.seed); plan.Attach(m); Actor me = m.Join(0, "YOU", true); me.connected = true; m.Begin(Array.Empty<int>()); m.brains[0] = null; m.Step(1 / 30f); Actor a = m.solo.Release(Creature.Stalker, m.solo.me.pose.head + new Vec3(0, 0, 3)); Assert.That(m.solo.SoulOf(a).id, Is.GreaterThanOrEqualTo(60000)); m.solo.Leave(); Assert.IsFalse(save.book.souls.Any(s => s.Beast));
    }
}
}
