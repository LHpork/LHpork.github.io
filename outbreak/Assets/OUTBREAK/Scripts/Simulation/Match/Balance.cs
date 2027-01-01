using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>What creatures can grow into. Every one costs something.</summary>
    public enum Upgrade : byte { LongLimbs, OpenEars, ThickHide, Coiled, WideThroat, Siege, Fertile }

    /// <summary>The numbers of one creature.</summary>
    [Serializable]
    public class CreatureSpec
    {
        public Creature kind; public string name = "", line = "", weakness = "";
        public float strikeDamage = 50, strikeEvery = 0.9f, strikeReach = 0.34f;
        public float hearing = 1, stagger = 1, sight = 1;
        /// <summary>Cooldowns and windups of the three abilities.</summary>
        public float[] cool = { 7, 10, 14 }, windup = { 0.5f, 0.5f, 0.5f };
        public string[] ability = { "", "", "" };
        /// <summary>How much it stands; how hard it has to be shaken to lose its balance; what spoils an attack it prepares; at which health it changes its mind; what a hit on the weak place is worth.</summary>
        public float tough = 110, poise = 26, interrupt = 12, breaks = 42, weakTakes = 2; public bool severs = true;
        /// <summary>What each kind of harm does to it: blunt, edge, shock, fire, bolt, chemicals, pulse, crushing.</summary>
        public float[] takes = { 1, 1, 1, 1, 1, 1, 1, 1 };
    }

    /// <summary>Every number that decides how fair, how fast and how frightening a match is. Lives in one asset; nothing here is hidden in code.</summary>
    [Serializable]
    public class Balance
    {
        // time
        public float headStart = 25, bleed = 30, turning = 5, revealTime = 6, resultsTime = 22;
        public int openTasks = 2; public float callWait = 45, doorsOpen = 60, secureTime = 2.5f;
        // survivors
        public float health = 100, rescueTime = 6, rescueTwoHands = 1.5f, rescueMedkit = 2f, rescuedHealth = 60, feedSpeed = 1.7f; public int maxDowns = 2;
        public float strikeImmunity = 0.9f, infectionFade = 0.012f, heal = 1.1f, healAfter = 9, healTo = 70, infectionTurns = 1f;
        public float grace = 3f;
        // noise, in metres at which a careful ear hears it
        public float noiseStep = 11, noiseVoice = 20, noiseThrow = 17, noiseBreak = 30, noiseDevice = 13, noiseWounded = 5, noiseDecoy = 27;
        // equipment
        public float decoyTime = 11, flareTime = 26, flareRadius = 3.4f, flareLight = 8, detectorTime = 80, detectorRange = 9.5f, detectorEvery = 2.4f, lockdownTime = 22, grenadeFuse = 1.3f, grenadeRadius = 7, grenadeStun = 2.6f, stabiliserTime = 1.1f, bandageTime = 2.2f, bandage = 60;
        public int equipment = 13, junk = 12;
        // creatures
        public float pounceSpeed = 9.4f, pounceTime = 0.85f, pounceDamage = 68, pounceAmbush = 100, pounceMiss = 0.9f;
        public float pulseRange = 24, pulseTime = 4, screamRange = 9.5f, screamCone = 0.62f, screamSlow = 2.6f, screamDeaf = 4;
        public float slamInner = 1.35f, slamOuter = 2.7f, slamDamage = 85, slamEdge = 34, chargeSpeed = 8.2f, chargeTime = 2.4f, chargeDamage = 60, chargeStun = 1.7f, jamTime = 18;
        public float cloudRadius = 2.7f, cloudTime = 9, cloudInfection = 0.15f, patchTime = 28, patchRadius = 1.5f, markTime = 12, growthTime = 40; public int growthMax = 2;
        public float burnDamage = 6;
        public int[] upgradeAt = { 120, 280 };
        public int pointsInfect = 100, pointsDown = 40, pointsHit = 12, pointsBreak = 6, pointsReveal = 4;
        // events
        public float firstEvent = 70, eventEvery = 62, eventSpread = 22, powerOutTime = 38, lockdownEvent = 24, gasTime = 30, gasDamage = 5, floodTime = 45, faultTime = 26, arcDamage = 25, alarmTime = 20, breachTime = 55;
        /// <summary>Hide and seek has numbers of its own.</summary>
        public SeekBalance seek = new SeekBalance();
        // finding things
        public CreatureSpec[] creatures = Creatures();

        public CreatureSpec Of(Creature c) { foreach (CreatureSpec s in creatures) if (s.kind == c) return s; return creatures[0]; }

        /// <summary>The numbers of this one, which may belong to a kind of its own.</summary>
        public CreatureSpec Of(Actor a) => a.variant != 0 && Breed.Of(a.variant).from == a.creature ? Breed.Of(a.variant).spec : Of(a.creature);

        static CreatureSpec[] Creatures() => new[]
        {
            new CreatureSpec { kind = Creature.Stalker, name = "STALKER", line = "Climbs anything. Waits. Leaps.", weakness = "Fragile. Light gives it away.", strikeDamage = 34, strikeEvery = 0.9f, stagger = 1.4f, tough = 115, poise = 22, interrupt = 9, breaks = 45, takes = new[] { 1.15f, 1, 1.4f, 1.2f, 1, 0.6f, 1, 1.5f }, cool = new[] { 6.5f, 0, 0 }, windup = new[] { 0.55f, 0, 0 }, ability = new[] { "POUNCE", "AMBUSH", "" } },
            new CreatureSpec { kind = Creature.Howler, name = "HOWLER", line = "Hears what others miss. Its scream takes the strength out of your hands.", weakness = "Deaf after it screams. Hates loud devices.", strikeDamage = 30, strikeEvery = 1f, hearing = 1.6f, stagger = 1.2f, sight = 0.7f, tough = 135, poise = 26, interrupt = 7, breaks = 40, weakTakes = 2.4f, takes = new[] { 1, 1, 1, 1, 1, 0.8f, 1.5f, 1.2f }, cool = new[] { 16f, 10f, 0 }, windup = new[] { 0.95f, 0.35f, 0 }, ability = new[] { "SCREAM", "PULSE", "" } },
            new CreatureSpec { kind = Creature.Brute, name = "BRUTE", line = "Doors are a suggestion.", weakness = "Loud, wide, and slow to turn.", strikeDamage = 50, strikeEvery = 1.25f, strikeReach = 0.42f, hearing = 0.85f, stagger = 0.4f, tough = 340, poise = 85, interrupt = 30, breaks = 50, weakTakes = 2.6f, severs = false, takes = new[] { 0.4f, 0.5f, 0.35f, 0.6f, 0.7f, 0.5f, 0.6f, 2.2f }, cool = new[] { 6f, 13f, 18f }, windup = new[] { 0.75f, 0.85f, 0.5f }, ability = new[] { "SLAM", "CHARGE", "JAM DOOR" } },
            new CreatureSpec { kind = Creature.Spore, name = "SPORE", line = "Where it has been, nobody is safe.", weakness = "Slow. Fire burns what it grows.", strikeDamage = 28, strikeEvery = 1f, tough = 150, poise = 30, interrupt = 14, breaks = 38, takes = new[] { 0.6f, 0.9f, 0.7f, 1.9f, 0.7f, 2.4f, 0.8f, 1 }, cool = new[] { 11f, 15f, 16f }, windup = new[] { 0.6f, 0.4f, 0.8f }, ability = new[] { "SPORE CLOUD", "TAINT GROUND", "GROWTH" } },
            // met only by somebody who plays alone
            new CreatureSpec { kind = Creature.Warden, name = "THE WARDEN", line = "Still on duty.", weakness = "Keeps to its rounds. Can not bear light.", strikeDamage = 45, strikeEvery = 1.1f, strikeReach = 0.42f, hearing = 1.15f, stagger = 0.5f, tough = 420, poise = 80, interrupt = 28, breaks = 50, weakTakes = 2.4f, severs = false, takes = new[] { 0.45f, 0.55f, 0.6f, 0.9f, 0.7f, 0.5f, 0.7f, 1.8f }, cool = new[] { 7f, 9f, 0 }, windup = new[] { 0.8f, 0.75f, 0 }, ability = new[] { "SLAM", "POUNCE", "" } },
            new CreatureSpec { kind = Creature.Origin, name = "THE ORIGIN", line = "It has your hands.", weakness = "The cold.", strikeDamage = 40, strikeEvery = 1.4f, strikeReach = 0.6f, stagger = 1, tough = 1200, severs = false, cool = new[] { 5f, 0, 0 }, windup = new[] { 1.1f, 0, 0 }, ability = new[] { "REACH", "", "" } },
        };

        public static string UpgradeName(Upgrade u) => u switch { Upgrade.LongLimbs => "LONG LIMBS", Upgrade.OpenEars => "OPEN EARS", Upgrade.ThickHide => "THICK HIDE", Upgrade.Coiled => "COILED", Upgrade.WideThroat => "WIDE THROAT", Upgrade.Siege => "SIEGE", _ => "FERTILE" };
        public static string UpgradeLine(Upgrade u) => u switch { Upgrade.LongLimbs => "+7% speed and climbing. You are louder.", Upgrade.OpenEars => "Hear 40% further. Loud devices stun you longer.", Upgrade.ThickHide => "Half the stagger. 4% slower.", Upgrade.Coiled => "Leap 18% further. The wind-up can be seen.", Upgrade.WideThroat => "Scream reaches 35% further. Longer breath before it.", Upgrade.Siege => "Doors fall twice as fast. Charge recovers slower.", _ => "Clouds are 30% wider. They fade sooner." };
        /// <summary>The two that are on offer when a creature has earned its nth.</summary>
        public static (Upgrade, Upgrade) Offer(Creature c, int n)
        {
            if (n > 0) return (Upgrade.ThickHide, Upgrade.OpenEars);
            return (c == Creature.Stalker ? Upgrade.Coiled : c == Creature.Howler ? Upgrade.WideThroat : c == Creature.Brute ? Upgrade.Siege : Upgrade.Fertile, Upgrade.LongLimbs);
        }
    }

    /// <summary>What a lobby can change about a match.</summary>
    [Serializable]
    public sealed class MatchRules
    {
        public GameMode mode = GameMode.Outbreak; public string level = "site09";
        public float length = 570; public int tasks = 3; public int alphas = 1; public int rounds = 1;
        /// <summary>Multiplies how quickly infection takes hold.</summary>
        public float infectionSpeed = 1;
        public bool abilities = true, events = true, rescues = true, voiceNoise = false; /// <summary>Everybody who has to get out has a staff at the hip.</summary>
        public bool spells; /// <summary>The wands work. In hide and seek they never do.</summary>
        public bool magic = true; public bool fillWithBots = true; public int botSkill = 1;
        /// <summary>1 bit per creature: which may be chosen.</summary>
        public byte creatures = 0b11110;
        public int fill = MatchState.Players;

        public bool Allows(Creature c) => (creatures & 1 << (int)c) != 0;

        /// <summary>For one player, without anybody else and without a network.</summary>
        public bool Solo => mode >= GameMode.Story && mode <= GameMode.Refuge; public bool Seek => mode == GameMode.HideSeek;
        /// <summary>The same rules for one more round.</summary>
        public MatchRules Copy() { Wire w = Wire.Writer(64); Io(w); var r = new MatchRules(); r.Io(Wire.Reader(w.ToArray())); return r; }
        /// <summary>Which way hide and seek is played.</summary>
        public SeekKind seek;

        public static MatchRules For(SeekKind k) => new MatchRules { mode = GameMode.HideSeek, seek = k, level = "sector12", length = k == SeekKind.Double ? 270 : k == SeekKind.Classic ? 420 : 330, tasks = 0, alphas = k == SeekKind.Double ? 2 : 1, events = false, rescues = false };
        public static MatchRules For(GameMode m) => m switch
        {
            GameMode.HideSeek => For(SeekKind.Infection),
            GameMode.Hunt => new MatchRules { mode = m, length = 360, tasks = 0, alphas = 2 },
            GameMode.Blackout => new MatchRules { mode = m, length = 540, tasks = 2 },
            GameMode.Training => new MatchRules { mode = m, level = "training", length = 3600, tasks = 0, alphas = 0, events = false, fillWithBots = false },
            GameMode.Story or GameMode.Expedition or GameMode.LastStand or GameMode.Refuge => new MatchRules { mode = m, length = 600, tasks = 0, alphas = 0, events = false, fillWithBots = false, rescues = true },
            _ => new MatchRules(),
        };

        public void Io(Wire w)
        {
            byte m = (byte)mode; w.Byte(ref m); mode = (GameMode)m; w.Text(ref level, 24); w.Time(ref length); w.Small(ref tasks); w.Small(ref alphas); w.Small(ref rounds); w.Fine(ref infectionSpeed, 0, 4);
            byte f = (byte)((abilities ? 1 : 0) | (events ? 2 : 0) | (rescues ? 4 : 0) | (voiceNoise ? 8 : 0) | (fillWithBots ? 16 : 0) | (spells ? 32 : 0) | (magic ? 64 : 0)); w.Byte(ref f); if (!w.writing) { abilities = (f & 1) != 0; events = (f & 2) != 0; rescues = (f & 4) != 0; voiceNoise = (f & 8) != 0; fillWithBots = (f & 16) != 0; spells = (f & 32) != 0; magic = (f & 64) != 0; }
            w.Small(ref botSkill); w.Byte(ref creatures); w.Small(ref fill); byte k = (byte)seek; w.Byte(ref k); seek = (SeekKind)k; Clean();
        }
        /// <summary>Whatever a lobby sends, a match must be able to run on it.</summary>
        public void Clean()
        {
            if (mode > GameMode.HideSeek) mode = GameMode.Outbreak; if (seek > SeekKind.Secret) seek = 0; if (mode > GameMode.Blackout) spells = false; if (Seek) { level = "sector12"; tasks = 0; events = rescues = false; alphas = seek == SeekKind.Double ? 2 : 1; } else if (level == "sector12") level = "site09"; bool alone = Solo || mode == GameMode.Training; length = mode == GameMode.Training ? 3600 : Mathx.Clamp(length, 180, 900); tasks = Mathx.Clamp(tasks, 0, MatchState.MaxTasks - 1); if (tasks == 0 && mode != GameMode.Hunt && !alone && !Seek) tasks = 1;
            alphas = Mathx.Clamp(alphas, alone ? 0 : 1, 3); rounds = Mathx.Clamp(rounds, 1, 5); infectionSpeed = Mathx.Clamp(infectionSpeed, 0.25f, 3); botSkill = Mathx.Clamp(botSkill, 0, 2); fill = Mathx.Clamp(fill, 2, MatchState.Players); if ((creatures & 0b11110) == 0) creatures = 0b11110;
        }
    }

    /// <summary>
    /// Who is the first infected. The longest wait goes first, chance only decides between equals, and nobody waits longer than there are players in
    /// the lobby. Everyone can see the queue.
    /// </summary>
    public sealed class AlphaQueue
    {
        public sealed class Entry { public string id; public int wait; public bool declines; public int seen; }
        readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>(); int matches;
        public Entry Of(string id) { if (!entries.TryGetValue(id, out Entry e)) entries[id] = e = new Entry { id = id }; return e; }
        public void Decline(string id, bool no) => Of(id).declines = no;

        /// <summary>The most matches this player can still have to wait: everyone who is ahead goes first.</summary>
        public int LongestWait(string id, IReadOnlyList<string> present)
        {
            Entry me = Of(id); int n = 0; foreach (string p in present) if (p != id) { Entry e = Of(p); if (!e.declines && e.wait >= me.wait) n++; }
            return n;
        }

        /// <summary>Who takes turns. When few people play, some of the bots stand in line with them; otherwise one who plays alone would be the infected every time.</summary>
        public static List<string> Line(IReadOnlyList<string> people, int bots, int alphas) { var l = new List<string>(people); for (int i = 0; i < bots && l.Count < 4 * alphas; i++) l.Add("bot " + (i + 1)); return l; }
        public List<string> Pick(IReadOnlyList<string> present, int count, uint seed)
        {
            var r = new Rng(seed ^ 0xA17Fu); var order = new List<(string id, float rank)>(); matches++;
            bool all = true; foreach (string p in present) if (!Of(p).declines) all = false;                    // if nobody wants to, everybody takes a turn
            foreach (string p in present) { Entry e = Of(p); e.seen = matches; order.Add((p, (e.declines && !all ? -1000 : e.wait) + r.Value() * 0.9f)); }
            order.Sort((a, b) => b.rank.CompareTo(a.rank)); var chosen = new List<string>(); for (int i = 0; i < Math.Min(count, order.Count); i++) chosen.Add(order[i].id);
            foreach (string p in present) { Entry e = Of(p); if (chosen.Contains(p)) e.wait = 0; else if (!e.declines) e.wait++; }
            return chosen;
        }
        public void Io(Wire w)
        {
            int n = entries.Count; w.Count(ref n); if (n > 64) { w.Fail(); return; } if (w.writing) { foreach (Entry e in entries.Values) One(w, e); return; }
            entries.Clear(); for (int i = 0; i < n && !w.Bad; i++) { var e = new Entry(); One(w, e); entries[e.id ?? ""] = e; }
        }
        static void One(Wire w, Entry e) { w.Text(ref e.id, 40); w.Small(ref e.wait); w.Bool(ref e.declines); }
    }
}
