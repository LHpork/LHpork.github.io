using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>What a mage reads: the spellbook, the wheel of spells, the row of spells that lie ready, mana, and what has just been learned.</summary>
    public sealed partial class Screens
    {
        Grimoire G => g.book; Mage Wiz => g.mage; Panel wheel, rise; int leaf, holdsKey = -1; public bool Binding => holdsKey >= 0 && menu; bool looks;
        static uint[] rankInk => Cast.RankInk; static readonly string[] elementName = { "ARCANE", "FIRE", "FROST", "STORM", "VOID", "LIGHT" };
        static uint Solid_(uint rgb) => 0xFF000000 | rgb; static uint Tone(ArtInfo k) => Ink.Mix(Solid_(k.first), 0xFFFFFFFF, 0.25f);
        void Magic_() { wheel = Make("wheel", 720, 720, 0.0006f, Wheel); wheel.every = 0.03f; rise = Make("rise", 1200, 360, 0.0008f, Rise); rise.every = 0.05f; foreach (Panel p in new[] { wheel, rise }) { p.glass = p.over = true; p.touchable = p.shown = false; } }

        /// <summary>Opens the spellbook, or closes it.</summary>
        public void Spellbook() { if (menu && menuTab == 3) { menu = false; return; } if (g.Run != null && g.State.phase == MatchPhase.Results) return; menu = true; menuTab = 3; sure = looks = false; if (Wiz.Ready != null) leaf = (int)Wiz.Ready.art; g.sound.Flat("ui_open", 0.6f, 0.9f, 0, Bus.Interface); }

        // ---- where it is

        void Arcana(in Pose me)
        {
            bool open = Wiz.wheel, fresh = open && !wheelWas, tells = Wiz.levelFor > 0 || Wiz.unlockFor > 0 || Wiz.reactFor > 0 || Wiz.gainedFor > 0; wheel.shown = open; rise.shown = tells && !open && !menu && !g.loading; wheelWas = open; if (!open && !rise.shown) return; Vec3 f = Vec3.FromYaw(me.headRot.Yaw); if (g.desk != null)
            {
                Vec3 look = me.headRot.Forward, up = me.headRot.Up; float tall = 2 * (float)Math.Tan(S.field * 0.5f * Mathx.Deg) * 0.45f; wheel.ui.unit = tall * 0.6f / 720; wheel.Face(me.head + look * 0.45f - (Wiz.Draws ? me.headRot.Right * (tall * Math.Max(0, g.desk.aspect / 2 - 0.34f)) - up * (tall * 0.10f) : Vec3.Zero), look * -1, up); rise.ui.unit = tall * 0.27f / 360; rise.Face(me.head + look * 0.45f + up * (tall * 0.28f), look * -1, up); return;
            }
            int h = Math.Max(0, Wiz.Hand); Vec3 at = me.Hand(h) + me.HandRot(h).Forward * 0.25f + Vec3.Up * 0.05f; if (Wiz.Draws) { Vec3 side = Quat.FromYaw(me.headRot.Yaw) * new Vec3(h == 1 ? -0.20f : 0.20f, 0, 0); at = me.head + f * 0.52f + side + Vec3.Down * 0.14f; } if (open) { if (fresh) wheelAt = at; wheel.ui.unit = 0.0005f; wheel.Face(wheelAt, (me.head - wheelAt).Normalized, Vec3.Up); } rise.ui.unit = 0.0009f; Vec3 r = me.head + f * 1.5f + Vec3.Up * 0.38f; rise.Face(r, (me.head - r).Normalized, Vec3.Up);
        }
        Vec3 wheelAt; bool wheelWas;

        // ---- signs

        /// <summary>The sign of a spell as one line. part: how much of it is there; a point runs along it and shows how it is drawn.</summary>
        void SignOf(Ui u, int art, float x, float y, float size, uint c, float thick = 4, float part = 1, bool runs = false)
        {
            float[] p = Signs.Shape(art); int n = p.Length / 2, step = n > 100 ? 3 : n > 60 ? 2 : 1, last = 0, to = Math.Max(1, (int)Math.Ceiling((n - 1) * Mathx.Clamp01(part))); float h = size / 2 - thick / 2; for (int i = step; last < to; i += step) { i = Math.Min(i, to); u.Line(x + p[2 * last] * h, y - p[2 * last + 1] * h, x + p[2 * i] * h, y - p[2 * i + 1] * h, thick, c); last = i; }
            if (runs) { float t = time * 0.45f % 1.25f; if (t < 1) { (float a, float b) = Signs.On(art, t); u.Ring(x + a * h, y - b * h, thick * 1.9f, 0, 1, Ink.White); } }
        }
        /// <summary>All signs one knows, to look at while one draws.</summary>
        void Chart(Ui u)
        {
            int n = 0, all = 0; for (int i = 0; i < ArtInfo.Count; i++) if (G.Has(i)) all++; int across = all <= 4 ? 2 : all <= 9 ? 3 : all <= 16 ? 4 : all <= 25 ? 5 : 6; float cell = 720f / across; u.Box(0, 0, 720, 720, 0xD0060A10, 24); u.Edge(0, 0, 720, 720, Ink.Fade(rankInk[(int)G.Rank], 0.8f), 24, 3); for (int i = 0; i < ArtInfo.Count; i++) { if (!G.Has(i)) continue; ArtInfo k = ArtInfo.Of(i); float x = (n % across + 0.5f) * cell, y = (n / across + 0.5f) * cell; n++; bool can = Wiz.Rest(i) <= 0 && Wiz.Mana >= k.mana; if (Wiz.guess == i && Wiz.drawing || Wiz.held == i) u.Box(x - cell / 2 + 6, y - cell / 2 + 6, cell - 12, cell - 12, Ink.Fade(Tone(k), 0.25f), 14); SignOf(u, i, x, y - cell * 0.08f, cell * 0.60f, can ? Tone(k) : Ink.Dim, 4, 1, all <= 9); u.Fit(k.name, x, y + cell * 0.31f, 22, cell - 14, can ? Ink.White : Ink.Dim, "bold", 0.5f); }
        }

        // ---- the wheel

        void Wheel(Ui u)
        {
            if (Wiz.Draws) { Chart(u); return; } const float C = 360; float grow = Mathx.Clamp01(Wiz.wheelFor * 9); u.Ring(C, C, 345 * grow, 150, 1, 0xB0070B12); u.Ring(C, C, 348 * grow, 343 * grow, 1, Ink.Fade(rankInk[(int)G.Rank], 0.8f)); u.Ring(C, C, 150, 146, 1, Ink.Fade(rankInk[(int)G.Rank], 0.5f)); for (int i = 0; i < 24; i++) { float t = i / 24f * Mathx.Tau + time * 0.1f; u.Icon("dot", C + Mathx.Sin(t) * 330 * grow, C - Mathx.Cos(t) * 330 * grow, 5, Ink.Fade(Ink.White, 0.4f)); }
            for (int i = 0; i < ArtInfo.Slots; i++)
            {
                float t = i / (float)ArtInfo.Slots * Mathx.Tau, x = C + Mathx.Sin(t) * 246 * grow, y = C - Mathx.Cos(t) * 246 * grow; int art = G.At(i); bool on = Wiz.over == i, now = G.slot == i; u.Ring(x, y, on ? 76 : 64, 0, 1, on ? Ink.Fade(art >= 0 ? Tone(ArtInfo.Of(art)) : Ink.Grey, 0.45f) : 0xC0101820); if (now) u.Ring(x, y, 68, 64, 1, Ink.White); if (art < 0) { u.Ring(x, y, 5, 0, 1, Ink.Dim); continue; }
                ArtInfo k = ArtInfo.Of(art); bool pays = Wiz.Mana >= k.mana; float rest = Wiz.RestPart(art); u.Ring(x, y, on ? 76 : 64, on ? 70 : 59, 1, Ink.Fade(Tone(k), 0.35f)); u.Ring(x, y, on ? 76 : 64, on ? 70 : 59, 1 - rest, Tone(k)); u.Icon(k.icon, x, y - (rest > 0 ? 8 : 0), on ? 66 : 54, pays ? Tone(k) : Ink.Dim); if (rest > 0) u.Text(((int)Math.Ceiling(Wiz.Rest(art))).ToString(), x, y + 20, 26, Ink.White, "bold", 0.5f);
            }
            int o = Wiz.over >= 0 ? G.At(Wiz.over) : G.Ready; if (o >= 0) { ArtInfo k = ArtInfo.Of(o); u.Fit(k.name, C, C - 54, 34, 250, Tone(k), "title", 0.5f); u.Text(elementName[(int)k.element], C, C - 8, 22, Ink.Grey, "bold", 0.5f); u.Text(k.mana + " MANA", C, C + 24, 24, Wiz.Mana >= k.mana ? 0xFF8CC8FF : Ink.Red, "bold", 0.5f); } else u.Text("EMPTY", C, C - 16, 28, Ink.Dim, "bold", 0.5f);
        }

        // ---- what has just been learned

        void Rise(Ui u)
        {
            uint c = rankInk[(int)(g.Me != null && g.Me.used ? ArtInfo.RankOf(g.Me.mage) : G.Rank)]; if (Wiz.levelFor > 0)
            {
                float total = Wiz.rankNow ? 5 : 3, age = total - Wiz.levelFor, a = Mathx.Clamp01(age * 5) * Mathx.Clamp01(Wiz.levelFor * 2), w = Mathx.Clamp01(age * 2.4f); w = 1 - (1 - w) * (1 - w); u.Box(600 - 460 * w, 56, 920 * w, 210, Ink.Fade(0xE0060A12, a), 20); u.Box(600 - 420 * w, 60, 840 * w, 4, Ink.Fade(c, a)); u.Box(600 - 420 * w, 258, 840 * w, 4, Ink.Fade(c, a)); for (int i = 0; i < 12; i++) { float s = i * 2.4f + age * (0.6f + i % 3 * 0.2f); u.Icon("star", 600 + (float)Math.Sin(s) * 440 * w, 160 + (float)Math.Cos(s * 1.3f) * 90, 10 + i % 4 * 5, Ink.Fade(c, a * (0.4f + 0.4f * (float)Math.Sin(age * 6 + i)))); }
                u.Text(Wiz.rankNow ? ArtInfo.RankNames[(int)ArtInfo.RankOf(Wiz.levelNow)] : "MAGIC LEVEL " + Wiz.levelNow, 600, 84, Wiz.rankNow ? 92 : 78, Ink.Fade(Ink.White, a), "title", 0.5f); var p = ArtInfo.Passives[(int)ArtInfo.RankOf(Wiz.levelNow)]; u.Text(Wiz.rankNow ? "LEVEL " + Wiz.levelNow + "   " + p.name + ": " + p.line : "One more point for your spellbook", 600, 200, 30, Ink.Fade(c, a), "bold", 0.5f); return;
            }
            if (Wiz.unlockFor > 0 && Wiz.unlocked.Count > 0)
            {
                ArtInfo k = ArtInfo.Of(Wiz.unlocked.Peek()); float age = 4 - Wiz.unlockFor, a = Mathx.Clamp01(age * 5) * Mathx.Clamp01(Wiz.unlockFor * 2), x = 250 + 60 * (1 - Mathx.Clamp01(age * 4)); u.Box(x, 80, 700, 170, Ink.Fade(0xE0060A12, a), 20); u.Edge(x, 80, 700, 170, Ink.Fade(Tone(k), a), 20, 3); u.Ring(x + 90, 165, 62, 56, Mathx.Clamp01(age * 1.5f), Ink.Fade(Tone(k), a)); if (Wiz.Draws) SignOf(u, (int)k.art, x + 90, 165, 78, Ink.Fade(Tone(k), a), 5, Mathx.Clamp01(age * 1.1f)); else u.Icon(k.icon, x + 90, 165, 72, Ink.Fade(Tone(k), a)); u.Text(Wiz.Draws ? "NEW SPELL: DRAW THIS SIGN" : "NEW SPELL", x + 180, 98, 24, Ink.Fade(Ink.Grey, a), "bold"); u.Fit(k.name, x + 180, 124, 52, 500, Ink.Fade(Ink.White, a), "title"); u.Fit(k.line, x + 180, 192, 26, 500, Ink.Fade(Ink.Grey, a)); return;
            }
            if (Wiz.reactFor > 0 && Wiz.react != Reaction.None) { float age = 1.6f - Wiz.reactFor, a = Mathx.Clamp01(Wiz.reactFor * 2.5f), s = 60 + 26 * (1 - Mathx.Clamp01(age * 7)); u.Text(ArtInfo.NameOf(Wiz.react), 600, 200 - age * 16, s, Ink.Fade(Ink.Amber, a), "title", 0.5f); } if (Wiz.gainedFor > 0) { float a = Mathx.Clamp01(Wiz.gainedFor); u.Text("+" + (int)Wiz.gained + " MAGIC XP", 600, 290, 30, Ink.Fade(c, a), "bold", 0.5f); }
        }

        // ---- while playing

        /// <summary>At a desk: the eight places, mana and rank at the lower edge. Only as long as the wand is out does it take room.</summary>
        void Bar_(Ui u, Actor a, float W, float H)
        {
            if (!Wiz.Can) return; uint c = rankInk[(int)ArtInfo.RankOf(a.mage)]; bool on = a.wand > 0; float mana = Wiz.Mana / Wiz.ManaMost, x0 = 28, y0 = stateTop - 74; u.Box(x0, y0, 236, 64, 0x7005080A, 8); u.Icon("star", 48, y0 + 18, 26, c); u.Bar(72, y0 + 12, 180, 12, mana, 0xFF4FA8FF); u.Text("LEVEL " + a.mage + "  " + ArtInfo.RankNames[(int)ArtInfo.RankOf(a.mage)], 40, y0 + 34, 18, c, "bold"); u.Bar(40, y0 + 57, 212, 4, LevelPart(a.artBase + a.lore), c);
            if (!on) { if (g.desk.since < 90 || S.showHints && G.casts < 5) Key(u, 30, y0 - 44, MagicKeys.Show(S.keys[0]), "WAND", c, 20); return; } const float w = 86; float x = W / 2 - 4 * w, y = H - 100 - (g.Run != null && g.Run.belt.Count > 0 ? 84 : 0); if (Wiz.Ready != null) { ArtInfo k = Wiz.Ready; Shade(u, k.name, W / 2, y - 40, 26, Tone(k), "bold", 0.5f); }
            if (Wiz.Draws) { Drawn_(u, a, x, y, W); if (!Wiz.wheel && S.showHints && G.casts < 12) { float ky = y0 - 44; void Do(string key, string what) { Key(u, 30, ky, key, what, Ink.White, 20); ky -= 38; } Do(MagicKeys.Show(S.keys[2]), "SPELLBOOK"); Do(MagicKeys.Show(S.keys[1]), "HOLD: ALL SIGNS"); Do("CLICK", "THROW THE SPELL"); Do("HOLD CLICK", "DRAW A SIGN"); } return; }
            for (int i = 0; i < ArtInfo.Slots; i++) { int art = G.At(i); float px = x + i * w; bool now = G.slot == i; u.Box(px, y, w - 8, 78, art >= 0 ? 0xC80A1018 : 0x500A1018, 10); u.Edge(px, y, w - 8, 78, now ? Ink.White : art >= 0 ? Ink.Fade(Tone(ArtInfo.Of(art)), 0.5f) : Ink.Line, 10, now ? 3 : 2); u.Text((i + 1).ToString(), px + 7, y + 3, 17, now ? Ink.White : Ink.Grey, "bold"); if (art < 0) continue; ArtInfo k = ArtInfo.Of(art); float rest = Wiz.RestPart(art); u.Icon(k.icon, px + w / 2 - 4, y + 38, 44, Wiz.Mana >= k.mana && rest <= 0 ? Tone(k) : Ink.Dim); if (rest > 0) { u.Box(px + 2, y + 2 + 74 * (1 - rest), w - 12, 74 * rest, 0xA0000000, 8); u.Text(((int)Math.Ceiling(Wiz.Rest(art))).ToString(), px + w / 2 - 4, y + 22, 28, Ink.White, "bold", 0.5f); } u.Text(((int)k.mana).ToString(), px + w - 14, y + 56, 15, Wiz.Mana >= k.mana ? 0xFF8CC8FF : Ink.Red, "bold", 1); }
            if (a.weaving != 0) { ArtInfo k = ArtInfo.Of(a.weaving - 1); u.Ring(W / 2, H / 2, 58, 52, 1, 0x7005080A); u.Ring(W / 2, H / 2, 58, 52, (time * 1.6f) % 1, Tone(k)); } if (S.showHints && G.casts < 12) { float ky = y0 - 44; void Do(string key, string what) { Key(u, 30, ky, key, what, Ink.White, 20); ky -= 38; } Do(MagicKeys.Show(S.keys[2]), "SPELLBOOK"); Do(MagicKeys.Show(S.keys[1]), "HOLD: WHEEL OF SPELLS"); Do("1 to 8", "CHOOSE A SPELL"); Do("CLICK", "CAST"); }
        }
        /// <summary>What the wand holds, or what the stroke looks like, and what still has to rest.</summary>
        void Drawn_(Ui u, Actor a, float x, float y, float W)
        {
            if (Wiz.held >= 0) { ArtInfo k = ArtInfo.Of(Wiz.held); u.Box(W / 2 - 46, y - 8, 92, 92, 0xC80A1018, 46); SignOf(u, Wiz.held, W / 2, y + 38, 58, Tone(k), 4); u.Ring(W / 2, y + 38, 46, 42, 1 - Wiz.heldFor / 20, Tone(k)); } else if (Wiz.drawing) u.Ring(W / 2, y + 38, 30, 26, (time * 1.2f) % 1, Wiz.guess >= 0 ? Tone(ArtInfo.Of(Wiz.guess)) : Ink.Amber);
            int n = 0; for (int i = 0; i < ArtInfo.Count && n < 6; i++) { if (Wiz.Rest(i) < 0.6f) continue; ArtInfo k = ArtInfo.Of(i); float px = W / 2 + 90 + n++ * 62; u.Ring(px, y + 40, 26, 22, 1 - Wiz.RestPart(i), Ink.Fade(Tone(k), 0.8f)); u.Icon(k.icon, px, y + 34, 24, Ink.Dim); u.Text(((int)Math.Ceiling(Wiz.Rest(i))).ToString(), px, y + 42, 18, Ink.White, "bold", 0.5f); }
        }
        static float LevelPart(int xp) { (int l, int into, int need) = ArtInfo.LevelOf(xp); return l >= ArtInfo.Top ? 1 : into / (float)need; }
        /// <summary>With a headset: beside the hand that holds the wand hangs what lies ready, and how much mana there is.</summary>
        void Ready_(Ui u)
        {
            Actor a = g.Me; ArtInfo k = Wiz.Ready; if (a == null) return; uint c = k != null ? Tone(k) : Ink.Grey; u.Box(0, 0, u.width, u.height, 0xB0060A10, 16); if (k != null) { float rest = Wiz.RestPart((int)k.art); u.Ring(38, 38, 30, 26, 1 - rest, c); u.Icon(k.icon, 38, 38, 36, rest > 0 || Wiz.Mana < k.mana ? Ink.Dim : c); u.Fit(rest > 0 ? k.name + "  " + (int)Math.Ceiling(Wiz.Rest((int)k.art)) : k.name, 80, 8, 30, u.width - 92, Ink.White, "bold"); } else u.Fit(Wiz.Draws ? Wiz.drawing ? "..." : "HOLD THE TRIGGER, DRAW" : "NO SPELL", 80, 10, 26, u.width - 92, Ink.Grey, "bold"); u.Bar(80, 50, u.width - 96, 12, Wiz.Mana / Wiz.ManaMost, 0xFF4FA8FF);
        }

        // ---- the spellbook

        void Book_(Ui u)
        {
            int level = G.Level; (int _, int into, int need) = ArtInfo.LevelOf(G.xp); uint c = rankInk[(int)G.Rank]; u.Fit(ArtInfo.RankNames[(int)G.Rank], 30, 96, 34, 226, c, "title"); u.Text("LEVEL " + level, 264, 102, 26, Ink.White, "bold"); u.Bar(390, 112, 250, 12, LevelPart(G.xp), c); u.Text(level >= ArtInfo.Top ? "STARS  " + G.Stars : into + " / " + need + " XP", 390, 126, 18, Ink.Grey, "bold");
            const float X = 176, Y = 152, W = 92, H = 66; for (int r = 0; r < 8; r++) { bool has = (int)G.Rank >= r; u.Fit(ArtInfo.RankNames[r], X - 12, Y + r * H + 12, 21, 148, has ? rankInk[r] : Ink.Dim, "bold", 1); u.Text("FROM " + ArtInfo.RankAt[r], X - 12, Y + r * H + 36, 15, Ink.Dim, "bold", 1); }
            int[] n = new int[8]; for (int i = 0; i < ArtInfo.Count; i++) { ArtInfo k = ArtInfo.Of(i); int r = (int)k.Rank; float x = X + n[r]++ * W, y = Y + r * H; bool has = G.Has(i); if (u.Button("sp" + i, x, y, W - 8, H - 8, "", 0, null, leaf == i)) { leaf = i; looks = false; } u.Icon(has ? k.icon : "lock", x + 30, y + 29, has ? 38 : 24, has ? Tone(k) : Ink.Dim); if (has) { for (int p = 0; p < ArtInfo.MostUp; p++) u.Ring(x + 58 + p % 3 * 9, y + 18 + p / 3 * 9, 3, 0, 1, p < G.up[i] ? Tone(k) : Ink.Line); int kn = G.Known(i); if (kn > 0) u.Text("M" + kn, x + 66, y + 34, 15, Ink.Amber, "bold", 0.5f); } else u.Text(k.level.ToString(), x + 62, y + 18, 20, Ink.Dim, "bold", 0.5f); }
            if (looks) { Looks_(u); return; } Detail(u, ArtInfo.Of(leaf), 664, 96, 472);
            // what lies ready
            if (Wiz.Draws) { bool has = G.Has(leaf); u.Box(664, 612, 460, 92, 0xFF0D151A, 12); if (has) SignOf(u, leaf, 716, 658, 72, Tone(ArtInfo.Of(leaf)), 4, 1, true); else u.Icon("lock", 716, 658, 34, Ink.Dim); u.Text(has ? "ITS SIGN" : "ITS SIGN IS STILL HIDDEN", 776, 620, 20, Ink.Grey, "bold"); if (has) u.Text(ArtInfo.Of(leaf).Kind && ArtInfo.Of(leaf).reach <= 0 ? "One stroke, from either end. It works as soon as the sign is done." : "One stroke, from either end. Then aim and throw it.", 776, 644, 20, Ink.White, "body", 0, 340); return; }
            float by = 612; u.Text("READY", 664, by - 2, 18, Ink.Grey, "bold"); for (int i = 0; i < ArtInfo.Slots; i++) { int art = G.At(i); float x = 664 + i * 59; if (u.Button("ba" + i, x, by + 22, 53, 62, "", 0, null, art == leaf)) { if (G.Has(leaf) && art != leaf) { G.Lay(i, leaf); g.sound.Flat("ui_ok", 0.6f, 1, 0, Bus.Interface); Learned(); } else if (art == leaf) { G.bar[i] = 0; Learned(); } } if (art >= 0) u.Icon(ArtInfo.Of(art).icon, x + 26, by + 56, 32, Tone(ArtInfo.Of(art))); u.Text((i + 1).ToString(), x + 6, by + 24, 13, Ink.Dim, "bold"); }
        }
        /// <summary>Something in the grimoire was decided: write it down, and tell the host.</summary>
        void Learned() { g.shelf.dirty = true; g.Changed(); g.Save(); }

        void Detail(Ui u, ArtInfo k, float x, float y, float w)
        {
            int i = (int)k.art, l = Math.Max(G.Level, k.level); bool has = G.Has(i); byte now = ArtInfo.Skill(G.up[i], G.Known(i)), next = ArtInfo.Skill(Math.Min(ArtInfo.MostUp, G.up[i] + 1), G.Known(i)); bool more = has && G.up[i] < ArtInfo.MostUp; u.Box(x - 12, y, w + 24, 506, 0xFF0D151A, 14); u.Icon(has ? k.icon : "lock", x + 34, y + 46, 60, has ? Tone(k) : Ink.Dim); u.Fit(k.name, x + 76, y + 12, 38, w - 80, has ? Ink.White : Ink.Grey, "title"); u.Text(ArtInfo.RankNames[(int)k.Rank] + "   " + elementName[(int)k.element], x + 76, y + 58, 19, Tone(k), "bold"); u.Text(k.line, x + 4, y + 92, 24, Ink.Grey, "body", 0, w, 0, 2);
            float ry = y + 156; void Row(string name, string a, string b) { u.Text(name, x + 4, ry, 22, Ink.Grey, "bold"); u.Text(a, x + 270, ry, 22, Ink.White, "bold", 1); if (more && b != a) { u.Icon("right", x + 302, ry + 13, 20, Ink.Green); u.Text(b, x + 330, ry, 22, Ink.Green, "bold"); } ry += 29; } string N(float v) => v >= 20 ? ((int)Math.Round(v)).ToString() : v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            if (!k.Kind) Row("DAMAGE", N(k.Power(l, now)), N(k.Power(l, next))); else Row("STRENGTH", (int)Math.Round(k.Worth(l, now) * 100) + " %", (int)Math.Round(k.Worth(l, next) * 100) + " %"); if (k.reach > 0) Row("REACH", N(k.Far(l, now)) + " m", N(k.Far(l, next)) + " m"); if (k.radius > 1) Row("SIZE", N(k.Wide(l, now)) + " m", N(k.Wide(l, next)) + " m"); if (k.lasts > 0.5f) Row("LASTS", N(k.lasts) + " s", N(k.lasts) + " s"); Row("MANA", N(k.mana), N(k.mana)); Row("COMES BACK IN", N(k.Rest(l, now)) + " s", N(k.Rest(l, next)) + " s");
            string weak = ""; for (Creature c = Creature.Stalker; c <= Creature.Origin; c++) if (!k.Kind && ArtInfo.Hurts(c, k.element) >= 1.3f) weak += (weak == "" ? "" : ", ") + c; if (weak != "") { u.Fit("STRONG AGAINST  " + weak.ToUpperInvariant(), x + 4, ry + 2, 19, w - 8, Ink.Amber, "bold"); }
            float my = y + 372; if (!has) { u.Icon("lock", x + 24, my + 30, 32, Ink.Dim); u.Text("NEEDS MAGIC LEVEL " + k.level, x + 50, my + 14, 26, Ink.White, "bold"); u.Bar(x + 4, my + 56, w - 8, 10, ArtInfo.Total(G.Level) >= ArtInfo.Total(k.level) ? 1 : G.xp / (float)ArtInfo.Total(k.level), Tone(k)); }
            else { int kn = G.Known(i), goal = kn < Grimoire.Mastery.Length ? Grimoire.Mastery[kn] : 0, from = kn > 0 ? Grimoire.Mastery[kn - 1] : 0; u.Text("MASTERY " + kn + (goal > 0 ? "   " + G.practice[i] + " / " + goal : "   COMPLETE"), x + 4, my, 20, Ink.Amber, "bold"); u.Bar(x + 4, my + 26, w - 8, 8, goal > 0 ? (G.practice[i] - from) / (float)(goal - from) : 1, Ink.Amber); if (u.Button("bet", x, my + 44, w, 62, more ? "IMPROVE   " + G.Price(i) + (G.Price(i) == 1 ? " POINT" : " POINTS") + "   (" + G.up[i] + " / " + ArtInfo.MostUp + ")" : "AS GOOD AS IT GETS", 1, "plus", false, G.CanBetter(i)) && G.Better(i)) { g.sound.Flat("art_unlock", 0.6f, 1.2f, 0, Bus.Interface); Learned(); } }
            u.Text("POINTS  " + G.Points, x + 4, y + 484 - 2, 20, G.Points > 0 ? Ink.Green : Ink.Dim, "bold"); if (u.Button("wl", x + w - 190, y + 480, 190, 30, "MY WAND", 0, null)) looks = true;
        }

        static readonly string[] wandNames = { "ASH", "COPPER THREAD", "GREEN BRONZE", "RUNED EBONY", "AMETHYST", "STARSILVER", "SUNGOLD", "FRACTURE" };
        /// <summary>The wand grows with its rank; whoever likes an earlier one better can keep it. What every rank gives stands beside it.</summary>
        void Looks_(Ui u)
        {
            float x = 664, y = 96; u.Box(x - 12, y, 496, 620, 0xFF0D151A, 14); u.Text("MY WAND", x + 4, y + 10, 34, Ink.White, "title"); if (u.Button("wb", x + 340, y + 12, 130, 44, "BACK")) looks = false; for (int r = 0; r < 8; r++) { bool has = (int)G.Rank >= r; float ry = y + 66 + r * 58; if (u.Button("wn" + r, x, ry, 190, 52, has ? wandNames[r] : "LEVEL " + ArtInfo.RankAt[r], 0, has ? null : "lock", G.Look == r, has, 19)) { G.wand = r == (int)G.Rank ? (byte)255 : (byte)r; Learned(); } u.Fit(ArtInfo.Passives[r].name, x + 204, ry + 3, 20, 264, has ? rankInk[r] : Ink.Dim, "bold"); u.Fit(ArtInfo.Passives[r].line, x + 204, ry + 27, 18, 264, has ? Ink.White : Ink.Dim); }
            if (!forget) { if (u.Button("fg", x, y + 546, 472, 54, "TAKE ALL POINTS BACK   (" + G.Spent + ")", 0, null, false, G.Spent > 0 && !g.InMatch)) forget = true; } else { if (u.Button("fy", x, y + 546, 232, 54, "YES, TAKE THEM", 2)) { G.Forget(); forget = false; Learned(); } if (u.Button("fn", x + 240, y + 546, 232, 54, "NO")) forget = false; }
        }
        bool forget;

        // ---- the keys of the wand

        void KeysTab(Ui u, float x, float y, float w, float row)
        {
            u.Toggle("sgn", x, y + (g.desk == null ? 250 : 376), w, 66, "Draw spells in the air (off: choose them from a wheel)", ref S.signs); if (g.desk == null && S.signs) { u.Text("The wand hangs at your belt. Reach across your body and grip it; let go, and it hangs there again.\n\nHold the trigger and draw the sign of a spell. Let go, aim, and pull the trigger to throw it.   Upper button kept down: all signs.", x + 6, y + 10, 28, Ink.White, "body", 0, w - 12); return; }
            if (g.desk == null) { u.Text("The wand hangs at your belt. Reach across your body and grip it; let go, and it hangs there again.\n\nTrigger: cast.   Upper button: next spell. Keep it down: the wheel.\n\nSpells, points and wands are in the SPELLS part of this menu.", x + 6, y + 10, 30, Ink.White, "body", 0, w - 12); return; }
            float half = (w - 14) / 2; for (int i = 0, n = 0; i < MagicKeys.Count; i++) { if (S.signs && (i == (int)MagicKey.Cast || i == (int)MagicKey.Last)) continue; float px = x + n % 2 * (half + 14), py = y + n++ / 2 * 92; u.Text(!S.signs ? MagicKeys.Does[i] : i == (int)MagicKey.Wheel ? "All signs (hold)" : i == (int)MagicKey.Next ? "Let a held spell go" : MagicKeys.Does[i], px + 6, py + 24, 26, Ink.White); if (u.Button("mk" + i, px + half - 190, py, 190, 78, holdsKey == i ? "PRESS A KEY" : MagicKeys.Show(S.keys[i]), holdsKey == i ? 1 : 0)) { holdsKey = holdsKey == i ? -1 : i; keyIn = 0.2f; } }
            if (holdsKey >= 0 && (keyIn -= 0.05f) <= 0 && g.desk.Pressed > 0) { MagicKeys.Give(S.keys, (MagicKey)holdsKey, g.desk.Pressed); holdsKey = -1; g.Changed(); g.sound.Flat("ui_ok", 0.6f, 1, 0, Bus.Interface); } if (u.Button("mks", x, y + 290, half, 70, "AS IT WAS AT FIRST")) { Array.Copy(MagicKeys.Standard(), S.keys, MagicKeys.Count); g.Changed(); } u.Text(S.signs ? "With the wand in your hand, hold the left button and draw the sign of a spell with the mouse. Let go, aim, and click to throw it." : "With the wand in your hand, 1 to 8 choose a spell, the wheel of the mouse goes through them, and a click casts.", x + half + 24, y + 288, 24, Ink.Grey, "body", 0, half - 14);
        }
        float keyIn;
    }
}
