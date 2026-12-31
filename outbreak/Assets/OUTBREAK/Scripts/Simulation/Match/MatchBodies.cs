using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>How a thing behaves when it is let go: what it weighs (kg), how thick it is, how much of a fall it gives back, how well it slides, and how it comes to lie.</summary>
    public readonly struct Heft
    {
        public readonly float mass, radius, bounce, slide; public readonly bool flat, floats;
        Heft(float mass, float radius, float bounce, float slide, bool flat = false, bool floats = false) { this.mass = mass; this.radius = radius; this.bounce = bounce; this.slide = slide; this.flat = flat; this.floats = floats; }
        /// <summary>Stands on wheels or on its own bottom: it is pushed and pulled and never picked up.</summary>
        public static bool Rolls(ItemKind k) => k == ItemKind.Trolley || k == ItemKind.Crate || k == ItemKind.Basket || k == ItemKind.Partition; /// <summary>On wheels: it runs on.</summary>
        public static bool Wheels(ItemKind k) => k == ItemKind.Trolley || k == ItemKind.Basket || k == ItemKind.Partition;
        /// <summary>How far a hand can throw it, against something light.</summary>
        public float Throw => Mathx.Clamp(1.12f - mass * 0.045f, 0.68f, 1);
        /// <summary>How far it lags behind the hand that holds it, 0..1.</summary>
        public float Lag => Mathx.Clamp01(mass / 9);
        public static Heft Of(ItemKind k) => k switch
        {
            ItemKind.FuelCell => new Heft(7, 0.10f, 0.14f, 0.45f), ItemKind.Pump => new Heft(6, 0.09f, 0.12f, 0.4f), ItemKind.Gear => new Heft(4.5f, 0.07f, 0.24f, 0.4f, true), ItemKind.Charge => new Heft(4, 0.08f, 0.1f, 0.35f), ItemKind.Module => new Heft(3, 0.08f, 0.12f, 0.4f),
            ItemKind.Axe => new Heft(2.8f, 0.06f, 0.2f, 0.4f, true), ItemKind.Staff => new Heft(1.6f, 0.05f, 0.62f, 0.55f, true), ItemKind.Pipe => new Heft(1.8f, 0.05f, 0.34f, 0.65f, true), ItemKind.Baton => new Heft(1, 0.05f, 0.25f, 0.5f, true), ItemKind.Wrench => new Heft(1.3f, 0.05f, 0.28f, 0.5f, true), ItemKind.FlareGun => new Heft(1.2f, 0.07f, 0.16f, 0.4f, true), ItemKind.BoltGun => new Heft(2.6f, 0.08f, 0.14f, 0.4f, true), ItemKind.Disperser => new Heft(2.2f, 0.08f, 0.14f, 0.4f, true), ItemKind.Pulser => new Heft(3.2f, 0.08f, 0.12f, 0.4f, true),
            ItemKind.Can => new Heft(0.3f, 0.05f, 0.42f, 0.8f, true, true), ItemKind.Mug => new Heft(0.35f, 0.06f, 0.3f, 0.5f), ItemKind.Bottle => new Heft(0.4f, 0.05f, 0.3f, 0.7f, true, true), ItemKind.Box => new Heft(0.8f, 0.10f, 0.12f, 0.3f, false, true), ItemKind.Medkit => new Heft(1.2f, 0.09f, 0.15f, 0.35f, false, true),
            ItemKind.Note => new Heft(0.05f, 0.03f, 0, 0.1f, false, true), ItemKind.KeycardAmber => new Heft(0.05f, 0.03f, 0.2f, 0.6f, false, true), ItemKind.KeycardTeal => new Heft(0.05f, 0.03f, 0.2f, 0.6f, false, true), ItemKind.Trolley => new Heft(24, 0.30f, 0.12f, 1), ItemKind.Crate => new Heft(48, 0.32f, 0.04f, 0), ItemKind.Basket => new Heft(20, 0.42f, 0.1f, 1), ItemKind.Partition => new Heft(16, 0.34f, 0.05f, 1), _ => new Heft(0.8f, 0.07f, 0.28f, 0.45f)
        };
    }

    /// <summary>What stands about and gives way: trolleys roll, crates drag, and a body that walks into either moves it. The host decides where they are.</summary>
    public sealed partial class Match
    {
        /// <summary>Half the height at which the middle of a trolley or a crate is.</summary>
        public const float CartUp = 0.30f; const float CartReach = 0.95f; readonly Vec3[,] handWas = new Vec3[MatchState.Actors, 2];
        sealed class Cart { public Vec3 grip; public float turn, noise; }
        readonly Dictionary<int, Cart> carts = new Dictionary<int, Cart>(); Cart CartOf(Item it) { if (!carts.TryGetValue(it.index, out Cart c)) carts[it.index] = c = new Cart(); return c; }

        /// <summary>A few trolleys and crates, always in the same places of a level, in rooms with space to go round them.</summary>
        void SetCarts()
        {
            if (rules.mode == GameMode.Training || place.nav == null) return; int free = 0; foreach (Item it in state.items) { if (Heft.Rolls(it.kind)) return; if (it.where == ItemWhere.Gone && it.kind == ItemKind.None) free++; }
            int want = Math.Min(6, free / 5); var own = new Rng((uint)(level.rooms.Count * 131 + level.solids.Count)); var at = new List<Vec3>(); for (int tries = 0; tries < 400 && at.Count < want; tries++)
            {
                NavNode n = place.nav.nodes[own.Range(0, place.nav.nodes.Length)]; Room r = level.RoomAt(n.position + Vec3.Up * 0.4f); if (r == null || r.style == RoomStyle.Overgrown || n.headroom < 1.4f || !W.Raycast(n.position + Vec3.Up * 0.4f, n.position + Vec3.Down * 0.6f, out Hit f, ColliderFlags.Minor) || f.normal.y < 0.99f || f.solid.device >= 0 || W.WaterAt(f.position + Vec3.Up * 0.2f) != null) continue;
                Vec3 p = f.position + Vec3.Up * (CartUp + 0.02f); bool tight = false; for (int k = 0; k < 8 && !tight; k++) { Vec3 way = Vec3.FromYaw(k * Mathx.Pi / 4); tight = W.SphereCast(p, p + way * 0.45f, 0.26f, out _, ColliderFlags.Minor) || !W.Raycast(p + way * 0.6f, p + way * 0.6f + Vec3.Down * 0.6f, out _, ColliderFlags.Minor); } if (tight) continue;
                foreach (DeviceDef d in level.devices) if (Vec3.FlatDistance(d.position, p) < 1.5f && Math.Abs(d.position.y - p.y) < 2) tight = true; foreach (Spot s in level.spots) if (Vec3.Distance(s.position, p) < 1.2f) tight = true; foreach (Vec3 o in at) if (Vec3.Distance(o, p) < 7) tight = true; if (tight) continue; at.Add(p);
            }
            for (int i = 0; i < at.Count; i++) Spawn(i % 3 == 2 ? ItemKind.Crate : ItemKind.Trolley, at[i], own.Range(0, Mathx.Tau));
        }

        /// <summary>A hand closes round the handle. false: too far away, or somebody else has it.</summary>
        bool Grasped(Actor a, Item it, int hand)
        {
            Vec3 h = a.pose.Hand(hand); if (it.holder >= 0 && it.holder != a.index || Vec3.Distance(it.position + Vec3.Up * 0.25f, h) > CartReach) return false; if (it.holder == a.index) a.Hold(1 - hand, -1); it.holder = a.index; it.hand = hand; it.asleep = false; CartOf(it).grip = it.rotation.Inverse * (h - it.position).Flat.ClampLength(0.55f); a.Hold(hand, it.index); Say(EventKind.ItemTaken, a.index, it.index, it.position); return true;
        }
        void LeftAlone(Actor a, Item it, int hand, Vec3 push) { a.Hold(hand, -1); it.holder = -1; it.asleep = false; it.rest = 0; it.velocity += push.Flat * (3 / Heft.Of(it.kind).mass); Say(EventKind.ItemDropped, a.index, it.index, it.position, 0); }

        void StepCart(Item it, float dt)
        {
            Heft w = Heft.Of(it.kind); Cart c = CartOf(it); bool wheels = Heft.Wheels(it.kind); Vec3 push = Vec3.Zero; float level_ = it.position.y;
            if (it.holder >= 0)
            {   // it follows the hand as fast as its weight lets it, and turns until it trails behind
                Actor a = state.actors[it.holder]; Vec3 arm = it.rotation * c.grip, h = a.pose.Hand(it.hand), pull = (h - it.position - arm).Flat; if (!a.Up || a.Infected && !rules.Seek || pull.Length > CartReach || Math.Abs(h.y - it.position.y) > 1.3f) { LeftAlone(a, it, it.hand, Vec3.Zero); }
                else { bool both = Vec3.Distance(a.pose.Hand(1 - it.hand), it.position + Vec3.Up * 0.25f) < 0.7f; float strong = (wheels ? 9 : 5) * (both ? 1.6f : 1), most = (wheels ? 3.2f : 1.5f) * (both ? 1.25f : 1); push += ((pull * 7).ClampLength(most) - it.velocity.Flat) * strong; c.turn += (arm.z * pull.x - arm.x * pull.z) * 26 * dt; }
            }
            foreach (Actor a in state.actors)
            {
                if (!a.InPlay || a.life == Life.Dying || a.index == it.holder) continue; Vec3 off = it.position - a.pose.head; if (off.y > 0.4f || off.y < -2 || it.kind == ItemKind.Basket && a.pose.head.y < it.position.y + 0.45f && off.FlatLength < 0.45f) continue; off.y = 0; float room = w.radius + (a.creature == Creature.Brute || a.creature == Creature.Warden ? 0.42f : 0.20f), d = off.Length; Vec3 v = a.pose.velocity.Flat;
                if (d < room)
                {
                    Vec3 way = d > 0.02f ? off / d : v.Normalized; float into = Vec3.Dot(v, way), strength = a.creature == Creature.Brute || a.creature == Creature.Warden ? 1.15f : wheels ? 0.95f : 0.5f; if (into > 0.1f) { float now = Vec3.Dot(it.velocity, way); if (now < into * strength) { it.velocity += way * Math.Min(into * strength - now, (a.act == Act.Charge ? 90 : 16) * dt * (wheels ? 1 : 0.6f) * strength); c.turn += (off.x * v.z - off.z * v.x) * -2.4f * dt; } if (it.asleep && into > 0.3f) it.asleep = false; it.rest = 0; }
                    if (a.Infected && a.creature != Creature.Brute && a.creature != Creature.Warden && a.creature != Creature.Origin && !wheels) a.slow = Math.Max(a.slow, 0.15f);      // a crate in the way costs time
                }
                for (int k = 0; k < 2; k++)
                {   // an open hand that shoves it
                    Vec3 h = a.pose.Hand(k), was = handWas[a.index, k]; if (a.Item(k) >= 0 || was == Vec3.Zero || Vec3.Distance(h, it.position + Vec3.Up * 0.15f) > w.radius + 0.12f) continue; Vec3 sweep = ((h - was) / dt).Flat.ClampLength(5); if (sweep.Length > 0.5f && Vec3.Dot(sweep, (it.position - h).Flat) > 0) { it.velocity += sweep * (dt * (wheels ? 9 : 4)); it.asleep = false; it.rest = 0; }
                }
            }
            if (it.asleep) return; it.velocity += push * dt; bool ground = W.Raycast(it.position, it.position + Vec3.Down * (CartUp + 0.06f), out Hit f, ColliderFlags.Minor); WaterVolume pool = W.WaterAt(it.position);
            if (ground) { if (it.velocity.y < -2.5f) { MakeNoise(it.position, 24, -1); Say(EventKind.ItemLanded, -1, it.index, it.position, -it.velocity.y, (int)f.solid.surface); } it.velocity.y = 0; it.position.y = Mathx.MoveTowards(it.position.y, f.position.y + CartUp, dt * 2); float drag = it.holder >= 0 ? 0 : wheels ? 0.9f : 7; Vec3 flat = it.velocity.Flat; it.velocity = flat * Math.Max(0, 1 - drag * dt) - flat.Normalized * Math.Min(flat.Length, dt * (it.holder >= 0 ? 0 : wheels ? 0.35f : 3)); if (f.solid.frameMove.SqrLength < 1 && f.solid.Has(ColliderFlags.Moving)) it.position += f.solid.frameMove; }
            else it.velocity += Vec3.Down * ((pool != null ? 2 : 9.8f) * dt); if (pool != null) it.velocity *= Math.Max(0, 1 - 2 * dt);
            it.velocity = it.velocity.ClampLength(9); float left = dt; for (int k = 0; k < 3 && left > 1e-4f; k++)
            {
                Vec3 to = it.position + it.velocity * left; if (Vec3.SqrDistance(to, it.position) < 1e-10f) break; if (!W.SphereCast(it.position, to, w.radius - 0.05f, out Hit h, ColliderFlags.Minor)) { it.position = to; break; } float part = Vec3.Distance(it.position, h.position) / Math.Max(1e-5f, it.velocity.Length * left); left *= 1 - Mathx.Clamp01(part); it.position = h.position + h.normal * 0.002f; float into = -Vec3.Dot(it.velocity, h.normal); if (into <= 0) break; it.velocity = Vec3.Reject(it.velocity, h.normal) + h.normal * (into * (into > 0.8f ? w.bounce : 0)); c.turn *= 0.8f;
                if (into > 1.4f && h.normal.y < 0.7f) { MakeNoise(it.position, Mathx.Clamp(into * 6, 8, 34), it.holder); Say(EventKind.ItemLanded, -1, it.index, it.position, into, (int)h.solid.surface); if (h.solid.device >= 0 && into > 3.2f && level.devices[h.solid.device].kind == DeviceKind.Pane) Break(h.solid.device, null, 9); }
            }
            foreach (Item o in state.items) if (o != it && Heft.Rolls(o.kind) && o.where == ItemWhere.World) { Vec3 off = (it.position - o.position); float d = off.Flat.Length, near = w.radius * 1.9f; if (Math.Abs(off.y) < 0.6f && d < near && d > 0.01f) { Vec3 way = off.Flat / d; float into = -Vec3.Dot(it.velocity - o.velocity, way); if (into > 0) { float share = Heft.Of(o.kind).mass / (w.mass + Heft.Of(o.kind).mass); it.velocity += way * into * share; o.velocity -= way * into * (1 - share); o.asleep = false; } it.velocity += way * ((near - d) * 14 * dt); o.asleep = false; } }
            c.turn = Mathx.Clamp(c.turn * Math.Max(0, 1 - (wheels ? 2.6f : 6) * dt), -4, 4); it.rotation = (Quat.FromYaw(c.turn * dt) * it.rotation).Normalized; float speed = it.velocity.Flat.Length; if (speed > 0.5f && ground && time - c.noise > 0.45f) { c.noise = time; MakeNoise(it.position, Mathx.Clamp(speed * (wheels ? 3.6f : 6), 2, 13), it.holder); }
            it.rest = speed < 0.05f && ground && it.holder < 0 && Math.Abs(c.turn) < 0.05f ? it.rest + dt : 0; if (it.rest > 0.5f) { it.asleep = true; it.velocity = Vec3.Zero; c.turn = 0; } if (it.position.y < W.killY || !it.position.IsFinite) { it.position = it.home; it.velocity = Vec3.Zero; it.asleep = true; if (it.holder >= 0) LeftAlone(state.actors[it.holder], it, it.hand, Vec3.Zero); }
        }

        /// <summary>Whoever runs through what lies about sends it flying. An open hand may still reach for it in peace.</summary>
        void Kicked(Item it)
        {
            foreach (Actor a in state.actors)
            {
                if (!a.InPlay || a.life == Life.Dying) continue; Vec3 v = a.pose.velocity.Flat, off = it.position - a.pose.head; float speed = v.Length; bool heavy = a.creature == Creature.Brute || a.creature == Creature.Warden; if (speed < (heavy ? 1 : 2.4f) || off.y > 0 || off.y < -2.2f || off.Flat.SqrLength > (heavy ? 0.25f : 0.07f) || Vec3.Dot(off, v) < 0) continue;
                float k = Mathx.Clamp(1.4f - Heft.Of(it.kind).mass * 0.09f, 0.35f, 1.2f); it.velocity = v * (0.55f * k) + off.Flat.Normalized * (0.5f * k) + Vec3.Up * ((heavy ? 1.6f : 0.9f) * k); it.asleep = false; it.rest = 0; it.thrower = -1; return;
            }
        }
        /// <summary>The floor jumps, and what lies on it jumps too.</summary>
        public void Jolt(Vec3 at, float far, float strong)
        {
            foreach (Item it in state.items)
            {
                if (it.where != ItemWhere.World || it.kind == ItemKind.None || it.kind == ItemKind.Note) continue; Vec3 off = it.position - at; float d = off.Length; if (d > far || Math.Abs(off.y) > 1.6f) continue; float k = strong * (1 - d / far) / (1 + Heft.Of(it.kind).mass * 0.12f); if (k < 0.08f) continue; it.velocity += off.Flat.Normalized * (1.6f * k) + Vec3.Up * (Heft.Rolls(it.kind) ? 0 : 2.6f * k); it.asleep = false; it.rest = 0;
            }
        }
        /// <summary>Lies down the way it is made to: a pipe along the floor, a tin on its side, a mug on its foot.</summary>
        static Quat Settled(Item it, Vec3 up)
        {
            Vec3 axis = it.rotation * Vec3.Up; if (Heft.Of(it.kind).flat) { Vec3 lie = Vec3.Reject(axis, up); if (lie.Length < 0.05f) lie = Vec3.Reject(it.rotation * Vec3.Forward, up); return Between(axis, lie.Normalized) * it.rotation; } return Between(axis, up) * it.rotation;
        }
        static Quat Between(Vec3 a, Vec3 b) { float d = Mathx.Clamp(Vec3.Dot(a, b), -1, 1); Vec3 x = Vec3.Cross(a, b); if (x.Length < 1e-4f) { if (d > 0) return Quat.Identity; x = Vec3.Cross(a, Math.Abs(a.x) < 0.8f ? Vec3.Right : Vec3.Forward); } return Quat.AxisAngle(x.Normalized, (float)Math.Acos(d)); }
    }
}
