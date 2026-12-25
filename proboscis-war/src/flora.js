// Everything that grows. Each kind of plant is drawn three ways: in full close by, simpler further off, and as a flat picture of
// itself in the distance. The pictures are taken when the map is built, so they always match the real thing.
import * as THREE from 'three';
import { Kit } from './kit.js';
import { LAYER, plantMaterial, plantShadow, AIR } from './surfaces.js';
import { mulberry, clamp } from './rng.js';

const V = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z), LEAF = 255, TAU = Math.PI * 2;
/** Where each plant is in assets/foliage.webp, in sixteenths: x, y from the top, width, height. */
export const CELL = { crownA: [0, 0, 4, 4], oak: [4, 0, 4, 4], jac: [0, 4, 4, 4], jacB: [4, 4, 4, 4], palm: [8, 0, 4, 8], banana: [12, 0, 2, 8], vines: [14, 0, 2, 8], fir: [0, 8, 2, 4], fir2: [2, 8, 2, 4], fern: [4, 8, 1, 4], fern2: [5, 8, 1, 4], flowers: [6, 8, 2, 4], bush: [8, 8, 4, 4], pachira: [12, 8, 4, 4], broad: [0, 12, 4, 2], broad2: [0, 14, 4, 2], calathea: [4, 12, 4, 4], aloe: [8, 12, 4, 2], grass: [12, 12, 2, 2], reeds: [14, 12, 2, 2], nettle: [8, 14, 1, 2], dry: [9, 14, 2, 2], tree: [11, 14, 1, 2], pine: [12, 14, 1, 2], pine2: [13, 14, 1, 2] };
const uvs = (name) => { const [x, y, w, h] = CELL[name], e = 0.004; return [(x + e) / 16, 1 - (y + h - e) / 16, (x + w - e) / 16, 1 - (y + e) / 16]; };
const shade = (k) => '#' + new THREE.Color(0.5 * k, 0.5 * k, 0.5 * k).getHexString();

/** A Kit that also knows how far the wind moves each corner. */
export class Greens extends Kit {
  constructor() { super(null); this.sway = []; this.bend = 0; }
  vert(p, n, u, v, t) { const i = super.vert(p, n, u, v, t); this.sway.push(this.bend, (p.x * 3.1 + p.z * 5.3) % 6.28); return i; }
  /** A picture on a card. at: middle of its lower edge. up and side: directions with their lengths. round: middle of the crown, which the light takes for round. cup: how far the tip hangs down. */
  card(cell, at, side, up, { round = null, colour = shade(1), rows = 1, cup = 0, flutter = 0.25, stiff = 0.1 } = {}) {
    const [u0, v0, u1, v1] = uvs(cell), t = this.colour(colour, LEAF), first = this.count, face = V().crossVectors(side, up).normalize();
    for (let j = 0; j <= rows; j++) for (const i of [-0.5, 0.5]) { const k = j / rows, p = V().copy(at).addScaledVector(side, i).addScaledVector(up, k); p.y -= cup * k * k; const n = round ? p.clone().sub(round).normalize() : face.clone(); this.bend = stiff + flutter * k; this.vert(p, n, i < 0 ? u0 : u1, v0 + (v1 - v0) * k, t); }
    for (let j = 0; j < rows; j++) { const k = first + j * 2; this.idx.push(k, k + 1, k + 3, k, k + 3, k + 2); } this.bend = 0; return this;
  }
  limb(b, sides, layer, colour, tall) { const [ax, ay, az, bx, by, bz, ra, rb] = b, first = this.count; this.tube([ax, ay, az], [bx, by, bz], ra, rb, { layer, color: colour, sides, caps: false, solid: false, tile: 0.35 }); for (let i = first; i < this.count; i++) this.sway[i * 2] = 0.22 * clamp(this.pos[i * 3 + 1] / tall, 0, 1.2) ** 2; return this; }
  geometry() { const g = super.geometry(); g.setAttribute('aSway', new THREE.BufferAttribute(new Float32Array(this.sway), 2)); return g; }
}

// ---- kinds of tree -----------------------------------------------------------------------------------
// Each one returns { tall, wide, bones: solid parts, near, mid }. The bones are what a hand can hold on to.
const crown = (g, r, cell, centre, w, h, n, size, o = {}) => { for (let i = 0; i < n; i++) { const a = i * 2.39996, y = 1 - (i + 0.5) / n * (o.low ?? 1.5), q = Math.sqrt(Math.max(0, 1 - y * y)), d = V(Math.cos(a) * q, y, Math.sin(a) * q), p = V(d.x * w * 0.62, d.y * h * 0.62, d.z * w * 0.62).add(centre), up = V(d.x, Math.max(0.25, d.y + 0.35), d.z).normalize(), side = V().crossVectors(up, V(-d.z + r.range(-0.4, 0.4), r.range(-0.3, 0.3), d.x + r.range(-0.4, 0.4))).normalize(), s = size * r.range(0.8, 1.2), dark = 0.62 + 0.38 * clamp(y * 0.7 + 0.6, 0, 1); g.card(cell, p.addScaledVector(up, -s * 0.32), side.multiplyScalar(s), up.multiplyScalar(s), { round: V(centre.x, centre.y - h * 0.5, centre.z), colour: shade(dark * r.range(0.86, 1.1) * (o.light ?? 1)) }); } };

const KINDS = {
  /** The giants of the jungle: walls of root at the foot, bare for twenty metres, then a roof of leaves. */
  kapok(r) {
    const tall = 27, B = [[0, -1, 0, 0.2, 9, 0.1, 1.05, 0.72], [0.2, 9, 0.1, 0.1, 20, -0.2, 0.72, 0.5]], tops = []; for (let i = 0; i < 6; i++) { const a = i / 6 * TAU + r.range(-0.2, 0.2), d = r.range(2.4, 3.6); B.push([Math.cos(a) * 0.5, r.range(1.8, 2.8), Math.sin(a) * 0.5, Math.cos(a) * d, -0.5, Math.sin(a) * d, 0.34, 0.22]); }
    for (let i = 0; i < 7; i++) { const a = i / 7 * TAU + r.range(-0.3, 0.3), h = i < 2 ? 9 + i * 4.5 : r.range(16, 19.5), d = i < 2 ? 4.2 : r.range(5, 7), y = h + r.range(2, 4); B.push([Math.cos(a) * 0.3, h, Math.sin(a) * 0.3, Math.cos(a) * d, y, Math.sin(a) * d, 0.27, 0.11]); tops.push(V(Math.cos(a) * d, y, Math.sin(a) * d)); }
    const draw = (full) => { const g = new Greens(); for (const [i, b] of B.entries()) if (full || i < 8 && i !== 1 || i === 1) g.limb(b, i < 2 ? (full ? 11 : 6) : full ? 6 : 3, LAYER.bark, '#b9b0a0', tall); if (full) for (let i = 2; i < 8; i++) { const b = B[i], a = Math.atan2(b[5], b[3]), n = V(-Math.sin(a), 0, Math.cos(a)); void n; g.tri3(V(b[0], 0, b[2]), V(b[3], -0.4, b[5]), V(b[0], b[1], b[2]), { layer: LAYER.bark, color: '#a59a88' }); g.tri3(V(b[3], -0.4, b[5]), V(b[0], 0, b[2]), V(b[0], b[1], b[2]), { layer: LAYER.bark, color: '#a59a88' }); }
      crown(g, mulberry(5), 'crownA', V(0, 21.5, 0), 8.5, 5, full ? 34 : 12, full ? 6.2 : 9.5); tops.forEach((p, i) => crown(g, mulberry(i + 9), 'jac', p.clone().add(V(0, 0.4, 0)), 2.6, 1.7, full ? 7 : 2, full ? 3.6 : 5)); if (full) for (let i = 0; i < 9; i++) { const p = tops[i % tops.length], h = r.range(5, 9), a = r() * TAU; g.card('vines', V(p.x * r.range(0.4, 0.95), p.y - h + 0.4, p.z * r.range(0.4, 0.95)), V(Math.cos(a) * h * 0.25, 0, Math.sin(a) * h * 0.25), V(0, h, 0), { flutter: -0.3, stiff: 0.4, colour: shade(0.8) }); } return g.geometry(); };
    return { tall, wide: 19, bones: B, near: draw(true), mid: draw(false) };
  },
  jungle(r) { return broadleaf(r, { tall: 15, trunk: 0.36, fork: 7, spread: 4.4, cells: ['jac', 'crownA'], n: 36, size: 3.6, layer: 'bark', bark: '#a79b86' }); },
  jungleB(r) { return broadleaf(r, { tall: 11, trunk: 0.25, fork: 3.6, spread: 3.4, cells: ['pachira', 'jacB'], n: 30, size: 2.9, layer: 'bark', bark: '#8f8a72', lean: 1.4 }); },
  oak(r) { return broadleaf(r, { tall: 13, trunk: 0.42, fork: 3.8, spread: 4.6, cells: ['oak'], n: 40, size: 3.7, layer: 'bark', bark: '#a8a090' }); },
  birch(r) { return broadleaf(r, { tall: 12, trunk: 0.17, fork: 5, spread: 2.2, cells: ['tree', 'oak'], n: 24, size: 2.6, layer: 'plaster', bark: '#d8d4c8', light: 1.25 }); },
  acacia(r) { return broadleaf(r, { tall: 6.6, trunk: 0.2, fork: 1.8, spread: 3.4, cells: ['jacB'], n: 22, size: 2.6, flat: 0.32, layer: 'bark', bark: '#b49c78', light: 1.15 }); },
  palm(r) {
    const tall = 11, B = [], P = [V(0, -0.4, 0)]; for (let i = 1; i <= 4; i++) P.push(V(1.9 * (i / 4) ** 2, tall * 0.88 * i / 4, 0.3 * Math.sin(i))); for (let i = 0; i < 4; i++) { const a = P[i], b = P[i + 1]; B.push([a.x, a.y, a.z, b.x, b.y, b.z, i ? 0.21 - i * 0.02 : 0.3, 0.19 - i * 0.02]); } const top = P[4];
    const draw = (full) => { const g = new Greens(); for (const b of B) g.limb(b, full ? 8 : 4, LAYER.palmbark, '#c0b49c', tall); const n = full ? 17 : 9; for (let i = 0; i < n; i++) { const a = i * 2.4, lift = [1.05, 0.5, 0.02][i % 3], d = V(Math.cos(a), lift, Math.sin(a)).normalize().multiplyScalar(4.2), side = V(-Math.sin(a), 0.25 * (i % 2 ? 1 : -1), Math.cos(a)).multiplyScalar(2.1); g.card('palm', top, side, d, { rows: full ? 4 : 2, cup: 1.9 + (2 - i % 3) * 0.5, round: V(top.x, top.y - 3, top.z), flutter: 0.9, stiff: 0.25, colour: shade(1.05 - (i % 3) * 0.13) }); } if (full) for (let i = 0; i < 5; i++) { const a = i / 5 * TAU; g.tube([top.x + Math.cos(a) * 0.24, top.y - 0.42, top.z + Math.sin(a) * 0.24], [top.x + Math.cos(a) * 0.26, top.y - 0.12, top.z + Math.sin(a) * 0.26], 0.13, 0.1, { layer: 'planks', color: '#8a5a30', sides: 6 }); } return g.geometry(); };
    return { tall: tall + 2, wide: 8.6, shift: 1.6, bones: B, near: draw(true), mid: draw(false) };
  },
  banana(r) {
    const tall = 4.6, B = [[0, -0.2, 0, 0.1, 2, 0, 0.15, 0.1]], draw = (n, rows) => { const g = new Greens(); g.limb(B[0], rows > 1 ? 7 : 4, LAYER.palmbark, '#9fae6a', tall); for (let i = 0; i < n; i++) { const a = i * 2.4, lift = i % 2 ? 1.5 : 0.8, d = V(Math.cos(a), lift, Math.sin(a)).normalize().multiplyScalar(3 - (i % 3) * 0.3); g.card('banana', V(0.1, 1.85, 0), V(-Math.sin(a), 0, Math.cos(a)).multiplyScalar(0.95), d, { rows, cup: 1.1 + (i % 2 ? 0 : 0.5), round: V(0, 0, 0), flutter: 0.5, colour: shade(0.9 + (i % 3) * 0.1) }); } return g.geometry(); };
    return { tall, wide: 5, bones: B, near: draw(9, 4), mid: draw(6, 2) };
  },
  fir(r) { return conifer(r, { tall: 17, trunk: 0.3, wide: 3.1, tiers: 17, cell: 'fir', bark: '#8a7a68' }); },
  firB(r) { return conifer(r, { tall: 11, trunk: 0.2, wide: 2.4, tiers: 13, cell: 'fir2', bark: '#8a7a68' }); },
  dead(r) {
    const tall = 9, B = [[0, -0.6, 0, 0.3, 5, 0.1, 0.34, 0.2], [0.3, 5, 0.1, 0.1, 9, 0.5, 0.2, 0.07]]; for (let i = 0; i < 7; i++) { const a = i * 2.4, h = 2.8 + i * 0.75, d = 2.4 - i * 0.18; B.push([0.25, h, 0.1, Math.cos(a) * d, h + 1.1, Math.sin(a) * d, 0.1, 0.03]); }
    const draw = (s) => { const g = new Greens(); for (const b of B) g.limb(b, s, LAYER.bark, '#8d857a', tall); return g.geometry(); }; return { tall, wide: 5, bones: B, near: draw(7), mid: draw(4) };
  },
  cactus(r) {
    const tall = 5, B = [[0, -0.4, 0, 0, 4.6, 0, 0.32, 0.27], [0.2, 1.9, 0, 1, 2.1, 0, 0.17, 0.17], [1, 2.1, 0, 1.05, 3.5, 0, 0.18, 0.15], [-0.2, 2.6, 0, -0.85, 2.75, 0, 0.15, 0.15], [-0.85, 2.75, 0, -0.9, 3.7, 0, 0.16, 0.13]];
    const draw = (s) => { const g = new Greens(); for (const b of B) { g.limb(b, s, LAYER.cloth, '#6f8a52', 99); g.tube([b[3], b[4], b[5]], [b[3], b[4] + b[7] * 0.8, b[5]], b[7], b[7] * 0.35, { layer: LAYER.cloth, color: '#7d9a5e', sides: s }); } return g.geometry(); }; return { tall, wide: 2.8, bones: B, near: draw(11), mid: draw(5) };
  },
};
function broadleaf(r, { tall, trunk, fork, spread, cells, n, size, layer, bark, lean = 0.5, flat = 0.62, light = 1 }) {
  const B = [[0, -0.8, 0, lean * 0.4, fork, 0, trunk * 1.25, trunk * 0.85], [lean * 0.4, fork, 0, lean, tall * 0.78, 0.2, trunk * 0.85, trunk * 0.35]], tips = [V(lean, tall * 0.8, 0.2)], k = 5; for (let i = 0; i < k; i++) { const a = i * 2.4 + r.range(-0.3, 0.3), h = fork + (tall * 0.62 - fork) * (i / k), d = spread * r.range(0.62, 0.95), y = h + tall * r.range(0.12, 0.22); B.push([lean * h / tall, h, 0.05, lean * 0.5 + Math.cos(a) * d, y, Math.sin(a) * d, trunk * 0.42, trunk * 0.2]); tips.push(V(lean * 0.5 + Math.cos(a) * d, y, Math.sin(a) * d)); }
  const L = LAYER[layer], centre = V(lean * 0.8, tall * 0.74, 0), draw = (full) => { const g = new Greens(); for (const [i, b] of B.entries()) if (full || i < 5) g.limb(b, i < 2 ? (full ? 9 : 5) : full ? 6 : 3, L, bark, tall); crown(g, mulberry(3), cells[0], centre, spread, tall * flat * 0.5, full ? Math.round(n * 0.55) : 7, full ? size : size * 1.7, { light }); tips.forEach((p, i) => crown(g, mulberry(i + 20), cells[i % cells.length], p, spread * 0.42, spread * 0.3, full ? Math.round(n * 0.08) : 1, full ? size * 0.85 : size * 1.4, { light })); return g.geometry(); };
  return { tall: tall * 1.08, wide: spread * 2.7, bones: B, near: draw(true), mid: draw(false) };
}
function conifer(r, { tall, trunk, wide, tiers, cell, bark }) {
  const B = [[0, -0.8, 0, 0, tall * 0.55, 0, trunk, trunk * 0.6], [0, tall * 0.55, 0, 0, tall * 0.97, 0, trunk * 0.6, 0.03]]; for (let i = 0; i < 6; i++) { const a = i * 2.4, h = 1.8 + i * 1.5; B.push([0, h, 0, Math.cos(a) * wide * 0.62, h + 0.15, Math.sin(a) * wide * 0.62, 0.075, 0.04]); }
  const draw = (full) => { const g = new Greens(), n = full ? tiers : 8; for (const [i, b] of B.entries()) if (full || i < 2) g.limb(b, i < 2 ? (full ? 8 : 4) : 4, LAYER.bark, bark, tall); for (let i = 0; i < n; i++) { const k = i / (n - 1), y = tall * (0.14 + 0.78 * k), w = wide * (1 - k) ** 0.85 + 0.4, m = full ? (k > 0.75 ? 5 : 8) : 5; for (let j = 0; j < m; j++) { const a = j / m * TAU + i * 1.3, d = V(Math.cos(a), 0.12 - 0.5 * (1 - k), Math.sin(a)).normalize().multiplyScalar(w * 1.12); g.card(cell, V(0, y, 0), V(-Math.sin(a), 0.1, Math.cos(a)).multiplyScalar(w * (full ? 0.72 : 1.15)), d, { round: V(0, y - 2.2, 0), flutter: 0.22, stiff: 0.04 + 0.2 * k * k, colour: shade(0.72 + 0.4 * k) }); } } for (const a of [0.4, 1.97]) g.card(cell === 'fir' ? 'pine' : 'pine2', V(0, tall * 0.07, 0), V(Math.cos(a), 0, Math.sin(a)).multiplyScalar(wide * 1.7), V(0, tall * 0.92, 0), { round: V(0, tall * 0.2, 0), flutter: 0.2, stiff: 0, colour: shade(0.6) }); const s = tall * 0.13; for (const a of [0, 1.57]) g.card(cell, V(0, tall * 0.89, 0), V(Math.cos(a) * s * 0.5, 0, Math.sin(a) * s * 0.5), V(0, s, 0), { round: V(0, tall * 0.7, 0), stiff: 0.25, colour: shade(1.1) }); return g.geometry(); };
  return { tall: tall * 1.03, wide: wide * 2.2, bones: B, near: draw(true), mid: draw(false) };
}

/** Low plants: how high and wide, and how they are put together: 'fan' leans out all round, 'tuft' is a few crossed cards. */
const LOW = {
  fern: { cell: 'fern', h: 1.1, w: 0.42, form: 'fan', n: 9, cup: 0.5 }, fern2: { cell: 'fern2', h: 1.5, w: 0.5, form: 'fan', n: 8, cup: 0.7 }, bush: { cell: 'bush', h: 1.5, w: 1.7, form: 'tuft', n: 4, tone: '#6f8a4e' }, broad: { cell: 'broad', h: 0.75, w: 1.4, form: 'tuft', n: 4 }, broad2: { cell: 'broad2', h: 0.95, w: 1.8, form: 'tuft', n: 4 }, calathea: { cell: 'calathea', h: 1.15, w: 1.2, form: 'tuft', n: 4 }, aloe: { cell: 'aloe', h: 0.7, w: 1.3, form: 'tuft', n: 3 }, flowers: { cell: 'flowers', h: 0.9, w: 0.5, form: 'tuft', n: 4 },
  grass: { cell: 'grass', h: 0.55, w: 0.8, form: 'tuft', n: 3 }, reeds: { cell: 'reeds', h: 1.5, w: 1.2, form: 'tuft', n: 3 }, nettle: { cell: 'nettle', h: 1, w: 0.5, form: 'tuft', n: 4 }, dry: { cell: 'dry', h: 0.75, w: 0.9, form: 'tuft', n: 3 }, sapling: { cell: 'pachira', h: 2.6, w: 2.4, form: 'tuft', n: 3 }, babypalm: { cell: 'palm', h: 2.6, w: 1.2, form: 'fan', n: 7, cup: 1.3 }, babyfir: { cell: 'pine', h: 2.2, w: 1.1, form: 'tuft', n: 3 },
};
function lowPlant({ h, w, form, n, cup = 0, cell, tone = shade(1) }) {
  const g = new Greens(); for (let i = 0; i < n; i++) { const a = i / n * (form === 'fan' ? TAU : Math.PI) + 0.3, c = Math.cos(a), s = Math.sin(a), lift = form === 'fan' ? 0.75 + (i % 3) * 0.35 : 1; if (form === 'fan') g.card(cell, V(c * 0.05, -0.03, s * 0.05), V(-s * w, 0, c * w), V(c, lift, s).normalize().multiplyScalar(h * 1.15), { rows: 3, cup, round: V(0, -h, 0), flutter: 0.16, stiff: 0, colour: tone }); else g.card(cell, V(-s * 0.12 * (i % 2 ? 1 : -1), -0.05, c * 0.12 * (i % 2 ? 1 : -1)), V(c * w, 0, s * w), V(-s * 0.18 * (i % 2 ? 1 : -1), h, c * 0.18 * (i % 2 ? 1 : -1)), { round: V(0, -h * 0.8, 0), flutter: 0.14, stiff: 0, colour: tone }); } return g.geometry();
}

// ---- the forest of one map --------------------------------------------------------------------------------
const SQUARE = 16, M4 = new THREE.Matrix4();
let materials = null; const cache = new Map();
const stuff = () => materials ??= { plant: plantMaterial(), shadow: plantShadow() };
const kindOf = (name) => { let k = cache.get(name); if (!k) { k = LOW[name] ? { low: true, tall: LOW[name].h, wide: LOW[name].w * 1.2, near: lowPlant(LOW[name]), cell: LOW[name].cell } : KINDS[name](mulberry(name.length * 77 + name.charCodeAt(0))); k.name = name; cache.set(name, k); } return k; };

export class Flora {
  /** what: [{ kind, n: how many per hectare, near: metres they like to keep apart, where(x, z, ground, road): 0..1 chance, size: [lo, hi], tint }]. */
  constructor(map, terrain, world, blocked) {
    this.group = new THREE.Group(); this.kinds = new Map(); this.eye = V(1e9, 0, 0); this.look = V(); const R = mulberry(map.seed || 7), limit = map.limit + (map.beyond ?? 0), g = {}, taken = new Map(), key = (x, z) => Math.floor(x / 4) * 5000 + Math.floor(z / 4); this.count = 0;
    const hue = new THREE.Color();
    for (const w of map.flora) {
      const kind = kindOf(w.kind), slot = this.#slot(w.kind, kind), total = Math.round(w.n * Math.PI * limit * limit / 10000);
      for (let i = 0; i < total; i++) {
        const a = R() * TAU, d = Math.sqrt(R()) * limit, x = Math.cos(a) * d, z = Math.sin(a) * d; terrain.ground(x, z, g); if (g.h < (w.above ?? terrain.water + 0.1) || g.h > (w.below ?? 1e9) || g.ny < (w.flat ?? 0.75)) continue; const road = terrain.roadAt(x, z); if (road < (w.clear ?? (kind.low ? 0.6 : 2.2)) || R() > (w.where ? w.where(x, z, g, road) : 1)) continue; if (d < map.limit + 4 && blocked(x, z, kind.low ? 0.3 : 1.2)) continue;
        if (!kind.low) { const apart = w.near ?? 5; let ok = true; for (let q = -2; q <= 2 && ok; q++) for (let p = -2; p <= 2 && ok; p++) for (const t of taken.get(key(x + p * 4, z + q * 4)) || []) if ((t[0] - x) ** 2 + (t[1] - z) ** 2 < Math.min(apart, 8) ** 2) { ok = false; break; } if (!ok) continue; const k = key(x, z); taken.get(k)?.push([x, z]) ?? taken.set(k, [[x, z]]); }
        const s = R.range(...(w.size || [0.8, 1.2])), yaw = R() * TAU, light = R.range(0.82, 1.12); hue.set(w.tint || '#ffffff').multiplyScalar(light); if (w.vary) hue.lerp(new THREE.Color(w.vary), R() * 0.8); this.#plant(slot, x, g.h - (kind.low ? 0.02 : 0.15), z, yaw, s, hue, w.solid === false || d > map.limit ? null : world);
      }
    }
    for (const p of map.trees || []) { const kind = kindOf(p.kind); this.#plant(this.#slot(p.kind, kind), p.x, p.y ?? terrain.heightAt(p.x, p.z) - 0.15, p.z, p.yaw || 0, p.size || 1, hue.set(p.tint || '#ffffff'), world); }
  }
  #slot(name, kind) { let s = this.kinds.get(name); if (!s) { s = { kind, squares: new Map(), n: 0 }; this.kinds.set(name, s); } return s; }
  #plant(slot, x, y, z, yaw, s, hue, world) {
    const k = Math.floor(x / SQUARE) * 1000 + Math.floor(z / SQUARE); let q = slot.squares.get(k); if (!q) slot.squares.set(k, q = { x: (Math.floor(x / SQUARE) + 0.5) * SQUARE, z: (Math.floor(z / SQUARE) + 0.5) * SQUARE, list: [] }); q.list.push({ x, y, z, yaw, s, r: hue.r, g: hue.g, b: hue.b }); slot.n++; this.count++;
    if (world && slot.kind.bones) { const c = Math.cos(yaw) * s, n = Math.sin(yaw) * s, at = (a, b, d) => V(x + a * c + d * n, y + b * s, z - a * n + d * c); for (const b of slot.kind.bones) world.cone(at(b[0], b[1], b[2]), at(b[3], b[4], b[5]), b[6] * s, b[7] * s); }
  }
  /** Where the big trees are, for the shade on the ground and for the helpers that find their way. */
  *trees() { for (const s of this.kinds.values()) if (!s.kind.low) for (const q of s.squares.values()) for (const t of q.list) yield [t.x, t.z, s.kind.wide * t.s * 0.42, s.kind, t]; }

  /** level: 0 to 2, how much there is to see. renderer: takes the far pictures. */
  build(renderer, level) {
    this.level = level; this.far = [[18, 44], [28, 66], [40, 95]][level]; this.lowFar = [[10, 26], [16, 42], [24, 62]][level]; const { plant, shadow } = stuff(); this.#shoot(renderer); const make = (geo, most, cast) => { const m = new THREE.InstancedMesh(geo, plant, most); m.instanceColor = new THREE.InstancedBufferAttribute(new Float32Array(most * 3), 3); m.instanceMatrix.setUsage(THREE.DynamicDrawUsage); m.instanceColor.setUsage(THREE.DynamicDrawUsage); m.frustumCulled = false; m.count = 0; m.castShadow = cast; m.receiveShadow = true; m.customDepthMaterial = shadow; m.matrixAutoUpdate = false; this.group.add(m); return m; };
    for (const s of this.kinds.values()) { s.near = make(s.kind.near, Math.min(s.n, s.kind.low ? 1200 : 160), !s.kind.low); if (!s.kind.low) s.mid = make(s.kind.mid, Math.min(s.n, 700), level > 1); }
    let trees = 0; for (const s of this.kinds.values()) trees += s.n; this.boards = this.#boards(Math.min(trees, 9000)); this.group.add(this.boards);
  }
  /** One picture of every kind, seen from the side. */
  #shoot(renderer) {
    const kinds = [...this.kinds.values()], cols = 8, rows = Math.max(1, Math.ceil(kinds.length / cols)), side = 256, rt = this.rt = new THREE.WebGLRenderTarget(cols * side, rows * side, { colorSpace: THREE.NoColorSpace, generateMipmaps: true, minFilter: THREE.LinearMipmapLinearFilter, anisotropy: 2 }); rt.texture.userData = {}; const plain = this.#plain();
    const scene = new THREE.Scene(), cam = new THREE.OrthographicCamera(-1, 1, 1, -1, 0.1, 200), was = [renderer.getRenderTarget(), renderer.toneMapping, renderer.xr.enabled, renderer.getClearColor(new THREE.Color()), renderer.getClearAlpha(), renderer.shadowMap.enabled, renderer.autoClear]; scene.add(new THREE.HemisphereLight('#ffffff', '#5a5a50', 2.4)); const keep = [AIR.uSnow.value, AIR.uWind.value, AIR.uSunColor.value.clone()]; AIR.uSnow.value = 0; AIR.uWind.value = 0; AIR.uSunColor.value.set(0, 0, 0); renderer.toneMapping = THREE.NoToneMapping; renderer.xr.enabled = false; renderer.setClearColor(0x000000, 0); renderer.autoClear = false; renderer.setRenderTarget(rt); renderer.clear();
    const m = new THREE.InstancedMesh(kinds[0].kind.near, plain, 1); m.instanceColor = new THREE.InstancedBufferAttribute(new Float32Array([1, 1, 1]), 3); m.setMatrixAt(0, M4.identity()); m.frustumCulled = false; scene.add(m);
    kinds.forEach((s, i) => { const k = s.kind, size = Math.max(k.tall, k.wide) * 1.08, x = k.shift || 0; const e = 3 / side; s.board = [(i % cols + e) / cols, (Math.floor(i / cols) + e) / rows, (1 - e * 2) / cols, (1 - e * 2) / rows]; s.span = size * (1 - e * 2); s.off = x; m.geometry = k.near; cam.left = -size / 2; cam.right = size / 2; cam.bottom = -size * e; cam.top = size * (1 - e); cam.position.set(x, 0, 60); cam.lookAt(x, 0, 0); cam.updateProjectionMatrix(); rt.viewport.set(i % cols * side, Math.floor(i / cols) * side, side, side); renderer.setRenderTarget(rt); renderer.render(scene, cam); });
    [AIR.uSnow.value, AIR.uWind.value] = keep; AIR.uSunColor.value.copy(keep[2]); renderer.setRenderTarget(was[0]); renderer.toneMapping = was[1]; renderer.xr.enabled = was[2]; renderer.setClearColor(was[3], was[4]); renderer.autoClear = was[6]; m.dispose(); plain.dispose();
  }
  /** The plants' material for taking their picture: a leaf is there or it is not. */
  #plain() { const m = plantMaterial({ cut: true }); return m; }
  #boards(most) {
    const geo = new THREE.InstancedBufferGeometry(); geo.setAttribute('position', new THREE.BufferAttribute(new Float32Array([-0.5, 0, 0, 0.5, 0, 0, 0.5, 1, 0, -0.5, 1, 0]), 3)); geo.setAttribute('normal', new THREE.BufferAttribute(new Float32Array([0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0]), 3)); geo.setIndex([0, 1, 2, 0, 2, 3]); const attr = (n, k) => { const a = new THREE.InstancedBufferAttribute(new Float32Array(most * k), k); a.setUsage(THREE.DynamicDrawUsage); geo.setAttribute(n, a); return a; }; this.bAt = attr('bAt', 4); this.bCell = attr('bCell', 4); this.bHue = attr('bHue', 3); geo.instanceCount = 0;
    const m = new THREE.MeshLambertMaterial({ side: THREE.DoubleSide, alphaToCoverage: true }), tex = this.rt.texture; m.onBeforeCompile = (s) => { Object.assign(s.uniforms, { tBoard: { value: tex }, uFogSun: AIR.uFogSun, uSunWorld: AIR.uSunWorld, uSnow: AIR.uSnow });
      s.vertexShader = 'attribute vec4 bAt, bCell; attribute vec3 bHue; varying vec2 vB; varying vec3 vHue; varying float vY;\n' + s.vertexShader.replace('#include <beginnormal_vertex>', 'vec2 to_ = normalize(cameraPosition.xz - bAt.xz + vec2(.001)); vec3 objectNormal = normalize(vec3(to_.x * .55, .85, to_.y * .55));').replace('#include <begin_vertex>', 'vec3 transformed = bAt.xyz + vec3(to_.y * position.x, position.y, -to_.x * position.x) * bAt.w; vB = bCell.xy + vec2(position.x + .5, position.y) * bCell.zw; vHue = bHue; vY = position.y;');
      s.fragmentShader = 'uniform sampler2D tBoard; uniform float uSnow; varying vec2 vB; varying vec3 vHue; varying float vY;\n' + s.fragmentShader.replace('#include <map_fragment>', 'vec4 l = texture2D(tBoard, vB); float a = clamp((l.a - .42) / max(fwidth(l.a), .05) + .5, 0., 1.); if (a < .08) discard; diffuseColor = vec4(l.rgb / max(l.a, .05) * vHue * 1.15, a); if (uSnow > .3) diffuseColor.rgb = mix(diffuseColor.rgb, vec3(.62, .68, .76), uSnow * .5 * smoothstep(.1, .5, dot(l.rgb, vec3(1.))));'); };
    m.customProgramCacheKey = () => 'board'; this.boardMat = m; const mesh = new THREE.Mesh(geo, m); mesh.frustumCulled = false; mesh.matrixAutoUpdate = false; mesh.receiveShadow = false; return mesh;
  }
  /** Decides what is drawn how, from where we stand and look. Cheap enough to call every frame: it only acts when the view has really changed. */
  update(eye, dir, force) {
    if (!force && this.eye.distanceToSquared(eye) < 2.2 && this.look.dot(dir) > 0.985) return; this.eye.copy(eye); this.look.copy(dir); const flat = Math.hypot(dir.x, dir.z), fx = dir.x / (flat || 1), fz = dir.z / (flat || 1), wide = flat < 0.45, [near, mid] = this.far, [ln, lm] = this.lowFar, A = this.bAt.array, C = this.bCell.array, H = this.bHue.array; let b = 0; const most = this.bAt.count;
    for (const s of this.kinds.values()) {
      const low = s.kind.low, n1 = (low ? ln : near) ** 2, n2 = (low ? lm : 1e9) ** 2, m2 = mid ** 2, reach = low ? lm : 1e9; let n = 0, m = 0; const N = s.near, M = s.mid, nm = N.instanceMatrix.array, nc = N.instanceColor.array, nMost = N.instanceMatrix.count, mm = M?.instanceMatrix.array, mc = M?.instanceColor.array, mMost = M ? M.instanceMatrix.count : 0;
      for (const q of s.squares.values()) {
        const dx = q.x - eye.x, dz = q.z - eye.z, dq = Math.hypot(dx, dz); if (dq > reach + 12) continue; const seen = wide || dq < 26 || (dx * fx + dz * fz) > dq * 0.42 - 14; if (!seen && (low || dq > near + 14)) continue;
        for (const t of q.list) { const d2 = (t.x - eye.x) ** 2 + (t.z - eye.z) ** 2; if (d2 > n2) continue;
          if (d2 < n1 && n < nMost) { write(nm, n * 16, t); nc[n * 3] = t.r; nc[n * 3 + 1] = t.g; nc[n * 3 + 2] = t.b; n++; }
          else if (!low && d2 < m2 && m < mMost) { write(mm, m * 16, t); mc[m * 3] = t.r; mc[m * 3 + 1] = t.g; mc[m * 3 + 2] = t.b; m++; }
          else if (b < most && seen) { const e = b * 4, off = s.off * t.s; A[e] = t.x + Math.cos(t.yaw) * off; A[e + 1] = t.y; A[e + 2] = t.z - Math.sin(t.yaw) * off; A[e + 3] = s.span * t.s; C.set(s.board, e); H[b * 3] = t.r; H[b * 3 + 1] = t.g; H[b * 3 + 2] = t.b; b++; } }
      }
      N.count = n; N.visible = n > 0; touch(N.instanceMatrix, n * 16); touch(N.instanceColor, n * 3); if (M) { M.count = m; M.visible = m > 0; touch(M.instanceMatrix, m * 16); touch(M.instanceColor, m * 3); }
    }
    this.boards.geometry.instanceCount = b; for (const [a, k] of [[this.bAt, 4], [this.bCell, 4], [this.bHue, 3]]) touch(a, b * k);
  }
  dispose() { this.rt?.dispose(); this.boards?.geometry.dispose(); this.boardMat?.dispose(); for (const s of this.kinds.values()) { s.near?.dispose(); s.mid?.dispose(); } }
}
const touch = (a, n) => { a.clearUpdateRanges(); if (n) { a.addUpdateRange(0, n); a.needsUpdate = true; } };
const write = (m, i, t) => { const c = Math.cos(t.yaw) * t.s, s = Math.sin(t.yaw) * t.s; m[i] = c; m[i + 1] = 0; m[i + 2] = -s; m[i + 3] = 0; m[i + 4] = 0; m[i + 5] = t.s; m[i + 6] = 0; m[i + 7] = 0; m[i + 8] = s; m[i + 9] = 0; m[i + 10] = c; m[i + 11] = 0; m[i + 12] = t.x; m[i + 13] = t.y; m[i + 14] = t.z; m[i + 15] = 1; };

