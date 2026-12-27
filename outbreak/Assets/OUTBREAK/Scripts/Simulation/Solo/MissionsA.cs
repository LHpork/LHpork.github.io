using System;

namespace Outbreak.Simulation
{
    /// <summary>1 WAKE UP and 2 FIRST CONTACT.</summary>
    public sealed partial class Story
    {
        // ---- small tools that several missions use

        readonly System.Collections.Generic.HashSet<int> readHere = new System.Collections.Generic.HashSet<int>(); /// <summary>Whether this find has been picked up in this run. nth: which of the mission's finds.</summary>
        bool Seen(int nth) => readHere.Contains(Outbreak.Simulation.Find.In(info.index)[nth].id);
        /// <summary>The light in a part of the building fails for a moment, once.</summary>
        void Flicker(Zone z, float dark = 0.35f) { if (!S.Powered(z)) { S.Power(z, true); After(dark, () => S.Power(z, false)); } else { S.Power(z, false); After(dark, () => S.Power(z, true)); } Sound("spark", me.pose.head + Vec3.Up * 2.2f, 0.5f, 18); }
        /// <summary>A door that somebody opens from the other side. It is heard first.</summary>
        void Knock(string door, int times, float every, Action then = null) { Vec3 at = At(door); for (int i = 0; i < times; i++) { int k = i; After(0.05f + i * every, () => { m.Say(EventKind.DoorHit, -1, Dev(door), at, 3 + k); Sound("pound", at, 1, 40, 0.9f); }); } if (then != null) After(0.4f + times * every, then); }
        /// <summary>Something is there, is seen, and is gone. from: where it stands; to: where it goes when it has been looked at, or after a while.</summary>
        Actor Glimpse(Creature c, string from, string to, float speed, float patience, Action gone = null)
        {
            Spot f = SpotOf(from); Actor a = Release(c, f.position, f.yaw, true); if (a == null) return null; float seen = 0, since = clock; bool left = false; Vec3 end = SpotAt(to);
            void Watch() { if (!a.used) return; if (!left) { if (Sees(a.pose.head, 34)) seen += 0.2f; if (seen > 0.9f || clock - since > patience || Vec3.Distance(a.pose.head, me.pose.head) < 7.5f) { left = true; since = clock; Learn(c, Insight.Appearance); Sound(c == Creature.Stalker ? "stalker_idle" : "groan", a.pose.head, 0.9f, 30); Brain(a)?.Send(end, speed); } } else if (Hidden(a.pose.head) && clock - since > 0.6f || clock - since > 14) { Remove(a); gone?.Invoke(); return; } After(0.2f, Watch); }
            Watch(); return a;
        }

        // ---- 1

        void WakeUp()
        {
            Lock("w_chamber", "w_proc", "w_nurse", "w_gallery", "w_exit"); Power(Zone.Labs, false); Power(Zone.Containment, false); director.pressure = 0; Lay("chart", "round", "slip", "log", "drawing"); Supply(10, r => r.name != "CORR"); Secret("LINEN"); mayBlink = false; Actor thing = null;
            When(() => clock > 3, () => Say("a_morning"));
            B("Get up.", "Reach down with both hands and push the floor behind you.").At(() => SpotAt("chart")).Until(() => clock > 4 && !Near(SpotAt("start"), 1.2f));
            B("There is a chart by the bed.", "Lay a hand on it, and grip.").At(() => SpotAt("chart")).Begin(() => After(5, () => Say("a_door"))).Until(() => Seen(0) || Now("w_vent").Has(DeviceFlags.Broken));
            B("The door is locked. The duct above the shelf has only a cover.", "Grip the shelf, pull yourself up, and strike the cover.").Use("w_vent").Until(() => Now("w_vent").Has(DeviceFlags.Broken)).Then(() => Now("w_vent").Set(DeviceFlags.Broken, true));
            B("Into the duct.", "Grip its floor and pull yourself along.").At(() => Mid("PROC", 1.5f)).Until(() => In("PROC") && me.pose.head.y < 2.2f);
            B("It is dark in here. Find the switch.", "Grip the breaker and swing it over.").Save("proc").Use("w_power").Until(() => Done("w_power")).Then(() => { Finish("w_power"); Power(Zone.Labs, true); Open("w_proc", false, 0.9f); });
            B("Out into the ward.").At(() => SpotAt("ward")).Begin(() => { After(1.5f, () => Say("a_out")); After(4, () => Sound("room_dark", me.pose.head + Vec3.Up * 3, 0.1f)); }).Until(() => In("WARD"));
            B("The way out needs a card. Somebody works behind that shutter.", "Grip the crank and turn it. It will be loud.").Use("w_crank").Save("ward").Begin(() =>
            {
                After(5, () => Say("a_ward")); When(() => Value("w_crank") > 0.35f, () => { Sound("groan", At("w_glass"), 0.8f, 60, 0.9f); Sound("drop", At("w_gallery") + Vec3.Forward * 3, 0.7f, 30, 0.8f, 1.2f); }); When(() => Value("w_crank") > 0.7f, () => { Flicker(Zone.Labs, 0.5f); for (int i = 0; i < 5; i++) Sound("hand_metal", new Vec3(-6 + i * 1.6f, 4.4f, 15), 0.7f, 26, 0.75f, 0.2f + i * 0.34f); });
            }).Until(() => Done("w_crank")).Then(() => { Finish("w_crank"); Open("w_nurse", false, 0.35f); });
            B("Look for the ward card.", "Desks, coats, drawers.").At(() => SpotAt("card")).Begin(() => Need(ItemKind.KeycardTeal, "card")).Until(() => Carries(ItemKind.KeycardTeal));
            B("The reader is by the big shutter.", "Hold the card against it.").Save("nurse").Use("w_reader").Begin(() => { Need(ItemKind.KeycardTeal, "card"); After(3, () => { Sound("door", At("w_gallery"), 0.7f, 30); Sound("vent", At("w_glass"), 0.6f, 40, 0.8f, 2); }); }).Until(() => Done("w_reader")).Then(() => { TakeAway(ItemKind.KeycardTeal); Finish("w_reader"); Open("w_gallery", false, 0.3f); });
            B("Go through.").At(() => SpotAt("stairs")).Begin(() =>
            {
                When(() => In("GALLERY") && me.pose.head.z > 20.5f, () => { Spot s = level.spots.Find(x => x.tag == "behind"); thing = Release(Creature.Stalker, s.position, s.yaw, true); });
                When(() => In("GALLERY") && me.pose.head.z > 24.4f, () =>
                {   // the light behind the glass comes on for less than half a second
                    S.Power(Zone.Containment, true); Sound("spark", At("w_glass"), 0.8f, 26); After(0.42f, () => { S.Power(Zone.Containment, false); Brain(thing)?.Send(SpotAt("cross_c"), 5.5f); Sound("stalker_idle", At("w_glass"), 0.7f, 26, 0.9f, 0.3f); }); After(3.4f, () => { Remove(thing); S.Power(Zone.Containment, true); Sound("spark", At("w_glass"), 0.8f, 26); }); After(3.8f, () => S.Power(Zone.Containment, false)); After(5.2f, () => { Power(Zone.Containment, true); Sound("glass", SpotAt("cross_a"), 0.5f, 26, 0.7f); });
                });
            }).Until(() => In("STAIRS")).Then(() => { S.Power(Zone.Containment, true); });
            B("The stairs are gone. The wall is not.", "Pipes, edges, landings: whatever a hand can hold.").Save("stairs").At(() => SpotAt("corr")).Begin(() => { Remove(thing); When(() => me.pose.head.y > 3.6f, () => { Sound("distant", new Vec3(6, 1, 30), 1, 60); Sound("hand_metal", new Vec3(6, 1, 33), 0.8f, 40, 0.8f, 1.4f); Sound("hand_metal", new Vec3(6, 1, 34), 0.9f, 40, 0.8f, 1.9f); }); }).Until(() => In("CORR"));
            B("Open the security lock.", "The lever at the far end.").Save("corr").Use("w_open").Begin(() => When(() => me.pose.head.z > 51, () => { Shut("w_top", true); Say("a_corridor", null, 1.5f); After(4, () => Sound("groan", At("w_top") - Vec3.Forward * 5, 0.9f, 50)); })).Until(() => Done("w_open")).Then(() => Finish("w_open"));
            B("Something is coming up the stairs.", "Get into the lock and pull the lever.").Use("w_close").At(() => SpotAt("lock")).Begin(() =>
            {
                Open("w_exit", false, 0.17f); director.pressure = 1; if (Value("w_top") > 0.1f) Shut("w_top", true); Knock("w_top", 5, 0.95f, () =>
                {
                    Flicker(Zone.Containment, 0.6f); Open("w_top", false, 2.5f); thing = Release(Creature.Stalker, new Vec3(6, 6.9f, 44), 0, true); Learn(Creature.Stalker, Insight.Appearance); HunterBrain h = Brain(thing); if (h != null) After(0.9f, () => h.Send(new Vec3(6, 6.9f, 49.6f), 1.5f)); After(7.5f, () => { if (thing.used && Value("w_exit") > 0.1f) Brain(thing)?.Set(me); });
                });
            }).Each(dt => { if (In("LOCK") && Value("w_exit") > 0.5f && thing != null && thing.used && Brain(thing)?.passive == true && !Brain(thing).OnErrand && Vec3.Distance(thing.pose.head, me.pose.head) > 9) Brain(thing).Set(me); }).Until(() =>
            {
                if (pressed.Contains("w_close") || pulled.Contains("w_close")) { if (Now("w_exit").goal != 0 && Value("w_exit") > 0.02f) { DeviceNow n = Now("w_exit"); n.goal = 0; n.rate = 1.4f; } } return In("LOCK") && Value("w_exit") < 0.03f;
            }).Then(() => Shut("w_exit", true, true));
            B("").Begin(() => { if (thing != null && level.RoomAt(thing.pose.head)?.name == "LOCK") Remove(thing); else Brain(thing)?.Send(At("w_exit") - Vec3.Forward * 1.2f, 6); Knock("w_exit", 4, 0.8f, () => { Sound("stalker_idle", At("w_exit") - Vec3.Forward, 1, 20); Learn(Creature.Stalker, Insight.Behaviour); }); beats[At].quiet = true; }).Until(() => Since0 > 6.5f);
        }
        float beatAt; /// <summary>Seconds since this step began.</summary>
        float Since0 => clock - beatAt;

        // ---- 2

        void FirstContact()
        {
            Lock("door_labs", "door_labs_south", "door_break_labs", "shutter_decon", "door_decon_west", "door_decon_east", "shutter_turbine", "door_airlock"); Grow("grow_ce"); Grow("grow_se"); Grow("grow_cs"); S.Power(Zone.Labs, false); Lay("m2_gate", "m2_memo", "m2_post", "m2_clamp", "m2_ring"); Secret("V1"); Supply(12, r => Array.IndexOf(front, r.name) >= 0); Arm("LOCKERS", ItemKind.Pipe); director.Safe("LOCKERS"); weak.Add(Dev("door_airlock")); dead.Add(Dev("reader_amber")); Director.Role role = null;
            void Bring(float wait) { if (role == null) role = director.Cast(Creature.Stalker, wait, null, "HALL", "C_N", "C_S", "SW1", "SE1", "OFFICE", "SERVER", "BREAK", "C_E"); if (hard.hunters > 0 && director.cast.Count < 2 && plan.plus) director.Cast(Creature.Howler, wait + 40, null, "HALL", "C_N", "SW1", "SE1", "C_E"); }
            B("This is the guards' room. Find out where everybody is.", "The hall is through the west door. Slide it with a hand.").At(() => new Vec3(7.4f, 1, 5.2f)).Begin(() => { director.pressure = 0; Sound("distant", new Vec3(0, 5, 0), 0.8f, 60, 1, 3); }).Until(() => In("HALL"));
            B("There is a terminal in the security office.", "Across the hall, under the balcony.").Save("m2_hall").At(() => SpotAt("m2_office")).Begin(() =>
            {
                Glimpse(Creature.Stalker, "m2_far", "m2_away", 5, 16, () => { Sound("vent", SpotAt("m2_away"), 0.8f, 40); News("It saw you. It left.", "stalker"); });
            }).Until(() => In("OFFICE"));
            B("Wake the terminal.", "Lay a hand on the screen and keep it there.").Use("lockdown_board").Each(dt => Touch("lockdown_board", 3.5f, dt)).Until(() => Done("lockdown_board")).Then(() => Finish("lockdown_board"));
            B("Somebody is on the line.").Save("m2_office").Use("lockdown_board").Begin(() => { Say("v_first", null, 0.6f); Say("v_nine"); After(10, () => { Sound("drop", new Vec3(-4, 0.4f, 2), 1, 34); Sound("stalker_idle", new Vec3(-4, 1, 2), 0.7f, 30, 1, 0.8f); }); }).Until(() => Since0 > 17 || !In("OFFICE") && Since0 > 8);
            B("The amber card is in the Director's room, above the hall.", "Climb to the balcony, or look for a duct above the lockers.").At(() => SpotAt("m2_card")).Begin(() =>
            {
                Bring(2); director.pressure = 0.7f; Need(ItemKind.KeycardAmber, "m2_card"); Say("v_card"); When(() => Near(new Vec3(0, 1, 0), 8) && director.Dread >= Dread.Unease, () => Say("v_hear")); When(() => director.Dread >= Dread.Threat, () => Say("v_hide"));
            }).Until(() => Carries(ItemKind.KeycardAmber));
            B("The reader is at the north end, by the decontamination shutter.", "Hold the card against it.").Save("m2_director").Use("reader_amber").Begin(() => { Bring(12); director.pressure = 0.9f; Need(ItemKind.KeycardAmber, "m2_card"); }).Until(() => Near(At("reader_amber"), 2.4f));
            B("The reader has no power. The breaker is in the south-west passage.", "Through the server room or the south corridor.").Use("breaker_a").Begin(() => { Bring(12); Sound("power_down", At("reader_amber"), 0.8f, 14); m.Say(EventKind.DeviceDenied, me.index, Dev("reader_amber"), At("reader_amber")); }).Until(() => Done("breaker_a")).Then(() => { Finish("breaker_a"); dead.Clear(); Open("door_airlock"); });
            B("Back to the reader.", "It heard the breaker.").Save("m2_breaker").Use("reader_amber").Begin(() => { Bring(8); director.pressure = 1.1f; Need(ItemKind.KeycardAmber, "m2_card"); Sound("power_up", At("breaker_a"), 1, 30); m.MakeNoise(At("breaker_a"), 30, -1); }).Until(() => Done("reader_amber")).Then(() => { TakeAway(ItemKind.KeycardAmber); Finish("reader_amber"); S.Power(Zone.Labs, true); });
            B("RUN. The west door, across the hall.", "Do not stop to look.").At(() => new Vec3(-16.2f, 1, 0)).Begin(() =>
            {
                Bring(0); director.relentless = true; director.pressure = 2; Say("v_go"); Open("door_labs", false, 0.8f); Open("door_airlock", false, 1.5f); Sound("howler_scream", new Vec3(0, 2, -6), 0.5f, 60, 1.3f); After(1.6f, () => { Actor a = role?.actor; if (a == null || !a.used || Vec3.Distance(a.pose.head, me.pose.head) < 9 && Hidden(a.pose.head)) { if (a != null) Remove(a); Spot s = SpotOf("m2_chase"); a = Release(Creature.Stalker, s.position, s.yaw); role?.Take(a); } Brain(a)?.Set(me); });
            }).Each(dt => { HunterBrain h = Brain(role?.actor); if (h != null && Since0 > 4 && h.SeenAgo > 5 && Vec3.Distance(h.Body.pose.head, me.pose.head) > 7) h.Set(me); }).Until(() => In("SPINE") && me.pose.head.x < -15.2f);
            B("").Begin(() => { beats[At].quiet = true; director.relentless = false; director.Dismiss(); DeviceNow n = Now("door_labs"); n.goal = 0; n.rate = 4; n.Set(DeviceFlags.Locked, true); Knock("door_labs", 4, 0.6f, () => Sound("stalker_idle", At("door_labs") + Vec3.Right, 0.9f, 20)); }).Until(() => Since0 > 5.5f);
        }
        static readonly string[] front = { "HALL", "OFFICE", "LOCKERS", "DIRECTOR", "BREAK", "SERVER", "C_N", "SW1", "SE1" };
    }
}
