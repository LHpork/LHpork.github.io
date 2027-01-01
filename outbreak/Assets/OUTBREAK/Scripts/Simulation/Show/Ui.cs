using System;
using System.Collections.Generic;
using System.Globalization;

namespace Outbreak.Simulation
{
    /// <summary>The letters and signs of the game, cut from one picture (Tools/Art/sheets.py).</summary>
    public sealed class Letters
    {
        public struct Glyph { public float x, y, w, h, ox, oy, step; public bool there; }
        public sealed class Font { public string name; public float size, ascent, line; public readonly Glyph[] by = new Glyph[256]; public readonly Dictionary<int, Glyph> more = new Dictionary<int, Glyph>(); public Glyph Of(int c) { if (c < 256 && by[c].there) return by[c]; return more.TryGetValue(c, out Glyph g) ? g : by['?']; } }
        public float width = 1024, height = 1024, spread = 6; readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>(); public readonly Dictionary<string, Glyph> icons = new Dictionary<string, Glyph>(); public float iconSize = 46;
        public Font Get(string name) => fonts[name]; public bool Has(string font) => fonts.ContainsKey(font);
        public static Letters Parse(string text)
        {
            var l = new Letters(); float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
            foreach (string row in text.Split('\n'))
            {
                string[] f = row.Trim().Split(' '); if (f.Length < 4) continue;
                if (f[0] == "s") { l.width = F(f[1]); l.height = F(f[2]); l.spread = F(f[3]); } else if (f[0] == "f") { if (f[1] == "icon") l.iconSize = F(f[2]); l.fonts[f[1]] = new Font { name = f[1], size = F(f[2]), ascent = F(f[3]), line = F(f[4]) }; }
                else if (f[0] == "g" && f.Length >= 10) { var g = new Glyph { x = F(f[3]), y = F(f[4]), w = F(f[5]), h = F(f[6]), ox = F(f[7]), oy = F(f[8]), step = F(f[9]), there = true }; if (f[1] == "icon") l.icons[f[2]] = g; else { int c = int.Parse(f[2]); Font t = l.fonts[f[1]]; if (c < 256) t.by[c] = g; else t.more[c] = g; } }
            }
            return l;
        }
    }

    /// <summary>One corner of the interface's mesh. shape: half the size, the corner radius and what it is (0 letter, 1 filled, 2 + width/100 outline, 4 ring).</summary>
    public struct UiPoint { public float x, y, z, u, v, sx, sy, r, mode; public uint color; public const int Stride = 40; }

    /// <summary>What a finger or a ray does on a panel.</summary>
    public struct Pointer { public bool on, down, held, touch; public float x, y, depth; }

    public static class Ink
    {
        public const uint White = 0xFFF2F6F4, Grey = 0xFF9AA6A6, Dim = 0xFF72828A, Cyan = 0xFF6FE6F4, Teal = 0xFF35CDB6, Amber = 0xFFFFB347, Red = 0xFFFF5A44, Green = 0xFF7CF08C, Toxic = 0xFFB8F04A, Back = 0xF00B1114, Plate = 0xFF162126, Plate2 = 0xFF1F2D33, Line = 0xFF2E434B, Black = 0xFF05080A;
        public static uint Of(Vec3 c, float a = 1) => (uint)(Mathx.Clamp01(a) * 255) << 24 | (uint)(Mathx.Clamp01(c.x) * 255) << 16 | (uint)(Mathx.Clamp01(c.y) * 255) << 8 | (uint)(Mathx.Clamp01(c.z) * 255);
        public static uint Fade(uint c, float a) => (uint)((c >> 24) * Mathx.Clamp01(a)) << 24 | c & 0xFFFFFF;
        public static uint Mix(uint a, uint b, float t) { uint r = 0; for (int s = 0; s < 32; s += 8) r |= (uint)Mathx.Lerp(a >> s & 255, b >> s & 255, Mathx.Clamp01(t)) << s; return r; }
    }

    /// <summary>
    /// The interface: panels are drawn anew from what is true, every time. A button is one line where it is needed, and it answers there. Sizes
    /// are in thousandths of a metre, from the top left corner.
    /// </summary>
    public sealed class Ui
    {
        public readonly Letters letters; public UiPoint[] points = new UiPoint[4096]; public int Count { get; private set; } public float width, height, unit = 0.001f, time, scale = 1; public readonly Pointer[] pointers = new Pointer[2];
        /// <summary>Told of what the fingers feel: the kind of click and the hand.</summary>
        public Action<string, int> felt = (_, __) => { }; /// <summary>Changes a colour on its way to the screen, for eyes that see differently.</summary>
        public Func<uint, uint> tint; /// <summary>Says something in other words, for those who have keys and no hands.</summary>
        public Func<string, string> worded; string Say(string s) => worded != null && s != null ? worded(s) : s; readonly int[] hot = new int[2], drag = new int[2], hotNow = new int[2]; float ox, oy; public bool enabled = true;
        public Ui(Letters l) { letters = l; }

        public void Begin(float w, float h, float time) { Count = 0; width = w; height = h; this.time = time; ox = oy = 0; hotNow[0] = hotNow[1] = 0; enabled = true; }
        public void End() { for (int i = 0; i < 2; i++) { if (hotNow[i] != hot[i] && hotNow[i] != 0) felt("hover", i); hot[i] = hotNow[i]; if (!pointers[i].held) drag[i] = 0; if (pointers[i].on) Dot(pointers[i]); } }
        public void Move(float x, float y) { ox = x; oy = y; }

        // ---- shapes

        void Quad(float x, float y, float w, float h, float u0, float v0, float u1, float v1, float sx, float sy, float r, float mode, uint c, float z = 0, float turn = 0)
        {
            if (Count + 4 > points.Length) { if (points.Length >= 65532) return; Array.Resize(ref points, Math.Min(65532, points.Length * 2)); } if (tint != null) c = tint(c); float cx = x + ox + w * 0.5f, cy = y + oy + h * 0.5f, s = Mathx.Sin(turn), k = Mathx.Cos(turn);
            for (int i = 0; i < 4; i++) { float dx = i == 1 || i == 2 ? w * 0.5f : -w * 0.5f, dy = i >= 2 ? h * 0.5f : -h * 0.5f; float px = cx + dx * k - dy * s, py = cy + dx * s + dy * k; points[Count++] = new UiPoint { x = (px - width * 0.5f) * unit, y = (height * 0.5f - py) * unit, z = z, u = i == 1 || i == 2 ? u1 : u0, v = i >= 2 ? v1 : v0, sx = sx, sy = sy, r = r, mode = mode, color = c }; }
        }
        public void Box(float x, float y, float w, float h, uint c, float r = 0, float z = 0) { const float e = 1.5f; Quad(x - e, y - e, w + e * 2, h + e * 2, -w / 2 - e, -h / 2 - e, w / 2 + e, h / 2 + e, w / 2, h / 2, Math.Min(r, Math.Min(w, h) / 2), 1, c, z); }
        public void Edge(float x, float y, float w, float h, uint c, float r = 0, float line = 2, float z = 0) { const float e = 1.5f; Quad(x - e, y - e, w + e * 2, h + e * 2, -w / 2 - e, -h / 2 - e, w / 2 + e, h / 2 + e, w / 2, h / 2, Math.Min(r, Math.Min(w, h) / 2), 2 + Mathx.Clamp(line, 0.5f, 90) / 100, c, z); }
        /// <summary>A ring that is filled clockwise from the top.</summary>
        public void Ring(float cx, float cy, float outer, float inner, float part, uint c, float z = 0) { const float e = 1.5f; float o = outer + e; Quad(cx - o, cy - o, o * 2, o * 2, -o, -o, o, o, outer, inner, Mathx.Clamp01(part), 4, c, z); }
        /// <summary>A line with round ends.</summary>
        public void Line(float x0, float y0, float x1, float y1, float thick, uint c, float z = 0) { const float e = 1.5f; float dx = x1 - x0, dy = y1 - y0, l = (float)Math.Sqrt(dx * dx + dy * dy) + thick, h = thick; Quad((x0 + x1 - l) / 2 - e, (y0 + y1 - h) / 2 - e, l + e * 2, h + e * 2, -l / 2 - e, -h / 2 - e, l / 2 + e, h / 2 + e, l / 2, h / 2, h / 2, 1, c, z, (float)Math.Atan2(dy, dx)); }
        void Dot(Pointer p) { ox = oy = 0; uint c = p.held ? Ink.White : Ink.Cyan; Ring(p.x, p.y, p.held ? 9 : 13, p.held ? 0 : 8, 1, c, -0.002f); }

        // ---- letters

        public float Measure(string font, float size, string s, int from = 0, int to = -1) { Letters.Font f = letters.Get(font); float k = size / f.size, x = 0; if (to < 0) to = s.Length; for (int i = from; i < to; i++) x += f.Of(s[i]).step * k; return x; }
        void Run(Letters.Font f, float size, float x, float y, string s, int from, int to, uint c, float z)
        {
            float k = size / f.size, W = letters.width, H = letters.height; for (int i = from; i < to; i++) { Letters.Glyph g = f.Of(s[i]); if (g.w > 0) Quad(x + g.ox * k, y + g.oy * k, g.w * k, g.h * k, g.x / W, g.y / H, (g.x + g.w) / W, (g.y + g.h) / H, 0, 0, letters.spread * k, 0, c, z); x += g.step * k; }
        }
        /// <summary>Writes a line, or several if a width is given. align: 0 left, 0.5 middle, 1 right. Gives back the height it took.</summary>
        public float Text(string s, float x, float y, float size, uint c, string font = "body", float align = 0, float wrap = 0, float z = 0, int most = 99, bool draw = true)
        {
            if (string.IsNullOrEmpty(s)) return 0; s = Say(s); Letters.Font f = letters.Get(font); size *= scale; float line = f.line * size / f.size, y0 = y; int start = 0, lines = 0;
            while (start < s.Length && lines < most)
            {
                int end = start, space = -1; float w = 0, k = size / f.size; while (end < s.Length && s[end] != '\n') { float step = f.Of(s[end]).step * k; if (wrap > 0 && w + step > wrap && end > start && s[end] != ' ') { if (space > start) end = space; break; } if (s[end] == ' ') space = end; w += step; end++; }
                int stop = end; while (stop > start && s[stop - 1] == ' ') stop--; if (draw) { float lw = align > 0 || log != null ? Measure(font, size, s, start, stop) : 0; if (log != null) { float top = 1e9f, low = 0; for (int i = start; i < stop; i++) { Letters.Glyph g = f.Of(s[i]); if (g.w > 0) { top = Math.Min(top, g.oy + letters.spread); low = Math.Max(low, g.oy + g.h - letters.spread); } } if (low > top) Note('t', s.Substring(start, stop - start), x - lw * align + (align > 0 && wrap > 0 ? wrap * align : 0), y + top * k, lw, (low - top) * k); } Run(f, size, x - lw * align + (align > 0 && wrap > 0 ? wrap * align : 0), y, s, start, stop, c, z); } y += line; lines++; start = end; while (start < s.Length && s[start] == ' ') start++; if (start < s.Length && s[start] == '\n') start++;
            }
            return y - y0;
        }
        /// <summary>One line that is made smaller until it fits.</summary>
        public void Fit(string s, float x, float y, float size, float room, uint c, string font = "body", float align = 0, float z = 0) { s = Say(s); float w = Measure(font, size * scale, s); if (w > room) { float k = room / w, was = scale; Text(s, x, y + size * scale * (1 - k) * 0.5f, size * k, c, font, align, 0, z); scale = was; } else Text(s, x, y, size, c, font, align, 0, z); }
        public void Icon(string name, float cx, float cy, float size, uint c, float turn = 0, float z = 0) { if (!letters.icons.TryGetValue(name, out Letters.Glyph g)) { Missing.Add(name); return; } float k = size / letters.iconSize, W = letters.width, H = letters.height; Quad(cx - g.w * k / 2, cy - g.h * k / 2, g.w * k, g.h * k, g.x / W, g.y / H, (g.x + g.w) / W, (g.y + g.h) / H, 0, 0, letters.spread * k, 0, c, z, turn); }
        public readonly HashSet<string> Missing = new HashSet<string>();

        /// <summary>What was drawn and where, if somebody wants to know: b = can be pressed, d = cannot just now, t = text. For tests and for the pictures of the screens.</summary>
        public struct Mark { public char kind; public string id; public float x, y, w, h; } public List<Mark> log;
        void Note(char kind, string id, float x, float y, float w, float h) { if (log != null) log.Add(new Mark { kind = kind, id = id, x = x + ox, y = y + oy, w = w, h = h }); }

        // ---- what can be touched

        static int Id(string s) { int h = 17; foreach (char c in s) h = h * 31 + c; return h == 0 ? 1 : h; }
        /// <summary>Whether a finger or a ray is over it, and which hand has just pressed it (-1 none).</summary>
        bool Over(int id, float x, float y, float w, float h, out int pressed) { bool over = false; pressed = -1; if (!enabled) return false; for (int i = 0; i < 2; i++) { Pointer p = pointers[i]; if (!p.on || drag[i] != 0 && drag[i] != id || p.x < x + ox || p.x > x + ox + w || p.y < y + oy || p.y > y + oy + h) continue; over = true; hotNow[i] = id; if (p.down) pressed = i; } return over; }

        /// <summary>A button. look: 0 plain, 1 the one that matters, 2 dangerous, 3 only text.</summary>
        public bool Button(string id, float x, float y, float w, float h, string text, int look = 0, string icon = null, bool on = false, bool able = true, float size = 0)
        {
            text = Say(text); Note(able && enabled ? 'b' : 'd', id, x, y, w, h); int key = Id(id); bool over = false; int hand = -1; if (able) over = Over(key, x, y, w, h, out hand); bool hit = hand >= 0; if (hit) felt("press", hand); uint tone = look == 2 ? Ink.Red : look == 1 ? Ink.Teal : Ink.Cyan, back = !able ? Ink.Fade(Ink.Plate, 0.5f) : on ? Ink.Mix(Ink.Plate, tone, 0.42f) : look == 1 ? Ink.Mix(Ink.Plate, tone, over ? 0.6f : 0.35f) : look == 2 ? Ink.Mix(Ink.Plate, tone, over ? 0.5f : 0.22f) : over ? Ink.Plate2 : Ink.Plate; float z = over ? -0.004f : 0;
            if (look != 3) { Box(x, y, w, h, back, 10, z); Edge(x, y, w, h, over || on ? tone : Ink.Line, 10, over ? 3 : 2, z); } uint ink = !able ? Ink.Dim : over ? Ink.White : look == 3 ? Ink.Grey : Ink.White; if (size == 0) size = Math.Min(34, h * 0.42f); float tw = string.IsNullOrEmpty(text) ? 0 : Measure("bold", size * scale, text), iw = icon != null ? size * 1.35f : 0, room = w - 20 - iw; if (tw > room) tw = room;
            float left = x + (w - tw - iw - (iw > 0 && tw > 0 ? 6 : 0)) / 2; if (icon != null) { Icon(icon, left + iw / 2, y + h / 2, size * 1.35f, !able ? Ink.Dim : on || over ? tone : ink, 0, z); left += iw + 6; } if (tw > 0) Fit(text, left, y + (h - size * scale * 1.2f) / 2, size, room, ink, "bold", 0, z); return hit;
        }
        public bool Toggle(string id, float x, float y, float w, float h, string text, ref bool value, bool able = true)
        {
            Note(able && enabled ? 'b' : 'd', id, x, y, w, h); int key = Id(id); bool over = false; int hand = -1; if (able) over = Over(key, x, y, w, h, out hand); if (hand >= 0) { value = !value; felt(value ? "on" : "off", hand); } Box(x, y, w, h, over ? Ink.Plate2 : Ink.Plate, 10); float size = Math.Min(30, h * 0.44f); Fit(text, x + 18, y + (h - size * scale * 1.2f) / 2, size, w - h * 1.6f - 40, able ? Ink.White : Ink.Dim); float sw = h * 1.1f, sh = h * 0.52f, sx = x + w - sw - 16, sy = y + (h - sh) / 2; Box(sx, sy, sw, sh, value ? Ink.Mix(Ink.Black, Ink.Teal, 0.7f) : Ink.Black, sh / 2); Box(value ? sx + sw - sh + 3 : sx + 3, sy + 3, sh - 6, sh - 6, able ? Ink.White : Ink.Dim, sh / 2, -0.002f); return hand >= 0;
        }
        public bool Slider(string id, float x, float y, float w, float h, string text, ref float value, float lo, float hi, float step = 0, Func<float, string> show = null)
        {
            Note(enabled ? 'b' : 'd', id, x, y, w, h); int key = Id(id); bool over = Over(key, x, y, w, h, out int hand); if (hand >= 0) { drag[hand] = key; felt("press", hand); } float was = value; float bx = x + 18, bw = w - 36, by = y + h - 24; for (int i = 0; i < 2; i++) if (drag[i] == key && pointers[i].held) { float t = Mathx.Clamp01((pointers[i].x - ox - bx) / bw), v = lo + (hi - lo) * t; if (step > 0) v = (float)Math.Round(v / step) * step; if (Math.Abs(v - value) > 1e-4f) { value = v; if (step > 0) felt("slide", i); } }
            Box(x, y, w, h, over ? Ink.Plate2 : Ink.Plate, 10); float size = Math.Min(28, h * 0.32f); Text(text, x + 18, y + 10, size, Ink.White); Text(show != null ? show(value) : ((int)Math.Round((value - lo) / (hi - lo) * 100)).ToString() + "%", x + w - 18, y + 10, size, Ink.Cyan, "bold", 1); float f = Mathx.InverseLerp(lo, hi, value); Box(bx, by, bw, 10, Ink.Black, 5); if (f > 0.01f) Box(bx, by, bw * f, 10, Ink.Teal, 5); Ring(bx + bw * f, by + 5, 14, 0, 1, Ink.White, -0.003f); return was != value;
        }
        /// <summary>One of several, side by side.</summary>
        public bool Choice(string id, float x, float y, float w, float h, string[] names, ref int value, bool able = true) { float each = (w - (names.Length - 1) * 8) / names.Length; bool hit = false; for (int i = 0; i < names.Length; i++) if (Button(id + i, x + i * (each + 8), y, each, h, names[i], 0, null, i == value, able) && i != value) { value = i; hit = true; } return hit; }
        public void Bar(float x, float y, float w, float h, float part, uint c, uint back = Ink.Black) { Box(x, y, w, h, back, h / 2); part = Mathx.Clamp01(part); if (part * w > h * 0.4f) Box(x, y, Math.Max(h, w * part), h, c, h / 2, -0.0005f); }
    }

    /// <summary>A surface in the world with something on it. The engine draws its points; what is on it is decided by whoever owns it.</summary>
    public sealed class Panel
    {
        public string id; public Vec3 at; public Quat turn = Quat.Identity; public float width, height; public bool shown = true, touchable = true, glass; /// <summary>It can be seen even when everything else is dark.</summary>
        public bool over; public Action<Ui> draw; public readonly Ui ui; public float every; float due; public int version; readonly float[] deep = { 9, 9 }; readonly bool[] was = new bool[2]; public float reach = 5; public float bright = 1;
        /// <param name="unit">Metres for one unit of the drawing.</param>
        public Panel(string id, Letters l, float width, float height, float unit = 0.001f) { this.id = id; ui = new Ui(l) { unit = unit }; this.width = width; this.height = height; }
        /// <summary>facing: the side it is read from.</summary>
        public void Face(Vec3 at, Vec3 facing, Vec3 up) { this.at = at; turn = Quat.Look(-facing, up); }
        public Vec3 Facing => turn * Vec3.Forward * -1;

        /// <summary>Where a hand is on it: a fingertip that goes through the glass, or a ray and the trigger. Gives back how far away the ray meets it (99: not at all).</summary>
        public float Point(int hand, Vec3 tip, Vec3 from, Vec3 way, bool trigger)
        {
            ref Pointer p = ref ui.pointers[hand]; bool held = trigger, pressed = trigger && !was[hand]; was[hand] = trigger; float U = ui.unit, w = width * U * 0.5f, h = height * U * 0.5f; bool dragged = p.held; p.on = p.down = p.touch = false; if (!shown || !touchable) { p.held = false; deep[hand] = 9; return 99; } Quat inv = turn.Inverse; Vec3 t = inv * (tip - at); float d = -t.z, before = deep[hand]; deep[hand] = d;
            // A fingertip at the glass touches it. A hand that is merely close and points at something still points.
            Vec3 o = inv * (from - at), r = inv * way; bool aims = r.z >= 0.05f && o.z <= -0.05f; float k = aims ? -o.z / r.z : 99; Vec3 q = o + r * k; aims = aims && k <= reach; bool meets = aims && Math.Abs(q.x) <= w && Math.Abs(q.y) <= h;
            if (Math.Abs(t.x) < w + 0.01f && Math.Abs(t.y) < h + 0.01f && d < 0.12f && d > -0.12f && (d < 0.035f || !meets)) { p.on = p.touch = true; p.depth = d; p.x = t.x / U + width * 0.5f; p.y = height * 0.5f - t.y / U; p.down = d <= 0 && before > 0 && before < 0.3f; p.held = p.down || dragged && d < 0.012f; return 0; }
            if (!meets && !(aims && dragged && held)) { p.held = false; return 99; } p.on = true; p.depth = k; p.x = q.x / U + width * 0.5f; p.y = height * 0.5f - q.y / U; p.down = pressed; p.held = pressed || dragged && held; return k;
        }
        /// <summary>The nearer panel has taken this hand.</summary>
        public void Lose(int hand) { ref Pointer p = ref ui.pointers[hand]; if (!p.touch) { p.on = p.down = p.held = false; } }
        public bool Touched => ui.pointers[0].on || ui.pointers[1].on;

        public void Update(float dt, float time) { if (!shown || draw == null) return; due -= dt; if (due > 0 && !Touched && !touched) return; touched = Touched; due = every; ui.log?.Clear(); ui.Begin(width, height, time); draw(ui); ui.End(); version++; }
        bool touched; public void Fresh() => due = 0;
    }
}
