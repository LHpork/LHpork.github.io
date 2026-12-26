using System;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
    /// <summary>A pair of arms for tests: plays the hand movements a person would make, at any frame rate.</summary>
    public sealed class HandScript
    {
        public readonly CollisionWorld world;
        public readonly ArmLocomotion body;
        public TrackedInput input;
        public float dt = 1f / 72;
        public float time;
        public float highest = -99, fastest, longestStep;
        /// <summary>Runs after every frame.</summary>
        public Action<HandScript> watch;

        public static readonly Vec3 Head = new Vec3(0, 1.6f, 0);

        public HandScript(CollisionWorld world, Vec3 headAt, float yaw = 0)
        {
            this.world = world; body = new ArmLocomotion(world);
            input.head = Head; input.headRot = Quat.Identity; input.leftRot = input.rightRot = Quat.Identity;
            input.left = Head + new Vec3(-0.25f, -0.3f, 0.2f); input.right = Head + new Vec3(0.25f, -0.3f, 0.2f);
            body.Update(dt, input); body.Teleport(headAt, yaw);
        }

        /// <summary>A plain level floor, 200 m across, with its top at y = 0.</summary>
        public static CollisionWorld Floor(SurfaceType s = SurfaceType.Concrete)
        {
            var w = new CollisionWorld();
            w.AddBox(new Vec3(0, -0.5f, 0), new Vec3(100, 0.5f, 100), Quat.Identity, s);
            return w;
        }

        public void Frame()
        {
            Vec3 before = body.head;
            body.Update(dt, input); time += dt; body.events.Clear();
            highest = Math.Max(highest, body.head.y); fastest = Math.Max(fastest, body.velocity.FlatLength);
            longestStep = Math.Max(longestStep, Vec3.Distance(before, body.head));
            watch?.Invoke(this);
        }

        public void Wait(float seconds) { for (float t = 0; t < seconds - 1e-4f; t += dt) Frame(); }

        /// <summary>Moves both hands (offsets from the head) in a straight line over so many seconds.</summary>
        public void Move(Vec3 left, Vec3 right, float seconds)
        {
            Vec3 l0 = input.left, r0 = input.right, l1 = input.head + left, r1 = input.head + right;
            int n = Math.Max(1, (int)Math.Round(seconds / dt));
            for (int i = 1; i <= n; i++) { float t = (float)i / n; input.left = Vec3.Lerp(l0, l1, t); input.right = Vec3.Lerp(r0, r1, t); Frame(); }
        }

        /// <summary>Runs forward: one hand reaches ahead and pulls the ground back while the other swings through the air.</summary>
        public void Run(float seconds, float stroke = 0.16f, float reach = 0.55f, float down = -0.72f)
        {
            float end = time + seconds; int k = 0;
            while (time < end)
            {
                Vec3 ahead = new Vec3(0, down, reach), back = new Vec3(0, down, -reach), lift = new Vec3(0, -0.35f, 0);
                Vec3 side = new Vec3(0.18f, 0, 0);
                // the striking hand pulls back, the other one swings forward above the ground
                int n = Math.Max(2, (int)Math.Round(stroke / dt)); bool left = (k++ & 1) == 0;
                for (int i = 0; i < n; i++)
                {
                    float t = (i + 1f) / n; Vec3 pull = Vec3.Lerp(ahead, back, t), swing = Vec3.Lerp(back, ahead, t); swing.y = Mathx.Lerp(down, -0.3f, Mathx.Sin(t * Mathx.Pi));
                    if (i == n - 1) swing = ahead + Vec3.Up * 0.12f;
                    input.left = input.head + (left ? pull : swing) - side; input.right = input.head + (left ? swing : pull) + side; Frame();
                }
            }
        }

        /// <summary>Both hands down onto the floor and a hard push.</summary>
        public void Jump(float seconds = 0.12f, float forward = 0)
        {
            Move(new Vec3(-0.25f, -0.45f, 0.1f + forward), new Vec3(0.25f, -0.45f, 0.1f + forward), 0.15f);
            Move(new Vec3(-0.25f, -1.05f, 0.1f - forward), new Vec3(0.25f, -1.05f, 0.1f - forward), seconds);
            Move(new Vec3(-0.25f, -0.3f, 0.2f), new Vec3(0.25f, -0.3f, 0.2f), 0.1f);
        }
    }
}
