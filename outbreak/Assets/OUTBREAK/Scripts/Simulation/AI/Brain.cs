using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>What survivors and hunters among the bots have in common: a body, a sense of where things are, and reasons to go somewhere.</summary>
    public abstract class Brain
    {
        protected readonly Match m; protected readonly Actor me; public readonly BotBody body; protected Rng rng; protected float now => m.time;
        protected readonly List<int> way = new List<int>(256); int wayGoal = -1; float wayAge = 99, fails; protected float skill;
        protected NavGraph Nav => m.place.nav; protected CollisionWorld W => m.place.world; protected MatchState S => m.state;

        protected Brain(Match match, Actor a)
        {
            m = match; me = a; rng = new Rng((uint)(a.index * 7919 + 17) ^ match.state.seed ^ (uint)(match.time * 60)); body = new BotBody(match, a); body.Place(a.pose.head, a.pose.headRot.Yaw); skill = match.rules.botSkill; body.legs.device = DoorCost; body.legs.extra = Extra;
        }
        public abstract string Mood { get; }
        /// <summary>What goes on in there, line by line: see Inspector.</summary>
        public virtual void Tell(List<string> l) { }
        public virtual void Placed(Vec3 at, float yaw) { body.Place(at, yaw); wayGoal = -1; }
        public virtual void Knocked(Vec3 push) { body.Pause(0.4f); }
        /// <summary>Hit, but still on its feet.</summary>
        public virtual void Hit(Actor by, Vec3 at) { }
        /// <summary>For what does not bleed like the others: true if it has dealt with the blow itself.</summary>
        public virtual bool Struck(Actor by, Harm harm, float did, float impact, HitZone zone, Vec3 at) => false;
        public virtual void Launch(Vec3 v) { body.Launch(v); }
        public virtual void Heard(Actor who, Vec3 at) { }
        public virtual void Think(float dt) { wayAge += dt; Mind(dt); body.Step(dt); }
        protected abstract void Mind(float dt);
        protected abstract float DoorCost(int device);
        protected virtual float Extra(int node) => 0;

        // ---- getting there

        /// <summary>Goes to a node, looking for the way again now and then. Returns true once there. The number of searches per tick is limited for everybody together.</summary>
        protected bool GoTo(int node, float speed, float refresh = 1.6f)
        {
            body.speed = speed; if (node < 0) return true; if (!body.Moving && body.Node == node) return true;
            if (node != wayGoal || wayAge > refresh || !body.Moving) { if (node == wayGoal && fails > now) return false; if (m.TakeThought()) { wayGoal = node; wayAge = 0; if (m.Finder.Find(body.StartNode, node, body.legs, way)) body.Follow(way); else fails = now + 1.5f; } }
            return false;
        }
        protected bool Lost => fails > now;
        /// <summary>The nearest place to that where this body fits. Whoever is large does not get into every corner, but as near as it can.</summary>
        protected int NodeNear(Vec3 p)
        {
            int n = Nav.Nearest(p, 2.4f, 0.8f, 3); if (n < 0 || Fits(n)) return n; Nav.Around(p, 2.8f, 0.8f, 3, m.Scratch); int best = n; float near = 99; foreach (int i in m.Scratch) { if (!Fits(i)) continue; float d = Vec3.Distance(Nav.nodes[i].position.WithY(p.y), p) + Math.Abs(Nav.nodes[i].position.y - Nav.nodes[n].position.y); if (d < near && (Nav.nodes[i].room == Nav.nodes[n].room || W.CanSee(p, Nav.nodes[i].position + Vec3.Up * 0.8f))) { near = d; best = i; } } return best;
        }
        bool Fits(int i) => Nav.nodes[i].clear >= body.legs.radius - 0.01f && Nav.nodes[i].headroom >= body.legs.height;
        /// <summary>The best node to work on something from: within reach, and on this body's side of the wall.</summary>
        protected int NodeFor(Vec3 p, Vec3 facing)
        {
            Nav.Around(p + facing * 0.45f, 0.9f, 0.6f, 2.2f, m.Scratch); int best = -1; float near = 9; foreach (int i in m.Scratch) { Vec3 q = Nav.nodes[i].position; if (Nav.nodes[i].headroom < body.legs.height || Nav.nodes[i].clear < body.legs.radius) continue; float d = Vec3.Distance(q + Vec3.Up * 0.6f, p); if (d < near) { near = d; best = i; } } return best >= 0 ? best : NodeNear(p);
        }
        protected bool SeesPoint(Vec3 p, float range = 25) { Vec3 e = me.pose.head; return Vec3.SqrDistance(e, p) < range * range && W.CanSee(e, p); }

        /// <summary>A door in the way: push it, or do what this creature does with doors.</summary>
        protected void MindDoor(float dt)
        {
            int d = body.stuckAt; if (d < 0) { door = 0; return; } door += dt; DeviceDef def = m.level.devices[d]; DeviceNow n = S.devices[d]; Vec3 p = m.DevicePlace(d); Vec3 at = p; at.x = Mathx.Clamp(me.pose.head.x, p.x - def.half.x, p.x + def.half.x); at.y = Mathx.Clamp(me.pose.head.y, p.y - def.half.y, p.y + def.half.y); at.z = Mathx.Clamp(me.pose.head.z, p.z - def.half.z, p.z + def.half.z); body.look = at;
            body.reach = Vec3.Lerp(me.pose.head + (at - me.pose.head) * 0.35f, at, Mathx.Clamp01((float)Math.Sin(door * 7) + 0.4f)); if (door > 0.18f) Force(d, at);
            if (door > (me.Infected ? 9 : 2.2f) || door > 1.2f && me.Survivor && (n.Has(DeviceFlags.Locked) || n.Has(DeviceFlags.Bolted) || n.Has(DeviceFlags.Jammed))) { door = 0; wayAge = 99; body.Stop(); body.stuckAt = -1; }
        }
        float door;
        protected virtual void Force(int d, Vec3 at) { m.Apply(me.index, new Command { kind = CommandKind.Hit, hand = body.reachHand, target = d, value = 5, position = at }); }
        protected void Do(CommandKind k, int target = -1, float value = 0, int hand = 1, Vec3 at = default, Vec3 dir = default) => m.Apply(me.index, new Command { kind = k, target = target, value = value, hand = hand, position = at, direction = dir, time = (uint)(m.time * 1000) });
    }

    public sealed partial class Match
    {
        PathFinder finder; public PathFinder Finder => finder ??= new PathFinder(place.nav); public readonly List<int> Scratch = new List<int>(128); float thoughtAt; int thoughts;
        /// <summary>Two searches for a way per tick, for all bots together: the rest wait their turn, so that a crowd never costs a frame.</summary>
        public bool TakeThought() { if (thoughtAt != time) { thoughtAt = time; thoughts = 0; } return thoughts++ < 2; }
    }
}
