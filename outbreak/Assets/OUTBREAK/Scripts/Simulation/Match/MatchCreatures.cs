using System;

namespace Outbreak.Simulation
{
    public sealed partial class Match
    {
        // ---- what creatures do

        CreatureSpec Spec(Actor a) => balance.Of(a);
        public bool Dazed(Actor a) => a.act == Act.Stunned;
        static ref float Cooldown(Actor a, int slot) { if (slot == 0) return ref a.cool0; if (slot == 1) return ref a.cool1; return ref a.cool2; }

        void Improve(Actor a, int pick)
        {
            if (!a.Infected || a.picks >= balance.upgradeAt.Length || a.points < balance.upgradeAt[a.picks] || pick < 0 || pick > 1) return; (Upgrade u, Upgrade v) = Balance.Offer(a.creature, a.picks); Upgrade take = pick == 0 ? u : v;
            a.upgrades |= (byte)(1 << (int)take); a.picks++; Say(EventKind.Upgraded, a.index, -1, a.pose.head, (int)take);
        }

        public void Stun(Actor a, float seconds, Actor by = null)
        {
            if (!a.Up || !a.Infected || a.act == Act.Stunned || a.immune > 0) return; seconds *= Spec(a).stagger * (a.Has(Upgrade.ThickHide) ? 0.5f : 1); if (seconds < 0.15f) return;
            a.act = Act.Stunned; a.actTime = 0; a.actLength = seconds; a.immune = seconds + 2.5f; a.hidden = 0; if (by != null) by.hits++; Say(EventKind.Stunned, a.index, by?.index ?? -1, a.pose.head, seconds); brains[a.index]?.Knocked(Vec3.Zero);
        }

        /// <summary>The distance from a point to a body: from the crown down to the hips.</summary>
        public static float ToBody(Vec3 p, in Pose body) { Vec3 a = body.head + Vec3.Up * 0.05f, d = Vec3.Down * 0.62f; float t = Mathx.Clamp01(Vec3.Dot(p - a, d) / d.SqrLength); return Math.Max(0, Vec3.Distance(p, a + d * t) - 0.17f); }

        /// <summary>Whether something that flies meets this body. The largest of them can be hit on the head and on the hands.</summary>
        static bool Touches(Vec3 p, Actor v) => v.creature != Creature.Origin ? ToBody(v.pose.head + (p - v.pose.head) / v.Size, v.pose) < 0.22f : Vec3.Distance(p, v.pose.head) < 1.3f || Vec3.Distance(p, v.pose.left) < 0.9f || Vec3.Distance(p, v.pose.right) < 0.9f;

        bool Blocked(Vec3 a, Vec3 b) => W.Raycast(a, b, out Hit h, ColliderFlags.Minor) && (h.solid.device >= 0 || !h.solid.Has(ColliderFlags.SeeThrough));

        /// <summary>A claw meets somebody, says its owner. seen: the moment of the match that was on their display.</summary>
        void StrikeAt(Actor a, int hand, int target, float seen)
        {
            if (!a.Infected || target < 0 || target >= state.actors.Length) return; Actor v = state.actors[target]; CreatureSpec s = Spec(a);
            if (!v.Up || !v.Survivor || (a.maim & (hand == 0 ? Maim.LostLeft : Maim.LostRight)) != 0 || a.lastStrike < s.strikeEvery || state.phase == MatchPhase.HeadStart || a.act == Act.Charge || a.act == Act.Pounce) return;
            Pose then = v.history.At(Mathx.Clamp(seen, time - 0.35f, time), v.pose); float slack = a.connected ? 0.4f : 0.12f; Vec3 claw = a.pose.Hand(hand);
            if (ToBody(claw, then) > s.strikeReach + slack || Blocked(a.pose.head, then.Chest)) return;
            a.lastStrike = 0; float damage = s.strikeDamage * ((a.maim & (hand == 0 ? Maim.HurtLeft : Maim.HurtRight)) != 0 ? 0.6f : 1) * (a.fury > 0 ? 1.15f : 1); if (a.creature == Creature.Stalker && a.hidden > 0.6f) { damage *= 1.5f; report.Use("ambush"); } a.hidden = 0; Vec3 push = (then.head - a.pose.head).Flat.Normalized * (a.creature == Creature.Brute || a.creature == Creature.Warden ? 4.2f : 2.4f) + Vec3.Up * 1.2f;
            Say(EventKind.Strike, a.index, target, claw, damage, hand); if (Hurt(v, a, damage, push) && a.creature == Creature.Spore) { v.infection = Math.Min(1, v.infection + 0.22f * Pace(v)); v.spores = a.index; }
        }

        bool Ready(Actor a, int slot) => rules.abilities && a.Infected && a.creature != Creature.None && slot >= 0 && slot < 3 && !string.IsNullOrEmpty(Spec(a).ability[slot]) && Spec(a).cool[slot] > 0 && Cooldown(a, slot) <= 0 && state.phase != MatchPhase.HeadStart;

        public static Act WindUpOf(Creature c, int slot) => c switch { Creature.Stalker => Act.Coil, Creature.Howler => slot == 0 ? Act.Inhale : Act.Pulse, Creature.Brute => slot == 0 ? Act.RaiseFists : slot == 1 ? Act.Brace : Act.Jam, Creature.Warden => slot == 0 ? Act.RaiseFists : Act.Coil, Creature.Origin => Act.RaiseFists, _ => slot == 2 ? Act.Grow : Act.Exhale };
        public static int SlotOf(Creature c, Act act) { for (int i = 0; i < 3; i++) if (WindUpOf(c, i) == act) return i; return -1; }
        public float WindUpTime(Actor a, int slot) => Spec(a).windup[slot] + (slot == 0 && a.creature == Creature.Howler && a.Has(Upgrade.WideThroat) ? 0.3f : 0);

        /// <summary>Drawing breath, crouching, raising the fists: what everybody can see and hear before it happens.</summary>
        void WindUp(Actor a, int slot, bool on, Vec3 dir)
        {
            if (!on) { if (a.act != Act.None && a.act == WindUpOf(a.creature, winding[a.index])) a.act = Act.None; return; }
            if (!Ready(a, slot) || a.act != Act.None) return; winding[a.index] = slot; a.act = WindUpOf(a.creature, slot); a.actTime = 0; a.actLength = WindUpTime(a, slot); a.actAim = dir;
            Say(a.creature == Creature.Warden || a.creature == Creature.Origin ? (slot == 0 ? EventKind.FistsUp : EventKind.PounceReady) : a.creature == Creature.Stalker ? EventKind.PounceReady : a.creature == Creature.Howler ? EventKind.Inhale : a.creature == Creature.Brute ? (slot == 0 ? EventKind.FistsUp : EventKind.ChargeReady) : EventKind.Inhale, a.index, -1, a.pose.head, a.actLength, slot);
            MakeNoise(a.pose.head, a.creature == Creature.Stalker ? 6 : 10, a.index);
        }
        readonly int[] winding = new int[MatchState.Actors];

        void Unleash(Actor a, int slot, Vec3 dir, Vec3 at)
        {
            if (!Ready(a, slot) || a.act != WindUpOf(a.creature, slot) || winding[a.index] != slot) return; if (a.actTime < a.actLength - 0.12f) { a.act = Act.None; return; }
            CreatureSpec s = Spec(a); Cooldown(a, slot) = s.cool[slot] * (a.creature == Creature.Brute && slot == 1 && a.Has(Upgrade.Siege) ? 1.25f : 1); report.Use(s.ability[slot]); a.act = Act.None; a.actTime = 0; a.struck.Clear(); a.deliberate = false; dir = dir.SqrLength > 0.01f ? dir.Normalized : a.pose.headRot.Forward;
            switch (a.creature)
            {
                case Creature.Warden: if (slot == 0) { Slam(a, at); break; } goto case Creature.Stalker; case Creature.Origin: Slam(a, at); break;
                case Creature.Stalker: a.act = Act.Pounce; a.actLength = balance.pounceTime; a.actAim = dir; a.deliberate = a.hidden > 0.6f; a.hidden = 0; Say(EventKind.PounceGo, a.index, -1, a.pose.head, 0, 0); brains[a.index]?.Launch(dir * PounceSpeed(a)); break;
                case Creature.Howler: if (slot == 0) Scream(a, dir); else Pulse(a); break;
                case Creature.Brute:
                    if (slot == 0) Slam(a, at);
                    else if (slot == 1) { a.act = Act.Charge; a.actLength = balance.chargeTime; a.actAim = dir.Flat.Normalized; crash[a.index] = 0; Say(EventKind.ChargeGo, a.index, -1, a.pose.head); }
                    else JamDoor(a);
                    break;
                case Creature.Spore: if (slot == 0) Cloud(a, dir); else if (slot == 1) Taint(a); else GrowWall(a); break;
            }
        }
        public float PounceSpeed(Actor a) => balance.pounceSpeed * (a.Has(Upgrade.Coiled) ? 1.18f : 1);
        readonly float[] crash = new float[MatchState.Actors];

        void StepAct(Actor a, float dt)
        {
            if (a.act == Act.None) return; a.actTime += dt;
            switch (a.act)
            {
                case Act.Stunned: if (a.actTime >= a.actLength) { a.act = Act.None; a.flashed = 0; } break;
                case Act.Pounce:
                    foreach (Actor v in state.actors)
                    {
                        if (!v.Up || !v.Survivor || a.struck.Contains(v.index) || ToBody(a.pose.Chest, v.pose) > 0.62f && ToBody(a.pose.head, v.pose) > 0.62f || Blocked(a.pose.head, v.pose.Chest)) continue;
                        a.struck.Add(v.index); float d = a.deliberate ? balance.pounceAmbush : balance.pounceDamage; if (Hurt(v, a, d, a.actAim * 3 + Vec3.Up)) { Say(EventKind.PounceHit, a.index, v.index, v.pose.Chest); a.act = Act.None; a.lastStrike = 0; return; }
                    }
                    if (a.actTime >= a.actLength || a.actTime > 0.25f && (a.pose.Has(16) || a.pose.velocity.Length < 1.5f)) { a.act = Act.Stunned; a.actTime = 0; a.actLength = balance.pounceMiss * 0.6f; }      // a miss leaves it open for a moment
                    break;
                case Act.Charge:
                    foreach (Actor v in state.actors) if (v.Up && v.Survivor && !a.struck.Contains(v.index) && ToBody(a.pose.Chest, v.pose) < 0.8f * a.Size && !Blocked(a.pose.head, v.pose.Chest)) { a.struck.Add(v.index); Hurt(v, a, balance.chargeDamage, a.actAim * 7 + Vec3.Up * 2.5f); }
                    for (int i = 0; i < level.devices.Count; i++) { DeviceKind k = level.devices[i].kind; if (!MatchWorld.Passage(k) || k == DeviceKind.BlastDoor || !place.panels[i].enabled || state.devices[i].value > 0.8f && k != DeviceKind.GrowthNode) continue; Solid p = place.panels[i]; if (p.Distance(a.pose.Chest + a.actAim * 0.3f, out _) < 0.75f && !a.struck.Contains(100 + i)) { a.struck.Add(100 + i); Break(i, a, 5); } }
                    if (a.actTime > 0.35f && a.pose.velocity.FlatLength < 2.2f) crash[a.index] += dt; else crash[a.index] = 0;
                    if (crash[a.index] > 0.12f) { a.act = Act.None; bool hit = false; foreach (int i in a.struck) if (i < 100) hit = true; Say(EventKind.ChargeCrash, a.index, -1, a.pose.head + a.actAim * 0.5f, hit ? 0 : 1); MakeNoise(a.pose.head, 26, a.index); if (!hit) { a.act = Act.Stunned; a.actTime = 0; a.actLength = balance.chargeStun; } }
                    else if (a.actTime >= a.actLength) a.act = Act.None;
                    break;
                case Act.Scream: case Act.Slam: if (a.actTime >= a.actLength) a.act = Act.None; break;
                default: if (a.actTime > a.actLength + 3.5f) a.act = Act.None; break;
            }
        }

        void Scream(Actor a, Vec3 dir)
        {
            float range = balance.screamRange * (a.Has(Upgrade.WideThroat) ? 1.35f : 1); a.act = Act.Scream; a.actLength = 0.9f; a.actAim = dir; a.deaf = balance.screamDeaf; Say(EventKind.Scream, a.index, -1, a.pose.head, range); MakeNoise(a.pose.head, 45, a.index);
            foreach (Actor v in state.actors)
            {
                if (!v.Up || !v.Survivor) continue; Vec3 to = v.pose.head - a.pose.head; float d = to.Length; if (d > range || d > 1.4f && Vec3.Dot(to / d, dir) < balance.screamCone || Blocked(a.pose.head, v.pose.head)) continue;
                v.slow = Math.Max(v.slow, balance.screamSlow); DropAll(v); Say(EventKind.Screamed, v.index, a.index, v.pose.head, balance.screamSlow); a.hits++; Earn(a, balance.pointsHit); brains[v.index]?.Knocked(Vec3.Zero);
            }
            for (int i = 0; i < level.devices.Count; i++) if (level.devices[i].kind == DeviceKind.Pane && !state.devices[i].Has(DeviceFlags.Broken)) { Vec3 to = level.devices[i].position - a.pose.head; if (to.Length < range && Vec3.Dot(to.Normalized, dir) > 0.4f) Break(i, a, 9); }
        }

        void Pulse(Actor a)
        {
            float range = balance.pulseRange * (a.Has(Upgrade.OpenEars) ? 1.4f : 1); Say(EventKind.Pulse, a.index, -1, a.pose.head, range); if (a.deaf > 0) return;
            foreach (Actor v in state.actors)
            {
                if (!v.Up || !v.Survivor || v.sinceNoise > 2.6f && v.pose.velocity.Length < 0.8f) continue; float d = place.acoustics.Distance(a.pose.head, v.pose.head, range); if (d > range) continue;
                Say(EventKind.Echo, a.index, v.index, v.pose.head, balance.pulseTime, 0, a.index); Earn(a, balance.pointsReveal); brains[a.index]?.Heard(v, v.pose.head);
            }
        }

        void Slam(Actor a, Vec3 at)
        {
            float z = a.Size; Vec3 mid = (a.pose.left + a.pose.right) * 0.5f; if (Vec3.Distance(at, mid) > 1.2f * z) at = mid; a.act = Act.Slam; a.actLength = 0.55f; Say(EventKind.Slam, a.index, -1, at, balance.slamOuter * z); MakeNoise(at, 32, a.index); Jolt(at, 4.5f * z, 1);
            foreach (Actor v in state.actors)
            {
                if (!v.Up || !v.Survivor) continue; float d = Math.Min(ToBody(at, v.pose), ToBody(at + Vec3.Up * 0.8f, v.pose)); if (d > balance.slamOuter * z || Blocked(a.pose.head, v.pose.Chest)) continue; Vec3 away = (v.pose.head - at).Flat.Normalized;
                Hurt(v, a, d < balance.slamInner ? balance.slamDamage : balance.slamEdge, away * (d < balance.slamInner ? 3 : 5.5f) + Vec3.Up * 2.6f);
            }
            for (int i = 0; i < level.devices.Count; i++) if (place.panels[i] != null && place.panels[i].enabled && level.devices[i].breakable && place.panels[i].Distance(at, out _) < 1.3f) Break(i, a, a.Has(Upgrade.Siege) ? 4 : 2);
        }

        void JamDoor(Actor a)
        {
            int best = -1; float near = 2.4f; for (int i = 0; i < level.devices.Count; i++) { DeviceKind k = level.devices[i].kind; if (k != DeviceKind.Door && k != DeviceKind.Shutter || state.devices[i].Has(DeviceFlags.Broken) || level.devices[i].name == "shutter_alpha") continue; float d = Vec3.Distance(level.devices[i].position, a.pose.Chest); if (d < near) { near = d; best = i; } }
            if (best < 0) { a.cool2 = 1; return; } DeviceNow n = state.devices[best]; foreach (Actor o in state.actors) if (o.InPlay && InDoorway(best, o.pose)) { a.cool2 = 1; return; }
            n.value = 0; n.Set(DeviceFlags.Jammed, true); n.timer = balance.jamTime; Say(EventKind.DoorJammed, a.index, best, level.devices[best].position, balance.jamTime); MakeNoise(level.devices[best].position, 24, a.index);
        }

        bool InDoorway(int device, in Pose p) { DeviceDef d = level.devices[device]; Vec3 q = p.Chest - d.position; return Math.Abs(q.x) < d.half.x + 0.3f && Math.Abs(q.z) < d.half.z + 0.3f && Math.Abs(q.y) < d.half.y + 0.4f; }

        void Cloud(Actor a, Vec3 dir)
        {
            Vec3 from = a.pose.head, to = from + (dir + Vec3.Up * 0.05f).Normalized * 4.2f; if (W.SphereCast(from, to, 0.15f, out Hit h, ColliderFlags.SeeThrough | ColliderFlags.Minor)) to = h.position + h.normal * 0.2f;
            float r = balance.cloudRadius * (a.Has(Upgrade.Fertile) ? 1.3f : 1); AddHazard(HazardKind.SporeCloud, to, r, balance.cloudTime * (a.Has(Upgrade.Fertile) ? 0.75f : 1), a.index); Say(EventKind.SporeBurst, a.index, -1, to, r); MakeNoise(to, 9, a.index);
        }
        void Taint(Actor a)
        {
            Vec3 at = a.pose.head; if (!W.Raycast(at, at + Vec3.Down * 2.4f, out Hit h, ColliderFlags.Minor)) { a.cool1 = 1; return; } AddHazard(HazardKind.SporePatch, h.position, balance.patchRadius, balance.patchTime, a.index); Say(EventKind.SporePatch, a.index, -1, h.position, balance.patchRadius);
        }
        void GrowWall(Actor a)
        {
            int best = -1, own = 0; float near = 5; for (int i = 0; i < level.devices.Count; i++) if (level.devices[i].kind == DeviceKind.GrowthNode) { DeviceNow n = state.devices[i]; if (n.value > 0) { if (n.item == a.index) own++; continue; } float d = Vec3.Distance(level.devices[i].position, a.pose.head); if (d < near) { near = d; best = i; } }
            if (best < 0 || own >= balance.growthMax) { a.cool2 = 1.5f; Taint(a); return; } DeviceNow g = state.devices[best]; g.flags = 0; g.health = 5; g.timer = balance.growthTime; g.goal = -1; g.value = 0.02f; g.item = a.index; Say(EventKind.GrowthUp, a.index, best, level.devices[best].position); MakeNoise(level.devices[best].position, 12, a.index);
        }

        /// <summary>The Stalker disappears where it does not move.</summary>
        void StepCreature(Actor a, float dt)
        {
            a.flashed = Math.Max(0, a.flashed - dt); StepWounds(a, dt); if (!a.Up) return;
            if (rules.Seek) { a.hidden = 0; return; } if (a.creature != Creature.Stalker || a.act != Act.None) { a.hidden = Mathx.MoveTowards(a.hidden, 0, dt * 2); return; }
            bool clings = a.still > 1.1f; float most = place.Light(a.pose.head) > 0.85f ? 0.35f : 1; a.hidden = Mathx.MoveTowards(a.hidden, clings ? most : 0, dt * (clings ? 0.8f : 2.4f));
        }
    }
}
