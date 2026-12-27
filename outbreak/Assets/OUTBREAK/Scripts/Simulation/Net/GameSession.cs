using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    public enum SessionStatus : byte { Joining, Online, Reconnecting, Migrating, Ended }

    /// <summary>
    /// A game with others, as one thing: as host, as guest, or as a guest who becomes the host because the old one is gone. This is all that the
    /// rest of the game knows about the network.
    /// </summary>
    public sealed class GameSession : IDisposable
    {
        public ClientSession Client { get; private set; } public HostSession Host { get; private set; } public bool IsHost => Host != null; public SessionStatus Status { get; private set; } = SessionStatus.Joining;
        /// <summary>Why it has ended, in words for the player.</summary>
        public string Ended { get; private set; } = ""; readonly ITransport line; readonly Balance balance; readonly Identity me; MemoryNet inner; readonly bool canMigrate; float waited; int heir; string oldHost = ""; float alone; List<int> heirs;
        /// <summary>Migration: some services give out a new address only once the new host has opened its line.</summary>
        public Action<HostSession> onTookOver; public bool Turns => line is ITurningLine; public Action<ClientSession> onClient;

        GameSession(ITransport line, Identity me, Balance balance, bool canMigrate) { this.line = line; this.me = me; this.balance = balance ?? new Balance(); this.canMigrate = canMigrate; if (me.token == 0) me.token = Protocol.NewToken(); }

        /// <param name="line">How others reach this device. null = nobody can: play alone.</param>
        public static GameSession Open(ITransport line, Identity me, MatchRules rules, bool isPublic, string code, Balance balance = null, bool canMigrate = true)
        {
            var g = new GameSession(line, me, balance, canMigrate); g.Host = new HostSession(rules, isPublic) { roomCode = code ?? "", balance = g.balance }; g.Host.lobby.code = code ?? ""; if (line != null) g.Host.Listen(line); g.Inside(null); return g;
        }
        public static GameSession Join(ITransport line, string address, string code, Identity me, Balance balance = null, bool canMigrate = true)
        {
            var g = new GameSession(line, me, balance, canMigrate); int p = line.PeerAt(address); if (p < 0) { g.End("That is not a valid address."); return g; } g.Client = new ClientSession(line, p, code, me, false); return g;
        }
        /// <summary>Joins over a line that leads to one place only, such as a relay.</summary>
        public static GameSession Join(ITransport line, int peer, string code, Identity me, Balance balance = null, bool canMigrate = false) { var g = new GameSession(line, me, balance, canMigrate || line is ITurningLine); g.Client = new ClientSession(line, peer, code, me, false); return g; }

        /// <summary>Connects this device's own player to the host that runs on this device.</summary>
        void Inside(ClientSession known)
        {
            inner = new MemoryNet(); ITransport hostEnd = inner.Open(), mine = inner.Open(); Host.Listen(hostEnd); if (known == null) Client = new ClientSession(mine, 0, Host.roomCode, me, false); else known.Redirect(mine, 0);
        }
        void End(string why) { Ended = why; Status = SessionStatus.Ended; }

        public void Update(float dt, in Pose pose)
        {
            if (Status == SessionStatus.Ended) return; inner?.Step(dt); Client.Update(dt, pose); if (Host != null) { Host.Update(dt); if (answered) GoBack(); else Watch(dt); }
            switch (Client.Link)
            {
                case LinkState.Connected: Status = SessionStatus.Online; heirs = null; waited = 0; break;
                case LinkState.Refused when !(Client.HostLeft && Can()): End(Protocol.Explain(Client.Reason)); break;
                case LinkState.Lost when Client.Seat < 0: End("Could not reach the lobby. Check that you are both online, or that both headsets are on the same network."); break;
                case LinkState.Reconnecting: case LinkState.Lost: case LinkState.Refused: if (Host == null) Seek(dt); break;
            }
        }
        bool Can() => canMigrate && Client.Seat >= 0 && Client.Lobby.Heirs().Count > 0;

        /// <summary>The host does not answer. First it is given a few seconds; then the others agree on the next one without having to talk.</summary>
        void Seek(float dt)
        {
            if (Status == SessionStatus.Online) { Status = SessionStatus.Reconnecting; waited = 0; } waited += dt; if (!Can()) { if (Client.Link == LinkState.Lost) End("The connection to the host was lost."); return; }
            if (heirs == null) { if (!Client.HostLeft && waited < Protocol.Silence) return; heirs = Client.Lobby.Heirs(); heir = 0; waited = 0; oldHost = Client.HostAddress; Status = SessionStatus.Migrating; Next(); }
            else if (waited > (line is ITurningLine ? 15 : 6)) { waited = 0; heir++; Next(); }
        }
        void Next()
        {
            if (heir >= heirs.Count) { End("The host has left and nobody else could be reached."); return; } int who = heirs[heir]; var turning = line as ITurningLine; if (who != Client.Seat) { if (turning != null) Client.Redirect(line, turning.Follow(who)); else if (!Client.Redirect(Client.Lobby.seats[who].address)) { heir++; Next(); } return; }
            bool left = Client.HostLeft; ClientSession c = Client; turning?.Take(who); Host = c.TakeOver(line, balance); if (!left && oldHost != null && heirs.Count > 1) { Host.Probe(0, oldHost, c.Code, me); Host.onWelcomeElsewhere = () => answered = true; answered = false; alone = 0; } Inside(c); onTookOver?.Invoke(Host);
        }
        /// <summary>The old host answers after all, and nobody has come over: it was this device that was cut off.</summary>
        void Watch(float dt) { if (Host.onWelcomeElsewhere == null) return; alone += dt; if (alone > 20 || Host.Humans > 1) { Host.onWelcomeElsewhere = null; return; } if ((int)alone % 4 == 3 && (int)(alone - dt) % 4 != 3) Host.Probe(0, oldHost, Client.Code, me); }
        bool answered;
        void GoBack() { answered = false; if (Host.Humans > 1) return; Host.onWelcomeElsewhere = null; Host = null; inner = null; (line as ITurningLine)?.Return(); Client.Redirect(line, line.PeerAt(oldHost)); heirs = null; waited = 0; Status = SessionStatus.Reconnecting; }

        public void Leave() { if (Host != null) Host.Close(); else Client?.Leave(); End("You left the lobby."); }
        public void Dispose() { if (Status != SessionStatus.Ended) Leave(); line?.Dispose(); }
    }

    /// <summary>Looks for lobbies on the local network, by asking everybody there.</summary>
    public sealed class Finder : IDisposable
    {
        public const byte Ask = 0xB8, Reply = 0xB9; readonly UdpTransport socket = new UdpTransport(); float askIn, now; readonly string code; public readonly List<RoomInfo> rooms = new List<RoomInfo>(); readonly List<string> targets = new List<string>();
        /// <param name="code">A private lobby only answers to its own code.</param>
        public Finder(string code = "", params string[] alsoAsk) { this.code = code ?? ""; for (int i = 0; i < 3; i++) targets.Add("255.255.255.255:" + (UdpTransport.DefaultPort + i)); targets.AddRange(alsoAsk); }
        public void Update(float dt)
        {
            now += dt; if ((askIn -= dt) <= 0) { askIn = 0.8f; Wire w = Wire.Writer(32); byte k = Ask; string c = code; w.Byte(ref k); w.Text(ref c, 16); foreach (string t in targets) { int p = socket.PeerAt(t); if (p >= 0) socket.Send(p, w.data, w.pos); } }
            socket.Poll((from, d, n) => { if (n < 2 || d[0] != Reply) return; var r = new RoomInfo(); Wire w = Wire.Reader(d, 1, n - 1); r.Io(w); if (w.Bad) return; r.address = socket.AddressOf(from); r.seen = now; rooms.RemoveAll(o => o.address == r.address); rooms.Add(r); }); rooms.RemoveAll(r => now - r.seen > 4);
        }
        public RoomInfo ByCode(string c) => rooms.Find(r => string.Equals(r.code, c, StringComparison.OrdinalIgnoreCase));
        /// <summary>The best public lobby to walk into: one that has not started, with the most people in it.</summary>
        public RoomInfo Best() { RoomInfo best = null; foreach (RoomInfo r in rooms) if (r.isPublic && r.version == Protocol.Version && r.players < MatchState.Players && (best == null || (!r.playing && best.playing) || r.playing == best.playing && r.players > best.players)) best = r; return best; }
        public void Dispose() => socket.Dispose();
    }
}
