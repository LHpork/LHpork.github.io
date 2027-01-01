using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>What a player reads while a match is on: the wrist, the glass in front, the words that are spoken, and the machines of Site 09.</summary>
    public sealed partial class Screens
    {
        // ---- where something is, seen from here

        /// <summary>How far to the side something lies: 0 ahead, a quarter turn to the right is half pi.</summary>
        float Bearing(Vec3 to) { Pose p = g.body.pose; Vec3 d = to - p.head; return Mathx.WrapAngle((float)Math.Atan2(d.x, d.z) - p.headRot.Yaw); }
        /// <summary>The machine of a task that has something left to do.</summary>
        int Next(MatchState s, TaskNow t)
        {
            LevelDef l = g.place.level; foreach (int d in new int[] { t.d0, t.d1, t.d2 }) { if (d == 0xFFFF || d >= l.devices.Count) continue; if (l.devices[d].kind == DeviceKind.HoldPad && t.kind == TaskKind.Access) { if (!s.devices[d].Has(DeviceFlags.Done)) return d; continue; } if (t.kind == TaskKind.Power) { foreach (DeviceDef x in l.Group(l.devices[d].group)) if (!s.devices[x.id].Has(DeviceFlags.Done)) return x.id; continue; } if (!s.devices[d].Has(DeviceFlags.Done) && s.devices[d].holds == ItemKind.None) return d; } return t.d0 != 0xFFFF ? t.d0 : -1;
        }
        void Pointer(Ui u, float x, float y, float size, Vec3 at, uint c) { float d = Vec3.Distance(at, g.body.pose.head), dy = at.y - g.body.pose.head.y; u.Icon("up", x, y, size, c, Bearing(at)); u.Text((int)Math.Round(d) + "m", x + size * 0.7f, y - 13, 22, c, "bold"); if (Math.Abs(dy) > 2.6f) u.Text(dy > 0 ? "above" : "below", x + size * 0.7f, y + 9, 15, Ink.Grey); }

        // ---- the wrist

        void Wrist(Ui u)
        {
            MatchState s = g.State; Actor a = g.Me; u.Box(0, 0, u.width, u.height, Ink.Back, 26); u.Edge(0, 0, u.width, u.height, a != null && a.Infected ? Ink.Toxic : Ink.Teal, 26, 3); if (a == null || !g.InMatch) { Outside(u); return; } if (g.Run != null) { Lone(u, g.Run); return; } bool hunter = a.Infected; uint tone = hunter ? Ink.Toxic : Ink.Teal;
            float clock = s.phase == MatchPhase.HeadStart ? s.phaseTime : s.clock; bool late = s.phase != MatchPhase.HeadStart && clock < 60; u.Text(Clock(clock), 18, 4, 52, late && time % 1 < 0.5f ? Ink.Red : Ink.White, "mono"); u.Text(s.phase == MatchPhase.HeadStart ? g.Seeks ? hunter && !a.Masked ? "THEY HIDE" : "HIDE!" : "HEAD START" : g.Seeks ? SeekBalance.Title(g.Client.Rules.seek) : s.phase == MatchPhase.Extraction ? s.doorsOpen ? "DOORS OPEN" : s.called ? "COMING " + Clock(s.callTimer) : "GET OUT" : ModeName(s.mode), 142, 20, 24, tone, "bold");
            uint mic = !g.hasMicrophone || !S.microphone ? Ink.Dim : g.Talking ? Ink.Green : Ink.Grey; u.Icon(S.microphone && g.hasMicrophone ? "mic" : "mute", 398, 34, 34, mic); if (g.Client.Rules != null && g.Client.Rules.voiceNoise) { u.Icon("sound", 358, 34, 34, g.MicrophoneOpen && g.Loudness > 0.25f ? Ink.Red : Ink.Amber); }
            if (g.Seeks && a.InPlay) SeekWrist(u, s, a); else if (hunter) Hunter(u, s, a); else if (a.InPlay) Prey(u, s, a); else u.Text("You are out. Look on.", 20, 90, 28, Ink.Grey);
        }
        void Prey(Ui u, MatchState s, Actor a)
        {
            void Row(float y, string icon, float v, uint c, bool warn) { u.Icon(icon, 34, y + 11, 28, warn && time % 0.6f < 0.3f ? Ink.White : c); u.Bar(58, y + 3, 354, 16, v, c); } Row(66, "heart", a.health / 100, a.health < 40 ? Ink.Red : Ink.Green, a.health < 40); Row(92, "bio", a.infection, Ink.Toxic, a.infection > 0.6f); Row(118, "sound", a.noise, a.noise > 0.6f ? Ink.Amber : Ink.Cyan, false); for (int i = 0; i < s.actors.Length; i++) { }
            float y = 150; if (s.phase == MatchPhase.Extraction || s.mode == GameMode.Hunt)
            {
                u.Icon("exit", 38, y + 26, 40, Ink.Green); if (s.exitKnown && s.extraction >= 0) { ExtractionDef e = g.place.level.extractions[s.extraction]; u.Fit(e.name.ToUpperInvariant(), 68, y + 2, 26, 236, Ink.White, "bold"); u.Text(s.doorsOpen ? "Get in and stay in" : s.called ? "It is coming. Hold out." : "Pull the lever", 68, y + 34, 20, Ink.Grey); Pointer(u, 334, y + 26, 40, s.doorsOpen ? e.inside.Center : e.call, Ink.Green); } else u.Text("Find the way out.", 68, y + 12, 26, Ink.White, "bold"); y += 66;
            }
            else for (int i = 0; i < s.taskCount && y < 270; i++)
            {
                TaskNow t = s.tasks[i]; if (!t.open || t.done) continue; int d = s.mode == GameMode.Training ? -1 : Next(s, t); u.Icon(TaskIcon(t.kind), 38, y + 27, 38, Ink.Teal); u.Fit(TaskName(t.kind), 66, y, 24, 238, Ink.White, "bold"); u.Fit(s.mode == GameMode.Training ? Match.Hint((Lesson)t.code) : t.hint, 66, y + 26, 17, 246, Ink.Grey); u.Bar(66, y + 50, 238, 7, t.progress, Ink.Teal); if (d >= 0) Pointer(u, 336, y + 26, 38, g.place.level.devices[d].position, Ink.Teal); y += 66;
            }
            Arms_(u, a, ref y); int alive = s.Count(o => o.Survivor && o.InPlay); u.Icon("person", 34, 297, 26, Ink.Grey); u.Text(alive + " left", 52, 284, 21, Ink.Grey, "bold"); if (s.goal > 0 && s.mode != GameMode.Hunt && s.mode != GameMode.Training) u.Text("ORDERS " + s.finished + "/" + s.goal, 176, 284, 21, Ink.Grey, "bold"); if (a.downs > 0) u.Text(a.downs >= g.balance.maxDowns ? "NO MORE RESCUES" : "1 RESCUE LEFT", 412, 284, 21, a.downs >= g.balance.maxDowns ? Ink.Red : Ink.Amber, "bold", 1);
        }
        /// <summary>One line on the band: what the weapon in the hand has left, and what is in the pouch.</summary>
        void Arms_(Ui u, Actor a, ref float y) { string t = ""; for (int h = 1; h >= 0; h--) if (a.Item(h) >= 0) { string x = ItemState(a, g.State.items[a.Item(h)]); if (x != "") t += (t == "" ? "" : "   ") + x; } string p = Pouch(a); if (t == "" && p == "" || y > 262) return; if (t != "") u.Text(t, 20, 260, 21, Ink.Cyan, "bold"); if (p != "") u.Fit(p, t != "" ? 150 : 20, 262, 17, t != "" ? 260 : 390, Ink.Grey, "bold"); }
        void Hunter(Ui u, MatchState s, Actor a)
        {
            CreatureSpec c = g.balance.Of(a.creature); u.Icon(CreatureIcon(a.creature), 40, 96, 46, Ink.Toxic); u.Text(c.name, 70, 76, 30, Ink.White, "title"); int alive = s.Count(o => o.Survivor && o.InPlay); u.Text(alive + (alive == 1 ? " SURVIVOR" : " SURVIVORS"), 412, 82, 24, Ink.Red, "bold", 1);
            bool offer = a.picks < g.balance.upgradeAt.Length && a.points >= g.balance.upgradeAt[a.picks]; if (offer)
            {
                (Upgrade x, Upgrade y) = Balance.Offer(a.creature, a.picks); u.Text("GROW", 215, 122, 22, Ink.Toxic, "bold", 0.5f); for (int i = 0; i < 2; i++) { Upgrade w = i == 0 ? x : y; if (u.Button("up" + i, 14 + i * 204, 148, 198, 156, "", 1)) g.Client.Send(new Command { kind = CommandKind.Upgrade, target = -1, value = i }); u.Fit(Balance.UpgradeName(w), 24 + i * 204, 156, 23, 178, Ink.White, "bold", 0, -0.005f); u.Text(Balance.UpgradeLine(w), 24 + i * 204, 188, 18, Ink.Grey, "body", 0, 180, -0.005f); } return;
            }
            int n = 0; for (int i = 0; i < 3; i++) { if (c.cool[i] <= 0) continue; float left = i == 0 ? a.cool0 : i == 1 ? a.cool1 : a.cool2, x = 78 + n * 137; bool ready = left <= 0; u.Ring(x, 180, 40, 31, ready ? 1 : 1 - left / c.cool[i], ready ? Ink.Toxic : Ink.Dim); if (ready) u.Icon(i == 0 ? CreatureIcon(a.creature) : i == 1 ? "warn" : "star", x, 180, 38, Ink.White); else u.Text(((int)Math.Ceiling(left)).ToString(), x, 162, 32, Ink.Grey, "bold", 0.5f); u.Text(c.ability[i], x, 224, 18, ready ? Ink.White : Ink.Grey, "bold", 0.5f); u.Text(i == 2 ? "B / Y" : (i == 0) == (g.body.Main == 1) ? "RIGHT TRIGGER" : "LEFT TRIGGER", x, 245, 15, Ink.Grey, "body", 0.5f); n++; }
            if (a.picks < g.balance.upgradeAt.Length) { int from = a.picks == 0 ? 0 : g.balance.upgradeAt[a.picks - 1], to = g.balance.upgradeAt[a.picks]; u.Icon("bio", 34, 290, 26, Ink.Toxic); u.Bar(56, 283, 268, 14, (a.points - from) / (float)(to - from), Ink.Toxic); u.Text(a.points + "/" + to, 412, 278, 21, Ink.Grey, "bold", 1); } else u.Text(a.points + " POINTS", 215, 278, 21, Ink.Grey, "bold", 0.5f);
        }
        void Outside(Ui u) { LobbyState l = g.Lobby; u.Text(P.name, 20, 10, 32, Ink.White, "bold"); u.Text("LEVEL " + P.Level, 20, 48, 24, Ink.Teal, "bold"); (int _, int into, int need) = Profile.LevelOf(P.xp); u.Bar(140, 56, 270, 12, into / (float)need, Ink.Teal); u.Icon(S.microphone && g.hasMicrophone ? "mic" : "mute", 398, 28, 30, g.Talking ? Ink.Green : Ink.Grey); if (l != null) { u.Text(l.code, 20, 86, 60, Ink.White, "mono"); u.Text(l.Count + " in this lobby", 20, 160, 24, Ink.Grey); if (u.Button("wready", 20, 200, 390, 100, g.Mine != null && g.Mine.ready ? "NOT READY" : "READY", 1, "check", g.Mine != null && g.Mine.ready)) g.ToggleReady(); } }

        // ---- the glass in front

        void Front(Ui u)
        {
            u.Box(0, 0, u.width, u.height, Ink.Back, 30); MatchState s = g.State; Actor a = g.Me; Solo r = g.Run; if (r != null && (page == Page.Down || page == Page.Out || page == Page.Results || page == Page.Menu || page == Page.Read)) switch (page) { case Page.Down: Risen(u, r, a); break; case Page.Out: Gone(u, r); break; case Page.Results: Ended(u, r); break; case Page.Read: Reads(u, r); break; default: Rest(u, r); break; } else switch (page) { case Page.Reveal: Reveal(u, s); break; case Page.Choose: Choose(u, s, a); break; case Page.Down: Down(u, s, a); break; case Page.Out: Out(u, s, a); break; case Page.Results: Results(u, s, a); break; case Page.Menu: Menu(u, s); break; case Page.Link: Link(u); break; case Page.Way: Way(u); break; case Page.Invite: u.Icon("people", 580, 160, 120, Ink.Teal); u.Text(asked + " asks you to join.", 580, 270, 44, Ink.White, "bold", 0.5f); if (u.Button("iy", 150, 400, 420, 130, "JOIN", 1, "check")) { askedLeft = 0; g.Join(askedCode); } if (u.Button("in", 590, 400, 420, 130, "NOT NOW", 0, "cross")) askedLeft = 0; break; }
            float f = Mathx.Clamp01(pageFor * 5); if (f < 1) for (int i = 0; i < u.Count; i++) u.points[i].color = Ink.Fade(u.points[i].color, f);
        }
        void Reveal(Ui u, MatchState s)
        {
            if (g.Seeks) { SeekReveal(u, s, g.Me); return; }
            uint c = revealAlpha ? Ink.Toxic : Ink.Teal; u.Edge(0, 0, u.width, u.height, c, 30, 5); u.Icon(revealAlpha ? "bio" : "person", 580, 150, 170, c); u.Text(revealAlpha ? "YOU ARE INFECTED" : "YOU ARE CLEAN", 580, 250, 84, Ink.White, "title", 0.5f); u.Text(revealAlpha ? "The others are getting away. Choose what you become." : s.mode == GameMode.Hunt ? "There are two of them. Find the way out before they find you." : s.mode == GameMode.Training ? "Take your time." : "One of you is not. Carry out " + s.goal + (s.goal == 1 ? " order" : " orders") + ", call the way out, and leave together.", 130, 372, 36, Ink.Grey, "body", 0.5f, 900); if (!revealAlpha) { u.Icon("hand", 430, 580, 60, Ink.Teal); u.Text("Your orders are on your wrist.", 480, 560, 32, Ink.White); }
        }
        void Choose(Ui u, MatchState s, Actor a)
        {
            u.Edge(0, 0, u.width, u.height, Ink.Toxic, 30, 4); float left = a.life == Life.Turning ? a.timer : s.phaseTime; u.Text(g.Seeks ? "WHAT DO THEY RUN FROM?" : "WHAT DO YOU BECOME?", 40, 24, 50, Ink.White, "title"); u.Text(((int)Math.Ceiling(left)).ToString(), 1120, 18, 60, left < 3 ? Ink.Red : Ink.Toxic, "mono", 1); for (int i = 1; i <= 4; i++)
            {
                Creature k = (Creature)i; CreatureSpec c = g.balance.Of(k); float x = 22 + (i - 1) * 281, w = 273; bool can = g.Client.Rules.Allows(k), on = a.creature == k; if (u.Button("k" + i, x, 100, w, 600, "", on ? 1 : 0, null, on, can)) g.Client.Send(new Command { kind = CommandKind.Class, target = -1, value = i }); const float z = -0.006f; u.Icon(CreatureIcon(k), x + w / 2, 190, 140, can ? Ink.Toxic : Ink.Dim, 0, z); u.Text(c.name, x + w / 2, 272, 40, can ? Ink.White : Ink.Dim, "title", 0.5f, 0, z); float y = 334; y += u.Text(c.line, x + 18, y, 24, Ink.Grey, "body", 0, w - 36, z) + 14; if (g.Seeks) { u.Text("Only the shape and the way it moves differ. All seekers can do the same.", x + 18, 560, 22, Ink.Dim, "body", 0, w - 36, z); continue; } for (int n = 0; n < 3; n++) if (c.cool[n] > 0 || c.ability[n] == "AMBUSH") { u.Text(c.ability[n], x + 18, y, 24, Ink.White, "bold", 0, 0, z); y += 32; } u.Text(c.weakness, x + 18, 590, 23, Ink.Amber, "body", 0, w - 36, z);
            }
        }
        void Down(Ui u, MatchState s, Actor a)
        {
            u.Edge(0, 0, u.width, u.height, Ink.Red, 30, 5); u.Ring(580, 250, 130, 106, a.timer / g.balance.bleed, Ink.Red); u.Text(((int)Math.Ceiling(a.timer)).ToString(), 580, 178, 110, Ink.White, "title", 0.5f); u.Text(a.rescue > 0.01f ? "SOMEBODY HAS YOU" : "HOLD ON", 580, 410, 66, Ink.White, "title", 0.5f); if (a.rescue > 0.01f) u.Bar(280, 510, 600, 28, a.rescue, Ink.Teal); else { Actor near = null; float d = 99; foreach (Actor o in s.actors) if (o != a && o.Up && o.Survivor) { float x = Vec3.Distance(o.pose.head, a.pose.head); if (x < d) { d = x; near = o; } } u.Text(near != null ? near.name + " is " + (int)d + " m away. Call out, or knock." : "Nobody is left to help.", 580, 510, 36, Ink.Grey, "body", 0.5f); } u.Text("If nobody comes, you change sides.", 580, 610, 30, Ink.Dim, "body", 0.5f);
        }
        void Out(Ui u, MatchState s, Actor a)
        {
            bool free = a != null && a.life == Life.Escaped; u.Edge(0, 0, u.width, u.height, free ? Ink.Green : Ink.Line, 30, 3); if (pageFor > 7 && !menu) { u.Box(0, 0, u.width, u.height, 0, 0); } u.Icon(free ? "exit" : a == null || !a.used ? "clock" : "skull", 580, 130, 140, free ? Ink.Green : Ink.Grey); u.Text(free ? "YOU GOT OUT" : a == null || !a.used ? "A MATCH IS RUNNING" : "YOU ARE OUT", 580, 220, 76, Ink.White, "title", 0.5f); int alive = s.Count(o => o.Survivor && o.InPlay), bad = s.Count(o => o.Known && o.InPlay); u.Text(a == null || !a.used ? "You take part in the next one. Look on until then." : free ? "The others are still inside." : "Look on until it is over.", 580, 322, 36, Ink.Grey, "body", 0.5f); u.Icon("person", 470, 430, 46, Ink.Teal); u.Text(alive.ToString(), 500, 402, 50, Ink.White, "bold"); u.Icon("bio", 640, 430, 46, Ink.Toxic); u.Text(bad.ToString(), 670, 402, 50, Ink.White, "bold"); u.Text(Clock(s.clock), 580, 482, 56, Ink.White, "mono", 0.5f);
            u.Text("TRIGGERS: previous and next place to watch from. MENU: settings, or leave.", 580, 640, 27, Ink.Grey, "body", 0.5f);
        }

        void Results(Ui u, MatchState s, Actor a)
        {
            float y; if (g.Seeks) SeekBoard(u, s, a); else { int free = 0, lost = 0, caught = 0; foreach (Actor o in s.actors) if (o.used && o.index < MatchState.Players) { if (o.life == Life.Escaped) free++; else lost++; caught += o.infections; } bool mine = a != null && (a.life == Life.Escaped || a.team == Team.Infected && free == 0); uint tone = mine ? Ink.Teal : Ink.Red; u.Edge(0, 0, u.width, u.height, tone, 30, 4); u.Text(free == 0 ? "NOBODY GOT OUT" : free == 1 ? "ONE GOT OUT" : free + " GOT OUT", 34, 18, 60, Ink.White, "title"); u.Text(mine ? "YOUR SIDE WON" : "", 640, 38, 28, tone, "bold"); u.Text(Clock(s.phaseTime), 1126, 26, 42, Ink.Grey, "mono", 1);
            y = 104; foreach (Actor o in s.actors) { if (!o.used || o.index >= MatchState.Players) continue; bool me = o == a; u.Box(24, y, 560, 58, me ? Ink.Plate2 : Ink.Plate, 8); u.Icon(o.life == Life.Escaped ? "exit" : o.Infected ? o.creature == Creature.None ? "bio" : CreatureIcon(o.creature) : "skull", 54, y + 29, 38, o.life == Life.Escaped ? Ink.Green : o.Infected ? Ink.Toxic : Ink.Dim); u.Fit(o.name, 84, y + 13, 27, 210, me ? Ink.Teal : Ink.White, "bold"); string did = ""; void Did(int n, string one, string many) { if (n > 0) did += (did == "" ? "" : ", ") + n + " " + (n == 1 ? one : many); } Did(o.infections, "infected", "infected"); Did(o.rescues, "rescue", "rescues"); Did(o.tasks, "job", "jobs"); if (did == "") Did(o.downsMade, "taken down", "taken down"); u.Fit(did == "" ? "-" : did, 304, y + 16, 22, 266, Ink.Grey); y += 64; }
            u.Text($"Infected {caught}   Orders {s.finished}/{s.goal}   " + (g.medals.Count > 0 ? "" : ""), 30, 622, 25, Ink.Grey); float mx = 30; for (int i = 0; i < Math.Min(3, g.medals.Count); i++) { (string medal, int who) = g.medals[i]; if (u.Measure("bold", 21, medal) + mx > 560) break; u.Icon("star", mx + 14, 676, 28, Ink.Amber); u.Text(medal, mx + 32, 654, 21, Ink.White, "bold"); u.Text(s.actors[who].name, mx + 32, 678, 19, Ink.Grey); mx += Math.Max(u.Measure("bold", 21, medal), u.Measure("body", 19, s.actors[who].name)) + 56; } }
            Profile.Gain gain = g.gain; if (gain == null) { u.Text("Nothing to book.", 620, 120, 30, Ink.Grey); if (g.Seeks) SeekNext(u); return; } float t = pageFor - 0.8f; y = 104; int shown = 0; for (int i = 0; i < gain.lines.Count && i < 8; i++) { if (t < i * 0.22f) break; u.Text(gain.lines[i].text, 612, y, 28, Ink.White); u.Text("+" + gain.lines[i].xp, 1126, y, 30, Ink.Cyan, "bold", 1); y += 42; shown++; } if (shown != linesShown) { if (shown > linesShown) g.sound.Flat("ui_ok", 0.35f, 1 + shown * 0.05f, 0, Bus.Interface); linesShown = shown; }
            if (shown < Math.Min(8, gain.lines.Count)) { if (g.Seeks) SeekNext(u); return; } (int level, int into, int need) = Profile.LevelOf(P.xp); u.Box(606, 452, 526, 3, Ink.Line); u.Text("+" + gain.xp + " XP", 612, 464, 44, Ink.White, "title"); u.Icon("cell", 870, 490, 34, Ink.Amber); u.Text("+" + gain.tokens, 894, 470, 34, Ink.Amber, "bold"); u.Text("LEVEL " + level, 612, 528, 28, Ink.Teal, "bold"); u.Bar(740, 536, 386, 18, into / (float)need, Ink.Teal); if (gain.levelAfter > gain.levelBefore) u.Text("LEVEL UP", 1126, 484, 30, Ink.Green, "bold", 1); string got = gain.unlocked.Count > 0 ? "New in the issue room: " + string.Join(", ", gain.unlocked) : gain.featsDone.Count > 0 ? "Feat: " + string.Join(", ", gain.featsDone) : ""; if (got != "") u.Text(got, 612, 574, 24, Ink.Amber, "body", 0, 514, 0, 2);
            if (g.Seeks) SeekNext(u); else if (g.IsHost && g.Alone) { if (u.Button("rdy", 612, 634, 250, 66, "CONTINUE", 1, "check")) g.session.Host.SkipResults(); } else u.Text("Back to the lobby shortly.", 612, 652, 26, Ink.Grey); if (u.Button("lv", 874, 634, 252, 66, "LEAVE", 2, "exit")) g.Leave();
        }
        int linesShown;

        int menuTab; bool sure;
        void Menu(Ui u, MatchState s)
        {
            u.Edge(0, 0, u.width, u.height, Ink.Teal, 30, 3); int was = menuTab; u.Choice("mt", 24, 20, 900, 66, new[] { "MENU", "SETTINGS", "PLAYERS", "SPELLS" }, ref menuTab); if (was != menuTab) sure = false; if (u.Button("mx", 1050, 20, 86, 66, "", 0, "cross")) menu = false; switch (menuTab)
            {
                case 0: if (u.Button("m0", 200, 130, 760, 110, g.InMatch ? "BACK INTO IT" : "CLOSE", 1, "run")) menu = false; if (u.Button("m1", 200, 256, 760, 90, S.microphone ? "SWITCH MICROPHONE OFF" : "SWITCH MICROPHONE ON", 0, S.microphone ? "mute" : "mic", false, g.hasMicrophone)) { S.microphone = !S.microphone; g.Changed(); } if (!sure) { if (u.Button("m2", 200, 362, 760, 90, g.InMatch ? "LEAVE THIS MATCH" : "LEAVE THIS LOBBY", 2, "exit", false, g.InMatch || !g.IsHost || !g.Alone)) sure = true; } else { u.Text(g.InMatch ? "A bot takes your place. Really leave?" : "Really leave?", 580, 366, 30, Ink.White, "body", 0.5f); if (u.Button("m3", 200, 416, 372, 90, "LEAVE", 2)) { sure = menu = false; g.Leave(); } if (u.Button("m4", 588, 416, 372, 90, "STAY")) sure = false; }
                    u.Text(g.InMatch ? "The match goes on while you are here." : "", 580, 540, 28, Ink.Grey, "body", 0.5f); u.Text("Lobby code " + (g.Lobby?.code ?? ""), 580, 640, 28, Ink.Dim, "mono", 0.5f); break;
                case 1: SettingsBody(u, 24, 104, u.width - 48, u.height - 124); break;
                case 3: Book_(u); break;
                default: LobbyState l = g.Lobby; int n = 0; for (int i = 0; i < l.seats.Length; i++) { Seat q = l.seats[i]; if (!q.taken || i == g.Seat) continue; if (u.Button("mp" + i, 24, 110 + n * 72, 420, 64, q.name, 0, g.Silenced(q.account) ? "mute" : "person", chosen == i)) { chosen = i; reporting = false; } n++; } if (n == 0) u.Text("The others are bots.", 40, 130, 30, Ink.Grey); if (chosen >= 0 && l.seats[chosen].taken && chosen != g.Seat) Person(u, l.seats[chosen], 480, 104, 656); break;
            }
        }
        /// <summary>What is read in the dark while a place is being opened.</summary>
        void Way(Ui u)
        {
            string id = g.place.level.id; float part = g.Fetched(id); u.Edge(0, 0, u.width, u.height, Ink.Teal, 30, 4); u.Ring(580, 230, 90, 72, part < 1 ? part : (time * 0.6f) % 1, Ink.Teal); u.Text(id == "lobby" ? "BACK TO THE HOLDING AREA" : g.Run is Story t ? "MISSION " + (t.info.index + 1) + ": " + t.info.name : g.Run is Expedition x ? x.sector.name : g.Run is LastStand l ? l.arena.name : id == "training" ? "OPENING THE TRAINING" : "OPENING THE FACILITY", 580, 370, 60, Ink.White, "title", 0.5f); if (id != "lobby" && g.Run != null) u.Text(g.Run is Story t2 ? t2.info.line : g.Run is Expedition x2 ? "Depth " + x2.contract.depth : "", 580, 560, 32, Ink.Teal, "body", 0.5f);
            u.Text(part < 1 ? (int)(part * 100) + " % has arrived. It goes on by itself." : "It goes on in a moment.", 580, 470, 36, Ink.Grey, "body", 0.5f);
        }
        void Link(Ui u) { u.Edge(0, 0, u.width, u.height, Ink.Amber, 30, 4); u.Ring(580, 230, 90, 72, (time * 0.6f) % 1, Ink.Amber); u.Text(g.session.Status == SessionStatus.Migrating ? "THE HOST IS GONE" : "CONNECTION LOST", 580, 360, 66, Ink.White, "title", 0.5f); u.Text(g.session.Status == SessionStatus.Migrating ? "Another player takes over. The match goes on in a moment." : "Trying again. Your place is kept.", 580, 460, 36, Ink.Grey, "body", 0.5f); }

        // ---- the words

        bool HasWords() { if (g.State == null) return false; if (S.subtitles && g.sound.captions.Count > 0 || saidFor > 0 || noteFor > 0) return true; if (g.Run != null && (news.Count > 0 || orderFor > 0 || g.Run.Order != order || g.sound.captions.Exists(c => c.only))) return true; if (g.InMatch && g.State.mode == GameMode.Training && g.State.phase != MatchPhase.Results) return true; if (g.InMatch && pops.Count > 0) return true; return g.InMatch && (g.body.Winding >= 0 || g.body.ReachesWrongWay || g.body.ProgressHand >= 0) || g.InMatch && g.NoticeLeft > 0; }
        void Words(Ui u)
        {
            float dt = 0.1f; saidFor -= dt; noteFor -= dt; u.scale = S.textSize; float y = 0, mid = u.width / 2; MatchState s = g.State; Actor a = g.Me; void Line(string text, uint c, float size = 34, string font = "body", string icon = null, float turn = 0) { float w = Math.Min(u.Measure(font, size * u.scale, text) + (icon != null ? 60 : 0) + 44, u.width), h = u.Text(text, 0, 0, size, c, font, 0, u.width - 60, 0, 3, false); if (y > 0 && y + h + 14 > u.height) return; u.Box(mid - w / 2, y, w, h + 14, Ink.Fade(Ink.Black, 0.66f), 12); float x = mid; if (icon != null) { u.Icon(icon, mid - w / 2 + 36, y + h / 2 + 7, 38 * u.scale, c, turn); x += 22; } u.Text(text, icon != null || h > size * u.scale * 1.6f ? x - (w - 44) / 2 + (icon != null ? 8 : 0) : 30, y + 7, size, c, font, icon != null || h > size * u.scale * 1.6f ? 0 : 0.5f, u.width - 60, 0, 3); y += h + 22; }
            if (g.InMatch && s.mode == GameMode.Training && s.phase != MatchPhase.Results && a != null) Line(Match.Hint((Lesson)s.tasks[0].code), Ink.White, 36, "bold"); if (noteFor > 0) { Line(Lore.Title(note) + " is in your records now.", Ink.Amber, 32, "body", "note"); }
            if (g.InMatch && a != null) { if (g.body.Winding >= 0 && a.Infected) { CreatureSpec c = g.balance.Of(a.creature); Line(g.body.Ready ? c.ability[g.body.Winding] + ": LET GO" : c.ability[g.body.Winding], g.body.Ready ? Ink.Toxic : Ink.Grey, 34, "bold"); } if (g.body.ReachesWrongWay) Line("The other way round", Ink.Amber, 34, "bold", "right"); if (g.body.ProgressHand >= 0) { u.Bar(mid - 180, y + 4, 360, 16, g.body.Progress, Ink.Teal); y += 30; } if (saidFor > 0) Line(said, Ink.Toxic); for (int i = 0; i < pops.Count && i < 3; i++) Line("+" + pops[i].points + "  " + pops[i].text, Ink.Fade(Ink.Amber, Mathx.Clamp01(pops[i].left * 2)), 28, "bold"); for (int i = pops.Count - 1; i >= 0; i--) { var q = pops[i]; q.left -= dt; if (q.left <= 0) pops.RemoveAt(i); else pops[i] = q; } if (g.NoticeLeft > 0) Line(g.Notice, g.NoticeBad ? Ink.Red : Ink.Cyan, 28); }
            if (g.Run != null) Alone(g.Run, dt, (t, c, z, f, i) => Line(t, c, z, f, i)); int shown = 0; for (int i = g.sound.captions.Count - 1; i >= 0 && shown < 3; i--) { Caption c = g.sound.captions[i]; if (!S.subtitles && !c.only) continue; uint ink = c.speech ? Ink.White : Ink.Cyan; if (c.placed && !c.speech) { float b = Bearing(c.at); Line(c.text, Ink.Fade(ink, Mathx.Clamp01(c.left * 3)), 28, "body", "up", b); } else Line((c.who != "" ? c.who + ":  " : "") + c.text, Ink.Fade(ink, Mathx.Clamp01(c.left * 3)), 32); shown++; } u.scale = 1;
        }

        // ---- who that is

        /// <summary>Names float over those one belongs with, while one looks at them. Nobody gets to read the name of a hunter in the dark, or of the hunted.</summary>
        void Names(in Pose me, Actor a, MatchState s)
        {
            for (int i = 0; i < names.Length; i++)
            {
                Figure f = g.cast.all[i]; Panel p = names[i]; p.shown = false; if (!f.shown || f.own || f.name == "" || f.solid < 0.5f) continue; if (g.InMatch && s.phase != MatchPhase.Results && a != null && a.InPlay && s.actors[i].Known != a.Known) continue; Vec3 to = f.pose.head - me.head; float d = to.Length, far = g.InMatch ? a != null && a.InPlay ? 6 : 14 : 9; if (d > far || d < 0.3f || Vec3.Dot(to / d, me.headRot.Forward) < 0.86f) continue; Room r = g.place.level.RoomAt(f.pose.head); if (r != null && !g.sight.seen[r.id]) continue;
                Vec3 at = f.pose.head + Vec3.Up * (0.30f + 0.03f * d); p.shown = true; p.bright = Mathx.Clamp01((far - d) * 1.5f); p.ui.unit = 0.0005f + 0.00016f * d; p.Face(at, (me.head - at).WithY(0).Normalized, Vec3.Up);
            }
        }
        void Name(Ui u, int i)
        {
            Figure f = g.cast.all[i]; Seat q = g.Lobby?.seats[i]; bool silent = q != null && g.Silenced(q.account), talks = f.talk > 0.06f, down = g.InMatch && g.State.actors[i].life == Life.Downed, ready = !g.InMatch && q != null && q.ready; string icon = down ? "heart" : silent ? "mute" : talks ? "mic" : ready ? "check" : null; uint ink = down ? Ink.Red : silent ? Ink.Dim : talks ? Ink.Teal : Ink.Green; float w = Math.Min(u.Measure("bold", 44, f.name), u.width - 110) + 44 + (icon != null ? 56 : 0), x = (u.width - w) / 2;
            u.Box(x, 6, w, 72, Ink.Fade(Ink.Black, 0.55f), 20); if (f.fit.title > 0) { string t = Cosmetics.Get(LookSlot.Title, f.fit.title).name; u.Text(t, u.width / 2, 84, 26, Ink.Teal, "bold", 0.5f); } if (icon != null) { u.Icon(icon, x + 44, 42, 48, ink); x += 56; } u.Fit(f.name, x + 22, 14, 44, u.width - 110, Ink.White, "bold");
        }

        // ---- what lies under a hand

        void Tag(Ui u, int h)
        {
            Focus f = g.body.focus[h]; string what = "", how = "GRIP"; string icon = "hand"; MatchState s = g.State; if (f.item >= 0) { ItemKind k = s.items[f.item].kind; what = ItemName(k); icon = ItemIcon(k); if (g.Run != null && ItemUse(k) != "") how = ItemUse(k); } else if (f.actor >= 0) { what = s.actors[f.actor].name; how = "HOLD BOTH HANDS ON"; icon = "heart"; } else if (f.device >= 0) { DeviceDef d = g.place.level.devices[f.device]; DeviceNow n = s.devices[f.device]; what = d.label ?? (d.kind == DeviceKind.HoldPad ? "PALM READER" : d.kind.ToString().ToUpperInvariant()); bool shut = n.Has(DeviceFlags.Locked) || n.Has(DeviceFlags.Bolted) || n.Has(DeviceFlags.Jammed); how = d.kind switch { DeviceKind.Button => "PRESS", DeviceKind.HoldPad => "HOLD YOUR PALM ON IT", DeviceKind.Valve => "GRIP AND TURN", DeviceKind.Crank => "GRIP AND TURN", DeviceKind.Lever => "GRIP AND PULL DOWN", DeviceKind.Breaker => "GRIP AND FLIP", _ => shut ? n.Has(DeviceFlags.Jammed) ? "JAMMED" : "LOCKED" : "GRIP AND SLIDE" }; icon = shut ? "lock" : d.kind == DeviceKind.Door || d.kind == DeviceKind.Shutter || d.kind == DeviceKind.Cabinet ? "door" : "hand"; }
            float w = Math.Max(u.Measure("bold", 28, what), u.Measure("body", 20, how)) + 96, x = (u.width - w) / 2; u.Box(x, 0, w, u.height, Ink.Fade(Ink.Back, 0.85f), 16); u.Icon(icon, x + 38, 38, 44, Ink.Cyan); u.Text(what, x + 70, 6, 28, Ink.White, "bold"); u.Text(how, x + 70, 42, 20, Ink.Grey);
        }

        // ---- the machines of Site 09

        TaskNow Task(TaskKind k) { MatchState s = g.State; for (int i = 0; i < s.taskCount; i++) if (s.tasks[i].kind == k) return s.tasks[i]; return null; }
        bool Dead(Ui u, string terminal) { DeviceDef d = g.place.level.Device(terminal); bool on = d.room < 0 || g.State.Powered(g.place.level.rooms[d.room].zone); u.Box(0, 0, u.width, u.height, 0xFF060A0C, 12); if (!on) u.Text(time % 2 < 1 ? "NO POWER_" : "NO POWER", u.width / 2, u.height / 2 - 20, 30, Ink.Fade(Ink.Red, 0.5f), "mono", 0.5f); return !on; }
        void Formula(Ui u)
        {
            u.Box(0, 0, u.width, u.height, 0xFF060A0C, 12); float w = u.width, h = u.height; TaskNow t = Task(TaskKind.Synthesis); u.Text("FORMULA", w / 2, h * 0.06f, h * 0.12f, Ink.Teal, "title", 0.5f); if (t == null || !t.open) { u.Text(t == null ? "NOTHING ORDERED" : "WAITING FOR AN ORDER", w / 2, h * 0.45f, h * 0.08f, Ink.Dim, "mono", 0.5f); return; } if (t.done) { u.Icon("check", w / 2, h * 0.55f, h * 0.36f, Ink.Green); return; }
            for (int p = 0; p < 3; p++) { ItemKind k = Match.ChemAt(t.code, p); uint c = k == ItemKind.ChemRed ? Ink.Red : k == ItemKind.ChemGreen ? Ink.Green : 0xFF5AA0FF; float x = w * (0.2f + p * 0.3f), r = h * 0.17f; u.Ring(x, h * 0.5f, r, 0, 1, c); u.Text(k == ItemKind.ChemRed ? "R" : k == ItemKind.ChemGreen ? "G" : "B", x, h * 0.5f - r * 0.62f, r * 1.1f, Ink.Black, "title", 0.5f); u.Text((p + 1).ToString(), x, h * 0.72f, h * 0.1f, Ink.White, "bold", 0.5f); bool filled = g.State.devices[p == 0 ? t.d0 : p == 1 ? t.d1 : t.d2].holds != ItemKind.None; if (filled) u.Icon("dot", x, h * 0.9f, h * 0.07f, Ink.Cyan); if (p < 2) u.Icon("plus", w * (0.35f + p * 0.3f), h * 0.5f, h * 0.1f, Ink.Grey); }
        }
        void Breakers(Ui u)
        {
            u.Box(0, 0, u.width, u.height, 0xFF060A0C, 12); float w = u.width, h = u.height; TaskNow t = Task(TaskKind.Lockdown); u.Text("LOCKDOWN", w / 2, h * 0.06f, h * 0.12f, t != null && t.open && !t.done ? Ink.Red : Ink.Teal, "title", 0.5f); if (t == null || !t.open || t.done) { u.Text(t != null && t.done ? "LIFTED" : "NOT ACTIVE", w / 2, h * 0.45f, h * 0.1f, Ink.Dim, "mono", 0.5f); return; } string[] names = { "breaker_a", "breaker_b", "breaker_c", "breaker_d" };
            for (int b = 0; b < 4; b++) { float x = w * (0.14f + b * 0.24f), bw = w * 0.14f, top = h * 0.3f, bh = h * 0.36f; bool want = (t.code >> b & 1) != 0, have = g.State.devices[g.place.level.Device(names[b]).id].value > 0.5f; u.Edge(x - bw / 2, top, bw, bh, Ink.Line, 10, 3); u.Box(x - bw * 0.38f, want ? top + bh * 0.52f : top + bh * 0.06f, bw * 0.76f, bh * 0.42f, have == want ? Ink.Green : Ink.Amber, 8); u.Text("ABCD"[b].ToString(), x, h * 0.7f, h * 0.11f, Ink.White, "bold", 0.5f); } u.Text("Set the breakers like this, then pull RESET", w / 2, h * 0.87f, h * 0.06f, Ink.Grey, "body", 0.5f);
        }
        void Orders(Ui u)
        {
            u.Box(0, 0, u.width, u.height, 0xFF060A0C, 12); MatchState s = g.State; float w = u.width, h = u.height; u.Text("ORDERS", w * 0.05f, h * 0.05f, h * 0.12f, Ink.Teal, "title"); u.Text(Clock(s.phase == MatchPhase.HeadStart ? s.phaseTime : s.clock), w * 0.95f, h * 0.06f, h * 0.11f, Ink.White, "mono", 1); float y = h * 0.25f; if (s.taskCount == 0) { u.Text("There are no orders. Find a way out.", w / 2, h * 0.45f, h * 0.08f, Ink.Amber, "body", 0.5f); return; }
            for (int i = 0; i < s.taskCount; i++) { TaskNow t = s.tasks[i]; float r = h * 0.17f; u.Icon(t.done ? "check" : t.open ? TaskIcon(t.kind) : "lock", w * 0.09f, y + r * 0.45f, r * 0.8f, t.done ? Ink.Green : t.open ? Ink.Teal : Ink.Dim); u.Text(t.open || t.done ? TaskName(t.kind) : "TO FOLLOW", w * 0.16f, y, h * 0.075f, t.open ? Ink.White : Ink.Dim, "bold"); if (t.open) u.Text(t.hint, w * 0.16f, y + h * 0.085f, h * 0.05f, Ink.Grey); if (t.open && !t.done) u.Bar(w * 0.72f, y + h * 0.03f, w * 0.23f, h * 0.03f, t.progress, Ink.Teal); y += r + h * 0.02f; }
            u.Text(s.phase == MatchPhase.Extraction ? "ALL DONE. LEAVE." : s.finished + " of " + s.goal + " done", w * 0.05f, h * 0.86f, h * 0.07f, s.phase == MatchPhase.Extraction ? Ink.Green : Ink.Grey, "bold");
        }
    }
}
