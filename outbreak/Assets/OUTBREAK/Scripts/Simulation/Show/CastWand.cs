using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>Everybody's wand: it swings at the belt while its owner moves, comes up into the hand in a turn, and glows with what it gathers.</summary>
    public sealed partial class Cast
    {
        struct Wand { public float held, glow, age; public int hand; public Vec3 at, v, swing, swingV; public bool known; }
        readonly Wand[] wands = new Wand[MatchState.Players]; static readonly string[] wandMesh = { "Wand1", "Wand2", "Wand3", "Wand4", "Wand5", "Wand6", "Wand7", "Wand8" };
        /// <summary>The colour of a rank, as light. The screens use the same ones.</summary>
        public static readonly uint[] RankInk = { 0xFF9FC7E8, 0xFF6FD0FF, 0xFF5CE0C0, 0xFF8CA0FF, 0xFFC08CFF, 0xFFFF9EDC, 0xFFFFC46A, 0xFFFFF0B8 }; public static Vec3 RankLight(int mage) => ThingShow.Rgb(RankInk[(int)ArtInfo.RankOf(mage)]);
        public bool magic; public static readonly Quat InHand_ = Quat.AxisAngle(Vec3.Right, 1.4826f);
        /// <summary>How far out of the belt a wand is, 0..1, for what else hangs on it.</summary>
        public float WandOut(int i) => wands[i].held;

        void Wands(MatchWorld w, MatchState s, int me, in Pose mine, Func<int, bool> seen, List<Part> into, PlayerBody body, float dt)
        {
            for (int i = 0; i < MatchState.Players; i++)
            {
                Actor a = s.actors[i]; ref Wand k = ref wands[i]; if (!a.used || !a.InPlay || !a.Survivor || !magic) { k.known = false; continue; }
                Pose p = i == me ? mine : a.pose; if (a.wand > 0) k.hand = a.wand - 1; else if (!k.known) k.hand = i == me && body != null ? body.Main : 1;
                float yaw = p.headRot.Yaw; Quat turn = Quat.FromYaw(yaw); Vec3 belt = PlayerBody.SheathOf(p, k.hand);
                if (!k.known || Vec3.Distance(belt, k.at) > 1.5f) { k.known = true; k.at = belt; k.v = k.swing = k.swingV = Vec3.Zero; k.held = a.wand > 0 ? 1 : 0; }
                if (dt > 1e-4f)
                {   // a weight on a short strap
                    Vec3 v = (belt - k.at) / dt, pull = v - k.v; if (pull.Length > 6) pull *= 6 / pull.Length; k.v = v; k.at = belt; float left = dt; while (left > 1e-5f) { float h = Math.Min(left, 1 / 90f); k.swingV += (k.swing * -70 - k.swingV * 5.5f) * h; k.swing += k.swingV * h; left -= h; } k.swingV -= pull * 0.55f; float far = k.swing.Length; if (far > 0.8f) k.swing *= 0.8f / far;
                    k.held = Mathx.MoveTowards(k.held, a.wand > 0 ? 1 : 0, dt / 0.26f); k.glow += ((a.weaving != 0 ? 1 : 0) - k.glow) * Math.Min(1, dt * (a.weaving != 0 ? 6 : 3)); k.age += dt;
                }
                Room r = w.level.RoomAt(p.head); if (r != null && !seen(r.id) || i != me && Vec3.Distance(p.head, mine.head) > 24) continue;
                Vec3 sway = turn.Inverse * k.swing; Quat hang = turn * Quat.AxisAngle(Vec3.Forward, Mathx.Clamp(sway.x, -0.7f, 0.7f) + (k.hand == 1 ? 0.10f : -0.10f)) * Quat.AxisAngle(Vec3.Right, 2.86f - Mathx.Clamp(sway.z, -0.5f, 0.5f));
                float rank = (int)ArtInfo.RankOf(a.mage) / 7f; into.Add(new Part("WandLoop", belt, hang)); Vec3 tint = a.weaving != 0 ? ThingShow.Rgb(ArtInfo.Of(a.weaving - 1).first) : RankLight(a.mage), lamp = tint * (0.10f + 0.16f * rank + (0.10f + 0.30f * rank) * k.held * (0.85f + 0.15f * Mathx.Sin(k.age * 2.3f + i)) + k.glow * (1.1f + 0.9f * rank));
                Vec3 at = belt; Quat q = hang; if (k.held > 0)
                {   // out of the strap, round in an arc, and into the hand
                    Quat hr = i == me && body != null ? body.Drawn_(k.hand) : p.HandRot(k.hand); Vec3 hand = p.Hand(k.hand); Quat tq = hr * InHand_; float e = k.held * k.held * (3 - 2 * k.held); q = Quat.Slerp(hang, tq, e); at = Vec3.Lerp(belt, hand, e) + (turn * Vec3.Forward) * (0.10f * Mathx.Sin(e * Mathx.Pi)); if (e > 0.98f) at = Clear(w, hand, at, tq, new Vec3(0, 0.341f, 0));
                }
                into.Add(new Part(wandMesh[Math.Min((int)a.wandLook, 7)], at, q, lamp));
            }
        }
    }
}
