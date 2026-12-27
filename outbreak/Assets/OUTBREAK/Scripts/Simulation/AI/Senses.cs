using System;

namespace Outbreak.Simulation
{
    /// <summary>What a body can see and hear, the same for people and creatures. Whoever wants to know something about somebody else has to come through here.</summary>
    public static class Senses
    {
        /// <summary>How quickly something is noticed (0 = not at all): by distance, light, movement, the corner of the eye, and what is in between.</summary>
        public static float Notice(Match m, Vec3 eye, Vec3 dir, Vec3 at, Vec3 also, float lit, float speed, float sight, float corner = 0.45f, float near = 1.6f)
        {
            Vec3 to = at - eye; float d = to.Length, range = Mathx.Lerp(5.5f, 24, lit) * sight; if (d > range) return 0; float angle = d > 0.01f ? Vec3.Dot(to / d, dir) : 1, cone = angle > 0.62f ? 1 : angle > 0.1f ? corner : d < near ? 0.8f : 0; if (cone <= 0 || !m.place.world.CanSee(eye, at) && !m.place.world.CanSee(eye, also)) return 0;
            return cone * (0.45f + Mathx.Clamp01(speed / 3)) * (1.15f - d / range) * (0.4f + lit * 0.8f);
        }
        /// <summary>Whether somebody sees what happens over there.</summary>
        public static bool Sees(Match m, Actor who, Vec3 at, float range = 18) => who.life == Life.Active && who.blind <= 0 && Notice(m, who.pose.head, who.pose.headRot.Forward, at, at + Vec3.Up * 0.3f, Math.Max(0.25f, m.place.Light(at)), 2, range / 24) > 0;
        /// <summary>How clearly somebody hears it (0..1), round corners and through what stands open.</summary>
        public static float Hears(Match m, Actor who, Vec3 at, float radius) { if (who.deaf > 0) radius *= 0.15f; if (Vec3.Distance(at, who.pose.head) > radius) return 0; float d = m.place.acoustics.Distance(at, who.pose.head, radius); return d > radius ? 0 : 1 - d / radius; }
    }
}
