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
    static void Know(Game g, int level, Action frame, bool signs = false) { g.settings.signs = signs; g.book.xp = ArtInfo.Total(level); for (int i = 0; i < ArtInfo.Slots; i++) g.book.bar[i] = 0; int at = 0; for (int i = ArtInfo.Count - 1; i >= 0 && at < ArtInfo.Slots; i--) if (ArtInfo.Of(i).level <= level) g.book.Lay(at++, i); g.Changed(); for (int i = 0; i < 20; i++) frame(); }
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
                Know(s.g, 120, s.Frame); s.Go(1); Press(s, MagicKey.Book); Assert.IsTrue(s.d.Cursor); var wrong = new List<string>(); s.Reads("front"); Layout.Check(s.Panel("front"), "spellbook", wrong); s.Click("front", "sp4"); s.Run(0.1f); int had = s.g.book.Points; s.Click("front", "bet"); s.Run(0.1f); Assert.AreEqual(1, s.g.book.up[4]); Assert.AreEqual(had - 1, s.g.book.Points); Layout.Check(s.Panel("front"), "fireball", wrong); s.Click("front", "ba0"); Assert.AreEqual(4, s.g.book.At(0)); s.Click("front", "sp32"); s.Run(0.1f); Assert.That(s.Reads("front"), Does.Contain("IMPROVE")); Layout.Check(s.Panel("front"), "the greatest", wrong);
                s.Click("front", "wl"); s.Run(0.1f); s.Reads("front"); Layout.Check(s.Panel("front"), "wands", wrong); s.Click("front", "wn2"); Assert.AreEqual(2, s.g.book.Look);
                s.Click("front", "mt1"); s.Click("front", "st6"); s.Run(0.3f); s.Reads("front"); Layout.Check(s.Panel("front"), "keys", wrong); s.Click("front", "mk0"); s.Run(0.5f); s.k.pressed = 3; s.Frame(); s.k.pressed = 0; s.Run(0.2f); Assert.AreEqual(3, s.g.settings.keys[0]); Assert.That(wrong, Is.Empty, string.Join("\n", wrong)); s.Tap(v => s.k.menu = v); s.Run(0.5f); s.Until(() => s.g.Me.wandLook == 2, 2); Assert.AreEqual(2, s.g.Me.wandLook, "and the host knows it"); Assert.AreEqual(1, ArtInfo.Up(s.g.Run.m.Actors[s.g.Seat].skill[4])); bar = s.g.book.bar.ToArray(); s.g.Save();
            }
            using var t = new Sitting(dir); Assert.AreEqual(ArtInfo.Total(120), t.g.book.xp); Assert.AreEqual(1, t.g.book.up[4]); Assert.AreEqual(bar, t.g.book.bar); Assert.AreEqual(2, t.g.book.Look); Assert.AreEqual(3, t.g.settings.keys[0]);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Test] public void What_Is_Learned_Is_Seen_And_Nothing_Overlaps()
    {
        var wrong = new List<string>(); foreach (float aspect in new[] { 1.33f, 1.78f, 2.4f }) { using var s = new Sitting(); s.k.aspect = aspect; Know(s.g, 10, s.Frame); s.Go(1); Press(s, MagicKey.Wand); s.Reads("desk"); Layout.Check(s.Panel("desk"), "wand at " + aspect, wrong); s.g.Run.m.Lore(s.g.Run.me, 400); s.Run(0.6f); Assert.That(s.Reads("rise"), Does.Contain("APPRENTICE")); Layout.Check(s.Panel("rise"), "rank", wrong); Assert.AreEqual(s.g.book.Level, s.g.Me.mage); }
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

    [Test] public void Eight_Gods_Cast_At_Once_And_Nothing_Is_Left_Behind([Values(0, 3)] int quality)
    {
        using var s = new Sitting(); s.Go(1); s.g.settings.quality = (byte)quality; Match m = s.g.Run.m; Actor me = s.g.Run.me; var gods = new List<Actor> { me }; for (int i = 1; i < MatchState.Players; i++) { Actor a = m.state.actors[i]; a.used = true; a.connected = false; a.team = Team.Survivor; a.life = Life.Active; a.creature = Creature.None; Match.Mend(a); Vec3 d = Vec3.FromYaw(i * 0.8f) * (1.5f + i * 0.2f); a.pose = Pose.At(me.pose.head + d, i); gods.Add(a); }
        foreach (Actor a in gods) { m.Teach(a, ArtInfo.Total(250), new byte[ArtInfo.Count], (byte)MageRank.God); m.Apply(a.index, new Command { kind = CommandKind.Wand, hand = 1, target = 1 }); } var watch = new System.Diagnostics.Stopwatch(); int most = 0, casts = 0; double worst = 0, sum = 0; int n = 0; var rng = new Rng(7);
        for (float t = 0; t < 14; t += 1 / 60f)
        {
            if (n % 6 == 0) { Actor a = gods[n / 6 % gods.Count]; a.immune = 9; a.mana = ArtInfo.Mana(250); Array.Clear(a.rests, 0, a.rests.Length); if (a.weaving == 0 && a.wand > 0) { int art = rng.Range(0, ArtInfo.Count); if (art != (int)Art.Blink) { m.Apply(a.index, new Command { kind = CommandKind.Art, hand = a.wand - 1, target = art, position = a.pose.Hand(a.wand - 1), direction = Vec3.FromYaw(a.index) }); casts++; } } }
            s.Frame(); watch.Restart(); s.g.magic.Build(s.g.State, s.g.body.pose, 1 / 60f); double took = watch.Elapsed.TotalMilliseconds; if (n > 120) { worst = Math.Max(worst, took); sum += took; } most = Math.Max(most, s.g.magic.count); n++;
            if (n % 30 == 0) for (int i = 0; i < s.g.magic.count * 4; i++) { UiPoint p = s.g.magic.points[i]; Assert.IsTrue(!float.IsNaN(p.x + p.y + p.z + p.sy) && !float.IsInfinity(p.x + p.y + p.z + p.sy), "a face without a place"); }
            Assert.LessOrEqual(s.g.magic.tempered, Outbreak.Simulation.Magic.Bearable * 1.001f, "eight together do not blind either");
        }
        TestContext.Progress.WriteLine($"quality {quality}: {casts} spells, most faces {most}, a frame {sum / (n - 120):0.00} ms, worst {worst:0.0} ms"); Assert.Greater(casts, 60); Assert.LessOrEqual(most, Outbreak.Simulation.Magic.Most); Assert.Less(sum / (n - 120), 4);
        for (int i = 1; i < gods.Count; i++) gods[i].used = false; s.each = () => s.g.magic.Build(s.g.State, s.g.body.pose, 1 / 60f); s.Run(40); foreach (Weave w in m.state.weaves) Assert.IsFalse(w.On, $"{w.Art} is still there"); m.Apply(me.index, new Command { kind = CommandKind.Wand, hand = me.wand - 1, target = 2 }); s.Run(2); Assert.Less(s.g.magic.count, 120, "what is left is only the glow round oneself");
    }

    /// <summary>A room full of creatures, wave after wave, and every spell in turn: nothing may break, and the picture must have a place for each.</summary>
    [Test] public void Every_Spell_In_An_Arena_With_Waves([Values(0, 11, 22)] int from)
    {
        using var s = new Sitting(); s.g.Go(5, Difficulty.Normal); Assert.IsTrue(s.Until(() => s.g.Run != null && s.g.InMatch && s.g.Me != null && !s.g.loading, 10)); Match m = s.g.Hosted; Actor me = m.state.actors[s.g.Seat]; int most = 0, seen = 0; float lit = 0; s.each = () => { s.g.magic.Build(s.g.State, s.g.body.pose, 1 / 60f); most = Math.Max(most, s.g.magic.count); lit = Math.Max(lit, s.g.magic.tempered); foreach (Actor a in m.state.actors) if (a.used) seen = Math.Max(seen, a.index); };
        m.Teach(me, ArtInfo.Total(250), new byte[ArtInfo.Count], (byte)MageRank.God); m.Apply(me.index, new Command { kind = CommandKind.Wand, hand = 1, target = 1 });
        for (int art = from; art < from + 11; art++) { me.mana = ArtInfo.Mana(250); Array.Clear(me.rests, 0, me.rests.Length); Match.Mend(me); me.life = Life.Active; me.immune = 60; m.Apply(me.index, new Command { kind = CommandKind.Art, hand = 1, target = art, position = Mage.Tip(me.pose.right, me.pose.rightRot), direction = me.pose.headRot.Forward }); s.Run(5); }
        Assert.GreaterOrEqual(seen, MatchState.Players, "more creatures than players were there"); Assert.LessOrEqual(most, Outbreak.Simulation.Magic.Most); Assert.LessOrEqual(lit, Outbreak.Simulation.Magic.Bearable * 1.001f, "the view is never only white"); TestContext.Progress.WriteLine($"most faces {most}, highest seat {seen}");
    }

    // ---- signs

    /// <summary>A sign as a hand draws it: turned, stretched, trembling, begun late and ended early.</summary>
    static (List<float>, List<float>) Sloppy(int art, ref Rng r, float much)
    {
        float turn = r.Range(-0.16f, 0.16f) * much, sx = 1 + r.Range(-0.18f, 0.18f) * much, sy = 1 + r.Range(-0.18f, 0.18f) * much, a = r.Range(0, 6.3f), b = r.Range(0, 6.3f), k = 0.045f * much; var x = new List<float>(); var y = new List<float>(); bool back = r.Chance(0.3f); int from = r.Range(0, 3), to = 140 - r.Range(0, 5); for (int i = from; i < to; i++) { float t = i / 139f; (float p, float q) = Signs.On(art, back ? 1 - t : t); p = p * sx + k * (float)(Math.Sin(a + t * 5) + 0.5 * Math.Sin(b + t * 13)); q = q * sy + k * (float)(Math.Sin(b + t * 6) + 0.5 * Math.Sin(a + t * 12)); x.Add(3 + 0.2f * (p * (float)Math.Cos(turn) - q * (float)Math.Sin(turn))); y.Add(-1 + 0.2f * (p * (float)Math.Sin(turn) + q * (float)Math.Cos(turn))); } return (x, y);
    }
    [Test] public void Every_Sign_Is_Known_Even_If_It_Is_Drawn_Badly()
    {
        var r = new Rng(11); var wrong = new List<string>(); int all = 0; for (int art = 0; art < ArtInfo.Count; art++) { int bad = 0; for (int n = 0; n < 30; n++) { (var x, var y) = Sloppy(art, ref r, n == 0 ? 0 : 1); int got = Signs.Read(x, y, false, out float off, out int _); all++; if (got != art) { bad++; wrong.Add((Art)art + " as " + (got < 0 ? "nothing" : ((Art)got).ToString()) + " " + off.ToString("0.00")); } if (n == 0) Assert.AreEqual(art, got); } Assert.LessOrEqual(bad, 5, string.Join("\n", wrong)); }
        Assert.Less(wrong.Count, all * 0.035f, string.Join("\n", wrong)); TestContext.Progress.WriteLine($"{wrong.Count} of {all} misread");
    }
    /// <summary>A sign as people draw them in the air: parts of the wrong size, round corners, tilted and squeezed, a hook where the trigger was pressed, an end that is missing. 1: an ordinary hand, 2: one that could hardly be worse.</summary>
    static (List<float>, List<float>) Human(int art, ref Rng r, float much)
    {
        const int M = 160; var x = new float[M]; var y = new float[M]; bool back = r.Chance(0.25f); for (int i = 0; i < M; i++) { float t = i / (M - 1f); (x[i], y[i]) = Signs.On(art, back ? 1 - t : t); }
        float gx = 0, gy = 0; var px = new List<float>(); var py = new List<float>(); float a = r.Range(0, 6.3f), b = r.Range(0, 6.3f), c = r.Range(0, 6.3f); px.Add(x[0]); py.Add(y[0]);
        for (int i = 1; i < M; i++) { float t = i / (M - 1f), k = 1 + much * 0.16f * (float)(Math.Sin(a + t * 9) + Math.Sin(b + t * 17)), w = much * 0.07f * (float)(Math.Sin(c + t * 7) + Math.Sin(a + t * 15)); float dx = (x[i] - x[i - 1]) * k, dy = (y[i] - y[i - 1]) * k; gx = dx * (float)Math.Cos(w) - dy * (float)Math.Sin(w); gy = dx * (float)Math.Sin(w) + dy * (float)Math.Cos(w); px.Add(px[i - 1] + gx + 0.035f * (x[i - 1] - px[i - 1])); py.Add(py[i - 1] + gy + 0.035f * (y[i - 1] - py[i - 1])); }
        int soft = (int)(1 + much * 1.6f); var qx = new List<float>(); var qy = new List<float>(); for (int i = 0; i < M; i++) { float sx = 0, sy = 0; int n = 0; for (int j = Math.Max(0, i - soft); j <= Math.Min(M - 1, i + soft); j++) { sx += px[j]; sy += py[j]; n++; } qx.Add(sx / n); qy.Add(sy / n); }
        int f = (int)(r.Range(0, 0.035f * much) * M), e = (int)(r.Range(0, 0.035f * much) * M); qx = qx.GetRange(f, M - f - e); qy = qy.GetRange(f, M - f - e); if (r.Chance(0.4f)) { float h = r.Range(0, 6.3f), l = 0.05f * much; for (int i = 0; i < 4; i++) { qx.Insert(0, qx[0] + l * (float)Math.Cos(h)); qy.Insert(0, qy[0] + l * (float)Math.Sin(h)); } }
        float turn = r.Range(-0.13f, 0.13f) * much, zx = 1 + r.Range(-0.14f, 0.14f) * much, zy = 1 + r.Range(-0.14f, 0.14f) * much; for (int i = 0; i < qx.Count; i++) { float p = qx[i] * zx, q = qy[i] * zy; qx[i] = 0.2f * (p * (float)Math.Cos(turn) - q * (float)Math.Sin(turn)); qy[i] = 0.2f * (p * (float)Math.Sin(turn) + q * (float)Math.Cos(turn)); } return (qx, qy);
    }
    [Test] public void Close_Enough_Is_Enough()
    {
        foreach ((float much, int least, int each) in new[] { (1f, 98, 85), (2f, 90, 60) }) { var r = new Rng(77); int ok = 0, all = 0; for (int a = 0; a < ArtInfo.Count; a++) { int mine = 0; for (int n = 0; n < 20; n++) { (var x, var y) = Human(a, ref r, much); all++; if (Signs.Read(x, y, false, out float _, out int _) == a) { ok++; mine++; } } Assert.GreaterOrEqual(mine * 5, each, (Art)a + " drawn by a hand of " + much); } TestContext.Progress.WriteLine($"hand {much}: {ok * 100f / all:0.0} %"); Assert.GreaterOrEqual(ok * 100f / all, least); }
    }
    [Test] public void The_Parts_Of_A_Sign_May_Come_In_Any_Order()
    {
        foreach (Art art in new[] { Art.DivineJudgment, Art.Supernova, Art.SolarFlare, Art.VoidCollapse }) { var x = new List<float>(); var y = new List<float>(); for (int i = 0; i < 160; i++) { (float p, float q) = Signs.On((int)art, (i / 160f + 0.52f) % 1); x.Add(p); y.Add(q); } Assert.AreEqual((int)art, Signs.Read(x, y, false, out float off, out int _), art + " " + off); }
    }
    [Test] public void Scribbles_Mean_Nothing()
    {
        var r = new Rng(5); int taken = 0; for (int n = 0; n < 60; n++) { var x = new List<float> { 0 }; var y = new List<float> { 0 }; for (int i = 0; i < 24; i++) { x.Add(x[i] + r.Range(-1f, 1f)); y.Add(y[i] + r.Range(-1f, 1f)); } if (Signs.Read(x, y, false, out float _, out int _) >= 0) taken++; } Assert.Less(taken, 12);
    }
    [Test] public void The_Greater_A_Spell_The_Harder_Its_Sign()
    {
        float before = 0; for (MageRank r = MageRank.Novice; r <= MageRank.God; r++) { var of = ArtInfo.All.Where(k => k.Rank == r).Select(k => Signs.Effort((int)k.art)).ToList(); float mean = of.Average(); Assert.Greater(mean, before, r + " is harder than what comes before"); before = mean; if (r >= MageRank.Demigod) Assert.Greater(of.Min(), ArtInfo.All.Where(k => k.Rank <= MageRank.Adept).Max(k => Signs.Effort((int)k.art)) * 1.3f, "no great one is easy"); }
    }
    static void Draws(Sitting s, int art) { s.k.fire = true; s.Frame(); float x = 0, y = 0; for (int i = 0; i <= 140; i++) { (float a, float b) = Signs.On(art, i / 140f); a *= 0.4f; b *= 0.4f; if (i == 0) { s.g.mage.px.Clear(); s.g.mage.py.Clear(); s.g.mage.ink.Clear(); } s.k.lookX = (a - x) / 1.5f; s.k.lookY = -(b - y) / 1.5f; x = a; y = b; s.Frame(); } s.k.fire = false; s.Frame(); }
    [Test] public void A_Sign_Is_Drawn_Held_And_Thrown()
    {
        using var s = new Sitting(); Know(s.g, 120, s.Frame, true); s.Go(1); Press(s, MagicKey.Wand); s.Run(0.5f); float yaw = s.d.rig.yaw; int was = s.g.book.casts; Draws(s, (int)Art.Fireball); Assert.AreEqual((int)Art.Fireball, s.g.mage.held, "a circle is a ball of fire"); Assert.AreEqual(yaw, s.d.rig.yaw, 1e-4f, "the view waits"); s.Run(0.2f); Assert.AreEqual(was, s.g.book.casts, "it waits for a click"); Assert.IsTrue((s.g.Run.me.guise & Guise.Holds) != 0, "and others see it"); var wrong = new List<string>(); s.Reads("desk"); Layout.Check(s.Panel("desk"), "held", wrong);
        s.Tap(v => s.k.fire = v); Assert.IsTrue(s.Until(() => s.g.book.casts > was, 2)); Assert.AreEqual(-1, s.g.mage.held); s.Run(1); Assert.IsTrue((s.g.Run.me.guise & (Guise.Holds | Guise.Draws)) == 0); was = s.g.book.casts; Draws(s, (int)Art.MagicShield); Assert.IsTrue(s.Until(() => s.g.book.casts > was, 2), "a shield needs no aim"); s.Run(1); Draws(s, (int)Art.GodForm); Assert.IsTrue(s.Until(() => (s.g.Run.me.guise & Guise.God) != 0, 3), "whoever can draw it is a god"); s.Run(0.5f);
        s.k.magic = 1 << (int)MagicKey.Wheel; s.Run(0.3f); Assert.IsTrue(s.Panel("wheel").shown); s.Reads("wheel"); Layout.Check(s.Panel("wheel"), "chart", wrong); s.k.magic = 0; s.Run(0.2f); Assert.IsFalse(s.Panel("wheel").shown); Press(s, MagicKey.Book); s.Reads("front"); Layout.Check(s.Panel("front"), "book", wrong); s.Click("front", "sp32"); s.Run(0.1f); s.Click("front", "les"); s.Run(0.2f); Assert.That(s.Reads("front"), Does.Contain("GODLIKE")); Layout.Check(s.Panel("front"), "lesson", wrong); s.Click("front", "lb"); s.Run(0.1f); s.Click("front", "mt1"); s.Click("front", "st6"); s.Run(0.3f); s.Reads("front"); Layout.Check(s.Panel("front"), "keys", wrong); s.Click("front", "sgn"); Assert.IsFalse(s.g.settings.signs); Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
    }
    [Test] public void In_A_Headset_The_Tip_Of_The_Wand_Draws()
    {
        using var g = new Headset(); Know(g.g, 120, g.Frame, true); g.g.Go(1, Difficulty.Normal, false, true); Assert.IsTrue(g.Until(() => g.g.Run != null && g.g.InMatch && g.g.Me != null && !g.g.loading, 10)); g.Run(0.5f); PlayerBody b = g.g.body; for (int i = 0; i < 20; i++) { g.hand[1] = Quat.FromYaw(-b.arms.yaw) * (b.Sheath - b.pose.head); g.Run(0.03f); } g.rig.body.rightGrip = true; g.Run(0.3f); Assert.IsTrue(g.g.mage.Out); Vec3 mid = new Vec3(0.05f, -0.12f, 0.35f); g.hand[1] = mid; g.Run(0.4f);
        foreach (Art art in new[] { Art.Fireball, Art.ChainLightning, Art.SoulDrain })
        {
            int was = g.g.book.casts; (float sx, float sy) = Signs.On((int)art, 0); g.hand[1] = mid + new Vec3(sx, sy, 0) * 0.13f; g.Run(0.5f); g.rig.rightTrigger = true; for (int i = 0; i <= 60; i++) { (float x, float y) = Signs.On((int)art, i / 60f); g.hand[1] = mid + new Vec3(x, y, 0) * 0.13f; g.Frame(); } g.Run(0.05f); Assert.IsTrue(g.g.mage.drawing); g.rig.rightTrigger = false; g.Frame(); Assert.AreEqual((int)art, g.g.mage.held); g.hand[1] = mid; g.Run(0.5f); Assert.AreEqual(was, g.g.book.casts); g.rig.rightTrigger = true; g.Run(0.1f); g.rig.rightTrigger = false; Assert.IsTrue(g.Until(() => g.g.book.casts > was, 3), art + " is thrown"); g.Run(1.5f);
        }
        g.rig.rightHigh = true; g.Run(0.5f); Assert.IsTrue(g.g.screens.Find("wheel").shown); g.rig.rightHigh = false; g.Run(0.1f); Assert.IsFalse(g.g.screens.Find("wheel").shown);
    }
}
}
