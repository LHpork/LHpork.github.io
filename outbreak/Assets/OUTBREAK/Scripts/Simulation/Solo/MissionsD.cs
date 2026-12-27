using System;

namespace Outbreak.Simulation
{
    /// <summary>8 NO ONE LEFT and 9 CONTAINMENT ZERO.</summary>
    public sealed partial class Story
    {

        // ---- the people of Site 09

        static Cosmetics.Outfit Dress(int suit, int trim, int glow, int pattern, int eyes, int head, int back, int gloves, int number) => new Cosmetics.Outfit { suit = (byte)suit, trim = (byte)trim, glow = (byte)glow, pattern = (byte)pattern, eyes = (byte)eyes, head = (byte)head, back = (byte)back, gloves = (byte)gloves, number = (ushort)number };
        Companion Person(string name, Cosmetics.Outfit o, string spot, bool here = true) { Spot s = SpotOf(spot); Companion c = Meet(name, o.Look, o.LookHead, o.LookBack, s.position, s.yaw); c?.Stay(); Ensoul(c, book.Person(IdOf_(name))); return c; }
        static ushort IdOf_(string name) => name switch { "MARA" => Chronicle.Mara, "DR. OKAFOR" => Chronicle.Ines, "TOMAS" => Chronicle.Tomas, "ANNA" => Chronicle.Anna, _ => Chronicle.Voss };
        static readonly Cosmetics.Outfit mara_ = Dress(10, 2, 2, 1, 2, 1, 5, 1, 117), ines_ = Dress(4, 1, 1, 0, 1, 0, 2, 0, 31), tomas_ = Dress(6, 3, 1, 5, 0, 5, 4, 4, 204), anna_ = Dress(11, 5, 5, 0, 0, 4, 0, 0, 205);
        /// <summary>What somebody looks like, wherever one meets them.</summary>
        public static (uint look, ushort head, ushort back) LookOf(Soul s) { if (s.id > Chronicle.Anna) return (s.look, s.head, s.back); Cosmetics.Outfit o = s.id switch { Chronicle.Mara => mara_, Chronicle.Ines => ines_, Chronicle.Tomas => tomas_, _ => anna_ }; return (o.Look, o.LookHead, o.LookBack); }
        /// <summary>Mara Lindqvist, Security.</summary>
        Companion Mara(string spot) { Companion c = Person("MARA", mara_, spot); if (c != null) c.ducked = down => { if (Vec3.Distance(c.Body.pose.head, me.pose.head) < 12) Say(down ? "m_hide" : "m_clear", () => c.Body.pose.head); }; return c; }
        /// <summary>What becomes of somebody. Whoever stays behind is missed by those who knew that they were there.</summary>
        void Fates(Soul s, bool safe) { s.fate = safe ? Fate.Refuge : Fate.Lost; s.seen = book.Now; if (safe) s.mind.Believe(Known.IsAt, You, Here, 0.6f, book.Now); }
        void Settle(Decision d, bool yes) => save.Decide(d, yes);
        Func<Vec3> Mouth(Companion c) => () => c.Body.pose.head;

        // ---- 8

        void NoOneLeft()
        {
            Lock("q_post", "q_square", "q_side", "q_gate", "q_office"); Lay("notice", "letter", "recovered", "signed", "suit", "carving"); Secret("LAUNDRY"); Supply(16, r => r.name != "HEAD" && r.name != "GATE" && r.name != "LAUNDRY"); Arm("FLAT1", ItemKind.Pipe); Arm("CANTEEN", ItemKind.BoltGun, ItemKind.Bolts); Arm("SICK", ItemKind.Baton); director.Safe("HEAD", "POST", "LAUNDRY", "GATE"); weak.Clear();
            Director.Role role = null; Companion mara = null, ines = null; string[] street = { "STREET", "CANTEEN", "FLAT1", "FLAT2", "WING", "SICK", "KITCHEN" }; bool Free() => (flags & 1) != 0; void Bring(Creature c, float wait, params string[] where) { if (role == null) role = director.Cast(c, wait, null, where); if ((plan.plus || plan.difficulty == Difficulty.Nightmare) && director.cast.Count < 2) director.Cast(plan.plus ? Creature.Spore : Creature.Howler, wait + 50, null, where); }
            extra.Add(Dev("q_lever")); extra.Add(Dev("q_jack")); extra.Add(Dev("q_radio"));

            // whoever is here, and may be found or not
            mara = Mara("mara"); ines = Person("DR. OKAFOR", ines_, "ines"); ines.careful = false; ines.Body.life = Life.Downed; ines.Body.timer = 99999; Companion tomas = Person("TOMAS", tomas_, "tomas"), other = Person("ANNA", anna_, "child"); tomas.careful = other.careful = false;
            void MaraOut(bool now) { flags |= 1; Mark_(mara.soul, Deed.Freed, 95, 80, 0.3f, 0.5f); Open("q_post", now); Finish("q_lever"); if (now) { mara.Follow(); return; } After(1.4f, () => { Say("m_free", Mouth(mara)); mara.Follow(); }); }
            void InesOut(bool now) { flags |= 2; Mark_(ines.soul, Deed.Rescued, 95, 80, 0.3f, 0.6f); Finish("q_jack"); ines.Body.life = Life.Active; ines.Body.health = 100; if (now) { m.Warp(ines.Body, SpotAt("ines_home"), 0); ines.Stay(); return; } Say("i_thanks", Mouth(ines), 0.6f); if (save.Found(Outbreak.Simulation.Find.In(2)[5].id)) Say("i_truth", Mouth(ines), 0.5f); News("Dr. Okafor is free. She knows a place to hide", "people"); save.xp += 150; save.Count(SoloStat.Rescues); After(8, () => ines.Go(SpotAt("ines_home"), 2)); }
            if (Free()) MaraOut(true); else { When(() => Near(SpotAt("post_out"), 6) && !Free(), () => { Say("m_door", () => At("q_post")); Sound("pound", At("q_post"), 0.8f, 26); }); When(() => Done("q_lever"), () => { save.xp += 150; save.Count(SoloStat.Rescues); MaraOut(false); }); }
            if ((flags & 2) != 0) InesOut(true); else { When(() => Near(ines.Body.pose.head, 13) && me.pose.head.x < -8, () => Say("i_help", Mouth(ines))); When(() => Done("q_jack"), () => InesOut(false)); }
            if ((flags & 4) != 0) Finish("q_radio"); else When(() => Done("q_radio"), () => { flags |= 4; Finish("q_radio"); Say("t_radio", () => At("q_radio")); Say("t_stay", () => At("q_radio"), 0.8f); foreach (Companion c in new[] { tomas, other }) Mark_(c.soul, Deed.Promised, 90, 40, 0.1f); save.xp += 60; });
            When(() => Free() && In("CANTEEN") && Near(mara.Body.pose.head, 9), () => Say("m_canteen", Mouth(mara), 1)); When(() => Free() && director.Escapes > 0 && director.Dread <= Dread.Unease && Near(mara.Body.pose.head, 9), () => Say("m_look", Mouth(mara), 0.5f)); Sound("pa_chime", new Vec3(0, 3, 14), 0.4f, 30);

            B("Somebody is knocking, on the left.", "The lever beside the security post opens it. Or walk on, to the canteen.").Use("q_lever").At(() => SpotAt("canteen")).Begin(() => { director.pressure = 0.3f; Say("a_buses", () => new Vec3(0, 3.4f, 20), 7); }).Until(() => Free() && Since0 > 8 || In("CANTEEN") || me.pose.head.z > 24);
            B("The square is shut. The switch is in the site office, behind the kitchen.", "The office wants a card. The manager lived at number 14.").Save("post_out").At(() => SpotAt("card")).Begin(() => { Bring(Creature.Stalker, 16, street); director.pressure = 0.8f; Need(ItemKind.KeycardAmber, "card"); }).Each(Radio).Until(() => Carries(ItemKind.KeycardAmber));
            B("The card opens the site office. Through the canteen, then the kitchen.", "Somebody is calling from the west wing. You do not have to go. You could.").Save("street_mid").Use("q_read").Begin(() => { Need(ItemKind.KeycardAmber, "card"); Bring(Creature.Stalker, 4, street); if (role?.actor != null) Brain(role.actor)?.Nudge(new Vec3(0, 1, 30)); }).Each(Radio).Until(() => Done("q_read")).Then(() => { Finish("q_read"); Open("q_office"); TakeAway(ItemKind.KeycardAmber); });
            B("The screen on the east wall. Keep a hand on it.", "It is the only one in the building that is still logged in.").Save("canteen").Use("q_signed").Begin(() => Bring(Creature.Stalker, 25, street)).Each(dt => { if (Near(At("q_radio"), 2.4f)) Radio(dt); else Touch("q_signed", 3, dt); }).Until(() => Done("q_signed")).Then(() => { Finish("q_signed"); Open("q_side"); Open("q_square", false, 0.4f); });
            B("There are no buses. The square is open.", "What came for the others comes for you.").Save("site").At(() => SpotAt("square")).Begin(() => { if (Free()) { mara.Go(SpotAt("site_mara"), 3, () => { mara.Point(At("q_signed"), 4); After(6, () => { if (mara.Now == Companion.Aim.Stay) mara.Follow(); }); }); Say("m_voss", Mouth(mara), 1.5f); Say("m_cells", Mouth(mara), 0.8f); } Say("a_buses", () => new Vec3(0, 7, 50), 3); Knock("q_office", 3, 1.2f); }).Until(() => In("SQUARE") && Since0 > 2);
            B("The bus gate: a brake to hold and a crank to turn.", "Hand on the brake plate first. It stays down for a while.").Save("square").Use("q_pad", "q_crank").Begin(() =>
            {
                director.Dismiss(true); role = null; Bring(Creature.Brute, 5, "SQUARE", "STREET", "SITE"); director.pressure = 1.2f; if (Free()) { mara.Hold(Dev("q_pad")); Tell("Mara has the brake. Turn the crank.", "She can hold it as long as it takes. You can not be seen that long.", "q_crank"); }
            }).Each(dt => { DeviceNow c = Now("q_crank"), p = Now("q_pad"); if (!c.Has(DeviceFlags.Done) && p.value < 0.1f) { if (c.value > 0.02f && (int)(clock * 2) != (int)((clock - dt) * 2)) Sound("device_no", At("q_crank"), 0.6f, 14); c.value = Math.Max(0, c.value - dt * 0.4f); } if (c.value > 0.05f && (int)(clock * 0.7f) != (int)((clock - dt) * 0.7f)) m.MakeNoise(At("q_crank"), 22, -1); }).Until(() => Done("q_crank")).Then(() => { Finish("q_crank"); Finish("q_pad"); Open("q_gate", false, 0.35f); });
            B("Go!", "Through the gate, and shut it behind you: the lever on the right.").Use("q_shut").At(() => SpotAt("in")).Begin(() => { director.relentless = true; director.pressure = 1.5f; Bring(Creature.Brute, 0, "SQUARE", "STREET", "SITE"); After(1, () => { foreach (HunterBrain h in Hunters) h.Set(me); }); if (Free()) mara.Go(SpotAt("in_mara"), 4.2f, () => mara.Stay()); }).Until(() =>
            {
                if (Done("q_shut") && Now("q_gate").goal != 0 && Value("q_gate") > 0.02f) { DeviceNow n = Now("q_gate"); n.goal = 0; n.rate = 1.4f; } return In("GATE") && Done("q_shut") && Value("q_gate") < 0.03f;
            }).Then(() => { Shut("q_gate", true, true); Fates(mara.soul, Free()); Fates(ines.soul, (flags & 2) != 0); Fates(tomas.soul, true); Fates(other.soul, true); Settle(Decision.SavedOfficer, Free()); Settle(Decision.SavedResearcher, (flags & 2) != 0); Settle(Decision.AnsweredRadio, (flags & 4) != 0); Settle(Decision.ReadTheTruth, (flags & 2) != 0 && save.Found(Outbreak.Simulation.Find.In(2)[5].id)); });
            B("").Begin(() => { beats[At].quiet = true; director.Dismiss(true); if (Free()) mara.Follow(); Sound("pound", At("q_gate"), 1, 40); Sound("pound", At("q_gate"), 1, 40, 0.9f, 1.3f); }).Until(() => Since0 > 4);
        }
        void Radio(float dt) { if (Near(At("q_radio"), 2.4f)) Touch("q_radio", 2, dt); }

        // ---- 9

        bool beaten;
        void ContainmentZero()
        {
            string[] cells = { "cell_w1", "cell_w2", "cell_w3", "cell_e1", "cell_e2", "cell_e3" }; Lock("shutter_alpha", "shutter_cells", "exit_lift", "hatch_alpha"); Lock(cells); Lay("m9_p1", "m9_p2", "m9_admin", "m9_keys", "m9_jar"); Secret("T_CELL"); Supply(16, r => r.name == "CELLS" || r.name == "OBS" || r.name == "CTRL" || r.name == "ST_NW" || r.name == "ST_NE" || r.name == "ALPHA" || r.name == "FREIGHT" || r.name == "HALL" || r.name == "C_S"); Arm("OBS", ItemKind.Pulser); Arm("CTRL", ItemKind.FlareGun, ItemKind.Shells); Arm("CELLS", ItemKind.Axe); Arm("FREIGHT", ItemKind.Bolts, ItemKind.Shells, ItemKind.BoltGun, ItemKind.CartSlow, ItemKind.Disperser);
            bool with = Has(Decision.SavedOfficer); Companion mara = with ? Mara("m9_mara") : null; mara?.Follow(); Director.Role warden = null; bool spared = (flags & 1) != 0; string[] rounds = { "CELLS", "OBS", "CTRL", "ST_NW", "ST_NE", "PRE", "NW1", "NE1" }; var inside = new System.Collections.Generic.List<Actor>();
            void Warden(float wait) { if (!spared) warden ??= director.Cast(Creature.Warden, wait, wait < 3 ? "m9_round" : null, rounds); }
            void Cage(Creature c, string spot) { Spot s = SpotOf(spot); Actor a = Release(c, s.position, s.yaw, true); if (a != null) inside.Add(a); }
            void Inmates() { inside.Clear(); Cage(Creature.Stalker, "m9_w1"); Cage(Creature.Howler, "m9_e1"); if (plan.difficulty >= Difficulty.Normal) Cage(Creature.Brute, "m9_w3"); if (plan.difficulty >= Difficulty.Hard) Cage(Creature.Spore, "m9_e3"); }
            // his keys: whoever has seen them knows what he wants to hear
            When(() => !spared && Seen(3) && warden?.actor != null && warden.actor.used && Vec3.Distance(warden.actor.pose.head, me.pose.head) < 9 && Sees(warden.actor.pose.head, 9), () => { spared = true; flags |= 1; save.Decide(Decision.SparedWarden); HunterBrain h = Brain(warden.actor); h?.Leave(me.pose.head, 9999); director.cast.Remove(warden); Learn(Creature.Warden, Insight.Behaviour); News("You hold up the keys. He stops. He counts them. He goes back on duty", "crown"); Sound("groan", warden.actor.pose.head, 0.8f, 24, 0.7f); save.xp += 200; });

            B("The freight lift is on the far side of the cells.", "They are all shut. Something is looking out of every one of them.").Save("m9_start").At(() => SpotAt("m9_block")).Begin(() => { director.pressure = 0.4f; Inmates(); Open("shutter_alpha", false, 0.3f); Sound("lift_loop", At("shutter_alpha"), 0.6f, 30); if (with) After(1, () => mara.Follow()); }).Until(() => In("CELLS") && Since0 > 4);
            B("The shutter to the south has a hand plate on either side, up on the walks.", "West and east. They have to be held together.").Save("m9_block").Use("palm_west", "palm_east").Begin(() =>
            {
                if (inside.Count == 0) Inmates(); Warden(1); director.pressure = 0.9f; if (with) { Say("m_warden", Mouth(mara), 5); Say("m_palms", Mouth(mara), 0.8f); mara.Hold(Dev("palm_west")); Tell("Mara takes the west plate. Yours is in the control room, east, up on the walk.", "Up the ladder or the pipe, and across the bridge. He walks his rounds. Learn them.", "palm_east"); When(() => In("CTRL") && Value("palm_west") > 0.6f, () => Say("m_now", Mouth(mara))); }
            }).Until(() => Value("palm_east") > 0.55f && Value("palm_west") > 0.05f).Then(() => { foreach (string p in new[] { "palm_east", "palm_west" }) Finish(p); });
            B("It is quiet.", "Somebody has turned the speakers on.").Save("m9_ctrl").At(() => SpotAt("m9_ctrl")).Begin(() =>
            {
                if (inside.Count == 0) Inmates(); mara?.Follow(); director.pressure = 0.2f; if (warden?.actor != null) Brain(warden.actor)?.Leave(me.pose.head, 40); Say("v_confess"); Say("a_phase", () => new Vec3(0, 7, 25), 0.6f); After(12, () => Flicker(Zone.Containment, 0.8f));
            }).Until(() => Since0 > 15);
            B("The freight lift. Run.", "Down through the cells or down the stairs, then south, always south. Its lever is beside the gate.").Save("m9_ctrl").Use("call_lift").Begin(() =>
            {
                if (inside.Count == 0) Inmates(); (large ??= new Boss(this, Variant.Abomination, "FREIGHT")).Stand(new Vec3(-8.4f, 0, -31.6f), 1.2f); director.relentless = true; director.pressure = 1.5f; foreach (string c in cells) Open(c, false, 0.7f); Open("shutter_cells", false, 0.5f); Open("shutter_alpha"); m.Say(EventKind.Alarm, -1, -1, new Vec3(0, 5, 25)); Sound("siren_loop", new Vec3(0, 6, 25), 1, 70); Sound("brute_roar", new Vec3(0, 1, 28), 1, 60); if (with) { Say("m_run", Mouth(mara)); mara.careful = false; }
                foreach (Actor a in inside) { string[] all = null; Director.Role r = director.Adopt(a, all); r.wait = 12; } float gap = 4.5f; foreach (Actor a in inside) { Actor b = a; After(gap, () => Brain(b)?.Set(me)); gap += plan.difficulty == Difficulty.Story ? 5 : 3.6f; } if (!spared) { warden = null; Warden(18); }
            }).Until(() => Done("call_lift")).Then(() => Finish("call_lift"));
            // the largest of them has hung in the corner of the hall since the first night
            B("The lift is a long way down. Something else is here.", "").Save("m9_lift").Use("gen_freight_crank", "repair_valve").Begin(() =>
            {
                director.Dismiss(); inside.Clear(); warden = null; director.relentless = false; director.pressure = 0; director.least = Dread.Chase; string[] use = { "gen_freight_crank", "repair_valve" }; boss = (large ??= new Boss(this, Variant.Abomination, "FREIGHT")).Stand(new Vec3(-8.4f, 0, -31.6f), 1.2f).With(use[0]).With(use[1], Harm.Fire); boss.Hinted = h => Tell("The lift takes three minutes. Hold out, or put an end to it.", h, use); Sound("lift_loop", At("exit_lift") + Vec3.Down * 3, 0.6f, 40); Flicker(Zone.Extraction, 1); After(2, () => boss?.Wake()); if (with) { mara.careful = false; mara.Go(SpotAt("m9_winch"), 4.4f); }
            }).Shows(() => boss?.Left ?? -1).Until(() => boss == null || boss.Dead || Since0 > (plan.difficulty == Difficulty.Story ? 100 : 180)).Then(() => { director.least = Dread.Calm; beaten = boss != null && boss.Dead; if (boss != null) { boss.Hinted = null; boss.past = true; } if (boss != null && !boss.Dead) News("The lift is here. Leave it", "lift"); foreach (string n in new[] { "gen_freight_crank", "repair_valve" }) Finish(n); });
            B("It is coming up.", "Get in as soon as you fit through.").At(() => SpotAt("m9_in")).Begin(() => { director.relentless = !beaten; director.pressure = beaten ? 0.2f : 1.5f; if (beaten) boss = null; else if (boss != null) Brain(boss.Body)?.Set(me); Open("exit_lift", false, 0.11f); Sound("lift_loop", At("exit_lift"), 1, 50); if (boss == null && !beaten) { director.Cast(Creature.Stalker, 1, null); if (plan.difficulty >= Difficulty.Normal) director.Cast(Creature.Brute, 6, null); } if (with) { mara.careful = false; mara.Go(SpotAt("m9_winch"), 4.4f); Say("m_lift", Mouth(mara), 1); } }).Until(() => In("LIFT"));
            B("Down.", "The lever inside.").Use("m9_down").At(() => SpotAt("m9_in")).Begin(() => { beats[At].quiet = true; }).Until(() =>
            {
                if (Done("m9_down") && Now("exit_lift").goal != 0 && Value("exit_lift") > 0.02f) { DeviceNow n = Now("exit_lift"); n.goal = 0; n.rate = 1.6f; } return In("LIFT") && Done("m9_down") && Value("exit_lift") < 0.03f;
            }).Then(() => Shut("exit_lift", true, true));
            B("").Begin(() => { beats[At].quiet = true; director.Dismiss(true); boss = null; large = null; foreach (Actor a in m.Actors) if (a.used && a.Infected) Remove(a); if (with) Say("m_wait", () => new Vec3(3.9f, 1.2f, -37)); Sound("lift_loop", me.pose.head, 0.8f, 20); }).Until(() => Since0 > (with ? 8 : 4));
        }
    }
}
