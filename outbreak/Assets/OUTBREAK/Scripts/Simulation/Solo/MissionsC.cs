using System;

namespace Outbreak.Simulation
{
    /// <summary>5 THE FLOODLINE, 6 THE VOICES and 7 THE BLOOM.</summary>
    public sealed partial class Story
    {
        // ---- 5

        Boss large;
        /// <summary>Seconds until the water is live again, or how long it still is (below zero).</summary>
        float live = 5; bool charged; float flooded = 1;
        /// <summary>Water with current in it: a crack, four seconds of peace, two seconds in which nobody should touch it.</summary>
        void LiveWater(float dt, string room, float level)
        {
            float was = live; live -= dt; bool easy = plan.difficulty == Difficulty.Story; Vec3 p = me.pose.head; float near = 0; for (int i = 0; i < 3; i++) { near = i; Vec3 at = new Vec3(Mathx.Clamp(p.x + rng.Range(-6f, 6f), 23, 43), level + 0.1f, Mathx.Clamp(p.z + rng.Range(-6f, 6f), -3.4f, 17)); if (was > 1 && live <= 1) Sound("arc", at, 0.5f, 34, 1.3f, i * 0.2f); if (was > 0 && live <= 0) { m.Say(EventKind.ArcFired, -1, this.level.Find(room).id, at); Sound("arc", at, 1, 40, 1, i * 0.12f); } }
            // whatever stands in it feels it as well: that is what it is good for
            if (was > 0 && live <= 0) foreach (Actor v in m.Actors) if (v.used && v.Up && v.Infected && v.pose.head.y - 0.7f < level && this.level.RoomAt(v.pose.head)?.name == room) { m.Wound(v, me, Harm.Shock, 22, 40, HitZone.Body, v.pose.Chest, Vec3.Up); m.Stun(v, 2.6f, me); }
            charged = live <= 0; if (live < (easy ? -1.2f : -2)) { live = easy ? 6.5f : 4.6f; Sound("power_down", p.WithY(level), 0.4f, 30, 1.4f); return; } if (!charged || me.immune > 0 || !me.Up || !In(room) || p.y - 0.62f > level) return; m.Hurt(me, null, 26, Vec3.Up * 3 + (Mid(room) - p).Flat.Normalized * 0.4f); me.immune = 1.4f; m.Say(EventKind.ArcFired, me.index, -1, p.WithY(level));
        }
        void Floodline()
        {
            Lock("exit_hoist", "shutter_turbine"); Grow("grow_ce"); S.flood = 1; Lay("m5_load", "m5_water", "m5_last", "m5_cross", "m5_vest"); Secret("SUMP"); Supply(12, r => r.name == "REACTOR" || r.name == "TURB" || r.name == "NE1"); Arm("REACTOR", ItemKind.BoltGun, ItemKind.Bolts); Arm("TURB", ItemKind.Bolts, ItemKind.Bolts); weak.Clear(); director.pressure = 0.4f; Director.Role role = null; float target = 1; bool rising = false; string[] drains = { "drain_1", "drain_2", "drain_3" };
            float Level() => -5.5f + 1.75f * S.flood; int Open3() { int n = 0; foreach (string d in drains) if (Done(d)) n++; return n; } When(() => In("REACTOR"), () => Say("v_reactor")); When(() => In("REACTOR") && me.pose.head.y < 0.4f, () => { Say("v_rail"); });
            void Water(float dt) { if (!rising) target = 1 - Open3() / 3f; if (Math.Abs(S.flood - target) > 0.002f) S.flood += Mathx.Clamp(target - S.flood, -dt / 9, rising ? dt / 46 : dt / 9); LiveWater(dt, "REACTOR", Level()); } void Bring(float wait, Creature c = Creature.Stalker) { if (role == null) role = director.Cast(c, wait, null, "REACTOR", "TURB", "NE1"); if (plan.plus && director.cast.Count < 2) director.Cast(Creature.Howler, wait + 30, null, "REACTOR", "TURB", "NE1"); }

            B("Into the reactor hall.").Save("m5_start").At(() => SpotAt("m5_top")).Each(Water).Until(() => In("REACTOR") && me.pose.head.x > 23.4f);
            B("Open the three drains. The water is live: a crack, then count to four.", "One up here, two on the ledges below. Stay out of the water while it hums.").Save("m5_top").Use(drains).Begin(() => { foreach (string d in drains) { string n = d; When(() => Done(n), () => { Sound("power_up", At(n), 0.8f, 40); Sound("splash", At(n) + Vec3.Down * 4, 1, 40, 0.6f, 0.6f); m.Say(EventKind.FloodOver, -1, -1, At(n)); if (Open3() == 1) { Bring(24); director.pressure = 0.7f; } if (Open3() == 2) { Bring(4); Sound("distant", new Vec3(33, -4, 7), 1, 60); } }); } }).Each(Water).Shows(() => Open3() / 3f).Until(() => Open3() == 3).Then(() => { foreach (string d in drains) Finish(d); if (At < 0) S.flood = 0; Open("shutter_turbine", false, 0.4f); });
            B("The pumps are running. Something in the turbine hall is taking all the power.", "The shutter in the south wall is open now.").Save("m5_ledge").Use("s_load").Begin(() => { large ??= new Boss(this, Variant.Prototype, "TURB"); large.Stand(new Vec3(25.4f, 0, -11.6f), 0.6f); director.Dismiss(); role = null; director.pressure = 0.2f; }).Each(Water).Each(dt => { if (Near(At("s_load"), 3)) Touch("s_load", 3.5f, dt); }).Until(() => Done("s_load")).Then(() => Finish("s_load"));
            // the first one that lived has stood here the whole time, on the end of the cable
            B("That is what has been taking all the power.", "").Save("m5_turb").Use("breaker_c", "gen_turbine_crank").Begin(() =>
            {
                director.Dismiss(true); role = null; director.pressure = 0; director.least = Dread.Hunt; boss = (large ??= new Boss(this, Variant.Prototype, "TURB")).Stand(new Vec3(25.4f, 0, -11.6f), 0.6f).With("breaker_c").With("gen_turbine_crank"); boss.Hinted = h => Tell("That is what has been taking all the power.", h, "breaker_c", "gen_turbine_crank"); Flicker(Zone.Reactor, 1.2f); After(1.4f, () => boss?.Wake());
            }).Each(Water).Shows(() => boss?.Left ?? -1).Until(() => boss == null || boss.Dead).Then(() => { boss = null; large = null; director.least = Dread.Calm; DeviceNow n = Now("breaker_c"); n.value = 0; n.Set(DeviceFlags.Done, false); n.Set(DeviceFlags.Locked, false); });
            B("81 per cent. All of it goes down.", "The hoist needs power from somewhere. There is a breaker on the wall.").Save("m5_turb").Use("breaker_c").Begin(() => { Say("v_eighty"); Say("v_hoist"); Bring(20); }).Each(Water).Until(() => Done("breaker_c")).Then(() => Finish("breaker_c"));
            B("That was the pumps. The water is coming back.", "Up and across, to the hoist on the east side. Pull its lever.").Save("m5_turb").Use("call_hoist").Begin(() =>
            {
                rising = true; target = 1; Power(Zone.Reactor, false); Sound("power_down", At("breaker_c"), 1, 60); Sound("siren_loop", At("exit_hoist") + Vec3.Up * 2, 0.6f, 60); m.Say(EventKind.Flood, -1, -1, Vec3.Zero, 45); director.relentless = true; director.pressure = 1.4f; Bring(0); After(5, () => { if (Brain(role?.actor) is HunterBrain h && !Sees(h.Body.pose.head)) h.Nudge(new Vec3(30, 1, -2)); });
            }).Each(Water).Until(() => Done("call_hoist")).Then(() => Finish("call_hoist"));
            B("It is coming down. Stay alive until it is here.", "It takes a while. It always does.").At(() => new Vec3(47.2f, 0.9f, 7)).Begin(() => { rising = true; target = 1; Open("exit_hoist", false, 0.075f); Sound("lift_loop", At("exit_hoist"), 1, 40); m.MakeNoise(At("exit_hoist"), 40, -1); Bring(0); After(2, () => Brain(role?.actor)?.Set(me)); }).Each(Water).Until(() => In("HOIST")).Then(() => { Power(Zone.Reactor, true); });
            B("Down with the door.", "Pull the lever inside.").Use("m5_door").At(() => new Vec3(47.2f, 0.9f, 7)).Begin(() => beats[At].quiet = true).Each(Water).Until(() => { if (Done("m5_door") && Now("exit_hoist").goal != 0 && Value("exit_hoist") > 0.02f) { DeviceNow n = Now("exit_hoist"); n.goal = 0; n.rate = 1.3f; } return In("HOIST") && Value("exit_hoist") < 0.03f; }).Then(() => Shut("exit_hoist", true, true));
        }

        // ---- 6

        void Voices()
        {
            Lock("r_deck", "r_behind", "r_lift"); Lay("traffic", "onwren", "admin", "wren", "jar", "words"); Secret("UNDER"); Supply(14, r => r.name != "WAY" || Has(Decision.OpenedForVoice)); Arm("SORT", ItemKind.Disperser, ItemKind.CartDaze); Arm("SWITCH", ItemKind.CartBlind); Arm("RELAY", ItemKind.Baton); director.Safe("LANDING", "LIFT"); Director.Role role = null; float fan = 0; Actor other = null; string[] all = { "HALL", "SORT", "SWITCH", "RELAY" };
            Vec3 Speaker() { Vec3 best = me.pose.head; float d = 99; foreach (Vec3 v in new[] { new Vec3(0, 2.8f, 14), new Vec3(8, 2.8f, 13), new Vec3(-8, 3, 13), new Vec3(0, 4.4f, 29), new Vec3(12, 2.6f, 27), new Vec3(-14, 3, 48), new Vec3(0, 6, 40), new Vec3(-18, 2.4f, 50) }) { float x = Vec3.Distance(v, me.pose.head); if (x < d) { d = x; best = v; } } return best; }
            void Bring(float wait) { role ??= director.Cast(Creature.Howler, wait, null, all); if ((plan.plus || plan.difficulty == Difficulty.Nightmare) && director.cast.Count < 2) director.Cast(plan.plus ? Creature.Warden : Creature.Stalker, wait + 45, null, all); }
            void Fan(float dt) { if (pulled.Remove("r_fan") && fan <= 0) { fan = 34; Sound("generator_start", SpotAt("fan"), 1, 50); } if (fan <= 0) return; float was = fan; fan -= dt; if ((int)(was * 0.5f) != (int)(fan * 0.5f)) { m.MakeNoise(SpotAt("fan"), 30, -1, true); Sound("generator_loop", SpotAt("fan"), 0.9f, 40); } if (fan <= 0) { Sound("power_down", SpotAt("fan"), 0.8f, 30); DeviceNow n = Now("r_fan"); n.value = 0; n.Set(DeviceFlags.Done, false); } } extra.Add(Dev("r_fan"));
            int Modules() { int n = 0; for (int i = 1; i < 4; i++) if (Now("r_" + i).holds != ItemKind.None) n++; return n; }

            B("The relay room is at the end of the hall. Walk on the carpet.", "Metal rings. Cloth does not.").At(() => SpotAt("corr")).Begin(() => { director.pressure = 0.5f; Say("w_hello", Speaker, 5); When(() => In("HALL") && me.pose.head.z > 12, () => { Sound("howler_idle", new Vec3(0, 2, 30), 0.9f, 50); }); }).Each(Fan).Until(() => In("RELAY") || In("HALL") && me.pose.head.z > 18);
            B("The relay is missing three modules. Bring them back.", "One where the post was sorted, one where the noise comes from, one where the voice sat. The ventilation covers any other sound.").Save("corr").Use("r_1", "r_2", "r_3").Begin(() =>
            {
                Bring(12); director.pressure = 0.7f; foreach ((int i, string s) in new[] { (0, "mod1"), (1, "mod2"), (2, "mod3") }) if ((flags & 2u << i) == 0) { Spot at = SpotOf(s); Item it = m.Spawn(ItemKind.Module, at.position + Vec3.Up * 0.05f, at.yaw); }
                After(40, () => { if (!In("BOOTH")) Say("w_hello", Speaker); });
            }).Each(Fan).Shows(() => Modules() / 3f).Until(() => Modules() == 3).Then(() => { for (int i = 1; i < 4; i++) Finish("r_" + i); });
            B("Hear what was recorded.", "The screen on the east wall. Keep a hand on it.").Save("relay").Use("r_messages").Begin(() => { Sound("power_up", At("r_2"), 1, 30); Bring(12); }).Each(Fan).Each(dt => Touch("r_messages", 3.5f, dt)).Until(() => Done("r_messages")).Then(() => Finish("r_messages"));
            float still = 0; B("Off the floor. Be quiet.", "On top of something, under something, in something. Until it is gone.").Save("relay").Begin(() =>
            {
                Say("a_recovered", Speaker); Say("m_first"); Flicker(Zone.Labs, 1.2f); After(6.5f, () => { Bring(0); Actor a = role?.actor; if (a == null || !a.used) { Spot s = SpotOf("hall_far"); foreach (string n in new[] { "hall_far", "corr", "traffic" }) if (Hidden(SpotAt(n))) { s = SpotOf(n); break; } a = Release(Creature.Howler, s.position, s.yaw); role?.Take(a); } Brain(a)?.Send(SpotAt("relay_mid"), 1.5f, () => { }); });
            }).Each(dt => { Fan(dt); bool moving = me.pose.velocity.FlatLength > 1.1f; still = moving ? Math.Max(0, still - dt * 0.5f) : still + dt; }).Shows(() => Mathx.Clamp01(still / 13)).Until(() => still > 13 && Since0 > 14 && !director.Hunted || Since0 > 75).Then(() => { Open("r_deck", false, 0.5f); });
            B("There is a way out behind the dishes, somebody says.", "Out on the deck.").At(() => SpotAt("deck")).Begin(() => { After(1, () => Brain(role?.actor)?.Leave(me.pose.head, 25)); Say("w_way", Speaker, 1); }).Each(Fan).Until(() => In("DECK")).Then(() => { Now("r_deck").Set(DeviceFlags.Locked, false); });
            B("Mara: turn the big dish to residential. The voice: open the service door in the west wall.", "The dish is loud. The door is not. It is up to you.").Save("deck").Use("r_dish").Begin(() =>
            {
                director.Dismiss(true); role = null; all = new[] { "DECK", "RELAY", "HALL" }; Bring(10); director.pressure = 1; Say("m_name"); Say("m_dish"); extra.Add(Dev("r_voice")); When(() => Value("r_dish") > 0.3f, () => { m.MakeNoise(At("r_dish"), 45, -1, true); Sound("howler_scream", new Vec3(8, 1, 40), 0.6f, 70); Bring(0); });
                When(() => In("DECK") && Near(At("r_voice"), 6), () => Say("w_way", () => At("r_voice") + Vec3.Up));
                When(() => Done("r_voice") || pulled.Contains("r_voice"), () =>
                {
                    flags |= 1; save.Decide(Decision.TrustedVoice); Say("w_open", () => At("r_behind") + Vec3.Up, 0.4f); Open("r_behind", false, 0.8f); When(() => In("WAY") && me.pose.head.z < 51.6f, () => { Shut("r_behind", true); Learn(Creature.Howler, Insight.Behaviour); Say("w_nine", () => SpotAt("way_howler"), 1.2f); Flicker(Zone.Containment, 0.8f); After(3.4f, () => { Spot s = SpotOf("way_howler"); if (Vec3.Distance(s.position, me.pose.head) > 5) { other = Release(Creature.Howler, s.position, s.yaw, true); Brain(other)?.Send(SpotAt("way"), 1.6f, () => { }); After(1.8f, () => Brain(other)?.Set(me)); } }); });
                });
            }).Each(dt => { Fan(dt); if (Value("r_dish") > 0.05f && !Done("r_dish") && (int)(clock * 0.5f) != (int)((clock - dt) * 0.5f)) m.MakeNoise(At("r_dish"), 24, -1); }).Until(() => Done("r_dish")).Then(() => { Finish("r_dish"); Open("r_lift", false, 0.2f); if ((flags & 1) == 0) save.decisions &= ~(1u << (int)Decision.TrustedVoice); });
            float held = 0; B("The lift to the gardens is running. Everything heard it.", "East side of the deck. Get in, pull the lever.").Save("dish").Use("r_down").At(() => SpotAt("in")).Begin(() => { Bring(0); director.relentless = true; director.pressure = 1.5f; Say("m_come"); Sound("lift_loop", At("r_lift"), 1, 40); After(2, () => { foreach (HunterBrain h in Hunters) h.Set(me); }); }).Each(dt => { if (Done("r_down") && In("LIFT")) held += dt; }).Until(() =>
            {
                if (Done("r_down") && Now("r_lift").goal != 0 && Value("r_lift") > 0.02f) { DeviceNow n = Now("r_lift"); n.goal = 0; n.rate = 1.4f; } // Whatever stands in the door does not hold the lift for ever.
                return In("LIFT") && Done("r_down") && (Value("r_lift") < 0.03f || held > 7);
            }).Then(() => Shut("r_lift", true, true));
        }
        bool Has(Decision d) => save.Decided(d);

        // ---- 7

        bool cured; public override void Cured() => cured = true;
        /// <summary>The fever: it climbs by itself, faster in the haze.</summary>
        void Fever(float dt) { if (cured || !me.Up) return; float cap = plan.difficulty == Difficulty.Story ? 0.72f : 0.94f, pace = plan.difficulty switch { Difficulty.Story => 0.0006f, Difficulty.Normal => 0.0011f, Difficulty.Hard => 0.0016f, _ => 0.0021f }; if (me.infection < cap) me.infection = Math.Min(cap, me.infection + pace * dt); }
        void Bloom()
        {
            Lock("b_first", "b_pipes", "b_press_door", "b_wash", "b_exit"); Lay("plan", "delay", "notes", "jar", "stabdesign", "tags"); Secret("ROOTS"); Supply(14, r => r.name != "WASH" && r.name != "STEPS"); Arm("POT", ItemKind.Disperser, ItemKind.CartClean); Arm("PIPES", ItemKind.Axe); Arm("PRESS", ItemKind.CartSlow); Unlock("b_pipes"); director.Safe("LOCK", "POT", "STEPS"); Director.Role role = null; bool rain = false; float haze = 0; me.infection = Math.Max(me.infection, 0.32f); (float x, float z)[] low = { (0, 12), (-5, 15), (4, 16), (1, 21), (8, 14), (-8, 10) };
            void Bring(float wait) { role ??= director.Cast(Creature.Spore, wait, null, "BED", "GLASS", "PIPES"); if ((plan.plus || plan.difficulty == Difficulty.Nightmare) && director.cast.Count < 2) director.Cast(plan.plus ? Creature.Howler : Creature.Stalker, wait + 40, null, "BED", "GLASS", "PIPES"); }
            void Haze(float dt) { Fever(dt); if (rain || (haze -= dt) > 0) return; haze = 7.5f; foreach ((float x, float z) in low) m.AddHazard(HazardKind.SporeCloud, new Vec3(x, 0.9f, z), 2.6f, 9, -1); }
            void Close(string g, float after) => After(after, () => { if (!Near(At(g), 1.8f)) { Grow(g, false); Sound("spore_burst", At(g), 1, 30); Learn(Creature.Spore, Insight.Strength); } });

            B("You are burning up. Voss says there is a plant.", "Through the garden lock.").At(() => Since0 > 9 ? SpotAt("bed") : SpotAt("lock")).Begin(() => { director.pressure = 0.4f; Say("v_bloom", null, 1); After(9, () => Open("b_first", false, 0.4f)); }).Each(Fever).Until(() => In("BED")).Then(() => Now("b_first").Set(DeviceFlags.Locked, false));
            B("The haze lies on the ground. Get over it, or wash it out of the air.", "There is a walk above the bed. The irrigation valve is in the east.").Save("bed").Use("b_rain").Begin(() => { Say("v_air"); Say("m_bloom", null, 14); Bring(26); director.pressure = 0.7f; }).Each(Haze).Until(() => Done("b_rain")).Then(() => { Finish("b_rain"); rain = true; });
            B("The air is clearing. The glasshouse is to the north.", "Something in there does not like the water.").Save("pipes").At(() => SpotAt("glass")).Begin(() => { Sound("water_loop", new Vec3(0, 5, 14), 1, 50); Sound("splash", new Vec3(4, 4, 12), 0.7f, 40); foreach (Hazard h in S.hazards) if (h.kind == HazardKind.SporeCloud) h.timer = Math.Min(h.timer, 1.5f); Bring(4); Close("g_mid", 3); }).Each(Haze).Until(() => In("GLASS"));
            B("The white one, at the far end. Take it whole.", "What floats will sink under you. Do not stand still on it.").Save("glass").At(() => SpotAt("flower")).Begin(() => { Need(ItemKind.Flower, "flower"); Bring(14); director.pressure = 0.8f; When(() => me.pose.head.z > 31, () => Say("v_flower")); }).Each(Haze).Until(() => Carries(ItemKind.Flower)).Then(() => Open("b_press_door", false, 0.6f));
            B("To the press, on the east side. It has felt that.", "Lay the flower into the press.").Save("flower").Use("b_press").Begin(() => { Need(ItemKind.Flower, "flower"); Bring(0); director.pressure = 1.2f; Sound("howler_scream", new Vec3(0, -2, 38), 0.4f, 60, 0.6f); Flicker(Zone.Containment, 0.7f); Close("g_bed", 1); Learn(Creature.Spore, Insight.Behaviour); }).Each(Haze).Until(() => Now("b_press").holds == ItemKind.Flower).Then(() => { TakeAway(ItemKind.Flower); DeviceNow n = Now("b_press"); n.Set(DeviceFlags.Done, true); if (n.item >= 0) Vanish(S.items[n.item]); });
            B("Press it.", "Turn the crank. It takes a while, and it is not quiet.").Save("press").Use("b_crank").Begin(() => { Finish("b_press"); Bring(6); Shut("b_press_door"); When(() => Value("b_crank") > 0.5f, () => Knock("b_press_door", 5, 1.2f, () => { DeviceNow n = Now("b_press_door"); n.Set(DeviceFlags.Locked, false); n.Set(DeviceFlags.Broken, true); m.Say(EventKind.DoorBroken, -1, n.index, At("b_press_door")); })); }).Each(Haze).Until(() => Done("b_crank")).Then(() => Finish("b_crank"));
            B("Take it.", "Hold it, press the trigger, and keep it pressed.").At(() => SpotAt("serum")).Begin(() => { Bring(4); }).Each(dt => { Haze(dt); if (!cured) Need(ItemKind.Serum, "serum"); }).Until(() => cured).Then(() => { cured = true; me.infection = 0; TakeAway(ItemKind.Serum); save.Decide(Decision.TookSample); Open("b_wash", false, 0.5f); });
            B("Out through the washdown, while your head is clear.", "Whatever grows shut can be struck open.").Save("press").At(() => SpotAt("steps")).Begin(() => { Say("v_better"); Bring(0); director.relentless = true; director.pressure = 1.5f; Close("g_press", 0.2f); Close("g_wash", 1); Open("b_exit", false, 0.25f); When(() => In("WASH"), () => { foreach (HunterBrain h in Hunters) h.Set(me); }); Learn(Creature.Spore, Insight.Weakness); }).Until(() => In("STEPS"));
            B("").Begin(() => { beats[At].quiet = true; Shut("b_exit", true); director.Dismiss(); }).Until(() => Since0 > 3);
        }
    }
}
