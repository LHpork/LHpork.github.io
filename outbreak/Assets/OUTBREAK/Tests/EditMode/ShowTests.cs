using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
/// <summary>What is seen: bodies that keep to the hands they are given, pictures and meshes that exist, rooms that are there when one looks at them.</summary>
public class ShowTests
{
    static readonly string[] Names = { "subject", "stalker", "howler", "brute", "spore" }; static string Dir => Path.Combine(Baked.Resources);
    static byte[] Load(params string[] p) => File.ReadAllBytes(Path.Combine(new[] { Dir }.Concat(p).ToArray()) + ".bytes");
    static Pose Standing(float t, float head = 1.0f) => new Pose { head = new Vec3((float)Math.Sin(t) * 0.5f, head, t * 0.8f), left = new Vec3((float)Math.Sin(t) * 0.5f - 0.45f, head - 0.35f + (float)Math.Sin(t * 5) * 0.3f, t * 0.8f + 0.35f + (float)Math.Cos(t * 5) * 0.4f), right = new Vec3((float)Math.Sin(t) * 0.5f + 0.45f, head - 0.35f - (float)Math.Sin(t * 5) * 0.3f, t * 0.8f + 0.35f - (float)Math.Cos(t * 5) * 0.4f), velocity = new Vec3((float)Math.Cos(t) * 0.5f, 0, 0.8f), headRot = Quat.Euler((float)Math.Sin(t * 2) * 0.5f, (float)Math.Sin(t * 0.7f), (float)Math.Sin(t * 3) * 0.2f), leftRot = Quat.Euler(0.6f, 0.2f, 0.8f), rightRot = Quat.Euler(0.6f, -0.2f, -0.8f), flags = 16 };

    [Test] public void Bodies_Keep_To_Head_And_Hands([Values(0, 1, 2, 3, 4)] int kind)
    {
        FigureFile f = FigureFile.Read(Load("Bodies", Names[kind])); Assert.That(f.armCorners, Is.GreaterThan(300).And.LessThan(f.corners)); var rig = new BodyRig(f.bones, (Creature)kind) { floor = (p, d) => p.y > 0 && p.y - d < 0 ? 0 : float.NaN }; float off = 0, sole = 9; int[] arm = { rig.Index("armL"), rig.Index("foreL"), rig.Index("handL") };
        foreach (Act act in Enum.GetValues(typeof(Act))) foreach (Life life in new[] { Life.Active, Life.Downed, Life.Turning })
        {
            for (int i = 0; i < 60; i++)
            {
                float t = i / 30f; Pose p = Standing(t); if (life == Life.Downed) { p.head = p.head.WithY(0.4f); p.left = p.left.WithY(0.05f); p.right = p.right.WithY(0.05f); } rig.Update(p, new BodyLook { kind = (Creature)kind, life = life, act = act, actTime = t, actLength = 2, turning = life == Life.Turning ? t : -1, fear = t / 2, talk = 0.5f }, 1 / 30f);
                for (int b = 0; b < f.bones.Length; b++) { Assert.IsTrue(rig.place[b].IsFinite && rig.turn[b].IsFinite && rig.scale[b].IsFinite, $"{f.bones[b].name} in {act}"); Assert.That((rig.place[b] - p.head).Length, Is.LessThan(2.6f), $"{f.bones[b].name} in {act}"); }
                float reach = (p.left - p.head).Length; if (reach < 1.0f && act != Act.Stunned) off = Math.Max(off, (rig.place[arm[2]] - (p.left - p.leftRot * Vec3.Forward * 0.05f)).Length); Vec3 upper = rig.place[arm[1]] - rig.place[arm[0]], along = rig.turn[arm[0]] * Vec3.Right * -1; Assert.That(Vec3.Dot(upper.Normalized, along), Is.GreaterThan(0.98f), "the arm points where its bone points"); if (life == Life.Active) sole = Math.Min(sole, rig.place[rig.Index("footL")].y);
            }
        }
        Assert.That(off, Is.LessThan(0.04f), "the wrist belongs where the hand is"); Assert.That(sole, Is.GreaterThan(-0.02f), "feet stay above the floor");
    }

    [Test] public void Everything_That_Can_Be_Shown_Has_A_Mesh()
    {
        var names = new HashSet<string>(Directory.GetFiles(Path.Combine(Dir, "Things"), "*.bytes").Select(Path.GetFileNameWithoutExtension)); var missing = new SortedSet<string>();
        foreach (string id in new[] { "site09", "lobby", "training" })
        {
            LevelDef l = Levels.Get(id); var m = new Match(new MatchRules { level = id }, null, 1); var parts = new List<Part>(); foreach (bool broken in new[] { false, true }) for (int i = 0; i < l.devices.Count; i++) { m.state.devices[i].Set(DeviceFlags.Broken, broken); if (l.devices[i].kind == DeviceKind.GrowthNode) m.state.devices[i].value = 1; ThingShow.Device(l, m.state, i, l.devices[i].position, 1, parts); }
            foreach (Part p in parts) { Assert.IsTrue(p.at.IsFinite && p.turn.IsFinite, p.mesh); if (p.mesh != "glass" && !names.Contains(p.mesh)) missing.Add(p.mesh); }
            foreach (Room r in l.rooms) { string f = Path.Combine(Dir, "Levels", id, r.name + ".bytes"); if (!File.Exists(f)) missing.Add(f); }
            Assert.That(ProbeFile.Read(Load("Levels", id, "probes")), Is.Not.Null);
        }
        foreach (ItemKind k in Enum.GetValues(typeof(ItemKind))) if (k != ItemKind.None && !names.Contains(k.ToString())) missing.Add(k.ToString()); for (int i = 1; i < Cosmetics.Of(LookSlot.Head).Count; i++) if (!names.Contains("head" + i)) missing.Add("head" + i); for (int i = 1; i < Cosmetics.Of(LookSlot.Back).Count; i++) if (!names.Contains("back" + i)) missing.Add("back" + i);
        Assert.That(missing, Is.Empty); foreach (string n in names) ModelFile.Read(Load("Things", n));
    }

    [TestCase("site09"), TestCase("sector12")] public void Rooms_One_Can_See_Into_Are_Drawn(string id)
    {
        LevelDef l = Levels.Get(id); CollisionWorld w = l.BuildWorld(out _); var sight = new Sight(l, _ => 0); var r = new Rng(5); int rays = 0, sum = 0, looks = 0, most = 0;
        foreach (Room room in l.rooms) for (int k = 0; k < 9; k++)
        {
            Vec3 e = room.box.min + (room.box.max - room.box.min).Mul(new Vec3(r.Range(0.2f, 0.8f), 0, r.Range(0.2f, 0.8f))) + Vec3.Up * 1.1f; if (l.RoomAt(e) != room || !w.Free(e, 0.1f)) continue; Vec3 f = (Quat.FromYaw(r.Range(0, 6.28f)) * Vec3.Forward + Vec3.Up * (k % 3 - 1) * 0.7f).Normalized; int n = sight.Look(e, f, 0.95f); sum += n; looks++; most = Math.Max(most, n);
            for (int i = 0; i < 60; i++) { Vec3 d = (f + r.InsideUnitSphere() * 0.9f).Normalized; if ((float)Math.Acos(Vec3.Dot(d, f)) > 0.8f) continue; Vec3 to = e + d * 40; if (w.Raycast(e, to, out Hit h, ColliderFlags.SeeThrough)) to = h.position - d * 0.05f; Room s = l.RoomAt(to); if (s == null) continue; rays++; Assert.IsTrue(sight.seen[s.id], $"from {room.name} {e} one sees {s.name} at {to}, but it is not drawn"); }
        }
        Assert.That(rays, Is.GreaterThan(5000)); TestContext.WriteLine($"{looks} looks: {sum / (float)looks:0.0} rooms on average, {most} at most, {rays} rays"); Assert.That(sum / (float)looks, Is.LessThan(16));
    }
}
}
