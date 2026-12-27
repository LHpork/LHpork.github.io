using System;

namespace Outbreak.Simulation
{
    /// <summary>
    /// The gardens: what became of forty people. A bed that is watered twice a day, a glasshouse whose floor has gone, and roots that go further down
    /// than anybody planned.
    /// </summary>
    static class GardenBlock
    {
        const SurfaceType Concrete = SurfaceType.Concrete, Metal = SurfaceType.Metal, Rubber = SurfaceType.Rubber, Plastic = SurfaceType.Plastic, Grate = SurfaceType.Grating, Organic = SurfaceType.Organic, Wet = SurfaceType.WetConcrete;
        static readonly Vec3 Haze = new Vec3(0.86f, 1f, 0.6f);

        public static LevelDef Build()
        {
            var b = new LevelBuilder("bloom", "BIOLOGICAL GARDENS") { glow = 5.5f }; const Zone A = Zone.Labs, D = Zone.Containment;
            b.Room("LOCK", "GARDEN LOCK", A, RoomStyle.Containment, -3, 3, 0, 6, 0, 3.4f, Grate, Metal, 0.35f);
            b.Room("POT", "POTTING SHED", A, RoomStyle.Industrial, 3.4f, 12, 0, 6, 0, 3.2f, Wet, Concrete, 0.3f);
            b.Room("BED", "BED A", D, RoomStyle.Garden, -13, 13, 6.4f, 25, 0, 7, Wet, Concrete, 0.6f);
            b.Room("PIPES", "IRRIGATION", A, RoomStyle.Industrial, 13.4f, 20, 9, 20, 0, 3.6f, Wet, Concrete, 0.4f);
            b.Room("ROOTS", "ROOTS", D, RoomStyle.Overgrown, -11, -1, 13, 25, -4, -1, Organic, Organic, 0.3f); b["ROOTS"].secret = true;
            b.Room("GLASS", "GLASSHOUSE", D, RoomStyle.Garden, -13, 13, 25.4f, 47, -4, 8, Organic, Concrete, 0.7f);
            b.Room("PRESS", "PRESS ROOM", A, RoomStyle.Lab, 13.4f, 21, 30, 41, 0, 3.4f, Rubber, Plastic, 0.35f);
            b.Room("WASH", "WASHDOWN", A, RoomStyle.Containment, 13.4f, 21, 41.4f, 50, 0, 3.4f, Wet, Metal, 0.5f);
            b.Room("STEPS", "WAY UP", A, RoomStyle.Corridor, 21.4f, 25, 41.4f, 50, 0, 3.4f, Rubber, Concrete, 0.4f);

            b.Leaf("LOCK", "BED", 0, "b_first", DeviceKind.Shutter, 2.4f, 2.6f); b.Leaf("LOCK", "POT", 3, "b_shed", open: true); b.Leaf("POT", "BED", 8, "b_pot"); b.Leaf("BED", "PIPES", 14, "b_pipes"); b.Link("BED", "GLASS", 0, 3.4f, 3); b.Link("BED", "GLASS", 10, 1.6f, 2, 3.2f); b.Door(b.Link("ROOTS", "GLASS", -6, 1.1f, 1, -3.95f), DeviceKind.VentCover, "b_root");
            b.Leaf("GLASS", "PRESS", 35, "b_press_door", DeviceKind.Shutter, 1.4f, 2.2f); b.Leaf("PRESS", "WASH", 17, "b_wash", DeviceKind.Shutter, 2.4f, 2.6f); b.Leaf("WASH", "STEPS", 46, "b_exit", DeviceKind.Shutter, 2.4f, 2.6f);
            b.Growth("g_bed", "BED", 0, 25.2f, true, 1.75f, 1.55f); b.Growth("g_mid", "BED", -2.4f, 16, false, 2.4f, 1.3f); b.Growth("g_press", "PRESS", 17.2f, 36.4f, true, 2, 1.4f); b.Growth("g_wash", "WASH", 17.2f, 45, false, 2, 1.4f);

            // Lock and shed
            b.Start("LOCK", 0, 1.4f, 0); b.Prop("LOCK", "sink", -2.7f, 2, 90); b.Prop("LOCK", "bench", -2.6f, 4.2f, 90); b.Prop("LOCK", "vine", -2.98f, 5.2f, 90); b.Light(LightKind.Lamp, "LOCK", 0, 3.1f, 3, LevelBuilder.White, 9, 7, Circuit.Always, 0.1f); b.WallDecal("title", "LOCK", Side.West, 3, 2.4f, 3, 0.5f, "GARDENS"); b.WallDecal("warning", "LOCK", Side.North, 2.2f, 1.7f, 0.8f, 1, "MASKS ON"); b.Mark("lock", "LOCK", 0, 0.9f, 3.4f, 0);
            b.Prop("POT", "table", 5.6f, 5.4f, 0); b.Prop("POT", "table", 8, 1.1f, 0); b.Prop("POT", "shelf", 11.7f, 3, -90); b.Prop("POT", "planter", 4.2f, 1, 90); b.Prop("POT", "planter", 10.4f, 5.6f, 0); b.Prop("POT", "barrel", 11.6f, 0.5f); b.Prop("POT", "bin", 6.4f, 0.4f); b.Tubes("POT", 2, 1, 8, LevelBuilder.Warm, true, 0, 1); b.Light(LightKind.Lamp, "POT", 8, 1.5f, 1.2f, LevelBuilder.Warm, 5, 5, Circuit.Always); b.Emergency("POT", 7, 2.7f, 0.05f, 0); b.Mark("plan", "POT", 5.4f, 0.8f, 5.3f, 180); b.Mark("stabdesign", "POT", 11.6f, 0.76f, 3.5f, -90); b.Shelf("POT", 11.6f, 1.36f, 2.6f, 8.4f, 0.8f, 1.1f, 7.4f, 0.8f, 1.2f, 6.2f, 0.8f, 5.4f); b.WallDecal("poster", "POT", Side.South, 10, 1.6f, 0.8f, 1.1f);

            // Bed A: rows of people
            foreach ((float x, float z) in new[] { (-10.4f, 9f), (-6.4f, 9.4f), (-10f, 13.4f), (-6f, 13.2f), (4.4f, 13f), (4.6f, 9f), (-10.6f, 18.4f), (-6.6f, 19.6f), (4.8f, 18.8f), (9.4f, 19.4f), (-3.2f, 21.6f), (9.8f, 9.2f) }) b.Prop("BED", "stem", x, z, x * 53 + z * 31); foreach ((float x, float z, float r) in new[] { (-8.2f, 11f, 80f), (-8f, 16.6f, 100f), (7f, 16f, 76f), (7.2f, 11f, 95f) }) b.Prop("BED", "root", x, z, r);
            b.Prop("BED", "growth", -12, 22.8f); b.Prop("BED", "growth", 11.8f, 22.6f, 40); b.Prop("BED", "pod", 2.4f, 22.4f); b.Prop("BED", "pod", -1.8f, 11.6f, 0, 0, 0.8f); b.Prop("BED", "growthwall", -12.98f, 16, 90); b.Prop("BED", "growthwall", -12.98f, 11, 90); b.Prop("BED", "vine", 12.98f, 20.4f, -90); b.Prop("BED", "vine", 6, 24.98f, 180); b.Prop("BED", "vine", -8, 24.98f, 180); b.Prop("BED", "planter", 1.8f, 7.4f, 0); b.Prop("BED", "gurney", -1.6f, 8.2f, 24);
            b.Walk("BED", 9, 11, 7.6f, 25, 3.2f); b.Walk("BED", -9, 9, 22.4f, 23.8f, 3.2f); b.Ladder("BED", 8.94f, 9.4f, 0, 4.1f, 90); b.Rail("BED", 9, 10.2f, 9, 22.4f, 3.2f); b.Rail("BED", 11, 7.6f, 11, 24.8f, 3.2f); b.Pipe("BED", new Vec3(-12.6f, 5.4f, 9), new Vec3(12.6f, 5.4f, 9), 0.08f); b.Pipe("BED", new Vec3(-12.6f, 5.4f, 17), new Vec3(12.6f, 5.4f, 17), 0.08f); b.Pipe("BED", new Vec3(-9.2f, 0, 22.1f), new Vec3(-9.2f, 5.6f, 22.1f), 0.07f);
            foreach ((float x, float z, float p) in new[] { (-7f, 12f, 40f), (6f, 12f, 40f), (-4f, 20f, 34f), (8f, 20f, 26f) }) b.Light(LightKind.Spot, "BED", x, 6.7f, z, Haze, p * 3, 11, Circuit.Mains, x == 8 ? 0.35f : 0); foreach ((float x, float z) in new[] { (-10.4f, 11f), (-6.2f, 17f), (4.6f, 15f), (9.6f, 21.6f) }) b.Light(LightKind.Bio, "BED", x, 1, z, LevelBuilder.Teal, 8, 7, Circuit.Always); b.Emergency("BED", -12.95f, 4.4f, 20, 90, null, 28);
            b.WallDecal("title", "BED", Side.South, -7, 4.6f, 5, 1, "BED A"); b.Mark("bed", "BED", 0, 0.9f, 7.6f, 0); b.Mark("tags", "BED", 2.4f, 1.24f, 22.3f, 160); b.Mark("bed_mid", "BED", 0.6f, 0.9f, 17, 0); b.Patrol("BED", 0, 10, -8, 15, 1, 20, 7, 14); b.Shelf("BED", 1.8f, 0.62f, 7.4f, 10, 3.26f, 12, 10, 3.26f, 20, -7, 3.26f, 23, -12, 0.1f, 8); b.Spot(SpotKind.Hide, "BED", -11.8f, 0.7f, 14.6f, 90, "corner"); b.Spot(SpotKind.Hide, "BED", 11.8f, 0.7f, 17, -90, "corner"); b.Spot(SpotKind.Alpha, "BED", -11.4f, 0.9f, 20.4f, 60, "spore");

            // Irrigation
            b.Prop("PIPES", "bigtank", 17.8f, 17.4f, 0, 0, 0.7f); b.Prop("PIPES", "pumpset", 18.9f, 11, -90); b.Prop("PIPES", "barrels", 14.4f, 18.9f, 0); b.Prop("PIPES", "rack", 14.4f, 9.6f, 0); b.Valve("b_rain", "PIPES", 19.94f, 13.6f, -90, "IRRIGATION"); b.Pipe("PIPES", new Vec3(19.8f, 0, 14.6f), new Vec3(19.8f, 3.5f, 14.6f), 0.1f); b.Pipe("PIPES", new Vec3(13.6f, 3.1f, 12.6f), new Vec3(19.8f, 3.1f, 12.6f), 0.09f); b.Tubes("PIPES", 1, 2, 8, LevelBuilder.Cold, false, 1, 0); b.Light(LightKind.Beacon, "PIPES", 19.7f, 2.4f, 13.6f, LevelBuilder.Amber, 5, 5, Circuit.Always); b.Emergency("PIPES", 16.6f, 3, 9.05f, 0); b.Hideaway("PIPES", "b_hide1", 13.96f, 17, 90); b.Mark("pipes", "PIPES", 17, 0.9f, 13.6f, -90); b.Shelf("PIPES", 18.8f, 0.86f, 11.6f, 14.4f, 0.95f, 18.6f); b.WallDecal("warning", "PIPES", Side.East, 16.6f, 1.7f, 0.7f, 0.8f, "TWICE DAILY"); b.Patrol("PIPES", 16, 14);

            // Below: roots, and the name tags of everybody
            b.Prop("ROOTS", "root", -8, 16, 20); b.Prop("ROOTS", "root", -4, 20, 70); b.Prop("ROOTS", "root", -9, 21, -30); b.Prop("ROOTS", "pod", -3, 15); b.Prop("ROOTS", "growth", -9.6f, 14.4f, 0, 0, 0.8f); b.Light(LightKind.Bio, "ROOTS", -8, -3, 18, LevelBuilder.Teal, 7, 7, Circuit.Always); b.Light(LightKind.Bio, "ROOTS", -3, -3, 16, LevelBuilder.Teal, 5, 5, Circuit.Always); b.Mark("notes", "ROOTS", -2.4f, 0.1f, 14, 30); b.Shelf("ROOTS", -9.8f, 0.1f, 23, -2, 0.1f, 19.6f);

            // The glasshouse: two walks that no longer meet, and soft ground between them
            b.Walk("GLASS", -4, 4, 25.4f, 28.6f, 0, Grate); b.Walk("GLASS", 8, 13, 32, 40, 0, Grate); b.Walk("GLASS", -13, -8, 38, 46.8f, 0, Grate); b.Walk("GLASS", 8.8f, 11.2f, 25.4f, 32, 3.2f, Grate); b.Rail("GLASS", -4, 28.6f, -1.4f, 28.6f, 0); b.Rail("GLASS", 1.8f, 28.6f, 4, 28.6f, 0); b.Rail("GLASS", 8.8f, 25.6f, 8.8f, 31.8f, 3.2f); b.Rail("GLASS", 8, 32, 8, 34.4f, 0);
            b.Raft("b_raft1", "GLASS", 1.6f, -0.5f, 30.4f, 0.9f); b.Raft("b_raft2", "GLASS", 3.8f, -0.4f, 33, 0.85f); b.Raft("b_raft3", "GLASS", 6, -0.4f, 36, 0.9f); b.Raft("b_raft4", "GLASS", 3, -0.4f, 38.6f, 0.9f); b.Raft("b_raft5", "GLASS", 0, -0.5f, 40.8f, 0.85f); b.Raft("b_raft6", "GLASS", -3.4f, -0.4f, 41.6f, 0.9f); b.Raft("b_raft7", "GLASS", -6.2f, -0.4f, 42.4f, 0.85f);
            foreach ((float x, float z, float s) in new[] { (-9f, 31f, 1.2f), (-3f, 34.6f, 1.3f), (9.4f, 44f, 1.2f), (2f, 45f, 1.1f) }) { b.Prop("GLASS", "stem", x, z, x * 40, 0, s); } b.Block("GLASS", "platform", -1.6f, 0.2f, -4, -0.6f, 35.8f, 37.6f, Organic, ColliderFlags.Climbable); b.Block("GLASS", "platform", 5.2f, 7, -4, -0.9f, 42, 43.8f, Organic, ColliderFlags.Climbable);
            foreach ((float x, float z, float r) in new[] { (-6f, 28f, 20f), (4f, 41f, 60f), (-11f, 35f, 0f), (11f, 29f, 80f) }) b.Prop("GLASS", "root", x, z, r); b.Prop("GLASS", "growth", 11.4f, 45.4f, 0, 0, 1.2f); b.Prop("GLASS", "growth", -5, 45.4f); b.Prop("GLASS", "pod", 8, 28); b.Prop("GLASS", "pod", -11.6f, 28); b.Prop("GLASS", "vine", -12.98f, 40, 90, 0.4f); b.Prop("GLASS", "vine", 7.94f, 36, -90, 0.3f); b.Prop("GLASS", "vine", -2.8f, 28.66f, 0, 0.3f); b.Prop("GLASS", "vine", 12.98f, 33.4f, -90, 4.2f); b.Prop("GLASS", "planter", -10.6f, 45.6f, 0, 4, 1.2f); b.Prop("GLASS", "vat", -4, 31, 0, -0.6f, 0.8f);
            b.Pipe("GLASS", new Vec3(-12.6f, 5.2f, 31), new Vec3(12.6f, 5.2f, 31), 0.08f); b.Pipe("GLASS", new Vec3(-2, -4, 28.75f), new Vec3(-2, 1.2f, 28.75f), 0.07f); b.Pipe("GLASS", new Vec3(7.9f, -4, 37.6f), new Vec3(7.9f, 1.2f, 37.6f), 0.07f); b.Pipe("GLASS", new Vec3(-7.9f, -4, 43.6f), new Vec3(-7.9f, 1.2f, 43.6f), 0.07f); b.Pipe("GLASS", new Vec3(9.6f, 0, 31.9f), new Vec3(9.6f, 6, 31.9f), 0.07f); b.Tray("GLASS", -12.6f, 12.6f, 42.6f, 43.2f, 3.2f);
            foreach ((float x, float z, float p) in new[] { (0f, 30f, 44f), (9f, 37f, 44f), (-10.4f, 44f, 60f) }) b.Light(LightKind.Spot, "GLASS", x, 7.6f, z, x < -9 ? LevelBuilder.White : Haze, p * 3, 13, x < -9 ? Circuit.Always : Circuit.Mains); foreach ((float x, float y, float z) in new[] { (-9f, -2.6f, 32f), (2f, -2.8f, 43f), (6f, -2.6f, 30f), (-3f, -2.4f, 38f), (10f, -2.6f, 43f) }) b.Light(LightKind.Bio, "GLASS", x, y, z, LevelBuilder.Teal, 16, 9, Circuit.Always); b.Emergency("GLASS", 12.95f, 8, 44, -90, null, 34);
            b.WallDecal("title", "GLASS", Side.South, -8, 7.4f, 5, 1, "GLASSHOUSE"); b.Mark("glass", "GLASS", 0, 4.9f, 26.6f, 0); b.Mark("flower", "GLASS", -10.6f, 4.92f, 45.6f, 180); b.Mark("jar", "GLASS", 12.4f, 4.05f, 39.4f, 0); b.Mark("walk", "GLASS", 10.6f, 4.9f, 35, 90); b.Patrol("GLASS", 0, 32, -6, 37, 3, 42, 9, 30); b.Shelf("GLASS", -12.4f, 4.06f, 39, 12.4f, 4.06f, 32.6f, -0.7f, 3.46f, 36.8f, 6, 3.16f, 43, 3.4f, 4.06f, 26); b.Spot(SpotKind.Alpha, "GLASS", -11.8f, 0.9f, 33, 60, "deep"); b.Spot(SpotKind.Hide, "GLASS", 12, 0.7f, 28, 0, "corner");

            // The press, and out
            b.Prop("PRESS", "synthesizer", 20.5f, 33.4f, -90); b.Prop("PRESS", "labbench", 14, 38.6f, 90); b.Prop("PRESS", "shelf", 20.7f, 38.6f, -90); b.Prop("PRESS", "hood", 17, 30.5f, 0); b.Prop("PRESS", "chair", 15.2f, 38, 250); b.Prop("PRESS", "specimenrack", 19.6f, 30.5f, 0); b.Socket("b_press", "PRESS", 20.02f, 1.12f, 32.7f, -90, ItemKind.Flower, "PRESS"); b.Crank("b_crank", "PRESS", 20.02f, 34.2f, -90, "PRESS", 1.12f); b.Mark("serum", "PRESS", 19.8f, 1.06f, 33.5f, -90); b.Tubes("PRESS", 1, 2, 9, LevelBuilder.Cold, false, -1, 1); b.Light(LightKind.Screen, "PRESS", 19.8f, 1.8f, 33.4f, LevelBuilder.Teal, 4, 4, Circuit.Always); b.Emergency("PRESS", 13.45f, 2.8f, 32, 90); b.Hideaway("PRESS", "b_hide2", 13.96f, 40.3f, 90); b.Mark("press", "PRESS", 17, 0.9f, 33.4f, 90); b.Mark("delay", "PRESS", 14, 0.93f, 38.4f, 90); b.Shelf("PRESS", 20.6f, 0.76f, 38.2f, 20.6f, 1.36f, 39, 14, 0.95f, 39.4f); b.Patrol("PRESS", 17, 33, 17, 39);
            b.Prop("WASH", "tank", 20, 42.4f); b.Prop("WASH", "bench", 14, 48.6f, 90); b.Prop("WASH", "lockers", 17, 49.7f, 180); b.Prop("WASH", "growth", 14.4f, 42.6f, 0, 0, 0.7f); b.Tubes("WASH", 2, 1, 8, LevelBuilder.Cold, true, 0, 1); b.Light(LightKind.Beacon, "WASH", 20.8f, 3, 46, LevelBuilder.Amber, 6, 6, Circuit.Always); b.FloorDecal("drain", "WASH", 17, 46, 1, 1); b.Mark("wash", "WASH", 17, 0.9f, 42.6f, 0); b.Patrol("WASH", 17, 46); b.Shelf("WASH", 14, 0.5f, 48.4f, 17, 1.95f, 49.6f);
            b.Light(LightKind.Lamp, "STEPS", 23.2f, 3, 46, LevelBuilder.Warm, 10, 8, Circuit.Always); b.Prop("STEPS", "planter", 23.4f, 49.4f, 0); b.WallDecal("title", "STEPS", Side.East, 45.7f, 2.3f, 3, 0.5f, "RESIDENTIAL"); b.Mark("steps", "STEPS", 23.4f, 0.9f, 46, 90);
            b.Spot(SpotKind.Spectate, "BED", 0, 4.6f, 8);
            return b.Finish();
        }
    }
}
