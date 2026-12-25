import { Battlefield } from '/home/user/LHpork.github.io/proboscis-war/src/battlefield.js';
import { Vehicle, idle, KINDS, FLEET } from '/home/user/LHpork.github.io/proboscis-war/src/fleet.js';
import { Driver } from '../src/driver.js';
for (const id of (process.argv[2] || 'jungle').split(',')) {
  const f = new Battlefield(id); f.lay(); f.plant(); f.find(); const { world, nav } = f, goal = f.bases[1].flag; const out = {};
  for (const kind of KINDS) { const pad = f.bases[0].pads[kind][0], v = new Vehicle(0, kind, 0, pad.pos, pad.yaw); world.movers = [v]; const D = new Driver(v); const c = idle(); let t0 = performance.now(), T = 0, dist = 0, stuck = 0, top = 0, worst = 0, under = 0; const field = nav.wheel.field(goal.x, goal.z), dir = {}, dt = 1 / 60, trail = [], why = {}; if (FLEET[kind].fly) v.seats[0] = 1;
    for (; T < 110; T += dt) { if (FLEET[kind].fly) { dist = D.fly(dt, world.terrain, goal, 26); Object.assign(c, D.ctl); if (dist < 16) break; }
      else { dist = D.drive(dt, nav, field, 20); if (dist < 20) break; Object.assign(c, D.ctl); }
      const hit = v.step(dt, c, world); if (v.struck && T > 60) { const S = v.struck, k = S === world.earth ? 'earth' : S.min ? `${S.mat.name} ${S.min.x.toFixed(0)},${S.min.y.toFixed(1)},${S.min.z.toFixed(0)}..${S.max.x.toFixed(0)},${S.max.y.toFixed(1)},${S.max.z.toFixed(0)} g${world.terrain.heightAt(v.pos.x, v.pos.z).toFixed(1)}` : 'edge'; why[k] = (why[k] || 0) + 1; } worst = Math.max(worst, hit); top = Math.max(top, v.vel.length()); under = Math.max(under, world.terrain.heightAt(v.pos.x, v.pos.z) - v.pos.y); if (!Number.isFinite(v.pos.x)) { console.log('NaN', kind); break; } if (Math.floor(T) !== Math.floor(T - dt) && Math.floor(T) % 12 === 0) trail.push(v.pos.x.toFixed(0) + ',' + v.pos.z.toFixed(0)); }
    out[kind] = `${T.toFixed(0)}s left ${dist.toFixed(0)}m top ${top.toFixed(1)} bump ${worst.toFixed(1)} under ${under.toFixed(2)} ${(1000 * (performance.now() - t0) / (T * 60)).toFixed(0)}us/step ${dist > 25 ? trail.slice(-3).join(' ') + ' | ' + Object.entries(why).sort((a, b) => b[1] - a[1]).slice(0, 3).map((q) => q.join(' x')).join(' ; ') : ''}`; }
  console.log(id, out);
}
