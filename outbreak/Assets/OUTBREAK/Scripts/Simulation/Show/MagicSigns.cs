using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// Signs drawn in the air: a burning line that throws sparks, a seal that grows behind it, the moment in which the stroke becomes the true sign, and the
    /// wheels of runes that turn round the wand and the wrist while a spell is held. Others see the same, drawn after the tip of the wand.
    /// </summary>
    public sealed partial class Magic
    {
        sealed class Trail { public readonly List<Vec3> at = new List<Vec3>(); public readonly List<float> age = new List<float>(); }
        readonly Trail[] trails = new Trail[MatchState.Players]; readonly float[] holds = new float[MatchState.Players]; float sparkIn; Vec3 penWas;
        static readonly Vec3 Forge = new Vec3(1, 0.46f, 0.10f), Ember_ = new Vec3(1, 0.78f, 0.42f);

        void Strokes(float dt)
        {
            sparkIn -= dt; Mage m = g.mage; for (int i = 0; i < s.actors.Length && i < trails.Length; i++)
            {
                Actor a = s.actors[i]; if (!a.used || !a.Survivor || !a.InPlay || a.wand == 0 || Vec3.Distance(Of(i).head, eye) > 30) { trails[i]?.at.Clear(); trails[i]?.age.Clear(); holds[i] = 0; continue; } bool own = i == g.Seat; if (own) Mine(m, dt); else Theirs(i, a, dt);
                bool held = own ? m.held >= 0 : (a.guise & Guise.Holds) != 0; holds[i] = Mathx.MoveTowards(holds[i], held ? 1 : 0, dt * (held ? 3 : 6)); if (holds[i] > 0) Kept(i, own && m.held >= 0 ? ArtInfo.Of(m.held) : null, Ease(holds[i]), own);
                if (own ? m.drawing : (a.guise & Guise.Draws) != 0) Bracelets(i, a, Forge, 0.8f, own);
            }
            if (sparkIn <= 0) sparkIn = 0.028f;
        }

        /// <summary>The own stroke, as exact as it was drawn; then what it became.</summary>
        void Mine(Mage m, float dt)
        {
            int n = m.ink.Count; if (n == 0) return; Vec3 x = m.right.Normalized, y = m.up.Normalized, z = Vec3.Cross(x, y); float unit = m.right.Length; float l = 9, r = -9, b = 9, t = -9; for (int i = 0; i < n; i++) { l = Math.Min(l, m.px[i]); r = Math.Max(r, m.px[i]); b = Math.Min(b, m.py[i]); t = Math.Max(t, m.py[i]); }
            Vec3 mid = Vec3.Zero; for (int i = 0; i < n; i++) mid += m.ink[i] / n; mid += x * (((l + r) / 2 - Mean(m.px)) * unit) + y * (((b + t) / 2 - Mean(m.py)) * unit); float half = Math.Max(0.03f, Math.Max(r - l, t - b) / 2 * unit);
            if (m.drawing)
            {
                Vec3 c = m.guess >= 0 ? Vec3.Lerp(Forge, ArtInfo.Of(m.guess).First, 0.45f) : Forge; Line(m.ink, c, 1, 1, null); Vec3 tip = m.ink[n - 1]; float full = Mathx.Clamp01(m.long_ / 2.2f * (g.desk != null ? 0.7f : 2)); Vec3 deep = (mid - eye).Normalized * 0.05f; if (half > 0.05f) { Ring(mid + deep, x, y, half * 1.45f, time * 0.5f, c, 1.5f, 0.34f, full, 7); Ring(mid + deep * 1.4f, x, y, half * 1.12f, -time * 0.8f, c, 1.3f, 0.22f, full, 21); }
                Orb(tip, 0.045f, Ember_, 5, 1, 3); for (int k = 0; k < 4; k++) { float w = time * 9 + k * Tau / 4; Ribbon(tip, tip + (x * Cos(w) + y * Sin(w)) * (0.03f + 0.02f * Rnd(Turn(5, 20), k)), 0.003f, 0.0005f, Ember_, 5, 1, 0, 0, 1, k); } Lamp(tip, c, 2.4f, 3); if (sparkIn <= 0) { Vec3 v = tip - penWas; Spit(tip, v.SqrLength > 1e-7f ? v.Normalized * -0.5f : Vec3.Zero, c, v.SqrLength > 1e-6f ? 4 : 1); penWas = tip; } return;
            }
            if (m.failedFor < 0.9f)
            {   // it falls to pieces
                float f = m.failedFor / 0.9f; Line(m.ink, Vec3.Lerp(Forge, new Vec3(0.5f, 0.05f, 0.03f), f), 1 - f, 1, (p, i) => p + Vec3.Down * (f * f * (0.25f + 0.3f * Rnd(9, i / 5))) + Way_(4, i / 5) * (0.06f * f)); if (sparkIn <= 0 && f < 0.5f) Spit(m.ink[rng.Range(0, n)], Vec3.Down * 0.3f, Forge, 2); return;
            }
            if (m.made >= 0 && m.madeFor < 0.8f)
            {   // the crooked line leaps into the true sign, and its seals open
                ArtInfo k = ArtInfo.Of(m.made); As(m.made); float u = m.madeFor / 0.8f, e = Ease(Math.Min(1, m.madeFor / 0.16f)), f = 1 - Ease(Math.Max(0, (u - 0.35f) / 0.65f)) ; Vec3 c = Vec3.Lerp(Forge, k.First, Mathx.Clamp01(u * 2.5f)); Line(m.ink, Forge, (1 - e) * 0.8f, 1, null); True(m.made, mid, x * (half * (1 + 0.10f * Sin(Math.Min(1, u * 4) * Pi_))), y * (half * (1 + 0.10f * Sin(Math.Min(1, u * 4) * Pi_))), c, e * f, 0.010f);
                Face(mid, x * (half * 2.1f * Ease(u * 1.5f)), y * (half * 2.1f * Ease(u * 1.5f)), Look.Shock, c, 2.4f, (1 - u) * 0.8f * calm, 0.3f, 5); float open = Ease(Math.Min(1, u * 2.4f)); for (int q = 0; q < 3; q++) { float lean = (q - 1) * 0.55f * open; Vec3 X = x * Cos(lean) + z * Sin(lean); Ring(mid, X, y, half * (1.30f + 0.28f * q) * (0.5f + 0.5f * open), (q % 2 == 0 ? 1 : -1) * (time * 1.6f + u * 2), q == 1 ? k.Second : c, 2, f * (0.75f - 0.15f * q), open, 3 + q * 11); }
                for (int q = 0; q < 10; q++) { float w = q * Tau / 10 - u * 2.2f; Rune(mid + (x * Cos(w) + y * Sin(w)) * (half * 1.72f * open), 0.10f * half, c, 2.6f, f, m.made * 3 + q); } Lamp(mid, c, 7 * f, 5); if (sparkIn <= 0 && u < 0.6f) for (int q = 0; q < 4; q++) { float w = rng.Range(0, Tau); Vec3 o = x * Cos(w) + y * Sin(w); Spit(mid + o * (half * 1.4f), (y * Cos(w) - x * Sin(w)) * 0.9f + o * 0.2f, c, 2); } As(-1);
            }
        }
        const float Pi_ = (float)Math.PI; static float Mean(List<float> l) { float a = 0; foreach (float v in l) a += v; return a / Math.Max(1, l.Count); }
        /// <summary>Sparks as from a grinding wheel: they fly off the line and fall.</summary>
        void Spit(Vec3 at, Vec3 way, Vec3 c, int n) { n = Math.Max(1, (int)(n * full)); g.particles.Sparks(at, way, n, 0.9f, Vec3.Lerp(c, Ember_, 0.5f) * 5); }

        /// <summary>A burning line: a wide soft glow, and a thin white-hot core that flickers.</summary>
        void Line(List<Vec3> p, Vec3 c, float strength, float thick, Func<Vec3, int, Vec3> move)
        {
            int n = p.Count, step = Math.Max(1, n / 130); if (strength <= 0.01f) return; Vec3 last = move != null ? move(p[0], 0) : p[0]; for (int i = step; ; i += step) { if (i >= n) { if (i - step >= n - 1) break; i = n - 1; } Vec3 q = move != null ? move(p[i], i) : p[i]; float u = i / (float)n, hot = 0.75f + 0.25f * Sin(time * 23 + i * 1.7f), young = 0.55f + 0.45f * u; Ribbon(last, q, 0.020f * thick, 0.020f * thick, c, 1.5f, strength * 0.55f * young, strength * 0.55f * young, u, u, 3); Ribbon(last, q, 0.0052f * thick, 0.0052f * thick, Vec3.Lerp(c, Ember_, 0.6f), 4.6f, strength * hot, strength * hot, u, u, 11); last = q; if (i == n - 1) break; }
        }
        /// <summary>The sign as it should be.</summary>
        void True(int art, Vec3 mid, Vec3 x, Vec3 y, Vec3 c, float strength, float thick)
        {
            float[] p = Signs.Shape(art); int n = p.Length / 2, step = n > 60 ? 2 : 1; if (strength <= 0.01f) return; Vec3 last = mid + x * p[0] + y * p[1]; for (int i = step; i < n + step - 1; i += step) { int k = Math.Min(i, n - 1); Vec3 q = mid + x * p[2 * k] + y * p[2 * k + 1]; Ribbon(last, q, thick * 2, thick * 2, c, 1.5f, strength * 0.5f, strength * 0.5f, 0, 1, 3); Ribbon(last, q, thick * 0.55f, thick * 0.55f, Vec3.Lerp(c, Vec3.One, 0.45f), 4.5f, strength, strength, 0, 1, 11); last = q; }
        }

        /// <summary>A spell that is held: its sign before the tip, two wheels of runes that turn against each other, and rings round the wrist.</summary>
        void Kept(int i, ArtInfo k, float e, bool own)
        {
            Vec3 tip = Point_(i), way = Aim(i), c = k != null ? k.First : Forge, h = k != null ? k.Second : Ember_; float big = own ? 0.10f : 0.20f; Frame(way, out Vec3 x, out Vec3 y); Vec3 o = tip + way * (own ? 0.05f : 0.08f); if (own) { Vec3 n = (eye - o).Normalized; Frame(n, out x, out y); x *= -1; } float beat = 1 + 0.05f * Sin(time * 5); if (k != null) True((int)k.art, o, x * (big * 0.60f * e * beat), y * (big * 0.60f * e * beat), c, e, own ? 0.0062f : 0.011f);
            if (k != null) As((int)k.art); Ring(o, x, y, big * (1.6f - 0.5f * e), time * 1.3f, c, 1.8f, e * 0.42f, 1, 17); Vec3 z = Vec3.Cross(x, y); float lean = 0.45f * Sin(time * 1.1f); Ring(o, x * Cos(lean) + z * Sin(lean), y, big * (1.9f - 0.55f * e), -time * 1.9f, h, 1.5f, e * 0.30f, 1, 29); Lamp(tip, c, 2.2f * e * beat, 3); if (sparkIn <= 0 && N(3, tip) > 0) { float w = time * 7; Vec3 q = x * Cos(w) + y * Sin(w); Spit(o + q * big, (y * Cos(w) - x * Sin(w)) * 0.6f, c, 1); } As(-1); Bracelets(i, s.actors[i], c, e, own);
        }
        /// <summary>Wheels of runes that stand round the forearm.</summary>
        void Bracelets(int i, Actor a, Vec3 c, float e, bool own) { int h = a.wand - 1; if (h < 0) return; Pose p = Of(i); Vec3 d = p.HandRot(h).Forward; Frame(d, out Vec3 x, out Vec3 y); Vec3 o = p.Hand(h); if (own) e *= Mathx.Clamp01((Vec3.Distance(o - d * 0.1f, eye) - 0.30f) * 5) * (g.desk != null ? 0.5f : 1); if (e < 0.02f) return; for (int n = 0; n < 2; n++) Ring(o - d * (0.07f + 0.05f * n), x, y, (own ? 0.072f : 0.088f) + 0.018f * n, (n == 0 ? 1 : -1.4f) * time * 1.5f, c, 1.7f, e * (own ? 0.45f : 0.7f), 1, 5 + n * 9); }

        void Theirs(int i, Actor a, float dt)
        {
            Trail t = trails[i] ?? (trails[i] = new Trail()); for (int k = 0; k < t.age.Count; k++) t.age[k] += dt; while (t.at.Count > 0 && (t.age[0] > 3.5f || t.at.Count > 130)) { t.at.RemoveAt(0); t.age.RemoveAt(0); } bool draws = (a.guise & Guise.Draws) != 0; if (draws) { Vec3 tip = Point_(i); if (t.at.Count > 0 && t.age[t.at.Count - 1] > 0.6f) { t.at.Clear(); t.age.Clear(); } if (t.at.Count == 0 || Vec3.Distance(t.at[t.at.Count - 1], tip) > 0.012f) { t.at.Add(tip); t.age.Add(0); if (sparkIn <= 0) Spit(tip, Vec3.Zero, Forge, 3); } else t.age[t.at.Count - 1] = 0; Orb(tip, 0.06f, Ember_, 5, 1, 3); Lamp(tip, Forge, 2.4f, 4); }
            if (t.at.Count > 1) Line(t.at, Forge, draws ? 1 : Mathx.Clamp01(1 - t.age[t.at.Count - 1] * 2.5f), 1.3f, null);
        }
    }
}
