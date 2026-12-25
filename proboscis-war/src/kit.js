// Builds shapes for buildings, props, vehicles and weapons, and at the same time the solid world that hands and wheels meet.
import * as THREE from 'three';
import { LAYER, PAINT, PLAIN } from './surfaces.js';

const V = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z), a = V(), b = V(), c = V(), n = V(), q = new THREE.Quaternion(), UP = V(0, 1, 0), tone = new THREE.Color();
const idOf = (layer) => typeof layer === 'number' ? layer : LAYER[layer];
export const rot = (x = 0, y = 0, z = 0) => new THREE.Quaternion().setFromEuler(new THREE.Euler(x, y, z, 'YXZ'));

export class Kit {
  /** world: where solid things are entered, or null for shapes that only have to look right. */
  constructor(world = null) { this.world = world; this.pos = []; this.nor = []; this.uv = []; this.tint = []; this.idx = []; this.stackM = [new THREE.Matrix4()]; this.at_ = this.stackM[0]; this.solid = true; this.mat = null; }
  get count() { return this.pos.length / 3; }
  // ---- where we are building ----------------------------------------------------------------
  push(x = 0, y = 0, z = 0, yaw = 0, pitch = 0, roll = 0) { const m = new THREE.Matrix4().compose(V(x, y, z), rot(pitch, yaw, roll), V(1, 1, 1)); this.at_ = this.at_.clone().multiply(m); this.stackM.push(this.at_); return this; }
  pop() { this.stackM.pop(); this.at_ = this.stackM[this.stackM.length - 1]; return this; }
  in(x, y, z, yaw, f, pitch = 0, roll = 0) { this.push(x, y, z, yaw, pitch, roll); f(this); this.pop(); return this; }
  point(x, y, z) { return V(x, y, z).applyMatrix4(this.at_); }
  get yaw() { return Math.atan2(this.at_.elements[8], this.at_.elements[10]); }
  // ---- raw triangles ---------------------------------------------------------------------------
  colour(col, layer) { const id = idOf(layer); if (Array.isArray(col)) return [...col.map((v) => Math.sqrt(v)), id]; tone.set(col ?? (id >= PAINT ? '#ffffff' : '#bcbcbc')); if (id === 16 || id === 22) { const g = (tone.r + tone.g + tone.b) / 3; tone.r += (g - tone.r) * 0.7; tone.g += (g - tone.g) * 0.7; tone.b += (g * 0.92 - tone.b) * 0.7; if (id === 16) tone.multiplyScalar(1.7); }      // these pictures are brown already
     return [Math.sqrt(Math.min(1, tone.r)), Math.sqrt(Math.min(1, tone.g)), Math.sqrt(Math.min(1, tone.b)), id]; }      // the shader squares it again: finer steps in the dark
  vert(p, nn, u, v, t) { p = a.copy(p).applyMatrix4(this.at_); this.pos.push(p.x, p.y, p.z); b.copy(nn).transformDirection(this.at_); this.nor.push(b.x, b.y, b.z); this.uv.push(u, v); this.tint.push(t[0] * 255, t[1] * 255, t[2] * 255, t[3]); return this.count - 1; }
  /** Four corners, anticlockwise from outside. */
  quad(p0, p1, p2, p3, { layer = 'wall', color, tile = 0.4, uvs = null } = {}) {
    n.crossVectors(b.copy(p1).sub(p0), c.copy(p3).sub(p0)); if (n.lengthSq() < 1e-12) n.crossVectors(b.copy(p2).sub(p1), c.copy(p3).sub(p1)); n.normalize(); const N = n.clone(), t = this.colour(color, layer), w = p0.distanceTo(p1) * tile, h = p0.distanceTo(p3) * tile, U = uvs || [[0, 0], [w, 0], [w, h], [0, h]];
    const i = this.vert(p0, N, ...U[0], t); this.vert(p1, N, ...U[1], t); this.vert(p2, N, ...U[2], t); this.vert(p3, N, ...U[3], t); this.idx.push(i, i + 1, i + 2, i, i + 2, i + 3);
  }
  tri3(p0, p1, p2, o = {}) { this.quad(p0, p1, p2, p2, o); this.idx.length -= 3; }
  // ---- shapes --------------------------------------------------------------------------------------
  /** A box by its middle and size. bevel: how much of every edge is cut off. skip: faces nobody sees, as letters of 'xXyYzZ' (small: the low side). */
  box(x, y, z, w, h, d, { layer = 'wall', color, tile = 0.4, bevel = 0, turn = null, skip = '', solid = this.solid, mat = this.mat, taper = 1, shift = 0 } = {}) {
    const X = w / 2, Y = h / 2, Z = d / 2, B = Math.min(bevel, X * 0.9, Y * 0.9, Z * 0.9), t = this.colour(color, layer), P = (sx, sy, sz, ax) => { const k = sy > 0 ? taper : 1, v = V(sx * (X - (ax === 0 ? 0 : B)) * k, sy * (Y - (ax === 1 ? 0 : B)), sz * (Z - (ax === 2 ? 0 : B)) * k + (sy > 0 ? shift : 0)); if (turn) v.applyQuaternion(turn); return v.set(v.x + x, v.y + y, v.z + z); };
    const face = (ax, s) => {
      const u = (ax + 1) % 3, w2 = (ax + 2) % 3, corner = (i, j) => { const k = [0, 0, 0]; k[ax] = s; k[u] = i; k[w2] = j; return P(k[0], k[1], k[2], ax); }, N = V(); N.setComponent(ax, s); if (turn) N.applyQuaternion(turn); const size = [w, h, d], ring = s > 0 ? [[-1, -1], [1, -1], [1, 1], [-1, 1]] : [[-1, 1], [1, 1], [1, -1], [-1, -1]];
      const first = this.count; for (const [i, j] of ring) { const p = corner(i, j), L = [0, 0, 0]; L[ax] = s; L[u] = i; L[w2] = j; const horizontal = ax === 1 ? L[0] * w / 2 : ax === 0 ? L[2] * d / 2 : L[0] * w / 2, vertical = ax === 1 ? L[2] * d / 2 : L[1] * h / 2; this.vert(p, N, (horizontal + (ax === 1 ? x : ax === 0 ? z : x)) * tile, (vertical + (ax === 1 ? z : y)) * tile, t); } this.idx.push(first, first + 1, first + 2, first, first + 2, first + 3); void size;
    };
    for (const [ax, s, k] of [[0, -1, 'x'], [0, 1, 'X'], [1, -1, 'y'], [1, 1, 'Y'], [2, -1, 'z'], [2, 1, 'Z']]) if (!skip.includes(k)) face(ax, s);
    if (B > 0) this.#edges(P, B, t, turn, tile);
    if (solid && this.world) this.solidBox(x, y, z, w, h, d, { turn, mat }); return this;
  }
  /** The twelve cut-off edges of a bevelled box, and its eight corners. */
  #edges(P, B, t, turn, tile) {
    const N = V(); for (let ax = 0; ax < 3; ax++) for (const i of [-1, 1]) for (const j of [-1, 1]) {
      const u = (ax + 1) % 3, w = (ax + 2) % 3, at = (s, face) => { const k = [0, 0, 0]; k[ax] = s; k[u] = i; k[w] = j; return P(...k, face); }, nn = [0, 0, 0]; nn[u] = i; nn[w] = j; N.set(...nn).normalize(); if (turn) N.applyQuaternion(turn); const p = [at(-1, u), at(1, u), at(1, w), at(-1, w)], first = this.count; p.forEach((v, k) => this.vert(v, N, (k === 1 || k === 2 ? 1 : 0) * tile, k > 1 ? B * tile : 0, t)); if (i * j < 0) this.idx.push(first, first + 1, first + 2, first, first + 2, first + 3); else this.idx.push(first, first + 2, first + 1, first, first + 3, first + 2);
    }
    for (const i of [-1, 1]) for (const j of [-1, 1]) for (const k of [-1, 1]) { N.set(i, j, k).normalize(); if (turn) N.applyQuaternion(turn); const f = this.count; [0, 1, 2].forEach((ax) => this.vert(P(i, j, k, ax), N, 0, 0, t)); if (i * j * k > 0) this.idx.push(f, f + 1, f + 2); else this.idx.push(f, f + 2, f + 1); }
  }
  solidBox(x, y, z, w, h, d, { turn = null, mat = this.mat } = {}) { if (!this.world) return null; const m = new THREE.Matrix4().compose(V(x, y, z), turn || new THREE.Quaternion(), V(1, 1, 1)).premultiply(this.at_), p = V(), r = new THREE.Quaternion(), s = V(); m.decompose(p, r, s); return this.world.box(p, r, V(w / 2, h / 2, d / 2), mat || undefined); }
  /** A round post, pipe, barrel or wheel from one point to another. */
  tube(p0, p1, r0, r1 = r0, { layer = 'metal', color, sides = 10, caps = true, tile = 0.4, solid = this.solid, mat = this.mat, flat = false } = {}) {
    const A = V(...(p0.isVector3 ? p0.toArray() : p0)), B = V(...(p1.isVector3 ? p1.toArray() : p1)), d = B.clone().sub(A), len = d.length() || 1e-6; d.divideScalar(len); const s = V().crossVectors(Math.abs(d.y) > 0.95 ? V(1, 0, 0) : UP, d).normalize(), o = V().crossVectors(d, s), t = this.colour(color, layer), round = Math.max(1, Math.round(2 * Math.PI * Math.max(r0, r1) * tile)), P = (i, k) => { const g = i / sides * Math.PI * 2, r = k ? r1 : r0; return V().copy(k ? B : A).addScaledVector(s, Math.cos(g) * r).addScaledVector(o, Math.sin(g) * r); }, N = (i) => { const g = i / sides * Math.PI * 2; return V().addScaledVector(s, Math.cos(g)).addScaledVector(o, Math.sin(g)).addScaledVector(d, (r0 - r1) / len).normalize(); };
    if (flat) for (let i = 0; i < sides; i++) { const f = this.count, nn = N(i + 0.5); this.vert(P(i, 0), nn, 0, 0, t); this.vert(P(i + 1, 0), nn, 0.3, 0, t); this.vert(P(i + 1, 1), nn, 0.3, len * tile, t); this.vert(P(i, 1), nn, 0, len * tile, t); this.idx.push(f, f + 1, f + 2, f, f + 2, f + 3); }
    else { const f = this.count; for (let i = 0; i <= sides; i++) { this.vert(P(i, 0), N(i), i / sides * round, 0, t); this.vert(P(i, 1), N(i), i / sides * round, len * tile, t); } for (let i = 0; i < sides; i++) { const k = f + i * 2; this.idx.push(k, k + 2, k + 3, k, k + 3, k + 1); } }
    if (caps) for (const k of [0, 1]) { if (!(k ? r1 : r0)) continue; const nn = d.clone().multiplyScalar(k ? 1 : -1), f = this.vert(k ? B : A, nn, 0, 0, t); for (let i = 0; i <= sides; i++) { const g = i / sides * Math.PI * 2, r = k ? r1 : r0; this.vert(P(i, k), nn, Math.cos(g) * r * tile, Math.sin(g) * r * tile, t); } for (let i = 1; i <= sides; i++) if (k) this.idx.push(f, f + i, f + i + 1); else this.idx.push(f, f + i + 1, f + i); }
    if (solid && this.world) this.world.cone(A.applyMatrix4(this.at_), B.applyMatrix4(this.at_), r0, r1, mat || undefined); return this;
  }
  /** Something turned on a lathe about the line from p along dir: steps are [radius, distance]. */
  turn(p, dir, steps, { layer = 'metal', color, sides = 14, tile = 0.4 } = {}) { const A = V(...p), d = V(...dir).normalize(); for (let i = 0; i + 1 < steps.length; i++) { const [r0, z0] = steps[i], [r1, z1] = steps[i + 1]; if (Math.abs(z1 - z0) < 1e-6 && r0 === r1) continue; if (Math.abs(z1 - z0) < 1e-5) this.#ring(A.clone().addScaledVector(d, z0), d, r0, r1, sides, this.colour(color, layer), tile); else this.tube(A.clone().addScaledVector(d, z0), A.clone().addScaledVector(d, z1), r0, r1, { layer, color, sides, tile, caps: false, solid: false }); } return this; }
  #ring(at, d, r0, r1, sides, t, tile) { const s = V().crossVectors(Math.abs(d.y) > 0.95 ? V(1, 0, 0) : UP, d).normalize(), o = V().crossVectors(d, s), nn = d.clone().multiplyScalar(r0 > r1 ? 1 : -1), f = this.count; for (let i = 0; i <= sides; i++) { const g = i / sides * Math.PI * 2, e = V().addScaledVector(s, Math.cos(g)).addScaledVector(o, Math.sin(g)); for (const r of [r0, r1]) this.vert(at.clone().addScaledVector(e, r), nn, Math.cos(g) * r * tile, Math.sin(g) * r * tile, t); } for (let i = 0; i < sides; i++) { const k = f + i * 2; this.idx.push(k, k + 2, k + 3, k, k + 3, k + 1); } }
  /** A flat outline [[along, up], ...] (anticlockwise seen from +x) pushed out to both sides of x: the way car bodies are drawn. */
  slab(x, outline, width, { layer = PAINT, color, tile = 0.5, inset = 0, solid = false, smooth = false } = {}) {
    const t = this.colour(color, layer), W = width / 2, m = outline.length, cz = outline.reduce((s, p) => s + p[0], 0) / m, cy = outline.reduce((s, p) => s + p[1], 0) / m, side = (s) => outline.map(([z, y]) => V(x + s * W, y, z)), L = side(-1), R = side(1); void cz; void cy; void inset; void smooth;
    const tris = THREE.ShapeUtils.triangulateShape(outline.map(([z, y]) => new THREE.Vector2(z, y)), []);
    for (const [ring, s] of [[L, -1], [R, 1]]) { const f = this.count, N = V(s, 0, 0); ring.forEach((p) => this.vert(p, N, p.z * tile, p.y * tile, t)); for (const [i, j, k] of tris) { const A = outline[i], B = outline[j], C = outline[k], area = (B[0] - A[0]) * (C[1] - A[1]) - (B[1] - A[1]) * (C[0] - A[0]); if ((area > 0) === (s < 0)) this.idx.push(f + i, f + j, f + k); else this.idx.push(f + i, f + k, f + j); } }
    const area = outline.reduce((s, p, i) => { const r = outline[(i + 1) % m]; return s + p[0] * r[1] - r[0] * p[1]; }, 0);
    for (let i = 0; i < m; i++) { const j = (i + 1) % m, dz = outline[j][0] - outline[i][0], dy = outline[j][1] - outline[i][1]; if (area > 0) this.quad(R[i], L[i], L[j], R[j], { layer, color, tile }); else this.quad(L[i], R[i], R[j], L[j], { layer, color, tile }); void dz; void dy; }
    if (solid && this.world) { const zs = outline.map((p) => p[0]), ys = outline.map((p) => p[1]), z0 = Math.min(...zs), z1 = Math.max(...zs), y0 = Math.min(...ys), y1 = Math.max(...ys); this.solidBox(x, (y0 + y1) / 2, (z0 + z1) / 2, width, y1 - y0, z1 - z0); } return this;
  }
  /** Any solid with flat sides from its points: rocks, wedges, roofs. */
  hull(points, { layer = 'rock', color, tile = 0.4, solid = this.solid, mat = this.mat, geometry } = {}) {
    const p = geometry.attributes.position, t = this.colour(color, layer); for (let i = 0; i < p.count; i += 3) { a.fromBufferAttribute(p, i); const A = a.clone(), B = V().fromBufferAttribute(p, i + 1), C = V().fromBufferAttribute(p, i + 2), N = V().crossVectors(B.clone().sub(A), C.clone().sub(A)).normalize(), ax = Math.abs(N.y) > 0.6 ? 1 : Math.abs(N.x) > Math.abs(N.z) ? 0 : 2, uv = (w) => ax === 1 ? [w.x * tile, w.z * tile] : ax === 0 ? [w.z * tile, w.y * tile] : [w.x * tile, w.y * tile], f = this.count; for (const w of [A, B, C]) this.vert(w, N, ...uv(w), t); this.idx.push(f, f + 1, f + 2); } void points;
    if (solid && this.world) { const g = geometry.clone().applyMatrix4(this.at_); this.world.hull(g, mat || undefined); } return this;
  }
  /** A sheet bent any way: at(u, v) gives the place. */
  sheet(nu, nv, at, { layer = 'cloth', color, tile = 0.4, uv = null, twoSided = false } = {}) { const t = this.colour(color, layer), P = []; for (let j = 0; j <= nv; j++) for (let i = 0; i <= nu; i++) P.push(at(i / nu, j / nv)); const Pn = (i, j) => { const w = nu + 1, k = (x, y) => P[Math.min(nv, Math.max(0, y)) * w + Math.min(nu, Math.max(0, x))]; return V().crossVectors(V().copy(k(i + 1, j)).sub(k(i - 1, j)), V().copy(k(i, j + 1)).sub(k(i, j - 1))).normalize(); }; for (const s of twoSided ? [1, -1] : [1]) { const f = this.count; for (let j = 0; j <= nv; j++) for (let i = 0; i <= nu; i++) { const N = Pn(i, j).multiplyScalar(s), u = i / nu, v = j / nv, [x, y] = uv ? uv(u, v) : [u * tile * 4, v * tile * 4]; this.vert(P[j * (nu + 1) + i], N, x, y, t); } for (let j = 0; j < nv; j++) for (let i = 0; i < nu; i++) { const k = f + j * (nu + 1) + i, w = nu + 1; if (s > 0) this.idx.push(k, k + 1, k + w + 1, k, k + w + 1, k + w); else this.idx.push(k, k + w + 1, k + 1, k, k + w, k + w + 1); } } return this; }
  /** Copies what another kit holds, moved to where we are. */
  add(other) { const f = this.count, p = V(), r = V(); for (let i = 0; i < other.pos.length; i += 3) { p.set(other.pos[i], other.pos[i + 1], other.pos[i + 2]).applyMatrix4(this.at_); r.set(other.nor[i], other.nor[i + 1], other.nor[i + 2]).transformDirection(this.at_); this.pos.push(p.x, p.y, p.z); this.nor.push(r.x, r.y, r.z); } for (const v of other.uv) this.uv.push(v); for (const v of other.tint) this.tint.push(v); for (const i of other.idx) this.idx.push(f + i); return this; }

  geometry() {
    const g = new THREE.BufferGeometry(), count = this.count, N = new Int8Array(count * 4); for (let i = 0; i < count; i++) for (let k = 0; k < 3; k++) N[i * 4 + k] = Math.round(this.nor[i * 3 + k] * 127);
    g.setAttribute('position', new THREE.BufferAttribute(new Float32Array(this.pos), 3)); g.setAttribute('normal', new THREE.BufferAttribute(N, 4, true)); g.setAttribute('uv', new THREE.BufferAttribute(new Float32Array(this.uv), 2)); g.setAttribute('aTint', new THREE.BufferAttribute(new Uint8Array(this.tint), 4, true)); g.setIndex(new THREE.BufferAttribute(count > 65535 ? new Uint32Array(this.idx) : new Uint16Array(this.idx), 1)); g.computeBoundingSphere(); return g;
  }
}
/** Sorts a big heap of triangles into squares of the map, so that what is behind you is not drawn. */
export function chunks(kit, size, material) {
  const bins = new Map(), P = kit.pos, I = kit.idx; for (let i = 0; i < I.length; i += 3) { const k = I[i] * 3, key = Math.floor(P[k] / size) + ',' + Math.floor(P[k + 2] / size); let l = bins.get(key); if (!l) bins.set(key, l = []); l.push(I[i], I[i + 1], I[i + 2]); }
  const out = []; for (const l of bins.values()) { const k = new Kit(), map = new Map(); for (const i of l) { let j = map.get(i); if (j === undefined) { j = k.count; map.set(i, j); for (let c = 0; c < 3; c++) { k.pos.push(P[i * 3 + c]); k.nor.push(kit.nor[i * 3 + c]); } k.uv.push(kit.uv[i * 2], kit.uv[i * 2 + 1]); for (let c = 0; c < 4; c++) k.tint.push(kit.tint[i * 4 + c]); } k.idx.push(j); } const m = new THREE.Mesh(k.geometry(), material); m.castShadow = m.receiveShadow = true; m.matrixAutoUpdate = false; out.push(m); } return out;
}
export { PLAIN };
