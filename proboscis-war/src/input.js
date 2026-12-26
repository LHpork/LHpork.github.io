// Two sources, one shape. XRInput reads the headset and its controllers; FlatInput makes a pair of arms out of a keyboard and a mouse, so
// that the same game can be played, and tested, on a screen.
// state: { head, headQuat, taps: Set of 'low0' 'high1' 'stick0' ... pressed this frame, talk, hands: [{ pos, quat, aim, squeeze, trigger, pull, stick: [x, y], fingers, active }] }
import * as THREE from 'three';
const X = new THREE.Vector3(1, 0, 0), Y = new THREE.Vector3(0, 1, 0), V = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z), Q = () => new THREE.Quaternion();
const blank = () => ({ head: V(0, 1.5, 0), headQuat: Q(), taps: new Set(), talk: false, hands: [0, 1].map((i) => ({ pos: V(i ? 0.25 : -0.25, 1.05, -0.3), quat: Q(), aim: V(), squeeze: false, trigger: false, pull: 0, stick: [0, 0], active: false, fingers: [0.2, 0.2, 0.2] })) });

export class XRInput {
  constructor() { this.state = blank(); this.sources = [null, null]; this.pinch = new Set(); this.was = {}; }
  bind(session) { this.pinch.clear(); session.addEventListener('selectstart', (e) => this.pinch.add(e.inputSource)); session.addEventListener('selectend', (e) => this.pinch.delete(e.inputSource)); }
  read(frame, space) {
    const s = this.state, v = frame.getViewerPose(space); if (v) { s.head.copy(v.transform.position); s.headQuat.copy(v.transform.orientation); } s.taps.clear(); s.talk = false; this.tracked = !!v; const seen = [false, false], look = frame.session.visibilityState;
    this.away = look === 'visible-blurred' || look === 'hidden';      // the headset's own menu is open, or the headset is off: whatever the hands do now is not meant for us
    for (const src of this.away ? [] : frame.session.inputSources) {
      const i = src.handedness === 'left' ? 0 : src.handedness === 'right' ? 1 : -1; if (i < 0 || seen[i]) continue; const h = s.hands[i], grip = src.gripSpace && frame.getPose(src.gripSpace, space), ray = frame.getPose(src.targetRaySpace, space); if (!grip && !ray) continue;
      seen[i] = true; this.sources[i] = src; const g = grip || ray, r = ray || grip; h.quat.copy(r.transform.orientation); h.pos.set(0, 0, -0.03).applyQuaternion(h.quat).add(g.transform.position); h.aim.copy(r.transform.position); h.active = true;
      const p = src.gamepad, b = p?.buttons, pinch = this.pinch.has(src), tap = (name, on) => { const k = name + i; if (on && !this.was[k]) s.taps.add(k); this.was[k] = on; }; h.pull = b?.[0] ? b[0].value : pinch ? 1 : 0; h.trigger = h.pull > 0.5; h.squeeze = b?.[1] ? b[1].value > 0.4 : pinch;
      const f = h.fingers; if (b?.length) { f[0] = [3, 4, 5].some((n) => b[n]?.touched || b[n]?.pressed) || b[1]?.value > 0.9 && b[0]?.value > 0.9 ? 1 : 0.05; f[1] = Math.max(b[0]?.value || 0, b[0]?.touched ? 0.18 : 0); f[2] = b[1]?.value || 0; } else { f[0] = f[1] = pinch ? 0.75 : 0.1; f[2] = pinch ? 0.4 : 0.1; }
      tap('click', !!b?.[3]?.pressed); tap('low', !!b?.[4]?.pressed); tap('high', !!b?.[5]?.pressed); const ax = p?.axes || [], o = ax.length > 3 ? 2 : 0, dead = (n) => Math.abs(n || 0) < 0.16 ? 0 : n; h.stick[0] = dead(ax[o]); h.stick[1] = -dead(ax[o + 1]);
    }
    for (const i of [0, 1]) if (!seen[i]) { const h = s.hands[i]; h.active = h.squeeze = h.trigger = false; h.pull = 0; h.stick[0] = h.stick[1] = 0; this.sources[i] = null; } return s;
  }
  haptic(i, k, ms) { try { const a = this.sources[i]?.gamepad?.hapticActuators?.[0]; a?.pulse ? a.pulse(k, ms)?.catch?.(() => {}) : a?.playEffect?.('dual-rumble', { duration: ms, strongMagnitude: k }); } catch { /* not every controller can */ } }
}

/** W A S D and the mouse. What the keys mean is written into `keys`, and into the same sticks and buttons a controller has. */
export class FlatInput {
  constructor(el) {
    this.state = blank(); this.flat = true; this.keys = new Set(); this.yaw = 0; this.pitch = 0; this.mouse = new THREE.Vector2(9, 9); this.clicked = null; this.spot = this.mouse; this.down = this.shown = false; this.fire = this.alt = false; this.playing = false; this.taps = new Set(); this.phase = 0; this.jump = 0; this.pose = null;
    const TAP = { KeyR: 'high1', KeyQ: 'low1', KeyE: 'low0', Escape: 'high0', KeyM: 'high0', KeyG: 'gadget', KeyH: 'click1', KeyB: 'gear', KeyL: 'lamp', Tab: 'click0' };
    addEventListener('keydown', (e) => { if (e.target?.tagName === 'INPUT') return; if (['Space', 'Tab', 'ArrowUp', 'ArrowDown'].includes(e.code)) e.preventDefault(); if (e.repeat) return; this.keys.add(e.code); if (TAP[e.code]) this.taps.add(TAP[e.code]); if (e.code === 'Space') this.jump = 1; });
    addEventListener('keyup', (e) => this.keys.delete(e.code)); addEventListener('blur', () => { this.keys.clear(); this.fire = this.alt = false; }); el.addEventListener('contextmenu', (e) => e.preventDefault()); el.addEventListener('wheel', (e) => { if (this.playing && performance.now() - (this.wheelAt || 0) > 220) { this.wheelAt = performance.now(); this.taps.add('low1'); } else this.scroll = (this.scroll || 0) + Math.sign(e.deltaY); }, { passive: true });
    const at = (e) => { const r = el.getBoundingClientRect(); this.mouse.set((e.clientX - r.left) / r.width * 2 - 1, 1 - (e.clientY - r.top) / r.height * 2); }; let drag = null, last = null;
    el.addEventListener('pointerdown', (e) => { at(e); if (!this.playing) { this.clicked = this.mouse.clone(); this.down = true; return; } if (e.pointerType === 'mouse') { if (document.pointerLockElement !== el) { try { el.requestPointerLock?.()?.catch?.(() => {}); } catch { /* dragging works too */ } } if (e.button === 2) this.alt = true; else this.fire = true; } drag = e.pointerId; last = [e.clientX, e.clientY]; });
    addEventListener('pointermove', (e) => { if (e.target === el) at(e); if (!this.playing) return; if (e.pointerType === 'mouse' && e.button >= 0) { this.fire = !!(e.buttons & 1); this.alt = !!(e.buttons & 2); } if (document.pointerLockElement === el) this.look(e.movementX * 0.0023, e.movementY * 0.0023); else if (drag === e.pointerId && last) { this.look((e.clientX - last[0]) * 0.005, (e.clientY - last[1]) * 0.005); last = [e.clientX, e.clientY]; } });
    addEventListener('pointerup', (e) => { this.down = false; if (e.pointerType === 'mouse') this.fire = this.alt = false; if (drag === e.pointerId) drag = null; });
  }
  /** Once a frame: is the button down? A click that came and went between two frames still counts, where it was made (spot), and so does a second one right after it. */
  press() { this.spot = this.mouse; if (!this.clicked) return this.shown = this.down; if (this.shown) return this.shown = false; this.spot = this.clicked; this.clicked = null; return this.shown = true; }
  look(x, y) { const k = this.alt ? 0.45 : 1; this.yaw -= x * k; this.pitch = Math.min(1.45, Math.max(-1.45, this.pitch - y * k)); }
  /** How far the keys push: [right, forward]. */
  get push() { if (this.pad) return this.pad; const K = this.keys, on = (...l) => l.some((k) => K.has(k)) ? 1 : 0; return [on('KeyD', 'ArrowRight') - on('KeyA', 'ArrowLeft'), on('KeyW', 'ArrowUp') - on('KeyS', 'ArrowDown')]; }
  /** gun: 'two' hands, 'one', or none; seated: the hands are busy with a vehicle. */
  read(dt, { playing = false, gun = null, grounded = true, speed = 0, throwing = false } = {}) {
    const s = this.state, K = this.keys; this.playing = playing; s.taps.clear(); if (playing) for (const t of this.taps) s.taps.add(t); else if (this.taps.has('high0')) s.taps.add('high0'); this.taps.clear(); const pitch = playing ? this.pitch : 0, yaw = playing ? this.yaw : 0; tilt.setFromAxisAngle(X, pitch); spin.setFromAxisAngle(Y, yaw); s.headQuat.copy(spin).multiply(tilt); s.talk = K.has('KeyV');
    const [px, pz] = this.push, run = playing && (px || pz) && grounded; if (run) this.phase = (this.phase + dt * (0.9 + speed * 0.16)) % 1;
    for (const i of [0, 1]) {
      const h = s.hands[i], side = i ? 1 : -1; h.active = true; h.trigger = i === 1 && playing && this.fire; h.pull = h.trigger ? 1 : 0; h.squeeze = playing && (i === 0 ? this.alt || !!throwing : K.has('KeyF')); h.stick[0] = h.stick[1] = 0; let bend = 0; const p = (this.phase + i * 0.5) % 1;
      if (i === 1 && gun) { t.set(gun === 'one' ? 0.13 : 0.15, this.alt ? -0.125 : -0.19, gun === 'one' ? -0.46 : this.alt ? -0.27 : -0.33); if (this.alt) t.x = gun === 'one' ? 0.02 : 0.0; t.applyQuaternion(tilt); bend = pitch; }
      else if (i === 0 && throwing) { t.set(-0.2, 0.05, -0.38).applyQuaternion(tilt); bend = pitch + 0.4; } else if (run && !(i === 0 && gun === 'two')) { const z = p < 0.5 ? 0.5 - p * 2 : -0.5 + (p - 0.5) * 2, y = p < 0.5 ? -0.62 : -0.62 + 0.3 * Math.sin((p - 0.5) * 2 * Math.PI); t.set(px * z * 0.5 + side * 0.28, y, -pz * z * 0.7); bend = -0.4; } else t.set(side * 0.25, -0.42 + Math.sin(performance.now() / 900 + i) * 0.008, -0.34);
      h.fingers.fill(run ? 0.05 : 0.22); t.applyAxisAngle(Y, yaw).add(s.head); h.pos.lerp(t, Math.min(1, dt * (i === 1 && gun ? 40 : 18))); if (i === 1 && gun) h.pos.copy(t); h.quat.copy(spin).multiply(q.setFromAxisAngle(X, bend)); h.aim.copy(h.pos);
    }
    s.hands[0].stick[0] = playing ? px : 0; s.hands[0].stick[1] = playing ? pz : 0; s.hands[1].stick[1] = playing ? (K.has('Space') ? 1 : 0) - (K.has('ControlLeft') || K.has('KeyC') ? 1 : 0) : 0; if (playing) s.hands[1].stick[0] = (K.has('KeyX') ? 1 : 0) - (K.has('KeyZ') ? 1 : 0); return s;
  }
  haptic() {}
}
const t = V(), q = Q(), tilt = Q(), spin = Q();
