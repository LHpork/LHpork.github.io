// What a player has chosen, and what they have earned. Kept on this device, and nowhere else.
import { cleanLook, cleanGarage, STARTER } from './cosmetics.js';
import { cleanLoadout, LOADOUT } from './arsenal.js';

const KEY = 'pwar-you', heard = [];
export const DEFAULTS = { volume: 0.8, music: 0.4, voices: 0.9, mic: 1, level: -1, turn: 'snap', vignette: 0.6, seated: 0, walk: 0, lefty: 0, look: 1, shake: 1, names: 1, name: '', xp: 0, wins: 0, battles: 0, knocks: 0, wearing: STARTER, garage: {}, loadout: LOADOUT, wish: null, seen: 0 };
const NUM = { volume: [0, 1], music: [0, 1], voices: [0, 1], mic: [0, 1], level: [-1, 2], vignette: [0, 1], seated: [0, 1], walk: [0, 1], lefty: [0, 1], look: [0, 1], shake: [0, 1], names: [0, 1], xp: [0, 1e9], wins: [0, 1e9], battles: [0, 1e9], knocks: [0, 1e9], seen: [0, 9] };
const read = () => { try { return JSON.parse(globalThis.localStorage?.getItem(KEY) || '{}') || {}; } catch { return {}; } };
/** Whatever is on the disk, this is something the game can use. */
export function clean(o = {}) { const s = { ...DEFAULTS }; for (const [k, [lo, hi]] of Object.entries(NUM)) if (Number.isFinite(o[k])) s[k] = Math.min(hi, Math.max(lo, o[k])); if (o.turn === 'smooth') s.turn = 'smooth'; s.name = cleanName(o.name); s.wearing = cleanLook(o.wearing || STARTER); s.garage = cleanGarage(o.garage); s.loadout = cleanLoadout(o.loadout); const w = o.wish, word = (x) => typeof x === 'string' && /^[a-z]{2,12}$/.test(x) ? x : null; s.wish = w && (word(w.map) || word(w.mode)) ? { map: word(w.map), mode: word(w.mode) } : null; return s; }
export const cleanName = (n) => String(n || '').replace(/[^\p{L}\p{N} _.-]/gu, '').trim().slice(0, 14);
export const settings = clean(read());
let due = 0;
export function save() { if (due) return; due = setTimeout(() => { due = 0; try { globalThis.localStorage?.setItem(KEY, JSON.stringify(settings)); } catch { /* a private window */ } }, 200); }
export function set(k, v) { settings[k] = v; Object.assign(settings, clean(settings)); save(); for (const f of heard) f(k, settings[k]); }
/** f(key, value) is called now for everything, and again whenever something changes. */
export function onSetting(f) { heard.push(f); for (const k in settings) f(k, settings[k]); }
const A = 'Bold Brave Lucky Swift Mighty Sneaky Jolly Rusty Turbo Royal Grumpy Salty Dizzy Sunny Stormy Wild Happy Iron'.split(' '), B = 'Mango Banana Coconut Papaya Snout Honker Schnozz Bugle Kapok Durian Trumpet Hornbill Gibbon Beak Pepper Nugget Pickle Moss'.split(' ');
export const someName = () => { const r = (l) => l[Math.floor(Math.random() * l.length)]; let n; do n = r(A) + ' ' + r(B); while (n.length > 14); return n; };
if (!settings.name) { settings.name = someName(); save(); }
