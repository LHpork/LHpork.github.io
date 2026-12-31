using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>What a player reads in hide and seek: what they can do and how soon again, who is left, what a pulse has found, and how the round went.</summary>
    public sealed partial class Screens
    {
        struct Pop { public string text; public int points; public float left; } readonly List<Pop> pops = new List<Pop>();
        /// <summary>Something a seeker has been told of: a place, for a moment, and never who it was.</summary>
        sealed class Sign { public Vec3 at; public float left, length; public int kind; } readonly List<Sign> traces = new List<Sign>(); readonly Panel[] marks = new Panel[6]; string lastRound = "";

        void SeekEvent(in GameEvent e)
        {
            MatchState s = g.State; string Who(int i) => i < 0 || i >= s.actors.Length ? "SOMEBODY" : i == g.Seat ? "YOU" : s.actors[i].name; bool mine = e.actor == g.Seat; switch (e.kind)
            {
                case EventKind.Mark: if (!mine) break; if (traces.Count >= marks.Length) traces.RemoveAt(0); traces.Add(new Sign { at = e.position, left = e.value, length = e.value, kind = e.extra }); break;
                case EventKind.Scored: if (mine && pops.Count < 5) pops.Add(new Pop { text = SeekBalance.Name((Merit)e.extra), points = (int)(e.value + 0.5f), left = 2.6f }); break;
                case EventKind.Tagged: int hit = e.target, left = s.Count(o => o.Survivor && o.InPlay && o.index != hit), id = (int)Math.Round(e.value); Nook n = id >= 0 && id < g.place.level.nooks.Count ? g.place.level.nooks[id] : null; string where = n != null ? " Place: " + n.name + "." : ""; Say(e.target == g.Seat ? Who(e.actor) + " got you." : Who(e.actor) + " caught " + Who(e.target) + "." + where + " " + (left == 0 ? "Nobody is left." : left + " still hidden."), 4); break;
                case EventKind.Unmasked: Say(mine ? "They know now that it is you." : Who(e.actor) + " IS THE SEEKER", 5); break;
                case EventKind.Phase: if ((MatchPhase)(int)(e.value + 0.5f) == MatchPhase.Hunt) Say(g.Me != null && g.Me.Infected ? "Go. Touch them, and they are yours." : g.Client.Rules.seek == SeekKind.Secret ? "One of you is hunting now." : "The seeker is out. Not a sound.", 4); break;
                case EventKind.LastSurvivor: Say(mine ? "You are the last one hidden." : "One is left.", 4); break;
                case EventKind.Secret: if (mine && e.target < 0) Say("Few people know this place.", 3); else if (e.target >= 0) Say("Somewhere a wall has opened.", 4); break;
                case EventKind.PowerOut: Say("Somebody has put the lights out.", 3); break;
            }
        }

        // ---- signs in the room

        /// <summary>They lie on whatever is in the way, always the same size to the eye, so that they can be read through a wall.</summary>
        void Traces(in Pose me, float dt)
        {
            for (int i = traces.Count - 1; i >= 0; i--) if ((traces[i].left -= dt) <= 0) traces.RemoveAt(i); for (int i = 0; i < marks.Length; i++)
            {
                Panel p = marks[i]; p.shown = i < traces.Count && g.Seeks && g.Me != null && g.Me.Infected; if (!p.shown) continue; Vec3 to = traces[i].at - me.head; float d = Math.Max(0.01f, to.Length); Vec3 way = to / d; float far = Mathx.Clamp(d - 0.1f, 0.5f, 5); if (g.place.world.Raycast(me.head, me.head + way * far, out Hit h, ColliderFlags.Minor)) far = Math.Max(0.35f, Vec3.Distance(h.position, me.head) - 0.08f); p.ui.unit = 0.00062f * far; p.Face(me.head + way * far, way * -1, Math.Abs(way.y) > 0.95f ? me.headRot.Up : Vec3.Up); p.bright = Mathx.Clamp01(traces[i].left * 2);
            }
        }
        void Trace(Ui u, int i)
        {
            if (i >= traces.Count) return; Sign t = traces[i]; uint c = t.kind == 0 ? Ink.Red : t.kind == 3 ? Ink.Cyan : Ink.Amber; float old = 1 - t.left / t.length, r = 46 + 22 * ((time * 1.4f) % 1); u.Ring(100, 84, r, r - 5, 1, Ink.Fade(c, 1 - (r - 46) / 24)); u.Ring(100, 84, 40, 32, 1 - old, c); u.Icon(t.kind == 0 ? "run" : t.kind == 3 ? "sound" : "hand", 100, 84, 40, Ink.White); u.Text((int)Math.Round(Vec3.Distance(t.at, g.body.pose.head)) + " m", 100, 150, 30, c, "bold", 0.5f);
        }

        // ---- on the wrist

        /// <summary>What sets this off: a button with a headset, a number at a desk.</summary>
        string Way(bool seeker, int slot) { if (g.desk != null) return (slot + 1).ToString(); string main = g.body.Main == 1 ? "RIGHT TRIGGER" : "LEFT TRIGGER", other = g.body.Main == 1 ? "LEFT TRIGGER" : "RIGHT TRIGGER"; bool right = g.body.Main == 1; return seeker ? slot == 0 ? main : slot == 1 ? other : right ? "B" : "Y" : slot == 0 ? right ? "B" : "Y" : slot == 1 ? main : slot == 2 ? other : right ? "A" : "X"; }
        static string KnackIcon(bool seeker, int slot) => seeker ? slot == 0 ? "run" : slot == 1 ? "eye" : "sound" : slot == 0 ? "mute" : slot == 1 ? "run" : slot == 2 ? "decoy" : "person";
        static bool Lasts(Actor a, bool seeker, int slot) => a.doing == (seeker ? slot == 0 ? Knack.Burst : slot == 2 ? Knack.Hearing : Knack.None : slot == 0 ? Knack.Quiet : slot == 3 ? Knack.Veil : Knack.None) && a.doing != Knack.None;
        void Dial(Ui u, Actor a, bool seeker, int slot, float x, float y, float r, float words)
        {
            float left = Match.Wait(a, slot), all = g.balance.seek.Cool(seeker, slot); bool on = Lasts(a, seeker, slot), ready = left <= 0.05f; uint tone = seeker ? Ink.Toxic : Ink.Teal; u.Ring(x, y, r, r * 0.78f, ready || on ? 1 : Mathx.Clamp01(1 - left / all), on ? Ink.White : ready ? tone : Ink.Dim); if (ready || on) u.Icon(KnackIcon(seeker, slot), x, y, r * 0.95f, on ? tone : Ink.White); else u.Text(((int)Math.Ceiling(left)).ToString(), x, y - r * 0.45f, r * 0.8f, Ink.Grey, "bold", 0.5f);
            u.Text((seeker ? SeekBalance.Seeker : SeekBalance.Hider)[slot], x, y + r + 5, words, ready || on ? Ink.White : Ink.Grey, "bold", 0.5f); u.Text(Way(seeker, slot), x, y + r + 7 + words * 1.15f, words * 0.8f, Ink.Grey, "body", 0.5f);
        }
        void SeekWrist(Ui u, MatchState s, Actor a)
        {
            bool seeker = a.Infected, masked = a.Masked; int hidden = s.Count(o => o.InPlay && !o.Known), seek = s.Count(o => o.Known && o.InPlay); u.Icon("person", 32, 88, 30, Ink.Teal); u.Text(hidden.ToString(), 52, 68, 34, Ink.White, "bold"); u.Icon("bio", 112, 88, 30, Ink.Toxic); u.Text(seek == 0 ? "?" : seek.ToString(), 132, 68, 34, Ink.White, "bold"); u.Icon("star", 312, 88, 28, Ink.Amber); u.Text(a.score.ToString(), 412, 68, 34, Ink.Amber, "bold", 1);
            if (seeker) { if (masked) { u.Text("Nobody knows that it is you.", 215, 130, 25, Ink.Toxic, "bold", 0.5f); u.Text("Touch somebody and the hunt is on.", 215, 170, 22, Ink.Grey, "body", 0.5f); } else for (int i = 0; i < 3; i++) Dial(u, a, true, i, 78 + i * 137, 164, 40, 18); }
            else { u.Icon("sound", 32, 122, 24, a.noise > 0.6f ? Ink.Amber : Ink.Cyan); u.Bar(54, 115, 356, 12, a.noise, a.noise > 0.6f ? Ink.Amber : Ink.Cyan); for (int i = 0; i < 4; i++) Dial(u, a, false, i, 60 + i * 103, 180, 34, 16); }
            Room r = g.place.level.RoomAt(g.body.pose.head); u.Text(seeker && s.phase == MatchPhase.HeadStart && !masked ? "The door opens in " + Clock(s.phaseTime) : r != null ? r.title : "", 215, 280, 21, Ink.Grey, "bold", 0.5f);
        }

        // ---- the glass

        void SeekReveal(Ui u, MatchState s, Actor a)
        {
            MatchRules r = g.Client.Rules; bool caught = a != null && a.life == Life.Turning, seeker = caught || revealAlpha, secret = r.seek == SeekKind.Secret; uint c = seeker ? Ink.Toxic : Ink.Teal; u.Edge(0, 0, u.width, u.height, c, 30, 5); u.Icon(seeker ? "eye" : "person", 580, 150, 170, c); u.Text(caught ? "CAUGHT. NOW YOU SEEK" : seeker ? "YOU ARE THE SEEKER" : "HIDE", 580, 250, 84, Ink.White, "title", 0.5f);
            u.Text(caught ? "Help the others find the rest." : seeker ? secret ? "Nobody knows. Walk among them, and touch somebody once the time to hide is over." : "Wait here until the time to hide is over. Then find them, and touch them." : (r.seek == SeekKind.Double ? "Two seekers" : secret ? "One of you is the seeker. They" : "The seeker") + " will come out in " + (int)Math.Ceiling(s.phaseTime) + " seconds. Climb in, crawl under, shut it behind you, and stay unfound until the time is up.", 130, 372, 36, Ink.Grey, "body", 0.5f, 900);
            if (!caught) { u.Icon("hand", 330, 590, 60, c); u.Text(g.desk != null ? "What you can do lies on the keys " + (seeker ? "1 to 3." : "1 to 4.") : "What you can do stands on your wrist.", 380, 570, 32, Ink.White); }
        }

        readonly List<Actor> ranked = new List<Actor>();
        void SeekBoard(Ui u, MatchState s, Actor a)
        {
            int left = 0; ranked.Clear(); foreach (Actor o in s.actors) if (o.used && o.index < MatchState.Players) { ranked.Add(o); if (o.Survivor && o.InPlay) left++; } ranked.Sort((x, y) => x.score != y.score ? y.score.CompareTo(x.score) : x.index.CompareTo(y.index)); bool mine = a != null && a.used && (left > 0 ? a.Survivor && a.InPlay : a.Infected); uint tone = mine ? Ink.Teal : Ink.Red;
            u.Edge(0, 0, u.width, u.height, tone, 30, 4); u.Text(left > 0 ? "THE HIDERS WIN" : "THE SEEKERS WIN", 34, 18, 60, Ink.White, "title"); u.Text(left > 0 ? left + (left == 1 ? " was never found" : " were never found") : "Everybody was found", 610, 40, 26, tone, "bold"); u.Text(Clock(s.phaseTime), 1126, 26, 42, Ink.Grey, "mono", 1); float y = 104; int n = 0;
            foreach (Actor o in ranked)
            {
                bool me = o == a, free = o.Survivor && o.InPlay; u.Box(24, y, 560, 58, me ? Ink.Plate2 : Ink.Plate, 8); u.Text((++n).ToString(), 46, y + 14, 27, Ink.Dim, "bold", 0.5f); u.Icon(free ? "person" : o.Infected ? "eye" : "cross", 82, y + 29, 34, free ? Ink.Green : o.Infected ? Ink.Toxic : Ink.Dim); u.Fit(o.name, 106, y + 5, 25, 200, me ? Ink.Teal : Ink.White, "bold");
                string medal = null; if (g.medals != null) foreach (var q in g.medals) if (q.actor == o.index) { medal = q.medal; break; } string how = o.alpha ? "sought from the start" : free ? "never found" : "found after " + Clock(o.lasted); u.Fit(how, 106, y + 33, 18, 230, Ink.Grey); string did = medal != null ? medal : o.infections > 0 ? o.infections + " caught" : o.escapes > 0 ? o.escapes + (o.escapes == 1 ? " escape" : " escapes") : o.nest < g.place.level.rooms.Count ? g.place.level.rooms[o.nest].title : ""; u.Fit(did, 342, y + 18, 20, 140, medal != null ? Ink.Amber : Ink.Grey, medal != null ? "bold" : "body"); u.Text(o.score.ToString(), 568, y + 13, 30, Ink.Amber, "bold", 1); y += 64;
            }
        }
        /// <summary>The next round is one press away.</summary>
        void SeekNext(Ui u)
        {
            LobbyState l = g.Lobby; Seat me = g.Mine; int here = 0, ready = 0; if (l != null) foreach (Seat q in l.seats) if (q.taken && q.connected) { here++; if (q.ready) ready++; } bool on = me != null && me.ready; if (u.Button("again", 612, 634, 250, 66, on ? "READY" : "NEXT ROUND", 1, on ? "check" : "run", on)) g.NextRound(); u.Text(here > 1 ? ready + " of " + here + " want another round" : "", 34, 640, 25, Ink.Grey); u.Text("It begins at once when everybody is ready.", 34, 674, 21, Ink.Dim); if (g.MatchHost && u.Button("lob", 470, 634, 130, 66, "LOBBY", 0, null, false, true, 26)) g.ToLobby();
        }
        /// <summary>For the wall in the lobby.</summary>
        public void Remember(MatchState s)
        {
            if (s.mode != GameMode.HideSeek) { lastRound = ""; return; } int left = 0; Actor best = null; foreach (Actor o in s.actors) if (o.used && o.index < MatchState.Players) { if (o.Survivor && o.InPlay) left++; if (best == null || o.score > best.score) best = o; } lastRound = "Last round: " + (left > 0 ? "the hiders won, " + left + " left. " : "the seekers won. ") + (best != null ? "Best: " + best.name + ", " + best.score + " points." : "");
        }

        // ---- in the lobby

        void Kind(SeekKind k) { MatchRules r = g.Lobby.rules; if (r.Seek) r = MatchRules.For(k); else { r = r.Copy(); r.seek = k; } g.Rules(r); }
        void SeekRules(Ui u, LobbyState l)
        {
            MatchRules r = l.rules.Copy(); bool may = g.IsHost, hit = false; u.enabled = may; string[] kinds = { "INFECTION", "CLASSIC", "DOUBLE", "NIGHTMARE", "SECRET" }; int kind = (int)r.seek; if (u.Choice("sk", 30, 112, 1442, 74, kinds, ref kind, may)) { MatchRules f = MatchRules.For((SeekKind)kind); f.botSkill = r.botSkill; f.voiceNoise = r.voiceNoise; f.abilities = r.abilities; f.fillWithBots = r.fillWithBots; u.enabled = true; g.Rules(f); return; }
            u.Text(SeekBalance.Line(r.seek), 44, 202, 28, Ink.Teal); float minutes = r.length / 60; hit |= u.Slider("rl", 30, 256, 700, 112, "Time to stay hidden", ref minutes, 3, 8, 0.5f, v => v.ToString("0.#") + " min"); Label(u, "BOTS", 752, 262); int skill = r.botSkill; if (u.Choice("bs", 760, 292, 712, 70, new[] { "CALM", "ALERT", "CRUEL" }, ref skill, may)) { r.botSkill = skill; hit = true; }
            hit |= u.Toggle("t1", 30, 392, 715, 76, "Hiders and seekers use their abilities", ref r.abilities); hit |= u.Toggle("t4", 757, 392, 715, 76, "Bots fill empty places", ref r.fillWithBots); hit |= u.Toggle("t5", 30, 478, 1442, 76, "Seekers hear your real voice", ref r.voiceNoise); u.Text("Uses only how loud the microphone is, and shows everyone a sign on the wrist. Nothing is recorded.", 44, 562, 24, Ink.Grey);
            u.enabled = true; if (hit) { r.length = minutes * 60; g.Rules(r); } if (l.isPublic) u.Text("In a public lobby the usual rules of each kind apply.", 44, 664, 26, Ink.Amber); else if (!may) u.Text("Only the host can change these.", 44, 664, 26, Ink.Amber);
        }

        // ---- at a desk

        /// <summary>A row at the lower edge: the key, what it does, and how soon again.</summary>
        void Dials(Ui u, Actor a, float W, float H)
        {
            if (a.Masked) { Shade(u, "Touch somebody and the hunt is on", W / 2, H - 70, 24, Ink.Toxic, "bold", 0.5f); return; } bool seeker = a.Infected; int n = seeker ? 3 : 4; const float w = 132; float x = W / 2 - n * w / 2; for (int i = 0; i < n; i++) { u.Box(x + i * w + 4, H - 142, w - 8, 128, 0x90080D10, 12); Dial(u, a, seeker, i, x + i * w + w / 2, H - 100, 32, 17); }
            MatchState s = g.State; string t = Clock(s.phase == MatchPhase.HeadStart ? s.phaseTime : s.clock) + "   " + (s.phase == MatchPhase.HeadStart ? seeker ? "THEY HIDE" : "HIDE" : s.Count(o => o.InPlay && !o.Known) + " HIDDEN"); Shade(u, t, W / 2, 34, 30, s.phase == MatchPhase.HeadStart ? Ink.Amber : Ink.White, "bold", 0.5f); if (seeker) { float k = Key(u, 0, 0, "CLICK", "TOUCH, OPEN", Ink.White, 22, false); Key(u, W - 36 - k, H - 70, "CLICK", "TOUCH, OPEN", Ink.White, 22); }
        }
    }
}
