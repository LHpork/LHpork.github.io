using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>A line from a hand to what it points at.</summary>
    public struct Beam { public bool on; public Vec3 from, to; }

    /// <summary>
    /// Every screen of the game: the machines in the holding area, the band on the wrist, the glass that comes up in front of the player when there
    /// is something to decide, and the words that are spoken. Each draws what is true at that moment and acts through the game, never on its own.
    /// </summary>
    public sealed partial class Screens
    {
        enum Page { None, Reveal, Choose, Down, Out, Results, Menu, Link, Invite, Way, Read }
        readonly Game g; readonly Letters letters; public readonly List<Panel> panels = new List<Panel>(); readonly Panel wrist, front, words, plate; readonly Panel[] tags = new Panel[2], names = new Panel[MatchState.Players]; public readonly Beam[] beams = new Beam[2]; readonly bool[] holds = new bool[2]; float time; Page page; float pageFor; bool menu, menuWas; string asked = "", askedCode = ""; float askedLeft;
        Settings S => g.settings; Profile P => g.profile;

        public Screens(Game g)
        {
            this.g = g; letters = g.files.letters; wrist = Make("wrist", 430, 320, 0.00036f, Wrist); wrist.every = 0.1f; wrist.glass = true; front = Make("front", 1160, 720, 0.0008f, Front); front.every = 0.05f; front.glass = true; front.shown = false; words = Make("words", 1200, 300, 0.0009f, Words); words.every = 0.1f; words.glass = true; words.touchable = false; words.over = true; for (int h = 0; h < 2; h++) { int k = h; tags[h] = Make("tag" + h, 420, 76, 0.0005f, u => { if (Wiz.Out && Wiz.Hand == k) Ready_(u); else Tag(u, k); }); tags[h].every = 0.1f; tags[h].glass = true; tags[h].touchable = false; tags[h].shown = false; }
            plate = Make("desk", 1728, 1080, 0.0007f, Desk_); plate.glass = plate.over = true; plate.touchable = plate.shown = false;
            for (int i = 0; i < marks.Length; i++) { int k = i; marks[i] = Make("mark" + i, 200, 200, 0.001f, u => Trace(u, k)); marks[i].every = 0.08f; marks[i].glass = marks[i].over = true; marks[i].touchable = marks[i].shown = false; }
            Magic_(); for (int i = 0; i < names.Length; i++) { int k = i; names[i] = Make("name" + i, 520, 84, 0.0007f, u => Name(u, k)); names[i].every = 0.15f; names[i].glass = true; names[i].touchable = false; names[i].shown = false; }
        }
        Panel Make(string id, float w, float h, float unit, Action<Ui> draw) { var p = new Panel(id, letters, w, h, unit) { draw = draw }; p.ui.felt = Felt; p.ui.tint = Tint; p.ui.worded = Worded; return p; }
        void Felt(string kind, int hand) { switch (kind) { case "hover": g.sound.Flat("ui_hover", 0.25f, 1, 0, Bus.Interface); g.body.Shake(hand, 0.12f, 0.012f); break; case "slide": g.sound.Flat("ui_slide", 0.25f, 1, 0, Bus.Interface); g.body.Shake(hand, 0.1f, 0.01f); break; default: g.sound.Flat("ui_press", 0.6f, kind == "off" ? 0.85f : 1, 0, Bus.Interface); g.body.Shake(hand, 0.45f, 0.03f); break; } }

        /// <summary>For eyes that do not tell red from green, or blue from yellow, or that need more contrast: the colours that mean something move apart.</summary>
        uint Tint(uint c)
        {
            uint rgb = c & 0xFFFFFF, a = c & 0xFF000000; uint Is(uint ink) => ink & 0xFFFFFF; switch (S.vision)
            {
                case VisionMode.RedGreen: if (rgb == Is(Ink.Red)) return a | 0xFF8A1E; if (rgb == Is(Ink.Green) || rgb == Is(Ink.Teal)) return a | 0x4DA3FF; if (rgb == Is(Ink.Toxic)) return a | 0xFFE14D; return c;
                case VisionMode.BlueYellow: if (rgb == Is(Ink.Amber)) return a | 0xFF7DA8; if (rgb == Is(Ink.Cyan)) return a | 0x7CF5D0; if (rgb == Is(Ink.Toxic)) return a | 0xFF9ED0; return c;
                case VisionMode.HighContrast: if (rgb == Is(Ink.Grey) || rgb == Is(Ink.Dim)) return a | 0xE6EEF0; if (rgb == Is(Ink.Back) || rgb == Is(Ink.Plate)) return a | 0x000000; if (rgb == Is(Ink.Line)) return a | 0x9FC4CC; return c; default: return c;
            }
        }

        // ---- where they are

        /// <summary>A new place: its machines get their screens.</summary>
        public void Enter()
        {
            panels.Clear(); pages.Clear(); panels.Add(wrist); panels.Add(front); panels.Add(words); panels.Add(tags[0]); panels.Add(tags[1]); panels.Add(plate); panels.Add(wheel); panels.Add(rise); foreach (Panel n in marks) { n.shown = false; panels.Add(n); } traces.Clear(); pops.Clear(); foreach (Panel n in names) { n.shown = false; panels.Add(n); } page = Page.None; menu = false; revealFor = 0; LevelDef l = g.place.level;
            foreach (DeviceDef d in l.devices) { if (d.kind != DeviceKind.Terminal) continue; Action<Ui> draw = Machine(d.name); if (draw == null && !(l.id != "lobby" && g.State != null && g.State.mode >= GameMode.Story && g.State.mode != GameMode.HideSeek)) continue; if (l.id != "lobby" && l.id != "training" && g.State != null && g.State.mode >= GameMode.Story && g.State.mode != GameMode.HideSeek) { string n = d.name; draw = n.StartsWith("board_", StringComparison.Ordinal) ? Board_ : (Action<Ui>)(u => Palm(u, n)); } Panel p = Make(d.name, d.half.x * 2000, d.half.y * 2000, 0.001f, draw); p.Face(d.position + d.Facing * (d.half.z + 0.004f), d.Facing, Vec3.Up); p.every = 0.25f; p.touchable = l.id == "lobby"; p.reach = 3.6f; panels.Add(p); }
            if (l.id == "lobby") { Panel w = Make("wall", 2400, 1180, 0.001f, Wall); w.Face(new Vec3(0, 2.72f, 6.82f), Vec3.Forward * -1, Vec3.Up); w.every = 0.12f; w.touchable = false; panels.Add(w); }
        }
        readonly Dictionary<string, Panel> pages = new Dictionary<string, Panel>(); public Panel Find(string id) => panels.Find(p => p.id == id);
        public void Home() { page = Page.None; }
        public void Invite(string who, string code) { asked = who; askedCode = code; askedLeft = 25; g.sound.Flat("ui_open", 0.8f, 1, 0, Bus.Interface); }

        /// <summary>Whether this hand is at a screen, so that its trigger belongs to it.</summary>
        public bool Holds(int hand) => holds[hand];

        public void Point(PlayerBody body, in RigInput rig, float dt)
        {
            bool asks = rig.menu || rig.High(1 - body.Main); if (asks && !menuWas && !(g.Run != null && g.State.phase == MatchPhase.Results)) { menu = !menu; sure = false; settingsTab = 0; menuTab = 0; g.sound.Flat(menu ? "ui_open" : "ui_slide", 0.6f, 1, 0, Bus.Interface); } menuWas = asks; if (g.desk != null) { Pointed(body, rig); return; }
            for (int h = 0; h < 2; h++)
            {
                Vec3 hand = body.arms.hands[h].target, way = body.pose.HandRot(h).Forward, tip = hand + way * 0.07f; Panel best = null; float near = 99; foreach (Panel p in panels) { if (p == wrist && h != body.Main) { p.ui.pointers[h].on = false; continue; } if (!p.shown || !p.touchable) { p.Point(h, tip, hand, way, false); continue; } float far = Vec3.SqrDistance(p.at, hand); if (far > 60) { p.Lose(h); continue; } float d = p.Point(h, tip, hand, way, rig.Trigger(h)); if (d < near) { near = d; best = p; } }
                foreach (Panel p in panels) if (p != best) p.Lose(h); holds[h] = best != null; beams[h] = new Beam { on = best != null && near > 0.02f, from = tip, to = hand + way * near };
            }
        }

        float turn; Vec3 anchor; bool placed;
        public void Update(float dt)
        {
            time += dt; Pose me = g.body.pose; Vec3 head = me.head; float yaw = me.headRot.Yaw; askedLeft = Math.Max(0, askedLeft - dt); dark = g.loading ? dark + dt : 0; if (!g.loading) revealFor = Math.Max(0, revealFor - dt); Actor a = g.Me; MatchState s = g.State; Follow(g.Run); den = g.InMatch ? Den.Main : den;
            // the wrist
            int side = 1 - g.body.Main; Quat q = me.HandRot(side); Vec3 up = q * Vec3.Up, at = me.Hand(side) + up * 0.055f + q * Vec3.Forward * -0.10f; wrist.Face(at, up, q * Vec3.Right * (side == 0 ? -1 : 1)); Vec3 to = (head - at).Normalized; float facing = Vec3.Dot(up, to); wrist.bright = Mathx.Clamp01((facing - 0.25f) / 0.25f); wrist.shown = wrist.bright > 0.02f && Vec3.Distance(at, head) < 0.95f && !(g.body.Spectating);
            if (g.desk != null) Held(me);
            // the glass in front
            Page want = Wanted(a, s); if (want != page) { page = want; pageFor = 0; placed = false; if (want == Page.Results || want == Page.Choose) g.sound.Flat("ui_open", 0.5f, 1, 0, Bus.Interface); } pageFor += dt; front.shown = page != Page.None; if (front.shown) { front.touchable = page != Page.Reveal && page != Page.Down && page != Page.Link && page != Page.Way; front.over = g.loading; Vec3 dir = Vec3.FromYaw(yaw); float off = Mathx.WrapAngle(turn - yaw); if (!placed || Vec3.Distance(anchor, head) > 0.55f || Math.Abs(off) > 1.1f || page == Page.Down) { if (!placed) { anchor = head; turn = yaw; placed = true; } else { float k = Mathx.Clamp01(dt * (page == Page.Down ? 5 : 3.5f)); anchor = Vec3.Lerp(anchor, head, k); turn += Mathx.WrapAngle(yaw - turn) * k; } } _ = dir; Vec3 f = Vec3.FromYaw(turn); front.Face(Room(front, 0.0008f, anchor, f, 0.92f, 0.10f), (f + Vec3.Down * 0.1f).Normalized * -1, Vec3.Up); }
            // the words
            wordsTurn = !wordsPlaced ? yaw : wordsTurn + Drift(Mathx.WrapAngle(yaw - wordsTurn), 0.45f) * Mathx.Clamp01(dt * 4); wordsPlaced = true; Vec3 w = Vec3.FromYaw(wordsTurn); words.Face(Room(words, 0.0009f, head, w, 1.25f, 0.46f), (w * -1 + Vec3.Up * 0.33f).Normalized, Vec3.Up); words.shown = HasWords(); if (g.desk != null) Straight(me);
            for (int h = 0; h < 2; h++) { Focus f = g.body.focus[h]; bool on = f.Any && S.showHints && page == Page.None && !(g.body.atScreen[h]) && g.desk == null; on |= g.desk == null && Wiz.Out && Wiz.Hand == h && page == Page.None && !Wiz.wheel; tags[h].shown = on; if (!on) continue; Vec3 spot = me.Hand(h) + Vec3.Up * 0.11f; if (Wiz.Out && Wiz.Hand == h && Wiz.Draws) spot = me.Hand(h) + me.headRot.Right * (h == 1 ? 0.20f : -0.20f) + Vec3.Up * 0.02f; tags[h].Face(spot + (head - spot).Normalized * 0.05f, (head - spot).Normalized, Vec3.Up); }
            Names(me, a, s); Traces(me, dt); plate.shown = g.desk != null; if (plate.shown) Before(me); Arcana(me);
            foreach (Panel p in panels) { if (p.shown && p.glass == false && Vec3.SqrDistance(p.at, head) > 400) continue; p.Update(dt, time); }
        }
        /// <summary>Where a glass can hang in front of somebody without going into a wall or into the floor. If it has to come nearer it becomes smaller, so that it looks the same.</summary>
        Vec3 Room(Panel p, float unit, Vec3 head, Vec3 way, float far, float drop)
        {
            CollisionWorld w = g.place.world; float d = far; for (int i = -1; i <= 1; i++) { Vec3 r = Quat.FromYaw(i * 0.4f) * way; if (w.Raycast(head, head + r * (far + 0.15f), out Hit h)) d = Math.Min(d, Vec3.Distance(h.position, head) * Mathx.Cos(i * 0.4f) - 0.1f); } d = Math.Max(d, 0.42f); float k = d / far; p.ui.unit = unit * k; Vec3 at = head + way * d + Vec3.Down * drop * k; float half = p.height * unit * k * 0.5f + 0.03f;
            if (w.Raycast(head + way * d * 0.8f, head + way * d * 0.8f + Vec3.Down * 1.6f, out Hit f)) at.y = Math.Max(at.y, Math.Min(f.position.y + half, head.y)); return at;
        }
        float wordsTurn; bool wordsPlaced; static float Drift(float off, float free) => Math.Abs(off) < free ? 0 : off - Math.Sign(off) * free * 0.4f;

        Page Wanted(Actor a, MatchState s)
        {
            if (g.session.Status == SessionStatus.Reconnecting || g.session.Status == SessionStatus.Migrating) return Page.Link; if (g.loading) return dark > 0.4f ? Page.Way : Page.None; if (menu) return Page.Menu; if (g.Run != null && s != null && a != null && s.phase != MatchPhase.Results) { Solo r = g.Run; if (r.Result != Outcome.None) return r.Since > 0.8f ? Page.Out : Page.None; if (a.life == Life.Downed) return Page.Down; return r.Reading != null && r.ReadFor > 0 ? Page.Read : Page.None; } if (askedLeft > 0 && !g.InMatch) return Page.Invite; if (!g.InMatch || a == null) return g.InMatch && s.phase == MatchPhase.Results ? Page.Results : Page.None; if (s.phase == MatchPhase.Results) return Page.Results;
            if (!a.used) return Page.Out; if (g.Seeks && a.life == Life.Turning) return Page.Reveal; if (a.chooses && (a.life == Life.Turning || a.alpha && s.phase == MatchPhase.HeadStart)) return Page.Choose; if (revealFor > 0) return Page.Reveal; if (a.life == Life.Downed) return Page.Down; if (!a.InPlay) return outFor(a) ? Page.Out : Page.None; return Page.None;
        }
        bool outFor(Actor a) => true;
        float revealFor, dark; bool revealAlpha; float upgradeSaid = -99;

        public void Event(in GameEvent e)
        {
            if (e.kind == EventKind.RoleReveal && e.actor == g.Seat && g.Run == null) { revealFor = g.Seeks ? Math.Min(4.5f, g.balance.revealTime) : g.balance.revealTime; revealAlpha = e.value > 0.5f; } if (e.kind == EventKind.NoteFound && e.actor == g.Seat) { note = (int)(e.value + 0.5f); noteFor = 14; } if (e.kind == EventKind.Awarded && e.actor == g.Seat && g.Run == null && time - upgradeSaid > 2) { upgradeSaid = time; Say("You can grow. Look at your wrist.", 5); g.body.Shake(1 - g.body.Main, 0.7f, 0.3f); }
            if (e.kind == EventKind.SpellTurned && e.actor == g.Seat) { SpellInfo k = SpellInfo.Of(e.extra); Say(k.name + ". " + k.line, 2.6f); }
            if (g.Seeks) SeekEvent(e);
        }
        int note; float noteFor; string said = ""; float saidFor; public void Say(string text, float seconds) { said = text; saidFor = seconds; }

        // ---- what all of them share

        static string Clock(float t) { int s = Math.Max(0, (int)Math.Ceiling(t)); return s / 60 + ":" + (s % 60).ToString("00"); }
        /// <summary>The frame of a machine's screen: its name, and a line about what it is for.</summary>
        void Frame(Ui u, string title, string line, string icon)
        {
            u.Box(0, 0, u.width, u.height, 0xFF0A1013, 18); u.Box(0, 0, u.width, 92, 0xFF10191E, 18); u.Box(0, 74, u.width, 18, 0xFF10191E); u.Box(0, 90, u.width, 3, Ink.Teal); u.Icon(icon, 62, 46, 58, Ink.Teal); u.Text(title, 108, 14, 50, Ink.White, "title"); if (!string.IsNullOrEmpty(line)) u.Text(line, u.width - 30, 32, 26, Ink.Grey, "body", 1);
        }
        void Foot(Ui u) { if (g.NoticeLeft > 0) { float a = Mathx.Clamp01(g.NoticeLeft); uint c = g.NoticeBad ? Ink.Red : Ink.Cyan; u.Box(24, u.height - 74, u.width - 48, 54, Ink.Fade(Ink.Plate2, a), 10); u.Icon(g.NoticeBad ? "warn" : "check", 56, u.height - 47, 34, Ink.Fade(c, a)); u.Fit(g.Notice, 84, u.height - 64, 26, u.width - 130, Ink.Fade(Ink.White, a)); } }
        static void Label(Ui u, string s, float x, float y, uint c = Ink.Teal, float align = 0) => u.Text(s, x, y, 22, c, "bold", align);

        static readonly string[] rows = { "1234567890", "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
        /// <summary>Keys to type on. true: something was typed.</summary>
        bool Keys(Ui u, string id, float x, float y, float w, float h, ref string text, int most, bool space)
        {
            float kw = (w - 9 * 8) / 10, kh = (h - 4 * 8) / (space ? 5 : 4) ; bool hit = false; for (int r = 0; r < rows.Length; r++) { float left = x + (10 - rows[r].Length) * 0.5f * (kw + 8) * (r < 3 ? 1 : 0.7f); for (int i = 0; i < rows[r].Length; i++) if (u.Button(id + rows[r][i], left + i * (kw + 8), y + r * (kh + 8), kw, kh, rows[r][i].ToString()) && text.Length < most) { text += rows[r][i]; hit = true; } if (r == 3 && u.Button(id + "<", left + 7 * (kw + 8), y + r * (kh + 8), kw * 1.8f, kh, "", 0, "left") && text.Length > 0) { text = text.Substring(0, text.Length - 1); hit = true; } }
            if (space && u.Button(id + "_", x + w * 0.25f, y + 4 * (kh + 8), w * 0.5f, kh, "SPACE") && text.Length < most && text.Length > 0) { text += " "; hit = true; } return hit;
        }

        public static string ModeName(GameMode m) => m switch { GameMode.Outbreak => "OUTBREAK", GameMode.Hunt => "HUNT", GameMode.Blackout => "BLACKOUT", GameMode.Story => "THE DESCENT", GameMode.Expedition => "EXPEDITION", GameMode.Refuge => "THE REFUGE", GameMode.LastStand => "LAST SURVIVOR", GameMode.HideSeek => "HIDE & SEEK", _ => "TRAINING" };
        public static string ModeLine(GameMode m) => m switch
        {
            GameMode.Outbreak => "One of you is infected. The others get the site running again and get out. Whoever is caught changes sides.", GameMode.Hunt => "Two creatures, no orders, six minutes. The way out is hidden. Find it before they find you.", GameMode.Blackout => "The power is gone and stays gone. Flares, glowing growths and each other are all the light there is.", GameMode.Story => "Alone, from the first bed to the bottom of the shaft.", GameMode.Expedition => "Alone, as deep as you dare, and never the same twice.", GameMode.Refuge => "The laundry behind the kitchen, and whoever you have brought there.", GameMode.LastStand => "Alone, wave after wave.", GameMode.HideSeek => "Seven hide, one seeks, in the forgotten recreation wing. Crawl into it, climb onto it, pull the curtain shut, and do not breathe.", _ => "Learn to move, to carry, to be quiet, and what it is like on the other side."
        };
        public static string ItemName(ItemKind k) => Weapon.Is(k) ? Weapon.Of(k).name : Weapon.IsAmmo(k) ? Weapon.NameOf(Weapon.AmmoOf(k)) : k switch { ItemKind.Trolley => "TROLLEY", ItemKind.Basket => "LAUNDRY BASKET", ItemKind.Partition => "FOLDING SCREEN", ItemKind.Crate => "HEAVY CASE", ItemKind.FuelCell => "FUEL CELL", ItemKind.SampleA => "RED SAMPLE", ItemKind.SampleB => "GREEN SAMPLE", ItemKind.SampleC => "BLUE SAMPLE", ItemKind.KeycardAmber => "AMBER KEYCARD", ItemKind.KeycardTeal => "TEAL KEYCARD", ItemKind.Gear => "GEAR", ItemKind.Pump => "PUMP", ItemKind.Board => "CIRCUIT BOARD", ItemKind.ChemRed => "RED REAGENT", ItemKind.ChemGreen => "GREEN REAGENT", ItemKind.ChemBlue => "BLUE REAGENT", ItemKind.Decoy => "NOISE DECOY", ItemKind.Flare => "FLARE", ItemKind.Stabiliser => "STABILISER", ItemKind.MotionDetector => "MOTION DETECTOR", ItemKind.Lockdown => "LOCKDOWN DEVICE", ItemKind.Distraction => "FLASH CHARGE", ItemKind.Medkit => "MEDICAL KIT", ItemKind.Note => "NOTE", ItemKind.Recorder => "RECORDING", ItemKind.Specimen => "SPECIMEN JAR", ItemKind.Design => "DRAWING", ItemKind.Keepsake => "SOMEBODY'S BELONGINGS", ItemKind.MatParts => "ELECTRONICS", ItemKind.MatBio => "TISSUE", ItemKind.MatMeds => "MEDICAL SUPPLIES", ItemKind.MatMetal => "METAL", ItemKind.MatChem => "CHEMICALS", ItemKind.MatCells => "BATTERY CELLS", ItemKind.Serum => "SERUM", ItemKind.Module => "CONTROL MODULE", ItemKind.Charge => "SOLVENT", ItemKind.Flower => "FLOWER", _ => k.ToString().ToUpperInvariant() };
        static string ItemUse(ItemKind k) => Weapon.Is(k) ? Weapon.Of(k).use : k switch { ItemKind.Trolley => "PULL IT ALONG", ItemKind.Basket => "PULL IT ALONG, OR CLIMB IN", ItemKind.Partition => "PULL IT IN FRONT OF YOU", ItemKind.Crate => "DRAG IT, BEST WITH BOTH HANDS", ItemKind.Decoy => "TRIGGER, THEN THROW", ItemKind.Flare => "TRIGGER TO LIGHT", ItemKind.Stabiliser => "HOLD TRIGGER ON SOMEBODY", ItemKind.MotionDetector => "TRIGGER TO SWITCH ON", ItemKind.Lockdown => "TRIGGER AT A DOOR", ItemKind.Distraction => "TRIGGER, THEN THROW", ItemKind.Medkit => "HOLD TRIGGER TO BANDAGE", ItemKind.Serum => "HOLD TRIGGER TO INJECT", ItemKind.Charge => "THROW IT", _ => "" };
        static string ItemIcon(ItemKind k) => k switch { ItemKind.Baton => "power", ItemKind.Staff => "star", ItemKind.FlareGun => "flare", ItemKind.BoltGun => "repair", ItemKind.Disperser => "synthesis", ItemKind.Pulser => "star", ItemKind.Pipe => "repair", ItemKind.Axe => "warn", ItemKind.Shells => "flare", ItemKind.Bolts => "repair", ItemKind.CartDaze => "synthesis", ItemKind.CartSlow => "synthesis", ItemKind.CartClean => "synthesis", ItemKind.CartBlind => "synthesis", ItemKind.Cell => "cell", ItemKind.FuelCell => "cell", ItemKind.Decoy => "decoy", ItemKind.Flare => "flare", ItemKind.Stabiliser => "stabiliser", ItemKind.MotionDetector => "detector", ItemKind.Lockdown => "lockdown", ItemKind.Distraction => "distraction", ItemKind.Medkit => "medkit", ItemKind.Note => "note", ItemKind.KeycardAmber => "access", ItemKind.KeycardTeal => "access", ItemKind.Recorder => "sound", ItemKind.Specimen => "samples", ItemKind.Design => "gear", ItemKind.Keepsake => "person", ItemKind.MatParts => "gear", ItemKind.MatBio => "bio", ItemKind.MatMeds => "medkit", ItemKind.MatMetal => "repair", ItemKind.MatChem => "synthesis", ItemKind.MatCells => "cell", ItemKind.Serum => "stabiliser", ItemKind.Module => "power", ItemKind.Charge => "flare", ItemKind.Flower => "spore", ItemKind.Board => "repair", ItemKind.SampleA => "samples", ItemKind.SampleB => "samples", ItemKind.SampleC => "samples", ItemKind.ChemRed => "synthesis", ItemKind.ChemGreen => "synthesis", ItemKind.ChemBlue => "synthesis", ItemKind.Bottle => "dot", _ => "hand" };
        /// <summary>What is in a weapon, and what there is for it in the pouch.</summary>
        static string ItemState(Actor a, Item it) { Weapon w = Weapon.Of(it.kind); if (w == null) return ""; if (it.kind == ItemKind.Baton) return it.charge + " %"; if (it.kind == ItemKind.Staff) return SpellInfo.Of(it.mode).name + "  " + it.charge; if (it.kind == ItemKind.Disperser) { int more = 0; for (int i = (int)Ammo.Daze; i <= (int)Ammo.Blind; i++) more += a.ammo[i]; return "DSNB"[(int)Weapon.Loaded(it.charge) - (int)Ammo.Daze] + " " + Weapon.Left(it.kind, it.charge) + " / " + more; } if (w.Fires) return it.charge + " / " + a.ammo[w.ammo]; return w.lasts > 0 ? (it.charge > w.lasts * 0.66f ? "" : it.charge > w.lasts * 0.33f ? "WORN" : "NEARLY BROKEN") : ""; }
        /// <summary>Everything in the pouch, in a few letters.</summary>
        static string Pouch(Actor a) { string s = ""; string[] n = { "SHELLS ", "BOLTS ", "D ", "S ", "N ", "B ", "CELLS " }; for (int i = 0; i < a.ammo.Length; i++) if (a.ammo[i] > 0) s += (s == "" ? "" : "   ") + n[i] + a.ammo[i]; return s; }
        static string CreatureIcon(Creature c) => c switch { Creature.Stalker => "stalker", Creature.Howler => "howler", Creature.Brute => "brute", Creature.Spore => "spore", Creature.Warden => "brute", Creature.Origin => "bio", _ => "person" };
        public static string TaskName(TaskKind k) => k switch { TaskKind.Power => "RESTORE POWER", TaskKind.Samples => "SECURE SAMPLES", TaskKind.Access => "OPEN THE ARCHIVE", TaskKind.Repair => "REPAIR THE LOCK", TaskKind.Synthesis => "MIX THE SERUM", TaskKind.Lockdown => "LIFT THE LOCKDOWN", _ => "GET OUT" };
        static string TaskIcon(TaskKind k) => k switch { TaskKind.Power => "power", TaskKind.Samples => "samples", TaskKind.Access => "access", TaskKind.Repair => "repair", TaskKind.Synthesis => "synthesis", TaskKind.Lockdown => "lockdown", _ => "exit" };
    }
}
