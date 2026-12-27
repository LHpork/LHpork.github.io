using System;

namespace Outbreak.Simulation
{
    /// <summary>10 THE DESCENT: what is at the bottom, and the three ways it can end.</summary>
    public sealed partial class Story
    {
        /// <summary>Whether the player stands before the three ways out.</summary>
        public bool Choosing { get; private set; }
        /// <summary>0 burned, 1 sealed in, 2 together.</summary>
        public static readonly (string name, string line)[] Endings = { ("ESCAPE", "You burned it, and you climbed out. It called your number until the fire reached the roof. Nobody will ever ask who the other half of you was."), ("CONTAINMENT", "You sealed the shaft from the inside. Every night you put out the lamp, and something very large settles down on the other side of the wall. It is not alone any more. Neither are you."), ("EVOLUTION", "You gave it your hand. All over Site 09 they stopped where they stood. You went up together, all of you, and the doors let you through.") };

        void Descent()
        {
            Lock("k_first", "k_keeper", "k_long", "k_lift", "k_chute", "k_top", "k_dawn"); Lay("page", "voss", "gown", "wants", "slide"); Secret("NOOK"); Supply(14, r => r.name == "BED9" || r.name == "NOOK" || r.name == "CORE"); Arm("BED9", ItemKind.BoltGun, ItemKind.Bolts); Arm("CORE", ItemKind.Bolts, ItemKind.Bolts, ItemKind.Shells, ItemKind.FlareGun); mayBlink = false; director.ambient = false; bool with = Has(Decision.SavedOfficer), easy = plan.difficulty == Difficulty.Story; OriginBrain it = null; float water = 0, fire = -99, flames = 0, joined = 0; int way = -1; string[] valves = { "k_c1", "k_c2", "k_c3" };
            Companion voss = Person("DR. VOSS", Dress(0, 1, 1, 5, 1, 0, 0, 0, 1), "eye"); voss.careful = false; Vec3 Glass() => voss.Body.pose.head; Vec3 Its() => it != null ? it.Body.pose.head : new Vec3(0, 4, CoreShaft.Z);
            void Wake(OriginBrain.Mode mode, float high, float chill = 0) { if (it == null) { Spot s = SpotOf("origin"); Actor a = Release(Creature.Origin, s.position.WithY(high), s.yaw, true); it = m.brains[a.index] as OriginBrain; } it.mode = mode; it.chill = chill; }
            void Rise(float to, float dt, float speed = 1) { if (it == null) return; it.root.y = Mathx.MoveTowards(it.root.y, to, dt * speed); it.rest = it.root.y - 2.4f; }
            float Surface() => CoreShaft.Water + CoreShaft.Rise * S.flood; int Shut3() { int n = 0; foreach (string v in valves) if (Done(v)) n++; return n; }

            B("There is a room behind the lift. Somebody has made the bed.", "The door at the end of it is not locked. It never was.").Save("start").At(() => Since0 > 9 ? SpotAt("ring") : SpotAt("bed")).Begin(() => { director.pressure = 0; When(() => In("BED9"), () => After(5, () => Open("k_first", false, 0.35f))); }).Until(() => In("CORE"));
            B("Three coolant valves. It can not move while it is cold.", "It has no eyes. It feels what you turn, and where you fall. Throw something, and it reaches for that instead. It does not reach into the corners.").Save("ring").Use(valves).Begin(() =>
            {
                S.flood = water = 0; Wake(OriginBrain.Mode.Asleep, 3.6f); director.least = Dread.Unease; Say("v_core", Glass); Say("v_look", Glass, 1); Say("v_coolant", Glass, 1); foreach (string v in valves) { string n = v; When(() => Done(n), () => { Sound("vent", At(n), 1, 40, 0.7f); Sound("gas_burst", At(n), 0.8f, 40); }); } When(() => Shut3() == 1, () => Say("o_cold", Its));
            }).Each(dt => { it.chill = Shut3() * 0.3f; foreach (string v in valves) if (!Done(v) && m.time - Now(v).held < 0.25f && (int)(clock * 1.2f) != (int)((clock - dt) * 1.2f)) { m.MakeNoise(At(v), 14, me.index); Sound("turning", At(v), 0.9f, 26); } }).Shows(() => Shut3() / 3f).Until(() => Shut3() == 3).Then(() => { foreach (string v in valves) Finish(v); });
            B("It has stopped.", "Look at it, if you want to. Nobody has, for a very long time.").Save("ring5").Begin(() => { Wake(OriginBrain.Mode.Cold, 3.6f, 1); it.chill = 1; director.least = Dread.Calm; Sound("sting_hive", me.pose.head, 0.6f, 20); Say("o_cold", Its, 2); After(11, () => { Flicker(Zone.Containment, 1.4f); Sound("power_down", new Vec3(0, 3, 32), 1, 60); Sound("groan", Its(), 1, 60, 0.5f, 1); Say("v_warm", Glass); }); }).Until(() => Since0 > 15);
            void Climbing(float dt) { float above = me.pose.head.y - Surface(), speed = (easy ? 0.09f : plan.difficulty == Difficulty.Normal ? 0.14f : 0.19f) * (above > 7 ? 1.9f : above < 2.5f ? 0.6f : 1); S.flood = water = Math.Min(1, water + speed / CoreShaft.Rise * dt); Rise(Mathx.Clamp(me.pose.head.y + 1.6f, 4, 22), dt, 0.9f); }
            B("Up. The water is rising, and it is rising with it.", "Ring by ring, there are ladders and pipes. When its hand hangs over you, be somewhere else.").Save("ring5").At(() => SpotAt("ring10")).Begin(() => { Wake(OriginBrain.Mode.Awake, 5); director.least = Dread.Hunt; Sound("brute_roar", Its(), 1, 60, 0.5f); Say("o_nine", Its, 2); Learn(Creature.Origin, Insight.Behaviour); }).Each(Climbing).Until(() => me.pose.head.y > 10.3f);
            B("Do not stop. It is right below you.", "Ten metres to the top ring.").Save("ring10").At(() => me.pose.head.y < 15.3f ? SpotAt("ring15") : SpotAt("ring20")).Begin(() => { Wake(OriginBrain.Mode.Awake, 9); water = Math.Max(water, 0.2f); director.least = Dread.Chase; Say("o_nine", Its, 6); Learn(Creature.Origin, Insight.Strength); }).Each(Climbing).Until(() => me.pose.head.y > 20.4f && me.pose.Has(16 | 4 | 8));
            void Still(float dt) { water = Math.Min(1, water + dt / 14); S.flood = water; Rise(22.6f, dt, 1.6f); me.immune = Math.Max(me.immune, 0.3f); }
            B("It has stopped reaching.", "It has laid its hand on the jetty in the north. Open.").Save("ring20").At(() => SpotAt("ring20")).Begin(() => { Wake(OriginBrain.Mode.Calm, 20); it.offer = SpotAt("palm") + new Vec3(0, -0.55f, -0.4f); water = Math.Max(water, 0.7f); director.least = Dread.Unease; Sound("sting_last", me.pose.head, 0.7f, 20); Say("o_nine", Its); Say("o_hand", Its, 1.5f); Say("v_top", Glass, 1.5f); }).Each(Still).Until(() => Since0 > 13);
            B("The lever in the west: fire. The wheel in the east: the seal, from the inside. Or its hand.", "Nobody is going to tell you which.").Save("ring20").Use("k_burn", "k_lock").At(() => SpotAt("palm")).Begin(() => { Choosing = true; Wake(OriginBrain.Mode.Calm, 22); it.offer = SpotAt("palm") + new Vec3(0, -0.55f, -0.4f); water = Math.Max(water, 0.9f); }).Each(dt =>
            {
                Still(dt); bool touch = false; for (int h = 0; h < 2; h++) if (Vec3.Distance(me.pose.Hand(h), it.Palm + Vec3.Up * 0.12f) < 0.62f) touch = true; float was = joined; joined = touch ? joined + dt : Math.Max(0, joined - dt * 1.5f); if (touch && (int)(was * 1.1f) != (int)(joined * 1.1f)) Sound("heart", it.Palm, 0.5f + joined * 0.12f, 16); if (touch) me.infection = Math.Max(me.infection, joined * 0.2f);
            }).Shows(() => joined > 0.05f ? joined / 4 : -1).Until(() => { if (Done("k_burn")) way = 0; else if (Done("k_lock")) way = 1; else if (joined >= 4) way = 2; return way >= 0; }).Then(() => { Choosing = false; if (way == 0) Burn(); else if (way == 1) Stay(); else Together(); });

            // ---- fire

            void Fire(float dt)
            {
                fire = fire < 0 ? 16.5f : fire + dt * (easy ? 0.13f : fire > 20 ? 0.26f : 0.17f); if (it != null) Rise(Math.Max(18, 22.6f - Since0 * 0.05f), dt); if ((flames -= dt) <= 0) { flames = 0.55f; for (int i = 0; i < 6; i++) { Vec3 p = me.pose.head + new Vec3(rng.Range(-7f, 7f), 0, rng.Range(-7f, 7f)); if (Vec3.FlatDistance(p, me.pose.head) < 2.6f || !m.place.world.Raycast(p, p + Vec3.Down * 3, out Hit h, ColliderFlags.Minor) || h.position.y > fire + 3) continue; m.AddHazard(HazardKind.Fire, h.position + Vec3.Up * 0.2f, 0.8f, 3.4f); break; } }
                if (me.Up && me.pose.head.y - 0.75f < fire && me.immune <= 0) { m.Hurt(me, null, 18, Vec3.Up * 3); me.immune = Math.Max(me.immune, 1); }
            }
            void Burn()
            {
                string door = with ? "k_lift" : "k_chute";
                B(with ? "The winch cage, on the south side. Mara has the winch." : "The ladder shaft, on the south side. Climb.", with ? "It needs a moment to come down. Stay on the ring, and stay off the fire." : "Fourteen metres. Do not look down.").At(() => Value(door) < 0.7f && In("CORE") ? SpotAt(with ? "lift" : "chute") : with ? SpotAt("inlift") : me.pose.head.y > 31 ? SpotAt("hut") : SpotAt("chute_top")).Begin(() => { Finish("k_burn"); it.offer = null; it.mode = OriginBrain.Mode.Dying; director.least = Dread.Chase; Sound("gas_burst", new Vec3(0, 16, CoreShaft.Z), 1, 60, 0.6f); Sound("brute_roar", Its(), 1, 70, 0.45f, 0.8f); m.Say(EventKind.Alarm, -1, -1, me.pose.head); Say("v_burn", Glass, 1); Say(with ? "m_burn" : "m_alone", null, 0.5f); After(with ? 12 : 2, () => { Open(door, false, 0.5f); Sound("lift_loop", At(door), 1, 40); }); }).Each(Fire).Until(() => In(with ? "LIFT" : "HUT"));
                if (with) { B("Up!", "The lever in the cage.").Use("k_rise").Begin(() => beats[At].quiet = true).Each(Fire).Until(() => Done("k_rise") && In("LIFT")).Then(() => { Finish("k_rise"); Shut("k_lift", true, true); }); B("").Begin(() => { beats[At].quiet = true; fire = -99; Remove(it?.Body); it = null; foreach (Hazard h in S.hazards) if (h.kind == HazardKind.Fire) h.timer = 0.1f; director.least = Dread.Calm; Sound("lift_loop", me.pose.head, 1, 20); Sound("distant", me.pose.head + Vec3.Down * 6, 1, 40, 1, 2); After(6, () => { m.Warp(me, me.pose.head + Vec3.Up * 10.6f, me.pose.headRot.Yaw); Open("k_top", false, 0.5f); }); }).At(() => SpotAt("hut")).Until(() => In("HUT")); }
                B("There is light under the door.").At(() => SpotAt("dawn")).Begin(() => { fire = -99; Remove(it?.Body); it = null; foreach (Hazard h in S.hazards) if (h.kind == HazardKind.Fire) h.timer = 0.1f; director.least = Dread.Calm; if (with) { Companion mara = Mara("mara"); mara.careful = false; mara.Stay(new Vec3(1, 32, -2)); } Open("k_dawn", false, 0.3f); Sound("wind_loop", new Vec3(1, 32, -8), 0.8f, 40); }).Until(() => In("DAWN") && me.pose.head.z < -9); Last(0);
            }

            // ---- the seal

            void Stay()
            {
                B("Every door above you is shut. It has gone quiet.", "There is a room in the east, for whoever stays.").At(() => SpotAt("keeper")).Begin(() => { Finish("k_lock"); it.offer = null; director.least = Dread.Calm; for (int i = 0; i < 5; i++) Sound("slam", new Vec3(0, 21 + i * 3, CoreShaft.Z), 1 - i * 0.12f, 60, 0.7f, i * 0.8f); if (with) Say("m_lock", null, 3); After(5, () => Open("k_keeper", false, 0.4f)); }).Each(Still).Until(() => In("KEEPER"));
                B("There is a radio.", "Keep a hand on it.").Use("k_radio").Each(dt => { Still(dt); Touch("k_radio", 2, dt); }).Until(() => Done("k_radio")).Then(() => Finish("k_radio"));
                B("When you are ready, put out the lamp.", "Something large has settled down on the other side of the wall.").Use("k_lamp").Begin(() => { if (with) Say("m_lock2", () => At("k_radio"), 0.5f); else Say("a_morning", () => At("k_radio"), 0.5f); Sound("groan", new Vec3(9, 20, 21), 0.7f, 30, 0.5f, 5); }).Each(Still).Until(() => Done("k_lamp") && Since0 > 4).Then(() => { Finish("k_lamp"); Power(Zone.Labs, false); Say("o_nine", () => new Vec3(10, 21, 21), 1); }); Last(1, 7);
            }

            // ---- its hand

            void Together()
            {
                B("The doors are opening. All of them.", "West. You know the way. So do they.").At(() => Value("k_long") < 0.7f ? SpotAt("west") : SpotAt("long")).Begin(() => { save.Decide(Decision.MetTheOther); director.least = Dread.Calm; Say("o_together", Its); Say("o_all", Its, 1.5f); Sound("sting_victory", me.pose.head, 0.6f, 20); Creature[] kin = { Creature.Stalker, Creature.Howler, Creature.Brute, Creature.Spore }; for (int i = 0; i < 4; i++) { Spot s = SpotOf("kin" + (i + 1)); Release(kin[i], s.position, s.yaw, true); } After(4, () => Open("k_long", false, 0.25f)); }).Each(dt => { water = Math.Max(0.3f, water - dt / 30); S.flood = water; me.infection = 0.93f; Rise(22.6f, dt); }).Until(() => In("WAYOUT"));
                B("They will let you through.", "Walk.").At(() => SpotAt("long")).Begin(() => { if (with) Say("m_after", null, 1); }).Each(_ => me.infection = 0.93f).Until(() => me.pose.head.x < -34.5f); Last(2);
            }
            void Last(int ending, float seconds = 4) => B("").Begin(() => { beats[At].quiet = true; Finale(ending); }).Until(() => Since0 > seconds);
        }
    }
}
