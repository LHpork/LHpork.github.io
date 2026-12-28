using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>What can be met on a depth besides the hunters: something behind glass that guards what is worth having, and a corridor with two ends.</summary>
    public sealed partial class Expedition
    {
        // ---- behind glass

        int caged = -1; Actor inmate; float seenGlass; public Actor Inmate => inmate; public int CagedIn => caged;
        /// <summary>A room with a window that nobody has to go into. What stands there does nothing until somebody comes in, and what lies at its feet can be seen from outside.</summary>
        void Cage(int start, int end)
        {
            var may = new List<int>(); foreach (DeviceDef d in level.devices) if (d.kind == DeviceKind.Pane) foreach (int r in new[] { d.room, d.room2 }) if (r >= 0 && rooms.Contains(r) && r != Nav.nodes[start].room && r != Nav.nodes[end].room && !may.Contains(r)) may.Add(r); rng.Shuffle(may); int all = open.Count;
            foreach (int r in may)
            {
                var ways = new List<DeviceNow>(); foreach (DeviceDef d in level.devices) if ((d.room == r || d.room2 == r) && (d.kind == DeviceKind.Door || d.kind == DeviceKind.Shutter)) ways.Add(S.devices[d.id]); if (ways.Count == 0) continue; int own = 0, spot = -1; float mid = 1e9f; foreach (int i in open) if (Nav.nodes[i].room == r) { own++; float x = Vec3.FlatDistance(Nav.nodes[i].position, level.rooms[r].box.Center) + (Nav.nodes[i].headroom < 1.7f ? 9 : 0); if (x < mid) { mid = x; spot = i; } } if (spot < 0 || mid > 8 || own < 8) continue;
                var was = new List<bool>(); foreach (DeviceNow n in ways) { was.Add(n.Has(DeviceFlags.Locked)); n.Set(DeviceFlags.Locked, true); n.value = 0; } Reachable(start); bool fine = !float.IsInfinity(paths.CostTo(end)) && open.Count >= (all - own) * 0.985f; bool cut = !open.Contains(spot); for (int i = 0; i < ways.Count; i++) ways[i].Set(DeviceFlags.Locked, was[i]); Reachable(start); if (!fine || !cut) { foreach (DeviceNow n in ways) if (!n.Has(DeviceFlags.Locked)) n.value = 1; continue; }
                Creature c = Array.IndexOf(sector.kinds, Creature.Brute) >= 0 && rng.Chance(0.5f) ? Creature.Brute : rng.Chance(0.5f) ? Creature.Stalker : Creature.Howler; Vec3 at = Nav.nodes[spot].position; Actor a = Release(c, at, rng.Range(0, 6.2f), true, contract.depth >= 3 && c != Creature.Brute ? c == Creature.Stalker ? Variant.Lurker : Variant.Mimic : Variant.None); if (a == null) return; inmate = a; caged = r; Brain(a).stares = true;
                ItemKind[] worth = { contract.depth >= 3 ? ItemKind.Pulser : ItemKind.BoltGun, ItemKind.Bolts, ItemKind.Medkit, ItemKind.MatCells, ItemKind.MatParts, ItemKind.Serum }; int n0 = 0; Nav.Around(at, 1.8f, 0.5f, 1, near_); foreach (int i in near_) { if (n0 >= worth.Length || Nav.nodes[i].room != r || Vec3.Distance(Nav.nodes[i].position, at) < 0.5f || rng.Chance(0.4f)) continue; m.Spawn(worth[n0], Nav.nodes[i].position + Vec3.Up * 0.1f, rng.Range(0, 6f), Match.Charges(worth[n0])); n0++; } return;
            }
        }
        readonly List<int> near_ = new List<int>();
        void Caged(float dt)
        {
            if (inmate == null) return; HunterBrain h = Brain(inmate); if (h == null || !inmate.Up) { inmate = null; return; } if (!h.passive) { Loose(); return; }
            if (seenGlass >= 0 && Sees(inmate.pose.head)) { seenGlass += dt; if (seenGlass > 0.8f) { seenGlass = -1; News("Something stands behind the glass. It has not moved.", "warn"); } }
            bool wakes = level.RoomAt(me.pose.head)?.id == caged; foreach (Noise n in m.noises) if (m.time - n.time < 0.2f && n.radius > 13 && Vec3.Distance(n.position, inmate.pose.head) < 7) wakes = true; foreach (DeviceDef d in level.devices) if (d.kind == DeviceKind.Pane && (d.room == caged || d.room2 == caged) && S.devices[d.id].Has(DeviceFlags.Broken)) wakes = true; if (!wakes) { woke = 0; return; }
            // it lets one come in a few steps; then it has made up its mind
            if (woke == 0) Sound("groan", inmate.pose.head, 0.5f, 20, 0.8f); if ((woke += dt) > 2.4f || Vec3.Distance(inmate.pose.head, me.pose.head) < 1.9f) { h.Set(me); Loose(); }
        }
        float woke;
        void Loose() { if (inmate == null) return; director.Adopt(inmate, sector.rooms).once = true; inmate = null; caged = -1; }

        // ---- from two sides

        float pincerIn = 50; int pincers; Actor ahead, behind; Vec3 stand; float pinned; public bool Pinned => ahead != null;
        /// <summary>One stands in the way and only looks. The other one can be heard coming up behind. There is always a third way: a side room, a place to hide, or through.</summary>
        void Pincer(float dt)
        {
            if (ahead != null) { Pin(dt); return; } if (!contract.Pincers || pincers > 0 || (pincerIn -= dt) > 0) return; pincerIn = 1.5f; if (director.Dread > Dread.Unease || director.Relief || me.life != Life.Active || contract.Extra == Bonus.Unseen) return; int free = 0; foreach (Actor o in m.Actors) if (!o.used) free++; if (free < 3) return;
            Vec3 e = me.pose.head, look = me.pose.headRot.Forward.Flat.Normalized; int from = Nav.Nearest(e, 2, 1.6f, 3); if (from < 0) return; paths.Flood(from, legs, 34); int front = -1, side = -1, back_ = -1; float top = -1; bool third = false;
            foreach (int i in open) { NavNode n = Nav.nodes[i]; float c = paths.CostTo(i); if (float.IsInfinity(c) || c < 9 || c > 18 || n.headroom < 1.7f || n.room == caged) continue; Vec3 d = n.position + Vec3.Up - e; if (Vec3.Dot(d.Flat.Normalized, look) < 0.8f || Math.Abs(d.y) > 1.6f || !m.place.world.CanSee(e, n.position + Vec3.Up)) continue; if (c > top) { top = c; front = i; } } if (front < 0) return;
            float best = 9; foreach (int i in open) { NavNode n = Nav.nodes[i]; float c = paths.CostTo(i); if (float.IsInfinity(c) || n.headroom < 1.7f || n.room == caged) continue; Vec3 p = n.position + Vec3.Up; if (c > 6 && Covered(p)) { float x = Vec3.Distance(n.position, Nav.nodes[front].position); if (x < best && x > 1.5f) { best = x; side = i; } if (back_ < 0 && c > 14 && c < 30 && Vec3.Dot((p - e).Flat.Normalized, look) < -0.2f && Vec3.Distance(p, Nav.nodes[front].position) > 16) back_ = i; } if (c < 12 && n.room != Nav.nodes[front].room && n.room != Nav.nodes[from].room) third = true; }
            foreach (Spot s in level.spots) if (s.kind == SpotKind.Hide && Vec3.Distance(s.position, e) < 9) third = true; if (side < 0 || back_ < 0 || !third) return;
            ahead = Release(Creature.Stalker, Nav.nodes[side].position); behind = Release(Creature.Brute, Nav.nodes[back_].position); HunterBrain h = Brain(ahead), b = Brain(behind); if (h == null || b == null) { Remove(ahead); Remove(behind); ahead = behind = null; return; } pincers++; pinned = 0; stand = Nav.nodes[front].position; h.Send(stand, 1.5f, () => h.passive = true); h.stares = true; Sound("groan", behind.pose.head, 1, 50, 0.6f); b.Nudge(e); director.least = Dread.Threat;
        }
        /// <summary>Hidden from head to foot, with a little room on either side: a step to the left does not show it.</summary>
        bool Covered(Vec3 p) { for (int k = 0; k < 8; k++) if (!Hidden(p + Vec3.Up * (0.7f - k * 0.165f))) return false; if (!Hidden(p + Vec3.Down * 0.38f)) return false; for (int k = 0; k < 4; k++) { Vec3 q = p + Vec3.FromYaw(k * Mathx.Pi / 2) * 0.3f + Vec3.Down * 0.1f; if (m.place.world.CanSee(p, q) && !Hidden(q)) return false; } return true; }
        void Pin(float dt)
        {
            pinned += dt; HunterBrain h = Brain(ahead), b = Brain(behind); bool over = pinned > 45 || h == null || !ahead.Up || b == null || !behind.Up; if (h != null && ahead.Up && (h.passive || h.OnErrand)) { float d = Vec3.Distance(ahead.pose.head, me.pose.head); if (d < 4.2f) { h.passive = false; h.Set(me); over = true; } }
            if (b != null && behind.Up && pinned > 3 && pinned % 9 < dt && b.State < HunterState.Chase) b.Nudge(me.pose.head); if (!over) return;
            director.least = Dread.Calm; if (h != null && ahead.Up) { h.passive = false; h.stares = false; director.Adopt(ahead, sector.rooms).once = true; if (h.State < HunterState.Chase) h.Leave(me.pose.head, 25); } if (b != null && behind.Up) director.Adopt(behind, sector.rooms).once = true; ahead = behind = null;
        }
    }
}
