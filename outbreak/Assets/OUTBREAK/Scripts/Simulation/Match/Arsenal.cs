using System;

namespace Outbreak.Simulation
{
    /// <summary>What something in the hand can do to a creature. The same numbers for everybody, and the only place where they stand.</summary>
    public sealed class Weapon
    {
        public ItemKind kind; public string name, use;
        /// <summary>Swung: what a full swing does, how hard it pushes, how far it reaches beyond the hand, how much it weighs.</summary>
        public Harm harm = Harm.Blunt; public float power, impact, length = 0.2f, weight = 0.4f; /// <summary>How many hard blows it lasts; 0 = for ever.</summary>
        public int lasts;
        /// <summary>Fired: what it is loaded with, how many go in, how long between two shots, how hard it kicks.</summary>
        public int ammo = -1, holds; public float every = 0.4f, kick; public bool Fires => holds > 0;
        /// <summary>Does not fit on the belt but hangs from the hip.</summary>
        public bool hip = true;

        static readonly Weapon[] all =
        {
            new Weapon { kind = ItemKind.Baton, name = "SHOCK BATON", use = "TRIGGER: CURRENT. THEN STRIKE", power = 13, impact = 15, length = 0.52f, weight = 0.9f, ammo = (int)Ammo.Cell },
            new Weapon { kind = ItemKind.FlareGun, name = "FLARE PISTOL", use = "ONE SHELL. IT LIGHTS WHAT IT HITS", power = 9, impact = 9, length = 0.2f, weight = 0.8f, ammo = (int)Ammo.Shell, holds = 1, every = 0.35f, kick = 0.7f },
            new Weapon { kind = ItemKind.BoltGun, name = "BOLT LAUNCHER", use = "FOR ANCHORS IN CONCRETE", power = 16, impact = 22, length = 0.42f, weight = 3.4f, ammo = (int)Ammo.Bolt, holds = 2, every = 0.7f, kick = 1 },
            new Weapon { kind = ItemKind.Disperser, name = "CHEMICAL DISPERSER", use = "SHORT RANGE. MIND THE LABEL", power = 8, impact = 8, length = 0.26f, weight = 1.3f, ammo = (int)Ammo.Daze, holds = 6, every = 0.8f, kick = 0.2f },
            new Weapon { kind = ItemKind.Pulser, name = "PULSE DEVICE", use = "NOTHING HERE EXPLAINS WHAT IT IS", power = 8, impact = 10, length = 0.2f, weight = 1.6f, ammo = (int)Ammo.Cell, holds = 3, every = 14, kick = 0.6f },
            new Weapon { kind = ItemKind.Pipe, name = "PIPE", use = "SWING IT", power = 21, impact = 21, length = 0.62f, weight = 1.7f, lasts = 26 },
            new Weapon { kind = ItemKind.Axe, name = "FIRE AXE", use = "SWING IT. IT CUTS", harm = Harm.Edge, power = 33, impact = 24, length = 0.6f, weight = 2.8f, lasts = 34 },
            new Weapon { kind = ItemKind.Staff, name = "ARCANE STAFF", use = "TRIGGER: CAST. SECOND BUTTON: ANOTHER SPELL", power = 9, impact = 16, length = 0.62f, weight = 1.3f, holds = 100, every = 0.2f, kick = 0.25f },
            new Weapon { kind = ItemKind.Wrench, name = "WRENCH", use = "SWING IT, OR THROW IT", power = 13, impact = 14, length = 0.26f, weight = 1, hip = false },
            new Weapon { kind = ItemKind.Bottle, name = "BOTTLE", use = "SWING IT, OR THROW IT", harm = Harm.Edge, power = 10, impact = 10, length = 0.24f, hip = false }, new Weapon { kind = ItemKind.Mug, name = "MUG", use = "THROW IT", power = 6, impact = 8, length = 0.1f, hip = false },
            new Weapon { kind = ItemKind.Pump, name = "PUMP", use = "", power = 16, impact = 18, length = 0.2f, weight = 3, hip = false }, new Weapon { kind = ItemKind.Gear, name = "GEAR", use = "", power = 11, impact = 13, length = 0.16f, weight = 1.6f, hip = false },
        };
        public static Weapon Of(ItemKind k) { foreach (Weapon w in all) if (w.kind == k) return w; return null; }
        /// <summary>Made or taken to fight with: it goes to the hip.</summary>
        public static bool Is(ItemKind k) => k >= ItemKind.Baton && k <= ItemKind.Axe || k == ItemKind.Staff; public static bool IsAmmo(ItemKind k) => k >= ItemKind.Shells && k <= ItemKind.Cell;
        public static Ammo AmmoOf(ItemKind k) => (Ammo)((int)k - (int)ItemKind.Shells); public static ItemKind ItemOf(Ammo a) => (ItemKind)((int)ItemKind.Shells + (int)a);
        /// <summary>How many of them can be carried, and how many lie in one box.</summary>
        public static int Most(Ammo a) => a == Ammo.Shell ? 8 : a == Ammo.Bolt ? 10 : 3; public static int InBox(Ammo a) => a == Ammo.Shell ? 2 : a == Ammo.Bolt ? 3 : 1;
        /// <summary>What goes into this one: of the four cartridges any.</summary>
        public bool Takes(Ammo a) => kind == ItemKind.Disperser ? a >= Ammo.Daze && a <= Ammo.Blind : (int)a == ammo;
        /// <summary>A disperser remembers what is in it: the upper bits of its charge say which cartridge, the lower how much is left.</summary>
        public static Ammo Loaded(byte charge) => (Ammo)((int)Ammo.Daze + (charge >> 5 & 3)); public static int Left(ItemKind k, byte charge) => k == ItemKind.Disperser ? charge & 31 : charge; public static byte Cartridge(Ammo a, int puffs) => (byte)((int)a - (int)Ammo.Daze << 5 | puffs);
        public static string NameOf(Ammo a) => a switch { Ammo.Shell => "FLARE SHELLS", Ammo.Bolt => "BOLTS", Ammo.Daze => "CARTRIDGE D: DAZE", Ammo.Slow => "CARTRIDGE S: SLOW", Ammo.Clean => "CARTRIDGE N: NEUTRALISER", Ammo.Blind => "CARTRIDGE B: BLIND", _ => "POWER CELL" };
        public static byte Fresh(ItemKind k) { Weapon w = Of(k); return k == ItemKind.Baton ? (byte)100 : k == ItemKind.Disperser ? Cartridge(Ammo.Daze, 4) : w == null ? (byte)1 : w.lasts > 0 ? (byte)w.lasts : (byte)Math.Max(1, w.holds); }
    }
    public enum Ammo : byte { Shell, Bolt, Daze, Slow, Clean, Blind, Cell }
}
