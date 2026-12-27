using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>The keys and the mouse as they are this moment. Mouse movements are in radians since the last frame.</summary>
    public struct DeskKeys
    {
        public float ahead, side, lookX, lookY; public bool run, jump, duck, crawl, use, fire, second, swap, power, stow, hurl, drop, band, menu, talk, help;
        /// <summary>1 to 9: a place on the belt, 0 none.</summary>
        public int slot;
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
    /// hand has to do. Goes on two legs (<see cref="WalkLocomotion"/>), keeps things in the hand, puts them on the belt with a key. It asks the match for the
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
        public Aimed aimed; /// <summary>There is something to climb in front.</summary>
        public bool Climbs => B.walk != null && B.walk.Climbs; public bool Climbing => B.walk != null && B.walk.Climbing; public bool Low => low;
        /// <summary>Hangs from something overhead; is in deep water.</summary>
        public bool Hangs => B.walk != null && B.walk.mode == WalkMode.Hang; public bool Swims => B.walk != null && B.walk.mode == WalkMode.Swim;
        /// <summary>0..1 how far the thing is that is being worked on, -1 = nothing.</summary>
        public float Progress { get; private set; } = -1;
        /// <summary>The hand whose things the keys are for.</summary>
        public int active = 1;

        public DeskPlayer(Game game) { g = game; }
        /// <summary>Somewhere else, looking straight ahead.</summary>
        public void Straight() { rig.yaw = rig.pitch = 0; Stop(); }

        /// <summary>Somebody puts a headset on: nothing of the keys stays behind in the hands.</summary>
        public void Leave() { Stop(); band = help = Cursor = false; low = false; for (int h = 0; h < 2; h++) B.guided[h] = B.idle[h] = false; }

        Actor Me => g.Me; bool In => g.InMatch && Me != null && Me.Up && g.State.phase != MatchPhase.Results && g.State.phase != MatchPhase.Lobby;
        Vec3 World(Vec3 tracked) => Quat.FromYaw(Arms.yaw) * tracked;
        /// <summary>What a hand has to report so that it is at a place in the world, up to the length of an arm.</summary>
        Vec3 Reach(Vec3 at, float most = 1.15f) => Quat.FromYaw(-Arms.yaw) * (at - Arms.head).ClampLength(most) / (Mathx.Clamp(Arms.armScale, 0.85f, 1.2f) * Arms.body.reach);
        int Holding(int h) => Me == null ? -1 : Me.Item(h); bool Free(int h) => Holding(h) < 0; int Main => B.Main;
        void Send(CommandKind c, int hand, int target, float value = 0, Vec3 at = default, Vec3 way = default) => B.send(new Command { kind = c, hand = hand, target = target, value = value, position = at, direction = way });

        /// <summary>For a slow computer: a long frame is played in short steps, because a blow is over in a quarter of a second. Gives back the last one, and how long that is.</summary>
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
            bool cursor = band || g.screens.Decides; if (cursor && !Cursor) cx = cy = 0; Cursor = cursor;
            if (Cursor) { if (k.free) { cx = k.x * wide; cy = k.y * tall; } else { cx = Mathx.Clamp(cx + k.lookX, -wide, wide); cy = Mathx.Clamp(cy - k.lookY, -tall, tall); } if (!band) k.ahead = k.side = 0; k.jump &= band; }
            else { d.lookX = k.lookX * S.mouse; d.lookY = k.lookY * S.mouse * (S.mouseFlip ? -1 : 1); cx = cy = 0; }
            Vec3 from = Arms.head; Quat view = Quat.FromYaw(Arms.yaw) * Quat.Euler(Mathx.Clamp(rig.pitch + d.lookY, -1.35f, 1.35f), rig.yaw + d.lookX, 0); Look = (view * new Vec3(cx, cy, 1)).Normalized; Vec3 ahead = (view * Vec3.Forward).Normalized;
           
            for (int h = 0; h < 2; h++) { rig.to[h] = null; rig.closed[h] = rig.shows[h] = false; rig.quickly[h] = 18; B.guided[h] = B.idle[h] = false; }
            if (In && a0.Survivor && !Cursor) k.use |= k.second; bool used = k.use, press = k.use && !was.use, fires = k.fire && !was.fire, fire = k.fire, pointed = Cursor || g.screens.Holds(Main); bool main = false, other = false;
            if (S.stayLow) { if (k.duck && !was.duck) low = !low; if (k.jump && !was.jump) low = false; } else low = k.duck; if (k.crawl && !was.crawl) prone = !prone; if (prone && (k.jump && !was.jump || k.run && !was.run)) prone = false;
            Actor a = Me; Solo run = g.Run; bool stands = B.still;

            if (stands || !In)
            {
                Stop(); aimed = default; Progress = -1; main = k.fire || !Cursor && k.use; other = k.second; if (a != null && a.life == Life.Downed && k.use) { rig.closed[0] = rig.closed[1] = true; main = false; }
                if (!stands && !g.InMatch && !pointed) { Near(); if (aimed.Any && k.use) { main = false; rig.to[Main] = Reach(aimed.at, 1.1f); } } 
            }
            else
            {
                if (!Free(active) || Free(1 - active)) { } else active = 1 - active; if (k.swap && !was.swap && a.Survivor) active = 1 - active;
                bool reads = run != null && run.Reading != null && run.ReadFor > 0; if (reads && (press || fires)) { run.ReadFor = 0; press = fires = fire = false; k.use = false; }
                Find(from, Look, a); if (pointed) aimed = default; if (press && aimed.Any && act == DeskAct.None && !pointed) Begin();
                if (act != DeskAct.None) Work(dt, a); else Progress = -1; if (B.ProgressHand >= 0) Progress = B.Progress;
                if (pointed) main = k.fire || k.use && !Cursor; else if (a.Survivor) Handle(a, run, fires, fire, ref main, ref other, dt); else Hunt(a, fires, ref main, ref other, ref r, dt);
                // Without anything in particular in front, the key simply reaches out.
                if (k.use && act == DeskAct.None && !pointed && !aimed.Any && !Climbing) { int h = Free(Main) ? Main : Free(1 - Main) ? 1 - Main : -1; if (h >= 0) { if (h == 0) d.leftHand = true; else d.rightHand = true; } }
                // What is in a hand stays there until it is let go on purpose.
                for (int h = 0; h < 2; h++) if (!Free(h) && S.holdToGrip) rig.closed[h] = true;
                if (k.power && !pointed && a.Survivor && run != null) { if (Main == 1) r.rightStick = true; else r.leftStick = true; }
            }
            if (run == null && talks) { if (Main == 1) r.rightStick = true; else r.leftStick = true; }
            // the legs
            var w = new WalkInput { ahead = stands ? 0 : k.ahead, side = stands ? 0 : k.side, yaw = Arms.yaw + rig.yaw + d.lookX, pitch = Mathx.Clamp(rig.pitch + d.lookY, -1.35f, 1.35f), run = k.run, jump = !stands && k.jump, duck = !stands && low, crawl = !stands && prone }; bool walks = Math.Abs(w.ahead) + Math.Abs(w.side) > 0.1f; B.steps = w; d.ahead = w.ahead; d.side = w.side;
            WalkLocomotion legs = B.walk; if (legs != null) { legs.stoop = act != DeskAct.None && !Climbing && !Swims && legs.body.upright && legs.body.stand > 1 ? Stoop(legs) : 0; rig.pace = legs.velocity.FlatLength; rig.strides = legs.strides; rig.grounded = legs.Grounded; rig.eye = legs.Head.y - legs.feet.y; rig.crawls = legs.body.upright ? legs.eye < 0.75f : true; rig.swims = Swims; rig.beast = !legs.body.upright; }
            for (int h = 0; h < 2; h++) rig.shows[h] = Me != null && In && !Free(h) || h == Main && (!In || pointed || Cursor || k.power || a0 != null && a0.Infected && (k.second || B.Winding >= 0)) || band && h == 1 - Main;
            RigInput o = rig.Step(d, dt); for (int h = 0; h < 2; h++) B.idle[h] = !B.guided[h] && !rig.closed[h] && !(h == 0 ? d.leftHand : d.rightHand); o.leftTrigger = Main == 0 ? main : other; o.rightTrigger = Main == 1 ? main : other; o.leftHigh = Main == 0 && r.rightHigh; o.rightHigh = Main == 1 && r.rightHigh; o.leftStick = r.leftStick; o.rightStick = r.rightStick; o.menu = menu; was = keys; was.use = used; return o;
        }
        bool low, prone;
        /// <summary>For something near the floor one bends down, but no further than the arm needs.</summary>
        float Stoop(WalkLocomotion legs) { float flat = Vec3.FlatDistance(legs.feet, spot), arm = 1.05f, up = flat < arm ? (float)Math.Sqrt(arm * arm - flat * flat) : 0.1f; return Mathx.Clamp(spot.y - legs.feet.y + up, 0.55f, legs.body.stand); }

        // ---- what one looks at

        void Offer(ref Aimed best, ref float score, DeskAct act, int i, Vec3 p, float size, float far, float bonus, string verb, string name, bool able)
        {
            Vec3 e = Arms.head, d = p - e; float l = d.Length; if (Far(p) > far) return; float angle = l < 0.05f ? 0 : (float)Math.Acos(Mathx.Clamp(Vec3.Dot(d / l, Look), -1, 1)), off = Math.Max(0, angle - (float)Math.Atan2(size, Math.Max(l, 0.05f))); if (off > 0.2f) return;
            float s = off + angle * 0.15f + l * 0.05f - bonus; if (s >= score) return; if (l > 0.3f && g.place.world.SphereCast(e, p, 0, out Hit hit, ColliderFlags.Minor) && !(act != DeskAct.Take && hit.solid.device == i) && hit.distance < l - 0.24f && !(act == DeskAct.Take && Above(e, p))) return;
            score = s; best = new Aimed { act = act, index = i, at = p, verb = verb, name = name, able = able };
        }

        /// <summary>How far something is from the body: somebody who stands bends down for what is below, and that does not make it further away.</summary>
        float Far(Vec3 p) { Vec3 e = Arms.head; float t = B.pose.tall; if (t > 0.9f) e.y = Mathx.Clamp(p.y, e.y - t + 0.75f, e.y); return Vec3.Distance(p, e); }

        /// <summary>What lies on a table is often a little higher than the eyes: then it is enough to see over the edge what is right above it.</summary>
        bool Above(Vec3 e, Vec3 p) { CollisionWorld w = g.place.world; Vec3 top = p + Vec3.Up * 0.22f; return p.y > e.y - 0.1f && !w.SphereCast(p, top, 0, out _, ColliderFlags.Minor) && !w.SphereCast(e, top, 0, out _, ColliderFlags.Minor); }

        /// <summary>The thing in the middle of the picture that something can be done with.</summary>
        void Find(Vec3 e, Vec3 look, Actor a)
        {
            aimed = default; float score = 9; MatchState s = g.State; LevelDef l = g.place.level; Solo run = g.Run; bool full = !Free(0) && !Free(1);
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
            act = aimed.act; thing = aimed.index; spot = aimed.at; actFor = sendIn = 0; sent = false; hand = Free(Main) || act != DeskAct.Take && !Free(1 - Main) ? Main : 1 - Main; if (!aimed.able && act == DeskAct.Take) { g.screens.Say("Both hands are full. Put something down first.", 2.5f); act = DeskAct.None; return; }
            if (act == DeskAct.Slide) { DeviceNow n = g.State.devices[thing]; goal = n.value > 0.5f ? 0 : 1; first = g.place.panels[thing] != null ? g.place.panels[thing].center : Vec3.Zero; }
            if (act == DeskAct.Plug) { hand = Fitting(g.place.level.devices[thing]); if (hand < 0) { hand = Free(active) ? active : 1 - active; if (!B.Belt(hand, OnBelt(g.place.level.devices[thing]))) { act = DeskAct.None; return; } } active = hand; }
        }

        void Work(float dt, Actor a)
        {
            actFor += dt; sendIn -= dt; MatchState s = g.State; bool held = k.use, there = actFor > 0.12f, end = false; Vec3 at = spot; Progress = -1; bool device = act != DeskAct.Take && act != DeskAct.Rescue; DeviceNow n = device ? s.devices[thing] : null; DeviceDef d = device ? g.place.level.devices[thing] : null; if (Far(spot) > 2.3f) { Stop(); return; }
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
                case DeskAct.Rescue: Actor o = s.actors[thing]; spot = at = o.pose.Chest; Progress = o.rescue; end = !held || o.life != Life.Downed; rig.to[1 - hand] = Reach(at + Vec3.Up * 0.06f); B.guided[1 - hand] = true; break;
                case DeskAct.Refuse: if (there && !sent) { sent = true; if (d.kind != DeviceKind.Socket && d.kind != DeviceKind.CardReader) Send(CommandKind.Grip, hand, thing); } end = actFor > 0.3f; if (end) Send(CommandKind.Ungrip, hand, thing); break;
            }
            rig.to[hand] = Reach(at); B.guided[hand] = true; if (act == DeskAct.Take && sent && g.settings.holdToGrip) rig.closed[hand] = true; if (end) { float p = Progress; Stop(); Progress = p; }
        }
        void Hit(int i, Vec3 at, Actor a) { Send(CommandKind.Hit, hand, i, a.Infected ? 6 : g.place.level.devices[i].kind == DeviceKind.Pane ? 5 : 3.2f, at); B.Shake(hand, 0.7f, 0.05f); }

        // ---- what is in the hands

        float swing; int swings; bool struck; float swingIn, knocked;
        void Handle(Actor a, Solo run, bool fires, bool fire, ref bool main, ref bool other, float dt)
        {
            int h = active, i = Holding(h); knocked -= dt; if (k.slot > 0 && was.slot != k.slot && run != null) FromBelt(run, k.slot - 1); if (k.stow && !was.stow && run != null) { if (i >= 0) { if (!B.Belt(h, -1)) g.screens.Say(run.belt.Count >= run.Pockets ? "The belt is full." : "That does not fit on the belt.", 2.5f); } else if (run.belt.Count > 0) FromBelt(run, run.belt.Count - 1); return; }
            if (i >= 0 && act == DeskAct.None)
            {
                Item it = g.State.items[i]; if (k.drop && !was.drop) { Send(CommandKind.Drop, h, -1); return; } bool thrown = k.hurl && !was.hurl || fires && Thrown(it); if (thrown) { Throw(h); return; }
                if (it.active || Useless(it.kind)) return; if (h == Main) main = fire; else other = fire; return;
            }
            Swing(a, fires && act == DeskAct.None && Free(h), h, 1.15f, dt);
        }
        /// <summary>What flies when the button is pressed: what has been lit, and what is good for nothing else.</summary>
        static bool Thrown(Item it) => it.active && it.kind != ItemKind.MotionDetector || it.kind == ItemKind.Charge || it.kind == ItemKind.Bottle;
        static bool Useless(ItemKind i) => i < ItemKind.Decoy && i != ItemKind.None || i > ItemKind.Medkit && i != ItemKind.Serum;
        void Throw(int h) { Vec3 from = B.pose.Hand(h), to = Arms.head + Look * 9; Vec3 way = ((to - from).Normalized * 9 + Vec3.Up * 1.6f).ClampLength(11); Send(CommandKind.Throw, h, -1, 0, default, way); B.Shake(h, 0.4f, 0.04f); swing = 0.2f; swings = h; struck = true; }
        void FromBelt(Solo run, int place)
        {
            if (place >= run.belt.Count) return; int h = Free(active) ? active : Free(1 - active) ? 1 - active : -1; if (h < 0) { if (!B.Belt(active, -1)) { g.screens.Say("The belt and both hands are full.", 2.5f); return; } h = active; } if (B.Belt(h, place)) active = h;
        }

        /// <summary>A blow of the hand towards what one looks at.</summary>
        void Swing(Actor a, bool asked, int h, float far, float dt)
        {
            swingIn -= dt; if (asked && swingIn <= 0 && swing <= 0) { swing = 0.26f; swings = h; struck = false; swingIn = 0.4f; } if (swing <= 0) return; swing -= dt; h = swings; B.guided[h] = true; rig.quickly[h] = 34; Vec3 e = Arms.head; Vec3 aim = e + Look * far; if (a.Infected) { float best = 0.75f; foreach (Actor v in g.State.actors) if (v.Up && v.Survivor) { Vec3 to = v.pose.Chest - e; float l = to.Length; if (l > 2.2f || l < 0.01f) continue; float off = (float)Math.Acos(Mathx.Clamp(Vec3.Dot(to / l, Look), -1, 1)); if (off < best) { best = off; aim = v.pose.Chest; } } }
            if (swing > 0.18f) { rig.to[h] = Reach(e + Look * 0.2f + World(Quat.FromYaw(rig.yaw) * new Vec3(h == 0 ? -0.3f : 0.3f, 0.05f, 0)), far); return; } rig.to[h] = Reach(aim, far); if (struck || swing > 0.12f) return; struck = true; hand = h;
            if (!g.place.world.SphereCast(e, e + Look * 1.5f, 0.05f, out Hit w, ColliderFlags.Minor)) return; if (w.solid.device >= 0 && w.solid.device < g.State.devices.Length) Hit(w.solid.device, w.position, a); else if (a.Survivor && knocked <= 0) { knocked = 0.7f; Send(CommandKind.Knock, h, -1); }
        }

        /// <summary>A creature: the left button strikes, the right one winds up what it does best.</summary>
        void Hunt(Actor a, bool fires, ref bool main, ref bool other, ref RigInput r, float dt) { main = k.second; other = k.swap; r.rightHigh = k.power; Swing(a, fires && act == DeskAct.None, Main, 1.2f, dt); }
    }
}
