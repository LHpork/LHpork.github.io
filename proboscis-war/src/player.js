// You: two arms to run with, a gun in one hand, whatever hangs on your belt, and the wheel or the stick of whatever you climb into.
// Reads input.js, moves locomotion.js or a vehicle, and tells the battle what you do. The same code runs in a headset and on a screen.
import * as THREE from 'three';
import { Locomotion } from './locomotion.js';
import { Monkey } from './monkey.js';
import { Gun, SIDE, thingShape, gunMaterial } from './gunsmith.js';
import { spec, GADGETS } from './arsenal.js';
import { idle, turned } from './fleet.js';
import { controlsOf, holdOn, RIM, LEAN } from './cockpit.js';
import { newPose, grasp } from './soldierview.js';
import { settings } from './settings.js';
import { vec } from './battle.js';
import { clamp, smooth } from './rng.js';

const V = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z), Q = () => new THREE.Quaternion(), { sin, cos, PI, max, min, abs, hypot, atan2 } = Math, UP = V(0, 1, 0), X = V(1, 0, 0), a = V(), b = V(), c = V(), d = V(), n = V(), q = Q(), q2 = Q(), m = new THREE.Matrix4();
const yawOf = (quat) => { a.set(0, 0, -1).applyQuaternion(quat); if (hypot(a.x, a.z) < 0.2) a.set(0, a.y > 0 ? -1 : 1, 0).applyQuaternion(quat); return atan2(-a.x, -a.z); };      // which way somebody faces, also when they look at their feet
const POUCH = V(0.0, -0.44, -0.12), BELT = V(0.25, -0.46, 0.02), CHEST = V(0.13, -0.33, -0.1), BACK = V(0.17, -0.02, 0.16), WALK = 3.7, STROLL = 2.7, SWIM = 3.1, FREE = 1.12;

export class Player {
  constructor({ scene, audio }) {
    this.scene = scene; this.audio = audio; this.rig = new THREE.Group(); scene.add(this.rig); this.body = new Monkey(settings.wearing, { local: true, team: 0 }); this.gun = new Gun('m4'); this.spareGun = new Gun('m9'); this.group = new THREE.Group(); this.group.add(this.body.group, this.gun.group, this.spareGun.group); scene.add(this.group);
    this.thing = new THREE.Mesh(undefined, gunMaterial()); this.thing.visible = false; this.spare = new THREE.Mesh(undefined, gunMaterial()); this.spare.visible = false; this.group.add(this.thing, this.spare); this.pose = Object.assign(newPose(), { gunHand: 1, steady: false, grabs: [-1, -1], gun: { on: true, p: V(), q: Q() }, thing: null });
    this.lens = new THREE.Mesh(new THREE.CircleGeometry(1, 24), new THREE.MeshBasicMaterial({ color: '#0b1016', fog: false, toneMapped: false })); this.lens.visible = false; this.gun.group.add(this.lens); this.ctl = idle(); this.controls = []; this.battle = null; this.input = null; this.hands = [0, 1].map(() => ({ grab: null, was: false, wasT: false, v: V(), last: V(), had: false, start: V(), zero: 0 })); this.quats = [Q(), Q()]; this.headQuat = Q(); this.fade = 0; this.blur = 0; this.torch = true; this.prompt = ''; this.onHit = () => {}; this.ask = () => {}; this.reset();
  }
  get me() { return this.battle?.me; }
  get head() { return this.loco ? this.loco.head : ORIGIN; }
  get D() { return settings.lefty && !this.flat ? 0 : 1; }
  reset() { this.ammo = {}; this.slot = 'primary'; this.next = 0; this.kick = 0; this.loading = null; this.steady = false; this.holster = false; this.got = null; this.heat = {}; this.hot = false; this.seat = null; this.on = null; this.burst = 0; this.zoom = 0; for (const h of this.hands) h.grab = null; }
  /** A new battle, or the same one from another place. */
  start(battle) { this.battle = battle; this.loco = new Locomotion(battle.world); this.loco.headLocal.copy(this.input?.head || this.loco.headLocal); this.loco.mayGrab = (h) => this.#mayGrab(h); this.loco.onEvent = (name, h) => this.#felt(name, h); this.reset(); this.body.setLook(settings.wearing); }
  stop() { this.battle = null; this.group.visible = false; }
  wear() { this.body.setLook(settings.wearing); }
  /** Puts the head somewhere, looking along yaw (as soldiers have it: 0 is +z). */
  put(pos, yaw) { const L = this.loco; L.headLocal.copy(this.input.head); L.teleport(pos, turned(yaw + PI - yawOf(this.input.headQuat))); this.fade = 1; }

  /** Not in battle: at the main menu. Head and hands are free, the rest stays where it was put. */
  visit(world) { this.battle = null; this.loco = new Locomotion(world); this.reset(); }
  rest(dt, source, input) { const L = this.loco; this.source = source; this.input = input; this.flat = !!source.flat; this.fade = max(0, this.fade - dt * 3); this.blur = 0; L.headLocal.copy(input.head); L.toWorld(L.headLocal, L.head); q.setFromAxisAngle(UP, L.yaw); this.headQuat.copy(q).multiply(input.headQuat); this.facing = yawOf(this.headQuat); for (const i of [0, 1]) { const h = L.hands[i]; h.holding = h.touching = false; h.local.copy(input.hands[i].pos); L.toWorld(h.local, h.pos); this.quats[i].copy(q).multiply(input.hands[i].quat); for (const k of [0, 1, 2]) this.pose.fingers[i][k] = input.hands[i].fingers[k]; } this.rig.position.copy(L.rig); this.rig.quaternion.setFromAxisAngle(UP, L.yaw); this.group.visible = !this.flat; if (this.flat) return; this.gun.group.visible = this.spareGun.group.visible = this.thing.visible = this.spare.visible = false; this.body.group.visible = true; this.body.setTeam(0); this.body.update(L.head, this.headQuat, [L.hands[0].pos, L.hands[1].pos], this.quats, this.pose.fingers, dt, {}); }

  // ---- what the hands may do ------------------------------------------------------------------------------------------
  #mayGrab(h) { const i = this.loco.hands.indexOf(h); if (this.hands[i].busy) return false; if (i === this.D && !this.holster || this.#offers(i, h.pos)) { this.loco.world.normal(h.pos, n); return n.y < 0.55; } return true; }
  /** Is there something on the belt for this hand, right here? Then it does not hold on to the ground, which is never far below. */
  #offers(i, p) { const s = this.me; if (!s) return false; if (i === this.D) return this.#belt(SIDE, c).distanceTo(p) < 0.17; return s.uses > 0 && this.#belt(b.set(-BELT.x, BELT.y, BELT.z), c).distanceTo(p) < 0.19 || !this.holster && this.ammo[this.slot] < spec(this.weapon).cell && this.#belt(POUCH, c).distanceTo(p) < 0.2; }
  #felt(name, h) { const i = this.loco.hands.indexOf(h); if (name === 'touch') { const k = this.hands[i].v.length(); if (k > 0.7) { this.audio.surface(h.surface?.mat?.name, h.pos, k); this.haptic(i, min(1, k * 0.12), 25); } } else if (name === 'grab') { this.audio.grab(h.pos); this.haptic(i, 0.4, 30); } }
  haptic(i, k, ms) { if (i >= 0) this.source?.haptic(i, k, ms); }
  /** A point on the body: on the right for a right-handed player. */
  #belt(at, out) { return out.set(at.x * (this.D ? 1 : -1), at.y, at.z).applyAxisAngle(UP, this.facing).add(this.head); }

  /** Once a frame, after the battle has moved on. source: XRInput or FlatInput; input: what it read. live: are the hands ours to use, or busy with a menu? */
  update(dt, source, input, live = true) {
    this.source = source; this.input = input; const B = this.battle, s = this.me, L = this.loco; if (!B || !s) return; this.flat = !!source.flat; this.fade = max(0, this.fade - dt * 3); const D = this.D, reach = settings.seated && !this.flat ? 1.28 : 1; this.group.visible = true;
    if (s.fresh) { s.fresh = false; this.reset(); this.#stock(); this.put(s.pos, s.yaw); } if (s.refill) { s.refill = false; this.#stock(); } this.body.setTeam(s.team);
    const place = [0, 1].map((i) => this.hands[i].at = (this.hands[i].at || V()).copy(input.hands[i].pos).sub(input.head).multiplyScalar(reach).add(input.head)); this.prompt = '';
    if (!s.alive) this.#dead(dt, input); else if (s.seat) this.#sit(dt, input, place, live); else this.#move(dt, input, place, live);
    q.setFromAxisAngle(UP, L.yaw); this.headQuat.copy(q).multiply(input.headQuat); this.facing = yawOf(this.headQuat); for (const i of [0, 1]) { this.quats[i].copy(q).multiply(input.hands[i].quat); const h = this.hands[i]; h.v.lerp(a.copy(L.hands[i].pos).sub(h.last).divideScalar(max(dt, 0.004)), min(1, dt * 22)); h.last.copy(L.hands[i].pos); }
    if (s.alive) { this.#belts(dt, input, live); this.#arms(dt, input, live); } else { this.gun.group.visible = this.spareGun.group.visible = this.thing.visible = this.spare.visible = false; this.pose.gun.on = false; }
    this.#show(dt, input); this.rig.position.copy(L.rig); this.rig.quaternion.setFromAxisAngle(UP, L.yaw); a.set(0, 0, -1).applyQuaternion(this.headQuat); s.pos.copy(this.head); s.yaw = atan2(a.x, a.z); s.pitch = Math.asin(clamp(a.y, -1, 1)); s.vel.copy(s.seat ? s.seat.v.vel : L.vel); for (const i of [0, 1]) { this.hands[i].was = input.hands[i].squeeze; this.hands[i].wasT = input.hands[i].trigger; }
    const fast = s.seat ? s.seat.v.vel.length() * 0.5 : L.vel.length(), want = this.flat ? 0 : settings.vignette * smooth(2.5, 9, fast); this.blur += (want - this.blur) * min(1, dt * 6);
  }
  #stock() { const s = this.me; for (const k of ['primary', 'pistol']) this.ammo[k] = spec(s.loadout[k]).cell; s.uses = GADGETS[s.loadout.gadget].n; this.loading = null; }

  // ---- on your own hands -------------------------------------------------------------------------------------------------
  #move(dt, input, place, live) {
    const L = this.loco, B = this.battle, s = this.me, off = 1 - this.D; if (this.seat) { this.seat = null; this.ctl = idle(); this.put(s.pos, s.yaw); L.vel.copy(s.vel); for (const h of this.hands) h.grab = null; } if (s.moved) { s.moved = false; this.put(s.pos, s.yaw); }
    // something that moves under us takes us along
    let under = null; for (const v of B.vehicles) { if (v.pos.y < -100 || v.pos.distanceTo(L.head) > v.radius + 2) continue; if (v.dist(L.head.x, L.head.y - 0.5, L.head.z) < 0.26 || L.hands.some((h) => (h.holding || h.touching) && h.surface === v)) { under = v; break; } } if (under && under.vel.lengthSq() > 1e-4) L.ride((p) => under.carry(p), under.swing); if (this.on && !under) L.vel.add(this.on.vel); this.on = under;
    const st = input.hands[off].stick, f = yawOf(input.headQuat) + L.yaw; L.pace = this.pace; L.ahead.set(-sin(f), 0, -cos(f)); L.swim.set(0, 0, 0);
    if (live && L.wet > 0) { a.set(0, 0, -1).applyQuaternion(this.headQuat); const up = L.wet > 0.5 || a.y < -0.4 ? a.y * SWIM * st[1] : 0; L.swim.set((cos(f) * st[0] - sin(f) * st[1]) * SWIM, up, (-sin(f) * st[0] - cos(f) * st[1]) * SWIM); if (L.swim.length() > SWIM) L.swim.setLength(SWIM); }
    if ((this.flat || settings.walk) && live) { const k = this.pace * (this.flat ? (this.source.alt ? 0.6 : 1) * WALK : STROLL); L.walk ??= { x: 0, z: 0, jump: 0, stop: true }; L.walk.x = (cos(f) * st[0] - sin(f) * st[1]) * k; L.walk.z = (-sin(f) * st[0] - cos(f) * st[1]) * k; L.walk.stop = this.flat; if (this.flat && this.source.jump) { L.walk.jump = 4.9; this.source.jump = 0; } } else L.walk = null;
    L.update(dt, { head: input.head, hands: [0, 1].map((i) => ({ pos: place[i], grip: live && !this.flat && input.hands[i].squeeze })) }); if (live) this.#turn(dt, input.hands[this.D].stick[0]);
    // a door within reach?
    if (this.seen === undefined || (this.seen -= dt) < 0) { this.seen = 0.12; this.near = null; for (const p of [L.hands[0].pos, L.hands[1].pos, a.set(L.head.x, L.head.y - 0.2, L.head.z)]) { const f = B.seatNear(s.id, p, p === a ? 1.7 : 0.8); if (f && (!this.near || f.far < this.near.far)) this.near = f; } }
    if (this.near && !this.near.v.empty && this.near.v.team !== s.team) this.near = null; if (this.near) { const { v, i } = this.near; this.prompt = `${this.key('use')}  ${v.spec.seats[i].name}, ${v.spec.name}`; if (live && input.taps.has('low' + off)) { this.ask('enter', [v.id, i]); this.audio.clunk(L.head); } }
  }
  /** How fast you are for what you carry: a heavy gun in your hands slows you down, empty hands run best. */
  get pace() { return this.holster ? FREE : 1 - (spec(this.weapon)?.heft || 0); }
  /** What a button is called on what you hold. */
  key(what) { const F = this.flat, l = this.D ? 'XYAB' : 'ABXY'; return { use: F ? '[E]' : l[0], menu: F ? '[Esc]' : l[1], swap: F ? '[Q]' : l[2], reload: F ? '[R]' : l[3], seat: F ? '[Tab]' : 'Stick click' }[what]; }
  #turn(dt, x) { if (this.flat) return; if (settings.turn === 'smooth') { if (abs(x) > 0.2) this.loco.turn(-x * 2.3 * dt); return; } if (abs(x) > 0.65) { if (!this.turnedOnce) { this.turnedOnce = true; this.loco.turn(-Math.sign(x) * PI / 6); } } else if (abs(x) < 0.4) this.turnedOnce = false; }
  #dead(dt, input) { const L = this.loco; for (const h of this.hands) h.grab = null; this.seat = null; this.on = null; L.walk = null; L.vel.set(0, 0, 0); if (!this.flat) this.#turn(dt, input.hands[this.D].stick[0]); L.headLocal.copy(input.head); L.toWorld(L.headLocal, L.head); for (const i of [0, 1]) { const h = L.hands[i]; h.holding = h.touching = false; h.local.copy(this.hands[i].at); L.toWorld(h.local, h.pos); } }

  // ---- in a seat ---------------------------------------------------------------------------------------------------------------
  #sit(dt, input, place, live) {
    const L = this.loco, s = this.me, { v, i } = s.seat, S = v.spec, off = 1 - this.D; if (!this.seat || this.seat.v !== v || this.seat.i !== i) { this.seat = { v, i }; this.base = input.head.clone(); L.yaw = turned(v.yaw + S.seats[i].yaw + PI - yawOf(input.headQuat)); for (const h of this.hands) h.grab = null; this.heat = {}; this.hot = false; this.next = 0.3; this.fade = 1; this.ctl = idle(); v.hands = null; } else if (!this.flat || !(S.fly && i === 0 || v.gunOf(i) === 'main')) L.yaw += v.swing;
    v.eye(i, d); b.copy(input.head).sub(this.base); if (this.flat) b.set(0, 0, 0); if (b.length() > 0.45) { this.base.add(a.copy(b).setLength(b.length() - 0.45)); b.setLength(0.45); } b.applyAxisAngle(UP, L.yaw); L.head.copy(d).add(b); L.headLocal.copy(input.head); L.rig.copy(L.head).sub(a.copy(input.head).applyAxisAngle(UP, L.yaw)); L.vel.set(0, 0, 0);
    for (const k of [0, 1]) { const h = L.hands[k]; h.holding = h.touching = false; h.surface = null; h.local.copy(place[k]); L.toWorld(place[k], h.pos); } const flying = S.fly && i === 0; if (live && !flying) this.#turn(dt, input.hands[this.D].stick[0]);
    if (live && input.taps.has('low' + off)) { this.ask('exit', []); return; } if (live && input.taps.has('click' + off)) { const k = S.seats.findIndex((_, j) => j > i && v.seats[j] === null), j = k >= 0 ? k : S.seats.findIndex((_, j) => j !== i && v.seats[j] === null); if (j >= 0) this.ask('enter', [v.id, j]); }
    controlsOf(v, i, this.controls); this.#take(input, live); const g = v.gunOf(i); if (i === 0) this.#drive(dt, input, v, live); if (g !== null) this.#mounted(dt, input, v, i, g, live);
  }
  /** Hands close round a wheel, a lever, or the handles of a gun. */
  #take(input, live) {
    const cs = this.controls; for (const k of [0, 1]) {
      const h = this.hands[k], pos = this.loco.hands[k].pos; if (this.flat) { const j = cs.findIndex((o) => o.hand === k || o.hand < 0); h.grab = j < 0 ? null : j; continue; } const want = live && (input.hands[k].squeeze || h.grab !== null && input.hands[k].trigger); if (!want) { if (h.grab !== null) { h.grab = null; this.haptic(k, 0.15, 15); } continue; } if (h.grab !== null && cs[h.grab]) continue; h.grab = null; if (h.was && !input.hands[k].trigger) continue;
      let best = -1, near = 0.24; cs.forEach((o, j) => { let far; if (o.kind === 'wheel') { a.copy(pos).sub(o.pos).applyQuaternion(q.copy(o.quat).invert()); far = hypot(hypot(a.x, a.y) - RIM, a.z) * 0.9; } else { holdOn(o, k, bar); far = bar.p.distanceTo(pos) * (o.kind === 'handles' ? 0.6 : 0.85); } if (far < near) { near = far; best = j; } }); if (best < 0) continue; h.grab = best; h.start.copy(pos); const o = cs[best]; h.zero = o.kind === 'collective' ? o.y : 0; h.angle = null; this.haptic(k, 0.4, 25); this.audio.grab(pos);
    }
  }
  /** Whatever the hands do to the wheel or the levers, and the sticks and keys beside it, becomes the controls of the vehicle. */
  #drive(dt, input, v, live) {
    const S = v.spec, D = this.D, off = 1 - D, C = this.ctl, H = v.hands ??= { drive: [0, 0], aim: [0, 0], lift: 0 }, so = input.hands[off].stick, sd = input.hands[D].stick; let go = 0, turn = 0, brake = 0, lift = 0, pitch = 0, roll = 0, yaw = 0, steer = 0, held = 0; H.drive[0] = H.drive[1] = H.aim[0] = H.aim[1] = 0; H.lift *= max(0, 1 - dt * 8);
    for (const k of live && !this.flat ? [0, 1] : []) {
      const h = this.hands[k], o = this.controls[h.grab]; if (!o) continue; const pos = this.loco.hands[k].pos; a.copy(pos).sub(o.pos).applyQuaternion(q.copy(o.quat).invert());
      if (o.kind === 'wheel') { const w = atan2(a.y, a.x); if (h.angle !== null && hypot(a.x, a.y) > 0.05) { steer -= turned(w - h.angle) / 1.9; held++; } h.angle = w; }
      else if (o.kind === 'collective') H.lift = clamp(h.zero + (pos.y - h.start.y) / 0.13, -1, 1); else { const x = clamp(atan2(-a.x, max(0.1, a.y)) / LEAN, -1, 1), y = clamp(atan2(a.z, max(0.1, a.y)) / LEAN, -1, 1), dead = (z) => abs(z) < 0.14 ? 0 : (z - Math.sign(z) * 0.14) / 0.86, t = o.kind === 'lever' ? H.drive : H.aim; t[0] = dead(x); t[1] = dead(y); }
    }
    if (held) this.turning = clamp((this.turning || 0) + steer / held, -1, 1); else this.turning = (this.turning || 0) * max(0, 1 - dt * 7);
    if (live) {
      if (S.fly) { lift = H.lift + sd[1]; pitch = H.aim[1] + so[1]; roll = -(H.aim[0] + so[0]); yaw = -sd[0]; if (this.flat) { this.look(b); yaw = clamp(turned(atan2(b.x, b.z) - v.yaw) * 1.6, -1, 1); } }
      else { go = H.drive[1] + so[1]; turn = this.turning - H.drive[0] - so[0]; if (S.steer && !this.flat || !S.steer && !S.seats[0].main && !this.flat) { go += input.hands[D].pull; if (input.hands[off].pull > 0.1) { if (v.speed > 1.2) brake = input.hands[off].pull; else go -= input.hands[off].pull; } } if (this.flat && this.source.keys.has('Space')) brake = 1; if (go < -0.1 && v.speed > 2) brake = max(brake, 0.7); }
    }
    Object.assign(C, { go: clamp(go, -1, 1), turn: clamp(turn, -1, 1), brake, lift: clamp(lift, -1, 1), pitch: clamp(pitch, -1, 1), roll: clamp(roll, -1, 1), yaw: clamp(yaw, -1, 1) }); if (!H.lift && lift) H.lift = lift; if (!H.aim[0] && !H.aim[1]) { H.aim[0] = -roll; H.aim[1] = pitch; } if (!H.drive[0] && !H.drive[1]) { H.drive[0] = so[0]; H.drive[1] = so[1]; } v.ctl = C;
  }
  look(out) { return out.set(0, 0, -1).applyQuaternion(this.headQuat); }
  #mounted(dt, input, v, i, g, live) {
    const S = v.spec, w = g === 'main' ? S.turret.weapon : g === 'pods' ? S.podWeapon : S.guns[g].weapon, W = spec(w), H = this.hands, D = this.D; let trig = false, aim = null, on = []; for (const k of [0, 1]) if (H[k].grab !== null) on.push(k); const cs = this.controls;
    if (this.flat) { aim = this.look(d); trig = input.hands[1].trigger; }
    else if (g === 'main') { const st = v.hands?.aim || [0, 0], sd = input.hands[D].stick, stick = i === 0 && (abs(st[0]) > 0.02 || abs(st[1]) > 0.02); trig = on.some((k) => input.hands[k].trigger) && (i !== 0 || on.some((k) => cs[H[k].grab]?.kind === 'stick' && input.hands[k].trigger)) || input.hands[D].trigger && !on.length; if (stick || !settings.look) { const T = S.turret; v.turret = turned(v.turret - (stick ? st[0] : sd[0]) * T.rate * dt); v.barrel = clamp(v.barrel + (stick ? st[1] : sd[1]) * T.rate * 0.5 * dt, T.low, T.high); } else aim = this.look(d); }
    else if (g === 'pods') trig = on.some((k) => cs[H[k].grab]?.kind === 'stick' && input.hands[k].trigger) || input.hands[D].trigger;
    else { if (on.length) { b.set(0, 0, 0); for (const k of on) b.add(this.loco.hands[k].pos); b.divideScalar(on.length); v.pivot(g, c); aim = d.copy(c).sub(b).normalize(); } trig = on.some((k) => input.hands[k].trigger); if (!on.length && input.hands[D].trigger) { aim = this.look(d); trig = true; } }
    if (aim && live) v.point(g, aim, dt); this.next = max(0, this.next - dt); const h = this.heat[w] = max(0, (this.heat[w] || 0) - dt * 0.3); if (h < 0.35) this.hot = false; this.mount = { w, W, heat: h, wait: W.big ? this.next * W.rate : 0 }; this.me.trigger = trig && live ? 1 : 0; if (!trig || !live || this.next > 0 || this.hot) return; if (g === 'pods' && v.ground) return;
    v.aim(g, d, c); if (g === 'pods') v.pod++; const r = this.battle.fire(this.me.id, w, c.clone(), d.clone(), { skip: v }); this.#told(r, w); v.recoil = 1; this.next = 1 / W.rate; if (W.heat) { this.heat[w] = h + W.heat; if (this.heat[w] >= 1) { this.hot = true; this.audio.hiss(c); } } for (const k of on.length ? on : [D]) this.haptic(k, W.big ? 1 : 0.5, W.big ? 160 : 30); this.jolt = max(this.jolt || 0, W.big ? 1 : 0.12);
  }

  // ---- belts, guns and gadgets --------------------------------------------------------------------------------------------------------
  /** Can we use our own gun here? Not while a hand is on a wheel or a mounted gun. */
  get free() { const s = this.me; return !s.seat || s.seat.v.gunOf(s.seat.i) === null && s.seat.i > 0; }
  #belts(dt, input, live) {
    const D = this.D, off = 1 - D, s = this.me, L = this.loco, H = this.hands, hand = L.hands[off].pos, edge = (k) => live && input.hands[k].squeeze && !H[k].was; if (!live) return; if (!this.free) { this.got = null; return; } if (this.flat ? input.taps.has('lamp') : input.hands[off].trigger && !H[off].wasT && !this.got && !this.steady) this.#lamp();
    if (input.taps.has('low' + D)) this.#swap(this.slot === 'primary' ? 'pistol' : 'primary'); if (input.taps.has('high' + D)) this.#reload(); if (input.taps.has('click' + D)) this.#hang(!this.holster);
    if (this.flat) { if (input.taps.has('gadget') && s.uses > 0) { this.look(d); d.y += 0.12; d.normalize(); a.copy(this.head).addScaledVector(d, 0.45); this.#throw(a, d.multiplyScalar(15).add(L.vel)); } H[off].busy = true; return; }
    // the hand with the gun: squeeze at your side, or let go of the grip there, and the gun hangs on your hip; squeeze there again and you have it back. Over the shoulder and at the chest is the other one
    const right = L.hands[D].pos, hip = this.#belt(SIDE, a).distanceTo(right) < 0.17; this.since = (this.since ?? 9) + dt;
    if (edge(D) && !L.hands[D].holding) { const other = this.slot === 'primary' ? 'pistol' : 'primary'; if (hip) { this.#hang(!this.holster); H[D].busy = true; } else if (this.#belt(other === 'primary' ? BACK : CHEST, a).distanceTo(right) < (other === 'primary' ? 0.24 : 0.13)) { this.#swap(other); H[D].busy = true; } }
    else if (H[D].was && !input.hands[D].squeeze && hip && !this.holster && this.since > 0.6 && !L.hands[D].holding) this.#hang(true);
    if (!input.hands[D].squeeze) H[D].busy = false;
    // the other hand: the far end of the gun, a fresh cell, or a gadget
    const W = spec(this.weapon); if (edge(off) && !L.hands[off].holding) {
      const fore = a.set(0, 0, -0.27).applyQuaternion(this.gun.group.quaternion).add(this.gun.group.position); if (W.fore && !this.holster && fore.distanceTo(hand) < 0.2) { this.steady = true; H[off].busy = true; this.haptic(off, 0.3, 20); }
      else if (this.#belt(b.set(-BELT.x, BELT.y, BELT.z), a).distanceTo(hand) < 0.19 && s.uses > 0) { this.got = s.loadout.gadget; H[off].busy = true; this.audio.pin(hand); this.haptic(off, 0.5, 40); } else if (!this.holster && this.ammo[this.slot] < W.cell && this.#belt(POUCH, a).distanceTo(hand) < 0.2) { this.got = 'cell'; H[off].busy = true; this.haptic(off, 0.4, 25); }
    }
    if (!input.hands[off].squeeze) { if (this.got && this.got !== 'cell') this.#throw(hand, d.copy(H[off].v).multiplyScalar(1.5)); this.got = null; this.steady = false; H[off].busy = false; }
    if (this.got === 'cell' && a.copy(this.gun.shape.at).applyQuaternion(this.gun.group.quaternion).add(this.gun.group.position).distanceTo(hand) < 0.15) { this.got = null; this.loading = null; this.ammo[this.slot] = W.cell; this.audio.cellIn(hand); this.haptic(off, 0.8, 50); this.haptic(D, 0.5, 50); }
  }
  /** Where your lamp is, and which way it shines: on the gun if that is out, otherwise on your helmet. */
  lampAt(pos, dir) { const G = this.gun.group; if (this.pose.gun.on && !this.loading) { this.gun.mouth(pos); dir.set(0, 0, -1).applyQuaternion(this.flat ? this.headQuat : G.quaternion); if (this.flat) pos.addScaledVector(dir, 0.05); } else { dir.set(0, -0.12, -1).normalize().applyQuaternion(this.headQuat); pos.copy(this.head).addScaledVector(dir, 0.14); } }
  #lamp() { this.torch = !this.torch; this.audio.click(); this.haptic(1 - this.D, 0.3, 20); }
  /** Puts the gun at your side, or takes it from there. */
  #hang(on) { this.holster = on; this.since = 0; this.loading = null; this.steady = false; this.burst = 0; this.next = max(this.next, 0.15); this.audio[on ? 'stow' : 'draw'](this.#belt(SIDE, a)); this.haptic(this.D, on ? 0.5 : 0.35, 35); }
  get weapon() { const l = this.me.loadout; return this.slot === 'primary' ? l.primary : l.pistol; }
  #swap(to) { this.holster = false; this.since = 0; if (to === this.slot && !this.loading) { this.audio.draw(this.head); return; } this.slot = to; this.loading = null; this.steady = false; this.next = 0.28; this.burst = 0; this.kick = 0; this.audio.draw(this.head); this.haptic(this.D, 0.35, 30); }
  #reload() { const W = spec(this.weapon); if (this.loading || this.holster || this.ammo[this.slot] >= W.cell) return; this.loading = { t: 0, need: W.reload }; this.ammo[this.slot] = 0; this.audio.cellOut(this.gun.group.position); this.battle.on({ t: 'reload', who: this.me.id }); }
  #throw(from, vel) {
    const s = this.me, g = s.loadout.gadget; if (!(s.uses > 0)) return; s.uses--; if (g === 'mine') { const T = this.battle.world.terrain; a.copy(from); a.y = this.battle.stand(a.x, a.z, a.y); if (a.y < T.water) a.y = T.water; this.ask('mine', [vec(a)]); this.audio.beep(a, 2); return; } const sp = vel.length(); if (sp > 19) vel.setLength(19); if (sp < 0.4) vel.set(0, -0.5, 0); this.battle.launch(s.id, g, from, b.copy(vel).normalize(), { speed: vel.length() }); this.audio.draw(from);
  }
  #arms(dt, input, live) {
    const s = this.me, D = this.D, off = 1 - D, L = this.loco, G = this.gun, P = this.pose, id = this.weapon, W = spec(id); s.weapon = id; const armed = P.gun.on = this.free && !this.holster; G.group.visible = armed; if (G.id !== id) { G.set(id); this.#lens(); } this.next = max(0, this.next - (this.free ? dt : 0)); this.kick *= Math.exp(-dt * 9); if (!s.seat || this.free) { s.trigger = 0; if (this.free) this.mount = null; }
    if (armed) {
      const g = G.group; g.position.copy(L.hands[D].pos); q.copy(this.quats[D]); if (this.steady && !this.flat) { d.copy(L.hands[off].pos).sub(g.position); if (d.length() > 0.62 || d.length() < 0.08) this.steady = false; else { d.normalize(); a.set(0, 1, 0).applyQuaternion(q); c.crossVectors(d, a).normalize(); a.crossVectors(c, d); m.makeBasis(c, a, b.copy(d).negate()); q2.setFromRotationMatrix(m); this.hold ??= q2.clone(); if (this.hold.angleTo(q2) > 0.6) this.hold.copy(q2); q.copy(this.hold.slerp(q2, min(1, dt * 40))); } } else this.hold = null;
      const two = this.flat ? W.fore : this.steady; g.quaternion.copy(q).multiply(q2.setFromAxisAngle(X, this.kick)); g.position.addScaledVector(a.set(0, 0, 1).applyQuaternion(q), min(0.05, this.kick * 0.5)); if (this.loading && !this.flat) g.quaternion.multiply(q2.setFromAxisAngle(X, 0.25 * sin(PI * min(1, this.loading.t / this.loading.need)))); else if (this.loading) g.quaternion.multiply(q2.setFromAxisAngle(X, -0.5 * sin(PI * min(1, this.loading.t / this.loading.need)))); g.updateMatrixWorld();
      if (this.loading) { this.loading.t += dt; if (this.loading.t > this.loading.need) { this.loading = null; this.ammo[this.slot] = W.cell; this.audio.cellIn(g.position); this.haptic(D, 0.6, 40); } } G.cell.visible = this.ammo[this.slot] > 0 || !!this.loading && this.loading.t > this.loading.need * 0.6; this.#pull(dt, input, live, W, id, two); G.update(dt, { pump: W.pump || W.bolt ? this.pumped(W) : 0 });
    } else this.steady = false;
    // what is not in the hand hangs at the side, at the chest or on the back
    if (!armed && this.holster && !this.flat && !s.seat) { G.group.visible = true; G.hang(this.head, this.facing, D ? 1 : -1); G.cell.visible = this.ammo[this.slot] > 0; G.update(dt); G.group.updateMatrixWorld(); }
    const other = this.slot === 'primary' ? 'pistol' : 'primary', R = this.spareGun; R.set(s.loadout[other]); R.group.visible = !this.flat; q.setFromAxisAngle(UP, this.facing); if (other === 'pistol') { this.#belt(CHEST, R.group.position); R.group.quaternion.copy(q).multiply(q2.setFromEuler(e.set(-1.35, 0, D ? 0.35 : -0.35))); } else { this.#belt(BACK, R.group.position); R.group.position.y -= 0.18; R.group.quaternion.copy(q).multiply(q2.setFromEuler(e.set(1.2, 0, D ? 0.5 : -0.5))); }
    const T = this.thing, C = this.spare, hand = L.hands[off].pos; T.visible = C.visible = false; P.thing = null; if (this.got === 'cell') { C.visible = true; C.geometry = G.shape.cell; C.position.copy(hand); C.quaternion.copy(this.quats[off]); } else if (this.got) { T.visible = true; T.geometry = thingShape(this.got); T.position.copy(hand).addScaledVector(a.set(0, 0, -1).applyQuaternion(this.quats[off]), 0.05); T.quaternion.copy(this.quats[off]); P.thing = this.got; }
  }
  pumped(W) { const t = 1 - this.next * W.rate; return this.next > 0 ? max(0, 1 - abs(t - 0.55) / 0.22) : 0; }
  /** The trigger. */
  #pull(dt, input, live, W, id, two) {
    const s = this.me, D = this.D, h = input.hands[D], trig = live && h.trigger, fresh = trig && !this.hands[D].wasT, G = this.gun; if (this.steady || this.flat) s.aiming = trig || (this.flat ? this.source.alt : true); else s.aiming = trig; if ((W.pump || W.bolt) && this.next > 0 && !this.pumpDone && this.pumped(W) > 0.5) { this.pumpDone = true; this.audio[W.bolt ? 'bolt' : 'pump'](G.group.position); this.haptic(D, 0.3, 25); }
    if (!trig && this.burst <= 0) return; if (this.loading) { if (fresh) this.audio.dry(G.group.position); this.burst = 0; return; } if (this.ammo[this.slot] <= 0) { this.burst = 0; if (fresh) { this.audio.dry(G.group.position); this.#reload(); } return; }
    if (this.next > 0) return; if (W.burst) { if (this.burst <= 0) { if (!trig) return; this.burst = W.burst; } } else if (!W.auto && !fresh) return;
    G.mouth(c); a.set(0, 0, -1).applyQuaternion(G.group.quaternion); d.copy(a); if (this.flat) { this.look(d); const far = this.battle.trace(this.head, d, W.range, s.id, s.team, s.seat?.v).far; b.copy(this.head).addScaledVector(d, max(3, far)); d.copy(b).sub(c).normalize(); } else this.#help(c, d, W); this.battle.world.sweep(this.head, c, 0.02, b); const from = b.distanceTo(c) > 0.04 ? b.addScaledVector(d, -0.05).clone() : c.clone();      // a gun poked through a wall shoots from this side of it
    let target = null; if (W.seek) target = this.lock?.id ?? null; const r = this.battle.fire(s.id, id, from, d.clone(), { skip: s.seat?.v || null, wide: two && !this.flat ? 0.55 : this.flat && this.source.alt ? 0.55 : 1, target }); this.#told(r, id); this.ammo[this.slot]--; s.trigger = 1; s.fired = this.battle.time; this.pumpDone = false; G.fired(); this.next = 1 / W.rate; if (W.burst && --this.burst <= 0) this.next = W.pause;
    this.kick = min(0.45, this.kick + W.kick * PI / 180 * (two ? 0.5 : 1.1)); this.haptic(D, min(1, 0.35 + W.kick * 0.16), 25 + W.kick * 18); if (this.steady) this.haptic(1 - D, 0.3, 25); if (this.flat) this.source.pitch = min(1.45, this.source.pitch + W.kick * PI / 180 * 0.35); if (this.ammo[this.slot] <= 0 && W.cell > 1) this.audio.dry(G.group.position);
  }
  /** Bullets bend a little towards whoever you nearly hit. A hand is not a mouse. */
  #help(from, dir, W) { if (W.zoom || W.blast && !W.seek) return; let best = null, near = 0.026; for (const s of this.battle.foes(this.me.team)) { a.set(s.pos.x, s.pos.y - 0.22, s.pos.z).sub(from); const far = a.length(); if (far > W.range * 0.7 || far < 1) continue; a.divideScalar(far); const w = a.angleTo(dir); if (w < near && this.battle.world.clear(from, b.copy(s.pos), s.seat?.v)) { near = w; best = a.clone(); } } if (best) dir.lerp(best, 0.6).normalize(); }
  #told(r, w) { for (const q of r.met) this.onHit(q, w); }
  /** Something with an engine in the sights of a seeking launcher. */
  #seek(dt) { const W = spec(this.weapon); if (!W.seek || !this.pose.gun.on || this.ammo[this.slot] <= 0) { this.lock = null; return; } a.set(0, 0, -1).applyQuaternion(this.flat ? this.headQuat : this.gun.group.quaternion); let best = null, near = 0.16; for (const v of this.battle.vehicles) { if (!v.alive || v.team === this.me.team || v.empty || v.pos.y < -100) continue; b.copy(v.pos).sub(this.head); b.y += 1; const far = b.length(); if (far > 190) continue; const w = b.angleTo(a); if (w < near && this.battle.world.clear(this.head, b.add(this.head), v)) { near = w; best = v; } } if (best !== this.lock) { this.lock = best; if (best) this.audio.beep(this.gun.group.position, 2); } void dt; }
  // ---- the picture in a telescopic sight -----------------------------------------------------------------------------------------------
  #lens() { const s = this.gun.shape.scope; this.lens.visible = !!s; if (!s) return; this.lens.scale.setScalar(s.r); this.lens.position.set(...(s.at.toArray?.() || s.at)); }
  /** Is an eye behind the scope? Then the picture in it is worth making. */
  get scoped() { if (!this.lens.visible || !this.pose.gun.on || this.flat) return false; this.lens.getWorldPosition(a); b.copy(a).sub(this.head); const far = b.length(); return far < 0.36 && b.divideScalar(far).dot(c.set(0, 0, -1).applyQuaternion(this.gun.group.quaternion)) > 0.8; }

  // ---- what others see of you, and what you see of yourself ---------------------------------------------------------------------------------
  #show(dt, input) {
    const L = this.loco, P = this.pose, s = this.me, D = this.D; P.head.copy(this.head); P.headQuat.copy(this.headQuat); P.gunHand = D; P.torch = this.torch; const two = P.gun.on && spec(s.weapon).fore && (this.flat ? !this.loading && !(hypot(...input.hands[0].stick) > 0.3 && !this.source.alt && !s.trigger) : this.steady); P.steady = two; if (P.gun.on) { P.gun.p.copy(this.gun.group.position); P.gun.q.copy(this.gun.group.quaternion); }
    for (const i of [0, 1]) { P.hands[i].copy(L.hands[i].pos); P.quats[i].copy(this.quats[i]); const f = input.hands[i].fingers; for (const k of [0, 1, 2]) P.fingers[i][k] = f[k]; P.grabs[i] = s.seat && this.hands[i].grab !== null ? this.hands[i].grab : -1; if (i === D && P.gun.on) { P.fingers[i][0] = P.fingers[i][2] = 1; P.fingers[i][1] = max(0.3, f[1]); } else if (P.grabs[i] >= 0 || i !== D && (this.got || two)) P.fingers[i].fill(1); }
    grasp(s, P); if (P.steady) P.hands[1 - D].set(0, 0, -0.27).applyQuaternion(P.gun.q).add(P.gun.p); if (s.alive) this.#seek(dt); const B = this.body; B.group.visible = s.alive; if (s.alive) B.update(P.head, P.headQuat, P.hands, P.quats, P.fingers, dt, { holds: P.holds, world: s.seat ? null : this.battle.world }); this.jolt = max(0, (this.jolt || 0) - dt * 4);
  }
}
const ORIGIN = V(), bar = { p: V(), axis: V(), r: 0.02 }, e = new THREE.Euler(0, 0, 0, 'YXZ');
