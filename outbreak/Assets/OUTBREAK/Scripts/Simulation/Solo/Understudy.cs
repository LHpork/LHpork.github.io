using System;

namespace Outbreak.Simulation
{
    /// <summary>
    /// Plays a run in place of a person: goes where the wrist points and works what glows. No strategy and no talent; it is there to prove that every
    /// mission, assignment and arena can be finished, and to measure how long that takes.
    /// </summary>
    public sealed class Understudy : Brain
    {
        readonly Solo solo; int goal = -1, away = -1; float still, turn, stuck, using_; string doing = ""; Vec3 lastGoal, fled; int wish = -1; float wished; readonly System.Collections.Generic.HashSet<int> never = new System.Collections.Generic.HashSet<int>(); public float speed = 2.7f; /// <summary>Set when it has not come any further for a long time.</summary>
        public float Stuck => stuck; /// <summary>Which way it takes where there is a choice.</summary>
        public static string Wish = "burn"; public override string Mood => doing;
        public Understudy(Match m, Actor a) : base(m, a) { solo = m.solo; body.stand = 0.9f; }

        protected override void Mind(float dt)
        {
            body.reach = null; body.grip = false; body.headLow = false; body.look = null; stuck += dt; if (me.life == Life.Downed) { body.grip = true; body.speed = 0; body.Stop(); doing = "down"; return; } if (me.life != Life.Active) return; int dose = m.Carries(me, ItemKind.Serum); if (dose >= 0) { int h = me.item0 == dose ? 0 : 1; body.speed = 0; if ((using_ += dt) < 0.1f) Do(CommandKind.Use, -1, 0, h); else if (using_ > 4) { Do(CommandKind.Use, -1, 1, h); using_ = 0; } doing = "takes the serum"; return; } MindDoor(dt); if (body.stuckAt >= 0 && body.Moving) return;
            foreach (Brain b in m.brains) if (b is OriginBrain o && o.Falls is Vec3 blow && Vec3.Distance(blow, me.pose.head) < 3.3f) { if (away < 0 || Vec3.Distance(blow, fled) > 0.8f) { fled = blow; away = -1; float top = 0; Nav.Around(me.pose.head + Vec3.Down * 0.8f, 5.5f, 1, 1.5f, m.Scratch); foreach (int n in m.Scratch) { Vec3 q = Nav.nodes[n].position; float d = Vec3.Distance(q, blow) - Vec3.Distance(q, me.pose.head) * 0.4f; if (d > top && W.CanSee(me.pose.head, q + Vec3.Up * 0.7f)) { top = d; away = n; } } } doing = "dodges"; if (away >= 0) GoTo(away, 4, 1); goal = -1; return; } away = -1;
            if (solo is Story story && story.Choosing) { if (Wish == "hand" && solo.Mark != null) { doing = "gives its hand"; Vec3 p = solo.Mark.Value; if (Near(p, Vec3.Zero, 0.8f)) { body.reachHand = 1; body.reach = p + new Vec3(0, -0.5f, -0.4f); me.pose.right = p + new Vec3(0, -0.5f, -0.4f); } } else Work(Wish == "lock" ? S.tasks[0].d1 : S.tasks[0].d0, dt); return; }
            if (solo.boss != null && !solo.boss.Dead && solo.boss.Awake && !solo.boss.past && Stage(solo.boss, dt)) return;
            if (solo is LastStand l) { Survive(l, dt); return; } if (solo is Expedition x && x.Prey != null && Hunt(x.Prey)) return; if (solo.Brings != ItemKind.None && solo.Mark != null && Holding(solo.Brings) >= 0) { doing = "brings " + solo.Brings; if (Near(solo.Mark.Value, Vec3.Zero, 1.1f)) { int h = m.Carries(me, solo.Brings) == me.item0 ? 0 : 1; Vec3 p = solo.Mark.Value; if (h == 0) me.pose.left = p; else me.pose.right = p; Do(CommandKind.Drop, -1, 0, h); goal = -1; } return; }
            TaskNow t = S.tasks[0]; foreach (ushort d in new[] { t.d0, t.d1, t.d2 }) if (d != 0xFFFF && !Finished(d) && Work(d, dt)) return; if (solo.Mark != null) { Fetch(solo.Mark.Value); return; } doing = "waiting"; body.speed = 0;
        }
        bool Finished(int d) { DeviceNow n = S.devices[d]; return n.Has(DeviceFlags.Done) || n.Has(DeviceFlags.Broken) || m.level.devices[d].kind == DeviceKind.GrowthNode && n.value < 0.3f || m.level.devices[d].kind == DeviceKind.HoldPad && (n.value > 0.95f || n.value > 0.12f && n.holder < 0) || m.level.devices[d].kind == DeviceKind.Socket && n.holds != ItemKind.None; }
        bool Near(Vec3 p, Vec3 facing, float want = 1.15f) { if (Vec3.Distance(p, lastGoal) > 0.4f || goal < 0) { lastGoal = p; goal = NodeFor(p, facing); still = 0; } bool there = GoTo(goal, speed, 2) || Vec3.Distance(me.pose.head, p) < want && !body.Moving; if (there) { body.speed = 0; still += 0.033f; } return there; }
        /// <summary>Keeps away from whatever is near, throws what it has, and fetches what lies about while it is quiet.</summary>
        float runIn; void Survive(LastStand l, float dt)
        {
            Actor near = null; float d = 14; foreach (HunterBrain h in solo.Hunters) { float x = Vec3.Distance(h.Body.pose.head, me.pose.head); if (x < d) { d = x; near = h.Body; } } int hot = -1; foreach (ItemKind k in new[] { ItemKind.Distraction, ItemKind.Flare, ItemKind.Wrench }) if ((hot = Holding(k)) >= 0) break;
            if (near != null && d < 5.5f && hot >= 0 && near.act != Act.Stunned && W.CanSee(me.pose.head, near.pose.head)) { doing = "throws"; int h = me.item0 == hot ? 0 : 1; if (S.items[hot].kind != ItemKind.Wrench) Do(CommandKind.Use, -1, 1, h); Do(CommandKind.Throw, -1, 0, h, default, (near.pose.head - me.pose.Hand(h)).Normalized * 11 + Vec3.Up * (d * 0.42f)); return; }
            if (near == null || d > 9) { Item best = null; float e = 30; foreach (Item i in S.items) if (i.where == ItemWhere.World && !i.active && (i.kind == ItemKind.Distraction || i.kind == ItemKind.Flare || i.kind == ItemKind.Wrench || Recipe.IsMaterial(i.kind) || i.kind == ItemKind.Medkit)) { float x = Vec3.Distance(i.position, me.pose.head); if (x < e && !never.Contains(i.index)) { e = x; best = i; } } if (best != null && hot < 0) { if (best.index == wish) wished += dt; else { wish = best.index; wished = 0; } if (wished > 12) never.Add(best.index); doing = "fetches " + best.kind; Take(best); return; } if (solo.Mark != null && near == null) { doing = "goes"; Near(solo.Mark.Value, Vec3.Zero); return; } }
            doing = "runs"; if ((runIn -= dt) <= 0 || away < 0) { runIn = 1.2f; away = -1; float top = -99; for (int k = 0; k < 26; k++) { int i = rng.Range(0, Nav.Count); Vec3 p = Nav.nodes[i].position; float s = -Vec3.Distance(p, me.pose.head) * 0.25f; foreach (HunterBrain h in solo.Hunters) { Vec3 b = h.Body.pose.head; s += Math.Min(14, Vec3.Distance(p, b)); if (Vec3.Dot((p - me.pose.head).Normalized, (b - me.pose.head).Normalized) > 0.4f && Vec3.Distance(b, me.pose.head) < 12) s -= 9; } if (!l.Inside(Nav.nodes[i].room)) s -= 30; if (s > top) { top = s; away = i; } } } if (away >= 0) GoTo(away, 3.7f, 2); goal = -1;
        }
        /// <summary>Goes after one of them, and throws at it whatever burns or flashes; failing that, whatever is heavy.</summary>
        bool Hunt(Actor prey)
        {
            if (prey.act == Act.Stunned || prey.immune > 0) { doing = "waits"; body.speed = 0; return true; } int have = -1; foreach (ItemKind k in new[] { ItemKind.Wrench, ItemKind.Distraction, ItemKind.Flare, ItemKind.Bottle }) if ((have = Holding(k)) >= 0) break;
            if (have < 0) { Item best = null; float d = 40; foreach (Item i in S.items) if (i.where == ItemWhere.World && !i.active && !never.Contains(i.index) && (i.kind == ItemKind.Wrench || i.kind == ItemKind.Distraction || i.kind == ItemKind.Flare || i.kind == ItemKind.Bottle || i.kind == ItemKind.Mug)) { float e = Vec3.Distance(i.position, me.pose.head); if (e < d) { d = e; best = i; } } if (best == null) { never.Clear(); return false; } doing = "arms itself"; if (best.index == wish) wished += 0.033f; else { wish = best.index; wished = 0; } if (wished > 26) never.Add(best.index); Take(best); return true; }
            doing = "hunts"; Vec3 to = prey.pose.head; float far = Vec3.Distance(to, me.pose.head); if (far > 5 || !W.CanSee(me.pose.head, to)) { if (goal >= 0 && Vec3.Distance(to, lastGoal) < 3) to = lastGoal; Near(to, Vec3.Zero, 1); if (still > 1) goal = -1; return true; } body.speed = 0; int h = me.item0 == have ? 0 : 1; if (S.items[have].kind == ItemKind.Flare || S.items[have].kind == ItemKind.Distraction) Do(CommandKind.Use, -1, 1, h); Do(CommandKind.Throw, -1, 0, h, default, (to + prey.pose.velocity * (far / 11) - me.pose.Hand(h)).Normalized * 11 + Vec3.Up * (far * 0.42f)); return true;
        }
        /// <summary>The way it was meant: stand by a machine, let it come, and send the current through it.</summary>
        bool Stage(Boss b, float dt)
        {
            Boss.Machine best = null; float top = 1e9f; foreach (Boss.Machine k in b.machines) { float v = Math.Max(0, k.rest) * 3 + Vec3.Distance(k.field, me.pose.head) + (k.set ? 30 : 0); if (v < top) { top = v; best = k; } } if (best == null) return false;
            DeviceDef d = m.level.devices[best.device]; doing = "waits by " + d.name; bool stands = Vec3.FlatDistance(b.Body.pose.head, best.field) < Boss.Field; if (best.Ready && !best.set && (best.winds || stands)) return Work(best.device, dt); Near(d.position, d.Facing); return true;
        }
        int Free() => me.item1 < 0 ? 1 : me.item0 < 0 ? 0 : -1;

        void Fetch(Vec3 at)
        {
            Item best = null; float d = 1.4f; foreach (Item i in S.items) if (i.where == ItemWhere.World && i.kind != ItemKind.None && (Match.Precious(i.kind) || i.kind == ItemKind.MotionDetector || i.kind >= ItemKind.Note && i.kind <= ItemKind.Keepsake)) { float x = Vec3.Distance(i.position, at); if (x < d) { d = x; best = i; } } if (best != null) { doing = "takes " + best.kind; Take(best); return; } doing = "goes"; if (Near(at, Vec3.Zero, 0.8f) && still > 3) goal = -1;
        }
        bool Take(Item i)
        {
            if (!Near(i.position, Vec3.Zero)) return false; int h = Free(); if (h < 0) { if (!solo.Stow(1)) Do(CommandKind.Drop, -1, 0, 1); return false; } body.reachHand = h; body.look = body.reach = i.position; if (Vec3.Distance(me.pose.Hand(h), i.position) < 0.58f) { Do(CommandKind.Take, i.index, 0, h); stuck = 0; goal = -1; return true; } if (still > 2) Reaching(h, i.position, () => Do(CommandKind.Take, i.index, 0, h)); return false;
        }
        /// <summary>The last centimetres, where a person would stretch.</summary>
        void Reaching(int h, Vec3 at, Action act) { if (Vec3.Distance(me.pose.head, at) > 2.2f) { goal = -1; return; } Vec3 l = me.pose.left, r = me.pose.right; if (h == 0) me.pose.left = at; else me.pose.right = at; act(); me.pose.left = l; me.pose.right = r; }
        int Holding(ItemKind k) { int i = m.Carries(me, k); if (i >= 0) return i; int b = solo.belt.FindIndex(x => x.kind == k); if (b >= 0) { int h = Free(); if (h < 0) Do(CommandKind.Drop, -1, 0, h = 1); solo.Draw(h, b); return m.Carries(me, k); } return -1; }

        bool Work(int i, float dt)
        {
            DeviceDef d = m.level.devices[i]; DeviceNow n = S.devices[i]; doing = "at " + d.name; if (d.kind == DeviceKind.Socket || d.kind == DeviceKind.CardReader)
            {
                ItemKind k = solo.Asked(i); int have = Holding(k); if (have < 0) { foreach (Item it in S.items) if (it.kind == k && it.where == ItemWhere.World) { doing = "fetches " + k; Take(it); return true; } return false; } if (!Near(d.position, d.Facing)) return true; int h = me.item0 == have ? 0 : 1; body.reachHand = h; body.look = body.reach = d.position; if (still > 0.5f) Reaching(h, d.position, () => Do(CommandKind.Plug, i, 0, h)); return true;
            }
            if (d.kind == DeviceKind.GrowthNode)
            {
                Vec3 f = d.Facing, front = d.position + (Vec3.Dot(me.pose.head - d.position, f) > 0 ? f : -f) * 1.9f;
                foreach (ItemKind k in new[] { ItemKind.Charge, ItemKind.Flare }) { int have = Holding(k); if (have < 0) { bool lies = false; foreach (Item it in S.items) if (it.kind == k && it.where == ItemWhere.World && !it.active && (k == ItemKind.Charge || Vec3.Distance(it.position, me.pose.head) < 6)) { Take(it); lies = true; break; } if (lies) return true; continue; } if (Vec3.FlatDistance(me.pose.head, d.position) > 3 && !Near(front, Vec3.Zero, 1)) return true; int h = me.item0 == have ? 0 : 1; if (k == ItemKind.Flare) Do(CommandKind.Use, -1, 1, h); Do(CommandKind.Throw, -1, 0, h, default, (d.position.WithY(d.position.y - d.half.y + 0.4f) - me.pose.head).Normalized * 5); goal = -1; return true; } if (!Near(front, Vec3.Zero)) return true; Reaching(1, d.position, () => Do(CommandKind.Hit, i, 3, 1, d.position)); return true;
            }
            if (d.kind == DeviceKind.VentCover) { if (Near(d.position, Vec3.Zero) || Vec3.Distance(me.pose.head, d.position) < 1.6f) Reaching(1, d.position, () => Do(CommandKind.Hit, i, 4, 1, d.position)); return true; }
            if (!Near(d.position, d.Facing)) return true; body.look = body.reach = d.position; body.reachHand = 1; body.grip = true; if (d.kind == DeviceKind.Crank || d.kind == DeviceKind.Valve) { turn += dt * 6; body.reach = d.position + new Vec3((float)Math.Cos(turn) * 0.16f, (float)Math.Sin(turn) * 0.16f, 0); }
            if (still < 0.3f) return true; if (d.kind == DeviceKind.Terminal) { Vec3 p = d.position + d.Facing * 0.05f; body.reach = p; if (Vec3.Distance(me.pose.head, p) < 1.9f) me.pose.right = p; return true; }
            Reaching(1, d.position, () => Do(d.kind == DeviceKind.HoldPad || d.kind == DeviceKind.Button ? CommandKind.Grip : CommandKind.Turn, i, Math.Min(1, n.value + 0.5f))); return true;
        }
        /// <summary>Tells that something was achieved: the clock that watches for dead ends starts again.</summary>
        public void Onward() { stuck = 0; goal = -1; }
        protected override float DoorCost(int i)
        {
            DeviceNow n = S.devices[i]; DeviceDef d = m.level.devices[i]; if (n.Has(DeviceFlags.Broken) || d.kind == DeviceKind.Cabinet) return 0; if (d.kind == DeviceKind.GrowthNode) return n.value > 0.35f ? float.PositiveInfinity : 0; if (d.kind == DeviceKind.Pane) return d.breakable ? 14 : float.PositiveInfinity; if (d.kind == DeviceKind.VentCover) return n.Has(DeviceFlags.Locked) ? float.PositiveInfinity : 1; if (d.kind == DeviceKind.BlastDoor || n.Has(DeviceFlags.Locked) || n.Has(DeviceFlags.Bolted) || n.Has(DeviceFlags.Jammed)) return n.value > 0.6f ? 0 : float.PositiveInfinity; return n.value > 0.62f ? 0 : 1.2f;
        }
    }
}
