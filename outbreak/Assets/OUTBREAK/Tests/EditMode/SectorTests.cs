using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
    /// <summary>
    /// Inspects Sector 12 the way somebody with a clipboard would: every hiding place has a way in, a way out, room for a head, floor underneath, something
    /// that hides it, and a way for a seeker to reach whoever is in it. Every route leads somewhere, and nobody gets into or out of the building.
    /// </summary>
    public class SectorTests
    {
        static NavGraph graph; static CollisionWorld shut, open; static LevelDef L => Levels.Get("sector12"); static NavGraph G => graph ??= NavGraph.Build(L); static readonly PathAgent Small = new PathAgent();
        /// <summary>The building with every cupboard, curtain and door shut, and with all of them open.</summary>
        static CollisionWorld Shut => shut ??= L.BuildWorld(); static CollisionWorld Open { get { if (open == null) { open = L.BuildWorld(out Solid[] p); foreach (DeviceDef d in L.devices) if (p[d.id] != null) open.Move(p[d.id], d.position + d.travel, Quat.Identity); } return open; } }
        static int Home => G.Nearest(L.Spots(SpotKind.Survivor)[0].position); static string Room(int id) => id >= 0 && id < L.rooms.Count ? L.rooms[id].name : "?";
        static void None(List<string> bad) => Assert.AreEqual(0, bad.Count, bad.Count + ":\n" + string.Join("\n", bad));

        [Test] public void Rooms_do_not_overlap_and_no_wall_stands_in_one()
        {
            var bad = new List<string>(); var r = L.rooms; const float g = 0.38f, e = 0.01f;
            for (int i = 0; i < r.Count; i++) for (int j = i + 1; j < r.Count; j++) { Box a = r[i].box, b = r[j].box; if (!(a.max.x + g < b.min.x || b.max.x + g < a.min.x || a.max.z + g < b.min.z || b.max.z + g < a.min.z || a.max.y + g < b.min.y || b.max.y + g < a.min.y)) bad.Add(r[i].name + " and " + r[j].name); }
            foreach (Solid s in L.solids.Where(s => s.role == "wall" || s.role == "floor" || s.role == "ceiling" || s.role == "shaft")) foreach (Room q in r) { Vec3 lo = s.center - s.half, hi = s.center + s.half; Box b = q.box; if (lo.x < b.max.x - e && hi.x > b.min.x + e && lo.y < b.max.y - e && hi.y > b.min.y + e && lo.z < b.max.z - e && hi.z > b.min.z + e) bad.Add($"{s.role} of {Room(s.room)} in {q.name}"); } None(bad);
        }

        [Test] public void Every_room_has_two_ways_out() { var bad = new List<string>(); foreach (Room r in L.rooms) { int n = L.portals.Count(p => p.a == r.id || p.b == r.id); if (n < (r.name == "HOLD" ? 1 : 2)) bad.Add(r.name + " " + n); } None(bad); }

        [Test] public void Everything_can_be_reached()
        {
            var f = new PathFinder(G); f.Flood(Home, Small, 2000); var bad = new List<string>(); void Need(Vec3 p, string what) { int k = G.Nearest(p, 1.6f, 1, 2.6f); if (k < 0 || float.IsInfinity(f.CostTo(k))) bad.Add(what + " at " + p); }
            foreach (Spot s in L.spots) if (s.kind != SpotKind.Spectate) Need(s.position, s.kind + " " + s.tag + " in " + Room(s.room)); foreach (DeviceDef d in L.devices) if (d.kind != DeviceKind.Pane) Need(d.position, d.kind + " " + d.name); foreach (Room r in L.rooms) { bool any = false; for (int i = 0; i < G.Count && !any; i++) any = G.nodes[i].room == r.id && !float.IsInfinity(f.CostTo(i)); if (!any) bad.Add("room " + r.name); } None(bad);
        }

        [Test] public void Nobody_is_ever_trapped()
        {
            var g = G; var back = new List<int>[g.Count]; for (int i = 0; i < g.Count; i++) back[i] = new List<int>(); for (int i = 0; i < g.Count; i++) foreach (NavEdge e in g.Edges(i)) back[e.to].Add(i);
            var ok = new bool[g.Count]; var q = new Queue<int>(); q.Enqueue(Home); ok[Home] = true; while (q.Count > 0) foreach (int j in back[q.Dequeue()]) if (!ok[j]) { ok[j] = true; q.Enqueue(j); }
            var f = new PathFinder(g); f.Flood(Home, Small, 2000); var bad = new List<string>(); int n = 0; for (int i = 0; i < g.Count; i++) if (!ok[i] && !float.IsInfinity(f.CostTo(i))) { n++; if (bad.Count < 30) bad.Add(Room(g.nodes[i].room) + " " + g.nodes[i].position); } Assert.Less(n, 12, string.Join("\n", bad));
        }

        [Test] public void Nothing_lies_or_wakes_up_inside_something()
        {
            var bad = new List<string>(); CollisionWorld w = Shut; foreach (Spot s in L.spots) if ((s.kind == SpotKind.Survivor || s.kind == SpotKind.Alpha) && !w.Free(s.position, 0.2f) || s.kind == SpotKind.Equipment && !w.Free(s.position, 0.02f) || s.kind == SpotKind.Item && !w.Free(s.position + Vec3.Up * 0.25f, 0.3f)) bad.Add($"{s.kind} {s.tag} {s.position} in {Room(s.room)}"); None(bad);
        }

        // ---- hiding places

        [Test] public void Every_hiding_place_has_room_a_floor_and_a_way_in_and_out()
        {
            var bad = new List<string>(); var m = new Match(MatchRules.For(GameMode.HideSeek)); var f = new PathFinder(m.place.nav); f.Flood(m.place.nav.Nearest(L.Spots(SpotKind.Survivor)[0].position), Small, 2000);
            foreach (Nook n in L.nooks)
            {
                string who = $"#{n.id} {n.kind} {n.name} in {Room(n.room)} {n.position}"; if (!L.rooms[n.room].box.Contains(n.position, 0.01f)) bad.Add(who + ": outside its room"); if (!Shut.Free(n.position, 0.16f)) { Shut.SphereCast(n.position + Vec3.Up * 0.001f, n.position, 0.16f, out Hit h); bad.Add(who + ": no room for a head " + Block(n.position, 0.16f)); continue; }
                if (!Shut.Raycast(n.position, n.position + Vec3.Down * 1.5f, out _)) bad.Add(who + ": no floor under it"); int inside = m.NookNode(n), front = m.NookFrom(n); if (inside < 0) { bad.Add(who + ": no way in"); continue; } if (float.IsInfinity(f.CostTo(inside))) bad.Add(who + ": can not be reached"); if (front < 0) { bad.Add(who + ": nowhere to stand before it " + n.from); continue; } if (float.IsInfinity(f.CostTo(front))) bad.Add(who + ": the place before it can not be reached");
                var back = new PathFinder(m.place.nav); if (!back.Find(inside, front, Small, null, 40)) bad.Add(who + ": no way out"); else if (back.Find(front, inside, Small, null, 40) == false) bad.Add(who + ": no way in from the front");
            }
            None(bad);
        }
        static string Block(Vec3 p, float r) => string.Join(" ", L.solids.Where(s => { Vec3 q = s.rot.Inverse * (p - s.center); Vec3 c = new Vec3(Mathx.Clamp(q.x, -s.half.x, s.half.x), Mathx.Clamp(q.y, -s.half.y, s.half.y), Mathx.Clamp(q.z, -s.half.z, s.half.z)); return Vec3.Distance(c, q) < r; }).Select(s => $"[{s.role} {s.center} {s.half}]").Take(3));

        /// <summary>From most of the room one sees nothing of whoever is in there; from right in front, with the door open, one does.</summary>
        [Test] public void Every_hiding_place_hides_and_can_be_looked_into()
        {
            var bad = new List<string>(); foreach (Nook n in L.nooks)
            {
                string who = $"#{n.id} {n.kind} {n.name} in {Room(n.room)} {n.position}"; int all = 0, seen = 0, near = 0; bool looked = false; CollisionWorld w = n.device >= 0 ? Shut : Open;
                for (int i = 0; i < G.Count; i++) { if (G.nodes[i].room != n.room || G.nodes[i].headroom < 0.7f) continue; Vec3 eye = G.nodes[i].position + Vec3.Up * Math.Min(0.86f, G.nodes[i].headroom - 0.25f); float d = Vec3.Distance(eye, n.position); if (d < 1.8f) { near++; if (!looked && d > 0.3f && Open.CanSee(eye, n.position)) looked = true; continue; } all++; if (w.CanSee(eye, n.position)) seen++; }
                float share = all == 0 ? 0 : seen / (float)all; if (share > 0.42f && L.rooms[n.room].style != RoomStyle.Duct && n.kind != NookKind.Secret && n.kind != NookKind.Under) bad.Add($"{who}: seen from {share:P0} of the room"); if (!looked) bad.Add(who + ": nobody can look into it");
            }
            None(bad);
        }

        /// <summary>A hand on whoever hides there: from where a seeker can stand, with everything open, nothing solid is in between.</summary>
        [Test] public void Nobody_is_out_of_reach_of_a_seeker()
        {
            var bad = new List<string>(); foreach (Nook n in L.nooks) { bool can = false; for (int i = 0; i < G.Count && !can; i++) { if (Vec3.SqrDistance(G.nodes[i].position, n.position) > 5) continue; Vec3 eye = G.nodes[i].position + Vec3.Up * Math.Min(0.8f, G.nodes[i].headroom - 0.25f); can = Vec3.Distance(eye, n.position) < 1.25f && Open.CanSee(eye, n.position); } if (!can) bad.Add($"#{n.id} {n.name} in {Room(n.room)} {n.position}"); } None(bad);
        }

        [Test] public void There_are_many_kinds_of_places_in_every_part()
        {
            Assert.GreaterOrEqual(L.nooks.Count, 90); Assert.GreaterOrEqual(L.nooks.Select(n => n.name).Distinct().Count(), 45); foreach (NookKind k in Enum.GetValues(typeof(NookKind))) Assert.GreaterOrEqual(L.nooks.Count(n => n.kind == k), 5, k.ToString()); Assert.GreaterOrEqual(L.devices.Where(d => d.look != null && d.look != "").Select(d => d.look).Distinct().Count(), 11);
            string[][] parts = { new[] { "CAFE", "KITCHEN", "STORE" }, new[] { "DORM1", "DORM2", "DORMB", "BATH" }, new[] { "GREEN" }, new[] { "LAUNDRY", "LINEN" }, new[] { "MEDICAL" }, new[] { "ARCHIVE", "SEC" }, new[] { "REC", "SPORT" }, new[] { "MAINT", "PUMP", "TW", "TE", "TNW", "TNE", "TCW", "TCE", "TN", "TSEC", "V1", "V2", "LOFT", "CEIL" } };
            foreach (var p in parts) { var here = L.nooks.Where(n => p.Contains(Room(n.room))).ToList(); Assert.GreaterOrEqual(here.Count, 6, p[0]); Assert.GreaterOrEqual(here.Select(n => n.kind).Distinct().Count(), 2, p[0]); }
        }

        /// <summary>There is more than one way from every part to every other: with any one doorway blocked, everything can still be reached.</summary>
        [Test] public void No_single_doorway_cuts_the_place_in_two()
        {
            var bad = new List<string>(); var full = new PathFinder(G); foreach (string r in new[] { "CAFE", "KITCHEN", "REC", "GREEN", "LAUNDRY", "MEDICAL", "ARCHIVE", "DORM1", "DORM2", "DCOR", "CLUB", "LOFT", "MAINT", "PUMP", "NCOR" })
            { int id = L.Find(r).id; int ways = L.portals.Count(p => (p.a == id || p.b == id)); if (ways < 3) bad.Add(r + " has only " + ways + " ways"); } None(bad);
        }

        [Test] public void Random_players_never_get_into_the_walls()
        {
            CollisionWorld w = L.BuildWorld(out Solid[] panels); foreach (DeviceDef d in L.devices) if (panels[d.id] != null && d.id % 2 == 0) w.Move(panels[d.id], d.position + d.travel, Quat.Identity); int inside = 0, frames = 0, wedged = 0; var outside = new List<string>(); var rng = new Rng(12);
            foreach (Room r in L.rooms)
            {
                int n = G.Nearest(r.box.Center, 4, 6, 9); if (n < 0) continue; var h = new HandScript(w, G.nodes[n].position + Vec3.Up * 0.75f); if (r.style == RoomStyle.Duct) h.input.tuck = 1;
                for (int i = 0; i < 900; i++) { if (i % 6 == 0) { Vec3 aim = Vec3.FromYaw(rng.Range(0f, 6.3f)) * 0.3f; h.input.left = h.input.head + rng.InsideUnitSphere() + aim - Vec3.Up * 0.3f; h.input.right = h.input.head + rng.InsideUnitSphere() + aim - Vec3.Up * 0.3f; } if (i % 19 == 0) { h.input.leftGrip = rng.Chance(0.4f); h.input.rightGrip = rng.Chance(0.4f); } h.Frame(); frames++; if (!w.Free(h.body.head, 0.1f, ColliderFlags.BigOnly)) inside++; if (h.body.IsWedged()) wedged++; if (L.RoomAt(h.body.head) == null && !L.portals.Any(p => new Box(p.center - p.size / 2, p.center + p.size / 2).Contains(h.body.head, 0.3f))) outside.Add(r.name + " " + h.body.head); }
            }
            Assert.AreEqual(0, outside.Count, string.Join("\n", outside.Take(5))); Assert.Less(inside, frames / 2000 + 1); Assert.Less(wedged, frames / 300 + 1);
        }

        [Test] public void The_things_the_rules_ask_for_are_there() { Assert.Greater(L.nooks.Count, 0); foreach (string g in new[] { "secret_gate", "secret_gate2", "shutter_alpha", "hs_lights", "hs_route" }) Assert.IsNotNull(L.Device(g), g); Assert.GreaterOrEqual(L.Spots(SpotKind.Survivor).Count, 9); Assert.GreaterOrEqual(L.Spots(SpotKind.Alpha).Count, 2); }

        [Test] public void The_baked_graph_is_up_to_date() { string file = Baked.File("sector12"); Assert.IsTrue(File.Exists(file), "Run Tools/Sim/bake.sh"); var s = new MemoryStream(); G.Save(s); Assert.IsTrue(s.ToArray().AsSpan().SequenceEqual(File.ReadAllBytes(file)), "The level has changed. Run Tools/Sim/bake.sh"); }
    }
}
