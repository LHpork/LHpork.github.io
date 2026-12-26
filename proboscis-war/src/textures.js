// Loads the pictures in assets/ (the forest's are packed by tools/forest, the gore's by tools/vfx) and
// paints the few simple ones at start-up.
import { CanvasTexture, DataTexture, TextureLoader, RepeatWrapping, SRGBColorSpace } from 'three';
import { mulberry } from './rng.js';

function canvas(w, h, draw, { repeat = false, srgb = true } = {}) {
  const c = document.createElement('canvas'); c.width = w; c.height = h; draw(c.getContext('2d'), w, h);
  const t = new CanvasTexture(c); if (srgb) t.colorSpace = SRGBColorSpace; if (repeat) t.wrapS = t.wrapT = RepeatWrapping; t.anisotropy = 4; return t;
}
// Draws at every wrapped position so repeats have no seam.
const wrap = (w, h, x, y, f) => { for (const dx of [-w, 0, w]) for (const dy of [-h, 0, h]) f(x + dx, y + dy); };

/** The gore's pictures hold slopes and shades, the forest's hold colour and (_n) slopes. A picture that will not load is replaced by a plain one. */
export const SURFACES = ['oak', 'pale', 'pine', 'moss', 'litter', 'mud', 'rock', 'cliff', 'boards'];
export async function loadPictures(T) {
  const list = { skin: 4, flesh: 4, stains: 4, blood: 1, fireball: 1, leaves: 2 }; for (const k of SURFACES) { list[k] = ['moss', 'litter', 'mud', 'boards'].includes(k) ? 4 : 2; list[k + '_n'] = 2; }     // sharpness at a slant: every step costs drawing time
  await Promise.all(Object.entries(list).map(async ([k, sharp]) => {
    let t; try { t = await new TextureLoader().loadAsync(`assets/${k}.webp`); t.anisotropy = sharp; } catch { t = new DataTexture(new Uint8Array([128, 128, 128, 255]), 1, 1); }
    if (k === 'skin' || k === 'flesh' || SURFACES.includes(k.replace('_n', ''))) t.wrapS = t.wrapT = RepeatWrapping; if (k === 'leaves' || SURFACES.includes(k)) t.colorSpace = SRGBColorSpace; t.needsUpdate = true; T[k] = t;
  })); return T;
}
export function makeTextures() {
  const r = mulberry(11), T = {};
  // An insect's wing: thin skin between dark veins, clear enough to see the night through.
  T.wing = canvas(512, 256, (g, w, h) => {
    const top = (x) => h * (0.47 - 0.4 * Math.sin(Math.PI * Math.min(1, x * 0.92 + 0.06)) ** 0.6), low = (x) => h * (0.53 + 0.42 * Math.sin(Math.PI * Math.min(1, x ** 0.8 * 0.95 + 0.04)) ** 0.8), at = (x, k) => [x * w * 0.98 + 4, top(x) + (low(x) - top(x)) * k];
    g.beginPath(); for (let i = 0; i <= 40; i++) g.lineTo(...at(i / 40, 0)); for (let i = 40; i >= 0; i--) g.lineTo(...at(i / 40, 1)); g.closePath(); const q = g.createLinearGradient(0, 0, w, h); q.addColorStop(0, 'rgba(232,196,164,.6)'); q.addColorStop(0.5, 'rgba(214,210,204,.34)'); q.addColorStop(1, 'rgba(206,176,160,.5)'); g.fillStyle = q; g.fill(); g.save(); g.clip();
    g.strokeStyle = 'rgba(52,26,20,.92)'; g.lineCap = 'round'; for (const [k, l] of [[0.02, 9], [0.14, 5], [0.3, 4], [0.48, 4], [0.66, 3], [0.84, 3], [0.98, 5]]) { g.lineWidth = l; g.beginPath(); for (let i = 0; i <= 40; i++) { const x = i / 40; g.lineTo(...at(x, k + (0.5 - k) * Math.max(0, 1 - x * 5) + 0.02 * Math.sin(x * 9 + k * 20))); } g.stroke(); }
    g.lineWidth = 1.6; for (let i = 3; i < 46; i++) for (let k = 0; k < 6; k++) { const x = i / 46 + r() * 0.012, a = [0.02, 0.14, 0.3, 0.48, 0.66, 0.84, 0.98]; if (r() < 0.2) continue; g.beginPath(); g.moveTo(...at(x, a[k])); g.lineTo(...at(x + 0.012 * (r() - 0.3), a[k + 1])); g.stroke(); }
    g.fillStyle = 'rgba(46,20,16,.85)'; g.beginPath(); g.ellipse(w * 0.8, top(0.8) + 9, 24, 8, 0.1, 0, 7); g.fill(); g.restore();
  });
  T.glow = canvas(128, 128, (g, w) => { const q = g.createRadialGradient(64, 64, 0, 64, 64, 64); q.addColorStop(0, 'rgba(255,255,255,1)'); q.addColorStop(0.25, 'rgba(255,255,255,.45)'); q.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = q; g.fillRect(0, 0, w, w); });
  T.shaft = canvas(128, 256, (g, w, h) => { const img = g.createImageData(w, h); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const u = Math.sin(x / (w - 1) * Math.PI), s = 0.65 + 0.35 * Math.sin(x * 0.31) * Math.sin(x * 0.13 + 2), v = Math.min(1, y / h * 5) * Math.min(1, (1 - y / h) * 1.6), i = (y * w + x) * 4; img.data[i] = img.data[i + 1] = img.data[i + 2] = 255; img.data[i + 3] = 255 * u * u * s * v; } g.putImageData(img, 0, 0); });
  T.wood = canvas(512, 256, (g, w, h) => {
    g.fillStyle = '#c9a77c'; g.fillRect(0, 0, w, h);
    for (let i = 0; i < 90; i++) { const y = r() * h, a = r() * 5; g.strokeStyle = r() < 0.6 ? `rgba(92,54,26,${0.1 + r() * 0.25})` : `rgba(255,232,190,${r() * 0.3})`; g.lineWidth = 1 + r() * 3.5; g.beginPath(); for (let x = 0; x <= w; x += 32) g.lineTo(x, y + Math.sin(x / w * 6.283 + a) * 5); g.stroke(); }
    for (let i = 0; i < 3; i++) { const x = r() * w, y = r() * h; for (let k = 4; k > 0; k--) { g.strokeStyle = 'rgba(84,48,24,.45)'; g.lineWidth = 2; g.beginPath(); g.ellipse(x, y, k * 7, k * 4, 0, 0, 7); g.stroke(); } }
  }, { repeat: true });
  return T;
}

/** A canvas label that can be redrawn; used for buttons, signs, wrist and name tags. */
export function label(w, h, draw) {
  const c = document.createElement('canvas'); c.width = w; c.height = h; const g = c.getContext('2d'), t = new CanvasTexture(c); t.colorSpace = SRGBColorSpace; t.anisotropy = 4;
  t.redraw = (...a) => { g.clearRect(0, 0, w, h); g.textAlign = 'center'; g.textBaseline = 'middle'; draw(g, w, h, ...a); t.needsUpdate = true; };
  return t;
}
/** The two faces of the game: a plain one off road signs for reading, and stencilled letters off a crate for names and headings. */
export const FONT = (px) => `600 ${px * 1.13}px "Plain", "Arial Narrow", "Roboto Condensed", sans-serif`, STENCIL = (px) => `900 ${px * 1.12}px "Stencil", "Plain", Impact, sans-serif`;
export const loadFonts = (base) => Promise.all([['Plain', 'plain', '600'], ['Stencil', 'stencil', '900']].map(async ([name, file, weight]) => document.fonts.add(await new FontFace(name, `url(${base}${file}.woff2)`, { weight }).load())));
/** The worm money coin. */
export function drawCoin(g, x, y, r) { g.save(); g.translate(x, y); g.fillStyle = '#8a5a12'; g.beginPath(); g.arc(0, r * 0.08, r, 0, 7); g.fill(); g.fillStyle = '#ffc23a'; g.beginPath(); g.arc(0, 0, r * 0.92, 0, 7); g.fill(); g.strokeStyle = '#a3322a'; g.lineCap = 'round'; g.lineWidth = r * 0.34; g.beginPath(); g.moveTo(-r * 0.42, r * 0.34); g.bezierCurveTo(-r * 0.5, -r * 0.5, 0, -r * 0.4, 0, 0); g.bezierCurveTo(0, r * 0.4, r * 0.5, r * 0.4, r * 0.4, -r * 0.36); g.stroke(); g.restore(); }
/** A worm heart. The best things cost a few of these too. */
export function drawHeart(g, x, y, r) {
  g.save(); g.translate(x, y + r * 0.06); g.scale(r, r); const shape = () => { g.beginPath(); g.moveTo(0, 0.95); g.bezierCurveTo(-1.55, -0.1, -0.9, -1.3, 0, -0.42); g.bezierCurveTo(0.9, -1.3, 1.55, -0.1, 0, 0.95); g.fill(); };
  g.fillStyle = '#5a0a10'; shape(); g.translate(0, -0.1); g.scale(0.9, 0.9); g.fillStyle = '#e2283c'; shape(); g.fillStyle = 'rgba(255,196,196,.8)'; g.beginPath(); g.ellipse(-0.42, -0.42, 0.2, 0.12, -0.7, 0, 7); g.fill(); g.restore();
}
const crossed = (g) => { for (const [ink, w] of [['#2a0a08', 0.5], ['#ff4a38', 0.26]]) { g.strokeStyle = ink; g.lineWidth = w; g.beginPath(); g.moveTo(-0.78, -0.82); g.lineTo(0.78, 0.82); g.stroke(); } };
/** A loudspeaker: somebody is talking. off: you have muted them. */
export function drawSpeaker(g, x, y, r, off = false) {
  g.save(); g.translate(x, y); g.scale(r, r); g.lineCap = g.lineJoin = 'round'; g.fillStyle = g.strokeStyle = off ? '#c4a08e' : '#b9f08a'; g.beginPath(); g.moveTo(-0.95, -0.34); g.lineTo(-0.5, -0.34); g.lineTo(0, -0.8); g.lineTo(0, 0.8); g.lineTo(-0.5, 0.34); g.lineTo(-0.95, 0.34); g.closePath(); g.fill();
  if (off) crossed(g); else for (const k of [0.42, 0.82]) { g.lineWidth = 0.2; g.beginPath(); g.arc(0.06, 0, k, -0.85, 0.85); g.stroke(); } g.restore();
}
/** A microphone. off: nobody can hear you. */
export function drawMic(g, x, y, r, off = false) {
  g.save(); g.translate(x, y); g.scale(r, r); g.lineCap = 'round'; g.fillStyle = g.strokeStyle = off ? '#c4a08e' : '#b9f08a'; g.beginPath(); g.roundRect(-0.33, -0.98, 0.66, 1.16, 0.33); g.fill();
  g.lineWidth = 0.17; g.beginPath(); g.arc(0, -0.16, 0.6, 0.12, Math.PI - 0.12); g.moveTo(0, 0.46); g.lineTo(0, 0.86); g.moveTo(-0.36, 0.88); g.lineTo(0.36, 0.88); g.stroke(); if (off) crossed(g); g.restore();
}
const ICONS = { c: drawCoin, h: drawHeart, s: drawSpeaker, x: (g, x, y, r) => drawSpeaker(g, x, y, r, true), m: drawMic, n: (g, x, y, r) => drawMic(g, x, y, r, true) };
/** One line of words with small pictures in it: {c} a coin, {h} a heart, {s} a loudspeaker, {x} one that is muted, {m} a microphone, {n} one that is off. Shrinks to fit into `most`. */
export function rich(g, s, x, y, px, { ink = '#fff0dc', most = 1e9, align = 'center', edge = 0.16, font = FONT } = {}) {
  const bits = String(s).split(/(\{[chsxmn]\})/).filter(Boolean), icon = (b) => b.length === 3 && b[0] === '{' && ICONS[b[1]], wide = (k) => { g.font = font(k); return bits.reduce((n, b) => n + (icon(b) ? k * 1.02 : g.measureText(b).width), 0); }; let w = wide(px); if (w > most) { px *= most / w; w = wide(px); }
  g.save(); g.textAlign = 'left'; g.lineJoin = 'round'; let at = align === 'left' ? x : align === 'right' ? x - w : x - w / 2;
  for (const b of bits) { if (icon(b)) { icon(b)(g, at + px * 0.48, y - px * 0.04, px * 0.43); at += px * 1.02; continue; } if (edge) { g.lineWidth = px * edge; g.strokeStyle = 'rgba(26,8,6,.9)'; g.strokeText(b, at, y); } g.fillStyle = ink; g.fillText(b, at, y); at += g.measureText(b).width; }
  g.restore(); return w;
}
/** 12345 as people write it. */
export const money = (n) => Math.round(n).toLocaleString('en-US');
