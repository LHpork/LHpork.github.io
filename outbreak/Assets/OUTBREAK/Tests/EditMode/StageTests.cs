using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
/// <summary>The last step before the graphics card and the loudspeakers: is everything that is handed over whole, lit, and in its place?</summary>
public class StageTests
{
    static byte[] Load(params string[] p) => File.ReadAllBytes(Path.Combine(new[] { Baked.Resources }.Concat(p).ToArray()));
    static Stage Watch(Headset h)
    {
        var s = new Stage(h.g); void Fetch(string id) => s.Enter(id, ProbeFile.Read(Load("Levels", id, "probes.bytes")), LevelInfo.Parse(File.ReadAllText(Path.Combine(Baked.Resources, "Levels", id, "info.json")))); h.g.Moved += Fetch; Fetch(h.g.place.level.id); return s;
    }
    static void Whole(Stage s, Game g)
    {
        int n = s.parts.Count; for (int i = 0; i < n; i++) { Part p = s.parts[i]; Assert.IsTrue(p.at.IsFinite && p.turn.IsFinite && p.lamp.IsFinite, p.mesh); Assert.That(s.partRoom[i], Is.InRange(0, s.power.Length - 1)); for (int k = 0; k < 18; k++) Assert.That(s.partLight[i * 18 + k], Is.InRange(0f, 60f), p.mesh); }
        foreach (BodyShot b in s.bodies) if (b.shown) { Assert.That(b.count, Is.InRange(20, BodyShot.Most)); for (int k = 0; k < b.count * 12; k++) Assert.That(Math.Abs(b.bones[k]), Is.LessThan(400f)); }
        foreach (float p in s.power) Assert.That(p, Is.InRange(0f, 1f)); Assert.That(s.exposure, Is.InRange(0.5f, 3f)); Assert.That(s.fog, Is.InRange(0.005f, 0.6f)); for (int i = 0; i < Stage.Lamps; i++) Assert.IsTrue(s.lampColor[i].IsFinite && !float.IsNaN(s.lampAt[i].x)); for (int i = 0; i < s.puffCount * 4; i++) Assert.IsFalse(float.IsNaN(s.puffs[i].x + s.puffs[i].y + s.puffs[i].z));
    }

    [Test] public void A_Match_Is_Ready_To_Be_Drawn_At_Every_Moment()
    {
        using var h = new Headset(); Stage s = Watch(h); h.Run(1); Whole(s, h.g); Assert.That(s.bodies.Count(b => b.shown), Is.GreaterThanOrEqualTo(1), "one sees one's own arms"); Assert.IsTrue(s.bodies[Math.Max(0, h.g.Seat)].own); Assert.That(s.parts.Count, Is.GreaterThan(0));
        h.g.Solo(GameMode.Outbreak); Assert.IsTrue(h.Until(() => h.g.InMatch, 12), "a match begins"); h.Run(1); Assert.That(s.info.eyes.Length, Is.EqualTo(h.g.place.level.rooms.Count)); int lamps = 0, most = 0, dark = 0; for (int i = 0; i < 60 * 60 && h.g.InMatch; i++) { h.Frame(); if (i % 20 == 0) { Whole(s, h.g); most = Math.Max(most, s.parts.Count); lamps = Math.Max(lamps, s.lampAt.Count(l => l.w > 0)); if (s.power.Any(p => p < 0.5f)) dark++; } }
        Assert.That(most, Is.InRange(10, 256)); Assert.That(lamps, Is.GreaterThan(0)); TestContext.WriteLine($"{most} things at most, {lamps} lamps at most, dark rooms in {dark} of 180 looks");
    }
    [Test] public void A_Matrix_Puts_A_Bone_Where_It_Belongs()
    {
        var r = new Rng(3); for (int i = 0; i < 50; i++) { Quat q = Quat.Euler(r.Range(-2f, 2f), r.Range(-3f, 3f), r.Range(-2f, 2f)); Vec3 p = r.InsideUnitSphere() * 5, rest = r.InsideUnitSphere(), s = new Vec3(r.Range(0.5f, 2f), 1, r.Range(0.5f, 1.5f)), v = r.InsideUnitSphere(); var m = new float[24]; Stage.Matrix(p, q, s, rest, m, 12); Vec3 want = p + q * (v - rest).Mul(s), got = new Vec3(m[12] * v.x + m[13] * v.y + m[14] * v.z + m[15], m[16] * v.x + m[17] * v.y + m[18] * v.z + m[19], m[20] * v.x + m[21] * v.y + m[22] * v.z + m[23]); Assert.That(Vec3.Distance(want, got), Is.LessThan(1e-3f)); }
    }

    // ---- ears

    const int Rate = 48000;
    static float[] Noise(int n, uint seed = 5) { var r = new Rng(seed); var d = new float[n * 2]; for (int i = 0; i < n; i++) d[i * 2] = d[i * 2 + 1] = r.Range(-0.3f, 0.3f); return d; }
    static (float l, float r, float highL, float highR, int lag) Hear(Vec3 way, float muffle = 0)
    {
        const int N = 512, blocks = 40; var ear = new EarPath(); float[] all = Noise(N * blocks), outs = new float[all.Length]; for (int b = 0; b < blocks; b++) { ear.Aim(way, 1, muffle, 0, false, Rate); var d = new float[N * 2]; Array.Copy(all, b * N * 2, d, 0, N * 2); ear.Run(d, 2, Rate, null); Array.Copy(d, 0, outs, b * N * 2, N * 2); }
        float Sum(int c, bool high) { double e = 0; for (int i = 2000; i < N * blocks; i++) { float x = outs[i * 2 + c]; if (high) x -= outs[(i - 1) * 2 + c]; e += x * x; } return (float)Math.Sqrt(e / (N * blocks - 2000)); }
        int best = 0; double top = -1; for (int lag = -45; lag <= 45; lag++) { double c = 0; for (int i = 4000; i < 16000; i++) c += outs[i * 2] * outs[(i + lag) * 2 + 1]; if (c > top) { top = c; best = lag; } } return (Sum(0, false), Sum(1, false), Sum(0, true), Sum(1, true), best);
    }
    [Test] public void Ears_Tell_Where_A_Sound_Comes_From()
    {
        var right = Hear(new Vec3(3, 0, 0)); Assert.That(right.r, Is.GreaterThan(right.l * 1.4f)); Assert.That(right.highR / right.r, Is.GreaterThan(right.highL / right.l * 1.2f), "the head takes the high notes"); Assert.That(right.lag, Is.InRange(-36, -24), "0.5 to 0.75 ms sooner at the near ear");
        var left = Hear(new Vec3(-3, 0, 0)); Assert.That(left.l, Is.EqualTo(right.r).Within(0.01f)); Assert.That(left.lag, Is.InRange(24, 36)); var ahead = Hear(new Vec3(0, 0, 3)); Assert.That(ahead.l, Is.EqualTo(ahead.r).Within(0.001f)); Assert.That(ahead.lag, Is.EqualTo(0));
        var wall = Hear(new Vec3(0, 0, 3), 0.9f); Assert.That(wall.highL / wall.l, Is.LessThan(ahead.highL / ahead.l * 0.4f), "walls take the high notes"); var up = Hear(new Vec3(0, 3, 0.1f)); Assert.That(Math.Abs(up.highL / up.l / (ahead.highL / ahead.l) - 1), Is.GreaterThan(0.006f), "above is not ahead");
    }
    [Test] public void A_Room_Rings_And_Falls_Silent_And_Nothing_Tears()
    {
        var hall = new Hall(); var top = new Ceiling(); float Tail(float echo) { hall = new Hall(); hall.Set(echo, false, Rate); var room = new float[1024]; room[0] = 1; double late = 0; for (int b = 0; b < 200; b++) { var d = new float[2048]; hall.Run(room, d, 2); foreach (float x in d) { Assert.IsFalse(float.IsNaN(x)); Assert.That(Math.Abs(x), Is.LessThan(2f)); if (b > 20 && b < 60) late += x * x; if (b > 190) Assert.That(Math.Abs(x), Is.LessThan(0.02f)); } } return (float)late; }
        Assert.That(Tail(0.9f), Is.GreaterThan(Tail(0.1f) * 20)); var loud = new float[4096]; for (int i = 0; i < 2048; i++) loud[i * 2] = loud[i * 2 + 1] = 6 * (float)Math.Sin(i * 0.05); loud[100] = float.NaN; for (int i = 0; i < 5; i++) { var d = (float[])loud.Clone(); top.Run(d, 2, Rate); foreach (float x in d) Assert.That(Math.Abs(x), Is.LessThan(1f)); }
        var quiet = new float[4096]; for (int i = 0; i < 4096; i++) quiet[i] = 0.2f * (float)Math.Sin(i * 0.03); var same = (float[])quiet.Clone(); new Ceiling().Run(same, 2, Rate); Assert.That(same, Is.EqualTo(quiet).Within(1e-5f), "what is not too loud is left alone");
    }
}
}
