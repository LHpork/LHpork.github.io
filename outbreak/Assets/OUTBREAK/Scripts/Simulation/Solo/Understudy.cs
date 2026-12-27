using System;

namespace Outbreak.Simulation
{
    /// <summary>
    /// Plays a run in place of a person: goes where the wrist points and works what glows. No strategy and no talent; it is there to prove that every
    /// mission, assignment and arena can be finished, and to measure how long that takes.
    /// </summary>
    public sealed class Understudy : Brain
    {
        readonly Solo solo; int goal = -1, away = -1; float still, turn, stuck, using_; string doing = ""; Vec3 lastGoal, fled; public float speed = 2.7f; /// <summary>Set when it has not come any further for a long time.</summary>
        public float Stuck => stuck; /// <summary>Which way it takes where there is a choice.</summary>
        public static string Wish = "burn"; public override string Mood => doing;
        public Understudy(Match m, Actor a) : base(m, a) { solo = m.solo; body.stand = 0.9f; }

        protected override void Mind(float dt)
        {
            body.reach = null; body.grip = false; body.headLow = false; body.look = null; stuck += dt; if (me.life == Life.Downed) { body.grip = true; body.speed = 0; body.Stop(); doing = "down"; return; } if (me.life != Life.Active) return; int dose = m.Carries(me, ItemKind.Serum); if (dose >= 0) { int h = me.item0 == dose ? 0 : 1; body.speed = 0; if ((using_ += dt) < 0.1f) Do(CommandKind.Use, -1, 0, h); else if (using_ > 4) { Do(CommandKind.Use, -1, 1, h); using_ = 0; } doing = "takes the serum"; return; } MindDoor(dt); if (body.stuckAt >= 0 && body.Moving) return;
            foreach (Brain b in m.brains) if (b is OriginBrain o && o.Falls is Vec3 blow && Vec3.Distance(blow, me.pose.head) < 3.3f) { if (away < 0 || Vec3.Distance(blow, fled) > 0.8f) { fled = blow; away = -1; float top = 0; Nav.Around(me.pose.head + Vec3.Down * 0.8f, 5.5f, 1, 1.5f, m.Scratch); foreach (int n in m.Scratch) { Vec3 q = Nav.nodes[n].position; float d = Vec3.Distance(q, blow) - Vec3.Distance(q, me.pose.head) * 0.4f; if (d > top && W.CanSee(me.pose.head, q + Vec3.Up * 0.7f)) { top = d; away = n; } } } doing = "dodges"; if (away >= 0) GoTo(away, 4, 1); goal = -1; return; } away = -1;
            if (solo is Story story && story.Choosing) { if (Wish == "hand" && solo.Mark != null) { doing = "gives its hand"; Vec3 p = solo.Mark.Value; if (Near(p, Vec3.Zero, 0.8f)) { body.reachHand = 1; body.reach = p + new Vec3(0, -0.5f, -0.4f); me.pose.right = p + new Vec3(0, -0.5f, -0.4f); } } else Work(Wish == "lock" ? S.tasks[0].d1 : S.tasks[0].d0, dt); return; }
            TaskNow t = S.tasks[0]; foreach (ushort d in new[] { t.d0, t.d1, t.d2 }) if (d != 0xFFFF && !Finished(d) && Work(d, dt)) return; if (solo.Mark != null) { Fetch(solo.Mark.Value); return; } doing = "waiting"; body.speed = 0;
        }
        bool Finished(int d) { DeviceNow n = S.devices[d]; return n.Has(DeviceFlags.Done) || n.Has(DeviceFlags.Broken) || m.level.devices[d].kind == DeviceKind.GrowthNode && n.value < 0.3f || m.level.devices[d].kind == DeviceKind.HoldPad && (n.value > 0.95f || n.value > 0.12f && n.holder < 0) || m.level.devices[d].kind == DeviceKind.Socket && n.holds != ItemKind.None; }
        bool Near(Vec3 p, Vec3 facing, float want = 1.15f) { if (Vec3.Distance(p, lastGoal) > 0.4f || goal < 0) { lastGoal = p; goal = NodeFor(p, facing); still = 0; } bool there = GoTo(goal, speed, 2) || Vec3.Distance(me.pose.head, p) < want && !body.Moving; if (there) { body.speed = 0; still += 0.033f; } return there; }
        int Free() => me.item1 < 0 ? 1 : me.item0 < 0 ? 0 : -1;

        void Fetch(Vec3 at)
        {
            Item best = null; float d = 1.4f; foreach (Item i in S.items) if (i.where == ItemWhere.World && i.kind != ItemKind.None && (Match.Precious(i.kind) || i.kind >= ItemKind.Note && i.kind <= ItemKind.Keepsake)) { float x = Vec3.Distance(i.position, at); if (x < d) { d = x; best = i; } } if (best != null) { doing = "takes " + best.kind; Take(best); return; } doing = "goes"; if (Near(at, Vec3.Zero, 0.8f) && still > 3) goal = -1;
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
