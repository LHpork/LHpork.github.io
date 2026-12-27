using System;

namespace Outbreak.Simulation
{
    /// <summary>Machines, growth and marks that the levels of the campaign are put together from.</summary>
    static class Kit
    {
        public static DeviceDef Screen(this LevelBuilder b, string name, string room, float x, float y, float z, float yaw, string label) { DeviceDef d = b.Device(DeviceKind.Terminal, name, room, x, y, z, yaw, Site09.ScreenSize); d.label = label; Vec3 f = d.Facing; b.Light(LightKind.Screen, room, x + f.x * 0.5f, y, z + f.z * 0.5f, LevelBuilder.Teal, 3, 3, Circuit.Always, 0, f, 0.8f, yaw); return d; }
        public static DeviceDef Reader(this LevelBuilder b, string name, string room, float x, float z, float yaw, ItemKind card, string label) { DeviceDef d = b.Device(DeviceKind.CardReader, name, room, x, 1.15f, z, yaw, Site09.ReaderSize); d.accepts = card; d.label = label; return d; }
        public static DeviceDef Lever(this LevelBuilder b, string name, string room, float x, float z, float yaw, string label, float y = 1.2f) { DeviceDef d = b.Device(DeviceKind.Lever, name, room, x, y, z, yaw, Site09.LeverSize); d.label = label; return d; }
        public static DeviceDef Valve(this LevelBuilder b, string name, string room, float x, float z, float yaw, string label, float y = 1.2f) { DeviceDef d = b.Device(DeviceKind.Valve, name, room, x, y, z, yaw, Site09.ValveSize); d.label = label; return d; }
        public static DeviceDef Crank(this LevelBuilder b, string name, string room, float x, float z, float yaw, string label, float y = 1.1f, int group = -1) { DeviceDef d = b.Device(DeviceKind.Crank, name, room, x, y, z, yaw, Site09.CrankSize, group); d.label = label; return d; }
        public static DeviceDef Button(this LevelBuilder b, string name, string room, float x, float z, float yaw, string label, float y = 1.2f) { DeviceDef d = b.Device(DeviceKind.Button, name, room, x, y, z, yaw, Site09.ButtonSize); d.label = label; return d; }
        public static DeviceDef Pad(this LevelBuilder b, string name, string room, float x, float z, float yaw, string label, float y = 1.2f) { DeviceDef d = b.Device(DeviceKind.HoldPad, name, room, x, y, z, yaw, Site09.PadSize); d.label = label; return d; }
        public static DeviceDef Socket(this LevelBuilder b, string name, string room, float x, float y, float z, float yaw, ItemKind takes, string label, int group = -1) { DeviceDef d = b.Device(DeviceKind.Socket, name, room, x, y, z, yaw, Site09.SocketSize, group); d.accepts = takes; d.label = label; return d; }
        /// <summary>A fuse box with a breaker in it, on a wall.</summary>
        public static DeviceDef Breaker(this LevelBuilder b, string name, string room, float x, float z, float yaw, string label) { b.Prop(room, "fusebox", x, z, yaw); Vec3 f = Vec3.FromYaw(yaw * Mathx.Deg); DeviceDef d = b.Device(DeviceKind.Breaker, name, room, x + f.x * 0.26f, 1.3f, z + f.z * 0.26f, yaw, new Vec3(0.12f, 0.2f, 0.08f)); d.label = label; return d; }
        /// <summary>A generator that wants a cell and a crank.</summary>
        public static void Generator(this LevelBuilder b, string name, string room, float x, float z, float yaw) { int g = b.NewGroup(); b.Prop(room, "generator", x, z, yaw); Quat q = Quat.FromYaw(yaw * Mathx.Deg); Vec3 s = q * new Vec3(-0.62f, 0, 0.6f), c = q * new Vec3(0.55f, 0, 0.64f); b.Socket(name + "_socket", room, x + s.x, 0.86f, z + s.z, yaw, ItemKind.FuelCell, "FUEL CELL", g); b.Crank(name + "_crank", room, x + c.x, z + c.z, yaw, "CRANK", 0.85f, g); }
        /// <summary>A place where growth can close a way. half: how far it reaches to either side and up.</summary>
        public static DeviceDef Growth(this LevelBuilder b, string name, string room, float x, float z, bool acrossX, float w, float h) { DeviceDef d = b.Device(DeviceKind.GrowthNode, name, room, x, h, z, acrossX ? 0 : 90, acrossX ? new Vec3(w, h, 0.3f) : new Vec3(0.3f, h, w)); d.breakable = true; b.level.solids.Add(new Solid { center = d.position, half = d.half, surface = SurfaceType.Organic, flags = ColliderFlags.Moving | ColliderFlags.Climbable | ColliderFlags.Breakable, device = d.id, role = "device", room = d.room }); return d; }
        public static void Raft(this LevelBuilder b, string name, string room, float x, float y, float z, float half) { DeviceDef d = b.Device(DeviceKind.Platform, name, new Vec3(x, y, z), 0, new Vec3(half, 0.12f, half), b[room].id); d.travel = new Vec3(0, -0.9f, 0); b.level.solids.Add(new Solid { center = d.position, half = d.half, surface = SurfaceType.Grating, flags = ColliderFlags.Moving, device = d.id, role = "raft", room = b[room].id }); }
        /// <summary>A spot that a mission knows by name.</summary>
        public static void Mark(this LevelBuilder b, string tag, string room, float x, float y, float z, float yaw = 0) => b.Spot(SpotKind.Vantage, room, x, y, z, yaw, tag);
        public static void Patrol(this LevelBuilder b, string room, params float[] xz) { for (int i = 0; i + 1 < xz.Length; i += 2) b.Spot(SpotKind.Patrol, room, xz[i], 0.8f, xz[i + 1]); }
        /// <summary>Where supplies can lie: x, height, z.</summary>
        public static void Shelf(this LevelBuilder b, string room, params float[] xyz) { for (int i = 0; i + 2 < xyz.Length; i += 3) b.Spot(SpotKind.Equipment, room, xyz[i], xyz[i + 1], xyz[i + 2], i * 37 % 360); }
        public static void Start(this LevelBuilder b, string room, float x, float z, float yaw, float up = 0.9f) { for (int i = 0; i < 8; i++) b.Spot(SpotKind.Survivor, room, x + i * 0.02f, up, z, yaw); b.Mark("start", room, x, up, z, yaw); }
        public static Portal Open(this LevelBuilder b, string from, string to, float at, float w = 1.3f, float h = 2.2f) => b.Link(from, to, at, w, h);
        public static DeviceDef Leaf(this LevelBuilder b, string from, string to, float at, string name, DeviceKind kind = DeviceKind.Door, float w = 1.3f, float h = 2.2f, float bottom = float.NaN, bool open = false, bool flip = false) => b.Door(b.Link(from, to, at, w, h, bottom), kind, name, open, false, kind != DeviceKind.BlastDoor, false, flip);
    }
}
