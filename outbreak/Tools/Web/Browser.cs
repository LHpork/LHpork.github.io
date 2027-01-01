using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using System.Text;
using Outbreak.Simulation;

namespace Outbreak.Web
{
    /// <summary>
    /// The whole game inside a browser: the same Outbreak.Simulation that Unity runs, compiled to WebAssembly. Once a frame the page writes what the
    /// player did into one piece of memory and finds in another what is to be drawn, heard and felt. play/src/core.js knows the same layout.
    /// </summary>
    public static unsafe partial class Browser
    {
        const int Words = 1 << 20, Bytes = 1 << 20; static readonly float* o = (float*)NativeMemory.AllocZeroed(Words * 4), i = (float*)NativeMemory.AllocZeroed(1 << 16); static readonly byte* mailIn = (byte*)NativeMemory.AllocZeroed(Bytes), mailOut = (byte*)NativeMemory.AllocZeroed(Bytes); static int n, mailed;
        static readonly Dictionary<string, byte[]> files = new Dictionary<string, byte[]>(); static readonly Dictionary<string, int> numbers = new Dictionary<string, int>(); static readonly List<string> names = new List<string>();
        static Game game; static Stage stage; static WebOnline online; static DeskPlayer desk; static GCHandle puffs, spells; static readonly Dictionary<Panel, int> sent = new Dictionary<Panel, int>(); static readonly double[] phases = new double[MatchState.Players]; static readonly float[] pcm = new float[8192]; static string level = "", failed = ""; const string Folder = "/outbreak";

        static void Main() { }

        // ---- before it starts

        [JSExport] internal static int Address(int which) => (int)(which == 0 ? o : which == 1 ? i : which == 2 ? (float*)mailIn : (float*)mailOut);
        [JSExport] internal static void Put(string name, byte[] data) { if (game != null && Array.IndexOf(bodies, name.Substring(name.IndexOf('/') + 1)) is int k && k >= 0) bones[(Creature)k] = FigureFile.Read(data).bones; else files[name] = data; }
        static readonly string[] bodies = { "subject", "stalker", "howler", "brute", "spore", "warden", "origin", "horse", "stag", "wolf", "shade", "phoenix", "raven" }, careers = { "profile.sav", "settings.sav", "descent.sav", "grimoire.sav", "grimoire.sav.old", "grimoire.sav.bad" }; static readonly Dictionary<Creature, Bone[]> bones = new Dictionary<Creature, Bone[]>();
        [JSExport] internal static void Nav(string id, byte[] data) { using (var m = new MemoryStream(data)) MatchWorld.Provide(id, NavGraph.Load(m)); }
        /// <summary>Works a place out before it is needed. It takes a moment.</summary>
        [JSExport] internal static void Prepare(string id) => game.Prepare(id);
        /// <summary>How much of a place has arrived, from 0 to 1. No match begins before all of it has.</summary>
        [JSExport] internal static void Fetched(string id, double part) => game.fetched[id] = (float)part;
        /// <summary>The place that will be needed next.</summary>
        [JSExport] internal static string Ahead() => game.Ahead;
        /// <summary>How much of the game is kept on this headset.</summary>
        [JSExport] internal static void Stored(double part) => game.stored = (float)part;
        [JSExport] internal static bool Coming() => game.Coming;
        [JSExport] internal static void Tell(string text) => game.Tell(text, true);
        static string Words_(string name) => Encoding.UTF8.GetString(files[name]);

        [JSExport] internal static void Start()
        {
            Directory.CreateDirectory(Folder); foreach (string f in careers) if (files.Remove(f, out byte[] d)) File.WriteAllBytes(Path.Combine(Folder, f), d);
            for (int k = 0; k < 5; k++) { bones[(Creature)k] = FigureFile.Read(files["Bodies/" + bodies[k]]).bones; files.Remove("Bodies/" + bodies[k]); }
            online = new WebOnline(); game = new Game(new GameFiles { folder = Folder, letters = Letters.Parse(Words_("letters")), bank = SoundBank.Parse(Words_("bank")), bones = k => bones.TryGetValue(k, out Bone[] b) ? b : null, network = false }, new Balance(), online); stage = new Stage(game); puffs = GCHandle.Alloc(stage.puffs, GCHandleType.Pinned); spells = GCHandle.Alloc(game.magic.points, GCHandleType.Pinned); level = game.place.level.id; game.loading = true; foreach (string l in Levels.Ids) if (l != "lobby") game.fetched[l] = 0; game.fetched["bodies"] = 0; game.Moved += id => { level = id; game.loading = true; sent.Clear(); }; saved = Stamp();
        }

        /// <summary>The page has fetched what belongs to a place.</summary>
        [JSExport] internal static void Entered(string id) { if (id != level) return; stage.Enter(id, ProbeFile.Read(files["probes"]), LevelInfo.Parse(Words_("info"))); files.Remove("probes"); game.loading = false; }
        [JSExport] internal static string Name(int number) => names[number];
        static int Number(string name) { if (!numbers.TryGetValue(name, out int k)) { numbers[name] = k = names.Count; names.Add(name); } return k; }

        /// <summary>What the page has to know of a place: its rooms, and the things that will stand in it.</summary>
        [JSExport] internal static string Place(string id)
        {
            LevelDef l = Levels.Get(id); var s = new StringBuilder("{\"rooms\":["); string V(Vec3 v) => FormattableString.Invariant($"[{v.x:R},{v.y:R},{v.z:R}]"); for (int k = 0; k < l.rooms.Count; k++) { Room r = l.rooms[k]; s.Append(k > 0 ? "," : "").Append("{\"name\":\"" + r.name + "\",\"min\":" + V(r.box.min) + ",\"max\":" + V(r.box.max) + "}"); }
            var things = new SortedSet<string>(StringComparer.Ordinal) { "ventcover", "cabinet", "lever", "valve", "crank", "button", "holdpad", "reader", "socket" }; foreach (DeviceDef d in l.devices) foreach (string k in ThingShow.Fronts(d)) things.Add(k);
            return s.Append("],\"things\":[\"" + string.Join("\",\"", things) + "\"]}").ToString();
        }

        [JSExport] internal static void Play(string what) { if (what == "training") game.Train(); else game.Solo((GameMode)Enum.Parse(typeof(GameMode), what, true)); }
        /// <summary>What a test does without hands: the same calls the terminals make.</summary>
        [JSExport] internal static void Test(string what) { string[] w = what.Split(' '); switch (w[0]) { case "seek": game.Rules(MatchRules.For(w.Length > 1 ? Enum.Parse<SeekKind>(w[1], true) : SeekKind.Classic)); game.Solo(GameMode.HideSeek); break; case "rules": { var r = w[1] == "seek" ? MatchRules.For(SeekKind.Infection) : MatchRules.For(GameMode.Outbreak); r.spells = w[1] == "spells"; game.Rules(r); break; } case "share": game.Share(w.Length > 1 && w[1] == "public"); break; case "join": game.Join(w[1]); break; case "quick": game.QuickPlay(null); break; case "ready": game.ToggleReady(); break; case "leave": game.Leave(); break; case "mission": game.Go(int.Parse(w[1]), (Difficulty)int.Parse(w[2]), false, w.Length < 4); break; case "arena": game.Go(int.Parse(w[1]), (Difficulty)int.Parse(w[2])); break; case "up": game.Ascend(); break; case "refuge": foreach (ushort id in new ushort[] { 1, 2, 3, 4 }) game.alone.book.Person(id).fate = Fate.Refuge; game.Visit(); break; case "expedition": var c0 = new Contract { route = (Route)int.Parse(w[1]), depth = 1, seed = 1 }; while (w.Length > 2 && c0.Where.level != w[2]) c0.seed++; game.Go(c0); break; case "friend": game.online.AddFriend(w[1], t => game.Tell(t)); break; case "accept": foreach (Friend f in new List<Friend>(game.online.Friends)) if (f.asks) game.online.Accept(f); break; case "invite": game.Share(false, c => { if (c != null) game.online.Invite(game.online.Friends[0], c); }); break; default: Stage_(w); break; } }
        /// <summary>What goes on in everybody's head, for the page opened with ?inspect. Only for somebody who plays alone: with others it would give them away.</summary>
        [JSExport] internal static string Inspect()
        {
            Match m = game.Alone ? game.Hosted : null; if (m == null) return ""; Vec3 eye = m.state.actors[game.Seat].pose.head; var near = new List<Actor>(Inspector.Heads(m)); near.RemoveAll(a => a.index == game.Seat || a.life == Life.Out || a.life == Life.Escaped); near.Sort((a, b) => Vec3.Distance(a.pose.head, eye).CompareTo(Vec3.Distance(b.pose.head, eye))); var s = new StringBuilder();
            for (int i = 0; i < near.Count && i < 3; i++) { foreach (string l in Inspector.Of(m, near[i])) s.Append(l).Append('\n'); s.Append('\n'); } return s.ToString();
        }
        /// <summary>For pictures, and only for somebody who plays alone: a creature that stands still, and what is done to it.</summary>
        static void Stage_(string[] w)
        {
            Match m = game.Alone || w[0] == "end" ? game.Hosted : null; if (m == null) return; Actor me = m.state.actors[game.Seat], v = m.state.actors[7]; float N(int k, float or) => w.Length > k ? float.Parse(w[k], System.Globalization.CultureInfo.InvariantCulture) : or; T E<T>(int k) => (T)Enum.Parse(typeof(T), w[k], true);
            switch (w[0])
            {
                case "to": m.Warp(me, new Vec3(N(1, 0), N(2, 1.5f), N(3, 0)), N(4, 0) * Mathx.Pi / 180); desk?.Straight(); break; case "end": m.state.clock = N(1, 1); break;
                case "beast": foreach (Actor x in m.state.actors) if (x != me) { x.used = false; m.brains[x.index] = null; } v.used = true; v.connected = false; v.team = Team.Infected; v.life = Life.Active; v.variant = Enum.TryParse(w[1], true, out Variant kin) ? (byte)kin : (byte)0; v.creature = v.variant != 0 ? Breed.Of(kin).from : E<Creature>(1); Match.Mend(v); v.act = Act.None; Vec3 f = me.pose.headRot.Forward.Flat.Normalized, at = me.pose.head + f * N(2, 2) + Vec3.FromYaw(me.pose.headRot.Yaw + Mathx.Pi / 2) * N(3, 0); if (m.place.world.Raycast(at, at + Vec3.Down * 9, out Hit h, ColliderFlags.Minor)) at = h.position + Vec3.Up * Hitbox.Height(v.creature); v.pose = Pose.At(at, (float)Math.Atan2(-f.x, -f.z) + N(4, 0)); v.history.Clear(); break;
                case "hit": Vec3 way = (v.pose.head - me.pose.head).Flat.Normalized; HitZone z = E<HitZone>(1); Vec3 on = (z == HitZone.Head ? v.pose.head : z == HitZone.ArmLeft ? v.pose.left : z == HitZone.ArmRight ? v.pose.right : z == HitZone.Legs ? v.pose.head + Vec3.Down * Hitbox.Height(v.creature) * 0.75f : v.pose.Chest) - way * 0.14f + new Vec3(N(5, 0), N(6, 0), 0); v.immune = 0; m.Wound(v, me, E<Harm>(2), N(3, 20), N(4, 5), z, on, way); break;
                case "die": m.Die(v, me, w.Length > 1 ? E<Harm>(1) : Harm.Blunt); break; case "burn": m.Ignite(v, me, N(1, 6)); break;
                case "give": Item it = m.Spawn(E<ItemKind>(1), me.pose.right, 0, Match.Charges(E<ItemKind>(1))); m.Apply(me.index, new Command { kind = CommandKind.Take, target = it.index, hand = (int)N(2, 1), position = it.position }); break;
                case "hurt": me.immune = 0; m.Hurt(me, null, N(1, 30), Vec3.Zero); break;
                case "say": Vec3 there = me.pose.head + me.pose.headRot.Forward.Flat.Normalized * N(2, 2); if (m.place.world.Raycast(there, there + Vec3.Down * 9, out Hit fl, ColliderFlags.Minor)) there = fl.position; m.Say(E<EventKind>(1), -1, -1, there, N(3, 0), (int)N(4, 0)); break;
                case "scar": SiteRecord site = m.solo?.book.Site(m.level.id); Vec3 by = me.pose.head + me.pose.headRot.Forward.Flat.Normalized * N(3, 2) + Vec3.FromYaw(me.pose.headRot.Yaw + Mathx.Pi / 2) * N(4, 0); site?.Set(E<Change>(1), 0, by, (uint)N(5, 1), (int)N(2, 0)); break; case "grow": foreach (DeviceDef d in m.level.devices) if (d.kind == DeviceKind.GrowthNode) { DeviceNow g = m.state.devices[d.id]; g.value = g.goal = Solo.Stages[(int)N(1, 4)]; g.timer = 30; g.health = 5; } break; case "break": foreach (DeviceDef d in m.level.devices) if (Vec3.Distance(d.position, me.pose.head) < N(1, 3)) m.Break(d.id, me, 99); break;
                case "go": m.Warp(me, new Vec3(N(1, 0), N(2, 0.7f), N(3, 0)), N(4, 0)); break; case "wet": m.Say(EventKind.Vapor, -1, -1, me.pose.head + me.pose.headRot.Forward * 1.5f, 1, (int)Ammo.Clean); break;
                case "cast": { still = false; Item staff = null; for (int o = 0; o < 2; o++) if (me.Item(o) >= 0 && m.state.items[me.Item(o)].kind == ItemKind.Staff) staff = m.state.items[me.Item(o)]; if (staff == null) break; staff.mode = (byte)N(1, 0); staff.charge = 100; staff.beat = 0; m.Apply(me.index, new Command { kind = CommandKind.Fire, hand = staff.hand, target = -1, position = me.pose.Hand(staff.hand) + Vec3.Up * 0.45f, direction = (me.pose.headRot.Forward + Vec3.Up * N(3, 0)).Normalized }); for (float t = 0; t < N(2, 0.3f); t += 1 / 60f) game.Update(1 / 60f, was); still = true; break; }
                case "lore": m.Lore(me, N(1, 100)); break; case "mage": m.Teach(me, ArtInfo.Total((int)N(1, 250)), new byte[ArtInfo.Count], (byte)ArtInfo.RankOf((int)N(1, 250))); break;
                case "art": { still = false; int art = (int)N(1, 0), least = Math.Max(ArtInfo.Of(art).level, (int)N(4, 0)); if (me.mage < least) m.Teach(me, ArtInfo.Total(least), new byte[ArtInfo.Count], (byte)ArtInfo.RankOf(least)); me.mana = ArtInfo.Mana(me.mage); Array.Clear(me.rests, 0, me.rests.Length); if (me.wand == 0) m.Apply(me.index, new Command { kind = CommandKind.Wand, hand = 1, target = 1 }); me.immune = 60; m.Apply(me.index, new Command { kind = CommandKind.Art, hand = 1, target = art, position = Mage.Tip(me.pose.right, me.pose.rightRot), direction = (me.pose.headRot.Forward + Vec3.Up * N(3, 0)).Normalized }); for (float t = 0; t < N(2, 0.5f); t += 1 / 60f) game.Update(1 / 60f, was); still = true; break; }
                case "go_on": still = false; for (float t = 0; t < N(1, 0.5f); t += 1 / 60f) game.Update(1 / 60f, was); still = true; break;
                case "ally": { Actor o = m.state.actors[6]; o.used = true; o.connected = false; o.team = Team.Survivor; o.life = Life.Active; o.creature = Creature.None; Match.Mend(o); Vec3 to = me.pose.headRot.Forward.Flat.Normalized; Vec3 p = me.pose.head + to * N(3, 2.2f) + Vec3.FromYaw(me.pose.headRot.Yaw + Mathx.Pi / 2) * N(4, 0); if (m.place.world.Raycast(p, p + Vec3.Down * 9, out Hit low, ColliderFlags.Minor)) p = low.position + Vec3.Up * 0.67f; o.pose = Pose.At(p, (float)Math.Atan2(-to.x, -to.z) + N(5, 0)); o.pose.flags |= 16; o.history.Clear(); m.Teach(o, ArtInfo.Total((int)N(1, 1)), new byte[ArtInfo.Count], (byte)ArtInfo.RankOf((int)N(1, 1))); o.wand = 2; o.guise = (Guise)(int)N(2, 0); o.shieldLeft = o.divineLeft = o.wingsLeft = o.godLeft = o.phoenixLeft = 0; if ((o.guise & Guise.Shield) != 0) { o.shieldLeft = 60; o.shield = 50; } if ((o.guise & Guise.Divine) != 0) o.divineLeft = 60; if ((o.guise & Guise.Wings) != 0) o.wingsLeft = 60; if ((o.guise & Guise.God) != 0) o.godLeft = 60; if ((o.guise & Guise.Phoenix) != 0) o.phoenixLeft = 60; break; }
                case "still": still = N(1, 0) > 0.5f; break; case "gore": game.settings.gore = (byte)N(1, 2); break;
            }
        }
        [JSExport] internal static void Restart() => game.body.arms.Restart();
        [JSExport] internal static void Pause(bool on) => game.Pause(on);
        [JSExport] internal static string Me() => game.profile.name;
        [JSExport] internal static string Failed() { string f = failed; failed = ""; return f; }
        /// <summary>What a test wants to know.</summary>
        [JSExport] internal static string Now()
        {
            MatchState s = game.State; Vec3 h = game.body.pose.head; return FormattableString.Invariant($"{{\"level\":\"{level}\",\"match\":{(game.InMatch ? "true" : "false")},\"phase\":\"{s.phase}\",\"mode\":\"{s.mode}\",\"clock\":{s.clock:F2},\"seat\":{game.Seat},\"team\":\"{(game.InMatch ? s.actors[game.Seat].team.ToString() : "")}\",\"players\":{game.Lobby?.Count ?? 0},\"code\":\"{game.Lobby?.code}\",\"host\":{(game.IsHost ? "true" : "false")},\"shared\":{(game.Shared ? "true" : "false")},\"waiting\":\"{game.Waiting}\",\"notice\":\"{game.Notice}\",\"head\":[{h.x:F2},{h.y:F2},{h.z:F2}],\"room\":\"{game.place.level.RoomAt(h)?.name}\",\"parts\":{stage.parts.Count},\"ahead\":\"{game.Ahead}\",\"solo\":\"{(game.Run is Story t ? "M" + (t.info.index + 1) + " " + t.Result : game.Run is Solo o ? o.GetType().Name + " " + o.Result : "")}\",\"magic\":{game.magic.count},\"held\":\"{(game.mage.held >= 0 ? ((Art)game.mage.held).ToString() : "")}\",\"draws\":{(game.mage.drawing ? 1 : 0)},\"casts\":{game.book.casts},\"guises\":\"{string.Join(",", System.Linq.Enumerable.Select(s.actors, a => (int)a.guise))}\",\"voices\":{game.sound.voices.Count},\"missing\":\"{string.Join(",", game.sound.Missing)}\",\"speakers\":\"{Speakers()}\"}}");
        }
        static string Speakers() { var l = new List<string>(); for (int k = 0; k < MatchState.Players; k++) if (game.Speaker(k).Played > 0) l.Add(k + ":" + game.Speaker(k).Played + "/" + game.Speaker(k).Lost); return string.Join(" ", l); }
        /// <summary>For pictures: puts the player somewhere.</summary>
        [JSExport] internal static void Stand(float x, float y, float z, float yaw) { game.body.Put(new Vec3(x, y, z), yaw); desk?.Straight(); }

        // ---- the career is written down by the browser

        static long saved; static long Stamp() { long t = 0; foreach (string f in careers) { string p = Path.Combine(Folder, f); if (File.Exists(p)) t = t * 31 + File.GetLastWriteTimeUtc(p).Ticks; } return t; }
        [JSExport] internal static byte[] Saved(string name) { string p = Path.Combine(Folder, name); return File.Exists(p) ? File.ReadAllBytes(p) : null; }
        /// <summary>What another tab of the same player has written down. It is taken only if it holds more.</summary>
        [JSExport] internal static void Offer(byte[] d) => game.shelf.Offer(d);
        [JSExport] internal static bool Changed(bool now) { if (now) game.Save(); long t = Stamp(); if (t == saved) return false; saved = t; return true; }

        // ---- online play: the page connects, the game decides

        [JSExport] internal static string Wishes() => online.Wishes();
        [JSExport] internal static void Online(bool ready, string status, string account, string tag) => online.Tell(ready, status, account, tag);
        [JSExport] internal static void Opened(int wish, int line, string code, string error) => online.Opened(wish, line, code, error);
        [JSExport] internal static void Friends(string list) => online.Known(list);
        [JSExport] internal static void Said(int wish, string text) => online.Said(wish, text);
        [JSExport] internal static void Invitation(string from, string code) => online.Call(from, code);
        /// <summary>A packet for the page to carry.</summary>
        internal static void Post(int line, int peer, byte[] d, int length) { int size = 12 + (length + 3 & ~3); if (mailed + size > Bytes) return; int* h = (int*)(mailOut + mailed); h[0] = line; h[1] = peer; h[2] = length; Marshal.Copy(d, 0, (IntPtr)(mailOut + mailed + 12), length); mailed += size; }

        // ---- one frame

        static void F(float v) => o[n++] = v; static void F(Vec3 v) { o[n] = v.x; o[n + 1] = v.y; o[n + 2] = v.z; n += 3; } static void F(Vec4 v) { o[n] = v.x; o[n + 1] = v.y; o[n + 2] = v.z; o[n + 3] = v.w; n += 4; } static void F(Quat q) { o[n] = q.x; o[n + 1] = q.y; o[n + 2] = q.z; o[n + 3] = q.w; n += 4; } static void I(int v) => ((int*)o)[n++] = v;
        static void F(float[] a, int from, int count) { a.AsSpan(from, count).CopyTo(new Span<float>(o + n, count)); n += count; }

        const int DtAt = 0, DeskAt = 1, HeadAt = 2, HandsAt = 9, KeysAt = 23, DeskKeys = 40, MailAt = 60, SpeechAt = 61, MicAt = 62, MicRate = 63, MicData = 64, DeskMore = 8300;
        static Vec3 V(int a) => new Vec3(i[a], i[a + 1], i[a + 2]); static Quat Q(int a) => new Quat(i[a], i[a + 1], i[a + 2], i[a + 3]).Safe(); static bool B(int a) => i[a] > 0.5f;
        static RigInput Rig(ref float dt)
        {
            game.desk = B(DeskAt) ? desk ??= new DeskPlayer(game) : null; if (game.desk != null) { int k = DeskKeys; return desk.Slowly(new DeskKeys { ahead = i[k], side = i[k + 1], lookX = i[k + 2], lookY = i[k + 3], jump = B(k + 4), duck = B(k + 5), use = B(k + 6), fire = B(k + 7), second = B(k + 8), swap = B(k + 9), power = B(k + 10), stow = B(k + 11), hurl = B(k + 12), drop = B(k + 13), band = B(k + 14), menu = B(k + 15), talk = B(k + 16), help = B(k + 17), run = B(k + 18), slot = (int)i[DeskMore], free = B(DeskMore + 1), x = i[DeskMore + 2], y = i[DeskMore + 3], aspect = i[DeskMore + 4], magic = MagicKeys.Of(game.settings.keys, (uint)i[DeskMore + 5] | (uint)i[DeskMore + 6] << 16) | (int)i[DeskMore + 7], scroll = (int)i[DeskMore + 8], pressed = (int)i[DeskMore + 9] }, ref dt); }
            var r = new RigInput(); r.body.head = V(HeadAt); r.body.headRot = Q(HeadAt + 3); int h = HandsAt, b = KeysAt; r.body.left = V(h); r.body.leftRot = RigInput.Around(Q(h + 3), 0); r.body.right = V(h + 7); r.body.rightRot = RigInput.Around(Q(h + 10), 1);
            r.body.leftGrip = B(b); r.leftTrigger = B(b + 1); r.leftLow = B(b + 2); r.leftHigh = B(b + 3); r.leftStick = B(b + 4); r.leftX = i[b + 5]; r.leftY = i[b + 6]; r.body.rightGrip = B(b + 7); r.rightTrigger = B(b + 8); r.rightLow = B(b + 9); r.rightHigh = B(b + 10); r.rightStick = B(b + 11); r.rightX = i[b + 12]; r.rightY = i[b + 13]; r.menu = B(b + 14); return r;
        }

        static int Sent() { int k = mailed; mailed = 0; return k; }
        /// <summary>The page is being closed: says goodbye, so that somebody else can take over at once.</summary>
        [JSExport] internal static int Goodbye() { game.Leave(); return Sent(); }
        /// <summary>One step of the game. Gives back how many bytes of packets are waiting to be carried.</summary>
        [JSExport] internal static int Frame()
        {
            float dt = i[DtAt]; if (!(dt >= 0)) dt = 0; byte* m = mailIn, end = mailIn + (int)i[MailAt]; while (m < end) { int* h = (int*)m; online.Deliver(h[0], h[1], m + 12, h[2]); m += 12 + (h[2] + 3 & ~3); }
            int mic = Math.Min((int)i[MicAt], pcm.Length); game.hasMicrophone = i[MicRate] > 0; if (mic > 0) { new Span<float>(i + MicData, mic).CopyTo(pcm); game.Microphone(pcm, mic, (int)i[MicRate]); }
            try { float last = dt; RigInput rig = Rig(ref last); was = rig; if (!still) game.Update(last, rig); } catch (Exception e) { failed = e.ToString(); }
            Write(dt); return Sent();
        }

        static RigInput was; static bool still;
        static void Write(float dt)
        {
            PlayerBody body = game.body; ArmLocomotion a = body.arms; Settings s = game.settings; n = 0; F(stage.time); F(stage.fog); F(stage.exposure); F(stage.fogColor); F(stage.Dark); F(stage.Vignette); int lamps = 0; for (int k = 0; k < Stage.Lamps; k++) if (stage.lampAt[k].w > 0) lamps++; F(lamps);
            int at = 0; for (int k = 0; k < Stage.Lamps; k++) if (stage.lampAt[k].w > 0) { n = 9 + at * 4; F(stage.lampAt[k]); n = 33 + at * 3; F(stage.lampColor[k]); at++; } n = 51; F(a.rig); F(a.yaw); F(body.pose.head); F(game.desk != null ? body.pose.headRot * game.magic.Tremble : body.pose.headRot); /* 62 */ F(game.sound.Echo); F(game.Under(body.pose.head) ? 1 : 0); F(s.quality); F(s.rate); F(s.dynamicResolution ? 1 : 0); F(s.microphone && !game.Alone ? 1 : 0); F(game.InMatch ? 1 : 0); F(online.Wants ? 1 : 0); F(Number(level)); /* 71 */ F(s.field); F(game.desk != null && game.desk.Cursor ? 1 : 0); F(game.screens.Paused ? 1 : 0); F(game.body.still ? 1 : 0); F(game.Pain); /* 76 */ F(s.signs ? 1 : 0);
            int table = 80, section = 0; n = 100; void Next() { ((int*)o)[table + section++] = n; }
            Next(); I(stage.power.Length); for (int k = 0; k < stage.power.Length; k++) { F(k < game.sight.seen.Length && game.sight.seen[k] ? 1 : 0); F(stage.power[k]); }
            Next(); I(stage.parts.Count); for (int k = 0; k < stage.parts.Count; k++) { Part p = stage.parts[k]; I(Number(p.mesh)); I(stage.partRoom[k]); F(p.at); F(p.turn); F(p.scale); F(p.lamp); F(stage.partLight, k * 18, 18); }
            Next(); int count = n; I(0); foreach (BodyShot b in stage.bodies) { if (!b.shown || b.solid < 0.02f) continue; ((int*)o)[count]++; I((int)b.kind); I(b.own ? 1 : 0); I(b.room); F(b.at); F(b.light, 0, 18); F(b.suit); F(b.trim); F(b.glow); F(b.gloveL); F(b.gloveR); F(b.face); F(b.face2); F(b.pulse); F(b.infected); F(b.pattern); F(b.flash); F(b.solid); F(b.inner); F(b.smear); F(b.wounds, 0, 32); F(b.bones, 0, BodyShot.Most * 12); }
            Next(); I(stage.puffCount); I((int)puffs.AddrOfPinnedObject()); I(game.magic.count); I((int)spells.AddrOfPinnedObject());
            Next(); count = n; I(0); foreach (Panel p in game.screens.panels) Slab(p, count);
            Next(); for (int h = 0; h < 2; h++) { Beam b = game.screens.beams[h]; F(b.on ? 1 : 0); F(b.from); F(b.to); }
            Quat inv = body.pose.headRot.Inverse; Vec3 ear = body.pose.head; Next(); count = n; I(0); foreach (SoundVoice v in game.sound.voices) { if (v.ended || v.delay > 0) continue; ((int*)o)[count]++; I(v.serial); I(Number(v.clip.name)); F(v.loop ? 1 : 0); F(v.offset); F(v.pitch); F(inv * (v.seems - ear)); F(v.gain); F(v.muffle); F(v.wet); F(v.flat ? 1 : 0); F(v.bus == Bus.Music ? 1 : 0); }
            Next(); I(body.buzzes.Count); foreach (Buzz b in body.buzzes) { F(b.hand); F(b.strength); F(b.seconds); }
            Next(); count = n; I(0); int want = Math.Min((int)i[SpeechAt], pcm.Length); for (int k = 0; k < MatchState.Players; k++) { Mouth m = game.mouths[k]; VoicePlayer p = game.Speaker(k); if (k == game.Seat || want <= 0) continue; p.Read(pcm, want, 48000, ref phases[k]); if (m.gain < 0.0005f || !p.Talking) continue; ((int*)o)[count]++; I(k); I(want); F(inv * (m.at - ear)); F(m.gain * 1.6f); F(m.muffle); F(m.flat ? 0 : 0.2f + game.sound.Echo * 0.5f); F(m.flat ? 1 : 0); F(pcm, 0, want); }
            Traces t = game.traces; Next(); I(t.spots); for (int k = 0; k < t.spots; k++) F(t.spotAt[k]); for (int k = 0; k < t.spots; k++) F(t.spotIs[k]); I(t.shades); for (int k = 0; k < t.shades; k++) F(t.shadeAt[k]); for (int k = 0; k < t.shades; k++) F(t.shadeTo[k]);
        }

        static void Slab(Panel p, int count)
        {
            if (!p.shown || p.bright <= 0.01f || p.ui.Count == 0) return; if (!p.glass) { if (Vec3.Dot(game.body.pose.head - p.at, p.Facing) < 0) return; Room r = game.place.level.RoomAt(p.at + p.Facing * 0.1f); if (r != null && r.id < game.sight.seen.Length && !game.sight.seen[r.id]) return; }
            int size = p.ui.Count, fresh = !sent.TryGetValue(p, out int v) || v != p.version ? 1 : 0; if (n + 32 + size * 10 > Words - 60000) return; ((int*)o)[count]++; sent[p] = p.version; I(Number("panel " + p.id)); I(p.over ? 2 : p.glass ? 1 : 0); F(p.at); F(p.turn); F(p.bright); I(size); I(fresh); if (fresh == 0) return; fixed (UiPoint* from = p.ui.points) Buffer.MemoryCopy(from, o + n, size * 40L, size * 40L); n += size * 10;
        }
    }
}
