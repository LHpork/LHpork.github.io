// The war that never ends: battle, a short break, next battle, for as long as anybody is there. Online it goes round three places, and what
// it is about changes with every round. One machine keeps the books; see game.js for the rest.
import { MAPS } from './maps.js';
import { MODES, eventAt } from './modes.js';

export const BREAK = 12, MAP_IDS = MAPS.map((m) => m.id), ROUND = ['forest', 'trenches', 'hills'], TURN = ['tdm', 'dom', 'koth', 'ctf'], SEA = 'islands';
/** Everything that makes a battle what it is. bots: does the computer make up the numbers? fixed: always this mode, only the place changes. */
export const orders = (map, mode, { bots = false, fixed = false, now = Date.now() } = {}) => ({ map, mode: MODES[mode] ? mode : 'tdm', event: eventAt(now).id, seed: Math.floor(Math.random() * 1e9), clock: Math.floor(now / 1000) % 960000, ...(bots && { bots }), ...(fixed && { fixed }) });
const next = (list, x) => list[(list.indexOf(x) + 1) % list.length];
/** The battle after this one: the next place, and unless somebody chose what to fight for, the next thing to fight for. Ships stay at sea. */
export const after = (o, now = Date.now()) => orders(MODES[o.mode]?.sea ? o.map : next(ROUND, o.map), o.fixed || MODES[o.mode]?.sea ? o.mode : next(TURN, o.mode), { bots: o.bots, fixed: o.fixed, now });
export const firstBattle = (sea = false) => sea ? orders(SEA, 'naval') : orders(ROUND[0], TURN[0]);
