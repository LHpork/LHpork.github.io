using System;
using System.IO;

namespace Outbreak.Simulation
{
    /// <summary>
    /// What somebody knows of magic, from one match to the next: experience, what was made better, how well each spell is known from using it, and which
    /// spells lie ready. It has a file of its own. A file that can not be read is never written over: it is tried again, and then set aside.
    /// </summary>
    public sealed class Grimoire
    {
        public const int Version = 1, StarXp = 800; public int xp; public readonly byte[] up = new byte[ArtInfo.Count]; public readonly int[] practice = new int[ArtInfo.Count]; /// <summary>The spells that lie ready, as numbers of the spell + 1. 0 = an empty place.</summary>
        public readonly byte[] bar = { 1, 0, 0, 0, 0, 0, 0, 0 }; public byte slot; /// <summary>The wand that is shown: the look of a rank, or 255 for the best one there is.</summary>
        public byte wand = 255; /// <summary>The match that was booked last, and how much of it. So that leaving and coming back never counts anything twice.</summary>
        public uint seed; public int seen; public int casts, felled, reactions;

        public int Level => ArtInfo.LevelOf(xp).level; public MageRank Rank => ArtInfo.RankOf(Level); /// <summary>Experience past the last level becomes stars.</summary>
        public int Stars => Math.Max(0, xp - ArtInfo.Total(ArtInfo.Top)) / StarXp; public byte Look => (byte)Math.Min((int)wand, (int)Rank);
        public static readonly int[] Mastery = { 12, 40, 100, 220, 450 }; public int Known(int art) { int k = 0; while (k < Mastery.Length && practice[art] >= Mastery[k]) k++; return k; }
        public bool Has(int art) => art >= 0 && art < ArtInfo.Count && Level >= ArtInfo.Of(art).level; public int Spent { get { int n = 0; foreach (byte u in up) n += ArtInfo.Paid(u); return n; } } public int Points => Math.Max(0, Level - 1 - Spent);
        public int Price(int art) => up[art] + 1; public bool CanBetter(int art) => Has(art) && up[art] < ArtInfo.MostUp && Points >= Price(art); public bool Better(int art) { if (!CanBetter(art)) return false; up[art]++; return true; }
        /// <summary>All points back, to be spent again.</summary>
        public void Forget() => Array.Clear(up, 0, up.Length);
        public byte[] Skills() { var b = new byte[ArtInfo.Count]; for (int i = 0; i < b.Length; i++) b[i] = Has(i) ? ArtInfo.Skill(up[i], Known(i)) : (byte)0; return b; }
        public int At(int place) => bar[place] - 1; public int Ready => At(slot);
        public void Lay(int place, int art) { if (art >= 0 && !Has(art)) return; for (int i = 0; i < bar.Length; i++) if (art >= 0 && bar[i] == art + 1) bar[i] = bar[place]; bar[place] = (byte)(art + 1); }

        /// <summary>Books what a match has taught so far. Returns what is new.</summary>
        public int Book(uint match, int brought, int lore) { if (match != seed) { seed = match; seen = 0; } int more = Math.Max(0, lore - seen); if (more == 0) return 0; seen = lore; int before = Level; xp += more; Unlocked(before); return more; }
        /// <summary>New spells find an empty place by themselves.</summary>
        public void Unlocked(int before) { int l = Level; for (int i = 0; i < ArtInfo.Count; i++) { int at = ArtInfo.Of(i).level; if (at <= before || at > l) continue; int free = Array.IndexOf(bar, (byte)0); if (free >= 0 && Array.IndexOf(bar, (byte)(i + 1)) < 0) bar[free] = (byte)(i + 1); } }

        public void Io(Wire w)
        {
            int v = Version, n = ArtInfo.Count; w.Count(ref v); if (v < 1 || v > Version) { w.Fail(); return; } w.Int(ref xp); w.Count(ref n); if (n < 0 || n > 255) { w.Fail(); return; }
            for (int i = 0; i < n; i++) { byte u = 0; int p = 0; if (i < ArtInfo.Count) { u = up[i]; p = practice[i]; } w.Byte(ref u); w.Count(ref p); if (i < ArtInfo.Count) { up[i] = u; practice[i] = p; } }
            for (int i = 0; i < bar.Length; i++) w.Byte(ref bar[i]); w.Byte(ref slot); w.Byte(ref wand); w.UInt(ref seed); w.Int(ref seen); w.Count(ref casts); w.Count(ref felled); w.Count(ref reactions); if (!w.writing && !w.Bad) Clean();
        }
        /// <summary>Whatever can not be true is put right, and nothing else is touched.</summary>
        public void Clean()
        {
            xp = Mathx.Clamp(xp, 0, 2000000000); for (int i = 0; i < ArtInfo.Count; i++) { if (practice[i] < 0) practice[i] = 0; if (up[i] > ArtInfo.MostUp || !Has(i)) up[i] = 0; } if (Spent > Level - 1) Forget(); for (int i = 0; i < bar.Length; i++) { if (bar[i] > ArtInfo.Count || bar[i] > 0 && !Has(bar[i] - 1)) bar[i] = 0; for (int k = 0; k < i; k++) if (bar[i] != 0 && bar[k] == bar[i]) bar[i] = 0; } if (slot >= bar.Length) slot = 0; if (wand != 255 && wand > (int)Rank) wand = 255; if (seen < 0) seen = 0; bool none = true; foreach (byte b in bar) none &= b == 0; if (none) bar[0] = 1;
        }
        public Grimoire Copy() { Wire w = Wire.Writer(512); Io(w); var g = new Grimoire(); g.Io(Wire.Reader(w.ToArray())); return g; }
        /// <summary>What was learned while the file could not be read, added to what is in the file.</summary>
        public void Join(Grimoire late) { int before = Level; xp += late.xp; for (int i = 0; i < practice.Length; i++) practice[i] += late.practice[i]; casts += late.casts; felled += late.felled; reactions += late.reactions; if (late.seed != 0) { seed = late.seed; seen = late.seen; } Unlocked(before); Clean(); }
    }

    /// <summary>Brings a grimoire from its file and back. It writes only when it knows what was there before.</summary>
    public sealed class GrimoireShelf
    {
        public enum State { Whole, Trying, SetAside } public State state { get; private set; } readonly string path; float again; int tries; public Grimoire book { get; private set; } = new Grimoire(); public bool dirty; public float since; public bool Failed { get; private set; }
        /// <summary>What the player has to be told, once.</summary>
        public Action<string, bool> tell; public Action changed; public static readonly float[] Waits = { 1, 2, 4, 8, 15 };
        public GrimoireShelf(string path) { this.path = path; if (!Try()) { state = State.Trying; again = Waits[0]; } }

        bool Try()
        {
            bool there = false; if (string.IsNullOrEmpty(path)) return true; foreach (string p in new[] { path, path + ".new", path + ".old" }) try { if (!File.Exists(p)) continue; there = true; var g = new Grimoire(); if (!SaveFile.Open(File.ReadAllBytes(p), g.Io)) continue; if (state == State.Trying) { Grimoire late = book; g.Join(late); dirty = true; } book = g; state = State.Whole; return true; } catch (IOException) { there = true; } catch (UnauthorizedAccessException) { there = true; } return !there && state != State.Trying;
        }
        /// <summary>Regularly, whatever happens; and at once after something important (see Soon).</summary>
        public void Update(float dt)
        {
            if (state == State.Trying && (again -= dt) <= 0) { if (Try()) { tell?.Invoke("Your grimoire is back.", false); changed?.Invoke(); } else if (++tries < Waits.Length) { again = Waits[tries]; if (tries == 2) tell?.Invoke("Your grimoire can not be read yet. It is being tried again, and nothing is written over it.", true); } else Aside(); } since += dt; if (dirty && since > 20) Save();
        }
        /// <summary>It stays damaged. All of it is kept under another name before anything new is written.</summary>
        void Aside() { try { foreach (string end in new[] { "", ".new", ".old" }) if (File.Exists(path + end)) File.Copy(path + end, path + (end == "" ? "" : end) + ".bad", true); state = State.SetAside; dirty = true; tell?.Invoke("Your grimoire is damaged. It was set aside, not deleted, and a new one was begun.", true); } catch (IOException) { tries = 2; again = 15; } catch (UnauthorizedAccessException) { tries = 2; again = 15; } }
        /// <summary>true: it is written down, or there is nothing to write.</summary>
        public bool Save()
        {
            if (!dirty || string.IsNullOrEmpty(path)) return true; if (state == State.Trying) return false; since = 0; if (!SaveFile.Write(path, book.Io)) { Failed = true; since = 15; return false; } try { var check = new Grimoire(); if (!SaveFile.Open(File.ReadAllBytes(path), check.Io) || check.xp != book.xp) { Failed = true; since = 15; return false; } } catch (IOException) { Failed = true; since = 15; return false; } Failed = false; dirty = false; return true;
        }
        /// <summary>A copy that a service has kept. It is taken only if it holds more.</summary>
        public void Offer(byte[] d) { if (d == null) return; var g = new Grimoire(); if (!SaveFile.Open(d, g.Io) || g.xp <= book.xp) return; if (state == State.Trying) { g.Join(book); state = State.Whole; } book = g; dirty = true; changed?.Invoke(); }
    }
}
