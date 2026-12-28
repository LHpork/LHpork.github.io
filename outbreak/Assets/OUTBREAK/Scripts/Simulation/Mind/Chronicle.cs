using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>What has become of somebody. Only ever add at the end.</summary>
    public enum Fate : byte { Unmet, Waiting, Refuge, Along, Lost, Dead, Gone }

    /// <summary>One character that is remembered between missions: a person, or a creature that has been met before.</summary>
    public sealed class Soul
    {
        public ushort id; public string name = ""; public Fate fate; public Mind mind = new Mind(); public uint look; public ushort head, back;
        /// <summary>What somebody did before all this: it decides what they can do for others.</summary>
        public Calling calling; /// <summary>A creature: what it is, where it lives, what no longer works on it, how much is left of it, and how often it has been met.</summary>
        public Creature kind; public Variant kin; public byte maim, whole = 100, met; public ushort home; public uint seen;
        public bool Beast => kind != Creature.None; public bool Alive => fate != Fate.Dead && fate != Fate.Gone;
        public void Io(Wire w)
        {
            w.UShort(ref id); w.Text(ref name, 24); byte f = (byte)fate, k = (byte)kind, v = (byte)kin, c = (byte)calling; w.Byte(ref f); w.Byte(ref k); w.Byte(ref v); w.Byte(ref c); w.UInt(ref look); w.UShort(ref head); w.UShort(ref back); w.Byte(ref maim); w.Byte(ref whole); w.Byte(ref met); w.UShort(ref home); w.UInt(ref seen); mind.Io(w); if (w.writing) return;
            fate = (Fate)f; kind = (Creature)k; kin = (Variant)v; calling = (Calling)c; if (fate > Fate.Gone || kind > Creature.Origin || kin > Variant.Spawn || calling > Calling.Porter) w.Fail(); mind.most = Beast ? 14 : 28;
        }
    }
    public enum Calling : byte { None, Guard, Doctor, Cook, Child, Engineer, Porter }

    /// <summary>Something about a place that has been changed for good. Only ever add at the end.</summary>
    public enum Change : byte { None, Broken, Burnt, Opened, Cleared, Powered, Unpowered, Remains, Stain, Taken, Grown }
    public sealed class WorldMark
    {
        public Change what; /// <summary>The machine or room it is about, a detail, and where.</summary>
        public ushort which; public byte detail; public Vec3 at; public uint when;
        public void Io(Wire w) { byte k = (byte)what; w.Byte(ref k); w.UShort(ref which); w.Byte(ref detail); w.Place(ref at); w.UInt(ref when); if (!w.writing) { what = (Change)k; if (what > Change.Grown) w.Fail(); } }
    }
    /// <summary>What has been done to one place.</summary>
    public sealed class SiteRecord
    {
        public const int Most = 72; public string level = ""; public uint visited; public byte visits; public readonly List<WorldMark> marks = new List<WorldMark>();
        public void Set(Change what, int which, Vec3 at, uint when, int detail = 0)
        {
            bool thing = what != Change.Remains && what != Change.Stain && what != Change.Burnt; marks.RemoveAll(m => m.what == what && (thing ? m.which == which : Vec3.Distance(m.at, at) < 0.7f)); if (what == Change.Powered) marks.RemoveAll(m => m.what == Change.Unpowered && m.which == which); if (what == Change.Unpowered) marks.RemoveAll(m => m.what == Change.Powered && m.which == which); marks.Add(new WorldMark { what = what, which = (ushort)which, at = at, when = when, detail = (byte)detail });
            if (marks.Count > Most) { int i = marks.FindIndex(m => m.what == Change.Stain); if (i < 0) i = marks.FindIndex(m => m.what == Change.Burnt); if (i < 0) i = marks.FindIndex(m => m.what == Change.Remains); marks.RemoveAt(Math.Max(0, i)); }
        }
        public bool Has(Change what, int which) => marks.Exists(m => m.what == what && m.which == which);
        public void Io(Wire w) { w.Text(ref level, 16); w.UInt(ref visited); w.Byte(ref visits); Mind.List(w, marks, 200, () => new WorldMark(), m => m.Io(w)); }
    }

    /// <summary>
    /// The memory of the whole descent: who is who, what they remember, what has been done to the place. It lies in the save of whoever plays alone,
    /// in a sealed part of its own, so that if it is ever damaged nothing else is lost with it. Nothing here needs a network or a service.
    /// </summary>
    public sealed class Chronicle
    {
        public const int Version = 1; public const ushort You = 0, Mara = 1, Ines = 2, Tomas = 3, Anna = 4, Voss = 5, Wren = 6, Admin = 7, Nine = 8, FirstStranger = 20, FirstBeast = 1000, Nobody = 0xFFFF; public const int MostBeasts = 14, MostStrangers = 6;
        public float clock; public readonly List<Soul> souls = new List<Soul>(); public readonly List<SiteRecord> sites = new List<SiteRecord>(); ushort nextStranger = FirstStranger, nextBeast = FirstBeast; public byte visits; public uint Now => (uint)Math.Max(1, clock);
        /// <summary>People and places as they were when the present mission was last written down. If it is broken off, they go back to that.</summary>
        byte[] kept = new byte[0]; public bool Open => kept.Length > 0;
        static readonly string[] names = { "you", "MARA", "DR. OKAFOR", "TOMAS", "ANNA", "DR. VOSS", "WREN", "THE ADMINISTRATOR", "NINE" };
        public static string IdName(ushort id) => id < names.Length ? names[id] : id == Nobody ? "nobody" : "#" + id; public string NameOf(ushort id) => id < names.Length ? names[id] : Find(id)?.name ?? "somebody";

        public Soul Find(ushort id) => souls.Find(s => s.id == id);
        /// <summary>Somebody with a part in the story. They are who they are from the first time anybody asks.</summary>
        public Soul Person(ushort id)
        {
            Soul s = Find(id); if (s != null) return s; s = new Soul { id = id, name = IdName(id) }; switch (id)
            {   //                              confid fear trust curio aggr comp risk humour honest loyal wit patience
                case Mara: s.mind.temper = Temper.Make(78, 28, 38, 45, 55, 62, 66, 58, 82, 84, 72, 40); s.calling = Calling.Guard; break;
                case Ines: s.mind.temper = Temper.Make(42, 60, 62, 80, 15, 82, 35, 30, 70, 66, 90, 70); s.calling = Calling.Doctor; break;
                case Tomas: s.mind.temper = Temper.Make(55, 48, 80, 40, 12, 85, 25, 82, 76, 72, 50, 86); s.calling = Calling.Cook; break;
                case Anna: s.mind.temper = Temper.Make(35, 66, 48, 90, 10, 70, 45, 40, 88, 74, 68, 30); s.calling = Calling.Child; break;
                case Voss: s.mind.temper = Temper.Make(80, 40, 20, 88, 30, 18, 60, 22, 12, 15, 95, 75); s.calling = Calling.Doctor; break;
            }
            souls.Add(s); return s;
        }
        /// <summary>Somebody who was found on an expedition. The oldest one that nobody knows well moves on when there are too many.</summary>
        public Soul Stranger(string name, uint seed, uint look, ushort head, ushort back)
        {
            var have = souls.FindAll(x => x.id >= FirstStranger && x.id < FirstBeast); if (have.Count >= MostStrangers) { have.RemoveAll(x => x.fate == Fate.Along); have.Sort((a, b) => (a.Alive ? 1 : 0) != (b.Alive ? 1 : 0) ? (a.Alive ? 1 : 0) - (b.Alive ? 1 : 0) : a.mind.With(You)[Tie.Familiarity].CompareTo(b.mind.With(You)[Tie.Familiarity])); if (have.Count > 0) souls.Remove(have[0]); }
            var s = new Soul { id = nextStranger, name = name, look = look, head = head, back = back, calling = (Calling)(1 + new Rng(seed + 5).Range(0, 6)) }; if (s.calling == Calling.Child) s.calling = Calling.Porter; nextStranger = (ushort)(nextStranger + 1 >= FirstBeast ? FirstStranger : nextStranger + 1); while (Find(nextStranger) != null) nextStranger++; s.mind.temper = Temper.Born(seed); souls.Add(s); return s;
        }

        // ---- creatures that have been met before

        static readonly string[][] called = { new[] { "?" }, new[] { "LONGHAND", "THE CEILING", "NIGHT SHIFT", "BASKET", "KNUCKLE", "THE QUIET ONE" }, new[] { "CHOIRBOY", "THE BELL", "OLD THROAT", "SIREN", "THE LISTENER" }, new[] { "DOORMAN", "CELLAR", "THE WALL", "TWO BROTHERS", "HAMMER" }, new[] { "THE GARDENER", "SOFT ONE", "MILDEW", "FEVER" }, new[] { "BRANDT" }, new[] { "NINE" } };
        /// <summary>The creature of that kind that lives here: the same one as last time while it is alive, and somebody new otherwise. Two of a kind at once are two different ones.</summary>
        public Soul Beast(Creature kind, Variant kin, string level, Func<Soul, bool> busy = null)
        {
            Soul best = null; float top = -1; foreach (Soul s in souls) { if (s.kind != kind || s.kin != kin || !s.Alive || busy != null && busy(s)) continue; float v = (Places.In(s.home, level) ? 2 : 0) + Math.Min((int)s.met, 6) * 0.2f; if (v > top) { top = v; best = s; } } if (best != null && (top >= 2 || kind == Creature.Warden || souls.FindAll(s => s.kind == kind && s.Alive).Count >= 4)) { best.home = Places.Of(level, -1); return best; }
            var dead = souls.FindAll(s => s.Beast && !s.Alive); while (dead.Count > 6) { souls.Remove(dead[0]); dead.RemoveAt(0); } var all = souls.FindAll(s => s.Beast && s.Alive && (busy == null || !busy(s))); if (all.Count >= MostBeasts) { all.Sort((a, b) => a.seen.CompareTo(b.seen)); souls.Remove(all[0]); }
            string[] pool = called[Math.Min((int)kind, called.Length - 1)]; int n = nextBeast - FirstBeast; string name = pool[n % pool.Length]; for (int i = 0; i < pool.Length && souls.Exists(s => s.name == name); i++) name = pool[(n + i) % pool.Length]; if (kin != Variant.None) name = Outbreak.Simulation.Beast.Of(kind, kin).name; else if (souls.Exists(s => s.name == name)) name += " " + (n + 1);
            var b = new Soul { id = nextBeast++, name = name, kind = kind, kin = kin, fate = Fate.Waiting, home = Places.Of(level, -1), seen = Now }; b.mind.most = 14; b.mind.temper = Temper.Born((uint)(b.id * 31 + (int)kind)); if (nextBeast > 60000) nextBeast = FirstBeast; souls.Add(b); return b;
        }

        public SiteRecord Site(string level) { SiteRecord s = sites.Find(x => x.level == level); if (s == null) sites.Add(s = new SiteRecord { level = level }); return s; }

        /// <summary>Time has gone by: everybody forgets a little, wounds close, nothing grows back.</summary>
        public void Pass(float seconds, bool rest = false) { clock += Math.Max(0, seconds); foreach (Soul s in souls) { s.mind.Settle(Now); if (rest && s.Beast && s.Alive && s.whole < 100) { s.whole = (byte)Math.Min(100, s.whole + 25); s.maim = (byte)(s.maim & (byte)(Maim.LostLeft | Maim.LostRight | Maim.Torn | Maim.Ragged | Maim.HurtHead) | (s.whole < 70 ? s.maim & (byte)Maim.HurtLegs : 0)); } } }

        // ---- broken off, and written down

        /// <summary>From here one can go on. What people lived through after this counts only once the next such point is reached. Creatures are different: they remember.</summary>
        public void Keep() { Wire w = Wire.Writer(4096); Part(w); kept = w.ToArray(); } public void Done() => kept = new byte[0];
        /// <summary>The last attempt was broken off: people and places are as they were.</summary>
        public void Back() { if (kept.Length == 0) return; var c = new Chronicle(); Wire r = Wire.Reader(kept); c.Part(r); if (r.Bad) { kept = new byte[0]; return; } souls.RemoveAll(s => !s.Beast); souls.InsertRange(0, c.souls); sites.Clear(); sites.AddRange(c.sites); nextStranger = c.nextStranger; }
        void Part(Wire w) { var people = w.writing ? souls.FindAll(s => !s.Beast) : souls; Mind.List(w, people, 40, () => new Soul(), s => s.Io(w)); Mind.List(w, sites, 16, () => new SiteRecord(), s => s.Io(w)); w.UShort(ref nextStranger); }
        /// <summary>A mission is played over again: the creatures are the same ones and the walls bear what they bear, but the people have not met anybody yet.</summary>
        public Chronicle Echo() { var c = new Chronicle { clock = clock, nextBeast = nextBeast, visits = visits }; foreach (Soul s in souls) if (s.Beast) c.souls.Add(s); Wire w = Wire.Writer(1024); Mind.List(w, sites, 16, () => new SiteRecord(), x => x.Io(w)); Wire r = Wire.Reader(w.ToArray()); Mind.List(r, c.sites, 16, () => new SiteRecord(), x => x.Io(r)); return c; }
        /// <summary>That is how it went, then. What came out differently this time takes the place of what was.</summary>
        public void Take(Chronicle echo) { clock = Math.Max(clock, echo.clock); nextBeast = Math.Max(nextBeast, echo.nextBeast); souls.RemoveAll(s => s.Beast); foreach (Soul s in echo.souls) { if (s.Beast) { souls.Add(s); continue; } Soul own = Find(s.id); if (own == null) souls.Add(s); else if (own.fate != s.fate && s.fate != Fate.Unmet && !(s.fate == Fate.Along && own.fate == Fate.Refuge)) { souls.Remove(own); souls.Add(s); } } foreach (SiteRecord s in echo.sites) { sites.RemoveAll(x => x.level == s.level); sites.Add(s); } }

        public void Io(Wire w) { int v = Version; w.Count(ref v); if (v < 1 || v > Version) { w.Fail(); return; } w.Float(ref clock); w.Byte(ref visits); w.UShort(ref nextStranger); w.UShort(ref nextBeast); Mind.List(w, souls, 60, () => new Soul(), s => s.Io(w)); Mind.List(w, sites, 16, () => new SiteRecord(), s => s.Io(w)); w.Blob(ref kept, 200000); }
        /// <summary>Into and out of a save. If what is read cannot be understood, null comes back and the rest of the save is still good.</summary>
        public byte[] Seal() => SaveFile.Seal(Io); public static Chronicle Open_(byte[] d) { var c = new Chronicle(); try { return SaveFile.Open(d, c.Io) ? c : null; } catch (ArgumentException) { return null; } }

        /// <summary>A career from before anybody remembered anything: what is known of it is what was decided.</summary>
        public static Chronicle From(SoloSave s)
        {
            var c = new Chronicle { clock = Math.Max(1, s.stats[(int)SoloStat.Time]) }; if (!s.Did(7)) return c; ushort at = Places.Of("quarters", -1); uint t = c.Now; void Safe(ushort id, bool yes, Deed how) { Soul p = c.Person(id); p.fate = yes ? Fate.Refuge : Fate.Lost; if (!yes) return; p.mind.Live(Deed.Met, t, You, Nobody, at, 60, 20); p.mind.Live(how, t, You, id, at, 95, 80); p.mind.Feel(You, Tie.Gratitude, 0.6f); p.mind.Feel(You, Tie.Trust, 0.3f); p.mind.Feel(You, Tie.Familiarity, 0.2f); }
            Safe(Mara, s.Decided(Decision.SavedOfficer), Deed.Freed); Safe(Ines, s.Decided(Decision.SavedResearcher), Deed.Rescued); foreach (ushort id in new[] { Tomas, Anna }) { Soul p = c.Person(id); p.fate = Fate.Refuge; if (s.Decided(Decision.AnsweredRadio)) { p.mind.Live(Deed.Promised, t, You, id, at, 90, 40); p.mind.Feel(You, Tie.Trust, 0.15f); } } return c;
        }
    }
}
