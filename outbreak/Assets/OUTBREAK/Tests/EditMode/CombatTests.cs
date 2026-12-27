using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
/// <summary>Fighting back: what hurts whom, what gives way, what a weapon needs, and what nobody gets by asking for it.</summary>
public sealed class CombatTests
{
    static readonly Vec3 Floor = new Vec3(4, 0.9f, 20);
    /// <summary>Player 0 is a survivor whose hands the test moves, player 7 the creature. Nobody moves by themselves.</summary>
    static Match Two(Creature c, float apart = 1, uint seed = 5)
    {
        var m = new Match(new MatchRules { events = false }, new Balance(), seed); for (int i = 0; i < 8; i++) m.Join(i, "P" + i, false); m.Begin(new[] { 7 }); for (int i = 0; i < 8; i++) { m.brains[i] = null; m.Actors[i].connected = false; } Run(m, m.balance.headStart + 0.1f);
        m.Actors[7].creature = c; Match.Mend(m.Actors[7]); Put(m, 0, Floor, 0); Put(m, 7, Floor + new Vec3(0, 0, apart), Mathx.Pi); for (int i = 1; i < 7; i++) Put(m, i, new Vec3(-60 - i, -40, 0), 0); foreach (Hazard h in m.state.hazards) h.kind = HazardKind.None; return m;
    }
    static List<GameEvent> Run(Match m, float seconds) { var all = new List<GameEvent>(); for (float t = 0; t < seconds; t += 1 / 60f) { m.Step(1 / 60f); all.AddRange(m.events); m.events.Clear(); } return all; }
    static List<GameEvent> Said(Match m) { var l = m.events.ToList(); m.events.Clear(); return l; }
    static void Put(Match m, int who, Vec3 head, float yaw) { Actor a = m.Actors[who]; a.pose = Pose.At(head, yaw); a.history.Clear(); }
    static void Ask(Match m, CommandKind k, int target = -1, float value = 0, int hand = 1, Vec3 at = default, Vec3 dir = default) => m.Apply(0, new Command { kind = k, target = target, value = value, hand = hand, position = at, direction = dir, time = (uint)(m.time * 1000) });
    static Item Arm(Match m, ItemKind k, int hand = 1, byte? charge = null) { Actor a = m.Actors[0]; Item it = m.Spawn(k, a.pose.Hand(hand), 0, charge ?? Match.Charges(k)); Ask(m, CommandKind.Take, it.index, 0, hand); Assert.AreEqual(it.index, a.Item(hand), k + " is not in the hand"); m.events.Clear(); return it; }
    /// <summary>Puts the hand near a point and strikes it.</summary>
    static void Swing(Match m, Vec3 at, float speed, int hand = 1) { Actor a = m.Actors[0]; Vec3 d = (at - a.pose.head).Normalized, h = at - d * 0.3f; if (hand == 0) a.pose.left = h; else a.pose.right = h; Ask(m, CommandKind.Swing, 7, 0, hand, at, d * speed); }
    static void Shoot(Match m, Vec3 at) { Actor a = m.Actors[0]; a.pose.right = a.pose.head + (at - a.pose.head).Normalized * 0.35f; Ask(m, CommandKind.Fire, -1, 0, 1, a.pose.right, at - a.pose.right); }
    static float Lost(Match m) => 100 - m.Actors[7].health;

    [Test] public void A_Tap_Is_Nothing_And_A_Swing_Is_More()
    {
        float Hit(float speed) { Match m = Two(Creature.Stalker); Arm(m, ItemKind.Pipe); Run(m, 0.6f); Swing(m, m.Actors[7].pose.Chest, speed); return Lost(m); } Assert.AreEqual(0, Hit(1)); float soft = Hit(2.4f), hard = Hit(6); Assert.Greater(soft, 0); Assert.Greater(hard, soft * 1.8f);
    }
    [Test] public void Nobody_Strikes_Through_A_Wall_Or_From_Afar_Or_Without_Pause()
    {
        Match m = Two(Creature.Stalker); Arm(m, ItemKind.Axe); Run(m, 1); Vec3 c = m.Actors[7].pose.Chest; m.Actors[0].pose.right = c + new Vec3(0, 0, -2.4f); Ask(m, CommandKind.Swing, 7, 0, 1, c, Vec3.Forward * 8); Assert.AreEqual(0, Lost(m), "too far");
        Swing(m, c, 7); float once = Lost(m); Assert.Greater(once, 5); Swing(m, c, 7); Assert.AreEqual(once, Lost(m), "twice at once");
        Match w = Two(Creature.Stalker); Arm(w, ItemKind.Axe); Run(w, 1); Put(w, 0, new Vec3(4, 0.9f, 18.45f), Mathx.Pi); Put(w, 7, new Vec3(4, 0.9f, 17.5f), 0); w.Actors[0].pose.right = new Vec3(4, 0.7f, 18.2f); Ask(w, CommandKind.Swing, 7, 0, 1, w.Actors[7].pose.Chest, Vec3.Forward * -8); Assert.AreEqual(0, Lost(w), "through the wall");
    }
    [Test] public void A_Player_From_Afar_Is_Not_Believed_More_Than_Their_Hand_Moved()
    {
        Match m = Two(Creature.Stalker); Arm(m, ItemKind.Pipe); Run(m, 1); m.Actors[0].connected = true; Swing(m, m.Actors[7].pose.Chest, 9); Assert.AreEqual(0, Lost(m), "the hand was still");
        Vec3 c = m.Actors[7].pose.Chest; for (int i = 0; i < 12; i++) { m.Actors[0].pose.right = c + new Vec3(0, 0, -1.1f + i * 0.07f); m.Step(1 / 60f); } Ask(m, CommandKind.Swing, 7, 0, 1, c, Vec3.Forward * 5); Assert.Greater(Lost(m), 3, "this one was swung");
    }
    [Test] public void Every_Creature_Has_Its_Own_Weakness()
    {
        float Take(Creature c, Harm h, Action<Match> first = null, HitZone z = HitZone.Body) { Match m = Two(c); first?.Invoke(m); return m.Wound(m.Actors[7], m.Actors[0], h, 10, 0, z, m.Actors[7].pose.Chest, Vec3.Forward) / m.balance.Of(c).tough; }
        Assert.Greater(Take(Creature.Stalker, Harm.Blunt, m => m.Actors[7].flashed = 1), Take(Creature.Stalker, Harm.Blunt)); Assert.Greater(Take(Creature.Howler, Harm.Blunt, m => m.Actors[7].deaf = 1), 1.5f * Take(Creature.Howler, Harm.Blunt)); Assert.Greater(Take(Creature.Brute, Harm.Blunt, null, HitZone.Weak), 4 * Take(Creature.Brute, Harm.Blunt)); Assert.Greater(Take(Creature.Spore, Harm.Chem), 2 * Take(Creature.Spore, Harm.Blunt)); Assert.Greater(Take(Creature.Spore, Harm.Fire), 2 * Take(Creature.Spore, Harm.Blunt)); Assert.Less(Take(Creature.Brute, Harm.Blunt), 0.3f * Take(Creature.Stalker, Harm.Blunt));
    }
    [Test] public void A_Breath_Can_Be_Taken_Away()
    {
        Match m = Two(Creature.Howler); Actor h = m.Actors[7]; Arm(m, ItemKind.Pipe); Run(m, 1); m.Apply(7, new Command { kind = CommandKind.Charge, target = 0, value = 1 }); Assert.AreEqual(Act.Inhale, h.act); Swing(m, h.pose.Chest, 6); Assert.AreEqual(Act.Stunned, h.act); Assert.IsTrue(Said(m).Any(e => e.kind == EventKind.Interrupted)); Assert.Greater(h.cool0, 3, "it has to begin anew"); Assert.AreEqual(0, m.Actors[0].slow);
        Match b = Two(Creature.Brute); Arm(b, ItemKind.Mug); Run(b, 1); b.Apply(7, new Command { kind = CommandKind.Charge, target = 0, value = 1 }); Act was = b.Actors[7].act; Swing(b, b.Actors[7].pose.Chest, 6); Assert.AreEqual(was, b.Actors[7].act, "a mug does not stop a Brute");
    }
    [Test] public void An_Arm_Comes_Off_And_Does_Not_Strike_Again()
    {
        Match m = Two(Creature.Stalker); Actor v = m.Actors[7]; var all = new List<GameEvent>(); for (int i = 0; i < 8 && (v.maim & Maim.LostRight) == 0; i++) { m.Wound(v, m.Actors[0], Harm.Edge, 16, 0, HitZone.ArmRight, v.pose.right, Vec3.Right); all.AddRange(Said(m)); } Assert.AreNotEqual((Maim)0, v.maim & Maim.LostRight); Assert.IsTrue(v.Up, "it lives on"); Assert.IsTrue(all.Any(e => e.kind == EventKind.Crippled)); Assert.AreEqual(1, all.Count(e => e.kind == EventKind.LimbLost));
        v.act = Act.None; Run(m, 2); Put(m, 0, v.pose.head + new Vec3(0, 0, -0.6f), 0); v.pose.right = v.pose.left = m.Actors[0].pose.Chest; m.Apply(7, new Command { kind = CommandKind.Strike, target = 0, hand = 1, time = (uint)(m.time * 1000) }); Assert.AreEqual(100, m.Actors[0].health); m.Apply(7, new Command { kind = CommandKind.Strike, target = 0, hand = 0, time = (uint)(m.time * 1000) }); Assert.Less(m.Actors[0].health, 100);
        Match b = Two(Creature.Brute); for (int i = 0; i < 9; i++) b.Wound(b.Actors[7], null, Harm.Edge, 30, 0, HitZone.ArmLeft, Vec3.Zero, Vec3.Zero); Assert.AreEqual((Maim)0, b.Actors[7].maim & Maim.LostLeft);
    }
    [Test] public void Among_Players_The_Dead_Come_Back_Whole_And_Far_Away()
    {
        Match m = Two(Creature.Stalker); Actor v = m.Actors[7]; for (int i = 0; i < 30 && v.Up; i++) m.Wound(v, m.Actors[0], Harm.Bolt, 40, 0, HitZone.Body, v.pose.Chest, Vec3.Forward); Assert.AreEqual(Life.Dying, v.life); Assert.AreEqual(1, m.Actors[0].kills); Vec3 was = v.pose.head; m.Apply(7, new Command { kind = CommandKind.Strike, target = 0 }); Assert.AreEqual(100, m.Actors[0].health);
        Run(m, Match.ReformTime + 0.2f); Assert.AreEqual(Life.Turning, v.life); Assert.Greater(Vec3.Distance(v.pose.head, was), 8); Run(m, m.balance.turning + 0.2f); Assert.AreEqual(Life.Active, v.life); Assert.AreEqual(100, v.health, 1); Assert.AreEqual((Maim)0, v.maim); Assert.AreEqual(Team.Infected, v.team);
    }
    [Test] public void The_Baton_Stuns_Runs_Down_And_Is_Charged_At_A_Panel()
    {
        Match m = Two(Creature.Stalker); Item b = Arm(m, ItemKind.Baton); Run(m, 1); Ask(m, CommandKind.Fire); Assert.AreEqual(Match.ModeLive, b.mode); Swing(m, m.Actors[7].pose.Chest, 1); Assert.AreEqual(Act.Stunned, m.Actors[7].act, "the current does it, not the arm"); Assert.Less(b.charge, 100); int hits = 0; while (b.mode != 0 && hits++ < 40) { Run(m, 0.5f); Match.Mend(m.Actors[7]); Swing(m, m.Actors[7].pose.Chest, 1); } Assert.AreEqual(0, b.mode); Assert.Less(hits, 20);
        DeviceDef d = m.level.devices.First(x => m.Station(x)); Put(m, 0, d.position + d.Facing * 0.5f, 0); m.Actors[0].pose.right = d.position; Run(m, 12); Assert.Greater(b.charge, 80);
        Match g = Two(Creature.Brute); Arm(g, ItemKind.Baton); Run(g, 1); Ask(g, CommandKind.Fire); Swing(g, g.Actors[7].pose.Chest, 1); Assert.AreNotEqual(Act.Stunned, g.Actors[7].act, "it takes more than that");
    }
    [Test] public void A_Bolt_Flies_Hits_And_Has_To_Be_Loaded()
    {
        Match m = Two(Creature.Stalker, 1.1f); Item g = Arm(m, ItemKind.BoltGun); Assert.AreEqual(2, g.charge); m.Actors[0].ammo[(int)Ammo.Bolt] = 2; Shoot(m, m.Actors[7].pose.Chest); Assert.AreEqual(0, Lost(m), "it is still in the air"); var said = Run(m, 0.5f); Assert.Greater(Lost(m), 35); Assert.IsTrue(said.Any(e => e.kind == EventKind.ShotHit && e.target == 7)); Run(m, 1); Shoot(m, m.Actors[7].pose.Chest); Run(m, 1); Assert.AreEqual(0, g.charge); Shoot(m, m.Actors[7].pose.Chest); Assert.AreNotEqual(0, g.mode & Match.ModeOpen, "empty: it opens"); Run(m, 0.5f);
        Ask(m, CommandKind.Round, (int)Ammo.Bolt, 0, 0); Assert.AreEqual(1, m.Actors[0].ammo[(int)Ammo.Bolt]); m.Actors[0].pose.left = m.Actors[0].pose.right; Ask(m, CommandKind.Load, -1, 0, 0); Assert.AreEqual(1, g.charge); Assert.AreEqual(-1, m.Actors[0].item0); Shoot(m, m.Actors[7].pose.Chest); Assert.AreEqual(1, g.charge, "not while it is open"); Ask(m, CommandKind.Breech); Run(m, 0.5f); m.Actors[0].item1 = g.index; Shoot(m, m.Actors[7].pose.Chest); Assert.AreEqual(0, g.charge);
    }
    [Test] public void A_Flare_Lights_What_It_Hits_And_Burns_On()
    {
        Match m = Two(Creature.Stalker, 1.1f); Arm(m, ItemKind.FlareGun); Shoot(m, m.Actors[7].pose.Chest); var said = Run(m, 0.6f); Actor v = m.Actors[7]; Assert.Greater(v.burn, 0); Assert.IsTrue(said.Any(e => e.kind == EventKind.Ignited)); float then = v.health; Run(m, 2); Assert.Less(v.health, then); Assert.IsTrue(v.Up, "it is no wonder weapon"); Assert.IsTrue(m.state.items.Any(i => i.kind == ItemKind.Flare && i.active));
    }
    [Test] public void Cartridges_Do_What_Their_Label_Says()
    {
        Match Spray(Creature c, Ammo a) { Match m = Two(c, 1.8f); Item d = Arm(m, ItemKind.Disperser); d.charge = Weapon.Cartridge(a, 6); Run(m, 0.1f); Shoot(m, m.Actors[7].pose.Chest); Run(m, 1.6f); Assert.AreEqual(5, Weapon.Left(d.kind, d.charge)); Assert.AreEqual(a, Weapon.Loaded(d.charge)); return m; }
        Assert.Greater(Spray(Creature.Stalker, Ammo.Slow).Actors[7].slow, 0); Assert.Greater(Spray(Creature.Howler, Ammo.Blind).Actors[7].blind, 0); Assert.Greater(Lost(Spray(Creature.Spore, Ammo.Clean)), 2 * Lost(Spray(Creature.Stalker, Ammo.Clean))); Assert.IsTrue(Spray(Creature.Stalker, Ammo.Daze).Actors[7].immune > 0);
        Match n = Two(Creature.Stalker, 6); n.AddHazard(HazardKind.SporeCloud, Floor + new Vec3(0, 0, 1.6f), 2, 60); Item k = Arm(n, ItemKind.Disperser); k.charge = Weapon.Cartridge(Ammo.Clean, 6); Shoot(n, Floor + new Vec3(0, 0, 2)); Run(n, 5.4f); Assert.IsFalse(n.state.hazards.Any(h => h.kind == HazardKind.SporeCloud));
    }
    [Test] public void The_Pulse_Throws_Everything_Back_And_Then_Rests()
    {
        Match m = Two(Creature.Brute, 3); Item p = Arm(m, ItemKind.Pulser); Shoot(m, m.Actors[7].pose.Chest); Assert.AreEqual(Act.Stunned, m.Actors[7].act); Assert.IsTrue(m.Actors[7].Up); int left = p.charge; Run(m, 2); Shoot(m, m.Actors[7].pose.Chest); Assert.AreEqual(left, p.charge); Run(m, 13); Shoot(m, m.Actors[7].pose.Chest); Assert.AreEqual(left - 1, p.charge);
    }
    [Test] public void Hips_And_Pouch_Keep_Things_And_Give_Them_Up_With_Their_Owner()
    {
        Match m = Two(Creature.Stalker, 6); Actor a = m.Actors[0]; Item g = Arm(m, ItemKind.BoltGun, 1, 1); Ask(m, CommandKind.Stow); Assert.AreEqual(-1, a.item1); Assert.AreEqual((ItemKind.BoltGun, (byte)1), a.hip[1]); Item box = m.Spawn(ItemKind.Bolts, a.pose.right, 0, 3); Ask(m, CommandKind.Take, box.index); Assert.AreEqual(3, a.ammo[(int)Ammo.Bolt]); Assert.AreEqual(-1, a.item1, "into the pouch, not into the hand"); Ask(m, CommandKind.Draw, 1); Assert.AreEqual(ItemKind.BoltGun, m.state.items[a.item1].kind); Assert.AreEqual(1, m.state.items[a.item1].charge); Ask(m, CommandKind.Stow);
        a.health = 1; a.downs = 9; m.Hurt(a, m.Actors[7], 200, Vec3.Zero); Run(m, 1); Assert.AreEqual(Team.Infected, a.team); Assert.IsTrue(m.state.items.Any(i => i.kind == ItemKind.BoltGun && i.where == ItemWhere.World)); Assert.IsTrue(m.state.items.Any(i => i.kind == ItemKind.Bolts && i.where == ItemWhere.World)); Assert.AreEqual(ItemKind.None, a.hip[1].kind);
    }
    [Test] public void Everybody_Sees_The_Same_Wounds()
    {
        Match m = Two(Creature.Stalker, 3); Actor a = m.Actors[0], v = m.Actors[7]; Item g = Arm(m, ItemKind.BoltGun); g.mode = Match.ModeOpen; a.hip[0] = (ItemKind.Baton, 55); a.ammo[(int)Ammo.Shell] = 4; m.Wound(v, a, Harm.Edge, 34, 0, HitZone.ArmLeft, v.pose.left, Vec3.Zero); m.Ignite(v, a, 3);
var s = new MatchState(); void Send(Action<Wire> from, Action<Wire> to) { Wire w = Wire.Writer(); from(w); Wire r = Wire.Reader(w.ToArray()); to(r); Assert.IsFalse(r.Bad); Assert.AreEqual(w.pos, r.pos, "as much read as written"); } foreach (int i in new[] { 0, 7 }) Send(x => m.state.actors[i].Io(x), x => s.actors[i].Io(x)); Send(x => g.Io(x), x => s.items[g.index].Io(x)); Assert.AreEqual(v.maim, s.actors[7].maim); Assert.AreEqual(v.health, s.actors[7].health, 1); Assert.Greater(s.actors[7].burn, 0); Assert.AreEqual((ItemKind.Baton, (byte)55), s.actors[0].hip[0]); Assert.AreEqual(4, s.actors[0].ammo[0]); Assert.AreEqual(Match.ModeOpen, s.items[g.index].mode); Assert.AreEqual(g.charge, s.items[g.index].charge);
    }
    [Test] public void Those_That_Lose_Turn_Away_Or_Turn_Worse()
    {
        int fled = 0, mad = 0; for (uint s = 1; s < 14; s++) { Match m = Two(Creature.Stalker, 2, s); m.brains[7] = new HunterBrain(m, m.Actors[7]); m.brains[7].Placed(m.Actors[7].pose.head, 0); m.Wound(m.Actors[7], m.Actors[0], Harm.Bolt, 70, 0, HitZone.Body, m.Actors[7].pose.Chest, Vec3.Forward); foreach (GameEvent e in Said(m)) { if (e.kind == EventKind.Fled) fled++; if (e.kind == EventKind.Enraged) mad++; } Vec3 at = m.Actors[7].pose.head; Run(m, 2); } Assert.Greater(fled, 3); Assert.Greater(mad, 0); Assert.AreEqual(13, fled + mad);
    }
}
}
