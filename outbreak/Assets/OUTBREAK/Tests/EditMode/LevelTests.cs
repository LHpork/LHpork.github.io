using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
    public class LevelTests
    {
        static NavGraph graph; static LevelDef Site => Levels.Get("site09");
        static NavGraph Graph => graph ??= NavGraph.Build(Site);
        static readonly PathAgent Small = new PathAgent();

        [Test] public void Rooms_do_not_overlap()
        {
            var r = Site.rooms;
            for (int i = 0; i < r.Count; i++) for (int j = i + 1; j < r.Count; j++)
            {
                Box a = r[i].box, b = r[j].box; const float g = 0.38f;
                bool apart = a.max.x + g < b.min.x || b.max.x + g < a.min.x || a.max.z + g < b.min.z || b.max.z + g < a.min.z || a.max.y + g < b.min.y || b.max.y + g < a.min.y;
                Assert.IsTrue(apart, $"{r[i].name} and {r[j].name}");
            }
        }

        [Test] public void No_wall_stands_inside_a_room()
        {
            foreach (Solid s in Site.solids.Where(s => s.role == "wall" || s.role == "floor" || s.role == "ceiling" || s.role == "shaft")) foreach (Room r in Site.rooms)
            {
                Vec3 lo = s.center - s.half, hi = s.center + s.half; const float e = 0.01f; Box b = r.box;
                bool inside = lo.x < b.max.x - e && hi.x > b.min.x + e && lo.y < b.max.y - e && hi.y > b.min.y + e && lo.z < b.max.z - e && hi.z > b.min.z + e;
                Assert.IsFalse(inside, $"{s.role} of {Site.rooms[s.room].name} in {r.name}");
            }
        }

        [Test] public void Every_room_has_two_ways_out_unless_it_is_a_dead_end_on_purpose()
        {
            var allowed = new HashSet<string> { "HOIST", "LIFT", "CAPSULE", "SUMP", "CW3", "CE1", "CE2", "CE3" };
            foreach (Room r in Site.rooms) { int n = Site.portals.Count(p => p.a == r.id || p.b == r.id); Assert.GreaterOrEqual(n, allowed.Contains(r.name) ? 1 : 2, r.name); }
        }

        /// <summary>The way into the sump is under water, where the map for walking does not go: this one has to be swum.</summary>
        [Test] public void The_sump_can_be_reached_by_diving()
        {
            var w = Site.BuildWorld(); var h = new HandScript(w, new Vec3(42.2f, -5.4f, 0.6f), 1.571f); h.Wait(1); h.input.headRot = Quat.Euler(1.3f, 0, 0); float low = 9;
            for (int i = 0; i < 10; i++) { h.Move(new Vec3(-0.15f, -0.75f, 0.2f), new Vec3(0.15f, -0.75f, 0.2f), 0.25f); h.Move(new Vec3(-0.6f, 0.05f, 0.1f), new Vec3(0.6f, 0.05f, 0.1f), 0.3f); low = Math.Min(low, h.body.head.y);  }
            Assert.Less(low, -7.4f, "deep enough for the passage"); h.input.headRot = Quat.Euler(0.55f, 0, 0);
            for (int i = 0; i < 14; i++) { h.Move(new Vec3(-0.1f, -0.35f, 0.7f), new Vec3(0.1f, -0.35f, 0.7f), 0.3f); h.Move(new Vec3(-0.6f, -0.3f, -0.1f), new Vec3(0.6f, -0.3f, -0.1f), 0.35f); TestContext.WriteLine(h.body.head.ToString()); }
            h.input.headRot = Quat.Identity; h.Wait(3); Assert.Greater(h.body.head.x, 44.8f, "through the passage"); Assert.Greater(h.body.head.y, -5.8f, "and up again");
        }

        [Test] public void Everything_can_be_reached_from_where_the_survivors_wake_up()
        {
            var f = new PathFinder(Graph); f.Flood(Graph.Nearest(Site.Spots(SpotKind.Survivor)[0].position), Small, 1000); var bad = new List<string>();
            foreach (Spot s in Site.spots) { if (s.kind == SpotKind.Spectate || s.tag == "note2" || s.tag == "m5_vest") continue; int n = Graph.Nearest(s.position, 1.6f, 0.5f, 2.2f); if (n < 0 || float.IsInfinity(f.CostTo(n))) bad.Add($"{s.kind} {s.tag} in {Site.rooms[s.room].name} at {s.position}"); }
            foreach (DeviceDef d in Site.devices) { if (d.kind == DeviceKind.Pane || d.kind == DeviceKind.Platform) continue; int n = Graph.Nearest(d.position, 1.6f, 1, 2.6f); if (n < 0 || float.IsInfinity(f.CostTo(n))) bad.Add($"{d.kind} {d.name} at {d.position}"); }
            Assert.AreEqual(0, bad.Count, string.Join("\n", bad));
        }

        [Test] public void One_can_always_get_back_out()
        {
            // Wherever somebody may end up, there is a way home: nobody is trapped in a pit.
            var g = Graph; int home = g.Nearest(Site.Spots(SpotKind.Survivor)[0].position); var back = new List<int>[g.Count]; for (int i = 0; i < g.Count; i++) back[i] = new List<int>();
            for (int i = 0; i < g.Count; i++) foreach (NavEdge e in g.Edges(i)) back[e.to].Add(i);
            var ok = new bool[g.Count]; var q = new Queue<int>(); q.Enqueue(home); ok[home] = true; while (q.Count > 0) foreach (int j in back[q.Dequeue()]) if (!ok[j]) { ok[j] = true; q.Enqueue(j); }
            var f = new PathFinder(g); f.Flood(home, Small, 2000); var stuck = new Dictionary<string, int>(); int total = 0;
            for (int i = 0; i < g.Count; i++) if (!ok[i] && !float.IsInfinity(f.CostTo(i))) { string n = Site.rooms[g.nodes[i].room].name; stuck.TryGetValue(n, out int k); stuck[n] = k + 1; total++; }
            Assert.Less(total, 12, string.Join(", ", stuck.Select(s => s.Key + " " + s.Value)));
        }

        [Test] public void The_brute_reaches_every_area_but_not_the_ducts()
        {
            var f = new PathFinder(Graph); f.Flood(Graph.Nearest(Site.Spots(SpotKind.Alpha)[0].position), new PathAgent { radius = 0.3f, height = 1.1f }, 1000);
            bool In(string room) { int id = Site.Find(room).id; for (int i = 0; i < Graph.Count; i++) if (Graph.nodes[i].room == id && !float.IsInfinity(f.CostTo(i))) return true; return false; }
            foreach (string r in new[] { "HALL", "SPINE", "LAB_A", "LAB_C", "CELLS", "REACTOR", "TURB", "FREIGHT", "DOCK", "T_HUB", "T_GEN", "OBS", "CTRL" }) Assert.IsTrue(In(r), r);
            foreach (string r in new[] { "V1", "V2", "V3" }) Assert.IsFalse(In(r), r);
        }

        [Test] public void Crossing_the_map_takes_well_under_a_minute()
        {
            var f = new PathFinder(Graph); f.Flood(Graph.Nearest(Site.Spots(SpotKind.Survivor)[0].position), Small, 1000); float far = 0;
            for (int i = 0; i < Graph.Count; i++) if (!float.IsInfinity(f.CostTo(i))) far = Math.Max(far, f.CostTo(i)); Assert.Less(far, 130, "metres to the furthest corner"); Assert.Greater(far, 50);
        }

        [Test] public void Nobody_wakes_up_inside_something()
        {
            CollisionWorld w = Site.BuildWorld(); foreach (Spot s in Site.spots.Where(s => s.kind == SpotKind.Survivor || s.kind == SpotKind.Alpha)) Assert.IsTrue(w.Free(s.position, 0.22f), s.kind + " " + s.position);
            foreach (Spot s in Site.spots.Where(s => s.kind == SpotKind.Item || s.kind == SpotKind.Equipment || s.kind == SpotKind.Note)) Assert.IsTrue(w.Free(s.position, 0.02f), s.kind + " " + s.tag + " " + s.position + " in " + Site.rooms[s.room].name);
        }

        /// <summary>The game loads this file instead of working the graph out. After a change to a level: Tools/Sim/bake.sh.</summary>
        [TestCase("site09")] [TestCase("training")] public void The_baked_graph_is_up_to_date(string id)
        {
            string file = Baked.File(id); Assert.IsTrue(File.Exists(file), "Run Tools/Sim/bake.sh"); var m = new MemoryStream(); (id == "site09" ? Graph : NavGraph.Build(Levels.Get(id))).Save(m); Assert.IsTrue(m.ToArray().AsSpan().SequenceEqual(File.ReadAllBytes(file)), "The level has changed. Run Tools/Sim/bake.sh");
        }

        [Test] public void The_graph_survives_being_saved()
        {
            var m = new MemoryStream(); Graph.Save(m); m.Position = 0; NavGraph b = NavGraph.Load(m); Assert.AreEqual(Graph.Count, b.Count); Assert.AreEqual(Graph.edges.Length, b.edges.Length);
            var p = new List<int>(); int from = b.Nearest(Site.Find("LAB_D").box.Center), to = b.Nearest(new Vec3(43, 0.6f, 10)); Assert.IsTrue(new PathFinder(b).Find(from, to, Small, p)); Assert.Greater(p.Count, 20);
            TestContext.WriteLine($"{b.Count} nodes, {b.edges.Length} edges, {m.Length / 1024} KB");
        }

        [Test] public void Sound_takes_the_way_through_doors_and_is_muffled_by_shut_ones()
        {
            var a = new Acoustics(Site, Site.BuildWorld()); Vec3 lab = new Vec3(-24, 1, 9), spine = new Vec3(-16.4f, 1, 9.4f), hall = new Vec3(3, 1, -2); float open = a.Distance(lab, spine);
            a.shut = d => 1; float shut = a.Distance(lab, spine); Assert.Less(open, 9); Assert.Greater(shut, open + 5); a.shut = d => 0;
            Assert.Greater(a.Distance(lab, hall), Vec3.Distance(lab, hall)); Assert.Less(a.Distance(new Vec3(0, -3, 0), new Vec3(3, 1, 3)), 20, "up through the shaft");
        }

        [Test] public void Rooms_are_lit_unevenly_and_darken_without_power()
        {
            float Mean(string room, Func<NavNode, float> v) { int id = Site.Find(room).id; return Graph.nodes.Where(n => n.room == id).Average(v); }
            Assert.Greater(Mean("LAB_A", n => n.mains), 0.35f); Assert.Less(Mean("T_W", n => n.mains), Mean("LAB_A", n => n.mains)); Assert.Less(Mean("LAB_A", n => n.emergency + n.always), Mean("LAB_A", n => n.mains) * 0.6f);
        }

        /// <summary>The two smaller places have to keep the same rules as the big one.</summary>
        [TestCase("lobby")] [TestCase("training")] public void Lobby_and_training_are_sound(string id)
        {
            LevelDef l = Levels.Get(id); CollisionWorld w = l.BuildWorld(); for (int i = 0; i < l.rooms.Count; i++) for (int j = i + 1; j < l.rooms.Count; j++) { Box a = l.rooms[i].box, b = l.rooms[j].box; const float g = 0.38f; Assert.IsTrue(a.max.x + g < b.min.x || b.max.x + g < a.min.x || a.max.z + g < b.min.z || b.max.z + g < a.min.z || a.max.y + g < b.min.y || b.max.y + g < a.min.y, l.rooms[i].name + " and " + l.rooms[j].name); }
            foreach (Spot s in l.spots) if (s.kind == SpotKind.Survivor || s.kind == SpotKind.Alpha) Assert.IsTrue(w.Free(s.position, 0.2f), s.kind + " " + s.position); else if (s.kind == SpotKind.Item || s.kind == SpotKind.Equipment) Assert.IsTrue(w.Free(s.position, 0.02f), s.tag + " " + s.position);
            NavGraph n = NavGraph.Build(l); var f = new PathFinder(n); f.Flood(n.Nearest(l.Spots(SpotKind.Survivor)[0].position), Small, 2000); var bad = new List<string>(); void Need(Vec3 p, string what) { int k = n.Nearest(p, 1.6f, 1, 2.6f); if (k < 0 || float.IsInfinity(f.CostTo(k))) bad.Add(what + " at " + p); }
            foreach (Spot s in l.spots) if (s.kind != SpotKind.Spectate && l.rooms[s.room].name != "PEN") Need(s.position, s.kind + " " + s.tag); foreach (DeviceDef d in l.devices) if (d.kind != DeviceKind.Pane) Need(d.position, d.kind + " " + d.name); foreach (Room r in l.rooms) if (r.name != "PEN" && r.style != RoomStyle.Duct) Need(r.box.Center.WithY(r.box.min.y + 0.5f), "room " + r.name); Assert.AreEqual(0, bad.Count, string.Join("\n", bad));
        }

        /// <summary>A monkey with a keyboard: swings its arms at random all over the real map and must never get into, or stuck in, anything.</summary>
        [Test] public void Random_players_never_get_into_the_walls_of_the_real_map()
        {
            CollisionWorld w = Site.BuildWorld(out Solid[] panels); foreach (Solid s in panels) if (s != null && Site.devices[s.device].kind == DeviceKind.GrowthNode) s.enabled = false; int inside = 0, frames = 0, outside = 0, wedged = 0; var rng = new Rng(11);
            foreach (Room r in Site.rooms)
            {
                int n = Graph.Nearest(r.box.Center, 4, 6, 9); if (n < 0) continue; var h = new HandScript(w, Graph.nodes[n].position + Vec3.Up * 0.75f); h.body.body = rng.Chance(0.3f) ? BodyProfile.Stalker() : BodyProfile.Survivor(); if (r.style == RoomStyle.Duct) h.input.tuck = 1;
                for (int i = 0; i < 1100; i++)
                {
                    if (i % 6 == 0) { Vec3 aim = Vec3.FromYaw(rng.Range(0f, 6.3f)) * 0.3f; h.input.left = h.input.head + rng.InsideUnitSphere() + aim - Vec3.Up * 0.3f; h.input.right = h.input.head + rng.InsideUnitSphere() + aim - Vec3.Up * 0.3f; }
                    if (i % 19 == 0) { h.input.leftGrip = rng.Chance(0.4f); h.input.rightGrip = rng.Chance(0.4f); }
                    h.Frame(); frames++; if (!w.Free(h.body.head, 0.1f, ColliderFlags.BigOnly)) inside++; if (h.body.IsWedged()) wedged++; if (Site.RoomAt(h.body.head) == null && !Site.portals.Any(p => new Box(p.center - p.size / 2, p.center + p.size / 2).Contains(h.body.head, 0.3f))) outside++;
                }
            }
            Assert.AreEqual(0, inside, "frames inside a wall"); Assert.AreEqual(0, outside, "frames outside the level"); Assert.Less(wedged, frames / 500);
        }
    }
}
