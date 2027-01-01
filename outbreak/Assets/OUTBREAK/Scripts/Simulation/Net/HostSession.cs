using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// The one place where the truth is. Runs the lobby and the match, listens to everybody, tells everybody. The host's own player is connected
    /// to it like any other, only without a wire in between.
    /// </summary>
    public sealed class HostSession : IDisposable
    {
        sealed class Peer { public int key, transport, id; public Channel channel; public int seat = -1; public float born; public ushort[] sure, sent; public float[] sentAt; public float poseTime = -1; public ushort lastPose; public bool anyPose; public float allowance = 40, talk = 20; /// <summary>Has set up the match and can take records in. What it got before that would be lost on it.</summary>
            public bool here; }
        readonly List<ITransport> transports = new List<ITransport>(); readonly Dictionary<int, Peer> peers = new Dictionary<int, Peer>(); readonly HashSet<string> banned = new HashSet<string>();
        public readonly LobbyState lobby = new LobbyState(); public Match Match { get; private set; } public Balance balance = new Balance(); public float Now { get; private set; } readonly bool[] spectates = new bool[MatchState.Players];
        float owed, stateIn, lobbyIn; bool lobbyChanged = true; byte[][] records = new byte[0][]; ushort[] versions = new ushort[0]; readonly Wire scratch = Wire.Writer(4096), one = Wire.Writer(256); readonly List<uint> notes = new List<uint>(); readonly List<int> gone = new List<int>(); Rng rng = new Rng((uint)Protocol.NewToken());
        /// <summary>For players without a service that finds them: the lobby starts when everyone is ready, or when the host says so.</summary>
        public float countdownTime = 6; public int minPlayers = 1; public Action<MatchReport> onFinished; /// <summary>Accounts that the host does not want to meet.</summary>
        public Func<string, bool> unwanted; public string roomCode = "";
        /// <summary>A match has been set up and is about to begin: whoever plays alone lays the story over it here.</summary>
        public Action<Match> prepare; /// <summary>Time stands still. Only for somebody who is alone.</summary>
        public bool paused; bool Still => paused && Match != null && Match.solo != null && Humans <= 1;

        public HostSession(MatchRules rules = null, bool isPublic = false) { lobby.rules = rules ?? new MatchRules(); lobby.isPublic = isPublic; }
        public void Listen(ITransport t) => transports.Add(t);
        public int Humans { get { int n = 0; foreach (Seat s in lobby.seats) if (s.taken && s.connected) n++; return n; } }

        /// <summary>Lets everybody in, or only those who know the code. A new code: null leaves it as it is.</summary>
        public void Open(bool isPublic, string code = null) { lobby.isPublic = isPublic; if (code != null) { roomCode = code; lobby.code = code; } lobbyChanged = true; }

        // ---- one turn

        public void Update(float dt)
        {
            Now += dt; for (int t = 0; t < transports.Count; t++) { int k = t; transports[t].Poll((id, d, n) => Packet(k, id, d, n)); }
            gone.Clear(); foreach (Peer p in peers.Values) { if (Now - p.channel.LastHeard > (p.seat < 0 ? 4 : Protocol.Silence)) gone.Add(p.key); p.allowance = Math.Min(60, p.allowance + dt * 60); p.talk = Math.Min(20, p.talk + dt * 55); } foreach (int k in gone) Lose(peers[k]);
            StepLobby(dt); if (Match != null) { if (!Still) StepMatch(dt); } else if ((idleIn -= dt) <= 0) { idleIn = Math.Max(0, idleIn + 1 / 20f); IdlePoses(); } if (lobbyChanged && (lobbyIn -= dt) <= 0) { lobbyChanged = false; lobbyIn = 0.1f; byte[] m = Protocol.Pack(Msg.Lobby, lobby.Io); foreach (Peer p in peers.Values) if (p.seat >= 0) p.channel.Queue(m); }
            foreach (Peer p in peers.Values) p.channel.Flush(Now, p.seat >= 0);
        }

        void StepLobby(float dt)
        {
            foreach (Seat s in lobby.seats) if (s.taken && !s.connected && Now - s.lostAt > Protocol.SeatHeld) { s.Clear(); lobbyChanged = true; }
            if (lobby.phase == LobbyPhase.Playing) return; int here = 0, ready = 0; foreach (Seat s in lobby.seats) if (s.taken && s.connected) { here++; if (s.ready) ready++; } bool go = here >= minPlayers && here > 0 && ready == here;
            if (lobby.phase == LobbyPhase.Gathering && go) { lobby.phase = LobbyPhase.Countdown; lobby.countdown = countdownTime; lobbyChanged = true; } else if (lobby.phase == LobbyPhase.Countdown) { if (!go && !forced) { lobby.phase = LobbyPhase.Gathering; lobbyChanged = true; return; } int was = (int)Math.Ceiling(lobby.countdown); lobby.countdown -= dt; if ((int)Math.Ceiling(lobby.countdown) != was) lobbyChanged = true; if (lobby.countdown <= 0) StartMatch(); }
        }
        bool forced;

        /// <summary>Everybody gets a body, bots fill up, and it begins.</summary>
        public void StartMatch(MatchRules again = null)
        {
            forced = false; MatchRules rules = again ?? Chosen(); uint seed = rng.Next(); Match = new Match(rules, balance, seed); var ids = new List<string>(); foreach (Seat s in lobby.seats) { spectates[s.index] = false; if (s.taken && s.connected) { s.waiting = false; Match.Teach(Match.Join(s.index, s.name, false, s.look, s.lookHead, s.lookBack), s.arts, s.skill, s.wand); ids.Add(s.account); lobby.queue.Decline(s.account, s.declines); } }
            int bots = 0; if (rules.fillWithBots) for (int i = 0; i < MatchState.Players && ids.Count + bots < rules.fill; i++) if (!Match.Actors[i].used) { Match.Join(i, BotNames[(i + (int)(seed % 7)) % BotNames.Length], true, rng.Next()); bots++; }
            var alphas = new List<int>(); foreach (string id in lobby.queue.Pick(AlphaQueue.Line(ids, bots, rules.alphas), rules.alphas, seed)) if (id.StartsWith("bot ")) { int at = (int)(seed / 7 % MatchState.Players); for (int k = 0; k < MatchState.Players; k++) { int i = (at + k) % MatchState.Players; if (Match.Actors[i].used && Match.Actors[i].bot && !alphas.Contains(i)) { alphas.Add(i); break; } } } else foreach (Seat s in lobby.seats) if (s.taken && s.connected && s.account == id && Match.Actors[s.index].used && alphas.Count < rules.alphas) { alphas.Add(s.index); break; }
            for (int i = 0; i < MatchState.Players && alphas.Count < rules.alphas; i++) if (Match.Actors[i].used && !alphas.Contains(i)) alphas.Add(i); prepare?.Invoke(Match); Match.Begin(alphas); if (ids.Count == 0) { Match = null; return; } lobby.phase = LobbyPhase.Playing; lobby.matches++; foreach (Seat s in lobby.seats) { s.ready = false; s.vote = -1; s.waits = lobby.queue.Of(s.account).wait; } lobbyChanged = true; Fresh(); byte[] start = StartMessage(); foreach (Peer p in peers.Values) if (p.seat >= 0) { Forget(p); p.channel.Queue(start); }
        }
        static readonly string[] BotNames = { "ASH", "BIRCH", "CLAY", "DUNE", "EMBER", "FLINT", "GROVE", "HOLLOW", "IRIS", "JUNIPER", "KELP" };
        byte[] StartMessage() => Protocol.Pack(Msg.Start, w => { Match.rules.Io(w); uint s = Match.state.seed; w.UInt(ref s); float t = Match.time; w.Float(ref t); });
        void Fresh() { int n = Match.state.RecordCount; records = new byte[n][]; versions = new ushort[n]; for (int i = 0; i < n; i++) { one.Reset(); Match.state.Record(i, one); records[i] = one.ToArray(); versions[i] = 1; } foreach (Peer p in peers.Values) Forget(p); }
        void Forget(Peer p) { p.sure = new ushort[records.Length]; p.sent = new ushort[records.Length]; p.sentAt = new float[records.Length]; p.anyPose = p.here = false; }

        /// <summary>Nobody else is reading the results: straight back.</summary>
        public void SkipResults() { if (Match != null && !Match.rules.Seek && Match.Over && Humans <= 1) Match.state.phaseTime = Math.Min(Match.state.phaseTime, 0.1f); }

        /// <summary>The host has had enough rounds: everybody back to the lobby.</summary>
        public void Back() { if (Match == null || !Match.Over) return; foreach (Seat s in lobby.seats) s.ready = false; Match.state.phaseTime = 0; }

        /// <summary>In a public lobby the votes decide the mode; in a private one the host does.</summary>
        MatchRules Chosen()
        {
            if (!lobby.isPublic) return lobby.rules; int[] votes = new int[LobbyState.Votable.Length]; int most = 0; foreach (Seat s in lobby.seats) if (s.taken && s.vote >= 0 && s.vote < votes.Length) most = Math.Max(most, ++votes[s.vote]); if (most == 0) return lobby.rules.Seek ? MatchRules.For(lobby.rules.seek) : MatchRules.For(lobby.rules.mode); var best = new List<int>(); for (int i = 0; i < votes.Length; i++) if (votes[i] == most) best.Add(i); GameMode won = LobbyState.Votable[best[rng.Range(0, best.Count)]]; return won == GameMode.HideSeek ? MatchRules.For(lobby.rules.seek) : MatchRules.For(won);
        }

        void StepMatch(float dt)
        {
            owed = Math.Min(owed + dt, 0.25f); bool ran = false; while (owed >= Protocol.Tick) { owed -= Protocol.Tick; Match.Step(Protocol.Tick); ran = true; } if (!ran) return;
            if (Match.events.Count > 0) { foreach (Peer p in peers.Values) if (p.seat >= 0) Tell(p, Match.events); Match.events.Clear(); }
            Poses(); if ((stateIn -= Protocol.Tick) <= 0) { stateIn += Protocol.StateEvery; Compare(); foreach (Peer p in peers.Values) if (p.seat >= 0 && p.here) Records(p); }
            if (Match.Over && Match.rules.Seek && Again()) return; if (Match.Over && Match.state.phaseTime <= 0) { onFinished?.Invoke(Match.report); Match = null; lobby.phase = LobbyPhase.Gathering; lobbyChanged = true; foreach (Seat s in lobby.seats) { s.waiting = false; } byte[] b = Protocol.Pack(Msg.Back); foreach (Peer p in peers.Values) if (p.seat >= 0) p.channel.Queue(b); }
        }

        /// <summary>Hide and seek goes straight into the next round: at once when everybody wants to, and when the time is up if at least half of them do. The lobby is not in between.</summary>
        bool Again()
        {
            int here = 0, ready = 0; foreach (Seat s in lobby.seats) if (s.taken && s.connected) { here++; if (s.ready) ready++; } bool up = Match.state.phaseTime <= 0; if (here == 0 || ready == 0 || (up ? ready * 2 < here : ready < here || Match.state.phaseTime > balance.seek.results - 2)) return false;
            onFinished?.Invoke(Match.report); MatchRules same = Match.rules.Copy(); if (!lobby.isPublic && lobby.rules.Seek) same = lobby.rules.Copy(); StartMatch(same); return true;
        }

        void Tell(Peer p, List<GameEvent> events)
        {
            int n = 0; foreach (GameEvent e in events) if (e.audience < 0 || e.audience == p.seat) n++; if (n == 0) return; p.channel.Queue(Protocol.Pack(Msg.Events, w => { float t = Match.time; w.Float(ref t); w.Count(ref n); foreach (GameEvent e in events) if (e.audience < 0 || e.audience == p.seat) { GameEvent c = e; c.Io(w); } }));
        }

        readonly Pose[] idle = new Pose[MatchState.Players]; readonly float[] idleAt = new float[MatchState.Players]; float idleIn;
        /// <summary>Between matches people stand about in the lobby and want to see each other there too. Nothing hangs on it, so it is only passed on.</summary>
        void IdlePoses()
        {
            scratch.Reset(); byte lobbyOnly = 0; scratch.Byte(ref lobbyOnly); uint t = (uint)(Now * 1000); scratch.UInt(ref t); int at = scratch.pos; byte n = 0; scratch.Byte(ref n); foreach (Seat s in lobby.seats) if (s.taken && s.connected && Now - idleAt[s.index] < 1) { byte i = (byte)s.index; scratch.Byte(ref i); idle[i].Io(scratch); n++; }
            if (n < 2) return; scratch.data[at] = n; foreach (Peer p in peers.Values) if (p.seat >= 0) p.channel.Loose((byte)Msg.Snapshot, scratch, Now);
        }

        void Poses()
        {
            scratch.Reset(); byte playing = 1; scratch.Byte(ref playing); uint t = (uint)(Match.time * 1000); scratch.UInt(ref t); int at = scratch.pos; byte n = 0; scratch.Byte(ref n);
            foreach (Actor a in Match.Actors) { if (!a.InPlay) continue; bool giant = a.creature == Creature.Origin; byte i = (byte)(a.index | (giant ? 128 : 0)); scratch.Byte(ref i); a.pose.Io(scratch, giant ? 16 : 2); n++; } scratch.data[at] = n; foreach (Peer p in peers.Values) if (p.seat >= 0) p.channel.Loose((byte)Msg.Snapshot, scratch, Now);
        }

        void Compare() { for (int i = 0; i < records.Length; i++) { one.Reset(); Match.state.Record(i, one); byte[] old = records[i]; bool same = old.Length == one.pos; for (int k = 0; same && k < old.Length; k++) if (old[k] != one.data[k]) same = false; if (!same) { records[i] = one.ToArray(); if (++versions[i] == 0) versions[i] = 1; } } }

        /// <summary>What this player does not know yet. A record that got lost is not sent again as it was, but as it is.</summary>
        void Records(Peer p)
        {
            float patience = Mathx.Clamp(p.channel.Rtt * 1.3f + 0.05f, 0.08f, 0.5f); int budget = 3600; notes.Clear(); scratch.Reset();
            for (int i = 0; i < records.Length && budget > 0; i++)
            {
                if (p.sure[i] == versions[i] || p.sent[i] == versions[i] && Now - p.sentAt[i] < patience) continue; if (scratch.pos + records[i].Length > 1050) { p.channel.Loose((byte)Msg.Records, scratch, Now, notes); notes.Clear(); scratch.Reset(); }
                byte id = (byte)i, id2 = (byte)(i >> 8); scratch.Byte(ref id); scratch.Byte(ref id2); int n = records[i].Length; scratch.Count(ref n); for (int k = 0; k < n; k++) scratch.Byte(ref records[i][k]); p.sent[i] = versions[i]; p.sentAt[i] = Now; notes.Add((uint)i << 16 | versions[i]); budget -= n + 3;
            }
            if (scratch.pos > 0) p.channel.Loose((byte)Msg.Records, scratch, Now, notes);
        }

        // ---- listening

        void Packet(int transport, int id, byte[] d, int n)
        {
            if (n >= 1 && d[0] == Finder.Ask) { Answer(transport, id, d, n); return; }
            int key = transport << 24 | id, link = Channel.LinkOf(d, n); if (link < 0) return; if (peers.TryGetValue(key, out Peer p) && p.channel.Link != link) { Lose(p); p = null; } if (p == null)
            {
                if (peers.Count > 40) return; p = new Peer { key = key, transport = transport, id = id, born = Now }; ITransport t = transports[transport]; p.channel = new Channel((data, len) => t.Send(id, data, len), Now, (ushort)link); Peer me = p; p.channel.onArrived = note => { int i = (int)(note >> 16); if (me.sure != null && i < me.sure.Length) me.sure[i] = (ushort)note; }; peers[key] = p; if (records.Length > 0) Forget(p);
            }
            p.channel.Receive(d, n, Now, m => Message(p, m), (k, w, seq) => Loose(p, k, w, seq));
        }

        /// <summary>Speech goes to those who stand near enough to hear it, straight on and without being kept.</summary>
        void Relay(Peer p, Wire w)
        {
            int n = w.Left; if (n < 8 || n > 400 || p.talk < 1 || lobby.seats[p.seat].voiceOff) return; p.talk--; scratch.Reset(); byte who = (byte)p.seat; scratch.Byte(ref who); for (int i = 0; i < n; i++) scratch.Byte(ref w.data[w.pos + i]);
            foreach (Peer o in peers.Values) { if (o == p || o.seat < 0 || lobby.seats[o.seat].voiceOff || !Earshot(p.seat, o.seat)) continue; o.channel.Loose((byte)Msg.Voice, scratch, Now); }
        }
        /// <summary>In a match: whoever is still in it is heard near by, and those who are out hear each other wherever they are.</summary>
        bool Earshot(int from, int to)
        {
            if (Match == null) return true; Actor a = Match.Actors[from], b = Match.Actors[to]; if (!a.used || !b.used) return !a.used && !b.used; if (Match.state.phase == MatchPhase.Results) return true; if (!a.InPlay || !b.InPlay) return a.InPlay == b.InPlay; return Vec3.Distance(a.pose.head, b.pose.head) < Protocol.Earshot;
        }

        void Loose(Peer p, byte kind, Wire w, ushort seq)
        {
            if (kind == (byte)Msg.Voice && p.seat >= 0) { Relay(p, w); return; } if (kind != (byte)Msg.Pose || p.seat < 0) return; if (p.anyPose && (short)(seq - p.lastPose) <= 0) return; byte warp = 0; w.Byte(ref warp); var pose = new Pose(); pose.Io(w); if (w.Bad) return; p.lastPose = seq; p.anyPose = true; float dt = p.poseTime < 0 ? 0.05f : Now - p.poseTime; p.poseTime = Now; if (Match == null) { if (pose.IsFinite && Math.Abs(pose.head.x) < 60 && Math.Abs(pose.head.y) < 30 && Math.Abs(pose.head.z) < 60) { idle[p.seat] = pose; idleAt[p.seat] = Now; } return; } Actor a = Match.Actors[p.seat]; if (a.connected) Match.SetPose(p.seat, pose, warp, dt);
        }

        void Message(Peer p, byte[] data)
        {
            Wire w = Wire.Reader(data); byte k = 0; w.Byte(ref k); Msg m = (Msg)k; if (m == Msg.Hello) { Hello(p, w); return; } if (m == Msg.Welcome && p.seat < 0) { onWelcomeElsewhere?.Invoke(); return; } if (p.seat < 0) return; Seat s = lobby.seats[p.seat]; p.allowance -= m == Msg.Command ? 0.35f : 2; if (p.allowance < 0) return;
            switch (m)
            {
                case Msg.Command: int n = 0; w.Count(ref n); for (int i = 0; i < Math.Min(n, 32); i++) { var c = new Command(); c.Io(w); if (w.Bad) return; if (c.kind == CommandKind.Ping) s.ping = (ushort)Mathx.Clamp(p.channel.Rtt * 1000, 0, 999); if (Match != null && Match.Actors[p.seat].connected) Match.Apply(p.seat, c); } break;
                case Msg.Ready: bool r = false; w.Bool(ref r); if (w.Bad) return; s.ready = r; lobbyChanged = true; break;
                case Msg.Vote: int v = -1; w.Small(ref v); if (w.Bad || v >= LobbyState.Votable.Length) return; s.vote = v; lobbyChanged = true; break;
                case Msg.Profile: var id = new Identity(); id.Io(w); if (w.Bad) return; Dress(s, id); if (Match != null && Match.Actors[s.index].used && !Match.Actors[s.index].bot) Match.Learn(Match.Actors[s.index], s.skill, s.wand); lobbyChanged = true; break;
                case Msg.Rules: if (!s.host || lobby.phase != LobbyPhase.Gathering) return; var rules = new MatchRules(); rules.Io(w); if (w.Bad || !Known(rules.level)) return; lobby.rules = rules; lobbyChanged = true; break;
                case Msg.StartNow: if (s.host && lobby.phase == LobbyPhase.Gathering) { forced = true; lobby.phase = LobbyPhase.Countdown; lobby.countdown = 3; lobbyChanged = true; } break;
                case Msg.Kick: int who = -1; w.Small(ref who); if (s.host && who >= 0 && who < lobby.seats.Length && who != p.seat && lobby.seats[who].taken) Kick(who); break;
                case Msg.Bye: Leave(p); break;
                case Msg.Here: uint seed = 0; w.UInt(ref seed); if (!w.Bad && Match != null && seed == Match.state.seed) p.here = true; break;
            }
        }
        static bool Known(string level) { foreach (string id in Levels.Ids) if (id == level) return true; return false; }
        static void Dress(Seat s, Identity id) { s.name = Protocol.CleanName(id.name); s.look = id.look; s.lookHead = id.lookHead; s.lookBack = id.lookBack; s.level = id.level; s.declines = id.declines; s.voiceOff = id.voiceOff; s.arts = id.arts; s.wand = id.wand; Array.Copy(id.skill, s.skill, s.skill.Length); ArtInfo.Clean(ArtInfo.LevelOf(s.arts).level, s.skill); }

        void Hello(Peer p, Wire w)
        {
            ushort version = 0; string code = ""; var id = new Identity(); w.UShort(ref version); w.Text(ref code, 16); id.Io(w); if (w.Bad) return; void No(Refusal r) { byte b = (byte)r; p.channel.Queue(Protocol.Pack(Msg.Refused, x => x.Byte(ref b))); }
            if (version != Protocol.Version) { No(Refusal.Version); return; } if (roomCode != "" && !string.Equals(code, roomCode, StringComparison.OrdinalIgnoreCase)) { No(Refusal.WrongRoom); return; } if (banned.Contains(id.account)) { No(Refusal.Kicked); return; } if (p.seat < 0 && (unwanted != null && unwanted(id.account) || Match?.solo != null)) { No(Refusal.Full); return; } if (p.seat >= 0) { Welcome(p); return; } long proof = Protocol.Proof(id.token);
            Seat seat = null; bool back = false; foreach (Seat s in lobby.seats) if (s.taken && s.proof != 0 && s.proof == proof) { seat = s; back = true; break; }
            if (seat == null) { bool host = transports[p.transport].AddressOf(p.id)?.StartsWith("mem:") == true; foreach (Seat s in lobby.seats) if (!s.taken && !(Match != null && Match.Actors[s.index].used && !Match.Actors[s.index].bot)) { seat = s; break; } if (seat == null) { No(Refusal.Full); return; } seat.taken = true; seat.proof = proof; seat.account = string.IsNullOrEmpty(id.account) ? "guest-" + proof.ToString("x") : id.account; seat.host = host && Host() == null; seat.waiting = Match != null; seat.waits = lobby.queue.Of(seat.account).wait; }
            foreach (Peer o in peers.Values) if (o != p && o.seat == seat.index) { o.seat = -1; o.channel.LastHeard = -99; }
            p.seat = seat.index; seat.connected = true; seat.lostAt = -1; seat.address = transports[p.transport].AddressOf(p.id) ?? ""; Dress(seat, id); lobbyChanged = true; Welcome(p); if (Match != null) { if (records.Length > 0) Forget(p); if (back && Match.Actors[seat.index].used && !seat.waiting) { Match.Return(seat.index); Match.Learn(Match.Actors[seat.index], seat.skill, seat.wand); } p.channel.Queue(StartMessage()); }
        }
        Seat Host() { foreach (Seat s in lobby.seats) if (s.taken && s.host) return s; return null; }
        void Welcome(Peer p) => p.channel.Queue(Protocol.Pack(Msg.Welcome, w => { int s = p.seat; w.Small(ref s); lobby.Io(w); }));

        /// <summary>Nothing has been heard for a while. The seat stays free for them for a minute.</summary>
        void Lose(Peer p) { peers.Remove(p.key); transports[p.transport].Forget(p.id); if (p.seat < 0) return; Seat s = lobby.seats[p.seat]; bool other = false; foreach (Peer o in peers.Values) if (o.seat == p.seat) other = true; if (other) return; s.connected = false; s.ready = false; s.lostAt = Now; lobbyChanged = true; Match?.Drop(p.seat); }
        void Leave(Peer p) { int seat = p.seat; Lose(p); if (seat >= 0) { lobby.seats[seat].Clear(); } }
        public void Kick(int seat) { Seat s = lobby.seats[seat]; if (!string.IsNullOrEmpty(s.account)) banned.Add(s.account); foreach (Peer p in peers.Values) if (p.seat == seat) { byte b = (byte)Refusal.Kicked; p.channel.Queue(Protocol.Pack(Msg.Refused, x => x.Byte(ref b))); p.channel.Flush(Now); p.seat = -1; } s.Clear(); s.connected = false; Match?.Drop(seat); lobbyChanged = true; }

        /// <summary>Goes on where another host stopped, from what this player knew.</summary>
        public void Adopt(LobbyState l, MatchState state, MatchRules rules, float time, Pose[] poses, int mySeat, Balance b)
        {
            Wire w = Wire.Writer(); l.Io(w); lobby.Io(Wire.Reader(w.ToArray())); balance = b; foreach (Seat s in lobby.seats) { s.host = s.index == mySeat; if (s.taken) { s.connected = false; s.lostAt = 0; } }
            if (state == null) { if (lobby.phase == LobbyPhase.Playing) lobby.phase = LobbyPhase.Gathering; return; } Match = new Match(rules, balance, state.seed); Match.Adopt(state, time, poses); foreach (Seat s in lobby.seats) if (s.taken && Match.Actors[s.index].used) Match.Learn(Match.Actors[s.index], s.skill, s.wand); lobby.phase = LobbyPhase.Playing; Fresh();
        }
        /// <summary>After taking over: ask the old host whether it is really gone. If it answers, it was only this device that had lost the connection.</summary>
        public Action onWelcomeElsewhere;
        public void Probe(int transport, string address, string code, Identity me)
        {
            int id = transports[transport].PeerAt(address), key = transport << 24 | id; if (id < 0 || peers.ContainsKey(key)) return; ITransport t = transports[transport]; var p = new Peer { key = key, transport = transport, id = id, born = Now }; p.channel = new Channel((data, len) => t.Send(id, data, len), Now, (ushort)rng.Next()); p.channel.Queue(Protocol.Hello(code, me)); peers[key] = p;
        }

        void Answer(int transport, int id, byte[] d, int n)
        {
            Wire w = Wire.Reader(d, 1, n - 1); string code = ""; w.Text(ref code, 16); if (w.Bad || roomCode != "" && !lobby.isPublic && !string.Equals(code, roomCode, StringComparison.OrdinalIgnoreCase)) return; Seat h = Host(); var info = new RoomInfo { code = roomCode, host = h?.name ?? "", players = Humans, version = Protocol.Version, isPublic = lobby.isPublic, playing = Match != null, mode = lobby.rules.mode }; Wire o = Wire.Writer(64); byte k = Finder.Reply; o.Byte(ref k); info.Io(o); transports[transport].Send(id, o.data, o.pos);
        }

        /// <summary>Tells everybody that this host is leaving, a few times over, because there will be no answer to wait for.</summary>
        public void Close() { byte b = (byte)Refusal.Closing; foreach (Peer p in peers.Values) if (p.seat >= 0) p.channel.Queue(Protocol.Pack(Msg.Refused, x => x.Byte(ref b))); for (int i = 0; i < 4; i++) foreach (Peer p in peers.Values) if (p.seat >= 0) p.channel.Flush(Now + i * 2); }
        public void Dispose() { Close(); foreach (ITransport t in transports) t.Dispose(); }
    }
}
