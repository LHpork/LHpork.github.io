using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
/// <summary>What rooms take on: water, growth, shadows, currents. Only looks, but they must stay few, finite and where they belong.</summary>
public class TracesTests
{
    static readonly string[] levels = { "ward", "site09", "under", "relay", "bloom", "quarters", "core" }; static readonly Func<int, bool> all = _ => true; static readonly BodyShot[] nobody = new BodyShot[0];
    static Traces In(string level, out MatchWorld w, out Particles air, out Remains r) { air = new Particles(); w = new MatchWorld(Levels.Get(level)); air.Enter(w); r = new Remains(air); r.Enter(w); var t = new Traces(air, r); t.Enter(w); return t; }
    static void Whole(Traces t) { Assert.That(t.spots, Is.InRange(0, Traces.Spots)); Assert.That(t.shades, Is.InRange(0, Traces.Shades)); for (int i = 0; i < t.spots; i++) { Vec4 a = t.spotAt[i], b = t.spotIs[i]; Assert.IsFalse(float.IsNaN(a.x + a.y + a.z + a.w + b.x + b.y + b.z + b.w)); Assert.Greater(a.w, 0); Assert.That(b.y, Is.InRange(0, 1)); Assert.GreaterOrEqual(b.z, 0); } for (int i = 0; i < t.shades; i++) { Vec4 a = t.shadeAt[i], b = t.shadeTo[i]; Assert.IsFalse(float.IsNaN(a.x + a.y + a.z + a.w + b.x + b.y + b.z + b.w)); Assert.That(new Vec3(b.x, b.y, b.z).Length, Is.InRange(0, 0.85f), "a shadow is never black"); Assert.Greater(b.y, 0, "light comes from above"); } }

    [Test] public void Water_Lies_On_Floors_And_Always_In_The_Same_Places()
    {
        int sum = 0; foreach (string id in levels) { Traces t = In(id, out MatchWorld w, out _, out _), u = In(id, out _, out _, out _); sum += t.pools.Count; Assert.LessOrEqual(t.pools.Count, 26); Assert.IsTrue(t.pools.Select(p => p.at).SequenceEqual(u.pools.Select(p => p.at))); foreach (Traces.Pool p in t.pools) { Assert.IsTrue(w.world.Raycast(p.at + Vec3.Up * 0.1f, p.at + Vec3.Down * 0.1f, out Hit h, ColliderFlags.Minor)); Assert.Greater(h.normal.y, 0.9f); Assert.That(p.height, Is.GreaterThan(1)); } } Assert.Greater(sum, 25);
    }
    [Test] public void What_Is_Spilt_Dries_And_What_Drips_Stays()
    {
        Traces t = In("quarters", out MatchWorld w, out _, out _); Vec3 at = w.level.Find("STREET").box.Center.WithY(1); int before = t.pools.Count; for (int i = 0; i < 200; i++) t.Wet(at + new Vec3(i % 3, 0, i % 20 * 0.7f), 0.5f, 0.6f, 20); Assert.That(t.pools.Count, Is.InRange(before + 5, 40)); t.Update(null, at, all, nobody, 8, 0.02f); Assert.IsTrue(t.IsWet(at.WithY(0.05f))); Assert.Greater(t.spots, 2); for (int i = 0; i < 30 * 45; i++) { t.Update(null, at, all, nobody, 8, 1 / 30f); if (i % 50 == 0) Whole(t); } Assert.AreEqual(before, t.pools.Count); Assert.IsTrue(t.pools.All(p => p.drips));
    }
    [Test] public void Growth_Spreads_With_Its_Node_And_Flinches_When_It_Is_Hurt()
    {
        Traces t = In("bloom", out MatchWorld w, out _, out _); var m = new Match(new MatchRules { events = false, level = "bloom" }, new Balance(), 5); DeviceDef d = m.level.devices.First(x => x.kind == DeviceKind.GrowthNode); Vec3 eye = d.position + new Vec3(1.5f, 0.3f, 1.5f); foreach (DeviceNow n in m.state.devices) n.value = 0; (float r, float k) At(float value, int frames) { m.state.devices[d.id].value = value; for (int i = 0; i < frames; i++) t.Update(m.state, eye, all, nobody, 8, 1 / 60f); Whole(t); for (int i = 0; i < t.spots; i++) if (t.spotIs[i].x == 2 && Vec3.Distance(new Vec3(t.spotAt[i].x, t.spotAt[i].y, t.spotAt[i].z), d.position) < 0.01f) return (t.spotAt[i].w, t.spotIs[i].y); return (0, 0); }
        Assert.AreEqual(0, At(0, 5).r); float r = 0, k = 0; foreach (float v in new[] { 0.16f, 0.31f, 0.62f, 1 }) { var x = At(v, 500); Assert.Greater(x.r, r); Assert.Greater(x.k, k); (r, k) = x; } t.Event(new GameEvent { kind = EventKind.DoorHit, target = d.id, position = d.position }, m.state); var hurt = At(1, 2); Assert.Less(hurt.k, k * 0.6f, "it draws back"); Assert.Greater(At(1, 400).k, k * 0.95f, "and comes again"); At(0, 900); Assert.AreEqual(0, At(0, 1).r);
    }
    [Test] public void A_Current_Runs_Along_Surfaces_And_Ends()
    {
        Traces t = In("quarters", out MatchWorld w, out Particles air, out _); Vec3 at = w.level.Find("STREET").box.Center.WithY(0.3f); t.Event(new GameEvent { kind = EventKind.ArcFired, position = at }, null); int most = 0; for (int i = 0; i < 60; i++) { t.Update(null, at, all, nobody, 8, 1 / 60f); most = Math.Max(most, air.Count); } Assert.That(most, Is.InRange(20, 400)); int n = air.Count; for (int i = 0; i < 60; i++) t.Update(null, at, all, nobody, 8, 1 / 60f); Assert.LessOrEqual(air.Count, n + 12, "it has come to an end");
    }
    [Test] public void A_Ray_That_Ends_Its_Step_Exactly_On_A_Surface_Still_Meets_It()
    {
        var w = new MatchWorld(Levels.Get("quarters")); foreach (float y in new[] { 0.05f, 0.049999993f, 0.0999999f, 0.2f }) for (int i = 0; i < 40; i++) { Vec3 a = new Vec3(-1 + i * 0.05f, y + i * 1e-8f, 23.1f); Assert.IsTrue(w.world.Raycast(a, a + Vec3.Down * 0.25f, out Hit h, ColliderFlags.Minor), y + " " + i); Assert.Greater(h.normal.y, 0.9f); }
    }
    [Test] public void Shadows_Belong_To_The_Nearest_And_Never_Jump()
    {
        Traces t = In("quarters", out MatchWorld w, out _, out _); Vec3 at = w.level.Find("STREET").box.Center.WithY(0.9f); var b = new BodyShot[8]; for (int i = 0; i < 8; i++) { b[i] = new BodyShot { shown = true, kind = i == 0 ? Creature.Brute : Creature.Stalker, at = at + new Vec3(0, 0, 2 + i * 1.6f) }; for (int k = 0; k < 18; k++) b[i].light[k] = k / 3 == 3 ? 0.3f : 0.05f; }
        for (int i = 0; i < 60; i++) t.Update(null, at, all, b, 8, 1 / 60f); Whole(t); Assert.AreEqual(Traces.Shades, t.shades); for (int i = 0; i < t.shades; i++) Assert.Less(t.shadeAt[i].z, at.z + 2 + 5 * 1.6f + 0.1f, "the nearest ones"); Vec4 was = t.shadeTo[0]; for (int k = 0; k < 18; k++) b[0].light[k] = k / 3 == 0 ? 0.5f : 0.02f; for (int i = 0; i < 90; i++) { t.Update(null, at, all, b, 8, 1 / 60f); Vec4 now = t.shadeTo[0]; Assert.Less(new Vec3(now.x - was.x, now.y - was.y, now.z - was.z).Length, 0.12f); was = now; } b[0].own = true; t.Update(null, at, all, b, 8, 1 / 60f); Assert.AreEqual(5, t.shades); t.Update(null, at, all, b, 3, 1 / 60f); Assert.AreEqual(3, t.shades, "fewer where there is little to spare");
    }
    [Test] public void Every_Surface_Answers_A_Blow_In_Its_Own_Way()
    {
        foreach (SurfaceType s in Enum.GetValues(typeof(SurfaceType))) { var air = new Particles(); air.Enter(new MatchWorld(Levels.Get("quarters"))); air.Struck(new Vec3(0, 1, 0), Vec3.Up, s, 1); Assert.That(air.Count, Is.InRange(1, 40), s.ToString()); }
    }
}
}
