using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
/// <summary>The wand as a player meets it: keys, wheel, spellbook, and a hand that reaches across the body.</summary>
public class MagicPlayTests
{
    static void Know(Game g, int level, Action frame) { g.book.xp = ArtInfo.Total(level); for (int i = 0; i < ArtInfo.Slots; i++) g.book.bar[i] = 0; int at = 0; for (int i = ArtInfo.Count - 1; i >= 0 && at < ArtInfo.Slots; i--) if (g.book.Has(i)) g.book.Lay(at++, i); g.Changed(); for (int i = 0; i < 20; i++) frame(); }
    static void Press(Sitting s, MagicKey m, float held = 0) { s.k.magic = 1 << (int)m; s.Frame(); s.Run(held); s.k.magic = 0; s.Run(0.15f); }

    [Test] public void The_Wand_Comes_Out_Casts_And_Goes_Back()
    {
        using var s = new Sitting(); Know(s.g, 30, s.Frame); s.Go(1); Assert.IsTrue(s.g.mage.Can); Assert.AreEqual(30, s.g.Me.mage); Press(s, MagicKey.Wand); Assert.IsTrue(s.g.mage.Out); s.k.slot = 3; s.Frame(); s.k.slot = 0; s.Run(0.1f); Assert.AreEqual(2, s.g.book.slot); int was = s.g.book.casts; s.Tap(v => s.k.fire = v); Assert.IsTrue(s.Until(() => s.g.book.casts > was, 1.5f), "a click casts"); Assert.Less(s.g.mage.Mana, s.g.mage.ManaMost);
        s.k.scroll = 1; s.Frame(); s.k.scroll = 0; s.Frame(); Assert.AreEqual(3, s.g.book.slot); Press(s, MagicKey.Last); Assert.AreEqual(2, s.g.book.slot); Press(s, MagicKey.Wand); Assert.IsFalse(s.g.mage.Out); s.Run(1); Press(s, MagicKey.Next); was = s.g.book.casts; Press(s, MagicKey.Cast); Assert.IsTrue(s.Until(() => s.g.book.casts > was, 2), "and by itself it comes out to cast"); Assert.IsTrue(s.g.mage.Out);
    }

    [Test] public void The_Wheel_Turns_With_The_Mouse_And_The_View_Stays()
    {
        using var s = new Sitting(); Know(s.g, 250, s.Frame); s.Go(1); Press(s, MagicKey.Wand); s.k.magic = 1 << (int)MagicKey.Wheel; s.Run(0.1f); Assert.IsTrue(s.g.mage.wheel); float yaw = s.d.rig.yaw; for (int i = 0; i < 6; i++) { s.k.lookX = 0.06f; s.Frame(); } Assert.AreEqual(yaw, s.d.rig.yaw, 1e-4f); Assert.AreEqual(2, s.g.mage.over, "to the right is the third of eight"); Assert.IsTrue(s.Panel("wheel").shown); var wrong = new List<string>(); s.Reads("wheel"); Layout.Check(s.Panel("wheel"), "wheel", wrong); Assert.That(wrong, Is.Empty, string.Join("\n", wrong)); s.k.magic = 0; s.Run(0.1f); Assert.IsFalse(s.g.mage.wheel); Assert.AreEqual(2, s.g.book.slot);
    }

    [Test] public void The_Spellbook_Improves_Lays_Ready_And_Is_Kept()
    {
        string dir = Path.Combine(Path.GetTempPath(), "outbreak" + Guid.NewGuid()); Directory.CreateDirectory(dir); try
        {
            byte[] bar; using (var s = new Sitting(dir))
            {
                Know(s.g, 120, s.Frame); s.Go(1); Press(s, MagicKey.Book); Assert.IsTrue(s.d.Cursor); var wrong = new List<string>(); s.Reads("front"); Layout.Check(s.Panel("front"), "spellbook", wrong); s.Click("front", "sp4"); s.Run(0.1f); int had = s.g.book.Points; s.Click("front", "bet"); s.Run(0.1f); Assert.AreEqual(1, s.g.book.up[4]); Assert.AreEqual(had - 1, s.g.book.Points); Layout.Check(s.Panel("front"), "fireball", wrong); s.Click("front", "ba0"); Assert.AreEqual(4, s.g.book.At(0)); s.Click("front", "sp32"); s.Run(0.1f); Assert.That(s.Reads("front"), Does.Contain("NEEDS MAGIC LEVEL 250")); Layout.Check(s.Panel("front"), "locked", wrong);
                s.Click("front", "wl"); s.Run(0.1f); s.Reads("front"); Layout.Check(s.Panel("front"), "wands", wrong); s.Click("front", "wn2"); Assert.AreEqual(2, s.g.book.Look);
                s.Click("front", "mt1"); s.Click("front", "st6"); s.Run(0.3f); s.Reads("front"); Layout.Check(s.Panel("front"), "keys", wrong); s.Click("front", "mk0"); s.Run(0.5f); s.k.pressed = 3; s.Frame(); s.k.pressed = 0; s.Run(0.2f); Assert.AreEqual(3, s.g.settings.keys[0]); Assert.That(wrong, Is.Empty, string.Join("\n", wrong)); s.Tap(v => s.k.menu = v); s.Run(0.5f); s.Until(() => s.g.Me.wandLook == 2, 2); Assert.AreEqual(2, s.g.Me.wandLook, "and the host knows it"); Assert.AreEqual(1, ArtInfo.Up(s.g.Run.m.Actors[s.g.Seat].skill[4])); bar = s.g.book.bar.ToArray(); s.g.Save();
            }
            using var t = new Sitting(dir); Assert.AreEqual(ArtInfo.Total(120), t.g.book.xp); Assert.AreEqual(1, t.g.book.up[4]); Assert.AreEqual(bar, t.g.book.bar); Assert.AreEqual(2, t.g.book.Look); Assert.AreEqual(3, t.g.settings.keys[0]);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Test] public void What_Is_Learned_Is_Seen_And_Nothing_Overlaps()
    {
        var wrong = new List<string>(); foreach (float aspect in new[] { 1.33f, 1.78f, 2.4f }) { using var s = new Sitting(); s.k.aspect = aspect; Know(s.g, 10, s.Frame); s.Go(1); Press(s, MagicKey.Wand); s.Reads("desk"); Layout.Check(s.Panel("desk"), "wand at " + aspect, wrong); s.g.Run.m.Lore(s.g.Run.me, 400); s.Run(0.6f); Assert.That(s.Reads("rise"), Does.Contain("APPRENTICE")); Layout.Check(s.Panel("rise"), "rank", wrong); Assert.IsTrue(s.Until(() => s.Reads("rise").Contains("NEW SPELL"), 8)); Layout.Check(s.Panel("rise"), "spell", wrong); Assert.AreEqual(s.g.book.Level, s.g.Me.mage); }
        Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
    }

    [Test] public void Wings_Carry_Somebody_At_A_Desk()
    {
        using var s = new Sitting(); Know(s.g, 250, s.Frame); s.Go(1); float y = s.Eye.y; s.g.Run.me.wingsLeft = 20; s.g.Run.me.guise |= Guise.Wings; s.Run(0.2f); s.k.jump = true; s.Run(0.8f); s.k.jump = false; Assert.Greater(s.Eye.y, y + 0.35f); float up = s.Eye.y; s.Run(1); Assert.IsTrue(s.g.body.arms.flies); Assert.Greater(s.Eye.y, up - 0.5f, "the air holds"); s.g.Run.me.wingsLeft = 0.01f; s.Run(2.5f); Assert.Less(s.Eye.y, y + 0.3f, $"and then it lets go, gently: {s.g.Me.guise} flies {s.g.body.arms.flies} held {s.g.body.arms.hands[0].holding} {s.g.body.arms.hands[1].holding} ground {s.g.body.arms.Grounded} v {s.g.body.arms.velocity}");
    }

    [Test] public void With_Two_Hands_The_Wand_Is_Gripped_At_The_Belt()
    {
        using var g = new Headset(); Know(g.g, 40, g.Frame); g.g.Go(1, Difficulty.Normal, false, true); Assert.IsTrue(g.Until(() => g.g.Run != null && g.g.InMatch && g.g.Me != null && !g.g.loading, 10)); g.Run(0.5f); PlayerBody b = g.g.body; Vec3 rest = g.hand[1]; for (int i = 0; i < 20; i++) { g.hand[1] = Quat.FromYaw(-b.arms.yaw) * (b.Sheath - b.pose.head); g.Run(0.03f); } g.rig.body.rightGrip = true; g.Run(0.3f); Assert.IsTrue(g.g.mage.Out, "gripped at the belt"); Assert.AreEqual(1, g.g.mage.Hand); g.hand[1] = rest; g.Run(0.4f); int was = g.g.book.casts; g.rig.rightTrigger = true; g.Run(0.1f); g.rig.rightTrigger = false; Assert.IsTrue(g.Until(() => g.g.book.casts > was, 2), "the trigger casts"); int slot = g.g.book.slot; g.rig.rightHigh = true; g.Run(0.1f); g.rig.rightHigh = false; g.Run(0.1f); Assert.AreNotEqual(slot, g.g.book.slot, "the upper button goes on");
        g.rig.rightHigh = true; g.Run(0.4f); Assert.IsTrue(g.g.mage.wheel); g.rig.rightHigh = false; g.Run(0.1f); Assert.IsFalse(g.g.mage.wheel); g.rig.body.rightGrip = false; g.Run(0.3f); Assert.IsFalse(g.g.mage.Out, "let go, and it hangs at the belt");
    }
}
}
