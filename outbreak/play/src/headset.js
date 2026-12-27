// The headset: eyes, hands and the picture for both eyes at once. The camera is never turned or shaken by the game; only turning on purpose turns the room.
import { IN } from './core.js';
const SHARP = [.85, 1, 1.2], EDGES = [1, .67, .34], SAMPLES = 4;
/** The inverse of where the player's room stands in the game, as a matrix a browser uses. */
const home = (x, y, z, yaw, m) => { const c = Math.cos(yaw), s = Math.sin(yaw); m.set([c, 0, s, 0, 0, 1, 0, 0, -s, 0, c, 0, -(c * x - s * z), -y, -(s * x + c * z), 1]); return m; };
export const times = (a, b, o = new Float32Array(16)) => { for (let c = 0; c < 4; c++) for (let r = 0; r < 4; r++) o[c * 4 + r] = a[r] * b[c * 4] + a[4 + r] * b[c * 4 + 1] + a[8 + r] * b[c * 4 + 2] + a[12 + r] * b[c * 4 + 3]; return o; };

export class Headset {
  constructor(gl, core) { this.gl = gl; this.core = core; this.session = null; this.held = [false, false, false, false]; this.level = 0; this.slow = this.count = 0; this.back = new Float32Array(16); const q = new URLSearchParams(location.search); this.mayBoth = q.get('both') !== '0'; }
  static async there() { try { return !!navigator.xr && await navigator.xr.isSessionSupported('immersive-vr'); } catch { return false; } }

  async enter(session, step, ended) {
    const gl = this.gl; await gl.makeXRCompatible(); this.session = session; this.step = step; session.addEventListener('end', () => { this.session = null; this.layer = this.binding = null; ended(); }); this.space = await session.requestReferenceSpace('local-floor'); this.space.addEventListener('reset', () => this.core.game.Restart()); this.quality = -1; this.level = 0; this.#layer(1); this.last = 0; session.requestAnimationFrame((t, f) => this.#frame(t, f));
  }
  leave() { this.session?.end(); }

  /** Both eyes into two layers of one picture, if the headset can do that; otherwise one after the other. */
  #layer(quality) {
    const gl = this.gl, s = this.session, scale = SHARP[quality] * [1, .9, .8][this.level]; this.quality = quality; this.both = false; this.layer = null; const ext = this.mayBoth && s.enabledFeatures?.includes?.('layers') !== false && globalThis.XRWebGLBinding && (gl.getExtension('OCULUS_multiview') || gl.getExtension('OVR_multiview2'));
    if (ext) try { this.binding ??= new XRWebGLBinding(s, gl); this.layer = this.binding.createProjectionLayer({ textureType: 'texture-array', colorFormat: gl.RGBA8, depthFormat: 0, scaleFactor: scale }); this.ext = ext; this.both = true; this.trust = 3; this.target ??= gl.createFramebuffer(); this.#edges(); s.updateRenderState({ layers: [this.layer], depthNear: .03, depthFar: 120 }); return; } catch (e) { console.info('One eye after the other: ' + e.message); }
    this.#plain(scale);
  }
  #plain(scale) { this.both = false; this.mayBoth = false; this.layer = new XRWebGLLayer(this.session, this.gl, { antialias: true, alpha: false, depth: true, stencil: false, framebufferScaleFactor: scale }); this.#edges(); this.session.updateRenderState({ baseLayer: this.layer, depthNear: .03, depthFar: 120 }); }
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
    const s = this.session; if (!s) return; s.requestAnimationFrame((a, b) => this.#frame(a, b)); const dt = this.last ? Math.min(.1, (t - this.last) / 1000) : 1 / 72; this.last = t; const pose = frame.getViewerPose(this.space); if (!pose) return; this.#read(pose, frame); this.step(dt); const { f, out: o } = this.core; this.#adapt(f, o, dt);
    home(f[o + 51], f[o + 52], -f[o + 53], -f[o + 54], this.back); const eyes = pose.views.slice(0, 2).map((v) => ({ v, project: v.projectionMatrix, view: times(v.transform.inverse.matrix, this.back) })), gl = this.gl;
    if (this.both) { if (this.#arrays(pose.views)) { this.picture.draw(eyes, true, this.quality === 0); gl.invalidateFramebuffer(gl.DRAW_FRAMEBUFFER, [gl.DEPTH_ATTACHMENT]); } if (this.trust > 0 && this.both) { this.trust--; const e = gl.getError(); if (e) { console.info('Both eyes at once does not work here: ' + e); this.#plain(SHARP[this.quality]); } } }
    else { gl.bindFramebuffer(gl.FRAMEBUFFER, this.layer.framebuffer); gl.enable(gl.SCISSOR_TEST); for (const e of eyes) { const w = this.layer.getViewport(e.v); e.begin = () => { gl.viewport(w.x, w.y, w.width, w.height); gl.scissor(w.x, w.y, w.width, w.height); }; } this.picture.draw(eyes, false, this.quality === 0); gl.disable(gl.SCISSOR_TEST); }
    this.#shake();
  }
  #arrays(views) {
    const gl = this.gl, a = this.binding.getViewSubImage(this.layer, views[0]), w = a.viewport, x = this.ext, T = gl.DRAW_FRAMEBUFFER; gl.bindFramebuffer(T, this.target); if (!this.depth || this.size !== a.textureWidth + 'x' + a.textureHeight) { if (this.depth) gl.deleteTexture(this.depth); this.size = a.textureWidth + 'x' + a.textureHeight; this.depth = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D_ARRAY, this.depth); gl.texStorage3D(gl.TEXTURE_2D_ARRAY, 1, gl.DEPTH_COMPONENT24, a.textureWidth, a.textureHeight, 2); }
    const hang = (point, tex) => x.framebufferTextureMultisampleMultiviewOVR ? x.framebufferTextureMultisampleMultiviewOVR(T, point, tex, 0, SAMPLES, 0, 2) : x.framebufferTextureMultiviewOVR(T, point, tex, 0, 0, 2); hang(gl.COLOR_ATTACHMENT0, a.colorTexture); hang(gl.DEPTH_ATTACHMENT, this.depth); if (this.trust > 0 && gl.checkFramebufferStatus(T) !== gl.FRAMEBUFFER_COMPLETE) { console.info('Both eyes at once does not work here.'); this.#plain(SHARP[this.quality]); return false; } gl.viewport(w.x, w.y, w.width, w.height); return true;
  }

  /** What the player has chosen, and what the headset can keep up with: sharpness gives way before the picture stutters. */
  #adapt(f, o, dt) {
    const s = this.session, quality = f[o + 64], rate = f[o + 65]; if (rate !== this.rate) { this.rate = rate; const l = s.supportedFrameRates; if (l?.length && s.updateTargetFrameRate) s.updateTargetFrameRate([...l].reduce((a, b) => Math.abs(b - rate) < Math.abs(a - rate) ? b : a)).catch(() => {}); } if (quality !== this.quality) { this.level = 0; this.#layer(quality); }
    if (!f[o + 66] || f[o + 6] > .5) { this.slow = this.count = 0; return; } this.count++; if (dt > 1.45 / (s.frameRate || rate || 72)) this.slow++; if (this.count < 360) return; if (this.slow > 60 && this.level < 2) { this.level++; this.#layer(this.quality); } this.slow = this.count = 0;
  }
  #shake() { const { f, i } = this.core; let a = this.core.part(7); for (let n = i[a++]; n > 0; n--, a += 3) for (const h of [0, 1]) if (f[a] !== 1 - h) this.pads?.[h]?.hapticActuators?.[0]?.pulse?.(Math.min(1, f[a + 1]), Math.max(10, f[a + 2] * 1000)); }
}
