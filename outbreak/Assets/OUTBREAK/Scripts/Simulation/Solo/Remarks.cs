using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>What a remark is an answer to.</summary>
    public enum Moment : byte { Back, Found, Talk, Advice, Hear, See, Above, Dark, Loud, Killed, Down, Up, Lure, Gift, Yes, No, NotYet, Refuse, Promise, Hold, Locker, Again, Idle, Heal }

    /// <summary>Somebody who is about to say something, and everything they may base it on: their own memory, never anything else.</summary>
    public sealed class Mood
    {
        public Soul who; public uint now; /// <summary>For how long the player had been gone when they came back, in seconds of the career.</summary>
        public float away; /// <summary>How the player looks to somebody who is standing in front of them.</summary>
        public float health = 100, infection; public Mind mind => who.mind; public Bond You => who.mind.With(Chronicle.You); public float this[Trait t] => who.mind.temper[t];
        public bool Saw(Deed d, ushort by = Chronicle.You) => mind.episodes.Exists(e => e.what == d && e.who == by && !e.told); public bool Heard(Deed d, ushort by = Chronicle.You) => mind.episodes.Exists(e => e.what == d && e.who == by);
        /// <summary>Whether something of the sort happened not long ago.</summary>
        public bool Fresh(Deed d, float within, ushort? by = null) => mind.episodes.Exists(e => e.what == d && (by == null || e.who == by) && now - e.when < within);
    }

    /// <summary>One thing that can be said. It fits a moment, it asks for something the speaker really knows, and it is not said again before a long time has passed.</summary>
    public sealed class Remark
    {
        public ushort who; /// <summary>The name of a line in the script, or plain words for somebody who has no recording.</summary>
        public string line, words; public Moment on; public Func<Mood, bool> fits; public int weight = 10; /// <summary>Seconds of the career before it may be heard again. 0 = never.</summary>
        public uint again;
        public string Id => line ?? words;

        static readonly List<Remark> all = new List<Remark>(); public static IReadOnlyList<Remark> All => all;
        static void L(ushort who, string line, Moment on, int weight, uint again, Func<Mood, bool> fits = null) => all.Add(new Remark { who = who, line = line, on = on, weight = weight, again = again, fits = fits });
        static void W(string words, Moment on, int weight, uint again, Func<Mood, bool> fits = null) => all.Add(new Remark { who = Chronicle.FirstStranger, words = words, on = on, weight = weight, again = again, fits = fits });

        static Remark()
        {
            const ushort M = Chronicle.Mara, I = Chronicle.Ines, T = Chronicle.Tomas, N = Chronicle.Anna; const uint Never = 0, Long = 5400, Some = 1500, Soon = 240;
            // ---- Mara
            L(M, "m_kept", Moment.Back, 40, Long, m => m.Fresh(Deed.KeptPromise, 60)); L(M, "m_late", Moment.Back, 40, Long, m => m.Fresh(Deed.BrokePromise, 60)); L(M, "m_wreck", Moment.Back, 30, Some, m => m.health < 45 || m.infection > 0.5f); L(M, "m_long", Moment.Back, 26, Long, m => m.away > 900 && m.away < 1700); L(M, "m_back", Moment.Back, 12, Some, m => m.You[Tie.Trust] > 0.3f); L(M, "m_long", Moment.Found, 30, Long, m => m.away > 900 && m.away < 1700); L(M, "m_gone", Moment.Found, 15, 420, m => m.away > 60);
            L(M, "m_away", Moment.Talk, 32, Never, m => m.Heard(Deed.Slipped)); L(M, "m_locker", Moment.Talk, 26, Never, m => m.mind.Count(new Query { what = Deed.Hid, who = Chronicle.You }) >= 2 || m.mind.Knows(Known.HidesInLockers)); L(M, "m_friend", Moment.Talk, 22, Never, m => m.You[Tie.Trust] > 0.55f && m.You[Tie.Familiarity] > 0.3f); L(M, "m_years", Moment.Talk, 18, Never, m => m.You[Tie.Familiarity] > 0.15f); L(M, "m_fine", Moment.Talk, 12, Long); L(M, "m_tip", Moment.Advice, 12, Long); L(M, "m_tip2", Moment.Advice, 20, Long, m => m.Heard(Deed.UsedDuct) || m.mind.Knows(Known.UsesDucts)); L(M, "m_locker", Moment.Locker, 20, Never, m => m.mind.Count(new Query { what = Deed.Hid, who = Chronicle.You }) >= 2);
            L(M, "m_same", Moment.Again, 30, Long); L(M, "m_above", Moment.Above, 40, 600); L(M, "m_dark", Moment.Dark, 20, 900); L(M, "m_loud", Moment.Loud, 20, 1200); L(M, "m_killed", Moment.Killed, 20, Long); L(M, "m_getup", Moment.Down, 50, 45); L(M, "m_never", Moment.Up, 30, 600); L(M, "m_over", Moment.Lure, 50, 60); L(M, "m_thanks", Moment.Gift, 20, Soon); L(M, "m_yes", Moment.Yes, 20, 30); L(M, "m_nodeal", Moment.No, 30, 30, m => m.Heard(Deed.LeftBehind)); L(M, "m_notyet", Moment.No, 20, 30); L(M, "m_promise", Moment.Promise, 20, 30); L(M, "m_hold", Moment.Hold, 20, 15);
            // ---- Ines
            L(I, "i_nobody", Moment.Back, 34, Never, m => m.Saw(Deed.Rescued)); L(I, "i_back", Moment.Back, 14, Some); L(I, "i_look", Moment.Talk, 30, Never, m => m.infection > 0.3f || m.Fresh(Deed.Returned, 900)); L(I, "i_study", Moment.Talk, 20, Never, m => m.You[Tie.Familiarity] > 0.12f); L(I, "i_fine", Moment.Talk, 12, Long); L(I, "i_tip", Moment.Advice, 14, Long); L(I, "i_tip2", Moment.Advice, 18, Long, m => m.mind.facts.Exists(f => f.about == 0 && f.what >= Known.HidesInLockers) || m.Heard(Deed.Slipped)); L(I, "i_hear", Moment.Hear, 20, 700); L(I, "i_same", Moment.Again, 30, Never); L(I, "i_still", Moment.Heal, 20, 30); L(I, "i_thank", Moment.Gift, 20, Soon); L(I, "i_yes", Moment.Yes, 20, 30); L(I, "i_no", Moment.No, 20, 30); L(I, "i_promise", Moment.Promise, 20, 30);
            // ---- Tomas
            L(T, "t_kept", Moment.Back, 40, Long, m => m.Fresh(Deed.KeptPromise, 60)); L(T, "t_late", Moment.Back, 40, Long, m => m.Fresh(Deed.BrokePromise, 60)); L(T, "t_back", Moment.Back, 14, Some); L(T, "t_friend", Moment.Talk, 26, Never, m => m.You[Tie.Trust] > 0.6f && m.You[Tie.Familiarity] > 0.25f); L(T, "t_fine", Moment.Talk, 12, Long); L(T, "t_feed", Moment.Heal, 20, 30); L(T, "t_tip", Moment.Advice, 14, Long); L(T, "t_hear", Moment.Hear, 20, 700); L(T, "t_no", Moment.No, 20, 30); L(T, "t_thank", Moment.Gift, 20, Soon); L(T, "t_promise", Moment.Promise, 20, 30);
            // ---- Anna
            L(N, "n_kept", Moment.Back, 40, Long, m => m.Fresh(Deed.KeptPromise, 60)); L(N, "n_back", Moment.Back, 14, Some); L(N, "n_drawn", Moment.Talk, 20, Never); L(N, "n_fine", Moment.Talk, 12, Long); L(N, "n_tip", Moment.Advice, 14, Long); L(N, "n_hear", Moment.Hear, 20, 1500); L(N, "n_no", Moment.No, 20, 30); L(N, "n_thank", Moment.Gift, 20, Soon); L(N, "n_promise", Moment.Promise, 20, 30);
            // ---- somebody who was found on the way. There are only words for them.
            W("You came. I had already said goodbye to everybody in my head.", Moment.Back, 30, Never, m => m.Saw(Deed.Rescued)); W("I kept your place warm. Well. Dry.", Moment.Back, 14, Some, m => m[Trait.Humour] > 0.55f); W("You're back. Good. I don't like it when there is one fewer.", Moment.Back, 12, Some); W("You said you would come back, and you did.", Moment.Back, 40, Long, m => m.Fresh(Deed.KeptPromise, 60)); W("You were a long time. I had stopped looking at the vent.", Moment.Back, 40, Long, m => m.Fresh(Deed.BrokePromise, 60)); W("Is that your blood? You should sit.", Moment.Back, 28, Some, m => m.health < 45); W("Oh. I thought you had forgotten which way we went.", Moment.Found, 15, 420, m => m.away > 60);
            W("I still think about the place where you found me. I'd like to stop.", Moment.Talk, 24, Never, m => m.Saw(Deed.Rescued)); W("I saw it almost have you. You didn't even slow down. How?", Moment.Talk, 32, Never, m => m.Saw(Deed.Slipped)); W("They tell me you got away from one of them. They tell it better every time.", Moment.Talk, 30, Never, m => m.Heard(Deed.Slipped) && !m.Saw(Deed.Slipped)); W("I don't really know you. But I'd know your footsteps anywhere now.", Moment.Talk, 20, Never, m => m.You[Tie.Familiarity] > 0.2f); W("I'm all right. I count things. It helps.", Moment.Talk, 12, Long, m => m[Trait.Fear] > 0.5f); W("Better than yesterday. If it was yesterday.", Moment.Talk, 11, Long); W("Ask me something easier.", Moment.Talk, 14, Long, m => m[Trait.Honesty] < 0.4f || m[Trait.Trust] < 0.35f); W("I don't trust quiet people. You're all right, though.", Moment.Talk, 16, Never, m => m[Trait.Trust] < 0.45f && m.You[Tie.Trust] > 0.4f);
            W("Doors. They hear doors. Leave them open behind you if you can bear it.", Moment.Advice, 14, Long); W("If one of them has seen where you hide, it looks there first the next time.", Moment.Advice, 20, Long, m => m.Heard(Deed.Hid)); W("There was a wheel on every pipe where I worked. The one that sticks is the one that matters.", Moment.Advice, 18, Long, m => m.who.calling == Calling.Engineer || m.who.calling == Calling.Porter); W("Keep a wound covered. They smell it before they hear you.", Moment.Advice, 18, Long, m => m.who.calling == Calling.Doctor); W("Aim for the legs. I know how that sounds. Aim for the legs.", Moment.Advice, 18, Long, m => m.who.calling == Calling.Guard);
            W("Did you hear that? Say you heard that.", Moment.Hear, 20, 700, m => m[Trait.Fear] > 0.45f); W("Something is moving. Not close.", Moment.Hear, 16, 700); W("That's the one from before. It's the same one.", Moment.Again, 30, Long); W("Up there. On the ceiling.", Moment.Above, 40, 600); W("The lights. Oh no. The lights.", Moment.Dark, 20, 900, m => m[Trait.Fear] > 0.5f); W("Dark again. Stay close.", Moment.Dark, 14, 900); W("Quietly. Please.", Moment.Loud, 20, 900); W("Is it dead? Is it really dead?", Moment.Killed, 20, Long); W("Get up! Please get up!", Moment.Down, 50, 45); W("I thought that was it.", Moment.Up, 30, 600); W("Here! Look here!", Moment.Lure, 50, 60);
            W("For me? You could have used that.", Moment.Gift, 20, Soon); W("All right. If you go first.", Moment.Yes, 20, 30, m => m[Trait.Confidence] < 0.55f); W("I was hoping you'd ask.", Moment.Yes, 19, 30); W("I heard what happened to the last one who went with you. No.", Moment.No, 34, 30, m => m.Heard(Deed.LeftBehind)); W("I can't. My legs won't do it. I'm sorry.", Moment.No, 20, 30, m => m[Trait.Fear] > 0.5f); W("Not with you. Not yet.", Moment.No, 18, 30); W("People say that. I'll believe it when I see you.", Moment.Promise, 20, 30, m => m[Trait.Trust] < 0.5f); W("Then I'll be here.", Moment.Promise, 18, 30); W("I'll wait. Don't make me come and look for you.", Moment.Hold, 20, 15); W("Sit down. I used to do this for a living.", Moment.Heal, 20, 30, m => m.who.calling == Calling.Doctor); W("Here. Take this. I saved it.", Moment.Heal, 16, 30);
        }

        /// <summary>The best thing to say now, or null if this one would rather say nothing. The same memories always lead to the same words.</summary>
        public static Remark Choose(Mood m, Moment on, bool must = false)
        {
            Remark best = null; float top = 0; bool own = m.who.id < Chronicle.FirstStranger; foreach (Remark r in all)
            {
                if (r.on != on || (own ? r.who != m.who.id : r.who != Chronicle.FirstStranger)) continue; int said = m.mind.Said(r.Id); uint at = m.mind.SaidAt(r.Id); if (said > 0 && !must && (r.again == 0 || m.now - at < r.again)) continue; if (r.fits != null && !r.fits(m)) continue;
                float s = r.weight / (1f + said * 0.7f); if (said > 0 && m.now - at < 600) s *= 0.4f; if (s > top) { top = s; best = r; }
            } return best;
        }
    }

    /// <summary>Two people who talk to each other. What it does to them, and when it can come about.</summary>
    public sealed class Exchange
    {
        public ushort a, b; public (ushort who, string line)[] lines; public Func<Chronicle, bool> fits; public Deed deed = Deed.Talked; public float trust = 0.06f; public uint again;
        static readonly List<Exchange> all = new List<Exchange>(); public static IReadOnlyList<Exchange> All => all; public string Id => "x:" + lines[0].line;
        static Exchange()
        {
            const ushort M = Chronicle.Mara, I = Chronicle.Ines, T = Chronicle.Tomas, N = Chronicle.Anna;
            all.Add(new Exchange { a = M, b = I, deed = Deed.Argued, trust = -0.05f, lines = new[] { (M, "x_worked"), (I, "x_with"), (M, "x_and"), (I, "x_nohelp") } });
            all.Add(new Exchange { a = I, b = M, deed = Deed.Comforted, trust = 0.2f, lines = new[] { (I, "x_hand"), (M, "x_scratch"), (I, "x_word"), (M, "x_allright") }, fits = c => c.Find(M).mind.Remembers(Deed.Argued, M) });
            all.Add(new Exchange { a = N, b = T, again = 7200, lines = new[] { (N, "x_left"), (T, "x_enough"), (N, "x_yesterday"), (T, "x_wrong") } });
            all.Add(new Exchange { a = N, b = T, lines = new[] { (N, "x_coming"), (T, "x_said"), (N, "x_people") }, fits = c => c.Find(T).mind.Remembers(Deed.Promised) || c.Find(N).mind.Remembers(Deed.Promised) });
            all.Add(new Exchange { a = M, b = T, trust = 0.03f, lines = new[] { (M, "x_radio"), (T, "x_company"), (M, "x_address") } });
            all.Add(new Exchange { a = N, b = I, trust = 0.12f, lines = new[] { (N, "x_drew"), (I, "x_big"), (N, "x_also") }, fits = c => c.Find(N).mind.With(Chronicle.You)[Tie.Familiarity] > 0.1f });
            // somebody has not come back
            all.Add(new Exchange { a = T, b = M, trust = 0.08f, lines = new[] { (T, "x_blanket"), (M, "x_fold") }, fits = c => c.souls.Exists(s => !s.Beast && s.id >= Chronicle.FirstStranger && (s.fate == Fate.Lost || s.fate == Fate.Dead)) && c.Find(T).mind.episodes.Exists(e => e.what == Deed.LeftBehind || e.what == Deed.Lost) });
        }
        /// <summary>One that both are there for and that has not been had yet.</summary>
        public static Exchange Choose(Chronicle book, Func<ushort, bool> here) { foreach (Exchange x in all) { if (!here(x.a) || !here(x.b)) continue; Mind m = book.Find(x.a).mind; if (m.Said(x.Id) > 0 && (x.again == 0 || book.Now - m.SaidAt(x.Id) < x.again)) continue; if (x.fits == null || x.fits(book)) return x; } return null; }
    }
}
