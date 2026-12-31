using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    public enum Zone : byte { Security, Labs, Containment, Tunnels, Reactor, Extraction, Lobby, Training }

    /// <summary>How a room is dressed. The art tools build walls, trims, pipes and dirt from this.</summary>
    public enum RoomStyle : byte { Intake, Office, Corridor, Lab, Cold, Overgrown, Containment, Cell, Tunnel, Duct, Reactor, Industrial, Freight, Gym, Ward, Relay, Garden, Quarters, Core }

    public enum LightKind : byte { Tube, Spot, Lamp, Emergency, Beacon, Bio, Screen, Sky }
    /// <summary>What feeds a light: the mains of its zone, the emergency batteries (only while the mains are off), or nothing that can fail.</summary>
    public enum Circuit : byte { Mains, Emergency, Always }

    public enum DeviceKind : byte
    {
        Door, Shutter, BlastDoor, Pane, VentCover, Cabinet,
        Lever, Valve, Button, Crank, HoldPad, CardReader, Socket, Breaker, Terminal,
        GrowthNode, Platform
    }

    public enum ItemKind : byte
    {
        None,
        // objective pieces
        FuelCell, SampleA, SampleB, SampleC, KeycardAmber, KeycardTeal, Gear, Pump, Board, ChemRed, ChemGreen, ChemBlue,
        // survivor equipment
        Decoy, Flare, Stabiliser, MotionDetector, Lockdown, Distraction, Medkit,
        // things lying about, to throw
        Bottle, Can, Wrench, Mug, Box,
        // collectibles
        Note,
        // only for one player: a recording, a jar, a drawing, somebody's belongings, what things are made of, and what the story turns on
        Recorder, Specimen, Design, Keepsake, MatParts, MatBio, MatMeds, MatMetal, MatChem, MatCells, Serum, Module, Charge, Flower,
        // to fight with, and what goes with it
        Baton, FlareGun, BoltGun, Disperser, Pulser, Pipe, Axe, Shells, Bolts, CartDaze, CartSlow, CartClean, CartBlind, Cell,
        // what stands about and is pushed, never picked up
        Trolley, Crate, Basket, Partition,
        // what a wizard holds
        Staff
    }

    [Serializable]
    public struct Box
    {
        public Vec3 min, max;
        public Box(Vec3 min, Vec3 max) { this.min = min; this.max = max; }
        public Vec3 Center => (min + max) * 0.5f;
        public Vec3 Size => max - min;
        public bool Contains(Vec3 p, float slack = 0) => p.x > min.x - slack && p.x < max.x + slack && p.y > min.y - slack && p.y < max.y + slack && p.z > min.z - slack && p.z < max.z + slack;
        public Vec3 Clamp(Vec3 p) => new Vec3(Mathx.Clamp(p.x, min.x, max.x), Mathx.Clamp(p.y, min.y, max.y), Mathx.Clamp(p.z, min.z, max.z));
    }

    public sealed class Room
    {
        public int id; public string name, title; public Zone zone; public RoomStyle style; public Box box;
        public SurfaceType floor, walls;
        /// <summary>Holes through the walls, floor and ceiling.</summary>
        public readonly List<Hole> holes = new List<Hole>();
        /// <summary>0 = dry and dead, 1 = a cathedral. For the reverb.</summary>
        public float echo = 0.3f;
        public bool secret;
        public bool Contains(Vec3 p) => box.Contains(p, 0.15f);
    }

    public enum Side : byte { West, East, South, North, Floor, Ceiling }
    public sealed class Hole { public Side side; public Box box; public int other = -1; public int device = -1; }

    /// <summary>A way from one room into another.</summary>
    public sealed class Portal { public int id, a, b, device = -1; public Vec3 center; public Vec3 size; public bool vertical; }

    public sealed class DeviceDef
    {
        public int id, room = -1, room2 = -1; public DeviceKind kind; public string name;
        public Vec3 position; public float yaw; public Vec3 half;
        /// <summary>For doors: how it moves from shut to open.</summary>
        public Vec3 travel;
        /// <summary>Which machine it is part of (a generator's socket and crank share one).</summary>
        public int group = -1;
        public ItemKind accepts;
        public bool lockable, startsOpen, breakable, seeThrough;
        public string label; /// <summary>What it looks and sounds like, if its kind does not say it all: a curtain, a cupboard, the lid of a drum.</summary>
        public string look = "";
        public Vec3 Facing => Vec3.FromYaw(yaw);
    }

    public sealed class PropDef { public string type; public Vec3 position; public float yaw; public float pitch, roll; public Vec3 scale = Vec3.One; public int room = -1; public int seed; }
    public sealed class LightDef { public LightKind kind; public Circuit circuit; public Vec3 position, direction; public float yaw; public float length; public Vec3 color; public float power, range; public int room; public float flicker; }
    public sealed class DecalDef { public string type; public Vec3 position; public Vec3 normal; public float yaw; public float width, height; public string text; public int room; }

    public enum SpotKind : byte { Survivor, Alpha, Item, Equipment, Hide, Note, Patrol, Vantage, Spectate }
    public sealed class Spot { public SpotKind kind; public Vec3 position; public float yaw; public int room; public string tag; }

    /// <summary>What one does with a hiding place: climb in and shut it, crawl under, stand behind, lie on top, or find it first.</summary>
    public enum NookKind : byte { Inside, Under, Behind, Above, Secret }
    /// <summary>Somewhere to hide. position: where the head is; from: where one stands before one goes in; device: what shuts it, or -1.</summary>
    public sealed class Nook { public int id, room, device = -1; public NookKind kind; public string name; public Vec3 position, from; public float yaw; /// <summary>0 = the first place anybody looks, 2 = hardly anybody does.</summary>
        public int hard; /// <summary>How far from the middle one is still in it.</summary>
        public float size = 0.75f; }

    /// <summary>A place where the survivors can leave.</summary>
    public sealed class ExtractionDef { public string name; public int lever, door; public Box inside; public Vec3 call; public int room; }

    /// <summary>Everything that makes up a place: rooms, solids, machines, lights, and where things can happen.</summary>
    public sealed class LevelDef
    {
        public string id, title;
        public readonly List<Room> rooms = new List<Room>();
        public readonly List<Portal> portals = new List<Portal>();
        public readonly List<DeviceDef> devices = new List<DeviceDef>();
        public readonly List<PropDef> props = new List<PropDef>();
        public readonly List<LightDef> lights = new List<LightDef>();
        public readonly List<DecalDef> decals = new List<DecalDef>();
        public readonly List<Spot> spots = new List<Spot>();
        public readonly List<ExtractionDef> extractions = new List<ExtractionDef>(); public readonly List<Nook> nooks = new List<Nook>();
        public readonly List<WaterVolume> water = new List<WaterVolume>(); /// <summary>How far the water, and what floats on it, rises in a flood.</summary>
        public float rise = 1.75f;
        /// <summary>The shapes that make up the level, before any device moves. A fresh CollisionWorld is filled from here.</summary>
        public readonly List<Solid> solids = new List<Solid>();
        public Box bounds;

        public Room RoomAt(Vec3 p)
        {
            Room best = null; float size = float.MaxValue;
            for (int i = 0; i < rooms.Count; i++)
                if (rooms[i].Contains(p)) { Vec3 s = rooms[i].box.Size; float v = s.x * s.y * s.z; if (v < size) { size = v; best = rooms[i]; } }
            return best;
        }
        public Room Find(string name) { foreach (Room r in rooms) if (r.name == name) return r; throw new ArgumentException("No room " + name); }
        public DeviceDef Device(string name) { foreach (DeviceDef d in devices) if (d.name == name) return d; return null; }
        public IEnumerable<DeviceDef> Group(int group) { foreach (DeviceDef d in devices) if (d.group == group) yield return d; }
        public List<Spot> Spots(SpotKind k) => spots.FindAll(s => s.kind == k);
        public List<Spot> Spots(SpotKind k, string tag) => spots.FindAll(s => s.kind == k && s.tag == tag);

        public CollisionWorld BuildWorld(out Solid[] deviceSolids)
        {
            var w = new CollisionWorld { killY = bounds.min.y - 12 }; deviceSolids = new Solid[devices.Count];
            foreach (Solid s in solids)
            {
                var c = new Solid { capsule = s.capsule, center = s.center, half = s.half, rot = s.rot, radius = s.radius, surface = s.surface, flags = s.flags, device = s.device, role = s.role, room = s.room };
                Vec3 lo = Vec3.Zero, hi = Vec3.Zero;
                if (s.device >= 0) { Vec3 t = devices[s.device].travel; lo = Vec3.Min(Vec3.Zero, t); hi = Vec3.Max(Vec3.Zero, t); deviceSolids[s.device] = c; }
                w.Add(c, lo, hi);
            }
            foreach (WaterVolume v in water) w.water.Add(new WaterVolume { min = v.min, max = v.max, level = v.level });
            return w;
        }
        public CollisionWorld BuildWorld() => BuildWorld(out _);
    }
}
