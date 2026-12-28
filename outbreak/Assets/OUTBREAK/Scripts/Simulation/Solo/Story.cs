using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>What is known about a mission before it is played.</summary>
    public sealed class MissionInfo
    {
        public int index; public string name, line, level, icon; public float par; public int xp; public string secret;
        static MissionInfo M(int i, string name, string level, string icon, float par, int xp, string line, string secret) => new MissionInfo { index = i, name = name, level = level, icon = icon, par = par, xp = xp, line = line, secret = secret };
        public static readonly MissionInfo[] All =
        {
            M(0, "WAKE UP", "ward", "heart", 540, 300, "A ward with one patient. Find the way out of it.", "Behind the linen in the ward."),
            M(1, "FIRST CONTACT", "site09", "stalker", 600, 400, "Something has noticed that you are up.", "In the duct above the lockers."),
            M(2, "THE LABORATORY", "site09", "synthesis", 780, 450, "The way down has grown shut. Make something that burns.", "A ward that is on no plan."),
            M(3, "BELOW THE FACILITY", "under", "brute", 720, 450, "It is as wide as the tunnels. You are not.", "Where the sandwich paper is kept."),
            M(4, "THE FLOODLINE", "site09", "repair", 720, 500, "Drain a reactor that somebody has flooded on purpose.", "Below the lowest walk."),
            M(5, "THE VOICES", "relay", "howler", 780, 500, "It hears everything. So does everybody else.", "Under the floor of the relay room."),
            M(6, "THE BLOOM", "bloom", "spore", 720, 550, "What grows here is what it has eaten.", "In the roots."),
            M(7, "NO ONE LEFT", "quarters", "people", 840, 600, "Two hundred people lived here. They were told to wait.", "In the laundry."),
            M(8, "CONTAINMENT ZERO", "site09", "crown", 840, 700, "Every cell is open, and the way down is behind them.", "Under the first bed."),
            M(9, "THE DESCENT", "core", "bio", 900, 900, "The reason for all of it.", "Beside the chair."),
        };
        public static MissionInfo Of(int i) => i >= 0 && i < All.Length ? All[i] : All[0];
        public static string Grade(int g) => g switch { 5 => "S", 4 => "A", 3 => "B", 2 => "C", 1 => "D", _ => "-" };
        public static readonly string[] Challenges = { "NEVER CAUGHT", "BARE HANDS", "NOTHING MISSED", "ON THE CLOCK", "NEVER SEEN" };
        public static readonly string[] ChallengeLines = { "Finish without going down once.", "Finish without using any equipment.", "Find everything there is to find.", "Finish within the time.", "Finish without ever being hunted." };
    }

    /// <summary>One step of a mission. What it asks, what happens when it starts, when it is done, and what the world looks like afterwards.</summary>
    public sealed class Beat
    {
        public string order, help = ""; public string[] want = new string[0]; public Func<Vec3> mark; public Action begin, settle; public Action<float> each; public Func<bool> until; public string save; public Func<float> progress; public bool quiet;
        /// <summary>The machines it is about.</summary>
        public Beat Use(params string[] devices) { want = devices; return this; } public Beat At(Func<Vec3> place) { mark = place; return this; }
        public Beat Begin(Action a) { begin += a; return this; } public Beat Each(Action<float> a) { each += a; return this; } public Beat Until(Func<bool> f) { until = f; return this; }
        /// <summary>What is true from here on. Runs when the step is done, and when somebody starts behind it.</summary>
        public Beat Then(Action a) { settle += a; return this; } /// <summary>One can go on from here. spot: where.</summary>
        public Beat Save(string spot) { save = spot; return this; } public Beat Help(string s) { help = s; return this; } public Beat Shows(Func<float> f) { progress = f; return this; }
    }

    /// <summary>The campaign: ten missions, told step by step.</summary>
    public sealed partial class Story : Solo
    {
        public readonly MissionInfo info; public readonly List<Beat> beats = new List<Beat>(); public new int At { get; private set; } = -1; public new Beat Now => At >= 0 && At < beats.Count ? beats[At] : null; readonly List<(Func<bool> when, Action then)> triggers = new List<(Func<bool>, Action)>(); readonly List<(float at, Action then)> timers = new List<(float, Action)>();
        public int Grade { get; private set; } public int Gained { get; private set; } public byte NewChallenges { get; private set; } public byte MetChallenges { get; private set; } public int FoundHere { get { int n = 0; foreach (Find f in Outbreak.Simulation.Find.In(info.index)) if (save.Found(f.id)) n++; return n; } } public int FindsHere => Outbreak.Simulation.Find.In(info.index).Count;
        /// <summary>What somebody decided in this mission; kept with the checkpoint.</summary>
        public uint flags; readonly HashSet<string> pulled = new HashSet<string>(), pressed = new HashSet<string>(); readonly uint[] taken = new uint[4]; readonly Dictionary<int, int> origin = new Dictionary<int, int>(); int placed; public bool Plus => plan.plus; public SoloAbility? Awarded { get; private set; } public int Ending { get; private set; } = -1;

        public Story(Match m, SoloPlan plan) : base(m, plan) { info = MissionInfo.Of(plan.mission); rng = new Rng((uint)(info.index * 977 + 41 + (plan.plus ? 5000 : 0))); }

        public override void Prepare() { base.Prepare(); S.tasks[0].code = (byte)info.index; }
        public override void Begin()
        {
            base.Begin(); replay = save.Did(info.index) || plan.plus; if (replay) book = save.book.Echo(); else book.Keep(); Checkpoint c = plan.from; if (c != null) { flags = c.flags; Array.Copy(c.taken, taken, taken.Length); clock = c.time; Caught = c.caught; Noticed = c.noticed; Used = c.used; Recoveries = Math.Max(c.recoveries, hard.recoveries > 0 ? 1 : 0); }
            switch (info.index) { case 0: WakeUp(); break; case 1: FirstContact(); break; case 2: Laboratory(); break; case 3: Below(); break; case 4: Floodline(); break; case 5: Voices(); break; case 6: Bloom(); break; case 7: NoOneLeft(); break; case 8: ContainmentZero(); break; default: Descent(); break; }
            int from = c != null ? Mathx.Clamp(c.beat, 0, beats.Count - 1) : 0; for (int i = 0; i < from; i++) beats[i].settle?.Invoke();
            Spot s = SpotOf(beats[from].save ?? "start") ?? level.Spots(SpotKind.Survivor)[0]; m.Warp(me, s.position, s.yaw); if (c != null) { me.health = Math.Max(55, c.health); me.infection = Math.Min(0.6f, c.infection); Equip(c.kit); }
            m.place.Follow(S, true); foreach (Companion p in people) { Vec3 at = s.position - Vec3.FromYaw(s.yaw) * 1.4f; int n = m.place.nav.Nearest(at, 2.5f, 0.8f, 3); if (n >= 0 && p.Now == Companion.Aim.Follow) m.Warp(p.Body, m.place.nav.nodes[n].position + Vec3.Up * 0.9f, s.yaw); } Go(from);
        }

        public override bool MayWatch => info.index >= 1 && info.index <= 8;
        /// <summary>From the fifth mission on, what comes back after the first one is no longer always the same.</summary>
        protected override float Odd(Director.Role r) => info.index < 4 || r.came == 0 && !plan.plus || r.from != null ? 0 : 0.18f + 0.05f * (info.index - 4) + 0.12f * (int)plan.difficulty * (plan.plus ? 1.4f : 1);

        // ---- step by step

        Beat B(string order, string help = "") { var b = new Beat { order = order, help = help }; beats.Add(b); return b; }
        void Go(int i)
        {
            At = i; beatAt = clock; pulled.Clear(); pressed.Clear(); held = 0; if (i >= beats.Count) { End(Outcome.Won, ""); return; } Beat b = beats[i]; Order = b.order; Help = b.help; Want(b.want); Mark = null; S.tasks[0].progress = (float)i / beats.Count; if (b.save != null && i > 0) Keep(i); b.begin?.Invoke(); if (i > 0 && !b.quiet) m.Say(EventKind.TaskOpened, -1, 0, Vec3.Zero, (int)TaskKind.Story, i);
        }
        /// <summary>Changes what the wrist says in the middle of a step.</summary>
        void Tell(string order, string help = "", params string[] want) { Order = order; Help = help; Want(want); m.Say(EventKind.TaskOpened, -1, 0, Vec3.Zero, (int)TaskKind.Story, At); }
        /// <summary>Whether this has all happened before.</summary>
        bool replay;
        void Keep(int beat)
        {
            if (!replay) book.Keep();             var c = new Checkpoint { mission = (byte)info.index, beat = (byte)beat, difficulty = (byte)plan.difficulty, recoveries = (byte)Recoveries, plus = plan.plus, health = me.health, infection = me.infection, time = clock, caught = (ushort)Caught, noticed = (ushort)Noticed, used = (ushort)Used, flags = flags }; Array.Copy(taken, c.taken, taken.Length); foreach (var k in belt) c.kit.Add(k); for (int h = 0; h < 2; h++) { int i = me.Item(h); if (i >= 0 && Pocketable(S.items[i].kind)) c.kit.Add((S.items[i].kind, S.items[i].charge)); else if (i >= 0 && Weapon.Is(S.items[i].kind)) c.kit.Add((S.items[i].kind, S.items[i].charge)); } foreach (var q in me.hip) if (q.kind != ItemKind.None) c.kit.Add(q); for (int i = 0; i < me.ammo.Length; i++) if (me.ammo[i] > 0) c.kit.Add((Weapon.ItemOf((Ammo)i), me.ammo[i])); save.going = c; wantsSave = true; News("Checkpoint", "check"); Recoveries = Math.Max(Recoveries, hard.recoveries > 0 ? 1 : 0);
        }
        /// <summary>Written down by hand, at a place that is safe: the last checkpoint, with what one carries now.</summary>
        public bool SaveHere() { if (Result != Outcome.None || !me.Up || director.Dread > Dread.Unease) return false; int i = At; while (i > 0 && beats[i].save == null) i--; Keep(i); return true; }
        public bool CanSave => Result == Outcome.None && me.Up && director.Dread <= Dread.Unease;

        protected override void Run(float dt)
        {
            for (int i = timers.Count - 1; i >= 0; i--) if (timers[i].at <= clock) { Action f = timers[i].then; timers.RemoveAt(i); f(); } for (int i = triggers.Count - 1; i >= 0; i--) if (i < triggers.Count && triggers[i].when()) { Action f = triggers[i].then; triggers.RemoveAt(i); f(); }
            Beat b = Now; if (b == null || Result != Outcome.None) return; b.each?.Invoke(dt); if (b != Now) return; Mark = b.mark?.Invoke(); Progress = b.progress != null ? b.progress() : held > 0 ? Mathx.Clamp01(held / hold) : -1; if (me.life == Life.Active && (b.until == null || b.until())) { b.settle?.Invoke(); Go(At + 1); }
        }
        void After(float seconds, Action a) => timers.Add((clock + seconds, a)); void When(Func<bool> f, Action a) => triggers.Add((f, a));
        public override void Pulled(string name) { pulled.Add(name); int i = Dev(name); if (Wants(i)) S.devices[i].Set(DeviceFlags.Done, true); }
        public override void Pressed(string name) => pressed.Add(name);
        // ---- things

        protected override Item Place(ItemKind k, Vec3 at, float yaw = 0, int charge = -1) { int o = placed++; if (o < 128 && !Match.Precious(k) && (taken[o >> 5] & 1u << (o & 31)) != 0) return null; Item i = base.Place(k, at, yaw, charge); if (i != null) origin[i.index] = o; return i; }
        protected override void Took(Item it) { if (origin.TryGetValue(it.index, out int o) && o < 128) taken[o >> 5] |= 1u << (o & 31); origin.Remove(it.index); }
        /// <summary>What the mission needs lies at that spot, unless somebody already has it.</summary>
        void Need(ItemKind k, string spot) { if (Carries(k)) return; foreach (Item i in S.items) if (i.kind == k && i.where == ItemWhere.World) return; Spot s = SpotOf(spot) ?? throw new ArgumentException("No spot " + spot); m.Spawn(k, s.position + Vec3.Up * 0.05f, s.yaw); }
        /// <summary>The things to find in this mission, in their order. A spot each.</summary>
        void Lay(params string[] spots) { var l = Outbreak.Simulation.Find.In(info.index); for (int i = 0; i < l.Count && i < spots.Length; i++) { Spot s = SpotOf(spots[i]) ?? throw new ArgumentException(level.id + " has no spot " + spots[i]); Item it = m.Spawn(l[i].Shape, s.position + Vec3.Up * 0.03f, s.yaw, (byte)l[i].id); if (it != null && save.Found(l[i].id) && l[i].kind != FindKind.Document && l[i].kind != FindKind.Recording) { it.where = ItemWhere.Gone; it.kind = ItemKind.None; } } }
        protected override void Read(int find, Vec3 at) { readHere.Add(find); base.Read(find, at); if (save.Found(find) && FoundHere == FindsHere) News("Everything here has been found", "star"); }
        protected override ItemKind[] Rounds => info.index < 2 ? new ItemKind[0] : info.index < 4 ? new[] { ItemKind.Shells, ItemKind.Shells, ItemKind.Cell } : base.Rounds;
        /// <summary>A room that nobody has to go into. Whoever does finds something worth it.</summary>
        void Secret(string room) { if (info.index > 0) Arm(room, info.index < 4 ? new[] { ItemKind.Shells, ItemKind.Cell } : new[] { ItemKind.Bolts, ItemKind.Shells, ItemKind.Cell }); secret = level.Find(room).id; When(() => In(room), () => { secret = -1; if ((save.secrets & 1u << info.index) == 0) { save.secrets |= 1u << info.index; save.Count(SoloStat.Secrets); save.xp += 120; wantsSave = true; } News("A hidden place", "star"); m.Say(EventKind.Awarded, me.index, -1, me.pose.head, 0, 1); }); }

        protected override void Happened(in GameEvent e)
        {
            base.Happened(e); if (e.kind == EventKind.ItemTaken && e.actor == me.index && e.target >= 0 && origin.ContainsKey(e.target)) Took(S.items[e.target]);
            if (e.kind == EventKind.DeviceUsed && e.actor == me.index && e.target >= 0 && level.devices[e.target].kind == DeviceKind.Door) director.Mark(level.devices[e.target].position); if ((e.kind == EventKind.ItemLanded || e.kind == EventKind.ItemDropped) && e.actor == me.index) director.Mark(e.position);
        }
        public override void Escaped(float near) { base.Escaped(near); Noticed++; }

        // ---- the end

        protected override void End(Outcome o, string why)
        {
            if (Result != Outcome.None) return; base.End(o, why); if (o == Outcome.Won) { if (replay) save.book.Take(book); else save.book.Done(); } MissionRecord r = save.missions[info.index]; if (r.tries < 60000) r.tries++; if (o != Outcome.Won) return; int before = save.xp;
            byte met = 0; if (Caught == 0) met |= 1; if (Used == 0) met |= 2; if (FoundHere == FindsHere) met |= 4; if (clock <= info.par) met |= 8; if (Noticed == 0 && Caught == 0) met |= 16; MetChallenges = met; NewChallenges = (byte)(met & ~r.challenges);
            float score = 1 + (Caught == 0 ? 1.4f : Caught == 1 ? 0.7f : 0) + Mathx.Clamp01(1.8f - clock / info.par) * 1.2f + (float)FoundHere / Math.Max(1, FindsHere) + (int)plan.difficulty * 0.35f + (Noticed == 0 ? 0.4f : 0); Grade = Mathx.Clamp((int)(score + 0.35f), 1, 5); bool first = r.done == 0; r.done |= (byte)(1 << (int)plan.difficulty); if (Grade > r.grade) r.grade = (byte)Grade; r.challenges |= met; if (r.best <= 0 || clock < r.best) r.best = clock;
            float k = hard.xp * (first ? 1 : 0.5f) * (plan.plus ? 1.25f : 1); save.xp += (int)(info.xp * k) + Grade * 40 + SoloSave.CountBits(NewChallenges) * 80; save.last = (byte)Math.Max(save.last, info.index); save.going = null; save.Count(SoloStat.Missions); save.Count(SoloStat.Time, (int)clock); foreach (AbilityInfo a in AbilityInfo.All) if (a.mission == info.index && !save.Has(a.ability)) { save.abilities |= (byte)(1 << (int)a.ability); save.ability = (byte)a.ability; Awarded = a.ability; }
            if (info.index == SoloSave.Missions - 1) save.plus = Math.Max(save.plus, 1); Gained = save.xp - before; wantsSave = true;
        }
        void Finale(int ending) { Ending = ending; save.endings |= (byte)(1 << ending); }
        protected override void Over(float dt) { if (Since > (Result == Outcome.Won ? 2.5f : 3.5f)) m.FinishSolo(); }
    }
}
