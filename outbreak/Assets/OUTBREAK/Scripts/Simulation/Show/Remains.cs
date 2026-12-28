using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// What a fight leaves behind: stains on floors and walls, trails, pools under the dead, soot and holes, what was cut off, bolts that stuck. It is only
    /// looks: every player makes their own from what the host says has happened. There is a fixed number of each; the oldest give way to new ones.
    /// </summary>
    public sealed class Remains
    {
        public const int Marks = 150, Pieces = 20;
        struct Mark { public Vec3 at, x, y, c, lit; public float age, life, size, grow, most, glow, alpha; public byte tile; public bool dries; public int device; }
        sealed class Piece { public string mesh; public Vec3 at, v, axis; public Quat turn; public float spin, age, life, scale = 1, size; public bool rests, flies; public Vec3 lamp, fluid; public int hits; }
        readonly Mark[] marks = new Mark[Marks]; int count, next, relight, old; readonly List<Piece> pieces = new List<Piece>(); Rng rng = new Rng(616); MatchWorld place; readonly Particles air; float time;
        /// <summary>0 = none at all, 1 = little, 2 = everything.</summary>
        public int amount = 2; public Func<Vec3, Vec3> light = _ => new Vec3(0.4f, 0.4f, 0.4f);
        /// <summary>Something soft or hard has fallen down: where, how fast, and whether it is flesh.</summary>
        public Action<Vec3, float, bool> landed = (a, v, f) => { };
        public int Count => count; public int Loose => pieces.Count;
        public Remains(Particles air) { this.air = air; }
        public void Enter(MatchWorld w) { place = w; count = next = old = 0; pieces.Clear(); relics.Clear(); }
        readonly List<Piece> relics = new List<Piece>();
        /// <summary>What earlier visits have left. It is dry by now, and in time something begins to grow out of it.</summary>
        public void Old(IReadOnlyList<WorldMark> scars, uint now)
        {
            if (place == null || amount == 0) return; for (int i = Math.Max(0, scars.Count - 40); i < scars.Count; i++)
            {
                WorldMark k = scars[i]; if (!(k.what == Change.Burnt ? Surface(place, k.at, out Hit h) : Floor(k.at, out h))) continue; if (k.what == Change.Burnt) { Stain(h.position, h.normal, 0.42f, new Vec3(0.02f, 0.02f, 0.02f), 24, 1e6f, 0, 0, 0, 0.8f); continue; }
                Creature c = (Creature)Mathx.Clamp(k.detail, 0, (int)Creature.Origin); Vec3 f = Fluid(c, out float glow) * 0.55f; bool body = k.what == Change.Remains, long_ = now > k.when + 1500; float size = (body ? c == Creature.Brute || c == Creature.Warden ? 0.95f : 0.62f : 0.36f) * (amount == 1 ? 0.6f : 1); Stain(h.position, h.normal, size, f, 22 + i % 2, 1e6f, 0, 0, 0, 0.85f);
                if (long_) { Stain(h.position, h.normal, size * 0.8f, new Vec3(0.12f, 0.05f, 0.07f), 26, 1e6f, 0.05f); Stain(h.position + new Vec3(0.2f, 0, 0.1f), h.normal, size * 0.5f, new Vec3(0.09f, 0.10f, 0.04f), 26, 1e6f, 0.08f); } if (!body || amount < 2 || relics.Count >= 14) continue;
                for (int j = 0; j < 2; j++) { float a = i * 2.4f + j * 2; relics.Add(new Piece { mesh = j == 0 ? c == Creature.Brute || c == Creature.Warden ? "LimbHeavy" : c == Creature.Spore ? "LimbSoft" : "LimbLong" : "Gib" + i % 2, at = h.position + new Vec3((float)Math.Cos(a), 0, (float)Math.Sin(a)) * 0.22f + Vec3.Up * 0.05f, turn = Quat.FromYaw(a) * Quat.AxisAngle(Vec3.Right, j == 0 ? 1.5f : 0.3f), rests = true, life = 1e6f, fluid = f }); }
            }
            old = count; next = count >= Marks ? old = 0 : count;
        }
        bool Floor(Vec3 at, out Hit h) => place.world.Raycast(at + Vec3.Up * 0.1f, at + Vec3.Down * 3, out h, ColliderFlags.Minor) && h.normal.y > 0.6f;
        /// <summary>Whatever lies nearest to a place: floor, wall or ceiling.</summary>
        public static bool Surface(MatchWorld place, Vec3 at, out Hit best) { best = default; float d = 9; foreach (Vec3 w in ways) if (place.world.Raycast(at - w * 0.12f, at + w * 0.6f, out Hit h, ColliderFlags.Minor) && h.solid.device < 0 && h.distance < d) { d = h.distance; best = h; } return d < 9; }
        static readonly Vec3[] ways = { Vec3.Down, Vec3.Up, Vec3.Right, Vec3.Right * -1, Vec3.Forward, Vec3.Forward * -1 };
        /// <summary>A wet hand or foot: dark for a while, then dry. It has nothing to do with blood, so it is there with blood turned off as well.</summary>
        public void Damp(Vec3 at, Vec3 n, int tile, float size, float k) => Stain(at, n, size, new Vec3(0.012f, 0.016f, 0.017f), tile, 26, 0, 0, 0, 0.42f * k, tile == 27);

        /// <summary>What runs in them. Nothing in the infected is the red that it was.</summary>
        public static Vec3 Fluid(Creature c, out float glow)
        {
            glow = 0; switch (c)
            {
                case Creature.Stalker: return new Vec3(0.085f, 0.006f, 0.016f); case Creature.Brute: glow = 0.05f; return new Vec3(0.13f, 0.018f, 0.008f); case Creature.Howler: return new Vec3(0.12f, 0.045f, 0.010f);
                case Creature.Spore: glow = 0.35f; return new Vec3(0.045f, 0.13f, 0.075f); case Creature.Warden: return new Vec3(0.018f, 0.014f, 0.016f); case Creature.Origin: glow = 0.3f; return new Vec3(0.11f, 0.03f, 0.13f); default: return new Vec3(0.20f, 0.008f, 0.008f);
            }
        }

        // ---- stains

        void Stain(Vec3 at, Vec3 n, float size, Vec3 color, int tile, float life = 90, float glow = 0, float grow = 0, float most = 0, float alpha = 0.95f, bool upright = false, int device = -1)
        {
            if (size < 0.01f) return; Vec3 up = upright || Math.Abs(n.y) < 0.6f && tile >= 20 && tile < 22 ? Vec3.Reject(Vec3.Up, n) : Vec3.Reject(Math.Abs(n.y) < 0.9f ? Vec3.Up : Vec3.Forward, n); up = up.Normalized; Vec3 side = Vec3.Cross(n, up); if (!(upright || tile == 20 || tile == 21)) { float a = rng.Range(0, Mathx.Tau), s = Mathx.Sin(a), c = Mathx.Cos(a); (up, side) = (up * c + side * s, side * c - up * s); }
            int i = count < Marks ? count++ : next; next = i + 1 >= Marks ? old : i + 1; marks[i] = new Mark { at = at + n * (0.006f + 0.004f * rng.Range(0f, 1f)), x = side, y = up, c = color, lit = light(at + n * 0.1f), size = size, grow = grow, most = most, life = life * rng.Range(0.8f, 1.2f), glow = glow, alpha = alpha, tile = (byte)tile, dries = tile != 24 && tile != 25, device = device };
        }
        /// <summary>From here in this direction: a stain where it meets something. false: it met nothing.</summary>
        bool Splash(Vec3 from, Vec3 way, float far, float size, Vec3 color, float glow, bool drips = true)
        {
            if (place == null || !place.world.Raycast(from, from + way * far, out Hit h, ColliderFlags.Minor | ColliderFlags.SeeThrough)) return false; if (h.solid.device >= 0 && place.level.devices[h.solid.device].kind != DeviceKind.Terminal) return false; float d = h.distance; size *= Mathx.Lerp(0.8f, 1.5f, Mathx.Clamp01(d / 2));
            bool wall = Math.Abs(h.normal.y) < 0.5f; Stain(h.position, h.normal, size, color, wall && drips && rng.Chance(0.4f) ? 20 + rng.Range(0, 2) : d > 1.4f ? 28 + rng.Range(0, 4) : 16 + rng.Range(0, 4), 90, glow); return true;
        }

        /// <summary>A blow, a cut or a bite. How much there is of it depends on how bad it was.</summary>
        public void Bleed(Creature c, Vec3 at, Vec3 way, float force)
        {
            if (amount == 0) { air.Puff(at, way * 0.4f, 0.10f, 0.5f, new Vec3(0.3f, 0.3f, 0.3f), 0.3f); return; } Vec3 f = Fluid(c, out float glow); float k = Mathx.Clamp01(force / 45) * (amount == 1 ? 0.5f : 1); if (way.SqrLength < 0.01f) way = Vec3.Up * 0.3f; way = way.Normalized;
            air.Spray(at, way, (int)(5 + 18 * k), 1.6f + 2.6f * k, f, glow); air.Mist(at, way * (0.5f + k), 0.10f + 0.16f * k, f, glow); if (k > 0.2f) air.Mist(at, way * 0.9f, 0.08f + 0.2f * k, f, glow);
            int n = amount == 1 ? 1 : 1 + (int)(4.4f * k); for (int i = 0; i < n; i++) Splash(at, (way + new Vec3(rng.Range(-0.5f, 0.5f), rng.Range(-0.7f, 0.3f), rng.Range(-0.5f, 0.5f))).Normalized, 2.6f, 0.07f + 0.17f * k * rng.Range(0.5f, 1f), f, glow); Splash(at, new Vec3(rng.Range(-0.3f, 0.3f), -1, rng.Range(-0.3f, 0.3f)).Normalized, 2.4f, 0.06f + 0.14f * k, f, glow);
        }
        /// <summary>One drop, on the way.</summary>
        public void Drip(Creature c, Vec3 at, float size) { if (amount == 0) return; Vec3 f = Fluid(c, out float glow); air.Spray(at, Vec3.Down * 0.3f, 1, 0.3f, f, glow); if (place != null && place.world.Raycast(at, at + Vec3.Down * 3, out Hit h, ColliderFlags.Minor)) Stain(h.position, h.normal, size * (h.normal.y > 0.5f ? 1 : 0.6f), f, 28 + rng.Range(0, 4), 45, glow); }
        /// <summary>It spreads under whoever lies there.</summary>
        public void Pool(Creature c, Vec3 at, float most) { if (amount == 0) return; Vec3 f = Fluid(c, out float glow); if (place != null && place.world.Raycast(at + Vec3.Up * 0.1f, at + Vec3.Down * 3, out Hit h, ColliderFlags.Minor) && h.normal.y > 0.7f) Stain(h.position, h.normal, 0.06f, f, 22 + rng.Range(0, 2), 110, glow * 0.6f, 0.10f, amount == 1 ? most * 0.5f : most); }
        /// <summary>A hand that has blood on it leaves itself behind.</summary>
        public void Print(Vec3 at, Vec3 n, Creature of, float strength) { if (amount < 2) return; Vec3 f = Fluid(of, out _); Stain(at, n, 0.10f, f, 27, 60, 0, 0, 0, 0.35f + 0.5f * strength, true); }
        public void Soot(Vec3 at, Vec3 n, float size) => Stain(at, n, size, new Vec3(0.02f, 0.02f, 0.02f), 24, 160, 0, 0, 0, 0.8f);
        public void Hole(Vec3 at, Vec3 n, float size) => Stain(at, n, size, new Vec3(0.20f, 0.20f, 0.19f), 25, 160);

        // ---- pieces

        Piece Throw(string mesh, Vec3 at, Vec3 v, float life, float size, Creature of)
        {
            if (pieces.Count >= Pieces) pieces.RemoveAt(0); var p = new Piece { mesh = mesh, at = at, v = v, life = life, size = size, axis = new Vec3(rng.Range(-1f, 1f), rng.Range(-1f, 1f), rng.Range(-1f, 1f)).Normalized, spin = rng.Range(4f, 11f), turn = Quat.FromYaw(rng.Range(-3f, 3f)), fluid = Fluid(of, out float g) }; p.lamp = p.fluid * g; pieces.Add(p); return p;
        }
        public void Limb(Creature c, Vec3 at, Quat turn, Vec3 way) { if (amount < 2) return; Piece p = Throw(c == Creature.Brute || c == Creature.Warden ? "LimbHeavy" : c == Creature.Spore ? "LimbSoft" : "LimbLong", at, way * 1.6f + Vec3.Up * 1.8f, 40, 0.05f, c); p.turn = turn; for (int i = 0; i < 3; i++) Throw("Gib" + i % 2, at, way * 2 + new Vec3(rng.Range(-1f, 1f), rng.Range(0.6f, 2f), rng.Range(-1f, 1f)), 25, 0.02f, c); }
        public void Gibs(Creature c, Vec3 at, Vec3 way, int n) { if (amount < 2) return; for (int i = 0; i < n; i++) Throw("Gib" + i % 2, at, way * rng.Range(0.6f, 2.2f) + new Vec3(rng.Range(-1.4f, 1.4f), rng.Range(0.4f, 2.6f), rng.Range(-1.4f, 1.4f)), 25, 0.02f, c).scale = rng.Range(0.6f, 1.3f); }
        /// <summary>Something that was fired, as it flies: the host decides what it hits, and says so.</summary>
        public void Fly(string mesh, Vec3 at, Vec3 v, Vec3 lamp) { if (pieces.Count >= Pieces) pieces.RemoveAt(0); pieces.Add(new Piece { mesh = mesh, at = at, v = v, life = 1.6f, turn = Quat.Look(v.Normalized, Vec3.Up), flies = true, lamp = lamp, size = 0.02f, axis = Vec3.Forward }); }
        void Ends(Vec3 at, bool sticks) { Piece best = null; float d = 9; foreach (Piece p in pieces) if (p.flies) { float e = Vec3.Distance(p.at, at); if (best == null || e < d) { best = p; d = e; } } if (best == null) return; if (!sticks) { pieces.Remove(best); return; } best.flies = false; best.rests = true; best.at = at; best.age = 0; best.life = 60; }

        public void Event(in GameEvent e, MatchState s)
        {
            Vec3 at = e.position; Actor a = e.actor >= 0 && e.actor < s.actors.Length ? s.actors[e.actor] : null, o = e.target >= 0 && e.target < s.actors.Length ? s.actors[e.target] : null; switch (e.kind)
            {
                case EventKind.Wounded: Harm harm = (Harm)(e.extra >> 4); if (a == null || harm == Harm.Chem || harm == Harm.Pulse || harm == Harm.Fire) break; Vec3 way = o != null ? (at - o.pose.head).Normalized : Vec3.Up; if (harm == Harm.Shock) { if (e.value > 4) Bleed(a.creature, at, way, e.value * 0.25f); break; } Bleed(a.creature, at, harm == Harm.Edge ? (way + Vec3.Cross(way, Vec3.Up) * 0.6f) : way, e.value * (harm == Harm.Blunt ? 0.75f : 1.2f)); if ((HitZone)(e.extra & 15) == HitZone.Weak && e.value > 15) Gibs(a.creature, at, way, 2); break;
                case EventKind.Hurt: if (a != null && e.value > 3) Bleed(Creature.None, a.pose.Chest, o != null ? (a.pose.head - o.pose.head).Normalized : Vec3.Down, e.value * 0.6f); break;
                case EventKind.Downed: Pool(Creature.None, at, 0.42f); break;
                case EventKind.LimbLost: if (a == null) break; int h = (Maim)e.extra == Maim.LostLeft ? 0 : 1; Limb(a.creature, a.pose.Hand(h), a.pose.HandRot(h) * Quat.AxisAngle(Vec3.Right, Mathx.Pi / 2), (a.pose.Hand(h) - a.pose.Chest).Normalized); Bleed(a.creature, a.pose.Hand(h), Vec3.Up * 0.6f, 60); break;
                case EventKind.Died: if (a == null) break; Pool(a.creature, a.pose.head, a.creature == Creature.Brute || a.creature == Creature.Warden ? 0.95f : 0.62f); if (a.creature == Creature.Spore) { Gibs(a.creature, a.pose.Chest, Vec3.Up, 6); for (int i = 0; i < 9 && amount > 0; i++) Splash(a.pose.Chest, new Vec3(rng.Range(-1f, 1f), rng.Range(-0.8f, 0.6f), rng.Range(-1f, 1f)).Normalized, 3.4f, 0.22f, Fluid(a.creature, out float g), g); } else if ((Harm)e.extra == Harm.Crush || (Harm)e.extra == Harm.Bolt) Gibs(a.creature, a.pose.Chest, Vec3.Up, 3); break;
                case EventKind.Shot: float c = Mathx.Cos(e.extra / 10000f); Vec3 dir = new Vec3(Mathx.Sin(e.value) * c, Mathx.Sin(e.extra / 10000f), Mathx.Cos(e.value) * c); ItemKind k = e.target >= 0 && e.target < s.items.Length ? s.items[e.target].kind : ItemKind.None; if (k == ItemKind.BoltGun) Fly("BoltsOne", at, dir * 42, Vec3.Zero); else if (k == ItemKind.FlareGun) Fly("Shells", at, dir * 26, new Vec3(5, 1.4f, 0.8f)); break;
                case EventKind.ShotHit: bool bolt = (Ammo)e.extra == Ammo.Bolt; Ends(at, bolt && e.target < 0 && e.value < 0); if (e.target >= 0 || place == null) break; Vec3 from = a != null ? a.pose.head : at + Vec3.Up, d = (at - from).Normalized; if (place.world.Raycast(at - d * 0.3f, at + d * 0.3f, out Hit w, ColliderFlags.Minor | ColliderFlags.SeeThrough) && w.solid.device < 0) { if (bolt) Hole(w.position, w.normal, 0.16f); else Soot(w.position, w.normal, 0.42f); } break;
                case EventKind.FlashBang: case EventKind.ArcFired: Around(at, 1.6f, 0.45f); break;
                case EventKind.Slam: if (place != null && place.world.Raycast(at + Vec3.Up * 0.3f, at + Vec3.Down, out Hit sl, ColliderFlags.Minor)) Hole(sl.position, sl.normal, 0.8f); break;
                case EventKind.ChargeCrash: if (a != null && place != null && place.world.Raycast(a.pose.head, a.pose.head + a.pose.headRot.Forward.Flat.Normalized * 1.8f, out Hit cr, ColliderFlags.Minor) && cr.solid.device < 0) Hole(cr.position, cr.normal, 0.65f); break;
            }
        }
        void Around(Vec3 at, float far, float size) { if (place != null && place.world.Raycast(at, at + Vec3.Down * far, out Hit h, ColliderFlags.Minor)) Soot(h.position, h.normal, size); }

        // ---- every frame

        readonly float[] trail = new float[MatchState.Actors]; readonly Vec3[] stood = new Vec3[MatchState.Actors];
        public void Update(MatchState s, float dt)
        {
            time += dt; if (s != null) foreach (Actor a in s.actors)
            {   // whoever is badly hurt can be followed
                if (!a.InPlay) continue; bool beast = a.creature != Creature.None && a.life != Life.Turning; float bad = beast ? ((a.maim & Maim.Ragged) != 0 ? 1 : (a.maim & (Maim.Torn | Maim.LostLeft | Maim.LostRight)) != 0 ? 0.5f : 0) : a.Survivor && a.health < 45 ? 0.6f : 0; if (bad <= 0 || a.life == Life.Dying) { stood[a.index] = a.pose.head; continue; } trail[a.index] += Math.Min(1, Vec3.Distance(a.pose.head, stood[a.index])); stood[a.index] = a.pose.head; if (trail[a.index] < 1.5f - bad * 0.9f) continue; trail[a.index] = rng.Range(-0.2f, 0.2f); Drip(beast ? a.creature : Creature.None, a.pose.head + new Vec3(rng.Range(-0.2f, 0.2f), -0.35f, rng.Range(-0.2f, 0.2f)), 0.05f + 0.07f * bad * rng.Range(0.4f, 1f));
            }
            for (int i = 0; i < count; i++) { ref Mark m = ref marks[i]; m.age += dt; if (m.grow > 0 && m.size < m.most) m.size += m.grow * dt * (1 - m.size / (m.most * 1.05f)) * 1.6f; } for (int i = 0; i < 6 && count > 0; i++) { relight = (relight + 1) % count; marks[relight].lit = light(marks[relight].at + Vec3.Cross(marks[relight].y, marks[relight].x) * -0.1f); }
            for (int i = pieces.Count - 1; i >= 0; i--)
            {
                Piece p = pieces[i]; p.age += dt; if (p.age > p.life) { pieces.RemoveAt(i); continue; } if (p.rests) continue; if (!p.flies) p.v += Vec3.Down * 9.8f * dt; else { p.v += Vec3.Down * 3 * dt; if (p.lamp.x > 1) air.Sparks(p.at, p.v * -0.02f, 2, 1.5f, new Vec3(4, 1.5f, 0.8f)); }
                Vec3 to = p.at + p.v * dt; if (place != null && place.world.Raycast(p.at, to, out Hit h, ColliderFlags.Minor | ColliderFlags.SeeThrough))
                {
                    if (p.flies) { p.v = Vec3.Zero; p.at = h.position; p.flies = p.age < 0.6f; p.life = Math.Min(p.life, p.age + 0.5f); p.rests = true; p.flies = true; continue; } float hit = -Vec3.Dot(p.v, h.normal); if (hit > 0.7f) landed(h.position, hit, true); if (p.hits++ < 4 && amount > 0 && h.solid.device < 0) Stain(h.position, h.normal, p.size + 0.05f, p.fluid, 28 + rng.Range(0, 4), 60);
                    p.v = (p.v + h.normal * (hit * 1.28f)) * 0.55f; p.spin *= 0.55f; to = h.position + h.normal * p.size; if (h.normal.y > 0.6f && p.v.Length < 0.7f) { p.rests = true; p.at = h.position + h.normal * p.size; if (p.life > 30) Pool_(p); continue; }
                }
                p.at = to; if (p.flies) { if (p.v.SqrLength > 1) p.turn = Quat.Look(p.v.Normalized, Vec3.Up); } else p.turn = Quat.AxisAngle(p.axis, p.spin * dt) * p.turn;
            }
        }
        void Pool_(Piece p) { if (place.world.Raycast(p.at + Vec3.Up * 0.1f, p.at + Vec3.Down * 0.6f, out Hit h, ColliderFlags.Minor)) Stain(h.position, h.normal, 0.03f, p.fluid, 22 + rng.Range(0, 2), 60, 0, 0.05f, 0.16f); }

        /// <summary>The light of what is on fire while it flies.</summary>
        public IEnumerable<Vec3> Burning() { foreach (Piece p in pieces) if (p.flies && p.lamp.x > 1) yield return p.at; }
        public void Parts(Func<int, bool> seen, List<Part> into) { foreach (Piece p in relics) { Room r = place?.level.RoomAt(p.at); if (r == null || seen(r.id)) into.Add(new Part(p.mesh, p.at, p.turn, Vec3.Zero)); } foreach (Piece p in pieces) { Room r = place?.level.RoomAt(p.at); if (r != null && !seen(r.id)) continue; float k = p.scale * Mathx.Clamp01((p.life - p.age) * 1.5f); into.Add(new Part(p.mesh, p.at, p.turn, p.lamp) { scale = new Vec3(k, k, k) }); } }

        /// <summary>Stains, as four corners each. They come before everything that floats.</summary>
        public int Draw(Vec3 eye, PuffPoint[] into, int from, int most)
        {
            int n = 0; for (int i = 0; i < count && n < most; i++)
            {
                ref Mark m = ref marks[i]; if (m.age >= m.life) continue; float far = Vec3.SqrDistance(m.at, eye); if (far > 500) continue; Vec3 nrm = Vec3.Cross(m.y, m.x) * -1; if (Vec3.Dot(eye - m.at, nrm) < 0 && Vec3.Dot(eye - m.at, nrm * -1) < 0) continue; float a = m.alpha * Mathx.Clamp01((m.life - m.age) / 8) * Mathx.Clamp01(m.age * 9), dry = m.dries ? 1 - 0.45f * Mathx.Clamp01(m.age / 40) : 1;
                Vec3 c = (m.c.Times(m.lit) * 3.2f + m.c * (m.glow * 2.2f)) * (dry * a); float top = Math.Max(0.02f, Math.Max(c.x, Math.Max(c.y, c.z))); c = c / top; uint color = (uint)(a * 255) << 24 | (uint)(Mathx.Clamp01(c.x) * 255) << 16 | (uint)(Mathx.Clamp01(c.y) * 255) << 8 | (uint)(Mathx.Clamp01(c.z) * 255); float u = (m.tile & 3) * 0.25f, v = (m.tile >> 2) * 0.125f; const float e = 0.004f; Vec3 x = m.x * m.size, y = m.y * m.size; int o = (from + n) * 4; n++;
                for (int k = 0; k < 4; k++) { Vec3 q = m.at + (k == 1 || k == 2 ? x : x * -1) + (k >= 2 ? y : y * -1); into[o + k] = new PuffPoint { x = q.x, y = q.y, z = q.z, u = k == 1 || k == 2 ? u + 0.25f - e : u + e, v = k >= 2 ? v + e : v + 0.125f - e, color = color, glow = top }; }
            }
            return n;
        }
    }
}
