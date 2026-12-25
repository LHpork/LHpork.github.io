// Every map: both armies can walk and drive to everything that matters, no road is blocked, and nobody has a shorter way than the other side.
import test from 'node:test'; import assert from 'node:assert/strict'; import { Battlefield } from '../src/battlefield.js'; import { MAPS } from '../src/maps.js';
test('eight maps', () => assert.equal(MAPS.length, 8));
for (const m of MAPS) test(m.name, () => {
  const f = new Battlefield(m.id); f.lay(); f.plant(); f.find(); const o = {}, Z = f.zones; assert.equal(Z.length, 5);
  for (const [kind, g] of [['foot', f.nav.foot], ['wheel', f.nav.wheel]]) {
    const far = [0, 1].map((t) => { const b = f.bases[t], from = kind === 'foot' ? b.spawns : [b.pads.tank[0].pos]; return [...(t ? [...Z].reverse() : Z), f.bases[1 - t].flag].map((z) => { const F = g.field(z.x, z.z), l = from.map((p) => g.way(F, p.x, p.z, o)); assert.ok(l.every(Number.isFinite), `${m.id}: ${kind} from base ${t} to ${z.x.toFixed(0)},${z.z.toFixed(0)}`); return l.reduce((a, b) => a + b, 0) / l.length; }); });
    far[0].forEach((d, i) => assert.ok(Math.max(d, far[1][i]) / Math.min(d, far[1][i]) < 1.3, `${m.id}: ${kind} to ${'ABCDEF'[i]} takes one side ${d.toFixed(0)} m and the other ${far[1][i].toFixed(0)} m`));
  }
  const g = f.nav.wheel; m.roads.forEach((r, n) => { if (m.id === 'jungle' && n === 6) return; /* the path round the temple is for feet */ for (let k = 1; k < r.pts.length; k++) { const [a, b] = [r.pts[k - 1], r.pts[k]], l = Math.hypot(a[0] - b[0], a[1] - b[1]), d = g.way(g.field(b[0], b[1]), a[0], a[1], o); assert.ok(d < l * 2.6 + 25, `${m.id}: something stands on the road from ${a.slice(0, 2)} to ${b.slice(0, 2)}: ${l.toFixed(0)} m take ${d.toFixed(0)} m`); } });
  for (const b of f.bases) for (const s of b.spawns) { const y = f.world.terrain.heightAt(s.x, s.z); assert.ok(f.world.dist(s.x, y + 1, s.z) > 0.2, `${m.id}: a start inside something at ${s.x.toFixed(1)},${s.z.toFixed(1)}`); assert.ok(y > f.world.terrain.water - 0.3, 'a start under water'); }
});
