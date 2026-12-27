using System;

namespace Outbreak.Simulation
{
    /// <summary>What a blow is made of. Every creature takes each of them differently.</summary>
    public enum Harm : byte { Blunt, Edge, Shock, Fire, Bolt, Chem, Pulse, Crush }
    /// <summary>Where it lands. The left and right are those of the creature.</summary>
    public enum HitZone : byte { Body, Head, ArmLeft, ArmRight, Legs, Weak }
    /// <summary>What no longer works on a creature.</summary>
    [Flags] public enum Maim : byte { HurtLeft = 1, LostLeft = 2, HurtRight = 4, LostRight = 8, HurtLegs = 16, HurtHead = 32, Torn = 64, Ragged = 128 }

    /// <summary>A body as something that can be hit: worked out from the pose, so that the host and every player see the same one.</summary>
    public static class Hitbox
    {
        /// <summary>From the eyes down to the floor.</summary>
        public static float Height(Creature c) => c switch { Creature.Stalker => 0.62f, Creature.Howler => 0.98f, Creature.Brute => 1.08f, Creature.Warden => 1.12f, Creature.Origin => 6, Creature.Spore => 0.88f, _ => 0.86f };
        /// <summary>The place that is worst protected, seen from the eyes: x to its right, z the way it faces. How large it is comes after.</summary>
        public static Vec3 Weak(Creature c, out float radius)
        {
            switch (c)
            {
                case Creature.Stalker: radius = 0.11f; return new Vec3(0, -0.10f, -0.16f);       // the growth at the nape
                case Creature.Howler: radius = 0.14f; return new Vec3(0, -0.20f, 0.13f);         // the sac at its throat
                case Creature.Brute: radius = 0.21f; return new Vec3(0, -0.20f, -0.34f);         // the organ between its shoulders
                case Creature.Spore: radius = 0.17f; return new Vec3(0, -0.22f, -0.20f);         // the sacs it carries
                case Creature.Warden: radius = 0.18f; return new Vec3(0, -0.24f, -0.28f);        // where the harness has grown in
                case Creature.Origin: radius = 0.75f; return new Vec3(0, -1.1f, 0.35f);
                default: radius = 0; return Vec3.Zero;
            }
        }
        /// <summary>The way the trunk faces: with the gaze, but level.</summary>
        public static Quat Facing(in Pose p) => Quat.FromYaw(p.headRot.Yaw);
        public static Vec3 WeakAt(Creature c, in Pose p, out float radius) => p.head + Facing(p) * Weak(c, out radius);

        /// <summary>How near two lines come to each other, and how far along the first that is.</summary>
        static float Near(Vec3 a, Vec3 b, Vec3 c, Vec3 d, out float s)
        {
            Vec3 u = b - a, v = d - c, w = a - c; float A = u.SqrLength, B = Vec3.Dot(u, v), C = v.SqrLength, D = Vec3.Dot(u, w), E = Vec3.Dot(v, w), det = A * C - B * B; s = A < 1e-9f ? 0 : det > 1e-7f ? Mathx.Clamp01((B * E - C * D) / det) : 0; float t = C < 1e-9f ? 0 : Mathx.Clamp01((B * s + E) / C); if (A > 1e-9f) s = Mathx.Clamp01((B * t - D) / A); return Vec3.Distance(a + u * s, c + v * t);
        }

        /// <summary>The same for one that may be larger or smaller than its kind: everything is measured as if it were not.</summary>
        public static bool Meets(Vec3 a, Vec3 b, float r, Actor v, in Pose p, out HitZone zone, out Vec3 at)
        {
            float k = v.Size; if (k == 1) return Meets(a, b, r, v.creature, p, v.maim, out zone, out at); Vec3 h = p.head; Pose q = p; q.left = h + (p.left - h) / k; q.right = h + (p.right - h) / k; bool hit = Meets(h + (a - h) / k, h + (b - h) / k, r / k, v.creature, q, v.maim, out zone, out at); at = h + (at - h) * k; return hit;
        }
        /// <summary>Whether something of this thickness that goes from a to b meets the body, where first, and on which part.</summary>
        public static bool Meets(Vec3 a, Vec3 b, float r, Creature c, in Pose p, Maim gone, out HitZone zone, out Vec3 at)
        {
            zone = HitZone.Body; at = b; if (c == Creature.None) return false; float big = c == Creature.Origin ? 4.5f : c == Creature.Brute || c == Creature.Warden ? 1.35f : 1; if (Near(a, b, p.head, p.head, out _) > 2.6f * (c == Creature.Origin ? 6 : 1)) return false;
            float best = 9; HitZone found = HitZone.Body; bool any = false; void Try(Vec3 x, Vec3 y, float size, HitZone z, float favour) { float d = Near(a, b, x, y, out float s); if (d > size + r) return; float score = s - favour; if (any && score >= best) return; any = true; best = score; found = z; }
            Quat f = Facing(p); Vec3 weak = WeakAt(c, p, out float wr), neck = p.head + Vec3.Down * 0.14f * big, hip = p.head + Vec3.Down * Math.Min(0.52f * big, Height(c) * 0.62f) - f * Vec3.Forward * (c == Creature.Stalker ? 0.3f : 0.1f), sole = hip.WithY(p.head.y - Height(c) + 0.06f); float len = Math.Max(0.01f, Vec3.Distance(a, b)), edge = 0.05f / len;
            Try(weak, weak, wr, HitZone.Weak, edge * 3); Try(p.head, p.head, 0.16f * big, HitZone.Head, edge * 2); Try(neck, hip, 0.21f * big, HitZone.Body, 0); if (c != Creature.Origin) Try(hip, sole, 0.15f * big, HitZone.Legs, 0);
            for (int h = 0; h < 2; h++) { if ((gone & (h == 0 ? Maim.LostLeft : Maim.LostRight)) != 0) continue; Vec3 shoulder = neck + f * new Vec3(h == 0 ? -0.2f : 0.2f, -0.05f, 0) * big; Try(shoulder, p.Hand(h), 0.075f * big, h == 0 ? HitZone.ArmLeft : HitZone.ArmRight, 0); }
            if (!any) return false; zone = found; Near(a, b, found == HitZone.Weak ? weak : found == HitZone.Head ? p.head : neck, found == HitZone.Weak ? weak : found == HitZone.Head ? p.head : found == HitZone.Legs ? sole : hip, out float k); at = Vec3.Lerp(a, b, k); return true;
        }
    }
}
