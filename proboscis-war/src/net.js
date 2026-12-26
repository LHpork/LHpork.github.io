// Playing together: brings the lobby (who is connected), the battle (who is where), the voices and the war scoreboard together. The host's
// machine decides what happens; everybody moves their own monkey, and whatever vehicle they are driving. Everybody else is shown a tenth
// of a second late, so that there is always a place to go to.
import { Vector3 } from 'three';
import { Lobby, PUBLIC, LETTERS } from './lobby.js';
import { Voice, Mic, carries } from './voice.js';
import { Parcel, unpack, POSE, WORLD, BOT, MAN, CAR, SHOT, RULES, AIM } from './wire.js';
import { SEATS } from './config.js';
import { spec, ALL } from './arsenal.js';
import { settings } from './settings.js';
import { orders, firstBattle } from './war.js';
import { turned } from './fleet.js';
import { newPose } from './soldierview.js';
import { clamp } from './rng.js';

export { LETTERS };
const LATE = 0.13, WHY = { full: 'That lobby is full (16 players)', none: 'No lobby has that code', down: 'Cannot reach the online service', barred: 'Online play is blocked in here. Open the game at its own address', blocked: 'Could not connect. Your Wi-Fi may be blocking it', gone: '' }, now = () => performance.now() / 1000, a = new Vector3();
const finite = (l, n) => Array.isArray(l) && l.length === n && l.every((x) => Number.isFinite(x) && Math.abs(x) < 2000), swing = (p, q, k) => p + turned(q - p) * k;

/** The last few things heard about somebody, and what lies in between. */
class Track {
  constructor() { this.l = []; }
  hear(t, o) { const l = this.l; if (l.length && t <= l.at(-1).t) return; l.push({ t, o }); if (l.length > 12) l.shift(); }
  /** What to show at time t: [before, after, how far in between, how long since the last one if there is none after it, seconds from one to the other], or null. */
  at(t) { const l = this.l; if (!l.length) return null; let i = l.length - 1; while (i > 0 && l[i].t > t) i--; const p = l[i], q = l[i + 1]; if (!q) return [p.o, p.o, 0, t - p.t, 0]; return [p.o, q.o, clamp((t - p.t) / (q.t - p.t), 0, 1), 0, q.t - p.t]; }
}
/** Somebody else's clock: the message that was quickest on its way tells how far it is off. */
class Clock { hear(t) { const d = now() - t; this.off = this.off === undefined || d < this.off ? d : this.off + (d - this.off) * 0.004; return t; } get now() { return now() - (this.off ?? 0); } }

export class Net {
  constructor(game, audio) {
    this.game = game; this.audio = audio; this.lobby = null; this.peers = new Map(); this.crew = []; this.seen = new Map(); this.looking = false; this.problem = this.status = ''; this.orders = null; this.changed = () => {}; this.lost = () => {}; this.inVR = () => false; this.parcel = new Parcel(); this.shots = []; this.clock = new Clock(); this.tracks = new Map(); this.beat = 0; this.n = 0; this.asleep = false; this.live = false;
    const ear = (track, own) => this.audio.ear(track, own); this.voice = new Voice({ ear, send: (to, d) => { const L = this.lobby; if (L?.role === 'host') L.send(to, { t: 'k', s: L.slot, d }); else L?.send(0, { t: 'k', to, d }); } }); this.picker = new Mic({ ear, changed: () => { this.voice.speak(this.picker.track); this.changed(); } }); globalThis.addEventListener?.('pagehide', () => this.lobby?.leave());
  }
  get on() { return !!this.lobby && this.joined; } get host() { return this.lobby?.role === 'host'; } get slot() { return this.lobby?.slot ?? 0; } get open() { return !!this.lobby?.open; }

  // ---- the list of public lobbies -------------------------------------------------------------------------------------------------------
  lobbies() { return PUBLIC.map((p) => ({ ...p, ...this.seen.get(p.code) })); }
  async look() {
    if (this.looking || this.on || now() - (this.looked ?? -99) < 3) return; this.looking = true; this.changed(); const L = this.scout ??= new Lobby({}); L.dead = false; let l = null; try { l = await L.browse(); } catch { /* no net */ } this.looked = now(); this.looking = false; if (l === null) this.problem = WHY[L.why] || WHY.down; for (const p of PUBLIC) this.seen.set(p.code, { n: 0 }); if (Array.isArray(l)) for (const f of l) if ((this.seen.get(f.code)?.n || 0) < f.n) this.seen.set(f.code, { n: f.n, map: f.map, mode: f.mode }); this.said?.(l === null ? this.problem : ''); this.changed();
  }
  #unlook() { this.scout?.leave(); this.scout = null; }

  // ---- in and out ---------------------------------------------------------------------------------------------------------------------------
  /** kind: 'match' (arg: 'war' or 'navy'), 'create' (arg: { map, mode }) or 'enter' (arg: a code). Resolves true once we are in, and know where the battle is. */
  async go(kind, arg, card) {
    this.leave(); this.#unlook(); this.problem = ''; this.mine = card; this.status = { match: 'Looking for a battle', create: 'Opening a lobby', enter: 'Knocking on the door' }[kind]; const first = kind === 'create' ? orders(arg.map, arg.mode, { fixed: true }) : firstBattle(kind === 'match' ? arg === 'navy' : PUBLIC.some((p) => p.code === arg && p.navy));
    const L = this.lobby = new Lobby({ role: () => { if (this.lobby === L) this.#role(); }, joined: (s) => this.peers.set(s, { slot: s, card: null, ready: false, clock: new Clock() }), left: (s) => this.#left(s), message: (s, m) => { try { if (this.lobby === L) this.#hear(s, m); } catch (e) { console.warn('odd message', m?.t, e); } }, bytes: (s, b) => { if (this.lobby === L) this.#bytes(s, b); }, others: () => this.crew.filter((s) => s !== this.slot), resting: () => this.game.phase === 'break' || !!this.game.battle?.quiet, card: () => ({ map: this.game.orders?.map || first.map, mode: this.game.orders?.mode || first.mode }),
      lost: () => { this.moving = true; this.game.hud.toast('The host has left. Finding a new one', { t: 6, ink: '#ffb08a' }); }, gone: () => { this.moving = false; if (this.joined) this.lost('Lost the connection to the others'); } });
    this.first = first; this.where = null; let r; try { r = await L[kind](kind === 'create' ? undefined : arg); } catch (e) { console.warn(e); r = 'blocked'; } if (this.lobby !== L) return false; if (r !== 'in') { this.problem = WHY[r] ?? WHY.blocked; this.leave(); return false; }
    if (!this.host) { this.status = 'Asking for the way'; const end = now() + 12; while (!this.where && !this.host && now() < end && this.lobby === L) await new Promise((f) => setTimeout(f, 40)); if (this.lobby !== L) return false; if (!this.where && !this.host) { this.problem = WHY.blocked; this.leave(); return false; } }
    this.orders = this.where || first; this.joined = true; this.tracks.clear(); if (this.host) this.#tellCrew(); this.talk(); this.changed(); return true;
  }
  leave() { const L = this.lobby; this.lobby = null; this.joined = this.live = this.moving = false; this.peers.clear(); this.crew = []; this.tracks.clear(); this.shots.length = 0; this.status = ''; this.waiter?.(null); this.waiter = null; this.voice.leave(); this.picker.close(); L?.leave(); }
  /** We are the host now, or somebody else is. */
  #role() {
    const L = this.lobby, B = this.game.battle; this.clock = new Clock(); if (L.role === 'guest') { this.peers.clear(); L.send(0, { t: 'who', card: this.mine, war: this.game.war.pack() }); if (this.joined) { this.tracks.clear(); if (B) B.host = false; } }
    else if (this.joined) { this.tracks.clear(); this.moving = false; this.game.slot = L.slot; this.waiter?.(null); this.waiter = null; if (B) { B.host = true; B.serial += 5000 * (1 + L.slot); this.game.hud.toast('You keep the books of this battle now', { t: 4 }); clearTimeout(this.sweep); this.sweep = setTimeout(() => { if (this.lobby !== L || !this.host || !this.game.battle) return; for (const s of [...this.game.battle.soldiers.values()]) if (s.human && s.id !== L.slot && !this.peers.has(s.id)) this.game.battle.leave(s.id); this.game.battle.fill(); }, 9000); } this.#tellCrew(); }
    this.changed();
  }
  #left(s) { this.peers.delete(s); this.tracks.delete('m' + s); this.voice.exit(s, false); this.game.depart(s); this.#tellCrew(); this.changed(); }
  /** Host: who is here. Everybody needs to know, for the voices and in case somebody has to take over. */
  #tellCrew() { const L = this.lobby; if (!L) return; this.crew = [L.slot, ...this.peers.keys()]; L.all({ t: 'crew', l: this.crew }); this.#voices(); }
  #voices() { for (const s of this.crew) if (s !== this.slot) this.voice.enter(s); for (const s of [...this.voice.folk.keys()]) if (!this.crew.includes(s)) this.voice.exit(s, this.moving); }

  // ---- messages that must arrive ------------------------------------------------------------------------------------------------------------------
  #hear(slot, m) {
    const L = this.lobby, G = this.game; if (m.t === 'k') { this.#introduce(slot, m); return; } if (m.t === 'war') { if (G.war.merge(m.l)) { G.war.save(); if (this.host) L.all({ t: 'war', l: G.war.pack() }, slot); } return; }
    if (this.host) {
      const p = this.peers.get(slot); if (!p) return; switch (m.t) {
        case 'who': p.card = m.card || {}; if (G.war.merge(m.war)) G.war.save(); L.send(slot, { t: 'where', o: G.orders || this.first }); L.send(slot, { t: 'war', l: G.war.pack() }); this.#tellCrew(); this.changed(); break;
        case 'state': p.wants = true; this.#answer(p); break;
        case 'ask': if (typeof m.n === 'string') { if (m.n === 'gear') p.card = m.a?.[0] || p.card; G.serve(slot, m.n, m.a); } break;
        case 'e': if (p.ready && m.e && typeof m.e === 'object') this.#judge(slot, m.e); break;
      } return;
    }
    switch (m.t) {
      case 'where': if (!this.joined) { this.where = m.o; break; } if (this.moving || G.orders?.seed === m.o.seed) { this.moving = false; if (G.battle && G.orders.seed === m.o.seed) this.state().then((s) => { if (s && !this.host) G.resume(s, this.slot); }); else G.next(m.o); } else G.next(m.o); break;
      case 'state': this.waiter?.(m); this.waiter = null; break; case 'crew': if (Array.isArray(m.l)) { this.crew = m.l.filter((s) => Number.isInteger(s) && s >= 0 && s < SEATS); this.#voices(); this.changed(); } break;
      case 'e': if (this.live && m.e) G.hear(m.e); break; case 'next': this.live = false; this.waiter?.(null); this.waiter = null; G.next(m.o); break; case 'rest': if (this.live && m.o) G.resting({ left: +m.left || 0, o: m.o, winner: m.winner }); break;
    }
  }
  /** Host: tells a newcomer how things stand, as soon as there is something to tell. From here on they hear everything that happens. */
  #answer(p) { const G = this.game, B = G.battle; if (!p.wants || !B || G.phase === 'load') return; p.wants = false; if (!B.get(p.slot)) G.arrive(p.slot, p.card); p.ready = true; this.lobby.send(p.slot, { t: 'state', o: G.orders, s: B.state(), rest: G.rest }); }
  /** Host: what a guest says they did. The numbers are looked up here, not taken from them. */
  #judge(slot, e) {
    const G = this.game, B = G.battle, s = B?.get(slot); if (!s) return; const W = typeof e.w === 'string' && spec(e.w); if (e.t === 'claim') { if (!W || W.blast || !Array.isArray(e.l) || !B.mayFire(s, e.w)) return; const p = this.peers.get(slot), rate = (W.rate || 2) * (W.burst ? 3 : 1); p.shots = Math.min(rate + 3, (p.shots ?? 4) + (now() - (p.shotAt ?? now())) * rate * 1.3); p.shotAt = now(); if (p.shots < 1) return; p.shots--; for (const h of e.l.slice(0, 8)) { if (!Array.isArray(h)) continue; const t = h[0] ? B.vehicles[h[1]] : B.get(h[1]); if (t && t !== s && Number.isFinite(h[2]) && t.pos.distanceTo(s.pos) < (W.range || 100) + 12) B.hit(slot, e.w, t, Math.max(0, h[2]), !!h[3], Number(h[4]) || 1); } return; }
    if (e.t === 'launch' && W && finite(e.pos, 3) && finite(e.vel, 3) && Number.isInteger(e.id) && B.mayFire(s, e.w)) { if (W.rate) { const p = this.peers.get(slot), last = p.shells ??= {}; if (now() - (last[e.w] ?? -99) < (W.wait ? W.wait - 1.5 : 0.7 / W.rate)) return; last[e.w] = now(); } else if (s.uses === 0) return; const q = { t: 'launch', id: e.id, who: slot, w: e.w, pos: e.pos, vel: e.vel, ...(Number.isInteger(e.target) && { target: e.target }) }; B.apply(q); G.show.on(q); this.#all({ t: 'e', e: q }, slot); return; }
    if (e.t === 'boom' && W && finite(e.pos, 3)) { const q = B.shots.find((x) => x.id === e.id && x.who === slot); if (q && q.w === e.w) B.boom({ id: e.id, who: slot, w: e.w, pos: e.pos, team: s.team, direct: typeof e.direct === 'string' || Number.isInteger(e.direct) ? e.direct : undefined }); return; }
    if (e.t === 'reload') { G.show.on({ t: 'reload', who: slot }); this.#all({ t: 'e', e: { t: 'reload', who: slot } }, slot); }
  }
  /** Two players want to be introduced, so that they can hear each other. The host passes it on and writes down who it came from, so nobody can pretend to be somebody else. */
  #introduce(from, m) { const L = this.lobby; if (this.host && m.to !== L.slot) { if (m.to !== from && this.peers.has(m.to) && JSON.stringify(m.d ?? 0).length < 16000) L.send(m.to, { t: 'k', s: from, d: m.d }); return; } const s = this.host ? from : m.s; if (Number.isInteger(s) && s >= 0 && s < SEATS && s !== L.slot) this.voice.hear(s, m.d); }
  #all(m, but) { const s = JSON.stringify(m); for (const p of this.peers.values()) if (p.ready && p.slot !== but) this.lobby.wires.get(p.slot)?.say(s); }

  // ---- what game.js needs of us --------------------------------------------------------------------------------------------------------------------------
  /** Something has happened on this machine. */
  pass(e) {
    const L = this.lobby; if (!L) return; if (e.t === 'next') { for (const p of this.peers.values()) p.ready = false; L.all(e); return; } if (e.t === 'rest') { this.#all(e); return; } if (e.local) return; if (e.t === 'shot') { if (this.shots.length < 90) this.shots.push(e); return; }
    if (!this.host) { if (['claim', 'launch', 'boom', 'reload'].includes(e.t)) L.send(0, { t: 'e', e }); return; } if (e.t === 'hurt' || e.t === 'dent') { const to = new Set([e.by]); if (e.t === 'hurt') to.add(e.who); else for (const id of this.game.battle.vehicles[e.v]?.seats || []) to.add(id); for (const id of to) if (this.peers.get(id)?.ready) L.send(id, { t: 'e', e }); return; } if (e.t === 'boom' && e.ask) return; this.#all({ t: 'e', e });
  }
  ask(n, args) { this.lobby?.send(0, { t: 'ask', n, a: args }); }
  cards() { return [...this.peers.values()].filter((p) => p.card).map((p) => ({ slot: p.slot, card: p.card })); }
  /** Guest: how does the battle stand? Resolves null if that has become pointless. */
  state() { this.waiter?.(null); this.live = true; const L = this.lobby; return new Promise((done) => { if (!L || this.host) { done(null); return; } this.waiter = done; L.send(0, { t: 'state' }); setTimeout(() => { if (this.waiter === done) { this.waiter = null; done(null); } }, 45000); }); }
  ready() { this.tracks.clear(); if (this.host) for (const p of this.peers.values()) this.#answer(p); else this.live = true; this.changed(); }
  news() { this.lobby?.all({ t: 'war', l: this.game.war.pack() }); }
  card(c) { this.mine = c; }
  /** What somebody who waits for enemies should know. */
  hint() { const L = this.lobby; if (!L) return ''; this.told = !this.told; return this.told ? this.crew.length > 1 ? 'Waiting for somebody on the other side' : 'You are the first one here. Look round while you wait' : L.open ? 'Others come in when they press PLAY' : `Friends can join with the code  ${L.code}`; }

  // ---- small and quick messages ---------------------------------------------------------------------------------------------------------------------------------
  #bytes(slot, b) {
    let m; try { m = unpack(b); } catch { return; } const B = this.game.battle; if (!B) return; const host = this.host, p = host ? this.peers.get(slot) : null; if (host ? m.kind !== POSE || !p?.ready : m.kind !== WORLD) return; const t = (p ? p.clock : this.clock).hear(m.ms / 1000), clock = p ? p.clock : this.clock;
    for (const o of m.things) switch (o.is) {
      case MAN: if (host) { o.id = slot; if (o.gunOn && !B.mayFire(B.get(slot), o.weapon)) o.weapon = B.get(slot)?.loadout.primary; } else this.#health(o); if (o.id !== this.slot) this.#track('m' + o.id, clock, t, o); break; case BOT: if (!host) { this.#health(o); this.#track('m' + o.id, clock, t, o); } break;
      case CAR: { const v = B.vehicles[o.id]; if (!v || (host ? v.driver !== slot : B.mineToMove(v))) break; if (!host && v.alive && o.hp > 0) v.hp = o.hp; this.#track('v' + o.id, clock, t, o); break; }
      case SHOT: { const s = B.get(host ? slot : o.who); if (!s || !ALL.includes(o.w) || !host && o.who === this.slot) break; if (host) { o.who = slot; if (!B.mayFire(s, o.w)) break; this.shots.push(o); } this.game.hear(o); break; }
      case RULES: if (!host) { if (Math.abs(B.left - o.left) > 0.4) B.left = o.left; B.hillLeft = o.hillLeft; o.take.forEach((k, i) => { if (B.zones[i]) B.zones[i].take = k; }); } break;
      case AIM: { const v = B.vehicles[o.v], s = B.get(slot); if (host && v && s?.seat?.v === v && v.gunOf(s.seat.i) === o.g) this.#track('a' + o.v + o.g, clock, t, o); break; }
    }
  }
  #track(k, clock, t, o) { let q = this.tracks.get(k); if (!q || q.clock !== clock) this.tracks.set(k, q = Object.assign(new Track(), { clock })); q.hear(t, o); q.seen = now(); }
  /** Guest: how everybody is doing, as the host sees it. Who is down is only ever told by an event. */
  #health(o) { const s = this.game.battle.get(o.id); if (!s?.alive || !o.hp) return; if (s === this.game.me && s.calm < 0.5) return; s.hp = s === this.game.me && Math.abs(s.hp - o.hp) < 4 ? s.hp : Math.max(1, o.hp); if (o.boost && !s.boost) s.boost = 1; if (!o.boost && s !== this.game.me) s.boost = 0; }
  /** Before the battle ticks: puts everybody else where they were a moment ago. */
  glide(dt) {
    const B = this.game.battle; if (!B) return; for (const [k, T] of this.tracks) {
      if (now() - T.seen > 5) { this.tracks.delete(k); continue; } const r = T.at(T.clock.now - LATE); if (!r) continue; const [p, q, f] = r; if (k[0] === 'm') this.#man(B, p, q, f, dt); else if (k[0] === 'a') { const v = B.vehicles[q.v], w = q.g === 'main' ? null : v.aims[q.g], y = swing(p.yaw, q.yaw, f), z = p.pitch + (q.pitch - p.pitch) * f; if (w) { w.yaw = y; w.pitch = z; } else { v.turret = y; v.barrel = z; } }
    }
    for (const v of B.vehicles) v.net ??= (d) => this.#car(B, v, d);
  }
  /** After the battle has ticked, and every vehicle is where it belongs: whoever sits in one, or stands in one, is put where it is on this screen. */
  board() {
    const B = this.game.battle; if (!B) return; for (const s of B.soldiers.values()) {
      const P = s.pose; if (!P || s === B.me || !s.alive) continue; if (s.seat) { s.seat.v.eye(s.seat.i, a); const d = a.sub(P.head); P.head.add(d); for (const h of P.hands) h.add(d); P.gun.p.add(d); continue; } const v = s.on, R = s.rides; if (!v || !R) continue;
      v.toWorld(R.head, P.head); P.headQuat.multiplyQuaternions(v.quat, R.headQuat); for (const i of [0, 1]) { v.toWorld(R.hands[i], P.hands[i]); P.quats[i].multiplyQuaternions(v.quat, R.quats[i]); } v.toWorld(R.gun.p, P.gun.p); P.gun.q.multiplyQuaternions(v.quat, R.gun.q); s.pos.copy(P.head); s.vel.copy(v.vel); a.set(0, 0, -1).applyQuaternion(P.headQuat); s.yaw = Math.atan2(a.x, a.z); s.pitch = Math.asin(clamp(a.y, -1, 1));
    }
  }
  #man(B, p, q, f, dt) {
    const s = B.get(q.id); if (!s || s === B.me || !s.alive || p.is !== q.is) return; if (B.host && !s.human) return; const from = p.head || p.pos, to = q.head || q.pos, on = q.on >= 0 && !s.seat ? B.vehicles[q.on] || null : null; if (from.distanceTo(to) > 6 || p.on !== q.on) f = p.on !== q.on || f >= 0.5 ? 1 : 0; s.on = on; if (!s.seat && !on) { a.copy(s.pos); s.pos.lerpVectors(from, to, f); if (dt > 0) { a.subVectors(s.pos, a).divideScalar(dt); if (a.lengthSq() < 900) s.vel.lerp(a, Math.min(1, dt * 10)); } } s.weapon = q.weapon || s.weapon; s.trigger = q.trigger; if (q.is === BOT) { s.yaw = swing(p.yaw, q.yaw, f); s.pitch = p.pitch + (q.pitch - p.pitch) * f; s.aiming = q.aiming; return; }
    s.pose ??= Object.assign(newPose(), { gunHand: 1, steady: false, grabs: [-1, -1], thing: null }); if (on) s.rides ??= Object.assign(newPose(), { grabs: [-1, -1] }); const P = on ? s.rides : s.pose, S = s.pose; P.head.lerpVectors(p.head, q.head, f); P.headQuat.slerpQuaternions(p.headQuat, q.headQuat, f); for (const i of [0, 1]) { P.hands[i].lerpVectors(p.hands[i], q.hands[i], f); P.quats[i].slerpQuaternions(p.quats[i], q.quats[i], f); for (const k of [0, 1, 2]) P.fingers[i][k] = p.fingers[i][k] + (q.fingers[i][k] - p.fingers[i][k]) * f; S.grabs[i] = q.grabs[i]; for (const k of [0, 1, 2]) S.fingers[i][k] = P.fingers[i][k]; } S.gunHand = q.gunHand; S.steady = q.steady; S.thing = q.thing; S.thingHand = q.thingHand; S.torch = q.torch; S.gun.on = q.gunOn; s.aiming = true; if (q.gunOn) { if (p.gunOn) { P.gun.p.lerpVectors(p.gunP, q.gunP, f); P.gun.q.slerpQuaternions(p.gunQ, q.gunQ, f); } else { P.gun.p.copy(q.gunP); P.gun.q.copy(q.gunQ); } } if (on) return; a.set(0, 0, -1).applyQuaternion(P.headQuat); s.yaw = Math.atan2(a.x, a.z); s.pitch = Math.asin(clamp(a.y, -1, 1));
  }
  #car(B, v, dt) {
    const T = this.tracks.get('v' + v.id), r = T?.at(T.clock.now - LATE); if (!r) { v.vel.multiplyScalar(Math.max(0, 1 - dt * 2)); return; } let [p, q, f, over, span] = r; const far = p.pos.distanceTo(q.pos); if (far > 12) f = 1; v.vel.lerpVectors(p.vel, q.vel, f); v.pos.lerpVectors(p.pos, q.pos, f); /* a curve through both places that also has the right speed at both ends, so that nothing moves in jerks */ if (span > 0 && span < 0.6 && f < 1 && Math.abs(far - (p.vel.length() + q.vel.length()) / 2 * span) < 0.6 + far * 0.4) { const g = f * f, h = g * f; v.pos.set(0, 0, 0).addScaledVector(p.pos, 2 * h - 3 * g + 1).addScaledVector(p.vel, (h - 2 * g + f) * span).addScaledVector(q.pos, 3 * g - 2 * h).addScaledVector(q.vel, (h - g) * span); } if (over) v.pos.addScaledVector(v.vel, Math.min(0.25, over)); v.yaw = swing(p.yaw, q.yaw, f); v.tilt.slerpQuaternions(p.tilt, q.tilt, f); v.lean = q.lean ? { p: (p.lean?.p ?? 0) + (q.lean.p - (p.lean?.p ?? 0)) * f, r: (p.lean?.r ?? 0) + (q.lean.r - (p.lean?.r ?? 0)) * f, y: 0 } : null; v.wheel = p.wheel + (q.wheel - p.wheel) * f; v.spin = q.spin; v.ground = q.ground; v.roll += v.speed * dt; v.high = v.pos.y - B.field.terrain.heightAt(v.pos.x, v.pos.z);
    const seat = (g) => { const i = v.spec.seats.findIndex((_, k) => v.gunOf(k) === g); return i < 0 ? null : v.seats[i]; }, mine = (g) => { const id = seat(g); return id !== null && (id === B.me?.id || B.host && !(id < SEATS && id === v.driver)); }; if (v.spec.turret && !mine('main')) { v.turret = swing(p.turret, q.turret, f); v.barrel = p.barrel + (q.barrel - p.barrel) * f; } v.aims.forEach((w, g) => { if (mine(g) || !q.aims[g]) return; w.yaw = swing(p.aims[g].yaw, q.aims[g].yaw, f); w.pitch = q.aims[g].pitch; }); v.settle();
  }
  #send(player) {
    const B = this.game.battle, me = B?.me, L = this.lobby; if (!B || !me || !player) return; const host = this.host, P = this.parcel.begin(host ? WORLD : POSE, performance.now()); this.n++;
    if (host) {
      if (![...this.peers.values()].some((p) => p.ready)) { this.shots.length = 0; return; } P.add(RULES, B); const many = B.soldiers.size > 26; for (const s of B.soldiers.values()) { if (!s.alive) continue; if (s.human) { if (s.pose) P.add(MAN, s, s.pose); } else if (!many || (s.id + this.n) % 2 === 0) P.add(BOT, s); } for (const v of B.vehicles) if (v.pos.y > -400 && (v.driver !== null || v.vel.lengthSq() > 0.01 || (v.id + this.n) % 14 === 0)) P.add(CAR, v);
    } else if (this.live) { if (me.alive) P.add(MAN, me, me.pose); const S = me.seat; if (S) { if (S.i === 0) P.add(CAR, S.v); else { const g = S.v.gunOf(S.i); if (g !== null && g !== 'pods') P.add(AIM, { v: S.v, g }); } } }
    for (const e of this.shots.splice(0)) P.add(SHOT, e); for (const b of P.done()) if (host) { for (const p of this.peers.values()) if (p.ready) L.wires.get(p.slot)?.throw(b); } else L.quick(b);
  }

  // ---- voices --------------------------------------------------------------------------------------------------------------------------------------------------------
  /** Our microphone is only open in a lobby, and only if we want it. In VR nobody could see the browser's question, so there it stays shut if the browser would ask. */
  async talk() { const M = this.picker; if (!settings.mic || !this.on) { M.close(); return false; } if (!M.track && this.inVR() && await M.may() !== 'granted') { M.why = 'ask'; this.changed(); return false; } const ok = await M.open(); if (!settings.mic || !this.on) M.close(); return ok; }
  get heard() { return !!this.picker.track; }
  async mic(yes, set) { set('mic', yes ? 1 : 0); if (!yes) this.picker.close(); else if (this.on) await this.talk(); else { this.picker.why = ''; const ok = await this.picker.open(); if (ok) this.picker.close(); } this.changed(); }
  silent() { return this.picker.why; }
  still(yes) { this.asleep = yes; }
  talking(id) { return id === this.slot ? 0 : this.voice.loud(id); }
  mute(id, yes) { this.voice.mute(id, yes); this.changed(); }
  crowd() { if (!this.on) return []; const B = this.game.battle; return [...this.crew].sort((p, q) => p - q).map((id) => { const s = B?.get(id); return { id, name: s?.name || this.peers.get(id)?.card?.name || 'Somebody', team: s?.team, me: id === this.slot, muted: this.voice.silenced(id), talking: this.voice.sign(id) === 1 }; }); }
  text() { const L = this.lobby; if (!L) return ''; const n = `${Math.max(1, this.crew.length)} / ${SEATS} players`; return this.moving ? 'Finding the others' : L.open ? `${PUBLIC.find((p) => p.code === L.code)?.name}   ·   ${n}` : `Lobby code  ${L.code}   ·   ${n}`; }

  /** Once a frame, whatever is on. talk: is the talk button down, or is there none? */
  update(dt, player, view, talk = true) {
    if (!this.lobby) return; this.lobby.tick(); if (!this.joined) return; this.picker.still(this.asleep || !talk); this.picker.tick(dt); const B = this.game.battle, me = B?.me, eye = view?.eye;
    this.voice.tick(dt, () => { if (!B || !eye) return null; const l = [[this.slot, eye]]; for (const id of this.crew) if (id !== this.slot) { const s = B.get(id); if (s) l.push([id, s.pos]); } return l; });
    for (const id of this.crew) { if (id === this.slot) continue; const s = B?.get(id), near = s?.alive && eye && me?.alive; this.voice.place(id, near ? s.pos : eye, near ? carries(eye.distanceTo(s.pos), s.team === me.team ? 0.35 : 0) : s && me && s.team !== me.team ? 0 : 0.5); }          // your own team is on the radio; the others you only hear when they are close
    if ((this.beat -= dt) <= 0) { this.beat = Math.max(0.01, this.beat + (this.host ? 1 / 15 : 1 / 20)); this.#send(player); }
  }
}
