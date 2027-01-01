using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    public struct Noise { public Vec3 position; public float radius, time; public int actor; public bool lure; }

    /// <summary>What a match says about itself afterwards. The numbers to balance by.</summary>
    public sealed class MatchReport
    {
        public float length, firstInfection = -1, extractionAt = -1; public int survivors, escaped, infections, rescues, downs, disconnects, kills; public bool outbreak;
        public readonly List<(TaskKind kind, float at)> tasks = new List<(TaskKind, float)>(); public readonly int[] classes = new int[(int)Creature.Origin + 1]; public readonly Dictionary<string, int> used = new Dictionary<string, int>(); public readonly List<string> eventsRun = new List<string>();
        public void Use(string what) { used.TryGetValue(what, out int n); used[what] = n + 1; }
    }

    /// <summary>
    /// The match itself, as the host runs it. Players and bots only ask (Apply, SetPose); this decides what comes of it, writes it into the
    /// state and announces it as events. No part of it knows about headsets, networks or graphics.
    /// </summary>
    public sealed partial class Match
    {
        public readonly MatchState state = new MatchState(); public readonly MatchRules rules; public readonly Balance balance; public readonly MatchWorld place; public readonly LevelDef level;
        public readonly List<GameEvent> events = new List<GameEvent>(64); public readonly List<Noise> noises = new List<Noise>(64); public readonly MatchReport report = new MatchReport();
        public readonly Brain[] brains = new Brain[MatchState.Actors];
        /// <summary>Seconds since the host started this match. Clients name moments by it.</summary>
        public float time; public Rng rng; public bool Over => state.phase == MatchPhase.Results;
        public Actor[] Actors => state.actors;
        CollisionWorld W => place.world;

        public Match(MatchRules rules, Balance balance = null, uint seed = 1)
        {
            this.rules = rules; rules.Clean(); this.balance = balance ?? new Balance(); level = Levels.Get(rules.level); place = new MatchWorld(level, MatchWorld.Graph(rules.level));
            state.level = rules.level; state.mode = rules.mode; state.seed = seed; state.Fit(level.devices.Count); rng = new Rng(seed);
        }

        // ---- who is in it

        public Actor Join(int slot, string name, bool bot, uint look = 0, ushort head = 0, ushort back = 0)
        {
            Actor a = state.actors[slot]; a.used = true; a.bot = bot; a.connected = !bot; a.name = name; a.look = look; a.lookHead = head; a.lookBack = back; a.life = Life.Out; a.team = Team.None; return a;
        }

        /// <summary>A player has gone. A bot keeps the body going, so that nobody else's match is spoiled.</summary>
        public void Drop(int slot) { Actor a = state.actors[slot]; if (!a.used || !a.connected) return; a.connected = false; a.away = 0; report.disconnects++; GiveBrain(a); }
        public void Return(int slot) { Actor a = state.actors[slot]; a.connected = true; a.bot = false; brains[slot] = null; a.warp++; a.warpTo = a.pose.head; a.warpYaw = a.pose.headRot.Yaw; }

        void GiveBrain(Actor a) { brains[a.index] = rules.Seek ? (a.team == Team.Infected ? new SeekerBrain(this, a) : (Brain)new HiderBrain(this, a)) : a.team == Team.Infected ? new HunterBrain(this, a) : (Brain)new SurvivorBrain(this, a); }

        /// <summary>Everybody takes their place. alphas: the slots of the first infected.</summary>
        public void Begin(IList<int> alphas)
        {
            state.phase = MatchPhase.HeadStart; state.clock = rules.length; state.phaseTime = rules.Seek ? balance.seek.Hiding(rules.seek) : rules.mode >= GameMode.Training ? 0 : balance.headStart; state.goal = (byte)rules.tasks; state.finished = 0; time = 0;
            Prepare(); place.Follow(state, true);
            List<Spot> wake = level.Spots(SpotKind.Survivor), cell = level.Spots(SpotKind.Alpha); rng.Shuffle(wake); int s = 0, c = 0;
            foreach (Actor a in state.actors)
            {
                if (!a.used) continue; bool alpha = alphas.Contains(a.index), masked = alpha && rules.Seek && rules.seek == SeekKind.Secret; Spot spot = alpha && !masked && cell.Count > 0 ? cell[c++ % cell.Count] : wake[s++ % wake.Count];
                a.team = alpha ? Team.Infected : Team.Survivor; a.alpha = alpha; a.life = Life.Active; a.health = balance.health; a.infection = 0; a.creature = Creature.None; a.chooses = alpha; a.downs = 0; a.timer = 0;
                Warp(a, spot.position.WithY(level.rooms[spot.room].box.min.y + Math.Max(0.85f, spot.position.y - level.rooms[spot.room].box.min.y)), spot.yaw);
                if (alpha && !masked) { a.creature = DefaultCreature(a); a.chooses = true; } if (masked) a.chooses = false; Fresh(a); a.mana = ArtInfo.Mana(a.mage); if (rules.spells && a.Survivor) a.hip[1] = (ItemKind.Staff, 100);
                if (solo == null) Say(EventKind.RoleReveal, a.index, -1, a.pose.head, alpha ? 1 : 0, 0, a.index);
                if (a.bot) GiveBrain(a);
            }
            if (Magic) TeachBots(); solo?.Begin(); solo?.Return(); SetCarts(); report.survivors = state.Count(a => a.Survivor); Say(EventKind.Phase, -1, -1, Vec3.Zero, (int)state.phase);
        }

        public void Warp(Actor a, Vec3 to, float yaw)
        {
            a.pose = Pose.At(to, yaw); a.warp++; a.warpTo = to; a.warpYaw = Mathx.WrapAngle(yaw); a.history.Clear(); brains[a.index]?.Placed(to, yaw);
        }

        public void Say(EventKind k, int actor = -1, int target = -1, Vec3 at = default, float value = 0, int extra = 0, int audience = -1)
        { var e = new GameEvent { kind = k, actor = actor, target = target, position = at, value = value, extra = extra, audience = audience }; events.Add(e); solo?.Saw(e); }

        /// <summary>Goes on from a copy of the state: the host is gone and this device has taken over. What only the host knew is made up anew.</summary>
        public void Adopt(MatchState from, float at, Pose[] poses)
        {
            Wire w = Wire.Writer(8192); for (int i = 0; i < from.RecordCount; i++) from.Record(i, w); Wire r = Wire.Reader(w.ToArray()); for (int i = 0; i < state.RecordCount; i++) state.Record(i, r); time = at;
            foreach (Actor a in state.actors)
            {
                if (!a.used) continue; if (poses[a.index].IsFinite && level.bounds.Contains(poses[a.index].head, 6)) a.pose = poses[a.index]; else a.pose = Pose.At(a.warpTo, a.warpYaw); a.act = Act.None; if (!a.bot) a.connected = false;
                if (a.InPlay) { GiveBrain(a); brains[a.index].Placed(a.pose.head, a.pose.headRot.Yaw); } if (a.index >= MatchState.Players) { breached = a.index; breachLeft = 20; }
            }
            foreach (Item i in state.items) { i.home = i.position; i.asleep = i.where != ItemWhere.World; if (i.where != ItemWhere.Socket) continue; float near = 0.5f; for (int d = 0; d < level.devices.Count; d++) { float far = Vec3.Distance(level.devices[d].position, i.position); if (level.devices[d].kind == DeviceKind.Socket && far < near) { near = far; i.socket = d; } } if (i.socket >= 0) state.devices[i.socket].item = i.index; }
            if (rules.Seek) { AdoptSeek(); return; } if (state.extraction < 0) state.extraction = rng.Range(0, level.extractions.Count); if (rules.mode == GameMode.Blackout || state.power != 0) darkZones = (byte)~state.power; else outage = 15; if (state.flood > 0.2f) flooding = 10; nextEvent = 40; if (state.doorsOpen) { DeviceNow d = state.devices[level.extractions[state.extraction].door]; d.goal = 1; d.rate = 0.5f; }
            report.survivors = 0; foreach (Actor a in state.actors) if (a.used && !a.alpha && a.index < MatchState.Players) report.survivors++; place.Follow(state, true);
        }

        // ---- where bodies are

        /// <summary>A player's own report of where the body is. Believed only as far as arms can carry it.</summary>
        /// <returns>false if it was not believed: the client must go back to where the host has it.</returns>
        public bool SetPose(int slot, in Pose p, byte warp, float dt)
        {
            Actor a = state.actors[slot]; if (!a.used || warp != a.warp || !p.IsFinite) return true; if (!a.InPlay) { a.pose = p; return true; }      // who is out may look from where they like
            float step = Vec3.Distance(p.head, a.pose.head), most = 13.5f * Mathx.Clamp(dt, 0.02f, 0.5f) + 0.35f;
            a.away = Math.Max(0, a.away - dt * 1.5f); if (step > most) a.away += step - most;
            if (a.away > 3.5f || Vec3.Distance(p.left, p.head) > 2 || Vec3.Distance(p.right, p.head) > 2 || !level.bounds.Contains(p.head, 6)) { a.away = 0; a.warp++; a.warpTo = a.pose.head; a.warpYaw = a.pose.headRot.Yaw; return false; }
            if (step > 0.5f && W.SphereCast(a.pose.head, p.head, 0.03f, out Hit h, ColliderFlags.Moving | ColliderFlags.Minor | ColliderFlags.SeeThrough | ColliderFlags.BigOnly) && h.solid.role == "wall") a.away += 0.8f;
            a.pose = p; return true;
        }

        // ---- time passes

        public void Step(float dt)
        {
            time += dt; for (int i = noises.Count - 1; i >= 0; i--) if (time - noises[i].time > 0.5f) noises.RemoveAt(i);
            foreach (Actor a in state.actors) if (a.used && brains[a.index] != null && a.life != Life.Escaped && a.life != Life.Out && !Over) brains[a.index].Think(dt);
            foreach (Actor a in state.actors) if (a.used) { a.history.Add(time, a.pose); if (a.InPlay) Live(a, dt); }
            StepDevices(dt); StepItems(dt); StepShots(dt); StepBolts(dt); StepArts(dt); StepHazards(dt);
            if (rules.Seek) StepSeek(dt); else if (state.phase == MatchPhase.Hunt || state.phase == MatchPhase.Extraction) { StepKnowledge(); StepTasks(dt); if (rules.events) StepDirector(dt); }
            StepPhase(dt); place.Follow(state);
        }

        void StepPhase(float dt)
        {
            state.phaseTime = Math.Max(0, state.phaseTime - dt);
            switch (state.phase)
            {
                case MatchPhase.HeadStart:
                    if (state.phaseTime <= 0) { state.phase = MatchPhase.Hunt; if (solo == null) OpenChamber(); Say(EventKind.Phase, -1, -1, Vec3.Zero, (int)state.phase); if (rules.mode == GameMode.Hunt) BeginExtraction(true); }
                    break;
                case MatchPhase.Hunt: case MatchPhase.Extraction:
                    if (rules.mode == GameMode.Training) { StepTraining(dt); break; } if (solo != null) { solo.Step(dt); break; } if (rules.Seek) { StepSeekClock(dt); break; }
                    float before = state.clock; state.clock = Math.Max(0, state.clock - dt); foreach (int mark in new[] { 180, 60, 30, 10 }) if (before > mark && state.clock <= mark) Say(EventKind.TimeWarning, -1, -1, Vec3.Zero, mark);
                    if (state.phase == MatchPhase.Extraction) StepExtraction(dt);
                    if (state.clock <= 0) { foreach (Actor a in state.actors) if (a.used && a.Survivor && a.InPlay) { a.life = Life.Out; } Finish(); break; }
                    int left = state.Count(a => a.Survivor && a.InPlay); if (left == 0) Finish();
                    else if (left == 1 && !lastSaid && report.survivors > 1) { lastSaid = true; Actor last = Array.Find(state.actors, a => a.used && a.Survivor && a.InPlay); Say(EventKind.LastSurvivor, last.index, -1, last.pose.head); }
                    break;
            }
        }
        bool lastSaid;

        /// <summary>It is over for somebody who plays alone.</summary>
        public void FinishSolo() => Finish();
        void Finish()
        {
            if (state.phase == MatchPhase.Results) return; report.length = rules.length - state.clock; report.escaped = state.Count(a => a.life == Life.Escaped); report.outbreak = report.escaped == 0;
            foreach (Actor a in state.actors) if (a.used && a.index < MatchState.Players) { report.rescues += a.rescues; report.infections += a.infections; if (a.creature != Creature.None) report.classes[(int)a.creature]++; }
            state.phase = MatchPhase.Results; state.phaseTime = balance.resultsTime; Say(EventKind.Phase, -1, -1, Vec3.Zero, (int)state.phase, report.escaped);
        }

        // ---- bodies

        void Live(Actor a, float dt)
        {
            float Cool(float v) => Math.Max(0, v - dt);
            a.cool0 = Cool(a.cool0); a.cool1 = Cool(a.cool1); a.cool2 = Cool(a.cool2); a.cool3 = Cool(a.cool3); a.slow = Cool(a.slow); a.marked = Cool(a.marked); a.deaf = Cool(a.deaf); a.immune = Cool(a.immune); a.lastStrike += dt; a.lastSwing += dt; a.blind = Cool(a.blind); a.sinceNoise += dt; a.alive += dt;
            float speed = a.pose.velocity.Length; a.still = speed < 0.4f ? a.still + dt : 0;
            // Everybody makes as much noise as the way they move deserves. Worked out here, so that nobody can leave it out.
            a.breath -= dt; float loud = 0; if (a.Up && speed > 1.1f && !a.pose.Has(32)) loud = Mathx.Clamp01((speed - 0.9f) / 4.2f) * StepLoudness(a);
            if (a.Up && a.pose.Has(32)) loud = Mathx.Clamp01((speed - 0.8f) / 3) * 0.7f; if (a.Survivor && a.Has(Upgrade.LongLimbs)) loud *= 1; if (a.Infected && a.Has(Upgrade.LongLimbs)) loud *= 1.3f; if (a.creature == Creature.Brute) loud *= 1.6f; if (a.creature == Creature.Stalker) loud *= 0.6f; if (solo != null && a == solo.me) loud *= solo.Quiet; if (a.doing == Knack.Quiet) loud *= balance.seek.quietLoud;
            a.noise = Mathx.MoveTowards(a.noise, Math.Min(1, Math.Max(loud, a.sinceNoise < 0.6f ? lastLoud[a.index] : 0)), dt * 3);
            if (loud > 0.08f && a.breath <= 0) { a.breath = 0.34f; MakeNoise(a.pose.head, loud * balance.noiseStep, a.index, false); }
            if (a.life == Life.Active && a.Survivor && a.health < 45 && (a.coughs -= dt) < 0) { a.coughs = rng.Range(2.4f, 4); MakeNoise(a.pose.head, balance.noiseWounded, a.index); Say(EventKind.Noise, a.index, -1, a.pose.head, 1); }
            StepMage(a, dt); StepAct(a, dt);
            if (a.life == Life.Dying) StepDying(a, dt); else if (a.life == Life.Downed) StepDowned(a, dt); else if (a.life == Life.Turning) StepTurning(a, dt); else if (a.Survivor) StepSurvivor(a, dt); else StepCreature(a, dt);
        }
        readonly float[] lastLoud = new float[MatchState.Actors];

        float StepLoudness(Actor a) { if (!W.SphereCast(a.pose.head, a.pose.head + Vec3.Down * 1.6f, 0.05f, out Hit h, ColliderFlags.Minor)) return 0.35f; return W.Surface(h.solid.surface).loudness * (a.pose.Has(64) ? 0.5f : 1); }

        /// <summary>Something can be heard. radius: how far a normal ear hears it, in metres of open corridor.</summary>
        public void MakeNoise(Vec3 at, float radius, int actor, bool lure = false)
        {
            if (radius < 0.5f) return; noises.Add(new Noise { position = at, radius = radius, actor = actor, time = time, lure = lure });
            if (actor >= 0) { state.actors[actor].sinceNoise = 0; lastLoud[actor] = Mathx.Clamp01(radius / 24); }
        }

        void StepSurvivor(Actor a, float dt)
        {
            a.rested += dt; if (a.rested > balance.healAfter && a.health < balance.healTo) a.health += balance.heal * dt;
            if (a.infection > 0) { a.infection = Math.Max(0, a.infection - balance.infectionFade * dt); if (a.infection >= balance.infectionTurns) { a.infection = 0.7f; Down(a, a.spores); return; } }
            if (state.doorsOpen && state.extraction >= 0)
            {
                Box b = level.extractions[state.extraction].inside; bool inside = b.Contains(a.pose.head, -0.05f); a.secured = inside ? a.secured + dt : 0;
                if (a.secured >= balance.secureTime) { a.life = Life.Escaped; a.escapes++; Lore(a, 150); DropAll(a); Say(EventKind.Escaped, a.index, -1, a.pose.head); }
            }
        }

        void StepDowned(Actor a, float dt)
        {
            if (solo != null && a == solo.me) return;
            int helpers = 0; float rate = 0, feed = 1; int first = -1;
            foreach (Actor h in state.actors)
            {
                if (!h.Up || h == a || helping[h.index] != a.index || time - helpedAt[h.index] > 0.45f || Vec3.Distance(h.pose.Chest, a.pose.Chest) > 1.9f) continue;
                if (h.Survivor) { helpers++; if (helpers <= 2) rate += (helpHands[h.index] > 1 ? balance.rescueTwoHands : 1) * (Carries(h, ItemKind.Medkit) >= 0 ? balance.rescueMedkit : 1); if (first < 0) first = h.index; }
                else feed = balance.feedSpeed;
            }
            a.rescuer = first; if (rate > 0) { a.rescue += rate * dt / balance.rescueTime; if (a.rescue >= 1) { Rescue(a, state.actors[first], balance.rescuedHealth); return; } } else a.rescue = Math.Max(0, a.rescue - dt * 0.12f);
            bool hope = false; foreach (Actor s in state.actors) if (s.Up && s.Survivor && s != a) hope = true; if (!hope) feed *= 2.5f;
            if (rate <= 0) a.timer -= dt * feed * (0.6f + 0.4f * rules.infectionSpeed); else a.timer -= dt * 0.15f; if (a.timer <= 0 && solo == null) Turn(a);
        }
        readonly int[] helping = new int[MatchState.Actors], helpHands = new int[MatchState.Actors]; readonly float[] helpedAt = new float[MatchState.Actors];

        void Rescue(Actor a, Actor by, float health)
        {
            a.life = Life.Active; a.health = health; a.infection *= 0.4f; a.rescue = 0; a.rescuer = -1; a.timer = 0; a.immune = 2; if (by != null && by != a) { by.rescues++; Lore(by, 40); int kit = Carries(by, ItemKind.Medkit); if (kit >= 0) Spend(state.items[kit]); }
            Say(EventKind.Rescued, a.index, by?.index ?? -1, a.pose.head);
        }

        /// <summary>Somebody is struck.</summary>
        public bool Hurt(Actor a, Actor by, float damage, Vec3 push, bool down = true)
        {
            if (!a.Up || !a.Survivor || a.immune > 0 || state.phase == MatchPhase.HeadStart || rules.Seek || Warded(a, by)) return false; if (solo != null) { if (a == solo.me) { if (solo.Shielded) return false; damage *= solo.Guard; } else if (!solo.Exposed(a)) return false; } if (by != null && by.slow > 0 && by.flashed > 0) damage *= 0.5f;
            damage = Shielded_(a, by, damage); if (damage <= 0) { a.immune = Math.Max(a.immune, 0.3f); return false; } a.health -= damage; a.rested = 0; a.immune = balance.strikeImmunity; if (by != null) { by.hits++; Earn(by, balance.pointsHit); a.downedBy = by.index; }
            Say(EventKind.Hurt, a.index, by?.index ?? -1, a.pose.Chest, damage); if (push.SqrLength > 0.1f) Say(EventKind.Knocked, a.index, by?.index ?? -1, push, damage, 0, a.index); brains[a.index]?.Knocked(push);
            MakeNoise(a.pose.head, balance.noiseVoice * 0.7f, a.index); if (a.health <= 0) { a.health = 0; Down(a, by?.index ?? -1); } return true;
        }

        void Down(Actor a, int by)
        {
            if (!a.Up || !a.Survivor || Rises(a)) return; if (by >= 0) { Actor b = state.actors[by]; b.downsMade++; Earn(b, balance.pointsDown); a.downedBy = by; } DropAll(a); a.downs++; report.downs++; a.act = Act.None; if (solo != null) { solo.Fell(a, by); return; }
            if (!rules.rescues || a.downs > balance.maxDowns) { Say(EventKind.Downed, a.index, by, a.pose.head); Turn(a); return; }
            a.life = Life.Downed; a.timer = balance.bleed; a.rescue = 0; Say(EventKind.Downed, a.index, by, a.pose.head); MakeNoise(a.pose.head, balance.noiseVoice, a.index);
        }

        /// <summary>The infection has won. The body changes, and changes sides.</summary>
        void Turn(Actor a)
        {
            if (a.downedBy >= 0 && state.actors[a.downedBy].Infected) { Actor b = state.actors[a.downedBy]; b.infections++; Earn(b, balance.pointsInfect); } if (report.firstInfection < 0) report.firstInfection = rules.length - state.clock;
            DropAll(a); a.life = Life.Turning; a.team = Team.Infected; a.wand = a.weaving = 0; a.guise = 0; a.shieldLeft = a.divineLeft = a.wingsLeft = a.godLeft = a.phoenixLeft = 0; a.timer = balance.turning; a.infection = 1; Empty(a); a.creature = DefaultCreature(a); a.chooses = true; a.act = Act.None; a.rescue = 0; a.rescuer = -1; a.points = 0; a.upgrades = 0; a.picks = 0;
            Say(EventKind.Infected, a.index, a.downedBy, a.pose.head); MakeNoise(a.pose.head, 26, -1);
        }

        /// <summary>What hung on it falls to the ground, for whoever comes after.</summary>
        void Empty(Actor a) { for (int i = 0; i < 2; i++) if (a.hip[i].kind != ItemKind.None) { Spawn(a.hip[i].kind, a.pose.Chest, i * 2, a.hip[i].charge); a.hip[i] = (ItemKind.None, 0); } for (int i = 0; i < a.ammo.Length; i++) { if (a.ammo[i] > 0) Spawn(Weapon.ItemOf((Ammo)i), a.pose.Chest + new Vec3(i * 0.05f, 0, 0), i, a.ammo[i]); a.ammo[i] = 0; } foreach (Item it in state.items) if (it.where == ItemWhere.World && it.home == a.pose.Chest) it.asleep = false; }

        void StepTurning(Actor a, float dt)
        {
            a.timer -= dt; if (a.timer > 0) return; a.life = Life.Active; a.timer = 0; Mend(a); if (rules.Seek) Fresh(a); a.chooses = false; a.slow = 0; a.lastStrike = -balance.grace + balance.Of(a.creature).strikeEvery; if (a.bot || !a.connected) GiveBrain(a);
            Say(EventKind.Transformed, a.index, -1, a.pose.head, (int)a.creature);
        }

        /// <summary>The kind there are fewest of. A player can pick another while the change goes on.</summary>
        Creature DefaultCreature(Actor a)
        {
            Creature best = Creature.Stalker; float least = 99;
            for (Creature c = Creature.Stalker; c <= Creature.Spore; c++) { if (!rules.Allows(c)) continue; float n = state.Count(o => o != a && o.Infected && o.creature == c) + rng.Value() * 0.8f; if (n < least) { least = n; best = c; } }
            return best;
        }

        void Earn(Actor a, int points)
        {
            if (!a.Infected || !rules.abilities || rules.Seek) return; int before = a.points; a.points = (ushort)Math.Min(60000, a.points + points);
            for (int i = 0; i < balance.upgradeAt.Length; i++) if (before < balance.upgradeAt[i] && a.points >= balance.upgradeAt[i]) Say(EventKind.Awarded, a.index, -1, a.pose.head, i, 0, a.index);
        }

        // ---- requests

        public void Apply(int slot, in Command c)
        {
            Actor a = state.actors[slot]; if (!a.used || c.hand < 0 || c.hand > 1 || !c.position.IsFinite || !c.direction.IsFinite) return;
            switch (c.kind)
            {
                case CommandKind.Class: if (a.chooses && c.value >= 1 && c.value <= 4 && rules.Allows((Creature)(int)c.value) && (a.life == Life.Turning || a.alpha && state.phase == MatchPhase.HeadStart)) { a.creature = (Creature)(int)c.value; Say(EventKind.ClassChosen, a.index, -1, a.pose.head, c.value); } return;
                case CommandKind.Upgrade: Improve(a, (int)c.value); return;
                case CommandKind.Voice: if (rules.voiceNoise && a.Up && a.Survivor && c.value > 0.2f) MakeNoise(a.pose.head, Mathx.Clamp01(c.value) * balance.noiseVoice, a.index); return;
                case CommandKind.Ping: a.ping = (byte)Mathx.Clamp(c.value / 4, 0, 255); return;
            }
            if (!a.Up || a.act == Act.Stunned) return;
            switch (c.kind)
            {
                case CommandKind.Take: TakeItem(a, c.target, c.hand); break;
                case CommandKind.Drop: Release(a, c.hand, Vec3.Zero, false); break;
                case CommandKind.Throw: Release(a, c.hand, c.direction, true); break;
                case CommandKind.Use: UseItem(a, c.hand, c.target, c.value, c.position); break;
                case CommandKind.Plug: Plug(a, c.hand, c.target); break;
                case CommandKind.Grip: GripDevice(a, c.target, c.hand); break;
                case CommandKind.Turn: TurnDevice(a, c.target, c.value); break;
                case CommandKind.Ungrip: LetGoDevice(a, c.target); break;
                case CommandKind.Hit: HitDevice(a, c.hand, c.target, c.value, c.position); break;
                case CommandKind.Swing: SwingAt(a, c.hand, c.target, c.position, c.direction, c.time * 0.001f); break; case CommandKind.Fire: FireAt(a, c.hand, c.position, c.direction, c.time * 0.001f); break; case CommandKind.Breech: Breech(a, c.hand, c.value > 0.5f); break;
                case CommandKind.Round: TakeRound(a, c.hand, c.target); break; case CommandKind.Load: Load(a, c.hand); break; case CommandKind.Stow: Stow(a, c.hand); break; case CommandKind.Draw: Draw(a, c.hand, c.target); break;
                case CommandKind.Wand: WandAt(a, c.hand, c.target); break; case CommandKind.Art: Weave_(a, c.hand, c.target, c.position, c.direction); break; case CommandKind.ArtAim: AimArt(a, c.position, c.direction); break;
                case CommandKind.Strike: if (rules.Seek) TagAt(a, c.hand, c.target, c.time * 0.001f); else StrikeAt(a, c.hand, c.target, c.time * 0.001f); break;
                case CommandKind.Charge: if (!rules.Seek) WindUp(a, c.target, c.value > 0.5f, c.direction); break;
                case CommandKind.Ability: if (rules.Seek) UseKnack(a, c.target, c.direction); else Unleash(a, c.target, c.direction, c.position); break;
                case CommandKind.Rescue: if (c.target >= 0 && c.target < state.actors.Length && state.actors[c.target].life == Life.Downed) { if (helping[slot] != c.target) helpHands[slot] = 1; helping[slot] = c.target; helpHands[slot] = c.value > 1.5f ? 2 : 1; helpedAt[slot] = time; } break;
                case CommandKind.Noise: MakeNoise(a.pose.head, Mathx.Clamp(c.value, 0, 12), a.index); break;
                case CommandKind.Knock: MakeNoise(a.pose.Hand(c.hand), 14, a.index, true); Say(EventKind.Noise, a.index, -1, a.pose.Hand(c.hand), 2); break;
            }
        }
    }
}
