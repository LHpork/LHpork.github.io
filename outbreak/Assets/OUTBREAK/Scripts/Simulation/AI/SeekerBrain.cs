using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// A seeker nobody plays. It does not know where anybody is. It goes from one place to hide to the next, remembers where it has looked, goes after
    /// what it hears and what has been moved, and runs after what it sees.
    /// </summary>
    public sealed class SeekerBrain : Brain
    {
        enum Aim { Wait, Next, Go, Check, Follow, Chase, Look }
        Aim aimNow = Aim.Wait; float aimTime, senseIn, heardUpTo, react, lookFor, blowIn; int target = -1, goal = -1; float targetSeen = -99; Vec3 targetAt, lead; float leadTime = -99, leadSure; Nook check; bool visible, opened; readonly float[] sure = new float[MatchState.Players]; readonly Dictionary<int, float> opens = new Dictionary<int, float>();
        public SeekerBrain(Match m, Actor a) : base(m, a) { body.legs.radius = 0.2f; body.legs.height = 0.7f; body.stand = a.creature == Creature.Brute ? 0.95f : 0.8f; body.size = 1; heardUpTo = now; react = rng.Range(0.2f, 1.2f); }
        public override string Mood => aimNow + (target >= 0 ? " " + m.Actors[target].name : check != null ? " " + check.name : "");
        /// <summary>Where it is going to look, so that two seekers do not open the same cupboard.</summary>
        public Nook Checks => aimNow == Aim.Go || aimNow == Aim.Check ? check : null;
        float Fast => (4.05f + skill * 0.2f) * (m.Nightmare ? 1.03f : 1);
        void Set(Aim a) { aimNow = a; aimTime = 0; goal = -1; body.reach = null; body.look = null; body.headLow = false; opened = false; }

        protected override void Mind(float dt)
        {
            aimTime += dt; blowIn -= dt; if (!me.Up) { body.speed = 0; body.Stop(); return; } if (S.phase == MatchPhase.HeadStart && !me.Masked) { body.speed = 0; body.look = me.pose.head + Vec3.FromYaw((float)Math.Sin(now * 0.8f) * 1.2f + body.yaw); return; } if (aimNow == Aim.Wait) { if (aimTime < react) return; Set(Aim.Next); }
            if ((senseIn -= dt) <= 0) { See(0.1f - senseIn); senseIn = 0.1f; } Hear(); MindDoor(dt); if (body.stuckAt >= 0) return; body.reach = null; if (target >= 0 && aimNow != Aim.Chase && S.phase != MatchPhase.HeadStart) Set(Aim.Chase);
            switch (aimNow) { case Aim.Next: Next(); break; case Aim.Go: Go(); break; case Aim.Check: Check(); break; case Aim.Follow: Follow(); break; case Aim.Chase: Chase(dt); break; case Aim.Look: LookRound(); break; }
        }

        // ---- eyes and ears

        void See(float dt)
        {
            visible = false; Vec3 eye = me.pose.head, f = me.pose.headRot.Forward; int best = -1; float near = 99;
            foreach (Actor v in m.Actors)
            {
                if (!v.used || v.index >= sure.Length) continue; if (!v.Up || !v.Survivor) { sure[v.index] = 0; if (target == v.index) target = -1; continue; } Vec3 h = v.pose.head; float d = Vec3.Distance(h, eye); float light = m.place.Light(h), range = Mathx.Lerp(5, 19, light) * (1 - v.hidden); if (v.index == target) range = Math.Max(range, 10); bool see = d < range && (Vec3.Dot((h - eye).Normalized, f) > (d < 1.6f ? 0.1f : 0.45f)) && W.CanSee(eye, h) && !m.Covered(eye, h);
                if (see) { float speed = v.pose.velocity.Length, k = (speed > 1.2f ? 3.2f : speed > 0.4f ? 1.8f : 0.9f) * Mathx.Lerp(1.7f, 0.45f, d / range) * (0.7f + skill * 0.25f) * (1 - v.hidden * 0.6f); sure[v.index] = Math.Min(1.2f, sure[v.index] + dt * k); } else sure[v.index] = Math.Max(0, sure[v.index] - dt * 0.25f);
                if (sure[v.index] >= 0.8f && see && d < near) { near = d; best = v.index; }
            }
            if (best >= 0 && (target < 0 || best == target || near < Vec3.Distance(m.Actors[target].pose.head, eye) * 0.6f)) { target = best; } if (target >= 0 && sure[target] > 0.4f) { Vec3 h = m.Actors[target].pose.head; if (Vec3.Distance(eye, h) < 14 && W.CanSee(eye, h) && !m.Covered(eye, h)) { visible = true; targetSeen = now; targetAt = h; } }
        }
        void Hear()
        {
            float from = heardUpTo, ear = (0.75f + skill * 0.15f) * (me.doing == Knack.Hearing ? 1.8f : 1); heardUpTo = now; foreach (Noise n in m.noises)
            {
                if (n.time <= from - 1e-4f || n.actor >= 0 && m.Actors[n.actor].Infected || n.actor < 0 && !n.lure) continue; float r = n.radius * ear; if (r < 1.5f || Vec3.Distance(n.position, me.pose.head) > r) continue; float d = m.place.acoustics.Distance(n.position, me.pose.head, r); if (d > r) continue; float trust = 1 - d / (r + 0.01f), blur = d * 0.12f; if (trust < leadSure - (now - leadTime) * 0.12f) continue; lead = n.position + new Vec3(rng.Range(-blur, blur), 0, rng.Range(-blur, blur)); leadTime = now; leadSure = trust; if (aimNow != Aim.Chase && aimNow != Aim.Follow && S.phase == MatchPhase.Hunt) Set(Aim.Follow); else if (aimNow == Aim.Follow) goal = -1;
            }
        }
        public override void Heard(Actor who, Vec3 at) { lead = at; leadTime = now; leadSure = 1; if (aimNow != Aim.Chase && S.phase == MatchPhase.Hunt) Set(Aim.Follow); }

        // ---- from one place to the next

        void Next()
        {
            body.speed = 0; if (!m.TakeThought()) return; m.Finder.Flood(body.StartNode, body.legs, 55); Nook best = null; float top = -1e9f; int node = -1; bool trail = now - leadTime < 25;
            foreach (Nook n in m.level.nooks)
            {
                int k = Stand(n); if (k < 0) continue; float c = m.Finder.CostTo(k); if (c > 55) continue; float ago = Math.Min(150, now - m.LookedAt(n.id)); float s = ago * 0.05f - c * 0.22f - n.hard * 1.3f + rng.Range(0f, 2.6f); if (trail) s += Math.Max(0, 9 - Vec3.Distance(n.position, lead)) * 1.1f; if (n.device >= 0 && now - m.StirredAt(n.device) < 60 && SeesPoint(n.from, 12)) s += 1.5f;
                foreach (Actor o in m.Actors) if (o != me && o.Up && o.Infected) { if (m.BrainOf(o.index) is SeekerBrain b && b.Checks == n) s -= 9; s -= Math.Max(0, 6 - Vec3.Distance(o.pose.head, n.position)) * 0.5f; } if (s > top) { top = s; best = n; node = k; }
            }
            if (best == null) { Set(Aim.Look); lookFor = 1; return; } check = best; Set(Aim.Go); goal = node; if (me.cool2 <= 0.1f && rng.Chance(0.35f)) Do(CommandKind.Ability, 2);
        }
        /// <summary>From where one looks into it.</summary>
        int Stand(Nook n) { int k = m.NookFrom(n); return k; }

        void Go() { if (check == null || aimTime > 30 || Lost) { if (check != null) m.Look(check.id); Set(Aim.Next); return; } bool there = GoTo(goal, Fast * 0.78f, 5); if (Vec3.Distance(check.position, me.pose.head) < 5) body.look = check.position; if (there) { Vec3 p = check.position; Set(Aim.Check); lookFor = 0.55f + (2 - skill) * 0.35f + rng.Range(0f, 0.4f); if (me.cool1 <= 0.1f && m.Actors.Length > 0 && rng.Chance(0.3f)) Do(CommandKind.Ability, 1); } }
        void Check()
        {
            body.speed = 0; if (check == null) { Set(Aim.Next); return; } body.look = check.position; body.headLow = check.position.y < body.feet.y + 0.75f; int d = check.device;
            if (d >= 0) { DeviceNow n = S.devices[d]; if (!n.Has(DeviceFlags.Broken) && !n.Has(DeviceFlags.Locked) && n.value < 0.6f && aimTime < 3) { Vec3 p = m.DevicePlace(d), h = m.level.devices[d].half; Vec3 at = new Vec3(Mathx.Clamp(me.pose.head.x, p.x - h.x, p.x + h.x), Mathx.Clamp(me.pose.head.y, p.y - h.y, p.y + h.y), Mathx.Clamp(me.pose.head.z, p.z - h.z, p.z + h.z)); body.reach = at; body.grip = false; if (aimTime > 0.35f && blowIn <= 0) { blowIn = 0.4f; Do(CommandKind.Hit, d, 5, body.reachHand, at); } return; } if (!opened) { opened = true; aimTime = 0; } }
            // from where it stands it can not see all of it: closer, then
            if (aimTime > lookFor * 0.6f && !SeesPoint(check.position, 4) && !opens.ContainsKey(check.id)) { opens[check.id] = now; int k = m.NookNode(check); if (k >= 0 && rng.Chance(0.75f - check.hard * 0.2f)) { goal = k; body.speed = Fast * 0.6f; Nook c = check; Set(Aim.Go); check = c; goal = k; return; } }
            if (aimTime > lookFor) { m.Look(check.id); opens.Remove(check.id); if (Vec3.Distance(check.position, lead) < 3) leadTime = -99; Set(Aim.Next); }
        }
        void Follow()
        {
            if (goal < 0) goal = NodeNear(lead); body.look = Vec3.Distance(lead, me.pose.head) < 7 ? lead : (Vec3?)null; if (GoTo(goal, Fast * 0.92f, 3) || Lost || aimTime > 14) { lookFor = 1.1f; leadSure *= 0.3f; if (me.cool1 <= 0.1f) Do(CommandKind.Ability, 1); Set(Aim.Look); }
        }
        void LookRound() { body.speed = 0; body.look = me.pose.head + Vec3.FromYaw(body.yaw + (float)Math.Sin(aimTime * 3.4f) * 1.9f) * 3; if (aimTime > lookFor) Set(Aim.Next); }

        // ---- after somebody

        void Chase(float dt)
        {
            if (target < 0 || !m.Actors[target].Up || !m.Actors[target].Survivor) { target = -1; Set(Aim.Next); return; } Actor v = m.Actors[target]; if (now - targetSeen > 1.8f) { lead = targetAt + v.pose.velocity.Flat.ClampLength(1) * 0; leadTime = now; leadSure = 0.9f; target = -1; Set(Aim.Follow); return; }
            Vec3 at = visible ? v.pose.Chest : targetAt; float d = Vec3.Distance(at, me.pose.Chest); body.look = at; if (goal < 0 || aimTime > 0.3f) { aimTime = 0; goal = NodeNear(visible ? v.pose.head : targetAt); } bool there = GoTo(goal, Fast, 0.4f);
            if (visible && me.cool0 <= 0.1f && d > 2.6f && d < 6.5f && rng.Chance(dt * (0.7f + skill * 0.4f)) && Math.Abs(at.y - me.pose.Chest.y) < 1 && !W.SphereCast(me.pose.head, at, 0.22f, out _, ColliderFlags.Minor)) { Vec3 dir = (at - me.pose.head).Flat.Normalized + Vec3.Up * 0.22f; Do(CommandKind.Ability, 0, 0, 1, default, dir.Normalized); }
            if (d < 1.45f) { body.reach = Vec3.Lerp(v.pose.Chest, v.pose.head, 0.4f); body.reachHand = Vec3.Dot(v.pose.head - me.pose.head, Vec3.FromYaw(body.yaw + 1.57f)) > 0 ? 1 : 0; if (d < 0.75f) body.speed = Math.Min(body.speed, 1.2f); if (blowIn <= 0) { float r = Match.ToBody(me.pose.Hand(body.reachHand), v.pose); if (r < 0.3f) { blowIn = 0.18f + (2 - skill) * 0.09f; Do(CommandKind.Strike, target, 0, body.reachHand); } } } else if (there && !visible) targetSeen = Math.Min(targetSeen, now - 1.5f);
        }

        protected override float DoorCost(int i) { DeviceNow n = S.devices[i]; DeviceDef d = m.level.devices[i]; if (n.Has(DeviceFlags.Broken)) return 0; if (n.Has(DeviceFlags.Locked) || n.Has(DeviceFlags.Bolted) || n.Has(DeviceFlags.Jammed) || d.name == "shutter_alpha") return n.value > 0.62f ? 0 : float.PositiveInfinity; return n.value > 0.62f ? 0 : d.kind == DeviceKind.Pane ? 3 : 1.2f; }
    }

    public sealed partial class Match
    {
        float[] searched; int[] nookFrom;
        /// <summary>When a seeker last looked into this place. The bots among them tell each other.</summary>
        public float LookedAt(int nook) => searched == null ? -150 : searched[nook];
        public void Look(int nook) { if (searched == null) { searched = new float[level.nooks.Count]; for (int i = 0; i < searched.Length; i++) searched[i] = -150; } searched[nook] = time; }
        public int NookFrom(Nook n) { if (nookFrom == null) { nookFrom = new int[level.nooks.Count]; for (int i = 0; i < nookFrom.Length; i++) nookFrom[i] = Nav.Nearest(level.nooks[i].from, 0.9f, 0.6f, 1.6f); } return nookFrom[n.id]; }
    }
}
