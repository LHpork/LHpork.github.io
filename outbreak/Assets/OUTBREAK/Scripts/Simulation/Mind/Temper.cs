using System;

namespace Outbreak.Simulation
{
    public enum Trait : byte { Confidence, Fear, Trust, Curiosity, Aggression, Compassion, Risk, Humour, Honesty, Loyalty, Wit, Patience, Count }

    /// <summary>What somebody is like, 0..1 on every side. It decides what they dare, whom they believe, how long they are angry, and how they say it.</summary>
    public sealed class Temper
    {
        readonly byte[] v = new byte[(int)Trait.Count]; public float this[Trait t] => v[(int)t] / 100f; public Temper() { for (int i = 0; i < v.Length; i++) v[i] = 50; }
        public Temper With(Trait t, int x) { v[(int)t] = (byte)Mathx.Clamp(x, 0, 100); return this; }
        public static Temper Make(int confidence, int fear, int trust, int curiosity, int aggression, int compassion, int risk, int humour, int honesty, int loyalty, int wit, int patience) { var t = new Temper(); int[] a = { confidence, fear, trust, curiosity, aggression, compassion, risk, humour, honesty, loyalty, wit, patience }; for (int i = 0; i < a.Length; i++) t.v[i] = (byte)a[i]; return t; }
        /// <summary>Somebody nobody has met yet. The same seed is the same person.</summary>
        public static Temper Born(uint seed) { var r = new Rng(seed * 2654435761u + 7); var t = new Temper(); for (int i = 0; i < t.v.Length; i++) t.v[i] = (byte)Mathx.Clamp((int)(r.Range(0f, 1f) * 45 + r.Range(0f, 1f) * 45 + 5), 5, 95); if (t.v[0] > 60 && t.v[1] > 60) t.v[1] = (byte)(100 - t.v[1]); return t; }
        /// <summary>How strongly something moves this one: the fearful are frightened sooner, the loyal grateful for longer.</summary>
        public float Weighs(Tie t, float by) => by < 0 && t != Tie.Trust ? 1 : t switch
        {
            Tie.Trust => by > 0 ? 0.6f + 0.8f * this[Trait.Trust] : 1.3f - 0.6f * this[Trait.Trust], Tie.Fear => 0.5f + this[Trait.Fear], Tie.Hostility => 0.5f + this[Trait.Aggression], Tie.Suspicion => 1.4f - 0.8f * this[Trait.Trust], Tie.Gratitude => 0.6f + 0.7f * this[Trait.Compassion], Tie.Loyalty => 0.5f + this[Trait.Loyalty], _ => 1
        };
        public void Io(Wire w) { for (int i = 0; i < v.Length; i++) { w.Byte(ref v[i]); if (v[i] > 100) v[i] = 100; } }
        /// <summary>In a word or two, for the screens.</summary>
        public string Describe()
        {
            (Trait t, string high, string low)[] words = { (Trait.Confidence, "sure of themself", "unsure"), (Trait.Fear, "easily frightened", "steady"), (Trait.Trust, "trusting", "wary"), (Trait.Curiosity, "curious", "keeps out of things"), (Trait.Aggression, "short-tempered", "gentle"), (Trait.Compassion, "kind", "hard"), (Trait.Risk, "takes risks", "careful"), (Trait.Humour, "dry humour", "serious"), (Trait.Honesty, "honest", "keeps things back"), (Trait.Loyalty, "loyal", "looks after themself") };
            string a = "", b = ""; float x = 0.12f, y = 0.12f; foreach (var w in words) { float d = this[w.t] - 0.5f; string s = d > 0 ? w.high : w.low; d = Math.Abs(d); if (d > x) { b = a; y = x; a = s; x = d; } else if (d > y) { b = s; y = d; } } return a == "" ? "hard to read" : b == "" ? a : a + ", " + b;
        }
    }
}
