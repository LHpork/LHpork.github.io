using System;

namespace Outbreak.Simulation
{
    public static class Mathx
    {
        public const float Pi = (float)Math.PI, Tau = (float)(Math.PI * 2), Deg = (float)(Math.PI / 180);

        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
        public static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
        public static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static float InverseLerp(float a, float b, float v) => Math.Abs(b - a) < 1e-9f ? 0 : Clamp01((v - a) / (b - a));
        public static float Smooth(float t) { t = Clamp01(t); return t * t * (3 - 2 * t); }
        public static float SmoothStep(float a, float b, float v) => Smooth(InverseLerp(a, b, v));
        public static float MoveTowards(float a, float b, float step) => Math.Abs(b - a) <= step ? b : a + Math.Sign(b - a) * step;
        /// <summary>The share of the way to go this frame so that the gap halves every halfLife seconds, whatever the frame rate.</summary>
        public static float Damp(float halfLife, float dt) => halfLife <= 0 ? 1 : 1 - (float)Math.Pow(2, -dt / halfLife);
        public static float Sqrt(float v) => (float)Math.Sqrt(Math.Max(0, v));
        public static float Sin(float v) => (float)Math.Sin(v);
        public static float Cos(float v) => (float)Math.Cos(v);
        /// <summary>Brings an angle into -pi..pi.</summary>
        public static float WrapAngle(float a) { a %= Tau; if (a > Pi) a -= Tau; if (a < -Pi) a += Tau; return a; }
        public static float LerpAngle(float a, float b, float t) => a + WrapAngle(b - a) * t;
        public static float MoveTowardsAngle(float a, float b, float step) { float d = WrapAngle(b - a); return Math.Abs(d) <= step ? b : a + Math.Sign(d) * step; }
    }

    /// <summary>Small, fast, repeatable random numbers (xorshift). The same seed gives the same match on every headset.</summary>
    [Serializable]
    public struct Rng
    {
        public uint state;
        public Rng(uint seed) { state = seed * 2654435769u ^ 0x9E3779B9u; if (state == 0) state = 1; Next(); Next(); }

        public uint Next() { if (state == 0) state = 0x6D2B79F5u; state ^= state << 13; state ^= state >> 17; state ^= state << 5; return state; }
        /// <summary>0 inclusive to 1 exclusive.</summary>
        public float Value() => (Next() >> 8) * (1f / 16777216f);
        public float Range(float a, float b) => a + (b - a) * Value();
        /// <summary>a inclusive to b exclusive.</summary>
        public int Range(int a, int b) => b <= a ? a : a + (int)(Next() % (uint)(b - a));
        public bool Chance(float p) => Value() < p;
        public T Pick<T>(System.Collections.Generic.IList<T> list) => list[Range(0, list.Count)];
        public void Shuffle<T>(System.Collections.Generic.IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--) { int j = Range(0, i + 1); T t = list[i]; list[i] = list[j]; list[j] = t; }
        }
        public Vec3 InsideUnitSphere()
        {
            for (int i = 0; i < 16; i++) { var v = new Vec3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)); if (v.SqrLength <= 1) return v; }
            return Vec3.Zero;
        }
    }
}
