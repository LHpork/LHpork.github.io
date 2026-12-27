using System;

namespace Outbreak.Simulation
{
    /// <summary>What somebody does who sits at a desk instead of wearing a headset. Mouse movements are in radians since the last frame.</summary>
    public struct DeskInput { public float ahead, side, lookX, lookY; public bool jump, duck, leftHand, rightHand, trigger, low, high, menu, stick; public float turnStick; }

    /// <summary>
    /// Plays the arms of somebody at a desk, so that the game can be tried without a headset: walking is the same strokes of the hands that a person
    /// would make, and a hand that reaches out goes where one looks. The rules of movement stay the same; nobody is faster at a desk.
    /// </summary>
    public sealed class DeskRig
    {
        public float yaw, pitch; float phase, leap = -1; bool strokeLeft; readonly Vec3[] hand = { new Vec3(-0.24f, -0.34f, 0.32f), new Vec3(0.24f, -0.34f, 0.32f) }; const float Eye = 1.6f;

        public RigInput Step(in DeskInput d, float dt)
        {
            yaw = Mathx.WrapAngle(yaw + d.lookX); pitch = Mathx.Clamp(pitch + d.lookY, -1.35f, 1.35f); Quat level = Quat.FromYaw(yaw), view = Quat.Euler(pitch, yaw, 0); Vec3 head = new Vec3(0, Eye, 0), go = new Vec3(d.side, 0, d.ahead); float speed = Math.Min(1, go.Length);
            if (d.jump && leap < 0) leap = 0; bool leaping = leap >= 0; if (leaping) { leap += dt; if (leap > 0.42f) leap = -1; }
            for (int h = 0; h < 2; h++)
            {
                float g = h == 0 ? -1 : 1; bool reach = h == 0 ? d.leftHand : d.rightHand; Vec3 want; float quick = 14;
                if (reach) { want = view * new Vec3(g * 0.10f, -0.06f, 0.62f); quick = 11; }
                else if (leaping) { Vec3 lean = speed > 0.1f ? level * go.Normalized * 0.18f : Vec3.Zero; want = leap < 0.14f ? level * new Vec3(g * 0.25f, -0.42f, 0.10f) + lean : leap < 0.27f ? Vec3.Lerp(level * new Vec3(g * 0.25f, -0.42f, 0.10f) + lean, level * new Vec3(g * 0.25f, -1.05f, 0.10f) - lean, (leap - 0.14f) / 0.12f) : level * new Vec3(g * 0.25f, -0.30f, 0.20f); quick = 99; }
                else if (speed > 0.1f) { Vec3 way = level * go.Normalized, side = level * new Vec3(g * 0.18f, 0, 0); bool pulls = strokeLeft == (h == 0); float t = phase; float x = pulls ? Mathx.Lerp(0.50f, -0.50f, t) : Mathx.Lerp(-0.50f, 0.50f, t), y = pulls ? -0.74f : Mathx.Lerp(-0.74f, -0.34f, Mathx.Sin(Math.Min(1, t * 1.02f) * Mathx.Pi)); if (!pulls && t > 0.9f) y = -0.62f; want = way * x + side + Vec3.Up * y; quick = 40; }
                else want = view * new Vec3(g * 0.24f, 0, 0.36f) + Vec3.Down * 0.32f;
                hand[h] = Vec3.Lerp(hand[h], want, Mathx.Clamp01(dt * quick));
            }
            if (speed > 0.1f && !leaping) { phase += dt / Mathx.Lerp(0.42f, 0.20f, speed); if (phase >= 1) { phase = 0; strokeLeft = !strokeLeft; } } else phase = 0;
            // The hands point where one looks, so that a ray meets what is in the middle of the picture.
            Vec3 look = view * Vec3.Forward * 1.4f; Quat Aim(int h, bool reaches) => reaches || speed <= 0.1f ? Quat.Look((look - hand[h]).Normalized, view * Vec3.Up) : level * Quat.AxisAngle(Vec3.Right, 0.4f);
            return new RigInput { body = new TrackedInput { head = head, headRot = view, left = head + hand[0], right = head + hand[1], leftRot = Aim(0, d.leftHand), rightRot = Aim(1, d.rightHand), leftGrip = d.leftHand, rightGrip = d.rightHand }, rightTrigger = d.trigger, leftTrigger = d.trigger && d.leftHand, leftLow = d.duck, rightLow = d.low, rightHigh = d.high, menu = d.menu, rightStick = d.stick, rightX = d.turnStick };
        }
    }
}
