using System;

namespace Outbreak.Simulation
{
    /// <summary>
    /// One sound on its way to two ears: the head is in the way of the far one, so that it hears later and duller, and the folds of the outer ear
    /// tell above from below (after C. P. Brown and R. O. Duda, "A structural model for binaural sound synthesis", 1998). Walls take the high notes.
    /// </summary>
    public sealed class EarPath
    {
        const int Long = 128, Mask = Long - 1; const float Head = 0.0875f, Speed = 343; readonly float[] past = new float[Long]; int at;
        struct Side { public float gain, delay, alpha, x, y, pinna; } Side l = Quiet, r = Quiet, tl = Quiet, tr = Quiet; static Side Quiet => new Side { alpha = 1 }; float cut = 1, tCut = 1, low1, low2, send, tSend, fold1, fold2, tFold1 = 4, tFold2 = 7; bool flat, started;
        /// <summary>Nothing has been heard of it yet: it starts where it is, without sliding there.</summary>
        public void Reset() { started = false; Array.Clear(past, 0, Long); l = r = tl = tr = Quiet; low1 = low2 = send = 0; }

        /// <param name="way">Where it comes from, seen from the head: x right, y up, z ahead. Any length.</param>
        /// <param name="muffle">0 = in the open, 1 = behind walls.</param>
        public void Aim(Vec3 way, float gain, float muffle, float wet, bool flat, int rate)
        {
            this.flat = flat; float d = way.Length; Vec3 v = d > 1e-3f ? way / d : Vec3.Forward; float near = Mathx.Clamp01(1 - d / 0.5f); v = Vec3.Lerp(v, Vec3.Forward, near * near * 0.7f);
            tCut = muffle <= 0.001f ? 1 : Pole(Mathx.Lerp(9000, 330, (float)Math.Sqrt(Mathx.Clamp01(muffle))), rate); tSend = gain * wet; if (flat) { tl.gain = tr.gain = gain; if (!started) { l = tl; r = tr; cut = tCut; send = tSend; started = true; } return; }
            float side = Mathx.Clamp(v.x, -1, 1), lag = Head / Speed * ((float)Math.Asin(side) + side) * rate; float behind = v.z < 0 ? 1 - 0.18f * -v.z : 1; tl = Ear(-side, v, gain * behind, Math.Max(0, lag)); tr = Ear(side, v, gain * behind, Math.Max(0, -lag));
            float up = (float)Math.Asin(Mathx.Clamp(v.y, -1, 1)); tFold1 = (3.2f + 2.2f * (float)Math.Sin(0.5f * (Mathx.Pi / 2 - up))) * rate / 44100f; tFold2 = (5.5f + 4.2f * (float)Math.Sin(0.5f * (Mathx.Pi / 2 - up))) * rate / 44100f; if (!started) { l = tl; r = tr; cut = tCut; send = tSend; fold1 = tFold1; fold2 = tFold2; started = true; }
        }
        static Side Ear(float toward, Vec3 v, float gain, float delay) { float angle = (float)Math.Acos(Mathx.Clamp(toward, -1, 1)); float a = 1.05f + 0.95f * (float)Math.Cos(angle / (Mathx.Pi * 5 / 6) * Mathx.Pi); return new Side { gain = gain * (0.86f + 0.14f * toward), delay = delay, alpha = a, pinna = 0.45f * (0.6f + 0.4f * Math.Max(0, v.z)) }; }
        static float Pole(float hz, int rate) => 1 - (float)Math.Exp(-Mathx.Tau * hz / rate);

        float Tap(float delay) { int i = (int)delay; float f = delay - i; float a = past[(at - i) & Mask], b = past[(at - i - 1) & Mask]; return a + (b - a) * f; }

        /// <summary>Interleaved, in place: two channels in, two out. room: what goes to the walls, one value a frame.</summary>
        public void Run(float[] data, int channels, int rate, float[] room)
        {
            int n = data.Length / channels; if (!started) { Array.Clear(data, 0, data.Length); return; } float k = 1f / Math.Max(1, n); Side dl = Step(l, tl, k), dr = Step(r, tr, k); float dc = (tCut - cut) * k, ds = (tSend - send) * k, d1 = (tFold1 - fold1) * k, d2 = (tFold2 - fold2) * k; float w0 = Speed / Head / rate, b = 1 / (1 + w0), pole = (1 - w0) * b; if (l.gain + r.gain + tl.gain + tr.gain < 1e-6f && send + tSend < 1e-6f) { Array.Clear(data, 0, data.Length); return; }
            if (flat)
            {
                for (int i = 0; i < n; i++) { l.gain += dl.gain; r.gain += dr.gain; send += ds; int o = i * channels; float a = data[o], c = channels > 1 ? data[o + 1] : a; if (room != null && send > 1e-6f) room[i] += (a + c) * 0.5f * send; data[o] = a * l.gain; if (channels > 1) data[o + 1] = c * r.gain; }
                l.gain = tl.gain; r.gain = tr.gain; send = tSend; return;
            }
            for (int i = 0; i < n; i++)
            {
                int o = i * channels; float x = channels > 1 ? (data[o] + data[o + 1]) * 0.5f : data[o]; cut += dc; low1 += (x - low1) * cut; low2 += (low1 - low2) * cut; x = cut > 0.999f ? x : low2; send += ds; if (room != null) room[i] += x * send; at = (at + 1) & Mask; past[at] = x + 1e-20f; fold1 += d1; fold2 += d2;
                l.gain += dl.gain; l.delay += dl.delay; l.alpha += dl.alpha; l.pinna += dl.pinna; r.gain += dr.gain; r.delay += dr.delay; r.alpha += dr.alpha; r.pinna += dr.pinna;
                float a = Tap(l.delay) + (Tap(l.delay + fold1) - Tap(l.delay + fold2)) * l.pinna, y = ((l.alpha + w0) * a + (w0 - l.alpha) * l.x) * b + pole * l.y; l.x = a; l.y = y; float c = Tap(r.delay) + (Tap(r.delay + fold1) - Tap(r.delay + fold2)) * r.pinna, z = ((r.alpha + w0) * c + (w0 - r.alpha) * r.x) * b + pole * r.y; r.x = c; r.y = z;
                if (channels > 1) { data[o] = y * l.gain; data[o + 1] = z * r.gain; for (int e = 2; e < channels; e++) data[o + e] = 0; } else data[o] = (y * l.gain + z * r.gain) * 0.5f;
            }
            Land(ref l, tl); Land(ref r, tr); cut = tCut; send = tSend; fold1 = tFold1; fold2 = tFold2;
        }
        static Side Step(Side a, Side b, float k) => new Side { gain = (b.gain - a.gain) * k, delay = (b.delay - a.delay) * k, alpha = (b.alpha - a.alpha) * k, pinna = (b.pinna - a.pinna) * k };
        static void Land(ref Side a, Side b) { a.gain = b.gain; a.delay = b.delay; a.alpha = b.alpha; a.pinna = b.pinna; }
    }

    /// <summary>The room itself: eight long pipes that feed each other. Fills with whatever the sounds send to the walls.</summary>
    public sealed class Hall
    {
        static readonly int[] lengths = { 1423, 1637, 1811, 2053, 2311, 2579, 2903, 3251 }; readonly float[][] pipe = new float[8][]; readonly int[] at = new int[8]; readonly float[] dull = new float[8], v = new float[8]; float feed = 0.7f, soft = 0.4f, loud = 0.6f; readonly float[] early = new float[4096]; int e;
        public Hall() { for (int i = 0; i < 8; i++) pipe[i] = new float[lengths[i] * 2]; }
        /// <param name="echo">0 = a cupboard, 1 = a cathedral.</param>
        public void Set(float echo, bool under, int rate) { float seconds = 0.28f + 3.1f * echo * echo; feed = (float)Math.Pow(10, -3 * 0.045f / seconds); soft = under ? 0.93f : Mathx.Lerp(0.55f, 0.28f, echo); loud = 0.42f + 0.25f * echo; scale = rate > 60000 ? 2 : 1; }
        int scale = 1;
        /// <summary>Adds the sound of the room to what is there, and empties the basket for the next time.</summary>
        public void Run(float[] room, float[] data, int channels)
        {
            int n = data.Length / channels; for (int i = 0; i < n; i++)
            {
                float x = room[i]; room[i] = 0; e = (e + 1) & 4095; early[e] = x; float first = early[(e - 337) & 4095] * 0.5f + early[(e - 811) & 4095] * 0.35f, second = early[(e - 547) & 4095] * 0.45f - early[(e - 1201) & 4095] * 0.3f, sum = 0; for (int k = 0; k < 8; k++) { int len = lengths[k] * scale; if (at[k] >= len) at[k] = 0; float o = pipe[k][at[k]]; dull[k] += (o - dull[k]) * (1 - soft); v[k] = dull[k]; sum += v[k]; } sum *= 0.25f;
                float a = 0, b = 0; for (int k = 0; k < 8; k++) { int len = lengths[k] * scale; pipe[k][at[k]] = (v[k] - sum) * feed + x * 0.35f + 1e-20f; at[k] = at[k] + 1 >= len ? 0 : at[k] + 1; if ((k & 1) == 0) a += (k & 2) == 0 ? v[k] : -v[k]; else b += (k & 2) == 0 ? v[k] : -v[k]; }
                int o2 = i * channels; data[o2] += (a * 0.6f + first) * loud; if (channels > 1) data[o2 + 1] += (b * 0.6f + second) * loud;
            }
        }
    }

    /// <summary>The last thing before the loudspeakers: however much happens at once, it does not tear, and nobody's ears are hurt.</summary>
    public sealed class Ceiling
    {
        float level; public float Loudest { get; private set; }
        public void Run(float[] data, int channels, int rate)
        {
            float up = 1 - (float)Math.Exp(-1f / (0.0008f * rate)), down = 1 - (float)Math.Exp(-1f / (0.18f * rate)); int n = data.Length / channels; for (int i = 0; i < n; i++)
            {
                int o = i * channels; float p = 0; for (int c = 0; c < channels; c++) { float x = data[o + c]; if (float.IsNaN(x) || float.IsInfinity(x)) data[o + c] = x = 0; p = Math.Max(p, Math.Abs(x)); } level += (p - level) * (p > level ? up : down); float g = level > 0.78f ? (0.78f + (1 - 0.78f) * (1 - (float)Math.Exp(-(level - 0.78f) / 0.6f))) / level : 1;
                for (int c = 0; c < channels; c++) { float x = data[o + c] * g, a = Math.Abs(x); if (a > 0.9f) x = Math.Sign(x) * (0.9f + 0.09f * (1 - (float)Math.Exp(-(a - 0.9f) / 0.09f))); data[o + c] = x; Loudest = Math.Max(Loudest * 0.99999f, Math.Abs(x)); }
            }
        }
    }
}
