using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    public enum Route : byte { Maintenance, Laboratory, Containment }
    public enum Assignment : byte { Samples, Power, Files, Organism, Rescue, Sensors, Prototype }
    public enum Bonus : byte { Unseen, Quick, Unhurt, Cache }
    [Flags] public enum Modifier : byte { None = 0, Blackout = 1, Failure = 2, Silent = 4, Low = 8, Rapid = 16, Unknown = 32 }

    /// <summary>A part of the site that an expedition can lead through.</summary>
    public sealed class Sector
    {
        public string name, level; public string[] rooms, starts, exits, power; public Creature[] kinds;
        public static readonly Sector[][] Routes =
        {
            new[]
            {
                new Sector { name = "TUNNEL NET", level = "site09", rooms = new[] { "T_HUB", "T_W", "T_E", "T_N", "T_S", "T_WN", "T_NW", "T_SW", "T_SE", "T_SEN", "T_CELL", "T_GEN" }, starts = new[] { "T_HUB", "T_CELL" }, exits = new[] { "T_GEN", "T_CELL", "T_HUB" }, power = new[] { "gen_hub_crank", "gen_sub_crank" }, kinds = new[] { Creature.Brute, Creature.Stalker, Creature.Howler } },
                new Sector { name = "LOWER ROAD", level = "under", rooms = new[] { "STAIR", "WORKS", "MAIN", "CRAWLA", "PUMP", "CROSS", "SHAFT", "LOW", "LOWN", "CRAWLB", "STORE", "GATE", "CULVERT" }, starts = new[] { "STAIR" }, exits = new[] { "CULVERT", "GATE" }, power = new[] { "u_valve1", "u_valve2" }, kinds = new[] { Creature.Brute, Creature.Stalker, Creature.Howler } },
                new Sector { name = "REACTOR", level = "site09", rooms = new[] { "REACTOR", "TURB", "SEC", "NE1", "SE1", "C_E", "SUMP", "T_SEN", "T_E" }, starts = new[] { "C_E", "SE1" }, exits = new[] { "SEC", "NE1" }, power = new[] { "gen_turbine_crank", "breaker_c", "breaker_b" }, kinds = new[] { Creature.Howler, Creature.Stalker, Creature.Brute } },
            },
            new[]
            {
                new Sector { name = "RESEARCH WING", level = "site09", rooms = new[] { "SPINE", "LAB_A", "LAB_B", "LAB_C", "LAB_D", "WARD", "BREAK", "SW1", "SERVER", "C_W", "SWC", "NW1", "V2", "V3" }, starts = new[] { "C_W", "BREAK" }, exits = new[] { "SWC", "NW1", "SW1" }, power = new[] { "breaker_a", "breaker_d", "gen_server_crank" }, kinds = new[] { Creature.Stalker, Creature.Spore, Creature.Howler } },
                new Sector { name = "RELAY STATION", level = "relay", rooms = new[] { "LANDING", "HALL", "SORT", "SWITCH", "RELAY", "BOOTH", "UNDER", "DECK", "WAY", "BACK", "DUCT", "LIFT" }, starts = new[] { "LANDING" }, exits = new[] { "LIFT", "DECK" }, power = new[] { "r_power", "r_fan", "r_dish" }, kinds = new[] { Creature.Howler, Creature.Stalker } },
                new Sector { name = "WARD C", level = "ward", rooms = new[] { "CHAMBER", "ISO", "DUCT", "PROC", "WARD", "LINEN", "NURSE", "GALLERY", "THEATRE", "STAIRS", "CORR", "LOCK" }, starts = new[] { "CHAMBER" }, exits = new[] { "LOCK", "CORR" }, power = new[] { "w_power", "w_crank" }, kinds = new[] { Creature.Stalker, Creature.Spore, Creature.Howler } },
            },
            new[]
            {
                new Sector { name = "CELL BLOCK", level = "site09", rooms = new[] { "PRE", "NW1", "NE1", "CELLS", "CW1", "CE1", "CW2", "CE2", "CW3", "CE3", "OBS", "CTRL", "ST_NW", "ST_NE", "ALPHA", "T_CELL" }, starts = new[] { "PRE", "T_CELL" }, exits = new[] { "T_CELL", "NW1", "PRE" }, power = new[] { "gen_server_crank", "gen_stairs_crank", "breaker_b" }, kinds = new[] { Creature.Brute, Creature.Stalker, Creature.Howler, Creature.Spore } },
                new Sector { name = "THE GARDEN", level = "bloom", rooms = new[] { "LOCK", "POT", "BED", "PIPES", "ROOTS", "GLASS", "PRESS", "WASH", "STEPS" }, starts = new[] { "LOCK" }, exits = new[] { "STEPS", "WASH" }, power = new[] { "b_rain", "b_crank" }, kinds = new[] { Creature.Spore, Creature.Stalker, Creature.Howler } },
                new Sector { name = "RESIDENTIAL", level = "quarters", rooms = new[] { "HEAD", "STREET", "POST", "FLAT1", "FLAT2", "SICK", "WING", "CANTEEN", "KITCHEN", "LAUNDRY", "SITE", "SQUARE", "GATE" }, starts = new[] { "HEAD" }, exits = new[] { "GATE", "SQUARE" }, power = new[] { "q_lever", "q_jack", "q_crank" }, kinds = new[] { Creature.Stalker, Creature.Brute, Creature.Howler, Creature.Spore } },
            },
        };
        public static string RouteName(Route r) => r switch { Route.Maintenance => "MAINTENANCE ROUTE", Route.Laboratory => "LABORATORY ROUTE", _ => "CONTAINMENT ROUTE" };
        public static string RouteLine(Route r) => r switch { Route.Maintenance => "Tunnels and machines. Wide ways, long echoes, large things.", Route.Laboratory => "Rooms full of glass. Quiet, close, and something in the ceiling.", _ => "Cells, gardens and flats. Everything that was ever locked up." };
    }

    /// <summary>
    /// An expedition: which way, how deep, what to do there, and what is at stake. Everything about a depth follows from the seed, so the same
    /// contract always leads to the same place.
    /// </summary>
    public sealed class Contract
    {
        public Route route; public byte depth = 1, difficulty = 1, finished; public Modifier modifiers; public uint seed = 1; public float health = 100, infection, time; public int xp; public ushort caught; public readonly int[] haul = new int[6]; public readonly List<(ItemKind kind, byte charge)> kit = new List<(ItemKind, byte)>();
        Rng Dice(int salt) => new Rng(seed * 2654435761u + (uint)(depth * 7919 + salt * 104729) + 1);

        /// <summary>The first three depths are the three parts of the route, in an order of their own. Below that it can be anywhere.</summary>
        public Sector Where { get { Sector[] all = Sector.Routes[(int)route % 3]; var r = new Rng(seed * 31 + 7); int first = r.Range(0, 3), way = r.Chance(0.5f) ? 1 : 2; if (depth <= 3) return all[(first + (depth - 1) * way) % 3]; Rng d = Dice(1); return Sector.Routes[d.Range(0, 3)][d.Range(0, 3)]; } }
        /// <summary>What has to be done there, one after the other. Never the same twice in a row.</summary>
        public Assignment[] Tasks { get { int n = depth >= 6 ? 3 : depth >= 3 ? 2 : 1; var l = new List<Assignment>(); var r = new Rng(seed * 131 + 3); int at = r.Range(0, 7), step = r.Chance(0.5f) ? 2 : 3; for (int i = 0; i < n; i++) l.Add((Assignment)((at + (depth - 1) * step + i * 3) % 7)); return l.ToArray(); } }
        /// <summary>Whether something stands behind glass here that may be left alone, and whether they come from two sides.</summary>
        public bool Meets => Dice(5).Chance(0.6f); public bool Pincers => depth >= 2 && Dice(6).Chance(0.3f + 0.05f * Math.Min(6, (int)depth));
        public Bonus Extra => (Bonus)Dice(3).Range(0, 4); public bool Has(Modifier m) => (modifiers & m) != 0;
        /// <summary>How much more it is worth: deeper, harder, and with everything that has been made worse.</summary>
        public float Factor => (1 + 0.15f * (depth - 1)) * (1 + 0.15f * SoloSave.CountBits((uint)modifiers)) * Hardness.Of((Difficulty)difficulty).xp;
        public int Worth => (int)((140 + 40 * Tasks.Length) * Factor);
        public Contract Deeper() { var c = new Contract { route = route, depth = (byte)Math.Min(99, depth + 1), difficulty = difficulty, finished = finished, modifiers = modifiers, seed = seed, health = health, infection = infection, time = time, xp = xp, caught = caught }; Array.Copy(haul, c.haul, 6); c.kit.AddRange(kit); return c; }
        /// <summary>Everything that was carried up goes into the store. share: how much of it.</summary>
        public void Bank(SoloSave s, float share) { for (int i = 0; i < 6; i++) { s.materials[i] = Math.Min(99, s.materials[i] + (int)Math.Ceiling(haul[i] * share)); haul[i] = 0; } s.xp += (int)(xp * share); xp = 0; }

        public void Io(Wire w)
        {
            byte r = (byte)route, m = (byte)modifiers; w.Byte(ref r); w.Byte(ref m); route = (Route)(r % 3); modifiers = (Modifier)(m & 63); w.Byte(ref depth); w.Byte(ref difficulty); w.Byte(ref finished); w.UInt(ref seed); w.Float(ref health); w.Float(ref infection); w.Float(ref time); w.Int(ref xp); w.UShort(ref caught); for (int i = 0; i < 6; i++) w.Int(ref haul[i]);
            int n = kit.Count; w.Small(ref n); if (n < 0 || n > 24) { w.Fail(); return; } var l = new List<(ItemKind, byte)>(kit); kit.Clear(); for (int i = 0; i < n; i++) { byte k = i < l.Count ? (byte)l[i].Item1 : (byte)0, c = i < l.Count ? l[i].Item2 : (byte)0; w.Byte(ref k); w.Byte(ref c); kit.Add(((ItemKind)k, c)); }
        }

        public static string Name(Assignment a) => a switch { Assignment.Samples => "RECOVER SAMPLES", Assignment.Power => "RESTORE POWER", Assignment.Files => "FIND THE FILES", Assignment.Organism => "REMOVE AN ORGANISM", Assignment.Rescue => "BRING SOMEBODY BACK", Assignment.Sensors => "SET THE SENSORS", _ => "RECOVER THE PROTOTYPE" };
        public static string Name(Bonus b) => b switch { Bonus.Unseen => "NEVER HUNTED", Bonus.Quick => "IN GOOD TIME", Bonus.Unhurt => "WITHOUT A SCRATCH", _ => "THE LOCKED CASE" };
        public static string Line(Bonus b) => b switch { Bonus.Unseen => "Nothing comes after you on this depth.", Bonus.Quick => "Be out within six minutes.", Bonus.Unhurt => "Do not lose any health.", _ => "Somewhere off the way lies a case of supplies." };
        public static readonly (Modifier m, string name, string line)[] Mods =
        {
            (Modifier.Blackout, "BLACKOUT", "No light but what you carry."), (Modifier.Failure, "CONTAINMENT FAILURE", "Two more of them."), (Modifier.Silent, "SILENT HUNT", "They hear far better, and the building no longer covers you."), (Modifier.Low, "LOW SUPPLIES", "Almost nothing lies about."), (Modifier.Rapid, "RAPID INFECTION", "The air itself takes hold, slowly, all the time."), (Modifier.Unknown, "UNKNOWN ORGANISM", "One of them is not in the archive."),
        };
    }
}
