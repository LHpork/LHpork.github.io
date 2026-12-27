using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    public enum HunterState : byte { Idle, Patrol, Investigate, Listen, Search, Chase, Attack, Recover, Retreat, Regroup }

    /// <summary>What the hunters of one match tell each other, with a delay: nobody knows everything at once.</summary>
    public sealed class Pack
    {
        public struct Sighting { public int target; public Vec3 at, from; public float time; public int by; }
        public readonly List<Sighting> sightings = new List<Sighting>(); public readonly Dictionary<int, float> visited = new Dictionary<int, float>();
        /// <summary>from: where the one stood who saw it. Whoever plays alone is only told on by those within earshot.</summary>
        public void Tell(int target, Vec3 at, float time, int by, Vec3 from = default) { for (int i = 0; i < sightings.Count; i++) if (sightings[i].target == target) { sightings[i] = new Sighting { target = target, at = at, time = time, by = by, from = from }; return; } sightings.Add(new Sighting { target = target, at = at, time = time, by = by, from = from }); }
    }

    /// <summary>
    /// An infected creature that nobody plays. It knows only what it has seen, heard and remembers. It gets things wrong: it goes to where a sound
    /// seemed to come from, it loses people in the dark, and it can be led astray.
    /// </summary>
    public sealed partial class HunterBrain : Brain
    {
        sealed class Memory { public Vec3 at, going; public float seen = -99, heard = -99, awareness, lit, litAt = -9; public bool visible; public float distance; }
        readonly Memory[] minds = new Memory[MatchState.Actors]; public HunterState State { get; private set; } = HunterState.Patrol; public int Target { get; private set; } = -1;
        float stateTime, heardUpTo, senseIn, react, patience, strikeWind = -1, dodge; int goal = -1; Vec3 lead; float leadTime = -99, leadTrust; int searchLeft; readonly List<(Vec3 at, float until)> fooled = new List<(Vec3, float)>(); readonly List<int> searched = new List<int>(); Vec3 aim; int plan = -1; bool sneaking;
        /// <summary>The rooms it belongs to (null: everywhere); whether it only watches. For somebody who plays alone.</summary>
        public HashSet<int> Grounds; public bool passive, stares; public Actor Body => me; public float SeenAgo => m.solo == null ? 99 : now - minds[m.solo.me.index].seen; public float Awareness => m.solo == null ? 0 : minds[m.solo.me.index].awareness; float calmUntil, tired; Vec3? errand; float errandSpeed; Action errandDone; float noticeIn; Solo Solo => m.solo;
        /// <summary>Whether a creature that belongs elsewhere may be in that room at all.</summary>
        bool Barred(int room) => Solo != null && Solo.director.Taboo(room);
        /// <summary>Loses interest and goes far away from there.</summary>
        public void Leave(Vec3 from, float seconds) { calmUntil = now + seconds; Target = -1; for (int i = 0; i < minds.Length; i++) { minds[i].seen = -99; minds[i].heard = -99; minds[i].awareness = 0; minds[i].visible = false; } int best = -1; float top = -99; foreach (Spot s in m.level.spots) { if (s.kind != SpotKind.Patrol && s.kind != SpotKind.Hide || s.room < 0 || Barred(s.room) || Grounds != null && !Grounds.Contains(s.room)) continue; float v = Math.Min(Vec3.Distance(s.position, from), 34) - Vec3.Distance(s.position, me.pose.head) * 0.35f; if (v > top) { top = v; best = NodeNear(s.position); } } Go(HunterState.Patrol); goal = best; patience = 1; }
        public void Calm(float seconds) { calmUntil = Math.Max(calmUntil, now + seconds); Target = -1; if (State >= HunterState.Chase) Go(HunterState.Patrol); }
        /// <summary>The next time it loses sight, it gives up soon.</summary>
        public void Tire() => tired = 12;
        /// <summary>It thinks that something might be over there.</summary>
        public void Nudge(Vec3 at) { if (State > HunterState.Listen) return; lead = at; leadTime = now; leadTrust = 0.2f; Go(HunterState.Investigate); }
        /// <summary>Goes somewhere without minding anybody, and does something there.</summary>
        public void Send(Vec3 to, float speed, Action then = null) { errand = to; errandSpeed = speed; errandDone = then; goal = -1; } public bool OnErrand => errand != null;
        /// <summary>It knows exactly where somebody is, and comes.</summary>
        public void Set(Actor on) { Memory k = minds[on.index]; k.seen = now; k.at = on.pose.head; k.awareness = 1.3f; calmUntil = 0; passive = false; Target = on.index; react = 0.2f; Go(HunterState.Chase); }
        Creature kind = Creature.None; Maim maimed; Pack Pack => m.pack; CreatureSpec Spec => m.balance.Of(me);

        public HunterBrain(Match m, Actor a) : base(m, a) { for (int i = 0; i < minds.Length; i++) minds[i] = new Memory(); heardUpTo = m.time; Shape(); }
        public override string Mood => State + (Target >= 0 ? "@" + Target : "");

        void Shape()
        {
            kind = me.creature; float z = body.size = me.Size; body.legs.climbsAnything = kind == Creature.Stalker && (me.maim & (Maim.LostLeft | Maim.LostRight)) == 0; body.legs.radius = kind == Creature.Brute ? 0.4f : 0.2f; body.legs.height = kind == Creature.Brute ? 1.15f : 0.7f; if (kind == Creature.Warden) { body.legs.climbsAnything = true; body.legs.radius = 0.34f; body.legs.height = 1.05f; } body.stand = kind == Creature.Warden ? 1.12f : kind == Creature.Brute ? 1.08f : kind == Creature.Stalker ? 0.62f : kind == Creature.Howler ? 0.98f : 0.88f; body.stand *= z; if (z > 1.2f) { body.legs.radius = 0.46f; body.legs.height = 1.35f; } if (Kin == Variant.Crawler || Kin == Variant.Spawn) { body.legs.climbsAnything = false; body.legs.height = 0.45f; body.legs.radius = 0.16f; }
        }
        float Fast => Breed.Of(me.variant).pace * (kind == Creature.Stalker ? 4.75f : kind == Creature.Howler ? 4.35f : kind == Creature.Brute ? 4.05f : kind == Creature.Warden ? 4.3f : 3.9f) * (0.88f + skill * 0.07f) * (me.Has(Upgrade.LongLimbs) ? 1.07f : 1) * (me.Has(Upgrade.ThickHide) ? 0.96f : 1) * (Solo != null ? Solo.hard.pace : 1) * ((me.maim & Maim.HurtLegs) != 0 ? 0.68f : 1) * ((me.maim & (Maim.LostLeft | Maim.LostRight)) != 0 ? 0.88f : 1) * (me.fury > 0 ? 1.12f : 1);
        void Go(HunterState s) { if (State == s) return; if (soul != null) Because(s.ToString().ToLowerInvariant()); State = s; stateTime = 0; goal = -1; body.Unperch(); body.look = null; body.reach = null; sneaking = false; if (s != HunterState.Attack) { plan = -1; strikeWind = -1; } }

        protected override void Mind(float dt)
        {
            if (kind != me.creature || maimed != me.maim) { maimed = me.maim; Shape(); } stateTime += dt; dodge -= dt; body.grip = false; if (!me.Up) { body.speed = 0; body.Stop(); return; }
            if (me.act == Act.Stunned) { if (State != HunterState.Recover) { Go(HunterState.Recover); body.Stop(); } body.headLow = true; body.speed = 0; return; } body.headLow = false; Grow(); if (me.variant != 0) { Kind_(dt); if (!me.Up) return; }
            if (m.state.phase == MatchPhase.HeadStart) { body.speed = 1; if (stateTime > 3 && !body.Moving) { stateTime = 0; Room r = m.level.RoomAt(me.pose.head); if (r != null) goal = NodeNear(new Vec3(rng.Range(r.box.min.x + 1, r.box.max.x - 1), r.box.min.y + 0.8f, rng.Range(r.box.min.z + 1, r.box.max.z - 1))); } if (goal >= 0) GoTo(goal, 1.2f, 99); return; }
            if (errand != null) { MindDoor(dt); if (goal < 0) goal = NodeNear(errand.Value); if (stares && Solo != null) body.look = Solo.me.pose.head; if (GoTo(goal, errandSpeed, 4) || Lost && stateTime > 6) { errand = null; goal = -1; Action f = errandDone; errandDone = null; f?.Invoke(); } return; }
            if (passive) { body.speed = 0; if (Solo != null && SeesPoint(Solo.me.pose.head, 18)) body.look = Solo.me.pose.head; return; }
            if ((senseIn -= dt) <= 0) { See(0.13f); senseIn = 0.13f; Watch_(0.13f); } if (now < calmUntil || Notices < 50) heardUpTo = now; else Hear(); tired -= dt; if (Solo != null) Notice(dt); Flares(); MindDoor(dt); if (body.stuckAt < 0 && State != HunterState.Attack) body.reach = null;
            int best = now < calmUntil ? -1 : Choose(); if (best >= 0) { if (Target != best) { Target = best; react = 0.55f - skill * 0.12f + (Solo != null && Solo.plan.difficulty == Difficulty.Story ? 0.35f : 0); } if (State != HunterState.Chase && State != HunterState.Attack && State != HunterState.Recover && State != HunterState.Retreat) Go(HunterState.Chase); }
            if (Kin == Variant.Lurker && State > HunterState.Patrol && State < HunterState.Chase) Go(HunterState.Patrol);
            switch (State)
            {
                case HunterState.Idle: if (stateTime > 1.5f) Go(HunterState.Patrol); break;
                case HunterState.Recover: body.speed = 0; if (stateTime > 0.5f) Go(Target >= 0 ? HunterState.Chase : HunterState.Listen); break;
                case HunterState.Patrol: Patrol(dt); break; case HunterState.Investigate: Investigate(); break; case HunterState.Listen: Listen(); break; case HunterState.Search: Search(); break;
                case HunterState.Chase: Chase(dt); break; case HunterState.Attack: Attack(dt); break; case HunterState.Retreat: Retreat(); break; case HunterState.Regroup: Regroup(); break;
            }
            Room here = m.level.RoomAt(me.pose.head); if (here != null) Pack.visited[here.id] = now;
        }

        void Grow() { if (me.picks < m.balance.upgradeAt.Length && me.points >= m.balance.upgradeAt[me.picks]) Do(CommandKind.Upgrade, 0, rng.Range(0, 2)); }

        // ---- senses

        void See(float dt)
        {
            Vec3 eye = me.pose.head, dir = me.pose.headRot.Forward; float sight = Spec.sight * (0.8f + skill * 0.15f) * (Solo != null ? Solo.hard.sight : 1); if (now < calmUntil) sight *= 0.12f; if (me.blind > 0) sight *= 0.08f; if ((me.maim & Maim.HurtHead) != 0) sight *= 0.8f;
            foreach (Actor v in m.Actors)
            {
                if (!v.used || !v.Survivor || !v.InPlay) { minds[v.index].visible = false; minds[v.index].awareness = 0; continue; } Memory k = minds[v.index]; Vec3 to = v.pose.head - eye; float d = to.Length; k.distance = d; bool seen = false;
                if (d < 26)
                {
                    float angle = d > 0.01f ? Vec3.Dot(to / d, dir) : 1; if (now - k.litAt > 0.4f) { k.litAt = now; k.lit = m.place.Light(v.pose.head); }
                    // Light, movement, distance and the corner of the eye: all of it decides how quickly somebody is noticed.
                    float range = Mathx.Lerp(5.5f, 24, k.lit) * sight, cone = angle > 0.62f ? 1 : angle > 0.1f ? 0.45f : d < 1.6f ? 0.8f : 0; if (Kin == Variant.Lurker && den >= 0 && d < 4.4f) { cone = 1; range = 6; }
                    if (d < range && cone > 0 && (W.CanSee(eye, v.pose.head) || W.CanSee(eye, v.pose.Chest))) { float move = 0.45f + Mathx.Clamp01(v.pose.velocity.Length / 3); float rate = cone * move * (1.15f - d / range) * (1.6f + skill * 0.9f) * (0.4f + k.lit * 0.8f); if (Target == v.index && now - k.seen < 3) rate *= 3; k.awareness = Math.Min(1.4f, k.awareness + rate * dt * (d < 3 ? 3 : 1.6f)); seen = k.awareness >= 1; if (!seen && k.awareness > 0.45f && State <= HunterState.Listen) body.look = v.pose.head; }
                    else k.awareness = Math.Max(0, k.awareness - dt * 0.5f);
                }
                else k.awareness = Math.Max(0, k.awareness - dt * 0.5f);
                if (seen && d > Notices) { seen = false; k.awareness = 0.9f; } k.visible = seen; if (seen) { k.seen = now; k.at = v.pose.head; k.going = v.pose.velocity; Pack.Tell(v.index, v.pose.head, now, me.index, eye); }
                else if (v.marked > 0) { k.heard = now; k.at = v.pose.head; }
            }
        }

        void Hear()
        {
            float ear = Spec.hearing * (0.85f + skill * 0.15f) * (Solo != null ? Solo.hard.hearing : 1) * (me.Has(Upgrade.OpenEars) ? 1.4f : 1) * (State == HunterState.Listen ? 1.4f : 1) * (me.deaf > 0 ? 0.1f : 1); float from = heardUpTo; heardUpTo = now;
            foreach (Noise n in m.noises)
            {
                if (n.time <= from - 1e-4f || n.actor == me.index || n.actor >= 0 && m.Actors[n.actor].Infected || n.radius * ear < 2) continue; if (Vec3.Distance(n.position, me.pose.head) > n.radius * ear) continue;
                float d = m.place.acoustics.Distance(n.position, me.pose.head, n.radius * ear, out Vec3 via); if (d > n.radius * ear) continue; if (fooled.Exists(f => f.until > now && Vec3.Distance(f.at, n.position) < 4)) continue; if (n.lure && Solo != null && kind != Creature.Howler && Wise(n.position)) continue; if (Solo != null && Barred(m.level.RoomAt(n.position)?.id ?? -1)) continue;
                float sure = 1 - d / (n.radius * ear + 0.01f); float blur = (1 - sure) * d * 0.3f; Vec3 at = n.position + new Vec3(rng.Range(-blur, blur), 0, rng.Range(-blur, blur)); if (n.actor >= 0 && m.Actors[n.actor].Survivor) { Memory k = minds[n.actor]; if (!k.visible) { k.heard = now; if (now - k.seen > 0.8f) k.at = at; } }
                float trust = sure + (n.radius > 25 ? 0.4f : 0) + (n.lure ? 0.1f : 0); if (now - leadTime > 3 || trust > leadTrust - (now - leadTime) * 0.1f) { lead = at; leadTime = now; leadTrust = trust; if (State == HunterState.Patrol || State == HunterState.Idle || State == HunterState.Listen || State == HunterState.Regroup || State == HunterState.Search && trust > 0.35f || State == HunterState.Investigate && Vec3.Distance(at, lead) > 4) { Go(HunterState.Investigate); react = 0.5f; } }
            }
        }
        /// <summary>Somebody who throws things all the time is no longer believed every time.</summary>
        bool Wise(Vec3 at) { if (Mind_ == null) return false; float p = Math.Min(0.75f, (Mind_.Sure(Known.ThrowsLures, You) - 0.5f) * 1.1f * Solo.hard.adapts); if (p <= 0 || !rng.Chance(p)) return false; Because("does not believe that noise"); fooled.Add((at, now + 12)); return true; }
        /// <summary>A door that was shut before, a cup that lay elsewhere: somebody has been here.</summary>
        void Notice(float dt)
        {
            if ((noticeIn -= dt) > 0) return; noticeIn = 0.4f; if (now < calmUntil || State != HunterState.Patrol && State != HunterState.Listen) return;
            foreach (Trace t in Solo.director.traces) { if (t.known.Contains(me.index)) continue; float d = Vec3.Distance(t.at, me.pose.head); if (d > 7 || d > 2 && !SeesPoint(t.at, 7)) continue; t.known.Add(me.index); if (now - t.time < 4 || Barred(m.level.RoomAt(t.at)?.id ?? -1)) continue; body.look = t.at; BeginSearch(t.at, 2); return; }
        }
        public override void Heard(Actor who, Vec3 at) { Memory k = minds[who.index]; k.heard = now; k.at = at; lead = at; leadTime = now; leadTrust = 1; if (State < HunterState.Chase) Go(HunterState.Investigate); }

        void Flares()
        {
            if (dodge > 0 || State == HunterState.Retreat) return; if (kind == Creature.Warden && Solo != null && now < calmUntil) return; foreach (Item i in S.items) if (i.kind == ItemKind.Flare && i.active && Vec3.Distance(i.position, me.pose.head) < m.balance.flareRadius + 0.6f && !Breed.Of(me.variant).boss && (kind != Creature.Brute || rng.Chance(0.02f)) && SeesPoint(i.position + Vec3.Up * 0.2f)) { lead = i.position; Go(HunterState.Retreat); patience = 3; dodge = 7; return; }
        }

        /// <summary>Who is worth going after: near, seen just now, hurt; and not always whoever the others are after.</summary>
        int Choose()
        {
            int best = -1; float top = 0; foreach (Actor v in m.Actors)
            {
                if (!v.used || !v.Survivor || !v.Up || Solo != null && (v != Solo.me && !Solo.Exposed(v) || Barred(m.level.RoomAt(v.pose.head)?.id ?? -1))) continue; Memory k = minds[v.index]; float age = now - Math.Max(k.seen, k.heard > k.seen ? k.heard - 1.5f : k.seen); if (now - k.seen > 6 && !(v.marked > 0)) continue; float s = 12 / (4 + k.distance) + (k.visible ? 1 : 0) - age * 0.25f + (v.health < 55 ? 0.5f : 0) + (v.index == Target ? 0.6f : 0); foreach (Brain o in m.brains) if (o is HunterBrain h && h != this && h.Target == v.index) s -= 0.5f; if (s > top) { top = s; best = v.index; }
            }
            if (best < 0 && Target >= 0 && !m.Actors[Target].Up) Target = -1; return best;
        }

        // ---- what it does

        void Patrol(float dt)
        {
            if (me.variant != 0 && Own(dt)) return;
            if (kind == Creature.Howler && me.cool1 <= 0 && Spec.cool[1] > 0 && stateTime > 4 && plan < 0 && me.act == Act.None && m.rules.abilities) { plan = 1; Do(CommandKind.Charge, 1, 1); } if (plan == 1 && me.act == Act.Pulse && me.actTime >= me.actLength) { Do(CommandKind.Ability, 1); plan = -1; }
            Downed(); if (State != HunterState.Patrol) return; if (kind == Creature.Spore && m.rules.abilities && me.act == Act.None && plan < 0 && stateTime > 6 && !body.Moving) { if (me.cool2 <= 0 && Spec.cool[2] > 0 && NearGrowth()) plan = 2; else if (me.cool1 <= 0 && Spec.cool[1] > 0) plan = 1; if (plan > 0) Do(CommandKind.Charge, plan, 1); } if (kind == Creature.Spore && plan > 0) { if (me.act != Act.None && me.actTime >= me.actLength) { Do(CommandKind.Ability, plan); plan = -1; } else if (me.act == Act.None) plan = -1; body.speed = 0; return; }
            if (goal < 0) { goal = Somewhere(); patience = rng.Range(0.6f, 2.2f); if (kind == Creature.Stalker) patience = rng.Range(3f, 9f); return; }
            if (GoTo(goal, Fast * (kind == Creature.Stalker ? 0.55f : 0.66f), 6) || Lost) { patience -= dt; if (kind == Creature.Stalker && !body.Perched && patience > 2.5f) body.Perch(); if (patience <= 0) { if (rng.Chance(0.35f)) Go(HunterState.Listen); else { goal = -1; body.Unperch(); } } }
        }
        bool NearGrowth() { foreach (DeviceDef d in m.level.devices) if (d.kind == DeviceKind.GrowthNode && S.devices[d.id].value <= 0 && Vec3.Distance(d.position, me.pose.head) < 4.5f) return true; return false; }

        /// <summary>Where the survivors are likely to be: at what they still have to do, along the ways between, and where nobody has looked for longest.</summary>
        int round; int Somewhere()
        {
            if (kind == Creature.Warden) { var l = m.level.spots.FindAll(s => s.kind == SpotKind.Patrol && (Grounds == null || Grounds.Contains(s.room)) && !Barred(s.room)); if (l.Count > 0) return NodeNear(l[round++ % l.Count].position); }      // it walks its rounds
            Vec3 best = me.pose.head; float top = float.MinValue; void Consider(Vec3 p, float bonus) { Room r = m.level.RoomAt(p); if (Solo != null) { if (r == null || Barred(r.id) || Grounds != null && !Grounds.Contains(r.id)) return; bonus += Math.Min(2.5f, (Habit(Known.WayOfEscape, Places.Of(m.level.id, r.id)) + Habit(Known.Haunt, Places.Of(m.level.id, r.id))) * (kind == Creature.Stalker ? 1.8f : 1.1f)); } float seen = r != null && Pack.visited.TryGetValue(r.id, out float t) ? now - t : 60; float d = Vec3.Distance(p, me.pose.head); float s = Math.Min(seen, 60) * 0.05f + bonus - Math.Abs(d - 18) * 0.035f + rng.Range(0f, 2.2f); foreach (Actor o in m.Actors) if (o != me && o.Up && o.Infected) s -= Mathx.Clamp01(1 - Vec3.Distance(o.pose.head, p) / 14) * 1.6f; if (s > top) { top = s; best = p; } }
            foreach (Spot s in m.level.spots) if (s.kind == SpotKind.Patrol || s.kind == SpotKind.Hide && rng.Chance(0.3f)) Consider(s.position, kind == Creature.Stalker && s.kind == SpotKind.Hide ? 0.3f : 0);
            for (int i = 0; i < S.taskCount; i++) if (!S.tasks[i].done && S.tasks[i].open) foreach (int d in m.DevicesOf(S.tasks[i])) if (rng.Chance(0.6f)) Consider(m.level.devices[d].position, 1.3f); if (Solo == null && S.phase == MatchPhase.Extraction && S.extraction >= 0 && m.rules.mode != GameMode.Hunt || Solo == null && (S.called || S.doorsOpen)) Consider(m.level.extractions[S.extraction].call, 3.4f);
            foreach (Pack.Sighting s in Pack.sightings) if (now - s.time < 14 && now - s.time > 1.5f && s.by != me.index && (Solo == null || Vec3.Distance(s.from, me.pose.head) < 16)) Consider(s.at, 2.4f); return top == float.MinValue ? -1 : NodeNear(best);
        }

        void Investigate()
        {
            if (goal < 0) goal = NodeNear(lead); body.look = null; Downed(); if (State != HunterState.Investigate) return; bool there = GoTo(goal, Fast * (kind == Creature.Stalker ? 0.72f : 0.85f), 3); if (now - leadTime < 0.2f && Vec3.Distance(Nav.nodes[Math.Max(0, goal)].position, lead) > 3) goal = -1;
            if (there || Lost || stateTime > 22) { foreach (Item i in S.items) if (i.active && i.kind == ItemKind.Decoy && Vec3.Distance(i.position, me.pose.head) < 3) { fooled.Add((i.position, now + 18)); Learned(Deed.Fooled, 40, -25); Mind_?.Believe(Known.ThrowsLures, You, 0, 0.4f, Now_); Because("it was only a decoy"); } if (S.hazards != null) foreach (Hazard h in S.hazards) if (h.kind == HazardKind.Alarm && Vec3.Distance(h.position, me.pose.head) < 5) fooled.Add((h.position, now + 25)); BeginSearch(lead, 3); }
        }

        void Listen()
        {
            body.speed = 0; body.Stop(); body.look = me.pose.head + Vec3.FromYaw(body.yaw + (float)Math.Sin(stateTime * 1.4f) * 1.1f) * 3; if (kind == Creature.Howler && Spec.cool[1] > 0 && me.cool1 <= 0 && me.act == Act.None && m.rules.abilities && stateTime > 0.5f) Do(CommandKind.Charge, 1, 1); if (me.act == Act.Pulse && me.actTime >= me.actLength) Do(CommandKind.Ability, 1); if (stateTime > (kind == Creature.Howler ? 3.2f : 2)) Go(HunterState.Patrol);
        }

        void BeginSearch(Vec3 around, int places) { if (Mind_ != null && ledChase) { places += (int)(Mind_.temper[Trait.Patience] * 2.4f + Habit(Known.HidesInLockers) * 1.5f); smelled.RemoveWhere(x => x < 1000); } lead = around; searchLeft = places; searched.Clear(); Go(HunterState.Search); }
        void Search()
        {
            Downed(); if (State != HunterState.Search) return; if (stateTime > (Mind_ == null ? 26 : 20 + 12 * Mind_.temper[Trait.Patience]) || searchLeft <= 0 && !body.Moving && goal < 0) { GaveUp(); Go(HunterState.Listen); return; } if (Rampage()) return;
            if (goal < 0)
            {   // what it has a reason to look at, and then behind things, in lockers, in the dark
                int hint = Clue(out string why, out bool duct); if (hint >= 0) { goal = hint; searched.Add(hint); searchLeft--; patience = 1.1f; Because(why); if (!duct) clue = -1; return; } clue = -1; int best = -1; float top = -99; foreach (Spot s in m.level.spots) { if (s.kind != SpotKind.Hide && s.kind != SpotKind.Patrol || Barred(s.room)) continue; float d = Vec3.Distance(s.position, lead); if (d > 13) continue; int n = NodeNear(s.position); if (n < 0 || searched.Contains(n)) continue; float v = (s.kind == SpotKind.Hide ? 1.2f + Hunch(s) : 0.2f) - d * 0.12f + rng.Range(0, 0.9f + (2 - skill) * 0.4f); if (v > top) { top = v; best = n; } }
                if (best < 0) for (int i = 0; i < 6; i++) { int n = NodeNear(lead + new Vec3(rng.Range(-7f, 7f), 0, rng.Range(-7f, 7f))); if (n >= 0 && !searched.Contains(n)) { best = n; break; } } if (best < 0) { searchLeft = 0; return; } goal = best; searched.Add(best); searchLeft--; patience = 0.9f;
            }
            if (GoTo(goal, Fast * 0.6f, 4) || Lost) { patience -= 0.033f; body.look = me.pose.head + Vec3.FromYaw(body.yaw + (float)Math.Sin(stateTime * 3) * 1.2f) * 2; if (patience <= 0) { if (clue >= 0) Sniff(); else Pry(); goal = -1; } }
        }
        /// <summary>Tears open the locker it stands in front of.</summary>
        void Pry() { foreach (DeviceDef d in m.level.devices) if (d.kind == DeviceKind.Cabinet && S.devices[d.id].value < 0.5f && !S.devices[d.id].Has(DeviceFlags.Broken) && Vec3.Distance(d.position, me.pose.head) < 1.8f) { int id = d.id; Opened_(id); m.Break(id, me, 9); return; } }

        /// <summary>Somebody lies there. Make sure they do not get up again.</summary>
        void Downed()
        {
            if (Solo != null) return;
            foreach (Actor v in m.Actors) { if (v.life != Life.Downed) { left.Remove(v.index); continue; } if (!left.TryGetValue(v.index, out bool leave)) left[v.index] = leave = rng.Value() > (kind == Creature.Spore ? 0.75f : kind == Creature.Stalker ? 0.3f : 0.5f); if (leave || Vec3.Distance(v.pose.head, me.pose.head) > 14 || now - minds[v.index].seen > 20 && !(Vec3.Distance(v.pose.head, me.pose.head) < 4)) continue; foreach (Brain o in m.brains) if (o is HunterBrain h && h != this && h.feeding == v.index) goto next; feeding = v.index; if (Vec3.Distance(v.pose.head, me.pose.head) < 1.6f) { body.speed = 0; body.Stop(); body.look = v.pose.head; body.reach = v.pose.Chest; Do(CommandKind.Rescue, v.index, 1); } else GoTo(NodeNear(v.pose.head), Fast * 0.7f, 2); if (State == HunterState.Patrol || State == HunterState.Search) stateTime = 0; Hold(); return; next:; }
            feeding = -1;
        }
        /// <summary>Whom it leaves lying: to go after the others, or as bait.</summary>
        readonly Dictionary<int, bool> left = new Dictionary<int, bool>();
        int feeding = -1; void Hold() { if (State != HunterState.Idle) { State = HunterState.Idle; stateTime = 1.3f; goal = -1; } }

        void Chase(float dt)
        {
            if (Target < 0 || !m.Actors[Target].Up) { Target = -1; Go(HunterState.Search); BeginSearch(me.pose.head, 2); return; } Actor v = m.Actors[Target]; Memory k = minds[Target]; react -= dt; body.look = k.visible || now - k.seen < 0.6f ? v.pose.head : k.at; if (react > 0) { body.speed = 0.5f; return; }
            float lost = now - Math.Max(k.seen, v.marked > 0 ? now : k.heard); if (tired > 0 && lost > 1.5f) { tired = 0; Leave(me.pose.head, 14); return; } if (lost > 1.4f && (Vec3.FlatDistance(k.at, me.pose.head) < 1.5f || lost > 7 * (Solo != null ? Math.Max(0.6f, Solo.hard.memory) : 1))) { BeginSearch(k.at + k.going.Flat.ClampLength(2.5f), 5); return; }
            float d = k.distance; bool sees = k.visible; Vec3 lure = sees ? v.pose.head + k.going.Flat * Mathx.Clamp(d * 0.09f, 0, 0.8f) : k.at + k.going.Flat.ClampLength(2); int n = NodeNear(lure); if (n < 0) n = NodeNear(k.at);
            if (sees && me.act == Act.None && now - lastAttack > 0.5f && Pick(d, v) is int p && p > -2) { plan = p; Go(HunterState.Attack); plan = p; strikeWind = 0; return; }
            // The Stalker does not run at somebody who has not noticed it.
            sneaking = kind == Creature.Stalker && sees && d > 5 && Vec3.Dot(v.pose.headRot.Forward, (me.pose.head - v.pose.head).Normalized) < 0.35f && v.pose.velocity.Length < 2.5f; if (me.Size > 1.2f && sees && d < me.Size) { body.Stop(); body.speed = 0; return; } if (Flank(v, d)) return; GoTo(n, sneaking ? Fast * 0.62f : Fast, d < 6 ? 0.35f : 0.8f);
        }
        float lastAttack = -9;

        /// <summary>-1 = claws, 0..2 = an ability, -2 = nothing yet.</summary>
        int Pick(float d, Actor v)
        {
            bool can = m.rules.abilities && Spec.cool[0] > 0, level = Math.Abs(v.pose.head.y - me.pose.head.y) < 1.4f * Math.Max(1, me.Size); if (body.Flying) return -2;
            switch (kind)
            {
                case Creature.Stalker: if (can && me.cool0 <= 0 && d > 2 && d < 6.6f && v.pose.head.y - me.pose.head.y < 2.2f && Clear(v)) return 0; break;
                case Creature.Howler: if (can && me.cool0 <= 0 && d > 2 && d < m.balance.screamRange * 0.8f && Clear(v)) return 0; break;
                case Creature.Brute: if (can && me.cool0 <= 0 && d < 2.3f * me.Size && level) return 0; if (can && me.cool1 <= 0 && d > 4 && d < 11 && level && Clear(v)) return 1; break;
                case Creature.Warden: if (can && me.cool0 <= 0 && d < 2.3f * me.Size && level) return 0; if (can && me.cool1 <= 0 && d > 3 && d < 7 && v.pose.head.y - me.pose.head.y < 2.2f && Clear(v)) return 1; break;
                case Creature.Spore: if (can && me.cool0 <= 0 && d > 1.8f && d < 6 && Clear(v)) return 0; break;
            }
            return d < 1.55f * (1 + (me.Size - 1) * 0.6f) + me.pose.velocity.Length * 0.06f ? -1 : -2;
        }
        bool Clear(Actor v) => !W.SphereCast(me.pose.Chest, v.pose.Chest, 0.14f, out _, ColliderFlags.Minor);

        void Attack(float dt)
        {
            if (Target < 0) { Go(HunterState.Patrol); return; } Actor v = m.Actors[Target]; float d = Vec3.Distance(v.pose.head, me.pose.head); body.look = v.pose.head; if (body.Flying) { if (stateTime > 3) Go(HunterState.Chase); return; }
            if (plan == -1)
            {   // claws: draw back, then strike where the other one is, not where it will be
                strikeWind += dt; float wind = 0.34f - skill * 0.05f; body.speed = Fast * 0.8f; GoTo(NodeNear(v.pose.head), Fast * 0.85f, 0.3f); Vec3 side = new Vec3(me.pose.headRot.Forward.z, 0, -me.pose.headRot.Forward.x) * 0.35f; int claw = (me.maim & Maim.LostRight) != 0 ? 0 : 1; if (claw == 0) side *= -1; body.reachHand = claw; body.reach = strikeWind < wind ? me.pose.head + side + Vec3.Up * 0.25f : v.pose.Chest;
                if (strikeWind > wind + 0.08f) { Do(CommandKind.Strike, Target, 0, claw); if (me.lastStrike < 0.05f || strikeWind > wind + 0.35f) { lastAttack = now; react = me.lastStrike < 0.05f ? 0.55f : 0.15f; Go(HunterState.Chase); react = 0.35f; if (Kin == Variant.Crawler) Escape(v.pose.head, 0.9f); } } if (d > 3) Go(HunterState.Chase); return;
            }
            Act wound = Match.WindUpOf(kind, plan); if (me.act == Act.Charge) { body.speed = m.balance.chargeSpeed; if (!charging) { charging = true; Vec3 to = Mathx.Clamp01(1) * 12f * me.actAim + me.pose.head; int n = ChargeEnd(to); if (n >= 0 && m.Finder.Find(body.StartNode, n, body.legs, way, 40)) body.Follow(way); } if (!body.Moving) { charging = false; lastAttack = now; } return; } charging = false;
            if (me.act == Act.Pounce || me.act == Act.Scream || me.act == Act.Slam) { body.speed = 0; return; }
            if (me.act == Act.None) { if (stateTime < 0.06f) { body.Stop(); Do(CommandKind.Charge, plan, 1, 1, default, (v.pose.Chest - me.pose.head).Normalized); if (me.act == Act.None) Go(HunterState.Chase); } else { lastAttack = now; Go(HunterState.Chase); react = 0.3f; } return; }
            if (me.act != wound) return; body.speed = Slams ? Fast * 0.7f : 0.3f; if (body.speed > 1) GoTo(NodeNear(v.pose.head), body.speed, 0.4f); body.headLow = Leaps; if (Slams) { body.reachHand = 1; body.reach = me.pose.head + Vec3.Up * 0.6f; }
            // It aims at the beginning of the wind-up and leaps at the end: whoever moves in between has a chance.
            if (me.actTime < me.actLength * (0.45f + skill * 0.2f)) aim = v.pose.Chest + v.pose.velocity.Flat * (0.12f + skill * 0.1f); if (me.actTime >= me.actLength)
            {
                Vec3 dir = Leaps ? Ballistic(aim) : (aim - me.pose.head).Normalized; body.headLow = false; Do(CommandKind.Ability, plan, 0, 1, Slams ? me.pose.Chest + (aim - me.pose.head).Flat.Normalized * 0.8f + Vec3.Down * 0.4f : me.pose.right, dir); lastAttack = now; if (me.act == Act.None) { Go(HunterState.Chase); react = 0.3f; if (kind == Creature.Spore) { lead = v.pose.head; Go(HunterState.Retreat); patience = 1.4f; } }
            }
        }
        bool charging; bool Slams => (kind == Creature.Brute || kind == Creature.Warden) && plan == 0; bool Leaps => kind == Creature.Stalker || kind == Creature.Warden && plan == 1;
        int ChargeEnd(Vec3 to) { Vec3 a = me.pose.Chest; if (W.SphereCast(a, to.WithY(a.y), 0.3f, out Hit h, ColliderFlags.Moving | ColliderFlags.Minor)) to = h.position; for (float t = 1; t > 0.3f; t -= 0.12f) { int n = Nav.Nearest(Vec3.Lerp(a, to, t), 0.8f, 0.4f, 1.8f); if (n >= 0) return n; } return -1; }
        /// <summary>The direction of a leap that comes down at p.</summary>
        Vec3 Ballistic(Vec3 p) { Vec3 d = p - (body.feet + Vec3.Up * 0.5f); float v = m.PounceSpeed(me), t = d.FlatLength / (v * 0.92f); d.y += 4.9f * t * t; return d.Normalized; }

        void Retreat()
        {
            body.look = lead; if (goal < 0) { int best = -1; float top = -99; for (int i = 0; i < 14; i++) { float a = rng.Range(0, Mathx.Tau), r = rng.Range(5f, 11f); int n = NodeNear(me.pose.head + new Vec3((float)Math.Cos(a) * r, 0, (float)Math.Sin(a) * r)); if (n < 0) continue; Vec3 q = Nav.nodes[n].position; float s = Vec3.Distance(q, lead) * 0.5f - (W.CanSee(q + Vec3.Up * 0.6f, lead) ? 2 : 0) - Nav.nodes[n].always; if (s > top) { top = s; best = n; } } goal = best; }
            if (GoTo(goal, Fast * 0.95f, 5) || stateTime > patience + 2 || Lost) Go(HunterState.Listen);
        }
        void Regroup() { Actor near = null; float d = 40; foreach (Actor o in m.Actors) if (o != me && o.Up && o.Infected && Vec3.Distance(o.pose.head, me.pose.head) < d) { d = Vec3.Distance(o.pose.head, me.pose.head); near = o; } if (near == null || d < 5 || stateTime > 12) { Go(HunterState.Patrol); return; } GoTo(NodeNear(near.pose.head), Fast * 0.75f, 2); }

        protected override float DoorCost(int i)
        {
            DeviceNow n = S.devices[i]; DeviceDef d = m.level.devices[i]; if (n.Has(DeviceFlags.Broken)) return 0; if ((Kin == Variant.Crawler || Kin == Variant.Spawn) && n.value < 0.5f && d.kind != DeviceKind.VentCover && d.kind != DeviceKind.GrowthNode) return float.PositiveInfinity; if (Solo != null && Solo.Firm(i)) return n.value > 0.6f && d.kind != DeviceKind.GrowthNode ? 0 : float.PositiveInfinity; if (d.name == "shutter_alpha" || d.name == "hatch_alpha") return n.value > 0.6f ? 0 : float.PositiveInfinity; if (d.kind == DeviceKind.BlastDoor) return n.value > 0.6f ? 0 : float.PositiveInfinity; if (d.kind == DeviceKind.GrowthNode) return n.value > 0.35f ? 60 : 0; if (d.kind == DeviceKind.Pane) return 2.5f; if (d.kind == DeviceKind.VentCover) return 2; if (d.kind == DeviceKind.Cabinet) return 0;
            if (n.Has(DeviceFlags.Locked) || n.Has(DeviceFlags.Bolted) || n.Has(DeviceFlags.Jammed)) return kind == Creature.Brute || kind == Creature.Warden ? 6 : 24; return n.value > 0.62f ? 0 : 1;
        }
        protected override void Force(int d, Vec3 at)
        {
            if ((kind == Creature.Brute || kind == Creature.Warden) && m.rules.abilities) { DeviceNow n = S.devices[d]; if (n.Has(DeviceFlags.Locked) || n.Has(DeviceFlags.Bolted) || n.Has(DeviceFlags.Jammed)) { if (me.act == Act.None && me.cool0 <= 0) { Do(CommandKind.Charge, 0, 1); return; } if (me.act == Act.RaiseFists) { if (me.actTime >= me.actLength) Do(CommandKind.Ability, 0, 0, 1, at); return; } } }
            base.Force(d, at);
        }
        protected override float Extra(int node) { if (Solo != null) { if ((Kin == Variant.Lurker || Kin == Variant.Mimic) && State == HunterState.Patrol && Vec3.SqrDistance(Nav.nodes[node].position, Solo.me.pose.head) < 49) return 60; int r = Nav.nodes[node].room; if (Barred(r)) return 400; if (Grounds != null && !Grounds.Contains(r) && State < HunterState.Search) return 12; } if (kind != Creature.Stalker || State != HunterState.Patrol) return 0; ref NavNode n = ref Nav.nodes[node]; return Math.Min(1, n.always + (S.Powered(m.level.rooms[n.room].zone) ? n.mains : n.emergency)) * 0.35f; }
        /// <summary>It has been hit and knows it: from where, and if it can see who, by whom.</summary>
        public override void Hit(Actor by, Vec3 at)
        {
            if (by == null || !by.Survivor || passive && Breed.Of(me.variant).boss || me.act != Act.None || State == HunterState.Retreat && stateTime < 5) return; passive = false; calmUntil = 0; Memory k = minds[by.index]; k.awareness = Math.Max(k.awareness, 0.9f); k.heard = now; k.at = by.pose.head; lead = by.pose.head; leadTime = now; leadTrust = 1; body.Unperch();
            if (kind == Creature.Stalker && me.variant == 0 && State < HunterState.Chase && rng.Chance(0.45f)) { Escape(by.pose.head, 4); return; } if (SeesPoint(by.pose.head, 20) && me.blind <= 0) { k.seen = now; Target = by.index; react = 0.25f; if (State != HunterState.Attack) Go(HunterState.Chase); } else if (State < HunterState.Chase) Go(HunterState.Investigate);
        }
        /// <summary>Away from here, for so long, to a place where it can lick its wounds.</summary>
        public void Escape(Vec3 from, float seconds) { errand = null; lead = from; Target = -1; Go(HunterState.Retreat); patience = seconds; dodge = seconds; }
        /// <summary>It can neither see nor smell: whoever was in front of it might be anywhere.</summary>
        public void Lose() { Target = -1; foreach (Memory k in minds) { k.seen = Math.Min(k.seen, now - 5); k.awareness = 0; k.visible = false; } if (State == HunterState.Chase || State == HunterState.Attack) BeginSearch(me.pose.head, 2); }
        public override void Knocked(Vec3 push) { if (me.act == Act.Stunned) { body.Stop(); Go(HunterState.Recover); } }
    }

    public sealed partial class Match { public readonly Pack pack = new Pack(); }
}
