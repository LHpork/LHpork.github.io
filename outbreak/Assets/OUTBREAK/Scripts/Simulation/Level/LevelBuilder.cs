using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// Puts a level together from rooms. Rooms are boxes with 40 cm between neighbours: each brings its own 20 cm of wall, so an opening cut into both
    /// is a doorway with a proper jamb. Everything solid is a plain shape that the collision world understands.
    /// </summary>
    public sealed class LevelBuilder
    {
        public const float Wall = 0.2f;
        public readonly LevelDef level;
        readonly Dictionary<string, Room> byName = new Dictionary<string, Room>();
        int groups;

        public LevelBuilder(string id, string title) { level = new LevelDef { id = id, title = title }; }

        public Room this[string name] => byName[name];
        public int NewGroup() => groups++;

        // ---- rooms and openings

        public Room Room(string name, string title, Zone zone, RoomStyle style, float x0, float x1, float z0, float z1, float y0, float y1, SurfaceType floor = SurfaceType.Concrete, SurfaceType walls = SurfaceType.Concrete, float echo = 0.3f)
        {
            var r = new Room { id = level.rooms.Count, name = name, title = title, zone = zone, style = style, box = new Box(new Vec3(x0, y0, z0), new Vec3(x1, y1, z1)), floor = floor, walls = walls, echo = echo };
            level.rooms.Add(r); byName.Add(name, r); return r;
        }

        static bool Near(float a, float b) => Math.Abs(a - b) < 0.02f;

        /// <summary>Cuts an opening through the two walls between neighbouring rooms. at: where along the wall. bottom: height of the sill in the world.</summary>
        public Portal Link(string a, string b, float at, float width, float height, float bottom = float.NaN)
        {
            Room p = byName[a], q = byName[b]; Box A = p.box, B = q.box; const float gap = Wall * 2;
            if (float.IsNaN(bottom)) bottom = Math.Max(A.min.y, B.min.y);
            Side side; Vec3 c, s;
            if (Near(A.max.x + gap, B.min.x)) { side = Side.East; c = new Vec3(A.max.x + Wall, bottom + height / 2, at); s = new Vec3(gap, height, width); }
            else if (Near(B.max.x + gap, A.min.x)) { side = Side.West; c = new Vec3(A.min.x - Wall, bottom + height / 2, at); s = new Vec3(gap, height, width); }
            else if (Near(A.max.z + gap, B.min.z)) { side = Side.North; c = new Vec3(at, bottom + height / 2, A.max.z + Wall); s = new Vec3(width, height, gap); }
            else if (Near(B.max.z + gap, A.min.z)) { side = Side.South; c = new Vec3(at, bottom + height / 2, A.min.z - Wall); s = new Vec3(width, height, gap); }
            else throw new ArgumentException($"{a} and {b} do not share a wall");
            bool alongZ = side == Side.East || side == Side.West; float lo = at - width / 2, hi = at + width / 2;
            float l0 = alongZ ? Math.Max(A.min.z, B.min.z) : Math.Max(A.min.x, B.min.x), l1 = alongZ ? Math.Min(A.max.z, B.max.z) : Math.Min(A.max.x, B.max.x);
            if (lo < l0 - 0.01f || hi > l1 + 0.01f) throw new ArgumentException($"The opening {a}-{b} at {at} does not fit: the shared wall runs from {l0} to {l1}");
            if (bottom < Math.Max(A.min.y, B.min.y) - 0.01f || bottom + height > Math.Min(A.max.y, B.max.y) + 0.01f) throw new ArgumentException($"The opening {a}-{b} is too high or too low");
            var box = new Box(c - s / 2, c + s / 2); var portal = new Portal { id = level.portals.Count, a = p.id, b = q.id, center = c, size = s }; level.portals.Add(portal);
            p.holes.Add(new Hole { side = side, box = box, other = q.id }); q.holes.Add(new Hole { side = Opposite(side), box = box, other = p.id });
            return portal;
        }

        static Side Opposite(Side s) => s == Side.East ? Side.West : s == Side.West ? Side.East : s == Side.North ? Side.South : s == Side.South ? Side.North : s == Side.Floor ? Side.Ceiling : Side.Floor;

        /// <summary>A shaft through the floor of the upper room into the one below.</summary>
        public Portal Shaft(string upper, string lower, float x, float z, float sx = 1.4f, float sz = 1.4f)
        {
            Room p = byName[upper], q = byName[lower]; float top = p.box.min.y, bottom = q.box.max.y;
            var box = new Box(new Vec3(x - sx / 2, bottom, z - sz / 2), new Vec3(x + sx / 2, top, z + sz / 2));
            if (top <= bottom || box.min.x < Math.Max(p.box.min.x, q.box.min.x) || box.max.x > Math.Min(p.box.max.x, q.box.max.x) || box.min.z < Math.Max(p.box.min.z, q.box.min.z) || box.max.z > Math.Min(p.box.max.z, q.box.max.z))
                throw new ArgumentException($"The shaft {upper}-{lower} does not fit");
            p.holes.Add(new Hole { side = Side.Floor, box = box, other = q.id }); q.holes.Add(new Hole { side = Side.Ceiling, box = box, other = p.id });
            var portal = new Portal { id = level.portals.Count, a = p.id, b = q.id, center = box.Center, size = box.Size, vertical = true }; level.portals.Add(portal);
            if (top - bottom > Wall * 2 + 0.01f)
            {   // the bit between the two slabs
                float y = (top + bottom) / 2, h = (top - bottom) / 2 - Wall * 0.5f, t = 0.05f;
                Solid(new Vec3(box.min.x - t, y, z), new Vec3(t, h, sz / 2 + t * 2), SurfaceType.Metal, 0, "shaft", p.id); Solid(new Vec3(box.max.x + t, y, z), new Vec3(t, h, sz / 2 + t * 2), SurfaceType.Metal, 0, "shaft", p.id);
                Solid(new Vec3(x, y, box.min.z - t), new Vec3(sx / 2, h, t), SurfaceType.Metal, 0, "shaft", p.id); Solid(new Vec3(x, y, box.max.z + t), new Vec3(sx / 2, h, t), SurfaceType.Metal, 0, "shaft", p.id);
            }
            return portal;
        }

        // ---- machines

        public DeviceDef Device(DeviceKind kind, string name, Vec3 position, float yawDegrees, Vec3 half, int room, int group = -1)
        {
            var d = new DeviceDef { id = level.devices.Count, kind = kind, name = name, position = position, yaw = yawDegrees * Mathx.Deg, half = half, room = room, group = group };
            level.devices.Add(d); return d;
        }
        public DeviceDef Device(DeviceKind kind, string name, string room, float x, float y, float z, float yawDegrees, Vec3 half, int group = -1)
            => Device(kind, name, new Vec3(x, byName[room].box.min.y + y, z), yawDegrees, half, byName[room].id, group);

        /// <summary>A moving panel that fills an opening. Doors slide aside, shutters and blast doors go up.</summary>
        public DeviceDef Door(Portal p, DeviceKind kind, string name, bool open = false, bool lockable = false, bool breakable = true, bool seeThrough = false, bool flip = false)
        {
            bool thinX = p.size.x < p.size.z; float w = thinX ? p.size.z : p.size.x; float t = kind == DeviceKind.BlastDoor ? 0.13f : kind == DeviceKind.Pane ? 0.03f : 0.06f;
            Vec3 half = thinX ? new Vec3(t, p.size.y / 2, w / 2) : new Vec3(w / 2, p.size.y / 2, t);
            DeviceDef d = Device(kind, name, p.center, 0, half, p.a); d.room2 = p.b; d.yaw = thinX ? Mathx.Pi / 2 : 0; d.startsOpen = open; d.lockable = lockable; d.breakable = breakable; d.seeThrough = seeThrough;
            float s = flip ? -1 : 1; if (p.vertical) { d.position = new Vec3(p.center.x, p.center.y + p.size.y / 2 - 0.07f, p.center.z); d.half = new Vec3(p.size.x / 2, 0.05f, p.size.z / 2); d.yaw = 0; w = p.size.x; thinX = false; }      // a hatch lies flat and slides away under the floor
            d.travel = kind == DeviceKind.Pane || kind == DeviceKind.VentCover ? Vec3.Zero : kind == DeviceKind.Door ? (thinX ? new Vec3(0, 0, (w - 0.1f) * s) : new Vec3((w - 0.1f) * s, 0, 0)) : new Vec3(0, p.size.y - 0.12f, 0);
            p.device = d.id;
            foreach (int r in new[] { p.a, p.b }) foreach (Hole h in level.rooms[r].holes) if (h.box.Center == p.center) h.device = d.id;
            Panel(d); return d;
        }

        void Panel(DeviceDef d)
        {
            ColliderFlags f = ColliderFlags.Moving; if (d.seeThrough || d.kind == DeviceKind.Pane) f |= ColliderFlags.SeeThrough; if (d.breakable) f |= ColliderFlags.Breakable;
            level.solids.Add(new Solid { center = d.position, half = d.half, rot = Quat.Identity, surface = d.kind == DeviceKind.Pane ? SurfaceType.Glass : SurfaceType.Metal, flags = f, device = d.id, role = "device", room = d.room });
        }

        /// <summary>A pane of glass that stands free or closes off a corner. Breaks when hit hard.</summary>
        public DeviceDef Pane(string room, string name, float x, float y, float z, float width, float height, bool alongX)
        {
            Room r = byName[room]; DeviceDef d = Device(DeviceKind.Pane, name, new Vec3(x, r.box.min.y + y + height / 2, z), alongX ? 0 : 90, alongX ? new Vec3(width / 2, height / 2, 0.025f) : new Vec3(0.025f, height / 2, width / 2), r.id);
            d.breakable = true; d.seeThrough = true; Panel(d); return d;
        }

        /// <summary>A tall steel cabinet that a subject fits into, with a door that slides shut from inside.</summary>
        public DeviceDef Hideaway(string room, string name, float x, float z, float yawDegrees)
        {
            Room r = byName[room]; Quat q = Quat.FromYaw(yawDegrees * Mathx.Deg); Vec3 o = new Vec3(x, r.box.min.y, z);
            void Part(float px, float py, float pz, float w, float h, float d) => level.solids.Add(new Solid { center = o + q * new Vec3(px, py, pz), half = new Vec3(w / 2, h / 2, d / 2), rot = q, surface = SurfaceType.Metal, role = "hideaway", room = r.id });
            Part(0, 0.95f, -0.46f, 1.2f, 1.9f, 0.04f); Part(-0.58f, 0.95f, 0, 0.04f, 1.9f, 0.96f); Part(0.58f, 0.95f, 0, 0.04f, 1.9f, 0.96f); Part(0, 1.88f, 0, 1.2f, 0.04f, 0.96f);
            level.props.Add(new PropDef { type = "hideaway", position = o, yaw = yawDegrees * Mathx.Deg, room = r.id });
            Vec3 door = q * new Vec3(1.12f, 0, 0); bool side = Math.Abs(door.x) > Math.Abs(door.z);
            DeviceDef dd = Device(DeviceKind.Cabinet, name, o + q * new Vec3(0, 0.93f, 0.5f), yawDegrees, side ? new Vec3(0.57f, 0.92f, 0.02f) : new Vec3(0.02f, 0.92f, 0.57f), r.id);
            dd.travel = new Vec3((float)Math.Round(door.x, 3), 0, (float)Math.Round(door.z, 3)); dd.startsOpen = true; dd.breakable = true; Panel(dd);
            Spot(SpotKind.Hide, room, x, 0.7f, z, yawDegrees, name); return dd;
        }

        // ---- shapes

        public Solid Solid(Vec3 center, Vec3 half, SurfaceType surface, ColliderFlags flags = 0, string role = "block", int room = -1, Quat? rot = null)
        {
            var s = new Solid { center = center, half = half, rot = rot ?? Quat.Identity, surface = surface, flags = flags, role = role, room = room }; level.solids.Add(s); return s;
        }
        public Solid Block(string room, string role, float x0, float x1, float y0, float y1, float z0, float z1, SurfaceType surface, ColliderFlags flags = 0)
            => Solid(new Vec3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vec3((x1 - x0) / 2, (y1 - y0) / 2, (z1 - z0) / 2), surface, flags, role, byName[room].id);
        public Solid Pipe(string room, Vec3 a, Vec3 b, float radius, bool climb = true, string role = "pipe")
        {
            Vec3 d = b - a; float l = d.Length; Vec3 up = d / l, side = Vec3.Cross(up, Math.Abs(up.y) < 0.9f ? Vec3.Up : Vec3.Forward).Normalized;
            var s = new Solid { capsule = true, center = (a + b) * 0.5f, half = new Vec3(radius, l / 2, radius), radius = radius, rot = Quat.Look(Vec3.Cross(side, up), up), surface = SurfaceType.Metal, flags = climb ? ColliderFlags.Climbable : 0, role = role, room = byName[room].id };
            level.solids.Add(s); return s;
        }
        /// <summary>A sloped way up. from and to are the middle of its lower and upper edge, on the walking surface.</summary>
        public Solid Ramp(string room, Vec3 from, Vec3 to, float width, SurfaceType surface = SurfaceType.Grating, string role = "ramp")
        {
            Vec3 d = to - from; float l = d.Length; Quat q = Quat.Look(d, Vec3.Up); const float t = 0.08f;
            return Solid((from + to) * 0.5f - q * Vec3.Up * t, new Vec3(width / 2, t, l / 2), surface, 0, role, byName[room].id, q);
        }
        /// <summary>A ladder against a wall or an edge. yaw: the way the climber looks.</summary>
        public Solid Ladder(string room, float x, float z, float y0, float y1, float yawDegrees)
        {
            Quat q = Quat.FromYaw(yawDegrees * Mathx.Deg);
            return Solid(new Vec3(x, (y0 + y1) / 2, z), new Vec3(0.28f, (y1 - y0) / 2, 0.04f), SurfaceType.Metal, ColliderFlags.Climbable | ColliderFlags.SeeThrough, "ladder", byName[room].id, q);
        }
        public Solid Walk(string room, float x0, float x1, float z0, float z1, float top, SurfaceType s = SurfaceType.Grating, string role = "catwalk", float thick = 0.1f) => Block(room, role, x0, x1, top - thick, top, z0, z1, s);
        /// <summary>A railing, a metre high and easy to see through.</summary>
        public Solid Rail(string room, float x0, float z0, float x1, float z1, float floor)
            => Block(room, "rail", Math.Min(x0, x1) - 0.03f, Math.Max(x0, x1) + 0.03f, floor + 0.08f, floor + 0.98f, Math.Min(z0, z1) - 0.03f, Math.Max(z0, z1) + 0.03f, SurfaceType.Metal, ColliderFlags.Climbable | ColliderFlags.SeeThrough);
        /// <summary>A cable tray under the ceiling: a road for whoever dares to hang from it.</summary>
        public Solid Tray(string room, float x0, float x1, float z0, float z1, float y) => Block(room, "tray", x0, x1, y, y + 0.09f, z0, z1, SurfaceType.Metal, ColliderFlags.Climbable | ColliderFlags.SeeThrough);

        public PropDef Prop(string room, string type, float x, float z, float yawDegrees = 0, float y = 0, float scale = 1)
        {
            Room r = byName[room]; Quat q = Quat.FromYaw(yawDegrees * Mathx.Deg); Vec3 o = new Vec3(x, r.box.min.y + y, z);
            var p = new PropDef { type = type, position = o, yaw = yawDegrees * Mathx.Deg, room = r.id, scale = Vec3.One * scale, seed = level.props.Count * 7919 + 13 }; level.props.Add(p);
            foreach (PropLibrary.Part part in PropLibrary.Parts(type))
                level.solids.Add(new Solid { center = o + q * (part.center * scale), half = part.half * scale, rot = q * Quat.FromYaw(part.yaw * Mathx.Deg), surface = part.surface, flags = part.flags, role = "prop", room = r.id });
            return p;
        }

        public Spot Spot(SpotKind kind, string room, float x, float y, float z, float yawDegrees = 0, string tag = null)
        {
            Room r = byName[room]; var s = new Spot { kind = kind, room = r.id, position = new Vec3(x, r.box.min.y + y, z), yaw = yawDegrees * Mathx.Deg, tag = tag }; level.spots.Add(s); return s;
        }

        // ---- light and signs

        public static readonly Vec3 Cold = new Vec3(0.78f, 0.93f, 1f), Warm = new Vec3(1f, 0.76f, 0.48f), Red = new Vec3(1f, 0.09f, 0.05f), Amber = new Vec3(1f, 0.52f, 0.1f), Teal = new Vec3(0.12f, 0.95f, 0.8f), Toxic = new Vec3(0.45f, 1f, 0.2f), White = new Vec3(1f, 0.97f, 0.9f);

        /// <summary>How much stronger every ordinary lamp of this level is than written down; the few large ones and the battery lamps stay as they are.</summary>
        public float glow = 1;
        public LightDef Light(LightKind kind, string room, float x, float y, float z, Vec3 color, float power, float range, Circuit circuit = Circuit.Mains, float flicker = 0, Vec3? direction = null, float length = 1.2f, float yawDegrees = 0)
        {
            Room r = byName[room]; var l = new LightDef { kind = kind, circuit = circuit, position = new Vec3(x, y, z), direction = (direction ?? Vec3.Down).Normalized, color = color, power = kind == LightKind.Emergency || power >= 25 ? power : power * glow, range = range, room = r.id, flicker = flicker, length = length, yaw = yawDegrees * Mathx.Deg };
            level.lights.Add(l); return l;
        }
        /// <summary>Rows of fluorescent tubes under the ceiling. dead: which of them no longer work; bad: which flicker.</summary>
        public void Tubes(string room, int nx, int nz, float power, Vec3? color = null, bool alongX = true, int dead = -1, int bad = -1, float drop = 0.05f)
        {
            Box b = byName[room].box; int k = 0;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++, k++)
                {
                    float x = Mathx.Lerp(b.min.x, b.max.x, (i + 0.5f) / nx), z = Mathx.Lerp(b.min.z, b.max.z, (j + 0.5f) / nz);
                    Light(LightKind.Tube, room, x, b.max.y - drop, z, color ?? Cold, k == dead ? 0 : power, 9, Circuit.Mains, k == bad ? 0.75f : 0, null, 1.4f, alongX ? 90 : 0);
                }
        }
        /// <summary>A red battery lamp on a wall, and the way it faces.</summary>
        public void Emergency(string room, float x, float y, float z, float yawDegrees, Vec3? color = null, float power = 14)
        {
            Vec3 f = Vec3.FromYaw(yawDegrees * Mathx.Deg);
            Light(LightKind.Emergency, room, x, byName[room].box.min.y + y, z, color ?? Red, power, 9, Circuit.Emergency, 0, (f + Vec3.Down * 0.6f).Normalized, 0.3f, yawDegrees);
        }
        public void Decal(string type, string room, Vec3 at, Vec3 normal, float width, float height, float yawDegrees = 0, string text = null)
            => level.decals.Add(new DecalDef { type = type, position = at, normal = normal, width = width, height = height, yaw = yawDegrees * Mathx.Deg, text = text, room = byName[room].id });
        /// <summary>Something painted or stuck on a wall. side: which wall; along: where on it; up: the height of its middle.</summary>
        public void WallDecal(string type, string room, Side side, float along, float up, float width, float height, string text = null, float roll = 0)
        {
            Box b = byName[room].box; float y = b.min.y + up; Vec3 p, n;
            switch (side)
            {
                case Side.West: p = new Vec3(b.min.x, y, along); n = Vec3.Right; break;
                case Side.East: p = new Vec3(b.max.x, y, along); n = -Vec3.Right; break;
                case Side.South: p = new Vec3(along, y, b.min.z); n = Vec3.Forward; break;
                default: p = new Vec3(along, y, b.max.z); n = -Vec3.Forward; break;
            }
            Decal(type, room, p + n * 0.012f, n, width, height, roll, text);
        }
        public void FloorDecal(string type, string room, float x, float z, float width, float height, float yawDegrees = 0, string text = null)
            => Decal(type, room, new Vec3(x, byName[room].box.min.y + 0.008f, z), Vec3.Up, width, height, yawDegrees, text);

        // ---- the finish

        struct Rect { public float a0, a1, b0, b1; }

        static List<Rect> Cut(Rect whole, List<Rect> holes)
        {
            var parts = new List<Rect> { whole };
            foreach (Rect h in holes)
            {
                var next = new List<Rect>();
                foreach (Rect r in parts)
                {
                    float a0 = Math.Max(r.a0, h.a0), a1 = Math.Min(r.a1, h.a1), b0 = Math.Max(r.b0, h.b0), b1 = Math.Min(r.b1, h.b1);
                    if (a1 - a0 < 1e-4f || b1 - b0 < 1e-4f) { next.Add(r); continue; }
                    if (a0 - r.a0 > 1e-3f) next.Add(new Rect { a0 = r.a0, a1 = a0, b0 = r.b0, b1 = r.b1 });
                    if (r.a1 - a1 > 1e-3f) next.Add(new Rect { a0 = a1, a1 = r.a1, b0 = r.b0, b1 = r.b1 });
                    if (b0 - r.b0 > 1e-3f) next.Add(new Rect { a0 = a0, a1 = a1, b0 = r.b0, b1 = b0 });
                    if (r.b1 - b1 > 1e-3f) next.Add(new Rect { a0 = a0, a1 = a1, b0 = b1, b1 = r.b1 });
                }
                parts = next;
            }
            return parts;
        }

        /// <summary>Raises the walls, floors and ceilings around the openings that have been cut.</summary>
        public LevelDef Finish()
        {
            Vec3 lo = new Vec3(1e9f, 1e9f, 1e9f), hi = -lo; const float W = Wall;
            foreach (Room r in level.rooms)
            {
                Box b = r.box; lo = Vec3.Min(lo, b.min); hi = Vec3.Max(hi, b.max);
                foreach (Side side in new[] { Side.West, Side.East, Side.South, Side.North, Side.Floor, Side.Ceiling })
                {
                    bool x = side == Side.West || side == Side.East, z = side == Side.South || side == Side.North; var holes = new List<Rect>();
                    foreach (Hole h in r.holes) if (h.side == side) holes.Add(x ? new Rect { a0 = h.box.min.z, a1 = h.box.max.z, b0 = h.box.min.y, b1 = h.box.max.y } : z ? new Rect { a0 = h.box.min.x, a1 = h.box.max.x, b0 = h.box.min.y, b1 = h.box.max.y } : new Rect { a0 = h.box.min.x, a1 = h.box.max.x, b0 = h.box.min.z, b1 = h.box.max.z });
                    Rect whole = x ? new Rect { a0 = b.min.z - W, a1 = b.max.z + W, b0 = b.min.y - W, b1 = b.max.y + W } : z ? new Rect { a0 = b.min.x - W, a1 = b.max.x + W, b0 = b.min.y - W, b1 = b.max.y + W } : new Rect { a0 = b.min.x - W, a1 = b.max.x + W, b0 = b.min.z - W, b1 = b.max.z + W };
                    foreach (Rect q in Cut(whole, holes))
                    {
                        Vec3 min, max;
                        switch (side)
                        {
                            case Side.West: min = new Vec3(b.min.x - W, q.b0, q.a0); max = new Vec3(b.min.x, q.b1, q.a1); break;
                            case Side.East: min = new Vec3(b.max.x, q.b0, q.a0); max = new Vec3(b.max.x + W, q.b1, q.a1); break;
                            case Side.South: min = new Vec3(q.a0, q.b0, b.min.z - W); max = new Vec3(q.a1, q.b1, b.min.z); break;
                            case Side.North: min = new Vec3(q.a0, q.b0, b.max.z); max = new Vec3(q.a1, q.b1, b.max.z + W); break;
                            case Side.Floor: min = new Vec3(q.a0, b.min.y - W, q.b0); max = new Vec3(q.a1, b.min.y, q.b1); break;
                            default: min = new Vec3(q.a0, b.max.y, q.b0); max = new Vec3(q.a1, b.max.y + W, q.b1); break;
                        }
                        Solid((min + max) / 2, (max - min) / 2, side == Side.Floor ? r.floor : r.walls, 0, side == Side.Floor ? "floor" : side == Side.Ceiling ? "ceiling" : "wall", r.id);
                    }
                }
            }
            level.bounds = new Box(lo - Vec3.One, hi + Vec3.One);
            return level;
        }
    }
}
