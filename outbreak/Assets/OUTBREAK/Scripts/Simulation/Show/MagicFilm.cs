using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// Magic as one knows it from films about wizards, drawn anew: liquid light that whips out of a wand, a stag of silver that runs round whoever is
    /// protected, horses and birds of fire, rags that hang in the air, leaves out of old books. Animals are real bodies (Familiar) that the stage draws like
    /// any other; their flames, ribbons and mist hang on to their bones here. All of it is worked out anew every frame from the time alone.
    /// </summary>
    public sealed partial class Magic
    {
        // ---- bodies

        /// <summary>A ring of a skin: its middle, and how far it goes to the side and up.</summary>
        struct Hoop { public Vec3 at, x, y, lean; public float along; }
        Hoop[] hoops = new Hoop[96], rounder = new Hoop[96]; int hooped;
        void Add_(Vec3 at, Vec3 x, Vec3 y, float along) { if (hooped < hoops.Length) hoops[hooped++] = new Hoop { at = at, x = x, y = y, along = along }; }
        /// <summary>A skin over the rings that have been laid, brightest where it turns away from the eye. near: the colour where one looks straight at it.</summary>
        void Skin(int sides, Look how, Vec3 c, Vec3 near, float glow, float k, float seed)
        {
            if (full > 0.6f && hooped > 4 && hooped < 32 && Vec3.Distance(hoops[hooped / 2].at, eye) < 8 && count < Most * 0.6f)
            {   // near the eye: another ring between every two, on a curve through all of them
                int n = 0; Hoop Of_(int j) => hoops[Mathx.Clamp(j, 0, hooped - 1)]; Vec3 Mid(Vec3 a, Vec3 b, Vec3 c_, Vec3 d) => (b + c_) * 0.5625f - (a + d) * 0.0625f; for (int j = 0; j < hooped; j++) { rounder[n++] = hoops[j]; if (j + 1 < hooped) { Hoop a = Of_(j - 1), b = Of_(j), e = Of_(j + 1), d = Of_(j + 2); rounder[n++] = new Hoop { at = Mid(a.at, b.at, e.at, d.at), x = Mid(a.x, b.x, e.x, d.x), y = Mid(a.y, b.y, e.y, d.y), along = (b.along + e.along) / 2 }; } } (hoops, rounder) = (rounder, hoops); hooped = n;
            }
            for (int j = 0; j < hooped; j++)
            {   // a body that grows thicker turns its skin back, one that tapers turns it ahead
                ref Hoop a = ref hoops[Math.Max(0, j - 1)], b = ref hoops[Math.Min(hooped - 1, j + 1)]; Vec3 d = b.at - a.at; float far = d.Length, ra = (a.x.Length + a.y.Length) * 0.5f, rb = (b.x.Length + b.y.Length) * 0.5f, r = Math.Max(1e-3f, (hoops[j].x.Length + hoops[j].y.Length) * 0.5f); hoops[j].lean = far > 1e-4f ? d * (Mathx.Clamp((ra - rb) / far, -4, 4) / (far * r)) : default;
            }
            float gone = hooped > 0 ? Mathx.Clamp01((Vec3.Distance(hoops[hooped / 2].at, eye) - 0.35f) / 0.5f) : 0; k *= gone; if (k > 0.01f) for (int j = 0; j + 1 < hooped; j++) for (int i = 0; i < sides && count < Most; i++, count++) for (int q = 0; q < 4; q++)
            {
                ref Hoop r = ref hoops[q >= 2 ? j + 1 : j]; float u = (i + (q == 1 || q == 2 ? 1 : 0)) / (float)sides, w = u * Tau, cs = Cos(w), sn = Sin(w); Vec3 p = r.at + r.x * cs + r.y * sn, n = r.x * (cs / Math.Max(1e-4f, r.x.SqrLength)) + r.y * (sn / Math.Max(1e-4f, r.y.SqrLength)) + r.lean; float rim = n.SqrLength > 1e-8f ? 1 - Math.Abs(Vec3.Dot(n.Normalized, (eye - p).Normalized)) : 1; Put(q, p, u, r.along, how, glow, rim, seed % 60, Vec3.Lerp(near, c, rim), k);
            }
            hooped = 0;
        }
        /// <summary>A strip that turns to the eye and is filled by any look that runs along a line.</summary>
        void Strip(Vec3 a, Vec3 b, float wa, float wb, Look how, Vec3 c, float glow, float ka, float kb, float ua, float ub, float seed) { if (count >= Most) return; Vec3 d = b - a; if (d.SqrLength < 1e-8f) return; d = d.Normalized; Vec3 x = Vec3.Cross(d, (eye - (a + b) * 0.5f).Normalized); x = x.SqrLength > 1e-6f ? x.Normalized : Vec3.Up; Put(0, a - x * wa, ua, -1, how, glow, 1, seed % 60, c, ka); Put(1, b - x * wb, ub, -1, how, glow, 1, seed % 60, c, kb); Put(2, b + x * wb, ub, 1, how, glow, 1, seed % 60, c, kb); Put(3, a + x * wa, ua, 1, how, glow, 1, seed % 60, c, ka); count++; }

        // ---- what is called

        readonly Familiar[] pack = new Familiar[9]; /// <summary>How many animals there are in this picture, and which.</summary>
        public int called; public Familiar Called(int i) => pack[i];
        /// <summary>Calls an animal into this picture. null: it is too far away, there are enough, or its body has not been fetched yet.</summary>
        Familiar Call(Wild kind, float size, uint seed, Vec3 where, float k, Hide hide, Vec3 tint, Vec3 glow)
        {
            float far = Vec3.Distance(where, eye); k *= Mathx.Clamp01((far - 0.35f * size) / 0.5f); if (k < 0.02f || far > 30 || called >= (full < 0.6f ? 5 : pack.Length)) return null; Bone[] b = g.files.bones((Creature)kind); if (b == null) return null; Familiar f = pack[called++] ??= new Familiar(); f.Begin(kind, b, size, seed); f.solid = Mathx.Clamp01(k * 1.5f); f.hide = hide; f.tint = tint; f.glow = glow * calm; return f;
        }

        /// <summary>It gallops, and leaps once: leap says how many seconds ago it jumped off.</summary>
        void Run(Familiar f, Vec3 floor, Vec3 way, float round, float bow, float leap) { float all = f.Takes("leap"), l = all > 0 ? Mathx.Clamp01(Math.Min(leap, all - leap) * 7) : 0; if (l <= 0) { f.Gallop(floor, way, round, 1, bow, time); return; } f.Act("gallop", round + f.seed * 0.13f, 1 - l); f.Act("leap", leap / all, l); f.Stand(floor, way, time, 1, bow); }
        /// <summary>A horse of embers on the floor. gone: how far it has come; its hooves stand still on the floor while they carry it.</summary>
        void Horse(Vec3 floor, Vec3 way, float gone, float age, float size, Vec3 c, Vec3 h, float k, uint seed)
        {
            Familiar f = Call(Wild.Horse, size, seed, floor + Vec3.Up * size, k, Hide.Ember, Vec3.One, c); if (f == null) return; Run(f, floor, way, gone / (f.Stride * size), 0, age * 1.25f - 0.10f * (seed % 3)); float id = seed % 40; way = way.Flat.Normalized;
            void Lick(Vec3 q, Vec3 to, float high, float wide, float n) => Tall(q - to * (0.10f * high * size), q + to * (high * size), wide * size, wide * 0.7f * size, Look.Flame, c, 1.9f, k, 1, id + n);
            int hair = N(11, floor); for (int i = 0; i < hair; i++) { float v = (i + 0.5f) / hair; Vec3 rest = v < 0.45f ? Vec3.Lerp(new Vec3(0, 0.98f, 0.26f), new Vec3(0, 1.17f, 0.45f), v / 0.45f) : Vec3.Lerp(new Vec3(0, 1.17f, 0.45f), new Vec3(0, 1.315f, 0.66f), (v - 0.45f) / 0.55f); Lick(f.On(v < 0.45f ? "neck" : "crest", rest), (-way * (0.85f + 0.3f * Rnd(seed, i)) + Vec3.Up * (0.55f + 0.25f * Sin(time * 9 + i * 1.7f))).Normalized, 0.25f + 0.13f * Rnd(seed, i + 9), 0.065f, i); }
            for (int i = 1; i <= 3; i++) { Vec3 q = f.Of("tail" + i); Lick(q, (-way + Vec3.Up * (0.30f + 0.2f * Sin(time * 7 + i))).Normalized, 0.34f + 0.08f * i, 0.07f + 0.018f * i, i * 5); } foreach (string n in Hooves) { Vec3 q = f.Of(n); Lick(q - Vec3.Up * (0.05f * size), (-way + Vec3.Up * 0.5f).Normalized, 0.22f, 0.05f, q.x); }
            for (int i = 0; i < N(4, floor); i++) Lick(f.On(i < 2 ? "spine" : "pelvis", new Vec3(0.05f * (i % 2 * 2 - 1), 0.94f, 0.05f - 0.16f * i)), (-way + Vec3.Up * 0.45f).Normalized, 0.20f + 0.10f * Rnd(seed, i + 30), 0.075f, i * 7); Lamp(f.at + way * (0.2f * size) + Vec3.Up * (1.1f * size), Vec3.Lerp(c, Gold, 0.5f), 1.5f * k, 6); if (rng.Chance(0.35f * full)) Embers(f.Of("toeL"), -way + Vec3.Up, 1, 1.6f, c);
        }
        static readonly string[] Hooves = { "toeL", "toeR", "heelL", "heelR" };
        /// <summary>What hangs on to an animal like cloth: it follows where the animal has been.</summary>
        void Streams(Func<float, (Vec3 at, Vec3 way)> path, int n, float size, float low, float high, Vec3 c, Vec3 h, float glow, float k, uint seed)
        {
            n = N(n, path(0).at); for (int i = 0; i < n; i++)
            {
                float y = Mathx.Lerp(low, high, Rnd(seed, i)), z = -0.42f + 0.7f * Rnd(seed, i + 20), x = (Rnd(seed, i + 40) - 0.5f) * 0.22f, far = 0.30f + 0.45f * Rnd(seed, i + 60), wide = 0.010f + 0.022f * Rnd(seed, i + 70); Vec3 last = default; for (int j = 0; j <= 8; j++) { float v = j / 8f; (Vec3 o, Vec3 d) = path(v * far); Vec3 r = Vec3.Cross(Vec3.Up, d).Normalized, q = o + d * (z * size) + r * ((x + 0.10f * v * Sin(time * 3.2f + i * 2 + v * 6)) * size) + Vec3.Up * ((y + 0.11f * v * Sin(time * 2.7f + i + v * 5)) * size); if (j > 0) Ribbon(last, q, wide * size * (1.1f - v), wide * size * (0.97f - v) + 0.001f, i % 3 == 0 ? h : c, glow, k * Sin(3.1f * (v - 0.125f) * 0.9f + 0.2f) * 0.6f, k * Math.Max(0, Sin(3.1f * v * 0.9f + 0.2f)) * 0.6f, v, v, seed % 40 + i); last = q; }
            }
        }
        // how a guarding stag goes: it sets off, gallops, falls into a walk, stands and looks about it, and sets off again. Seconds, and share of its full speed
        static readonly float[] PaceAt = { 0, 1.0f, 1.9f, 9.0f, 10.0f, 11.2f, 11.9f, 16 }, Pace = { 0, 0.26f, 1, 1, 0.26f, 0.26f, 0, 0 };
        /// <summary>How fast it is at this moment, and how many seconds at full speed would have brought it as far.</summary>
        public static float Going(float t, out float far) { float all = PaceAt[PaceAt.Length - 1], n = (float)Math.Floor(t / all), v = 0; t -= n * all; far = 0; float round = 0; for (int i = 0; i + 1 < Pace.Length; i++) { float l = PaceAt[i + 1] - PaceAt[i], u = Mathx.Clamp01((t - PaceAt[i]) / l), now = Mathx.Lerp(Pace[i], Pace[i + 1], u); round += l * (Pace[i] + Pace[i + 1]) / 2; far += l * u * (Pace[i] + now) / 2; if (t >= PaceAt[i]) v = now; } far += n * round; return v; }
        /// <summary>A stag of moonlight. pace: how fast it is, as a share of a gallop.</summary>
        void Stag(Func<float, (Vec3 at, Vec3 way)> path, float gone, float pace, float size, float bow, Vec3 c, Vec3 h, float k, uint seed)
        {
            (Vec3 o, Vec3 way) = path(0); Familiar f = Call(Wild.Stag, size, seed, o + Vec3.Up * size, k, Hide.Silver, Vec3.One, c); if (f == null) return; if (f.Takes("walk") <= 0) f.Gallop(o, way, gone / (f.Stride * size), 0.85f, bow, time);
            else { float runs = Mathx.SmoothStep(0.30f, 0.65f, pace), walks = (1 - runs) * Mathx.SmoothStep(0, 0.2f, pace), still = 1 - runs - walks, low = Mathx.SmoothStep(0.1f, 0.5f, Sin(time * 0.55f + seed)); f.Act("gallop", gone / (f.Stride * size), runs); f.Act("walk", gone / (f.Step * size), walks); f.Act("look", time / f.Takes("look"), still * (1 - low)); f.Act("sniff", time / f.Takes("sniff"), still * low); f.Stand(o, way, time, 0.2f + 0.8f * runs, bow * pace); }
            Streams(path, 10, size, 0.50f, 1.02f, c, h, 1.1f, k * (0.25f + 0.75f * pace), seed); Lamp(f.at + Vec3.Up * 0.3f, c, 2.4f * k, 6);
            for (int i = 0; i < N(3, o); i++) { (Vec3 q, Vec3 _) = path(0.18f + 0.22f * i); Board(q + Vec3.Up * (0.22f * size), (0.24f + 0.07f * i) * size, Look.Smoke, c, 0.35f, k * (0.34f - 0.08f * i), 1, seed + i); }
            for (int i = 0; i < N(6, o); i++) { float t = (time * 0.5f + Rnd(seed, i + 90)) % 1; (Vec3 q, Vec3 d) = path(0.1f + t * 0.9f); Orb(q + Vec3.Up * ((0.3f + 1.2f * Rnd(seed, i)) * size) + Way_(seed, i) * (0.25f * size), 0.022f * size, h, 3, k * (1 - t), i); }
        }
        /// <summary>A wolf with frost in its fur.</summary>
        void Wolf(Func<float, (Vec3 at, Vec3 way)> path, float gone, float leap, float size, float bow, Vec3 c, Vec3 h, float k, uint seed)
        {
            (Vec3 o, Vec3 way) = path(0); Familiar f = Call(Wild.Wolf, size, seed, o + Vec3.Up * 0.6f, k, Hide.Frost, Vec3.One, c); if (f == null) return; Run(f, o, way, gone / (f.Stride * size), bow, leap); Streams(path, 3, size, 0.25f, 0.8f, c, h, 0.5f, k * 0.5f, seed);
            for (int i = 0; i < N(3, o); i++) { (Vec3 q, Vec3 _) = path(0.10f + 0.16f * i); Board(q + Vec3.Up * (0.10f + 0.05f * i), 0.20f + 0.08f * i, Look.Smoke, h, 0.30f, k * (0.42f - 0.1f * i), 1, seed + i); } Vec3 nose = f.On("head", new Vec3(0, 1.00f, 0.90f)); Board(nose - way * 0.1f, 0.10f, Look.Smoke, h, 0.25f, k * 0.35f * (0.5f + 0.5f * Sin(time * 9 + seed)), 1, seed); Lamp(f.at, c, 1.0f * k, 4);
        }
        /// <summary>Something under a hood. way: whom it turns to; drift: how it moves, in metres a second.</summary>
        Familiar Shade(Vec3 head, Vec3 way, Vec3 drift, float size, Vec3 c, float k, uint seed)
        {
            Familiar f = Call(Wild.Shade, size, seed, head, k, Hide.Rag, Vec3.One, c); if (f == null) return null; f.Hang(head, way.Flat.SqrLength > 1e-4f ? way.Flat.Normalized : Vec3.Forward, drift, time, 0.55f + 0.45f * Sin(time * 0.7f + seed)); for (int i = 0; i < N(5, head); i++) { float t = (time * 0.35f + Rnd(seed, i)) % 1; Vec3 q = f.Of("rag" + "FBLRF"[i] + "3") - drift * (0.5f * t) + Way_(seed, i) * 0.1f; Board(q, (0.14f + 0.20f * t) * size, Look.Smoke, new Vec3(0.012f, 0.013f, 0.017f), 0.25f, k * 0.6f * Sin(t * 3.1f), 1, seed + i); } return f;
        }
        /// <summary>A bird. span: from the body to the tip of a wing; beat: how often its wings have come round; burns: fire runs off its wings and its tail.</summary>
        Familiar Bird(Wild kind, Vec3 at, Vec3 way, float span, float beat, float pitch, float roll, Hide hide, Vec3 tint, Vec3 c, Vec3 h, float k, uint seed, bool burns = false, float much = 1)
        {
            float size = span / 1.12f; Familiar f = Call(kind, size, seed, at, k, hide, tint, c); if (f == null) return null; f.Fly(at, way, beat, much, pitch, roll, time * 0.55f + seed * 0.3f); if (!burns) return f; Vec3 back = -way.Normalized; uint id = seed % 30;
            for (int s_ = 0; s_ < 2; s_++) { string n = s_ == 0 ? "L" : "R"; for (int i = 0; i < N(4, at); i++) { Vec3 q = Vec3.Lerp(f.Of("fore" + n), f.Of("tip" + n), i / 3f) + back * (0.20f * size); Tall(q, q + (back + Vec3.Up * 0.35f).Normalized * ((0.30f + 0.12f * Rnd(seed, i)) * size), 0.07f * size, 0.05f * size, Look.Flame, c, 1.8f, k * 0.8f, 1, id + i + s_ * 5); } }
            for (int i = 0; i < 3; i++) { Vec3 a = f.Of(i == 0 ? "tail1" : i == 1 ? "tail2" : "tail3"), d = f.turn[f.Index(i == 2 ? "tail3" : "tail2")] * (-Vec3.Forward); Tall(a, a + d * ((0.45f + 0.1f * i) * size), 0.09f * size, 0.13f * size, Look.Flame, i == 1 ? h : c, 1.5f, k * 0.6f, 1, id + i * 3); } Lamp(at, c, 2.5f * k * Math.Min(1, span), 5); return f;
        }

        // ---- a snake, a page, an hourglass

        /// <summary>A snake along a line. The head is at 0, the tail at 1.</summary>
        void Snake(Func<float, Vec3> along, float thick, Vec3 c, Vec3 h, float glow, float k, uint seed, int parts = 26)
        {
            Vec3 x = default; for (int i = 0; i <= parts; i++) { float v = i / (float)parts; Vec3 p = along(v), d = (along(Math.Max(0, v - 0.02f)) - along(Math.Min(1, v + 0.02f))).Normalized; Vec3 up = x == default ? Vec3.Up : Vec3.Cross(d, x); x = Vec3.Cross(up, d); x = x.SqrLength > 1e-5f ? x.Normalized : Vec3.Right; up = Vec3.Cross(d, x).Normalized; float r = thick * (v < 0.03f ? 0.25f : v < 0.07f ? 0.85f : v < 0.12f ? 1.25f : v < 0.17f ? 0.95f : 0.85f + 0.35f * Sin(v * 3.1f)) * (float)Math.Pow(1 - v, 0.55f); Add_(p, x * (r * (v < 0.14f ? 1.35f : 1)), up * (r * (v < 0.14f ? 0.75f : 1)), v * 9); } Skin(9, Look.Spirit, h, c, glow, k, seed);
            Vec3 a = along(0.06f), f = (along(0) - along(0.10f)).Normalized; Vec3 s_ = Vec3.Cross(Vec3.Up, f).Normalized, u = Vec3.Cross(f, s_).Normalized; for (int i = -1; i <= 1; i += 2) { Orb(a + s_ * (i * 0.75f * thick) + u * (0.65f * thick), 0.55f * thick, h, glow * 2.4f, k, 3); Vec3 q = along(0) - u * (0.2f * thick); Ribbon(q, q + (f - u * 1.1f + s_ * (i * 0.25f)).Normalized * (1.3f * thick), 0.14f * thick, 0.01f, h, glow * 2, k, k, 0, 1, 2); }
        }
        void Page(Vec3 at, float size, float turn, float tilt, float burnt, Vec3 fire, float k, uint seed) { Quat q = Quat.FromYaw(turn) * Quat.AxisAngle(Vec3.Right, tilt); Vec3 lit = g.particles.light(at); float l = Mathx.Clamp(0.35f + Math.Max(lit.x, Math.Max(lit.y, lit.z)) * 1.6f, 0.35f, 1.5f); Face(at, q * Vec3.Right * (size * 0.72f), q * Vec3.Up * size, Look.Page, fire, l * 1.8f, k, burnt, seed % 60); }
        /// <summary>A glass in which the sand hangs still.</summary>
        void Hourglass(Vec3 at, float high, float turn, Vec3 c, Vec3 h, float k, float run)
        {
            Vec3 x = Round(turn, 1), z = Round(turn + Tau / 4, 1); float R(float v) { float a = Math.Abs(v); return 0.035f + 0.34f * (float)Math.Pow(Sin(Math.Min(1, a * 1.02f) * 3.05f * 0.5f), 1.6f) * (a > 0.9f ? 1 - (a - 0.9f) * 1.2f : 1); } for (int i = 0; i <= 18; i++) { float v = i / 9f - 1; Add_(at + Vec3.Up * (v * high * 0.5f), x * (R(v) * high), z * (R(v) * high), v); } Skin(16, Look.Spirit, h, c, 0.9f, k * 0.7f, 4);
            for (int s_ = -1; s_ <= 1; s_ += 2) { for (int i = 0; i <= 3; i++) { float v = s_ * (1 + 0.035f * i), r = i == 0 || i == 3 ? 0.40f : 0.43f; Add_(at + Vec3.Up * (v * high * 0.5f), x * (r * high), z * (r * high), i); } Skin(16, Look.Spirit, Gold, Gold * 0.8f, 1.6f, k, 9); Flat(at + Vec3.Up * (s_ * high * 0.535f), 0.42f * high, Look.Circle, Gold, 2.2f, k, 1, 3, time * 0.4f * s_); } for (int i = 0; i < 4; i++) { Vec3 o = Round(turn + i * Tau / 4 + 0.4f, 0.405f * high); Ribbon(at + o - Vec3.Up * (high * 0.5f), at + o + Vec3.Up * (high * 0.5f), 0.016f * high, 0.016f * high, Gold, 2.2f, k, k, 0, 1, i); }
            float left = Mathx.Lerp(0.62f, 0.12f, run); for (int i = 0; i <= 5; i++) { float v = left * i / 5f; Add_(at + Vec3.Up * (v * high * 0.5f), x * (R(v) * 0.9f * high), z * (R(v) * 0.9f * high), v); } Skin(12, Look.Spirit, Gold, Gold, 2.4f, k, 12); for (int i = 0; i <= 5; i++) { float v = i / 5f, y = -0.96f + (0.75f - left) * (1 - v); Add_(at + Vec3.Up * (y * high * 0.5f), x * (0.33f * v * high), z * (0.33f * v * high), v); } Skin(12, Look.Spirit, Gold, Gold, 2.4f, k, 13); Ribbon(at, at - Vec3.Up * (high * 0.42f), 0.012f * high, 0.012f * high, Gold, 4, k, k, 0, 1, 3); for (int i = 0; i < N(18, at); i++) { float v = Rnd(7, i); Orb(at + Round(Rnd(9, i) * Tau, 0.05f * high * Rnd(3, i)) - Vec3.Up * (v * high * 0.42f), 0.020f * high, Gold, 4, k, i); }
        }

        // ---- light out of a wand

        /// <summary>Liquid light from a wand to its mark: it whips, it spits, and it runs out from behind. t: 0..1.</summary>
        void Jet(Vec3 a, Vec3 b, float t, float wide, Vec3 c, Vec3 h, float k, uint seed)
        {
            float far = Vec3.Distance(a, b); if (far < 0.1f) return; Vec3 d = (b - a) / far; Frame(d, out Vec3 x, out Vec3 y); float head = Ease(Mathx.Clamp01(t * 2.6f)), from = Mathx.Clamp01((t - 0.42f) / 0.5f); from *= from; k *= 1 - Mathx.Clamp01((t - 0.7f) / 0.3f); if (head <= from + 0.01f || k < 0.01f) return; float wild = Math.Min(0.16f, 0.03f * far) * (0.5f + t);
            Vec3 P(float u) { float e = Sin(u * (float)Math.PI); return a + d * (u * far) + (x * (Sin(u * far * 1.9f - time * 21 + seed) + 0.5f * Sin(u * far * 4.7f - time * 37)) + y * (Cos(u * far * 2.3f - time * 24 + seed * 2) + 0.5f * Cos(u * far * 5.3f - time * 31))) * (wild * 0.45f * e); } int parts = Math.Min(18, 7 + (int)(far * 1.5f)); Vec3 last = P(from); for (int i = 1; i <= parts; i++) { float u = Mathx.Lerp(from, head, i / (float)parts), v = Mathx.Lerp(from, head, (i - 1) / (float)parts); Vec3 q = P(u); float w = wide * (0.55f + 0.45f * Sin(u * 3)); Strip(last, q, w, w, Look.Jet, c, 2.6f, k, k, v * far, u * far, seed); last = q; }
            for (int i = 0; i < N(3, a); i++) { float u = Mathx.Lerp(from, head, Rnd(Turn(seed, 11), i)); Vec3 q = P(u), o = Way_(Turn(seed, 11), i + 5); Jagged(q, q + (o + d * 0.9f) * (0.28f + wide), wide * 0.5f, Turn(seed + (uint)i, 15), 0.008f, h, 4 * k, 4); } Board(last, wide * 2.2f, Look.Orb, h, 3.4f, k, 1, seed); Lamp(last, c, 4 * k, 6);
        }
        /// <summary>Drops of light that spray, fall and bounce, as from a firework. They fly by themselves: called once.</summary>
        void Spray(Vec3 at, Vec3 way, int n, float speed, Vec3 c, Vec3 h, float size = 1) { n = N(n, at); for (int i = 0; i < n; i++) g.particles.Mote(at, (way + Any(0.55f)) * (speed * rng.Range(0.35f, 1.15f)), (i % 3 == 0 ? h : c) * 5, rng.Range(0.006f, 0.017f) * size, rng.Range(0.5f, 1.5f), -3.2f, i % 2 == 0 ? 0.03f : 0); }
        /// <summary>A firework: arms that bend under their own weight, each with a star at its end.</summary>
        void Firework(Vec3 at, float r, int arms, float t, Vec3 c, Vec3 h, float k, uint seed) { float e = Ease(t); for (int i = 0; i < arms; i++) { Vec3 w = Way_(seed, i); float far = r * (0.6f + 0.5f * Rnd(seed, i + 50)); Vec3 P(float u) => at + w * (far * u) - Vec3.Up * (0.55f * r * u * u * t); Vec3 last = P(Math.Max(0, e - 0.55f)); for (int j = 1; j <= 4; j++) { float u = Mathx.Lerp(Math.Max(0, e - 0.55f), e, j / 4f); Vec3 q = P(u); Ribbon(last, q, 0.010f * j / 4f * r, 0.012f * (j + 1) / 4f * r, i % 2 == 0 ? c : h, 3.4f, k * (j - 1) / 4f, k * j / 4f, 0, 1, i); last = q; } Orb(last, 0.06f * r, h, 4.5f * (0.6f + 0.4f * Sin(time * 30 + i * 3)), k, i); } }

        // ---- which spell has what

        /// <summary>A scene that goes on by itself after a spell has been cast or has met something.</summary>
        sealed class Reel { public Art art; public bool hit; public Vec3 at, to, dir; public float age, life, size; public int by; public uint seed; }
        readonly List<Reel> reels = new List<Reel>();
        void Roll(Art art, bool hit, Vec3 at, Vec3 to, Vec3 dir, int by, float life, float size = 1) { if (reels.Count > 14) reels.RemoveAt(0); reels.Add(new Reel { art = art, hit = hit, at = at, to = to, dir = dir, by = by, life = life, size = size, seed = (uint)rng.Range(1, 9999) }); }
        /// <summary>Somebody has cast.</summary>
        void Filmed(Play_ p)
        {
            ArtInfo k = ArtInfo.Of(p.art); Vec3 c = k.First, h = k.Second; Spray(p.at, p.dir * 0.7f + Vec3.Up * 0.3f, 12 + k.level / 12, 2.6f, c, h); switch (p.art)
            {
                case Art.ArcaneBolt: case Art.FrostSpike: case Art.Fireball: case Art.Ember: case Art.IcePrison: case Art.GravityCrush: case Art.ChainLightning: case Art.BlackHole: case Art.VoidCollapse: case Art.RealityBreak: case Art.SoulDrain: Roll(p.art, false, p.at, p.to, p.dir, p.by, 0.6f, 0.8f + k.level / 160f); break;
                case Art.MeteorStrike: case Art.Thunderstorm: case Art.MeteorShower: case Art.HeavensWrath: case Art.DivineJudgment: case Art.PlanetaryDevastation: case Art.LightningStrike: { Vec3 roof = Roof(p.at); Roll(p.art, false, p.at, roof, Vec3.Up, p.by, 0.85f, 1.1f + k.level / 160f); break; }
                case Art.MinorHeal: Roll(p.art, false, p.at, p.to, p.dir, p.by, 1.2f); break; case Art.Push: Roll(p.art, false, p.at, p.to, p.dir, p.by, 0.55f); break;
                case Art.FrozenApocalypse: Roll(p.art, false, At(p.by, out Vec3 m) ? Under(m) : p.at, p.to, p.dir, p.by, 2.4f); break; case Art.Resurrection: Roll(p.art, false, At(p.by, out Vec3 n) ? Under(n) : p.at, Roof(p.at), p.dir, p.by, 3.6f); break; case Art.SolarFlare: Roll(p.art, false, At(p.by, out Vec3 o) ? o : p.at, p.to, p.dir, p.by, 1.5f); break;
                case Art.InfernoWave: { Vec3 o_ = At(p.by, out Vec3 q) ? q : p.at, w_ = p.dir.Flat.SqrLength > 0.01f ? p.dir.Flat.Normalized : Vec3.Forward; float clear = g.place.world.SphereCast(o_, o_ + w_ * 11, 0.4f, out Hit hit, ColliderFlags.Minor) ? Vec3.Distance(o_, hit.position) : 11; Roll(p.art, false, Under(o_), new Vec3(clear, 0, 0), p.dir, p.by, 1.6f); break; }
                case Art.Blink: Roll(p.art, false, p.at, p.at + p.dir * k.reach, p.dir, p.by, 1.5f); break;
            }
        }
        /// <summary>A spell has met something.</summary>
        void Filmed(Play_ p, bool one)
        {
            ArtInfo k = ArtInfo.Of(p.art); switch (p.art) { case Art.ArcaneBolt: case Art.Ember: case Art.LightningStrike: Roll(p.art, true, p.to, p.to, Vec3.Up, p.by, p.art == Art.Ember ? 1.0f : 0.7f); Spray(p.to, Vec3.Up * 0.6f, 16, 3.2f, k.First, k.Second); break; case Art.Fireball: case Art.MeteorStrike: case Art.PlanetaryDevastation: Spray(p.to, Vec3.Up * 0.9f, 26, 5, k.First, k.Second, 1.5f); break; }
        }

        void Reels(float dt)
        {
            for (int i = reels.Count - 1; i >= 0; i--)
            {
                Reel p = reels[i]; p.age += dt; if (p.age >= p.life) { reels.RemoveAt(i); continue; } if (Vec3.Distance(p.at, eye) > 40) continue; As((int)p.art); ArtInfo k = ArtInfo.Of(p.art); Vec3 c = k.First, h = k.Second; float t = p.age / p.life, a = p.age, rest = Out(a, p.life, 0.35f * p.life); bool own = p.by == g.Seat; Vec3 from = own && Known(p.by) && s.actors[p.by].wand > 0 && !p.hit ? Point_(p.by) : p.at; float wide = (own ? 0.075f : 0.10f) * p.size; if (p.hit)
                {
                    switch (p.art) { case Art.Ember: Firework(p.at, 1.1f, N(16, p.at), t, c, h, rest, p.seed); Lamp(p.at, c, 4 * rest, 6); break; case Art.ArcaneBolt: Firework(p.at, 0.7f, N(9, p.at), t, c, h, rest, p.seed); break; case Art.LightningStrike: for (int n = 0; n < 5; n++) { Vec3 o = Under(p.at); float w = n * Tau / 5 + p.seed, r = 1.6f * Ease(t); Jagged(o + Round(w, r * 0.3f, 0.03f), o + Round(w + 0.3f, r, 0.03f), 0.16f, Turn(p.seed + (uint)n, 13), 0.02f, n % 2 == 0 ? c : h, 5 * rest, 6); } break; } continue;
                }
                switch (p.art)
                {
                    case Art.MinorHeal: { Vec3 to = p.to; for (int n = 0; n < 3; n++) { Vec3 last = default; Frame((to - from).SqrLength > 0.01f ? (to - from).Normalized : p.dir, out Vec3 x, out Vec3 y); for (int j = 0; j <= 14; j++) { float u = j / 14f, e = Sin(u * (float)Math.PI), w = time * 3 + n * 2.1f + u * 6; if (u > Ease(t * 2)) break; Vec3 q = Vec3.Lerp(from, to, u) + (x * Cos(w) + y * Sin(w)) * (0.17f * e); if (j > 0) Ribbon(last, q, 0.014f, 0.014f, n == 1 ? h : c, 3.2f, rest, rest, u, u, n); last = q; } Orb(last, 0.09f, h, 4, rest, n); } break; }
                    case Art.Push: { float u = Ease(t), r = 0.25f + 1.5f * u; Vec3 o = p.at + p.dir * (0.4f + 5 * u); Board(o, r, Look.Bubble, c, 2.2f, rest, 1, p.seed); Coil(p.at, o, 0.05f, r * 0.9f, 3, time * 9, 0.03f, h, 2.6f, rest * 0.8f, 26, 3); break; }
                    case Art.FrozenApocalypse: { int n = full < 0.6f ? 3 : 5; for (int j = 0; j < n; j++) { float w = (float)Math.Atan2(p.dir.x, p.dir.z) + (j - (n - 1) / 2f) * 0.62f; float off = 0.10f * j, bend = (j % 2 == 0 ? 1 : -1) * 0.75f; Vec3 Spot(float q) => p.at + Vec3.FromYaw(w + bend * q) * (1.5f + 3.6f * q); (Vec3, Vec3) Path(float ago) { float q = Math.Max(0, a - ago - off); Vec3 o = Spot(q); return (o, (Spot(q + 0.05f) - o).Normalized); } Wolf(Path, 3.6f * Math.Max(0, a - off), a - off - 0.55f - 0.15f * (j % 3), 0.92f, Math.Sign(bend) * 22, c, h, Mathx.Clamp01((a - off) * 4) * rest, (uint)j * 7 + p.seed); } break; }
                    case Art.InfernoWave:
                    {   // they come out of the fire behind its front, and run until something stands in their way
                        Vec3 way = p.dir.Flat.SqrLength > 0.01f ? p.dir.Flat.Normalized : Vec3.Forward, side = Vec3.Cross(Vec3.Up, way); int n = full < 0.6f ? 2 : 3; for (int j = 0; j < n; j++) { float o = j == 0 ? 0 : j == 1 ? -1.4f : 1.4f, d = 0.9f + (j == 0 ? 0.6f : 0) + 7.2f * a, far = p.to.x - 1.2f, kk = In(a, 0.25f) * Out(a, p.life, 0.5f) * Mathx.Clamp01((far + 1.2f - d) * 1.2f); Horse(p.at + way * d + side * (o * (0.6f + 0.4f * Mathx.Clamp01(d / 3))), way, d, a, 1.4f, c, h, kk, p.seed % 50 + (uint)j * 9); } break;
                    }
                    case Art.Resurrection: { float rise = Ease(Mathx.Clamp01(a / 1.8f)), high = Math.Min(2.1f, Math.Max(1.7f, p.to.y - p.at.y - 1.1f)); float turn = (float)Math.Atan2(p.dir.x, p.dir.z), w = turn + Mathx.Lerp(-3.4f, 0, rise); Vec3 mid = p.at + p.dir.Flat.Normalized * 3.3f, o = mid + Round(-w, 0.9f * (1 - rise)) + Vec3.Up * (0.3f + (high - 0.3f) * rise), face = Vec3.Lerp(Vec3.FromYaw(w), (eye - o).Flat.Normalized, 0.25f + 0.7f * rise) + Vec3.Up * 0.35f; Bird(Wild.Phoenix, o, face, 1.85f * (0.35f + 0.65f * rise), a * 1.25f, 8 + 18 * rise, 16 * (1 - rise), Hide.Fire, Vec3.One, Flame_, Gold, rest * In(a, 0.25f), p.seed, true); Fire(mid, Vec3.Up, 0.55f, 0.9f * (1 - 0.5f * t), N(9, mid), rest * 0.9f, Flame_, p.seed); Coil(mid, o, 0.7f, 0.15f, 2.2f, time * 4, 0.05f, Gold, 2.8f, rest, 22, 3); Lamp(o, Gold, 7 * rest, 9); if (rng.Chance(dt * 50 * full)) Embers(o, Vec3.Down * 0.4f, 2, 1.2f, Gold, -0.4f); break; }
                    case Art.SolarFlare: for (int j = 0; j < 4; j++) { float w = (float)Math.Atan2(p.dir.x, p.dir.z) + (j - 1.5f) * 0.75f; Vec3 f = Vec3.FromYaw(w), o = p.at + f * (1.2f + 5.5f * a) + Vec3.Up * (0.3f + 0.5f * a); Bird(Wild.Raven, o, f + Vec3.Up * 0.15f, 1.0f, a * 2.2f + j * 0.17f, 0, 0, Hide.Fire, new Vec3(1.5f, 0.55f, 0.14f), c, h, rest * In(a, 0.2f), p.seed + (uint)j, true); } break;
                    case Art.Blink: { Vec3 last = p.at; for (int j = 1; j <= 12; j++) { float u = j / 12f; Vec3 q = Vec3.Lerp(p.at, p.to, u) + Way_(p.seed, j) * (0.25f + 0.3f * t); Board(q, (0.35f + 0.5f * t) * (0.7f + 0.6f * Rnd(p.seed, j)), Look.Smoke, new Vec3(0.05f, 0.035f, 0.07f), 0.5f, rest * 0.85f, 1, p.seed + (uint)j); Strip(last, q, 0.10f, 0.10f, Look.Jet, c, 2, rest * (1 - t), rest * (1 - t), u * 4, u * 4 + 0.4f, p.seed); last = q; } for (int j = 0; j < N(5, p.at); j++) { Vec3 f = (Way_(p.seed, j + 30) + Vec3.Up * 0.5f + p.dir * 0.4f).Normalized, o = p.at + f * (0.4f + 3.6f * a) + Way_(p.seed, j + 60) * 0.2f; Bird(Wild.Raven, o, f, 0.46f, a * 4 + j * 0.3f, 0, 0, Hide.Plain, new Vec3(0.11f, 0.10f, 0.13f), c, h, rest, p.seed + (uint)j); } break; }
                    default: Jet(from, p.to, t, wide, c, h, 1, p.seed); if (p.dir == Vec3.Up && t > 0.3f) { float u = (t - 0.3f) / 0.7f; Firework(p.to - Vec3.Up * 0.35f, 1.5f * p.size, N(14, p.to), u, c, h, 1 - u, p.seed); } break;
                }
            }
            As(-1);
        }

        /// <summary>What belongs to a spell that stays.</summary>
        void Films(Weave w, Vec3 at, Vec3 roof, ArtInfo k, float r, float f, float come, float age, uint seed)
        {
            Vec3 c = k.First, h = k.Second; switch (w.Art)
            {
                case Art.SoulDrain: if (At(w.target, out Vec3 prey)) for (int j = 0; j < 3; j++) { float a = time * 0.75f + j * Tau / 3; Vec3 o = prey + Round(a, 1.35f + 0.15f * Sin(time * 1.3f + j), 0.75f + 0.16f * Sin(time * 1.1f + j * 2)); Familiar who = Shade(o, prey - o, new Vec3(-Sin(a), 0, Cos(a)) * 1.0f, 1.05f, Vec3.Lerp(c, new Vec3(0.45f, 0.6f, 0.75f), 0.6f), f * come, seed % 40 + (uint)j * 6); Vec3 last = prey, palm = who != null ? who.Of(j % 2 == 0 ? "mid2L" : "mid2R") : o + (prey - o).Flat.Normalized * 0.2f; for (int q = 1; q <= 7; q++) { float u = q / 7f; Vec3 v = Vec3.Lerp(prey, palm, u) + Vec3.Up * (0.14f * Sin(u * 3.1f) * Sin(time * 4 + j)); Ribbon(last, v, 0.03f * (1.1f - u), 0.03f * (1 - u) + 0.004f, h, 2.2f, f * 0.8f, f * 0.8f, u, u, j); last = v; } } break;
                case Art.Thunderstorm: { int n = N(5, at); for (int j = 0; j < n; j++) { float a = -time * 1.15f + j * Tau / n, q = r * (0.35f + 0.18f * (j % 3)); Vec3 o = new Vec3(at.x, 0, at.z) + Round(a, q, roof.y - 0.75f - 0.28f * (j % 2) + 0.12f * Sin(time * 2 + j)); Bird(Wild.Raven, o, new Vec3(Sin(a), 0.06f * Cos(time * 2 + j), -Cos(a)), 0.80f, time * 1.5f + j * 0.3f, 0, -22, Hide.Storm, new Vec3(0.10f, 0.11f, 0.14f), h, h, f, seed + (uint)j, false, 0.5f + 0.5f * Mathx.Clamp01(1.2f * Sin(time * 0.8f + j * 2))); Jagged(o, o + Way_(Turn(seed + (uint)j, 6), 1) * 0.5f, 0.1f, Turn(seed + (uint)j, 12), 0.008f, h, 4 * f, 4); } break; }
                case Art.HeavensWrath: { Vec3 f_ = Vec3.FromYaw(time * 0.35f), o = new Vec3(at.x, roof.y - 0.9f + 0.12f * Sin(time * 2.4f), at.z); Bird(Wild.Phoenix, o, f_, 2.9f * come, time * 0.62f, 0, -8, Hide.Storm, new Vec3(0.35f, 0.55f, 1.3f), h, h, f, seed, false, 0.7f); for (int j = 0; j < 4; j++) { float s_ = j % 2 == 0 ? -1 : 1; Vec3 q = o + Vec3.Cross(Vec3.Up, f_) * (s_ * (0.8f + 0.7f * (j / 2)) * come); Jagged(q, q + Vec3.Down * 1.3f + Way_(Turn(seed + (uint)j, 8), 2) * 0.5f, 0.2f, Turn(seed + (uint)j * 3, 13), 0.014f, h, 5 * f, 7); } break; }
                case Art.ArcaneTornado: { int n = N(22, at); float high = Math.Min(3.4f, roof.y - at.y); for (int j = 0; j < n; j++) { float u = (Rnd(seed, j) + time * (0.10f + 0.08f * Rnd(seed, j + 40))) % 1, a = -time * (4.2f - 2.2f * u) + Rnd(seed, j + 80) * Tau; Vec3 o = at + Round(a, 0.45f + 1.7f * u * (0.6f + 0.6f * Rnd(seed, j + 20)), 0.15f + high * u); Page(o, 0.13f + 0.05f * Rnd(seed, j + 9), -a + 0.6f, time * (2 + 3 * Rnd(seed, j + 3)) + j, Mathx.Clamp01((u - 0.55f) * 2.2f), c, f * Math.Min(1, u * 6) * Math.Min(1, (1 - u) * 6), seed + (uint)j); } break; }
                case Art.GravityCrush: { int n = N(12, at); for (int j = 0; j < n; j++) { float u = Mathx.Clamp01(age / k.lasts), a = time * (1 + 3 * u) + Rnd(seed, j) * Tau; Vec3 o = at + Round(a, r * (0.25f + 0.6f * Rnd(seed, j + 7)) * (1 - 0.8f * u * u), 0.3f + 1.7f * Rnd(seed, j + 13) * Ease(u * 2)); Page(o, 0.15f, a * 1.3f, a + j, 0.4f * u, c, f, seed + (uint)j); } break; }
                case Art.TimeStop: { bool inside = Vec3.FlatDistance(at, eye) < 1.5f; Vec3 ahead = (w.way.Flat.SqrLength > 0.01f ? w.way.Flat.Normalized : Vec3.Forward), o = Under(at) + ahead * 2.9f; Hourglass(o + Vec3.Up * 1.30f, 2.0f * come, time * 0.15f, c, h, f, Mathx.Clamp01(age / Math.Max(1, k.lasts))); if (inside) Flat(Under(at), 1.6f * come, Look.Clock, h, 1.6f, f * 0.7f, 0.4f, 3); break; }
                case Art.VoidCollapse: case Art.BlackHole: { float q0 = w.Art == Art.BlackHole ? 1.9f : 2.6f; int n = w.Art == Art.BlackHole ? 1 : 2; for (int j = 0; j < n; j++) { float s_ = j == 0 ? 1 : -1; Vec3 Along(float v) { float a = s_ * (time * 1.5f - v * 5.2f) + j * 3; return at + Round(a, q0 * (1 - 0.15f * v) + 0.15f * Sin(time * 3 - v * 11), 1.25f + 0.65f * Sin(time * 1.1f - v * 4.4f + j * 2)); } if (w.Art == Art.VoidCollapse) Snake(Along, 0.15f, c, h, 1.9f, f * come, seed); else for (int q = 0; q < 8; q++) { float u = (Rnd(seed, q) + time * 0.22f) % 1; Page(at + Round(-time * (1.2f + 3 * u) + q, 3.6f * (1 - u) + 0.3f, 1.1f + 0.5f * Sin(q * 2.3f) * (1 - u)), 0.14f * (1 - 0.6f * u), time * 2 + q, time * 3 + q, u, h, f * Math.Min(1, u * 5), seed + (uint)q); } } break; }
                case Art.DivineJudgment: case Art.MeteorShower: case Art.Supernova: break;
            }
        }

        /// <summary>What a mage wears.</summary>
        void Films(int i, Actor a, bool own, Vec3 m, Vec3 feet)
        {
            uint seed = (uint)(i * 53 + 7); if ((a.guise & Guise.Divine) != 0) { As((int)Art.DivineProtection); Vec3 silver = new Vec3(0.55f, 0.76f, 1), white = new Vec3(0.92f, 0.97f, 1); (Vec3, Vec3) Path(float ago) { Going(time + i * 3.7f - ago, out float d); float w = -d * 1.35f + i; return (feet + Round(w, own ? 2.5f : 1.7f), new Vec3(Sin(w), 0, -Cos(w))); } float r = own ? 2.5f : 1.7f; float pace = Going(time + i * 3.7f, out float gone); Stag(Path, gone * 1.35f * r, pace, 1.12f, 26, silver, white, 1, seed); }
            if ((a.guise & Guise.Shield) != 0 && !own) { As((int)Art.MagicShield); Board(m + Vec3.Down * 0.1f, 1.05f, Look.Bubble, ArtInfo.Of(Art.MagicShield).First, 2.4f, 0.9f, 0.25f + 0.75f * Mathx.Clamp01(struck[i]), seed); }
            if ((a.guise & Guise.God) != 0) { As((int)Art.GodForm); for (int n = 0; n < 2; n++) { float w = time * 1.5f + n * Tau / 2; Vec3 o = m + Round(w, own ? 1.9f : 1.3f, 0.55f + 0.25f * Sin(time * 1.3f + n * 2)); Bird(Wild.Raven, o, new Vec3(-Sin(w), 0.1f, Cos(w)), 0.60f, time * 1.6f + n * 0.4f, 0, 20, Hide.Fire, new Vec3(1.5f, 1.05f, 0.45f), Gold, new Vec3(1, 0.95f, 0.8f), 0.95f, seed + (uint)n, true); } } As(-1);
        }
    }
}
