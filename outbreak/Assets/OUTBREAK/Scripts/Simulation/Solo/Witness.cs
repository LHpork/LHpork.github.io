using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// The part of a run that remembers. Bodies come and go; behind each of them stands a soul in the chronicle. What happens is passed on only to
    /// those who could see or hear it from where they are.
    /// </summary>
    public abstract partial class Solo
    {
        /// <summary>The chronicle this run is written into. When a mission is played over again it is a copy, so that nobody has lived anything twice.</summary>
        public Chronicle book { get; protected set; } readonly Soul[] souls = new Soul[MatchState.Actors]; readonly Dictionary<int, float> moved = new Dictionary<int, float>();
        public Soul SoulOf(Actor a) => a != null && a.used ? souls[a.index] : null; public Actor BodyOf(ushort id) { foreach (Actor a in m.Actors) if (a.used && souls[a.index]?.id == id) return a; return null; }
        /// <summary>Whether the creatures down here are the ones that will be met again. In an arena they are not.</summary>
        protected virtual bool Lasting => true;
        /// <summary>The locker the player sits in with the door shut, or -1.</summary>
        public int HiddenIn => director.HiddenIn; public ushort Here => Places.Of(level, me.pose.head);
        /// <summary>Whether the player has touched this since then. It shows; who looks at it can tell.</summary>
        public bool MovedSince(int device, float time) => moved.TryGetValue(device, out float t) && t >= time;

        /// <summary>Gives a creature its past: who it is, what it has learned, and what has not healed.</summary>
        void Bind(Actor a)
        {
            HunterBrain h = Brain(a); if (h == null) { souls[a.index] = null; return; } Breed b = Breed.Of(a.variant); bool kept = Lasting && !b.boss && a.Kin != Variant.Spawn && a.creature != Creature.Origin; Soul s = kept ? book.Beast(a.creature, a.Kin, level.id, x => Array.IndexOf(souls, x) >= 0) : new Soul { id = (ushort)(60000 + a.index), name = Beast.Of(a.creature, a.Kin).name, kind = a.creature, kin = a.Kin, fate = Fate.Along, mind = new Mind { most = 14, temper = Temper.Born((uint)(m.state.seed + a.index)) } }; souls[a.index] = s; h.soul = s; if (!kept) return;
            a.name = s.name; a.maim = (Maim)s.maim; a.health = Math.Max(45, (int)s.whole); a.look = a.look == 0 ? (byte)(s.id % 3 == 0 ? 0 : s.id % 3) : a.look;
        }
        /// <summary>A body goes. What it has been through stays.</summary>
        void Part_(Actor a) { Soul s = souls[a.index]; souls[a.index] = null; if (s == null || !s.Beast || s.fate == Fate.Dead) return; s.maim = (byte)a.maim; s.whole = (byte)Mathx.Clamp((int)a.health, 1, 100); s.mind.now.Clear(); s.mind.Settle(book.Now); }
        void Slain(Actor a, int by)
        {
            Soul s = SoulOf(a); if (s == null || s.fate == Fate.Dead) return; s.fate = Fate.Dead; s.whole = 0; if (!Lasting || s.id >= 60000) return; book.Site(level.id).Set(Change.Remains, a.index, a.pose.head, book.Now, (int)a.creature); if (s.met > 1 && by == me.index) News(s.name + " is dead. It will not learn anything else", "skull");
        }

        /// <summary>Something has happened. Who is here to notice?</summary>
        void Witness(in GameEvent e)
        {
            if (e.actor == me.index && e.target >= 0 && e.target < level.devices.Count && (e.kind == EventKind.DeviceUsed || e.kind == EventKind.DoorHit || e.kind == EventKind.DoorBroken)) moved[e.target] = m.time;
            if (e.kind == EventKind.Scream && e.actor >= 0) { Actor by = m.Actors[e.actor]; foreach (HunterBrain h in Hunters) if (h.Body != by && Senses.Hears(m, h.Body, e.position, 42) > 0) h.Called(e.position, by); }
            Scar(e); People(e);
        }
        partial void People(in GameEvent e);
        /// <summary>The run is over, one way or the other: everybody takes with them what they know.</summary>
        protected void Disperse() { foreach (Actor a in m.Actors) if (a.used && souls[a.index] != null) { if (souls[a.index].Beast) Part_(a); else { souls[a.index].seen = book.Now; souls[a.index].mind.Settle(book.Now); } } }
    }
}
