// How soldiers and drivers that the computer plays find their way. The map becomes two grids, a fine one for feet and a coarse
// one for wheels; a field of arrows towards a goal is worked out once and then shared by everybody who wants to go there.
const STRAIGHT = 10, SLANT = 14, WALL = 255;
const AROUND = [[1, 0, STRAIGHT], [-1, 0, STRAIGHT], [0, 1, STRAIGHT], [0, -1, STRAIGHT], [1, 1, SLANT], [1, -1, SLANT], [-1, 1, SLANT], [-1, -1, SLANT]];

class Grid {
  constructor(cell, half) { this.cell = cell; this.half = half; this.n = Math.ceil(half * 2 / cell); this.cost = new Uint8Array(this.n * this.n); this.floor = new Float32Array(this.n * this.n); this.gate = new Uint8Array(this.n * this.n); this.fields = new Map(); }
  at(x, z) { const { n, cell, half } = this, i = Math.min(n - 1, Math.max(0, Math.floor((x + half) / cell))), j = Math.min(n - 1, Math.max(0, Math.floor((z + half) / cell))); return j * n + i; }
  x(k) { return (k % this.n + 0.5) * this.cell - this.half; }
  z(k) { return (Math.floor(k / this.n) + 0.5) * this.cell - this.half; }
  open(x, z) { return this.cost[this.at(x, z)] < WALL; }
  /** Can you step from one square to the next? A thin wall may stand on the line between two that are both free: gate has 1 for one towards +x, 2 for one towards +z. */
  step(k, m) { const { n, cost, gate } = this; if (cost[m] === WALL) return false; const d = m - k; if (d === 1) return !(gate[k] & 1); if (d === -1) return !(gate[m] & 1); if (d === n) return !(gate[k] & 2); if (d === -n) return !(gate[m] & 2); if (!d) return true; const a = k + (d === n + 1 || d === 1 - n ? 1 : -1), b = k + (d > 0 ? n : -n); return this.step(k, a) && this.step(a, m) && this.step(k, b) && this.step(b, m); }
  straight(x, z, u, v) { const l = Math.hypot(u - x, v - z), m = Math.ceil(l / this.cell * 2.4); let k = this.at(x, z); for (let i = 1; i <= m; i++) { const t = i / m, q = this.at(x + (u - x) * t, z + (v - z) * t); if (q === k) continue; if (!this.step(k, q)) return false; k = q; } return true; }
  /** The open square nearest to a place. */
  free(x, z, reach = 14) { const k = this.at(x, z); if (this.cost[k] < WALL) return k; const { n } = this, ci = k % n, cj = Math.floor(k / n); for (let r = 1; r < reach; r++) for (let j = -r; j <= r; j++) for (let i = -r; i <= r; i++) { if (Math.max(Math.abs(i), Math.abs(j)) !== r) continue; const a = ci + i, b = cj + j; if (a < 0 || b < 0 || a >= n || b >= n) continue; const q = b * n + a; if (this.cost[q] < WALL) return q; } return k; }
  /** Something may stand on the very spot, such as a lighthouse. Then any open square about as near will do, or one army would have to walk round to the other side of it. */
  round(x, z, goal) { if (goal === this.at(x, z)) return [goal]; const all = [], r = Math.hypot(this.x(goal) - x, this.z(goal) - z) + this.cell * 1.5, y = this.floor[goal], m = Math.ceil(r / this.cell); for (let j = -m; j <= m; j++) for (let i = -m; i <= m; i++) { const u = x + i * this.cell, v = z + j * this.cell; if (Math.hypot(i, j) * this.cell > r) continue; const k = this.at(u, v); if (this.cost[k] < WALL && Math.abs(this.floor[k] - y) < 1.5 && !all.includes(k)) all.push(k); } return all.length ? all : [goal]; }
  /** Which of its eight neighbours every square leads to, as bits in the order of AROUND. Has to be done after the squares are known. */
  weave() { const { n, cost, floor, cell } = this, W = this.ways = new Uint8Array(n * n); for (let k = 0; k < n * n; k++) { if (cost[k] === WALL) continue; const i = k % n, j = (k - i) / n; AROUND.forEach(([a, b], q) => { const p = i + a, r = j + b; if (p < 0 || r < 0 || p >= n || r >= n) return; const m = r * n + p; if (Math.abs(floor[m] - floor[k]) <= cell * 1.15 && this.step(k, m)) W[k] |= 1 << q; }); } }
  /** Distances to a goal from everywhere, in tenths of a square. Fields are kept: battles have few goals. */
  field(x, z) { const f = this.begin(x, z); while (!f.ready) this.work(f, 1e9); return f; }
  /** The same, but only started: work() does it bit by bit. */
  begin(x, z) {
    const goal = this.free(x, z); let f = this.fields.get(goal); this.clock = (this.clock || 0) + 1; if (f) { f.used = this.clock; return f; } if (!this.ways) this.weave(); const D = new Uint16Array(this.n * this.n).fill(65535); const all = this.round(x, z, goal); for (const k of all) D[k] = 0; f = { D, goal, buckets: [all], at: 0, ready: false, used: this.clock }; this.fields.set(goal, f);
    if (this.fields.size > 26) { let old = null; for (const [k, v] of this.fields) if (v !== f && (!old || v.used < old[1].used)) old = [k, v]; this.fields.delete(old[0]); } return f;
  }
  /** Goes on with a field for about `most` squares. */
  work(f, most) {
    const { n, cost, ways } = this, { D, buckets } = f, to = this.jump ??= AROUND.map(([a, b]) => b * n + a); let d = f.at; for (; d < buckets.length && most > 0; d++) { const list = buckets[d]; if (!list) continue; for (const k of list) { if (D[k] !== d) continue; most--; const w = ways[k]; for (let q = 0; q < 8; q++) { if (!(w & 1 << q)) continue; const m = k + to[q], e = d + AROUND[q][2] + cost[m]; if (e < D[m] && e < 65000) { D[m] = e; (buckets[e] ??= []).push(m); } } } buckets[d] = null; } f.at = d; if (d >= buckets.length) { f.ready = true; f.buckets = null; } return f.ready;
  }
  /** Forget the squares nobody can get to from these places: a goal inside a rock would send everyone nowhere. */
  keep(...from) { const ok = new Uint8Array(this.cost.length); for (const p of from) { const { D } = this.field(p.x, p.z); for (let k = 0; k < D.length; k++) if (D[k] < 65535) ok[k] = 1; } for (let k = 0; k < ok.length; k++) if (!ok[k]) this.cost[k] = WALL; this.fields.clear(); this.weave(); }
  /** Which way to go from here: writes a direction to out {x, z}. Returns how far it still is in metres, or Infinity. */
  way(f, x, z, out, ahead = 9, swim = 6) {
    const { n, cost, cell } = this, D = f.D; let k = this.at(x, z); if (cost[k] === WALL || D[k] === 65535) { const q = this.free(x, z, swim); out.x = this.x(q) - x; out.z = this.z(q) - z; const l = Math.hypot(out.x, out.z) || 1; out.x /= l; out.z /= l; return D[q] === 65535 ? Infinity : D[q] * cell / 10 + l; }
    // walk down the arrows for a while, and head for the last square that can be reached in a straight line: nobody walks in zigzags or cuts a corner
    const start = D[k]; let to = k; for (let s = 0; s < ahead; s++) { let best = D[k], next = k; for (let q = 0; q < 8; q++) { if (!(this.ways[k] & 1 << q)) continue; const m = k + (this.jump ??= AROUND.map(([a, b]) => b * n + a))[q]; if (D[m] < best) { best = D[m]; next = m; } } if (next === k) break; k = next; if (s && !this.straight(x, z, this.x(k), this.z(k))) break; to = k; }
    out.x = this.x(to) - x; out.z = this.z(to) - z; const l = Math.hypot(out.x, out.z); if (l < 0.01) { out.x = out.z = 0; return 0; } out.x /= l; out.z /= l; return start * cell / 10;
  }
}

export class Nav {
  /** decks: [{ x, z, yaw, len, w, y }] bridges and other floors above the ground. */
  constructor(terrain, world, decks, map) {
    const half = terrain.limit + 6, foot = this.foot = new Grid(2, half), full = new Uint8Array(foot.cost.length), blocked = (x, y, z, r) => world.solid(x, y + 0.7, z) < r || world.solid(x, y + 1.2, z) < r, wheel = this.wheel = new Grid(2, half), water = terrain.water, g = {};
    for (let k = 0; k < foot.cost.length; k++) {
      const x = foot.x(k), z = foot.z(k), r = Math.hypot(x, z); if (r > terrain.limit - 3) { foot.cost[k] = WALL; continue; } terrain.ground(x, z, g); let y = g.h, deck = false; for (const d of decks) { const dx = x - d.x, dz = z - d.z, c = Math.cos(d.yaw), s = Math.sin(d.yaw); if (Math.abs(dx * c - dz * s) < d.w / 2 - 0.3 && Math.abs(dx * s + dz * c) < d.len / 2 + 1.5 && d.y > y - 0.5) { y = Math.max(y, d.y); deck = true; } }
      foot.floor[k] = y; const near = [[0, 0], [1, 0], [0, 1], [1, 1], [-1, 0], [0, -1]].some(([a, b]) => world.cells.has(Math.floor((x + a) / 3) * 4096 + Math.floor((z + b) / 3))); if (near && !deck) { const e = blocked(x + 1, y, z, 0.3), f = blocked(x, y, z + 1, 0.3); foot.gate[k] = (e ? 1 : 0) | (f ? 2 : 0); if (e || f || blocked(x - 1, y, z, 0.3) || blocked(x, y, z - 1, 0.3) || blocked(x + 0.6, y, z + 0.6, 0.3) || blocked(x - 0.6, y, z - 0.6, 0.3)) full[k] = 1; } const deep = water - y; if (deep > 0.75 || !deck && g.ny < 0.66) { foot.cost[k] = WALL; continue; } if (world.dist(x, y + 0.75, z) < 0.42 || world.dist(x, y + 1.25, z) < 0.3) { foot.cost[k] = WALL; continue; } foot.cost[k] = (deck ? 0 : Math.round((1 - g.ny) * 30)) + (deep > 0 ? 8 : 0);
    }
    // wheels need room on both sides: how many squares is it to the next thing in the way?
    const n = foot.n, steep = map.steep ?? 0.84, room = new Uint8Array(n * n).fill(9), queue = []; for (let k = 0; k < n * n; k++) if (full[k] || foot.cost[k] === WALL && terrain.roadAt(foot.x(k), foot.z(k)) > 2.5) { room[k] = 0; queue.push(k); } for (let h = 0; h < queue.length; h++) { const k = queue[h], i = k % n, j = (k - i) / n; if (room[k] >= 5) continue; for (const [a, b] of AROUND) { const p = i + a, q = j + b; if (p < 0 || q < 0 || p >= n || q >= n) continue; const m = q * n + p; if (room[m] > room[k] + 1) { room[m] = room[k] + 1; queue.push(m); } } }
    for (let k = 0; k < wheel.cost.length; k++) { const x = wheel.x(k), z = wheel.z(k); terrain.ground(x, z, g); let deck = null, off = 0; for (const d of decks) { const dx = x - d.x, dz = z - d.z, c = Math.cos(d.yaw), s = Math.sin(d.yaw), side = Math.abs(dx * c - dz * s), along = Math.abs(dx * s + dz * c); if (d.wide !== false && side < d.w / 2 + 1 && along < d.len / 2 + 1) { deck = d; off = side; } }
      wheel.floor[k] = deck ? Math.max(deck.y, g.h) : g.h; const road = terrain.roadAt(x, z), q = room[k]; wheel.cost[k] = deck ? off > Math.max(1.05, deck.w / 2 - 1.3) ? WALL : off > 1.2 ? 24 : 0 : g.ny < steep || Math.hypot(x, z) > terrain.limit - 8 || q < 2 || water - g.h > 0.9 ? WALL : (road < 1 ? 0 : 7) + [0, 0, 16, 7, 2][Math.min(4, q)]; }
    // and boats need deep water, with nothing standing in it
    if (map.boats) { const sea = this.sea = new Grid(3, half); for (let k = 0; k < sea.cost.length; k++) { const x = sea.x(k), z = sea.z(k), deep = water - terrain.heightAt(x, z); sea.floor[k] = water; sea.cost[k] = deep < 1.4 || map.buoys.some((b) => Math.hypot(x - b.x, z - b.z) < 6.5) || Math.hypot(x, z) > terrain.limit - 14 || [0.8, 1.9].some((r) => AROUND.some(([a, b]) => world.solid(x + a * r, water + 0.4, z + b * r) < 0.55)) ? WALL : deep < 2.6 ? 14 : 0; } }
  }
}
