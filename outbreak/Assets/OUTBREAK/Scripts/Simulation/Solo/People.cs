using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// The people somebody meets: what they notice, what they make of it, and what they say about it. Each of them sees and hears for themself; a thing
    /// that nobody told them, and that they could not witness, they do not know.
    /// </summary>
    public abstract partial class Solo
    {
        protected const ushort You = Chronicle.You; int slain; float glance, quietFor = 6, apartIn, gossipIn = 14; readonly Dictionary<ushort, float> apart = new Dictionary<ushort, float>(), noticed = new Dictionary<ushort, float>(), slipped = new Dictionary<ushort, float>(); readonly HashSet<ushort> greeted = new HashSet<ushort>(), known = new HashSet<ushort>();
        static ushort IdOf(string name) { for (ushort i = Chronicle.Mara; i <= Chronicle.Nine; i++) if (Chronicle.IdName(i) == name) return i; return Chronicle.Nobody; }

        /// <summary>Puts a soul behind somebody who has just come into the place.</summary>
        protected Soul Ensoul(Companion c, Soul s) { if (c == null || s == null) return null; souls[c.Body.index] = s; c.soul = s; s.mind.now.Clear(); return s; }
        public IEnumerable<Companion> Awake { get { foreach (Companion c in people) if (c.soul != null && c.Body.used && c.Body.life == Life.Active) yield return c; } }
        public Companion Of(ushort id) => people.Find(c => c.soul != null && c.soul.id == id && c.Body.used);
        Mood Mood_(Companion c, float away = 0) => new Mood { who = c.soul, now = book.Now, away = away, health = me.health, infection = me.infection };

        /// <summary>Says what fits, if there is anything. Not while others talk, and not all the time.</summary>
        public bool Remark_(Companion c, Moment on, bool must = false, float away = 0)
        {
            if (c?.soul == null || c.Body.life != Life.Active) return false; if (!must && (quietFor > 0 || speeches.Count > 0)) return false; Remark r = Remark.Choose(Mood_(c, away), on, must); if (r == null) return false; Utter(c, r.line, r.words); c.soul.mind.Say(r.Id, book.Now); quietFor = must ? 5 : on >= Moment.Down && on <= Moment.Lure ? 6 : 14; return true;
        }
        void Utter(Companion c, string line, string words, float after = 0, Companion to = null) { Func<Vec3> mouth = () => c.Body.used ? c.Body.pose.head : me.pose.head; string text = words; if (line != null) { Say(line, mouth, after); text = Script.Line(line).text; } else Speak("", words, c.Body.name, mouth, after); c.Face(to != null ? (Func<Vec3>)(() => to.Body.pose.head) : () => me.pose.head, 1.6f + text.Length * 0.06f); }

        partial void People(in GameEvent e)
        {
            if (people.Count == 0) return; Vec3 at = e.position; switch (e.kind)
            {
                case EventKind.Died: { if (e.actor < 0) return; Soul beast = SoulOf(m.Actors[e.actor]); foreach (Companion c in Awake) { if (!Senses.Sees(m, c.Body, at, 20)) continue; ushort by = e.target == me.index ? You : Chronicle.Nobody; c.soul.mind.Live(Deed.SawKill, book.Now, by, beast?.id ?? Chronicle.Nobody, Here_(c), 62, 20); if (by == You) { c.soul.mind.Feel(You, Tie.Respect, 0.16f); c.soul.mind.Feel(You, Tie.Trust, 0.06f); c.soul.mind.Feel(You, Tie.Fear, 0.05f); Remark_(c, Moment.Killed); } } break; }
                case EventKind.Downed: if (e.actor == me.index) foreach (Companion c in Awake) { bool sees = Senses.Sees(m, c.Body, me.pose.head, 18); if (!sees && Senses.Hears(m, c.Body, me.pose.head, 14) <= 0) continue; c.soul.mind.Live(Deed.SawFall, book.Now, You, Chronicle.Nobody, Here_(c), 70, -60); c.soul.mind.Feel(You, Tie.Loyalty, 0.04f); Remark_(c, Moment.Down, true); } break;
                case EventKind.Rescued: if (e.actor == me.index) { foreach (Companion c in Awake) if (Senses.Sees(m, c.Body, me.pose.head, 14)) Remark_(c, Moment.Up); } else if (e.target == me.index && e.actor >= 0) { int who = e.actor; Companion c = people.Find(p => p.Body.index == who); if (c?.soul != null) { c.soul.mind.Live(Deed.Rescued, book.Now, You, c.soul.id, Here_(c), 92, 80); c.soul.mind.Feel(You, Tie.Gratitude, 0.4f); c.soul.mind.Feel(You, Tie.Trust, 0.2f); } } break;
                case EventKind.PowerOut: if (e.target >= 0) foreach (Companion c in Awake) { Room r = level.RoomAt(c.Body.pose.head); if (r == null || (int)r.zone != e.target) continue; c.soul.mind.Live(Deed.PowerFailed, book.Now, Chronicle.Nobody, Chronicle.Nobody, Here_(c), 20, -20); c.soul.mind.now.Hold(Deed.PowerFailed, 0, at, m.time, 30); Remark_(c, Moment.Dark); } break;
                case EventKind.DoorBroken: case EventKind.GlassBroken: if (e.actor == me.index) foreach (Companion c in Awake) if (Senses.Hears(m, c.Body, at, 16) > 0.2f) { c.Startle(at); Remark_(c, Moment.Loud); } break;
                case EventKind.Scream: case EventKind.Slam: case EventKind.ChargeCrash: { Soul b = e.actor >= 0 ? SoulOf(m.Actors[e.actor]) : null; foreach (Companion c in Awake) { if (Senses.Hears(m, c.Body, at, 34) <= 0) continue; c.soul.mind.Live(Deed.HeardBeast, book.Now, Senses.Sees(m, c.Body, at) ? b?.id ?? Chronicle.Nobody : Chronicle.Nobody, Chronicle.Nobody, Here_(c), 18, -20); c.Startle(at); if (!Senses.Sees(m, c.Body, at)) Remark_(c, Moment.Hear); } break; }
            }
        }
        ushort Here_(Companion c) => Places.Of(level, c.Body.pose.head);

        /// <summary>Three times a second: what they see from where they stand.</summary>
        void Notice_(float dt)
        {
            quietFor -= dt; if ((glance -= dt) > 0) return; float gone = 0.33f - glance; glance = 0.33f; bool hunted = director.Dread >= Dread.Hunt && director.Dread <= Dread.Chase; foreach (Companion c in people)
            {
                if (c.soul == null || !c.Body.used || c.Body.life != Life.Active) continue; Mind w = c.soul.mind; bool sees = Senses.Sees(m, c.Body, me.pose.head, 22); foreach (Actor a in m.Actors)
                {
                    if (!a.used || !a.Infected || a.life != Life.Active || a.hidden > 0.5f || !Senses.Sees(m, c.Body, a.pose.head, 20)) continue; Soul b = SoulOf(a); if (b == null) continue; Because(c, "sees " + b.name); bool before = b.id < 60000 && w.episodes.Exists(x => x.what == Deed.SawBeast && x.who == b.id && book.Now > x.when + 200); if (!w.now.Has(Deed.SawBeast, m.time)) { w.Live(Deed.SawBeast, book.Now, b.id, Chronicle.Nobody, Here_(c), 48, -40, (int)a.creature); if (before) Remark_(c, Moment.Again); } w.now.Hold(Deed.SawBeast, b.id, a.pose.head, m.time, 12);
                    if (Brain(a)?.body.Perched == true && Vec3.Distance(a.pose.head, me.pose.head) < 9 && !Sees(a.pose.head, 12)) Remark_(c, Moment.Above);
                    if (hunted && sees) w.now.Hold(Deed.Hunted, You, me.pose.head, m.time, 30);
                }
                // where the player goes, and for how long they stay away
                if (sees) { int into = HiddenIn; if (into >= 0 && noticed.TryGetValue(c.soul.id, out float d) && (int)d != into) { w.Live(Deed.Hid, book.Now, You, Chronicle.Nobody, Here_(c), 34, 0, into); if (!hunted) Remark_(c, Moment.Locker); } noticed[c.soul.id] = into; w.now.Hold(Deed.Met, You, me.pose.head, m.time, 20); }
                float away = apart.TryGetValue(c.soul.id, out float t) ? t : 0; if (!sees && Vec3.Distance(c.Body.pose.head, me.pose.head) > 7) apart[c.soul.id] = away + gone; else if (sees) { if (away > 60 && Vec3.Distance(c.Body.pose.head, me.pose.head) < 6) { w.Live(Deed.Returned, book.Now, You, c.soul.id, Here_(c), 20, 20); if (!hunted) Remark_(c, Moment.Found, false, away); } if (Vec3.Distance(c.Body.pose.head, me.pose.head) < 6) apart[c.soul.id] = 0; }
                if (me.life == Life.Active && Vec3.Distance(c.Body.pose.head, me.pose.head) < 8 && (apartIn += gone) > 30) { apartIn = 0; w.Feel(You, Tie.Familiarity, 0.02f); }
                c.Brave(hunted);
            }
        }
        static void Because(Companion c, string text) => c.Because(text);

        /// <summary>The player has got away. Whoever had seen them hunted, and sees them again now, knows it.</summary>
        void GotAway() { foreach (Companion c in Awake) if (c.soul.mind.now.Has(Deed.Hunted, m.time)) { c.soul.mind.Live(Deed.Slipped, book.Now, You, Chronicle.Nobody, Here_(c), 55, 30); c.soul.mind.Feel(You, Tie.Respect, 0.08f); } }

        /// <summary>A creature that both have met before. The cameras have seen it too; so has whoever sits behind them.</summary>
        void Known_(Actor a) { Soul s = SoulOf(a); if (s == null || s.id >= 60000 || s.met < 2 || !known.Add(s.id)) return; bool lost = s.mind.Remembers(Deed.Slipped, You), hurt = (Maim)s.maim != 0 || s.whole < 80; News(s.name + ". You have met before" + (hurt ? ", and it shows" : lost ? ". It remembers" : ""), "eye"); if (lost) Watched("v_camera", 3); }
        /// <summary>The voice behind the cameras says what it has seen, once in a career.</summary>
        void Watched(string line, float after) { Mind w = book.Person(Chronicle.Voss).mind; if (!(this is Story y) || y.info.index < 2 || y.info.index > 7 || speeches.Count > 0 || w.Said(line) != 0) return; w.Say(line, book.Now); Say(line, null, after); }

        // ---- to do with one of them

        /// <summary>Whoever stands in front of the player, close enough to be spoken to.</summary>
        public Companion Facing_ { get { Companion best = null; float top = 0.45f; foreach (Companion c in Awake) { Vec3 to = c.Body.pose.head - me.pose.head; float d = to.Length; if (d > 3.2f || !m.place.world.CanSee(me.pose.head, c.Body.pose.head)) continue; float s = Vec3.Dot(to / Math.Max(d, 0.01f), me.pose.headRot.Forward) + (d < 1.6f ? 0.3f : 0); if (s > top) { top = s; best = c; } } return best; } }
        /// <summary>How are you? What do you know? The answers take turns, and there is not always one.</summary>
        public void Ask(Companion c)
        {
            if (c?.soul == null || c.Body.life != Life.Active) return; Mind w = c.soul.mind; bool advice = w.now.Has(Deed.Talked, m.time); w.now.Hold(Deed.Talked, You, me.pose.head, m.time, 40); if (!advice) { w.Live(Deed.Talked, book.Now, You, c.soul.id, Here_(c), 14, 15); w.Feel(You, Tie.Familiarity, 0.06f); w.Feel(You, Tie.Trust, 0.02f); } if (!Remark_(c, advice ? Moment.Advice : Moment.Talk, true)) Remark_(c, Moment.Talk, true); wantsSave = true;
        }
        /// <summary>What the player holds changes hands.</summary>
        public bool Offer(Companion c, int hand)
        {
            int i = me.Item(hand); if (c?.soul == null || i < 0 || c.Body.life != Life.Active) return false; Item it = S.items[i]; if (Weapon.Is(it.kind) || !Pocketable(it.kind) || Match.Precious(it.kind) && !(this is Refuge)) return false; ItemKind k = it.kind; Vanish(it); Mind w = c.soul.mind; bool good = k == ItemKind.Medkit || k == ItemKind.Serum || k == ItemKind.Stabiliser || k == ItemKind.Flower; w.Live(Deed.Gave, book.Now, You, c.soul.id, Here_(c), good ? 60 : 40, 45, (int)k); w.Feel(You, Tie.Gratitude, good ? 0.2f : 0.1f); w.Feel(You, Tie.Trust, good ? 0.12f : 0.06f); w.Feel(You, Tie.Suspicion, -0.1f);
            foreach (Companion o in Awake) if (o != c && Senses.Sees(m, o.Body, c.Body.pose.head, 10)) { o.soul.mind.Live(Deed.Gave, book.Now, You, c.soul.id, Here_(o), 22, 15, (int)k); o.soul.mind.Feel(You, Tie.Trust, 0.03f); } if (c.Body.health < 100 && k == ItemKind.Medkit) c.Body.health = 100; Remark_(c, Moment.Gift, true); m.Say(EventKind.ItemTaken, c.Body.index, i, c.Body.pose.head); wantsSave = true; return true;
        }
        public void Promise(Companion c) { if (c?.soul == null || Promised(c)) return; Mind w = c.soul.mind; w.Live(Deed.Promised, book.Now, You, c.soul.id, Here_(c), 90, 25); Remark_(c, Moment.Promise, true); wantsSave = true; }
        public bool Promised(Companion c) => c?.soul != null && c.soul.mind.Remembers(Deed.Promised, You);
        /// <summary>Whether this one would come along (more than 0), and what speaks for and against it.</summary>
        public static float Would(Soul s, out string why)
        {
            Mind w = s.mind; Temper t = w.temper; Bond b = w.With(You); if (s.calling == Calling.Child) { why = "is a child"; return -1; } float v = b[Tie.Trust] * 0.9f + b[Tie.Loyalty] * 0.4f + b[Tie.Gratitude] * 0.35f + b[Tie.Respect] * 0.25f + t[Trait.Risk] * 0.35f + t[Trait.Confidence] * 0.2f - t[Trait.Fear] * 0.55f - b[Tie.Fear] * 0.3f - b[Tie.Suspicion] * 0.4f; float left = 0, fall = 0; foreach (Episode e in w.episodes) { if (e.what == Deed.LeftBehind && e.who == You) left += e.told ? 0.5f : 0.8f; if (e.what == Deed.SawFall) fall = 0.08f; } if (w.Knows(Known.BreaksWord, You)) left += 0.12f; if (w.Knows(Known.KeepsWord, You)) v += 0.1f; v -= left + fall + 0.52f; why = v > 0 ? b[Tie.Trust] > 0.5f ? "trusts you" : "dares to" : left > 0.2f ? "knows what happened to somebody you took along" : t[Trait.Fear] > 0.5f ? "is too afraid" : "does not trust you enough"; return v;
        }
        /// <summary>Come with me. Not everybody does.</summary>
        public bool Invite(Companion c)
        {
            if (c?.soul == null) return false; bool yes = Would(c.soul, out string why) > 0; c.Because((yes ? "comes along: " : "refuses: ") + why); if (yes) { foreach (Soul s in book.souls) if (s.fate == Fate.Along && !s.Beast) s.fate = Fate.Refuge; c.soul.fate = Fate.Along; News(c.soul.name + " comes with you on the next expedition", "people"); } else { c.soul.mind.Live(Deed.Refused, book.Now, c.soul.id, You, Here_(c), 24, -5); c.soul.mind.now.Hold(Deed.Refused, You, me.pose.head, m.time, 240); } Remark_(c, yes ? Moment.Yes : Moment.No, true); wantsSave = true; return yes;
        }
        public void Send(Companion c, bool wait) { if (c == null) return; if (wait) { c.Stay(); Remark_(c, Moment.Hold, true); } else c.Follow(); }

        // ---- among themselves

        /// <summary>People who stand together talk: about each other, and about what one of them knows and the other does not.</summary>
        protected void Gossip(float dt)
        {
            if ((gossipIn -= dt) > 0 || quietFor > 0 || speeches.Count > 0 || director.Dread > Dread.Unease) return; gossipIn = rng.Range(24f, 46f); var here = new List<Companion>(); foreach (Companion c in Awake) if (!c.soul.mind.now.Has(Deed.Talked, m.time)) here.Add(c); if (here.Count < 2) return; bool Two(Companion a, Companion b) => Vec3.Distance(a.Body.pose.head, b.Body.pose.head) < 8 && m.place.world.CanSee(a.Body.pose.head, b.Body.pose.head);
            Exchange x = Exchange.Choose(book, id => here.Exists(c => c.soul.id == id)); if (x != null && Two(Of(x.a), Of(x.b)))
            {
                float at = 0; foreach ((ushort who, string line) in x.lines) { Companion s = Of(who), o = Of(who == x.a ? x.b : x.a); Utter(s, line, null, at, o); at = 0.35f; } Of(x.a).Face(() => Of(x.b)?.Body.pose.head ?? me.pose.head, 12); Of(x.b).Face(() => Of(x.a)?.Body.pose.head ?? me.pose.head, 12); foreach ((ushort p, ushort q) in new[] { (x.a, x.b), (x.b, x.a) }) { Mind w = Of(p).soul.mind; w.Say(x.Id, book.Now); w.Live(x.deed, book.Now, x.a, x.b, Here_(Of(p)), x.deed == Deed.Talked ? 16 : 45, x.trust < 0 ? -30 : 30); w.Feel(q, Tie.Trust, x.trust); w.Feel(q, Tie.Familiarity, 0.08f); if (x.trust < 0) w.Feel(q, Tie.Hostility, 0.08f); else w.Feel(q, Tie.Hostility, -0.1f); } quietFor = 16; return;
            }
            rng.Shuffle(here); Companion a = here[0], b = here[1]; if (!Two(a, b)) return; Pass_(a, b); a.Face(() => b.Body.pose.head, 5); b.Face(() => a.Body.pose.head, 5);
        }
        /// <summary>One tells another the most present thing that the other does not know. Who keeps things back does not always.</summary>
        public Episode Pass_(Companion a, Companion b)
        {
            Mind x = a.soul.mind, y = b.soul.mind; x.With(b.soul.id).Move(Tie.Familiarity, 0.03f); if (x.temper[Trait.Honesty] < 0.35f && rng.Chance(0.5f)) { a.Because("keeps something back"); return null; } Episode best = null; float top = 14; foreach (Episode e in x.episodes) { if (e.told || e.what == Deed.Talked || e.what == Deed.Refused || y.episodes.Exists(o => o.Same(e) && o.place == e.place)) continue; float s = e.Strength(book.Now); if (s > top) { top = s; best = e; } } if (best == null) return null; Episode got = y.Told(best, a.soul.id, book.Now); if (got == null) return null; a.Because("tells " + b.soul.name + " about " + best.what); b.Because("hears from " + a.soul.name + " about " + best.what); if (best.who == You) { if (best.what == Deed.Rescued || best.what == Deed.Freed || best.what == Deed.KeptPromise) y.Feel(You, Tie.Trust, 0.08f); if (best.what == Deed.LeftBehind || best.what == Deed.BrokePromise) { y.Feel(You, Tie.Trust, -0.12f); y.Feel(You, Tie.Suspicion, 0.12f); } } return got;
        }

        /// <summary>What everybody who was there knows for certain from now on. Said twice, it still happened once.</summary>
        protected void Mark_(Soul s, Deed what, int weight, int feeling, float trust = 0, float thanks = 0, ushort? place = null) { if (s == null || s.mind.Remembers(what, You)) return; s.mind.Live(what, book.Now, You, s.id, place ?? Here, weight, feeling); if (trust != 0) s.mind.Feel(You, Tie.Trust, trust); if (thanks != 0) s.mind.Feel(You, Tie.Gratitude, thanks); }
    }
}
