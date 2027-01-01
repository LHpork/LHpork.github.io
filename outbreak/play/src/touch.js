// A telephone or a tablet: the left half of the picture walks, the right half looks around, and what else there is to do has buttons. Gamepads are read
// here as well. Both only say which of the keys of the desk are down; the game does not know the difference.
/** The buttons: what it is called, which keys it stands for (or a wish of the wand: !Wand, !Wheel, !Book, !Cast, !Next, !Last), where it lies. */
const KEYS = [['DRAW', 'fire', 'a', 'CAST'], ['JUMP', 'Space', 'b'], ['USE', 'KeyE', 'c'], ['WAND', '!Wand', 'd'], ['SIGNS', '!Wheel', 'e', 'SPELLS'], ['LET GO', '!Next', 'f', 'NEXT'], ['DUCK', 'KeyC', 'g'], ['POWER', 'KeyR', 'h'], ['MENU', 'Escape', 'i'], ['BOOK', '!Book', 'j'], ['BAND', 'Tab', 'k'], ['SWAP', 'KeyQ', 'l']];
export const WISHES = ['!Wand', '!Wheel', '!Book', '!Cast', '!Next', '!Last'];
const CSS = `#touch{position:fixed;inset:0;pointer-events:none;user-select:none;-webkit-user-select:none;touch-action:none}#touch button{position:absolute;pointer-events:auto;width:62px;height:62px;padding:0;border-radius:50%;font:700 12px/1 "Head",Impact,sans-serif;color:#e8f2ef;background:#0a0e0f8c;border:2px solid #7fe3d48c;touch-action:none}#touch button.on{background:#7fe3d466}#touch i{position:absolute;width:112px;height:112px;margin:-56px;border-radius:50%;border:2px solid #ffffff3d}#touch i::after{content:"";position:absolute;left:50%;top:50%;width:46px;height:46px;margin:-23px;border-radius:50%;background:#ffffff38;transform:translate(var(--x,0),var(--y,0))}
#touch .a{right:24px;bottom:96px;width:88px;height:88px;font-size:17px;border-color:#c08cff}#touch .b{right:124px;bottom:36px}#touch .c{right:130px;bottom:116px}#touch .d{right:24px;bottom:200px}#touch .e{right:100px;bottom:198px}#touch .f{right:24px;bottom:272px}#touch .g{right:200px;bottom:36px}#touch .h{right:206px;bottom:116px}#touch .i{left:16px;top:16px}#touch .j{left:88px;top:16px}#touch .k{left:160px;top:16px}#touch .l{left:232px;top:16px}#touch.free button:not(.i):not(.j){display:none}`;

export class Touch {
  constructor(canvas) { this.canvas = canvas; this.keys = new Map(); this.taps = new Set(); this.x = this.y = this.ahead = this.side = 0; this.used = false; this.click = this.press = false; this.at = null; if (navigator.maxTouchPoints > 0) canvas.addEventListener('pointerdown', (e) => { if (e.pointerType === 'touch' && !this.used) { this.#show(); this.#down(e); } }); }
  /** The finger stays with what it touched. Not allowed while a mouse is caught, or when the finger is gone already. */
  #keep(on, e) { try { on.setPointerCapture(e.pointerId); } catch { /* then without */ } }
  #show() {
    this.used = true; if (document.pointerLockElement) document.exitPointerLock(); const s = document.createElement('style'); s.textContent = CSS; document.head.append(s); const d = this.pad = document.createElement('div'); d.id = 'touch'; const ring = this.ring = document.createElement('i'); ring.hidden = true; d.append(ring);
    for (const [name, key, place, other] of KEYS) { const b = document.createElement('button'); b.type = 'button'; b.className = place; b.textContent = name; if (other) b.dataset.names = name + '|' + other; const off = (e) => { e.preventDefault(); if (this.keys.get(e.pointerId) === key) this.keys.delete(e.pointerId); if (this.steer === e.pointerId) this.steer = null; b.classList.remove('on'); }; b.addEventListener('pointerdown', (e) => { e.preventDefault(); this.#keep(b, e); this.keys.set(e.pointerId, key); this.taps.add(key); b.classList.add('on'); this.sx = e.clientX; this.sy = e.clientY; this.steer = e.pointerId; }); b.addEventListener('pointermove', (e) => { if (this.steer === e.pointerId) { this.x += e.clientX - this.sx; this.y += e.clientY - this.sy; this.sx = e.clientX; this.sy = e.clientY; } }); b.addEventListener('pointerup', off); b.addEventListener('pointercancel', off); d.append(b); }
    document.body.append(d); const c = this.canvas; c.addEventListener('pointerdown', (e) => this.#down(e)); c.addEventListener('pointermove', (e) => this.#move(e)); for (const n of ['pointerup', 'pointercancel']) c.addEventListener(n, (e) => this.#up(e)); document.documentElement.requestFullscreen?.().catch(() => {});
  }
  #down(e) {
    if (e.pointerType !== 'touch') return; e.preventDefault(); this.#keep(this.canvas, e); if (this.free) { this.#to(e); this.press = this.click = true; return; }
    if (e.clientX < innerWidth * .42 && this.walk == null) { this.walk = e.pointerId; this.wx = e.clientX; this.wy = e.clientY; Object.assign(this.ring.style, { left: e.clientX + 'px', top: e.clientY + 'px' }); this.ring.hidden = false; } else if (this.look == null) { this.look = e.pointerId; this.lx = e.clientX; this.ly = e.clientY; }
  }
  #to(e) { this.at = [e.clientX / Math.max(1, this.canvas.clientWidth) * 2 - 1, 1 - e.clientY / Math.max(1, this.canvas.clientHeight) * 2]; }
  #move(e) {
    if (e.pointerType !== 'touch') return; if (this.free) { this.#to(e); return; } if (e.pointerId === this.walk) { let x = (e.clientX - this.wx) / 56, y = (e.clientY - this.wy) / 56; const l = Math.hypot(x, y); if (l > 1) { x /= l; y /= l; } this.side = x; this.ahead = -y; this.ring.style.setProperty('--x', x * 40 + 'px'); this.ring.style.setProperty('--y', y * 40 + 'px'); }
    else if (e.pointerId === this.look) { this.x += (e.clientX - this.lx) * 1.7; this.y += (e.clientY - this.ly) * 1.7; this.lx = e.clientX; this.ly = e.clientY; }
  }
  #up(e) { if (e.pointerType !== 'touch') return; this.press = false; if (e.pointerId === this.walk) { this.walk = null; this.ahead = this.side = 0; this.ring.hidden = true; this.ring.style.setProperty('--x', '0px'); this.ring.style.setProperty('--y', '0px'); } if (e.pointerId === this.look) this.look = null; }
  /** Adds to what the keys say. */
  read(into, free, on, signs) {
    if (!this.used) return; if (signs !== this.signs) { this.signs = signs; for (const b of this.pad.querySelectorAll('[data-names]')) b.textContent = b.dataset.names.split('|')[signs ? 0 : 1]; } this.free = free; this.pad.hidden = !on; this.pad.classList.toggle('free', free); if (free) { this.walk = this.look = null; this.ahead = this.side = 0; this.ring.hidden = true; } if (!on) { this.taps.clear(); this.keys.clear(); this.x = this.y = 0; this.click = false; return; }
    for (const k of [...this.keys.values(), ...this.taps]) into.keys.add(k); into.x += this.x; into.y += this.y; into.ahead += this.ahead; into.side += this.side; if (Math.hypot(this.ahead, this.side) > .96) into.keys.add('ShiftLeft'); if (free) { if (this.at) into.at = this.at; if (this.press || this.click) into.keys.add('fire'); } this.x = this.y = 0; this.taps.clear(); this.click = false;
  }
}

/** The usual layout: what the browser calls "standard". */
const PAD = { 0: 'Space', 1: 'KeyC', 2: 'KeyE', 3: '!Wand', 4: '!Wheel', 5: '!Next', 6: 'KeyV', 7: 'fire', 8: '!Book', 9: 'Escape', 10: 'ShiftLeft', 11: 'KeyG', 12: 'Tab', 13: 'KeyF', 14: 'KeyQ', 15: 'KeyR' };
export class Pad {
  constructor() { this.at = [0, 0]; this.used = false; }
  read(into, free, dt) {
    const p = navigator.getGamepads && [...navigator.getGamepads()].find((g) => g && g.connected && g.mapping === 'standard'); if (!p) { this.used = false; return; } const dead = (v) => Math.abs(v) < .16 ? 0 : (v - Math.sign(v) * .16) / .84, [a = 0, b = 0, c = 0, d = 0] = p.axes.map(dead), bend = (v) => v * Math.abs(v), any = p.buttons.some((k) => k.pressed); if (any || a || b || c || d) this.used = true; if (!this.used) return;
    if (free) { if (!this.freed) this.at = [0, 0]; if (a || b || c || d) this.moved = true; this.at = [Math.max(-1, Math.min(1, this.at[0] + (a + c) * dt * 1.5)), Math.max(-1, Math.min(1, this.at[1] - (b + d) * dt * 1.5))]; if (this.moved) into.at = this.at; if (p.buttons[0]?.pressed || p.buttons[7]?.pressed) into.keys.add('fire'); for (const k of [8, 9, 12]) if (p.buttons[k]?.pressed) into.keys.add(PAD[k]); if (p.buttons[1]?.pressed) into.keys.add('Escape'); } else { this.moved = false; into.side += a; into.ahead -= b; into.x += bend(c) * dt * 1350; into.y += bend(d) * dt * 950; p.buttons.forEach((k, i) => { if ((k.pressed || k.value > .4) && PAD[i]) into.keys.add(PAD[i]); }); }
    this.freed = free;
  }
}
