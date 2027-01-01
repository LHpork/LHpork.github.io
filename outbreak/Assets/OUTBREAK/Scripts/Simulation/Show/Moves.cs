using System;
using System.Collections.Generic;
using System.Text;

namespace Outbreak.Simulation
{
    /// <summary>What a body can do, as animators made it (Tools/Art/moves.py): how every bone is turned, picture by picture. It stands at the end of the file of the body.</summary>
    public sealed class Moves
    {
        public sealed class Clip { public int frames; public bool round; /// <summary>How far a body of size 1 gets with one round, and how long a round or the whole of it takes.</summary>
            public float far, seconds; internal short[] root, turns; }
        readonly Dictionary<string, Clip> all = new Dictionary<string, Clip>(); public Clip this[string n] => all.TryGetValue(n, out Clip c) ? c : null; public int Count => all.Count;

        /// <summary>null: nothing stands there.</summary>
        public static Moves Read(byte[] b, int o, int bones)
        {
            if (o + 8 > b.Length) return null; if (BitConverter.ToUInt32(b, o) != 0x314D424F) throw new FormatException("not OBM1 movements"); int n = BitConverter.ToInt32(b, o + 4); o += 8; if (n < 0 || n > 64) throw new FormatException("too many movements"); var m = new Moves();
            for (int k = 0; k < n; k++)
            {
                if (o + 32 > b.Length) throw new FormatException("movements that end too soon"); int l = 0; while (l < 16 && b[o + l] != 0) l++; var c = new Clip { frames = BitConverter.ToInt32(b, o + 16), round = BitConverter.ToInt32(b, o + 20) != 0, far = BitConverter.ToSingle(b, o + 24), seconds = BitConverter.ToSingle(b, o + 28) }; string name = Encoding.ASCII.GetString(b, o, l); o += 32;
                if (c.frames < 2 || c.frames > 4096 || !(c.seconds > 0.01f) || (long)o + c.frames * (6L + bones * 8L) > b.Length) throw new FormatException("movements that end too soon"); c.root = new short[c.frames * 3]; c.turns = new short[c.frames * bones * 4]; Buffer.BlockCopy(b, o, c.root, 0, c.root.Length * 2); o += c.root.Length * 2; Buffer.BlockCopy(b, o, c.turns, 0, c.turns.Length * 2); o += c.turns.Length * 2; m.all[name] = c;
            }
            return m;
        }
        /// <summary>Adds this moment to a mixture. t: 0 to 1 is once through it; what comes round starts again, and the rest waits at its end.</summary>
        public static void Add(Clip c, float t, float much, Quat[] turns, int bones, ref Vec3 root)
        {
            t = c.round ? t - (float)Math.Floor(t) : Mathx.Clamp01(t); t *= c.frames - 1; int i = Math.Min((int)t, c.frames - 2); float f = t - i, a = (1 - f) * much, b = f * much; int p = i * 3, q = i * bones * 4; short[] r = c.root, s = c.turns; root += new Vec3(r[p] * a + r[p + 3] * b, r[p + 1] * a + r[p + 4] * b, r[p + 2] * a + r[p + 5] * b) * 1e-4f; a /= 32767; b /= 32767;
            for (int k = 0, step = bones * 4; k < bones; k++, q += 4) { float x = s[q] * a + s[q + step] * b, y = s[q + 1] * a + s[q + step + 1] * b, z = s[q + 2] * a + s[q + step + 2] * b, w = s[q + 3] * a + s[q + step + 3] * b; Quat o = turns[k]; if (o.x * x + o.y * y + o.z * z + o.w * w < 0) { x = -x; y = -y; z = -z; w = -w; } turns[k] = new Quat(o.x + x, o.y + y, o.z + z, o.w + w); }
        }
    }
}
