using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// The player as a mage: which spell lies ready, when the wand comes out, where it points while it gathers, and what of a match is written into the
    /// grimoire. It only asks; the host decides, and everything that is shown here follows from what the host says.
    /// </summary>
    public sealed class Mage
    {
        readonly Game g; public Mage(Game g) { this.g = g; } Grimoire B => g.book; Actor Me => g.Me; PlayerBody Body => g.body;
        /// <summary>There is magic where the player is now, and they can use it.</summary>
        public bool Can => g.InMatch && g.Client.Rules.magic && !g.Seeks && Me != null && Me.Survivor && Me.Up && g.State.phase != MatchPhase.Results;
        public bool Out => Can && Me.wand > 0; public int Hand => Me != null ? Me.wand - 1 : -1; public ArtInfo Ready => Draws ? held >= 0 ? ArtInfo.Of(held) : drawing && guess >= 0 ? ArtInfo.Of(guess) : null : B.Ready >= 0 ? ArtInfo.Of(B.Ready) : null;
        /// <summary>When each spell can be cast again, as far as this player can know.</summary>
        readonly float[] rests = new float[ArtInfo.Count], whole = new float[ArtInfo.Count]; public float Rest(int art) => Math.Max(0, rests[art]); public float RestPart(int art) => whole[art] > 0 ? Mathx.Clamp01(rests[art] / whole[art]) : 0;
        /// <summary>Mana between two words of the host.</summary>
        public float Mana { get; private set; } public float ManaMost => Me != null && Me.used ? ArtInfo.Mana(Me.mage) : ArtInfo.Mana(B.Level);
        /// <summary>The wheel is open; over: the place it points at, or -1.</summary>
        public bool wheel; public int over = -1; public float wheelFor; /// <summary>For the screens: what has just happened.</summary>
        public float levelFor, unlockFor, reactFor; public int levelNow; public bool rankNow; public Reaction react; public readonly Queue<int> unlocked = new Queue<int>(); public float gained; public float gainedFor;
        float aimIn, toldIn, sentFor; MatchState was; readonly HashSet<int> used = new HashSet<int>(); readonly float[] practised = new float[ArtInfo.Count];

        public void Update(float dt)
        {
            g.AskBook(); g.shelf.Update(dt); toldIn -= dt; sentFor -= dt; levelFor -= dt; reactFor -= dt; gainedFor -= dt; if (gainedFor <= 0) gained = 0; if (unlockFor > 0 && (unlockFor -= dt) <= 0 && unlocked.Count > 0) unlocked.Dequeue(); if (unlockFor <= 0 && unlocked.Count > 0 && levelFor <= 0) { unlockFor = 4; g.sound.Flat("art_unlock", 0.7f, 1, 0, Bus.Interface); }
            if (was != g.State) { was = g.State; Array.Clear(rests, 0, rests.Length); wheel = false; Mana = ManaMost; } Actor a = Me; float quick = a != null && (a.guise & Guise.God) != 0 ? 1.6f : 1; for (int i = 0; i < rests.Length; i++) if (rests[i] > 0) rests[i] -= dt * quick; if (a != null && a.used) { Mana += ArtInfo.Regain(a.mage) * (quick > 1 ? 3 : 1) * dt; if (Math.Abs(Mana - a.mana) > 12 || a.mana < Mana - 5) Mana += (a.mana - Mana) * Math.Min(1, dt * 12); Mana = Mathx.Clamp(Mana, 0, ManaMost); }
            if (g.InMatch && a != null && a.used && g.Client.Rules.magic && !g.Seeks) { int more = B.Book(g.State.seed, a.artBase, a.lore); if (more > 0) { gained += more; gainedFor = 2.5f; g.shelf.dirty = true; } } else if (!g.InMatch && g.Client != null && g.Client.me.arts != B.xp) g.Changed();
            if (!Can) { wheel = false; Scrub(); held = -1; return; } Sign(dt); wheelFor = wheel ? wheelFor + dt : 0;
            // while the wand gathers, and while something streams out of it, the host is told where it points
            bool aims = a.weaving != 0 || Streams(a); if (aims && a.wand > 0 && (aimIn -= dt) <= 0) { aimIn = 0.07f; (Vec3 from, Vec3 dir) = Point(a.wand - 1); g.Client.Send(new Command { kind = CommandKind.ArtAim, hand = a.wand - 1, target = -1, position = from, direction = dir }); }
        }
        bool Streams(Actor a) { foreach (Weave w in g.State.weaves) if (w.On && w.owner == a.index && ArtInfo.Of(w.Art).stream) return true; return false; }

        public static Vec3 Tip(Vec3 hand, Quat turn) => hand + turn * new Vec3(0, 0.03f, 0.34f);
        /// <summary>From where and whither. At a desk the spell goes to where the middle of the picture is.</summary>
        public (Vec3, Vec3) Point(int h) { Pose p = Body.pose; Vec3 from = Tip(p.Hand(h), p.HandRot(h)); if (g.desk != null) { Vec3 to = g.desk.Sight; from = Tip(p.Hand(h), Quat.Look((to - p.Hand(h)).Normalized, Vec3.Up)); return (from, (to - from).Normalized); } return (from, p.HandRot(h).Forward); }

        /// <summary>Casts what lies ready, or a certain spell. The wand comes by itself.</summary>
        public bool Cast(int hand, int art = -1)
        {
            if (!Can || Me.weaving != 0 || sentFor > 0) return false; if (art < 0) art = B.Ready; if (art < 0) { Tell("No spell lies ready. Open your spellbook."); return false; } ArtInfo k = ArtInfo.Of(art); if (Rest(art) > 0.05f) { Tell(k.name + ": " + (int)Math.Ceiling(Rest(art)) + " s"); return false; } if (Mana + 1 < k.mana) { Tell("Not enough mana for " + k.name + "."); g.sound.Flat("art_empty", 0.5f, 1, 0, Bus.Interface); return false; }
            if (Me.wand > 0) hand = Me.wand - 1; if (Draws) held = -1; (Vec3 from, Vec3 dir) = Point(hand); sentFor = 0.15f; g.Client.Send(new Command { kind = CommandKind.Art, hand = hand, target = art, position = from, direction = dir }); return true;
        }
        public void Draw(int hand) { if (Can) g.Client.Send(new Command { kind = CommandKind.Wand, hand = hand, target = 1 }); } public void Away() { if (Me != null && Me.wand > 0) g.Client.Send(new Command { kind = CommandKind.Wand, hand = Me.wand - 1, target = 2 }); }

        // ---- signs in the air

        /// <summary>Spells are drawn. held: the one whose sign is finished and waits for the trigger, or -1. guess: what the stroke looks like so far.</summary>
        public bool Draws => g.settings.signs; public bool Desk => g.desk != null; public bool drawing; public int held = -1, guess = -1, made = -1; public float heldFor, madeFor = 9, failedFor = 9;
        /// <summary>The stroke, on a plane before the player; where that plane is; and the same points in the room.</summary>
        public readonly List<float> px = new List<float>(), py = new List<float>(); public readonly List<Vec3> ink = new List<Vec3>(); public Vec3 at, right, up; public float long_; float guessIn; bool flat;
        public void Begin() { if (!Out || drawing || Me.weaving != 0) return; drawing = true; held = guess = made = -1; madeFor = failedFor = 9; px.Clear(); py.Clear(); ink.Clear(); long_ = 0; guessIn = 0.25f; flat = g.desk != null; if (flat) Plane(); else { at = Body.pose.head; Quat q = Quat.FromYaw(Body.pose.headRot.Yaw); right = q.Right; up = Vec3.Up; } Tells(3); g.sound.Flat("art_turn", 0.35f, 0.8f, 0, Bus.Interface); }
        /// <summary>At a desk the plane stands across the view: one is half of the height of the picture.</summary>
        void Plane() { Pose p = Body.pose; float h = Away_ * (float)Math.Tan(g.settings.field * 0.5f * Mathx.Deg); at = p.head + p.headRot.Forward * Away_; right = p.headRot.Right * h; up = p.headRot.Up * h; for (int i = 0; i < ink.Count; i++) ink[i] = at + right * px[i] + up * py[i]; }
        public const float Away_ = 0.56f; public (float x, float y) Pen => px.Count > 0 ? (px[px.Count - 1], py[py.Count - 1]) : (0, 0);
        /// <summary>With a headset: the tip of the wand is here now.</summary>
        public void Trace(Vec3 tip) { Vec3 v = tip - Body.pose.head; Dab(Vec3.Dot(v, right), v.y, tip, 0.006f); }
        /// <summary>At a desk: the pen is here now.</summary>
        public void Trace(float x, float y) { Plane(); Dab(x, y, at + right * x + up * y, 0.012f); }
        void Dab(float x, float y, Vec3 room, float least)
        {
            if (!drawing) return; if (px.Count > 0) { (float a, float b) = Pen; float d = (float)Math.Sqrt((x - a) * (x - a) + (y - b) * (y - b)); if (d < least) return; long_ += d; if (Hand >= 0 && (int)(long_ * 14) != (int)((long_ - d) * 14)) Body.Shake(Hand, 0.12f, 0.01f); } if (px.Count >= 400) for (int i = px.Count - 2; i > 0; i -= 2) { px.RemoveAt(i); py.RemoveAt(i); ink.RemoveAt(i); } px.Add(x); py.Add(y); ink.Add(room);
        }
        /// <summary>The stroke is done. What it means is made ready; what needs no aim happens at once.</summary>
        public void Finish()
        {
            if (!drawing) return; drawing = false; if (long_ < (flat ? 0.14f : 0.09f)) { Tells(5); Tell(flat ? "Hold the button down and draw the sign of a spell." : "Hold the trigger and draw the sign of a spell in the air."); return; }
            int art = Signs.Read(px, py, B.Has, false, out _, out int other); if (other >= 0) { ArtInfo o = ArtInfo.Of(other); Lost(o.name + " is not yours yet. Magic level " + o.level + "."); return; } if (art < 0) { Lost("That sign means nothing."); return; } ArtInfo k = ArtInfo.Of(art); if (Rest(art) > 0.05f) { Lost(k.name + ": " + (int)Math.Ceiling(Rest(art)) + " s"); return; } if (Mana + 1 < k.mana) { Lost("Not enough mana for " + k.name + "."); return; }
            made = art; madeFor = 0; g.sound.Flat("gather_" + k.element.ToString().ToLowerInvariant(), 0.5f, 1.25f, 0, Bus.Effects); Body.Shake(Hand, 0.7f, 0.09f); if (k.Kind && k.reach <= 0) { Tells(5); Cast(Hand, art); return; } held = art; heldFor = 0; Tells(4);
        }
        void Lost(string why) { toldIn = 0; Tell(why); made = -1; failedFor = 0; Tells(5); g.sound.Flat("art_empty", 0.5f, 1, 0, Bus.Interface); Body.Shake(Hand, 0.3f, 0.03f); }
        /// <summary>Throws the held spell. Lets it go unused; gives up a stroke.</summary>
        public void Loose() { if (held >= 0) Cast(Hand, held); } public void Scrub() { if (!drawing && held < 0) return; drawing = false; held = -1; Tells(5); }
        void Tells(int what) { if (Me != null && Me.wand > 0) g.Client.Send(new Command { kind = CommandKind.Wand, hand = Me.wand - 1, target = what }); }
        void Sign(float dt)
        {
            madeFor += dt; failedFor += dt; if (!Out || !Draws || Me.weaving != 0) { if (Me.weaving == 0 || drawing) Scrub(); return; } if (held >= 0 && (heldFor += dt) > 20) Scrub(); if (drawing && flat) Plane(); if (drawing && (guessIn -= dt) <= 0) { guessIn = 0.15f; guess = px.Count > 5 && long_ > (flat ? 0.3f : 0.15f) ? Signs.Read(px, py, B.Has, true, out _, out int _) : -1; }
        }

        public void Choose(int place) { if (place < 0 || place >= ArtInfo.Slots || B.At(place) < 0) return; if (B.slot != place) { B.slot = (byte)place; g.shelf.dirty = true; g.sound.Flat("art_turn", 0.45f, 1 + place * 0.03f, 0, Bus.Interface); if (Hand >= 0) Body.Shake(Hand, 0.25f, 0.02f); } }
        public void Step(int by) { for (int i = 1, p = B.slot; i <= ArtInfo.Slots; i++) { p = (p + by + ArtInfo.Slots) % ArtInfo.Slots; if (B.At(p) >= 0) { Choose(p); return; } } }
        /// <summary>Opens the wheel; lets it go over what it points at. x, y: to the right and up, 0 to 1.</summary>
        public void Open() { if (!Can || wheel) return; wheel = true; over = -1; wheelFor = 0; g.sound.Flat("ui_open", 0.4f, 1.2f, 0, Bus.Interface); }
        public void Turn(float x, float y) { int o = x * x + y * y < 0.1f ? -1 : (int)Math.Round((float)Math.Atan2(x, y) / Mathx.Tau * ArtInfo.Slots + ArtInfo.Slots) % ArtInfo.Slots; if (o == over) return; over = o; if (o >= 0) g.sound.Flat("ui_hover", 0.35f, 1, 0, Bus.Interface); if (Hand >= 0) Body.Shake(Hand, 0.15f, 0.012f); } public void Close() { if (!wheel) return; wheel = false; if (over >= 0) Choose(over); }
        void Tell(string s) { if (toldIn > 0) return; toldIn = 1.2f; g.screens.Say(s, 2); }

        public void Event(in GameEvent e)
        {
            int me = g.Seat; if (e.kind == EventKind.Died && e.target == me) B.felled++; if (e.actor != me) return; switch (e.kind)
            {
                case EventKind.ArtCast: { Art art = ArtInfo.Unpack(e.extra, out _); int i = (int)art; ArtInfo k = ArtInfo.Of(art); rests[i] = whole[i] = k.Rest(Me.mage, B.Skills()[i]); Mana = Math.Max(0, Me.mana); Body.flick = 1; used.Add(i); B.casts++; g.shelf.dirty = true; Body.Shake(Hand, Math.Min(1, 0.35f + k.level * 0.004f), 0.05f + k.level * 0.0006f); if (k.Kind && art != Art.MinorHeal && art != Art.MagicShield && Danger()) Practise(i); break; }
                case EventKind.ArtHit: { int i = e.extra; if (i >= 0 && i < ArtInfo.Count && (e.target >= 0 && !ArtInfo.Of(i).Kind || i == (int)Art.MinorHeal && e.value > 0 || i == (int)Art.MagicShield)) Practise(i); if (i == (int)Art.MagicShield) Body.Shake(-1, 0.6f, 0.08f); break; }
                case EventKind.ArtDenied: { int i = e.target; if (e.extra == 2) rests[i] = Math.Max(rests[i], e.value); Tell(e.extra switch { 1 => ArtInfo.Of(i).name + " is not yours yet.", 2 => ArtInfo.Of(i).name + " is not back yet.", 3 => "Not enough mana.", 4 => "A hand has to be free for the wand.", _ => "There is no room there." }); g.sound.Flat("art_empty", 0.4f, 1, 0, Bus.Interface); break; }
                case EventKind.ArtReaction: react = (Reaction)e.extra; reactFor = 1.6f; B.reactions++; break;
                case EventKind.ArtLevel: { int to = e.extra; levelNow = to; rankNow = (e.target & 1) != 0; int from = to - (e.target >> 1); levelFor = rankNow ? 5 : 3; for (int i = 0; i < ArtInfo.Count; i++) if (ArtInfo.Of(i).level <= to && ArtInfo.Of(i).level > from) unlocked.Enqueue(i); B.Book(g.State.seed, Me.artBase, Me.lore); g.shelf.dirty = true; g.sound.Flat(rankNow ? "art_rank" : "art_level", 0.8f, 1, 0, Bus.Interface); Body.Shake(-1, 0.8f, 0.4f); g.Changed(); g.Save(); break; }
            }
        }
        bool Danger() { foreach (Actor v in g.State.actors) if (v.used && v.Up && v.Infected && Vec3.Distance(v.pose.head, Body.pose.head) < 22) return true; return false; }
        /// <summary>One cast that did something makes a spell better known, however many it met.</summary>
        void Practise(int i) { if (!used.Remove(i)) return; int k = B.Known(i); B.practice[i]++; g.shelf.dirty = true; if (B.Known(i) > k) { g.screens.News(ArtInfo.Of(i).name + ": mastery " + B.Known(i), ArtInfo.Of(i).icon); g.Changed(); } }
    }
}
