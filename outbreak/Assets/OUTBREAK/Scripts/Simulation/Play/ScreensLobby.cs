using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>The machines in the holding area.</summary>
    public sealed partial class Screens
    {
        Action<Ui> Machine(string name) => name switch
        {
            "term_play" => Play, "term_solo" => Descent, "term_modes" => Modes, "term_friends" => People, "term_custom" => Custom, "term_settings" => u => { Frame(u, "SETTINGS", "These change nothing for anyone else.", "gear"); SettingsBody(u, 24, 108, u.width - 48, u.height - 190); Foot(u); }, "term_training" => Training, "term_credits" => Credits, "term_cosmetics" => Clothes, "term_records" => Records, "term_board" => Board,
            "synth_screen" => Formula, "lockdown_board" => Breakers, "board_start" => Orders, "board_hall" => Orders, _ => null
        };

        // ---- the big one on the north wall

        void Wall(Ui u)
        {
            u.Box(0, 0, u.width, u.height, 0xFF070C0F, 26); u.Edge(0, 0, u.width, u.height, Ink.Line, 26, 5); LobbyState l = g.Lobby; if (l == null) return; bool counting = l.phase == LobbyPhase.Countdown; const float L = 1500;
            u.Text("LOBBY", 60, 44, 34, Ink.Teal, "bold"); u.Text(l.isPublic ? "OPEN TO EVERYONE" : "ONLY WITH THE CODE", 60, 214, 34, l.isPublic ? Ink.Green : Ink.Grey, "bold"); u.Text(l.code == "" ? "------" : l.code, 56, 78, 118, Ink.White, "mono"); u.Text(g.Shared ? "Reachable from anywhere" : g.Reachable ? "Reachable on this network" : "No network: this headset only", 560, 214, 34, Ink.Grey);
            u.Text("NEXT", 1010, 44, 34, Ink.Teal, "bold"); GameMode mode = Leading(l); u.Fit(ModeName(mode), 1008, 82, 84, 500, Ink.White, "title"); u.Text(l.isPublic ? "by vote" : "host's choice", 1010, 214, 34, Ink.Grey);
            for (int i = 0; i < l.seats.Length; i++)
            {
                Seat s = l.seats[i]; float y = 290 + i * 92; u.Box(50, y, L - 70, 82, s.taken ? 0xFF10191E : 0xFF0A1013, 12); if (!s.taken) { u.Text(l.rules.fillWithBots ? "empty, a bot fills in" : "empty", 150, y + 20, 34, Ink.Dim); continue; } bool me = i == g.Seat; if (me) u.Edge(50, y, L - 70, 82, Ink.Teal, 12, 3);
                u.Box(70, y + 14, 54, 54, Ink.Of(Cosmetics.Get(LookSlot.Suit, (int)(s.look & 15)).color), 27); if (s.host) u.Icon("crown", 97, y + 41, 38, 0xFF101010); u.Fit(s.name, 150, y + 18, 40, 470, s.connected ? Ink.White : Ink.Dim, "bold"); u.Text("LEVEL " + s.level, 650, y + 24, 30, Ink.Grey); float x = 850; if (!s.connected) { u.Text("connection lost, seat is kept", x, y + 24, 30, Ink.Amber); continue; }
                u.Text(s.waiting ? "joins next match" : s.ready ? "READY" : "not ready", x, y + 24, 32, s.waiting ? Ink.Amber : s.ready ? Ink.Green : Ink.Grey, s.ready ? "bold" : "body"); if (!me) { u.Icon("ping", 1180, y + 41, 32, s.ping < 80 ? Ink.Green : s.ping < 160 ? Ink.Amber : Ink.Red); u.Text(s.ping + " ms", 1204, y + 24, 28, Ink.Grey); } u.Icon(g.Silenced(s.account) || s.voiceOff ? "mute" : "mic", 1370, y + 41, 38, g.Silenced(s.account) ? Ink.Red : g.mouths[i].gain > 0 && g.Speaker(i).Talking || me && g.Talking ? Ink.Green : Ink.Dim);
            }
            // who is infected first, for everyone to see
            float qx = L + 20, qw = u.width - qx - 50; u.Box(qx, 290, qw, 728, 0xFF10191E, 14); u.Icon("bio", qx + 48, 340, 50, Ink.Toxic); u.Text("FIRST INFECTED", qx + 86, 312, 38, Ink.White, "bold"); u.Text("Whoever has waited longest goes first. Chance only decides between equals.", qx + 26, 372, 27, Ink.Grey, "body", 0, qw - 52); var order = new List<Seat>(); var people = new List<string>(); foreach (Seat s in l.seats) if (s.taken && s.connected) { order.Add(s); people.Add(s.account); } int alphas = Math.Max(1, l.isPublic ? MatchRules.For(mode).alphas : l.rules.alphas); List<string> present = AlphaQueue.Line(people, l.rules.fillWithBots ? l.rules.fill - people.Count : 0, alphas);
            order.Sort((a, b) => a.declines != b.declines ? a.declines.CompareTo(b.declines) : l.queue.Of(b.account).wait.CompareTo(l.queue.Of(a.account).wait)); float qy = 478; foreach (Seat s in order) { int wait = l.queue.Of(s.account).wait; int most = l.queue.LongestWait(s.account, present); u.Fit(s.name, qx + 26, qy, 32, 300, s.index == g.Seat ? Ink.Teal : Ink.White, "bold"); u.Text(s.declines ? "sits it out" : most < alphas ? "next" : "within " + (most / alphas + 1), qx + qw - 200, qy + 2, 28, s.declines ? Ink.Dim : most < alphas ? Ink.Toxic : Ink.Grey); u.Text(wait > 0 ? "waited " + wait : "", qx + qw - 26, qy + 2, 26, Ink.Dim, "body", 1); qy += 56; }
            u.Text((alphas > 1 ? "This one starts with " + alphas + ". " : "") + (present.Count > people.Count ? "While there are few of you, bots take turns too." : ""), qx + 26, 962, 27, Ink.Grey, "body", 0, qw - 40);
            string line = counting ? "STARTS IN " + (int)Math.Ceiling(l.countdown) : g.Waiting != "" ? g.Waiting.ToUpperInvariant() : g.Mine != null && g.Mine.ready ? "WAITING FOR THE OTHERS" : "PRESS THE RED BUTTON WHEN YOU ARE READY"; u.Box(50, 1046, u.width - 100, 96, counting ? Ink.Mix(Ink.Black, Ink.Red, 0.55f + 0.2f * Mathx.Sin(time * 6)) : 0xFF10191E, 14); u.Text(line, u.width / 2, 1058, 56, Ink.White, "title", 0.5f);
        }
        static GameMode Leading(LobbyState l) { if (!l.isPublic) return l.rules.mode; int best = -1, most = 0; for (int i = 0; i < LobbyState.Votable.Length; i++) { int n = 0; foreach (Seat s in l.seats) if (s.taken && s.vote == i) n++; if (n > most) { most = n; best = i; } } return best < 0 ? l.rules.mode : LobbyState.Votable[best]; }

        // ---- play

        void Play(Ui u)
        {
            Frame(u, "PLAY", "LEVEL " + P.Level + "   " + P.name, "run"); string wait = g.Waiting; if (wait != "")
            {
                u.Ring(750, 340, 90, 70, (time * 0.7f) % 1, Ink.Teal); u.Text(wait, 750, 470, 44, Ink.White, "bold", 0.5f); if (u.Button("stop", 550, 570, 400, 90, "STOP", 2, "cross")) g.StopLooking(); Foot(u); return;
            }
            if (u.Button("quick", 40, 120, 700, 190, "QUICK PLAY", 1, "run", false, true, 64)) g.QuickPlay(null); u.Text("Finds an open lobby. If there is none, yours opens and others come to you.", 48, 326, 28, Ink.Grey, "body", 0, 690);
            for (int i = 0; i < 3; i++) if (u.Button("q" + i, 40 + i * 238, 410, 224, 80, ModeName(LobbyState.Votable[i]), 0)) g.QuickPlay(LobbyState.Votable[i]);
            Label(u, "ALONE, WITH BOTS", 780, 116); bool solo = g.IsHost && g.Alone; for (int i = 0; i < 3; i++) if (u.Button("s" + i, 780, 150 + i * 92, 680, 80, ModeName(LobbyState.Votable[i]), 0, "person", false, solo)) g.Solo(LobbyState.Votable[i]); if (!solo) u.Text("Leave this lobby to play alone.", 784, 432, 26, Ink.Grey);
            if (!P.trained) { u.Box(40, 520, 1420, 96, Ink.Mix(Ink.Plate, Ink.Amber, 0.16f), 12); u.Icon("warn", 92, 568, 48, Ink.Amber); u.Text("New here? The training takes five minutes and teaches you to move.", 134, 550, 30, Ink.White); if (u.Button("train", 1180, 532, 262, 72, "TRAINING", 1, null, false, g.CanTrain)) g.Train(); }
            else { u.Box(40, 520, 1420, 96, Ink.Plate, 12); u.Icon(g.online.Ready ? "wifi" : "ping", 92, 568, 44, g.online.Ready ? Ink.Green : Ink.Grey); u.Text(g.online.Ready ? "Online. Friends can join you from anywhere." : g.online.Status, 134, 552, 26, Ink.Grey, "body", 0, 1300); }
            if (g.IsHost) { if (u.Button("begin", 40, 640, 460, 88, "START NOW", 0, "flag")) g.Begin(); u.Text("Does not wait for the others to be ready.", 520, 668, 26, Ink.Grey); } else if (u.Button("leave", 40, 640, 460, 88, "LEAVE THIS LOBBY", 2, "exit")) g.Leave(); Foot(u);
        }

        void Modes(Ui u)
        {
            LobbyState l = g.Lobby; Frame(u, "GAME MODES", l.isPublic ? "The most votes win." : g.IsHost ? "You decide what is played." : "The host decides.", "flag"); GameMode lead = Leading(l); for (int i = 0; i < 3; i++)
            {
                GameMode m = LobbyState.Votable[i]; float x = 30 + i * 484, w = 470; bool on = m == lead; u.Box(x, 112, w, 612, on ? Ink.Plate2 : Ink.Plate, 14); u.Edge(x, 112, w, 612, on ? Ink.Teal : Ink.Line, 14, on ? 4 : 2); u.Icon(i == 0 ? "bio" : i == 1 ? "eye" : "power", x + w / 2, 212, 130, on ? Ink.Teal : Ink.Grey); u.Text(ModeName(m), x + w / 2, 296, 52, Ink.White, "title", 0.5f); u.Text(ModeLine(m), x + 28, 372, 28, Ink.Grey, "body", 0, w - 56);
                int n = 0; foreach (Seat s in l.seats) if (s.taken && s.vote == i) n++; if (l.isPublic) { for (int k = 0; k < n; k++) u.Icon("person", x + 50 + k * 34, 606, 34, Ink.Teal); if (u.Button("vote" + i, x + 24, 636, w - 48, 72, g.Mine?.vote == i ? "YOUR VOTE" : "VOTE", 1, null, g.Mine?.vote == i)) g.Client.Vote(i); } else if (u.Button("pick" + i, x + 24, 636, w - 48, 72, on ? "SELECTED" : "SELECT", 1, null, on, g.IsHost)) g.Rules(MatchRules.For(m));
            }
            Foot(u);
        }

        void Training(Ui u)
        {
            Frame(u, "TRAINING", P.trained ? "Done. You can come back at any time." : "Five minutes. Nobody is watching.", "hand"); string[] steps = { "Push yourself along with your hands", "Climb, hang and leap", "Carry a cell and start a generator", "Send a creature the wrong way", "Bring somebody back, with your hands", "Then see it from the other side" }; for (int i = 0; i < steps.Length; i++) { u.Ring(70, 160 + i * 74, 22, 17, 1, Ink.Teal); u.Text((i + 1).ToString(), 70, 142 + i * 74, 30, Ink.White, "bold", 0.5f); u.Text(steps[i], 118, 140 + i * 74, 34, Ink.White); }
            if (u.Button("go", 860, 160, 580, 200, g.Coming ? "COMING  " + (int)(g.Fetched("training") * 100) + " %" : "START TRAINING", 1, "run", false, g.CanTrain && !g.Coming, 52)) g.Train(); u.Text(g.CanTrain ? "You move with your arms here. There is no stick for walking. If you feel unwell, open SETTINGS and raise the vignette, or sit down." : "Training is for one. Leave this lobby first.", 864, 384, 28, Ink.Grey, "body", 0, 570); Foot(u);
        }

        // ---- people

        int chosen = -1; bool reporting; string friendName = ""; bool adding;
        void People(Ui u)
        {
            Frame(u, "FRIENDS", g.Account.StartsWith("lan-") ? "Local player" : "Signed in", "people"); LobbyState l = g.Lobby; Label(u, "IN THIS LOBBY", 30, 108); int n = 0; for (int i = 0; i < l.seats.Length; i++) { Seat s = l.seats[i]; if (!s.taken || i == g.Seat) continue; if (u.Button("p" + i, 30, 140 + n * 66, 420, 58, s.name, 0, g.Silenced(s.account) ? "mute" : "person", chosen == i)) { chosen = chosen == i ? -1 : i; reporting = false; } n++; } if (n == 0) u.Text("Nobody but you.", 34, 146, 28, Ink.Dim);
            Seat c = chosen >= 0 && chosen < l.seats.Length && l.seats[chosen].taken ? l.seats[chosen] : null; if (c != null) { Person(u, c, 480, 108, 480); }
            else
            {
                Label(u, "LOBBIES ON THIS NETWORK", 480, 108); int k = 0; foreach (RoomInfo r in g.Rooms) { if (k >= 7 || r.code == l.code) continue; float y = 140 + k * 74; u.Box(480, y, 480, 66, Ink.Plate, 10); u.Fit(r.host, 498, y + 6, 28, 200, Ink.White, "bold"); u.Text(ModeName(r.mode) + (r.playing ? ", playing" : ""), 498, y + 36, 21, Ink.Grey); u.Text(r.players + "/8", 716, y + 16, 28, Ink.Cyan, "bold"); if (u.Button("join" + r.address, 790, y + 5, 160, 56, r.version == Protocol.Version ? "JOIN" : "UPDATE", 1, null, false, r.version == Protocol.Version && r.players < 8 && g.Waiting == "")) g.Join(r); k++; } if (k == 0) u.Text("None right now. A lobby that is open to everyone on the same Wi-Fi shows up here.", 484, 146, 26, Ink.Dim, "body", 0, 460);
            }
            Label(u, "FRIENDS", 990, 108); if (!g.online.Ready) { u.Box(990, 140, 480, 330, Ink.Plate, 12); u.Icon("wifi", 1230, 210, 70, Ink.Dim); u.Text(g.online.Status, 1014, 262, 27, Ink.Grey, "body", 0, 432); u.Text("Tell a friend your code: " + l.code, 1014, 420, 27, Ink.White, "bold"); }
            else if (adding) { u.Box(990, 140, 480, 56, Ink.Black, 8); u.Text(friendName == "" ? (g.online.Keeps ? "their name" : "their code") : friendName, 1006, 148, 34, friendName == "" ? Ink.Dim : Ink.White, "mono"); Keys(u, "fk", 990, 206, 480, 420, ref friendName, 30, false); if (u.Button("fadd", 990, 640, 300, 70, "SEND REQUEST", 1, null, false, friendName.Length > 2)) { g.online.AddFriend(friendName, x => g.Tell(x)); adding = false; friendName = ""; } if (u.Button("fno", 1300, 640, 170, 70, "BACK")) adding = false; }
            else { int k = 0; foreach (Friend f in g.online.Friends) { if (k >= 6) break; float y = 140 + k * 74; u.Box(990, y, 480, 66, Ink.Plate, 10); u.Ring(1016, y + 33, 9, 0, 1, f.online ? Ink.Green : Ink.Dim); u.Fit(f.name, 1036, y + 16, 28, 210, f.online ? Ink.White : Ink.Grey); if (f.asks) { if (u.Button("fa" + f.account, 1262, y + 5, 200, 56, "ACCEPT", 1)) g.online.Accept(f); } else if (f.online && f.code != "" && f.code != l.code) { if (u.Button("fj" + f.account, 1262, y + 5, 94, 56, "JOIN", 1)) g.Join(f.code); if (u.Button("fi" + f.account, 1362, y + 5, 100, 56, "INVITE")) Ask(f); } else if (u.Button("fi" + f.account, 1262, y + 5, 200, 56, "INVITE", 0, null, false, f.online && g.IsHost)) Ask(f); k++; } if (k == 0) u.Text("No friends yet.", 994, 146, 28, Ink.Dim); if (g.online.Tag != "") u.Text("Friends add you as  " + g.online.Tag, 994, 604, 25, Ink.Grey); if (u.Button("fnew", 990, 640, 480, 70, "ADD A FRIEND", 0, "plus")) adding = true; }
            Foot(u);
        }
        void Ask(Friend f) => g.Share(g.Lobby.isPublic, code => { if (code != null) { g.online.Invite(f, code); g.Tell("Invitation sent to " + f.name + "."); } });

        /// <summary>What can be done about one other player: nobody has to put up with anybody.</summary>
        void Person(Ui u, Seat s, float x, float y, float w)
        {
            u.Box(x, y, w, 610, Ink.Plate, 14); u.Fit(s.name, x + 20, y + 14, 42, w - 40, Ink.White, "bold"); u.Text("Level " + s.level + (s.host ? ", host" : ""), x + 20, y + 68, 26, Ink.Grey); if (reporting) { u.Text("What happened?", x + 20, y + 104, 28, Ink.White); for (int i = 0; i < Game.ReportKinds.Length; i++) if (u.Button("rep" + i, x + 20, y + 144 + i * 58, w - 40, 52, Game.ReportKinds[i], 2)) { g.Report(s, Game.ReportKinds[i]); reporting = false; } if (u.Button("repno", x + 20, y + 552, w - 40, 48, "BACK")) reporting = false; return; }
            bool muted = P.muted.ContainsKey(s.account), blocked = P.blocked.ContainsKey(s.account); if (u.Button("mute", x + 20, y + 120, w - 40, 84, muted ? "UNMUTE" : "MUTE", 0, muted ? "sound" : "mute", muted)) g.Mute(s, !muted); if (u.Button("block", x + 20, y + 216, w - 40, 84, blocked ? "UNBLOCK" : "BLOCK", 0, "cross", blocked)) g.Block(s, !blocked); if (u.Button("report", x + 20, y + 312, w - 40, 84, "REPORT", 2, "warn")) reporting = true; if (g.IsHost && u.Button("kick", x + 20, y + 408, w - 40, 84, "REMOVE FROM LOBBY", 2, "exit")) { g.Client.Kick(s.index); chosen = -1; } u.Text("They are not told that you did any of this.", x + 20, y + 520, 24, Ink.Dim, "body", 0, w - 40);
        }

        // ---- a lobby of one's own

        int customTab; string typed = "";
        void Custom(Ui u)
        {
            LobbyState l = g.Lobby; Frame(u, "CUSTOM LOBBY", null, "people"); u.Choice("ct", 700, 14, 770, 64, new[] { "CODE", "RULES", "CREATURES" }, ref customTab); if (customTab == 0)
            {
                Label(u, "YOUR CODE", 40, 112); u.Text(l.code, 38, 136, 96, Ink.White, "mono"); u.Text(l.isPublic ? "Anyone can walk in." : "Only those who know the code can come in.", 40, 256, 26, Ink.Grey, "body", 0, 520); if (u.Button("open", 40, 310, 520, 84, l.isPublic ? "CLOSE TO STRANGERS" : "OPEN TO EVERYONE", l.isPublic ? 0 : 1, l.isPublic ? "lock" : "door", false, g.IsHost && g.Waiting == "")) { if (l.isPublic) g.Close(); else g.Share(true); }
                if (u.Button("far", 40, 406, 520, 84, g.Shared ? "FRIENDS CAN JOIN ONLINE" : "LET FRIENDS IN ONLINE", 0, "wifi", g.Shared, g.online.Ready && g.IsHost && !g.Shared && g.Waiting == "")) g.Share(l.isPublic); if (!g.online.Ready) u.Text(g.online.Status, 44, 500, 23, Ink.Dim, "body", 0, 510); if (g.Reachable) u.Text("On this network: " + g.Address, 44, 602, 24, Ink.Grey); if (!g.IsHost && u.Button("leave", 40, 648, 520, 78, "LEAVE THIS LOBBY", 2, "exit")) g.Leave();
                Label(u, "JOIN A FRIEND", 620, 112); u.Box(620, 142, 560, 84, Ink.Black, 10); u.Text(typed == "" ? "CODE" : typed, 640, 150, 58, typed == "" ? Ink.Dim : Ink.White, "mono"); if (u.Button("join", 1196, 142, 274, 84, g.LooksForCode ? "LOOKING…" : "JOIN", 1, null, false, typed.Length >= 4 && g.Waiting == "" && !g.LooksForCode)) g.Join(typed); Keys(u, "ck", 620, 246, 850, 470, ref typed, 12, false);
            }
            else if (customTab == 1)
            {
                MatchRules r = l.rules; bool may = g.IsHost, hit = false; u.enabled = may; float minutes = r.length / 60, tasks = r.tasks, alphas = r.alphas, rounds = r.rounds, speed = r.infectionSpeed; hit |= u.Slider("rl", 30, 112, 470, 112, "Length", ref minutes, 3, 15, 0.5f, v => v.ToString("0.#") + " min"); if (r.mode != GameMode.Hunt) hit |= u.Slider("rt", 516, 112, 470, 112, "Orders to carry out", ref tasks, 1, 3, 1, v => ((int)v).ToString()); hit |= u.Slider("ra", 1002, 112, 470, 112, "Infected at the start", ref alphas, 1, 3, 1, v => ((int)v).ToString()); hit |= u.Slider("rs", 30, 236, 470, 112, "Infection spreads", ref speed, 0.25f, 3, 0.25f, v => v.ToString("0.##") + "x"); hit |= u.Slider("rr", 516, 236, 470, 112, "Rounds in a row", ref rounds, 1, 5, 1, v => ((int)v).ToString());
                hit |= u.Toggle("t1", 30, 366, 715, 76, "Creatures use their abilities", ref r.abilities); hit |= u.Toggle("t2", 757, 366, 715, 76, "Things go wrong in the facility", ref r.events); hit |= u.Toggle("t3", 30, 452, 715, 76, "The fallen can be brought back", ref r.rescues); hit |= u.Toggle("t4", 757, 452, 715, 76, "Bots fill empty places", ref r.fillWithBots); hit |= u.Toggle("t5", 30, 538, 1442, 76, "Creatures hear your real voice", ref r.voiceNoise); u.Text("Uses only how loud the microphone is, and shows everyone a sign on the wrist. Nothing is recorded.", 44, 622, 24, Ink.Grey); int skill = r.botSkill; Label(u, "BOTS", 990, 246); if (u.Choice("bs", 1002, 276, 470, 70, new[] { "CALM", "ALERT", "CRUEL" }, ref skill, may)) { r.botSkill = skill; hit = true; }
                u.enabled = true; if (hit) { r.length = minutes * 60; r.tasks = (int)Math.Round(tasks); r.alphas = (int)Math.Round(alphas); r.rounds = (int)Math.Round(rounds); r.infectionSpeed = speed; g.Rules(r); } if (l.isPublic) u.Text("In a public lobby the usual rules of the mode apply.", 44, 664, 26, Ink.Amber); else if (!may) u.Text("Only the host can change these.", 44, 664, 26, Ink.Amber);
            }
            else for (int i = 1; i <= 4; i++) { CreatureSpec c = g.balance.Of((Creature)i); float x = 30 + (i - 1) * 364, w = 350; bool on = l.rules.Allows((Creature)i); u.Box(x, 112, w, 612, Ink.Plate, 14); u.Icon(CreatureIcon((Creature)i), x + w / 2, 210, 150, on ? Ink.Toxic : Ink.Dim); u.Text(c.name, x + w / 2, 296, 44, on ? Ink.White : Ink.Dim, "title", 0.5f); float y = 366; y += u.Text(c.line, x + 22, y, 26, Ink.Grey, "body", 0, w - 44) + 10; u.Text(c.weakness, x + 22, y, 26, Ink.Amber, "body", 0, w - 44); if (u.Button("cr" + i, x + 20, 636, w - 40, 72, on ? "ALLOWED" : "NOT ALLOWED", on ? 1 : 0, null, on, g.IsHost && !l.isPublic)) { MatchRules r = l.rules; r.creatures ^= (byte)(1 << i); if ((r.creatures & 0b11110) == 0) r.creatures = (byte)(1 << i); g.Rules(r); } }
            Foot(u);
        }

        // ---- the issue room

        int slot; int pageOfClothes; bool naming; string nameTyped = "";
        static readonly string[] slotNames = { "SUIT", "TRIM", "GLOW", "PATTERN", "EYES", "HEAD", "BACK", "GLOVES" };
        void Clothes(Ui u)
        {
            Frame(u, "ISSUE ROOM", null, "shirt"); u.Icon("cell", 1190, 46, 40, Ink.Amber); u.Text(P.tokens.ToString(), 1220, 20, 42, Ink.White, "bold"); u.Text("tokens", 1230 + u.Measure("bold", 42, P.tokens.ToString()) + 6, 34, 26, Ink.Grey);
            if (naming) { u.Box(300, 116, 900, 90, Ink.Black, 10); u.Text(nameTyped == "" ? "NAME" : nameTyped, 324, 126, 60, nameTyped == "" ? Ink.Dim : Ink.White, "mono"); Keys(u, "nk", 200, 224, 1100, 440, ref nameTyped, 16, true); if (u.Button("nok", 780, 680, 420, 70, "THAT IS ME", 1, "check", false, nameTyped.Trim().Length > 1)) { P.name = Protocol.CleanName(nameTyped); naming = false; g.Changed(); } if (u.Button("nno", 300, 680, 420, 70, "BACK")) naming = false; return; }
            for (int i = 0; i < 8; i++) if (u.Button("sl" + i, 24, 110 + i * 68, 250, 60, slotNames[i], 0, null, i == slot)) { slot = i; pageOfClothes = 0; } if (u.Button("name", 24, 662, 250, 60, "NAME", 0, "person")) { naming = true; nameTyped = P.name; }
            IReadOnlyList<Cosmetic> all = Cosmetics.Of((LookSlot)slot); const int Per = 12; int many = (all.Count + Per - 1) / Per; for (int k = 0; k < Per; k++)
            {
                int i = pageOfClothes * Per + k; if (i >= all.Count) break; Cosmetic c = all[i]; float x = 296 + k % 4 * 297, y = 110 + k / 4 * 194; const float w = 287, h = 184; bool has = P.Has(c), worn = P.outfit[c.slot] == c.index, can = has || c.price > 0 && P.tokens >= c.price; if (u.Button("c" + c.id, x, y, w, h, "", 0, null, worn, can)) { if (!has) { if (P.Buy(c)) { g.sound.Flat("award", 0.6f, 1, 0, Bus.Interface); P.Wear(c); } } else P.Wear(c); g.Changed(); }
                if (slot < 3) { u.Ring(x + w / 2, y + 62, 44, 0, 1, Ink.Of(c.color)); u.Ring(x + w / 2, y + 62, 46, 42, 1, Ink.Line); } else u.Text((i + 1).ToString("00"), x + w / 2, y + 18, 56, has ? Ink.Cyan : Ink.Dim, "title", 0.5f); u.Fit(c.name, x + w / 2 - Math.Min(w - 20, u.Measure("bold", 25, c.name)) / 2, y + 114, 25, w - 20, has ? Ink.White : Ink.Grey, "bold");
                string how = worn ? "WORN" : has ? "" : c.price > 0 ? c.price + " tokens" : c.level > 0 ? "level " + c.level : Deeds.Line(c.feat) ?? "feat: " + c.feat; if (how != "") u.Text(how, x + w / 2, y + 146, 23, worn ? Ink.Teal : can ? Ink.Amber : Ink.Dim, "body", 0.5f); if (!has && c.price == 0) u.Icon("lock", x + w - 26, y + 26, 28, Ink.Dim);
            }
            if (many > 1) { if (u.Button("cp", 296, 700, 180, 56, "", 0, "left", false, pageOfClothes > 0)) pageOfClothes--; if (u.Button("cn", 1296, 700, 180, 56, "", 0, "right", false, pageOfClothes < many - 1)) pageOfClothes++; } u.Text("Clothes change how you look and nothing else. Tokens are earned by playing; they cannot be bought.", 886, 780, 24, Ink.Dim, "body", 0.5f);
        }

        // ---- what the player has done

        int recordTab, reading;
        void Records(Ui u)
        {
            Frame(u, "RECORDS", null, "note"); u.Choice("rt", 620, 14, 850, 64, new[] { "CAREER", "MISSIONS", "FEATS", "NOTES" }, ref recordTab); (int level, int into, int need) = Profile.LevelOf(P.xp); int[] c = P.career; switch (recordTab)
            {
                case 0: u.Text("LEVEL " + level, 40, 112, 56, Ink.White, "title"); u.Bar(330, 140, 900, 24, into / (float)need, Ink.Teal); u.Text(into + " / " + need, 1250, 130, 30, Ink.Grey); (string, Stat)[] list = { ("Matches", Stat.Matches), ("Escapes", Stat.Escapes), ("People brought back", Stat.Rescues), ("Jobs done", Stat.Tasks), ("Times first infected", Stat.AsAlpha), ("Survivors infected", Stat.Infections), ("Nobody got out", Stat.Outbreaks), ("Blows landed", Stat.Hits), ("Things broken", Stat.Breaks), ("Equipment used", Stat.Gear), ("Last one out", Stat.LastOut), ("Escaped untouched", Stat.Untouched), ("Hunts won", Stat.WonHunt), ("Blackouts won", Stat.WonBlackout), ("Minutes inside", Stat.Minutes) };
                    for (int i = 0; i < list.Length; i++) { float x = 40 + i % 3 * 478, y = 200 + i / 3 * 104; u.Box(x, y, 464, 92, Ink.Plate, 10); u.Text(list[i].Item1, x + 20, y + 28, 28, Ink.Grey); u.Text(c[(int)list[i].Item2].ToString(), x + 444, y + 20, 42, Ink.White, "bold", 1); } u.Text("Best match: " + P.best + " XP", 44, 726, 28, Ink.Grey); break;
                case 1: List<Mission> m = Missions.Today(g.utc()); for (int i = 0; i < m.Count; i++) { float y = 112 + i * 122; bool done = P.claimed.Contains(m[i].id); P.missions.TryGetValue(m[i].id, out int have); have = Math.Min(have, m[i].goal); u.Box(40, y, 1420, 110, Ink.Plate, 12); u.Icon(done ? "check" : m[i].weekly ? "star" : "clock", 94, y + 55, 52, done ? Ink.Green : Ink.Amber); u.Text(m[i].text, 146, y + 14, 34, done ? Ink.Grey : Ink.White, "bold"); u.Text(m[i].weekly ? "THIS WEEK" : "TODAY", 1130, y + 20, 24, Ink.Dim, "bold", 1); u.Bar(146, y + 72, 980, 16, have / (float)m[i].goal, done ? Ink.Green : Ink.Teal); u.Text(have + " / " + m[i].goal, 1150, y + 62, 28, Ink.Grey); u.Text("+" + m[i].xp + " XP", 1440, y + 14, 30, Ink.White, "bold", 1); u.Text("+" + m[i].tokens + " tokens", 1440, y + 62, 26, Ink.Amber, "body", 1); } break;
                case 2: for (int i = 0; i < Feats.All.Length; i++) { var f = Feats.All[i]; bool done = P.feats.Contains(f.name); float x = 40 + i % 3 * 478, y = 112 + i / 3 * 200; u.Box(x, y, 464, 188, Ink.Plate, 12); if (done) u.Edge(x, y, 464, 188, Ink.Teal, 12, 3); u.Icon(done ? "star" : "lock", x + 46, y + 48, 48, done ? Ink.Amber : Ink.Dim); u.Text(f.name, x + 84, y + 24, 34, done ? Ink.White : Ink.Grey, "bold"); u.Text(f.line, x + 24, y + 82, 26, Ink.Grey, "body", 0, 420); u.Bar(x + 24, y + 156, 320, 14, Math.Min(1, c[(int)f.stat] / (float)f.goal), Ink.Teal); u.Text(Math.Min(c[(int)f.stat], f.goal) + "/" + f.goal, x + 440, y + 144, 24, Ink.Grey, "body", 1); } break;
                default: for (int i = 1; i <= Lore.Count; i++) { bool has = (P.notes & 1 << (i - 1)) != 0; if (u.Button("n" + i, 30, 108 + (i - 1) * 53, 470, 47, has ? Lore.Title(i) : "NOT FOUND", 0, has ? "note" : "lock", reading == i, true, 22)) reading = i; } if (reading < 1) reading = 1; bool open = (P.notes & 1 << (reading - 1)) != 0; Paper(u, 530, 112, 940, 620, reading, open); break;
            }
            Foot(u);
        }
        static void Paper(Ui u, float x, float y, float w, float h, int n, bool open)
        {
            u.Box(x, y, w, h, open ? 0xFFD9D2BC : Ink.Plate, 6); if (!open) { u.Icon("lock", x + w / 2, y + h * 0.4f, 90, Ink.Dim); u.Text(Lore.Hint(n), x + 60, y + h * 0.58f, 32, Ink.Grey, "body", 0.5f, w - 120); return; } u.Text(Lore.Title(n), x + 44, y + 34, 38, 0xFF2A2723, "typed"); bool hand = n == 3 || n == 5 || n == 7 || n == 8 || n == 9; u.Text(Lore.Text(n), x + 44, y + 108, hand ? 38 : 31, 0xFF36322C, hand ? "hand" : "typed", 0, w - 88);
        }

        int boardTab; readonly Dictionary<string, List<(string name, int value)>> boards = new Dictionary<string, List<(string, int)>>(); float boardAsked = -99;
        void Board(Ui u)
        {
            string[] keys = { "escapes", "rescues", "infections" }, names = { "ESCAPES", "RESCUES", "INFECTIONS" }; Frame(u, "BEST SUBJECTS", null, "star"); u.Choice("bt", 740, 14, 730, 64, names, ref boardTab); if (!g.online.Ready || !g.online.Keeps) { u.Icon("wifi", 750, 230, 100, Ink.Dim); u.Text(g.online.Ready ? "This version keeps no list of the best." : "The list of the best needs the online service.", 750, 310, 34, Ink.White, "bold", 0.5f); if (!g.online.Ready) u.Text(g.online.Status, 350, 364, 28, Ink.Grey, "body", 0.5f, 800); Stat s = boardTab == 0 ? Stat.Escapes : boardTab == 1 ? Stat.Rescues : Stat.Infections; u.Text("You: " + P.career[(int)s], 750, 520, 60, Ink.Cyan, "title", 0.5f); return; }
            if (time - boardAsked > 30) { boardAsked = time; foreach (string k in keys) g.online.Board(k, l => { if (l != null) boards[k] = l; }); } if (!boards.TryGetValue(keys[boardTab], out var list)) { u.Text("Fetching…", 750, 360, 36, Ink.Grey, "body", 0.5f); return; } if (list.Count == 0) u.Text("Nobody yet. Be the first.", 750, 360, 36, Ink.Grey, "body", 0.5f); for (int i = 0; i < Math.Min(10, list.Count); i++) { float y = 112 + i * 70; u.Box(200, y, 1100, 62, i % 2 == 0 ? Ink.Plate : Ink.Plate2, 8); u.Text((i + 1).ToString(), 240, y + 12, 34, i < 3 ? Ink.Amber : Ink.Grey, "bold"); u.Text(list[i].name, 320, y + 12, 34, Ink.White); u.Text(list[i].value.ToString(), 1270, y + 12, 34, Ink.Cyan, "bold", 1); }
        }

        void Credits(Ui u)
        {
            Frame(u, "CREDITS", null, "heart"); (string, string)[] c = { ("GAME, WORLD, CREATURES", "Made for this project. Every mesh, texture and rule in Site 09 is original."), ("SCORE AND MACHINES", "Synthesised for this project."), ("CREATURE SOUNDS AND THE VOICE OF SITE 09", "Generated with ElevenLabs, then cut and treated."), ("LETTERS", "Barlow Condensed, Saira Stencil One, Share Tech Mono (SIL Open Font Licence), Special Elite, Permanent Marker (Apache Licence)."), ("ENGINE", "Unity 6 with OpenXR.") }; float y = 118; foreach (var (h, t) in c) { Label(u, h, 60, y); y += 32 + u.Text(t, 60, y + 32, 32, Ink.White, "body", 0, 1380) + 24; } u.Text("Thank you for bringing somebody back.", 750, 740, 36, Ink.Teal, "hand", 0.5f);
        }

        // ---- settings. Also reached from the wrist, in the middle of a match.

        int settingsTab; static readonly string[] tabs = { "COMFORT", "BODY", "SOUND", "READING", "PICTURE", "PLAY" }, deskTabs = { "MOUSE", "BODY", "SOUND", "READING", "PICTURE", "PLAY" };
        void SettingsBody(Ui u, float x, float y, float w, float h)
        {
            Settings s = S; bool hit = false; u.Choice("st", x, y, w, 62, g.desk != null ? deskTabs : tabs, ref settingsTab); y += 76; h -= 76; float half = (w - 14) / 2, row = Math.Min(116, (h - 12) / 4 - 10), step = row + 10; float X(int c) => x + c * (half + 14); float Y(int r) => y + r * step; switch (settingsTab)
            {
                case 0 when g.desk != null: hit |= u.Slider("mou", X(0), Y(0), half, row, "Speed of the mouse", ref s.mouse, 0.2f, 3, 0.05f, v => (int)Math.Round(v * 100) + "%"); hit |= u.Slider("fov", X(1), Y(0), half, row, "How wide you see", ref s.field, 55, 100, 1, v => (int)v + "°"); hit |= u.Toggle("flip", X(0), Y(1), half, row, "Mouse up looks down", ref s.mouseFlip); hit |= u.Toggle("low", X(1), Y(1), half, row, "C once to duck, again to stand", ref s.stayLow); hit |= u.Slider("vig", X(0), Y(2), half, row, "Dim the edges when moving fast", ref s.vignette, 0, 1); hit |= u.Toggle("fl", X(1), Y(2), half, row, "Fewer and softer flashes", ref s.reducedFlashes); hit |= u.Toggle("hin", X(0), Y(3), half, row, "Names on things, and the way", ref s.showHints); hit |= u.Toggle("gen", X(1), Y(3), half, row, "Gentler scares when playing alone", ref s.gentle); break;
                case 0: int turn = (int)s.turn; Label(u, "TURNING", X(0) + 4, Y(0)); if (u.Choice("turn", X(0), Y(0) + 30, half, row - 34, new[] { "IN STEPS", "SMOOTH", "OFF" }, ref turn)) { s.turn = (TurnMode)turn; hit = true; } if (s.turn == TurnMode.Smooth) hit |= u.Slider("sm", X(1), Y(0), half, row, "Speed", ref s.smoothSpeed, 45, 240, 15, v => (int)v + "°/s"); else hit |= u.Slider("sn", X(1), Y(0), half, row, "Step", ref s.snapAngle, 15, 90, 15, v => (int)v + "°"); hit |= u.Slider("vig", X(0), Y(1), half, row, "Dim the edges when moving fast", ref s.vignette, 0, 1); hit |= u.Slider("ass", X(1), Y(1), half, row, "Help with grabbing and climbing", ref s.assist, 0, 1); hit |= u.Slider("hap", X(0), Y(2), half, row, "Vibration", ref s.haptics, 0, 1); hit |= u.Toggle("fl", X(1), Y(2), half, row, "Fewer and softer flashes", ref s.reducedFlashes); hit |= u.Slider("ps", X(0), Y(3), half, row, "Fade others who come too close", ref s.personalSpace, 0, 1.2f, 0.1f, v => v < 0.05f ? "off" : v.ToString("0.0") + " m"); hit |= u.Toggle("gen", X(1), Y(3), half, row, "Gentler scares when playing alone", ref s.gentle); break;
                case 1: hit |= u.Toggle("seat", X(0), Y(0), half, row, "I play sitting down", ref s.seated); hit |= u.Toggle("left", X(1), Y(0), half, row, "Left-handed", ref s.leftHanded); hit |= u.Slider("arm", X(0), Y(1), half, row, "Arm length", ref s.armScale, 0.85f, 1.25f, 0.05f, v => (int)Math.Round(v * 100) + "%"); hit |= u.Slider("hei", X(1), Y(1), half, row, "Body height", ref s.height, -0.5f, 0.5f, 0.1f, v => v == 0 ? "normal" : v > 0 ? "taller" : "smaller"); hit |= u.Toggle("hold", X(0), Y(2), half, row, "Hold to grip (off: press to take, press to drop)", ref s.holdToGrip); if (u.Button("reach", X(1), Y(2), half, row, measuring > 0 ? "ARMS OUT… " + (int)Math.Ceiling(measuring) : "MEASURE MY REACH", 0, "hand")) measuring = 4; if (measuring > 0) { measuring -= 0.05f; TrackedReach(ref hit); } hit |= u.Slider("far", X(0), Y(3), half, row, "Take things from further away", ref s.reach, 0, 1, 0.1f, v => v < 0.05f ? "off" : "+" + (int)Math.Round(v * 25) + " cm"); u.Text(s.seated ? "Sitting: press A (or X, left-handed) to duck." : "Standing: duck with your own body.", X(1) + 6, Y(3) + 10, 26, Ink.Grey); break;
                case 2: hit |= u.Slider("v0", X(0), Y(0), half, row, "Everything", ref s.master, 0, 1); hit |= u.Slider("v1", X(1), Y(0), half, row, "Music", ref s.music, 0, 1); hit |= u.Slider("v2", X(0), Y(1), half, row, "Effects", ref s.effects, 0, 1); hit |= u.Slider("v3", X(1), Y(1), half, row, "Other players", ref s.voice, 0, 1); hit |= u.Toggle("mic", X(0), Y(2), half, row, g.hasMicrophone ? "Microphone" : "Microphone (none, or not allowed)", ref s.microphone, g.hasMicrophone); hit |= u.Toggle("ptt", X(1), Y(2), half, row, "Only while I press the stick", ref s.pushToTalk); hit |= u.Toggle("spa", X(0), Y(3), half, row, "Voices come from where people are", ref s.spatialVoice); u.Bar(X(1) + 10, Y(3) + row * 0.4f, half - 20, 18, g.Loudness, Ink.Green); u.Text("Speech is passed on and never kept.", X(1) + 10, Y(3) + row * 0.4f + 28, 24, Ink.Dim); break;
                case 3: hit |= u.Toggle("sub", X(0), Y(0), half, row, "Subtitles and sound captions", ref s.subtitles); hit |= u.Slider("tex", X(1), Y(0), half, row, "Size of text", ref s.textSize, 0.8f, 1.5f, 0.1f, v => (int)Math.Round(v * 100) + "%"); int vis = (int)s.vision; Label(u, "COLOURS", X(0) + 4, Y(1)); if (u.Choice("vis", X(0), Y(1) + 30, w, row - 34, new[] { "USUAL", "RED-GREEN", "BLUE-YELLOW", "HIGH CONTRAST" }, ref vis)) { s.vision = (VisionMode)vis; hit = true; } hit |= u.Toggle("hin", X(0), Y(2), half, row, "Names on things within reach", ref s.showHints); hit |= u.Toggle("calm", X(1), Y(2), half, row, "Keep my view clear when I am hurt", ref s.calm); int gore = s.gore; Label(u, "BLOOD AND WOUNDS", X(0) + 4, Y(3)); if (u.Choice("gore", X(0), Y(3) + 30, w, row - 34, new[] { "NONE", "LITTLE", "ALL OF IT" }, ref gore)) { s.gore = (byte)gore; hit = true; } break;
                case 4: int q = s.quality; Label(u, "DETAIL", X(0) + 4, Y(0)); if (u.Choice("qua", X(0), Y(0) + 30, half, row - 34, new[] { "LOW", "MIDDLE", "HIGH" }, ref q)) { s.quality = (byte)q; hit = true; } int rate = s.rate == 90 ? 2 : s.rate == 80 ? 1 : 0; Label(u, "PICTURES A SECOND", X(1) + 4, Y(0)); if (u.Choice("rat", X(1), Y(0) + 30, half, row - 34, new[] { "72", "80", "90" }, ref rate)) { s.rate = (byte)(rate == 2 ? 90 : rate == 1 ? 80 : 72); hit = true; } hit |= u.Toggle("dyn", X(0), Y(1), half, row, "Lower the resolution when it gets busy", ref s.dynamicResolution); hit |= u.Slider("bri", X(1), Y(1), half, row, "Brightness", ref s.brightness, 0.7f, 1.4f, 0.05f, v => (int)Math.Round(v * 100) + "%"); break;
                default: hit |= u.Toggle("dec", X(0), Y(0), w, row, "I would rather not be the first infected", ref s.declineAlpha); hit |= u.Toggle("inv", X(0), Y(1), w, row, "Friends may invite me", ref s.allowInvites); if (P.blocked.Count > 0) { Label(u, "BLOCKED", X(0) + 4, Y(2)); int i = 0; string free = null; foreach (var b in P.blocked) { if (i >= 6) break; if (u.Button("ub" + b.Key, x + i % 3 * (w / 3), Y(2) + 28 + i / 3 * 62, w / 3 - 10, 54, b.Value, 0, "cross")) free = b.Key; i++; } if (free != null) { P.blocked.Remove(free); hit = true; } } break;
            }
            if (hit) g.Changed();
        }
        float measuring; void TrackedReach(ref bool hit) { Vec3 a = g.body.LastLeft, b = g.body.LastRight; float span = Vec3.Distance(a, b); if (measuring <= 0 && span > 0.9f) { S.armScale = Mathx.Clamp(1.52f / span, 0.85f, 1.25f); hit = true; g.Tell("Your reach is " + span.ToString("0.00") + " m. Set."); } }
    }
}
