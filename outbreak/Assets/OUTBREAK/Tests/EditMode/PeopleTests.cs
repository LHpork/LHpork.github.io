using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
/// <summary>People who live through something with the player: what they notice, what they say, what they tell each other, and what they decide.</summary>
public class PeopleTests
{
    const ushort You = Chronicle.You, Mara = Chronicle.Mara, Ines = Chronicle.Ines, Tomas = Chronicle.Tomas, Anna = Chronicle.Anna, Nobody = Chronicle.Nobody;
    static Match Start(SoloPlan plan) { MatchRules rules = MatchRules.For(plan.mode); rules.level = plan.level; rules.botSkill = 1; var m = new Match(rules, null, plan.seed); plan.Attach(m); Actor a = m.Join(0, "YOU", true); a.connected = true; m.Begin(Array.Empty<int>()); m.brains[0] = null; m.Step(1 / 30f); return m; }
    static SoloSave Career(params ushort[] safe) { var s = new SoloSave(); s.book.clock = 5000; foreach (ushort id in safe.Length > 0 ? safe : new[] { Mara, Ines, Tomas, Anna }) { Soul p = s.book.Person(id); p.fate = Fate.Refuge; p.seen = 5000; p.mind.Live(id == Mara ? Deed.Freed : Deed.Rescued, 4000, You, id, Places.Of("quarters", 9), 95, 80); } return s; }
    static Match Home(SoloSave s, uint seed = 3) { Match m = Start(new SoloPlan { mode = GameMode.Refuge, level = "quarters", save = s, seed = seed }); m.solo.director.cast.Clear(); return m; }
    static readonly List<string> heard = new List<string>();
    static void Run(Match m, float seconds, Action each = null, Func<bool> until = null) { for (float t = 0; t < seconds && (until == null || !until()); t += 1 / 30f) { m.solo.me.health = Math.Max(60, m.solo.me.health); m.solo.me.infection = 0; m.Step(1 / 30f); each?.Invoke(); while (m.solo.speeches.Count > 0) { Speech s = m.solo.speeches.Dequeue(); heard.Add(s.who + ": " + s.text); } m.solo.cues.Clear(); m.solo.news.Clear(); m.events.Clear(); } }
    static void Put(Match m, Vec3 head, float yaw = 0) { Actor a = m.solo.me; a.pose = Pose.At(head, yaw); a.history.Clear(); }
    static void Before(Match m, Companion c) { Vec3 d = (new Vec3(15.6f, 0.9f, 29.5f) - c.Body.pose.head).Flat; d = d.Length < 0.1f ? Vec3.Forward : d.Normalized; Put(m, c.Body.pose.head + d * 1.2f, (float)Math.Atan2(-d.x, -d.z)); }
    [SetUp] public void Fresh() => heard.Clear();

    [Test] public void Every_Line_Exists_And_Every_Moment_Has_An_Answer()
    {
        foreach (Remark r in Remark.All) if (r.line != null) { (string who, string text) = Script.Line(r.line); Assert.AreEqual(Chronicle.IdName(r.who), who, r.line); Assert.IsNotEmpty(text); } foreach (Exchange x in Exchange.All) foreach ((ushort who, string line) in x.lines) Assert.AreEqual(Chronicle.IdName(who), Script.Line(line).who, line);
        for (uint seed = 1; seed < 40; seed++) { var s = new Soul { id = 20, name = "X" }; s.mind.temper = Temper.Born(seed); var mood = new Mood { who = s, now = 100 }; foreach (Moment on in new[] { Moment.Talk, Moment.Advice, Moment.Yes, Moment.No, Moment.Promise, Moment.Gift, Moment.Heal, Moment.Down, Moment.Hold }) Assert.IsNotNull(Remark.Choose(mood, on, true), seed + " " + on); }
    }
    [Test] public void The_Refuge_Is_Lived_In()
    {
        Match m = Home(Career()); Assert.AreEqual(4, m.solo.people.Count); var places = new Dictionary<ushort, HashSet<int>>(); Put(m, new Vec3(13.2f, 0.9f, 29), 1.5f); float outside = 0; Run(m, 180, () => { foreach (Companion c in m.solo.people) { Vec3 p = c.Body.pose.head; if (!places.TryGetValue(c.soul.id, out var h)) places[c.soul.id] = h = new HashSet<int>(); h.Add((int)Math.Round(p.x) * 100 + (int)Math.Round(p.z)); if (p.x < 12.4f || p.x > 19 || p.z < 26.4f || p.z > 33) outside++; } });
        Assert.AreEqual(0, outside, "nobody walks out of the laundry"); foreach (var p in places) Assert.That(p.Value.Count, Is.GreaterThan(3), Chronicle.IdName(p.Key) + " does not stand still for three minutes"); Assert.AreEqual(0, m.solo.Hunters.Count()); Assert.That(heard.Count, Is.InRange(5, 40), "they talk, and not all the time: " + string.Join(" / ", heard)); Assert.AreEqual(heard.Count, heard.Distinct().Count(), "nobody repeats themself: " + string.Join(" / ", heard)); TestContext.WriteLine(string.Join("\n", heard));
    }
    [Test] public void A_Promise_That_Is_Kept_And_One_That_Is_Not()
    {
        SoloSave s = Career(Mara); Match m = Home(s); Companion c = m.solo.Of(Mara); Before(m, c); m.solo.Promise(c); Run(m, 5); m.solo.Leave(); float trust = s.book.Find(Mara).mind.With(You)[Tie.Trust]; s.book.Pass(600); heard.Clear(); m = Home(s, 4); Before(m, m.solo.Of(Mara)); Run(m, 8); Assert.That(heard, Has.Member("MARA: " + Script.Line("m_kept").text)); Assert.IsTrue(s.book.Find(Mara).mind.Remembers(Deed.KeptPromise)); Assert.That(s.book.Find(Mara).mind.With(You)[Tie.Trust], Is.GreaterThan(trust));
        trust = s.book.Find(Mara).mind.With(You)[Tie.Trust]; c = m.solo.Of(Mara); m.solo.Promise(c); Run(m, 5); m.solo.Leave(); s.book.Pass(20000); heard.Clear(); m = Home(s, 5); Before(m, m.solo.Of(Mara)); Run(m, 8); Assert.That(heard, Has.Member("MARA: " + Script.Line("m_late").text)); Assert.That(s.book.Find(Mara).mind.With(You)[Tie.Trust], Is.LessThan(trust));
    }
    [Test] public void Nobody_Knows_What_They_Have_Not_Seen_Until_Somebody_Tells_Them()
    {
        SoloSave s = Career(Mara, Tomas); Match m = Home(s); Companion a = m.solo.Of(Mara), b = m.solo.Of(Tomas); a.soul.mind.Live(Deed.Slipped, s.book.Now, You, Nobody, Places.Of("site09", 4), 70, 30); var before = new Mood { who = b.soul, now = s.book.Now }; Assert.IsFalse(before.Heard(Deed.Slipped)); Remark first = Remark.Choose(new Mood { who = a.soul, now = s.book.Now }, Moment.Talk); Assert.AreEqual("m_away", first.line, "she was there"); Episode told = null; for (int i = 0; i < 6 && !before.Heard(Deed.Slipped); i++) told = m.solo.Pass_(a, b); Assert.IsTrue(before.Heard(Deed.Slipped)); Assert.IsFalse(before.Saw(Deed.Slipped), "he was not there, and knows that he only heard of it"); Episode e = b.soul.mind.episodes.First(x => x.what == Deed.Slipped); Assert.AreEqual(Mara, e.teller); Assert.That(e.weight, Is.LessThan(70));
    }
    [Test] public void Who_Trusts_You_Comes_Along_And_Who_Has_Heard_About_The_Last_One_Does_Not()
    {
        SoloSave s = Career(Mara, Ines, Anna); Soul mara = s.book.Find(Mara), ines = s.book.Find(Ines); Assert.That(Solo.Would(s.book.Find(Anna), out string why), Is.LessThan(0)); StringAssert.Contains("child", why); Assert.That(Solo.Would(ines, out why), Is.LessThan(0)); StringAssert.Contains("afraid", why);
        foreach (Soul p in new[] { mara, ines }) { p.mind.Feel(You, Tie.Trust, 0.5f); p.mind.Feel(You, Tie.Gratitude, 0.5f); } Assert.That(Solo.Would(mara, out _), Is.GreaterThan(0)); ines.mind.Feel(You, Tie.Loyalty, 0.2f); Assert.That(Solo.Would(ines, out _), Is.GreaterThan(0), "fear is not the last word");
        ines.mind.Told(new Episode { what = Deed.LeftBehind, who = You, whom = 21, weight = 90, when = s.book.Now }, Nobody, s.book.Now); mara.mind.Live(Deed.LeftBehind, s.book.Now, You, 21, 0, 90, -80); mara.mind.Feel(You, Tie.Trust, -0.2f); Assert.That(Solo.Would(ines, out why), Is.LessThan(0)); Assert.That(Solo.Would(mara, out why), Is.LessThan(0)); StringAssert.Contains("somebody", why);
        Match m = Home(s); Companion c = m.solo.Of(Mara); Assert.IsFalse(m.solo.Invite(c)); Assert.AreEqual(Fate.Refuge, mara.fate); Run(m, 1); Assert.That(heard, Has.Member("MARA: " + Script.Line("m_nodeal").text));
    }
    static Contract Quarters() { var c = new Contract { route = Route.Containment, depth = 1, seed = 1 }; while (c.Where.level != "quarters") c.seed++; return c; }
    static Match With(SoloSave s, ushort who, float trust = 0.9f) { Soul p = s.book.Find(who); p.fate = Fate.Along; p.mind.With(You).Set(Tie.Trust, trust); Contract c = Quarters(); s.contract = c; Match m = Start(new SoloPlan { mode = GameMode.Expedition, contract = c, seed = c.seed, level = "quarters", save = s }); m.solo.director.cast.Clear(); m.solo.director.pressure = 0; m.solo.director.ambient = false; return m; }

    [Test] public void Whoever_Comes_Along_Lives_Through_It_And_Says_So()
    {
        SoloSave s = Career(Mara); Match m = With(s, Mara); Companion c = m.solo.Of(Mara); Assert.IsNotNull(c); Assert.IsTrue(c.exposed); Vec3 at = new Vec3(0.3f, 0.9f, 14); Put(m, at); m.Warp(c.Body, new Vec3(0.3f, 0.9f, 12.4f), 0); c.Placed(new Vec3(0.3f, 0.9f, 12.4f), 0); Run(m, 1);
        Actor beast = m.solo.Release(Creature.Stalker, new Vec3(0.3f, 0, 19), 3.14f, true); Run(m, 2); Assert.IsTrue(c.soul.mind.Remembers(Deed.SawBeast, m.solo.SoulOf(beast).id), "saw which one it was"); ushort id = m.solo.SoulOf(beast).id; m.solo.me.life = Life.Active; m.Say(EventKind.Died, beast.index, m.solo.me.index, beast.pose.head); Run(m, 0.2f); Assert.IsTrue(c.soul.mind.episodes.Exists(e => e.what == Deed.SawKill && e.who == You && e.whom == id)); m.solo.Remove(beast);
        m.Say(EventKind.Downed, 0, -1, m.solo.me.pose.head); Run(m, 0.2f); Assert.That(heard, Has.Member("MARA: " + Script.Line("m_getup").text)); Assert.IsTrue(c.soul.mind.Remembers(Deed.SawFall));
        m.solo.Send(c, true); Run(m, 1); Assert.AreEqual(Companion.Aim.Stay, c.Now); Put(m, new Vec3(0.3f, 0.9f, 40)); Run(m, 20); Assert.AreEqual(Companion.Aim.Stay, c.Now, "waits"); Assert.That(Vec3.Distance(c.Body.pose.head, new Vec3(0.3f, 0.9f, 12.4f)), Is.LessThan(4)); m.solo.Send(c, false); Run(m, 25, null, () => Vec3.Distance(c.Body.pose.head, m.solo.me.pose.head) < 4); Assert.That(Vec3.Distance(c.Body.pose.head, m.solo.me.pose.head), Is.LessThan(4), "and comes");
    }
    [Test] public void A_Friend_Draws_It_Away_And_A_Frightened_Stranger_Does_Not()
    {
        foreach (ushort who in new[] { Mara, Ines })
        {
            SoloSave s = Career(who); Match m = With(s, who, who == Mara ? 0.8f : 0.3f); Companion c = m.solo.Of(who); c.soul.mind.With(You).Set(Tie.Loyalty, who == Mara ? 0.7f : 0.1f); m.solo.me.health = 30; c.soul.mind.now.Hold(Deed.SawBeast, 1000, c.Body.pose.head + new Vec3(0, 0, 9), m.time, 12); float noise = 0; m.noises.Clear(); for (int i = 0; i < 700; i++) { m.time += 0; m.Step(1 / 30f); m.solo.me.health = 30; c.soul.mind.now.Hold(Deed.SawBeast, 1000, c.Body.pose.head + new Vec3(0, 0, 9), m.time, 12); c.Brave(true); foreach (Noise n in m.noises) if (n.actor == c.Body.index) noise = Math.Max(noise, n.radius); } if (who == Mara) Assert.That(noise, Is.GreaterThan(20)); else Assert.That(noise, Is.LessThan(20)); Assert.IsTrue(c.Reasons.Any(r => r.text.Contains(who == Mara ? "draws it away" : "does not dare")), string.Join(", ", c.Reasons.Select(r => r.text)));
        }
    }
    [Test] public void Whoever_Is_Left_Behind_Is_Missed()
    {
        SoloSave s = Career(Mara, Tomas); Match m = With(s, Mara); Companion c = m.solo.Of(Mara); c.Body.life = Life.Downed; var x = (Expedition)m.solo; typeof(Solo).GetMethod("End", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(x, new object[] { Outcome.Won, "" }); Assert.AreEqual(Fate.Lost, s.book.Find(Mara).fate); Soul t = s.book.Find(Tomas); Assert.IsTrue(t.mind.episodes.Exists(e => e.what == Deed.LeftBehind && e.told)); Match h = Home(s, 9); Assert.IsNull(h.solo.Of(Mara), "does not simply stand there again"); Assert.IsNotNull(h.solo.Of(Tomas));
    }
    [Test] public void A_Stranger_Who_Is_Found_Has_A_Name_And_A_Past()
    {
        SoloSave s = new SoloSave(); s.book.clock = 100; var c = new Contract { route = Route.Containment, depth = 1, seed = 1 }; while (Array.IndexOf(c.Tasks, Assignment.Rescue) != 0 && c.seed < 4000) c.seed++; Assert.That(c.seed, Is.LessThan(4000)); Match m = Start(new SoloPlan { mode = GameMode.Expedition, contract = c, seed = c.seed, level = c.Where.level, save = s }); m.solo.director.cast.Clear(); m.solo.director.pressure = 0; Companion p = m.solo.people.Single(); Assert.IsNull(p.soul); Vec3 at = p.Body.pose.head; int n = m.place.nav.Nearest(at + new Vec3(0.8f, 0, 0), 2, 1, 2); Put(m, m.place.nav.nodes[n].position + Vec3.Up * 0.9f); Run(m, 2); Assert.IsNotNull(p.soul, "is somebody now"); Soul who = p.soul; Assert.IsTrue(who.mind.Remembers(Deed.Rescued)); Assert.That(who.id, Is.InRange(Chronicle.FirstStranger, Chronicle.FirstBeast)); m.solo.Ask(p); Run(m, 1); Assert.That(heard.Count, Is.GreaterThanOrEqualTo(2));
        typeof(Solo).GetMethod("End", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(m.solo, new object[] { Outcome.Won, "" }); Wire w = Wire.Writer(64); s.Io(w); var again = new SoloSave(); Wire r = Wire.Reader(w.ToArray()); again.Io(r); Assert.IsFalse(r.Bad); again.contract = null; Assert.IsTrue(Refuge.Lives(again)); Match h = Home(again); Companion q = h.solo.Of(who.id); Assert.IsNotNull(q, "lives in the laundry now"); Assert.AreEqual(who.name, q.Body.name); Assert.IsTrue(q.soul.mind.Remembers(Deed.Rescued)); heard.Clear(); Before(h, q); Run(h, 6); Assert.That(heard, Has.Member(who.name + ": You came. I had already said goodbye to everybody in my head."));
    }
    [Test] public void A_Gift_Is_Remembered_By_Whoever_Gets_It_And_Whoever_Sees_It()
    {
        SoloSave s = Career(Ines); Match m = Home(s); Companion c = m.solo.Of(Ines); Before(m, c); float was = c.soul.mind.With(You)[Tie.Gratitude]; Assert.IsFalse(m.solo.Offer(c, 1), "an empty hand"); Assert.IsTrue(m.solo.Give(1, ItemKind.Medkit, 1)); Assert.IsTrue(m.solo.Offer(c, 1)); Assert.That(m.solo.me.Item(1), Is.LessThan(0)); Assert.That(c.soul.mind.With(You)[Tie.Gratitude], Is.GreaterThan(was)); Assert.IsTrue(c.soul.mind.Remembers(Deed.Gave)); Assert.IsTrue(m.solo.Give(1, ItemKind.Axe, 50)); Assert.IsFalse(m.solo.Offer(c, 1), "weapons stay with whoever needs them");
        var f = (Refuge)m.solo; m.solo.me.infection = 0.5f; f.Help_(c); Assert.AreEqual(0, m.solo.me.infection); Assert.IsFalse(f.May(c), "once a visit");
    }
}
}
