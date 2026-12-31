using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>What is counted, over one match and over a career.</summary>
    public enum Stat : byte { Matches, Escapes, Rescues, Tasks, Infections, Downs, Hits, Breaks, Gear, Notes, Minutes, AsAlpha, Outbreaks, WonHunt, WonBlackout, LastOut, Untouched, Secrets, /* hide and seek */ Rounds, HiderWins, SeekerWins, Slips, Catches, HardCatches, Fooled, Hideouts, LongestHidden, ByBurst, ByPulse, ByEars, ByTouch, Count }

    /// <summary>What one player did in one match. Kept by the player's own device from what it is told, because that is who it is for.</summary>
    public sealed class Tally
    {
        public readonly int[] n = new int[(int)Stat.Count]; public int this[Stat s] { get => n[(int)s]; set => n[(int)s] = value; } public readonly List<int> notes = new List<int>(); public readonly HashSet<string> secrets = new HashSet<string>(); bool last, downed, alpha, sought; float seconds; readonly int[] merits = new int[16]; int knack = -1; float knackAt = -99; /// <summary>Hide and seek: how long one has been hidden in which room.</summary>
        public readonly Dictionary<string, float> places = new Dictionary<string, float>();

        public void Event(in GameEvent e, int me)
        {
            if (e.kind == EventKind.NoteFound && e.actor == me) { int k = (int)(e.value + 0.5f); if (!notes.Contains(k)) notes.Add(k); } if (e.actor != me) return;
            if (e.kind == EventKind.ItemUsed) this[Stat.Gear]++; else if (e.kind == EventKind.Downed) downed = true; else if (e.kind == EventKind.LastSurvivor) last = true; else if (e.kind == EventKind.RoleReveal) alpha = e.value > 0.5f;
            else if (e.kind == EventKind.Scored) merits[e.extra & 15]++; else if (e.kind == EventKind.KnackUsed && e.extra == 1) { knack = (int)(e.value + 0.5f); knackAt = seconds; } else if (e.kind == EventKind.Tagged) this[seconds - knackAt > 14 || knack < 0 ? Stat.ByTouch : knack == 0 ? Stat.ByBurst : knack == 1 ? Stat.ByPulse : Stat.ByEars]++;
        }
        public void Passed(float dt, Room room, bool hides = false) { seconds += dt; if (hides && room != null) places[room.title] = (places.TryGetValue(room.title, out float had) ? had : 0) + dt; if (room != null && room.secret) secrets.Add(room.name); }

        /// <summary>The match is over: the rest is read from the final state.</summary>
        public void Close(MatchState s, int me)
        {
            Actor a = s.actors[me]; if (s.mode == GameMode.HideSeek) { Sought(s, a); return; } int escaped = 0; foreach (Actor o in s.actors) if (o.used && o.life == Life.Escaped) escaped++; bool out_ = a.life == Life.Escaped; this[Stat.Matches] = 1; this[Stat.Escapes] = out_ ? 1 : 0; this[Stat.Rescues] = a.rescues; this[Stat.Tasks] = a.tasks; this[Stat.Infections] = a.infections; this[Stat.Downs] = a.downsMade; this[Stat.Hits] = a.hits; this[Stat.Breaks] = a.breaks; this[Stat.Notes] = notes.Count; this[Stat.Secrets] = secrets.Count; this[Stat.Minutes] = (int)(seconds / 60); this[Stat.AsAlpha] = alpha ? 1 : 0;
            this[Stat.Outbreaks] = a.team == Team.Infected && escaped == 0 ? 1 : 0; bool won = out_ || a.team == Team.Infected && escaped == 0; this[Stat.WonHunt] = won && s.mode == GameMode.Hunt ? 1 : 0; this[Stat.WonBlackout] = won && s.mode == GameMode.Blackout ? 1 : 0; this[Stat.LastOut] = out_ && last ? 1 : 0; this[Stat.Untouched] = out_ && !downed ? 1 : 0;
        }

        /// <summary>A round of hide and seek.</summary>
        void Sought(MatchState s, Actor a)
        {
            sought = true; int left = s.finished; bool free = a.Survivor && a.InPlay, seeks = a.Infected; this[Stat.Matches] = this[Stat.Rounds] = 1; this[Stat.Minutes] = (int)(seconds / 60); this[Stat.Secrets] = secrets.Count; this[Stat.HiderWins] = free ? 1 : 0; this[Stat.SeekerWins] = seeks && left == 0 ? 1 : 0; this[Stat.Slips] = a.escapes; this[Stat.Catches] = a.infections; this[Stat.HardCatches] = merits[(int)Merit.HardCatch]; this[Stat.Fooled] = a.rescues; this[Stat.Hideouts] = merits[(int)Merit.Found]; this[Stat.LongestHidden] = alpha ? 0 : a.lasted;
        }

        public struct Line { public string text; public int xp; }
        /// <summary>What it was worth. Everybody who stays gets something; helping pays as well as hunting.</summary>
        public List<Line> Reward(MatchState s, int me)
        {
            var l = new List<Line>(); void Add(string t, int x) { if (x > 0) l.Add(new Line { text = t, xp = x }); } int N(Stat k) => this[k]; if (s.mode == GameMode.Training) { Add("ORIENTATION COMPLETE", N(Stat.Escapes) * 150); return l; }
            if (sought) { Add("TOOK PART", 60 + Math.Min(8, N(Stat.Minutes)) * 8); Add("NEVER FOUND", N(Stat.HiderWins) * 160); Add("EVERYBODY FOUND", N(Stat.SeekerWins) * 120); Add("TIME HIDDEN", N(Stat.LongestHidden) / 60 * 15); Add("CAUGHT", Math.Min(7, N(Stat.Catches)) * 45); Add("IN HARD PLACES", Math.Min(5, N(Stat.HardCatches) + merits[(int)Merit.HardPlace]) * 15); Add("SLIPPED AWAY", Math.Min(6, N(Stat.Slips)) * 25); Add("FOOLED A SEEKER", Math.Min(5, N(Stat.Fooled)) * 20); Add("DID NOT BREATHE", Math.Min(4, merits[(int)Merit.Nerves]) * 20); Add("PLACES DISCOVERED", Math.Min(5, N(Stat.Hideouts) + merits[(int)Merit.Objective]) * 25); return l; }
            Add("TOOK PART", 60 + Math.Min(10, N(Stat.Minutes)) * 8); Add("GOT OUT", N(Stat.Escapes) * 160); Add("RESCUES", Math.Min(6, N(Stat.Rescues)) * 60); Add("TASKS", Math.Min(10, N(Stat.Tasks)) * 25); Add("INFECTIONS", Math.Min(7, N(Stat.Infections)) * 50); Add("TAKEN DOWN", Math.Min(10, N(Stat.Downs)) * 15); Add("NOBODY LEFT", N(Stat.Outbreaks) * 110); Add("LAST ONE OUT", N(Stat.LastOut) * 90); Add("UNTOUCHED", N(Stat.Untouched) * 60); Add("NOTES FOUND", notes.Count * 40); return l;
        }

        /// <summary>Who stood out, for everyone to see on the board. Worked out from the shared state, so that all headsets show the same.</summary>
        public static List<(string medal, int actor)> Medals(MatchState s)
        {
            var l = new List<(string, int)>(); void Best(string name, Func<Actor, int> f, int least) { int best = least - 1, who = -1; foreach (Actor a in s.actors) if (a.used && a.index < MatchState.Players && f(a) > best) { best = f(a); who = a.index; } if (who >= 0) l.Add((name, who)); }
            if (s.mode == GameMode.HideSeek) { Best("THE HOUND", a => a.infections, 2); Best("SLIPPERY", a => a.escapes, 2); Best("POLTERGEIST", a => a.rescues, 1); Best("NERVES OF STEEL", a => a.hits, 1); Best("FURNITURE", a => a.Survivor && a.InPlay ? 1 + a.hits : 0, 1); Best("EXPLORER", a => a.tasks, 2); return l; }
            Best("FIRST RESPONDER", a => a.rescues, 1); Best("HANDS ON", a => a.tasks, 2); Best("PATIENT ZERO", a => a.infections, 2); Best("NO DOOR TOO THICK", a => a.breaks, 3); Best("STILL STANDING", a => a.life == Life.Escaped && a.downs == 0 ? 1 + a.tasks : 0, 1); Best("HARD TO KEEP DOWN", a => a.life == Life.Escaped ? a.downs : 0, 1); return l;
        }
    }

    public sealed class Mission { public int id; public string text; public Stat stat; public int goal, xp, tokens; public bool weekly; }

    /// <summary>Three small ones a day and two large ones a week, the same for everybody. None of them asks for playing against one's own team.</summary>
    public static class Missions
    {
        static readonly (string text, Stat stat, int goal, int xp)[] daily = { ("Play 3 matches", Stat.Matches, 3, 120), ("Get out alive", Stat.Escapes, 1, 140), ("Bring 2 people back", Stat.Rescues, 2, 160), ("Do 6 jobs", Stat.Tasks, 6, 140), ("Infect 3 survivors", Stat.Infections, 3, 140), ("Use 4 pieces of equipment", Stat.Gear, 4, 110), ("Land 8 blows as a creature", Stat.Hits, 8, 120), ("Break 5 things", Stat.Breaks, 5, 100), ("Find a note", Stat.Notes, 1, 130), ("Play for 20 minutes", Stat.Minutes, 20, 130), ("Play 2 rounds of hide and seek", Stat.Rounds, 2, 120), ("Catch 3 hiders", Stat.Catches, 3, 140), ("Slip away from a seeker twice", Stat.Slips, 2, 140), ("Fool a seeker with a lure", Stat.Fooled, 1, 120) };
        static readonly (string text, Stat stat, int goal, int xp)[] weekly = { ("Get out 8 times", Stat.Escapes, 8, 700), ("Bring 12 people back", Stat.Rescues, 12, 750), ("Do 40 jobs", Stat.Tasks, 40, 700), ("Infect 20 survivors", Stat.Infections, 20, 700), ("Win 4 rounds of Hunt", Stat.WonHunt, 4, 650), ("Win 4 rounds of Blackout", Stat.WonBlackout, 4, 650), ("Escape 3 times without going down", Stat.Untouched, 3, 800), ("Play 20 matches", Stat.Matches, 20, 650), ("Stay unfound in 4 rounds", Stat.HiderWins, 4, 700), ("Catch 15 hiders", Stat.Catches, 15, 700) };
        public static int Day(DateTime utc) => (int)(utc.Date - new DateTime(2024, 1, 1)).TotalDays; public static int Week(DateTime utc) => Day(utc) / 7;
        public static List<Mission> Today(DateTime utc)
        {
            var l = new List<Mission>(); void Pick((string text, Stat stat, int goal, int xp)[] from, int n, uint seed, bool week) { var order = new List<int>(); for (int i = 0; i < from.Length; i++) order.Add(i); new Rng(seed).Shuffle(order); for (int i = 0; i < n; i++) { var m = from[order[i]]; l.Add(new Mission { id = (week ? 1000000 : 0) + (int)(week ? Week(utc) : Day(utc)) * 16 + order[i], text = m.text, stat = m.stat, goal = m.goal, xp = m.xp, tokens = m.xp / 4, weekly = week }); } }
            Pick(daily, 3, (uint)(Day(utc) * 2654435 + 11), false); Pick(weekly, 2, (uint)(Week(utc) * 7919 + 5), true); return l;
        }
    }

    /// <summary>Feats for a career. Some of them are the only way to certain things to wear.</summary>
    public static class Feats
    {
        public static readonly (string name, string line, Stat stat, int goal)[] All = { ("WAY OUT", "Get out 10 times", Stat.Escapes, 10), ("FIRST AIDER", "Bring 25 people back", Stat.Rescues, 25), ("PATIENT ZERO", "Infect 30 survivors", Stat.Infections, 30), ("REGULAR", "Play 50 matches", Stat.Matches, 50), ("HANDYMAN", "Do 100 jobs", Stat.Tasks, 100), ("ARCHIVIST", "Find all twelve notes", Stat.Notes, Lore.Count), ("THEY LISTEN", "Find both rooms that are on no plan", Stat.Secrets, 2), ("LAST LIGHT", "Be the last survivor and still get out", Stat.LastOut, 1), ("NOT A SCRATCH", "Escape 5 times without going down", Stat.Untouched, 5),
            ("GHOST", "Stay unfound in 10 rounds of hide and seek", Stat.HiderWins, 10), ("HOUND", "Catch 40 hiders", Stat.Catches, 40), ("SLIPPERY", "Slip away from a seeker 20 times", Stat.Slips, 20), ("POLTERGEIST", "Fool seekers 15 times", Stat.Fooled, 15), ("HOUSE SEARCH", "Catch 10 hiders in hard places", Stat.HardCatches, 10), ("FLOOR PLAN", "Discover 12 hidden places", Stat.Hideouts, 12), ("LONG BREATH", "Stay hidden for 5 minutes in one round", Stat.LongestHidden, 300), ("RECREATION", "Play 25 rounds of hide and seek", Stat.Rounds, 25), ("PACK LEADER", "Win 10 rounds as a seeker", Stat.SeekerWins, 10) };
    }
}
