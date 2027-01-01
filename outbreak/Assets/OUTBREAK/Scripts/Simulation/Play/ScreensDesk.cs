using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>What only somebody at a desk sees: a dot in the middle, what the keys would do just now, and what one carries, along the edges of the picture.</summary>
    public sealed partial class Screens
    {
        /// <summary>Something is open that is decided on with the mouse.</summary>
        public bool Decides => front.shown && front.touchable && page != Page.Read && page != Page.Invite && !(page == Page.Out && g.Run == null) && page != Page.None;

        /// <summary>At a desk the eye itself points: what is in the middle of the picture, or under the mouse, is what a click is for.</summary>
        void Pointed(PlayerBody body, in RigInput rig)
        {
            int m = body.Main; Vec3 eye = body.pose.head, way = g.desk.Look; Panel best = null; float near = 99; bool cursor = g.desk.Cursor; foreach (Panel p in panels)
            {
                p.Point(1 - m, eye, eye, way * -1, false); bool may = p.shown && p.touchable && Vec3.SqrDistance(p.at, eye) < 60 && !(p == front && (page == Page.Read || page == Page.Out && g.Run == null)) && (p == wrist ? g.desk.band : !g.desk.band) && (!cursor || p == wrist || p == front); if (!may) { p.Point(m, eye, eye, way * -1, false); p.Lose(m); continue; } float d = p.Point(m, eye + way * 0.02f, eye, way, rig.Trigger(m)); if (d < near) { near = d; best = p; }
            }
            foreach (Panel p in panels) if (p != best) p.Lose(m); holds[m] = best != null; holds[1 - m] = false; beams[0].on = beams[1].on = false;
        }

        /// <summary>The band is held up with a key, large enough to read, instead of being looked for on the arm.</summary>
        void Held(in Pose me)
        {
            wrist.shown = g.desk.band && !g.body.Spectating; if (!wrist.shown) { wrist.ui.unit = 0.00036f; return; } wrist.bright = 1; wrist.ui.unit = 0.00115f; Vec3 f = me.headRot.Forward; wrist.Face(me.head + f * 0.62f, f * -1, me.headRot.Up);
        }

        /// <summary>What is open lies in the middle of the picture and large, and what is said below it, instead of standing in the room.</summary>
        void Straight(in Pose me)
        {
            Vec3 f = me.headRot.Forward, up = me.headRot.Up; float half = (float)Math.Tan(S.field * 0.5f * Mathx.Deg); if (Decides || page == Page.Read) { float tall = front.height * front.ui.unit, wide = front.width * front.ui.unit; front.over = true; front.Face(me.head + f * Math.Max(tall / (half * 1.5f), wide / (half * 1.8f * g.desk.aspect)), f * -1, up); }
            if (page == Page.Way) front.shown = false;      // the order stands in the corner already
            words.shown &= !Decides; float far = words.height * words.ui.unit / (half * 0.4f); bool wand = g.Me != null && g.Me.wand > 0 && Wiz.Can; words.Face(me.head + f * far - up * (far * half * (wand ? 0.36f : 0.58f)), f * -1, up);
        }

        /// <summary>The plate lies exactly over the picture, 1080 units from top to bottom.</summary>
        void Before(in Pose me)
        {
            const float Far = 0.5f; float tall = 2 * (float)Math.Tan(S.field * 0.5f * Mathx.Deg) * Far; plate.height = 1080; plate.width = 1080 * Mathx.Clamp(g.desk.aspect, 0.8f, 3.6f); plate.ui.unit = tall / 1080; Vec3 f = me.headRot.Forward; plate.Face(me.head + f * Far, f * -1, me.headRot.Up);
        }

        /// <summary>A key as it looks on the keyboard, and what it does. Gives back how wide that is.</summary>
        static float Key(Ui u, float x, float y, string key, string what, uint c = Ink.White, float size = 26, bool draw = true)
        {
            float kw = Math.Max(size * 1.5f, u.Measure("bold", size * 0.86f, key) + size * 0.8f), w = kw + (what == "" ? 0 : size * 0.42f + u.Measure("bold", size, what)); if (!draw) return w; u.Box(x, y, kw, size * 1.5f, Ink.Fade(Ink.Back, 0.9f), 7); u.Edge(x, y, kw, size * 1.5f, Ink.Fade(c, 0.85f), 7, 2); u.Text(key, x + kw / 2, y + size * 0.22f, size * 0.86f, c, "bold", 0.5f); if (what != "") Shade(u, what, x + kw + size * 0.42f, y + size * 0.14f, size, c); return w;
        }
        /// <summary>Letters that can be read on anything.</summary>
        static void Shade(Ui u, string s, float x, float y, float size, uint c, string font = "bold", float align = 0) { float w = u.Measure(font, size, s); u.Box(x - w * align - 8, y - 2, w + 16, size * 1.3f, 0x8C05080A, 6); u.Text(s, x, y, size, c, font, align); }

        void Desk_(Ui u)
        {
            DeskPlayer d = g.desk; if (d == null) return; float W = u.width, H = u.height, X = W / 2, Y = H / 2; MatchState s = g.State; Actor a = g.Me; Solo r = g.Run; bool plays = g.InMatch && a != null && a.Up && s.phase != MatchPhase.Results && s.phase != MatchPhase.Lobby && !g.body.still;
            if (d.help) { Keys_(u, W, H); return; } if (g.loading || g.Dark > 0.9f) return;
            if (!d.Cursor)
            {
                bool reads = page == Page.Read;      // nothing lies on a paper that is being read
                // the middle: a dot, a ring when there is something to do, and how far that is
                bool on = d.aimed.Any && d.aimed.able, screen = holds[g.body.Main]; if (!reads) u.Ring(X, Y, on || screen ? 6 : 4, 0, 1, on || screen ? Ink.Cyan : Ink.Fade(Ink.White, 0.75f)); if (on && !reads) u.Ring(X, Y, 18, 15, 1, Ink.Fade(Ink.Cyan, 0.8f)); if (d.Progress >= 0) { u.Ring(X, Y, 40, 32, 1, 0x7005080A); u.Ring(X, Y, 40, 32, d.Progress, Ink.Teal); }
                float y = reads ? H * 0.9f : Y + 58; void Line(string key, string what, uint c) { float w = Key(u, 0, 0, key, what, c, 28, false); Key(u, X - w / 2, y, key, what, c, 28); y += 52; }
                if (reads) Line("E", "PUT AWAY", Ink.White); else if (page == Page.Down && r != null) Line("E", "HOLD TO GET UP", Ink.White); else if (g.body.Spectating) { Line("CLICK", "NEXT PLACE TO WATCH FROM", Ink.White); }
                else if (d.Climbing) { u.Text("", 0, 0, 20, 0); float w1 = Key(u, 0, 0, "W", "ON", Ink.White, 24, false), w2 = Key(u, 0, 0, "SPACE", "JUMP OFF", Ink.White, 24, false), w3 = Key(u, 0, 0, "C", "LET GO", Ink.White, 24, false), x = X - (w1 + w2 + w3 + 56) / 2; Key(u, x, y, "W", "ON", Ink.White, 24); Key(u, x + w1 + 28, y, "SPACE", "JUMP OFF", Ink.White, 24); Key(u, x + w1 + w2 + 56, y, "C", "LET GO", Ink.White, 24); y += 48; }
                else if (screen) { if (S.showHints) Line("CLICK", "PRESS", Ink.White); }
                else if (S.showHints || d.aimed.Any) { if (d.aimed.Any) { if (d.aimed.able) { Line("E", d.aimed.verb, Ink.White); y -= 8; Shade(u, d.aimed.name, X, y, 22, Ink.Cyan, "bold", 0.5f); y += 40; } else { Shade(u, d.aimed.name + ": " + d.aimed.verb, X, y, 26, Ink.Amber, "bold", 0.5f); y += 44; } } if (d.Climbs && S.showHints) Line("SPACE", "CLIMB", Ink.White); }
            }
            if (!plays || d.Cursor && !d.band) { if (!g.InMatch && !d.Cursor && S.showHints && d.since < 40) { Shade(u, "Look at a screen and click. W A S D to walk, H for all keys.", X, H - 70, 26, Ink.White, "body", 0.5f); } return; }
            if (S.showHints && !d.band) { if (r != null) Way(u, r, W, H); } if (a.Survivor || a.item0 >= 0 || a.item1 >= 0) Carried(u, d, s, a, r, W, H); else if (!g.Seeks) Claws(u, a, W, H); if (g.Seeks && !d.band) Dials(u, a, W, H); if (!d.band) { State_(u, a, r, H); Bar_(u, a, W, H); }
        }

        /// <summary>What to do, and where: a mark on the place itself, or at the edge of the picture on the side where it is.</summary>
        void Way(Ui u, Solo r, float W, float H)
        {
            if (r.Order != "" && page == Page.None) { float h = u.Text(r.Order, 40, 40, 28, 0, "bold", 0, 560, 0, 3, false); u.Box(26, 32, Math.Min(588, u.Measure("bold", 28, Worded(r.Order)) + 28), h + 16, 0x7005080A, 10); u.Text(r.Order, 40, 40, 28, Ink.White, "bold", 0, 560, 0, 3); if (r.Progress >= 0) u.Bar(40, h + 56, 300, 8, r.Progress, Ink.Teal); }
            Vec3? to = Aim(r); if (to == null) return; Pose p = g.body.pose; Vec3 q = p.headRot.Inverse * (to.Value - p.head); float far = q.Length; if (far < 1.6f) return; float k = 540 / (float)Math.Tan(S.field * 0.5f * Mathx.Deg), x, y; bool on = q.z > 0.1f; if (on) { x = q.x / q.z * k; y = -q.y / q.z * k; on = Math.Abs(x) < W / 2 - 90 && Math.Abs(y) < H / 2 - 110; } else { x = q.x; y = 0; }
            if (!on) { float turn = Bearing(to.Value); x = Math.Sign(turn == 0 ? 1 : turn) * (W / 2 - 80); y = Mathx.Clamp(q.z > 0.1f ? y : 0, -H / 2 + 160, H / 2 - 260); if (q.z > 0.1f && Math.Abs(turn) < 0.5f) x = Mathx.Clamp(q.x / q.z * k, -W / 2 + 80, W / 2 - 80); }
            uint c = Ink.Fade(Ink.Teal, 0.9f); u.Icon(on ? "dot" : "up", W / 2 + x, H / 2 + y, on ? 26 : 44, c, on ? 0 : q.z > 0.1f && Math.Abs(Bearing(to.Value)) < 0.5f ? y < 0 ? 0 : Mathx.Pi : Math.Sign(x) * Mathx.Pi / 2); Shade(u, (int)Math.Round(far) + " m", W / 2 + x, H / 2 + y + 24, 19, c, "bold", 0.5f);
        }

        void State_(Ui u, Actor a, Solo r, float H)
        {
            if (g.Seeks) { if (a.Survivor) { u.Box(28, H - 66, 236, 32, 0x7005080A, 8); u.Icon("sound", 48, H - 50, 26, Ink.Cyan); u.Bar(72, H - 56, 180, 12, a.noise, a.noise > 0.6f ? Ink.Amber : Ink.Cyan); } return; } float y = H - 60; void Row(string icon, float v, uint c, bool warn) { u.Box(28, y - 6, 236, 32, 0x7005080A, 8); u.Icon(icon, 48, y + 10, 26, warn && time % 0.6f < 0.3f ? Ink.White : c); u.Bar(72, y + 4, 180, 12, v, c); y -= 38; }
            if (a.Survivor) { Row("sound", a.noise, a.noise > 0.6f ? Ink.Amber : Ink.Cyan, false); if (a.infection > 0.01f) Row("bio", a.infection, Ink.Toxic, a.infection > 0.6f); } Row("heart", a.health / 100, a.health < 40 ? Ink.Red : Ink.Green, a.health < 40);
            if (r != null && r.save.Has(r.Chosen) && a.Survivor) { AbilityInfo i = AbilityInfo.Of(r.Chosen); bool ready = r.AbilityCool <= 0; y -= 10; Key(u, 30, y, "R", ready ? i.name : r.AbilityLeft > 0 ? "NOW" : (int)Math.Ceiling(r.AbilityCool) + " s", ready ? Ink.Toxic : Ink.Grey, 20); }
            else if (g.desk.since < 60) { y -= 10; Key(u, 30, y, "TAB", "ORDERS, MAKE", Ink.Grey, 20); y -= 38; Key(u, 30, y, "H", "ALL KEYS", Ink.Grey, 20); y -= 38; }
            stateTop = y + 32;
        }
        float stateTop;

        /// <summary>What a click does with something that is held.</summary>
        static string ItemClick(Item it) => it.active ? it.kind == ItemKind.MotionDetector ? "" : "THROW IT" : it.kind switch { ItemKind.Decoy => "START IT, CLICK AGAIN TO THROW", ItemKind.Flare => "LIGHT IT", ItemKind.Stabiliser => "HOLD TO INJECT", ItemKind.MotionDetector => "SWITCH ON", ItemKind.Lockdown => "LOCK A DOOR", ItemKind.Distraction => "START IT, CLICK AGAIN TO THROW", ItemKind.Medkit => "HOLD TO BANDAGE", ItemKind.Serum => "HOLD TO INJECT", ItemKind.Charge => "THROW IT", _ => "" };
        void Carried(Ui u, DeskPlayer d, MatchState s, Actor a, Solo r, float W, float H)
        {
            float y = H - 74; if (r != null)
            {   // the belt
                int n = r.Pockets; float w = 84, x = W / 2 - n * w / 2; for (int i = 0; i < n; i++) { bool full = i < r.belt.Count; float px = x + i * w; if (!full && r.belt.Count == 0) continue; u.Box(px, H - 92, w - 8, 66, full ? 0xB40B1114 : 0x500B1114, 10); u.Edge(px, H - 92, w - 8, 66, full && r.belt[i].kind == r.Brings ? Ink.Teal : Ink.Line, 10, 2); u.Text((i + 1).ToString(), px + 8, H - 90, 18, full ? Ink.White : Ink.Dim, "bold"); if (!full) continue; u.Icon(ItemIcon(r.belt[i].kind), px + 42, H - 56, 36, Ink.Cyan); if (r.belt[i].charge > 1) u.Text(r.belt[i].charge.ToString(), px + w - 16, H - 50, 17, Ink.White, "bold", 1); }
            }
            bool two = a.Item(0) >= 0 && a.Item(1) >= 0; for (int j = 0; j < 2; j++)
            {
                int h = j == 0 ? d.active : 1 - d.active, i = a.Item(h); if (i < 0) continue; Item it = s.items[i]; string more = ItemState(a, it), name = ItemName(it.kind) + (more != "" ? "   " + more : ""); bool main = j == 0; float size = main ? 28 : 22, tw = u.Measure("bold", size, name); u.Box(W - 100 - tw, y - 8, tw + 72, size * 1.3f + 16, main ? 0xB40B1114 : 0x780B1114, 10); u.Icon(ItemIcon(it.kind), W - 58, y + size * 0.62f, size * 1.4f, main ? Ink.Cyan : Ink.Dim); u.Text(name, W - 88, y, size, main ? Ink.White : Ink.Grey, "bold", 1); y -= 60;
            }
            string pouch = Pouch(a); if (pouch != "") { float tw = u.Measure("bold", 18, pouch); u.Box(W - 60 - tw, y + 8, tw + 32, 32, 0x780B1114, 8); u.Text(pouch, W - 44, y + 12, 18, Ink.Grey, "bold", 1); y -= 42; } for (int i = 1; i >= 0; i--) if (a.hip[i].kind != ItemKind.None) { string t = ItemName(a.hip[i].kind); float w = Key(u, 0, 0, "Z", t, Ink.Grey, 18, false); Key(u, W - 36 - w, y, "Z", t, Ink.Grey, 18); y -= 36; }
            int held = a.Item(d.active); if (held < 0 || !S.showHints || d.band) return; Item on = s.items[held]; void Do(string key, string what) { float w = Key(u, 0, 0, key, what, Ink.White, 20, false); Key(u, W - 36 - w, y, key, what, Ink.White, 20); y -= 38; } y += 12;
            if (Heft.Rolls(on.kind)) { Do("X", "LET GO"); Do("G", "PUSH AWAY"); if (two) Do("Q", "OTHER HAND"); return; } Weapon arm = Weapon.Of(on.kind); if (on.kind != ItemKind.Staff) Do("G", "THROW"); if (on.kind == ItemKind.Staff) Do("X", a.hip[0].kind != ItemKind.None && a.hip[1].kind != ItemKind.None ? "PUT DOWN" : "BACK TO THE BELT"); else if (Weapon.Is(on.kind)) Do("Z", "TO THE HIP"); else if (r != null && Solo.Pocketable(on.kind) && !on.active) Do("F", "ON THE BELT"); else Do("X", "PUT DOWN"); if (two) Do("Q", "OTHER HAND"); if (on.kind == ItemKind.Staff) { Do("R", "NEXT SPELL"); Do("CLICK", "CAST"); return; } if (arm != null && (on.Open || PlayerBody.Wants(a, on) >= 0)) Do("R", "RELOAD"); string click = arm != null && !arm.Fires ? "STRIKE" : arm != null ? "FIRE" : ItemClick(on); if (click != "") Do("CLICK", click);
        }
        void Claws(Ui u, Actor a, float W, float H)
        {
            CreatureSpec c = g.balance.Of(a.creature); if (a.creature == Creature.None) return; float y = H - 70; for (int i = 2; i >= -1; i--) { if (i >= 0 && c.cool[i] <= 0) continue; float left = i < 0 ? 0 : i == 0 ? a.cool0 : i == 1 ? a.cool1 : a.cool2; string key = i < 0 ? "CLICK" : i == 0 ? "RIGHT BUTTON" : i == 1 ? "Q" : "R", what = i < 0 ? "STRIKE" : left > 0 ? c.ability[i] + "  " + (int)Math.Ceiling(left) : "HOLD, LET GO: " + c.ability[i]; uint ink = left > 0 ? Ink.Dim : i < 0 ? Ink.White : Ink.Toxic; float w = Key(u, 0, 0, key, what, ink, 22, false); Key(u, W - 36 - w, y, key, what, ink, 22); y -= 42; }
        }

        // ---- the keys

        static readonly (string key, string what)[] keyList =
        {
            ("W A S D", "Walk. With SHIFT you run, and that can be heard."), ("MOUSE", "Look around. Click on screens."), ("SPACE", "Jump. At an edge, a ladder or a pipe: hold on, then W to climb."), ("C", "Duck and creep. While climbing: let go."), ("E", "Take, open, pull, press, put in. Keep it down to turn wheels and to help."),
            ("CLICK", "Strike or fire with what you hold, or use it."), ("G   X   Q", "Throw it. Put it down. The other hand."), ("F  1 to 9  Z", "To the belt, and from there. Z: the weapon at your hip."), ("R", "Reload. Otherwise your ability, when you play alone."), ("1  2  3  4", "Hide and seek: what you can do, as hider or seeker."), ("T   Y   K", "Wand out or away. Hold the left button and draw a sign to cast. Hold Y: all signs. K: spellbook."), ("TAB", "The band: what to do, how you are, MAKE."), ("ESC", "Pause, settings. H shows and hides the keys. V to talk.")
        };
        void KeyList(Ui u, float x, float y, float w, float step, float size) { step = Math.Min(step, 610f / keyList.Length); for (int i = 0; i < keyList.Length; i++) { u.Text(keyList[i].key, x + 170, y + i * step, size, Ink.Teal, "bold", 1); u.Text(keyList[i].what, x + 200, y + i * step, size, Ink.White, "body"); } }
        void Keys_(Ui u, float W, float H) { float w = 1060, h = 760, x = (W - w) / 2, y = (H - h) / 2; u.Box(x, y, w, h, Ink.Back, 24); u.Edge(x, y, w, h, Ink.Teal, 24, 3); u.Text("KEYS", x + 40, y + 24, 50, Ink.White, "title"); Key(u, x + w - 190, y + 34, "H", "CLOSE", Ink.Grey, 24); KeyList(u, x + 10, y + 124, w - 20, 54, 27); }

        // ---- the same things in other words

        /// <summary>What the hands of somebody with a headset do has another name for somebody with keys. Whatever is not in here is said as it is.</summary>
        static readonly Dictionary<string, string> deskWords = new Dictionary<string, string>
        {
            ["Reach down with both hands and push the floor behind you."] = "Walk with W A S D and look with the mouse.", ["Lay a hand on it, and grip."] = "Look at it and press E.", ["Grip the shelf, pull yourself up, and strike the cover."] = "SPACE at the shelf, W to climb up, then E at the cover.", ["Grip its floor and pull yourself along."] = "Walk in. You duck by yourself.", ["Grip the breaker and swing it over."] = "Look at the breaker and press E.", ["Grip the crank and turn it. It will be loud."] = "Look at the crank and hold E. It will be loud.",
            ["Lay a hand on the screen and keep it there."] = "Look at the screen and hold E.", ["The screen on the east wall. Keep a hand on it."] = "The screen on the east wall. Look at it and hold E.", ["Keep a hand on it."] = "Look at it and hold E.", ["Hold it, press the trigger, and keep it pressed."] = "Take it in your hand, and keep the left mouse button down.", ["You can grow. Look at your wrist."] = "You can grow. Press TAB.", ["Do not let go."] = "Keep E down.", ["HOLD BOTH GRIPS"] = "HOLD E",
            ["The wrist shows from which side something is coming."] = "The band (TAB) shows from which side something is coming.", ["The wrist shows how many supplies are left nearby."] = "The band (TAB) shows how many supplies are left nearby.", ["The wrist tells when a hidden place is near."] = "The band (TAB) tells when a hidden place is near.",
            ["TRIGGERS: previous and next place to watch from. MENU: settings, or leave."] = "CLICK, RIGHT CLICK: next and previous place to watch from. ESC: settings, or leave.",
            ["You move with your arms here. There is no stick for walking. If you feel unwell, open SETTINGS and raise the vignette, or sit down."] = "Walk with W A S D, look with the mouse, click on screens. H shows all keys, ESC opens the settings.", ["Uses only how loud the microphone is, and shows everyone a sign on the wrist. Nothing is recorded."] = "Uses only how loud the microphone is, and shows everyone a sign on the band. Nothing is recorded.", ["Only while I press the stick"] = "Only while I press V", ["Hold to grip (off: press to take, press to drop)"] = "With a headset: hold to grip", ["Sitting: press A (or X, left-handed) to duck."] = "At a desk: C to duck.", ["Standing: duck with your own body."] = "At a desk: C to duck.",
            ["RIGHT TRIGGER"] = "RIGHT BUTTON", ["LEFT TRIGGER"] = "Q", ["B / Y"] = "R", ["Your orders are on your wrist."] = "TAB shows your orders.",
            ["The infection gives as well as it takes. One is ready at a time: press a stick in, or touch it on your wrist."] = "The infection gives as well as it takes. One is ready at a time: press R, or click it on your band.", ["Things are made on the way, on your wrist: touch MAKE."] = "Things are made on the way: press TAB, then MAKE.",
            ["Reach down with both hands. Push the floor behind you."] = "Walk with W A S D, look with the mouse, and run with SHIFT.", ["Grip a pipe or an edge and pull it down past you. Hands hold as long as you grip."] = "SPACE at a pipe or an edge holds on. W climbs, C lets go.", ["Push off hard, let go at the edge, catch the other side. The pipes above will carry you too."] = "Run with SHIFT and keep SPACE down: you jump, and catch the other side. The pipes above will carry you too.", ["Into the duct. Pull yourself along its floor."] = "Into the duct. SPACE to climb in; you duck by yourself.",
            ["Take the fuel cell from the shelf: hand on it, and grip."] = "Take the fuel cell from the shelf: look at it and press E.", ["Bring it to the generator and push it into the socket."] = "Bring it to the generator, look at the socket and press E.", ["Now grip the crank and turn it. This takes time, and it is loud."] = "Now look at the crank and hold E. This takes time, and it is loud.", ["Something behind the glass is listening. Throw the decoy, then watch where it goes."] = "Something behind the glass is listening. Take the decoy, throw it with G, then watch where it goes.",
            ["Somebody is down. Put both hands on them and hold until they wake."] = "Somebody is down. Look at them and hold E until they wake.", ["You hunt now. Hold the trigger to wind up, let go to strike out. Bring the subject down."] = "You hunt now. Click to strike. Hold the right mouse button to wind up, let go to leap. Bring the subject down.", ["The serum works, this once. Pull the lever by the lift. Everyone will hear it."] = "The serum works, this once. Pull the lever by the lift with E. Everyone will hear it.",
            ["The belt and both hands are full."] = "The belt and both hands are full. X puts something down.", ["The last save could not be written. Is the headset full?"] = "The last save could not be written. Is the disk full?"
        };
        string Worded(string s) { if (g.desk == null) return s; if (deskWords.TryGetValue(s, out string t)) return t; return s.EndsWith(" Press a stick in.", StringComparison.Ordinal) ? s.Replace(" Press a stick in.", " Press R.") : s; }
        /// <summary>Every sentence that is said differently at a desk, for the tests.</summary>
        public static IEnumerable<string> DeskWords => deskWords.Keys;
    }
}
