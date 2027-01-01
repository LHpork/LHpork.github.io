using System;
using System.Collections.Generic;
using Finding = Outbreak.Simulation.Find;

namespace Outbreak.Simulation
{
    /// <summary>What somebody who plays alone reads on the way: the wrist, the pages that are found, the pause, getting up again, and how it ended.</summary>
    public sealed partial class Screens
    {
        /// <summary>Whether something is open that is decided on in peace. As long as it is, a run stands still.</summary>
        public bool Paused => menu; public void Pause() { if (!menu) { menu = true; menuTab = 0; sure = false; } }
        readonly List<(string text, string icon, float left)> news = new List<(string, string, float)>(); string order = ""; float orderFor; bool making; string made_ = ""; float madeFor; Solo last;
        public void News(string text, string icon) { news.RemoveAll(n => n.text == text); news.Add((text, icon, 4.5f)); if (news.Count > 3) news.RemoveAt(0); }

        /// <summary>A new run has nothing to do with what was said in the one before.</summary>
        void Follow(Solo r) { if (r == last) return; last = r; news.Clear(); order = ""; orderFor = 0; making = sure = false; menu = false; }

        // ---- the wrist

        void Lone(Ui u, Solo r)
        {
            MatchState s = g.State; Actor a = g.Me; if (making) { Making(u, r); return; } if (Speaks(r)) { Speaking(u, r); return; }
            string title = r is Expedition x ? "DEPTH " + x.contract.depth + (x.BonusDone ? " *" : "") : r is Refuge ? "THE REFUGE" : r is LastStand l ? l.Resting ? "WAVE " + (l.Wave + 1) + " IS COMING" : "WAVE " + l.Wave + "  " + Clock(l.Left) : r is Story t ? t.info.name : ""; u.Fit(title, 18, 9, 19, 300, Ink.Teal, "bold"); u.Text(Clock(r.Time), 412, 9, 19, Ink.Grey, "mono", 1);
            float oh = u.Text(r.Order, 18, 34, 25, Ink.White, "bold", 0, 318, 0, 3); if (r.Help != "") u.Text(r.Help, 18, 38 + oh, 17, Ink.Grey, "body", 0, 318, 0, Math.Max(1, (int)((118 - 38 - oh) / 20) + 1)); Vec3? to = Aim(r); if (to != null) Pointer(u, 354, 62, 40, to.Value, Ink.Teal); if (r.Progress >= 0) u.Bar(344, 92, 72, 8, r.Progress, Ink.Teal);
            void Row(float y, string icon, float v, uint c, bool warn) { u.Icon(icon, 32, y + 9, 24, warn && time % 0.6f < 0.3f ? Ink.White : c); u.Bar(52, y + 3, 218, 13, v, c); } Row(140, "heart", a.health / 100, a.health < 40 ? Ink.Red : Ink.Green, a.health < 40); Row(163, "bio", a.infection, Ink.Toxic, a.infection > 0.6f); Row(186, "sound", a.noise, a.noise > 0.6f ? Ink.Amber : Ink.Cyan, false);
            // what somebody who has learned to look is told
            float y0 = 142; Actor near = r.Behind(); if (near != null) { u.Icon("up", 296, y0 + 8, 26, time % 0.5f < 0.25f ? Ink.Red : Ink.Amber, Bearing(near.pose.head)); u.Text("behind you", 314, y0 - 3, 17, Ink.Red, "bold"); y0 += 24; } if (r.save.Rank(Skill.Sense) > 0) { int n = r.Supplies(); u.Icon("cell", 296, y0 + 8, 20, n > 0 ? Ink.Amber : Ink.Dim); u.Text(n + " near", 314, y0 - 3, 17, n > 0 ? Ink.White : Ink.Dim); y0 += 24; } int held = a.Item(g.body.Main) >= 0 && Weapon.Is(s.items[a.Item(g.body.Main)].kind) ? a.Item(g.body.Main) : a.Item(1 - g.body.Main); string load = held >= 0 && Weapon.Is(s.items[held].kind) ? ItemState(a, s.items[held]) : ""; if (load != "") { u.Icon(ItemIcon(s.items[held].kind), 296, y0 + 8, 20, Ink.Cyan); u.Text(load, 314, y0 - 3, 17, Ink.White, "bold"); y0 += 24; } if (r.save.Rank(Skill.Cartographer) > 0) { float d = r.HiddenNear(); if (d < 12) { u.Icon("star", 296, y0 + 8, 20, Ink.Amber); u.Text(d < 5 ? "right here" : "not on the plan", 314, y0 - 3, 16, Ink.Amber); } }
            SoloSave k = r.save; bool has = k.Has(r.Chosen); AbilityInfo i = AbilityInfo.Of(r.Chosen); bool ready = has && r.AbilityCool <= 0; if (u.Button("ab", 12, 214, 92, 94, "", 0, null, r.AbilityLeft > 0, has)) { if (ready) g.body.Unleash(g.body.Main); } if (has) { u.Ring(58, 252, 32, 25, r.AbilityLeft > 0 ? r.AbilityLeft / i.seconds : ready ? 1 : 1 - r.AbilityCool / i.cooldown, r.AbilityLeft > 0 ? Ink.White : ready ? Ink.Toxic : Ink.Dim, Up); u.Icon(i.icon, 58, 252, 30, ready || r.AbilityLeft > 0 ? Ink.White : Ink.Dim, 0, Up); u.Fit(ready ? "READY" : r.AbilityLeft > 0 ? "NOW" : (int)Math.Ceiling(r.AbilityCool) + " s", 58, 286, 16, 84, ready ? Ink.Toxic : Ink.Grey, "bold", 0.5f, Up); } else u.Icon("lock", 58, 260, 34, Ink.Dim, 0, Up);
            int slots = r.Pockets; float w = 216f / Math.Max(4, slots); for (int p = 0; p < slots; p++) { bool full = p < r.belt.Count; float px = 112 + p * w; if (u.Button("b" + p, px, 214, w - 5, 94, "", 0, null, full && r.belt[p].kind == r.Brings, full)) { if (r.Draw(g.body.Main, p)) g.body.Shake(g.body.Main, 0.6f, 0.05f); else if (r.Draw(1 - g.body.Main, p)) g.body.Shake(1 - g.body.Main, 0.6f, 0.05f); } if (full && p < r.belt.Count) { u.Icon(ItemIcon(r.belt[p].kind), px + (w - 5) / 2, 254, Math.Min(38, w - 12), Ink.Cyan, 0, Up); if (r.belt[p].charge > 1) u.Text(r.belt[p].charge.ToString(), px + w - 12, 284, 17, Ink.White, "bold", 1, 0, Up); } }
            if (u.Button("mk", 332, 214, 86, 94, "")) { making = true; made_ = ""; } u.Icon("gear", 375, 250, 38, Ink.Teal, 0, Up); u.Text("MAKE", 375, 282, 17, Ink.White, "bold", 0.5f, 0, Up);
        }
        /// <summary>Where it goes on: what the story points at, or the nearest machine that it needs.</summary>
        Vec3? Aim(Solo r) { if (r.Mark != null) return r.Mark; float near = 1e9f; Vec3? best = null; LevelDef l = g.place.level; for (int i = 0; i < l.devices.Count; i++) { if (!r.Calls(i) || g.State.devices[i].Has(DeviceFlags.Done) || g.State.devices[i].holds != ItemKind.None) continue; float d = Vec3.SqrDistance(l.devices[i].position, g.body.pose.head); if (d < near) { near = d; best = l.devices[i].position; } } return best; }
        void Making(Ui u, Solo r)
        {
            SoloSave k = r.save; u.Text("MAKE", 18, 8, 26, Ink.White, "title"); if (u.Button("mb", 334, 8, 84, 38, "BACK", 0)) making = false; for (int i = 0; i < 6; i++) { u.Text(k.materials[i].ToString(), 24 + i * 66, 48, 22, k.materials[i] > 0 ? Ink.Cyan : Ink.Dim, "bold"); u.Fit(Recipe.NameOf((Matter)i), 24 + i * 66, 74, 11, 60, Ink.Grey); }
            int n = 0; for (int i = 0; i < Recipe.All.Length; i++) { Recipe q = Recipe.All[i]; if (!k.Knows(q.makes)) continue; float x = 12 + n % 2 * 206, y = 94 + n / 2 * 50; bool can = q.Can(k); if (u.Button("q" + i, x, y, 200, 45, "", can ? 1 : 0, null, false, can)) { made_ = r.Make(q); if (made_ == "") { made_ = ItemName(q.makes) + ": on your belt"; g.sound.Flat("socket_in", 0.7f, 1.1f, 0, Bus.Interface); } madeFor = 3; } u.Icon(ItemIcon(q.makes), x + 24, y + 22, 28, can ? Ink.White : Ink.Dim, 0, Up); u.Fit(ItemName(q.makes), x + 44, y + 5, 16, 150, can ? Ink.White : Ink.Dim, "bold", 0, Up); u.Fit(Needs(q), x + 44, y + 25, 12, 150, can ? Ink.Grey : Ink.Dim, "body", 0, Up); n++; }
            if (n == 0) u.Text("You know how to make nothing yet. Look for drawings.", 24, 120, 22, Ink.Grey, "body", 0, 380); if (made_ != "" && madeFor > 0) { madeFor -= 0.1f; u.Fit(made_, 215, 295, 17, 390, Ink.Amber, "bold", 0.5f); }
        }

        // ---- the glass in front

        void Risen(Ui u, Solo r, Actor a)
        {
            u.Edge(0, 0, u.width, u.height, Ink.Red, 30, 5); u.Ring(580, 236, 130, 106, a.timer / 22, Ink.Red); u.Ring(580, 236, 96, 82, a.rescue, Ink.Toxic); u.Text(((int)Math.Ceiling(a.timer)).ToString(), 580, 172, 96, Ink.White, "title", 0.5f); u.Text(a.rescue > 0.02f ? "UP" : "HOLD BOTH GRIPS", 580, 396, 70, Ink.White, "title", 0.5f); u.Text(a.rescue > 0.02f ? "Do not let go." : "Something in you does not want to stay down.", 580, 490, 36, Ink.Grey, "body", 0.5f); u.Text(r.Recoveries == 0 ? "This is the last time." : r.Recoveries == 1 ? "Once more after this one." : r.Recoveries + " more after this one.", 580, 590, 30, r.Recoveries == 0 ? Ink.Amber : Ink.Dim, "body", 0.5f);
        }
        void Gone(Ui u, Solo r)
        {
            bool won = r.Result == Outcome.Won; u.Edge(0, 0, u.width, u.height, won ? Ink.Teal : Ink.Red, 30, 4); u.Icon(won ? "exit" : "skull", 580, 190, 170, won ? Ink.Teal : Ink.Red); u.Text(won ? "THROUGH" : "IT HAS YOU", 580, 310, 90, Ink.White, "title", 0.5f); if (r.Reason != "") u.Text(r.Reason, 130, 440, 38, Ink.Grey, "body", 0.5f, 900);
        }
        void Reads(Ui u, Solo r)
        {
            Finding f = r.Reading; Page_(u, f, 60, 40, 1040, 580); u.Icon(KindIcon(f.kind), 1050, 88, 46, 0xFF6A6252); u.Bar(60, 660, 780, 10, r.ReadFor / (f.kind == FindKind.Recording ? 6 : 16), Ink.Teal); if (u.Button("put", 870, 634, 230, 66, "PUT AWAY", 0, "cross")) r.ReadFor = 0; u.Text("It is kept in the archive.", 60, 682, 22, Ink.Grey);
        }

        // ---- how it ended

        void Ended(Ui u, Solo r)
        {
            bool busy = g.Coming; switch (r) { case Story t: Told(u, t); break; case Expedition x: Climbed(u, x); break; case LastStand l: Stood(u, l); break; }
            if (busy) { u.Box(300, 280, 560, 160, Ink.Back, 20, -0.01f); u.Edge(300, 280, 560, 160, Ink.Teal, 20, 3, -0.01f); u.Ring(380, 360, 46, 34, g.Arrived, Ink.Teal, -0.012f); u.Text(g.Waiting, 446, 340, 28, Ink.White, "bold", 0, 400, -0.012f); }
        }
        void Told(Ui u, Story t)
        {
            bool won = t.Result == Outcome.Won; uint tone = won ? Ink.Teal : Ink.Red; u.Edge(0, 0, u.width, u.height, tone, 30, 4); if (!won)
            {
                u.Icon(t.Result == Outcome.Left ? "exit" : "skull", 100, 100, 110, tone); u.Text(t.info.name, 180, 40, 34, Ink.Teal, "bold"); u.Text(t.Result == Outcome.Left ? "YOU WENT BACK UP" : "IT HAS YOU", 180, 76, 72, Ink.White, "title"); u.Text(t.Reason, 182, 170, 32, Ink.Grey, "body", 0, 900); Checkpoint c = A.going; bool can = c != null && c.mission == t.info.index; u.Text(can ? "The last saved place is " + Clock(c.time) + " in. What you have found and learned stays yours." : "What you have found and learned stays yours.", 60, 280, 30, Ink.White, "body", 0, 1040); Advice(u, t, 60, 350);
                if (u.Button("t1", 60, 470, 510, 110, can ? "FROM THE LAST SAVED PLACE" : "TRY AGAIN", 1, "run", false, !g.Coming)) g.Again(!can); if (can && u.Button("t2", 590, 470, 510, 110, "FROM THE START", 0, "left", false, !g.Coming)) g.Again(true); if (u.Button("t3", 60, 596, 1040, 80, "BACK TO THE HOLDING AREA", 0, "exit")) g.Ascend(); return;
            }
            float f = pageFor; if (t.Ending >= 0) { u.Text(Story.Endings[t.Ending].name, 580, 30, 90, Ink.White, "title", 0.5f); u.Text(Story.Endings[t.Ending].line, 120, 150, 32, Ink.Grey, "body", 0.5f, 920); u.Text("There are two other ways it could have ended.", 580, 284, 25, Ink.Dim, "body", 0.5f); } else { u.Text("MISSION " + (t.info.index + 1), 40, 24, 28, Ink.Teal, "bold"); u.Fit(t.info.name, 40, 54, 76, 760, Ink.White, "title"); }
            float gy = t.Ending >= 0 ? 320 : 156; int gr = t.Grade; if (f > 0.6f) { u.Ring(1000, gy + 74, 84, 72, Mathx.Clamp01((f - 0.6f) * 2), gr >= 5 ? Ink.Amber : tone); u.Text(MissionInfo.Grade(gr), 1000, gy + 18, 100, gr >= 5 ? Ink.Amber : Ink.White, "title", 0.5f); }
            void Fact(int i, string a, string b, bool good) { float x = 44 + i % 2 * 430, y = gy + i / 2 * 44; u.Text(a, x, y, 26, Ink.Grey); u.Text(b, x + 400, y - 1, 28, good ? Ink.Green : Ink.White, "bold", 1); } Fact(0, "Time", Clock(t.Time), t.Time <= t.info.par); Fact(1, "Caught", t.Caught.ToString(), t.Caught == 0); Fact(2, "Found", t.FoundHere + " / " + t.FindsHere, t.FoundHere == t.FindsHere); Fact(3, "Hunted", t.Noticed.ToString(), t.Noticed == 0);
            for (int i = 0; i < 5; i++) { bool met = (t.MetChallenges & 1 << i) != 0, neu = (t.NewChallenges & 1 << i) != 0; float x = 44 + i % 3 * 300, y = gy + 104 + i / 3 * 38; if (f < 1 + i * 0.15f) break; u.Icon(met ? "star" : "dot", x + 12, y + 14, met ? 28 : 14, met ? Ink.Amber : Ink.Dim); u.Text(MissionInfo.Challenges[i], x + 34, y + 1, 23, neu ? Ink.Amber : met ? Ink.White : Ink.Dim, "bold"); }
            float by = gy + 196; u.Text("+" + t.Gained + " XP", 44, by, 44, Ink.Cyan, "title"); Rank(u, 300, by + 8, 480); if (t.Awarded != null) { AbilityInfo a = AbilityInfo.Of(t.Awarded.Value); u.Box(40, by + 60, 1080, 86, Ink.Mix(Ink.Plate, Ink.Toxic, 0.2f), 12); u.Icon(a.icon, 90, by + 103, 58, Ink.Toxic); u.Text("SOMETHING IN YOU HAS CHANGED: " + a.name, 136, by + 68, 28, Ink.White, "bold"); u.Fit(a.line + " Press a stick in.", 137, by + 106, 24, 960, Ink.Grey); }
            const float B = 612; int next = t.info.index + 1; if (next < SoloSave.Missions) { if (u.Button("n1", 40, B, 470, 84, "NEXT: " + MissionInfo.Of(next).name, 1, "run", false, !g.Coming)) g.Go(next, (Difficulty)A.difficulty, t.plan.plus, true); } else if (u.Button("n1", 40, B, 470, 84, "NEW GAME PLUS", 1, "run", false, !g.Coming)) g.Go(0, (Difficulty)A.difficulty, true, true);
            if (u.Button("n2", 524, B, 270, 84, "ONCE MORE", 0, "left", false, !g.Coming)) g.Again(true); if (u.Button("n3", 808, B, 312, 84, "HOLDING AREA", 0, "exit")) g.Ascend();
        }
        void Rank(Ui u, float x, float y, float w) { (int level, int into, int need) = SoloSave.LevelOf(A.xp); u.Text("LEVEL " + level, x, y, 27, Ink.Teal, "bold"); u.Bar(x + 130, y + 9, w - 130, 14, into / (float)need, Ink.Teal); if (A.Points > 0) u.Text(A.Points + (A.Points == 1 ? " point" : " points") + " to spend in the holding area", x + w + 20, y + 2, 22, Ink.Amber); }
        /// <summary>One thing that would have helped, from what is known about whatever it was.</summary>
        void Advice(Ui u, Solo r, float x, float y)
        {
            Creature c = Creature.None; float best = 1e9f; foreach (HunterBrain h in r.Hunters) { float d = Vec3.Distance(h.Body.pose.head, r.me.pose.head); if (d < best) { best = d; c = h.Body.creature; } } if (c == Creature.None) return; Beast b = Beast.Of(c); bool knows = (A.insights[(int)c] & 1 << (int)Insight.Weakness) != 0; u.Icon(b.icon, x + 34, y + 38, 60, Ink.Toxic); u.Text(b.name, x + 82, y + 2, 28, Ink.White, "bold"); u.Text(knows ? b.Text(Insight.Weakness) : b.Text(Insight.Behaviour), x + 83, y + 38, 24, Ink.Grey, "body", 0, 930, 0, 2);
        }
        void Climbed(Ui u, Expedition x)
        {
            bool won = x.Result == Outcome.Won; u.Edge(0, 0, u.width, u.height, won ? Ink.Teal : Ink.Red, 30, 4); if (won && A.contract != null) { u.Text("DEPTH " + x.contract.depth + " DONE", 40, 20, 56, Ink.White, "title"); u.Text("+" + x.Gained + " XP carried" + (x.BonusDone ? ", with " + Contract.Name(x.contract.Extra) : ""), 1120, 40, 28, Ink.Amber, "bold", 1); Camp(u, A.contract, 40, 104, 1080); return; }
            u.Icon(x.Result == Outcome.Left ? "exit" : "skull", 110, 110, 120, Ink.Red); u.Text(x.Result == Outcome.Left ? "YOU GAVE IT UP" : won ? "BACK UP" : "IT HAS YOU", 196, 40, 80, Ink.White, "title"); u.Text(x.Reason, 200, 146, 32, Ink.Grey, "body", 0, 900); u.Text("You came as far as depth " + x.contract.depth + (x.contract.finished > 0 ? ". Half of what you carried was brought up after you." : "."), 60, 260, 32, Ink.White, "body", 0, 1040); Advice(u, x, 60, 350); Rank(u, 60, 440, 480);
            if (u.Button("t1", 60, 500, 1040, 90, "GO DOWN AGAIN, THE SAME WAY", 1, "run", false, !g.Coming)) g.Go(new Contract { route = x.contract.route, modifiers = x.contract.modifiers, difficulty = x.contract.difficulty, seed = (uint)Protocol.NewToken() | 1 }); if (u.Button("t3", 60, 606, 1040, 80, "BACK TO THE HOLDING AREA", 0, "exit")) g.Ascend();
        }
        void Stood(Ui u, LastStand l)
        {
            u.Edge(0, 0, u.width, u.height, Ink.Amber, 30, 4); u.Text(l.arena.name, 40, 22, 30, Ink.Teal, "bold"); u.Text(l.Held == 1 ? "1 WAVE" : l.Held + " WAVES", 40, 54, 110, Ink.White, "title"); if (l.Place >= 0) { u.Icon("star", 700, 112, 60, Ink.Amber); u.Text(l.Place == 0 ? "THE BEST ON THIS HEADSET" : "NUMBER " + (l.Place + 1) + " ON THIS HEADSET", 744, 94, 28, Ink.Amber, "bold"); }
            (string, string)[] facts = { ("Driven off", l.Beaten.ToString()), ("Time", Clock(l.Time)), ("Longest unhurt", Clock(l.Unhurt)), ("Driven off for each thing used", l.Thrift.ToString("0.0")), ("Fastest", l.Fastest.ToString("0.0") + " m/s"), ("Got away from a hunt", l.Noticed.ToString()) }; for (int i = 0; i < 6; i++) { float x = 40 + i % 2 * 546, y = 210 + i / 2 * 66; u.Box(x, y, 534, 58, Ink.Plate, 8); u.Text(facts[i].Item1, x + 20, y + 14, 26, Ink.Grey); u.Text(facts[i].Item2, x + 514, y + 12, 30, Ink.White, "bold", 1); }
            u.Text("+" + l.Gained + " XP", 44, 424, 44, Ink.Cyan, "title"); Rank(u, 300, 432, 480); if (u.Button("t1", 40, 500, 1080, 90, "ONCE MORE", 1, "run", false, !g.Coming)) g.Again(true); if (u.Button("t3", 40, 606, 1080, 80, "BACK TO THE HOLDING AREA", 0, "exit")) g.Ascend();
        }

        // ---- the pause

        void Rest(Ui u, Solo r)
        {
            u.Edge(0, 0, u.width, u.height, Ink.Teal, 30, 3); int was = menuTab; u.Choice("mt", 24, 20, 900, 66, new[] { "PAUSED", "SETTINGS", g.desk != null ? "KEYS" : "HANDS", "SPELLS" }, ref menuTab); if (was != menuTab) sure = false; if (u.Button("mx", 1050, 20, 86, 66, "", 0, "cross")) menu = false; if (menuTab == 1) { SettingsBody(u, 24, 104, u.width - 48, u.height - 124); return; } if (menuTab == 2) { Hands(u); return; } if (menuTab == 3) { Book_(u); return; }
            const float X = 60, W = 1040; u.Text(r.Order, X, 108, 32, Ink.White, "bold", 0, W, 0, 2); if (r.Help != "") u.Text(r.Help, X, 184, 25, Ink.Grey, "body", 0, W, 0, 2); if (sure) { u.Text(r is Story ? A.going != null ? "You can go on from the last saved place at any time." : "Nothing has been saved in this mission yet. It starts from the beginning." : r is Expedition e && e.contract.finished > 0 ? "Half of what you carry is lost." : r is Refuge ? "They will still be here when you come back." : "This run ends here.", 80, 330, 32, Ink.White, "body", 0.5f, 1000); if (u.Button("m3", X, 420, 512, 100, "LEAVE", 2, "exit")) { sure = menu = false; g.Ascend(); } if (u.Button("m4", X + 528, 420, 512, 100, "STAY")) sure = false; return; }
            if (u.Button("m0", X, 250, W, 100, "BACK INTO IT", 1, "run", false, true, 44)) menu = false; float y = 366; if (r is Story t) { bool can = t.CanSave; if (u.Button("sv", X, y, 512, 90, can ? "SAVE HERE" : "NOT SAFE HERE", 0, can ? "check" : "warn", false, can)) { if (t.SaveHere()) g.Kept(0); } bool back = A.going != null && A.going.mission == t.info.index; if (u.Button("bk", X + 528, y, 512, 90, "BACK TO THE LAST SAVED PLACE", 0, "left", false, back && !g.Coming)) { menu = false; g.Again(false); } y += 106; }
            else { if (u.Button("rs", X, y, W, 90, "START AGAIN", 0, "left", false, !(r is Expedition || r is Refuge) && !g.Coming)) { menu = false; g.Again(true); } y += 106; } if (u.Button("m2", X, y, W, 90, "LEAVE", 2, "exit")) sure = true; u.Text(r is Refuge ? "They will still be here." : r is Story ? "Saving keeps the last checkpoint with everything you have on you now." : r is Expedition ? "A depth is saved when it is done." : "", 580, y + 112, 25, Ink.Grey, "body", 0.5f); if (g.SaveFailed) u.Text("The last save could not be written. Is the headset full?", 580, y + 146, 25, Ink.Red, "bold", 0.5f);
        }
        void Hands(Ui u)
        {
            if (g.desk != null) { KeyList(u, 60, 112, 1040, 74, 24); return; }
            (string, string, string)[] l = { ("run", "MOVE", "Push the ground away with your hands. Both arms. Pull yourself up on edges, throw yourself from walls."), ("hand", "TAKE", "Grip takes and holds. Trigger uses what you hold. Wheels, levers and drawers go the way you move them."), ("shirt", "BELT", "Let go of something at your chest and it hangs on your belt. Grip there with an empty hand to take it back, or touch it on your wrist."), ("clock", "WRIST", "Look at your other wrist: what to do, where it is, how you are, what you can make."), ("bio", "ABILITY", "Press either stick in. It goes where that hand points. You get the first one after FIRST CONTACT."), ("sound", "QUIET", "Slow hands make no noise. So does crawling. Everything that you throw is heard where it lands."), ("eye", "UNSEEN", "Behind things, under things, in lockers and ducts you are not seen. If it has lost you, stay down until it goes.") }; for (int i = 0; i < l.Length; i++) { float y = 108 + i * 84; u.Icon(l[i].Item1, 70, y + 36, 50, Ink.Teal); u.Text(l[i].Item2, 116, y + 16, 28, Ink.White, "bold"); u.Text(l[i].Item3, 290, y + 6, 24, Ink.Grey, "body", 0, 830); }
        }

        // ---- the machines in the walls

        /// <summary>A screen that the story wants a hand on. In the story nothing else is on them.</summary>
        void Palm(Ui u, string name)
        {
            Solo r = g.Run; if (r == null || Dead(u, name)) return; float w = u.width, h = u.height; DeviceDef d = g.place.level.Device(name); bool done = g.State.devices[d.id].Has(DeviceFlags.Done), asked = r.Calls(d.id); u.Fit(d.label ?? "SITE 09", w / 2, h * 0.06f, h * 0.12f, w * 0.9f, done ? Ink.Green : Ink.Teal, "title", 0.5f); if (r is Story t && name == "synth_screen" && done) { Recipe_(u, t, w, h); return; } if (done) { u.Icon("check", w / 2, h * 0.55f, h * 0.34f, Ink.Green); return; }
            if (!asked) { u.Text(time % 2 < 1 ? "STAND BY_" : "STAND BY", w / 2, h * 0.48f, h * 0.08f, Ink.Dim, "mono", 0.5f); return; } float p = r.Touched(name); u.Ring(w / 2, h * 0.55f, h * 0.27f, h * 0.23f, 1, Ink.Line); u.Ring(w / 2, h * 0.55f, h * 0.27f, h * 0.23f, p, Ink.Teal); u.Icon("hand", w / 2, h * 0.55f, h * (0.26f + 0.02f * Mathx.Sin(time * 4)), p > 0 ? Ink.White : Ink.Cyan); u.Text(p > 0 ? "KEEP IT THERE" : "LAY A HAND HERE", w / 2, h * 0.86f, h * 0.07f, Ink.White, "bold", 0.5f);
        }
        void Recipe_(Ui u, Story t, float w, float h) { for (int p = 0; p < 3; p++) { ItemKind k = t.Asked(g.place.level.Device("synth_" + (p + 1)).id); uint c = k == ItemKind.ChemRed ? Ink.Red : k == ItemKind.ChemGreen ? Ink.Green : 0xFF5AA0FF; float x = w * (0.2f + p * 0.3f), r = h * 0.17f; u.Ring(x, h * 0.5f, r, 0, 1, c); u.Text(k == ItemKind.ChemRed ? "R" : k == ItemKind.ChemGreen ? "G" : "B", x, h * 0.5f - r * 0.62f, r * 1.1f, Ink.Black, "title", 0.5f); u.Text((p + 1).ToString(), x, h * 0.72f, h * 0.1f, Ink.White, "bold", 0.5f); } }
        void Board_(Ui u) { Solo r = g.Run; u.Box(0, 0, u.width, u.height, 0xFF060A0C, 12); float w = u.width, h = u.height; u.Fit(r is Expedition ? "EXPEDITION" : r is LastStand ? "LAST SURVIVOR" : "QUARANTINE SITE 09", w * 0.05f, h * 0.05f, h * 0.12f, w * 0.52f, Ink.Teal, "title"); if (r is LastStand l) { u.Text("WAVE " + Math.Max(1, l.Wave), w / 2, h * 0.32f, h * 0.24f, Ink.White, "title", 0.5f); u.Text(l.Resting ? "Next: " + LastStand.NameOf(LastStand.Kind(l.Wave + 1)) : LastStand.NameOf(l.How), w / 2, h * 0.66f, h * 0.09f, Ink.Amber, "bold", 0.5f); return; } u.Text("DAY 7,304", w * 0.95f, h * 0.06f, h * 0.11f, Ink.White, "mono", 1); u.Text("REMAIN WHERE YOU ARE.\nSOMEBODY WILL COME.", w / 2, h * 0.42f, h * 0.11f, Ink.Grey, "mono", 0.5f); }

        // ---- the words

        /// <summary>What is new for somebody who plays alone: the next order, what was found, and what just happened. Longest first, newest last.</summary>
        void Alone(Solo r, float dt, Action<string, uint, float, string, string> line)
        {
            if (r.Order != order) { order = r.Order; orderFor = order == "" ? 0 : 7; } orderFor -= dt; if (orderFor > 0 && g.desk == null && r.Result == Outcome.None) line(order, Ink.White, 34, "bold", "flag"); for (int i = 0; i < news.Count; i++) { (string text, string icon, float left) = news[i]; line(text, Ink.Fade(Ink.Amber, Mathx.Clamp01(left * 2)), 28, "body", icon); news[i] = (text, icon, left - dt); } news.RemoveAll(n => n.left <= 0);
        }
    }
}
