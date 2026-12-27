using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>How hard the site is on somebody who is alone. It changes what the creatures notice, remember and learn, not how much they can take.</summary>
    public enum Difficulty : byte { Story, Normal, Hard, Nightmare }

    /// <summary>What a difficulty means in numbers.</summary>
    public sealed class Hardness
    {
        public string name, line; public int skill, recoveries, hunters; public float sight, hearing, pace, damage, memory, adapts, relief, supplies, infection, xp;
        static readonly Hardness[] all =
        {
            new Hardness { name = "STORY", line = "They look less far and give up sooner. For those who want to see how it ends.", skill = 0, recoveries = 4, hunters = 0, sight = 0.72f, hearing = 0.75f, pace = 0.86f, damage = 0.6f, memory = 0.6f, adapts = 0, relief = 50, supplies = 1.5f, infection = 0.6f, xp = 0.8f },
            new Hardness { name = "NORMAL", line = "As it is meant to be.", skill = 1, recoveries = 3, hunters = 0, sight = 0.95f, hearing = 0.95f, pace = 0.95f, damage = 0.85f, memory = 1, adapts = 1, relief = 32, supplies = 1, infection = 1, xp = 1 },
            new Hardness { name = "HARD", line = "They search longer, learn your habits faster, and there is less to find.", skill = 2, recoveries = 2, hunters = 1, sight = 1.05f, hearing = 1.1f, pace = 1, damage = 1, memory = 1.5f, adapts = 1.6f, relief = 20, supplies = 0.7f, infection = 1.25f, xp = 1.35f },
            new Hardness { name = "NIGHTMARE", line = "They work together, forget little, and you get up once at most.", skill = 2, recoveries = 1, hunters = 1, sight = 1.15f, hearing = 1.25f, pace = 1.04f, damage = 1.15f, memory = 2.2f, adapts = 2.4f, relief = 12, supplies = 0.45f, infection = 1.5f, xp = 1.8f },
        };
        public static Hardness Of(Difficulty d) => all[(int)d & 3];
    }

    /// <summary>What is known about one mission: how it went, best of all tries.</summary>
    public sealed class MissionRecord
    {
        /// <summary>1 bit per difficulty; the best grade (0 none, 1 D .. 5 S); 1 bit per challenge.</summary>
        public byte done, grade, challenges; public float best; public ushort tries;
        public void Io(Wire w) { w.Byte(ref done); w.Byte(ref grade); w.Byte(ref challenges); w.Float(ref best); w.UShort(ref tries); }
    }

    /// <summary>Where a run goes on, and with what.</summary>
    public sealed class Checkpoint
    {
        public byte mission, beat, difficulty, recoveries; public bool plus; public float health = 100, infection, time; public ushort caught, noticed, used; public uint flags; public readonly uint[] taken = new uint[4]; public readonly List<(ItemKind kind, byte charge)> kit = new List<(ItemKind, byte)>(); public long when;
        public void Io(Wire w)
        {
            w.Byte(ref mission); w.Byte(ref beat); w.Byte(ref difficulty); w.Byte(ref recoveries); w.Bool(ref plus); w.Float(ref health); w.Float(ref infection); w.Float(ref time); w.UShort(ref caught); w.UShort(ref noticed); w.UShort(ref used); w.UInt(ref flags); for (int i = 0; i < taken.Length; i++) w.UInt(ref taken[i]); w.Long(ref when);
            int n = kit.Count; w.Small(ref n); if (n < 0 || n > 32) { w.Fail(); return; } var l = new List<(ItemKind, byte)>(kit); kit.Clear(); for (int i = 0; i < n; i++) { byte k = i < l.Count ? (byte)l[i].Item1 : (byte)0, c = i < l.Count ? l[i].Item2 : (byte)0; w.Byte(ref k); w.Byte(ref c); kit.Add(((ItemKind)k, c)); }
        }
    }

    /// <summary>One line of a local board: how far somebody got in an arena.</summary>
    public sealed class StandRecord { public byte arena, wave, difficulty; public ushort downed; public float time, unhurt; public long when; public void Io(Wire w) { w.Byte(ref arena); w.Byte(ref wave); w.Byte(ref difficulty); w.UShort(ref downed); w.Float(ref time); w.Float(ref unhurt); w.Long(ref when); } }

    public enum Matter : byte { Parts, Biological, Medical, Metal, Chemicals, Cells }
    public enum SoloStat : byte { Time, Missions, Caught, Escapes, Stunned, Recoveries, Crafted, Used, Notes, Secrets, Rescues, Expeditions, Extractions, Failed, Depths, Stands, Waves, Distance, Hidden, Abilities, Killed, Count }

    /// <summary>
    /// Everything somebody has done and found while playing alone. It lies in a file of its own beside the career, needs no network, carries a check
    /// sum, and the version before it is always kept.
    /// </summary>
    public sealed class SoloSave
    {
        public const int Version = 3, Missions = 10, Kinds = 7, Beasts = 13, Arenas = 5, BoardSize = 5;
        public int xp, spent; public readonly byte[] skills = new byte[32]; public byte abilities, ability; public readonly int[] materials = new int[6]; public uint recipes = 0b11, cosmetics; public readonly MissionRecord[] missions = new MissionRecord[Missions]; public Checkpoint going; /// <summary>An expedition that has not come up yet.</summary>
        public Contract contract;
        /// <summary>1 bit per document, recording, specimen, design and file on a person; per secret room.</summary>
        public readonly uint[] finds = new uint[4]; public uint secrets;
        /// <summary>What is known of each creature, 1 bit per insight, and how often it was met.</summary>
        public readonly byte[] insights = new byte[Beasts]; public readonly ushort[] met = new ushort[Beasts], escaped = new ushort[Beasts], stunned = new ushort[Beasts]; public ushort variants;
        public uint decisions; public byte endings, last; public int plus; public byte difficulty = 1; public uint modifiers; public readonly List<StandRecord> board = new List<StandRecord>(); public readonly int[] stats = new int[(int)SoloStat.Count];

        /// <summary>Who has been met, what they remember, and what has been done to the place.</summary>
        public Chronicle book = new Chronicle(); /// <summary>Set when that part of the file could not be read. The rest was.</summary>
        public bool bookLost;

        public SoloSave() { for (int i = 0; i < Missions; i++) missions[i] = new MissionRecord(); }

        // ---- questions

        public int Level => LevelOf(xp).level;
        /// <summary>The level, how far into it, and how much it takes.</summary>
        public static (int level, int into, int need) LevelOf(int xp) { int l = 1, need = 400; while (xp >= need && l < 60) { xp -= need; l++; need = 400 + (l - 1) * 90; } return (l, xp, need); }
        public int Points => Math.Max(0, Level - 1 + CountBits(endings) * 2 - spent);
        public static int CountBits(uint v) { int n = 0; while (v != 0) { v &= v - 1; n++; } return n; }
        public bool Did(int mission) => mission < 0 || missions[mission].done != 0; public bool Open(int mission) => mission == 0 || Did(mission - 1); public int Reached { get { int n = 0; while (n < Missions && Did(n)) n++; return n; } }
        public int Rank(Skill s) => skills[(int)s]; public bool Has(SoloAbility a) => (abilities & 1 << (int)a) != 0; public bool Knows(ItemKind k) => (recipes & 1u << Recipe.Index(k)) != 0;
        public bool Found(int f) => f >= 0 && f < 128 && (finds[f >> 5] & 1u << (f & 31)) != 0; public int FoundCount { get { int n = 0; foreach (uint f in finds) n += CountBits(f); return n; } }
        /// <summary>Returns true if it is new.</summary>
        public bool Find(int f) { if (f < 0 || f >= 128 || Found(f)) return false; finds[f >> 5] |= 1u << (f & 31); stats[(int)SoloStat.Notes]++; return true; }
        public bool Decided(Decision d) => (decisions & 1u << (int)d) != 0; public void Decide(Decision d, bool yes = true) { if (yes) decisions |= 1u << (int)d; else decisions &= ~(1u << (int)d); }
        public void Count(SoloStat s, int n = 1) => stats[(int)s] = Math.Max(0, stats[(int)s] + n);

        /// <summary>Learns something about a creature. Returns true if it is new.</summary>
        public bool Learn(Creature c, Insight i) => Learn((int)c, i);
        public bool Learn(int k, Insight i) { if (k <= 0 || k >= Beasts || (insights[k] & 1 << (int)i) != 0) return false; insights[k] |= (byte)(1 << (int)i); return true; }

        /// <summary>Puts a result on the board of its arena if it is good enough. Returns its place, 0 = the best, or -1.</summary>
        public int Enter(StandRecord r)
        {
            var l = board.FindAll(b => b.arena == r.arena); int at = 0; while (at < l.Count && (l[at].wave > r.wave || l[at].wave == r.wave && l[at].time >= r.time)) at++; if (at >= BoardSize) return -1; l.Insert(at, r); while (l.Count > BoardSize) l.RemoveAt(BoardSize); board.RemoveAll(b => b.arena == r.arena); board.AddRange(l); return at;
        }

        public void Io(Wire w)
        {
            int v = Version; w.Count(ref v); if (v < 1 || v > Version) { w.Fail(); return; } w.Int(ref xp); w.Int(ref spent); for (int i = 0; i < skills.Length; i++) w.Byte(ref skills[i]); w.Byte(ref abilities); w.Byte(ref ability); for (int i = 0; i < materials.Length; i++) w.Int(ref materials[i]); w.UInt(ref recipes); w.UInt(ref cosmetics); foreach (MissionRecord m in missions) m.Io(w);
            bool on = going != null; w.Bool(ref on); if (on) { going ??= new Checkpoint(); going.Io(w); } else going = null; on = contract != null; w.Bool(ref on); if (on) { contract ??= new Contract(); contract.Io(w); } else contract = null; for (int i = 0; i < finds.Length; i++) w.UInt(ref finds[i]); w.UInt(ref secrets); for (int i = 0; i < Kinds; i++) Beast_(w, i); w.UShort(ref variants);
            w.UInt(ref decisions); w.Byte(ref endings); w.Byte(ref last); w.Int(ref plus); w.Byte(ref difficulty); w.UInt(ref modifiers); int n = board.Count; w.Count(ref n); if (n < 0 || n > 200) { w.Fail(); return; } if (!w.writing) board.Clear(); for (int i = 0; i < n && !w.Bad; i++) { StandRecord r = w.writing ? board[i] : new StandRecord(); r.Io(w); if (!w.writing) board.Add(r); }
            n = stats.Length; w.Count(ref n); if (n < 0 || n > 200) { w.Fail(); return; } for (int i = 0; i < n; i++) { int s = i < stats.Length ? stats[i] : 0; w.Int(ref s); if (i < stats.Length) stats[i] = s; } if (v < 2 && going != null && (going.mission == 4 && going.beat > 2 || going.mission == 8 && going.beat > 3)) going.beat++; if (v > 1) for (int i = Kinds; i < Beasts; i++) Beast_(w, i);
            if (v < 3) { book = Chronicle.From(this); return; } byte[] sealed_ = w.writing ? book.Seal() : null; w.Blob(ref sealed_, 1 << 20); if (w.writing || w.Bad) return; Chronicle c = Chronicle.Open_(sealed_); bookLost = c == null; book = c ?? Chronicle.From(this);
        }
        void Beast_(Wire w, int i) { w.Byte(ref insights[i]); w.UShort(ref met[i]); w.UShort(ref escaped[i]); w.UShort(ref stunned[i]); }
    }

    /// <summary>What playing alone brings to wear, down there and among others. It is looks only.</summary>
    public static class Deeds
    {
        public static readonly (string name, string line, Func<SoloSave, bool> done)[] All =
        {
            ("SUBJECT NINE", "finish mission 9", s => s.Did(8)), ("DAYLIGHT", "end it by escaping", s => (s.endings & 1) != 0), ("THE KEEPER", "end it by staying", s => (s.endings & 2) != 0), ("NOT ALONE", "end it by hand", s => (s.endings & 4) != 0), ("RARE SIGHT", "meet a rare one", s => s.variants != 0),
            ("THE WHOLE FILE", "find everything", s => s.FoundCount >= Outbreak.Simulation.Find.All.Count), ("DEEP CREW", "5 expedition levels", s => s.stats[(int)SoloStat.Depths] >= 5), ("LAST SHIFT", "arena: wave 8", s => s.board.Exists(r => r.wave >= 8)),
        };
        public static string Line(string name) { foreach (var d in All) if (d.name == name) return d.line; return null; }
    }

    /// <summary>What somebody decided on the way down. The site remembers.</summary>
    public enum Decision : byte { TrustedVoice, OpenedForVoice, SavedResearcher, SavedOfficer, AnsweredRadio, TookSample, ReadTheTruth, MetTheOther, ToldMara, SparedWarden }
    /// <summary>What can be known of a creature: how it looks, how it lives, what it can do, what it cannot stand, what it is.</summary>
    public enum Insight : byte { Appearance, Behaviour, Strength, Weakness, Biology, Origin }
}
