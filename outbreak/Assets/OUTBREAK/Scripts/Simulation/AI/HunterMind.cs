using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>How a creature stands to the world just now. It follows from what it has been through, and it decides how it goes about things.</summary>
    public enum Stance : byte { Curious, Suspicious, Cautious, Hunting, Aggressive, Frustrated, Injured, Retreating, Territorial, Defensive }

    /// <summary>
    /// What one creature learns from somebody who is alone with it, and what it makes of that. Everything in here has been seen, heard, felt or found by
    /// this very creature; nothing asks where the player really is. It never makes a creature faster or stronger, only less easy to fool in the same way.
    /// </summary>
    public sealed partial class HunterBrain
    {
        /// <summary>Who this is. Creatures that nobody will ever meet again have a mind as well, for as long as they live.</summary>
        public Soul soul; Mind Mind_ => soul?.mind; uint Now_ => Solo.book.Now; const ushort You = Chronicle.You; ushort Here => Places.Of(m.level, me.pose.head); float Adapts => Solo.hard.adapts;
        float frustration, tellIn = 8, senseBack, circling, circled = -99, feedFor; int suspect = -1, tracked = -1, remains = -1; bool wasDuct, ledChase; ushort lostIn; float lostAt = -99, territoryUntil; readonly HashSet<int> smelled = new HashSet<int>();
        public float Frustration => frustration; public Stance Stance { get; private set; } = Stance.Curious;

        // ---- why it does what it does, for whoever wants to look

        public struct Reason { public float at; public string text; } readonly Reason[] reasons = new Reason[10]; int reasonAt; public IEnumerable<Reason> Reasons { get { for (int i = 1; i <= reasons.Length; i++) { Reason r = reasons[(reasonAt - i + reasons.Length * 2) % reasons.Length]; if (r.text != null) yield return r; } } }
        void Because(string text) { if (reasons[(reasonAt - 1 + reasons.Length) % reasons.Length].text == text) return; reasons[reasonAt] = new Reason { at = now, text = text }; reasonAt = (reasonAt + 1) % reasons.Length; }

        /// <summary>How sure it is of a habit of the player, 0..1, weighed with how fast they learn at this difficulty.</summary>
        float Habit(Known k, ushort where = 0) => Mind_ == null ? 0 : Math.Min(1, Mind_.Sure(k, You, where) * Mathx.Clamp(Adapts, 0, 1.6f));
        void Learned(Deed what, int weight, int feeling, int detail = 0, ushort? place = null) { if (Mind_ == null) return; Mind_.Live(what, Now_, You, soul.id, place ?? Here, weight, feeling, detail); Mind_.Settle(Now_); }

        /// <summary>Once every 0.13 s, right after it has looked.</summary>
        void Watch_(float dt)
        {
            if (Solo == null || Mind_ == null) return; Actor v = Solo.me; Memory k = minds[v.index]; frustration = Math.Max(0, frustration - dt * (State == HunterState.Patrol ? 0.012f : 0.003f)); if (k.visible) { soul.seen = Now_; Mind_.now.Hold(Deed.Hunted, You, k.at, now, 25, 1); if (now - senseBack > 60) { senseBack = now; if (soul.met < 250) soul.met++; Mind_.Live(Deed.Met, Now_, You, soul.id, Here, 30, 0); } else if (State >= HunterState.Chase) senseBack = now; }
            // It sees somebody get into something. That is something else than losing sight of them.
            if (now - k.seen < 1.8f && State >= HunterState.Chase || k.visible)
            {
                int into = Solo.HiddenIn; if (into >= 0 && into != tracked && Vec3.Distance(k.at, m.level.devices[into].position) < 2.2f && SeesPoint(m.level.devices[into].position + m.level.devices[into].Facing * 0.4f, 14)) { tracked = suspect = into; Because("saw them get into a locker"); Learned(Deed.Hid, 60, 10, 0); }
                Room r = m.level.RoomAt(v.pose.head); bool duct = r != null && r.style == RoomStyle.Duct; if (duct && !wasDuct && (k.visible || now - k.seen < 0.8f)) { Because("saw them go into the duct"); Learned(Deed.UsedDuct, 60, -10, 0, Places.Of(m.level.id, r.id)); } wasDuct = duct;
            }
            if (Solo.HiddenIn < 0) tracked = -1; if (State == HunterState.Chase || State == HunterState.Attack) { ledChase = true; lostIn = 0; } else if (ledChase && now - k.seen > 2.5f && lostIn == 0) { lostIn = Places.Of(m.level, k.at); lostAt = now; }
            Settle_(k); Remains_(); Mates(dt);
        }

        void Settle_(Memory k)
        {
            Temper t = Mind_.temper; float hurt = 1 - me.health / 100, wary = Wary; Stance s = State == HunterState.Retreat ? Stance.Retreating : hurt > 0.55f ? State >= HunterState.Chase && hurt > 0.75f && t[Trait.Aggression] > 0.55f ? Stance.Defensive : Stance.Injured : State == HunterState.Chase || State == HunterState.Attack ? wary > 0.5f ? Stance.Cautious : me.fury > 0 || t[Trait.Aggression] + frustration * 0.5f > 0.7f ? Stance.Aggressive : Stance.Hunting : frustration > 0.6f ? Stance.Frustrated : now < territoryUntil ? Stance.Territorial : State == HunterState.Search || State == HunterState.Investigate || State == HunterState.Listen ? wary > 0.45f ? Stance.Cautious : Stance.Suspicious : Stance.Curious;
            if (s != Stance) { Stance = s; Because("is " + s.ToString().ToLowerInvariant()); }
        }
        /// <summary>How much respect it has for whoever it hunts: from what they have done to this one.</summary>
        float Wary => Mind_ == null || Breed.Of(me.variant).boss ? 0 : Mathx.Clamp01(Habit(Known.FightsBack) * 0.45f + Habit(Known.CarriesFire) * 0.35f + Mind_.With(You)[Tie.Fear] * 0.6f + Mind_.temper[Trait.Fear] * 0.25f - Mind_.temper[Trait.Aggression] * 0.35f - frustration * 0.3f);

        /// <summary>Whoever it is after has not been found. It remembers where that was, and it does not like it.</summary>
        void GaveUp()
        {
            if (Mind_ == null || !ledChase) return; ledChase = false; frustration = Mathx.Clamp01(frustration + 0.28f + (1 - Mind_.temper[Trait.Patience]) * 0.25f); if (lostIn != 0) { Learned(Deed.Slipped, 45, -30, 0, lostIn); Mind_.Believe(Known.WayOfEscape, You, lostIn, 0.45f, Now_); } territoryUntil = now + 40; suspect = -1; Because("lost them, and remembers where");
        }
        /// <summary>It has them.</summary>
        public void Had() { if (Mind_ == null) return; ledChase = false; frustration = 0; Learned(Deed.Caught, 80, 80); Mind_.Feel(You, Tie.Fear, -0.3f); Mind_.Believe(Known.Haunt, You, Here, 0.5f, Now_); }
        /// <summary>Something has been done to it. It knows what that felt like, and who was in front of it.</summary>
        public void Suffered(Harm harm, float how)
        {
            if (Mind_ == null) return; bool fire = harm == Harm.Fire; Learned(fire ? Deed.Burnt : Deed.HurtBy, (int)Mathx.Clamp(30 + how, 30, 80), -60, (int)harm); Mind_.Feel(You, Tie.Fear, Mathx.Clamp(how / 160, 0.02f, 0.25f)); Mind_.Feel(You, Tie.Hostility, 0.12f);
        }
        public void WasStunned() { if (Mind_ == null) return; Learned(Deed.Stunned, 55, -50); Mind_.Feel(You, Tie.Fear, 0.12f); }

        // ---- looking for somebody, with what it knows

        /// <summary>How much it is drawn to look in a place, on top of what any creature would.</summary>
        float Hunch(Spot s) => Solo == null ? 0 : s.kind == SpotKind.Hide ? 1.8f * Habit(Known.HidesInLockers) + frustration * 0.4f - (Solo.plan.difficulty == Difficulty.Story ? 1.2f : 0) : 0;
        /// <summary>A place to look at that ordinary ones do not think of. A duct only with a reason: its cover has been moved, or this one has been fooled that way before. -1 = none.</summary>
        int Clue(out string why, out bool duct)
        {
            why = null; duct = false; if (Solo == null || Mind_ == null) return -1; if (suspect >= 0) { int c = suspect; suspect = -1; if (!S.devices[c].Has(DeviceFlags.Broken) && S.devices[c].value < 0.5f) { why = "goes to the locker they got into"; return NodeFor(m.level.devices[c].position, m.level.devices[c].Facing); } }
            float knows = Habit(Known.UsesDucts); int best = -1; float top = 0.5f; foreach (DeviceDef d in m.level.devices)
            {
                if (d.kind != DeviceKind.VentCover || smelled.Contains(d.id)) continue; float far = Vec3.Distance(d.position, lead); if (far > 9) continue; DeviceNow n = S.devices[d.id]; bool moved = (n.value > 0.35f || n.Has(DeviceFlags.Broken)) && Solo.MovedSince(d.id, lostAt - 25) && SeesPoint(d.position + d.Facing * 0.15f, 12); float v = (moved ? 1.5f + knows : knows > 0.28f ? knows + 0.4f : 0) - far * 0.07f; if (v <= top) continue; int at = NodeFor(d.position, d.Facing); if (at < 0 || searched.Contains(at)) continue; top = v; best = at; duct = true; why = moved ? "a duct cover has been moved" : "has lost them through a duct before"; clue = d.id; clueMoved = moved;
            }
            return best;
        }
        int clue = -1; bool clueMoved;
        /// <summary>It stands before the duct. If somebody has gone through, it learns that; if it fits, it may follow; if not, it lets them know that it is there.</summary>
        void Sniff()
        {
            int c = clue; clue = -1; if (c < 0 || Mind_ == null) return; smelled.Add(c); DeviceDef d = m.level.devices[c]; body.look = d.position; body.reachHand = 1; body.reach = d.position; if (!clueMoved) { Because("the duct is shut, nobody went through"); return; }
            Learned(Deed.UsedDuct, 50, -20, 1, Places.Of(m.level.id, d.room >= 0 ? d.room : 0)); Mind_.Believe(Known.UsesDucts, You, 0, 0.45f, Now_); Because("found the open duct"); if (body.legs.radius > 0.24f) { Solo.Sound("pound", d.position, 0.8f, 26, 0.9f); m.MakeNoise(d.position, 14, me.index); return; }
            // It goes in as far as a few steps beyond, and no further than that: it does not know where the way leads.
            Vec3 in_ = d.position - d.Facing * 1.4f; int n = Nav.Nearest(in_, 1.2f, 0.8f, 1.2f); if (n >= 0 && !Barred(Nav.nodes[n].room)) { searched.Add(n); lead = Nav.nodes[n].position; searchLeft = Math.Max(searchLeft, 1); }
        }
        /// <summary>What it found when it tore the locker open.</summary>
        void Opened_(int device)
        {
            if (Mind_ == null) return; if (Solo.HiddenIn == device || Vec3.Distance(Solo.me.pose.head, m.level.devices[device].position) < 0.8f) { Because("found them in a locker"); Learned(Deed.FoundHidden, 75, 60); Mind_.Believe(Known.HidesInLockers, You, 0, 0.5f, Now_); }
            else if (Mind_.Sure(Known.HidesInLockers, You) > 0) { Fact f = Mind_.Of(Known.HidesInLockers, You); if (f != null) f.sure *= 0.9f; Because("the locker is empty"); }
        }

        /// <summary>It has lost them once too often. It takes that out on whatever stands there: loud, and no use at all, which is the player's chance.</summary>
        bool Rampage()
        {
            if (Solo == null || frustration < 0.62f || State != HunterState.Search && State != HunterState.Listen || kind == Creature.Howler && me.variant != 0) return false; foreach (Item i in S.items) if (i.where == ItemWhere.World && i.kind != ItemKind.None && !Match.Precious(i.kind) && !i.active && Vec3.Distance(i.position, me.pose.head) < 1.7f) { Vec3 way_ = (i.position - me.pose.head).Flat; if (way_.Length < 0.05f) way_ = me.pose.headRot.Forward; i.velocity = way_.Normalized * rng.Range(3f, 5.5f) + Vec3.Up * 2; i.asleep = false; m.MakeNoise(i.position, 15, me.index); body.reach = i.position; frustration -= 0.22f; Because("throws things about"); return true; }
            foreach (DeviceDef d in m.level.devices) if ((d.kind == DeviceKind.Cabinet || d.kind == DeviceKind.Pane && !Solo.Firm(d.id)) && !S.devices[d.id].Has(DeviceFlags.Broken) && Vec3.Distance(d.position, me.pose.head) < 1.7f) { m.Break(d.id, me, d.kind == DeviceKind.Cabinet ? 9 : 1); frustration -= 0.3f; Because("breaks what is in front of it"); return true; } return false;
        }

        /// <summary>Somebody with a weapon looks straight at it, and it knows what those do. It gets out of sight and comes from somewhere else, for a while. Then it comes anyway.</summary>
        bool Flank(Actor v, float d)
        {
            if (Solo == null || Mind_ == null || Wary < 0.42f || kind == Creature.Brute || me.fury > 0) return false; if (circling > 0) { circling -= 0.016f; if (goal >= 0 && !GoTo(goal, Fast * 0.9f, 3) && !Lost && d > 2.4f) return true; circling = 0; goal = -1; return false; }
            if (now - circled < 14 || d < 3.6f || d > 11 || !minds[v.index].visible) return false; bool armed = false; for (int h = 0; h < 2; h++) { int i = v.Item(h); if (i >= 0 && (Weapon.Is(S.items[i].kind) || S.items[i].kind == ItemKind.Flare)) armed = true; } if (!armed || Vec3.Dot(v.pose.headRot.Forward, (me.pose.head - v.pose.head).Normalized) < 0.75f) return false;
            Nav.Around(me.pose.head, 7, 2, 2, m.Scratch); int best = -1; float top = -99; foreach (int i in m.Scratch) { if ((i & 3) != 0) continue; Vec3 p = Nav.nodes[i].position; if (Barred(Nav.nodes[i].room) || W.CanSee(v.pose.head, p + Vec3.Up * 0.6f)) continue; float side = 1 - Math.Abs(Vec3.Dot((p - v.pose.head).Flat.Normalized, v.pose.headRot.Forward.Flat.Normalized)); float s = side * 1.5f - Vec3.Distance(p, me.pose.head) * 0.12f - Math.Abs(Vec3.Distance(p, v.pose.head) - 5) * 0.1f; if (s > top) { top = s; best = i; } } circled = now; if (best < 0) return false; goal = best; circling = 2.5f + Wary * 2.5f; Because("does not walk into a weapon it knows"); return true;
        }

        // ---- the others

        /// <summary>One of its own lies there. It goes to look, and what killed that one may kill this one.</summary>
        void Remains_()
        {
            if (remains >= 0) { Actor r = m.Actors[remains]; if (!r.used || r.Up || State != HunterState.Investigate && State != HunterState.Listen) remains = -1; else if (Vec3.Distance(r.pose.head, me.pose.head) < 1.8f && (feedFor += 0.13f) < 4) { body.speed = 0; body.Stop(); body.look = r.pose.head; body.headLow = true; body.reach = r.pose.Chest; stateTime = Math.Min(stateTime, 1); } return; }
            if (State > HunterState.Listen) return; foreach (Actor o in m.Actors) { if (o == me || !o.used || !o.Infected || o.life != Life.Dying || smelled.Contains(1000 + o.index) || Vec3.Distance(o.pose.head, me.pose.head) > 13 || !SeesPoint(o.pose.head, 13)) continue; smelled.Add(1000 + o.index); remains = o.index; feedFor = 0; lead = o.pose.head; leadTime = now; leadTrust = 0.8f; ushort id = Solo.SoulOf(o)?.id ?? Chronicle.Nobody; Mind_.Live(Deed.SawBody, Now_, id, soul.id, Here, 55, -40); Mind_.Feel(You, Mind_.temper[Trait.Aggression] > 0.55f ? Tie.Hostility : Tie.Fear, 0.15f); Because("found one of its own dead"); Go(HunterState.Investigate); return; }
            for (int i = 0; i < Solo.scars.Count; i++) { WorldMark k = Solo.scars[i]; if (k.what != Change.Remains || k.detail != (int)kind || smelled.Contains(2000 + i) || Vec3.Distance(k.at, me.pose.head) > 7 || !SeesPoint(k.at, 7)) continue; smelled.Add(2000 + i); lead = k.at; leadTime = now; leadTrust = 0.5f; Mind_.Live(Deed.SawBody, Now_, Chronicle.Nobody, soul.id, Here, 34, -20); Because("smells what is left of one of its kind"); Go(HunterState.Investigate); return; }
        }
        /// <summary>Two of them near each other: small ones keep away from large ones, some cannot stand one another, and now and then one of them learns what the other knows.</summary>
        void Mates(float dt)
        {
            if ((tellIn -= dt) > 0 || State > HunterState.Search || State == HunterState.Attack) return; tellIn = 1.5f; foreach (Actor o in m.Actors)
            {
                if (o == me || !o.Up || !o.Infected || o.creature == Creature.Origin) continue; float d = Vec3.Distance(o.pose.head, me.pose.head); if (d > 5 || !SeesPoint(o.pose.head, 5) || !(m.brains[o.index] is HunterBrain h) || h.soul == null || h.passive) continue; float mass = m.balance.Of(me).tough, theirs = m.balance.Of(o).tough;
                if (me.variant != 0 && theirs > mass * 1.6f && State == HunterState.Patrol) { Because("keeps out of the way of something larger"); Escape(o.pose.head, 3); return; }
                if (kind != o.creature && h.State <= HunterState.Listen && State <= HunterState.Listen && !Mind_.Knows(Known.RivalIs, h.soul.id) && Mind_.temper[Trait.Aggression] + h.Mind_.temper[Trait.Aggression] > 1.05f && d < 4) { Mind_.Believe(Known.RivalIs, h.soul.id, 0, 0.7f, Now_); Mind_.Live(Deed.Rivalry, Now_, h.soul.id, soul.id, Here, 40, -30); body.look = o.pose.head; Solo.Sound("stalker_idle", me.pose.head, 0.7f, 20); m.MakeNoise(me.pose.head, 16, me.index); if (mass < theirs) { Because("gives way to a rival"); Escape(o.pose.head, 4); } else Because("drives off a rival"); tellIn = 20; return; }
                Episode best = null; float top = 25; foreach (Episode e in h.Mind_.episodes) if (e.who == You && !e.told && e.Strength(Now_) > top) { top = e.Strength(Now_); best = e; } if (best != null && Mind_.Told(best, h.soul.id, Now_) != null) { Because("learns from another one"); Mind_.Settle(Now_); tellIn = 25; return; }
            }
        }
        /// <summary>One of them has called. The others come and look, each as fast as it likes.</summary>
        public void Called(Vec3 at, Actor by) { if (State >= HunterState.Chase || State == HunterState.Retreat || passive || OnErrand || me.variant != 0 && Kin != Variant.Crawler || soul != null && Solo.SoulOf(by) is Soul s && Mind_.Knows(Known.RivalIs, s.id)) return; lead = at + new Vec3(rng.Range(-2f, 2f), 0, rng.Range(-2f, 2f)); leadTime = now; leadTrust = 0.9f; Go(HunterState.Investigate); goal = -1; Because("follows a scream"); }
    }
}
