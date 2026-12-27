using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>What a body looks like, apart from where it is.</summary>
    public struct BodyLook
    {
        public Creature kind; public Life life; public Act act; public float actTime, actLength;
        /// <summary>0..1 how far the infection has got; seconds since the change began, below 0 if it has not.</summary>
        public float infection, turning;
        /// <summary>0..1.</summary>
        public float fear, talk, hurt, stun;
        public bool holdsLeft, holdsRight; public Vec3 lookAt; public bool looks; /// <summary>One's own: seen from inside, so the trunk is kept out of the eyes.</summary>
        public bool own;
    }

    /// <summary>What the visor of a subject shows.</summary>
    public struct Face { public float open, wide, tilt, lookX, lookY, flicker; }

    /// <summary>Turns a head and two hands into a whole body: spine, stretching arms, fingers, legs that step or dangle, jaw, ears, sacs.
    /// Bones rest without rotation, so a bone is a place, a turn and a scale, all in the world.</summary>
    public sealed class BodyRig
    {
        public readonly Bone[] bones; public readonly Vec3[] place, scale; public readonly Quat[] turn;
        /// <summary>For the shader: how brightly the glowing parts burn, 0..1.</summary>
        public float pulse; public Face face; public float bodyYaw;
        /// <summary>Finds the floor under a point: from, how far down, gives the height, or NaN.</summary>
        public Func<Vec3, float, float> floor;

        readonly Dictionary<string, int> id = new Dictionary<string, int>(); readonly Creature kind; readonly Style style; readonly Vec3 eye;
        int head, neck, chest, spine, pelvis, jaw, sac, sacL, sacR; readonly int[] arm = new int[2], fore = new int[2], hand = new int[2], thigh = new int[2], shin = new int[2], foot = new int[2], ear = new int[2]; readonly int[,] finger = new int[2, 8];
        float time, breath, blink, nextBlink = 2, lean, curlL, curlR, jawNow, shake; bool started; Vec3 hip, hipSpeed; readonly Vec3[] sole = new Vec3[2], from = new Vec3[2]; readonly float[] stepping = { 1, 1 }; readonly Vec3[] earSwing = new Vec3[2]; Rng dice = new Rng(77); Vec3 lastVelocity; float land;
        /// <summary>Somebody on legs, whose height above the soles comes with the pose. How far through a double step; how much it walks; where the hips are.</summary>
        readonly bool tall; float gait, walks; readonly Vec3[] tread = new Vec3[2]; readonly float[] roll = new float[2];

        sealed class Style
        {
            public Vec3 eye; public float palm = 0.045f, lean, elbowUp, stepLength = 0.28f, stepTime = 0.2f, stiffness = 60, damping = 9, curl = 0.28f, breathRate = 1.5f, kneeOut = 0.25f;
        }
        static Style Of(Creature k) => k switch
        {
            Creature.Stalker => new Style { palm = 0.05f, lean = 0.35f, elbowUp = 0.75f, stepLength = 0.36f, stepTime = 0.15f, stiffness = 80, damping = 11, curl = 0.35f, breathRate = 1.1f, kneeOut = 0.7f },
            Creature.Howler => new Style { palm = 0.055f, lean = 0.12f, elbowUp = 0.1f, stepLength = 0.3f, stepTime = 0.19f, curl = 0.4f, breathRate = 0.8f, kneeOut = 0.5f },
            Creature.Brute => new Style { palm = 0.08f, lean = 0.3f, elbowUp = 0.35f, stepLength = 0.4f, stepTime = 0.28f, stiffness = 110, damping = 16, curl = 0.55f, breathRate = 0.7f, kneeOut = 0.45f },
            Creature.Warden => new Style { palm = 0.055f, lean = 0.2f, elbowUp = 0.5f, stepLength = 0.42f, stepTime = 0.27f, stiffness = 100, damping = 15, curl = 0.42f, breathRate = 0.7f, kneeOut = 0.3f },
            Creature.Origin => new Style { palm = 0.95f, lean = 0.12f, elbowUp = 0.7f, stiffness = 8, damping = 4, curl = 0.3f, breathRate = 0.22f, kneeOut = 0.4f },      // it is rooted: what would be legs only sways
            Creature.Spore => new Style { palm = 0.05f, lean = 0.1f, stepLength = 0.2f, stepTime = 0.24f, stiffness = 45, damping = 6, curl = 0.3f, breathRate = 0.6f },
            _ => new Style { eye = new Vec3(0, 0.8f, 0), palm = 0.04f, lean = 0.08f, stepLength = 0.22f, stepTime = 0.17f, breathRate = 1.4f }
        };

        public BodyRig(Bone[] bones, Creature kind, bool tall = false)
        {
            this.bones = bones; this.kind = kind; this.tall = tall; int n = bones.Length; place = new Vec3[n]; scale = new Vec3[n]; turn = new Quat[n]; for (int i = 0; i < n; i++) { id[bones[i].name] = i; place[i] = bones[i].rest; scale[i] = Vec3.One; turn[i] = Quat.Identity; }
            head = Find("head"); neck = Find("neck"); chest = Find("chest"); spine = Find("spine"); pelvis = Find("pelvis"); jaw = Find("jaw"); sac = Find("sac"); sacL = Find("sacL"); sacR = Find("sacR"); if (head < 0 || chest < 0 || pelvis < 0) throw new ArgumentException("a body without a spine");
            string[] f = { "thumb1", "thumb2", "index1", "index2", "mid1", "mid2", "ring1", "ring2" };
            for (int s = 0; s < 2; s++) { string c = s == 0 ? "L" : "R"; arm[s] = Need("arm" + c); fore[s] = Need("fore" + c); hand[s] = Need("hand" + c); thigh[s] = Need("thigh" + c); shin[s] = Need("shin" + c); foot[s] = Need("foot" + c); ear[s] = Find("ear" + c); for (int k = 0; k < 8; k++) finger[s, k] = Need(f[k] + c); }
            style = Of(kind); eye = style.eye == Vec3.Zero ? bones[head].rest : style.eye;
        }
        int Find(string s) => id.TryGetValue(s, out int i) ? i : -1; int Need(string s) => id.TryGetValue(s, out int i) ? i : throw new ArgumentException("a body without " + s);
        Vec3 Rest(int i) => bones[i].rest;
        public Vec3 Eye => eye; public bool Tall => tall; public int Index(string name) => Find(name);

        /// <summary>Forgets where the body was. Call it when somebody appears somewhere else.</summary>
        public void Reset() => started = false;

        public void Update(in Pose pose, in BodyLook look, float dt)
        {
            if (!pose.IsFinite) return; dt = Math.Min(dt, 0.1f); time += dt; Vec3 f = pose.headRot * Vec3.Forward; float yaw = Math.Abs(f.y) > 0.97f ? bodyYaw : (float)Math.Atan2(f.x, f.z); bool down = look.life == Life.Downed;
            if (!started || (pose.head - place[head]).SqrLength > 9) { started = true; bodyYaw = yaw; lean = style.lean; hip = Vec3.Zero; hipSpeed = Vec3.Zero; for (int s = 0; s < 2; s++) { stepping[s] = 1; sole[s] = from[s] = tread[s] = tall ? pose.head + Quat.FromYaw(yaw) * new Vec3(Rest(foot[s]).x, -pose.tall, 0) : pose.head + Quat.FromYaw(yaw) * (Rest(foot[s]) - eye); } }

            // which way the body faces: with the head, but late, and pulled along by the hands
            Vec3 reach = (pose.left + pose.right) * 0.5f - pose.head; float want = yaw; if (reach.FlatLength > 0.25f) want = yaw + Mathx.Clamp(Mathx.WrapAngle((float)Math.Atan2(reach.x, reach.z) - yaw), -0.6f, 0.6f) * 0.5f;
            float off = Mathx.WrapAngle(want - bodyYaw); bodyYaw += off * Mathx.Damp(0.09f, dt); off = Mathx.WrapAngle(yaw - bodyYaw); if (Math.Abs(off) > 1) bodyYaw += off - Math.Sign(off); bodyYaw = Mathx.WrapAngle(bodyYaw);
            float pace = pose.velocity.Flat.Length, forward = Vec3.Dot(pose.velocity, Vec3.FromYaw(bodyYaw)), p01 = Phase(look); breath += dt * style.breathRate * (1 + look.fear * 0.8f + pace * 0.12f) * (look.act == Act.Stunned ? 1.6f : 1); float air = (float)Math.Sin(breath * Mathx.Tau * 0.5f);
            if (pose.velocity.y - lastVelocity.y > 1.6f && lastVelocity.y < -1) land = Mathx.Clamp01((pose.velocity.y - lastVelocity.y) * 0.16f); lastVelocity = pose.velocity; land = Math.Max(0, land - dt * 3.4f);
            float leanTo = style.lean + Mathx.Clamp(forward * 0.05f, -0.25f, 0.4f) + Math.Max(0, -f.y - 0.35f) * 0.5f; if (down) leanTo = 1.32f; else if (look.act == Act.Coil || look.act == Act.Brace) leanTo += 0.45f * p01; else if (look.act == Act.Pounce || look.act == Act.Charge) leanTo += 0.75f; else if (look.act == Act.Inhale) leanTo -= 0.35f * p01; else if (look.act == Act.Scream) leanTo += 0.25f; else if (look.act == Act.RaiseFists) leanTo -= 0.3f * p01; else if (look.act == Act.Slam) leanTo += 0.5f; else if (look.act == Act.Feeding) leanTo += 0.5f;
            if (tall) leanTo = Stoop(pose, forward); else if ((pose.flags & 32) != 0) leanTo = 1.1f; lean += (leanTo - lean) * Mathx.Damp(0.07f, dt); float tremor = Tremor(look); shake = tremor;

            Vec3 Jitter(int k) => tremor <= 0 ? Vec3.Zero : new Vec3((float)Math.Sin(time * 47 + k * 2.1f), (float)Math.Sin(time * 53 + k * 3.7f), (float)Math.Sin(time * 41 + k * 1.3f)) * (tremor * 0.012f);
            Quat body = Quat.FromYaw(bodyYaw) * Quat.AxisAngle(Vec3.Right, lean) * Quat.AxisAngle(Vec3.Forward, look.act == Act.Stunned ? (float)Math.Sin(time * 5) * 0.12f : 0); Quat skull = pose.headRot; if (look.act == Act.Stunned) skull = skull * Quat.Euler(0.35f + 0.1f * (float)Math.Sin(time * 4.4f), 0, (float)Math.Sin(time * 5.3f) * 0.3f);
            Set(head, pose.head + skull * (Rest(head) - eye) + Jitter(0), skull); int below = head;
            if (neck >= 0) { Hang(neck, below, Quat.Slerp(skull, body, 0.55f)); below = neck; }
            Hang(chest, below, body); if (tall && look.own) place[chest] -= Quat.FromYaw(bodyYaw) * Vec3.Forward * (0.09f + 0.10f * Mathx.Clamp01(-f.y * 1.3f) * Mathx.Clamp01(1.5f - lean)); scale[chest] = Vec3.One * (1 + (kind == Creature.None ? 0.008f : 0.018f) * air + (look.act == Act.Inhale ? 0.10f * p01 : look.act == Act.Exhale ? -0.04f : 0)); place[chest] += Jitter(1);

            // the hips swing after the chest
            Vec3 ideal = place[chest] + body * (Rest(pelvis) - Rest(chest)); if (hip == Vec3.Zero) hip = ideal; hipSpeed += ((ideal - hip) * style.stiffness * (down ? 2 : 1) - (hipSpeed - pose.velocity) * style.damping) * dt; hip += hipSpeed * dt; float len = (Rest(pelvis) - Rest(chest)).Length; Vec3 swing = hip - place[chest];
            swing = swing.Length < 0.02f ? ideal - place[chest] : swing * (len / swing.Length); float limit = Vec3.Dot(swing, ideal - place[chest]) / (len * len); if (limit < 0.6f) swing = Vec3.Lerp(swing, ideal - place[chest], 0.6f); swing = swing * (len / Math.Max(0.01f, swing.Length)); if (look.act == Act.Coil || look.act == Act.Brace) swing = swing * (1 - 0.12f * p01); swing += Vec3.Up * (0.05f * land); hip = place[chest] + swing;
            Quat bend = Between(ideal - place[chest], swing) * body; if (spine >= 0) Set(spine, place[chest] + Quat.Slerp(body, bend, 0.5f) * (Rest(spine) - Rest(chest)), Quat.Slerp(body, bend, 0.5f)); Set(pelvis, hip, bend);

            if (tall) Gait(pose, pace, dt); for (int s = 0; s < 2; s++) { Arm(s, pose, look, body, dt); if (tall) Stand(s, pose, look, dt); else Leg(s, pose, look, down, dt); }
            Extras(pose, look, p01, air, dt);
        }

        static float Phase(in BodyLook l) => l.actLength > 0.01f ? Mathx.Clamp01(l.actTime / l.actLength) : 1;
        float Tremor(in BodyLook l) { float t = l.stun * 0.8f + (l.act == Act.Scream ? 1.2f : l.act == Act.Coil || l.act == Act.Brace ? 0.35f : l.act == Act.Inhale ? 0.25f : l.act == Act.RaiseFists ? 0.3f : 0); if (l.turning >= 0) t += 0.4f + 1.6f * Mathx.Clamp01(l.turning / 5); if (l.life == Life.Downed) t += 0.25f; return t + Math.Max(0, l.fear - 0.6f) * 0.5f; }
        void Set(int i, Vec3 p, Quat q) { place[i] = p; turn[i] = q; }
        /// <summary>Puts the lower of two bones so that the upper one stays where it is.</summary>
        void Hang(int lower, int upper, Quat q) => Set(lower, place[upper] + q * (Rest(lower) - Rest(upper)), q);
        void Follow(int i, int parent, Quat local) => Set(i, place[parent] + turn[parent] * ((Rest(i) - Rest(parent)).Mul(scale[parent])), turn[parent] * local);
        static Quat Between(Vec3 a, Vec3 b) { a = a.Normalized; b = b.Normalized; float d = Vec3.Dot(a, b); if (d > 0.99999f) return Quat.Identity; Vec3 c = Vec3.Cross(a, b); if (c.SqrLength < 1e-10f) return Quat.AxisAngle(Vec3.Up, Mathx.Pi); return Quat.AxisAngle(c.Normalized, (float)Math.Acos(Mathx.Clamp(d, -1, 1))); }

        /// <summary>Where the joint between two bones goes.</summary>
        static Vec3 Joint(Vec3 a, Vec3 b, float la, float lb, Vec3 pole)
        {
            Vec3 d = b - a; float l = Math.Max(1e-4f, d.Length); d /= l; l = Mathx.Clamp(l, Math.Abs(la - lb) + 1e-3f, la + lb - 1e-4f); float x = (la * la - lb * lb + l * l) / (2 * l), h = Mathx.Sqrt(la * la - x * x); Vec3 up = Vec3.Reject(pole, d); up = up.SqrLength < 1e-6f ? Vec3.Reject(Math.Abs(d.y) < 0.9f ? Vec3.Up : Vec3.Forward, d) : up; return a + d * x + up.Normalized * h;
        }

        void Arm(int s, in Pose pose, in BodyLook look, Quat body, float dt)
        {
            float g = s == 0 ? -1 : 1; Quat grip = pose.HandRot(s), h = grip * Quat.FromYaw(-g * Mathx.Pi * 0.5f); Vec3 wrist = pose.Hand(s) - grip * Vec3.Forward * style.palm; Vec3 shoulder = place[chest] + body * (Rest(arm[s]) - Rest(chest)); float a = Math.Abs(Rest(fore[s]).x - Rest(arm[s]).x), b = Math.Abs(Rest(hand[s]).x - Rest(fore[s]).x), l = (wrist - shoulder).Length, full = (a + b) * 0.985f;
            if (l > full * 0.8f) { shoulder += (wrist - shoulder) * (Math.Min(0.11f, (l - full * 0.8f) * 0.4f) / l); l = (wrist - shoulder).Length; }         // the shoulder goes along
            float stretch = Mathx.Clamp(l / full, 1, 1.7f); a *= stretch; b *= stretch;
            Vec3 pole = body * new Vec3(g * (0.55f + 0.4f * style.elbowUp), -0.75f + 1.35f * style.elbowUp, -0.5f) + grip * new Vec3(g * 0.35f, 0, -0.35f); Vec3 elbow = Joint(shoulder, wrist, a, b, pole), line = (wrist - shoulder).Normalized, back = Vec3.Reject(elbow - shoulder, line); if (back.SqrLength < 1e-5f) back = Vec3.Reject(pole, line); back = back.Normalized;
            Quat Along(Vec3 d) { d = d.Normalized; Vec3 z = -Vec3.Reject(back, d); if (z.SqrLength < 1e-6f) z = Vec3.Reject(Vec3.Up, d); z = z.Normalized; return Quat.Look(z, Vec3.Cross(z, d * g)); }
            Quat upper = Along(elbow - shoulder), lower = Along(wrist - elbow); Vec3 axis = (wrist - elbow).Normalized, y0 = lower * Vec3.Up, y1 = Vec3.Reject(h * Vec3.Up, axis); if (y1.SqrLength > 0.02f) { y1 = y1.Normalized; float t = (float)Math.Atan2(Vec3.Dot(Vec3.Cross(y0, y1), axis), Vec3.Dot(y0, y1)); lower = Quat.AxisAngle(axis, Mathx.Clamp(t, -2.2f, 2.2f) * 0.55f) * lower; upper = Quat.AxisAngle((elbow - shoulder).Normalized, Mathx.Clamp(t, -1.6f, 1.6f) * 0.15f) * upper; }
            Set(arm[s], shoulder, upper); Set(fore[s], elbow, lower); Set(hand[s], wrist, h); scale[arm[s]] = scale[fore[s]] = new Vec3(stretch, 1 / (float)Math.Sqrt(stretch), 1 / (float)Math.Sqrt(stretch));
            bool holds = s == 0 ? look.holdsLeft : look.holdsRight; float to = pose.Has(s == 0 ? 4 : 8) ? 0.62f : holds ? 0.72f : pose.Has(s == 0 ? 1 : 2) ? 1f : pose.Has(16) && pose.velocity.SqrLength > 0.2f ? 0.08f : style.curl; if (look.act == Act.Pounce) to = 0.02f; else if (look.act == Act.RaiseFists || look.act == Act.Slam || look.act == Act.Charge) to = 1; else if (look.turning >= 0) to = 0.5f + 0.5f * (float)Math.Sin(time * 9 + s);
            ref float curl = ref (s == 0 ? ref curlL : ref curlR); curl += (to - curl) * Mathx.Damp(0.035f, dt); Vec3 z0 = Vec3.Forward;
            for (int k = 0; k < 4; k++)
            {
                float c = Mathx.Clamp01(curl + (k == 0 ? -0.1f : (k - 2) * 0.05f) + (float)Math.Sin(time * 1.3f + k * 1.7f + s) * 0.02f), a1 = c * 1.25f, a2 = c * 1.55f; Quat q1, q2;
                if (k == 0) { q1 = Quat.AxisAngle(Vec3.Up, g * c * 0.75f) * Quat.AxisAngle(z0, -g * c * 0.55f); q2 = Quat.AxisAngle(Vec3.Up, g * c * 0.7f); } else { q1 = Quat.AxisAngle(z0, -g * a1); q2 = Quat.AxisAngle(z0, -g * a2); }
                int i = finger[s, k * 2], j = finger[s, k * 2 + 1]; Follow(i, hand[s], q1); Follow(j, i, q2);
            }
        }

        void Leg(int s, in Pose pose, in BodyLook look, bool down, float dt)
        {
            Quat r = turn[pelvis]; Vec3 root = place[pelvis] + r * (Rest(thigh[s]) - Rest(pelvis)); float a = (Rest(shin[s]) - Rest(thigh[s])).Length, b = (Rest(foot[s]) - Rest(shin[s])).Length, full = (a + b) * 0.985f, ankle = Rest(foot[s]).y; Quat face = Quat.FromYaw(bodyYaw); float g = s == 0 ? -1 : 1;
            Vec3 side = face * new Vec3(Rest(foot[s]).x, 0, Rest(foot[s]).z - Rest(pelvis).z); Vec3 home = place[pelvis].Flat + side + pose.velocity.Flat * 0.10f; float ground = float.NaN; if (floor != null) ground = floor(new Vec3(home.x, root.y + 0.1f, home.z), full + ankle + 0.35f); bool stands = !float.IsNaN(ground) && root.y - ground < full + ankle + 0.10f && !down && kind != Creature.Origin && look.act != Act.Pounce && (pose.flags & 32) == 0; Vec3 goal; Quat sole_;
            if (stands)
            {
                home.y = ground; float gap = (sole[s] - home).FlatLength; bool other = stepping[1 - s] >= 1; if (stepping[s] >= 1 && (gap > style.stepLength && other || gap > style.stepLength * 2.2f || Math.Abs(sole[s].y - ground) > 0.12f)) { stepping[s] = 0; from[s] = sole[s]; }
                if (stepping[s] < 1) { stepping[s] = Math.Min(1, stepping[s] + dt / (style.stepTime / (1 + pose.velocity.Flat.Length * 0.12f))); float t = Mathx.Smooth(stepping[s]); sole[s] = Vec3.Lerp(from[s], home, t); sole[s].y += (float)Math.Sin(t * Mathx.Pi) * 0.09f; }
                goal = sole[s] + Vec3.Up * ankle; sole_ = face;
            }
            else
            {   // in the air they trail, on the ground of a crawl they drag
                Vec3 hang = down ? root + turn[pelvis] * new Vec3(0, -full * 0.93f, 0.0f) : root + r * new Vec3(g * 0.02f, -full * (look.act == Act.Pounce ? 0.96f : 0.80f), look.act == Act.Pounce ? -0.10f : 0.02f) - (pose.velocity * 0.03f).ClampLength(0.16f) + Vec3.Up * (0.02f * (float)Math.Sin(time * 5 + s * 2.4f)) ;
                if (!float.IsNaN(ground)) hang.y = Math.Max(hang.y, ground + ankle); Vec3 now = sole[s] + Vec3.Up * ankle; now = Vec3.Lerp(now + pose.velocity * dt, hang, Mathx.Damp(0.05f, dt)); if ((now - hang).Length > 0.4f) now = hang + (now - hang).ClampLength(0.4f); goal = now; sole[s] = now - Vec3.Up * ankle; stepping[s] = 1; sole_ = r * Quat.AxisAngle(Vec3.Right, down ? 0.9f : 0.55f);
            }
            Bend(s, root, goal, face * new Vec3(g * style.kneeOut, 0.15f, 1), sole_);
        }

        /// <summary>Thigh, shin and foot between the hip and where the ankle should be.</summary>
        void Bend(int s, Vec3 root, Vec3 goal, Vec3 pole, Quat sole_)
        {
            float a = (Rest(shin[s]) - Rest(thigh[s])).Length, b = (Rest(foot[s]) - Rest(shin[s])).Length, full = (a + b) * 0.985f; Vec3 d = goal - root; if (d.Length > full) goal = root + d * (full / d.Length); if (d.Length < Math.Abs(a - b) + 0.02f) goal = root + (d.Length < 1e-3f ? Vec3.Down : d.Normalized) * (Math.Abs(a - b) + 0.02f);
            Vec3 knee = Joint(root, goal, a, b, pole); Vec3 kneeRest = Rest(shin[s]) - Rest(thigh[s]), shinRest = Rest(foot[s]) - Rest(shin[s]); Quat Frame(Vec3 v, Vec3 u) { v = v.Normalized; Vec3 w = Vec3.Reject(u, v); return Quat.Look(v, (w.SqrLength < 1e-5f ? Vec3.Reject(Vec3.Up, v) : w).Normalized); }
            Set(thigh[s], root, Frame(knee - root, pole) * Frame(kneeRest, Vec3.Forward).Inverse); Set(shin[s], knee, Frame(goal - knee, pole) * Frame(shinRest, Vec3.Forward).Inverse); Set(foot[s], goal, sole_);
        }

        // ---- on legs

        /// <summary>How far the trunk leans, from how low the eyes are: upright, with the knees bent, on all fours.</summary>
        static float Stoop(in Pose p, float forward) { float t = p.tall, x = t > 1 ? Mathx.Lerp(0.72f, 0.03f, Mathx.Clamp01((t - 1) / 0.55f)) : Mathx.Lerp(1.46f, 0.72f, Mathx.Clamp01((t - 0.5f) / 0.5f)); return x + (t > 1 ? Mathx.Clamp(forward * 0.045f, -0.10f, 0.24f) : 0); }

        void Gait(in Pose pose, float pace, float dt)
        {
            float stride = Mathx.Lerp(0.55f, pose.tall < 0.8f ? 0.5f : 1.15f, Mathx.Clamp01((pace - 1) / 4.5f)); walks = Mathx.MoveTowards(walks, pace > 0.35f ? 1 : 0, dt * 6); gait += pace * dt / (stride * 2); gait -= (float)Math.Floor(gait);
        }

        void Stand(int s, in Pose pose, in BodyLook look, float dt)
        {
            float g = s == 0 ? -1 : 1, t = pose.tall, pace = pose.velocity.FlatLength, below = Rest(foot[s]).y - (eye.y - 1.6f); Quat r = turn[pelvis], face = Quat.FromYaw(bodyYaw); Vec3 root = place[pelvis] + r * (Rest(thigh[s]) - Rest(pelvis)), soles = pose.head + Vec3.Down * t; float full = ((Rest(shin[s]) - Rest(thigh[s])).Length + (Rest(foot[s]) - Rest(shin[s])).Length) * 0.985f;
            float all4 = Mathx.Clamp01((0.8f - t) / 0.18f), crouch = Mathx.Clamp01((1.5f - t) / 0.45f); float ground = floor?.Invoke(soles + Vec3.Up * 0.3f, 0.6f) ?? float.NaN; bool stands = !float.IsNaN(ground) && soles.y - ground < 0.2f; bool climbs = !stands && pose.left.y > pose.head.y - 0.32f && pose.right.y > pose.head.y - 0.32f; float phase = gait + s * 0.5f; phase -= (float)Math.Floor(phase); Vec3 goal, pole = face * new Vec3(g * (0.12f + 0.35f * crouch), 0.1f, 1); Quat foot_ = face;
            if (stands && all4 < 1)
            {
                // Planted while the body goes over it, then lifted and swung to where it will be needed next.
                float share = Mathx.Lerp(0.60f, 0.38f, Mathx.Clamp01((pace - 2.2f) / 2.5f)), stride = Mathx.Lerp(0.55f, 1.15f, Mathx.Clamp01((pace - 1) / 4.5f)), reach = Math.Min(share * stride, Mathx.Lerp(0.40f, 0.26f, crouch)), up = 0, to = 0; Vec3 home = soles + face * new Vec3(Rest(foot[s]).x * (1 + 0.35f * crouch), 0, (look.own ? 0.10f : -0.03f) - 0.16f * crouch), way = pace > 0.05f ? pose.velocity.Flat / pace : Vec3.Zero, p = home; float bow = 0;
                if (walks > 0) { if (phase < share) { float x = phase / share; to = 1 - 2 * x; bow = 0.55f * Mathx.Clamp01((x - 0.7f) / 0.3f); } else { float x = (phase - share) / (1 - share); to = -1 + 2 * Mathx.Smooth(x); up = Mathx.Sin(x * Mathx.Pi) * Mathx.Lerp(0.07f, 0.20f, Mathx.Clamp01((pace - 2.5f) / 2.5f)); bow = Mathx.Lerp(0.75f, -0.22f, Mathx.Clamp01(x * 1.5f)); } }
                if (walks > 0.99f || pace > 0.35f) { p = home + way * (to * reach); p.y = Tread(p, soles.y); tread[s] = p; p = Vec3.Lerp(sole[s] + pose.velocity.Flat * dt, p + Vec3.Up * up, Mathx.Damp(0.025f, dt)); sole[s] = p; stepping[s] = 1; roll[s] += (bow * Math.Sign(Vec3.Dot(way, face * Vec3.Forward) + 0.3f) - roll[s]) * Mathx.Damp(0.03f, dt); }
                else
                {   // standing: a foot that is no longer under the body is set there anew, one after the other
                    home.y = Tread(home, soles.y); bool other = stepping[1 - s] >= 1; float gap = (sole[s] - home).FlatLength; if (stepping[s] >= 1 && other && (gap > 0.13f || Math.Abs(sole[s].y - home.y) > 0.03f) || stepping[s] >= 1 && gap > 0.6f) { stepping[s] = 0; from[s] = sole[s]; }
                    if (stepping[s] < 1) { stepping[s] = Math.Min(1, stepping[s] + dt / 0.22f); float x = Mathx.Smooth(stepping[s]); sole[s] = Vec3.Lerp(from[s], home, x); sole[s].y += Mathx.Sin(x * Mathx.Pi) * 0.05f; } roll[s] += (0 - roll[s]) * Mathx.Damp(0.04f, dt);
                }
                goal = sole[s] + Vec3.Up * (below + 0.09f * Math.Max(0, roll[s])); foot_ = face * Quat.AxisAngle(Vec3.Right, roll[s]);
            }
            else
            {
                if (climbs) { float x = (soles.y / 0.84f + s * 0.5f), y = x - (float)Math.Floor(x); y = y < 0.7f ? 1 - y / 0.7f : Mathx.Smooth((y - 0.7f) / 0.3f); goal = soles + face * new Vec3(Rest(foot[s]).x * 1.25f, 0.06f + 0.36f * y, 0.10f) + Vec3.Up * below; pole = face * new Vec3(g * 0.7f, 0.2f, 1); foot_ = face * Quat.AxisAngle(Vec3.Right, -0.1f); }
                else if (t < 0.8f && !stands) { float kick = (float)Math.Sin(time * (4 + pace * 3) + s * Mathx.Pi) * 0.13f; goal = root - face * Vec3.Forward * (full * 0.93f) + Vec3.Up * (kick - 0.10f); pole = face * new Vec3(g * 0.2f, -1, 0.25f); foot_ = face * Quat.AxisAngle(Vec3.Right, 1.35f); }
                else goal = soles + face * new Vec3(Rest(foot[s]).x, 0.05f + (s == 0 ? 0.20f : 0.04f), s == 0 ? 0.10f : -0.16f) + Vec3.Up * below - (pose.velocity.Flat * 0.03f).ClampLength(0.12f);
                if (!climbs && t >= 0.8f) foot_ = face * Quat.AxisAngle(Vec3.Right, 0.45f); Vec3 now = sole[s] + Vec3.Up * below + pose.velocity * dt; goal = Vec3.Lerp(now, goal, Mathx.Damp(0.05f, dt)); if ((goal - now).Length > 1) goal = now; sole[s] = goal - Vec3.Up * below; stepping[s] = 1;
            }
            if (all4 > 0 && stands)
            {   // knees and toes on the ground, one knee going forward with the other hand
                float x = (0.5f + 0.5f * Mathx.Sin(phase * Mathx.Tau)) * 0.2f * walks, a = (Rest(shin[s]) - Rest(thigh[s])).Length, b = full / 0.985f - a, dy = Math.Max(0.02f, root.y - ground - 0.07f), flat = Mathx.Sqrt(Math.Max(0, a * a - dy * dy)), out_ = Math.Min(0.12f, flat * 0.5f); Vec3 knee = root + (face * new Vec3(g * out_, 0, Mathx.Sqrt(flat * flat - out_ * out_) + x) + Vec3.Down * dy).Normalized * a, lie = knee - face * Vec3.Forward * (b * 0.99f) + Vec3.Up * 0.03f; Vec3 bent = knee - root; goal = Vec3.Lerp(goal, lie, all4); pole = Vec3.Lerp(pole, bent, all4); foot_ = Quat.Slerp(foot_, face * Quat.AxisAngle(Vec3.Right, 1.25f), all4); sole[s] = goal - Vec3.Up * below;
            }
            Bend(s, root, goal, pole, foot_);
        }
        /// <summary>What a foot meets here: a step, a sill, or nothing, then it stays level with the body.</summary>
        float Tread(Vec3 p, float level) { float y = floor?.Invoke(p.WithY(level + 0.42f), 0.75f) ?? float.NaN; return float.IsNaN(y) ? level : y; }

        void Extras(in Pose pose, in BodyLook look, float p01, float air, float dt)
        {
            float open = look.act switch { Act.Scream => 1, Act.Inhale => 0.55f * p01, Act.Pounce => 0.95f, Act.Coil => 0.3f * p01, Act.Slam => 0.8f, Act.Charge => 0.7f, Act.RaiseFists => 0.5f * p01, Act.Feeding => 0.45f + 0.35f * (float)Math.Sin(time * 13), Act.Stunned => 0.5f, Act.Exhale => 0.8f, Act.Pulse => 0.35f, _ => 0.08f + 0.06f * air }; open = Math.Max(open, look.talk * (0.35f + 0.25f * (float)Math.Sin(time * 17)));
            jawNow += (open - jawNow) * Mathx.Damp(0.04f, dt); if (jaw >= 0) Follow(jaw, head, Quat.AxisAngle(Vec3.Right, jawNow * (kind == Creature.Howler ? 1.05f : kind == Creature.Stalker ? 0.85f : 0.6f)));
            float glow = look.act switch { Act.Inhale => 0.2f + 0.8f * p01, Act.Scream => 1, Act.Coil => 0.5f * p01, Act.RaiseFists => 0.2f + 0.8f * p01, Act.Slam => 1, Act.Brace => 0.8f * p01, Act.Charge => 1, Act.Exhale => 1 - 0.7f * p01, Act.Grow => p01, Act.Pulse => 1 - p01, Act.Stunned => 0.05f, _ => 0.18f + 0.10f * air }; pulse += (glow - pulse) * Mathx.Damp(0.05f, dt);
            if (kind == Creature.Howler && sac >= 0) { Follow(sac, neck >= 0 ? neck : chest, Quat.Identity); float k = look.act == Act.Inhale ? 1 + 0.75f * p01 : look.act == Act.Scream ? 1.75f - 0.85f * p01 : 0.95f + 0.06f * air + look.talk * 0.2f; scale[sac] += (new Vec3(k, k, k) - scale[sac]) * Mathx.Damp(0.03f, dt); }
            if (kind == Creature.Spore)
            {
                float k = look.act == Act.Exhale ? 1.45f - 0.85f * p01 : look.act == Act.Inhale ? 1 + 0.4f * p01 : 1; Sac(sacL, k * (1 + 0.07f * (float)Math.Sin(breath * 3.1f)), dt); Sac(sacR, k * (1 + 0.07f * (float)Math.Sin(breath * 3.1f + 2)), dt); Sac(sac, k * (1 + 0.07f * (float)Math.Sin(breath * 3.1f + 4)), dt);
            }
            for (int s = 0; s < 2; s++)
            {
                if (ear[s] < 0) continue; float g = s == 0 ? -1 : 1; Vec3 lag = turn[head].Inverse * -pose.velocity * 0.05f; earSwing[s] += (lag.ClampLength(0.5f) - earSwing[s]) * Mathx.Damp(0.08f, dt); float turnTo = 0;
                if (look.looks) { Vec3 l = turn[head].Inverse * (look.lookAt - place[head]); turnTo = Mathx.Clamp((float)Math.Atan2(l.x, Math.Max(0.1f, l.z)), -0.7f, 0.7f); } float twitch = (float)Math.Sin(time * 2.3f + s * 2) > 0.985f ? 0.25f : 0, flare = look.act == Act.Scream ? 0.45f : look.act == Act.Inhale ? -0.5f * p01 : look.act == Act.Stunned ? -0.7f : look.act == Act.Pulse ? 0.35f : 0;
                Follow(ear[s], head, Quat.FromYaw(turnTo * 0.6f - g * flare + earSwing[s].x) * Quat.AxisAngle(Vec3.Forward, -g * (flare * 0.35f + twitch) + g * earSwing[s].y) * Quat.AxisAngle(Vec3.Right, earSwing[s].z * 0.8f));
            }
            if (kind != Creature.None) return;
            // the face behind the visor
            nextBlink -= dt; if (nextBlink < 0) { nextBlink = dice.Range(1.6f, 5.5f) / (1 + look.fear); blink = 0.16f; } blink = Math.Max(0, blink - dt); float shut = blink > 0 ? 1 - Math.Abs(blink / 0.08f - 1) : 0, tired = look.life == Life.Downed ? 0.5f + 0.15f * (float)Math.Sin(time * 2) : 0; var n = new Face { open = Mathx.Clamp01((1 - shut) * (1 - tired) * (1 - look.hurt * 0.6f)), wide = look.fear, tilt = look.hurt * 0.8f - look.fear * 0.5f + (look.life == Life.Downed ? -0.5f : 0) };
            Vec3 at = look.looks ? turn[head].Inverse * (look.lookAt - place[head]) : new Vec3((float)Math.Sin(time * 0.7f) * 0.25f + (float)Math.Sin(time * 0.23f) * 0.2f, (float)Math.Sin(time * 0.31f) * 0.15f, 1); float z = Math.Max(0.3f, at.z); n.lookX = Mathx.Lerp(face.lookX, Mathx.Clamp(at.x / z, -1, 1), Mathx.Damp(0.03f, dt)); n.lookY = Mathx.Lerp(face.lookY, Mathx.Clamp(at.y / z, -1, 1), Mathx.Damp(0.03f, dt)); n.flicker = look.infection * 0.6f + (look.turning >= 0 ? 1 : 0); face = n;
        }
        void Sac(int i, float k, float dt) { if (i < 0) return; Follow(i, chest, Quat.Identity); scale[i] += (new Vec3(k, k, k) - scale[i]) * Mathx.Damp(0.05f, dt); }
    }
}
