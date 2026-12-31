using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
    public sealed class NetTests
    {
        const float Dt = 1 / 60f;

        /// <summary>A line as a browser has it: it knows no addresses, only names that somebody may have taken.</summary>
        internal sealed class Turning : ITurningLine
        {
            readonly ITransport t; readonly Dictionary<int, string> names; readonly string mine; int place = -1, taken = -1; public Turning(ITransport t, int port, Dictionary<int, string> names) { this.t = t; this.names = names; mine = "mem:" + port; }
            string Where => names.TryGetValue(place, out string s) ? s : null; public void Send(int peer, byte[] d, int n) { string a = peer == 1 ? Where : "mem:" + (peer - 2); if (a != null) t.Send(t.PeerAt(a), d, n); } public void Poll(Action<int, byte[], int> packet) => t.Poll((from, d, n) => packet("mem:" + from == Where ? 1 : from + 2, d, n));
            public void Forget(int peer) { } public string AddressOf(int peer) => "web:" + peer; public int PeerAt(string a) => a != null && a.StartsWith("web:") ? int.Parse(a.Substring(4)) : -1; public void Dispose() => t.Dispose(); public int Follow(int seat) { place = seat; return 1; } public void Take(int seat) => names[taken = seat] = mine; public void Return() => names.Remove(taken);
        }

        /// <summary>Several devices on one bad network. Everyone stands where the host has put them and sways a little.</summary>
        internal sealed class Party
        {
            public readonly MemoryNet net; public readonly List<GameSession> all = new List<GameSession>(); public readonly Dictionary<GameSession, int> port = new Dictionary<GameSession, int>(); public readonly List<GameEvent>[] heard; public readonly Vec3[] at; readonly bool[] stopped; int ports; public float time;
            public Party(int n, float latency = 0.05f, float jitter = 0.02f, float loss = 0.03f, MatchRules rules = null, bool isPublic = false, bool turning = false)
            {
                var names = new Dictionary<int, string> { [-1] = "mem:0" }; net = new MemoryNet { latency = latency, jitter = jitter, loss = loss, doubled = 0.01f }; heard = new List<GameEvent>[n]; at = new Vec3[n]; stopped = new bool[n]; for (int i = 0; i < n; i++) { var id = new Identity { name = "P" + i, account = "acc" + i, look = (uint)i }; Add(i == 0 ? GameSession.Open(net.Open(), id, rules ?? new MatchRules { events = false }, isPublic, "ABC234") : turning ? GameSession.Join(new Turning(net.Open(), i, names), 1, "abc234", id) : GameSession.Join(net.Open(), "mem:0", "abc234", id)); if (i == 0) Run(0.2f); }
            }
            public GameSession Add(GameSession s) { int k = all.Count; all.Add(s); port[s] = ports++; if (k < heard.Length) { heard[k] = new List<GameEvent>(); s.Client.Happened += e => heard[k].Add(e); s.Client.Warped += (p, y) => at[k] = p; } return s; }
            public void Run(float seconds, Action each = null) { for (float t = 0; t < seconds; t += Dt) { net.Step(Dt); time += Dt; for (int i = 0; i < all.Count; i++) if (i >= stopped.Length || !stopped[i]) all[i].Update(Dt, Pose.At((i < at.Length ? at[i] : Vec3.Zero) + new Vec3(Mathx.Sin(time * 2) * 0.2f, 0, 0), time)); each?.Invoke(); } }
            public bool Until(Func<bool> f, float most) { for (float t = 0; t < most; t += 0.1f) { if (f()) return true; Run(0.1f); } return f(); }
            /// <summary>The power goes out: no goodbye, no more packets.</summary>
            public void Kill(int i) { stopped[i] = true; net.dead.Add(i); }
            public void Start() { foreach (GameSession s in all) s.Client.SetReady(true); Assert.IsTrue(Until(() => all.All(s => s.Client.State != null), 12), "The match did not begin for everybody"); }
        }

        static byte[] Bytes(MatchState s, int record) { Wire w = Wire.Writer(); s.Record(record, w); return w.ToArray(); }

        [Test] public void What_must_arrive_arrives_once_and_in_order()
        {
            var net = new MemoryNet { latency = 0.06f, jitter = 0.05f, loss = 0.25f, doubled = 0.1f }; ITransport a = net.Open(), b = net.Open(); float now = 0; var ca = new Channel((d, n) => a.Send(1, d, n), 0, 9); var cb = new Channel((d, n) => b.Send(0, d, n), 0, 9); var got = new List<int>(); var rng = new Rng(4); int sent = 0; var arrived = new HashSet<uint>(); var loose = new HashSet<uint>(); ca.onArrived = n => arrived.Add(n);
            void Take(byte[] m) { int id = BitConverter.ToInt32(m, 0); got.Add(id); for (int i = 4; i < m.Length; i++) if (m[i] != (byte)(id * 7 + i)) Assert.Fail("Damaged"); }
            for (int k = 0; k < 2400; k++) { now += Dt; net.Step(Dt); if (sent < 500 && k % 2 == 0) { var m = new byte[4 + rng.Range(0, rng.Chance(0.05f) ? 9000 : 300)]; BitConverter.GetBytes(sent).CopyTo(m, 0); for (int i = 4; i < m.Length; i++) m[i] = (byte)(sent * 7 + i); ca.Queue(m); sent++; } if (k < 1500) { Wire w = Wire.Writer(8); uint v = (uint)k; w.UInt(ref v); ca.Loose(16, w, now, new List<uint> { v }); } a.Poll((f, d, n) => ca.Receive(d, n, now, null, null)); b.Poll((f, d, n) => cb.Receive(d, n, now, Take, (kind, w, seq) => { uint v = 0; w.UInt(ref v); Assert.IsTrue(loose.Add(v), "Loose news came twice"); })); ca.Flush(now); cb.Flush(now); }
            CollectionAssert.AreEqual(Enumerable.Range(0, 500), got); Assert.AreEqual(0, ca.Backlog); Assert.That(loose.Count, Is.InRange(1000, 1300)); foreach (uint n in arrived) Assert.IsTrue(loose.Contains(n), "Reported as arrived but it never did"); Assert.Greater(arrived.Count, loose.Count * 0.9f); Assert.That(ca.Rtt, Is.InRange(0.1f, 0.3f));
        }

        [Test] public void Eight_play_over_a_bad_line_and_all_see_the_same()
        {
            var p = new Party(8, 0.07f, 0.04f, 0.08f, new MatchRules { events = false }); Assert.IsTrue(p.Until(() => p.all.All(s => s.Status == SessionStatus.Online && s.Client.Lobby.Count == 8), 8)); CollectionAssert.AreEquivalent(Enumerable.Range(0, 8), p.all.Select(s => s.Client.Seat)); p.Start(); long before = p.net.bytes; p.Run(20); float each = (p.net.bytes - before) / 20f / 7 / 1024; Assert.Less(each, 34, "kB/s for each guest, both ways");
            Match m = p.all[0].Host.Match; Assert.AreEqual(1, m.Actors.Count(a => a.used && a.Infected)); foreach (GameSession s in p.all) Assert.AreEqual(1, s.Client.State.actors.Count(a => a.used && a.Infected)); m.AddHazard(HazardKind.SporeCloud, m.Actors[0].pose.head, 2, 20, 3); m.state.devices[5].Set(DeviceFlags.Broken, true); m.Spawn(ItemKind.Decoy, m.Actors[1].pose.head); p.Run(1.5f);
            foreach (GameSession s in p.all) { int off = 0; for (int i = 1 + MatchState.Actors; i < m.state.RecordCount; i++) if (i != 1 + MatchState.Actors + MatchState.MaxItems + MatchState.MaxTasks && !Bytes(m.state, i).SequenceEqual(Bytes(s.Client.State, i))) off++; Assert.LessOrEqual(off, 2, "Something differs for " + s.Client.me.name); Assert.AreEqual(HazardKind.SporeCloud, s.Client.State.hazards[0].kind); }
            foreach (GameSession s in p.all) for (int i = 0; i < 8; i++) if (i != s.Client.Seat) Assert.Less(Vec3.Distance(s.Client.State.actors[i].pose.head, m.Actors[i].pose.head), 0.2f); foreach (var h in p.heard) Assert.IsTrue(h.Any(e => e.kind == EventKind.RoleReveal)); Assert.IsTrue(p.heard.All(h => h.Count(e => e.kind == EventKind.RoleReveal) == 1), "Everyone learns their own part and nobody else's");
        }

        [Test] public void Commands_reach_the_host_and_change_the_world_for_everyone()
        {
            var p = new Party(3, rules: new MatchRules { events = false, fillWithBots = false }); p.Until(() => p.all.All(s => s.Status == SessionStatus.Online), 5); p.Start(); p.Run(1); Match m = p.all[0].Host.Match; GameSession hand = p.all.Skip(1).First(x => m.Actors[x.Client.Seat].Survivor); int who = hand.Client.Seat; Item i = m.Spawn(ItemKind.Can, m.Actors[who].pose.Hand(1)); p.Run(0.5f); Assert.AreEqual(ItemWhere.World, hand.Client.State.items[i.index].where); hand.Client.Send(new Command { kind = CommandKind.Take, target = i.index, hand = 1 }); p.Run(0.6f);
            foreach (GameSession s in p.all) { Assert.AreEqual(i.index, s.Client.State.actors[who].item1); Assert.AreEqual(who, s.Client.State.items[i.index].holder); } hand.Client.Send(new Command { kind = CommandKind.Throw, target = -1, hand = 1, direction = new Vec3(0, 3, 4) }); p.Run(0.6f); foreach (GameSession s in p.all) Assert.AreEqual(-1, s.Client.State.actors[who].item1); Assert.IsTrue(p.heard[0].Any(e => e.kind == EventKind.ItemThrown && e.actor == who));
        }

        /// <summary>A guest shoots over a bad line. The host alone says what comes of it, everybody learns the same, and nobody sees a creature fall that has not.</summary>
        [Test] public void A_fight_is_the_same_for_everyone()
        {
            var p = new Party(3, 0.07f, 0.03f, 0.08f, new MatchRules { events = false, fillWithBots = false }); p.Until(() => p.all.All(s => s.Status == SessionStatus.Online), 5); p.Start(); p.Run(1); Match m = p.all[0].Host.Match; while (m.state.phase == MatchPhase.HeadStart && p.time < 200) p.Run(1); int hunter = m.Actors.First(a => a.used && a.Infected).index; GameSession gun = p.all.Skip(1).First(x => m.Actors[x.Client.Seat].Survivor); int who = gun.Client.Seat; Actor v = m.Actors[hunter], me = m.Actors[who]; if (v.creature == Creature.None) { v.creature = Creature.Stalker; Match.Mend(v); }
            Vec3 spot = new Vec3(4, 0.9f, 20); int Index(int seat) => p.all.FindIndex(s => s.Client.Seat == seat); void Stand() { p.at[Index(who)] = spot; p.at[Index(hunter)] = spot + new Vec3(0, 0, 1.2f); } m.Warp(me, spot, 0); m.Warp(v, spot + new Vec3(0, 0, 1.2f), Mathx.Pi); Stand(); p.Run(1); Item g = m.Spawn(ItemKind.BoltGun, me.pose.Hand(1)); g.charge = 2; p.Run(0.4f); gun.Client.Send(new Command { kind = CommandKind.Take, target = g.index, hand = 1 }); p.Run(0.6f); Assert.AreEqual(g.index, me.item1);
            int early = 0; void Watch() { foreach (GameSession s in p.all) { Actor o = s.Client.State.actors[hunter]; if (!o.Up && v.Up) early++; } } for (int k = 0; k < 16 && v.Up; k++) { Stand(); g.charge = 2; Vec3 hand = gun.Client.State.actors[who].pose.head + new Vec3(0, -0.1f, 0.2f), to = gun.Client.State.actors[hunter].pose.Chest; gun.Client.Send(new Command { kind = CommandKind.Fire, hand = 1, target = -1, position = hand, direction = to - hand }); p.Run(1.1f, Watch); if (k == 0) { Assert.Less(v.health, 100, $"the shot of a guest counts: charge {g.charge} at {me.pose.head} hand {me.pose.right} it {v.pose.head} {v.life} {v.creature} {m.state.phase} immune {v.immune} said {string.Join(",", p.heard[0].Skip(Math.Max(0, p.heard[0].Count - 9)).Select(e => e.kind + ":" + e.actor))}"); p.Run(0.5f); foreach (GameSession s in p.all) { Assert.AreEqual(v.health, s.Client.State.actors[hunter].health, 1.5f); Assert.AreEqual(g.charge, s.Client.State.items[g.index].charge); } } }
            Assert.IsFalse(v.Up); Assert.AreEqual(0, early, "it fell somewhere before it had fallen"); p.Run(0.6f); foreach (GameSession s in p.all) { Assert.AreEqual(v.life, s.Client.State.actors[hunter].life); Assert.AreEqual(v.maim, s.Client.State.actors[hunter].maim); } foreach (var h in p.heard) { Assert.AreEqual(1, h.Count(e => e.kind == EventKind.Died && e.actor == hunter)); Assert.IsTrue(h.Any(e => e.kind == EventKind.Wounded)); Assert.IsTrue(h.Any(e => e.kind == EventKind.Shot && e.actor == who)); }
        }

        [Test] public void Whoever_loses_the_connection_gets_their_place_back()
        {
            var p = new Party(4); p.Until(() => p.all.All(s => s.Status == SessionStatus.Online), 5); p.Start(); p.Run(2); GameSession g = p.all[2]; int seat = g.Client.Seat; int starts = 0; g.Client.MatchStarted += () => starts++; uint seed = g.Client.State.seed; p.net.dead.Add(2); p.Run(9); Match m = p.all[0].Host.Match; Assert.IsFalse(m.Actors[seat].connected); Assert.IsNotNull(m.brains[seat], "Somebody keeps the body going"); Assert.IsFalse(p.all[1].Client.Lobby.seats[seat].connected); Assert.AreNotEqual(SessionStatus.Online, g.Status);
            p.net.dead.Remove(2); Assert.IsTrue(p.Until(() => g.Status == SessionStatus.Online && !g.IsHost, 12), "It did not come back"); p.Run(1); Assert.AreEqual(seat, g.Client.Seat); Assert.AreEqual(seed, g.Client.State.seed); Assert.IsTrue(m.Actors[seat].connected); Assert.IsNull(m.brains[seat]); Assert.AreEqual(0, starts, "The scene must not load again"); Assert.IsTrue(ReferenceEquals(m, p.all[0].Host.Match)); Assert.Less(Vec3.Distance(p.at[2], m.Actors[seat].pose.head), 0.5f);
        }

        [Test] public void A_short_dropout_goes_unnoticed()
        {
            var p = new Party(3); p.Until(() => p.all.All(s => s.Status == SessionStatus.Online), 5); p.Start(); p.net.dead.Add(1); p.Run(1.6f); p.net.dead.Remove(1); p.Run(1); Assert.AreEqual(SessionStatus.Online, p.all[1].Status); Assert.IsTrue(p.all[0].Host.Match.Actors[p.all[1].Client.Seat].connected);
        }

        [TestCase(false, false)] [TestCase(true, false)] [TestCase(false, true)] [TestCase(true, true)] public void The_match_goes_on_when_the_host_is_gone(bool politely, bool turning)
        {
            var p = new Party(5, rules: new MatchRules { events = false }, turning: turning); p.Until(() => p.all.All(s => s.Status == SessionStatus.Online), 5); p.Start(); p.Run(30); Match old = p.all[0].Host.Match; Item mark = old.Spawn(ItemKind.Decoy, old.Actors[1].pose.head); old.state.devices[7].Set(DeviceFlags.Broken, true); old.state.finished = 1; p.Run(1.5f); float clock = old.state.clock; int[] seats = p.all.Select(s => s.Client.Seat).ToArray(); Team[] teams = old.Actors.Select(a => a.team).ToArray(); int starts = 0; foreach (GameSession s in p.all) s.Client.MatchStarted += () => starts++;
            if (politely) { p.all[0].Leave(); p.Run(0.2f); } p.Kill(0); var rest = p.all.Skip(1).ToList(); Assert.IsTrue(p.Until(() => rest.Count(s => s.IsHost) == 1 && rest.All(s => s.Status == SessionStatus.Online), 22), string.Join(" ", rest.Select(s => s.Status + s.Ended))); p.Run(2); GameSession h = rest.First(s => s.IsHost); Match m = h.Host.Match; Assert.IsNotNull(m); Assert.AreEqual(rest.Min(s => s.Client.Seat), h.Client.Seat, "The next seat takes over");
            for (int i = 0; i < 4; i++) { Assert.AreEqual(seats[i + 1], rest[i].Client.Seat); Assert.IsTrue(m.Actors[seats[i + 1]].connected); Assert.AreEqual(m.state.seed, rest[i].Client.State.seed); Assert.IsTrue(rest[i].Client.State.devices[7].Has(DeviceFlags.Broken)); } Assert.IsNotNull(m.brains[seats[0]], "A bot goes on for the one who left"); for (int i = 0; i < 8; i++) if (old.Actors[i].life == Life.Active && m.Actors[i].life == Life.Active) Assert.AreEqual(teams[i], m.Actors[i].team); Assert.That(clock - m.state.clock, Is.InRange(0f, 6f)); Assert.AreEqual(ItemKind.Decoy, m.state.items[mark.index].kind); Assert.That(m.state.finished, Is.InRange(1, 3), "a bot may finish one more in the meantime"); Assert.AreEqual(0, starts);
            m.state.clock = 1; Assert.IsTrue(p.Until(() => rest.All(s => s.Client.State == null), 40), m.state.phase + " " + m.state.phaseTime + " " + h.Host.Match + " " + string.Join(" ", rest.Select(s => s.Status + s.Ended + s.Client.Link + (s.Client.State?.phase))) + " The match has to come to its end and lead back to the lobby"); Assert.IsTrue(p.Until(() => rest.All(s => s.Client.Lobby.phase == LobbyPhase.Gathering), 2)); Assert.IsTrue(p.Until(() => rest[3].Client.Lobby.Count == 4, 70), "In the end the seat becomes free");
        }

        [TestCase(false)] [TestCase(true)] public void Who_was_only_cut_off_goes_back_instead_of_playing_alone(bool turning)
        {
            var p = new Party(4, rules: new MatchRules { events = false }, turning: turning); p.Until(() => p.all.All(s => s.Status == SessionStatus.Online), 5); p.Start(); p.Run(3); p.net.dead.Add(1); p.Run(11); Assert.IsTrue(p.all[1].IsHost, "It believes that the host is gone, and it is next"); p.net.dead.Remove(1); Assert.IsTrue(p.Until(() => !p.all[1].IsHost && p.all[1].Status == SessionStatus.Online, 14)); p.Run(1); Assert.IsTrue(p.all[0].IsHost); Assert.IsTrue(p.all[0].Host.Match.Actors[p.all[1].Client.Seat].connected); Assert.AreEqual(4, p.all[0].Host.Humans);
        }

        [Test] public void Clear_words_for_everyone_who_cannot_come_in()
        {
            var p = new Party(8); p.Until(() => p.all.All(s => s.Status == SessionStatus.Online), 5); GameSession nine = p.Add(GameSession.Join(p.net.Open(), "mem:0", "ABC234", new Identity { name = "nine" })); p.Run(1); Assert.AreEqual(SessionStatus.Ended, nine.Status); StringAssert.Contains("full", nine.Ended);
            GameSession wrong = p.Add(GameSession.Join(p.net.Open(), "mem:0", "XXXXXX", new Identity { name = "w" })); p.Run(1); StringAssert.Contains("code", wrong.Ended); p.all[0].Client.Kick(p.all[3].Client.Seat); p.Run(1); Assert.AreEqual(SessionStatus.Ended, p.all[3].Status); StringAssert.Contains("removed", p.all[3].Ended); GameSession again = p.Add(GameSession.Join(p.net.Open(), "mem:0", "ABC234", new Identity { name = "P3", account = "acc3" })); p.Run(1); StringAssert.Contains("removed", again.Ended);
            p.all[4].Client.Kick(0); p.Run(1); Assert.AreEqual(SessionStatus.Online, p.all[0].Status, "Only the host can do that"); GameSession nowhere = p.Add(GameSession.Join(p.net.Open(), "mem:77", "", new Identity())); p.Run(10); StringAssert.Contains("Could not reach", nowhere.Ended);
        }

        [Test] public void In_the_lobby_people_see_each_other_move()
        {
            var p = new Party(3); p.Until(() => p.all.All(s => s.Status == SessionStatus.Online), 5); p.at[1] = new Vec3(3, 1, -2); p.Run(1); int one = p.all[1].Client.Seat; foreach (int k in new[] { 0, 2 }) { Assert.IsTrue(p.all[k].Client.Here(one)); Assert.Less(Vec3.Distance(p.all[k].Client.PoseOf(one).head, new Vec3(3, 1, -2)), 0.5f); } p.Kill(1); p.Run(2.6f); Assert.IsFalse(p.all[2].Client.Here(one));
        }

        [Test] public void The_lobby_votes_and_counts_down()
        {
            var p = new Party(4, isPublic: true); p.Until(() => p.all.All(s => s.Status == SessionStatus.Online), 5); p.all[1].Client.Vote(2); p.all[2].Client.Vote(2); p.all[3].Client.Vote(1); foreach (GameSession s in p.all.Skip(1)) s.Client.SetReady(true); p.Run(2); Assert.AreEqual(LobbyPhase.Gathering, p.all[1].Client.Lobby.phase); p.all[0].Client.SetReady(true); p.Run(1); Assert.AreEqual(LobbyPhase.Countdown, p.all[1].Client.Lobby.phase); p.all[2].Client.SetReady(false); p.Run(1); Assert.AreEqual(LobbyPhase.Gathering, p.all[1].Client.Lobby.phase); p.Start(); Assert.AreEqual(GameMode.Blackout, p.all[3].Client.Rules.mode);
            GameSession late = p.Add(GameSession.Join(p.net.Open(), "mem:0", "", new Identity { name = "late" })); p.Run(1); StringAssert.Contains("code", late.Ended); late = p.Add(GameSession.Join(p.net.Open(), "mem:0", "ABC234", new Identity { name = "late" })); p.Run(2); Assert.AreEqual(SessionStatus.Online, late.Status); Assert.IsNotNull(late.Client.State, "Who comes late watches"); Assert.IsTrue(late.Client.Lobby.seats[late.Client.Seat].waiting);
        }

        [Test] public void Over_real_sockets_it_finds_a_room_by_its_code_and_plays()
        {
            using (var line = new UdpTransport()) using (var other = new UdpTransport())
            {
                GameSession h = GameSession.Open(line, new Identity { name = "HOST" }, new MatchRules { events = false }, false, "QRS789"); using (var stranger = new Finder("", "127.0.0.1:" + line.Port)) using (var f = new Finder("qrs789", "127.0.0.1:" + line.Port))
                {
                    GameSession g = null; for (int i = 0; i < 1500 && (g == null || g.Client.State == null || g.Client.PlayTime < 2); i++) { h.Update(Dt, Pose.At(h.Client.Me?.warpTo ?? Vec3.Zero, 0)); f.Update(Dt); stranger.Update(Dt); if (g == null && f.ByCode("QRS789") is RoomInfo r) { g = GameSession.Join(other, r.address, r.code, new Identity { name = "GUEST" }); } g?.Update(Dt, Pose.At(g.Client.Me?.warpTo ?? Vec3.Zero, 0)); if (g != null && g.Status == SessionStatus.Online && h.Client.Lobby.Count == 2 && h.Client.Lobby.phase == LobbyPhase.Gathering) { h.Client.SetReady(true); g.Client.SetReady(true); } System.Threading.Thread.Sleep(1); }
                    Assert.IsNotNull(g, "The room was not found"); Assert.IsNotNull(g.Client.State); Assert.AreEqual(8, g.Client.State.actors.Count(a => a.used)); Assert.AreEqual(0, stranger.rooms.Count, "A private room does not show itself to those without the code");
                }
            }
        }

        [Test] public void Speech_reaches_those_who_are_near_and_nobody_else()
        {
            var p = new Party(4, 0.04f, 0.02f, 0.02f); Assert.IsTrue(p.Until(() => p.all.All(s => s.Client.Lobby.Count == 4), 8)); var got = new int[4, 4]; for (int i = 0; i < 4; i++) { int me = i; p.all[i].Client.Spoke += (who, d, from, n) => { Assert.AreEqual(166, n); Assert.AreEqual((byte)(who * 40 + 7), d[from + 9]); got[p.all[me].Client.Seat, who]++; }; }
            byte[] Packet(int seat) { var b = new byte[166]; b[9] = (byte)(seat * 40 + 7); return b; } int say = 0; void Speak(int who) { if (say++ % 2 == 0) p.all[who].Client.Talk(Packet(p.all[who].Client.Seat)); }
            p.Run(1, () => Speak(1)); int s1 = p.all[1].Client.Seat; for (int i = 0; i < 4; i++) if (i != 1) Assert.That(got[p.all[i].Client.Seat, s1], Is.InRange(22, 30), "in the holding area everybody is heard"); Assert.AreEqual(0, got[s1, s1]);
            p.Start(); p.Run(1); Array.Clear(got, 0, got.Length); Match m = p.all[0].Host.Match; Vec3 far = m.level.spots.Select(s => s.position).OrderByDescending(s => Vec3.Distance(s, m.Actors[s1].pose.head)).First(); int other = p.all[2].Client.Seat; m.Warp(m.Actors[other], far, 0); m.Warp(m.Actors[p.all[3].Client.Seat], m.Actors[s1].pose.head + Vec3.Down, 0); p.Run(1); Assert.That(Vec3.Distance(m.Actors[other].pose.head, m.Actors[s1].pose.head), Is.GreaterThan(Protocol.Earshot)); p.Run(1, () => Speak(1)); Assert.That(got[p.all[3].Client.Seat, s1], Is.GreaterThan(15)); Assert.AreEqual(0, got[other, s1], "too far away");
            var flood = got[p.all[3].Client.Seat, s1]; p.Run(1, () => { for (int k = 0; k < 10; k++) p.all[1].Client.Talk(Packet(s1)); }); Assert.That(got[p.all[3].Client.Seat, s1] - flood, Is.LessThan(90), "nobody can flood the others"); foreach (GameSession s in p.all) s.Leave();
        }
    }
}
