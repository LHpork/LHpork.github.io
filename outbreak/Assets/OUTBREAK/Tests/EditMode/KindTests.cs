using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
/// <summary>The kinds that live in a way of their own, and what the building does to somebody who is alone in it.</summary>
public class KindTests
{
    static SoundBank bank; static SoundBank Bank => bank ??= SoundBank.Parse(File.ReadAllText(Path.Combine(Baked.Resources, "Sound", "bank.txt")));
    /// <summary>Somebody who stands still in the tunnels, and nothing else there.</summary>
    static Match Alone(uint seed = 4, Difficulty d = Difficulty.Normal)
    {
        var plan = new SoloPlan { mode = GameMode.Expedition, contract = new Contract { route = Route.Maintenance, depth = 1, seed = seed }, seed = seed, difficulty = d }; plan.level = plan.contract.Where.level; MatchRules rules = MatchRules.For(plan.mode); rules.level = plan.level; rules.botSkill = 1; var m = new Match(rules, null, plan.seed); plan.Attach(m); Actor a = m.Join(0, "YOU", true); a.connected = true; m.Begin(Array.Empty<int>()); m.brains[0] = null; m.Step(1 / 30f); m.solo.director.cast.Clear(); m.solo.director.pressure = 0; m.solo.director.ambient = false; return m;
    }
    static void Run(Match m, float seconds, Action each = null, bool brave = true) { for (float t = 0; t < seconds; t += 1 / 30f) { if (brave) { m.solo.me.health = 100; m.solo.me.infection = 0; } m.Step(1 / 30f); each?.Invoke(); m.solo.speeches.Clear(); m.solo.cues.Clear(); m.solo.news.Clear(); m.events.Clear(); } }
    /// <summary>A place on the floor so far from the player, seen by them or not.</summary>
    static Vec3 Spot(Match m, float least, float most, bool? seen = null)
    {
        Vec3 e = m.solo.me.pose.head; NavGraph n = m.place.nav; m.Finder.Flood(n.Nearest(e, 3, 2, 4), new PathAgent { height = 1.2f, radius = 0.35f }, 60); int best = -1; for (int i = 0; i < n.Count; i++) { float c = m.Finder.CostTo(i); if (c < least || c > most || n.nodes[i].headroom < 1.4f) continue; if (seen != null && m.place.world.CanSee(e, n.nodes[i].position + Vec3.Up * 0.6f) != seen) continue; best = i; break; } Assert.That(best, Is.GreaterThanOrEqualTo(0), "no such place"); return n.nodes[best].position;
    }

    [Test] public void Every_Kind_Has_Numbers_A_Page_And_A_Weakness()
    {
        Assert.AreEqual(SoloSave.Beasts, Beast.All.Count); foreach (Variant v in Enum.GetValues(typeof(Variant))) { if (v == Variant.None) continue; Breed b = Breed.Of(v); Assert.AreEqual(v, b.variant); Assert.AreEqual(b.from, b.spec.kind); Assert.That(b.spec.takes.Max(), Is.GreaterThan(1.5f), v + " cannot stand something"); Assert.That(b.spec.takes.Min(), Is.LessThan(1.01f)); Beast p = Beast.Of(b.from, v); for (int i = 0; i < 5; i++) Assert.That(p.Text((Insight)i), Is.Not.Empty, p.name + " " + i); Assert.That(p.caught, Is.Not.Empty); }
    }
    [Test] public void An_Old_Save_Keeps_Its_Archive()
    {
        var a = new SoloSave(); a.insights[2] = 5; a.insights[9] = 7; a.met[12] = 3; a.stats[1] = 44; Wire w = Wire.Writer(8192); a.Io(w); byte[] now = w.ToArray(); var b = new SoloSave(); b.Io(Wire.Reader(now)); Assert.AreEqual(5, b.insights[2]); Assert.AreEqual(7, b.insights[9]); Assert.AreEqual(3, b.met[12]); Assert.AreEqual(44, b.stats[1]);
        Wire l = Wire.Writer(64); byte[] seal = a.book.Seal(); l.Blob(ref seal, 1 << 20); byte[] old = now.Take(now.Length - 6 * 7 - l.pos).ToArray(); old[0] = 1; var c = new SoloSave(); Wire r = Wire.Reader(old); c.Io(r); Assert.IsFalse(r.Bad); Assert.AreEqual(5, c.insights[2]); Assert.AreEqual(44, c.stats[1]); Assert.AreEqual(0, c.insights[9]);
    }

    /// <summary>The Lurker finds itself a corner, stays there, lets somebody at a distance be, and comes when they are near. Light drives it out.</summary>
    [Test] public void A_Lurker_Waits_And_Light_Drives_It_Out()
    {
        Match m = Alone(); Actor me = m.solo.me, a = m.solo.Release(Creature.Stalker, Spot(m, 12, 30, false), 0, false, Variant.Lurker); HunterBrain h = m.solo.Brain(a); for (int i = 0; i < 60 && h.Den == null; i++) Run(m, 1); Assert.IsNotNull(h.Den, $"it lies in wait: {h.Mood} at {a.pose.head} me {me.pose.head} speed {a.pose.velocity.Length}"); Vec3 at = a.pose.head; m.MakeNoise(at + new Vec3(3, 0, 0), 30, me.index); Run(m, 8); Assert.That(Vec3.Distance(at, a.pose.head), Is.LessThan(0.4f), "noise does not fetch it");
        a.flashed = 1; Run(m, 2.5f, () => a.flashed = Math.Max(a.flashed, 0)); Assert.That(Vec3.Distance(at, a.pose.head), Is.GreaterThan(1.5f), "light does");
        for (int i = 0; i < 90 && h.Den == null; i++) Run(m, 1); Assert.IsNotNull(h.Den, "it takes another corner"); Vec3 den = h.Den.Value; int n = -1; NavGraph nav = m.place.nav; for (int i = 0; i < nav.Count; i++) if (Vec3.Distance(nav.nodes[i].position, den) is float d && d > 2 && d < 3 && nav.nodes[i].headroom > 1.2f && m.place.world.CanSee(nav.nodes[i].position + Vec3.Up * 0.8f, a.pose.head)) { n = i; break; } Assert.That(n, Is.GreaterThanOrEqualTo(0)); m.Warp(me, nav.nodes[n].position + Vec3.Up * 0.8f, 0); bool came = false; Run(m, 9, () => came |= h.State >= HunterState.Chase); Assert.IsTrue(came, $"too near: {h.Mood} {h.Den} aware {h.Awareness:0.00} apart {Vec3.Distance(a.pose.head, me.pose.head):0.0} sees {m.place.world.CanSee(a.pose.head, me.pose.head)}");
    }

    [Test] public void A_Mimic_Calls_From_Where_It_Cannot_Be_Seen()
    {
        Match m = Alone(); Actor a = m.solo.Release(Creature.Howler, Spot(m, 12, 30, false), 0, false, Variant.Mimic); HunterBrain h = m.solo.Brain(a); var heard = new HashSet<string>(); int hidden = 0, all = 0; for (float t = 0; t < 120; t += 1 / 30f) { m.solo.me.health = 100; m.Step(1 / 30f); foreach (Cue c in m.solo.cues) { Assert.IsTrue(Bank.Has(c.sound), c.sound); heard.Add(c.sound); all++; if (m.solo.Hidden(c.at)) hidden++; } m.solo.cues.Clear(); m.events.Clear(); Assert.AreNotEqual(Act.Scream, a.act); } Assert.That(all, Is.GreaterThan(3)); Assert.That(heard, Does.Contain("mimic")); Assert.That(hidden, Is.GreaterThan(all / 2));
    }

    [Test] public void A_Splitter_Lets_Small_Ones_Out_Unless_It_Burns()
    {
        Match m = Alone(); Actor me = m.solo.me; int Small() => m.Actors.Count(o => o.Up && o.Kin == Variant.Spawn); Actor a = m.solo.Release(Creature.Spore, Spot(m, 5, 9), 0, true, Variant.Splitter); for (int i = 0; i < 60 && a.Up; i++) { m.Wound(a, me, Harm.Bolt, 40, 0, HitZone.Body, a.pose.Chest, Vec3.Zero); m.Step(1 / 30f); } Assert.IsFalse(a.Up); Assert.AreEqual(3, Small()); foreach (Actor s in m.Actors) if (s.Up && s.Kin == Variant.Spawn) Assert.That(s.Size, Is.LessThan(0.5f)); Run(m, 45); Assert.AreEqual(0, Small(), "they do not live long");
        a = m.solo.Release(Creature.Spore, Spot(m, 5, 9), 0, true, Variant.Splitter); m.Ignite(a, me, 6); for (int i = 0; i < 60 && a.Up; i++) { m.Wound(a, me, Harm.Fire, 40, 0, HitZone.Body, a.pose.Chest, Vec3.Zero); m.Step(1 / 30f); } Assert.IsFalse(a.Up); Assert.AreEqual(0, Small(), "nothing leaves a fire");
    }

    [Test] public void The_Crawling_One_Is_Fast_And_One_Heavy_Blow_Turns_It_Over()
    {
        Match m = Alone(); Actor me = m.solo.me, a = m.solo.Release(Creature.Stalker, Spot(m, 14, 24), 0, false, Variant.Crawler); m.solo.Brain(a).Set(me); float top = 0; Run(m, 5, () => top = Math.Max(top, a.pose.velocity.FlatLength)); Assert.That(top, Is.GreaterThan(5)); a.act = Act.None; a.immune = 0; a.poise = 0; m.Wound(a, me, Harm.Blunt, 12, 15, HitZone.Body, a.pose.Chest, Vec3.Forward); Assert.AreEqual(Act.Stunned, a.act);
    }

    /// <summary>A body of any size is hit where it is, and drawn as large as it is.</summary>
    [TestCase(Variant.Prototype)] [TestCase(Variant.Abomination)] [TestCase(Variant.Spawn)] [TestCase(Variant.Crawler)] public void Size_Counts(Variant v)
    {
        Breed b = Breed.Of(v); var a = new Actor { used = true, team = Team.Infected, life = Life.Active, creature = b.from, variant = (byte)v }; float stand = Hitbox.Height(b.from) * b.size; Pose p = Pose.At(new Vec3(3, stand, 4), 0.7f); p.left = p.head + new Vec3(-0.3f, -0.4f, 0.2f) * b.size; p.right = p.head + new Vec3(0.3f, -0.4f, 0.2f) * b.size; Vec3 low = p.head + Vec3.Down * (stand * 0.35f), side = new Vec3(1, 0, 0);
        Assert.IsTrue(Hitbox.Meets(low - side * 3, low + side * 3, 0.01f, a, p, out _, out Vec3 at)); Assert.That(Vec3.Distance(at, low), Is.LessThan(0.6f * b.size)); Assert.IsFalse(Hitbox.Meets(p.head + Vec3.Up * (0.5f * b.size) - side, p.head + Vec3.Up * (0.5f * b.size) + side, 0.01f, a, p, out _, out _));
        var rig = new BodyRig(Headset.Bones(b.from), b.from) { size = b.size, floor = (q, down) => q.y - down < 0 ? 0 : float.NaN }; for (int i = 0; i < 60; i++) rig.Update(p, new BodyLook { kind = b.from, life = Life.Active, turning = -1, variant = (byte)v }, 1 / 60f); Assert.That(Vec3.Distance(rig.place[rig.Index("head")], p.head), Is.LessThan(0.35f * b.size)); Assert.That(rig.scale[rig.Index("head")].x, Is.EqualTo(b.size).Within(0.01f)); float foot = rig.place[rig.Index("footL")].y; Assert.That(foot, Is.InRange(-0.02f, 0.35f * b.size), "it stands on the floor");
    }

    /// <summary>Somebody who is alone long enough hears things, never the same soon again, never on top of them, and sees something stand there.</summary>
    [Test] public void The_Building_Is_Not_Empty()
    {
        Match m = Alone(7); Director d = m.solo.director; d.ambient = true; d.pressure = 1; var names = new List<string>(); Actor me = m.solo.me; float gone = 0; bool stood = false; var floor = new List<Vec3>(); m.Finder.Flood(m.place.nav.Nearest(me.pose.head, 3, 2, 4), new PathAgent { height = 1.2f, radius = 0.35f }, 90); for (int i = 0; i < m.place.nav.Count; i++) if (!float.IsInfinity(m.Finder.CostTo(i)) && m.place.nav.nodes[i].headroom > 1.6f) floor.Add(m.place.nav.nodes[i].position); for (float t = 0; t < 900; t += 1 / 30f)
        {
            me.health = 100; me.infection = 0; me.immune = 1; int before = d.Watched; if ((int)(t / 60) != (int)((t - 1 / 30f) / 60)) m.Warp(me, floor[(int)(t * 37) % floor.Count] + Vec3.Up * 0.9f, t); m.Step(1 / 30f); foreach (Cue c in m.solo.cues) { Assert.IsTrue(Bank.Has(c.sound), c.sound); Assert.That(c.loud, Is.LessThanOrEqualTo(1)); Assert.That(Vec3.Distance(c.at, me.pose.head), Is.GreaterThan(1.5f), c.sound); names.Add(c.sound); }
            if (d.Watched > before) { Assert.That(Vec3.Distance(d.Watcher.pose.head, me.pose.head), Is.GreaterThan(9), "far off"); stood = true; } if (d.Watcher != null) { gone += 1 / 30f; Assert.That(gone, Is.LessThan(100), "it goes again"); } else gone = 0; m.solo.cues.Clear(); m.solo.news.Clear(); m.solo.speeches.Clear(); m.events.Clear();
        }
        TestContext.WriteLine(names.Count + " " + string.Join(" ", names.Distinct()) + " watched " + d.Watched); Assert.That(names.Distinct().Count(), Is.GreaterThan(8)); Assert.IsTrue(stood);
    }
}
}
