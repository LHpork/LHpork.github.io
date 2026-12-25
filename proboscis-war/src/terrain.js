// The ground of one map: a field of heights that is drawn and collided with alike, so hands and wheels meet what you see.
import * as THREE from 'three';
import { noise2, smooth, clamp, lerp } from './rng.js';

export const fbm = (x, z, o = 3) => { let s = 0, k = 0.5, n = 0; for (let i = 0; i < o; i++) { s += noise2(x, z) * k; n += k; k *= 0.5; x = x * 2.03 + 17.1; z = z * 2.03 + 5.7; } return s / n; };
export const ridge = (x, z, o = 3) => { let s = 0, k = 0.5, n = 0; for (let i = 0; i < o; i++) { s += (1 - Math.abs(noise2(x, z) * 2 - 1)) * k; n += k; k *= 0.5; x = x * 2.1 + 9.2; z = z * 2.1 + 31.7; } return s / n; };

export class Terrain {
  /** map: see maps.js. Heights are worked out on a grid of `step` metres; roads and building plots flatten what they cross. */
  constructor(map) {
    this.map = map; const size = this.size = map.size, step = this.step = map.step || 2; this.cells = Math.round(size / step); this.half = size / 2; const N = this.N = this.cells + 1, H = this.h = new Float32Array(N * N); this.water = map.water ?? -1e9; this.limit = map.limit;
    this.road = this.#roads(N, step);
    for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) { const x = i * step - this.half, z = j * step - this.half; H[j * N + i] = map.height(x, z); }
    this.#pave(); for (const f of map.flats || []) this.#flatten(f); this.#pave();
    const lo = new Float32Array(H);                    // roads must not have steps in them
    for (let k = 0; k < 2; k++) { lo.set(H); for (let j = 1; j < N - 1; j++) for (let i = 1; i < N - 1; i++) { const at = j * N + i; if (this.road[at] < 7) H[at] = lerp(H[at], (lo[at - 1] + lo[at + 1] + lo[at - N] + lo[at + N] + lo[at] * 2) / 6, smooth(7, 3, this.road[at])); } }
  }
  /** Metres to the edge of the nearest road, for every point of the grid; less than nothing on it. */
  #roads(N, step) {
    const D = new Float32Array(N * N).fill(99), reach = 16; this.roadY = new Float32Array(N * N);
    for (const r of this.map.roads || []) for (let s = 0; s + 1 < r.pts.length; s++) {
      const [ax, az] = r.pts[s], [bx, bz] = r.pts[s + 1], dx = bx - ax, dz = bz - az, l2 = dx * dx + dz * dz || 1, W = r.width / 2, i0 = clamp(Math.floor((Math.min(ax, bx) - reach + this.half) / step), 0, N - 1), i1 = clamp(Math.ceil((Math.max(ax, bx) + reach + this.half) / step), 0, N - 1), j0 = clamp(Math.floor((Math.min(az, bz) - reach + this.half) / step), 0, N - 1), j1 = clamp(Math.ceil((Math.max(az, bz) + reach + this.half) / step), 0, N - 1);
      for (let j = j0; j <= j1; j++) for (let i = i0; i <= i1; i++) { const x = i * step - this.half, z = j * step - this.half, t = clamp(((x - ax) * dx + (z - az) * dz) / l2, 0, 1), d = Math.hypot(x - ax - dx * t, z - az - dz * t) - W, k = j * N + i; if (d < D[k]) D[k] = d; }
    } return D;
  }
  /** A road takes the height of its own middle, smoothed along its length, and carries it to both edges. */
  #pave() {
    const { N, step, h: H, half } = this, sum = new Float32Array(N * N), w = new Float32Array(N * N);
    for (const r of this.map.roads || []) {
      const line = [], P = r.pts; for (let s = 0; s + 1 < P.length; s++) { const L = Math.hypot(P[s + 1][0] - P[s][0], P[s + 1][1] - P[s][1]), n = Math.max(1, Math.round(L / 3)); for (let k = 0; k < n; k++) line.push([lerp(P[s][0], P[s + 1][0], k / n), lerp(P[s][1], P[s + 1][1], k / n), P[s][2] === undefined || P[s + 1][2] === undefined ? undefined : lerp(P[s][2], P[s + 1][2], k / n)]); } line.push(P[P.length - 1]);
      let y = line.map(([x, z, fixed]) => fixed ?? Math.max(this.#sample(x, z), r.above ?? -1e9)); for (let k = 0; k < 10; k++) y = y.map((v, i) => (y[Math.max(0, i - 1)] + v * 2 + y[Math.min(y.length - 1, i + 1)]) / 4); if (r.level !== undefined) y = y.map(() => r.level);
      const R = r.width / 2 + 6; line.forEach(([x, z], q) => { const i0 = Math.max(0, Math.floor((x - R + half) / step)), i1 = Math.min(N - 1, Math.ceil((x + R + half) / step)), j0 = Math.max(0, Math.floor((z - R + half) / step)), j1 = Math.min(N - 1, Math.ceil((z + R + half) / step)); for (let j = j0; j <= j1; j++) for (let i = i0; i <= i1; i++) { const d = Math.hypot(i * step - half - x, j * step - half - z); if (d > R) continue; const k = (1 - d / R) ** 3 + 1e-4; sum[j * N + i] += y[q] * k; w[j * N + i] += k; } });
    }
    for (let k = 0; k < N * N; k++) if (w[k] > 0) H[k] = lerp(H[k], sum[k] / w[k], smooth(6, 0.6, this.road[k]));
  }
  /** A level plot for a base or a building: { x, z, r } round, or { x, z, w, d, yaw } square; y fixed or the average; soft: metres of slope round it. */
  #flatten(f) {
    const { N, step, h: H, half } = this, soft = f.soft ?? 8, R = (f.r ?? Math.hypot(f.w, f.d) / 2) + soft, c = Math.cos(f.yaw || 0), s = Math.sin(f.yaw || 0), i0 = Math.max(0, Math.floor((f.x - R + half) / step)), i1 = Math.min(N - 1, Math.ceil((f.x + R + half) / step)), j0 = Math.max(0, Math.floor((f.z - R + half) / step)), j1 = Math.min(N - 1, Math.ceil((f.z + R + half) / step));
    const off = (x, z) => { if (f.r !== undefined) return Math.hypot(x - f.x, z - f.z) - f.r; const u = Math.abs((x - f.x) * c - (z - f.z) * s) - f.w / 2, v = Math.abs((x - f.x) * s + (z - f.z) * c) - f.d / 2; return Math.max(u, v) < 0 ? Math.max(u, v) : Math.hypot(Math.max(u, 0), Math.max(v, 0)); };
    let y = f.y; if (y === undefined) { let sum = 0, n = 0; for (let j = j0; j <= j1; j++) for (let i = i0; i <= i1; i++) if (off(i * step - half, j * step - half) <= 0) { sum += H[j * N + i]; n++; } y = n ? sum / n : this.#sample(f.x, f.z); } y = Math.max(y, f.above ?? -1e9);
    for (let j = j0; j <= j1; j++) for (let i = i0; i <= i1; i++) { const d = off(i * step - half, j * step - half); if (d < soft) H[j * N + i] = lerp(y, H[j * N + i], smooth(1, soft, d)); }
  }
  #sample(x, z) { return this.ground(x, z, tmp).h; }

  /** Height, slopes and how level the triangle under (x, z) is. */
  ground(x, z, out = {}) {
    const { N, cells, step, half, h: H } = this, fx = Math.min(cells - 1e-4, Math.max(0, (x + half) / step)), fz = Math.min(cells - 1e-4, Math.max(0, (z + half) / step)), i = Math.floor(fx), j = Math.floor(fz), u = fx - i, v = fz - j, k = j * N + i, a = H[k], b = H[k + 1], c = H[k + N], d = H[k + N + 1]; let sx, sz;
    if (u + v <= 1) { sx = b - a; sz = c - a; out.h = a + sx * u + sz * v; } else { sx = d - c; sz = d - b; out.h = d - sx * (1 - u) - sz * (1 - v); }
    sx /= step; sz /= step; out.sx = sx; out.sz = sz; out.ny = 1 / Math.sqrt(1 + sx * sx + sz * sz); return out;
  }
  heightAt(x, z) { return this.ground(x, z, tmp).h; }
  roadAt(x, z) { const { N, step, half } = this, i = clamp(Math.round((x + half) / step), 0, N - 1), j = clamp(Math.round((z + half) / step), 0, N - 1); return this.road[j * N + i]; }

  /** The plan of what lies where, as a picture: see groundMaterial. shade: [x, z, radius, how dark] for the gloom under trees and beside walls. */
  plan(shade = []) {
    const M = 512, d = new Uint8Array(M * M * 4), px = this.size / M, map = this.map, dark = new Float32Array(M * M).fill(1), g = {};
    for (const [x, z, r, k] of shade) { const i0 = Math.max(0, Math.floor((x - r + this.half) / px)), i1 = Math.min(M - 1, Math.ceil((x + r + this.half) / px)), j0 = Math.max(0, Math.floor((z - r + this.half) / px)), j1 = Math.min(M - 1, Math.ceil((z + r + this.half) / px)); for (let j = j0; j <= j1; j++) for (let i = i0; i <= i1; i++) { const q = Math.hypot((i + 0.5) * px - this.half - x, (j + 0.5) * px - this.half - z); if (q < r) dark[j * M + i] = Math.min(dark[j * M + i], 1 - k * smooth(r, r * 0.35, q)); } }
    for (let j = 0; j < M; j++) for (let i = 0; i < M; i++) {
      const x = (i + 0.5) * px - this.half, z = (j + 0.5) * px - this.half, k = (j * M + i) * 4; this.ground(x, z, g); const fx = clamp((x + this.half) / this.step, 0, this.cells - 1e-3), fz = clamp((z + this.half) / this.step, 0, this.cells - 1e-3), a = Math.floor(fx), b = Math.floor(fz), u = fx - a, v = fz - b, R = this.road, q = b * this.N + a, road = (R[q] * (1 - u) + R[q + 1] * u) * (1 - v) + (R[q + this.N] * (1 - u) + R[q + this.N + 1] * u) * v;
      const w = map.cover(x, z, g, road); for (const f of map.flats || []) if (f.w === 66) { const c = Math.cos(f.yaw), s = Math.sin(f.yaw), q = Math.max(Math.abs((x - f.x) * c - (z - f.z) * s) - 30, Math.abs((x - f.x) * s + (z - f.z) * c) - 25) + noise2(x * 0.15, z * 0.15) * 7, yard = smooth(6, -1, q), y = map.yard || [0, 0.85, 0]; if (yard > 0) for (let n = 0; n < 3; n++) w[n] = lerp(w[n], y[n], yard); } d[k] = clamp(w[0], 0, 1) * 255; d[k + 1] = clamp(w[1], 0, 1) * 255; d[k + 2] = clamp(w[2], 0, 1) * 255; d[k + 3] = dark[j * M + i] * 255;
    }
    const t = new THREE.DataTexture(d, M, M); t.minFilter = THREE.LinearMipmapLinearFilter; t.magFilter = THREE.LinearFilter; t.generateMipmaps = true; t.needsUpdate = true; return t;
  }
  /** The ground as squares of three degrees of detail, with skirts that hide the cracks between them. */
  build(material) {
    const squares = Math.round(this.cells / 20);      // 40 m to a square
    const group = new THREE.Group(), { N, step, half, h: H } = this, C = 20, chunks = [], nn = new THREE.Vector3(); this.levels = {};
    const index = (s) => this.levels[s] ??= (() => { const I = [], W = C + 1, k = Math.floor(C / s), at = (i, j) => Math.min(C, j * s) * W + Math.min(C, i * s), skirt = W * W; for (let j = 0; j < k; j++) for (let i = 0; i < k; i++) { const a = at(i, j), b = at(i + 1, j), c = at(i, j + 1), d = at(i + 1, j + 1); I.push(a, c, b, b, c, d); }
      const edge = (p, q, e, f) => I.push(p, q, e, q, f, e); for (let i = 0; i < k; i++) { const u = Math.min(C, i * s), v = Math.min(C, (i + 1) * s); edge(v, u, skirt + v, skirt + u); edge(C * W + u, C * W + v, skirt + W + u, skirt + W + v); edge(u * W, v * W, skirt + W * 2 + u, skirt + W * 2 + v); edge(v * W + C, u * W + C, skirt + W * 3 + v, skirt + W * 3 + u); } return new THREE.BufferAttribute(new Uint16Array(I), 1); })();
    for (let cj = 0; cj < squares; cj++) for (let ci = 0; ci < squares; ci++) {
      const W = C + 1, P = new Float32Array((W * W + W * 4) * 3), Q = new Int8Array((W * W + W * 4) * 4); let lo = 1e9, hi = -1e9; const vert = (k, i, j, drop) => { const gi = ci * C + i, gj = cj * C + j, y = H[gj * N + gi], l = H[gj * N + Math.max(0, gi - 1)], r = H[gj * N + Math.min(N - 1, gi + 1)], u = H[Math.max(0, gj - 1) * N + gi], d = H[Math.min(N - 1, gj + 1) * N + gi]; nn.set((l - r) / (2 * step), 1, (u - d) / (2 * step)).normalize(); P.set([gi * step - half, y - drop, gj * step - half], k * 3); Q.set([nn.x * 127, nn.y * 127, nn.z * 127, 0], k * 4); lo = Math.min(lo, y); hi = Math.max(hi, y); };
      for (let j = 0; j < W; j++) for (let i = 0; i < W; i++) vert(j * W + i, i, j, 0); for (let i = 0; i < W; i++) { vert(W * W + i, i, 0, 5); vert(W * W + W + i, i, C, 5); vert(W * W + W * 2 + i, 0, i, 5); vert(W * W + W * 3 + i, C, i, 5); }
      const geo = new THREE.BufferGeometry(); geo.setAttribute('position', new THREE.BufferAttribute(P, 3)); geo.setAttribute('normal', new THREE.BufferAttribute(Q, 4, true)); const w = C * step; geo.boundingSphere = new THREE.Sphere(new THREE.Vector3((ci + 0.5) * w - half, (lo + hi) / 2, (cj + 0.5) * w - half), Math.hypot(w * 0.71, (hi - lo) / 2 + 5));
      const m = new THREE.Mesh(geo, material); m.receiveShadow = true; m.matrixAutoUpdate = false; m.level = 0; geo.setIndex(index(1)); group.add(m); chunks.push(m); m.at = [ci, cj];
    }
    // nine squares far away are one: the same coarse triangles, but a ninth of the work
    const BLOCK = 3, K = C / 5, blocks = []; for (let bj = 0; bj < squares; bj += BLOCK) for (let bi = 0; bi < squares; bi += BLOCK) {
      const mine = chunks.filter((m) => m.at[0] >= bi && m.at[0] < bi + BLOCK && m.at[1] >= bj && m.at[1] < bj + BLOCK), nx = Math.min(BLOCK, squares - bi) * K, nz = Math.min(BLOCK, squares - bj) * K, W = nx + 1, P = [], Q = [], I = []; let lo = 1e9, hi = -1e9;
      const vert = (i, j, drop) => { const gi = bi * C + i * 5, gj = bj * C + j * 5, y = H[gj * N + gi]; nn.set((H[gj * N + Math.max(0, gi - 1)] - H[gj * N + Math.min(N - 1, gi + 1)]) / (2 * step), 1, (H[Math.max(0, gj - 1) * N + gi] - H[Math.min(N - 1, gj + 1) * N + gi]) / (2 * step)).normalize(); P.push(gi * step - half, y - drop, gj * step - half); Q.push(nn.x * 127, nn.y * 127, nn.z * 127, 0); lo = Math.min(lo, y); hi = Math.max(hi, y); return P.length / 3 - 1; };
      for (let j = 0; j <= nz; j++) for (let i = 0; i <= nx; i++) vert(i, j, 0); for (let j = 0; j < nz; j++) for (let i = 0; i < nx; i++) { const a = j * W + i; I.push(a, a + W, a + 1, a + 1, a + W, a + W + 1); }
      const rim = (list) => { const low = list.map(([i, j]) => vert(i, j, 5)), top = list.map(([i, j]) => j * W + i); for (let k = 0; k + 1 < list.length; k++) I.push(top[k], top[k + 1], low[k], top[k + 1], low[k + 1], low[k]); }, run = (n, f) => Array.from({ length: n + 1 }, (_, k) => f(k)); rim(run(nx, (k) => [nx - k, 0])); rim(run(nx, (k) => [k, nz])); rim(run(nz, (k) => [0, k])); rim(run(nz, (k) => [nx, nz - k]));
      const geo = new THREE.BufferGeometry(); geo.setAttribute('position', new THREE.BufferAttribute(new Float32Array(P), 3)); geo.setAttribute('normal', new THREE.BufferAttribute(new Int8Array(Q), 4, true)); geo.setIndex(I); geo.boundingSphere = new THREE.Sphere(new THREE.Vector3((bi * K + nx / 2) * 5 * step - half, (lo + hi) / 2, (bj * K + nz / 2) * 5 * step - half), Math.hypot(nx * 2.5 * step, nz * 2.5 * step, (hi - lo) / 2 + 5));
      const m = new THREE.Mesh(geo, material); m.receiveShadow = true; m.matrixAutoUpdate = false; m.visible = false; group.add(m); blocks.push({ m, mine });
    }
    group.detail = (eye) => { for (const m of chunks) { const s = m.geometry.boundingSphere, d = Math.max(0, Math.hypot(s.center.x - eye.x, s.center.z - eye.z) - C * step * 0.7), l = d < 45 ? 1 : d < 130 ? 2 : 5; if (l !== m.level) { m.level = l; m.geometry.setIndex(index(l)); } } for (const { m, mine } of blocks) { const far = mine.every((q) => q.level === 5); if (far !== m.visible) { m.visible = far; for (const q of mine) q.visible = !far; } } }; return group;
  }
}
const tmp = {};
