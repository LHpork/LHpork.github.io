using System;

namespace Outbreak.Simulation
{
    /// <summary>
    /// What grew out of Subject Nine. It is rooted where it is, it has no eyes to speak of, and it has two hands that reach to every wall. It feels
    /// what is moved and what falls, and it feels best what is warm. It does not hunt: it reaches, and what it closes its hand around does not live.
    /// What it is about to do shows a long time before: the hand hangs over the place, shaking.
    /// </summary>
    public sealed class OriginBrain : Brain
    {
        public enum Mode : byte { Cold, Asleep, Awake, Calm, Dying }
        enum Stage : byte { Rest, Reach, Slam, Lie, Back, Sweep }
        sealed class Hand { public Vec3 at, goal, end; public Stage stage; public float t, len; public bool sweeps; }
        readonly Hand[] hands = { new Hand(), new Hand() }; readonly Solo solo; float next = 5, sway, dazed; Vec3 gaze; Vec3? felt; float feltAt = -99;

        /// <summary>What it is doing, where its head is when nothing pulls it, how fast it is, and at which height its hands lie.</summary>
        public Mode mode = Mode.Asleep; public Vec3 root; public float rest; /// <summary>0 warm, 1 stiff with cold.</summary>
        public float chill; /// <summary>Where it lays its hand to be taken, once it is calm.</summary>
        public Vec3? offer; public Actor Body => me; public int Slams { get; private set; } public Vec3 Palm => hands[1].at;
        public override string Mood => mode + " " + hands[0].stage + "/" + hands[1].stage;

        public OriginBrain(Match m, Actor a) : base(m, a) { solo = m.solo; root = a.pose.head; rest = root.y - 2.4f; gaze = root + -Vec3.Forward * 6; }
        public override void Placed(Vec3 at, float yaw) { root = at; rest = at.y - 2.4f; for (int i = 0; i < 2; i++) { hands[i].at = Home(i); hands[i].stage = Stage.Rest; } Write(); }
        protected override float DoorCost(int device) => float.PositiveInfinity; protected override void Mind(float dt) { }
        public override void Knocked(Vec3 push) { if (me.act != Act.Stunned) return; dazed = me.actLength + 1; foreach (Hand h in hands) if (h.stage != Stage.Rest) Send(h, Stage.Back, h.at, 0.8f); }
        /// <summary>How often it has been hurt badly: 0, 1, 2. With every time it learns something, and not to anybody's advantage.</summary>
        public int Phase { get; private set; } float wear; const float Bears = 110;
        /// <summary>Nothing anybody carries can kill it. But a hand that lies on the floor can be hurt, and so can what beats under its chin: enough of that, and it lets go of everything for a while.</summary>
        public override bool Struck(Actor by, Harm harm, float did, float impact, HitZone zone, Vec3 at)
        {
            if (by != null) { felt = at; feltAt = now; } if (mode != Mode.Awake && mode != Mode.Dying) { if (mode == Mode.Asleep) next = Math.Min(next, 0.5f); return true; }
            if (breath > 0 && zone == HitZone.Weak && did > 2) { breath = 0; cryIn = 26; me.act = Act.None; Cut++; m.Say(EventKind.Interrupted, me.index, by?.index ?? -1, at); m.Stun(me, 2.2f, by); wear += 14; return true; }
            bool low = zone == HitZone.ArmLeft && hands[0].stage == Stage.Lie || zone == HitZone.ArmRight && hands[1].stage == Stage.Lie; wear += did * (zone == HitZone.Weak ? 1.2f : low ? 1.8f : 0.2f) * (1 + chill * 0.6f); if (wear < Bears * (solo?.Toughness ?? 1) || me.act == Act.Stunned) return true;
            wear = 0; Phase = Math.Min(2, Phase + 1); me.immune = 0; m.Stun(me, 3.6f, by); m.Say(EventKind.Enraged, me.index, by?.index ?? -1, me.pose.head, Phase); m.MakeNoise(me.pose.head, 60, me.index); next = Math.Max(next, 4.5f); return true;
        }
        /// <summary>Once it has been hurt it has a voice. It draws breath for a long time first, and what beats under its chin lies open while it does.</summary>
        float breath, cryIn = 12; public bool DrawsBreath => breath > 0; public int Cut { get; private set; } public int Cries { get; private set; }
        void Voice(float dt, Actor p)
        {
            if (breath <= 0) { if (Phase == 0 || mode != Mode.Awake || (cryIn -= dt) > 0 || hands[0].stage != Stage.Rest || hands[1].stage != Stage.Rest) return; breath = 1.5f + plan; cryIn = 24; me.act = Act.Inhale; me.actTime = 0; me.actLength = breath; solo.Sound("groan", me.pose.head, 1, 50, 0.45f); solo.News("It draws breath", "warn"); return; }
            if ((breath -= dt) > 0) return; Cries++; me.act = Act.Scream; me.actTime = 0; me.actLength = 1.4f; next = Math.Max(next, 2); solo.Sound("brute_roar", me.pose.head, 1, 60, 0.6f); m.MakeNoise(me.pose.head, 60, me.index); solo.Blink(Zone.Containment, 1.2f);
            if (p.Up && Within(p.pose.head) && SeesPoint(p.pose.head, 30)) { m.Hurt(p, me, plan > 2 ? 6 : 12, (p.pose.head - me.pose.head).Flat.Normalized * 1.5f); p.slow = Math.Max(p.slow, 2.4f); }
            // what it cries out for crawls out of it
            if (Phase > 1) { int here = 0; foreach (HunterBrain h in solo.Hunters) here++; if (here < 2) { Vec3 at = Ground(root + (p.pose.head - root).Flat.Normalized * 4); int n = Nav.Nearest(at, 5, 4, 4); if (n >= 0) { Actor s = solo.Release(Creature.None, Nav.nodes[n].position, 0, false, Variant.Spawn); solo.Brain(s)?.Set(p); } } }
        }
        /// <summary>Where the next blow will land, if one is on its way.</summary>
        public Vec3? Falls { get { foreach (Hand h in hands) if (h.stage == Stage.Reach && h.t > 0.3f || h.stage == Stage.Slam) return h.stage == Stage.Slam ? h.goal : h.goal + Vec3.Down * 2.6f; return null; } }
        /// <summary>How far a hand gets from the middle. The corners of the shaft are further away than that.</summary>
        public const float Reach = 11.9f;
        public bool Within(Vec3 p) => Vec3.FlatDistance(p, root) < Reach && Math.Abs(p.y - root.y) < 9;
        Vec3 Home(int i) { Vec3 f = (gaze - root).Flat; f = f.SqrLength > 0.1f ? f.Normalized : -Vec3.Forward; Vec3 r = new Vec3(f.z, 0, -f.x); return (root + f * 3.1f + r * (i == 0 ? -3.2f : 3.2f)).WithY(rest); }
        static void Send(Hand h, Stage s, Vec3 goal, float len) { h.stage = s; h.end = h.at; h.goal = goal; h.t = 0; h.len = Math.Max(0.05f, len); }
        float Ease => plan * (1 + chill * 1.4f) * (1 - 0.12f * Phase); float plan => solo == null ? 1.4f : solo.plan.difficulty switch { Difficulty.Story => 2.1f, Difficulty.Normal => 1.55f, Difficulty.Hard => 1.25f, _ => 1.05f };

        public override void Think(float dt)
        {
            sway += dt * (mode == Mode.Awake || mode == Mode.Dying ? 1.5f : 0.5f); Actor p = solo.me; dazed -= dt; Listen(p); bool acts = mode != Mode.Cold && mode != Mode.Calm && dazed <= 0 && me.act != Act.Stunned && p.Up;
            Vec3 want = mode == Mode.Cold ? gaze : felt != null && now - feltAt < 6 ? felt.Value : p.pose.head; gaze = Vec3.Lerp(gaze, want, Mathx.Damp(mode == Mode.Asleep ? 1.2f : 0.5f, dt));
            if (acts) Voice(dt, p); else breath = 0; if (acts && breath <= 0 && (next -= dt) <= 0) Choose(p); for (int i = 0; i < 2; i++) Move(i, hands[i], dt, p); if (offer != null && mode == Mode.Calm) { Hand h = hands[1]; h.stage = Stage.Lie; h.at = Vec3.Lerp(h.at, offer.Value, Mathx.Damp(0.9f, dt)); }
            Write();
        }
        /// <summary>It feels what makes a noise near enough to its hands.</summary>
        void Listen(Actor p) { foreach (Noise n in m.noises) if (n.actor != me.index && m.time - n.time < 0.08f && n.radius > 6 && Vec3.Distance(n.position, root) < n.radius + 9 && Within(n.position)) { if (felt == null || n.lure || now - feltAt > 0.6f) { felt = n.position; feltAt = now; if (mode == Mode.Asleep) next = Math.Min(next, 0.5f); } } if (now - feltAt > 7) felt = null; }

        void Choose(Actor p)
        {
            Hand free = hands[0].stage == Stage.Rest && (hands[1].stage != Stage.Rest || Vec3.Distance(hands[0].at, p.pose.head) < Vec3.Distance(hands[1].at, p.pose.head)) ? hands[0] : hands[1].stage == Stage.Rest ? hands[1] : null; bool two = mode == Mode.Awake && (solo.plan.difficulty >= Difficulty.Hard || Phase > 1); int busy = (hands[0].stage != Stage.Rest ? 1 : 0) + (hands[1].stage != Stage.Rest ? 1 : 0);
            if (free == null || busy > 0 && !two) { next = 0.4f; return; } Vec3 at; bool sure = false; if (felt != null && now - feltAt < 3) { at = felt.Value; felt = null; sure = true; } else if (mode == Mode.Asleep) { next = 0.5f; return; } else { at = p.pose.head + Vec3.Down * 0.6f; if (!Within(at)) { next = 1; return; } float off = mode == Mode.Dying ? 2.4f : 1.1f; at += new Vec3(rng.Range(-off, off), 0, rng.Range(-off, off)); }
            at = Ground(at); float wait = plan switch { > 2 => 6.5f, > 1.5f => 4.6f, > 1.2f => 3.6f, _ => 2.8f }; next = Ease + (mode == Mode.Asleep ? 2 : wait) * rng.Range(0.8f, 1.2f); free.sweeps = mode == Mode.Awake && !sure && rng.Chance(0.3f + 0.2f * Phase);
            if (free.sweeps) { Vec3 d = at - root; d = d.Flat; bool alongZ = Math.Abs(d.x) > Math.Abs(d.z); Vec3 from = at + (alongZ ? Vec3.Forward : Vec3.Right) * (rng.Chance(0.5f) ? 5 : -5); free.sweeps = Within(from); if (free.sweeps) at = Ground(from); }
            Send(free, Stage.Reach, at + Vec3.Up * 2.6f, Ease); me.act = Act.RaiseFists; me.actTime = 0; me.actLength = Ease; m.Say(EventKind.FistsUp, me.index, -1, at + Vec3.Up * 2, Ease, 0); solo.Sound("groan", at + Vec3.Up * 2, 1, 36, 0.6f);
        }
        /// <summary>The floor under a point, or the point itself where there is none near.</summary>
        Vec3 Ground(Vec3 p) => W.Raycast(p + Vec3.Up * 0.5f, p + Vec3.Down * 2.2f, out Outbreak.Simulation.Hit h, ColliderFlags.Minor) ? h.position : p + Vec3.Down * 0.4f;

        void Move(int i, Hand h, float dt, Actor p)
        {
            h.t += dt; float k = Mathx.Clamp01(h.t / h.len); switch (h.stage)
            {
                case Stage.Rest: h.at = Vec3.Lerp(h.at, Home(i) + Vec3.Up * (0.12f * (float)Math.Sin(sway + i * 2)), Mathx.Damp(1 + chill * 4, dt)); break;
                case Stage.Reach:
                    if (k < 0.4f && !h.sweeps && mode == Mode.Awake && Within(p.pose.head) && Vec3.Distance(h.goal, p.pose.head) < 4.5f) h.goal = Vec3.Lerp(h.goal, Ground(p.pose.head + Vec3.Down * 0.6f) + Vec3.Up * 2.6f, Mathx.Damp(0.5f, dt));
                    h.at = Vec3.Lerp(h.end, h.goal, Mathx.Smooth(Mathx.Clamp01(k * 1.7f))) + (k > 0.6f ? new Vec3((float)Math.Sin(now * 41), (float)Math.Sin(now * 53), (float)Math.Sin(now * 37)) * 0.06f : Vec3.Zero); if (k >= 1) { Send(h, Stage.Slam, h.goal + Vec3.Down * 2.55f, 0.2f); me.act = Act.Slam; me.actTime = 0; me.actLength = 0.5f; } break;
                case Stage.Slam:
                    h.at = Vec3.Lerp(h.end, h.goal, k * k); if (k < 1) break; Slams++; m.Crush(me, h.at, 1.25f, 2.3f); if (Phase > 0 && mode == Mode.Awake) m.AddHazard(HazardKind.SporeCloud, h.at + Vec3.Up * 0.5f, 1.5f, 7, me.index); if (h.sweeps) { Vec3 d = (h.at - root).Flat; bool alongZ = Math.Abs(d.x) > Math.Abs(d.z); Vec3 to = alongZ ? new Vec3(h.at.x, h.at.y, root.z + (root.z - h.at.z) * 0.9f) : new Vec3(root.x + (root.x - h.at.x) * 0.9f, h.at.y, h.at.z); Send(h, Stage.Sweep, to, Vec3.Distance(h.at, to) / (plan < 1.3f ? 5.5f : 4.4f)); solo.Sound("distant", h.at, 1, 30, 0.8f); } else Send(h, Stage.Lie, h.at, 1 + chill); break;
                case Stage.Sweep:
                    h.at = Vec3.Lerp(h.end, h.goal, k); if (p.Up && p.immune <= 0 && Match.ToBody(h.at + Vec3.Up * 0.35f, p.pose) < 0.62f) { Vec3 way = (h.goal - h.end).Normalized; m.Hurt(p, me, m.balance.slamEdge, way * 5 + Vec3.Up * 3); p.immune = Math.Max(p.immune, 1.2f); } if (k >= 1) Send(h, Stage.Back, h.at, 1); break;
                case Stage.Lie: if (k >= 1 && offer == null) Send(h, Stage.Back, h.at, 0.9f); break;
                case Stage.Back: h.at = Vec3.Lerp(h.end, Home(i), Mathx.Smooth(k)) + Vec3.Up * ((float)Math.Sin(k * Mathx.Pi) * 0.8f); if (k >= 1) h.stage = Stage.Rest; break;
            }
        }
        void Write()
        {
            Vec3 d = gaze - root, f = d.Flat.SqrLength > 0.1f ? d.Flat.Normalized : -Vec3.Forward; float bow = mode == Mode.Asleep || mode == Mode.Cold ? 1.1f : 0.35f; Vec3 head = root + f * (1.2f + bow * 0.4f) + Vec3.Down * bow + new Vec3((float)Math.Sin(sway * 0.8f) * 0.16f, (float)Math.Sin(sway) * 0.1f, 0) * (1 - chill * 0.9f); if (me.act == Act.Stunned) head += new Vec3((float)Math.Sin(now * 9) * 0.3f, -0.6f, 0);
            Vec3 see = (gaze - head).Normalized; see.y = Mathx.Clamp(see.y, -0.7f, 0.6f); if (see.SqrLength < 0.1f) see = f; Quat Palm(int i) { Vec3 o = (hands[i].at - root).Flat; o = o.SqrLength > 0.1f ? o.Normalized : f; return Quat.Look((o + Vec3.Down * (hands[i].stage == Stage.Reach ? 0.5f : 0.12f)).Normalized, Vec3.Up); }
            me.pose = new Pose { head = head, headRot = Quat.Look(see.Normalized, Vec3.Up), left = hands[0].at, right = hands[1].at, leftRot = Palm(0), rightRot = Palm(1), velocity = Vec3.Zero, flags = 0 };
        }
    }

    public sealed partial class Match
    {
        /// <summary>A hand as wide as a door comes down.</summary>
        public void Crush(Actor a, Vec3 at, float inner, float outer)
        {
            Say(EventKind.Slam, a.index, -1, at, outer); MakeNoise(at, 32, a.index); foreach (Actor v in state.actors)
            {
                if (!v.Up || !v.Survivor) continue; float d = Math.Min(ToBody(at, v.pose), ToBody(at + Vec3.Up * 0.8f, v.pose)); if (d > outer) continue; Vec3 away = (v.pose.head - at).Flat; away = away.SqrLength > 0.01f ? away.Normalized : Vec3.Forward; Hurt(v, a, d < inner ? balance.slamDamage : balance.slamEdge * 0.7f, away * (d < inner ? 3 : 4.5f) + Vec3.Up * 2.6f);
            }
            for (int i = 0; i < level.devices.Count; i++) if (level.devices[i].kind == DeviceKind.Pane && place.panels[i] != null && place.panels[i].enabled && level.devices[i].breakable && place.panels[i].Distance(at, out _) < 1.6f) Break(i, a, 9);
        }
    }
}
