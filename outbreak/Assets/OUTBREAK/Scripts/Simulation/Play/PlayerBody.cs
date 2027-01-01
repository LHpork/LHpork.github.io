using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>What the headset and the controllers report, once a frame. The engine fills it in and knows nothing of what it is for.</summary>
    public struct RigInput
    {
        /// <summary>Head and hands in tracked space, and the two grips.</summary>
        public TrackedInput body; public bool leftTrigger, rightTrigger;
        /// <summary>A on the right or X on the left; B or Y above it; the stick pressed in; the menu button.</summary>
        public bool leftLow, rightLow, leftHigh, rightHigh, leftStick, rightStick, menu; public float leftX, leftY, rightX, rightY;
        public bool Trigger(int h) => h == 0 ? leftTrigger : rightTrigger; public bool Low(int h) => h == 0 ? leftLow : rightLow; public bool High(int h) => h == 0 ? leftHigh : rightHigh;
        /// <summary>From the way a held controller points to the hand around it: its thumb is on top, so the back of the hand looks outward.</summary>
        public static Quat Around(Quat aim, int hand) => aim * Quat.AxisAngle(Vec3.Forward, hand == 0 ? 1.35f : -1.35f);
    }

    /// <summary>A buzz in one hand (0, 1) or both (-1).</summary>
    public struct Buzz { public int hand; public float strength, seconds; }

    /// <summary>What a hand could take hold of right now.</summary>
    public struct Focus { public int item, device, actor; public float distance; public bool Any => item >= 0 || device >= 0 || actor >= 0; public static Focus None => new Focus { item = -1, device = -1, actor = -1, distance = 99 }; }

    /// <summary>
    /// The player's own body: arms that walk, hands that take, turn, push and strike, and what a creature does with them. Turns movements into
    /// what the host is asked for. Runs at the speed of the display, without waiting for the network.
    /// </summary>
    public sealed partial class PlayerBody
    {
        public ArmLocomotion arms { get; private set; } public Pose pose; public readonly List<Buzz> buzzes = new List<Buzz>(); public Settings settings; public readonly Balance balance;
        /// <summary>Where wishes go, and where movements are told that can be heard and seen.</summary>
        public Action<Command> send = _ => { }; public Action<MoveEvent> moved = _ => { };
        /// <summary>0..1: how much of the edge of the view is dimmed for comfort; how dark it is altogether.</summary>
        public float Vignette { get; private set; } public float Dark { get; private set; }
        public readonly Focus[] focus = { Focus.None, Focus.None };
        /// <summary>The hands that point at a screen: their triggers belong to it.</summary>
        public readonly bool[] atScreen = new bool[2];
        /// <summary>0..1: how far a syringe, a bandage or a held breath has got; which hand; -1 = nothing.</summary>
        public float Progress { get; private set; } public int ProgressHand { get; private set; } = -1;
        /// <summary>The wind-up that is held, -1 = none, and whether it is ready to be let go.</summary>
        public int Winding { get; private set; } = -1; public bool Ready { get; private set; } public Vec3 Aim { get; private set; }
        public bool ReachesWrongWay { get; private set; }
        public bool Spectating { get; private set; } public int watched = -1;
        /// <summary>The run of somebody who plays alone, and whether it stands still: then the head can look round and the hands can point, but nothing moves.</summary>
        public Solo solo; public bool still; bool stickWas; public bool AtBelt(int h) => solo != null && solo.Result == Outcome.None && Vec3.Distance(Real(h), arms.head + Vec3.Down * 0.34f + Vec3.FromYaw(arms.headRotation.Yaw) * 0.03f) < 0.23f;

        MatchWorld place; MatchState state; int me = -1; float time; readonly Grasp[] grasps = { new Grasp(), new Grasp() }; Creature shape; Life was; float standing, vignette;
        sealed class Grasp
        {
            public int device = -1; public Vec3 from; public float value, start, last, sendIn, wrong; public bool gripWas, triggerWas, using_, plugged; public float useFor, strikeIn, hitIn, itemQuiet; public int wanted = -1; public float wantedFor; public readonly Vec3[] trail = new Vec3[5]; public readonly float[] steps = new float[5]; public int k; public int item = -1; public float touched;
        }

        public PlayerBody(Settings settings, Balance balance) { this.settings = settings; this.balance = balance; }

        /// <summary>Into another place. The state may be null: the holding area.</summary>
        public void Enter(MatchWorld w, Vec3 head, float yaw) { place = w; TrackedInput now = last.body; arms = new ArmLocomotion(w.world); arms.Update(1 / 72f, now); arms.Teleport(head, yaw); foreach (Grasp g in grasps) { g.device = g.wanted = g.item = -1; g.using_ = false; } Stop(); Dark = 1; shape = Creature.None; arms.body = BodyProfile.Survivor(); drop = arms.body.bodyDrop; was = Life.Active; launched = 0; Compose(); }
        public void Put(Vec3 head, float yaw) { if (Vec3.Distance(head, arms.head) > 0.4f) Dark = 1; arms.Teleport(head, yaw); charge = 0; Compose(); }
        void Stop() { Winding = -1; windFor = 0; Ready = false; charge = 0; Progress = 0; ProgressHand = -1; }
        RigInput last; public Vec3 LastLeft => last.body.left; public Vec3 LastRight => last.body.right;
        public void Shake(int hand, float strength, float seconds) { if (settings.haptics > 0.01f && buzzes.Count < 12) buzzes.Add(new Buzz { hand = hand, strength = Mathx.Clamp01(strength * settings.haptics), seconds = seconds }); }

        Actor Me => state != null && me >= 0 ? state.actors[me] : null;

        /// <summary>At a desk: this hand is led to a thing by the keys, so it is not one to walk with. Never set with a headset.</summary>
        public readonly bool[] guided = new bool[2]; /// <summary>At a desk: this hand only hangs there, and does not push the body away from what it brushes.</summary>
        public readonly bool[] idle = new bool[2];
        /// <summary>At a desk: hangs what a hand holds on the belt (place -1), or takes something from there, without reaching for it.</summary>
        public bool Belt(int h, int place) { if (solo == null || solo.Result != Outcome.None || !(place < 0 ? solo.Stow(h) : solo.Draw(h, place))) return false; grasps[h].itemQuiet = 0.35f; Shake(h, 0.5f, 0.06f); Drawn?.Invoke(h); return true; }

        // ---- one frame

        public void Update(float dt, in RigInput rig, MatchState s, int seat)
        {
            time += dt; state = s; me = seat; Actor a = Me; Dark = Mathx.MoveTowards(Dark, 0, dt * 3); Spectating = a != null && !a.InPlay && s.phase != MatchPhase.Lobby && s.phase != MatchPhase.Results; Shape(a);
            if (still) { Still(rig, dt); return; } Turn(rig, dt); TrackedInput t = rig.body; Vec3 raise = Vec3.Zero; for (int h = 0; h < 2; h++) { bool free = grasps[h].device < 0 && !(a != null && (a.Item(h) >= 0 || a.wand == h + 1)) && grasps[h].wanted < 0; bool grip = t.Grip(h) && free; if (h == 0) t.leftGrip = grip; else t.rightGrip = grip; arms.hands[h].busy = grasps[h].device >= 0 || guided[h] || idle[h]; }
            // Ducking in the room ducks here; whoever sits has a button for it.
            float y = rig.body.head.y; standing = standing == 0 ? y : Math.Max(y, standing - dt * 0.02f * Math.Max(0, standing - y - 0.1f)); t.tuck = Math.Max(rig.Low(1 - Main) ? 1 : 0, settings.seated ? 0 : Mathx.Clamp01((standing - y - 0.22f) / 0.3f));
            arms.assist = settings.assist; arms.flies = a != null && a.Up && (a.guise & (Guise.Wings | Guise.God)) != 0; arms.armScale = settings.armScale; arms.boost = Pace(a); if (charge > 0) Charge(dt);
            if (Spectating) Watch(rig, dt); else arms.Update(dt, t);
            for (int h = 0; h < 2; h++) { Grasp g = grasps[h]; g.touched = arms.hands[h].touching ? 0.15f : g.touched - dt; g.k = (g.k + 1) % g.trail.Length; g.trail[g.k] = arms.hands[h].target; g.steps[g.k] = dt; }
            Listen(a, dt); if (a != null && a.Up && s.phase != MatchPhase.Results && s.phase != MatchPhase.Lobby) { for (int h = 0; h < 2; h++) Hand(h, a, rig, dt); if (s.mode == GameMode.HideSeek) Plays(a, rig, dt); else if (a.Infected) Hunt(a, rig, dt); else { Help(a, dt); Alone(rig); } } else { for (int h = 0; h < 2; h++) { Let(h); focus[h] = Focus.None; } if (Winding >= 0) Stop(); if (state == null || s.phase == MatchPhase.Lobby) for (int h = 0; h < 2; h++) Idle(h, rig); }
            for (int h = 0; h < 2; h++) { grasps[h].gripWas = rig.body.Grip(h); grasps[h].triggerWas = rig.Trigger(h); } Compose(); Comfort(rig, dt); last = rig;
        }
        void Still(in RigInput rig, float dt)
        {
            for (int h = 0; h < 2; h++) { Let(h); focus[h] = Focus.None; arms.hands[h].position = arms.hands[h].target = arms.head + Quat.FromYaw(arms.yaw) * (rig.body.Hand(h) - rig.body.head); grasps[h].gripWas = rig.body.Grip(h); grasps[h].triggerWas = rig.Trigger(h); } arms.velocity = Vec3.Zero; arms.headRotation = arms.ToWorld(rig.body.headRot); if (Winding >= 0) Stop(); last = rig; Compose(); Comfort(rig, dt);
        }
        /// <summary>What the infection has given somebody who plays alone: a stick pressed in sets it off, where that hand points.</summary>
        void Alone(in RigInput rig)
        {
            if (solo == null) return; int h = rig.leftStick ? 0 : rig.rightStick ? 1 : -1; bool now = h >= 0; if (now && !stickWas && solo.Result == Outcome.None) Unleash(h); stickWas = now;
        }
        public void Unleash(int h) { if (solo == null) return; if (solo.Unleash(HandAt(h), pose.HandRot(h).Forward)) Shake(-1, 0.8f, 0.18f); else Shake(h, 0.2f, 0.12f); }
        /// <summary>The hand that aims and turns: 1 = right.</summary>
        public int Main => settings.leftHanded ? 0 : 1;

        /// <summary>A crawling casualty and each of the creatures move differently.</summary>
        void Shape(Actor a)
        {
            Life l = a?.life ?? Life.Active; Creature c = a != null && a.life == Life.Active ? a.creature : Creature.None; if (l == was && c == shape && arms.body != null) { Height(); return; } was = l; shape = c; Winding = -1;
            arms.body = l == Life.Downed ? BodyProfile.Downed() : l == Life.Turning ? new BodyProfile { speed = 0.3f, lift = 0.2f, pull = 0.5f, canGrip = false } : c switch { Creature.Stalker => BodyProfile.Stalker(), Creature.Howler => BodyProfile.Howler(), Creature.Brute => BodyProfile.Brute(), Creature.Spore => BodyProfile.Spore(), _ => BodyProfile.Survivor() }; drop = arms.body.bodyDrop; Height(); if (l == Life.Downed) { arms.LetGo(0); arms.LetGo(1); }
        }
        float drop; void Height() { arms.body.bodyDrop = drop * (1 + Mathx.Clamp(settings.height, -0.5f, 0.5f) * 0.3f); arms.spring = solo != null ? 1 + 0.04f * solo.save.Rank(Skill.Leap) : 1; if (solo != null && shape == Creature.None && solo.save.Rank(Skill.Grip) > 0) arms.body.sureGrip = 0.85f; }
        float Pace(Actor a) { if (a == null) return 1; float v = a.Has(Upgrade.LongLimbs) && a.Infected ? 1.07f : 1; if (a.Infected && a.Has(Upgrade.ThickHide)) v *= 0.96f; if (a.slow > 0) v *= 0.6f; if (a.act == Act.Stunned) v *= 0.25f; if (solo != null) v *= solo.Pace; return v; }

        float snapped; void Turn(in RigInput rig, float dt)
        {
            float x = Main == 1 ? rig.rightX : rig.leftX; if (settings.turn == TurnMode.Off) return; if (settings.turn == TurnMode.Smooth) { if (Math.Abs(x) > 0.2f) { arms.TurnBy((Math.Abs(x) - 0.2f) / 0.8f * Math.Sign(x) * settings.smoothSpeed * Mathx.Deg * dt); vignette = Math.Max(vignette, 0.7f * Math.Abs(x)); } return; }
            if (Math.Abs(x) > 0.65f) { if (snapped == 0) { snapped = Math.Sign(x); arms.TurnBy(snapped * settings.snapAngle * Mathx.Deg); } } else if (Math.Abs(x) < 0.35f) snapped = 0;
        }

        void Comfort(in RigInput rig, float dt) { float v = arms.velocity.Length, want = Mathx.Clamp01((v - 2.2f) / 5.5f) * 0.85f; if (charge > 0 || launched > 0) want = 1; launched -= dt; vignette = Math.Max(vignette, want * 0.999f); Vignette = Mathx.MoveTowards(Vignette, vignette * settings.vignette, dt * 4); vignette = Mathx.MoveTowards(vignette, want, dt * 5); }

        void Compose()
        {
            byte f = 0; for (int h = 0; h < 2; h++) { HandState q = arms.hands[h]; if (last.body.Grip(h)) f |= (byte)(1 << h); if (q.holding) f |= (byte)(4 << h); } if (arms.Grounded) f |= 16; if (arms.Wet > 0.1f) f |= 32; if (arms.Tuck > 0.5f) f |= 64; if (Talking) f |= 128;
            pose = new Pose { head = arms.head, headRot = arms.headRotation, left = Shown(0), right = Shown(1), leftRot = arms.ToWorld(last.body.leftRot.Safe()), rightRot = arms.ToWorld(last.body.rightRot.Safe()), velocity = arms.velocity, flags = f };
        }
        Vec3 Shown(int h) => arms.head + (arms.hands[h].position - arms.head).ClampLength(1.9f);
        /// <summary>Set by whoever listens to the microphone.</summary>
        public bool Talking;

        // ---- what the arms did

        void Listen(Actor a, float dt)
        {
            for (int h = 0; h < 2; h++) grasps[h].hitIn -= dt;
            foreach (MoveEvent e in arms.events)
            {
                moved(e); float v = Mathx.Clamp01(e.speed / 6);
                switch (e.kind)
                {
                    case MoveEventKind.Touch: Shake(e.hand, 0.12f + 0.55f * v, 0.018f + 0.02f * v); if (a != null && a.Up && e.hand >= 0) Struck(e, a); break; case MoveEventKind.Grab: Shake(e.hand, 0.35f, 0.03f); break; case MoveEventKind.Slip: Shake(e.hand, 0.18f, 0.03f); break; case MoveEventKind.Land: Shake(-1, 0.2f + 0.6f * v, 0.05f); break; case MoveEventKind.Bump: Shake(-1, 0.5f * v, 0.05f); break; case MoveEventKind.Splash: Shake(-1, 0.4f, 0.08f); break; case MoveEventKind.Stroke: Shake(e.hand, 0.22f, 0.06f); break;
                }
            }
            arms.events.Clear();
        }

        /// <summary>A hand has met something hard enough to matter: a door swings open or takes damage, glass breaks, a closed fist knocks.</summary>
        void Struck(in MoveEvent e, Actor a)
        {
            Grasp g = grasps[e.hand]; bool fist = last.body.Grip(e.hand); if (e.device >= 0 && e.device < state.devices.Length && e.speed > 0.9f && g.hitIn <= 0) { g.hitIn = 0.25f; send(new Command { kind = CommandKind.Hit, hand = e.hand, target = e.device, value = Math.Min(12, e.speed), position = e.position }); Shake(e.hand, 0.7f, 0.05f); }
            else if (fist && a.Survivor && a.Item(e.hand) < 0 && e.speed > 1.6f && !arms.hands[e.hand].holding && time - knocked > 0.7f && arms.velocity.FlatLength < 1.5f) { knocked = time; send(new Command { kind = CommandKind.Knock, hand = e.hand, target = -1 }); }
        }
        float knocked = -9;

        // ---- what a hand does

        Vec3 HandAt(int h) => arms.hands[h].position; Vec3 Real(int h) => arms.hands[h].target;
        Vec3 Swing(int h) { Grasp g = grasps[h]; Vec3 a = g.trail[(g.k + 1) % g.trail.Length], b = g.trail[g.k]; float t = 0; for (int i = 0; i < g.trail.Length; i++) if (i != (g.k + 1) % g.trail.Length) t += g.steps[i]; return a == Vec3.Zero || t <= 0 ? Vec3.Zero : (b - a) / t; }

        static bool Turned(DeviceKind k) => k == DeviceKind.Lever || k == DeviceKind.Valve || k == DeviceKind.Crank || k == DeviceKind.Breaker;
        static bool Slid(DeviceKind k) => k == DeviceKind.Door || k == DeviceKind.Shutter || k == DeviceKind.Cabinet;
        float To(int i, Vec3 p) { DeviceDef d = place.level.devices[i]; if (place.panels[i] != null) return place.panels[i].enabled ? place.panels[i].Distance(p, out _) : 99; Vec3 q = Quat.FromYaw(-d.yaw) * (p - d.position); return new Vec3(Math.Max(0, Math.Abs(q.x) - d.half.x), Math.Max(0, Math.Abs(q.y) - d.half.y), Math.Max(0, Math.Abs(q.z) - d.half.z)).Length; }

        /// <summary>The nearest thing within reach that this body can do something with.</summary>
        Focus Look(int h, Actor a)
        {
            Focus f = Focus.None; Vec3 p = HandAt(h); float reach = 0.17f + settings.assist * 0.08f + settings.reach * 0.25f;
            bool seeks = state.mode == GameMode.HideSeek; if (a.Survivor || seeks) foreach (Item it in state.items) { if (!a.Survivor && !Heft.Rolls(it.kind)) continue; if (it.kind == ItemKind.None || it.where != ItemWhere.World && it.where != ItemWhere.Socket) continue; if (it.where == ItemWhere.Socket && InDone(it)) continue; float d = Vec3.Distance(it.position + Vec3.Up * 0.04f, p) - 0.05f; if (d < reach + 0.04f && d < f.distance) { f.distance = d; f.item = it.index; } }
            for (int i = 0; i < state.devices.Length; i++)
            {
                DeviceKind k = place.level.devices[i].kind; if (!(Slid(k) && !(seeks && a.Known && state.phase == MatchPhase.HeadStart) || a.Survivor && (Turned(k) || k == DeviceKind.Button || k == DeviceKind.HoldPad)) || Vec3.SqrDistance(place.level.devices[i].position, p) > 9) continue; DeviceNow n = state.devices[i]; if (n.Has(DeviceFlags.Broken) || Turned(k) && n.Has(DeviceFlags.Done)) continue; float d = To(i, p); if (Slid(k)) d += 0.03f; else if (d < 0.3f) d = Math.Min(d, To(i, Real(h)));       // a machine may stand in the way of the last few centimetres
                if (d < reach && d < f.distance) { f.distance = d; f.item = -1; f.device = i; }
            }
            return f;
        }
        bool InDone(Item it) { foreach (DeviceNow n in state.devices) if (n.holds == it.kind && n.Has(DeviceFlags.Done) && Vec3.SqrDistance(place.level.devices[n.index].position, it.position) < 0.04f) return true; return false; }

        void Hand(int h, Actor a, in RigInput rig, float dt)
        {
            Grasp g = grasps[h]; bool grip = rig.body.Grip(h), pressed = grip && !g.gripWas, released = !grip && g.gripWas; int holds = a.Item(h); g.itemQuiet -= dt; if (g.wanted >= 0) { g.wantedFor -= dt; if (holds >= 0 || g.wantedFor <= 0) { if (holds >= 0) Shake(h, 0.5f, 0.04f); g.wanted = -1; } } if (holds != g.item) { if (holds >= 0) g.itemQuiet = Math.Max(g.itemQuiet, 0.08f); g.item = holds; g.plugged = false; g.using_ = false; g.useFor = 0; }
            if (holds >= 0) { focus[h] = Focus.None; Item had = state.items[holds]; bool pulls = rig.Trigger(h) && !atScreen[h], fights = g.itemQuiet <= 0 && Fights(h, a, had, rig, pulls, dt); Carry(h, a, had, grip, pressed, pulls && !fights, dt); return; } armed[h].known = false; if (ProgressHand == h) { ProgressHand = -1; Progress = 0; }
            if (mage != null && a.wand == h + 1) { Let(h); focus[h] = Focus.None; Wand(h, rig, released, grip, dt); return; }
            if (guided[h]) { Let(h); focus[h] = Focus.None; return; } if (g.device >= 0) { if (!grip || !Work(h, a, dt)) Let(h); return; }
            focus[h] = Look(h, a); Focus f = focus[h]; if (f.device >= 0) { DeviceKind k = place.level.devices[f.device].kind; if (k == DeviceKind.Button && f.distance < (g.touched > 0 ? 0.15f : 0.035f) && g.hitIn <= 0) { g.hitIn = 0.7f; send(new Command { kind = CommandKind.Hit, hand = h, target = f.device, value = Math.Max(1, Swing(h).Length), position = HandAt(h) }); Shake(h, 0.6f, 0.04f); return; } if (k == DeviceKind.HoldPad && f.distance < 0.07f) { if (!state.devices[f.device].Has(DeviceFlags.Done)) { if (g.hitIn <= 0) { g.hitIn = 0.6f; send(new Command { kind = CommandKind.Grip, hand = h, target = f.device }); } Shake(h, 0.1f + 0.3f * state.devices[f.device].value, 0.02f); } return; } }
            if (!pressed || g.wanted >= 0) return; int passed = a.Item(1 - h); if (passed >= 0 && !arms.hands[h].holding && Vec3.Distance(Real(h), Real(1 - h)) < 0.13f) { g.wanted = passed; g.wantedFor = 0.7f; send(new Command { kind = CommandKind.Take, hand = h, target = passed }); Shake(h, 0.5f, 0.04f); return; }       // from one hand into the other
            if (!f.Any && !arms.hands[h].holding && FromBody(h, a)) return; if (!f.Any && !arms.hands[h].holding && ToWand(h)) return; if (!f.Any && !arms.hands[h].holding && solo != null && solo.belt.Count > 0 && AtBelt(h)) { int i = solo.belt.FindIndex(b => b.kind == solo.Brings); if (solo.Draw(h, i >= 0 ? i : solo.belt.Count - 1)) { g.itemQuiet = 0.3f; Shake(h, 0.6f, 0.05f); Drawn?.Invoke(h); } return; }
            if (f.item >= 0) { g.wanted = f.item; g.wantedFor = 0.7f; arms.LetGo(h); send(new Command { kind = CommandKind.Take, hand = h, target = f.item }); Shake(h, 0.3f, 0.025f); }
            else if (f.device >= 0 && !arms.hands[h].holding) { g.device = f.device; g.from = Real(h); g.start = g.value = state.devices[f.device].value; g.sendIn = 0; g.wrong = 0; g.last = Angle(f.device, Real(h)); send(new Command { kind = CommandKind.Grip, hand = h, target = f.device }); Shake(h, 0.4f, 0.03f); }
        }
        void Let(int h) { Grasp g = grasps[h]; if (g.device < 0) return; if (state != null) send(new Command { kind = CommandKind.Ungrip, hand = h, target = g.device }); g.device = -1; ReachesWrongWay = false; }
        float Angle(int device, Vec3 p) { DeviceDef d = place.level.devices[device]; Vec3 q = Quat.FromYaw(-d.yaw) * (p - d.position); return (float)Math.Atan2(q.y, q.x); }

        /// <summary>A lever goes down with the hand, a wheel turns with it, a door slides with it. false: it has slipped out of the hand.</summary>
        bool Work(int h, Actor a, float dt)
        {
            Grasp g = grasps[h]; DeviceDef d = place.level.devices[g.device]; DeviceNow n = state.devices[g.device]; Vec3 p = Real(h); if (n.Has(DeviceFlags.Broken) || To(g.device, p) > 0.55f) return false;
            switch (d.kind)
            {
                case DeviceKind.Lever: g.value = g.start + (g.from.y - p.y) / 0.34f; break; case DeviceKind.Breaker: g.value = g.start + (g.from.y - p.y) / 0.2f; break;
                case DeviceKind.Valve: case DeviceKind.Crank: float now = Angle(g.device, p), by = Mathx.WrapAngle(now - g.last); g.last = now; float turns = d.kind == DeviceKind.Valve ? ThingShow.ValveTurns : ThingShow.CrankTurns; g.wrong = Mathx.Clamp(g.wrong + by, 0, 6); ReachesWrongWay = g.wrong > 3; if (n.Has(DeviceFlags.Done)) return false; g.value = Mathx.Clamp(g.value - by / (turns * Mathx.Tau), n.value - 0.02f, n.value + 0.2f); break;
                default: Vec3 way = d.travel; g.value = g.start + Vec3.Dot(p - g.from, way) / Math.Max(0.01f, way.SqrLength); break;
            }
            g.value = d.kind == DeviceKind.Valve || d.kind == DeviceKind.Crank ? Math.Max(0, g.value) : Mathx.Clamp(g.value, -0.15f, 1.15f); g.sendIn -= dt; if (g.sendIn <= 0) { g.sendIn = 0.05f; send(new Command { kind = CommandKind.Turn, hand = h, target = g.device, value = Mathx.Clamp01(g.value) }); if (Math.Abs(g.value - n.value) > 0.004f || n.value > 0.01f && n.value < 0.99f) Shake(h, d.kind == DeviceKind.Crank ? 0.35f : 0.2f, 0.02f); }
            return true;
        }

        // ---- carrying, using, throwing

        bool Fits(Item it, DeviceDef d) => d.kind == DeviceKind.Socket || d.kind == DeviceKind.CardReader ? d.accepts == it.kind || d.accepts == ItemKind.ChemRed && it.kind >= ItemKind.ChemRed && it.kind <= ItemKind.ChemBlue : false;
        int SocketFor(Item it, Vec3 p, float reach) { int best = -1; for (int i = 0; i < state.devices.Length; i++) { DeviceDef d = place.level.devices[i]; if (!Fits(it, d) || state.devices[i].holds != ItemKind.None || state.devices[i].Has(DeviceFlags.Done)) continue; float x = To(i, p); if (x < reach) { reach = x; best = i; } } return best; }
        /// <summary>The socket that what is in this hand would go into, if it is let go now.</summary>
        public int Socket(int h) => Me != null && Me.Item(h) >= 0 ? SocketFor(state.items[Me.Item(h)], HandAt(h), 0.42f) : -1;

        void Carry(int h, Actor a, Item it, bool grip, bool pressed, bool trigger, float dt)
        {
            Grasp g = grasps[h]; if (g.itemQuiet > 0) return; bool let = settings.holdToGrip ? !grip : pressed; if (Loads(h, a, it, let)) return;
            int near = SocketFor(it, HandAt(h), 0.12f); if (near >= 0 && !g.plugged) { g.plugged = true; Plug(h, near); return; } if (near < 0) g.plugged = false;
            if (let)
            {
                if (Hangs(h, a, it)) return; if (solo != null && AtBelt(h) && Swing(h).Length < 1.7f && solo.Stow(h)) { g.itemQuiet = 0.35f; Shake(h, 0.5f, 0.06f); Drawn?.Invoke(h); return; } g.itemQuiet = 0.35f; int s = SocketFor(it, HandAt(h), 0.42f); if (s >= 0) { Plug(h, s); return; } Vec3 v = Swing(h); if (v.Length > 1.7f) { send(new Command { kind = CommandKind.Throw, hand = h, target = -1, direction = (v * 1.2f).ClampLength(11) }); Shake(h, 0.4f, 0.04f); } else send(new Command { kind = CommandKind.Drop, hand = h, target = -1 }); return;
            }
            bool shot = trigger && !g.triggerWas; if (it.kind == ItemKind.Stabiliser || it.kind == ItemKind.Medkit || it.kind == ItemKind.Serum)
            {
                float need = (it.kind == ItemKind.Medkit ? balance.bandageTime : balance.stabiliserTime) * (solo != null && solo.save.Rank(Skill.Hands) > 0 ? 0.67f : 1); int who = it.kind == ItemKind.Serum ? a.index : Patient(h, a, it.kind); if (!trigger || who < 0) { if (g.using_) { g.using_ = false; ProgressHand = -1; Progress = 0; } if (shot) Shake(h, 0.2f, 0.02f); return; }
                if (!g.using_) { g.using_ = true; g.useFor = 0; send(new Command { kind = CommandKind.Use, hand = h, target = who, value = 0 }); } g.useFor += dt; ProgressHand = h; Progress = Mathx.Clamp01(g.useFor / need); Shake(h, 0.15f + 0.35f * Progress, 0.02f); if (g.useFor >= need) { send(new Command { kind = CommandKind.Use, hand = h, target = who, value = 1 }); g.useFor = -0.6f; Shake(h, 0.8f, 0.08f); }
                return;
            }
            if (!shot || it.active) return; int target = -1; if (it.kind == ItemKind.Lockdown) { target = DoorAt(h); if (target < 0) { Shake(h, 0.2f, 0.12f); return; } } send(new Command { kind = CommandKind.Use, hand = h, target = target, value = 1, position = HandAt(h) }); Shake(h, 0.5f, 0.05f);
        }
        void Plug(int h, int socket) { grasps[h].itemQuiet = 0.35f; send(new Command { kind = CommandKind.Plug, hand = h, target = socket }); Shake(h, 0.6f, 0.05f); }

        /// <summary>Who needs it: whoever lies or stands next to this hand, or else oneself.</summary>
        int Patient(int h, Actor a, ItemKind k)
        {
            int best = -1; float near = 1.05f; foreach (Actor o in state.actors) { if (o == a || !o.used || !o.Survivor || !(o.life == Life.Active && (o.health < 95 || o.infection > 0.05f) || o.life == Life.Downed && k == ItemKind.Stabiliser)) continue; float d = Vec3.Distance(o.pose.Chest, HandAt(h)); if (d < near) { near = d; best = o.index; } }
            return best >= 0 ? best : a.health < 99 || a.infection > 0.03f ? a.index : -1;
        }
        int DoorAt(int h) { int best = -1; float near = 2.5f; for (int i = 0; i < state.devices.Length; i++) { DeviceDef d = place.level.devices[i]; if (d.kind != DeviceKind.Door && d.kind != DeviceKind.Shutter || state.devices[i].Has(DeviceFlags.Broken) || d.name == "shutter_alpha") continue; float x = Vec3.Distance(d.position, HandAt(h)); if (x < near) { near = x; best = i; } } return best; }

        /// <summary>Hands on somebody who is down: that is all it takes, and that nobody comes.</summary>
        void Help(Actor a, float dt)
        {
            int who = -1, hands = 0; for (int h = 0; h < 2; h++) foreach (Actor o in state.actors) if (o.used && o.life == Life.Downed && o != a && Match.ToBody(HandAt(h), o.pose) < 0.2f + settings.assist * 0.08f) { if (who < 0) who = o.index; if (who == o.index) { hands++; Shake(h, 0.12f + 0.4f * o.rescue, 0.02f); } if (!focus[h].Any) focus[h] = new Focus { item = -1, device = -1, actor = o.index }; break; }
            Rescuing = who; if (who < 0) { helpIn = 0; return; } if ((helpIn -= dt) <= 0) { helpIn = 0.15f; send(new Command { kind = CommandKind.Rescue, target = who, value = hands }); }
        }
        float helpIn; public int Rescuing { get; private set; } = -1;

        // ---- a creature's hands

        float windFor, charge, launched, ranInto; Vec3 chargeWay; int windHand; bool raised;
        static float Cool(Actor a, int slot) => slot == 0 ? a.cool0 : slot == 1 ? a.cool1 : a.cool2;
        public static bool Can(Balance b, Actor a, int slot) => a.creature != Creature.None && slot >= 0 && slot < 3 && b.Of(a.creature).cool[slot] > 0 && Cool(a, slot) <= 0;

        void Hunt(Actor a, in RigInput rig, float dt)
        {
            if (a.creature == Creature.None) return; CreatureSpec s = balance.Of(a.creature); bool free = a.act != Act.Stunned && state.phase != MatchPhase.HeadStart;
            for (int h = 0; h < 2; h++)
            {
                Grasp g = grasps[h]; g.strikeIn -= dt; if (!free || charge > 0 || g.strikeIn > 0 || Swing(h).Length < 1.8f) continue;
                foreach (Actor v in state.actors) if (v.Up && v.Survivor && Match.ToBody(HandAt(h), v.pose) < s.strikeReach + 0.1f) { grasps[0].strikeIn = grasps[1].strikeIn = s.strikeEvery * 0.97f; send(new Command { kind = CommandKind.Strike, hand = h, target = v.index, position = HandAt(h) }); Shake(h, 0.9f, 0.08f); break; }
            }
            if (a.act == Act.Stunned) { if (Winding >= 0) Stop(); charge = 0; return; } if (state.phase == MatchPhase.HeadStart) return;
            // Which wind-up is asked for: the trigger of the aiming hand, the other trigger, the button above; and a Brute's raised fists.
            int main = Main, ask = rig.Trigger(main) && !atScreen[main] ? 0 : rig.Trigger(1 - main) && !atScreen[1 - main] ? 1 : rig.High(main) ? 2 : -1; if (ask >= 0) windHand = ask == 1 ? 1 - main : main; bool up = HandAt(0).y > arms.head.y + 0.1f && HandAt(1).y > arms.head.y + 0.1f && rig.body.leftGrip && rig.body.rightGrip && !arms.Holding; bool fists = a.creature == Creature.Brute && ask < 0 && (up || raised && Winding == 0); if (fists) ask = 0;
            if (Winding < 0)
            {
                if (ask >= 0 && Can(balance, a, ask) && a.act == Act.None && !blocked) { Winding = ask; windFor = 0; raised = fists; Ready = false; send(new Command { kind = CommandKind.Charge, target = ask, value = 1, direction = Way(windHand) }); } else if (ask >= 0 && !blocked) { blocked = true; Shake(windHand, 0.15f, 0.05f); } if (ask < 0) blocked = false; return;
            }
            windFor += dt; float need = s.windup[Winding] + (Winding == 0 && a.creature == Creature.Howler && a.Has(Upgrade.WideThroat) ? 0.3f : 0); Aim = Way(windHand); bool wasReady = Ready; Ready = windFor >= need; if (Ready && !wasReady) Shake(-1, 0.8f, 0.06f); else Shake(raised ? -1 : windHand, 0.08f + 0.3f * Mathx.Clamp01(windFor / need), 0.015f);
            bool strike = raised && HandAt(0).y < arms.head.y - 0.15f && HandAt(1).y < arms.head.y - 0.15f, go = raised ? strike : ask != Winding || windFor > need + 3; if (!go) return;
            int slot = Winding; Winding = -1; blocked = ask >= 0; if (!Ready) { send(new Command { kind = CommandKind.Charge, target = slot, value = 0 }); return; } Ready = false; Vec3 way = Aim;
            send(new Command { kind = CommandKind.Ability, target = slot, direction = way, position = (HandAt(0) + HandAt(1)) * 0.5f }); Shake(-1, 1, 0.12f); if (a.creature == Creature.Stalker && slot == 0) { arms.Launch(way * balance.pounceSpeed * (a.Has(Upgrade.Coiled) ? 1.18f : 1), 0.3f); launched = balance.pounceTime; } else if (a.creature == Creature.Brute && slot == 1) { charge = balance.chargeTime; chargeWay = arms.headRotation.Forward.Flat.Normalized; ranInto = 0; }
        }
        bool blocked;
        /// <summary>Where a leap or a scream goes: along the hand that aims, for a scream along the gaze. A leap from the ground goes upwards at least a little, or the floor would stop it.</summary>
        Vec3 Way(int h) { Actor a = Me; if (a.creature == Creature.Stalker) { Vec3 f = pose.HandRot(h).Forward; f = (f + Vec3.Up * 0.12f).Normalized; if (arms.Grounded && f.y > -0.5f && f.y < 0.3f) f = (f.Flat.Normalized * 0.954f + Vec3.Up * 0.3f); return f; } return arms.headRotation.Forward; }

        /// <summary>A Brute that runs does not stop for much. It can lean into a curve by looking.</summary>
        void Charge(float dt)
        {
            charge -= dt; Vec3 look = arms.headRotation.Forward.Flat.Normalized; float turn = Mathx.Clamp(Mathx.WrapAngle((float)Math.Atan2(look.x, look.z) - (float)Math.Atan2(chargeWay.x, chargeWay.z)), -0.9f * dt, 0.9f * dt); chargeWay = Quat.FromYaw(turn) * chargeWay;
            if (balance.chargeTime - charge > 0.35f && arms.velocity.FlatLength < 2.4f) ranInto += dt; else ranInto = 0; Actor a = Me; if (ranInto > 0.12f || charge <= 0 || a == null || !a.Up || a.act == Act.Stunned) { charge = 0; if (ranInto > 0.12f) Shake(-1, 1, 0.2f); arms.airborneLock = 0; return; } Vec3 v = chargeWay * balance.chargeSpeed; v.y = Math.Min(arms.velocity.y, 2); arms.Launch(v, 0.08f);
        }
        public bool Charging => charge > 0;

        // ---- hide and seek

        readonly bool[] asks = new bool[4]; Vec3 knackWay; float knackQuiet;
        /// <summary>A seeker's hand has only to touch. What each side can do lies on the triggers of empty hands and the two buttons of the hand that aims.</summary>
        void Plays(Actor a, in RigInput rig, float dt)
        {
            SeekBalance b = balance.seek; knackQuiet -= dt; int main = Main; bool Free(int h) => a.Item(h) < 0 && !atScreen[h] && grasps[h].device < 0; if (a.Infected)
            {
                bool free = a.act != Act.Stunned && state.phase == MatchPhase.Hunt; for (int h = 0; h < 2; h++) { Grasp g = grasps[h]; g.strikeIn -= dt; if (!free || g.strikeIn > 0 || a.Masked && Swing(h).Length < 1) continue; foreach (Actor v in state.actors) if (v.Up && v.Survivor && Match.ToBody(HandAt(h), v.pose) < b.tagReach + 0.04f) { grasps[0].strikeIn = grasps[1].strikeIn = b.tagEvery * 1.05f; send(new Command { kind = CommandKind.Strike, hand = h, target = v.index, position = HandAt(h) }); Shake(h, 0.5f, 0.04f); break; } }
            }
            for (int i = 0; i < 4; i++)
            {
                int h = a.Infected ? i == 1 ? 1 - main : main : i == 2 ? 1 - main : main; bool now = a.Masked ? false : a.Infected ? i == 2 ? rig.High(main) : i < 2 && rig.Trigger(h) : i == 0 ? rig.High(main) : i == 3 ? rig.Low(main) : rig.Trigger(h); bool button = a.Infected ? i == 2 : i == 0 || i == 3, was = asks[i]; asks[i] = now; if (now && !was && (button || Free(h))) Knack(i, h);
            }
        }
        /// <summary>Sets one of them off, where this hand points or along a way that is given. The host decides whether it happens.</summary>
        public void Knack(int slot, int hand, Vec3? along = null)
        {
            Actor a = Me; if (a == null || !a.Up || state.mode != GameMode.HideSeek || knackQuiet > 0 || slot > (a.Infected ? 2 : 3)) return; knackQuiet = 0.25f; bool rests = Match.Wait(a, slot) > 0.05f || a.Infected && state.phase != MatchPhase.Hunt; if (rests) { Shake(hand, 0.2f, 0.1f); return; }
            Vec3 way = along ?? pose.HandRot(hand).Forward; bool leaps = a.Infected ? slot == 0 : slot == 1; if (leaps) { way = (way + Vec3.Up * 0.1f).Normalized; if (arms.Grounded && way.y > -0.5f && way.y < 0.25f) way = way.Flat.Normalized * 0.968f + Vec3.Up * 0.25f; } knackWay = way; send(new Command { kind = CommandKind.Ability, target = slot, direction = way, position = HandAt(hand) }); Shake(hand, 0.6f, 0.06f);
        }
        void Leaps(in GameEvent e) { bool seeker = e.extra == 1; int slot = (int)(e.value + 0.5f); if (slot != (seeker ? 0 : 1) || knackWay == Vec3.Zero) return; arms.LetGo(0); arms.LetGo(1); arms.Launch(knackWay * (seeker ? balance.seek.burstSpeed : balance.seek.leapSpeed), 0.25f); launched = 0.4f; Shake(-1, 0.8f, 0.12f); }

        // ---- what others do to this body

        public void Event(in GameEvent e)
        {
            if (e.kind == EventKind.Slam || e.kind == EventKind.FlashBang) { float d = Vec3.Distance(e.position, arms.head); if (d < 9) Shake(-1, 1 - d / 10, 0.18f); } if (e.actor != me || me < 0) return; ArmEvent(e);
            switch (e.kind)
            {
                case EventKind.Knocked: arms.Launch(e.position, 0.18f); Shake(-1, 1, 0.16f); break; case EventKind.Hurt: Shake(-1, 1, 0.14f); break; case EventKind.Downed: Shake(-1, 1, 0.5f); break; case EventKind.Screamed: arms.LetGo(0); arms.LetGo(1); Shake(-1, 1, 0.6f); break; case EventKind.Rescued: Shake(-1, 0.6f, 0.25f); break; case EventKind.Infected: Shake(-1, 1, 0.9f); break; case EventKind.Transformed: Shake(-1, 1, 0.4f); break; case EventKind.ChargeCrash: charge = 0; break; case EventKind.KnackUsed: Leaps(e); break; case EventKind.Tagged: Shake(-1, 1, 0.18f); break; case EventKind.Stunned: charge = 0; Stop(); Shake(-1, 0.8f, 0.3f); break;
            }
        }

        // ---- whoever is out looks on

        /// <summary>Stays where the match has put it until the player asks for the next place. The view never moves by itself.</summary>
        void Watch(in RigInput rig, float dt)
        {
            bool next = rig.Trigger(Main) && !grasps[Main].triggerWas && !atScreen[Main], back = rig.Trigger(1 - Main) && !grasps[1 - Main].triggerWas && !atScreen[1 - Main]; var spots = place.level.Spots(SpotKind.Spectate); if (spots.Count == 0) spots = place.level.Spots(SpotKind.Vantage); int n = spots.Count; if (n == 0) return;
            if (watched < 0 || next || back) { watched = watched < 0 ? Nearest(spots) : ((watched + (next ? 1 : -1)) % n + n) % n; Vec3 at = spots[watched].position; float yaw = spots[watched].yaw; if (Dark < 0.5f) Dark = 1; arms.Teleport(at, yaw - rig.body.headRot.Yaw); } arms.velocity = Vec3.Zero; Vec3 keep = spots[watched].position; arms.headRotation = arms.ToWorld(rig.body.headRot); for (int h = 0; h < 2; h++) arms.hands[h].position = arms.hands[h].target = keep + Quat.FromYaw(arms.yaw) * (rig.body.Hand(h) - rig.body.head);
        }
        int Nearest(List<Spot> l) { int b = 0; for (int i = 1; i < l.Count; i++) if (Vec3.SqrDistance(l[i].position, arms.head) < Vec3.SqrDistance(l[b].position, arms.head)) b = i; return b; }

        /// <summary>In the holding area there is one button to press.</summary>
        void Idle(int h, in RigInput rig) { focus[h] = Focus.None; if (place == null) return; grasps[h].hitIn -= 1 / 72f; for (int i = 0; i < place.level.devices.Count; i++) if (place.level.devices[i].kind == DeviceKind.Button && To(i, HandAt(h)) < 0.05f) { focus[h] = new Focus { item = -1, actor = -1, device = i }; if (grasps[h].hitIn <= 0) { grasps[h].hitIn = 0.8f; Shake(h, 0.7f, 0.05f); Pressed?.Invoke(place.level.devices[i].name); } } }
        public event Action<string> Pressed; /// <summary>Something went to the belt or came from it.</summary>
        public event Action<int> Drawn;
    }
}
