// One battle: who is where, who hits whom, who holds what. One machine, the host, decides; the others hear about it and play along,
// and any of them can take over in the middle of it. Nothing is drawn or sent here: every happening is an event { t: name, ... } that goes
// through apply() on every machine, and to `on` for sounds, sparks and the network.
import { Vector3, Quaternion } from 'three';
import { Vehicle, FLEET, idle } from './fleet.js';
import { MODES, eventOf } from './modes.js';
import { spec, reach, cleanLoadout, LOADOUT, GADGETS } from './arsenal.js';
import { PLAY, SEATS } from './config.js';
import { mulberry, clamp } from './rng.js';

const V = (x = 0, y = 0, z = 0) => new Vector3(x, y, z), { min, max, hypot, abs, sin, cos } = Math, a = V(), b = V(), c = V(), n3 = V(), UP = V(0, 1, 0);
export const MOST = 64, HEAD = 0.155, BODY = 0.21, SHORT = 0.62;                  // soldiers there can be; how big their heads and bodies are to a bolt; how far down the body goes
const NAMES = 'Bongo Mango Kiki Tupai Jambu Rambo Pongo Coco Durian Nono Limau Pisang Kapok Bidu Sago Tango Moku Bako Lulu Zuko Papaya Guava Kobo Nangka Duku Sirsak Bima Raja Tuan Belanda Kahau Batu Mawas Sungai Rimba Kelapa Bakau Lontar Damar Gibbo Snout Beak Honker Schnozz Conk Hooter Trunk Bugle Trumpet Tooter Nozzle Sniffles Whiff'.split(' ');
export const vec = (p) => [Math.round(p.x * 100) / 100, Math.round(p.y * 100) / 100, Math.round(p.z * 100) / 100];

export class Soldier {
  constructor(id, team, o = {}) { Object.assign(this, { id, team, human: id < SEATS, name: o.name || '', look: o.look || null, garage: o.garage || null, loadout: cleanLoadout(o.loadout), pos: V(0, -50, 0), vel: V(), yaw: 0, pitch: 0, hp: 0, dead: 1, guard: 0, seat: null, weapon: LOADOUT.primary, k: 0, d: 0, score: 0, streak: 0, calm: 0, trigger: 0, step: 0, boost: 0, pose: null, bot: null, talking: 0 }); this.weapon = this.loadout.primary; }
  get alive() { return this.hp > 0; }
}

export class Battle {
  /** bots: the computer makes up the numbers (training). field: a laid-out Battlefield. clock: the time that sky and weather go by. on(event): sounds, sparks, network. */
  constructor(field, { mode = 'tdm', event = 'none', host = true, seed = 1, clock = 0, on = () => {}, team = 0, bots = false } = {}) {
    Object.assign(this, { field, world: field.world, id: seed, modeId: mode, mode: MODES[mode], event: eventOf(event), host, clock, on, time: 0, left: MODES[mode].minutes * 60, over: 0, winner: -1, score: [0, 0], soldiers: new Map(), vehicles: [], shots: [], pads: [], hill: 2, hillLeft: 0, crates: [], clouds: [], baskets: [], mines: [], strike: null, serial: 1, me: null, rng: mulberry(seed), bots, begun: bots, limit: 0 }); this.#most(); this.size = team || this.mode.team;
    this.zones = (this.mode.sea && field.buoys || field.zones).map((z, i) => ({ i, id: z.id, x: z.x, y: z.y, z: z.z, r: z.r * (this.mode.wide || 1), owner: -1, take: 0, active: !!this.mode.zones?.includes(z.id) })); this.flags = this.mode.flags ? field.bases.map((q, team) => ({ team, home: q.flag.clone(), pos: q.flag.clone(), holder: -1, loose: 0 })) : []; if (this.mode.tickets) this.score = [this.mode.tickets, this.mode.tickets]; this.nextCrate = 45 * (this.event.crates || 1); this.nextStrike = 80; this.drip = 0; if (this.mode.hill) { this.hillLeft = this.mode.hill; this.zones[this.hill].active = true; }
    field.world.movers = this.vehicles; const list = this.mode.pads; for (const base of field.bases) for (const kind of list) base.pads[kind]?.forEach((p, i) => { if (kind === 'tank' && i >= (this.mode.tanks || 1)) return; const v = new Vehicle(this.vehicles.length, kind, base.team, p.pos, p.yaw); v.settle(); v.remember(); this.vehicles.push(v); });
  }
  /** Online, with nobody on the other side yet: you can look round and drive about, but nothing counts. */
  get quiet() { return !this.bots && (!this.count(0, true) || !this.count(1, true)); }
  /** How far a battle goes: a full one all the way, one with only a few people in it less far. It never gets shorter again. */
  #most() { const M = this.mode; this.limit = max(this.limit, this.bots || !M.kill ? M.limit : Math.round(M.limit * clamp(this.count(0, true) + this.count(1, true), 3, 12) / 60) * 5); }
  get(id) { return this.soldiers.get(id); }
  *foes(team) { for (const s of this.soldiers.values()) if (s.team !== team && s.alive) yield s; }
  count(team, human = false) { let n = 0; for (const s of this.soldiers.values()) if (s.team === team && (!human || s.human)) n++; return n; }
  /** Something happens: here, and on every other machine. */
  emit(e) { this.apply(e); this.on(e); }

  // ---- who is there ------------------------------------------------------------------------------------------
  /** Which side needs somebody most: the one with fewer players, then the one that is losing. */
  weaker() { const h = [this.count(0, true), this.count(1, true)]; if (h[0] !== h[1]) return h[0] < h[1] ? 0 : 1; if (this.score[0] !== this.score[1]) return this.score[0] < this.score[1] ? 0 : 1; return this.count(0) <= this.count(1) ? 0 : 1; }
  join(slot, o = {}) { const old = this.get(slot); if (old) this.emit({ t: 'left', who: slot }); this.emit({ t: 'join', who: slot, team: o.team === 0 || o.team === 1 ? o.team : this.weaker(), name: String(o.name || 'Monkey').slice(0, 16), look: o.look, garage: o.garage, loadout: cleanLoadout(o.loadout) }); this.fill(); return this.get(slot); }
  leave(slot) { if (this.get(slot)) this.emit({ t: 'left', who: slot }); this.fill(); }
  /** Can this one change sides without making the teams lopsided? */
  mayMove(id) { const s = this.get(id); return !!s && this.count(1 - s.team, true) <= this.count(s.team, true) - 1; }
  move(id) { if (!this.mayMove(id)) return false; const s = this.get(id); this.emit({ t: 'join', who: id, team: 1 - s.team, name: s.name, look: s.look, garage: s.garage, loadout: s.loadout, k: s.k, d: s.d, score: s.score }); this.fill(); return true; }
  /** Training: the computer makes up the numbers, on both sides. */
  fill() {
    if (!this.host || !this.bots) return; for (const team of [0, 1]) { let n = this.count(team); while (n > this.size) { const b = [...this.soldiers.values()].filter((s) => !s.human && s.team === team).sort((p, q) => p.alive - q.alive || p.score - q.score)[0]; if (!b) break; this.emit({ t: 'left', who: b.id }); n--; } while (n < this.size) { let id = SEATS; while (this.soldiers.has(id)) id++; if (id >= MOST) break; this.emit({ t: 'join', who: id, team, name: NAMES[(id * 7 + this.id) % NAMES.length], look: null, loadout: this.arm(id) }); n++; } }
  }
  /** What a computer soldier carries. */
  arm(id) { const r = mulberry(id * 31 + this.id), pick = [['m4', 24], ['ak47', 24], ['m16', 12], ['m870', 9], ['m1014', 6], ['m249', 7], ['m240', 4], ['m24', 5], ['svd', 5], ['m79', 4], [this.mode.pads.some((k) => k !== 'jeep' && k !== 'humvee') ? 'rpg7' : 'ak47', this.mode.wreck ? 18 : 8]]; let n = r() * pick.reduce((q, [, w]) => q + w, 0), primary = 'm4'; for (const [k, w] of pick) if ((n -= w) < 0) { primary = k; break; } return { primary, pistol: r() < 0.6 ? 'm9' : 'm1911', gadget: ['grenade', 'grenade', 'medkit', 'smoke'][Math.floor(r() * 4)] }; }

  // ---- coming into battle --------------------------------------------------------------------------------------
  /** Places a team can start from: [{ id, name, x, z }]. 'base' is always one of them. */
  places(team) { const l = [{ id: 'base', name: 'Base', x: this.field.bases[team].x, z: this.field.bases[team].z }]; if (this.mode.forward && this.mode.zones) for (const z of this.zones) if (z.active && z.owner === team && !this.crowded(z, team)) l.push({ id: z.id, name: `Zone ${z.id}`, x: z.x, z: z.z }); for (const v of this.vehicles) if (v.spec.spawn && v.team === team && v.alive && hypot(v.pos.x - l[0].x, v.pos.z - l[0].z) > 40 && v.seats.some((s) => s === null)) l.push({ id: 'v' + v.id, name: v.spec.name, x: v.pos.x, z: v.pos.z }); return l; }
  crowded(z, team) { let n = 0; for (const s of this.foes(team)) if (hypot(s.pos.x - z.x, s.pos.z - z.z) < z.r + 5) n++; return n > 0; }
  /** Host: brings a soldier into battle. want: one of places(). */
  deploy(id, want = 'base') {
    const s = this.get(id); if (!s || s.alive || s.dead > 0.05 || this.over) return false; const list = this.places(s.team), place = list.find((p) => p.id === want) || list[0]; if (place.id[0] === 'v') { const v = this.vehicles[+place.id.slice(1)], i = v.seats.findLastIndex((q) => q === null); v.eye(i, a); this.emit({ t: 'spawn', who: id, pos: vec(a), yaw: v.yaw }); this.emit({ t: 'seat', who: id, v: v.id, i }); return true; }
    const p = this.landing(s.team, place); this.emit({ t: 'spawn', who: id, pos: vec(p.pos), yaw: p.yaw }); return true;
  }
  landing(team, place) {
    const base = this.field.bases[team], clear = (p) => { let d = 99; for (const s of this.soldiers.values()) if (s.alive) d = min(d, hypot(s.pos.x - p.x, s.pos.z - p.z)); for (const v of this.vehicles) d = min(d, hypot(v.pos.x - p.x, v.pos.z - p.z) - v.spec.size[2]); return d; }; let best = null, far = -9; const foot = this.field.nav.foot;
    if (place.id === 'base') for (const p of this.mode.sea && base.docks || base.spawns) { const d = min(6, clear(p)) + this.rng() * 2; if (d > far) { far = d; best = p; } } else for (let i = 0; i < 14; i++) { const w = this.rng() * 6.283, r = 4 + this.rng() * 7, k = foot.free(place.x + sin(w) * r, place.z + cos(w) * r, 5), p = V(foot.x(k), foot.floor[k], foot.z(k)), d = min(6, clear(p)); if (d > far) { far = d; best = p; } }
    // a hair beside the corners of the ground: an eye exactly above one makes a browser that draws without a graphics chip smear that square
    const pos = V(best.x + 0.03, this.stand(best.x, best.z, best.y + 0.6) + 0.95, best.z + 0.02), other = this.field.bases[1 - team]; return { pos, yaw: place.id === 'base' ? base.yaw : Math.atan2(other.x - pos.x, other.z - pos.z) };
  }
  /** The height of what you would stand on here, coming from y. */
  stand(x, z, y) { return y + 0.3 - (this.world.ray(a.set(x, y + 0.3, z), DOWN, 30) ? this.world.far : 0); }

  // ---- what happens: the same on every machine -------------------------------------------------------------------
  apply(e) {
    const s = e.who !== undefined ? this.get(e.who) : null;
    switch (e.t) {
      case 'join': { const o = new Soldier(e.who, e.team, e); if (s) { this.unseat(s); o.k = s.k; o.d = s.d; o.score = s.score; } if (e.k !== undefined) Object.assign(o, { k: e.k, d: e.d, score: e.score }); o.dead = o.human ? 0.2 : 0.4 + (e.who % 12) * 0.35; this.soldiers.set(e.who, o); if (e.who === this.me?.id) this.me = o; this.#most(); break; }
      case 'left': if (s) { this.unseat(s); this.drop(s.id); this.soldiers.delete(e.who); } break;
      case 'gear': if (s) { s.loadout = cleanLoadout(e.loadout); if (e.look) s.look = e.look; if (e.garage) s.garage = e.garage; if (e.name) s.name = e.name; if (!s.alive || e.now) { s.weapon = s.loadout.primary; s.uses = undefined; } } break;
      case 'spawn': if (s) { this.unseat(s); s.on = null; s.pos.fromArray(e.pos); s.vel.set(0, 0, 0); s.yaw = e.yaw; s.pitch = 0; s.hp = PLAY.health; s.dead = 0; s.guard = PLAY.protect; s.calm = 9; s.weapon = s.loadout.primary; s.boost = 0; s.uses = undefined; s.fresh = true; s.trail = null; } break;
      case 'seat': { const v = this.vehicles[e.v]; if (!s || !v) break; this.unseat(s); const old = this.get(v.seats[e.i]); if (old) old.seat = null; v.seats[e.i] = e.who; v.idle = 0; s.on = null; s.seat = { v, i: e.i }; if (e.i === 0) { v.team = s.team; v.mine = null; v.look = s.garage?.[v.kind] || null; } break; }
      case 'out': if (s) { const v = this.vehicles[e.on]; this.unseat(s); if (e.pos) s.pos.fromArray(e.pos); s.vel.fromArray(e.vel || [0, 0, 0]); if (v) { v.toWorld(s.pos, s.pos); s.on = v; } } break;
      case 'kill': { if (!s) break; const by = this.get(e.by); s.hp = 0; s.d++; s.streak = 0; s.dead = e.wait ?? this.mode.respawn; s.died = { by: e.by, w: e.w, head: !!e.head }; this.unseat(s); s.on = null; if (by && by !== s && by.team !== s.team) { by.k++; by.streak++; by.score += e.head ? 120 : 100; } if (e.score) this.score = e.score; break; }
      case 'zone': { const z = this.zones[e.i]; z.owner = e.owner; for (const id of e.by || []) { const q = this.get(id); if (q) q.score += 150; } break; }
      case 'score': this.score = e.score; break;
      case 'hill': this.zones[this.hill].active = false; this.hill = e.i; this.hillLeft = this.mode.hill; this.zones[e.i].active = true; Object.assign(this.zones[e.i], { owner: -1, take: 0 }); break;
      case 'flag': { const f = this.flags[e.team]; if (!f) break; if (e.act === 'taken') { f.holder = e.who; f.loose = 0; if (s) { s.score += 100; s.hp = max(s.hp, 230); } } else if (e.act === 'dropped') { f.holder = -1; f.pos.fromArray(e.pos); f.loose = 25; } else { f.holder = -1; f.pos.copy(f.home); f.loose = 0; if (s) s.score += e.act === 'scored' ? 400 : 100; if (e.score) this.score = e.score; } break; }
      case 'wreck': { const v = this.vehicles[e.v]; if (!v) break; v.hp = 0; v.dead = e.wait; v.burn = 7; v.vel.multiplyScalar(0.4); const by = this.get(e.by); if (by && by.team !== v.team) by.score += v.spec.points; if (e.score) this.score = e.score; break; }
      case 'fresh': this.vehicles[e.v]?.reset(); if (this.vehicles[e.v]) this.vehicles[e.v].team = this.vehicles[e.v].id < this.vehicles.length / 2 ? 0 : 1; break;
      case 'launch': if (!this.shots.some((q) => q.id === e.id && q.who === e.who)) this.shots.push({ id: e.id, who: e.who, w: e.w, team: s?.team ?? e.team ?? -1, pos: V(...e.pos), vel: V(...e.vel), life: spec(e.w).fuse ?? 6, target: e.target ?? null, mine: e.mine || false, still: false }); break;
      case 'boom': { const i = this.shots.findIndex((q) => q.id === e.id && q.who === e.who); if (i >= 0) this.shots.splice(i, 1); const g = GADGETS[e.w]; if (e.w === 'smoke') this.clouds.push({ pos: V(...e.pos), r: g.cloud * 0.5, left: 14, age: 0 }); else if (e.w === 'medkit') this.baskets.push({ pos: V(...e.pos), team: e.team, left: g.lasts, who: e.who }); break; }
      case 'mine': this.mines.push({ id: e.id, who: e.who, team: e.team, pos: V(...e.pos), arm: 1.2 }); break;
      case 'pop': this.mines = this.mines.filter((m) => m.id !== e.id); break;
      case 'crate': this.crates.push({ id: e.id, x: e.x, z: e.z, y: e.y + 46, floor: e.y, left: 90 }); break;
      case 'taken': { this.crates = this.crates.filter((q) => q.id !== e.id); if (s) { s.hp = PLAY.health; s.boost = 20; s.uses = undefined; s.score += 75; s.refill = true; } break; }
      case 'strike': this.strike = { ...e, at: e.wait, done: 0 }; break;
      case 'begin': this.begun = true; this.left = this.mode.minutes * 60; this.score = this.mode.tickets ? [this.mode.tickets, this.mode.tickets] : [0, 0]; for (const z of this.zones) Object.assign(z, { owner: -1, take: 0 }); break;
      case 'over': this.over = e.rest; this.winner = e.winner; this.score = e.score; this.shots.length = 0; break;
    }
  }
  unseat(s) { if (!s.seat) return; const { v, i } = s.seat; if (v.seats[i] === s.id) v.seats[i] = null; s.seat = null; if (i === 0) v.mine = null; }
  drop(id) { if (!this.host) return; for (const f of this.flags) if (f.holder === id) { const s = this.get(id); this.emit({ t: 'flag', team: f.team, act: 'dropped', who: id, pos: [s.pos.x, this.stand(s.pos.x, s.pos.z, s.pos.y), s.pos.z] }); } }

  // ---- bolts, bangs and what they do ---------------------------------------------------------------------------
  /** The first soldier a straight line meets: { s, far, head }, or null. */
  struck(from, dir, most, but, team = -1) {
    let best = null; for (const s of this.soldiers.values()) { if (!s.alive || s.id === but || s.team === team) continue; const dx = s.pos.x - from.x, dz = s.pos.z - from.z, dy = s.pos.y - from.y, along = dx * dir.x + dy * dir.y + dz * dir.z, limit = best ? best.far : most; if (along < -1 || along > limit + 1 || dx * dx + dy * dy + dz * dz - along * along > 1.1) continue; let far = sphere(from, dir, s.pos.x, s.pos.y, s.pos.z, HEAD), head = true; const f = capsule(from, dir, s.pos, 0.3, SHORT, BODY); if (f < far) { far = f; head = false; } if (far < limit) best = { s, far, head }; } return best;
  }
  /** One bolt: where it ends and what it meets. by: a soldier's id, team: whose bolts pass through whom, skip: the vehicle it comes from. */
  trace(from, dir, range, by, team, skip = null) { const what = this.world.ray(from, dir, range, skip), far = this.world.far, hit = this.struck(from, dir, far, by, team); if (hit) return { far: hit.far, soldier: hit.s, head: hit.head, vehicle: null, surface: null }; return { far, soldier: null, head: false, vehicle: what?.spec ? what : null, surface: what || null }; }
  /** Somebody pulls a trigger. Every bolt is followed to its end at once; whoever fired it says what it met, and the host does the sums. Returns how far the first one went and what was hit. */
  fire(id, w, from, aim, { skip = null, wide = 1, target = null } = {}) {
    const W = spec(w), s = this.get(id); if (W.blast) { this.launch(id, w, from, aim, { target }); return { far: 0, met: [], what: null }; } const cone = W.spread * Math.PI / 180 * 1.2 * wide, met = new Map(), dir = V(); let far = 0, what = null; const end = V();
    for (let i = 0; i < W.bolts; i++) { dir.copy(aim); dir.x += gauss() * cone; dir.y += gauss() * cone; dir.z += gauss() * cone; dir.normalize(); const h = this.trace(from, dir, W.range, id, s.team, skip), t = h.soldier || h.vehicle; if (!i) { far = h.far; what = t || h.surface; end.copy(from).addScaledVector(dir, far); } if (t) { const q = met.get(t) || { t, n: 0, head: false, far: h.far }; q.n++; q.head ||= h.head; met.set(t, q); } }
    this.on({ t: 'shot', who: id, w, from: vec(from), to: vec(end), what }); const list = [...met.values()]; for (const q of list) { q.head &&= W.bolts === 1; if (this.host) this.hit(id, w, q.t, q.far, q.head, q.n); } if (!this.host && list.length) this.on({ t: 'claim', w, l: list.map((q) => [q.t.spec ? 1 : 0, q.t.id, Math.round(q.far * 10) / 10, q.head ? 1 : 0, q.n]) }); return { far, met: list, what };
  }
  /** What somebody can shoot with right now: their own two guns, their gadget, and the gun of the seat they are in. */
  mayFire(s, w) { if (!s?.alive) return false; const L = s.loadout; if (w === L.primary || w === L.pistol || w === L.gadget) return true; if (!s.seat) return false; const { v, i } = s.seat, g = v.gunOf(i); return w === (g === 'main' ? v.spec.turret?.weapon : g === 'pods' ? v.spec.podWeapon : v.spec.guns[g]?.weapon); }
  /** Host: a bolt that somebody says has hit. The numbers are ours, not theirs. */
  hit(by, w, what, far, head, bolts = 1) {
    const W = spec(w), s = this.get(by); if (!W || !s || this.over) return; bolts = clamp(Math.round(bolts), 1, W.bolts || 1); const dmg = reach(W, far) * bolts * (s.boost > 0 ? 1.25 : 1); if (what.spec) this.batter(what, dmg * W.armour, by, w); else if (what.alive) this.hurt(what, dmg * (head ? (W.kind === 'sniper' ? 2.2 : PLAY.headshot) : 1), by, w, head);
  }
  hurt(s, n, by, w, head = false) {
    if (!this.host || !s.alive || s.guard > 0 || this.over) return; const from = this.get(by); if (from && from !== s && from.team === s.team) return; s.hp -= n; s.calm = 0; s.hurtBy = by; if (from && from !== s) (s.marks ??= new Map()).set(by, this.time); this.on({ t: 'hurt', who: s.id, by, n: Math.round(n), hp: max(0, Math.round(s.hp)), head, w }); if (s.bot) s.bot.felt(from); if (s.hp <= 0) this.fell(s, by, w, head);
  }
  fell(s, by, w, head) {
    s.hp = 0; const from = this.get(by), score = this.score.slice(); this.drop(s.id); if (from && from !== s && this.mode.kill) score[from.team] += this.mode.kill; if (this.mode.tickets) score[s.team] = max(0, score[s.team] - 1); if (s.marks) { for (const [id, t] of s.marks) if (id !== by && this.time - t < 8) { const q = this.get(id); if (q) q.score += 50; } s.marks.clear(); }
    const e = { t: 'kill', who: s.id, by: by ?? -1, w: w || 'fall', head: head ? 1 : 0, score }; if (this.mode.flags) { const h = this.flags[s.team].home, near = hypot(s.pos.x - h.x, s.pos.z - h.z); e.wait = near < 60 ? 13 : near < 130 ? 7 : 4; }          // whoever falls beside their own flag is away for longer: attackers need a chance
    this.emit(e);
  }
  /** Damage to a vehicle. */
  batter(v, n, by, w) {
    if (!this.host || !v.alive || this.over) return; const from = this.get(by); if (from && from.team === v.team && !v.empty) return; if (from && from.team === v.team && w !== 'drown') n *= 0.25; v.hp -= n; v.hurt = 0; this.on({ t: 'dent', v: v.id, by, n: Math.round(n), hp: max(0, Math.round(v.hp)) }); if (v.hp > 0) return;
    const crew = v.seats.filter((q) => q !== null), score = this.score.slice(); if (from && from.team !== v.team && this.mode.wreck) score[from.team] += this.mode.wreck; const wait = (this.mode.vehicles || 24) * (this.event.garage || 1); this.emit({ t: 'wreck', v: v.id, by: by ?? -1, w: w || 'wreck', wait, score }); this.on({ t: 'bang', pos: vec(v.pos), size: 1.5 }); for (const id of crew) { const s = this.get(id); if (s?.alive) this.fell(s, by, 'wreck', false); } this.blast(v.pos, 6.5, 70, by, 'wreck', 0.4, v);
  }
  /** Everything within r metres of a bang feels it, unless something solid is in between. */
  blast(pos, r, damage, by, w, armour, but = null) {
    if (!this.host) return; const from = this.get(by), eye = c.copy(pos); eye.y += 0.4; const at = eye.clone(); for (const s of [...this.soldiers.values()]) { if (!s.alive || from && s !== from && s.team === from.team) continue; b.set(s.pos.x, s.pos.y - 0.3, s.pos.z); const d = b.distanceTo(at); if (d > r + 0.4) continue; if (d > 0.8 && !this.world.clear(at, b.clone(), s.seat?.v || but)) continue; this.hurt(s, damage * (s === from ? 0.6 : 1) * (1 - max(0, d - 0.8) / r * 0.75), by, w, false); }
    for (const v of this.vehicles) { if (!v.alive || v === but) continue; const d = max(0, v.dist(at.x, at.y, at.z)); if (d < r) this.batter(v, damage * armour * (1 - d / r * 0.8), by, w); }
  }
  /** A shell, rocket or pot goes on its way. Whoever fired it says where it bursts. */
  launch(who, w, pos, dir, { speed = spec(w).speed, target = null, add = null } = {}) { const vel = b.copy(dir).multiplyScalar(speed); if (add) vel.add(add); const e = { t: 'launch', id: this.serial++, who, w, pos: vec(pos), vel: vec(vel) }; if (target !== null) e.target = target; this.apply({ ...e, mine: true }); this.on(e); }
  #fly(dt) {
    for (const q of [...this.shots]) {
      const W = spec(q.w), g = GADGETS[q.w]; q.life -= dt; if (W.seek && q.target !== null) { const v = this.vehicles[q.target]; if (v?.alive) { a.copy(v.pos); a.y += v.spec.fly ? 1.5 : 1; a.sub(q.pos).normalize(); const sp = q.vel.length(); q.vel.normalize().lerp(a, min(1, dt * 3.4)).setLength(sp); } }
      if (g) { if (!q.still) { q.vel.y -= 9.8 * dt; const sp = q.vel.length(), step = sp * dt; if (step > 0) { a.copy(q.vel).divideScalar(sp); const hit = this.world.ray(q.pos, a, step + 0.07); if (hit) { q.pos.addScaledVector(a, max(0, this.world.far - 0.07)); this.world.normal(q.pos, n3); const into = q.vel.dot(n3); if (into < 0) q.vel.addScaledVector(n3, -into * 1.38).multiplyScalar(0.62); if (q.vel.lengthSq() < 0.3 && n3.y > 0.5) q.still = true; } else q.pos.addScaledVector(q.vel, dt); } } if (q.life <= 0 && q.mine) this.burst(q); else if (q.life < -3) this.shots.splice(this.shots.indexOf(q), 1); continue; }
      q.vel.y -= (W.fall || 0) * dt; const sp = q.vel.length(), step = sp * dt; a.copy(q.vel).divideScalar(sp); const dir = n3.copy(a), from = this.get(q.who), hit = this.trace(q.pos, dir, step, q.who, q.team, from?.seat?.v); if (hit.soldier || hit.surface) { q.pos.addScaledVector(dir, max(0, hit.far - 0.05)); if (q.mine) this.burst(q, hit); else { q.vel.setScalar(1e-4); if (q.life > 0.6) q.life = 0.6; } } else q.pos.addScaledVector(q.vel, dt); if (q.life <= 0) { if (q.mine) this.burst(q); else this.shots.splice(this.shots.indexOf(q), 1); }
    }
  }
  burst(q, hit) { this.shots.splice(this.shots.indexOf(q), 1); const e = { t: 'boom', id: q.id, who: q.who, w: q.w, pos: vec(q.pos), team: q.team, direct: hit?.soldier ? hit.soldier.id : hit?.vehicle ? 'v' + hit.vehicle.id : undefined, ask: true }; if (this.host) this.boom(e); else this.on(e); }
  /** Host: a shell of somebody's has burst here. */
  boom(e) {
    const W = spec(e.w), s = this.get(e.who); if (!W) return; if (e.w === 'mine') return; this.emit({ t: 'boom', id: e.id, who: e.who, w: e.w, pos: e.pos, team: s?.team ?? e.team ?? 0 }); if (!W.blast) return; const p = V(...e.pos); let but = null; if (typeof e.direct === 'string') { const v = this.vehicles[+e.direct.slice(1)]; if (v && v.dist(p.x, p.y, p.z) < 6) { this.batter(v, W.damage * W.armour, e.who, e.w); but = v; } } this.blast(p, W.blast, W.damage, e.who, e.w, W.armour, but);
  }
  layMine(id, pos) { const s = this.get(id); if (!s) return; const own = this.mines.filter((m) => m.who === id); if (own.length > 2) this.emit({ t: 'pop', id: own[0].id }); this.emit({ t: 'mine', id: this.serial++, who: id, team: s.team, pos }); }

  // ---- getting in and out -----------------------------------------------------------------------------------------
  /** The nearest seat somebody could take from here: { v, i, far }. Seats of your own computer soldiers count as free. hand: p is a hand that wants to take hold of the seat; or else somebody who stands at the door. */
  seatNear(id, p, most = 0.9, hand = false) { const s = this.get(id); let best = null; if (!s) return null; for (const v of this.vehicles) { if (!v.alive || v.pos.distanceTo(p) > v.radius + 3 || !v.empty && v.team !== s.team) continue; v.spec.seats.forEach((q, i) => { const o = v.seats[i]; if (o !== null && (o < SEATS || o === id)) return; const d = hand ? v.grip(i, p) : v.door(i, a).distanceTo(p); if (d < (best?.far ?? most)) best = { v, i, far: d }; }); } return best; }
  /** Host: may they? Then they sit. A computer soldier makes room for a player. */
  enter(id, vid, i) { const s = this.get(id), v = this.vehicles[vid]; if (!s?.alive || !v?.alive || !v.spec.seats[i] || !v.empty && v.team !== s.team) return false; const o = v.seats[i]; if (o === id) return false; if (o !== null) { const q = this.get(o); if (q?.human || !s.human) return false; const other = v.seats.findIndex((x, k) => x === null && k > 0); if (other >= 0) this.emit({ t: 'seat', who: o, v: vid, i: other }); else this.exit(o); } if (this.flags.some((f) => f.holder === id) && v.spec.fly) this.drop(id); this.emit({ t: 'seat', who: id, v: vid, i }); return true; }
  /** Out of the seat. On the ground the vehicle throws you clear of itself: a hop away from its side, wherever there is room. In the air, or out on the water, you only get up, and stand in it. */
  exit(id) {
    const s = this.get(id); if (!s?.seat) return false; const { v, i } = s.seat, S = v.spec, T = this.field.terrain, W = this.world, door = v.door(i, V()), out = V(door.x - v.pos.x, 0, door.z - v.pos.z).normalize(), p = V(), dry = (q) => !S.sea || T.heightAt(q.x, q.z) > T.water - 0.6; let ok = false;
    if (!(S.fly && !v.ground && v.high > 1.5)) for (const far of [0.5, 1, 1.7, 2.6]) for (const side of [0, 1, -1, 2.2, -2.2, 3.6, -3.6]) { if (ok) break; p.set(door.x + out.x * far + out.z * side, door.y + 0.5, door.z + out.z * far - out.x * side); p.y = this.stand(p.x, p.z, door.y + 0.6) + 0.95; ok = dry(p) && v.dist(p.x, p.y - 0.4, p.z) > 0.45 && v.dist(p.x, p.y, p.z) > 0.45 && W.dist(p.x, p.y, p.z) > 0.25 && W.dist(p.x, p.y - 0.4, p.z) > 0.2; }
    if (ok) { out.set(p.x - v.pos.x, 0, p.z - v.pos.z).normalize(); const vel = out.multiplyScalar(2.8).addScaledVector(v.vel, 0.75); vel.y = 3; this.emit({ t: 'out', who: id, pos: vec(p), vel: vec(vel), hop: 1 }); return true; }
    if (S.stand) { const near = (l) => { v.toWorld(b.fromArray(l), b); let d = 9; for (const q of this.soldiers.values()) if (q !== s && q.alive) d = min(d, q.pos.distanceTo(b)); return min(d, 0.8); }, l = S.stand.reduce((x, y) => near(y) > near(x) ? y : x); this.emit({ t: 'out', who: id, pos: l, on: v.id }); return true; }
    v.eye(i, p); p.y += 0.9; this.emit({ t: 'out', who: id, pos: vec(p), vel: vec(v.vel) }); return true;
  }

  // ---- time goes by ---------------------------------------------------------------------------------------------------
  tick(dt) {
    dt = min(dt, 0.1); this.time += dt; this.clock += dt; if (this.over) { this.over = max(0.01, this.over - dt); } else if (!this.quiet) this.left = max(0, this.left - dt); this.#engines(dt); this.#fly(dt); this.#people(dt); for (const q of this.clouds) { q.left -= dt; q.age += dt; } this.clouds = this.clouds.filter((q) => q.left > 0); for (const q of this.baskets) q.left -= dt; this.baskets = this.baskets.filter((q) => q.left > 0); for (const q of this.crates) { q.y = max(q.floor, q.y - dt * 7); q.left -= dt; } this.crates = this.crates.filter((q) => q.left > 0); if (this.strike) this.#strike(dt); if (this.host && !this.over) this.#rules(dt);
  }
  #people(dt) {
    for (const s of this.soldiers.values()) {
      s.guard = max(0, s.guard - dt); s.boost = max(0, s.boost - dt); if (!s.alive) { s.dead = max(0, s.dead - dt); if (this.host && !s.human && s.dead <= 0 && !this.over) this.deploy(s.id, s.bot?.start?.() || 'base'); continue; } s.calm += dt; if (s.calm > PLAY.regenAfter && s.hp < PLAY.health) s.hp = min(PLAY.health, s.hp + PLAY.regen * dt); if (s.seat) { s.seat.v.eye(s.seat.i, s.pos); s.vel.copy(s.seat.v.vel); }
      for (const q of this.baskets) if (q.team === s.team && s.hp < PLAY.health && s.pos.distanceTo(q.pos) < GADGETS.medkit.reach) s.hp = min(PLAY.health, s.hp + GADGETS.medkit.heal * dt);
    }
  }
  /** Whose hands is this vehicle in? Its driver's machine moves it; the host moves it if the driver is a computer, or nobody. */
  mineToMove(v) { const d = v.driver; return d === null ? this.host : d < SEATS ? this.me?.id === d : this.host; }
  #engines(dt) {
    for (const v of this.vehicles) {
      v.remember(); if (v.dead > 0) { v.dead -= dt; v.burn = max(0, (v.burn || 0) - dt); if (v.dead <= 0 && this.host) { this.emit({ t: 'fresh', v: v.id }); continue; } if (v.burn <= 0) { if (v.pos.y > -400) v.pos.y = -500; continue; } }
      if (!this.mineToMove(v)) { v.net?.(dt, v); continue; } if (v.pos.y < -400) continue; const ctl = v.ctl && v.driver !== null ? v.ctl : REST; if (v.driver === null && v.ground && v.vel.lengthSq() < 0.0004 && (v.sleep = (v.sleep || 0) + dt) > 1.2) { v.vel.set(0, 0, 0); v.spin = max(0, v.spin - dt / 5); this.#care(v, dt); continue; } if (v.driver !== null || v.vel.lengthSq() > 0.01) v.sleep = 0;
      const n = max(1, Math.ceil(dt / 0.02)); let hard = 0; for (let i = 0; i < n; i++) hard = max(hard, v.step(dt / n, ctl, this.world)); if (hard > 9 && v.alive) { this.on({ t: 'crash', v: v.id, n: hard }); if (this.host) this.batter(v, (hard - 9) * (v.spec.fly ? 13 : 7), v.lastBy ?? -1, 'wreck'); else v.crashed = max(v.crashed || 0, hard); } this.#care(v, dt);
    }
  }
  /** Host: water in the engine, home from the wilderness, and patched up at the base. */
  #care(v, dt) {
    if (!this.host || !v.alive) return; if (v.drown) this.batter(v, 60 * dt, -1, 'drown'); v.hurt = (v.hurt ?? 9) + dt; const home = hypot(v.pos.x - v.home.pos.x, v.pos.z - v.home.pos.z); if (home < 26 && v.hurt > 5 && v.hp < v.spec.hp) v.hp = min(v.spec.hp, v.hp + v.spec.hp * 0.06 * dt); if (v.empty) { v.idle += dt; if (home > 12 && v.idle > 45) { let near = false; for (const s of this.soldiers.values()) if (s.human && s.alive && s.pos.distanceTo(v.pos) < 30) near = true; if (!near || v.idle > 120) this.emit({ t: 'fresh', v: v.id }); } } else v.idle = 0;
  }
  #strike(dt) { const s = this.strike; s.at -= dt; while (s.at < -s.done * 0.35 && s.done < s.spots.length) { const [x, z] = s.spots[s.done++], p = V(x, this.field.terrain.heightAt(x, z), z); this.on({ t: 'bang', pos: vec(p), size: 1.8, local: true }); this.blast(p, 8, 120, s.by ?? -1, 'strike', 2); } if (s.done >= s.spots.length) this.strike = null; }

  // ---- the rules: only on the host ---------------------------------------------------------------------------------------
  #rules(dt) {
    const quiet = this.quiet; if (!quiet && !this.begun) this.emit({ t: 'begin' }); const m = this.mode; this.beat = (this.beat || 0) + dt; const slow = this.beat > 0.2; const span = this.beat; if (slow) this.beat = 0;
    if (slow) {
      // holding places
      for (const z of this.zones) { if (!z.active || quiet) continue; const n = [0, 0], who = [[], []]; for (const s of this.soldiers.values()) { if (!s.alive || s.pos.y > z.y + 14 || s.pos.y < z.y - 8) continue; if (hypot(s.pos.x - z.x, s.pos.z - z.z) < z.r && !(s.seat && s.seat.v.spec.fly)) { n[s.team]++; who[s.team].push(s.id); } } z.n = n; const d = n[0] - n[1]; if (d) z.take = clamp(z.take + Math.sign(d) * min(3, 1 + (abs(d) - 1) * 0.5) * span * (m.hill ? 0.22 : 0.11), -1, 1); else if (!n[0] && !n[1]) z.take += clamp((z.owner < 0 ? 0 : z.owner ? -1 : 1) - z.take, -span * 0.05, span * 0.05); const owner = z.take >= 0.999 ? 0 : z.take <= -0.999 ? 1 : z.owner === 0 && z.take <= 0 || z.owner === 1 && z.take >= 0 ? -1 : z.owner; if (owner !== z.owner) this.emit({ t: 'zone', i: z.i, owner, by: owner >= 0 ? who[owner] : [] }); }
      // vehicles that run somebody over
      for (const v of this.vehicles) { const sp = v.vel.length(); if (sp < 4.5 || !v.alive || v.driver === null) continue; for (const s of this.soldiers.values()) if (s.alive && !s.seat && s.on !== v && s.team !== v.team && s.pos.distanceTo(v.pos) < v.radius + 1 && v.dist(s.pos.x, s.pos.y - 0.35, s.pos.z) < 0.4) this.hurt(s, sp * 11, v.driver, 'wheels'); }
      for (const q of this.mines) { q.arm -= span; if (q.arm > 0) continue; for (const v of this.vehicles) if (v.alive && v.team !== q.team && !v.empty && v.dist(q.pos.x, q.pos.y + 0.3, q.pos.z) < 0.7) { this.emit({ t: 'pop', id: q.id }); this.on({ t: 'bang', pos: vec(q.pos), size: 1.1 }); this.batter(v, GADGETS.mine.damage * GADGETS.mine.armour, q.who, 'mine'); this.blast(q.pos, GADGETS.mine.blast, 90, q.who, 'mine', 0, v); break; } }
      for (const q of this.crates) if (q.y <= q.floor + 0.5) for (const s of this.soldiers.values()) if (s.alive && !s.seat && hypot(s.pos.x - q.x, s.pos.z - q.z) < 1.9 && abs(s.pos.y - q.floor) < 3) { this.emit({ t: 'taken', id: q.id, who: s.id }); break; }
      if (m.flags && !quiet) this.#banners(span);
    }
    if (quiet) return;
    // points for holding on
    if (m.drip && (this.drip += dt) > m.drip) { this.drip = 0; const s = this.score.slice(); for (const z of this.zones) if (z.active && z.owner >= 0) s[z.owner]++; if (s[0] !== this.score[0] || s[1] !== this.score[1]) this.emit({ t: 'score', score: s }); }
    if (m.bleed && (this.drip += dt) > m.bleed) { this.drip = 0; const own = [0, 0]; for (const z of this.zones) if (z.owner >= 0) own[z.owner]++; if (own[0] !== own[1]) { const s = this.score.slice(), lose = own[0] < own[1] ? 0 : 1; s[lose] = max(0, s[lose] - max(1, abs(own[0] - own[1]) - 1)); this.emit({ t: 'score', score: s }); } }
    if (m.hill) { const z = this.zones[this.hill]; if (z.owner >= 0 && !(z.n?.[1 - z.owner]) && z.n?.[z.owner]) { this.drip += dt; if (this.drip > 1) { this.drip = 0; const s = this.score.slice(); s[z.owner]++; this.emit({ t: 'score', score: s }); } } if ((this.hillLeft -= dt) < 0) { const next = [2, 1, 4, 2, 3, 0]; this.turn = ((this.turn || 0) + 1) % next.length; this.emit({ t: 'hill', i: next[this.turn] === this.hill ? (this.hill + 1) % 5 : next[this.turn] }); } } else this.hillLeft -= dt;
    // gifts and thunder from above
    if ((this.nextCrate -= dt) < 0) { this.nextCrate = (75 + this.rng() * 60) * (this.event.crates || 1); const g = this.field.nav.foot; for (let i = 0; i < 20; i++) { const w = this.rng() * 6.283, r = 15 + this.rng() * 70, x = sin(w) * r, z = cos(w) * r, k = g.at(x, z); if (g.cost[k] > 60) continue; if (this.world.ray(a.set(g.x(k), g.floor[k] + 1.2, g.z(k)), UP, 40)) continue; this.emit({ t: 'crate', id: this.serial++, x: g.x(k), z: g.z(k), y: g.floor[k] }); break; } }
    if (m.strikes && (this.nextStrike -= dt) < 0) { this.nextStrike = 85 + this.rng() * 50; const own = [0, 0]; for (const z of this.zones) if (z.owner >= 0) own[z.owner]++; const lead = own[0] === own[1] ? (this.rng() < 0.5 ? 0 : 1) : own[0] > own[1] ? 0 : 1, l = this.zones.filter((z) => z.owner === lead); if (l.length) { const z = l[Math.floor(this.rng() * l.length)]; this.emit({ t: 'strike', zone: z.i, team: 1 - lead, wait: 7, spots: Array.from({ length: 7 }, (_, i) => { const w = i * 2.4 + this.rng(), r = i ? 4 + this.rng() * 11 : 0; return [Math.round(z.x + sin(w) * r), Math.round(z.z + cos(w) * r)]; }) }); } }
    // is it over?
    const [r, u] = this.score; let win = -1; if (m.tickets ? min(r, u) <= 0 : max(r, u) >= this.limit) win = r === u ? 2 : r > u ? 0 : 1; else if (this.left <= 0) win = r === u ? 2 : r > u ? 0 : 1; if (win >= 0) this.emit({ t: 'over', winner: win, score: this.score, rest: 9 });
  }
  #banners(dt) {
    for (const f of this.flags) {
      const h = this.get(f.holder); if (f.holder >= 0) { if (!h?.alive) { this.emit({ t: 'flag', team: f.team, act: 'returned', who: -1 }); continue; } f.pos.set(h.pos.x, h.pos.y - 0.7, h.pos.z); const home = this.flags[h.team]; if (home.holder < 0 && !home.loose && hypot(h.pos.x - home.home.x, h.pos.z - home.home.z) < 3.2) { const s = this.score.slice(); s[h.team]++; this.emit({ t: 'flag', team: f.team, act: 'scored', who: h.id, score: s }); } continue; }
      if (f.loose && (f.loose -= dt) <= 0) { this.emit({ t: 'flag', team: f.team, act: 'returned', who: -1 }); continue; } for (const s of this.soldiers.values()) { if (!s.alive || hypot(s.pos.x - f.pos.x, s.pos.z - f.pos.z) > 1.9 || abs(s.pos.y - f.pos.y) > 3.2) continue; if (s.team !== f.team) { this.emit({ t: 'flag', team: f.team, act: 'taken', who: s.id }); break; } if (f.loose) { this.emit({ t: 'flag', team: f.team, act: 'returned', who: s.id }); break; } }
    }
  }

  // ---- for somebody who comes in later, or takes over ------------------------------------------------------------------------
  /** Everything a newcomer needs to know. */
  state() {
    return { id: this.id, map: this.field.map.id, mode: this.modeId, event: this.event.id, size: this.size, begun: this.begun, limit: this.limit, clock: this.clock, time: this.time, left: this.left, over: this.over, winner: this.winner, score: this.score, hill: this.hill, hillLeft: this.hillLeft, serial: this.serial, zones: this.zones.map((z) => [z.owner, Math.round(z.take * 100) / 100]), flags: this.flags.map((f) => [f.holder, vec(f.pos), f.loose]), crates: this.crates, mines: this.mines.map((m) => ({ ...m, pos: vec(m.pos) })),
      soldiers: [...this.soldiers.values()].map((s) => ({ who: s.id, team: s.team, name: s.name, look: s.look, garage: s.garage, loadout: s.loadout, k: s.k, d: s.d, score: s.score, hp: Math.round(s.hp), dead: s.dead, pos: vec(s.pos), yaw: s.yaw, w: s.weapon })), vehicles: this.vehicles.map((v) => ({ team: v.team, pos: vec(v.pos), yaw: v.yaw, hp: Math.round(v.hp), dead: v.dead, seats: v.seats })) };
  }
  load(o) {
    Object.assign(this, { clock: o.clock, time: o.time, left: o.left, over: o.over, winner: o.winner, score: o.score, begun: o.begun, limit: o.limit, hillLeft: o.hillLeft, serial: o.serial + 1000 * (1 + (this.me?.id || 0)), size: o.size, crates: o.crates, mines: o.mines.map((m) => ({ ...m, pos: V(...m.pos) })) }); if (this.mode.hill) { this.zones[this.hill].active = false; this.hill = o.hill; this.zones[o.hill].active = true; } o.zones.forEach(([w, t], i) => Object.assign(this.zones[i], { owner: w, take: t })); o.flags.forEach(([h, p, l], i) => { const f = this.flags[i]; if (f) { f.holder = h; f.pos.fromArray(p); f.loose = l; } }); this.soldiers.clear();
    for (const s of o.soldiers) { this.apply({ t: 'join', ...s }); const q = this.get(s.who); Object.assign(q, { hp: s.hp, dead: s.dead, yaw: s.yaw, weapon: s.w }); q.pos.fromArray(s.pos); } o.vehicles.forEach((u, i) => { const v = this.vehicles[i]; if (!v) return; Object.assign(v, { team: u.team, yaw: u.yaw, hp: u.hp, dead: u.dead }); v.pos.fromArray(u.pos); v.settle(); u.seats.forEach((id, k) => { const s = this.get(id); if (s) { v.seats[k] = id; s.seat = { v, i: k }; } }); });
  }
}
const REST = idle(), DOWN = V(0, -1, 0), gauss = () => (Math.random() + Math.random() + Math.random() - 1.5) * 0.82;
function sphere(o, d, x, y, z, r) { x -= o.x; y -= o.y; z -= o.z; const t = x * d.x + y * d.y + z * d.z, q = x * x + y * y + z * z - t * t; if (t < 0 || q > r * r) return Infinity; return max(0, t - Math.sqrt(r * r - q)); }
/** An upright rounded pillar from `top` to `low` metres under p. */
function capsule(o, d, p, top, low, r) { const x = p.x - o.x, z = p.z - o.z, k = d.x * d.x + d.z * d.z; if (k > 1e-6) { const t = (x * d.x + z * d.z) / k, q = x * x + z * z - t * t * k; if (q < r * r) { const s = t - Math.sqrt((r * r - q) / k), y = o.y + d.y * s; if (s >= 0 && y <= p.y - top && y >= p.y - low) return s; } } return min(sphere(o, d, p.x, p.y - top, p.z, r), sphere(o, d, p.x, p.y - low, p.z, r)); }
