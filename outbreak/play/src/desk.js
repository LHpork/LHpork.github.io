// Without a headset: W A S D walks, the mouse looks. Left button = trigger of the right hand; right button or E reaches out and grips with the right
// hand, Q with the left; Space jumps, C ducks, F and G are A and B, Tab is the menu, V talks, Esc lets the mouse go.
import { IN } from './core.js';
export class Desk {
  constructor(gl, core) {
    this.gl = gl; this.core = core; this.down = new Set(); this.x = this.y = 0; this.buttons = 0; const c = gl.canvas; addEventListener('keydown', (e) => { if (!this.on) return; if (['Tab', 'Space', 'KeyW', 'KeyA', 'KeyS', 'KeyD'].includes(e.code)) e.preventDefault(); this.down.add(e.code); }); addEventListener('keyup', (e) => this.down.delete(e.code)); addEventListener('blur', () => { this.down.clear(); this.buttons = 0; });
    c.addEventListener('mousedown', (e) => { if (!this.on) return; if (document.pointerLockElement !== c && !this.loose) { c.requestPointerLock?.()?.catch?.(() => { this.loose = true; }); return; } this.buttons = e.buttons; }); addEventListener('mouseup', (e) => { this.buttons = e.buttons; }); addEventListener('mousemove', (e) => { if (document.pointerLockElement === c || this.loose && e.buttons) { this.x += e.movementX; this.y += e.movementY; } }); c.addEventListener('contextmenu', (e) => e.preventDefault());
  }
  read() {
    const k = (c) => +this.down.has(c), b = this.buttons; this.core.set(IN.desk, 1); this.core.set(IN.deskKeys, (k('KeyW') || k('ArrowUp')) - (k('KeyS') || k('ArrowDown')), (k('KeyD') || k('ArrowRight')) - (k('KeyA') || k('ArrowLeft')), this.x * .0022, this.y * .0022, k('Space'), k('KeyC') || k('ControlLeft'), k('KeyQ'), k('KeyE') || +!!(b & 2), +!!(b & 1), k('KeyF'), k('KeyG'), k('Tab'), k('KeyV') || k('KeyR')); this.x = this.y = 0;
  }
  draw(picture) {
    const gl = this.gl, c = gl.canvas, r = Math.min(devicePixelRatio || 1, 2), w = Math.round(c.clientWidth * r), h = Math.round(c.clientHeight * r); if (c.width !== w || c.height !== h) { c.width = w; c.height = h; } const { f, out: o } = this.core, a = o + 55, [x, y, z, qx, qy, qz, qw] = [f[a], f[a + 1], -f[a + 2], -f[a + 3], -f[a + 4], f[a + 5], f[a + 6]];
    const m = [1 - 2 * (qy * qy + qz * qz), 2 * (qx * qy + qz * qw), 2 * (qx * qz - qy * qw), 2 * (qx * qy - qz * qw), 1 - 2 * (qx * qx + qz * qz), 2 * (qy * qz + qx * qw), 2 * (qx * qz + qy * qw), 2 * (qy * qz - qx * qw), 1 - 2 * (qx * qx + qy * qy)], t = (k) => -(m[k] * x + m[k + 1] * y + m[k + 2] * z), view = new Float32Array([m[0], m[3], m[6], 0, m[1], m[4], m[7], 0, m[2], m[5], m[8], 0, t(0), t(3), t(6), 1]);
    const n = .03, far = 120, g = 1 / Math.tan(37 * Math.PI / 180), project = new Float32Array([g * h / Math.max(w, 1), 0, 0, 0, 0, g, 0, 0, 0, 0, (far + n) / (n - far), -1, 0, 0, 2 * far * n / (n - far), 0]); gl.bindFramebuffer(gl.FRAMEBUFFER, null); picture.draw([{ project, view, begin: () => gl.viewport(0, 0, w, h) }], false, f[o + 64] === 0);
  }
}
