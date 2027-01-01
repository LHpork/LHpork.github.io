// The headset: eyes, hands and the picture for both eyes at once. The camera is never turned or shaken by the game; only turning on purpose turns the room.
import { IN } from './core.js';
const SHARP = [.85, 1, 1.2, 1.3], EDGES = [1, .67, .34, .2], SAMPLES = 4, DIARY = 'outbreak9.headset';
/** What happened the last time somebody went into VR. It is kept in this browser and goes nowhere; if there was no picture, the start page shows it. */
export const diary = { now: null, last: (() => { try { return JSON.parse(localStorage.getItem(DIARY)); } catch { return null; } })(),
  begin(o) { this.now = { step: 'asked for VR', frames: 0, dark: 0, pictures: 0, troubles: [], ...o }; this.keep(); }, step(t) { if (this.now && !this.now.ended) { this.now.step = t; this.keep(); } }, trouble(e) { const t = String(e?.message || e).replace(/\s+/g, ' ').slice(0, 160); console.warn('VR: ' + t); if (this.now && this.now.troubles.length < 4 && !this.now.troubles.includes(t)) { this.now.troubles.push(t); this.keep(); } },
  keep() { try { localStorage.setItem(DIARY, JSON.stringify(this.now)); } catch { /* then not */ } }, tell(d) { return `${d.step}, ${d.frames} frames, ${d.dark} dark, ${d.pictures} pictures, ${d.place || '-'}, ${d.way || '-'}, ${d.card || '-'}${d.troubles.length ? ', ' + d.troubles.join(' / ') : ''}`; } };
/** The inverse of where the player's room stands in the game, as a matrix a browser uses. */
const home = (x, y, z, yaw, m) => { const c = Math.cos(yaw), s = Math.sin(yaw); m.set([c, 0, s, 0, 0, 1, 0, 0, -s, 0, c, 0, -(c * x - s * z), -y, -(s * x + c * z), 1]); return m; };
export const times = (a, b, o = new Float32Array(16)) => { for (let c = 0; c < 4; c++) for (let r = 0; r < 4; r++) o[c * 4 + r] = a[r] * b[c * 4] + a[4 + r] * b[c * 4 + 1] + a[8 + r] * b[c * 4 + 2] + a[12 + r] * b[c * 4 + 3]; return o; };

export class Headset {
  constructor(gl, core) { this.gl = gl; this.core = core; this.session = null; this.held = [false, false, false, false]; this.level = 0; this.slow = this.count = 0; this.back = new Float32Array(16); const q = new URLSearchParams(location.search); this.mayBoth = q.get('both') === '1'; }
  /** Both eyes at once is quicker, but needs parts of a headset's browser that this game has not been tried with on a real one. So it has to be asked for: ?both=1 */
  get wants() { return { requiredFeatures: ['local-floor'], optionalFeatures: this.mayBoth ? ['layers'] : [] }; }
  static async there() { try { return !!navigator.xr && await navigator.xr.isSessionSupported('immersive-vr'); } catch { return false; } }

  /** Draws the place once, all around, where nobody sees it. The graphics card takes everything in at its first use, which can last seconds, and in the headset that would be seconds of grey. */
  warm(cheap) {
    const gl = this.gl, { f, out: o } = this.core, S = 128, store = (format, some) => { const b = gl.createRenderbuffer(); gl.bindRenderbuffer(gl.RENDERBUFFER, b); gl.renderbufferStorageMultisample(gl.RENDERBUFFER, some, format, S, S); return b; }, frame = () => { const t = gl.createFramebuffer(); gl.bindFramebuffer(gl.FRAMEBUFFER, t); return t; }, hang = (at, b) => gl.framebufferRenderbuffer(gl.FRAMEBUFFER, at, gl.RENDERBUFFER, b);
    const color = store(gl.RGBA8, 4), depth = store(gl.DEPTH_COMPONENT24, 4), plain = store(gl.RGBA8, 0), many = frame(); hang(gl.COLOR_ATTACHMENT0, color); hang(gl.DEPTH_ATTACHMENT, depth); const one = frame(); hang(gl.COLOR_ATTACHMENT0, plain); const n = .03, far = 120, project = new Float32Array([1, 0, 0, 0, 0, 1, 0, 0, 0, 0, (far + n) / (n - far), -1, 0, 0, 2 * far * n / (n - far), 0]);
    this.picture.warming = true; try { for (let k = 0; k < 4; k++) { const view = home(f[o + 55], f[o + 56], -f[o + 57], k * Math.PI / 2, new Float32Array(16)); gl.bindFramebuffer(gl.FRAMEBUFFER, many); gl.viewport(0, 0, S, S); this.picture.draw([{ project, view }], false, cheap); } gl.bindFramebuffer(gl.READ_FRAMEBUFFER, many); gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, one); gl.blitFramebuffer(0, 0, S, S, 0, 0, S, S, gl.COLOR_BUFFER_BIT, gl.NEAREST); gl.bindFramebuffer(gl.FRAMEBUFFER, one); gl.readPixels(0, 0, 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, new Uint8Array(4)); }
    finally { this.picture.warming = false; gl.bindFramebuffer(gl.FRAMEBUFFER, null); gl.deleteFramebuffer(many); gl.deleteFramebuffer(one); for (const b of [color, depth, plain]) gl.deleteRenderbuffer(b); }
  }

  async enter(session, step, ended) {
    const gl = this.gl; this.session = session; this.step = step; this.wrong = this.dull = 0; session.addEventListener('end', () => { this.session = null; this.layer = this.binding = null; const d = diary.now; if (d) { d.ended = true; diary.keep(); } ended(d); }); diary.step('the headset said yes'); await gl.makeXRCompatible(); this.space = await session.requestReferenceSpace('local-floor'); this.space.addEventListener('reset', () => this.core.game.Restart()); this.level = 0; this.#layer(this.core.f[this.core.out + 64] ?? 1); this.last = 0; diary.step('waiting for the first frame'); session.requestAnimationFrame((t, f) => this.#frame(t, f));
  }
  leave() { this.session?.end(); }

  /** Both eyes into two layers of one picture, if the headset can do that; otherwise one after the other. */
  #layer(quality) {
    const gl = this.gl, s = this.session, scale = SHARP[quality] * [1, .9, .8][this.level]; this.quality = quality; this.both = false; this.layer = null; const ext = this.mayBoth && s.enabledFeatures?.includes?.('layers') !== false && globalThis.XRWebGLBinding && (gl.getExtension('OCULUS_multiview') || gl.getExtension('OVR_multiview2'));
    if (ext) try { this.binding ??= new XRWebGLBinding(s, gl); this.layer = this.binding.createProjectionLayer({ textureType: 'texture-array', colorFormat: gl.RGBA8, depthFormat: 0, scaleFactor: scale }); this.ext = ext; this.both = true; this.trust = 3; diary.now.way = 'both eyes at once'; this.target ??= gl.createFramebuffer(); this.#edges(); s.updateRenderState({ layers: [this.layer], depthNear: .03, depthFar: 120 }); return; } catch (e) { diary.trouble(e); }
    this.#plain(scale);
  }
  #plain(scale) { this.both = false; this.mayBoth = false; diary.now.way = 'one eye after the other'; this.layer = new XRWebGLLayer(this.session, this.gl, { antialias: true, alpha: false, depth: true, stencil: false, framebufferScaleFactor: scale }); this.#edges(); this.session.updateRenderState({ baseLayer: this.layer, depthNear: .03, depthFar: 120 }); }
  #edges() { try { this.layer.fixedFoveation = Math.min(1, EDGES[this.quality] + this.level * .33); } catch { /* not every headset simplifies the edges */ } }

  #hold(k, v) { return this.held[k] = v > (this.held[k] ? .35 : .55); }
  #read(pose, frame) {
    const v = [], put = (p) => { const a = p.transform.position, q = p.transform.orientation; v.push(a.x, a.y, -a.z, -q.x, -q.y, q.z, q.w); }; put(pose); const head = v.slice(), hands = [null, null], keys = new Array(15).fill(0); this.pads = [null, null];
    for (const s of this.session.inputSources) { const h = s.handedness === 'left' ? 0 : s.handedness === 'right' ? 1 : -1; if (h < 0 || !s.gripSpace) continue; const at = frame.getPose(s.gripSpace, this.space), aim = frame.getPose(s.targetRaySpace, this.space); if (!at) continue; const p = at.transform.position, q = (aim || at).transform.orientation; hands[h] = [p.x, p.y, -p.z, -q.x, -q.y, q.z, q.w]; const g = s.gamepad; if (!g) continue; this.pads[h] = g; const b = (k) => g.buttons[k]?.value || (g.buttons[k]?.pressed ? 1 : 0), o = h * 7; keys[o] = +this.#hold(h * 2, b(1)); keys[o + 1] = +this.#hold(h * 2 + 1, b(0)); keys[o + 2] = b(4) > .5; keys[o + 3] = b(5) > .5; keys[o + 4] = b(3) > .5; keys[o + 5] = g.axes[2] ?? 0; keys[o + 6] = -(g.axes[3] ?? 0); if (b(6) > .5) keys[14] = 1; }
    // a hand that is out of sight hangs beside the body
    const yaw = Math.atan2(2 * (head[3] * head[5] + head[6] * head[4]), 1 - 2 * (head[3] * head[3] + head[4] * head[4])), c = Math.cos(yaw), n = Math.sin(yaw); for (let h = 0; h < 2; h++) if (!hands[h]) { const x = h ? .25 : -.25, z = .25; hands[h] = [head[0] + c * x + n * z, head[1] - .45, head[2] - n * x + c * z, 0, Math.sin(yaw / 2), 0, Math.cos(yaw / 2)]; }
    this.core.set(IN.desk, 0, ...v, ...hands[0], ...hands[1], ...keys);
  }

  #frame(t, frame) {
    const s = this.session, d = diary.now; if (!s) return; s.requestAnimationFrame((a, b) => this.#frame(a, b)); if (++d.frames === 1) diary.step('waiting to be seen'); const pose = frame.getViewerPose(this.space); if (!pose) return; if (d.step === 'waiting to be seen') diary.step('showing the dark'); if (d.dark >= 3 && d.step === 'showing the dark') diary.step('drawing the first picture');
    try { const lit = this.#show(t, frame, pose); this.wrong = 0; if (!lit) d.dark++; else if (++d.pictures === 1 || d.pictures === 100) diary.step(d.pictures === 1 ? 'first picture' : 'playing'); if (!(t - this.wrote < 4000)) { this.wrote = t; d.at = Date.now(); d.place = this.core.name(this.core.f[this.core.out + 70]); diary.keep(); } } catch (e) { this.#failed(e); }
  }
  /** A picture could not be drawn. The other way of drawing may work; if nothing does, nobody is left standing in the grey. */
  #failed(e) { diary.trouble(e); this.wrong++; if (this.both || this.wrong === 5) try { this.#plain(SHARP[0]); } catch (x) { diary.trouble(x); } if (this.wrong > 40) { this.gaveUp = true; this.leave(); } }
  #show(t, frame, pose) {
    const s = this.session, dt = this.last ? Math.min(.1, (t - this.last) / 1000) : 1 / 72; this.last = t; this.#read(pose, frame); this.step(dt); const { f, out: o } = this.core, gl = this.gl; if (gl.isContextLost()) throw new Error('the graphics card has stopped'); const layer = this.layer; this.#adapt(f, o, dt); const cheap = this.quality === 0;
    if (layer !== this.layer) return false;      // a new layer counts from the next frame on
    home(f[o + 51], f[o + 52], -f[o + 53], -f[o + 54], this.back); const eyes = pose.views.slice(0, 2).map((v) => ({ v, project: v.projectionMatrix, view: times(v.transform.inverse.matrix, this.back) }));
    // The first frames are only dark: they cannot fail, and with them the headset leaves its own grey room. Programs that are still being built must not hold it up either.
    const ready = diary.now.dark >= 3 && (this.picture.ready(this.both, cheap) || ++this.dull > 900);
    if (this.both) { if (this.#arrays(pose.views)) { if (ready) this.picture.draw(eyes, true, cheap); else this.#dark(); gl.invalidateFramebuffer(gl.DRAW_FRAMEBUFFER, [gl.DEPTH_ATTACHMENT]); } if (this.trust > 0 && this.both) { this.trust--; const e = gl.getError(); if (e) { diary.trouble('both eyes at once: error ' + e); this.#plain(SHARP[this.quality]); } } }
    else { gl.bindFramebuffer(gl.FRAMEBUFFER, this.layer.framebuffer); if (!ready) this.#dark(); else { gl.enable(gl.SCISSOR_TEST); for (const e of eyes) { const w = this.layer.getViewport(e.v); e.begin = () => { gl.viewport(w.x, w.y, w.width, w.height); gl.scissor(w.x, w.y, w.width, w.height); }; } try { this.picture.draw(eyes, false, cheap); } finally { gl.disable(gl.SCISSOR_TEST); } } }
    if (diary.now.pictures < 3) { const e = gl.getError(); if (e) diary.trouble('error ' + e + ' in picture ' + diary.now.pictures); } this.#shake(); return ready;
  }
  #dark() { const gl = this.gl; gl.clearColor(.01, .03, .03, 1); gl.colorMask(true, true, true, true); gl.clear(gl.COLOR_BUFFER_BIT); }
  #arrays(views) {
    const gl = this.gl, a = this.binding.getViewSubImage(this.layer, views[0]), w = a.viewport, x = this.ext, T = gl.DRAW_FRAMEBUFFER; gl.bindFramebuffer(T, this.target); if (!this.depth || this.size !== a.textureWidth + 'x' + a.textureHeight) { if (this.depth) gl.deleteTexture(this.depth); this.size = a.textureWidth + 'x' + a.textureHeight; this.depth = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D_ARRAY, this.depth); gl.texStorage3D(gl.TEXTURE_2D_ARRAY, 1, gl.DEPTH_COMPONENT24, a.textureWidth, a.textureHeight, 2); }
    const hang = (point, tex) => x.framebufferTextureMultisampleMultiviewOVR ? x.framebufferTextureMultisampleMultiviewOVR(T, point, tex, 0, SAMPLES, 0, 2) : x.framebufferTextureMultiviewOVR(T, point, tex, 0, 0, 2); hang(gl.COLOR_ATTACHMENT0, a.colorTexture); hang(gl.DEPTH_ATTACHMENT, this.depth); if (this.trust > 0 && gl.checkFramebufferStatus(T) !== gl.FRAMEBUFFER_COMPLETE) { diary.trouble('both eyes at once: the picture is not complete'); this.#plain(SHARP[this.quality]); return false; } gl.viewport(w.x, w.y, w.width, w.height); return true;
  }

  /** What the player has chosen, and what the headset can keep up with: sharpness gives way before the picture stutters. */
  #adapt(f, o, dt) {
    const s = this.session, quality = f[o + 64], rate = f[o + 65]; if (rate !== this.rate) { this.rate = rate; const l = s.supportedFrameRates; if (l?.length && s.updateTargetFrameRate) s.updateTargetFrameRate([...l].reduce((a, b) => Math.abs(b - rate) < Math.abs(a - rate) ? b : a)).catch(() => {}); } if (quality !== this.quality) { this.level = 0; this.#layer(quality); }
    if (!f[o + 66] || f[o + 6] > .5) { this.slow = this.count = 0; return; } this.count++; if (dt > 1.45 / (s.frameRate || rate || 72)) this.slow++; if (this.count < 360) return; if (this.slow > 60 && this.level < 2) { this.level++; this.#layer(this.quality); } this.slow = this.count = 0;
  }
  #shake() { const { f, i } = this.core; let a = this.core.part(7); for (let n = i[a++]; n > 0; n--, a += 3) for (const h of [0, 1]) if (f[a] !== 1 - h) this.pads?.[h]?.hapticActuators?.[0]?.pulse?.(Math.min(1, f[a + 1]), Math.max(10, f[a + 2] * 1000)); }
}
