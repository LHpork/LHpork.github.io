using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// The laundry behind the kitchen. Whoever has been brought out of the dark lives here between the missions: they work, rest, argue, wait and
    /// remember. Nothing hunts anybody in here. One can talk to them, bring them something, promise something, and ask one of them along.
    /// </summary>
    public sealed class Refuge : Solo
    {
        /// <summary>Whether there is anybody to visit.</summary>
        public static bool Lives(SoloSave s) => s.book.souls.Exists(x => !x.Beast && (x.fate == Fate.Refuge || x.fate == Fate.Along));
        struct Chore { public Vec3 at, look; public bool low, hands; public float least; }
        static readonly Chore[] chores =
        {
            new Chore { at = new Vec3(14.2f, 0.9f, 31.4f), look = new Vec3(14.25f, 0.8f, 32.5f), hands = true, least = 14 }, new Chore { at = new Vec3(16, 0.9f, 31.4f), look = new Vec3(15.95f, 0.8f, 32.5f), hands = true, least = 12 }, new Chore { at = new Vec3(13.2f, 0.9f, 28.2f), look = new Vec3(12.4f, 0.6f, 28), least = 18 },
            new Chore { at = new Vec3(17.4f, 0.8f, 29.2f), look = new Vec3(18.4f, 0.4f, 28), low = true, least = 24 }, new Chore { at = new Vec3(15.6f, 0.8f, 27.9f), look = new Vec3(15.6f, 0.9f, 29.5f), low = true, least = 26 }, new Chore { at = new Vec3(16.6f, 0.9f, 29.5f), look = new Vec3(16.8f, 0.5f, 30.4f), hands = true, least = 12 }, new Chore { at = new Vec3(14.1f, 0.9f, 30.2f), look = new Vec3(13, 1.1f, 30.6f), hands = true, least = 14 }, new Chore { at = new Vec3(17.6f, 0.9f, 31.5f), look = new Vec3(18.4f, 0.9f, 31), least = 12 },
        };
        readonly Dictionary<Companion, (int chore, float until, bool there)> busy = new Dictionary<Companion, (int, float, bool)>(); readonly HashSet<Companion> given = new HashSet<Companion>(); int waiting; float hearIn = 45;

        public Refuge(Match m, SoloPlan plan) : base(m, plan) { rng = new Rng(m.state.seed * 31 + 5); }
        public override bool MayWatch => false; public override bool MayDie(Actor a) => false;
        public override void Begin()
        {
            base.Begin(); director.ambient = false; director.pressure = 0; mayBlink = false; foreach (DeviceDef d in level.devices) if (d.kind == DeviceKind.VentCover || d.room == level.Find("LAUNDRY").id || d.room2 == level.Find("LAUNDRY").id) S.devices[d.id].Set(DeviceFlags.Locked, true); m.Warp(me, new Vec3(13.3f, 0.9f, 28.4f), 1.2f); Order = "The refuge."; Help = "Walk up to somebody. Your wrist has the words.";
            book.visits++; if (save.contract == null) foreach (Soul s in book.souls) if (!s.Beast && s.fate == Fate.Along) s.fate = Fate.Refuge; int i = 0; foreach (Soul s in book.souls) if (!s.Beast && s.fate == Fate.Refuge && i < MatchState.Players - 1) House(s, i++); m.place.Follow(S, true);
        }
        void House(Soul s, int i)
        {
            (uint look, ushort head, ushort back) = Story.LookOf(s); Chore at = chores[(i * 3 + book.visits) % chores.Length]; Companion c = Meet(s.name, look, head, back, at.at, i); if (c == null) return; Ensoul(c, s); c.careful = false; Mind w = s.mind; uint gone = s.seen == 0 ? 0 : book.Now > s.seen ? book.Now - s.seen : 0; Away[c] = gone;
            Episode p = w.episodes.Find(e => e.what == Deed.Promised && e.who == You); if (p != null) { bool kept = book.Now - p.when < 2700; w.episodes.Remove(p); w.Live(kept ? Deed.KeptPromise : Deed.BrokePromise, book.Now, You, s.id, Places.Of("quarters", 9), 72, kept ? 50 : -50); w.Feel(You, Tie.Trust, kept ? 0.18f : -0.2f); if (!kept) w.Feel(You, Tie.Suspicion, 0.15f); w.Settle(book.Now); }
            else if (gone > 60) w.Live(Deed.Returned, book.Now, You, s.id, Places.Of("quarters", 9), 26, 25); w.Feel(You, Tie.Familiarity, 0.05f); s.seen = book.Now; waiting++;
        }
        readonly Dictionary<Companion, float> Away = new Dictionary<Companion, float>(); readonly HashSet<Companion> met = new HashSet<Companion>();

        protected override void Run(float dt)
        {
            me.health = Math.Min(100, me.health + dt * 2); foreach (Companion c in Awake)
            {
                float d = Vec3.Distance(c.Body.pose.head, me.pose.head); if (!met.Contains(c) && Since > 1.5f && d < 5.5f && Remark_(c, Moment.Back, false, Away[c])) met.Add(c);
                // somebody who is spoken to stops what they are doing and turns round
                if (c.soul.mind.now.Has(Deed.Talked, m.time, out WorkingMemory.Thought t) && m.time - t.time < 9 && d < 4) { c.Stay(); c.Face(() => me.pose.head, 0.5f); busy.Remove(c); continue; }
                if (!busy.TryGetValue(c, out var b)) { Pick_(c); continue; } if (!b.there) { if (c.Now == Companion.Aim.Stay) { Chore k = chores[b.chore]; busy[c] = (b.chore, clock + k.least * (0.7f + 0.8f * c.soul.mind.temper[Trait.Patience]), true); c.Settle_(k.look, k.low, k.hands); } else if (clock > b.until) Pick_(c); } else if (clock > b.until) Pick_(c);
            }
            Gossip(dt); if ((hearIn -= dt) <= 0) { hearIn = rng.Range(70f, 130f); Vec3 at = new Vec3(rng.Range(4f, 11f), 1, rng.Range(20f, 30f)); Sound(rng.Chance(0.5f) ? "steps_far" : "groan", at, 0.5f, 30, 0.8f); foreach (Companion c in Awake) c.Startle(at); foreach (Companion c in Awake) if (Remark_(c, Moment.Hear)) break; }
        }
        /// <summary>Somewhere that nobody else is. Who is restless looks at the way in more often; who is tired sits down.</summary>
        void Pick_(Companion c)
        {
            int best = 0; float top = -99; Temper t = c.soul.mind.temper; busy.TryGetValue(c, out var was); for (int i = 0; i < chores.Length; i++) { bool taken = busy.ContainsKey(c) && was.chore == i; foreach (var o in busy) if (o.Key != c && o.Value.chore == i) taken = true; if (taken) continue; Chore k = chores[i]; float s = rng.Range(0f, 1f) + (k.hands ? t[Trait.Wit] * 0.3f + (1 - t[Trait.Patience]) * 0.3f : 0) + (k.low ? t[Trait.Fear] * 0.3f + t[Trait.Patience] * 0.3f : 0) + (i == 2 ? t[Trait.Loyalty] * 0.2f + t[Trait.Fear] * 0.3f + (c.soul.calling == Calling.Guard ? 0.5f : 0) : 0) + (i < 2 && c.soul.calling == Calling.Cook ? 0.3f : 0); if (s > top) { top = s; best = i; } }
            busy[c] = (best, clock + 14, false); c.Go(chores[best].at, 0.9f + 0.6f * (1 - t[Trait.Patience])); c.Because("goes to " + (best == 2 ? "watch the way in" : chores[best].low ? "sit down" : chores[best].hands ? "do something with their hands" : "look out"));
        }
        /// <summary>Once a visit, whoever can do something for the player does it. How much depends on how they stand.</summary>
        public bool May(Companion c) => c?.soul != null && !given.Contains(c); public void Help_(Companion c)
        {
            if (!May(c)) return; given.Add(c); float warm = c.soul.mind.With(You).Warmth; int more = warm > 0.45f ? 2 : 1; Remark_(c, Moment.Heal, true); switch (c.soul.calling)
            {
                case Calling.Doctor: me.health = 100; me.infection = 0; save.materials[(int)Matter.Medical] = Math.Min(99, save.materials[(int)Matter.Medical] + more); News("Bandaged. +" + more + " medical supplies", "medkit"); break; case Calling.Cook: save.materials[(int)Matter.Biological] = Math.Min(99, save.materials[(int)Matter.Biological] + 2 * more); News("+" + 2 * more + " tissue. Do not ask what is in the biscuit", "cell"); break;
                case Calling.Guard: save.materials[(int)Matter.Metal] = Math.Min(99, save.materials[(int)Matter.Metal] + 2 * more); News("+" + 2 * more + " metal", "repair"); break; case Calling.Engineer: save.materials[(int)Matter.Parts] = Math.Min(99, save.materials[(int)Matter.Parts] + 2 * more); News("+" + 2 * more + " electronics", "gear"); break;
                case Calling.Child: save.materials[(int)Matter.Cells] = Math.Min(99, save.materials[(int)Matter.Cells] + 1); News("+1 battery cell. It was in a torch that nobody needs", "cell"); break; default: save.materials[(int)Matter.Chemicals] = Math.Min(99, save.materials[(int)Matter.Chemicals] + more); News("+" + more + " chemicals", "cell"); break;
            }
            c.soul.mind.Live(Deed.Helped, book.Now, c.soul.id, You, Places.Of("quarters", 9), 26, 20); wantsSave = true;
        }
        protected override void End(Outcome o, string why) { if (Result != Outcome.None) return; foreach (Companion c in Awake) c.soul.seen = book.Now; base.End(o, why); }
        protected override void Over(float dt) { if (Since > 0.3f) m.FinishSolo(); }
    }
}
