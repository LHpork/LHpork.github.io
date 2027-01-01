using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    public enum MatchPhase : byte { Lobby, HeadStart, Hunt, Extraction, Results }
    public enum Team : byte { None, Survivor, Infected }
    public enum Life : byte { Out, Active, Downed, Turning, Escaped, Dying }
    /// <summary>The Warden and the Origin are met only when one plays alone.</summary>
    public enum Creature : byte { None, Stalker, Howler, Brute, Spore, Warden, Origin }
    /// <summary>From Story to Refuge: for one player, with nobody else and without a network.</summary>
    public enum GameMode : byte { Outbreak, Hunt, Blackout, Training, Story, Expedition, LastStand, Refuge, HideSeek }
    /// <summary>What a creature is in the middle of. Everybody sees it: it is the warning before the blow.</summary>
    public enum Act : byte { None, Coil, Pounce, Inhale, Scream, Pulse, RaiseFists, Slam, Brace, Charge, Exhale, Grow, Stunned, Feeding, Jam }

    /// <summary>Where a body is: the head and both hands, in the world. The same for players, bots and creatures.</summary>
    [Serializable]
    public struct Pose
    {
        public Vec3 head, left, right, velocity; public Quat headRot, leftRot, rightRot;
        /// <summary>1 left grip, 2 right grip, 4 left holds on, 8 right holds on, 16 grounded, 32 swims, 64 tucked, 128 talks.</summary>
        public byte flags;
        public Vec3 Hand(int i) => i == 0 ? left : right;
        public Quat HandRot(int i) => i == 0 ? leftRot : rightRot;
        public bool Has(int bit) => (flags & bit) != 0;
        /// <summary>The middle of the chest.</summary>
        public Vec3 Chest => head + Vec3.Down * 0.3f;
        public bool IsFinite => head.IsFinite && left.IsFinite && right.IsFinite && velocity.IsFinite && headRot.IsFinite && leftRot.IsFinite && rightRot.IsFinite;

        public static Pose At(Vec3 head, float yaw)
        {
            Quat q = Quat.FromYaw(yaw); return new Pose { head = head, headRot = q, left = head + q * new Vec3(-0.25f, -0.45f, 0.2f), right = head + q * new Vec3(0.25f, -0.45f, 0.2f), leftRot = q, rightRot = q, flags = 16 };
        }
        /// <summary>arm: how far a hand can be from the head.</summary>
        public void Io(Wire w, float arm = 2)
        {
            w.Place(ref head); Vec3 l = left - head, r = right - head; w.Offset(ref l, arm); w.Offset(ref r, arm); if (!w.writing) { left = head + l; right = head + r; }
            w.Rotation(ref headRot); w.Rotation(ref leftRot); w.Rotation(ref rightRot); w.Direction(ref velocity, 16); w.Byte(ref flags);
        }
        public static Pose Lerp(in Pose a, in Pose b, float t) => new Pose { head = Vec3.Lerp(a.head, b.head, t), left = Vec3.Lerp(a.left, b.left, t), right = Vec3.Lerp(a.right, b.right, t), velocity = Vec3.Lerp(a.velocity, b.velocity, t), headRot = Quat.Slerp(a.headRot, b.headRot, t), leftRot = Quat.Slerp(a.leftRot, b.leftRot, t), rightRot = Quat.Slerp(a.rightRot, b.rightRot, t), flags = t < 0.5f ? a.flags : b.flags };
    }

    /// <summary>One player, bot or loose creature.</summary>
    public sealed class Actor
    {
        public int index;
        public bool used, bot, connected; public string name = ""; public uint look; public ushort lookHead, lookBack;
        public Team team; public Life life; public Creature creature; public bool alpha, chooses;
        public float health = 100, infection;
        /// <summary>Downed: seconds until it is over. Turning: seconds until the change is complete.</summary>
        public float timer;
        public float rescue; public int rescuer = -1; public byte downs;
        public Act act; public float actTime, actLength; public Vec3 actAim;
        /// <summary>Seconds until each ability is ready again, and how long that takes in all.</summary>
        public float cool0, cool1, cool2;
        /// <summary>What is broken or gone on a creature; how long it rages and how long it burns; which of its kind it is.</summary>
        public Maim maim; public float fury, burn; public byte variant;
        public float slow, marked, hidden, deaf; public ushort points; public byte upgrades, picks;
        public int item0 = -1, item1 = -1;
        /// <summary>What hangs at each hip, and what is in the pouch: one number for every kind of ammunition.</summary>
        public readonly (ItemKind kind, byte charge)[] hip = new (ItemKind, byte)[2]; public readonly byte[] ammo = new byte[7];
        /// <summary>0..1, how loud it is right now. Shown on the wrist.</summary>
        public float noise;
        // the reckoning
        public ushort infections, downsMade, rescues, tasks, hits, breaks, escapes, kills; public float alive; public byte ping;
        /// <summary>Goes up by one whenever the host puts this body somewhere else. A client moves there, and only then are its own movements believed again.</summary>
        public byte warp; public Vec3 warpTo; public float warpYaw;

        // magic: how far somebody has come (xp they brought, and what they learned here), the wand (0 belt, 1 left, 2 right hand) and what lies on them
        public byte mage = 1, wand, weaving, wandLook; public float mana = 100; public int artBase, lore; public Guise guise; /// <summary>What holds a creature, and for how long.</summary>
        public Bound bound; public float boundLeft;

        // the host's own notes, never sent
        [NonSerialized] public readonly byte[] skill = new byte[ArtInfo.Count]; [NonSerialized] public readonly float[] rests = new float[ArtInfo.Count]; [NonSerialized] public float weaveLeft, learning, shield, shieldLeft, divineLeft, wingsLeft, godLeft, phoenixLeft, chill, static_, reacts, dim, reeled, held, taught; [NonSerialized] public int taughtBy = -1, felled; [NonSerialized] public Vec3 artFrom, artDir;
        /// <summary>Hide and seek: what lasts for a while (moving quietly, blurred, ears open, a burst), how long still, and the fourth of the pauses.</summary>
        public Knack doing; public float doingLeft, cool3;
        /// <summary>Hide and seek: seconds it took to be found, the room most of them were spent in, and the points of the round.</summary>
        public ushort lasted, score; public byte nest = 255;
        /// <summary>A seeker nobody is supposed to know about yet: it still looks like everybody else.</summary>
        public bool Masked => team == Team.Infected && creature == Creature.None && life == Life.Active; /// <summary>One of the hunters, and everybody knows it.</summary>
        public bool Known => team == Team.Infected && !Masked;

        [NonSerialized] public Pose pose; [NonSerialized] public float lastStrike, immune, flashed, sinceNoise, still, cling, secured, coughs, breath, away, rested; [NonSerialized] public float sinceHit = 99, blind, poise, reels, burnBeat, lastSwing = 9; [NonSerialized] public int burnBy = -1; [NonSerialized] public readonly float[] limbs = new float[4]; [NonSerialized] public int downedBy = -1, spores = -1; [NonSerialized] public bool deliberate; [NonSerialized] public readonly HashSet<int> struck = new HashSet<int>();
        [NonSerialized] public readonly PoseHistory history = new PoseHistory();

        public bool Survivor => team == Team.Survivor; public bool Infected => team == Team.Infected;
        public bool Up => used && life == Life.Active; public bool InPlay => used && (life == Life.Active || life == Life.Downed || life == Life.Turning || life == Life.Dying);
        public int Item(int hand) => hand == 0 ? item0 : item1;
        public void Hold(int hand, int item) { if (hand == 0) item0 = item; else item1 = item; }
        /// <summary>How large it is, compared with an ordinary one.</summary>
        public float Size => variant == 0 || !Infected ? 1 : Breed.Of(variant).size; public Variant Kin => Infected ? (Variant)variant : Variant.None;
        public bool Has(Upgrade u) => (upgrades & 1 << (int)u) != 0;

        public void Io(Wire w)
        {
            byte bits = (byte)((used ? 1 : 0) | (bot ? 2 : 0) | (connected ? 4 : 0) | (alpha ? 8 : 0) | (chooses ? 16 : 0)); w.Byte(ref bits);
            if (!w.writing) { used = (bits & 1) != 0; bot = (bits & 2) != 0; connected = (bits & 4) != 0; alpha = (bits & 8) != 0; chooses = (bits & 16) != 0; }
            if (!used) return;
            w.Text(ref name, 24); w.UInt(ref look); w.UShort(ref lookHead); w.UShort(ref lookBack);
            byte t = (byte)((int)team | (int)life << 2 | (int)creature << 5); w.Byte(ref t); if (!w.writing) { team = (Team)(t & 3); life = (Life)(t >> 2 & 7); creature = (Creature)(t >> 5); }
            if (team == Team.Infected) { byte m = (byte)maim; w.Byte(ref m); maim = (Maim)m; w.Unit(ref fury, 0, 32); w.Unit(ref burn, 0, 16); w.Byte(ref variant); } else { byte any = (byte)((hip[0].kind != 0 ? 1 : 0) | (hip[1].kind != 0 ? 2 : 0)); foreach (byte b in ammo) if (b > 0) any |= 4; w.Byte(ref any); for (int i = 0; i < 2; i++) { byte what = (byte)hip[i].kind, c = hip[i].charge; if ((any & 1 << i) != 0) { w.Byte(ref what); w.Byte(ref c); } else what = c = 0; hip[i] = ((ItemKind)what, c); } for (int i = 0; i < ammo.Length; i++) if ((any & 4) != 0) w.Byte(ref ammo[i]); else ammo[i] = 0; } w.Unit(ref health, 0, 100); w.Unit(ref infection); w.Time(ref timer); w.Unit(ref rescue); w.Small(ref rescuer); w.Byte(ref downs);
            byte a = (byte)act; w.Byte(ref a); act = (Act)a; if (act != Act.None) { w.Unit(ref actLength, 0, 8); w.Direction(ref actAim); }
            w.Unit(ref cool0, 0, 60); w.Unit(ref cool1, 0, 60); w.Unit(ref cool2, 0, 60); w.Unit(ref slow, 0, 8); w.Unit(ref marked, 0, 20); w.Unit(ref hidden); w.Unit(ref deaf, 0, 10);
            byte m0 = (byte)(wand | (int)bound << 2 | (mana < 999 && Survivor ? 16 : 0) | (artBase + lore > 0 ? 32 : 0)); w.Byte(ref m0); if (!w.writing) { wand = (byte)(m0 & 3); bound = (Bound)(m0 >> 2 & 3); } if (bound != Bound.None) w.Unit(ref boundLeft, 0, 16); else boundLeft = 0;
            if ((m0 & 16) != 0) { w.Byte(ref mage); w.Byte(ref weaving); w.Byte(ref wandLook); w.Unit(ref mana, 0, 1020); byte g = (byte)guise; w.Byte(ref g); guise = (Guise)g; if (mage < 1 || mage > ArtInfo.Top || weaving > ArtInfo.Count || wandLook > 7) { mage = 1; weaving = wandLook = 0; w.Fail(); } } if ((m0 & 32) != 0) { w.Int(ref artBase); w.Count(ref lore); } else artBase = lore = 0;
            w.UShort(ref points); w.Byte(ref upgrades); w.Byte(ref picks); w.Short(ref Shorten(ref item0, w, 0)); Lengthen(ref item0, 0); w.Short(ref Shorten(ref item1, w, 1)); Lengthen(ref item1, 1);
            byte k = (byte)doing; w.Byte(ref k); doing = (Knack)k; w.Unit(ref doingLeft, 0, 16); w.Unit(ref cool3, 0, 60); w.UShort(ref lasted); w.UShort(ref score); w.Byte(ref nest); w.UShort(ref infections); w.UShort(ref downsMade); w.UShort(ref rescues); w.UShort(ref tasks); w.UShort(ref hits); w.UShort(ref breaks); w.UShort(ref escapes); w.UShort(ref kills); w.Byte(ref ping); w.Byte(ref warp); w.Place(ref warpTo); w.Unit(ref warpYaw, -Mathx.Pi, Mathx.Pi);
        }
        readonly short[] tmp = new short[2];
        ref short Shorten(ref int v, Wire w, int k) { if (w.writing) tmp[k] = (short)v; return ref tmp[k]; }
        void Lengthen(ref int v, int k) => v = tmp[k];
    }

    public enum ItemWhere : byte { Gone, World, Held, Socket }

    public sealed class Item
    {
        public int index; public ItemKind kind; public ItemWhere where; public int holder = -1, hand; public Vec3 position; public Quat rotation = Quat.Identity;
        /// <summary>Uses left; which note it is; how full a cell is.</summary>
        public byte charge; /// <summary>1 = switched on, 2 = open to be loaded.</summary>
        public byte mode; /// <summary>A weapon that is broken open to be loaded. A staff counts its spells in the same number.</summary>
        public bool Open => (mode & Match.ModeOpen) != 0 && kind != ItemKind.Staff;
        public bool active; public float timer;
        [NonSerialized] public Vec3 velocity, home; [NonSerialized] public bool asleep = true; [NonSerialized] public float rest, beat, lost; [NonSerialized] public int thrower = -1, socket = -1; [NonSerialized] public float thrown;
        public void Io(Wire w)
        {
            byte b = (byte)((int)kind | (active ? 64 : 0)); w.Byte(ref b); if (!w.writing) { kind = (ItemKind)(b & 63); active = (b & 64) != 0; } byte s = (byte)((int)where | hand << 2 | (holder + 1) << 3); w.Byte(ref s); if (!w.writing) { where = (ItemWhere)(s & 3); hand = s >> 2 & 1; holder = (s >> 3) - 1; }
            w.Byte(ref charge); if (Weapon.Is(kind)) w.Byte(ref mode); if (active) w.Unit(ref timer, 0, 128); if (where == ItemWhere.World || where == ItemWhere.Socket) { w.Place(ref position); w.Rotation(ref rotation); }
        }
    }

    [Flags] public enum DeviceFlags : byte { Locked = 1, Broken = 2, Done = 4, Jammed = 8, Lit = 16, Used = 32, Bolted = 64 }

    public sealed class DeviceNow
    {
        public int index; public float value; public DeviceFlags flags; public byte health = 3; public ItemKind holds;
        [NonSerialized] public float held, timer, lockTime, goal = -1, rate = 2.5f, swing; [NonSerialized] public int holder = -1, item = -1;
        public bool Has(DeviceFlags f) => (flags & f) != 0;
        public void Set(DeviceFlags f, bool on) { if (on) flags |= f; else flags &= ~f; }
        public void Io(Wire w) { w.Unit(ref value); byte f = (byte)flags; w.Byte(ref f); flags = (DeviceFlags)f; byte h = (byte)holds; w.Byte(ref h); holds = (ItemKind)h; w.Byte(ref health); }
    }

    public enum TaskKind : byte { Power, Samples, Access, Repair, Synthesis, Lockdown, Escape, Story }

    public sealed class TaskNow
    {
        public int index; public TaskKind kind; public float progress; public bool done;
        /// <summary>Whether the order has been given yet. Two are open at a time; the next follows when one is done.</summary>
        public bool open;
        /// <summary>Device numbers that belong to it (0xFFFF = none), and a number that sets its puzzle.</summary>
        public ushort d0 = 0xFFFF, d1 = 0xFFFF, d2 = 0xFFFF; public byte code; public string hint = "";
        [NonSerialized] public float started, finished;
        public void Io(Wire w) { byte k = (byte)((int)kind | (done ? 128 : 0) | (open ? 64 : 0)); w.Byte(ref k); if (!w.writing) { kind = (TaskKind)(k & 63); done = (k & 128) != 0; open = (k & 64) != 0; } w.Unit(ref progress); w.UShort(ref d0); w.UShort(ref d1); w.UShort(ref d2); w.Byte(ref code); w.Text(ref hint, 40); }
    }

    public enum HazardKind : byte { None, SporeCloud, SporePatch, Gas, Arc, Alarm, Rubble, Fire, Vapor, Vortex, Grasp, Ward }

    public sealed class Hazard
    {
        public int index; public HazardKind kind; public Vec3 position; public float radius, timer; public int owner = -1, room = -1;
        [NonSerialized] public float beat;
        public void Io(Wire w) { byte k = (byte)kind; w.Byte(ref k); kind = (HazardKind)k; if (kind == HazardKind.None) return; w.Place(ref position); w.Unit(ref radius, 0, 16); w.Unit(ref timer, 0, 64); w.Small(ref owner); w.Small(ref room); }
    }

    /// <summary>Everything that is true about a match right now, and nothing that can be worked out from it.</summary>
    public sealed class MatchState
    {
        public const int Players = 8, Extras = 3, Actors = Players + Extras, MaxItems = 72, MaxTasks = 4, MaxHazards = 24, MaxWeaves = 16, Zones = 8;
        public string level = "site09"; public uint seed; public GameMode mode; public MatchPhase phase; public float clock, phaseTime; public int extraction = -1; /// <summary>Whether anybody has been told where the way out is. Until then it is not sent to anyone.</summary>
        public bool exitKnown; public bool called, doorsOpen; public float callTimer;
        /// <summary>1 bit per zone: the mains are on.</summary>
        public byte power = 0xFF; public float flood; public byte goal = 3; public byte finished; public float warmth = 0; public byte round = 1;
        public readonly Actor[] actors = new Actor[Actors]; public readonly Item[] items = new Item[MaxItems]; public DeviceNow[] devices = new DeviceNow[0];
        public readonly TaskNow[] tasks = new TaskNow[MaxTasks]; public int taskCount; public readonly Hazard[] hazards = new Hazard[MaxHazards]; public readonly Weave[] weaves = new Weave[MaxWeaves];

        public MatchState()
        {
            for (int i = 0; i < Actors; i++) actors[i] = new Actor { index = i }; for (int i = 0; i < MaxItems; i++) items[i] = new Item { index = i };
            for (int i = 0; i < MaxTasks; i++) tasks[i] = new TaskNow { index = i }; for (int i = 0; i < MaxHazards; i++) hazards[i] = new Hazard { index = i }; for (int i = 0; i < MaxWeaves; i++) weaves[i] = new Weave { index = i };
        }
        public void Fit(int deviceCount) { if (devices.Length == deviceCount) return; devices = new DeviceNow[deviceCount]; for (int i = 0; i < deviceCount; i++) devices[i] = new DeviceNow { index = i }; }

        public bool Powered(Zone z) => (power & 1 << (int)z) != 0;
        public void Power(Zone z, bool on) { if (on) power |= (byte)(1 << (int)z); else power &= (byte)~(1 << (int)z); }
        public int Count(Func<Actor, bool> f) { int n = 0; foreach (Actor a in actors) if (a.used && f(a)) n++; return n; }

        public void Header(Wire w)
        {
            w.Text(ref level, 24); w.UInt(ref seed); byte p = (byte)((int)phase | (int)mode << 4); w.Byte(ref p); if (!w.writing) { phase = (MatchPhase)(p & 15); mode = (GameMode)(p >> 4); }
            w.Time(ref clock); w.Time(ref phaseTime); w.Bool(ref exitKnown); int e = exitKnown || !w.writing ? extraction : -1; w.Small(ref e); if (!w.writing) extraction = e; w.Bool(ref called); w.Bool(ref doorsOpen); w.Time(ref callTimer); w.Byte(ref power); w.Fine(ref flood, 0, 1); w.Byte(ref goal); w.Byte(ref finished); w.Small(ref taskCount); w.Byte(ref round);
            if (taskCount < 0 || taskCount > MaxTasks) { taskCount = 0; w.Fail(); }
        }

        // The state is a numbered list of small records. The network sends those that changed.
        public int RecordCount => 1 + Actors + MaxItems + MaxTasks + MaxHazards + MaxWeaves + devices.Length;
        public void Record(int i, Wire w)
        {
            if (i == 0) { Header(w); return; } i--;
            if (i < Actors) { actors[i].Io(w); return; } i -= Actors;
            if (i < MaxItems) { items[i].Io(w); return; } i -= MaxItems;
            if (i < MaxTasks) { tasks[i].Io(w); return; } i -= MaxTasks;
            if (i < MaxHazards) { hazards[i].Io(w); return; } i -= MaxHazards;
            if (i < MaxWeaves) { weaves[i].Io(w); return; } i -= MaxWeaves;
            if (i < devices.Length) devices[i].Io(w); else w.Fail();
        }
    }

    /// <summary>Things that happen in an instant. Everyone gets them, to hear and to see.</summary>
    public enum EventKind : byte
    {
        None, Phase, RoleReveal, Strike, Hurt, Downed, Rescued, Infected, Transformed, ClassChosen, Upgraded, Escaped,
        PounceReady, PounceGo, PounceHit, Pulse, Echo, Inhale, Scream, Screamed, FistsUp, Slam, ChargeReady, ChargeGo, ChargeCrash, SporeBurst, SporePatch, GrowthUp, Stunned, DoorJammed,
        ItemTaken, ItemDropped, ItemThrown, ItemLanded, ItemUsed, ItemSpent, DecoyBeep, FlareLit, FlashBang, DetectorBlip, Injected, Bandaged,
        DeviceUsed, DeviceDenied, DoorHit, DoorBroken, GlassBroken, SocketFilled, SocketWrong, GeneratorOn, TaskDone, TasksDone, TaskOpened, LeverPulled,
        ExtractionCalled, ExtractionOpen, ExtractionClosed, PowerOut, PowerBack, Lockdown, LockdownOver, GasLeak, GasOver, Flood, FloodOver, ElectricFault, ArcFired, Alarm, AlarmOver, Breach, Radio, NoteFound, Noise, Cough, LastSurvivor, TimeWarning, Knocked, Awarded, Found, Awakened,
        Wounded, Interrupted, Crippled, LimbLost, Enraged, Fled, Died, Ignited, Shot, ShotHit, Dry, Loaded, Opened, Swung, Zap, Vapor, PulseWave, Stowed, Recharged,
        // hide and seek
        Tagged, Unmasked, KnackUsed, KnackOver, Mark, Lured, Scored, Secret, Stirred, Swept,
        // spells
        SpellCast, SpellHit, SpellOver, SpellTurned,
        // the wand
        WandOut, WandAway, ArtCharge, ArtCast, ArtHit, ArtFall, ArtOver, ArtDenied, ArtReaction, ArtLevel
    }

    public struct GameEvent
    {
        public EventKind kind; public int actor, target; public Vec3 position; public float value; public int extra;
        /// <summary>Who learns of it: -1 = everyone, or one actor. Not sent.</summary>
        public int audience;
        public void Io(Wire w) { byte k = (byte)kind; w.Byte(ref k); kind = (EventKind)k; w.Small(ref actor); w.Small(ref target); w.Place(ref position); w.Fine(ref value, -64, 192); short e = (short)extra; w.Short(ref e); extra = e; }
    }

    /// <summary>What a player asks the host to do.</summary>
    public enum CommandKind : byte { None, Take, Drop, Throw, Use, Grip, Turn, Ungrip, Hit, Strike, Charge, Ability, Class, Upgrade, Rescue, Noise, Voice, Knock, Ping, Plug, Body, Swing, Fire, Breech, Round, Load, Stow, Draw, Wand, Art, ArtAim }

    public struct Command
    {
        public CommandKind kind; public int hand, target; public Vec3 position, direction; public float value; public uint time;
        public void Io(Wire w) { byte k = (byte)((int)kind | hand << 7); w.Byte(ref k); if (!w.writing) { kind = (CommandKind)(k & 127); hand = k >> 7; } short t = (short)target; w.Short(ref t); target = t; w.Place(ref position); w.Direction(ref direction, 16); w.Fine(ref value, -64, 192); w.UInt(ref time); }
    }

    /// <summary>Where a body was over the last second, so that a blow is judged by what the one who struck could see.</summary>
    public sealed class PoseHistory
    {
        const int Size = 40; readonly float[] when = new float[Size]; readonly Pose[] what = new Pose[Size]; int head, count;
        public void Add(float time, in Pose p) { head = (head + 1) % Size; when[head] = time; what[head] = p; if (count < Size) count++; }
        public void Clear() { count = 0; }
        public Pose At(float time, in Pose now)
        {
            if (count == 0) return now; int i = head; if (time >= when[i]) return what[i];
            for (int k = 1; k < count; k++) { int j = (head - k + Size) % Size; if (when[j] <= time) { float span = when[i] - when[j]; return Pose.Lerp(what[j], what[i], span > 1e-5f ? (time - when[j]) / span : 1); } i = j; }
            return what[i];
        }
    }
}
