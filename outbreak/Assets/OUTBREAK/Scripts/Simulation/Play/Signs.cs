using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// The sign of every spell: one stroke, drawn in the air with the wand. Every spell belongs to whoever can draw it: a small one is a line or a corner, and the greater it is, the harder
    /// is its sign, up to stars and flowers within a circle. What somebody draws is
    /// compared with all of them, whatever its size and wherever it is, a little crooked or stretched, from either end, and round shapes from any point.
    /// </summary>
    public static class Signs
    {
        const int N = 64; const float Pi = (float)Math.PI;
        /// <summary>One way to draw a sign: points about their middle, and which way the stroke goes at each.</summary>
        sealed class Way { public readonly float[] x = new float[N], y = new float[N], u = new float[N], v = new float[N]; }
        static readonly float[][] shapes = new float[ArtInfo.Count][]; static readonly Way[][] ways = new Way[ArtInfo.Count][];

        // ---- the signs, x to the right and y up

        static List<float> At(params float[] p) => new List<float>(p);
        static List<float> Arc(this List<float> l, float cx, float cy, float rx, float ry, float from, float to, int n = 24) { for (int i = 0; i < n; i++) { float a = from + (to - from) * i / (n - 1); l.Add(cx + rx * (float)Math.Cos(a)); l.Add(cy + ry * (float)Math.Sin(a)); } return l; }
        static List<float> And(this List<float> l, params float[] p) { l.AddRange(p); return l; }
        static List<float> Along(float from, float to, Func<float, float> x, Func<float, float> y, int n = 90) { var l = new List<float>(); for (int i = 0; i < n; i++) { float t = from + (to - from) * i / (n - 1); l.Add(x(t)); l.Add(y(t)); } return l; }
        static List<float> Spiral(float cx, float cy, float r0, float r1, float from, float to, int n) => Along(0, 1, u => cx + (r0 + (r1 - r0) * u) * C(from + (to - from) * u), u => cy + (r0 + (r1 - r0) * u) * S(from + (to - from) * u), n);
        static List<float> Star(int points, int step) { var l = new List<float>(); for (int i = 0; i <= points; i++) { float a = Pi / 2 - 2 * Pi * step * i / points; l.Add((float)Math.Cos(a)); l.Add((float)Math.Sin(a)); } return l; }
        static float S(float a) => (float)Math.Sin(a); static float C(float a) => (float)Math.Cos(a);

        static List<float> Of(Art a)
        {
            switch (a)
            {
                // a novice: one line, one corner
                case Art.ArcaneBolt: return At(-1, 0, 1, 0); case Art.Ember: return At(-.7f, -.7f, 0, .8f, .7f, -.7f); case Art.Push: return At(0, -1, 0, 1); case Art.MinorHeal: return At(-.7f, .7f, 0, -.8f, .7f, .7f);
                // an apprentice: a circle, a triangle, a bolt, an arch
                case Art.Fireball: return At().Arc(0, 0, 1, 1, Pi / 2, -1.5f * Pi, 40); case Art.FrostSpike: return At(0, 1, .95f, -.75f, -.95f, -.75f, 0, 1); case Art.LightningStrike: return At(-.8f, .9f, .8f, .9f, -.8f, -.9f, .8f, -.9f); case Art.MagicShield: return At(-.9f, -.9f).Arc(0, .1f, .9f, .9f, Pi, 0).And(.9f, -.9f);
                // an adept: links, waves, a cage, a loop in a line
                case Art.ChainLightning: return At(-1.3f, .5f, -.78f, -.5f, -.26f, .5f, .26f, -.5f, .78f, .5f, 1.3f, -.5f); case Art.InfernoWave: return Along(0, 5 * Pi, t => t / Pi * .6f - 1.5f, t => .45f * S(t), 110); case Art.IcePrison: return At(-.8f, -1, -.8f, 1, .8f, 1, .8f, -1, 0, -1, 0, .3f); case Art.Blink: return At(-1.2f, -.45f).Arc(0, .15f, .5f, .6f, -Pi / 2, 1.5f * Pi, 30).And(1.2f, -.45f);
                // an expert: a stone with its tail over the ground, a spiral, a cloud with its bolt, a knot of three
                case Art.MeteorStrike: return At(1.2f, 1.4f).Arc(0, 0, .7f, .7f, Pi * .25f, Pi * 2.5f, 34).And(-1.1f, -1.1f, 1.1f, -1.1f); case Art.GravityCrush: return Spiral(0, 0, 1, .13f, Pi / 2, -3.5f * Pi, 100); case Art.Thunderstorm: return At().Arc(0, .35f, 1.1f, .75f, Pi, 0).And(-.15f, .35f, .4f, -.3f, -.35f, -.3f, .1f, -1.1f); case Art.SoulDrain: return Along(0, 2 * Pi, t => 1.1f * S(2 * t), t => .8f * C(3 * t), 110);
                // a master: a dragon, a wall of ice, what falls in and what shoots out, the sign of life
                case Art.Dragonfire: return Spiral(0, .55f, .15f, .6f, -Pi * .2f, 2.5f * Pi, 50).Arc(0, -.6f, .65f, .55f, Pi * .5f, -Pi * .5f).And(-.9f, -1, -.6f, -.55f); case Art.FrozenApocalypse: return At(-3, -1, -3, 1, -2, 1, -2, -1, -1, -1, -1, 1, 0, 1, 0, -1, 1, -1, 1, 1, 2, 1, 2, -1, 3, -1, 3, 1); case Art.BlackHole: return Spiral(0, 0, 1, .36f, Pi, -2 * Pi, 70).And(1.6f, 0, -1.6f, 0); case Art.Resurrection: return At(-.55f, -1.3f, .55f, -1.3f, 0, -1.3f, 0, 0).Arc(0, .55f, .45f, .5f, -Pi * .5f, Pi * 1.5f, 30).And(0, 0, -.8f, 0, .8f, 0);
                // a grandmaster
                case Art.MeteorShower: return Along(0, 8 * Pi, t => t * .24f - 1.9f - .45f * S(t), t => -.6f * C(t), 150); case Art.ArcaneTornado: return At(-1.1f, 1.1f, 1.1f, .95f, -.9f, .6f, .72f, .35f, -.55f, .08f, .40f, -.18f, -.28f, -.42f, .18f, -.66f, 0, -1.2f); case Art.TimeStop: return At().Arc(0, 0, 1, 1, Pi * .75f, Pi * 2.75f, 40).And(.707f, .707f, -.707f, -.707f, .707f, -.707f, -.707f, .707f); case Art.DivineProtection: return Along(0, 2 * Pi, t => S(t) * S(t) * S(t), t => (13 * C(t) - 5 * C(2 * t) - 2 * C(3 * t) - C(4 * t)) / 16, 60).And(0, -.55f, 0, -.1f, -.45f, -.1f, .45f, -.1f);
                // a demigod
                case Art.SolarFlare: { var l = At().Arc(0, 0, .42f, .42f, Pi / 2, -1.5f * Pi, 30); for (int i = 0; i <= 16; i++) { float r = i % 2 == 0 ? 1 : .62f, w = Pi / 2 - Pi * i / 8; l.Add(r * C(w)); l.Add(r * S(w)); } return l; }
                case Art.HeavensWrath: return At(-1.2f, 1.1f, -.8f, -.5f, -.5f, 1.1f, 0, -1.2f, .5f, 1.1f, .8f, -.5f, 1.2f, 1.1f, -1.2f, 1.1f); case Art.VoidCollapse: return Along(0, 2 * Pi, t => .8f * (S(t) - S(2 * t)), t => .8f * (C(t) + C(2 * t))).Arc(0, 0, 1.6f, 1.6f, Pi / 2, -1.5f * Pi, 40); case Art.CelestialWings: return At().Arc(-1.5f, -.1f, .38f, .45f, Pi, 0, 14).Arc(-.75f, .15f, .38f, .6f, Pi, 0, 14).Arc(0, 0, .35f, .75f, Pi, 3 * Pi, 30).Arc(.75f, .15f, .38f, .6f, Pi, 0, 14).Arc(1.5f, -.1f, .38f, .45f, Pi, 0, 14);
                // a god
                case Art.Supernova: return Along(0, 2 * Pi, t => C(2 * t) * C(t), t => C(2 * t) * S(t), 110).Arc(0, 0, 1, 1, 0, 2 * Pi, 40); case Art.RealityBreak: return At(0, 1.3f, 1.3f, 0, 0, -1.3f, -1.3f, 0, 0, 1.3f, .65f, .65f, .65f, -.65f, -.65f, -.65f, -.65f, .65f, .65f, .65f, .65f, 0, 0, -.65f, -.65f, 0, 0, .65f, .65f, 0); case Art.DivineJudgment: return Star(5, 2).Arc(0, 0, 1, 1, Pi / 2, -1.5f * Pi, 40);
                case Art.PlanetaryDevastation: return At().Arc(0, 0, .6f, .6f, Pi, -Pi, 36).And(-1.5f, 0).Arc(0, 0, 1.5f, .6f, Pi, 3 * Pi, 40).And(-.6f, 0).Arc(0, 0, .6f, 1.5f, Pi, 3 * Pi, 40); default: return Star(8, 3).Arc(0, 0, 1, 1, Pi / 2, -1.5f * Pi, 40);
            }
        }

        static Signs()
        {
            for (int a = 0; a < ArtInfo.Count; a++)
            {
                List<float> p = Of((Art)a); int n = p.Count / 2; float l = 9, r = -9, b = 9, t = -9; for (int i = 0; i < n; i++) { l = Math.Min(l, p[2 * i]); r = Math.Max(r, p[2 * i]); b = Math.Min(b, p[2 * i + 1]); t = Math.Max(t, p[2 * i + 1]); } float big = Math.Max(r - l, t - b) / 2; var shape = shapes[a] = new float[n * 2]; for (int i = 0; i < n; i++) { shape[2 * i] = (p[2 * i] - (l + r) / 2) / big; shape[2 * i + 1] = (p[2 * i + 1] - (b + t) / 2) / big; }
                var x = new float[n]; var y = new float[n]; var all = new List<Way>(); bool closed = Math.Abs(shape[0] - shape[2 * n - 2]) + Math.Abs(shape[1] - shape[2 * n - 1]) < 0.1f; for (int back = 0; back < 2; back++)
                {
                    for (int i = 0; i < n; i++) { int k = back == 1 ? n - 1 - i : i; x[i] = shape[2 * k]; y[i] = shape[2 * k + 1]; } if (!closed) { all.Add(Even(x, y, n)); continue; } const int M = 96; var ex = new float[M + 1]; var ey = new float[M + 1]; Spread(x, y, n, ex, ey, M + 1); var sx = new float[M + 1]; var sy = new float[M + 1];
                    for (int from = 0; from < M; from += 6) { for (int i = 0; i <= M; i++) { sx[i] = ex[(from + i) % M]; sy[i] = ey[(from + i) % M]; } all.Add(Even(sx, sy, M + 1)); }
                }
                ways[a] = all.ToArray();
            }
        }
        /// <summary>The sign as it should be: x, y, x, y... from -1 to 1.</summary>
        public static float[] Shape(int art) => shapes[art];
        /// <summary>The point of a sign after a part of the way, 0..1.</summary>
        public static (float x, float y) On(int art, float part)
        {
            float[] p = shapes[art]; int n = p.Length / 2; float all = 0; for (int i = 1; i < n; i++) all += Far(p, i); float left = Mathx.Clamp01(part) * all; for (int i = 1; i < n; i++) { float d = Far(p, i); if (left <= d && d > 1e-6f) { float k = left / d; return (Mathx.Lerp(p[2 * i - 2], p[2 * i], k), Mathx.Lerp(p[2 * i - 1], p[2 * i + 1], k)); } left -= d; } return (p[2 * n - 2], p[2 * n - 1]);
        }
        /// <summary>How much work it is to draw a sign: how long the way is, and how much the hand has to turn.</summary>
        public static float Effort(int art)
        {
            float[] p = shapes[art]; int n = p.Length / 2; float all = 0, was = 0; bool any = false; for (int i = 1; i < n; i++) { float d = Far(p, i); if (d < 1e-5f) continue; all += d; float a = (float)Math.Atan2(p[2 * i + 1] - p[2 * i - 1], p[2 * i] - p[2 * i - 2]); if (any) { float w = Math.Abs(a - was); all += 0.5f * Math.Min(w, 2 * Pi - w); } was = a; any = true; } return all;
        }
        static float Far(float[] p, int i) { float dx = p[2 * i] - p[2 * i - 2], dy = p[2 * i + 1] - p[2 * i - 1]; return (float)Math.Sqrt(dx * dx + dy * dy); }

        // ---- reading

        /// <summary>The same stroke with points at equal distances.</summary>
        static void Spread(IReadOnlyList<float> x, IReadOnlyList<float> y, int n, float[] ox, float[] oy, int m)
        {
            float all = 0; for (int i = 1; i < n; i++) all += D(x, y, i); int k = 1; float gone = 0, d = n > 1 ? D(x, y, 1) : 0; for (int j = 0; j < m; j++) { float want = all * j / (m - 1); while (k < n - 1 && gone + d < want) { gone += d; k++; d = D(x, y, k); } float t = d > 1e-9f ? Mathx.Clamp01((want - gone) / d) : 0; ox[j] = x[k - 1] + (x[k] - x[k - 1]) * t; oy[j] = y[k - 1] + (y[k] - y[k - 1]) * t; }
        }
        static float D(IReadOnlyList<float> x, IReadOnlyList<float> y, int i) { float a = x[i] - x[i - 1], b = y[i] - y[i - 1]; return (float)Math.Sqrt(a * a + b * b); }
        static Way Even(IReadOnlyList<float> x, IReadOnlyList<float> y, int n)
        {
            var w = new Way(); Spread(x, y, n, w.x, w.y, N); float mx = 0, my = 0, s = 0; for (int i = 0; i < N; i++) { mx += w.x[i] / N; my += w.y[i] / N; } for (int i = 0; i < N; i++) { w.x[i] -= mx; w.y[i] -= my; s += (w.x[i] * w.x[i] + w.y[i] * w.y[i]) / N; } s = 1 / Math.Max(1e-6f, (float)Math.Sqrt(s)); for (int i = 0; i < N; i++) { w.x[i] *= s; w.y[i] *= s; }
            for (int i = 0; i < N; i++) { int a = Math.Max(0, i - 1), b = Math.Min(N - 1, i + 1); float u = w.x[b] - w.x[a], v = w.y[b] - w.y[a], l = Math.Max(1e-6f, (float)Math.Sqrt(u * u + v * v)); w.u[i] = u / l; w.v[i] = v / l; } return w;
        }
        /// <summary>How far two strokes are apart, in place and direction, if the first is turned a little. 0: the same.</summary>
        static float Off(Way a, Way b, float turn, int step)
        {
            float c = C(turn), s = S(turn), d = 0, t = 0; int n = 0; for (int i = step / 2; i < N; i += step, n++) { float x = a.x[i] * c - a.y[i] * s - b.x[i], y = a.x[i] * s + a.y[i] * c - b.y[i]; d += (float)Math.Sqrt(x * x + y * y); t += 1 - ((a.u[i] * c - a.v[i] * s) * b.u[i] + (a.u[i] * s + a.v[i] * c) * b.v[i]); } return (d + 0.35f * t) / n + Math.Abs(turn) * 0.15f;
        }
        /// <summary>Further off than this, a stroke means nothing. The greater the spell, the more exactly its sign has to be drawn.</summary>
        public static float Limit(int art) => 0.56f - 0.02f * (int)ArtInfo.Of(art).Rank; static readonly float[] turns = { 0, -0.12f, 0.12f, -0.24f, 0.24f };

        /// <summary>What has been drawn? -1: nothing that is known. rough: a quick look while the wand still moves. near: what it was perhaps meant to be, if it was not drawn well enough.</summary>
        public static int Read(IReadOnlyList<float> x, IReadOnlyList<float> y, bool rough, out float off, out int near)
        {
            near = -1; off = 9; int n = Math.Min(x.Count, y.Count); if (n < 2) return -1; Way w = Even(x, y, n); var by = new (float off, int art)[ArtInfo.Count]; for (int a = 0; a < by.Length; a++) { by[a] = (9, a); for (int i = 0; i < ways[a].Length; i++) { float d = Off(w, ways[a][i], 0, rough ? 4 : 3); if (d < by[a].off) by[a] = (d, a); } }
            Array.Sort(by, (p, q) => p.off.CompareTo(q.off)); if (rough) { off = by[0].off; return off < Limit(by[0].art) * 1.15f ? by[0].art : -1; }
            int mine = -1; float best = 9; for (int k = 0; k < by.Length; k++) { int a = by[k].art; if (by[k].off > by[0].off + 0.45f && mine >= 0) break; float d = 9; foreach (Way v in ways[a]) { if (Off(w, v, 0, 3) > by[k].off + 0.2f) continue; foreach (float t in turns) d = Math.Min(d, Off(w, v, t, 1)); } if (d < best) { best = d; mine = a; } }
            off = best; if (mine < 0 || best < Limit(mine)) return mine; if (best < Limit(mine) * 1.6f) near = mine; return -1;
        }
    }
}
