// What reaches the two ears: the same arithmetic as Assets/OUTBREAK/Scripts/Simulation/Show/Ears.cs, run where the browser makes its sound. A head
// is in the way of the far ear, the folds of the outer ear tell above from below, walls take the high notes, and the room rings.
const LONG = 128, MASK = 127, HEAD = .0875, SPEED = 343, TAU = Math.PI * 2, clamp = (x, a, b) => x < a ? a : x > b ? b : x;
const pole = (hz) => 1 - Math.exp(-TAU * hz / sampleRate), side = () => ({ gain: 0, delay: 0, alpha: 1, pinna: 0, x: 0, y: 0 });
class Path {
  constructor() { this.past = new Float32Array(LONG); this.at = 0; this.l = side(); this.r = side(); this.tl = side(); this.tr = side(); this.cut = this.tCut = 1; this.low1 = this.low2 = this.send = this.tSend = this.fold1 = this.fold2 = 0; this.tFold1 = 4; this.tFold2 = 7; this.flat = this.started = false; }
  aim(x, y, z, gain, muffle, wet, flat) {
    this.flat = flat; const d = Math.hypot(x, y, z); if (d > 1e-3) { x /= d; y /= d; z /= d; } else { x = y = 0; z = 1; } const near = clamp(1 - d / .5, 0, 1), k = near * near * .7; x -= x * k; y -= y * k; z += (1 - z) * k; this.tCut = muffle <= .001 ? 1 : pole(9000 + (330 - 9000) * Math.sqrt(clamp(muffle, 0, 1))); this.tSend = gain * wet; const { tl, tr } = this;
    if (flat) { tl.gain = tr.gain = gain; if (!this.started) this.#land(); return; } const s = clamp(x, -1, 1), lag = HEAD / SPEED * (Math.asin(s) + s) * sampleRate, behind = z < 0 ? 1 + .18 * z : 1, pinna = .45 * (.6 + .4 * Math.max(0, z)), g = gain * behind; for (const [t, w, late] of [[tl, -s, Math.max(0, lag)], [tr, s, Math.max(0, -lag)]]) { t.gain = g * (.86 + .14 * w); t.delay = late; t.alpha = 1.05 + .95 * Math.cos(Math.acos(w) * 1.2); t.pinna = pinna; }
    const up = Math.sin(.5 * (Math.PI / 2 - Math.asin(clamp(y, -1, 1)))); this.tFold1 = (3.2 + 2.2 * up) * sampleRate / 44100; this.tFold2 = (5.5 + 4.2 * up) * sampleRate / 44100; if (!this.started) this.#land();
  }
  #land() { for (const [a, b] of [[this.l, this.tl], [this.r, this.tr]]) { a.gain = b.gain; a.delay = b.delay; a.alpha = b.alpha; a.pinna = b.pinna; } this.cut = this.tCut; this.send = this.tSend; this.fold1 = this.tFold1; this.fold2 = this.tFold2; this.started = true; }
  /** A, B: what is played, for the left and the right (the same for most). It is added to L and R; room gets what goes to the walls. */
  run(A, B, L, R, room, n) {
    const { l, r, tl, tr, past } = this, k = 1 / n; if (l.gain + r.gain + tl.gain + tr.gain < 1e-6 && this.send + this.tSend < 1e-6) return; let send = this.send; const ds = (this.tSend - send) * k, gl = (tl.gain - l.gain) * k, gr = (tr.gain - r.gain) * k;
    if (this.flat) { let a = l.gain, b = r.gain; for (let i = 0; i < n; i++) { a += gl; b += gr; send += ds; if (send > 1e-6) room[i] += (A[i] + B[i]) * .5 * send; L[i] += A[i] * a; R[i] += B[i] * b; } this.#land(); return; }
    const w0 = SPEED / HEAD / sampleRate, b = 1 / (1 + w0), po = (1 - w0) * b, dc = (this.tCut - this.cut) * k, d1 = (this.tFold1 - this.fold1) * k, d2 = (this.tFold2 - this.fold2) * k, el = (tl.delay - l.delay) * k, er = (tr.delay - r.delay) * k, al = (tl.alpha - l.alpha) * k, ar = (tr.alpha - r.alpha) * k, pl = (tl.pinna - l.pinna) * k, pr = (tr.pinna - r.pinna) * k; let { cut, low1, low2, at, fold1, fold2 } = this;
    for (let i = 0; i < n; i++) {
      let x = (A[i] + B[i]) * .5; cut += dc; low1 += (x - low1) * cut; low2 += (low1 - low2) * cut; if (cut <= .999) x = low2; send += ds; room[i] += x * send; at = (at + 1) & MASK; past[at] = x; fold1 += d1; fold2 += d2; l.gain += gl; l.delay += el; l.alpha += al; l.pinna += pl; r.gain += gr; r.delay += er; r.alpha += ar; r.pinna += pr;
      const tap = (d) => { const j = d | 0, f = d - j, p = past[(at - j) & MASK]; return p + (past[(at - j - 1) & MASK] - p) * f; }; const a = tap(l.delay) + (tap(l.delay + fold1) - tap(l.delay + fold2)) * l.pinna, y = ((l.alpha + w0) * a + (w0 - l.alpha) * l.x) * b + po * l.y; l.x = a; l.y = y; const c = tap(r.delay) + (tap(r.delay + fold1) - tap(r.delay + fold2)) * r.pinna, z = ((r.alpha + w0) * c + (w0 - r.alpha) * r.x) * b + po * r.y; r.x = c; r.y = z; L[i] += y * l.gain; R[i] += z * r.gain;
    }
    this.low1 = Math.abs(low1) < 1e-15 ? 0 : low1; this.low2 = Math.abs(low2) < 1e-15 ? 0 : low2; this.at = at; if (Math.abs(l.y) < 1e-15) l.y = 0; if (Math.abs(r.y) < 1e-15) r.y = 0; this.#land();
  }
}
/** The room itself: eight long pipes that feed each other. */
class Hall {
  constructor() { this.len = [1423, 1637, 1811, 2053, 2311, 2579, 2903, 3251]; this.pipe = this.len.map((n) => new Float32Array(n)); this.at = new Int32Array(8); this.dull = new Float32Array(8); this.early = new Float32Array(4096); this.e = 0; this.set(.3, false); }
  set(echo, under) { const s = .28 + 3.1 * echo * echo; this.feed = 10 ** (-3 * .045 / s); this.soft = under ? .93 : .55 + (.28 - .55) * echo; this.loud = .42 + .25 * echo; }
  run(room, L, R, n) {
    const { pipe, len, at, dull, early, feed, loud } = this, keep = 1 - this.soft; for (let i = 0; i < n; i++) {
      const x = room[i], e = this.e = (this.e + 1) & 4095; early[e] = x; const first = early[(e - 337) & 4095] * .5 + early[(e - 811) & 4095] * .35, second = early[(e - 547) & 4095] * .45 - early[(e - 1201) & 4095] * .3; let sum = 0, a = 0, b = 0;
      for (let k = 0; k < 8; k++) { dull[k] += (pipe[k][at[k]] - dull[k]) * keep; sum += dull[k]; } sum *= .25; for (let k = 0; k < 8; k++) { const v = dull[k]; let w = (v - sum) * feed + x * .35; if (w < 1e-15 && w > -1e-15) w = 0; pipe[k][at[k]] = w; if (++at[k] >= len[k]) at[k] = 0; const s = k & 2 ? -v : v; if (k & 1) b += s; else a += s; }
      L[i] += (a * .6 + first) * loud; R[i] += (b * .6 + second) * loud;
    }
  }
}

registerProcessor('ears', class extends AudioWorkletProcessor {
  constructor() { super(); this.clips = new Map(); this.voices = new Map(); this.talk = new Map(); this.hall = new Hall(); this.room = new Float32Array(128); this.a = new Float32Array(128); this.b = new Float32Array(128); this.level = 0; this.up = 1 - Math.exp(-1 / (.0008 * sampleRate)); this.down = 1 - Math.exp(-1 / (.18 * sampleRate)); this.power = 0; this.loudest = 0; this.told = 0; this.port.onmessage = (e) => this.#hear(e.data); }
  #hear(m) {
    if (m.clip) { this.clips.set(m.clip, m.data); return; } if (m.drop) { for (const n of m.drop) this.clips.delete(n); return; } if (m.gone) { this.voices.clear(); this.talk.clear(); return; }
    this.hall.set(m.echo, m.under); const seen = new Set(); for (const v of m.voices) {
      seen.add(v.id); let s = this.voices.get(v.id); if (!s) { const c = this.clips.get(v.clip); if (!c) continue; const len = c[0].length; s = { path: new Path(), clip: c, at: v.offset > .01 ? Math.min(v.offset * c.rate, len - 1) : 0, loop: v.loop, ending: 0 }; this.voices.set(v.id, s); } if (s.ending) continue; s.step = v.pitch * s.clip.rate / sampleRate; s.path.aim(v.x, v.y, v.z, v.gain, v.muffle, v.wet, v.flat); }
    for (const [id, s] of this.voices) if (!seen.has(id)) { if (s.done) this.voices.delete(id); else if (!s.ending) { s.ending = .06 * sampleRate; s.path.aim(0, 0, 1, 0, 0, 0, s.path.flat); } }
    for (const p of m.speech) { let s = this.talk.get(p.id); if (!s) this.talk.set(p.id, s = { path: new Path(), ring: new Float32Array(16384), w: 0, r: 0, on: false }); for (const x of p.pcm) { s.ring[s.w & 16383] = x; s.w++; } if (s.w - s.r > 9600) s.r = s.w - 2400; s.path.aim(p.x, p.y, p.z, p.gain, p.muffle, p.wet, p.flat); }
  }
  process(_, [[L, R]]) {
    const n = L.length, { a, b, room } = this; R ??= new Float32Array(n); room.fill(0); L.fill(0); R.fill(0); for (const [id, s] of this.voices) {
      if (s.done) continue; const c0 = s.clip[0], c1 = s.clip[1] || c0, len = c0.length; let at = s.at, i = 0; for (; i < n; i++) { if (at >= len - 1) { if (s.loop) { at -= len - 1; if (at >= len - 1) at = 0; } else break; } const j = at | 0, f = at - j; a[i] = (c0[j] + (c0[j + 1] - c0[j]) * f) / 32768; b[i] = (c1[j] + (c1[j + 1] - c1[j]) * f) / 32768; at += s.step; } s.at = at; if (i < n) { a.fill(0, i); b.fill(0, i); } s.path.run(a, b, L, R, room, n); if (s.ending && (s.ending -= n) <= 0) this.voices.delete(id); else if (i < n) { /* played to its end: remembered until the game has forgotten it, or it would start again */ if (s.ending) this.voices.delete(id); else s.done = true; } }
    for (const s of this.talk.values()) { const have = s.w - s.r; if (!s.on && have > .05 * sampleRate) s.on = true; if (!s.on) continue; if (have < n) { s.on = false; continue; } for (let i = 0; i < n; i++) a[i] = s.ring[s.r++ & 16383]; s.path.run(a, a, L, R, room, n); }
    this.hall.run(room, L, R, n); let { level } = this; for (let i = 0; i < n; i++) { let x = L[i], y = R[i]; if (!(x === x && y === y)) x = y = 0; const p = Math.max(Math.abs(x), Math.abs(y)); level += (p - level) * (p > level ? this.up : this.down); const g = level > .78 ? (.78 + .22 * (1 - Math.exp(-(level - .78) / .6))) / level : 1; const soft = (v) => { v *= g; const q = Math.abs(v); return q > .9 ? Math.sign(v) * (.9 + .09 * (1 - Math.exp(-(q - .9) / .09))) : v; }; L[i] = soft(x); R[i] = soft(y); this.power += L[i] * L[i] + R[i] * R[i]; this.loudest = Math.max(this.loudest, Math.abs(L[i]), Math.abs(R[i])); } this.level = level;
    if ((this.told += n) > sampleRate / 2) { this.port.postMessage({ rms: Math.sqrt(this.power / this.told / 2), peak: this.loudest, voices: [...this.voices.values()].filter((s) => !s.done).length }); this.told = 0; this.power = this.loudest = 0; } return true;
  }
});
