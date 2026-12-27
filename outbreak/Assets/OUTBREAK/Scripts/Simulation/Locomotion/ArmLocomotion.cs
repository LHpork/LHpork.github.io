using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>Where the headset and the hands are, in the space the headset tracks (metres, floor at 0).</summary>
    public struct TrackedInput
    {
        public Vec3 head, left, right;
        public Quat headRot, leftRot, rightRot;
        public bool leftGrip, rightGrip;
        /// <summary>0 = upright, 1 = drawn in as small as the body gets (ducking, or the crouch button).</summary>
        public float tuck;

        public Vec3 Hand(int i) => i == 0 ? left : right;
        public Quat HandRot(int i) => i == 0 ? leftRot : rightRot;
        public bool Grip(int i) => i == 0 ? leftGrip : rightGrip;
    }

    public enum MoveEventKind : byte { Touch, Push, Grab, Release, Slip, Land, Bump, Splash, Stroke, Rescue, Step }

    /// <summary>Something the player should hear, see or feel. Read and emptied once a frame.</summary>
    public struct MoveEvent
    {
        public MoveEventKind kind;
        /// <summary>0 left, 1 right, -1 the body.</summary>
        public int hand;
        public Vec3 position, normal;
        public float speed;
        public SurfaceType surface;
        public int device;
    }

    public sealed class HandState
    {
        public Vec3 local, previousLocal, goalLocal;
        /// <summary>Where the hand is in the world: never inside anything.</summary>
        public Vec3 position;
        /// <summary>Where the real hand would put it.</summary>
        public Vec3 target;
        public Vec3 anchor, normal, velocity;
        public bool grip, gripBlocked, touching, holding;
        /// <summary>Busy with a lever or a panel button: it follows the real hand and moves nothing but what it holds.</summary>
        public bool busy;
        public Solid solid;
        public SurfaceType surface;
        public float contactTime;
        internal Vec3 fix, stroke, slide;
        internal bool stroking;
        internal float slipQuiet;
    }

    /// <summary>
    /// The arms are the legs. A hand that meets a surface stays where it landed and the body moves instead; when the hands let go, the body keeps the
    /// speed they gave it. On top of that: slippery and grippy materials, climbing, ledges, kicks off walls, a rhythm that rewards clean running,
    /// ducking, swimming, moving platforms, and a guarantee that the head never ends up inside a wall.
    /// </summary>
    public sealed class ArmLocomotion
    {
        struct Sample { public Vec3 move; public float dt; }

        public readonly CollisionWorld world;
        public LocomotionTuning tuning;
        public BodyProfile body = BodyProfile.Survivor();

        /// <summary>Where the origin of the tracked space is in the world, and which way it faces.</summary>
        public Vec3 rig;
        public float yaw;
        public Vec3 velocity, head;
        public Quat headRotation = Quat.Identity;
        public readonly HandState[] hands = { new HandState(), new HandState() };
        public readonly List<MoveEvent> events = new List<MoveEvent>(16);

        public bool Grounded { get; private set; }
        public Solid Ground { get; private set; }
        public SurfaceType GroundSurface { get; private set; }
        /// <summary>0..1: how well the running rhythm is kept. Raises the speed limit.</summary>
        public float Flow { get; private set; }
        /// <summary>How deep the chest is under water, metres.</summary>
        public float Wet { get; private set; }
        public float Tuck { get; private set; }
        public bool Holding => hands[0].holding || hands[1].holding;
        public bool Touching => hands[0].touching || hands[1].touching || Holding;
        /// <summary>0..1 help for new players. It never raises any speed limit.</summary>
        public float assist;
        /// <summary>Makes short arms reach as far as long ones. Kept within fair limits.</summary>
        public float armScale = 1;
        /// <summary>Extra speed from an ability or the environment, multiplies the limits.</summary>
        public float boost = 1; /// <summary>How much harder this body pushes off than others.</summary>
        public float spring = 1;
        /// <summary>Seconds during which hands and floors do not brake the body, after being thrown or pouncing.</summary>
        public float airborneLock;
        /// <summary>A place where it stood safely a moment ago.</summary>
        public Vec3 SafeSpot { get; private set; }

        Vec3 headLocal, previousHead, goalHead;
        Quat headLocalRot = Quat.Identity;
        readonly List<Sample> trail = new List<Sample>(32);
        readonly List<Hit> contacts = new List<Hit>(8);
        float sincePush = 9, paddled, safeAge, airTime, wetBefore, frameTime = 1f / 72, frameShare = 1;
        int lastPushHand = -1;
        readonly float[] drops = new float[3];
        ColliderFlags Skip => body.bodyRadius > 0.26f ? 0 : ColliderFlags.BigOnly;

        public ArmLocomotion(CollisionWorld world, LocomotionTuning tuning = null) { this.world = world; this.tuning = tuning ?? new LocomotionTuning(); }

        Vec3 Turn(Vec3 v)
        {
            float s = Mathx.Sin(yaw), c = Mathx.Cos(yaw);
            return new Vec3(v.x * c + v.z * s, v.y, v.z * c - v.x * s);
        }
        public Vec3 ToWorld(Vec3 local) => rig + Turn(local);
        public Quat ToWorld(Quat local) => Quat.FromYaw(yaw) * local;
        void Emit(MoveEventKind kind, int hand, Vec3 at, Vec3 normal, float speed, Solid s)
        {
            if (events.Count < 24) events.Add(new MoveEvent { kind = kind, hand = hand, position = at, normal = normal, speed = speed, surface = s != null ? s.surface : SurfaceType.Concrete, device = s != null ? s.device : -1 });
        }

        /// <summary>Puts the head at a place in the world, at rest.</summary>
        public void Teleport(Vec3 headPosition, float newYaw)
        {
            yaw = newYaw; velocity = Vec3.Zero; trail.Clear(); Flow = 0; airborneLock = 0;
            head = headPosition; rig = head - Turn(headLocal); SafeSpot = headPosition; safeAge = 0;
            foreach (HandState h in hands) { h.holding = h.touching = false; h.gripBlocked = h.grip; PlaceHand(h); }
        }
        public void Teleport(Vec3 headPosition) => Teleport(headPosition, yaw);

        /// <summary>The headset has moved the origin of its space (the player centred the view): the next frame starts from there, and the body stays where it is.</summary>
        public void Restart() { goalHead = previousHead = Vec3.Zero; trail.Clear(); }

        /// <summary>Snap or smooth turning. It pivots on the head, so the view turns but never slides.</summary>
        public void TurnBy(float radians)
        {
            yaw += radians; rig = head - Turn(headLocal); trail.Clear();
            float s = Mathx.Sin(radians), c = Mathx.Cos(radians);
            velocity = new Vec3(velocity.x * c + velocity.z * s, velocity.y, velocity.z * c - velocity.x * s);
            foreach (HandState h in hands) if (!h.holding) { h.touching = false; PlaceHand(h); }
        }

        /// <summary>Throws the body: a pounce, a charge, a blow.</summary>
        public void Launch(Vec3 newVelocity, float lockSeconds = 0.12f)
        {
            velocity = newVelocity; airborneLock = lockSeconds; trail.Clear();
            foreach (HandState h in hands) { if (h.holding) { h.holding = false; h.gripBlocked = true; } h.touching = false; }
        }

        public void LetGo(int hand) { HandState h = hands[hand]; if (h.holding) { h.holding = false; h.gripBlocked = true; } }

        Vec3 Aim(HandState h)
        {
            Vec3 reach = (h.local - headLocal) * (Mathx.Clamp(armScale, 0.85f, 1.2f) * body.reach);
            return h.target = ToWorld(headLocal + reach.ClampLength(tuning.maxArm * body.reach));
        }

        void PlaceHand(HandState h)
        {
            Aim(h);
            h.position = world.SphereCast(head, h.target, tuning.handRadius, out Hit hit, Skip) ? hit.position : h.target;
            Vec3 p = h.position; world.PushOut(ref p, tuning.handRadius, null, Skip); h.position = p;
        }

        public void Update(float dt, in TrackedInput input)
        {
            if (dt <= 0) return;
            dt = Math.Min(dt, 0.1f);
            int n = Math.Max(1, (int)Math.Ceiling(dt / tuning.step - 0.05f)); float h = dt / n;
            frameTime = dt; frameShare = 1f / n;
            Vec3 headIn = input.head.IsFinite ? input.head : goalHead;
            // The first frame, and the moment tracking comes back after a loss: start from there instead of whipping across the room.
            if (goalHead == Vec3.Zero && previousHead == Vec3.Zero || Vec3.Distance(headIn, goalHead) > 1.2f)
            {
                Vec3 keep = head; headLocal = goalHead = headIn;
                for (int i = 0; i < 2; i++) hands[i].local = hands[i].goalLocal = input.Hand(i);
                rig = keep - Turn(headLocal);
            }
            previousHead = headLocal; goalHead = headIn; headLocalRot = input.headRot;
            for (int i = 0; i < 2; i++)
            {
                HandState hand = hands[i];
                hand.previousLocal = hand.local; hand.goalLocal = input.Hand(i).IsFinite ? input.Hand(i) : hand.local;
                hand.grip = input.Grip(i) && body.canGrip; if (!hand.grip) hand.gripBlocked = false;
            }
            Ride();
            float wantTuck = Math.Max(Mathx.Clamp01(input.tuck), body.tuck);
            for (int i = 1; i <= n; i++)
            {
                float t = (float)i / n;
                headLocal = Vec3.Lerp(previousHead, goalHead, t);
                for (int k = 0; k < 2; k++) hands[k].local = Vec3.Lerp(hands[k].previousLocal, hands[k].goalLocal, t);
                Tuck = Mathx.MoveTowards(Tuck, wantTuck, h * 5);
                Step(h);
            }
            headRotation = ToWorld(headLocalRot);
        }

        /// <summary>Whatever we stand on or hold carries us along.</summary>
        void Ride()
        {
            Solid s = hands[0].holding ? hands[0].solid : hands[1].holding ? hands[1].solid : Grounded ? Ground : null;
            if (s == null || !s.Has(ColliderFlags.Moving) || s.frameMove == Vec3.Zero || s.frameMove.SqrLength > 1) return;
            rig += s.frameMove; head += s.frameMove;
            foreach (HandState h in hands) { h.position += s.frameMove; if (h.holding || h.touching) h.anchor += s.frameMove; }
        }

        float Traction(Solid s) => Mathx.Lerp(world.Surface(s.surface).traction, 1, body.sureGrip);

        void Step(float dt)
        {
            LocomotionTuning T = tuning; Vec3 start = rig;
            sincePush += dt; airborneLock = Math.Max(0, airborneLock - dt);
            if (sincePush > T.flowGap) Flow = Math.Max(0, Flow - T.flowFade * dt);
            velocity.y -= T.gravity * body.gravity * dt;
            velocity *= 1 - T.airDrag * dt;
            Swim(dt); Paddle(dt);
            velocity = velocity.ClampLength(T.terminal);
            rig += velocity * dt;

            // 1. Where does each hand want the body to go?
            int held = 0, planted = 0;
            for (int i = 0; i < 2; i++)
            {
                HandState h = hands[i]; Aim(h);
                bool was = h.touching; h.touching = false; h.fix = Vec3.Zero;
                if (h.busy) { h.contactTime = 0; if (h.holding) h.holding = false; continue; }
                if (h.grip && !h.holding && !h.gripBlocked) TryGrab(h, i);
                if (h.holding && (!h.grip || h.solid != null && !h.solid.enabled)) { h.holding = false; h.contactTime = 0; Emit(MoveEventKind.Release, i, h.position, h.normal, velocity.Length, h.solid); }
                if (h.holding) { h.fix = h.anchor - h.target; held++; h.contactTime += dt; continue; }
                if (airborneLock > 0) { h.contactTime = 0; continue; }
                if (!world.SphereCast(h.position, h.target, T.handRadius, out Hit hit, Skip)) { h.contactTime = 0; continue; }
                float into = -Vec3.Dot(velocity - h.velocity, hit.normal);
                h.touching = true; h.normal = hit.normal; h.solid = hit.solid; h.surface = hit.solid.surface;
                Vec3 fix = (was ? h.position : hit.position) - h.target;
                // On slick surfaces only part of the sideways push reaches the body; the rest is the hand sliding.
                float traction = Traction(hit.solid); Vec3 straight = hit.normal * Vec3.Dot(fix, hit.normal), along = fix - straight;
                h.slide = along * (1 - traction);
                h.fix = straight + along * traction;
                if (!was)
                {
                    h.contactTime = 0;
                    Emit(MoveEventKind.Touch, i, hit.position, hit.normal, Math.Max(0, into) + (h.goalLocal - h.previousLocal).Length / frameTime * 0.5f, hit.solid);
                }
                h.contactTime += dt; planted++;
            }

            // 2. A real grip wins over a flat palm; two of a kind share the work.
            Vec3 want = Vec3.Zero;
            if (held + planted > 0)
            {
                foreach (HandState h in hands) if (held > 0 ? h.holding : h.touching) want += h.fix;
                Vec3 drift = velocity * dt;                       // already in rig: the hands decide about the whole step, drift included
                want = (want / (held > 0 ? held : planted) + drift) * body.pull;
                // However fast the arms are, the body follows no faster than this. The hand slides, or catches up.
                float most = T.flowSpeed * T.haste * body.speed * boost * dt, flat = want.FlatLength;
                if (flat > most) { want.x *= most / flat; want.z *= most / flat; }
                want.y = Mathx.Clamp(want.y, -T.terminal * dt, T.maxLift * T.haste * body.lift * Math.Max(1, boost) * dt);
                want -= drift;
            }

            // 3. Move the head and body there in short steps, sliding along anything solid.
            MoveBody(rig + Turn(headLocal) + want, dt, held + planted > 0);
            rig = head - Turn(headLocal);

            // 4. Settle the hands against where the body ended up.
            for (int i = 0; i < 2; i++)
            {
                HandState h = hands[i]; Vec3 before = h.position; Aim(h);
                if (h.busy) h.position = h.target;
                else if (h.holding)
                {
                    h.position = h.anchor;
                    if (Vec3.Distance(h.target, h.anchor) > T.unstick) { h.holding = false; h.gripBlocked = true; h.contactTime = 0; Emit(MoveEventKind.Release, i, h.position, h.normal, 0, h.solid); PlaceHand(h); }
                }
                else
                {
                    SlideHand(h);
                    if (Vec3.Distance(h.target, h.position) > T.unstick) { PlaceHand(h); h.touching = false; }
                    if (h.touching)
                    {
                        float slip = h.slide.Length / dt; h.slipQuiet -= dt;
                        if (slip > 1.4f && h.slipQuiet <= 0) { h.slipQuiet = 0.16f; Emit(MoveEventKind.Slip, i, h.position, h.normal, slip, h.solid); }
                    }
                }
                h.velocity = (h.position - before) / dt;
            }

            // 5. The hands set the speed, they never add to it, so flailing cannot run away with anybody.
            trail.Add(new Sample { move = rig - start, dt = dt });
            float time = 0; for (int i = 0; i < trail.Count; i++) time += trail[i].dt;
            while (trail.Count > 1 && time - trail[0].dt >= T.launchWindow - 1e-5f) { time -= trail[0].dt; trail.RemoveAt(0); }
            if (held + planted > 0) Push(held, time);
            else { airTime += dt; }
            if (Grounded || held > 0) { airTime = 0; paddled = 0; }

            KeepSafe(dt, held);
        }

        void Push(int held, float time)
        {
            LocomotionTuning T = tuning;
            Vec3 v = Vec3.Zero; for (int i = 0; i < trail.Count; i++) v += trail[i].move;
            v /= Math.Max(time, T.launchWindow);
            float speed = v.Length;
            if (speed <= T.launchThreshold) { if (airborneLock <= 0) velocity = Vec3.Zero; return; }

            HandState lead = hands[0].touching || hands[0].holding ? hands[0] : hands[1]; int leadIndex = lead == hands[0] ? 0 : 1;
            if ((hands[1].touching || hands[1].holding) && hands[1].contactTime < lead.contactTime) { lead = hands[1]; leadIndex = 1; }
            SurfaceInfo info = lead.solid != null ? world.Surface(lead.solid.surface) : world.surfaces[0];
            float launch = T.launch * Mathx.Lerp(info.launch, Math.Max(1, info.launch), body.sureGrip) * (1 + 0.12f * assist) * spring;
            bool wall = lead.touching && Math.Abs(lead.normal.y) < 0.4f;

            // Rhythm: a fresh push with the other hand while already fast.
            float flat = v.FlatLength;
            if (sincePush > 0.12f && lead.contactTime < 0.12f && flat > T.flowFrom && leadIndex != lastPushHand)
            {
                if (sincePush < T.flowGap) Flow = Mathx.Clamp01(Flow + T.flowPerPush);
                sincePush = 0; lastPushHand = leadIndex;
                Emit(MoveEventKind.Push, leadIndex, lead.position, lead.normal, flat, lead.solid);
            }
            else if (flat > T.flowFrom && leadIndex == lastPushHand) sincePush = Math.Min(sincePush, 0.3f);

            float limit = Mathx.Lerp(T.runSpeed, T.flowSpeed, Flow) * body.speed * boost * (lead.solid != null && lead.touching ? Mathx.Lerp(0.72f, 1, Traction(lead.solid)) : 1);
            if (wall) launch *= T.wallLaunch;
            float run = flat > 1e-4f ? Math.Min(launch, limit / flat) : 0;
            var next = new Vec3(v.x * run, Mathx.Clamp(v.y * T.lift * body.lift, -T.maxLift, T.maxLift * body.lift * Math.Max(1, boost)), v.z * run);
            if (wall && !Grounded && held == 0)
            {
                float off = Vec3.Dot(next, lead.normal);
                if (off > 1) next.y = Math.Min(T.maxLift * body.lift, next.y + Math.Min(T.wallKickMax, off * T.wallKick));
            }
            // Assistance keeps the speed of a run through a push that came a little late.
            if (assist > 0 && held == 0 && !wall && lead.contactTime < 0.07f)
            {
                Vec3 old = velocity.Flat, now = next.Flat;
                if (old.Length > now.Length && Vec3.Dot(old.Normalized, now.Normalized) > 0.6f) { Vec3 k = now.Normalized * Mathx.Lerp(now.Length, Math.Min(old.Length, limit), 0.85f * assist); next.x = k.x; next.z = k.z; }
            }
            velocity = next;
        }

        /// <summary>Moves a free hand to where it should be, sliding over whatever it meets on the way.</summary>
        void SlideHand(HandState h)
        {
            Vec3 p = h.position, goal = h.target; float r = tuning.handRadius;
            for (int k = 0; k < 3; k++)
            {
                if (!world.SphereCast(p, goal, r, out Hit hit, Skip)) { p = goal; break; }
                p = hit.position + hit.normal * 0.0002f;
                goal = p + Vec3.Reject(goal - p, hit.normal);
                if ((goal - p).SqrLength < 1e-8f) break;
            }
            if (world.PushOut(ref p, r, null, Skip) && !world.Free(p, r * 0.6f, Skip)) { PlaceHand(h); return; }   // pinched in a crack
            h.position = p;
        }

        void TryGrab(HandState h, int index)
        {
            float reach = tuning.handRadius + tuning.grabReach;
            float d = world.Distance(h.position, reach + 0.01f, out Solid s, out Vec3 n);
            if (s == null || d > reach || s.Has(ColliderFlags.NoGrip) || Vec3.Distance(h.target, h.position) > 0.35f) return;
            if (!body.climbsAnything && !s.Has(ColliderFlags.Climbable) && !IsLedge(h.position, n)) return;
            if (!body.climbsAnything && Traction(s) < 0.45f) return;     // bare ice and slime let nobody hold on
            h.holding = true; h.anchor = h.position; h.solid = s; h.surface = s.surface; h.normal = n; h.contactTime = 0;
            Emit(MoveEventKind.Grab, index, h.position, n, velocity.Length, s);
        }

        /// <summary>The top edge of something: free air above and a surface to lay the fingers on.</summary>
        public bool IsLedge(Vec3 p, Vec3 normal)
        {
            if (Math.Abs(normal.y) > 0.75f)
            {   // lying on top: an edge must be near
                if (normal.y < 0) return false;
                for (int k = 0; k < 8; k++)
                {
                    Vec3 side = Vec3.FromYaw(k * Mathx.Pi / 4) * 0.16f;
                    if (world.Free(p + side - Vec3.Up * 0.14f, 0.03f)) return true;
                }
                return false;
            }
            Vec3 inward = -normal.Flat.Normalized * 0.12f;
            if (world.Free(p + inward, 0.02f)) return false;
            return world.Free(p + inward + Vec3.Up * 0.14f, 0.03f) || world.Free(p + inward + Vec3.Up * 0.24f, 0.03f);
        }

        void Drops()
        {
            float low = Mathx.Lerp(body.bodyDrop, body.bodyRadius * 0.55f, Tuck);
            drops[0] = 0; drops[1] = low * 0.5f; drops[2] = low;
        }

        void MoveBody(Vec3 to, float dt, bool contact)
        {
            Vec3 total = to - head; int n = Mathx.Clamp((int)Math.Ceiling(total.Length / 0.06f), 1, 48);
            Vec3 step = total / n, p = head, safe = head; bool was = Grounded; float fall = velocity.y;
            Grounded = false; Ground = null; Drops();
            ColliderFlags skip = Skip;
            for (int i = 0; i < n; i++)
            {
                p += step;
                for (int k = 0; k < 4; k++)
                {
                    bool moved = false;
                    for (int j = 0; j < 3; j++)
                    {
                        Vec3 q = p - Vec3.Up * drops[j]; contacts.Clear();
                        if (!world.PushOut(ref q, j == 0 ? body.headRadius : body.bodyRadius, contacts, skip)) continue;
                        p = q + Vec3.Up * drops[j]; moved = true;
                        for (int c = 0; c < contacts.Count; c++) Meet(contacts[c], j, contact);
                    }
                    if (!moved) break;
                }
                // Wedged between two solids: refuse the step rather than let the view enter one.
                if (!world.Free(p, body.headRadius - 0.03f, skip)) { p = safe; break; }
                safe = p;
            }
            head = p;
            if (!Grounded && velocity.y < 0.25f)
            {
                Vec3 q = p - Vec3.Up * drops[2];
                if (world.Distance(q, body.bodyRadius + 0.015f, out Solid s, out Vec3 m, skip) < body.bodyRadius + 0.014f && m.y > 0.6f) { Grounded = true; Ground = s; GroundSurface = s.surface; }
            }
            if (Grounded && !was && fall < -2.2f) Emit(MoveEventKind.Land, -1, head - Vec3.Up * drops[2], Vec3.Up, -fall, Ground);
            if (Grounded && !contact && airborneLock <= 0)
            {   // belly on the ground: slide to a stop
                float s = velocity.FlatLength, f = Mathx.Lerp(world.Surface(GroundSurface).bodyFriction, 9, body.sureGrip * 0.5f);
                float k = s > 0 ? Math.Max(0, s - f * dt) / s : 0; velocity.x *= k; velocity.z *= k;
            }
        }

        void Meet(in Hit hit, int part, bool contact)
        {
            float into = Vec3.Dot(velocity, hit.normal);
            if (into < 0)
            {
                velocity -= hit.normal * into;
                if (into < -2.5f && Math.Abs(hit.normal.y) < 0.6f) { Flow *= 0.3f; Emit(MoveEventKind.Bump, -1, hit.position, hit.normal, -into, hit.solid); }
            }
            if (hit.normal.y > 0.6f) { Grounded = true; Ground = hit.solid; GroundSurface = hit.solid.surface; }
        }

        /// <summary>A little steering in the air: sweeping the hands back nudges the body forward. Only so much of it per jump.</summary>
        void Paddle(float dt)
        {
            if (Grounded || Touching || Wet > 0 || airTime < 0.08f || paddled >= tuning.airPaddleBudget) return;
            Vec3 sweep = Vec3.Zero;
            foreach (HandState h in hands) sweep += Turn((h.goalLocal - goalHead) - (h.previousLocal - previousHead)).Flat;
            Vec3 push = -sweep * (0.5f * frameShare * tuning.airPaddle);
            float room = tuning.airPaddleBudget - paddled, l = push.Length; if (l < 1e-5f) return;
            if (l > room) push *= room / l;
            float limit = tuning.runSpeed * body.speed; Vec3 v = velocity.Flat + push;
            if (v.Length > limit && v.Length > velocity.FlatLength) return;
            velocity.x = v.x; velocity.z = v.z; paddled += push.Length;
        }

        /// <summary>Water carries you with your nose above it. Pulling the water back with open hands swims.</summary>
        void Swim(float dt)
        {
            Vec3 chest = head - Vec3.Up * 0.25f; WaterVolume w = world.WaterAt(chest);
            Wet = w == null ? 0 : Math.Max(0, w.level - chest.y);
            if (Wet > 0.05f && wetBefore <= 0.05f && velocity.y < -1.5f) Emit(MoveEventKind.Splash, -1, new Vec3(head.x, w.level, head.z), Vec3.Up, -velocity.y, null);
            wetBefore = Wet;
            if (Wet <= 0) { foreach (HandState h in hands) h.stroking = false; return; }
            LocomotionTuning T = tuning; float k = Math.Max(0, 1 - T.swimDrag * dt);
            float dive = Mathx.Clamp01((-(Quat.FromYaw(yaw) * headLocalRot * Vec3.Forward).y - 0.45f) / 0.4f);   // whoever looks down wants to go down
            velocity.y += Math.Min(1, Wet * 4.2f) * (T.gravity * body.gravity + 3.6f * (1 - 0.8f * dive)) * dt;
            velocity.x *= k; velocity.z *= k; velocity.y *= Math.Max(0, 1 - (Wet < 0.5f ? 5 : 2.4f) * dt);
            for (int i = 0; i < 2; i++)
            {
                HandState h = hands[i]; Vec3 rel = Turn(h.local - headLocal);
                if (h.position.y > w.level || h.touching || h.holding) { h.stroking = false; continue; }
                if (h.stroking)
                {
                    Vec3 pull = rel - h.stroke;
                    Vec3 ahead = Quat.FromYaw(yaw) * headLocalRot * Vec3.Forward;
                    float forward = Vec3.Dot(pull, ahead); if (forward > 0) pull -= ahead * forward;     // bringing the hands back to the front costs nothing
                    if (pull.y > 0) pull.y *= 0.3f + 0.7f * dive;
                    if (pull.SqrLength < 0.03f) velocity -= pull * T.swimStroke;
                    float flat = velocity.FlatLength, top = T.swimSpeed * body.speed;
                    if (flat > top) { velocity.x *= top / flat; velocity.z *= top / flat; }
                    if (pull.Length / dt > 1.6f && h.slipQuiet <= 0) { h.slipQuiet = 0.3f; Emit(MoveEventKind.Stroke, i, h.position, Vec3.Up, pull.Length / dt, null); }
                }
                h.slipQuiet -= dt; h.stroke = rel; h.stroking = true;
            }
        }

        void KeepSafe(float dt, int held)
        {
            bool lost = !head.IsFinite || !velocity.IsFinite || head.y < world.killY;
            if (lost) { Vec3 back = SafeSpot; velocity = Vec3.Zero; if (!headLocal.IsFinite) headLocal = new Vec3(0, 1.5f, 0); Teleport(back); Emit(MoveEventKind.Rescue, -1, back, Vec3.Up, 0, null); return; }
            safeAge += dt;
            if (safeAge > 1.5f && Grounded && velocity.Length < 6 && world.Free(head, body.headRadius - 0.01f)) { SafeSpot = head + Vec3.Up * 0.05f; safeAge = 0; }
        }

        /// <summary>For somebody on legs, never with a headset: the walk decides where the body is, and the arms only hang on it and reach for things.</summary>
        public void Carried(float dt, in TrackedInput input, WalkLocomotion walk)
        {
            for (int i = 0; i < 2; i++) { HandState h = hands[i]; h.grip = input.Grip(i); h.holding = h.touching = h.gripBlocked = false; h.previousLocal = h.local; h.local = h.goalLocal = input.Hand(i); }
            headLocal = previousHead = goalHead = input.head; headLocalRot = input.headRot; headRotation = ToWorld(headLocalRot); head = walk.Head; rig = head - Turn(headLocal); velocity = walk.velocity; airborneLock = walk.thrown; Grounded = walk.Grounded; Ground = walk.Ground; GroundSurface = Ground?.surface ?? GroundSurface; Flow = 0; Wet = walk.mode == WalkMode.Swim ? walk.Wet : 0; Tuck = walk.eye < walk.body.crouch + 0.12f && walk.body.crouch < walk.body.stand ? 1 : 0; SafeSpot = walk.SafeSpot; trail.Clear();
            for (int i = 0; i < 2; i++)
            {
                HandState h = hands[i]; Vec3 before = h.position; h.target = head + Turn(h.local - headLocal); if (walk.Climbing && !h.busy) { h.holding = true; h.position = h.target = walk.holds[i]; } else if (h.busy) h.position = h.target; else { h.position = world.SphereCast(head, h.target, tuning.handRadius, out Hit hit, Skip) ? hit.position : h.target; Vec3 p = h.position; world.PushOut(ref p, tuning.handRadius, null, Skip); h.position = p; }
                h.anchor = h.position; h.normal = Vec3.Up; h.velocity = (h.position - before) / dt;
            }
            foreach (MoveEvent e in walk.events) if (events.Count < 24) events.Add(e); walk.events.Clear();
        }

        /// <summary>Whether the body really is caught: no room to breathe, or pushed at from two sides.</summary>
        public bool IsWedged() => !world.Free(head, body.headRadius - 0.02f, Skip);
    }
}
