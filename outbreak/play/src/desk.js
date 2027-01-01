// Without a headset. What a key does is decided in DeskPlayer (C#) and listed in the game under H; here the keys and the mouse are only read. While
// something is open that is decided on with the mouse (the menu, the band), the pointer is free and is the pointer of the game.
import { IN } from './core.js';
import { Touch, Pad, WISHES } from './touch.js';
/** The keys that the wand can be given, by number: the same list as MagicKeys.Names (C#). */
const GIVEN = ['', 'KeyT', 'KeyY', 'KeyU', 'KeyI', 'KeyO', 'KeyP', 'KeyJ', 'KeyK', 'KeyL', 'KeyB', 'KeyN', 'KeyM', 'BracketLeft', 'BracketRight', 'Semicolon', 'Quote', 'Comma', 'Period', 'Slash', 'Backquote', 'Minus', 'Equal', 'CapsLock', 'AltLeft', 'Mouse1', 'Mouse3', 'Mouse4', 'Backslash', 'F2', 'F4', 'F6'];
const FIELD = 71, CURSOR = 72, MENU = 73, SIGNS = 76, OURS = new Set(['Tab', 'Space', 'Escape', 'ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'KeyW', 'KeyA', 'KeyS', 'KeyD', 'KeyF', 'KeyG', 'KeyE', 'Slash', 'Quote', 'Backspace', 'AltLeft', 'F2', 'F4', 'F6']);
export class Desk {
  constructor(gl, core) {
    this.gl = gl; this.core = core; this.down = new Set(); this.taps = new Set(); this.x = this.y = this.px = this.py = this.buttons = this.clicks = 0; const c = this.canvas = gl.canvas; this.touch = new Touch(c); this.pad = new Pad(); this.wheel = 0; this.readAt = performance.now();
    addEventListener('keydown', (e) => { if (!this.on || e.ctrlKey && e.code !== 'ControlLeft' || e.metaKey) return; if (OURS.has(e.code)) e.preventDefault(); if (e.repeat || e.code === 'Escape' && this.core.f[this.core.out + MENU] > .5) return; this.down.add(e.code); this.taps.add(e.code); if (!this.mine && !this.free && e.code !== 'Escape') this.take(); });
    addEventListener('keyup', (e) => this.down.delete(e.code)); addEventListener('blur', () => { this.down.clear(); this.buttons = 0; });
    c.addEventListener('mousedown', (e) => { if (!this.on) return; if (!this.mine && !this.free) { this.take(); if (!this.loose) return; } this.buttons = e.buttons; this.clicks |= 1 << e.button; if (e.button === 1 || e.button > 2) { e.preventDefault(); this.down.add('Mouse' + e.button); this.taps.add('Mouse' + e.button); } }); addEventListener('mouseup', (e) => { this.buttons = e.buttons; this.down.delete('Mouse' + e.button); if (this.on && e.button > 2) e.preventDefault(); });
    c.addEventListener('wheel', (e) => { if (!this.on) return; e.preventDefault(); this.wheel += Math.sign(e.deltaY); }, { passive: false });
    addEventListener('mousemove', (e) => { if (this.mine || this.loose) { this.x += e.movementX; this.y += e.movementY; } this.px = e.clientX / Math.max(1, c.clientWidth) * 2 - 1; this.py = 1 - e.clientY / Math.max(1, c.clientHeight) * 2; }); c.addEventListener('contextmenu', (e) => e.preventDefault());
    // Esc takes the mouse away from the page before the page hears of it: that is the wish for the menu.
    document.addEventListener('pointerlockchange', () => { if (this.mine) { this.had = true; this.loose = false; } else if (this.on && this.had && !this.free && !this.giving && !this.touch.used) this.taps.add('Escape'); this.giving = false; this.#tell(); });
  }
  get mine() { return document.pointerLockElement === this.canvas; }
  /** The game wants a pointer. */
  get free() { return this.core.f[this.core.out + CURSOR] > .5; }
  /** Asks for the mouse. Browsers refuse for a moment after Esc; where it is never allowed, the mouse turns the view as it is. */
  take() { if (this.mine || this.asking || this.touch.used || this.pad.used && !this.had) { if (this.touch.used || this.pad.used) this.loose = true; return; } this.asking = true; const no = () => { this.asking = false; if (!this.had && ++this.refused > 1) this.loose = true; this.#tell(); }; try { const p = this.canvas.requestPointerLock?.(); if (p?.then) p.then(() => { this.asking = false; this.#tell(); }, no); else setTimeout(() => { this.asking = false; if (!this.mine) no(); }, 300); } catch { no(); } }
  refused = 0;
  start() { this.on = true; this.taps.clear(); if (!this.free) this.take(); this.#tell(); }
  stop() { this.on = false; this.down.clear(); this.buttons = 0; if (this.mine) { this.giving = true; document.exitPointerLock(); } this.#tell(); }
  #tell() { this.onchange?.(this.on && !this.mine && !this.loose && !this.free, this.on && this.free); }
  read() {
    // A key that went down and up between two pictures still counts.
    const { core } = this, c = this.canvas, free = this.free, now = performance.now(), more = { keys: new Set(), x: 0, y: 0, ahead: 0, side: 0, at: null }; this.touch.read(more, free, this.on, this.core.f[this.core.out + SIGNS] > .5); if (this.on) this.pad.read(more, free, Math.min(.1, (now - this.readAt) / 1000)); this.readAt = now; if (this.on && (this.touch.used || this.pad.used) && !this.loose && !this.mine) { this.loose = true; this.#tell(); } if (more.at) [this.px, this.py] = more.at;
    const k = (...c) => +c.some((x) => this.down.has(x) || this.taps.has(x) || more.keys.has(x)), b = (this.on ? this.buttons | this.clicks & 1 | (this.clicks & 4 ? 2 : 0) : 0) | k('fire');
    if (free !== this.wasFree) { this.wasFree = free; if (free && this.mine) { this.giving = true; document.exitPointerLock(); this.px = this.py = 0; } else if (!free && this.on) { this.take(); setTimeout(() => this.on && !this.free && this.take(), 1400); } this.#tell(); }
    if (free && this.mine && !this.giving) { this.giving = true; document.exitPointerLock(); }      // the mouse came after the menu had opened
    core.set(IN.desk, 1); let slot = 0; for (let n = 1; n < 10; n++) if (k('Digit' + n, 'Numpad' + n)) slot = n; if (k('KeyZ')) slot = 10;
    let given = 0, pressed = 0, wishes = 0; for (let n = 1; n < GIVEN.length; n++) { if (k(GIVEN[n])) given |= 1 << n; if (this.taps.has(GIVEN[n])) pressed = n; } WISHES.forEach((w, n) => { if (more.keys.has(w)) wishes |= 1 << n; });
    core.set(IN.deskKeys, Math.max(-1, Math.min(1, k('KeyW', 'ArrowUp') - k('KeyS', 'ArrowDown') + more.ahead)), Math.max(-1, Math.min(1, k('KeyD', 'ArrowRight') - k('KeyA', 'ArrowLeft') + more.side)), (this.x + more.x) * .0022, (this.y + more.y) * .0022, k('Space'), k('KeyC'), k('KeyE'), b & 1, +!!(b & 2), k('KeyQ'), k('KeyR'), k('KeyF'), k('KeyG'), k('KeyX'), k('Tab'), k('Escape'), k('KeyV'), k('KeyH'), k('ShiftLeft', 'ShiftRight'));
    core.set(IN.deskMore, slot, +(!this.mine && !this.loose || free && !this.mine), this.px, this.py, c.clientWidth / Math.max(1, c.clientHeight), given & 65535, given >>> 16, wishes, this.wheel, pressed); this.wheel = 0; this.x = this.y = 0; this.taps.clear(); this.clicks = 0;
  }
  /** The mirror and the smear, as long as the card keeps up with them: two seconds of slow pictures end them. ?fine=1 and ?fine=0 decide it by hand. */
  #fine(picture, cheap) {
    const asked = this.asked ??= new URLSearchParams(location.search).get('fine') ?? '', t = performance.now(), dt = t - (this.drawn || t); this.drawn = t; if (asked === '0' || cheap || !picture.able || this.tired) return false; if (!picture.ready(false, false, true)) return false; if (asked === '1') return true;
    this.slow = dt > 250 ? this.slow || 0 : Math.max(0, (this.slow || 0) + (dt > 24 ? dt : -dt)); if (this.slow > 2000) { this.tired = true; return false; } return true;
  }
  draw(picture) {
    const gl = this.gl, c = gl.canvas, r = Math.min(devicePixelRatio || 1, 2), w = Math.round(c.clientWidth * r), h = Math.round(c.clientHeight * r); if (c.width !== w || c.height !== h) { c.width = w; c.height = h; } const { f, out: o } = this.core, a = o + 55, [x, y, z, qx, qy, qz, qw] = [f[a], f[a + 1], -f[a + 2], -f[a + 3], -f[a + 4], f[a + 5], f[a + 6]];
    const m = [1 - 2 * (qy * qy + qz * qz), 2 * (qx * qy + qz * qw), 2 * (qx * qz - qy * qw), 2 * (qx * qy - qz * qw), 1 - 2 * (qx * qx + qz * qz), 2 * (qy * qz + qx * qw), 2 * (qx * qz + qy * qw), 2 * (qy * qz - qx * qw), 1 - 2 * (qx * qx + qy * qy)], t = (k) => -(m[k] * x + m[k + 1] * y + m[k + 2] * z), view = new Float32Array([m[0], m[3], m[6], 0, m[1], m[4], m[7], 0, m[2], m[5], m[8], 0, t(0), t(3), t(6), 1]);
    const n = .03, far = 120, g = 1 / Math.tan((f[o + FIELD] || 74) / 2 * Math.PI / 180), project = new Float32Array([g * h / Math.max(w, 1), 0, 0, 0, 0, g, 0, 0, 0, 0, (far + n) / (n - far), -1, 0, 0, 2 * far * n / (n - far), 0]); const cheap = f[o + 64] === 0, fine = this.#fine(picture, cheap); gl.bindFramebuffer(gl.FRAMEBUFFER, null); picture.draw([{ project, view, begin: () => gl.viewport(0, 0, w, h) }], false, cheap, fine);
  }
}
