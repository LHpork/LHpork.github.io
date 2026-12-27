using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>Somebody on the friends list.</summary>
    public sealed class Friend { public string account = "", name = "", code = ""; public bool online, asks; }

    /// <summary>A way to a lobby that a service has opened: as its host, or as a guest.</summary>
    public sealed class OnlineRoom { public bool host; public ITransport line; public int peer = 1; public string code = "", error = ""; public bool Failed => error != ""; }

    /// <summary>
    /// What the game needs from a service that brings players together over the internet. The local network needs none of it. A build without one
    /// says so on its screens instead of pretending.
    /// </summary>
    public interface IOnline : IDisposable
    {
        /// <summary>Signed in and usable. Otherwise Status says why not, in words for the player.</summary>
        bool Ready { get; } string Status { get; } string Account { get; } /// <summary>What a friend types in to find this player.</summary>
        string Tag { get; } /// <summary>It keeps a list of the best and takes reports, which needs accounts.</summary>
        bool Keeps { get; }
        void Update(float dt);
        /// <summary>Opens a line that others can reach. The code is what they type in.</summary>
        void Host(bool isPublic, GameMode mode, string name, Action<OnlineRoom> done);
        void Join(string code, Action<OnlineRoom> done);
        /// <summary>Finds an open public lobby. Gives null if there is none.</summary>
        void Quick(GameMode? mode, Action<OnlineRoom> done);
        /// <summary>Told now and then by the host, so that others find the lobby while there is room in it.</summary>
        void Describe(int players, GameMode mode, bool isPublic, bool playing); void Leave();
        IReadOnlyList<Friend> Friends { get; } void AddFriend(string nameOrId, Action<string> done); void Accept(Friend f); void Remove(Friend f); void Invite(Friend f, string code);
        /// <summary>An invitation has come: from whom, and the code.</summary>
        event Action<string, string> Invited;
        void Report(string account, string name, string category, string context, Action<bool> done);
        void Save(string key, byte[] data); void Load(string key, Action<byte[]> done); void Score(string board, int value); void Board(string board, Action<List<(string name, int value)>> done);
    }

    /// <summary>No service: only this headset and the local network.</summary>
    public sealed class NoOnline : IOnline
    {
        readonly string why; public NoOnline(string why = "Online play is not set up in this build. Lobbies on your own network work without it.") { this.why = why; }
        public bool Ready => false; public string Status => why; public string Account => ""; public string Tag => ""; public bool Keeps => false; public IReadOnlyList<Friend> Friends { get; } = new Friend[0]; public void Update(float dt) { } public void Host(bool p, GameMode m, string n, Action<OnlineRoom> done) => done(new OnlineRoom { error = why }); public void Join(string c, Action<OnlineRoom> done) => done(new OnlineRoom { error = why }); public void Quick(GameMode? m, Action<OnlineRoom> done) => done(null); public void Describe(int n, GameMode m, bool p, bool q) { } public void Leave() { } public void AddFriend(string n, Action<string> done) => done(why); public void Accept(Friend f) { } public void Remove(Friend f) { } public void Invite(Friend f, string c) { } public event Action<string, string> Invited { add { } remove { } }
        public void Report(string a, string n, string c, string x, Action<bool> done) => done(false); public void Save(string k, byte[] d) { } public void Load(string k, Action<byte[]> done) => done(null); public void Score(string b, int v) { } public void Board(string b, Action<List<(string, int)>> done) => done(null); public void Dispose() { }
    }
}
