using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Sockets;

namespace Outbreak.Simulation
{
    /// <summary>What the game is made of that does not change: where it may write, its letters, its sounds and the bones of its bodies.</summary>
    public sealed class GameFiles { public string folder = ""; public Letters letters; public SoundBank bank; public Func<Creature, Bone[]> bones; /// <summary>A browser cannot open a line to the local network.</summary>
        public bool network = true; }

    /// <summary>Somebody's voice as it reaches this player: from where, how loud and how dull.</summary>
    public struct Mouth { public Vec3 at; public float gain, muffle; public bool flat; }

    /// <summary>
    /// The whole game apart from the headset, the screen and the loudspeakers. It is always in a lobby: a new one belongs to the player alone until
    /// others are let in. An engine gives it the movements of the player once a frame and then draws, plays and shakes what it finds here.
    /// </summary>
    public sealed class Game : IDisposable
    {
        public readonly GameFiles files; public Settings settings; public Profile profile; /// <summary>What somebody has done alone. A file of its own, that never goes anywhere.</summary>
        public readonly SoloSave alone; /// <summary>What the player knows of magic, and the hands that use it.</summary>
        public readonly GrimoireShelf shelf; public readonly Mage mage; public Grimoire book => shelf.book; public readonly Balance balance; public readonly SoundDirector sound; public readonly Particles particles = new Particles(); public readonly Magic magic; public readonly Remains remains; public readonly Unrest unrest; public readonly Traces traces; public readonly Cast cast; public readonly PlayerBody body; public readonly Screens screens; /// <summary>What is to be drawn, if somebody draws.</summary>
        public Stage stage; /// <summary>Set as long as somebody plays with keys and a mouse; null with a headset.</summary>
        public DeskPlayer desk { get => sits; set { if (sits != null && value != sits) sits.Leave(); sits = value; } } DeskPlayer sits; public IOnline online = new NoOnline();
        public GameSession session { get; private set; } public ClientSession Client => session?.Client; public int Seat => Client?.Seat ?? -1; public LobbyState Lobby => Client?.Lobby;
        /// <summary>What is true where the player stands: the match, or the holding area at rest.</summary>
        public MatchState State { get; private set; } public MatchWorld place { get; private set; } public bool InMatch => live != null; public Sight sight { get; private set; } public Actor Me => live != null && Seat >= 0 ? live.actors[Seat] : null; public float time { get; private set; }
        /// <summary>The place has changed: whoever draws it has to fetch it, and sets loading until that is done.</summary>
        public event Action<string> Moved; public bool loading; public float Dark => loading || arriving > 0 ? 1 : body.Dark;
        public Func<ITransport> openLine = () => new UdpTransport(UdpTransport.DefaultPort), callLine = () => new UdpTransport(); public Func<string, Finder> openFinder = c => new Finder(c); public Func<DateTime> utc = () => DateTime.UtcNow;

        MatchState live; readonly MatchState idle = new MatchState { level = "lobby", phase = MatchPhase.Lobby }; readonly Dictionary<string, MatchWorld> worlds = new Dictionary<string, MatchWorld>(); float arriving, saveIn = -1; bool booked; ClientSession hooked;

        public Game(GameFiles files, Balance balance = null, IOnline online = null)
        {
            this.files = files; this.balance = balance ?? new Balance(); if (online != null) this.online = online; settings = SaveFile.Read(PathOf("settings.sav"), () => new Settings(), x => x.Io); profile = SaveFile.Read(PathOf("profile.sav"), () => new Profile(), x => x.Io); alone = SaveFile.Read(PathOf(Descent), () => new SoloSave(), x => x.Io);
            shelf = new GrimoireShelf(files.folder == "" ? "" : PathOf("grimoire.sav")) { tell = Tell }; mage = new Mage(this); shelf.changed = () => { shelf.dirty = true; Changed(); };
            if (profile.token == 0) { profile.token = Protocol.NewToken(); ushort number = (ushort)(new Rng((uint)profile.token).Next() % 1000); profile.name = "SUBJECT " + number.ToString("000"); profile.outfit.number = number; profile.outfit.suit = (byte)(number % 4); SaveSoon(0); }
            sound = new SoundDirector(files.bank, settings, (uint)profile.token); remains = new Remains(particles); magic = new Magic(this); unrest = new Unrest(particles); traces = new Traces(particles, remains); cast = new Cast(files.bones); cast.fell = (at, c) => { particles.Fell(at, c); sound.Fell(at, c); }; remains.landed = (at, v, flesh) => sound.Splat(at, v); traces.heard = unrest.heard = (name, at, loud, far, pitch) => sound.Told(new Cue { sound = name, at = at, loud = loud, range = far, pitch = pitch }); body = new PlayerBody(settings, this.balance) { send = c => { if (live != null) Client.Send(c); }, moved = e => { sound.Moved(e); particles.Moved(e); traces.Moved(e); } }; body.mage = mage; body.Pressed += name => { if (name == "ready") ToggleReady(); };
            idle.Fit(Levels.Get("lobby").devices.Count); screens = new Screens(this); this.online.Invited += (who, code) => { if (settings.allowInvites && !InMatch) screens.Invite(who, code); }; OpenOwn(new MatchRules(), false); Go("lobby", idle);
        }

        // ---- who this is

        string PathOf(string name) => Path.Combine(files.folder, name);
        public string Account => online.Ready && online.Account != "" ? online.Account : "lan-" + Protocol.Proof(profile.token).ToString("x");
        Identity Me_() { Identity i = profile.Identity(Account); i.declines = settings.declineAlpha; i.voiceOff = !settings.microphone && settings.voice < 0.01f; i.arts = book.xp; i.skill = book.Skills(); i.wand = book.Look; return i; }
        /// <summary>Name, clothes or a setting that others have to know of: tell them, and write it down.</summary>
        public void Changed() { settings.Clean(); if (Client != null) { Identity a = Me_(), b = Client.me; if (a.name != b.name || a.look != b.look || a.lookHead != b.lookHead || a.lookBack != b.lookBack || a.level != b.level || a.declines != b.declines || a.voiceOff != b.voiceOff || a.arts != b.arts || a.wand != b.wand || !((ReadOnlySpan<byte>)a.skill).SequenceEqual(b.skill)) { b.arts = a.arts; b.skill = a.skill; b.wand = a.wand; b.name = a.name; b.look = a.look; b.lookHead = a.lookHead; b.lookBack = a.lookBack; b.level = a.level; b.declines = a.declines; b.voiceOff = a.voiceOff; Client.ProfileChanged(); } } SaveSoon(1.5f); }
        void SaveSoon(float s) => saveIn = saveIn < 0 ? s : Math.Min(saveIn, s);
        public bool SaveFailed { get; private set; } /// <summary>The service has said what it keeps of the grimoire; before that, nothing is written over it.</summary>
        bool bookAsked, bookAsks;
        public void AskBook() { if (bookAsked || bookAsks || !online.Ready) return; bookAsks = true; online.Load("grimoire", d => { shelf.Offer(d); bookAsked = true; bookAsks = false; }); }
        public void Save() { saveIn = -1; if (files.folder == "") return; bool all = SaveFile.Write(PathOf("profile.sav"), profile.Io) & SaveFile.Write(PathOf("settings.sav"), settings.Io); if (descended) { bool kept = SaveFile.Write(PathOf(Descent), alone.Io); descended = !kept; all &= kept; } all &= shelf.Save(); SaveFailed = !all; if (online.Ready) { online.Save("profile", SaveFile.Seal(profile.Io)); if (shelf.state != GrimoireShelf.State.Trying && bookAsked) online.Save("grimoire", SaveFile.Seal(book.Io)); } }

        // ---- lobbies

        /// <summary>What went wrong or right just now, for the screens to say.</summary>
        public string Notice { get; private set; } = ""; public float NoticeLeft { get; private set; } public bool NoticeBad { get; private set; } public void Tell(string text, bool bad = false) { Notice = text; NoticeLeft = Math.Max(5, text.Length * 0.07f); NoticeBad = bad; if (bad) sound?.Flat("ui_no", 0.6f, 1, 0, Bus.Interface); }
        /// <summary>What the player is waiting for: "" = nothing.</summary>
        public string Waiting => pending != null ? "Connecting…" : opening ? "Opening the lobby…" : seekFor >= 0 ? "Looking for a lobby…" : Coming ? (coming == "training" ? "Bringing the training here… " : "Bringing the place here… ") + (int)(Arrived * 100) + " %" : "";
        GameSession pending; bool opening; float seekFor = -1; GameMode? seekMode; int seekStep; Finder finder; float findIn; public IReadOnlyList<RoomInfo> Rooms => finder != null ? (IReadOnlyList<RoomInfo>)finder.rooms : new RoomInfo[0]; public string Address { get; private set; } = "";
        /// <summary>The match as this machine runs it for everybody, or null.</summary>
        public Match Hosted => session?.Host?.Match;
        public bool IsHost => session != null && session.IsHost; public bool Alone => Lobby == null || Lobby.Count <= 1; public bool Reachable { get; private set; } /// <summary>A line through the online service is open: friends far away can come in.</summary>
        public bool Shared { get; private set; } readonly List<IDisposable> old = new List<IDisposable>();

        void Drop() { if (session != null) { session.Dispose(); session = null; } if (Shared) { online.Leave(); Shared = false; } hooked = null; }
        void OpenOwn(MatchRules rules, bool isPublic)
        {
            Drop(); ITransport line = null; try { if (files.network) line = openLine?.Invoke(); } catch (SocketException) { } Reachable = line != null; if (Reachable && line is UdpTransport u) Address = UdpTransport.LocalAddress() + ":" + u.Port; session = GameSession.Open(line, Me_(), rules, isPublic, Protocol.NewCode(), balance); Hosts(session.Host); session.onTookOver = Hosts; Hook();
        }
        void Hosts(HostSession h) { h.prepare = Lay; h.unwanted = a => profile.blocked.ContainsKey(a); h.onFinished = r => Note(h, r); }
        /// <summary>One line for every match hosted on this device, to balance the game by. It names nobody and goes nowhere: matches.tsv lies beside the career.</summary>
        void Note(HostSession h, MatchReport r)
        {
            if (files.folder == "" || h.lobby.rules.Solo) return; string p = PathOf("matches.tsv"); string N(float x) => x.ToString("0", CultureInfo.InvariantCulture); try
            {
                var f = new FileInfo(p); if (f.Exists && f.Length > 1 << 20) return; if (!f.Exists) File.WriteAllText(p, "day\tmode\tpeople\tseconds\tfirst infection\textraction\tsurvivors\tescaped\tinfections\trescues\tdowns\tlost connections\ttasks\tstalker/howler/brute/spore\tused\tevents\n");
                File.AppendAllText(p, string.Join("\t", utc().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), h.lobby.rules.mode, h.Humans, N(r.length), N(r.firstInfection), N(r.extractionAt), r.survivors, r.escaped, r.infections, r.rescues, r.downs, r.disconnects, string.Join(" ", r.tasks.Select(t => t.kind + "@" + N(t.at))), string.Join("/", r.classes.Skip(1)), string.Join(", ", r.used.Select(u => u.Key + " " + u.Value)), string.Join(" ", r.eventsRun)) + "\n");
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        void Hook() { ClientSession c = Client; if (c == null || c == hooked) return; hooked = c; coming = ""; c.Happened += Event; c.Warped += (at, yaw) => { if (c != Client) return; body.Put(at, yaw); arriving = 0; }; c.Spoke += Heard; c.MatchEnded += () => { if (c == Client && !booked && live != null) Book(); }; }

        /// <summary>Lets friends in from everywhere: opens a line through the online service. then: with the code, or null if it did not work.</summary>
        public void Share(bool isPublic, Action<string> then = null)
        {
            if (!IsHost) return; session.Host.Open(isPublic); if (!online.Ready || Shared) { then?.Invoke(Lobby.code); return; } opening = true; GameSession s = session; online.Host(isPublic, Lobby.rules.mode, profile.name, r => { opening = false; if (s != session) { r.line?.Dispose(); return; } if (r.Failed) { Tell(r.error, true); then?.Invoke(null); return; } session.Host.Listen(r.line); Shared = true; if (r.code != "") session.Host.Open(isPublic, r.code); then?.Invoke(session.Host.lobby.code); });
        }
        public void Close() { if (!IsHost) return; session.Host.Open(false); if (Shared) { online.Leave(); Shared = false; } }

        /// <summary>Walks into the best open lobby there is. If there is none, this one is opened, so that the next who looks finds it.</summary>
        public void QuickPlay(GameMode? mode) { coming = ""; if (Waiting != "" || InMatch) return; seekFor = 0; seekMode = mode; seekStep = 0; }
        public void StopLooking() { coming = ""; wish = null; seekFor = -1; if (pending != null) { pending.Dispose(); pending = null; } }
        void Seek(float dt)
        {
            if (seekFor < 0 || pending != null || opening) return; seekFor += dt; if (seekStep == 0) { seekStep = 1; if (online.Ready) { opening = true; online.Quick(seekMode, r => { opening = false; if (seekFor < 0) { r?.line?.Dispose(); return; } if (r != null && !r.Failed) { seekFor = -1; Enter(GameSession.Join(r.line, r.peer, r.code, Me_(), balance)); } }); return; } }
            RoomInfo best = null; if (finder != null) foreach (RoomInfo r in finder.rooms) if (r.isPublic && !r.playing && r.version == Protocol.Version && r.players < MatchState.Players && (seekMode == null || r.mode == seekMode) && r.code != Lobby?.code && (best == null || r.players > best.players)) best = r; if (best != null && seekFor > 0.9f) { seekFor = -1; Join(best); return; }
            if (seekFor < 3.2f && files.network) return; seekFor = -1; if (!IsHost) return; if (Alone) Rules(MatchRules.For(seekMode ?? GameMode.Outbreak)); Share(true); Client.SetReady(true); Tell(Reachable || online.Ready ? "Nobody else is waiting, so your lobby is now open to everyone. Bots take the empty places." : "There is no network. Bots take the other places.");
        }
        public void Join(RoomInfo r) { if (r.version != Protocol.Version) { Tell(Protocol.Explain(Refusal.Version), true); return; } ITransport line; try { line = callLine(); } catch (SocketException) { Tell("This headset has no network.", true); return; } Enter(GameSession.Join(line, r.address, r.code, Me_(), balance)); }
        /// <summary>By code: first on this network, then through the online service. An address works too.</summary>
        public void Join(string code)
        {
            coming = ""; code = (code ?? "").Trim().ToUpperInvariant(); if (code.Length < 4 || Waiting != "") return; if (string.Equals(code, Lobby?.code, StringComparison.OrdinalIgnoreCase)) { Tell("That is this lobby."); return; } codeWanted = code; codeFor = files.network ? 0 : 9; try { codeFinder?.Dispose(); codeFinder = files.network ? openFinder(code) : null; } catch (SocketException) { codeFinder = null; }
        }
        Finder codeFinder; string codeWanted = ""; float codeFor; public bool LooksForCode => codeWanted != "";
        void SeekCode(float dt)
        {
            if (codeWanted == "") return; codeFor += dt; codeFinder?.Update(dt); RoomInfo r = codeFinder?.ByCode(codeWanted); if (r != null) { string c = codeWanted; codeWanted = ""; codeFinder.Dispose(); codeFinder = null; r.code = c; Join(r); return; } if (codeFor < 2.6f) return; string code = codeWanted; codeWanted = ""; codeFinder?.Dispose(); codeFinder = null;
            if (!online.Ready) { Tell("There is no lobby with the code " + code + (files.network ? " on this network. " : ". ") + online.Status, true); return; } opening = true; online.Join(code, x => { opening = false; if (x == null || x.Failed) { Tell(x?.error ?? "There is no lobby with that code.", true); return; } Enter(GameSession.Join(x.line, x.peer, x.code, Me_(), balance)); });
        }
        void Enter(GameSession s) { pending?.Dispose(); pending = s; }
        void Arrive(float dt)
        {
            if (pending == null) return; pending.Update(dt, body.pose); if (pending.Status == SessionStatus.Ended) { Tell(pending.Ended, true); pending.Dispose(); pending = null; } else if (pending.Status == SessionStatus.Online) { GameSession s = pending; pending = null; Drop(); session = s; session.onTookOver = h => { Hosts(h); if (s.Turns) { Shared = true; tellIn = 0; } }; Shared = false; Hook(); sound.Flat("ui_go", 0.6f, 1, 0, Bus.Interface); foreach (Seat q in Lobby.seats) if (q.taken && profile.blocked.ContainsKey(q.account)) Tell("Somebody you blocked is in this lobby. You will not hear them."); }
        }
        /// <summary>Back into a lobby of one's own.</summary>
        public void Leave() { StopLooking(); OpenOwn(new MatchRules(), false); }

        /// <summary>How much of a place has arrived on this device, from 0 to 1. A browser has to fetch it first; everywhere else it is there.</summary>
        public float Fetched(string level) => fetched.TryGetValue(level, out float part) ? part : 1; public readonly Dictionary<string, float> fetched = new Dictionary<string, float>();
        /// <summary>Somebody wants to begin, but the place has not arrived yet. They wait where there is light, and it begins by itself.</summary>
        public bool Coming => coming != ""; public string Going => coming; string coming = ""; bool comingAll;
        /// <summary>In a browser: how much of the game is kept on this device, 1 = it starts without a network. Below 0 everywhere else, where that goes without saying.</summary>
        public float stored = -1;
        /// <summary>How much of what is waited for is there. Whoever goes down alone also needs the two large bodies.</summary>
        public float Arrived => wish != null ? Math.Min(Fetched(coming), Fetched("bodies")) : Fetched(coming);
        /// <summary>The place that is wanted now, or that somebody alone will most likely want next. "" if there is none. A browser fetches it ahead of time.</summary>
        public string Ahead { get { if (coming != "") return coming; Solo s = Run; if (s is Story y && y.Result == Outcome.Won) return y.info.index + 1 < SoloSave.Missions ? MissionInfo.Of(y.info.index + 1).level : ""; if (alone.contract != null && (s == null ? !InMatch : s is Expedition && s.Result == Outcome.Won)) return alone.contract.Where.level; return InMatch ? "" : MissionInfo.Of(alone.going?.mission ?? Math.Min(alone.Reached, SoloSave.Missions - 1)).level; } }
        bool Holds(string level, bool all, bool one = false) { if (Fetched(level) >= 1 && (!one || Fetched("bodies") >= 1)) return false; coming = level; comingAll = all; return true; }
        void Come() { if (coming == "") return; if (InMatch && wish == null || Lobby == null) { coming = ""; return; } if (Arrived < 1) return; coming = ""; if (wish != null) { SoloPlan p = wish; wish = null; if (CanDescend) Start(p); return; } if (comingAll) Begin(); else if (Mine != null && !Mine.ready) ToggleReady(); }

        public void ToggleReady() { Seat s = Mine; if (s == null || InMatch) return; if (Coming) { coming = ""; sound.Flat("ui_slide", 0.7f, 1, 0, Bus.Interface); return; } if (!s.ready && Holds(Lobby.rules.level, false)) { sound.Flat("ui_ok", 0.7f, 1, 0, Bus.Interface); return; } Client.SetReady(!s.ready); sound.Flat(s.ready ? "ui_slide" : "ui_ok", 0.7f, 1, 0, Bus.Interface); } public Seat Mine => Lobby != null && Seat >= 0 ? Lobby.seats[Seat] : null;
        /// <summary>Hide and seek is being played.</summary>
        public bool Seeks => InMatch && State != null && State.mode == GameMode.HideSeek;
        /// <summary>Whoever runs the lobby can take everybody back to it.</summary>
        public bool MatchHost => InMatch && IsHost; public void ToLobby() { if (MatchHost) session.Host.Back(); }
        /// <summary>After a round of hide and seek: stay for the next.</summary>
        public void NextRound() { Seat s = Mine; if (s == null || live == null || live.phase != MatchPhase.Results) return; Client.SetReady(!s.ready); sound.Flat(s.ready ? "ui_slide" : "ui_ok", 0.7f, 1, 0, Bus.Interface); }
        /// <summary>The host may begin at once; bots take the places that are empty.</summary>
        public void Begin() => Begin(Lobby?.rules.level); void Begin(string level) { if (IsHost && !InMatch && !Holds(level, true)) Client.StartNow(); }
        public void Solo(GameMode mode) { if (!IsHost || InMatch || MatchRules.For(mode).Solo) return; MatchRules r = mode == GameMode.HideSeek ? MatchRules.For(Lobby.rules.seek) : MatchRules.For(mode); Rules(r); session.Host.Open(false); Begin(r.level); }
        public void Rules(MatchRules r) { if (IsHost && !InMatch) { r.Clean(); Client.SetRules(r); } }
        MatchRules before; public bool CanTrain => IsHost && Alone && !InMatch;
        public void Train() { if (!CanTrain) { Tell("Training is for one. Leave this lobby first.", true); return; } before = Lobby.rules.mode == GameMode.Training ? new MatchRules() : Lobby.rules; session.Host.Open(false); MatchRules r = MatchRules.For(GameMode.Training); Rules(r); Begin(r.level); }

        // ---- alone

        const string Descent = "descent.sav"; bool descended; SoloPlan plan, wish; float standsStill;
        /// <summary>The run of somebody who plays alone, or null.</summary>
        public Solo Run => live != null && session?.Host?.Match is Match m && m.state.seed == live.seed ? m.solo : null;
        /// <summary>Playing alone needs no network and nobody else: only a lobby with nobody else in it.</summary>
        public bool CanDescend => IsHost && Alone && (!InMatch || Run != null);
        /// <summary>Something in the career of one who plays alone has changed.</summary>
        public void Kept(float within = 0.5f) { descended = true; Reward(); SaveSoon(within); }
        /// <summary>What was done alone brings things to wear.</summary>
        void Reward() { foreach (var d in Deeds.All) { if (profile.feats.Contains(d.name) || !d.done(alone)) continue; profile.feats.Add(d.name); foreach (Cosmetic c in Cosmetics.All) if (c.feat == d.name) screens.News("New to wear: " + c.name, "shirt"); } }
        void Lay(Match m) { if (m.rules.Solo && plan != null) plan.Attach(m); }
        /// <summary>Goes down. From the holding area, or from the end of one run straight into the next.</summary>
        public void Descend(SoloPlan p)
        {
            if (!CanDescend) { Tell("This is for one. Leave this lobby first.", true); return; } p.save = alone; if (p.seed <= 1) p.seed = (uint)Protocol.NewToken() | 2; alone.difficulty = (byte)p.difficulty; Kept(); if (Holds(p.level, true, true)) { wish = p; sound.Flat("ui_ok", 0.7f, 1, 0, Bus.Interface); return; } Start(p);
        }
        void Start(SoloPlan p)
        {
            if (before == null && !Lobby.rules.Solo) before = Lobby.rules; if (Shared) Close(); plan = p; HostSession h = session.Host; h.Open(false); MatchRules r = MatchRules.For(p.mode); r.level = p.level; h.lobby.rules = r; h.paused = false; standsStill = 0; h.StartMatch();
        }
        /// <summary>Back up: from the results, or in the middle of it.</summary>
        public void Ascend() { Solo s = Run; if (s == null) return; if (live.phase != MatchPhase.Results) { s.Leave(); s.m.FinishSolo(); } Kept(0); session.Host.paused = false; rising = true; }
        public bool Rising => rising; bool rising;

        public void Go(int mission, Difficulty d, bool plus, bool fresh)
        {
            Checkpoint c = alone.going; if (!fresh && c != null && c.mission == mission) { d = (Difficulty)c.difficulty; plus = c.plus; } else { c = null; alone.going = null; } Descend(new SoloPlan { mode = GameMode.Story, mission = mission, level = MissionInfo.Of(mission).level, difficulty = d, plus = plus, from = c });
        }
        public void Go(Contract c) { alone.contract = c; Descend(new SoloPlan { mode = GameMode.Expedition, contract = c, level = c.Where.level, difficulty = (Difficulty)c.difficulty, seed = c.seed + c.depth }); }
        public void Go(int arena, Difficulty d) => Descend(new SoloPlan { mode = GameMode.LastStand, arena = arena, level = Arena.All[arena].level, difficulty = d });
        /// <summary>To the people who wait in the laundry.</summary>
        public void Visit() { if (!Refuge.Lives(alone)) return; Descend(new SoloPlan { mode = GameMode.Refuge, level = "quarters", difficulty = (Difficulty)alone.difficulty }); }
        /// <summary>Comes up with what has been found.</summary>
        public void Extract() { Contract c = alone.contract; if (c == null || c.finished == 0) return; c.Bank(alone, 1); alone.Count(SoloStat.Extractions); alone.contract = null; Kept(0); }
        /// <summary>The same thing once more: a mission from the last place that was written down, an arena from the first wave.</summary>
        public void Again(bool fresh) { if (plan == null) return; if (plan.mode == GameMode.LastStand) Go(plan.arena, plan.difficulty); else if (plan.mode == GameMode.Story) Go(plan.mission, plan.difficulty, plan.plus, fresh); }

        /// <summary>What a run wants to be said, heard, shown and written down. While something is decided on a screen, it stands still.</summary>
        void Attend(float dt)
        {
            Solo s = Run; sound.solo = s; body.solo = s; HostSession h = session.Host; if (h == null) return; if (s == null) { h.paused = false; body.still = false; sound.paused = false; rising = false; return; } s.director.gentle = settings.gentle;
            standsStill += dt; bool over = live.phase == MatchPhase.Results; if (over) { if (!descended && s.wantsSave) { s.wantsSave = false; Kept(0); } if (rising) h.SkipResults(); } h.paused = !rising && standsStill > 0.4f && (loading || over || screens.Paused); body.still = h.paused; sound.paused = h.paused; if (h.paused && !over || loading) return;
            while (s.speeches.Count > 0) sound.Tell(s.speeches.Dequeue()); while (s.cues.Count > 0) { Cue c = s.cues.Dequeue(); sound.Told(c); } while (s.news.Count > 0) { (string text, string icon) = s.news.Dequeue(); screens.News(text, icon); }
            if (s.wantsSave) { s.wantsSave = false; Kept(0.2f); } if (s.Reading != null && s.ReadFor > 0) { s.ReadFor -= dt; if (s.director.Dread >= Dread.Threat) s.ReadFor = 0; }
        }

        // ---- others

        public bool Silenced(string account) => account != "" && (profile.muted.ContainsKey(account) || profile.blocked.ContainsKey(account));
        public void Mute(Seat s, bool on) { if (on) profile.muted[s.account] = s.name; else profile.muted.Remove(s.account); SaveSoon(0.5f); }
        public void Block(Seat s, bool on) { if (on) { profile.blocked[s.account] = s.name; if (IsHost && s.index != Seat) Client.Kick(s.index); } else profile.blocked.Remove(s.account); SaveSoon(0.5f); }
        public static readonly string[] ReportKinds = { "HARASSMENT", "HATE SPEECH", "SEXUAL CONTENT", "CHEATING", "RUINING THE GAME", "NAME OR LOOK", "YOUNG CHILD" };
        /// <summary>A report says who, what kind, when and in which lobby. It holds no speech, because none is ever recorded.</summary>
        public void Report(Seat s, string kind)
        {
            string line = $"{utc():yyyy-MM-ddTHH:mm:ssZ}\t{kind}\t{s.account}\t{s.name}\t{Lobby?.code}\t{(live != null ? live.seed.ToString("x") : "lobby")}"; if (files.folder != "") try { File.AppendAllText(PathOf("reports.txt"), line + "\n"); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            Mute(s, true); online.Report(s.account, s.name, kind, line, ok => Tell(ok ? "Report sent. You will not hear them any more." : "Report written down on this headset, and they are muted. " + (online.Keeps ? "It could not be sent just now." : "This build has nobody to send it to."), false));
        }

        // ---- speech. It is passed on and forgotten.

        readonly VoiceSender microphone = new VoiceSender(); readonly VoicePlayer[] speakers = NewSpeakers(); readonly float[] talk = new float[MatchState.Actors]; public readonly Mouth[] mouths = new Mouth[MatchState.Players]; float voiceIn; static VoicePlayer[] NewSpeakers() { var s = new VoicePlayer[MatchState.Players]; for (int i = 0; i < s.Length; i++) s[i] = new VoicePlayer(); return s; }
        public VoicePlayer Speaker(int seat) => speakers[seat]; public float Loudness => microphone.Loudness; public bool Talking => settings.microphone && microphone.Talking; public bool MicrophoneOpen { get; private set; } /// <summary>Whether there is a microphone and the player has allowed it. Set by the engine.</summary>
        public bool hasMicrophone;
        public void Microphone(float[] pcm, int count, int rate) => microphone.Add(pcm, count, rate, MicrophoneOpen, p => Client?.Talk(p));
        void Heard(int who, byte[] d, int from, int n) { Seat s = Lobby?.seats[who]; if (s != null && !Silenced(s.account) && settings.voice > 0.005f) speakers[who].Receive(d, from, n); }
        void Speech(float dt)
        {
            MicrophoneOpen = settings.microphone && hasMicrophone && (!settings.pushToTalk || pushed); body.Talking = Talking; talk[Math.Max(0, Seat)] = MicrophoneOpen ? microphone.Loudness : 0; for (int i = 0; i < speakers.Length; i++)
            {
                if (i != Seat) talk[i] = speakers[i].Talking ? speakers[i].Loudness : 0; Actor a = live?.actors[i]; Vec3 at = (live != null ? a.pose.head : Client != null ? Client.PoseOf(i).head : default) + Vec3.Down * 0.08f; bool away = live != null && live.phase != MatchPhase.Results && !(a.InPlay && Me != null && Me.InPlay); var m = new Mouth { at = at, flat = away || !settings.spatialVoice };
                if (away) m.gain = 0.7f; else { sound.Hear(at, 22, out m.gain, out m.muffle, out m.at); if (!settings.spatialVoice) m.gain = Math.Max(0.35f, m.gain); } Seat s = Lobby?.seats[i]; if (s == null || !s.taken || Silenced(s.account)) m.gain = 0; m.gain *= settings.voice * settings.master; mouths[i] = m;
            }
            // A lobby can choose that the creatures hear the players themselves. Everybody is told on the wrist; only a number is used, never the speech.
            if (live != null && Client.Rules.voiceNoise && MicrophoneOpen && Me != null && Me.Up && Me.Survivor && (voiceIn -= dt) <= 0 && microphone.Loudness > 0.25f) { voiceIn = 0.3f; Client.Send(new Command { kind = CommandKind.Voice, target = -1, value = microphone.Loudness }); }
        }
        bool pushed;

        // ---- from place to place

        MatchWorld World(string level) { if (!worlds.TryGetValue(level, out MatchWorld w)) worlds[level] = w = new MatchWorld(Levels.Get(level)); return w; }
        /// <summary>Works a place out ahead of time, while the dark is still up.</summary>
        public void Prepare(string level) => World(level);
        void Go(string level, MatchState s)
        {
            bool far = place == null || place.level.id != level; place = World(level); State = s; place.Follow(s, true); sound.Enter(place); particles.Enter(place); magic.Enter(); remains.Enter(place); unrest.Enter(place); traces.Enter(place); if (Run != null) { remains.amount = settings.gore; remains.Old(Run.scars, Run.book.Now); } cast.Enter(place); if (far) { sight = new Sight(place.level, place.Shut); } int seat = Math.Max(0, Seat); var spots = place.level.Spots(SpotKind.Survivor); Spot at = spots[seat % spots.Count]; body.Enter(place, at.position, at.yaw); screens.Enter(); if (far) Moved?.Invoke(level);
        }
        public Tally tally { get; private set; } = new Tally(); public Profile.Gain gain { get; private set; } public List<(string medal, int actor)> medals { get; private set; } = new List<(string, int)>(); int finishedSeat;
        void Follow()
        {
            MatchState now = Client?.State; if (now == live) return; bool was = live != null; live = now; if (now != null) { tally = new Tally(); booked = false; gain = null; arriving = 5; Go(now.level, now); if (now.mode == GameMode.Training) sound.Lesson(0, Match.Hint(Lesson.Push)); }
            else { arriving = 0; if (before != null) { if (IsHost) Rules(before); before = null; } Go("lobby", idle); if (was) screens.Home(); }
            if (early.Count == 0) return; List<GameEvent> all = new List<GameEvent>(early); early.Clear(); foreach (GameEvent e in all) Event(e);
        }
        void Book()
        {
            booked = true; if (Me == null || !Me.used) return; if (Run != null) { Kept(0); return; } screens.Remember(live); finishedSeat = Seat; tally.Close(live, Seat); medals = Tally.Medals(live); gain = profile.Book(tally, live, Seat, utc()); Changed(); Save(); if (online.Ready && online.Keeps) { online.Score("escapes", profile.career[(int)Stat.Escapes]); online.Score("rescues", profile.career[(int)Stat.Rescues]); online.Score("infections", profile.career[(int)Stat.Infections]); online.Score("hidden", profile.career[(int)Stat.HiderWins]); online.Score("catches", profile.career[(int)Stat.Catches]); }
        }

        /// <summary>What happens in the very first moment arrives before the place has been entered.</summary>
        readonly List<GameEvent> early = new List<GameEvent>();
        void Event(GameEvent e)
        {
            if (Client?.State != live) { early.Add(e); return; } if (live == null) return; sound.Event(e); particles.Event(e, live); magic.Event(e, live); mage.Event(e); remains.Event(e, live); unrest.Event(e, live); traces.Event(e, live); body.Event(e); cast.Event(e); stage?.Event(e); tally.Event(e, Seat); screens.Event(e); if (live.mode == GameMode.Training && e.kind == EventKind.TaskOpened) sound.Lesson(e.extra, Match.Hint((Lesson)e.extra)); if (e.kind == EventKind.NoteFound && e.actor == Seat) SaveSoon(2);
        }

        // ---- one frame

        int counted = -1;
        public void Update(float dt, in RigInput rig)
        {
            dt = Mathx.Clamp(dt, 0, 0.1f); time += dt; NoticeLeft = Math.Max(0, NoticeLeft - dt); online.Update(dt); Arrive(dt); if (!InMatch) { Seek(dt); SeekCode(dt); if (finder == null && files.network && (findIn -= dt) <= 0) { findIn = 5; try { finder = openFinder(""); } catch (SocketException) { } } finder?.Update(dt); } else if (finder != null) { finder.Dispose(); finder = null; }
            if (session.Status == SessionStatus.Ended) { Tell(session.Ended, true); bool wasMatch = InMatch; if (wasMatch && !booked) Book(); OpenOwn(new MatchRules(), false); } session.Update(dt, body.pose); Hook(); Follow(); Come(); Attend(dt); arriving = Math.Max(0, arriving - dt); pushed = body.Main == 1 ? rig.leftStick : rig.rightStick;
            if (live == null) Rest(dt); place.Follow(State); screens.Point(body, rig, dt); body.atScreen[0] = screens.Holds(0); body.atScreen[1] = screens.Holds(1); body.buzzes.Clear(); body.Update(dt, rig, State, live != null ? Seat : -1); Pose me = body.pose; if (Me != null) Me.pose = me; sight.Look(me.head, me.headRot.Forward, 1.15f);
            sound.company = live == null && Lobby != null ? Lobby.Count - 1 : 0; sound.Update(new Ear { head = me.head, velocity = me.velocity, turn = me.headRot, under = Under(me.head) }, live, Seat, dt); Speech(dt); if (live != null) { if (live.phase == MatchPhase.Results && !booked) Book(); if (Me != null && Me.InPlay) tally.Passed(dt, place.level.RoomAt(me.head), live.mode == GameMode.HideSeek && live.phase == MatchPhase.Hunt && Me.Survivor); cast.Match(live, Seat, me, sound.Fear, talk, settings.personalSpace, dt); } else cast.Lobby(Client, me, profile.outfit.Look, profile.outfit.LookHead, profile.outfit.LookBack, talk, settings.personalSpace, dt);
            particles.flashes = settings.reducedFlashes ? 0.25f : 1; remains.amount = settings.gore; particles.Update(me.head, live, dt); remains.Update(live, dt); unrest.Update(live, me, Seat, dt); mage.Update(dt); screens.Update(dt); Ache(dt); Teach(dt); stage?.Update(dt); if (saveIn >= 0 && (saveIn -= dt) <= 0) Save(); if (Shared && IsHost && (tellIn -= dt) <= 0) { tellIn = 15; online.Describe(Lobby.Count, Lobby.rules.mode, Lobby.isPublic, InMatch); }
        }
        /// <summary>How much being hurt shows at the edge of the view, 0 to 1. The middle always stays clear, and whoever does not want it does not get it.</summary>
        public float Pain { get; private set; } float healthWas = 100;
        void Ache(float dt) { Actor a = Me; float h = a != null && a.InPlay && a.Survivor ? a.health : 100; if (settings.calm) { Pain = 0; healthWas = h; return; } float low = h < 35 ? (35 - h) / 35 * (0.24f + 0.08f * (float)Math.Sin(time * 4.2f)) : 0; Pain = Math.Max(low, Pain - dt * 0.8f); if (h < healthWas - 1) Pain = Math.Min(0.8f, Math.Max(Pain, 0.25f + (healthWas - h) / 45)); healthWas = h; }
        /// <summary>What a weapon is for is said once, when it is first held; and where a baton gets its current, when it runs low.</summary>
        readonly HashSet<ItemKind> taught = new HashSet<ItemKind>(); bool lowTold; float teachIn;
        MatchState hung; void Teach(float dt)
        {
            Actor a = Me; if (!InMatch || a == null || !a.Survivor || (teachIn -= dt) > 0) return; teachIn = 0.5f; if (desk == null && !taught.Contains(ItemKind.Staff) && hung != live && (a.hip[0].kind == ItemKind.Staff || a.hip[1].kind == ItemKind.Staff)) { hung = live; screens.Say("An arcane staff hangs at your hip. Reach down and grip it.", 7); teachIn = 4; return; } for (int h = 0; h < 2; h++)
            {
                int i = a.Item(h); if (i < 0) continue; Item it = State.items[i]; if (!Weapon.Is(it.kind)) continue; if (taught.Add(it.kind)) { string t = WeaponLesson(it.kind, desk != null); if (t != "") { screens.Say(t, 7); teachIn = 7; return; } }
                if (it.kind != ItemKind.Baton || it.charge > 30) { if (it.kind == ItemKind.Baton) lowTold = false; } else if (!lowTold) { lowTold = true; screens.Say("The baton is nearly empty. Hold it to a lit screen or breaker.", 6); teachIn = 6; return; }
            }
        }
        /// <summary>One line about a weapon, for a headset or for a desk.</summary>
        public static string WeaponLesson(ItemKind k, bool keys) => k switch
        {
            ItemKind.Baton => keys ? "Shock baton: click to strike. Lit screens and breakers charge it." : "Shock baton: trigger on, then strike. Lit screens charge it.",
            ItemKind.FlareGun => keys ? "Flare pistol: one shot, then press R. Fire stays on them." : "Flare pistol: one shot. Bring the next flare up from your waist.",
            ItemKind.BoltGun => keys ? "Bolt launcher: R loads it. Aim for what glows." : "Bolt launcher: aim for what glows. Bolts are at your waist.",
            ItemKind.Disperser => keys ? "Disperser: hold to spray, R changes the cartridge." : "Disperser: hold the trigger. Cartridges are at your waist.",
            ItemKind.Pulser => "No label, no manual. Three charges. Try it when you are cornered.",
            ItemKind.Pipe => keys ? "A pipe: click to strike. It slows them, and it will break." : "A pipe: swing it with your arm. It slows them.",
            ItemKind.Axe => keys ? "A fire axe: slow and heavy. Limbs come off." : "A fire axe: swing it wide. Limbs come off.", ItemKind.Staff => keys ? "Arcane staff: click to cast, R for the next spell. Let it go (X) and it hangs at your belt again." : "Arcane staff: trigger to cast, second button for the next spell. Let go, and it hangs at your belt again.", _ => ""
        };
        float tellIn; public bool Under(Vec3 p) { foreach (WaterVolume w in place.world.water) if (p.x > w.min.x && p.x < w.max.x && p.z > w.min.z && p.z < w.max.z && p.y < w.level && p.y > w.min.y - 0.5f) return true; return false; }

        /// <summary>The holding area lives a little too: the lamp on the button, and the lock that opens when it begins.</summary>
        void Rest(float dt)
        {
            LobbyState l = Lobby; if (l == null) return; int gate = Index("gate"), ready = Index("ready"); bool counting = l.phase == LobbyPhase.Countdown; DeviceNow g = idle.devices[gate]; g.value = Mathx.MoveTowards(g.value, counting ? 1 : 0, dt * 0.35f); DeviceNow r = idle.devices[ready]; r.value = Mathx.MoveTowards(r.value, 0, dt * 3); Seat me = Mine; r.Set(DeviceFlags.Lit, Coming || me != null && me.ready);
            int n = counting ? (int)Math.Ceiling(l.countdown) : -1; if (n != counted) { if (counting && n > 0) sound.Flat("ui_count", 0.7f, n == 1 ? 1.25f : 1, 0, Bus.Interface); else if (counted >= 0 && !counting && l.phase == LobbyPhase.Gathering) sound.Flat("ui_no", 0.5f, 1, 0, Bus.Interface); counted = n; } if (counting) l.countdown = Math.Max(0, l.countdown - dt);
        }
        static int Index(string name) { LevelDef l = Levels.Get("lobby"); for (int i = 0; i < l.devices.Count; i++) if (l.devices[i].name == name) return i; return 0; }

        /// <summary>The headset was taken off or put on. A career is written down before the system may close the game.</summary>
        public void Pause(bool on) { if (on) { if (Run != null && live.phase != MatchPhase.Results) screens.Pause(); Save(); } else LookAgain(); }
        /// <summary>Asks the network anew: it may be another one than before.</summary>
        public void LookAgain() { finder?.Dispose(); finder = null; findIn = 0; }
        public void Dispose() { Save(); pending?.Dispose(); finder?.Dispose(); codeFinder?.Dispose(); session?.Dispose(); online.Dispose(); }
    }
}
