using System;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
/// <summary>The animals that magic calls: their bodies are there, and they move as animals do.</summary>
public class FamiliarTests
{
    static Bone[] Bones(Wild k) => Headset.Bones((Creature)k);

    [Test] public void Every_Animal_Has_A_Body_That_Can_Be_Drawn([Values] Wild kind)
    {
        Bone[] b = Bones(kind); Assert.LessOrEqual(b.Length, BodyShot.Most); for (int i = 0; i < b.Length; i++) Assert.Less(b[i].parent, i); var f = new Familiar(); f.Begin(kind, b, 1, 3); Assert.AreEqual(Familiar.Names[(int)kind - Familiar.First], kind.ToString().ToLowerInvariant());
        for (float t = 0; t < 6; t += 0.05f)
        {
            if (kind <= Wild.Wolf) f.Gallop(new Vec3(t, 0, 0), Vec3.Right, t, 1, 20); else if (kind == Wild.Shade) f.Hang(new Vec3(0, 2, 0), Vec3.Forward, new Vec3(Mathx.Sin(t), 0, 0), t, 0.5f + 0.5f * Mathx.Sin(t)); else f.Fly(new Vec3(0, 2, t), new Vec3(0.1f, 0.3f, 1), t * 2, 1, 20, 10, t);
            for (int i = 0; i < b.Length; i++) { Vec3 p = f.place[i]; Quat q = f.turn[i]; Assert.IsFalse(float.IsNaN(p.x + p.y + p.z + q.x + q.y + q.z + q.w)); Assert.AreEqual(1, q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w, 0.01f); if (b[i].parent >= 0) Assert.AreEqual(Vec3.Distance(b[i].rest, b[b[i].parent].rest), Vec3.Distance(p, f.place[b[i].parent]), 0.01f, "no bone grows or shrinks"); }
        }
    }

    [Test] public void Hooves_Meet_The_Floor_And_Do_Not_Slide_On_It([Values(Wild.Horse, Wild.Stag, Wild.Wolf)] Wild kind)
    {
        var f = new Familiar(); Bone[] b = Bones(kind); f.Begin(kind, b, 1, 1); string[] foot = { "toeL", "toeR", "heelL", "heelR" }; var was = new Vec3[4]; const int Steps = 200; float slid = 0; int down = 0; float low = 9, high = 0;
        for (int n = 0; n <= Steps * 2; n++)
        {
            float round = n / (float)Steps; f.Gallop(new Vec3(0, 0, round * Familiar.Stride), Vec3.Forward, round, 1); float least = 9;
            for (int i = 0; i < 4; i++) { int k = f.Index(foot[i]); Vec3 p = f.On(foot[i], new Vec3(b[k].rest.x, 0, b[k].rest.z + 0.025f)); least = Math.Min(least, p.y); if (n > 0 && p.y < 0.03f && was[i].y < 0.03f) { slid += Math.Abs(p.z - was[i].z) * Steps / Familiar.Stride; down++; } was[i] = p; }
            low = Math.Min(low, least); high = Math.Max(high, least);
        }
        TestContext.Progress.WriteLine($"{kind}: the lowest foot {low:0.000} to {high:0.000} m, slides at {slid / down:0.00} of its speed"); Assert.Greater(low, -0.04f); Assert.Less(high, 0.12f); Assert.Less(slid / down, 0.45f);
    }

    [Test] public void A_Body_That_Has_Not_Been_Fetched_Yet_Breaks_Nothing()
    {
        using var s = new Sitting(); s.Go(1); var all = s.g.files.bones; s.g.files.bones = k => (int)k >= Familiar.First ? null : all(k); Cast(s); Assert.AreEqual(0, s.g.magic.called); s.g.files.bones = all; Cast(s); Assert.Greater(s.g.magic.called, 0, "and then they come");
    }
    static void Cast(Sitting s) { Match m = s.g.Run.m; Actor me = s.g.Run.me; m.Teach(me, ArtInfo.Total(250), new byte[ArtInfo.Count], (byte)MageRank.God); if (me.wand == 0) m.Apply(me.index, new Command { kind = CommandKind.Wand, hand = 1, target = 1 }); me.mana = ArtInfo.Mana(250); Array.Clear(me.rests, 0, me.rests.Length); m.Apply(me.index, new Command { kind = CommandKind.Art, hand = me.wand - 1, target = (int)Art.FrozenApocalypse, position = me.pose.Hand(me.wand - 1), direction = Vec3.Forward }); for (int i = 0; i < 120; i++) { s.Frame(); s.g.magic.Build(s.g.State, s.g.body.pose, 1 / 60f); if (s.g.magic.called > 0) return; } }
}
}
