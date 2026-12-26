// The small, quick messages of a battle, packed into bytes: where everybody is, how they hold themselves, and every bolt. They may get
// lost or arrive twice; the next one makes up for it. A message is a time and then a list of things, each of which can be read by itself,
// so a big world is simply cut into several messages.
import { Vector3, Quaternion } from 'three';
import { ALL } from './arsenal.js';

export const POSE = 1, WORLD = 2, MOST = 1150;                    // bytes in one message: more would be cut up on the way
export const BOT = 1, MAN = 2, CAR = 3, SHOT = 4, RULES = 5, AIM = 6;
const { round, max, min, PI } = Math, clamp = (n, lo, hi) => min(hi, max(lo, n)), TURN = 10430, half = (a) => a / PI * 127;
class Pack {
  constructor(size = 65536) { this.b = new Uint8Array(size); this.v = new DataView(this.b.buffer); this.o = 0; }
  u8(n) { this.v.setUint8(this.o++, clamp(round(n), 0, 255)); } i8(n) { this.v.setInt8(this.o++, clamp(round(n), -127, 127)); } u16(n) { this.v.setUint16(this.o, clamp(round(n), 0, 65535)); this.o += 2; } i16(n) { this.v.setInt16(this.o, clamp(round(n), -32768, 32767)); this.o += 2; } u32(n) { this.v.setUint32(this.o, n >>> 0); this.o += 4; }
  /** A place, to the centimetre, or to the millimetre for things right in front of your eyes. */
  at(p) { this.i16(p.x * 100); this.i16(p.y * 100); this.i16(p.z * 100); } fine(p) { for (const a of [p.x, p.y, p.z]) { const n = clamp(round(a * 1000), -8388607, 8388607) + 8388608; this.v.setUint8(this.o++, n >> 16); this.v.setUint16(this.o, n & 65535); this.o += 2; } }
  near(p, o) { this.i16((p.x - o.x) * 4000); this.i16((p.y - o.y) * 4000); this.i16((p.z - o.z) * 4000); }
  angle(a) { this.i16(Math.atan2(Math.sin(a), Math.cos(a)) * TURN); }
  /** A rotation in four bytes: the biggest part is left out and worked out again from the other three. */
  turn(q) { const c = [q.x, q.y, q.z, q.w]; let m = 0; for (let i = 1; i < 4; i++) if (Math.abs(c[i]) > Math.abs(c[m])) m = i; const s = c[m] < 0 ? -1 : 1; let n = m; for (let i = 0; i < 4; i++) if (i !== m) n = n * 1024 + clamp(round((c[i] * s * Math.SQRT1_2 * 2 + 1) * 511.5), 0, 1023); this.u32(n); }
}
class Unpack {
  constructor(buf) { this.v = new DataView(buf.buffer || buf, buf.byteOffset || 0, buf.byteLength); this.o = 0; }
  get more() { return this.o < this.v.byteLength; }
  u8() { return this.v.getUint8(this.o++); } i8() { return this.v.getInt8(this.o++); } u16() { this.o += 2; return this.v.getUint16(this.o - 2); } i16() { this.o += 2; return this.v.getInt16(this.o - 2); } u32() { this.o += 4; return this.v.getUint32(this.o - 4); }
  at() { return new Vector3(this.i16() / 100, this.i16() / 100, this.i16() / 100); } fine() { const n = () => (this.u8() * 65536 + this.u16() - 8388608) / 1000; return new Vector3(n(), n(), n()); } near(o) { return new Vector3(this.i16(), this.i16(), this.i16()).divideScalar(4000).add(o); }
  angle() { return this.i16() / TURN; }
  turn() { const n = this.u32(), m = n >>> 30, p = [(n >>> 20) & 1023, (n >>> 10) & 1023, n & 1023].map((k) => (k / 511.5 - 1) * Math.SQRT1_2); let k = 0; const c = [0, 0, 0, 0]; for (let i = 0; i < 4; i++) if (i !== m) c[i] = p[k++]; c[m] = Math.sqrt(max(0, 1 - c[0] ** 2 - c[1] ** 2 - c[2] ** 2)); return new Quaternion(...c); }
}

// ---- things ---------------------------------------------------------------------------------------------------------------------
/** s: a Soldier. */
function putBot(p, s) { p.u8(BOT); p.u8(s.id); p.u8((s.aiming ? 1 : 0) | (s.trigger ? 2 : 0) | (s.boost > 0 ? 4 : 0) | (s.guard > 0 ? 8 : 0)); p.u8(s.hp); p.u8(ALL.indexOf(s.weapon)); p.at(s.pos); p.angle(s.yaw); p.i8(half(s.pitch)); }
function getBot(p) { const id = p.u8(), f = p.u8(); return { is: BOT, id, aiming: !!(f & 1), trigger: f & 2 ? 1 : 0, boost: !!(f & 4), guard: !!(f & 8), hp: p.u8(), weapon: ALL[p.u8()], pos: p.at(), yaw: p.angle(), pitch: p.i8() / 127 * PI }; }
/** A player, with both hands. P: the pose from player.js. */
// Whoever stands in a vehicle is told in the vehicle's own terms: then they stand still in it on every screen, however late it is there.
const own = { head: new Vector3(), headQuat: new Quaternion(), hands: [new Vector3(), new Vector3()], quats: [new Quaternion(), new Quaternion()], gun: { on: false, p: new Vector3(), q: new Quaternion() } };
function aboard(v, P) { v.toLocal(P.head, own.head); own.headQuat.multiplyQuaternions(v.inv, P.headQuat); for (const i of [0, 1]) { v.toLocal(P.hands[i], own.hands[i]); own.quats[i].multiplyQuaternions(v.inv, P.quats[i]); } own.gun.on = P.gun.on; if (P.gun.on) { v.toLocal(P.gun.p, own.gun.p); own.gun.q.multiplyQuaternions(v.inv, P.gun.q); } return Object.assign(own, { fingers: P.fingers, grabs: P.grabs, gunHand: P.gunHand, steady: P.steady, torch: P.torch, thing: P.thing, thingHand: P.thingHand }); }
function putMan(p, s, P) {
  const v = !s.seat && s.on || null; if (v) P = aboard(v, P);
  p.u8(MAN); p.u8(s.id); p.u8((s.trigger ? 1 : 0) | (P.gun.on ? 2 : 0) | (P.gunHand ? 4 : 0) | (P.steady ? 8 : 0) | (s.boost > 0 ? 16 : 0) | (s.guard > 0 ? 32 : 0) | (P.torch ? 64 : 0) | (v ? 128 : 0)); if (v) p.u8(v.id); p.u8(s.hp); p.u8(ALL.indexOf(s.weapon)); p.fine(P.head); p.turn(P.headQuat); for (const i of [0, 1]) { p.near(P.hands[i], P.head); p.turn(P.quats[i]); for (const f of P.fingers[i]) p.u8(f * 255); p.i8(P.grabs[i]); } if (P.gun.on) { p.near(P.gun.p, P.head); p.turn(P.gun.q); } p.u8(P.thing ? ALL.indexOf(P.thing.id || P.thing) + 1 + (P.thingHand ? 128 : 0) : 0);
}
function getMan(p) {
  const id = p.u8(), f = p.u8(), s = { is: MAN, id, trigger: f & 1, gunOn: !!(f & 2), gunHand: f & 4 ? 1 : 0, steady: !!(f & 8), boost: !!(f & 16), guard: !!(f & 32), torch: !!(f & 64), on: f & 128 ? p.u8() : -1, hp: p.u8(), weapon: ALL[p.u8()], head: p.fine(), headQuat: p.turn(), hands: [], quats: [], fingers: [], grabs: [] }; for (const i of [0, 1]) { s.hands[i] = p.near(s.head); s.quats[i] = p.turn(); s.fingers[i] = [p.u8() / 255, p.u8() / 255, p.u8() / 255]; s.grabs[i] = p.i8(); } if (s.gunOn) { s.gunP = p.near(s.head); s.gunQ = p.turn(); } const t = p.u8(); s.thing = t ? ALL[(t & 127) - 1] : null; s.thingHand = t & 128 ? 1 : 0; return s;
}
function putCar(p, v) { const L = v.lean; p.u8(CAR); p.u8(v.id); p.u8((v.ground ? 1 : 0) | (L ? 2 : 0)); p.u16(max(0, v.hp)); p.fine(v.pos); p.angle(v.yaw); p.turn(v.tilt); p.i16(v.vel.x * 100); p.i16(v.vel.y * 100); p.i16(v.vel.z * 100); if (L) { p.i8(L.p * 340); p.i8(L.r * 340); } p.angle(v.turret); p.i16(v.barrel * TURN); p.i8(v.wheel * 127); p.u8(v.spin * 255); p.u8(v.aims.length); for (const w of v.aims) { p.angle(w.yaw); p.i16(w.pitch * TURN); } }
function getCar(p) { const id = p.u8(), f = p.u8(), v = { is: CAR, id, ground: !!(f & 1), hp: p.u16(), pos: p.fine(), yaw: p.angle(), tilt: p.turn(), vel: p.at() }; if (f & 2) v.lean = { p: p.i8() / 340, r: p.i8() / 340, y: 0 }; v.turret = p.angle(); v.barrel = p.angle(); v.wheel = p.i8() / 127; v.spin = p.u8() / 255; v.aims = []; for (let n = p.u8(); n > 0; n--) v.aims.push({ yaw: p.angle(), pitch: p.angle() }); return v; }
/** A bolt. hit: 0 something solid or nothing, 1 a soldier. */
function putShot(p, e) { p.u8(SHOT); p.u8(e.who); p.u8(ALL.indexOf(e.w)); p.u8(e.what && !e.what.spec && e.what.hp !== undefined ? 1 : 0); for (const l of [e.from, e.to]) for (const x of l) p.i16(x * 50); }
function getShot(p) { const e = { is: SHOT, t: 'shot', who: p.u8(), w: ALL[p.u8()] }; if (p.u8() === 1) e.what = { hp: 1 }; const l = () => [p.i16() / 50, p.i16() / 50, p.i16() / 50]; e.from = l(); e.to = l(); return e; }
/** How the battle stands: time, and who is taking what. */
function putRules(p, B) { p.u8(RULES); p.u16(B.left * 10); p.u16(max(0, B.hillLeft || 0) * 10); p.u8(B.zones.length); for (const z of B.zones) p.i8(z.take * 127); }
function getRules(p) { const r = { is: RULES, left: p.u16() / 10, hillLeft: p.u16() / 10, take: [] }; for (let n = p.u8(); n > 0; n--) r.take.push(p.i8() / 127); return r; }
/** Where somebody points the gun of a vehicle they ride in. g: number of the gun, or 'main'. */
function putAim(p, o) { p.u8(AIM); p.u8(o.v.id); p.u8(o.g === 'main' ? 255 : o.g); p.angle(o.g === 'main' ? o.v.turret : o.v.aims[o.g].yaw); p.i16((o.g === 'main' ? o.v.barrel : o.v.aims[o.g].pitch) * TURN); }
function getAim(p) { const v = p.u8(), g = p.u8(); return { is: AIM, v, g: g === 255 ? 'main' : g, yaw: p.angle(), pitch: p.angle() }; }

const PUT = { [BOT]: putBot, [MAN]: putMan, [CAR]: putCar, [SHOT]: putShot, [RULES]: putRules, [AIM]: putAim }, GET = { [BOT]: getBot, [MAN]: getMan, [CAR]: getCar, [SHOT]: getShot, [RULES]: getRules, [AIM]: getAim };
/** Packs things into as few messages as it takes. add(what, ...), then done(): a list of byte arrays. */
export class Parcel {
  constructor() { this.p = new Pack(); this.out = []; }
  begin(kind, ms) { this.kind = kind; this.ms = ms; this.out = []; this.#open(); return this; }
  #open() { const p = this.p; p.o = 0; p.u8(this.kind); p.u32(this.ms); }
  add(is, ...what) { const p = this.p, from = p.o; PUT[is](p, ...what); if (p.o > MOST && from > 5) { const one = p.b.slice(from, p.o); this.out.push(p.b.slice(0, from)); this.#open(); p.b.set(one, p.o); p.o += one.length; } }
  done() { if (this.p.o > 5) this.out.push(this.p.b.slice(0, this.p.o)); return this.out; }
}
/** Reads a message. Throws on anything malformed. */
export function unpack(buf) { const p = new Unpack(buf), kind = p.u8(), ms = p.u32(), things = []; if (kind !== POSE && kind !== WORLD) throw new Error('unknown message'); while (p.more) { const get = GET[p.u8()]; if (!get) throw new Error('unknown thing'); things.push(get(p)); } return { kind, ms, things }; }
