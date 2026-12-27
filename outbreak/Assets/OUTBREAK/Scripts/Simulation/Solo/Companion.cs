using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// Somebody who comes along. Keeps a few steps behind, gets out of the way, ducks when it gets dangerous, looks at what makes a noise, and can be
    /// asked to work something. Never has to be fetched: whoever falls too far behind catches up while nobody looks.
    /// </summary>
    public sealed class Companion : Brain
    {
        public enum Aim : byte { Follow, Stay, Go, Hold, Hide }
        public Aim Now { get; private set; } = Aim.Stay; public Actor Body => me; readonly Solo solo; Aim before; Vec3 to, facing; float speed, aimFor, lookIn, stuck, aside, clearFor, turn; int goal = -1, device = -1; Action then; Vec3? look, pointed; float pointFor; bool said;
        /// <summary>Whether creatures go after this one too; whether it hides by itself.</summary>
        public bool exposed, careful = true; /// <summary>Called when it ducks (true) and when it gets up again.</summary>
        public Action<bool> ducked; public override string Mood => Now + (device >= 0 ? " " + m.level.devices[device].name : "");

        public Companion(Match m, Actor a, Solo solo) : base(m, a) { this.solo = solo; body.stand = 0.92f; skill = 1; }
        void Set(Aim a) { Now = a; aimFor = 0; goal = -1; body.reach = null; body.grip = false; stuck = 0; }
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
                case Aim.Stay: body.speed = 0; Aside(p, far, dt); break;
                case Aim.Go: if (goal < 0) goal = NodeNear(to); if (GoTo(goal, speed, 2.5f)) { Action f = then; then = null; Set(Aim.Stay); f?.Invoke(); } else Catch(dt, to); break;
                case Aim.Hold:
                    if (goal < 0) goal = NodeFor(to, facing); if (!GoTo(goal, speed, 2.5f) && Vec3.Distance(me.pose.head, to) > 1.2f) { Catch(dt, to); break; } body.speed = 0; body.look = to; body.reachHand = 1; DeviceDef d = m.level.devices[device]; DeviceNow n = S.devices[device];
                    if (d.kind == DeviceKind.Crank || d.kind == DeviceKind.Valve) { turn += dt * 6; body.reach = to + new Vec3((float)Math.Cos(turn) * 0.16f, (float)Math.Sin(turn) * 0.16f, 0); } else body.reach = to; body.grip = true; if (n.Has(DeviceFlags.Done)) break; Near(() => Do(d.kind == DeviceKind.HoldPad || d.kind == DeviceKind.Button ? CommandKind.Grip : CommandKind.Turn, device, Math.Min(1, n.value + 0.5f))); break;
                default:
                    if (far > 3.4f) { body.speed = 0; if (goal < 0 || aimFor > 0.7f) { aimFor = 0; goal = Behind(p); } GoTo(goal, far > 8 ? 4.4f : far > 5 ? 3.3f : 2.1f, 1.2f); Catch(dt, p.pose.head); } else { if (body.Moving && far < 2.2f) body.Stop(); body.speed = 0; stuck = 0; Aside(p, far, dt); } break;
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
            bool bad = false; foreach (HunterBrain h in solo.Hunters) if (!h.passive) { float d = Vec3.Distance(h.Body.pose.head, me.pose.head); if (d < 5 || d < 13 && W.CanSee(h.Body.pose.head, me.pose.head)) { bad = true; body.look = h.Body.pose.head; } } if (solo.director.Dread >= Dread.Threat && solo.director.Dread <= Dread.Chase && Vec3.Distance(solo.me.pose.head, me.pose.head) < 16) bad = true;
            clearFor = bad ? 0 : clearFor + dt; if (!bad || !careful || Now == Aim.Hide || Now == Aim.Hold || Now == Aim.Go) return; before = Now; Set(Aim.Hide); float near = 9; foreach (Spot s in m.level.spots) if (s.kind == SpotKind.Hide) { float d = Vec3.Distance(s.position, me.pose.head); if (d < near) { near = d; goal = NodeNear(s.position); } } if (!said) { said = true; ducked?.Invoke(true); }
        }
        /// <summary>Eyes: to what makes a noise, to whoever speaks or stands near, and now and then to nothing at all.</summary>
        void Look(float dt)
        {
            foreach (Noise n in m.noises) if (n.actor != me.index && n.radius > 9 && m.time - n.time < 0.1f && Vec3.Distance(n.position, me.pose.head) < n.radius) { look = n.position; lookIn = 1.8f; } if ((lookIn -= dt) <= 0) { lookIn = rng.Range(1.2f, 4.5f); float d = Vec3.Distance(solo.me.pose.head, me.pose.head); look = d < 5 && rng.Chance(0.55f) ? solo.me.pose.head : body.Moving ? (Vec3?)null : me.pose.head + Vec3.FromYaw(me.pose.headRot.Yaw + rng.Range(-1.1f, 1.1f)) * 4 + Vec3.Up * rng.Range(-0.6f, 0.5f); } body.look = look;
        }
        protected override float DoorCost(int i)
        {
            DeviceNow n = S.devices[i]; DeviceDef d = m.level.devices[i]; if (n.Has(DeviceFlags.Broken)) return 0; if (d.kind == DeviceKind.Cabinet) return 0; if (d.kind == DeviceKind.GrowthNode) return n.value > 0.35f ? float.PositiveInfinity : 0; if (d.kind == DeviceKind.Pane) return float.PositiveInfinity; if (d.kind == DeviceKind.BlastDoor || n.Has(DeviceFlags.Locked) || n.Has(DeviceFlags.Jammed) || n.Has(DeviceFlags.Bolted)) return n.value > 0.6f ? 0 : float.PositiveInfinity; return n.value > 0.62f || d.kind == DeviceKind.VentCover ? 0 : 1.2f;
        }
        public override void Knocked(Vec3 push) { body.Pause(0.3f); }
    }
}
