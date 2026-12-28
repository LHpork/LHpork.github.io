using System;

namespace Outbreak.Simulation
{
    /// <summary>What a body does when it is hit, limps, burns, loses a part or dies. All of it is worked out from what everybody knows about it, so that everybody sees the same.</summary>
    public sealed partial class BodyRig
    {
        float fallen, writhe, thudIn; bool thud; /// <summary>True once, when a dead body has come down: for the dust and the sound.</summary>
        public bool Thud() { bool t = thud; thud = false; return t; }
        /// <summary>How far down it lies, 0..1.</summary>
        public float Fallen => fallen;
        static float Ease(float t, float from, float to) => Mathx.Smooth(Mathx.Clamp01((t - from) / (to - from)));

        /// <summary>Where the head and the hands go when they are no longer where their owner wants them.</summary>
        Pose Hurts(in Pose given, in BodyLook look, float dt)
        {
            Pose p = given; if (!look.dies)
            {
                fallen = 0; writhe = 0; if ((look.maim & Maim.HurtHead) != 0) p.headRot = p.headRot * Quat.AxisAngle(Vec3.Forward, 0.30f + 0.05f * (float)Math.Sin(time * 2.1f)) * Quat.AxisAngle(Vec3.Right, 0.12f);
                if ((look.maim & Maim.HurtLegs) != 0 && kind != Creature.Origin) p.head += Vec3.Up * (-0.05f * Math.Abs((float)Math.Sin(time * 5)) * Mathx.Clamp01(p.velocity.Flat.Length));
                Quat f = Quat.FromYaw(p.headRot.Yaw); if (look.flinch > 0) { p.head += look.push * (0.13f * look.flinch); p.headRot = Quat.AxisAngle(Vec3.Cross(Vec3.Up, look.push.SqrLength > 0.01f ? look.push.Normalized : Vec3.Forward).Normalized, 0.55f * look.flinch) * p.headRot; }
                if (look.act == Act.Stunned && look.actLength > 1.1f && kind != Creature.Origin && look.life == Life.Active) { float k = Ease(look.actTime, 0.05f, 0.4f) * (1 - Ease(look.actTime, look.actLength - 0.6f, look.actLength)); p.head += Vec3.Down * (0.17f * k) + look.push * (0.06f * k); }      // it goes down on a knee, and has to get up again
                // an arm that hurts is held close, one that is gone hangs as a stump
                for (int s = 0; s < 2; s++) { bool hurt = (look.maim & (s == 0 ? Maim.HurtLeft : Maim.HurtRight)) != 0, lost = (look.maim & (s == 0 ? Maim.LostLeft : Maim.LostRight)) != 0; if (!hurt && !lost && look.act != Act.Stunned) continue; float g = s == 0 ? -1 : 1; Vec3 near = p.head + f * new Vec3(g * 0.20f, -0.40f, 0.20f); float k = lost ? 0.9f : look.act == Act.Stunned ? 0.45f : look.act == Act.None ? 0.35f : 0; Vec3 to = Vec3.Lerp(p.Hand(s), near + (look.act == Act.Stunned ? new Vec3(0, 0.12f * (float)Math.Sin(time * 7 + s * 2), 0) : Vec3.Zero), k); if (s == 0) p.left = to; else p.right = to; }
                return p;
            }
            float t = look.dead, big = kind == Creature.Brute || kind == Creature.Warden ? 1.6f : 1; Quat yaw = Quat.FromYaw(given.headRot.Yaw); Vec3 fw = yaw * Vec3.Forward; if (look.push.SqrLength > 0.1f) fw = (fw * 0.35f + look.push).Flat.Normalized; float ground = floor != null ? floor(given.head + Vec3.Up * 0.05f, 9) : given.head.y - Hitbox.Height(kind); if (float.IsNaN(ground)) ground = given.head.y - Hitbox.Height(kind); float low = ground + 0.17f * big, high = Math.Max(low, Math.Min(given.head.y, ground + Hitbox.Height(kind) * 1.05f)), drop = given.head.y - high; p.velocity = Vec3.Zero; p.flags = 0;
            Vec3 Hand(float x, float y, float z) => p.head + yaw * new Vec3(x, y, z); float w(float hz, float o) => (float)Math.Sin(t * hz + o); switch (kind)
            {
                case Creature.Stalker:
                {   // it does not stop when it should: every joint tries to get away on its own, then it folds up, and twice more something moves
                    float fit = 1 - Ease(t, 0.9f, 1.9f); fallen = Ease(t, 0.25f, 1.15f); writhe = 1.4f * fit + (t > 2.9f && t < 3.15f || t > 5.0f && t < 5.12f ? 1.2f : 0); p.head = given.head.WithY(Mathx.Lerp(high, low, fallen) + drop * (1 - Ease(t, 0, 0.35f))) + yaw * new Vec3(0.16f * w(23, 0), 0.10f * Math.Abs(w(17, 1)), 0.12f * w(19, 2)) * fit + fw * (0.55f * fallen); p.headRot = yaw * Quat.Euler(-0.9f * fit + 0.5f * w(21, 1) * fit + 0.2f, 0.9f * w(13, 0) * fit, 1.25f * (1 - fit) + 1.1f * w(16, 2) * fit);
                    float curl = Ease(t, 1.5f, 2.6f); p.left = Vec3.Lerp(Hand(-0.55f + 0.3f * w(20, 1) * fit, 0.1f + 0.35f * w(15, 0) * fit, 0.35f * w(18, 3) * fit), Hand(-0.13f, -0.08f, 0.16f), curl); p.right = Vec3.Lerp(Hand(0.55f + 0.3f * w(22, 2) * fit, 0.1f + 0.35f * w(14, 2) * fit, 0.35f * w(17, 0) * fit), Hand(0.12f, -0.09f, 0.20f), curl); break;
                }
                case Creature.Brute: case Creature.Warden:
                {   // it does not believe it: it stands, it goes to its knees, and then all of it comes down at once
                    float knees = Ease(t, 0.7f, 1.4f), fall = Mathx.Clamp01((t - 1.9f) / 0.55f); fall *= fall; fallen = fall; writhe = t < 1.9f ? 0.5f : 0; p.head = given.head.WithY(drop * (1 - Ease(t, 0, 0.3f)) + Mathx.Lerp(Mathx.Lerp(high, ground + 0.70f, knees), low, fall)) + fw * (0.12f * w(3, 0) * (1 - knees) + 0.75f * fall); p.headRot = yaw * Quat.Euler(Mathx.Lerp(-0.35f + 0.3f * knees, 0.5f, fall), 0, 0.15f * w(4, 0) * (1 - fall) + 0.7f * fall);
                    p.left = Vec3.Lerp(Hand(-0.22f, -0.35f, 0.34f), Hand(-0.52f, -0.12f, 0.10f), fall); p.right = Vec3.Lerp(Hand(0.30f, -0.30f, 0.36f), Hand(0.46f, -0.12f, 0.34f), fall); break;
                }
                case Creature.Howler:
                {   // the last of its breath goes out before it does
                    float back = Ease(t, 0, 0.5f) * (1 - Ease(t, 1.7f, 2.3f)); fallen = Ease(t, 1.7f, 2.7f); writhe = 0.7f * back; p.head = given.head.WithY(drop * (1 - Ease(t, 0, 0.3f)) + Mathx.Lerp(high + 0.06f * back, low, fallen)) + yaw * new Vec3(0.38f * fallen, 0, -0.10f * back); p.headRot = yaw * Quat.Euler(-1.0f * back + 0.1f, 0.4f * fallen, -1.35f * fallen); p.left = Vec3.Lerp(Hand(-0.09f, -0.22f, 0.14f), Hand(-0.35f, 0.0f, 0.38f), fallen); p.right = Vec3.Lerp(Hand(0.09f, -0.24f, 0.15f), Hand(0.28f, -0.06f, 0.55f), fallen); break;
                }
                case Creature.Spore:
                {   // it bursts, and there is nothing left to hold it up
                    float open = Ease(t, 0, 0.22f) * (1 - Ease(t, 0.35f, 0.8f)); fallen = Ease(t, 0.45f, 1.5f); writhe = open; p.head = given.head.WithY(drop * (1 - Ease(t, 0, 0.3f)) + Mathx.Lerp(high + 0.08f * open, low, fallen)) + fw * (0.15f * fallen); p.headRot = yaw * Quat.Euler(-0.6f * open + 0.75f * fallen, 0, 0.35f * fallen); p.left = Hand(-0.30f - 0.35f * open, -0.35f + 0.5f * open + 0.25f * fallen, 0.10f); p.right = Hand(0.30f + 0.35f * open, -0.35f + 0.5f * open + 0.25f * fallen, 0.05f); break;
                }
                default: { fallen = Ease(t, 0, 0.8f); p.head = given.head.WithY(drop * (1 - Ease(t, 0, 0.3f)) + Mathx.Lerp(high, low, fallen)) + fw * (0.2f * fallen); p.headRot = yaw * Quat.Euler(0.3f, 0, 0.9f * fallen); p.left = Hand(-0.4f, -0.05f, 0.25f); p.right = Hand(0.35f, -0.05f, 0.35f); break; }
            }
            if (reach != null)
            {   // it falls where there is room to fall, and every hand comes to rest on what is under it
                p.head = reach(given.head, p.head, 0.15f * big); for (int s = 0; s < 2; s++) { Vec3 q = reach(p.head, p.Hand(s), 0.05f); if (floor != null && fallen > 0.6f) { float under = floor(q + Vec3.Up * 0.1f, 1.2f); if (!float.IsNaN(under)) q.y = Mathx.Lerp(q.y, under + 0.05f * big, (fallen - 0.6f) * 2.5f); } if (s == 0) p.left = q; else p.right = q; }
            }
            else { p.left.y = Math.Max(p.left.y, ground + 0.05f * big); p.right.y = Math.Max(p.right.y, ground + 0.05f * big); }
            p.leftRot = yaw * Quat.Euler(0.5f, 0.3f, 0.4f); p.rightRot = yaw * Quat.Euler(0.5f, -0.3f, -0.4f); if (fallen > 0.97f && !done) { done = true; thud = t < 6; } if (fallen < 0.5f) done = false; return p;
        }
        bool done;

        /// <summary>The trunk gives way in the direction it was hit.</summary>
        Quat Reeling(in BodyLook look) { if (look.dies) return Quat.Identity; float k = Math.Max(look.flinch * 0.35f, look.act == Act.Stunned ? 0.42f * Mathx.Clamp01(1.2f - look.actTime) : 0); if (k < 0.01f || look.push.SqrLength < 0.01f) return Quat.Identity; return Quat.AxisAngle(Vec3.Cross(Vec3.Up, look.push).Normalized, k * (kind == Creature.Brute ? 0.6f : 1)); }

        /// <summary>What was cut off is drawn as nothing: the skin closes over the end of the upper arm.</summary>
        void Missing(in BodyLook look)
        {
            for (int s = 0; s < 2; s++)
            {
                bool lost = (look.maim & (s == 0 ? Maim.LostLeft : Maim.LostRight)) != 0; if (!lost) { if (gone[s]) { gone[s] = false; for (int k = 0; k < 8; k++) scale[finger[s, k]] = Vec3.One; scale[hand[s]] = Vec3.One; } continue; }
                gone[s] = true; Vec3 end = place[fore[s]]; Vec3 no = new Vec3(0.02f, 0.02f, 0.02f); scale[fore[s]] = new Vec3(0.12f, 0.55f, 0.55f); place[hand[s]] = end + turn[fore[s]] * new Vec3((s == 0 ? -1 : 1) * 0.05f, 0, 0); scale[hand[s]] = no; for (int k = 0; k < 8; k++) { place[finger[s, k]] = place[hand[s]]; scale[finger[s, k]] = no; }
            }
        }
        readonly bool[] gone = new bool[2];

        /// <summary>A place on the skin as it was before the body moved: this is how a wound stays where it was made.</summary>
        public Vec3 ToRest(Vec3 at, HitZone zone)
        {
            int best = chest; float near = 1e9f; void Try(int i) { if (i < 0) return; float d = Vec3.SqrDistance(place[i], at); if (d < near) { near = d; best = i; } } switch (zone) { case HitZone.Head: Try(head); break; case HitZone.ArmLeft: Try(arm[0]); Try(fore[0]); break; case HitZone.ArmRight: Try(arm[1]); Try(fore[1]); break; case HitZone.Legs: Try(thigh[0]); Try(thigh[1]); Try(shin[0]); Try(shin[1]); break; default: Try(chest); Try(spine); Try(pelvis); break; }
            Vec3 l = turn[best].Inverse * (at - place[best]); l = new Vec3(l.x / Math.Max(0.2f, scale[best].x), l.y / Math.Max(0.2f, scale[best].y), l.z / Math.Max(0.2f, scale[best].z)); return Rest(best) + l.ClampLength(kind == Creature.Origin ? 2 : 0.34f);
        }
        /// <summary>Where a certain kind of damage always shows, so that somebody who comes later sees it too.</summary>
        public Vec3 RestOf(Maim m) => m switch { Maim.HurtHead => Rest(head) + new Vec3(0.05f, 0.05f, 0.05f), Maim.HurtLeft => (Rest(fore[0]) + Rest(arm[0])) * 0.5f, Maim.HurtRight => (Rest(fore[1]) + Rest(arm[1])) * 0.5f, Maim.LostLeft => Rest(fore[0]), Maim.LostRight => Rest(fore[1]), Maim.HurtLegs => (Rest(thigh[1]) + Rest(shin[1])) * 0.5f, Maim.Torn => Rest(chest) + new Vec3(-0.10f, -0.03f, 0.10f), _ => (Rest(chest) + Rest(pelvis)) * 0.5f + new Vec3(0.09f, 0, 0.06f) };
    }
}
