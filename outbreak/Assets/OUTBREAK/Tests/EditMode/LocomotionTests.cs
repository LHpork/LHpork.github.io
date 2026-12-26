using System;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
    public class LocomotionTests
    {
        static HandScript OnFloor(SurfaceType s = SurfaceType.Concrete, float hz = 72)
        {
            var h = new HandScript(HandScript.Floor(s), new Vec3(0, 0.75f, 0)) { dt = 1f / hz }; h.Wait(0.5f); return h;
        }

        [Test] public void Rests_on_the_floor_without_jitter()
        {
            HandScript h = OnFloor(); float y = h.body.head.y; Assert.AreEqual(0.67f, y, 0.01f); Assert.IsTrue(h.body.Grounded);
            float lo = y, hi = y; h.watch = s => { lo = Math.Min(lo, s.body.head.y); hi = Math.Max(hi, s.body.head.y); };
            h.Wait(3); Assert.Less(hi - lo, 0.002f); Assert.Less(h.body.head.Flat.Length, 0.01f);
        }

        [Test] public void Running_with_the_hands_moves_forward_fast()
        {
            HandScript h = OnFloor(); h.Run(3);
            Assert.Greater(h.body.head.z, 10, "should have covered ground"); Assert.Less(Math.Abs(h.body.head.x), 1.5f, "should run straight");
            Assert.Greater(h.fastest, 5); Assert.Less(h.fastest, h.body.tuning.flowSpeed + 0.01f);
        }

        [Test] public void A_steady_rhythm_makes_a_runner_faster()
        {
            HandScript h = OnFloor(); h.Run(0.9f, 0.13f, 0.6f); float early = h.fastest; h.Run(3, 0.13f, 0.6f);
            Assert.Greater(h.body.Flow, 0.5f); Assert.Greater(h.fastest, early + 0.3f);
            h.Wait(3); Assert.Less(h.body.Flow, 0.05f, "it fades when one stops");
        }

        [Test] public void Speed_is_the_same_at_every_frame_rate()
        {
            float Dist(float hz) { HandScript h = OnFloor(SurfaceType.Concrete, hz); h.Run(3, 1f / 6); return h.body.head.z; }
            float a = Dist(72), b = Dist(90), c = Dist(120), d = Dist(60);
            foreach (float v in new[] { b, c, d }) Assert.AreEqual(a, v, a * 0.12f, $"72: {a}, 90: {b}, 120: {c}, 60: {d}");
        }

        [Test] public void Pushing_down_jumps()
        {
            HandScript h = OnFloor(); float floor = h.body.head.y; h.highest = floor; h.Jump(); h.Wait(1);
            Assert.Greater(h.highest - floor, 1.1f); Assert.Less(h.highest - floor, 2.6f);
        }

        [Test] public void A_run_up_makes_the_jump_longer()
        {
            float Leap(bool run)
            {
                HandScript h = OnFloor(); if (run) h.Run(1.6f, 0.13f, 0.6f);
                float z = h.body.head.z; h.Jump(0.1f, run ? 0.45f : 0.12f); h.Wait(0.9f); return h.body.head.z - z;
            }
            Assert.Greater(Leap(true), Leap(false) + 1);
        }

        [Test] public void Flailing_never_beats_the_speed_limit()
        {
            HandScript h = OnFloor(); var rng = new Rng(5); float top = 0;
            for (int i = 0; i < 6000; i++)
            {
                h.input.left = h.input.head + rng.InsideUnitSphere() * 1.1f; h.input.right = h.input.head + rng.InsideUnitSphere() * 1.1f; h.Frame();
                top = Math.Max(top, h.body.velocity.Length); Assert.IsTrue(h.body.head.IsFinite); Assert.Greater(h.body.head.y, 0.15f);
            }
            Assert.Less(top, 12);
        }

        [Test] public void Slippery_floors_give_less_grip()
        {
            float Dist(SurfaceType s) { HandScript h = OnFloor(s); h.Run(2); return h.body.head.z; }
            float concrete = Dist(SurfaceType.Concrete), wet = Dist(SurfaceType.WetConcrete), ice = Dist(SurfaceType.Ice);
            Assert.Greater(concrete, wet + 0.3f); Assert.Greater(wet, ice + 1);
        }

        [Test] public void Ice_lets_a_body_slide_far()
        {
            float Slide(SurfaceType s) { HandScript h = OnFloor(s); h.body.velocity = new Vec3(0, 0, 5); h.Wait(2.5f); return h.body.head.z; }
            Assert.Greater(Slide(SurfaceType.Ice), Slide(SurfaceType.Concrete) * 3);
        }

        static CollisionWorld WithWall(ColliderFlags flags, float height = 8)
        {
            CollisionWorld w = HandScript.Floor(); w.AddBox(new Vec3(0, height / 2, 1.0f), new Vec3(4, height / 2, 0.3f), Quat.Identity, SurfaceType.Metal, flags); return w;
        }

        static void Climb(HandScript h, float seconds)
        {
            for (int k = 0; h.time < 999 && seconds > 0; k++)
            {
                bool left = (k & 1) == 0; Vec3 hi = new Vec3(0, 0.35f, 0.75f), lo = new Vec3(0, -0.4f, 0.75f), side = new Vec3(0.2f, 0, 0);
                h.input.leftGrip = left; h.input.rightGrip = !left;
                // The gripping hand pulls down while the free one reaches up again.
                float t0 = h.time; h.Move((left ? lo : hi) - side, (left ? hi : lo) + side, 0.3f);
                h.input.leftGrip = h.input.rightGrip = true; h.Wait(0.05f); seconds -= h.time - t0;
            }
        }

        [Test] public void Climbs_a_climbable_wall_hand_over_hand()
        {
            var h = new HandScript(WithWall(ColliderFlags.Climbable), new Vec3(0, 0.75f, 0.45f)); h.Wait(0.3f);
            h.Move(new Vec3(-0.2f, 0.35f, 0.75f), new Vec3(0.2f, -0.4f, 0.75f), 0.2f); Climb(h, 4);
            Assert.Greater(h.body.head.y, 4);
        }

        [Test] public void Nobody_hangs_on_a_bare_wall_except_the_stalker()
        {
            float Height(BodyProfile p)
            {
                var h = new HandScript(WithWall(0), new Vec3(0, 0.75f, 0.45f)); h.body.body = p; h.Wait(0.3f);
                h.Move(new Vec3(-0.2f, 0.35f, 0.75f), new Vec3(0.2f, -0.4f, 0.75f), 0.2f); Climb(h, 3); h.Wait(1); return h.body.head.y;
            }
            Assert.Greater(Height(BodyProfile.Stalker()), 3); Assert.Less(Height(BodyProfile.Survivor()), 2);
        }

        [Test] public void Catches_a_ledge_and_pulls_up()
        {
            CollisionWorld w = HandScript.Floor(); w.AddBox(new Vec3(0, 0.9f, 2), new Vec3(3, 0.9f, 1.3f), Quat.Identity, SurfaceType.Concrete);
            var h = new HandScript(w, new Vec3(0, 1.55f, 0.45f)); h.input.leftGrip = h.input.rightGrip = false;
            h.input.left = h.input.head + new Vec3(-0.2f, 0.28f, 0.45f); h.input.right = h.input.head + new Vec3(0.2f, 0.28f, 0.45f);
            h.Frame(); h.body.Teleport(new Vec3(0, 1.55f, 0.45f), 0);
            h.input.leftGrip = h.input.rightGrip = true; h.Frame();
            Assert.IsTrue(h.body.Holding, "fingers over the edge"); h.Wait(0.4f); Assert.Greater(h.body.head.y, 1.3f, "it holds");
            h.Move(new Vec3(-0.2f, -0.6f, 0.45f), new Vec3(0.2f, -0.6f, 0.45f), 0.16f); h.input.leftGrip = h.input.rightGrip = false;
            h.Move(new Vec3(-0.2f, -0.9f, 0.1f), new Vec3(0.2f, -0.9f, 0.1f), 0.12f);
            Assert.Greater(h.highest, 2.1f, "and lifts the head above the top");
        }

        [Test] public void Kicks_off_a_wall_go_away_from_it_and_up()
        {
            CollisionWorld w = WithWall(0, 12); var h = new HandScript(w, new Vec3(0, 3, 0.35f)); h.body.velocity = new Vec3(0, 1, 0);
            h.input.left = h.input.head + new Vec3(-0.2f, -0.1f, 0.2f); h.input.right = h.input.head + new Vec3(0.2f, -0.1f, 0.2f); h.Frame();
            h.Move(new Vec3(-0.2f, -0.15f, 0.85f), new Vec3(0.2f, -0.15f, 0.85f), 0.1f);
            Assert.Less(h.body.velocity.z, -3); Assert.Greater(h.body.velocity.y, 0.5f);
        }

        [Test] public void Never_ends_up_inside_a_wall()
        {
            CollisionWorld w = HandScript.Floor(); var rng = new Rng(77);
            for (int i = 0; i < 220; i++) w.AddBox(new Vec3(rng.Range(-9f, 9f), rng.Range(0f, 3f), rng.Range(-9f, 9f)), new Vec3(rng.Range(0.05f, 1f), rng.Range(0.05f, 1f), rng.Range(0.05f, 1f)), Quat.Euler(rng.Range(-1f, 1f), rng.Range(-3f, 3f), rng.Range(-1f, 1f)), SurfaceType.Metal, rng.Chance(0.4f) ? ColliderFlags.Climbable : 0);
            foreach ((float x, float z, float hx, float hz) in new[] { (0f, 10.5f, 11f, 0.5f), (0f, -10.5f, 11f, 0.5f), (10.5f, 0f, 0.5f, 11f), (-10.5f, 0f, 0.5f, 11f) }) w.AddBox(new Vec3(x, 5, z), new Vec3(hx, 5, hz), Quat.Identity, SurfaceType.Concrete);
            w.AddBox(new Vec3(0, 6, 0), new Vec3(12, 0.5f, 12), Quat.Identity, SurfaceType.Concrete);
            Vec3 at = new Vec3(0, 4.8f, 0); var h = new HandScript(w, at); int inside = 0, frames = 0; float jump = 0; Vec3 last = h.body.head;
            for (int i = 0; i < 40000; i++)
            {
                float s = i % 400 < 200 ? 1.1f : 0.8f;
                if (i % 7 == 0) { h.input.left = h.input.head + rng.InsideUnitSphere() * s; h.input.right = h.input.head + rng.InsideUnitSphere() * s; }
                if (i % 23 == 0) { h.input.leftGrip = rng.Chance(0.5f); h.input.rightGrip = rng.Chance(0.5f); }
                h.input.tuck = i % 900 < 300 ? 1 : 0;
                h.Frame(); frames++;
                if (!w.Free(h.body.head, 0.1f)) inside++;
                if (i > 3) jump = Math.Max(jump, Vec3.Distance(last, h.body.head)); last = h.body.head;
                Assert.Less(Math.Abs(last.x), 10.01f); Assert.Less(Math.Abs(last.z), 10.01f); Assert.Greater(last.y, 0.1f);
            }
            Assert.AreEqual(0, inside, "frames with the eyes inside something"); Assert.Less(jump, 0.75f, "no sudden jumps");
        }

        [Test] public void Hands_never_pass_through_walls()
        {
            CollisionWorld w = WithWall(0); var h = new HandScript(w, new Vec3(0, 0.75f, 0.2f)); var rng = new Rng(3);
            for (int i = 0; i < 4000; i++)
            {
                h.input.left = h.input.head + rng.InsideUnitSphere() * 1.2f; h.input.right = h.input.head + rng.InsideUnitSphere() * 1.2f; h.Frame();
                foreach (HandState s in h.body.hands) Assert.IsTrue(w.Free(s.position, 0.03f), "hand in the wall");
            }
        }

        [Test] public void Turning_never_moves_the_head()
        {
            HandScript h = OnFloor(); Vec3 at = h.body.head; h.body.TurnBy(0.7f); Assert.Less(Vec3.Distance(at, h.body.head), 1e-4f);
            h.Frame(); Assert.Less(Vec3.Distance(at, h.body.head), 0.01f);
        }

        [Test] public void Ducking_fits_through_a_low_gap()
        {
            CollisionWorld w = HandScript.Floor(); w.AddBox(new Vec3(0, 1.62f, 2.5f), new Vec3(3, 1, 1.2f), Quat.Identity, SurfaceType.Metal);   // 62 cm high
            float Try(float tuck) { var h = new HandScript(w, new Vec3(0, 0.75f, 0)); h.input.tuck = tuck; h.Wait(0.5f); h.Run(3, 0.16f, 0.5f, tuck > 0 ? -0.42f : -0.72f); return h.body.head.z; }
            Assert.Less(Try(0), 1.4f); Assert.Greater(Try(1), 4);
        }

        [Test] public void Water_floats_and_can_be_swum()
        {
            CollisionWorld w = HandScript.Floor(); w.water.Add(new WaterVolume { min = new Vec3(-50, 0, -50), max = new Vec3(50, 5, 50), level = 3 });
            var h = new HandScript(w, new Vec3(0, 1, 0)); h.Wait(4); Assert.AreEqual(3.1f, h.body.head.y, 0.25f, "nose above water");
            for (int i = 0; i < 6; i++) { h.Move(new Vec3(-0.1f, -0.35f, 0.7f), new Vec3(0.1f, -0.35f, 0.7f), 0.3f); h.Move(new Vec3(-0.6f, -0.45f, -0.1f), new Vec3(0.6f, -0.45f, -0.1f), 0.35f); }
            Assert.Greater(h.body.head.z, 3); Assert.Less(h.fastest, 4);
        }

        [Test] public void A_lift_carries_whoever_stands_on_it()
        {
            CollisionWorld w = HandScript.Floor(); Solid lift = w.Add(new Solid { center = new Vec3(0, 0.1f, 0), half = new Vec3(2, 0.1f, 2), flags = ColliderFlags.Moving, surface = SurfaceType.Metal }, Vec3.Zero, new Vec3(3, 6, 0));
            var h = new HandScript(w, new Vec3(0, 1, 0)); h.Wait(0.5f); float y = h.body.head.y;
            for (int i = 0; i < 144; i++) { w.Move(lift, lift.center + new Vec3(0.01f, 0.02f, 0), Quat.Identity); h.Frame(); }
            Assert.AreEqual(y + 2.88f, h.body.head.y, 0.05f); Assert.AreEqual(1.44f, h.body.head.x, 0.1f);
        }

        [Test] public void Losing_tracking_does_not_throw_the_player()
        {
            HandScript h = OnFloor(); Vec3 at = h.body.head; h.input.head = new Vec3(float.NaN, 0, 0); h.input.left = new Vec3(float.NaN, 0, 0); h.Wait(0.3f); Assert.Less(Vec3.Distance(at, h.body.head), 0.3f);
            h.input.head = new Vec3(3, 1.2f, 2); h.input.left = h.input.right = h.input.head + new Vec3(0, -0.2f, 0.2f); h.Wait(0.3f); Assert.Less(Vec3.Distance(at, h.body.head), 0.6f);
        }

        [Test] public void Downed_players_only_crawl()
        {
            HandScript h = OnFloor(); h.body.body = BodyProfile.Downed(); h.Wait(0.4f); h.Run(3, 0.16f, 0.5f, -0.35f);
            Assert.Greater(h.body.head.z, 0.6f); Assert.Less(h.body.head.z, 6); h.highest = 0; h.Jump(); h.Wait(0.5f); Assert.Less(h.highest, 0.75f);
        }

        [Test] public void Only_big_bodies_are_stopped_at_a_vent()
        {
            CollisionWorld w = HandScript.Floor(); w.AddBox(new Vec3(0, 1, 2), new Vec3(3, 1, 0.1f), Quat.Identity, SurfaceType.Metal, ColliderFlags.BigOnly);
            float Try(BodyProfile p) { var h = new HandScript(w, new Vec3(0, 1, 0)); h.body.body = p; h.Wait(0.3f); h.body.velocity = new Vec3(0, 2, 6); h.input.left.y = h.input.right.y = 1.6f; h.Wait(1); return h.body.head.z; }
            Assert.Greater(Try(BodyProfile.Survivor()), 2.5f); Assert.Less(Try(BodyProfile.Brute()), 2);
        }
    }
}
