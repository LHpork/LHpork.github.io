using System;

namespace Outbreak.Simulation
{
    /// <summary>
    /// Where somebody's eyes go: to whoever speaks, to what has just made a noise, to what frightens them, and now and then away again. Nobody is
    /// stared at for ever, except by something that has reason to. Only the eyes and a little of the head: what a body does is decided elsewhere.
    /// </summary>
    public sealed class Gaze
    {
        struct Sound { public Vec3 at; public float age, loud; } readonly Sound[] heard = new Sound[6]; int next;
        sealed class Eyes { public float left, dart, bold; public int who = -1; public Vec3 at, off; public bool any, away; }
        readonly Eyes[] eyes = new Eyes[MatchState.Actors]; readonly float[] weight = new float[MatchState.Actors + 7]; Rng rng = new Rng(4711); MatchWorld place;
        public Gaze() { for (int i = 0; i < eyes.Length; i++) eyes[i] = new Eyes { bold = 0.6f + (i * 37 % 10) * 0.08f }; for (int i = 0; i < heard.Length; i++) heard[i].age = 99; }
        public void Enter(MatchWorld w) { place = w; foreach (Eyes e in eyes) { e.left = 0; e.who = -1; e.any = false; } for (int i = 0; i < heard.Length; i++) heard[i].age = 99; }
        public void Hear(Vec3 at, float loud) { heard[next] = new Sound { at = at, loud = loud }; next = (next + 1) % heard.Length; foreach (Eyes e in eyes) if (loud > 0.7f) e.left = Math.Min(e.left, 0.12f + 0.3f * e.bold); }
        public void Pass(float dt) { for (int i = 0; i < heard.Length; i++) heard[i].age += dt; }
        /// <summary>Who this one is looking at, or -1.</summary>
        public int Of(int i) => eyes[i].any && !eyes[i].away ? eyes[i].who : -1;

        /// <summary>One frame. true: there is something to look at, and it is there.</summary>
        public bool Look(Actor a, Actor[] all, float[] talk, float dt, out Vec3 at)
        {
            Eyes e = eyes[a.index]; at = default; if (a.life == Life.Dying || a.life == Life.Turning) { e.any = false; return false; } if ((e.left -= dt) <= 0 || e.who >= 0 && !all[e.who].InPlay) Choose(a, all, talk, e);
            if ((e.dart -= dt) <= 0) { e.dart = rng.Range(0.25f, 1.3f); e.off = new Vec3(rng.Range(-1f, 1f), rng.Range(-1f, 1f), rng.Range(-1f, 1f)) * 0.045f; } if (!e.any) return false; at = (e.who >= 0 && !e.away ? all[e.who].pose.head : e.at) + e.off; return true;
        }
        void Choose(Actor a, Actor[] all, float[] talk, Eyes e)
        {
            bool beast = a.Infected; Vec3 from = a.pose.head, ahead = a.pose.headRot.Forward; int n = MatchState.Actors; float sum = 0; float threat = 0; for (int i = 0; i < weight.Length; i++) weight[i] = 0;
            foreach (Actor o in all)
            {
                if (o == a || !o.InPlay) continue; Vec3 d = o.pose.head - from; float l = d.Length; if (l > 11 || l < 0.05f || Vec3.Dot(d / l, ahead) < (l < 1.5f ? -0.6f : -0.1f) || place != null && !place.world.CanSee(from, o.pose.head)) continue;
                float w = Mathx.Clamp01(1.3f - l / 11), said = o.index < talk.Length ? talk[o.index] : 0; if (o.Infected != a.Infected) { w *= beast ? 6 : 5; if (!beast) threat = Math.Max(threat, 1 - l / 11); } else w *= 0.8f + 2.6f * Mathx.Clamp01(said * 3) + (o.life == Life.Downed ? 2 : 0) + (l < 1.4f ? 0.8f : 0); if (o.index == e.who && !e.away && o.Infected == a.Infected) w *= 0.45f; weight[o.index] = w; sum += w;
            }
            for (int i = 0; i < heard.Length; i++) { Sound s = heard[i]; float l = Vec3.Distance(s.at, from); if (s.age > 3 || l > 14 || l < 0.4f) continue; weight[n + i] = 3.2f * s.loud * (1 - s.age / 3) * (1 - l / 14); sum += weight[n + i]; }
            weight[n + 6] = (beast ? 0.35f : 1.0f) * (1.6f - e.bold) * (threat > 0.4f ? 0.5f : 1); sum += weight[n + 6]; float roll = rng.Range(0f, 1f) * sum; int pick = n + 6; for (int i = 0; i < weight.Length; i++) { if (weight[i] <= 0) continue; roll -= weight[i]; if (roll <= 0) { pick = i; break; } }
            e.any = true; e.away = pick >= n; if (pick < n) { e.who = pick; bool foe = all[pick].Infected != a.Infected; e.left = foe ? beast ? a.creature == Creature.Stalker ? rng.Range(3f, 7f) : rng.Range(1.5f, 4f) : rng.Range(1f, 2.4f) : rng.Range(0.9f, 3.2f) * e.bold; }
            else if (pick < n + 6) { e.at = heard[pick - n].at; e.left = rng.Range(0.7f, 1.8f); } else { e.at = from + Quat.FromYaw(a.pose.headRot.Yaw + rng.Range(-0.75f, 0.75f)) * new Vec3(0, rng.Range(-1.4f, 0.5f), 3); e.left = threat > 0.4f ? rng.Range(0.25f, 0.6f) : rng.Range(0.6f, 2.2f); }
        }
    }
}
