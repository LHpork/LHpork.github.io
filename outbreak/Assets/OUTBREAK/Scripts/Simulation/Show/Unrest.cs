using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// What the place itself does when something happens in it: cables and chains swing, lockers and panes rattle when something heavy walks by, doors that
    /// stood still shed their dust, what was struck by a current goes on spitting. It is only looks and sounds. Nobody is ever hit, held or misled by it.
    /// </summary>
    public sealed class Unrest
    {
        public const int Most = 60, Shown = 10;
        public sealed class Hanging { public string mesh; public Vec3 at; public float length, yaw, lean, side, vLean, vSide, quiet; public int room; public Quat Turn => Quat.FromYaw(yaw) * Quat.AxisAngle(Vec3.Right, lean) * Quat.AxisAngle(Vec3.Forward, side); public Vec3 Tip => at + Turn * (Vec3.Down * length); }
        struct Tremor { public Vec3 at; public float strong, far, age; }
        public readonly List<Hanging> hangings = new List<Hanging>(); readonly Tremor[] tremors = new Tremor[8]; int nextTremor; readonly Particles air; MatchWorld place; Rng rng = new Rng(77); float time, rattleIn; readonly float[] step = new float[MatchState.Actors]; float[] door = new float[0], still = new float[0], spit = new float[0]; readonly Vec3[] hands = new Vec3[MatchState.Actors * 3]; bool known;
        /// <summary>A sound of the building: its name, where, how loud, how far, how high.</summary>
        public Action<string, Vec3, float, float, float> heard = (s, at, loud, far, pitch) => { };
        public Unrest(Particles air) { this.air = air; }

        // ---- where things hang

        public void Enter(MatchWorld w)
        {
            place = w; hangings.Clear(); Array.Clear(tremors, 0, tremors.Length); int n = w.level.devices.Count; door = new float[n]; still = new float[n]; spit = new float[n]; known = false; Array.Clear(rolled, 0, rolled.Length); Array.Clear(run, 0, run.Length); var r = new Rng((uint)(w.level.id.Length * 131 + w.level.rooms.Count * 7 + w.level.solids.Count)); foreach (Room room in w.level.rooms)
            {
                string mesh = Kind(room.style, r); if (mesh == null) continue; Vec3 size = room.box.Size; int want = Math.Min(4, 1 + (int)(size.x * size.z / 40)); for (int i = 0; i < want * 5 && want > 0 && hangings.Count < Most; i++)
                {
                    Vec3 from = new Vec3(r.Range(room.box.min.x + 0.4f, room.box.max.x - 0.4f), room.box.min.y + size.y * 0.55f, r.Range(room.box.min.z + 0.4f, room.box.max.z - 0.4f)); string kind = Kind(room.style, r); float turn = r.Range(0, Mathx.Tau), length = r.Range(0.6f, 1.15f);
                    if (!w.world.Raycast(from, from.WithY(room.box.max.y + 0.3f), out Hit top, ColliderFlags.Minor | ColliderFlags.SeeThrough) || top.normal.y > -0.9f || top.solid.device >= 0) continue; float free = top.position.y - room.box.min.y; if (free < 2.1f) continue; length = Math.Min(length, free - 1.75f); if (length < 0.35f) continue; Vec3 at = top.position; bool clear = true; foreach (Vec3 d in new[] { Vec3.Right, Vec3.Right * -1, Vec3.Forward, Vec3.Forward * -1 }) if (w.world.Raycast(at + Vec3.Down * 0.1f, at + Vec3.Down * 0.1f + d * 0.32f, out _) || w.world.Raycast(at + Vec3.Down * length, at + Vec3.Down * length + d * 0.4f, out _)) clear = false;
                    if (!clear || w.world.Raycast(at + Vec3.Down * 0.05f, at + Vec3.Down * (length + 0.15f), out _) || w.level.lights.Exists(l => Vec3.Distance(l.position, at) < 0.9f) || hangings.Exists(h => Vec3.Distance(h.at, at) < 1.4f)) continue; hangings.Add(new Hanging { mesh = kind, at = at, length = length, yaw = turn, room = room.id, quiet = 9 }); want--;
                }
            }
        }
        static string Kind(RoomStyle s, Rng r)
        {
            switch (s) { case RoomStyle.Overgrown: case RoomStyle.Garden: return "hangroot"; case RoomStyle.Industrial: case RoomStyle.Reactor: case RoomStyle.Freight: case RoomStyle.Core: return r.Chance(0.55f) ? "hangchain" : "hangcable"; case RoomStyle.Tunnel: case RoomStyle.Relay: case RoomStyle.Containment: return r.Chance(0.3f) ? "hangchain" : "hangcable"; case RoomStyle.Corridor: case RoomStyle.Lab: case RoomStyle.Ward: case RoomStyle.Quarters: return "hangcable"; default: return null; }
        }

        // ---- what shakes it

        /// <summary>The ground shakes: how hard (1 = a Brute lands next to it), and how far one feels it.</summary>
        public void Shake(Vec3 at, float strong, float far)
        {
            tremors[nextTremor] = new Tremor { at = at, strong = strong, far = far }; nextTremor = (nextTremor + 1) % tremors.Length; foreach (Hanging h in hangings) { float d = Vec3.Distance(h.at, at); if (d > far * 1.4f) continue; float k = strong * (1 - d / (far * 1.4f)); Vec3 way = (h.Tip - at).Flat.Normalized; Push(h, way * (k * 1.5f) + new Vec3(rng.Range(-0.4f, 0.4f), 0, rng.Range(-0.4f, 0.4f)) * k); }
            if (place == null || strong < 0.35f) return; int crumbs = (int)(strong * 5); for (int i = 0; i < crumbs; i++) { Vec3 p = at + new Vec3(rng.Range(-1f, 1f), 0.3f, rng.Range(-1f, 1f)) * (far * 0.45f); if (!place.world.Raycast(p, p + Vec3.Up * 5, out Hit h, ColliderFlags.Minor)) continue; if (h.normal.y > -0.8f || h.distance < 0.8f) continue; air.Crumble(h.position); }
        }
        static void Push(Hanging h, Vec3 v) { Vec3 l = Quat.FromYaw(-h.yaw) * v; h.vLean -= l.z / h.length; h.vSide += l.x / h.length; }

        public void Event(in GameEvent e, MatchState s)
        {
            Vec3 at = e.position; switch (e.kind)
            {
                case EventKind.Slam: Shake(at, 1.1f, 10); break; case EventKind.ChargeCrash: Shake(at, 1.3f, 11); break; case EventKind.DoorBroken: Shake(at, 0.9f, 8); break; case EventKind.DoorHit: Shake(at, 0.45f, 5); break; case EventKind.FlashBang: Shake(at, 0.8f, 9); break; case EventKind.PulseWave: Shake(at, 0.7f, 8); break;
                case EventKind.Scream: Shake(at, 0.5f, 12); break; case EventKind.Breach: Shake(at, 1.2f, 12); break; case EventKind.GeneratorOn: Shake(at, 0.4f, 9); break; case EventKind.Died: Actor a = e.actor >= 0 && e.actor < s.actors.Length ? s.actors[e.actor] : null; if (a != null && Heavy(a)) Shake(at, 0.8f, 8); break;
                case EventKind.ArcFired: Shake(at, 0.4f, 7); Spit(at, 5, 40); break; case EventKind.Zap: if (e.target < 0) Spit(at, 1.2f, 14); break; case EventKind.ElectricFault: Spit(at, 6, 30); break;
            }
        }
        static bool Heavy(Actor a) => a.creature == Creature.Brute || a.creature == Creature.Warden;
        /// <summary>Machines near a current go on sparking for a while.</summary>
        void Spit(Vec3 at, float near, float seconds) { if (place == null) return; foreach (DeviceDef d in place.level.devices) if (d.kind != DeviceKind.GrowthNode && d.kind != DeviceKind.Pane && d.kind != DeviceKind.Platform && d.id < spit.Length && Vec3.Distance(d.position, at) < near) spit[d.id] = Math.Max(spit[d.id], seconds); }

        // ---- every frame

        public void Update(MatchState s, in Pose me, int seat, float dt)
        {
            if (place == null || dt <= 0) return; time += dt; rattleIn -= dt; for (int i = 0; i < tremors.Length; i++) tremors[i].age += dt; if (s != null) { Bodies(s, me, dt); Doors(s, me.head, dt); Carts(s, me.head, dt); } Swing(s, me, seat, dt); known = true;
        }
        void Bodies(MatchState s, in Pose me, float dt)
        {
            foreach (Actor a in s.actors)
            {
                if (!a.InPlay || a.life == Life.Dying) { step[a.index] = 0; continue; } float v = a.pose.velocity.Flat.Length; if (Vec3.Distance(a.pose.head, me.head) > 20 || v < 0.7f) continue; step[a.index] += v * dt; bool heavy = Heavy(a); float stride = heavy ? 1.1f : 1.7f; if (step[a.index] < stride) continue; step[a.index] = 0; if (heavy) Shake(a.pose.head + Vec3.Down, Mathx.Clamp01(0.16f + v * 0.09f), 6.5f);
                if (v > (heavy ? 1 : 3.4f) && place.world.Raycast(a.pose.head, a.pose.head + Vec3.Down * 2.2f, out Hit g, ColliderFlags.Minor) && g.normal.y > 0.6f) air.Trod(g.position, a.pose.velocity.Flat.Normalized * -0.35f, g.solid.surface, heavy ? 1 : 0.45f);
            }
        }
        /// <summary>Wheels rattle and a heavy case scrapes, as fast as they go.</summary>
        void Carts(MatchState s, Vec3 eye, float dt)
        {
            foreach (Item it in s.items)
            {
                if (!Heft.Rolls(it.kind) || it.where != ItemWhere.World) continue; Vec3 was = rolled[it.index]; rolled[it.index] = it.position; float go = Vec3.FlatDistance(was, it.position); if (was == Vec3.Zero || go > 1 || Vec3.Distance(it.position, eye) > 18) continue; run[it.index] += go; bool wheels = it.kind == ItemKind.Trolley; if (run[it.index] < (wheels ? 0.34f : 0.26f)) continue; run[it.index] = 0;
                float v = Mathx.Clamp01(go / dt / 3); heard(wheels ? "hand_grating" : "scratch", it.position, 0.16f + 0.4f * v, 16, wheels ? rng.Range(0.55f, 0.75f) + 0.3f * v : rng.Range(0.45f, 0.6f)); if (!wheels) air.Puff(it.position + Vec3.Down * 0.27f, new Vec3(rng.Range(-0.3f, 0.3f), 0.1f, rng.Range(-0.3f, 0.3f)), 0.08f, 0.8f, new Vec3(0.34f, 0.33f, 0.31f), 0.25f);
            }
        }
        readonly Vec3[] rolled = new Vec3[MatchState.MaxItems]; readonly float[] run = new float[MatchState.MaxItems];
        /// <summary>A door that begins to move sheds dust along its edge, and whatever hangs near it feels the draught.</summary>
        void Doors(MatchState s, Vec3 eye, float dt)
        {
            for (int i = 0; i < door.Length && i < s.devices.Length; i++)
            {
                DeviceNow n = s.devices[i]; DeviceDef d = place.level.devices[i]; float was = door[i]; door[i] = n.value; if (spit[i] > 0) { spit[i] -= dt; if (rng.Chance(dt * 0.9f) && Vec3.Distance(d.position, eye) < 15) { air.Short(d.position + new Vec3(rng.Range(-0.5f, 0.5f) * Math.Min(1, d.half.x * 2), rng.Range(-0.5f, 0.5f) * Math.Min(2, d.half.y * 2), rng.Range(-0.5f, 0.5f) * Math.Min(1, d.half.z * 2))); heard("arc", d.position, 0.22f, 9, 1.5f); } }
                if (d.kind > DeviceKind.BlastDoor || !known) continue; bool moves = Math.Abs(n.value - was) > 0.002f; if (!moves) { still[i] += dt; continue; } float rest = still[i]; still[i] = 0; if (rest < 6 || Vec3.Distance(d.position, eye) > 16) continue; float k = Mathx.Clamp01(rest / 60); bool wide = d.half.x > d.half.z; Vec3 along = wide ? Vec3.Right : Vec3.Forward; float w = Math.Max(d.half.x, d.half.z);
                for (int j = 0; j < 3 + (int)(k * 6); j++) air.Puff(d.position + along * rng.Range(-w, w) + Vec3.Up * (d.half.y - 0.05f), Vec3.Down * rng.Range(0.1f, 0.5f), 0.05f + 0.05f * k, 1.3f, new Vec3(0.34f, 0.33f, 0.31f), 0.18f + 0.18f * k); foreach (Hanging h in hangings) { float f = Vec3.Distance(h.at, d.position); if (f < 5) Push(h, (h.Tip - d.position).Flat.Normalized * (0.5f * (1 - f / 5))); }
            }
        }
        void Swing(MatchState s, in Pose me, int seat, float dt)
        {
            int n = 0; if (s != null) foreach (Actor a in s.actors) { if (!a.InPlay) continue; Pose p = a.index == seat ? me : a.pose; hands[n++] = p.head; if (p.Has(1)) hands[n++] = p.left; if (p.Has(2)) hands[n++] = p.right; } else { hands[n++] = me.head; hands[n++] = me.left; hands[n++] = me.right; }
            for (int i = 0; i < hangings.Count; i++)
            {
                Hanging h = hangings[i]; if (Vec3.SqrDistance(h.at, me.head) > 26 * 26) continue; float pull = 9.8f / h.length, drag = h.mesh == "hangroot" ? 1.5f : h.mesh == "hangcable" ? 0.9f : 0.5f, air_ = 0.035f; h.quiet += dt; Vec3 rod = (h.Tip - h.at) * (1 / h.length);
                for (int k = 0; k < n; k++)
                {   // what touches it takes it along
                    float l = Mathx.Clamp(Vec3.Dot(hands[k] - h.at, rod), 0, h.length); Vec3 off = h.at + rod * l - hands[k]; float r = 0.14f, d = off.Length; if (d > r || l < 0.1f || d < 1e-4f) continue; Vec3 way = (off - rod * Vec3.Dot(off, rod)).Normalized; Push(h, way * ((r - d) * 90 * dt * h.length / l + 0.4f * dt)); if (h.quiet > 0.5f) heard(h.mesh == "hangroot" ? "hand_organic" : h.mesh == "hangcable" ? "hand_rubber" : "hand_grating", h.Tip, 0.4f, 12, h.mesh == "hangchain" ? 1.5f : 1); h.quiet = 0;
                }
                h.vLean += (-(float)Math.Sin(h.lean) * pull - h.vLean * drag + air_ * (float)Math.Sin(time * 0.9f + i)) * dt; h.vSide += (-(float)Math.Sin(h.side) * pull - h.vSide * drag + air_ * (float)Math.Sin(time * 0.7f + i * 2)) * dt; h.lean += h.vLean * dt; h.side += h.vSide * dt;
                if (Math.Abs(h.lean) > 1.1f) { h.lean = Mathx.Clamp(h.lean, -1.1f, 1.1f); h.vLean *= -0.3f; } if (Math.Abs(h.side) > 1.1f) { h.side = Mathx.Clamp(h.side, -1.1f, 1.1f); h.vSide *= -0.3f; }
            }
        }

        // ---- to be drawn

        /// <summary>How far something at this place is shaken out of its rest right now, in metres.</summary>
        public Vec3 Tremble(Vec3 at, int which)
        {
            float k = 0; for (int i = 0; i < tremors.Length; i++) { ref Tremor t = ref tremors[i]; if (t.strong <= 0 || t.age > 0.6f) continue; float d = Vec3.Distance(t.at, at); if (d < t.far) k += t.strong * (1 - d / t.far) * (1 - t.age / 0.6f); } if (k < 0.03f) return Vec3.Zero; k = Math.Min(1, k) * 0.006f; float w = time * 71 + which * 1.7f; return new Vec3((float)Math.Sin(w), (float)Math.Sin(w * 1.31f) * 0.4f, (float)Math.Sin(w * 0.83f)) * k;
        }
        /// <summary>Adds the nearest hangings, and lets what stands loosely tremble.</summary>
        public void Parts(Func<int, bool> seen, Vec3 eye, List<Part> parts)
        {
            Vec3 loud = Vec3.Zero; bool glass = false, any = false; for (int i = 0; i < parts.Count; i++) { Part p = parts[i]; bool pane = p.mesh == "glass"; if (!pane && p.mesh != "cabinet" && p.mesh != "ventcover" && !p.mesh.StartsWith("door_", StringComparison.Ordinal) && !p.mesh.StartsWith("shutter_", StringComparison.Ordinal)) continue; Vec3 t = Tremble(p.at, i); if (t == Vec3.Zero) continue; p.at += t; parts[i] = p; if (!any || Vec3.SqrDistance(p.at, eye) < Vec3.SqrDistance(loud, eye)) { loud = p.at; glass = pane; any = true; } }
            if (any && rattleIn <= 0 && Vec3.Distance(loud, eye) < 9) { rattleIn = rng.Range(0.35f, 0.7f); heard(glass ? "hand_glass" : "hand_grating", loud, glass ? 0.3f : 0.35f, 13, glass ? 1.5f : 0.7f); }
            int n = 0; float reach = 15; for (int i = 0; i < hangings.Count && n < Shown; i++) { Hanging h = hangings[i]; if (!seen(h.room) || Vec3.SqrDistance(h.at, eye) > reach * reach) continue; n++; parts.Add(new Part(h.mesh, h.at, h.Turn) { scale = new Vec3(1, h.length, 1) }); }
        }
    }
}
