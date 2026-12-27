using System;

namespace Outbreak.Simulation
{
    /// <summary>
    /// Where it begins: a ward with one patient, on no plan. The way leads from the chamber through a duct into the dark, across the ward, past a
    /// window, and up a stairwell that has come down, to the first corridor that something else uses too.
    /// </summary>
    public static class MedicalWard
    {
        const SurfaceType Concrete = SurfaceType.Concrete, Metal = SurfaceType.Metal, Rubber = SurfaceType.Rubber, Plastic = SurfaceType.Plastic, Grate = SurfaceType.Grating;
        static readonly Vec3 Pale = new Vec3(0.86f, 1f, 0.88f);

        public static LevelDef Build()
        {
            var b = new LevelBuilder("ward", "MEDICAL CONTAINMENT") { glow = 1.6f }; const Zone Z = Zone.Security, L = Zone.Labs, D = Zone.Containment;
            b.Room("CHAMBER", "CHAMBER NINE", Z, RoomStyle.Ward, -3, 3, 0, 6, 0, 3.6f, Rubber, Plastic, 0.3f);
            b.Room("DUCT", "DUCT", Z, RoomStyle.Duct, 3.4f, 7, 4, 5.1f, 2.4f, 3.4f, Metal, Metal, 0.5f);
            b.Room("PROC", "PROCEDURE", Z, RoomStyle.Ward, 7.4f, 13.4f, 1, 9, 0, 3.6f, Rubber, Plastic, 0.35f);
            b.Room("ISO", "ISOLATION LOCK", Z, RoomStyle.Containment, -3, 3, 6.4f, 9, 0, 3.2f, Rubber, Metal, 0.3f);
            b.Room("WARD", "WARD C", L, RoomStyle.Ward, -12, 13.4f, 9.4f, 17.4f, 0, 4.2f, Rubber, Plastic, 0.5f);
            b.Room("LINEN", "LINEN", L, RoomStyle.Office, 13.8f, 18, 10, 15, 0, 2.8f, Rubber, Concrete, 0.15f); b["LINEN"].secret = true;
            b.Room("NURSE", "NURSES' STATION", L, RoomStyle.Office, -12, -5, 17.8f, 23.4f, 0, 3.2f, Rubber, Plastic, 0.25f);
            b.Room("GALLERY", "OBSERVATION GALLERY", D, RoomStyle.Corridor, 4, 7.6f, 17.8f, 34, 0, 3.4f, Rubber, Plastic, 0.45f);
            b.Room("THEATRE", "THEATRE", D, RoomStyle.Overgrown, -6, 3.6f, 24, 34, -1, 5, Concrete, Concrete, 0.6f);
            b.Room("STAIRS", "STAIRWELL C", D, RoomStyle.Industrial, 1, 11, 34.4f, 45, 0, 10.6f, Concrete, Concrete, 0.8f);
            b.Room("CORR", "SECURITY CORRIDOR", D, RoomStyle.Corridor, 4, 8, 45.4f, 62, 6, 9.4f, Metal, Concrete, 0.6f);
            b.Room("LOCK", "SECURITY LOCK", D, RoomStyle.Containment, 2.6f, 9.4f, 62.4f, 68, 6, 9.4f, Grate, Metal, 0.35f);

            b.Leaf("CHAMBER", "ISO", 0, "w_chamber", DeviceKind.Shutter, 2.4f, 2.6f); b.Door(b.Link("CHAMBER", "DUCT", 4.55f, 0.95f, 0.95f, 2.42f), DeviceKind.VentCover, "w_vent"); b.Link("DUCT", "PROC", 4.55f, 0.95f, 0.95f, 2.42f);
            b.Leaf("ISO", "WARD", 0, "w_iso", open: true); b.Leaf("PROC", "WARD", 10.4f, "w_proc"); b.Door(b.Link("WARD", "LINEN", 12.4f, 0.95f, 0.95f, 0.05f), DeviceKind.VentCover, "w_linen");
            b.Leaf("WARD", "NURSE", -10.4f, "w_nurse", DeviceKind.Shutter, 1.4f, 2.2f); DeviceDef win = b.Door(b.Link("WARD", "NURSE", -7.2f, 3, 1.3f, 1), DeviceKind.Pane, "w_window"); win.breakable = false;
            b.Leaf("WARD", "GALLERY", 5.8f, "w_gallery", DeviceKind.Shutter, 2.4f, 2.6f); DeviceDef glass = b.Door(b.Link("GALLERY", "THEATRE", 29, 8, 2, 0.9f), DeviceKind.Pane, "w_glass"); glass.breakable = false;
            b.Leaf("GALLERY", "STAIRS", 5.8f, "w_stairs", open: true); b.Leaf("STAIRS", "CORR", 6, "w_top", w: 1.3f, bottom: 6, open: true); b.Leaf("CORR", "LOCK", 6, "w_exit", DeviceKind.Shutter, 2.4f, 2.6f);

            // The chamber: a bed with straps, a machine that counted, a shelf under the vent
            b.Prop("CHAMBER", "bed", -1.6f, 2.2f, 0); b.Prop("CHAMBER", "rack", -2.6f, 0.8f, 90); b.Prop("CHAMBER", "cart", 0.2f, 1.1f, 20); b.Prop("CHAMBER", "sink", -2.7f, 4.6f, 90); b.Prop("CHAMBER", "shelf", 2.72f, 4.3f, -90); b.Prop("CHAMBER", "monitors", 0, 0.02f, 0, 0.3f, 0.7f); b.Prop("CHAMBER", "crate", 1.7f, 4.4f, 12);
            b.Start("CHAMBER", -0.4f, 2.1f, 20); b.Mark("chart", "CHAMBER", 0.1f, 0.88f, 1.05f, 20); b.WallDecal("number", "CHAMBER", Side.West, 3, 2.5f, 1, 1, "9"); b.WallDecal("tally", "CHAMBER", Side.South, -2, 1.3f, 1.6f, 0.9f); b.WallDecal("handprints", "CHAMBER", Side.North, 2.1f, 1.3f, 1, 1); b.FloorDecal("bloodsmear", "CHAMBER", 0.8f, 3, 1.4f, 1, 40); b.FloorDecal("stain", "CHAMBER", -1.6f, 3.6f, 1.6f, 1.6f);
            b.Tubes("CHAMBER", 1, 1, 7, Pale, true, -1, 0); b.Light(LightKind.Lamp, "CHAMBER", 2.5f, 3.3f, 4.6f, LevelBuilder.Amber, 5, 4, Circuit.Always); b.Emergency("CHAMBER", -2.95f, 2.7f, 1.4f, 90); b.Light(LightKind.Screen, "CHAMBER", 0, 1.9f, 0.5f, LevelBuilder.Teal, 5, 4, Circuit.Always);
            b.Pipe("CHAMBER", new Vec3(2.86f, 0, 5.6f), new Vec3(2.86f, 3.6f, 5.6f), 0.06f); b.Light(LightKind.Lamp, "DUCT", 5.2f, 3.3f, 4.55f, LevelBuilder.Amber, 2, 4, Circuit.Always, 0.3f);
            b.Shelf("CHAMBER", 2.6f, 0.76f, 4f, 2.6f, 1.36f, 4.7f);

            // Procedure: dark until somebody throws the switch
            b.Prop("PROC", "shelf", 7.78f, 4.5f, 90); b.Prop("PROC", "scope", 11.8f, 3, -90); b.Prop("PROC", "gurney", 9.6f, 3.4f, 8); b.Prop("PROC", "labbench", 12.9f, 6.8f, -90); b.Prop("PROC", "tank", 8.4f, 1.9f); b.Prop("PROC", "tankbroken", 10, 1.8f); b.Prop("PROC", "cartdown", 9, 7.4f, 40); b.Prop("PROC", "bin", 13, 8.5f);
            b.Breaker("w_power", "PROC", 13.4f, 4.7f, -90, "WARD LIGHT"); b.Light(LightKind.Beacon, "PROC", 13.2f, 2.5f, 4.7f, LevelBuilder.Amber, 5, 5, Circuit.Always); b.Light(LightKind.Bio, "PROC", 8.4f, 1.6f, 1.9f, LevelBuilder.Teal, 5, 4, Circuit.Always); b.Tubes("PROC", 2, 2, 8, Pale, true, 1, 2);
            b.FloorDecal("bloodtrail", "PROC", 10.2f, 6, 1.2f, 4, 10); b.WallDecal("bloodsmear", "PROC", Side.North, 12.2f, 1.2f, 1.6f, 1); b.Shelf("PROC", 12.8f, 0.95f, 6.2f, 12.8f, 0.95f, 7.4f, 7.7f, 0.76f, 4.2f); b.Mark("round", "PROC", 12.8f, 0.93f, 6.9f, -80); b.Mark("proc", "PROC", 8.6f, 0.9f, 5.4f, 60);

            // The ward: eight beds, made, with a name plate missing on each
            for (int i = 0; i < 4; i++) { float x = -8.4f + i * 4.6f; b.Prop("WARD", "bed", x, 16.2f, 180); b.WallDecal("number", "WARD", Side.North, x + 0.9f, 2, 0.5f, 0.5f, (i + 1).ToString()); if (i != 2) b.Prop("WARD", "cart", x + 1.2f, 16.8f, 180); }
            foreach (float x in new[] { -9.6f, -5.4f, 4.6f }) b.Prop("WARD", "bed", x, 10.6f, 0); b.Prop("WARD", "gurney", 0.9f, 13.2f, 68); b.Prop("WARD", "gurney", 7.6f, 12.6f, -20); b.Prop("WARD", "chair", -3.4f, 11, 200); b.Prop("WARD", "chair", 3, 16.4f, 100); b.Prop("WARD", "lockers", -11.7f, 13.6f, 90); b.Prop("WARD", "sink", 13.1f, 15.6f, -90); b.Prop("WARD", "cart", 13f, 13.7f, 90); b.Prop("WARD", "planter", -3.2f, 17, 0); b.Prop("WARD", "tank", 11.8f, 16.6f); b.Prop("WARD", "growth", 12.6f, 9.9f, 0, 0, 0.7f); b.Prop("WARD", "barricade", -1, 9.75f, 0, 0, 0.6f);
            b.Tray("WARD", -11.8f, 13.2f, 13.2f, 13.6f, 3.5f); b.Tubes("WARD", 5, 2, 8, Pale, true, 3, 6); b.Emergency("WARD", -11.95f, 3, 11, 90); b.Emergency("WARD", 13.35f, 3, 14.4f, -90); b.Light(LightKind.Lamp, "WARD", 1.2f, 2.4f, 17.1f, LevelBuilder.Warm, 4, 5, Circuit.Always, 0.2f); b.Light(LightKind.Screen, "WARD", -8.4f, 1.6f, 16.8f, LevelBuilder.Teal, 2.5f, 3, Circuit.Always);
            b.WallDecal("title", "WARD", Side.South, 7.4f, 2.8f, 3.2f, 0.6f, "WARD C  ISOLATION"); b.WallDecal("poster", "WARD", Side.West, 10.6f, 1.7f, 0.8f, 1.1f); b.FloorDecal("arrow", "WARD", 5.8f, 14.6f, 0.8f, 1.4f, 0); b.FloorDecal("bloodtrail", "WARD", 4.4f, 13.6f, 1.1f, 4.6f, 35); b.WallDecal("claws", "WARD", Side.East, 11.2f, 1.5f, 1.6f, 1.2f); b.WallDecal("warning", "WARD", Side.North, 7.8f, 1.7f, 0.7f, 0.7f);
            b.Crank("w_crank", "WARD", -9.1f, 17.34f, 180, "SHUTTER"); b.Reader("w_reader", "WARD", 7.5f, 17.36f, 180, ItemKind.KeycardTeal, "WARD CARD"); b.Shelf("WARD", 13, 0.85f, 12.5f, -4f, 0.95f, 16.8f, 1.9f, 0.95f, 16.8f, -11.6f, 1.93f, 13.4f, 7.6f, 0.95f, 12.6f); b.Mark("log", "WARD", -7.2f, 0.88f, 16.8f, 180); b.Mark("ward", "WARD", 10.4f, 0.9f, 10.6f, -60); b.Spot(SpotKind.Hide, "WARD", 12.2f, 0.7f, 15.4f, 180, "corner"); b.Hideaway("WARD", "w_locker", -11.4f, 15.8f, 90);

            // Linen: for whoever looks behind things
            b.Prop("LINEN", "shelf", 17.7f, 12, -90); b.Prop("LINEN", "shelf", 16, 14.7f, 180); b.Prop("LINEN", "bed", 15, 11.2f, 90); b.Prop("LINEN", "crate", 17.4f, 10.6f, 10); b.Light(LightKind.Lamp, "LINEN", 15.6f, 2.3f, 12.6f, LevelBuilder.Warm, 5, 5, Circuit.Always); b.WallDecal("tally", "LINEN", Side.North, 14.8f, 1.2f, 1.6f, 1); b.Mark("drawing", "LINEN", 17.6f, 0.76f, 12.1f, -90); b.Shelf("LINEN", 17.6f, 1.36f, 12.4f, 16, 0.76f, 14.6f, 15.6f, 1.36f, 14.6f, 17.3f, 0.85f, 10.6f);

            // Nurses' station: one screen still on
            b.Prop("NURSE", "desk", -7.2f, 18.5f, 0); b.Prop("NURSE", "desk", -10.6f, 22.8f, 180); b.Prop("NURSE", "chair", -7.4f, 19.4f, 170); b.Prop("NURSE", "chair", -10.2f, 21.8f, 20); b.Prop("NURSE", "fridge", -5.4f, 21.4f, -90); b.Prop("NURSE", "lockers", -7.6f, 23.1f, 180); b.Prop("NURSE", "bin", -11.6f, 18.4f); b.Prop("NURSE", "sofa", -11.4f, 20.4f, 90);
            b.Screen("w_records", "NURSE", -5.06f, 1.55f, 19.4f, -90, "RECORDS"); b.Tubes("NURSE", 2, 1, 6, LevelBuilder.Warm, true, -1, 1); b.Emergency("NURSE", -11.95f, 2.6f, 19, 90); b.Light(LightKind.Lamp, "NURSE", -10.6f, 1.6f, 22.6f, LevelBuilder.Warm, 4, 4, Circuit.Always);
            b.Mark("card", "NURSE", -10.4f, 0.8f, 22.7f, 150); b.Mark("slip", "NURSE", -7f, 0.8f, 18.5f, 10); b.Shelf("NURSE", -11f, 0.8f, 22.7f, -5.5f, 2.05f, 21.4f, -7.8f, 1.95f, 23f); b.WallDecal("poster", "NURSE", Side.South, -11.4f, 1.6f, 0.8f, 1.1f); b.Mark("nurse", "NURSE", -8.6f, 0.9f, 20.8f, 180);

            // The gallery, and what is on the other side of the glass
            b.Prop("GALLERY", "bench", 7.3f, 24, -90); b.Prop("GALLERY", "bench", 7.3f, 31.4f, -90); b.Prop("GALLERY", "planter", 4.6f, 19.6f, 90); b.Prop("GALLERY", "gurney", 6.9f, 21, 6); b.Prop("GALLERY", "cartdown", 4.8f, 33.2f, 20); b.Tubes("GALLERY", 1, 4, 7, Pale, false, 3, 1); b.Emergency("GALLERY", 7.55f, 2.7f, 26, -90, null, 6); b.WallDecal("title", "GALLERY", Side.East, 28, 2.5f, 3.4f, 0.5f, "OBSERVATION"); b.WallDecal("handprints", "GALLERY", Side.West, 24.2f, 1.4f, 0.9f, 0.9f); b.Shelf("GALLERY", 7.2f, 0.5f, 23.6f, 7.2f, 0.5f, 31.8f);
            b.Prop("THEATRE", "gurney", -0.8f, 29, 0); b.Prop("THEATRE", "tankbroken", -4.4f, 32.4f); b.Prop("THEATRE", "tank", -2.6f, 32.8f); b.Prop("THEATRE", "growthwall", -5.98f, 28, 90); b.Prop("THEATRE", "growthwall", -5.98f, 30.4f, 90); b.Prop("THEATRE", "growth", -4.8f, 25.4f); b.Prop("THEATRE", "vine", 0.4f, 33.98f, 180); b.Prop("THEATRE", "vine", -3.2f, 24.02f, 0); b.Prop("THEATRE", "pod", -1.6f, 25.2f); b.Prop("THEATRE", "cart", 1.6f, 31, 30); b.Prop("THEATRE", "rack", 2.8f, 33.2f, 180);
            b.Light(LightKind.Spot, "THEATRE", -0.8f, 4.8f, 29, LevelBuilder.White, 26, 9, Circuit.Mains, 0.35f); b.Light(LightKind.Bio, "THEATRE", -4.8f, 0.6f, 26, LevelBuilder.Teal, 6, 6, Circuit.Always); b.Light(LightKind.Bio, "THEATRE", -5.2f, 1.6f, 31, LevelBuilder.Teal, 7, 6, Circuit.Always); b.FloorDecal("bloodsmear", "THEATRE", 0.4f, 28.2f, 2.4f, 1.8f, 20); b.Spot(SpotKind.Alpha, "THEATRE", -4.2f, 0.9f, 27.4f, 90, "behind"); b.Mark("cross_a", "THEATRE", 1.2f, 0.9f, 32, 180); b.Mark("cross_b", "THEATRE", 2.6f, 0.9f, 29, 90); b.Mark("cross_c", "THEATRE", -5f, 0.9f, 25, 200); b.Patrol("THEATRE", 1, 26, -2, 31);

            // The stairwell has come down. Hands do not need stairs.
            b.Prop("STAIRS", "rubble", 3, 37, 20); b.Prop("STAIRS", "rubble", 8.6f, 36.4f, -30); b.Prop("STAIRS", "rubble", 6.4f, 39.6f, 60, 0, 1.3f); b.Prop("STAIRS", "crate", 10, 38.2f, 14); b.Block("STAIRS", "platform", 1.05f, 4.4f, 1.5f, 1.75f, 39.4f, 42, Concrete); b.Block("STAIRS", "platform", 8.2f, 10.95f, 2.9f, 3.15f, 39.8f, 42.6f, Concrete); b.Block("STAIRS", "platform", 1.05f, 3.6f, 4.3f, 4.55f, 41.4f, 44.4f, Concrete); b.Walk("STAIRS", 3.6f, 10.95f, 43, 44.95f, 6, Grate, "catwalk", 0.12f);
            b.Pipe("STAIRS", new Vec3(4.9f, 0, 41.2f), new Vec3(4.9f, 5.4f, 41.2f), 0.07f); b.Pipe("STAIRS", new Vec3(4.9f, 3.3f, 41.2f), new Vec3(8.4f, 3.3f, 41.2f), 0.07f); b.Ladder("STAIRS", 9.2f, 42.94f, 3.1f, 6.9f, 0); b.Ladder("STAIRS", 2.6f, 39.34f, 0, 2.6f, 0); b.Ladder("STAIRS", 2.2f, 41.34f, 1.75f, 5.4f, 0); b.Ladder("STAIRS", 3.54f, 43.8f, 4.55f, 6.9f, 90); b.Rail("STAIRS", 7.2f, 43.05f, 10.9f, 43.05f, 6); b.Pipe("STAIRS", new Vec3(1.2f, 7.2f, 35), new Vec3(1.2f, 7.2f, 44.8f), 0.08f);
            b.Light(LightKind.Lamp, "STAIRS", 10.8f, 7.8f, 44.4f, LevelBuilder.Warm, 9, 8, Circuit.Always); b.Light(LightKind.Lamp, "STAIRS", 1.3f, 2.6f, 36, LevelBuilder.Amber, 6, 7, Circuit.Always, 0.4f); b.Light(LightKind.Spot, "STAIRS", 6, 10.4f, 39.6f, LevelBuilder.Cold, 34, 12, Circuit.Mains); b.Emergency("STAIRS", 10.95f, 4.4f, 37.2f, -90, null, 20); b.WallDecal("title", "STAIRS", Side.West, 38.4f, 3, 3, 0.6f, "STAIRWELL C"); b.WallDecal("arrow", "STAIRS", Side.East, 42, 1.6f, 0.8f, 1.2f); b.Shelf("STAIRS", 10, 0.85f, 38.2f, 1.8f, 1.8f, 41.4f, 10.2f, 3.2f, 41.8f, 1.8f, 4.6f, 43.8f); b.Mark("stairs", "STAIRS", 5.8f, 0.9f, 35.4f, 0);

            // The corridor
            b.Prop("CORR", "lockers", 7.7f, 48.6f, -90); b.Prop("CORR", "barricade", 5, 52, 12); b.Prop("CORR", "cartdown", 7, 55.4f, 60); b.Prop("CORR", "chair", 4.6f, 57.2f, 120); b.Tubes("CORR", 1, 4, 8, LevelBuilder.Cold, false, 1, 2); b.Emergency("CORR", 4.05f, 2.7f, 50, 90); b.Emergency("CORR", 7.95f, 2.7f, 58, -90); b.WallDecal("title", "CORR", Side.West, 55, 2.3f, 4, 0.7f, "SECURITY"); b.WallDecal("claws", "CORR", Side.East, 52.6f, 1.6f, 2, 1.4f); b.FloorDecal("lane", "CORR", 6, 54, 0.4f, 14); b.FloorDecal("bloodtrail", "CORR", 5.4f, 59.4f, 1.2f, 4.4f, 6); b.Hideaway("CORR", "w_hide", 7.4f, 50.6f, -90);
            b.Lever("w_open", "CORR", 7.94f, 61, -90, "OPEN"); b.Shelf("CORR", 7.6f, 1.95f, 48.2f); b.Patrol("CORR", 6, 48, 6, 58); b.Mark("corr", "CORR", 6, 0.9f, 46.4f, 0);
            b.Prop("LOCK", "scanner", 6, 65.2f, 0); b.Prop("LOCK", "lockers", 2.9f, 65, 90); b.Prop("LOCK", "bench", 8.9f, 65, -90); b.Lever("w_close", "LOCK", 7.6f, 62.44f, 0, "CLOSE"); b.Light(LightKind.Tube, "LOCK", 6, 9.3f, 65, LevelBuilder.White, 12, 9, Circuit.Always, 0, null, 1.4f, 90); b.WallDecal("hazardband", "LOCK", Side.North, 6, 1.6f, 6, 0.5f); b.Mark("lock", "LOCK", 6, 0.9f, 66.4f, 180);

            b.Spot(SpotKind.Spectate, "CHAMBER", 0, 2.6f, 1); b.Patrol("WARD", -8, 13, 0, 11.6f, 9, 14.6f); b.Patrol("GALLERY", 5.8f, 21, 5.8f, 32); b.Patrol("NURSE", -9, 20.6f); b.Patrol("PROC", 10.4f, 7.4f); b.Patrol("STAIRS", 6, 37);
            foreach ((string r, float x, float z) in new[] { ("THEATRE", -3f, 29.5f), ("GALLERY", 5.8f, 25f), ("WARD", 2f, 14.6f) }) b.Spot(SpotKind.Alpha, r, x, 0.9f, z);
            return b.Finish();
        }
    }
}
