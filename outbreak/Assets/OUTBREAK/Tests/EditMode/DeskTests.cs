using System;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
/// <summary>Without a headset one goes on two legs: walking, running, ducking, crawling, jumping, climbing, hanging, swimming.</summary>
public class DeskTests
{
    sealed class Walker
    {
        public readonly CollisionWorld w = new CollisionWorld(); public readonly WalkLocomotion b; public WalkInput i; public float dt = 1 / 60f, top, low = 99; public int steps;
        public Walker(bool floor = true) { if (floor) Box(0, -0.5f, 0, 40, 0.5f, 40, "floor"); b = new WalkLocomotion(w); }
        public Solid Box(float x, float y, float z, float a, float h, float c, string role = "wall", ColliderFlags f = 0) { Solid s = w.AddBox(new Vec3(x, y, z), new Vec3(a, h, c), Quat.Identity, SurfaceType.Concrete, f); s.role = role; return s; }
        public Walker At(float x, float y, float z) { b.Teleport(new Vec3(x, y + 0.8f, z)); Run(0.6f); top = b.feet.y; low = b.eye; return this; }
        public void Run(float s) { for (float t = 0; t < s - 1e-4f; t += dt) { b.Update(dt, i); top = Math.Max(top, b.feet.y); low = Math.Min(low, b.eye); foreach (MoveEvent e in b.events) if (e.kind == MoveEventKind.Step) steps++; b.events.Clear(); Assert.IsTrue(b.feet.IsFinite); Assert.IsTrue(w.Free(b.Head, 0.08f, ColliderFlags.BigOnly), $"the eyes are in something at {b.Head}, {b.mode}"); } }
        public void Tap() { i.jump = true; Run(0.05f); i.jump = false; }
    }

    [Test] public void Legs_Walk_Run_And_Stand_Still([Values(10f, 30f, 60f, 144f)] float hz)
    {
        var a = new Walker { dt = 1 / hz }.At(0, 0, -20); Assert.AreEqual(1.6f, a.b.eye, 0.01f, "stands up"); Vec3 from = a.b.feet; a.Run(1); Assert.That(Vec3.Distance(from, a.b.feet), Is.LessThan(0.01f)); a.i.ahead = 1; a.Run(3); float walk = a.b.velocity.FlatLength; Assert.That(walk, Is.InRange(2.6f, 3.3f)); Assert.That(a.steps, Is.InRange(8, 16)); a.i.run = true; a.Run(1); Assert.That(a.b.velocity.FlatLength, Is.InRange(4.9f, 5.6f)); a.i = default; a.Run(0.4f); Assert.That(a.b.velocity.Length, Is.LessThan(0.05f));
        a.i.side = 1; from = a.b.feet; a.Run(1); Assert.That(a.b.feet.x - from.x, Is.GreaterThan(2)); a.i = new WalkInput { duck = true, ahead = 1 }; a.Run(1); Assert.That(a.b.eye, Is.EqualTo(1).Within(0.02f)); Assert.That(a.b.velocity.FlatLength, Is.InRange(1.2f, 1.8f)); a.i = new WalkInput { crawl = true, ahead = 1 }; a.Run(1); Assert.That(a.b.eye, Is.EqualTo(0.45f).Within(0.02f)); a.i = default; a.Run(1); Assert.AreEqual(1.6f, a.b.eye, 0.01f);
    }

    [Test] public void Jumps_And_Lands_At_Every_Rate([Values(15f, 60f, 144f)] float hz)
    {
        var a = new Walker { dt = 1 / hz }.At(0, 0, 0); a.i.jump = true; a.Run(0.1f); a.i.jump = false; a.Run(1.2f); Assert.That(a.top, Is.InRange(0.75f, 1.1f)); Assert.IsTrue(a.b.Grounded); Assert.AreEqual(0, a.b.feet.y, 0.02f);
    }

    [Test] public void Steps_Are_Walked_Up_And_Down()
    {
        var a = new Walker(); for (int k = 0; k < 10; k++) a.Box(0, 0.1f * (k + 1), 2 + k * 0.32f, 2, 0.1f * (k + 1), 0.16f, "stair"); a.Box(0, 1, 6.7f, 2, 1, 1.66f, "floor"); a.At(0, 0, 0); a.i.ahead = 1; a.Run(2.2f); Assert.That(a.b.feet.y, Is.EqualTo(2).Within(0.03f)); a.i.yaw = Mathx.Pi; a.Run(2.6f); Assert.That(a.b.feet.y, Is.EqualTo(0).Within(0.03f)); Assert.That(a.low, Is.GreaterThan(1.5f), "nobody crouches on stairs");
    }

    [Test] public void Walls_Hold_And_Are_Slid_Along()
    {
        var a = new Walker(); a.Box(0, 1.5f, 3, 5, 1.5f, 0.1f); a.At(0, 0, 0); a.i.ahead = 1; a.i.run = true; a.Run(3); Assert.That(a.b.feet.z, Is.InRange(2.5f, 2.75f)); Assert.That(a.b.feet.y, Is.LessThan(0.02f)); a.i.yaw = 0.8f; float x = a.b.feet.x; a.Run(0.6f); Assert.That(a.b.feet.x - x, Is.GreaterThan(1.5f)); Assert.That(a.b.feet.z, Is.LessThan(2.8f));
    }

    /// <summary>A table, a wall as high as the head, and one that is too high.</summary>
    [TestCase(0.9f, true)] [TestCase(1.4f, true)] [TestCase(2.1f, true)] [TestCase(3.2f, false)] public void Space_Climbs_Over(float high, bool can)
    {
        var a = new Walker(); a.Box(0, high / 2, 3, 3, high / 2, 1); a.At(0, 0, 1.4f); a.i.ahead = 1; a.Run(0.3f); Assert.AreEqual(can, a.b.Climbs); a.i.jump = true; a.Run(0.1f); a.i.jump = false; a.Run(0.4f); a.i.ahead = 0; a.Run(0.8f); if (can) Assert.That(a.b.feet.y, Is.EqualTo(high).Within(0.05f)); else Assert.That(a.b.feet.y, Is.LessThan(0.1f));
    }

    [Test] public void Under_A_Low_Beam_One_Ducks_And_Into_A_Duct_One_Crawls()
    {
        var a = new Walker(); a.Box(0, 2, 3, 3, 0.8f, 0.4f); a.At(0, 0, 0); a.i.ahead = 1; a.Run(3); Assert.That(a.b.feet.z, Is.GreaterThan(4)); Assert.That(a.low, Is.LessThan(1.2f)); a.i.ahead = 0; a.Run(0.6f); Assert.AreEqual(1.6f, a.b.eye, 0.02f);
        a = new Walker(); a.Box(0, 1.76f, 4, 3, 1, 2); a.Box(-1.6f, 0.4f, 4, 1.1f, 0.4f, 2); a.Box(1.6f, 0.4f, 4, 1.1f, 0.4f, 2); a.At(0, 0, 0); a.i.ahead = 1; a.Run(8); Assert.That(a.b.feet.z, Is.GreaterThan(6), "through the duct"); Assert.That(a.low, Is.LessThan(0.7f)); a.i.ahead = 0; a.Run(0.8f); Assert.AreEqual(1.6f, a.b.eye, 0.02f);
    }

    [Test] public void Nobody_Stands_Up_Into_The_Ceiling()
    {
        var a = new Walker(); a.Box(0, 1.6f, 0, 3, 0.4f, 3); a.At(0, 0, 0); Assert.That(a.b.eye, Is.LessThan(1.2f)); a.i.jump = true; a.Run(0.5f); Assert.That(a.b.Head.y, Is.LessThan(1.2f));
    }

    [Test] public void A_Ladder_Goes_Up_Down_And_Lets_Go()
    {
        var a = new Walker(); a.Box(0, 2, 3, 3, 2, 1); Solid l = a.Box(0, 2.1f, 1.9f, 0.28f, 2.1f, 0.04f, "ladder", ColliderFlags.Climbable | ColliderFlags.SeeThrough); a.At(0, 0, 0.8f); a.i.ahead = 1; a.Run(1); Assert.AreEqual(WalkMode.Climb, a.b.mode); for (int k = 0; k < 300 && a.b.mode != WalkMode.Legs; k++) a.Run(a.dt); a.i.ahead = 0; a.Run(0.3f); Assert.That(a.b.feet.y, Is.EqualTo(4).Within(0.05f)); Assert.AreEqual(WalkMode.Legs, a.b.mode);
        a.At(0, 0, 0.8f); a.i.ahead = 1; a.Run(0.9f); float y = a.b.feet.y; Assert.That(y, Is.GreaterThan(0.6f)); a.i.ahead = -1; a.Run(0.3f); Assert.That(a.b.feet.y, Is.LessThan(y)); a.i = default; a.Run(0.5f); Assert.AreEqual(WalkMode.Climb, a.b.mode, "holds on by itself"); a.i.duck = true; a.Run(0.6f); Assert.AreEqual(WalkMode.Legs, a.b.mode); Assert.AreEqual(0, a.b.feet.y, 0.03f);
    }

    [Test] public void A_Pipe_Overhead_Carries()
    {
        var a = new Walker(false); a.Box(0, -0.5f, 0, 3, 0.5f, 1.2f, "floor"); a.Box(0, -0.5f, 8, 3, 0.5f, 2, "floor"); a.Box(0, -6, 4, 9, 0.5f, 9, "floor"); a.w.killY = -20; a.w.AddCapsule(new Vec3(0, 2.4f, -1), new Vec3(0, 2.4f, 8), 0.06f, SurfaceType.Metal, ColliderFlags.Climbable).role = "pipe"; a.At(0, 0, 0.4f); a.i.jump = true; a.Run(0.5f); a.i.jump = false; Assert.AreEqual(WalkMode.Hang, a.b.mode); a.i.ahead = 1; a.Run(3.4f); Assert.That(a.b.feet.z, Is.GreaterThan(6)); a.i = new WalkInput { duck = true }; a.Run(1); Assert.AreEqual(0, a.b.feet.y, 0.05f); Assert.That(a.b.feet.z, Is.GreaterThan(6));
    }

    [Test] public void Deep_Water_Is_Swum_And_Climbed_Out_Of()
    {
        var a = new Walker(false); a.Box(0, -3.5f, 0, 8, 0.5f, 8, "floor"); a.Box(0, -1.5f, -5, 8, 1.5f, 3, "floor"); a.Box(0, -1.5f, 6, 8, 1.5f, 2, "floor"); a.w.water.Add(new WaterVolume { min = new Vec3(-8, -3, -2), max = new Vec3(8, 0, 4), level = -0.3f }); a.At(0, 0, -3); a.i.ahead = 1; a.Run(1.6f); Assert.AreEqual(WalkMode.Swim, a.b.mode); a.i.ahead = 0; a.Run(1.5f); Assert.That(a.b.Head.y, Is.InRange(-0.35f, 0.1f), "floats"); a.i.pitch = 0.9f; a.i.ahead = 1; a.Run(0.6f); Assert.That(a.b.Head.y, Is.LessThan(-0.6f), "dives"); a.i.pitch = 0; a.i.jump = true; for (int k = 0; k < 300 && a.b.mode != WalkMode.Legs; k++) a.Run(a.dt); a.i = default; a.Run(0.3f); Assert.That(a.b.feet.y, Is.GreaterThanOrEqualTo(-0.02f)); Assert.AreEqual(WalkMode.Legs, a.b.mode);
    }

    [Test] public void A_Blow_Throws_And_A_Lift_Carries()
    {
        var a = new Walker().At(0, 0, 0); a.b.velocity = new Vec3(5, 2.5f, 0); a.b.thrown = 0.2f; a.Run(1); Assert.That(a.b.feet.x, Is.GreaterThan(1)); Assert.IsTrue(a.b.Grounded);
        a = new Walker(); Solid s = a.Box(0, 0.1f, 0, 1, 0.1f, 1, "platform", ColliderFlags.Moving); a.At(0, 0.2f, 0); for (int k = 0; k < 120; k++) { a.w.Move(s, s.center + new Vec3(0, 1 / 60f, 0), Quat.Identity); a.Run(a.dt); } Assert.That(a.b.feet.y, Is.EqualTo(2.2f).Within(0.05f)); for (int k = 0; k < 120; k++) { a.w.Move(s, s.center - new Vec3(0, 1 / 60f, 0), Quat.Identity); a.Run(a.dt); } Assert.That(a.b.feet.y, Is.EqualTo(0.2f).Within(0.05f));
    }
}
}
