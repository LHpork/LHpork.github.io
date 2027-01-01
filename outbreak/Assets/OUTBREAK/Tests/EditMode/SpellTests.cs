using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{

/// <summary>Spells: what each of them does, what it takes, and what it can not do.</summary>
public class SpellTests
{
    static Match Two(Creature c, int more = 0)
    {
        var m = new Match(new MatchRules { events = false, tasks = 1 }, null, 11); for (int i = 0; i < 8; i++) if (i == 0 || i >= 7 - more) m.Join(i, "S" + i, false); m.Begin(Enumerable.Range(7 - more, more + 1).ToArray()); foreach (Actor a in m.Actors) if (a.used && a.Infected) { a.creature = c; a.health = 100; } Run(m, 0.1f); m.state.phase = MatchPhase.Hunt; m.state.phaseTime = 400; Put(m, 0, new Vec3(0, 0.95f, 14.5f), 0); for (int i = 7 - more; i < 8; i++) Put(m, i, new Vec3((i - 7) * 1.2f, 0.95f, 17.4f), Mathx.Pi); return m;
    }
    static void Run(Match m, float s) { for (float t = 0; t < s; t += 1 / 30f) m.Step(1 / 30f); }
    static void Put(Match m, int who, Vec3 head, float yaw) { Actor a = m.Actors[who]; a.pose = Pose.At(head, yaw); a.history.Clear(); }
    static Item Staff(Match m, Spell s, byte charge = 100) { Actor a = m.Actors[0]; Item it = m.Spawn(ItemKind.Staff, a.pose.Hand(1), 0, charge); m.Apply(0, new Command { kind = CommandKind.Take, target = it.index, hand = 1, time = (uint)(m.time * 1000) }); Assert.AreEqual(it.index, a.Item(1)); it.mode = (byte)s; m.events.Clear(); return it; }
    static void Cast(Match m, Vec3 at) { Actor a = m.Actors[0]; a.pose.right = a.pose.head + (at - a.pose.head).Normalized * 0.35f; m.Apply(0, new Command { kind = CommandKind.Fire, target = -1, hand = 1, position = a.pose.right, direction = at - a.pose.right, time = (uint)(m.time * 1000) }); }
    static float Lost(Match m, int i = 7) => 100 - m.Actors[i].health;
    static int Count(Match m, EventKind k) => m.events.Count(e => e.kind == k);

    [Test] public void Three_Bolts_Find_Their_Way_One_After_The_Other()
    {
        Match m = Two(Creature.Brute); Item it = Staff(m, Spell.Missiles); Cast(m, m.Actors[7].pose.Chest + new Vec3(0.25f, 0.1f, 0)); Assert.AreEqual(88, it.charge); Assert.AreEqual(0, Lost(m), "they have to fly first"); Run(m, 1); Assert.AreEqual(3, m.events.Count(e => e.kind == EventKind.SpellHit && e.target == 7)); Assert.Greater(Lost(m), 3);
        Cast(m, m.Actors[7].pose.Chest); Cast(m, m.Actors[7].pose.Chest); Assert.AreEqual(2, Count(m, EventKind.SpellCast), "the hand needs a moment");
    }
    [Test] public void No_Spell_Goes_Through_A_Wall([Values] Spell s)
    {
        Match m = Two(Creature.Stalker); Staff(m, s); Put(m, 0, new Vec3(4, 0.9f, 18.45f), Mathx.Pi); Put(m, 7, new Vec3(4, 0.9f, 17.5f), 0); Cast(m, m.Actors[7].pose.Chest); for (float t = 0; t < 3; t += 1 / 30f) { if (s != Spell.Barrier) Put(m, 7, new Vec3(4, 0.9f, 17.5f), 0); m.Step(1 / 30f); } if (s != Spell.Hands) Assert.AreEqual(0, Lost(m), 0.01f);
    }
    [Test] public void Fire_And_Ice_Pull_Hurt_And_Burst()
    {
        Match m = Two(Creature.Brute, 1); Staff(m, Spell.Vortex); Cast(m, m.Actors[7].pose.Chest); Assert.AreEqual(1, m.state.hazards.Count(h => h.kind == HazardKind.Vortex)); Run(m, 2); float early = Lost(m); Assert.Greater(early, 1); Assert.Greater(m.Actors[7].slow, 0); Run(m, 3.2f); Assert.AreEqual(1, Count(m, EventKind.SpellOver)); Assert.Greater(Lost(m), early); Assert.AreEqual(0, m.state.hazards.Count(h => h.kind >= HazardKind.Vortex));
    }
    [Test] public void Hands_Hold_Who_Stands_In_Them()
    {
        Match m = Two(Creature.Stalker); Staff(m, Spell.Hands); Cast(m, m.Actors[7].pose.head + Vec3.Down * 0.7f); Run(m, 0.6f); Assert.AreEqual(Act.Stunned, m.Actors[7].act); Assert.Greater(m.Actors[7].slow, 0); Run(m, 6); Assert.AreEqual(0, m.state.hazards.Count(h => h.kind == HazardKind.Grasp));
    }
    [Test] public void Lightning_Jumps_From_One_To_The_Next_And_Gets_Weaker()
    {
        Match m = Two(Creature.Brute, 3); Staff(m, Spell.Chains); Cast(m, m.Actors[7].pose.Chest); var hits = m.events.Where(e => e.kind == EventKind.SpellHit).ToList(); Assert.AreEqual(4, hits.Count); Assert.AreEqual(4, hits.Select(e => e.target).Distinct().Count()); Assert.AreEqual(-1, (int)Math.Round(hits[0].value)); Assert.AreEqual(hits[0].target, (int)Math.Round(hits[1].value)); Assert.Greater(Lost(m, hits[0].target), Lost(m, hits[3].target)); Assert.Greater(Lost(m, hits[3].target), 0);
    }
    [Test] public void Nothing_Strikes_Through_The_Barrier()
    {
        foreach (bool with in new[] { false, true })
        {
            Match m = Two(Creature.Stalker); if (with) { Staff(m, Spell.Barrier); Cast(m, m.Actors[0].pose.head + Vec3.Forward); } Put(m, 7, m.Actors[0].pose.head + new Vec3(0, 0, 1.6f), Mathx.Pi); m.Actors[7].pose.right = m.Actors[0].pose.Chest + new Vec3(0, 0, 0.2f); m.Actors[7].lastStrike = 9; m.Apply(7, new Command { kind = CommandKind.Strike, target = 0, hand = 1, time = (uint)(m.time * 1000) }); if (with) Assert.AreEqual(100, m.Actors[0].health); else Assert.Less(m.Actors[0].health, 100);
        }
    }
    [Test] public void An_Empty_Staff_Does_Nothing_And_Fills_By_Itself()
    {
        Match m = Two(Creature.Stalker); Item it = Staff(m, Spell.Barrier, 10); Cast(m, m.Actors[0].pose.head + Vec3.Forward); Assert.AreEqual(0, Count(m, EventKind.SpellCast)); Assert.AreEqual(1, Count(m, EventKind.Dry)); Run(m, 2); Assert.That(it.charge, Is.InRange(24, 28));
        for (int i = 0; i < SpellInfo.Count; i++) { Assert.AreEqual(((int)Spell.Barrier + i) % SpellInfo.Count, it.mode); m.Apply(0, new Command { kind = CommandKind.Breech, hand = 1, target = -1, value = 1 }); }
    }
    [Test] public void Which_Spell_And_How_Steep_Fits_Into_One_Number() { foreach (Spell s in Enum.GetValues(typeof(Spell))) foreach (float p in new[] { -1.57f, -0.4f, 0, 0.9f, 1.57f }) { Assert.AreEqual(s, SpellInfo.Unpack(SpellInfo.Pack(s, p), out float q)); Assert.AreEqual(p, q, 0.001f); } }
    [Test] public void A_Lobby_Can_Hand_Staffs_To_Everybody()
    {
        var r = new MatchRules { spells = true }.Copy(); Assert.IsTrue(r.spells); var m = new Match(r, null, 5); for (int i = 0; i < 8; i++) m.Join(i, "S" + i, true); m.Begin(new[] { 3 }); foreach (Actor a in m.Actors) if (a.used) Assert.AreEqual(a.Survivor ? ItemKind.Staff : ItemKind.None, a.hip[1].kind); int cast = 0; for (float t = 0; t < 240 && !m.Over; t += 1 / 30f) { m.Step(1 / 30f); cast += Count(m, EventKind.SpellCast); m.events.Clear(); } TestContext.WriteLine(cast + " spells"); Assert.Greater(cast, 0, "bots use them");
        var h = MatchRules.For(GameMode.HideSeek); h.spells = true; Assert.IsFalse(h.Copy().spells);
    }
    [Test] public void A_Staff_That_Is_Let_Go_Hangs_At_The_Belt_Again()
    {
        void Do(Match x, CommandKind k, int target = -1, Vec3 way = default) => x.Apply(0, new Command { kind = k, hand = 1, target = target, direction = way, time = (uint)(x.time * 1000) });
        foreach (CommandKind k in new[] { CommandKind.Drop, CommandKind.Throw })
        {
            Match m = Two(Creature.Stalker); Actor a = m.Actors[0]; a.hip[0] = a.hip[1] = (ItemKind.None, 0); Staff(m, Spell.Chains, 40); Do(m, k, -1, Vec3.Forward * 8); Assert.Less(a.Item(1), 0); Assert.AreEqual(ItemKind.Staff, a.hip[1].kind, "at the belt"); Assert.AreEqual(40, a.hip[1].charge); Assert.IsFalse(m.state.items.Any(i => i.kind == ItemKind.Staff && i.where != ItemWhere.Gone), "and not on the floor"); Assert.AreEqual(1, Count(m, EventKind.Stowed)); Run(m, 2); Assert.That(a.hip[1].charge, Is.InRange(54, 58), "it fills there too");
            Do(m, CommandKind.Draw, 1); Item it = m.state.items[a.Item(1)]; Assert.AreEqual(ItemKind.Staff, it.kind); Assert.AreEqual((byte)Spell.Chains, it.mode, "the same spell");
        }
        // somebody who falls does not lose it, and no second weapon takes its place
        Match n = Two(Creature.Brute); Actor b = n.Actors[0]; b.hip[0] = (ItemKind.Baton, 50); b.hip[1] = (ItemKind.None, 0); Staff(n, Spell.Missiles); Item axe = n.Spawn(ItemKind.Axe, b.pose.Hand(0), 0, 1); n.Apply(0, new Command { kind = CommandKind.Take, target = axe.index, hand = 0, time = (uint)(n.time * 1000) }); Assert.GreaterOrEqual(b.Item(0), 0); n.Apply(0, new Command { kind = CommandKind.Stow, hand = 0, target = -1 }); Assert.AreEqual(ItemKind.None, b.hip[1].kind); n.Hurt(b, n.Actors[7], 500, Vec3.Zero); Run(n, 0.2f); Assert.IsFalse(b.Up); Assert.AreEqual(ItemKind.Staff, b.hip[1].kind);
        // both hips are full: it falls, but it is not lost
        Match f = Two(Creature.Brute); Actor c = f.Actors[0]; c.hip[0] = (ItemKind.Baton, 50); c.hip[1] = (ItemKind.FlareGun, 1); Item s = Staff(f, Spell.Missiles); Do(f, CommandKind.Drop); Assert.AreEqual(ItemWhere.World, s.where);
    }
    [Test] public void At_A_Desk_X_Brings_Staff_And_Wand_Back_To_The_Belt()
    {
        using var d = new Sitting(); d.g.Go(5, Difficulty.Normal); Assert.IsTrue(d.Until(() => d.g.Run != null && d.g.InMatch && d.g.Me != null && !d.g.loading, 10)); d.Run(1.5f); InHand(d.g); d.each = () => d.g.magic.Build(d.g.State, d.g.body.pose, d.dt); d.Tap(v => d.k.drop = v); d.Run(0.3f); Actor a = d.g.Me; Assert.Less(a.item0, 0); Assert.Less(a.item1, 0); Assert.IsTrue(a.hip.Any(h => h.kind == ItemKind.Staff)); d.Run(1); d.k.slot = DeskPlayer.HipKey; d.Frame(); d.k.slot = 0; d.Run(0.3f); InHand(d.g); d.Tap(v => d.k.hurl = v); d.Run(0.3f); Assert.IsTrue(d.g.Me.hip.Any(h => h.kind == ItemKind.Staff));
        d.k.magic = 1 << (int)MagicKey.Wand; d.Frame(); d.k.magic = 0; d.Run(0.5f); Assert.IsTrue(d.g.mage.Out); d.Tap(v => d.k.drop = v); d.Run(0.4f); Assert.IsFalse(d.g.mage.Out, "the wand too");
    }
    static Item InHand(Game g) { Actor a = g.Me; int i = a.item1 >= 0 ? a.item1 : a.item0; Assert.GreaterOrEqual(i, 0); Item it = g.State.items[i]; Assert.AreEqual(ItemKind.Staff, it.kind); return it; }
    [Test] public void At_A_Desk_A_Click_Casts_And_R_Goes_On([Values] Spell s)
    {
        using var d = new Sitting(); d.g.Go(5, Difficulty.Normal); Assert.IsTrue(d.Until(() => d.g.Run != null && d.g.InMatch && d.g.Me != null && !d.g.loading, 10)); d.Run(1.5f); var said = new List<EventKind>(); InHand(d.g); for (int i = 0; i < (int)s; i++) { d.Tap(v => d.k.power = v); d.Run(0.2f); } Assert.AreEqual((byte)s, InHand(d.g).mode); byte before = InHand(d.g).charge;
        int most = 0, lamps = 0; d.each = () => { d.g.magic.Build(d.g.State, d.g.body.pose, d.dt); most = Math.Max(most, d.g.magic.count); lamps = Math.Max(lamps, d.g.magic.lamps.Count); for (int p = 0; p < d.g.magic.count * 4; p++) { UiPoint u = d.g.magic.points[p]; Assert.IsTrue(!float.IsNaN(u.x + u.y + u.z + u.u + u.v + u.sy) && !float.IsInfinity(u.sy)); } };
        d.Run(0.2f); int idle = most; d.Tap(v => d.k.fire = v); d.Run(0.3f); Assert.Less(InHand(d.g).charge, before - 5, "the click has cast it"); d.Run(6); TestContext.WriteLine($"{s}: {idle} faces at rest, {most} at most, {lamps} lamps"); Assert.Greater(most, idle + 10); Assert.Less(most, Magic.Most - 200);
    }
    [Test] public void With_A_Headset_The_Trigger_Casts_Where_The_Hand_Points()
    {
        using var h = new Headset(); h.g.Go(5, Difficulty.Normal); for (int i = 0; i < 600 && (h.g.Run == null || !h.g.InMatch || h.g.Me == null || h.g.loading); i++) h.Frame(); h.Run(1); Vec3 rest = h.hand[1]; h.hand[1] = new Vec3(0.24f, -0.47f, 0.01f); h.Run(0.3f); h.rig.body.rightGrip = true; h.Run(0.4f); h.hand[1] = rest; h.Run(0.4f); Item it = InHand(h.g); byte was = it.charge; h.rig.rightTrigger = true; h.Frame(); h.Frame(); h.rig.rightTrigger = false; h.Run(0.2f); Assert.Less(InHand(h.g).charge, was - 5); h.rig.rightHigh = true; h.Run(0.1f); h.rig.rightHigh = false; h.Run(0.2f); Assert.AreEqual(1, InHand(h.g).mode); Assert.GreaterOrEqual(h.g.Me.item1, 0, "it stays in the hand"); h.rig.body.rightGrip = false; h.Run(0.4f); Assert.Less(h.g.Me.item1, 0); Assert.IsTrue(h.g.Me.hip.Any(x => x.kind == ItemKind.Staff), "let go anywhere, it hangs at the belt");
    }
}
}
