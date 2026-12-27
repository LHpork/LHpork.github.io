using System;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
/// <summary>Weapons as they are really held: only the hands of a headset, or only the keys of a desk, are moved.</summary>
public class HandTests
{
    static readonly Vec3 Floor = new Vec3(4, 0.9f, 20);
    static Person Facing(Creature c, float apart, out Actor it)
    {
        var m = new Match(new MatchRules { events = false }, null, 5); for (int i = 0; i < 8; i++) m.Join(i, "P" + i, i > 0); m.Begin(new[] { 7 }); foreach (Actor a in m.state.actors) if (a.index > 0) { m.brains[a.index] = null; if (a.used) m.Warp(a, new Vec3(0, 80, a.index * 3), 0); } m.state.phase = MatchPhase.Hunt; m.state.clock = 500; foreach (Hazard h in m.state.hazards) h.kind = HazardKind.None;
        it = m.state.actors[7]; it.creature = c; Match.Mend(it); var q = new Person(m, 0); q.rig.body.leftRot = RigInput.Around(Quat.Identity, 0); q.rig.body.rightRot = RigInput.Around(Quat.Identity, 1); Vec3 at = Floor; for (int i = 0; i < 400; i++) { at = Floor + new Vec3((i % 20) * 0.5f - 5, 0, (i / 20) * 0.5f - 5); if (m.place.world.Free(at, 0.5f) && !m.place.world.SphereCast(at, at + new Vec3(0, 0, 9.5f), 0.45f, out _)) break; } q.Stand(at, at + Vec3.Forward); Vec3 e = q.p.arms.head; m.Warp(it, e + new Vec3(0, 0, apart), Mathx.Pi); q.Wait(0.1f); return q;
    }
    static Item Hold(Person q, ItemKind k, int h = 1, byte? charge = null)
    {
        Item it = q.m.Spawn(k, q.p.pose.Hand(h), 0, charge ?? Match.Charges(k)); q.Frame(); q.Grip(h, true); q.Wait(0.4f); Assert.AreEqual(it.index, q.A.Item(h), k + " is not taken"); return it;
    }
    /// <summary>The hand goes from above the shoulder forward and down.</summary>
    static void Turn(Person q, float down) => q.rig.body.rightRot = RigInput.Around(Quat.AxisAngle(Vec3.Right, down), 1);
    static void Strike(Person q, float seconds) { Turn(q, -0.9f); Vec3 a = new Vec3(0.3f, 0.12f, 0.02f), b = new Vec3(0.02f, -0.12f, 0.6f); q.hand[1] = a; q.Wait(0.5f); int n = Math.Max(2, (int)(seconds / q.dt)); for (int i = 1; i <= n; i++) { q.hand[1] = Vec3.Lerp(a, b, i / (float)n); Turn(q, -0.9f + 1.8f * i / n); q.Frame(); } q.Wait(0.2f); }

    [Test] public void A_Swing_Has_To_Be_A_Swing()
    {
        Person q = Facing(Creature.Stalker, 0.95f, out Actor v); Hold(q, ItemKind.Axe); Strike(q, 2.2f); Assert.AreEqual(100, v.health, 0.01f, "leaning it against somebody does nothing"); Strike(q, 0.13f); Assert.Less(v.health, 92, $"a real blow is felt, sent {string.Join(",", q.sent.Skip(q.sent.Count - 5).Select(c => c.kind))}"); Assert.IsTrue(q.seen.Any(e => e.kind == EventKind.Wounded)); Assert.Greater(q.buzzes, 1);
    }

    [Test] public void Nothing_Is_Hit_Through_A_Wall()
    {
        Person q = Facing(Creature.Stalker, 0.95f, out Actor v); Hold(q, ItemKind.Axe); q.m.place.world.Add(new Solid { center = q.p.arms.head + new Vec3(0, 0, 0.55f), half = new Vec3(1.5f, 1.5f, 0.03f), surface = SurfaceType.Metal, role = "wall" }); for (int i = 0; i < 4; i++) Strike(q, 0.13f); Assert.AreEqual(100, v.health, 0.01f);
    }

    [Test] public void One_Shot_For_One_Pull_And_Then_By_Hand()
    {
        Person q = Facing(Creature.Stalker, 3, out Actor v); Item g = Hold(q, ItemKind.BoltGun, 1, 1); q.hand[1] = new Vec3(0.02f, -0.12f, 0.35f); q.Wait(0.4f); q.Trigger(1, true); q.Wait(1.5f); q.Trigger(1, false); Assert.AreEqual(0, g.charge, "one bolt, however long it is pulled"); Assert.AreEqual(1, q.seen.Count(e => e.kind == EventKind.Shot)); Assert.Less(v.health, 100); q.Trigger(1, true); q.Trigger(1, false); q.Wait(0.2f); Assert.IsTrue(q.seen.Any(e => e.kind == EventKind.Dry), "a click, and nothing more");
        q.m.Warp(v, new Vec3(0, 80, 21), 0); q.A.ammo[(int)Ammo.Bolt] = 1; q.hand[1] = new Vec3(0.2f, -0.2f, 0.4f); q.hand[0] = new Vec3(0, -0.36f, 0.04f); q.Wait(0.4f); q.Grip(0, true); q.Wait(0.4f); Assert.GreaterOrEqual(q.A.item0, 0, "a bolt from the pouch at the waist"); q.hand[0] = new Vec3(0.16f, -0.2f, 0.45f); q.Wait(0.6f); Assert.AreEqual(1, Weapon.Left(g.kind, g.charge), "pushed in"); Assert.AreEqual(-1, q.A.item0); Assert.AreEqual(0, q.A.ammo[(int)Ammo.Bolt]);
    }

    [Test] public void It_Hangs_At_The_Hip_And_Changes_Hands()
    {
        Person q = Facing(Creature.Stalker, 9, out _); Item g = Hold(q, ItemKind.FlareGun, 1, 1); q.hand[1] = new Vec3(0.24f, -0.47f, 0.01f); q.Wait(0.5f); q.Grip(1, false); q.Wait(0.3f); Assert.AreEqual(ItemKind.FlareGun, q.A.hip[1].kind); Assert.AreEqual(-1, q.A.item1); q.Rest(); q.Wait(0.3f); q.hand[1] = new Vec3(0.24f, -0.47f, 0.01f); q.Wait(0.4f); q.Grip(1, true); q.Wait(0.4f); Assert.GreaterOrEqual(q.A.item1, 0); Assert.AreEqual(ItemKind.None, q.A.hip[1].kind); int had = q.A.item1; Assert.AreEqual(1, Weapon.Left(ItemKind.FlareGun, q.S.items[had].charge), "as it was put there");
        q.hand[1] = new Vec3(0, -0.15f, 0.4f); q.hand[0] = new Vec3(-0.02f, -0.15f, 0.4f); q.Wait(0.4f); q.Grip(0, true); q.Wait(0.2f); q.Grip(1, false); q.Wait(0.3f); Assert.AreEqual(had, q.A.item0, "from one hand into the other");
    }

    [Test] public void At_A_Desk_It_Is_Drawn_Fired_And_Loaded_With_Keys()
    {
        using var s = new Sitting(); s.Go(1); Match m = s.g.Run.m; Actor a() => s.g.Me; Vec3 f = Vec3.FromYaw(s.g.body.pose.headRot.Yaw); Item put = m.Spawn(ItemKind.BoltGun, s.Eye + f * 0.7f + Vec3.Down * 0.3f, 0, 1); s.Run(0.8f); s.LookAt(s.g.State.items[put.index].position); s.Tap(v => s.k.use = v); s.Run(0.6f); int Held() => a().Item(s.d.active); Assert.GreaterOrEqual(Held(), 0); Assert.AreEqual(ItemKind.BoltGun, s.g.State.items[Held()].kind); s.g.Run.me.ammo[(int)Ammo.Bolt] = 2;
        s.LookAt(s.Eye + f * 3); s.Tap(v => s.k.fire = v); s.Run(0.3f); Assert.AreEqual(0, Weapon.Left(ItemKind.BoltGun, s.g.State.items[Held()].charge)); s.Tap(v => s.k.power = v); s.Run(4); Item g = s.g.State.items[Held()]; Assert.AreEqual(Math.Min(2, Weapon.Of(ItemKind.BoltGun).holds), Weapon.Left(g.kind, g.charge), "R loads it"); Assert.AreEqual(0, g.mode & Match.ModeOpen, "and shuts it");
        s.k.slot = DeskPlayer.HipKey; s.Frame(); s.Frame(); s.k.slot = 0; s.Run(0.5f); Assert.IsTrue(a().hip.Any(p => p.kind == ItemKind.BoltGun)); Assert.AreEqual(-1, Held()); s.k.slot = DeskPlayer.HipKey; s.Frame(); s.Frame(); s.k.slot = 0; s.Run(0.5f); Assert.GreaterOrEqual(Held(), 0); Assert.AreEqual(ItemKind.BoltGun, s.g.State.items[Held()].kind);
    }

    [Test] public void What_A_Weapon_Is_For_Is_Said_Once()
    {
        foreach (ItemKind k in Enum.GetValues(typeof(ItemKind))) if (Weapon.Is(k)) foreach (bool keys in new[] { false, true }) Assert.That(Game.WeaponLesson(k, keys).Length, Is.InRange(20, 80), k.ToString());
        using var s = new Sitting(); s.Go(1); Vec3 f = Vec3.FromYaw(s.g.body.pose.headRot.Yaw); Item put = s.g.Run.m.Spawn(ItemKind.Baton, s.Eye + f * 0.7f + Vec3.Down * 0.3f, 0, 100); s.Run(0.8f); s.LookAt(s.g.State.items[put.index].position); s.Tap(v => s.k.use = v); s.Run(1.2f); StringAssert.Contains("Shock baton", s.Reads2("words")); s.Run(8); s.g.Run.m.state.items[put.index].charge = 12; s.Run(1); StringAssert.Contains("nearly empty", s.Reads2("words"));
    }
}
}
