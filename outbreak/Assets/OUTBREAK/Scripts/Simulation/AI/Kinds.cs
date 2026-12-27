using System;

namespace Outbreak.Simulation
{
    /// <summary>How the kinds that go their own way live. Everything here comes before the ordinary patrol; once they hunt, they hunt like the creature they go back to, with a few differences.</summary>
    public sealed partial class HunterBrain
    {
        Variant Kin => me.Kin; float denTime, luredAt, born = -1; int lures, den = -1; Vec3 lastDen = new Vec3(-999, 0, 0);
        /// <summary>Where it lies in wait, or null.</summary>
        public Vec3? Den => den >= 0 && !body.Moving && State == HunterState.Patrol ? Nav.nodes[den].position : (Vec3?)null; public int Lures => lures;

        /// <summary>What shows and what is done whatever else goes on.</summary>
        void Kind_(float dt)
        {
            if (born < 0) born = now; switch (Kin)
            {
                case Variant.Crawler: body.headLow = true; break;
                case Variant.Spawn: body.headLow = true; if (now - born > 40) m.Die(me, null, Harm.Chem); break;
                case Variant.Lurker: if (den >= 0 && !body.Moving) body.headLow = true; if ((me.flashed > 0 || me.burn > 0) && State != HunterState.Retreat) { lastDen = me.pose.head; den = -1; Vec3 from = me.pose.head; foreach (Item i in S.items) if (i.active && i.kind == ItemKind.Flare && Vec3.Distance(i.position, me.pose.head) < 6) from = i.position; Escape(from, 5); } break;
            }
        }

        /// <summary>Its own way of passing the time. True if there is one.</summary>
        bool Own(float dt)
        {
            switch (Kin)
            {
                case Variant.Lurker:
                    // It takes a dark corner that somebody will come past, folds itself up, and stays there for as long as it takes.
                    if (den < 0) { den = Corner(7, 22, true); denTime = 0; if (den < 0) return false; }
                    if (GoTo(den, Fast * 0.5f, 6) || Lost) { if (Lost) { Miss(); return true; } body.speed = 0; body.look = null; denTime += dt; me.still = Math.Max(me.still, 2); if (denTime > 75 && Solo != null && Solo.Hidden(me.pose.head)) { lastDen = me.pose.head; den = -1; } }
                    return true;
                case Variant.Mimic:
                    // It sits where it cannot be seen and says things. Whoever looks for the voice finds it.
                    if (Solo == null) return false; Vec3 p = Solo.me.pose.head; if (den < 0) { den = Corner(8, 20, false); lures = 0; luredAt = now + 3; if (den < 0) return false; }
                    if (!GoTo(den, Fast * 0.6f, 6) && !Lost) return true; if (Lost) { Miss(); return true; } body.speed = 0; body.look = p; float d = Vec3.Distance(p, me.pose.head);
                    if (now > luredAt && d < 26 && d > 3) { luredAt = now + rng.Range(7f, 13f); lures++; Solo.Lure(me.pose.head, lures); }
                    if (lures > 5 && Solo.Hidden(me.pose.head)) { lastDen = me.pose.head; den = -1; } else if (d > 5 && d < 16 && Solo.Sees(me.pose.head, 16)) { seenFor += dt; if (seenFor > 1.1f) { seenFor = 0; lastDen = me.pose.head; den = -1; Escape(p, 4); } } else seenFor = 0;
                    return true;
            }
            return false;
        }
        float seenFor;

        /// <summary>How near somebody has to come before it minds them, while it waits.</summary>
        float Notices => State != HunterState.Patrol ? 99 : Kin == Variant.Lurker ? 4.4f : Kin == Variant.Mimic ? 4.8f : 99;

        /// <summary>There is no way to that corner. Not that one again.</summary>
        void Miss() { unreachable.Add(den); den = -1; body.Stop(); } readonly System.Collections.Generic.HashSet<int> unreachable = new System.Collections.Generic.HashSet<int>();

        /// <summary>A place to wait in: out of sight of the player, not too far from them, dark if that matters, and not the last one again.</summary>
        int Corner(float least, float most, bool dark)
        {
            Vec3 e = Solo != null ? Solo.me.pose.head : me.pose.head; int best = -1; float top = -99; foreach (Spot s in m.level.spots)
            {
                if (s.kind != SpotKind.Hide && s.kind != SpotKind.Patrol || s.room < 0 || Barred(s.room) || Grounds != null && !Grounds.Contains(s.room)) continue; float d = Vec3.Distance(s.position, e); if (d < least || Vec3.Distance(s.position, lastDen) < 5 || W.CanSee(e, s.position + Vec3.Up * 0.4f)) continue; int n = NodeNear(s.position); if (n < 0 || unreachable.Contains(n)) continue;
                float v = -Math.Max(0, d - most) * 0.2f + (s.kind == SpotKind.Hide ? 0.6f : 0) + rng.Range(0f, 1.2f) - Vec3.Distance(s.position, me.pose.head) * 0.05f - (Vec3.Dot((s.position - e).Normalized, (me.pose.head - e).Normalized) < 0 ? 1.5f : 0); if (dark) v -= m.place.Light(s.position + Vec3.Up * 0.5f) * 2.5f; if (Solo != null) v += Habit(Known.WayOfEscape, Places.Of(m.level.id, s.room)); foreach (Actor o in m.Actors) if (o != me && o.Up && o.Infected && Vec3.Distance(o.pose.head, s.position) < 4) v -= 3; if (v > top) { top = v; best = n; }
            }
            return best;
        }
    }
}
