using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>What somebody on two legs wants to do. Ahead and side are from -1 to 1, seen from where they look.</summary>
    public struct WalkInput { public float ahead, side, yaw, pitch; public bool run, jump, duck, crawl; }

    /// <summary>How a body stands and how fast its legs are. Metres from the soles to the eyes, metres in a second.</summary>
    public sealed class WalkProfile
    {
        /// <summary>A person on two legs, and not one of those that go on all fours.</summary>
        public bool upright; public float stand = 1.6f, crouch = 1.0f, crawl = 0.45f, radius = 0.18f, headRadius = 0.17f, walk = 2.9f, run = 5.3f, creep = 1.5f, onKnees = 1.25f, jump = 4.9f, climb = 2.1f; public bool climbsAnything, canClimb = true; public float grip;
        /// <summary>The same limits as for a body that is moved by its arms: nobody is stronger for sitting at a desk.</summary>
        public static WalkProfile Of(BodyProfile b, Creature c, Life l)
        {
            if (l == Life.Downed) return new WalkProfile { upright = true, stand = 0.45f, crouch = 0.45f, walk = 0.35f, run = 0.45f, creep = 0.35f, onKnees = 0.35f, jump = 0, canClimb = false };
            if (c == Creature.None) return new WalkProfile { upright = true, grip = b.sureGrip, canClimb = b.canGrip, walk = b.canGrip ? 2.9f : 1, run = b.canGrip ? 5.3f : 1.6f, jump = b.canGrip ? 4.9f : 1 };
            float tall = b.bodyDrop + b.bodyRadius; return new WalkProfile { stand = tall, crouch = Math.Max(0.5f, tall - 0.22f), radius = b.bodyRadius, headRadius = b.headRadius, walk = 3.4f * b.speed, run = 5.9f * b.speed, creep = 1.8f * b.speed, onKnees = 1.5f * b.speed, jump = 5.7f * b.lift, climb = c == Creature.Stalker ? 3.2f : 2.1f, climbsAnything = b.climbsAnything, grip = b.sureGrip };
        }
    }

    public enum WalkMode : byte { Legs, Climb, Hang, Over, Swim }

    /// <summary>
    /// Somebody on legs: walks, runs, ducks, crawls, jumps, climbs over what is too high to step on, goes up ladders and pipes, hangs from what is overhead,
    /// and swims. For keys and a mouse only; whoever wears a headset is moved by <see cref="ArmLocomotion"/>, and nothing of this runs then.
    /// </summary>
    public sealed class WalkLocomotion
    {
        public readonly CollisionWorld world; public WalkProfile body = new WalkProfile { upright = true };
        /// <summary>Where the soles are, and how high the eyes are above them.</summary>
        public Vec3 feet, velocity; public float eye = 1.6f; public WalkMode mode { get; private set; }
        public bool Grounded { get; private set; } public Solid Ground { get; private set; } public float Wet { get; private set; }
        /// <summary>Multiplies every speed; multiplies the jump; seconds in which the legs have no say, after a blow or a leap.</summary>
        public float boost = 1, spring = 1, thrown;
        /// <summary>For a moment the body bends down so far that the eyes are at this height above the soles, to reach something low. 0 = no.</summary>
        public float stoop;
        public readonly List<MoveEvent> events = new List<MoveEvent>(8);
        /// <summary>What is held while climbing: a place for each hand, in the world.</summary>
        public readonly Vec3[] holds = new Vec3[2]; /// <summary>There is something to climb or to get over in front of the body.</summary>
        public bool Climbs { get; private set; } /// <summary>Goes up by one with every step of the feet, in whole numbers and what is in between.</summary>
        public float strides; public bool Climbing => mode == WalkMode.Climb || mode == WalkMode.Hang || mode == WalkMode.Over;
        public Vec3 Head => feet + Vec3.Up * (eye + ease); public Vec3 SafeSpot { get; private set; }

        const float Gravity = 12.5f, Skin = 0.004f; float ease, noGrab, airFor, pushFor, lookIn, safeAge, tight, tightFor, paddle; bool jumpWas, duckWas, wetWas; Vec3 from, to, side, around; bool caught; float caughtFor; bool rounds; float overFor, overTime; int hand; readonly List<Hit> touched = new List<Hit>(8);
        ColliderFlags Skip => body.radius > 0.26f ? 0 : ColliderFlags.BigOnly;
        public WalkLocomotion(CollisionWorld world) { this.world = world; }

        void Emit(MoveEventKind k, int h, Vec3 at, float speed, Solid s) { if (events.Count < 16) events.Add(new MoveEvent { kind = k, hand = h, position = at, normal = Vec3.Up, speed = speed, surface = s?.surface ?? SurfaceType.Concrete, device = -1 }); }

        /// <summary>Puts the eyes somewhere. The feet find the floor below, and the legs stretch as far as the ceiling lets them.</summary>
        public void Teleport(Vec3 head)
        {
            mode = WalkMode.Legs; velocity = Vec3.Zero; ease = 0; thrown = noGrab = tightFor = 0; Climbs = false; Grounded = false; Ground = null;
            if (world.SphereCast(head, head + Vec3.Down * 1.9f, 0.12f, out Hit f, Skip)) { feet = new Vec3(head.x, f.position.y - 0.12f, head.z); Grounded = true; Ground = f.solid; } else feet = head + Vec3.Down * Math.Min(body.stand, 0.7f);
            eye = Mathx.Clamp(head.y - feet.y, Math.Min(body.crawl, body.stand), body.stand); SafeSpot = head; safeAge = 0;
        }

        /// <summary>How high the eyes can be above a place for the soles, before the head meets something.</summary>
        float Room(Vec3 at, float want) { Vec3 low = at + Vec3.Up * (body.headRadius + 0.06f); float up = want - body.headRadius - 0.06f; return up <= 0 ? want : world.SphereCast(low, low + Vec3.Up * (up + 0.02f), body.headRadius - 0.01f, out Hit h, Skip) ? Math.Max(0, h.position.y - at.y - 0.02f) : want; }
        float Rise => Mathx.Clamp(eye * 0.27f, 0.16f, 0.43f);

        public void Update(float dt, in WalkInput i)
        {
            if (dt <= 0) return; dt = Math.Min(dt, 0.1f); Ride(); int n = Math.Max(1, (int)Math.Ceiling(dt * 90 - 0.05f)); float h = dt / n; for (int k = 0; k < n; k++) { Step(h, i, i.jump && !jumpWas, i.duck && !duckWas); jumpWas = i.jump; duckWas = i.duck; }
            if (!feet.IsFinite || !velocity.IsFinite || Head.y < world.killY) { Vec3 back = SafeSpot; Teleport(back); Emit(MoveEventKind.Rescue, -1, back, 0, null); }
        }

        void Ride() { if (mode != WalkMode.Legs || !Grounded || Ground == null || !Ground.Has(ColliderFlags.Moving) || Ground.frameMove.SqrLength > 1) return; feet += Ground.frameMove; }

        void Step(float dt, in WalkInput i, bool jumped, bool ducked)
        {
            Vec3 ahead = Vec3.FromYaw(i.yaw), right = new Vec3(ahead.z, 0, -ahead.x), wish = ahead * i.ahead + right * i.side; float l = wish.Length; if (l > 1) wish /= l; l = Math.Min(l, 1); thrown = Math.Max(0, thrown - dt); noGrab -= dt; tightFor -= dt; ease = Mathx.MoveTowards(ease, 0, dt * (1.2f + Math.Abs(ease) * 9)); Water(i);
            if (thrown > 0 && mode != WalkMode.Legs && mode != WalkMode.Swim) mode = WalkMode.Legs;
            switch (mode)
            {
                case WalkMode.Over: Over(dt); return;
                case WalkMode.Climb: Tall(dt, body.stand); Climb(dt, i, ahead, right, jumped, ducked); return;
                case WalkMode.Hang: Tall(dt, body.stand); Hang(dt, wish, l, ahead, jumped, ducked); return;
                case WalkMode.Swim: Swim(dt, i, ahead, right, jumped); return;
            }
            // How tall the body is: as it is asked to be, no taller than the ceiling, and smaller by itself in front of a low way.
            bool low = i.duck || i.crawl; float want = i.crawl ? body.crawl : i.duck ? body.crouch : body.stand; if (stoop > 0) want = Math.Min(want, Math.Max(body.crawl, stoop)); if (tightFor > 0) want = Math.Min(want, tight); Tall(dt, want);
            float share = Mathx.Clamp01((eye - body.crouch) / Math.Max(0.01f, body.stand - body.crouch)), knees = Mathx.Clamp01((eye - body.crawl) / Math.Max(0.01f, body.crouch - body.crawl)); float speed = Mathx.Lerp(Mathx.Lerp(body.onKnees, body.creep, knees), i.run && i.ahead > -0.1f ? body.run : body.walk, low ? 0 : share) * boost * (i.ahead < -0.1f ? 0.8f : 1); if (Wet > 0) speed *= 1 - 0.45f * Mathx.Clamp01(Wet / 1.2f);
            Vec3 flat = velocity.Flat, goal = wish * speed; if (thrown <= 0) { float traction = Grounded && Ground != null ? Mathx.Lerp(world.Surface(Ground.surface).traction, 1, body.grip) : 1, pull = Grounded ? (l > 0.05f ? 34 : 26) * Mathx.Clamp(traction, 0.12f, 1) : l > 0.05f ? 11 : 1.2f; flat += (goal - flat).ClampLength(pull * dt); velocity.x = flat.x; velocity.z = flat.z; }

            if (jumped && thrown <= 0 && body.canClimb && noGrab <= 0)
            {   // up onto something, or onto a ladder; otherwise it is a jump
                Vec3 way = l > 0.1f && Vec3.Dot(wish, ahead) < 0.3f ? wish.Normalized : ahead; if (Ledge(way, Grounded ? 2.25f : 2.1f, i.pitch < -0.3f, out Vec3 top)) { Begin(top, way); return; } if (Hold(ahead, true, out Hit t)) { Attach(t); return; }
            }
            if (jumped && (Grounded || airFor < 0.1f) && body.jump > 0 && thrown <= 0) { velocity.y = body.jump * spring * (eye < body.crouch * 0.8f ? 0.55f : 1); Grounded = false; Ground = null; airFor = 1; leapt = true; Emit(MoveEventKind.Push, -1, feet, 3, null); }
            if (body.canClimb && thrown <= 0 && noGrab <= 0)
            {
                if (l > 0.3f && Vec3.Dot(wish, ahead) > 0.5f && Hold(ahead, false, out Hit rung) && (Grounded ? rung.distance < 0.34f && i.pitch < 0.9f && Room(feet, eye + 0.5f) > eye + 0.3f : velocity.y < 1)) { Attach(rung); return; }
                if (!Grounded && velocity.y < -2.4f && !i.duck) for (int k = 1; k < 8; k++) if (Hold(Quat.FromYaw(k * Mathx.Pi / 4) * ahead, false, out rung)) { Attach(rung); caught = true; caughtFor = 0.8f; return; }      // whoever falls past a ladder catches it
                if (!Grounded && airFor > 0.08f && (i.jump || leapt && i.ahead > 0.3f) && Ledge(ahead, 2.1f, false, out Vec3 edge) && (i.jump || edge.y > feet.y + 0.35f)) { Begin(edge, ahead); return; }
                if (!Grounded && i.jump && airFor > 0.12f && Above(Vec3.Zero, 0.5f, out Hit bar)) { mode = WalkMode.Hang; velocity = Vec3.Zero; from = bar.position; Grounded = false; Emit(MoveEventKind.Grab, 1, bar.position, 2, bar.solid); Both(bar.position, ahead); return; }
            }
            lookIn -= dt; if (lookIn <= 0) { lookIn = 0.12f; Climbs = body.canClimb && (Ledge(ahead, 2.25f, false, out _) || Hold(ahead, true, out _)); }

            if (!Grounded) { velocity.y -= Gravity * dt; airFor += dt; } else { airFor = 0; leapt = false; } velocity = velocity.ClampLength(18); Vec3 was = feet; Move(velocity * dt, true); Floor(dt); if (l > 0.3f) Squeeze(wish, low, dt, was);
            if (Grounded)
            {   // the feet
                float v = velocity.FlatLength, stride = Mathx.Lerp(0.55f, eye < body.crouch * 0.8f ? 0.5f : 1.15f, Mathx.Clamp01((v - 1) / 4.5f)); if (v > 0.35f) { float before = strides; strides += v * dt / stride; if ((int)strides != (int)before) { hand = 1 - hand; Emit(MoveEventKind.Step, -1, feet + right * (hand == 0 ? -0.1f : 0.1f), v * (low ? 0.45f : 1), Ground); } }
                safeAge += dt; if (safeAge > 1.2f && velocity.Length < 6 && !(Ground?.Has(ColliderFlags.Moving) ?? false)) { SafeSpot = Head; safeAge = 0; }
            }
        }

        /// <summary>The eyes go up and down with the knees, never through the ceiling. In the air and in the water the legs are drawn up instead.</summary>
        void Tall(float dt, float want)
        {
            want = Math.Min(want, body.stand); float now = Mathx.MoveTowards(eye, want, dt * (want < eye ? 5 : 3.6f)), room = Room(feet, Math.Max(now, 0.3f)); now = Math.Max(Math.Min(now, room), Math.Min(body.crawl, body.stand) * 0.9f); if (now > eye && !world.Free(feet + Vec3.Up * (now + ease), body.headRadius - 0.03f, Skip)) now = eye; if (mode == WalkMode.Swim) feet.y += eye - now; eye = now;
        }

        /// <summary>Moves the body sideways and up or down, in short steps, sliding along whatever is in the way. What is lower than a step does not count.</summary>
        void Move(Vec3 by, bool steps)
        {
            int n = Mathx.Clamp((int)Math.Ceiling(by.Length / 0.06f), 1, 40); Vec3 part = by / n; float r = body.radius, lift = steps ? Rise : 0.02f; for (int k = 0; k < n; k++)
            {
                Vec3 safe = feet, p = feet + part; float low = Math.Min(lift + r, eye), span = Math.Max(0, eye - low); int balls = 1 + (int)Math.Ceiling(span / (r * 1.5f));
                for (int turn = 0; turn < 4; turn++)
                {
                    bool moved = false; for (int j = 0; j < balls; j++)
                    {
                        float y = balls == 1 ? eye : low + span * j / (balls - 1), size = j == balls - 1 ? Math.Min(r, body.headRadius) : r; Vec3 q = p + Vec3.Up * y, o = q; touched.Clear(); if (!world.PushOut(ref q, size, touched, Skip)) continue; Vec3 d = q - o; if (Grounded && steps) d.y = 0; p += d; moved = d.SqrLength > 1e-10f;
                        foreach (Hit t in touched) { Vec3 m = t.normal; if (Grounded && steps) { m = m.Flat; if (m.SqrLength < 0.04f) continue; m = m.Normalized; } float into = Vec3.Dot(velocity, m); if (into < 0) { velocity -= m * into; if (into < -4 && Math.Abs(m.y) < 0.6f) Emit(MoveEventKind.Bump, -1, t.position, -into, t.solid); } }
                    }
                    if (!moved) break;
                }
                if (!world.Free(p + Vec3.Up * (eye + ease), Math.Max(0.1f, Math.Min(r, body.headRadius) - 0.04f), Skip) && !world.Free(p + Vec3.Up * eye, 0.1f, Skip)) { feet = safe; return; } feet = p;
            }
        }

        /// <summary>What is under the soles: on it, up a step, down a step, or nothing.</summary>
        void Floor(float dt)
        {
            float r = Math.Min(0.14f, body.radius), high = Rise + r + 0.05f, down = Grounded ? 0.34f : Math.Max(0, -velocity.y * dt) + 0.01f; bool was = Grounded; float fall = velocity.y; if (!was && fall > 0.6f) { Grounded = false; Ground = null; return; } if (thrown > 0 && fall > 0.6f) { Grounded = false; Ground = null; return; }
            Vec3 a = feet + Vec3.Up * high; if (!world.Free(a, r - 0.02f, Skip)) { high = r + 0.03f; a = feet + Vec3.Up * high; }
            if (!world.SphereCast(a, feet + Vec3.Up * (r - down), r - 0.01f, out Hit h, Skip) || h.normal.y < 0.55f) { if (was) { velocity.y = Math.Min(velocity.y, 0); airFor = 0; } Grounded = false; Ground = null; return; }
            float y = h.position.y - r + 0.01f, up = y - feet.y; if (up > 0.02f && Room(new Vec3(feet.x, y, feet.z), 0.6f) < 0.42f) { return; } if (!was && up < 0 && up < -down - 0.02f) return;
            if (Math.Abs(up) > 0.015f && was) ease -= up; ease = Mathx.Clamp(ease, -0.45f, 0.45f); feet.y = y; Grounded = true; Ground = h.solid; velocity.y = 0; if (!was) { airFor = 0; if (fall < -2.2f) { Emit(MoveEventKind.Land, -1, feet, -fall, h.solid); ease = -Math.Min(0.28f, (-fall - 2) * 0.045f); } }
            float room = Room(feet, eye); if (room < eye) { eye = Math.Max(room, Math.Min(body.crawl, body.stand) * 0.9f); }
        }

        /// <summary>In front of a low way: down, by oneself. Under a table only somebody goes who has ducked already.</summary>
        void Squeeze(Vec3 wish, bool low, float dt, Vec3 was)
        {
            Vec3 way = wish.Normalized; if (Vec3.Dot(feet - was, way) > velocity.FlatLength * dt * 0.5f + 0.004f) { pushFor = 0; if (tightFor > 0 && Room(feet + way * 0.25f, body.stand) < body.stand - 0.05f) tightFor = Math.Max(tightFor, 0.2f); return; } pushFor += dt; if (pushFor < (low ? 0.05f : 0.16f) || !Grounded) return; if (!world.SphereCast(feet + Vec3.Up * eye, feet + Vec3.Up * eye + way * 0.45f, body.headRadius - 0.02f, out Hit b, Skip) && !world.SphereCast(feet + Vec3.Up * (eye * 0.7f), feet + Vec3.Up * (eye * 0.7f) + way * 0.45f, body.radius - 0.02f, out b, Skip)) return; if (!low && b.solid.role == "prop") return;
            for (int k = 0; k < 4; k++) { float e = k == 0 ? body.crouch : k == 1 ? (body.crouch + body.crawl) / 2 : k == 2 ? body.crawl + 0.08f : body.crawl; if (e >= eye - 0.03f) continue; Vec3 c = feet + Vec3.Up * e, d = feet + Vec3.Up * Math.Min(e, Rise * 0.6f + body.radius); if (world.SphereCast(c, c + way * 0.65f, body.headRadius - 0.01f, out _, Skip) || world.SphereCast(d, d + way * 0.65f, body.radius - 0.02f, out _, Skip)) continue; tight = e; tightFor = 0.55f; return; }
        }

        // ---- up and over

        /// <summary>The top of something in front that the hands reach and the body fits on. The nearest one, or the highest for somebody who looks up.</summary>
        bool Ledge(Vec3 way, float reach, bool high, out Vec3 top, bool off = false)
        {
            top = default; bool any = false; float r = 0.13f, least = Rise + 0.03f; reach = Math.Min(reach, body.stand + 0.65f); Vec3 mid = feet + Vec3.Up * Math.Max(0.35f, Math.Min(eye, 0.6f)); float roof = world.SphereCast(mid, feet + Vec3.Up * (reach + 0.5f), r, out Hit c, Skip) ? c.position.y - feet.y : reach + 0.5f;
            Vec3 knee = feet + Vec3.Up * (least + 0.2f); peak = 0; drops = false; if (world.SphereCast(knee, knee + way * (body.radius + 0.5f), 0.08f, out Hit face, Skip) && Math.Abs(face.normal.y) < 0.4f && Vec3.Dot((face.normal * -1).Flat.Normalized, way) > 0.3f) way = (face.normal * -1).Flat.Normalized;      // straight over it, also from an angle
            foreach (float x in Far)
            {
                // Behind a railing the ground may be as low as here: then it is a vault over it.
                bool fence = world.SphereCast(knee, knee + way * (x + body.radius), 0.08f, out Hit bar, Skip) && !bar.solid.Has(ColliderFlags.NoGrip); float over = 0; Vec3 edge = default; float lowest = fence || off ? -0.6f : least;
                for (float y = Math.Min(roof, reach + 1.3f); y > least + 0.3f; y -= 0.22f)
                {
                    Vec3 a = feet + Vec3.Up * y, b = a + way * (x + body.radius); if (world.SphereCast(a, b, r, out _, Skip)) { if (y < reach) fence = true; continue; } if (!world.SphereCast(b, b.WithY(feet.y + lowest + r), r, out Hit h, Skip)) { if (fence && !any && Grounded && mode == WalkMode.Legs && x > 0.4f && y < reach + 0.3f && world.Free(b.WithY(feet.y + 0.5f), r, Skip)) { over = y; edge = b; } continue; } if (h.normal.y < 0.6f) continue; float t = h.position.y - r; if (t - feet.y < lowest || t - feet.y > reach || y < t - feet.y + 0.32f) continue;
                    var land = new Vec3(b.x, t + 0.01f, b.z); if (h.solid.Has(ColliderFlags.NoGrip) && t - feet.y > 1.2f || h.solid.role == "rail" || !world.Free(land + Vec3.Up * (body.radius + 0.03f), body.radius - 0.03f, Skip) || !world.Free(land + Vec3.Up * 0.42f, body.radius - 0.03f, Skip)) continue; if (any && !(high ? land.y > top.y : land.y < top.y)) continue; top = land; any = true;
                    if (y > t - feet.y + 0.6f) { over = y; for (float z = y - 0.11f; z > t - feet.y + 0.3f; z -= 0.11f) { Vec3 c0 = feet + Vec3.Up * z; if (world.SphereCast(c0, c0 + way * (x + body.radius), r, out _, Skip)) break; over = z; } peak = Math.Max(0, feet.y + over - 0.2f - t); } else peak = 0;
                }
                if (!any && over > 0) { top = edge.WithY(feet.y); peak = Math.Max(0.16f, over - 0.2f); drops = any = true; }      // a railing with nothing behind it but the way down
                if (any) return true;
            }
            return false;
        }
        float peak, hump; bool drops, falls;
        /// <summary>Who jumped holds on to an edge by just going on; who walked off one falls into the hole.</summary>
        bool leapt;
        static readonly float[] Far = { 0.12f, 0.28f, 0.46f };

        void Begin(Vec3 top, Vec3 way) { mode = WalkMode.Over; rounds = false; hump = peak > 0.15f ? peak : 0; falls = drops; from = feet; to = top; overFor = 0; float h = top.y - feet.y; overTime = 0.2f + 0.24f * Math.Max(0.3f, h + hump) / Math.Max(0.7f, boost); side = new Vec3(way.z, 0, -way.x); Vec3 e = top - way * 0.1f; holds[0] = e - side * 0.2f; holds[1] = e + side * 0.2f; velocity = Vec3.Zero; Grounded = false; Ground = null; tight = Math.Max(body.crawl, Math.Min(body.crouch, Room(top, body.crouch))); tightFor = 0.05f; Emit(MoveEventKind.Grab, 1, top, 2, null); Climbs = false; }
        void Over(float dt)
        {
            if (rounds) { overFor += dt; float x = Mathx.Smooth(Mathx.Clamp01(overFor / overTime)); feet = Vec3.Lerp(from, to, x); if (x >= 1) { mode = WalkMode.Climb; side = around; rounds = false; } return; }
            overFor += dt; float t = Mathx.Clamp01(overFor / overTime), up = Mathx.Smooth(Mathx.Clamp01(t / 0.72f)), on = Mathx.Smooth(Mathx.Clamp01((t - 0.5f) / 0.5f)); feet = new Vec3(Mathx.Lerp(from.x, to.x, on), Mathx.Lerp(from.y, to.y + hump, up) - hump * Mathx.Smooth(Mathx.Clamp01((t - 0.75f) / 0.25f)), Mathx.Lerp(from.z, to.z, on)); eye = Mathx.MoveTowards(eye, Math.Min(tight, body.stand), dt * 4); float room = Room(feet, eye); if (room < eye) eye = Math.Max(room, Math.Min(body.crawl, body.stand) * 0.9f); if (t < 1) return;
            mode = WalkMode.Legs; Grounded = !falls; velocity = (to - from).Flat.Normalized * 1.2f; tightFor = 0.12f; noGrab = 0.12f; Emit(MoveEventKind.Step, -1, feet, 2, null); if (!world.Free(Head, 0.1f, Skip)) { feet = from; noGrab = 0.5f; }
        }

        // ---- ladders, pipes, shelves

        bool Good(Solid s, bool all) => s.Has(ColliderFlags.Climbable) ? all || s.role == "ladder" || s.role == "chain" || s.capsule && s.half.y > 0.9f && Math.Abs(s.ay.y) > 0.8f : all && body.climbsAnything && !s.Has(ColliderFlags.NoGrip);
        /// <summary>A ladder that is let into a wall is behind its face by a finger's breadth: it can be held all the same.</summary>
        bool Rung(ref Hit h, bool all) { if (Good(h.solid, all)) return true; world.Near(h.position, 0.2f, close, Skip); foreach (Solid s in close) if (s.role == "ladder" && s.Distance(h.position, out _) < 0.13f) { h.solid = s; return true; } return false; }
        readonly List<Solid> close = new List<Solid>();
        /// <summary>Something to climb in this direction, at the height of the hands or of the chest. all = also what one does not simply walk up.</summary>
        bool Hold(Vec3 way, bool all, out Hit h) { foreach (float y in Hands) { Vec3 a = feet + Vec3.Up * (eye * y); if (world.SphereCast(a, a + way * (body.radius + 0.42f), 0.07f, out h, Skip) && Math.Abs(h.normal.y) < 0.6f && Rung(ref h, all)) { h.distance = Math.Max(0, h.distance - body.radius + 0.07f); return true; } } h = default; return false; }
        static readonly float[] Hands = { 1.0f, 0.72f, 0.45f };
        void Attach(in Hit t) { mode = WalkMode.Climb; side = (t.normal * -1).Flat.Normalized; velocity = Vec3.Zero; Grounded = false; Ground = null; tightFor = 0; Climbs = false; Vec3 right = new Vec3(side.z, 0, -side.x); Vec3 at = t.position; holds[0] = at.WithY(feet.y + eye + 0.1f) - right * 0.16f; holds[1] = at.WithY(feet.y + eye - 0.1f) + right * 0.16f; paddle = 0; caught = false; Emit(MoveEventKind.Grab, 1, at, 2, t.solid);
            if (t.solid.role == "ladder") { Vec3 face = t.solid.az.Flat.Normalized; if (Vec3.Dot(face, t.solid.center - feet) < 0) face *= -1; for (int k = 0; k < 2; k++, face *= -1) { Vec3 p = (t.solid.center - face * (body.radius + 0.07f + t.solid.half.z)).WithY(feet.y); if (!Fits(p)) continue; if (k == 0 && Vec3.FlatDistance(p, feet) < 0.1f) return; Shift(p, face, 0.2f); return; } }
        }
        void Leave(Vec3 v, float quiet) { mode = WalkMode.Legs; velocity = v; noGrab = quiet; airFor = 1; leapt = v.y > 1; }

        void Climb(float dt, in WalkInput i, Vec3 ahead, Vec3 right, bool jumped, bool ducked)
        {
            if (ducked) { Leave(Vec3.Zero, 0.45f); return; } if (jumped && !(i.ahead > 0.1f && Vec3.Dot(ahead, side) > 0.2f)) { Vec3 off = (ahead * (Vec3.Dot(ahead, side) > 0.2f ? -1 : 1) + right * i.side).Normalized; Leave(off * 3.8f + Vec3.Up * 3.2f, 0.3f); return; }
            // up where one looks up or straight ahead, down where one looks down
            if (i.ahead < 0.1f || (caughtFor -= dt) < 0) caught = false; float go = i.ahead * (i.pitch > 0.75f ? -1 : 1); if (Vec3.Dot(ahead, side) < -0.4f) go = i.ahead; if (caught) go = Math.Min(go, 0); bool above = false, any = false; Hit at = default; foreach (float y in Reaches) { Vec3 a = feet + Vec3.Up * (eye + y); if (world.SphereCast(a, a + side * (body.radius + 0.5f), 0.07f, out Hit h, Skip) && Rung(ref h, true)) { if (!any) at = h; any = true; if (y >= -0.1f || h.solid.Max.y > feet.y + eye + 0.12f) above = true; } }
            if (!any) { if (go > 0.1f && (Ledge(side, 1.6f, false, out Vec3 e1) || Ledge(ahead, 1.6f, false, out e1))) { Begin(e1, side); return; } Leave(Vec3.Zero, 0.2f); return; }
            Vec3 n = (at.normal * -1).Flat; if (n.SqrLength > 0.2f && !at.solid.capsule) side = n.Normalized; else if (at.solid.capsule) { Vec3 c = (at.solid.center - feet).Flat; if (c.SqrLength > 0.01f) side = c.Normalized; }
            if (go > 0.1f)
            {   // at the upper end: over the edge, on whichever side there is one
                if ((!above || !(Room(feet, eye + 0.12f) > eye + 0.1f)) || paddle > 0.25f) { Vec3 first = Vec3.Dot(ahead, side) < 0.5f ? ahead : side, other = Vec3.Dot(ahead, side) < 0.5f ? side : ahead; if (Ledge(first, 1.7f, false, out Vec3 e, !above) || Ledge(other, 1.7f, false, out e, !above) || Ledge(new Vec3(side.z, 0, -side.x), 1.7f, false, out e, !above) || Ledge(new Vec3(-side.z, 0, side.x), 1.7f, false, out e, !above) || Ledge(side * -1, 1.7f, false, out e, !above)) { Begin(e, (e - feet).Flat.Normalized); return; } if (!above) go = 0; }
            }
            if (go > 0.1f && Room(feet, eye + 0.12f) < eye + 0.1f && Round(at)) return;
            paddle += dt; if (paddle > 0.3f) paddle = 0; float speed = body.climb * boost; Vec3 across = new Vec3(side.z, 0, -side.x); float slide = i.side * (Vec3.Dot(right, across) < 0 ? -1 : 1), gap = at.distance - (body.radius + 0.06f); velocity = Vec3.Up * (go * speed) + across * (slide * 1.2f) + side * Mathx.Clamp(gap * 6, -0.8f, 0.8f); if (at.solid.capsule || at.solid.role == "ladder") velocity += across * (Mathx.Clamp(Vec3.Dot(at.solid.center - feet, across), -0.3f, 0.3f) * 3 * (Math.Abs(i.side) > 0.1f ? 0 : 1));
            if (velocity.y > 0 && Room(feet, 1) < 0.95f) velocity.y = 0; Vec3 was = feet; Vec3 v = velocity; Move(velocity * dt, false); velocity = v; float done = feet.y - was.y; strides += Math.Abs(done) / 0.42f; if (Math.Abs(done) > 1e-4f) { int h = (int)strides & 1; if (h != hand) { hand = h; float y = feet.y + eye + (go > 0 ? 0.32f : -0.12f); holds[h] = (at.position + side * 0.03f).WithY(y) + across * (h == 0 ? -0.15f : 0.15f); Emit(MoveEventKind.Grab, h, holds[h], 1, at.solid); } }
            if (go < -0.1f && world.SphereCast(feet + Vec3.Up * 0.3f, feet + Vec3.Up * 0.05f, 0.12f, out Hit f, Skip) && f.normal.y > 0.6f) Leave(Vec3.Zero, 0.35f);
            for (int h = 0; h < 2; h++) if (Math.Abs(holds[h].y - feet.y - eye) > 0.55f || Vec3.FlatDistance(holds[h], feet) > 0.75f) holds[h] = (at.position + side * 0.03f).WithY(feet.y + eye + 0.1f) + across * (h == 0 ? -0.15f : 0.15f);
        }
        bool Fits(Vec3 p) => world.Free(p + Vec3.Up * eye, body.headRadius - 0.03f, Skip) && world.Free(p + Vec3.Up * (eye * 0.5f), body.radius - 0.05f, Skip);
        void Shift(Vec3 p, Vec3 face, float time) { mode = WalkMode.Over; rounds = true; from = feet; to = p; around = face; overFor = 0; overTime = time; velocity = Vec3.Zero; }
        /// <summary>Something is above the head: round to the side of the ladder or the pipe where it goes on.</summary>
        bool Round(in Hit at)
        {
            Solid s = at.solid; if (!s.capsule && s.role != "ladder") return false; Vec3 c = s.capsule ? s.center + s.ay * Mathx.Clamp((feet.y + eye - s.center.y) / Math.Max(0.3f, s.ay.y), -s.half.y, s.half.y) : s.center; float off = body.radius + 0.07f + (s.capsule ? s.radius : s.half.z); int n = s.capsule ? 8 : 2;
            for (int k = 1; k < n; k++) { Vec3 way = Quat.FromYaw(Mathx.Tau * k / n) * side, p = c - way * off; p.y = feet.y; if (!Fits(p) || Room(p, eye + 0.6f) < eye + 0.5f) continue; Shift(p, way, 0.35f); return true; }
            return false;
        }
        static readonly float[] Reaches = { 0.22f, 0, -0.35f, -0.8f, -1.2f };

        /// <summary>Something overhead that a hand can close around.</summary>
        bool Above(Vec3 off, float reach, out Hit h) { Vec3 a = feet + Vec3.Up * eye + off; return world.SphereCast(a, a + Vec3.Up * (reach + 0.1f), 0.11f, out h, Skip) && (h.solid.Has(ColliderFlags.Climbable) || body.climbsAnything && !h.solid.Has(ColliderFlags.NoGrip)); }
        void Both(Vec3 at, Vec3 way) { Vec3 r = new Vec3(way.z, 0, -way.x) * 0.17f; holds[0] = at - r; holds[1] = at + r; }
        void Hang(float dt, Vec3 wish, float l, Vec3 ahead, bool jumped, bool ducked)
        {
            if (ducked) { Leave(Vec3.Zero, 0.45f); return; } if (jumped) { Leave((l > 0.1f ? wish : ahead) * 4.4f + Vec3.Up * 2.6f, 0.3f); return; } if (!Above(Vec3.Zero, 0.75f, out Hit bar) && !Above(wish * 0.25f, 0.75f, out bar)) { if (Vec3.FlatDistance(from, feet) > 1.05f) { Leave(Vec3.Zero, 0.1f); return; } } else from = bar.position;
            Vec3 v = Vec3.Zero; if (l > 0.1f) { Vec3 way = wish.Normalized; if (Ledge(way, 2.1f, false, out Vec3 e)) { Begin(e, way); return; } for (float x = 0.12f; x < 1; x += 0.12f) if (Above(way * x, 0.75f, out Hit next) && Vec3.FlatDistance(next.position, from) < 1.05f) { v = wish * (2 * boost); break; } }
            v.y = Mathx.Clamp((from.y - 0.36f - feet.y - eye) * 6, -1.6f, 1.6f); velocity = v; Vec3 was = feet; Move(v * dt, false); velocity = v; strides += Vec3.FlatDistance(was, feet) / 0.5f; int h = (int)strides & 1; if (h != hand) { hand = h; Vec3 r = new Vec3(ahead.z, 0, -ahead.x); holds[h] = from + wish * 0.3f + r * (h == 0 ? -0.1f : 0.1f); Emit(MoveEventKind.Grab, h, holds[h], 1, null); } for (int k = 0; k < 2; k++) if (Vec3.Distance(holds[k], Head) > 0.85f) holds[k] = from + new Vec3(ahead.z, 0, -ahead.x) * (k == 0 ? -0.15f : 0.15f);
        }

        // ---- water

        void Water(in WalkInput i)
        {
            WaterVolume w = world.WaterAt(feet + Vec3.Up * 0.1f) ?? (mode == WalkMode.Swim ? world.WaterAt(feet + Vec3.Up * (eye - 0.15f)) : null); float deep = w == null ? 0 : w.level - feet.y; if (mode == WalkMode.Swim) { Wet = w == null ? 0 : Math.Max(0.31f, w.level - Head.y + 0.25f); if (w == null && world.WaterAt(feet + Vec3.Up * 0.02f) == null && world.WaterAt(Head + Vec3.Down * 0.3f) == null) { mode = WalkMode.Legs; Wet = 0; } return; }
            bool now = deep > 0.15f; if (now && !wetWas && velocity.y < -1.5f) Emit(MoveEventKind.Splash, -1, new Vec3(feet.x, w.level, feet.z), -velocity.y, null); wetWas = now; Wet = Math.Max(0, deep); if (mode != WalkMode.Legs || deep < Math.Min(1.3f, body.stand - 0.2f)) return; mode = WalkMode.Swim; Grounded = false; Ground = null; velocity *= 0.5f;
        }
        void Swim(float dt, in WalkInput i, Vec3 ahead, Vec3 right, bool jumped)
        {
            Tall(dt, Math.Min(body.stand, 0.55f)); WaterVolume w = world.WaterAt(feet + Vec3.Up * 0.05f) ?? world.WaterAt(Head + Vec3.Down * 0.2f); if (w == null) return; Vec3 look = Quat.Euler(i.pitch, i.yaw, 0) * Vec3.Forward, wish = look * i.ahead + right * i.side; bool dives = i.duck || i.ahead > 0.1f && i.pitch > 0.45f; if (!dives && Head.y > w.level - 0.25f) wish.y = Math.Max(0, wish.y); wish = wish.ClampLength(1) * ((i.run ? 2.7f : 2) * boost * Math.Max(0.6f, body.walk / 2.9f)); if (i.jump) wish.y = 1.8f; if (i.duck) wish.y = -1.6f;
            float float_ = w.level + 0.13f - Head.y; if (!dives) wish.y = float_ > 0.6f ? Math.Max(wish.y, 1.1f) : Mathx.Clamp(float_ * 4, -1.5f, 1.5f); else wish.y = Math.Min(wish.y, float_ * 4); velocity += (wish - velocity) * Mathx.Clamp01(dt * 5); Vec3 way = i.ahead < -0.1f ? ahead * -1 : ahead;
            if (body.canClimb && Head.y > w.level - 0.3f && (jumped || i.jump || i.ahead > 0.3f)) { if (Hold(ahead, false, out Hit rung)) { Attach(rung); return; } if ((lookIn -= dt) <= 0) { lookIn = 0.1f; if (Ledge(way, eye + (i.jump ? 1.75f : 0.8f), false, out Vec3 top) && top.y > w.level - 0.9f) { Begin(top, way); return; } } }
            float before = strides; strides += velocity.Length * dt / 1.1f; if ((int)strides != (int)before) Emit(MoveEventKind.Stroke, (int)strides & 1, Head + ahead * 0.4f + Vec3.Down * 0.2f, 1.5f, null); Vec3 v = velocity; Move(velocity * dt, false); if (Vec3.Distance(v, velocity) < 0.01f) velocity = v;
            // where it gets shallow the feet find the ground again
            if (!i.duck && world.SphereCast(feet + Vec3.Up * 0.2f, Head + Vec3.Down * 1.35f, 0.13f, out Hit f, Skip) && f.normal.y > 0.6f && w.level - (f.position.y - 0.13f) < 1.15f && Room(f.position + Vec3.Down * 0.13f, 1) > 0.8f) { float h = Head.y; feet.y = f.position.y - 0.13f; eye = h - feet.y; ease = 0; mode = WalkMode.Legs; Grounded = true; Ground = f.solid; velocity.y = 0; }
        }
    }
}
