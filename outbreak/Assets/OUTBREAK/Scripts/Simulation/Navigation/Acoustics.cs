using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// How sound finds its way: from room to room through openings, muffled by whatever is shut. Used for what creatures hear and for how
    /// voices and noises sound to the players, so both always agree.
    /// </summary>
    public sealed class Acoustics
    {
        readonly LevelDef level; readonly CollisionWorld world; readonly List<int>[] doorsOf;
        readonly float[] cost; readonly bool[] done;
        /// <summary>0 = open, 1 = shut. Asked for every door on the way.</summary>
        public Func<int, float> shut = _ => 0;
        public const float ClosedDoor = 7, ThroughWall = 9;

        public Acoustics(LevelDef level, CollisionWorld world)
        {
            this.level = level; this.world = world; doorsOf = new List<int>[level.rooms.Count]; for (int i = 0; i < doorsOf.Length; i++) doorsOf[i] = new List<int>();
            foreach (Portal p in level.portals) { doorsOf[p.a].Add(p.id); doorsOf[p.b].Add(p.id); } cost = new float[level.portals.Count]; done = new bool[level.portals.Count];
        }

        float Toll(Portal p) => p.device >= 0 ? shut(p.device) * ClosedDoor : 0;

        /// <summary>How far away it sounds, in metres. via: the opening it seems to come from, if it is not in the same room.</summary>
        public float Distance(Vec3 source, Vec3 ear, float limit, out Vec3 via)
        {
            via = source; float straight = Vec3.Distance(source, ear); if (straight > limit) return float.PositiveInfinity;
            Room a = level.RoomAt(source), b = level.RoomAt(ear); if (a == null || b == null || a == b) return straight;
            float best = straight + Math.Min(4, 1 + world.Obstruction(source, ear) * 2) * ThroughWall * 0.5f; int bestDoor = -1;
            for (int i = 0; i < cost.Length; i++) { cost[i] = float.PositiveInfinity; done[i] = false; }
            foreach (int i in doorsOf[a.id]) { Portal p = level.portals[i]; cost[i] = Vec3.Distance(source, p.center) + Toll(p); }
            while (true)
            {
                int i = -1; float c = Math.Min(limit, best); for (int k = 0; k < cost.Length; k++) if (!done[k] && cost[k] < c) { c = cost[k]; i = k; }
                if (i < 0) break; done[i] = true; Portal p = level.portals[i];
                if (p.a == b.id || p.b == b.id) { float d = c + Vec3.Distance(p.center, ear); if (d < best) { best = d; bestDoor = i; } }
                for (int side = 0; side < 2; side++) foreach (int j in doorsOf[side == 0 ? p.a : p.b]) if (!done[j]) { Portal q = level.portals[j]; float d = c + Vec3.Distance(p.center, q.center) + Toll(q); if (d < cost[j]) cost[j] = d; }
            }
            if (bestDoor >= 0) via = level.portals[bestDoor].center;
            return best;
        }
        public float Distance(Vec3 source, Vec3 ear, float limit = 80) => Distance(source, ear, limit, out _);
    }
}
