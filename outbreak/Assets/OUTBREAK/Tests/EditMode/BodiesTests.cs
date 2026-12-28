using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
/// <summary>What has weight: things that fall and lie, trolleys and crates, doors that go on by themselves, bodies that fall, and eyes that wander.</summary>
public sealed class BodiesTests
{
    static readonly Vec3 Floor = new Vec3(4, 0.9f, 20);
    static Match Two(Creature c = Creature.Stalker)
    {
        var m = new Match(new MatchRules { events = false }, new Balance(), 5); for (int i = 0; i < 8; i++) m.Join(i, "P" + i, false); m.Begin(new[] { 7 }); for (int i = 0; i < 8; i++) { m.brains[i] = null; m.Actors[i].connected = false; } Run(m, m.balance.headStart + 0.1f);
        m.Actors[7].creature = c; Match.Mend(m.Actors[7]); for (int i = 1; i < 8; i++) Put(m, i, new Vec3(-60 - i, -40, 0), 0); Put(m, 0, Floor, 0); foreach (Hazard h in m.state.hazards) h.kind = HazardKind.None; return m;
    }
    static List<GameEvent> Run(Match m, float seconds, Action<float> each = null) { var all = new List<GameEvent>(); for (float t = 0; t < seconds; t += 1 / 60f) { each?.Invoke(t); m.Step(1 / 60f); all.AddRange(m.events); m.events.Clear(); } return all; }
    static void Put(Match m, int who, Vec3 head, float yaw) { Actor a = m.Actors[who]; a.pose = Pose.At(head, yaw); a.history.Clear(); }
    /// <summary>A level piece of floor with room all round.</summary>
    static Vec3 Open(Match m, float room = 2.2f)
    {
        foreach (NavNode n in m.place.nav.nodes) { Vec3 p = n.position + Vec3.Up * 0.32f; bool ok = n.headroom > 1.6f; for (int k = 0; k < 12 && ok; k++) { Vec3 w = Vec3.FromYaw(k * Mathx.Tau / 12); ok = !m.place.world.SphereCast(p, p + w * room, 0.29f, out _) && m.place.world.Raycast(p + w * room, p + w * room + Vec3.Down * 0.5f, out Hit h) && Math.Abs(h.position.y - n.position.y) < 0.02f; } if (ok) { foreach (Item it in m.state.items) if (it.where == ItemWhere.World && Vec3.Distance(it.position, p) < room + 1) { it.where = ItemWhere.Gone; it.kind = ItemKind.None; } return p; } } Assert.Fail("no open floor"); return default;
    }
    static void Ask(Match m, CommandKind k, int target, int hand = 1, Vec3 dir = default, float value = 0) => m.Apply(0, new Command { kind = k, target = target, hand = hand, direction = dir, value = value, position = m.Actors[0].pose.Hand(hand), time = (uint)(m.time * 1000) });

    [Test] public void Every_Level_Has_Things_To_Push_And_They_Stand_Free()
    {
        foreach (string l in new[] { "ward", "site09", "under", "quarters" }) { Match New() { var x = new Match(new MatchRules { events = false, level = l }, new Balance(), 5); for (int i = 0; i < 8; i++) x.Join(i, "P" + i, false); x.Begin(new[] { 7 }); return x; } Match m = New(), n = New(); var carts = m.state.items.Where(i => Heft.Rolls(i.kind) && i.where == ItemWhere.World).ToList(); Assert.Greater(carts.Count, 1, l); foreach (Item it in carts) { Assert.IsFalse(m.place.world.SphereCast(it.position, it.position + Vec3.Up * 0.01f, 0.24f, out _, ColliderFlags.Minor), l + " stands in something"); Assert.Less(Vec3.Distance(it.position, n.state.items[it.index].position), 0.01f, "the same place every time"); } }
    }
    [Test] public void A_Trolley_Follows_The_Hand_And_Rolls_On_When_Let_Go()
    {
        Match m = Two(); Vec3 p = Open(m); Item it = m.Spawn(ItemKind.Trolley, p, 0); Actor a = m.Actors[0]; Put(m, 0, p + new Vec3(0, 0.55f, -0.8f), 0); a.pose.right = p + new Vec3(0, 0.3f, -0.3f); Ask(m, CommandKind.Take, it.index); Assert.AreEqual(it.index, a.Item(1)); Assert.AreEqual(ItemWhere.World, it.where, "it is never lifted");
        Vec3 from = a.pose.right; Run(m, 1, t => { a.pose.right = from + new Vec3(0, 0, -1.2f * t); a.pose.head = a.pose.right + new Vec3(0, 0.25f, -0.5f); a.pose.velocity = new Vec3(0, 0, -1.2f); }); Assert.Less(it.position.z, p.z - 0.7f, "it comes along"); Assert.AreEqual(p.y, it.position.y, 0.04f, "on its wheels"); Assert.AreEqual(it.index, a.Item(1), "still in the hand");
        Put(m, 0, new Vec3(-50, -40, 0), 0); Vec3 let = it.position; a.pose.right = it.position; Ask(m, CommandKind.Drop, -1); Assert.Less(a.Item(1), 0); Run(m, 4); Assert.Less(it.position.z, let.z - 0.15f, "it rolls on"); Assert.IsTrue(it.asleep, "and comes to rest"); Vec3 rest = it.position; Run(m, 1); Assert.AreEqual(0, Vec3.Distance(rest, it.position), 1e-4f, "without trembling");
    }
    [Test] public void A_Crate_Is_Slower_Than_A_Trolley_And_Two_Hands_Help()
    {
        float Drag(ItemKind k, bool both) { Match m = Two(); Vec3 p = Open(m); Item it = m.Spawn(k, p, 0); Actor a = m.Actors[0]; Put(m, 0, p + new Vec3(0, 0.55f, -0.8f), 0); a.pose.right = p + new Vec3(0, 0.3f, -0.3f); Ask(m, CommandKind.Take, it.index); Run(m, 0.8f, t => { a.pose.right = it.position + new Vec3(0, 0.3f, -0.75f); a.pose.head = a.pose.right + new Vec3(0, 0.3f, -0.4f); a.pose.left = both ? it.position + new Vec3(-0.2f, 0.3f, -0.3f) : a.pose.head - Vec3.Right; }); return p.z - it.position.z; }
        float cart = Drag(ItemKind.Trolley, false), one = Drag(ItemKind.Crate, false), two = Drag(ItemKind.Crate, true); Assert.Greater(cart, one * 1.3f); Assert.Greater(two, one * 1.1f); Assert.Greater(one, 0.15f);
    }
    [Test] public void Bodies_Push_Trolleys_And_A_Wall_Stops_Them()
    {
        Match m = Two(Creature.Brute); Vec3 p = Open(m); Item it = m.Spawn(ItemKind.Trolley, p, 0); Actor b = m.Actors[7]; Put(m, 7, p + new Vec3(0, 0.9f, -1.6f), 0); Vec3 from = b.pose.head; var all = Run(m, 0.8f, t => { b.pose.head = from + new Vec3(0, 0, 4 * t); b.pose.left = b.pose.right = b.pose.head; b.pose.velocity = new Vec3(0, 0, 4); }); Assert.Greater(it.position.z, p.z + 0.6f, "it is run over");
        Put(m, 7, new Vec3(-60, -40, 0), 0); it.velocity = new Vec3(7, 0, 0); it.asleep = false; all = Run(m, 5); Assert.IsTrue(all.Any(e => e.kind == EventKind.ItemLanded && e.target == it.index), "it is heard against the wall"); Assert.IsFalse(m.place.world.SphereCast(it.position, it.position + Vec3.Up * 0.01f, 0.2f, out _, ColliderFlags.Minor), "and not inside it"); Assert.IsTrue(it.asleep);
    }
    [Test] public void Nobody_Else_Can_Take_What_Somebody_Holds()
    {
        Match m = Two(); Vec3 p = Open(m); Item it = m.Spawn(ItemKind.Trolley, p, 0); Put(m, 0, p + new Vec3(0, 0.5f, -0.5f), 0); Put(m, 1, p + new Vec3(0, 0.5f, 0.5f), Mathx.Pi); m.Actors[0].pose.right = m.Actors[1].pose.right = p + Vec3.Up * 0.3f; Ask(m, CommandKind.Take, it.index); m.Apply(1, new Command { kind = CommandKind.Take, target = it.index, hand = 1 }); Assert.Less(m.Actors[1].Item(1), 0); Assert.AreEqual(0, it.holder);
        m.Actors[0].life = Life.Downed; Run(m, 0.2f); Assert.Less(it.holder, 0, "whoever goes down lets go"); Assert.Less(m.Actors[0].Item(1), 0);
    }
    [Test] public void What_Is_Pushed_Is_The_Same_For_Everybody()
    {
        foreach (ItemKind k in new[] { ItemKind.Trolley, ItemKind.Crate }) { var a = new Item { kind = k, where = ItemWhere.World, holder = 5, hand = 1, position = new Vec3(3.2f, 0.3f, -8.1f), rotation = Quat.FromYaw(1.1f) }; Wire w = Wire.Writer(); a.Io(w); var b = new Item(); Wire r = Wire.Reader(w.ToArray()); b.Io(r); Assert.IsFalse(r.Bad); Assert.AreEqual(k, b.kind); Assert.AreEqual(5, b.holder); Assert.AreEqual(1, b.hand); Assert.AreEqual(ItemWhere.World, b.where); Assert.Less(Vec3.Distance(a.position, b.position), 0.02f); Assert.AreEqual(1.1f, b.rotation.Yaw, 0.02f); Assert.IsFalse(Solo.Pocketable(k)); Assert.IsFalse(Weapon.Is(k)); Assert.IsFalse(Weapon.IsAmmo(k)); Assert.IsNotEmpty(Screens.ItemName(k)); }
    }
    [Test] public void Light_Things_Fly_Further_And_Everything_Comes_To_Lie()
    {
        float Fly(ItemKind k, out Item it) { Match m = Two(); Vec3 p = Open(m, 3); it = m.Spawn(k, p + new Vec3(0, 0.6f, -2.6f), 0); it.asleep = false; it.velocity = new Vec3(0, 1.5f, 6 * Heft.Of(k).Throw); Run(m, 6); Assert.IsTrue(it.asleep, k + " does not come to rest"); return Vec3.FlatDistance(p, it.position); }
        Fly(ItemKind.Pipe, out Item pipe); Assert.Less(Math.Abs((pipe.rotation * Vec3.Up).y), 0.12f, "a pipe lies on its side"); Fly(ItemKind.FuelCell, out Item cell); Assert.Greater((cell.rotation * Vec3.Up).y, 0.97f, "a cell stands on its foot"); Assert.Less(Heft.Of(ItemKind.FuelCell).Throw, Heft.Of(ItemKind.Mug).Throw); Assert.Greater(Heft.Of(ItemKind.FuelCell).Lag, Heft.Of(ItemKind.Mug).Lag);
    }
    [Test] public void Running_Feet_Kick_What_Lies_There_And_A_Reaching_Hand_Does_Not()
    {
        Match m = Two(); Vec3 p = Open(m); Item it = m.Spawn(ItemKind.Can, p + Vec3.Down * 0.24f, 0); Actor a = m.Actors[0]; Run(m, 0.5f, t => { a.pose = Pose.At(p + new Vec3(0, 0.6f, -0.4f), 0); a.pose.right = it.position; }); Assert.IsTrue(it.asleep, "a hand may take it in peace"); Vec3 was = it.position;
        Run(m, 0.6f, t => { a.pose = Pose.At(p + new Vec3(0, 0.6f, -1 + 4 * t), 0); a.pose.velocity = new Vec3(0, 0, 4); }); Put(m, 0, new Vec3(-50, -40, 0), 0); Run(m, 1); Assert.Greater(Vec3.Distance(was, it.position), 0.3f);
        Vec3 now = it.position; Run(m, 4); it.asleep = true; m.Jolt(it.position + new Vec3(0.5f, 0, 0), 4, 1); Assert.IsFalse(it.asleep, "a blow on the floor throws it up"); Assert.Greater(it.velocity.y, 1);
    }
    [Test] public void A_Door_Goes_On_After_The_Hand_Has_Gone_And_Then_Stops()
    {
        Match m = Two(); int d = m.level.devices.FindIndex(x => x.kind == DeviceKind.Door && !m.state.devices[x.id].Has(DeviceFlags.Locked) && !m.state.devices[x.id].Has(DeviceFlags.Bolted)); DeviceNow n = m.state.devices[d]; n.value = 0; n.goal = -1; Actor a = m.Actors[0]; Vec3 at = m.level.devices[d].position; bool wide = m.level.devices[d].half.x > m.level.devices[d].half.z; Vec3 off = wide ? new Vec3(0, 0.2f, 0.4f) : new Vec3(0.4f, 0.2f, 0); Put(m, 0, at + off, 0); a.pose.right = at; m.time += 1;
        Ask(m, CommandKind.Grip, d); float v = 0; for (int i = 0; i < 6; i++) { m.time += 0.05f; v += 0.08f; a.pose.right = m.place.panels[d].center; Ask(m, CommandKind.Turn, d, 1, default, v); } float let = n.value; Assert.Greater(let, 0.2f); Ask(m, CommandKind.Ungrip, d); Put(m, 0, new Vec3(-50, -40, 0), 0); Run(m, 1.5f); Assert.Greater(n.value, let + 0.08f, "it has weight"); Assert.Less(n.value, 0.99f, "but not that much"); float rest = n.value; Run(m, 1); Assert.AreEqual(rest, n.value, 1e-4f);
    }
    [Test] public void What_Is_Long_Does_Not_Go_Into_The_Wall()
    {
        Match m = Two(); Vec3 hand = Open(m) + Vec3.Up * 0.4f; m.place.world.Add(new Solid { center = hand + new Vec3(0, 0, 0.45f), half = new Vec3(1.5f, 1.5f, 0.05f), surface = SurfaceType.Concrete }); Vec3 at = Cast.Clear(m.place, hand, hand, Quat.Identity, new Vec3(0, 0, 0.7f)); Assert.Less(at.z + 0.7f, hand.z + 0.41f); Assert.Greater(at.z + 0.7f, hand.z + 0.3f); Vec3 free = Cast.Clear(m.place, hand, hand, Quat.Identity, new Vec3(0, 0, -0.7f)); Assert.AreEqual(hand.z, free.z, 1e-5f);
    }
    [Test] public void A_Dying_Body_Stays_On_This_Side_Of_The_Wall()
    {
        Match m = Two(); Vec3 p = Open(m); m.place.world.Add(new Solid { center = p + new Vec3(0, 0, 0.75f), half = new Vec3(3, 3, 0.05f), surface = SurfaceType.Concrete }); foreach (Creature k in new[] { Creature.Stalker, Creature.Howler, Creature.Brute, Creature.Spore })
        {
            var rig = new BodyRig(Bones(k), k) { floor = (q, d) => m.place.world.Raycast(q, q + Vec3.Down * d, out Hit h) ? h.position.y : float.NaN, reach = (a, b, r) => m.place.world.SphereCast(a, b, r, out Hit h) ? h.position : b }; Pose pose = Pose.At(p + Vec3.Up * 0.7f, 0); var look = new BodyLook { kind = k, life = Life.Active, turning = -1 }; for (int i = 0; i < 30; i++) rig.Update(pose, look, 1 / 60f); look.dies = true; look.life = Life.Dying; look.push = Vec3.Forward; for (int i = 0; i < 300; i++) { look.dead = i / 60f; rig.Update(pose, look, 1 / 60f); Vec3 head = rig.place[rig.Index("head")]; Assert.IsTrue(head.IsFinite); Assert.Less(head.z, p.z + 0.72f, k + " falls through the wall"); } Assert.Less(rig.place[rig.Index("head")].y, p.y + 0.45f, k + " lies down");
        }
    }
    static Bone[] Bones(Creature k) => Headset.Bones(k);

    [Test] public void Eyes_Wander_And_Come_Back_To_What_Matters()
    {
        Match m = Two(); var g = new Gaze(); g.Enter(m.place); Vec3 p = Open(m) + Vec3.Up * 0.5f; Put(m, 0, p, 0); Put(m, 1, p + new Vec3(0, 0, 1.8f), Mathx.Pi); Put(m, 2, p + new Vec3(1, 0, 1.5f), Mathx.Pi); var talk = new float[MatchState.Actors]; int on1 = 0, on2 = 0, off = 0, changes = 0, last = -2; void Watch(int n) { on1 = on2 = off = changes = 0; for (int i = 0; i < n; i++) { g.Pass(1 / 60f); Assert.IsTrue(g.Look(m.Actors[0], m.Actors, talk, 1 / 60f, out Vec3 at) && at.IsFinite); int w = g.Of(0); if (w == 1) on1++; else if (w == 2) on2++; else off++; if (w != last) changes++; last = w; } }
        Watch(3600); Assert.Greater(on1, 400); Assert.Greater(on2, 400); Assert.Greater(off, 300, "nobody is stared at all the time"); Assert.Greater(changes, 12); Assert.Less(changes, 120, "and it is no flicker"); talk[2] = 1; Watch(3600); Assert.Greater(on2, on1 * 1.3f, "whoever speaks is looked at");
        talk[2] = 0; Put(m, 7, p + new Vec3(-0.8f, 0, 3), Mathx.Pi); int foe = 0; for (int i = 0; i < 1800; i++) { g.Look(m.Actors[0], m.Actors, talk, 1 / 60f, out _); if (g.Of(0) == 7) foe++; } Assert.Greater(foe, 900, "what frightens them holds their eyes"); Assert.Less(foe, 1790);
    }
}
}
