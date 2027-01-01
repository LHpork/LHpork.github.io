using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>Weapons, as the host sees them. A player only says: I swung this way, I pulled this trigger. Whether anything was there is decided here.</summary>
    public sealed partial class Match
    {
        public const int ModeLive = 1, ModeOpen = 2; const float BatonCost = 9, BatonDrain = 1.4f;
        public sealed class Shot { public Ammo kind; public Vec3 at, velocity; public int by; public float age, lag; public bool done; }
        /// <summary>What is in the air right now.</summary>
        public readonly List<Shot> shots = new List<Shot>();

        Item Armed(Actor a, int hand, out Weapon w) { int i = a.Item(hand); Item it = i >= 0 ? state.items[i] : null; w = it != null ? Weapon.Of(it.kind) : null; return it; }

        // ---- striking

        /// <summary>
        /// Somebody has swung something. at: where its head met the body, by their account; swing: how it moved. A tap does nothing. The speed is
        /// believed only as far as the hand has really moved, and never through a wall.
        /// </summary>
        void SwingAt(Actor a, int hand, int target, Vec3 at, Vec3 swing, float seen)
        {
            if (!a.Survivor || target < 0 || target >= state.actors.Length) return; Item it = Armed(a, hand, out Weapon w); Actor v = state.actors[target]; if (w == null || !v.Up || !v.Infected || it.active || a.lastSwing < 0.3f + 0.1f * w.weight) return;
            Vec3 h = a.pose.Hand(hand); float slack = a.connected ? 0.4f : 0.2f; if (Vec3.Distance(at, h) > w.length + 0.15f + slack || Blocked(a.pose.head, h) || Blocked(h, at)) return; Pose then = v.history.At(Mathx.Clamp(seen, time - 0.35f, time), v.pose);
            if (!Hitbox.Meets(h, at + (at - h).Normalized * 0.1f, 0.05f + slack * 0.4f, v, then, out HitZone zone, out Vec3 where)) return;
            float speed = Math.Min(swing.Length, 9); if (a.connected) { float real = 0; for (int k = 1; k <= 4; k++) real = Math.Max(real, Vec3.Distance(a.history.At(time - k * 0.05f, a.pose).Hand(hand) - a.history.At(time - k * 0.05f, a.pose).head, a.history.At(time - k * 0.05f - 0.05f, a.pose).Hand(hand) - a.history.At(time - k * 0.05f - 0.05f, a.pose).head) / 0.05f); speed = Math.Min(speed, real * 1.7f + 1.2f); }
            bool live = it.kind == ItemKind.Baton && (it.mode & ModeLive) != 0 && it.charge >= BatonCost; if (speed < 1.6f && !live) return; a.lastSwing = 0; float k_ = Mathx.Clamp01((speed - 1.2f) / 4.2f), full = 0.25f + 0.75f * k_; Vec3 push = swing.SqrLength > 0.01f ? swing.Normalized : (then.head - a.pose.head).Normalized;
            Say(EventKind.Swung, a.index, target, where, speed, (int)it.kind); MakeNoise(where, 5 + 9 * k_, a.index); if (live) { it.charge = (byte)(it.charge - BatonCost); Say(EventKind.Zap, a.index, target, where, it.charge); Wound(v, a, Harm.Shock, 9 + 7 * k_, 24, zone, where, push); }
            if (v.Up && speed >= 1.6f) Wound(v, a, w.harm, w.power * full, w.impact * full * (0.8f + 0.12f * w.weight), zone, where, push); if (k_ > 0.3f) Wear(it, w, a);
        }
        /// <summary>Nothing lasts that was not made for this.</summary>
        void Wear(Item it, Weapon w, Actor a) { if (it.kind == ItemKind.Bottle) { Say(EventKind.GlassBroken, a.index, -1, it.position); Spend(it); return; } if (w.lasts == 0) return; if (it.charge > 1) it.charge--; else { Say(EventKind.ItemSpent, a.index, it.index, it.position, 1, (int)it.kind); MakeNoise(it.position, 12, a.index); it.charge = 0; Spend(it); } }

        // ---- firing

        void FireAt(Actor a, int hand, Vec3 from, Vec3 dir, float seen)
        {
            if (!a.Survivor) return; Item it = Armed(a, hand, out Weapon w); if (w == null) return; Vec3 h = a.pose.Hand(hand); if (Vec3.Distance(from, h) > 0.9f) from = h; from = SafePlace(a.pose.head, SafePlace(a.pose.head, h) + (from - h)); dir = dir.SqrLength > 0.01f ? dir.Normalized : a.pose.HandRot(hand).Forward;
            if (it.kind == ItemKind.Baton) { bool on = (it.mode & ModeLive) == 0 && it.charge >= BatonCost; it.mode = (byte)(on ? it.mode | ModeLive : it.mode & ~ModeLive); it.beat = 1; Say(on ? EventKind.Zap : EventKind.Dry, a.index, -1, h, it.charge, (int)it.kind); MakeNoise(h, on ? 7 : 2, a.index); return; }
            if (it.kind == ItemKind.Staff) { Cast(a, hand, it, from, dir); return; }
            if (!w.Fires) return; if (it.Open || Weapon.Left(it.kind, it.charge) == 0) { Say(EventKind.Dry, a.index, it.index, h, 0, (int)it.kind); if (Weapon.Left(it.kind, it.charge) == 0) Breech(a, hand, true); return; } if (time < it.beat) return; it.beat = time + w.every;
            it.charge--; report.Use(w.name); float yaw = (float)Math.Atan2(dir.x, dir.z), pitch = (float)Math.Asin(Mathx.Clamp(dir.y, -1, 1)); Say(EventKind.Shot, a.index, it.index, from, yaw, (int)(pitch * 10000)); float lag = Mathx.Clamp(time - seen, 0, 0.3f);
            switch (it.kind)
            {
                case ItemKind.FlareGun: shots.Add(new Shot { kind = Ammo.Shell, at = from, velocity = dir * 26, by = a.index, lag = lag }); MakeNoise(from, 34, a.index); break;
                case ItemKind.BoltGun: shots.Add(new Shot { kind = Ammo.Bolt, at = from, velocity = dir * 42, by = a.index, lag = lag }); MakeNoise(from, 24, a.index); break;
                case ItemKind.Disperser: Vec3 to = from + dir * 2.1f; if (W.SphereCast(from, to, 0.1f, out Hit wall, ColliderFlags.SeeThrough | ColliderFlags.Minor)) to = wall.position + wall.normal * 0.15f; Ammo load = Weapon.Loaded(it.charge); AddHazard(HazardKind.Vapor, to, 1.7f, 5.5f, a.index, (int)load); Say(EventKind.Vapor, a.index, -1, to, 1.7f, (int)load); MakeNoise(from, 8, a.index); break;
                case ItemKind.Pulser: Pulsate(a, it, from); break;
            }
        }

        void Pulsate(Actor a, Item it, Vec3 at)
        {
            const float range = 6.5f; it.active = true; it.timer = Weapon.Of(it.kind).every; Say(EventKind.PulseWave, a.index, it.index, at, range); MakeNoise(at, 30, a.index);
            foreach (Actor v in state.actors) if (v.Up && v.Infected && Vec3.Distance(v.pose.Chest, at) < range && !Blocked(at, v.pose.Chest)) { Vec3 away = (v.pose.Chest - at).Normalized; Wound(v, a, Harm.Pulse, 22, 60, HitZone.Body, v.pose.Chest, away); v.immune = 0; Stun(v, 2.4f, a); v.deaf = Math.Max(v.deaf, 5); }
            foreach (Hazard h in state.hazards) if ((h.kind == HazardKind.SporeCloud || h.kind == HazardKind.Alarm || h.kind == HazardKind.Arc) && Vec3.Distance(h.position, at) < range) h.timer = Math.Min(h.timer, 0.3f);
        }

        void StepShots(float dt)
        {
            for (int i = shots.Count - 1; i >= 0; i--) { Shot s = shots[i]; s.age += dt; s.velocity += Vec3.Down * ((s.kind == Ammo.Shell ? 5 : 3) * dt); Vec3 to = s.at + s.velocity * dt; bool wall = W.SphereCast(s.at, to, 0.02f, out Hit h, ColliderFlags.Minor); if (wall) to = h.position; if (!Struck(s, s.at, to) && wall) Lands(s, h); s.at = to; if (s.done || s.age > 4 || s.at.y < W.killY) shots.RemoveAt(i); }
        }
        bool Struck(Shot s, Vec3 from, Vec3 to)
        {
            Actor a = state.actors[s.by]; Actor best = null; float near = 1e9f; HitZone zone = HitZone.Body; Vec3 at = to; foreach (Actor v in state.actors) { if (!v.Up || !v.Infected) continue; Pose then = s.lag > 0.02f ? v.history.At(time - s.lag, v.pose) : v.pose; if (!Hitbox.Meets(from, to, 0.04f, v, then, out HitZone z, out Vec3 p)) continue; float d = Vec3.Distance(from, p); if (d < near) { near = d; best = v; zone = z; at = p; } }
            if (best == null) return false; s.done = true; Vec3 way = s.velocity.Normalized; Say(EventKind.ShotHit, s.by, best.index, at, 0, (int)s.kind); if (s.kind == Ammo.Bolt) { Wound(best, a, Harm.Bolt, 64, 40, zone, at, way); return true; }
            Wound(best, a, Harm.Fire, 30, 22, zone, at, way); Ignite(best, a, 4.5f); best.flashed = 1; Burning(at - way * 0.2f, way * -1.2f, 7, s.by); return true;
        }
        void Lands(Shot s, Hit h)
        {
            s.done = true; Say(EventKind.ShotHit, s.by, -1, h.position, h.solid.device, (int)s.kind); MakeNoise(h.position, 14, -1, true); Actor a = state.actors[s.by]; int d = h.solid.device;
            if (s.kind == Ammo.Shell) { Burning(h.position + h.normal * 0.08f, h.normal * 0.8f, 16, s.by); if (d >= 0 && level.devices[d].kind == DeviceKind.GrowthNode) state.devices[d].timer = Math.Min(state.devices[d].timer, solo != null && solo.Firm(d) ? state.devices[d].timer : 1.5f); return; }
            if (d >= 0) { DeviceKind k = level.devices[d].kind; DeviceNow n = state.devices[d]; if (k == DeviceKind.Pane || k == DeviceKind.VentCover || k == DeviceKind.GrowthNode) Break(d, a, 4); else if (Fixed(n) && !n.Has(DeviceFlags.Locked)) { n.Set(DeviceFlags.Bolted | DeviceFlags.Jammed, false); Say(EventKind.DoorHit, a.index, d, h.position, 6); } else Break(d, a, 2); }
            if (rng.Chance(0.6f)) { Item b = Spawn(ItemKind.Bolts, h.position + h.normal * 0.06f, (float)Math.Atan2(h.normal.x, h.normal.z), 1); if (b != null) { b.asleep = false; b.velocity = h.normal * 0.6f; } }        // some of them can be pulled out again
        }
        /// <summary>A flare lies there and burns: the same fire as one that is lit by hand.</summary>
        void Burning(Vec3 at, Vec3 velocity, float seconds, int by) { Item f = Spawn(ItemKind.Flare, at, 0, 1); if (f == null) return; f.active = true; f.timer = seconds; f.asleep = false; f.velocity = velocity; f.thrower = -1; Say(EventKind.FlareLit, by, f.index, at); }

        // ---- loading, stowing

        /// <summary>Opens what has to be open to load it, or closes it again.</summary>
        void Breech(Actor a, int hand, bool open) { Item it = Armed(a, hand, out Weapon w); if (it != null && it.kind == ItemKind.Staff) { it.mode = (byte)((it.mode + 1) % SpellInfo.Count); Say(EventKind.SpellTurned, a.index, it.index, a.pose.Hand(hand), 0, it.mode); return; } if (w == null || !w.Fires || it.active || open == (it.Open)) return; it.mode = (byte)(open ? it.mode | ModeOpen : it.mode & ~ModeOpen); it.beat = time + 0.25f; Say(EventKind.Opened, a.index, it.index, a.pose.Hand(hand), open ? 1 : 0, (int)it.kind); MakeNoise(a.pose.Hand(hand), 4, a.index); }

        /// <summary>Takes one round, cartridge or cell out of the pouch.</summary>
        void TakeRound(Actor a, int hand, int which) { if (!a.Survivor || which < 0 || which >= a.ammo.Length || a.ammo[which] == 0 || a.Item(hand) >= 0) return; Item it = Spawn(Weapon.ItemOf((Ammo)which), a.pose.Hand(hand), 0, 1); if (it == null) return; a.ammo[which]--; Into(a, hand, it); it.mode = 1; Say(EventKind.Stowed, a.index, it.index, a.pose.Hand(hand), 0, (int)it.kind); }
        void Into(Actor a, int hand, Item it) { it.where = ItemWhere.Held; it.holder = a.index; it.hand = hand; it.asleep = false; it.beat = 0; it.lost = 0; a.Hold(hand, it.index); }

        /// <summary>What this hand holds goes into the weapon in the other.</summary>
        void Load(Actor a, int hand)
        {
            Item round = Armed(a, hand, out _), gun = Armed(a, 1 - hand, out Weapon w); if (round == null || gun == null || w == null || !Weapon.IsAmmo(round.kind) || Vec3.Distance(a.pose.left, a.pose.right) > 0.75f + (a.connected ? 0.25f : 0)) return; Ammo k = Weapon.AmmoOf(round.kind); if (!w.Takes(k)) return; int left = Weapon.Left(gun.kind, gun.charge);
            switch (gun.kind)
            {
                case ItemKind.Baton: if (gun.charge > 92) return; gun.charge = 100; break; case ItemKind.Pulser: if (left >= w.holds) return; gun.charge = (byte)w.holds; gun.active = false; gun.mode = 0; break;
                case ItemKind.Disperser: if (left >= w.holds && Weapon.Loaded(gun.charge) == k) return; gun.charge = Weapon.Cartridge(k, w.holds); gun.mode = 0; break;
                default: if (left >= w.holds || !gun.Open) return; gun.charge++; break;
            }
            Say(EventKind.Loaded, a.index, gun.index, a.pose.Hand(1 - hand), gun.charge, (int)gun.kind); MakeNoise(a.pose.Hand(hand), 5, a.index); Vanish(round);
        }
        void Vanish(Item it) { if (it.holder >= 0) state.actors[it.holder].Hold(it.hand, -1); it.where = ItemWhere.Gone; it.kind = ItemKind.None; it.holder = -1; it.active = false; it.charge = 0; it.mode = 0; }

        /// <summary>To the hip, or from there.</summary>
        void Stow(Actor a, int hand) { Item it = Armed(a, hand, out Weapon w); if (it == null || !a.Survivor) return; if (Weapon.IsAmmo(it.kind)) { Pouch(a, it); return; } if (w == null || !w.hip || it.active && it.kind != ItemKind.Pulser) return; int s = a.hip[hand].kind == ItemKind.None ? hand : a.hip[1 - hand].kind == ItemKind.None ? 1 - hand : -1; if (s < 0) return; if (it.kind == ItemKind.Staff) hung[a.index, s] = it.mode; else if (a.Item(1 - hand) >= 0 && state.items[a.Item(1 - hand)].kind == ItemKind.Staff && a.hip[1 - s].kind != ItemKind.None) { Say(EventKind.DeviceDenied, a.index, -1, a.pose.Hand(hand)); return; } a.hip[s] = (it.kind, it.charge); Say(EventKind.Stowed, a.index, -1, a.pose.Hand(hand), 1, (int)it.kind); Vanish(it); }
        void Draw(Actor a, int hand, int side) { if (!a.Survivor || side < 0 || side > 1 || a.Item(hand) >= 0 || a.hip[side].kind == ItemKind.None) return; Item it = Spawn(a.hip[side].kind, a.pose.Hand(hand), 0, a.hip[side].charge); if (it == null) return; if (it.kind == ItemKind.Staff) it.mode = (byte)(hung[a.index, side] % SpellInfo.Count); a.hip[side] = (ItemKind.None, 0); Into(a, hand, it); Say(EventKind.Stowed, a.index, it.index, a.pose.Hand(hand), 0, (int)it.kind); }
        /// <summary>Everything that goes with a weapon is kept in the pouch, up to what fits. What does not fit stays where it is.</summary>
        bool Pouch(Actor a, Item it) { int k = (int)Weapon.AmmoOf(it.kind), room = Weapon.Most((Ammo)k) - a.ammo[k], n = Math.Min(room, Math.Max(1, (int)it.charge)); if (n <= 0) { Say(EventKind.DeviceDenied, a.index, -1, it.position); return true; } a.ammo[k] = (byte)(a.ammo[k] + n); Say(EventKind.Stowed, a.index, it.index, it.position, n, (int)it.kind); if (n >= it.charge) Vanish(it); else it.charge = (byte)(it.charge - n); return true; }

        /// <summary>Current flows as long as it is switched on; near a live panel it flows back.</summary>
        void StepBaton(Item it, Actor a, float dt)
        {
            it.beat -= dt; if (it.beat > 0) return; it.beat = 0.5f; if ((it.mode & ModeLive) != 0) { it.charge = (byte)Math.Max(0, it.charge - (rng.Chance(BatonDrain * 0.5f) ? 1 : 0)); if (it.charge < BatonCost) { it.mode = 0; Say(EventKind.Dry, a.index, it.index, it.position, 0, (int)it.kind); } else MakeNoise(it.position, 4, a.index); return; }
            if (it.charge >= 100) return; foreach (DeviceDef d in level.devices) if (Station(d) && Vec3.Distance(d.position, it.position) < 0.6f) { it.charge = (byte)Math.Min(100, it.charge + 6); Say(EventKind.Recharged, a.index, d.id, it.position, it.charge); MakeNoise(it.position, 5, a.index); return; }
        }
        /// <summary>Where something can be charged: at a panel, as long as it has power.</summary>
        public bool Station(DeviceDef d) => (d.kind == DeviceKind.Terminal || d.kind == DeviceKind.Breaker || d.kind == DeviceKind.CardReader) && d.room >= 0 && state.Powered(level.rooms[d.room].zone) && !state.devices[d.id].Has(DeviceFlags.Broken);

        /// <summary>Current through a machine: what holds a door lets go, what shrieks falls silent.</summary>
        bool Shorted(Actor a, int hand, int i, Vec3 at)
        {
            Item it = Armed(a, hand, out _); if (it == null || it.kind != ItemKind.Baton || (it.mode & ModeLive) == 0 || it.charge < BatonCost || a.lastSwing < 0.4f) return false; a.lastSwing = 0; DeviceNow n = state.devices[i]; DeviceDef d = level.devices[i]; it.charge = (byte)(it.charge - BatonCost); Say(EventKind.Zap, a.index, -1, at, it.charge, 1000 + i); MakeNoise(at, 14, a.index);
            if (n.Has(DeviceFlags.Bolted) || n.Has(DeviceFlags.Jammed)) { n.Set(DeviceFlags.Bolted | DeviceFlags.Jammed, false); n.health = Toughness(d.kind); Say(EventKind.LockdownOver, a.index, i, d.position); } foreach (Hazard h in state.hazards) if ((h.kind == HazardKind.Alarm || h.kind == HazardKind.Arc) && (h.room == d.room || Vec3.Distance(h.position, at) < 4)) h.timer = Math.Min(h.timer, 0.2f); return true;
        }

        /// <summary>What hangs in the air after a cartridge.</summary>
        void StepVapor(Hazard h, float dt, bool beat)
        {
            Ammo k = (Ammo)h.room; Actor by = h.owner >= 0 ? state.actors[h.owner] : null; if (k == Ammo.Clean) { foreach (Hazard o in state.hazards) if ((o.kind == HazardKind.SporeCloud || o.kind == HazardKind.SporePatch) && Vec3.Distance(o.position, h.position) < o.radius + h.radius) o.timer -= dt * 12; for (int i = 0; i < level.devices.Count; i++) if (level.devices[i].kind == DeviceKind.GrowthNode && state.devices[i].value > 0.1f && place.panels[i].Distance(h.position, out _) < h.radius && !(solo != null && solo.Firm(i))) state.devices[i].timer -= dt * 9; }
            if (!beat) return; h.beat = 0.5f; foreach (Actor v in state.actors)
            {
                if (!v.Up || Vec3.Distance(v.pose.Chest, h.position) > h.radius + 0.25f) continue; if (v.Survivor) { if (k == Ammo.Clean) v.infection = Math.Max(0, v.infection - 0.05f); continue; }
                switch (k) { case Ammo.Daze: Wound(v, by, Harm.Chem, 3, 13, HitZone.Body, v.pose.Chest, Vec3.Zero); break; case Ammo.Slow: v.slow = Math.Max(v.slow, 3); Wound(v, by, Harm.Chem, 2, 0, HitZone.Body, v.pose.Chest, Vec3.Zero); break; case Ammo.Clean: Wound(v, by, Harm.Chem, v.creature == Creature.Spore ? 11 : 4, v.creature == Creature.Spore ? 12 : 3, HitZone.Body, v.pose.Chest, Vec3.Zero); break; default: v.deaf = Math.Max(v.deaf, 5); v.blind = 5; (brains[v.index] as HunterBrain)?.Lose(); break; }
            }
        }

        /// <summary>Gas and open fire.</summary>
        void Explode(Hazard gas, Vec3 at)
        {
            gas.timer = 0.05f; Say(EventKind.FlashBang, -1, -1, at, 6, 1); MakeNoise(at, 60, -1); foreach (Actor v in state.actors) { if (!v.Up) continue; float d = Vec3.Distance(v.pose.Chest, at); bool inside = level.rooms[gas.room].Contains(v.pose.head); if (d > 7 || !inside && Blocked(at, v.pose.Chest)) continue; Vec3 away = (v.pose.Chest - at).Normalized; if (v.Infected) { Wound(v, null, Harm.Crush, Mathx.Lerp(110, 35, d / 7), 90, HitZone.Body, v.pose.Chest, away); Ignite(v, null, 5); } else Hurt(v, null, Mathx.Lerp(75, 15, d / 7), away * 5 + Vec3.Up * 2); }
        }
    }
}
