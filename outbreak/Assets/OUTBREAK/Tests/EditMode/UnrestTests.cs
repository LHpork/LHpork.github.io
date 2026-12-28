using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
/// <summary>What the building itself does: things swing and come to rest, loose things rattle, and old marks are where they were left.</summary>
public class UnrestTests
{
    static Unrest In(string level, out MatchWorld w) { var air = new Particles(); w = new MatchWorld(Levels.Get(level)); air.Enter(w); var u = new Unrest(air); u.Enter(w); return u; }
    static readonly string[] levels = { "ward", "site09", "under", "relay", "bloom", "quarters", "core" };

    [Test] public void Things_Hang_From_Ceilings_And_Touch_Nothing()
    {
        foreach (string id in levels)
        {
            Unrest u = In(id, out MatchWorld w); Assert.That(u.hangings.Count, Is.InRange(8, Unrest.Most), id); foreach (Unrest.Hanging h in u.hangings) { Room r = w.level.rooms[h.room]; Assert.IsTrue(File.Exists(Path.Combine(Baked.Resources, "Things", h.mesh + ".bytes")), h.mesh); Assert.IsTrue(w.world.Raycast(h.at + Vec3.Down * 0.1f, h.at + Vec3.Up * 0.1f, out _, ColliderFlags.Minor), "it hangs from something"); Assert.IsFalse(w.world.Raycast(h.at + Vec3.Down * 0.05f, h.Tip, out _, ColliderFlags.Minor), id + " " + r.name); Assert.That(h.Tip.y - r.box.min.y, Is.GreaterThan(1.6f), "above everybody's head"); }
            Unrest again = In(id, out _); Assert.IsTrue(u.hangings.Select(h => h.at).SequenceEqual(again.hangings.Select(h => h.at)), "always in the same places");
        }
    }
    [Test] public void What_Is_Pushed_Swings_And_Comes_To_Rest()
    {
        Unrest u = In("under", out MatchWorld w); Unrest.Hanging h = u.hangings[0]; Pose me = Pose.At(h.at + new Vec3(2, -1.4f, 0), 0); Vec3 rest = h.Tip; u.Shake(h.at + new Vec3(1.5f, -2, 0), 1.2f, 10); float far = 0; for (int i = 0; i < 72 * 3; i++) { u.Update(null, me, -1, 1 / 72f); far = Math.Max(far, Vec3.Distance(h.Tip, rest)); Assert.IsTrue(h.Tip.IsFinite); } Assert.That(far, Is.InRange(0.04f, 0.9f)); for (int i = 0; i < 72 * 30; i++) u.Update(null, me, -1, 1 / 72f); far = 0; for (int i = 0; i < 200; i++) { u.Update(null, me, -1, 1 / 72f); far = Math.Max(far, Vec3.Distance(h.Tip, rest)); } Assert.That(far, Is.LessThan(0.03f), "almost still again");
    }
    [Test] public void A_Hand_Can_Set_It_Swinging_At_Any_Frame_Rate()
    {
        foreach (int fps in new[] { 30, 72, 120 }) { Unrest u = In("under", out MatchWorld w); int heard = 0; u.heard = (s, at, l, f, p) => heard++; Unrest.Hanging h = u.hangings[0]; Vec3 rest = h.Tip; Pose me = Pose.At(h.at + new Vec3(0.6f, -1.6f, 0), 0); float far = 0; for (int i = 0; i < fps * 2; i++) { float t = i / (float)fps; me.left = rest + new Vec3(0.4f - Math.Min(t, 0.7f) * 1.1f, 0.1f, 0); me.right = me.head; u.Update(null, me, -1, 1f / fps); far = Math.Max(far, Vec3.Distance(h.Tip, rest)); } Assert.That(far, Is.InRange(0.08f, 1.6f), fps + " fps"); Assert.That(heard, Is.InRange(1, 6), "one hears it, but not all the time"); }
    }
    [Test] public void Heavy_Steps_Rattle_What_Is_Loose_And_Light_Ones_Do_Not()
    {
        float Walk(Creature c) { Unrest u = In("quarters", out MatchWorld w); var m = new Match(new MatchRules { events = false }, new Balance(), 5); Actor a = m.Join(0, "P", false); a.used = true; a.life = Life.Active; a.team = Team.Infected; a.creature = c; Vec3 at = w.level.Find("STREET").box.Center.WithY(1); float most = 0; for (int i = 0; i < 72 * 4; i++) { a.pose = Pose.At(at + new Vec3(0, 0, i / 72f * 1.6f), 0); a.pose.velocity = new Vec3(0, 0, 1.6f); u.Update(m.state, Pose.At(at, 0), 3, 1 / 72f); most = Math.Max(most, u.Tremble(a.pose.head + new Vec3(1.5f, 0, 0), 1).Length); } return most; } Assert.That(Walk(Creature.Brute), Is.InRange(0.0003f, 0.012f)); Assert.AreEqual(0, Walk(Creature.Stalker));
    }
    [Test] public void Old_Marks_Lie_Where_They_Were_And_Are_Not_Pushed_Out_By_New_Ones()
    {
        var w = new MatchWorld(Levels.Get("quarters")); var air = new Particles(); air.Enter(w); var r = new Remains(air); r.Enter(w); Vec3 at = w.level.Find("STREET").box.Center.WithY(0.9f); var scars = new List<WorldMark> { new WorldMark { what = Change.Remains, at = at, detail = (byte)Creature.Stalker, when = 10 }, new WorldMark { what = Change.Burnt, at = at + new Vec3(2.9f, 0.4f, 1), when = 10 }, new WorldMark { what = Change.Stain, at = at + new Vec3(0, 0, 3), when = 4000 } }; r.Old(scars, 4100); int n = r.Count; Assert.That(n, Is.InRange(4, 8), "a pool, what grows on it, soot, a stain"); var parts = new List<Part>(); r.Parts(_ => true, parts); Assert.AreEqual(2, parts.Count);
        var into = new PuffPoint[Remains.Marks * 4]; for (int i = 0; i < 30; i++) r.Update(null, 1 / 30f); int before = r.Draw(at + new Vec3(0, 0.6f, 0), into, 0, Remains.Marks); Assert.AreEqual(n, before); for (int i = 0; i < 600; i++) r.Soot(at, Vec3.Up, 0.1f); for (int i = 0; i < 9000; i++) r.Update(null, 1 / 30f); Assert.AreEqual(n, r.Draw(at + new Vec3(0, 0.6f, 0), into, 0, Remains.Marks), "the old ones are still there when the new ones have gone"); r.Enter(w); r.amount = 0; r.Old(scars, 4100); Assert.AreEqual(0, r.Count);
    }
    [Test] public void Light_Comes_Back_Room_By_Room()
    {
        using var h = new Headset(); var s = new Stage(h.g); void Fetch(string id) => s.Enter(id, ProbeFile.Read(File.ReadAllBytes(Path.Combine(Baked.Resources, "Levels", id, "probes.bytes"))), LevelInfo.Parse(File.ReadAllText(Path.Combine(Baked.Resources, "Levels", id, "info.json")))); h.g.Moved += Fetch; Fetch(h.g.place.level.id); h.g.settings.reducedFlashes = false; h.g.Go(1, Difficulty.Normal, false, true); Assert.IsTrue(h.Until(() => h.g.InMatch, 12)); h.Run(3); Zone z = Zone.Security; int[] rooms = h.g.place.level.rooms.Where(r => r.zone == z).Select(r => r.id).ToArray(); MatchState real = h.g.Hosted.state; real.Power(z, false); h.Run(3); Assert.That(rooms.Max(i => s.power[i]), Is.LessThan(0.05f)); real.Power(z, true); var lit = new float[rooms.Length]; for (int i = 0; i < 60 * 5; i++) { h.Frame(); for (int k = 0; k < rooms.Length; k++) if (lit[k] == 0 && s.power[rooms[k]] > 0.95f) lit[k] = i / 60f; } Assert.IsTrue(lit.All(t => t > 0)); Assert.That(lit.Max() - lit.Min(), Is.InRange(0.3f, 3f), "not all at once");
    }
}
}
