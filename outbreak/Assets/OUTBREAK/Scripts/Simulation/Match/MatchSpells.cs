using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// Spells, as the host sees them. A staff says which spell and which way; whom it meets, whom it holds and what it stops is decided here. None of
    /// them reaches through a wall.
    /// </summary>
    public sealed partial class Match
    {
        sealed class Bolt_ { public Vec3 from, dir, to; public int by, target, i; public float age, takes; }
        readonly List<Bolt_> bolts = new List<Bolt_>();

        void Cast(Actor a, int hand, Item it, Vec3 from, Vec3 dir)
        {
            Spell s = (Spell)Mathx.Clamp(it.mode, 0, SpellInfo.Count - 1); SpellInfo k = SpellInfo.Of(s); if (time < it.beat) return; if (it.charge < k.cost) { it.beat = time + 0.3f; Say(EventKind.Dry, a.index, it.index, from, it.charge, (int)it.kind); return; }
            it.beat = time + k.rest; it.charge = (byte)(it.charge - k.cost); report.Use(k.name); float yaw = (float)Math.Atan2(dir.x, dir.z), pitch = (float)Math.Asin(Mathx.Clamp(dir.y, -1, 1)); Actor v = s == Spell.Missiles || s == Spell.Chains ? Aimed(from, dir, k.reach, s == Spell.Chains ? 0.36f : 0.24f) : null;
            Say(EventKind.SpellCast, a.index, v?.index ?? -1, from, yaw, SpellInfo.Pack(s, pitch)); MakeNoise(from, s == Spell.Barrier || s == Spell.Hands ? 12 : 22, a.index);
            switch (s)
            {
                case Spell.Missiles: { Vec3 to = v != null ? v.pose.Chest : Ahead(from, dir, k.reach); for (int i = 0; i < SpellInfo.Missiles; i++) bolts.Add(new Bolt_ { from = from, dir = dir, to = to, by = a.index, target = v?.index ?? -1, i = i, takes = SpellInfo.Flight(from, to, i) }); break; }
                case Spell.Chains: Leap(a, from, dir, v, k); break;
                case Spell.Barrier: foreach (Hazard h in state.hazards) if (h.kind == HazardKind.Ward && h.owner == a.index) h.timer = 0.05f; AddHazard(HazardKind.Ward, Floor(a.pose.head), k.radius, k.lasts, a.index); break;
                default: AddHazard(s == Spell.Vortex ? HazardKind.Vortex : HazardKind.Grasp, Floor(Ahead(from, dir, k.reach)), k.radius, k.lasts, a.index); break;
            }
        }

        /// <summary>The creature nearest to the way one points, if it can be seen from there.</summary>
        Actor Aimed(Vec3 from, Vec3 dir, float reach, float wide)
        {
            Actor best = null; float top = 0; foreach (Actor v in state.actors) { if (!v.Up || !v.Infected) continue; Vec3 d = v.pose.Chest - from; float l = d.Length; if (l > reach || l < 0.01f) continue; float off = (float)Math.Acos(Mathx.Clamp(Vec3.Dot(d / l, dir), -1, 1)); float room = wide + 0.35f / Math.Max(l, 0.6f); if (off > room || Blocked(from, v.pose.Chest)) continue; float k = (1 - off / room) * 2 + 1 - l / reach; if (best == null || k > top) { top = k; best = v; } } return best;
        }
        /// <summary>The first thing in the way, or the end of the reach.</summary>
        Vec3 Ahead(Vec3 from, Vec3 dir, float reach)
        {
            Vec3 to = from + dir * reach; if (W.SphereCast(from, to, 0.08f, out Hit h, ColliderFlags.Minor)) to = h.position + h.normal * 0.12f - dir * 0.05f; Actor near = null; float d = Vec3.Distance(from, to); foreach (Actor v in state.actors) if (v.Up && v.Infected && Hitbox.Meets(from, to, 0.25f, v, v.pose, out _, out Vec3 p) && Vec3.Distance(from, p) < d) { d = Vec3.Distance(from, p); near = v; } return near != null ? near.pose.Chest : to;
        }
        /// <summary>The floor below a place, a hand above it.</summary>
        Vec3 Floor(Vec3 at) => W.SphereCast(at, at + Vec3.Down * 6, 0.05f, out Hit h, ColliderFlags.Minor) ? h.position + Vec3.Up * 0.04f : at;

        void StepBolts(float dt)
        {
            for (int i = bolts.Count - 1; i >= 0; i--)
            {
                Bolt_ b = bolts[i]; b.age += dt; if (b.target >= 0 && state.actors[b.target].Up && state.actors[b.target].Infected) { Vec3 to = state.actors[b.target].pose.Chest; if (Vec3.Distance(to, b.to) < 9 * dt + 0.6f) b.to = to; } if (b.age < b.takes) continue; bolts.RemoveAt(i);
                Actor a = state.actors[b.by], v = b.target >= 0 ? state.actors[b.target] : null; Vec3 last = SpellInfo.Bow(b.from, b.dir, b.to, b.i, 0.8f), way = (b.to - last).Normalized; if (v != null && (!v.Up || !v.Infected || Vec3.Distance(v.pose.Chest, b.to) > 0.7f || Blocked(b.from, b.to))) v = null;
                Say(EventKind.SpellHit, b.by, v?.index ?? -1, b.to, b.i, (int)Spell.Missiles); MakeNoise(b.to, 9, -1, true); if (v != null) Wound(v, a, Harm.Pulse, 15, 13, HitZone.Body, b.to, way);
            }
        }

        /// <summary>From the staff to the first, and from there to whoever stands near enough, each time a little weaker.</summary>
        void Leap(Actor a, Vec3 from, Vec3 dir, Actor v, SpellInfo k)
        {
            if (v == null) { Vec3 to = Ahead(from, dir, k.reach); Say(EventKind.SpellHit, a.index, -1, to, -1, (int)Spell.Chains); MakeNoise(to, 14, -1, true); return; }
            var hit = new HashSet<int>(); Vec3 at = from; float amount = 27; int before = -1; for (int i = 0; i <= SpellInfo.Jumps && v != null; i++)
            {
                hit.Add(v.index); Vec3 to = v.pose.Chest; Say(EventKind.SpellHit, a.index, v.index, to, before, (int)Spell.Chains); Wound(v, a, Harm.Shock, amount, 34, HitZone.Body, to, (to - at).Normalized); amount *= 0.72f; at = to; before = v.index; Actor next = null; float near = k.radius;
                foreach (Actor o in state.actors) { if (!o.Up || !o.Infected || hit.Contains(o.index)) continue; float d = Vec3.Distance(o.pose.Chest, at); if (d < near && !Blocked(at, o.pose.Chest)) { near = d; next = o; } } v = next;
            }
        }

        /// <summary>Whirl, hands and barrier, as long as they last.</summary>
        void StepSpell(Hazard h, float dt, bool beat)
        {
            Actor by = h.owner >= 0 ? state.actors[h.owner] : null; if (beat) h.beat = 0.25f; Vec3 mid = h.position + Vec3.Up * 0.9f; foreach (Actor v in state.actors)
            {
                if (!v.Up || !v.Infected) continue; Vec3 d = v.pose.Chest - h.position; float flat = d.Flat.Length, size = v.Size; if (d.y < -1.2f || d.y > 2.8f) continue; bool heavy = v.creature == Creature.Brute || v.creature == Creature.Warden || v.creature == Creature.Origin; HunterBrain mind = brains[v.index] as HunterBrain;
                switch (h.kind)
                {
                    case HazardKind.Vortex: if (flat > h.radius * 1.7f || Blocked(mid, v.pose.Chest)) break; v.slow = Math.Max(v.slow, 1); if (!beat) break; if (flat > 0.5f) mind?.body.Shove(d.Flat.Normalized * -(heavy ? 0.12f : 0.42f)); if (flat < h.radius) { bool hot = (int)(h.timer * 2) % 2 == 0; Wound(v, by, hot ? Harm.Fire : Harm.Chem, 3.4f, 5, HitZone.Body, v.pose.Chest, Vec3.Zero); if (hot && v.Up) Ignite(v, by, 1.2f); else v.slow = Math.Max(v.slow, 2.5f); } break;
                    case HazardKind.Grasp: if (flat > h.radius || d.y > 1.9f) break; v.slow = Math.Max(v.slow, 1.5f); if (!beat) break; Wound(v, by, Harm.Pulse, 1.6f, 4, HitZone.Legs, v.pose.Chest, Vec3.Zero); if (v.Up && !heavy) { if (v.act == Act.None && v.immune <= 0) { Stun(v, 1.5f, by); if (v.act == Act.Stunned) Say(EventKind.SpellHit, h.owner, v.index, v.pose.Chest, h.index, (int)Spell.Hands); } } break;
                    case HazardKind.Ward: if (flat > h.radius + 0.35f * size) break; if (v.act == Act.Pounce || v.act == Act.Charge) { v.act = Act.None; Stun(v, 1.2f, by); } v.slow = Math.Max(v.slow, 0.6f); if (!beat) break; Vec3 away = flat > 0.05f ? d.Flat.Normalized : v.pose.headRot.Forward.Flat.Normalized * -1; mind?.body.Shove(away * (heavy ? 0.45f : 0.9f)); Say(EventKind.SpellHit, h.owner, v.index, h.position + away * h.radius + Vec3.Up * 0.9f, h.index, (int)Spell.Barrier); if (heavy) h.timer -= 0.35f; if (mind == null) Stun(v, 0.6f, by); break;
                }
            }
        }
        /// <summary>The whirl does not just stop: fire and ice meet.</summary>
        void EndSpell(Hazard h)
        {
            Say(EventKind.SpellOver, h.owner, h.index, h.position, h.radius, (int)h.kind); if (h.kind != HazardKind.Vortex) return; Vec3 at = h.position + Vec3.Up * 0.9f; MakeNoise(at, 34, -1); Actor by = h.owner >= 0 ? state.actors[h.owner] : null;
            foreach (Actor v in state.actors) if (v.Up && v.Infected) { float d = Vec3.Distance(v.pose.Chest, at); if (d < h.radius * 1.3f && !Blocked(at, v.pose.Chest)) Wound(v, by, Harm.Crush, Mathx.Lerp(34, 14, d / (h.radius * 1.3f)), 46, HitZone.Body, v.pose.Chest, (v.pose.Chest - at).Normalized); }
        }
        /// <summary>Whether a barrier stands between the two.</summary>
        bool Warded(Actor v, Actor by) { foreach (Hazard h in state.hazards) if (h.kind == HazardKind.Ward && Vec3.Distance(v.pose.Chest, h.position + Vec3.Up * 0.6f) < h.radius + 0.1f && (by == null || Vec3.FlatDistance(by.pose.head, h.position) > h.radius * 0.6f)) return true; return false; }

        /// <summary>What was used comes back, slowly, as long as the staff is held.</summary>
        /// <summary>A staff is bound to whoever carries it: let go, thrown or lost in a fall, it is back at the belt at once. Only when weapons hang at both hips does it fall like anything else.</summary>
        bool Returns(Actor a, int hand, Item it)
        {
            int s = !a.Survivor ? -1 : a.hip[1].kind == ItemKind.None ? 1 : a.hip[0].kind == ItemKind.None ? 0 : -1; if (s < 0) return false; a.hip[s] = (ItemKind.Staff, it.charge); hung[a.index, s] = it.mode; Say(EventKind.Stowed, a.index, s, a.pose.Hand(hand), 1, (int)ItemKind.Staff); Vanish(it); return true;
        }
        /// <summary>Which spell a staff at the belt was turned to, and how long until it has gathered a little more.</summary>
        readonly byte[,] hung = new byte[MatchState.Players, 2]; readonly float[] gathers = new float[MatchState.Players]; void Recovers(Actor a, float dt) { if ((gathers[a.index] -= dt) > 0) return; gathers[a.index] = 0.125f; for (int s = 0; s < 2; s++) if (a.hip[s].kind == ItemKind.Staff && a.hip[s].charge < 100) a.hip[s].charge++; }
        void StepStaff(Item it, float dt) { it.timer -= dt; if (it.timer > 0) return; it.timer = 0.125f; if (it.charge < 100) it.charge++; }
    }
}
