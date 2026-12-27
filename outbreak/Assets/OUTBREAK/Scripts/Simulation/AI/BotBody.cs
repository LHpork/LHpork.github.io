using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// The body of a bot or a creature. It follows a way through the navigation graph and works out where the head and both hands are, hand over
    /// hand, the way a player would move. What comes out is the same Pose a player sends, so one and the same avatar can show either.
    /// </summary>
    public sealed class BotBody
    {
        public readonly Match match; public readonly Actor actor; public readonly PathAgent legs = new PathAgent();
        /// <summary>Where the body stands, and how high the head is above that.</summary>
        public Vec3 feet; public float yaw, stand = 0.86f, speed, size = 1; public Vec3 velocity;
        public bool Moving => index < path.Count - 1 || leap != null; public bool Flying => flying; public bool Perched => perch > 0.99f; public bool Arrived => !Moving && !flying;
        public Vec3? look, reach; public int reachHand = 1; public bool grip;
        /// <summary>A door that will not open.</summary>
        public int stuckAt = -1;
        readonly List<int> path = new List<int>(256); int index; float along; Vec3 from; Vec3? leap; EdgeKind kind; float span = 1; Vec3 smoothHead, flight; bool flying; float flown, pause, perch, perchGoal, perchHeight;
        readonly Vec3[] plant = new Vec3[2], hand = new Vec3[2]; float gait; Vec3 lookNow = Vec3.Forward; NavGraph Nav => match.place.nav; CollisionWorld W => match.place.world;

        public BotBody(Match m, Actor a) { match = m; actor = a; }

        public void Place(Vec3 head, float yaw)
        {
            this.yaw = yaw; int n = Nav.Nearest(head, 3, 1.2f, 3.5f); feet = n >= 0 ? Nav.nodes[n].position : head + Vec3.Down * stand; path.Clear(); if (n >= 0) path.Add(n); index = 0; leap = null; flying = false; perch = perchGoal = 0; smoothHead = feet + Vec3.Up * stand; lookNow = Vec3.FromYaw(yaw); for (int i = 0; i < 2; i++) plant[i] = hand[i] = Side(i, 0.2f); Write(0.033f);
        }
        Vec3 Side(int i, float ahead) { Vec3 f = Vec3.FromYaw(yaw), r = new Vec3(f.z, 0, -f.x); return feet + r * (i == 0 ? -0.27f : 0.27f) + f * ahead + Vec3.Up * 0.05f; }

        public int Node => index < 0 && path.Count > 0 ? path[0] : index < path.Count ? path[index] : path.Count > 0 ? path[path.Count - 1] : Nav.Nearest(feet + Vec3.Up * 0.5f, 3, 2, 3);
        public Vec3 Goal => path.Count > 0 ? Nav.nodes[path[path.Count - 1]].position : feet;

        /// <summary>Takes a new way. It has to begin at Node.</summary>
        public void Follow(List<int> way) { if (leap != null && path.Count > index) { int next = path[Math.Min(index + 1, path.Count - 1)]; path.Clear(); path.Add(next); if (way.Count > 0 && way[0] == next) path.AddRange(way.GetRange(1, way.Count - 1)); index = -1; return; } path.Clear(); path.AddRange(way); index = 0; stuckAt = -1; perchGoal = 0; }
        /// <summary>The node a new way has to begin at: where it is, or where the leap that is under way will end.</summary>
        public int StartNode => leap != null && index + 1 < path.Count ? path[Math.Max(0, index + 1)] : Node;
        public void Stop() { if (leap != null || path.Count == 0) return; int n = Node; path.Clear(); path.Add(n); index = 0; }
        public void Pause(float seconds) { pause = Math.Max(pause, seconds); }
        public void Launch(Vec3 v) { flying = true; flight = v; flown = 0; leap = null; perch = perchGoal = 0; }
        /// <summary>Climbs to the ceiling above and hangs there, if there is one within reach.</summary>
        public bool Perch() { Vec3 a = feet + Vec3.Up * 0.5f; if (Moving || !W.SphereCast(a, a + Vec3.Up * 4.6f, 0.2f, out Hit h, ColliderFlags.Minor) || h.distance < 1.4f) return false; perchHeight = h.position.y - feet.y - 0.45f; perchGoal = 1; return true; }
        /// <summary>Knocked a little way back, as far as there is floor.</summary>
        public void Shove(Vec3 by) { if (flying || perch > 0.01f || by.Length < 0.05f) return; Vec3 a = feet + Vec3.Up * 0.45f, b = a + by; if (W.SphereCast(a, b, legs.radius, out Hit h, ColliderFlags.Minor)) b = h.position; int n = Nav.Nearest(b, 0.9f, 0.5f, 0.9f); if (n < 0) return; path.Clear(); path.Add(n); path.Add(n); index = 0; from = feet; leap = Nav.nodes[n].position; kind = EdgeKind.Walk; along = 0; span = Math.Max(0.1f, Vec3.Distance(from, leap.Value)); shoved = 0.3f; }
        float shoved;
        public void Unperch() => perchGoal = 0;

        public void Step(float dt)
        {
            pause -= dt; shoved -= dt; Vec3 before = feet; if (flying) { Fly(dt); Write(dt); return; }
            perch = Mathx.MoveTowards(perch, perchGoal, dt * 1.4f / Math.Max(1, perchHeight) * 2); if (pause <= 0 && perch <= 0.01f) { float left = shoved > 0 ? 4.5f * dt : speed * (actor.slow > 0 ? 0.55f : 1) * dt; for (int k = 0; k < 6 && left > 1e-4f; k++) if (!Advance(ref left)) break; }
            Vec3 v = (feet - before) / Math.Max(dt, 1e-4f); velocity = Vec3.Lerp(velocity, v, Mathx.Damp(0.07f, dt)); if (velocity.FlatLength > 0.4f) yaw = Mathx.LerpAngle(yaw, (float)Math.Atan2(velocity.x, velocity.z), Mathx.Damp(0.09f, dt)); Write(dt);
        }

        bool Advance(ref float left)
        {
            if (leap == null)
            {
                if (index >= path.Count - 1) return false; index = Math.Max(index, 0); int a = path[index], b = path[index + 1]; EdgeKind k = EdgeKind.Walk; int device = -1; bool found = index == 0 && Vec3.FlatDistance(feet, Nav.nodes[a].position) > 0.5f;
                foreach (NavEdge e in Nav.Edges(a)) if (e.to == b) { k = e.kind; device = e.device; found = true; break; } if (!found) foreach (NavEdge e in Nav.Claws(a)) if (e.to == b) { k = e.kind; device = e.device; break; }
                if (device >= 0 && !Open(device)) { left = 0; stuckAt = device; return false; } stuckAt = -1;
                if (k == EdgeKind.Walk) { int far = Straighten(); index = far - 1; b = path[far]; }
                from = feet; leap = Nav.nodes[b].position; kind = k; along = 0; Vec3 d = leap.Value - from; span = Math.Max(0.05f, k == EdgeKind.Climb ? Math.Abs(d.y) * 1.25f + d.FlatLength : k == EdgeKind.Drop ? d.FlatLength * 0.8f + Mathx.Sqrt(Math.Abs(d.y)) * 0.9f : k == EdgeKind.Hop ? d.Length * 1.2f + 0.35f : k == EdgeKind.Swim ? d.Length * 1.8f : d.Length);
            }
            float need = span * (1 - along); float go = Math.Min(left, need); along += go / span; left -= go; Vec3 to = leap.Value; float t = Mathx.Clamp01(along);
            switch (kind)
            {
                case EdgeKind.Hop: { float top = Math.Max(from.y, to.y) + 0.35f; feet = Vec3.Lerp(from, to, t); float rise = Math.Max(from.y, to.y); feet.y = Mathx.Lerp(from.y, to.y, t) + 4 * t * (1 - t) * (top - (from.y + to.y) * 0.5f); break; }
                case EdgeKind.Drop: { float u = Mathx.Clamp01(t * 1.6f); feet = Vec3.Lerp(from, to, u); float f = Mathx.Clamp01((t - 0.25f) / 0.75f); feet.y = Mathx.Lerp(from.y, to.y, f * f); break; }
                case EdgeKind.Climb: { bool up = to.y > from.y; float u = up ? Mathx.SmoothStep(0.72f, 1, t) : Mathx.SmoothStep(0, 0.28f, t); feet = Vec3.Lerp(from, to, u * 0.92f + t * 0.08f); feet.y = Mathx.Lerp(from.y, to.y, up ? Mathx.Clamp01(t / 0.8f) : Mathx.Clamp01((t - 0.2f) / 0.8f)); break; }
                default: feet = Vec3.Lerp(from, to, t); break;
            }
            if (along >= 0.9999f) { feet = to; leap = null; index++; return index < path.Count - 1; } return true;
        }

        /// <summary>The farthest of the next steps that can be walked to in a straight line.</summary>
        int Straighten()
        {
            int best = index + 1; for (int j = index + 2; j < Math.Min(path.Count, index + 10); j++)
            {
                bool walk = false; foreach (NavEdge e in Nav.Edges(path[j - 1])) if (e.to == path[j]) { walk = e.kind == EdgeKind.Walk && e.device < 0; break; } if (!walk) break;
                Vec3 q = Nav.nodes[path[j]].position; if (Math.Abs(q.y - feet.y) > 0.1f) break; if (W.SphereCast(feet + Vec3.Up * 0.42f, q + Vec3.Up * 0.42f, legs.radius, out _, ColliderFlags.Minor)) break;
                int steps = (int)(Vec3.Distance(feet, q) / 0.35f); bool floor = true; for (int s = 1; s < steps && floor; s++) { int n = Nav.Nearest(Vec3.Lerp(feet, q, s / (float)steps) + Vec3.Up * 0.6f, 0.45f, 0.1f, 0.8f); floor = n >= 0; } if (!floor) break; best = j;
            }
            return best;
        }

        bool Open(int device) { DeviceNow n = match.state.devices[device]; DeviceDef d = match.level.devices[device]; if (n.Has(DeviceFlags.Broken)) return true; if (d.kind == DeviceKind.GrowthNode) return n.value < 0.35f; if (d.kind == DeviceKind.Pane || d.kind == DeviceKind.VentCover) return false; return n.value > 0.62f; }

        void Fly(float dt)
        {
            flown += dt; flight += Vec3.Down * 9.8f * dt; Vec3 chest = feet + Vec3.Up * 0.5f, to = chest + flight * dt; velocity = flight;
            if (W.SphereCast(chest, to, 0.24f, out Hit h, ColliderFlags.Minor)) { chest = h.position + h.normal * 0.01f; if (h.normal.y > 0.6f || flown > 2.5f) { Land(); return; } flight = Vec3.Reject(flight, h.normal) * 0.5f; } else chest = to; feet = chest - Vec3.Up * 0.5f; if (flown > 3 || feet.y < W.killY) Land(); yaw = flight.FlatLength > 1 ? (float)Math.Atan2(flight.x, flight.z) : yaw;
        }
        void Land() { flying = false; velocity = Vec3.Zero; int n = Nav.Nearest(feet + Vec3.Up * 0.5f, 4, 2.5f, 4); if (n >= 0) { path.Clear(); path.Add(n); index = 0; Vec3 to = Nav.nodes[n].position; if (Vec3.Distance(to, feet) > 0.15f) { path.Add(n); from = feet; leap = to; kind = EdgeKind.Walk; along = 0; span = Math.Max(0.1f, Vec3.Distance(from, to)); } } }

        /// <summary>Where the head and the hands are.</summary>
        void Write(float dt)
        {
            Vec3 f = Vec3.FromYaw(yaw), r = new Vec3(f.z, 0, -f.x); float pace = velocity.Length; float high = stand; bool down = actor.life == Life.Downed; if (down) high = 0.42f; if (actor.pose.Has(64) || headLow) high *= 0.72f;
            int node = Node; if (node >= 0) high = Math.Min(high, Math.Max(Math.Min(0.45f, stand), Nav.nodes[node].headroom - 0.28f)); Vec3 head = feet + Vec3.Up * (high + perch * perchHeight - (perch > 0 ? perch * 0.35f : 0)) + f * Mathx.Clamp(pace * 0.05f, 0, 0.25f);
            gait += pace * dt / (1.25f * size); head.y += (float)Math.Sin(gait * Mathx.Tau) * Mathx.Clamp01(pace / 3) * 0.045f; smoothHead = Vec3.Lerp(smoothHead, head, flying ? 1 : Mathx.Damp(0.03f, dt)); if (Vec3.Distance(smoothHead, head) > 0.8f) smoothHead = head; head = smoothHead;
            Vec3 want = look.HasValue ? look.Value - head : pace > 0.5f ? velocity : f; want.y = Mathx.Clamp(want.y, -2, 2); if (want.SqrLength < 0.01f) want = f; lookNow = Vec3.Lerp(lookNow, want.Normalized, Mathx.Damp(0.09f, dt)); if (lookNow.SqrLength < 0.01f) lookNow = f; Quat gaze = Quat.Look(lookNow.Normalized, Vec3.Up);
            bool climbing = leap != null && kind == EdgeKind.Climb, swims = leap != null && kind == EdgeKind.Swim || node >= 0 && Nav.nodes[node].water; byte flags = 0;
            for (int i = 0; i < 2; i++)
            {
                float phase = gait + i * 0.5f; phase -= (float)Math.Floor(phase); Vec3 s = r * ((i == 0 ? -0.26f : 0.26f) * size), goal;
                if (reach.HasValue && i == reachHand) goal = head + (reach.Value - head).ClampLength(0.82f * size);
                else if (perch > 0.05f) { goal = head + s * 1.2f + f * (i == 0 ? 0.15f : -0.1f) + Vec3.Up * 0.42f; flags |= (byte)(4 << i); }
                else if (flying) goal = head + s + f * 0.55f + Vec3.Up * 0.05f;
                else if (climbing) { goal = head + s * 0.5f + f * 0.32f + Vec3.Up * ((float)Math.Sin((phase + 0.25f) * Mathx.Tau) * 0.3f + 0.12f); flags |= (byte)(4 << i); }
                else if (swims) goal = head + s * (1.2f + (float)Math.Cos(phase * Mathx.Tau) * 0.5f) + f * (0.25f + (float)Math.Sin(phase * Mathx.Tau) * 0.4f) - Vec3.Up * 0.2f;
                else if (pace < 0.35f) { goal = feet + s * 1.05f + f * 0.2f + Vec3.Up * 0.05f; if (!down && high > 0.7f && actor.Survivor) goal = Vec3.Lerp(goal, head + s + f * 0.2f + Vec3.Down * 0.45f, 0.75f); }
                else if (phase < 0.5f) { if (Vec3.FlatDistance(plant[i], feet) > 0.95f * size || plant[i] == Vec3.Zero) plant[i] = feet + s + velocity * 0.12f + f * (0.32f * size) + Vec3.Up * 0.05f; goal = plant[i]; goal.y = feet.y + 0.05f; }
                else { float t = (phase - 0.5f) * 2; Vec3 next = feet + s + velocity * 0.1f + f * (0.4f * size); goal = Vec3.Lerp(plant[i], next, Mathx.Smooth(t)); goal.y = feet.y + 0.05f + (float)Math.Sin(t * Mathx.Pi) * 0.3f; if (t > 0.9f) plant[i] = next.WithY(feet.y + 0.05f); }
                Vec3 off = goal - head; if (off.Length > 1.05f * size) goal = head + off.Normalized * (1.05f * size); hand[i] = Vec3.Lerp(hand[i], goal, Mathx.Damp(phase < 0.5f && pace > 1 ? 0.012f : 0.035f, dt)); if (Vec3.Distance(hand[i], head) > 1.4f * size) hand[i] = goal;
            }
            if (grip) flags |= 3; if (swims) flags |= 32; else if (!flying && perch < 0.05f) flags |= 16; if (headLow) flags |= 64;
            Quat palms = Quat.Look((f + Vec3.Down * 0.4f).Normalized, Vec3.Up); actor.pose = new Pose { head = head, headRot = gaze, left = hand[0], right = hand[1], leftRot = palms, rightRot = palms, velocity = perch > 0.05f ? Vec3.Zero : velocity, flags = flags };
        }
        public bool headLow;
    }
}
