using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>A hider nobody plays: picks a place, gets in, shuts it, keeps still, and runs when it has been found.</summary>
    public sealed class HiderBrain : Brain
    {
        enum Aim { Choose, Go, Shut, Stay, Flee, Errand }
        Aim aimNow = Aim.Choose; float aimTime, senseIn, threatSeen = -99, fleeUntil, stayFor, scare, bold, lastBolt = -99, peek; int threat = -1, goal = -1, tries, lever = -1; Vec3 threatAt; Nook place; readonly List<int> been = new List<int>(); bool sees;
        /// <summary>Where it means to hide, for the others among the hiders: nobody wants to share a cupboard.</summary>
        public Nook Place => place;
        public HiderBrain(Match m, Actor a) : base(m, a) { bold = rng.Range(0f, 1f); body.stand = 0.86f; }
        public override string Mood => aimNow + (place != null ? " " + place.name + " in " + m.level.rooms[place.room].name : "");
        float Run => 3.9f + skill * 0.25f;
        void Set(Aim a) { aimNow = a; aimTime = 0; body.reach = null; body.look = null; body.headLow = false; body.grip = false; if (a != Aim.Go && a != Aim.Shut) goal = -1; }

        protected override void Mind(float dt)
        {
            aimTime += dt; if (!me.Up) { body.speed = 0; body.Stop(); return; } if ((senseIn -= dt) <= 0) { senseIn = 0.15f; Sense(); } MindDoor(dt); if (body.stuckAt >= 0) return; body.reach = null;
            float far = threat >= 0 && now - threatSeen < 2.5f ? Vec3.Distance(threatAt, me.pose.head) : 99;
            if (aimNow == Aim.Stay || aimNow == Aim.Shut) { if (Found(far, dt)) { Bolt(); return; } } else if (aimNow != Aim.Flee && far < 9 && sees) Bolt();
            switch (aimNow)
            {
                case Aim.Choose: Choose(); break;
                case Aim.Go: if (place == null || aimTime > 45) { Set(Aim.Choose); break; } if (GoTo(goal, S.phase == MatchPhase.HeadStart ? Run : me.doing == Knack.Quiet || far > 20 ? Run * 0.62f : Run * 0.8f, 6)) Set(Aim.Shut); else if (Lost) { been.Add(place.id); Set(Aim.Choose); } break;
                case Aim.Shut: Shut(); break;
                case Aim.Stay: Stay(dt); break;
                case Aim.Flee: Flee(far); break;
                case Aim.Errand: Errand(); break;
            }
        }

        // ---- who is after me

        void Sense()
        {
            if (threat >= 0 && (!m.Actors[threat].Up || !m.Actors[threat].Infected)) threat = -1; sees = false; Vec3 eye = me.pose.head; float best = 99; if (S.phase == MatchPhase.HeadStart) return;
            foreach (Actor c in m.Actors)
            {
                if (!c.Up || !c.Infected || c.Masked) continue; float d = Vec3.Distance(c.pose.head, eye); if (d > 20) continue; float range = Mathx.Lerp(6, 18, m.place.Light(c.pose.head)); bool seen = d < range && (Vec3.Dot((c.pose.head - eye).Normalized, me.pose.headRot.Forward) > -0.2f || d < 2.5f) && W.CanSee(eye, c.pose.head);
                bool heard = !seen && c.noise > 0.25f && d < 10 * c.noise && m.place.acoustics.Distance(c.pose.head, eye, 14) < 10 * c.noise; if ((seen || heard) && d < best) { best = d; threat = c.index; threatAt = c.pose.head; threatSeen = now; sees = seen; }
            }
        }

        /// <summary>Whether it is time to run: it looks straight at me, or its hands are on my door.</summary>
        bool Found(float far, float dt)
        {
            if (threat < 0 || !sees || far > 6) { scare = Math.Max(0, scare - dt); return false; } Actor c = m.Actors[threat]; bool looks = Vec3.Dot(c.pose.headRot.Forward, (me.pose.head - c.pose.head).Normalized) > 0.88f; scare += dt * (looks ? (far < 2 ? 1.6f : far < 3.5f ? 1 : 0.4f) : far < 1.4f ? 0.6f : 0); return scare > 0.35f + bold * 0.5f;
        }
        void Bolt()
        {
            scare = 0; if (place != null) been.Add(place.id); place = null; if (aimNow != Aim.Flee) { Set(Aim.Flee); aimTime = 9; } fleeUntil = now + 3.5f; if (now - lastBolt < 4) return; lastBolt = now;
            if (me.cool1 <= 0.1f && Vec3.Distance(threatAt, me.pose.head) < 3.2f && rng.Chance(0.35f + skill * 0.25f)) { int n = body.Node; Vec3 away = (me.pose.head - threatAt).Flat.Normalized, dir = Vec3.Zero; for (int i = 0; i < 7; i++) { Vec3 t = Quat.FromYaw((i + 1) / 2 * (i % 2 == 0 ? 0.45f : -0.45f)) * away; if (!W.SphereCast(me.pose.head, me.pose.head + t * 2.6f, 0.2f, out _, ColliderFlags.Minor)) { dir = t; break; } } if (n >= 0 && dir.SqrLength > 0.1f) Do(CommandKind.Ability, 1, 0, 1, default, (dir + Vec3.Up * 0.35f).Normalized); }
        }

        void Flee(float far)
        {
            if (now > fleeUntil && far > 9) { Set(Aim.Choose); return; } if (goal < 0 || aimTime > 2.2f || body.Arrived && far < 9) { if (!m.TakeThought()) return; aimTime = 0; goal = Away(); if (goal < 0) goal = body.Node; }
            GoTo(goal, Run * 1.05f, 9); if (Lost) goal = -1; if (far > 5 && !sees && me.cool2 <= 0.1f && rng.Chance(0.02f)) Do(CommandKind.Ability, 2, 0, 1, default, Quat.FromYaw(rng.Range(-0.5f, 0.5f)) * (threatAt - me.pose.head).Flat.Normalized); if (far < 7 && me.cool3 <= 0.1f && rng.Chance(0.01f)) Do(CommandKind.Ability, 3);
        }
        /// <summary>Somewhere nearer for me than for what is after me, out of its sight.</summary>
        int Away()
        {
            PathFinder f = m.Finder; f.Flood(body.StartNode, body.legs, 24); int best = -1; float top = -99; for (int i = 0; i < 40; i++)
            {
                float a = rng.Range(0, Mathx.Tau), r = rng.Range(6f, 18f); Vec3 p = me.pose.head + new Vec3((float)Math.Cos(a) * r, 0, (float)Math.Sin(a) * r); int n = Nav.Nearest(p, 1.5f, 5, 6); if (n < 0) continue; float c = f.CostTo(n); if (float.IsInfinity(c)) continue; Vec3 q = Nav.nodes[n].position, mid = me.pose.head;
                float s = Vec3.Distance(q, threatAt) * 0.55f - c * 0.16f + (W.CanSee(q + Vec3.Up * 0.6f, threatAt) ? 0 : 2.4f) - (Vec3.Dot((q - mid).Flat.Normalized, (threatAt - mid).Flat.Normalized) > 0.3f ? 3.5f : 0); if (s > top) { top = s; best = n; }
            }
            return best;
        }

        // ---- a place of my own

        void Choose()
        {
            body.speed = 0; if (!m.TakeThought()) return; bool early = S.phase == MatchPhase.HeadStart; float reach = early ? Math.Max(8, (S.phaseTime - 4) * Run * 0.8f) : 34; reach = Math.Min(reach, 95); PathFinder f = m.Finder; f.Flood(body.StartNode, body.legs, reach); Nook best = null; int node = -1; float top = -1e9f;
            foreach (Nook n in m.level.nooks)
            {
                if (been.Contains(n.id) && tries < 3 || Taken(n)) continue; int k = Within(n); if (k < 0) continue; float c = f.CostTo(k); if (c > reach) continue; float s = rng.Range(0f, 5.5f) + n.hard * (1 + skill) - c * (early ? 0.02f : 0.12f); if (early) s += Math.Min(5, Vec3.Distance(n.position, m.level.Spots(SpotKind.Alpha)[0].position) * 0.09f); else if (threat >= 0) s += Math.Min(5, Vec3.Distance(n.position, threatAt) * 0.25f);
                foreach (Actor o in m.Actors) if (o != me && o.InPlay && o.Survivor && Vec3.Distance(o.pose.head, n.position) < 6) s -= 2; if (s > top) { top = s; best = n; node = k; }
            }
            tries++; if (best == null) { been.Clear(); goal = Away(); if (goal >= 0) { place = null; Set(Aim.Flee); } return; } place = best; tries = 0; Set(Aim.Go); goal = node; if (!early && me.cool0 <= 0.1f) Do(CommandKind.Ability, 0);
        }
        bool Taken(Nook n) { foreach (Actor o in m.Actors) if (o != me && o.InPlay && o.Survivor && (Vec3.Distance(o.pose.head, n.position) < 0.9f || m.BrainOf(o.index) is HiderBrain h && h.place == n)) return true; return false; }
        /// <summary>The spot on the ground from which the head is where it ought to be.</summary>
        int Within(Nook n) { int k = m.NookNode(n); return k >= 0 && Nav.nodes[k].headroom >= body.legs.height && Nav.nodes[k].clear >= body.legs.radius - 0.01f ? k : -1; }

        void Shut()
        {
            body.speed = 0; body.headLow = place.kind != NookKind.Above; if (place.device < 0) { Settle(); return; } DeviceNow n = S.devices[place.device]; if (n.Has(DeviceFlags.Broken) || n.Has(DeviceFlags.Locked) || n.value < 0.06f || aimTime > 4) { Do(CommandKind.Ungrip, place.device); Settle(); return; }
            Vec3 d = m.DevicePlace(place.device), h = m.level.devices[place.device].half; Vec3 at = new Vec3(Mathx.Clamp(me.pose.head.x, d.x - h.x, d.x + h.x), Mathx.Clamp(me.pose.head.y, d.y - h.y, d.y + h.y), Mathx.Clamp(me.pose.head.z, d.z - h.z, d.z + h.z)); body.look = at; body.reach = at; body.grip = true; if (aimTime > 0.45f) Do(CommandKind.Turn, place.device, 0);
        }
        void Settle() { Set(Aim.Stay); stayFor = rng.Range(55f, 130f) + (place != null ? place.hard * 35 : 0) - bold * 35; }
        void Stay(float dt)
        {
            body.speed = 0; if (place == null) { Set(Aim.Choose); return; } body.headLow = place.kind != NookKind.Above && place.kind != NookKind.Secret; body.look = place.from + new Vec3((float)Math.Sin(now * 0.31f + me.index) * 0.6f, 0, 0); float far = threat >= 0 && now - threatSeen < 4 ? Vec3.Distance(threatAt, me.pose.head) : 99; if (S.phase != MatchPhase.Hunt) return;
            if (far < 5) { stayFor = Math.Max(stayFor, aimTime + 14); if (me.cool3 <= 0.1f && far < 3.5f && place.device < 0 && rng.Chance(0.02f)) Do(CommandKind.Ability, 3); } else if (far < 12 && me.cool2 <= 0.1f && !sees && rng.Chance(0.004f + bold * 0.006f)) Do(CommandKind.Ability, 2, 0, 1, default, Quat.FromYaw(rng.Range(0, Mathx.Tau)) * new Vec3(0, 0.1f, 1));
            if (aimTime > stayFor && far > 14) { been.Add(place.id); if (been.Count > 6) been.RemoveAt(0); place = null; if (rng.Chance(0.3f) && Lever()) Set(Aim.Errand); else Set(Aim.Choose); }
        }

        /// <summary>Something that helps everybody: the lights, or the sealed doors.</summary>
        bool Lever() { lever = m.Dev(rng.Chance(0.5f) ? "hs_lights" : "hs_route"); if (lever < 0 || S.devices[lever].Has(DeviceFlags.Done)) return false; if (!m.TakeThought()) return false; m.Finder.Flood(body.StartNode, body.legs, 45); DeviceDef d = m.level.devices[lever]; int n = NodeFor(d.position, d.Facing); return m.Finder.CostTo(n) < 45; }
        void Errand()
        {
            DeviceDef d = m.level.devices[lever]; if (goal < 0) goal = NodeFor(d.position, d.Facing); if (aimTime > 30 || Lost || S.devices[lever].Has(DeviceFlags.Done)) { Set(Aim.Choose); return; } if (!GoTo(goal, Run * 0.75f, 6)) { peek = aimTime; return; }
            body.speed = 0; body.look = d.position; body.reach = d.position; body.grip = true; if (aimTime - peek > 0.4f) Do(CommandKind.Turn, lever, 1); if (aimTime - peek > 2 || S.devices[lever].Has(DeviceFlags.Used)) { Do(CommandKind.Ungrip, lever); Set(Aim.Choose); }
        }

        protected override float DoorCost(int i) { DeviceNow n = S.devices[i]; DeviceDef d = m.level.devices[i]; if (n.Has(DeviceFlags.Broken)) return 0; if (d.name == "shutter_alpha" || n.Has(DeviceFlags.Locked) || n.Has(DeviceFlags.Bolted) || n.Has(DeviceFlags.Jammed)) return n.value > 0.62f ? 0 : float.PositiveInfinity; if (d.kind == DeviceKind.VentCover) return 3; if (d.kind == DeviceKind.Pane) return 30; return n.value > 0.62f ? 0 : 1.5f; }
        protected override void Force(int d, Vec3 at) { DeviceKind k = m.level.devices[d].kind; if (k == DeviceKind.VentCover || k == DeviceKind.Pane) { base.Force(d, at); return; } body.grip = true; Do(CommandKind.Turn, d, 1); if (S.devices[d].value > 0.95f) Do(CommandKind.Ungrip, d); }
    }

    public sealed partial class Match
    {
        int[] nookNodes; public Brain BrainOf(int actor) => actor >= 0 && actor < brains.Length ? brains[actor] : null;
        /// <summary>The spot on the ground that belongs to a hiding place, or -1 if there is none a body could reach.</summary>
        public int NookNode(Nook n)
        {
            if (nookNodes == null) { nookNodes = new int[level.nooks.Count]; for (int i = 0; i < nookNodes.Length; i++) { Vec3 p = level.nooks[i].position; int best = -1; float near = 0.75f; Nav.Around(p, 0.8f, 0.6f, 1.6f, Scratch); foreach (int k in Scratch) { Vec3 q = Nav.nodes[k].position; if (q.y > p.y || q.y < p.y - 1.45f) continue; float d = Vec3.FlatDistance(q, p) + Math.Max(0, p.y - q.y - 0.75f) * 0.2f; if (d < near && !W.Raycast(p, q + Vec3.Up * 0.3f, out _, ColliderFlags.Moving | ColliderFlags.Minor)) { near = d; best = k; } } nookNodes[i] = best; } } return nookNodes[n.id];
        }
        NavGraph Nav => place.nav;
    }
}
