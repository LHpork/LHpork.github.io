using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
    /// <summary>The body of whoever plays with keyboard and mouse: how its legs carry it, and that nobody with a headset ever gets it.</summary>
    public class LegsTests
    {
        static readonly Bone[] person = Bones("person"), subject = Bones("subject"); static Bone[] Bones(string n) => FigureFile.Read(File.ReadAllBytes(Path.Combine(Baked.Resources, "Bodies", n + ".bytes"))).bones;
        static BodyRig Rig() => new BodyRig(person, Creature.None, true) { floor = (p, d) => p.y >= 0 && p.y - d <= 0 ? 0 : float.NaN };
        static Vec3 Sole(BodyRig r, int s) { int i = r.Index("foot" + "LR"[s]); return r.place[i] + Vec3.Down * (person[i].rest.y + 0.8f); }
        static void Go(BodyRig r, ref Pose p, float dt, Vec3 l, Vec3 h) { p.head += p.velocity * dt; p.left = p.head + l; p.right = p.head + h; r.Update(p, new BodyLook { life = Life.Active, turning = -1 }, dt); foreach (Vec3 v in r.place) Assert.That(v.IsFinite); }
        static readonly Vec3 left = new Vec3(-0.3f, -0.68f, 0.12f), right = new Vec3(0.3f, -0.68f, 0.12f);
        static Pose At(float tall, float high = 0) { Pose p = Pose.At(new Vec3(0, tall + high, 0), 0); p.tall = tall; return p; }

        [Test] public void The_same_from_the_ribs_up_so_that_visor_and_hats_fit() { foreach (string n in new[] { "head", "chest", "armL", "armR", "handL", "handR" }) Assert.That(Array.Find(person, b => b.name == n).rest, Is.EqualTo(Array.Find(subject, b => b.name == n).rest), n); }

        [Test] public void Stands_with_both_soles_on_the_ground()
        {
            BodyRig r = Rig(); Pose p = At(1.6f); for (int i = 0; i < 120; i++) Go(r, ref p, 1 / 60f, left, right); for (int s = 0; s < 2; s++) { Assert.That(Sole(r, s).y, Is.EqualTo(0).Within(0.02f)); Assert.That(Sole(r, s).FlatLength, Is.LessThan(0.25f)); } Assert.That(r.place[r.Index("pelvis")].y, Is.InRange(0.85f, 1.05f));
        }

        [TestCase(2.9f)] [TestCase(5.3f)] [TestCase(-2.3f)] public void Walks_with_one_foot_after_the_other_and_does_not_skate(float pace)
        {
            BodyRig r = Rig(); Pose p = At(1.6f); p.velocity = new Vec3(0, 0, pace); int[] lifts = new int[2]; bool[] up = new bool[2]; float slid = 0, stood = 0; var was = new Vec3[2]; for (int i = 0; i < 360; i++)
            {
                Go(r, ref p, 1 / 60f, left, right); for (int s = 0; s < 2; s++) { Vec3 f = Sole(r, s); Assert.That(f.y, Is.GreaterThan(-0.06f)); if (i > 60) { if (f.y > 0.05f && !up[s]) { up[s] = true; lifts[s]++; } else if (f.y < 0.03f) { if (!up[s]) { slid += Vec3.FlatDistance(f, was[s]); stood += Math.Abs(pace) / 60; } up[s] = false; } } was[s] = f; }
            }
            Assert.That(lifts[0], Is.InRange(5, 20)); Assert.That(Math.Abs(lifts[0] - lifts[1]), Is.LessThanOrEqualTo(1)); Assert.That(slid, Is.LessThan(stood * 0.45f), "the feet slide"); TestContext.WriteLine($"{pace}: {lifts[0]} and {lifts[1]} steps, slides {slid / stood:0.00}");
        }

        [Test] public void Crouches_with_bent_knees_and_crawls_on_them()
        {
            BodyRig r = Rig(); Pose p = At(1); for (int i = 0; i < 120; i++) Go(r, ref p, 1 / 60f, new Vec3(-0.25f, -0.4f, 0.25f), new Vec3(0.25f, -0.4f, 0.25f)); Assert.That(r.place[r.Index("pelvis")].y, Is.LessThan(0.65f)); Assert.That(Sole(r, 0).y, Is.EqualTo(0).Within(0.04f)); Vec3 knee = r.place[r.Index("shinL")]; Assert.That(knee.z, Is.GreaterThan(r.place[r.Index("thighL")].z + 0.15f));
            p.tall = 0.45f; p.head = p.head.WithY(0.45f); p.velocity = new Vec3(0, 0, 1.2f); for (int i = 0; i < 120; i++) Go(r, ref p, 1 / 60f, new Vec3(-0.2f, -0.4f, 0.2f), new Vec3(0.2f, -0.4f, 0.2f)); for (int s = 0; s < 2; s++) { Assert.That(r.place[r.Index("shin" + "LR"[s])].y, Is.InRange(0.0f, 0.2f)); Assert.That(r.place[r.Index("foot" + "LR"[s])].z, Is.LessThan(p.head.z - 0.6f)); }
        }

        [Test] public void Others_are_told_how_tall_one_stands()
        {
            Pose p = At(1.6f), q = default, small = Pose.At(new Vec3(0, 0.8f, 0), 0); Wire w = Wire.Writer(); p.Io(w); q.Io(Wire.Reader(w.ToArray())); Assert.That(q.tall, Is.EqualTo(1.6f).Within(0.01f)); Assert.That(q.Low.y, Is.LessThan(1)); w = Wire.Writer(); small.Io(w); q.Io(Wire.Reader(w.ToArray())); Assert.That(q.tall, Is.Zero); Assert.That(q.Low, Is.EqualTo(q.head), "a headset is where its head is");
        }

        [Test] public void The_mesh_changes_with_the_player_and_never_for_a_headset()
        {
            Bone[] Get(Creature k) => (int)k == Cast.Upright ? person : subject; var w = new MatchWorld(Levels.Get("lobby"), MatchWorld.Graph("lobby")); var c = new Cast(Get); c.Enter(w); var talk = new float[MatchState.Players]; Pose p = Pose.At(new Vec3(0, 1.6f, 0), 0); c.Lobby(null, p, 0, 0, 0, talk, 0, 0.016f); Assert.That(c.all[0].Mesh, Is.EqualTo(0));
            p.tall = 1.6f; c.Lobby(null, p, 0, 0, 0, talk, 0, 0.016f); Assert.That(c.all[0].Mesh, Is.EqualTo(Cast.Upright)); p.tall = 0; c.Lobby(null, p, 0, 0, 0, talk, 0, 0.016f); Assert.That(c.all[0].Mesh, Is.EqualTo(0));
        }
    }
}
