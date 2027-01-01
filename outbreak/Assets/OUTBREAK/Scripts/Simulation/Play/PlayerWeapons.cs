using System;

namespace Outbreak.Simulation
{
    /// <summary>
    /// A weapon in the hand. It has weight: it follows the hand a little late, so that a heavy one has to be swung and not flicked. What it meets is
    /// told to the host, and only what the host answers is shown: a buzz in the hand is all that comes before.
    /// </summary>
    public sealed partial class PlayerBody
    {
        sealed class Arm { public ItemKind kind; public Quat follows = Quat.Identity; public Vec3 tip, was, speed; public bool known; public float quiet, kick, fireIn, off, hum; }
        readonly Arm[] armed = { new Arm(), new Arm() };
        /// <summary>At a desk: the point that is aimed at. With a headset the hand itself aims.</summary>
        public Vec3? sight;
        /// <summary>How fast the head of what this hand holds moves, against the body.</summary>
        public float Speed(int h) => armed[h].speed.Length;
        /// <summary>How a weapon is turned on the display: late by its weight, and thrown up by a shot.</summary>
        public Quat Drawn_(int h) => armed[h].known ? armed[h].follows * Quat.AxisAngle(Vec3.Right, -0.32f * armed[h].kick) : pose.HandRot(h);
        public float Kick(int h) => armed[h].kick;

        /// <summary>Where the hips are: one weapon hangs at each.</summary>
        public Vec3 Hip(int side) => arms.head + Quat.FromYaw(arms.headRotation.Yaw) * new Vec3(side == 0 ? -0.24f : 0.24f, -0.47f, 0.01f);
        /// <summary>The hip this hand is at, or -1.</summary>
        public int AtHip(int h) { for (int s = 0; s < 2; s++) if (Vec3.Distance(Real(h), Hip(s)) < 0.15f + settings.reach * 0.05f) return s; return -1; }
        bool AtWaist(int h) => Vec3.Distance(Real(h), arms.head + Vec3.Down * 0.36f + Vec3.FromYaw(arms.headRotation.Yaw) * 0.03f) < 0.25f;

        /// <summary>An empty hand at the waist, while the other holds something that is not full: takes out what goes into it. At the hip: takes the weapon from there.</summary>
        bool FromBody(int h, Actor a)
        {
            if (!a.Survivor) return false; int s = AtHip(h); int other = a.Item(1 - h); if (AtWaist(h) || s >= 0) { int k = other >= 0 ? Wants(a, state.items[other]) : -1; if (k >= 0) { send(new Command { kind = CommandKind.Round, hand = h, target = k }); grasps[h].itemQuiet = 0.25f; Shake(h, 0.5f, 0.05f); return true; } }
            if (s < 0 || a.hip[s].kind == ItemKind.None) return false; send(new Command { kind = CommandKind.Draw, hand = h, target = s }); grasps[h].itemQuiet = 0.3f; Shake(h, 0.7f, 0.06f); return true;
        }
        /// <summary>Which ammunition from the pouch would go into this weapon now, -1 = none.</summary>
        public static int Wants(Actor a, Item gun)
        {
            Weapon w = Weapon.Of(gun.kind); if (w == null || w.ammo < 0) return -1; int left = Weapon.Left(gun.kind, gun.charge); if (gun.kind == ItemKind.Baton ? gun.charge > 60 : gun.kind == ItemKind.Disperser ? left > 0 && !gun.Open : left >= w.holds) return -1;
            if (gun.kind == ItemKind.Disperser) { int last = (int)Weapon.Loaded(gun.charge); if (left == 0 && a.ammo[last] > 0) return last; for (int n = 1; n < 4; n++) { int i = (int)Ammo.Daze + (last - (int)Ammo.Daze + n) % 4; if (a.ammo[i] > 0) return i; } return -1; } for (int i = 0; i < a.ammo.Length; i++) if (a.ammo[i] > 0 && w.Takes((Ammo)i)) return i; return -1;
        }

        /// <summary>One frame with something in the hand that can strike or fire. true: the trigger belongs to it.</summary>
        bool Fights(int h, Actor a, Item it, in RigInput rig, bool trigger, float dt)
        {
            Weapon w = Weapon.Of(it.kind); Arm m = armed[h]; Grasp g = grasps[h]; if (m.kind != it.kind) { m.kind = it.kind; m.known = false; m.kick = 0; } if (w == null) { Quat to = arms.ToWorld((h == 0 ? rig.body.leftRot : rig.body.rightRot).Safe()); m.follows = m.known ? Quat.Slerp(m.follows, to, Mathx.Damp(0.002f + 0.03f * Heft.Of(it.kind).Lag, dt)) : to; m.known = true; return false; }
            Quat now = pose.HandRot(h); if (last.body.head == default) now = Quat.Identity; now = arms.ToWorld((h == 0 ? rig.body.leftRot : rig.body.rightRot).Safe()); m.quiet -= dt; m.fireIn -= dt; m.kick = Math.Max(0, m.kick - dt * 5); if (!m.known) m.follows = now; else m.follows = Quat.Slerp(m.follows, now, Mathx.Damp(0.004f + 0.011f * w.weight, dt));
            ThingShow.InHand(it.kind, h, out Vec3 at, out Quat turn); Vec3 hand = HandAt(h), tip = hand + m.follows * (at + turn * ThingShow.Tip(it.kind)), seen = Quat.FromYaw(-arms.yaw) * (tip - arms.head); if (m.known && dt > 0) m.speed = Vec3.Lerp(m.speed, (seen - m.was) / dt, 0.55f); else m.speed = Vec3.Zero; Vec3 before = m.known ? m.tip : tip; m.was = seen; m.tip = tip; bool steady = m.known; m.known = true;
            if (steady && !guided[h]) Sweeps(h, a, it, w, hand, before, tip, Quat.FromYaw(arms.yaw) * m.speed);
            if (it.kind == ItemKind.Baton && (it.mode & Match.ModeLive) != 0 && (m.hum -= dt) <= 0) { m.hum = 0.1f; Shake(h, 0.07f, 0.02f); }
            if (it.kind == ItemKind.Staff) { Casts(h, it, rig, trigger && !g.triggerWas, now, tip); return true; }
            if (!w.Fires && it.kind != ItemKind.Baton) return false; bool shot = trigger && !g.triggerWas; if (w.Fires && rig.High(h) && h == Main && !highWas) { highWas = true; send(new Command { kind = CommandKind.Breech, hand = h, target = -1, value = it.Open ? 0 : 1 }); Shake(h, 0.4f, 0.04f); } if (h == Main && !rig.High(h)) highWas = false;
            bool open = it.Open; int left = Weapon.Left(it.kind, it.charge); if (open && left > 0 && (shot || Speed(h) > 3.2f && m.quiet <= 0)) { m.quiet = 0.5f; send(new Command { kind = CommandKind.Breech, hand = h, target = -1, value = 0 }); Shake(h, 0.7f, 0.05f); return true; }
            if (it.kind == ItemKind.Disperser ? !trigger : !shot) return true; if (m.fireIn > 0 || it.active) { if (shot) Shake(h, 0.15f, 0.08f); return true; } m.fireIn = it.kind == ItemKind.Baton ? 0.2f : w.every; Vec3 mouth = tip, way = Barrel(h, now, mouth);
            send(new Command { kind = CommandKind.Fire, hand = h, target = -1, position = mouth, direction = way }); if (it.kind == ItemKind.Baton || open || left == 0) { Shake(h, 0.35f, 0.04f); return true; } m.kick = Math.Min(1, m.kick + w.kick); Shake(h, 0.45f + 0.55f * w.kick, 0.05f + 0.09f * w.kick); if (Steadies(h)) Shake(1 - h, 0.35f + 0.3f * w.kick, 0.06f); return true;
        }
        bool highWas;
        /// <summary>A staff: the trigger casts where the hand points, the button above it goes on to the next spell.</summary>
        void Casts(int h, Item it, in RigInput rig, bool shot, Quat now, Vec3 tip)
        {
            Arm m = armed[h]; if (h == Main) { if (rig.High(h) && !highWas) { highWas = true; send(new Command { kind = CommandKind.Breech, hand = h, target = -1 }); Shake(h, 0.35f, 0.04f); } if (!rig.High(h)) highWas = false; }
            if (!shot) return; SpellInfo k = SpellInfo.Of(it.mode); if (m.fireIn > 0) { Shake(h, 0.12f, 0.05f); return; } m.fireIn = Math.Min(k.rest, 0.35f); send(new Command { kind = CommandKind.Fire, hand = h, target = -1, position = tip, direction = Barrel(h, now, tip) }); if (it.charge < k.cost) { Shake(h, 0.2f, 0.04f); return; } m.fireIn = k.rest; m.kick = Math.Min(1, m.kick + 0.4f); Shake(h, 0.75f, 0.12f);
        }
        /// <summary>The other hand is under the barrel.</summary>
        bool Steadies(int h) { Vec3 d = HandAt(1 - h) - HandAt(h); float l = d.Length; return Me != null && Me.Item(1 - h) < 0 && l > 0.12f && l < 0.55f && Vec3.Dot(d / l, arms.ToWorld((h == 0 ? last.body.leftRot : last.body.rightRot).Safe()).Forward) > 0.6f; }
        Vec3 Barrel(int h, Quat now, Vec3 mouth) { if (sight.HasValue && Vec3.Distance(sight.Value, mouth) > 0.4f) return (sight.Value - mouth).Normalized; if (Steadies(h)) { Vec3 d = (HandAt(1 - h) - HandAt(h)).Normalized; return (now.Forward * 0.65f + d * 0.35f).Normalized; } return now.Forward; }

        /// <summary>What the head of a weapon has passed through since the last frame.</summary>
        void Sweeps(int h, Actor a, Item it, Weapon w, Vec3 hand, Vec3 before, Vec3 tip, Vec3 swing)
        {
            Arm m = armed[h]; if (m.quiet > 0 || it.active && it.kind != ItemKind.Baton) return; float speed = swing.Length; bool live = it.kind == ItemKind.Baton && (it.mode & Match.ModeLive) != 0; float need = 1.7f; if (speed < need && !live) return;
            foreach (Actor v in state.actors)
            {
                if (!v.Up || !v.Infected || Vec3.SqrDistance(v.pose.Chest, tip) > 6) continue; if (!Hitbox.Meets(before, tip, 0.05f + settings.assist * 0.04f, v, v.pose, out _, out Vec3 where) && !Hitbox.Meets(hand, tip, 0.04f + settings.assist * 0.04f, v, v.pose, out _, out where)) continue;
                Vec3 off = where - hand; if (off.Length > w.length + 0.12f) where = hand + off.Normalized * (w.length + 0.1f); m.quiet = 0.32f + 0.1f * w.weight; send(new Command { kind = CommandKind.Swing, hand = h, target = v.index, position = where, direction = swing.ClampLength(12) }); Shake(h, Mathx.Clamp(speed / 7, 0.3f, 1), 0.05f + 0.03f * w.weight); return;
            }
            if (speed < 2.2f || !place.world.SphereCast(hand, tip, 0.015f, out Hit wall, ColliderFlags.Minor)) return; m.quiet = 0.35f; Vec3 p = wall.position; Shake(h, Mathx.Clamp(speed / 8, 0.25f, 0.9f), 0.045f); if (wall.solid.device >= 0 && wall.solid.device < state.devices.Length) send(new Command { kind = CommandKind.Hit, hand = h, target = wall.solid.device, value = Math.Min(12, speed + w.weight), position = p }); else moved(new MoveEvent { kind = MoveEventKind.Touch, hand = h, position = p, normal = wall.normal, speed = Math.Min(8, speed), surface = wall.solid.surface, device = -1 });
        }

        /// <summary>At a desk: a blow along the gaze. true: a creature was in the way.</summary>
        public bool Blow(int h, Vec3 look)
        {
            Actor a = Me; int i = a?.Item(h) ?? -1; Weapon w = i >= 0 ? Weapon.Of(state.items[i].kind) : null; if (w == null) return false; Vec3 e = arms.head, hand = HandAt(h); float far = 1.0f + w.length, near = 99; int who = -1; Vec3 at = default;
            foreach (Actor v in state.actors) if (v.Up && v.Infected && Vec3.Distance(v.pose.Chest, e) < far + 1 && Hitbox.Meets(e, e + look * far, 0.13f, v, v.pose, out _, out Vec3 p)) { float d = Vec3.Distance(p, e); if (d < near) { near = d; who = v.index; at = p; } }
            if (who < 0) return false; Vec3 off = at - hand; if (off.Length > w.length + 0.1f) at = hand + off.Normalized * (w.length + 0.1f); armed[h].quiet = 0.3f; send(new Command { kind = CommandKind.Swing, hand = h, target = who, position = at, direction = look * 6.5f }); Shake(h, 0.8f, 0.07f); return true;
        }

        /// <summary>A round in this hand goes into the weapon in the other as soon as it is brought there.</summary>
        bool Loads(int h, Actor a, Item it, bool let)
        {
            if (!Weapon.IsAmmo(it.kind)) return false; Grasp g = grasps[h]; int o = a.Item(1 - h); if (o >= 0 && g.itemQuiet <= 0) { Item gun = state.items[o]; Weapon w = Weapon.Of(gun.kind); if (w != null && w.Takes(Weapon.AmmoOf(it.kind)) && Vec3.Distance(HandAt(h), HandAt(1 - h) + pose.HandRot(1 - h).Forward * 0.05f) < 0.19f + settings.assist * 0.06f) { g.itemQuiet = 0.3f; if (w.Fires && !gun.Open && gun.kind != ItemKind.Disperser && gun.kind != ItemKind.Pulser) send(new Command { kind = CommandKind.Breech, hand = 1 - h, target = -1, value = 1 }); send(new Command { kind = CommandKind.Load, hand = h, target = -1 }); return true; } }
            if (let && (AtWaist(h) || AtHip(h) >= 0)) { g.itemQuiet = 0.3f; send(new Command { kind = CommandKind.Stow, hand = h, target = -1 }); return true; } return false;
        }
        /// <summary>Let go at the hip, and slowly: it hangs there.</summary>
        bool Hangs(int h, Actor a, Item it) { Weapon w = Weapon.Of(it.kind); if (w == null || !w.hip || AtHip(h) < 0 || Swing(h).Length > 1.7f || a.hip[0].kind != ItemKind.None && a.hip[1].kind != ItemKind.None) return false; grasps[h].itemQuiet = 0.35f; send(new Command { kind = CommandKind.Stow, hand = h, target = -1 }); Shake(h, 0.6f, 0.06f); return true; }
        void ArmEvent(in GameEvent e) { int h = Me == null || e.target < 0 ? Main : Me.item0 == e.target ? 0 : 1; switch (e.kind) { case EventKind.Loaded: Shake(-1, 0.7f, 0.05f); break; case EventKind.Opened: Shake(h, 0.6f, 0.05f); break; case EventKind.Recharged: Shake(-1, 0.25f, 0.05f); break; case EventKind.Dry: Shake(h, 0.3f, 0.03f); break; } }

        // ---- the wand

        public Mage mage; /// <summary>How hard the wand has just been flung, for the hand that holds it.</summary>
        public float flick; float highFor = -1, wandQuiet; Vec3 wheelAt;
        /// <summary>Where the wand hangs: before the hip of the hand that does not aim, its handle up, so that the other hand finds it across the body.</summary>
        public Vec3 Sheath => SheathOf(pose, Main); public static Vec3 SheathOf(in Pose p, int main) => p.head + Quat.FromYaw(p.headRot.Yaw) * new Vec3(main == 1 ? -0.13f : 0.13f, -0.44f, 0.10f);
        bool ToWand(int h) { if (mage == null || !mage.Can || Me.wand > 0 || wandQuiet > 0 || Vec3.Distance(Real(h), Sheath) > 0.13f + settings.reach * 0.05f) return false; mage.Draw(h); wandQuiet = 0.3f; Shake(h, 0.7f, 0.06f); return true; }
        /// <summary>The trigger casts where the wand points. The upper button of the hand that aims goes on to the next spell; kept down, it opens the wheel, and the hand points into it. Letting go puts the wand back.</summary>
        void Wand(int h, in RigInput rig, bool released, bool grip, float dt)
        {
            if (mage.Draws) { Draw_(h, rig, released, grip, dt); return; } drewWas = false;
            wandQuiet = Math.Max(0, wandQuiet - dt); flick = Math.Max(0, flick - dt * 3); bool high = rig.High(Main); if (high && highFor < 0) { highFor = 0; wheelAt = Turned(h); } else if (high) { highFor += dt; if (highFor > 0.22f && !mage.wheel) { mage.Open(); wheelAt = Turned(h); } if (mage.wheel) { Vec3 d = Turned(h) - wheelAt; mage.Turn(d.x / 0.09f, d.y / 0.09f); } } else if (highFor >= 0) { if (mage.wheel) mage.Close(); else mage.Step(1); highFor = -1; }
            if (rig.Trigger(h) && !atScreen[h] && !mage.wheel && mage.Cast(h)) Shake(h, 0.3f, 0.05f); Actor a = Me; if (a.weaving != 0) { float k = ArtInfo.Of(a.weaving - 1).level / 250f; Shake(h, 0.12f + 0.3f * k, 0.03f); }
            if (guided[h]) return; if (settings.holdToGrip ? released : grip && !grasps[h].gripWas && Vec3.Distance(Real(h), Sheath) < 0.2f) { mage.Away(); wandQuiet = 0.3f; Shake(h, 0.4f, 0.04f); }
        }
        bool drewWas;
        /// <summary>The trigger is held while the wand draws the sign of a spell. Let go, and the spell hangs at its tip; the next pull throws it where the wand points. The upper button kept down shows all signs, pressed shortly it lets a held spell go.</summary>
        void Draw_(int h, in RigInput rig, bool released, bool grip, float dt)
        {
            wandQuiet = Math.Max(0, wandQuiet - dt); flick = Math.Max(0, flick - dt * 3); bool high = rig.High(Main), pull = rig.Trigger(h) && (!atScreen[h] || mage.drawing); if (high) { highFor = Math.Max(0, highFor) + dt; if (highFor > 0.22f && !mage.wheel) mage.Open(); } else if (highFor >= 0) { if (mage.wheel) mage.wheel = false; else mage.Scrub(); highFor = -1; }
            if (mage.Desk) { drewWas = false; return; } if (pull && !drewWas) { if (mage.held >= 0) mage.Loose(); else mage.Begin(); } if (mage.drawing) { mage.Trace(Mage.Tip(pose.Hand(h), Drawn_(h))); if (!pull) mage.Finish(); } drewWas = pull; Actor a = Me; if (a.weaving != 0) Shake(h, 0.12f + 0.3f * ArtInfo.Of(a.weaving - 1).level / 250f, 0.03f); else if (mage.held >= 0) Shake(h, 0.06f, 0.02f);
            if (guided[h] || mage.drawing) return; if (settings.holdToGrip ? released : grip && !grasps[h].gripWas && Vec3.Distance(Real(h), Sheath) < 0.2f) { mage.Away(); wandQuiet = 0.3f; Shake(h, 0.4f, 0.04f); }
        }
        /// <summary>Where the hand is, seen from the head: to the right and up.</summary>
        Vec3 Turned(int h) => Quat.FromYaw(-arms.headRotation.Yaw) * (HandAt(h) - arms.head);
    }
}
