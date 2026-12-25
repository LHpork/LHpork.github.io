// How the computer drives and flies. It works the same controls as a player does (see idle() in fleet.js), so it can do nothing a player could not.
import { clamp } from './rng.js';
import { turned, idle } from './fleet.js';

const dir = {}, { sin, cos, abs, min, max, hypot, atan2 } = Math;
export class Driver {
  constructor(v) { this.v = v; this.ctl = idle(); this.stuck = 0; this.back = 0; this.side = 1; this.push = 0; this.lost = 0; }
  /** Towards the goal of a field of arrows (see nav.js). near: stop this close to it. others: vehicles to keep away from. Returns how far it still is. */
  drive(dt, nav, field, near = 12, others = [], pace = 1) {
    const { v, ctl } = this, grid = nav.wheel, S = v.spec, far = grid.way(field, v.pos.x, v.pos.z, dir, 7), speed = v.speed; ctl.brake = 0; if (far < near || far === Infinity) { ctl.go = 0; ctl.turn = 0; ctl.brake = 1; this.stuck = this.back = 0; return far; }
    // keep away from the others: whoever is in front is given way to on the right
    let dx = dir.x, dz = dir.z, slow = 1; const fx = sin(v.yaw), fz = cos(v.yaw); for (const o of others) { if (o === v || o.dead) continue; const px = o.pos.x - v.pos.x, pz = o.pos.z - v.pos.z, d = hypot(px, pz), room = S.size[2] + o.spec.size[2] + 3 + max(0, speed) * 0.6; if (d > room || d < 0.1) continue; const ahead = (px * fx + pz * fz) / d; if (ahead < 0.35) continue; const k = (1 - d / room) * 1.5; dx += (-px / d - fz) * k; dz += (-pz / d + fx) * k; if (ahead > 0.75 && o.spec.fly !== true) slow = min(slow, max(0.12, (d - S.size[2] - o.spec.size[2]) / room * 1.6)); }
    let e = turned(atan2(dx, dz) - v.yaw);
    // feelers: is there room at the two front corners and straight on?
    const look = S.size[2] + 1.4 + max(0, speed) * 0.55, open = (a, l) => grid.open(v.pos.x + sin(v.yaw + a) * l, v.pos.z + cos(v.yaw + a) * l), left = !open(0.42, look), right = !open(-0.42, look), front = !open(0, look * 1.15); if (left !== right) e += (left ? -1 : 1) * 0.35;
    const bend = abs(e); let top = S.tracked ? (bend > 0.75 ? 0 : 1 - bend * 0.9) : bend > 1.3 ? 0.3 : 1 - bend * 0.62; if (front) top = min(top, max(0.22, 5.5 / S.top)); top *= slow * pace; ctl.turn = clamp(e * (S.tracked ? 2.6 : 2.1), -1, 1); const want = top * S.top; ctl.go = speed > want + 1.5 ? 0 : max(top, 0.2 * (top > 0)); if (speed > want + 2.5) ctl.brake = min(1, (speed - want) / 6);
    if (S.tracked && top < 0.05) ctl.go = 0;
    // stuck? Back out with the nose swinging the right way, and then give the way forward a real try
    if (this.back > 0) { this.back -= dt; ctl.go = -0.8; ctl.brake = 0; ctl.turn = S.tracked ? -this.side : -this.side; if (this.back <= 0) this.push = 1.2; }
    else if (this.push > 0) this.push -= dt; else if (abs(speed) < 0.7 && !(S.tracked && ctl.go === 0) && slow > 0.3) { if ((this.stuck += dt) > 0.9) { this.stuck = 0; this.back = 1.1 + Math.random() * 1.1; this.side = this.again > 0 ? -this.side : Math.sign(e) || 1; this.again = 7; this.lost++; } } else this.stuck = max(0, this.stuck - dt * 2); this.again = (this.again || 0) - dt; if (this.again <= 0) this.lost = 0; return far;
  }
  /** Flies to a place and stays about `high` metres over the ground. face: a direction to look in once there. */
  fly(dt, terrain, goal, high, { near = 14, face = null, land = false } = {}) {
    const { v, ctl } = this, dx = goal.x - v.pos.x, dz = goal.z - v.pos.z, d = hypot(dx, dz), ground = terrain.heightAt(v.pos.x, v.pos.z), fx = sin(v.yaw), fz = cos(v.yaw); let top = ground; for (const k of [12, 26, 44]) top = max(top, terrain.heightAt(v.pos.x + v.vel.x / (hypot(v.vel.x, v.vel.z) || 1) * k, v.pos.z + v.vel.z / (hypot(v.vel.x, v.vel.z) || 1) * k));
    const want = land && d < 5 ? -9 : max(top, terrain.water) + (land && d < 18 ? 8 : high), up = want - v.pos.y; ctl.lift = clamp(up * 0.22 - v.vel.y * 0.12, land && d < 5 ? -0.42 : -0.8, 1);
    const e = turned((d > near ? atan2(dx, dz) : face ?? v.yaw) - v.yaw); ctl.yaw = clamp(e * 1.7, -1, 1); const vx = d > 1 ? dx / d * min(v.spec.top, max(0, d - near * 0.4) * 0.45) : 0, vz = d > 1 ? dz / d * min(v.spec.top, max(0, d - near * 0.4) * 0.45) : 0, ax = clamp((vx - v.vel.x) * 0.28, -1, 1), az = clamp((vz - v.vel.z) * 0.28, -1, 1); if (up > 9 && !land) { ctl.pitch = ctl.roll = 0; if (v.ground) return d; } ctl.pitch = clamp(ax * fx + az * fz, -1, 1); ctl.roll = clamp(ax * fz - az * fx, -1, 1); return d;
  }
}
