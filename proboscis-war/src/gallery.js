// The pictures in the menu. All of them were taken inside the game by tools/pictures.mjs and lie side by side in three files.
import { CATALOGUE } from './cosmetics.js';

export const WIDE = [1440, 480], TILE = [640, 360], CELL = [384, 144], FACE = [216, 160];
const rows = (names, per, [w, h], y = 0) => Object.fromEntries(names.map((k, i) => [k, [i % per * w, y + Math.floor(i / per) * h]]));
/** name: [x, y, width, height] in the file. */
export const SCENES = { war: [0, 0, ...WIDE], ...rows(['naval', 'training', 'friends', 'soldier', 'forest', 'trenches', 'hills', 'islands', 'jungle', 'desert', 'snow', 'city', 'airfield', 'canyon'], 3, TILE, WIDE[1]) };
export const GEAR = rows(['m4', 'ak47', 'm16', 'm24', 'svd', 'm870', 'm1014', 'm249', 'm240', 'm79', 'rpg7', 'javelin', 'm9', 'm1911', 'grenade', 'smoke', 'medkit', 'mine', 'tank', 'apc', 'humvee', 'jeep', 'truck', 'heli', 'boat'], 3, CELL);
/** What there is to wear, as 'hat:helmet'. */
export const LOOKS = rows(Object.entries(CATALOGUE).flatMap(([kind, L]) => L.map((o) => `${kind}:${o.id}`)), 8, FACE);

let scenes = null, gear = null, looks = null; const fetchOne = (url) => new Promise((done) => { const i = new Image(); i.onload = () => done(i); i.onerror = () => done(null); i.src = url; });
export async function loadGallery(base) { [scenes, gear, looks] = await Promise.all(['scenes', 'gear', 'looks'].map((n) => fetchOne(`${base}${n}.webp`))); }
/** A scene that fills a field, cut to its shape. x, y: which part of it stays in sight, 0 to 1. near: how much closer. */
export function scene(g, name, X, Y, W, H, { x = 0.5, y = 0.5, near = 1 } = {}) {
  const q = SCENES[name]; if (!scenes || !q) { g.fillStyle = '#3a3226'; g.fillRect(X, Y, W, H); return; } const [sx, sy, sw = TILE[0], sh = TILE[1]] = q, k = Math.max(W / sw, H / sh) * near, w = W / k, h = H / k; g.drawImage(scenes, sx + (sw - w) * x, sy + (sh - h) * y, w, h, X, Y, W, H);
}
/** A gun, a piece of equipment, a vehicle, or something to wear, as big as the field allows. */
export function gearIn(g, name, X, Y, W, H) { const q = GEAR[name] || LOOKS[name], from = GEAR[name] ? gear : looks, S = GEAR[name] ? CELL : FACE; if (!from || !q) return; const k = Math.min(W / S[0], H / S[1]), w = S[0] * k, h = S[1] * k; g.drawImage(from, q[0], q[1], ...S, X + (W - w) / 2, Y + (H - h) / 2, w, h); }
