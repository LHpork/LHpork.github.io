using System;

namespace Outbreak.Simulation
{
    /// <summary>What is done to creatures. Only the host decides it: what a player sees on their own display before that is never more than a guess, and is not shown.</summary>
    public sealed partial class Match
    {
        public const float CorpseTime = 16, ReformTime = 9;

        /// <summary>How well this one stands it right now: not only what it is made of, but what it is doing.</summary>
        float Takes(Actor v, Harm harm, HitZone zone)
        {
            CreatureSpec s = Spec(v); float k = s.takes[(int)harm]; bool open = v.act == Act.Stunned;
            switch (zone)
            {
                case HitZone.Head: k *= v.creature == Creature.Brute ? 1.1f : 1.6f; break; case HitZone.ArmLeft: case HitZone.ArmRight: k *= 0.65f; break; case HitZone.Legs: k *= 0.75f; break;
                case HitZone.Weak: k = Math.Max(k, 0.8f) * s.weakTakes; break;
            }
            switch (v.creature)
            {
                case Creature.Stalker: if (v.flashed > 0) k *= 1.35f; if (v.hidden > 0.5f) k *= 1.3f; break;       // in bright light it does not know which way to turn
                case Creature.Howler: if (v.deaf > 0 || v.act == Act.Scream) k *= 1.9f; break;                       // out of breath
                case Creature.Brute: case Creature.Warden: if (open && zone != HitZone.Weak) k *= 1.8f; if (v.act == Act.RaiseFists && zone == HitZone.Body) k *= 2.2f; break;      // with the arms up nothing protects the chest
                case Creature.Spore: k *= Math.Max(0.35f, 1 - 0.3f * GrowthsOf(v)); break;                            // what it has grown keeps it alive
            }
            if (v.variant != 0 && solo != null) k *= solo.Bears(v, harm, zone); return k;
        }
        int GrowthsOf(Actor a) { int n = 0; for (int i = 0; i < level.devices.Count; i++) if (level.devices[i].kind == DeviceKind.GrowthNode && state.devices[i].value > 0.3f && state.devices[i].item == a.index) n++; return n; }

        /// <summary>A creature is hit. amount: what it would do to something soft; impact: how hard it pushes. Returns how much it did.</summary>
        public float Wound(Actor v, Actor by, Harm harm, float amount, float impact, HitZone zone, Vec3 at, Vec3 push)
        {
            if (!v.Up || !v.Infected || v.creature == Creature.None || amount < 0 || state.phase == MatchPhase.HeadStart || state.phase == MatchPhase.Results) return 0;
            CreatureSpec s = Spec(v); float did = amount * Takes(v, harm, zone) * (v.fury > 0 ? 0.85f : 1); if (solo != null && by == solo.me) did *= solo.Might; if (brains[v.index] != null && brains[v.index].Struck(by, harm, did, impact, zone, at)) { Say(EventKind.Wounded, v.index, by?.index ?? -1, at, Math.Min(190, did), (int)zone | (int)harm << 4); return did; }
            float before = v.health; v.health -= did / (s.tough * (solo?.Toughness ?? 1)) * 100; v.sinceHit = 0; v.hidden = 0; if (by != null) by.hits++;
            Say(EventKind.Wounded, v.index, by?.index ?? -1, at, Math.Min(190, did), (int)zone | (int)harm << 4); Limb(v, harm, did, zone, at); if (v.variant != 0) solo?.Opened(v, before, harm); if (v.health < 60) v.maim |= Maim.Torn; if (v.health < 30) v.maim |= Maim.Ragged;
            if (did > 6) MakeNoise(v.pose.head, balance.noiseVoice * 0.7f, v.index); if (v.health <= 0) { if (solo == null || solo.MayDie(v)) { Die(v, by, harm); return did; } v.health = 45; v.maim &= Maim.HurtLeft | Maim.HurtRight | Maim.Torn; Say(EventKind.Fled, v.index, by?.index ?? -1, v.pose.head); (brains[v.index] as HunterBrain)?.Leave(v.pose.head, 60); return did; }
            Balance_(v, by, harm, impact * (zone == HitZone.Head ? 1.5f : zone == HitZone.Weak ? 2 : zone == HitZone.ArmLeft || zone == HitZone.ArmRight ? 0.6f : 1), zone, push); if (v.act != Act.Stunned) brains[v.index]?.Hit(by, at);
            if (before > s.breaks && v.health <= s.breaks) Breaks(v, by); return did;
        }

        /// <summary>Everything that shakes a creature adds up, and what it is about to do can be spoiled.</summary>
        void Balance_(Actor v, Actor by, Harm harm, float impact, HitZone zone, Vec3 push)
        {
            CreatureSpec s = Spec(v); if (v.fury > 0) impact *= 0.6f; bool preparing = v.act == Act.Coil || v.act == Act.Inhale || v.act == Act.RaiseFists || v.act == Act.Brace || v.act == Act.Exhale || v.act == Act.Grow || v.act == Act.Pulse || v.act == Act.Jam;
            if (preparing && impact >= s.interrupt * (zone == HitZone.Head || zone == HitZone.Weak ? 0.5f : 1))
            {   // drawn breath and raised fists are the best moment there is
                int slot = SlotOf(v.creature, v.act); if (slot >= 0) Cooldown(v, slot) = Math.Max(Cooldown(v, slot), Spec(v).cool[slot] * 0.6f); v.act = Act.None; v.immune = 0; v.poise = 0; Say(EventKind.Interrupted, v.index, by?.index ?? -1, v.pose.head); Reel(v, by, v.creature == Creature.Howler ? 1.5f : 1, push); return;
            }
            v.poise += impact; if (v.poise < s.poise * (1 + 0.35f * v.reels)) return; float over = v.poise / s.poise; v.poise = 0; v.reels = Math.Min(3, v.reels + 1); Reel(v, by, harm == Harm.Shock || harm == Harm.Pulse ? 1.5f : over > 1.7f ? 1.6f : 0.8f, push);
        }
        /// <summary>Off balance for a moment. The direction it was pushed in is shown to everybody.</summary>
        void Reel(Actor v, Actor by, float seconds, Vec3 push) { Vec3 way = push.SqrLength > 0.01f ? push.Normalized : v.pose.headRot.Forward * -1; Stun(v, seconds, by); if (v.act == Act.Stunned) { v.actAim = way; if (brains[v.index] is HunterBrain h) h.body.Shove(way.Flat * Math.Min(1.4f, 0.35f + seconds * 0.4f) * (v.creature == Creature.Brute || v.creature == Creature.Warden ? 0.3f : 1)); } }

        /// <summary>Single limbs give out before the whole does.</summary>
        void Limb(Actor v, Harm harm, float did, HitZone zone, Vec3 at)
        {
            if (zone == HitZone.Body || zone == HitZone.Weak || v.creature == Creature.Origin) return; int i = zone == HitZone.Head ? 0 : zone == HitZone.ArmLeft ? 1 : zone == HitZone.ArmRight ? 2 : 3; v.limbs[i] += did; float full = Spec(v).tough * (i == 0 ? 0.45f : i == 3 ? 0.35f : 0.24f), had = v.limbs[i];
            Maim hurt = i == 0 ? Maim.HurtHead : i == 1 ? Maim.HurtLeft : i == 2 ? Maim.HurtRight : Maim.HurtLegs; if (had > full * 0.45f && (v.maim & hurt) == 0) { v.maim |= hurt; Say(EventKind.Crippled, v.index, -1, at, 0, (int)hurt); }
            // Only what cuts or tears takes an arm off, never both, and not from the largest.
            if (i != 1 && i != 2 || had < full || harm != Harm.Edge && harm != Harm.Bolt && harm != Harm.Crush || (v.maim & (Maim.LostLeft | Maim.LostRight)) != 0 || !Spec(v).severs) return; Maim lost = i == 1 ? Maim.LostLeft : Maim.LostRight; v.maim |= lost; v.poise = 0; v.immune = 0; Say(EventKind.LimbLost, v.index, -1, v.pose.Hand(i - 1), 0, (int)lost); Reel(v, null, 1.3f, Vec3.Zero);
        }

        /// <summary>It has had enough, or it has only now begun. That depends on what it is.</summary>
        void Breaks(Actor v, Actor by)
        {
            switch (v.creature)
            {
                case Creature.Brute: case Creature.Warden: Rage(v, 14); break;
                case Creature.Spore: AddHazard(HazardKind.SporeCloud, v.pose.head, balance.cloudRadius * 0.8f, balance.cloudTime, v.index); Say(EventKind.SporeBurst, v.index, -1, v.pose.head, balance.cloudRadius * 0.8f); Flee(v, by); break;
                case Creature.Howler: MakeNoise(v.pose.head, 45, v.index); Say(EventKind.Scream, v.index, -1, v.pose.head, 0, 1); foreach (Brain b in brains) if (b is HunterBrain h && h.Body != v && h.Body.Up && by != null && Vec3.Distance(h.Body.pose.head, v.pose.head) < 34) h.Nudge(by.pose.head); Flee(v, by); break;
                default: if (rng.Chance(0.3f)) Rage(v, 9); else Flee(v, by); break;
            }
        }
        public void Rage(Actor v, float seconds) { v.fury = seconds; Say(EventKind.Enraged, v.index, -1, v.pose.head, seconds); MakeNoise(v.pose.head, 30, v.index); }
        void Flee(Actor v, Actor by) { if (!(brains[v.index] is HunterBrain h)) return; Say(EventKind.Fled, v.index, by?.index ?? -1, v.pose.head); h.Escape(by != null ? by.pose.head : v.pose.head, 9); }

        public void Die(Actor v, Actor by, Harm harm)
        {
            if (!v.Up || !v.Infected) return; v.health = 0; v.life = Life.Dying; Felled(v, by); v.timer = CorpseTime; v.act = Act.None; v.actTime = 0; v.hidden = 0; v.burn = Math.Min(v.burn, 3); v.fury = 0; if (by != null) by.kills++; report.kills++; Say(EventKind.Died, v.index, by?.index ?? -1, v.pose.head, 0, (int)harm); MakeNoise(v.pose.head, v.creature == Creature.Howler ? 40 : 24, -1); brains[v.index]?.Knocked(Vec3.Zero);
            if (v.creature == Creature.Spore) { AddHazard(HazardKind.SporeCloud, v.pose.head, balance.cloudRadius, balance.cloudTime * 0.7f, v.index); Say(EventKind.SporeBurst, v.index, -1, v.pose.head, balance.cloudRadius); for (int i = 0; i < level.devices.Count; i++) if (level.devices[i].kind == DeviceKind.GrowthNode && state.devices[i].item == v.index && state.devices[i].value > 0 && solo == null) state.devices[i].timer = Math.Min(state.devices[i].timer, 1); }
        }

        /// <summary>The body lies there. Alone, it is gone after a while; among players the infection does not let go of anybody: it puts them together again somewhere else.</summary>
        void StepDying(Actor a, float dt)
        {
            a.timer -= dt; if (a.timer > (solo != null ? 0 : CorpseTime - ReformTime)) return; if (solo != null) { solo.Remove(a); return; } if (a.index >= MatchState.Players) { a.used = false; a.life = Life.Out; if (breached == a.index) breached = -1; return; }
            Mend(a); a.life = Life.Turning; a.timer = balance.turning; a.chooses = true; Vec3 at = a.pose.head; float top = -999; foreach (Spot p in level.spots) { if (p.kind != SpotKind.Patrol && p.kind != SpotKind.Hide && p.kind != SpotKind.Alpha || p.room < 0) continue; float near = 40; bool seen = false; foreach (Actor o in state.actors) if (o.InPlay && o.Survivor) { near = Math.Min(near, Vec3.Distance(o.pose.head, p.position)); seen |= W.CanSee(o.pose.head, p.position + Vec3.Up * 0.8f); } float v = Math.Min(near, 26) - (seen ? 30 : 0) + rng.Range(0f, 5f); if (v > top) { top = v; at = p.position + Vec3.Up * 0.9f; } } Warp(a, at, rng.Range(-3f, 3f));
        }
        /// <summary>As good as new.</summary>
        public static void Mend(Actor a) { a.maim = 0; a.fury = a.burn = a.poise = 0; a.reels = 0; a.health = 100; a.sinceHit = 99; for (int i = 0; i < a.limbs.Length; i++) a.limbs[i] = 0; }

        /// <summary>Wounds close, but slowly, and only as long as nobody opens them again.</summary>
        void StepWounds(Actor a, float dt)
        {
            a.sinceHit += dt; a.fury = Math.Max(0, a.fury - dt); a.poise = Math.Max(0, a.poise - dt * Spec(a).poise * 0.22f); if (a.sinceHit > 14) { a.reels = Math.Max(0, a.reels - dt * 0.2f); if (a.health < 75) a.health = Math.Min(75, a.health + dt * 1.6f); }
            if (a.burn <= 0) return; a.burn = Math.Max(0, a.burn - dt * (a.pose.Has(32) ? 6 : 1)); a.flashed = Math.Max(a.flashed, 0.3f); a.hidden = 0; if ((a.burnBeat -= dt) > 0) return; a.burnBeat = 0.5f; Wound(a, a.burnBy >= 0 ? state.actors[a.burnBy] : null, Harm.Fire, balance.burnDamage * 0.5f, 0, HitZone.Body, a.pose.Chest, Vec3.Zero);
        }
        public void Ignite(Actor v, Actor by, float seconds) { if (!v.Up || !v.Infected || v.pose.Has(32)) return; if (v.burn <= 0) Say(EventKind.Ignited, v.index, by?.index ?? -1, v.pose.Chest); v.burn = Math.Max(v.burn, seconds); v.burnBy = by?.index ?? -1; }
    }
}
