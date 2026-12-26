// You: two arms to run with, a gun in one hand, whatever hangs on your belt, and the wheel or the stick of whatever you climb into.
// Reads input.js, moves locomotion.js or a vehicle, and tells the battle what you do. The same code runs in a headset and on a screen.
import * as THREE from 'three';
import { Locomotion } from './locomotion.js';
import { Monkey } from './monkey.js';
import { Gun, worn, gunShape, thingShape, gunMaterial } from './gunsmith.js';
import { spec, GADGETS } from './arsenal.js';
import { idle, turned } from './fleet.js';
import { controlsOf, holdOn, RIM, LEAN } from './cockpit.js';
import { newPose, grasp } from './soldierview.js';
import { settings } from './settings.js';
import { vec } from './battle.js';
import { clamp, smooth } from './rng.js';

const V = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z), Q = () => new THREE.Quaternion(), { sin, cos, PI, max, min, abs, hypot, atan2 } = Math, UP = V(0, 1, 0), X = V(1, 0, 0), a = V(), b = V(), c = V(), d = V(), n = V(), q = Q(), q2 = Q(), m = new THREE.Matrix4();
const yawOf = (quat) => { a.set(0, 0, -1).applyQuaternion(quat); if (hypot(a.x, a.z) < 0.2) a.set(0, a.y > 0 ? -1 : 1, 0).applyQuaternion(quat); return atan2(-a.x, -a.z); };      // which way somebody faces, also when they look at their feet
// What hangs where, seen from the eyes, for the right-handed: the middle of it, and how far round it a hand may be. The main gun across the chest, the pistol at the right, grenades at the left, magazines in front at the waist.
export const PLACES = [{ id: 'primary', x: 0, y: -0.3, z: -0.17, w: 0.25, h: 0.145, d: 0.2 }, { id: 'pistol', x: 0.27, y: -0.54, z: 0.02, w: 0.14, h: 0.21, d: 0.22 }, { id: 'bomb', x: -0.27, y: -0.54, z: 0.02, w: 0.14, h: 0.21, d: 0.22 }, { id: 'cell', x: 0, y: -0.57, z: -0.14, w: 0.17, h: 0.16, d: 0.2 }];
const WALK = 3.7, STROLL = 2.7, SWIM = 3.1, FREE = 1.12;

export class Player {
  constructor({ scene, audio }) {
    this.scene = scene; this.audio = audio; this.rig = new THREE.Group(); scene.add(this.rig); this.body = new Monkey(settings.wearing, { local: true, team: 0 }); this.gun = new Gun('m4'); this.spareGun = new Gun('m9'); this.group = new THREE.Group(); this.group.add(this.body.group, this.gun.group, this.spareGun.group); scene.add(this.group);
    this.thing = new THREE.Mesh(undefined, gunMaterial()); this.thing.visible = false; this.spare = new THREE.Mesh(undefined, gunMaterial()); this.spare.visible = false; this.group.add(this.thing, this.spare); this.worn = [0, 1, 2, 3].map(() => { const o = new THREE.Mesh(undefined, gunMaterial()); o.visible = false; this.group.add(o); return o; }); this.litter = []; this.trunk = 0; this.pose = Object.assign(newPose(), { gunHand: 1, steady: false, grabs: [-1, -1], gun: { on: true, p: V(), q: Q() }, thing: null });
    this.lens = new THREE.Mesh(new THREE.CircleGeometry(1, 24), new THREE.MeshBasicMaterial({ color: '#0b1016', fog: false, toneMapped: false })); this.lens.visible = false; this.gun.group.add(this.lens); this.ctl = idle(); this.controls = []; this.battle = null; this.input = null; this.hands = [0, 1].map(() => ({ grab: null, was: false, wasT: false, v: V(), last: V(), had: false, start: V(), zero: 0 })); this.quats = [Q(), Q()]; this.headQuat = Q(); this.fade = 0; this.blur = 0; this.torch = true; this.prompt = ''; this.onHit = () => {}; this.ask = () => {}; this.reset();
  }
  get me() { return this.battle?.me; }
  get head() { return this.loco ? this.loco.head : ORIGIN; }
  get D() { return settings.lefty && !this.flat ? 0 : 1; }
  /** The hand with the gun: whichever drew it. */
  get off() { return 1 - this.hg; }
  /** Is everything about a gun done by hand here? */
  get manual() { return !this.flat && settings.reload !== 'easy'; }
  reset() { this.ammo = {}; this.out = {}; this.open = {}; this.hg = this.D; this.slot = 'primary'; this.next = 0; this.kick = 0; this.loading = null; this.steady = false; this.holster = false; this.got = null; this.gotHand = 0; this.rack = null; this.pulled = 0; this.nag = 0; this.since = 9; this.heat = {}; this.hot = false; this.seat = null; this.on = null; this.burst = 0; this.zoom = 0; for (const h of this.hands) h.grab = null; }
  /** A new battle, or the same one from another place. */
  start(battle) { this.battle = battle; this.loco = new Locomotion(battle.world); this.loco.headLocal.copy(this.input?.head || this.loco.headLocal); this.loco.mayGrab = (h) => this.#mayGrab(h); this.loco.through = (h) => this.#reaches(h); this.loco.onEvent = (name, h) => this.#felt(name, h); this.reset(); this.body.setLook(settings.wearing); }
  stop() { this.battle = null; this.group.visible = false; }
  wear() { this.body.setLook(settings.wearing); }
  /** Puts the head somewhere, looking along yaw (as soldiers have it: 0 is +z). */
  put(pos, yaw) { const L = this.loco; L.headLocal.copy(this.input.head); L.teleport(pos, turned(yaw + PI - yawOf(this.input.headQuat))); this.fade = 1; }

  /** Not in battle: at the main menu. Head and hands are free, the rest stays where it was put. */
  visit(world) { this.battle = null; this.loco = new Locomotion(world); this.reset(); }
  rest(dt, source, input) { const L = this.loco; this.source = source; this.input = input; this.flat = !!source.flat; this.fade = max(0, this.fade - dt * 3); this.blur = 0; L.headLocal.copy(input.head); L.toWorld(L.headLocal, L.head); q.setFromAxisAngle(UP, L.yaw); this.headQuat.copy(q).multiply(input.headQuat); this.facing = yawOf(this.headQuat); for (const i of [0, 1]) { const h = L.hands[i]; h.holding = h.touching = false; h.local.copy(input.hands[i].pos); L.toWorld(h.local, h.pos); this.quats[i].copy(q).multiply(input.hands[i].quat); for (const k of [0, 1, 2]) this.pose.fingers[i][k] = input.hands[i].fingers[k]; } this.rig.position.copy(L.rig); this.rig.quaternion.setFromAxisAngle(UP, L.yaw); this.group.visible = !this.flat; if (this.flat) return; this.#bare(); this.body.group.visible = true; this.body.setTeam(0); this.body.update(L.head, this.headQuat, [L.hands[0].pos, L.hands[1].pos], this.quats, this.pose.fingers, dt, {}); }

  // ---- what the hands may do ------------------------------------------------------------------------------------------
  #mayGrab(h) { const i = this.loco.hands.indexOf(h); if (this.hands[i].busy || this.#seatFor(h)) return false; if (i === this.hg && !this.holster || this.#offer(i)) { this.loco.world.normal(h.pos, n); return n.y < 0.55; } return true; }
  /** Which place on your body this hand is at: one of PLACES, or null. A hand flat on the ground is on the ground. */
  #place(k) { const h = this.loco.hands[k], p = c.copy(h.pos).sub(this.head).applyAxisAngle(UP, -this.facing); if (h.touching && p.y < -0.6) return null; if (!this.D) p.x = -p.x; let best = null, near = 1; for (const z of PLACES) { const far = ((p.x - z.x) / z.w) ** 2 + ((p.y - z.y) / z.h) ** 2 + ((p.z - z.z) / z.d) ** 2; if (far < near) { near = far; best = z.id; } } return best; }
  /** What this hand could take there: 'primary', 'pistol', 'bomb', 'cell'; 'away' if it holds the gun that belongs there; or null. Then it does not hold on to the ground, which is never far below. */
  #offer(k) {
    const s = this.me; if (!s || this.flat || !this.free) return null; const z = this.#place(k), mine = k === this.hg && !this.holster; if (!z) return null; if (z === 'primary' || z === 'pistol') return this.holster || this.slot !== z ? (this.got && this.gotHand === k ? null : z) : mine ? 'away' : null; if (mine || this.got) return null; if (z === 'bomb') return s.uses > 0 ? z : null; return !this.holster && this.#hungry ? z : null;
  }
  /** Is there room for anything in the gun? */
  get #hungry() { return this.out[this.slot] || this.ammo[this.slot] < spec(this.weapon).cell; }
  #felt(name, h) { const i = this.loco.hands.indexOf(h); if (name === 'touch') { const k = this.hands[i].v.length(); if (k > 0.7) { this.audio.surface(h.surface?.mat?.name, h.pos, k); this.haptic(i, min(1, k * 0.12), 25); } } else if (name === 'grab') { this.audio.grab(h.pos); this.haptic(i, 0.4, 30); } }
  haptic(i, k, ms) { if (i >= 0) this.source?.haptic(i, k, ms); }
  /** A point on the body: on the right for a right-handed player. */
  #belt(at, out) { return out.set(at.x * (this.D ? 1 : -1), at.y, at.z).applyAxisAngle(UP, this.facing).add(this.head); }
  /** Your chest follows your eyes, but not at once and not all the way: look down at your hip and the holster stays where it is. */
  #follow(dt, input) { const want = yawOf(input.headQuat), low = a.set(0, 0, -1).applyQuaternion(input.headQuat).y < -0.4, most = low ? 0.85 : 0.5; let far = turned(want - this.trunk); if (abs(far) > most) { this.trunk = turned(want - Math.sign(far) * most); far = Math.sign(far) * most; } this.trunk = turned(this.trunk + far * min(1, dt * (low ? 0.25 : 3))); return this.flat ? yawOf(this.headQuat) : turned(this.loco.yaw + this.trunk); }
  #bare() { this.gun.group.visible = this.spareGun.group.visible = this.thing.visible = this.spare.visible = false; for (const o of this.worn) o.visible = false; for (const q of this.litter) q.o.removeFromParent(); this.litter.length = 0; }

  /** Once a frame, after the battle has moved on. source: XRInput or FlatInput; input: what it read. live: are the hands ours to use, or busy with a menu? */
  update(dt, source, input, live = true) {
    this.source = source; this.input = input; const B = this.battle, s = this.me, L = this.loco; if (!B || !s) return; this.flat = !!source.flat; this.fade = max(0, this.fade - dt * 3); const D = this.D, reach = settings.seated && !this.flat ? 1.28 : 1; this.group.visible = true;
    if (s.fresh) { s.fresh = false; this.reset(); this.#stock(); this.put(s.pos, s.yaw); } if (s.refill) { s.refill = false; this.#stock(); } this.body.setTeam(s.team); const sat = s.seat;
    const place = [0, 1].map((i) => this.hands[i].at = (this.hands[i].at || V()).copy(input.hands[i].pos).sub(input.head).multiplyScalar(reach).add(input.head)); this.prompt = '';
    if (!s.alive) this.#dead(dt, input); else if (s.seat) this.#sit(dt, input, place, live); else this.#move(dt, input, place, live);
    q.setFromAxisAngle(UP, L.yaw); this.headQuat.copy(q).multiply(input.headQuat); this.facing = this.#follow(dt, input); for (const i of [0, 1]) { this.quats[i].copy(q).multiply(input.hands[i].quat); const h = this.hands[i]; h.v.lerp(a.copy(L.hands[i].pos).sub(h.last).divideScalar(max(dt, 0.004)), min(1, dt * 22)); h.last.copy(L.hands[i].pos); }
    if (s.alive) { this.#belts(dt, input, live); this.#arms(dt, input, live); } else { this.#bare(); this.pose.gun.on = false; }
    this.#show(dt, input); this.rig.position.copy(L.rig); this.rig.quaternion.setFromAxisAngle(UP, L.yaw); a.set(0, 0, -1).applyQuaternion(this.headQuat); s.yaw = atan2(a.x, a.z); s.pitch = Math.asin(clamp(a.y, -1, 1)); if (!sat || s.seat) { s.pos.copy(this.head); s.vel.copy(s.seat ? s.seat.v.vel : L.vel); } /* whoever has just got up is where the battle has put them, and we go there next */ for (const i of [0, 1]) { this.hands[i].was = input.hands[i].squeeze; this.hands[i].wasT = input.hands[i].trigger; }
    const fast = s.seat ? s.seat.v.vel.length() * 0.5 : L.vel.length(), want = this.flat ? 0 : settings.vignette * smooth(2.5, 9, fast); this.blur += (want - this.blur) * min(1, dt * 6);
  }
  #stock() { const s = this.me; for (const k of ['primary', 'pistol']) { this.ammo[k] = spec(s.loadout[k]).cell; this.out[k] = this.open[k] = false; } s.uses = GADGETS[s.loadout.gadget].n; this.loading = null; }

  // ---- on your own hands -------------------------------------------------------------------------------------------------
  #move(dt, input, place, live) {
    const L = this.loco, B = this.battle, s = this.me, off = 1 - this.D; if (this.seat) { this.seat = null; this.ctl = idle(); this.on = s.on; this.put(s.pos, s.yaw); L.vel.copy(s.vel); for (const h of this.hands) h.grab = null; } if (s.moved) { s.moved = false; this.put(s.pos, s.yaw); }
    // something that moves under us takes us along
    const under = this.#carrier(); if (under && under.vel.lengthSq() > 1e-4) L.ride((p) => under.carry(p), under.swing); if (this.on && !under) L.vel.add(this.on.vel); else if (under && !this.on) L.vel.sub(under.vel); this.on = under; s.on = under; if (under) under.down(L.down); else L.down.set(0, -1, 0);
    const st = input.hands[off].stick, f = yawOf(input.headQuat) + L.yaw; L.pace = this.pace; L.ahead.set(-sin(f), 0, -cos(f)); L.swim.set(0, 0, 0);
    if (live && L.wet > 0) { a.set(0, 0, -1).applyQuaternion(this.headQuat); const up = L.wet > 0.5 || a.y < -0.4 ? a.y * SWIM * st[1] : 0; L.swim.set((cos(f) * st[0] - sin(f) * st[1]) * SWIM, up, (-sin(f) * st[0] - cos(f) * st[1]) * SWIM); if (L.swim.length() > SWIM) L.swim.setLength(SWIM); }
    if ((this.flat || settings.walk) && live) { const k = this.pace * (this.flat ? (this.source.alt ? 0.6 : 1) * WALK : STROLL); L.walk ??= { x: 0, z: 0, jump: 0, stop: true }; L.walk.x = (cos(f) * st[0] - sin(f) * st[1]) * k; L.walk.z = (-sin(f) * st[0] - cos(f) * st[1]) * k; L.walk.stop = this.flat; if (this.flat && this.source.jump) { L.walk.jump = 4.9; this.source.jump = 0; } } else L.walk = null;
    L.update(dt, { head: input.head, hands: [0, 1].map((i) => ({ pos: place[i], grip: live && !this.flat && input.hands[i].squeeze })) }); if (live) this.#turn(dt, input.hands[this.D].stick[0]);
    // a seat within reach? A hand takes hold of it, and you sit. On a screen, a key does it at the door
    if ((this.seen = (this.seen ?? 0) - dt) < 0) { this.seen = 0.1; this.near = null; for (const p of this.flat ? [a.set(L.head.x, L.head.y - 0.2, L.head.z)] : [L.hands[0].pos, L.hands[1].pos, L.hands[0].target, L.hands[1].target]) { const f = B.seatNear(s.id, p, this.flat ? 1.7 : 0.95, !this.flat); if (f && (!this.near || f.far < this.near.far)) this.near = f; } }
    if (this.near && (!this.near.v.alive || !this.near.v.empty && this.near.v.team !== s.team)) this.near = null; if (!this.near) return; const { v, i } = this.near, what = `${v.spec.seats[i].name}, ${v.spec.name}`; if (this.flat) { this.prompt = `${this.key('use')}  ${what}`; if (live && input.taps.has('low' + off)) { this.ask('enter', [v.id, i]); this.audio.clunk(L.head); } return; }
    this.prompt = `Grab the ${v.spec.seats[i].shut ? 'door' : 'seat'}:  ${what}`; for (const k of live ? [0, 1] : []) { const h = this.hands[k], f = L.hands[k].holding || h.busy ? null : this.#seatFor(L.hands[k]); if (f && !h.seat) this.haptic(k, 0.3, 25); h.seat = f; if (f && input.hands[k].squeeze && !h.was && !this.#offer(k)) { h.busy = true; h.seat = null; this.ask('enter', [f.v.id, f.i]); this.audio.clunk(L.head); this.haptic(k, 0.8, 70); break; } }
  }
  /** What moves under us and takes us along: something we stand on, hold on to, or are inside of. Once it has us it does not lose us again for a hop or a bump: only when we are well clear of it. */
  #carrier() {
    const L = this.loco, H = L.head, mid = a.set(H.x, H.y - 0.35, H.z); for (const v of this.battle.vehicles) { if (v.pos.y < -100 || v.pos.distanceTo(H) > v.radius + 3) continue; if (v.inside(mid) || v.dist(H.x, H.y - 0.72, H.z) < 0.1 || L.hands.some((h) => (h.holding || h.touching) && h.surface === v)) return v; } const v = this.on; return v && v.pos.y > -100 && (v.inside(mid, 0.3) || v.dist(H.x, H.y - 0.5, H.z) < 0.85) ? v : null;
  }
  /** The free seat that this hand could take hold of: { v, i, far }, or null. A hand that is stopped by the side of the car counts as well, if your real one is at the seat. */
  #seatFor(h) { const s = this.me; if (!s || this.flat) return null; return this.battle.seatNear(s.id, h.pos, 0.32, true) || this.battle.seatNear(s.id, h.target, 0.32, true); }
  /** The vehicle that this hand may reach into, since it is on its way to a seat in it: over the cushion, but not through the floor. */
  #reaches(h) { const s = this.me; if (!s || this.flat || h.holding) return null; const f = this.near && this.battle.seatNear(s.id, h.target, 0.6, true); if (!f || f.v.spec.seats[f.i].shut) return null; f.v.eye(f.i, b); return f.v.toLocal(h.target, a).y > f.v.toLocal(b, b).y - 0.92 ? f.v : null; }
  /** How fast you are for what you carry: a heavy gun in your hands slows you down, empty hands run best. */
  get pace() { return this.holster ? FREE : 1 - (spec(this.weapon)?.heft || 0); }
  /** What a button is called on what you hold. */
  key(what) { const F = this.flat, l = this.D ? 'XYAB' : 'ABXY'; return { use: F ? '[E]' : l[0], menu: F ? '[Esc]' : l[1], swap: F ? '[Q]' : l[2], reload: F ? '[R]' : l[3], seat: F ? '[Tab]' : 'Stick click' }[what]; }
  #turn(dt, x) { if (this.flat) return; if (settings.turn === 'smooth') { if (abs(x) > 0.2) this.loco.turn(-x * 2.3 * dt); return; } if (abs(x) > 0.65) { if (!this.turnedOnce) { this.turnedOnce = true; this.loco.turn(-Math.sign(x) * PI / 6); } } else if (abs(x) < 0.4) this.turnedOnce = false; }
  #dead(dt, input) { const L = this.loco; for (const h of this.hands) h.grab = null; this.seat = null; this.on = null; L.walk = null; L.vel.set(0, 0, 0); if (!this.flat) this.#turn(dt, input.hands[this.D].stick[0]); L.headLocal.copy(input.head); L.toWorld(L.headLocal, L.head); for (const i of [0, 1]) { const h = L.hands[i]; h.holding = h.touching = false; h.local.copy(this.hands[i].at); L.toWorld(h.local, h.pos); } }

  // ---- in a seat ---------------------------------------------------------------------------------------------------------------
  #sit(dt, input, place, live) {
    const L = this.loco, s = this.me, { v, i } = s.seat, S = v.spec, off = 1 - this.D; if (!this.seat || this.seat.v !== v || this.seat.i !== i) { this.seat = { v, i }; this.base = input.head.clone(); L.yaw = turned(v.yaw + S.seats[i].yaw + PI - yawOf(input.headQuat)); for (const h of this.hands) h.grab = null; this.sat = 0; this.heat = {}; this.hot = false; this.next = 0.3; this.fade = 1; this.ctl = idle(); v.hands = null; } else if (!this.flat || !(S.fly && i === 0 || v.gunOf(i) === 'main')) L.yaw += v.swing;
    v.eye(i, d); b.copy(input.head).sub(this.base); if (this.flat) b.set(0, 0, 0); if (b.length() > 0.45) { this.base.add(a.copy(b).setLength(b.length() - 0.45)); b.setLength(0.45); } b.applyAxisAngle(UP, L.yaw); L.head.copy(d).add(b); L.headLocal.copy(input.head); L.rig.copy(L.head).sub(a.copy(input.head).applyAxisAngle(UP, L.yaw)); L.vel.set(0, 0, 0);
    for (const k of [0, 1]) { const h = L.hands[k]; h.holding = h.touching = false; h.surface = null; h.local.copy(place[k]); L.toWorld(place[k], h.pos); } const flying = S.fly && i === 0; if (live && !flying) this.#turn(dt, input.hands[this.D].stick[0]);
    const up = S.stand && (S.sea || !v.ground && v.high > 1.5); this.sat = (this.sat || 0) + dt; if (this.sat < 6) this.prompt = `${this.key('use')}  ${up ? 'Stand up' : 'Get out'}`; if (live && input.taps.has('low' + off)) { this.ask('exit', []); return; } if (live && input.taps.has('click' + off)) { const k = S.seats.findIndex((_, j) => j > i && v.seats[j] === null), j = k >= 0 ? k : S.seats.findIndex((_, j) => j !== i && v.seats[j] === null); if (j >= 0) this.ask('enter', [v.id, j]); }
    controlsOf(v, i, this.controls); this.#take(input, live); if (this.#leave(dt, input, live)) { this.ask('exit', []); return; } const g = v.gunOf(i); if (i === 0) this.#drive(dt, input, v, live); if (g !== null) this.#mounted(dt, input, v, i, g, live);
  }
  /** Whoever drives, or stands at a gun, can also get out by taking hold of the seat beside them for a moment. */
  #leave(dt, input, live) {
    if (this.flat || this.free) return false; for (const k of [0, 1]) { const h = this.hands[k], p = this.loco.hands[k].pos, L = this.loco.head, low = p.y - L.y < -0.42 && hypot(p.x - L.x, p.z - L.z) < 0.42, on = live && low && h.grab === null && input.hands[k].squeeze && (!h.was || h.out > 0); if (!on) { h.out = 0; continue; } if (!h.out) this.haptic(k, 0.3, 30); h.out += dt; this.prompt = 'Hold on to the seat to get out'; if (h.out > 0.35) { h.out = 0; h.busy = true; this.haptic(k, 1, 90); return true; } } return false;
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
    const s = this.me, L = this.loco, H = this.hands, D = this.D; if (!live) return; this.since += dt; if (!this.free) { this.got = null; return; } const lamp = this.holster ? 1 - D : this.off; if (this.flat ? input.taps.has('lamp') : input.hands[lamp].trigger && !H[lamp].wasT && !(this.got && this.gotHand === lamp) && !this.steady) this.#lamp();
    const other = this.slot === 'primary' ? 'pistol' : 'primary', low = input.taps.has('low' + D) || !this.flat && input.taps.has('low' + this.hg), high = input.taps.has('high' + D); if (this.manual) { if (low) this.#drop(); if (high) this.#shut(); } else { if (low) this.#swap(other); if (high) this.#reload(); } if (input.taps.has('click' + D)) this.#hang(!this.holster);
    if (this.flat) { if (input.taps.has('gadget') && s.uses > 0) { this.look(d); d.y += 0.12; d.normalize(); a.copy(this.head).addScaledVector(d, 0.45); this.#throw(a, d.multiplyScalar(15).add(L.vel)); } H[0].busy = true; return; }
    for (const k of [0, 1]) {
      const h = H[k], squeeze = input.hands[k].squeeze, offer = L.hands[k].holding ? null : this.#offer(k); if (offer !== h.offer) { h.offer = offer; if (offer && !squeeze) this.haptic(k, 0.14, 12); }
      if (squeeze && !h.was && !L.hands[k].holding) {
        if (k !== this.hg && !this.holster && !this.got && this.#handle(k)) h.busy = true; else if (offer) {
          h.busy = true; if (offer === 'away') this.#hang(true); else if (offer === 'bomb') { this.got = s.loadout.gadget; this.gotHand = k; this.audio.pin(L.hands[k].pos); this.haptic(k, 0.5, 40); } else if (offer === 'cell') { this.got = 'cell'; this.gotHand = k; this.audio.draw(L.hands[k].pos); this.haptic(k, 0.4, 25); } else this.#draw(offer, k);
        }
      } else if (!squeeze) {
        // let go where it belongs, and it hangs there again; let go anywhere else, and a grenade flies and a magazine falls
        if (h.was && offer === 'away' && this.since > 0.6 && !L.hands[k].holding) this.#hang(true); if (this.got && this.gotHand === k) { const what = this.got, at = this.#place(k); this.got = null; if (at === (what === 'cell' ? 'cell' : 'bomb')) this.audio.stow(L.hands[k].pos); else if (what === 'cell') this.#litter(L.hands[k].pos, this.quats[k], d.copy(h.v)); else { this.got = what; this.#throw(L.hands[k].pos, d.copy(h.v).multiplyScalar(1.5)); this.got = null; } } if (k === this.off) { this.steady = false; if (this.rack?.hand) this.#let(); } h.busy = false;
      }
    }
    if (this.got === 'cell') { if (this.holster || this.got === 'cell' && this.gotHand === this.hg) this.got = null; else if (this.#onGun(this.gun.shape.at, a).distanceTo(L.hands[this.gotHand].pos) < 0.14) this.#insert(); }
  }
  /** A point on the gun, in the world. */
  #onGun(p, out) { return out.copy(p).applyQuaternion(this.gun.group.quaternion).add(this.gun.group.position); }
  /** The free hand takes hold of the gun: at the far end, to aim or to pump, or by the bolt when that has to be pulled. */
  #handle(k) {
    const W = spec(this.weapon), p = this.loco.hands[k].pos, fore = W.fore ? this.#onGun(b.set(0, 0, -0.27), a).distanceTo(p) / 0.2 : 9, bolt = this.manual && this.open[this.slot] && !W.pump ? this.#onGun(this.gun.shape.rack, a).distanceTo(p) / 0.13 : 9; if (min(fore, bolt) > 1) return false;
    if (bolt < fore) { this.rack = { hand: true, from: this.#along(p), back: false }; this.haptic(k, 0.35, 20); this.audio.click(); } else { this.steady = true; this.haptic(k, 0.3, 20); } return true;
  }
  /** How far back a hand is along the gun. */
  #along(p) { return a.copy(p).sub(this.gun.group.position).applyQuaternion(q.copy(this.gun.group.quaternion).invert()).z; }
  /** The bolt, the slide or the pump, moved by hand: all the way back, and forward again. */
  #work() {
    const W = spec(this.weapon), open = this.open[this.slot], hand = this.loco.hands[this.off].pos; if (!this.manual || !open) { this.rack = null; this.pulled = 0; return; } if (W.pump) { if (!this.steady) { this.rack = null; this.pulled = 0; return; } const z = this.#along(hand); this.rack ??= { from: z, back: false }; if (!this.rack.back) this.rack.from = min(this.rack.from, z); } const R = this.rack; if (!R) { this.pulled = 0; return; }
    const way = this.#along(hand) - R.from; this.pulled = clamp(way / max(0.05, this.gun.shape.slide), 0, 1); if (!R.back && way > 0.05) { R.back = true; this.audio[W.pump ? 'pump' : 'bolt'](hand); this.haptic(this.off, 0.6, 30); this.haptic(this.hg, 0.25, 20); } else if (R.back && way < 0.025) this.#let();
  }
  /** The bolt is let go of, or pushed home. */
  #let() { const back = this.rack?.back; this.rack = null; this.pulled = 0; if (back) this.#shut(true); }
  /** B, or the bolt pulled by hand: a round goes into the chamber. */
  #shut(byHand = false) { const k = this.slot, W = spec(this.weapon); if (this.holster || !this.open[k]) return; if (this.ammo[k] <= 0) { this.audio.dry(this.gun.group.position); this.nag = 3; return; } this.open[k] = false; this.next = max(this.next, 0.12); if (!byHand || !W.pump) this.audio[W.pump ? 'pump' : 'bolt'](this.gun.group.position); this.haptic(this.hg, 0.5, 35); }
  /** A: the magazine, the empty case or the empty tube falls out. A round that is already in the chamber stays there. */
  #drop() {
    const k = this.slot, W = spec(this.weapon), G = this.gun; if (this.holster) return; if (W.feed === 'shell' || W.feed === 'rocket' || this.out[k] || W.feed === 'round' && this.ammo[k] > 0) { this.audio.click(); this.nag = 3; return; } if (W.feed === 'mag') { this.ammo[k] = this.ammo[k] > 0 && !this.open[k] ? 1 : 0; if (!this.ammo[k]) this.open[k] = true; } this.out[k] = true; this.audio.cellOut(G.group.position); this.haptic(this.hg, 0.4, 25); this.battle.on({ t: 'reload', who: this.me.id }); if (W.feed !== 'round' || W.seek) this.#litter(this.#onGun(G.shape.at, b), G.group.quaternion, d.set(0, -0.6, 0).add(this.loco.vel));
  }
  /** What the free hand holds goes into the gun. */
  #insert() {
    const k = this.slot, W = spec(this.weapon), hand = this.gotHand; if (W.feed !== 'shell' && !this.out[k]) { if (this.nag <= 0) { this.audio.click(); this.haptic(hand, 0.5, 60); } this.nag = 3; return; } this.got = null; this.nag = 0;
    if (W.feed === 'shell') { if (this.ammo[k] <= 0) this.open[k] = true; this.ammo[k] = min(W.cell, this.ammo[k] + W.few); } else { this.ammo[k] = W.cell; this.out[k] = false; if (W.feed !== 'mag') this.open[k] = false; } this.audio.cellIn(this.loco.hands[hand].pos); this.haptic(hand, 0.8, 50); this.haptic(this.hg, 0.5, 50);
  }
  /** Draws a gun with this hand. The other one goes back to its place by itself. */
  #draw(slot, k) { this.hg = k; this.steady = false; this.rack = null; if (this.got) this.got = null; if (slot === this.slot) this.#hang(false); else this.#swap(slot); this.haptic(k, 0.45, 35); }
  /** Seconds until this launcher may fire again. */
  waits(id = this.weapon) { return max(0, (this.me?.ready?.[id] || 0) - (this.battle?.time || 0)); }
  /** What has to be done before the gun in your hand fires again, in a few words. */
  #todo(dt) {
    const k = this.slot, W = spec(this.weapon), ammo = this.ammo[k], out = this.out[k], open = this.open[k], got = this.got === 'cell'; this.nag = max(0, this.nag - dt); const left = this.waits(); if (left > 0 && !this.wasWaiting) this.wasWaiting = this.weapon; if (this.wasWaiting && this.waits(this.wasWaiting) <= 0) { if (this.wasWaiting === this.weapon && !this.holster) { this.audio.beep(this.gun.group.position, 2); this.haptic(this.hg, 0.6, 60); } this.wasWaiting = null; }
    const idle = this.holster || !this.pose.gun.on || !(out || open || ammo <= 0); this.lack = idle ? 0 : (this.lack || 0) + dt; if (this.holster || !this.pose.gun.on) return ''; if (idle || !this.manual) return left > 0 ? `Ready in ${Math.ceil(left)} s` : ''; if (this.lack < (W.pump || W.bolt ? 1.4 : 0.7) && this.nag <= 0) return ''; const A = this.key('swap'), B = this.key('reload'), NAME = { m79: 'a grenade', rpg7: 'a rocket', javelin: 'a new tube' }[this.weapon] || (W.feed === 'shell' ? 'shells' : W.kind === 'machine' ? 'a new belt' : 'a magazine');
    if (W.feed !== 'shell' && ammo <= 0 && !out || got && !out && W.feed !== 'shell') return `${A}  ${W.seek ? 'drops the empty tube' : W.feed === 'round' ? 'opens the barrel' : W.kind === 'machine' ? 'drops the empty box' : 'drops the magazine'}`; if (got) return W.feed === 'rocket' ? 'Push it into the front' : W.feed === 'round' && !W.seek ? 'Push it into the barrel' : W.feed === 'shell' ? 'Push them in from below' : 'Push it into the gun'; if (out || ammo <= 0) return `Take ${NAME} from your waist`; if (open) return W.pump ? `Pump it, or press ${B}` : W.bolt ? `Work the bolt, or press ${B}` : W.kind === 'pistol' ? `Pull the slide back, or press ${B}` : `Pull the bolt back, or press ${B}`; return '';
  }
  /** An empty magazine falls to the ground, and lies there for a while. */
  #litter(p, quat, vel) { if (this.litter.length > 5) this.litter.shift().o.removeFromParent(); const o = new THREE.Mesh(this.gun.shape.cell, gunMaterial()); o.position.copy(p); o.quaternion.copy(quat); this.group.add(o); this.litter.push({ o, v: vel.clone(), left: 9, spin: new THREE.Vector3(Math.random() - 0.5, Math.random() - 0.5, Math.random() - 0.5).multiplyScalar(9) }); }
  #falling(dt) { const W = this.battle.world; this.litter = this.litter.filter((l) => { if ((l.left -= dt) <= 0) { l.o.removeFromParent(); return false; } if (l.still) return true; l.v.y -= 9.8 * dt; const p = l.o.position; p.addScaledVector(l.v, dt); const w = l.spin.length(); if (w > 0.1) l.o.quaternion.premultiply(q.setFromAxisAngle(a.copy(l.spin).divideScalar(w), w * dt)); if (W.dist(p.x, p.y, p.z) < 0.02) { this.audio.clunk(p); if (abs(l.v.y) < 1.4) l.still = true; p.addScaledVector(W.normal(p, n) || n, 0.02); l.v.set(l.v.x * 0.4, abs(l.v.y) * 0.25, l.v.z * 0.4); l.spin.multiplyScalar(0.4); } return true; }); }
  /** Where your lamp is, and which way it shines: on the gun if that is out, otherwise on your helmet. */
  lampAt(pos, dir) { const G = this.gun.group; if (this.pose.gun.on && !this.loading) { this.gun.mouth(pos); dir.set(0, 0, -1).applyQuaternion(this.flat ? this.headQuat : G.quaternion); if (this.flat) pos.addScaledVector(dir, 0.05); } else { dir.set(0, -0.12, -1).normalize().applyQuaternion(this.headQuat); pos.copy(this.head).addScaledVector(dir, 0.14); } }
  #lamp() { this.torch = !this.torch; this.audio.click(); this.haptic(this.off, 0.3, 20); }
  /** Hangs the gun where it belongs, or takes it from there. */
  #hang(on) { this.holster = on; this.since = 0; this.loading = null; this.steady = false; this.burst = 0; this.next = max(this.next, 0.15); this.rack = null; if (on && this.got === 'cell') this.got = null; this.audio[on ? 'stow' : 'draw'](a.copy(this.head).setY(this.head.y - 0.4)); this.haptic(this.hg, on ? 0.5 : 0.35, 35); if (on && this.hg !== this.D) this.hg = this.D; }
  get weapon() { const l = this.me.loadout; return this.slot === 'primary' ? l.primary : l.pistol; }
  #swap(to) { this.holster = false; this.since = 0; if (to === this.slot && !this.loading) { this.audio.draw(this.head); return; } this.slot = to; this.loading = null; this.steady = false; this.next = 0.28; this.burst = 0; this.kick = 0; this.rack = null; if (this.got === 'cell') this.got = null; this.audio.draw(this.head); this.haptic(this.hg, 0.35, 30); }
  #reload() { const W = spec(this.weapon); if (this.loading || this.holster || this.ammo[this.slot] >= W.cell && !this.open[this.slot]) return; this.loading = { t: 0, need: W.reload }; this.ammo[this.slot] = 0; this.out[this.slot] = this.open[this.slot] = false; this.audio.cellOut(this.gun.group.position); this.battle.on({ t: 'reload', who: this.me.id }); }
  #throw(from, vel) {
    const s = this.me, g = s.loadout.gadget; if (!(s.uses > 0)) return; s.uses--; if (g === 'mine') { const T = this.battle.world.terrain; a.copy(from); a.y = this.battle.stand(a.x, a.z, a.y); if (a.y < T.water) a.y = T.water; this.ask('mine', [vec(a)]); this.audio.beep(a, 2); return; } const sp = vel.length(); if (sp > 19) vel.setLength(19); if (sp < 0.4) vel.set(0, -0.5, 0); this.battle.launch(s.id, g, from, b.copy(vel).normalize(), { speed: vel.length() }); this.audio.draw(from);
  }
  #arms(dt, input, live) {
    const s = this.me, D = this.hg, off = 1 - D, L = this.loco, G = this.gun, P = this.pose, id = this.weapon, W = spec(id), slot = this.slot; s.weapon = id; const armed = P.gun.on = this.free && !this.holster; G.group.visible = armed; if (G.id !== id) { G.set(id); this.#lens(); } this.next = max(0, this.next - (this.free ? dt : 0)); this.kick *= Math.exp(-dt * 9); if (!s.seat || this.free) { s.trigger = 0; if (this.free) this.mount = null; }
    if (armed) {
      const g = G.group; g.position.copy(L.hands[D].pos); q.copy(this.quats[D]); if (this.steady && !this.flat) { d.copy(L.hands[off].pos).sub(g.position); if (d.length() > 0.62 || d.length() < 0.08) this.steady = false; else { d.normalize(); a.set(0, 1, 0).applyQuaternion(q); c.crossVectors(d, a).normalize(); a.crossVectors(c, d); m.makeBasis(c, a, b.copy(d).negate()); q2.setFromRotationMatrix(m); this.hold ??= q2.clone(); if (this.hold.angleTo(q2) > 0.6) this.hold.copy(q2); q.copy(this.hold.slerp(q2, min(1, dt * 40))); } } else this.hold = null;
      const two = this.flat ? W.fore : this.steady; g.quaternion.copy(q).multiply(q2.setFromAxisAngle(X, this.kick)); g.position.addScaledVector(a.set(0, 0, 1).applyQuaternion(q), min(0.05, this.kick * 0.5)); if (this.loading && !this.flat) g.quaternion.multiply(q2.setFromAxisAngle(X, 0.25 * sin(PI * min(1, this.loading.t / this.loading.need)))); else if (this.loading) g.quaternion.multiply(q2.setFromAxisAngle(X, -0.5 * sin(PI * min(1, this.loading.t / this.loading.need)))); g.updateMatrixWorld();
      if (this.loading) { this.loading.t += dt; if (this.loading.t > this.loading.need) { this.loading = null; this.ammo[this.slot] = W.cell; this.audio.cellIn(g.position); this.haptic(D, 0.6, 40); } } this.#work(); this.#pull(dt, input, live, W, id, two); G.cell.visible = this.manual ? !this.out[slot] && (W.feed !== 'rocket' && W.feed !== 'shell' || this.ammo[slot] > 0) : this.ammo[slot] > 0 || !!this.loading && this.loading.t > this.loading.need * 0.6; G.update(dt, { pump: this.manual ? max(this.pulled, this.open[slot] && W.stays ? 1 : 0) : W.pump || W.bolt ? this.pumped(W) : 0 });
    } else this.steady = false;
    // whatever is not in a hand hangs where it belongs
    const on = !this.flat && !s.seat, side = this.D ? 1 : -1, other = slot === 'primary' ? 'pistol' : 'primary', R = this.spareGun, near = (id) => 1 + 0.1 * (this.hands[0].offer === id || this.hands[1].offer === id); if (!armed && this.holster && on) { G.group.visible = true; G.hang(this.head, this.facing, side); G.group.scale.setScalar(near(slot)); G.cell.visible = !this.out[slot]; G.update(dt); G.group.updateMatrixWorld(); } else G.group.scale.setScalar(1);
    R.set(s.loadout[other]); R.group.visible = on; if (on) { R.hang(this.head, this.facing, side); R.group.scale.setScalar(near(other)); R.cell.visible = !this.out[other]; } const [m1, m2, b1, b2] = this.worn, cell = armed || this.holster ? gunShape(id).cell : null; q.setFromAxisAngle(UP, this.facing);
    [m1, m2].forEach((o, i) => { o.visible = on && !!cell; if (!o.visible) return; o.geometry = cell; const rocket = W.feed === 'rocket' || W.seek; this.#belt(a.set((i ? 1 : -1) * (W.kind === 'machine' ? 0.075 : 0.05), -0.47, -0.145), o.position); o.quaternion.copy(q); if (rocket) o.quaternion.multiply(q2.setFromAxisAngle(X, PI / 2)); o.scale.setScalar((rocket ? 0.55 : 0.95) * near('cell')); if (i && rocket) o.visible = false; });
    [b1, b2].forEach((o, i) => { o.visible = on && s.uses > i + (this.got && this.got !== 'cell' ? 1 : 0); if (!o.visible) return; o.geometry = thingShape(s.loadout.gadget); const big = s.loadout.gadget === 'mine' || s.loadout.gadget === 'medkit'; this.#belt(a.set(-0.235, -0.45, big ? 0 : (i ? 0.045 : -0.045)), o.position); if (big) o.position.y -= i * 0.05; o.quaternion.copy(q); if (big) o.quaternion.multiply(q2.setFromAxisAngle(UP, PI / 2)); o.scale.setScalar((big ? 0.8 : 1) * near('bomb')); }); this.#falling(dt);
    const T = this.thing, C = this.spare, hold = this.gotHand, hand = L.hands[hold].pos; T.visible = C.visible = false; P.thing = null; if (this.got === 'cell') { C.visible = true; C.geometry = G.shape.cell; C.position.copy(hand); C.quaternion.copy(this.quats[hold]); } else if (this.got) { T.visible = true; T.geometry = thingShape(this.got); T.position.copy(hand).addScaledVector(a.set(0, 0, -1).applyQuaternion(this.quats[hold]), 0.05); T.quaternion.copy(this.quats[hold]); P.thing = this.got; } P.thingHand = hold; const todo = this.#todo(dt); if (todo && !this.prompt) this.prompt = todo;
  }
  pumped(W) { const t = 1 - this.next * W.rate; return this.next > 0 ? max(0, 1 - abs(t - 0.55) / 0.22) : 0; }
  /** The trigger. */
  #pull(dt, input, live, W, id, two) {
    const s = this.me, D = this.hg, h = input.hands[D], trig = live && h.trigger, fresh = trig && !this.hands[D].wasT, G = this.gun, slot = this.slot; if (this.steady || this.flat) s.aiming = trig || (this.flat ? this.source.alt : true); else s.aiming = trig; if (!this.manual && (W.pump || W.bolt) && this.next > 0 && !this.pumpDone && this.pumped(W) > 0.5) { this.pumpDone = true; this.audio[W.bolt ? 'bolt' : 'pump'](G.group.position); this.haptic(D, 0.3, 25); }
    if (!trig && this.burst <= 0) return; if (this.loading) { if (fresh) this.audio.dry(G.group.position); this.burst = 0; return; } if (this.manual && (this.open[slot] || this.ammo[slot] <= 0)) { this.burst = 0; if (fresh) { this.audio.dry(G.group.position); this.haptic(D, 0.2, 15); this.nag = 3; } return; } if (this.ammo[slot] <= 0) { this.burst = 0; if (fresh) { this.audio.dry(G.group.position); this.#reload(); } return; } if (W.wait && this.waits(id) > 0) { if (fresh) { this.audio.dry(G.group.position); this.haptic(D, 0.2, 15); } return; }
    if (this.next > 0) return; if (W.burst) { if (this.burst <= 0) { if (!trig) return; this.burst = W.burst; } } else if (!W.auto && !fresh) return;
    G.mouth(c); a.set(0, 0, -1).applyQuaternion(G.group.quaternion); d.copy(a); if (this.flat) { this.look(d); const far = this.battle.trace(this.head, d, W.range, s.id, s.team, s.seat?.v).far; b.copy(this.head).addScaledVector(d, max(3, far)); d.copy(b).sub(c).normalize(); } else this.#help(c, d, W); this.battle.world.sweep(this.head, c, 0.02, b); const from = b.distanceTo(c) > 0.04 ? b.addScaledVector(d, -0.05).clone() : c.clone();      // a gun poked through a wall shoots from this side of it
    let target = null; if (W.seek) target = this.lock?.id ?? null; const r = this.battle.fire(s.id, id, from, d.clone(), { skip: s.seat?.v || null, wide: two && !this.flat ? 0.55 : this.flat && this.source.alt ? 0.55 : 1, target }); this.#told(r, id); this.ammo[slot]--; if (W.wait) (s.ready ??= {})[id] = this.battle.time + W.wait; if (this.manual) { if (W.feed === 'rocket') this.out[slot] = true; else if (W.feed !== 'round' && (W.pump || W.bolt || this.ammo[slot] <= 0)) this.open[slot] = true; } s.trigger = 1; s.fired = this.battle.time; this.pumpDone = false; G.fired(); this.next = 1 / W.rate; if (W.burst && --this.burst <= 0) this.next = W.pause;
    this.kick = min(0.45, this.kick + W.kick * PI / 180 * (two ? 0.5 : 1.1)); this.haptic(D, min(1, 0.35 + W.kick * 0.16), 25 + W.kick * 18); if (this.steady) this.haptic(1 - D, 0.3, 25); if (this.flat) this.source.pitch = min(1.45, this.source.pitch + W.kick * PI / 180 * 0.35); if (this.ammo[slot] <= 0 && W.cell > 1) this.audio.dry(G.group.position);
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
    const L = this.loco, P = this.pose, s = this.me, D = this.hg; P.head.copy(this.head); P.headQuat.copy(this.headQuat); P.gunHand = D; P.torch = this.torch; const two = P.gun.on && spec(s.weapon).fore && (this.flat ? !this.loading && !(hypot(...input.hands[0].stick) > 0.3 && !this.source.alt && !s.trigger) : this.steady); P.steady = two; if (P.gun.on) { P.gun.p.copy(this.gun.group.position); P.gun.q.copy(this.gun.group.quaternion); }
    for (const i of [0, 1]) { P.hands[i].copy(L.hands[i].pos); P.quats[i].copy(this.quats[i]); const f = input.hands[i].fingers; for (const k of [0, 1, 2]) P.fingers[i][k] = f[k]; P.grabs[i] = s.seat && this.hands[i].grab !== null ? this.hands[i].grab : -1; if (i === D && P.gun.on) { P.fingers[i][0] = P.fingers[i][2] = 1; P.fingers[i][1] = max(0.3, f[1]); } else if (P.grabs[i] >= 0 || this.got && this.gotHand === i || i !== D && (two || this.rack?.hand)) P.fingers[i].fill(1); }
    grasp(s, P); if (P.steady) P.hands[1 - D].set(0, 0, -0.27).applyQuaternion(P.gun.q).add(P.gun.p); if (s.alive) this.#seek(dt); const B = this.body; B.group.visible = s.alive; if (s.alive) B.update(P.head, P.headQuat, P.hands, P.quats, P.fingers, dt, { holds: P.holds, world: s.seat ? null : this.battle.world, yaw: this.flat ? null : this.facing }); this.jolt = max(0, (this.jolt || 0) - dt * 4);
  }
}
const ORIGIN = V(), bar = { p: V(), axis: V(), r: 0.02 }, e = new THREE.Euler(0, 0, 0, 'YXZ');
