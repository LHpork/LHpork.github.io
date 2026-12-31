using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// What stands around in the facility and how it feels to bump into it: a handful of boxes per thing, in its own space (z forward, origin on the floor).
    /// The art tools model each type inside exactly these shapes.
    /// </summary>
    public static class PropLibrary
    {
        public struct Part { public Vec3 center, half; public SurfaceType surface; public ColliderFlags flags; public float yaw; }

        static readonly Dictionary<string, Part[]> types = new Dictionary<string, Part[]>();
        static Part B(float x, float y, float z, float w, float h, float d, SurfaceType s = SurfaceType.Metal, ColliderFlags f = 0, float yaw = 0)
            => new Part { center = new Vec3(x, y, z), half = new Vec3(w / 2, h / 2, d / 2), surface = s, flags = f, yaw = yaw };
        const ColliderFlags Hold = ColliderFlags.Climbable, Clear = ColliderFlags.SeeThrough, Small = ColliderFlags.Minor;
        const SurfaceType Metal = SurfaceType.Metal, Plastic = SurfaceType.Plastic, Wood = SurfaceType.Wood, Glass = SurfaceType.Glass, Fabric = SurfaceType.Fabric, Organic = SurfaceType.Organic, Rubber = SurfaceType.Rubber, Concrete = SurfaceType.Concrete, Grating = SurfaceType.Grating;

        static PropLibrary()
        {
            types["desk"] = new[] { B(0, 0.735f, 0, 1.6f, 0.05f, 0.75f, Wood), B(-0.72f, 0.355f, 0, 0.1f, 0.71f, 0.7f), B(0.55f, 0.355f, 0, 0.44f, 0.71f, 0.7f) };
            types["console"] = new[] { B(0, 0.45f, 0, 1.6f, 0.9f, 0.7f), B(0, 1.02f, -0.2f, 1.6f, 0.3f, 0.3f) };
            types["kiosk"] = new[] { B(0, 0.27f, -0.02f, 1.6f, 0.54f, 0.46f), B(0, 1.03f, -0.02f, 1.66f, 0.98f, 0.2f) };
            types["labbench"] = new[] { B(0, 0.87f, 0, 2.4f, 0.06f, 0.8f, Plastic), B(-0.85f, 0.42f, 0, 0.6f, 0.84f, 0.7f), B(0.85f, 0.42f, 0, 0.6f, 0.84f, 0.7f) };
            types["labisland"] = new[] { B(0, 0.87f, 0, 3f, 0.06f, 1.4f, Plastic), B(0, 0.42f, 0, 2.7f, 0.84f, 1.1f), B(0, 1.25f, 0, 2.6f, 0.05f, 0.35f, Metal, Hold), B(-1.25f, 1.05f, 0, 0.05f, 0.36f, 0.3f), B(1.25f, 1.05f, 0, 0.05f, 0.36f, 0.3f) };
            types["shelf"] = new[] { B(0, 0.12f, 0, 1.8f, 0.05f, 0.5f, Metal, Hold), B(0, 0.72f, 0, 1.8f, 0.05f, 0.5f, Metal, Hold), B(0, 1.32f, 0, 1.8f, 0.05f, 0.5f, Metal, Hold), B(0, 1.92f, 0, 1.8f, 0.05f, 0.5f, Metal, Hold), B(-0.88f, 1f, 0, 0.05f, 2f, 0.5f, Metal, Hold), B(0.88f, 1f, 0, 0.05f, 2f, 0.5f, Metal, Hold) };
            types["lockers"] = new[] { B(0, 0.95f, 0, 1.8f, 1.9f, 0.5f) };
            types["crate"] = new[] { B(0, 0.4f, 0, 0.8f, 0.8f, 0.8f, Plastic) };
            types["cratebig"] = new[] { B(0, 0.6f, 0, 1.6f, 1.2f, 1.2f, Metal, Hold) };
            types["cratestack"] = new[] { B(0, 0.4f, 0, 0.8f, 0.8f, 0.8f, Plastic), B(0.06f, 1.1f, 0.02f, 0.6f, 0.6f, 0.6f, Plastic), B(0.86f, 0.4f, 0.1f, 0.8f, 0.8f, 0.8f, Plastic) };
            types["barrel"] = new[] { B(0, 0.45f, 0, 0.52f, 0.9f, 0.52f) };
            types["barrels"] = new[] { B(-0.32f, 0.45f, 0, 0.52f, 0.9f, 0.52f), B(0.3f, 0.45f, 0.1f, 0.52f, 0.9f, 0.52f), B(0, 0.45f, -0.5f, 0.52f, 0.9f, 0.52f) };
            types["gurney"] = new[] { B(0, 0.78f, 0, 0.75f, 0.16f, 2f, Fabric), B(0, 0.35f, 0, 0.5f, 0.06f, 1.5f), B(0, 0.55f, 0.75f, 0.08f, 0.5f, 0.08f), B(0, 0.55f, -0.75f, 0.08f, 0.5f, 0.08f) };
            types["cart"] = new[] { B(0, 0.82f, 0, 0.9f, 0.05f, 0.5f), B(0, 0.25f, 0, 0.9f, 0.05f, 0.5f), B(-0.42f, 0.5f, 0, 0.05f, 0.8f, 0.45f), B(0.42f, 0.5f, 0, 0.05f, 0.8f, 0.45f) };
            types["cartdown"] = new[] { B(0, 0.25f, 0, 0.9f, 0.5f, 0.8f) };
            types["chair"] = new[] { B(0, 0.46f, 0, 0.46f, 0.08f, 0.46f, Fabric), B(0, 0.78f, -0.2f, 0.42f, 0.5f, 0.06f, Fabric), B(0, 0.22f, 0, 0.1f, 0.42f, 0.1f, Metal, Small) };
            types["bench"] = new[] { B(0, 0.43f, 0, 1.8f, 0.07f, 0.42f, Wood), B(-0.7f, 0.2f, 0, 0.08f, 0.4f, 0.36f), B(0.7f, 0.2f, 0, 0.08f, 0.4f, 0.36f) };
            types["rack"] = new[] { B(0, 1.05f, 0, 0.8f, 2.1f, 0.9f) };
            types["tank"] = new[] { B(0, 0.25f, 0, 1.3f, 0.5f, 1.3f), B(0, 1.45f, 0, 1.05f, 1.9f, 1.05f, Glass, Clear), B(0, 2.6f, 0, 1.3f, 0.4f, 1.3f) };
            types["tankbroken"] = new[] { B(0, 0.25f, 0, 1.3f, 0.5f, 1.3f), B(0, 2.6f, 0, 1.3f, 0.4f, 1.3f), B(-0.5f, 1.45f, 0, 0.08f, 1.9f, 0.6f, Glass, Clear) };
            types["specimenrack"] = new[] { B(0, 0.2f, 0, 1.6f, 0.4f, 0.6f), B(0, 1.05f, -0.22f, 1.6f, 1.3f, 0.16f), B(0, 1.8f, 0, 1.6f, 0.2f, 0.6f) };
            types["generator"] = new[] { B(0, 0.65f, 0, 2.4f, 1.3f, 1.1f), B(-0.6f, 1.45f, 0, 0.9f, 0.3f, 0.8f), B(0.85f, 1.55f, 0, 0.22f, 0.5f, 0.22f) };
            types["turbine"] = new[] { B(0, 0.35f, 0, 5f, 0.7f, 2.6f, Concrete), B(0, 1.6f, 0, 4.4f, 1.9f, 1.9f, Metal), B(-1.2f, 2.65f, 0, 0.7f, 0.5f, 0.7f, Metal, Hold), B(1.2f, 2.65f, 0, 0.7f, 0.5f, 0.7f, Metal, Hold) };
            types["container"] = new[] { B(0, 1.3f, 0, 2.44f, 2.6f, 6f) };
            types["containeropen"] = new[] { B(0, 0.08f, 0, 2.44f, 0.16f, 6f, Wood), B(0, 2.54f, 0, 2.44f, 0.12f, 6f), B(-1.18f, 1.3f, 0, 0.08f, 2.6f, 6f), B(1.18f, 1.3f, 0, 0.08f, 2.6f, 6f) };
            types["hauler"] = new[] { B(0, 0.75f, -0.8f, 2.3f, 0.5f, 4.6f), B(0, 1.35f, 2.2f, 2.3f, 1.7f, 1.5f), B(-1f, 0.45f, 2f, 0.35f, 0.9f, 0.9f, Rubber), B(1f, 0.45f, 2f, 0.35f, 0.9f, 0.9f, Rubber), B(-1f, 0.45f, -2f, 0.35f, 0.9f, 1.8f, Rubber), B(1f, 0.45f, -2f, 0.35f, 0.9f, 1.8f, Rubber) };
            types["forklift"] = new[] { B(0, 0.7f, -0.3f, 1.2f, 1f, 1.8f), B(0, 2f, -0.4f, 1.1f, 0.08f, 1.2f, Metal, Hold), B(-0.5f, 1.55f, 0.15f, 0.07f, 0.9f, 0.07f, Metal, Hold), B(0.5f, 1.55f, 0.15f, 0.07f, 0.9f, 0.07f, Metal, Hold), B(0, 1.3f, 0.78f, 0.9f, 2.4f, 0.16f, Metal, Hold), B(0, 0.12f, 1.35f, 0.9f, 0.08f, 1f) };
            types["pillar"] = new[] { B(0, 1.8f, 0, 0.7f, 3.6f, 0.7f, Concrete) };
            types["turnstile"] = new[] { B(-0.45f, 0.5f, 0, 0.24f, 1f, 1.2f), B(0.45f, 0.5f, 0, 0.24f, 1f, 1.2f) };
            types["scanner"] = new[] { B(-0.6f, 1.1f, 0, 0.3f, 2.2f, 0.9f), B(0.6f, 1.1f, 0, 0.3f, 2.2f, 0.9f), B(0, 2.3f, 0, 1.5f, 0.25f, 0.9f, Metal, Hold) };
            types["reception"] = new[] { B(0, 0.55f, 0, 5f, 1.1f, 0.6f, Wood), B(-2.7f, 0.55f, -0.8f, 0.6f, 1.1f, 2.2f, Wood), B(2.7f, 0.55f, -0.8f, 0.6f, 1.1f, 2.2f, Wood) };
            types["barricade"] = new[] { B(0, 0.5f, 0, 2f, 1f, 0.35f, Metal), B(0, 1.12f, 0, 1.6f, 0.2f, 0.2f, Wood) };
            types["growth"] = new[] { B(0, 0.4f, 0, 1.5f, 0.8f, 1.5f, Organic, Hold), B(0.3f, 0.95f, 0.1f, 0.8f, 0.5f, 0.8f, Organic, Hold) };
            types["growthwall"] = new[] { B(0, 1.4f, 0.12f, 2.4f, 2.8f, 0.24f, Organic, Hold) };
            types["vine"] = new[] { B(0, 1.8f, 0.09f, 0.6f, 3.6f, 0.18f, Organic, Hold) };
            types["pod"] = new[] { B(0, 0.6f, 0, 0.9f, 1.2f, 0.9f, Organic, Hold) };
            types["monitors"] = new[] { B(0, 1.6f, 0.08f, 3f, 1.6f, 0.16f, Plastic) };
            types["fridge"] = new[] { B(0, 1f, 0, 1.4f, 2f, 0.75f) };
            types["hood"] = new[] { B(0, 0.45f, 0, 1.8f, 0.9f, 0.85f), B(-0.86f, 1.55f, 0, 0.08f, 1.3f, 0.85f), B(0.86f, 1.55f, 0, 0.08f, 1.3f, 0.85f), B(0, 2.3f, 0, 1.8f, 0.24f, 0.85f), B(0, 1.55f, -0.4f, 1.8f, 1.3f, 0.06f) };
            types["scope"] = new[] { B(0, 0.5f, 0, 1f, 1f, 2.2f, Plastic), B(0, 1.3f, -0.6f, 1.7f, 1.7f, 0.9f, Plastic) };   // an imaging machine
            types["synthesizer"] = new[] { B(0, 0.5f, 0, 2.6f, 1f, 0.9f), B(0, 1.65f, -0.2f, 2.6f, 1.3f, 0.5f) };
            types["vault"] = new[] { B(0, 0.55f, 0, 2.2f, 1.1f, 0.7f), B(0, 1.75f, -0.2f, 2.2f, 1.3f, 0.3f) };
            types["repairbay"] = new[] { B(0, 0.6f, 0, 3f, 1.2f, 1f), B(-1.2f, 1.7f, -0.15f, 0.5f, 1f, 0.6f), B(1.2f, 1.9f, -0.15f, 0.4f, 1.4f, 0.4f) };
            types["pumpset"] = new[] { B(0, 0.4f, 0, 1.8f, 0.8f, 1.1f), B(-0.4f, 1.05f, 0, 0.7f, 0.5f, 0.7f) };
            types["fusebox"] = new[] { B(0, 1.35f, 0.1f, 0.8f, 1.1f, 0.2f) };
            types["bed"] = new[] { B(0, 0.3f, 0, 0.9f, 0.36f, 2f, Fabric), B(0, 0.55f, -0.95f, 0.9f, 0.5f, 0.08f) };
            types["sink"] = new[] { B(0, 0.8f, 0, 0.6f, 0.2f, 0.45f, Plastic) };
            types["bin"] = new[] { B(0, 0.35f, 0, 0.45f, 0.7f, 0.45f, Plastic) };
            types["vending"] = new[] { B(0, 0.95f, 0, 1f, 1.9f, 0.8f) };
            types["sofa"] = new[] { B(0, 0.24f, 0, 2f, 0.44f, 0.85f, Fabric), B(0, 0.62f, -0.34f, 2f, 0.5f, 0.2f, Fabric) };
            types["planter"] = new[] { B(0, 0.3f, 0, 1.4f, 0.6f, 0.6f, Concrete) };
            types["rubble"] = new[] { B(0, 0.22f, 0, 1.6f, 0.44f, 1.3f, Concrete), B(0.2f, 0.6f, 0.1f, 0.8f, 0.4f, 0.7f, Concrete) };
            types["bigtank"] = new[] { B(0, 0.35f, 0, 3.4f, 0.7f, 1.42f), B(0, 0.35f, 0, 3.4f, 0.7f, 1.42f, Metal, 0, 45), B(0, 0.35f, 0, 3.4f, 0.7f, 1.42f, Metal, 0, 90), B(0, 0.35f, 0, 3.4f, 0.7f, 1.42f, Metal, 0, 135), B(0, 3f, 0, 2.4f, 4.6f, 1f, Glass, Clear), B(0, 3f, 0, 2.4f, 4.6f, 1f, Glass, Clear, 45), B(0, 3f, 0, 2.4f, 4.6f, 1f, Glass, Clear, 90), B(0, 3f, 0, 2.4f, 4.6f, 1f, Glass, Clear, 135), B(0, 5.7f, 0, 3.2f, 0.8f, 1.34f, Metal, Hold), B(0, 5.7f, 0, 3.2f, 0.8f, 1.34f, Metal, Hold, 45), B(0, 5.7f, 0, 3.2f, 0.8f, 1.34f, Metal, Hold, 90), B(0, 5.7f, 0, 3.2f, 0.8f, 1.34f, Metal, Hold, 135) };
            types["dish"] = new[] { B(0, 0.5f, 0, 1.4f, 1f, 1.4f), B(0, 1.9f, 0, 0.36f, 1.8f, 0.36f, Metal, Hold), B(0, 3.5f, 0.1f, 2.6f, 2.4f, 0.5f, Metal, Hold) };
            types["table"] = new[] { B(0, 0.73f, 0, 2.4f, 0.06f, 0.9f, Wood), B(-0.95f, 0.35f, 0, 0.1f, 0.7f, 0.7f), B(0.95f, 0.35f, 0, 0.1f, 0.7f, 0.7f) };
            types["bunk"] = new[] { B(0, 0.35f, 0, 0.95f, 0.22f, 2f, Fabric), B(0, 1.5f, 0, 0.95f, 0.22f, 2f, Fabric, Hold), B(-0.44f, 0.95f, -0.97f, 0.07f, 1.9f, 0.07f, Metal, Hold), B(0.44f, 0.95f, -0.97f, 0.07f, 1.9f, 0.07f, Metal, Hold), B(-0.44f, 0.95f, 0.97f, 0.07f, 1.9f, 0.07f, Metal, Hold), B(0.44f, 0.95f, 0.97f, 0.07f, 1.9f, 0.07f, Metal, Hold) };
            types["suitcases"] = new[] { B(0, 0.3f, 0, 1.5f, 0.6f, 0.5f, Fabric), B(0.2f, 0.7f, 0, 0.8f, 0.2f, 0.45f, Fabric) };
            types["washer"] = new[] { B(0, 0.48f, 0, 0.75f, 0.96f, 0.7f) };
            types["stem"] = new[] { B(0, 1.8f, 0, 0.44f, 3.6f, 0.44f, Organic, Hold), B(0, 3.5f, 0, 1.7f, 0.3f, 1.7f, Organic, Hold), B(0, 0.15f, 0, 1.1f, 0.3f, 1.1f, Organic, Hold) };
            types["root"] = new[] { B(0, 0.18f, 0, 0.7f, 0.36f, 4f, Organic, Hold) };
            types["vat"] = new[] { B(0, 0.3f, 0, 3f, 0.6f, 3f), B(0, 2.6f, 0, 2.3f, 4f, 2.3f, Glass, Clear), B(0, 4.9f, 0, 3f, 0.6f, 3f) };
            types["seat"] = new[] { B(0, 0.45f, 0, 0.6f, 0.1f, 0.6f, Fabric), B(0, 0.9f, -0.27f, 0.6f, 0.9f, 0.08f, Fabric), B(0, 0.22f, 0, 0.5f, 0.44f, 0.5f) };
            types["hoop"] = new[] { B(0, 3.0f, -0.3f, 1.4f, 1.0f, 0.06f, Plastic), B(0, 1.7f, -0.6f, 0.16f, 3.4f, 0.16f, Metal, Hold), B(0, 0.1f, -0.6f, 0.9f, 0.2f, 0.8f), B(0, 2.62f, 0, 0.5f, 0.04f, 0.5f, Metal, Clear | Small) };
            types["hatchrim"] = new Part[0];
            types["extinguisher"] = new Part[0];
            types["sign"] = new Part[0];
            types["screen"] = new Part[0];
        }

        public static bool Has(string type) => types.ContainsKey(type);
        public static Part[] Parts(string type) => types[type];
        public static IEnumerable<string> Types => types.Keys;
    }
}
