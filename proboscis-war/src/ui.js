// Boards you can point at or poke with a finger: painted steel plates whose buttons stand out and give way. A page is a function that says
// what is on the board, in metres from its middle; the whole board is one picture and one mesh, so a page with thirty buttons costs two draw calls.
import * as THREE from 'three';
import { FONT, rich } from './textures.js';
import { clamp } from './rng.js';

export const INK = '#f6ecd0', DIM = '#b9b594', HOT = '#ffb03a', PLATE = '#39402a', GREEN = '#5d7a34', RED = '#c23a2c', STEEL = '#4b5560', KHAKI = '#8a7b4e', DEEP = '#20241a';
const V = () => new THREE.Vector3(), a = V(), b = V(), m = new THREE.Matrix4(), MOST = 72, SIDE = 36, c1 = new THREE.Color(), c2 = new THREE.Color(), DEEPNESS = 0.02, BEVEL = 0.005;
/** The order in which a board that hangs in the middle of the world is drawn: after all of it, so that no branch hides a button. */
export const FRONT = 50;
const hole = new THREE.ShaderMaterial({ transparent: true, colorWrite: false, depthFunc: THREE.AlwaysDepth, side: THREE.DoubleSide, vertexShader: 'void main(){ gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.); gl_Position.z=gl_Position.w*.99999; }', fragmentShader: 'void main(){ gl_FragColor=vec4(0.); }' });

export class Board {
  /** w, h in metres. px: dots to a metre. bare: only what is written, without a plate behind it. */
  constructor(w, h, { px = 1000, bare = false, title = '' } = {}) {
    Object.assign(this, { w, h, px, bare, title, page: null, list: [], shown: false, dirty: false, over: [null, null] }); this.group = new THREE.Group(); this.group.visible = false; const c = this.canvas = document.createElement('canvas'); c.width = Math.round(w * px); c.height = Math.round(h * px); this.g = c.getContext('2d'); this.tex = new THREE.CanvasTexture(c); this.tex.colorSpace = THREE.SRGBColorSpace; this.tex.anisotropy = 4;
    this.hole = new THREE.Mesh(new THREE.PlaneGeometry(w, h), hole); this.hole.visible = false; this.hole.position.z = -0.03;
    this.plate = new THREE.Mesh(bare ? new THREE.PlaneGeometry(w, h) : slab(w, h, c), new THREE.MeshBasicMaterial({ map: this.tex, vertexColors: !bare, transparent: bare, fog: false, toneMapped: false })); const g = this.geo = new THREE.BufferGeometry(), I = []; for (const k of ['position', 'color']) g.setAttribute(k, new THREE.BufferAttribute(new Float32Array(MOST * SIDE * 3), 3)); g.setAttribute('uv', new THREE.BufferAttribute(new Float32Array(MOST * SIDE * 2), 2)); for (let i = 0; i < MOST * SIDE / 4; i++) I.push(i * 4, i * 4 + 1, i * 4 + 2, i * 4, i * 4 + 2, i * 4 + 3); g.setIndex(I);
    this.keys = new THREE.Mesh(g, new THREE.MeshBasicMaterial({ map: this.tex, vertexColors: true, fog: false, toneMapped: false })); this.keys.frustumCulled = false; this.group.add(this.hole, this.plate, this.keys);
  }
  /** Shows a page: draw(u) is called whenever something on it may have changed. */
  show(draw) { this.page = draw; this.group.visible = this.shown = !!draw; this.dirty = !!draw; if (draw) for (const q of this.list) q.fresh = 0.25; }
  refresh() { this.dirty = true; }
  /** In front of the world, whatever stands there. */
  set front(on) { this.hole.visible = on; this.hole.renderOrder = FRONT; this.plate.renderOrder = this.keys.renderOrder = on ? FRONT + 1 : 0; this.keys.renderOrder += on ? 1 : 0; for (const m of [this.plate.material, this.keys.material]) { const t = on || m === this.plate.material && this.bare; if (m.transparent !== t) { m.transparent = t; m.needsUpdate = true; } } }          // among the see-through things, so that it can come after every sign in the air
  dispose() { this.group.removeFromParent(); this.tex.dispose(); this.plate.geometry.dispose(); this.plate.material.dispose(); this.geo.dispose(); this.keys.material.dispose(); }

  // ---- what a page can put on it -------------------------------------------------------------------------------------
  X(x) { return (x / this.w + 0.5) * this.canvas.width; }
  Y(y) { return (0.5 - y / this.h) * this.canvas.height; }
  text(s, x, y, size, o = {}) { return rich(this.g, s, this.X(x), this.Y(y), size * this.px, { ink: INK, edge: 0, ...o, most: (o.most ?? this.w * 0.94) * this.px }) / this.px; }
  /** A darker field with something in it. */
  field(x, y, w, h, color = 'rgba(0,0,0,.28)') { const g = this.g; g.fillStyle = color; g.beginPath(); g.roundRect(this.X(x - w / 2), this.Y(y + h / 2), w * this.px, h * this.px, 0.012 * this.px); g.fill(); }
  bar(x, y, w, h, part, color, back = 'rgba(0,0,0,.4)') { this.field(x, y, w, h, back); if (part > 0.004) { const k = w * clamp(part, 0, 1); this.field(x - w / 2 + k / 2, y, k, h * 0.98, color); } }
  /** o: { x, y, w, h, text, note, color, ink, size, on, off, mark, paint(g, x, y, w, h), align } */
  button(o) { const id = o.id ?? `${o.text}|${Math.round(o.x * 100)}|${Math.round(o.y * 100)}`, old = this.was?.find((q) => q.id === id); this.list.push({ w: 0.3, h: 0.08, color: GREEN, ink: INK, size: 0.46, hover: 0, press: 0, ...o, id, ...(old && { hover: old.hover, press: old.press, armed: old.armed }), armed: old?.armed || [false, false] }); }
  /** A bar to drag. on(value 0 to 1). */
  slider(o) { this.button({ color: STEEL, ...o, slide: true, id: 'slide' + o.text }); }

  #paint() {
    const g = this.g, W = this.canvas.width, H = this.canvas.height; this.dirty = false; g.setTransform(1, 0, 0, 1, 0, 0); g.textBaseline = 'middle'; if (this.bare) g.clearRect(0, 0, W, H); else {
      g.fillStyle = PLATE; g.fillRect(0, 0, W, H); const q = g.createLinearGradient(0, 0, 0, H); q.addColorStop(0, 'rgba(255,255,220,.10)'); q.addColorStop(0.5, 'rgba(0,0,0,0)'); q.addColorStop(1, 'rgba(0,0,0,.28)'); g.fillStyle = q; g.fillRect(0, 0, W, H); const e = 0.012 * this.px; g.strokeStyle = 'rgba(0,0,0,.45)'; g.lineWidth = e; g.strokeRect(e * 1.6, e * 1.6, W - e * 3.2, H - e * 3.2); g.strokeStyle = 'rgba(230,220,170,.16)'; g.lineWidth = e * 0.3; g.strokeRect(e * 2.2, e * 2.2, W - e * 4.4, H - e * 4.4);
      for (const x of [e * 1.9, W - e * 1.9]) for (const y of [e * 1.9, H - e * 1.9]) { g.fillStyle = '#12140d'; g.beginPath(); g.arc(x, y, e * 0.95, 0, 7); g.fill(); g.fillStyle = '#7d8266'; g.beginPath(); g.arc(x, y - e * 0.1, e * 0.7, 0, 7); g.fill(); g.strokeStyle = '#2b2e20'; g.lineWidth = e * 0.24; g.beginPath(); g.moveTo(x - e * 0.4, y - e * 0.3); g.lineTo(x + e * 0.4, y + e * 0.2); g.stroke(); }
    }
    this.was = this.list; this.list = []; this.page?.(this); for (const q of this.list) this.#key(q); g.fillStyle = '#fff'; g.fillRect(0, H - 4, 4, 4); this.tex.needsUpdate = true; this.moved = true;
  }
  #key(q) {
    const g = this.g, x = this.X(q.x - q.w / 2), y = this.Y(q.y + q.h / 2), w = q.w * this.px, h = q.h * this.px, base = q.off ? '#3c3f36' : q.color, up = c1.set(base).lerp(c2.set('#ffffff'), 0.14).getStyle(), low = c1.set(base).lerp(c2.set('#000000'), 0.24).getStyle(), f = g.createLinearGradient(0, y, 0, y + h); f.addColorStop(0, up); f.addColorStop(1, low); g.fillStyle = f; g.fillRect(x, y, w, h); g.save(); g.beginPath(); g.rect(x, y, w, h); g.clip();
    if (q.slide) { g.fillStyle = 'rgba(0,0,0,.35)'; g.fillRect(x, y, w, h); const k = clamp(typeof q.value === 'function' ? q.value() : q.value, 0, 1); g.fillStyle = '#7d9c46'; g.fillRect(x, y, w * k, h); g.fillStyle = INK; g.fillRect(x + (w - h * 0.16) * k, y, h * 0.16, h); }
    q.paint?.(g, x, y, w, h, q); const ink = q.off ? '#8d8f80' : q.ink, note = q.note, left = q.align === 'left', tx = left ? x + h * 0.28 : x + w / 2, s = q.size * h; if (q.text) rich(g, q.text, tx, y + h * (note ? 0.37 : q.low ?? 0.52), note ? s * 0.9 : s, { ink, edge: 0.14, most: w - h * 0.4, align: left ? 'left' : 'center' }); if (note) rich(g, note, tx, y + h * 0.74, h * (q.noteSize ?? 0.25), { ink: q.off ? '#8d8f80' : q.noteInk || '#e9dfb2', edge: 0.12, most: w - h * 0.4, align: left ? 'left' : 'center' });
    if (q.mark) { g.strokeStyle = HOT; g.lineWidth = Math.max(3, h * 0.07); g.strokeRect(x + g.lineWidth * 0.5, y + g.lineWidth * 0.5, w - g.lineWidth, h - g.lineWidth); } g.restore();
  }
  #build() {
    const P = this.geo.attributes.position.array, C = this.geo.attributes.color.array, U = this.geo.attributes.uv.array, white = [2 / this.canvas.width, 2 / this.canvas.height]; let n = 0; const put = (x, y, z, r, g, bl, u, v) => { P.set([x, y, z], n * 3); C.set([r, g, bl], n * 3); U.set([u, v], n * 2); n++; };
    for (const q of this.list.slice(0, MOST)) {
      const k = 1 + q.hover * 0.025, w = q.w / 2 * k, h = q.h / 2 * k, z = DEEPNESS * (0.55 + q.hover * 0.5 - q.press * 0.5), i = BEVEL, x0 = q.x - w, x1 = q.x + w, y0 = q.y - h, y1 = q.y + h, u0 = (q.x - q.w / 2) / this.w + 0.5, u1 = (q.x + q.w / 2) / this.w + 0.5, v0 = (q.y - q.h / 2) / this.h + 0.5, v1 = (q.y + q.h / 2) / this.h + 0.5, l = q.off ? 0.75 : 1 + q.hover * 0.28 + (q.pulse ? 0.1 + 0.1 * Math.sin(performance.now() / 260) : 0); c1.set(q.off ? '#3c3f36' : q.color);
      put(x0 + i, y0 + i, z, l, l, l, u0, v0); put(x1 - i, y0 + i, z, l, l, l, u1, v0); put(x1 - i, y1 - i, z, l, l, l, u1, v1); put(x0 + i, y1 - i, z, l, l, l, u0, v1); const wall = (s, p, r) => { const k2 = s * l; for (const [x, y, d] of [p, r].flat()) put(x, y, d, c1.r * k2, c1.g * k2, c1.b * k2, ...white); }, t = z - i, f = 0;
      wall(1.7, [[x0, y1, t], [x1, y1, t]], [[x1 - i, y1 - i, z], [x0 + i, y1 - i, z]]); wall(0.55, [[x0 + i, y0 + i, z], [x1 - i, y0 + i, z]], [[x1, y0, t], [x0, y0, t]]); wall(1.15, [[x0, y0, t], [x0 + i, y0 + i, z]], [[x0 + i, y1 - i, z], [x0, y1, t]]); wall(0.8, [[x1 - i, y0 + i, z], [x1, y0, t]], [[x1, y1, t], [x1 - i, y1 - i, z]]);
      wall(1, [[x0, y1, f], [x1, y1, f]], [[x1, y1, t], [x0, y1, t]]); wall(0.3, [[x0, y0, t], [x1, y0, t]], [[x1, y0, f], [x0, y0, f]]); wall(0.6, [[x0, y0, f], [x0, y0, t]], [[x0, y1, t], [x0, y1, f]]); wall(0.5, [[x1, y0, t], [x1, y0, f]], [[x1, y1, f], [x1, y1, t]]);
    } this.geo.setDrawRange(0, n / 4 * 6); for (const k of ['position', 'color', 'uv']) this.geo.attributes[k].needsUpdate = true; this.moved = false;
  }
  /** Where a ray meets the board: distance, or null. The place is left in `at`. */
  meet(origin, dir) { m.copy(this.group.matrixWorld).invert(); a.copy(origin).applyMatrix4(m); b.copy(dir).transformDirection(m); if (b.z > -1e-3 || a.z < 0) return null; const t = (a.z - DEEPNESS * 0.5) / -b.z; if (t < 0) return null; this.at = [a.x + b.x * t, a.y + b.y * t]; return Math.abs(this.at[0]) < this.w / 2 + 0.02 && Math.abs(this.at[1]) < this.h / 2 + 0.02 ? t * this.group.getWorldScale(b).x : null; }
  find([x, y], more = 0.003) { return this.list.find((q) => Math.abs(x - q.x) < q.w / 2 + more && Math.abs(y - q.y) < q.h / 2 + more) || null; }
  /** Once a frame. pointers: [{ i, over: key or null, at, down, fresh, poked }], worked out by Hands. */
  update(dt, hits, audio) {
    if (!this.shown) return; if (this.dirty) this.#paint(); for (const q of this.list) {
      let over = false; for (const h of hits) if (h && h.key === q) { over = true; if (q.slide && h.down && !q.off) { const k = clamp((h.at[0] - q.x) / q.w + 0.5, 0, 1); if (Math.abs(k - (typeof q.value === 'function' ? q.value() : q.value)) > 0.008) { q.on(k); this.dirty = true; } } else if (h.click) { if (q.off) audio?.deny(); else if (!q.slide) { q.press = 1; audio?.click(); h.haptic?.(0.6, 30); q.on?.(); this.dirty = true; } } }
      if (over && !q.over && !q.off) audio?.hover(); q.over = over; const hv = q.hover + ((over && !q.off ? 1 : 0) - q.hover) * Math.min(1, dt * 16), pr = Math.max(0, q.press - dt * 5); if (Math.abs(hv - q.hover) > 0.002 || pr !== q.press || q.pulse) this.moved = true; q.hover = hv; q.press = pr;
    } if (this.moved) this.#build();
  }
}
/** The plate itself: a slab with the picture on its face. */
function slab(w, h, c) { const g = new THREE.BoxGeometry(w, h, 0.025); g.translate(0, 0, -0.0125); const uv = g.attributes.uv, n = g.attributes.normal, col = new Float32Array(uv.count * 3); for (let i = 0; i < uv.count; i++) { const front = n.getZ(i) > 0.5, k = front ? 1 : n.getY(i) > 0.5 ? 0.16 : 0.07; if (!front) uv.setXY(i, 2 / c.width, 2 / c.height); col.set([k, front ? 1 : k * 1.05, front ? 1 : k * 0.7], i * 3); } g.setAttribute('color', new THREE.BufferAttribute(col, 3)); return g; }

/** The two beams, or the mouse, and which key of which board they rest on. */
export class Hands {
  constructor(scene) { this.beams = [0, 1].map(() => { const g = new THREE.BufferGeometry().setFromPoints([new THREE.Vector3(), new THREE.Vector3(0, 0, -1)]), l = new THREE.Line(g, new THREE.LineBasicMaterial({ color: '#ffd98a', transparent: true, opacity: 0.6, fog: false, depthTest: false })), dot = new THREE.Mesh(new THREE.SphereGeometry(0.007, 8, 6), new THREE.MeshBasicMaterial({ color: '#fff3c0', toneMapped: false, fog: false, depthTest: false })); l.visible = dot.visible = false; l.frustumCulled = dot.frustumCulled = false; l.renderOrder = dot.renderOrder = FRONT + 6; scene.add(l, dot); return { l, dot, down: true, poke: new Map(), key: null }; }); }
  hide() { for (const q of this.beams) { q.l.visible = q.dot.visible = false; q.down = true; q.poke.clear(); } }
  /** pointers: per hand null or { origin, dir, tip, down, drag, haptic, beam }. Says whether a board was under one of them. */
  update(dt, boards, pointers, audio) {
    const hits = new Map(boards.map((o) => [o, []])); let any = false; this.beams.forEach((B, i) => {
      const p = pointers[i]; B.l.visible = B.dot.visible = false; if (!p) { B.down = true; return; } let best = null, near = 6; for (const o of boards) { if (!o.shown) continue; const t = o.meet(p.origin, p.dir); if (t !== null && t < near) { near = t; best = o; best.last = o.at; } }
      const click = p.down && !B.down; B.down = p.down; let poked = false; if (p.tip) for (const o of boards) { if (!o.shown) continue; a.copy(p.tip); o.group.worldToLocal(a); const in_ = Math.abs(a.x) < o.w / 2 + 0.03 && Math.abs(a.y) < o.h / 2 + 0.03, was = B.poke.get(o) ?? -1; B.poke.set(o, a.z); if (!in_ || a.z > 0.09 || a.z < -0.08) continue; const key = o.find([a.x, a.y]); poked = true; any = true; hits.get(o).push({ key, at: [a.x, a.y], down: a.z < DEEPNESS, click: key && was > DEEPNESS * 0.8 && a.z <= DEEPNESS * 0.8, haptic: p.haptic }); }
      if (!best || poked) return; any = true; const key = best.find(best.last); if (key && key !== B.key && !key.off) p.haptic?.(0.12, 8); B.key = key; hits.get(best).push({ key, at: best.last, down: p.drag ?? p.down, click, haptic: p.haptic }); if (p.beam) { B.l.visible = B.dot.visible = true; B.l.position.copy(p.origin); B.l.quaternion.setFromUnitVectors(FORE, p.dir); B.l.scale.z = near; B.dot.position.copy(p.origin).addScaledVector(p.dir, near); }
    }); for (const o of boards) o.update(dt, hits.get(o), audio); return any;
  }
}
const FORE = new THREE.Vector3(0, 0, -1);
/** Words on a line, centred: for what has no board. */
export function words(g, s, x, y, px, ink = INK, align = 'center', edge = 0.16) { g.font = FONT(px); g.textAlign = align; g.textBaseline = 'middle'; g.lineJoin = 'round'; if (edge) { g.lineWidth = px * edge; g.strokeStyle = 'rgba(16,14,8,.9)'; g.strokeText(s, x, y); } g.fillStyle = ink; g.fillText(s, x, y); }
