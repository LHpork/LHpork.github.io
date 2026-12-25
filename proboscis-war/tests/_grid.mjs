import { Battlefield } from '../src/battlefield.js';
const [,, id, x0, x1, z0, z1, which = 'wheel'] = process.argv; const f = new Battlefield(id); f.lay(); f.plant(); f.find(); const g = f.nav[which], from = f.bases[0].pads.tank[0].pos, D = g.field(from.x, from.z).D;
for (let z = +z0; z <= +z1; z += 2) { let t = String(z).padStart(5) + ' '; for (let x = +x0; x <= +x1; x += 2) { const k = g.at(x, z), r = f.terrain.roadAt(x, z) < 0; t += g.cost[k] === 255 ? (r ? '%' : '#') : D[k] === 65535 ? '?' : r ? '.' : g.cost[k] > 15 ? '+' : ':'; } console.log(t); }
