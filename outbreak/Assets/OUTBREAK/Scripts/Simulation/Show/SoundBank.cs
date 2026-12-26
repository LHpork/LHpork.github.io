using System;
using System.Collections.Generic;
using System.Globalization;

namespace Outbreak.Simulation
{
    /// <summary>The list of all sounds, as the audio tools wrote it. Sounds that end in _0, _1, … are takes of the same thing.</summary>
    public sealed class SoundBank
    {
        public sealed class Clip { public string name, group, kind; public bool loop; public float seconds, rms = 0.1f; public int ears; }
        public readonly Dictionary<string, Clip> clips = new Dictionary<string, Clip>(); readonly Dictionary<string, List<Clip>> groups = new Dictionary<string, List<Clip>>(); readonly Dictionary<string, Clip> last = new Dictionary<string, Clip>();
        public IEnumerable<string> Groups => groups.Keys; public bool Has(string group) => groups.ContainsKey(group) || clips.ContainsKey(group);

        public static SoundBank Parse(string text)
        {
            var b = new SoundBank(); string[] lines = text.Split('\n');
            for (int i = 1; i < lines.Length; i++)
            {
                string[] f = lines[i].Trim().Split(' '); if (f.Length < 5) continue; string n = f[0]; int cut = n.LastIndexOf('_'); bool take = cut > 0 && cut < n.Length - 1; for (int k = cut + 1; take && k < n.Length; k++) if (!char.IsDigit(n[k])) take = false;
                var c = new Clip { name = n, group = take ? n.Substring(0, cut) : n, kind = f[1], loop = f[2] == "1", seconds = float.Parse(f[3], CultureInfo.InvariantCulture), ears = int.Parse(f[4]) }; if (f.Length > 5) c.rms = (float)Math.Pow(10, float.Parse(f[5], CultureInfo.InvariantCulture) / 20); b.clips[n] = c; if (!b.groups.TryGetValue(c.group, out var l)) b.groups[c.group] = l = new List<Clip>(); l.Add(c);
            }
            return b;
        }
        /// <summary>One of the takes, but never the same one twice in a row.</summary>
        public Clip Pick(string group, ref Rng rng)
        {
            if (clips.TryGetValue(group, out Clip one)) return one; if (!groups.TryGetValue(group, out var l)) return null; if (l.Count == 1) return l[0];
            last.TryGetValue(group, out Clip was); Clip c = l[rng.Range(0, l.Count)]; if (c == was) c = l[(l.IndexOf(c) + 1 + rng.Range(0, l.Count - 1)) % l.Count]; last[group] = c; return c;
        }
    }
}
