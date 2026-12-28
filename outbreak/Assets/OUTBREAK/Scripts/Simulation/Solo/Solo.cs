using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>Something that is said: by whom, the name of its recording ("" = only words), and from where.</summary>
    public struct Speech { public string clip, text, who; public Func<Vec3> at; public float after; public bool urgent; }
    /// <summary>A sound that nobody in the match made: the building, or something in it that is not to be seen yet.</summary>
    public struct Cue { public string sound; public Vec3 at; public float loud, range, pitch, delay; }
    public enum Outcome : byte { None, Won, Caught, Left }

    /// <summary>What somebody starts with: which run, how hard, and what they bring.</summary>
    public sealed class SoloPlan
    {
        public GameMode mode = GameMode.Story; public string level = "ward"; public int mission; public Difficulty difficulty = Difficulty.Normal; public SoloSave save = new SoloSave(); public Checkpoint from; public Contract contract; public int arena; public uint seed = 1;
        /// <summary>Leaves the career alone: for tests.</summary>
        public bool plus;
        public Solo Attach(Match m) { Solo s = mode == GameMode.Expedition ? new Expedition(m, this) : mode == GameMode.Refuge ? new Refuge(m, this) : mode == GameMode.LastStand ? (Solo)new LastStand(m, this) : new Story(m, this); m.solo = s; return s; }
    }

    /// <summary>
    /// One person against the site. It sits on the same match that eight people play, with the same bodies, doors and creatures, but it tells that
    /// match what happens next: orders, encounters, what lies about, when it is over. It needs nobody else and no network.
    /// </summary>
    public abstract partial class Solo
    {
        public readonly Match m; public readonly SoloPlan plan; public readonly SoloSave save; public readonly Hardness hard; public readonly Director director; public readonly LevelDef level; protected MatchState S => m.state; public Rng rng;
        /// <summary>The player.</summary>
        public Actor me { get; private set; }
        /// <summary>What there is to do now, and a second line that helps.</summary>
        public string Order { get; protected set; } = ""; public string Help { get; protected set; } = ""; /// <summary>Where that is, if it is a place and not a machine.</summary>
        public Vec3? Mark { get; protected set; } /// <summary>What has to be put down there, if anything.</summary>
        public ItemKind Brings { get; protected set; } public float Progress { get; protected set; } = -1;
        public Outcome Result { get; protected set; } public string Reason { get; protected set; } = ""; public float Since { get; private set; }
        public readonly Queue<Speech> speeches = new Queue<Speech>(); public readonly Queue<Cue> cues = new Queue<Cue>(); /// <summary>Short lines for the player: what was found, what was learned.</summary>
        public readonly Queue<(string text, string icon)> news = new Queue<(string, string)>(); readonly List<GameEvent> inbox = new List<GameEvent>(), read = new List<GameEvent>();
        public float Time => clock; protected float clock; public int Caught { get; protected set; } public int Noticed { get; protected set; } public int Used { get; protected set; } public int Recoveries { get; protected set; }
        /// <summary>Set when something was written into the save that must not be lost.</summary>
        public bool wantsSave;

        protected Solo(Match m, SoloPlan plan) { this.m = m; this.plan = plan; save = plan.save; book = save.book; hard = Hardness.Of(plan.difficulty); level = m.level; rng = new Rng(m.state.seed ^ 0x5010u); director = new Director(this); }

        // ---- the match calls these

        /// <summary>The place is empty: doors, light, what lies about.</summary>
        public virtual void Prepare() { S.power = 0xFF; S.extraction = -1; S.goal = 0; S.taskCount = 1; TaskNow t = S.tasks[0]; t.kind = TaskKind.Story; t.open = true; t.done = false; t.d0 = t.d1 = t.d2 = 0xFFFF; }
        /// <summary>The player stands where they begin.</summary>
        public virtual void Begin() { me = Array.Find(m.Actors, a => a.used && a.connected && a.index < MatchState.Players) ?? m.Actors[0]; me.team = Team.Survivor; me.life = Life.Active; me.alpha = me.chooses = false; Recoveries = hard.recoveries + save.Rank(Skill.Recovery); if (save.book.Open) { save.book.Back(); save.book.Done(); } }
        public void Saw(in GameEvent e) => inbox.Add(e);
        public void Step(float dt)
        {
            Since += dt; if (Result != Outcome.None) { Over(dt); return; } clock += dt; book.clock += dt; S.clock = Math.Min(clock, 600); read.Clear(); read.AddRange(inbox); inbox.Clear(); foreach (GameEvent e in read) Happened(e); Keep(dt); Machines(); Body(dt); Ability(dt); Beasts(dt); if (people.Count > 0) Notice_(dt); Large(dt); if (me.life == Life.Active) director.Step(dt); Ticks(); Run(dt);
        }
        protected abstract void Run(float dt); protected virtual void Ticks() { }
        protected virtual void Over(float dt) { }

        protected virtual void Happened(in GameEvent e)
        {
            Witness(e);
            switch (e.kind)
            {
                case EventKind.ItemUsed: case EventKind.Injected: case EventKind.Bandaged: if (e.actor == me.index) { Used++; save.Count(SoloStat.Used); } break;
                case EventKind.Wounded: if (e.actor >= 0 && e.target == me.index) Brain(m.Actors[e.actor])?.Suffered((Harm)(e.extra >> 4), e.value); break;
                case EventKind.Stunned: if (e.actor >= 0 && m.Actors[e.actor].Infected) { save.stunned[Beast.Index(m.Actors[e.actor])]++; save.Count(SoloStat.Stunned); Learn(m.Actors[e.actor], Insight.Weakness); director.Beaten(m.Actors[e.actor]); if (e.target == me.index) Brain(m.Actors[e.actor])?.WasStunned(); } break;
                case EventKind.Died: if (e.actor >= 0) { Actor d = m.Actors[e.actor]; Slain(d, e.target); if (d.Kin == Variant.Spawn) { save.xp += 5; break; } save.Count(SoloStat.Killed); if (e.target == me.index && ++slain == 2) Watched("v_killed", 6); save.xp += 40 + (int)m.balance.Of(d).tough / 4; Learn(d, Insight.Biology); director.Killed(d); } break;
                case EventKind.Interrupted: if (e.actor >= 0) Learn(m.Actors[e.actor], Insight.Weakness); break;
                case EventKind.PounceGo: case EventKind.Scream: case EventKind.Slam: case EventKind.ChargeGo: case EventKind.SporeBurst: if (e.actor >= 0 && m.Actors[e.actor].Infected && Vec3.Distance(m.Actors[e.actor].pose.head, me.pose.head) < 14) Learn(m.Actors[e.actor], Insight.Strength); break;
            }
        }
        protected void Learn(Actor a, Insight i) { if (a.variant == 0) { Learn(a.creature, i); return; } int k = Beast.Index(a); if (save.Learn(k, i)) { news.Enqueue((Beast.All[k].name + ": " + Beast.InsightName(i) + " recorded", "bio")); save.xp += 40; wantsSave = true; } }
        /// <summary>One of a kind of its own has been opened further than before: some of them do not take that quietly.</summary>
        public virtual void Opened(Actor v, float before, Harm harm)
        {
            if (boss != null && v == boss.Body) { boss.Hurt(before); return; } if (v.Kin != Variant.Splitter || v.burn > 0 || harm == Harm.Fire) return; int n = 0; if (before > 66 && v.health <= 66) n++; if (before > 33 && v.health <= 33) n++; if (before > 0 && v.health <= 0) n++; for (int i = 0; i < n; i++) Spill(v, 1 + i * 2.1f + v.health);
        }
        void Spill(Actor v, float turn)
        {
            int free = 0; foreach (Actor o in m.Actors) if (!o.used) free++; if (free < 2) return; Vec3 to = v.pose.head + new Vec3((float)Math.Cos(turn), -0.2f, (float)Math.Sin(turn)) * 0.8f; int at = m.place.nav.Nearest(to, 1.6f, 1.2f, 2.5f); if (at < 0) return; Actor a = Release(Creature.Stalker, m.place.nav.nodes[at].position, turn, false, Variant.Spawn); if (a == null) return; HunterBrain from = Brain(v), h = Brain(a); if (h != null) { h.Grounds = from?.Grounds; if (me.Up) h.Set(me); } Learn(v, Insight.Strength); Sound("flesh", v.pose.head, 0.9f, 24, 1.2f); m.Say(EventKind.SporeBurst, a.index, -1, v.pose.Chest, 0.5f);
        }
        static readonly string[] said = { "mimic", "radio_wrong", "mimic", "steps_far", "mimic", "drop" };
        /// <summary>Something that has listened repeats what it has heard.</summary>
        public void Lure(Vec3 at, int n) { string s = said[n % said.Length]; if (s == "mimic" && n % 4 == 3) s = "door"; Sound(s, at, 0.85f, 34, rng.Range(0.95f, 1.05f)); }
        protected void Learn(Creature c, Insight i) { if (save.Learn(c, i)) { news.Enqueue((Beast.Of(c).name + ": " + Beast.InsightName(i) + " recorded", "bio")); save.xp += 40; wantsSave = true; } }
        public void News(string text, string icon = "note") => news.Enqueue((text, icon));

        // ---- the body of somebody who is alone

        public float Guard => hard.damage * (1 - 0.08f * save.Rank(Skill.Skin)); float getUp, shielded; public float GetUp => getUp;
        /// <summary>How much a blow of the player does, how much more the creatures stand on the harder settings, and whether this one can die at all.</summary>
        public float Might => 1 + 0.05f * save.Rank(Skill.Hands); public float Toughness => 0.55f + 0.5f * hard.damage; public virtual bool MayDie(Actor a) => a.creature != Creature.Origin;
        /// <summary>Ammunition has been gathered.</summary>
        public void Gathered(Item it) { News("+" + Math.Max(1, (int)it.charge) + " " + Weapon.NameOf(Weapon.AmmoOf(it.kind)).ToLowerInvariant(), "cell"); if (it.charge <= 1 || me.ammo[(int)Weapon.AmmoOf(it.kind)] == 0) Took(it); }
        public float InfectionPace => hard.infection * (1 - 0.18f * save.Rank(Skill.Resistance)) * (Running(SoloAbility.Resistant) ? 0 : 1);

        /// <summary>The player is down. They were like this before, and it left them lying: something in them is known to it.</summary>
        public void Fell(Actor a, int by)
        {
            if (a != me) { NpcFell(a, by); return; } Caught++; save.Count(SoloStat.Caught); if (by >= 0) Brain(m.Actors[by])?.Had(); if (by >= 0) save.met[Beast.Index(m.Actors[by])]++; m.Say(EventKind.Downed, a.index, by, a.pose.head); director.Fell();
            if (Recoveries <= 0) { End(Outcome.Caught, by >= 0 ? Beast.All[Beast.Index(m.Actors[by])].caught : a.infection > 0.6f ? "The infection was quicker." : "You did not get up."); return; }
            Recoveries--; a.life = Life.Downed; a.timer = 22; a.rescue = 0; a.downs = 0; getUp = 0; foreach (Brain b in m.brains) if (b is HunterBrain h) h.Leave(a.pose.head, 26);
        }
        void Body(float dt)
        {
            if (me.life == Life.Downed)
            {
                a_timer(dt); bool both = me.pose.Has(1) && me.pose.Has(2); getUp = both ? getUp + dt : Math.Max(0, getUp - dt * 2); me.rescue = Mathx.Clamp01(getUp / 2.6f); if (getUp >= 2.6f) { me.life = Life.Active; me.health = 55; me.infection = Math.Min(0.6f, me.infection * 0.5f + 0.08f); me.rescue = 0; me.timer = 0; me.immune = 4; shielded = 6; save.Count(SoloStat.Recoveries); m.Say(EventKind.Rescued, me.index, me.index, me.pose.head); }
            }
            shielded = Math.Max(0, shielded - dt); if (save.Rank(Skill.Stamina) > 0 && me.slow > 0) me.slow = Math.Max(0, me.slow - dt); if (me.Up && me.pose.velocity.Length > 0.5f) walked += me.pose.velocity.Length * dt; if (walked > 10) { save.Count(SoloStat.Distance, 10); walked -= 10; }
        }
        float walked; void a_timer(float dt) { me.timer -= dt; if (me.timer <= 0) End(Outcome.Caught, "You did not get up."); }
        public bool Shielded => shielded > 0;
        /// <summary>Somebody the creatures go after as well.</summary>
        public bool Exposed(Actor a) { foreach (Companion c in people) if (c.Body == a) return c.exposed; return false; }
        /// <summary>What is locked in the story stays locked, whoever leans on it.</summary>
        public bool Firm(int device) => S.devices[device].Has(DeviceFlags.Locked) && !weak.Contains(device); protected readonly HashSet<int> weak = new HashSet<int>();
        /// <summary>The player was hunted and got away.</summary>
        public virtual void Escaped(float near) { GotAway(); save.Count(SoloStat.Escapes); foreach (HunterBrain h in Hunters) if (!h.passive) { save.escaped[Beast.Index(h.Body)]++; break; } save.xp += 25; }
        /// <summary>The serum has been taken.</summary>
        public virtual void Cured() { } public virtual void Pulled(string name) { } public virtual void Pressed(string name) { } /// <summary>Whether the lights may fail for a moment.</summary>
        public bool mayBlink = true;
        /// <summary>Wheels and cranks that have been turned all the way are done.</summary>
        void Machines() { for (int i = 0; i < S.devices.Length; i++) { DeviceKind k = level.devices[i].kind; if (k == DeviceKind.Breaker && S.devices[i].value > 0.9f && !S.devices[i].Has(DeviceFlags.Done) && wanted.Contains(i)) { S.devices[i].Set(DeviceFlags.Done, true); m.Say(EventKind.LeverPulled, me.index, i, level.devices[i].position); } if (k != DeviceKind.Crank && k != DeviceKind.Valve) continue; DeviceNow n = S.devices[i]; if (n.value < 0.995f || n.Has(DeviceFlags.Done)) continue; n.Set(DeviceFlags.Done, true); n.value = 1; m.Say(k == DeviceKind.Crank ? EventKind.GeneratorOn : EventKind.LeverPulled, n.holder, i, level.devices[i].position); m.MakeNoise(level.devices[i].position, k == DeviceKind.Crank ? 26 : 12, -1); } }
        protected virtual void NpcFell(Actor a, int by) { a.life = Life.Downed; a.timer = 600; a.health = 0; }

        protected virtual void End(Outcome o, string why)
        {
            if (Result != Outcome.None) return; Result = o; Reason = why; Since = 0; if (Lasting) LeaveDark(); Disperse(); book.Pass(0, true); foreach (Brain b in m.brains) if (b is HunterBrain h) h.Calm(999); if (o == Outcome.Caught) me.life = Life.Out; wantsSave = true;
        }
        public void Leave() => End(Outcome.Left, "");

        // ---- belt

        public readonly List<(ItemKind kind, byte charge)> belt = new List<(ItemKind, byte)>(); public int Pockets => 3 + save.Rank(Skill.Pockets);
        public static bool Pocketable(ItemKind k) => k >= ItemKind.Decoy && k <= ItemKind.Medkit || k == ItemKind.KeycardAmber || k == ItemKind.KeycardTeal || k == ItemKind.Bottle || k == ItemKind.Serum || k == ItemKind.Flower || k == ItemKind.Module || k >= ItemKind.SampleA && k <= ItemKind.SampleC || k >= ItemKind.ChemRed && k <= ItemKind.ChemBlue || k == ItemKind.Board;
        /// <summary>Puts what this hand holds on the belt.</summary>
        public bool Stow(int hand) { int i = me.Item(hand); if (i < 0 || belt.Count >= Pockets) return false; Item it = S.items[i]; if (!Pocketable(it.kind) || it.active) return false; belt.Add((it.kind, it.charge)); Vanish(it); return true; }
        /// <summary>Takes something from the belt into a hand.</summary>
        public bool Draw(int hand, int place) { if (place < 0 || place >= belt.Count || me.Item(hand) >= 0) return false; (ItemKind k, byte c) = belt[place]; if (!Give(hand, k, c)) return false; belt.RemoveAt(place); return true; }
        /// <summary>Hands somebody what they had with them: weapons to the hips, ammunition into the pouch, the rest onto the belt. What does not fit goes into the hands.</summary>
        protected void Equip(List<(ItemKind kind, byte charge)> kit) { foreach (var k in kit) { if (Weapon.IsAmmo(k.kind)) { int i = (int)Weapon.AmmoOf(k.kind); me.ammo[i] = (byte)Math.Min(Weapon.Most((Ammo)i), me.ammo[i] + k.charge); } else if (Weapon.Is(k.kind)) { int s = me.hip[1].kind == ItemKind.None ? 1 : me.hip[0].kind == ItemKind.None ? 0 : -1; if (s >= 0) me.hip[s] = k; else for (int h = 1; h >= 0; h--) if (me.Item(h) < 0) { Give(h, k.kind, k.charge); break; } } else if (belt.Count < Pockets) belt.Add(k); } }
        public bool Give(int hand, ItemKind k, byte charge) { Item it = m.Spawn(k, me.pose.Hand(hand), 0, charge); if (it == null) return false; it.where = ItemWhere.Held; it.holder = me.index; it.hand = hand; it.asleep = false; it.beat = Weapon.Is(k) ? 0 : m.time + 9999; me.Hold(hand, it.index); return true; }
        protected void Vanish(Item it) { if (it.holder >= 0) m.Actors[it.holder].Hold(it.hand, -1); it.where = ItemWhere.Gone; it.kind = ItemKind.None; it.holder = -1; it.active = false; it.charge = 0; it.mode = 0; }
        /// <summary>Makes something out of what was gathered. "" = done, or why not.</summary>
        public string Make(Recipe r)
        {
            if (!save.Knows(r.makes)) return "You do not know how yet."; if (!r.Can(save)) return "Something is missing."; byte c = Match.Charges(r.makes); if (r.makes == ItemKind.Stabiliser && save.Rank(Skill.Syringes) > 0) c = 2; if (belt.Count < Pockets) belt.Add((r.makes, c)); else { int h = me.item0 < 0 ? 0 : me.item1 < 0 ? 1 : -1; if (h < 0 || !Give(h, r.makes, c)) return "The belt and both hands are full."; } r.Pay(save); wantsSave = true; return "";
        }
        public bool Carries(ItemKind k) => m.Carries(me, k) >= 0 || belt.Exists(b => b.kind == k);
        protected void TakeAway(ItemKind k) { int i = m.Carries(me, k); if (i >= 0) { Vanish(S.items[i]); return; } int b = belt.FindIndex(x => x.kind == k); if (b >= 0) belt.RemoveAt(b); }

        /// <summary>A hand closes on something that is not carried but kept. Returns true if that was all.</summary>
        public virtual bool Pick(Actor a, Item it)
        {
            if (a != me) return false; if (Recipe.IsMaterial(it.kind)) { Matter w = Recipe.Of(it.kind); int n = 1 + save.Rank(Skill.Scanner); save.materials[(int)w] = Math.Min(99, save.materials[(int)w] + n); News("+" + n + " " + Recipe.NameOf(w), "cell"); m.Say(EventKind.ItemTaken, a.index, it.index, it.position); Took(it); Vanish(it); return true; }
            if (it.kind == ItemKind.Note || it.kind == ItemKind.Recorder || it.kind == ItemKind.Specimen || it.kind == ItemKind.Design || it.kind == ItemKind.Keepsake) { Read(it.charge, it.position); Took(it); if (it.kind != ItemKind.Note && it.kind != ItemKind.Recorder) Vanish(it); return true; } return false;
        }
        protected virtual void Took(Item it) { }
        /// <summary>The document somebody reads just now, and how long it stays in front of them.</summary>
        public Find Reading { get; private set; } public float ReadFor; protected virtual void Read(int find, Vec3 at)
        {
            Find f = Find.Of(find); if (f == null) return; Reading = f; ReadFor = f.kind == FindKind.Recording ? 6 : 16; bool first = save.Find(find); m.Say(EventKind.Found, me.index, find, at, first ? 1 : 0); if (first) { save.xp += f.Worth; wantsSave = true; if (f.kind == FindKind.Design) { save.recipes |= 1u << Recipe.Index(f.teaches); News("You can make: " + f.title, "gear"); } if (f.beast != Creature.None) Learn(f.beast, f.insight); }
            if (f.kind == FindKind.Recording) Speak("log_" + find, f.text, f.who, () => at);
        }

        // ---- abilities

        public float AbilityLeft { get; private set; } public float AbilityCool { get; private set; } SoloAbility active; public bool Running(SoloAbility a) => AbilityLeft > 0 && active == a; public SoloAbility Chosen => (SoloAbility)Math.Min((int)save.ability, 4);
        /// <summary>The chosen ability is set off. Returns false if it is not there or not ready.</summary>
        public bool Unleash(Vec3 from, Vec3 way)
        {
            SoloAbility a = Chosen; if (!save.Has(a) || AbilityCool > 0 || !me.Up) return false; AbilityInfo i = AbilityInfo.Of(a); active = a; AbilityLeft = i.seconds; AbilityCool = i.cooldown; save.Count(SoloStat.Abilities); m.Say(EventKind.Awakened, me.index, (int)a, me.pose.head, i.seconds);
            if (a == SoloAbility.Echo) { Vec3 to = from + way.Normalized * 14; if (m.place.world.Raycast(from, to, out Hit h, ColliderFlags.Minor)) to = h.position + h.normal * 0.2f; m.MakeNoise(to, 26, -1, true); m.Say(EventKind.Echo, -1, -1, to, 1); cues.Enqueue(new Cue { sound = "groan", at = to, loud = 1, range = 30, pitch = 1.1f }); } return true;
        }
        void Ability(float dt)
        {
            AbilityCool = Math.Max(0, AbilityCool - dt); if (AbilityLeft <= 0) return; float was = AbilityLeft; AbilityLeft = Math.Max(0, AbilityLeft - dt); if (active == SoloAbility.Rapid) { me.health = Math.Min(100, me.health + dt * 9); me.infection = Math.Min(0.9f, me.infection + dt * 0.012f); } if (active == SoloAbility.Resistant) me.infection = Math.Max(0, me.infection - dt * 0.01f);
            if (AbilityLeft <= 0 && was > 0 && active == SoloAbility.Adrenaline) { m.MakeNoise(me.pose.head, 9, me.index); cues.Enqueue(new Cue { sound = "mask_breath", at = me.pose.head, loud = 0.9f, range = 10 }); }
        }
        /// <summary>How much faster the arms carry: climbing, leaping, and for a moment fear.</summary>
        public float Pace => (1 + 0.02f * save.Rank(Skill.Climb)) * (Running(SoloAbility.Adrenaline) ? 1.35f : 1);
        public float Quiet => 1 - 0.15f * save.Rank(Skill.Landing); public float Handy => 1 + 0.2f * save.Rank(Skill.Vault);

        // ---- creatures

        readonly float[] watched = new float[SoloSave.Beasts]; float beastIn; readonly HashSet<int> counted = new HashSet<int>();
        /// <summary>Puts a creature into the place. It never appears where the player can see it.</summary>
        public Actor Release(Creature c, Vec3 at, float yaw = 0, bool passive = false, Variant kin = Variant.None)
        {
            int slot = -1; for (int i = MatchState.Actors - 1; i > 0; i--) if (!m.Actors[i].used) { slot = i; break; } if (slot < 0) foreach (Actor o in m.Actors) if (o.used && o.life == Life.Dying && (slot < 0 || o.timer < m.Actors[slot].timer)) slot = o.index; if (slot < 0) return null; if (kin != Variant.None) c = Breed.Of(kin).from; Actor a = m.Join(slot, Beast.Of(c, kin).name, true); a.team = Team.Infected; a.life = Life.Active; a.creature = c; Match.Mend(a); a.variant = (byte)kin; a.infection = 0; a.points = 0; a.upgrades = a.picks = 0; a.cool0 = a.cool1 = a.cool2 = 2; a.act = Act.None; a.slow = a.marked = a.hidden = a.deaf = 0; a.look = 0;
            m.Warp(a, at.WithY(at.y + (at.y - Floor(at) < 0.5f ? 0.9f : 0)), yaw); m.Brains(a); if (m.brains[slot] is HunterBrain h) h.passive = passive; Bind(a); return a;
        }
        float Floor(Vec3 p) { Room r = level.RoomAt(p + Vec3.Up * 0.3f); return r != null ? r.box.min.y : p.y; }
        public void Remove(Actor a) { if (a == null || !a.used) return; Part_(a); a.used = false; a.life = Life.Out; a.team = Team.None; a.creature = Creature.None; m.brains[a.index] = null; counted.Remove(a.index); }
        public HunterBrain Brain(Actor a) => a != null && a.used ? m.brains[a.index] as HunterBrain : null;
        public IEnumerable<HunterBrain> Hunters { get { foreach (Brain b in m.brains) if (b is HunterBrain h && h.Body.Up) yield return h; } }
        /// <summary>Whether something may stand far off and look.</summary>
        public virtual bool MayWatch => true; public bool IsWanted(int device) => wanted.Contains(device);
        /// <summary>How likely it is that what comes is of a kind of its own (0..1).</summary>
        protected virtual float Odd(Director.Role r) => 0;
        public Variant Strange(Director.Role r)
        {
            int have = 0; foreach (HunterBrain h in Hunters) if (h.Body.variant != 0 && h.Body.Kin != Variant.Spawn) have++; if (have > 0 || !rng.Chance(Odd(r))) return Variant.None; return r.kind switch { Creature.Stalker => rng.Chance(0.5f) ? Variant.Lurker : Variant.Crawler, Creature.Howler => Variant.Mimic, Creature.Spore => Variant.Splitter, _ => Variant.None };
        }
        public bool Sees(Vec3 p, float range = 40) { Vec3 e = me.pose.head; return Vec3.SqrDistance(e, p) < range * range && Vec3.Dot((p - e).Normalized, me.pose.headRot.Forward) > 0.35f && m.place.world.CanSee(e, p); }
        /// <summary>No line at all between the player and this place, whichever way they look.</summary>
        public bool Hidden(Vec3 p) => !m.place.world.CanSee(me.pose.head, p);

        void Beasts(float dt)
        {
            if ((beastIn -= dt) > 0) return; beastIn = 0.25f; foreach (Actor a in m.Actors)
            {
                if (!a.Up || !a.Infected) continue; int k = Beast.Index(a); float d = Vec3.Distance(a.pose.head, me.pose.head); if (d < 22 && Sees(a.pose.head)) { if (counted.Add(a.index)) { save.met[k]++; Known_(a); } Learn(a, Insight.Appearance); watched[k] += 0.25f * (1 + save.Rank(Skill.Researcher)); if (watched[k] > 14) Learn(a, Insight.Behaviour); if (k < SoloSave.Kinds && a.look != 0 && (save.variants & 1 << k) == 0) { save.variants |= (ushort)(1 << k); save.xp += 150; News("A rare " + Beast.Of(a.creature).name + ". Something in the issue room is yours.", "star"); } }
            }
        }

        // ---- helpers for whoever writes a run

        protected float held, hold = 1; string holding;
        /// <summary>A hand on a screen, for so many seconds.</summary>
        protected bool Touch(string terminal, float seconds, float dt)
        {
            if (Done(terminal)) return true; if (save.Rank(Skill.Hacker) > 0) seconds *= 0.5f; int i = Dev(terminal); DeviceDef d = level.devices[i]; if (holding != terminal) { holding = terminal; held = 0; } hold = seconds; bool on = false; for (int h = 0; h < 2; h++) { Vec3 p = me.pose.Hand(h) - d.position; Vec3 q = Quat.FromYaw(-d.yaw) * p; if (Math.Abs(q.x) < d.half.x + 0.18f && Math.Abs(q.y) < d.half.y + 0.2f && Math.Abs(q.z) < 0.42f) on = true; }
            float was = held; held = on ? held + dt : Math.Max(0, held - dt * 2); if (on && (int)(was * 4) != (int)(held * 4)) Sound("key", d.position, 0.6f, 12, 0.9f + held * 0.2f); if (held < seconds) return false; held = 0; holding = null; S.devices[i].Set(DeviceFlags.Done, true); Sound("device_ok", d.position); return true;
        }
        /// <summary>0..1: how long a hand has been on that screen.</summary>
        public float Touched(string terminal) => holding == terminal && !Done(terminal) ? Mathx.Clamp01(held / hold) : 0;

        // ---- what somebody who has learned to look gets told

        /// <summary>The nearest hunter that comes closer, if the player has learned to feel it.</summary>
        public Actor Behind() { if (save.Rank(Skill.Awareness) == 0) return null; Actor best = null; float d = 15; foreach (HunterBrain h in Hunters) { if (h.passive) continue; float x = Vec3.Distance(h.Body.pose.head, me.pose.head); if (x < d && (x < 5 || Vec3.Dot(h.Body.pose.velocity, (me.pose.head - h.Body.pose.head).Normalized) > 0.4f)) { d = x; best = h.Body; } } return best; }
        /// <summary>How many supplies lie within a few rooms.</summary>
        public int Supplies(float range = 16) { int n = 0; foreach (Item i in S.items) if (i.where == ItemWhere.World && (Recipe.IsMaterial(i.kind) || i.kind >= ItemKind.Decoy && i.kind <= ItemKind.Medkit) && !i.active && Vec3.Distance(i.position, me.pose.head) < range) n++; return n; }
        /// <summary>A room that is on no plan, and that nobody has been in yet: how far it is to its middle. 99 = none.</summary>
        public float HiddenNear() { if (secret < 0) return 99; Box b = level.rooms[secret].box; Vec3 p = me.pose.head; return Vec3.Distance(p, new Vec3(Mathx.Clamp(p.x, b.min.x, b.max.x), Mathx.Clamp(p.y, b.min.y, b.max.y), Mathx.Clamp(p.z, b.min.z, b.max.z))); }
        protected int secret = -1;

        public int Dev(string name) { DeviceDef d = level.Device(name); if (d == null) throw new ArgumentException(level.id + " has no " + name); return d.id; }
        public DeviceNow Now(string name) => S.devices[Dev(name)]; public Vec3 At(string name) => level.devices[Dev(name)].position; public bool Done(string name) => Now(name).Has(DeviceFlags.Done); public float Value(string name) => Now(name).value;
        public Vec3 Mid(string room, float up = 1) { Box b = level.Find(room).box; return b.Center.WithY(b.min.y + up); } public bool In(params string[] rooms) { Room r = level.RoomAt(me.pose.head); if (r == null) return false; foreach (string n in rooms) if (r.name == n) return true; return false; } public bool Near(Vec3 p, float d) => Vec3.Distance(me.pose.head, p) < d;
        public Vec3 SpotAt(string tag) { foreach (Spot s in level.spots) if (s.tag == tag) return s.position; throw new ArgumentException(level.id + " has no spot " + tag); } public Spot SpotOf(string tag) => level.spots.Find(s => s.tag == tag);
        /// <summary>Somebody says something. The recording is called voice_name; without one there are only the words.</summary>
        public void Speak(string clip, string text, string who, Func<Vec3> at = null, float after = 0, bool urgent = false) => speeches.Enqueue(new Speech { clip = clip, text = text, who = who, at = at, after = after, urgent = urgent });
        /// <summary>A line of the script: by the name of its recording.</summary>
        public void Say(string line, Func<Vec3> at = null, float after = 0) { (string who, string text) = Script.Line(line); Speak("vo_" + line, text, who, at, after); }
        public void Sound(string sound, Vec3 at, float loud = 1, float range = 26, float pitch = 1, float delay = 0) => cues.Enqueue(new Cue { sound = sound, at = at, loud = loud, range = range, pitch = pitch, delay = delay });
        public int Quiescent => speeches.Count;

        readonly Dictionary<int, float> kept = new Dictionary<int, float>();
        /// <summary>Growth across a way. sealed: nothing gets through; otherwise fire does, and hands with patience.</summary>
        public void Grow(string name, bool closed = true) { int i = Dev(name); DeviceNow n = S.devices[i]; n.value = 1; n.goal = -1; n.timer = closed ? 60000 : 26; n.health = 5; n.Set(DeviceFlags.Locked, closed); n.Set(DeviceFlags.Broken, false); kept[i] = n.timer; }
        public void Wither(string name) { int i = Dev(name); DeviceNow n = S.devices[i]; kept.Remove(i); n.Set(DeviceFlags.Locked, false); n.timer = 0; }
        public bool Grown(string name) => Now(name).value > 0.3f;
        void Keep(float dt) { foreach (var k in new List<int>(kept.Keys)) { DeviceNow n = S.devices[k]; if (n.value <= 0 || n.timer <= 0) { kept.Remove(k); n.timer = 0; continue; } if (n.timer < 50000) n.timer += dt; } }
        public void Lock(params string[] names) { foreach (string s in names) { DeviceNow n = Now(s); n.value = 0; n.goal = -1; n.Set(DeviceFlags.Locked, true); } }
        public void Unlock(params string[] names) { foreach (string s in names) Now(s).Set(DeviceFlags.Locked, false); }
        public void Open(string name, bool now = false, float rate = 0.6f) { DeviceNow n = Now(name); n.Set(DeviceFlags.Locked, false); if (now) { n.value = 1; n.goal = -1; } else { n.goal = 1; n.rate = rate; } }
        public void Shut(string name, bool locked = true, bool now = false) { DeviceNow n = Now(name); if (now) n.value = 0; else { n.goal = 0; n.rate = 2; } n.Set(DeviceFlags.Locked, locked); }
        public void Finish(string name) { DeviceNow n = Now(name); n.Set(DeviceFlags.Done, true); n.value = 1; }
        public void Power(Zone z, bool on) { bool was = S.Powered(z); S.Power(z, on); if (was != on) m.Say(on ? EventKind.PowerBack : EventKind.PowerOut, -1, (int)z, Vec3.Zero, on ? 0 : 1); }
        /// <summary>The machines that belong to what is to be done now: they glow, and the wrist points to them.</summary>
        protected void Want(params string[] names) { TaskNow t = S.tasks[0]; ushort R(int i) => i < names.Length ? (ushort)Dev(names[i]) : (ushort)0xFFFF; t.d0 = R(0); t.d1 = R(1); t.d2 = R(2); wanted.Clear(); foreach (string s in names) wanted.Add(Dev(s)); }
        /// <summary>Whether this machine is part of what is to be done now.</summary>
        public bool Calls(int device) => wanted.Contains(device) && !dead.Contains(device);
        readonly HashSet<int> wanted = new HashSet<int>(); /// <summary>Whether a socket or a reader takes what it is offered.</summary>
        public virtual bool Wants(int device) { if (dead.Contains(device)) return false; if (wanted.Contains(device)) return true; int g = level.devices[device].group; if (g >= 0) foreach (int w in wanted) if (level.devices[w].group == g) return true; return level.devices[device].kind == DeviceKind.CardReader || extra.Contains(device); }
        protected readonly HashSet<int> extra = new HashSet<int>(); /// <summary>Machines without power.</summary>
        protected readonly HashSet<int> dead = new HashSet<int>();
        /// <summary>What belongs into that socket now.</summary>
        public virtual ItemKind Asked(int device) => level.devices[device].accepts;

        /// <summary>What lies about for the things one fights with.</summary>
        protected virtual ItemKind[] Rounds => rounds_; static readonly ItemKind[] rounds_ = { ItemKind.Shells, ItemKind.Bolts, ItemKind.CartDaze, ItemKind.Shells, ItemKind.CartSlow, ItemKind.Bolts, ItemKind.CartClean, ItemKind.CartBlind, ItemKind.Cell };
        /// <summary>Lays these things out in that room: where nothing lies yet, and otherwise beside it.</summary>
        protected void Arm(string room, params ItemKind[] kinds)
        {
            Room r = level.Find(room); var at = new List<Vec3>(); foreach (Spot s in level.spots) if (s.kind == SpotKind.Equipment && s.room == r.id) at.Add(s.position); at.RemoveAll(p => { foreach (Item i in S.items) if (i.where == ItemWhere.World && i.kind != ItemKind.None && Vec3.Distance(i.position, p) < 0.3f) return true; return false; });
            if (at.Count < kinds.Length) { Vec3 c = r.box.Center.WithY(r.box.min.y); var near = new List<(float d, Vec3 p)>(); for (int i = 0; i < m.place.nav.Count; i++) { NavNode n = m.place.nav.nodes[i]; if (n.room == r.id && n.headroom > 0.8f) near.Add((Vec3.Distance(n.position, c) + rng.Range(0f, 3f), n.position)); } near.Sort((x, y) => x.d.CompareTo(y.d)); for (int i = 0; i < near.Count && at.Count < kinds.Length; i++) if (!at.Exists(q => Vec3.Distance(q, near[i].p) < 0.6f)) at.Add(near[i].p); }
            for (int i = 0; i < kinds.Length && i < at.Count; i++) Place(kinds[i], at[i] + Vec3.Up * 0.05f, rng.Range(0, 6.2f));
        }

        /// <summary>Things to pick up that count towards supplies, spread over the given rooms (none = everywhere that can be reached).</summary>
        protected void Supply(int amount, Func<Room, bool> where = null)
        {
            ItemKind[] rounds = Rounds; var at = new List<Spot>(); foreach (Spot s in level.spots) if ((s.kind == SpotKind.Equipment || s.kind == SpotKind.Item && s.tag != null && !s.tag.StartsWith("k_", StringComparison.Ordinal)) && (where == null || s.room >= 0 && where(level.rooms[s.room]))) at.Add(s); rng.Shuffle(at); int n = Math.Min(at.Count, Math.Max(2, (int)Math.Round(amount * hard.supplies)));
            for (int i = 0; i < n; i++) { ItemKind k = i % 5 == 3 && rounds.Length > 0 ? rounds[rng.Range(0, rounds.Length)] : i % 4 == 0 ? new[] { ItemKind.Flare, ItemKind.Decoy, ItemKind.Medkit, ItemKind.Stabiliser, ItemKind.Distraction }[rng.Range(0, 5)] : i % 9 == 5 ? ItemKind.Bottle : (ItemKind)((int)ItemKind.MatParts + rng.Range(0, 6)); Place(k, at[i].position + Vec3.Up * 0.05f, rng.Range(0, 6.2f)); }
        }
        protected virtual Item Place(ItemKind k, Vec3 at, float yaw = 0, int charge = -1) => m.Spawn(k, at, yaw, charge >= 0 ? (byte)charge : Match.Charges(k));

        // ---- people

        public readonly List<Companion> people = new List<Companion>();
        public Companion Meet(string name, uint look, ushort head, ushort back, Vec3 at, float yaw)
        {
            int slot = -1; for (int i = 1; i < MatchState.Players; i++) if (!m.Actors[i].used) { slot = i; break; } if (slot < 0) return null; Actor a = m.Join(slot, name, true, look, head, back); a.team = Team.Survivor; a.life = Life.Active; a.creature = Creature.None; a.health = 100; a.infection = 0; a.downs = 0; m.Warp(a, at, yaw); var c = new Companion(m, a, this); m.brains[slot] = c; c.Placed(at, yaw); people.Add(c); return c;
        }
        public Companion Person(string name) => people.Find(p => p.Body.name == name && p.Body.used);
        public void Part(Companion c) { if (c == null) return; people.Remove(c); if (c.soul != null) c.soul.seen = book.Now; souls[c.Body.index] = null; c.Body.used = false; c.Body.life = Life.Out; m.brains[c.Body.index] = null; }
    }

    public sealed partial class Match
    {
        /// <summary>The run of somebody who is alone, or null.</summary>
        public Solo solo;
        internal void Brains(Actor a) { if (a.creature == Creature.Origin) brains[a.index] = new OriginBrain(this, a); else GiveBrain(a); brains[a.index]?.Placed(a.pose.head, a.pose.headRot.Yaw); }
    }
}
