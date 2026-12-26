// The vehicles as things with weight: how they drive and fly, where you sit in them, and where they are solid. Nothing is drawn
// here, so that the machine that runs a battle, and the tests, need no screen. Forward is +z, the driver's left is +x.
import { Vector3, Quaternion } from 'three';
import { MAT } from './solid.js';
import { clamp, smooth } from './rng.js';

const V = (x = 0, y = 0, z = 0) => new Vector3(x, y, z), { sin, cos, abs, min, max, PI, hypot } = Math, UP = V(0, 1, 0);
const EYE = 0.74;                               // from the cushion to the eyes
const seat = (name, at, door, o = {}) => ({ name, at: V(...at), door: V(...door), role: 'ride', on: 'hull', yaw: 0, ...o }), drive = { role: 'drive' }, mg = (gun, o) => ({ role: 'gun', gun, ...o });
const gun = (weapon, at, o = {}) => ({ weapon, at: V(...at), on: 'hull', yaw: 0, arc: 9, low: -0.35, high: 0.9, muzzle: 1.1, ...o });
/** size: half the width, height and length of what you bump into; probes are laid round its edge. */
export const FLEET = {
  tank: { name: 'M60 tank', hp: 1000, armour: 1, top: 11.5, back: 6, push: 6, turn: 1.05, tracked: true, base: 2.55, track: 1.3, size: [1.75, 0.8, 3.3], boxes: [[0, 0.95, 0, 1.75, 0.62, 3.35], [0, 1.95, -0.45, 1.35, 0.4, 1.7]], radius: 4.6, points: 200,
    turret: { at: V(0, 1.56, -0.3), rate: 1.0, barrel: V(0, 0.34, 1.5), low: -0.14, high: 0.42, muzzle: 4.1, weapon: 'cannon' }, guns: [gun('heavy', [-0.78, 0.98, -0.02], { on: 'turret' })],
    seats: [seat('Commander', [0, 1.36, -0.34], [1.85, 1.2, 0.4], { ...drive, on: 'turret', main: true }), seat('Gunner', [-0.78, 1.38, -0.52], [-1.85, 1.2, 0.4], mg(0, { on: 'turret' })), seat('Rider', [0.65, 2.36, -2.5], [0.7, 1.35, -3.5]), seat('Rider', [-0.65, 2.36, -2.5], [-0.7, 1.35, -3.5])] },
  apc: { name: 'LAV-25', hp: 760, armour: 0.8, top: 14, back: 6, push: 6.5, turn: 0.6, base: 2.25, track: 1.2, size: [1.4, 0.8, 3.2], boxes: [[0, 1.05, 0.1, 1.36, 0.55, 3.3], [0, 1.6, 1.4, 1.1, 0.4, 0.9]], radius: 4.2, points: 150, spawn: true, wheel: { r: 0.54, x: 1.2, z: [2.15, 0.65, -0.85, -2.35], turns: 2 },
    turret: { at: V(0, 2, 0.3), rate: 1.7, barrel: V(0, 0.24, 0.8), low: -0.16, high: 0.75, muzzle: 2, weapon: 'twenty' }, guns: [],
    seats: [seat('Driver', [0.55, 2.42, 1.62], [1.45, 1.5, 1.6], drive), seat('Gunner', [0, 1.0, -0.2], [-1.45, 1.5, 0.6], { role: 'gun', on: 'turret', main: true }), ...[[0.8, -0.7], [-0.8, -0.7], [0.8, -2.3], [-0.8, -2.3]].map(([x, z]) => seat('Passenger', [x, 1.4 + EYE, z], [x * 1.85, 1.55, z], { yaw: x > 0 ? -PI / 2 : PI / 2 }))] },
  humvee: { name: 'Humvee', hp: 400, armour: 0.45, top: 20, back: 7, push: 9, turn: 0.62, base: 1.52, track: 0.95, size: [1.1, 0.7, 2.35], boxes: [[0, 0.95, 0, 1.08, 0.38, 2.4], [0, 1.94, -0.4, 0.95, 0.06, 1.1]], radius: 3.1, points: 90, wheel: { r: 0.47, x: 0.95, z: [1.55, -1.5], turns: 1 }, steer: { at: V(0.52, 1.36, 0.46), tilt: 0.45 },
    guns: [gun('heavy', [0, 2.28, -0.1])],
    seats: [seat('Driver', [0.52, 0.98 + EYE - 0.06, 0.0], [1.15, 1.12, 0.05], drive), seat('Passenger', [-0.52, 0.98 + EYE - 0.06, 0.0], [-1.15, 1.12, 0.05]), seat('Gunner', [0, 2.62, -0.62], [0, 1.45, -2.45], mg(0)), seat('Passenger', [0.52, 0.98 + EYE - 0.06, -1.02], [1.15, 1.12, -1.0]), seat('Passenger', [-0.52, 0.98 + EYE - 0.06, -1.02], [-1.15, 1.12, -1.0])] },
  jeep: { name: 'Jeep', hp: 260, armour: 0.3, top: 23, back: 8, push: 11, turn: 0.72, base: 1.16, track: 0.72, size: [0.82, 0.55, 1.8], boxes: [[0, 0.76, 0, 0.8, 0.28, 1.86]], radius: 2.3, points: 60, wheel: { r: 0.38, x: 0.72, z: [1.2, -1.12], turns: 1 }, steer: { at: V(0.38, 1.2, 0.24), tilt: 0.45 },
    guns: [gun('heavy', [0, 1.76, -0.55])],
    seats: [seat('Driver', [0.38, 0.82 + EYE - 0.04, -0.22], [0.86, 1.0, -0.15], drive), seat('Passenger', [-0.38, 0.82 + EYE - 0.04, -0.22], [-0.86, 1.0, -0.15]), seat('Gunner', [0, 2.12, -1.1], [0, 1.15, -1.95], mg(0))] },
  truck: { name: 'Army truck', hp: 460, armour: 0.4, top: 16, back: 6, push: 6, turn: 0.52, base: 2.4, track: 1, size: [1.2, 0.8, 3.45], boxes: [[0, 1.05, 2.3, 1.1, 0.55, 1.15], [0, 1.0, -1.35, 1.2, 0.2, 2.35], [1.18, 1.5, -1.35, 0.05, 0.5, 2.3], [-1.18, 1.5, -1.35, 0.05, 0.5, 2.3], [0, 1.6, 0.95, 1.2, 0.48, 0.05]], radius: 4, points: 90, wheel: { r: 0.52, x: 1, z: [2.55, -1.7, -2.85], turns: 1 }, steer: { at: V(0.52, 1.84, 1.98), tilt: 0.6 }, guns: [], cargo: true,
    seats: [seat('Driver', [0.52, 1.4 + EYE, 1.5], [1.2, 1.5, 1.55], drive), seat('Passenger', [-0.52, 1.4 + EYE, 1.5], [-1.2, 1.5, 1.55]), ...[[0.86, 0.1], [-0.86, 0.1], [0.86, -1.35], [-0.86, -1.35], [0.86, -2.8], [-0.86, -2.8]].map(([x, z]) => seat('Passenger', [x, 1.53 + EYE, z], [x * 1.5, 1.45, z], { yaw: x > 0 ? -PI / 2 : PI / 2 }))] },
  heli: { name: 'Huey', hp: 480, armour: 0.45, fly: true, top: 27, base: 1.4, track: 1.05, size: [1.05, 1, 2.6], boxes: [[0, 0.66, 0.4, 1.05, 0.12, 1.85], [0, 2.6, -0.4, 1, 0.3, 1.6], [0, 1.6, -1.6, 0.98, 1, 0.25], [0, 2, -4.3, 0.36, 0.42, 2.6], [0, 0.85, 2.4, 0.8, 0.3, 0.5]], radius: 7.6, points: 160, probes: [[1, 0.8, 1.9], [-1, 0.8, 1.9], [0, 1, 2.6], [1, 0.8, -1.2], [-1, 0.8, -1.2], [1, 2.5, 0.8], [-1, 2.5, 0.8], [0.9, 2.5, -1.4], [-0.9, 2.5, -1.4], [0, 3.3, -0.2], [0, 2, -4.2], [0, 2.6, -6.8]], rotor: V(0, 3.38, -0.25), tail: V(0.16, 3.3, -7.3), pods: [V(1.5, 0.92, 0.3), V(-1.5, 0.92, 0.3)], podWeapon: 'rockets',
    guns: [gun('heavy', [1.15, 1.35, -0.2], { yaw: PI / 2, arc: 1.25, low: -0.95, high: 0.4 }), gun('heavy', [-1.15, 1.35, -0.2], { yaw: -PI / 2, arc: 1.25, low: -0.95, high: 0.4 })],
    seats: [seat('Pilot', [-0.5, 1.08 + EYE, 1.28], [-1.2, 1.3, 1.35], drive), seat('Door gunner', [0.6, 1.92, -0.25], [1.25, 1.1, -0.45], mg(0, { yaw: PI / 2 })), seat('Door gunner', [-0.6, 1.92, -0.25], [-1.25, 1.1, -0.45], mg(1, { yaw: -PI / 2 })), seat('Passenger', [0.5, 1.08 + EYE, 1.28], [1.2, 1.3, 1.35]), seat('Passenger', [0.5, 1.08 + EYE, -1.02], [1.25, 1.1, -1.2]), seat('Passenger', [-0.5, 1.08 + EYE, -1.02], [-1.25, 1.1, -1.2])] },
  // floats: pos is on the keel, and the water stands `draught` above it
  boat: { name: 'PBR gunboat', hp: 520, armour: 0.45, sea: true, draught: 0.62, top: 15, back: 5, push: 5.5, turn: 0.8, base: 3.2, track: 1.1, size: [1.7, 0.8, 4.6], boxes: [[0, 0.52, -0.7, 1.6, 0.5, 3.9], [0, 0.72, 3.75, 0.95, 0.5, 0.95], [1.56, 1.2, -0.9, 0.07, 0.3, 3.5], [-1.56, 1.2, -0.9, 0.07, 0.3, 3.5], [0, 1.5, 0.86, 1.05, 0.55, 0.08], [0, 1.18, -3.2, 1.0, 0.26, 0.9]], radius: 5.6, points: 130, steer: { at: V(0.42, 1.78, 0.5), tilt: 0.6 },
    guns: [gun('heavy', [0, 1.86, 2.3], { low: -0.3, high: 0.8, arc: 2.5 }), gun('heavy', [0, 2.16, -3.0], { yaw: PI, low: -0.35, high: 0.9, arc: 2.3 })],
    seats: [seat('Captain', [0.42, 2.34, -0.1], [2.2, 1.1, -0.2], drive), seat('Bow gunner', [0, 2.2, 1.72], [1.9, 1.1, 2.2], mg(0)), seat('Stern gunner', [0, 2.52, -2.42], [-1.9, 1.1, -2.6], mg(1, { yaw: PI })), seat('Passenger', [-0.55, 2.3, -0.1], [-2.2, 1.1, -0.2]), seat('Passenger', [1.12, 1.78, -1.4], [2.1, 1.1, -1.6], { yaw: -PI / 2 }), seat('Passenger', [-1.12, 1.78, -1.4], [-2.1, 1.1, -1.6], { yaw: PI / 2 })] },
};
export const KINDS = Object.keys(FLEET);
/** What a driver or gunner does with the controls. aim is a direction in the world, for whoever has a turret or a gun. */
export const idle = () => ({ go: 0, turn: 0, brake: 0, lift: 0, pitch: 0, roll: 0, yaw: 0, fire: false });
export const turned = (a) => Math.atan2(sin(a), cos(a));
const a = V(), b = V(), c = V(), n = V(), qa = new Quaternion(), qb = new Quaternion();

export class Vehicle {
  constructor(id, kind, team, pos, yaw) {
    Object.assign(this, { id, kind, team, spec: FLEET[kind], home: { pos: pos.clone(), yaw }, pos: pos.clone(), yaw, tilt: new Quaternion(), quat: new Quaternion().setFromAxisAngle(UP, yaw), vel: V(), spin: 0, wheel: 0, roll: 0, turret: 0, barrel: 0, hp: FLEET[kind].hp, dead: 0, idle: 0, radius: FLEET[kind].radius, mat: MAT.metal, ground: true, hit: 0, paint: 0, last: { pos: pos.clone(), quat: new Quaternion().setFromAxisAngle(UP, yaw) } });
    this.seats = this.spec.seats.map(() => null); this.aims = this.spec.guns.map((g) => ({ yaw: g.yaw, pitch: 0 })); this.cool = this.spec.guns.map(() => 0); this.heat = this.spec.guns.map(() => 0); this.next = 0; this.podHeat = 0; this.pod = 0; this.inv = this.quat.clone().invert(); this.probes = this.spec.probes || edge(this.spec);
  }
  get driver() { return this.seats[0]; }
  get empty() { return this.seats.every((s) => s === null); }
  get speed() { return this.vel.x * sin(this.yaw) + this.vel.z * cos(this.yaw); }
  get alive() { return this.hp > 0; }
  /** How far a point in the world is from the hull. The world asks this of everything that moves. */
  dist(x, y, z) { a.set(x, y, z).sub(this.pos).applyQuaternion(this.inv); let best = 99; for (const [px, py, pz, hx, hy, hz] of this.spec.boxes) { const dx = abs(a.x - px) - hx, dy = abs(a.y - py) - hy, dz = abs(a.z - pz) - hz, d = hypot(max(dx, 0), max(dy, 0), max(dz, 0)) + min(0, max(dx, dy, dz)); if (d < best) best = d; } return best; }
  toWorld(p, out) { return out.copy(p).applyQuaternion(this.quat).add(this.pos); }
  toLocal(p, out) { return out.copy(p).sub(this.pos).applyQuaternion(this.inv); }
  /** From the turret's own frame to the hull's. */
  fromTurret(p, out) { return out.copy(p).applyAxisAngle(UP, this.turret).add(this.spec.turret.at); }
  /** Where the eyes of whoever sits in seat i are. */
  eye(i, out) { const s = this.spec.seats[i]; if (s.on === 'turret') this.fromTurret(s.at, out); else out.copy(s.at); return out.applyQuaternion(this.quat).add(this.pos); }
  door(i, out) { return this.toWorld(this.spec.seats[i].door, out); }
  pivot(i, out) { const g = this.spec.guns[i]; if (g.on === 'turret') this.fromTurret(g.at, out); else out.copy(g.at); return out.applyQuaternion(this.quat).add(this.pos); }
  /** The gun that seat i works: 'main' is the turret. Null for driver without one and for passengers. */
  gunOf(i) { const s = this.spec.seats[i]; return s?.main ? 'main' : s?.role === 'gun' ? s.gun : this.spec.fly && i === 0 ? 'pods' : null; }
  /** Direction and mouth of a gun, in the world. */
  aim(g, dir, mouth) {
    if (g === 'main') { const T = this.spec.turret; dir.set(sin(this.turret) * cos(this.barrel), sin(this.barrel), cos(this.turret) * cos(this.barrel)); this.fromTurret(T.barrel, mouth).addScaledVector(dir, T.muzzle); }
    else if (g === 'pods') { dir.set(0, -0.045, 1).normalize(); mouth.copy(this.spec.pods[this.pod % 2]); }
    else { const w = this.aims[g], G = this.spec.guns[g], y = w.yaw + (G.on === 'turret' ? this.turret : 0); dir.set(sin(y) * cos(w.pitch), sin(w.pitch), cos(y) * cos(w.pitch)); if (G.on === 'turret') this.fromTurret(G.at, mouth); else mouth.copy(G.at); mouth.addScaledVector(dir, G.muzzle); }
    dir.applyQuaternion(this.quat); return mouth.applyQuaternion(this.quat).add(this.pos);
  }
  /** Turns a gun towards a direction in the world, as fast as it goes. */
  point(g, dir, dt) {
    b.copy(dir).applyQuaternion(this.inv); const yaw = Math.atan2(b.x, b.z), pitch = Math.asin(clamp(b.y, -1, 1));
    if (g === 'main') { const T = this.spec.turret, k = T.rate * dt; this.turret = turned(this.turret + clamp(turned(yaw - this.turret), -k, k)); this.barrel = clamp(this.barrel + clamp(clamp(pitch, T.low, T.high) - this.barrel, -k * 0.7, k * 0.7), T.low, T.high); }
    else if (typeof g === 'number') { const G = this.spec.guns[g], w = this.aims[g], k = min(1, dt * 14), want = yaw - (G.on === 'turret' ? this.turret : 0); w.yaw = turned(w.yaw + turned(want - w.yaw) * k); if (G.arc < 4) w.yaw = turned(G.yaw + clamp(turned(w.yaw - G.yaw), -G.arc, G.arc)); w.pitch = clamp(w.pitch + (pitch - w.pitch) * k, G.low, G.high); }
  }
  /** Moves a point along with the hull, by as much as it moved in the last frame. Whoever stands on it asks this. */
  carry(p) { return p.sub(this.last.pos).applyQuaternion(qa.copy(this.last.quat).invert()).applyQuaternion(this.quat).add(this.pos); }
  /** How much it turned about the upright in the last frame. */
  get swing() { return turned(this.yaw - (this.last.yaw ?? this.yaw)); }
  remember() { this.last.pos.copy(this.pos); this.last.quat.copy(this.quat); this.last.yaw = this.yaw; }
  reset() { this.pos.copy(this.home.pos); this.yaw = this.home.yaw; this.vel.set(0, 0, 0); this.tilt.identity(); this.hp = this.spec.hp; this.dead = this.idle = this.turret = this.barrel = this.spin = this.hit = 0; this.seats.fill(null); this.aims.forEach((w, i) => { w.yaw = this.spec.guns[i].yaw; w.pitch = 0; }); this.heat.fill(0); this.podHeat = 0; this.lean = null; this.settle(); this.remember(); }
  settle() { this.quat.setFromAxisAngle(UP, this.yaw).premultiply(this.tilt); const L = this.lean; if (L) this.quat.multiply(qa.setFromAxisAngle(X, L.p).multiply(qb.setFromAxisAngle(Z, -L.r))); this.inv.copy(this.quat).invert(); }

  /** One step of driving or flying. c: see idle(). Returns how hard it ran into something, in metres a second. */
  step(dt, ctl, world) {
    const S = this.spec; world.ignore = this; const bump = S.fly ? this.#fly(dt, ctl, world) : S.sea ? this.#sail(dt, ctl, world) : this.#drive(dt, ctl, world); world.ignore = null; this.settle(); return bump;
  }
  #floor(world, x, y, z) { return y + 1.4 - (world.ray(a.set(x, y + 1.4, z), DOWN, 7, this) ? world.far : 7); }
  /** The four corners that carry it. Writes the slope to n and returns the height under the middle. */
  #stand(world) {
    const { base, track } = this.spec, s = sin(this.yaw), k = cos(this.yaw), h = []; for (const [i, j] of [[1, 1], [-1, 1], [1, -1], [-1, -1]]) h.push(this.#floor(world, this.pos.x + i * track * k + j * base * s, this.pos.y, this.pos.z - i * track * s + j * base * k)); this.feet = h;
    const front = (h[0] + h[1]) / 2, back = (h[2] + h[3]) / 2, left = (h[0] + h[2]) / 2, right = (h[1] + h[3]) / 2; b.set(base * 2 * s, front - back, base * 2 * k); c.set(track * 2 * k, left - right, -track * 2 * s); n.crossVectors(b, c).normalize(); return max((front + back) / 2, max(front, back) - 1.1);
  }
  #drive(dt, ctl, world) {
    const S = this.spec, floor = this.#stand(world), y = this.yaw, fx = sin(y), fz = cos(y); let fwd = this.vel.x * fx + this.vel.z * fz, side = this.vel.x * fz - this.vel.z * fx;
    this.vel.y -= 14 * dt; this.pos.y += this.vel.y * dt; this.ground = this.pos.y < floor + 0.22; if (this.pos.y < floor) { this.pos.y += (floor - this.pos.y) * min(1, dt * 16); if (this.vel.y < 0) this.vel.y *= max(0, 1 - dt * 20); if (this.vel.y < 0 && floor - this.pos.y > 0.12) this.vel.y = 0; }
    const deep = world.terrain.water - this.pos.y, wade = smooth(0.4, 1.7, deep), go = this.hp > 0 ? clamp(ctl.go, -1, 1) : 0, slope = n.x * fx + n.z * fz;
    if (this.ground) {
      const road = world.terrain.roadAt(this.pos.x, this.pos.z) < 0.5 ? 1 : S.tracked ? 0.86 : 0.7, top = (go < 0 ? S.back : S.top) * road * (1 - wade * 0.75), want = go * top; if (go && Math.sign(want) === Math.sign(fwd || want) && abs(fwd) < abs(want)) fwd += clamp(want - fwd, -S.push * dt, S.push * dt); else fwd -= clamp(fwd - want, -1, 1) * min(abs(fwd - want), (go ? S.push * 2 : 3.4) * dt);
      if (ctl.brake) fwd -= Math.sign(fwd) * min(abs(fwd), 13 * ctl.brake * dt); fwd += slope * 5 * dt; if (!go && !ctl.brake && abs(fwd) < 0.5) fwd *= max(0, 1 - dt * 12); side *= Math.exp(-(S.tracked ? 9 : 4.6) * dt);
      this.wheel += clamp(clamp(ctl.turn, -1, 1) - this.wheel, -dt * 4.5, dt * 4.5); const roll = S.tracked ? 1 - min(0.45, abs(fwd) / S.top * 0.45) : clamp(fwd / 5, -1, 1) * (1 - 0.55 * smooth(6, S.top, abs(fwd))); this.yaw = turned(this.yaw + this.wheel * S.turn * roll * (S.tracked ? 1 : 1.9) * dt * (S.tracked && go < 0 ? -1 : 1));
    } else side *= Math.exp(-0.3 * dt);
    this.vel.x = fx * fwd + fz * side; this.vel.z = fz * fwd - fx * side; this.roll += fwd * dt; this.pos.x += this.vel.x * dt; this.pos.z += this.vel.z * dt; this.drown = deep > 1.9;
    qb.setFromUnitVectors(UP, this.ground ? n : UP); this.tilt.slerp(qb, min(1, dt * (this.ground ? 9 : 1))); return this.#bump(world);
  }
  /** The stick says how fast to go and which way, not how hard to push: let go of everything and it stands still in the air. Near the ground it sinks slowly, and it climbs over what is in its way. */
  #fly(dt, ctl, world) {
    const S = this.spec, on = this.seats[0] !== null && this.hp > 0 || ctl.auto, floor = this.#stand(world), high = this.pos.y - floor; this.spin = clamp(this.spin + (on ? dt / 1.3 : -dt / 5), 0, 1); const power = smooth(0.5, 1, this.spin), air = this.ground ? 0 : 1; this.high = high;
    const T = world.terrain, fx = sin(this.yaw), fz = cos(this.yaw), roofed = this.pos.y - T.heightAt(this.pos.x, this.pos.z) > 62; let lift = on ? clamp(ctl.lift, -1, 1) : -0.6, rise = lift > 0 ? roofed ? 0 : lift * 7.5 : max(lift * 7, -1.3 - max(0, high) * 0.75);
    if (on && air && lift > -0.3) { let top = -99; for (const k of [0.5, 1.2]) top = max(top, T.heightAt(this.pos.x + this.vel.x * k, this.pos.z + this.vel.z * k)); const short = max(top, T.water) + 3.2 - this.pos.y; if (short > 0) rise = max(rise, min(7, short * 2.4)); }
    let vy = this.vel.y; vy += clamp(rise - vy, -11 * dt, 11 * dt) * (on ? power : 1); if (on && power < 1 && this.ground) vy = min(0, vy); if (!on && !this.ground) vy = max(vy, -6.5); this.vel.y = vy;
    const fwd = this.vel.x * fx + this.vel.z * fz, side = this.vel.x * fz - this.vel.z * fx, go = on ? clamp(ctl.pitch, -1, 1) * air : 0, slip = on ? clamp(ctl.roll, -1, 1) * air : 0, reach = (want, have, most) => clamp((want - have) * 1.5, -most, most) * power * dt, df = reach(go * (go < 0 ? 9 : S.top), fwd, 10), ds = reach(slip * 11, side, 9); if (on && air) { this.vel.x += fx * df + fz * ds; this.vel.z += fz * df - fx * ds; }
    this.lean ??= { p: 0, r: 0, y: 0 }; const L = this.lean, k = min(1, dt * 3); L.p += (clamp(go * 0.16 + df / dt * 0.016, -0.28, 0.32) * air - L.p) * k; L.r += (clamp(slip * 0.16 + ds / dt * 0.018, -0.34, 0.34) * air - L.r) * k; L.y += (clamp(ctl.yaw + ctl.roll * 0.45 * smooth(4, 14, fwd), -1.2, 1.2) * air - L.y) * min(1, dt * 5); this.yaw = turned(this.yaw + L.y * 1.25 * dt * power);
    const f = Math.exp(-(this.ground ? 3 : on ? 0.05 : 0.3) * dt); this.vel.x *= f; this.vel.z *= f;
    const far = hypot(this.pos.x, this.pos.z), edge = world.limit - 14; if (far > edge) { const q = (far - edge) * 1.6 * dt; this.vel.x -= this.pos.x / far * q * 4; this.vel.z -= this.pos.z / far * q * 4; }
    this.pos.addScaledVector(this.vel, dt); this.ground = false; let bang = 0; if (this.pos.y <= floor + 0.03) { this.ground = true; if (this.vel.y < -3) bang = -this.vel.y; this.pos.y = max(this.pos.y, floor); if (this.vel.y < 0) this.vel.y = 0; }
    qb.setFromUnitVectors(UP, this.ground ? n : UP); this.tilt.slerp(qb, min(1, dt * 5)); this.drown = T.water - this.pos.y > 0.9; return max(this.#bump(world), bang);
  }
  /** On the water: slow to turn, slow to stop, and never stuck for good, since the engine pulls it off any beach. */
  #sail(dt, ctl, world) {
    const S = this.spec, T = world.terrain, y = this.yaw, fx = sin(y), fz = cos(y), go = this.hp > 0 ? clamp(ctl.go, -1, 1) : 0; let fwd = this.vel.x * fx + this.vel.z * fz, side = this.vel.x * fz - this.vel.z * fx; this.t = (this.t ?? this.id * 1.7) + dt;
    // the bed under bow, middle and stern
    const deep = [3.6, 0, -3.6].map((l) => T.heightAt(this.pos.x + fx * l, this.pos.z + fz * l)), float = T.water - S.draught + (sin(this.t * 1.1) + sin(this.t * 1.73 + 1)) * 0.035, bed = max(...deep), rest = max(float, (deep[0] + deep[1] + deep[2]) / 3, bed - 0.7), dry = clamp((bed - float) / 0.6, 0, 1); this.ground = true; this.drown = false; this.dry = dry;
    this.vel.y += clamp((rest - this.pos.y) * 26 - this.vel.y * 7, -14, 30) * dt; this.pos.y += this.vel.y * dt; if (this.pos.y < rest - 0.3) { this.pos.y = rest - 0.3; this.vel.y = max(0, this.vel.y); }
    const top = (go < 0 ? S.back : S.top) * (1 - dry * 0.86), want = go * top; if (go && Math.sign(want) === Math.sign(fwd || want) && abs(fwd) < abs(want)) fwd += clamp(want - fwd, -S.push * dt, S.push * dt); else fwd -= clamp(fwd - want, -1, 1) * min(abs(fwd - want), (go ? S.push * 1.5 : 1.7 + dry * 14) * dt); if (ctl.brake) fwd -= Math.sign(fwd) * min(abs(fwd), 6 * ctl.brake * dt); side *= Math.exp(-(1.5 + dry * 6) * dt);
    this.wheel += clamp(clamp(ctl.turn, -1, 1) - this.wheel, -dt * 3.4, dt * 3.4); const bite = clamp(fwd / 5, -1, 1) * (1 - 0.35 * smooth(8, S.top, abs(fwd))) + go * 0.32 * (1 - clamp(abs(fwd) / 5, 0, 1)); this.yaw = turned(this.yaw + this.wheel * S.turn * bite * (1 - dry * 0.5) * dt);
    // no boat climbs a hill; a beach pushes it back out
    if (fwd > 0 && deep[0] > float + 0.45) fwd *= max(0, 1 - dt * 12); if (fwd < 0 && deep[2] > float + 0.45) fwd *= max(0, 1 - dt * 12);
    if (dry > 0.05) { a.set(T.heightAt(this.pos.x + 2, this.pos.z) - T.heightAt(this.pos.x - 2, this.pos.z), 0, T.heightAt(this.pos.x, this.pos.z + 2) - T.heightAt(this.pos.x, this.pos.z - 2)); if (a.lengthSq() > 1e-4) { a.setLength(dry * 5 * dt); fwd -= a.x * fx + a.z * fz; side -= a.x * fz - a.z * fx; } }
    const far = hypot(this.pos.x, this.pos.z), edge = world.limit - 8; this.vel.x = fx * fwd + fz * side; this.vel.z = fz * fwd - fx * side; if (far > edge) { const q = (far - edge) * 5 * dt; this.vel.x -= this.pos.x / far * q; this.vel.z -= this.pos.z / far * q; }
    this.roll += fwd * dt; this.pos.x += this.vel.x * dt; this.pos.z += this.vel.z * dt; const plane = clamp(fwd / S.top, 0, 1); qb.setFromAxisAngle(a.set(fz, 0, -fx), -0.075 * plane + sin(this.t * 0.9) * 0.012 + clamp((deep[2] - deep[0]) * 0.12, -0.2, 0.2) * dry).multiply(qa.setFromAxisAngle(a.set(fx, 0, fz), this.wheel * plane * 0.13 + sin(this.t * 1.31) * 0.02)); this.tilt.slerp(qb, min(1, dt * 3)); return this.#bump(world);
  }
  /** Pushes the hull out of whatever stands in its way. */
  #bump(world) {
    this.settle(); let hard = 0; const v = this.vel; this.struck = null; for (const p of this.probes) { b.set(p[0], p[1], p[2]).applyQuaternion(this.quat).add(this.pos); const d = world.dist(b.x, b.y, b.z) - PROBE; if (d >= 0) continue; const what = world.hit; if (what === world.earth && !this.spec.fly) { if (this.spec.sea || b.y > world.terrain.heightAt(b.x, b.z)) continue; } world.normal(b, n); if (!this.spec.fly) { if (n.y > 0.75) continue; n.y = 0; if (n.lengthSq() < 0.04) continue; n.normalize(); } this.pos.addScaledVector(n, min(0.35, -d) * 0.8); const into = v.x * n.x + v.y * n.y + v.z * n.z; if (into < 0) { if (-into > hard) { hard = -into; this.struck = what; } v.addScaledVector(n, -into * 1.05); if (what.vel) what.vel.addScaledVector(n, into * 0.5); } } return hard;
  }
}
const DOWN = V(0, -1, 0), X = V(1, 0, 0), Z = V(0, 0, 1), PROBE = 0.42;
/** Points along the edge of the hull, low enough to feel a log and high enough to pass over a kerb. */
function edge({ size: [w, , l] }) { const out = [], x = w - PROBE + 0.06, z = l - PROBE + 0.06, k = Math.ceil(l * 2 / 1.5); for (let i = 0; i <= k; i++) for (const s of [1, -1]) out.push([s * x, 1.0, -z + 2 * z * i / k]); out.push([0, 1.0, z], [0, 1.0, -z]); return out; }
