using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    public enum LinkState : byte { Connecting, Connected, Reconnecting, Lost, Refused }

    /// <summary>
    /// One player's view of a lobby and a match. Keeps a copy of the state, plays the others' movements back a moment late so that they are
    /// smooth, and passes on what this player does. Runs the same on the host's own device.
    /// </summary>
    public sealed class ClientSession : IDisposable
    {
        ITransport transport; int host; readonly bool owns; Channel channel; float now, silentSince, poseIn, retryIn; bool lobbyFresh; readonly Wire scratch = Wire.Writer(512); readonly List<Command> outbox = new List<Command>(); readonly Rng links = new Rng((uint)Guid.NewGuid().GetHashCode());
        public readonly Identity me; public string Code { get; private set; } public string HostAddress { get; private set; }
        public LinkState Link { get; private set; } = LinkState.Connecting; public Refusal Reason { get; private set; }
        public LobbyState Lobby { get; private set; } = new LobbyState(); public int Seat { get; private set; } = -1;
        /// <summary>The match as far as this device knows it. null in the lobby.</summary>
        public MatchState State { get; private set; } public MatchRules Rules { get; private set; } public Actor Me => State != null && Seat >= 0 ? State.actors[Seat] : null;
        public float Rtt => channel?.Rtt ?? 0; public float Loss => channel?.Loss ?? 0; public float SilentFor => now - silentSince;
        /// <summary>How long a lost host is called before giving up, and how long the first attempt may take.</summary>
        public float patience = 45, connectTime = 9;

        public event Action<GameEvent> Happened; public event Action MatchStarted, MatchEnded, LobbyChanged; public event Action<LinkState> LinkChanged;
        /// <summary>The host has put this body somewhere: move there.</summary>
        public event Action<Vec3, float> Warped; byte warp; bool warpKnown;

        public ClientSession(ITransport transport, int host, string code, Identity me, bool owns = true) { this.transport = transport; this.host = host; this.owns = owns; this.me = me; Code = code ?? ""; HostAddress = transport.AddressOf(host); Call(); }

        void Call()
        {
            Array.Clear(orderSet, 0, orderSet.Length); ITransport t = transport; int h = host; channel = new Channel((d, n) => t.Send(h, d, n), now, (ushort)links.Next()); channel.Queue(Protocol.Hello(Code, me)); retryIn = 2.5f;
        }
        void Become(LinkState s) { if (Link == s) return; Link = s; LinkChanged?.Invoke(s); }

        // ---- one turn

        /// <param name="pose">Where this player's body is now.</param>
        public void Update(float dt, in Pose pose)
        {
            now += dt; if (Link == LinkState.Lost || Link == LinkState.Refused) return; transport.Poll(Packet); if (Link == LinkState.Lost || Link == LinkState.Refused) return;
            float quiet = now - channel.LastHeard;
            if (Link == LinkState.Connected && quiet > 2.5f) { Become(LinkState.Reconnecting); Call(); }
            else if (Link == LinkState.Reconnecting || Link == LinkState.Connecting) { if (now - silentSince > (Link == LinkState.Connecting ? connectTime : patience)) { Become(LinkState.Lost); return; } if ((retryIn -= dt) <= 0) Call(); }
            if (Link == LinkState.Connected)
            {
                silentSince = now; if (outbox.Count > 0) { int n = Math.Min(outbox.Count, 24); channel.Queue(Protocol.Pack(Msg.Command, w => { w.Count(ref n); for (int i = 0; i < n; i++) outbox[i].Io(w); })); outbox.RemoveRange(0, n); }
                if ((State == null || warpKnown) && (poseIn -= dt) <= 0) { poseIn = Math.Max(poseIn + (State == null ? 1 / 20f : Protocol.Tick), 0); scratch.Reset(); scratch.Byte(ref warp); Pose p = pose; p.Io(scratch); channel.Loose((byte)Msg.Pose, scratch, now); }
                if ((pingIn -= dt) <= 0) { pingIn = 2; Send(new Command { kind = CommandKind.Ping, target = -1, value = Rtt * 1000 }); }
            }
            channel.Flush(now); Play(dt); if (lobbyFresh) { lobbyFresh = false; LobbyChanged?.Invoke(); }
        }
        float pingIn;

        // ---- what this player does

        public void Send(Command c) { if (outbox.Count < 200) { c.time = (uint)Math.Max(0, PlayTime * 1000); outbox.Add(c); } }
        public void SetReady(bool on) => channel.Queue(Protocol.Pack(Msg.Ready, w => w.Bool(ref on)));
        public void Vote(int mode) => channel.Queue(Protocol.Pack(Msg.Vote, w => w.Small(ref mode)));
        public void SetRules(MatchRules r) => channel.Queue(Protocol.Pack(Msg.Rules, r.Io));
        public void StartNow() => channel.Queue(Protocol.Pack(Msg.StartNow));
        /// <summary>One packet of speech. It may get lost; speech that comes late is worth nothing.</summary>
        public void Talk(byte[] packet) { if (Link != LinkState.Connected || me.voiceOff) return; speech.Reset(); for (int i = 0; i < packet.Length; i++) speech.Byte(ref packet[i]); channel.Loose((byte)Msg.Voice, speech, now); }
        readonly Wire speech = Wire.Writer(256); /// <summary>Somebody's speech has arrived: whose, and the packet (data, from, length).</summary>
        public event Action<int, byte[], int, int> Spoke;
        public void Kick(int seat) => channel.Queue(Protocol.Pack(Msg.Kick, w => w.Small(ref seat)));
        /// <summary>Who one is has changed. While there is no line it is told as soon as there is one.</summary>
        public void ProfileChanged() { if (Link == LinkState.Connected) channel.Queue(Protocol.Pack(Msg.Profile, me.Io)); else untold = true; } bool untold;
        /// <summary>Says goodbye, so that nobody waits for this player to come back.</summary>
        public void Leave() { if (Link == LinkState.Connected || Link == LinkState.Reconnecting) { channel.Queue(Protocol.Pack(Msg.Bye)); for (int i = 0; i < 3; i++) channel.Flush(now + i * 2); } Link = LinkState.Lost; }
        public void Dispose() { if (owns) transport?.Dispose(); }

        // ---- what the host says

        void Packet(int from, byte[] d, int n) { if (from == host) channel.Receive(d, n, now, Message, Loose); }

        void Message(byte[] data)
        {
            Wire w = Wire.Reader(data); byte k = 0; w.Byte(ref k); switch ((Msg)k)
            {
                case Msg.Welcome: int s = -1; w.Small(ref s); var l = new LobbyState(); l.Io(w); if (w.Bad || s < 0 || s >= l.seats.Length) return; Seat = s; Lobby = l; Code = l.code != "" ? l.code : Code; silentSince = now; if (l.phase != LobbyPhase.Playing && State != null) { State = null; Restart(0); MatchEnded?.Invoke(); } Become(LinkState.Connected); if (untold) { untold = false; ProfileChanged(); } lobbyFresh = true; break;
                case Msg.Refused: byte b = 0; w.Byte(ref b); Reason = (Refusal)b; if (Reason == Refusal.Closing) closing = true; Become(LinkState.Refused); break;
                case Msg.Lobby: var next = new LobbyState(); next.Io(w); if (w.Bad) return; Lobby = next; lobbyFresh = true; break;
                case Msg.Start: var rules = new MatchRules(); rules.Io(w); uint seed = 0; w.UInt(ref seed); float t = 0; w.Float(ref t); if (w.Bad) return; if (State != null && State.seed == seed && State.level == rules.level) { Restart(t); Here(seed); break; } Begin(rules, seed, t); Here(seed); MatchStarted?.Invoke(); break;
                case Msg.Events: float at = 0; w.Float(ref at); int n = 0; w.Count(ref n); for (int i = 0; i < n && i < 400; i++) { var e = new GameEvent(); e.Io(w); if (w.Bad) return; if (e.actor == Seat || e.target == Seat || State == null) Happened?.Invoke(e); else later.Enqueue((at, e)); } break;
                case Msg.Back: if (State != null) { while (later.Count > 0) Release(); State = null; Restart(0); MatchEnded?.Invoke(); } break;
            }
        }
        /// <summary>The host said that it is leaving. Then nobody has to wait and see whether it comes back.</summary>
        bool closing; public bool HostLeft => closing;

        void Here(uint seed) => channel.Queue(Protocol.Pack(Msg.Here, w => w.UInt(ref seed)));
        void Begin(MatchRules rules, uint seed, float t)
        {
            Rules = rules; State = new MatchState { level = rules.level, mode = rules.mode, seed = seed }; State.Fit(Levels.Get(rules.level).devices.Count); int n = State.RecordCount; order = new ushort[n]; orderSet = new bool[n]; warp = 0; Restart(t);
        }
        /// <summary>The same match again after a break: what is known stays, but everything is listened to afresh.</summary>
        void Restart(float t) { Array.Clear(orderSet, 0, orderSet.Length); later.Clear(); for (int i = 0; i < tracks.Length; i++) { tracks[i].Clear(); seen[i] = 0; } newest = -1; PlayTime = t; warpKnown = false; }

        ushort[] order = new ushort[0]; bool[] orderSet = new bool[0];

        void Loose(byte kind, Wire w, ushort seq)
        {
            if (kind == (byte)Msg.Records)
            {
                if (State == null) return;
                while (w.Left > 0 && !w.Bad)
                {
                    byte a = 0, b = 0; w.Byte(ref a); w.Byte(ref b); int i = a | b << 8, n = 0; w.Count(ref n); if (w.Bad || n < 0 || n > w.Left || i >= order.Length) return; int at = w.pos; w.pos += n; if (orderSet[i] && (short)(seq - order[i]) <= 0) continue;
                    order[i] = seq; orderSet[i] = true; State.Record(i, Wire.Reader(w.data, at, n)); if (i == 1 + Seat) Mine();
                }
            }
            else if (kind == (byte)Msg.Voice) { byte who = 0; w.Byte(ref who); if (!w.Bad && who < Lobby.seats.Length && who != Seat) Spoke?.Invoke(who, w.data, w.pos, w.Left); }
            else if (kind == (byte)Msg.Snapshot)
            {
                byte playing = 0; w.Byte(ref playing); if (playing != 0 != (State != null)) return; uint ms = 0; byte n = 0; w.UInt(ref ms); w.Byte(ref n); float t = ms * 0.001f; if (w.Bad || t <= newest) return; if (newest >= 0) { float gap = Math.Abs((now - heardAt) - (t - newest)); wobble += (Math.Min(gap, 0.3f) - wobble) * 0.06f; } newest = t; heardAt = now;
                for (int k = 0; k < n; k++) { byte i = 0; w.Byte(ref i); var p = new Pose(); p.Io(w, (i & 128) != 0 ? 16 : 2); i &= 127; if (w.Bad || i >= tracks.Length) return; tracks[i].Add(t, p); seen[i] = t; last[i] = p; }
            }
        }
        void Mine() { Actor a = State.actors[Seat]; if (!a.used || warpKnown && a.warp == warp) return; warp = a.warp; warpKnown = true; tracks[Seat].Clear(); Warped?.Invoke(a.warpTo, a.warpYaw); }

        // ---- playing it back

        readonly PoseHistory[] tracks = NewTracks(); readonly Pose[] last = new Pose[MatchState.Actors]; readonly float[] seen = new float[MatchState.Actors]; float newest = -1, heardAt, wobble = 0.02f; readonly Queue<(float at, GameEvent e)> later = new Queue<(float, GameEvent)>();
        static PoseHistory[] NewTracks() { var t = new PoseHistory[MatchState.Actors]; for (int i = 0; i < t.Length; i++) t[i] = new PoseHistory(); return t; }
        /// <summary>The moment of the match that is being shown now, in the host's time: a little behind, more so if packets come unevenly.</summary>
        public float PlayTime { get; private set; } public float Behind => newest - PlayTime;

        void Release() { GameEvent e = later.Dequeue().e; Happened?.Invoke(e); }

        void Play(float dt)
        {
            if (newest < 0) return; float want = newest + (now - heardAt) - (0.055f + Math.Min(0.2f, wobble * 3)), off = want - PlayTime; PlayTime = Math.Abs(off) > 0.6f ? want : PlayTime + dt * Mathx.Clamp(1 + off * 1.5f, 0.85f, 1.15f);
            if (State == null) return; foreach (Actor a in State.actors) if (a.index != Seat) a.pose = PoseOf(a.index); while (State != null && later.Count > 0 && later.Peek().at <= PlayTime + 0.01f) Release(); if (State == null) return;
            // counted down here between two reports, so that dials do not jump; if the host is silent, its time stands still
            if (now - heardAt > 0.6f) return;
            State.phaseTime = Math.Max(0, State.phaseTime - dt); if (State.phase == MatchPhase.Hunt || State.phase == MatchPhase.Extraction) { State.clock = Math.Max(0, State.clock - dt); State.callTimer = Math.Max(0, State.callTimer - dt); }
        }

        /// <summary>In the lobby: whether anything has been heard lately about where this seat stands.</summary>
        public bool Here(int seat) => seen[seat] > 0 && newest - seen[seat] < 1.5f;
        /// <summary>Where somebody is at the moment that is shown. If nothing newer has come, the body goes on for a blink and then stops.</summary>
        public Pose PoseOf(int actor)
        {
            Pose p = tracks[actor].At(PlayTime, last[actor]); float over = PlayTime - seen[actor]; if (over > 0 && seen[actor] > 0) { Vec3 on = p.velocity * Math.Min(over, 0.12f); p.head += on; p.left += on; p.right += on; } return p;
        }

        // ---- when the host is gone

        /// <summary>Calls somebody else instead: the host is gone and another has taken over. What is known stays.</summary>
        public bool Redirect(string address) { int p = transport.PeerAt(address); if (p < 0) return false; host = p; HostAddress = address; Resume(); return true; }
        public void Redirect(ITransport t, int peer) { transport = t; host = peer; HostAddress = t.AddressOf(peer); Resume(); }
        void Resume() { silentSince = now; closing = false; Link = LinkState.Reconnecting; Call(); }

        /// <summary>Turns this copy into the original: this player is the host from now on.</summary>
        public HostSession TakeOver(ITransport line, Balance balance)
        {
            var h = new HostSession(Lobby.rules, Lobby.isPublic) { roomCode = Code }; var poses = new Pose[MatchState.Actors]; for (int i = 0; i < poses.Length; i++) poses[i] = PoseOf(i); h.Listen(line); h.Adopt(Lobby, State, Rules, Math.Max(newest, 0), poses, Seat, balance); return h;
        }
    }
}
