using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// The level as it stands at this moment: the same shapes for the host, for every client and for the creatures. Give it the state and doors,
    /// panes, rafts and the water move to where the state says they are.
    /// </summary>
    public sealed class MatchWorld
    {
        public readonly LevelDef level; public readonly CollisionWorld world; public readonly Solid[] panels; public readonly Acoustics acoustics; public readonly NavGraph nav;
        readonly float[] shown; readonly bool[] gone; readonly float[] waterLevel; float flooded;
        MatchState current;

        public MatchWorld(LevelDef level, NavGraph nav = null)
        {
            this.level = level; world = level.BuildWorld(out panels); this.nav = nav; acoustics = new Acoustics(level, world) { shut = Shut }; shown = new float[level.devices.Count]; gone = new bool[level.devices.Count];
            waterLevel = new float[world.water.Count]; for (int i = 0; i < waterLevel.Length; i++) waterLevel[i] = world.water[i].level;
        }

        static readonly Dictionary<string, NavGraph> graphs = new Dictionary<string, NavGraph>();
        /// <summary>The navigation graph of a level: a baked one if it has been given, or else worked out on the spot.</summary>
        public static NavGraph Graph(string level) { if (!graphs.TryGetValue(level, out NavGraph g)) graphs[level] = g = NavGraph.Build(Levels.Get(level)); return g; }
        public static void Provide(string level, NavGraph g) => graphs[level] = g;

        /// <summary>For sound: 1 = shut, 0 = open or gone.</summary>
        public float Shut(int device) { if (current == null || device >= current.devices.Length) return 0; DeviceNow d = current.devices[device]; DeviceDef def = level.devices[device]; if (d.Has(DeviceFlags.Broken)) return 0; return def.kind == DeviceKind.GrowthNode ? d.value * 0.5f : def.kind == DeviceKind.VentCover ? 0.3f : 1 - d.value; }

        public static bool Passage(DeviceKind k) => k <= DeviceKind.VentCover || k == DeviceKind.GrowthNode;
        public static bool Slides(DeviceKind k) => k == DeviceKind.Door || k == DeviceKind.Shutter || k == DeviceKind.BlastDoor || k == DeviceKind.Cabinet;

        /// <summary>Moves everything to where the state says it is.</summary>
        public void Follow(MatchState s, bool snap = false)
        {
            current = s;
            for (int i = 0; i < panels.Length && i < s.devices.Length; i++)
            {
                Solid p = panels[i]; if (p == null) continue; DeviceDef def = level.devices[i]; DeviceNow d = s.devices[i];
                bool off = d.Has(DeviceFlags.Broken) || def.kind == DeviceKind.GrowthNode && d.value < 0.35f; if (gone[i] != off || snap) { gone[i] = off; p.enabled = !off; }
                bool raft = def.kind == DeviceKind.Platform; float v = d.value; if (!snap && Math.Abs(v - shown[i]) < 1e-4f && !(raft && s.flood != flooded)) { p.frameMove = Vec3.Zero; continue; } shown[i] = v;
                if (def.kind == DeviceKind.GrowthNode) continue;
                Vec3 to = def.position + def.travel * v; if (raft) to.y += s.flood * FloodRise; Vec3 from = p.center; world.Move(p, to, p.rot); if (snap) p.frameMove = Vec3.Zero;
            }
            if (Math.Abs(s.flood - flooded) > 1e-3f || snap) { flooded = s.flood; for (int i = 0; i < waterLevel.Length; i++) world.water[i].level = waterLevel[i] + s.flood * FloodRise; }
        }
        public const float FloodRise = 1.75f;

        /// <summary>How well one is lit there: 0 = black, 1 = a bright room.</summary>
        public float Light(Vec3 p)
        {
            if (nav == null || current == null) return 1; int n = nav.Nearest(p, 2, 1.5f, 6); if (n < 0) return 0.3f; ref NavNode node = ref nav.nodes[n]; bool on = current.Powered(level.rooms[node.room].zone);
            float v = node.always + (on ? node.mains : node.emergency); foreach (Item i in current.items) if (i.kind == ItemKind.Flare && i.active && i.where != ItemWhere.Gone) { float d = Vec3.SqrDistance(i.position, p); if (d < 64) v += 1 - d / 64; }
            return Math.Min(1, v);
        }
    }
}
