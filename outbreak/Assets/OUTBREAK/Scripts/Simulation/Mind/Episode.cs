using System;

namespace Outbreak.Simulation
{
    /// <summary>What can happen between two characters, or to one of them. The number is what lies in the save: only ever add at the end.</summary>
    public enum Deed : byte
    {
        None,
        // what anybody can live through
        Met, Returned, Freed, Rescued, LeftBehind, Promised, KeptPromise, BrokePromise, Gave, Helped, Refused, Talked, Argued, Comforted, Warned, SawBeast, HeardBeast, SawKill, SawFall, Died, Lost, ReachedSafety, PowerFailed, FoundTruth, Took, Explored,
        // what a creature lives through with somebody it hunts
        Hunted, Hid, FoundHidden, UsedDuct, UsedDoor, Fooled, Slipped, Caught, HurtBy, Stunned, Burnt, Fled, SawBody, Rivalry, Disturbed
    }

    /// <summary>One thing that somebody has lived through, or has been told. It is stored in a few bytes and fades unless it mattered.</summary>
    public sealed class Episode
    {
        public Deed what;
        /// <summary>Who did it, and to whom. 0 is the player, 0xFFFF nobody.</summary>
        public ushort who, whom = Chronicle.Nobody;
        /// <summary>Level and room: see Places.</summary>
        public ushort place;
        /// <summary>When, in seconds of the career; when it was last thought of.</summary>
        public uint when, recalled;
        /// <summary>How much it mattered (0..100), how it felt (-100..100), how often it happened, and one detail whose meaning depends on the deed.</summary>
        public byte weight, times = 1, detail; public sbyte feeling;
        /// <summary>Whether the one who remembers it was there, or only heard of it, and from whom.</summary>
        public bool told; public ushort teller = Chronicle.Nobody;

        /// <summary>Some things are never forgotten.</summary>
        public bool Lasting => weight >= 85;
        /// <summary>How present it still is (0..130). What mattered lasts longer, what was often thought of or happened often as well; hearsay fades first.</summary>
        public float Strength(uint now)
        {
            if (Lasting) return 100 + Math.Min((int)times, 10); float age = now > when ? now - when : 0, fresh = now > recalled ? now - recalled : 0; float half = 240 + weight * weight * 1.6f; if (told) half *= 0.6f;
            return (weight + Math.Min(times - 1, 6) * 5) * ((float)Math.Pow(0.5, age / half) * 0.75f + (float)Math.Pow(0.5, fresh / half) * 0.25f);
        }
        public bool Same(Episode o) => what == o.what && who == o.who && whom == o.whom && detail == o.detail;
        public void Io(Wire w)
        {
            byte k = (byte)what, f = (byte)feeling; w.Byte(ref k); w.UShort(ref who); w.UShort(ref whom); w.UShort(ref place); w.UInt(ref when); w.UInt(ref recalled); w.Byte(ref weight); w.Byte(ref times); w.Byte(ref detail); w.Byte(ref f); w.Bool(ref told); w.UShort(ref teller); if (!w.writing) { what = (Deed)k; feeling = (sbyte)f; if (what > Deed.Disturbed) w.Fail(); }
        }
        public override string ToString() => $"{what} {Chronicle.IdName(who)}{(whom == Chronicle.Nobody ? "" : ">" + Chronicle.IdName(whom))} @{Places.Describe(place)} w{weight} x{times}{(told ? " told" : "")}";
    }

    /// <summary>Something that is held to be true, without the scenes it came from. Only ever add at the end.</summary>
    public enum Known : byte
    {
        None,
        /// <summary>People: this one is dead, alive, in this place; keeps their word, or does not; is dangerous; knows the way about.</summary>
        IsDead, IsAlive, IsAt, KeepsWord, BreaksWord, IsKind, IsReckless, WasTheDonor, VossLied, WayOut, Nest,
        /// <summary>Creatures, about whoever they hunt: hides in lockers, uses ducts, throws things to be heard, fights back, carries fire, carries a gun; got away through this room; a good place to find somebody.</summary>
        HidesInLockers, UsesDucts, ThrowsLures, FightsBack, CarriesFire, CarriesGun, WayOfEscape, Haunt, ShutsDoors, RivalIs
    }

    public sealed class Fact
    {
        public Known what; public ushort about; /// <summary>A place or a detail.</summary>
        public ushort where; /// <summary>How sure (0..1), from how many scenes, and since when.</summary>
        public float sure; public byte count; public uint when; public bool told;
        public void Io(Wire w) { byte k = (byte)what; w.Byte(ref k); w.UShort(ref about); w.UShort(ref where); w.Unit(ref sure); w.Byte(ref count); w.UInt(ref when); w.Bool(ref told); if (!w.writing) { what = (Known)k; if (what > Known.RivalIs) w.Fail(); } }
        public override string ToString() => $"{what} {Chronicle.IdName(about)}{(where != 0 ? " " + Places.Describe(where) : "")} {sure:0.0}{(told ? " told" : "")}";
    }

    /// <summary>The sides of a relationship. They move on their own: one can fear somebody and still be loyal.</summary>
    public enum Tie : byte { Trust, Fear, Respect, Hostility, Familiarity, Gratitude, Suspicion, Loyalty, Count }

    /// <summary>How one character stands to another, 0..100 on every side.</summary>
    public sealed class Bond
    {
        public ushort to; readonly byte[] v = new byte[(int)Tie.Count]; public float this[Tie t] => v[(int)t] / 100f;
        public Bond() { v[(int)Tie.Trust] = 30; }
        /// <summary>The first impression wears off slowly: the further from the middle, the harder it moves.</summary>
        public void Move(Tie t, float by) { float x = v[(int)t]; by *= 100; by *= by > 0 ? 1 - x / 160 : 0.4f + x / 100; v[(int)t] = (byte)Mathx.Clamp((int)Math.Round(x + by), 0, 100); }
        public void Set(Tie t, float x) => v[(int)t] = (byte)Mathx.Clamp((int)(x * 100 + 0.5f), 0, 100);
        /// <summary>All in all: -1 = an enemy, 1 = a friend.</summary>
        public float Warmth => Mathx.Clamp(this[Tie.Trust] * 0.8f + this[Tie.Gratitude] * 0.5f + this[Tie.Loyalty] * 0.4f + this[Tie.Familiarity] * 0.2f - this[Tie.Hostility] - this[Tie.Suspicion] * 0.6f - this[Tie.Fear] * 0.3f - 0.25f, -1, 1);
        public void Io(Wire w) { w.UShort(ref to); for (int i = 0; i < v.Length; i++) { w.Byte(ref v[i]); if (v[i] > 100) v[i] = 100; } }
        public override string ToString() { string s = Chronicle.IdName(to) + ":"; for (int i = 0; i < v.Length; i++) if (v[i] > 0) s += " " + ((Tie)i).ToString().ToLowerInvariant() + " " + v[i]; return s; }
    }

    /// <summary>Rooms as two bytes, stable over versions: the level in the upper, the room in the lower.</summary>
    public static class Places
    {
        static readonly string[] levels = { "", "ward", "site09", "under", "relay", "bloom", "quarters", "core", "holding", "training" };
        public static ushort Of(string level, int room) { int l = Math.Max(0, Array.IndexOf(levels, level)); return (ushort)(l << 8 | (room < 0 ? 255 : room & 255)); }
        public static ushort Of(LevelDef l, Vec3 at) => Of(l.id, l.RoomAt(at)?.id ?? -1);
        public static int Room(ushort p) => (p & 255) == 255 ? -1 : p & 255; public static string Level(ushort p) => p >> 8 < levels.Length ? levels[p >> 8] : ""; public static bool In(ushort p, string level) => p >> 8 != 0 && Level(p) == level;
        public static string Describe(ushort p) => p == 0 ? "-" : Level(p) + "/" + Room(p);
    }
}
