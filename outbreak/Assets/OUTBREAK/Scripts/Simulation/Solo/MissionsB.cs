using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>3 THE LABORATORY and 4 BELOW THE FACILITY.</summary>
    public sealed partial class Story
    {
        readonly System.Collections.Generic.Dictionary<int, ItemKind> asked = new System.Collections.Generic.Dictionary<int, ItemKind>();
        public override ItemKind Asked(int device) => asked.TryGetValue(device, out ItemKind k) ? k : base.Asked(device);
        static string Colour(ItemKind k) => k == ItemKind.ChemRed ? "RED" : k == ItemKind.ChemGreen ? "GREEN" : "BLUE";
        /// <summary>A way that is grown shut has been burnt open.</summary>
        void Burn(string growth) { DeviceNow n = Now(growth); foreach (Item i in S.items) if (i.kind == ItemKind.Charge && i.where == ItemWhere.World && i.asleep == false && Vec3.Distance(i.position, At(growth)) < 2.6f) { Vec3 at = i.position; Vanish(i); m.Say(EventKind.FlashBang, me.index, -1, at, 3); m.MakeNoise(at, 24, -1, true); Wither(growth); n.value = Math.Min(n.value, 0.9f); return; } }

        // ---- 3

        void Laboratory()
        {
            Lock("door_labs", "door_labs_south", "door_break_labs", "door_cold", "door_chem_cold", "door_cold_imaging", "door_cold_cult", "door_decon_west"); Grow("grow_nw"); Lay("m3_trial", "m3_date", "m3_dictation", "m3_jar", "m3_detector", "m3_glasses"); Secret("WARD"); Supply(14, r => r.zone == Zone.Labs); Arm("LAB_C", ItemKind.Baton); Arm("LAB_D", ItemKind.FlareGun, ItemKind.Shells); dead.Add(Dev("synth_screen")); Director.Role role = null; string[] rooms = { "SPINE", "LAB_A", "LAB_B", "LAB_C", "LAB_D", "NW1" };
            void Bring(float wait) { if (role == null) role = director.Cast(Creature.Stalker, wait, null, rooms); if (plan.plus || hard.hunters > 0 && plan.difficulty == Difficulty.Nightmare) if (director.cast.Count < 2) director.Cast(plan.plus ? Creature.Spore : Creature.Stalker, wait + 50, null, rooms); }
            ItemKind[] order = { ItemKind.ChemRed, ItemKind.ChemGreen, ItemKind.ChemBlue }; new Rng((uint)(plan.seed * 31 + 7)).Shuffle(order); string recipe = Colour(order[0]) + ", " + Colour(order[1]) + ", " + Colour(order[2]); for (int i = 0; i < 3; i++) asked[Dev("synth_" + (i + 1))] = order[i]; void Bottles() { Need(ItemKind.ChemRed, "m3_red"); Need(ItemKind.ChemGreen, "m3_green"); Need(ItemKind.ChemBlue, "m3_blue"); }
            When(() => Seen(0) || Seen(1), () => { Say("v_lie", null, 2); if (!save.Decided(Decision.ReadTheTruth)) save.Decide(Decision.ReadTheTruth); }); foreach (string s in new[] { "synth_1", "synth_2", "synth_3" }) extra.Add(Dev(s));

            B("Find the stairs. North, at the end of this hall.").Save("m3_start").At(() => SpotAt("m3_growth")).Begin(() => director.pressure = 0.5f).Until(() => Near(At("grow_nw"), 5));
            B("The way is grown shut. Fire will not get through that.", "The laboratory called Imaging has a screen with formulas.").At(() => SpotAt("m3_screen")).Begin(() => { Say("v_lab"); Say("v_formula"); Learn(Creature.Spore, Insight.Behaviour); }).Until(() => Near(At("synth_screen"), 3));
            B("The screen is dead: its board has burnt out.", "There are spares in Cold Storage. Its doors are frozen. Use the duct above Chemistry.").Save("m3_screen").Use("s_board").Begin(() => { Need(ItemKind.Board, "m3_board"); Say("v_power"); Bring(6); director.pressure = 0.8f; }).Until(() => Done("s_board")).Then(() => { TakeAway(ItemKind.Board); Finish("s_board"); dead.Remove(Dev("synth_screen")); });
            B("Read the formula.", "Lay a hand on the screen and keep it there.").Use("synth_screen").Begin(() => { Bring(20); Sound("power_up", At("synth_screen"), 1, 16); }).Each(dt => Touch("synth_screen", 3, dt)).Until(() => Done("synth_screen")).Then(() => Finish("synth_screen"));
            B(recipe + ". In this order, from the left.", "Three bottles: one in Chemistry, one in Cold Storage, one where it is overgrown.").Save("m3_formula").Use("synth_1", "synth_2", "synth_3").Begin(() => { Bottles(); Bring(15); director.pressure = 1; }).Until(() => Now("synth_1").holds != ItemKind.None && Now("synth_2").holds != ItemKind.None && Now("synth_3").holds != ItemKind.None);
            B("Start the machine.", recipe + ". It will be loud.").Use("synth_start").Begin(() => Bring(15)).Each(dt =>
            {
                if (!pressed.Remove("synth_start")) return; bool full = true, right = true; for (int i = 0; i < 3; i++) { ItemKind k = Now("synth_" + (i + 1)).holds; if (k == ItemKind.None) full = false; if (k != order[i]) right = false; } Vec3 at = At("synth_start"); if (!full) { m.Say(EventKind.DeviceDenied, me.index, Dev("synth_start"), at); return; }
                if (right) { for (int i = 0; i < 3; i++) { DeviceNow n = Now("synth_" + (i + 1)); n.Set(DeviceFlags.Done, true); if (n.item >= 0) Vanish(S.items[n.item]); } Finish("synth_start"); Sound("power_up", at, 1, 30); m.MakeNoise(at, 34, -1); return; }
                for (int i = 0; i < 3; i++) { DeviceNow n = Now("synth_" + (i + 1)); n.holds = ItemKind.None; if (n.item < 0) continue; Item it = S.items[n.item]; n.item = -1; it.where = ItemWhere.World; it.socket = -1; it.asleep = false; Vec3 f = level.devices[n.index].Facing; it.velocity = f * 1.6f + Vec3.Up * 2; it.position += f * 0.2f; } m.Say(EventKind.SocketWrong, me.index, Dev("synth_start"), at); m.MakeNoise(at, 28, -1, true); Tell("Wrong order. " + recipe + ", from the left.", "It has thrown the bottles out.", "synth_1", "synth_2", "synth_3", "synth_start");
            }).Until(() => Done("synth_start")).Then(() => { for (int i = 1; i < 4; i++) Finish("synth_" + i); Finish("synth_start"); });
            B("Take the solvent to the growth. Throw it.", "It goes off where it lands. There is more in the machine if you need it.").Save("m3_mix").Use("grow_nw").Begin(() => { Bring(10); Say("v_mix"); director.pressure = 1.2f; }).Each(dt => { Need(ItemKind.Charge, "m3_out"); Burn("grow_nw"); }).Until(() => !Grown("grow_nw")).Then(() => { TakeAway(ItemKind.Charge); Wither("grow_nw"); Now("grow_nw").value = 0; });
            B("Go. The stairs are behind it.", "It heard that.").At(() => SpotAt("m3_out2")).Begin(() => { Say("v_down"); director.relentless = true; Bring(0); After(1.2f, () => Brain(role?.actor)?.Set(me)); }).Until(() => In("NW1") && me.pose.head.x > -9.4f).Then(() => director.relentless = false);
        }

        // ---- 4

        void Below()
        {
            Lock("u_pump", "u_gate", "u_jam"); Lay("rules", "doors", "lunch", "knuckle", "flash", "paper"); Secret("STORE"); Supply(14); Arm("WORKS", ItemKind.FlareGun, ItemKind.Shells); Arm("PUMP", ItemKind.Axe); Arm("LOW", ItemKind.Shells); weak.Add(Dev("u_pump")); weak.Add(Dev("u_jam")); Director.Role role = null; Actor first = null;
            void Steps(Vec3 from, int n, float every, float loud) { for (int i = 0; i < n; i++) Sound(i % 2 == 0 ? "slam" : "land", from, loud * (0.4f + 0.6f * i / n), 60, 0.62f, i * every); }
            void Upper(float wait) { role ??= director.Cast(Creature.Brute, wait, null, "MAIN", "CROSS", "PUMP"); } void Lower(float wait) { if (role != null && role.grounds.Contains(level.Find("MAIN").id)) { director.Dismiss(true); role = null; } role ??= director.Cast(Creature.Brute, wait, null, "LOW", "LOWN"); if (plan.plus && director.cast.Count < 2) director.Cast(Creature.Stalker, wait + 25, null, "LOW", "LOWN", "SHAFT", "CRAWLB"); }

            B("The road goes north. Something has been using it.", "Stay close to the walls.").At(() => SpotAt("doors")).Begin(() => { director.pressure = 0.4f; After(4, () => Steps(new Vec3(0, 0, 40), 5, 1.1f, 0.7f)); }).Until(() => In("MAIN") && me.pose.head.z > 8.4f);
            B("Listen.", "It is on the road. Look for a way that is too small for it.").At(() => new Vec3(4.3f, 0.5f, 13)).Save("start").Begin(() =>
            {
                Steps(new Vec3(-9, 0, 16), 6, 0.95f, 1); After(2, () => { Spot s = SpotOf("main_far"); first = Release(Creature.Brute, s.position, s.yaw, true); Brain(first)?.Send(new Vec3(0, 0.9f, 8.5f), 1.7f, () => { Learn(Creature.Brute, Insight.Behaviour); Brain(first)?.Send(SpotAt("main_off"), 1.7f, () => { }); }); Say("v_brute", null, 1); }); After(9, () => { HunterBrain h = Brain(first); if (h != null && !In("CRAWLA", "WORKS", "STAIR", "PUMP")) h.Set(me); });
            }).Each(dt => { if (first != null && first.used && Brain(first) is HunterBrain h && !h.OnErrand && !h.passive && In("CRAWLA", "PUMP") && Since0 > 20) h.Leave(me.pose.head, 20); }).Until(() => In("CRAWLA", "PUMP") && Since0 > 5);
            B("The gate to the shaft hangs on two weights. Both valves are in the pump hall.", "Broken walks, pipes, ladders. The water is cold, not deadly.").Save("pump").Use("u_valve1", "u_valve2").Begin(() =>
            {
                if (first != null && first.used) { HunterBrain h = Brain(first); if (h != null) { h.passive = false; role = director.Adopt(first, "MAIN", "CROSS", "PUMP"); h.Leave(me.pose.head, 14); } } else Upper(6); director.pressure = 0.7f; When(() => Done("u_valve1") || Done("u_valve2"), () => { Say("v_lost"); Steps(new Vec3(0, 0, 30), 4, 0.8f, 1); });
            }).Until(() => Done("u_valve1") && Done("u_valve2")).Then(() => { Finish("u_valve1"); Finish("u_valve2"); });
            B("The gate is open. So is the way in here.", "Not through the big door. The crawl is still too small for it.").At(() => SpotAt("cross")).Save("pump").Begin(() =>
            {
                Upper(3); Open("u_gate", false, 0.25f); director.pressure = 1.2f; Knock("u_pump", 3, 1.1f, () => { DeviceNow n = Now("u_pump"); if (!n.Has(DeviceFlags.Broken)) { n.health = 0; n.Set(DeviceFlags.Locked, false); n.Set(DeviceFlags.Broken, true); m.Say(EventKind.DoorBroken, role?.actor?.index ?? -1, n.index, At("u_pump")); m.MakeNoise(At("u_pump"), 40, -1); } Actor a = role?.actor; if (a == null || !a.used) { Spot s = SpotOf("main_far"); a = Release(Creature.Brute, s.position, s.yaw); role?.Take(a); } Brain(a)?.Nudge(new Vec3(5, 0.9f, 32.6f)); });
            }).Until(() => In("SHAFT") || In("CROSS") && me.pose.head.x < -13.4f).Then(() => { Now("u_pump").Set(DeviceFlags.Locked, false); Now("u_pump").Set(DeviceFlags.Broken, true); Now("u_gate").Set(DeviceFlags.Locked, false); Now("u_gate").value = 1; });
            B("Down. The lift is gone, the shaft is not.", "Pipes on every side, and a few landings. It is a long way down.").Save("cross").At(() => SpotAt("shaft_low")).Begin(() => { When(() => me.pose.head.y < -6, () => Say("a_below")); Actor thin = null; When(() => In("SHAFT") && me.pose.head.y < -3.4f, () => { Vec3 top = SpotAt("cross"); Sound("scratch", top + Vec3.Up, 0.9f, 30); After(1.6f, () => { if (me.pose.head.y < -9 || !Hidden(top)) return; thin = Release(Creature.None, top, 0, false, Variant.Crawler); HunterBrain h = Brain(thin); if (h == null) return; h.Grounds = new HashSet<int> { level.Find("SHAFT").id, level.Find("CROSS").id }; h.Send(me.pose.head + Vec3.Up * 0.5f, plan.difficulty == Difficulty.Story ? 1.6f : 2.4f, () => { }); After(26, () => { if (Brain(thin) is HunterBrain b) b.Leave(me.pose.head, 40); }); }); }); }).Until(() => In("SHAFT", "LOW") && me.pose.head.y < -9.8f);
            B("Follow the water north.", "There is a crawl beside this road, too.").Save("shaft_low").At(() => SpotAt("jam")).Begin(() => { director.pressure = 0.9f; Lower(3); }).Until(() => Near(At("u_jam"), 3.4f));
            B("The gate is jammed. You will not get it open. It would.", "Make a noise here, and be somewhere else when it comes.").Save("jam").Use("u_jam").Begin(() => { Lower(0); director.pressure = 1; Steps(new Vec3(-6, -12, 15), 5, 0.9f, 1); }).Each(dt =>
            {   // whatever is loud near the gate brings it, and it does not stop for a gate
                if (Since0 < 3 || rammed) return; bool loud = false; foreach (Noise n in m.noises) if (m.time - n.time < 0.2f && n.radius > 7 && Vec3.Distance(n.position, At("u_jam")) < 7) loud = true; if (!loud && Since0 < 45) return; rammed = true; Actor a = role?.actor; if (a == null || !a.used || !a.Up) { Spot s = SpotOf("lown_far"); if (Hidden(s.position) || Vec3.Distance(s.position, me.pose.head) > 14) { a = Release(Creature.Brute, s.position, s.yaw); role?.Take(a); } else { rammed = false; return; } }
                Sound("brute_roar", a.pose.head, 1, 60); News("It is coming. Get off the road.", "brute"); Brain(a)?.Send(new Vec3(0.6f, -11.1f, 28.8f), 5.4f, () => { DeviceNow n = Now("u_jam"); n.Set(DeviceFlags.Locked, false); n.Set(DeviceFlags.Broken, true); n.health = 0; m.Say(EventKind.DoorBroken, a.index, n.index, At("u_jam")); m.MakeNoise(At("u_jam"), 40, -1); m.Stun(a, 3.2f, null); Learn(Creature.Brute, Insight.Weakness); }); foreach (Actor v in new[] { me }) After(0.1f, () => Ram(a));
            }).Until(() => Now("u_jam").Has(DeviceFlags.Broken)).Then(() => { Now("u_jam").Set(DeviceFlags.Locked, false); Now("u_jam").Set(DeviceFlags.Broken, true); });
            B("Through. Follow the water out.", "It has only knocked itself silly.").Save("gate").At(() => SpotAt("out")).Begin(() => { Lower(4); director.relentless = true; }).Until(() => In("CULVERT") && me.pose.head.x > 17.6f);
        }
        bool rammed;
        /// <summary>Whoever stands in its way while it runs is thrown aside.</summary>
        void Ram(Actor a) { if (!a.used || Brain(a)?.OnErrand != true) return; if (me.Up && Vec3.Distance(a.pose.head, me.pose.head) < 1.3f) m.Hurt(me, a, 45, (me.pose.head - a.pose.head).Flat.Normalized * 4 + Vec3.Up * 2); After(0.1f, () => Ram(a)); }
    }
}
