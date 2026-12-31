using System;

namespace Outbreak.Simulation
{
    /// <summary>
    /// What one can hide in, under, behind and on top of. Furniture is put together from plain boxes whose role says what they are made of
    /// ("c:wood"), so that hands, eyes and the art tools all go by the same shapes. Whatever shuts is a device, like every other door.
    /// </summary>
    static class Hiding
    {
        const SurfaceType Metal = SurfaceType.Metal, Wood = SurfaceType.Wood, Fabric = SurfaceType.Fabric, Organic = SurfaceType.Organic, Plastic = SurfaceType.Plastic;
        static SurfaceType Feel(string mat) => mat == "wood" || mat == "wooddark" ? Wood : mat.StartsWith("cloth") || mat == "sheet" ? Fabric : mat == "steel" || mat == "iron" || mat == "dark" || mat == "grey" ? Metal : Plastic;
        /// <summary>The floor of a room, for what is written down in heights above it.</summary>
        static float F(LevelBuilder b, string room) => b[room].box.min.y;

        /// <summary>A box of something. Heights count from the floor of the room.</summary>
        public static Solid Bit(this LevelBuilder b, string room, string mat, float x0, float x1, float y0, float y1, float z0, float z1, ColliderFlags f = 0) { float g = F(b, room); return b.Block(room, "c:" + mat, x0, x1, g + y0, g + y1, z0, z1, Feel(mat), f); }
        static void Put(LevelBuilder b, string room, string mat, Vec3 o, Quat q, float x, float y, float z, float w, float h, float d) => b.Solid(o + q * new Vec3(x, y, z), new Vec3(w / 2, h / 2, d / 2), Feel(mat), 0, "c:" + mat, b[room].id, q);

        /// <summary>A place to hide that has nothing to shut.</summary>
        public static Nook Nook(this LevelBuilder b, NookKind kind, string room, string name, float x, float y, float z, float fx, float fz, int hard = 1, int device = -1, float size = 0.75f, float fy = 0.75f)
        {
            float g = F(b, room); var n = new Nook { id = b.level.nooks.Count, room = b[room].id, kind = kind, name = name, position = new Vec3(x, g + y, z), from = new Vec3(fx, g + fy, fz), hard = hard, device = device, size = size }; Vec3 to = (n.from - n.position).Flat; n.yaw = to.SqrLength > 0.01f ? (float)Math.Atan2(to.x, to.z) : 0; b.level.nooks.Add(n); return n;
        }

        /// <summary>Something flat that slides aside: a curtain, the front of a cupboard, a loose panel. x, z: its middle; slide: +1 or -1 along the wall; left: how much of it stays in reach once it is open.</summary>
        public static DeviceDef Flap(this LevelBuilder b, string room, string name, string look, float x, float y, float z, bool alongX, float w, float h, int slide = 1, float left = 0.14f, bool breakable = false, float yaw = float.NaN)
        {
            float t = look == "curtain" || look == "sheet" || look == "vines" ? 0.03f : 0.025f; DeviceDef d = b.Device(DeviceKind.Cabinet, name, new Vec3(x, F(b, room) + y + h / 2, z), float.IsNaN(yaw) ? alongX ? 0 : 90 : yaw, alongX ? new Vec3(w / 2, h / 2, t) : new Vec3(t, h / 2, w / 2), b[room].id);
            d.look = look; d.startsOpen = true; d.breakable = breakable; d.travel = (alongX ? Vec3.Right : Vec3.Forward) * ((w - left) * slide);
            b.level.solids.Add(new Solid { center = d.position, half = d.half, rot = Quat.Identity, surface = t > 0.027f ? Fabric : look == "wardrobe" || look == "panel" ? Wood : Metal, flags = ColliderFlags.Moving | (breakable ? ColliderFlags.Breakable : 0), device = d.id, role = "device", room = d.room }); return d;
        }

        /// <summary>A case with a front that slides aside, large enough for a body: a wardrobe, an oven, a washing machine, a chest. y: how high its floor is.</summary>
        public static DeviceDef Case(this LevelBuilder b, string room, string name, string look, string mat, float x, float z, float yaw, float w, float h, float d, int hard = 1, float y = 0, int slide = 1, string title = null)
        {
            Quat q = Quat.FromYaw(yaw * Mathx.Deg); Vec3 o = new Vec3(x, F(b, room) + y, z); const float t = 0.04f;
            Put(b, room, mat, o, q, 0, h / 2, -d / 2 + t / 2, w, h, t); Put(b, room, mat, o, q, -w / 2 + t / 2, h / 2, t / 2, t, h, d - t); Put(b, room, mat, o, q, w / 2 - t / 2, h / 2, t / 2, t, h, d - t); Put(b, room, mat, o, q, 0, h - t / 2, t / 2, w - t * 2, t, d - t); if (y > 0.04f && y < 1) Put(b, room, mat, o, q, 0, -y / 2, 0, w, y, d);
            Vec3 front = q * new Vec3(0, 0, d / 2 + 0.028f), side = q * Vec3.Right; bool alongX = Math.Abs(side.x) > 0.5f; int s = (alongX ? side.x : side.z) > 0 ? slide : -slide;
            DeviceDef dd = b.Flap(room, name, look, x + front.x, y + 0.01f, z + front.z, alongX, w - 0.01f, h - 0.02f, s, 0.1f, look == "wardrobe" || look == "fridge", yaw); Vec3 at = o + q * new Vec3(0, 0, -0.03f), f = o + q * new Vec3(0, 0, d / 2 + 0.75f);
            b.Nook(NookKind.Inside, room, title ?? look, at.x, y + Math.Min(0.62f, h - 0.27f), at.z, f.x, f.z, hard, dd.id, 0.75f, (y > 1 ? y : 0) + 0.75f); return dd;
        }

        /// <summary>A table high enough to crawl under.</summary>
        public static void Slab(this LevelBuilder b, string room, float x, float z, float yaw, float w, float d, string mat = "wood", float top = 0.80f, int hard = 0, string title = "table", bool nook = true)
        {
            Quat q = Quat.FromYaw(yaw * Mathx.Deg); Vec3 o = new Vec3(x, F(b, room), z); Put(b, room, mat, o, q, 0, top - 0.025f, 0, w, 0.05f, d); foreach (int i in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 }) Put(b, room, "iron", o, q, i * (w / 2 - 0.06f), (top - 0.05f) / 2, j * (d / 2 - 0.06f), 0.06f, top - 0.05f, 0.06f);
            if (nook) { Vec3 f = o + q * new Vec3(0, 0, d / 2 + 0.7f); b.Nook(NookKind.Under, room, title, x, 0.45f, z, f.x, f.z, hard, -1, 0.7f); }
        }
        /// <summary>A bed on high legs with a blanket that hangs down on one side.</summary>
        public static void HighBed(this LevelBuilder b, string room, float x, float z, float yaw, int hard = 0, string mat = "wood", string cover = "clothblue", string title = "bed")
        {
            Quat q = Quat.FromYaw(yaw * Mathx.Deg); Vec3 o = new Vec3(x, F(b, room), z); Put(b, room, mat, o, q, 0, 0.79f, 0, 1.0f, 0.06f, 2.1f); Put(b, room, "sheet", o, q, 0, 0.90f, 0, 0.92f, 0.16f, 2.0f); Put(b, room, cover, o, q, 0, 0.99f, 0.3f, 0.98f, 0.04f, 1.4f); Put(b, room, "sheet", o, q, 0, 1.02f, -0.72f, 0.6f, 0.10f, 0.36f); Put(b, room, mat, o, q, 0, 0.65f, -1.07f, 1.0f, 1.3f, 0.05f);
            foreach (int i in new[] { -1, 1 }) Put(b, room, mat, o, q, i * 0.46f, 0.38f, 1.0f, 0.07f, 0.76f, 0.07f); Vec3 f = o + q * new Vec3(0, 0, 1.8f); b.Nook(NookKind.Under, room, title, x, 0.45f, z, f.x, f.z, hard, -1, 0.8f);
        }
        /// <summary>A counter with room under it, open on its back (its -z).</summary>
        public static void Counter(this LevelBuilder b, string room, float x, float z, float yaw, float w, float d = 0.95f, string mat = "wood", string top = "steel", int hard = 1, string title = "counter")
        {
            Quat q = Quat.FromYaw(yaw * Mathx.Deg); Vec3 o = new Vec3(x, F(b, room), z); Put(b, room, top, o, q, 0, 0.99f, 0, w, 0.06f, d); Put(b, room, mat, o, q, 0, 0.48f, d / 2 - 0.03f, w, 0.96f, 0.06f); foreach (int i in new[] { -1, 1 }) Put(b, room, mat, o, q, i * (w / 2 - 0.03f), 0.48f, -0.03f, 0.06f, 0.96f, d - 0.06f);
            Vec3 at = o + q * new Vec3(0, 0, 0.05f), f = o + q * new Vec3(0, 0, -d / 2 - 0.8f); b.Nook(NookKind.Under, room, title, at.x, 0.55f, at.z, f.x, f.z, hard);
        }
        /// <summary>A rack full of boxes: a wall to walk round. foot: how high it stands off the floor on its posts; high enough, one can crawl right through.</summary>
        public static void Rack(this LevelBuilder b, string room, float x0, float x1, float z0, float z1, float h, float foot = 0, string role = "rack")
        {
            float g = F(b, room); b.Block(room, role, x0, x1, g + foot, g + h, z0, z1, Metal); if (foot < 0.1f) return; bool alongX = x1 - x0 > z1 - z0; float l = alongX ? x1 - x0 : z1 - z0; int n = Math.Max(1, (int)Math.Round(l / 2.2f));
            for (int i = 0; i <= n; i++) foreach (int s in new[] { 0, 1 }) { float a = (alongX ? x0 : z0) + 0.04f + (l - 0.08f) * i / n, c = (alongX ? z0 : x0) + (s == 0 ? 0.04f : (alongX ? z1 - z0 : x1 - x0) - 0.04f); float px = alongX ? a : c, pz = alongX ? c : a; b.Bit(room, "iron", px - 0.035f, px + 0.035f, 0, foot, pz - 0.035f, pz + 0.035f); }
        }
        /// <summary>Something green and dense: no way through, and nothing to be seen behind it.</summary>
        public static void Hedge(this LevelBuilder b, string room, float x0, float x1, float z0, float z1, float h, float y = 0) { float g = F(b, room); b.Block(room, "hedge", x0, x1, g + y, g + y + h, z0, z1, Organic, ColliderFlags.Climbable); }
        /// <summary>A way down through the floor, with a ladder on one side of it. side: 0 north, 1 east, 2 south, 3 west; look: what covers it, or null.</summary>
        public static DeviceDef Down(this LevelBuilder b, string upper, string lower, float x, float z, int side, string name = null, float size = 1.4f, bool ladder = true, float above = 0.85f, bool open = false)
        {
            Portal p = b.Shaft(upper, lower, x, z, size, size); float o = size / 2 + 0.06f; if (ladder) b.Ladder(lower, x + (side == 1 ? o : side == 3 ? -o : 0), z + (side == 0 ? o : side == 2 ? -o : 0), F(b, lower), F(b, upper) + above, side * 90); if (name == null) return null; DeviceDef d = b.Door(p, DeviceKind.Door, name, open, false, false); d.look = "hatch"; if (side == 1) d.travel = -d.travel; return d;
        }
        /// <summary>A vent between two rooms, with its cover.</summary>
        public static void Vent(this LevelBuilder b, string from, string to, float at, string name, float bottom = 0.06f, float size = 0.95f) => b.Door(b.Link(from, to, at, size, size, bottom), DeviceKind.VentCover, name);
        /// <summary>What is rolled about: a basket on wheels, a screen, a trolley.</summary>
        public static void Roll(this LevelBuilder b, string room, ItemKind kind, float x, float z, float yaw = 0) => b.Spot(SpotKind.Item, room, x, Match.CartUp, z, yaw, kind.ToString());
    }
}
