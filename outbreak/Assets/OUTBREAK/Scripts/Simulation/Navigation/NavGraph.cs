using System;
using System.Collections.Generic;
using System.IO;

namespace Outbreak.Simulation
{
    public enum EdgeKind : byte { Walk, Hop, Drop, Climb, Swim }

    public struct NavEdge { public int to; public EdgeKind kind; public short device; public float cost; }

    public struct NavNode
    {
        public Vec3 position;
        public short room;
        /// <summary>Free space around and above, up to 2 m. Decides who fits.</summary>
        public float clear, headroom;
        /// <summary>How brightly it is lit with the mains on, and on batteries only. 1 is a well-lit room.</summary>
        public float mains, emergency, always;
        public bool water;
        internal int first, count, upFirst, upCount;
    }

    /// <summary>
    /// Where bodies can stand and how to get from one place to the next. Sampled from the real collision, so a map change can never leave the
    /// creatures walking into a wall that somebody moved.
    /// </summary>
    public sealed class NavGraph
    {
        public const float Cell = 0.4f;
        public const float StepUp = 0.5f, HopUp = 1.35f, MaxDrop = 5.2f;
        public NavNode[] nodes = new NavNode[0];
        public NavEdge[] edges = new NavEdge[0];
        readonly Dictionary<long, List<int>> columns = new Dictionary<long, List<int>>();

        public int Count => nodes.Length;
        public ReadOnlySpan<NavEdge> Edges(int node) => new ReadOnlySpan<NavEdge>(edges, nodes[node].first, nodes[node].count);

        /// <summary>The ways up that only something with claws can take: every drop, in reverse.</summary>
        NavEdge[] claws = new NavEdge[0];
        public ReadOnlySpan<NavEdge> Claws(int node) => new ReadOnlySpan<NavEdge>(claws, nodes[node].upFirst, nodes[node].upCount);
        void Reverse()
        {
            var up = new List<(int from, NavEdge e)>(); for (int i = 0; i < nodes.Length; i++) foreach (NavEdge e in Edges(i)) if (e.kind == EdgeKind.Drop) up.Add((e.to, new NavEdge { to = i, kind = EdgeKind.Climb, device = e.device, cost = (nodes[i].position.y - nodes[e.to].position.y) * 0.95f + Vec3.FlatDistance(nodes[i].position, nodes[e.to].position) + 0.8f }));
            up.Sort((a, b) => a.from.CompareTo(b.from)); claws = new NavEdge[up.Count]; for (int k = 0; k < up.Count; k++) { claws[k] = up[k].e; ref NavNode n = ref nodes[up[k].from]; if (n.upCount++ == 0) n.upFirst = k; }
        }

        static long Key(int x, int z) => (long)(x + 4096) << 20 | (uint)(z + 4096);
        static int Index(float v) => (int)Math.Floor(v / Cell);

        /// <summary>The nearest node to a point that is not on another storey.</summary>
        public int Nearest(Vec3 p, float range = 2.4f, float up = 1.1f, float down = 2.6f)
        {
            int cx = Index(p.x), cz = Index(p.z), best = -1, rings = (int)Math.Ceiling(range / Cell); float bestD = float.MaxValue;
            for (int ring = 0; ring <= rings; ring++)
            {
                if (best >= 0 && ring * Cell > bestD + Cell) break;
                for (int x = -ring; x <= ring; x++)
                    for (int z = -ring; z <= ring; z++)
                    {
                        if (Math.Max(Math.Abs(x), Math.Abs(z)) != ring || !columns.TryGetValue(Key(cx + x, cz + z), out var list)) continue;
                        foreach (int i in list)
                        {
                            Vec3 q = nodes[i].position; float dy = q.y - p.y; if (dy > up || dy < -down) continue;
                            float d = Vec3.FlatDistance(p, q) + Math.Abs(dy + 0.6f) * 0.55f; if (d < bestD) { bestD = d; best = i; }
                        }
                    }
            }
            return best;
        }

        /// <summary>Every node from which something at that place is within arm's reach.</summary>
        public void Around(Vec3 p, float range, float up, float down, List<int> into)
        {
            into.Clear(); int r = (int)Math.Ceiling(range / Cell), cx = Index(p.x), cz = Index(p.z);
            for (int x = -r; x <= r; x++) for (int z = -r; z <= r; z++) if (columns.TryGetValue(Key(cx + x, cz + z), out var list)) foreach (int i in list) { Vec3 q = nodes[i].position; float dy = q.y - p.y; if (dy <= up && dy >= -down && Vec3.FlatDistance(q, p) <= range) into.Add(i); }
        }

        // ---- building

        public static NavGraph Build(LevelDef level, bool prune = true)
        {
            CollisionWorld w = level.BuildWorld(out Solid[] panels);
            foreach (Solid s in panels) if (s != null && !s.role.Equals("raft")) s.enabled = false;
            var g = new NavGraph(); var nodes = new List<NavNode>();
            const ColliderFlags skip = ColliderFlags.Minor;
            var seen = new HashSet<long>();
            foreach (Room room in level.rooms)
            {
                Box b = room.box; const float m = LevelBuilder.Wall + 0.05f;
                for (int ix = Index(b.min.x - m); ix <= Index(b.max.x + m); ix++)
                    for (int iz = Index(b.min.z - m); iz <= Index(b.max.z + m); iz++)
                    {
                        float x = (ix + 0.5f) * Cell, z = (iz + 0.5f) * Cell; long key = Key(ix, iz);
                        float y = b.max.y - 0.12f, floor = b.min.y - 0.3f;
                        for (int guard = 0; guard < 160 && y > floor; guard++)
                        {
                            if (!w.Free(new Vec3(x, y, z), 0.1f, skip)) { y -= 0.1f; continue; }
                            if (!w.SphereCast(new Vec3(x, y, z), new Vec3(x, floor, z), 0.1f, out Hit hit, skip)) break;
                            float top = hit.position.y - 0.1f; y = hit.position.y - 0.25f;
                            if (hit.normal.y < 0.7f) continue;
                            var stand = new Vec3(x, top, z);
                            if (!w.Free(stand + Vec3.Up * 0.27f, 0.2f, skip) || !w.Free(stand + Vec3.Up * 0.5f, 0.18f, skip)) continue;
                            if (hit.solid.role == "rail" || hit.solid.role == "hideaway" || hit.solid.role == "wall" && !level.portals.Exists(o => new Box(o.center - o.size / 2, o.center + o.size / 2).Contains(stand + Vec3.Up * 0.3f, 0.05f))) continue;   // the top of a wall is no road, a window sill is
                            if (!g.columns.TryGetValue(key, out var list)) g.columns[key] = list = new List<int>();
                            bool same = false; foreach (int i in list) if (Math.Abs(nodes[i].position.y - top) < 0.25f) same = true;
                            if (same) continue;
                            float head = w.SphereCast(stand + Vec3.Up * 0.3f, stand + Vec3.Up * 2.2f, 0.15f, out Hit roof, skip) ? roof.distance + 0.45f : 2.4f;
                            float clear = 0.2f; for (float r = 0.3f; r <= 0.9f; r += 0.1f) { if (!w.Free(stand + Vec3.Up * (r + 0.12f), r, skip)) break; clear = r; }
                            Room at = level.RoomAt(stand + Vec3.Up * 0.3f) ?? room; WaterVolume pool = w.WaterAt(stand + Vec3.Up * 0.2f);
                            if (pool != null && top < pool.level - 0.9f) continue;       // the bottom of the pool: one swims above it instead
                            list.Add(nodes.Count); nodes.Add(new NavNode { position = stand, room = (short)at.id, headroom = head, clear = clear });
                        }
                    }
            }
            foreach (WaterVolume v in w.water)
                for (int ix = Index(v.min.x) + 1; ix < Index(v.max.x); ix++)
                    for (int iz = Index(v.min.z) + 1; iz < Index(v.max.z); iz++)
                    {
                        var p = new Vec3((ix + 0.5f) * Cell, v.level - 0.55f, (iz + 0.5f) * Cell); if (!w.Free(p + Vec3.Up * 0.3f, 0.25f, skip)) continue;
                        Room at = level.RoomAt(p); if (at == null) continue; long key = Key(ix, iz); if (!g.columns.TryGetValue(key, out var list)) g.columns[key] = list = new List<int>();
                        bool taken = false; foreach (int i in list) if (Math.Abs(nodes[i].position.y - p.y) < 0.8f) taken = true; if (taken) continue;
                        list.Add(nodes.Count); nodes.Add(new NavNode { position = p, room = (short)at.id, headroom = 2.4f, clear = 0.5f, water = true });
                    }
            g.nodes = nodes.ToArray(); g.Connect(level, w, panels); if (prune) g.Prune(level); g.Reverse(); g.Illuminate(level, w); return g;
        }

        void Connect(LevelDef level, CollisionWorld w, Solid[] panels)
        {
            var all = new List<NavEdge>[nodes.Length]; for (int i = 0; i < all.Length; i++) all[i] = new List<NavEdge>(8);
            const ColliderFlags skip = ColliderFlags.Minor;
            void Add(int a, int b, EdgeKind k, float cost, Vec3 via)
            {
                for (int i = 0; i < all[a].Count; i++) if (all[a][i].to == b) { if (all[a][i].cost > cost) all[a][i] = Make(a, b, k, cost, via); return; }
                all[a].Add(Make(a, b, k, cost, via));
            }
            NavEdge Make(int a, int b, EdgeKind k, float cost, Vec3 via)
            {
                short dev = -1; Vec3 p = nodes[a].position + Vec3.Up * 0.45f, q = nodes[b].position + Vec3.Up * 0.45f;
                foreach (Solid s in panels) if (s != null && level.devices[s.device].kind != DeviceKind.Platform && (Through(s, p, via) || Through(s, via, q))) { dev = (short)s.device; break; }
                return new NavEdge { to = b, kind = k, cost = cost, device = dev };
            }
            for (int i = 0; i < nodes.Length; i++)
            {
                Vec3 p = nodes[i].position; int ix = Index(p.x), iz = Index(p.z);
                for (int dx = -1; dx <= 1; dx++)
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        if (columns.TryGetValue(Key(ix + dx, iz + dz), out var next))
                            foreach (int j in next)
                            {
                                Vec3 q = nodes[j].position; float dy = q.y - p.y, d = Vec3.Distance(p, q);
                                bool wet = nodes[i].water || nodes[j].water;
                                if (Math.Abs(dy) <= StepUp && !(wet && dy > 0.3f))
                                {
                                    float lift = 0.32f + Math.Max(0, Math.Abs(dy)); Vec3 a = p + Vec3.Up * (dy > 0 ? lift : 0.32f), c = q + Vec3.Up * (dy < 0 ? lift : 0.32f);
                                    if (!w.SphereCast(p + Vec3.Up * 0.3f, a, 0.17f, out _, skip) && !w.SphereCast(a, c, 0.17f, out _, skip)) Add(i, j, wet ? EdgeKind.Swim : EdgeKind.Walk, d * (wet ? 2.2f : 1) + Math.Abs(dy) * 0.5f, a);
                                }
                                else if (dy > 0 && dy <= HopUp + (nodes[i].water ? 0.75f : 0))
                                {   // up onto a crate, over a sill
                                    Vec3 a = p + Vec3.Up * (dy + 0.4f), c = q + Vec3.Up * 0.4f;
                                    if (!w.SphereCast(p + Vec3.Up * 0.3f, a, 0.17f, out _, skip) && !w.SphereCast(a, c, 0.17f, out _, skip)) { Add(i, j, EdgeKind.Hop, d + 0.8f + dy, a); Add(j, i, EdgeKind.Hop, d + 0.4f, c); }
                                }
                            }
                    }
                // over the edge, or over something low such as a railing or a barricade
                if (nodes[i].water) continue;
                foreach ((int sx, int sz) in Spokes)
                {
                    Vec3 dir = new Vec3(sx, 0, sz).Normalized; float edge = 0.8f;
                    foreach (int reach in new[] { 2, 3 })
                    {
                        if (!columns.TryGetValue(Key(ix + sx * reach, iz + sz * reach), out var far)) continue; bool linked = false;
                        foreach (int j in far)
                        {
                            Vec3 q = nodes[j].position; float dy = q.y - p.y; if (dy > 0.6f || dy < -MaxDrop || nodes[j].water && dy < -MaxDrop - 1) continue;
                            if (dy > -0.6f && Reachable(all, i, j)) { linked = true; continue; }
                            float over = 1.32f; Vec3 a = p + Vec3.Up * over, c = q.WithY(p.y + over); if (dy > 0) { a.y += dy; c.y += dy; }
                            if (w.SphereCast(p + Vec3.Up * 0.3f, a, 0.17f, out _, skip) || w.SphereCast(a, c, 0.17f, out _, skip) || w.SphereCast(c, q + Vec3.Up * 0.35f, 0.17f, out _, skip)) continue;
                            if (dy < -0.6f) Add(i, j, EdgeKind.Drop, Vec3.FlatDistance(p, q) + 1.2f - dy * 0.35f, a);
                            else { Add(i, j, EdgeKind.Hop, Vec3.FlatDistance(p, q) + 1.4f, a); Add(j, i, EdgeKind.Hop, Vec3.FlatDistance(p, q) + 1.4f, c); }
                            linked = true;
                        }
                        if (linked) break; edge += Cell;
                    }
                }
            }
            // ladders, pipes, vines and chains
            foreach (Solid s in w.Solids)
            {
                if (!s.Has(ColliderFlags.Climbable) || s.Has(ColliderFlags.Moving) || s.role == "rail" || s.role == "tray" || s.role == "beam") continue;
                float height = s.Max.y - s.Min.y; if (height < 1.3f || Math.Max(s.Max.x - s.Min.x, s.Max.z - s.Min.z) > 3) continue;
                var low = new List<int>(); var high = new List<int>(); float r = Math.Max(s.Max.x - s.Min.x, s.Max.z - s.Min.z) * 0.5f + 1.1f;
                for (int ix = Index(s.center.x - r); ix <= Index(s.center.x + r); ix++)
                    for (int iz = Index(s.center.z - r); iz <= Index(s.center.z + r); iz++)
                        if (columns.TryGetValue(Key(ix, iz), out var list))
                            foreach (int i in list)
                            {
                                Vec3 p = nodes[i].position; if (p.y > s.Min.y - 0.6f && p.y < s.Min.y + 1f || nodes[i].water && s.Min.y < p.y && p.y < s.Min.y + 5) low.Add(i); else if (p.y > s.Min.y + 1.3f && p.y < s.Max.y + 0.35f) high.Add(i);
                            }
                Vec3 Near(int i) { s.Distance(nodes[i].position + Vec3.Up * 0.5f, out Vec3 n); return nodes[i].position + Vec3.Up * 0.5f; }
                bool Open(int i, float y) { Vec3 p = Near(i); Vec3 at = s.center.WithY(p.y); Vec3 off = (p - at).Flat.Normalized * 0.32f + at; return !w.SphereCast(p, off, 0.14f, out _, skip, s) && !w.SphereCast(off, off.WithY(y + 0.5f), 0.14f, out _, skip, s); }
                low.Sort((a, b) => Vec3.FlatDistance(nodes[a].position, s.center).CompareTo(Vec3.FlatDistance(nodes[b].position, s.center))); high.Sort((a, b) => Vec3.FlatDistance(nodes[a].position, s.center).CompareTo(Vec3.FlatDistance(nodes[b].position, s.center)));
                int made = 0;
                foreach (int a in low)
                {
                    foreach (int b in high)
                    {
                        float ya = nodes[a].position.y, yb = nodes[b].position.y; if (!Open(a, yb)) break; Vec3 pb = nodes[b].position + Vec3.Up * 0.5f;
                        Vec3 at = s.center.WithY(pb.y) + (nodes[a].position - s.center).Flat.Normalized * 0.32f;
                        if (w.SphereCast(at, at + Vec3.Up * 0.35f, 0.12f, out _, skip, s) || w.SphereCast(at + Vec3.Up * 0.35f, pb + Vec3.Up * 0.35f, 0.12f, out _, skip, s)) continue;
                        float cost = (yb - ya) * 1.1f + Vec3.FlatDistance(nodes[a].position, nodes[b].position) + 0.6f; Add(a, b, EdgeKind.Climb, cost, at); Add(b, a, EdgeKind.Climb, cost * 0.8f, at); if (++made > 7) break;
                    }
                    if (made > 7) break;
                }
            }
            var flat = new List<NavEdge>(nodes.Length * 8);
            for (int i = 0; i < nodes.Length; i++) { nodes[i].first = flat.Count; nodes[i].count = all[i].Count; flat.AddRange(all[i]); }
            edges = flat.ToArray();
        }

        /// <summary>Drops the places nobody can get to, or never get back from: the top of a fume hood, the inside of a crate stack.</summary>
        void Prune(LevelDef level)
        {
            List<Spot> starts = level.Spots(SpotKind.Survivor); int home = Nearest(starts.Count > 0 ? starts[0].position : level.rooms[0].box.Center, 5, 5, 9); if (home < 0) return;
            var back = new List<int>[nodes.Length]; for (int i = 0; i < back.Length; i++) back[i] = new List<int>(8);
            for (int i = 0; i < nodes.Length; i++) for (int k = nodes[i].first; k < nodes[i].first + nodes[i].count; k++) back[edges[k].to].Add(i);
            bool[] Spread(bool forward, int from)
            {
                var hit = new bool[nodes.Length]; var q = new Queue<int>(); q.Enqueue(from); hit[from] = true;
                while (q.Count > 0) { int i = q.Dequeue(); if (forward) { for (int k = nodes[i].first; k < nodes[i].first + nodes[i].count; k++) if (!hit[edges[k].to]) { hit[edges[k].to] = true; q.Enqueue(edges[k].to); } } else foreach (int j in back[i]) if (!hit[j]) { hit[j] = true; q.Enqueue(j); } }
                return hit;
            }
            bool[] there = Spread(true, home), again = Spread(false, home); for (int i = 0; i < there.Length; i++) there[i] &= again[i];
            foreach (Spot s in level.Spots(SpotKind.Alpha))
            {   // a place behind glass, where something walks that never comes out
                int far = Nearest(s.position, 2, 2, 4); if (far < 0 || there[far]) continue; bool[] f = Spread(true, far), r = Spread(false, far); for (int i = 0; i < there.Length; i++) there[i] |= f[i] && r[i];
            }
            var map = new int[nodes.Length]; var keep = new List<NavNode>(); var kept = new List<NavEdge>();
            for (int i = 0; i < nodes.Length; i++) map[i] = -1; int c = 0; for (int i = 0; i < nodes.Length; i++) if (there[i]) map[i] = c++;
            for (int i = 0; i < nodes.Length; i++)
            {
                if (map[i] < 0) continue; NavNode n = nodes[i]; int first = kept.Count;
                for (int k = n.first; k < n.first + n.count; k++) { NavEdge e = edges[k]; if (map[e.to] < 0) continue; e.to = map[e.to]; kept.Add(e); }
                n.first = first; n.count = kept.Count - first; keep.Add(n);
            }
            nodes = keep.ToArray(); edges = kept.ToArray(); columns.Clear();
            for (int i = 0; i < nodes.Length; i++) { long key = Key(Index(nodes[i].position.x), Index(nodes[i].position.z)); if (!columns.TryGetValue(key, out var list)) columns[key] = list = new List<int>(); list.Add(i); }
        }

        static readonly (int, int)[] Spokes = { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) };

        static bool Reachable(List<NavEdge>[] all, int a, int b)
        {   // already joined in two steps or fewer: no need for a leap
            foreach (NavEdge e in all[a]) { if (e.to == b) return true; if (e.kind == EdgeKind.Walk) foreach (NavEdge f in all[e.to]) if (f.to == b && f.kind == EdgeKind.Walk) return true; }
            return false;
        }

        static bool Through(Solid s, Vec3 a, Vec3 b)
        {
            Vec3 lo = s.Min - new Vec3(0.12f, 0.12f, 0.12f), hi = s.Max + new Vec3(0.12f, 0.12f, 0.12f), d = b - a; float t0 = 0, t1 = 1;
            for (int k = 0; k < 3; k++)
            {
                float p = k == 0 ? a.x : k == 1 ? a.y : a.z, v = k == 0 ? d.x : k == 1 ? d.y : d.z, l = k == 0 ? lo.x : k == 1 ? lo.y : lo.z, h = k == 0 ? hi.x : k == 1 ? hi.y : hi.z;
                if (Math.Abs(v) < 1e-6f) { if (p < l || p > h) return false; continue; }
                float u0 = (l - p) / v, u1 = (h - p) / v; if (u0 > u1) { float q = u0; u0 = u1; u1 = q; }
                t0 = Math.Max(t0, u0); t1 = Math.Min(t1, u1); if (t0 > t1) return false;
            }
            return true;
        }

        void Illuminate(LevelDef level, CollisionWorld w)
        {
            for (int i = 0; i < nodes.Length; i++)
            {
                Vec3 p = nodes[i].position + Vec3.Up * 0.55f; float mains = 0, emergency = 0, always = 0;
                foreach (LightDef l in level.lights)
                {
                    if (l.power <= 0) continue; Vec3 d = l.position - p; float sq = d.SqrLength; if (sq > l.range * l.range) continue;
                    float cone = l.kind == LightKind.Spot || l.kind == LightKind.Emergency ? Mathx.Clamp01(-Vec3.Dot(d.Normalized, l.direction) * 1.6f) : 1; if (cone <= 0) continue;
                    if (!w.CanSee(p, l.position + l.direction * 0.08f)) continue;
                    float v = l.power * cone / (4 + sq) * 0.16f * (1 - l.flicker * 0.3f);
                    if (l.circuit == Circuit.Mains) mains += v; else if (l.circuit == Circuit.Emergency) emergency += v; else always += v;
                }
                nodes[i].mains = Math.Min(1.5f, mains); nodes[i].emergency = Math.Min(1.5f, emergency); nodes[i].always = Math.Min(1.5f, always);
            }
        }

        // ---- keeping it, so a headset does not have to work it out again

        const int Magic = 0x4E41560A;
        public void Save(Stream stream)
        {
            var o = new BinaryWriter(stream); o.Write(Magic); o.Write(nodes.Length); o.Write(edges.Length);
            foreach (NavNode n in nodes) { o.Write(n.position.x); o.Write(n.position.y); o.Write(n.position.z); o.Write(n.room); o.Write((byte)(n.clear * 100)); o.Write((byte)(n.headroom * 100)); o.Write((byte)(n.mains * 170)); o.Write((byte)(n.emergency * 170)); o.Write((byte)(n.always * 170)); o.Write(n.water); o.Write((byte)n.count); }
            foreach (NavEdge e in edges) { o.Write(e.to); o.Write((byte)e.kind); o.Write(e.device); o.Write((ushort)Math.Min(65535, e.cost * 1000)); }
            o.Flush();
        }

        public static NavGraph Load(Stream stream)
        {
            var i = new BinaryReader(stream); if (i.ReadInt32() != Magic) throw new InvalidDataException("Not a navigation file"); var g = new NavGraph { nodes = new NavNode[i.ReadInt32()] }; g.edges = new NavEdge[i.ReadInt32()]; int first = 0;
            for (int k = 0; k < g.nodes.Length; k++)
            {
                NavNode n = default; n.position = new Vec3(i.ReadSingle(), i.ReadSingle(), i.ReadSingle()); n.room = i.ReadInt16(); n.clear = i.ReadByte() / 100f; n.headroom = i.ReadByte() / 100f; n.mains = i.ReadByte() / 170f; n.emergency = i.ReadByte() / 170f; n.always = i.ReadByte() / 170f; n.water = i.ReadBoolean(); n.first = first; n.count = i.ReadByte(); first += n.count; g.nodes[k] = n;
                long key = Key(Index(n.position.x), Index(n.position.z)); if (!g.columns.TryGetValue(key, out var list)) g.columns[key] = list = new List<int>(); list.Add(k);
            }
            for (int k = 0; k < g.edges.Length; k++) g.edges[k] = new NavEdge { to = i.ReadInt32(), kind = (EdgeKind)i.ReadByte(), device = i.ReadInt16(), cost = i.ReadUInt16() / 1000f };
            g.Reverse(); return g;
        }
    }
}
