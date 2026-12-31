using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>The ways to play hide and seek. Infection: whoever is caught seeks too. Classic: whoever is caught looks on. Double: two seekers from the start. Nightmare: the lights are out. Secret: nobody is told who it is.</summary>
    public enum SeekKind : byte { Infection, Classic, Double, Nightmare, Secret }
    /// <summary>What lasts for a while once it has been set off.</summary>
    public enum Knack : byte { None, Quiet, Veil, Hearing, Burst }
    /// <summary>What points are given for. Goes with a Scored event.</summary>
    public enum Merit : byte { Catch, HardCatch, Quick, Tracked, SeekersWin, Hidden, Escape, Nerves, Fooled, Found, HardPlace, HidersWin, Objective }

    /// <summary>The numbers of hide and seek.</summary>
    [Serializable]
    public sealed class SeekBalance
    {
        public float hiding = 40, hidingShort = 28, turning = 1.6f, tagReach = 0.24f, tagEvery = 0.45f, grace = 1.2f, results = 20;
        // seekers: a burst, a pulse that finds what moves, open ears
        public float burstSpeed = 7.2f, burstTime = 0.7f, burstCool = 13, pulseRange = 9, pulseCool = 16, pulseShows = 3, stirredFor = 7, hearTime = 8, hearCool = 26, hearRange = 22;
        // hiders: quiet hands, a leap out of the place, a noise elsewhere, a blur
        public float quietTime = 8, quietCool = 24, quietLoud = 0.25f, leapSpeed = 5.6f, leapCool = 28, lureCool = 24, lureRange = 13, lureAfter = 1.4f, veilTime = 5, veilCool = 40, veil = 0.62f;
        /// <summary>Nobody holds their breath for ever: whoever stays in one place this long lets out a cough, the last minute twice as often.</summary>
        public float tellEvery = 85, tellClassic = 14, tellLoud = 11, tellMoved = 4;
        public float Tell(SeekKind k) => k == SeekKind.Classic ? tellClassic : tellEvery;
        public float lightsOut = 25, lightsAgain = 75, pried = 1.3f;
        public int catches = 50, hardCatch = 20, quick = 25, tracked = 10, seekersWin = 60, hidden = 5, escape = 25, nerves = 15, fooled = 20, found = 15, hardPlace = 10, hidersWin = 100, objective = 20;
        public float Hiding(SeekKind k) => k == SeekKind.Double || k == SeekKind.Nightmare ? hidingShort : hiding;
        public int Worth(Merit m) => m switch { Merit.Catch => catches, Merit.HardCatch => hardCatch, Merit.Quick => quick, Merit.Tracked => tracked, Merit.SeekersWin => seekersWin, Merit.Hidden => hidden, Merit.Escape => escape, Merit.Nerves => nerves, Merit.Fooled => fooled, Merit.Found => found, Merit.HardPlace => hardPlace, Merit.HidersWin => hidersWin, _ => objective };
        public static string Name(Merit m) => m switch { Merit.Catch => "CAUGHT ONE", Merit.HardCatch => "DUG OUT", Merit.Quick => "IN QUICK SUCCESSION", Merit.Tracked => "TRACKED DOWN", Merit.SeekersWin => "EVERYBODY FOUND", Merit.Hidden => "STILL HIDDEN", Merit.Escape => "ESCAPED", Merit.Nerves => "HELD YOUR BREATH", Merit.Fooled => "FOOLED THEM", Merit.Found => "FOUND A SECRET", Merit.HardPlace => "A GOOD PLACE", Merit.HidersWin => "NEVER FOUND", _ => "MADE IT HARDER" };
        /// <summary>What the four things a hider can do and the three of a seeker are called.</summary>
        public static readonly string[] Hider = { "QUIET", "LEAP OUT", "LURE", "BLUR" }, Seeker = { "BURST", "PULSE", "LISTEN" };
        public float Cool(bool seeker, int slot) => seeker ? (slot == 0 ? burstCool : slot == 1 ? pulseCool : hearCool) : slot == 0 ? quietCool : slot == 1 ? leapCool : slot == 2 ? lureCool : veilCool;
        public static string Title(SeekKind k) => k switch { SeekKind.Classic => "CLASSIC", SeekKind.Double => "DOUBLE TROUBLE", SeekKind.Nightmare => "NIGHTMARE", SeekKind.Secret => "SECRET SEEKER", _ => "INFECTION" };
        public static string Line(SeekKind k) => k switch
        {
            SeekKind.Classic => "One seeks. Whoever is caught is out and looks on.", SeekKind.Double => "Two seekers from the start, and less time to hide.", SeekKind.Nightmare => "The lights are out, some doors are gone, and seekers are ready sooner.",
            SeekKind.Secret => "One of you is the seeker and looks like everybody else, until the first is caught.", _ => "One seeks. Whoever is caught joins the hunt.",
        };
    }

    /// <summary>Hide and seek: who is caught, what hiders and seekers can do, what gives somebody away, and who has won. Decided by the host alone.</summary>
    public sealed partial class Match
    {
        SeekBalance Sb => balance.seek; public bool Nightmare => rules.Seek && rules.seek == SeekKind.Nightmare;
        float[] stirred = new float[0], pried = new float[0]; readonly float[] near = new float[MatchState.Players], calm = new float[MatchState.Players], lastCatch = new float[MatchState.Players], stay = new float[MatchState.Players], pulsed = new float[MatchState.Players]; readonly float[] merit = new float[MatchState.Players], held = new float[MatchState.Players]; readonly Vec3[] anchor = new Vec3[MatchState.Players];
        readonly HashSet<int>[] found_ = new HashSet<int>[MatchState.Players]; readonly float[,] spent = new float[MatchState.Players, 256]; float darkFor, darkAgain; public int hidersAtFirst;
        struct LureNow { public Vec3 at; public float when, until; public int by, beats; } readonly List<LureNow> lures = new List<LureNow>();
        /// <summary>When somebody last opened, shut or pushed this. For whoever looks for traces.</summary>
        public float StirredAt(int device) => device >= 0 && device < stirred.Length ? stirred[device] : -99;

        static readonly string[] Sealed = { "secret_gate", "secret_gate2" };
        /// <summary>Nothing to repair and nowhere to leave to: baskets, trolleys, screens, and a few things that help.</summary>
        void PrepareSeek()
        {
            state.extraction = -1; state.power = 0xFF; darkZones = 0; Remember(); if (Nightmare) { state.power = 0; darkZones = 0xFF; foreach (DeviceDef d in level.devices) if (d.kind == DeviceKind.Cabinet && d.breakable && rng.Chance(0.22f)) state.devices[d.id].Set(DeviceFlags.Broken, true); }
            foreach (DeviceDef d in level.devices) if (d.kind == DeviceKind.Cabinet && !state.devices[d.id].Has(DeviceFlags.Broken)) state.devices[d.id].value = d.look == "panel" || d.look == "hatch" ? 0 : rng.Chance(0.35f) ? 0 : 1;
            foreach (string g in Sealed) { int d = Dev(g); if (d >= 0) { state.devices[d].Set(DeviceFlags.Locked, true); state.devices[d].value = 0; } }
            foreach (Spot s in level.spots) if (s.kind == SpotKind.Item && s.tag != null && Enum.TryParse(s.tag, out ItemKind k)) Spawn(k, s.position, s.yaw);
            List<Spot> gear = level.Spots(SpotKind.Equipment); rng.Shuffle(gear); ItemKind[] helps = { ItemKind.Decoy, ItemKind.Decoy, ItemKind.MotionDetector, ItemKind.Decoy, ItemKind.Distraction, ItemKind.MotionDetector, ItemKind.Can, ItemKind.Box, ItemKind.Can, ItemKind.Box, ItemKind.Can, ItemKind.Can };
            for (int i = 0; i < Math.Min(helps.Length, gear.Count); i++) Spawn(helps[i], gear[i].position + Vec3.Up * 0.05f, rng.Range(0, Mathx.Tau), Charges(helps[i]));
        }
        void Remember() { stirred = new float[level.devices.Count]; pried = new float[level.devices.Count]; for (int i = 0; i < stirred.Length; i++) stirred[i] = pried[i] = -99; for (int i = 0; i < found_.Length; i++) { found_[i] = new HashSet<int>(); lastCatch[i] = pulsed[i] = near[i] = -99; } hidersAtFirst = 0; }
        void AdoptSeek() { Remember(); hidersAtFirst = state.Count(a => !a.alpha); darkZones = (byte)~state.power; if (!Nightmare && state.power != 0xFF) darkFor = 10; report.survivors = hidersAtFirst; place.Follow(state, true); }
        /// <summary>Everything is ready again for whoever begins, or begins anew on the other side.</summary>
        void Fresh(Actor a) { a.doing = Knack.None; a.doingLeft = 0; a.cool0 = a.cool1 = a.cool2 = a.cool3 = 0; a.hidden = 0; if (rules.Seek) { a.lastStrike = -Sb.grace; if (a.Infected) { a.cool0 = 2; a.cool1 = 5; a.cool2 = 8; } } }

        // ---- the clock, and who has won

        public int HidersLeft => state.Count(a => a.Survivor && a.InPlay);
        void StepSeekClock(float dt)
        {
            float before = state.clock; state.clock = Math.Max(0, state.clock - dt); foreach (int mark in new[] { 180, 60, 30, 10 }) if (before > mark && state.clock <= mark) Say(EventKind.TimeWarning, -1, -1, Vec3.Zero, mark);
            if (hidersAtFirst == 0) hidersAtFirst = report.survivors = state.Count(a => !a.alpha); int left = HidersLeft; if (left == 0 || state.clock <= 0) { FinishSeek(left); return; } if (left == 1 && !lastSaid && hidersAtFirst > 1) { lastSaid = true; Actor last = Array.Find(state.actors, a => a.used && a.Survivor && a.InPlay); Say(EventKind.LastSurvivor, last.index, -1, last.pose.head); }
        }
        void FinishSeek(int left)
        {
            if (Over) return; state.finished = (byte)left; report.length = rules.length - state.clock; report.escaped = left; report.outbreak = left == 0; ushort all = (ushort)Mathx.Clamp(rules.length - state.clock, 0, 999);
            foreach (Actor a in state.actors) { if (!a.used || a.index >= MatchState.Players) continue; DropAll(a); a.doing = Knack.None; a.hidden = 0; if (a.Survivor && a.InPlay) { a.lasted = all; Merits(a, Merit.HidersWin); } else if (left == 0 && a.Infected) Merits(a, Merit.SeekersWin); report.infections += a.infections; }
            gather = 2.6f; state.phase = MatchPhase.Results; state.phaseTime = Sb.results; if (!Nightmare) state.power = 0xFF; Say(EventKind.Phase, -1, -1, Vec3.Zero, (int)state.phase, left);
        }
        float gather;
        /// <summary>After a round everybody meets in the great hall, hiders and seekers, to see who it was and to laugh about it.</summary>
        void Gather(float dt)
        {
            if (gather <= 0 || (gather -= dt) > 0) return; int n = 0, i = 0; foreach (Actor a in state.actors) if (a.used && a.InPlay && a.index < MatchState.Players) n++; Room hall = null; foreach (Room r in level.rooms) if (r.name == "HALL") hall = r; if (hall == null) return;
            foreach (Actor a in state.actors) { if (!a.used || !a.InPlay || a.index >= MatchState.Players) continue; if (a.life == Life.Turning) { a.life = Life.Active; a.timer = 0; } float w = Mathx.Tau * i++ / n; Vec3 c = new Vec3(0, 0.95f, -1.9f), at = c + new Vec3(Mathx.Sin(w), 0, Mathx.Cos(w)) * 1.75f; Warp(a, at, w + Mathx.Pi); }
        }
        void Merits(Actor a, Merit m) { int n = Sb.Worth(m); a.score = (ushort)Math.Min(60000, a.score + n); Say(EventKind.Scored, a.index, -1, a.pose.head, n, (int)m, a.index); }

        // ---- a hand on somebody

        /// <summary>A seeker's hand has touched somebody, says its owner. The arm has to get there: not through a wall, a door or the lid of a box.</summary>
        void TagAt(Actor a, int hand, int target, float seen)
        {
            if (!a.Infected || target < 0 || target >= MatchState.Players || state.phase != MatchPhase.Hunt || a.lastStrike < Sb.tagEvery || a.act == Act.Stunned) return; Actor v = state.actors[target]; if (!v.Up || !v.Survivor) return;
            Pose then = v.history.At(Mathx.Clamp(seen, time - 0.35f, time), v.pose); Vec3 claw = a.pose.Hand(hand); if (Vec3.Distance(claw, a.pose.head) > 1.5f || ToBody(claw, then) > Sb.tagReach + (a.connected ? 0.34f : 0.12f) || !Touches(a.pose.head, claw, then)) return;
            a.lastStrike = 0; Say(EventKind.Strike, a.index, target, claw, 0, hand); Caught(v, a, claw);
        }
        /// <summary>Whether an arm can really get there: from the shoulder to the hand, and from the hand to the body.</summary>
        bool Touches(Vec3 head, Vec3 claw, in Pose then) { Vec3 at = then.head + Vec3.Down * Mathx.Clamp(then.head.y - claw.y, 0, 0.5f); return !Blocked(head + Vec3.Down * 0.15f, claw) && !Blocked(claw, at) || !Blocked(head, then.head) && !Blocked(head, at) && Vec3.Distance(head, at) < 1.3f; }

        void Caught(Actor v, Actor by, Vec3 at)
        {
            Nook n = NookOf(v.pose.head); v.lasted = (ushort)Mathx.Clamp(rules.length - state.clock, 0, 999); by.infections++; if (report.firstInfection < 0) report.firstInfection = v.lasted;
            Say(EventKind.Tagged, by.index, v.index, at, n?.id ?? -1); Merits(by, Merit.Catch); if (n != null && n.hard > 1) Merits(by, Merit.HardCatch); if (time - lastCatch[by.index] < 20) Merits(by, Merit.Quick); if (time - pulsed[v.index] < 10) Merits(by, Merit.Tracked); lastCatch[by.index] = time; near[v.index] = -99; Unmask(by);
            DropAll(v); v.downedBy = by.index; v.doing = Knack.None; v.hidden = 0; v.act = Act.None; if (rules.seek == SeekKind.Classic) { v.life = Life.Out; return; }
            v.team = Team.Infected; v.life = Life.Turning; v.timer = Sb.turning; v.creature = DefaultCreature(v); v.chooses = true; Say(EventKind.Infected, v.index, by.index, v.pose.head); MakeNoise(v.pose.head, 18, -1);
        }
        /// <summary>It can not go on pretending to be one of the others.</summary>
        void Unmask(Actor a) { if (!a.Masked) return; a.creature = DefaultCreature(a); Fresh(a); Say(EventKind.Unmasked, a.index, -1, a.pose.head, (int)a.creature); if (a.bot || !a.connected) GiveBrain(a); }

        // ---- what they can do

        ref float Pause(Actor a, int slot) { if (slot == 3) return ref a.cool3; return ref Cooldown(a, slot); }
        public static float Wait(Actor a, int slot) => slot == 0 ? a.cool0 : slot == 1 ? a.cool1 : slot == 2 ? a.cool2 : a.cool3;
        void UseKnack(Actor a, int slot, Vec3 dir)
        {
            bool seeker = a.Infected; if (slot < 0 || slot > (seeker ? 2 : 3) || !rules.abilities || a.act == Act.Stunned || Over || seeker && state.phase != MatchPhase.Hunt || Wait(a, slot) > 0.1f) return; dir = dir.SqrLength > 0.01f ? dir.Normalized : a.pose.headRot.Forward; if (seeker) Unmask(a);
            Pause(a, slot) = Sb.Cool(seeker, slot) * (seeker && Nightmare ? 0.65f : seeker && rules.seek == SeekKind.Classic ? 0.55f : 1); report.Use((seeker ? SeekBalance.Seeker : SeekBalance.Hider)[slot]); Say(EventKind.KnackUsed, a.index, -1, a.pose.head, slot, seeker ? 1 : 0);
            if (seeker) switch (slot)
            {
                case 0: Do(a, Knack.Burst, Sb.burstTime); MakeNoise(a.pose.head, 16, a.index); brains[a.index]?.Launch(dir * Sb.burstSpeed); break;
                case 1: Sweep(a); break;
                case 2: Do(a, Knack.Hearing, Sb.hearTime); break;
            }
            else switch (slot)
            {
                case 0: Do(a, Knack.Quiet, Sb.quietTime); break;
                case 1: MakeNoise(a.pose.head, 9, a.index); brains[a.index]?.Launch(dir * Sb.leapSpeed); break;
                case 2: Vec3 from = a.pose.head, to = from + dir * Sb.lureRange; if (W.Raycast(from, to, out Hit h, ColliderFlags.Minor)) to = h.position + h.normal * 0.3f; if (W.Raycast(to, to + Vec3.Down * 5, out Hit g, ColliderFlags.Minor)) to = g.position + Vec3.Up * 0.2f; lures.Add(new LureNow { at = to, when = time + Sb.lureAfter, until = time + 14, by = a.index, beats = 5 }); break;
                case 3: Do(a, Knack.Veil, Sb.veilTime); break;
            }
        }
        static void Do(Actor a, Knack k, float seconds) { a.doing = k; a.doingLeft = seconds; }
        /// <summary>What moves close by, or has been moved a moment ago. It says where, not who, and it misses whoever keeps still.</summary>
        void Sweep(Actor a)
        {
            Say(EventKind.Swept, a.index, -1, a.pose.head, Sb.pulseRange); MakeNoise(a.pose.head, 12, a.index); foreach (Actor v in state.actors) if (v.Up && v.Survivor && Vec3.Distance(v.pose.head, a.pose.head) < Sb.pulseRange && (v.pose.velocity.Length > (v.doing == Knack.Quiet ? 1.6f : 0.55f) || v.sinceNoise < 1.2f)) { pulsed[v.index] = time; Say(EventKind.Mark, a.index, -1, v.pose.head, Sb.pulseShows, 0, a.index); brains[a.index]?.Heard(v, v.pose.head); }
            for (int i = 0; i < stirred.Length; i++) if (time - stirred[i] < Sb.stirredFor && Vec3.Distance(DevicePlace(i), a.pose.head) < Sb.pulseRange) Say(EventKind.Mark, a.index, i, DevicePlace(i), Sb.pulseShows, 1, a.index); foreach (Item it in state.items) if (Heft.Rolls(it.kind) && it.holder != a.index && it.velocity.Length > 0.25f && Vec3.Distance(it.position, a.pose.head) < Sb.pulseRange) Say(EventKind.Mark, a.index, -1, it.position, Sb.pulseShows, 2, a.index);
        }

        // ---- doors of hiding places

        static float Loud(DeviceDef d) => d.look == "curtain" || d.look == "sheet" ? 4 : d.look == "drawer" || d.look == "cupboard" ? 7 : d.look == "drum" || d.look == "hatch" || d.look == "panel" ? 9 : d.kind == DeviceKind.Cabinet ? 8 : 11;
        void Stirred(Actor a, int i) { stirred[i] = time; float k = a.doing == Knack.Quiet ? Sb.quietLoud : 1; MakeNoise(DevicePlace(i), Loud(level.devices[i]) * k, a.index); }
        /// <summary>Whoever is inside can not hold it shut against a seeker for long, and nobody can shut the seekers in.</summary>
        bool MayTurn(Actor a, int i, ref float value)
        {
            DeviceDef d = level.devices[i]; DeviceNow n = state.devices[i]; if (a.Infected && state.phase == MatchPhase.HeadStart && !a.Masked) return false; if (d.name == "shutter_alpha") return false; if (a.Infected) { pried[i] = time; return true; } return !(value < n.value && time - pried[i] < Sb.pried);
        }
        /// <summary>A blow does not break a cupboard here, it throws it open; the cover of a vent and glass still give way. true: that was all.</summary>
        bool Flung(Actor a, int i, float speed, Vec3 at)
        {
            DeviceDef d = level.devices[i]; DeviceNow n = state.devices[i]; if (d.kind != DeviceKind.Cabinet && d.kind != DeviceKind.Door && d.kind != DeviceKind.Shutter) { if (d.kind == DeviceKind.VentCover) stirred[i] = time; return false; } if (d.name == "shutter_alpha" || Fixed(n)) return true; if (!a.Infected && d.kind == DeviceKind.Cabinet) return true;
            if (n.value > 0.6f || speed < 0.9f) return true; n.goal = 1; n.rate = Mathx.Clamp(2 + speed * 0.4f, 2, 4.5f); if (a.Infected) pried[i] = time; stirred[i] = time; Say(EventKind.DeviceUsed, a.index, i, at, 1); MakeNoise(at, 16, a.index); return true;
        }

        void PulledSeek(Actor a, int i, string name)
        {
            if (name == "hs_lights") { if (darkAgain > 0) { Say(EventKind.DeviceDenied, a.index, i, level.devices[i].position); return; } darkFor = Sb.lightsOut; darkAgain = Sb.lightsAgain; state.power = 0; Say(EventKind.PowerOut, a.index, -1, level.devices[i].position); a.tasks++; Merits(a, Merit.Objective); }
            else if (name == "hs_route") { state.devices[i].Set(DeviceFlags.Done, true); foreach (string s in Sealed) { int d = Dev(s); if (d < 0) continue; state.devices[d].Set(DeviceFlags.Locked, false); state.devices[d].goal = 1; state.devices[d].rate = 0.5f; MakeNoise(level.devices[d].position, 26, -1); Say(EventKind.Secret, a.index, d, level.devices[d].position); } a.tasks++; Merits(a, Merit.Objective); }
        }

        // ---- what goes on all the time

        /// <summary>The hiding place somebody is in, or null.</summary>
        public Nook NookOf(Vec3 head) { Nook best = null; float d = 9; foreach (Nook n in level.nooks) { float x = Vec3.Distance(n.position, head); if (x < n.size && x < d) { d = x; best = n; } } return best; }
        /// <summary>Whether something that stands about hides this head: down in a basket, or behind a screen. Only for eyes that have to work it out.</summary>
        public bool Covered(Vec3 eye, Vec3 head)
        {
            foreach (Item it in state.items)
            {
                if (it.where != ItemWhere.World || it.kind != ItemKind.Basket && it.kind != ItemKind.Partition) continue; if (it.kind == ItemKind.Basket) { if (Vec3.FlatDistance(it.position, head) < 0.5f && head.y < it.position.y + 0.5f && Vec3.Distance(eye, head) > 1.3f) return true; continue; }
                Vec3 f = it.rotation * Vec3.Forward, r = it.rotation * Vec3.Right; float a = Vec3.Dot(eye - it.position, f), b = Vec3.Dot(head - it.position, f); if (a * b >= 0) continue; Vec3 x = Vec3.Lerp(eye, head, a / (a - b)) - it.position; if (Math.Abs(Vec3.Dot(x, r)) < 0.85f && x.y < 1.5f) return true;
            } return false;
        }

        void StepSeek(float dt)
        {
            Gather(dt); if (Over) return;
            foreach (Actor a in state.actors)
            {
                if (!a.used || a.index >= MatchState.Players) continue; if (a.doing != Knack.None && (a.doingLeft -= dt) <= 0) { Say(EventKind.KnackOver, a.index, -1, a.pose.head, (int)a.doing, 0, a.index); a.doing = Knack.None; a.doingLeft = 0; }
                if (a.Survivor && a.Up) { a.hidden = Mathx.MoveTowards(a.hidden, a.doing == Knack.Veil ? Sb.veil * (a.pose.velocity.Length > 1.5f ? 0.5f : 1) : 0, dt * 1.6f); if (state.phase == MatchPhase.Hunt) StepHider(a, dt); } if (a.Infected && a.Up && a.doing == Knack.Hearing) Listens(a);
                if (a.chooses && a.Infected && a.Up && state.phase == MatchPhase.Hunt) a.chooses = false;
            }
            for (int i = lures.Count - 1; i >= 0; i--)
            {
                LureNow l = lures[i]; Actor by = state.actors[l.by]; if (time >= l.when && l.beats > 0) { l.beats--; l.when = time + rng.Range(0.35f, 0.7f); Say(EventKind.Lured, -1, -1, l.at, l.beats); MakeNoise(l.at, 21, -1, true); }
                bool done = time > l.until; if (!done && l.beats < 5) foreach (Actor s in state.actors) if (s.Up && s.Infected && Vec3.Distance(s.pose.head, l.at) < 2.6f && time > l.until - 11) { done = true; by.rescues++; if (by.Survivor && by.Up) Merits(by, Merit.Fooled); break; } if (done) lures.RemoveAt(i); else lures[i] = l;
            }
            foreach (Item it in state.items) if (it.kind == ItemKind.Decoy && it.active && it.where == ItemWhere.World && it.thrower >= 0) foreach (Actor s in state.actors) if (s.Up && s.Infected && it.mode == 0 && Vec3.Distance(s.pose.head, it.position) < 2) { it.mode = 1; state.actors[it.thrower].rescues++; if (state.actors[it.thrower].Survivor) Merits(state.actors[it.thrower], Merit.Fooled); }
            darkAgain = Math.Max(0, darkAgain - dt); if (darkFor > 0 && (darkFor -= dt) <= 0) { state.power = Nightmare ? (byte)0 : (byte)0xFF; Say(EventKind.PowerBack); }
        }

        /// <summary>Close calls, nerves, and places worth something.</summary>
        void StepHider(Actor a, float dt)
        {
            int i = a.index; float d = 99; bool seen = false, touched = false; foreach (Actor s in state.actors) { if (!s.Up || !s.Infected || s.Masked) continue; float x = Vec3.Distance(s.pose.head, a.pose.head); if (x < d) d = x; if (x < 3.2f && Math.Abs(s.pose.head.y - a.pose.head.y) < 2) { if (W.CanSee(s.pose.head, a.pose.head) && Vec3.Dot(s.pose.headRot.Forward, (a.pose.head - s.pose.head).Normalized) > 0.2f) seen = true; else touched = true; } }
            Nook n = NookOf(a.pose.head); if (seen) { near[i] = time; stay[i] = 0; } else if (near[i] > 0 && time - near[i] > 3.5f && d > 7) { near[i] = -99; a.escapes++; Merits(a, Merit.Escape); }
            if (touched && n != null) stay[i] += dt; else if (stay[i] > 0 && d > 5) { if (stay[i] > 2.5f) { a.hits++; Merits(a, Merit.Nerves); } stay[i] = 0; }
            if (Vec3.Distance(anchor[i], a.pose.head) > Sb.tellMoved) { anchor[i] = a.pose.head; held[i] = 0; } else if ((held[i] += state.clock < 60 || rules.seek == SeekKind.Classic && HidersLeft < 4 ? dt * 2 : dt) > Sb.Tell(rules.seek)) { held[i] = rng.Range(0f, 6f); Say(EventKind.Cough, i, -1, a.pose.head); MakeNoise(a.pose.head, Sb.tellLoud, i); }
            Room r = level.RoomAt(a.pose.head); if (r != null) { spent[i, r.id & 255] += dt; if (a.nest == 255 || spent[i, r.id & 255] > spent[i, a.nest]) a.nest = (byte)r.id; if (r.secret && found_[i].Add(r.id)) { a.tasks++; Merits(a, Merit.Found); Say(EventKind.Secret, a.index, -1, a.pose.head, 0, r.id, a.index); } } if (n != null && n.kind == NookKind.Secret && found_[i].Add(1000 + n.id)) { a.tasks++; Merits(a, Merit.Found); }
            if ((merit[i] += dt) >= 30) { merit[i] = 0; Merits(a, Merit.Hidden); if (n != null && n.hard > 1) Merits(a, Merit.HardPlace); }
        }

        /// <summary>Open ears: steps, doors and leaps are told to this seeker alone, a little beside where they were.</summary>
        void Listens(Actor a)
        {
            foreach (Noise n in noises) { if (n.time < time - 0.034f || n.actor >= 0 && state.actors[n.actor].Infected || n.actor < 0 && !n.lure) continue; float r = Math.Min(Sb.hearRange, n.radius * 2.6f), d = place.acoustics.Distance(n.position, a.pose.head, r); if (d > r) continue; float off = d * 0.07f; Say(EventKind.Mark, a.index, -1, n.position + new Vec3(rng.Range(-off, off), 0, rng.Range(-off, off)), 1.6f, 3, a.index); }
        }
    }
}
