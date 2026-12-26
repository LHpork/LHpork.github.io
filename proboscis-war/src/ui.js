// Boards you can point at or poke with a finger: worn steel plates whose buttons stand out and give way. A page is a function that says
// what is on the board, in metres from its middle; the whole board is one picture and one mesh, so a page with thirty buttons costs two draw calls.
import * as THREE from 'three';
import { FONT, STENCIL, rich } from './textures.js';
import { scene, gearIn } from './gallery.js';
import { clamp, mulberry } from './rng.js';

export const INK = '#efe8d2', DIM = '#a9a68e', HOT = '#ffa12e', PLATE = '#20241b', GREEN = '#56682c', RED = '#8c2c21', STEEL = '#353a2f', KHAKI = '#4b4736', DEEP = '#191c15', FIRE = '#c9481a';
const V = () => new THREE.Vector3(), a = V(), b = V(), m = new THREE.Matrix4(), MOST = 72, SIDE = 52, c1 = new THREE.Color(), c2 = new THREE.Color(), DEEPNESS = 0.016, BEVEL = 0.0035;
/** The order in which a board that hangs in the middle of the world is drawn: after all of it, so that no branch hides a button. */
export const FRONT = 50;
const hole = new THREE.ShaderMaterial({ transparent: true, colorWrite: false, depthFunc: THREE.AlwaysDepth, side: THREE.DoubleSide, vertexShader: 'void main(){ gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.); gl_Position.z=gl_Position.w*.99999; }', fragmentShader: 'void main(){ gl_FragColor=vec4(0.); }' });

export class Board {
  /** w, h in metres. px: dots to a metre. bare: only what is written, without a plate behind it. */
  constructor(w, h, { px = 1000, bare = false, title = '' } = {}) {
    Object.assign(this, { w, h, px, bare, title, page: null, list: [], shown: false, dirty: false, over: [null, null] }); this.group = new THREE.Group(); this.group.visible = false; const c = this.canvas = document.createElement('canvas'); c.width = Math.round(w * px); c.height = (this.rows = Math.round(h * px)) + 8; this.g = c.getContext('2d'); this.tex = new THREE.CanvasTexture(c); this.tex.colorSpace = THREE.SRGBColorSpace; this.tex.anisotropy = 4;
    this.hole = new THREE.Mesh(new THREE.PlaneGeometry(w, h), hole); this.hole.visible = false; this.hole.position.z = -0.03;
    this.plate = new THREE.Mesh(bare ? new THREE.PlaneGeometry(w, h) : slab(w, h, c), new THREE.MeshBasicMaterial({ map: this.tex, vertexColors: !bare, transparent: bare, fog: false, toneMapped: false })); const g = this.geo = new THREE.BufferGeometry(), I = []; for (const k of ['position', 'color']) g.setAttribute(k, new THREE.BufferAttribute(new Float32Array(MOST * SIDE * 3), 3)); g.setAttribute('uv', new THREE.BufferAttribute(new Float32Array(MOST * SIDE * 2), 2)); for (let i = 0; i < MOST * SIDE / 4; i++) I.push(i * 4, i * 4 + 1, i * 4 + 2, i * 4, i * 4 + 2, i * 4 + 3); g.setIndex(I);
    this.keys = new THREE.Mesh(g, new THREE.MeshBasicMaterial({ map: this.tex, vertexColors: true, fog: false, toneMapped: false })); this.keys.frustumCulled = false; this.group.add(this.hole, this.plate, this.keys);
  }
  /** Shows a page: draw(u) is called whenever something on it may have changed. */
  show(draw) { this.page = draw; this.group.visible = this.shown = !!draw; this.dirty = !!draw; }
  refresh() { this.dirty = true; }
  /** In front of the world, whatever stands there. */
  set front(on) { this.hole.visible = on; this.hole.renderOrder = FRONT; this.plate.renderOrder = this.keys.renderOrder = on ? FRONT + 1 : 0; this.keys.renderOrder += on ? 1 : 0; for (const m of [this.plate.material, this.keys.material]) { const t = on || m === this.plate.material && this.bare; if (m.transparent !== t) { m.transparent = t; m.needsUpdate = true; } } }          // among the see-through things, so that it can come after every sign in the air
  dispose() { this.group.removeFromParent(); this.tex.dispose(); this.plate.geometry.dispose(); this.plate.material.dispose(); this.geo.dispose(); this.keys.material.dispose(); }

  // ---- what a page can put on it -------------------------------------------------------------------------------------
  X(x) { return (x / this.w + 0.5) * this.canvas.width; }
  Y(y) { return (0.5 - y / this.h) * this.rows; }
  /** o: { ink, align, most, edge, bold: in stencilled capitals }. */
  text(s, x, y, size, o = {}) { return rich(this.g, o.bold ? String(s).toUpperCase() : s, this.X(x), this.Y(y), size * this.px, { ink: INK, edge: 0, ...(o.bold && { font: STENCIL }), ...o, most: (o.most ?? this.w * 0.94) * this.px }) / this.px; }
  /** Several lines, broken where they reach the width. Says how far down it came. */
  para(s, x, y, w, size, o = {}) { const g = this.g; g.font = FONT(size * this.px); let line = ''; const put = () => { this.text(line, x, y, size, { align: 'left', ...o, most: w }); y -= size * (o.lead ?? 1.28); }; for (const word of String(s).split(' ')) { const next = line ? line + ' ' + word : word; if (line && g.measureText(next).width > w * this.px) { put(); line = word; } else line = next; } if (line) put(); return y; }
  /** A darker field with something in it. */
  field(x, y, w, h, color = 'rgba(0,0,0,.3)') { const g = this.g; g.fillStyle = color; g.beginPath(); g.roundRect(this.X(x - w / 2), this.Y(y + h / 2), w * this.px, h * this.px, 0.005 * this.px); g.fill(); }
  /** A picture that is nothing to press: { x, y, near } as in gallery.js. Darker at the foot, where words may stand. */
  picture(name, x, y, w, h, o) { const g = this.g, X = this.X(x - w / 2), Y = this.Y(y + h / 2), W = w * this.px, H = h * this.px; scene(g, name, X, Y, W, H, o); const f = g.createLinearGradient(0, Y, 0, Y + H); f.addColorStop(0, 'rgba(12,10,6,.1)'); f.addColorStop(1, 'rgba(12,10,6,.88)'); g.fillStyle = f; g.fillRect(X, Y, W, H); g.strokeStyle = 'rgba(0,0,0,.6)'; g.lineWidth = 2; g.strokeRect(X, Y, W, H); }
  line(x, y, w, color = 'rgba(239,232,210,.16)') { const g = this.g; g.fillStyle = color; g.fillRect(this.X(x - w / 2), this.Y(y), w * this.px, Math.max(1, 0.002 * this.px)); }
  bar(x, y, w, h, part, color, back = 'rgba(0,0,0,.4)') { this.field(x, y, w, h, back); if (part > 0.004) { const k = w * clamp(part, 0, 1); this.field(x - w / 2 + k / 2, y, k, h * 0.98, color); } }
  /** o: { x, y, w, h, on, text, note, value: said on the right, tall, noteTall: height of the letters in metres (or size, noteSize: in parts of the button), bold: stencilled, align, color, ink, mark: chosen, off, lock: the rank it takes,
   *  toggle: true or false for a switch, scene: { name, x, y, near } a picture all over it, gear: { name, x, y, w, h } a gun or vehicle in a part of it, paint(g, x, y, w, h), low, pulse } */
  button(o) { const id = o.id ?? `${o.text}|${Math.round(o.x * 100)}|${Math.round(o.y * 100)}`, old = this.was?.find((q) => q.id === id); this.list.push({ w: 0.3, h: 0.08, color: STEEL, ink: INK, size: 0.46, hover: 0, press: 0, ...o, off: o.off || !!o.lock, id, ...(old && { hover: old.hover, press: old.press, over: old.over }) }); }
  /** A bar to drag. on(value 0 to 1). */
  slider(o) { this.button({ color: STEEL, ...o, slide: true, id: 'slide' + o.text }); }

  #paint() {
    const g = this.g, W = this.canvas.width, H = this.rows; this.dirty = false; g.setTransform(1, 0, 0, 1, 0, 0); g.textBaseline = 'middle'; if (this.bare) g.clearRect(0, 0, W, H + 8); else g.drawImage(this.back ??= plate(W, H, this.px), 0, 0);
    this.was = this.list; this.list = []; this.page?.(this); for (const q of this.list) this.#key(q); g.fillStyle = '#fff'; if (!this.bare) g.fillRect(0, H, W, 8); /* a strip of white under the picture, for all that has only a colour */ this.tex.needsUpdate = true; this.moved = true;
  }
  #key(q) {
    const g = this.g, P = this.px, x = Math.round(this.X(q.x - q.w / 2)), y = Math.round(this.Y(q.y + q.h / 2)), w = Math.round(q.w * P), h = Math.round(q.h * P), base = q.off ? '#22261d' : q.color, hair = Math.max(1, Math.round(P * 0.0016)); g.save(); g.beginPath(); g.rect(x, y, w, h); g.clip();
    if (q.scene) { scene(g, q.scene.name, x, y, w, h, q.scene); const f = g.createLinearGradient(0, y + h * 0.3, 0, y + h); f.addColorStop(0, 'rgba(12,10,6,0)'); f.addColorStop(0.62, 'rgba(12,10,6,.62)'); f.addColorStop(1, 'rgba(12,10,6,.9)'); g.fillStyle = f; g.fillRect(x, y, w, h); }
    else { const f = g.createLinearGradient(0, y, 0, y + h); f.addColorStop(0, c1.set(base).lerp(c2.set('#fff4d8'), 0.09).getStyle()); f.addColorStop(1, c1.set(base).lerp(c2.set('#000000'), 0.3).getStyle()); g.fillStyle = f; g.fillRect(x, y, w, h); g.globalAlpha = 0.75; g.drawImage(wear(), (x * 7) % 90, (y * 5) % 90, Math.min(420, w), Math.min(420, h), x, y, w, h); g.globalAlpha = 1; }
    const pad = Math.min(h * 0.24, 0.026 * P), left = q.align === 'left' || !!q.scene || q.slide || q.toggle !== undefined || q.value !== undefined, text = q.text && q.bold ? q.text.toUpperCase() : q.text, font = q.bold ? STENCIL : FONT, grey = '#77796a', most = w - pad * 2;
    if (q.gear) { const G = q.gear; if (q.off) g.globalAlpha = 0.35; gearIn(g, G.name, x + w * (G.x ?? 0), y + h * (G.y ?? 0), w * (G.w ?? 1), h * (G.h ?? 1)); g.globalAlpha = 1; }
    q.paint?.(g, x, y, w, h, q);
    if (q.slide) { const k = clamp(typeof q.value === 'function' ? q.value() : q.value, 0, 1), t = Math.max(3, h * 0.1); g.fillStyle = 'rgba(0,0,0,.5)'; g.fillRect(x + pad, y + h * 0.77 - t / 2, w - pad * 2, t); g.fillStyle = HOT; g.fillRect(x + pad, y + h * 0.77 - t / 2, (w - pad * 2) * k, t); g.fillStyle = INK; g.fillRect(x + pad + (w - pad * 2) * k - h * 0.07, y + h * 0.62, h * 0.14, h * 0.3); }
    if (q.mark) { g.fillStyle = 'rgba(255,161,46,.15)'; g.fillRect(x, y, w, h); } g.fillStyle = 'rgba(255,246,220,.2)'; g.fillRect(x, y, w, hair); g.fillRect(x, y, hair, h); g.fillStyle = 'rgba(0,0,0,.45)'; g.fillRect(x, y + h - hair, w, hair); g.fillRect(x + w - hair, y, hair, h);
    const s = q.tall ? q.tall * P : q.size * h, ns = q.noteTall ? q.noteTall * P : h * (q.noteSize ?? 0.25), note = q.lock ? null : q.note, tx = left ? x + pad : x + w / 2, side = left ? 'left' : 'center', ink = q.off ? grey : q.ink; if (q.scene || q.gear || q.shade) { g.shadowColor = 'rgba(0,0,0,.85)'; g.shadowBlur = s * 0.22; }
    let value = 0; if (q.value !== undefined && !q.slide || q.said) value = rich(g, q.said ?? q.value, x + w - pad, y + h * (q.slide ? 0.36 : 0.53), s, { ink: q.off ? grey : HOT, edge: 0, most: most * 0.55, align: 'right' }); if (q.toggle !== undefined) { const tw = h * 0.72, th = h * 0.36, X = x + w - pad - tw, Y = y + h / 2 - th / 2; value = tw; g.fillStyle = q.toggle ? HOT : 'rgba(0,0,0,.5)'; g.beginPath(); g.roundRect(X, Y, tw, th, th / 2); g.fill(); g.fillStyle = q.toggle ? '#2a1c08' : '#8b8d7c'; g.beginPath(); g.arc(q.toggle ? X + tw - th / 2 : X + th / 2, Y + th / 2, th * 0.36, 0, 7); g.fill(); }
    const deep = q.scene || q.gear && q.low === undefined, foot = y + h - pad * 0.8, ny = deep ? foot - ns * 0.5 : y + h * 0.75, ty = q.slide ? y + h * 0.36 : q.low !== undefined ? y + h * q.low : deep ? (note ? foot - ns * 1.3 : foot) - s * 0.42 : y + h * (note ? 0.38 : 0.53); if (text) rich(g, text, tx, ty, s, { ink, edge: 0, font, align: side, most: most - (value ? value + pad * 0.6 : 0) });
    if (note) rich(g, note, tx, ny, ns, { ink: q.off ? grey : q.noteInk || (q.scene ? '#e4dcc0' : DIM), edge: 0, align: side, most }); g.shadowBlur = 0; g.shadowColor = 'transparent';
    if (q.lock) { const r = 0.0105 * P, X = x + w - pad - r, Y = y + pad + r * 0.7; g.fillStyle = 'rgba(14,16,11,.45)'; g.fillRect(x, y, w, h); g.strokeStyle = g.fillStyle = '#c0b994'; g.lineWidth = r * 0.34; g.beginPath(); g.arc(X, Y - r * 0.15, r * 0.52, Math.PI, 0); g.stroke(); g.beginPath(); g.roundRect(X - r * 0.85, Y - r * 0.1, r * 1.7, r * 1.35, r * 0.25); g.fill(); rich(g, q.lock, X - r * 1.5, Y + r * 0.35, 0.023 * P, { ink: '#c0b994', edge: 0, align: 'right', most: most * 0.8 }); }
    if (q.mark) { const t = Math.max(3, 0.0045 * P); g.strokeStyle = HOT; g.lineWidth = t; g.strokeRect(x + t / 2, y + t / 2, w - t, h - t); } g.restore();
  }
  #build() {
    const P = this.geo.attributes.position.array, C = this.geo.attributes.color.array, U = this.geo.attributes.uv.array, white = [2 / this.canvas.width, 2 / this.canvas.height]; let n = 0; const put = (x, y, z, r, g, bl, u, v) => { P.set([x, y, z], n * 3); C.set([r, g, bl], n * 3); U.set([u, v], n * 2); n++; };
    for (const q of this.list.slice(0, MOST)) {
      const k = 1 + q.hover * 0.025, w = q.w / 2 * k, h = q.h / 2 * k, z = DEEPNESS * (0.55 + q.hover * 0.5 - q.press * 0.5), i = BEVEL, x0 = q.x - w, x1 = q.x + w, y0 = q.y - h, y1 = q.y + h, u0 = (q.x - q.w / 2) / this.w + 0.5, u1 = (q.x + q.w / 2) / this.w + 0.5, v0 = (q.y - q.h / 2) / this.h + 0.5, v1 = (q.y + q.h / 2) / this.h + 0.5, l = q.off ? 0.9 : 1 + q.hover * (q.scene ? 0.2 : 0.35) + (q.pulse ? 0.05 + 0.05 * Math.sin(performance.now() / 420) : 0); c1.set(q.off ? '#2a2e24' : q.scene ? '#4a4636' : q.color);
      put(x0 + i, y0 + i, z, l, l, l, u0, v0); put(x1 - i, y0 + i, z, l, l, l, u1, v0); put(x1 - i, y1 - i, z, l, l, l, u1, v1); put(x0 + i, y1 - i, z, l, l, l, u0, v1); const wall = (s, p, r) => { const k2 = s * l; for (const [x, y, d] of [p, r].flat()) put(x, y, d, c1.r * k2, c1.g * k2, c1.b * k2, ...white); }, t = z - i, f = 0;
      wall(1.7, [[x0, y1, t], [x1, y1, t]], [[x1 - i, y1 - i, z], [x0 + i, y1 - i, z]]); wall(0.55, [[x0 + i, y0 + i, z], [x1 - i, y0 + i, z]], [[x1, y0, t], [x0, y0, t]]); wall(1.15, [[x0, y0, t], [x0 + i, y0 + i, z]], [[x0 + i, y1 - i, z], [x0, y1, t]]); wall(0.8, [[x1 - i, y0 + i, z], [x1, y0, t]], [[x1, y1, t], [x1 - i, y1 - i, z]]);
      wall(1, [[x0, y1, f], [x1, y1, f]], [[x1, y1, t], [x0, y1, t]]); wall(0.3, [[x0, y0, t], [x1, y0, t]], [[x1, y0, f], [x0, y0, f]]); wall(0.6, [[x0, y0, f], [x0, y0, t]], [[x0, y1, t], [x0, y1, f]]); wall(0.5, [[x1, y0, t], [x1, y0, f]], [[x1, y1, f], [x1, y1, t]]);
      if (q.hover > 0.03) { const e = 0.0055 * q.hover, d = z + 0.0008; c1.set(HOT); const lit = (X0, Y0, X1, Y1) => { for (const [x, y] of [[X0, Y0], [X1, Y0], [X1, Y1], [X0, Y1]]) put(x, y, d, c1.r, c1.g, c1.b, ...white); }; lit(x0 - e, y1 - i, x1 + e, y1 + e); lit(x0 - e, y0 - e, x1 + e, y0 + i); lit(x0 - e, y0, x0 + i, y1); lit(x1 - i, y0, x1 + e, y1); }          // a frame of light round what you point at
    } this.geo.setDrawRange(0, n / 4 * 6); for (const k of ['position', 'color', 'uv']) this.geo.attributes[k].needsUpdate = true; this.moved = false;
  }
  /** Where a ray meets the board: distance, or null. The place is left in `at`. */
  meet(origin, dir) { m.copy(this.group.matrixWorld).invert(); a.copy(origin).applyMatrix4(m); b.copy(dir).transformDirection(m); if (b.z > -1e-3 || a.z < 0) return null; const t = (a.z - DEEPNESS * 0.5) / -b.z; if (t < 0) return null; this.at = [a.x + b.x * t, a.y + b.y * t]; return Math.abs(this.at[0]) < this.w / 2 + 0.02 && Math.abs(this.at[1]) < this.h / 2 + 0.02 ? t * this.group.getWorldScale(b).x : null; }
  find([x, y], more = 0.003) { return this.list.find((q) => Math.abs(x - q.x) < q.w / 2 + more && Math.abs(y - q.y) < q.h / 2 + more) || null; }
  /** Once a frame. pointers: [{ i, over: key or null, at, down, fresh, poked }], worked out by Hands. */
  update(dt, hits, audio) {
    if (!this.shown) return; if (this.dirty) this.#paint(); for (const q of this.list) {
      let over = false; for (const h of hits) if (h?.key && h.key.id === q.id) { /* by name: the board may have been drawn anew since */ over = true; if (q.slide && h.down && !q.off) { const pad = Math.min(q.h * 0.24, 0.026), k = clamp((h.at[0] - q.x + q.w / 2 - pad) / (q.w - pad * 2), 0, 1); if (Math.abs(k - (typeof q.value === 'function' ? q.value() : q.value)) > 0.008) { q.on(k); this.dirty = true; } } else if (h.click) { if (q.off) audio?.deny(); else if (!q.slide) { q.press = 1; audio?.click(); h.haptic?.(0.6, 30); q.on?.(); this.dirty = true; } } }
      if (over && !q.over && !q.off) audio?.hover(); q.over = over; const hv = q.hover + ((over && !q.off ? 1 : 0) - q.hover) * Math.min(1, dt * 16), pr = Math.max(0, q.press - dt * 5); if (Math.abs(hv - q.hover) > 0.002 || pr !== q.press || q.pulse) this.moved = true; q.hover = hv; q.press = pr;
    } if (this.moved) this.#build();
  }
}
/** Years of rain and boots: specks and scratches, once for everything. */
let worn = null; function wear() {
  if (worn) return worn; const c = worn = document.createElement('canvas'), r = mulberry(11), g = c.getContext('2d'); c.width = c.height = 512; for (let i = 0; i < 5200; i++) { g.fillStyle = r() < 0.5 ? `rgba(255,244,214,${0.02 + r() * 0.05})` : `rgba(0,0,0,${0.04 + r() * 0.1})`; const s = 0.6 + r() ** 5 * 6; g.fillRect(r() * 512, r() * 512, s * (1 + r()), s); }
  for (let i = 0; i < 70; i++) { g.strokeStyle = r() < 0.6 ? `rgba(255,244,214,${0.03 + r() * 0.07})` : `rgba(0,0,0,${0.08 + r() * 0.1})`; g.lineWidth = 0.6 + r(); const x = r() * 512, y = r() * 512, a = -0.5 + r() * 0.5, l = 14 + r() * 120; g.beginPath(); g.moveTo(x, y); g.lineTo(x + Math.cos(a) * l, y + Math.sin(a) * l); g.stroke(); } return c;
}
/** An empty board: dark steel, bare metal where the paint has gone at the edges, a thin line and four bolts. */
function plate(W, H, px) {
  const c = document.createElement('canvas'), g = c.getContext('2d'), r = mulberry(W + H), e = 0.013 * px; c.width = W; c.height = H; const f = g.createLinearGradient(0, 0, W * 0.25, H); f.addColorStop(0, '#2b3025'); f.addColorStop(0.45, PLATE); f.addColorStop(1, '#14170f'); g.fillStyle = f; g.fillRect(0, 0, W, H); for (let x = 0; x < W; x += 512) for (let y = 0; y < H; y += 512) g.drawImage(wear(), x, y);
  for (let i = 0; i < (W + H) / 5; i++) { const along = r(), side = Math.floor(r() * 4), l = 2 + r() ** 3 * 0.03 * px, d = 1 + r() ** 4 * 0.007 * px; g.fillStyle = r() < 0.7 ? `rgba(158,150,120,${0.2 + r() * 0.35})` : 'rgba(110,62,30,.5)'; if (side < 2) g.fillRect(along * W, side ? H - d : 0, l, d); else g.fillRect(side === 2 ? 0 : W - d, along * H, d, l); }
  g.strokeStyle = 'rgba(0,0,0,.5)'; g.lineWidth = 3; g.strokeRect(e, e, W - e * 2, H - e * 2); g.strokeStyle = 'rgba(239,232,210,.13)'; g.lineWidth = 1.5; g.strokeRect(e + 2.5, e + 2.5, W - e * 2 - 5, H - e * 2 - 5);
  for (const x of [e, W - e]) for (const y of [e, H - e]) { const q = g.createRadialGradient(x - e * 0.2, y - e * 0.25, 0, x, y, e * 0.62); q.addColorStop(0, '#8d8c78'); q.addColorStop(0.7, '#4c4d3f'); q.addColorStop(1, '#0d0f0a'); g.fillStyle = '#0b0d08'; g.beginPath(); g.arc(x, y, e * 0.75, 0, 7); g.fill(); g.fillStyle = q; g.beginPath(); g.arc(x, y, e * 0.58, 0, 7); g.fill(); } return c;
}
/** The plate itself: a slab with the picture on its face. */
function slab(w, h, c) { const g = new THREE.BoxGeometry(w, h, 0.025); g.translate(0, 0, -0.0125); const uv = g.attributes.uv, n = g.attributes.normal, col = new Float32Array(uv.count * 3); for (let i = 0; i < uv.count; i++) { const front = n.getZ(i) > 0.5, k = front ? 1 : n.getY(i) > 0.5 ? 0.16 : 0.07; if (!front) uv.setXY(i, 2 / c.width, 2 / c.height); else if (uv.getY(i) < 0.5) uv.setY(i, 8 / c.height); col.set([k, front ? 1 : k * 1.05, front ? 1 : k * 0.7], i * 3); } g.setAttribute('color', new THREE.BufferAttribute(col, 3)); return g; }

/** The two beams, or the mouse, and which key of which board they rest on. */
export class Hands {
  constructor(scene) { this.beams = [0, 1].map(() => { const g = new THREE.BufferGeometry().setFromPoints([new THREE.Vector3(), new THREE.Vector3(0, 0, -1)]), l = new THREE.Line(g, new THREE.LineBasicMaterial({ color: '#ffd98a', transparent: true, opacity: 0.6, fog: false, depthTest: false })), dot = new THREE.Mesh(new THREE.SphereGeometry(0.007, 8, 6), new THREE.MeshBasicMaterial({ color: '#fff3c0', toneMapped: false, fog: false, depthTest: false })); l.visible = dot.visible = false; l.frustumCulled = dot.frustumCulled = false; l.renderOrder = dot.renderOrder = FRONT + 6; scene.add(l, dot); return { l, dot, down: true, poke: new Map(), key: null }; }); }
  hide() { for (const q of this.beams) { q.l.visible = q.dot.visible = false; q.down = true; q.poke.clear(); } }
  /** pointers: per hand null or { origin, dir, tip, down, drag, haptic, beam }. Says whether a board was under one of them. */
  update(dt, boards, pointers, audio) {
    const hits = new Map(boards.map((o) => [o, []])); let any = false; this.beams.forEach((B, i) => {
      const p = pointers[i]; B.l.visible = B.dot.visible = false; if (!p) { B.down = true; return; } let best = null, near = 6; for (const o of boards) { if (!o.shown) continue; const t = o.meet(p.origin, p.dir); if (t !== null && t < near) { near = t; best = o; best.last = o.at; } }
      const click = p.down && !B.down; B.down = p.down; let poked = false; if (p.tip) for (const o of boards) { if (!o.shown) continue; a.copy(p.tip); o.group.worldToLocal(a); const in_ = Math.abs(a.x) < o.w / 2 + 0.03 && Math.abs(a.y) < o.h / 2 + 0.03, was = B.poke.get(o) ?? -1; B.poke.set(o, a.z); if (!in_ || a.z > 0.09 || a.z < -0.08) continue; const key = o.find([a.x, a.y]); poked = true; any = true; hits.get(o).push({ key, at: [a.x, a.y], down: a.z < DEEPNESS, click: key && was > DEEPNESS * 0.8 && a.z <= DEEPNESS * 0.8, haptic: p.haptic }); }
      if (!best || poked) return; any = true; const key = best.find(best.last); if (key && key.id !== B.key?.id && !key.off) p.haptic?.(0.12, 8); B.key = key; hits.get(best).push({ key, at: best.last, down: p.drag ?? p.down, click, haptic: p.haptic }); if (p.beam) { B.l.visible = B.dot.visible = true; B.l.position.copy(p.origin); B.l.quaternion.setFromUnitVectors(FORE, p.dir); B.l.scale.z = near; B.dot.position.copy(p.origin).addScaledVector(p.dir, near); }
    }); for (const o of boards) o.update(dt, hits.get(o), audio); return any;
  }
}
const FORE = new THREE.Vector3(0, 0, -1);
/** Words on a line, centred: for what has no board. */
export function words(g, s, x, y, px, ink = INK, align = 'center', edge = 0.16) { g.font = FONT(px); g.textAlign = align; g.textBaseline = 'middle'; g.lineJoin = 'round'; if (edge) { g.lineWidth = px * edge; g.strokeStyle = 'rgba(16,14,8,.9)'; g.strokeText(s, x, y); } g.fillStyle = ink; g.fillText(s, x, y); }
