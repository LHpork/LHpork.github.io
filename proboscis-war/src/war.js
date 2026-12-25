// The war that never ends: battle, vote, next battle, for as long as anybody is there. One machine keeps the books; see game.js for the rest.
import { MAPS } from './maps.js';
import { MODES, MODE_IDS, eventAt } from './modes.js';
import { mulberry } from './rng.js';

export const VOTE = 18, MAP_IDS = MAPS.map((m) => m.id);
const some = (r, list, n) => { const l = [...list], out = []; while (out.length < n && l.length) out.push(l.splice(Math.floor(r() * l.length), 1)[0]); return out; };
/** What there is to vote on after a battle: three maps and three modes, none of them the last one. wishes: what the players would like best. */
export function ballot(seed, last = {}, wishes = []) {
  const r = mulberry(seed), pick = (all, old, want) => { const first = [...new Set(want.filter((w) => all.includes(w) && w !== old))].slice(0, 2); return some(r, [...first, ...some(r, all.filter((x) => x !== old && !first.includes(x)), 3 - first.length)], 3); }; const maps = pick(MAP_IDS, last.map, wishes.map((w) => w?.map)), modes = pick(MODE_IDS, last.mode, wishes.map((w) => w?.mode));
  if (last.map !== 'jungle' && !maps.includes('jungle') && r() < 0.6) maps[Math.floor(r() * 3)] = 'jungle';       // the main theatre of the war comes up more often than the others
  return { maps, modes };
}
/** votes: [[map, mode], ...] with numbers 0 to 2, or -1 for no opinion. Whoever has most wins; chance settles a tie. */
export function count(votes, r = Math.random) { const n = [[0, 0, 0], [0, 0, 0]]; for (const v of votes) for (const k of [0, 1]) if (v[k] >= 0 && v[k] < 3) n[k][v[k]]++; const best = n.map((l) => { const top = Math.max(...l), t = [0, 1, 2].filter((i) => l[i] === top); return t[Math.floor(r() * t.length)]; }); return { n, best }; }
export const firstBattle = (wish) => ({ map: wish?.map && MAP_IDS.includes(wish.map) ? wish.map : 'jungle', mode: wish?.mode && MODES[wish.mode] ? wish.mode : 'grand' });
/** Everything that makes a battle what it is. */
export const orders = (map, mode, now = Date.now()) => ({ map, mode, event: eventAt(now).id, seed: Math.floor(Math.random() * 1e9), clock: Math.floor(now / 1000) % 960000 });
