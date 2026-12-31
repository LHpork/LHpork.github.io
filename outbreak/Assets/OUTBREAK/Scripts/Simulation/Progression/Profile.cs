using System;
using System.Collections.Generic;
using System.IO;

namespace Outbreak.Simulation
{
    /// <summary>One player's career, as it is saved.</summary>
    public sealed class Profile
    {
        public const int Version = 2; public string name = "SUBJECT"; public long token; public int xp, tokens; public int[] career = new int[(int)Stat.Count]; public ushort notes; public readonly HashSet<string> secrets = new HashSet<string>(); public readonly HashSet<int> owned = new HashSet<int>(); public Cosmetics.Outfit outfit; public readonly Dictionary<int, int> missions = new Dictionary<int, int>(); public readonly HashSet<int> claimed = new HashSet<int>(); public readonly HashSet<string> feats = new HashSet<string>(); public bool trained; public int best; /// <summary>Hide and seek: seconds hidden in each room, over a career.</summary>
        public readonly Dictionary<string, int> places = new Dictionary<string, int>(); public string Favourite { get { string f = ""; int most = 0; foreach (var p in places) if (p.Value > most) { most = p.Value; f = p.Key; } return f; } }
        /// <summary>People this player does not want to hear or meet. account -> name.</summary>
        public readonly Dictionary<string, string> muted = new Dictionary<string, string>(), blocked = new Dictionary<string, string>();

        // ---- levels
        public static int Need(int level) => 180 + level * 45;
        public static (int level, int into, int need) LevelOf(int xp) { int l = 1; while (xp >= Need(l) && l < 100) { xp -= Need(l); l++; } return (l, xp, Need(l)); }
        public int Level => LevelOf(xp).level;

        public sealed class Gain { public readonly List<Tally.Line> lines = new List<Tally.Line>(); public int xp, tokens, levelBefore, levelAfter; public readonly List<string> unlocked = new List<string>(), missionsDone = new List<string>(), featsDone = new List<string>(); }

        /// <summary>Books a finished match.</summary>
        public Gain Book(Tally t, MatchState s, int me, DateTime utc)
        {
            var g = new Gain { levelBefore = Level }; g.lines.AddRange(t.Reward(s, me)); foreach (Tally.Line l in g.lines) g.xp += l.xp; foreach (int n in t.notes) if (n >= 1 && n <= Lore.Count) notes |= (ushort)(1 << (n - 1)); secrets.UnionWith(t.secrets);
            if (s.mode == GameMode.Training) { trained |= t[Stat.Escapes] > 0; } else
            {
                for (int i = 0; i < career.Length; i++) career[i] = i == (int)Stat.LongestHidden ? Math.Max(career[i], t.n[i]) : career[i] + t.n[i]; foreach (var p in t.places) if (p.Value >= 1) places[p.Key] = (places.TryGetValue(p.Key, out int had) ? had : 0) + (int)p.Value; int found = 0; for (int i = 0; i < Lore.Count; i++) if ((notes & 1 << i) != 0) found++; career[(int)Stat.Notes] = found; career[(int)Stat.Secrets] = secrets.Count; best = Math.Max(best, g.xp);
                foreach (Mission m in Missions.Today(utc)) { if (claimed.Contains(m.id)) continue; missions.TryGetValue(m.id, out int have); have += t[m.stat]; missions[m.id] = have; if (have < m.goal) continue; claimed.Add(m.id); g.xp += m.xp; g.tokens += m.tokens; g.missionsDone.Add(m.text); g.lines.Add(new Tally.Line { text = m.text.ToUpperInvariant(), xp = m.xp }); }
                foreach (var f in Feats.All) if (!feats.Contains(f.name) && career[(int)f.stat] >= f.goal) { feats.Add(f.name); g.featsDone.Add(f.name); }
            }
            g.tokens += g.xp / 10; xp += g.xp; g.levelAfter = Level; g.tokens += (g.levelAfter - g.levelBefore) * 60; tokens += g.tokens; foreach (Cosmetic c in Cosmetics.All) if (c.level > g.levelBefore && c.level <= g.levelAfter || c.feat != null && g.featsDone.Contains(c.feat)) g.unlocked.Add(c.name); Forget(utc); return g;
        }
        void Forget(DateTime utc) { int day = Missions.Day(utc) * 16 - 16, week = 1000000 + Missions.Week(utc) * 16; bool Old(int id) => id >= 1000000 ? id < week : id < day; foreach (int id in new List<int>(missions.Keys)) if (Old(id)) missions.Remove(id); claimed.RemoveWhere(Old); }

        // ---- things to wear
        public bool Has(Cosmetic c) => c.Free || c.price > 0 && owned.Contains(c.id) || c.level > 0 && Level >= c.level || c.feat != null && feats.Contains(c.feat);
        public bool Buy(Cosmetic c) { if (c.price <= 0 || Has(c) || tokens < c.price) return false; tokens -= c.price; owned.Add(c.id); return true; }
        public bool Wear(Cosmetic c) { if (!Has(c)) return false; outfit[c.slot] = c.index; return true; }
        public Identity Identity(string account) => new Identity { name = name, account = account, look = outfit.Look, lookHead = outfit.LookHead, lookBack = outfit.LookBack, level = (byte)Math.Min(255, Level), token = token };

        // ---- saved
        public void Io(Wire w)
        {
            int version = Version; w.Count(ref version); if (version < 1 || version > Version) { w.Fail(); return; } w.Text(ref name, 24); w.Long(ref token); w.Int(ref xp); w.Int(ref tokens); int n = career.Length; w.Count(ref n); if (n < 0 || n > 200) { w.Fail(); return; } for (int i = 0; i < n; i++) { int v = i < career.Length ? career[i] : 0; w.Int(ref v); if (i < career.Length) career[i] = v; }
            w.UShort(ref notes); Set(w, secrets, (ref string s) => w.Text(ref s)); Set(w, owned, (ref int v) => w.Int(ref v)); uint look = outfit.Look; ushort h = outfit.LookHead, b = outfit.LookBack; w.UInt(ref look); w.UShort(ref h); w.UShort(ref b); if (!w.writing) outfit = Cosmetics.Outfit.From(look, h, b);
            Map(w, missions, (ref int k) => w.Int(ref k), (ref int v) => w.Int(ref v)); Set(w, claimed, (ref int v) => w.Int(ref v)); Set(w, feats, (ref string s) => w.Text(ref s)); w.Bool(ref trained); w.Int(ref best); Map(w, muted, (ref string k) => w.Text(ref k), (ref string v) => w.Text(ref v)); Map(w, blocked, (ref string k) => w.Text(ref k), (ref string v) => w.Text(ref v)); if (version >= 2) Map(w, places, (ref string k) => w.Text(ref k), (ref int v) => w.Int(ref v)); else places.Clear();
        }
        delegate void One<T>(ref T v);
        static void Set<T>(Wire w, HashSet<T> set, One<T> one) { int n = set.Count; w.Count(ref n); if (n < 0 || n > 5000) { w.Fail(); return; } if (w.writing) { foreach (T v in set) { T c = v; one(ref c); } return; } set.Clear(); for (int i = 0; i < n && !w.Bad; i++) { T c = default; one(ref c); set.Add(c); } }
        static void Map<K, V>(Wire w, Dictionary<K, V> map, One<K> key, One<V> value) { int n = map.Count; w.Count(ref n); if (n < 0 || n > 5000) { w.Fail(); return; } if (w.writing) { foreach (var p in map) { K k = p.Key; V v = p.Value; key(ref k); value(ref v); } return; } map.Clear(); for (int i = 0; i < n && !w.Bad; i++) { K k = default; V v = default; key(ref k); value(ref v); if (k != null) map[k] = v; } }
    }

    /// <summary>
    /// Writes and reads small files so that neither a flat battery in the middle of writing nor a damaged file costs a career: a new file is
    /// finished before it takes the place of the old one, the old one is kept, and every file carries its own check sum.
    /// </summary>
    public static class SaveFile
    {
        const uint Magic = 0x5653424Fu;
        public static byte[] Seal(Action<Wire> io) { Wire w = Wire.Writer(1024); uint m = Magic, sum = 0; w.UInt(ref m); w.UInt(ref sum); io(w); byte[] d = w.ToArray(); sum = Crc(d, 8); for (int i = 0; i < 4; i++) d[4 + i] = (byte)(sum >> i * 8); return d; }
        public static bool Open(byte[] d, Action<Wire> io) { if (d == null || d.Length < 9 || BitConverter.ToUInt32(d, 0) != Magic || BitConverter.ToUInt32(d, 4) != Crc(d, 8)) return false; Wire r = Wire.Reader(d, 8, d.Length - 8); io(r); return !r.Bad; }
        static uint Crc(byte[] d, int from) { uint c = 0xFFFFFFFF; for (int i = from; i < d.Length; i++) { c ^= d[i]; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? c >> 1 ^ 0xEDB88320u : c >> 1; } return ~c; }

        public static bool Write(string path, Action<Wire> io)
        {
            try { Directory.CreateDirectory(Path.GetDirectoryName(path)); string fresh = path + ".new"; using (var f = new FileStream(fresh, FileMode.Create, FileAccess.Write)) { byte[] d = Seal(io); f.Write(d, 0, d.Length); f.Flush(true); } if (File.Exists(path)) { File.Delete(path + ".old"); File.Move(path, path + ".old"); } File.Move(fresh, path); return true; }
            catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; }
        }
        /// <summary>The newest file that is whole. make: builds what is read into, once for each try, so that half of a damaged file never remains.</summary>
        public static T Read<T>(string path, Func<T> make, Func<T, Action<Wire>> io) { foreach (string p in new[] { path, path + ".new", path + ".old" }) try { if (!File.Exists(p)) continue; T t = make(); if (Open(File.ReadAllBytes(p), io(t))) return t; } catch (IOException) { } catch (UnauthorizedAccessException) { } return make(); }
    }
}
