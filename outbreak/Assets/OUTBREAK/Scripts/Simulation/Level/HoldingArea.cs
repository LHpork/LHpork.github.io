using System;

namespace Outbreak.Simulation
{
    /// <summary>
    /// The lobby: the block where subjects wait. Everything that would be a menu elsewhere is a machine that stands in here, and what is left over
    /// is there to climb about on while the others get ready.
    /// </summary>
    public static class HoldingArea
    {
        const SurfaceType Concrete = SurfaceType.Concrete, Metal = SurfaceType.Metal, Rubber = SurfaceType.Rubber, Plastic = SurfaceType.Plastic, Wet = SurfaceType.WetConcrete;

        public static LevelDef Build()
        {
            var b = new LevelBuilder("lobby", "HOLDING AREA"); const Zone Z = Zone.Lobby;
            b.Room("HOLD", "HOLDING AREA", Z, RoomStyle.Containment, -8, 8, -7, 7, 0, 6.5f, Concrete, Concrete, 0.55f);
            b.Room("GEAR", "ISSUE ROOM", Z, RoomStyle.Lab, -14.4f, -8.4f, -5, 3, 0, 3.4f, Rubber, Plastic, 0.2f);
            b.Room("YARD", "EXERCISE HALL", Z, RoomStyle.Gym, 8.4f, 20, -7, 7, 0, 8, Rubber, Concrete, 0.6f);
            b.Room("FILES", "RECORDS", Z, RoomStyle.Office, -14.4f, -8.4f, 3.4f, 9, 0, 3.2f, Rubber, Concrete, 0.15f);
            b.Room("GATE", "TRANSFER LOCK", Z, RoomStyle.Lab, -3.5f, 3.5f, 7.4f, 13, 0, 4, Wet, Plastic, 0.4f);
            b.Room("LOFT", "UPPER DECK", Z, RoomStyle.Industrial, -8, 8, -11.4f, -7.4f, 3, 6.2f, SurfaceType.Grating, Metal, 0.4f);
            b.Link("HOLD", "GEAR", -1, 2.2f, 2.5f); b.Link("HOLD", "YARD", 0, 3.4f, 3); b.Link("GEAR", "FILES", -11.4f, 1.6f, 2.3f); b.Link("HOLD", "LOFT", 0, 12, 2.6f, 3); b.Link("YARD", "HOLD", -5, 1.6f, 1.6f, 4.2f);
            DeviceDef gate = b.Door(b.Link("HOLD", "GATE", 0, 3.2f, 3), DeviceKind.BlastDoor, "gate"); gate.breakable = false;

            // The hall: a map table in the middle, machines along the walls, a deck above
            b.Prop("HOLD", "pillar", -5.4f, 4.6f); b.Prop("HOLD", "pillar", 5.4f, 4.6f); b.Prop("HOLD", "pillar", -5.4f, -4.6f); b.Prop("HOLD", "pillar", 5.4f, -4.6f); b.Prop("HOLD", "labisland", 0, 0, 90);
            b.Pipe("HOLD", new Vec3(-7.7f, 0, -5.6f), new Vec3(-7.7f, 6.4f, -5.6f), 0.07f); b.Pipe("HOLD", new Vec3(7.7f, 0, -5.6f), new Vec3(7.7f, 6.4f, -5.6f), 0.07f); b.Tray("HOLD", -7.6f, 7.6f, -0.3f, 0.3f, 4.6f); b.Tray("HOLD", -0.3f, 0.3f, 0.4f, 6.8f, 4.6f);
            b.Ladder("HOLD", 6.8f, -6.94f, 0, 3.2f, 180); b.Ladder("HOLD", -6.8f, -6.94f, 0, 3.2f, 180); b.Rail("LOFT", -5.9f, -7.45f, 5.9f, -7.45f, 3); b.Prop("LOFT", "bench", 0, -10.6f, 0); b.Prop("LOFT", "vending", -6.6f, -10.8f); b.Prop("LOFT", "planter", 6, -10.7f);
            void Terminal(string name, string room, float x, float z, float yaw, string label) { b.Prop(room, "kiosk", x, z, yaw); Vec3 f = Vec3.FromYaw(yaw * Mathx.Deg); b.Device(DeviceKind.Terminal, name, room, x + f.x * 0.10f, 1.04f, z + f.z * 0.10f, yaw, new Vec3(0.75f, 0.42f, 0.03f), b.NewGroup()).label = label; b.Light(LightKind.Screen, room, x + f.x * 0.55f, 1.1f + (room == "LOFT" ? 3 : 0), z + f.z * 0.55f, new Vec3(0.55f, 0.95f, 1), 4, 4, Circuit.Always); }
            Terminal("term_play", "HOLD", 2.6f, 6.5f, 180, "PLAY"); Terminal("term_modes", "HOLD", 5.2f, 6.5f, 180, "GAME MODES"); Terminal("term_solo", "HOLD", -2.6f, 6.5f, 180, "SINGLE PLAYER"); Terminal("term_friends", "HOLD", -5.2f, 6.5f, 180, "FRIENDS");
            Terminal("term_custom", "HOLD", -7.5f, 4.4f, 90, "CUSTOM LOBBY"); Terminal("term_settings", "HOLD", -7.5f, 2.2f, 90, "SETTINGS"); Terminal("term_training", "HOLD", 7.5f, 3.4f, -90, "TRAINING"); Terminal("term_credits", "LOFT", 3.4f, -10.9f, 0, "CREDITS");
            Terminal("term_cosmetics", "GEAR", -13.9f, -1, 90, "ISSUE ROOM"); Terminal("term_records", "FILES", -11.4f, 8.5f, 180, "RECORDS"); Terminal("term_board", "FILES", -8.9f, 6.2f, -90, "BEST SUBJECTS");
            b.Device(DeviceKind.Button, "ready", "HOLD", 0, 1.05f, 6.84f, 180, new Vec3(0.16f, 0.16f, 0.06f)).label = "READY"; b.Prop("HOLD", "screen", 0, 6.96f, 180, 2.6f);
            b.Spot(SpotKind.Vantage, "GEAR", -11.4f, 0.02f, -4.6f, 0, "mirror"); b.Prop("GEAR", "lockers", -9, 2.6f, 180); b.Prop("GEAR", "lockers", -13.4f, 2.66f, 180); b.Prop("GEAR", "bench", -10.4f, -3); b.Prop("GEAR", "shelf", -8.8f, -3.9f, -90);
            b.Prop("FILES", "rack", -13.8f, 4); b.Prop("FILES", "rack", -13.8f, 5.1f); b.Prop("FILES", "shelf", -14.05f, 7.4f, 90); b.Prop("FILES", "desk", -9.3f, 8.4f, 180); b.Prop("FILES", "chair", -9.5f, 7.6f, 20);

            // The exercise hall: everything the facility is made of, without the danger
            b.Block("YARD", "platform", 12, 14.4f, 0, 1.2f, -6.9f, -4.6f, Rubber); b.Block("YARD", "platform", 15.4f, 17.8f, 0, 2.4f, -6.9f, -4.6f, Rubber); b.Block("YARD", "platform", 17.6f, 19.9f, 3.4f, 3.6f, -3.6f, 1.4f, Metal); b.Walk("YARD", 9, 13, 4.6f, 6.9f, 4.2f); b.Rail("YARD", 9, 4.6f, 13, 4.6f, 4.2f); b.Ladder("YARD", 13.06f, 5.8f, 0, 5.1f, -90);
            b.Block("YARD", "platform", 14.6f, 14.9f, 0, 4.8f, 1.2f, 4.4f, Concrete); b.Block("YARD", "platform", 16.6f, 16.9f, 0, 4.8f, 1.2f, 4.4f, Concrete);        // two walls to jump up between
            b.Pipe("YARD", new Vec3(19.6f, 0, 6.4f), new Vec3(19.6f, 7.8f, 6.4f), 0.07f); b.Pipe("YARD", new Vec3(13.6f, 0, 6.7f), new Vec3(13.6f, 5.4f, 6.7f), 0.07f); b.Pipe("YARD", new Vec3(9, 6.4f, -2), new Vec3(19.8f, 6.4f, -2), 0.06f); b.Pipe("YARD", new Vec3(9, 6.4f, 0.6f), new Vec3(19.8f, 6.4f, 0.6f), 0.06f); b.Tray("YARD", 10.6f, 11.2f, -6.8f, 4.6f, 5.6f); b.Ladder("YARD", 18.6f, 1.45f, 0, 3.8f, 180);
            b.Prop("YARD", "cratestack", 9.4f, -5.6f, 20); b.Prop("YARD", "cratebig", 10.4f, 3.4f, 90); b.Prop("YARD", "bench", 13.6f, 0, 90); b.Rail("YARD", 12.2f, -1.6f, 15.4f, -1.6f, 0); b.Rail("YARD", 12.2f, -3, 15.4f, -3, 0);
            foreach ((float x, float y, float z) in new[] { (9.4f, 0.86f, -6f), (13, 1.3f, -5.6f), (16.4f, 2.5f, -5.8f), (18.6f, 3.7f, -1), (10, 4.3f, 5.8f) }) b.Spot(SpotKind.Equipment, "YARD", x, y, z, 0, "junk");

            b.Prop("GATE", "scanner", 0, 9.4f); b.Prop("GATE", "sink", -3.1f, 11, 90); b.Prop("GATE", "gurney", 2.6f, 11.6f);
            foreach ((float x, float z, float yaw) in new[] { (-3.4f, -3.2f, 0f), (-1.2f, -3.6f, 0f), (1.2f, -3.6f, 0f), (3.4f, -3.2f, 0f), (-3.4f, -5.4f, 0f), (-1.2f, -5.6f, 0f), (1.2f, -5.6f, 0f), (3.4f, -5.4f, 0f) }) b.Spot(SpotKind.Survivor, "HOLD", x, 0.86f, z, yaw);
            b.Spot(SpotKind.Spectate, "HOLD", 0, 5.4f, -5);

            b.Tubes("HOLD", 3, 2, 40, LevelBuilder.Cold, true, -1, 4, 0.1f); b.Tubes("GEAR", 2, 2, 13, LevelBuilder.White); b.Tubes("YARD", 3, 2, 44, LevelBuilder.Cold, true, -1, -1, 0.1f); b.Tubes("FILES", 1, 2, 9, LevelBuilder.Warm); b.Tubes("GATE", 1, 2, 12, LevelBuilder.Teal); b.Tubes("LOFT", 3, 1, 14, LevelBuilder.Warm);
            b.Light(LightKind.Spot, "HOLD", 0, 5.6f, 5.2f, LevelBuilder.Amber, 26, 9, Circuit.Always, 0, new Vec3(0, -1, 0.45f)); b.Light(LightKind.Spot, "HOLD", 0, 6.1f, 0, LevelBuilder.White, 60, 9, Circuit.Always); foreach (float sx in new[] { -5.4f, 5.4f }) b.Light(LightKind.Spot, "HOLD", sx, 5.4f, -4, LevelBuilder.Amber, 34, 8, Circuit.Always); foreach ((float sx, float sz) in new[] { (13.2f, -5.6f), (15.7f, 2.8f), (18.6f, 4.4f) }) b.Light(LightKind.Spot, "YARD", sx, 7.4f, sz, LevelBuilder.Warm, 60, 10, Circuit.Always); b.Light(LightKind.Screen, "HOLD", 0, 2.6f, 6.4f, LevelBuilder.Teal, 5, 5, Circuit.Always); b.Light(LightKind.Spot, "GEAR", -11.4f, 3.1f, -3.2f, LevelBuilder.White, 20, 6, Circuit.Always, 0, new Vec3(0, -1, -0.5f)); b.Light(LightKind.Lamp, "FILES", -9.3f, 1.2f, 8.4f, LevelBuilder.Warm, 4, 4, Circuit.Always);
            b.WallDecal("title", "HOLD", Side.North, 0, 4.9f, 8, 1.1f, "HOLDING AREA"); b.WallDecal("title", "HOLD", Side.East, 0, 3.55f, 3, 0.45f, "EXERCISE HALL"); b.WallDecal("title", "HOLD", Side.West, -1, 3, 2.2f, 0.4f, "ISSUE ROOM"); b.WallDecal("title", "YARD", Side.East, 0, 6, 7, 1.2f, "KEEP MOVING"); b.WallDecal("tally", "HOLD", Side.West, 5.8f, 1.4f, 1.6f, 0.8f); b.WallDecal("stain", "YARD", Side.North, 15, 2, 3, 3); b.WallDecal("poster", "HOLD", Side.East, -4.4f, 1.7f, 0.9f, 1.3f, "REPORT ANY COUGH"); b.WallDecal("poster", "GEAR", Side.South, -13.4f, 1.7f, 0.8f, 1.2f, "YOUR SUIT IS NOT YOURS"); b.WallDecal("poster", "FILES", Side.West, 6.3f, 1.7f, 0.8f, 1.2f, "ASK NOTHING"); b.FloorDecal("hazard", "HOLD", 0, 6.2f, 3.4f, 0.5f); b.FloorDecal("drain", "HOLD", 0, -2.4f, 0.7f, 0.7f); b.FloorDecal("number", "HOLD", -5.2f, 0, 1.6f, 1.6f, 0, "09"); b.WallDecal("title", "GATE", Side.North, 0, 2.9f, 3, 0.5f, "TRANSFER"); b.WallDecal("title", "LOFT", Side.South, 0, 2.4f, 4, 0.5f, "NO SMOKING");
            return b.Finish();
        }
    }
}
