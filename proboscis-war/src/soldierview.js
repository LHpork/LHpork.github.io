// The soldiers you see. Those close to you are whole monkeys; the rest of both armies is drawn in one go from a shape that was
// posed once. How a computer soldier holds itself is worked out here too, from nothing but where it is and where it looks.
import * as THREE from 'three';
import { Monkey } from './monkey.js';
import { geometry } from './ape.js';
import { BONES } from './limbs.js';
import { hatGeometry, vestGeometry } from './wardrobe.js';
import { Gun, gunShape, worn, thingShape, gunMaterial } from './gunsmith.js';
import { solidMaterial, PLAIN } from './surfaces.js';
import { spec } from './arsenal.js';
import { controlsOf, holdOn } from './cockpit.js';
import { someLook } from './cosmetics.js';
import { TEAMS } from './config.js';

const V = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z), Q = () => new THREE.Quaternion(), { sin, cos, PI, max, min, abs, hypot } = Math, UP = V(0, 1, 0), a = V(), b = V(), q = Q(), q2 = Q(), e = new THREE.Euler(0, 0, 0, 'YXZ'), m = new THREE.Matrix4(), ONE = V(1, 1, 1);
/** A body as it is handed to a Monkey: everything in the world. */
export const newPose = () => ({ head: V(), headQuat: Q(), hands: [V(), V()], quats: [Q(), Q()], fingers: [[0.2, 0.2, 0.2], [0.2, 0.2, 0.2]], gun: { on: false, p: V(), q: Q() }, holds: [null, null], bar: [{ p: V(), axis: V(), r: 0.02 }, { p: V(), axis: V(), r: 0.02 }], mine: [{}, {}] });
const controls = [];
/** Which hands hold what, for a player: worked out from a few numbers, so that they need not be sent. */
export function grasp(s, P) {
  P.holds[0] = P.holds[1] = null; if (s.seat && (P.grabs[0] >= 0 || P.grabs[1] >= 0)) { controlsOf(s.seat.v, s.seat.i, controls); for (const i of [0, 1]) { const c = controls[P.grabs[i]]; if (c) { holdOn(c, i, P.bar[i]); P.holds[i] = P.bar[i]; P.hands[i].copy(P.bar[i].p); } } }
  if (P.gun.on) { const W = spec(s.weapon), D = P.gunHand; P.holds[D] = Object.assign(P.mine[D], { id: W.hold, p: P.gun.p, q: P.gun.q, fore: false, slide: 0 }); if (P.steady) P.holds[1 - D] = Object.assign(P.mine[1 - D], { id: 'shotgun', p: P.gun.p, q: P.gun.q, fore: true, slide: 0 }); } return P;
}
/** How a soldier played by the computer, or one far away, holds itself. s: from battle.js; world: to put hands on the ground. */
export function strike(s, P, dt, world) {
  const F = P.state ??= { step: Math.random(), aim: 0, up: 0, fall: 0, last: V(), speed: 0 }, armed = !s.seat || s.seat.v.gunOf(s.seat.i) === null && s.seat.i > 0; if (F.last.distanceTo(s.pos) > 6) F.last.copy(s.pos); const run = dt > 0 ? hypot(s.pos.x - F.last.x, s.pos.z - F.last.z) / dt : 0; F.last.copy(s.pos); F.speed += (min(9, run) - F.speed) * min(1, dt * 9);
  const heading = s.yaw + PI, W = spec(s.weapon), pistol = W.kind === 'pistol', on = s.aiming || s.trigger ? 1 : 0; F.aim += (on - F.aim) * min(1, dt * (on ? 9 : 3)); const ready = F.aim; e.set(s.pitch * (0.35 + 0.65 * ready), heading, 0); P.headQuat.setFromEuler(e); P.head.copy(s.pos); for (const h of P.holds.keys()) P.holds[h] = null; P.gun.on = armed && s.alive; q.setFromAxisAngle(UP, heading);
  if (!s.alive) { F.fall = min(1, F.fall + dt * 2.2); const k = F.fall * F.fall, floor = world.terrain.heightAt(s.pos.x, s.pos.z); P.head.y += (floor + 0.16 - s.pos.y) * k; P.headQuat.premultiply(q2.setFromAxisAngle(a.set(cos(heading), 0, -sin(heading)), k * 1.35)); for (const i of [0, 1]) { P.hands[i].set((i ? 1 : -1) * 0.42, -0.12 + 0.3 * k, -0.2 + 0.35 * k).applyQuaternion(q).add(P.head); P.hands[i].y = max(floor + 0.05, P.hands[i].y); P.quats[i].copy(P.headQuat); P.fingers[i].fill(0.1); } return P; } F.fall = 0;
  if (s.seat) {
    const { v, i } = s.seat, cs = controlsOf(v, i, controls); if (cs.length) { for (const k of [0, 1]) { const c = cs.find((c) => c.hand === k) || cs.find((c) => c.hand < 0); if (c) { holdOn(c, k, P.bar[k]); P.holds[k] = P.bar[k]; P.hands[k].copy(P.bar[k].p); P.quats[k].copy(q); P.fingers[k].fill(1); } else { P.hands[k].set(k ? 0.2 : -0.2, -0.42, -0.24).applyQuaternion(q).add(P.head); P.quats[k].copy(q); P.fingers[k].fill(0.3); } } P.gun.on = false; return P; }
  }
  // two hands on the gun when there is somebody to shoot at; otherwise one hand runs, as these monkeys do
  const speed = F.speed, going = s.seat ? 0 : min(1, speed / 3) * (1 - ready); F.step = (F.step + dt * speed * 0.42) % 1; const w = F.step * PI * 2, hop = going * abs(sin(w)) * 0.12; P.head.y += hop + sin(performance.now() / 700 + s.id) * 0.008; const pitch = s.pitch * ready - 0.5 * going - (s.seat ? 0.9 : 0.22 * (1 - ready) * (1 - going)); e.set(pitch, heading + going * 0.25, 0); P.gun.q.setFromEuler(e);
  const g = P.gun.p, kick = (s.kick = max(0, (s.kick || 0) - dt * 8)) * 0.035; if (W.kind === 'launcher' && s.weapon !== 'm79') g.set(0.15, -0.13, -0.10); else if (pistol) g.set(0.11, -0.13 - 0.12 * (1 - ready), -0.44); else g.set(0.085 + 0.06 * going, -0.145 - 0.16 * (1 - ready), -0.25); g.z += kick; if (ready > 0.5) g.applyQuaternion(q2.setFromEuler(e.set(s.pitch, heading, 0))); else g.applyQuaternion(q); g.add(P.head);
  P.hands[1].copy(g); P.quats[1].copy(P.gun.q); P.fingers[1][0] = P.fingers[1][2] = 1; P.fingers[1][1] = s.trigger ? 1 : 0.4; P.holds[1] = Object.assign(P.mine[1], { id: W.hold, p: g, q: P.gun.q, fore: false, slide: 0 });
  if (W.fore && going < 0.5) { P.hands[0].set(0, 0, -0.27).applyQuaternion(P.gun.q).add(g); P.quats[0].copy(P.gun.q); P.fingers[0].fill(1); P.holds[0] = Object.assign(P.mine[0], { id: 'shotgun', p: g, q: P.gun.q, fore: true, slide: 0 }); }
  else if (going > 0.2) { const down = sin(w * 1) > 0, z = cos(w) * 0.42, floor = world.terrain.heightAt(s.pos.x, s.pos.z); P.hands[0].set(-0.27, 0, -0.08 - z).applyQuaternion(q).add(P.head); P.hands[0].y = down ? max(floor + 0.055, P.head.y - 1.02) : P.head.y - 0.62 + 0.18 * abs(sin(w)); e.set(-0.4, heading, 0); P.quats[0].setFromEuler(e); P.fingers[0].fill(0.05); }
  else { P.hands[0].set(-0.2, -0.38, -0.26).applyQuaternion(q).add(P.head); P.quats[0].copy(q); P.fingers[0].fill(0.25); }
  return P;
}

// ---- those far away -----------------------------------------------------------------------------------------------
const flat = (list) => { let n = 0, c = 0; for (const o of list) { n += o.pos.length / 3; c += o.idx.length; } const g = new THREE.BufferGeometry(), P = new Float32Array(n * 3), N = new Int8Array(n * 4), T = new Uint8Array(n * 4), I = new Uint16Array(c); let p = 0, k = 0; for (const o of list) { P.set(o.pos, p * 3); N.set(o.nor, p * 4); T.set(o.tint, p * 4); for (const i of o.idx) I[k++] = i + p; p += o.pos.length / 3; } g.setAttribute('position', new THREE.BufferAttribute(P, 3)); g.setAttribute('normal', new THREE.BufferAttribute(N, 4, true)); g.setAttribute('uv', new THREE.BufferAttribute(new Float32Array(n * 2), 2)); g.setAttribute('aTint', new THREE.BufferAttribute(T, 4, true)); g.setIndex(new THREE.BufferAttribute(I, 1)); g.boundingSphere = new THREE.Sphere(V(0, -0.2, 0), 1.2); return g; };
const root = (c) => [Math.sqrt(min(1, c.r)) * 255, Math.sqrt(min(1, c.g)) * 255, Math.sqrt(min(1, c.b)) * 255, PLAIN], C = (h) => new THREE.Color(h);
/** A soldier of a team as one plain shape: 0 between the eyes, looking along -z. aim: gun up, or running with it. */
function statue(team, aim) {
  const M = new Monkey({ hat: 'helmet', vest: 'rig' }, { team }), P = newPose(), s = { id: 0, pos: V(0, 0, 0), yaw: PI, pitch: 0, weapon: 'm4', alive: true, trigger: 0, aiming: aim }, ground = { terrain: { heightAt: () => -0.86 } }; strike(s, P, 0, ground); P.state.aim = aim ? 1 : 0; P.state.speed = aim ? 0 : 4; P.state.step = 0.1; strike(s, P, 1e-4, ground); P.state.speed = aim ? 0 : 4; strike(s, P, 1e-4, ground); M.detail(2); for (let i = 0; i < 30; i++) M.update(P.head, P.headQuat, P.hands, P.quats, P.fingers, 1 / 30, { holds: P.holds });
  const B = M.bones.boneMatrices, g = geometry(2).skin, A = g.attributes, n = A.position.count, out = { pos: new Float32Array(n * 3), nor: new Int8Array(n * 4), tint: new Uint8Array(n * 4), idx: g.index.array }, coat = [C('#94401d'), C('#cf9d6c'), C('#eaddc2'), C('#aca296')], face = root(C('#8f4631')), hand = root(C('#5a4d45')), col = C('#000'), full = BONES * 16;
  for (let i = 0; i < n; i++) { a.fromBufferAttribute(A.position, i); const x = a.x, y = a.y, z = a.z, no = [A.normal.getX(i), A.normal.getY(i), A.normal.getZ(i)], bone = A.skinIndex.getX(i); let px = 0, py = 0, pz = 0, nx = 0, ny = 0, nz = 0; for (let k = 0; k < 4; k++) { const w = A.skinWeight.getComponent(i, k), o = A.skinIndex.getComponent(i, k) * 16; if (!w || o >= full) continue; px += w * (B[o] * x + B[o + 4] * y + B[o + 8] * z + B[o + 12]); py += w * (B[o + 1] * x + B[o + 5] * y + B[o + 9] * z + B[o + 13]); pz += w * (B[o + 2] * x + B[o + 6] * y + B[o + 10] * z + B[o + 14]); nx += w * (B[o] * no[0] + B[o + 4] * no[1] + B[o + 8] * no[2]); ny += w * (B[o + 1] * no[0] + B[o + 5] * no[1] + B[o + 9] * no[2]); nz += w * (B[o + 2] * no[0] + B[o + 6] * no[1] + B[o + 10] * no[2]); }
    out.pos.set([px, py, pz], i * 3); const l = hypot(nx, ny, nz) || 1; out.nor.set([nx / l * 127, ny / l * 127, nz / l * 127, 0], i * 4); let t; if (A.aBare.getX(i) > 0.4) t = hand; else if (bone >= 3 && bone <= 10 && z < 0.012 && abs(x) < 0.048 && y < 0.024) t = face; else { col.setRGB(0, 0, 0); for (let k = 0; k < 4; k++) { const w = A.aKind.getComponent(i, k), c = coat[k]; col.r += c.r * w * 0.8; col.g += c.g * w * 0.8; col.b += c.b * w * 0.8; } t = root(col); } out.tint.set(t, i * 4); }
  const worn = (geo, mat, colour) => { const p = geo.attributes.position, nn = geo.attributes.normal, c = geo.attributes.color, T = geo.attributes.aTint, k = p.count, o = { pos: new Float32Array(k * 3), nor: new Int8Array(k * 4), tint: new Uint8Array(k * 4), idx: geo.index.array }; for (let i = 0; i < k; i++) { a.fromBufferAttribute(p, i).applyMatrix4(mat); o.pos.set([a.x, a.y, a.z], i * 3); b.fromBufferAttribute(nn, i).transformDirection(mat); o.nor.set([b.x * 127, b.y * 127, b.z * 127, 0], i * 4); o.tint.set(colour || root(c ? col.setRGB(c.getX(i), c.getY(i), c.getZ(i)) : T.getW(i) > 0.9 ? C('#50552f') : C('#33352f')), i * 4); } return o; }; for (const o of [M.head, M.torso]) o.updateMatrix();
  const all = flat([out, worn(hatGeometry('helmet', true, team), M.head.matrix), worn(vestGeometry('rig', true, team), M.torso.matrix), worn(simple(), m.compose(P.gun.p, P.gun.q, ONE), root(C('#34372a')))]); M.dispose(); return all;
}
const simple = () => { const g = new THREE.BoxGeometry(0.036, 0.06, 0.3).translate(0, 0.02, -0.05), h = new THREE.BoxGeometry(0.03, 0.03, 0.3).translate(0, 0.024, -0.33), k = new THREE.BoxGeometry(0.03, 0.09, 0.16).translate(0, 0.0, 0.17); const p = [], n = [], i = []; for (const o of [g, h, k]) { const f = p.length / 3; p.push(...o.attributes.position.array); n.push(...o.attributes.normal.array); for (const x of o.index.array) i.push(x + f); } const r = new THREE.BufferGeometry(); r.setAttribute('position', new THREE.Float32BufferAttribute(p, 3)); r.setAttribute('normal', new THREE.Float32BufferAttribute(n, 3)); r.setAttribute('color', new THREE.Float32BufferAttribute(new Float32Array(p.length), 3)); r.setIndex(i); return r; };
let statues = null, crowdMat = null;

// ---- names ------------------------------------------------------------------------------------------------------
/** A mark and a name over the heads of your own side, all in one draw. */
class Tags {
  constructor(most = 40) {
    this.rows = 32; const c = this.canvas = document.createElement('canvas'); c.width = 256; c.height = this.rows * 32; this.x = c.getContext('2d'); this.map = new THREE.CanvasTexture(c); this.map.colorSpace = THREE.SRGBColorSpace; this.names = new Map(); const g = this.geo = new THREE.InstancedBufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(new Float32Array([-0.5, 0, 0, 0.5, 0, 0, 0.5, 1, 0, -0.5, 1, 0]), 3)); g.setIndex([0, 1, 2, 0, 2, 3]); this.at = new THREE.InstancedBufferAttribute(new Float32Array(most * 4), 4); this.row = new THREE.InstancedBufferAttribute(new Float32Array(most * 2), 2); g.setAttribute('aAt', this.at); g.setAttribute('aRow', this.row); g.instanceCount = 0; this.most = most;
    const mat = new THREE.ShaderMaterial({ transparent: true, depthWrite: false, depthTest: true, uniforms: { map: { value: this.map }, uRows: { value: this.rows } }, vertexShader: 'attribute vec4 aAt; attribute vec2 aRow; uniform float uRows; varying vec2 vUv; varying float vA; void main() { vec4 c = viewMatrix * vec4(aAt.xyz, 1.); float far = length(c.xyz), k = max(1., far / 9.) * .115 * aAt.w; c.xy += position.xy * vec2(8., 1.) * k; vUv = vec2(position.x + .5, 1. - (aRow.x + 1. - position.y) / uRows); vA = aRow.y; gl_Position = projectionMatrix * c; }', fragmentShader: 'uniform sampler2D map; varying vec2 vUv; varying float vA; void main() { gl_FragColor = texture2D(map, vUv); gl_FragColor.a *= vA; if (gl_FragColor.a < .03) discard; \n#include <colorspace_fragment>\n}' });
    this.mesh = new THREE.Mesh(g, mat); this.mesh.frustumCulled = false; this.mesh.renderOrder = 12;
  }
  /** Which row of the picture holds this text. */
  rowOf(id, text, colour) { let r = this.names.get(id); if (r && r.text === text && r.colour === colour) return r.row; const row = r ? r.row : this.free(); this.names.set(id, { row, text, colour }); const { x } = this, y = row * 32; x.clearRect(0, y, 256, 32); x.font = '700 21px "Arial Rounded MT Bold", Arial, sans-serif'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.lineWidth = 5; x.strokeStyle = 'rgba(8,10,8,.85)'; x.lineJoin = 'round'; x.strokeText(text, 128, 17, 246); x.fillStyle = colour; x.fillText(text, 128, 17, 246); this.map.needsUpdate = true; return row; }
  free() { const used = new Set([...this.names.values()].map((r) => r.row)); for (let i = 0; i < this.rows; i++) if (!used.has(i)) return i; const [k, r] = this.names.entries().next().value; this.names.delete(k); return r.row; }
  begin() { this.n = 0; }
  put(p, up, id, text, colour, alpha, size = 1) { if (this.n >= this.most) return; const i = this.n++; this.at.setXYZW(i, p.x, p.y + up, p.z, size); this.row.setXY(i, this.rowOf(id, text, colour), alpha); }
  end() { this.geo.instanceCount = this.n; this.at.needsUpdate = this.row.needsUpdate = true; }
}

// ---- all of them ----------------------------------------------------------------------------------------------------
export class SoldierView {
  /** level: 0 to 2. */
  constructor(scene, level) {
    this.scene = scene; this.group = new THREE.Group(); scene.add(this.group); this.pool = []; this.poses = new Map(); this.sort = 0; this.setLevel(level); crowdMat ??= solidMaterial({ instanced: true }); statues ??= [0, 1].map((t) => [statue(t, true), statue(t, false)]);
    this.crowd = statues.map((l) => l.map((g) => { const o = new THREE.InstancedMesh(g, crowdMat, 34); o.frustumCulled = false; o.count = 0; o.castShadow = true; this.group.add(o); return o; })); this.tags = new Tags(); this.group.add(this.tags.mesh);
  }
  setLevel(level) { this.level = level; this.most = [4, 7, 11][level]; this.near = [16, 26, 40][level]; }
  poseOf(s) { let P = this.poses.get(s.id); if (!P) this.poses.set(s.id, P = newPose()); return P; }
  /** eye and look: where you are and which way you look. mine: your own id. talking(id): loudness and sign beside the name. */
  update(dt, battle, eye, look, { mine = -1, team = -1, talking = null } = {}) {
    const { world } = battle; for (const id of this.poses.keys()) if (!battle.get(id)) this.poses.delete(id); const list = [];
    for (const s of battle.soldiers.values()) { if (s.id === mine) continue; const P = this.poseOf(s); if (s.pos.y < -40) { P.far = 1e9; continue; } if (s.pose && s.alive) this.copy(s, P); else strike(s, P, dt, world); if (!s.alive) { P.gone = (P.gone || 0) + dt; if (P.gone > 2.6) { P.far = 1e9; continue; } } else P.gone = 0; P.far = P.head.distanceTo(eye); a.copy(P.head).sub(eye); P.front = a.dot(look) > -1.2 - P.far * 0.1; list.push([P.far * (P.front ? 1 : 3) * (P.avatar ? 0.85 : 1), s, P]); }
    list.sort((x, y) => x[0] - y[0]); const chosen = new Set(); for (const [far, s, P] of list) { if (chosen.size >= this.most || far > this.near) break; chosen.add(s); void P; }
    for (const A of this.pool) if (A.s && (!chosen.has(A.s) || battle.get(A.s.id) !== A.s)) this.release(A); const n = [[0, 0], [0, 0]]; this.tags.begin();
    for (const [, s, P] of list) {
      if (chosen.has(s)) this.show(s, P, dt, eye, battle, talking); else { const run = !s.seat && !s.aiming && !s.trigger && P.state?.speed > 1.2 ? 1 : 0, C = this.crowd[s.team][run], i = n[s.team][run]++; if (i < 34) { q.setFromAxisAngle(UP, s.yaw + PI); if (!s.alive) q.copy(P.headQuat); a.copy(P.head); C.setMatrixAt(i, m.compose(a, q, ONE)); } }
      if (s.team === team && s.alive && P.far < 160 && !(s.seat && s.seat.v.driver === mine)) { const talk = talking?.(s.id) || 0, close = P.far < 24 || talk > 0; this.tags.put(P.head, 0.24, close ? 'n' + s.id : 'mark' + team, close ? (talk > 0 ? '♪ ' : '') + s.name : '▼', TEAMS[team].light, close ? 1 : 0.75, close ? 1 : 0.8); } else if (s.human && s.alive && P.far < 14) this.tags.put(P.head, 0.24, 'n' + s.id, s.name, TEAMS[s.team].light, 1);
    }
    this.tags.end(); this.crowd.forEach((l, t) => l.forEach((C, r) => { C.count = min(34, n[t][r]); C.visible = C.count > 0; C.instanceMatrix.needsUpdate = true; }));
  }
  /** A player's body, as their headset sent it. */
  copy(s, P) { const R = s.pose; P.head.copy(R.head); P.headQuat.copy(R.headQuat); P.gunHand = R.gunHand; P.steady = R.steady; (P.grabs ??= [-1, -1])[0] = R.grabs[0]; P.grabs[1] = R.grabs[1]; for (const i of [0, 1]) { P.hands[i].copy(R.hands[i]); P.quats[i].copy(R.quats[i]); for (const k of [0, 1, 2]) P.fingers[i][k] = R.fingers[i][k]; } P.gun.on = R.gun.on; P.gun.p.copy(R.gun.p); P.gun.q.copy(R.gun.q); P.thing = R.thing || null; P.thingHand = R.thingHand; grasp(s, P); }
  show(s, P, dt, eye, battle, talking) {
    let A = P.avatar; if (!A) { A = this.pool.find((x) => !x.s); if (!A) { A = { monkey: new Monkey({}, { team: 0 }), gun: new Gun('m4'), spare: new THREE.Mesh(undefined, gunMaterial()), thing: new THREE.Mesh(undefined, gunMaterial()), s: null }; A.spare.visible = A.thing.visible = false; this.pool.push(A); this.group.add(A.monkey.group, A.gun.group, A.spare, A.thing); for (const o of [A.monkey.skin, A.monkey.vest, A.monkey.hat, A.gun.body]) o.castShadow = true; } A.s = s; A.P = P; P.avatar = A; A.monkey.group.visible = true; A.fresh = true; }
    const M = A.monkey, look = s.look || (s.own ??= someLook(s.id * 7 + battle.id)), key = JSON.stringify(look); if (A.key !== key) { A.key = key; M.setLook(look); } M.setTeam(s.team); M.detail(P.far < 4.5 ? 0 : P.far < 13 ? 1 : 2); M.fur.visible = P.far < 20; M.face.visible = M.look.face !== 'none' && P.far < 22; if (A.fresh) { A.fresh = false; M.yaw = null; M.last = null; for (const x of M.arms) x.kind = 'none'; }
    if (talking) M.speak(talking(s.id)); M.update(P.head, P.headQuat, P.hands, P.quats, P.fingers, dt, { holds: P.holds, world: P.far < 8 ? battle.world : null, eye }); const G = A.gun; G.group.visible = P.gun.on || s.alive && !s.seat; if (!P.gun.on && G.group.visible) { G.set(s.weapon); G.hang(P.head, M.yaw, P.gunHand === 0 ? -1 : 1); G.update(dt); } if (P.gun.on) { G.set(s.weapon); G.group.position.copy(P.gun.p); G.group.quaternion.copy(P.gun.q); if (s.shot) { s.shot = false; G.fired(); s.kick = 1; } G.update(dt); }
    // the gun that is not in use hangs where it belongs, and whatever is in the other hand is to be seen as well
    const L = s.loadout, other = L && (s.weapon === L.primary ? L.pistol : L.primary), S = A.spare, T = A.thing; S.visible = !!other && s.alive && !s.seat && P.far < 22; if (S.visible) { S.geometry = gunShape(other).whole; worn(other, S, P.head, M.yaw, P.gunHand === 0 ? -1 : 1); } T.visible = !!P.thing && s.alive; if (T.visible) { const h = P.thingHand ?? 1 - P.gunHand; T.geometry = thingShape(P.thing); T.quaternion.copy(P.quats[h]); T.position.set(0, 0, -0.05).applyQuaternion(P.quats[h]).add(P.hands[h]); }
  }
  /** Where the muzzle of a soldier's gun is just now, for flashes. Null if it is not drawn whole. */
  mouth(s, out) { const A = this.poses.get(s.id)?.avatar; return A?.gun.group.visible ? A.gun.mouth(out) : null; }
  release(A) { if (A.P) A.P.avatar = null; A.s = A.P = null; A.monkey.group.visible = A.gun.group.visible = A.spare.visible = A.thing.visible = false; }
  clear() { for (const A of this.pool) this.release(A); this.poses.clear(); for (const l of this.crowd) for (const C of l) C.count = 0; this.tags.names.clear(); this.tags.begin(); this.tags.end(); }
  dispose() { this.clear(); for (const A of this.pool) A.monkey.dispose(); this.group.removeFromParent(); }
}
