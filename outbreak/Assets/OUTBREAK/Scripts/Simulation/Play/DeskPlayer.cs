using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>The keys and the mouse as they are this moment. Mouse movements are in radians since the last frame.</summary>
    public struct DeskKeys
    {
        public float ahead, side, lookX, lookY; public bool run, jump, duck, use, fire, second, swap, power, stow, hurl, drop, band, menu, talk, help;
        /// <summary>1 to 9: a place on the belt, 0 none.</summary>
        public int slot;
        /// <summary>The magic keys that are down, a bit for each (see MagicKey); how far the wheel of the mouse was turned; and, while a key is being chosen, which one was pressed.</summary>
        public int magic, scroll, pressed;
        /// <summary>The mouse is free: where its pointer is, from -1 to 1, right and up.</summary>
        public bool free; public float x, y;
        /// <summary>How wide the picture is, as a multiple of its height.</summary>
        public float aspect;
    }

    /// <summary>What the middle of the picture is on, and what the key for it would do.</summary>
    public struct Aimed { public DeskAct act; public int index; public Vec3 at; public string verb, name; public bool able; public bool Any => act != DeskAct.None; }
    public enum DeskAct : byte { None, Take, Slide, Pull, Turn, Press, Lay, Plug, Strike, Rescue, Refuse }

    /// <summary>
    /// Somebody at a desk, with everything that is easier there: one looks at a thing and presses one key, and the hand goes there and does what a
    /// hand has to do. Holds on ledges and ladders by itself, keeps things in the hand, puts them on the belt with a key. It asks the match for the
    /// same things as the hands of somebody with a headset, so the rules stay the same. With a headset nothing of this is used.
    /// </summary>
    public sealed class DeskPlayer
    {
        public readonly DeskRig rig = new DeskRig(); readonly Game g; DeskKeys k, was; PlayerBody B => g.body; ArmLocomotion Arms => g.body.arms;
        /// <summary>The mouse moves a pointer instead of the view.</summary>
        public bool Cursor { get; private set; } float cx, cy;
        /// <summary>The band is held before the eyes. The list of keys is shown.</summary>
        public bool band, help; public float aspect = 1.6f, since; float bandFor;
        /// <summary>Where the eye points, in the world.</summary>
        public Vec3 Look { get; private set; } = Vec3.Forward;
        /// <summary>A key for the wand that is down now, while one is being chosen.</summary>
        public int Pressed { get; private set; }
        public Aimed aimed; /// <summary>There is something to climb in front.</summary>
        public bool Climbs { get; private set; } public bool Climbing => hold >= 0; public bool Low => low;
        /// <summary>0..1 how far the thing is that is being worked on, -1 = nothing.</summary>
        public float Progress { get; private set; } = -1;
        /// <summary>The hand whose things the keys are for.</summary>
        public int active = 1;

        public DeskPlayer(Game game) { g = game; }
        /// <summary>Somewhere else, looking straight ahead.</summary>
        public void Straight() { rig.yaw = rig.pitch = 0; Stop(); LetGo(); }

        /// <summary>Somebody puts a headset on: nothing of the keys stays behind in the hands.</summary>
        public void Leave() { Stop(); LetGo(); stayFor = 0; band = help = Cursor = false; low = false; for (int h = 0; h < 2; h++) B.guided[h] = B.idle[h] = idled[h] = false; }

        Actor Me => g.Me; bool In => g.InMatch && Me != null && Me.Up && g.State.phase != MatchPhase.Results && g.State.phase != MatchPhase.Lobby;
        Vec3 World(Vec3 tracked) => Quat.FromYaw(Arms.yaw) * tracked;
        /// <summary>What a hand has to report so that it is at a place in the world, up to the length of an arm.</summary>
        Vec3 Reach(Vec3 at, float most = 1.15f) => Quat.FromYaw(-Arms.yaw) * (at - Arms.head).ClampLength(most) / (Mathx.Clamp(Arms.armScale, 0.85f, 1.2f) * Arms.body.reach);
        int Holding(int h) => Me == null ? -1 : Me.Item(h); bool Free(int h) => Holding(h) < 0 && !Wands(h); bool Wands(int h) => Me != null && Me.wand == h + 1; int Main => B.Main;
        void Send(CommandKind c, int hand, int target, float value = 0, Vec3 at = default, Vec3 way = default) => B.send(new Command { kind = c, hand = hand, target = target, value = value, position = at, direction = way });

        /// <summary>For a slow computer: a long frame is played in short steps, because a stroke of the arms is over in a fifth of a second. Gives back the last one, and how long that is.</summary>
        public RigInput Slowly(DeskKeys keys, ref float dt)
        {
            dt = Math.Min(dt, 0.1f); int parts = Math.Max(1, (int)Math.Ceiling(dt * 45 - 0.02f)); dt /= parts; for (int i = 1; i < parts; i++) { g.Update(dt, Step(keys, dt)); keys.lookX = keys.lookY = 0; } return Step(keys, dt);
        }

        public RigInput Step(in DeskKeys keys, float dt)
        {
            k = keys; Actor a0 = Me; Settings S = g.settings; if (k.aspect > 0.2f) aspect = k.aspect; since += dt; float tall = (float)Math.Tan(S.field * 0.5f * Mathx.Deg), wide = tall * aspect; var d = new DeskInput(); var r = new RigInput(); bool talks = k.talk;
            // the band and the menu
            bool menu = false; if (k.menu && !was.menu) { if (band) band = false; else if (help) help = false; else menu = true; } if (k.help && !was.help) help = !help;
            if (k.band && !was.band) { band = !band && !B.Spectating; bandFor = 0; } bandFor += dt; if (!k.band && was.band && band && bandFor > 0.4f) band = false; if (g.screens.Decides || B.Spectating || !g.InMatch && g.loading) band = false;
            Spells(dt); bool cursor = band || g.screens.Decides; if (cursor && !Cursor) cx = cy = 0; Cursor = cursor;
            if (Cursor) { if (k.free) { cx = k.x * wide; cy = k.y * tall; } else { cx = Mathx.Clamp(cx + k.lookX, -wide, wide); cy = Mathx.Clamp(cy - k.lookY, -tall, tall); } if (!band) k.ahead = k.side = 0; k.jump &= band; }
            else { d.lookX = k.lookX * S.mouse; d.lookY = k.lookY * S.mouse * (S.mouseFlip ? -1 : 1); cx = cy = 0; }
            Vec3 from = Arms.head; Quat view = Quat.FromYaw(Arms.yaw) * Quat.Euler(Mathx.Clamp(rig.pitch + d.lookY, -1.35f, 1.35f), rig.yaw + d.lookX, 0); Look = (view * new Vec3(cx, cy, 1)).Normalized; Vec3 ahead = (view * Vec3.Forward).Normalized;
            float go = Math.Min(1, (float)Math.Sqrt(k.ahead * k.ahead + k.side * k.side)), pace = k.run ? 1 : 0.62f; d.ahead = k.ahead * pace; d.side = k.side * pace;
            for (int h = 0; h < 2; h++) { rig.to[h] = null; rig.closed[h] = false; rig.quickly[h] = 18; B.guided[h] = B.idle[h] = false; int held = In ? Holding(h) : -1; rig.upright[h] = held >= 0 && Weapon.Of(g.State.items[held].kind) != null && g.State.items[held].kind != ItemKind.Mug; }
            B.sight = In ? Sighted(Arms.head) : null; if (In && a0.Survivor && !Cursor) k.use |= k.second; bool used = k.use, press = k.use && !was.use, fires = k.fire && !was.fire, fire = k.fire, pointed = Cursor || g.screens.Holds(Main); bool main = false, other = false;
            if (S.stayLow) { if (k.duck && !was.duck) low = !low; if (k.jump && !was.jump) low = false; } else low = k.duck;
            Actor a = Me; Solo run = g.Run; bool stands = B.still; if (stands || !In || Cursor) B.sight = null;

            if (stands || !In)
            {
                Stop(); aimed = default; Progress = -1; main = k.fire || !Cursor && k.use; other = k.second; if (a != null && a.life == Life.Downed && k.use) { rig.closed[0] = rig.closed[1] = true; main = false; }
                if (!stands && !g.InMatch && !pointed) { Near(); if (aimed.Any && k.use) { main = false; rig.to[Main] = Reach(aimed.at, 1.1f); } } if (stands) LetGo(); else Climb(dt, ref d, ahead);
            }
            else
            {
                if (!Free(active) || Free(1 - active)) { } else active = 1 - active; if (k.swap && !was.swap && (a.Survivor || g.Seeks)) active = 1 - active;
                bool reads = run != null && run.Reading != null && run.ReadFor > 0; if (reads && (press || fires)) { run.ReadFor = 0; press = fires = fire = false; k.use = false; }
                Find(from, Look, a); if (pointed) aimed = default; if (press && aimed.Any && act == DeskAct.None && !pointed) Begin();
                if (act != DeskAct.None) Work(dt, a); else Progress = -1; if (B.ProgressHand >= 0) Progress = B.Progress;
                Climb(dt, ref d, ahead);
                if (pointed) main = k.fire || k.use && !Cursor; else if (g.Seeks && Knacks()) { } else if (a.Survivor) Handle(a, run, fires, fire, ref main, ref other, dt); else if (a.Masked || !Free(active) && g.Seeks) Masked(a, fires, dt); else Hunt(a, fires, ref main, ref other, ref r, dt);
                // Without anything in particular in front, the key simply reaches out.
                if (k.use && act == DeskAct.None && !pointed && !aimed.Any && hold < 0) { int h = Free(Main) ? Main : Free(1 - Main) ? 1 - Main : -1; if (h >= 0) { if (h == 0) d.leftHand = true; else d.rightHand = true; } }
                // What is in a hand stays there until it is let go on purpose.
                for (int h = 0; h < 2; h++) if (!Free(h) && S.holdToGrip) rig.closed[h] = true;
                if (k.power && !pointed && a.Survivor && run != null && !reloads) { if (Main == 1) r.rightStick = true; else r.leftStick = true; }
            }
            if (run == null && talks) { if (Main == 1) r.rightStick = true; else r.leftStick = true; }
            d.duck = low || tight > 0 || over; tight -= dt; if (!Climbing) Squeeze(ahead, go); rig.low = Arms.Tuck; rig.swims = Arms.Wet > 0.3f || Arms.flies && !Arms.Grounded; if (Arms.flies && k.jump) Arms.velocity.y = Math.Max(Arms.velocity.y, 2.2f); if (Arms.flies && k.duck && !Arms.Grounded) Arms.velocity.y = Math.Min(Arms.velocity.y, -2); if (rig.swims && !Climbing) { if (k.jump) { d.ahead = Math.Max(d.ahead, 0.5f); } }
            Vec3 path = Quat.FromYaw(Arms.yaw + rig.yaw + d.lookX) * new Vec3(d.side, 0, d.ahead).Normalized; bool goes = Math.Abs(d.ahead) + Math.Abs(d.side) > 0.1f; rig.front = goes && g.place.world.SphereCast(from + Vec3.Down * 0.2f, from + Vec3.Down * 0.2f + path * 0.8f, 0.12f, out Hit block) ? block.distance : 9;
            RigInput o = rig.Step(d, dt); for (int h = 0; h < 2; h++) B.idle[h] = !rig.closed[h] && (h == wants || rig.to[h] == null && (rig.swings[h] || !d.leftHand && !d.rightHand && !rig.Leaps && !goes || idled[h] && Inside(h))); for (int h = 0; h < 2; h++) idled[h] = B.idle[h]; o.leftTrigger = Main == 0 ? main : other; o.rightTrigger = Main == 1 ? main : other; o.leftLow = Main == 1 && d.duck; o.rightLow = Main == 0 && d.duck; o.leftHigh = Main == 0 && r.rightHigh; o.rightHigh = Main == 1 && r.rightHigh; o.leftStick = r.leftStick; o.rightStick = r.rightStick; o.menu = menu; was = keys; was.use = used; return o;
        }
        bool low; float tight; readonly bool[] idled = new bool[2];
        /// <summary>The hand swung into the side of something. It would shove the body away from there.</summary>
        bool Inside(int h) => g.place.world.Distance(Arms.hands[h].position, 0.07f, out Solid s, out Vec3 n) < 0.06f && s != null && Math.Abs(n.y) < 0.5f;

        /// <summary>A low way in front: the body makes itself small by itself.</summary>
        void Squeeze(Vec3 ahead, float go)
        {
            CollisionWorld w = g.place.world; Vec3 e = Arms.head; if (!Arms.Grounded && !Arms.Touching) return; if (Arms.Tuck > 0.5f && w.SphereCast(e, e + Vec3.Up * 0.42f, 0.13f, out _, ColliderFlags.BigOnly)) { tight = 0.25f; return; } if (go < 0.1f || Arms.Tuck > 0.5f) return;
            Vec3 way = Quat.FromYaw((float)Math.Atan2(ahead.x, ahead.z)) * new Vec3(k.side, 0, k.ahead).Normalized, down = e + Vec3.Down * 0.36f; if (w.SphereCast(e, e + way * 0.5f, 0.16f, out _, ColliderFlags.BigOnly) && !w.SphereCast(e, down, 0.1f, out _, ColliderFlags.BigOnly) && !w.SphereCast(down, down + way * 0.75f, 0.17f, out _, ColliderFlags.BigOnly)) tight = 0.6f;
        }

        // ---- what one looks at

        void Offer(ref Aimed best, ref float score, DeskAct act, int i, Vec3 p, float size, float far, float bonus, string verb, string name, bool able)
        {
            Vec3 e = Arms.head, d = p - e; float l = d.Length; if (l > far) return; float angle = l < 0.05f ? 0 : (float)Math.Acos(Mathx.Clamp(Vec3.Dot(d / l, Look), -1, 1)), off = Math.Max(0, angle - (float)Math.Atan2(size, Math.Max(l, 0.05f))); if (off > 0.2f) return;
            float s = off + angle * 0.15f + l * 0.05f - bonus; if (s >= score) return; if (l > 0.3f && g.place.world.SphereCast(e, p, 0, out Hit hit, ColliderFlags.Minor) && !(act != DeskAct.Take && hit.solid.device == i) && hit.distance < l - 0.24f && !(act == DeskAct.Take && Above(e, p))) return;
            score = s; best = new Aimed { act = act, index = i, at = p, verb = verb, name = name, able = able };
        }

        /// <summary>What lies on a table is often a little higher than the eyes: then it is enough to see over the edge what is right above it.</summary>
        bool Above(Vec3 e, Vec3 p) { CollisionWorld w = g.place.world; Vec3 top = p + Vec3.Up * 0.22f; return p.y > e.y - 0.1f && !w.SphereCast(p, top, 0, out _, ColliderFlags.Minor) && !w.SphereCast(e, top, 0, out _, ColliderFlags.Minor); }

        /// <summary>The thing in the middle of the picture that something can be done with.</summary>
        void Find(Vec3 e, Vec3 look, Actor a)
        {
            aimed = default; float score = 9; MatchState s = g.State; LevelDef l = g.place.level; Solo run = g.Run; bool full = Holding(0) >= 0 && Holding(1) >= 0;
            if (a.Survivor)
            {
                foreach (Item it in s.items) { if (it.kind == ItemKind.None || it.where != ItemWhere.World && it.where != ItemWhere.Socket) continue; if (it.where == ItemWhere.Socket && (it.socket < 0 || it.socket >= s.devices.Length || s.devices[it.socket].Has(DeviceFlags.Done))) continue; bool light = it.kind == ItemKind.Note || run != null && !Kept(it.kind); Offer(ref aimed, ref score, DeskAct.Take, it.index, it.position + Vec3.Up * 0.03f, 0.05f, 1.6f, 0.07f, full && !light ? "BOTH HANDS ARE FULL" : it.kind == ItemKind.Note ? "READ" : "TAKE", Screens.ItemName(it.kind), !full || light); }
                foreach (Actor o in s.actors) if (o.used && o != a && o.life == Life.Downed) Offer(ref aimed, ref score, DeskAct.Rescue, o.index, o.pose.Chest, 0.25f, 1.9f, 0.1f, "HOLD TO HELP UP", o.name, true);
            }
            for (int i = 0; i < s.devices.Length; i++)
            {
                DeviceDef d = l.devices[i]; if (Vec3.SqrDistance(d.position, e) > 12) continue; DeviceNow n = s.devices[i]; if (n.Has(DeviceFlags.Broken)) continue; string name = d.label ?? Named(d.kind); Vec3 p = d.position; bool shut = n.Has(DeviceFlags.Locked) || n.Has(DeviceFlags.Bolted) || n.Has(DeviceFlags.Jammed);
                switch (d.kind)
                {
                    case DeviceKind.Door: case DeviceKind.Shutter: case DeviceKind.Cabinet:
                        Solid panel = g.place.panels[i]; bool open = n.value > 0.5f; Vec3 at = open ? d.position : panel != null ? panel.center : p; if (!open && g.place.world.Raycast(e, e + look * 2, out Hit hit, ColliderFlags.Minor) && hit.solid.device == i) at = hit.position; if (shut && !a.Survivor) { Offer(ref aimed, ref score, DeskAct.Strike, i, at, 0.3f, 1.8f, 0, "BREAK IT DOWN", name, true); break; }
                        Offer(ref aimed, ref score, shut ? DeskAct.Refuse : DeskAct.Slide, i, at, open ? 0.12f : 0.3f, 1.8f, open ? -0.1f : 0, shut ? n.Has(DeviceFlags.Jammed) ? "JAMMED" : "LOCKED" : open ? "CLOSE" : "OPEN", name, !shut); break;
                    case DeviceKind.Lever: if (a.Survivor && !n.Has(DeviceFlags.Done)) Offer(ref aimed, ref score, DeskAct.Pull, i, p, 0.16f, 1.8f, 0.05f, "PULL", name, true); break;
                    case DeviceKind.Breaker: if (a.Survivor && !n.Has(DeviceFlags.Done)) Offer(ref aimed, ref score, DeskAct.Slide, i, p, 0.08f, 1.8f, 0.05f, n.value > 0.5f ? "SWITCH OFF" : "SWITCH ON", name, true); break;
                    case DeviceKind.Valve: case DeviceKind.Crank: if (!a.Survivor || n.Has(DeviceFlags.Done)) break; DeviceDef lacks = null; if (d.kind == DeviceKind.Crank && d.group >= 0) foreach (DeviceDef o in l.Group(d.group)) if (o.kind == DeviceKind.Socket && !s.devices[o.id].Has(DeviceFlags.Done)) { lacks = o; break; } if (lacks != null) Offer(ref aimed, ref score, DeskAct.Refuse, i, p, 0.2f, 1.8f, 0, "NEEDS " + Screens.ItemName(lacks.accepts), name, false); else Offer(ref aimed, ref score, DeskAct.Turn, i, p, 0.2f, 1.8f, 0.05f, "HOLD TO TURN", name, true); break;
                    case DeviceKind.Button: if (a.Survivor) Offer(ref aimed, ref score, DeskAct.Press, i, p, 0.1f, 1.8f, 0.05f, "PRESS", name, true); break;
                    case DeviceKind.HoldPad: if (a.Survivor && !n.Has(DeviceFlags.Done)) Offer(ref aimed, ref score, DeskAct.Lay, i, p, 0.15f, 1.6f, 0.05f, "HOLD", name, true); break;
                    case DeviceKind.Terminal: if (run != null && !n.Has(DeviceFlags.Done) && run.Calls(i)) Offer(ref aimed, ref score, DeskAct.Lay, i, p + d.Facing * (d.half.z + 0.06f), Math.Min(d.half.x, d.half.y), 1.6f, 0.05f, "HOLD YOUR HAND ON IT", d.label ?? "SCREEN", true); break;
                    case DeviceKind.Socket: case DeviceKind.CardReader:
                        if (!a.Survivor || n.Has(DeviceFlags.Done) || n.holds != ItemKind.None) break; int h = Fitting(d); bool has = h >= 0 || OnBelt(d) >= 0; if (!has && !(run != null ? run.Calls(i) : true)) break; string what = d.accepts == ItemKind.ChemRed ? "A REAGENT" : Screens.ItemName(d.accepts);
                        Offer(ref aimed, ref score, has ? DeskAct.Plug : DeskAct.Refuse, i, p, 0.14f, 1.7f, has ? 0.12f : 0, has ? d.kind == DeviceKind.CardReader ? "SHOW THE CARD" : "PUT IT IN" : "NEEDS " + what, has ? h >= 0 ? Screens.ItemName(g.State.items[Holding(h)].kind) : what : name, has); break;
                    case DeviceKind.VentCover: Offer(ref aimed, ref score, DeskAct.Strike, i, p, 0.25f, 1.7f, 0, "BREAK IT OPEN", name, true); break;
                    case DeviceKind.Pane: Vec3 g0 = p; if (g.place.world.Raycast(e, e + look * 1.7f, out Hit t, ColliderFlags.Minor) && t.solid.device == i) g0 = t.position; else break; Offer(ref aimed, ref score, DeskAct.Strike, i, g0, 0.1f, 1.5f, -0.25f, "SMASH (LOUD)", name, true); break;
                    case DeviceKind.GrowthNode: if (n.value > 0.3f) Offer(ref aimed, ref score, DeskAct.Strike, i, p, 0.3f, 1.8f, 0, "TEAR AT IT", name, true); break;
                }
            }
        }
        /// <summary>In the holding area there are buttons, and nothing else to do with the hands.</summary>
        void Near() { aimed = default; float score = 9; LevelDef l = g.place.level; for (int i = 0; i < l.devices.Count; i++) if (l.devices[i].kind == DeviceKind.Button) Offer(ref aimed, ref score, DeskAct.Press, i, l.devices[i].position, 0.12f, 1.25f, 0, "PRESS", l.devices[i].label ?? "BUTTON", true); }
        static string Named(DeviceKind d) => d switch { DeviceKind.HoldPad => "PALM READER", DeviceKind.VentCover => "VENT COVER", DeviceKind.CardReader => "CARD READER", DeviceKind.GrowthNode => "GROWTH", DeviceKind.Pane => "GLASS", DeviceKind.Cabinet => "LOCKER", _ => d.ToString().ToUpperInvariant() };
        /// <summary>Stays in the hand, and does not go straight into a bag or an archive.</summary>
        static bool Kept(ItemKind i) => !Recipe.IsMaterial(i) && !(i >= ItemKind.Recorder && i <= ItemKind.Keepsake);
        static bool Fits(ItemKind i, DeviceDef d) => d.accepts == i || d.accepts == ItemKind.ChemRed && i >= ItemKind.ChemRed && i <= ItemKind.ChemBlue;
        int Fitting(DeviceDef d) { for (int j = 0; j < 2; j++) { int h = j == 0 ? active : 1 - active, i = Holding(h); if (i >= 0 && Fits(g.State.items[i].kind, d)) return h; } return -1; }
        int OnBelt(DeviceDef d) => g.Run == null || Free(0) == false && Free(1) == false ? -1 : g.Run.belt.FindIndex(b => Fits(b.kind, d));

        // ---- the hand goes there and does it

        DeskAct act; int thing, hand; float actFor, sendIn, goal; Vec3 spot, first; bool sent;
        void Stop() { if (act == DeskAct.Slide || act == DeskAct.Pull || act == DeskAct.Turn) if (g.InMatch && g.Me != null) Send(CommandKind.Ungrip, hand, thing); act = DeskAct.None; Progress = -1; }

        void Begin()
        {
            act = aimed.act; thing = aimed.index; spot = aimed.at; actFor = sendIn = 0; sent = false; hand = Free(Main) || act != DeskAct.Take && !Free(1 - Main) ? Main : 1 - Main; if (hand == hold && Free(1 - hand)) hand = 1 - hand; if (act == DeskAct.Take && Holding(hand) >= 0 && Wands(1 - hand)) hand = 1 - hand; if (!aimed.able && act == DeskAct.Take) { g.screens.Say("Both hands are full. Put something down first.", 2.5f); act = DeskAct.None; return; }
            if (act == DeskAct.Slide) { DeviceNow n = g.State.devices[thing]; goal = n.value > 0.5f ? 0 : 1; first = g.place.panels[thing] != null ? g.place.panels[thing].center : Vec3.Zero; }
            if (act == DeskAct.Plug) { hand = Fitting(g.place.level.devices[thing]); if (hand < 0) { hand = Free(active) ? active : 1 - active; if (!B.Belt(hand, OnBelt(g.place.level.devices[thing]))) { act = DeskAct.None; return; } } active = hand; }
        }

        void Work(float dt, Actor a)
        {
            actFor += dt; sendIn -= dt; MatchState s = g.State; bool held = k.use, there = actFor > 0.12f, end = false; Vec3 at = spot; Progress = -1; bool device = act != DeskAct.Take && act != DeskAct.Rescue; DeviceNow n = device ? s.devices[thing] : null; DeviceDef d = device ? g.place.level.devices[thing] : null; if (Vec3.Distance(Arms.head, spot) > 2.3f) { Stop(); return; }
            switch (act)
            {
                case DeskAct.Take: Item it = s.items[thing]; at = it.position + Vec3.Up * 0.03f; if (there && !sent) { sent = true; Send(CommandKind.Take, hand, thing); } if (Holding(hand) >= 0) { active = hand; end = true; } else end = it.where == ItemWhere.Gone || it.where == ItemWhere.Held || actFor > 0.8f; break;
                case DeskAct.Slide:
                    if (g.place.panels[thing] != null) at = spot + (g.place.panels[thing].center - first); else at = d.position + Vec3.Up * (0.1f - 0.2f * n.value); if (!there) break; if (!sent) { sent = true; Send(CommandKind.Grip, hand, thing); } if (sendIn <= 0) { sendIn = 0.05f; Send(CommandKind.Turn, hand, thing, goal); } end = Math.Abs(n.value - goal) < 0.02f || actFor > 1.6f; break;
                case DeskAct.Pull: at = d.position + Vec3.Up * (0.14f - 0.3f * n.value); if (!there) break; if (!sent) { sent = true; Send(CommandKind.Grip, hand, thing); } if (sendIn <= 0) { sendIn = 0.05f; Send(CommandKind.Turn, hand, thing, 1); } end = n.Has(DeviceFlags.Done) || !held && (n.value > 0.97f || actFor > 1.4f); break;
                case DeskAct.Turn:
                    float turns = (d.kind == DeviceKind.Valve ? ThingShow.ValveTurns : ThingShow.CrankTurns) * Mathx.Tau; at = d.position + Quat.FromYaw(d.yaw) * new Vec3((float)Math.Cos(-n.value * turns) * 0.15f, (float)Math.Sin(-n.value * turns) * 0.15f, 0); Progress = n.value; if (!there) break; if (!sent) { sent = true; Send(CommandKind.Grip, hand, thing); } if (sendIn <= 0) { sendIn = 0.05f; Send(CommandKind.Turn, hand, thing, Math.Min(1, n.value + 0.2f)); } end = !held || n.Has(DeviceFlags.Done); break;
                case DeskAct.Press: if (there && !sent) { sent = true; Send(CommandKind.Grip, hand, thing); } end = actFor > 0.35f; break;
                case DeskAct.Lay: if (d.kind == DeviceKind.HoldPad) { Progress = n.value; if (there && sendIn <= 0) { sendIn = 0.4f; Send(CommandKind.Grip, hand, thing); } } else Progress = g.Run != null ? g.Run.Touched(d.name) : 0; end = !held || n.Has(DeviceFlags.Done); break;
                case DeskAct.Plug: if (there && !sent && Holding(hand) >= 0) { sent = true; Send(CommandKind.Plug, hand, thing); } end = sent && Holding(hand) < 0 || actFor > 0.8f; break;
                case DeskAct.Strike: rig.quickly[hand] = 30; if (actFor < 0.09f) at = Arms.head + Look * 0.25f; else if (!sent) { sent = true; Hit(thing, spot, a); } end = actFor > 0.32f; break;
                case DeskAct.Rescue: Actor o = s.actors[thing]; spot = at = o.pose.Chest; Progress = o.rescue; end = !held || o.life != Life.Downed; if (hold < 0) { rig.to[1 - hand] = Reach(at + Vec3.Up * 0.06f); B.guided[1 - hand] = true; } break;
                case DeskAct.Refuse: if (there && !sent) { sent = true; if (d.kind != DeviceKind.Socket && d.kind != DeviceKind.CardReader) Send(CommandKind.Grip, hand, thing); } end = actFor > 0.3f; if (end) Send(CommandKind.Ungrip, hand, thing); break;
            }
            if (hand != hold) { rig.to[hand] = Reach(at); B.guided[hand] = true; } if (act == DeskAct.Take && sent && g.settings.holdToGrip) rig.closed[hand] = true; if (end) { float p = Progress; Stop(); Progress = p; }
        }
        void Hit(int i, Vec3 at, Actor a) { Send(CommandKind.Hit, hand, i, a.Infected ? 6 : g.place.level.devices[i].kind == DeviceKind.Pane ? 5 : 3.2f, at); B.Shake(hand, 0.7f, 0.05f); }

        // ---- the wand

        bool M(MagicKey m) => (k.magic & 1 << (int)m) != 0; bool P(MagicKey m) => M(m) && (was.magic & 1 << (int)m) == 0; float wx, wy, wandFor;
        /// <summary>The wheel of spells takes the mouse as long as it is open; the spellbook opens like the menu.</summary>
        void Spells(float dt)
        {
            Pressed = k.pressed; Mage m = g.mage; if (P(MagicKey.Book) && !g.screens.Binding) g.screens.Spellbook(); if (!In || Cursor || !m.Can) { if (m.wheel) { if (m.Draws) m.wheel = false; else m.Close(); } m.Scrub(); return; } bool open = M(MagicKey.Wheel); if (open && !m.wheel && P(MagicKey.Wheel)) { m.Open(); wx = wy = 0; }
            if (m.Draws) { Draws_(m, open, dt); return; }
            if (m.wheel) { wx = Mathx.Clamp(wx + k.lookX * 4, -1, 1); wy = Mathx.Clamp(wy - k.lookY * 4, -1, 1); float l = (float)Math.Sqrt(wx * wx + wy * wy); if (l > 1) { wx /= l; wy /= l; } m.Turn(wx, wy); k.lookX = k.lookY = 0; if (!open || k.fire && !was.fire) { m.Close(); k.fire = false; } }
            if (P(MagicKey.Wand)) { if (m.Out) m.Away(); else m.Draw(Holding(Main) < 0 ? Main : Holding(1 - Main) < 0 ? 1 - Main : Main); } if (P(MagicKey.Next)) m.Step(1); if (P(MagicKey.Last)) m.Step(-1); if (P(MagicKey.Cast)) m.Cast(Holding(Main) < 0 ? Main : Holding(1 - Main) < 0 ? 1 - Main : Main); if (m.Out && k.scroll != 0) m.Step(k.scroll > 0 ? 1 : -1);
            if (m.Out && k.slot > 0 && k.slot <= ArtInfo.Slots) { if (was.slot != k.slot) m.Choose(k.slot - 1); k.slot = 0; }
            int w = Me.wand - 1; if (w < 0) { wandFor = 0; return; } wandFor += dt; rig.upright[w] = true;
        }
        bool drew_;
        /// <summary>The left button is held while the mouse draws the sign of a spell; the view waits. The next click throws it. The key of the wheel shows all signs.</summary>
        void Draws_(Mage m, bool open, float dt)
        {
            if (open && !m.wheel) m.Open(); else if (!open) m.wheel = false; if (P(MagicKey.Wand)) { if (m.Out) m.Away(); else m.Draw(Holding(Main) < 0 ? Main : Holding(1 - Main) < 0 ? 1 - Main : Main); } int w = Me.wand - 1; if (w < 0) { wandFor = 0; return; } wandFor += dt; rig.upright[w] = true; bool fire = k.fire && act == DeskAct.None;
            if (fire && !drew_) { if (m.held >= 0) m.Loose(); else { m.Begin(); m.Trace(0, 0); } } if (P(MagicKey.Next)) m.Scrub(); if (m.drawing) { wx += k.lookX * 1.5f; wy -= k.lookY * 1.5f; if (!fire) m.Finish(); else { wx = Mathx.Clamp(wx, -aspect * 0.94f, aspect * 0.94f); wy = Mathx.Clamp(wy, -0.94f, 0.94f); m.Trace(wx, wy); } k.lookX = k.lookY = 0; } else wx = wy = 0; drew_ = fire;
        }
        /// <summary>With the wand in the hand the left button casts. What the other hand holds can still be thrown and put down. true: nothing else is to be done.</summary>
        bool Wields(Actor a, ref bool fires, ref bool fire, float dt)
        {
            int w = a.wand - 1; if (w < 0) return false; rig.upright[w] = true; Quat view = Quat.Euler(rig.pitch, rig.yaw, 0); float side = w == 0 ? -1 : 1; if (act == DeskAct.None || hand != w) { if (a.weaving != 0 || B.flick > 0.02f || wandFor < 0.35f || g.mage.wheel && !g.mage.Draws || g.mage.drawing) {
                // drawing it up from the belt, gathering (a slow circle), and flinging it out
                Vec3 rest = new Vec3(side * 0.2f, -0.17f, 0.44f), at = rest; if (g.mage.drawing) { (float x, float y) = g.mage.Pen; float h = Mage.Away_ * (float)Math.Tan(g.settings.field * 0.5f * Mathx.Deg); at = new Vec3(x * h, y * h - 0.03f, Mage.Away_ - 0.34f); } else if (a.weaving != 0) { float s = g.time * 7; at = new Vec3(side * (0.2f + 0.05f * (float)Math.Cos(s)), -0.10f + 0.05f * (float)Math.Sin(s), 0.36f); } else if (B.flick > 0.02f) at = Vec3.Lerp(rest, new Vec3(side * 0.09f, -0.11f, 0.62f), (float)Math.Sin(Math.Min(1, B.flick * 1.15f) * Mathx.Pi)); else if (wandFor < 0.12f) at = new Vec3(-side * 0.13f, -0.44f, 0.16f);
                rig.to[w] = view * at; rig.quickly[w] = g.mage.drawing ? 40 : a.weaving != 0 ? 14 : 22; B.guided[w] = true; } }
            if (fire && !g.mage.wheel && !g.mage.Draws && act == DeskAct.None) g.mage.Cast(w); fires = fire = false; int o = 1 - w; if (Holding(o) >= 0) { active = o; if (k.drop && !was.drop) Send(CommandKind.Drop, o, -1); else if (k.hurl && !was.hurl) Throw(o); } else if (k.drop && !was.drop) g.mage.Away(); if (k.slot == HipKey && was.slot != HipKey) { g.mage.Away(); Hips(a); } return true;
        }

        // ---- what is in the hands

        MatchState drew; float swing; int swings; bool struck; float swingIn, knocked;
        void Handle(Actor a, Solo run, bool fires, bool fire, ref bool main, ref bool other, float dt)
        {
            if (Wields(a, ref fires, ref fire, dt)) return; int h = active, i = Holding(h); knocked -= dt; if (drew != g.State) { drew = g.State; if (i < 0 && (a.hip[0].kind == ItemKind.Staff || a.hip[1].kind == ItemKind.Staff)) { Hips(a); return; } } Reload(a, dt); if (loading >= 0) return; if (k.slot == HipKey && was.slot != HipKey) { Hips(a); return; } if (k.slot > 0 && k.slot < HipKey && was.slot != k.slot && run != null) FromBelt(run, k.slot - 1); if (k.stow && !was.stow && i >= 0 && Weapon.Is(g.State.items[i].kind)) { Hips(a); return; } if (k.stow && !was.stow && run != null) { if (i >= 0) { if (!B.Belt(h, -1)) g.screens.Say(run.belt.Count >= run.Pockets ? "The belt is full." : "That does not fit on the belt.", 2.5f); } else if (run.belt.Count > 0) FromBelt(run, run.belt.Count - 1); return; }
            if (i >= 0 && act == DeskAct.None)
            {
                Item it = g.State.items[i]; if (k.drop && !was.drop) { Send(CommandKind.Drop, h, -1); return; } if (it.kind == ItemKind.Staff && k.hurl && !was.hurl) { Send(CommandKind.Drop, h, -1); return; } bool thrown = k.hurl && !was.hurl || fires && Thrown(it); if (thrown) { Throw(h); return; }
                Weapon w = Weapon.Of(it.kind); if (w != null && !w.Fires) { Live(it, h, fires, dt); Swing(a, fires, h, 1.1f, dt); return; } if (it.active || Useless(it.kind)) return; if (h == Main) main = fire; else other = fire; return;
            }
            Swing(a, fires && act == DeskAct.None && Free(h), h, 1.15f, dt);
        }
        /// <summary>Z: what hangs at the hip and what is in the hand change places.</summary>
        public const int HipKey = 10;
        void Hips(Actor a)
        {
            int h = active, i = Holding(h); bool gun = i >= 0 && Weapon.Is(g.State.items[i].kind); int full = a.hip[1].kind != ItemKind.None ? 1 : a.hip[0].kind != ItemKind.None ? 0 : -1;
            if (gun) { if (a.hip[0].kind != ItemKind.None && a.hip[1].kind != ItemKind.None) { if (!Free(1 - h)) { g.screens.Say("Both hips are full.", 2.5f); return; } Send(CommandKind.Draw, 1 - h, 1); active = 1 - h; return; } Send(CommandKind.Stow, h, -1); if (full >= 0) Send(CommandKind.Draw, h, full); return; }
            if (full < 0) { g.screens.Say("Nothing hangs at your hips.", 2); return; } if (i >= 0) { if (!Free(1 - h)) { g.screens.Say("Both hands are full. Put something down first.", 2.5f); return; } h = 1 - h; } Send(CommandKind.Draw, h, full); active = h;
        }
        /// <summary>The baton is switched on by the first blow, and off again when nothing more comes.</summary>
        void Live(Item it, int h, bool fires, float dt) { if (it.kind != ItemKind.Baton) return; bool on = (it.mode & Match.ModeLive) != 0; quietFor = fires ? 0 : quietFor + dt; if (fires && !on && it.charge > 9 || on && quietFor > 5) { quietFor = 0; Send(CommandKind.Fire, h, -1); } }
        float quietFor;
        /// <summary>The point the middle of the picture is on.</summary>
        public Vec3 Sight => B.sight ?? Sighted(Arms.head);
        Vec3 Sighted(Vec3 e) { Vec3 to = e + Look * 40; if (g.place.world.Raycast(e, to, out Hit h, ColliderFlags.SeeThrough | ColliderFlags.Minor)) to = h.position; foreach (Actor v in g.State.actors) if (v.Up && v.Infected && Hitbox.Meets(e, to, 0.05f, v, v.pose, out _, out Vec3 p)) to = p; return to; }

        // R: open, a round out of the pouch, in with it, until it is full, and shut. The other hand does it, and has to be free.
        int loading = -1; float loadFor; int loadStep; bool reloads;
        void Reload(Actor a, float dt)
        {
            reloads = false; int i = Holding(active); Item it = i >= 0 ? g.State.items[i] : null; Weapon w = it != null ? Weapon.Of(it.kind) : null; if (loading >= 0 && (i != loading || k.fire && !was.fire)) { Drop(a); return; } if (it != null && it.kind == ItemKind.Staff) { reloads = true; if (k.power && !was.power) Send(CommandKind.Breech, active, -1, 1); return; } if (w == null || w.ammo < 0) return; int next = PlayerBody.Wants(a, it); bool open = it.Open; reloads = next >= 0 || open; float left = Weapon.Left(it.kind, it.charge);
            if (loading < 0) { if (it.kind == ItemKind.Disperser && left > 0 && k.power && !was.power) { for (int c = (int)Ammo.Daze; c <= (int)Ammo.Blind; c++) reloads |= a.ammo[c] > 0; if (reloads && !open) Send(CommandKind.Breech, active, -1, 1); } if (!k.power || was.power || !reloads) return; if (!Free(1 - active)) { g.screens.Say("The other hand has to be free to load it.", 2.5f); return; } loading = i; loadFor = 0; loadStep = 0; if (w.Fires && !open) Send(CommandKind.Breech, active, -1, 1); }
            loadFor += dt; int o = 1 - active; B.guided[o] = true; Vec3 gun = B.pose.Hand(active), hip = B.Hip(o) + Vec3.Up * 0.12f; bool has = Holding(o) >= 0; rig.quickly[o] = 16; rig.to[o] = Reach(loadStep == 1 ? gun + Vec3.Down * 0.04f : hip); rig.closed[o] = has || loadStep == 1;
            if (loadStep == 0 && loadFor > 0.32f) { if (next < 0) { if (open) Send(CommandKind.Breech, active, -1, 0); loading = -1; return; } Send(CommandKind.Round, o, next); loadStep = 1; loadFor = 0; }
            else if (loadStep == 1 && loadFor > 0.3f && !has && loadFor < 0.9f) { loadStep = 0; loadFor = 0; } else if (loadStep == 1 && loadFor > 1.2f) Drop(a);
        }
        void Drop(Actor a) { int o = 1 - active, i = Holding(o); if (i >= 0 && Weapon.IsAmmo(g.State.items[i].kind)) Send(CommandKind.Stow, o, -1); loading = -1; }

        /// <summary>What flies when the button is pressed: what has been lit, and what is good for nothing else.</summary>
        static bool Thrown(Item it) => it.active && it.kind != ItemKind.MotionDetector || it.kind == ItemKind.Charge || false;
        static bool Useless(ItemKind i) => i < ItemKind.Decoy && i != ItemKind.None || i > ItemKind.Medkit && i != ItemKind.Serum && !Weapon.Is(i);
        void Throw(int h) { Vec3 from = B.pose.Hand(h), to = Arms.head + Look * 9; Vec3 way = ((to - from).Normalized * 9 + Vec3.Up * 1.6f).ClampLength(11); Send(CommandKind.Throw, h, -1, 0, default, way); B.Shake(h, 0.4f, 0.04f); swing = 0.2f; swings = h; struck = true; }
        void FromBelt(Solo run, int place)
        {
            if (place >= run.belt.Count) return; int h = Free(active) ? active : Free(1 - active) ? 1 - active : -1; if (h < 0) { if (!B.Belt(active, -1)) { g.screens.Say("The belt and both hands are full.", 2.5f); return; } h = active; } if (B.Belt(h, place)) active = h;
        }

        /// <summary>A blow of the hand towards what one looks at.</summary>
        void Swing(Actor a, bool asked, int h, float far, float dt)
        {
            swingIn -= dt; if (asked && swingIn <= 0 && swing <= 0 && h != hold) { Weapon arm = a.Survivor && Holding(h) >= 0 ? Weapon.Of(g.State.items[Holding(h)].kind) : null; swing = 0.26f; swings = h; struck = false; swingIn = arm != null ? 0.42f + 0.14f * arm.weight : 0.4f; } if (swing <= 0) return; swing -= dt; h = swings; if (h == hold) return; B.guided[h] = true; rig.quickly[h] = 34; Vec3 e = Arms.head; Vec3 aim = e + Look * far; if (a.Infected) { float best = 0.75f; foreach (Actor v in g.State.actors) if (v.Up && v.Survivor) { Vec3 to = v.pose.Chest - e; float l = to.Length; if (l > 2.2f || l < 0.01f) continue; float off = (float)Math.Acos(Mathx.Clamp(Vec3.Dot(to / l, Look), -1, 1)); if (off < best) { best = off; aim = v.pose.Chest; } } }
            if (swing > 0.18f) { rig.to[h] = Reach(e + Look * 0.2f + World(Quat.FromYaw(rig.yaw) * new Vec3(h == 0 ? -0.3f : 0.3f, 0.05f, 0)), far); return; } rig.to[h] = Reach(aim, far); if (struck || swing > 0.12f) return; struck = true; hand = h; if (a.Survivor && B.Blow(h, Look)) return;
            if (!g.place.world.SphereCast(e, e + Look * 1.5f, 0.05f, out Hit w, ColliderFlags.Minor)) return; if (w.solid.device >= 0 && w.solid.device < g.State.devices.Length) Hit(w.solid.device, w.position, a); else if (a.Survivor && knocked <= 0) { knocked = 0.7f; Send(CommandKind.Knock, h, -1); }
        }

        /// <summary>Hide and seek: what one can do lies on the numbers.</summary>
        bool Knacks() { if (k.slot < 1 || k.slot > 4 || was.slot == k.slot) return false; B.Knack(k.slot - 1, Main, Look); return true; }
        /// <summary>A seeker with a basket in the hand, or one nobody knows of: only touching, letting go and pushing away.</summary>
        void Masked(Actor a, bool fires, float dt) { int i = Holding(active); if (i >= 0) { if (k.drop && !was.drop) Send(CommandKind.Drop, active, -1); else if (k.hurl && !was.hurl) Throw(active); else Swing(a, fires, 1 - active, 1.2f, dt); return; } Swing(a, fires && act == DeskAct.None, Main, 1.2f, dt); }
        /// <summary>A creature: the left button strikes, the right one winds up what it does best.</summary>
        void Hunt(Actor a, bool fires, ref bool main, ref bool other, ref RigInput r, float dt) { main = k.second; other = k.swap; r.rightHigh = k.power; Swing(a, fires && act == DeskAct.None, Main, 1.2f, dt); }

        // ---- up walls, ladders and pipes

        int hold = -1, wants = -1; Vec3 next; float wantFor, climbFor, overFor, lookIn; bool over, leaving; Vec3 onto; bool found; Vec3 foundAt;
        /// <summary>Opens the hands. The one that held stays where it is for a moment: drawn back at once, it would push the body away.</summary>
        void LetGo() { if (hold >= 0) { opened = hold; stay = rig.to[hold] ?? kept; stayFor = 0.07f; } hold = wants = -1; over = leaving = false; }
        /// <summary>The key was for climbing up, and is not for jumping as long as it stays down.</summary>
        bool spent; int opened; Vec3 stay, kept; float stayFor;
        bool CanHold(int h) => (Me == null || Free(h) || !g.InMatch) && !(act != DeskAct.None && hand == h) && swing <= 0;

        void Climb(float dt, ref DeskInput d, Vec3 ahead)
        {
            if (!k.jump) spent = false; bool jump = k.jump && !spent, pressed = jump && !was.jump; if (stayFor > 0) { stayFor -= dt; rig.to[opened] = stay; rig.quickly[opened] = 99; } if (!Arms.body.canGrip || Arms.flies || Me != null && Me.act == Act.Stunned) { LetGo(); Climbs = false; d.jump = jump; return; } Vec3 flat = ahead.Flat.Normalized;
            if (hold >= 0 && !Arms.hands[hold].holding) { if (wants < 0) LetGo(); else hold = -1; }
            if (hold < 0 && wants < 0)
            {
                over = leaving = false; bool any = CanHold(0) || CanHold(1); lookIn -= dt; if (lookIn <= 0 || pressed || jump && !Arms.Grounded) { lookIn = 0.1f; found = any && Place(Arms.head, flat, -0.3f, 0.95f, !Arms.Grounded && jump, out foundAt); } Climbs = found;
                if (jump && found && (pressed || !Arms.Grounded)) { wants = CanHold(Main) ? Main : 1 - Main; next = foundAt; wantFor = 0; climbFor = 0; } else { d.jump = jump; return; }
            }
            Climbs = false; climbFor += dt; d.jump = false; d.ahead = d.side = 0; for (int h = 0; h < 2; h++) if (rig.to[h] == null && h != hold && h != wants) rig.to[h] = Quat.Euler(0, rig.yaw, 0) * new Vec3(h == 0 ? -0.25f : 0.25f, -0.2f, 0.25f);
            if (wants >= 0)
            {   // a hand on its way to the next hold
                wantFor += dt; int h = wants; rig.to[h] = Reach(next); rig.quickly[h] = 26; bool near = Vec3.Distance(Arms.hands[h].target, next) < 0.13f; rig.closed[h] = near || Arms.hands[h].holding; if (Arms.hands[h].holding) { hold = h; wants = -1; } else if (wantFor > 0.55f) { wants = -1; if (hold < 0) { lookIn = 0.3f; found = false; return; } }
            }
            if (hold < 0) return; HandState H = Arms.hands[hold]; Vec3 A = H.anchor, e = Arms.head; bool wall = H.normal.y > -0.6f; if (k.duck && !was.duck) { LetGo(); return; }
            Vec3 into = Math.Abs(H.normal.y) < 0.9f ? (H.normal * -1).Flat.Normalized : flat; if (Vec3.Dot(into, flat) < -0.3f && !H.solid.Has(ColliderFlags.Climbable)) into = flat; if (H.solid.capsule || H.solid.Has(ColliderFlags.Climbable)) if (Vec3.Dot(into, flat) > -0.2f) into = flat; Vec3 right = new Vec3(flat.z, 0, -flat.x), v; bool top = e.y > A.y + 0.1f, up = jump || k.ahead > 0.1f && (ahead.y > -0.75f || top), down = !jump && (k.ahead < -0.1f || k.ahead > 0.1f && ahead.y <= -0.75f && !top);
            if (leaving) { v = onto; leaveFor -= dt; if (leaveFor <= 0) { LetGo(); return; } }
            else if (over)
            {   // over the edge: low, forward, and up on one's feet again
                overFor += dt; v = into * 2.6f + Vec3.Up * (e.y < A.y + 0.24f ? 1.4f : 0.1f); if (overFor > 0.9f || Vec3.Dot(e - A, into) > 0.42f) { LetGo(); tight = 0.12f; spent = true; return; }
            }
            else if (wall)
            {
                v = Vec3.Up * (up ? 2 : down ? -1.8f : 0) + right * (Math.Abs(k.side) > 0.1f ? k.side * 1.4f : Mathx.Clamp(Vec3.Dot(A - e, right) * 3, -0.8f, 0.8f)) + into * (up && e.y > A.y + 0.2f && !g.place.world.SphereCast(e, e + into * 0.6f, 0.165f, out _, ColliderFlags.BigOnly) ? 1.1f : Mathx.Clamp((Vec3.Dot(A - e, into) - 0.36f) * 4, -0.7f, 0.7f)); if (pressed && climbFor > 0.3f && (k.ahead < -0.1f || Math.Abs(k.side) > 0.1f)) { leaving = true; leaveFor = 0.09f; onto = (flat * (k.ahead < -0.1f ? -1 : 0) + right * k.side).Normalized * 5 + Vec3.Up * 3.5f; }
                if (up && Over(e, into, A)) { over = true; overFor = 0; } else if (up && e.y > A.y + 0.9f) v.y = 0; else if (down && e.y < A.y - 0.95f && wants < 0) { if (!Another(e + Vec3.Down * 0.6f, into, -0.4f, 0.35f, A)) { if (Arms.Grounded || !g.place.world.Raycast(e, e + Vec3.Down * 3, out _)) { LetGo(); return; } v.y = 0; LetGo(); return; } }
                if (up && !over && wants < 0 && e.y > A.y - 0.25f) Another(e, into, 0.2f, 0.98f, A); if (wants < 0 && Math.Abs(k.side) > 0.1f && Math.Abs(Vec3.Dot(e - A, right)) > 0.3f && Vec3.Dot(e - A, right) * k.side > 0) Another(e + right * (k.side * 0.4f), into, -0.1f, 0.8f, A);
            }
            else
            {   // hanging from a pipe or a ceiling
                Vec3 way = flat * k.ahead + right * k.side; float l = way.Length; if (l > 1) way /= l; v = way * 2.4f; v.y = Mathx.Clamp((A.y - 0.5f - e.y) * 5, -1.5f, 1.8f); if (pressed && climbFor > 0.3f) { leaving = true; leaveFor = 0.1f; onto = (l > 0.1f ? way : flat) * 5.6f + Vec3.Up * 2.5f; }
                else if (l > 0.1f && wants < 0 && Vec3.Dot((e - A).Flat, way) > 0.05f && !Overhead(e, way, A) && Vec3.Dot((e - A).Flat, way) > 0.6f) { v = Vec3.Up * v.y; if (Place(e, way.Flat.Normalized, -0.2f, 0.9f, false, out Vec3 edge) && Vec3.Distance(edge, A) > 0.25f) Go(edge); }
            }
            if (hold < 0) return; Vec3 off = A - (e + v * dt); if (off.Length > 1.12f) off = A - e; rig.to[hold] = Quat.FromYaw(-Arms.yaw) * off / (Mathx.Clamp(Arms.armScale, 0.85f, 1.2f) * Arms.body.reach); rig.quickly[hold] = 99; rig.closed[hold] = true; kept = rig.to[hold].Value;
        }
        float leaveFor;
        void Go(Vec3 p) { int h = CanHold(1 - hold) ? 1 - hold : -1; if (h < 0) { h = hold; hold = -1; } wants = h; next = p; wantFor = 0; }
        bool Another(Vec3 from, Vec3 into, float lo, float hi, Vec3 A) { if (!Place(from, into, lo, hi, false, out Vec3 p) || Vec3.Distance(p, A) < 0.16f || Vec3.Distance(p, Arms.head) > 1.12f) return false; Go(p); return true; }
        bool Overhead(Vec3 e, Vec3 way, Vec3 A) { CollisionWorld w = g.place.world; for (float x = 0.75f; x > 0.2f; x -= 0.13f) { Vec3 o = e + way * x; if (w.SphereCast(e, o, 0.05f, out _)) continue; if (w.SphereCast(o, o + Vec3.Up * 1.0f, 0.055f, out Hit t) && Good(t, true) && Vec3.Dot(t.position - A, way) > 0.15f && Vec3.Distance(t.position, e) < 1.12f) { Go(t.position); return true; } } return false; }
        /// <summary>Whether the body fits over the edge that it holds, and there is something to come down on.</summary>
        bool Over(Vec3 e, Vec3 into, Vec3 A)
        {
            CollisionWorld w = g.place.world; if (e.y < A.y + 0.2f) return false; Vec3 o = A + into * 0.32f; o.y = e.y; return !w.SphereCast(e, o, 0.165f, out _, ColliderFlags.BigOnly) && w.SphereCast(o, o + Vec3.Down * (e.y - A.y + 1.2f), 0.12f, out _, ColliderFlags.BigOnly);
        }
        bool Good(in Hit t, bool pipes) { Solid s = t.solid; if (s.Has(ColliderFlags.NoGrip)) return false; if (Arms.body.climbsAnything) return true; if (g.place.world.Surface(s.surface).traction < 0.45f && Arms.body.sureGrip < 0.5f) return false; return s.Has(ColliderFlags.Climbable) || !pipes && Arms.IsLedge(t.position, t.normal); }

        /// <summary>The best place for a hand in front, from high to low; in the air also above.</summary>
        bool Place(Vec3 e, Vec3 way, float lo, float hi, bool above, out Vec3 p)
        {
            CollisionWorld w = g.place.world; p = default; Vec3 real = Arms.head; if (hold < 0 && (Look.y > 0.35f || above) && w.SphereCast(e, e + Look * 1.1f, 0.055f, out Hit t) && Good(t, true)) { p = t.position; return true; }
            for (int j = 0; j < 3; j++)
            {
                Vec3 dir = Quat.FromYaw(j == 0 ? 0 : j == 1 ? 0.35f : -0.35f) * way; for (float y = hi; y >= lo; y -= 0.07f)
                {
                    Vec3 o = e + Vec3.Up * y; if (Math.Abs(y) > 0.05f && w.SphereCast(e, o, 0.055f, out _)) continue; if (!w.SphereCast(o, o + dir * 0.85f, 0.055f, out t)) continue; if (!Good(t, false)) continue; if (Vec3.Distance(t.position, real) > 1.1f) continue; if (hold < 0 && t.solid.Has(ColliderFlags.Climbable) && !above && (j > 0 || t.distance > 0.6f)) continue;
                    p = t.position; return true;
                }
            }
            if (above) for (int j = 0; j < 3; j++) { Vec3 dir = (Vec3.Up + way * (j * 0.45f)).Normalized; if (w.SphereCast(e, e + dir * 1.1f, 0.055f, out t) && Good(t, true)) { p = t.position; return true; } } return false;
        }
    }
}
