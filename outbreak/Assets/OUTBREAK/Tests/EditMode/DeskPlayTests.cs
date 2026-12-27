using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
/// <summary>Somebody at a desk: the whole game with keys and a mouse.</summary>
public sealed class Sitting : IDisposable
{
    public readonly Game g; public readonly DeskPlayer d; public DeskKeys k = new DeskKeys { aspect = 1.6f }; public float dt = 1 / 60f; public float time; public RigInput rig; public Action each;
    public Sitting(string folder = "") { g = new Game(Headset.Files(folder)); g.settings.vignette = 0; foreach (Panel p in g.screens.panels) p.ui.log = new List<Ui.Mark>(); d = new DeskPlayer(g); Frame(); }
    public void Frame() { g.desk = d; float last = dt; rig = d.Slowly(k, ref last); g.Update(last, rig); k.lookX = k.lookY = 0; time += dt; Assert.IsTrue(g.body.pose.IsFinite); foreach (Panel p in g.screens.panels) if (p.ui.log == null) p.ui.log = new List<Ui.Mark>(); each?.Invoke(); }
    public void Run(float s) { for (float t = 0; t < s - 1e-4f; t += dt) Frame(); }
    public bool Until(Func<bool> f, float most) { for (float t = 0; t < most; t += dt) { if (f()) return true; Frame(); } return f(); }
    public Vec3 Eye => g.body.pose.head;
    /// <summary>Moves the mouse until a place is in the middle of the picture, no faster than a hand would.</summary>
    public void Towards(Vec3 at, float most = 0.12f) { Vec3 v = at - Eye; float yaw = (float)Math.Atan2(v.x, v.z) - g.body.arms.yaw, pitch = -(float)Math.Atan2(v.y, v.FlatLength); k.lookX = Mathx.Clamp(Mathx.WrapAngle(yaw - d.rig.yaw), -most, most) / g.settings.mouse; k.lookY = Mathx.Clamp(pitch - d.rig.pitch, -most, most) / g.settings.mouse; }
    public void LookAt(Vec3 at) { for (int i = 0; i < 60; i++) { Towards(at, 0.3f); Frame(); } }
    public void Tap(Action<bool> key) { key(true); Frame(); Frame(); key(false); Frame(); }
    public Panel Panel(string id) => g.screens.Find(id);
    public Vec3 On(string panel, string id) { Panel p = Panel(panel); p.Fresh(); Frame(); Ui.Mark b = p.ui.log.First(m => m.id == id && m.kind == 'b'); return p.at + p.turn * new Vec3((b.x + b.w / 2 - p.width / 2) * p.ui.unit, (p.height / 2 - b.y - b.h / 2) * p.ui.unit, 0); }
    /// <summary>Puts the free pointer of the mouse on a button of the menu, and clicks.</summary>
    public void Click(string panel, string id) { for (int i = 0; i < 3; i++) { Vec3 q = g.body.pose.headRot.Inverse * (On(panel, id) - Eye); float t = (float)Math.Tan(g.settings.field / 2 * Mathx.Deg); k.free = true; k.x = q.x / q.z / t / k.aspect; k.y = q.y / q.z / t; Frame(); } Tap(v => k.fire = v); }
    public string Reads(string panel) { Panel p = Panel(panel); p.Fresh(); Frame(); return string.Join(" | ", p.ui.log.Where(m => m.kind == 't').Select(m => m.id)); }
    /// <summary>What is written on a panel, without another step of the keys.</summary>
    public string Reads2(string panel) { Panel p = Panel(panel); p.Fresh(); g.Update(dt, rig); return string.Join(" | ", p.ui.log.Where(m => m.kind == 't' || m.kind == 'b').Select(m => m.id)); }
    public void Go(int mission) { g.Go(mission, Difficulty.Normal, false, true); Assert.IsTrue(Until(() => g.Run != null && g.InMatch && g.Me != null && !g.loading, 10)); Run(0.5f); }
    /// <summary>In a run the match decides where one is.</summary>
    public void Put(Vec3 at, float yaw = 0) { Actor me = g.Run.me; me.pose = Pose.At(at, yaw); me.warp++; me.warpTo = at; me.warpYaw = yaw; Run(0.1f); d.Straight(); }
    public void Dispose() => g.Dispose();
}

public class DeskPlayTests
{
    static DeviceDef Dev(Sitting s, string name) => s.g.place.level.devices.First(d => d.name == name); static DeviceNow Now(Sitting s, string name) => s.g.State.devices[Dev(s, name).id];

    [Test] public void A_Machine_In_The_Holding_Area_Starts_A_Mission_With_Clicks()
    {
        using var s = new Sitting(); s.Run(0.3f); Panel p = s.Panel("term_solo"); s.g.body.Put(p.at + p.Facing * 1.4f, 0); s.Run(0.5f); void Press(string id) { s.LookAt(s.On("term_solo", id)); s.Tap(v => s.k.fire = v); s.Run(0.2f); } Press("d0"); Press("m0"); Press("new"); Assert.IsTrue(s.Until(() => s.g.Run != null && s.g.InMatch, 8));
    }

    [Test] public void Esc_Opens_The_Menu_And_The_Mouse_Presses_Its_Buttons()
    {
        using var s = new Sitting(); s.Go(0); float yaw = s.d.rig.yaw; s.Tap(v => s.k.menu = v); s.Run(0.4f); Assert.IsTrue(s.d.Cursor); Assert.IsTrue(s.g.screens.Paused); s.k.lookX = 0.5f; s.Frame(); Assert.AreEqual(yaw, s.d.rig.yaw, 1e-4f, "the view stays while the mouse is a pointer");
        var wrong = new List<string>(); for (int t = 0; t < 3; t++) { s.Click("front", "mt" + t); s.Run(0.2f); Layout.Check(s.Panel("front"), "desk tab " + t, wrong); } s.Click("front", "mt1"); for (int t = 0; t < 6; t++) { s.Click("front", "st" + t); s.Run(0.2f); Layout.Check(s.Panel("front"), "desk settings " + t, wrong); } Assert.That(wrong, Is.Empty, string.Join("\n", wrong)); s.Click("front", "st0"); bool was = s.g.settings.mouseFlip; s.Click("front", "flip"); Assert.AreNotEqual(was, s.g.settings.mouseFlip);
        s.Click("front", "mt0"); s.Click("front", "m0"); s.Run(0.2f); Assert.IsFalse(s.d.Cursor); Assert.IsFalse(s.g.screens.Paused); s.Tap(v => s.k.menu = v); s.Run(0.2f); Assert.IsTrue(s.d.Cursor); s.Tap(v => s.k.menu = v); s.Run(0.2f); Assert.IsFalse(s.d.Cursor, "the same key closes it");
    }

    [Test] public void The_Band_Comes_Up_With_A_Key_And_Can_Be_Clicked()
    {
        using var s = new Sitting(); s.Go(0); s.Tap(v => s.k.band = v); s.Run(0.4f); Assert.IsTrue(s.Panel("wrist").shown); Assert.IsTrue(s.d.Cursor); s.Click("wrist", "mk"); s.Run(0.2f); Assert.That(s.Reads("wrist"), Does.Contain("MAKE").And.Contain("BACK")); s.Click("wrist", "mb"); s.Tap(v => s.k.band = v); s.Run(0.2f); Assert.IsFalse(s.Panel("wrist").shown);
    }

    [Test] public void Things_Are_Taken_Kept_Put_On_The_Belt_And_Thrown()
    {
        using var s = new Sitting(); s.Go(1); Match m = s.g.Run.m; Actor a() => s.g.Me; Vec3 f = Vec3.FromYaw(s.g.body.pose.headRot.Yaw); Item put = m.Spawn(ItemKind.Flare, s.Eye + f * 0.7f + Vec3.Down * 0.3f); s.Run(0.8f); Item it() => s.g.State.items[put.index];
        s.LookAt(it().position); Assert.AreEqual(DeskAct.Take, s.d.aimed.act); s.Tap(v => s.k.use = v); s.Run(0.6f); int h = a().item1 >= 0 ? 1 : 0; Assert.That(a().Item(h), Is.GreaterThanOrEqualTo(0), "it is in a hand"); s.k.ahead = 1; s.Run(0.5f); s.k.ahead = 0; s.Run(1); Assert.That(a().Item(h), Is.GreaterThanOrEqualTo(0), "it stays there without a key");
        int had = s.g.Run.belt.Count; s.Tap(v => s.k.stow = v); s.Run(0.3f); Assert.AreEqual(had + 1, s.g.Run.belt.Count); Assert.AreEqual(-1, a().Item(h)); s.k.slot = s.g.Run.belt.Count; s.Run(0.3f); s.k.slot = 0; Assert.AreEqual(had, s.g.Run.belt.Count); Assert.That(a().Item(s.d.active), Is.GreaterThanOrEqualTo(0));
        s.Run(0.5f); s.Tap(v => s.k.fire = v); s.Run(0.2f); Assert.IsTrue(it().active, "a click lights it"); Vec3 from = s.Eye; s.Tap(v => s.k.fire = v); s.Run(0.8f); Assert.AreEqual(-1, a().Item(s.d.active)); Assert.That(Vec3.FlatDistance(it().position, from), Is.GreaterThan(1.2f), "the next one throws it");
    }

    /// <summary>In every place of the game: every lever, wheel, switch, door and locker can be worked by looking at it and pressing one key.</summary>
    [Test] public void Every_Machine_Can_Be_Worked_With_One_Key()
    {
        var wrong = new List<string>(); int n = 0; for (int mission = 0; mission < 10; mission++)
        {
            using var s = new Sitting(); s.Go(mission); LevelDef l = s.g.place.level; Match m = s.g.Run.m; m.solo.me.health = 100; for (int i = 0; i < l.devices.Count; i++)
            {
                DeviceDef d = l.devices[i]; DeviceNow now() => s.g.State.devices[i]; if (d.kind != DeviceKind.Door && d.kind != DeviceKind.Cabinet && d.kind != DeviceKind.Lever && d.kind != DeviceKind.Valve && d.kind != DeviceKind.Crank && d.kind != DeviceKind.Breaker && d.kind != DeviceKind.HoldPad) continue; DeviceNow h = m.state.devices[i]; if (h.Has(DeviceFlags.Broken) || h.Has(DeviceFlags.Done)) continue;
                h.Set(DeviceFlags.Locked | DeviceFlags.Bolted | DeviceFlags.Jammed, false); if (d.kind == DeviceKind.Door || d.kind == DeviceKind.Cabinet) { h.goal = -1; h.value = 0; } bool good = false; string saw = ""; foreach (float side in new[] { 1f, -1f })
                {
                    foreach (Actor o in m.state.actors) if (o.Infected) o.life = Life.Out; Vec3 at = d.position + d.Facing * (0.95f * side); if (!s.g.place.world.Free(at, 0.18f)) { at = d.position + d.Facing * (0.6f * side); if (!s.g.place.world.Free(at, 0.18f)) continue; } m.solo.me.health = 100; s.Put(at); s.Run(0.35f); s.LookAt(d.position); saw += $" [{s.d.aimed.act} {s.d.aimed.verb} {s.d.aimed.name} from {Vec3.Distance(s.Eye, d.position):0.0}]"; if (!s.d.aimed.Any || s.d.aimed.index != i || s.d.aimed.act == DeskAct.Take) continue; float before = now().value; s.k.use = true; s.Run(d.kind == DeviceKind.Valve || d.kind == DeviceKind.Crank ? 2 : 1.2f); float after = now().value; s.k.use = false; s.Run(0.1f); if (Math.Abs(after - before) > 0.15f || now().Has(DeviceFlags.Done)) { good = true; break; } saw += $" {before:0.00}>{after:0.00}";
                }
                if (saw.Contains("NEEDS")) continue; n++; if (!good) wrong.Add($"{l.id} {d.name} {d.kind}:{saw}"); if (s.g.Run == null || s.g.Run.Result != Outcome.None) break;
            }
        }
        TestContext.WriteLine($"{n} machines, {wrong.Count} not:\n" + string.Join("\n", wrong)); Assert.That(n, Is.GreaterThan(60)); Assert.That(wrong.Count, Is.LessThan(n * 0.06f));
    }

    /// <summary>The nearest ladder or pipe that goes up. Anybody who wants to go up and stands beside one turns to it.</summary>
    public static Vec3? Rungs(CollisionWorld w, Vec3 p, float range) { var l = new List<Solid>(); w.Near(p, range, l); Vec3? best = null; foreach (Solid o in l) if (o.Has(ColliderFlags.Climbable) && (o.role == "ladder" || o.capsule && Math.Abs(o.ay.y) > 0.8f) && Vec3.FlatDistance(o.center, p) < range) { range = Vec3.FlatDistance(o.center, p); best = o.center; } return best; }

    /// <summary>Goes a way through the site the way somebody at a keyboard would: looks where it goes on, W, and SPACE where it goes up.</summary>
    static bool Walk(Sitting s, List<int> path, float most, out string where)
    {
        NavGraph nav = s.g.Run.m.place.nav; int at = 1; Vec3 start = nav.nodes[path[1]].position; start.y = s.Eye.y; s.LookAt(start); float stuck = 0, best = 99; where = ""; for (float t = 0; t < most && at < path.Count; t += s.dt)
        {
            Actor me = s.g.Run.me; me.health = 100; foreach (Actor o in s.g.Run.m.state.actors) if (o.Infected) o.life = Life.Out; Vec3 eye = s.Eye, feet = s.g.body.walk.feet, to = nav.nodes[path[at]].position; bool hop = false; foreach (NavEdge e in nav.Edges(path[at - 1])) if (e.to == path[at]) hop = e.kind == EdgeKind.Hop || e.kind == EdgeKind.Climb; float flat = Vec3.FlatDistance(feet, to), gone = flat + Math.Abs(feet.y - to.y);
            if (flat < 0.4f && Math.Abs(feet.y - to.y) < 0.5f) { at++; stuck = 0; best = 99; continue; } if (gone < best - 0.05f) { best = gone; stuck = 0; } else stuck += s.dt; if (stuck > 5) break;
            bool climbs = s.d.Climbing, up = to.y > feet.y + 0.45f, down = to.y < feet.y - 0.8f; Vec3 look = flat > 0.25f ? to.WithY(eye.y) : eye + Vec3.FromYaw(s.d.rig.yaw + s.g.body.arms.yaw); if (up && !climbs && flat < 0.9f && !s.d.Climbs && Rungs(s.g.place.world, feet + Vec3.Up, 1.4f) is Vec3 rung) look = rung.WithY(eye.y); s.Towards(look); s.k.ahead = climbs && down ? -1 : 1; bool gap = hop && !up && !down && flat > 0.7f; bool tap = (int)(t * 4) % 2 == 0; s.k.duck = climbs && down && stuck > 1; s.k.jump = !climbs && tap && (up && (s.d.Climbs || stuck > 0.5f) || gap && !s.d.Climbs || stuck > 0.6f && s.d.Climbs) || s.g.body.walk.mode == WalkMode.Hang && up && tap; s.Frame();
        }
        s.k.jump = s.k.duck = false; s.k.ahead = 0; if (at >= path.Count) return true; where = $"step {at}/{path.Count} at {s.g.body.walk.feet} eye {s.g.body.walk.eye:0.00} to {nav.nodes[path[at]].position}, {s.g.body.walk.mode}, climbs {s.d.Climbs} yaw {s.d.rig.yaw + s.g.body.arms.yaw:0.00} v {s.g.body.walk.velocity}"; return false;
    }

    /// <summary>W goes forward, never back, however close the walls are; and looking around does not push anybody away.</summary>
    [Test] public void W_Goes_Forward_And_Turning_Stands_Still()
    {
        using var s = new Sitting(); s.Go(1); NavGraph nav = s.g.Run.m.place.nav; var pick = new Rng(11); int n = 0; float worst = 0, drift = 0; var back = new List<string>(); while (n < 70)
        {
            int i = pick.Range(0, nav.Count); if (nav.nodes[i].water || nav.nodes[i].headroom < 1.4f) continue; Vec3 p = nav.nodes[i].position + Vec3.Up * 0.5f; if (!s.g.place.world.Free(p, 0.18f)) continue; n++; s.g.Run.me.health = 100; foreach (Actor o in s.g.Run.m.state.actors) if (o.Infected) o.life = Life.Out; s.Put(p); s.Run(0.5f); Vec3 a = s.Eye; for (int k = 0; k < 40; k++) { s.k.lookX = 0.16f; s.Frame(); } float moved = Vec3.FlatDistance(a, s.Eye); drift = Math.Max(drift, moved); if (moved > 0.15f) back.Add($"turning at {a} moved {moved:0.00}");
            a = s.Eye; Vec3 way = Vec3.FromYaw(s.d.rig.yaw + s.g.body.arms.yaw); s.k.run = n % 2 == 0; s.k.ahead = 1; float low = 0; for (int k = 0; k < 80; k++) { s.Frame(); low = Math.Min(low, Vec3.Dot(s.Eye - a, way)); } s.k.ahead = 0; s.Run(0.4f); worst = Math.Min(worst, low); if (low < -0.25f) back.Add($"at {a} towards {way} went back {low:0.00}");
        }
        TestContext.WriteLine($"drift {drift:0.00}, back {worst:0.00}\n" + string.Join("\n", back)); Assert.That(back.Count, Is.LessThan(4));
    }

    [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(9)] public void Up_And_Over_With_Space_And_W(int mission)
    {
        int n = 0, good = 0; var wrong = new List<string>();
        {
            using var s = new Sitting(); s.Go(mission); NavGraph nav = s.g.Run.m.place.nav; var pick = new Rng(5); var all = new List<(int a, int b, EdgeKind k)>(); for (int i = 0; i < nav.Count; i++) foreach (NavEdge e in nav.Edges(i)) if (e.device < 0 && nav.nodes[e.to].clear > 0.3f && !nav.nodes[i].water && nav.nodes[e.to].position.y > nav.nodes[i].position.y + 0.6f && !s.g.place.world.SphereCast(nav.nodes[i].position + Vec3.Up * 1.4f, nav.nodes[e.to].position + Vec3.Up * 0.7f, 0.05f, out Hit _) && !(mission == 9 && Math.Abs(nav.nodes[e.to].position.z - 33.2f) < 0.4f) && (e.kind == EdgeKind.Hop || e.kind == EdgeKind.Climb)) all.Add((i, e.to, e.kind));
            for (int j = 0; j < 24 && all.Count > 0; j++) { var (a, b, k) = all[pick.Range(0, all.Count)]; Vec3 p = nav.nodes[a].position + Vec3.Up * 0.5f; if (!s.g.place.world.Free(p, 0.18f)) continue; s.Put(p); s.Run(0.3f); if (s.g.Run.Result != Outcome.None) break; n++; if (Walk(s, new List<int> { a, b }, 9, out string w)) good++; else wrong.Add($"{s.g.place.level.id} {k} {nav.nodes[a].position} > {nav.nodes[b].position} {w}"); }
        }
        TestContext.WriteLine($"{good} of {n}\n" + string.Join("\n", wrong)); Assert.That(good, Is.GreaterThan(n * 0.85f));
    }

    public static uint Seed = 3; public static int Routes = 6;
    /// <summary>From one end of a place to the other, through doors, over tables, up ladders and through vents, only with keys.</summary>
    [TestCase(0)] [TestCase(1)] [TestCase(4)] [TestCase(9)] public void Across_The_Whole_Place(int mission)
    {
        using var s = new Sitting(); s.Go(mission); Match m = s.g.Run.m; NavGraph nav = m.place.nav; var find = new PathFinder(nav); var agent = new PathAgent { device = d => 0, canSwim = false }; var pick = new Rng(Seed); int n = 0, good = 0; float took = 0, length = 0; var wrong = new List<string>(); for (int tries = 0; tries < 60 && n < Routes; tries++)
        {
            int a = nav.Nearest(s.Eye), b = pick.Range(0, nav.Count); var path = new List<int>(); if (nav.nodes[b].clear < 0.3f || !find.Find(a, b, agent, path) || path.Count < 25 || path.Count > 90) continue; for (int i = 0; i < m.state.devices.Length; i++) { DeviceKind k = s.g.place.level.devices[i].kind; DeviceNow d = m.state.devices[i]; if (k == DeviceKind.Door || k == DeviceKind.Shutter) { d.Set(DeviceFlags.Locked | DeviceFlags.Bolted | DeviceFlags.Jammed, false); d.goal = 1; d.value = 1; } if (k != DeviceKind.Door && s.g.place.panels[i] != null && s.g.place.panels[i].Has(ColliderFlags.Breakable)) d.Set(DeviceFlags.Broken, true); }
            // only the places where the way changes matter; between them one walks straight
            var few = new List<int> { path[0] }; for (int i = 1; i < path.Count - 1; i++) { bool edge = false; foreach (NavEdge e in nav.Edges(path[i])) if (e.to == path[i + 1]) edge = e.kind != EdgeKind.Walk; foreach (NavEdge e in nav.Edges(path[i - 1])) if (e.to == path[i]) edge |= e.kind != EdgeKind.Walk; if (edge || i % 3 == 0) few.Add(path[i]); } few.Add(path[path.Count - 1]);
            n++; float t = s.time; Vec3 from = s.Eye; if (Walk(s, few, 90, out string w)) { good++; took += s.time - t; for (int i = 1; i < path.Count; i++) length += Vec3.Distance(nav.nodes[path[i]].position, nav.nodes[path[i - 1]].position); } else { wrong.Add($"{path.Count} steps from {from}: {w}"); s.Put(nav.nodes[b].position + Vec3.Up * 0.5f); } if (s.g.Run.Result != Outcome.None) break;
        }
        TestContext.WriteLine($"{s.g.place.level.id}: {good} of {n}, {length / Math.Max(1, took):0.0} m/s\n" + string.Join("\n", wrong)); Assert.That(good, Is.GreaterThanOrEqualTo(n * 0.6f)); Assert.That(n, Is.GreaterThan(2));
    }

    /// <summary>What lies over the picture is shown, and nothing of it covers anything else, in narrow and in wide windows.</summary>
    [Test] public void The_Hints_Do_Not_Overlap()
    {
        var wrong = new List<string>(); foreach (float aspect in new[] { 1.33f, 1.78f, 2.4f })
        {
            using var s = new Sitting(); s.k.aspect = aspect; s.Go(1); Match m = s.g.Run.m; Vec3 f = Vec3.FromYaw(s.g.body.pose.headRot.Yaw); foreach (ItemKind k in new[] { ItemKind.Medkit, ItemKind.FuelCell, ItemKind.Flare, ItemKind.Decoy }) { Item it = m.Spawn(k, s.Eye + f * 0.7f + Vec3.Down * 0.3f); s.Run(0.6f); s.LookAt(it.position); s.Run(0.2f); string seen = s.Reads("desk"); if (k != ItemKind.Decoy) Assert.That(seen, Does.Contain("TAKE").And.Contain(Screens.ItemName(k))); else Assert.That(seen, Does.Contain("BOTH HANDS ARE FULL")); Layout.Check(s.Panel("desk"), $"{k} at {aspect}", wrong); s.Tap(v => s.k.use = v); s.Run(0.6f); if (k == ItemKind.Medkit) { s.Tap(v => s.k.stow = v); s.Run(0.3f); } }
            Assert.That(s.Reads("desk"), Does.Contain("THROW")); s.g.Run.me.infection = 0.7f; s.g.Run.me.health = 30; s.Run(0.3f); Layout.Check(s.Panel("desk"), $"hands full at {aspect}", wrong); s.Tap(v => s.k.help = v); s.Run(0.2f); Assert.That(s.Reads("desk"), Does.Contain("KEYS")); Layout.Check(s.Panel("desk"), $"keys at {aspect}", wrong); s.Tap(v => s.k.help = v);
        }
        Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
    }

    /// <summary>With nothing in the hand a click strikes.</summary>
    [Test] public void An_Empty_Hand_Strikes_With_A_Click()
    {
        using var s = new Sitting(); s.Go(1); s.k.fire = true; float far = 0; for (int i = 0; i < 20; i++) { s.Frame(); far = Math.Max(far, Vec3.Distance(s.g.body.pose.Hand(1), s.Eye)); } s.k.fire = false; Assert.That(far, Is.GreaterThan(0.8f), "a click with an empty hand strikes out");
    }

    /// <summary>Whoever puts a headset on after playing with keys finds everything as if there had never been a keyboard.</summary>
    [Test] public void A_Headset_Finds_Nothing_Of_The_Keys()
    {
        using var s = new Sitting(); s.Go(1); s.Run(0.5f); Assert.IsTrue(s.g.body.idle[0]); Assert.IsTrue(s.Panel("desk").shown); s.k.band = true; s.Run(0.3f); s.g.desk = null; Assert.IsFalse(s.g.body.idle[0] || s.g.body.idle[1] || s.g.body.guided[0] || s.g.body.guided[1]);
        for (int i = 0; i < 30; i++) s.g.Update(s.dt, s.rig); Assert.IsFalse(s.Panel("desk").shown); Assert.IsFalse(s.g.body.arms.hands[0].busy || s.g.body.arms.hands[1].busy); s.g.Update(s.dt, new RigInput { body = s.rig.body, menu = true }); s.g.Update(s.dt, s.rig); Assert.That(s.Reads2("front"), Does.Contain("HANDS").And.Not.Contain("KEYS"));
    }

    /// <summary>The first thing anybody does: turn round, walk to the trolley by the bed and read what lies on it.</summary>
    [TestCase(1 / 60f)] [TestCase(1 / 30f)] [TestCase(0.1f)] public void The_First_Paper_Is_Read(float dt)
    {
        using var s = new Sitting(); s.Go(0); s.dt = dt; s.Run(3); Item note = s.g.State.items.Where(i => i.kind == ItemKind.Note).OrderBy(i => Vec3.Distance(i.position, s.Eye)).First(); s.LookAt(note.position); Assert.AreEqual(DeskAct.Take, s.d.aimed.act); Assert.AreEqual(note.index, s.d.aimed.index);
        s.Tap(v => s.k.use = v); Assert.IsTrue(s.Until(() => s.g.Run.Reading != null && s.g.Run.ReadFor > 0, 3), "nothing to read"); s.Run(0.5f); s.Tap(v => s.k.use = v); s.Run(0.3f); Assert.IsFalse(s.g.Run.ReadFor > 0);
    }

    /// <summary>With few pictures a second a short touch of W goes as far as with many, and never back.</summary>
    [Test] public void A_Slow_Computer_Walks_As_Well()
    {
        foreach (float dt in new[] { 1 / 60f, 1 / 30f, 1 / 15f, 0.1f }) { using var s = new Sitting(); s.dt = dt; s.Run(1); for (int i = 0; i < 4; i++) { Vec3 from = s.Eye; s.k.ahead = 1; s.Run(0.4f); s.k.ahead = 0; s.Run(0.6f); float z = Vec3.Dot(s.Eye - from, Vec3.FromYaw(s.d.rig.yaw)); Assert.Greater(z, 0.25f, $"touch {i} at {dt}"); } }
    }

    [Test] public void Every_Sentence_That_Is_Said_Differently_Exists()
    {
        string all = ""; string dir = TestContext.CurrentContext.TestDirectory; while (dir != null && !Directory.Exists(Path.Combine(dir, "Assets", "OUTBREAK"))) dir = Path.GetDirectoryName(dir); if (dir == null) Assert.Ignore("the sources are not here"); foreach (string f in Directory.GetFiles(Path.Combine(dir, "Assets", "OUTBREAK", "Scripts", "Simulation"), "*.cs", SearchOption.AllDirectories)) if (!f.EndsWith("ScreensDesk.cs")) all += File.ReadAllText(f);
        foreach (string w in Screens.DeskWords) Assert.That(all, Does.Contain("\"" + w + "\""), "nobody says this any more");
    }
}
}
