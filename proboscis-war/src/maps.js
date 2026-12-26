// The places the war is fought over: forest, trenches and hills take turns online, the islands are for ships, and the others are there for your own battles. Both halves of a map are the same, turned round, so neither army has it easier.
// x and z are metres from the middle; the red base lies on the side of -x, the blue one on the side of +x.
import { fbm, ridge } from './terrain.js';
import { noise2, smooth, lerp, mulberry } from './rng.js';
import * as S from './structures.js';
import { GLOW } from './surfaces.js';

const { PI, hypot, sin, cos, abs, max, min } = Math;
/** The same on both halves. */
const even = (f) => (x, z) => (f(x, z) + f(-x, -z)) / 2;
const turned = (p) => [-p[0], -p[1], p[2]].slice(0, p.length);
const hills = (scale, o, sx = 3.1, sz = 7.7) => even((x, z) => fbm(x * scale + sx, z * scale + sz, o));
const near = (x, z, list, r) => { let m = 1; for (const q of list) m = min(m, smooth(r * 0.75, r * 1.15, hypot(x - q.x, z - q.z))); return m; };
/** Mountains round the edge that nobody gets over. */
const rim = (x, z, limit, high, bumps = 0.5) => { const r = hypot(x, z); return smooth(limit - 10, limit + 12, r) * high * (1 - bumps + bumps * 2 * noise2(x * 0.035 + 4, z * 0.035 + 9)); };

/** Bases, zones and the roads between them, from one half of the map. A and B are zones on the red side; D and E lie opposite. */
function layout({ base, a, b, main, north, width = 7, above, surface }) {
  const yaw = Math.atan2(-base[0], -base[1]), out = (d, s = 0) => [base[0] + sin(yaw) * d + cos(yaw) * s, base[1] + cos(yaw) * d - sin(yaw) * s], gate = [...out(26), ...(base[2] !== undefined ? [base[2]] : [])], o = { width, above, surface }, m = [gate, ...main], n = [gate, ...north, turned(gate)];
  return { bases: [{ x: base[0], z: base[1], yaw }, { x: -base[0], z: -base[1], yaw: yaw + PI }], zones: [{ id: 'A', x: a[0], z: a[1], r: 10 }, { id: 'B', x: b[0], z: b[1], r: 10 }, { id: 'C', x: 0, z: 0, r: 13 }, { id: 'D', x: -b[0], z: -b[1], r: 10 }, { id: 'E', x: -a[0], z: -a[1], r: 10 }],
    roads: [{ pts: m, ...o }, { pts: m.map(turned), ...o }, { pts: n, ...o }, { pts: n.map(turned).reverse(), ...o }, ...[1, -1].map((s) => ({ pts: [[(base[0] + sin(yaw) * 26) * s, (base[1] + cos(yaw) * 26) * s, ...(base[2] !== undefined ? [base[2]] : [])], [(base[0] - sin(yaw) * 6) * s, (base[1] - cos(yaw) * 6) * s, ...(base[2] !== undefined ? [base[2]] : [])]], ...o, width: 8 }))] };
}
const plots = (L, y, soft = 14) => L.bases.map((b) => ({ x: b.x, z: b.z, w: 66, d: 58, yaw: b.yaw, y, soft }));
/** A ring road round the middle. */
const ring = (r, width, extra = {}) => ({ pts: Array.from({ length: 17 }, (_, i) => [cos(i / 8 * PI) * r, sin(i / 8 * PI) * r]), width, ...extra });

// ---- 1. jungle: the main map ----------------------------------------------------------------------------
const J = layout({ base: [-152, 0], a: [-74, 62], b: [-64, -60], main: [[-100, 9], [-66, -5], [-52, -1, 1.6], [-44, 0, 1.5]], north: [[-110, 40], [-74, 50], [-36, 100], [22, 108], [60, 90], [92, 62], [112, 34]] });
const jungleHills = hills(0.013, 4), riverX = (z) => 30 * sin(z * 0.02);
const jungle = {
  id: 'jungle', name: 'Jungle', kind: 'Dense jungle', blurb: 'Rivers, a lost temple and rope bridges high in the trees.', size: 440, limit: 205, water: -1.5, beyond: 12, seed: 11, earth: 'earth', ...J, roads: [...J.roads, ring(16.5, 5)],
  height(x, z) {
    const r = hypot(x, z), d = abs(x - riverX(z)), ford = smooth(9, 3, abs(abs(z) - 106)), channel = (1 - smooth(6, 14, d)) * smooth(24, 32, r), moat = 1 - smooth(4, 10, abs(r - 33)), wet = max(channel, moat), h = 2.2 + (jungleHills(x, z) - 0.42) * 30 * smooth(20, 70, r) + rim(x, z, 205, 34);
    return lerp(h, lerp(-3.8, -1.85, ford), wet);
  },
  flats: [...plots(J, 3.4), { x: 0, z: 0, r: 21, y: 1.4, soft: 6 }, ...J.zones.filter((z) => z.id !== 'C').map((z) => ({ x: z.x, z: z.z, r: 13, soft: 9 }))],
  ground: { layers: ['jungle', 'moss', 'mud', 'rock'], tints: ['#ffffff', '#e4f0d4', '#f0e4d6', '#c9cfb8'], tile: [0.34, 0.3, 0.28, 0.15] },
  cover: (x, z, g, road) => { const n = noise2(x * 0.09, z * 0.09); return [smooth(0.42, 0.7, noise2(x * 0.045 + 9, z * 0.045)) * 0.9, max(smooth(1.6, -0.4, road + n * 1.4), smooth(-0.4, -1.3, g.h + n * 0.5)), 0]; },
  sky: { zenith: '#3f7fb8', haze: '#c4d6c4', ground: '#4e5a34', sun: '#ffefcc', fog: 0.0054, weather: ['clear', 'clear', 'cloudy', 'rain', 'storm', 'mist', 'clear'], start: 0.36 }, sounds: 'jungle',
  trees: [[15, -17], [44, -27], [63, -47]].flatMap(([x, z], i) => [{ kind: 'kapok', x, z, yaw: i, size: 1 }, { kind: 'kapok', x: -x, z: -z, yaw: i + PI, size: 1 }]),
  flora: (() => { const Z = J.zones, away = (x, z) => near(x, z, Z, 13), patch = (s, a, b) => (x, z) => smooth(a, b, noise2(x * s + 40, z * s + 3)); return [
    { kind: 'kapok', n: 9, near: 8, clear: 3.5, size: [0.75, 1.1], where: (x, z) => away(x, z), tint: '#cfe8b4' }, { kind: 'jungle', n: 62, near: 5, size: [0.75, 1.25], where: away, tint: '#c4e2ae', vary: '#eaf0b8' }, { kind: 'jungleB', n: 56, near: 4.2, size: [0.7, 1.15], where: away, vary: '#d8e8a0' }, { kind: 'palm', n: 20, near: 4, size: [0.7, 1.1], where: away }, { kind: 'banana', n: 46, near: 2.4, clear: 1.6, where: (x, z) => near(x, z, Z, 9), solid: false },
    { kind: 'sapling', n: 165, where: patch(0.06, 0.4, 0.6), solid: false, tint: '#e8f0d0' }, { kind: 'fern2', n: 345, size: [0.8, 1.5] }, { kind: 'fern', n: 630, size: [0.8, 1.5], where: patch(0.08, 0.3, 0.55) }, { kind: 'broad', n: 630, size: [0.8, 1.6] }, { kind: 'broad2', n: 345, size: [0.8, 1.5], where: patch(0.05, 0.4, 0.6) }, { kind: 'calathea', n: 345, size: [0.8, 1.6] }, { kind: 'babypalm', n: 135, size: [0.7, 1.2] }, { kind: 'grass', n: 630, tint: '#cfe8a0', where: patch(0.07, 0.35, 0.5) }, { kind: 'flowers', n: 69, where: patch(0.1, 0.55, 0.7) }, { kind: 'reeds', n: 285, below: 0.2, above: -1.9, tint: '#c8dc9a', flat: 0.6 }]; })(),
  build(k, m) {
    m.put(0, 0, 0, () => { S.temple(k); }); for (const [x, z, y] of [[-14.5, 9, -1.1], [14.5, -9, 2]]) m.put(x, z, y, () => S.idol(k, 0.95)); m.twin(10.5, 14, 0, () => S.pillar(k, 4.4, 0.45)); m.twin(-3, 20, 0.3, () => S.pillar(k, 2.2, 0.45, '#a3a08a', true)); m.twin(-12, 17, 0, () => S.pillar(k, 3.4, 0.45, '#a3a08a', true));
    m.span(-33, 0, PI / 2, 24, 6.4, 1.5); m.span(33, 0, PI / 2, 24, 6.4, 1.5);
    const deck = 8.2, path = [[15, -17], [44, -27], [63, -47]]; for (const s of [1, -1]) { path.forEach(([x, z], i) => { m.at(x * s, m.y(x, z) + deck, z * s, 0, () => S.lookout(k, 0, 3.3, { hole: 0.85, roof: i !== 1 })); }); for (let i = 0; i < 2; i++) { const [ax, az] = path[i], [bx, bz] = path[i + 1], L = hypot(bx - ax, bz - az), ux = (bx - ax) / L * 3.2, uz = (bz - az) / L * 3.2; k.push(0, 0, 0); S.ropeBridge(k, [(ax + ux) * s, m.y(ax, az) + deck + 0.05, (az + uz) * s], [(bx - ux) * s, m.y(bx, bz) + deck + 0.05, (bz - uz) * s], { sag: 1.8 }); k.pop(); } }
    // the village and its neighbours
    m.twin(-86, 70, 2.2, () => S.hut(k, 5, 4.4, { seed: 1 })); m.twin(-74, 78, PI, () => S.hut(k, 6, 5, { seed: 2 })); m.twin(-88, 55, 1.4, () => S.hut(k, 4.6, 4, { seed: 3 })); m.twin(-51, 65, -2.0, () => S.hut(k, 5, 4.4, { seed: 4 })); m.twin(-66, 57, 0.3, () => S.crates(k, 4)); m.twin(-80, 63, 0, () => S.sandbags(k, 5, 4)); m.twin(-77, 69, 0.4, () => S.sandbags(k, 4, 4));
    // the wreck, and the radio post opposite
    m.twin(-60, -60, 0.6, () => { S.cargoPlane(k, { broken: true, color: '#7f8872' }); }); m.twin(-46, -46, 0, () => S.crates(k, 8)); m.twin(-74, -52, 0.4, () => S.nest(k)); m.twin(-53, -66, 1, () => S.drums(k, 6)); m.twin(-88, -82, 2.4, () => S.log(k, 7)); m.twin(-84, -42, 0, () => S.tower(k, 6));
    m.twin(-104, 22, 1, () => S.bunker(k, 7, 5, { slit: 'nw' })); m.twin(-46, -17, 0, () => S.nest(k)); m.twin(-34, 60, 0.7, () => S.log(k, 6, 0.5)); m.twin(-20, 74, 0.2, () => S.rock(k, 2.4, 5, { color: '#a2a58e' })); m.twin(-100, -24, 0.4, () => S.rock(k, 3, 8, { color: '#a2a58e' })); m.twin(-24, -80, 1.8, () => S.hut(k, 5, 4.4, { seed: 5 })); m.twin(-120, 74, 0, () => S.rock(k, 4, 9, { color: '#a2a58e' })); m.twin(-15, 50, 0.9, () => S.rock(k, 2, 4, { color: '#a2a58e' })); m.twin(-48, 34, 0.9, () => S.crates(k, 12)); m.twin(-120, -60, 0.4, () => S.tower(k, 7.5));
    m.bases({ hut: '#6b7350' }); m.scatter(34, (r) => S.rock(k, r.range(0.6, 1.7), 1 + Math.floor(r() * 99), { color: '#9da28a' }), 3); m.scatter(16, (r) => S.log(k, r.range(3, 6), r.range(0.25, 0.45)), 4);
  },
};

// ---- 2. desert ----------------------------------------------------------------------------------------------
const D = layout({ base: [-150, 0], a: [-72, 70], b: [-70, -66], main: [[-96, -8], [-62, 4], [-44, 0]], north: [[-116, 42], [-72, 56], [-24, 92], [26, 88], [70, 80], [112, 40]], width: 8 });
const dunes = even((x, z) => ridge(x * 0.011 + z * 0.004, z * 0.017, 3)), swell = hills(0.02, 3);
const desert = {
  id: 'desert', name: 'Desert', kind: 'Desert military base', blurb: 'A walled base in the dunes, two old towns and an oil field.', size: 440, limit: 205, beyond: 12, seed: 23, earth: 'earth', ...D,
  height: (x, z) => { const r = hypot(x, z); return (dunes(x, z) - 0.55) * 22 * smooth(48, 95, r) + (swell(x, z) - 0.45) * 5 + rim(x, z, 205, 40, 0.35) + smooth(178, 205, r) * 5; },
  flats: [...plots(D, 2), { x: 0, z: 0, w: 92, d: 78, y: 0.8, soft: 16 }, ...D.zones.filter((z) => z.id !== 'C').map((z) => ({ x: z.x, z: z.z, r: 26, soft: 14 }))],
  ground: { layers: ['sand', 'gravel', 'dirt', 'canyon'], tints: ['#ffffff', '#efd9b4', '#e8c696', '#ffffff'], tile: [0.22, 0.3, 0.3, 0.12] },
  cover: (x, z, g, road) => [max(smooth(0.6, 0.8, noise2(x * 0.03, z * 0.03)) * 0.7, smooth(50, 38, max(abs(x), abs(z) * 1.2)) * 0.8), smooth(2, -1, road + noise2(x * 0.1, z * 0.1) * 2), 0],
  sky: { zenith: '#3a7cc6', haze: '#e2d3b4', ground: '#8f7447', sun: '#fff0cf', fog: 0.0034, weather: ['clear', 'clear', 'dust', 'clear', 'sandstorm', 'cloudy'], start: 0.42 }, sounds: 'desert',
  flora: [{ kind: 'cactus', n: 7, near: 6, size: [0.7, 1.4], where: (x, z) => near(x, z, D.zones, 26) * smooth(52, 62, hypot(x, z)) }, { kind: 'acacia', n: 5, near: 8, size: [0.7, 1.2], tint: '#f0e0b0', where: (x, z) => near(x, z, D.zones, 20) * smooth(52, 62, hypot(x, z)) }, { kind: 'palm', n: 9, near: 3, size: [0.6, 1], where: (x, z) => smooth(34, 24, min(hypot(x + 104, z + 34), hypot(x - 104, z - 34))) }, { kind: 'dry', n: 180, size: [0.7, 1.4], where: (x, z) => smooth(0.45, 0.65, noise2(x * 0.06, z * 0.06)) }, { kind: 'aloe', n: 40, size: [0.6, 1.2] }],
  build(k, m) {
    const mud = { layer: 'wall', color: '#d0ab7a' }, W = 46, H = 39; for (const s of [-1, 1]) { m.put(0, 0, 0, () => { for (const [x, n] of [[-29, 11], [29, 11]]) k.in(x, 0, s * H, 0, () => S.tallWall(k, n + 7, 4, '#c4b08a')); for (const [z, n] of [[-23.5, 20], [23.5, 20]]) k.in(s * W, 0, z, PI / 2, () => S.tallWall(k, n, 4, '#c4b08a')); }); }
    for (const [x, z, a] of [[-38, 32, 0], [38, -32, PI], [-38, -32, 0], [38, 32, PI]]) m.put(x, z, a, () => S.tower(k, 7)); m.twin(-24, 24, PI, () => S.nissen(k, 6, 15, { color: '#b39c70', open: 'ns' })); m.twin(-28, -12, PI / 2, () => S.nissen(k, 3.8, 12, { color: '#b39c70', open: 'n' })); m.twin(10, 27, 0, () => S.container(k, { color: '#a0563c', open: true })); m.twin(14, 27, 0, () => S.container(k, { color: '#4a6a80' })); m.twin(14, 27, 0, () => S.container(k, { color: '#b08a3a', y: 2.65 })); m.twin(18, 26, 0.2, () => S.container(k, { color: '#5d6644', open: true })); m.twin(-10, 12, 0, () => S.barrier(k, 3)); m.twin(-15, 2, PI / 2, () => S.barrier(k, 3)); m.put(0, 0, 0, () => S.flagpole(k, 12)); m.twin(-7, -7, 0.6, () => S.sandbags(k, 5, 4)); m.twin(6, -10, -0.5, () => S.sandbags(k, 5, 4)); m.twin(-34, 6, 0, () => S.fuelTank(k)); m.twin(-18, -28, 0, () => S.crates(k, 2)); m.twin(-8, 33, 0, () => S.drums(k, 3)); m.twin(-2, 24, 0.3, () => S.mast(k, 16));
    const homes = [[-86, 78, 9, 8, 2], [-70, 84, 8, 8, 1], [-56, 78, 9, 7, 2], [-90, 62, 8, 9, 1], [-55, 62, 8, 8, 1], [-80, 92, 7, 7, 1]]; homes.forEach(([x, z, w, d, f], i) => m.twin(x, z, (i * 0.37) % 0.5 - 0.2, () => S.block(k, { w, d, floors: f, h: 2.9, ...mud, seed: i + 3, ruin: i === 3 ? 0.6 : 0.1 }))); m.twin(-72, 72, 0, () => S.nest(k)); m.twin(-64, 66, 0.4, () => S.crates(k, 5)); m.twin(-78, 66, 1, () => S.wreckCar(k));
    for (const [x, z, a] of [[-86, -76, 0.3], [-60, -84, 1.2], [-54, -58, 2.4], [-88, -54, -0.6]]) m.twin(x, z, a, () => S.pumpjack(k)); m.twin(-70, -84, 0, () => S.silo(k, 3, 6)); m.twin(-77, -86, 0, () => S.silo(k, 3, 6)); m.twin(-70, -58, 0.2, () => S.pipeline(k, 26)); m.twin(-66, -72, 0, () => S.sandbags(k, 5, 4)); m.twin(-76, -66, 1.4, () => S.sandbags(k, 5, 4)); m.twin(-62, -66, 0.4, () => S.drums(k, 9));
    m.twin(-30, 84, 0.5, () => S.wreckCar(k, '#8d7a5e')); m.twin(-110, -34, 0, () => S.cabin(k, 5, 4, { ...mud, roof: '#b8a07c', chimney: false })); m.twin(-100, 24, 0.8, () => S.bunker(k, 7, 5, { color: '#c0ab84', slit: 'nw' })); m.bases({ hut: '#b39c70', bag: '#cdb486', ground: '#d8b880' }); m.scatter(40, (r) => S.rock(k, r.range(0.6, 3), 1 + Math.floor(r() * 99), { layer: 'canyon', color: '#d0bfa8' }), 5);
  },
};

// ---- 3. snow ---------------------------------------------------------------------------------------------------
const N = layout({ base: [-140, 0], a: [-66, 66], b: [-62, -58], main: [[-100, 0], [-64, 12], [-34, 8], [-14, 4]], north: [[-108, 40], [-66, 54], [-24, 84], [22, 78], [62, 70], [98, 40]] });
const peaks = even((x, z) => ridge(x * 0.013 + 2, z * 0.013 + 5, 4)), drift = hills(0.03, 2);
const snow = {
  id: 'snow', name: 'Snow', kind: 'Snowy mountains', blurb: 'A listening post on a frozen summit, with blizzards on the way.', size: 400, limit: 185, beyond: 10, seed: 31, snow: 1, earth: 'earth', ...N,
  height(x, z) { const r = hypot(x, z), lake = smooth(26, 15, hypot(abs(x - 18 * Math.sign(z)) * 0.7, abs(z) - 44)); return lerp((peaks(x, z) - 0.5) * 30 * smooth(30, 80, r) + 13 * smooth(62, 12, r) + (drift(x, z) - 0.45) * 5 + rim(x, z, 185, 58), 1, lake); },
  flats: [...plots(N, 3), { x: 0, z: 0, r: 20, y: 14, soft: 16 }, ...N.zones.filter((z) => z.id !== 'C').map((z) => ({ x: z.x, z: z.z, r: 16, soft: 12 }))],
  ground: { layers: ['snow', 'gravel', 'dirt', 'rock'], tints: ['#ffffff', '#b8c0cc', '#9a9690', '#a9b0bb'], tile: [0.25, 0.3, 0.3, 0.13] },
  cover: (x, z, g, road) => { const lake = smooth(24, 17, hypot(abs(x - 18 * Math.sign(z)) * 0.7, abs(z) - 44)); return [lake * 0.75, smooth(1, -1.5, road + noise2(x * 0.12, z * 0.12) * 3.4) * 0.8, 0]; },
  sky: { zenith: '#4a86c4', haze: '#d5e0ea', ground: '#8d97a8', sun: '#fff4e2', fog: 0.0052, weather: ['clear', 'snow', 'cloudy', 'snow', 'blizzard', 'clear'], start: 0.4 }, sounds: 'wind',
  flora: (() => { const away = (x, z) => near(x, z, N.zones, 17) * smooth(20, 30, hypot(x, z)) * smooth(18, 24, hypot(abs(x - 18 * Math.sign(z)) * 0.7, abs(z) - 44)); return [{ kind: 'fir', n: 72, near: 4.5, size: [0.6, 1.2], where: away, flat: 0.7 }, { kind: 'firB', n: 60, near: 3.6, size: [0.6, 1.2], where: away, flat: 0.7 }, { kind: 'dead', n: 7, near: 5, where: away }, { kind: 'babyfir', n: 90, size: [0.5, 1.1], where: away }, { kind: 'dry', n: 60, size: [0.6, 1] }]; })(),
  build(k, m) {
    const log = { color: '#8f7458', roof: '#6a5c4e', snow: 1 }; m.put(0, 0, 0, () => S.radome(k, 5)); m.twin(-12, 6, 1.8, () => S.bunker(k, 7, 5)); m.twin(9, 12, 0.6, () => S.dish(k, 2.6)); m.twin(4, -14, 0, () => S.sandbags(k, 6, 4, { color: '#c9ccd0' })); m.twin(-15, -7, 1, () => S.crates(k, 5)); m.twin(-5, 12, 0.3, () => S.barrier(k, 2)); m.twin(16, 2, 0, () => S.mast(k, 14));
    for (const [x, z, a, w] of [[-80, 72, 1.6, 6], [-68, 82, PI, 7], [-52, 70, -1.8, 6], [-80, 56, 0.8, 6]]) m.twin(x, z, a, () => S.cabin(k, w, 5, log)); m.twin(-66, 66, 0, () => S.nest(k, 2.2, 4, { color: '#c9ccd0' })); m.twin(-58, 58, 0, () => S.logs(k, 3, 4)); m.twin(-72, 60, 0.5, () => S.crates(k, 6));
    m.twin(-84, -72, 0.8, () => S.bunker(k, 9, 6, { slit: 'nw' })); m.twin(-49, -60, 0.1, () => S.nissen(k, 3.8, 11, { color: '#7a8a94', open: 'ns' })); m.twin(-62, -52, 0, () => S.sandbags(k, 5, 4, { color: '#c9ccd0' })); m.twin(-42, -50, 0.5, () => S.fuelTank(k, 1.4, 4)); m.twin(-70, -50, 0.5, () => S.drums(k, 5)); m.twin(-60, -62, 0.9, () => S.barrier(k, 3));
    let last = null; for (let i = 0; i < 5; i++) { const x = lerp(-24, -128, i / 4), z = lerp(-20, -80, i / 4); m.twin(x, z, 1.05 - PI / 2 + PI, () => S.pylon(k, 9)); const top = [x, m.y(x, z) + 9.2, z]; if (last) for (const s of [1, -1]) for (const q of [-2.2, 2.2]) { const px = q * cos(1.05 + PI / 2), pz = -q * sin(1.05 + PI / 2); k.push(0, 0, 0); k.tube([(last[0] + px) * s, last[1], (last[2] + pz) * s], [(top[0] + px) * s, top[1], (top[2] + pz) * s], 0.05, 0.05, { layer: 'metal', color: '#444', sides: 5, caps: false }); k.pop(); } last = top; }
    m.twin(-100, 20, 1, () => S.cabin(k, 6, 5, log)); m.twin(-112, -48, 0.4, () => S.tower(k, 6.5)); m.twin(-30, 58, 0.4, () => S.cabin(k, 5, 4, log)); m.bases({ hut: '#7a8a94', bag: '#c9ccd0', ground: '#d5dae0', wall: 'concrete' }); m.scatter(46, (r) => S.rock(k, r.range(0.7, 3.2), 1 + Math.floor(r() * 99), { color: '#9aa2ad' }), 4);
  },
};

// ---- 4. city -----------------------------------------------------------------------------------------------------
const GRID = [-84, -42, 0, 42, 84], street = 9;
const C4 = layout({ base: [-138, 0], a: [-42, 63], b: [-63, -42], main: [[-96, 0], [-84, 0]], north: [[-108, 0], [-84, 0]], width: street }); C4.roads = [...GRID.flatMap((g) => [{ pts: [[g, -100], [g, 100]], width: street, level: 0 }, { pts: [[-100, g], [100, g]], width: street, level: 0 }]), { pts: [[-150, 0], [-100, 0]], width: street }, { pts: [[100, 0], [150, 0]], width: street }];
const rough = hills(0.02, 3);
const city = {
  id: 'city', name: 'City', kind: 'Abandoned city', blurb: 'Fight from room to room, or go over the roofs.', size: 360, limit: 168, beyond: 8, seed: 47, earth: 'stone', ...C4,
  height: (x, z) => { const e = max(abs(x) - 104, abs(z) - 104); return (rough(x, z) - 0.4) * 14 * smooth(4, 40, e) + rim(x, z, 168, 30); }, flats: [...plots(C4, 0.5), { x: 0, z: 0, w: 210, d: 210, y: 0, soft: 12 }],
  ground: { layers: ['concrete', 'grass', 'asphalt', 'dirt'], tints: ['#a39e92', '#ffffff', '#ffffff', '#d8ccb8'], tile: [0.3, 0.3, 0.25, 0.2] },
  cover: (x, z, g, road) => { const e = max(abs(x), abs(z)), n = noise2(x * 0.07, z * 0.07); return [max(smooth(102, 112, e), smooth(0.62, 0.74, n) * smooth(0, 3, road)), smooth(0.5, -0.2, road), smooth(0.6, 0.8, noise2(x * 0.05 + 8, z * 0.05)) * smooth(0, 2, road) * 0.9]; },
  sky: { zenith: '#5f86a8', haze: '#cfcdc2', ground: '#6b675e', sun: '#ffe9c8', fog: 0.0062, weather: ['cloudy', 'clear', 'rain', 'mist', 'storm', 'cloudy'], start: 0.3 }, sounds: 'city',
  flora: [{ kind: 'birch', n: 16, near: 5, size: [0.5, 1], where: (x, z) => near(x, z, C4.zones, 10), clear: 1.4 }, { kind: 'oak', n: 10, near: 7, size: [0.5, 0.9], where: (x, z) => smooth(100, 108, max(abs(x), abs(z))) }, { kind: 'grass', n: 260, size: [0.8, 1.7] }, { kind: 'nettle', n: 160 }, { kind: 'bush', n: 90, size: [0.6, 1.2], tint: '#a8b88a' }, { kind: 'dry', n: 120 }],
  build(k, m) {
    const r = mulberry(12), skins = [['brick', '#c4a090'], ['plaster', '#c8bda4'], ['concrete', '#b5b0a5'], ['plaster', '#a8b0ac'], ['brick', '#a89a90'], ['wall', '#bcbcbc']]; 
    for (let i = 0; i < 4; i++) for (let j = 0; j < 4; j++) { if (j > 1 || j === 1 && i > 1) continue; /* the other half is the same, turned round */ const cx = (GRID[i] + GRID[i + 1]) / 2, cz = (GRID[j] + GRID[j + 1]) / 2, inner = abs(cx) < 30 && abs(cz) < 30; for (const [ox, oz] of [[-8, -8], [8, -8], [-8, 8], [8, 8]]) { if (inner && Math.sign(ox) === -Math.sign(cx) && Math.sign(oz) === -Math.sign(cz)) continue; const s = r.pick(skins), u = r(), x = cx + ox, z = cz + oz; if (near(x, z, C4.zones, 11) < 0.5) continue; const seed = Math.floor(r() * 1e4), floors = 2 + Math.floor(r() * 3.4), ruin = u < 0.4 ? 0.5 + r() * 0.4 : 0.12, w = r.range(11, 14.5), d = r.range(11, 14.5); m.twin(x, z, 0, () => S.block(k, { w, d, floors, layer: s[0], color: s[1], seed, ruin, shop: r() < 0.5 })); } }
    m.put(0, 0, 0, () => S.fountain(k)); m.twin(-15, 9, 0.2, () => S.barrier(k, 2)); m.twin(-9, 15, PI / 2, () => S.sandbags(k, 5, 4)); m.twin(7, 12, 0, () => S.nest(k)); m.twin(14, -6, 0.3, () => S.wreckCar(k, '#6d7f88'));
    m.twin(-37, 66, 0.2, () => S.sandbags(k, 5, 4)); m.twin(-48, 59, 1.4, () => S.barrier(k, 2)); m.twin(-46, 70, 0.4, () => S.crates(k, 3)); m.twin(-63, -37, 0, () => S.sandbags(k, 5, 4)); m.twin(-67, -47, 1.4, () => S.barrier(k, 2)); m.twin(-57, -47, 0.4, () => S.drums(k, 3));
    for (const g of [-84, 0, 84]) for (const h of [-63, -21, 21, 63]) if (g || abs(h) > 30) { m.put(g + 5.3, h, -PI / 2, () => S.lamp(k, 6.5, '#ffd9a0')); } for (const [x, z, a] of [[-40, 30, 0.1], [-82, 24, 0.2], [-24, 41, 1.5], [-3, 52, 0.2], [-60, 2, 1.7], [-82, -58, 0.1], [-20, -83, 1.4], [-41, -20, 3]]) m.twin(x, z, a, () => S.wreckCar(k, r.pick(['#7c5b48', '#5f6f78', '#8a8060', '#6e4038'])));
    m.twin(-98, 30, PI / 2, () => S.billboard(k)); m.twin(-98, -40, PI / 2, () => S.billboard(k, '#3f6a8a')); m.twin(-21, 0, PI / 2, () => S.barrier(k, 2)); m.twin(-66, 21, 0, () => S.container(k, { color: '#8a4b36', open: true }));
    m.put(0, 0, 0, () => { for (const s of [-1, 1]) k.in(s * 99, 0, 0, 0, () => S.overpass(k, 170, 6.6, { gap: 14 })); }); m.bases({ hut: '#7c7f78', wall: 'concrete' }); m.scatter(20, (q) => S.rubble(k, 0, 0, q.range(0.8, 1.6), Math.floor(q() * 99)), 1.5);
  },
};

// it never gets light at the front: from the last of the dusk to the first grey of the morning, and back
const NIGHT = [0.77, 1.23];
// ---- 5. islands ------------------------------------------------------------------------------------------------------
const I = layout({ base: [-158, 0], a: [-62, 88], b: [-74, -76], main: [[-104, 0], [-60, -6], [-34, 0], [-20, 0]], north: [[-120, 36], [-90, 78], [-62, 78], [-20, 92], [30, 90], [58, 82], [86, 62], [114, 40]], above: 1 });
const shore = hills(0.03, 3), coast = (x, z) => 0.45 + (shore(x, z) + shore(-x, -z) - 0.9) * 0.7,          // the same on both sides, so that nobody has more shallows in the way
  isle = [[0, 0, 33, 5], [-158, 0, 56, 3.6], [-62, 88, 38, 5], [-74, -76, 38, 5], [158, 0, 56, 3.6], [62, -88, 38, 5], [74, 76, 38, 5], [-10, 60, 15, 3], [10, -60, 15, 3], [-116, -62, 16, 6], [116, 62, 16, 6]];
const BOATS = [[-149, 55, 0], [-139.4, 55, 0], [-149, -56, PI], [-139.4, -56, PI]];
const islands = {
  id: 'islands', name: 'Islands', kind: 'Islands and open sea', blurb: 'Gunboats between the islands, and a lighthouse in the middle.', size: 480, limit: 226, water: 0, sea: true, beyond: 0, seed: 59, earth: 'earth', ...I, roads: [],          // nothing but water between the islands: this one is for boats
  boats: BOATS, docks: [[-150, 33], [-146, 32], [-142, 32], [-138, 33], [-134, -31], [-146, -30], [-142, -30], [-138, -31]], buoys: [{ id: 'A', x: -100, z: 47, r: 10 }, { id: 'B', x: -82, z: -20, r: 10 }, { id: 'C', x: 0, z: 0, r: 17 }, { id: 'D', x: 82, z: 20, r: 10 }, { id: 'E', x: 100, z: -47, r: 10 }],
  height(x, z) { let h = -7; for (const [a, b, r, y] of isle) { const d = hypot(x - a, z - b) + (coast(x, z) - 0.45) * 26; h = max(h, lerp(-7, y, smooth(r * 1.18, r * 0.42, d))); } return h + (coast(x * 2, z * 2) - 0.45) * 3 * smooth(0, 3, h); },
  flats: [...plots(I, 3.2, 10), { x: 0, z: 0, r: 13, y: 4.4, soft: 10 }, ...I.zones.filter((z) => z.id !== 'C').map((z) => ({ x: z.x, z: z.z, r: 14, y: 4, soft: 9 }))],
  ground: { layers: ['sand', 'grass', 'dirt', 'rock'], tints: ['#fff6e4', '#e8f4cc', '#e8d8b8', '#c0b8a8'], tile: [0.25, 0.3, 0.28, 0.15] },
  cover: (x, z, g, road) => { const n = noise2(x * 0.1, z * 0.1); return [smooth(1.7, 2.8, g.h + n * 1.4) * 0.95, smooth(1, -1, road + n * 2.6) * 0.85, 0]; },
  sky: { zenith: '#1f73c9', haze: '#bfe0ee', ground: '#8f8c62', sun: '#fff3d8', fog: 0.0034, weather: ['cloudy', 'rain', 'storm', 'cloudy', 'rain', 'clear'], start: 0.38, night: NIGHT, front: 0.4 }, sounds: 'sea',
  flora: (() => { const away = (x, z) => near(x, z, I.zones, 14); return [{ kind: 'palm', n: 48, near: 4, above: 1, size: [0.6, 1.15], where: away }, { kind: 'jungleB', n: 24, near: 4.5, above: 2.6, size: [0.6, 1], where: away }, { kind: 'banana', n: 26, near: 2.4, above: 2.2, where: away, solid: false }, { kind: 'bush', n: 70, above: 1.6, size: [0.7, 1.3], tint: '#c4d89c' }, { kind: 'broad', n: 200, above: 2.2 }, { kind: 'grass', n: 420, above: 1.5, tint: '#dff0b0' }, { kind: 'flowers', n: 60, above: 2.2 }, { kind: 'aloe', n: 60, above: 1.3 }, { kind: 'babypalm', n: 60, above: 1.4 }]; })(),
  build(k, m) {
    m.put(0, 0, 0, () => S.lighthouse(k, 18)); for (const [x, z, a] of [[-100, 47, 0.4], [-82, -20, 1.1]]) for (const q of [1, -1]) m.at(x * q, 0, z * q, a + (q < 0 ? PI : 0), () => S.rig(k)); for (const [x, z, a] of [[-144, 38, 0], [-144, -36, PI]]) for (const q of [1, -1]) m.pier(x * q, 0.7, z * q, a + (q < 0 ? PI : 0), 24, 3.2); m.burn(-140, 8, 0.7); m.twin(-9, 7, 0.7, () => S.bunker(k, 8, 5, { slit: 'nw' })); m.twin(9, 11, 0.4, () => S.nest(k)); m.twin(-13, -7, 1, () => S.crates(k, 6)); m.twin(3, -12, 0, () => S.sandbags(k, 6, 4)); m.twin(-15, 5, 1.2, () => S.hut(k, 4.4, 4, { seed: 1 }));
    for (const [x, z, a, i] of [[-76, 94, 1.8, 1], [-62, 104, PI, 2], [-48, 96, -2, 3], [-72, 76, 0.6, 4]]) m.twin(x, z, a, () => S.hut(k, 5, 4.4, { seed: i })); m.twin(-62, 88, 0, () => S.nest(k, 2.4)); m.twin(-54, 86, 0.5, () => S.crates(k, 4)); m.pier(-62, 0.8, 114, 0, 20, 3.2); m.pier(62, 0.8, -114, PI, 20, 3.2); m.at(-57, -0.7, 130, 0.4, () => S.boat(k)); m.at(57, -0.7, -130, 0.4 + PI, () => S.boat(k, '#a0563c'));
    m.twin(-84, -84, 0.8, () => S.bunker(k, 9, 6, { slit: 'sw', door: 'n' })); m.twin(-64, -84, 0.3, () => S.nissen(k, 3.8, 10, { color: '#7f8a78', open: 'ns' })); m.twin(-74, -76, 0, () => S.barrier(k, 2)); m.twin(-82, -68, 0.6, () => S.sandbags(k, 5, 4)); m.twin(-61, -67, 0.6, () => S.drums(k, 5)); m.twin(-88, -72, 0, () => S.tower(k, 6.5));
    m.twin(-10, 60, 0.4, () => S.hut(k, 5, 4.4, { seed: 7 })); m.twin(-116, -62, 0.2, () => S.idol(k, 1.3)); m.at(-138, -0.9, -36, 1.1, () => S.boat(k, '#7a6a5a')); m.at(138, -0.9, 36, 1.1 + PI, () => S.boat(k, '#7a6a5a')); m.bases({ hut: '#7f8a78' }); m.scatter(40, (r) => S.rock(k, r.range(0.6, 2.4), 1 + Math.floor(r() * 99), { color: '#a8a294' }), 3, 0.4);
  },
};

// ---- 6. forest ------------------------------------------------------------------------------------------------------------
const F = layout({ base: [-116, 0], a: [-58, 58], b: [-52, -54], main: [[-74, 5], [-56, -8], [-32, -2], [-20, 0]], north: [[-84, 14], [-76, 28], [-60, 44], [-30, 78], [14, 80], [40, 70], [78, 34], [84, 16]], width: 6 });
const downs = hills(0.014, 4, 8.1, 2.2), creek = (x) => 16 * sin(x * 0.034);
const HOLES = S.cutsOf([[[-46, -26], [-42, -12]], [[-48, 12], [-42, 28]], [[-66, -46], [-60, -36]], [[-22, 34], [-12, 38]]]);
const forest = {
  id: 'forest', name: 'Forest', kind: 'Rain in the dark woods', blurb: 'Foxholes, a creek and an old mill between tall trees.', size: 360, limit: 162, water: -1.2, beyond: 10, seed: 67, earth: 'earth', ...F,
  height(x, z) { const r = hypot(x, z), d = min(abs(z - creek(x) - 34), abs(z - creek(x) + 34)), h = 2.4 + (downs(x, z) - 0.44) * 24 * smooth(22, 70, r) + rim(x, z, 162, 28); return lerp(h, -2, (1 - smooth(2.5, 9, d)) * smooth(24, 36, abs(x)) * smooth(86, 70, abs(x)) * 0.9) - S.dugAt(HOLES, x, z); },
  flats: [...plots(F, 3), { x: 0, z: 0, r: 24, y: 2.6, soft: 14 }],
  ground: { layers: ['jungle', 'moss', 'mud', 'rock'], tints: ['#c9c3a4', '#c4cc9c', '#c2ad90', '#a5a79c'], tile: [0.32, 0.3, 0.28, 0.15] },
  cover: (x, z, g, road) => { const n = noise2(x * 0.08, z * 0.08); return [smooth(0.35, 0.6, noise2(x * 0.035 + 4, z * 0.035)) * smooth(18, 34, hypot(x, z)), max(smooth(1.4, -0.8, road + n * 1.8), smooth(-0.4, -1.2, g.h), smooth(0.62, 0.78, noise2(x * 0.06 + 20, z * 0.06)) * 0.7), 0]; },
  sky: { zenith: '#3b5f86', haze: '#9fb0b8', ground: '#4c4f36', sun: '#ffe6c0', fog: 0.0068, weather: ['rain', 'rain', 'storm', 'rain', 'mist'], start: 0.33, night: NIGHT }, sounds: 'forest',
  flora: (() => { const away = (x, z) => near(x, z, F.zones, 14) * smooth(20, 30, hypot(x, z)), wood = (x, z) => away(x, z) * smooth(0.25, 0.42, noise2(x * 0.024 + 30, z * 0.024)); return [{ kind: 'fir', n: 92, near: 3.6, size: [0.8, 1.35], where: away, tint: '#a9b890' }, { kind: 'oak', n: 40, near: 5.5, size: [0.8, 1.25], where: wood, tint: '#b8b48a' }, { kind: 'birch', n: 34, near: 3.6, size: [0.8, 1.2], where: wood, tint: '#c4c49a' }, { kind: 'dead', n: 14, near: 4.5, where: away }, { kind: 'bush', n: 120, size: [0.6, 1.2], tint: '#8fa070', where: away }, { kind: 'fern', n: 420, size: [0.8, 1.5], tint: '#b9c492', where: (x, z) => smooth(0.35, 0.55, noise2(x * 0.05, z * 0.05)) }, { kind: 'grass', n: 420, size: [0.7, 1.3], tint: '#b8c088' }, { kind: 'nettle', n: 160 }, { kind: 'reeds', n: 80, below: 0, above: -1.6, flat: 0.6 }]; })(),
  build(k, m) {
    m.put(0, 0, 0.6, () => S.windmill(k, 10)); m.twin(-16, 10, 1.2, () => S.barn(k, '#6f4436')); m.twin(12, 15, 0.2, () => S.cabin(k, 7, 6, { color: '#a59c88', layer: 'plaster', roof: '#6b4a3e' })); for (const [x, z] of [[-6, 9], [8, 6], [-4, 19]]) m.twin(x, z, x, () => S.hay(k, 0, 0)); m.twin(-23, -9, PI / 2, () => S.stones(k, 13)); m.twin(-10, -20, 0.2, () => S.stones(k, 14)); m.twin(-10, -4, 0.8, () => S.sandbags(k, 5, 4)); m.twin(-6, -13, 0.3, () => S.hulk(k)); m.burn(-6, -13, 1.1, 1.4); m.twin(5, -10, 0, () => S.brazier(k)); m.burn(5, -10, 0.55, 0.9);
    S.trenches(k, m, HOLES);
    m.twin(-52, -44, 0.2, () => S.bunker(k, 7, 5)); m.twin(-44, -58, 0.5, () => S.crates(k, 3)); m.twin(-60, -62, 0.4, () => S.nest(k)); m.twin(-68, 64, 1.5, () => S.cabin(k, 7, 5, { color: '#7d654c' })); m.twin(-56, 68, PI, () => S.cabin(k, 6, 5, { color: '#7d654c' })); m.twin(-46, 72, 0.4, () => S.logs(k, 4, 5)); m.twin(-45, 43, 1.2, () => S.logs(k, 3, 5)); m.twin(-66, 54, 0.4, () => S.sandbags(k, 5, 4)); m.twin(-58, 58, 0.9, () => S.crates(k, 9)); m.twin(-67, 48, 0, () => S.brazier(k)); m.burn(-67, 48, 0.55, 0.9); m.twin(-66, -32, 0.5, () => S.tower(k, 7)); m.twin(-30, 56, 0.4, () => S.wreckCar(k)); m.twin(-28, -22, 1, () => S.nest(k, 2.2, 4)); m.twin(-34, 20, 1.3, () => S.wire(k, 8)); m.twin(-34, -34, 1.7, () => S.wire(k, 8)); m.twin(-82, 46, 0.9, () => S.howitzer(k));
    m.bases(); m.scatter(30, (r) => S.rock(k, r.range(0.6, 2), 1 + Math.floor(r() * 99), { color: '#8f9084' }), 3); m.scatter(20, (r) => S.log(k, r.range(3, 6), r.range(0.25, 0.4)), 4); m.scatter(16, (r) => S.stump(k, r.range(0.8, 2.4), r.range(0.2, 0.34)), 3);
  },
};

// ---- 7. airfield ------------------------------------------------------------------------------------------------------------
const A = layout({ base: [-162, 0], a: [-66, 74], b: [-70, -70], main: [[-120, 0], [-90, 0]], north: [[-124, 40], [-80, 58], [-20, 62], [20, 62], [78, 60], [124, 40]], width: 8 }); A.roads.push({ pts: [[-135, 0], [135, 0]], width: 24, level: 0.4 }, ...[[-80, 1], [80, 1], [-26, 1], [26, 1], [-80, -1], [80, -1], [-26, -1], [26, -1]].map(([x, s]) => ({ pts: [[x, 0], [x, s * 58]], width: 11, level: 0.4 })), { pts: [[-90, -58], [90, -58]], width: 11, level: 0.4 }, { pts: [[-90, 58], [90, 58]], width: 11, level: 0.4 });
const plain = hills(0.016, 3, 5.5, 1.2);
const airfield = {
  id: 'airfield', name: 'Airfield', kind: 'Large military airfield', blurb: 'A long runway, big hangars and very little to hide behind.', size: 480, limit: 222, beyond: 10, seed: 71, earth: 'earth', ...A,
  height: (x, z) => 0.4 + (plain(x, z) - 0.42) * 26 * smooth(82, 130, max(abs(x) * 0.62, abs(z))) + rim(x, z, 222, 26), flats: [...plots(A, 0.8), { x: 0, z: 0, w: 200, d: 176, y: 0.4, soft: 20 }],
  ground: { layers: ['grass', 'gravel', 'asphalt', 'concrete'], tints: ['#ecf0cc', '#ddd6c4', '#ffffff', '#c4beb0'], tile: [0.3, 0.3, 0.22, 0.25] },
  cover: (x, z, g, road) => { const pad = abs(z) > 62 && abs(z) < 104 && abs(x) < 104 ? 1 : 0; return [smooth(0.6, 0.75, noise2(x * 0.05, z * 0.05)) * 0.7, smooth(0.6, -0.2, road), pad * smooth(0, 1.5, road) * 0.95]; },
  sky: { zenith: '#3279c4', haze: '#cfdde6', ground: '#77754f', sun: '#fff2d6', fog: 0.0032, weather: ['clear', 'cloudy', 'clear', 'rain', 'mist', 'clear'], start: 0.41 }, sounds: 'forest',
  flora: [{ kind: 'oak', n: 22, near: 7, size: [0.6, 1.1], where: (x, z) => smooth(108, 122, max(abs(x) * 0.7, abs(z))) }, { kind: 'jungleB', n: 26, near: 5, size: [0.6, 1.1], where: (x, z) => smooth(108, 122, max(abs(x) * 0.7, abs(z))) }, { kind: 'grass', n: 560, size: [0.8, 1.4], where: (x, z) => (abs(z) > 62 && abs(z) < 104 && abs(x) < 104 ? 0 : 1) }, { kind: 'bush', n: 40, where: (x, z) => smooth(100, 116, max(abs(x) * 0.7, abs(z))) }, { kind: 'dry', n: 160 }],
  build(k, m) {
    m.put(0, 0, 0, () => { for (let x = -120; x <= 120; x += 12) k.in(x, 0, 0, PI / 2, () => S.flat(k, 0, 0, 0.7, 6)); for (const s of [-1, 1]) for (let i = 0; i < 6; i++) k.in(s * 130, 0, -9 + i * 3.6, PI / 2, () => S.flat(k, 0, 0, 1.6, 9)); for (const s of [-1, 1]) for (let x = -130; x <= 130; x += 20) k.box(x, 0.16, s * 12.8, 0.3, 0.3, 0.3, { layer: GLOW, color: '#ffe0a0', solid: false }); });
    m.put(0, -1, 0.35, () => S.cargoPlane(k, { broken: true, color: '#a5aaa2' })); m.twin(-13, 9, 0.4, () => S.sandbags(k, 6, 4)); m.twin(13, 6, 1.5, () => S.crates(k, 4)); m.twin(-10, -11, 1, () => S.barrier(k, 3)); m.twin(-44, 5, PI / 2, () => S.barrier(k, 3)); m.twin(-62, -6, 0.5, () => S.wreckCar(k, '#8a8a70'));
    for (const x of [-88, -56, -4]) m.twin(x, 86, PI, () => { S.nissen(k, 11, 24, { color: '#8d978c' }); }); m.twin(-88, 84, PI, () => S.jet(k, '#97a0a4', 0)); m.twin(-4, 86, PI, () => S.jet(k, '#8b9484')); m.twin(-30, 76, 2.6, () => S.jet(k, '#97a0a4')); m.twin(-66, 74, 0, () => S.nest(k)); m.twin(-72, 68, 0.3, () => S.crates(k, 6)); m.twin(-58, 69, 0.2, () => S.drums(k, 4));
    m.twin(-70, -80, 0, () => S.controlTower(k, 14)); m.twin(-54, -80, 0, () => S.block(k, { w: 16, d: 11, floors: 2, layer: 'wall', color: '#c4c0b0', seed: 8, ruin: 0.1 })); m.twin(-92, -78, 0, () => S.fuelTank(k, 2.6, 8)); m.twin(-92, -88, 0, () => S.fuelTank(k, 2.6, 8)); m.twin(-62, -66, 0.4, () => S.sandbags(k, 5, 4)); m.twin(-78, -66, 0.4, () => S.barrier(k, 2)); m.twin(-26, -84, 0.2, () => S.container(k, { open: true })); m.twin(-22, -84, 0.2, () => S.container(k, { color: '#4a6a80' })); m.twin(-18, -83, 0.3, () => S.container(k, { color: '#5d6644', open: true })); m.twin(-40, 24, 0.7, () => S.jet(k, '#8d9688')); m.twin(-52, -28, 2, () => S.jet(k, '#97a0a4'));
    for (const x of [-110, -50, 50, 110]) for (const s of [-1, 1]) m.put(x, s * 48, s > 0 ? PI : 0, () => S.lamp(k, 9)); m.twin(-100, 24, 0, () => S.bunker(k, 7, 5, { slit: 'ns' })); m.twin(-102, -30, 0.2, () => S.tower(k, 7)); m.bases({ wall: 'concrete' });
  },
};

// ---- 8. canyon ----------------------------------------------------------------------------------------------------------------
const gorge = (x) => 30 * sin(x * 0.026), HIGH = 17;
const Y = layout({ base: [-156, 0, 2], a: [-60, 78], b: [-66, -60], main: [[-122, gorge(-122) * 0.4, 1.5], [-92, gorge(-92), 1], [-60, gorge(-60), 0.5], [-28, gorge(-28), 0.5], [0, 0, 0.5]], north: [[-124, 30, 5], [-112, 58, 12], [-88, 68, HIGH], [-60, 63, HIGH], [-10, 74, HIGH], [38, 72, HIGH], [66, 78, HIGH], [98, 60, 13], [124, 30, 5]] });
const crags = even((x, z) => ridge(x * 0.02 + 6, z * 0.02 + 1, 3)), strata = (h) => { const s = 3.4, k = h / s, f = Math.floor(k); return (f + smooth(0.25, 0.75, k - f)) * s; };
const canyon = {
  id: 'canyon', name: 'Canyon', kind: 'Rocky canyon', blurb: 'Tanks below, snipers above, and an old mine full of ladders.', size: 440, limit: 202, beyond: 8, seed: 83, earth: 'stone', ...Y,
  height(x, z) { const d = abs(z - gorge(x)), side = min(hypot(x + 40, z + 62), hypot(x - 40, z - 62)), open = max(smooth(26, 14, d - 8 * noise2(x * 0.04, 3)), smooth(24, 10, side), smooth(60, 38, abs(abs(x) - 162) + abs(z) * 0.5)); const top = HIGH + (crags(x, z) - 0.5) * 12; return lerp(lerp(strata(top), top, 0.4), (crags(x * 2, z * 2) - 0.5) * 2.2 + 0.5, open) + rim(x, z, 202, 30); },
  flats: [...plots(Y, 2), { x: 0, z: 0, r: 20, y: 0.5, soft: 7 }, ...[1, -1].flatMap((s) => [{ x: -60 * s, z: 78 * s, r: 18, y: HIGH, soft: 8 }, { x: -66 * s, z: -60 * s, r: 16, y: HIGH, soft: 8 }])],
  ground: { layers: ['dirt', 'sand', 'gravel', 'canyon'], tints: ['#f4c8a0', '#ffd8b0', '#e8bc98', '#ffffff'], tile: [0.28, 0.24, 0.3, 0.11] },
  cover: (x, z, g, road) => [smooth(0.5, 0.75, noise2(x * 0.04, z * 0.04)) * 0.8, smooth(1.2, -0.6, road + noise2(x * 0.1, z * 0.1) * 1.6), smooth(0.93, 0.8, g.ny)],
  sky: { zenith: '#2f74c2', haze: '#ecd2ae', ground: '#a0683e', sun: '#ffeac4', fog: 0.0034, weather: ['clear', 'clear', 'dust', 'clear', 'cloudy', 'sandstorm'], start: 0.44 }, sounds: 'desert',
  flora: [{ kind: 'cactus', n: 9, near: 5, size: [0.6, 1.3], where: (x, z) => near(x, z, Y.zones, 14) }, { kind: 'acacia', n: 6, near: 7, size: [0.6, 1.1], tint: '#ecdca8', where: (x, z) => near(x, z, Y.zones, 16) }, { kind: 'dead', n: 4, near: 6, size: [0.5, 0.9], where: (x, z) => near(x, z, Y.zones, 14) }, { kind: 'dry', n: 260, size: [0.7, 1.4] }, { kind: 'aloe', n: 70 }],
  build(k, m) {
    m.put(0, 0, PI / 2 + 0.35, () => S.arch(k, 46, 17, { deep: 7 })); m.twin(-10, 8, 0.4, () => S.sandbags(k, 5, 4)); m.twin(-7, -10, 1, () => S.crates(k, 4)); m.twin(4, 14, 0.3, () => S.wreckCar(k)); m.twin(-17, 4, 0, () => S.nest(k));
    m.twin(-60, 84, 0, () => S.headframe(k, 11)); m.twin(-72, 84, 1.5, () => S.cabin(k, 7, 5, { color: '#a08468', roof: '#8a6a58', roofLayer: 'corrugated', chimney: false })); m.twin(-48, 84, -1.5, () => S.cabin(k, 6, 5, { color: '#a08468', roof: '#8a6a58', roofLayer: 'corrugated', chimney: false })); m.twin(-60, 72, PI / 2, () => S.rails(k, 26)); m.twin(-66, 72, PI / 2, () => S.mineCart(k)); m.twin(-54, 72, PI / 2, () => S.mineCart(k, '#6a6a60')); m.twin(-56, 77, 0.4, () => S.sandbags(k, 4, 4));
    m.twin(-66, -60, 0, () => S.nest(k, 2.4)); m.twin(-74, -66, 0.6, () => S.bunker(k, 7, 5, { color: '#c09a7a' })); m.twin(-58, -68, 0, () => S.tower(k, 7)); m.twin(-60, -54, 0.4, () => S.drums(k, 5)); m.twin(-74, -54, 0.4, () => S.crates(k, 7));
    for (const x of [-78, -20]) for (const s of [1, -1]) { const z = gorge(x), a = [x, HIGH + 0.4, z - 31], b = [x + 4, HIGH + 0.4, z + 31]; k.push(0, 0, 0); S.ropeBridge(k, [a[0] * s, max(m.y(a[0], a[2]) + 0.3, 10), a[2] * s], [b[0] * s, max(m.y(b[0], b[2]) + 0.3, 10), b[2] * s], { w: 1.8, sag: 2.6 }); k.pop(); }
    m.twin(-40, -58, 0.8, () => S.container(k, { open: true })); m.twin(-34, -66, 0, () => S.crates(k, 9)); m.twin(-44, -68, 0.5, () => S.cabin(k, 6, 5, { color: '#a08468', roof: '#8a6a58', roofLayer: 'corrugated' })); m.twin(-104, gorge(-104) + 12, 1, () => S.bunker(k, 7, 5, { color: '#c09a7a', slit: 'nw' })); m.bases({ hut: '#a88462', bag: '#cda784', ground: '#d8a478' }); m.scatter(64, (r) => S.rock(k, r.range(0.7, 3.2), 1 + Math.floor(r() * 99), { layer: 'canyon', color: '#c8bcb4' }), 3.5);
  },
};

// ---- 9. trenches --------------------------------------------------------------------------------------------------------------
const Tr = layout({ base: [-108, 0], a: [-58, 48], b: [-50, -50], main: [[-66, 4], [-44, -2], [-22, 2]], north: [[-76, 18], [-74, 34], [-72, 60], [-50, 74], [-12, 84], [18, 80], [42, 76], [66, 60], [74, 34], [76, 16]], width: 6 });
const CUTS = S.cutsOf([[[-30, -57], [-23, -45], [-30, -31], [-23, -17], [-27, -9]], [[-27, 9], [-22, 20], [-30, 32], [-23, 44], [-29, 55]], [[-30, -31], [-44, -27], [-54, -15]], [[-30, 32], [-44, 27], [-56, 15]], [[-23, -45], [-38, -43]], [[-23, 44], [-40, 46]]]);
const heave = hills(0.03, 3, 1.3, 4.4), PITS = (() => { const r = mulberry(1917), l = []; while (l.length < 84) { const a = r() * 6.283, d = Math.sqrt(r()) * 132, x = cos(a) * d * (r() < 0.55 ? 0.42 : 1), z = sin(a) * d * 0.9, R = r.range(2, 5.6) * (r() < 0.12 ? 1.5 : 1); if (hypot(x, z) < 11 || hypot(abs(x) - 108, z) < 36 || l.some((p) => hypot(p.x - x, p.z - z) < (p.r + R) * 0.8)) continue; l.push({ x, z, r: R, d: R * r.range(0.27, 0.4) }, { x: -x, z: -z, r: R, d: R * 0.33 }); } for (let i = 1; i < l.length; i += 2) l[i].d = l[i - 1].d; return l; })();
/** Where shells have come down: a bowl with a rim of earth round it. */
const pitAt = (x, z) => { let h = 0; for (const p of PITS) { const d = hypot(x - p.x, z - p.z) / p.r; if (d < 1.5) h += d < 1 ? -p.d * (1 - d * d) + 0.22 * p.d * d * d : 0.22 * p.d * smooth(1.5, 1, d); } return max(h, -2.3); };
const trenches = {
  id: 'trenches', name: 'Trenches', kind: 'Mud, wire and shell holes', blurb: 'Two lines of trenches with nothing but craters between them.', size: 320, step: 1.25, limit: 148, water: -0.55, beyond: 7, seed: 73, earth: 'earth', ...Tr,
  height(x, z) { const cut = S.dugAt(CUTS, x, z); return 1.3 + (heave(x, z) - 0.45) * 5 * smooth(8, 40, hypot(x, z)) + pitAt(x, z) * (1 - min(1, cut)) + rim(x, z, 148, 17) - cut; },
  flats: [...plots(Tr, 1.8, 12), { x: 0, z: 0, r: 11, y: 1.7, soft: 6 }],
  ground: { layers: ['mud', 'dirt', 'moss', 'rock'], tints: ['#b5a48e', '#b39c80', '#a8a582', '#9a958a'], tile: [0.26, 0.28, 0.3, 0.15] },
  cover: (x, z, g, road) => { const n = noise2(x * 0.09, z * 0.09), mid = smooth(16, 74, abs(x)); return [smooth(0.42, 0.66, n) * 0.8 + smooth(1.2, -0.6, road) * 0.3, smooth(0.45, 0.7, noise2(x * 0.04 + 9, z * 0.04)) * mid * smooth(0, 3, road) * 0.85, 0]; },
  sky: { zenith: '#3d4a5a', haze: '#8d9296', ground: '#4c4438', sun: '#ffdcb0', fog: 0.0072, weather: ['storm', 'rain', 'storm', 'rain', 'cloudy'], start: 0.3, night: NIGHT, front: 1 }, sounds: 'front',
  flora: (() => { const back = (x) => smooth(40, 74, abs(x)); return [{ kind: 'dead', n: 40, near: 6, size: [0.6, 1.1], where: (x, z) => near(x, z, Tr.zones, 12) }, { kind: 'dry', n: 220, size: [0.6, 1.1], where: (x) => 0.35 + 0.65 * back(x), tint: '#6e6650' }, { kind: 'grass', n: 240, size: [0.6, 1], where: back, tint: '#a5a878' }, { kind: 'nettle', n: 70, where: back }, { kind: 'reeds', n: 60, below: -0.1, above: -1.1, tint: '#a89f70', flat: 0.7 }]; })(),
  build(k, m) {
    m.put(0, 0, 0.3, () => S.block(k, { w: 9, d: 8, floors: 2, layer: 'brick', color: '#a07f70', ruin: 0.75, seed: 5 })); for (const [x, z, s, i] of [[-6.5, 3, 1.3, 2], [-3, -7.5, 1.1, 5], [3, 7.6, 0.9, 9]]) m.twin(x, z, 0, () => S.rubble(k, 0, 0, s, i)); m.twin(-8.5, -3.4, 1.4, () => S.sandbags(k, 5, 4)); m.burn(-4, 5, 0.8);
    S.trenches(k, m, CUTS);
    for (const [x, z, a] of [[-16, -50, 1.5], [-15.5, -38, 1.7], [-16.5, -26, 1.5], [-15, -14, 1.65], [-15.5, 15, 1.5], [-16, 27, 1.68], [-15, 39, 1.5], [-16.5, 51, 1.62], [-9, -32, 1.2], [-8, 22, 1.9]]) m.twin(x, z, a, () => S.wire(k, 9)); for (const [x, z] of [[-17, -6.5], [-17, 6.8], [-13, -8], [-11, 11.5]]) m.twin(x, z, x + z, () => S.hedgehog(k));
    m.twin(-11, -21, 0.7, () => S.hulk(k)); m.burn(-11, -21, 1, 1.4); m.twin(-7, 43, 2.3, () => S.hulk(k, '#5d5048')); m.twin(-38, -58, PI / 2, () => S.bunker(k, 6, 4.6, { color: '#8f8a7c' })); m.twin(-37, 55, PI / 2, () => S.bunker(k, 6, 4.6, { color: '#8f8a7c' })); m.twin(-52, -44, PI / 2, () => S.bunker(k, 7, 5, { color: '#8f8a7c' })); m.twin(-56, -56, 0.4, () => S.nest(k)); m.twin(-46, -60, 0.8, () => S.crates(k, 4)); m.twin(-64, 52, 0.3, () => S.tent(k, 4, 5, { color: '#77745a' })); m.twin(-54, 58, 1.3, () => S.nissen(k, 2.6, 7, { color: '#6c7059', open: 'ns' })); m.twin(-52, 42, 0.5, () => S.crates(k, 7)); m.twin(-62, 43, 0.6, () => S.sandbags(k, 5, 4));
    for (const [x, z, a] of [[-65, -24, 1.4], [-65, -36, 1.7], [-49, 65, 1.8]]) m.twin(x, z, a, () => S.howitzer(k)); for (const [x, z] of [[-47, -8], [-48, 9], [-66, 30]]) { m.twin(x, z, 0, () => S.brazier(k)); m.burn(x, z, 0.55, 0.9); } m.twin(-34, -4.6, 0.2, () => S.barrier(k, 2)); m.twin(-82, -58, 0.4, () => S.wreckCar(k)); m.twin(-84, -44, 0.8, () => S.tower(k, 6.5));
    m.bases({ hut: '#6b6f58', bag: '#a8946c' }); m.scatter(30, (r) => S.stump(k, r.range(0.7, 3.2), r.range(0.18, 0.34)), 3); m.scatter(16, (r) => S.rubble(k, 0, 0, r.range(0.5, 1), Math.floor(r() * 99)), 3);
  },
};

// ---- 10. hills ----------------------------------------------------------------------------------------------------------------
const H = layout({ base: [-122, 0], a: [-64, 58], b: [-60, -56], main: [[-76, 5], [-54, -4], [-38, -22], [-22, -28], [-11, -20], [-6, -8]], north: [[-90, 18], [-88, 34], [-84, 54], [-68, 76], [-40, 84], [-8, 88], [26, 84], [54, 80], [80, 58], [88, 34], [90, 18]], width: 6 });
const rolling = hills(0.017, 3, 6.6, 3.9), TOPS = [[0, 0, 13, 27], ...[[-64, 58, 7.5, 21], [-60, -56, 7, 20], [-26, 44, 6, 15], [-72, -34, 5, 15], [-30, -84, 6, 20], [-84, 88, 7, 20]].flatMap(([x, z, h, r]) => [[x, z, h, r], [-x, -z, h, r]])];
const hillsMap = {
  id: 'hills', name: 'Hills', kind: 'Bare hills under a storm', blurb: 'Whoever holds the top sees everyone else coming.', size: 380, limit: 168, beyond: 14, seed: 83, earth: 'earth', ...H,
  height(x, z) { let h = 2.6 + (rolling(x, z) - 0.44) * 20 * smooth(24, 62, hypot(x, z)); for (const [a, b, up, r] of TOPS) { const d = hypot(x - a, z - b) / r; if (d < 3) h += up * Math.exp(-d * d); } return h + rim(x, z, 168, 32); },
  flats: [...plots(H, 3.4), { x: 0, z: 0, r: 12, y: 15, soft: 11 }, ...H.zones.filter((z) => z.id !== 'C').map((z) => ({ x: z.x, z: z.z, r: 11, soft: 9 }))],
  ground: { layers: ['grass', 'moss', 'dirt', 'rock'], tints: ['#cdc99c', '#b5b487', '#b09a7c', '#a8a69c'], tile: [0.3, 0.3, 0.28, 0.15] },
  cover: (x, z, g, road) => { const n = noise2(x * 0.07, z * 0.07); return [smooth(0.4, 0.68, noise2(x * 0.03 + 7, z * 0.03)) * 0.9, max(smooth(1.2, -0.8, road + n * 1.4), smooth(0.64, 0.78, n) * 0.6), smooth(0.9, 0.82, g.ny + n * 0.03)]; },
  sky: { zenith: '#45607e', haze: '#a3b1ba', ground: '#565640', sun: '#ffe2b8', fog: 0.0052, weather: ['cloudy', 'rain', 'storm', 'rain', 'mist'], start: 0.35, night: NIGHT, front: 0.6 }, sounds: 'hills',
  flora: (() => { const low = (x, z) => near(x, z, H.zones, 16) * smooth(34, 46, hypot(x, z)), wood = (x, z) => low(x, z) * smooth(0.5, 0.62, noise2(x * 0.022 + 12, z * 0.022)); return [{ kind: 'fir', n: 58, near: 3.8, size: [0.7, 1.2], where: wood, tint: '#a8b48c' }, { kind: 'oak', n: 22, near: 7, size: [0.7, 1.1], where: low, tint: '#b8b488' }, { kind: 'dead', n: 12, near: 5, where: low }, { kind: 'bush', n: 150, size: [0.6, 1.2], tint: '#949c6c', where: low }, { kind: 'grass', n: 980, size: [0.8, 1.6], tint: '#c2be88' }, { kind: 'dry', n: 260, size: [0.8, 1.3], tint: '#8a8060' }, { kind: 'flowers', n: 70 }, { kind: 'nettle', n: 80 }]; })(),
  build(k, m) {
    m.put(0, 0, 0, () => S.mast(k, 15)); m.twin(-7, 3.4, -PI / 2, () => S.bunker(k, 6, 4.6)); for (let i = 0; i < 4; i++) { const a = i / 4 * PI + 0.35; m.twin(cos(a) * 11.6, sin(a) * 11.6, PI / 2 - a, () => S.sandbags(k, 5.6, 4)); } m.twin(3, 6.4, 0.6, () => S.howitzer(k)); m.twin(-3.4, -5.4, 0.4, () => S.crates(k, 2)); m.twin(6.6, 0.6, 0, () => S.brazier(k)); m.burn(6.6, 0.6, 0.55, 0.9);
    m.twin(-70, 64, 1.4, () => S.cabin(k, 7, 5, { color: '#8a8478', layer: 'plaster', roof: '#5d5048' })); m.twin(-58, 65, PI, () => S.cabin(k, 6, 5, { color: '#7d654c' })); m.twin(-64, 58, 0.6, () => S.crates(k, 5)); m.twin(-54, 54, 1.2, () => S.sandbags(k, 5, 4)); m.twin(-72, 52, 0.2, () => S.hay(k, 0, 0)); m.twin(-62, 49, 0, () => S.brazier(k)); m.burn(-62, 49, 0.55, 0.9);
    m.twin(-62, -61, 0.3, () => S.block(k, { w: 9, d: 7, floors: 1, layer: 'brick', color: '#94867a', ruin: 0.7, seed: 8 })); m.twin(-52, -52, 0.9, () => S.nest(k, 2.3, 4)); m.twin(-68, -50, 0.4, () => S.bunker(k, 6, 5, { slit: 'ne' })); m.twin(-55, -62, 0.4, () => S.crates(k, 8));
    for (const [x, z, a, l] of [[-40, 12, 0.3, 14], [-30, 22, 1.6, 12], [-52, 26, 0.9, 12], [-26, -46, 0.4, 14], [-78, -20, 1.4, 12], [-38, -52, 1.9, 12], [-20, 62, 0.2, 14], [-44, 42, 1.3, 10]]) m.twin(x, z, a, () => S.stones(k, l)); m.twin(-26, 44, 0.8, () => S.nest(k, 2.3, 4)); m.twin(-22, 13, 1.1, () => S.wire(k, 9)); m.twin(-24, -9, 1.9, () => S.wire(k, 9)); m.twin(-8, 27, 0.2, () => S.wire(k, 9)); m.twin(-46, -12, 0.8, () => S.hulk(k)); m.burn(-46, -12, 1, 1.4); m.twin(-30, 74, 0.5, () => S.wreckCar(k)); m.twin(-72, -34, 0.6, () => S.tower(k, 7)); m.twin(-73, 36, 1.8, () => S.howitzer(k)); m.twin(-14, -40, 0.4, () => S.hedgehog(k)); m.twin(-34, 0, 0.4, () => S.hedgehog(k));
    m.bases({ hut: '#6b6f58' }); m.scatter(44, (r) => S.rock(k, r.range(0.7, 2.6), 1 + Math.floor(r() * 99), { color: '#94938a' }), 3); m.scatter(12, (r) => S.log(k, r.range(3, 6), r.range(0.22, 0.36)), 4);
  },
};

export const MAPS = [forest, trenches, hillsMap, islands, jungle, desert, snow, city, airfield, canyon];
export const mapOf = (id) => MAPS.find((m) => m.id === id) || forest;
