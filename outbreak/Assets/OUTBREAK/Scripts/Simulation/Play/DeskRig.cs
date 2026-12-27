using System;

namespace Outbreak.Simulation
{
    /// <summary>What somebody at a desk does with the head and the hands. Mouse movements are in radians since the last frame.</summary>
    public struct DeskInput { public float ahead, side, lookX, lookY; public bool leftHand, rightHand, trigger, high, menu, stick; public float turnStick; }

    /// <summary>
    /// The head and the arms of somebody at a desk. The legs do the walking (<see cref="WalkLocomotion"/>); the arms swing with them, hold what they
    /// carry in front of the eyes, and go where they are sent. What a creature does with its arms while it runs is only for the eye as well.
    /// </summary>
    public sealed class DeskRig
    {
        /// <summary>Where a hand has to be, seen from the head, if somebody else than the walk decides about it; how quickly it goes there (99 or more: at once); whether it is closed; whether it is held up in front of the eyes.</summary>
        public readonly Vec3?[] to = new Vec3?[2]; public readonly float[] quickly = { 18, 18 }; public readonly bool[] closed = new bool[2], shows = new bool[2];
        /// <summary>What the legs do: metres in a second, steps so far, how high the eyes are above the soles; on the ground, on all fours, in deep water; the body of a creature.</summary>
        public float pace, strides, eye = 1.6f; public bool grounded = true, crawls, swims, beast;
        public float yaw, pitch; readonly Vec3[] hand = { new Vec3(-0.24f, -0.6f, 0.1f), new Vec3(0.24f, -0.6f, 0.1f) }; const float Eye = 1.6f;

        public RigInput Step(in DeskInput d, float dt)
        {
            yaw = Mathx.WrapAngle(yaw + d.lookX); pitch = Mathx.Clamp(pitch + d.lookY, -1.35f, 1.35f); Quat level = Quat.FromYaw(yaw), view = Quat.Euler(pitch, yaw, 0); Vec3 head = new Vec3(0, Eye, 0), go = new Vec3(d.side, 0, d.ahead), way = go.SqrLength > 0.01f ? go.Normalized : Vec3.Forward; bool goes = pace > 0.35f; float quickness = Mathx.Clamp01((pace - 1) / 4.3f), cycle = strides * Mathx.Pi; var points = new bool[2];
            for (int h = 0; h < 2; h++)
            {
                float g = h == 0 ? -1 : 1, swing = (float)Math.Sin(cycle) * g; Vec3 want; float quick = 14;
                if (to[h] != null) { want = to[h].Value; quick = quickly[h] >= 99 ? 1e6f : quickly[h]; points[h] = true; }
                else if (h == 0 ? d.leftHand : d.rightHand) { want = view * new Vec3(g * 0.10f, -0.06f, 0.62f); quick = 11; points[h] = true; }
                else if (swims) { float t = Mathx.Smooth(0.5f + 0.5f * (float)Math.Sin(cycle * 2)); want = level * new Vec3(g * Mathx.Lerp(0.1f, 0.5f, t), Mathx.Lerp(-0.12f, -0.3f, t), Mathx.Lerp(0.55f, 0.1f, t)); quick = 12; }
                else if (shows[h]) { want = view * new Vec3(g * 0.24f, 0, 0.36f) + Vec3.Down * (0.32f + (goes ? 0.02f * (float)Math.Abs(Math.Sin(cycle)) : 0)); points[h] = true; }
                else if (beast || crawls)
                {   // on all fours: one hand on the floor, the other on its way
                    float t = strides * 0.5f + (h == 0 ? 0 : 0.5f); t -= (float)Math.Floor(t); float far = beast ? 0.42f : 0.2f, x = t < 0.5f ? Mathx.Lerp(far, -far, t * 2) : Mathx.Lerp(-far, far, t * 2 - 1), low = eye - 0.05f, y = t < 0.5f ? -low : -low + 0.22f * (float)Math.Sin((t * 2 - 1) * Mathx.Pi); if (!goes) { x = 0.12f; y = -low; } if (!grounded) y = -0.4f; want = level * (way * x + new Vec3(g * 0.22f, 0, beast ? 0.12f : 0.22f)) + Vec3.Up * Math.Max(y, -1); quick = 30;
                }
                else if (!grounded) want = level * new Vec3(g * 0.36f, -0.46f, 0.18f);
                else if (goes) want = level * new Vec3(g * Mathx.Lerp(0.27f, 0.22f, quickness), Mathx.Lerp(-0.7f, -0.5f, quickness) + Math.Max(0, swing) * Mathx.Lerp(0.06f, 0.2f, quickness), Mathx.Lerp(0.04f, 0.1f, quickness) + swing * Mathx.Lerp(0.18f, 0.32f, quickness) * Math.Sign(d.ahead >= -0.1f ? 1 : -1));
                else want = level * new Vec3(g * 0.27f, -0.72f, 0.05f);
                hand[h] = Vec3.Lerp(hand[h], want, Mathx.Clamp01(dt * quick));
            }
            // A hand that is held up points where one looks, so that a ray meets what is in the middle of the picture. The others hang with the arm.
            Vec3 look = view * Vec3.Forward * 1.4f; Quat Aim(int h) => points[h] ? Quat.Look((look - hand[h]).Normalized, view * Vec3.Up) : beast || crawls || swims ? level * Quat.AxisAngle(Vec3.Right, 0.4f) : level * Quat.AxisAngle(Vec3.Right, Mathx.Lerp(1.25f, 0.2f, goes ? quickness : 0));
            return new RigInput { body = new TrackedInput { head = head, headRot = view, left = head + hand[0], right = head + hand[1], leftRot = Aim(0), rightRot = Aim(1), leftGrip = d.leftHand || closed[0], rightGrip = d.rightHand || closed[1] }, rightTrigger = d.trigger, leftTrigger = d.trigger && d.leftHand, rightHigh = d.high, menu = d.menu, rightStick = d.stick, rightX = d.turnStick };
        }
    }
}
