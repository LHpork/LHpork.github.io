using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    public sealed partial class Match
    {
        // ---- doors, levers, sockets

        public Vec3 DevicePlace(int i) => place.panels[i] != null ? place.panels[i].center : level.devices[i].position;
        bool InReach(Actor a, int i, float reach = 0.75f)
        {
            if (i < 0 || i >= level.devices.Count) return false; DeviceDef d = level.devices[i]; float slack = reach + (a.connected ? 0.35f : 0.2f);
            if (a.bot && d.look == "hatch" && Vec3.FlatDistance(d.position, a.pose.head) < 1.7f && Math.Abs(d.position.y - a.pose.head.y) < 3.2f) return true; // a bot waits at the foot of the ladder until it is open
            for (int h = 0; h < 2; h++) { Vec3 p = a.pose.Hand(h); if (place.panels[i] != null ? place.panels[i].Distance(p, out _) < slack : Vec3.Distance(p, d.position) < slack + d.half.Length) return true; } return false;
        }
        static bool Fixed(DeviceNow n) => n.Has(DeviceFlags.Locked) || n.Has(DeviceFlags.Bolted) || n.Has(DeviceFlags.Jammed);
        static byte Toughness(DeviceKind k) => (byte)(k == DeviceKind.Door ? 6 : k == DeviceKind.Shutter ? 11 : k == DeviceKind.GrowthNode ? 5 : k == DeviceKind.Cabinet ? 3 : 1);

        void GripDevice(Actor a, int i, int hand)
        {
            if (!InReach(a, i)) return; DeviceNow n = state.devices[i]; DeviceDef d = level.devices[i];
            switch (d.kind)
            {
                case DeviceKind.HoldPad: if (a.Survivor && !rules.Seek && !n.Has(DeviceFlags.Done)) { n.holder = a.index; n.held = time; Say(EventKind.DeviceUsed, a.index, i, d.position); } break;
                case DeviceKind.Button: Press(a, i); break;
                default: n.holder = a.index; if (Fixed(n)) Say(EventKind.DeviceDenied, a.index, i, d.position); break;
            }
        }
        void LetGoDevice(Actor a, int i)
        {   // what slides has weight: it goes on a little, and slows down
            if (i < 0 || i >= state.devices.Length || state.devices[i].holder != a.index) return; DeviceNow n = state.devices[i]; n.holder = -1; DeviceKind k = level.devices[i].kind; float v = n.swing; n.swing = 0; if (k != DeviceKind.Door && k != DeviceKind.Shutter && k != DeviceKind.Cabinet || Math.Abs(v) < 0.3f || time - n.held > 0.25f || Fixed(n)) return; n.goal = Mathx.Clamp01(n.value + v * (k == DeviceKind.Shutter ? 0.30f : k == DeviceKind.Door ? 0.20f : 0.12f)); n.rate = Mathx.Clamp(Math.Abs(v), 0.4f, 3);
        }

        /// <summary>A hand moves something to where it wants it. How fast it may go depends on what it is.</summary>
        void TurnDevice(Actor a, int i, float value)
        {
            if (!InReach(a, i, 1.1f)) return; DeviceNow n = state.devices[i]; DeviceDef d = level.devices[i]; if (n.Has(DeviceFlags.Broken) || Fixed(n)) return; value = Mathx.Clamp01(value); float passed = Mathx.Clamp(time - n.held, 0.016f, 0.25f) * (solo != null && a == solo.me ? solo.Handy : 1); n.held = time; n.holder = a.index; if (rules.Seek && !MayTurn(a, i, ref value)) return;
            switch (d.kind)
            {
                case DeviceKind.Door: case DeviceKind.Shutter: case DeviceKind.Cabinet:
                    if (d.kind == DeviceKind.Shutter && d.name == "shutter_alpha" && state.phase == MatchPhase.HeadStart) return; float before = n.value; if (value < n.value) foreach (Actor o in state.actors) if (o.InPlay && o != a && InDoorway(i, o.pose) && d.kind != DeviceKind.Cabinet) return;
                    n.value = Mathx.MoveTowards(n.value, value, passed * (d.kind == DeviceKind.Shutter ? 1.5f : 3) * (a.creature == Creature.Brute || a.creature == Creature.Warden ? 1.5f : 1)); n.goal = -1; if (passed > 1e-4f) n.swing += ((n.value - before) / passed - n.swing) * 0.6f; if (Math.Abs(n.value - before) > 0.02f && time - n.timer > 0.5f) { n.timer = time; if (rules.Seek) Stirred(a, i); else MakeNoise(DevicePlace(i), balance.noiseDevice * 0.5f, a.index); Say(EventKind.DeviceUsed, a.index, i, DevicePlace(i), n.value); } break;
                case DeviceKind.Lever: if (!a.Survivor || n.Has(DeviceFlags.Done)) return; n.value = Mathx.MoveTowards(n.value, value, passed * 4); if (n.value > 0.95f && !n.Has(DeviceFlags.Used)) { n.Set(DeviceFlags.Used, true); Say(EventKind.LeverPulled, a.index, i, d.position); MakeNoise(d.position, balance.noiseDevice, a.index); Pulled(a, i); } break;
                case DeviceKind.Breaker: if (!a.Survivor || n.Has(DeviceFlags.Done)) return; bool was = n.value > 0.5f; n.value = Mathx.MoveTowards(n.value, value, passed * 5); if (n.value > 0.5f != was) { Say(EventKind.DeviceUsed, a.index, i, d.position, n.value); MakeNoise(d.position, balance.noiseDevice * 0.7f, a.index); } break;
                case DeviceKind.Valve: if (!a.Survivor || n.Has(DeviceFlags.Done)) return; n.value = Mathx.MoveTowards(n.value, Math.Max(n.value, value), passed * 0.22f); Squeak(a, i, n, 0.8f); break;
                case DeviceKind.Crank: if (!a.Survivor || n.Has(DeviceFlags.Done) || !CrankReady(i)) return; n.value = Mathx.MoveTowards(n.value, Math.Max(n.value, value), passed * 0.17f); Squeak(a, i, n, 1); break;
            }
        }
        void Squeak(Actor a, int i, DeviceNow n, float k) { if (time - n.timer < 0.7f) return; n.timer = time; MakeNoise(level.devices[i].position, balance.noiseDevice * k, a.index); Say(EventKind.DeviceUsed, a.index, i, level.devices[i].position, n.value); }

        void HitDevice(Actor a, int hand, int i, float speed, Vec3 at)
        {
            if (!InReach(a, i, 0.55f) || a.Infected && state.phase == MatchPhase.HeadStart) return; DeviceNow n = state.devices[i]; DeviceDef d = level.devices[i]; if (n.Has(DeviceFlags.Broken)) return; speed = Mathx.Clamp(speed, 0, 12); if (rules.Seek && Flung(a, i, speed, at)) return; if (a.Survivor && Shorted(a, hand, i, at)) return;
            switch (d.kind)
            {
                case DeviceKind.Button: if (speed > 0.3f) Press(a, i); break;
                case DeviceKind.Pane: if (speed > (a.Infected ? 2.2f : 3.6f)) Break(i, a, 9); else if (speed > 1.5f) { Say(EventKind.DoorHit, a.index, i, at, speed); MakeNoise(at, 8, a.index); } break;
                case DeviceKind.VentCover: if (speed > 1.2f) Break(i, a, 9); break;
                case DeviceKind.GrowthNode: if (time - n.held > 0.3f && n.value > 0.3f && a.Survivor && speed > 1) { n.held = time; Break(i, a, 1); } break;
                case DeviceKind.Door: case DeviceKind.Shutter: case DeviceKind.Cabinet:
                    if (!Fixed(n) && d.kind != DeviceKind.Cabinet && n.value < 0.6f && speed > 0.9f && !(d.name == "shutter_alpha" && state.phase == MatchPhase.HeadStart)) { n.goal = 1; n.rate = Mathx.Clamp(1.5f + speed * 0.3f, 2, a.creature == Creature.Brute ? 4.5f : 3.2f); Say(EventKind.DeviceUsed, a.index, i, at, 1); MakeNoise(at, balance.noiseDevice * (0.5f + speed * 0.12f), a.index); break; }
                    if (time - n.held < 0.7f || speed < 1.6f || n.value > 0.8f) break; n.held = time; if (a.Infected) Break(i, a, a.creature == Creature.Brute ? 2 : 1); else { Say(EventKind.DoorHit, a.index, i, at, speed); MakeNoise(at, 12, a.index); } break;
            }
        }

        /// <summary>Something takes damage, and gives way when it has had enough.</summary>
        public void Break(int i, Actor by, int amount)
        {
            DeviceNow n = state.devices[i]; DeviceDef d = level.devices[i]; if (solo != null && solo.Firm(i)) { Say(EventKind.DoorHit, by?.index ?? -1, i, DevicePlace(i), amount); MakeNoise(DevicePlace(i), 16, by?.index ?? -1); return; } if (!d.breakable || n.Has(DeviceFlags.Broken) || d.kind == DeviceKind.GrowthNode && n.value <= 0) return; Vec3 at = DevicePlace(i);
            if (n.health > amount) { n.health -= (byte)amount; Say(EventKind.DoorHit, by?.index ?? -1, i, at, amount); MakeNoise(at, 20, by?.index ?? -1); return; }
            n.health = 0; if (d.kind == DeviceKind.GrowthNode) { n.value = 0; Say(EventKind.DoorBroken, by?.index ?? -1, i, at); return; }
            n.Set(DeviceFlags.Broken, true); n.Set(DeviceFlags.Bolted | DeviceFlags.Jammed | DeviceFlags.Locked, false); Say(d.kind == DeviceKind.Pane ? EventKind.GlassBroken : EventKind.DoorBroken, by?.index ?? -1, i, at); MakeNoise(at, balance.noiseBreak, by?.index ?? -1); if (by != null) { by.breaks++; if (by.Infected) Earn(by, balance.pointsBreak); }
        }

        void StepDevices(float dt)
        {
            for (int i = 0; i < state.devices.Length; i++)
            {
                DeviceNow n = state.devices[i]; DeviceDef d = level.devices[i];
                switch (d.kind)
                {
                    case DeviceKind.Door: case DeviceKind.Shutter: case DeviceKind.BlastDoor: case DeviceKind.Cabinet:
                        if (n.goal >= 0) { if (n.goal < n.value && d.kind != DeviceKind.Cabinet) { bool body = false; foreach (Actor o in state.actors) if (o.InPlay && InDoorway(i, o.pose)) body = true; if (body) break; } n.value = Mathx.MoveTowards(n.value, n.goal, dt * n.rate); if (n.value == n.goal) { n.goal = -1; n.rate = 2.5f; } }
                        if ((n.Has(DeviceFlags.Bolted) || n.Has(DeviceFlags.Jammed)) && (n.lockTime -= dt) <= 0) { n.Set(DeviceFlags.Bolted | DeviceFlags.Jammed, false); n.health = Toughness(d.kind); Say(EventKind.LockdownOver, -1, i, d.position); }
                        break;
                    case DeviceKind.GrowthNode: if (n.value > 0) { if (n.timer > 0) { if (n.goal <= 0 || n.timer < 29) n.timer -= dt; n.value = Math.Min(n.goal > 0 ? n.goal : 1, n.value + dt * 0.6f); } else n.value = Math.Max(0, n.value - dt * 0.25f); } break;
                    case DeviceKind.Crank: if (!n.Has(DeviceFlags.Done) && time - n.held > 0.6f) n.value = Math.Max(0, n.value - dt * 0.025f); break;
                    case DeviceKind.Lever: if (!n.Has(DeviceFlags.Done) && time - n.held > 0.7f) { n.value = Mathx.MoveTowards(n.value, 0, dt * 1.5f); if (n.value < 0.05f) n.Set(DeviceFlags.Used, false); } break;
                    case DeviceKind.Button: if (time - n.held > 0.4f) n.value = Math.Max(0, n.value - dt * 4); break;
                    case DeviceKind.HoldPad:
                        if (n.Has(DeviceFlags.Done)) { n.value = 1; break; } bool on = n.holder >= 0 && state.actors[n.holder].Up && state.actors[n.holder].Survivor && Vec3.Distance(d.position, Nearer(state.actors[n.holder].pose, d.position)) < 0.55f; if (!on) n.holder = -1;
                        float latch = state.Count(a => a.Survivor && a.Up) <= 1 ? 32 : 14; n.value = on ? Math.Min(1, n.value + dt * (solo != null && solo.save.Rank(Skill.Hacker) > 0 ? 2.4f : 1.2f)) : Math.Max(0, n.value - dt / latch); break;
                    case DeviceKind.Platform:
                        bool weight = false; foreach (Actor o in state.actors) if (o.InPlay) { Vec3 q = o.pose.head - DevicePlace(i); if (Math.Abs(q.x) < d.half.x && Math.Abs(q.z) < d.half.z && q.y > 0 && q.y < 1.5f) weight = true; } n.value = Mathx.MoveTowards(n.value, weight ? 1 : 0, dt * (weight ? 0.22f : 0.4f)); break;
                }
            }
        }
        static Vec3 Nearer(in Pose p, Vec3 to) => Vec3.SqrDistance(p.left, to) < Vec3.SqrDistance(p.right, to) ? p.left : p.right;

        void Press(Actor a, int i)
        {
            DeviceNow n = state.devices[i]; if (time - n.held < 0.6f || !a.Survivor) return; n.held = time; n.value = 1; Say(EventKind.DeviceUsed, a.index, i, level.devices[i].position, 1); MakeNoise(level.devices[i].position, balance.noiseDevice * 0.6f, a.index); Pressed(a, i);
        }

        /// <summary>How quickly the infection takes hold of this one.</summary>
        float Pace(Actor v) => rules.infectionSpeed * (solo != null && v == solo.me ? solo.InfectionPace : 1);
        void Bolt(int i, float seconds, byte health = 0) { DeviceNow n = state.devices[i]; if (n.Has(DeviceFlags.Broken)) return; n.goal = 0; n.rate = 2.5f; n.Set(DeviceFlags.Bolted, true); n.lockTime = seconds; if (health > 0) n.health = health; }

        // ---- things to carry

        public Item Spawn(ItemKind kind, Vec3 at, float yaw = 0, byte charge = 1)
        {
            foreach (Item it in state.items) if (it.where == ItemWhere.Gone && it.kind == ItemKind.None) { it.kind = kind; it.where = ItemWhere.World; it.position = it.home = at; it.rotation = Quat.FromYaw(yaw); it.charge = charge; it.asleep = true; it.active = false; it.holder = -1; it.velocity = Vec3.Zero; it.mode = 0; it.beat = 0; it.socket = -1; it.thrower = -1; it.lost = 0; return it; }
            return null;
        }
        public static bool Precious(ItemKind k) => k >= ItemKind.FuelCell && k <= ItemKind.ChemBlue || k >= ItemKind.Serum && k <= ItemKind.Flower;
        public static byte Charges(ItemKind k) => (byte)(k == ItemKind.Medkit ? 2 : Weapon.Is(k) ? Weapon.Fresh(k) : Weapon.IsAmmo(k) ? Weapon.InBox(Weapon.AmmoOf(k)) : 1);
        public int Carries(Actor a, ItemKind k) { for (int h = 0; h < 2; h++) { int i = a.Item(h); if (i >= 0 && state.items[i].kind == k) return i; } return -1; }

        void TakeItem(Actor a, int i, int hand)
        {
            if (i < 0 || i >= state.items.Length || a.Item(hand) >= 0 || !a.Survivor && !(rules.Seek && Heft.Rolls(state.items[i].kind))) return; Item it = state.items[i]; Vec3 h = a.pose.Hand(hand); if (Heft.Rolls(it.kind)) { if (it.where == ItemWhere.World) Grasped(a, it, hand); return; } if (it.where == ItemWhere.Gone || it.kind == ItemKind.None || Vec3.Distance(it.position, h) > (a.connected ? 0.85f : 0.6f)) return;
            if (it.where == ItemWhere.Held) { if (it.holder != a.index || a.Item(1 - hand) != i) return; a.Hold(1 - hand, -1); it.hand = hand; a.Hold(hand, i); Say(EventKind.ItemTaken, a.index, i, it.position); return; } if (it.where == ItemWhere.Socket) { if (it.socket < 0 || state.devices[it.socket].Has(DeviceFlags.Done)) return; state.devices[it.socket].holds = ItemKind.None; state.devices[it.socket].item = -1; it.socket = -1; }
            if (Weapon.IsAmmo(it.kind) && it.where == ItemWhere.World) { solo?.Gathered(it); Pouch(a, it); return; } if (solo != null && solo.Pick(a, it)) return;
            if (it.kind == ItemKind.Note) { Say(EventKind.NoteFound, a.index, i, it.position, it.charge, 0, a.index); return; }
            it.where = ItemWhere.Held; it.holder = a.index; it.hand = hand; it.asleep = false; it.lost = 0; it.beat = Weapon.Is(it.kind) ? 0 : time + 9999; it.mode = 0; a.Hold(hand, i); Say(EventKind.ItemTaken, a.index, i, it.position);
        }

        void Release(Actor a, int hand, Vec3 velocity, bool thrown)
        {
            int i = a.Item(hand); if (i < 0) return; Item it = state.items[i]; if (Heft.Rolls(it.kind)) { LeftAlone(a, it, hand, velocity); return; } if (it.kind == ItemKind.Staff && Returns(a, hand, it)) return; if (thrown) velocity *= Heft.Of(it.kind).Throw; a.Hold(hand, -1); it.where = ItemWhere.World; it.holder = -1; it.position = SafePlace(a.pose.head, a.pose.Hand(hand)); it.velocity = velocity.ClampLength(11) + (thrown ? Vec3.Zero : a.pose.velocity * 0.5f); it.asleep = false; it.rest = 0; it.thrower = a.index; it.thrown = time;
            Say(thrown ? EventKind.ItemThrown : EventKind.ItemDropped, a.index, i, it.position, velocity.Length);
        }
        Vec3 SafePlace(Vec3 from, Vec3 to) { if (W.SphereCast(from, to, 0.06f, out Hit h, ColliderFlags.Minor)) return h.position; return to; }
        void DropAll(Actor a) { Release(a, 0, Vec3.Zero, false); Release(a, 1, Vec3.Zero, false); }
        void Spend(Item it) { if (it.charge > 1) { it.charge--; return; } it.charge = 0; if (it.holder >= 0) { Actor a = state.actors[it.holder]; a.Hold(it.hand, -1); } it.where = ItemWhere.Gone; it.holder = -1; it.active = false; it.kind = ItemKind.None; it.mode = 0; Say(EventKind.ItemSpent, -1, it.index, it.position); }

        void UseItem(Actor a, int hand, int target, float value, Vec3 at)
        {
            int i = a.Item(hand); if (i < 0) return; Item it = state.items[i]; if (it.active) return; Vec3 h = a.pose.Hand(hand); bool finish = value > 0.5f;
            switch (it.kind)
            {
                case ItemKind.Decoy: it.active = true; it.timer = balance.decoyTime * (solo != null ? 1 + 0.3f * solo.save.Rank(Skill.Lures) : 1); it.beat = 1.2f; break;
                case ItemKind.Flare: it.active = true; it.timer = balance.flareTime * (solo != null ? 1 + 0.3f * solo.save.Rank(Skill.Fire) : 1); it.beat = 0; Say(EventKind.FlareLit, a.index, i, h); MakeNoise(h, 8, a.index); break;
                case ItemKind.MotionDetector: it.active = true; it.timer = balance.detectorTime; it.beat = 0.6f; break;
                case ItemKind.Distraction: it.active = true; it.timer = balance.grenadeFuse + 0.6f; break;
                case ItemKind.Lockdown:
                    if (target < 0 || target >= level.devices.Count) return; DeviceKind k = level.devices[target].kind; if (k != DeviceKind.Door && k != DeviceKind.Shutter || state.devices[target].Has(DeviceFlags.Broken) || Vec3.Distance(h, DevicePlace(target)) > 2.6f || level.devices[target].name == "shutter_alpha") { Say(EventKind.DeviceDenied, a.index, target, h); return; }
                    state.devices[target].Set(DeviceFlags.Locked, false); Bolt(target, balance.lockdownTime, 14); Say(EventKind.Lockdown, a.index, target, DevicePlace(target), balance.lockdownTime); Spend(it); break;
                case ItemKind.Stabiliser: case ItemKind.Medkit: case ItemKind.Serum:
                    float need = (it.kind != ItemKind.Medkit ? balance.stabiliserTime : balance.bandageTime) * (solo != null && solo.save.Rank(Skill.Hands) > 0 ? 0.67f : 1); if (!finish) { it.beat = time; return; } if (time - it.beat < need * 0.8f) return; it.beat = time; Actor v = target >= 0 && target < state.actors.Length ? state.actors[target] : a; if (!v.used || !v.Survivor || v != a && Vec3.Distance(v.pose.Chest, h) > 1.3f) return;
                    if (it.kind == ItemKind.Serum) { v.infection = 0; v.health = 100; Say(EventKind.Injected, a.index, v.index, h); Spend(it); solo?.Cured(); return; }
                    if (it.kind == ItemKind.Stabiliser) { if (v.life == Life.Downed) { Rescue(v, a, 75); v.infection = 0; } else if (v.life == Life.Active && (v.infection > 0.02f || v.health < 99)) { v.infection = 0; v.health = Math.Min(100, v.health + 20); } else return; Say(EventKind.Injected, a.index, v.index, h); }
                    else { if (v.life != Life.Active || v.health > 99 && v.infection < 0.05f) return; v.health = Math.Min(100, v.health + balance.bandage); v.infection *= 0.5f; v.marked = 0; Say(EventKind.Bandaged, a.index, v.index, h); }
                    if (v != a) a.rescues += (ushort)(v.life == Life.Downed ? 1 : 0); report.Use(it.kind.ToString()); Spend(it); return;
                default: return;
            }
            report.Use(it.kind == ItemKind.None ? "Lockdown" : it.kind.ToString()); if (it.where != ItemWhere.Gone) Say(EventKind.ItemUsed, a.index, i, h, (int)it.kind);
        }

        void StepItems(float dt)
        {
            foreach (Item it in state.items)
            {
                if (it.where == ItemWhere.Gone || it.kind == ItemKind.None) continue;
                if (it.where == ItemWhere.Held) { Actor a = state.actors[it.holder]; it.position = a.pose.Hand(it.hand); it.rotation = a.pose.HandRot(it.hand); if (!a.Up || a.Infected) Release(a, it.hand, Vec3.Zero, false); else if (it.kind == ItemKind.Staff) StepStaff(it, dt); else if (it.kind == ItemKind.Baton) StepBaton(it, a, dt); }
                else if (it.where == ItemWhere.World) { if (Heft.Rolls(it.kind)) { StepCart(it, dt); continue; } if (it.asleep) Kicked(it); if (!it.asleep) Fly(it, dt); if (Precious(it.kind)) Mind(it, dt); }
                if (it.active) Work(it, dt);
            }
            foreach (Actor a in state.actors) if (a.used) Recovers(a, dt); foreach (Actor a in state.actors) for (int h = 0; h < 2; h++) handWas[a.index, h] = a.InPlay ? a.pose.Hand(h) : Vec3.Zero;
        }

        /// <summary>What a match needs can not be thrown out of reach: left alone where nobody gets to, it goes back to where it was found.</summary>
        void Mind(Item it, float dt)
        {
            bool bad = it.position.y < W.killY + 6 || W.WaterAt(it.position) != null && it.position.y < W.WaterAt(it.position).level - 1.2f || it.asleep && place.nav != null && place.nav.Nearest(it.position, 2, 1.6f, 2.6f) < 0; it.lost = bad ? it.lost + dt : 0;
            if (it.lost > 6) { it.lost = 0; it.position = it.home; it.velocity = Vec3.Zero; it.asleep = true; }
        }

        void Fly(Item it, float dt)
        {
            Heft w_ = Heft.Of(it.kind); float r = Math.Min(w_.radius, 0.08f); WaterVolume pool = W.WaterAt(it.position); it.velocity += Vec3.Down * (pool == null ? 9.8f : w_.floats ? Mathx.Clamp((it.position.y - pool.level + 0.03f) * 30, -7, 5) : 1.2f) * dt; if (pool != null) it.velocity *= 1 - 2.5f * dt; float left = dt; float speed = it.velocity.Length;
            if (it.thrower >= 0 && speed > 4) foreach (Actor v in state.actors) if (v.Up && v.Infected && v.index != it.thrower && Touches(it.position, v)) { Say(EventKind.ItemLanded, it.thrower, it.index, it.position, speed, (int)SurfaceType.Organic); if (it.kind == ItemKind.Wrench || it.kind == ItemKind.Bottle || it.kind == ItemKind.Mug || Precious(it.kind) || it.kind == ItemKind.Pipe || it.kind == ItemKind.Axe) { Weapon w = Weapon.Of(it.kind); float hard = Mathx.Clamp01(speed / 9); HitZone zone = Hitbox.Meets(it.position - it.velocity * 0.05f, it.position + it.velocity * 0.05f, 0.08f, v, v.pose, out HitZone z, out _) ? z : HitZone.Body; Stun(v, 0.55f, state.actors[it.thrower]); if (w != null) Wound(v, state.actors[it.thrower], w.harm, w.power * 0.8f * hard, 0, zone, it.position, it.velocity.Normalized); } it.velocity *= -0.2f; it.thrower = -1; break; }
            for (int k = 0; k < 3 && left > 1e-4f; k++)
            {
                Vec3 to = it.position + it.velocity * left; if (!W.SphereCast(it.position, to, r, out Hit h, ColliderFlags.Minor)) { it.position = to; break; }
                float part = Vec3.Distance(it.position, h.position) / Math.Max(1e-5f, it.velocity.Length * left); left *= 1 - Mathx.Clamp01(part); it.position = h.position + h.normal * 0.002f; float into = -Vec3.Dot(it.velocity, h.normal); if (into <= 0) break;
                if (into > 1.6f)
                {
                    float loud = Mathx.Clamp01(into / 7) * balance.noiseThrow; MakeNoise(it.position, loud, -1, true); Say(EventKind.ItemLanded, it.thrower, it.index, it.position, into, (int)h.solid.surface);
                    if (h.solid.device >= 0 && level.devices[h.solid.device].kind == DeviceKind.Pane && into > 5) Break(h.solid.device, it.thrower >= 0 ? state.actors[it.thrower] : null, 9); if (it.kind == ItemKind.Bottle && into > 4) { Say(EventKind.GlassBroken, it.thrower, -1, it.position); it.kind = ItemKind.None; it.where = ItemWhere.Gone; return; }
                }
                Vec3 along = Vec3.Reject(it.velocity, h.normal); float grip = W.Surface(h.solid.surface).bodyFriction; it.velocity = along * Math.Max(0, 1 - grip * 0.07f * (1 - w_.slide)) + h.normal * (into > 0.6f ? into * w_.bounce : 0);
            }
            if (it.velocity.SqrLength > 0.01f) it.rotation = (Quat.AxisAngle(Vec3.Cross(Vec3.Up, it.velocity).Normalized, it.velocity.Length * dt * 5) * it.rotation).Normalized; it.rest = it.velocity.Length < 0.25f ? it.rest + dt : 0; if (it.rest > 0) it.rotation = Quat.Slerp(it.rotation, Settled(it, Vec3.Up), Mathx.Clamp01(dt * 9)).Normalized; if (it.rest > 0.4f) { it.asleep = true; it.velocity = Vec3.Zero; it.thrower = -1; }
            if (it.position.y < W.killY) { it.position = it.home; it.velocity = Vec3.Zero; it.asleep = true; }
        }

        void Work(Item it, float dt)
        {
            it.timer -= dt; it.beat -= dt; Vec3 p = it.position;
            switch (it.kind)
            {
                case ItemKind.Pulser: if (it.timer <= 0) { it.active = false; it.timer = 0; } return;
                case ItemKind.Decoy:
                    if (it.beat <= 0) { it.beat = 0.55f; MakeNoise(p, balance.noiseDecoy, -1, true); Say(EventKind.DecoyBeep, -1, it.index, p); foreach (Actor v in state.actors) if (v.Up && v.creature == Creature.Howler && Vec3.Distance(v.pose.head, p) < 3.5f) Stun(v, 0.9f * (v.Has(Upgrade.OpenEars) ? 1.5f : 1)); } break;
                case ItemKind.Flare:
                    foreach (Actor v in state.actors) if (v.Up && v.Infected && Vec3.Distance(v.pose.head, p) < balance.flareRadius && W.CanSee(v.pose.head, p + Vec3.Up * 0.1f)) { v.slow = Math.Max(v.slow, 0.4f); v.flashed = 0.5f; v.hidden = 0; if (it.where == ItemWhere.World && ToBody(p, v.pose) < 0.35f) Ignite(v, it.thrower >= 0 ? state.actors[it.thrower] : null, 2); }
                    foreach (Hazard h in state.hazards) if (h.kind == HazardKind.Gas && h.timer > 0.1f && h.room >= 0 && level.rooms[h.room].Contains(p) && it.where == ItemWhere.World) { Explode(h, p); break; }
                    foreach (Hazard h in state.hazards) if ((h.kind == HazardKind.SporeCloud || h.kind == HazardKind.SporePatch) && Vec3.Distance(h.position, p) < h.radius + 1.2f) h.timer -= dt * 7;
                    for (int i = 0; i < level.devices.Count; i++) if (level.devices[i].kind == DeviceKind.GrowthNode && state.devices[i].value > 0.1f && place.panels[i].Distance(p, out _) < 1.4f) state.devices[i].timer -= dt * 14;
                    break;
                case ItemKind.MotionDetector:
                    if (it.beat > 0) break; it.beat = balance.detectorEvery; MakeNoise(p, 3, -1); int seen = 0; float reach = balance.detectorRange * (solo != null && solo.save.Rank(Skill.Detectors) > 0 ? 1.4f : 1);
                    foreach (Actor v in state.actors) if (v.InPlay && v.index != it.holder && v.pose.velocity.Length > 0.7f && place.acoustics.Distance(p, v.pose.head, reach * 1.5f) < reach * 1.5f && Vec3.Distance(p, v.pose.head) < reach) { seen++; Say(EventKind.DetectorBlip, -1, it.index, v.pose.head + new Vec3(rng.Range(-1.1f, 1.1f), 0, rng.Range(-1.1f, 1.1f)), 1); }
                    if (seen == 0) Say(EventKind.DetectorBlip, -1, it.index, p, 0); break;
                case ItemKind.Distraction:
                    if (it.timer > 0) break; Say(EventKind.FlashBang, it.thrower, it.index, p, balance.grenadeRadius); MakeNoise(p, 40, -1, true); Jolt(p, 3, 0.8f);
                    foreach (Actor v in state.actors) if (v.Up && Vec3.Distance(v.pose.head, p) < balance.grenadeRadius && !Blocked(p + Vec3.Up * 0.15f, v.pose.head)) { if (v.Infected) { Stun(v, balance.grenadeStun * (v.creature == Creature.Howler ? 1.4f : 1) * (v.Has(Upgrade.OpenEars) ? 1.5f : 1)); v.deaf = Math.Max(v.deaf, 5); } else if (Vec3.Distance(v.pose.head, p) < 2.5f) { v.slow = Math.Max(v.slow, 1); Say(EventKind.Screamed, v.index, -1, v.pose.head, 1); } }
                    foreach (Hazard h in state.hazards) if (h.kind == HazardKind.SporeCloud && Vec3.Distance(h.position, p) < 4) h.timer = Math.Min(h.timer, 0.4f); break;
            }
            if (it.timer <= 0) { it.active = false; Spend(it); }
        }

        // ---- things in the air and on the ground

        public Hazard AddHazard(HazardKind k, Vec3 at, float radius, float seconds, int owner = -1, int room = -1)
        {
            Hazard h = null; foreach (Hazard x in state.hazards) if (x.kind == HazardKind.None) { h = x; break; } if (h == null) { h = state.hazards[0]; foreach (Hazard x in state.hazards) if (x.timer < h.timer) h = x; }
            h.kind = k; h.position = at; h.radius = radius; h.timer = seconds; h.owner = owner; h.room = room; h.beat = 0; return h;
        }

        void StepHazards(float dt)
        {
            foreach (Hazard h in state.hazards)
            {
                if (h.kind == HazardKind.None) continue; h.timer -= dt; h.beat -= dt; bool beat = h.beat <= 0;
                if (h.timer <= 0) { if (h.kind == HazardKind.Gas) Say(EventKind.GasOver, -1, h.room, h.position); if (h.kind == HazardKind.Alarm) Say(EventKind.AlarmOver, -1, h.room, h.position); if (h.kind >= HazardKind.Vortex) EndSpell(h); h.kind = HazardKind.None; continue; }
                switch (h.kind)
                {
                    case HazardKind.SporeCloud:
                        if (beat) h.beat = 0.25f; foreach (Actor v in state.actors) if (v.Up && v.Survivor && Vec3.Distance(v.pose.head, h.position) < h.radius) { v.infection = Math.Min(1, v.infection + balance.cloudInfection * Pace(v) * dt); v.spores = h.owner; v.slow = Math.Max(v.slow, 0.3f); if ((v.coughs -= dt) < 0) { v.coughs = rng.Range(1.1f, 2.2f); MakeNoise(v.pose.head, balance.noiseVoice * 0.7f, v.index); Say(EventKind.Cough, v.index, -1, v.pose.head); } } break;
                    case HazardKind.SporePatch:
                        foreach (Actor v in state.actors) if (v.Up && v.Survivor && Math.Abs(v.pose.head.y - h.position.y) < 1.5f && Vec3.FlatDistance(v.pose.head, h.position) < h.radius) { if (v.marked < 1 && h.owner >= 0) { Earn(state.actors[h.owner], balance.pointsReveal); Say(EventKind.Echo, h.owner, v.index, v.pose.head, balance.markTime, 1, h.owner); } v.marked = balance.markTime; v.infection = Math.Min(1, v.infection + 0.035f * Pace(v) * dt); v.spores = h.owner; } break;
                    case HazardKind.Gas:
                        foreach (Actor v in state.actors) if (v.Up && v.Survivor && h.room >= 0 && level.rooms[h.room].Contains(v.pose.head)) { v.health = Math.Max(12, v.health - balance.gasDamage * dt); if ((v.coughs -= dt) < 0) { v.coughs = rng.Range(1.2f, 2.4f); MakeNoise(v.pose.head, balance.noiseVoice * 0.6f, v.index); Say(EventKind.Cough, v.index, -1, v.pose.head); } } break;
                    case HazardKind.Arc:      // it crackles for a second, then everything metal is live for an instant: be in the air
                        if (!beat) break; if (h.radius < 0.5f) { h.radius = 1; h.beat = 1.1f; break; } h.radius = 0.1f; h.beat = 3; Say(EventKind.ArcFired, -1, h.room, h.position); MakeNoise(h.position, 14, -1);
                        foreach (Actor v in state.actors) if (v.Up && level.rooms[h.room].Contains(v.pose.head) && (v.pose.flags & (4 | 8 | 16)) != 0) { if (v.Infected) { Wound(v, null, Harm.Shock, 26, 0, HitZone.Legs, v.pose.Chest, Vec3.Up); Stun(v, 1.1f); } else if (v.immune <= 0) { v.health = Math.Max(10, v.health - balance.arcDamage); v.immune = 1; Say(EventKind.Hurt, v.index, -1, v.pose.Chest, balance.arcDamage); DropAll(v); brains[v.index]?.Knocked(Vec3.Up); } } break;
                    case HazardKind.Vapor: StepVapor(h, dt, beat); break; case HazardKind.Vortex: case HazardKind.Grasp: case HazardKind.Ward: StepSpell(h, dt, beat); break;
                    case HazardKind.Fire: foreach (Actor v in state.actors) if (v.Up && v.Infected && ToBody(h.position, v.pose) < h.radius) Ignite(v, null, 3); foreach (Actor v in state.actors) if (v.Up && v.Survivor && ToBody(h.position, v.pose) < h.radius) { Hurt(v, null, 14, Vec3.Up * 1.5f + (v.pose.head - h.position).Flat.Normalized * 2); v.immune = Math.Max(v.immune, 0.8f); } break;
                    case HazardKind.Alarm: if (beat) { h.beat = 1.1f; MakeNoise(h.position, 38, -1, true); } break;
                }
            }
        }
    }
}
