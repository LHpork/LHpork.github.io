// How soldiers and drivers that the computer plays find their way. The map becomes two grids, a fine one for feet and a coarse
// one for wheels; a field of arrows towards a goal is worked out once and then shared by everybody who wants to go there.
const STRAIGHT = 10, SLANT = 14, WALL = 255;
const AROUND = [[1, 0, STRAIGHT], [-1, 0, STRAIGHT], [0, 1, STRAIGHT], [0, -1, STRAIGHT], [1, 1, SLANT], [1, -1, SLANT], [-1, 1, SLANT], [-1, -1, SLANT]];

class Grid {
  constructor(cell, half) { this.cell = cell; this.half = half; this.n = Math.ceil(half * 2 / cell); this.cost = new Uint8Array(this.n * this.n); this.floor = new Float32Array(this.n * this.n); this.fields = new Map(); }
  at(x, z) { const { n, cell, half } = this, i = Math.min(n - 1, Math.max(0, Math.floor((x + half) / cell))), j = Math.min(n - 1, Math.max(0, Math.floor((z + half) / cell))); return j * n + i; }
  x(k) { return (k % this.n + 0.5) * this.cell - this.half; }
  z(k) { return (Math.floor(k / this.n) + 0.5) * this.cell - this.half; }
  open(x, z) { return this.cost[this.at(x, z)] < WALL; }
  /** The open square nearest to a place. */
  free(x, z, reach = 14) { const k = this.at(x, z); if (this.cost[k] < WALL) return k; const { n } = this, ci = k % n, cj = Math.floor(k / n); for (let r = 1; r < reach; r++) for (let j = -r; j <= r; j++) for (let i = -r; i <= r; i++) { if (Math.max(Math.abs(i), Math.abs(j)) !== r) continue; const a = ci + i, b = cj + j; if (a < 0 || b < 0 || a >= n || b >= n) continue; const q = b * n + a; if (this.cost[q] < WALL) return q; } return k; }
  /** Distances to a goal from everywhere, in tenths of a square. Fields are kept: battles have few goals. */
  field(x, z) {
    const goal = this.free(x, z); let f = this.fields.get(goal); if (f) { f.used = ++this.clock || (this.clock = 1); return f; } const { n, cost } = this, D = new Uint16Array(n * n).fill(65535), buckets = []; D[goal] = 0; buckets[0] = [goal];
    for (let d = 0; d < buckets.length; d++) { const list = buckets[d]; if (!list) continue; for (const k of list) { if (D[k] !== d) continue; const i = k % n, j = (k - i) / n; for (const [a, b, w] of AROUND) { const p = i + a, q = j + b; if (p < 0 || q < 0 || p >= n || q >= n) continue; const m = q * n + p, c = cost[m]; if (c === WALL || Math.abs(this.floor[m] - this.floor[k]) > this.cell * 1.15) continue; if (a && b && (cost[j * n + p] === WALL || cost[q * n + i] === WALL)) continue; const e = d + w + c; if (e < D[m] && e < 65000) { D[m] = e; (buckets[e] ??= []).push(m); } } } buckets[d] = null; }
    f = { D, goal, used: ++this.clock || (this.clock = 1) }; this.fields.set(goal, f); if (this.fields.size > 26) { let old = null; for (const [k, v] of this.fields) if (!old || v.used < old[1].used) old = [k, v]; this.fields.delete(old[0]); } return f;
  }
  /** Forget the squares nobody can get to from these places: a goal inside a rock would send everyone nowhere. */
  keep(...from) { const ok = new Uint8Array(this.cost.length); for (const p of from) { const { D } = this.field(p.x, p.z); for (let k = 0; k < D.length; k++) if (D[k] < 65535) ok[k] = 1; } for (let k = 0; k < ok.length; k++) if (!ok[k]) this.cost[k] = WALL; this.fields.clear(); }
  /** Which way to go from here: writes a direction to out {x, z}. Returns how far it still is in metres, or Infinity. */
  way(f, x, z, out) {
    const { n, cost, cell } = this, D = f.D; let k = this.at(x, z); if (cost[k] === WALL || D[k] === 65535) { const q = this.free(x, z, 6); out.x = this.x(q) - x; out.z = this.z(q) - z; const l = Math.hypot(out.x, out.z) || 1; out.x /= l; out.z /= l; return D[q] === 65535 ? Infinity : D[q] * cell / 10 + l; }
    // look a few squares ahead, so that nobody walks in zigzags
    const start = D[k]; for (let s = 0; s < 3; s++) { const i = k % n, j = (k - i) / n; let best = D[k], to = k; for (const [a, b] of AROUND) { const p = i + a, q = j + b; if (p < 0 || q < 0 || p >= n || q >= n) continue; const m = q * n + p; if (D[m] < best && !(a && b && (cost[j * n + p] === WALL || cost[q * n + i] === WALL))) { best = D[m]; to = m; } } if (to === k) break; k = to; }
    out.x = this.x(k) - x; out.z = this.z(k) - z; const l = Math.hypot(out.x, out.z); if (l < 0.01) { out.x = out.z = 0; return 0; } out.x /= l; out.z /= l; return start * cell / 10;
  }
}

export class Nav {
  /** decks: [{ x, z, yaw, len, w, y }] bridges and other floors above the ground. */
  constructor(terrain, world, decks, map) {
    const half = terrain.limit + 6, foot = this.foot = new Grid(2, half), wheel = this.wheel = new Grid(4, half), water = terrain.water, g = {};
    for (let k = 0; k < foot.cost.length; k++) {
      const x = foot.x(k), z = foot.z(k), r = Math.hypot(x, z); if (r > terrain.limit - 3) { foot.cost[k] = WALL; continue; } terrain.ground(x, z, g); let y = g.h, deck = false; for (const d of decks) { const dx = x - d.x, dz = z - d.z, c = Math.cos(d.yaw), s = Math.sin(d.yaw); if (Math.abs(dx * c - dz * s) < d.w / 2 - 0.3 && Math.abs(dx * s + dz * c) < d.len / 2 + 1.5 && d.y > y - 0.5) { y = Math.max(y, d.y); deck = true; } }
      foot.floor[k] = y; const deep = water - y; if (deep > 0.75 || !deck && g.ny < 0.66) { foot.cost[k] = WALL; continue; } if (world.dist(x, y + 0.75, z) < 0.42 || world.dist(x, y + 1.25, z) < 0.3) { foot.cost[k] = WALL; continue; } foot.cost[k] = (deck ? 0 : Math.round((1 - g.ny) * 30)) + (deep > 0 ? 8 : 0);
    }
    const n = foot.n, steep = map.steep ?? 0.84; for (let k = 0; k < wheel.cost.length; k++) { const x = wheel.x(k), z = wheel.z(k); terrain.ground(x, z, g); const road = terrain.roadAt(x, z); let deck = null; for (const d of decks) { const dx = x - d.x, dz = z - d.z, c = Math.cos(d.yaw), s = Math.sin(d.yaw); if (d.wide !== false && Math.abs(dx * c - dz * s) < d.w / 2 && Math.abs(dx * s + dz * c) < d.len / 2 + 2) deck = d; } wheel.floor[k] = deck ? Math.max(deck.y, g.h) : g.h; let bad = 0; const ci = Math.floor((x + half) / 2), cj = Math.floor((z + half) / 2); for (let j = -2; j <= 1; j++) for (let i = -2; i <= 1; i++) { const a = ci + i, b = cj + j; if (a < 0 || b < 0 || a >= n || b >= n || foot.cost[b * n + a] === WALL) bad++; } wheel.cost[k] = deck ? 0 : g.ny < steep || Math.hypot(x, z) > terrain.limit - 8 || bad > (road < 1 ? 3 : 0) ? WALL : road < 1 ? 0 : 14; }
  }
}
