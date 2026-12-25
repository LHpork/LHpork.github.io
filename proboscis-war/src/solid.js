// The solid world, built from shapes that know how far away they are. That makes sweeping a hand or a wheel through them
// cheap, exact and free of the tunnelling you get from thin triangle meshes. Vehicles are solid too, and move.
import { Vector3, Quaternion } from 'three';

export const MAT = {
  earth: { name: 'earth', grip: true },
  wood: { name: 'wood', grip: true },
  stone: { name: 'stone', grip: true },
  metal: { name: 'metal', grip: true },
  cloth: { name: 'cloth', grip: true },
  leaf: { name: 'leaf', grip: true, bounce: 1 },
  edge: { name: 'stone', grip: false, slick: true },   // the edge of the world
};
const CELL = 3, REACH = 0.6;
const wallShape = { mat: MAT.edge };
const g = {}, q = new Vector3(), qi = new Quaternion();

export class World {
  /** terrain: see terrain.js. */
  constructor(terrain) { this.terrain = terrain; this.limit = terrain.limit; this.cells = new Map(); this.shapes = []; this.movers = []; this.earth = { mat: MAT[terrain.map.earth || 'earth'] }; }

  /** Tapered capsule: trunks, branches, logs, roots. */
  cone(a, b, ra, rb, mat = MAT.wood) {
    const d = b.clone().sub(a), r = Math.max(ra, rb);
    return this.#add({ a: a.clone(), d, len2: d.lengthSq() || 1e-9, ra, rb, mat,
      min: a.clone().min(b).subScalar(r), max: a.clone().max(b).addScalar(r),
      dist(x, y, z) {
        x -= this.a.x; y -= this.a.y; z -= this.a.z;
        const t = Math.min(1, Math.max(0, (x * d.x + y * d.y + z * d.z) / this.len2));
        return Math.hypot(x - d.x * t, y - d.y * t, z - d.z * t) - (ra + (rb - ra) * t);
      } });
  }
  /** Oriented box: planks and platforms. */
  box(center, quat, half, mat = MAT.wood) {
    const inv = quat.clone().invert(), e = new Vector3(), min = center.clone(), max = center.clone();
    for (let i = 0; i < 8; i++) {
      e.set(i & 1 ? half.x : -half.x, i & 2 ? half.y : -half.y, i & 4 ? half.z : -half.z).applyQuaternion(quat).add(center);
      min.min(e); max.max(e);
    }
    return this.#add({ mat, min, max, dist(x, y, z) {
      q.set(x, y, z).sub(center).applyQuaternion(inv);
      const dx = Math.abs(q.x) - half.x, dy = Math.abs(q.y) - half.y, dz = Math.abs(q.z) - half.z;
      return Math.hypot(Math.max(dx, 0), Math.max(dy, 0), Math.max(dz, 0)) + Math.min(0, Math.max(dx, dy, dz));
    } });
  }
  /** Convex hull from a triangle geometry in world space: rocks, caps, monoliths. */
  hull(geometry, mat = MAT.stone) {
    const p = geometry.attributes.position, planes = [], a = new Vector3(), b = new Vector3(), c = new Vector3();
    const min = new Vector3(1e9, 1e9, 1e9), max = min.clone().negate();
    for (let i = 0; i < p.count; i++) { a.fromBufferAttribute(p, i); min.min(a); max.max(a); }
    for (let i = 0; i < p.count; i += 3) {
      a.fromBufferAttribute(p, i); b.fromBufferAttribute(p, i + 1).sub(a); c.fromBufferAttribute(p, i + 2).sub(a);
      b.cross(c); if (b.lengthSq() < 1e-10) continue; b.normalize();
      const w = b.dot(a);
      let same = false;
      for (let k = 0; k < planes.length; k += 4)
        if (planes[k] * b.x + planes[k + 1] * b.y + planes[k + 2] * b.z > 0.9999 && Math.abs(planes[k + 3] - w) < 1e-3) { same = true; break; }
      if (!same) planes.push(b.x, b.y, b.z, w);
    }
    const f = new Float32Array(planes);
    return this.#add({ mat, min, max, dist(x, y, z) {
      let m = -1e9;
      for (let k = 0; k < f.length; k += 4) { const s = f[k] * x + f[k + 1] * y + f[k + 2] * z - f[k + 3]; if (s > m) m = s; }
      return m;
    } });
  }
  #add(s) {
    this.shapes.push(s);
    for (let i = Math.floor((s.min.x - REACH) / CELL); i <= Math.floor((s.max.x + REACH) / CELL); i++)
      for (let j = Math.floor((s.min.z - REACH) / CELL); j <= Math.floor((s.max.z + REACH) / CELL); j++) {
        const k = i * 4096 + j; let l = this.cells.get(k); if (!l) this.cells.set(k, l = []); l.push(s);
      }
    return s;
  }

  /** Distance to the nearest surface (capped at REACH); this.hit is that surface. */
  dist(x, y, z) {
    this.terrain.ground(x, z, g); let best = (y - g.h) * g.ny; this.hit = this.earth; const r = Math.hypot(x, z); if (this.limit - r < best) { best = this.limit - r; this.hit = wallShape; } if (best > REACH) best = REACH;
    const list = this.cells.get(Math.floor(x / CELL) * 4096 + Math.floor(z / CELL));
    if (list) for (const s of list) { if (x < s.min.x - best || x > s.max.x + best || y < s.min.y - best || y > s.max.y + best || z < s.min.z - best || z > s.max.z + best) continue; const d = s.dist(x, y, z); if (d < best) { best = d; this.hit = s; } }
    for (const m of this.movers) { const dx = x - m.pos.x, dy = y - m.pos.y, dz = z - m.pos.z, R = m.radius + best; if (m === this.ignore || dx * dx + dy * dy + dz * dz > R * R) continue; const d = m.dist(x, y, z); if (d < best) { best = d; this.hit = m; } }
    return best;
  }
  /** The first thing a straight line meets, or null. Leaves the distance in this.far. from and dir: vectors, dir one metre long. */
  ray(from, dir, max, skip = null) {
    let best = max, hit = null; const { x: ox, y: oy, z: oz } = from, { x: dx, y: dy, z: dz } = dir;
    // the ground: walk along it until we are under it, then close in on the place
    const T = this.terrain; let t = 0, last = 0, gap = oy - T.heightAt(ox, oz); if (gap < 0) { this.far = 0; return this.earth; }
    while (t < best) { t += Math.max(0.35, Math.min(8, gap * 0.45)); if (t > best) t = best; gap = oy + dy * t - T.heightAt(ox + dx * t, oz + dz * t); if (gap < 0) { let a = last, b = t; for (let i = 0; i < 8; i++) { const m = (a + b) / 2; if (oy + dy * m < T.heightAt(ox + dx * m, oz + dz * m)) b = m; else a = m; } best = b; hit = this.earth; break; } if (t >= best) break; last = t; }
    // everything that stands on it: square by square
    let i = Math.floor(ox / CELL), j = Math.floor(oz / CELL); const si = dx > 0 ? 1 : -1, sj = dz > 0 ? 1 : -1, ti = Math.abs(dx) > 1e-9 ? CELL / Math.abs(dx) : 1e9, tj = Math.abs(dz) > 1e-9 ? CELL / Math.abs(dz) : 1e9; let ni = Math.abs(dx) > 1e-9 ? ((i + (si > 0 ? 1 : 0)) * CELL - ox) / dx : 1e9, nj = Math.abs(dz) > 1e-9 ? ((j + (sj > 0 ? 1 : 0)) * CELL - oz) / dz : 1e9, at = 0; const mark = ++this.mark || (this.mark = 1);
    while (at < best) { const list = this.cells.get(i * 4096 + j); if (list) for (const s of list) { if (s.mark === mark) continue; s.mark = mark; const d = this.#pierce(s, ox, oy, oz, dx, dy, dz, best); if (d < best) { best = d; hit = s; } } if (ni < nj) { at = ni; ni += ti; i += si; } else { at = nj; nj += tj; j += sj; } }
    for (const m of this.movers) { if (m === skip) continue; const px = m.pos.x - ox, py = m.pos.y - oy, pz = m.pos.z - oz, along = px * dx + py * dy + pz * dz, off = px * px + py * py + pz * pz - along * along; if (off > m.radius * m.radius || along < -m.radius || along - m.radius > best) continue; let q = Math.max(0, along - m.radius); for (let k = 0; k < 28 && q < best; k++) { const d = m.dist(ox + dx * q, oy + dy * q, oz + dz * q); if (d < 0.02) { best = q; hit = m; break; } q += Math.max(d, 0.03); if (q > along + m.radius) break; } }
    this.far = best; return hit;
  }
  #pierce(s, ox, oy, oz, dx, dy, dz, best) {
    let a = 0, b = best; for (const [o, d, lo, hi] of [[ox, dx, s.min.x, s.max.x], [oy, dy, s.min.y, s.max.y], [oz, dz, s.min.z, s.max.z]]) { if (Math.abs(d) < 1e-9) { if (o < lo || o > hi) return 1e9; continue; } let p = (lo - o) / d, q = (hi - o) / d; if (p > q) { const w = p; p = q; q = w; } if (p > a) a = p; if (q < b) b = q; if (a > b) return 1e9; }
    for (let k = 0; k < 40 && a <= b; k++) { const d = s.dist(ox + dx * a, oy + dy * a, oz + dz * a); if (d < 0.012) return a; a += Math.max(d, 0.01); } return 1e9;
  }
  /** Can you see from here to there? */
  clear(a, b, skip) { sight.copy(b).sub(a); const far = sight.length(); if (far < 0.01) return true; return !this.ray(a, sight.divideScalar(far), far - 0.05, skip); }
  /** Distance to the nearest thing that stands on the ground, leaving out the ground itself. Capped at REACH. */
  solid(x, y, z) {
    let best = REACH; for (const s of this.cells.get(Math.floor(x / CELL) * 4096 + Math.floor(z / CELL)) ?? []) if (y > s.min.y - best && y < s.max.y + best) best = Math.min(best, s.dist(x, y, z)); return best;
  }
  /** Which way leads away from that thing. */
  away({ x, y, z }, out) {
    const e = 0.01; out.set(this.solid(x + e, y, z) - this.solid(x - e, y, z), this.solid(x, y + e, z) - this.solid(x, y - e, z), this.solid(x, y, z + e) - this.solid(x, y, z - e));
    return out.lengthSq() < 1e-12 ? out.set(0, 1, 0) : out.normalize();
  }
  normal(p, out) {
    const e = 0.004, { x, y, z } = p;
    const a = this.dist(x + e, y - e, z - e), b = this.dist(x - e, y - e, z + e), c = this.dist(x - e, y + e, z - e), d = this.dist(x + e, y + e, z + e);
    out.set(a - b - c + d, -a - b + c + d, -a + b - c + d);
    return out.lengthSq() < 1e-14 ? out.set(0, 1, 0) : out.normalize();
  }
  /**
   * Moves a sphere from `from` towards `to`, stopping at the first surface.
   * Writes the end position to `out`; returns the surface hit or null.
   */
  sweep(from, to, radius, out) {
    const SKIN = 0.002;
    let dx = to.x - from.x, dy = to.y - from.y, dz = to.z - from.z;
    const len = Math.hypot(dx, dy, dz);
    out.copy(from);
    if (len < 1e-7) { const d = this.dist(from.x, from.y, from.z); return d < radius + SKIN ? this.hit : null; }
    dx /= len; dy /= len; dz /= len;
    let t = 0, d = this.dist(out.x, out.y, out.z) - radius;
    if (d < SKIN) {            // resting on something: only blocked if moving into it
      const hit = this.hit;
      this.normal(out, nrm);
      if (nrm.x * dx + nrm.y * dy + nrm.z * dz < -1e-4) return hit;
      t = Math.min(len, SKIN * 2);
    }
    for (let i = 0; i < 96 && t < len; i++) {
      out.set(from.x + dx * t, from.y + dy * t, from.z + dz * t);
      d = this.dist(out.x, out.y, out.z) - radius;
      if (d < SKIN) {
        const hit = this.hit;
        this.normal(out, nrm);
        if (nrm.x * dx + nrm.y * dy + nrm.z * dz < -1e-4) { t = Math.max(0, t - SKIN); out.set(from.x + dx * t, from.y + dy * t, from.z + dz * t); return hit; }
        d = SKIN * 2;
      }
      t += Math.min(d * 0.85 + 0.0005, 0.12);
    }
    out.copy(to);
    return null;
  }
  /** Pushes a sphere out of everything it overlaps. onHit(normal, surface). */
  pushOut(p, radius, onHit) {
    let moved = false;
    for (let i = 0; i < 6; i++) {
      const d = this.dist(p.x, p.y, p.z) - radius;
      if (d >= 0) break;
      const s = this.hit;
      this.normal(p, nrm);
      p.addScaledVector(nrm, -d + 0.0005);
      onHit?.(nrm, s); moved = true;
    }
    return moved;
  }
}
const nrm = new Vector3(), sight = new Vector3();
