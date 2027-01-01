using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
    /// <summary>Hide and seek: who seeks, who is caught and who is not, what each side can do, who has won, and the round after it.</summary>
    public class HideSeekTests
    {
        const float Dt = 1 / 60f;
        static void Run(Match m, float s, Action each = null) { for (float t = 0; t < s; t += Dt) { m.Step(Dt); each?.Invoke(); } }
        /// <summary>Eight people who do nothing by themselves. The first of them seeks.</summary>
        static Match Round(SeekKind kind = SeekKind.Infection, bool hunt = true, int people = 8)
        {
            var m = new Match(MatchRules.For(kind), new Balance(), 5); for (int i = 0; i < people; i++) m.Join(i, "P" + i, false); m.Begin(kind == SeekKind.Double ? new[] { 0, 1 } : new[] { 0 }); for (int i = 0; i < people; i++) m.brains[i] = null; if (hunt) { Run(m, m.balance.seek.Hiding(kind) + 0.2f); Assert.AreEqual(MatchPhase.Hunt, m.state.phase); } return m;
        }
        static void Put(Match m, int who, Vec3 at, Vec3? looks = null) { Vec3 v = (looks ?? at + Vec3.Forward) - at; m.Warp(m.Actors[who], at, (float)Math.Atan2(v.x, v.z)); }
        /// <summary>A hand goes to a place and touches somebody there, or says so.</summary>
        static bool Touch(Match m, int by, int whom, Vec3? hand = null)
        {
            Actor a = m.Actors[by], v = m.Actors[whom]; Pose p = a.pose; p.right = hand ?? v.pose.head + Vec3.Down * 0.25f; a.pose = p; Run(m, 0.5f); int before = a.infections; m.Apply(by, new Command { kind = CommandKind.Strike, hand = 1, target = whom, position = p.right, time = (uint)(m.time * 1000) }); return a.infections > before;
        }
        static readonly Vec3 Open_ = new Vec3(0, 0.95f, -1.6f);

        [Test] public void The_seeker_waits_behind_a_door_and_then_it_opens()
        {
            Match m = Round(hunt: false); Actor s = m.Actors[0]; Assert.AreEqual(MatchPhase.HeadStart, m.state.phase); Assert.That(m.state.phaseTime, Is.InRange(39, 41)); Assert.IsTrue(s.Infected && s.creature != Creature.None && s.alpha); Assert.AreEqual(7, m.HidersLeft); Assert.AreEqual("HOLD", m.level.RoomAt(s.pose.head).name); int door = m.level.devices.First(d => d.name == "shutter_alpha").id; Assert.AreEqual(0, m.state.devices[door].value);
            Put(m, 0, Open_); Put(m, 1, Open_ + Vec3.Forward * 0.6f); Assert.IsFalse(Touch(m, 0, 1), "nobody is caught while they hide"); m.Apply(0, new Command { kind = CommandKind.Ability, target = 0, direction = Vec3.Forward }); Assert.AreNotEqual(Knack.Burst, m.Actors[0].doing); Run(m, 41); Assert.AreEqual(MatchPhase.Hunt, m.state.phase); Run(m, 3); Assert.That(m.state.devices[door].value, Is.GreaterThan(0.9f));
        }

        [Test] public void A_touch_catches_and_whoever_is_caught_seeks()
        {
            Match m = Round(); Put(m, 0, Open_); Put(m, 1, Open_ + new Vec3(0, 0, 3)); Assert.IsFalse(Touch(m, 0, 1), "an arm is not three metres long"); Put(m, 1, Open_ + Vec3.Forward * 0.7f); m.events.Clear(); Assert.IsTrue(Touch(m, 0, 1)); Actor v = m.Actors[1];
            Assert.AreEqual(Team.Infected, v.team); Assert.AreEqual(Life.Turning, v.life); Assert.AreNotEqual(Creature.None, v.creature); Assert.AreEqual(6, m.HidersLeft); Assert.AreEqual(m.balance.seek.catches, m.Actors[0].score); Assert.AreEqual(1, m.events.Count(e => e.kind == EventKind.Tagged && e.actor == 0 && e.target == 1));
            Run(m, m.balance.seek.turning + 0.2f); Assert.AreEqual(Life.Active, v.life, "at once, and not after a long wait"); Put(m, 2, Open_ + Vec3.Forward * 1.4f); Assert.IsFalse(Touch(m, 1, 0), "not one's own side"); Run(m, 1.5f); Assert.IsTrue(Touch(m, 1, 2), "the caught one hunts"); Assert.AreEqual(5, m.HidersLeft);
        }

        /// <summary>In every hiding place with a door of its own: shut, no hand reaches in, whatever it says; open, one does.</summary>
        [Test] public void Nobody_is_caught_through_a_door_or_a_wall()
        {
            Match m = Round(); int n = 0, open = 0; var through = new List<string>(); var never = new List<string>(); foreach (Nook k in m.level.nooks)
            {
                if (k.device < 0 || k.kind != NookKind.Inside) continue; DeviceDef d = m.level.devices[k.device]; if (d.look == "curtain" || d.look == "sheet" || d.look == "vines") continue; DeviceNow now = m.state.devices[k.device]; n++;
                bool Try(float value) { now.Set(DeviceFlags.Broken, false); now.goal = -1; now.value = value; m.place.Follow(m.state); Actor v = m.Actors[1], a = m.Actors[0]; v.team = Team.Survivor; v.life = Life.Active; v.creature = Creature.None; Vec3 outside = k.from; outside.y = Math.Max(k.from.y, k.position.y); Vec3 near = k.position + (outside - k.position).Normalized * Math.Min(1.15f, Vec3.Distance(outside, k.position)); if (Vec3.Dot(near - d.position, d.Facing) * Vec3.Dot(k.position - d.position, d.Facing) > 0) near = outside; Put(m, 1, k.position, outside); Put(m, 0, near, k.position); bool hit = Touch(m, 0, 1, k.position + (near - k.position).Normalized * 0.12f + Vec3.Down * 0.05f); m.state.phase = MatchPhase.Hunt; m.state.clock = 200; return hit; }
                if (Try(0)) through.Add(k.name); if (Try(1)) open++; else never.Add(k.name);
            }
            TestContext.WriteLine($"{n} places, {open} open to a hand; not: {string.Join(", ", never)}"); Assert.That(n, Is.GreaterThan(15)); Assert.IsEmpty(through); Assert.That(open, Is.GreaterThan(n * 0.8f));
        }

        [Test] public void Time_runs_out_and_the_hiders_win()
        {
            Match m = Round(); Put(m, 0, Open_); Put(m, 1, Open_ + Vec3.Forward * 0.7f); Assert.IsTrue(Touch(m, 0, 1)); m.state.clock = 1; m.events.Clear(); Run(m, 1.2f); Assert.IsTrue(m.Over); Assert.AreEqual(6, m.state.finished); Assert.That(m.Actors[2].score, Is.GreaterThanOrEqualTo(100)); Assert.AreEqual(1, m.events.Count(e => e.kind == EventKind.Phase));
            Run(m, 3); foreach (Actor a in m.Actors) if (a.used && a.InPlay) Assert.AreEqual("HALL", m.level.RoomAt(a.pose.head).name, "everybody meets"); Assert.AreEqual(6, m.state.finished);
        }

        [Test] public void Everybody_is_found_and_the_seekers_win()
        {
            Match m = Round(); for (int i = 1; i < 8; i++) { Run(m, 0.5f); Put(m, 0, Open_); Put(m, i, Open_ + Vec3.Forward * 0.7f); Assert.IsTrue(Touch(m, 0, i), "P" + i); Put(m, i, Open_ + new Vec3(4, 0, 5)); } Run(m, 0.2f); Assert.IsTrue(m.Over); Assert.AreEqual(0, m.state.finished); Assert.That(m.Actors[0].score, Is.GreaterThan(7 * 50 + 60)); Assert.That(m.report.outbreak);
        }

        [Test] public void Every_kind_has_its_own_rules()
        {
            Match c = Round(SeekKind.Classic); Put(c, 0, Open_); Put(c, 1, Open_ + Vec3.Forward * 0.7f); Assert.IsTrue(Touch(c, 0, 1)); Assert.AreEqual(Life.Out, c.Actors[1].life, "classic: out"); Assert.AreEqual(1, c.state.Count(a => a.Infected));
            Match d = Round(SeekKind.Double, false); Assert.AreEqual(2, d.state.Count(a => a.Infected)); Assert.That(d.state.phaseTime, Is.LessThan(30)); Match n = Round(SeekKind.Nightmare, false); Assert.AreEqual(0, n.state.power); Assert.IsTrue(n.Nightmare);
            Match s = Round(SeekKind.Secret, false); Actor q = s.Actors[0]; Assert.IsTrue(q.Masked); Assert.IsFalse(q.Known); Assert.AreEqual(Creature.None, q.creature); Assert.AreEqual("HALL", s.level.RoomAt(q.pose.head).name, "it stands among the others"); Assert.That(s.events.Where(e => e.kind == EventKind.RoleReveal && e.value > 0.5f).All(e => e.audience == e.actor), "nobody else is told");
            Run(s, 41); Put(s, 0, Open_); Put(s, 1, Open_ + Vec3.Forward * 0.7f); s.events.Clear(); Assert.IsTrue(Touch(s, 0, 1)); Assert.IsFalse(q.Masked); Assert.AreNotEqual(Creature.None, q.creature); Assert.AreEqual(1, s.events.Count(e => e.kind == EventKind.Unmasked));
        }

        [Test] public void What_one_can_do_rests_between_and_finds_only_what_moves()
        {
            Match m = Round(); Actor s = m.Actors[0], a = m.Actors[1], b = m.Actors[2]; Put(m, 0, Open_); Put(m, 1, Open_ + new Vec3(3, 0, 2)); Put(m, 2, Open_ + new Vec3(-3, 0, 2)); for (int i = 3; i < 8; i++) Put(m, i, new Vec3(12, 0.95f, 0) + Vec3.Right * i * 0.4f); Run(m, 9);
            Pose p = a.pose; p.velocity = new Vec3(2, 0, 0); a.pose = p; m.events.Clear(); m.Apply(0, new Command { kind = CommandKind.Ability, target = 1, direction = Vec3.Forward }); var marks = m.events.Where(e => e.kind == EventKind.Mark && e.extra == 0).ToList(); Assert.AreEqual(1, marks.Count, "one moves, one keeps still"); Assert.AreEqual(0, marks[0].audience, "for the seeker alone"); Assert.AreEqual(-1, marks[0].target, "it does not say who"); Assert.That(Match.Wait(s, 1), Is.GreaterThan(10));
            m.events.Clear(); m.Apply(0, new Command { kind = CommandKind.Ability, target = 1, direction = Vec3.Forward }); Assert.AreEqual(0, m.events.Count(e => e.kind == EventKind.KnackUsed), "it has to rest");
            foreach (int k in new[] { 0, 1, 2, 3 }) { m.events.Clear(); m.Apply(2, new Command { kind = CommandKind.Ability, target = k, direction = Vec3.Forward }); Assert.AreEqual(1, m.events.Count(e => e.kind == EventKind.KnackUsed && e.actor == 2 && e.extra == 0), SeekBalance.Hider[k]); Assert.That(Match.Wait(b, k), Is.GreaterThan(5)); }
            Assert.AreEqual(Knack.Veil, b.doing); Run(m, 1); Assert.That(b.hidden, Is.InRange(0.1f, 0.7f), "a blur, and never nothing at all"); m.events.Clear(); Run(m, 5); Assert.That(m.events.Any(e => e.kind == EventKind.Lured), "the lure makes itself heard"); Assert.AreEqual(Knack.None, b.doing); m.Apply(2, new Command { kind = CommandKind.Ability, target = 9 }); m.Apply(2, new Command { kind = CommandKind.Ability, target = -1 });
        }

        [Test] public void Sealed_doors_open_and_the_lights_go_out_for_whoever_finds_the_levers()
        {
            Match m = Round(); int gate = m.level.devices.First(d => d.name == "secret_gate2").id, route = m.level.devices.First(d => d.name == "hs_route").id, lights = m.level.devices.First(d => d.name == "hs_lights").id; Assert.IsTrue(m.state.devices[gate].Has(DeviceFlags.Locked)); foreach (int i in new[] { route, lights }) { DeviceDef d = m.level.devices[i]; Put(m, 1, d.position + d.Facing * 0.5f, d.position); for (float v = 0; v <= 1.01f; v += 0.1f) { m.Apply(1, new Command { kind = CommandKind.Turn, target = i, value = v, position = d.position }); Run(m, 0.05f); } }
            Run(m, 3); Assert.IsFalse(m.state.devices[gate].Has(DeviceFlags.Locked)); Assert.That(m.state.devices[gate].value, Is.GreaterThan(0.9f)); Assert.AreEqual(0, m.state.power); Assert.AreEqual(2, m.Actors[1].tasks); Run(m, m.balance.seek.lightsOut + 1); Assert.AreEqual(0xFF, m.state.power, "and come back");
        }

        // ---- several devices

        /// <summary>Four people over a bad line. Everybody sees the same, and one round follows the other without the lobby; nobody seeks twice while others wait.</summary>
        [Test] public void Round_after_round_over_a_bad_line()
        {
            var rules = MatchRules.For(SeekKind.Infection); rules.fillWithBots = false; var p = new NetTests.Party(4, 0.07f, 0.03f, 0.06f, rules); Assert.IsTrue(p.Until(() => p.all.All(s => s.Status == SessionStatus.Online && s.Client.Lobby.Count == 4), 8)); p.Start(); var seekers = new List<int>(); var seeds = new HashSet<uint>(); for (int round = 0; round < 4; round++)
            {
                Match m = p.all[0].Host.Match; Assert.IsTrue(seeds.Add(m.state.seed), "a new round"); Assert.AreEqual(GameMode.HideSeek, m.rules.mode); p.Run(1); int s = m.Actors.First(a => a.used && a.Infected).index; seekers.Add(s); foreach (GameSession g in p.all) { Assert.AreEqual(m.state.seed, g.Client.State.seed); Assert.AreEqual(s, g.Client.State.actors.First(a => a.used && a.Infected).index); Assert.AreEqual(SeekKind.Infection, g.Client.Rules.seek); }
                m.state.phaseTime = 0.1f; p.Run(1.2f); int v = m.Actors.First(a => a.used && a.Survivor).index; int Index(int seat) => p.all.FindIndex(x => x.Client.Seat == seat); m.Warp(m.Actors[s], Open_, 0); m.Warp(m.Actors[v], Open_ + Vec3.Forward * 0.62f, 0); p.at[Index(s)] = Open_; p.at[Index(v)] = Open_ + Vec3.Forward * 0.62f; p.Run(1.5f);
                for (int i = 0; i < 12 && m.Actors[v].Survivor; i++) { p.all[Index(s)].Client.Send(new Command { kind = CommandKind.Strike, hand = 1, target = v, position = m.Actors[s].pose.right }); p.Run(0.6f); } Assert.IsFalse(m.Actors[v].Survivor, $"round {round}: caught over the line"); p.Run(0.6f); foreach (GameSession g in p.all) { Assert.AreEqual(Team.Infected, g.Client.State.actors[v].team); Assert.AreEqual(m.Actors[s].score, g.Client.State.actors[s].score); } Assert.IsTrue(p.heard.All(h => h.Any(e => e.kind == EventKind.Tagged && e.target == v)));
                m.state.clock = 0.2f; p.Run(3); foreach (GameSession g in p.all) { Assert.AreEqual(MatchPhase.Results, g.Client.State.phase); Assert.AreEqual(2, g.Client.State.finished); } foreach (var h in p.heard) h.Clear(); if (round == 3) break; foreach (GameSession g in p.all) g.Client.SetReady(true); Assert.IsTrue(p.Until(() => p.all[0].Host.Match != null && p.all[0].Host.Match != m && p.all.All(g => g.Client.State != null && g.Client.State.seed == p.all[0].Host.Match.state.seed), 6), "straight into the next");
            }
            Assert.AreEqual(4, seekers.Distinct().Count(), "everybody has had their turn: " + string.Join(",", seekers));
        }

        [Test] public void Without_anybody_who_wants_more_it_goes_back_to_the_lobby()
        {
            var p = new NetTests.Party(2, rules: MatchRules.For(SeekKind.Double)); p.Until(() => p.all.All(s => s.Status == SessionStatus.Online), 5); p.Start(); Match m = p.all[0].Host.Match; m.state.phaseTime = 0.1f; p.Run(0.5f); m.state.clock = 0.1f; p.Run(0.5f); Assert.IsTrue(m.Over); Assert.IsTrue(p.Until(() => p.all.All(s => s.Client.State == null), 25)); Assert.AreEqual(SeekKind.Double, p.all[1].Client.Lobby.rules.seek);
        }

        // ---- a whole round, as somebody with a headset has it

        string dir; [SetUp] public void Here() { dir = Path.Combine(Path.GetTempPath(), "outbreak-seek-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); } [TearDown] public void Gone() { if (Directory.Exists(dir)) Directory.Delete(dir, true); }

        [Test] public void The_lobby_offers_every_kind()
        {
            using var h = new Headset(dir); h.Run(0.3f); var wrong = new List<string>(); h.Before("term_modes"); for (int i = 0; i < 5; i++) { h.Press("term_modes", "kind"); h.Run(0.1f); } h.Press("term_modes", "kind"); h.Before("term_custom"); h.Press("term_custom", "ct1"); if (!h.g.Lobby.rules.Seek) h.g.Rules(MatchRules.For(SeekKind.Infection)); h.Run(0.2f); for (int i = 0; i < 5; i++) { h.Press("term_custom", "sk" + i); h.Run(0.2f); Assert.AreEqual((SeekKind)i, h.g.Lobby.rules.seek); Layout.Check(h.Panel("term_custom"), "seek " + i, wrong); h.Panel("wall").Fresh(); h.Frame(); Layout.Check(h.Panel("wall"), "seek " + i, wrong); h.Panel("term_modes").Fresh(); h.Frame(); Layout.Check(h.Panel("term_modes"), "seek " + i, wrong); Assert.That(h.Reads("wall"), Does.Contain(SeekBalance.Title((SeekKind)i).ToLowerInvariant())); }
            Assert.That(h.missing, Is.Empty); Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        [TestCase(SeekKind.Infection)] [TestCase(SeekKind.Secret)] public void From_the_terminal_through_two_rounds(SeekKind kind)
        {
            using var h = new Headset(dir) { dt = 1 / 30f }; h.Run(0.3f); var wrong = new List<string>(); string went = ""; h.g.Moved += l => went += l + " "; h.g.Rules(MatchRules.For(kind)); h.Run(0.2f); h.Before("term_play"); h.Press("term_play", "s3"); Assert.IsTrue(h.Until(() => h.g.InMatch, 6)); Assert.AreEqual(GameMode.HideSeek, h.g.State.mode); Assert.AreEqual(kind, h.g.Client.Rules.seek); Assert.AreEqual("sector12", h.g.State.level); int xp = 0; var pages = new HashSet<string>(); for (int round = 0; round < 2; round++)
            {
                uint seed = h.g.State.seed; h.Run(0.6f); Assert.IsTrue(h.Panel("front").shown); Layout.Check(h.Panel("front"), "seek reveal", wrong); float t = 0, busy = 0; for (; t < 420 && h.g.State.phase != MatchPhase.Results; t += h.dt)
                {
                    h.Frame(); if ((busy += h.dt) > 1.7f) { busy = 0; h.rig.rightTrigger = !h.rig.rightTrigger; h.rig.leftTrigger = h.rig.rightTrigger; h.rig.rightHigh = !h.rig.rightHigh; h.rig.rightLow = h.rig.rightHigh; if (h.g.Me.chooses && h.Has("front", "k1")) { Layout.Check(h.Panel("front"), "seek choose", wrong); pages.Add("chose"); } }
                    foreach (Panel p in h.g.screens.panels) if (p.shown && (int)(t * 30) % 45 == 0) { Layout.Check(p, "seek " + h.g.Me.life + " " + h.g.Me.team, wrong); pages.Add(p.id); } if (h.g.session.Host.Match.state.clock > 40 && t > 60) h.g.session.Host.Match.state.clock = 40;
                }
                h.rig.rightTrigger = h.rig.leftTrigger = h.rig.rightHigh = h.rig.rightLow = false; Assert.AreEqual(MatchPhase.Results, h.g.State.phase); h.Run(6); Assert.IsNotNull(h.g.gain); Assert.That(h.g.profile.xp, Is.GreaterThan(xp)); xp = h.g.profile.xp; Assert.AreEqual(round + 1, h.g.profile.career[(int)Stat.Rounds]); string said = h.Reads("front"); Assert.That(said, Does.Contain("WIN").And.Contain("XP")); Layout.Check(h.Panel("front"), "seek results", wrong); Assert.IsTrue(h.Panel("front").shown); h.Press("front", "again"); Assert.IsTrue(h.Until(() => h.g.InMatch && h.g.State.seed != seed, 4), "the next round begins"); TestContext.WriteLine($"{t:0}s {said}");
            }
            Assert.That(went.Split(' ').Count(x => x == "lobby"), Is.EqualTo(0), went); Assert.That(h.missing, Is.Empty); Assert.That(h.g.sound.Missing, Is.Empty); TestContext.WriteLine(string.Join(",", pages)); Assert.That(wrong, Is.Empty, string.Join("\n", wrong.Take(30)));
        }

        /// <summary>The screens of somebody at a desk, on both sides, and the numbers set off what they show.</summary>
        [TestCase(true)] [TestCase(false)] public void At_a_desk_the_numbers_do_it(bool seeker)
        {
            using var s = new Sitting(dir); s.g.Rules(MatchRules.For(SeekKind.Infection)); s.g.Solo(GameMode.HideSeek); Assert.IsTrue(s.Until(() => s.g.InMatch, 6)); Match m = s.g.session.Host.Match; Actor me = m.Actors[s.g.Seat]; if (seeker != me.Infected) { Actor other = m.Actors.First(a => a.used && a.Infected != me.Infected); foreach (Actor a in new[] { me, other }) { a.team = a.Infected ? Team.Survivor : Team.Infected; a.creature = a.Infected ? Creature.Stalker : Creature.None; a.chooses = false; } }
            foreach (Actor a in m.Actors) if (a != me) m.brains[a.index] = null; m.state.phaseTime = 0.1f; s.Run(9); m.Warp(me, Open_, 0); s.Run(0.5f); var used = new List<int>(); s.g.Client.Happened += e => { if (e.kind == EventKind.KnackUsed && e.actor == me.index) used.Add((int)(e.value + 0.5f)); }; float far = 0; for (int i = 1; i <= (seeker ? 3 : 4); i++) { Vec3 from = s.Eye; s.k.slot = i; s.Run(0.2f); s.k.slot = 0; s.Run(0.7f); if (i == (seeker ? 1 : 2)) far = Vec3.FlatDistance(from, s.Eye); } CollectionAssert.AreEqual(Enumerable.Range(0, seeker ? 3 : 4), used); Assert.That(far, Is.GreaterThan(1.2f), "a leap goes somewhere");
            var wrong = new List<string>(); foreach (Panel p in s.g.screens.panels) if (p.shown) { p.Fresh(); s.Frame(); Layout.Check(p, "seek desk " + seeker, wrong); } Assert.That(wrong, Is.Empty, string.Join("\n", wrong)); if (seeker) { m.Warp(me, Open_, 0); s.Run(0.5f); Assert.That(Vec3.FlatDistance(s.Eye, Open_), Is.LessThan(0.5f)); Actor v = m.Actors.First(a => a.used && a.Survivor); m.Warp(v, s.Eye + Vec3.FromYaw(s.d.rig.yaw + s.g.body.arms.yaw) * 0.9f, 0); s.Run(0.4f); s.LookAt(v.pose.head + Vec3.Down * 0.1f); for (int i = 0; i < 8 && v.Survivor; i++) { s.Tap(x => s.k.fire = x); s.Run(0.5f); } Assert.IsFalse(v.Survivor, "the left button touches"); }
        }

        // ---- the career

        [Test] public void Rounds_are_booked_and_old_files_still_open()
        {
            Match m = Round(); var t = new Tally(); void Hear() { foreach (GameEvent e in m.events) if (e.audience < 0 || e.audience == 0) t.Event(e, 0); m.events.Clear(); } Hear(); Put(m, 0, Open_); Run(m, 9); m.events.Clear(); m.Apply(0, new Command { kind = CommandKind.Ability, target = 1 }); Put(m, 1, Open_ + Vec3.Forward * 0.7f); Assert.IsTrue(Touch(m, 0, 1)); Hear(); t.Passed(130, m.level.RoomAt(Open_), true); m.state.clock = 0; Run(m, 0.1f); Hear(); t.Close(m.state, 0); var p = new Profile(); var g = p.Book(t, m.state, 0, new DateTime(2025, 3, 3)); Assert.That(g.xp, Is.GreaterThan(100)); Assert.AreEqual(1, p.career[(int)Stat.Rounds]); Assert.AreEqual(1, p.career[(int)Stat.Catches]); Assert.AreEqual(1, p.career[(int)Stat.ByPulse]); Assert.AreEqual(0, p.career[(int)Stat.SeekerWins]); Assert.AreEqual("THE CONCOURSE", p.Favourite);
            Profile q = new Profile(); Assert.IsTrue(SaveFile.Open(SaveFile.Seal(p.Io), q.Io)); Assert.AreEqual("THE CONCOURSE", q.Favourite); Assert.AreEqual(1, q.career[(int)Stat.ByPulse]);
            // a file from before: fewer things were counted, and no places
            p.places.Clear(); p.name = "OLD"; Wire w = Wire.Writer(); p.Io(w); byte[] now = w.ToArray(), old = now.Take(now.Length - 1).ToArray(); old[0] = 1; var r = new Profile(); Wire read = Wire.Reader(old); r.Io(read); Assert.IsFalse(read.Bad); Assert.AreEqual("OLD", r.name); Assert.AreEqual(p.xp, r.xp); Assert.AreEqual("", r.Favourite);
        }

        [Test] public void Gestures_keep_the_body_whole()
        {
            for (int k = 0; k < Cosmetics.Of(LookSlot.Victory).Count; k++) for (float t = 0; t < 6; t += 0.05f) { Pose p = Pose.At(new Vec3(1, 1, 2), 0.7f); Cast.Glad(ref p, k, t); Assert.IsTrue(p.IsFinite); Assert.That(Vec3.Distance(p.head, new Vec3(1, 1, 2)), Is.LessThan(0.4f)); Assert.That(Vec3.Distance(p.head, p.left), Is.LessThan(0.75f)); Assert.That(Vec3.Distance(p.head, p.right), Is.LessThan(0.75f)); }
        }
    }
}
