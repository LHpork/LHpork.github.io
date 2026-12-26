// Draws the vehicles: hull, turret, guns and rotor where fleet.js says they are, all the wheels of a kind in one go, and the
// controls when you are near enough to see them. Paint, camouflage and damage are numbers of the material.
import * as THREE from 'three';
import { shapes, fittings } from './garage.js';
import { solidMaterial } from './surfaces.js';
import { controlsOf, LEAN } from './cockpit.js';
import { paintOf } from './cosmetics.js';
import { TEAMS } from './config.js';

const V = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z), { PI } = Math, C = (h) => new THREE.Color(h), a = V(), q = new THREE.Quaternion(), q2 = new THREE.Quaternion(), m = new THREE.Matrix4(), UP = V(0, 1, 0), X = V(1, 0, 0), Z = V(0, 0, 1), ONE = V(1, 1, 1);
const HOME = { jungle: 'jungle', desert: 'desert', canyon: 'desert', snow: 'snow', city: 'city', airfield: 'city', forest: 'forest', islands: 'jungle', trenches: 'forest', hills: 'forest' };
let wheelMat = null, plainMat = null, sheet = null;
// ---- what is painted on the nose ----------------------------------------------------------------------------------------
const DECAL = ['star', 'nose', 'teeth', 'skull', 'leaf', 'number', 'flames'];
function decals() {
  if (sheet) return sheet; const S = 128, c = document.createElement('canvas'); c.width = S * 4; c.height = S * 2; const x = c.getContext('2d'); const draw = {
    star() { x.fillStyle = '#f4efe0'; x.beginPath(); for (let i = 0; i < 10; i++) { const r = i % 2 ? 22 : 56, w = i / 10 * PI * 2 - PI / 2; x.lineTo(64 + Math.cos(w) * r, 66 + Math.sin(w) * r); } x.fill(); },
    nose() { x.fillStyle = '#b8562f'; x.beginPath(); x.arc(64, 40, 30, 0, 7); x.fill(); x.fillStyle = '#e8d3b0'; x.beginPath(); x.ellipse(64, 48, 22, 22, 0, 0, 7); x.fill(); x.fillStyle = '#9b4a30'; x.beginPath(); x.moveTo(54, 40); x.quadraticCurveTo(38, 92, 50, 112); x.quadraticCurveTo(64, 124, 78, 112); x.quadraticCurveTo(90, 92, 74, 40); x.fill(); x.fillStyle = '#1b1410'; for (const d of [-13, 13]) { x.beginPath(); x.arc(64 + d, 42, 5, 0, 7); x.fill(); } },
    teeth() { x.fillStyle = '#141414'; x.beginPath(); x.moveTo(4, 34); x.quadraticCurveTo(64, 20, 124, 44); x.quadraticCurveTo(70, 104, 10, 98); x.fill(); x.fillStyle = '#c22a20'; x.beginPath(); x.moveTo(14, 48); x.quadraticCurveTo(64, 40, 106, 52); x.quadraticCurveTo(64, 88, 18, 84); x.fill(); x.fillStyle = '#f6f3ea'; for (let i = 0; i < 7; i++) { const u = 12 + i * 15; x.beginPath(); x.moveTo(u, 36 - i * 0.3); x.lineTo(u + 14, 37); x.lineTo(u + 8, 58); x.fill(); x.beginPath(); x.moveTo(u, 97 - i * 3.6); x.lineTo(u + 14, 95 - i * 4.4); x.lineTo(u + 6, 74 - i * 2); x.fill(); } },
    skull() { x.fillStyle = '#eee9db'; x.beginPath(); x.arc(64, 52, 40, 0, 7); x.fill(); x.fillRect(42, 78, 44, 30); x.fillStyle = '#161616'; for (const d of [-16, 16]) { x.beginPath(); x.arc(64 + d, 54, 11, 0, 7); x.fill(); } x.beginPath(); x.moveTo(64, 66); x.lineTo(57, 80); x.lineTo(71, 80); x.fill(); for (let i = 0; i < 4; i++) x.fillRect(48 + i * 10, 90, 3, 18); },
    leaf() { x.fillStyle = '#7fbf3a'; x.beginPath(); x.moveTo(64, 8); x.quadraticCurveTo(118, 54, 64, 118); x.quadraticCurveTo(10, 54, 64, 8); x.fill(); x.strokeStyle = '#33591c'; x.lineWidth = 5; x.beginPath(); x.moveTo(64, 16); x.lineTo(64, 122); for (let i = 0; i < 4; i++) { x.moveTo(64, 40 + i * 20); x.lineTo(88, 28 + i * 20); x.moveTo(64, 40 + i * 20); x.lineTo(40, 28 + i * 20); } x.stroke(); },
    number() { x.fillStyle = '#f4efe0'; x.font = '900 92px Arial, sans-serif'; x.textAlign = 'center'; x.fillText('77', 64, 98); }, flames() { for (const [c2, k] of [['#d9341c', 1], ['#f2932c', 0.7], ['#ffe25a', 0.42]]) { x.fillStyle = c2; x.beginPath(); x.moveTo(124, 64 + 46 * k); for (let i = 0; i <= 6; i++) { const y = 64 + 46 * k - i * 92 * k / 6; x.quadraticCurveTo(70, y - 4, 124 - 116 * k * (i % 2 ? 1 : 0.62), y - 7 * k); x.quadraticCurveTo(80, y - 12 * k, 118, y - 92 * k / 6); } x.fill(); } },
  }; DECAL.forEach((k, i) => { x.save(); x.translate(i % 4 * S, Math.floor(i / 4) * S); x.beginPath(); x.rect(0, 0, S, S); x.clip(); draw[k](); x.restore(); }); const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4; return sheet = new THREE.MeshLambertMaterial({ map: t, transparent: true, alphaTest: 0.3, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -2, fog: false });
}
/** The same picture on a button. */
export function drawDecal(g, id, x, y, size) { const n = DECAL.indexOf(id); if (n >= 0) g.drawImage(decals().map.image, n % 4 * 128, Math.floor(n / 4) * 128, 128, 128, x, y, size, size); }
/** Where the picture goes: height, along, and how big. How far out the side is there, and how it leans, is measured on the shape itself. */
const SPOT = { tank: [1.12, 0.25, 0.55], apc: [1.62, -1.3, 0.62], humvee: [1.12, 0.6, 0.46], jeep: [0.80, 0.42, 0.3], truck: [1.55, -0.82, 0.58], heli: [1.75, -2.5, 0.66], boat: [1.24, 0.4, 0.4] };
function side(g, d, y, z) { const P = g.attributes.position.array, I = g.index.array; let best = 0; for (let i = 0; i < I.length; i += 3) { const p = I[i] * 3, q = I[i + 1] * 3, r = I[i + 2] * 3, ay = P[p + 1] - y, az = P[p + 2] - z, by = P[q + 1] - y, bz = P[q + 2] - z, cy = P[r + 1] - y, cz = P[r + 2] - z, u = by * cz - bz * cy, v = cy * az - cz * ay, w = ay * bz - az * by; if ((u < 0 || v < 0 || w < 0) && (u > 0 || v > 0 || w > 0)) continue; const t = u + v + w; if (!t) continue; best = Math.max(best, d * (u * P[p] + v * P[q] + w * P[r]) / t); } return best; }
const SPOTS = new Map();
function picture(kind, id, shape) {
  const n = DECAL.indexOf(id); if (n < 0) return null; const [y, z, s] = SPOT[kind], u0 = n % 4 / 4, v1 = 1 - Math.floor(n / 4) / 2, p = [], uv = [], no = [], idx = []; let l = SPOTS.get(kind); const mid = (a) => a.sort((x, y) => x - y)[Math.ceil(a.length * 0.6)];
  if (!l) SPOTS.set(kind, l = [1, -1].map((d) => [-0.4, 0.4].map((j) => mid([-0.4, -0.2, 0, 0.2, 0.4].map((i) => side(shape, d, y + j * s, z + i * s))))));
  [1, -1].forEach((d, k) => { const [low, high] = l[k], lean = (high - low) / 0.8, f = p.length / 3; for (const [i, j] of [[-1, -1], [1, -1], [1, 1], [-1, 1]]) { p.push(d * ((low + high) / 2 + j / 2 * lean + 0.015), y + j * s / 2, z - d * i * s / 2); uv.push(u0 + (i + 1) / 8, v1 - (1 - j) / 4); no.push(d, 0, 0); } idx.push(f, f + 1, f + 2, f, f + 2, f + 3); }); const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(no, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2)); g.setIndex(idx); return g;
}

/** One vehicle. Also used on its own, on the turntable in the menu. */
export class Car {
  constructor(kind, team = -1) {
    const S = this.shapes = shapes(kind); this.kind = kind; this.group = new THREE.Group(); this.paint = { uCamo: { value: [C('#5a6040'), C('#39402a'), C('#77704a')] }, uCamoSize: { value: 1 }, uTeam: { value: C('#8a8a80') }, uHurt: { value: 0 }, uGlow: { value: 0.6 } }; this.mat = solidMaterial({ paint: this.paint }); const mesh = (g, parent, cast = false) => { const o = new THREE.Mesh(g, this.mat); o.castShadow = cast; o.receiveShadow = true; parent.add(o); return o; };
    this.body = mesh(S.body, this.group, true); if (S.turret) { this.turret = mesh(S.turret, this.group, true); this.barrel = mesh(S.barrel, this.turret); } this.guns = S.guns.map((g) => { const o = mesh(g, this.group); o.rotation.order = 'YXZ'; return o; }); if (S.rotor) { this.rotor = mesh(S.rotor, this.group); this.tail = mesh(S.tail, this.group); } this.setTeam(team); this.dress(null, 'jungle');
  }
  setTeam(t) { if (t !== this.team) { this.team = t; this.paint.uTeam.value.set(TEAMS[t]?.color || '#9a9686').multiplyScalar(0.8); } }
  /** look: { paint, decal }, from cosmetics.js. home: which paint it leaves the factory with. */
  dress(look, home) { const key = `${look?.paint}/${look?.decal}/${home}`; if (key === this.key) return; this.key = key; let p = paintOf(look?.paint); if (!p.c) p = paintOf(HOME[home] || 'jungle'); p.c.forEach((c, i) => this.paint.uCamo.value[i].set(c)); this.paint.uCamoSize.value = p.size; if (this.decal) { this.decal.geometry.dispose(); this.decal.removeFromParent(); this.decal = null; } const g = picture(this.kind, look?.decal, this.shapes.body); if (g) { this.decal = new THREE.Mesh(g, decals()); this.group.add(this.decal); } }
  /** Puts every part where it is. v: a Vehicle. */
  pose(v, dt) {
    const S = v.spec, G = this.group; G.position.copy(v.pos); G.quaternion.copy(v.quat);
    const dead = v.hp <= 0; if (this.turret) { const T = this.turret; T.position.copy(S.turret.at); T.rotation.set(dead ? 0.16 : 0, v.turret, dead ? 0.2 : 0); if (dead) T.position.y += 0.12; v.recoil = Math.max(0, (v.recoil || 0) - dt * 2.6); this.barrel.position.copy(S.turret.barrel); this.barrel.position.z -= v.recoil * (v.kind === 'tank' ? 0.42 : 0.12); this.barrel.rotation.x = -v.barrel + (dead ? 0.2 : 0); }
    this.guns.forEach((o, i) => { const g = S.guns[i], w = v.aims[i]; if (g.on === 'turret') { if (o.parent !== this.turret) this.turret.add(o); } o.position.copy(g.at); o.rotation.set(-w.pitch, w.yaw, 0); }); if (this.rotor) { this.rotor.position.copy(S.rotor); this.rotor.rotation.y += v.spin * 30 * dt; this.tail.position.copy(S.tail); this.tail.rotation.x += v.spin * 44 * dt; } const hurt = dead ? 1 : Math.max(0, 1 - v.hp / S.hp) * 0.85; this.paint.uHurt.value += (hurt - this.paint.uHurt.value) * Math.min(1, dt * 4); this.paint.uGlow.value = dead ? 0 : v.driver !== null ? 0.8 : 0.35;
  }
  dispose() { this.group.removeFromParent(); this.mat.dispose(); this.decal?.geometry.dispose(); }
}
/** Wheels, steering wheels and levers of a list of vehicles. */
export class Fittings {
  constructor(parent, vehicles) { wheelMat ??= solidMaterial({ instanced: true }); plainMat ??= solidMaterial(); const F = fittings(); this.sets = Object.entries(F.wheel).map(([kind, g]) => { const list = vehicles.filter((v) => v.kind === kind), W = list[0]?.spec.wheel; if (!W) return null; const o = new THREE.InstancedMesh(g, wheelMat, list.length * W.z.length * 2); o.castShadow = o.receiveShadow = true; o.frustumCulled = false; parent.add(o); return { o, list, W }; }).filter(Boolean); this.bits = []; this.free = { wheel: F.steer, lever: F.lever, stick: F.stick, collective: F.lever }; this.parent = parent; this.controls = []; }
  update(eye) {
    for (const { o, list, W } of this.sets) { let n = 0; for (const v of list) { if (v.pos.y < -100) continue; const roll = v.roll / W.r; W.z.forEach((z, axle) => { for (const s of [1, -1]) { a.set(s * W.x, W.r, z).applyQuaternion(v.flat).add(v.pos); q.copy(v.flat);  /* the hull leans on its springs, the wheels stay on the ground */ if (axle < W.turns) q.multiply(q2.setFromAxisAngle(UP, v.wheel * 0.42)); q.multiply(q2.setFromAxisAngle(X, roll)); o.setMatrixAt(n++, m.compose(a, q, ONE)); } }); } o.count = n; o.instanceMatrix.needsUpdate = true; }
    let n = 0; for (const { list } of [{ list: this.near || [] }]) for (const v of list) for (const c of controlsOf(v, 0, this.controls)) { const g = this.free[c.kind]; if (!g) continue; const o = this.bits[n] ??= (() => { const k = new THREE.Mesh(g, plainMat); this.parent.add(k); return k; })(); n++; o.visible = true; o.geometry = g; o.position.copy(c.pos); o.quaternion.copy(c.quat); if (c.kind === 'wheel') o.quaternion.multiply(q.setFromAxisAngle(Z, -c.x * 1.9)); else o.quaternion.multiply(q.setFromAxisAngle(X, c.y * LEAN)).multiply(q2.setFromAxisAngle(Z, c.x * LEAN)); }
    for (let i = n; i < this.bits.length; i++) this.bits[i].visible = false; void eye;
  }
  dispose() { for (const { o } of this.sets) { o.removeFromParent(); o.dispose(); } for (const o of this.bits) o.removeFromParent(); }
}
/** Vehicles far away: everything of one kind in one go, each in its own paint. */
class Far {
  constructor(parent, vehicles) {
    farMat ??= solidMaterial({ instanced: 'painted' }); this.sets = {}; for (const kind of new Set(vehicles.map((v) => v.kind))) {
      const S = shapes(kind), most = vehicles.filter((v) => v.kind === kind).length, marks = Object.fromEntries(MARKS.map((k) => [k, new THREE.InstancedBufferAttribute(new Float32Array(most * 3), 3).setUsage(THREE.DynamicDrawUsage)]));
      const part = (key, shape) => { if (!shape) return null; const g = new THREE.BufferGeometry(); g.setIndex(shape.index); for (const k in shape.attributes) g.setAttribute(k, shape.attributes[k]); for (const k of MARKS) g.setAttribute(k, marks[k]); const o = new THREE.InstancedMesh(g, farMat, most); o.frustumCulled = false; o.visible = false; parent.add(o); return { key, o }; };
      this.sets[kind] = { n: 0, marks, parts: [part('body', S.far || S.body), part('turret', S.turretFar || S.turret), part('barrel', S.barrel), part('rotor', S.rotor)].filter(Boolean) };
    }
  }
  begin() { for (const k in this.sets) this.sets[k].n = 0; }
  add(car) { const T = this.sets[car.kind], i = T.n++, P = car.paint, U = P.uCamo.value; car.group.updateMatrixWorld(true); for (const { key, o } of T.parts) o.setMatrixAt(i, car[key].matrixWorld); [U[0], U[1], U[2], P.uTeam.value].forEach((c, k) => T.marks[MARKS[k]].setXYZ(i, c.r, c.g, c.b)); T.marks.aMark.setXYZ(i, P.uCamoSize.value, P.uHurt.value, P.uGlow.value); }
  done() { for (const k in this.sets) { const { n, parts, marks } = this.sets[k]; for (const { o } of parts) { o.visible = n > 0; o.count = n; o.instanceMatrix.needsUpdate = true; } if (n) for (const m of MARKS) marks[m].needsUpdate = true; } }
  dispose() { for (const k in this.sets) for (const { o } of this.sets[k].parts) { o.removeFromParent(); o.dispose(); } }
}
const MARKS = ['aCamoA', 'aCamoB', 'aCamoC', 'aTeam', 'aMark']; let farMat = null;
export class CarView {
  constructor(scene, battle, map) { this.group = new THREE.Group(); scene.add(this.group); this.battle = battle; this.map = map; this.cars = battle.vehicles.map((v) => { const c = new Car(v.kind, v.team); c.dress(null, map); this.group.add(c.group); return c; }); this.fit = new Fittings(this.group, battle.vehicles); this.far = new Far(this.group, battle.vehicles); }
  /** dir: where the head looks. What is far off and behind us need not be drawn. */
  update(dt, eye, dir) { const near = this.fit.near = [], F = this.far; F.begin(); this.battle.vehicles.forEach((v, i) => { const c = this.cars[i], far = v.pos.distanceTo(eye), on = v.pos.y > -100 && far < 330; c.group.visible = on && far < 48; if (!on) return; c.setTeam(v.team); c.dress(v.look, this.map); c.pose(v, dt); if (far >= 48 && (!dir || a.copy(v.pos).sub(eye).dot(dir) > far * 0.2)) F.add(c); if (far < 11) near.push(v); }); F.done(); this.fit.update(eye); }
  dispose() { for (const c of this.cars) c.dispose(); this.fit.dispose(); this.far.dispose(); this.group.removeFromParent(); }
}
