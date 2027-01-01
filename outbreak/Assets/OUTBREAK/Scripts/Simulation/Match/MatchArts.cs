using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// The magic of the wand, as the host sees it. Who casts only says which spell and where the wand points; whether they know it, can pay for it and have
    /// waited long enough, whom it meets and what is learned from it is decided here. Experience is only given for what a spell has really done.
    /// </summary>
    public sealed partial class Match
    {
        sealed class Shot_ { public Art art; public Vec3 from, dir, to; public int by, target; public float age, takes; } sealed class Fall_ { public Art art; public Vec3 at; public int by; public float left; }
        readonly List<Shot_> missiles = new List<Shot_>(); readonly List<Fall_> falls = new List<Fall_>();
        /// <summary>There is magic in this match.</summary>
        public bool Magic => rules.magic && !rules.Seek;
        public const float FallTime = 0.75f; const int MostTaught = 3;

        // ---- who can do what

        /// <summary>Takes over what a player says about their magic. xp: what they came with; what is learned here is added to it.</summary>
        public void Teach(Actor a, int xp, byte[] skill, byte look) { a.artBase = Math.Max(0, xp); a.mage = (byte)ArtInfo.LevelOf(a.artBase + a.lore).level; Learn(a, skill, look); a.mana = ArtInfo.Mana(a.mage); }
        /// <summary>Points were spent, or another wand was chosen, in the middle of a match.</summary>
        public void Learn(Actor a, byte[] skill, byte look) { if (skill != null && skill.Length == ArtInfo.Count) Array.Copy(skill, a.skill, ArtInfo.Count); ArtInfo.Clean(a.mage, a.skill); a.wandLook = (byte)Math.Min(look, (int)ArtInfo.RankOf(a.mage)); }
        /// <summary>Bots know about as much as the people they are with.</summary>
        void TeachBots() { int most = 1; foreach (Actor a in state.actors) if (a.used && !a.bot) most = Math.Max(most, a.mage); foreach (Actor a in state.actors) if (a.used && a.bot && a.index < MatchState.Players) { int l = Mathx.Clamp((int)(most * rng.Range(0.45f, 0.85f)) + rng.Range(0, 6), 1, 120); a.lore = 0; Teach(a, ArtInfo.Total(l), null, 255); } }

        /// <summary>Something was learned. It is counted at once, so that nothing is lost whenever somebody leaves.</summary>
        public void Lore(Actor a, float xp) { if (!Magic || a == null || !a.used || a.index >= MatchState.Players || xp <= 0) return; a.learning += xp * (1 + 0.25f * (int)ArtInfo.RankOf(a.mage)) * (solo != null ? 1 + 0.1f * (int)solo.plan.difficulty : 1); int whole = (int)a.learning; if (whole <= 0) return; a.learning -= whole; a.lore = Math.Min(a.lore + whole, 1000000); int l = ArtInfo.LevelOf(a.artBase + a.lore).level; if (l <= a.mage) return; MageRank before = ArtInfo.RankOf(a.mage); int steps = l - a.mage; a.mage = (byte)l; if (a.bot || a.wandLook >= (byte)before) a.wandLook = (byte)ArtInfo.RankOf(l); a.mana = ArtInfo.Mana(l); Say(EventKind.ArtLevel, a.index, Math.Min(steps, 120) * 2 + (ArtInfo.RankOf(l) > before ? 1 : 0), a.pose.head, 0, l); }

        // ---- the wand

        public int WandHand(Actor a) => a.wand - 1;
        /// <summary>Takes the wand from the belt, into a hand that is free.</summary>
        bool TakeWand(Actor a, int hand) { if (!Magic || !a.Up || !a.Survivor || hand < 0 || hand > 1) return false; if (a.Item(hand) >= 0) { if (!Weapon.Is(state.items[a.Item(hand)].kind)) return false; Stow(a, hand); if (a.Item(hand) >= 0) return false; } if (a.wand == hand + 1) return true; a.wand = (byte)(hand + 1); Say(EventKind.WandOut, a.index, hand, a.pose.Hand(hand)); return true; }
        void DropWand(Actor a) { if (a.wand == 0) return; int h = a.wand - 1; a.wand = 0; a.guise &= ~(Guise.Draws | Guise.Holds); if (a.weaving != 0) Break_(a); Say(EventKind.WandAway, a.index, h, a.pose.Hand(h)); }
        void Break_(Actor a) { a.mana = Math.Min(ArtInfo.Mana(a.mage), a.mana + ArtInfo.Of(a.weaving - 1).mana * 0.7f); a.weaving = 0; }
        void WandAt(Actor a, int hand, int take) { if (take >= 3) { if (a.wand != hand + 1) return; a.guise &= ~(Guise.Draws | Guise.Holds); if (take == 3) a.guise |= Guise.Draws; else if (take == 4) a.guise |= Guise.Holds; return; } if (take == 1) TakeWand(a, hand); else if (a.wand == hand + 1 || take == 2) DropWand(a); }

        bool Near(Actor a, ref Vec3 from, ref Vec3 dir) { if (!(dir.SqrLength > 0.01f)) return false; dir = dir.Normalized; if (Vec3.Distance(from, a.pose.head) > 1.9f) from = a.wand > 0 ? a.pose.Hand(a.wand - 1) : a.pose.Chest; if (W.SphereCast(a.pose.head, from, 0.02f, out Hit _, ColliderFlags.Minor)) from = a.pose.Chest + dir * 0.1f; return true; }

        /// <summary>Somebody wants to cast. The wand comes out by itself if a hand is free.</summary>
        void Weave_(Actor a, int hand, int which, Vec3 from, Vec3 dir)
        {
            if (!Magic || !a.Survivor || which < 0 || which >= ArtInfo.Count || state.phase == MatchPhase.Results) return; ArtInfo k = ArtInfo.Of(which); void No(int why) => Say(EventKind.ArtDenied, a.index, which, from, a.rests[which], why, a.index);
            if (a.mage < k.level) { No(1); return; } if (a.weaving != 0) return; if (a.rests[which] > 0.06f) { No(2); return; } if (a.mana + 0.5f < k.mana) { No(3); return; }
            if (a.wand == 0 && !TakeWand(a, hand) && !TakeWand(a, 1 - hand)) { No(4); return; } if (!Near(a, ref from, ref dir)) return;
            a.mana = Math.Max(0, a.mana - k.mana); a.guise &= ~(Guise.Draws | Guise.Holds); a.weaving = (byte)(which + 1); a.weaveLeft = k.Wind(a.mage, a.skill[which]) * ((a.guise & Guise.God) != 0 ? 0.6f : 1); a.artFrom = from; a.artDir = dir; if (a.weaveLeft > 0.16f) Say(EventKind.ArtCharge, a.index, -1, from, a.weaveLeft, which);
        }
        void AimArt(Actor a, Vec3 from, Vec3 dir) { if (!Near(a, ref from, ref dir)) return; a.artFrom = from; a.artDir = dir; }

        void StepMage(Actor a, float dt)
        {
            if (a.boundLeft > 0) { a.boundLeft -= dt; if (a.boundLeft <= 0 || !a.Up) { a.boundLeft = 0; a.bound = Bound.None; } else if (a.Infected && a.act != Act.Stunned) { a.act = Act.Stunned; a.actTime = 0; a.actLength = a.boundLeft; } } a.chill = Math.Max(0, a.chill - dt); a.static_ = Math.Max(0, a.static_ - dt); a.reacts = Math.Max(0, a.reacts - dt); a.dim = Math.Max(0, a.dim - dt); if (a.chill > 0) a.slow = Math.Max(a.slow, 0.4f);
            if (!Magic || !a.Survivor) { a.wand = 0; a.weaving = 0; return; } float most = ArtInfo.Mana(a.mage); a.mana = Math.Min(most, a.mana + ArtInfo.Regain(a.mage) * ((a.guise & Guise.God) != 0 ? 3 : 1) * (a.Up ? 1 : 0.3f) * dt); for (int i = 0; i < a.rests.Length; i++) if (a.rests[i] > 0) a.rests[i] = Math.Max(0, a.rests[i] - dt * ((a.guise & Guise.God) != 0 ? 1.6f : 1));
            void Less(ref float t, Guise g) { if (t <= 0) return; t -= dt; if (t > 0) { a.guise |= g; return; } t = 0; a.guise &= ~g; Say(EventKind.ArtOver, a.index, -1, a.pose.Chest, 0, (int)g); } Less(ref a.shieldLeft, Guise.Shield); Less(ref a.divineLeft, Guise.Divine); Less(ref a.wingsLeft, Guise.Wings); Less(ref a.godLeft, Guise.God); Less(ref a.phoenixLeft, Guise.Phoenix); if (a.divineLeft > 0) { a.immune = Math.Max(a.immune, 0.1f); a.infection = Math.Max(0, a.infection - dt * 0.1f); }
            if (!a.Up) { a.wand = 0; a.weaving = 0; a.wingsLeft = Math.Min(a.wingsLeft, 0.01f); a.godLeft = Math.Min(a.godLeft, 0.01f); return; } if (a.wand > 0 && a.Item(a.wand - 1) >= 0) DropWand(a);
            if (a.weaving == 0) return; if (a.wand == 0) { Break_(a); return; } a.weaveLeft -= dt; if (a.weaveLeft > 0) return; Art art = (Art)(a.weaving - 1); a.weaving = 0; a.rests[(int)art] = ArtInfo.Of(art).Rest(a.mage, a.skill[(int)art]); report.Use(ArtInfo.Of(art).name); Loose(a, art, a.artFrom, a.artDir);
        }

        // ---- the moment it leaves the wand

        float Wide_(Actor a, ArtInfo k) => k.Wide(a.mage, a.skill[(int)k.art]); float Might_(Actor a, ArtInfo k) => k.Power(a.mage, a.skill[(int)k.art]) * ((a.guise & Guise.God) != 0 ? 1.5f : 1);
        void Loose(Actor a, Art art, Vec3 from, Vec3 dir)
        {
            ArtInfo k = ArtInfo.Of(art); byte skill = a.skill[(int)art]; float far = k.Far(a.mage, skill), wide = Wide_(a, k), yaw = (float)Math.Atan2(dir.x, dir.z), worth = k.Worth(a.mage, skill); bool seeks = k.Speed > 0 || art == Art.LightningStrike || art == Art.ChainLightning || art == Art.SoulDrain || art == Art.IcePrison; Actor v = seeks ? Aimed(from, dir, far, art == Art.ArcaneBolt ? 0.2f : art == Art.SoulDrain || art == Art.ChainLightning ? 0.34f : 0.15f) : null;
            Vec3 to = v != null ? v.pose.Chest : far > 0 ? Ahead(from, dir, far) : a.pose.Chest; Say(EventKind.ArtCast, a.index, v?.index ?? -1, from, yaw, ArtInfo.Pack(art, (float)Math.Asin(Mathx.Clamp(dir.y, -1, 1)))); MakeNoise(from, k.Kind ? 9 : Math.Min(40, 14 + k.level * 0.14f), a.index); Vec3 ground = Floor(to);
            switch (art)
            {
                case Art.ArcaneBolt: case Art.Ember: case Art.Fireball: case Art.FrostSpike: missiles.Add(new Shot_ { art = art, from = from, dir = dir, to = to, by = a.index, target = v?.index ?? -1, takes = k.Flight(from, to) }); break;
                case Art.Push: Hit_(art, a, null, from + dir * 0.6f, wide); foreach (Actor o in state.actors) { if (!Foe(o) || !Cone(from, dir, far, 0.75f, o)) continue; Vec3 away = (o.pose.Chest - a.pose.Chest).Flat.Normalized; Hex(o, a, art, 1, away * 2); Shove(o, away * (1.6f * worth)); } break;
                case Art.MinorHeal: { Actor friend = a; float least = 9; foreach (Actor o in state.actors) if (o != a && o.Up && o.Survivor && o.health < 99 && Cone(from, dir, far, 0.3f, o) && Vec3.Distance(from, o.pose.head) < least) { least = Vec3.Distance(from, o.pose.head); friend = o; } float had = friend.health; friend.health = Math.Min(100, friend.health + 24 * worth); friend.infection = Math.Max(0, friend.infection - 0.2f); float good = friend.health - had; Hit_(art, a, friend, friend.pose.Chest, good); if (good > 0) Lore(a, good * 0.35f); break; }
                case Art.LightningStrike: Hit_(art, a, v, to, 1); if (v != null) Hex(v, a, art, 1, Vec3.Down); Blast(a, art, to, 1.2f, 0.4f, v); break;
                case Art.MagicShield: a.shield = 42 * worth; a.shieldLeft = k.lasts; a.guise |= Guise.Shield; break;
                case Art.ChainLightning: Chain(a, v, from, to, k); break;
                case Art.InfernoWave: Spin(art, a, from + Vec3.Down * 0.3f, dir.Flat.SqrLength > 0.05f ? dir.Flat.Normalized : Vec3.FromYaw(a.pose.headRot.Yaw), far, k.lasts); break;
                case Art.IcePrison: { Hit_(art, a, v, ground, wide); foreach (Actor o in state.actors) if (Foe(o) && Vec3.Distance(o.pose.Chest, to) < wide + 0.3f && !Blocked(to + Vec3.Up * 0.1f, o.pose.Chest)) { Hex(o, a, art, 1, Vec3.Zero); Bind(o, Bound.Ice, k.lasts * Math.Min(1.8f, worth)); } break; }
                case Art.Blink: Jump_(a, from, dir, far); break;
                case Art.SoulDrain: if (v != null) Spin(art, a, a.artFrom, dir, far, k.lasts).target = v.index; else Hit_(art, a, null, to, 0); break;
                case Art.FrozenApocalypse: Hit_(art, a, null, Floor(a.pose.head), wide); foreach (Actor o in state.actors) if (Foe(o) && Vec3.Distance(o.pose.Chest, a.pose.Chest) < wide) { Hex(o, a, art, 1, Vec3.Zero); Bind(o, Bound.Ice, k.lasts); } break;
                case Art.Resurrection: { int raised = 0; Hit_(art, a, null, Floor(a.pose.head), wide); foreach (Actor o in state.actors) if (o.used && o != a && o.life == Life.Downed && Vec3.Distance(o.pose.head, a.pose.head) < wide) { Rescue(o, a, 80); Hit_(art, a, o, o.pose.Chest, 1); raised++; } if (raised > 0) Lore(a, 90 * raised); else { a.phoenixLeft = 120; a.guise |= Guise.Phoenix; } break; }
                case Art.DivineProtection: foreach (Actor o in state.actors) if (o.Up && o.Survivor && Vec3.Distance(o.pose.head, a.pose.head) < wide) { o.divineLeft = k.lasts * Math.Min(1.5f, worth); o.guise |= Guise.Divine; Hit_(art, a, o, o.pose.Chest, 1); } break;
                case Art.SolarFlare: Hit_(art, a, null, a.pose.Chest, wide); Blast(a, art, a.pose.Chest, wide, 1, null); foreach (Actor o in state.actors) if (Foe(o) && Vec3.Distance(o.pose.Chest, a.pose.Chest) < wide * 1.4f) { o.flashed = Math.Max(o.flashed, 5); o.dim = 5; } break;
                case Art.CelestialWings: a.wingsLeft = k.lasts * Math.Min(1.6f, worth); a.guise |= Guise.Wings; break; case Art.GodForm: a.godLeft = k.lasts * Math.Min(1.5f, worth); a.guise |= Guise.God; a.health = 100; a.infection = 0; a.mana = ArtInfo.Mana(a.mage); break;
                case Art.Dragonfire: Spin(art, a, from, dir, far, k.lasts); break; case Art.TimeStop: Spin(art, a, a.pose.Chest, dir, wide, k.lasts * Math.Min(1.5f, worth)); break;
                case Art.Supernova: Spin(art, a, a.pose.Chest + Vec3.Up * 0.2f, dir, wide, k.lasts); break; default: Spin(art, a, art == Art.ArcaneTornado || k.element == Element.Void ? ground + Vec3.Up * 0.05f : ground, dir, wide, k.lasts); break;
            }
        }

        static bool Foe(Actor o) => o.Up && o.Infected && o.creature != Creature.None; void Hit_(Art art, Actor by, Actor v, Vec3 at, float value) => Say(EventKind.ArtHit, by?.index ?? -1, v?.index ?? -1, at, value, (int)art);
        bool Cone(Vec3 from, Vec3 dir, float far, float half, Actor o) { Vec3 d = o.pose.Chest - from; float l = d.Length; return l < 0.5f || l < far && Math.Acos(Mathx.Clamp(Vec3.Dot(d / l, dir), -1, 1)) < half + 0.3f / Math.Max(l, 0.5f) && !Blocked(from, o.pose.Chest); }
        void Shove(Actor o, Vec3 way) { float k = o.creature == Creature.Brute || o.creature == Creature.Warden ? 0.3f : o.creature == Creature.Origin ? 0 : 1; if (brains[o.index] is HunterBrain h) h.body.Shove(way.Flat * k); else if (o.connected && k > 0) Say(EventKind.Knocked, o.index, -1, way * k, 0, 0, o.index); }

        /// <summary>Holds a creature. Those that lead, and players, get free sooner; nobody can be held without a pause.</summary>
        void Bind(Actor v, Bound how, float seconds)
        {
            if (!v.Up || v.held > time) return; bool great = v.creature == Creature.Warden || v.creature == Creature.Origin || v.variant != 0 && Breed.Of(v.variant).boss; if (great) seconds *= 0.35f; else if (v.creature == Creature.Brute) seconds *= 0.7f; if (v.connected && !v.bot) seconds = Math.Min(3, seconds * 0.6f);
            v.bound = how; v.boundLeft = seconds; v.held = time + seconds + 1.5f; if (v.act != Act.Stunned) v.act = Act.Stunned; v.actTime = 0; v.actLength = seconds; v.hidden = 0; if (how == Bound.Ice) v.chill = seconds + 3; brains[v.index]?.Knocked(Vec3.Zero);
        }

        Weave Spin(Art art, Actor a, Vec3 at, Vec3 way, float radius, float seconds)
        {
            Weave w = null; foreach (Weave x in state.weaves) if (x.On && x.owner == a.index && x.Art == art) w = x; if (w == null) foreach (Weave x in state.weaves) if (!x.On) { w = x; break; } if (w == null) { w = state.weaves[0]; foreach (Weave x in state.weaves) if (x.timer < w.timer) w = x; }
            w.code = (byte)(art + 1); w.owner = a.index; w.target = -1; w.position = at; w.way = way; w.radius = radius; w.timer = seconds; w.beat = 0; w.age = 0; w.met.Clear(); w.might = 1; return w;
        }

        // ---- what it does to them

        /// <summary>One creature is met. k: how much of the spell.</summary>
        float Hex(Actor v, Actor a, Art art, float k, Vec3 push, bool reacts = true)
        {
            if (!Foe(v)) return 0; ArtInfo i = ArtInfo.Of(art); float amount = Might_(a, i) * k * ArtInfo.Hurts(v.creature, i.element), impact = i.impact * k; Vec3 at = v.pose.Chest; if (v.connected && !v.bot) amount *= 0.6f; if (i.element == Element.Storm && v.pose.Has(32)) amount *= 1.5f; if (v.dim > 0) amount *= 1.2f;
            if (reacts) { Reaction r = Meets(v, i.element, i.impact); if (r != Reaction.None) { amount *= r == Reaction.Shatter ? 1.9f : 1.35f; React(v, a, r, amount); if (!v.Up) return amount; } }
            Harm harm = ArtInfo.HarmOf(i.element); amount /= Math.Max(0.1f, Spec(v).takes[(int)harm]); float had = v.taught; v.taughtBy = a.index; float did = Wound(v, a, harm, amount, impact, HitZone.Body, at, push), most = Spec(v).tough * 1.15f; if (did > 0) { v.taught = Math.Min(most, had + did); Lore(a, (v.taught - had) * 0.25f * Fresh_(v)); } if (!v.Up) return did;
            switch (i.element) { case Element.Fire: Ignite(v, a, art == Art.Ember ? 3.5f : 2.5f); break; case Element.Frost: v.chill = Math.Max(v.chill, 4); v.slow = Math.Max(v.slow, 3); break; case Element.Storm: v.static_ = 5; break; } return did;
        }
        /// <summary>Killing the same player again and again teaches less and less.</summary>
        float Fresh_(Actor v) => solo != null || v.bot || v.felled < MostTaught ? 1 : 1f / (v.felled - MostTaught + 2);

        Reaction Meets(Actor v, Element e, float impact)
        {
            if (v.reacts > 0) return Reaction.None; if (v.bound == Bound.Ice && (e == Element.Void || e == Element.Arcane || e == Element.Fire && impact > 60)) return Reaction.Shatter; if (v.chill > 0 && e == Element.Fire || v.burn > 0 && e == Element.Frost) return Reaction.Steam;
            if (v.burn > 0 && e == Element.Storm || v.static_ > 0 && e == Element.Fire) return Reaction.Overload; if (v.chill > 0 && e == Element.Storm || v.static_ > 0 && e == Element.Frost) return Reaction.Conduct; if (e == Element.Light && v.reeled > time || e == Element.Void && v.dim > 0) return Reaction.Eclipse; if (e == Element.Fire && v.reeled > time) return Reaction.Firestorm; return Reaction.None;
        }
        void React(Actor v, Actor a, Reaction r, float amount)
        {
            v.reacts = 2.5f; Vec3 at = v.pose.Chest; Say(EventKind.ArtReaction, a.index, v.index, at, 0, (int)r); Lore(a, 6); MakeNoise(at, 26, -1); if (r == Reaction.Shatter) { v.bound = Bound.None; v.boundLeft = 0; v.chill = 0; if (v.act == Act.Stunned) v.actLength = Math.Min(v.actLength, v.actTime + 0.6f); } if (r == Reaction.Steam) { v.chill = 0; v.burn = 0; v.flashed = Math.Max(v.flashed, 3); } if (r == Reaction.Overload) { v.static_ = 0; } if (r == Reaction.Conduct) v.chill = 0;
            float far = r == Reaction.Conduct ? 5 : 2.6f; foreach (Actor o in state.actors) if (o != v && Foe(o) && Vec3.Distance(o.pose.Chest, at) < far && !Blocked(at, o.pose.Chest)) { Wound(o, a, r == Reaction.Conduct ? Harm.Shock : r == Reaction.Shatter ? Harm.Edge : Harm.Fire, Math.Min(amount * 0.45f, 220), 26, HitZone.Body, o.pose.Chest, (o.pose.Chest - at).Normalized); if (o.Up && r != Reaction.Conduct) o.slow = Math.Max(o.slow, 1.5f); }
        }

        /// <summary>Everything within reach of a place, the nearer the worse.</summary>
        int Blast(Actor a, Art art, Vec3 at, float radius, float k, Actor but)
        {
            int n = 0; bool through = ArtInfo.Of(art).pierce; Vec3 mid = at + Vec3.Up * 0.25f; foreach (Actor v in state.actors) { if (v == but || !Foe(v)) continue; float d = Vec3.Distance(v.pose.Chest, at); if (d > radius + 0.3f * v.Size || !through && d > 0.6f && Blocked(mid, v.pose.Chest)) continue; n++; Vec3 away = (v.pose.Chest - at).Normalized; Hex(v, a, art, k * Mathx.Lerp(1, 0.55f, Mathx.Clamp01(d / radius)), away); if (v.Up) Shove(v, away * Math.Min(1.4f, ArtInfo.Of(art).impact * 0.012f)); } return n;
        }
        void Chain(Actor a, Actor v, Vec3 from, Vec3 to, ArtInfo k)
        {
            if (v == null) { Hit_(k.art, a, null, to, -1); return; } var met = new HashSet<int>(); Vec3 at = from; float part = 1; int before = -1; for (int i = 0; i < 6 && v != null; i++) { met.Add(v.index); Vec3 p = v.pose.Chest; Say(EventKind.ArtHit, a.index, v.index, p, before, (int)k.art); Hex(v, a, k.art, part, (p - at).Normalized); part *= 0.85f; at = p; before = v.index; Actor next = null; float near = Wide_(a, k); foreach (Actor o in state.actors) { if (!Foe(o) || met.Contains(o.index)) continue; float d = Vec3.Distance(o.pose.Chest, at); if (d < near && !Blocked(at, o.pose.Chest)) { near = d; next = o; } } v = next; }
        }
        /// <summary>To somewhere else, as far as there is room. Never through anything.</summary>
        void Jump_(Actor a, Vec3 from, Vec3 dir, float far)
        {
            Vec3 h = a.pose.head; float tall = W.SphereCast(h, h + Vec3.Down * 2, 0.05f, out Hit f, ColliderFlags.Minor) ? Mathx.Clamp(h.y - f.position.y, 0.5f, 1.8f) : 1.2f; float go = W.SphereCast(h, h + dir * far, 0.22f, out Hit wall, 0) ? Math.Max(0, wall.distance - 0.3f) : far; for (; go > 0.6f; go -= 0.3f)
            {
                Vec3 p = h + dir * go; if (W.SphereCast(p, p + Vec3.Down * 9, 0.15f, out Hit g, ColliderFlags.Minor)) { float y = g.position.y + tall; if (p.y < y) p.y = y; else if (p.y - y < 1.2f) p.y = y; } else continue; if (!W.Free(p, 0.2f) || !level.bounds.Contains(p, 1) || Blocked(h, p)) continue; Vec3 was = a.pose.Chest; Hit_(Art.Blink, a, null, was, 0); Warp(a, p, a.pose.headRot.Yaw); Hit_(Art.Blink, a, a, a.pose.Chest, 1); return;
            } a.rests[(int)Art.Blink] = 0.5f; a.mana = Math.Min(ArtInfo.Mana(a.mage), a.mana + ArtInfo.Of(Art.Blink).mana); Say(EventKind.ArtDenied, a.index, (int)Art.Blink, h, 0, 5, a.index);
        }

        // ---- what flies, falls and stays

        void StepArts(float dt)
        {
            for (int i = missiles.Count - 1; i >= 0; i--)
            {
                Shot_ s = missiles[i]; s.age += dt; Actor v = s.target >= 0 ? state.actors[s.target] : null; if (v != null && Foe(v) && Vec3.Distance(v.pose.Chest, s.to) < 9 * dt + 0.6f) s.to = v.pose.Chest; if (s.age < s.takes) continue; missiles.RemoveAt(i); Actor a = state.actors[s.by]; ArtInfo k = ArtInfo.Of(s.art); if (v != null && (!Foe(v) || Vec3.Distance(v.pose.Chest, s.to) > 0.8f || Blocked(s.from, s.to))) v = null;
                Hit_(s.art, a, v, s.to, Wide_(a, k)); MakeNoise(s.to, s.art == Art.Fireball ? 26 : 10, -1, true); Vec3 way = (s.to - s.from).Normalized; if (v != null) Hex(v, a, s.art, 1, way); if (s.art == Art.Fireball) Blast(a, s.art, s.to - way * 0.15f, Wide_(a, k), 0.8f, v);
            }
            for (int i = falls.Count - 1; i >= 0; i--) { Fall_ f = falls[i]; f.left -= dt; if (f.left > 0) continue; falls.RemoveAt(i); Actor a = state.actors[f.by]; Hit_(f.art, a, null, f.at, 3.2f); MakeNoise(f.at, 30, -1, true); Blast(a, f.art, f.at, 3.2f, 1, null); }
            foreach (Weave w in state.weaves) { if (!w.On) continue; Actor a = state.actors[Math.Max(0, w.owner)]; w.timer -= dt; w.age += dt; w.beat -= dt; if (w.timer <= 0) { Ends_(w, a); w.code = 0; continue; } Lasts(w, a, ArtInfo.Of(w.Art), dt); }
        }

        void Lasts(Weave w, Actor a, ArtInfo k, float dt)
        {
            bool beat = w.beat <= 0; Vec3 mid = w.position + Vec3.Up * 0.9f; switch (w.Art)
            {
                case Art.InfernoWave: { float front = w.age / k.lasts * w.radius; foreach (Actor v in state.actors) { if (!Foe(v) || w.met.Contains(v.index)) continue; float d = Vec3.Distance(v.pose.Chest, w.position); if (d > front + 0.6f || !Cone(w.position + Vec3.Up * 0.3f, w.way, w.radius, 0.62f, v)) continue; w.met.Add(v.index); Hit_(w.Art, a, v, v.pose.Chest, 1); Hex(v, a, w.Art, 1, w.way); } break; }
                case Art.Dragonfire:
                    if (!a.Up || a.wand == 0) { w.timer = 0.01f; break; } w.position = a.artFrom; w.way = a.artDir; if (!beat) break; w.beat = 0.15f; foreach (Actor v in state.actors) if (Foe(v) && Cone(w.position, w.way, w.radius, 0.2f, v)) { if (w.met.Add(v.index)) Hit_(w.Art, a, v, v.pose.Chest, 1); Hex(v, a, w.Art, 1, w.way); } MakeNoise(w.position, 30, a.index); break;
                case Art.SoulDrain:
                {
                    Actor v = w.target >= 0 ? state.actors[w.target] : null; if (v == null || !Foe(v) || !a.Up || a.wand == 0 || Vec3.Distance(a.pose.head, v.pose.Chest) > w.radius * 1.3f || Blocked(a.pose.head, v.pose.Chest)) { w.timer = 0.01f; break; } w.position = v.pose.Chest; v.slow = Math.Max(v.slow, 0.5f); if (!beat) break; w.beat = 0.25f; if (w.met.Add(v.index)) Hit_(w.Art, a, v, v.pose.Chest, 1); float did = Hex(v, a, w.Art, 1, Vec3.Zero); a.health = Math.Min(100, a.health + did * 0.3f); a.infection = Math.Max(0, a.infection - 0.03f); break;
                }
                case Art.GravityCrush: case Art.BlackHole: case Art.VoidCollapse: Pull(w, a, k, dt, beat, mid); break;
                case Art.ArcaneTornado:
                {
                    Actor near = null; float best = 14; foreach (Actor v in state.actors) if (Foe(v)) { float d = Vec3.FlatDistance(v.pose.head, w.position); if (d < best && Math.Abs(v.pose.head.y - w.position.y) < 3.5f && !Blocked(mid, v.pose.Chest)) { best = d; near = v; } } Vec3 way = near != null ? (near.pose.head - w.position).Flat : w.way.Flat; if (way.Length > 0.4f) { Vec3 to = w.position + way.Normalized * (2.4f * dt); if (!W.SphereCast(mid, mid + way.Normalized * 0.7f, 0.15f, out _, ColliderFlags.Minor)) { w.position = Floor(to + Vec3.Up * 0.8f); w.way = way.Normalized; } else w.way = Quat.FromYaw(1.9f) * w.way; } Pull(w, a, k, dt, beat, mid); break;
                }
                case Art.Thunderstorm: if (!beat) break; w.beat = 0.48f; StrikeIn(w, a, 1, false); break;
                case Art.HeavensWrath: if (!beat) break; w.beat = 0.3f; StrikeIn(w, a, 1, true); break;
                case Art.DivineJudgment: if (!beat) break; w.beat = 0.4f; foreach (Actor v in state.actors) if (Foe(v) && Vec3.Distance(v.pose.Chest, w.position) < w.radius) { Hit_(w.Art, a, v, v.pose.Chest, 1); Hex(v, a, w.Art, 1, Vec3.Down); if (v.Up) v.slow = Math.Max(v.slow, 1); } break;
                case Art.RealityBreak: if (!beat) break; w.beat = 0.5f; foreach (Actor v in state.actors) if (Foe(v) && Vec3.Distance(v.pose.Chest, w.position) < w.radius) { Hit_(w.Art, a, v, v.pose.Chest, 1); Hex(v, a, w.Art, 1, new Vec3(rng.Range(-1f, 1f), 0, rng.Range(-1f, 1f))); if (v.Up) { v.reeled = time + 2; Stun(v, 0.8f, a); } } break;
                case Art.MeteorShower: if (!beat || w.timer < FallTime) break; w.beat = 0.34f; { Actor v = rng.Chance(0.65f) ? Any_(w, true) : null; Vec3 at = Floor(v != null ? v.pose.Chest : w.position + Vec3.Up * 0.8f + Vec3.FromYaw(rng.Range(0, Mathx.Tau)) * (w.radius * (float)Math.Sqrt(rng.Value()))); falls.Add(new Fall_ { art = w.Art, at = at, by = a.index, left = FallTime }); Say(EventKind.ArtFall, a.index, -1, at, FallTime, (int)w.Art); } break;
                case Art.TimeStop: if (!beat) break; w.beat = 0.2f; foreach (Actor v in state.actors) if (Foe(v) && !w.met.Contains(v.index) && Vec3.Distance(v.pose.Chest, w.position) < w.radius) { w.met.Add(v.index); v.held = 0; Bind(v, Bound.Time, w.timer); Hit_(w.Art, a, v, v.pose.Chest, 1); Lore(a, 4); } break;
            }
        }
        Actor Any_(Weave w, bool through) { Actor pick = null; int n = 0; foreach (Actor v in state.actors) if (Foe(v) && Vec3.Distance(v.pose.Chest, w.position) < w.radius && (through || !Blocked(w.position + Vec3.Up * 1.1f, v.pose.Chest)) && rng.Range(0, ++n) == 0) pick = v; return pick; }
        void StrikeIn(Weave w, Actor a, float k, bool through) { Actor v = Any_(w, through); Vec3 at = v != null ? v.pose.Chest : Floor(w.position + Vec3.Up + Vec3.FromYaw(rng.Range(0, Mathx.Tau)) * (w.radius * 0.8f * (float)Math.Sqrt(rng.Value()))); Hit_(w.Art, a, v, at, 1); MakeNoise(at, 20, -1, true); if (v != null) Hex(v, a, w.Art, k, Vec3.Down); Blast(a, w.Art, at, through ? 2.4f : 1.4f, 0.45f, v); }

        /// <summary>It draws them in, and hurts whoever has come too near.</summary>
        void Pull(Weave w, Actor a, ArtInfo k, float dt, bool beat, Vec3 mid)
        {
            if (beat) w.beat = 0.25f; foreach (Actor v in state.actors)
            {
                if (!Foe(v)) continue; Vec3 d = mid - v.pose.Chest; float l = d.Flat.Length; if (l > w.radius || Math.Abs(d.y) > 3.4f || !k.pierce && Blocked(mid, v.pose.Chest)) continue; v.slow = Math.Max(v.slow, 1); v.reeled = time + 1.2f; if (!beat) continue; if (l > 0.5f) Shove(v, d.Flat.Normalized * (k.art == Art.VoidCollapse ? 0.9f : 0.65f)); if (k.art == Art.GravityCrush) continue; if (w.met.Add(v.index)) Hit_(w.Art, a, v, v.pose.Chest, 1); Hex(v, a, w.Art, Mathx.Lerp(1, 0.35f, l / w.radius), Vec3.Zero);
            }
        }
        void Ends_(Weave w, Actor a)
        {
            ArtInfo k = ArtInfo.Of(w.Art); Vec3 mid = w.position + Vec3.Up * 0.7f; switch (w.Art)
            {
                case Art.MeteorStrike: case Art.PlanetaryDevastation: case Art.Supernova: case Art.GravityCrush: Hit_(w.Art, a, null, w.position, w.radius); MakeNoise(w.position, 60, -1, true); Blast(a, w.Art, mid, w.radius, 1, null); return;
                case Art.BlackHole: Hit_(w.Art, a, null, mid, w.radius * 0.7f); Blast(a, w.Art, mid, w.radius * 0.7f, 11, null); break; case Art.VoidCollapse: Hit_(w.Art, a, null, mid, w.radius); Blast(a, w.Art, mid, w.radius, 12, null); break; case Art.RealityBreak: Hit_(w.Art, a, null, mid, w.radius); Blast(a, w.Art, mid, w.radius, 2, null); break;
                default: Say(EventKind.ArtOver, a.index, w.index, w.position, w.radius, 64 + (int)w.Art); return;
            } MakeNoise(w.position, 50, -1, true);
        }

        /// <summary>What lies on a mage takes a blow for them. Returns what is left of it.</summary>
        float Shielded_(Actor a, Actor by, float damage)
        {
            if (a.divineLeft > 0) { Hit_(Art.DivineProtection, a, null, a.pose.Chest, 0); return 0; } if (a.godLeft > 0) damage *= 0.3f; if (a.mage >= 151) damage *= 0.8f; if (a.shield <= 0 || a.shieldLeft <= 0) return damage; float took = Math.Min(a.shield, damage); a.shield -= took; Hit_(Art.MagicShield, a, null, by != null ? a.pose.Chest + (by.pose.Chest - a.pose.Chest).Normalized * 0.6f : a.pose.Chest, a.shield); Lore(a, took * 0.3f); if (a.shield <= 0) a.shieldLeft = 0.01f; return damage - took;
        }
        /// <summary>Somebody would fall, but has prepared for it.</summary>
        bool Rises(Actor a) { if (a.phoenixLeft <= 0) return false; a.phoenixLeft = 0; a.guise &= ~Guise.Phoenix; a.health = 70; a.infection = 0; a.immune = 2; Hit_(Art.Resurrection, a, a, a.pose.Chest, 1); foreach (Actor v in state.actors) if (Foe(v) && Vec3.Distance(v.pose.Chest, a.pose.Chest) < 3.5f) Stun(v, 2, a); return true; }

        /// <summary>A creature has fallen: whoever did it learns from it, most of all if it was magic.</summary>
        void Felled(Actor v, Actor by) { if (!Magic || by == null || !by.Survivor) { v.taught = 0; return; } bool magic = v.taughtBy == by.index && v.taught > 0; Lore(by, (magic ? 30 : 12) * Fresh_(v) + Spec(v).tough * (magic ? 0.1f : 0.03f) * Fresh_(v)); v.felled++; if (magic && by.mage >= 26) by.mana = Math.Min(ArtInfo.Mana(by.mage), by.mana + 10 + by.mage * 0.2f); v.taught = 0; v.taughtBy = -1; v.bound = Bound.None; v.boundLeft = 0; }
    }
}
