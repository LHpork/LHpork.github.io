using System;

namespace Outbreak.Simulation
{
    /// <summary>The training: eight rooms in a row, each for one thing. What to do in them is told by Match.StepTraining.</summary>
    public static class TrainingBlock
    {
        const SurfaceType Concrete = SurfaceType.Concrete, Metal = SurfaceType.Metal, Rubber = SurfaceType.Rubber, Plastic = SurfaceType.Plastic;

        public static LevelDef Build()
        {
            var b = new LevelBuilder("training", "ORIENTATION BLOCK"); const Zone Z = Zone.Training;
            b.Room("PUSH", "ORIENTATION", Z, RoomStyle.Gym, -4, 4, 0, 14, 0, 4, Rubber, Concrete, 0.35f);
            b.Room("CLIMB", "ASCENT", Z, RoomStyle.Gym, -5, 5, 14.4f, 24, 0, 9, Rubber, Concrete, 0.6f);
            b.Room("LEAP", "CROSSING", Z, RoomStyle.Industrial, -5, 5, 24.4f, 38, 1, 10, Rubber, Concrete, 0.6f);
            b.Room("CRAWL", "DUCT", Z, RoomStyle.Duct, -0.55f, 0.55f, 38.4f, 44, 5, 6, Metal, Metal, 0.5f);
            b.Room("POWER", "PLANT ROOM", Z, RoomStyle.Industrial, -6, 6, 44.4f, 54, 2, 7, Concrete, Concrete, 0.45f);
            b.Room("QUIET", "LISTENING ROOM", Z, RoomStyle.Lab, -6, 6, 54.4f, 68, 2, 6.5f, Plastic, Plastic, 0.4f);
            b.Room("PEN", "PEN", Z, RoomStyle.Containment, 6.4f, 13, 55, 67.4f, 2, 6.5f, Concrete, Metal, 0.4f);
            b.Room("CARE", "FIRST AID", Z, RoomStyle.Lab, -6, 6, 68.4f, 79, 2, 6, Rubber, Plastic, 0.3f);
            b.Room("LEAVE", "DEPARTURE", Z, RoomStyle.Freight, -5, 5, 79.4f, 90, 2, 7, Concrete, Metal, 0.5f);
            b.Room("TRAM", "SERVICE LIFT", Z, RoomStyle.Industrial, -2.5f, 2.5f, 90.4f, 95, 2, 5.5f, SurfaceType.Grating, Metal, 0.3f);
            b.Link("PUSH", "CLIMB", 0, 2.6f, 2.8f); b.Link("CLIMB", "LEAP", 0, 2.6f, 2.6f, 5); b.Link("LEAP", "CRAWL", 0, 0.95f, 0.95f, 5.02f); b.Link("CRAWL", "POWER", 0, 0.95f, 0.95f, 5.02f);
            DeviceDef S(string from, string to, string name, float w = 2.4f, float h = 2.6f) { DeviceDef d = b.Door(b.Link(from, to, 0, w, h), DeviceKind.Shutter, name); d.breakable = false; return d; }
            S("POWER", "QUIET", "t_power"); S("QUIET", "CARE", "t_quiet"); S("CARE", "LEAVE", "t_care"); DeviceDef lift = b.Door(b.Link("LEAVE", "TRAM", 0, 3, 2.8f), DeviceKind.BlastDoor, "t_lift"); lift.breakable = false;
            DeviceDef glass = b.Door(b.Link("QUIET", "PEN", 61.2f, 9, 2.6f, 2.9f), DeviceKind.Pane, "t_glass"); glass.breakable = false;

            // 1: push off the floor. 2: up the pipes and shelves. 3: over the gap. 4: through the duct
            b.Rail("PUSH", -4, 7, -0.6f, 7, 0); b.Rail("PUSH", 0.6f, 10, 4, 10, 0); b.Prop("PUSH", "bench", -3.6f, 2, 90); b.Prop("PUSH", "lockers", 3.6f, 3, -90); b.Prop("PUSH", "crate", 3.2f, 5.6f, 15);
            b.Walk("CLIMB", -4.95f, 4.95f, 21, 24, 5, Metal, "platform", 0.25f); b.Block("CLIMB", "platform", -4.95f, -2.6f, 1.1f, 1.3f, 18, 20.2f, Metal); b.Block("CLIMB", "platform", -4.95f, -2.8f, 2.4f, 2.6f, 20, 22, Metal); b.Block("CLIMB", "platform", -4.95f, -3.2f, 3.7f, 3.9f, 17.6f, 19.6f, Metal); b.Pipe("CLIMB", new Vec3(2.4f, 0, 20.85f), new Vec3(2.4f, 6.4f, 20.85f), 0.07f); b.Pipe("CLIMB", new Vec3(3.2f, 0, 20.85f), new Vec3(3.2f, 6.4f, 20.85f), 0.07f); b.Ladder("CLIMB", 0, 20.92f, 0, 5.3f, 0); b.Prop("CLIMB", "cratebig", -3.4f, 16);
            b.Walk("LEAP", -4.95f, 4.95f, 24.45f, 28, 5, Metal, "platform", 0.25f); b.Walk("LEAP", -4.95f, 4.95f, 31.4f, 37.95f, 5, Metal, "platform", 0.25f); b.Rail("LEAP", -4.9f, 27.9f, -1.6f, 27.9f, 5); b.Rail("LEAP", 1.6f, 27.9f, 4.9f, 27.9f, 5); b.Pipe("LEAP", new Vec3(-3.4f, 7.1f, 25), new Vec3(-3.4f, 7.1f, 37.8f), 0.06f); b.Pipe("LEAP", new Vec3(3.4f, 7.1f, 25), new Vec3(3.4f, 7.1f, 37.8f), 0.06f); b.Ladder("LEAP", 0, 31.32f, 1, 5.3f, 0); b.Ladder("LEAP", 1.2f, 28.08f, 1, 5.3f, 180); b.Rail("LEAP", -4.9f, 34.4f, 4.9f, 34.4f, 5); b.FloorDecal("hazard", "LEAP", 0, 29.7f, 9.6f, 3);
            b.Walk("POWER", -2, 2, 44.45f, 46.6f, 5, SurfaceType.Grating); b.Ladder("POWER", 1.2f, 46.68f, 2, 5.3f, 180); b.Rail("POWER", -2, 46.55f, 0.6f, 46.55f, 5);
            // 5: a machine
            int g = b.NewGroup(); b.Prop("POWER", "generator", 0, 53.2f - 0.4f, 180); b.Prop("POWER", "shelf", -5.6f, 49, 90); b.Prop("POWER", "barrels", 4.8f, 47.4f); b.Prop("POWER", "pumpset", 4.8f, 51.6f, -90);
            DeviceDef sock = b.Device(DeviceKind.Socket, "gen_training_socket", "POWER", 0.62f, 0.86f, 52.2f, 180, Site09.SocketSize, g); sock.accepts = ItemKind.FuelCell; sock.label = "FUEL CELL"; b.Device(DeviceKind.Crank, "gen_training_crank", "POWER", -0.55f, 0.85f, 52.16f, 180, Site09.CrankSize, g).label = "CRANK"; b.Spot(SpotKind.Item, "POWER", -5.5f, 0.82f, 49, 90, "t_cell");
            // 6: something that listens
            b.Prop("QUIET", "labbench", -5.2f, 57.4f, 90); b.Prop("QUIET", "labisland", -1.4f, 62, 0); b.Prop("QUIET", "cart", 1.6f, 57, 30); b.Spot(SpotKind.Item, "QUIET", -5.2f, 1, 57, 0, "t_decoy"); b.Spot(SpotKind.Item, "QUIET", -5.2f, 1, 57.9f, 0, "t_bottle"); b.Spot(SpotKind.Alpha, "PEN", 9.6f, 0.9f, 65, 180); b.Prop("PEN", "tankbroken", 12, 57); b.Prop("PEN", "vine", 12.98f, 62, -90); b.Prop("PEN", "growth", 7.6f, 66.2f); b.Spot(SpotKind.Vantage, "PEN", 7.6f, 0.4f, 57.4f, 0, "t_lure"); b.Block("QUIET", "platform", 5.6f, 6, 2, 2.9f, 56.6f, 65.8f, Metal);
            // 7: somebody who needs help
            b.Prop("CARE", "bed", -5, 70.4f); b.Prop("CARE", "bed", -5, 73.4f); b.Prop("CARE", "gurney", 4.6f, 71.2f, 12); b.Prop("CARE", "lockers", 5.6f, 75.6f, -90); b.Prop("CARE", "sink", -5.7f, 76.4f, 90); b.Spot(SpotKind.Vantage, "CARE", 0.6f, 0.44f, 74, 180, "t_patient"); b.Spot(SpotKind.Item, "CARE", 4.4f, 0.92f, 70.6f, 0, "t_stabiliser");
            // 8: the way out
            b.Prop("LEAVE", "container", 3.6f, 84, 0); b.Prop("LEAVE", "cratestack", -4, 82, 0); DeviceDef lever = b.Device(DeviceKind.Lever, "t_call", "LEAVE", 2.1f, 1.25f, 89.88f, 180, Site09.LeverSize); lever.label = "CALL LIFT";
            b.level.extractions.Add(new ExtractionDef { name = "SERVICE LIFT", lever = lever.id, door = lift.id, inside = b["TRAM"].box, call = new Vec3(0, 2, 89), room = b["LEAVE"].id });
            for (int i = 0; i < 8; i++) b.Spot(SpotKind.Survivor, "PUSH", 0, 0.86f, 1.6f + i * 0.1f, 0); b.Spot(SpotKind.Spectate, "PUSH", 0, 3.4f, 1);

            foreach (string r in new[] { "PUSH", "CLIMB", "LEAP", "QUIET", "CARE", "LEAVE" }) b.Tubes(r, 2, 2, r == "CLIMB" || r == "LEAP" ? 16 : 11, LevelBuilder.Cold, true, -1, r == "CARE" ? 1 : -1); b.Tubes("POWER", 2, 1, 7, LevelBuilder.Warm, true, -1, 0); b.Light(LightKind.Lamp, "CRAWL", 0, 5.8f, 41, LevelBuilder.Amber, 3, 5, Circuit.Always); b.Light(LightKind.Bio, "PEN", 10, 3.2f, 58, LevelBuilder.Teal, 9, 8, Circuit.Always); b.Light(LightKind.Spot, "PEN", 9.6f, 6.2f, 62, LevelBuilder.Toxic, 14, 8, Circuit.Always, 0.3f); b.Light(LightKind.Beacon, "LEAVE", 0, 6, 89.4f, LevelBuilder.Amber, 12, 8, Circuit.Always); b.Tubes("TRAM", 1, 1, 10, LevelBuilder.White);
            string[] titles = { "PUSH", "CLIMB", "LEAP", "POWER", "QUIET", "CARE", "LEAVE" }, words = { "1  PUSH THE FLOOR BEHIND YOU", "2  HANDS HOLD. ARMS LIFT.", "3  LET GO AT THE TOP OF THE SWING", "5  MACHINES WANT BOTH HANDS", "6  IT HEARS YOU BEFORE IT SEES YOU", "7  NOBODY IS LOST UNTIL THEY TURN", "8  GO" }; for (int i = 0; i < titles.Length; i++) b.WallDecal("title", titles[i], Side.West, (b[titles[i]].box.min.z + b[titles[i]].box.max.z) / 2, 2.9f, 6, 0.55f, words[i]);
            return b.Finish();
        }
    }
}
