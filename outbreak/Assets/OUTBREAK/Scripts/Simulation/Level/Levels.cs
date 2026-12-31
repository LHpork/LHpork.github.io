using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>The places one can go. A new map is one more line here.</summary>
    public static class Levels
    {
        static readonly Dictionary<string, Func<LevelDef>> makers = new Dictionary<string, Func<LevelDef>>
        {
            ["site09"] = Site09.Build, ["lobby"] = HoldingArea.Build, ["training"] = TrainingBlock.Build,
            ["sector12"] = Sector12.Build,
            // where one plays alone
            ["ward"] = MedicalWard.Build, ["under"] = Under.Build, ["relay"] = RelayWing.Build, ["bloom"] = GardenBlock.Build, ["quarters"] = Quarters.Build, ["core"] = CoreShaft.Build,
        };
        static readonly Dictionary<string, LevelDef> made = new Dictionary<string, LevelDef>();

        public static IEnumerable<string> Ids => makers.Keys;
        public static LevelDef Get(string id)
        {
            if (!made.TryGetValue(id, out LevelDef l)) made[id] = l = makers.TryGetValue(id, out var f) ? f() : throw new ArgumentException("No level called " + id);
            return l;
        }
    }
}
