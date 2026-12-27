using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    public enum Branch : byte { Mobility, Survival, Equipment, Intelligence }
    public enum Skill : byte
    {
        Climb, Landing, Leap, Grip, Vault, Stamina,
        Resistance, Recovery, Awareness, Hands, Skin,
        Lures, Fire, Syringes, Detectors, Pockets,
        Sense, Scanner, Researcher, Hacker, Cartographer
    }

    /// <summary>One thing the body can learn to do better, in one to three steps.</summary>
    public sealed class SkillInfo
    {
        public Skill skill; public Branch branch; public string name, line; public int ranks; public Skill? needs;
        static SkillInfo S(Skill s, Branch b, string name, string line, int ranks, Skill? needs = null) => new SkillInfo { skill = s, branch = b, name = name, line = line, ranks = ranks, needs = needs };
        public static readonly SkillInfo[] All =
        {
            S(Skill.Climb, Branch.Mobility, "LONG PULL", "Climb 6% faster with every step.", 3), S(Skill.Leap, Branch.Mobility, "LONG LEAP", "Push off 4% harder with every step.", 3, Skill.Climb), S(Skill.Landing, Branch.Mobility, "SOFT LANDING", "Land and run 15% more quietly with every step.", 2), S(Skill.Grip, Branch.Mobility, "SURE GRIP", "Hands no longer slip off wet and slick things.", 1, Skill.Climb), S(Skill.Vault, Branch.Mobility, "QUICK HANDS", "Doors, valves and cranks move 20% faster with every step.", 2, Skill.Landing), S(Skill.Stamina, Branch.Mobility, "SECOND BREATH", "Being struck slows you half as long.", 1, Skill.Leap),
            S(Skill.Resistance, Branch.Survival, "RESISTANCE", "Infection takes hold 18% more slowly with every step.", 3), S(Skill.Recovery, Branch.Survival, "GET UP", "Once more per checkpoint you can get back up.", 1, Skill.Skin), S(Skill.Skin, Branch.Survival, "SCAR TISSUE", "Blows hurt 8% less with every step.", 2), S(Skill.Awareness, Branch.Survival, "NECK HAIR", "The wrist shows from which side something is coming.", 1, Skill.Resistance), S(Skill.Hands, Branch.Survival, "STEADY HANDS", "Bandages and syringes take a third less time.", 1, Skill.Resistance),
            S(Skill.Lures, Branch.Equipment, "LOUDER LURES", "Noise decoys last 30% longer with every step.", 2), S(Skill.Fire, Branch.Equipment, "LONG FIRE", "Flares burn 30% longer with every step.", 2), S(Skill.Syringes, Branch.Equipment, "FULL SYRINGE", "Every stabiliser has a second dose.", 1, Skill.Fire), S(Skill.Detectors, Branch.Equipment, "FINE TUNING", "Motion detectors reach 40% further.", 1, Skill.Lures), S(Skill.Pockets, Branch.Equipment, "MORE POCKETS", "One more place on the belt with every step.", 2),
            S(Skill.Sense, Branch.Intelligence, "TRAINED EYE", "The wrist shows how many supplies are left nearby.", 1), S(Skill.Scanner, Branch.Intelligence, "SCAVENGER", "One more of every material you take apart.", 1, Skill.Sense), S(Skill.Researcher, Branch.Intelligence, "RESEARCHER", "Watching creatures teaches you twice as fast.", 1), S(Skill.Hacker, Branch.Intelligence, "LOCKSMITH", "Keypads give away their first number.", 1, Skill.Researcher), S(Skill.Cartographer, Branch.Intelligence, "FLOOR PLANS", "The wrist tells when a hidden place is near.", 1, Skill.Sense),
        };
        public static SkillInfo Of(Skill s) => Array.Find(All, i => i.skill == s);
        /// <summary>Whether this can be learned now, with a point to spend.</summary>
        public static bool May(SoloSave p, Skill s) { SkillInfo i = Of(s); return p.Points > 0 && p.Rank(s) < i.ranks && (i.needs == null || p.Rank(i.needs.Value) > 0); }
        public static bool Learn(SoloSave p, Skill s) { if (!May(p, s)) return false; p.skills[(int)s]++; p.spent++; return true; }
    }

    /// <summary>What the infection has given the player. One at a time is ready; a stick pressed in sets it off.</summary>
    public enum SoloAbility : byte { Adrenaline, Echo, Awareness, Resistant, Rapid }

    public sealed class AbilityInfo
    {
        public SoloAbility ability; public string name, line, icon; public float seconds, cooldown; public int mission;
        public static readonly AbilityInfo[] All =
        {
            new AbilityInfo { ability = SoloAbility.Adrenaline, name = "ADRENALINE BURST", line = "Six seconds of speed. Then you breathe, and that can be heard.", icon = "run", seconds = 6, cooldown = 55, mission = 1 },
            new AbilityInfo { ability = SoloAbility.Echo, name = "ECHO", line = "Your voice comes from where you point, fourteen metres away.", icon = "sound", seconds = 1.5f, cooldown = 40, mission = 2 },
            new AbilityInfo { ability = SoloAbility.Awareness, name = "BIOLOGICAL AWARENESS", line = "For seven seconds you feel where they are, through every wall.", icon = "bio", seconds = 7, cooldown = 60, mission = 4 },
            new AbilityInfo { ability = SoloAbility.Resistant, name = "RESISTANT STATE", line = "Fourteen seconds in which nothing in the air can take hold.", icon = "spore", seconds = 14, cooldown = 70, mission = 6 },
            new AbilityInfo { ability = SoloAbility.Rapid, name = "RAPID RECOVERY", line = "The wounds close by themselves. The infection grows a little.", icon = "heart", seconds = 6, cooldown = 90, mission = 7 },
        };
        public static AbilityInfo Of(SoloAbility a) => All[(int)a];
    }

    /// <summary>What can be made out of what lies around.</summary>
    public sealed class Recipe
    {
        public ItemKind makes; public string line; public (Material what, int n)[] needs;
        public static readonly Recipe[] All =
        {
            new Recipe { makes = ItemKind.Decoy, line = "Beeps where you throw it. They go and look.", needs = new[] { (Material.Parts, 1), (Material.Metal, 1) } },
            new Recipe { makes = ItemKind.Flare, line = "Light, and fire against everything that grows.", needs = new[] { (Material.Chemicals, 1), (Material.Metal, 1) } },
            new Recipe { makes = ItemKind.Medkit, line = "Two bandages.", needs = new[] { (Material.Medical, 2) } },
            new Recipe { makes = ItemKind.Stabiliser, line = "Takes the infection back to nothing.", needs = new[] { (Material.Biological, 2), (Material.Medical, 1) } },
            new Recipe { makes = ItemKind.MotionDetector, line = "Shows what moves, through walls.", needs = new[] { (Material.Parts, 1), (Material.Cells, 1) } },
            new Recipe { makes = ItemKind.Lockdown, line = "Holds one door shut for a while.", needs = new[] { (Material.Metal, 1), (Material.Cells, 2) } },
            new Recipe { makes = ItemKind.Distraction, line = "A flash that stuns whatever looks at it.", needs = new[] { (Material.Chemicals, 1), (Material.Cells, 1) } },
        };
        public static int Index(ItemKind k) { for (int i = 0; i < All.Length; i++) if (All[i].makes == k) return i; return 31; }
        public bool Can(SoloSave p) { if (!p.Knows(makes)) return false; foreach ((Material what, int n) in needs) if (p.materials[(int)what] < n) return false; return true; }
        public void Pay(SoloSave p) { foreach ((Material what, int n) in needs) p.materials[(int)what] -= n; p.Count(SoloStat.Crafted); }
        public static string NameOf(Material m) => m switch { Material.Parts => "ELECTRONICS", Material.Biological => "TISSUE", Material.Medical => "MEDICAL", Material.Metal => "METAL", Material.Chemicals => "CHEMICALS", _ => "CELLS" };
        public static Material Of(ItemKind k) => (Material)((int)k - (int)ItemKind.MatParts); public static bool IsMaterial(ItemKind k) => k >= ItemKind.MatParts && k <= ItemKind.MatCells;
    }
}
