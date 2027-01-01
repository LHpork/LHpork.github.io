using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
/// <summary>A headset without a display: somebody who looks at the screens of the game and presses what is on them.</summary>
public sealed class Headset : IDisposable
{
    public readonly Game g; public RigInput rig; public float dt = 1 / 60f; public Func<bool> with; public readonly HashSet<string> missing = new HashSet<string>(); public Vec3[] hand = { new Vec3(-0.25f, -0.3f, 0.3f), new Vec3(0.25f, -0.3f, 0.3f) }; static readonly Vec3 Head = new Vec3(0, 1.6f, 0);
    static readonly Dictionary<Creature, Bone[]> bones = new Dictionary<Creature, Bone[]>(); static readonly string[] Names = { "subject", "stalker", "howler", "brute", "spore", "warden", "origin", "horse", "stag", "wolf", "shade", "phoenix", "raven" };
    public static Bone[] Bones(Creature c) { lock (bones) { if (!bones.TryGetValue(c, out Bone[] b)) bones[c] = b = FigureFile.Read(File.ReadAllBytes(Path.Combine(Baked.Resources, "Bodies", Names[(int)c] + ".bytes"))).bones; return b; } }
    public static GameFiles Files(string folder = "") => new GameFiles { folder = folder, letters = Letters.Parse(File.ReadAllText(Path.Combine(Baked.Resources, "Look", "letters.txt"))), bank = SoundBank.Parse(File.ReadAllText(Path.Combine(Baked.Resources, "Sound", "bank.txt"))), bones = Bones };
    public Headset(string folder = "", Balance balance = null, IOnline online = null) { g = new Game(Files(folder), balance, online); foreach (Panel p in g.screens.panels) p.ui.log = new List<Ui.Mark>(); rig.body.head = Head; rig.body.headRot = rig.body.leftRot = rig.body.rightRot = Quat.Identity; Frame(); }
    public void Frame()
    {
        rig.body.left = Head + rig.body.headRot * hand[0]; rig.body.right = Head + rig.body.headRot * hand[1]; g.Update(dt, rig); foreach (Panel p in g.screens.panels) { if (p.ui.log == null) p.ui.log = new List<Ui.Mark>(); foreach (string m in p.ui.Missing) missing.Add(m); }
        Assert.IsTrue(g.body.pose.IsFinite, "the body is somewhere"); foreach (Buzz b in g.body.buzzes) Assert.That(b.strength, Is.InRange(0, 1));
    }
    public void Run(float s) { for (float t = 0; t < s - 1e-4f; t += dt) Frame(); }
    public bool Until(Func<bool> f, float most) { for (float t = 0; t < most; t += dt) { if (f()) return true; Frame(); } return f(); }
    public Panel Panel(string id) { Panel p = g.screens.Find(id); Assert.IsNotNull(p, "there is no panel " + id); return p; }
    public bool Has(string panel, string id, char kind = 'b') { Panel p = g.screens.Find(panel); if (p == null) return false; p.Fresh(); Frame(); return p.shown && p.ui.log != null && p.ui.log.Any(m => m.kind == kind && m.id == id); }
    public string Reads(string panel) { Panel p = Panel(panel); p.Fresh(); Frame(); return string.Join(" | ", p.ui.log.Where(m => m.kind == 't').Select(m => m.id)); }
    /// <summary>Stands before a machine and looks at it.</summary>
    public void Before(string panel, float away = 1.1f) { Panel p = Panel(panel); Vec3 f = p.Facing; g.body.Put(p.at + f * away + Vec3.Up * 0.05f, (float)Math.Atan2(-f.x, -f.z)); Until(() => g.body.arms.Grounded, 2); Run(0.2f); }
    Quat Aim(int h, Vec3 at) { Vec3 from = g.body.arms.hands[h].target, d = Quat.FromYaw(-g.body.arms.yaw) * (at - from); return Quat.Look(d.Normalized, Vec3.Up); }
    void Turned(int h, Quat q) { if (h == 0) rig.body.leftRot = q; else rig.body.rightRot = q; } void Pull(int h, bool on) { if (h == 0) rig.leftTrigger = on; else rig.rightTrigger = on; }
    /// <summary>Points at a button with a ray and pulls the trigger.</summary>
    public void Press(string panel, string id, int h = 1, float part = 0.5f)
    {
        Panel p = Panel(panel); Assert.IsTrue(Has(panel, id), $"{panel} has no button {id} just now. It has {string.Join(", ", p.ui.log.Where(m => m.kind != 't').Select(m => m.kind + ":" + m.id))}. It reads {Reads(panel)}"); Ui.Mark b = p.ui.log.First(m => m.id == id && m.kind == 'b'); Vec3 At() => p.at + p.turn * new Vec3((b.x + b.w * part - p.width / 2) * p.ui.unit, (p.height / 2 - b.y - b.h / 2) * p.ui.unit, 0);
        for (int i = 0; i < 8; i++) { Turned(h, Aim(h, At() - (g.body.pose.HandRot(h).Forward * 0))); Frame(); } Assert.IsTrue(g.screens.Holds(h), $"the ray meets {panel} ({p.at} from {g.body.arms.hands[h].target})"); Assert.IsTrue(g.body.atScreen[h], "the trigger belongs to the screen"); Pull(h, true); Frame(); Pointer pt = p.ui.pointers[h]; Assert.IsTrue(pt.on && pt.x > b.x && pt.x < b.x + b.w && pt.y > b.y && pt.y < b.y + b.h, $"the ray is at {pt.x:0},{pt.y:0} of {panel} and not on {id} at {b.x:0},{b.y:0} {b.w:0}x{b.h:0}; down {pt.down} held {pt.held}"); Frame(); Pull(h, false); Frame(); Turned(h, Quat.Identity); Frame();
    }
    /// <summary>Lifts the band on the left wrist before the eyes, or lets the arm hang again.</summary>
    public void Wrist(bool up) { if (up) { rest = hand[0]; other = hand[1]; hand[1] = new Vec3(0.2f, -0.12f, 0.2f); hand[0] = new Vec3(-0.06f, -0.22f, 0.36f); rig.body.leftRot = Quat.Look(new Vec3(0.9f, 0, 0.1f).Normalized, new Vec3(0.06f, 0.22f, -0.36f).Normalized); } else { hand[0] = rest; hand[1] = other; rig.body.leftRot = Quat.Identity; } Run(0.4f); } Vec3 rest, other;
    public void Dispose() => g.Dispose();
}

/// <summary>The whole game without a headset: from the first start to the results, and with others.</summary>
public class GameTests
{
    string dir; [SetUp] public void Here() { dir = Path.Combine(Path.GetTempPath(), "outbreak-game-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); } [TearDown] public void Gone() { if (Directory.Exists(dir)) Directory.Delete(dir, true); }

    [Test] public void The_First_Start_Makes_Somebody_And_Remembers_Them()
    {
        string name, code; long token; using (var h = new Headset(dir)) { Assert.That(h.g.profile.name, Does.StartWith("SUBJECT ")); name = h.g.profile.name; token = h.g.profile.token; Assert.That(token, Is.Not.EqualTo(0)); h.Run(0.5f); Assert.AreEqual(1, h.g.Lobby.Count); code = h.g.Lobby.code; Assert.AreEqual(6, code.Length); Assert.IsTrue(h.g.IsHost); Assert.That(h.Reads("wall"), Does.Contain(code).And.Contain(name)); h.g.settings.master = 0.4f; h.g.Changed(); h.Run(2); }
        using (var h = new Headset(dir)) { Assert.AreEqual(name, h.g.profile.name); Assert.AreEqual(token, h.g.profile.token); Assert.AreEqual(0.4f, h.g.settings.master, 0.001f); h.Run(0.2f); Assert.AreNotEqual(code, h.g.Lobby.code, "a lobby is new every time"); }
        byte[] b = File.ReadAllBytes(Path.Combine(dir, "profile.sav")); b[b.Length / 2] ^= 0x55; File.WriteAllBytes(Path.Combine(dir, "profile.sav"), b); using (var h = new Headset(dir)) Assert.AreEqual(name, h.g.profile.name, "a damaged file does not lose anybody");
    }

    /// <summary>Every page of every machine is drawn, with nothing that sticks out and no buttons on top of each other.</summary>
    [Test] public void Every_Screen_Has_Its_Things_In_Place()
    {
        using var h = new Headset(dir); h.Run(0.3f); var wrong = new List<string>(); int looked = 0; void Look(string panel, string page) { Panel p = h.Panel(panel); p.Fresh(); h.Frame(); looked++; Layout.Check(p, page, wrong); }
        foreach (string t in new[] { "wall", "term_play", "term_modes", "term_training", "term_friends", "term_records", "term_credits", "term_board", "term_cosmetics", "term_custom", "term_settings" }) Look(t, "first");
        h.Before("term_settings"); for (int i = 0; i < 6; i++) { if (i > 0) h.Press("term_settings", "st" + i); Look("term_settings", "tab " + i); } h.Before("term_custom"); for (int i = 0; i < 3; i++) { if (i > 0) h.Press("term_custom", "ct" + i); Look("term_custom", "tab " + i); } h.Before("term_records"); for (int i = 0; i < 5; i++) { if (i > 0) h.Press("term_records", "rt" + i); Look("term_records", "tab " + i); }
        h.Before("term_cosmetics"); for (int i = 0; i < Cosmetics.Slots; i++) { if (i > 0) h.Press("term_cosmetics", "sl" + i); Look("term_cosmetics", "slot " + i); } h.Press("term_cosmetics", "name"); Look("term_cosmetics", "name"); h.rig.menu = true; h.Frame(); h.rig.menu = false; h.Run(0.3f); Look("front", "menu"); h.Press("front", "mt1"); for (int i = 0; i < 6; i++) { if (i > 0) h.Press("front", "st" + i); Look("front", "menu settings " + i); } h.Press("front", "mt2"); Look("front", "menu players"); h.Press("front", "mx"); h.Run(0.2f); Assert.IsFalse(h.Panel("front").shown);
        Assert.That(h.missing, Is.Empty, "signs that are not in the picture"); Assert.That(wrong, Is.Empty, string.Join("\n", wrong)); TestContext.WriteLine(looked + " pages");
    }

    [Test] public void Settings_And_Clothes_Are_Changed_By_Hand_And_Kept()
    {
        using (var h = new Headset(dir)) { h.Before("term_settings"); h.Press("term_settings", "turn1"); Assert.AreEqual(TurnMode.Smooth, h.g.settings.turn); h.Press("term_settings", "vig", 0, 0.9f); Assert.That(h.g.settings.vignette, Is.GreaterThan(0.8f)); h.Press("term_settings", "fl"); Assert.IsTrue(h.g.settings.reducedFlashes); h.Before("term_cosmetics"); h.g.profile.tokens = 5000; h.Press("term_cosmetics", "sl3"); int before = h.g.profile.tokens; Cosmetic buy = Cosmetics.Of(LookSlot.Pattern).First(c => !h.g.profile.Has(c) && c.price > 0); h.Press("term_cosmetics", "c" + buy.id); Assert.AreEqual(before - buy.price, h.g.profile.tokens); Assert.AreEqual(buy.index, h.g.profile.outfit[LookSlot.Pattern]); h.Run(0.3f); Assert.AreEqual(h.g.profile.outfit.Look, h.g.Mine.look, "others see it"); h.Press("term_cosmetics", "name"); foreach (string k in new[] { "nk<", "nk<", "nk<", "nk<", "nk<", "nk<", "nk<", "nk<", "nk<", "nk<", "nk<", "nkR", "nkO", "nkB" }) if (h.Has("term_cosmetics", k)) h.Press("term_cosmetics", k); h.Press("term_cosmetics", "nok"); h.Run(0.3f); Assert.AreEqual("ROB", h.g.Mine.name); h.Run(2); }
        using (var h = new Headset(dir)) { Assert.AreEqual("ROB", h.g.profile.name); Assert.AreEqual(TurnMode.Smooth, h.g.settings.turn); Assert.IsTrue(h.g.settings.reducedFlashes); }
    }

    /// <summary>Alone against bots, from the terminal to the results and back to the lobby.</summary>
    [TestCase(0)] [TestCase(1)] [TestCase(2)] public void A_Match_From_The_Terminal_To_The_Results(int mode)
    {
        using var h = new Headset(dir) { dt = 1 / 30f }; h.Run(0.3f); var wrong = new List<string>(); string went = null; h.g.Moved += l => went = l; h.Before("term_play"); h.Press("term_play", "s" + mode); Assert.IsTrue(h.Until(() => h.g.InMatch, 6), "it begins"); Assert.AreEqual(LobbyState.Votable[mode], h.g.State.mode); Assert.AreEqual("site09", went); h.Run(0.6f); Assert.AreEqual(0, h.g.Dark, 0.4f, "one can see"); Assert.AreEqual(0, Vec3.Distance(h.g.Me.pose.head, h.g.State.actors[h.g.Seat].pose.head), 0.1f); Assert.IsTrue(h.Panel("front").shown, "it says who one is"); Layout.Check(h.Panel("front"), "reveal", wrong);
        int most = 0; float t = 0; var pages = new HashSet<string>(); for (; t < 700 && h.g.State.phase != MatchPhase.Results; t += h.dt) { if (h.g.Me.chooses && h.Has("front", "k2")) { h.Run(0.4f); if (!h.g.Me.chooses || !h.Has("front", "k2")) continue; h.Press("front", "k2"); pages.Add("chose"); Assert.AreEqual(Creature.Howler, h.g.Me.creature); } h.Frame(); foreach (Panel p in h.g.screens.panels) if (p.shown && (int)(t * 30) % 45 == 0) { Layout.Check(p, h.g.Me.life + " " + h.g.Me.team, wrong); pages.Add(p.id); } most = Math.Max(most, h.g.particles.Count); if (h.g.Me.InPlay && !h.g.Me.Infected && (int)(t * 30) % 300 == 299) h.g.session.Host.Match.Warp(h.g.Me, h.g.State.actors.First(a => a.used && a.InPlay).pose.head, t); }
        Assert.AreEqual(MatchPhase.Results, h.g.State.phase, "it ends"); h.Run(6); Assert.IsNotNull(h.g.gain, "it is booked"); Assert.That(h.g.profile.xp, Is.GreaterThan(0)); Assert.AreEqual(1, h.g.profile.career[(int)Stat.Matches]); string said = h.Reads("front"); Assert.That(said, Does.Contain("XP").And.Contain(h.g.profile.name)); Layout.Check(h.Panel("front"), "results", wrong); int xp = h.g.profile.xp; h.Press("front", "rdy"); Assert.IsTrue(h.Until(() => !h.g.InMatch, 3), "back to the lobby"); Assert.AreEqual("lobby", went); h.Run(0.3f); Assert.AreEqual(xp, h.g.profile.xp, "booked once"); string[] kept = File.ReadAllLines(Path.Combine(dir, "matches.tsv")); Assert.AreEqual(2, kept.Length, "one line for the match"); Assert.AreEqual(kept[0].Split('\t').Length, kept[1].Split('\t').Length); Assert.That(kept[1], Does.Not.Contain(h.g.profile.name)); TestContext.WriteLine(kept[1]); Assert.IsFalse(h.Panel("front").shown); TestContext.WriteLine($"{t:0}s {string.Join(",", pages)} particles {most}: {said}"); Assert.That(h.missing, Is.Empty); Assert.That(h.g.sound.Missing, Is.Empty); Assert.That(wrong, Is.Empty, string.Join("\n", wrong.Take(30)));
    }

    /// <summary>One person among bots is the first infected now and then, not every time, and never waits longer than the board says.</summary>
    /// <summary>In a browser the facility has to be fetched first. Until it is there one stands in the light, and is told so.</summary>
    [Test] public void Nothing_Begins_Before_The_Place_Has_Arrived()
    {
        using var h = new Headset(dir) { dt = 1 / 30f }; h.Run(0.3f); var wrong = new List<string>(); h.g.fetched["site09"] = 0.43f; h.g.fetched["training"] = 0.2f; h.Before("term_play"); h.Press("term_play", "s0"); h.Run(8); Assert.IsFalse(h.g.InMatch); Assert.IsTrue(h.g.Coming); Assert.AreEqual(LobbyPhase.Gathering, h.g.Lobby.phase); Assert.AreEqual(0, h.g.Dark, 0.01f, "one can see"); Assert.That(h.Reads("term_play"), Does.Contain("43 %")); Assert.That(h.Reads("wall"), Does.Contain("43 %")); Layout.Check(h.Panel("term_play"), "coming", wrong); Layout.Check(h.Panel("wall"), "coming", wrong);
        h.Press("term_play", "stop"); h.g.fetched["site09"] = 1; h.Run(5); Assert.IsFalse(h.g.InMatch, "it was called off"); h.g.fetched["site09"] = 0.9f; h.Press("term_play", "s0"); h.Run(1); h.g.fetched["site09"] = 1; Assert.IsTrue(h.Until(() => h.g.InMatch, 6), "it begins by itself"); Assert.AreEqual("site09", h.g.State.level); h.g.Leave(); h.Run(0.5f);
        h.g.fetched["site09"] = 0.5f; h.g.ToggleReady(); h.Run(8); Assert.IsFalse(h.g.InMatch); Assert.IsFalse(h.g.Mine.ready); h.g.fetched["site09"] = 1; h.Run(0.3f); Assert.IsTrue(h.g.Mine.ready, "the red button counts once it is there"); h.g.ToggleReady(); h.Run(0.3f); Assert.IsFalse(h.g.Mine.ready);
        h.Before("term_training"); h.Press("term_training", "go"); h.Run(1); Assert.That(h.Reads("term_training"), Does.Contain("20 %")); Layout.Check(h.Panel("term_training"), "coming", wrong); h.g.fetched["training"] = 1; Assert.IsTrue(h.Until(() => h.g.InMatch, 6)); Assert.AreEqual("training", h.g.State.level);
        // Whoever comes into a match that already runs may have to wait in the dark, but not without a word.
        h.g.Leave(); h.g.loading = true; h.g.fetched["lobby"] = 0.3f; h.Run(0.2f); Assert.IsFalse(h.Panel("front").shown, "not for a moment only"); h.Run(0.6f); Assert.AreEqual(1, h.g.Dark); Assert.IsTrue(h.Panel("front").shown && h.Panel("front").over); Assert.That(h.Reads("front"), Does.Contain("30 %")); Layout.Check(h.Panel("front"), "way", wrong); h.g.fetched.Clear(); foreach (string id in new[] { "site09", "training" }) { h.g.fetched[id] = 1; h.g.Solo(id == "site09" ? GameMode.Outbreak : GameMode.Training); Assert.IsTrue(h.Until(() => h.g.InMatch, 6)); h.Run(0.6f); Layout.Check(h.Panel("front"), "way " + id, wrong); h.g.Leave(); h.Run(0.3f); }
        h.g.loading = false; h.Run(0.8f); Assert.IsFalse(h.Panel("front").shown); Assert.AreEqual(0, h.g.Dark, 0.01f); Assert.That(h.missing, Is.Empty); Assert.That(wrong, Is.Empty, string.Join("\n", wrong.Take(20)));
    }

    [Test] public void Alone_Among_Bots_Everybody_Takes_A_Turn()
    {
        var q = new AlphaQueue(); var me = new List<string> { "me" }; int mine = 0, since = 0; for (uint k = 0; k < 400; k++) { List<string> l = AlphaQueue.Line(me, 7, 1); Assert.AreEqual(4, l.Count); int promised = q.LongestWait("me", l); Assert.LessOrEqual(promised, 3); if (q.Pick(l, 1, k)[0] == "me") { mine++; since = 0; } else Assert.Less(++since, 7); } Assert.That(mine, Is.InRange(85, 115)); Assert.AreEqual(8, AlphaQueue.Line(Enumerable.Range(0, 8).Select(i => "p" + i).ToList(), 0, 1).Count);
    }

    /// <summary>Two headsets on one network: found, joined by code, heard, and played to the end of the head start.</summary>
    [Test] public void Two_Headsets_Meet_On_The_Network()
    {
        string a = Path.Combine(dir, "a"), b = Path.Combine(dir, "b"); Directory.CreateDirectory(a); Directory.CreateDirectory(b); using var h = new Headset(a); using var q = new Headset(b); Both(h, q, 0.3f); int port = int.Parse(h.g.Address.Split(':')[1]); q.g.openFinder = c => new Finder(c, "127.0.0.1:" + port); h.g.hasMicrophone = q.g.hasMicrophone = true;
        q.Before("term_custom"); foreach (char c in h.g.Lobby.code) q.Press("term_custom", "ck" + c); q.Press("term_custom", "join"); Assert.IsTrue(Wait(h, q, () => q.g.Lobby != null && q.g.Lobby.code == h.g.Lobby.code && q.g.Lobby.Count == 2, 8), "by code: " + q.g.Notice); Assert.IsFalse(q.g.IsHost); Both(h, q, 0.5f); Assert.That(h.Reads("wall"), Does.Contain(q.g.profile.name)); Assert.That(q.Reads("term_custom"), Does.Contain(h.g.Lobby.code));
        // speech: a tone into one microphone comes out of the other's loudspeaker, unless they are muted
        var tone = new float[800]; float ph = 0; float Heard(int seconds) { float loud = 0; var into = new float[800]; double at = 0; for (int i = 0; i < seconds * 60; i++) { for (int k = 0; k < tone.Length; k++) tone[k] = 0.3f * Mathx.Sin(ph += Mathx.Tau * 220 / 48000); h.g.Microphone(tone, tone.Length, 48000); h.Frame(); q.Frame(); System.Threading.Thread.Sleep(1); q.g.Speaker(h.g.Seat).Read(into, 800, 48000, ref at); foreach (float x in into) loud = Math.Max(loud, Math.Abs(x)); } return loud; }
        h.g.body.Put(new Vec3(0, 1, 0), 0); q.g.body.Put(new Vec3(1.5f, 1, 0), 0); Assert.That(Heard(2), Is.GreaterThan(0.1f), "they hear each other"); Assert.That(q.g.mouths[h.g.Seat].gain, Is.GreaterThan(0.3f)); q.Before("term_friends"); q.Press("term_friends", "p" + h.g.Seat); q.Press("term_friends", "mute"); Heard(1); Assert.AreEqual(0, q.g.mouths[h.g.Seat].gain, "muted at once"); q.Press("term_friends", "report"); q.Press("term_friends", "rep4"); Assert.That(File.ReadAllText(Path.Combine(b, "reports.txt")), Does.Contain("RUINING THE GAME").And.Contain(h.g.Account)); Assert.That(q.g.Notice, Does.Contain("nobody to send it to"));
        // both are ready: it starts for both, and each has a place
        h.g.ToggleReady(); q.g.ToggleReady(); Assert.IsTrue(Wait(h, q, () => h.g.InMatch && q.g.InMatch, 15), "it starts"); Both(h, q, 2); Assert.AreNotEqual(h.g.Seat, q.g.Seat); Assert.AreEqual(h.g.State.seed, q.g.State.seed); Assert.That(q.g.cast.all.Count(f => f.shown), Is.GreaterThan(0)); Assert.That(Vec3.Distance(q.g.State.actors[h.g.Seat].pose.head, h.g.body.pose.head), Is.LessThan(1.5f)); q.g.Leave(); Both(h, q, 1); Assert.IsFalse(q.g.InMatch); Assert.IsTrue(q.g.IsHost); Assert.IsTrue(h.g.InMatch);
    }
    static void Both(Headset a, Headset b, float s) { for (float t = 0; t < s; t += a.dt) { a.Frame(); b.Frame(); System.Threading.Thread.Sleep(1); } }
    static bool Wait(Headset a, Headset b, Func<bool> f, float most) { for (float t = 0; t < most; t += a.dt) { if (f()) return true; a.Frame(); b.Frame(); System.Threading.Thread.Sleep(1); } return f(); }

    [Test] public void Quick_Play_Finds_An_Open_Lobby_Or_Opens_One()
    {
        using var h = new Headset(""); h.g.openFinder = c => new Finder(c, "127.0.0.1:1"); h.Before("term_play"); h.Press("term_play", "quick"); Assert.AreNotEqual("", h.g.Waiting); Assert.IsTrue(h.Until(() => h.g.Waiting == "", 8)); h.Run(0.5f); Assert.IsTrue(h.g.Lobby.isPublic); Assert.IsTrue(h.g.Mine.ready); Assert.That(h.g.Notice, Does.Contain("open to everyone")); int port = int.Parse(h.g.Address.Split(':')[1]); h.g.ToggleReady();
        using var q = new Headset(""); q.g.openFinder = c => new Finder(c, "127.0.0.1:" + port); q.g.LookAgain(); Both(h, q, 1); q.Before("term_play"); q.Press("term_play", "quick"); Assert.IsTrue(Wait(h, q, () => h.g.Lobby.Count == 2, 10), q.g.Notice); Assert.AreEqual(h.g.Lobby.code, q.g.Lobby.code); q.Before("term_modes"); q.Press("term_modes", "vote2"); Both(h, q, 0.5f); Assert.AreEqual(2, h.g.Lobby.seats[q.g.Seat].vote); Assert.That(h.Reads("wall"), Does.Contain("BLACKOUT"));
    }

    [Test] public void Training_Runs_And_Gives_The_Old_Rules_Back()
    {
        using var h = new Headset(dir); h.Run(0.3f); h.g.Rules(MatchRules.For(GameMode.Hunt)); h.Run(0.3f); h.Before("term_training"); h.Press("term_training", "go"); Assert.IsTrue(h.Until(() => h.g.InMatch, 6)); Assert.AreEqual("training", h.g.State.level); Assert.AreEqual(GameMode.Training, h.g.State.mode); h.Run(1); Assert.That(h.Reads("words"), Does.Contain(Match.Hint(Lesson.Push).Split(' ')[0])); h.rig.menu = true; h.Frame(); h.rig.menu = false; h.Run(0.3f); h.Press("front", "m2"); h.Press("front", "m3"); h.Run(0.5f); Assert.IsFalse(h.g.InMatch); Assert.AreEqual("lobby", h.g.State.level);
    }

    /// <summary>A service that does what a real one would, in memory: what the game does with it can be tested without one.</summary>
    sealed class Service { public readonly MemoryNet net = new MemoryNet(); public readonly Dictionary<string, (ITransport line, string address, bool open)> rooms = new Dictionary<string, (ITransport, string, bool)>(); public int ports; public readonly List<string> reports = new List<string>(); public readonly Dictionary<string, byte[]> saved = new Dictionary<string, byte[]>(); }
    sealed class Member : IOnline
    {
        readonly Service s; readonly string me; string mine; public Member(Service s, string me) { this.s = s; this.me = me; } public bool Ready => true; public string Status => "Online"; public string Account => me; public string Tag => me; public bool Keeps => true; public void Update(float dt) => s.net.Step(dt); public IReadOnlyList<Friend> Friends { get; } = new List<Friend>(); public event Action<string, string> Invited; public void Ask(string who, string code) => Invited?.Invoke(who, code);
        public void Host(bool p, GameMode m, string n, Action<OnlineRoom> done) { mine = "NET" + s.rooms.Count + "XY"; ITransport t = s.net.Open(); s.rooms[mine] = (t, "" + s.ports++, p); done(new OnlineRoom { host = true, line = t, code = mine }); } public void Join(string c, Action<OnlineRoom> done) { if (!s.rooms.TryGetValue(c, out var r)) { done(new OnlineRoom { error = "There is no lobby with that code." }); return; } s.ports++; done(new OnlineRoom { line = s.net.Open(), peer = int.Parse(r.address), code = c }); }
        public void Quick(GameMode? m, Action<OnlineRoom> done) { foreach (var r in s.rooms) if (r.Value.open) { Join(r.Key, done); return; } done(null); } public void Describe(int n, GameMode m, bool p, bool playing) { } public void Leave() { if (mine != null) s.rooms.Remove(mine); mine = null; } public void AddFriend(string n, Action<string> d) => d("Request sent."); public void Accept(Friend f) { } public void Remove(Friend f) { } public void Invite(Friend f, string c) { }
        public void Report(string a, string n, string c, string x, Action<bool> done) { s.reports.Add(a + " " + c); done(true); } public void Save(string k, byte[] d) => s.saved[me + k] = d; public void Load(string k, Action<byte[]> done) => done(s.saved.TryGetValue(me + k, out byte[] d) ? d : null); public void Score(string b, int v) { } public void Board(string b, Action<List<(string, int)>> done) => done(new List<(string, int)> { ("ANN", 12), ("BO", 3) }); public void Dispose() { }
    }
    [Test] public void Through_A_Service_Friends_Come_In_From_Afar()
    {
        var s = new Service(); var ann = new Member(s, "ann"); var bo = new Member(s, "bo"); using var h = new Headset("", null, ann); using var q = new Headset("", null, bo); Both(h, q, 0.3f); Assert.AreEqual("ann", h.g.Account); h.Before("term_custom"); h.Press("term_custom", "far"); Both(h, q, 0.3f); Assert.IsTrue(h.g.Shared); string code = h.g.Lobby.code; Assert.That(code, Does.StartWith("NET")); bo.Ask("ANN", code); q.Run(0.3f); Assert.That(q.Reads("front"), Does.Contain("ANN asks you to join")); q.Press("front", "iy"); Assert.IsTrue(Wait(h, q, () => h.g.Lobby.Count == 2, 8), q.g.Notice);
        h.Before("term_board"); Assert.That(h.Reads("term_board"), Does.Contain("ANN").And.Contain("12")); h.g.Report(h.g.Lobby.seats[q.g.Seat], Game.ReportKinds[0]); Assert.AreEqual("bo HARASSMENT", s.reports[0]); h.g.Block(h.g.Lobby.seats[q.g.Seat], true); Both(h, q, 1.5f); Assert.AreEqual(1, h.g.Lobby.Count, "who is blocked goes"); Assert.That(q.g.Notice, Does.Contain("removed")); Assert.IsTrue(q.g.IsHost, "and has a lobby of their own again"); q.g.Join(code); Both(h, q, 5); Assert.AreEqual(1, h.g.Lobby.Count, "and does not come back"); q.g.Join("NOWAY1"); Both(h, q, 4); Assert.That(q.g.Notice, Does.Contain("no lobby"));
    }
}

/// <summary>Looks over a panel for what sticks out of it and for buttons that cover each other.</summary>
public static class Layout
{
    public static void Check(Panel p, string page, List<string> wrong)
    {
        if (p.ui.log == null) return; Keep(p, page); void Say(string w) { w = p.id + " (" + page + "): " + w; if (wrong.Count < 200 && !wrong.Contains(w)) wrong.Add(w); } List<Ui.Mark> b = p.ui.log.Where(m => m.kind != 't').ToList();
        foreach (Ui.Mark m in p.ui.log) { float e = m.kind == 't' ? 2 : 0; if (m.x < -e || m.y < -4 || m.x + m.w > p.width + e || m.y + m.h > p.height) Say($"'{m.id}' sticks out: {m.x:0},{m.y:0} {m.w:0}x{m.h:0} of {p.width}x{p.height}"); }
        for (int i = 0; i < b.Count; i++) for (int k = i + 1; k < b.Count; k++) if (Meet(b[i], b[k], 1)) Say($"{b[i].id} and {b[k].id} overlap"); List<Ui.Mark> t = p.ui.log.Where(m => m.kind == 't').ToList(); for (int i = 0; i < t.Count; i++) for (int k = i + 1; k < t.Count; k++) if (Meet(t[i], t[k], 1)) Say($"the words '{t[i].id}' and '{t[k].id}' overlap");
    }
    /// <summary>If OUTBREAK_PAGES names a folder, every page is also written there, for Tools/Art/pages.py to make a picture of.</summary>
    static void Keep(Panel p, string page)
    {
        string dir = Environment.GetEnvironmentVariable("OUTBREAK_PAGES"); if (string.IsNullOrEmpty(dir)) return; Directory.CreateDirectory(dir); using var w = new BinaryWriter(File.Create(Path.Combine(dir, p.id + "_" + page.Replace(' ', '_') + ".page"))); w.Write(p.width); w.Write(p.height); w.Write(p.ui.unit); w.Write(p.ui.Count);
        for (int i = 0; i < p.ui.Count; i++) { UiPoint q = p.ui.points[i]; w.Write(q.x); w.Write(q.y); w.Write(q.z); w.Write(q.u); w.Write(q.v); w.Write(q.sx); w.Write(q.sy); w.Write(q.r); w.Write(q.mode); w.Write(q.color); }
    }
    static bool Meet(Ui.Mark a, Ui.Mark b, float slack) => a.x + a.w > b.x + slack && b.x + b.w > a.x + slack && a.y + a.h > b.y + slack && b.y + b.h > a.y + slack;
}
}
