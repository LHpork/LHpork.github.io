using System;

namespace Outbreak.Simulation
{
    /// <summary>
    /// QUARANTINE SITE 09. Six areas around the Intake Hall, joined three times over: by corridors in a ring, by galleries and ducts above,
    /// and by the maintenance tunnels below. Every room has something to do in it and at least two ways out, unless it is a secret.
    /// </summary>
    public static class Site09
    {
        const SurfaceType Concrete = SurfaceType.Concrete, Metal = SurfaceType.Metal, Wet = SurfaceType.WetConcrete, Glass = SurfaceType.Glass, Ice = SurfaceType.Ice, Rubber = SurfaceType.Rubber, Chem = SurfaceType.Chemical, Organic = SurfaceType.Organic, Grate = SurfaceType.Grating, Plastic = SurfaceType.Plastic, Wood = SurfaceType.Wood;

        public static LevelDef Build()
        {
            var b = new LevelBuilder("site09", "QUARANTINE SITE 09");
            Rooms(b); Openings(b); Security(b); Labs(b); Containment(b); Tunnels(b); Reactor(b); Extraction(b); Machines(b); Secrets(b);
            Site09Story.Add(b); return b.Finish();
        }

        static void Rooms(LevelBuilder b)
        {
            const Zone S = Zone.Security, L = Zone.Labs, C = Zone.Containment, T = Zone.Tunnels, R = Zone.Reactor, X = Zone.Extraction;
            // 1. Security and Intake
            b.Room("HALL", "INTAKE HALL", S, RoomStyle.Intake, -9, 9, -8, 8, 0, 8, Concrete, Concrete, 0.7f);
            b.Room("OFFICE", "SECURITY OFFICE", S, RoomStyle.Office, 9.4f, 17, -9.2f, -2.4f, 0, 3.2f, Rubber, Concrete, 0.15f);
            b.Room("LOCKERS", "SUBJECT PROCESSING", S, RoomStyle.Office, 9.4f, 17, 2.4f, 8, 0, 3.2f, Rubber, Concrete, 0.25f);
            b.Room("DIRECTOR", "DIRECTOR", S, RoomStyle.Office, 9.4f, 17, -8, -1, 4, 7, Wood, Concrete, 0.1f);
            b.Room("BREAK", "BREAK ROOM", S, RoomStyle.Office, -14, -9.4f, 2.4f, 8, 0, 3, Rubber, Concrete, 0.15f);
            b.Room("SERVER", "SERVER ROOM", S, RoomStyle.Industrial, -14, -9.4f, -9.2f, -2.4f, 0, 3, Rubber, Concrete, 0.2f);
            b.Room("C_N", "NORTH PASSAGE", S, RoomStyle.Corridor, -2, 2, 8.4f, 14, 0, 3.2f);
            b.Room("C_W", "LAB AIRLOCK", S, RoomStyle.Corridor, -14, -9.4f, -2, 2, 0, 3.2f);
            b.Room("C_E", "EAST PASSAGE", S, RoomStyle.Corridor, 9.4f, 22, -2, 2, 0, 3.2f);
            b.Room("C_S", "SOUTH PASSAGE", S, RoomStyle.Corridor, -2.5f, 2.5f, -14, -8.4f, 0, 3.2f);
            b.Room("SE1", "SERVICE EAST", S, RoomStyle.Corridor, 2.9f, 22, -12.6f, -9.6f, 0, 3.2f);
            b.Room("SW1", "SERVICE WEST", S, RoomStyle.Corridor, -14, -2.9f, -12.6f, -9.6f, 0, 3.2f);
            // 2. Research laboratories
            b.Room("SPINE", "RESEARCH", L, RoomStyle.Lab, -18.4f, -14.4f, -14, 14, 0, 3.6f, Plastic, Plastic, 0.45f);
            b.Room("LAB_A", "CHEMISTRY", L, RoomStyle.Lab, -29, -18.8f, 4.4f, 14, 0, 3.6f, Plastic, Plastic, 0.3f);
            b.Room("LAB_B", "SPECIMEN STORAGE", L, RoomStyle.Cold, -29, -18.8f, -4, 4, 0, 3.6f, Ice, Metal, 0.35f);
            b.Room("LAB_C", "IMAGING", L, RoomStyle.Lab, -29, -18.8f, -14, -4.4f, 0, 6.5f, Plastic, Plastic, 0.45f);
            b.Room("LAB_D", "CULTIVATION", L, RoomStyle.Overgrown, -38, -29.4f, -6, 8, 0, 4.2f, Concrete, Concrete, 0.3f);
            b.Room("WARD", "UNLISTED WARD", L, RoomStyle.Containment, -38, -29.4f, -14, -6.4f, 0, 3, Concrete, Concrete, 0.3f).secret = true;
            // 3. Containment wing
            b.Room("PRE", "DECONTAMINATION", C, RoomStyle.Lab, -5, 5, 14.4f, 18, 0, 3.4f, Wet, Plastic, 0.4f);
            b.Room("NW1", "WEST APPROACH", C, RoomStyle.Corridor, -18.4f, -5.4f, 14.4f, 17.6f, 0, 3.2f);
            b.Room("NE1", "EAST APPROACH", C, RoomStyle.Corridor, 5.4f, 22, 14.4f, 17.6f, 0, 3.2f);
            b.Room("CELLS", "CELL BLOCK", C, RoomStyle.Containment, -12, 12, 18.4f, 32, 0, 8.5f, Concrete, Metal, 0.8f);
            string[] rows = { "1", "2", "3" }; float[] z0 = { 18.4f, 23, 27.8f }, z1 = { 22.6f, 27.4f, 32 };
            for (int i = 0; i < 3; i++)
            {
                b.Room("CW" + rows[i], "CELL W" + rows[i], C, RoomStyle.Cell, -16.4f, -12.4f, z0[i], z1[i], 0, 3.4f);
                b.Room("CE" + rows[i], "CELL E" + rows[i], C, RoomStyle.Cell, 12.4f, 16.4f, z0[i], z1[i], 0, 3.4f);
            }
            b.Room("OBS", "OBSERVATION", C, RoomStyle.Office, -16.4f, -12.4f, 18.4f, 32, 4, 7.2f, Rubber, Concrete, 0.2f);
            b.Room("CTRL", "CELL CONTROL", C, RoomStyle.Office, 12.4f, 16.4f, 18.4f, 32, 4, 7.2f, Rubber, Concrete, 0.2f);
            b.Room("ST_NW", "STAIRS WEST", C, RoomStyle.Industrial, -20.8f, -16.8f, 18, 27, 0, 7.2f);
            b.Room("ST_NE", "STAIRS EAST", C, RoomStyle.Industrial, 16.8f, 20.8f, 18, 27, 0, 7.2f);
            b.Room("ALPHA", "CHAMBER ZERO", C, RoomStyle.Containment, -7, 7, 32.4f, 40, 0, 7, Metal, Metal, 0.7f);
            // 4. Maintenance tunnels
            b.Room("T_HUB", "JUNCTION", T, RoomStyle.Tunnel, -5, 5, -5, 5, -4, -1.2f, Wet, Concrete, 0.5f);
            b.Room("T_W", "TUNNEL W", T, RoomStyle.Tunnel, -24, -5.4f, -1.2f, 1.2f, -4, -1.6f, Wet, Concrete, 0.55f);
            b.Room("T_E", "TUNNEL E", T, RoomStyle.Tunnel, 5.4f, 22, -1.2f, 1.2f, -4, -1.6f, Wet, Concrete, 0.55f);
            b.Room("T_N", "TUNNEL N", T, RoomStyle.Tunnel, -1.2f, 1.2f, 5.4f, 24, -4, -1.6f, Wet, Concrete, 0.55f);
            b.Room("T_S", "TUNNEL S", T, RoomStyle.Tunnel, -1.2f, 1.2f, -24, -5.4f, -4, -1.6f, Wet, Concrete, 0.55f);
            b.Room("T_WN", "WEST MAIN", T, RoomStyle.Tunnel, -26.8f, -24.4f, -30, 28.4f, -4, -1.6f, Concrete, Concrete, 0.55f);
            b.Room("T_NW", "NORTH MAIN", T, RoomStyle.Tunnel, -24, -8.4f, 26, 28.4f, -4, -1.6f, Concrete, Concrete, 0.55f);
            b.Room("T_SW", "SOUTH MAIN", T, RoomStyle.Tunnel, -24, -9.4f, -30, -27.6f, -4, -1.6f, Concrete, Concrete, 0.55f);
            b.Room("T_SE", "SOUTH MAIN E", T, RoomStyle.Tunnel, 9.4f, 30, -30, -27.6f, -4, -1.6f, Concrete, Concrete, 0.55f);
            b.Room("T_SEN", "EAST MAIN", T, RoomStyle.Tunnel, 30.4f, 32.8f, -30, -4.4f, -4, -1.6f, Wet, Concrete, 0.55f);
            b.Room("T_CELL", "DRAINAGE", T, RoomStyle.Tunnel, -8, 8, 24.4f, 34, -4, -1.4f, Wet, Concrete, 0.6f);
            b.Room("T_GEN", "SUBSTATION", T, RoomStyle.Industrial, -9, 9, -34, -24.4f, -4, -1, Concrete, Concrete, 0.4f);
            // Ducts
            b.Room("V1", "DUCT", S, RoomStyle.Duct, 13, 14.1f, -0.6f, 7, 4, 5, Metal, Metal, 0.5f);
            b.Room("V2", "DUCT", L, RoomStyle.Duct, -23.6f, -22.5f, -4, 9, 4, 5, Metal, Metal, 0.5f);
            b.Room("V3", "DUCT", L, RoomStyle.Duct, -34, -29.4f, -11.6f, -10.5f, 3.4f, 4.4f, Metal, Metal, 0.5f);
            // 5. Flooded reactor
            b.Room("REACTOR", "REACTOR", R, RoomStyle.Reactor, 22.4f, 44, -4, 18, -9, 9, Concrete, Concrete, 1f);
            b.Room("TURB", "TURBINE HALL", R, RoomStyle.Industrial, 22.4f, 36, -14, -4.4f, 0, 5.5f, Concrete, Concrete, 0.6f);
            b.Room("SUMP", "SUMP", R, RoomStyle.Tunnel, 44.4f, 50, -2, 3.2f, -9, -4.4f, Concrete, Concrete, 0.6f).secret = true;
            b.Room("HOIST", "SERVICE HOIST", R, RoomStyle.Industrial, 44.4f, 50, 4, 10, 0, 4.2f, Grate, Metal, 0.4f);
            // 6. Extraction
            b.Room("FREIGHT", "EXTRACTION", X, RoomStyle.Freight, -13, 13, -38, -14.4f, 0, 9, Concrete, Metal, 0.85f);
            b.Room("LOADO", "LOADING OFFICE", X, RoomStyle.Office, 13.4f, 20, -26, -18, 0, 3.2f, Rubber, Concrete, 0.2f);
            b.Room("SEC", "SERVICE SOUTH", X, RoomStyle.Corridor, 20.4f, 28, -22, -14.4f, 0, 3.2f);
            b.Room("SWC", "COLD PASSAGE", X, RoomStyle.Corridor, -18.4f, -14.4f, -21.6f, -14.4f, 0, 3.2f);
            b.Room("DOCK", "COLD DOCK", X, RoomStyle.Cold, -20, -13.4f, -34, -22, 0, 4.5f, Ice, Metal, 0.5f);
            b.Room("LIFT", "FREIGHT LIFT", X, RoomStyle.Industrial, -3.5f, 3.5f, -45, -38.4f, 0, 4.5f, Grate, Metal, 0.4f);
            b.Room("CAPSULE", "RAIL CAPSULE", X, RoomStyle.Industrial, -27, -20.4f, -31, -25, 0, 3.6f, Grate, Metal, 0.3f);
        }

        static void Openings(LevelBuilder b)
        {
            const DeviceKind Door = DeviceKind.Door, Shutter = DeviceKind.Shutter, Pane = DeviceKind.Pane, Vent = DeviceKind.VentCover;
            // Hall and the passages around it
            b.Link("HALL", "C_N", 0, 3, 2.7f); b.Link("HALL", "C_S", 0, 3.4f, 2.8f); b.Link("HALL", "C_E", 0, 3, 2.7f);
            b.Door(b.Link("HALL", "C_W", 0, 2.4f, 2.4f), Door, "door_airlock", true);
            b.Door(b.Link("HALL", "LOCKERS", 5.2f, 1.5f, 2.2f), Door, "door_lockers_hall", true);
            b.Door(b.Link("LOCKERS", "C_E", 13.2f, 1.5f, 2.2f), Door, "door_lockers_east", true, true);
            b.Door(b.Link("HALL", "OFFICE", -5.4f, 1.4f, 2.2f), Door, "door_office_hall", false, true);
            b.Door(b.Link("OFFICE", "C_E", 15.4f, 1.4f, 2.2f), Door, "door_office_east", true, true);
            b.Door(b.Link("OFFICE", "SE1", 13, 1.4f, 2.2f), Door, "door_office_south", true, true);
            b.Door(b.Link("HALL", "BREAK", 5.2f, 1.4f, 2.2f), Door, "door_break_hall", true, true); b.Door(b.Link("BREAK", "SPINE", 5.6f, 1.4f, 2.2f), Door, "door_break_labs", true, true);
            b.Door(b.Link("C_W", "SERVER", -11.8f, 1.3f, 2.2f), Door, "door_server_north", true, true); b.Door(b.Link("SERVER", "SW1", -11.8f, 1.3f, 2.2f), Door, "door_server_south", true, true);
            b.Link("HALL", "DIRECTOR", -3, 1.4f, 2.2f, 4);
            b.Door(b.Link("HALL", "OFFICE", -8 + 0.95f, 1.5f, 1.2f, 1), Pane, "pane_office");
            b.Link("DIRECTOR", "V1", 13.55f, 0.9f, 0.9f, 4.05f); b.Shaft("V1", "LOCKERS", 13.55f, 5.8f, 0.95f, 1.1f);
            b.Link("C_S", "SE1", -11.1f, 2.4f, 2.6f); b.Link("C_S", "SW1", -11.1f, 2.4f, 2.6f);
            b.Door(b.Link("SW1", "SPINE", -11.1f, 2, 2.4f), Door, "door_labs_south", true); b.Door(b.Link("C_W", "SPINE", 0, 2.4f, 2.4f), Door, "door_labs", true);
            // Labs
            b.Door(b.Link("SPINE", "LAB_A", 9.4f, 1.6f, 2.3f), Door, "door_chem", true, true); b.Door(b.Link("SPINE", "LAB_B", 0, 1.6f, 2.3f), Door, "door_cold", false, true); b.Door(b.Link("SPINE", "LAB_C", -8.6f, 1.8f, 2.3f), Door, "door_imaging", true, true);
            b.Door(b.Link("SPINE", "LAB_A", 6.4f, 2, 1.1f, 1.1f), Pane, "pane_chem"); b.Door(b.Link("SPINE", "LAB_C", -5.9f, 1.8f, 1.1f, 1.1f), Pane, "pane_imaging");
            b.Door(b.Link("LAB_A", "LAB_B", -26, 1.4f, 2.2f), Door, "door_chem_cold", true, true);
            b.Door(b.Link("LAB_B", "LAB_C", -21, 1.4f, 2.2f), Door, "door_cold_imaging", true, true);
            b.Link("LAB_A", "LAB_D", 6.2f, 2, 2.4f); b.Door(b.Link("LAB_B", "LAB_D", -2, 1.6f, 2.3f), Door, "door_cold_cult", true, true);
            b.Door(b.Link("LAB_D", "WARD", -36.4f, 0.9f, 0.8f), Vent, "vent_ward");
            b.Link("LAB_C", "V3", -11.05f, 0.9f, 0.9f, 3.45f); b.Shaft("V3", "WARD", -33, -11.05f, 1, 0.95f);
            b.Link("LAB_C", "V2", -23.05f, 0.9f, 0.9f, 4.05f); b.Shaft("V2", "LAB_B", -23.05f, -2, 0.95f, 1.2f); b.Shaft("V2", "LAB_A", -23.05f, 7.6f, 0.95f, 1.2f);
            // Containment
            b.Door(b.Link("C_N", "PRE", 0, 2.4f, 2.6f), Shutter, "shutter_decon", true, true);
            b.Door(b.Link("PRE", "CELLS", 0, 3, 2.8f), Shutter, "shutter_cells", false, true);
            b.Link("SPINE", "NW1", -16.4f, 2.4f, 2.6f); b.Door(b.Link("NW1", "PRE", 16.2f, 1.8f, 2.4f), Door, "door_decon_west", true, true); b.Door(b.Link("PRE", "NE1", 16.2f, 1.8f, 2.4f), Door, "door_decon_east", true, true);
            b.Link("NW1", "ST_NW", -17.6f, 1.4f, 2.4f); b.Link("NE1", "ST_NE", 17.7f, 1.6f, 2.4f);
            b.Link("ST_NW", "OBS", 26, 1.6f, 2.3f, 4); b.Link("ST_NE", "CTRL", 26, 1.6f, 2.3f, 4);
            b.Door(b.Link("OBS", "CELLS", 25.4f, 1.8f, 2.3f, 4), Door, "door_obs", true, true); b.Door(b.Link("CTRL", "CELLS", 25.4f, 1.8f, 2.3f, 4), Door, "door_ctrl", true, true);
            b.Door(b.Link("OBS", "CELLS", 21, 3.4f, 1.2f, 5), Pane, "pane_obs1"); b.Door(b.Link("OBS", "CELLS", 29.6f, 3.4f, 1.2f, 5), Pane, "pane_obs2");
            b.Door(b.Link("CTRL", "CELLS", 21, 3.4f, 1.2f, 5), Pane, "pane_ctrl1"); b.Door(b.Link("CTRL", "CELLS", 29.6f, 3.4f, 1.2f, 5), Pane, "pane_ctrl2");
            float[] cz = { 20.5f, 25.2f, 29.9f };
            for (int i = 0; i < 3; i++)
            {
                b.Door(b.Link("CW" + (i + 1), "CELLS", cz[i], 1.8f, 2.4f), Door, "cell_w" + (i + 1), i != 1, false, true, true); b.Door(b.Link("CE" + (i + 1), "CELLS", cz[i], 1.8f, 2.4f), Door, "cell_e" + (i + 1), i != 2, false, true, true);
            }
            b.Link("CW1", "CW2", -14.4f, 1.2f, 1.3f, 0);      // broken through
            b.Door(b.Link("CELLS", "ALPHA", 0, 4, 3.4f), Shutter, "shutter_alpha", false, false, false);
            b.Door(b.Link("CELLS", "ALPHA", -4.7f, 3, 2.6f, 0.9f), Pane, "pane_alpha1"); b.Door(b.Link("CELLS", "ALPHA", 4.7f, 3, 2.6f, 0.9f), Pane, "pane_alpha2");
            b.Shaft("CELLS", "T_CELL", -5.3f, 28.7f); b.Door(b.Shaft("ALPHA", "T_CELL", 4.7f, 33.2f, 1.4f, 1.3f), Shutter, "hatch_alpha", false, false, false).travel = new Vec3(-1.3f, 0, 0);
            // Tunnels
            b.Link("T_HUB", "T_W", 0, 2, 2.2f); b.Link("T_HUB", "T_E", 0, 2, 2.2f); b.Link("T_HUB", "T_N", 0, 2, 2.2f); b.Link("T_HUB", "T_S", 0, 2, 2.2f);
            b.Link("T_W", "T_WN", 0, 2, 2.2f); b.Link("T_WN", "T_NW", 27.2f, 2, 2.2f); b.Link("T_NW", "T_CELL", 27.2f, 2, 2.2f); b.Link("T_N", "T_CELL", 0, 2, 2.2f);
            b.Link("T_WN", "T_SW", -28.8f, 2, 2.2f); b.Link("T_SW", "T_GEN", -28.8f, 2, 2.2f); b.Link("T_GEN", "T_SE", -28.8f, 2, 2.2f); b.Link("T_S", "T_GEN", 0, 2, 2.2f);
            b.Link("T_SE", "T_SEN", -28.8f, 2, 2.2f); b.Link("T_SEN", "REACTOR", 31.6f, 2, 2.2f, -4); b.Link("T_E", "REACTOR", 0, 2, 2.2f, -4);
            b.Shaft("HALL", "T_HUB", 4.1f, 3.6f); b.Shaft("LAB_B", "T_W", -21.4f, 0.3f); b.Shaft("LAB_A", "T_WN", -25.6f, 11.6f); b.Shaft("LAB_C", "T_WN", -25.6f, -12.4f);
            b.Shaft("FREIGHT", "T_GEN", 6.7f, -31.4f); b.Shaft("TURB", "T_SEN", 31.6f, -11.2f);
            // Reactor
            b.Link("C_E", "REACTOR", 0, 3, 2.8f); b.Link("NE1", "REACTOR", 16, 2.4f, 2.6f); b.Door(b.Link("TURB", "REACTOR", 28, 2.4f, 2.6f), Shutter, "shutter_turbine", true, true);
            b.Link("SE1", "TURB", -11.1f, 2.4f, 2.6f); b.Link("REACTOR", "SUMP", 0.6f, 1.6f, 1.6f, -8.6f);
            b.Door(b.Link("REACTOR", "HOIST", 7, 3.4f, 3.2f), DeviceKind.BlastDoor, "exit_hoist", false, false, false);
            // Extraction
            b.Link("C_S", "FREIGHT", 0, 3.6f, 3); b.Door(b.Link("FREIGHT", "LOADO", -24, 1.5f, 2.2f), Door, "door_loading", true, true); b.Link("LOADO", "SEC", -20.2f, 1.6f, 2.3f); b.Link("SEC", "TURB", 25, 2.2f, 2.5f);
            b.Door(b.Link("FREIGHT", "LOADO", -20.4f, 2.6f, 1.1f, 1.1f), Pane, "pane_loading");
            b.Link("SPINE", "SWC", -16.4f, 2.4f, 2.6f); b.Link("SWC", "DOCK", -16.4f, 2.2f, 2.5f); b.Door(b.Link("DOCK", "FREIGHT", -26, 2.6f, 2.6f), Shutter, "shutter_dock", true, true);
            b.Door(b.Link("FREIGHT", "LIFT", 0, 6, 4), DeviceKind.BlastDoor, "exit_lift", false, false, false);
            b.Door(b.Link("CAPSULE", "DOCK", -28, 3, 2.8f), DeviceKind.BlastDoor, "exit_capsule", false, false, false);
        }

        static void Security(LevelBuilder b)
        {
            // The hall: the great tank in the middle, a gallery on three sides, the ramp up to it.
            b.Prop("HALL", "bigtank", 0, 0);
            b.Pipe("HALL", new Vec3(-0.9f, 6.1f, 0), new Vec3(-0.9f, 8, 0), 0.16f); b.Pipe("HALL", new Vec3(0.9f, 6.1f, 0), new Vec3(0.9f, 8, 0), 0.16f);
            b.Walk("HALL", -9, 9, 5.2f, 8, 4); b.Walk("HALL", -9, -6.2f, -8, 5.2f, 4); b.Walk("HALL", 6.2f, 9, -8, 5.2f, 4); b.Walk("HALL", 2.5f, 6.2f, 2.8f, 5.2f, 4);
            b.Ramp("HALL", new Vec3(-6, 0, 4), new Vec3(2.5f, 4, 4), 2.3f);
            b.Rail("HALL", -6.2f, 5.2f, -0.2f, 5.2f, 4); b.Rail("HALL", -6.2f, -8, -6.2f, 5.2f, 4); b.Rail("HALL", 6.2f, -8, 6.2f, 2.8f, 4); b.Rail("HALL", 2.6f, 2.8f, 6.2f, 2.8f, 4);
            foreach (float px in new[] { -6.4f, 6.4f }) foreach (float pz in new[] { -5.2f, 1.6f }) b.Block("HALL", "column", px - 0.25f, px + 0.25f, 0, 8, pz - 0.25f, pz + 0.25f, Concrete);
            b.Prop("HALL", "reception", 0, -4.6f, 180); b.Prop("HALL", "chair", 0.5f, -3.6f, 20); b.Prop("HALL", "chair", -1.2f, -3.4f, 200);
            b.Prop("HALL", "scanner", -2.6f, -7.2f); b.Prop("HALL", "scanner", 2.6f, -7.2f); b.Prop("HALL", "turnstile", 0, -6.9f);
            b.Prop("HALL", "gurney", -4.4f, 1.2f, 35); b.Prop("HALL", "cartdown", 3.6f, -1.6f, 70); b.Prop("HALL", "barricade", 3.2f, 6.4f, 15); b.Prop("HALL", "bench", -8.6f, -3.4f, 90); b.Prop("HALL", "bench", 8.6f, -3, 90); b.Prop("HALL", "planter", -8.4f, 3.2f, 90); b.Prop("HALL", "vending", 8.4f, 7.4f, 180);
            b.Prop("HALL", "sofa", -7.6f, 6.9f, 180, 4); b.Prop("HALL", "cratestack", 7.2f, -6.8f, 20, 4); b.Prop("HALL", "desk", -7.8f, -6.6f, 90, 4); b.Prop("HALL", "growth", -8.2f, 7.2f, 10); b.Prop("HALL", "vine", -8.98f, 1.9f, 90, 0.2f);
            b.Tray("HALL", -9, 9, -3.4f, -2.8f, 6.9f); b.Tray("HALL", -4.3f, -3.7f, -8, 8, 6.9f); b.Tray("HALL", 3.7f, 4.3f, -8, 8, 6.9f);
            b.Pipe("HALL", new Vec3(-8.85f, 0, -7.85f), new Vec3(-8.85f, 7.9f, -7.85f), 0.09f); b.Pipe("HALL", new Vec3(8.8f, 0, 1.9f), new Vec3(8.8f, 3.85f, 1.9f), 0.09f); b.Pipe("HALL", new Vec3(8.85f, 4, -3.9f), new Vec3(8.85f, 7.9f, -3.9f), 0.09f); b.Pipe("HALL", new Vec3(-4f, 4, 7.85f), new Vec3(-4f, 7.9f, 7.85f), 0.07f);
            b.Ladder("HALL", 4.1f, 4.36f, -4, 0.9f, 0);
            for (int i = -1; i <= 1; i += 2) for (int j = -1; j <= 1; j++) b.Light(LightKind.Spot, "HALL", i * 5.2f, 7.8f, j * 5.4f, LevelBuilder.Cold, j == 0 && i == 1 ? 0 : 130, 16, Circuit.Mains, i == -1 && j == 1 ? 0.6f : 0);
            b.Light(LightKind.Bio, "HALL", 0, 3, 0, LevelBuilder.Teal, 60, 12, Circuit.Always);
            b.Light(LightKind.Tube, "HALL", 7.6f, 3.84f, -3, LevelBuilder.Cold, 22, 7); b.Light(LightKind.Tube, "HALL", -7.6f, 3.84f, -3, LevelBuilder.Cold, 22, 7, Circuit.Mains, 0.5f); b.Light(LightKind.Tube, "HALL", 0, 3.84f, 6.8f, LevelBuilder.Cold, 22, 7, Circuit.Mains, 0, null, 1.4f, 90);
            b.Emergency("HALL", -8.9f, 3, 0, 90, null, 40); b.Emergency("HALL", 8.9f, 3, -7.4f, -90, null, 40); b.Emergency("HALL", 0, 7.4f, 7.9f, 180, LevelBuilder.Amber, 70); b.Emergency("HALL", 0, 7.4f, -7.9f, 0, null, 70);
            b.WallDecal("title", "HALL", Side.North, 0, 6.6f, 7, 1.6f, "SITE 09"); b.WallDecal("arrow", "HALL", Side.West, -2.6f, 3.1f, 1.6f, 0.4f, "< RESEARCH"); b.WallDecal("arrow", "HALL", Side.East, -2.5f, 3.1f, 1.6f, 0.4f, "REACTOR >"); b.WallDecal("arrow", "HALL", Side.North, 2.7f, 3.1f, 1.8f, 0.4f, "CONTAINMENT ^"); b.WallDecal("arrow", "HALL", Side.South, 3.1f, 3.1f, 1.7f, 0.4f, "EXTRACTION v");
            b.WallDecal("handprints", "HALL", Side.West, -5.6f, 1.2f, 1.4f, 1.1f); b.FloorDecal("bloodtrail", "HALL", -2.8f, 1.6f, 1.6f, 4, 40); b.FloorDecal("stain", "HALL", 1, 2.4f, 2.6f, 2.6f); b.FloorDecal("hazardring", "HALL", 0, 0, 4.6f, 4.6f);
            // Passages
            b.Tubes("C_N", 1, 2, 20, null, false, -1, 1); b.Tubes("C_W", 2, 1, 18); b.Tubes("C_E", 4, 1, 20, null, true, 2, 1); b.Tubes("C_S", 1, 2, 22, null, false, 0); b.Tubes("SE1", 5, 1, 20, null, true, 1, 3); b.Tubes("SW1", 3, 1, 20, null, true, 2, 0);
            foreach ((string r, float x, float z, float yaw) in new[] { ("C_N", -1.95f, 11f, 90f), ("C_W", -11.7f, 1.95f, 180f), ("C_E", 18.5f, 1.95f, 180f), ("C_S", 2.45f, -13.2f, -90f), ("SE1", 12.5f, -9.65f, 180f), ("SW1", -8f, -12.55f, 0f) }) b.Emergency(r, x, 2.6f, z, yaw);
            b.Prop("C_E", "barrels", 20.8f, 1.2f, 30); b.Prop("C_E", "gurney", 11.4f, -1.4f, 88); b.Prop("SE1", "cratestack", 9.6f, -10.2f, 5); b.Prop("SE1", "cart", 17.4f, -12, 12); b.Prop("SW1", "rubble", -7.4f, -10.3f, 40); b.Prop("SW1", "barrel", -13.4f, -12); b.Prop("C_S", "bin", -2.1f, -9); b.Prop("C_N", "gurney", -1.4f, 12.4f, 4);
            b.Tray("C_E", 9.4f, 22, 1.2f, 1.7f, 2.85f); b.Tray("SE1", 2.9f, 22, -12.4f, -12, 2.85f); b.Pipe("SW1", new Vec3(-14, 2.9f, -9.85f), new Vec3(-2.9f, 2.9f, -9.85f), 0.09f);
            b.FloorDecal("lane", "C_E", 15.7f, 0, 12, 0.25f); b.WallDecal("bloodsmear", "C_E", Side.South, 11.6f, 1.1f, 1.8f, 1.1f); b.WallDecal("claws", "C_N", Side.West, 10.2f, 1.6f, 1.1f, 1.1f); b.WallDecal("warning", "C_N", Side.East, 11.6f, 1.7f, 0.7f, 0.9f, "BIOHAZARD"); b.WallDecal("poster", "SE1", Side.North, 6.2f, 1.6f, 0.7f, 1, "REPORT ALL BITES");
            // Office, with the sample vault and the security terminals
            b.Prop("OFFICE", "console", 10.3f, -4, 90); b.Prop("OFFICE", "monitors", 13, -2.45f, 180); b.Prop("OFFICE", "desk", 14.6f, -6.2f, 0); b.Prop("OFFICE", "chair", 14.4f, -5.3f, 190); b.Prop("OFFICE", "lockers", 10.4f, -8.9f, 0); b.Prop("OFFICE", "rack", 16.5f, -3.4f, -90);
            b.Tubes("OFFICE", 2, 2, 17, null, true, 3); b.Emergency("OFFICE", 16.95f, 2.6f, -6, -90); b.Light(LightKind.Screen, "OFFICE", 13, 1.6f, -2.8f, new Vec3(0.4f, 0.8f, 1), 5, 5, Circuit.Always, 0, new Vec3(0, 0, -1));
            // Subject processing: where the survivors wake up
            b.Prop("LOCKERS", "bench", 12, 3.4f); b.Prop("LOCKERS", "bench", 15, 3.2f); b.Prop("LOCKERS", "lockers", 10.9f, 7.72f, 180); b.Prop("LOCKERS", "lockers", 15.8f, 7.72f, 180); b.Prop("LOCKERS", "sink", 16.75f, 4, -90); b.Prop("LOCKERS", "gurney", 10.2f, 3.6f, 5);
            b.Pipe("LOCKERS", new Vec3(12.9f, 0, 5.8f), new Vec3(12.9f, 4.1f, 5.8f), 0.07f); b.Tubes("LOCKERS", 2, 2, 17, null, true, -1, 2); b.Emergency("LOCKERS", 9.45f, 2.6f, 3.4f, 90);
            b.WallDecal("poster", "LOCKERS", Side.East, 6.8f, 1.6f, 0.7f, 1, "YOU ARE SAFE HERE"); b.WallDecal("number", "LOCKERS", Side.North, 13.4f, 2, 1.4f, 0.8f, "PROCESSING");
            for (int i = 0; i < 8; i++) b.Spot(SpotKind.Survivor, "LOCKERS", 11f + i % 4 * 1.7f, 0.9f, 4.7f + i / 4 * 1.7f, 180);
            b.Prop("DIRECTOR", "desk", 14.6f, -4.6f, -90); b.Prop("DIRECTOR", "chair", 15.6f, -4.6f, -90); b.Prop("DIRECTOR", "sofa", 11.4f, -7.4f, 0); b.Prop("DIRECTOR", "shelf", 16.7f, -2.4f, -90); b.Prop("DIRECTOR", "planter", 10, -1.4f, 0);
            b.Light(LightKind.Lamp, "DIRECTOR", 14.6f, 5.3f, -5.1f, LevelBuilder.Warm, 14, 5); b.Tubes("DIRECTOR", 1, 1, 9, LevelBuilder.Warm); b.Emergency("DIRECTOR", 13, 2.5f, -7.95f, 0);
            b.Prop("BREAK", "vending", -13.4f, 3.2f, 90); b.Prop("BREAK", "sofa", -10.1f, 7.4f, 180); b.Prop("BREAK", "desk", -11.6f, 4.4f, 12); b.Prop("BREAK", "chair", -11.7f, 3.6f, -30); b.Prop("BREAK", "chair", -12.9f, 6.9f, 100); b.Prop("BREAK", "bin", -9.8f, 2.8f); b.Tubes("BREAK", 1, 1, 15, LevelBuilder.Warm, true, -1, 0); b.Emergency("BREAK", -9.45f, 2.5f, 3.4f, -90); b.Light(LightKind.Screen, "BREAK", -12.8f, 1.2f, 3.2f, new Vec3(1, 0.5f, 0.3f), 4, 4, Circuit.Always, 0.3f, Vec3.Right);
            for (int i = 0; i < 4; i++) { b.Prop("SERVER", "rack", -13.4f, -8.4f + i * 1.15f, 90); if (i < 3) b.Prop("SERVER", "rack", -10, -7.6f + i * 1.15f, -90); }
            b.Tubes("SERVER", 1, 2, 9, null, false, 0); b.Light(LightKind.Screen, "SERVER", -12.7f, 1.2f, -6.4f, new Vec3(0.2f, 0.9f, 1), 5, 5, Circuit.Always, 0.2f, Vec3.Right); b.Emergency("SERVER", -9.45f, 2.5f, -3.2f, -90);
        }

        static void Labs(LevelBuilder b)
        {
            b.Tubes("SPINE", 1, 7, 26, null, false, 2, 4); foreach (float z in new[] { -13.5f, -3.4f, 4.2f, 13.4f }) b.Emergency("SPINE", -14.45f, 2.8f, z, -90);
            b.Prop("SPINE", "gurney", -17.6f, 11.6f, 3); b.Prop("SPINE", "cart", -15, 2.6f, 80); b.Prop("SPINE", "cartdown", -17.6f, -3.4f, 20); b.Prop("SPINE", "planter", -18, 3, 90); b.Prop("SPINE", "bench", -14.8f, -5, 90); b.Prop("SPINE", "barricade", -16.8f, -12.6f, -14);
            b.Tray("SPINE", -18.2f, -17.6f, -14, 14, 3.2f); b.FloorDecal("lane", "SPINE", -16.4f, 0, 0.25f, 26); b.FloorDecal("bloodtrail", "SPINE", -16, 8, 1.2f, 5, 4); b.WallDecal("handprints", "SPINE", Side.East, 8.8f, 1.1f, 1.4f, 1); b.WallDecal("arrow", "SPINE", Side.East, -2.6f, 2.7f, 1.4f, 0.35f, "INTAKE"); b.WallDecal("number", "SPINE", Side.West, 11.4f, 2, 1.2f, 0.7f, "LAB A"); b.WallDecal("number", "SPINE", Side.West, 1.9f, 2, 1.2f, 0.7f, "LAB B"); b.WallDecal("number", "SPINE", Side.West, -10.6f, 2, 1.2f, 0.7f, "LAB C");
            // Chemistry: the synthesizer stands here
            b.Prop("LAB_A", "labisland", -22.4f, 11.2f, 90); b.Prop("LAB_A", "labbench", -20.4f, 13.55f, 180); b.Prop("LAB_A", "hood", -28.5f, 9.4f, 90); b.Prop("LAB_A", "hood", -28.5f, 11.5f, 90); b.Prop("LAB_A", "fridge", -19.2f, 11.9f, -90); b.Prop("LAB_A", "shelf", -21, 4.7f, 0); b.Prop("LAB_A", "chair", -21.2f, 9.8f, 60); b.Prop("LAB_A", "cart", -26.4f, 7.2f, 25);
            b.Tubes("LAB_A", 3, 2, 22, null, true, 4, 1); b.Emergency("LAB_A", -28.95f, 2.8f, 13, 90); b.Emergency("LAB_A", -18.85f, 2.8f, 5, -90); b.FloorDecal("chemspill", "LAB_A", -24.6f, 9, 2.6f, 2, 30); b.Block("LAB_A", "puddle", -25.6f, -23.8f, -0.02f, 0.006f, 8.2f, 9.8f, Chem);
            b.Ladder("LAB_A", -23.05f, 8.25f, 0, 4.6f, 0); b.Light(LightKind.Spot, "LAB_A", -28, 1.5f, 10.4f, LevelBuilder.Toxic, 8, 5, Circuit.Always, 0, Vec3.Right); b.Ladder("LAB_A", -25.6f, 12.4f, -4, 0.8f, 0);
            // Cold storage
            for (int i = 0; i < 3; i++) b.Prop("LAB_B", "tank", -28.1f, -2.6f + i * 2.4f, 90); b.Prop("LAB_B", "tankbroken", -24.6f, 3, 0); b.Prop("LAB_B", "fridge", -19.3f, -2.6f, -90); b.Prop("LAB_B", "shelf", -20, 3.7f, 180); b.Prop("LAB_B", "cart", -24.8f, -0.6f, 60);
            b.Block("LAB_B", "mat", -22.4f, -18.8f, -0.02f, 0.012f, -1, 1, Rubber); b.Tubes("LAB_B", 3, 1, 20, new Vec3(0.6f, 0.86f, 1), true, -1, 2); b.Light(LightKind.Bio, "LAB_B", -28.1f, 1.5f, 0, LevelBuilder.Teal, 16, 7, Circuit.Always); b.Emergency("LAB_B", -20, 2.8f, -3.95f, 0); b.Ladder("LAB_B", -23.05f, -1.35f, 0, 4.6f, 0); b.Ladder("LAB_B", -21.4f, 1.06f, -4, 0.8f, 0);
            // Imaging: a glass chamber in the middle and a gallery along the west wall
            float cx = -23.4f, cz = -9.2f;
            b.Pane("LAB_C", "pane_cham_n", cx, 0.1f, cz + 2, 4, 2.9f, true); b.Pane("LAB_C", "pane_cham_w", cx - 2, 0.1f, cz, 4, 2.9f, false); b.Pane("LAB_C", "pane_cham_e", cx + 2, 0.1f, cz, 4, 2.9f, false); b.Pane("LAB_C", "pane_cham_s1", cx - 1.35f, 0.1f, cz - 2, 1.3f, 2.9f, true); b.Pane("LAB_C", "pane_cham_s2", cx + 1.35f, 0.1f, cz - 2, 1.3f, 2.9f, true);
            foreach (float sx in new[] { -2f, 2f }) foreach (float sz in new[] { -2f, 2f }) b.Block("LAB_C", "frame", cx + sx - 0.06f, cx + sx + 0.06f, 0, 3.1f, cz + sz - 0.06f, cz + sz + 0.06f, Metal);
            b.Block("LAB_C", "frame", cx - 2.06f, cx + 2.06f, 3, 3.12f, cz - 2.06f, cz + 2.06f, Metal); b.Prop("LAB_C", "scope", cx, cz + 0.4f, 180);
            b.Walk("LAB_C", -29, -26.6f, -14, -4.4f, 3.2f); b.Rail("LAB_C", -26.6f, -14, -26.6f, -6.8f, 3.2f); b.Ramp("LAB_C", new Vec3(-20.4f, 0, -5.3f), new Vec3(-26.6f, 3.2f, -5.3f), 1.5f); b.Prop("LAB_C", "console", -28.4f, -8.4f, 90, 3.2f); b.Prop("LAB_C", "desk", -19.9f, -13.4f, 180); b.Prop("LAB_C", "chair", -20, -12.5f, 10); b.Prop("LAB_C", "monitors", -19, -11.6f, -90); b.Prop("LAB_C", "crate", -23.9f, -13.4f, 14);
            b.Pipe("LAB_C", new Vec3(-23.8f, 1.3f, -4.55f), new Vec3(-23.8f, 6.4f, -4.55f), 0.08f); b.Light(LightKind.Spot, "LAB_C", cx, 2.95f, cz, LevelBuilder.White, 40, 7); b.Tubes("LAB_C", 2, 2, 30, null, true, 1); b.Emergency("LAB_C", -18.85f, 4.4f, -9.2f, -90, null, 26); b.WallDecal("claws", "LAB_C", Side.West, -6, 4.4f, 1.4f, 1.3f); b.Ladder("LAB_C", -25.6f, -11.64f, -4, 0.8f, 0);
            // Cultivation, overgrown
            foreach ((float x, float z, float y) in new[] { (-36.4f, 5.4f, 30f), (-31.2f, 0.4f, 70f), (-37, -1f, 10f), (-33.6f, -4.8f, 200f), (-34.2f, 2.2f, 120f) }) b.Prop("LAB_D", "growth", x, z, y);
            b.Prop("LAB_D", "growthwall", -37.98f, 2.4f, 90); b.Prop("LAB_D", "growthwall", -34, 7.98f, 180); b.Prop("LAB_D", "vine", -29.42f, 1.6f, -90); b.Prop("LAB_D", "labbench", -32, 5, 90); b.Prop("LAB_D", "tankbroken", -30.4f, -4.9f); b.Prop("LAB_D", "tank", -32.4f, -5.1f); b.Prop("LAB_D", "pod", -35.4f, -2.8f, 40); b.Prop("LAB_D", "pod", -36.6f, 1.2f, 90, 0, 1.2f);
            b.Block("LAB_D", "mat", -35, -31, -0.02f, 0.01f, -2.4f, 3.4f, Organic); b.Tubes("LAB_D", 2, 2, 14, LevelBuilder.Cold, true, 2, 1); b.Light(LightKind.Bio, "LAB_D", -36, 2, 2, LevelBuilder.Teal, 26, 8, Circuit.Always); b.Light(LightKind.Bio, "LAB_D", -32.5f, 1.4f, -4, LevelBuilder.Toxic, 14, 6, Circuit.Always); b.Emergency("LAB_D", -30, 3.2f, 7.95f, 180);
            b.Tray("LAB_D", -38, -29.4f, 3.6f, 4.1f, 3.7f);
        }

        static void Containment(LevelBuilder b)
        {
            b.Tubes("PRE", 3, 1, 22, null, true, -1, 1); b.Prop("PRE", "scanner", -2.4f, 16.2f, 90); b.Prop("PRE", "scanner", 2.4f, 16.2f, 90); b.Emergency("PRE", -4.95f, 2.9f, 17.4f, 90); b.WallDecal("warning", "PRE", Side.North, -2.6f, 1.8f, 0.8f, 1, "BIOSAFETY 5"); b.WallDecal("bloodsmear", "PRE", Side.North, 3, 1.1f, 1.6f, 1);
            b.Tubes("NW1", 4, 1, 19, null, true, 1, 2); b.Tubes("NE1", 5, 1, 19, null, true, 3, 0); b.Emergency("NW1", -11.6f, 2.6f, 14.45f, 0); b.Emergency("NE1", 12, 2.6f, 14.45f, 0); b.Emergency("NE1", 20, 2.6f, 17.55f, 180);
            b.Prop("NW1", "cratestack", -10, 17, 10); b.Prop("NW1", "growth", -14.2f, 17, 40, 0, 0.8f); b.Prop("NE1", "barrels", 9, 17, 0); b.Prop("NE1", "rubble", 14.4f, 15.1f, 70); b.Prop("NE1", "cart", 20.6f, 15.2f, 40); b.Pipe("NE1", new Vec3(5.4f, 2.9f, 14.65f), new Vec3(22, 2.9f, 14.65f), 0.1f); b.Pipe("NW1", new Vec3(-18.4f, 2.9f, 14.65f), new Vec3(-5.4f, 2.9f, 14.65f), 0.1f);
            foreach ((string r, float x0, float dir) in new[] { ("ST_NW", -20.8f, 1f), ("ST_NE", 20.8f, -1f) })
            {
                b.Ramp(r, new Vec3(x0 + dir, 0, 18.7f), new Vec3(x0 + dir, 4, 25), 1.9f); b.Walk(r, Math.Min(x0, x0 + 4 * dir), Math.Max(x0, x0 + 4 * dir), 25, 27, 4); b.Rail(r, x0 + 2.1f * dir, 25, x0 + 4 * dir, 25, 4);
                b.Light(LightKind.Tube, r, x0 + 3 * dir, 7.1f, 21, LevelBuilder.Cold, 24, 9); b.Emergency(r, x0 + 2 * dir, 6, 26.95f, 180); b.Pipe(r, new Vec3(x0 + 3.7f * dir, 0, 24.7f), new Vec3(x0 + 3.7f * dir, 7.1f, 24.7f), 0.09f);
                b.Prop(r, "barrel", x0 + 3.4f * dir, 26.4f);
            }
            // The cell block
            b.Walk("CELLS", -12, -9.4f, 18.4f, 32, 4); b.Walk("CELLS", 9.4f, 12, 18.4f, 32, 4); b.Walk("CELLS", -9.4f, 9.4f, 24.4f, 26.4f, 4);
            foreach (float x in new[] { -9.4f, 9.4f }) { b.Rail("CELLS", x, x < 0 ? 19.9f : 18.4f, x, 24.4f, 4); b.Rail("CELLS", x, 26.4f, x, 32, 4); }
            b.Rail("CELLS", -9.4f, 24.4f, -2.4f, 24.4f, 4); b.Rail("CELLS", 1.2f, 24.4f, 9.4f, 24.4f, 4); b.Rail("CELLS", -9.4f, 26.4f, 4.6f, 26.4f, 4);
            foreach (float x in new[] { -8.9f, 8.9f }) foreach (float z in new[] { 21, 29.6f }) b.Block("CELLS", "column", x - 0.2f, x + 0.2f, 0, 8.5f, z - 0.2f, z + 0.2f, Metal);
            b.Ladder("CELLS", -9.32f, 19.2f, 0, 4.9f, -90); b.Pipe("CELLS", new Vec3(9.3f, 0, 31.6f), new Vec3(9.3f, 8.4f, 31.6f), 0.1f); b.Prop("CELLS", "vine", 5.2f, 31.98f, 180, 0.2f);
            b.Prop("CELLS", "barricade", -3.4f, 20.2f, 8); b.Prop("CELLS", "barricade", 3, 21, -20); b.Prop("CELLS", "gurney", 6.2f, 23.6f, 70); b.Prop("CELLS", "cartdown", -6.6f, 23.4f, 30); b.Prop("CELLS", "growth", 6.8f, 30.6f, 0); b.Prop("CELLS", "growth", -7, 31, 90, 0, 1.2f); b.Prop("CELLS", "rubble", 1.8f, 29.4f, 15); b.Prop("CELLS", "cratebig", -2.4f, 30.6f, 6); b.Prop("CELLS", "console", 0, 23.2f, 180);
            b.Tray("CELLS", -12, 12, 20.6f, 21.2f, 7.4f); b.Tray("CELLS", -12, 12, 29.6f, 30.2f, 7.4f); b.Tray("CELLS", -0.3f, 0.3f, 18.4f, 32, 7.4f);
            foreach ((float x, float z, float p) in new[] { (-5f, 21f, 120f), (5f, 21f, 0f), (-5f, 29.4f, 90f), (5f, 29.4f, 130f) }) b.Light(LightKind.Spot, "CELLS", x, 8.3f, z, LevelBuilder.Cold, p, 15, Circuit.Mains, p == 90 ? 0.8f : 0);
            b.Light(LightKind.Beacon, "CELLS", -11.8f, 3.4f, 23, LevelBuilder.Amber, 14, 8, Circuit.Always); b.Light(LightKind.Beacon, "CELLS", 11.8f, 3.4f, 27.6f, LevelBuilder.Red, 14, 8, Circuit.Always); b.Emergency("CELLS", 0, 6.6f, 18.45f, 0, null, 80); b.Emergency("CELLS", -11.95f, 2.8f, 27.6f, 90, null, 24); b.Light(LightKind.Bio, "CELLS", 6.8f, 1.4f, 30.4f, LevelBuilder.Teal, 18, 7, Circuit.Always);
            b.FloorDecal("bloodtrail", "CELLS", 1, 26, 1.8f, 7, 172); b.WallDecal("title", "CELLS", Side.South, -6, 5.6f, 5, 1.1f, "CONTAINMENT"); b.WallDecal("claws", "CELLS", Side.South, 4.4f, 1.6f, 1.6f, 1.6f); b.FloorDecal("hazardband", "CELLS", 0, 31.4f, 4.4f, 0.8f); b.FloorDecal("stain", "CELLS", -4, 22.4f, 3, 3, 40);
            for (int i = 1; i <= 3; i++)
            {
                float z = i == 1 ? 20.5f : i == 2 ? 25.2f : 29.9f;
                b.Prop("CW" + i, "bed", -15.9f, z + 0.5f, 0); b.Prop("CE" + i, "bed", 15.9f, z + 0.5f, 0); b.Prop("CW" + i, "sink", -13.2f, z + (i == 1 ? -1.9f : 1.7f), i == 1 ? 0 : 180); b.Tubes("CW" + i, 1, 1, i == 2 ? 0 : 9, null, true, -1, i == 1 ? 0 : -1); b.Tubes("CE" + i, 1, 1, i == 1 ? 0 : 9, null, true, -1, i == 3 ? 0 : -1);
                b.WallDecal("number", "CELLS", Side.West, z + 1.5f, 1.9f, 0.7f, 0.7f, "W" + i); b.WallDecal("number", "CELLS", Side.East, z + 1.5f, 1.9f, 0.7f, 0.7f, "E" + i); b.WallDecal(i % 2 == 0 ? "tally" : "claws", "CW" + i, Side.West, z - 1, 1.2f, 1.2f, 0.9f); b.WallDecal("tally", "CE" + i, Side.East, z - 1.2f, 1.2f, 1.2f, 0.9f);
            }
            b.Prop("CE2", "growth", 14.4f, 26.8f, 20, 0, 0.8f); b.Light(LightKind.Bio, "CE2", 14.4f, 1.1f, 26.4f, LevelBuilder.Teal, 8, 5, Circuit.Always);
            foreach ((string r, float x, float s) in new[] { ("OBS", -12.9f, 1f), ("CTRL", 12.9f, -1f) })
            {
                b.Prop(r, "console", x, 21, 90 * -s + 180, 0); b.Prop(r, "console", x, 29.6f, 90 * -s + 180, 0); b.Prop(r, "rack", x - 3 * s, 19.2f, 90 * s); b.Prop(r, "chair", x - 1.1f * s, 21.3f, 90 * s); b.Prop(r, "desk", x - 2.6f * s, 30.2f, 90 * s); b.Tubes(r, 1, 3, 15, null, false, 1); b.Emergency(r, x - 3.45f * s, 2.6f, 24, 90 * s);
                b.Light(LightKind.Screen, r, x + 0.2f * s, 5.3f, 21, new Vec3(0.4f, 0.9f, 0.8f), 4, 4, Circuit.Always, 0.15f, new Vec3(-s, 0, 0));
            }
            // Chamber Zero
            b.Prop("ALPHA", "tankbroken", 0, 37.2f, 180, 0, 1.6f); b.Prop("ALPHA", "growthwall", -6.98f, 36, 90); b.Prop("ALPHA", "growthwall", 6.98f, 37.4f, -90); b.Prop("ALPHA", "growth", -4.8f, 38.6f, 40, 0, 1.3f); b.Prop("ALPHA", "growth", 4.6f, 38.8f, 160, 0, 1.2f); b.Prop("ALPHA", "pod", -2.6f, 38.9f); b.Prop("ALPHA", "pod", 2.4f, 39, 60);
            b.Pipe("ALPHA", new Vec3(-6.7f, 0, 32.7f), new Vec3(-6.7f, 6.9f, 32.7f), 0.12f); b.Tray("ALPHA", -7, 7, 35.6f, 36.2f, 6); b.Light(LightKind.Bio, "ALPHA", 0, 2.6f, 37.2f, LevelBuilder.Teal, 50, 11, Circuit.Always); b.Light(LightKind.Beacon, "ALPHA", 0, 6.4f, 33, LevelBuilder.Red, 30, 11, Circuit.Always); b.Light(LightKind.Spot, "ALPHA", -4, 6.8f, 35, LevelBuilder.Cold, 40, 10, Circuit.Mains, 0.85f);
            b.WallDecal("title", "ALPHA", Side.North, 0, 5.6f, 4, 1, "SUBJECT ZERO"); b.FloorDecal("bloodtrail", "ALPHA", 0, 34.4f, 2, 4, 0); b.Ladder("ALPHA", 4.7f, 33.91f, -4, 0.8f, 0); b.Ladder("CELLS", -5.3f, 29.46f, -4, 0.8f, 0);
            b.Spot(SpotKind.Alpha, "ALPHA", 0, 1, 34.8f, 180); b.Spot(SpotKind.Alpha, "ALPHA", -3, 1, 35, 180); b.Spot(SpotKind.Alpha, "ALPHA", 3, 1, 35.4f, 180);
        }

        static void Tunnels(LevelBuilder b)
        {
            void Run(string r, bool alongX, float from, float to, float side, float y) => b.Pipe(r, alongX ? new Vec3(from, y, side) : new Vec3(side, y, from), alongX ? new Vec3(to, y, side) : new Vec3(side, y, to), 0.11f);
            Run("T_W", true, -24, -5.4f, 1.02f, -1.95f); Run("T_E", true, 5.4f, 22, -1.02f, -1.95f); Run("T_N", false, 5.4f, 24, 1.02f, -1.95f); Run("T_S", false, -24, -5.4f, -1.02f, -1.95f); Run("T_WN", false, -30, 28.4f, -26.6f, -1.95f); Run("T_NW", true, -24, -8.4f, 28.2f, -1.95f); Run("T_SW", true, -24, -9.4f, -29.8f, -1.95f); Run("T_SE", true, 9.4f, 30, -27.8f, -1.95f); Run("T_SEN", false, -30, -4.4f, 32.6f, -1.95f);
            void Lamp(string r, float x, float z = 0, float p = 9, float flicker = 0) => b.Light(LightKind.Lamp, r, x, -1.75f, z, LevelBuilder.Warm, p, 7, Circuit.Mains, flicker);
            Lamp("T_W", -20); Lamp("T_W", -14, 0, 9, 0.6f); Lamp("T_W", -8); Lamp("T_E", 9); Lamp("T_E", 15, 0, 9, 0.7f); Lamp("T_E", 20); Lamp("T_N", 0, 8); Lamp("T_N", 0, 14, 0); Lamp("T_N", 0, 20, 9, 0.5f); Lamp("T_S", 0, -8); Lamp("T_S", 0, -15, 9, 0.8f); Lamp("T_S", 0, -21);
            for (int i = 0; i < 9; i++) Lamp("T_WN", -25.6f, -27 + i * 6.6f, i % 3 == 1 ? 0 : 9, i % 4 == 3 ? 0.6f : 0); Lamp("T_NW", -20, 27.2f); Lamp("T_NW", -12, 27.2f, 9, 0.6f); Lamp("T_SW", -20, -28.8f, 0); Lamp("T_SW", -13, -28.8f); for (int i = 0; i < 3; i++) Lamp("T_SE", 12.5f + i * 6.5f, -28.8f, i == 1 ? 0 : 9); for (int i = 0; i < 4; i++) Lamp("T_SEN", 31.6f, -26 + i * 6, i == 2 ? 0 : 9, i == 1 ? 0.7f : 0);
            // Junction: pipes across, a pump, places to squeeze through
            b.Prop("T_HUB", "pumpset", -3.4f, 3.4f, 45); b.Prop("T_HUB", "fusebox", 0, 0, 0, 0, 0.001f); foreach (float x in new[] { -2.6f, 2.6f }) foreach (float z in new[] { -2.6f, 2.6f }) b.Block("T_HUB", "column", x - 0.2f, x + 0.2f, -4, -1.2f, z - 0.2f, z + 0.2f, Concrete);
            b.Pipe("T_HUB", new Vec3(-5, -1.6f, -2.4f), new Vec3(5, -1.6f, -2.4f), 0.16f); b.Pipe("T_HUB", new Vec3(-5, -1.6f, 1.8f), new Vec3(5, -1.6f, 1.8f), 0.16f); b.Light(LightKind.Lamp, "T_HUB", -2.4f, -1.4f, -1, LevelBuilder.Warm, 16, 8); b.Light(LightKind.Lamp, "T_HUB", 3.4f, -1.4f, 2, LevelBuilder.Warm, 12, 7, Circuit.Mains, 0.4f); b.Emergency("T_HUB", 4.95f, 2.2f, -3.4f, -90); b.Prop("T_HUB", "barrel", 4.4f, -4.3f);
            // Obstacles that reward good arms: low gaps, things to leap over, half-shut hatches
            b.Block("T_W", "hatch", -11.2f, -11, -3.35f, -1.6f, -1.2f, 1.2f, Metal); b.Block("T_E", "hatch", 12, 12.2f, -4, -3.2f, -1.2f, 1.2f, Metal); b.Block("T_N", "hatch", -1.2f, 1.2f, -3.3f, -1.6f, 11, 11.2f, Metal); b.Block("T_N", "hatch", -1.2f, 1.2f, -4, -3.25f, 17, 17.2f, Metal); b.Block("T_S", "hatch", -1.2f, 0.2f, -4, -1.6f, -12.2f, -12, Metal); b.Block("T_S", "hatch", -0.2f, 1.2f, -4, -1.6f, -17.2f, -17, Metal);
            b.Prop("T_WN", "crate", -25.1f, 6, 20); b.Prop("T_WN", "rubble", -25.8f, -18, 80, 0, 0.8f); b.Prop("T_WN", "crate", -26.2f, 18, 5); b.Prop("T_SE", "barrels", 24, -29.3f); b.Prop("T_SEN", "crate", 31, -21); b.Prop("T_SW", "growth", -17.6f, -28.4f, 0, 0, 0.8f); b.Light(LightKind.Bio, "T_SW", -17.6f, -3, -28.5f, LevelBuilder.Teal, 8, 6, Circuit.Always);
            // Drainage
            foreach (float x in new[] { -4.4f, 4.4f }) b.Block("T_CELL", "column", x - 0.25f, x + 0.25f, -4, -1.4f, 28.6f, 29.1f, Concrete); b.Prop("T_CELL", "growth", 6.6f, 32.4f, 70); b.Prop("T_CELL", "growth", -6.6f, 32.6f, 170, 0, 1.2f); b.Prop("T_CELL", "pod", -2, 33.2f); b.Prop("T_CELL", "vine", 7.98f, 27, -90, 0, 0.7f); b.Light(LightKind.Bio, "T_CELL", 5.6f, -2.6f, 32, LevelBuilder.Teal, 18, 8, Circuit.Always); b.Light(LightKind.Bio, "T_CELL", -5, -2.6f, 32, LevelBuilder.Toxic, 12, 7, Circuit.Always); b.Light(LightKind.Lamp, "T_CELL", 0, -1.6f, 26, LevelBuilder.Warm, 13, 8, Circuit.Mains, 0.5f); b.Emergency("T_CELL", 0, 2.2f, 33.95f, 180);
            // Substation
            b.Prop("T_GEN", "rack", -8.5f, -25.2f, 90); b.Prop("T_GEN", "rack", -8.5f, -26.4f, 90); b.Prop("T_GEN", "rack", 8.5f, -25.4f, -90); b.Prop("T_GEN", "crate", 3, -33.4f, 10); b.Prop("T_GEN", "barrels", -7.9f, -32.8f, 20); foreach (float x in new[] { -4.6f, 4.6f }) b.Block("T_GEN", "column", x - 0.25f, x + 0.25f, -4, -1, -29.6f, -29.1f, Concrete);
            b.Tubes("T_GEN", 3, 1, 14, LevelBuilder.Warm, true, -1, 1, 0.1f); b.Emergency("T_GEN", 0, 2.4f, -33.95f, 0); b.Emergency("T_GEN", -8.95f, 2.4f, -31, 90); b.Ladder("T_GEN", 6.7f, -30.64f, -4, 0.8f, 0);
            b.WallDecal("arrow", "T_HUB", Side.West, 1.6f, 1.8f, 1, 0.3f, "RESEARCH"); b.WallDecal("arrow", "T_HUB", Side.East, -1.7f, 1.8f, 1, 0.3f, "REACTOR"); b.WallDecal("arrow", "T_HUB", Side.North, 1.8f, 1.8f, 1, 0.3f, "CELLS"); b.WallDecal("arrow", "T_HUB", Side.South, -1.8f, 1.8f, 1, 0.3f, "SUBSTATION");
        }

        static void Reactor(LevelBuilder b)
        {
            const string R = "REACTOR"; const float cx = 33.2f, cz = 7;
            // Upper level: solid ledges, then grating out to the core
            b.Block(R, "ledge", 22.4f, 25.4f, -0.4f, 0, -4, 18, Concrete); b.Block(R, "ledge", 25.4f, 44, -0.4f, 0, 15, 18, Concrete); b.Block(R, "ledge", 41, 44, -0.4f, 0, -4, 15, Concrete); b.Block(R, "ledge", 25.4f, 31, -0.4f, 0, -4, -1.5f, Concrete);
            b.Walk(R, 25.4f, 29, 6, 8, 0); b.Walk(R, 32.2f, 34.2f, 11.2f, 15, 0); b.Walk(R, 37.4f, 38.9f, 6, 8, 0);
            b.Walk(R, 29, 37.4f, 2.8f, 4.4f, 0); b.Walk(R, 29, 37.4f, 9.6f, 11.2f, 0); b.Walk(R, 29, 30.6f, 4.4f, 9.6f, 0); b.Walk(R, 35.8f, 37.4f, 4.4f, 9.6f, 0);
            b.Rail(R, 25.4f, -1.5f, 25.4f, 6, 0); b.Rail(R, 25.4f, 8, 25.4f, 15, 0); b.Rail(R, 25.4f, 15, 32.2f, 15, 0); b.Rail(R, 34.2f, 15, 41, 15, 0); b.Rail(R, 41, 8.6f, 41, 15, 0); b.Rail(R, 41, -4, 41, 5.4f, 0); b.Rail(R, 31, -4, 31, -1.5f, 0); b.Rail(R, 25.4f, -1.5f, 28.6f, -1.5f, 0);
            // The core, from the bottom of the pool to the roof
            for (int i = 0; i < 4; i++) { b.Solid(new Vec3(cx, 0, cz), new Vec3(2.5f, 9, 1.04f), Metal, 0, "core", b[R].id, Quat.FromYaw(i * Mathx.Pi / 4)); b.Solid(new Vec3(cx, 4.6f, cz), new Vec3(3, 0.35f, 1.25f), Metal, ColliderFlags.Climbable, "corering", b[R].id, Quat.FromYaw(i * Mathx.Pi / 4)); }
            // Lower ledges just above the water
            b.Block(R, "ledge", 22.4f, 25, -4.3f, -4, -4, 10, Wet); b.Block(R, "ledge", 25, 26.8f, -4.3f, -4, 7.6f, 10, Wet); b.Block(R, "ledge", 25, 36, -4.3f, -4, -4, -2, Wet); b.Block(R, "ledge", 40.4f, 44, -4.3f, -4, 10, 15, Wet);
            b.Ladder(R, 25.46f, 9, -4, 0.9f, -90); b.Ladder(R, 40.94f, 12, -5.8f, 0.9f, 90); b.Ladder(R, 29.4f, -1.44f, -4, 0.9f, 180); b.Ladder(R, 24.4f, 10.06f, -8.6f, -3.4f, 180);
            // Islands in the pool, some of which sink under a weight
            void Raft(string name, float x, float z, float s) { DeviceDef d = b.Device(DeviceKind.Platform, name, new Vec3(x, -5.35f, z), 0, new Vec3(s, 0.12f, s), b[R].id); d.travel = new Vec3(0, -0.9f, 0); b.level.solids.Add(new Solid { center = d.position, half = d.half, surface = Grate, flags = ColliderFlags.Moving, device = d.id, role = "raft", room = b[R].id }); }
            Raft("raft1", 27.6f, 4.6f, 0.9f); Raft("raft2", 29, 1.4f, 0.8f); Raft("raft3", 32.6f, 0.6f, 0.9f); Raft("raft4", 36.6f, 1.2f, 0.8f); Raft("raft5", 39.2f, 4, 0.9f); Raft("raft6", 39, 7.9f, 0.8f); Raft("raft7", 29, 12.6f, 0.9f); Raft("raft8", 32.8f, 13, 0.8f); Raft("raft9", 36.8f, 12.2f, 0.9f);
            b.Prop(R, "container", 38.6f, 14, 62); b.Prop(R, "turbine", 27.4f, 13.6f, 30); b.Prop(R, "cratebig", 36.6f, -1, 24); b.Prop(R, "barrels", 42.8f, 13.6f, 0, 5); b.Prop(R, "crate", 23.2f, 8.8f, 14, 5);
            b.Prop(R, "console", 23, 11, 90, 9); b.Prop(R, "cratestack", 42.9f, 16.8f, 190, 9); b.Prop(R, "barrel", 40.4f, 17.3f, 0, 9); b.Prop(R, "gurney", 24.2f, 4.4f, 20, 9); b.Prop(R, "pumpset", 43, -2.4f, -90, 9); b.Prop(R, "rack", 30.4f, 17.4f, 180, 9);
            // Overhead: the crane beam and its chains
            b.Block(R, "beam", 22.4f, 44, 6.6f, 6.95f, 1.8f, 2.2f, Metal, ColliderFlags.Climbable); b.Block(R, "beam", 22.4f, 44, 6.6f, 6.95f, 11.8f, 12.2f, Metal, ColliderFlags.Climbable); b.Pipe(R, new Vec3(27.4f, 6.6f, 2), new Vec3(27.4f, 0.9f, 2), 0.05f, true, "chain"); b.Pipe(R, new Vec3(39.6f, 6.6f, 7), new Vec3(39.6f, 1.2f, 7), 0.05f, true, "chain"); b.Block(R, "beam", 39.4f, 39.8f, 6.6f, 6.95f, 2.2f, 11.8f, Metal, ColliderFlags.Climbable);
            b.Pipe(R, new Vec3(22.6f, -9, 12.4f), new Vec3(22.6f, 8.9f, 12.4f), 0.14f); b.Pipe(R, new Vec3(43.8f, 0, 2.6f), new Vec3(43.8f, 8.9f, 2.6f), 0.14f);
            b.level.water.Add(new WaterVolume { min = new Vec3(22.4f, -9, -4), max = new Vec3(44.2f, -4.4f, 18), level = -5.5f }); b.level.water.Add(new WaterVolume { min = new Vec3(44.2f, -9, -2), max = new Vec3(50, -4.6f, 3.2f), level = -5.5f });
            foreach ((float x, float z, float y) in new[] { (33.2f, 4.2f, -2.5f), (33.2f, 9.8f, -2.5f), (30.4f, 7f, 2.6f), (36f, 7f, 2.6f) }) b.Light(LightKind.Bio, R, x, y, z, LevelBuilder.Teal, 55, 13, Circuit.Always);
            foreach ((float x, float z, float f) in new[] { (26f, 1f, 0f), (26f, 13f, 0f), (40.4f, 1f, 0.5f), (40.4f, 13f, 0f) }) b.Light(LightKind.Spot, R, x, 8.7f, z, LevelBuilder.Warm, 130, 18, Circuit.Mains, f);
            b.Light(LightKind.Lamp, R, 23.6f, -0.6f, 2, LevelBuilder.Warm, 16, 8); b.Light(LightKind.Lamp, R, 29, -0.6f, -3.4f, LevelBuilder.Warm, 14, 8, Circuit.Mains, 0.4f); b.Emergency(R, 22.45f, 12.4f, 3, 90, null, 60); b.Emergency(R, 43.95f, 12, 12.6f, -90, null, 60); b.Light(LightKind.Beacon, R, 43.9f, 3.9f, 7, LevelBuilder.Amber, 22, 10, Circuit.Always);
            b.WallDecal("title", R, Side.West, 7, 13.4f, 6, 1.3f, "REACTOR"); b.WallDecal("warning", R, Side.West, 3.2f, 10.9f, 0.9f, 1.1f, "HIGH VOLTAGE"); b.WallDecal("waterline", R, Side.South, 33, 4, 21, 1.4f); b.WallDecal("waterline", R, Side.North, 33, 4, 21, 1.4f);
            // Turbine hall
            b.Prop("TURB", "turbine", 28.6f, -9.8f, 90); b.Pipe("TURB", new Vec3(28.6f, 2.8f, -11), new Vec3(28.6f, 5.4f, -11), 0.2f); b.Pipe("TURB", new Vec3(28.6f, 2.8f, -8.6f), new Vec3(28.6f, 5.4f, -8.6f), 0.2f); b.Prop("TURB", "rack", 35.5f, -5.4f, -90); b.Prop("TURB", "crate", 23.2f, -5.2f, 30); b.Prop("TURB", "cart", 25, -6.2f, 100);
            b.Walk("TURB", 34, 36, -14, -7, 2.8f); b.Ladder("TURB", 33.92f, -13.2f, 0, 3.7f, 90); b.Rail("TURB", 34, -12.6f, 34, -7, 2.8f); b.Tray("TURB", 22.4f, 34, -5.6f, -5.1f, 4.7f); b.Light(LightKind.Spot, "TURB", 25.6f, 5.3f, -9, LevelBuilder.Warm, 70, 11); b.Light(LightKind.Spot, "TURB", 32.4f, 5.3f, -9, LevelBuilder.Warm, 70, 11, Circuit.Mains, 0.3f); b.Emergency("TURB", 29, 4.4f, -4.45f, 180, null, 34); b.WallDecal("warning", "TURB", Side.West, -6.4f, 1.9f, 0.8f, 1, "HEARING PROTECTION"); b.Ladder("TURB", 31.6f, -10.44f, -4, 0.8f, 0);
            b.Light(LightKind.Bio, "SUMP", 47.6f, -5.2f, 1, LevelBuilder.Teal, 14, 7, Circuit.Always); b.Block("SUMP", "ledge", 47.4f, 50, -9, -5, -2, 3.2f, Concrete); b.Prop("SUMP", "growth", 49.2f, 2.4f, 0, 4, 0.7f);
            b.Light(LightKind.Lamp, "HOIST", 47.2f, 4, 7, LevelBuilder.Amber, 24, 8, Circuit.Always);
        }

        static void Extraction(LevelBuilder b)
        {
            const string F = "FREIGHT";
            b.Prop(F, "container", -9.4f, -18.4f, 0); b.Prop(F, "container", -9.4f, -18.6f, 4, 2.6f); b.Prop(F, "containeropen", -6.2f, -32.6f, 90); b.Prop(F, "container", 9.6f, -34.6f, 90); b.Prop(F, "containeropen", 10.6f, -17.8f, 0); b.Prop(F, "hauler", 4.6f, -20.2f, 24); b.Prop(F, "forklift", -3.2f, -25.6f, -40); b.Prop(F, "cratebig", 1.4f, -28.4f, 12); b.Prop(F, "cratebig", 2.9f, -27.2f, -8); b.Prop(F, "cratestack", -11.8f, -29.8f, 90); b.Prop(F, "barrels", 12, -28.6f, 20); b.Prop(F, "crate", 0.2f, -17, 30); b.Prop(F, "barricade", -3, -33.8f, 6); b.Prop(F, "barricade", 3.4f, -34.4f, -9); b.Prop(F, "cratebig", 7, -26.8f, 80);
            b.Walk(F, -13, -10.6f, -38, -21.8f, 4); b.Walk(F, -10.6f, 10.6f, -38, -36, 5.2f); b.Walk(F, 10.6f, 13, -38, -26.6f, 4); b.Ramp(F, new Vec3(-11.8f, 4, -33), new Vec3(-11.8f, 5.2f, -36), 2.2f); b.Walk(F, -13, -10.6f, -38, -36, 5.2f); b.Rail(F, -10.6f, -36, -10.6f, -23.7f, 4); b.Rail(F, -10.4f, -36, 10.4f, -36, 5.2f); b.Rail(F, 10.6f, -35.8f, 10.6f, -28.3f, 4);
            b.Ladder(F, -10.54f, -23, 0, 4.9f, -90); b.Ladder(F, 10.54f, -27.6f, 0, 4.9f, 90); b.Pipe(F, new Vec3(12.8f, 0, -15), new Vec3(12.8f, 8.9f, -15), 0.12f);
            b.Block(F, "beam", -13, 13, 7.4f, 7.8f, -24.2f, -23.8f, Metal, ColliderFlags.Climbable); b.Block(F, "beam", -13, 13, 7.4f, 7.8f, -31.2f, -30.8f, Metal, ColliderFlags.Climbable); b.Block(F, "beam", -1.6f, -1.2f, 7.4f, 7.8f, -30.8f, -24.2f, Metal, ColliderFlags.Climbable); b.Pipe(F, new Vec3(-1.4f, 7.4f, -28), new Vec3(-1.4f, 2.6f, -28), 0.05f, true, "chain"); b.Pipe(F, new Vec3(6.4f, 7.4f, -24), new Vec3(6.4f, 2.9f, -24), 0.05f, true, "chain");
            foreach ((float x, float z, float p, float f) in new[] { (-6f, -19f, 150f, 0f), (6f, -19f, 150f, 0.4f), (-6f, -28f, 0f, 0f), (6f, -28f, 150f, 0f), (0f, -34f, 110f, 0f) }) b.Light(LightKind.Spot, F, x, 8.8f, z, LevelBuilder.Warm, p, 17, Circuit.Mains, f);
            b.Light(LightKind.Beacon, F, -3.8f, 4.4f, -37.8f, LevelBuilder.Amber, 26, 11, Circuit.Always); b.Light(LightKind.Beacon, F, 3.8f, 4.4f, -37.8f, LevelBuilder.Amber, 26, 11, Circuit.Always); b.Emergency(F, 0, 6.8f, -14.45f, 180, null, 90); b.Emergency(F, 12.95f, 5.6f, -23, -90, null, 60); b.Emergency(F, -12.95f, 6.4f, -26, 90, null, 60);
            b.WallDecal("title", F, Side.South, 0, 7.4f, 6, 1.3f, "EXTRACTION"); b.FloorDecal("hazardband", F, 0, -36.6f, 7, 1); b.FloorDecal("lane", F, 0, -24, 0.3f, 18); b.FloorDecal("oil", F, 4.4f, -22, 2.6f, 2); b.FloorDecal("bloodtrail", F, -1, -31, 1.4f, 5, 12);
            b.Prop("LOADO", "desk", 14.4f, -20.4f, 90); b.Prop("LOADO", "chair", 15.4f, -20.4f, -80); b.Prop("LOADO", "lockers", 19.6f, -24.6f, -90); b.Prop("LOADO", "monitors", 17, -25.98f, 0); b.Prop("LOADO", "shelf", 16.4f, -18.3f, 180); b.Tubes("LOADO", 2, 1, 15, null, true, -1, 0); b.Emergency("LOADO", 19.95f, 2.6f, -22, -90);
            b.Tubes("SEC", 2, 2, 15, null, true, 1); b.Prop("SEC", "barrels", 27.3f, -21.2f); b.Prop("SEC", "cratestack", 21.2f, -15.2f); b.Prop("SEC", "rubble", 26.6f, -16.8f, 20); b.Emergency("SEC", 20.45f, 2.6f, -17.4f, 90);
            b.Tubes("SWC", 1, 2, 14, new Vec3(0.6f, 0.86f, 1), false, -1, 0); b.Emergency("SWC", -14.45f, 2.6f, -18, -90); b.Prop("SWC", "gurney", -17.8f, -18.8f, 4);
            b.Prop("DOCK", "cratebig", -19, -32.8f); b.Prop("DOCK", "cratebig", -14.4f, -32.8f, 90); b.Prop("DOCK", "fridge", -19.5f, -23.4f, 90); b.Prop("DOCK", "shelf", -14, -29.8f, -90); b.Prop("DOCK", "tank", -14.6f, -23.2f); b.Block("DOCK", "mat", -20, -13.4f, -0.02f, 0.012f, -27.2f, -24.8f, Rubber); b.Tubes("DOCK", 2, 2, 18, new Vec3(0.6f, 0.86f, 1), false, 2, 1); b.Light(LightKind.Beacon, "DOCK", -19.9f, 3.4f, -30, LevelBuilder.Amber, 14, 8, Circuit.Always); b.Emergency("DOCK", -16.7f, 3.6f, -33.95f, 0);
            b.Light(LightKind.Lamp, "LIFT", 0, 4.3f, -41.6f, LevelBuilder.Amber, 40, 9, Circuit.Always); b.Light(LightKind.Lamp, "CAPSULE", -23.6f, 3.4f, -28, LevelBuilder.Amber, 26, 8, Circuit.Always); b.Prop("CAPSULE", "bench", -26.4f, -28, 90); b.Prop("LIFT", "crate", -2.6f, -44, 10);
        }

        internal static readonly Vec3 LeverSize = new Vec3(0.14f, 0.22f, 0.1f), ValveSize = new Vec3(0.24f, 0.24f, 0.08f), ButtonSize = new Vec3(0.09f, 0.09f, 0.05f), CrankSize = new Vec3(0.22f, 0.22f, 0.12f), PadSize = new Vec3(0.17f, 0.22f, 0.05f), ReaderSize = new Vec3(0.09f, 0.15f, 0.05f), SocketSize = new Vec3(0.17f, 0.17f, 0.17f), ScreenSize = new Vec3(0.42f, 0.28f, 0.05f);

        /// <summary>Everything one can pull, turn, press or plug something into.</summary>
        static void Machines(LevelBuilder b)
        {
            // Generators: put a fuel cell in, crank it up. Six of them, a match uses some.
            void Generator(string name, string room, float x, float z, float yaw)
            {
                int g = b.NewGroup(); b.Prop(room, "generator", x, z, yaw); Quat q = Quat.FromYaw(yaw * Mathx.Deg); Room r = b[room];
                Vec3 At(float px, float py, float pz) => new Vec3(x, r.box.min.y, z) + q * new Vec3(px, py, pz);
                DeviceDef s = b.Device(DeviceKind.Socket, name + "_socket", At(-0.62f, 0.86f, 0.6f), yaw, SocketSize, r.id, g); s.accepts = ItemKind.FuelCell; s.label = "FUEL CELL";
                b.Device(DeviceKind.Crank, name + "_crank", At(0.55f, 0.85f, 0.64f), yaw, CrankSize, r.id, g).label = "CRANK";
            }
            Generator("gen_turbine", "TURB", 34.9f, -5.9f, 180); Generator("gen_sub", "T_GEN", -3, -33.3f, 0); Generator("gen_hub", "T_HUB", -3.6f, -4.3f, 0); Generator("gen_freight", "FREIGHT", 12.3f, -23.6f, -90); Generator("gen_stairs", "NE1", 18.8f, 15, 0); Generator("gen_server", "NW1", -7.4f, 15, 0);
            // Samples go into the vault in the security office
            int vault = b.NewGroup(); b.Prop("OFFICE", "vault", 16.55f, -6.6f, -90);
            foreach ((ItemKind k, float z) in new[] { (ItemKind.SampleA, -7.3f), (ItemKind.SampleB, -6.6f), (ItemKind.SampleC, -5.9f) }) { DeviceDef d = b.Device(DeviceKind.Socket, "vault_" + k, "OFFICE", 16.3f, 1.25f, z, -90, SocketSize, vault); d.accepts = k; d.label = k == ItemKind.SampleA ? "SAMPLE A" : k == ItemKind.SampleB ? "SAMPLE B" : "SAMPLE C"; }
            foreach ((string r, float x, float z, float yaw, float y) in new[] { ("LAB_B", -23.6f, 3.6f, 180f, 0f), ("LAB_D", -33, 7.5f, 180f, 0f), ("LAB_C", -28.6f, -12.8f, 90f, 3.2f), ("T_CELL", -7.6f, 25.4f, 90f, 0f), ("CTRL", 15.9f, 22, -90f, 0f), ("WARD", -31, -13.6f, 0f, 0f), ("DOCK", -17, -33.6f, 0f, 0f) }) { b.Prop(r, "specimenrack", x, z, yaw, y); b.Spot(SpotKind.Item, r, x + Vec3.FromYaw(yaw * Mathx.Deg).x * 0.12f, y + 0.52f, z + Vec3.FromYaw(yaw * Mathx.Deg).z * 0.12f, yaw, "sample"); }
            // Containment: two cards, two readers, then two palm scanners far apart that want to be held together
            int access = b.NewGroup();
            DeviceDef c1 = b.Device(DeviceKind.CardReader, "reader_amber", "C_N", 1.94f, 1.15f, 13, -90, ReaderSize, access); c1.accepts = ItemKind.KeycardAmber; c1.label = "AMBER CARD"; DeviceDef c2 = b.Device(DeviceKind.CardReader, "reader_teal", "PRE", -2.1f, 1.15f, 17.94f, 180, ReaderSize, access); c2.accepts = ItemKind.KeycardTeal; c2.label = "TEAL CARD";
            b.Device(DeviceKind.HoldPad, "palm_west", "OBS", -12.46f, 1.2f, 23.6f, -90, PadSize, access).label = "HOLD"; b.Device(DeviceKind.HoldPad, "palm_east", "CTRL", 12.46f, 1.2f, 23.6f, 90, PadSize, access).label = "HOLD";
            foreach ((string r, float x, float y, float z) in new[] { ("DIRECTOR", 14.7f, 0.83f, -4.2f), ("OFFICE", 14.2f, 0.83f, -6.2f), ("BREAK", -11.4f, 0.83f, 4.4f), ("LOADO", 14.4f, 0.83f, -20.8f), ("OBS", -15.5f, 0.83f, 30.2f), ("HALL", -7.8f, 4.83f, -6.2f), ("LAB_C", -20.3f, 0.83f, -13.4f), ("SERVER", -11.9f, 0.1f, -8.7f) }) b.Spot(SpotKind.Item, r, x, y, z, 0, "card");
            // The extraction machinery: three parts and a valve
            int repair = b.NewGroup(); b.Prop("FREIGHT", "repairbay", 12.3f, -20, -90);
            foreach ((ItemKind k, float z) in new[] { (ItemKind.Gear, -20.8f), (ItemKind.Pump, -20f), (ItemKind.Board, -19.2f) }) { DeviceDef d = b.Device(DeviceKind.Socket, "repair_" + k, "FREIGHT", 11.95f, 1.35f, z, -90, SocketSize, repair); d.accepts = k; d.label = k.ToString().ToUpperInvariant(); }
            b.Device(DeviceKind.Valve, "repair_valve", "FREIGHT", 12.9f, 1.3f, -17.9f, -90, ValveSize, repair).label = "PRESSURE";
            foreach ((string r, float x, float y, float z) in new[] { ("TURB", 35.2f, 2.95f, -12), ("SERVER", -12.2f, 0.15f, -3.2f), ("T_GEN", 3, 0.95f, -33.4f), ("SEC", 21.2f, 1.5f, -15.2f), ("REACTOR", 43.4f, 9.15f, 0.4f), ("SE1", 17.4f, 0.95f, -12), ("T_SEN", 31, 0.95f, -21), ("LOADO", 16.4f, 0.85f, -18.3f), ("HALL", 7.2f, 5.5f, -6.8f), ("ST_NE", 18.2f, 0.15f, 26), ("NW1", -10, 1.5f, 17), ("REACTOR", 42.4f, 5.15f, 11.4f) }) b.Spot(SpotKind.Item, r, x, y, z, 0, "part");
            // The synthesizer: three chemicals in the order the screen gives
            int synth = b.NewGroup(); b.Prop("LAB_A", "synthesizer", -26.8f, 4.95f, 0);
            for (int i = 0; i < 3; i++) { DeviceDef d = b.Device(DeviceKind.Socket, "synth_" + (i + 1), "LAB_A", -27.6f + i * 0.6f, 1.14f, 5.05f, 0, SocketSize, synth); d.accepts = ItemKind.ChemRed; d.label = (i + 1).ToString(); }
            b.Device(DeviceKind.Button, "synth_start", "LAB_A", -25.75f, 1.12f, 5.2f, 0, ButtonSize, synth).label = "MIX"; b.Device(DeviceKind.Terminal, "synth_screen", "LAB_C", -18.86f, 1.6f, -12.9f, -90, ScreenSize, synth).label = "FORMULA";
            foreach ((string r, float x, float y, float z) in new[] { ("LAB_A", -28.5f, 0.95f, 9.4f), ("LAB_A", -20.4f, 0.95f, 13.5f), ("LAB_B", -20, 0.8f, 3.7f), ("LAB_C", -19.6f, 0.83f, -13.4f), ("LAB_D", -32, 0.95f, 5.4f), ("SPINE", -15, 0.9f, 2.6f), ("LAB_A", -28.5f, 0.95f, 11.5f), ("LAB_D", -32, 0.95f, 4.4f), ("DOCK", -14, 0.8f, -29.8f) }) b.Spot(SpotKind.Item, r, x, y, z, 0, "chem");
            // Fuel cells
            foreach ((string r, float x, float y, float z) in new[] { ("T_HUB", 4, 0.2f, 0.9f), ("TURB", 23.2f, 1, -5.2f), ("FREIGHT", 0.2f, 1, -17), ("T_WN", -25.1f, 1, 6), ("C_E", 20.8f, 1.1f, 1.2f), ("SW1", -13.4f, 1.1f, -12), ("T_GEN", -7.9f, 1.1f, -32.8f), ("REACTOR", 40.4f, 10.1f, 17.3f), ("ST_NW", -17.4f, 1.1f, 26.4f), ("T_SE", 20, 0.2f, -28.2f) }) b.Spot(SpotKind.Item, r, x, y, z, 0, "cell");
            // Lockdown: four breaker boxes and the board that shows how they must stand
            int lockdown = b.NewGroup();
            foreach ((string n, string r, float x, float z, float yaw) in new[] { ("breaker_a", "SW1", -5f, -12.6f, 0f), ("breaker_b", "NE1", 7f, 17.6f, 180f), ("breaker_c", "TURB", 22.4f, -7.6f, 90f), ("breaker_d", "SPINE", -14.4f, -8.4f, -90f) }) { b.Prop(r, "fusebox", x, z, yaw); Vec3 f = Vec3.FromYaw(yaw * Mathx.Deg); DeviceDef d = b.Device(DeviceKind.Breaker, n, r, x + f.x * 0.26f, 1.3f, z + f.z * 0.26f, yaw, LeverSize, lockdown); d.label = n.Substring(8).ToUpperInvariant(); }
            b.Device(DeviceKind.Terminal, "lockdown_board", "OFFICE", 9.46f, 1.6f, -4, 90, ScreenSize, lockdown).label = "LOCKDOWN"; b.Device(DeviceKind.Lever, "lockdown_reset", "OFFICE", 10.55f, 1.12f, -3.6f, 90, LeverSize, lockdown).label = "RESET";
            // Objective board where the survivors wake up, and one in the hall
            b.Device(DeviceKind.Terminal, "board_start", "LOCKERS", 13.4f, 1.55f, 7.94f, 180, ScreenSize).label = "ORDERS"; b.Device(DeviceKind.Terminal, "board_hall", "HALL", 0, 1.5f, -4.24f, 0, ScreenSize).label = "ORDERS";
            // Water valve in the reactor: lowers a flood
            b.Device(DeviceKind.Valve, "sluice", "REACTOR", 22.52f, 10.3f, 9.4f, 90, ValveSize).label = "SLUICE";
            // Where the Spore can raise a wall of growth, and how wide the way is
            foreach ((string n, string r, float x, float z, float yaw, float w, float h) in new[] { ("grow_cn", "C_N", 0f, 9.4f, 0f, 2f, 1.6f), ("grow_ce", "C_E", 18f, 0f, 90f, 2f, 1.6f), ("grow_se", "SE1", 15.6f, -11.1f, 90f, 1.5f, 1.6f), ("grow_sw", "SW1", -9.6f, -11.1f, 90f, 1.5f, 1.6f), ("grow_spine", "SPINE", -16.4f, -4.4f, 0f, 2f, 1.8f), ("grow_ne", "NE1", 11f, 16f, 90f, 1.6f, 1.6f), ("grow_nw", "NW1", -12.4f, 16f, 90f, 1.6f, 1.6f), ("grow_tw", "T_W", -16f, 0f, 90f, 1.2f, 1.2f), ("grow_te", "T_E", 17f, 0f, 90f, 1.2f, 1.2f), ("grow_cs", "C_S", 0f, -12.8f, 0f, 2.5f, 1.6f), ("grow_sec", "SEC", 24.2f, -18.6f, 0f, 3.8f, 1.6f) })
            {
                DeviceDef d = b.Device(DeviceKind.GrowthNode, n, r, x, h, z, yaw, yaw == 0 ? new Vec3(w, h, 0.3f) : new Vec3(0.3f, h, w)); d.breakable = true;
                b.level.solids.Add(new Solid { center = d.position, half = d.half, surface = Organic, flags = ColliderFlags.Moving | ColliderFlags.Climbable | ColliderFlags.Breakable, device = d.id, role = "device", room = d.room });
            }
            // The three ways out
            void Exit(string name, string lever, string leverRoom, float x, float z, float yaw, string door, string room, Vec3 call)
            {
                DeviceDef l = b.Device(DeviceKind.Lever, lever, new Vec3(x, call.y + 1.25f, z), yaw, LeverSize, b[leverRoom].id); l.label = "CALL"; Box i = b[room].box;
                b.level.extractions.Add(new ExtractionDef { name = name, lever = l.id, door = b.level.Device(door).id, inside = i, call = call, room = b[room].id });
            }
            Exit("FREIGHT LIFT", "call_lift", "FREIGHT", 3.9f, -37.88f, 0, "exit_lift", "LIFT", new Vec3(3.9f, 0, -37)); Exit("RAIL CAPSULE", "call_capsule", "DOCK", -19.88f, -25.6f, 90, "exit_capsule", "CAPSULE", new Vec3(-19, 0, -25.6f)); Exit("SERVICE HOIST", "call_hoist", "REACTOR", 43.88f, 10.2f, -90, "exit_hoist", "HOIST", new Vec3(43, 0, 10.2f));
            // Lockers to hide in
            b.Hideaway("SPINE", "hide_spine", -17.8f, -9.9f + 4.2f, 90); b.Hideaway("LAB_A", "hide_chem", -19.4f, 13.4f, 180); b.Hideaway("OFFICE", "hide_office", 12.6f, -8.65f, 0); b.Hideaway("FREIGHT", "hide_freight", -7.2f, -15, 180); b.Hideaway("CELLS", "hide_cells", 7.2f, 19, 0); b.Hideaway("SEC", "hide_sec", 27.4f, -18.8f, -90); b.Hideaway("TURB", "hide_turb", 24, -13.4f, 0); b.Hideaway("NW1", "hide_nw", -12.2f, 17.02f, 180); b.Hideaway("DOCK", "hide_dock", -14, -26.2f - 1.4f, -90);
            foreach ((string r, float x, float y, float z, float yaw) in new[] { ("HALL", 0f, 0.7f, -3.5f, 0f), ("LAB_D", -30.2f, 0.7f, 6.9f, 180f), ("CW2", -15.4f, 0.7f, 26.6f, 90f), ("CE3", 15.6f, 0.7f, 28.4f, -90f), ("T_GEN", 7.8f, 0.7f, -33.2f, -60f), ("T_HUB", 4.2f, 0.7f, -2.8f, 200f), ("LOADO", 19.2f, 0.7f, -18.6f, 200f), ("BREAK", -13.4f, 0.7f, 7.4f, 140f), ("V1", 13.55f, 0.5f, 3f, 0f), ("V2", -23.05f, 0.5f, 3f, 0f), ("FREIGHT", 10.6f, 0.9f, -16f, 0f), ("FREIGHT", -7.6f, 0.9f, -32.6f, 90f), ("REACTOR", 43.2f, 9.7f, 8.8f, -90f) }) b.Spot(SpotKind.Hide, r, x, y, z, yaw, "corner");
            // Equipment lies in cabinets and on benches
            foreach ((string r, float x, float y, float z) in new[] { ("LOCKERS", 12f, 0.56f, 3.4f), ("LOCKERS", 15f, 0.56f, 3.2f), ("LOCKERS", 14.6f, 0.56f, 3.2f), ("HALL", 1.6f, 1.2f, -4.6f), ("OFFICE", 15f, 0.86f, -6.2f), ("BREAK", -11.9f, 0.86f, 4.3f), ("SPINE", -14.8f, 0.55f, -5f), ("LAB_A", -22.4f, 1f, 11.6f), ("LAB_C", -19.4f, 0.86f, -13.3f), ("LAB_D", -32f, 1f, 5.9f), ("CELLS", -0.4f, 1f, 23.1f), ("CELLS", -2.4f, 1.3f, 30.6f), ("OBS", -15.4f, 0.86f, 29.8f), ("CTRL", 15.4f, 0.86f, 29.8f), ("T_HUB", 4.4f, 1f, -4.3f), ("T_GEN", 3.2f, 0.9f, -33.5f), ("TURB", 25f, 0.95f, -6.2f), ("REACTOR", 24.2f, 9.95f, 4.4f), ("REACTOR", 43.4f, 9.95f, 16.8f), ("FREIGHT", 1.4f, 1.3f, -28.4f), ("FREIGHT", 7f, 1.3f, -26.8f), ("LOADO", 14.5f, 0.86f, -19.9f), ("SEC", 22f, 0.9f, -15.1f), ("DOCK", -19f, 1.3f, -32.8f), ("SWC", -17.8f, 0.95f, -18.8f), ("NE1", 20.6f, 0.95f, 15.2f), ("DIRECTOR", 14.5f, 0.86f, -5.1f), ("T_WN", -26.2f, 0.9f, 18f) }) b.Spot(SpotKind.Equipment, r, x, y, z);
            foreach ((string r, float x, float y, float z) in new[] { ("HALL", -1.4f, 1.2f, -4.6f), ("BREAK", -11.2f, 0.86f, 4.6f), ("LAB_A", -22.2f, 1f, 10.6f), ("SPINE", -15f, 0.95f, 2.8f), ("OFFICE", 14f, 0.86f, -6.4f), ("CW1", -14f, 0.1f, 21f), ("FREIGHT", 3f, 1.3f, -27.2f), ("TURB", 25.2f, 0.95f, -6.4f), ("T_S", 0.6f, 0.1f, -10f), ("C_E", 14f, 0.1f, 1.4f), ("REACTOR", 23.2f, 9.1f, 6.6f), ("LOADO", 14.6f, 0.86f, -20.6f), ("SE1", 6f, 0.1f, -12f), ("NE1", 16f, 0.1f, 17f), ("LAB_D", -32.2f, 1f, 4f), ("CTRL", 15.6f, 0.86f, 30.6f) }) b.Spot(SpotKind.Equipment, r, x, y, z, 0, "junk");
            foreach ((string r, float x, float y, float z) in new[] { ("HALL", 0f, 6.4f, -6f), ("CELLS", 0f, 6.8f, 22f), ("REACTOR", 27f, 14f, 1f), ("FREIGHT", -8f, 7f, -24f), ("SPINE", -16.4f, 2.8f, 8f), ("LAB_C", -20f, 5f, -6f), ("T_HUB", 0f, 2.2f, 0f), ("TURB", 25f, 4.4f, -12f) }) b.Spot(SpotKind.Spectate, r, x, y, z);
        }

        static void Secrets(LevelBuilder b)
        {
            // The ward that is on no plan
            b.Prop("WARD", "bed", -37.2f, -12.4f); b.Prop("WARD", "bed", -35, -13); b.Prop("WARD", "tankbroken", -33.6f, -7.4f); b.Prop("WARD", "scope", -36.6f, -8.4f, 90, 0, 0.8f); b.Prop("WARD", "growthwall", -29.42f, -9, -90); b.Light(LightKind.Lamp, "WARD", -35, 2.8f, -10.4f, LevelBuilder.Cold, 8, 7, Circuit.Always, 0.9f); b.Light(LightKind.Bio, "WARD", -30.4f, 1.4f, -9, LevelBuilder.Teal, 12, 6, Circuit.Always); b.WallDecal("tally", "WARD", Side.South, -36, 1.5f, 3, 1.4f); b.WallDecal("title", "WARD", Side.West, -10.4f, 2, 2.4f, 0.6f, "IT LISTENS"); b.Pipe("WARD", new Vec3(-33.6f, 0, -11.05f), new Vec3(-33.6f, 3.4f, -11.05f), 0.07f);
            string[] rooms = { "WARD", "SUMP", "V1", "DIRECTOR", "T_WN", "FREIGHT", "ALPHA", "HALL", "CE2", "REACTOR", "V2", "T_SW" };
            Vec3[] at = { new Vec3(-31.4f, 1.12f, -13.5f), new Vec3(49, 4.1f, -1), new Vec3(13.55f, 0.06f, 0.6f), new Vec3(16.6f, 0.8f, -2.4f), new Vec3(-25.6f, 0.06f, 27.8f), new Vec3(-9.4f, 5.26f, -18.6f), new Vec3(-3.4f, 0.06f, 39.4f), new Vec3(8.5f, 7.05f, -3.1f), new Vec3(15.9f, 0.54f, 25.3f), new Vec3(23, 9.96f + 0.0f, 11), new Vec3(-23.05f, 0.06f, 8.7f), new Vec3(-23.4f, 0.06f, -29.4f) };
            for (int i = 0; i < rooms.Length; i++) b.Spot(SpotKind.Note, rooms[i], at[i].x, at[i].y, at[i].z, 0, "note" + (i + 1));
        }
    }
}
