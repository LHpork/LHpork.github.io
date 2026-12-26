// The soldiers the computer plays. Only the host thinks for them; everybody else just sees where they are. They are there to
// practise on: they see less far than you, need a good moment to aim, and miss a lot. They walk the arrows of nav.js, drive with driver.js, and go for whatever the mode is about.
import { Vector3 } from 'three';
import { spec } from './arsenal.js';
import { idle, turned } from './fleet.js';
import { Driver } from './driver.js';
import { vec } from './battle.js';
import { clamp } from './rng.js';

const V = (x = 0, y = 0, z = 0) => new Vector3(x, y, z), { sin, cos, abs, min, max, hypot, atan2, asin, random, PI } = Math, dir = {}, d = V(), e = V(), m = V(), t = V(), gauss = () => (random() + random() + random() - 1.5) * 0.82;
const BEST = { assault: 24, sniper: 75, shotgun: 7, machine: 32, launcher: 28, pistol: 14 }, RUN = 3.4, TALL = 0.74;

export class Army {
  constructor(battle) { this.battle = battle; this.jobs = []; }
  /** A field of arrows towards a place, or null while it is still being worked out: that is spread over a few frames, so that nothing stutters. */
  field(grid, x, z) { const f = grid.begin(x, z); if (f.ready) return f; if (!this.jobs.some((j) => j.f === f)) this.jobs.push({ grid, f }); return null; }
  tick(dt) {
    const B = this.battle; if (!B.host || B.over) return; if (this.jobs.length && this.jobs[0].grid.work(this.jobs[0].f, 900)) this.jobs.shift(); const all = [...B.soldiers.values()]; if (this.turn = !this.turn) all.reverse(); /* or the Reds would always shoot first */ for (const s of all) if (!s.human) { s.bot ??= new Brain(this, s); if (s.alive) s.bot.tick(dt); }
  }
  /** A bolt or a shell, with the aim it really had. */
  fire(s, w, from, aim, skip = null) {
    const target = spec(w).seek && s.bot?.prey?.spec ? s.bot.prey.id : null; this.battle.fire(s.id, w, from, aim, { skip, target });
  }
}

class Brain {
  constructor(army, s) { Object.assign(this, { army, s, skill: 0.05 + random() * 0.4, look: random() * 0.4, prey: null, seen: 0, lost: 0, goal: null, plan: 0, ride: null, burst: 0, rest: 0, next: 0, cell: 0, strafe: 0, sway: random() * 9, err: [0, 0], vy: 0, side: random() < 0.5 ? 1 : -1, mood: random(), nade: 20 + random() * 25, wait: 0, stuck: 0 }); this.cell = spec(s.weapon).cell; }
  get B() { return this.army.battle; }
  /** Where to begin, and with what in mind. */
  start() { this.prey = null; this.goal = null; this.ride = null; this.plan = 0; this.driver = null; this.vy = 0; const l = this.B.places(this.s.team); if (!this.B.mode.sea) this.pickRide(); this.cell = spec(this.s.loadout.primary).cell; return this.ride ? 'base' : l[random() < 0.45 ? 0 : Math.floor(random() * l.length)].id; }
  felt(from) { if (from && !this.prey && from.team !== this.s.team && random() < 0.7) { this.prey = from; this.seen = 0; this.lost = 0; } }
  /** Is there a vehicle at home that needs us? */
  pickRide() {
    const { B, s } = this, eager = B.mode.eager ? 0.9 : 0.5; if (random() > eager) return; let best = null, high = 0; const humans = B.count(s.team, true) > 0; for (const v of B.vehicles) {
      if (!v.alive || v.id < B.vehicles.length / 2 !== (s.team === 0)) continue; if (hypot(v.pos.x - v.home.pos.x, v.pos.z - v.home.pos.z) > 8) continue; if (humans && v.driver === null && v.idle < (v.spec.fly || v.kind === 'tank' ? 22 : 8)) continue; const crew = v.seats.filter((q) => q !== null).length + [...B.soldiers.values()].filter((q) => q.bot?.ride?.v === v && q !== s && !q.seat).length, seats = v.kind === 'truck' ? 5 : v.kind === 'tank' ? 2 : v.kind === 'heli' ? 3 : v.kind === 'jeep' || v.spec.sea ? 3 : 4; if (crew >= seats) continue; const w = ({ tank: 3, heli: 2.4, apc: 2, humvee: 1.6, jeep: 1.3, truck: 1, boat: 3 }[v.kind] + (crew ? 1.4 : 0)) * (0.4 + random()) / (v.spec.sea ? 1 + v.pos.distanceTo(s.pos) / 20 : 1); if (w > high) { high = w; best = v; } }
    if (best) this.ride = { v: best, t: 26 };
  }
  tick(dt) {
    const { B, s } = this; this.sway += dt; this.next -= dt; this.rest -= dt; this.nade -= dt; if ((this.look -= dt) < 0) { this.look = 0.22 + random() * 0.2; this.see(); } if (this.prey) { this.seen += dt; if (this.lost && (this.lost += dt) > 2.2) this.prey = null; }
    if ((this.plan -= dt) < 0) { this.plan = 5 + random() * 6; this.choose(); } if (s.seat) this.aboard(dt); else this.afoot(dt);
  }

  // ---- eyes --------------------------------------------------------------------------------------------------------
  see() {
    const { B, s } = this, from = this.eye ??= V(); from.copy(s.pos); let best = null, near = 1e9; const W = this.arms(), most = s.seat ? 90 : W.kind === 'sniper' ? 95 : 52, night = B.night ? 0.75 : 1, soldierly = W.kind !== 'launcher' || !W.seek;
    const list = []; if (soldierly) for (const q of B.foes(s.team)) { if (q.guard > 0 || q.seat && q.seat.v.kind === 'tank') continue; const far = q.pos.distanceTo(from); if (far > most * night * (B.time - (q.fired || -9) < 1.5 ? 1.25 : 1)) continue; d.copy(q.pos).sub(from); const off = abs(turned(atan2(d.x, d.z) - s.yaw)); if (off > 1.75 && far > 9 && q !== this.prey) continue; list.push([far * (1 + off * 0.3) * (q === this.prey ? 0.7 : 1) * (q.seat ? 1.3 : 1), q]); }
    if (W.armour > 0.3 || s.seat) for (const v of B.vehicles) { if (!v.alive || v.empty || v.team === s.team) continue; const far = v.pos.distanceTo(from); if (far > most * 1.3) continue; list.push([far * (W.armour > 1 ? 0.45 : 0.9) * (v === this.prey ? 0.7 : 1), v]); }
    list.sort((p, q) => p[0] - q[0]); for (const [w, q] of list.slice(0, 3)) { this.middle(q, t); if (w < near && !this.smoky(from, t) && B.world.clear(from, t, s.seat?.v && !q.spec ? s.seat.v : q.spec ? q : null)) { best = q; near = w; break; } }
    if (best) { if (best !== this.prey) { this.seen = B.mode.flags && hypot(s.pos.x - B.flags[s.team].home.x, s.pos.z - B.flags[s.team].home.z) < 50 ? -0.5 : 0; this.err = [gauss() * 0.22, gauss() * 0.13]; } this.prey = best; this.lost = 0; } else if (this.prey) { if (!this.prey.alive) this.prey = null; else if (!this.lost) this.lost = 0.01; }
  }
  middle(q, out) { out.copy(q.pos); out.y += q.spec ? (q.spec.fly ? 1.6 : 1.2) : -0.22; return out; }
  smoky(p, q) { for (const c of this.B.clouds) { d.copy(q).sub(p); const l = d.length(); d.divideScalar(l); const k = clamp(m.copy(c.pos).sub(p).dot(d), 0, l); if (m.copy(p).addScaledVector(d, k).distanceTo(c.pos) < c.r) return true; } return false; }
  arms() { const g = this.s.seat ? this.s.seat.v.gunOf(this.s.seat.i) : null; if (g === null) return spec(this.s.weapon); const S = this.s.seat.v.spec; return spec(g === 'main' ? S.turret.weapon : g === 'pods' ? S.podWeapon : S.guns[g].weapon); }

  // ---- what to do -----------------------------------------------------------------------------------------------------
  choose() {
    const { B, s } = this, M = B.mode, at = (p, name) => { this.goal = { x: p.x, z: p.z, r: /zone|hill/.test(name) ? p.r : 0, name }; }; if (B.mode.flags) {
      const mine = B.flags[s.team], other = B.flags[1 - s.team]; if (other.holder === s.id) { at(mine.home, 'home'); this.plan = 1; return; } if (mine.holder >= 0 && this.mood < 0.45) { at(snap(mine.pos), 'chase'); this.plan = 2.5; return; } if (mine.loose && this.mood < 0.5) { at(mine.pos, 'return'); return; } if (this.mood < 0.2) { const w = random() * 6.283; at({ x: mine.home.x + sin(w) * 14, z: mine.home.z + cos(w) * 14 }, 'guard'); return; } // in waves: whoever comes alone is stopped by a whole base
      const wave = (B.time + s.team * 28) % 75 < 42, far = hypot(other.pos.x - s.pos.x, other.pos.z - s.pos.z); if (other.holder >= 0) at(snap(other.pos), 'escort'); else if (!wave && far > 95 && hypot(s.pos.x - mine.home.x, s.pos.z - mine.home.z) > 30) { at(B.zones[2], 'gather'); this.plan = 3; } else at(other.pos, 'steal'); return;
    }
    if (M.hill) { at(B.zones[B.hill], 'hill'); return; }
    if (M.sea && !s.seat) { if (!this.ride && hypot(s.pos.x - B.field.bases[s.team].x, s.pos.z - B.field.bases[s.team].z) < 60) this.pickRide(); at(B.zones[2], 'zone'); return; }          // no swimming out to the buoys
    if (M.zones) { let best = null, low = 1e9; for (const z of B.zones) { if (M.sea && z === B.zones[2] && s.seat.v.spec.sea) continue; const far = hypot(z.x - s.pos.x, z.z - s.pos.z), hot = z.n?.[1 - s.team] || 0; let w = far * 0.8 + (z.owner === s.team ? hot ? 25 : 150 : 0) + random() * 70; if (B.strike && B.strike.zone === z.i) w += 300; if (w < low) { low = w; best = z; } } at(best, 'zone'); return; }
    // otherwise: where the others are
    const foes = [...B.foes(s.team)]; const q = foes[Math.floor(random() * foes.length)]; let best = B.zones[2], low = 1e9; for (const z of B.zones) { const w = q ? hypot(z.x - q.pos.x, z.z - q.pos.z) + random() * 60 : random(); if (w < low) { low = w; best = z; } } at(best, 'hunt');
  }

  // ---- on foot -----------------------------------------------------------------------------------------------------------
  afoot(dt) {
    const { B, s } = this, grid = B.field.nav.foot; let gx = this.goal?.x ?? s.pos.x, gz = this.goal?.z ?? s.pos.z, near = /steal|home|return/.test(this.goal?.name) || this.outside(s.pos) ? -1 : 5;   // a flag has to be touched, and a zone is only taken from inside
    if (this.ride) { const { v } = this.ride, i = v.seats.findIndex((q, k) => q === null && (k === 0 || v.driver !== null || true)); if ((this.ride.t -= dt) < 0 || !v.alive || i < 0 || !v.empty && v.team !== s.team || hypot(v.pos.x - v.home.pos.x, v.pos.z - v.home.pos.z) > 14) this.ride = null; else { gx = v.pos.x; gz = v.pos.z; near = 0; if (hypot(gx - s.pos.x, gz - s.pos.z) < v.spec.size[2] + (v.spec.sea ? 5 : 1.6)) { if (B.enter(s.id, v.id, i)) { this.ride = null; this.wait = 5; this.driver = null; return; } this.ride = null; } } }
    const f = this.army.field(grid, gx, gz); let far = Infinity; if (f) far = grid.way(f, s.pos.x, s.pos.z, dir, 5, B.mode.sea ? 40 : 6); else { dir.x = sin(s.yaw); dir.z = cos(s.yaw); }
    const W = spec(s.weapon), P = this.prey, range = P ? P.pos.distanceTo(s.pos) : 99, fighting = P && !this.lost && range < 90, best = BEST[W.kind]; let vx = dir.x, vz = dir.z, pace = RUN; if (far < near + 2) { pace = 0; if (this.goal?.name === 'hunt') this.plan = min(this.plan, 0.4); else { this.strafe -= dt; if (this.strafe < 0) { this.strafe = 1.5 + random() * 3; this.side = [0, 0, 1, -1][Math.floor(random() * 4)]; } vx = cos(s.yaw) * this.side; vz = -sin(s.yaw) * this.side; pace = this.side ? 1.5 : 0; } }
    if (fighting && this.goal?.name === 'home') pace = RUN * 1.2; else if (fighting && this.goal?.name === 'steal' && far < 45) pace = RUN * 1.1; else if (fighting && this.goal?.name === 'steal') { if ((this.strafe -= dt) < 0) { this.strafe = 0.6 + random(); this.side = random() < 0.5 ? 1 : -1; } vx += -dir.z * this.side * 0.5; vz += dir.x * this.side * 0.5; pace = 4; } else if (fighting) { if ((this.strafe -= dt) < 0) { this.strafe = 0.7 + random() * 1.4; this.side = random() < 0.2 ? 0 : -Math.sign(this.side || 1); if (random() < 0.13 * this.skill && this.vy === 0) this.vy = 4.4; } d.copy(P.pos).sub(s.pos).setY(0).normalize(); const close = range > best * 1.4 ? 0.75 : range < best * 0.45 && W.kind !== 'shotgun' ? -0.8 : 0.1; vx = vx * (range > 30 ? 0.8 : 0.35) + d.x * close + d.z * this.side * 0.9; vz = vz * (range > 30 ? 0.8 : 0.35) + d.z * close - d.x * this.side * 0.9; pace = W.kind === 'sniper' && range > 30 ? 0.6 : 3; }
    // keep off each other, off vehicles, out of trouble
    for (const q of B.soldiers.values()) { if (q === s || !q.alive || q.seat) continue; const x = s.pos.x - q.pos.x, z = s.pos.z - q.pos.z, l = x * x + z * z; if (l < 2 && l > 1e-4) { const k = (1.4 - Math.sqrt(l)) * 1.2; vx += x * k; vz += z * k; pace = max(pace, 1); } } for (const v of B.vehicles) { if (v.pos.y < -100 || this.ride?.v === v) continue; const x = s.pos.x - v.pos.x, z = s.pos.z - v.pos.z, l = hypot(x, z), r = v.spec.size[2] + 1 + min(5, v.vel.length() * 0.5); if (l < r && l > 0.1 && v.dist(s.pos.x, s.pos.y - 0.4, s.pos.z) < 1.4 + v.vel.length() * 0.3) { vx += x / l * 1.6; vz += z / l * 1.6; pace = max(pace, 3); } }
    if (B.strike) { const z = B.zones[B.strike.zone], x = s.pos.x - z.x, y = s.pos.z - z.z, l = hypot(x, y); if (l < 19) { vx = x / (l || 1); vz = y / (l || 1); pace = RUN; } } const l = hypot(vx, vz); if (l > 0.05) { vx /= l; vz /= l; } else pace = 0; const k = min(1, dt * 7); s.vel.x += (vx * pace - s.vel.x) * k; s.vel.z += (vz * pace - s.vel.z) * k;
    let nx = s.pos.x + s.vel.x * dt, nz = s.pos.z + s.vel.z * dt; if (!this.free(grid, nx, nz)) { if (this.free(grid, nx, s.pos.z)) nz = s.pos.z; else if (this.free(grid, s.pos.x, nz)) nx = s.pos.x; else { nx = s.pos.x; nz = s.pos.z; if ((this.stuck += dt) > 1.2) { this.stuck = 0; const q = grid.free(s.pos.x, s.pos.z, 8); nx = grid.x(q); nz = grid.z(q); } } } else this.stuck = 0;
    s.pos.x = nx; s.pos.z = nz; const T = B.field.terrain, h = T.heightAt(nx, nz), q = grid.at(nx, nz), floor = max(grid.floor[q] > h + 0.3 && grid.floor[q] < s.pos.y + 0.6 ? grid.floor[q] : h, T.water - 0.35) + TALL; if (this.vy) { s.pos.y += this.vy * dt; this.vy -= 9.8 * dt; if (s.pos.y < floor) { s.pos.y = floor; this.vy = 0; } } else s.pos.y += clamp(floor - s.pos.y, -dt * 7, dt * 9);
    // eyes and gun
    // a launcher takes its time: until it may fire again, the pistol has to do
    const own = s.loadout.primary, gun = spec(own).wait && B.time < (s.ready?.[own] || 0) ? s.loadout.pistol : own; if (s.weapon !== gun) { s.weapon = gun; this.cell = spec(gun).cell; this.rest = 0.7; this.burst = 0; }
    s.aiming = !!fighting; if (fighting) this.shoot(dt, spec(s.weapon), range); else { s.trigger = 0; if (pace > 0.5) this.face(atan2(s.vel.x, s.vel.z), 0, dt * 5); else { this.face(s.yaw + sin(this.sway * 0.7) * dt * 1.4, 0, 1); if (this.cell < W.cell && this.rest < 0) { this.cell = W.cell; this.rest = W.reload; } } }
    if (this.nade < 0) this.gadget(range, fighting);
  }
  /** On the way to a zone, and not in it yet? Its middle may be blocked, and beside a zone is not in it. */
  outside(p) { const g = this.goal; return !!g?.r && hypot(p.x - g.x, p.z - g.z) > g.r - 1.5; }
  free(g, x, z) { const a = g.at(this.s.pos.x, this.s.pos.z), b = g.at(x, z); return a === b || g.cost[b] < 255 && g.step(a, b) || g.cost[a] === 255; }
  face(yaw, pitch, k) { const s = this.s; s.yaw = turned(s.yaw + turned(yaw - s.yaw) * min(1, k)); s.pitch += (pitch - s.pitch) * min(1, k); }
  /** Brings the gun to bear, a little beside the mark at first, and pulls the trigger in bursts. */
  shoot(dt, W, range) {
    const { B, s, skill } = this, P = this.prey; this.middle(P, t); if (W.blast && !W.seek && !P.spec) t.y -= 0.5; const time = W.blast ? range / W.speed : 0; if (time) { t.addScaledVector(P.vel, time * 0.8); t.y += 0.5 * (W.fall || 0) * time * time; } d.copy(t).sub(s.pos); const flat = hypot(d.x, d.z), yaw = atan2(d.x, d.z), pitch = atan2(d.y + 0.12, flat), settle = Math.exp(-this.seen * (0.7 + skill)); this.face(yaw, pitch, dt * (6 + 5 * skill));
    if (this.seen < 0.7 + (1 - skill) * 0.9 || abs(turned(yaw - s.yaw)) > 0.16) { s.trigger = 0; return; } if (this.rest > 0) { s.trigger = 0; return; }
    if (this.cell <= 0) { this.cell = W.cell; this.rest = W.reload * (1.2 + random() * 0.4); s.trigger = 0; B.on({ t: 'reload', who: s.id }); return; } if (this.next > 0) return; const miss = (0.026 + 0.034 * (1 - skill)) * (B.night ? 1.4 : 1) * (hypot(P.vel.x, P.vel.z) > 3 ? 1.35 : 1) * (W.kind === 'sniper' ? 0.55 : W.kind === 'shotgun' ? 1.3 : 1); const y = s.yaw + this.err[0] * settle + gauss() * miss, p = s.pitch + this.err[1] * settle + gauss() * miss; d.set(sin(y) * cos(p), sin(p), cos(y) * cos(p));
    const mouth = e.set(s.pos.x + sin(s.yaw) * 0.5 - cos(s.yaw) * 0.16, s.pos.y - 0.2, s.pos.z + cos(s.yaw) * 0.5 + sin(s.yaw) * 0.16).clone(); this.army.fire(s, s.weapon, mouth, d.clone()); s.trigger = 1; s.fired = B.time; this.cell--; if (W.wait) (s.ready ??= {})[s.weapon] = B.time + W.wait; this.next = (W.auto ? 1 : 1.5 + random()) / W.rate; if (W.auto) { if (this.burst <= 0) this.burst = 2 + Math.floor(random() * 5 * (range < 15 ? 1.6 : 1)); if (--this.burst <= 0) this.rest = 0.8 + random() * 1.2; }
  }
  gadget(range, fighting) {
    const { B, s } = this, G = s.loadout.gadget; this.nade = 28 + random() * 35; if (G === 'medkit') { if (s.hp < 70) B.launch(s.id, G, s.pos, d.set(sin(s.yaw) * 0.6, 0.2, cos(s.yaw) * 0.6), { speed: 2 }); else this.nade = 4; return; } if (!fighting || !this.prey || range > 24 || range < 8 || G === 'mine') { this.nade = 2; return; }
    d.copy(this.prey.pos).sub(s.pos); const flat = hypot(d.x, d.z), up = 0.72, v = Math.sqrt(9.8 * flat / sin(2 * up)); d.set(d.x / flat * cos(up), sin(up), d.z / flat * cos(up)); B.launch(s.id, G, m.copy(s.pos).addScaledVector(d, 0.5), d.clone(), { speed: min(17, v * (0.8 + random() * 0.25)) });
  }

  // ---- in a vehicle -------------------------------------------------------------------------------------------------------
  aboard(dt) {
    const { B, s } = this, { v, i } = s.seat, S = v.spec; if (!v.alive) return; const gun = v.gunOf(i); if (gun !== null) this.gunner(dt, v, gun); else if (i !== 0) s.yaw = v.yaw + S.seats[i].yaw;
    if (i === 0) { this.steer(dt, v); return; } this.wait -= dt; const g = this.goal;
    // passengers get off where they are needed, or when it gets hot
    const home = hypot(v.pos.x - v.home.pos.x, v.pos.z - v.home.pos.z); if (S.sea) { if (v.driver === null && this.wait < -3) { this.wait = 2; B.enter(s.id, v.id, 0); } return; } if (v.driver === null && this.wait < -4 && gun === null) { B.exit(s.id); return; } if (gun === null && home > 30 && !(S.fly && !v.ground)) { const there = g && hypot(g.x - v.pos.x, g.z - v.pos.z) < 24; if (there && v.vel.length() < 9 || v.hp < S.hp * 0.3 || this.prey && random() < dt * 0.25) B.exit(s.id); } else if (v.driver === null && home < 12 && this.wait < -10) B.exit(s.id); else if (gun !== null && v.driver === null && this.wait < -14 && !this.prey) B.exit(s.id);
  }
  steer(dt, v) {
    const { B, s } = this, nav = B.field.nav, S = v.spec; this.driver ??= new Driver(v); const D = this.driver, c = v.ctl = D.ctl; this.wait -= dt; const coming = [...B.soldiers.values()].some((q) => q.bot?.ride?.v === v || q.human && q.alive && !q.seat && q.team === s.team && q.pos.distanceTo(v.pos) < 7); if (this.wait > 0 && coming && v.seats.includes(null)) { Object.assign(c, idle(), { brake: 1 }); if (S.fly) c.lift = -1; return; }
    if (S.fly) { const P = this.prey, z = this.goal || B.zones[2]; this.orbit = (this.orbit || random() * 6) + dt * 0.16 * this.side; if (!this.side) this.side = 1; let to = { x: z.x + sin(this.orbit) * 34, z: z.z + cos(this.orbit) * 34 }, face = atan2(z.x - v.pos.x, z.z - v.pos.z); if (P && !this.lost) { const q = P.pos, far = hypot(q.x - v.pos.x, q.z - v.pos.z); face = atan2(q.x - v.pos.x, q.z - v.pos.z); if (far < 95 && far > 38) to = { x: q.x, z: q.z }; } D.fly(dt, B.field.terrain, to, 19 + (s.id % 3) * 4, { near: 16, face }); if (P && !this.lost) c.pitch = clamp(c.pitch, -0.5, 0.75); c.fire = false; return; }
    const g = this.goal || B.zones[2], f = this.army.field(S.sea ? nav.sea : nav.wheel, g.x, g.z); if (!f) { c.go = 0; return; } const P = this.prey && !this.lost ? this.prey : null, tank = S.tracked, heavy = tank || v.kind === 'apc'; const pace = P && tank ? (P.spec ? 0.3 : 0.45) : P && heavy ? 0.55 : 0.9; const far = D.drive(dt, nav, f, this.outside(v.pos) ? 2.5 : S.sea ? 9 : B.mode.zones || B.mode.hill ? 7 : heavy ? 16 : 14, B.vehicles, pace);
    if (S.sea) { if (far < 16) this.plan = min(this.plan, 9); if (c.brake) { c.brake = 0; c.go = 0.3; c.turn = 0.7 * (this.side || 1); } return; } if (D.lost > 4) { D.lost = 0; if (hypot(v.pos.x - v.home.pos.x, v.pos.z - v.home.pos.z) > 20 || random() < 0.5) { B.exit(s.id); return; } } if (far < 16 && !heavy && !(B.mode.eager && S.guns.length)) { if ((this.stay = (this.stay || 0) + dt) > 1.2) { this.stay = 0; B.exit(s.id); } } else if (far < 16) this.plan = min(this.plan, 6); if (v.hp < S.hp * 0.16 && random() < dt * 0.4) B.exit(s.id);
  }
  gunner(dt, v, gun) {
    const { B, s } = this, S = v.spec, g = v.spec.guns[gun], W = this.arms(), P = this.prey && !this.lost ? this.prey : null, from = this.from ??= V(), aim = this.aim ??= V(); v.aim(gun, aim, from); s.trigger = 0; s.aiming = true; this.cooled = max(0, (this.cooled || 0) - dt * 0.3); if (this.cooled >= 1) this.hot = true; if (this.cooled < 0.3) this.hot = false;
    if (!P) { if (gun !== 'pods') { d.set(sin(v.yaw + (g?.yaw || 0) + sin(this.sway * 0.35) * 0.7), 0, cos(v.yaw + (g?.yaw || 0) + sin(this.sway * 0.35) * 0.7)); v.point(gun, d, dt * 0.5); } s.yaw = atan2(aim.x, aim.z); return; }
    this.middle(P, t); const range = t.distanceTo(from), time = W.blast ? range / W.speed : 0; if (time) { t.addScaledVector(P.vel, time); t.y += 0.5 * (W.fall || 0) * time * time; } d.copy(t).sub(from).normalize(); if (gun !== 'pods') v.point(gun, d, dt); const off = d.angleTo(aim); s.yaw = atan2(aim.x, aim.z); s.pitch = asin(clamp(aim.y, -1, 1)); const wide = W.blast ? 0.05 + 2.2 / max(10, range) : 0.05 + 0.8 / max(8, range); if (off > wide || this.next > 0 || this.seen < 1 + (1 - this.skill) * 0.9 || this.hot || gun === 'pods' && !P.spec && range > 70) return;
    const miss = (0.02 + 0.035 * (1 - this.skill)) * (W.blast ? 0.7 : 1); aim.x += gauss() * miss; aim.y += gauss() * miss; aim.z += gauss() * miss; aim.normalize(); this.army.fire(s, gun === 'main' ? S.turret.weapon : gun === 'pods' ? S.podWeapon : g.weapon, from, aim.clone(), v); if (gun === 'pods') v.pod++; s.trigger = 1; s.fired = B.time; this.cooled += (W.heat || 0) * 1.4; this.next = 1 / W.rate * (W.big ? 1.3 + random() * 0.6 : 1); if (!W.big && gun !== 'pods') { if (this.burst <= 0) this.burst = 6 + Math.floor(random() * 12); if (--this.burst <= 0) this.next = 1 + random() * 1.4; } else if (gun === 'pods' && --this.burst <= 0) { this.burst = 5; this.next = 3.5; }
  }
}
/** Places that move are rounded, so that not every step of theirs needs a new field. */
const snap = (p) => ({ x: Math.round(p.x / 10) * 10, z: Math.round(p.z / 10) * 10 });
