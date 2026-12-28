using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// Somebody who comes along. Keeps a few steps behind, gets out of the way, ducks when it gets dangerous, looks at what makes a noise, and can be
    /// asked to work something. Never has to be fetched: whoever falls too far behind catches up while nobody looks.
    /// </summary>
    public sealed partial class Companion : Brain
    {
        public enum Aim : byte { Follow, Stay, Go, Hold, Hide }
        public Aim Now { get; private set; } = Aim.Stay; public Actor Body => me; readonly Solo solo; Aim before; Vec3 to, facing; float speed, aimFor, lookIn, stuck, aside, clearFor, turn; int goal = -1, device = -1; Action then; Vec3? look, pointed; float pointFor; bool said;
        /// <summary>Who this is. It decides how soon they duck, how close they stay, whom they look at, and whether they dare anything.</summary>
        public Soul soul; float T(Trait t) => soul == null ? 0.5f : soul.mind.temper[t]; Func<Vec3> face; float faceFor, breakIn = 1.4f, breakFor, braveIn = 20, slipIn = 30, startled; Vec3 glance_; Vec3? work; bool low, hands; readonly Queue<(float at, string text)> reasons = new Queue<(float, string)>(); /// <summary>What went on in them lately, for whoever wants to look.</summary>
        public IEnumerable<(float at, string text)> Reasons => reasons; string last_ = ""; public void Because(string text) { if (text == last_) return; last_ = text; reasons.Enqueue((now, text)); if (reasons.Count > 10) reasons.Dequeue(); }
        /// <summary>Turns to somebody for a while. Nobody stares: now and then the eyes go somewhere else, sooner if one is shy or does not trust the other.</summary>
        public void Face(Func<Vec3> to, float seconds) { if (face == null || faceFor <= 0) { breakIn = rng.Range(1.6f, 3.2f); breakFor = 0; } face = to; faceFor = seconds; }
        public void Startle(Vec3 at) { if (startled > 0) return; startled = 0.5f + T(Trait.Fear) * 0.9f; look = at; lookIn = 1.6f + T(Trait.Curiosity); if (T(Trait.Fear) > 0.4f) body.Pause(0.35f); }
        /// <summary>Does something with their hands, or sits down, where they stand.</summary>
        public void Settle_(Vec3 at, bool low, bool hands) { work = at; this.low = low; this.hands = hands; }
        /// <summary>Whether creatures go after this one too; whether it hides by itself.</summary>
        public bool exposed, careful = true, mayWait; /// <summary>Called when it ducks (true) and when it gets up again.</summary>
        public Action<bool> ducked; public override string Mood => Now + (device >= 0 ? " " + m.level.devices[device].name : "");

        public Companion(Match m, Actor a, Solo solo) : base(m, a) { this.solo = solo; body.stand = 0.92f; skill = 1; }
        void Set(Aim a) { if (a != Now) Because(a.ToString().ToLowerInvariant()); Now = a; work = null; aimFor = 0; goal = -1; body.reach = null; body.grip = false; stuck = 0; }
        public void Follow() { device = -1; Set(Aim.Follow); }
        public void Stay(Vec3? lookAt = null) { device = -1; Set(Aim.Stay); look = lookAt; body.Stop(); }
        public void Go(Vec3 where, float speed = 2.6f, Action then = null) { device = -1; Set(Aim.Go); to = where; this.speed = speed; this.then = then; facing = Vec3.Zero; }
        /// <summary>Goes to a machine and works it until told otherwise.</summary>
        public void Hold(int device, float speed = 3) { Set(Aim.Hold); this.device = device; this.speed = speed; to = m.level.devices[device].position; facing = m.level.devices[device].Facing; }
        public void Point(Vec3 at, float seconds = 2.5f) { pointed = at; pointFor = seconds; }
        public bool At(Vec3 p, float d = 1.6f) => Vec3.Distance(me.pose.head, p) < d;

        protected override void Mind(float dt)
        {
            aimFor += dt; body.headLow = false; if (me.life != Life.Active) { body.speed = 0; body.headLow = true; body.Stop(); body.look = solo.me.pose.head; return; } MindDoor(dt); if (body.stuckAt >= 0 && body.Moving) return; if (Now != Aim.Hold) body.reach = null; Look(dt);
            if (pointFor > 0 && pointed != null) { pointFor -= dt; Vec3 d = (pointed.Value - me.pose.head).Normalized; body.reachHand = 1; body.reach = me.pose.head + d * 0.75f + Vec3.Down * 0.15f; body.look = pointed; }
            Actor p = solo.me; float far = Vec3.Distance(p.pose.head, me.pose.head); Danger(dt);
            switch (Now)
            {
                case Aim.Hide: body.headLow = true; if (goal >= 0) GoTo(goal, 3.4f, 5); if (clearFor > 2.5f && aimFor > 3) { bool told = said; said = false; Set(before); if (told) ducked?.Invoke(false); } break;
                case Aim.Stay: body.speed = 0; if (work != null) Busy(dt); Aside(p, far, dt); break;
                case Aim.Go: if (goal < 0) goal = NodeNear(to); if (GoTo(goal, speed, 2.5f)) { Action f = then; then = null; Set(Aim.Stay); f?.Invoke(); } else Catch(dt, to); break;
                case Aim.Hold:
                    if (goal < 0) goal = NodeFor(to, facing); if (!GoTo(goal, speed, 2.5f) && Vec3.Distance(me.pose.head, to) > 1.2f) { Catch(dt, to); break; } body.speed = 0; body.look = to; body.reachHand = 1; DeviceDef d = m.level.devices[device]; DeviceNow n = S.devices[device];
                    if (d.kind == DeviceKind.Crank || d.kind == DeviceKind.Valve) { turn += dt * 6; body.reach = to + new Vec3((float)Math.Cos(turn) * 0.16f, (float)Math.Sin(turn) * 0.16f, 0); } else body.reach = to; body.grip = true; if (n.Has(DeviceFlags.Done)) break; Near(() => Do(d.kind == DeviceKind.HoldPad || d.kind == DeviceKind.Button ? CommandKind.Grip : CommandKind.Turn, device, Math.Min(1, n.value + 0.5f))); break;
                default:
                    if (far > 2.9f + T(Trait.Confidence) - T(Trait.Fear) * 0.6f) { body.speed = 0; if (goal < 0 || aimFor > 0.7f) { aimFor = 0; goal = Behind(p); } GoTo(goal, far > 8 ? 4.4f : far > 5 ? 3.3f : 2.1f, 1.2f); Catch(dt, p.pose.head); } else { if (body.Moving && far < 2.2f) body.Stop(); body.speed = 0; stuck = 0; Aside(p, far, dt); } break;
            }
        }
        /// <summary>The hand of somebody nobody plays reaches exactly what it works on.</summary>
        void Near(Action act) { Vec3 l = me.pose.left, r = me.pose.right; me.pose.right = to; act(); me.pose.left = l; me.pose.right = r; }

        /// <summary>A place two steps behind the player, on the side one comes from.</summary>
        int Behind(Actor p) { Vec3 f = p.pose.velocity.FlatLength > 0.6f ? p.pose.velocity.Flat.Normalized : p.pose.headRot.Forward.Flat.Normalized, s = new Vec3(f.z, 0, -f.x) * (me.index % 2 == 0 ? 0.7f : -0.7f); int n = Nav.Nearest(p.pose.head - f * 1.9f + s, 1.2f, 0.8f, 2.4f); return n >= 0 && W.CanSee(p.pose.head, Nav.nodes[n].position + Vec3.Up * 0.7f) ? n : NodeNear(p.pose.head - f * 1.2f); }
        void Aside(Actor p, float far, float dt) { aside -= dt; if (goal >= 0 && Now == Aim.Stay) { if (GoTo(goal, 2, 9)) goal = -1; return; } if (far > 1.1f || aside > 0 || p.pose.velocity.FlatLength < 0.5f) return; aside = 1.5f; Vec3 v = p.pose.velocity.Flat.Normalized, s = new Vec3(v.z, 0, -v.x); if (Vec3.Dot(s, me.pose.head - p.pose.head) < 0) s = -s; int n = Nav.Nearest(me.pose.head + s * 1.3f, 0.8f, 0.6f, 2); if (n >= 0) { goal = n; GoTo(n, 2.2f, 9); } }
        /// <summary>Left behind or stuck, and nobody is looking: it is simply there again.</summary>
        void Catch(float dt, Vec3 want)
        {
            stuck = body.Moving && me.pose.velocity.Length > 0.4f ? Math.Max(0, stuck - dt) : stuck + dt; float far = Vec3.Distance(me.pose.head, solo.me.pose.head); if (!(stuck > 7 || far > 26 && Now == Aim.Follow) || !solo.Hidden(me.pose.head)) return; int n = Now == Aim.Follow ? Behind(solo.me) : NodeNear(want); if (n < 0) return; Vec3 at = Nav.nodes[n].position + Vec3.Up * 0.9f; if (!solo.Hidden(at) && solo.Sees(at, 30)) return; stuck = 0; m.Warp(me, at, me.pose.headRot.Yaw);
        }
        void Danger(float dt)
        {
            bool bad = false; foreach (HunterBrain h in solo.Hunters) if (!h.passive) { float d = Vec3.Distance(h.Body.pose.head, me.pose.head); if (d < 3 + T(Trait.Fear) * 4 || d < 8 + T(Trait.Fear) * 10 && W.CanSee(h.Body.pose.head, me.pose.head)) { bad = true; body.look = h.Body.pose.head; } } if (solo.director.Dread >= Dread.Threat && solo.director.Dread <= Dread.Chase && Vec3.Distance(solo.me.pose.head, me.pose.head) < 16) bad = true;
            clearFor = bad ? 0 : clearFor + dt; if (!bad || !careful || Now == Aim.Hide || Now == Aim.Hold || Now == Aim.Go) return; before = Now; Set(Aim.Hide); float near = 9; foreach (Spot s in m.level.spots) if (s.kind == SpotKind.Hide) { float d = Vec3.Distance(s.position, me.pose.head); if (d < near) { near = d; goal = NodeNear(s.position); } } if (!said) { said = true; ducked?.Invoke(true); } if (soul != null && T(Trait.Fear) > 0.55f && slipIn <= 0 && rng.Chance(0.3f)) { slipIn = 150; Because("dropped something out of fear"); solo.Sound("drop", me.pose.head, 0.7f, 16); m.MakeNoise(me.pose.head, 9, me.index); }
        }
        /// <summary>Eyes: to what makes a noise, to whoever speaks or stands near, and now and then to nothing at all.</summary>
        void Look(float dt)
        {
            startled -= dt; braveIn -= dt; slipIn -= dt; if (startled > 0) { body.look = look; body.headLow |= T(Trait.Fear) > 0.6f; return; }
            if (faceFor > 0 && face != null)
            {
                faceFor -= dt; Vec3 at = face(); if (breakFor > 0) { breakFor -= dt; body.look = glance_; if (breakFor <= 0) breakIn = rng.Range(1.4f, 3f) + T(Trait.Confidence) * 2.5f; return; } if ((breakIn -= dt) <= 0) { breakFor = rng.Range(0.35f, 0.9f) + (1 - T(Trait.Confidence)) * 0.6f; Vec3 d = (at - me.pose.head).Normalized; glance_ = me.pose.head + Quat.FromYaw(rng.Chance(0.5f) ? 0.5f : -0.5f) * d * 2 + Vec3.Down * rng.Range(0.1f, 0.9f); } body.look = at; return;
            }
            foreach (Noise n in m.noises) if (n.actor != me.index && n.radius > 9 && m.time - n.time < 0.1f && Vec3.Distance(n.position, me.pose.head) < n.radius) { look = n.position; lookIn = 1.8f; } if ((lookIn -= dt) <= 0) { lookIn = rng.Range(1.2f, 4.5f); float d = Vec3.Distance(solo.me.pose.head, me.pose.head); look = d < 5 && rng.Chance(0.55f) ? solo.me.pose.head : body.Moving ? (Vec3?)null : me.pose.head + Vec3.FromYaw(me.pose.headRot.Yaw + rng.Range(-1.1f, 1.1f)) * 4 + Vec3.Up * rng.Range(-0.6f, 0.5f); } body.look = look;
        }
        void Busy(float dt)
        {
            body.headLow = low; if (body.Moving) return; body.look = lookIn > 0 && look != null ? look : work; if (!hands) return; turn += dt * (1.6f + T(Trait.Wit)); Vec3 to_ = (work.Value - me.pose.head).Normalized; body.reachHand = (int)(turn / 9) % 2; body.reach = me.pose.head + to_ * 0.55f + new Vec3((float)Math.Sin(turn) * 0.13f, -0.2f + (float)Math.Cos(turn * 0.7f) * 0.07f, (float)Math.Cos(turn) * 0.08f);
        }
        /// <summary>Somebody they care about is about to be caught, and they are not the one it is after. Some shout, and then run.</summary>
        public void Brave(bool hunted)
        {
            if (!hunted || braveIn > 0 || soul == null || solo.me.life != Life.Downed && solo.me.health > 45 || !soul.mind.now.Has(Deed.SawBeast, now, out WorkingMemory.Thought t) || Vec3.Distance(t.at, me.pose.head) < 5) return; Bond b = soul.mind.With(Chronicle.You); braveIn = 30; float dares = T(Trait.Risk) * 0.4f + T(Trait.Confidence) * 0.3f + b[Tie.Loyalty] * 0.3f + b[Tie.Gratitude] * 0.25f + T(Trait.Compassion) * 0.2f - T(Trait.Fear) * 0.6f; if (dares < 0.32f) { Because("does not dare to help"); return; }
            braveIn = 100; Because("draws it away from you"); solo.Remark_(this, Moment.Lure, true); m.MakeNoise(me.pose.head, 26, me.index); soul.mind.Live(Deed.Helped, solo.book.Now, soul.id, Chronicle.You, Places.Of(m.level, me.pose.head), 60, 30); before = Aim.Follow; careful = true; Set(Aim.Hide); clearFor = 0; Vec3 away = me.pose.head + (me.pose.head - t.at).Flat.Normalized * 6; goal = NodeNear(away);
        }
        protected override float DoorCost(int i)
        {
            DeviceNow n = S.devices[i]; DeviceDef d = m.level.devices[i]; if (n.Has(DeviceFlags.Broken)) return 0; if (d.kind == DeviceKind.Cabinet) return 0; if (d.kind == DeviceKind.GrowthNode) return n.value > 0.35f ? float.PositiveInfinity : 0; if (d.kind == DeviceKind.Pane) return float.PositiveInfinity; if (d.kind == DeviceKind.BlastDoor || n.Has(DeviceFlags.Locked) || n.Has(DeviceFlags.Jammed) || n.Has(DeviceFlags.Bolted)) return n.value > 0.6f ? 0 : float.PositiveInfinity; return n.value > 0.62f || d.kind == DeviceKind.VentCover ? 0 : 1.2f;
        }
        public override void Knocked(Vec3 push) { body.Pause(0.3f); }
    }
}
