using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Outbreak.Simulation;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.Core;
using Unity.Services.Friends;
using Unity.Services.Friends.Models;
using Unity.Services.Friends.Notifications;
using Unity.Services.Leaderboards;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Moderation;
using Unity.Services.Moderation.Models;
using Unity.Services.Multiplayer;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.Scripting;

namespace Outbreak
{
    /// <summary>
    /// Play over the internet with Unity Gaming Services: signs in without a password, opens lobbies that others find by code or by chance, carries
    /// the packets through a relay, and keeps friends, invitations, reports, the career and the boards. Needs a Unity Cloud project (docs/ONLINE.md).
    /// Everything that goes wrong is said in words on the screens; nothing here pretends to have worked.
    /// </summary>
    public sealed class UnityOnline : IOnline
    {
        const string RelayKey = "relay", ModeKey = "mode", VersionKey = "version", Encryption = "dtls"; public const int Guests = MatchState.Players - 1;
        public bool Ready { get; private set; } public string Status { get; private set; } = "Signing in…"; public string Account => Ready ? AuthenticationService.Instance.PlayerId : ""; public bool Keeps => true; public string Tag => Ready ? AuthenticationService.Instance.PlayerName ?? "" : ""; public event Action<string, string> Invited; readonly List<Friend> friends = new List<Friend>(); public IReadOnlyList<Friend> Friends => friends;
        Lobby lobby; bool friendsReady, closed; float again = -1; string code = "";

        public UnityOnline() { _ = SignIn(); }
        async Task SignIn()
        {
            try
            {
                Status = "Signing in…"; if (UnityServices.State == ServicesInitializationState.Uninitialized) await UnityServices.InitializeAsync(); if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync(); if (closed) return; Ready = true; Status = "Online"; again = -1; await Quietly(AuthenticationService.Instance.GetPlayerNameAsync());
            }
            catch (Exception e) { Status = "Online play is not reachable: " + Words(e); again = 20; return; }
            try { FriendsService.Instance.MessageReceived += Message; FriendsService.Instance.RelationshipAdded += _ => Renew(); FriendsService.Instance.RelationshipDeleted += _ => Renew(); FriendsService.Instance.PresenceUpdated += _ => Renew(); await FriendsService.Instance.InitializeAsync(); friendsReady = true; await FriendsService.Instance.SetPresenceAvailabilityAsync(Availability.Online); Renew(); } catch (Exception e) { Debug.LogWarning("Friends are not available: " + e.Message); }
        }
        public void Update(float dt) { if (again > 0 && (again -= dt) <= 0) { again = -1; _ = SignIn(); } }

        static string Words(Exception e) => e switch
        {
            LobbyServiceException l => l.Reason switch { LobbyExceptionReason.LobbyNotFound => "There is no lobby with that code.", LobbyExceptionReason.InvalidJoinCode => "There is no lobby with that code.", LobbyExceptionReason.LobbyFull => "That lobby is full.", LobbyExceptionReason.NoOpenLobbies => "No open lobby was found.", LobbyExceptionReason.RateLimited => "Too many tries. Wait a moment.", LobbyExceptionReason.NetworkError => "There is no connection to the internet.", _ => "The lobby service said no (" + l.Reason + ")." },
            RelayServiceException r => "The relay said no (" + r.Reason + ").", RequestFailedException r => r.ErrorCode == CommonErrorCodes.TransportError || r.ErrorCode == CommonErrorCodes.Timeout ? "There is no connection to the internet." : "The service said no (" + r.ErrorCode + ").", _ => e.Message
        };

        // ---- lobbies

        public async void Host(bool isPublic, GameMode mode, string name, Action<OnlineRoom> done)
        {
            RelayLine line = null; try
            {
                Leave(); Allocation a = await RelayService.Instance.CreateAllocationAsync(Guests); string relay = await RelayService.Instance.GetJoinCodeAsync(a.AllocationId); line = new RelayLine(a.ToRelayServerData(Encryption), true); if (line.Error != "") throw new InvalidOperationException(line.Error);
                lobby = await LobbyService.Instance.CreateLobbyAsync(name, MatchState.Players, new CreateLobbyOptions { IsPrivate = !isPublic, Data = Data(relay, mode) }); code = lobby.LobbyCode; Activity(); done(new OnlineRoom { host = true, line = line, code = lobby.LobbyCode });
            }
            catch (Exception e) { line?.Dispose(); done(new OnlineRoom { error = Words(e) }); }
        }
        static Dictionary<string, DataObject> Data(string relay, GameMode mode)
        {
            var d = new Dictionary<string, DataObject> { [ModeKey] = new DataObject(DataObject.VisibilityOptions.Public, ((int)mode).ToString(), DataObject.IndexOptions.S1), [VersionKey] = new DataObject(DataObject.VisibilityOptions.Public, Protocol.Version.ToString(), DataObject.IndexOptions.S2) }; if (relay != null) d[RelayKey] = new DataObject(DataObject.VisibilityOptions.Member, relay); return d;
        }
        async Task<OnlineRoom> Enter(Lobby l)
        {
            if (!l.Data.TryGetValue(VersionKey, out DataObject v) || v.Value != Protocol.Version.ToString()) { _ = Quietly(LobbyService.Instance.RemovePlayerAsync(l.Id, Account)); return new OnlineRoom { error = Protocol.Explain(Refusal.Version) }; }
            JoinAllocation a = await RelayService.Instance.JoinAllocationAsync(l.Data[RelayKey].Value); var line = new RelayLine(a.ToRelayServerData(Encryption), false); if (line.Error != "") { line.Dispose(); return new OnlineRoom { error = line.Error }; } lobby = l; code = l.LobbyCode; Activity(); return new OnlineRoom { line = line, peer = 1, code = l.LobbyCode ?? "" };
        }
        public async void Join(string wanted, Action<OnlineRoom> done) { try { Leave(); done(await Enter(await LobbyService.Instance.JoinLobbyByCodeAsync(wanted))); } catch (Exception e) { done(new OnlineRoom { error = Words(e) }); } }
        public async void Quick(GameMode? mode, Action<OnlineRoom> done)
        {
            var filter = new List<QueryFilter> { new QueryFilter(QueryFilter.FieldOptions.AvailableSlots, "0", QueryFilter.OpOptions.GT), new QueryFilter(QueryFilter.FieldOptions.S2, Protocol.Version.ToString(), QueryFilter.OpOptions.EQ) }; if (mode != null) filter.Add(new QueryFilter(QueryFilter.FieldOptions.S1, ((int)mode.Value).ToString(), QueryFilter.OpOptions.EQ));
            try { Leave(); done(await Enter(await LobbyService.Instance.QuickJoinLobbyAsync(new QuickJoinLobbyOptions { Filter = filter }))); }
            catch (LobbyServiceException e) when (e.Reason == LobbyExceptionReason.NoOpenLobbies || e.Reason == LobbyExceptionReason.LobbyNotFound) { done(null); }
            catch (Exception e) { done(new OnlineRoom { error = Words(e) }); }
        }
        public async void Describe(int players, GameMode mode, bool isPublic, bool playing)
        {
            Lobby l = lobby; if (l == null || l.HostId != Account) return; try { await LobbyService.Instance.SendHeartbeatPingAsync(l.Id); await LobbyService.Instance.UpdateLobbyAsync(l.Id, new UpdateLobbyOptions { IsPrivate = !isPublic, IsLocked = playing, Data = Data(null, mode) }); } catch (Exception e) { Debug.LogWarning("The lobby could not be described: " + e.Message); }
        }
        public void Leave() { Lobby l = lobby; lobby = null; code = ""; if (l == null || !Ready) return; _ = Quietly(l.HostId == Account ? LobbyService.Instance.DeleteLobbyAsync(l.Id) : LobbyService.Instance.RemovePlayerAsync(l.Id, Account)); Activity(); }
        static async Task Quietly(Task t) { try { await t; } catch (Exception e) { Debug.Log("Not done: " + e.Message); } }

        // ---- friends

        [Preserve, Serializable] public sealed class Where { [Preserve] public string code { get; set; } = ""; [Preserve] public Where() { } }
        [Preserve, Serializable] public sealed class Call { [Preserve] public string name { get; set; } = ""; [Preserve] public string code { get; set; } = ""; [Preserve] public Call() { } }
        void Activity() { if (friendsReady) _ = Quietly(FriendsService.Instance.SetPresenceActivityAsync(new Where { code = code })); }
        void Renew()
        {
            if (!friendsReady) return; friends.Clear(); foreach (Relationship r in FriendsService.Instance.IncomingFriendRequests) friends.Add(new Friend { account = r.Member.Id, name = NameOf(r.Member), asks = true });
            foreach (Relationship r in FriendsService.Instance.Friends) { Presence p = r.Member.Presence; bool on = p != null && (p.Availability == Availability.Online || p.Availability == Availability.Busy || p.Availability == Availability.Away); friends.Add(new Friend { account = r.Member.Id, name = NameOf(r.Member), online = on }); }
        }
        static string NameOf(Member m) { string n = m.Profile?.Name ?? ""; int cut = n.IndexOf('#'); return n == "" ? "SUBJECT " + m.Id.Substring(0, Math.Min(4, m.Id.Length)).ToUpperInvariant() : cut > 0 ? n.Substring(0, cut) : n; }
        public async void AddFriend(string nameOrId, Action<string> done)
        {
            if (!friendsReady) { done("The friends service is not reachable."); return; } try { if (nameOrId.Contains("#")) await FriendsService.Instance.AddFriendByNameAsync(nameOrId); else await FriendsService.Instance.AddFriendAsync(nameOrId); Renew(); done("Asked. They have to say yes."); } catch (Exception e) { done("That did not work: " + Words(e)); }
        }
        public async void Accept(Friend f) { if (!friendsReady) return; await Quietly(FriendsService.Instance.AddFriendAsync(f.account)); Renew(); }
        public async void Remove(Friend f) { if (!friendsReady) return; await Quietly(f.asks ? FriendsService.Instance.DeleteIncomingFriendRequestAsync(f.account) : FriendsService.Instance.DeleteFriendAsync(f.account)); Renew(); }
        public void Invite(Friend f, string to) { if (friendsReady) _ = Quietly(FriendsService.Instance.MessageAsync(f.account, new Call { name = mine, code = to })); } string mine = "";
        void Message(IMessageReceivedEvent e) { try { Call c = e.GetAs<Call>(); if (c != null && !string.IsNullOrEmpty(c.code)) { Friend f = friends.Find(x => x.account == e.UserId); if (f != null) Invited?.Invoke(f.name, c.code); } } catch (Exception x) { Debug.LogWarning("An invitation could not be read: " + x.Message); } }

        // ---- reports, the career, the boards

        static string Reason(string kind) => kind switch { "HATE SPEECH" => ReportReason.HateSpeech, "CHEATING" => ReportReason.Hacking, "RUINING THE GAME" => ReportReason.Sabotage, "NAME OR LOOK" => ReportReason.InappropriatePlayerName, "YOUNG CHILD" => ReportReason.PredatoryBehavior, "SEXUAL CONTENT" => ReportReason.PredatoryBehavior, _ => ReportReason.VerbalAbuse };
        public async void Report(string account, string name, string category, string context, Action<bool> done)
        {
            if (!Ready || account == "" || account.StartsWith("lan-", StringComparison.Ordinal)) { done(false); return; } try { await Moderation.Instance.ReportPlayer(Moderation.Instance.NewReport(account, new ReportReason(Reason(category)))); done(true); } catch (Exception e) { Debug.LogWarning("The report could not be sent: " + e.Message); done(false); }
        }
        public void Save(string key, byte[] data) { if (Ready) _ = Quietly(CloudSaveService.Instance.Files.Player.SaveAsync(key, data)); }
        public async void Load(string key, Action<byte[]> done) { byte[] d = null; try { if (Ready) d = await CloudSaveService.Instance.Files.Player.LoadBytesAsync(key); } catch (Exception e) { Debug.Log("Nothing in the cloud under " + key + ": " + e.Message); } done(d); }
        public void Score(string board, int value) { if (Ready) _ = Quietly(LeaderboardsService.Instance.AddPlayerScoreAsync(board, value)); }
        public async void Board(string board, Action<List<(string name, int value)>> done)
        {
            try { var page = await LeaderboardsService.Instance.GetScoresAsync(board, new GetScoresOptions { Limit = 10 }); var l = new List<(string, int)>(); foreach (var e in page.Results) { int cut = e.PlayerName.IndexOf('#'); l.Add((cut > 0 ? e.PlayerName.Substring(0, cut) : e.PlayerName, (int)e.Score)); } done(l); } catch (Exception e) { Debug.LogWarning("The board could not be read: " + e.Message); done(null); }
        }
        public void Dispose() { closed = true; Leave(); if (friendsReady) { FriendsService.Instance.MessageReceived -= Message; _ = Quietly(FriendsService.Instance.SetPresenceAvailabilityAsync(Availability.Offline)); } Ready = false; }
    }
}
