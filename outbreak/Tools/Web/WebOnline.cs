using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using Outbreak.Simulation;

namespace Outbreak.Web
{
    /// <summary>One line to other browsers. The page carries the packets over WebRTC (play/src/net.js).</summary>
    sealed class WebLine : ITurningLine
    {
        public readonly int id; readonly WebOnline owner; readonly Queue<(int peer, byte[] data)> inbox = new Queue<(int, byte[])>(); bool closed; public WebLine(int id, WebOnline owner) { this.id = id; this.owner = owner; }
        public void Send(int peer, byte[] data, int length) { if (!closed) Browser.Post(id, peer, data, length); }
        public void Arrive(int peer, byte[] data) { if (inbox.Count < 4096) inbox.Enqueue((peer, data)); }
        public void Poll(Action<int, byte[], int> packet) { int most = inbox.Count; while (most-- > 0 && inbox.Count > 0) { var (p, d) = inbox.Dequeue(); packet(p, d, d.Length); } }
        public void Forget(int peer) { if (!closed) owner.Wish(0, "forget", id.ToString(CultureInfo.InvariantCulture), peer.ToString(CultureInfo.InvariantCulture)); }
        public string AddressOf(int peer) => "web:" + peer; public int PeerAt(string a) => a != null && a.StartsWith("web:", StringComparison.Ordinal) && int.TryParse(a.AsSpan(4), out int p) ? p : -1;
        void Tell(string what, int seat) { inbox.Clear(); if (!closed) owner.Wish(0, what, id.ToString(CultureInfo.InvariantCulture), seat.ToString(CultureInfo.InvariantCulture)); }
        public int Follow(int seat) { Tell("follow", seat); return 1; } public void Take(int seat) => Tell("take", seat); public void Return() => Tell("return", 0);
        public void Dispose() { if (closed) return; closed = true; inbox.Clear(); owner.Close(this); }
    }

    /// <summary>
    /// Play over the internet without a server of our own: browsers find each other through the free meeting service of PeerJS and are then connected
    /// straight to the one that hosts. There is no account, so there is no cloud save and no board of the best; the screens say so.
    /// </summary>
    sealed class WebOnline : IOnline
    {
        public bool Ready { get; private set; } public string Status { get; private set; } = "Connecting to the meeting service…"; public string Account { get; private set; } = ""; public string Tag { get; private set; } = ""; public bool Keeps => false; public event Action<string, string> Invited; readonly List<Friend> friends = new List<Friend>(); public IReadOnlyList<Friend> Friends => friends;
        readonly StringBuilder wishes = new StringBuilder(); public bool Wants => wishes.Length > 0; int next = 1; readonly Dictionary<int, Action<OnlineRoom>> doors = new Dictionary<int, Action<OnlineRoom>>(); readonly Dictionary<int, Action<string>> answers = new Dictionary<int, Action<string>>(); readonly Dictionary<int, WebLine> lines = new Dictionary<int, WebLine>(); readonly HashSet<int> hosts = new HashSet<int>();

        /// <summary>One line for the page: a number to answer to, what is wanted, and the rest.</summary>
        internal void Wish(int number, string what, params string[] rest) { wishes.Append(number).Append('\t').Append(what); foreach (string r in rest) wishes.Append('\t').Append((r ?? "").Replace('\t', ' ').Replace('\n', ' ')); wishes.Append('\n'); }
        internal string Wishes() { string s = wishes.ToString(); wishes.Clear(); return s; }
        internal void Tell(bool ready, string status, string account, string tag) { Ready = ready; Status = status; if (account != "") Account = account; Tag = tag; }
        internal void Opened(int wish, int line, string code, string error)
        {
            if (!doors.Remove(wish, out Action<OnlineRoom> done)) { if (line > 0) Wish(0, "close", line.ToString(CultureInfo.InvariantCulture)); return; } if (error == "none") { done(null); return; } if (error != "") { done(new OnlineRoom { error = error }); return; }
            var l = new WebLine(line, this); lines[line] = l; done(new OnlineRoom { host = hosts.Remove(wish), line = l, peer = 1, code = code });
        }
        internal unsafe void Deliver(int line, int peer, byte* from, int length) { if (!lines.TryGetValue(line, out WebLine l)) return; var d = new byte[length]; Marshal.Copy((IntPtr)from, d, 0, length); l.Arrive(peer, d); }
        internal void Close(WebLine l) { lines.Remove(l.id); Wish(0, "close", l.id.ToString(CultureInfo.InvariantCulture)); }

        public void Update(float dt) { }
        int Door(Action<OnlineRoom> done) { doors[next] = done; return next++; }
        public void Host(bool isPublic, GameMode mode, string name, Action<OnlineRoom> done) { int w = Door(done); hosts.Add(w); Wish(w, "host", isPublic ? "1" : "0", ((int)mode).ToString(CultureInfo.InvariantCulture), name); }
        public void Join(string code, Action<OnlineRoom> done) => Wish(Door(done), "join", code);
        public void Quick(GameMode? mode, Action<OnlineRoom> done) => Wish(Door(done), "quick", mode == null ? "" : ((int)mode.Value).ToString(CultureInfo.InvariantCulture));
        public void Describe(int players, GameMode mode, bool isPublic, bool playing) => Wish(0, "describe", players.ToString(CultureInfo.InvariantCulture), ((int)mode).ToString(CultureInfo.InvariantCulture), isPublic ? "1" : "0", playing ? "1" : "0"); public void Leave() => Wish(0, "leave");

        internal void Known(string list) { friends.Clear(); foreach (string l in list.Split('\n')) { string[] f = l.Split('\t'); if (f.Length >= 5) friends.Add(new Friend { account = f[0], name = f[1], code = f[2], online = f[3] == "1", asks = f[4] == "1" }); } }
        internal void Said(int wish, string text) { if (answers.Remove(wish, out Action<string> done)) done(text); } internal void Call(string from, string code) => Invited?.Invoke(from, code);
        public void AddFriend(string tag, Action<string> done) { answers[next] = done; Wish(next++, "befriend", tag); } public void Accept(Friend f) => Wish(0, "accept", f.account); public void Remove(Friend f) => Wish(0, "unfriend", f.account); public void Invite(Friend f, string code) => Wish(0, "invite", f.account, code);
        public void Report(string account, string name, string category, string context, Action<bool> done) => done(false); public void Save(string key, byte[] data) { } public void Load(string key, Action<byte[]> done) => done(null); public void Score(string board, int value) { } public void Board(string board, Action<List<(string name, int value)>> done) => done(null); public void Dispose() { }
    }
}
