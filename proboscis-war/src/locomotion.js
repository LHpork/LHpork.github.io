// Arm locomotion. A hand that meets a surface stays where it landed and the body
// moves instead; when the hands let go, the body keeps the speed they gave it.
// Walking with a stick is there for those who ask for it (see walk), and for playing on a screen.
import { Vector3 } from 'three';

export const TUNING = {
  gravity: 9.8, handRadius: 0.055, headRadius: 0.17, bodyRadius: 0.17,
  bodyTop: 0.24, bodyBottom: 0.5,        // body sphere centres, metres below the head
  maxArm: 1.25, grabReach: 0.1,
  launch: 0.98, maxSpeed: 5.4,              // how much of the hands' speed you keep when they let go, and the most you can run. The same for every player: no setting changes it
  lift: 1.08, maxLift: 5.8,              // the same for going up, so that a jump clears a wall of sandbags
  launchThreshold: 0.45, terminal: 22,
  window: 0.085,                          // seconds of motion used for the launch speed
  bodyFriction: 7, airDrag: 0.04, unstick: 0.7, step: 1 / 90,
};
const UP = new Vector3(0, 1, 0);
const v1 = new Vector3(), v2 = new Vector3(), v3 = new Vector3(), v4 = new Vector3(), desired = new Vector3(), safe = new Vector3(), before = new Vector3();

class Hand {
  constructor() {
    this.local = new Vector3(); this.prevLocal = new Vector3(); this.goalLocal = new Vector3();
    this.pos = new Vector3(); this.target = new Vector3(); this.anchor = new Vector3(); this.fix = new Vector3();
    this.grip = false; this.holding = false; this.touching = false; this.surface = null; this.blockGrip = false; this.speed = 0;
  }
}

export class Locomotion {
  constructor(world) {
    this.world = world;
    this.rig = new Vector3(); this.yaw = 0; this.vel = new Vector3(); this.head = new Vector3();
    this.headLocal = new Vector3(0, 1.6, 0); this.prevHead = this.headLocal.clone(); this.goalHead = this.headLocal.clone();
    this.hands = [new Hand(), new Hand()];
    this.trail = []; this.grounded = false; this.onEvent = () => {}; this.gravity = 1; this.walk = null; this.pace = 1; this.swim = new Vector3(); this.ahead = new Vector3(0, 0, -1); this.wet = 0; this.mayGrab = () => true; this.through = () => null; this.down = new Vector3(0, -1, 0);
  }
  toWorld(local, out) { return out.copy(local).applyAxisAngle(UP, this.yaw).add(this.rig); }
  #headWorld(out) { return this.toWorld(this.headLocal, out); }

  /** Everything moves along with something that moves under us: carry(p) changes a point. swing: how far it turned. */
  ride(carry, swing) { v1.copy(this.head); carry(v1); v2.copy(v1).sub(this.head); this.rig.add(v2); this.head.copy(v1); for (const h of this.hands) { carry(h.pos); if (h.holding || h.touching) carry(h.anchor); } if (Math.abs(swing) > 1e-6) { this.yaw += swing; v1.copy(this.headLocal).applyAxisAngle(UP, this.yaw); this.rig.copy(this.head).sub(v1); this.vel.applyAxisAngle(UP, swing); } }
  /** Places the head at a world position, facing yaw, at rest. */
  teleport(headPos, yaw = this.yaw) {
    this.yaw = yaw; this.vel.set(0, 0, 0); this.trail.length = 0;
    v1.copy(this.headLocal).applyAxisAngle(UP, yaw);
    this.rig.copy(headPos).sub(v1); this.head.copy(headPos);
    this.resetHands();
  }
  turn(angle) {                 // comfort turning pivots on the head and never translates it
    this.yaw += angle;
    v1.copy(this.headLocal).applyAxisAngle(UP, this.yaw);
    this.rig.copy(this.head).sub(v1); this.trail.length = 0; this.vel.applyAxisAngle(UP, angle);
    for (const h of this.hands) if (!h.holding) this.#placeHand(h);
  }
  resetHands() { for (const h of this.hands) { h.holding = h.touching = false; h.blockGrip = h.grip; this.#placeHand(h); } }

  #aim(h) {
    v1.copy(h.local).sub(this.headLocal);
    if (v1.length() > TUNING.maxArm) v1.setLength(TUNING.maxArm);
    return this.toWorld(v1.add(this.headLocal), h.target);
  }
  #placeHand(h) { this.#aim(h); this.world.sweep(this.head, h.target, TUNING.handRadius, h.pos); this.world.pushOut(h.pos, TUNING.handRadius); }

  /** input: { head: Vector3, hands: [{ pos: Vector3, grip: bool }, ...] } in tracking space. */
  update(dt, input) {
    dt = Math.min(dt, 0.1);
    const n = Math.max(1, Math.ceil(dt / TUNING.step - 0.05)), h = dt / n;
    this.prevHead.copy(this.headLocal); this.goalHead.copy(input.head);
    this.hands.forEach((hand, i) => {
      hand.prevLocal.copy(hand.local); hand.goalLocal.copy(input.hands[i].pos);
      hand.grip = input.hands[i].grip; if (!hand.grip) hand.blockGrip = false;
    });
    for (let i = 1; i <= n; i++) {
      this.headLocal.lerpVectors(this.prevHead, this.goalHead, i / n);
      for (const hand of this.hands) hand.local.lerpVectors(hand.prevLocal, hand.goalLocal, i / n);
      this.#step(h);
    }
  }

  #step(dt) {
    const { world, vel, rig } = this, T = TUNING, start = v4.copy(rig);
    vel.addScaledVector(this.down, T.gravity * this.gravity * dt);       // straight down, or down through the floor of what carries us
    vel.multiplyScalar(1 - T.airDrag * dt);
    this.#swim(dt); if (this.walk) this.#stroll(dt);
    if (vel.length() > T.terminal) vel.setLength(T.terminal);
    rig.addScaledVector(vel, dt);

    // 1. Where does each hand want the body to go?
    let held = 0, planted = 0, contacts = 0;
    for (const h of this.hands) {
      this.#aim(h);
      const was = h.touching; h.touching = false; h.fix.set(0, 0, 0);
      if (h.grip && !h.holding && !h.blockGrip) this.#tryGrab(h);
      if (h.holding && !h.grip) { h.holding = false; this.onEvent('release', h); }
      if (h.holding) { h.fix.copy(h.anchor).sub(h.target); held++; contacts++; continue; }
      world.ignore = h.past = this.through(h);              // a hand on its way to a seat goes past the side of the car, and does not push us off it
      const surface = world.sweep(h.pos, h.target, T.handRadius, v2); world.ignore = null;
      if (!surface) continue;
      h.touching = true; contacts++;
      if (surface.mat.slick) {  // world edge: you can shove off it but never climb it
        world.normal(v2, v3);
        v1.copy(h.target).sub(v2); v1.addScaledVector(v3, -v1.dot(v3));
        world.sweep(v2, v1.add(v2), T.handRadius, h.anchor);
        h.fix.copy(h.anchor).sub(h.target); h.slick = true;
        const lift = h.fix.y; if (lift > 0) h.fix.y = lift * 0.15;
      } else { h.fix.copy(was && !h.slick ? h.pos : v2).sub(h.target); h.slick = false; }
      if (!was) { h.surface = surface; this.onEvent('touch', h); }
      planted++;
    }

    // 2. Combine: a real grip wins over a flat palm; two of a kind share the work.
    desired.copy(rig);
    if (contacts) {
      v1.set(0, 0, 0);
      for (const h of this.hands) if (held ? h.holding : h.touching) v1.add(h.fix);
      desired.addScaledVector(v1, 1 / (held || planted));
    }

    // 3. Move head and body there in short steps, sliding along anything solid.
    before.copy(this.head);
    const goal = v1.copy(this.headLocal).applyAxisAngle(UP, this.yaw).add(desired);
    this.#moveHead(before, goal, dt, contacts > 0);
    rig.copy(this.head).sub(v1.copy(this.headLocal).applyAxisAngle(UP, this.yaw));

    // 4. Settle the hands against the new body position.
    for (const h of this.hands) {
      this.#aim(h);
      if (h.holding) {
        h.pos.copy(h.anchor);
        if (h.target.distanceTo(h.anchor) > T.unstick) { h.holding = false; h.blockGrip = true; this.onEvent('release', h); this.#placeHand(h); }
      } else {
        v2.copy(h.pos); world.ignore = h.past;
        world.sweep(v2, h.target, T.handRadius, h.pos);
        if (h.target.distanceTo(h.pos) > T.unstick || world.pushOut(h.pos, T.handRadius) && world.dist(h.pos.x, h.pos.y, h.pos.z) < T.handRadius * 0.7) { this.#placeHand(h); h.touching = false; }   // out of reach, or pinched in a crack
        world.ignore = null;
      }
    }

    // 5. Hands set the speed (they never add to it), so spamming pushes cannot run away.
    this.trail.push({ x: rig.x - start.x, y: rig.y - start.y, z: rig.z - start.z, dt });
    let time = 0; for (const s of this.trail) time += s.dt;
    while (this.trail.length > 1 && time - this.trail[0].dt >= T.window) time -= this.trail.shift().dt;
    if (contacts && !this.bounced) {
      v1.set(0, 0, 0); for (const s of this.trail) v1.add(s);
      v1.divideScalar(Math.max(time, T.window));
      if (v1.length() > T.launchThreshold) {
        const flat = Math.hypot(v1.x, v1.z) || 1e-6, run = Math.min(T.launch, T.maxSpeed / flat) * this.pace;
        vel.set(v1.x * run, Math.max(-T.maxLift, Math.min(T.maxLift, v1.y * T.lift)), v1.z * run);
      } else vel.set(0, 0, 0);
    }
    this.bounced = false;
    this.#failsafe();
  }

  /** Water carries you with your nose above it. swim: where the stick says you want to go; paddling hands push as well, and only ever forward: bringing them back to the front costs nothing. */
  #swim(dt) {
    const w = this.world.terrain.water; this.wet = w - (this.head.y - 0.3); if (!(this.wet > 0)) return; const v = this.vel, s = this.swim, go = s.lengthSq() > 0.05, near = this.wet < 0.55; v.y += Math.min(1, this.wet * 4.4) * (TUNING.gravity * this.gravity + 4) * dt; const k = Math.max(0, 1 - 2 * dt); v.x *= k; v.z *= k; v.y *= Math.max(0, 1 - (near ? 5 : 2.4) * dt);
    if (go && !this.grounded) { const f = Math.min(1, dt * 4.5); v.x += (s.x - v.x) * f; v.z += (s.z - v.z) * f; if (s.y || !near) v.y += (s.y - v.y) * f; }
    // up against the bank, or the side of a boat: out you go
    if (go && near && this.past && Math.hypot(s.x, s.z) > 1 && Math.hypot(this.head.x - this.past.x, this.head.z - this.past.z) < Math.hypot(s.x, s.z) * dt * 0.3) { if ((this.shore = (this.shore || 0) + dt) > 0.18) { v.y = 5.2; this.shore = -0.5; } } else this.shore = Math.min(0, (this.shore || 0) + dt); (this.past ??= new Vector3()).copy(this.head);
    for (const h of this.hands) { if (h.pos.y > w || h.touching || h.holding) { h.stroke = null; continue; } if (h.stroke) { v1.copy(h.local).sub(this.headLocal).applyAxisAngle(UP, this.yaw); v2.copy(v1).sub(h.stroke); h.stroke.copy(v1); if (v2.lengthSq() < 0.02) { const along = v2.x * this.ahead.x + v2.z * this.ahead.z; if (along > 0) { v2.x -= this.ahead.x * along; v2.z -= this.ahead.z * along; } if (v2.y > 0) v2.y *= 0.25; v.addScaledVector(v2, -2.7); const flat = Math.hypot(v.x, v.z); if (flat > 4) { v.x *= 4 / flat; v.z *= 4 / flat; } } } else h.stroke = v1.copy(h.local).sub(this.headLocal).applyAxisAngle(UP, this.yaw).clone(); }
  }
  /** walk: { x, z, jump }: metres a second over the ground, and how fast to leave it. */
  #stroll(dt) {
    const { vel, walk } = this; if (this.wet > 0.05 && !this.grounded && this.swim.lengthSq() > 0.05) { if (walk.jump) { vel.y = Math.max(vel.y, 3.4); walk.jump = 0; } return; } const k = Math.min(1, dt * (this.grounded || this.wet > 0 ? 12 : 1.6)), want = Math.hypot(walk.x, walk.z); if (want > 0.1 || this.grounded && walk.stop) { vel.x += (walk.x - vel.x) * k; vel.z += (walk.z - vel.z) * k; } if (walk.jump && (this.grounded || this.wet > 0)) { vel.y = walk.jump; walk.jump = 0; this.grounded = false; }
    if (want > 1 && this.grounded && this.before && Math.hypot(this.head.x - this.before.x, this.head.z - this.before.z) < want * dt * 0.25) { this.stuck = (this.stuck || 0) + dt; if (this.stuck > 0.12) { vel.y = 3.5; this.stuck = 0; } } else this.stuck = 0; (this.before ??= new Vector3()).copy(this.head);
  }

  #tryGrab(h) {
    const p = h.pos, d = this.world.dist(p.x, p.y, p.z), s = this.world.hit;
    if (d > TUNING.handRadius + TUNING.grabReach || !s.mat.grip) return;
    if (h.target.distanceTo(p) > 0.35 || !this.mayGrab(h)) return;
    h.holding = true; h.anchor.copy(p); h.surface = s; this.onEvent('grab', h);
  }

  #moveHead(from, to, dt, contact) {
    const { world, vel, head } = this, T = TUNING;
    const total = v2.copy(to).sub(from), n = Math.min(40, Math.max(1, Math.ceil(total.length() / 0.07)));
    const sx = total.x / n, sy = total.y / n, sz = total.z / n;
    head.copy(from); safe.copy(from); this.grounded = false;
    const hit = (n3, s) => {
      const into = vel.dot(n3);
      if (s.mat.bounce && into < -1.2 && n3.y > 0.3) {
        vel.addScaledVector(n3, -into + Math.min(10.5, Math.max(6.5, -into * 1.05)));
        this.bounced = true; this.onEvent('bounce', { surface: s, pos: head });
      } else if (into < 0) vel.addScaledVector(n3, -into);
      if (n3.y > 0.6) this.grounded = true;
    };
    for (let i = 0; i < n; i++) {
      head.x += sx; head.y += sy; head.z += sz;
      for (let k = 0; k < 3; k++) {
        let moved = false;
        for (const [drop, r] of BODY) {
          v3.set(head.x, head.y - drop, head.z);
          if (world.pushOut(v3, r, hit)) { head.set(v3.x, v3.y + drop, v3.z); moved = true; }
        }
        if (!moved) break;
      }
      // Wedged between two solids: refuse the step rather than let the view enter one.
      if (world.dist(head.x, head.y, head.z) < T.headRadius - 0.03) { head.copy(safe); break; }
      safe.copy(head);
    }
    if (!this.grounded && vel.y < 0.2) {
      v3.set(head.x, head.y - T.bodyBottom, head.z);
      if (world.dist(v3.x, v3.y, v3.z) < T.bodyRadius + 0.012) { world.normal(v3, v2); this.grounded = v2.y > 0.6; }
    }
    if (this.grounded && !contact) {        // belly on the ground: slide to a stop
      const s = Math.hypot(vel.x, vel.z), k = s > 0 ? Math.max(0, s - T.bodyFriction * dt) / s : 0;
      vel.x *= k; vel.z *= k;
    }
  }

  #failsafe() {
    const h = this.head, r = Math.hypot(h.x, h.z), T = this.world.terrain, limit = this.world.limit - TUNING.headRadius;
    const bad = !Number.isFinite(h.x + h.y + h.z + this.vel.x);
    if (bad || r > limit + 0.05 || h.y < T.heightAt(h.x, h.z) - 0.05) {
      const k = bad ? 0 : Math.min(1, (limit - 1) / r), x = bad ? 0 : h.x * k, z = bad ? 0 : h.z * k;
      this.teleport(new Vector3(x, T.heightAt(x, z) + 1.2, z)); this.onEvent('rescue', h);
    }
  }
}
const BODY = [[0, TUNING.headRadius], [TUNING.bodyTop, TUNING.bodyRadius], [TUNING.bodyBottom, TUNING.bodyRadius]];
