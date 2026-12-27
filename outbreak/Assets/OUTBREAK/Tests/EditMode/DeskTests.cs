using System;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
/// <summary>Without a headset the same arms are moved by keys and a mouse.</summary>
public class DeskTests
{
    static float Walk(DeskInput d, float seconds, float hz, out Vec3 way, out float top)
    {
        var world = HandScript.Floor(); var body = new ArmLocomotion(world); var desk = new DeskRig(); float dt = 1 / hz; body.Update(dt, desk.Step(default, dt).body); body.Teleport(new Vec3(0, 0.95f, 0), 0); for (float t = 0; t < 0.5f; t += dt) body.Update(dt, desk.Step(default, dt).body); Vec3 from = body.head; top = 0; for (float t = 0; t < seconds; t += dt) { body.Update(dt, desk.Step(d, dt).body); top = Math.Max(top, body.head.y); } way = body.head - from; return way.FlatLength / seconds;
    }
    [Test] public void Keys_Walk_With_The_Arms([Values(45f, 72f, 144f)] float hz)
    {
        float v = Walk(new DeskInput { ahead = 1 }, 4, hz, out Vec3 w, out _); Assert.That(v, Is.InRange(2.0f, 7.5f)); Assert.That(w.z, Is.GreaterThan(Math.Abs(w.x) * 8)); Walk(new DeskInput { side = 1 }, 3, hz, out w, out _); Assert.That(w.x, Is.GreaterThan(2)); Walk(new DeskInput { ahead = -1 }, 3, hz, out w, out _); Assert.That(w.z, Is.LessThan(-2)); Assert.That(Walk(default, 3, hz, out _, out _), Is.LessThan(0.05f)); Walk(new DeskInput { jump = true, ahead = 1 }, 2, hz, out _, out float top); Assert.That(top, Is.GreaterThan(1.15f)); TestContext.WriteLine($"{v:0.0} m/s, jump to {top:0.00}");
    }
}
}
