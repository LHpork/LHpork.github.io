using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>A body as it is to be drawn: its bones, its clothes, its face.</summary>
    public sealed class Figure
    {
        public int index; public Creature kind; public BodyRig rig; public Pose pose; public BodyLook look; public bool shown, own; public string name = "";
        public Cosmetics.Outfit fit; public Vec3 suit, trim, glow, gloveL, gloveR, skin = Vec3.One; /// <summary>0..1: how far the growth has spread over the suit; how solid the body is (people who come too close fade); how loud it speaks.</summary>
        public float infected, solid = 1, talk; /// <summary>Where it is torn: places on the resting skin, and how large. The first eight count.</summary>
        public readonly Vec4[] wounds = new Vec4[8]; int wound; public Vec4 smeared; /// <summary>Blood on the hands: whose, and how much of it.</summary>
        public float bloody; public Creature whose; internal Vec3 push; internal float flinch; internal Maim shown_; internal byte variant; public uint rare => dressed <= 2 ? dressed : 0;
        public void Clear() { Array.Clear(wounds, 0, wounds.Length); wound = 0; shown_ = 0; bloody = 0; flinch = 0; }
        public void Tear(Vec3 rest, float size) { int k = -1; for (int i = 0; i < wounds.Length; i++) { Vec4 w = wounds[i]; if (w.w > 0 && Vec3.Distance(new Vec3(w.x, w.y, w.z), rest) < w.w * 0.8f) { k = i; size = Math.Min(w.w + size * 0.35f, 0.3f); rest = new Vec3(w.x, w.y, w.z); break; } } if (k < 0) { k = wound; wound = (wound + 1) % wounds.Length; } wounds[k] = new Vec4(rest.x, rest.y, rest.z, size); }
        internal uint dressed = uint.MaxValue; internal int dressed2 = -1; internal Creature dressedAs; internal float hurt; /// <summary>1 when struck just now, fading.</summary>
        public float hurtNow => Mathx.Clamp01(hurt / 0.6f);
        public void Dress(uint look, ushort head, ushort back) { int b = head << 16 | back; if (look == dressed && b == dressed2) return; dressed = look; dressed2 = b; fit = Cosmetics.Outfit.From(look, head, back); suit = ThingShow.Linear(Cosmetics.Get(LookSlot.Suit, fit.suit).color); trim = ThingShow.Linear(Cosmetics.Get(LookSlot.Trim, fit.trim).color); glow = ThingShow.Linear(Cosmetics.Get(LookSlot.Glow, fit.glow).color); skin = fit.skin == 0 ? Vec3.One : ThingShow.Linear(Cosmetics.Get(LookSlot.Skin, fit.skin).color) * 1.7f; gloveL = ThingShow.Linear(Cosmetics.Glove(fit.gloves, 0)); gloveR = ThingShow.Linear(Cosmetics.Glove(fit.gloves, 1)); }
    }

    /// <summary>Everybody who can be seen, in the lobby and in a match, and the double that shows one's own suit in the issue room.</summary>
    public sealed partial class Cast
    {
        public const int Double = MatchState.Actors; public readonly Figure[] all = new Figure[MatchState.Actors + 1]; readonly Func<Creature, Bone[]> bones; MatchWorld place; float time; public readonly Gaze gaze = new Gaze();
        public Cast(Func<Creature, Bone[]> bones) { this.bones = bones; for (int i = 0; i < all.Length; i++) all[i] = new Figure { index = i }; }
        public void Enter(MatchWorld w) { place = w; gaze.Enter(w); foreach (Figure f in all) { f.shown = false; f.rig = null; } }

        Figure Show(int i, Creature k, in Pose p) { Figure f = all[i]; if (f.rig == null || f.kind != k) { f.kind = k; f.rig = new BodyRig(bones(k), k) { floor = Floor, reach = Reach }; } if (!f.shown) f.rig.Reset(); if (!f.shown || f.dressedAs != k) { f.dressedAs = k; f.Clear(); } f.shown = true; f.pose = p; return f; }
        float Floor(Vec3 p, float down) => place != null && place.world.Raycast(p, p + Vec3.Down * down, out Hit h, ColliderFlags.Minor) ? h.position.y : float.NaN;

        /// <summary>As far as something thick gets on the way from one place to another.</summary>
        Vec3 Reach(Vec3 from, Vec3 to, float r) => place != null && place.world.SphereCast(from, to, r, out Hit h, ColliderFlags.Minor) ? h.position : to;

        /// <param name="talk">How loudly each seat speaks at the moment.</param>
        /// <param name="space">Teammates who come nearer than this fade away, so that nobody can stand inside another's face.</param>
        public void Match(MatchState s, int me, in Pose mine, float fear, float[] talk, float space, float dt)
        {
            time += dt; all[Double].shown = false; gaze.Pass(dt); foreach (Actor a in s.actors)
            {
                Figure f = all[a.index]; if (!a.InPlay) { f.shown = false; continue; } bool own = a.index == me; f = Show(a.index, a.life == Life.Turning ? Creature.None : a.creature, own ? mine : a.pose); f.rig.size = a.Size; f.own = own; f.name = a.name; f.Dress(a.look, a.lookHead, a.lookBack); if (!own && s.phase == MatchPhase.Results && s.mode == GameMode.HideSeek && a.Up && (s.finished > 0 ? a.Survivor : a.Infected)) Glad(ref f.pose, f.fit.victory, time + a.index * 0.37f); f.hurt = Math.Max(0, f.hurt - dt); float t = a.index < talk.Length ? talk[a.index] : 0; f.talk += (t - f.talk) * Mathx.Clamp01(dt * 18);
                f.infected = a.life == Life.Turning ? Mathx.Clamp01(1 - a.timer / 5 * 0.7f) : a.creature != Creature.None ? 1 : a.infection * 0.6f; float scared = a.Survivor ? Mathx.Clamp01((60 - a.health) / 60 + (a.life == Life.Downed ? 0.6f : 0)) : 0; foreach (Actor o in s.actors) if (o != a && o.InPlay && o.Known && a.Survivor) { float x = Vec3.Distance(o.pose.head, a.pose.head); if (x < 9) scared = Math.Max(scared, 1 - x / 9); } bool looks = gaze.Look(a, s.actors, talk, dt, out Vec3 to);
                f.look = new BodyLook { kind = f.kind, life = a.life, act = a.act, actTime = a.actTime, actLength = a.actLength, maim = a.Infected ? a.maim : 0, variant = a.variant, fury = a.fury, push = f.push, flinch = f.flinch * f.flinch, dies = a.life == Life.Dying && !own, dead = Math.Max(0, Outbreak.Simulation.Match.CorpseTime - a.timer), infection = a.infection, turning = a.life == Life.Turning ? 5 - a.timer : -1, holdsLeft = a.item0 >= 0, holdsRight = a.item1 >= 0, stun = a.act == Act.Stunned ? 1 : 0, talk = f.talk, fear = own ? fear : scared, hurt = f.hurt, lookAt = to, looks = looks, turns = !own && !a.connected && (a.act == Act.None || a.act == Act.Feeding) }; Damaged(f, a, dt); f.rig.Update(f.pose, f.look, dt); if (f.rig.Thud()) fell(f.rig.place[f.rig.Index("chest")], f.kind);
                Actor I = me >= 0 ? s.actors[me] : null; f.solid = own || I == null || a.Known != I.Known || s.phase == MatchPhase.Results ? 1 : Near(a.pose.head, mine.head, space); if (a.life == Life.Dying) f.solid = Math.Min(f.solid, Mathx.Clamp01((a.timer - (s.mode >= GameMode.Story && s.mode != GameMode.HideSeek ? 0 : Outbreak.Simulation.Match.CorpseTime - Outbreak.Simulation.Match.ReformTime)) / 1.6f));
            }
        }
        /// <summary>The mirror in the issue room shows this one: whoever chooses a gesture sees it.</summary>
        public bool shows;
        /// <summary>How the winners of hide and seek are pleased. Only for others to see: nobody's own hands or head are ever moved.</summary>
        public static void Glad(ref Pose p, int how, float t)
        {
            float yaw = p.headRot.Yaw, up = 0; float S(float x) => Mathx.Sin(x); Vec3 l = new Vec3(-0.25f, -0.45f, 0.2f), r = new Vec3(0.25f, -0.45f, 0.2f), look = new Vec3(0, 0, 1); switch (how)
            {
                case 0: r = new Vec3(0.34f + 0.12f * S(t * 9), 0.18f, 0.18f); break; case 1: up = Math.Abs(S(t * 5)) * 0.16f; l = new Vec3(-0.3f, 0.3f, 0.08f); r = new Vec3(0.3f, 0.3f, 0.08f); break;
                case 2: float b = Mathx.Smooth(Mathx.Clamp01(S(t * 1.8f) * 1.6f)); up = -0.28f * b; look = new Vec3(0, -0.9f * b, 1); r = new Vec3(0.1f, -0.42f, 0.26f); l = new Vec3(-0.5f, -0.3f + 0.1f * b, -0.12f * b); break;
                case 3: up = 0.03f * Math.Abs(S(t * 7)); l = new Vec3(-0.15f, -0.2f, 0.24f + 0.26f * Math.Max(0, S(t * 8))); r = new Vec3(0.15f, -0.2f, 0.24f + 0.26f * Math.Max(0, -S(t * 8))); break;
                case 4: up = 0.05f * S(t * 10); look = new Vec3(0, -0.3f * S(t * 10), 1); float f = 0.13f * S(t * 10); l = new Vec3(-0.36f - Math.Abs(f), -0.32f + f, 0); r = new Vec3(0.36f + Math.Abs(f), -0.32f + f, 0); break;
                case 5: float k = (float)Math.Floor(t * 2.2f) % 4; l = k < 2 ? new Vec3(-0.32f, 0.05f, 0.25f) : new Vec3(-0.32f, -0.45f, 0.25f); r = k == 1 || k == 2 ? new Vec3(0.32f, 0.05f, 0.25f) : new Vec3(0.32f, -0.45f, 0.25f); look = new Vec3(k < 2 ? 0.5f : -0.5f, 0, 1); break;
                case 6: yaw += t * 5; l = new Vec3(-0.12f, 0.34f, 0.05f); r = new Vec3(0.12f, 0.34f, 0.05f); break; default: float o = Mathx.Clamp01(S(t * 2) * 2 + 0.4f); look = new Vec3(0.15f * S(t * 23) * o, 0.55f * o, 1); l = new Vec3(-0.3f - 0.22f * o, -0.35f + 0.3f * o, 0.22f); r = new Vec3(0.3f + 0.22f * o, -0.35f + 0.3f * o, 0.22f); break;
            }
            Quat q = Quat.FromYaw(yaw); p.head += Vec3.Up * up; p.headRot = Quat.Look(q * look.Normalized, Vec3.Up); p.left = p.head + q * l; p.right = p.head + q * r; p.leftRot = Quat.Look(q * (l.y > 0 ? new Vec3(0, 1, 0.3f).Normalized : Vec3.Forward), Vec3.Up); p.rightRot = Quat.Look(q * (r.y > 0 ? new Vec3(0, 1, 0.3f).Normalized : Vec3.Forward), Vec3.Up);
        }

        /// <summary>A dead one has hit the floor.</summary>
        public Action<Vec3, Creature> fell = (at, c) => { }; /// <summary>Whether wounds are to be seen at all.</summary>
        public bool gore = true;
        /// <summary>Damage that everybody knows of has its fixed place; the rest is where the blows were.</summary>
        void Damaged(Figure f, Actor a, float dt)
        {
            f.flinch = Math.Max(0, f.flinch - dt * 3.6f); f.bloody = Math.Max(0, f.bloody - dt * 0.006f); if (a.act == Act.Stunned && a.actAim.SqrLength > 0.1f) f.push = a.actAim.Flat.Normalized; if (!a.Infected || a.maim == f.shown_) return; if (a.maim == 0) { f.Clear(); return; } float big = a.creature == Creature.Brute || a.creature == Creature.Warden ? 1.5f : a.creature == Creature.Origin ? 4 : 1;
            foreach (Maim m in kinds) if ((a.maim & m) != 0 && (f.shown_ & m) == 0) f.Tear(f.rig.RestOf(m), (m == Maim.Ragged ? 0.15f : m == Maim.Torn ? 0.12f : m == Maim.LostLeft || m == Maim.LostRight ? 0.09f : m == Maim.HurtHead ? 0.055f : 0.07f) * big); f.shown_ = a.maim;
        }
        static readonly Maim[] kinds = { Maim.HurtLeft, Maim.HurtRight, Maim.HurtLegs, Maim.HurtHead, Maim.Torn, Maim.Ragged, Maim.LostLeft, Maim.LostRight };
        static float Near(Vec3 a, Vec3 b, float space) => space < 0.05f ? 1 : Mathx.Smooth(Mathx.Clamp01((Vec3.Distance(a, b) - space * 0.6f) / (space * 0.5f)));

        /// <summary>The holding area. Whoever has a seat and has been heard from stands about.</summary>
        public void Lobby(ClientSession c, in Pose mine, uint look, ushort head, ushort back, float[] talk, float space, float dt)
        {
            time += dt; int me = c?.Seat ?? 0; for (int i = 0; i < MatchState.Players; i++)
            {
                bool own = i == me || c == null && i == 0; Seat s = c?.Lobby.seats[i]; if (!own && (s == null || !s.taken || !s.connected || !c.Here(i))) { all[i].shown = false; continue; } Figure f = Show(i, Creature.None, own ? mine : c.PoseOf(i)); f.own = own; f.name = s?.name ?? ""; if (own) f.Dress(look, head, back); else f.Dress(s.look, s.lookHead, s.lookBack); f.infected = 0; f.talk += (talk[i] - f.talk) * Mathx.Clamp01(dt * 18); f.solid = own ? 1 : Near(f.pose.head, mine.head, space);
                f.look = new BodyLook { talk = f.talk, life = Life.Active, turning = -1, lookAt = own ? default : mine.head, looks = !own && Vec3.Distance(f.pose.head, mine.head) < 5 }; f.rig.Update(f.pose, f.look, dt);
            }
            for (int i = MatchState.Players; i < MatchState.Actors; i++) all[i].shown = false; Figure m = all[Double]; Spot at = null; if (place != null) foreach (Spot s in place.level.Spots(SpotKind.Vantage, "mirror")) at = s; if (at == null) { m.shown = false; return; }
            Vec3 to = mine.head - at.position; float yaw = Vec3.Distance(mine.head, at.position) < 6 ? (float)Math.Atan2(to.x, to.z) : at.yaw, turn = m.shown ? m.pose.headRot.Yaw : at.yaw; turn += Mathx.Clamp(Mathx.WrapAngle(yaw - turn), -dt, dt); Pose p = Pose.At(at.position + Vec3.Up * (1.02f + 0.01f * Mathx.Sin(time * 1.3f)), turn); Quat q = Quat.FromYaw(turn); p.left = p.head + q * new Vec3(-0.36f, -0.3f + 0.05f * Mathx.Sin(time * 0.8f), 0.18f); p.right = p.head + q * new Vec3(0.36f, -0.22f + 0.1f * Mathx.Sin(time * 0.55f + 1), 0.22f);
            if (shows) Glad(ref p, Cosmetics.Outfit.From(look, head, back).victory, time); m = Show(Double, Creature.None, p); m.own = false; m.Dress(look, head, back); m.infected = 0; m.look = new BodyLook { life = Life.Active, turning = -1, lookAt = mine.head, looks = true }; m.rig.Update(p, m.look, dt);
        }
        static float Loud(in GameEvent e) => e.kind switch { EventKind.Slam => 1, EventKind.Scream => 1, EventKind.DoorBroken => 1, EventKind.GlassBroken => 1, EventKind.FlashBang => 1, EventKind.ChargeCrash => 1, EventKind.Shot => 0.9f, EventKind.DoorHit => 0.8f, EventKind.ItemLanded => Mathx.Clamp01(e.value / 6), EventKind.ArcFired => 0.8f, EventKind.LeverPulled => 0.5f, EventKind.DeviceUsed => 0.3f, EventKind.DecoyBeep => 0.8f, _ => 0 };
        public void Event(in GameEvent e)
        {
            float loud = Loud(e); if (loud > 0.15f) gaze.Hear(e.position, loud);
            if (e.kind == EventKind.Wounded && e.actor >= 0 && e.actor < MatchState.Actors) { Figure v = all[e.actor], by = e.target >= 0 && e.target < MatchState.Actors ? all[e.target] : null; Harm harm = (Harm)(e.extra >> 4); if (v.shown && v.rig != null && v.kind != Creature.None) { v.push = by != null && by.shown ? (v.pose.head - by.pose.head).Flat.Normalized : v.pose.headRot.Forward.Flat * -1; v.flinch = Math.Min(1, v.flinch * 0.5f + e.value / 34); v.hurt = Math.Max(v.hurt, Math.Min(0.35f, e.value / 60)); if (e.value > 6 && harm != Harm.Shock && harm != Harm.Pulse && harm != Harm.Chem) v.Tear(v.rig.ToRest(e.position, (HitZone)(e.extra & 15)), (0.035f + 0.075f * Mathx.Clamp01(e.value / 60)) * ((HitZone)(e.extra & 15) == HitZone.Head ? 0.65f : 1) * (v.kind == Creature.Brute || v.kind == Creature.Warden ? 1.35f : v.kind == Creature.Origin ? 4 : 1)); if (by != null && by.kind == Creature.None && harm <= Harm.Edge) { by.bloody = Math.Min(1, by.bloody + 0.12f + e.value / 160); by.whose = v.kind; } } return; }
            if (e.kind == EventKind.Hurt && e.actor >= 0 && e.actor < MatchState.Actors) { Figure v = all[e.actor]; if (v.kind == Creature.None) { v.bloody = Math.Min(1, v.bloody + e.value / 130); v.whose = Creature.None; if (v.shown && v.rig != null && e.value > 4) { Figure by = e.target >= 0 && e.target < MatchState.Actors ? all[e.target] : null; Vec3 side = by != null && by.shown ? (by.pose.head - v.pose.head).Flat.Normalized : v.pose.headRot.Forward; v.Tear(v.rig.ToRest(v.pose.Chest + side * 0.17f + Vec3.Up * (0.16f * (e.value % 3 - 1)), HitZone.Body), 0.05f + e.value / 500); } } }
            if (e.kind == EventKind.Bandaged && e.actor >= 0 && e.actor < MatchState.Actors) { int w = e.target >= 0 && e.target < MatchState.Actors ? e.target : e.actor; all[w].Clear(); }
            if (e.kind == EventKind.Hurt && e.actor >= 0 && e.actor < all.Length) all[e.actor].hurt = 0.6f; if (e.kind == EventKind.Strike && e.target >= 0 && e.target < all.Length) all[e.target].hurt = 0.5f;
        }

        /// <summary>What is long does not go into the wall: it is pushed back through the hand until its end only touches.</summary>
        public static Vec3 Clear(MatchWorld w, Vec3 hand, Vec3 at, Quat q, Vec3 tip) { Vec3 end = at + q * tip, way = end - hand; float l = way.Length; if (l < 0.12f || !w.world.SphereCast(hand, end, 0.02f, out Hit h, ColliderFlags.Minor)) return at; return at - way * (Math.Max(0, l - Vec3.Distance(hand, h.position)) / l); }

        float[] stood = new float[0], stir = new float[0]; float then;       // cloth goes on swaying after it was moved, and gives somebody away
        /// <summary>Every machine and everything that lies about or is carried, in the rooms that can be seen.</summary>
        public void Things(MatchWorld w, MatchState s, int me, in Pose mine, Func<int, bool> seen, List<Part> into, PlayerBody body = null)
        {
            into.Clear(); if (w == null || s == null) return; if (stood.Length != s.devices.Length) { stood = new float[s.devices.Length]; stir = new float[s.devices.Length]; for (int i = 0; i < stood.Length; i++) stood[i] = s.devices[i].value; } float dt = Mathx.Clamp(time - then, 0, 0.1f); then = time; for (int i = 0; i < stood.Length; i++) { float v = s.devices[i].value; stir[i] = Math.Min(1, stir[i] * (float)Math.Exp(-dt * 0.45f) + Math.Abs(v - stood[i]) * 2); stood[i] = v; }
            for (int i = 0; i < w.level.devices.Count && i < s.devices.Length; i++) { DeviceDef d = w.level.devices[i]; if (d.kind == DeviceKind.Terminal || !(d.room < 0 || seen(d.room) || d.room2 >= 0 && seen(d.room2))) continue; ThingShow.Device(w.level, s, i, w.panels[i]?.center ?? d.position, time, into, stir[i]); }
            foreach (Item it in s.items)
            {
                if (it.kind == ItemKind.None || it.where == ItemWhere.Gone) continue; Vec3 at = it.position; Quat q = it.rotation; if (it.where == ItemWhere.Held && it.holder >= 0) { Pose h = it.holder == me ? mine : s.actors[it.holder].pose; if (!s.actors[it.holder].InPlay) continue; ThingShow.InHand(it.kind, it.hand, out Vec3 lp, out Quat lq); q = body != null && it.holder == me ? body.Drawn_(it.hand) : h.HandRot(it.hand); at = h.Hand(it.hand) + q * lp; q = q * lq; if (Weapon.Of(it.kind) != null) at = Clear(w, h.Hand(it.hand), at, q, ThingShow.Tip(it.kind)); } Room r = w.level.RoomAt(at); if (r != null && !seen(r.id)) continue; into.Add(new Part(it.Open && Weapon.Is(it.kind) ? ThingOpen(it.kind) : ThingMesh(it.kind), at, q, ThingShow.ItemLamp(it, time)));
                if (it.kind == ItemKind.BoltGun) for (int b = 0; b < it.charge && b < 2; b++) into.Add(new Part("BoltsOne", at + q * new Vec3(b == 0 ? -0.018f : 0.018f, 0.085f, 0.17f), q));
            }
            foreach (Actor a in s.actors)
            {   // what hangs at the hips
                if (!a.used || !a.InPlay || !a.Survivor || a.hip[0].kind == ItemKind.None && a.hip[1].kind == ItemKind.None) continue; Pose p = a.index == me ? mine : a.pose; Room r = w.level.RoomAt(p.head); if (r != null && !seen(r.id)) continue; Quat f = Quat.FromYaw(p.headRot.Yaw);
                for (int i = 0; i < 2; i++) { ItemKind k = a.hip[i].kind; if (k == ItemKind.None) continue; Weapon g = Weapon.Of(k); into.Add(new Part(ThingMesh(k), p.head + f * new Vec3(i == 0 ? -0.24f : 0.24f, g.Fires ? -0.5f : -0.44f, -0.02f), f * Quat.AxisAngle(Vec3.Right, g.Fires ? 1.35f : 2.9f))); }
            }
            Wands(w, s, me, mine, seen, into, body, dt);
        }
        static readonly string[] names = Enum.GetNames(typeof(ItemKind)); static readonly string[] opened = Array.ConvertAll(names, n => n + "Open"); static string ThingOpen(ItemKind k) => k == ItemKind.Pulser ? names[(int)k] : opened[(int)k]; static string ThingMesh(ItemKind k) => names[(int)k];
    }
}
