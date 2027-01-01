using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// What the rooms take on while one plays: water that lies, ripples and dries, growth that creeps over the walls round every node, the shadows of
    /// whatever moves, and currents that run along a surface. It ends as a handful of round places that the room shader reads. None of it decides anything.
    /// </summary>
    public sealed class Traces
    {
        public const int Spots = 8, Shades = 5; const float Water = 1, Growth = 2;
        /// <summary>Round places in the rooms: where and how far, and what: kind (1 wet, 2 grown over), how much (0..1), its beat (since the last drop; or the phase of its pulse), seed.</summary>
        public readonly Vec4[] spotAt = new Vec4[Spots], spotIs = new Vec4[Spots]; public int spots;
        /// <summary>Shadows: the middle of a body and how thick it is; the way to the light, as long as the shadow is dark, and how much flatter it is than tall.</summary>
        public readonly Vec4[] shadeAt = new Vec4[Shades], shadeTo = new Vec4[Shades]; public int shades;

        public sealed class Pool { public Vec3 at; public float radius, amount, dries, age = 9, next, height; public bool drips; }
        sealed class Node { public float value, beat, flinch, near; } struct Crawl { public Vec3 at, way, up; public float life, next; }
        struct Rank { public Vec4 at, what; public float rank; }
        public readonly List<Pool> pools = new List<Pool>(); Node[] nodes = new Node[0]; readonly List<Crawl> crawls = new List<Crawl>(); readonly Rank[] ranks = new Rank[48]; int ranked; readonly Vec3[] to = new Vec3[Stage.Bodies]; readonly float[] wet = new float[3], wade = new float[MatchState.Actors], step = new float[MatchState.Actors];
        readonly Particles air; readonly Remains marks; MatchWorld place; Rng rng = new Rng(3301); public Action<string, Vec3, float, float, float> heard = (s, at, loud, far, pitch) => { };
        public Traces(Particles air, Remains marks) { this.air = air; this.marks = marks; }

        public void Enter(MatchWorld w)
        {
            place = w; pools.Clear(); crawls.Clear(); spots = shades = 0; nodes = new Node[w.level.devices.Count]; Array.Clear(to, 0, to.Length); Array.Clear(wet, 0, wet.Length); Array.Clear(wade, 0, wade.Length); foreach (DeviceDef d in w.level.devices) if (d.kind == DeviceKind.GrowthNode) nodes[d.id] = new Node(); var r = new Rng((uint)(w.level.rooms.Count * 97 + w.level.solids.Count));
            foreach (Room room in w.level.rooms)
            {
                float how = room.style switch { RoomStyle.Tunnel => 0.055f, RoomStyle.Industrial => 0.022f, RoomStyle.Freight => 0.016f, RoomStyle.Cold => 0.03f, RoomStyle.Garden => 0.035f, RoomStyle.Overgrown => 0.03f, RoomStyle.Quarters => 0.012f, RoomStyle.Relay => 0.012f, _ => 0 }; Vec3 size = room.box.Size; int want = Math.Min(3, (int)(size.x * size.z * how + 0.6f)); if (how == 0) continue;
                for (int i = 0; i < want * 6 && want > 0 && pools.Count < 26; i++) { Vec3 at = new Vec3(r.Range(room.box.min.x + 0.5f, room.box.max.x - 0.5f), room.box.min.y + 1, r.Range(room.box.min.z + 0.5f, room.box.max.z - 0.5f)); float size_ = r.Range(0.55f, 1.15f); if (!w.world.Raycast(at, at + Vec3.Down * 1.4f, out Hit f, ColliderFlags.Minor) || f.normal.y < 0.95f || f.solid.device >= 0 || f.solid.surface == SurfaceType.Grating || w.world.WaterAt(f.position) != null || !w.world.Raycast(at, at + Vec3.Up * 9, out Hit c, ColliderFlags.Minor) || c.position.y - f.position.y < 1.6f) continue; pools.Add(new Pool { at = f.position, radius = size_, amount = r.Range(0.75f, 1), drips = true, height = c.position.y - f.position.y - 0.03f, next = r.Range(0f, 3f) }); want--; }
            }
        }

        // ---- water

        /// <summary>Water falls here, and lies for a while. Close to other water it only makes that larger.</summary>
        public void Wet(Vec3 at, float radius, float amount, float seconds)
        {
            if (place == null || !place.world.Raycast(at + Vec3.Up * 0.1f, at + Vec3.Down * 2.5f, out Hit h, ColliderFlags.Minor) || h.normal.y < 0.8f || place.world.WaterAt(h.position) != null) return; foreach (Pool o in pools) if (Vec3.Distance(o.at, h.position) < o.radius * 0.7f) { o.age = 0; if (!o.drips) { o.amount = Math.Min(1, o.amount + amount * 0.4f); o.radius = Math.Min(1.3f, o.radius + radius * 0.12f); } return; }
            if (pools.Count >= 40) { int worst = -1; for (int i = 0; i < pools.Count; i++) if (!pools[i].drips && (worst < 0 || pools[i].amount < pools[worst].amount)) worst = i; if (worst < 0) return; pools.RemoveAt(worst); } pools.Add(new Pool { at = h.position, radius = radius, amount = amount, dries = amount / seconds, age = 0 });
        }
        public bool IsWet(Vec3 at) { foreach (Pool p in pools) if (p.amount > 0.25f && Math.Abs(p.at.y - at.y) < 0.4f && Vec3.FlatDistance(p.at, at) < p.radius * 0.8f) return true; return false; }
        /// <summary>One's own hands: they get wet, they leave that behind, and they stir what lies there.</summary>
        public void Moved(in MoveEvent e)
        {
            if (place == null) return; int h = e.hand < 0 ? 2 : e.hand; if (e.kind == MoveEventKind.Splash || e.kind == MoveEventKind.Stroke) { wet[h] = 14; return; } if (e.kind != MoveEventKind.Touch && e.kind != MoveEventKind.Land) return;
            foreach (Pool p in pools) if (p.amount > 0.25f && e.normal.y > 0.6f && Math.Abs(p.at.y - e.position.y) < 0.2f && Vec3.FlatDistance(p.at, e.position) < p.radius * 0.8f) { p.age = 0; wet[h] = Math.Max(wet[h], 5); air.Trod(e.position, Vec3.Zero, SurfaceType.WetConcrete, Mathx.Clamp01(e.speed / 6)); if (e.speed > 1) heard("hand_wet", e.position, Mathx.Clamp01(e.speed / 7) * 0.6f, 16, 1); return; }
            if (wet[h] <= 0 || e.device >= 0) return; float k = Mathx.Clamp01(wet[h] / 8); wet[h] -= 1.6f; if (h == 2) Wet(e.position, 0.35f, 0.5f * k, 20); else marks.Damp(e.position, e.normal, 27, 0.11f, k);
        }

        // ---- currents

        /// <summary>A current looks for its way along what it has struck. Water carries it further.</summary>
        public void Run(Vec3 at, int n)
        {
            if (place == null || !Remains.Surface(place, at, out Hit h)) return; if (IsWet(h.position)) { n += 3; foreach (Pool p in pools) if (Vec3.FlatDistance(p.at, h.position) < p.radius) p.age = 0; } for (int i = 0; i < n && crawls.Count < 14; i++) { float a = rng.Range(0, Mathx.Tau); Vec3 x = Vec3.Reject(Math.Abs(h.normal.y) < 0.9f ? Vec3.Up : Vec3.Forward, h.normal).Normalized, y = Vec3.Cross(h.normal, x); crawls.Add(new Crawl { at = h.position, up = h.normal, way = x * (float)Math.Cos(a) + y * (float)Math.Sin(a), life = rng.Range(0.25f, 0.55f) }); }
        }
        void Currents(float dt)
        {
            for (int i = crawls.Count - 1; i >= 0; i--)
            {
                Crawl c = crawls[i]; c.life -= dt; c.next -= dt; if (c.life <= 0) { crawls.RemoveAt(i); continue; } if (c.next <= 0)
                {
                    c.next = 0.045f; c.way = Vec3.Reject(c.way + new Vec3(rng.Range(-0.8f, 0.8f), rng.Range(-0.8f, 0.8f), rng.Range(-0.8f, 0.8f)), c.up).Normalized; Vec3 go = c.at + c.up * 0.05f + c.way * rng.Range(0.10f, 0.24f); if (place.world.Raycast(c.at + c.up * 0.05f, go, out Hit w, ColliderFlags.Minor)) { c.up = w.normal; go = w.position; } else if (place.world.Raycast(go, go - c.up * 0.25f, out Hit f, ColliderFlags.Minor)) { c.up = f.normal; go = f.position; } else { c.way *= -1; crawls[i] = c; continue; } air.Thread(c.at + c.up * 0.012f, go + c.up * 0.012f); c.at = go;
                }
                crawls[i] = c;
            }
        }

        public void Event(in GameEvent e, MatchState s)
        {
            Vec3 at = e.position; switch (e.kind)
            {
                case EventKind.ArcFired: Run(at, 6); break; case EventKind.ElectricFault: Run(at, 5); break; case EventKind.PulseWave: Run(at, 4); break; case EventKind.Zap: Run(at, e.target >= 0 || e.extra >= 1000 ? 3 : 1); break; case EventKind.PowerOut: case EventKind.SocketWrong: Run(at, 3); break;
                case EventKind.Vapor: if ((Ammo)e.extra == Ammo.Clean || (Ammo)e.extra == Ammo.Slow) Wet(at, 0.7f, 0.6f, 50); break; case EventKind.ShotHit: if (e.target < 0 && place != null && Remains.Surface(place, at, out Hit h)) air.Struck(h.position, h.normal, h.solid.surface, (Ammo)e.extra == Ammo.Bolt ? 1 : 0.6f); break;
                case EventKind.DoorHit: case EventKind.DoorBroken: if (e.target >= 0 && e.target < nodes.Length && nodes[e.target] != null) nodes[e.target].flinch = 1; break; case EventKind.Slam: foreach (Pool p in pools) if (Vec3.Distance(p.at, at) < 6) p.age = 0; break;
            }
        }

        // ---- every frame

        void Offer(Vec3 at, float r, float kind, float amount, float beat, float seed, Vec3 eye) { float d = Vec3.Distance(at, eye) - r; if (d > 16 || amount < 0.02f || ranked >= ranks.Length) return; amount *= Mathx.Clamp01((16 - d) / 3); ranks[ranked++] = new Rank { at = new Vec4(at.x, at.y, at.z, r), what = new Vec4(kind, amount, beat, seed), rank = amount * r / (1 + Math.Max(0, d)) }; }
        public void Update(MatchState s, Vec3 eye, Func<int, bool> seen, BodyShot[] bodies, int most, float dt)
        {
            if (place == null) return; for (int i = 0; i < 3; i++) wet[i] = Math.Max(0, wet[i] - dt); Currents(dt); ranked = 0; bool Shown(Vec3 p) { Room r = place.level.RoomAt(p); return r == null || seen(r.id); }
            for (int i = pools.Count - 1; i >= 0; i--)
            {
                Pool p = pools[i]; p.age += dt; p.amount -= p.dries * dt; if (p.amount <= 0) { pools.RemoveAt(i); continue; } float d = Vec3.Distance(p.at, eye); if (d > 18) continue; if (p.drips && (p.next -= dt) <= 0) { p.next = rng.Range(1.1f, 4.2f); float fall = (float)Math.Sqrt(2 * p.height / 9.8f); Vec3 on = p.at + new Vec3(rng.Range(-0.05f, 0.05f), 0, rng.Range(-0.05f, 0.05f)); if (d < 13) { air.Drip(on + Vec3.Up * p.height, fall); p.age = -fall; } }
                if (p.age >= 0 && p.age - dt < 0 && d < 12) { heard("hand_wet", p.at, 0.12f, 12, rng.Range(1.7f, 2.2f)); air.Trod(p.at, Vec3.Zero, SurfaceType.WetConcrete, 0); } if (Shown(p.at + Vec3.Up * 0.2f)) Offer(p.at, p.radius, Water, p.amount, Math.Max(0, p.age), i, eye);
            }
            if (s != null) { Grown(s, eye, Shown, dt); Waders(s, eye, dt); } spots = 0; for (int k = 0; k < Math.Min(most, Spots); k++) { int best = -1; for (int i = 0; i < ranked; i++) if (ranks[i].rank > 0 && (best < 0 || ranks[i].rank > ranks[best].rank)) best = i; if (best < 0) break; spotAt[k] = ranks[best].at; spotIs[k] = ranks[best].what; ranks[best].rank = 0; spots++; }
            Shadows(bodies, eye, Math.Min(Shades, most), dt);
        }
        void Grown(MatchState s, Vec3 eye, Func<Vec3, bool> shown, float dt)
        {
            for (int i = 0; i < nodes.Length && i < s.devices.Length; i++)
            {
                Node n = nodes[i]; if (n == null) continue; float v = s.devices[i].value; if (v < n.value - 0.002f) n.flinch = Math.Min(1, n.flinch + dt * 3); n.value += (v - n.value) * Mathx.Clamp01(dt * 0.8f); n.flinch = Math.Max(0, n.flinch - dt * 0.4f); if (n.value < 0.02f) continue; Vec3 at = place.level.devices[i].position; float close = 9; foreach (Actor a in s.actors) if (a.InPlay && a.Survivor) close = Math.Min(close, Vec3.Distance(a.pose.head, at));
                n.near += (Mathx.Clamp01((4 - close) / 2.5f) - n.near) * Mathx.Clamp01(dt * 1.5f); n.beat = (n.beat + dt * (1.6f + 3.2f * n.near)) % Mathx.Tau; if (n.near > 0.5f && rng.Chance(dt * 1.2f * n.value)) air.Trod(at + new Vec3(rng.Range(-0.6f, 0.6f), rng.Range(-0.8f, 0.8f), rng.Range(-0.6f, 0.6f)), Vec3.Zero, SurfaceType.Organic, 0.2f); if (shown(at)) Offer(at, 0.9f + 1.9f * n.value + 0.2f * n.near, Growth, n.value * (1 - 0.55f * n.flinch), n.beat, i, eye);
            }
            foreach (Hazard h in s.hazards) if (h.kind == HazardKind.SporePatch && shown(h.position + Vec3.Up * 0.2f)) Offer(h.position, h.radius * 1.25f, Growth, 0.5f * Mathx.Clamp01(h.timer), (h.timer * 1.7f) % Mathx.Tau, h.index + 60, eye);
        }
        /// <summary>Who has been in the water carries it along for a while.</summary>
        void Waders(MatchState s, Vec3 eye, float dt)
        {
            foreach (Actor a in s.actors) { if (!a.InPlay) continue; Vec3 low = a.pose.head + Vec3.Down * (a.creature == Creature.None ? 0.6f : Hitbox.Height(a.creature) * 0.9f); if (place.world.WaterAt(low) != null) { wade[a.index] = 12; continue; } if (wade[a.index] <= 0) continue; wade[a.index] -= dt; step[a.index] += a.pose.velocity.Flat.Length * dt; if (step[a.index] < 0.7f) continue; step[a.index] = 0; if (Vec3.Distance(a.pose.head, eye) < 16 && place.world.Raycast(a.pose.head, a.pose.head + Vec3.Down * 2.4f, out Hit h, ColliderFlags.Minor)) marks.Damp(h.position + a.pose.headRot.Right.Flat * (rng.Chance(0.5f) ? 0.14f : -0.14f), h.normal, 28 + rng.Range(0, 4), 0.13f, Mathx.Clamp01(wade[a.index] / 8)); }
        }
        void Shadows(BodyShot[] bodies, Vec3 eye, int most, float dt)
        {
            shades = 0; for (int i = 0; i < bodies.Length; i++)
            {
                BodyShot b = bodies[i]; if (!b.shown || b.own || b.solid < 0.05f || (int)b.kind >= Familiar.First && b.kind != (Creature)Wild.Wolf) { to[i] = Vec3.Zero; continue; } float L(int k) => b.light[k * 3] * 0.3f + b.light[k * 3 + 1] * 0.6f + b.light[k * 3 + 2] * 0.1f; Vec3 d = new Vec3(L(1) - L(0), L(3) - L(2), L(5) - L(4)); float all = L(0) + L(1) + L(2) + L(3) + L(4) + L(5), one = Mathx.Clamp01(d.Length / (all * 0.33f + 1e-5f)); d.y = Math.Max(d.y, d.Flat.Length * 0.55f + 1e-5f); d = d.Normalized * (0.35f + 0.45f * one); to[i] = to[i] == Vec3.Zero ? d : Vec3.Lerp(to[i], d, Mathx.Clamp01(dt * 5));
                float far = Vec3.Distance(b.at, eye); if (far > 15) continue; bool big = b.kind == Creature.Brute || b.kind == Creature.Warden; float tall = b.kind == Creature.None ? 0.95f : Hitbox.Height(b.kind), wide = b.kind == Creature.Origin ? 1.4f : big ? 0.62f : 0.36f; Vec3 at = new Vec3(b.at.x, b.at.y + 0.1f - tall * 0.5f, b.at.z), l = to[i] * (Mathx.Clamp01((15 - far) / 4) * Math.Min(1, b.solid)); var A = new Vec4(at.x, at.y, at.z, wide); var B = new Vec4(l.x, l.y, l.z, Mathx.Clamp(wide / (tall * 0.55f), 0.25f, 1));
                int k = shades; if (shades >= most) { k = -1; float worst = far; for (int j = 0; j < shades; j++) { float f = Vec3.Distance(new Vec3(shadeAt[j].x, shadeAt[j].y, shadeAt[j].z), eye); if (f > worst) { worst = f; k = j; } } if (k < 0) continue; } else shades++; shadeAt[k] = A; shadeTo[k] = B;
            }
        }
    }
}
