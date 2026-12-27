using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>What somebody has in their head right now: a handful of things, each for a short time. It is never saved.</summary>
    public sealed class WorkingMemory
    {
        public struct Thought { public Deed what; public ushort about; public Vec3 at; public float time, until, sure; }
        public const int Size = 7; readonly List<Thought> held = new List<Thought>(Size); public IReadOnlyList<Thought> All => held;
        /// <summary>Holds on to something. The same thing again only refreshes it; when the head is full, what runs out first goes.</summary>
        public void Hold(Deed what, ushort about, Vec3 at, float now, float seconds, float sure = 1)
        {
            var t = new Thought { what = what, about = about, at = at, time = now, until = now + seconds, sure = sure }; for (int i = 0; i < held.Count; i++) if (held[i].what == what && held[i].about == about) { held[i] = t; return; }
            held.RemoveAll(h => h.until <= now); if (held.Count >= Size) { int out_ = 0; for (int i = 1; i < held.Count; i++) if (held[i].until < held[out_].until) out_ = i; held.RemoveAt(out_); } held.Add(t);
        }
        public bool Has(Deed what, float now, out Thought t) { foreach (Thought h in held) if (h.what == what && h.until > now) { t = h; return true; } t = default; return false; } public bool Has(Deed what, float now) => Has(what, now, out _);
        public void Drop(Deed what) => held.RemoveAll(h => h.what == what); public void Clear() => held.Clear();
    }

    /// <summary>What somebody wants to remember something about. Whatever is left open does not count.</summary>
    public struct Query { public Deed? what; public ushort? who, whom; public string level; public ushort? place; public bool? told; public float least; }

    /// <summary>
    /// The memory of one character. It holds scenes, what was made of them, and how this one stands to others; nothing gets in here except through
    /// Live (it was there) or Told (somebody said so). It is small on purpose: what is unimportant fades, what repeats itself becomes a fact.
    /// Everything follows from what happened and when: the same life always leaves the same memories.
    /// </summary>
    public sealed class Mind
    {
        public const int MostFacts = 28, MostBonds = 16, MostSaid = 96; public int most = 28;
        public readonly List<Episode> episodes = new List<Episode>(); public readonly List<Fact> facts = new List<Fact>(); public readonly List<Bond> bonds = new List<Bond>(); public readonly WorkingMemory now = new WorkingMemory();
        /// <summary>Which lines have been said, when, and how often.</summary>
        readonly Dictionary<ushort, (uint when, byte n)> said = new Dictionary<ushort, (uint, byte)>(); public Temper temper = new Temper();

        // ---- remembering

        /// <summary>It was there.</summary>
        public Episode Live(Deed what, uint when, ushort who, ushort whom, ushort place, int weight, int feeling = 0, int detail = 0) => Add(new Episode { what = what, when = when, recalled = when, who = who, whom = whom, place = place, weight = (byte)Mathx.Clamp(weight, 1, 100), feeling = (sbyte)Mathx.Clamp(feeling, -100, 100), detail = (byte)detail });
        /// <summary>Somebody told it. That counts for less, the less one trusts them, and never makes a scene one has seen oneself weaker.</summary>
        public Episode Told(Episode e, ushort by, uint when)
        {
            if (e.told && e.teller == by) return null; Episode own = episodes.Find(x => x.Same(e) && x.place == e.place && Math.Abs((long)x.when - e.when) < 900); if (own != null) return null; float trust = by == Chronicle.Nobody ? 0.5f : With(by)[Tie.Trust];
            return Add(new Episode { what = e.what, who = e.who, whom = e.whom, place = e.place, when = e.when, recalled = when, detail = e.detail, weight = (byte)Math.Max(1, e.weight * (0.35f + 0.5f * trust)), feeling = (sbyte)(e.feeling / 2), told = true, teller = by });
        }
        Episode Add(Episode e)
        {
            foreach (Episode o in episodes) if (o.Same(e) && o.told == e.told && (o.place == e.place || o.times > 1) && Math.Abs((long)e.when - o.when) < 1200) { o.when = Math.Max(o.when, e.when); o.recalled = e.recalled; if (o.times < 250) o.times++; o.weight = Math.Max(o.weight, e.weight); o.feeling = (sbyte)((o.feeling + e.feeling) / 2); if (o.place != e.place) o.place = e.place; return o; }
            episodes.Add(e); while (episodes.Count > most) { Episode weak = null; float s = 1e9f; foreach (Episode o in episodes) { if (o == e) continue; float x = o.Strength(e.recalled); if (x < s) { s = x; weak = o; } } if (weak == null) break; Sum(weak, e.recalled); episodes.Remove(weak); } return e;
        }
        /// <summary>Time has passed: what has faded goes, and what had a pattern in it stays as a fact.</summary>
        public void Settle(uint when)
        {
            var seen = new Dictionary<int, int>(); foreach (Episode e in episodes) { int k = (int)e.what << 16 | e.who; seen.TryGetValue(k, out int n); seen[k] = n + e.times; } foreach (Episode e in episodes) if (seen[(int)e.what << 16 | e.who] >= 2) Sum(e, when);
            for (int i = episodes.Count - 1; i >= 0; i--) if (episodes[i].Strength(when) < 6) { Sum(episodes[i], when); episodes.RemoveAt(i); } for (int i = facts.Count - 1; i >= 0; i--) { Fact f = facts[i]; if (Fades(f.what) && when > f.when && when - f.when > 5400) { f.sure *= 0.8f; f.when = when; if (f.sure < 0.15f) facts.RemoveAt(i); } }
        }
        /// <summary>The habits of somebody are not a law. What somebody is, is.</summary>
        static bool Fades(Known k) => k >= Known.HidesInLockers;
        /// <summary>What remains of a scene when the scene itself is gone.</summary>
        void Sum(Episode e, uint when)
        {
            float s = e.told ? 0.35f : 0.6f; switch (e.what)
            {
                case Deed.FoundHidden: case Deed.Hid: Believe(Known.HidesInLockers, e.who, 0, s, when, e.told); break; case Deed.UsedDuct: Believe(Known.UsesDucts, e.who, 0, s, when, e.told); break; case Deed.Fooled: Believe(Known.ThrowsLures, e.who, 0, s, when, e.told); break; case Deed.HurtBy: Believe(Known.FightsBack, e.who, 0, s, when, e.told); break; case Deed.Burnt: Believe(Known.CarriesFire, e.who, 0, s, when, e.told); break;
                case Deed.Slipped: Believe(Known.WayOfEscape, e.who, e.place, s, when, e.told); break; case Deed.KeptPromise: Believe(Known.KeepsWord, e.who, 0, s, when, e.told); break; case Deed.BrokePromise: Believe(Known.BreaksWord, e.who, 0, s, when, e.told); break; case Deed.Gave: case Deed.Helped: case Deed.Comforted: if (e.times > 1) Believe(Known.IsKind, e.who, 0, s, when, e.told); break; case Deed.Died: Believe(Known.IsDead, e.who, e.place, e.told ? 0.6f : 1, when, e.told); break;
            }
        }

        // ---- knowing

        /// <summary>Takes something for true, or is surer of it. Something that cannot be true at the same time goes.</summary>
        public Fact Believe(Known what, ushort about, ushort where = 0, float sure = 0.6f, uint when = 0, bool told = false)
        {
            Fact f = facts.Find(x => x.what == what && x.about == about && (x.where == where || One(what))); if (f == null) { f = new Fact { what = what, about = about, where = where, sure = 0, told = told }; facts.Add(f); } bool again = f.where == where; f.where = where; f.sure = again ? 1 - (1 - f.sure) * (1 - Mathx.Clamp01(sure)) : Math.Max(sure, 0.05f); if (f.count < 250) f.count++; f.when = when; f.told &= told;
            Known not = what switch { Known.IsDead => Known.IsAlive, Known.IsAlive => Known.IsDead, Known.KeepsWord => Known.BreaksWord, Known.BreaksWord => Known.KeepsWord, _ => Known.None }; if (not != Known.None) { Fact o = facts.Find(x => x.what == not && x.about == about); if (o != null) { o.sure -= sure; if (o.sure <= 0.1f || what == Known.IsDead || what == Known.IsAlive) facts.Remove(o); } }
            if (facts.Count > MostFacts) { int weak = 0; for (int i = 1; i < facts.Count; i++) if (Worth(facts[i]) < Worth(facts[weak])) weak = i; facts.RemoveAt(weak); } return f;
        }
        static float Worth(Fact f) => f.sure + (Fades(f.what) ? 0 : 0.6f) + (f.told ? 0 : 0.2f); /// <summary>Of these there can be only one per character.</summary>
        static bool One(Known k) => k == Known.IsAt || k == Known.IsDead || k == Known.IsAlive || k == Known.Nest;
        public float Sure(Known what, ushort about = 0, ushort where = 0) { float s = 0; foreach (Fact f in facts) if (f.what == what && f.about == about && (where == 0 || f.where == where)) s = Math.Max(s, f.sure); return s; } public bool Knows(Known what, ushort about = 0) => Sure(what, about) > 0.4f;
        public Fact Of(Known what, ushort about = 0) => facts.Find(f => f.what == what && f.about == about);

        // ---- recalling

        /// <summary>The scene that fits best, or null: how present it is counts, and how well it fits. Thinking of it keeps it.</summary>
        public Episode Recall(in Query q, uint when) { Episode best = null; float top = Math.Max(q.least, 4); foreach (Episode e in episodes) { float s = Fits(e, q) * e.Strength(when); if (s > top) { top = s; best = e; } } if (best != null) best.recalled = when; return best; }
        public int Count(in Query q) { int n = 0; foreach (Episode e in episodes) if (Fits(e, q) > 0) n += e.times; return n; } public bool Remembers(Deed what, ushort who = 0) => episodes.Exists(e => e.what == what && e.who == who);
        static float Fits(Episode e, in Query q) { if (q.what != null && e.what != q.what || q.who != null && e.who != q.who || q.whom != null && e.whom != q.whom || q.told != null && e.told != q.told) return 0; if (q.level != null && !Places.In(e.place, q.level)) return 0; return q.place == null ? 1 : e.place == q.place ? 1.3f : e.place >> 8 == q.place >> 8 ? 0.6f : 0.25f; }

        // ---- standing

        public Bond With(ushort id) { Bond b = bonds.Find(x => x.to == id); if (b != null) return b; b = new Bond { to = id }; b.Set(Tie.Trust, 0.15f + temper[Trait.Trust] * 0.35f); b.Set(Tie.Fear, temper[Trait.Fear] * 0.2f); b.Set(Tie.Suspicion, (1 - temper[Trait.Trust]) * 0.3f); bonds.Add(b); if (bonds.Count > MostBonds) { int weak = -1; for (int i = 0; i < bonds.Count - 1; i++) if (bonds[i].to != 0 && (weak < 0 || bonds[i][Tie.Familiarity] < bonds[weak][Tie.Familiarity])) weak = i; if (weak >= 0) bonds.RemoveAt(weak); } return b; }
        public void Feel(ushort id, Tie t, float by) => With(id).Move(t, by * temper.Weighs(t, by));

        // ---- saying

        public static ushort Key(string line) { uint h = 2166136261; foreach (char c in line) h = (h ^ c) * 16777619; return (ushort)(h ^ h >> 16); }
        public int Said(string line) => said.TryGetValue(Key(line), out var s) ? s.n : 0; public uint SaidAt(string line) => said.TryGetValue(Key(line), out var s) ? s.when : 0;
        public void Say(string line, uint when) { ushort k = Key(line); said.TryGetValue(k, out var s); said[k] = (when, (byte)Math.Min(250, s.n + 1)); if (said.Count > MostSaid) { ushort old = 0; uint t = uint.MaxValue; foreach (var p in said) if (p.Value.when < t || p.Value.when == t && p.Key < old) { t = p.Value.when; old = p.Key; } said.Remove(old); } }

        public void Io(Wire w)
        {
            temper.Io(w); List(w, episodes, 64, () => new Episode(), (e) => e.Io(w)); List(w, facts, 64, () => new Fact(), f => f.Io(w)); List(w, bonds, 64, () => new Bond(), b => b.Io(w)); int n = said.Count; w.Count(ref n); if (n < 0 || n > 400) { w.Fail(); return; }
            if (w.writing) { var keys = new List<ushort>(said.Keys); keys.Sort(); foreach (ushort key in keys) { ushort k = key; var s = said[k]; w.UShort(ref k); w.UInt(ref s.when); w.Byte(ref s.n); } } else { said.Clear(); for (int i = 0; i < n && !w.Bad; i++) { ushort k = 0; uint t = 0; byte c = 0; w.UShort(ref k); w.UInt(ref t); w.Byte(ref c); said[k] = (t, c); } }
        }
        public static void List<T>(Wire w, List<T> l, int most, Func<T> make, Action<T> io) { int n = l.Count; w.Count(ref n); if (n < 0 || n > most) { w.Fail(); return; } if (!w.writing) l.Clear(); for (int i = 0; i < n && !w.Bad; i++) { T t = w.writing ? l[i] : make(); io(t); if (!w.writing) l.Add(t); } }
    }
}
