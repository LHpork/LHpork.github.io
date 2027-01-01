using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>A survivor nobody plays: works, helps, uses what it finds, and runs when it has to.</summary>
    public sealed class SurvivorBrain : Brain
    {
        enum Aim { Work, Flee, Rescue, Hide, Leave }
        Aim aimNow = Aim.Work; float aimTime, fear, senseIn, fleeUntil, useAt = -9, turnValue, stuck, idleUntil, shun; int threat = -1; Vec3 threatAt; float threatSeen = -99; int goal = -1, hideAt = -1; Job job; bool working; Vec3 lastAt; float still; readonly Dictionary<long, float> refused = new Dictionary<long, float>();
        public SurvivorBrain(Match m, Actor a) : base(m, a) { idleUntil = m.time + rng.Range(0.5f, 4); }
        public override string Mood => aimNow + (working ? ":" + job.kind + " " + job.text : ""); public bool Working(long key) => working && job.Key == key; public int Task => working ? job.task : -1;
        float Run => 3.95f + skill * 0.25f;
        void Set(Aim a) { if (aimNow == a) return; aimNow = a; aimTime = 0; goal = -1; body.reach = null; body.look = null; working = false; }

        protected override void Mind(float dt)
        {
            aimTime += dt; if (me.life == Life.Turning) { body.speed = 0; body.Stop(); return; } if (me.life == Life.Downed) { body.speed = 0.25f; body.legs.canHop = false; body.Stop(); return; } body.legs.canHop = true;
            if ((senseIn -= dt) <= 0) { senseIn = 0.2f; Sense(); } fear = Mathx.MoveTowards(fear, threat >= 0 && now - threatSeen < 1.5f ? 1 : 0, dt * 0.35f); body.headLow = false; MindDoor(dt); if (body.stuckAt >= 0) return; body.reach = null; Item0(); if (Armed_) Holster();
            still = Vec3.Distance(lastAt, me.pose.head) < 0.4f ? still + dt : 0; if (still == 0) lastAt = me.pose.head;
            float near = threat >= 0 && now - threatSeen < 2.5f ? Vec3.Distance(threatAt, me.pose.head) : 99;
            if (near < 8.5f && !(S.doorsOpen && ExitClose(near))) { Set(Aim.Flee); fleeUntil = now + 3.2f; } if (aimNow == Aim.Flee) { Flee(near); if (now > fleeUntil && near > 12) Set(rng.Chance(0.3f) ? Aim.Hide : Aim.Work); return; }
            if (S.doorsOpen || S.called && S.callTimer < 14) Set(Aim.Leave); if (aimNow == Aim.Leave) { Leave(); return; }
            if (aimNow == Aim.Hide) { Hide(); return; }
            Actor mate = Mate(); if (mate != null) { Set(Aim.Rescue); Help(mate); return; } if (aimNow == Aim.Rescue) Set(Aim.Work);
            if (Tend()) return; if (now < idleUntil) { body.speed = 0; return; } Work(dt);
        }

        bool ExitClose(float near) { Vec3 e = m.level.extractions[S.extraction].inside.Center; return Vec3.Distance(e, me.pose.head) < 12; }

        void Sense()
        {
            threat = threat >= 0 && (!m.Actors[threat].Up || !m.Actors[threat].Infected) ? -1 : threat; float best = 99; if (threat >= 0) best = Vec3.Distance(threatAt, me.pose.head) + (now - threatSeen) * 3; Vec3 eye = me.pose.head;
            foreach (Actor c in m.Actors)
            {
                if (!c.Up || !c.Infected || S.phase == MatchPhase.HeadStart) continue; float d = Vec3.Distance(c.pose.head, eye); if (d > 22) continue; float light = m.place.Light(c.pose.head); float range = Mathx.Lerp(6, 20, light) * (1 - c.hidden * 0.8f); bool seen = d < range && (Vec3.Dot((c.pose.head - eye).Normalized, me.pose.headRot.Forward) > -0.25f || d < 3) && W.CanSee(eye, c.pose.head);
                if (!seen && c.noise > 0.25f && d < 13 * c.noise) seen = m.place.acoustics.Distance(c.pose.head, eye, 16) < 13 * c.noise; if (seen && d < best) { best = d; threat = c.index; threatAt = c.pose.head; threatSeen = now; }
            }
        }

        void Flee(float near)
        {
            working = false; body.look = null; if (goal < 0 || aimTime > 2.4f || body.Arrived && near < 10) { if (!m.TakeThought()) return; aimTime = 0; goal = Away(); if (goal < 0) goal = body.Node; } GoTo(goal, Run * (1.04f + skill * 0.02f), 9); if (Lost) goal = -1; if (Fend(near)) return; if (near > 7.5f || now < useAt + 2) return;
            for (int h = 0; h < 2; h++)
            {
                int i = me.Item(h); if (i < 0) continue; Item it = S.items[i]; if (it.active) { if (it.kind == ItemKind.Distraction || it.kind == ItemKind.Decoy) Throw(h, threatAt); continue; } bool sees = SeesPoint(threatAt, 9);
                if (it.kind == ItemKind.Distraction && sees && near > 2.8f || it.kind == ItemKind.Flare && near < 5 || it.kind == ItemKind.Decoy && !sees) { Do(CommandKind.Use, -1, 1, h); useAt = now - 1.6f; if (it.kind == ItemKind.Flare) useAt = now; return; }
                if ((it.kind == ItemKind.Wrench || it.kind == ItemKind.Bottle || it.kind == ItemKind.Mug) && sees && near < 6) { Throw(h, threatAt); useAt = now; return; }
            }
        }
        void Throw(int hand, Vec3 at) { Vec3 d = at - me.pose.Hand(hand); float t = d.Length / 9; d = d / Math.Max(0.1f, t); d.y += 4.9f * t; Do(CommandKind.Throw, -1, 0, hand, default, d.ClampLength(11)); }

        /// <summary>A place that is nearer for me than for what is after me, out of its sight, and not a dead end.</summary>
        int Away()
        {
            PathFinder f = m.Finder; f.Flood(body.StartNode, body.legs, 26); int best = -1; float top = -99; for (int i = 0; i < 46; i++)
            {
                float a = rng.Range(0, Mathx.Tau), r = rng.Range(6f, 19f); Vec3 p = me.pose.head + new Vec3((float)Math.Cos(a) * r, 0, (float)Math.Sin(a) * r); int n = Nav.Nearest(p, 1.5f, 3, 6); if (n < 0) continue; float c = f.CostTo(n); if (float.IsInfinity(c)) continue; Vec3 q = Nav.nodes[n].position; float far = Vec3.Distance(q, threatAt);
                Vec3 mid = me.pose.head; float s = far * 0.55f - c * 0.16f + (W.CanSee(q + Vec3.Up * 0.6f, threatAt) ? 0 : 2.2f) - (Vec3.Dot((q - mid).Flat.Normalized, (threatAt - mid).Flat.Normalized) > 0.3f ? 3.5f : 0) - Nav.nodes[n].mains * 0.6f; if (s > top) { top = s; best = n; }
            }
            return best;
        }

        void Hide()
        {
            if (hideAt < 0 || goal < 0) { float d = 16; hideAt = -1; foreach (Spot s in m.level.spots) if (s.kind == SpotKind.Hide && Vec3.Distance(s.position, me.pose.head) < d && Vec3.Distance(s.position, threatAt) > 5) { bool taken = false; foreach (Actor o in m.Actors) if (o != me && o.InPlay && Vec3.Distance(o.pose.head, s.position) < 1.2f) taken = true; if (taken) continue; d = Vec3.Distance(s.position, me.pose.head); goal = NodeNear(s.position); hideAt = 1; } if (goal < 0) { Set(Aim.Work); return; } }
            if (GoTo(goal, aimTime < 5 ? Run * 0.8f : 1.4f, 5) || Lost) { body.speed = 0; body.headLow = true; if (aimTime > 8 + me.index % 4) { hideAt = -1; Set(Aim.Work); } }
        }

        Actor Mate()
        {
            Actor best = null; float cost = 34; foreach (Actor v in m.Actors) { if (v.life != Life.Downed) continue; float d = Vec3.Distance(v.pose.head, me.pose.head); bool other = false, danger = false; foreach (Actor o in m.Actors) { if (o == me || !o.Up) continue; if (o.Survivor && Vec3.Distance(o.pose.head, v.pose.head) < d - 1) other = true; if (o.Infected && Vec3.Distance(o.pose.head, v.pose.head) < 6 && (now - threatSeen < 4 || Vec3.Distance(o.pose.head, me.pose.head) < 12)) danger = true; } if (other && d > 3 || danger || d / 3.6f > v.timer) continue; if (d < cost) { cost = d; best = v; } } return best;
        }
        void Help(Actor v)
        {
            body.look = v.pose.head; if (Vec3.Distance(v.pose.Chest, me.pose.Chest) > 1.35f) { GoTo(NodeNear(v.pose.head), Run, 1.5f); return; } body.speed = 0; body.Stop(); int s = m.Carries(me, ItemKind.Stabiliser); body.reach = v.pose.Chest; body.grip = true;
            if (s >= 0) { int h = me.item0 == s ? 0 : 1; if (now - useAt > 3) { Do(CommandKind.Use, v.index, 0, h); useAt = now; } else if (now - useAt > m.balance.stabiliserTime) { Do(CommandKind.Use, v.index, 1, h); useAt = -9; } } Do(CommandKind.Rescue, v.index, 2);
        }

        /// <summary>Looks after itself.</summary>
        bool Tend()
        {
            int kit = m.Carries(me, ItemKind.Medkit); if (kit >= 0 && me.health < 60 && now - threatSeen > 5) { int h = me.item0 == kit ? 0 : 1; body.speed = 0; body.Stop(); body.headLow = true; if (now - useAt > 4) { Do(CommandKind.Use, me.index, 0, h); useAt = now; } else if (now - useAt > m.balance.bandageTime) { Do(CommandKind.Use, me.index, 1, h); useAt = -9; } return true; }
            int st = m.Carries(me, ItemKind.Stabiliser); if (st >= 0 && me.infection > 0.62f) { int h = me.item0 == st ? 0 : 1; if (now - useAt > 3) { Do(CommandKind.Use, me.index, 0, h); useAt = now; } else if (now - useAt > m.balance.stabiliserTime) { Do(CommandKind.Use, me.index, 1, h); useAt = -9; } } return false;
        }

        // ---- arms: one weapon each, so that there is something left for the others

        bool Armed_ => S.mode < GameMode.Story; float armIn;
        int Arm_() { for (int h = 0; h < 2; h++) if (me.Item(h) >= 0 && Weapon.Is(S.items[me.Item(h)].kind)) return h; return -1; }
        bool Wants(ItemKind k)
        {
            if (Weapon.Is(k)) return Arm_() < 0 && me.hip[0].kind == ItemKind.None && me.hip[1].kind == ItemKind.None; if (!Weapon.IsAmmo(k)) return false; Ammo a = Weapon.AmmoOf(k); if (me.ammo[(int)a] >= Weapon.Most(a)) return false; foreach (var h in me.hip) if (Weapon.Of(h.kind)?.Takes(a) == true) return true; int i = Arm_(); return i >= 0 && Weapon.Of(S.items[me.Item(i)].kind).Takes(a);
        }
        /// <summary>When it is quiet: loads what is empty, and puts it away.</summary>
        void Holster()
        {
            if (now < armIn) return; for (int h = 0; h < 2; h++) if (me.Item(h) >= 0 && Weapon.IsAmmo(S.items[me.Item(h)].kind) && S.items[me.Item(h)].mode == 0) { Do(CommandKind.Stow, -1, 0, h); if (me.Item(h) >= 0) Do(CommandKind.Drop, -1, 0, h); armIn = now + 0.3f; return; }
            int g = Arm_(); if (g < 0 || threat >= 0 && now - threatSeen < 5) return; armIn = now + 0.5f; Item it = S.items[me.Item(g)]; Weapon w = Weapon.Of(it.kind); int o = 1 - g, fits = -1; for (int i = 0; i < me.ammo.Length; i++) if (me.ammo[i] > 0 && w.Takes((Ammo)i)) fits = i; bool empty = w.Fires && Weapon.Left(it.kind, it.charge) == 0, open = it.Open; int round = me.Item(o);
            if (it.kind == ItemKind.Baton && (it.mode & Match.ModeLive) != 0) { Do(CommandKind.Fire, -1, 0, g, me.pose.Hand(g), me.pose.headRot.Forward); return; }
            if (empty && fits >= 0 && round < 0) { if (!open) Do(CommandKind.Breech, -1, 1, g); else Do(CommandKind.Round, fits, 0, o); armIn = now + 0.9f; return; }
            if (round >= 0 && Weapon.IsAmmo(S.items[round].kind)) { Vec3 was = me.pose.Hand(o); if (o == 0) me.pose.left = me.pose.right; else me.pose.right = me.pose.left; Do(CommandKind.Load, -1, 0, o); if (o == 0) me.pose.left = was; else me.pose.right = was; if (me.Item(o) == round) Do(CommandKind.Stow, -1, 0, o); armIn = now + 0.9f; return; }
            if (open) { Do(CommandKind.Breech, -1, 0, g); return; } Do(CommandKind.Stow, -1, 0, g); if (me.Item(g) >= 0) Do(CommandKind.Drop, -1, 0, g);
        }
        float artIn; static readonly Art[] strikes = { Art.BlackHole, Art.FrozenApocalypse, Art.Dragonfire, Art.Thunderstorm, Art.GravityCrush, Art.MeteorStrike, Art.IcePrison, Art.InfernoWave, Art.ChainLightning, Art.LightningStrike, Art.FrostSpike, Art.Fireball, Art.Push, Art.Ember, Art.ArcaneBolt };
        /// <summary>Bots are mages too, but sparing ones: a shield or a cure when it is bad, otherwise the best they can pay for, and then a long pause. Never so much that nothing is left for the others.</summary>
        bool Conjure(float near)
        {
            if (!m.Magic || !Armed_ || threat < 0 || now < artIn || me.weaving != 0 || near > 9 || me.item0 >= 0 && me.item1 >= 0 && me.wand == 0) return false; int h = me.wand > 0 ? me.wand - 1 : me.item1 < 0 ? 1 : 0; Vec3 hand = me.pose.Hand(h); bool Can(Art a) { ArtInfo k = ArtInfo.Of(a); return me.mage >= k.level && me.mana >= k.mana && me.rests[(int)a] <= 0; }
            void Say_(Art a, Vec3 way) { ArtInfo k = ArtInfo.Of(a); Do(CommandKind.Art, (int)a, 0, h, hand, way); artIn = now + k.Wind(me.mage, 0) + rng.Range(7, 11) - skill + k.level * 0.02f; armIn = Math.Max(armIn, now + 0.6f); }
            if (near < 4.5f && (me.guise & Guise.Shield) == 0 && Can(Art.MagicShield)) { Say_(Art.MagicShield, Vec3.Up); return true; } if (me.health < 50 && near > 5 && Can(Art.MinorHeal)) { Say_(Art.MinorHeal, Vec3.Down); return true; }
            Actor v = m.Actors[threat]; Vec3 at = v.pose.Chest; if (!v.Up || !SeesPoint(at, 14)) return false; body.look = at; float off = 0.07f - 0.02f * skill; foreach (Art a in strikes) { if (!Can(a)) continue; ArtInfo k = ArtInfo.Of(a); if (k.level > 60 && !rng.Chance(0.25f) || k.level > 25 && !rng.Chance(0.6f)) continue; if (k.reach > 0 && near > k.reach * 0.9f || a == Art.FrozenApocalypse && near > 8 || a == Art.Push && near > 4) continue; Say_(a, (at - hand).Normalized + new Vec3(rng.Range(-off, off), rng.Range(-off, off), rng.Range(-off, off))); return true; } return false;
        }

        /// <summary>To get away, not to win: one shot at what is close, one blow at what is upon it. Returns true if it did something.</summary>
        bool Fend(float near)
        {
            if (Conjure(near)) return true; if (!Armed_ || threat < 0 || now < armIn || near > 7) return false; int g = Arm_(); if (g < 0) { int side = me.hip[0].kind != ItemKind.None ? 0 : me.hip[1].kind != ItemKind.None ? 1 : -1, h = me.item1 < 0 ? 1 : me.item0 < 0 ? 0 : -1; if (side < 0 || h < 0 || Weapon.Of(me.hip[side].kind).Fires && Weapon.Left(me.hip[side].kind, me.hip[side].charge) == 0) return false; Do(CommandKind.Draw, side, 0, h); armIn = now + 0.45f + 0.5f * (2 - skill); return true; }
            Item it = S.items[me.Item(g)]; Weapon w = Weapon.Of(it.kind); Actor v = m.Actors[threat]; Vec3 at = v.pose.Chest, hand = me.pose.Hand(g); if (!SeesPoint(at, 9)) return false; body.look = at;
            if (it.kind == ItemKind.Baton && (it.mode & Match.ModeLive) == 0) { if (it.charge < 20 || near > 5) return false; Do(CommandKind.Fire, -1, 0, g, hand, me.pose.headRot.Forward); armIn = now + 0.3f; return true; }
            if (it.kind == ItemKind.Staff) { SpellInfo k = SpellInfo.Of(it.mode); if (it.charge < k.cost) { if (it.mode != 0) Do(CommandKind.Breech, -1, 1, g); armIn = now + 0.35f; return false; } Do(CommandKind.Fire, -1, 0, g, hand, (at - hand).Normalized); if (rng.Chance(0.5f)) Do(CommandKind.Breech, -1, 1, g); armIn = now + k.rest + 1.1f; return true; }
            if (w.Fires) { if (Weapon.Left(it.kind, it.charge) == 0 || it.Open || near > (it.kind == ItemKind.Disperser ? 3 : 6.5f)) return false; float off = 0.11f - 0.03f * skill; Do(CommandKind.Fire, -1, 0, g, hand, (at - hand).Normalized + new Vec3(rng.Range(-off, off), rng.Range(-off, off), rng.Range(-off, off))); armIn = now + w.every + 1.2f; return true; }
            if (near > 1.7f) return false; body.reach = at; body.reachHand = g; Vec3 to = at - hand; if (to.Length > w.length + 0.3f) return false; Do(CommandKind.Swing, threat, 0, g, at, to.Normalized * (4.5f + skill)); armIn = now + 1.1f; return true;
        }

        /// <summary>Picks up what lies within reach, and lets go of an active decoy or grenade.</summary>
        void Item0()
        {
            for (int h = 0; h < 2; h++) { int i = me.Item(h); if (i >= 0 && S.items[i].active && S.items[i].kind == ItemKind.MotionDetector) Do(CommandKind.Drop, -1, 0, h); if (i >= 0 && S.items[i].active && now - useAt > 0.3f && (S.items[i].kind == ItemKind.Decoy || S.items[i].kind == ItemKind.Distraction)) Throw(h, threat >= 0 ? threatAt : me.pose.head + me.pose.headRot.Forward * 6); }
            if (shun > now) return; shun = now + 0.4f; int free = me.item0 < 0 ? 0 : me.item1 < 0 ? 1 : -1; if (free < 0 || (me.item0 >= 0 || me.item1 >= 0) && !(working && job.kind == JobKind.Bring && (me.item0 == job.item || me.item1 == job.item))) return;
            foreach (Item it in S.items) if (it.where == ItemWhere.World && (it.kind >= ItemKind.Decoy && it.kind <= ItemKind.Wrench || Armed_ && Wants(it.kind)) && !it.active && Vec3.Distance(it.position, me.pose.head) < 1.9f && SeesPoint(it.position + Vec3.Up * 0.15f, 3)) { Actor a = me; Vec3 was = free == 0 ? a.pose.left : a.pose.right; if (free == 0) a.pose.left = it.position; else a.pose.right = it.position; Do(CommandKind.Take, it.index, 0, free); if (free == 0) a.pose.left = was; else a.pose.right = was; return; }
        }

        void Work(float dt)
        {
            List<Job> all = m.Jobs(); if (working) { bool there = false; foreach (Job j in all) if (j.Key == job.Key) { there = true; job = j; } if (!there) { working = false; body.reach = null; idleUntil = now + rng.Range(0.2f, 0.9f) * (3 - skill); goal = -1; return; } }
            if (!working)
            {
                float top = float.MinValue; bool found = false; foreach (Job j in all)
                {
                    if (j.kind == JobKind.Wait) continue; if (refused.TryGetValue(j.Key, out float until) && until > now) continue; bool mine = j.item >= 0 && (me.item0 == j.item || me.item1 == j.item); if (j.item >= 0 && S.items[j.item].where == ItemWhere.Held && !mine) continue; float s = -Vec3.Distance(j.at, me.pose.head) * 0.05f + (mine ? 5 : 0) + rng.Range(0, 1.2f); int crew = 0; foreach (Brain b in m.brains) if (b is SurvivorBrain o && o != this && o.me.Up) { if (o.Working(j.Key)) s -= 9; if (o.Task == j.task && j.task >= 0) crew++; } if (crew >= 2 && !mine && j.kind != JobKind.Hold) s -= 9;  if (j.kind == JobKind.Turn || j.kind == JobKind.Pull || j.kind == JobKind.Press) s += 0.8f; if (threat >= 0 && now - threatSeen < 14 && Vec3.Distance(threatAt, j.at) < 9) s -= 2.5f; if (s > top) { top = s; job = j; found = true; }
                }
                if (!found || top < -7) { Follow(); return; } working = true; goal = -1; stuck = 0; turnValue = 0;
            }
            stuck += dt; if (stuck > 70 || Lost && stuck > 4) { refused[job.Key] = now + 25; working = false; return; }
            if (job.kind == JobKind.Bring && me.item0 != job.item && me.item1 != job.item)
            {
                Item it = S.items[job.item]; if (it.where != ItemWhere.World) { working = false; return; } if (!Near(it.position, Vec3.Zero, Pace())) return; body.look = body.reach = it.position; int h = me.item1 < 0 ? 1 : me.item0 < 0 ? 0 : -1; if (h < 0) { Do(CommandKind.Drop, -1, 0, 0); return; } body.reachHand = h; if (Vec3.Distance(me.pose.Hand(h), it.position) < 0.55f) { Do(CommandKind.Take, job.item, 0, h); goal = -1; } else if (still > 3) { Vec3 was = h == 0 ? me.pose.left : me.pose.right; if (Vec3.Distance(me.pose.head, it.position) < 1.7f) { if (h == 0) me.pose.left = it.position; else me.pose.right = it.position; Do(CommandKind.Take, job.item, 0, h); goal = -1; } else { refused[job.Key] = now + 20; working = false; } } return;
            }
            if (job.kind == JobKind.Find) { if (Near(job.at, job.device <= -100 ? m.level.devices[m.level.extractions[-100 - job.device].lever].Facing : Vec3.Zero, Pace() * 0.92f)) { body.look = job.at; if (still > 1.5f) { working = false; refused[job.Key] = now + 30; } } return; }
            if (job.device < 0) { working = false; return; } DeviceDef d = m.level.devices[job.device]; if (!Near(d.position, d.Facing, Pace())) return; body.look = d.position; body.reach = d.position; body.reachHand = job.kind == JobKind.Bring ? (me.item0 == job.item ? 0 : 1) : me.item1 < 0 ? 1 : 0; if (Vec3.Distance(me.pose.Hand(body.reachHand), d.position) > 0.6f && still < 2.5f) return; float value = S.devices[job.device].value;
            switch (job.kind)
            {
                case JobKind.Bring: Do(CommandKind.Plug, job.device, 0, body.reachHand); if (still > 5) { refused[job.Key] = now + 20; working = false; } break;
                case JobKind.Turn: case JobKind.Pull: if (d.kind == DeviceKind.Crank || d.kind == DeviceKind.Valve) { turnValue += dt * 6; body.reach = d.position + new Vec3((float)Math.Cos(turnValue) * 0.16f, (float)Math.Sin(turnValue) * 0.16f, 0); } Do(CommandKind.Turn, job.device, job.value > 0.5f ? Math.Min(1, value + 0.5f) : 0); body.grip = true; break;
                case JobKind.Hold: Do(CommandKind.Grip, job.device); break; case JobKind.Press: Do(CommandKind.Grip, job.device); break;
                case JobKind.Read: if (still > 1.2f) { if (d.name == "synth_screen") m.KnowFormula(); else m.KnowBoard(); } break;
            }
        }
        float Pace() => threat >= 0 && now - threatSeen < 9 ? 1.9f : Run * 0.82f;
        bool Near(Vec3 p, Vec3 facing, float speed) { if (goal < 0) goal = NodeFor(p, facing); if (Vec3.Distance(me.pose.head, p) < 1.15f && !body.Moving) return true; bool there = GoTo(goal, speed, 2.5f); if (there) body.speed = 0; return there; }

        void Follow() { Actor best = null; float d = 60; foreach (Actor o in m.Actors) if (o != me && o.Up && o.Survivor && (o.connected || o.index < me.index) && Vec3.Distance(o.pose.head, me.pose.head) < d) { d = Vec3.Distance(o.pose.head, me.pose.head); best = o; } if (best == null) { if (goal < 0 || body.Arrived) { List<Spot> l = m.level.Spots(SpotKind.Patrol); if (l.Count > 0) goal = NodeNear(l[rng.Range(0, l.Count)].position); } GoTo(goal, 1.6f, 9); return; } if (d > 3.5f) GoTo(NodeNear(best.pose.head), d > 9 ? Run * 0.85f : 1.9f, 2); else { body.speed = 0; body.Stop(); } }

        void Leave()
        {
            ExtractionDef e = m.level.extractions[S.extraction]; if (S.doorsOpen) { if (goal < 0 || aimTime > 3) { Vec3 c = e.inside.Center; goal = NodeNear(new Vec3(c.x + rng.Range(-0.7f, 0.7f), e.inside.min.y + 0.8f, c.z + rng.Range(-0.7f, 0.7f))); aimTime = 0; } if (GoTo(goal, Run, 2)) body.speed = 0; }
            else if (S.called) { if (goal < 0) goal = NodeNear(e.call + new Vec3(rng.Range(-4f, 4f), 0.6f, rng.Range(-4f, 4f))); if (GoTo(goal, Run * 0.8f, 3)) { body.speed = 0; body.headLow = true; } } else Set(Aim.Work);
        }

        protected override float DoorCost(int i)
        {
            DeviceNow n = S.devices[i]; DeviceDef d = m.level.devices[i]; if (n.Has(DeviceFlags.Broken)) return 0; if (d.kind == DeviceKind.Cabinet) return 0; if (d.kind == DeviceKind.GrowthNode) return n.value > 0.35f ? 25 : 0; if (d.kind == DeviceKind.Pane) return 14; if (d.kind == DeviceKind.VentCover) return 3; if (d.kind == DeviceKind.BlastDoor) return n.value > 0.6f ? 0 : float.PositiveInfinity;
            if (n.Has(DeviceFlags.Locked) || n.Has(DeviceFlags.Jammed)) return float.PositiveInfinity; if (n.Has(DeviceFlags.Bolted)) return 60; if (d.name == "shutter_alpha" || d.name == "hatch_alpha") return n.value > 0.6f ? 2 : float.PositiveInfinity; return n.value > 0.62f ? 0 : 1.2f;
        }
        protected override float Extra(int node)
        {
            Vec3 p = Nav.nodes[node].position; float c = 0; foreach (Hazard h in S.hazards) if (h.kind == HazardKind.SporeCloud || h.kind == HazardKind.SporePatch) { if (Vec3.SqrDistance(h.position, p) < h.radius * h.radius) c += 5; } else if (h.kind == HazardKind.Gas || h.kind == HazardKind.Arc) { if (Nav.nodes[node].room == h.room) c += 1.6f; } if (threat >= 0 && now - threatSeen < 6) { float d = Vec3.Distance(threatAt, p); if (d < 7) c += (7 - d) * 1.4f; } return c;
        }
        public override void Knocked(Vec3 push) { base.Knocked(push); if (me.act == Act.None) { fleeUntil = now + 4; Set(Aim.Flee); } }
    }
}
