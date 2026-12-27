using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
/// <summary>What a fight looks like afterwards: bodies that react, fall and lie still, and stains and pieces that never grow without end.</summary>
public sealed class GoreTests
{
    static BodyRig Rig(Creature c) => new BodyRig(FigureFile.Read(File.ReadAllBytes(Path.Combine(Baked.Resources, "Bodies", new[] { "subject", "stalker", "howler", "brute", "spore", "warden", "origin" }[(int)c]) + ".bytes")).bones, c) { floor = (p, d) => p.y > 0 && p.y - d < 0 ? 0 : float.NaN };
    static Pose Stands(Creature c) => Pose.At(new Vec3(0, Hitbox.Height(c), 0), 0);

    [Test] public void Each_Of_Them_Dies_And_Then_Lies_Still([Values(Creature.Stalker, Creature.Howler, Creature.Brute, Creature.Spore, Creature.Warden)] Creature c)
    {
        BodyRig rig = Rig(c); Pose p = Stands(c); int head = rig.Index("head"); for (int i = 0; i < 30; i++) rig.Update(p, new BodyLook { kind = c, life = Life.Active }, 1 / 60f); float high = rig.place[head].y; int thuds = 0; float fastest = 0; Vec3 was = rig.place[head];
        for (int i = 0; i < 480; i++) { rig.Update(p, new BodyLook { kind = c, life = Life.Dying, dies = true, dead = i / 60f, maim = Maim.LostLeft | Maim.HurtHead }, 1 / 60f); if (rig.Thud()) thuds++; fastest = Math.Max(fastest, Vec3.Distance(was, rig.place[head]) * 60); was = rig.place[head]; for (int b = 0; b < rig.place.Length; b++) Assert.IsTrue(rig.place[b].IsFinite && rig.turn[b].IsFinite); }
        Assert.Less(rig.place[head].y, 0.62f, "it lies"); Assert.Greater(rig.place[head].y, 0.03f, "and not in the floor"); Assert.Less(rig.place[head].y, high * 0.6f); Assert.AreEqual(1, thuds, "it comes down once"); Assert.Less(fastest, 16, "without a jump"); Vec3 a = rig.place[head]; for (int i = 0; i < 60; i++) rig.Update(p, new BodyLook { kind = c, life = Life.Dying, dies = true, dead = 8 + i / 60f }, 1 / 60f); Assert.Less(Vec3.Distance(a, rig.place[head]), 0.03f, "and is still");
    }
    [Test] public void A_Blow_Moves_The_Body_The_Way_It_Went()
    {
        BodyRig calm = Rig(Creature.Stalker), hit = Rig(Creature.Stalker); Pose p = Stands(Creature.Stalker); int h = calm.Index("head"); for (int i = 0; i < 40; i++) { calm.Update(p, new BodyLook { kind = Creature.Stalker }, 1 / 60f); hit.Update(p, new BodyLook { kind = Creature.Stalker, push = Vec3.Forward * -1, flinch = i > 30 ? 1 : 0 }, 1 / 60f); } Assert.Less(hit.place[h].z, calm.place[h].z - 0.08f);
    }
    [Test] public void A_Wound_Stays_Where_It_Was_Made()
    {
        BodyRig rig = Rig(Creature.Stalker); Pose p = Stands(Creature.Stalker); for (int i = 0; i < 20; i++) rig.Update(p, new BodyLook { kind = Creature.Stalker }, 1 / 60f); int chest = rig.Index("chest"); Vec3 near = rig.place[chest] + new Vec3(0.05f, 0.02f, 0.10f), one = rig.ToRest(near, HitZone.Body); p.head += new Vec3(3, 0, 2); p.headRot = Quat.FromYaw(1.5f); p.left += new Vec3(3, 0, 2); p.right += new Vec3(3, 0, 2);
        for (int i = 0; i < 90; i++) rig.Update(p, new BodyLook { kind = Creature.Stalker }, 1 / 60f); Vec3 there = rig.place[chest] + rig.turn[chest] * (one - rig.Rest(chest)); Assert.Less(Vec3.Distance(there, rig.place[chest]), 0.2f); Assert.Less(Vec3.Distance(rig.ToRest(there, HitZone.Body), one), 0.06f);
    }
    [Test] public void Remains_Have_A_Limit_And_Can_Be_Turned_Off()
    {
        var air = new Particles(); var r = new Remains(air); var m = new Match(new MatchRules { events = false }, new Balance(), 5); MatchWorld w = m.place; air.Enter(w); r.Enter(w); m.Join(0, "P", false); Actor a = m.Actors[0]; a.used = true; a.team = Team.Infected; a.creature = Creature.Stalker; a.pose = Pose.At(new Vec3(4, 0.9f, 20), 0); var into = new PuffPoint[Remains.Marks * 4]; var parts = new List<Part>();
        for (int i = 0; i < 400; i++) { r.Event(new GameEvent { kind = i % 7 == 0 ? EventKind.LimbLost : i % 9 == 0 ? EventKind.Died : EventKind.Wounded, actor = 0, target = -1, position = a.pose.Chest, value = 40, extra = i % 7 == 0 ? (int)Maim.LostLeft : i % 9 == 0 ? 0 : (int)HitZone.Body | (int)Harm.Edge << 4 }, m.state); r.Update(null, 1 / 30f); }
        Assert.That(r.Count, Is.InRange(20, Remains.Marks)); Assert.That(r.Loose, Is.InRange(3, Remains.Pieces)); int n = r.Draw(new Vec3(4, 1.4f, 18), into, 0, Remains.Marks); Assert.Greater(n, 10); for (int i = 0; i < n * 4; i++) { Assert.IsFalse(float.IsNaN(into[i].x + into[i].y + into[i].z + into[i].glow)); Assert.That(into[i].v, Is.InRange(0.5f, 1f), "lying things come from the lower half of the sheet"); }
        r.Parts(_ => true, parts); foreach (Part p in parts) Assert.IsTrue(File.Exists(Path.Combine(Baked.Resources, "Things", p.mesh + ".bytes")), p.mesh); for (int i = 0; i < 60 * 45; i++) r.Update(null, 1 / 30f); Assert.AreEqual(0, r.Loose, "they are cleared away");
        r.Enter(w); r.amount = 0; r.Event(new GameEvent { kind = EventKind.Wounded, actor = 0, target = -1, position = a.pose.Chest, value = 60, extra = (int)Harm.Edge << 4 }, m.state); r.Event(new GameEvent { kind = EventKind.LimbLost, actor = 0, extra = (int)Maim.LostLeft }, m.state); Assert.AreEqual(0, r.Count); Assert.AreEqual(0, r.Loose);
    }
    [Test] public void Every_New_Event_Has_A_Sound_That_Exists()
    {
        var files = SoundBank.Parse(File.ReadAllText(Path.Combine(Baked.Resources, "Sound", "bank.txt"))); foreach (string s in new[] { "flare_shot", "bolt_shot", "bolt_hit", "disperse", "pulse_shot", "zap", "baton_on", "baton_loop", "dry", "load", "breech_open", "breech_shut", "recharge", "burn_loop", "flesh", "bone", "gore_drop", "limb_off", "fall_heavy", "stalker_pain", "howler_pain", "brute_pain", "spore_pain", "dead_stalker", "dead_howler", "dead_brute", "dead_spore", "mimic", "scratch", "crawl", "breath_near", "metal_fall", "steps_far", "radio_wrong", "wet_move", "far_scream" }) Assert.IsTrue(files.Has(s), s);
        foreach (var c in files.clips.Values) Assert.IsTrue(File.Exists(Path.Combine(Baked.Resources, "Sound", c.name + ".ogg")), c.name);
    }
}
}
