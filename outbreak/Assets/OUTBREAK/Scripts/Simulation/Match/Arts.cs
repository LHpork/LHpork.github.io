using System;

namespace Outbreak.Simulation
{
    public enum Element : byte { Arcane, Fire, Frost, Storm, Void, Light }
    public enum MageRank : byte { Novice, Apprentice, Adept, Expert, Master, Grandmaster, Demigod, God }
    /// <summary>What can be cast with a wand, from the smallest to the greatest. Nobody has to wait for any of it: whoever can draw the sign can cast the spell.</summary>
    public enum Art : byte
    {
        ArcaneBolt, Ember, Push, MinorHeal, Fireball, FrostSpike, LightningStrike, MagicShield, ChainLightning, InfernoWave, IcePrison, Blink, MeteorStrike, GravityCrush, Thunderstorm, SoulDrain,
        Dragonfire, FrozenApocalypse, BlackHole, Resurrection, MeteorShower, ArcaneTornado, TimeStop, DivineProtection, SolarFlare, HeavensWrath, VoidCollapse, CelestialWings, Supernova, RealityBreak, DivineJudgment, PlanetaryDevastation, GodForm
    }
    /// <summary>What comes of two elements that meet on one body.</summary>
    public enum Reaction : byte { None, Shatter, Steam, Overload, Conduct, Firestorm, Eclipse }
    /// <summary>What holds a creature: ice, or time itself.</summary>
    public enum Bound : byte { None, Ice, Time }
    /// <summary>What lies on a mage for a while. Everybody sees it.</summary>
    [Flags] public enum Guise : byte { None, Shield = 1, Divine = 2, Wings = 4, God = 8, Phoenix = 16, /// <summary>The wand draws a sign; a finished one is held ready. Only to be seen by others.</summary>
        Draws = 32, Holds = 64 }

    /// <summary>The numbers of every spell of the wand, and how they grow. The host and every display work with the same ones.</summary>
    public sealed class ArtInfo
    {
        public Art art; public string name, line, icon; /// <summary>How great it is, from 1 to 250: the rank of a mage it belongs to. Its sign is as hard to draw. Nobody needs that level to cast it.</summary>
        public int level; public Element element; /// <summary>mana, seconds until it can be cast again, seconds the wand gathers before it.</summary>
        public float mana, cool, wind, power, reach, radius, lasts, impact; /// <summary>It does not stop at walls.</summary>
        public bool pierce; public uint first, second; /// <summary>It follows the wand as long as it lasts.</summary>
        public bool stream; /// <summary>It hurts nobody.</summary>
        public bool Kind => power <= 0;
        public const int Count = 33, Top = 250, MostUp = 5, Slots = 8;
        static ArtInfo A(Art a, string name, int level, Element e, float mana, float cool, float wind, float power, float reach, float radius, float lasts, float impact, uint first, uint second, string line, bool pierce = false, bool stream = false) => new ArtInfo { art = a, name = name, level = level, element = e, mana = mana, cool = cool, wind = wind, power = power, reach = reach, radius = radius, lasts = lasts, impact = impact, first = first, second = second, icon = "art" + (int)a, line = line, pierce = pierce, stream = stream };
        public static readonly ArtInfo[] All =
        {
            A(Art.ArcaneBolt, "ARCANE BOLT", 1, Element.Arcane, 6, 0.42f, 0.08f, 17, 22, 0.3f, 0, 9, 0x3C8CFF, 0xB4E6FF, "A small bolt that finds its way."),
            A(Art.Ember, "EMBER", 3, Element.Fire, 9, 0.9f, 0.14f, 20, 16, 0.6f, 0, 6, 0xFF6A1E, 0xFFD27A, "A spark that goes on burning."),
            A(Art.Push, "PUSH", 5, Element.Arcane, 12, 2.2f, 0.1f, 8, 5.5f, 1.6f, 0, 70, 0x62B6FF, 0xE2F6FF, "Throws back whatever stands before you."),
            A(Art.MinorHeal, "MINOR HEAL", 8, Element.Light, 24, 7, 0.45f, 0, 9, 0, 0, 0, 0x6CFF9A, 0xFFF3B0, "Mends you, or a friend you point at."),
            A(Art.Fireball, "FIREBALL", 11, Element.Fire, 24, 3, 0.35f, 46, 24, 2.4f, 0, 34, 0xFF5A14, 0xFFC860, "It bursts where it lands."),
            A(Art.FrostSpike, "FROST SPIKE", 15, Element.Frost, 18, 1.8f, 0.22f, 40, 24, 0.4f, 0, 22, 0x4FC4FF, 0xE8FBFF, "A splinter of winter. What it hits grows slow."),
            A(Art.LightningStrike, "LIGHTNING STRIKE", 19, Element.Storm, 28, 3.4f, 0.28f, 58, 20, 1, 0, 40, 0x8C7BFF, 0xF2EEFF, "It comes from above, and at once."),
            A(Art.MagicShield, "MAGIC SHIELD", 23, Element.Arcane, 34, 14, 0.3f, 0, 0, 0.9f, 14, 0, 0x52B4FF, 0xD8F4FF, "Takes the blows that were meant for you."),
            A(Art.ChainLightning, "CHAIN LIGHTNING", 26, Element.Storm, 40, 4.5f, 0.3f, 52, 20, 7, 0, 36, 0x7A86FF, 0xEAF0FF, "From one to the next, up to six of them."),
            A(Art.InfernoWave, "INFERNO WAVE", 32, Element.Fire, 48, 6, 0.4f, 66, 10, 2, 0.8f, 40, 0xFF4A0C, 0xFFB43C, "A wall of fire runs ahead of you."),
            A(Art.IcePrison, "ICE PRISON", 38, Element.Frost, 46, 9, 0.35f, 22, 20, 2.1f, 5, 0, 0x6AD8FF, 0xF4FEFF, "Shuts them in, as they stand."),
            A(Art.Blink, "BLINK", 45, Element.Void, 26, 5, 0.06f, 0, 8, 0.4f, 0, 0, 0xA05CFF, 0xF0D8FF, "Here, and then there."),
            A(Art.MeteorStrike, "METEOR STRIKE", 51, Element.Fire, 78, 11, 0.5f, 150, 26, 3.8f, 1.05f, 80, 0xFF5210, 0xFFD070, "A burning stone falls where you point."),
            A(Art.GravityCrush, "GRAVITY CRUSH", 57, Element.Void, 72, 10, 0.4f, 120, 22, 4.2f, 1.7f, 60, 0x7A3CFF, 0xE6C8FF, "Draws them into one place, and closes it."),
            A(Art.Thunderstorm, "THUNDERSTORM", 64, Element.Storm, 96, 18, 0.55f, 46, 22, 7.5f, 7, 34, 0x6E78FF, 0xF0F2FF, "It strikes again and again."),
            A(Art.SoulDrain, "SOUL DRAIN", 70, Element.Void, 64, 12, 0.3f, 15, 15, 0.5f, 2.6f, 3, 0xC81E5A, 0xFFB4CC, "What they lose is yours."),
            A(Art.Dragonfire, "DRAGONFIRE", 76, Element.Fire, 120, 16, 0.5f, 19, 12, 2.4f, 3.2f, 9, 0xFF4206, 0xFFE08A, "A stream that follows the wand.", false, true),
            A(Art.FrozenApocalypse, "FROZEN APOCALYPSE", 82, Element.Frost, 140, 24, 0.6f, 110, 0, 12, 5.5f, 20, 0x58CCFF, 0xFFFFFF, "Winter, as far as you can see.", true),
            A(Art.BlackHole, "BLACK HOLE", 88, Element.Void, 150, 26, 0.6f, 15, 22, 6.5f, 5.5f, 4, 0x8A32FF, 0xFFC27A, "Nothing comes back out."),
            A(Art.Resurrection, "RESURRECTION", 95, Element.Light, 160, 60, 1.1f, 0, 0, 9, 0, 0, 0xFFC850, 0xFFFBE0, "Raises the fallen. If nobody has fallen, it waits for you."),
            A(Art.MeteorShower, "METEOR SHOWER", 101, Element.Fire, 210, 34, 0.7f, 120, 26, 10, 6.5f, 70, 0xFF4C10, 0xFFD27A, "The sky comes down, piece by piece.", true),
            A(Art.ArcaneTornado, "ARCANE TORNADO", 113, Element.Arcane, 200, 30, 0.6f, 26, 18, 4.6f, 8.5f, 10, 0x4C7CFF, 0xC8F2FF, "It walks, and it looks for them."),
            A(Art.TimeStop, "TIME STOP", 126, Element.Void, 220, 50, 0.5f, 0, 0, 14, 6, 0, 0xB8C8FF, 0xFFFFFF, "Everything but you waits.", true),
            A(Art.DivineProtection, "DIVINE PROTECTION", 138, Element.Light, 200, 55, 0.4f, 0, 0, 7, 7, 0, 0xFFC23C, 0xFFF8D0, "For you and for whoever stands with you."),
            A(Art.SolarFlare, "SOLAR FLARE", 151, Element.Light, 260, 34, 0.8f, 380, 0, 15, 0, 120, 0xFFB01E, 0xFFFFE0, "For a moment you are the sun.", true),
            A(Art.HeavensWrath, "HEAVEN'S WRATH", 163, Element.Storm, 290, 42, 0.7f, 140, 26, 12, 5, 70, 0x9CA8FF, 0xFFFFFF, "Pillars of lightning.", true),
            A(Art.VoidCollapse, "VOID COLLAPSE", 176, Element.Void, 300, 46, 0.8f, 30, 24, 10, 4.2f, 8, 0x9A28FF, 0xFF7AE0, "A wound in the world. It heals around them.", true),
            A(Art.CelestialWings, "CELESTIAL WINGS", 188, Element.Light, 180, 40, 0.5f, 0, 0, 1, 22, 0, 0xBFE0FF, 0xFFF2C0, "Push the air, and it carries you."),
            A(Art.Supernova, "SUPERNOVA", 201, Element.Light, 380, 70, 1, 1000, 0, 22, 1, 200, 0xFF7AC8, 0xE0F4FF, "A star ends here.", true),
            A(Art.RealityBreak, "REALITY BREAK", 212, Element.Void, 400, 75, 0.9f, 105, 26, 14, 4, 50, 0xFF3CF0, 0x8CFFFF, "The world cracks, and something shines through.", true),
            A(Art.DivineJudgment, "DIVINE JUDGMENT", 224, Element.Light, 420, 80, 0.9f, 130, 30, 16, 4.5f, 40, 0xFFD24A, 0xFFFFF0, "Light out of the sky, one beam for each of them.", true),
            A(Art.PlanetaryDevastation, "PLANETARY DEVASTATION", 236, Element.Arcane, 480, 110, 1.2f, 1900, 30, 30, 2.8f, 260, 0xFF7A3C, 0xB8D8FF, "Look up.", true),
            A(Art.GodForm, "GOD FORM", 250, Element.Light, 300, 120, 1.2f, 0, 0, 1.2f, 30, 0, 0xFFE28A, 0xFFFFFF, "What you have become."),
        };
        public static ArtInfo Of(Art a) => All[Mathx.Clamp((int)a, 0, Count - 1)]; public static ArtInfo Of(int a) => All[Mathx.Clamp(a, 0, Count - 1)]; public Vec3 First => ThingShow.Rgb(first); public Vec3 Second => ThingShow.Rgb(second); public MageRank Rank => RankOf(level);

        // ---- how one grows

        public static readonly int[] RankAt = { 1, 11, 26, 51, 76, 101, 151, 201 }; public static readonly string[] RankNames = { "NOVICE", "APPRENTICE", "ADEPT", "EXPERT", "MASTER", "GRANDMASTER", "DEMIGOD", "GOD" };
        public static MageRank RankOf(int level) { int r = 0; while (r < 7 && level >= RankAt[r + 1]) r++; return (MageRank)r; }
        public static int Need(int level) => 50 + 3 * level;
        public static (int level, int into, int need) LevelOf(int xp) { int l = 1; xp = Math.Max(0, xp); while (l < Top && xp >= Need(l)) { xp -= Need(l); l++; } return (l, xp, Need(l)); }
        /// <summary>All the experience it takes to reach a level.</summary>
        public static int Total(int level) { int n = 0; for (int l = 1; l < level; l++) n += Need(l); return n; }

        /// <summary>What a mage simply has, from one rank to the next.</summary>
        public static readonly (string name, string line)[] Passives = { ("SPARK", "The wand answers you."), ("STEADY MIND", "Mana comes back a quarter faster."), ("SIPHON", "Whoever falls to a spell gives some of its mana back."), ("LONG ARM", "Every spell reaches further."), ("SECOND NATURE", "Spells come back sooner."), ("OVERFLOW", "A fifth more mana."), ("CELESTIAL BLOOD", "Blows hurt you less."), ("DIVINITY", "Every spell is stronger.") };
        /// <summary>Enough for any spell there is, even for a beginner; but then it takes a beginner long until there is as much again.</summary>
        public static float Mana(int level) => (500 + 0.4f * level) * (level >= 101 ? 1.2f : 1);
        public static float Regain(int level) => (4.5f + 0.07f * level) * (level >= 11 ? 1.25f : 1);

        /// <summary>One byte for each spell: how often it was made better (3 bits), and how well it is known from using it (3 bits).</summary>
        public static int Up(byte b) => Math.Min(MostUp, b & 7); public static int Known(byte b) => Math.Min(5, b >> 3 & 7); public static byte Skill(int up, int known) => (byte)(up | known << 3);
        /// <summary>The next step of a spell costs as many points as it is high. Every level gives one point.</summary>
        public static int Paid(int up) => up * (up + 1) / 2;
        /// <summary>Somebody says what they can do. Whatever can not be true at their level is taken out.</summary>
        public static void Clean(int level, byte[] skill) { int paid = 0; for (int i = 0; i < Count; i++) { int u = Up(skill[i]), k = Known(skill[i]); skill[i] = Skill(u, k); paid += Paid(u); } if (paid <= level - 1) return; for (int i = 0; i < Count; i++) skill[i] = Skill(0, Known(skill[i])); }

        int Over(int level) => Math.Max(0, level - this.level);
        public float Power(int level, byte skill) => power * (1 + 0.005f * Over(level) + 0.08f * Up(skill) + 0.03f * Known(skill)) * (level >= 201 ? 1.15f : 1);
        /// <summary>How much better it does what it does, for spells that hurt nobody.</summary>
        public float Worth(int level, byte skill) => 1 + 0.005f * Over(level) + 0.08f * Up(skill) + 0.03f * Known(skill);
        public float Wide(int level, byte skill) => radius * (1 + 0.0012f * Over(level) + 0.03f * Up(skill)); public float Far(int level, byte skill) => reach * (1 + 0.001f * Over(level)) * (level >= 51 ? 1.15f : 1);
        public float Wind(int level, byte skill) => wind * Math.Max(0.5f, 1 - 0.002f * Over(level) - 0.02f * Known(skill)); public float Rest(int level, byte skill) => cool * Math.Max(0.45f, 1 - 0.0008f * Over(level) - 0.04f * Up(skill)) * (level >= 76 ? 0.9f : 1);
        /// <summary>How fast it flies, if it flies.</summary>
        public float Speed => art == Art.ArcaneBolt ? 24 : art == Art.Ember ? 15 : art == Art.Fireball ? 17 : art == Art.FrostSpike ? 30 : 0; public float Flight(Vec3 from, Vec3 to) => Speed <= 0 ? 0 : 0.05f + Vec3.Distance(from, to) / Speed;

        /// <summary>Which spell and how steeply, in one number for the way.</summary>
        public static int Pack(Art a, float pitch) => (int)a * 900 + 450 + (int)Math.Round(Mathx.Clamp(pitch, -1.57f, 1.57f) * 280); public static Art Unpack(int v, out float pitch) { int a = Mathx.Clamp(v / 900, 0, Count - 1); pitch = (v - a * 900 - 450) / 280f; return (Art)a; }

        // ---- who can not bear what

        static readonly float[][] Weak =
        {   //            arcane  fire  frost  storm  void  light
            new[] { 1, 1, 1, 1, 1, 1f }, new[] { 1, 1.25f, 0.9f, 1.35f, 1.1f, 1.5f }, new[] { 1.5f, 1, 1.1f, 1, 0.9f, 1.1f }, new[] { 0.75f, 0.9f, 1.4f, 0.7f, 1.35f, 1 }, new[] { 0.9f, 1.7f, 1.3f, 0.7f, 0.9f, 1.2f }, new[] { 0.8f, 1, 1, 0.9f, 1, 1.6f }, new[] { 0.8f, 0.8f, 1.7f, 0.9f, 0.7f, 1.2f },
        };
        public static float Hurts(Creature c, Element e) => Weak[Math.Min((int)c, Weak.Length - 1)][(int)e];
        public static Harm HarmOf(Element e) => e == Element.Fire ? Harm.Fire : e == Element.Storm ? Harm.Shock : e == Element.Void ? Harm.Crush : e == Element.Frost ? Harm.Bolt : Harm.Pulse;
        public static string NameOf(Reaction r) => r switch { Reaction.Shatter => "SHATTER", Reaction.Steam => "STEAM BURST", Reaction.Overload => "OVERLOAD", Reaction.Conduct => "SUPERCONDUCT", Reaction.Firestorm => "FIRESTORM", Reaction.Eclipse => "ECLIPSE", _ => "" };
    }

    /// <summary>A spell that stays for a while. Everybody has the same list of them.</summary>
    public sealed class Weave
    {
        public int index; /// <summary>The spell + 1, 0 = nothing.</summary>
        public byte code; public int owner = -1, target = -1; public Vec3 position, way; public float radius, timer;
        [NonSerialized] public float beat, might, age; [NonSerialized] public readonly System.Collections.Generic.HashSet<int> met = new System.Collections.Generic.HashSet<int>();
        public bool On => code != 0; public Art Art => (Art)(code - 1);
        public void Io(Wire w) { w.Byte(ref code); if (code == 0) return; if (code > ArtInfo.Count) { code = 0; w.Fail(); return; } w.Small(ref owner); w.Small(ref target); w.Place(ref position); w.Direction(ref way); w.Unit(ref radius, 0, 48); w.Unit(ref timer, 0, 32); }
    }
}
