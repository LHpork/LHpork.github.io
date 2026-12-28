using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    [Flags]
    public enum ColliderFlags : ushort
    {
        None = 0,
        /// <summary>A closed hand holds on anywhere on it, not only at its edges.</summary>
        Climbable = 1,
        /// <summary>Glass and mesh: it stops bodies but not eyes.</summary>
        SeeThrough = 2,
        /// <summary>Moves at run time (doors, lifts, platforms).</summary>
        Moving = 4,
        /// <summary>Not even its edges can be held.</summary>
        NoGrip = 8,
        Breakable = 16,
        /// <summary>A thin or small thing. The navigation mesh walks through it as if it were not there.</summary>
        Minor = 32,
        /// <summary>Holds back big bodies only (a Brute), such as the mouth of a vent.</summary>
        BigOnly = 64,
    }

    /// <summary>A solid convex shape: an oriented box, or a capsule for pipes and poles.</summary>
    public sealed class Solid
    {
        public int id;
        public bool capsule, axisAligned, enabled = true;
        public Vec3 center, half;
        public Quat rot = Quat.Identity;
        public Vec3 ax = Vec3.Right, ay = Vec3.Up, az = Vec3.Forward;
        public float radius;
        public SurfaceType surface;
        public ColliderFlags flags;
        /// <summary>The door, pane or machine this belongs to, or -1.</summary>
        public int device = -1;
        /// <summary>What part of the building it is (wall, floor, prop and so on). For the art tools.</summary>
        public string role;
        public int room = -1;
        /// <summary>How far it moved in the last step. Whoever stands on it or holds it moves along.</summary>
        public Vec3 frameMove;
        internal Vec3 min, max;

        public bool Has(ColliderFlags f) => (flags & f) != 0;
        public Vec3 Min => min;
        public Vec3 Max => max;

        internal void Refresh()
        {
            axisAligned = Math.Abs(rot.w) > 0.999999f;
            ax = rot * Vec3.Right; ay = rot * Vec3.Up; az = rot * Vec3.Forward;
            Vec3 e = capsule
                ? new Vec3(Math.Abs(ay.x), Math.Abs(ay.y), Math.Abs(ay.z)) * half.y + new Vec3(radius, radius, radius)
                : new Vec3(Math.Abs(ax.x) * half.x + Math.Abs(ay.x) * half.y + Math.Abs(az.x) * half.z,
                           Math.Abs(ax.y) * half.x + Math.Abs(ay.y) * half.y + Math.Abs(az.y) * half.z,
                           Math.Abs(ax.z) * half.x + Math.Abs(ay.z) * half.y + Math.Abs(az.z) * half.z);
            min = center - e; max = center + e;
        }

        /// <summary>Signed distance from p to the surface, and the direction straight out of it.</summary>
        public float Distance(Vec3 p, out Vec3 normal)
        {
            Vec3 d = p - center;
            if (capsule)
            {
                float t = Mathx.Clamp(Vec3.Dot(d, ay), -half.y, half.y);
                Vec3 o = d - ay * t; float l = o.Length;
                normal = l > 1e-5f ? o / l : ax;
                return l - radius;
            }
            float lx, ly, lz;
            if (axisAligned) { lx = d.x; ly = d.y; lz = d.z; }
            else { lx = Vec3.Dot(d, ax); ly = Vec3.Dot(d, ay); lz = Vec3.Dot(d, az); }
            float sx = lx < 0 ? -1 : 1, sy = ly < 0 ? -1 : 1, sz = lz < 0 ? -1 : 1;
            float qx = lx * sx - half.x, qy = ly * sy - half.y, qz = lz * sz - half.z;
            Vec3 n; float dist;
            if (qx <= 1e-7f && qy <= 1e-7f && qz <= 1e-7f)      // on the surface counts as inside, or there would be no way out of it to name
            {
                if (qx > qy && qx > qz) { n = new Vec3(sx, 0, 0); dist = qx; }
                else if (qy > qz) { n = new Vec3(0, sy, 0); dist = qy; }
                else { n = new Vec3(0, 0, sz); dist = qz; }
            }
            else
            {
                float ox = qx > 0 ? qx : 0, oy = qy > 0 ? qy : 0, oz = qz > 0 ? qz : 0;
                dist = (float)Math.Sqrt(ox * ox + oy * oy + oz * oz);
                float k = dist > 1e-7f ? 1 / dist : 0;
                n = new Vec3(ox * k * sx, oy * k * sy, oz * k * sz);
            }
            normal = axisAligned ? n : ax * n.x + ay * n.y + az * n.z;
            return dist;
        }
    }

    public struct Hit
    {
        public Solid solid;
        /// <summary>Where the centre of the sphere is when it touches.</summary>
        public Vec3 position;
        public Vec3 normal;
        public float distance;
    }

    /// <summary>A pool of water (or anything else to swim in). The level can rise and fall during a match.</summary>
    public sealed class WaterVolume
    {
        public Vec3 min, max;
        public float level;
        public bool Contains(Vec3 p) => p.x > min.x && p.x < max.x && p.z > min.z && p.z < max.z && p.y > min.y && p.y < level;
    }

    /// <summary>
    /// Every solid in a level and the questions one can ask about them. Everything the game decides (moving, seeing, hearing, hitting)
    /// is decided here and not by the engine's physics, so a headset, a host and an automated test always agree.
    /// </summary>
    public sealed class CollisionWorld
    {
        const float Cell = 2;
        readonly List<Solid> solids = new List<Solid>();
        readonly Dictionary<int, List<Solid>> grid = new Dictionary<int, List<Solid>>();
        readonly List<Solid> found = new List<Solid>(64);
        int[] stamps = new int[256];
        int stamp;

        public readonly List<WaterVolume> water = new List<WaterVolume>();
        public SurfaceInfo[] surfaces = SurfaceInfo.Defaults();
        public IReadOnlyList<Solid> Solids => solids;
        /// <summary>Anything below this has left the level.</summary>
        public float killY = -30;

        static int Key(int cx, int cz) => (cx + 1024) << 12 | (cz + 1024);
        static int CellOf(float v) => (int)Math.Floor(v / Cell);

        public SurfaceInfo Surface(SurfaceType t) => surfaces[(int)t];

        public Solid AddBox(Vec3 center, Vec3 half, Quat rot, SurfaceType surface, ColliderFlags flags = 0, int device = -1)
            => Add(new Solid { center = center, half = half, rot = rot, surface = surface, flags = flags, device = device });

        public Solid AddCapsule(Vec3 a, Vec3 b, float radius, SurfaceType surface, ColliderFlags flags = 0, int device = -1)
        {
            Vec3 d = b - a; float l = d.Length;
            Vec3 up = l > 1e-5f ? d / l : Vec3.Up;
            Vec3 side = Vec3.Cross(up, Math.Abs(up.y) < 0.9f ? Vec3.Up : Vec3.Forward).Normalized;
            return Add(new Solid { capsule = true, center = (a + b) * 0.5f, half = new Vec3(radius, l * 0.5f, radius), radius = radius, rot = Quat.Look(Vec3.Cross(side, up), up), surface = surface, flags = flags, device = device });
        }

        public Solid Add(Solid s) => Add(s, Vec3.Zero, Vec3.Zero);

        /// <summary>reachMin and reachMax say how far a moving solid may travel from where it is now.</summary>
        public Solid Add(Solid s, Vec3 reachMin, Vec3 reachMax)
        {
            s.id = solids.Count; s.Refresh(); solids.Add(s);
            if (stamps.Length <= s.id) Array.Resize(ref stamps, stamps.Length * 2);
            Vec3 lo = s.min + reachMin, hi = s.max + reachMax;
            for (int cx = CellOf(lo.x); cx <= CellOf(hi.x); cx++)
                for (int cz = CellOf(lo.z); cz <= CellOf(hi.z); cz++)
                {
                    int k = Key(cx, cz);
                    if (!grid.TryGetValue(k, out var list)) grid[k] = list = new List<Solid>();
                    list.Add(s);
                }
            return s;
        }

        /// <summary>Moves a solid that was added with room to travel.</summary>
        public void Move(Solid s, Vec3 center, Quat rot)
        {
            s.frameMove = center - s.center;
            if (s.frameMove == Vec3.Zero && s.rot.Equals(rot)) return;
            s.center = center; s.rot = rot; s.Refresh();
        }

        void Collect(Vec3 lo, Vec3 hi, ColliderFlags skip)
        {
            found.Clear(); stamp++;
            int x0 = CellOf(lo.x), x1 = CellOf(hi.x), z0 = CellOf(lo.z), z1 = CellOf(hi.z);
            for (int cx = x0; cx <= x1; cx++)
                for (int cz = z0; cz <= z1; cz++)
                    if (grid.TryGetValue(Key(cx, cz), out var list)) Sift(list, lo, hi, skip);
        }

        void Sift(List<Solid> list, Vec3 lo, Vec3 hi, ColliderFlags skip)
        {
            for (int i = 0; i < list.Count; i++)
            {
                Solid s = list[i];
                if (stamps[s.id] == stamp) continue;
                stamps[s.id] = stamp;
                if (!s.enabled || (s.flags & skip) != 0) continue;
                if (s.min.x > hi.x || s.max.x < lo.x || s.min.y > hi.y || s.max.y < lo.y || s.min.z > hi.z || s.max.z < lo.z) continue;
                found.Add(s);
            }
        }

        /// <summary>Only the cells that a long, thin sweep really passes through.</summary>
        void CollectAlong(Vec3 a, Vec3 b, float r, ColliderFlags skip)
        {
            Vec3 lo = Vec3.Min(a, b) - new Vec3(r, r, r), hi = Vec3.Max(a, b) + new Vec3(r, r, r);
            if ((hi.x - lo.x) * (hi.z - lo.z) < Cell * Cell * 6) { Collect(lo, hi, skip); return; }
            found.Clear(); stamp++;
            float dx = b.x - a.x, dz = b.z - a.z;
            for (int cx = CellOf(lo.x); cx <= CellOf(hi.x); cx++)
            {
                float z0 = lo.z, z1 = hi.z;
                if (Math.Abs(dx) > 1e-4f)
                {
                    float t0 = Mathx.Clamp01((cx * Cell - r - a.x) / dx), t1 = Mathx.Clamp01(((cx + 1) * Cell + r - a.x) / dx);
                    float za = a.z + dz * t0, zb = a.z + dz * t1;
                    z0 = Math.Min(za, zb) - r; z1 = Math.Max(za, zb) + r;
                }
                for (int cz = CellOf(z0); cz <= CellOf(z1); cz++)
                    if (grid.TryGetValue(Key(cx, cz), out var list)) Sift(list, lo, hi, skip);
            }
        }

        /// <summary>
        /// Moves a ball from a to b and stops at the first thing in its way. Every shape is convex, so its distance along the path is a convex
        /// function: Newton's step never jumps past the first touch, and a ball already moving away can never come back.
        /// </summary>
        public bool SphereCast(Vec3 a, Vec3 b, float r, out Hit hit, ColliderFlags skip = 0, Solid ignore = null)
        {
            hit = default;
            Vec3 d = b - a; float len = d.Length;
            if (len < 1e-7f) return false;
            Vec3 dir = d / len;
            CollectAlong(a, b, r, skip);
            float best = len; bool any = false;
            for (int i = 0; i < found.Count; i++)
            {
                Solid s = found[i]; if (s == ignore) continue;
                float t = 0;
                for (int k = 0; k < 20; k++)
                {
                    float dist = s.Distance(a + dir * t, out Vec3 n) - r, slope = Vec3.Dot(dir, n);
                    if (slope > -1e-5f) break;
                    if (dist < 0.0004f)
                    {
                        if (t < best || !any) { best = Math.Min(t, best); any = true; hit.solid = s; hit.normal = n; }
                        break;
                    }
                    t += dist / -slope;
                    if (t >= best) break;
                }
            }
            if (!any) return false;
            hit.distance = best; hit.position = a + dir * best;
            return true;
        }

        public bool Raycast(Vec3 a, Vec3 b, out Hit hit, ColliderFlags skip = 0, Solid ignore = null) => SphereCast(a, b, 0, out hit, skip, ignore);

        /// <summary>True when nothing that blocks the eye stands between a and b.</summary>
        public bool CanSee(Vec3 a, Vec3 b) => !SphereCast(a, b, 0, out _, ColliderFlags.SeeThrough | ColliderFlags.Minor);

        /// <summary>How many metres of solid matter sound has to get through on the straight line.</summary>
        public float Obstruction(Vec3 a, Vec3 b)
        {
            Vec3 d = b - a; float len = d.Length; if (len < 0.01f) return 0;
            Vec3 dir = d / len; float sum = 0;
            CollectAlong(a, b, 0, ColliderFlags.Minor);
            for (int i = 0; i < found.Count; i++)
            {
                Solid s = found[i]; if (s.capsule) continue;
                float t0 = 0, t1 = len; Vec3 o = a - s.center; bool miss = false;
                for (int k = 0; k < 3 && !miss; k++)
                {
                    Vec3 axis = k == 0 ? s.ax : k == 1 ? s.ay : s.az; float h = k == 0 ? s.half.x : k == 1 ? s.half.y : s.half.z;
                    float p = Vec3.Dot(o, axis), v = Vec3.Dot(dir, axis);
                    if (Math.Abs(v) < 1e-6f) { if (Math.Abs(p) > h) miss = true; continue; }
                    float u0 = (-h - p) / v, u1 = (h - p) / v; if (u0 > u1) { float q = u0; u0 = u1; u1 = q; }
                    t0 = Math.Max(t0, u0); t1 = Math.Min(t1, u1); if (t0 > t1) miss = true;
                }
                if (!miss) sum += Math.Min(0.5f, t1 - t0) * (s.Has(ColliderFlags.SeeThrough) ? 0.4f : 1);
            }
            return sum;
        }

        /// <summary>Distance to the nearest surface, up to range. Negative inside a solid.</summary>
        public float Distance(Vec3 p, float range, out Solid nearest, out Vec3 normal, ColliderFlags skip = 0)
        {
            var e = new Vec3(range, range, range);
            Collect(p - e, p + e, skip);
            float best = range; nearest = null; normal = Vec3.Up;
            for (int i = 0; i < found.Count; i++)
            {
                float d = found[i].Distance(p, out Vec3 n);
                if (d < best) { best = d; nearest = found[i]; normal = n; }
            }
            return best;
        }

        public bool Free(Vec3 p, float r, ColliderFlags skip = 0) => Distance(p, r, out _, out _, skip) >= r;

        /// <summary>Pushes a ball out of everything it overlaps. Returns true if it had to move. touched receives every contact.</summary>
        public bool PushOut(ref Vec3 p, float r, List<Hit> touched = null, ColliderFlags skip = 0)
        {
            bool moved = false; const float skin = 0.0005f;
            var e = new Vec3(r + 0.2f, r + 0.2f, r + 0.2f);
            Collect(p - e, p + e, skip);
            if (found.Count == 0) return false;
            for (int pass = 0; pass < 6; pass++)
            {
                float worst = -skin * 0.5f; Solid s = null; Vec3 n = Vec3.Zero;
                for (int i = 0; i < found.Count; i++)
                {
                    float d = found[i].Distance(p, out Vec3 m) - r;
                    if (d < worst) { worst = d; s = found[i]; n = m; }
                }
                if (s == null) break;
                p += n * (-worst + skin); moved = true;
                touched?.Add(new Hit { solid = s, normal = n, position = p, distance = worst });
            }
            return moved;
        }

        /// <summary>Lets everything near a point be looked at without a list of its own.</summary>
        public void Near(Vec3 p, float range, List<Solid> into, ColliderFlags skip = 0)
        {
            var e = new Vec3(range, range, range);
            Collect(p - e, p + e, skip); into.Clear(); into.AddRange(found);
        }

        public WaterVolume WaterAt(Vec3 p)
        {
            for (int i = 0; i < water.Count; i++)
            {
                WaterVolume w = water[i];
                if (p.x > w.min.x && p.x < w.max.x && p.z > w.min.z && p.z < w.max.z && p.y > w.min.y - 1 && p.y < w.max.y + 1) return w;
            }
            return null;
        }
    }
}
