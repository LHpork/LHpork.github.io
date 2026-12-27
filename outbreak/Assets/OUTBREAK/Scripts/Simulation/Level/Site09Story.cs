namespace Outbreak.Simulation
{
    /// <summary>
    /// What only the campaign needs in Site 09: places with names, and a few machines that are quiet in every other mode. Nothing of it changes the
    /// walls, so the light and the art stay what they are.
    /// </summary>
    static class Site09Story
    {
        public static void Add(LevelBuilder b)
        {
            // 2 FIRST CONTACT
            b.Mark("start", "LOCKERS", 14.6f, 0.9f, 6.4f, -110); b.Mark("m2_hall", "HALL", 7.8f, 0.9f, 5.2f, -100); b.Mark("m2_office", "OFFICE", 10.6f, 0.9f, -4.6f, 60); b.Mark("m2_director", "DIRECTOR", 13.6f, 0.9f, -4.4f, -80); b.Mark("m2_breaker", "SW1", -4.4f, 0.9f, -11.2f, 90); b.Mark("m2_card", "DIRECTOR", 14.7f, 0.82f, -4.2f, 30);
            b.Mark("m2_far", "C_S", 0, 0.9f, -9.6f, 0); b.Mark("m2_away", "SW1", -10.4f, 0.9f, -11.2f, -90); b.Mark("m2_chase", "C_S", -1.2f, 0.9f, -12f, 0);
            b.Mark("m2_gate", "HALL", -1.4f, 1.2f, -4.6f, 20); b.Mark("m2_memo", "OFFICE", 14.2f, 0.82f, -6.2f, 200); b.Mark("m2_post", "BREAK", -11.4f, 0.82f, 4.4f, 70); b.Mark("m2_clamp", "V1", 13.5f, 0.05f, 1.2f, 0); b.Mark("m2_ring", "LOCKERS", 12, 0.56f, 3.4f, 0);
            // 3 THE LABORATORY
            DeviceDef board = b.Socket("s_board", "LAB_C", -18.97f, 1.25f, -10.3f, -90, ItemKind.Board, "CONTROL BOARD"); b.Mark("m3_start", "SPINE", -15.6f, 0.9f, 0.4f, -60); b.Mark("m3_growth", "NW1", -15.6f, 0.9f, 16, 90); b.Mark("m3_screen", "LAB_C", -20.2f, 0.9f, -11.2f, 90); b.Mark("m3_formula", "LAB_C", -20.4f, 0.9f, -11, -60); b.Mark("m3_mix", "LAB_A", -25.4f, 0.9f, 6.6f, 40); b.Mark("m3_out2", "NW1", -8.4f, 0.9f, 16, 90);
            b.Mark("m3_board", "LAB_B", -20, 0.8f, 3.66f, 20); b.Mark("m3_red", "LAB_A", -28.5f, 0.95f, 11.5f, 0); b.Mark("m3_green", "LAB_D", -32, 0.95f, 5.4f, 0); b.Mark("m3_blue", "LAB_B", -24.8f, 0.9f, -0.6f, 0); b.Mark("m3_out", "LAB_A", -25.1f, 0.98f, 5.1f, 0);
            b.Mark("m3_trial", "WARD", -35, 0.62f, -13, 20); b.Mark("m3_date", "WARD", -31, 0.5f, -13.5f, 200); b.Mark("m3_dictation", "LAB_C", -28.5f, 4.1f, -8.6f, 90); b.Mark("m3_jar", "LAB_A", -20.4f, 0.95f, 13.5f, 0); b.Mark("m3_detector", "LAB_D", -33, 0.5f, 7.4f, 0); b.Mark("m3_glasses", "LAB_C", -20.3f, 0.82f, -13.4f, 40);
            // 5 THE FLOODLINE
            b.Valve("drain_1", "REACTOR", 43.94f, -2.2f, -90, "DRAIN 1", 10.2f); b.Valve("drain_2", "REACTOR", 22.46f, -1.2f, 90, "DRAIN 2", 6.2f); b.Valve("drain_3", "REACTOR", 43.94f, 11.4f, -90, "DRAIN 3", 6.2f); b.Lever("m5_door", "HOIST", 49.94f, 8.6f, -90, "DOOR"); DeviceDef load = b.Device(DeviceKind.Terminal, "s_load", "TURB", 29, 1.6f, -13.96f, 0, Site09.ScreenSize); load.label = "LOAD";
            b.Mark("m5_start", "NE1", 19.6f, 0.9f, 16.6f, 90); b.Mark("m5_top", "REACTOR", 24, 9.9f, 15.4f, 120); b.Mark("m5_ledge", "REACTOR", 27, 9.9f, -2.8f, 180); b.Mark("m5_turb", "TURB", 28, 0.9f, -6, 160);
            b.Mark("m5_load", "TURB", 23.2f, 1, -5.2f, 0); b.Mark("m5_water", "REACTOR", 24.2f, 9.95f, 4.4f, 20); b.Mark("m5_last", "REACTOR", 30.2f, 11.16f, 17.4f, 0); b.Mark("m5_cross", "TURB", 25, 0.95f, -6.2f, 100); b.Mark("m5_vest", "SUMP", 48.6f, 4.06f, -1, 0);
            // 9 CONTAINMENT ZERO
            b.Lever("m9_down", "LIFT", 3.44f, -42, -90, "DOWN"); b.Mark("m9_start", "ALPHA", 0, 0.9f, 35.2f, 180); b.Mark("m9_mara", "ALPHA", 1.4f, 0.9f, 35.8f, 180); b.Mark("m9_block", "CELLS", 0, 0.9f, 28.4f, 180); b.Mark("m9_ctrl", "CTRL", 14, 0.9f, 24.4f, 180); b.Mark("m9_round", "PRE", 0, 0.9f, 10.4f, 0); b.Mark("m9_lift", "FREIGHT", 2.6f, 0.9f, -35.4f, 180); b.Mark("m9_in", "LIFT", 0, 0.9f, -42, 0); b.Mark("m9_winch", "FREIGHT", 5, 0.9f, -36.8f, 180);
            b.Mark("m9_w1", "CW1", -14.4f, 0.9f, 20.5f, 90); b.Mark("m9_w3", "CW3", -14.4f, 0.9f, 29.9f, 90); b.Mark("m9_e1", "CE1", 14.4f, 0.9f, 20.5f, -90); b.Mark("m9_e3", "CE3", 14.4f, 0.9f, 29.9f, -90);
            b.Mark("m9_p1", "OBS", -15.5f, 0.84f, 30.2f, 20); b.Mark("m9_p2", "CTRL", 15.4f, 0.87f, 29.6f, 200); b.Mark("m9_admin", "ALPHA", -3.4f, 0.1f, 33.2f, 30); b.Mark("m9_keys", "T_CELL", -6.4f, 0.1f, 27.6f, 0); b.Mark("m9_jar", "CTRL", 15.76f, 0.54f, 22, -90);
        }
    }
}
