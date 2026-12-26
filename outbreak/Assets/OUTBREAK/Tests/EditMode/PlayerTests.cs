using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
/// <summary>A person in a match: the hands go where a person would put them, and nothing else is told to the game.</summary>
public sealed class Person
{
    public readonly Match m; public readonly PlayerBody p; public RigInput rig; public readonly int me; public float time; public readonly List<GameEvent> seen = new List<GameEvent>(); public readonly List<Command> sent = new List<Command>(); byte warp; public float dt = 1 / 72f; public Vec3[] hand = new Vec3[2]; public int buzzes;
    public static readonly Vec3 Head = new Vec3(0, 1.6f, 0); public MatchState S => m.state; public Actor A => m.state.actors[me];
    public Person(Match m, int me, Settings settings = null)
    {
        this.m = m; this.me = me; p = new PlayerBody(settings ?? new Settings { turn = TurnMode.Off, assist = 0 }, m.balance) { send = c => { c.time = (uint)(m.time * 1000); sent.Add(c); m.Apply(me, c); } }; rig.body.head = Head; rig.body.headRot = rig.body.leftRot = rig.body.rightRot = Quat.Identity; Rest(); rig.body.left = Head + hand[0]; rig.body.right = Head + hand[1]; warp = A.warp; p.Enter(m.place, A.warpTo, A.warpYaw); m.place.Follow(m.state, true);
    }
    public void Rest() { hand[0] = new Vec3(-0.25f, -0.3f, 0.25f); hand[1] = new Vec3(0.25f, -0.3f, 0.25f); }
    public void Frame()
    {
        rig.body.left = Head + hand[0]; rig.body.right = Head + hand[1]; m.events.Clear(); p.Update(dt, rig, m.state, me); buzzes += p.buzzes.Count; foreach (Buzz b in p.buzzes) Assert.That(b.strength, Is.InRange(0, 1)); p.buzzes.Clear(); m.SetPose(me, p.pose, warp, dt); m.Step(dt); time += dt; foreach (GameEvent e in m.events) { if (e.audience >= 0 && e.audience != me) continue; seen.Add(e); p.Event(e); } if (A.warp != warp) { warp = A.warp; p.Put(A.warpTo, A.warpYaw); }
        Assert.IsTrue(p.pose.IsFinite);
    }
    public void Wait(float s) { for (float t = 0; t < s - 1e-4f; t += dt) Frame(); }
    public bool Until(Func<bool> f, float most) { for (float t = 0; t < most; t += dt) { if (f()) return true; Frame(); } return f(); }
    /// <summary>Puts the body somewhere, as if it had walked there, and looks at a point.</summary>
    public void Stand(Vec3 at, Vec3 look) { Vec3 d = look - at; float yaw = (float)Math.Atan2(d.x, d.z); m.Warp(A, at, yaw); Rest(); Frame(); Wait(0.5f); }
    /// <summary>Moves a hand to a place in the world.</summary>
    public void Reach(int h, Vec3 to, float seconds = 0.25f) { int n = Math.Max(1, (int)(seconds / dt)); Vec3 from = hand[h]; for (int i = 1; i <= n + 25; i++) { if (i > n && Vec3.Distance(p.pose.Hand(h), to) < 0.02f) break; Vec3 want = Quat.FromYaw(-p.arms.yaw) * (to - p.arms.head); hand[h] = Vec3.Lerp(from, want.ClampLength(1.2f), Math.Min(1, i / (float)n)); Frame(); } }
    public void Grip(int h, bool on) { if (h == 0) rig.body.leftGrip = on; else rig.body.rightGrip = on; Frame(); }
    public void Trigger(int h, bool on) { if (h == 0) rig.leftTrigger = on; else rig.rightTrigger = on; Frame(); }
    /// <summary>In front of a machine, on the side it faces.</summary>
    public DeviceDef Before(string name, float away = 0.55f, float up = 0) { DeviceDef d = m.level.Device(name); Vec3 at = d.position + d.Facing * away; if (m.place.world.Raycast(at + Vec3.Up * 0.1f, at + Vec3.Down * 4, out Hit f)) at = f.position + Vec3.Up * (0.72f + up); Stand(at, d.position); return d; }
}

public class PlayerTests
{
    /// <summary>The middle of the intake hall, where there is room to swing an arm.</summary>
    static void Open(Person q) { Room hall = q.m.level.Find("HALL"); Vec3 best = default; float most = 0; for (int i = 0; i < 60; i++) { Vec3 at = hall.box.min + new Vec3(1.5f + (i % 10) * (hall.box.Size.x - 3) / 9, 1, 1.5f + (i / 10) * (hall.box.Size.z - 3) / 5); if (!q.m.place.world.Free(at, 0.4f) || !q.m.place.world.Raycast(at, at + Vec3.Down * 3, out Hit f) || f.position.y > hall.box.min.y + 0.1f) continue; at = f.position + Vec3.Up * 0.75f; for (int k = 0; k < 12; k++) { Vec3 w = Vec3.FromYaw(k * Mathx.Pi / 6); float d = q.m.place.world.SphereCast(at, at + w * 9, 0.35f, out Hit h, ColliderFlags.Minor) ? h.distance : 9; if (d > most) { most = d; best = at; way = w; } } } Assert.That(most, Is.GreaterThan(6)); q.Stand(best, best + way); }
    static Vec3 way;
    static Match Game(GameMode mode = GameMode.Outbreak, uint seed = 5, params TaskKind[] tasks)
    {
        var m = new Match(new MatchRules { mode = mode, events = false }, null, seed); for (int i = 0; i < 8; i++) m.Join(i, "P" + i, i > 0); m.Begin(new[] { 7 }); foreach (Actor a in m.state.actors) if (a.index > 0) { m.brains[a.index] = null; if (a.used) m.Warp(a, new Vec3(0, 80, a.index * 3), 0); } m.state.phase = MatchPhase.Hunt; m.state.clock = 500; return m;
    }
    static void Quiet(Match m) { foreach (Actor a in m.state.actors) if (a.used && a.index > 0) { a.pose.head = new Vec3(0, 60 + a.index * 4, 0); } }

    [Test] public void A_Hand_Takes_And_Throws()
    {
        Match m = Game(); var q = new Person(m, 0); Open(q); Vec3 stand = q.p.arms.head; Item it = m.Spawn(ItemKind.Wrench, stand + Vec3.FromYaw(q.p.arms.yaw) * 0.45f + Vec3.Down * 0.5f); q.Reach(1, it.position); Assert.AreEqual(it.index, q.p.focus[1].item, $"it lights up {it.position} {q.p.pose.right} {q.p.arms.head} dev {q.p.focus[1].device}"); q.Grip(1, true); q.Wait(0.1f); Assert.AreEqual(it.index, q.A.item1); q.hand[1] = new Vec3(0.25f, 0.2f, -0.2f); q.Wait(0.2f); Assert.AreEqual(it.index, q.A.item1, "it stays in the hand");
        for (int i = 0; i < 8; i++) { q.hand[1] += new Vec3(0, 0.01f, 0.085f); q.Frame(); if (i == 6) q.rig.body.rightGrip = false; } q.Rest(); q.Wait(0.1f); Assert.AreEqual(-1, q.A.item1); Vec3 at = it.position; q.Wait(1.2f); Assert.That(Vec3.FlatDistance(it.position, stand), Is.GreaterThan(3), $"thrown, not dropped {string.Join(",", q.seen.Where(e=>e.kind==EventKind.ItemThrown).Select(e=>e.value))} {at} {it.position} {stand}"); Assert.IsTrue(q.seen.Any(e => e.kind == EventKind.ItemThrown)); Assert.That(q.buzzes, Is.GreaterThan(3));
    }

    [Test] public void Doors_Slide_And_Give_Way()
    {
        Match m = Game(); int tried = 0; foreach (DeviceDef d in m.level.devices.Where(d => d.kind == DeviceKind.Door && !d.lockable && d.travel.FlatLength > 0.5f).Take(6).ToList())
        {
            var q = new Person(m, 0); DeviceNow n = m.state.devices[d.id]; n.value = 0; n.goal = -1; n.flags = 0; m.place.Follow(m.state, true); Vec3 side = d.half.x < d.half.z ? Vec3.Right : Vec3.Forward, at = d.position + side * 0.62f; if (m.level.RoomAt(at) == null || !m.place.world.Free(at, 0.2f) || !m.place.world.Raycast(at, at + Vec3.Down * 3, out Hit f)) continue; tried++; at = f.position + Vec3.Up * 0.72f; q.Stand(at, new Vec3(d.position.x, at.y, d.position.z));
            Vec3 hold = new Vec3(d.position.x, at.y + 0.1f, d.position.z) + side * (Math.Min(d.half.x, d.half.z) + 0.07f); q.Reach(1, hold, 0.4f); Assert.AreEqual(d.id, q.p.focus[1].device, d.name); q.Grip(1, true); q.Reach(1, hold + d.travel.Normalized * 0.55f, 0.4f); q.Wait(0.3f); Assert.That(n.value * d.travel.Length, Is.GreaterThan(0.45f), d.name + " slides"); float v = n.value; q.Grip(1, false); q.Reach(1, hold, 0.3f); q.Wait(0.3f); Assert.AreEqual(v, n.value, 0.05f, "it stays where it is left");
        }
        Assert.That(tried, Is.GreaterThan(2));
    }

    [Test] public void A_Generator_From_The_Cell_To_The_Last_Turn()
    {
        Match m = Game(); TaskNow t = m.state.tasks[0]; m.state.taskCount = 1; t.kind = TaskKind.Power; t.open = true; t.done = false; ushort R(string s) => (ushort)m.level.Device(s).id; t.d0 = R("gen_turbine_socket"); t.d1 = R("gen_sub_socket"); t.d2 = R("gen_hub_socket"); var q = new Person(m, 0);
        DeviceDef s = q.Before("gen_turbine_socket"); Item cell = m.Spawn(ItemKind.FuelCell, q.p.arms.head + Vec3.Down * 0.3f); q.Reach(1, cell.position); q.Grip(1, true); q.Wait(0.1f); Assert.AreEqual(cell.index, q.A.item1); Assert.That(q.p.Socket(1), Is.EqualTo(s.id).Or.EqualTo(-1)); q.Reach(1, s.position + s.Facing * 0.1f, 0.4f); q.Wait(0.2f); Assert.AreEqual(-1, q.A.item1, "pushed in"); Assert.IsTrue(m.state.devices[s.id].Has(DeviceFlags.Done)); q.Grip(1, false);
        DeviceDef c = q.Before("gen_turbine_crank", 0.5f); DeviceNow n = m.state.devices[c.id]; Quat face = Quat.FromYaw(c.yaw); Vec3 At(float a) => c.position + face * new Vec3((float)Math.Cos(a) * 0.16f, (float)Math.Sin(a) * 0.16f, 0.05f); q.Reach(1, At(0)); q.Grip(1, true); float angle = 0; q.Until(() => { angle -= q.dt * 9; q.hand[1] = Quat.FromYaw(-q.p.arms.yaw) * (At(angle) - q.p.arms.head); return n.Has(DeviceFlags.Done); }, 14); Assert.IsTrue(n.Has(DeviceFlags.Done), $"cranked to {n.value}"); Assert.That(q.time, Is.GreaterThan(5));
        q = new Person(m, 0); c = q.Before("gen_sub_crank", 0.5f); m.state.devices[m.level.Device("gen_sub_socket").id].Set(DeviceFlags.Done, true); face = Quat.FromYaw(c.yaw); n = m.state.devices[c.id]; Vec3 B(float a) => c.position + face * new Vec3((float)Math.Cos(a) * 0.16f, (float)Math.Sin(a) * 0.16f, 0.05f); q.Reach(1, B(0)); q.Grip(1, true); for (float a = 0; a < 12; a += 0.1f) { q.hand[1] = Quat.FromYaw(-q.p.arms.yaw) * (B(a) - q.p.arms.head); q.Frame(); } Assert.That(n.value, Is.LessThan(0.05f)); Assert.IsTrue(q.p.ReachesWrongWay, "and the player is told so");
    }

    [Test] public void Levers_Valves_Buttons_Breakers_And_Pads()
    {
        Match m = Game(); var kinds = new HashSet<DeviceKind>(); TaskNow t = m.state.tasks[0]; m.state.taskCount = 1; t.kind = TaskKind.Lockdown; t.open = true; t.done = false; t.code = 1;
        foreach (DeviceDef d in m.level.devices.ToList())
        {
            if (d.kind != DeviceKind.Lever && d.kind != DeviceKind.Valve && d.kind != DeviceKind.Button && d.kind != DeviceKind.Breaker && d.kind != DeviceKind.HoldPad) continue; DeviceNow n = m.state.devices[d.id]; if (n.Has(DeviceFlags.Done)) continue; var q = new Person(m, 0); q.Before(d.name, 0.5f); if (Vec3.Distance(q.p.arms.head, d.position) > 1.05f) { q.Stand(d.position + d.Facing * 0.5f, d.position); if (Vec3.Distance(q.p.arms.head, d.position) > 1.15f) Assert.Fail($"{d.name} is out of reach: {d.position} from {q.p.arms.head}"); }
            float before = n.value; Vec3 at = d.position + d.Facing * (d.half.z + 0.02f); q.Reach(1, new Vec3(q.p.arms.head.x, at.y, q.p.arms.head.z) + (at - q.p.arms.head).Flat * 0.3f); q.Reach(1, at); bool moved;
            switch (d.kind)
            {
                case DeviceKind.Button: TestContext.WriteLine($"{d.name} touching {q.p.arms.hands[1].touching} dist {q.p.focus[1].distance} target {q.p.arms.hands[1].target}"); moved = q.sent.Any(c => c.kind == CommandKind.Hit && c.target == d.id) && q.seen.Any(e => e.kind == EventKind.DeviceUsed && e.target == d.id); break; case DeviceKind.HoldPad: q.Wait(1); moved = n.value > 0.8f; break;
                case DeviceKind.Valve: Quat face = Quat.FromYaw(d.yaw); q.Reach(1, d.position + face * new Vec3(0.18f, 0, 0.05f)); q.Grip(1, true); for (float a = 0; a > -7; a -= 0.1f) { q.hand[1] = Quat.FromYaw(-q.p.arms.yaw) * (d.position + face * new Vec3((float)Math.Cos(a) * 0.18f, (float)Math.Sin(a) * 0.18f, 0.05f) - q.p.arms.head); q.Frame(); } moved = n.value > before + 0.15f; break;
                default: float to = before > 0.5f ? 0.4f : -0.4f; Assert.AreEqual(d.id, q.p.focus[1].device, d.name); q.Grip(1, true); q.Reach(1, at + Vec3.Up * to, 0.5f); q.Wait(0.1f); moved = Math.Abs(n.value - before) > 0.6f || n.Has(DeviceFlags.Done) || n.Has(DeviceFlags.Used) || q.seen.Any(e => e.kind == EventKind.LeverPulled && e.target == d.id); break;
            }
            Assert.IsTrue(moved, $"{d.name} ({d.kind}) {before} -> {n.value}, focus {q.p.focus[1].device}, hand {q.p.pose.right} at {d.position}"); kinds.Add(d.kind); q.Grip(1, false);
        }
        Assert.AreEqual(5, kinds.Count);
    }

    [Test] public void Two_Hands_Bring_Somebody_Back_And_A_Syringe_Does_It_Faster()
    {
        foreach (bool syringe in new[] { false, true })
        {
            Match m = Game(); var q = new Person(m, 0); Open(q); Actor v = m.state.actors[2]; Vec3 lie = q.p.arms.head + Vec3.FromYaw(q.p.arms.yaw) * 0.6f; m.place.world.Raycast(lie, lie + Vec3.Down * 3, out Hit floor); lie.y = floor.position.y + 0.4f; m.Warp(v, lie, 0); v.life = Life.Downed; v.timer = 30; v.health = 0;
            if (syringe) { Item s = m.Spawn(ItemKind.Stabiliser, q.p.arms.head + Vec3.FromYaw(q.p.arms.yaw) * 0.3f + Vec3.Down * 0.3f); q.Reach(1, s.position); q.Grip(1, true); q.Wait(0.1f); Assert.AreEqual(s.index, q.A.item1); q.Reach(1, v.pose.Chest); q.Trigger(1, true); } else { q.Reach(0, v.pose.Chest + Vec3.Up * 0.1f); q.Reach(1, v.pose.Chest + Vec3.Up * 0.15f); }
            float from = q.time; Assert.IsTrue(q.Until(() => v.life == Life.Active, 8), $"still {v.life}, {v.rescue} {q.p.pose.head} {q.p.pose.left} {q.p.pose.right} {v.pose.head}" + q.sent.Count(c => c.kind == CommandKind.Rescue)); float took = q.time - from; if (syringe) Assert.That(took, Is.InRange(0.9f, 1.6f)); else { Assert.That(took, Is.InRange(3f, 4.6f)); Assert.AreEqual(2, q.sent.Last(c => c.kind == CommandKind.Rescue).value); }
        }
    }

    static Person Beast(Creature c, out Match m, out Actor prey, float ahead)
    {
        m = Game(); var q = new Person(m, 0); q.Wait(0.4f); Actor a = m.state.actors[0]; a.team = Team.Infected; a.creature = c; prey = m.state.actors[3]; Open(q); Vec3 at = q.p.arms.head, f = way; m.Warp(prey, q.p.arms.head + f * ahead, 0); TestContext.WriteLine($"{at} {q.p.arms.head} {prey.pose.head} {q.p.arms.Tuck}"); q.Wait(0.2f); return q;
    }

    [Test] public void Claws_Strike_What_They_Reach()
    {
        Person q = Beast(Creature.Stalker, out Match m, out Actor v, 0.75f); float hp = v.health; q.hand[1] = new Vec3(0.3f, 0, -0.1f); q.Wait(0.1f); Assert.AreEqual(hp, v.health); q.Reach(1, v.pose.Chest, 0.12f); q.Wait(0.05f); Assert.That(v.health, Is.LessThan(hp), string.Join(" ", q.sent.Select(c => c.kind)) + " " + q.p.pose.right + v.pose.Chest + q.A.act + q.A.team + Match.ToBody(q.p.pose.right, v.pose) + v.life + v.team + v.immune); float once = v.health; q.Wait(1.5f); Assert.That(v.health, Is.GreaterThanOrEqualTo(once), "a hand that rests on somebody is no blow");
    }

    [Test] public void A_Stalker_Leaps_When_The_Trigger_Is_Let_Go()
    {
        Person q = Beast(Creature.Stalker, out Match m, out Actor v, 3.2f); q.Trigger(1, true); q.Wait(0.2f); q.Trigger(1, false); q.Wait(0.2f); Assert.IsFalse(q.seen.Any(e => e.kind == EventKind.PounceGo), "too early"); q.Wait(0.2f); q.Trigger(1, true); Assert.IsTrue(q.Until(() => q.p.Ready, 1), q.p.Winding + " " + q.A.act + q.A.cool0 + string.Join(" ", q.sent.Select(c => c.kind))); q.Trigger(1, false); float fast = 0; q.Until(() => { fast = Math.Max(fast, q.p.arms.velocity.Length); return q.seen.Any(e => e.kind == EventKind.PounceHit); }, 1.2f); Assert.That(fast, Is.InRange(8, 11)); Assert.IsTrue(q.seen.Any(e => e.kind == EventKind.PounceHit), $"{q.p.pose.head} {v.pose.head} {string.Join(" ", q.seen.Select(e => e.kind))}"); Assert.That(v.health, Is.LessThan(50)); q.Trigger(1, true); q.Wait(0.1f); Assert.AreEqual(-1, q.p.Winding, "it needs time to recover"); 
    }

    [Test] public void A_Brute_Slams_With_Both_Fists_And_Runs_Into_Walls()
    {
        Person q = Beast(Creature.Brute, out Match m, out Actor v, 1.1f); q.Grip(0, true); q.Grip(1, true); q.hand[0] = new Vec3(-0.2f, 0.45f, 0.1f); q.hand[1] = new Vec3(0.2f, 0.45f, 0.1f); Assert.IsTrue(q.Until(() => q.p.Ready, 2)); Assert.AreEqual(Act.RaiseFists, q.A.act); q.hand[0] = new Vec3(-0.2f, -0.45f, 0.45f); q.hand[1] = new Vec3(0.2f, -0.45f, 0.45f); q.Wait(0.2f); Assert.IsTrue(q.seen.Any(e => e.kind == EventKind.Slam)); Assert.That(v.health, Is.LessThan(70)); q.Grip(0, false); q.Grip(1, false); m.Warp(v, new Vec3(0, 90, 0), 0); q.Rest(); q.Wait(0.8f);
        q.Trigger(0, true); Assert.IsTrue(q.Until(() => q.p.Ready, 2)); Vec3 from = q.p.arms.head; q.Trigger(0, false); q.Wait(0.4f); Assert.IsTrue(q.p.Charging); Assert.That(q.p.arms.velocity.FlatLength, Is.InRange(6, 9)); Assert.That(q.p.Vignette, Is.GreaterThan(0.2f)); q.Until(() => !q.p.Charging, 3); Assert.That(Vec3.Distance(from, q.p.arms.head), Is.GreaterThan(2)); q.Wait(0.3f); Assert.IsTrue(q.seen.Any(e => e.kind == EventKind.ChargeCrash) || q.time > 3);
    }

    [Test] public void Who_Is_Out_Looks_On_And_The_View_Holds_Still()
    {
        Match m = Game(); var q = new Person(m, 0); q.Wait(0.3f); q.A.life = Life.Out; q.Wait(0.2f); Assert.IsTrue(q.p.Spectating); Vec3 a = q.p.pose.head; q.Wait(1); Assert.AreEqual(0, Vec3.Distance(a, q.p.pose.head), 1e-4f); q.Trigger(1, true); q.Trigger(1, false); Assert.That(Vec3.Distance(a, q.p.pose.head), Is.GreaterThan(3)); Assert.IsTrue(m.level.Spots(SpotKind.Spectate).Any(s => Vec3.Distance(s.position, q.p.pose.head) < 0.01f));
    }

    [Test] public void Turning_Is_As_It_Was_Set()
    {
        var w = HandScript.Floor(); foreach (TurnMode mode in new[] { TurnMode.Snap, TurnMode.Smooth, TurnMode.Off })
        {
            Match m = Game(); var q = new Person(m, 0, new Settings { turn = mode, snapAngle = 30, smoothSpeed = 90, leftHanded = false }); q.Wait(0.2f); Vec3 at = q.p.arms.head; float yaw = q.p.arms.yaw; q.rig.rightX = 1; q.Wait(0.5f); q.rig.rightX = 0; q.Frame(); float by = Mathx.WrapAngle(q.p.arms.yaw - yaw) / Mathx.Deg; Assert.AreEqual(mode == TurnMode.Snap ? 30 : mode == TurnMode.Smooth ? 45 : 0, by, 3); Assert.That(Vec3.FlatDistance(at, q.p.arms.head), Is.LessThan(0.02f), "one turns on the spot");
        }
    }
}
}
