using System;
using System.Collections.Generic;
using Finding = Outbreak.Simulation.Find;

namespace Outbreak.Simulation
{
    /// <summary>The machine in the holding area for whoever goes down alone: the campaign, expeditions, the arenas, what one has learned, and the archive.</summary>
    public sealed partial class Screens
    {
        enum Den { Main, Campaign, Expeditions, Stand, Body, Archive }
        Den den; int picked = -1, stood, branch, shelf, sheet, volume, reads = -1; Route route; Modifier made; bool again, wipes; SoloSave A => g.alone; const float Up = -0.005f; /// <summary>The colour of the smaller line on a button, which has to be readable when the button is lit too.</summary>
        static uint Small(bool lit, uint c = Ink.Grey) => lit ? 0xFFDDEBEA : c;
        static readonly string[] hardNames = { "STORY", "NORMAL", "HARD", "NIGHTMARE" }; Difficulty Hard => (Difficulty)(A.difficulty & 3);

        void Descent(Ui u)
        {
            switch (den)
            {
                case Den.Campaign: Head(u, "THE DESCENT", "flag"); Campaign(u); break; case Den.Expeditions: Head(u, "CONTAINMENT EXPEDITIONS", "ping"); Expeditions(u); break; case Den.Stand: Head(u, "LAST SURVIVOR", "clock"); Arenas(u); break;
                case Den.Body: Head(u, "WHAT YOU HAVE BECOME", "bio"); Growth(u); break; case Den.Archive: Head(u, "RESEARCH ARCHIVE", "note"); Archive(u); break; default: Den_(u); break;
            }
            Foot(u);
        }
        void Head(Ui u, string title, string icon) { Frame(u, title, null, icon); if (u.Button("back", 1300, 14, 176, 64, "BACK", 0, "left")) { den = Den.Main; wipes = false; } }
        /// <summary>While a place is being fetched, or as long as somebody else is here, nothing can be started. Returns true if that is so.</summary>
        bool Busy(Ui u, float x, float y, float w)
        {
            if (g.Coming) { u.Ring(x + 50, y + 48, 40, 30, g.Arrived, Ink.Teal); u.Text(g.Waiting, x + 106, y + 28, 30, Ink.White, "bold"); if (u.Button("stop", x + w - 170, y + 6, 170, 84, "STOP", 2, "cross")) g.StopLooking(); return true; }
            if (g.CanDescend) return false; u.Text("This is for one, and you are not alone here.", x, y + 4, 27, Ink.Amber); if (u.Button("alone", x, y + 42, w, 56, "LEAVE THIS LOBBY", 2, "exit")) g.Leave(); return true;
        }

        void Den_(Ui u)
        {
            int level = A.Level; Frame(u, "SINGLE PLAYER", g.stored < 0 ? "Needs no network and nobody else." : g.stored >= 1 ? "Kept on this headset. Needs no network." : "To start without a network, keep it from the start page.", "person"); int next = Math.Min(A.Reached, SoloSave.Missions - 1); MissionInfo m = MissionInfo.Of(A.going?.mission ?? next); int done = A.Reached, met = 0; foreach (MissionRecord r in A.missions) met += SoloSave.CountBits(r.challenges);
            bool Entry(int i, string id, string icon, string title, string line, bool able = true) { float y = 106 + i * 105; bool hit = u.Button(id, 30, y, 690, 98, "", i == 0 ? 1 : 0, null, false, able); u.Icon(icon, 88, y + 49, 56, able ? Ink.Teal : Ink.Dim, 0, Up); u.Fit(title, 140, y + 10, 38, 560, able ? Ink.White : Ink.Dim, "title", 0, Up); u.Fit(line, 142, y + 58, 24, 556, Ink.Grey, "body", 0, Up); return hit; }
            if (Entry(0, "d0", "flag", "THE DESCENT", done == 0 && A.going == null ? "Ten missions. You wake up in a ward with one patient." : done >= SoloSave.Missions ? "Finished. " + SoloSave.CountBits(A.endings) + " of 3 endings seen." : "Mission " + (done + 1) + " of " + SoloSave.Missions + ": " + MissionInfo.Of(next).name)) { den = Den.Campaign; picked = m.index; }
            if (Entry(1, "d1", "ping", "CONTAINMENT EXPEDITIONS", A.contract != null ? "You are still down there: depth " + A.contract.depth + "." : "Never the same twice. As deep as you dare." + (A.stats[(int)SoloStat.Depths] > 0 ? " Deepest: " + A.stats[(int)SoloStat.Depths] : ""))) den = Den.Expeditions;
            int best = 0; foreach (StandRecord r in A.board) best = Math.Max(best, r.wave); if (Entry(2, "d2", "clock", "LAST SURVIVOR", best > 0 ? "Most waves held: " + best : "They keep coming. How long can you last?")) den = Den.Stand;
            if (Entry(3, "d3", "hand", "TRAINING", P.trained ? "Done. You can come back at any time." : "Five minutes. Learn to move with your hands first.", g.CanTrain && !g.Coming)) g.Train();
            if (Entry(4, "d4", "note", "RESEARCH ARCHIVE", "Found: " + A.FoundCount + " of " + Finding.Total + ".  What they are, and what happened here.")) den = Den.Archive;

            bool lives = Refuge.Lives(A); int home = 0; foreach (Soul s in A.book.souls) if (!s.Beast && (s.fate == Fate.Refuge || s.fate == Fate.Along)) home++; if (Entry(5, "d5", "people", "THE REFUGE", !lives ? "Nobody lives there yet. There are people down there." : home == 1 ? "One person waits for you in the laundry." : home + " people wait for you in the laundry.", lives && !g.Coming && g.CanDescend)) g.Visit();

            u.Box(750, 112, 720, 262, Ink.Plate, 14); Label(u, A.going != null ? "WHERE YOU ARE" : done >= SoloSave.Missions ? "ONCE MORE" : "NEXT", 776, 126); u.Text((m.index + 1).ToString(), 776, 150, 84, Ink.Teal, "title"); float nx = 776 + u.Measure("title", 84, (m.index + 1).ToString()) + 24; u.Fit(m.name, nx, 158, 44, 1444 - nx, Ink.White, "title"); u.Text(m.line, nx, 212, 25, Ink.Grey, "body", 0, 1444 - nx, 0, 2);
            if (!Busy(u, 776, 272, 668)) { if (u.Button("go", 776, 280, 400, 80, A.going != null ? "GO ON" : done == 0 ? "BEGIN" : "START", 1, "run", false, true, 40)) g.Go(m.index, Hard, A.going?.plus ?? again, false); u.Text(hardNames[(int)(A.going != null ? (Difficulty)A.going.difficulty : Hard)], 1200, 288, 26, Ink.Cyan, "bold"); u.Text(A.going != null ? "from the last saved place" : "change it under THE DESCENT", 1200, 322, 21, Ink.Grey); }
            (int _, int into, int need) = SoloSave.LevelOf(A.xp); u.Box(750, 388, 720, 172, Ink.Plate, 14); u.Text("LEVEL " + level, 776, 402, 40, Ink.White, "title"); u.Bar(776, 458, 400, 18, into / (float)need, Ink.Teal); u.Text(into + " / " + need, 776, 484, 22, Ink.Grey); u.Text(A.Points == 0 ? "No points to spend" : A.Points == 1 ? "1 point to spend" : A.Points + " points to spend", 776, 516, 26, A.Points > 0 ? Ink.Amber : Ink.Grey, "bold"); if (u.Button("grow", 1200, 408, 250, 132, "", A.Points > 0 ? 1 : 0)) den = Den.Body; u.Icon("bio", 1325, 446, 50, Ink.Toxic, 0, Up); u.Text("UPGRADES", 1325, 482, 27, Ink.White, "bold", 0.5f, 0, Up);
            u.Box(750, 574, 720, 158, Ink.Plate, 14); for (int i = 0; i < 5; i++) { bool has = A.Has((SoloAbility)i); u.Icon(has ? AbilityInfo.All[i].icon : "lock", 796 + i * 62, 624, 44, has ? Ink.Toxic : Ink.Dim); } Label(u, "ABILITIES " + SoloSave.CountBits(A.abilities) + " / 5", 776, 662); u.Text("Missions", 1110, 588, 24, Ink.Grey); u.Text(done + " / " + SoloSave.Missions, 1446, 588, 26, Ink.White, "bold", 1); u.Text("Challenges met", 1110, 622, 24, Ink.Grey); u.Text(met + " / " + SoloSave.Missions * 5, 1446, 622, 26, Ink.White, "bold", 1); u.Text("Hidden places", 1110, 656, 24, Ink.Grey); u.Text(SoloSave.CountBits(A.secrets) + " / " + SoloSave.Missions, 1446, 656, 26, Ink.White, "bold", 1); u.Text("Endings", 1110, 690, 24, Ink.Grey); u.Text(SoloSave.CountBits(A.endings) + " / 3", 1446, 690, 26, Ink.White, "bold", 1);
        }

        void Harder(Ui u, float x, float y, float w) { Label(u, "HOW HARD", x + 4, y); int d = A.difficulty; if (u.Choice("hard", x, y + 28, w, 58, hardNames, ref d)) { A.difficulty = (byte)d; g.Kept(1); } u.Text(Hardness.Of(Hard).line, x + 4, y + 92, 23, Ink.Grey, "body", 0, w); }

        // ---- the campaign

        void Campaign(Ui u)
        {
            if (picked < 0) picked = Math.Min(A.Reached, SoloSave.Missions - 1); for (int i = 0; i < SoloSave.Missions; i++) { MissionInfo q = MissionInfo.Of(i); bool open = A.Open(i); float y = 108 + i * 64; if (u.Button("m" + i, 30, y, 600, 58, "", 0, null, i == picked)) { picked = i; wipes = false; } u.Text((i + 1).ToString(), 62, y + 10, 32, open ? Small(i == picked, Ink.Teal) : Small(i == picked, Ink.Dim), "title", 0.5f, 0, Up); u.Fit(open ? q.name : "- - -", 100, y + 13, 28, 400, open ? Ink.White : Ink.Dim, "bold", 0, Up); if (!open) u.Icon("lock", 600, y + 29, 30, Ink.Dim, 0, Up); else if (A.going?.mission == i) u.Icon("run", 556, y + 29, 30, Ink.Amber, 0, Up); if (A.Did(i)) u.Text(MissionInfo.Grade(A.missions[i].grade), 604, y + 9, 34, A.missions[i].grade >= 5 ? Ink.Amber : Ink.Green, "title", 0.5f, 0, Up); }
            MissionInfo m = MissionInfo.Of(picked); MissionRecord r = A.missions[picked]; const float X = 660, W = 810; if (!A.Open(picked)) { u.Icon("lock", X + W / 2, 300, 120, Ink.Dim); u.Text("First finish " + MissionInfo.Of(picked - 1).name + ".", X + W / 2, 390, 36, Ink.Grey, "body", 0.5f); return; }
            u.Icon(m.icon, X + 40, 150, 70, Ink.Teal); u.Text(m.name, X + 92, 106, 50, Ink.White, "title"); u.Text(m.line, X + 94, 166, 25, Ink.Grey, "body", 0, W - 100); int found = 0; var finds = Finding.In(picked); foreach (Finding f in finds) if (A.Found(f.id)) found++; bool secret = (A.secrets & 1u << picked) != 0;
            for (int i = 0; i < 5; i++) { bool has = (r.challenges & 1 << i) != 0; float y = 214 + i * 40; u.Icon(has ? "star" : "dot", X + 24, y + 16, has ? 32 : 18, has ? Ink.Amber : Ink.Dim); u.Text(MissionInfo.Challenges[i], X + 52, y + 2, 25, has ? Ink.White : Ink.Grey, "bold"); u.Text(i == 3 ? "Finish within " + Clock(m.par) + "." : MissionInfo.ChallengeLines[i], X + 290, y + 4, 23, Ink.Grey); }
            u.Box(X, 422, W, 74, Ink.Plate, 10); u.Text("Found", X + 20, 430, 21, Ink.Grey); u.Text(found + " / " + finds.Count, X + 20, 454, 28, Ink.White, "bold"); u.Text("Best time", X + 170, 430, 21, Ink.Grey); u.Text(r.best > 0 ? Clock(r.best) : "-", X + 170, 454, 28, Ink.White, "bold"); u.Text("Hidden place", X + 330, 430, 21, Ink.Grey); u.Fit(secret ? m.secret : "not found", X + 330, 456, 25, 290, secret ? Ink.Amber : Ink.Dim, "bold"); u.Text("Finished on", X + 640, 430, 21, Ink.Grey); for (int i = 0; i < 4; i++) u.Text(hardNames[i].Substring(0, 1), X + 640 + i * 38, 454, 28, (r.done & 1 << i) != 0 ? Ink.Green : Ink.Dim, "bold");
            Harder(u, X, 506, W); bool goes = A.going != null && A.going.mission == picked; if (Busy(u, X, 640, W)) return; float bx = X; if (goes) { if (u.Button("on", bx, 640, 300, 84, "GO ON", 1, "run", false, true, 40)) g.Go(picked, Hard, again, false); bx += 312; }
            if (A.plus > 0) { u.Toggle("plus", X + W - 330, 736, 330, 50, "NEW GAME PLUS", ref again); } if (goes || A.going == null) { if (u.Button("new", bx, 640, X + W - bx, 84, goes ? "FROM THE START" : A.Did(picked) ? "PLAY AGAIN" : "START", goes ? 0 : 1, goes ? "left" : "run", false, true, 40)) g.Go(picked, Hard, again, true); }
            else if (!wipes) { if (u.Button("new", bx, 640, X + W - bx, 84, A.Did(picked) ? "PLAY AGAIN" : "START", 1, "run", false, true, 40)) wipes = true; }
            else { if (u.Button("yes", bx, 640, 400, 84, "START ANYWAY", 2, "warn")) { wipes = false; g.Go(picked, Hard, again, true); } if (u.Button("no", bx + 412, 640, W - 412, 84, "BACK", 0)) wipes = false; u.Text("Your saved place in " + MissionInfo.Of(A.going.mission).name + " is given up.", X + 4, 734, 24, Ink.Amber); return; }
            if (goes) u.Text("Saved in this mission on " + hardNames[A.going.difficulty & 3] + ", after " + Clock(A.going.time) + ".", X + 4, 744, 22, Ink.Grey, "body", 0, 470); else if (A.plus > 0) u.Text("More of them, other bottles, more to earn.", X + 4, 744, 22, Ink.Grey);
        }

        // ---- expeditions

        void Expeditions(Ui u)
        {
            Contract c = A.contract; if (c != null) { Camp(u, c, 30, 112, 1440); return; } string[] icons = { "repair", "samples", "lockdown" };
            for (int i = 0; i < 3; i++) { Route r = (Route)i; float x = 30 + i * 484; if (u.Button("r" + i, x, 108, 472, 186, "", 0, null, r == route)) route = r; u.Icon(icons[i], x + 58, 166, 66, r == route ? Ink.White : Ink.Teal, 0, Up); u.Fit(Sector.RouteName(r), x + 106, 128, 34, 352, Ink.White, "title", 0, Up); u.Text(Sector.RouteLine(r), x + 108, 176, 24, Small(r == route), "body", 0, 350, Up); }
            Label(u, "MAKE IT WORSE, FOR MORE", 34, 306); for (int i = 0; i < Contract.Mods.Length; i++) { (Modifier m, string name, string line) = Contract.Mods[i]; float x = 30 + i % 3 * 484, y = 336 + i / 3 * 92; bool on = (made & m) != 0; if (u.Button("x" + i, x, y, 472, 84, "", 0, null, on)) made ^= m; u.Icon(on ? "check" : "plus", x + 34, y + 42, 34, on ? Ink.Amber : Ink.Dim, 0, Up); u.Text(name, x + 64, y + 9, 26, on ? Ink.White : Ink.Grey, "bold", 0, 0, Up); u.Fit(line, x + 64, y + 45, 21, 396, Small(on), "body", 0, Up); }
            Harder(u, 30, 530, 760); var first = new Contract { route = route, modifiers = made, difficulty = A.difficulty }; u.Box(820, 530, 650, 118, Ink.Plate, 12); u.Text("Everything is worth", 842, 542, 24, Ink.Grey); u.Text("x " + first.Factor.ToString("0.00"), 842, 572, 52, Ink.Amber, "title"); u.Text("Deepest " + A.stats[(int)SoloStat.Depths] + "    Came up " + A.stats[(int)SoloStat.Extractions] + " times\nDepths done " + A.stats[(int)SoloStat.Expeditions] + "    Lost " + A.stats[(int)SoloStat.Failed], 1060, 556, 25, Ink.Grey, "body", 0, 400);
            if (!Busy(u, 820, 656, 650)) if (u.Button("dive", 820, 660, 650, 92, "GO DOWN", 1, "run", false, true, 44)) g.Go(new Contract { route = route, modifiers = made, difficulty = A.difficulty, seed = (uint)Protocol.NewToken() | 1 }); u.Text("After every depth you choose: up with everything, or deeper. Whoever is caught keeps half.", 34, 680, 24, Ink.Grey, "body", 0, 760);
        }
        /// <summary>Between two depths: what has been gathered, what comes next, and the choice.</summary>
        void Camp(Ui u, Contract c, float x, float y, float w)
        {
            Sector s = c.Where; float half = w * 0.42f, rx = x + half + 24, rw = w - half - 24; u.Box(x, y, half, 430, Ink.Plate, 14); Label(u, "WHAT YOU CARRY", x + 22, y + 14); for (int i = 0; i < 6; i++) { u.Text(Recipe.NameOf((Matter)i), x + 24, y + 50 + i * 38, 25, c.haul[i] > 0 ? Ink.White : Ink.Dim); u.Text(c.haul[i].ToString(), x + half - 24, y + 48 + i * 38, 28, c.haul[i] > 0 ? Ink.Cyan : Ink.Dim, "bold", 1); }
            u.Box(x + 22, y + 284, half - 44, 2, Ink.Line); u.Text(c.xp + " XP", x + 24, y + 296, 44, Ink.Amber, "title"); u.Text("Health " + (int)c.health + "    Infection " + (int)(c.infection * 100) + " %", x + 24, y + 356, 24, Ink.Grey); u.Text("On the belt: " + c.kit.Count, x + 24, y + 388, 24, Ink.Grey);
            u.Box(rx, y, rw, 430, Ink.Plate, 14); Label(u, c.finished == 0 ? "WHERE YOU WERE GOING" : "FURTHER DOWN", rx + 22, y + 14); u.Text("DEPTH " + c.depth, rx + 22, y + 44, 30, Ink.Toxic, "bold"); u.Fit(s.name, rx + 22, y + 78, 52, rw - 44, Ink.White, "title"); float ty = y + 148; foreach (Assignment a in c.Tasks) { u.Icon("flag", rx + 38, ty + 16, 28, Ink.Teal); u.Fit(Contract.Name(a), rx + 64, ty, 27, rw - 90, Ink.White, "bold"); ty += 40; } u.Icon("star", rx + 38, ty + 16, 28, Ink.Amber); u.Fit(Contract.Name(c.Extra) + ": " + Contract.Line(c.Extra), rx + 64, ty + 2, 24, rw - 90, Ink.Grey); ty += 44; string worse = ""; foreach (var m in Contract.Mods) if (c.Has(m.m)) worse += (worse == "" ? "" : ", ") + m.name; if (worse != "") u.Text(worse, rx + 24, ty, 22, Ink.Red, "bold", 0, rw - 48, 0, 2); u.Text("Everything is worth x " + c.Factor.ToString("0.00"), rx + 24, y + 392, 24, Ink.Amber);
            float by = y + 446; if (!g.Coming) { if (c.finished > 0) { if (u.Button("up", x, by, half, 96, "UP WITH IT", 1, "exit", false, true, 40)) { g.Extract(); g.Tell("Everything is in the store."); if (g.InMatch) g.Ascend(); } } else if (u.Button("drop", x, by, half, 96, "GIVE IT UP", 2, "cross")) { A.contract = null; g.Kept(); if (g.InMatch) g.Ascend(); } } if (!Busy(u, rx, by, rw) && u.Button("deep", rx, by, rw, 96, c.finished > 0 ? "DEEPER" : "GO ON", c.finished > 0 ? 2 : 1, "run", false, true, 40)) g.Go(c);
        }

        // ---- the arenas

        void Arenas(Ui u)
        {
            for (int i = 0; i < Arena.All.Length; i++) { Arena a = Arena.All[i]; float y = 108 + i * 118; if (u.Button("a" + i, 30, y, 620, 108, "", 0, null, i == stood)) stood = i; u.Fit(a.name, 56, y + 14, 36, 440, Ink.White, "title", 0, Up); StandRecord best = A.board.Find(r => r.arena == i); u.Text(best != null ? "Best: wave " + best.wave + ", " + hardNames[best.difficulty & 3].ToLowerInvariant() : "Nobody has held it yet.", 58, y + 64, 24, Small(i == stood, best != null ? Ink.Cyan : Ink.Grey), "body", 0, 0, Up); if (best != null) u.Text(best.wave.ToString(), 616, y + 20, 60, Small(i == stood, Ink.Teal), "title", 1, 0, Up); }
            Arena here = Arena.All[stood]; const float X = 680, W = 790; u.Text(here.name, X, 104, 46, Ink.White, "title"); u.Text(here.line, X + 2, 160, 26, Ink.Grey, "body", 0, W); Label(u, "THE BOARD OF THIS HEADSET", X + 4, 226); u.Text("WAVE", X + 80, 254, 20, Ink.Dim, "bold"); u.Text("DRIVEN OFF", X + 190, 254, 20, Ink.Dim, "bold"); u.Text("TIME", X + 350, 254, 20, Ink.Dim, "bold"); u.Text("UNHURT", X + 470, 254, 20, Ink.Dim, "bold"); u.Text("HOW HARD", X + 610, 254, 20, Ink.Dim, "bold");
            var l = A.board.FindAll(r => r.arena == stood); for (int i = 0; i < SoloSave.BoardSize; i++) { float y = 280 + i * 44; u.Box(X, y, W, 40, i % 2 == 0 ? Ink.Plate : 0xFF10191E, 8); u.Text((i + 1).ToString(), X + 30, y + 5, 25, Ink.Teal, "bold", 0.5f); if (i >= l.Count) { u.Text("-", X + 80, y + 5, 25, Ink.Dim); continue; } StandRecord r = l[i]; u.Text(r.wave.ToString(), X + 80, y + 4, 27, Ink.White, "bold"); u.Text(r.downed.ToString(), X + 190, y + 5, 25, Ink.Grey); u.Text(Clock(r.time), X + 350, y + 5, 25, Ink.Grey); u.Text(Clock(r.unhurt), X + 470, y + 5, 25, Ink.Grey); u.Text(hardNames[r.difficulty & 3], X + 610, y + 6, 23, Ink.Grey); }
            Harder(u, X, 508, W); if (!Busy(u, X, 640, W)) if (u.Button("hold", X, 644, W, 92, "HOLD OUT", 1, "clock", false, true, 44)) g.Go(stood, Hard);
        }

        // ---- what one has become

        void Growth(Ui u)
        {
            u.Choice("br", 30, 108, 1440, 62, new[] { "MOBILITY", "SURVIVAL", "EQUIPMENT", "INTELLIGENCE", "ABILITIES" }, ref branch); if (branch == 4) { Gifts(u); return; } u.Text(A.Points + (A.Points == 1 ? " point to spend." : " points to spend.") + " One for every level, two for every ending.", 34, 184, 26, A.Points > 0 ? Ink.Amber : Ink.Grey); int n = 0; foreach (SkillInfo k in SkillInfo.All)
            {
                if ((int)k.branch != branch) continue; float x = 30 + n % 2 * 726, y = 226 + n / 2 * 170; int rank = A.Rank(k.skill); bool may = SkillInfo.May(A, k.skill), full = rank >= k.ranks; u.Box(x, y, 714, 158, rank > 0 ? Ink.Mix(Ink.Plate, Ink.Toxic, 0.12f) : Ink.Plate, 12); u.Fit(k.name, x + 24, y + 14, 34, 430, Ink.White, "title"); u.Text(k.line, x + 24, y + 62, 24, Ink.Grey, "body", 0, 450, 0, 2); for (int i = 0; i < k.ranks; i++) u.Ring(x + 36 + i * 32, y + 134, 11, i < rank ? 0 : 7, 1, i < rank ? Ink.Toxic : Ink.Dim);
                if (k.needs != null && A.Rank(k.needs.Value) == 0) u.Text("needs " + SkillInfo.Of(k.needs.Value).name, x + 36 + k.ranks * 32, y + 120, 21, Ink.Dim, "body"); if (full) { u.Icon("check", x + 600, y + 79, 54, Ink.Green); } else if (u.Button("k" + (int)k.skill, x + 500, y + 36, 194, 86, "LEARN", may ? 1 : 0, may ? "plus" : "lock", false, may)) { SkillInfo.Learn(A, k.skill); g.Kept(); g.sound.Flat("level_up", 0.6f, 1, 0, Bus.Interface); } n++;
            }
        }
        void Gifts(Ui u)
        {
            u.Text("The infection gives as well as it takes. One is ready at a time: press a stick in, or touch it on your wrist.", 34, 184, 26, Ink.Grey, "body", 0, 1400); for (int i = 0; i < 5; i++)
            {
                AbilityInfo a = AbilityInfo.All[i]; bool has = A.Has(a.ability), on = has && A.ability == i; float y = 226 + i * 102; u.Box(30, y, 1440, 94, on ? Ink.Mix(Ink.Plate, Ink.Toxic, 0.2f) : Ink.Plate, 12); u.Icon(has ? a.icon : "lock", 84, y + 47, 54, has ? Ink.Toxic : Ink.Dim); u.Text(a.name, 134, y + 12, 32, has ? Ink.White : Ink.Dim, "title"); u.Fit(has ? a.line : "Comes to you at the end of " + MissionInfo.Of(a.mission).name + ".", 136, y + 54, 24, 760, Ink.Grey); if (!has) continue;
                u.Text(a.seconds.ToString("0.#") + " s", 960, y + 14, 27, Ink.White, "bold"); u.Text("again after " + (int)a.cooldown + " s", 960, y + 50, 22, Ink.Grey); if (u.Button("g" + i, 1230, y + 12, 220, 70, on ? "READY" : "CHOOSE", 1, on ? "check" : null, on)) { A.ability = (byte)i; g.Kept(); }
            }
        }

        // ---- the archive

        void Archive(Ui u)
        {
            u.Choice("ar", 30, 108, 1440, 62, new[] { "CREATURES", "FILES", "DESIGNS", "YOU" }, ref shelf); switch (shelf) { case 0: Creatures(u); break; case 1: Files(u); break; case 2: Designs(u); break; default: Yours(u); break; }
        }
        void Creatures(Ui u)
        {
            for (int i = 1; i < SoloSave.Beasts; i++) { Beast b = Beast.All[i]; bool seen = A.met[i] > 0 || A.insights[i] != 0, on = sheet + 1 == i; float x = 30 + (i - 1) / 6 * 218, y = 186 + (i - 1) % 6 * 90; if (u.Button("c" + i, x, y, 210, 82, "", 0, null, on)) sheet = i - 1; u.Icon(seen ? b.icon : "lock", x + 30, y + 41, 38, seen ? i >= SoloSave.Kinds ? Ink.Red : Ink.Toxic : Ink.Dim, 0, Up); u.Fit(seen ? b.name : "?", x + 56, y + 14, 24, 146, seen ? Ink.White : Ink.Dim, "bold", 0, Up); u.Text(SoloSave.CountBits(A.insights[i]) + " of 6", x + 57, y + 47, 20, Small(on), "body", 0, 0, Up); }
            int k = Mathx.Clamp(sheet + 1, 1, SoloSave.Beasts - 1); Beast c = Beast.All[k]; u.Box(480, 186, 990, 532, Ink.Plate, 14); bool met = A.met[k] > 0 || A.insights[k] != 0; u.Text(met ? c.name : "NOT SEEN YET", 508, 198, 44, Ink.White, "title"); u.Text("Met " + A.met[k] + "    Got away " + A.escaped[k] + "    Stunned " + A.stunned[k] + ((A.variants & 1 << k) != 0 && k < SoloSave.Kinds ? "    A rare one seen" : ""), 1444, 214, 23, Ink.Grey, "body", 1);
            float py = 262; for (int i = 0; i < 6; i++) { bool known = (A.insights[k] & 1 << i) != 0; Label(u, Beast.InsightName((Insight)i).ToUpperInvariant(), 508, py, known ? Ink.Teal : Ink.Dim); float h = u.Text(known ? c.Text((Insight)i) : Beast.How((Insight)i), 690, py - 2, 24, known ? Ink.White : Ink.Dim, "body", 0, 756, 0, 3); py += Math.Max(62, h + 14); }
        }
        void Files(Ui u)
        {
            string[] parts = { "EXPEDITION: MAINTENANCE", "EXPEDITION: LABORATORY", "EXPEDITION: CONTAINMENT" }; if (u.Button("v<", 30, 186, 70, 62, "", 0, "left", false, volume > 0)) { volume--; reads = -1; } if (u.Button("v>", 570, 186, 70, 62, "", 0, "right", false, volume < 12)) { volume++; reads = -1; } bool open = volume >= 10 || A.Open(volume); u.Fit(volume < 10 ? open ? (volume + 1) + "  " + MissionInfo.Of(volume).name : (volume + 1) + "  - - -" : parts[volume - 10], 335, 200, 28, 440, Ink.White, "bold", 0.5f);
            var l = Finding.In(volume); int most = Math.Min(l.Count, 8); for (int i = 0; i < most; i++) { Finding f = l[i]; bool has = A.Found(f.id); float y = 260 + i * 60; if (u.Button("f" + i, 30, y, 610, 54, "", 0, null, reads == f.id, has)) reads = f.id; u.Icon(!has ? "lock" : KindIcon(f.kind), 62, y + 27, 30, has ? Small(reads == f.id, Ink.Teal) : Ink.Dim, 0, Up); u.Fit(has ? f.title : KindName(f.kind), 92, y + 13, 25, 530, has ? Ink.White : Ink.Dim, "bold", 0, Up); }
            Finding r = Finding.Of(reads); if (r == null || !A.Found(r.id)) { u.Box(670, 186, 800, 532, Ink.Plate, 14); u.Icon("note", 1070, 380, 110, Ink.Dim); u.Text("Whatever you find down there is kept here.", 1070, 470, 28, Ink.Grey, "body", 0.5f); return; } Page_(u, r, 670, 186, 800, 532); if (r.kind == FindKind.Recording && g.files.bank.Has("log_" + r.id) && u.Button("hear", 1250, 640, 200, 62, "LISTEN", 1, "sound")) g.sound.Flat("log_" + r.id, 0.9f, 1, 0, Bus.Effects);
        }
        static string KindIcon(FindKind k) => k switch { FindKind.Recording => "sound", FindKind.Specimen => "samples", FindKind.Design => "gear", FindKind.Person => "person", _ => "note" };
        static string KindName(FindKind k) => k switch { FindKind.Recording => "a recording", FindKind.Specimen => "a specimen", FindKind.Design => "a drawing", FindKind.Person => "somebody's belongings", _ => "a document" };
        /// <summary>A page as it was found.</summary>
        static void Page_(Ui u, Finding f, float x, float y, float w, float h) { u.Box(x, y, w, h, 0xFFD9D2BC, 6); bool hand = f.kind == FindKind.Person; float size = f.text.Length > 330 ? 27 : 31; u.Fit(f.title, x + 40, y + 26, 36, w - 80, 0xFF2A2723, "typed"); if (f.who != "") u.Text(f.who, x + 40, y + 72, 23, 0xFF6A6252, "typed"); u.Text(f.text, x + 40, y + (f.who != "" ? 112 : 92), hand ? size + 5 : size, 0xFF36322C, hand ? "hand" : "typed", 0, w - 80); }
        void Designs(Ui u)
        {
            Label(u, "THE STORE", 34, 184); for (int i = 0; i < 6; i++) { float x = 30 + i * 242; u.Box(x, 212, 232, 74, Ink.Plate, 10); u.Text(Recipe.NameOf((Matter)i), x + 18, 222, 21, Ink.Grey); u.Text(A.materials[i].ToString(), x + 18, 246, 30, A.materials[i] > 0 ? Ink.Cyan : Ink.Dim, "bold"); }
            for (int i = 0; i < Recipe.All.Length; i++) { Recipe r = Recipe.All[i]; bool knows = A.Knows(r.makes); float x = 30 + i % 2 * 726, y = 300 + i / 2 * 106; u.Box(x, y, 714, 98, Ink.Plate, 10); u.Icon(knows ? ItemIcon(r.makes) : "lock", x + 48, y + 49, 52, knows ? Ink.Teal : Ink.Dim); u.Text(knows ? ItemName(r.makes) : "a drawing you have not found", x + 94, y + 12, 28, knows ? Ink.White : Ink.Dim, "bold"); if (knows) { u.Fit(r.line, x + 95, y + 48, 21, 330, Ink.Grey); u.Text(Needs(r), x + 694, y + 34, 22, r.Can(A) ? Ink.Green : Ink.Grey, "bold", 1); } } u.Text("Things are made on the way, on your wrist: touch MAKE.", 764, 650, 25, Ink.Grey, "body", 0, 700);
        }
        static string Needs(Recipe r) { string s = ""; foreach ((Matter what, int n) in r.needs) s += (s == "" ? "" : "  ") + n + " " + Recipe.NameOf(what); return s; }
        void Yours(Ui u)
        {
            (string, string)[] rows = { ("Time down there", Long(A.stats[(int)SoloStat.Time])), ("Way gone on your hands", A.stats[(int)SoloStat.Distance] / 1000f < 1 ? A.stats[(int)SoloStat.Distance] + " m" : (A.stats[(int)SoloStat.Distance] / 1000f).ToString("0.0") + " km"), ("Missions finished", N(SoloStat.Missions)), ("Times caught", N(SoloStat.Caught)), ("Times you got up again", N(SoloStat.Recoveries)), ("Hunts you got away from", N(SoloStat.Escapes)), ("Creatures stunned", N(SoloStat.Stunned)), ("People brought along", N(SoloStat.Rescues)), ("Things made", N(SoloStat.Crafted)), ("Things used", N(SoloStat.Used)), ("Abilities used", N(SoloStat.Abilities)), ("Hidden places", N(SoloStat.Secrets)), ("Depths done", N(SoloStat.Expeditions)), ("Came up with everything", N(SoloStat.Extractions)), ("Arenas held", N(SoloStat.Stands)), ("Waves held", N(SoloStat.Waves)) }; string N(SoloStat s) => A.stats[(int)s].ToString();
            for (int i = 0; i < rows.Length; i++) { float x = 30 + i % 2 * 726, y = 186 + i / 2 * 52; u.Box(x, y, 714, 46, Ink.Plate, 8); u.Text(rows[i].Item1, x + 20, y + 8, 25, Ink.Grey); u.Text(rows[i].Item2, x + 694, y + 7, 27, Ink.White, "bold", 1); }
            for (int i = 0; i < 3; i++) { bool seen = (A.endings & 1 << i) != 0; float x = 30 + i * 484; u.Box(x, 612, 472, 108, seen ? Ink.Mix(Ink.Plate, Ink.Teal, 0.15f) : Ink.Plate, 10); u.Text(seen ? Story.Endings[i].name : "AN ENDING YOU HAVE NOT SEEN", x + 20, 620, 24, seen ? Ink.White : Ink.Dim, "bold"); if (seen) u.Text(Story.Endings[i].line, x + 20, 650, 17, Ink.Grey, "body", 0, 436, 0, 3); }
        }
        static string Long(int s) => s >= 3600 ? s / 3600 + " h " + s % 3600 / 60 + " min" : s / 60 + " min";
    }
}
