// Passes what the game wants to be seen on to the graphics card: rooms, things, bodies, smoke and screens, in the same order as the Unity side
// (Assets/OUTBREAK/Scripts/Engine/Rendering/Picture.cs). Nothing here decides what is to be seen.
import { build, MANY, programs } from './look.js';
import { get, shape, each, picture, unpack, mesh, drop } from './files.js';
const BODIES = ['subject', 'stalker', 'howler', 'brute', 'spore'], ALWAYS = -2;

export class Picture {
  constructor(gl, core) {
    this.gl = gl; this.core = core; this.batch = { model: new Float32Array(MANY * 16), was: new Float32Array(MANY * 16), cube: new Float32Array(MANY * 18), own: new Float32Array(MANY * 3), place: new Float32Array(MANY * 12) }; this.both = null; this.cheap = false; this.sets = new Map(); this.things = new Map(); this.rooms = []; this.bodies = []; this.slabs = new Map(); this.level = ''; this.aniso = gl.getExtension('EXT_texture_filter_anisotropic'); this.astc = gl.getExtension('WEBGL_compressed_texture_astc'); gl.getExtension('KHR_parallel_shader_compile'); gl.getExtension('OES_texture_float_linear');
    this.view = [new Float32Array(16), new Float32Array(16)]; this.eye = new Float32Array(6); this.project = new Float32Array(32); this.views = new Float32Array(32); this.m = new Float32Array(16); this.planes = []; this.counted = { calls: 0, triangles: 0 };
    this.quads = gl.createBuffer(); const q = new Uint16Array(16383 * 6); for (let i = 0; i < 16383; i++) q.set([0, 1, 2, 0, 2, 3].map((k) => k + i * 4), i * 6); gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, this.quads); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, q, gl.STATIC_DRAW); gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, null);
    this.smoke = this.#loose(28, [[0, 3, gl.FLOAT, false, 0], [1, 2, gl.FLOAT, false, 12], [2, 4, gl.UNSIGNED_BYTE, true, 20], [3, 1, gl.FLOAT, false, 24]]); this.beams = this.#slab(); this.spells = this.#slab(); this.beamData = new ArrayBuffer(8 * 40); this.#pane(); this.#bowl(); gl.pixelStorei(gl.UNPACK_ALIGNMENT, 1);
  }

  // ---- what stays the same everywhere

  async start() {
    const gl = this.gl; await Promise.all([
      this.#sheets('env_albedo', 16, 1024).then((t) => { this.albedo = t; }), this.#sheets('env_surface', 16, 1024).then((t) => { this.surface = t; }),
      this.#flat('Look/decals.png', true).then((t) => { this.decals = t; }), this.#flat('Look/puffs.png', true).then((t) => { this.puffs = t; }), this.#flat('Look/letters.png', false).then((t) => { this.letters = t; }),
      each(BODIES, 5, (n, i) => this.body(n, i))]);
  }
  /** Fetches a body. Gives back its file. */
  async body(n, i) { const [b, A, B] = await Promise.all([get(`Bodies/${n}.bytes`), this.#flat(`Bodies/${n}_a.png`, true), this.#flat(`Bodies/${n}_b.png`, true)]); this.bodies[i] = { ...mesh(this.gl, b, true), A, B }; return b; }
  #finish(kind, t, o) { const gl = this.gl; if (o.mips === true) gl.generateMipmap(kind); gl.texParameteri(kind, gl.TEXTURE_MIN_FILTER, o.mips ? gl.LINEAR_MIPMAP_LINEAR : gl.LINEAR); gl.texParameteri(kind, gl.TEXTURE_MAG_FILTER, gl.LINEAR); const w = o.wrap ? gl.REPEAT : gl.CLAMP_TO_EDGE; gl.texParameteri(kind, gl.TEXTURE_WRAP_S, w); gl.texParameteri(kind, gl.TEXTURE_WRAP_T, w); if (o.mips && this.aniso) gl.texParameterf(kind, this.aniso.TEXTURE_MAX_ANISOTROPY_EXT, o.sharp || 4); gl.bindTexture(kind, null); return t; }
  async #flat(path, mips) { return this.#plain(await picture(path), mips); }
  #plain(im, mips) { const gl = this.gl, t = gl.createTexture(), K = gl.TEXTURE_2D; gl.bindTexture(K, t); gl.texStorage2D(K, mips ? 1 + Math.floor(Math.log2(Math.max(im.width, im.height))) : 1, gl.RGBA8, im.width, im.height); gl.texSubImage2D(K, 0, 0, 0, gl.RGBA, gl.UNSIGNED_BYTE, im); im.close(); return this.#finish(K, t, { mips }); }
  /** A row of tiles becomes the layers of one texture. */
  async #row(path, layers, size, o) { return this.#layers(await picture(path), layers, size, o); }
  async #layers(im, layers, size, o, rest) {
    const gl = this.gl, t = gl.createTexture(), K = gl.TEXTURE_2D_ARRAY, bit = rest ? 256 : size; gl.bindTexture(K, t); gl.texStorage3D(K, o.mips ? 1 + Math.log2(size) : 1, gl.RGBA8, size, size, layers);
    for (let k = 0; k < layers; k++) for (let y = 0; y < size; y += bit) { gl.bindTexture(K, t); gl.pixelStorei(gl.UNPACK_SKIP_PIXELS, k * size); gl.pixelStorei(gl.UNPACK_SKIP_ROWS, y); gl.texSubImage3D(K, 0, 0, y, k, size, bit, 1, gl.RGBA, gl.UNSIGNED_BYTE, im); gl.pixelStorei(gl.UNPACK_SKIP_PIXELS, 0); gl.pixelStorei(gl.UNPACK_SKIP_ROWS, 0); if (rest) await rest(); }
    im.close(); gl.bindTexture(K, t); return this.#finish(K, t, o);
  }
  #sheets(name, layers, size) { return this.#row(`Look/${name}.jpg`, layers, size, { mips: true, wrap: true, sharp: 8 }); }

  #loose(stride, layout) { const gl = this.gl, vao = gl.createVertexArray(), points = gl.createBuffer(); gl.bindVertexArray(vao); gl.bindBuffer(gl.ARRAY_BUFFER, points); for (const [i, n, type, normal, at] of layout) { gl.enableVertexAttribArray(i); gl.vertexAttribPointer(i, n, type, normal, stride, at); } gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, this.quads); gl.bindVertexArray(null); return { vao, points, size: 0, count: 0 }; }
  #slab() { const gl = this.gl; return this.#loose(40, [[0, 3, gl.FLOAT, false, 0], [1, 2, gl.FLOAT, false, 12], [2, 4, gl.FLOAT, false, 20], [3, 4, gl.UNSIGNED_BYTE, true, 36]]); }
  #fill(l, data) { const gl = this.gl; gl.bindBuffer(gl.ARRAY_BUFFER, l.points); if (data.byteLength > l.size) gl.bufferData(gl.ARRAY_BUFFER, l.size = Math.max(4096, 2 ** Math.ceil(Math.log2(data.byteLength))), gl.DYNAMIC_DRAW); gl.bufferSubData(gl.ARRAY_BUFFER, 0, data); }
  #shape(points, order) { const gl = this.gl, vao = gl.createVertexArray(); gl.bindVertexArray(vao); gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array(points), gl.STATIC_DRAW); gl.enableVertexAttribArray(0); gl.vertexAttribPointer(0, 3, gl.FLOAT, false, 0, 0); gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new Uint16Array(order), gl.STATIC_DRAW); gl.bindVertexArray(null); return { vao, count: order.length, type: gl.UNSIGNED_SHORT }; }
  #pane() { this.pane = this.#shape([-.5, -.5, 0, .5, -.5, 0, .5, .5, 0, -.5, .5, 0], [0, 2, 1, 0, 3, 2]); }
  /** A ball around the head, to be looked at from inside. */
  #bowl() { const A = 24, B = 12, v = [], t = []; for (let i = 0; i <= B; i++) for (let k = 0; k <= A; k++) { const u = Math.PI * i / B, w = 2 * Math.PI * k / A; v.push(Math.sin(u) * Math.cos(w) * .4, Math.sin(u) * Math.sin(w) * .4, Math.cos(u) * .4); } for (let i = 0; i < B; i++) for (let k = 0; k < A; k++) { const a = i * (A + 1) + k; t.push(a, a + 1, a + A + 1, a + 1, a + A + 2, a + A + 1); } this.bowl = this.#shape(v, t); }

  // ---- a place

  /** Puts a place onto the graphics card, without showing it. how.slow: a little at a time, so that the picture does not stand still meanwhile. It may be hurried while it runs. */
  async build(id, plan, files, how) {
    const gl = this.gl, info = JSON.parse(new TextDecoder().decode(files.info)), pages = info.pages || 1, all = pages * 2 + plan.rooms.length; let since = performance.now(), done = 0; const rest = () => how.slow && performance.now() - since > 5 ? new Promise((r) => setTimeout(() => { since = performance.now(); r(); }, 4)) : null, b = { id, pages, probes: files.probes, info: files.info, rooms: [], light: [] };
    b.light.push(await this.#layers(await unpack(files.light), pages * 2, 2048, {}, rest)); done = pages * 2; how.tell?.(done / all); for (const f of [files.mains, files.emergency]) { b.light.push(this.#plain(await unpack(f), false)); await rest(); }
    for (let k = 0; k < plan.rooms.length; k++) { const [solid, marks] = files.rooms[k]; b.rooms.push({ ...plan.rooms[k], eye: info.rooms[k].eye, solid: solid && mesh(gl, solid), marks: marks && mesh(gl, marks) }); how.tell?.(++done / all); await rest(); }
    await each(plan.things, 8, (n) => this.thing(n, true)); return b;
  }
  /** Shows a place that has been built. */
  enter(b) { [this.light, this.mains, this.emergency] = b.light; this.pages = b.pages; this.rooms = b.rooms; this.level = b.id; }
  forget(b) { const gl = this.gl; for (const r of b.rooms) { drop(gl, r.solid); drop(gl, r.marks); } for (const t of b.light) gl.deleteTexture(t); }
  thing(name, wait) {
    let t = this.things.get(name); if (!t) { t = { mesh: null, marks: null }; this.things.set(name, t); t.coming = Promise.all([shape('Things/' + name), shape(`Things/${name}_d`)]).then(([a, b]) => { t.mesh = a && mesh(this.gl, a); t.marks = b && mesh(this.gl, b); t.coming = null; if (!t.mesh && !t.marks) console.warn('There is no mesh for ' + name); }); } return wait ? t.coming : t;
  }
  /** All programs for one way of drawing. They are built side by side, so that nothing stands still while somebody plays. */
  prepare(both, cheap, fine) { const k = (both ? 2 : 0) + (cheap ? 1 : 0) + (fine ? 4 : 0); let s = this.sets.get(k); if (!s) { s = {}; for (const n of Object.keys(programs)) if (fine || n !== 'smear') s[n] = build(this.gl, n, { both, cheap, fine }); this.sets.set(k, s); } return s; }
  ready(both, cheap, fine) { return Object.values(this.prepare(both, cheap, fine)).every((p) => p.ready(false)); }

  // ---- what only a desk gets: a floor that mirrors what stands on it, and a smear behind what moves by itself

  #stage(w, h) {
    let s = this.scene; if (s && s.w === w && s.h === h) return s; const gl = this.gl; if (s) { for (const t of s.textures) gl.deleteTexture(t); for (const r of s.buffers) gl.deleteRenderbuffer(r); for (const b of [s.many, s.one, s.two, s.mirror]) gl.deleteFramebuffer(b); }
    s = this.scene = { w, h, textures: [], buffers: [], mw: Math.max(1, w >> 1), mh: Math.max(1, h >> 1) }; const n = Math.min(4, gl.getParameter(gl.MAX_SAMPLES));
    const texture = (x, y, mips) => { const t = gl.createTexture(); s.textures.push(t); gl.activeTexture(gl.TEXTURE10); gl.bindTexture(gl.TEXTURE_2D, t); gl.texStorage2D(gl.TEXTURE_2D, mips ? 5 : 1, gl.RGBA8, x, y); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, mips ? gl.LINEAR_MIPMAP_LINEAR : gl.LINEAR); for (const k of [gl.TEXTURE_WRAP_S, gl.TEXTURE_WRAP_T]) gl.texParameteri(gl.TEXTURE_2D, k, gl.CLAMP_TO_EDGE); return t; }, buffer = (kind, at, many, x, y) => { const r = gl.createRenderbuffer(); s.buffers.push(r); gl.bindRenderbuffer(gl.RENDERBUFFER, r); if (many) gl.renderbufferStorageMultisample(gl.RENDERBUFFER, n, kind, x, y); else gl.renderbufferStorage(gl.RENDERBUFFER, kind, x, y); gl.framebufferRenderbuffer(gl.FRAMEBUFFER, at, gl.RENDERBUFFER, r); }, frame = () => { const b = gl.createFramebuffer(); gl.bindFramebuffer(gl.FRAMEBUFFER, b); return b; }, onto = (t) => gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, t, 0);
    s.many = frame(); buffer(gl.RGBA8, gl.COLOR_ATTACHMENT0, true, w, h); buffer(gl.RGBA8, gl.COLOR_ATTACHMENT1, true, w, h); buffer(gl.DEPTH_COMPONENT24, gl.DEPTH_ATTACHMENT, true, w, h); s.good = gl.checkFramebufferStatus(gl.FRAMEBUFFER) === gl.FRAMEBUFFER_COMPLETE; s.one = frame(); onto(s.colour = texture(w, h)); s.two = frame(); onto(s.moved = texture(w, h)); s.mirror = frame(); onto(s.mirrored = texture(s.mw, s.mh, true)); buffer(gl.DEPTH_COMPONENT24, gl.DEPTH_ATTACHMENT, false, s.mw, s.mh); s.nothing = texture(1, 1); gl.bindFramebuffer(gl.FRAMEBUFFER, null); return s;
  }
  /** Whether this card can do it at all. */
  get able() { const gl = this.gl; return this.can ??= gl.getParameter(gl.MAX_VERTEX_UNIFORM_VECTORS) >= 512 && gl.getParameter(gl.MAX_TEXTURE_IMAGE_UNITS) >= 13; }
  #fine(e, f, o) {
    const gl = this.gl, core = this.core, i = core.i, w = gl.drawingBufferWidth, h = gl.drawingBufferHeight, s = this.#stage(w, h); if (!s.good) { this.can = false; return false; } const on = this.rooms.length && (f[o + 6] < .999 || this.warming), E = this.eye; this.planes = [this.#look(e, 0)]; const room = this.rooms.find((r) => E[0] > r.min[0] && E[0] < r.max[0] && E[1] > r.min[1] && E[1] < r.max[1] && E[2] > r.min[2] && E[2] < r.max[2]), floor = room ? room.min[1] : 0; s.mirrors = false; s.floor = floor; gl.colorMask(true, true, true, true); gl.depthMask(true);
    if (on && room) {
      const m = this.views, was = m.slice(0, 16), eye = E[1], planes = this.planes; for (let r = 0; r < 4; r++) { m[12 + r] += 2 * floor * m[4 + r]; m[4 + r] = -m[4 + r]; } E[1] = 2 * floor - eye; this.planes = [this.#edges(0)]; this.serial = (this.serial || 0) + 1; this.now = null; s.raw = true; gl.bindFramebuffer(gl.FRAMEBUFFER, s.mirror); gl.viewport(0, 0, s.mw, s.mh); gl.clearColor(0, 0, 0, 1); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT); this.#all(core, f, i, o, true);
      s.raw = false; m.set(was); E[1] = eye; this.planes = planes; gl.activeTexture(gl.TEXTURE10); gl.bindTexture(gl.TEXTURE_2D, s.mirrored); gl.generateMipmap(gl.TEXTURE_2D); s.mirrors = true;
    }
    this.serial = (this.serial || 0) + 1; this.now = null; gl.bindFramebuffer(gl.FRAMEBUFFER, s.many); gl.drawBuffers([gl.COLOR_ATTACHMENT0, gl.COLOR_ATTACHMENT1]); gl.viewport(0, 0, w, h); gl.clearBufferfv(gl.COLOR, 0, [0, 0, 0, 1]); gl.clearBufferfv(gl.COLOR, 1, [128 / 255, 128 / 255, 0, 1]); gl.clearBufferfv(gl.DEPTH, 0, [1]); if (on) this.#all(core, f, i, o);
    for (const [k, b] of [[gl.COLOR_ATTACHMENT0, s.one], [gl.COLOR_ATTACHMENT1, s.two]]) { gl.bindFramebuffer(gl.READ_FRAMEBUFFER, s.many); gl.readBuffer(k); gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, b); gl.blitFramebuffer(0, 0, w, h, 0, 0, w, h, gl.COLOR_BUFFER_BIT, gl.NEAREST); } gl.bindFramebuffer(gl.FRAMEBUFFER, null); e.begin?.(); gl.depthMask(true); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
    const u = this.#use('smear'); gl.disable(gl.DEPTH_TEST); gl.disable(gl.BLEND); gl.disable(gl.CULL_FACE); gl.activeTexture(gl.TEXTURE11); gl.bindTexture(gl.TEXTURE_2D, s.colour); gl.activeTexture(gl.TEXTURE12); gl.bindTexture(gl.TEXTURE_2D, s.moved); gl.uniform1i(u.uPicture, 11); gl.uniform1i(u.uMoved, 12); gl.uniform1f(u.uShutter, .65); gl.bindVertexArray(this.none ||= gl.createVertexArray()); gl.drawArrays(gl.TRIANGLES, 0, 3); this.viewWas = this.views.slice(0, 16); const t = this.stood; this.stood = this.stands || new Map(); this.stands = t || new Map(); this.stands.clear(); return true;
  }
  /** Where this was in the last picture: the one of its name that stood nearest. Whatever is new has not moved. */
  #before(name, x, y, z, now) { const l = this.stood?.get(name); let best = null, near = .81; if (l) for (const q of l) { const d = (q.x - x) ** 2 + (q.y - y) ** 2 + (q.z - z) ** 2; if (d < near) { near = d; best = q; } } let a = this.stands.get(name); if (!a) this.stands.set(name, a = []); a.push({ x, y, z, now: now.slice() }); return best ? best.now : now; }

  // ---- one frame

  #use(name) { const p = this.set[name]; if (this.now === p) return p.at; const gl = this.gl; this.now = p; gl.useProgram(p.p); const u = p.at; if (p.frame === this.serial) return u; p.frame = this.serial;
    const n = this.both ? 2 : 1; if (u.uView) gl.uniformMatrix4fv(u.uView, false, this.views, 0, 16 * n); if (u.uEye) gl.uniform3fv(u.uEye, this.eye, 0, 3 * n); if (u.uProject) gl.uniformMatrix4fv(u.uProject, false, this.project, 0, 16 * n);
    const f = this.core.f, o = this.core.out; if (u.uTime) gl.uniform1f(u.uTime, f[o]); if (u.uFog) gl.uniform1f(u.uFog, f[o + 1]); if (u.uExposure) gl.uniform1f(u.uExposure, f[o + 2]); if (u.uFogColor) gl.uniform3f(u.uFogColor, f[o + 3], f[o + 4], f[o + 5]); if (u.uLamps) { gl.uniform1i(u.uLamps, f[o + 8]); gl.uniform4fv(u.uLamp, f, o + 9, 24); gl.uniform3fv(u.uLampColor, f, o + 33, 18); } if (u.uShades) { const a = this.core.part(9), i = this.core.i, n = i[a], b = a + 1 + n * 8, m = i[b]; gl.uniform1i(u.uShades, m); if (m) { gl.uniform4fv(u.uShadeAt, f, b + 1, m * 4); gl.uniform4fv(u.uShadeTo, f, b + 1 + m * 4, m * 4); } if (u.uSpots) { gl.uniform1i(u.uSpots, n); if (n) { gl.uniform4fv(u.uSpotAt, f, a + 1, n * 4); gl.uniform4fv(u.uSpotIs, f, a + 1 + n * 4, n * 4); } } } if (u.uPages) gl.uniform1f(u.uPages, this.pages); if (this.isFine) { const s = this.scene; if (u.uMirrored) gl.uniform4f(u.uMirrored, s.w, s.h, s.floor, s.mirrors ? 1 : 0); if (u.uRaw) gl.uniform1f(u.uRaw, s.raw ? 1 : 0); if (u.uViewWas) gl.uniformMatrix4fv(u.uViewWas, false, this.viewWas || this.views.subarray(0, 16)); }
    if (!p.bound) { p.bound = true; ['uAlbedo', 'uSurface', 'uLight', 'uMains', 'uEmergency', 'uDecals', 'uA', 'uB', 'uPuffs', 'uLetters', 'uMirror'].forEach((k, i) => { if (u[k]) gl.uniform1i(u[k], i); }); } return u; }
  #textures() { const gl = this.gl, b = (i, kind, t) => { gl.activeTexture(gl.TEXTURE0 + i); gl.bindTexture(kind, t); }; b(0, gl.TEXTURE_2D_ARRAY, this.albedo); b(1, gl.TEXTURE_2D_ARRAY, this.surface); b(2, gl.TEXTURE_2D_ARRAY, this.light); b(3, gl.TEXTURE_2D, this.mains); b(4, gl.TEXTURE_2D, this.emergency); b(5, gl.TEXTURE_2D, this.decals); b(8, gl.TEXTURE_2D, this.puffs); b(9, gl.TEXTURE_2D, this.letters); }
  #draw(m, count = m.count, n = 1) { const gl = this.gl; gl.bindVertexArray(m.vao); if (n > 1) gl.drawElementsInstanced(gl.TRIANGLES, count, m.type || gl.UNSIGNED_SHORT, 0, n); else gl.drawElements(gl.TRIANGLES, count, m.type || gl.UNSIGNED_SHORT, 0); this.counted.calls++; this.counted.triangles += count / 3 * n; }
  #room(u, k, power) { const r = this.rooms[k] || this.rooms[0], gl = this.gl; if (u.last === k && u.lastPower === power && u.frame === this.serial) return; u.last = k; u.lastPower = power; u.frame = this.serial; gl.uniform3fv(u.uRoomMin, r.min); gl.uniform3fv(u.uRoomMax, r.max); gl.uniform3fv(u.uRoomEye, r.eye); gl.uniform1f(u.uRoom, k); gl.uniform1f(u.uPower, power); }
  #sees(x, y, z, r) { for (const p of this.planes) { let out = false; for (let k = 0; k < p.length; k += 4) if (p[k] * x + p[k + 1] * y + p[k + 2] * z + p[k + 3] < -r) { out = true; break; } if (!out) return true; } return false; }
  #frame(p, q, s) { const m = this.m, f = this.core.f, x = f[q], y = f[q + 1], z = f[q + 2], w = f[q + 3], a = s < 0 ? 1 : f[s], b = s < 0 ? 1 : f[s + 1], c = s < 0 ? 1 : f[s + 2]; m[0] = (1 - 2 * (y * y + z * z)) * a; m[1] = 2 * (x * y + z * w) * a; m[2] = 2 * (x * z - y * w) * a; m[4] = 2 * (x * y - z * w) * b; m[5] = (1 - 2 * (x * x + z * z)) * b; m[6] = 2 * (y * z + x * w) * b; m[8] = 2 * (x * z + y * w) * c; m[9] = 2 * (y * z - x * w) * c; m[10] = (1 - 2 * (x * x + y * y)) * c; m[12] = f[p]; m[13] = f[p + 1]; m[14] = f[p + 2]; m[15] = 1; return m; }

  /** eyes: [{ project, view }], the matrices as a browser has them. both: into the two layers of one picture at once. */
  draw(eyes, both, cheap, fine = false) {
    const gl = this.gl, core = this.core, f = core.f, i = core.i, o = core.out; this.counted.calls = this.counted.triangles = 0; this.set = this.prepare(both, cheap, fine); this.isFine = fine; for (const p of Object.values(this.set)) p.ready(true); this.fresh(eyes.length); this.planes = eyes.map((e, k) => this.#look(e, k)); const passes = both ? [0] : eyes.map((_, k) => k); this.both = both; this.smokeIn = this.spellsIn = false; if (fine) { this.stands ||= new Map(); if (this.#fine(eyes[0], f, o)) { this.#veil(f, o); this.#over(f, i); } gl.bindVertexArray(null); return; }
    for (const k of passes) { this.serial = (this.serial || 0) + 1; this.now = null; if (!both) { this.#look(eyes[k], 0); eyes[k].begin?.(); } gl.clearColor(0, 0, 0, 1); gl.depthMask(true); gl.colorMask(true, true, true, true); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT); if (this.rooms.length && (f[o + 6] < .999 || this.warming)) this.#all(core, f, i, o); this.#veil(f, o); this.#over(f, i); }
    gl.bindVertexArray(null);
  }
  #look(e, k) {      // view and projection, turned round because the game's space is left handed
    const p = e.project, v = e.view, m = this.views, at = k * 16; for (let c = 0; c < 4; c++) for (let r = 0; r < 4; r++) { let s = 0; for (let j = 0; j < 4; j++) s += p[j * 4 + r] * v[c * 4 + j]; m[at + c * 4 + r] = c === 2 ? -s : s; } this.project.set(p, at); this.eye[k * 3] = -(v[0] * v[12] + v[1] * v[13] + v[2] * v[14]); this.eye[k * 3 + 1] = -(v[4] * v[12] + v[5] * v[13] + v[6] * v[14]); this.eye[k * 3 + 2] = v[8] * v[12] + v[9] * v[13] + v[10] * v[14];
    return this.#edges(at);
  }
  #edges(at) {
    const m = this.views, q = new Float32Array(20), row = (r, c) => m[at + c * 4 + r]; [[0, 1], [0, -1], [1, 1], [1, -1], [2, 1]].forEach(([r, s], n) => { const a = [0, 1, 2, 3].map((c) => row(3, c) + s * row(r, c)), l = Math.hypot(a[0], a[1], a[2]) || 1; for (let c = 0; c < 4; c++) q[n * 4 + c] = a[c] / l; }); return q;
  }
  #all(core, f, i, o, mirror = false) {
    const gl = this.gl; this.#textures(); if (this.isFine) { gl.activeTexture(gl.TEXTURE10); gl.bindTexture(gl.TEXTURE_2D, mirror ? this.scene.nothing : this.scene.mirrored); } gl.enable(gl.DEPTH_TEST); gl.depthFunc(gl.LEQUAL); gl.enable(gl.CULL_FACE); gl.frontFace(mirror ? gl.CCW : gl.CW); gl.cullFace(gl.BACK); gl.disable(gl.BLEND); const E = this.eye, power = core.part(0) + 1, near = [];
    for (let k = 0; k < this.rooms.length; k++) { const r = this.rooms[k]; if (!f[power + k * 2]) continue; const m = r.solid || r.marks; if (!m || !this.#sees(m.x, m.y, m.z, m.r)) continue; const d = Math.max(r.min[0] - E[0], E[0] - r.max[0], 0) + Math.max(r.min[1] - E[1], E[1] - r.max[1], 0) + Math.max(r.min[2] - E[2], E[2] - r.max[2], 0); near.push([d, k]); } near.sort((a, b) => a[0] - b[0]);
    const lamp = (k) => f[power + Math.max(0, k) * 2 + 1]; let u; const parts = core.part(1), count = i[parts], P = 33; const thing = (a) => core.name(i[a]);
    // bodies first: they are near, and they hide much
    let a = core.part(2); const bodies = i[a++]; for (let k = 0; k < bodies; k++, a += 21 + 5 * 3 + 8 + 5 + 40 + 480 + 3) if (!mirror || !i[a + 1]) this.#body(a, f, i, lamp, mirror);
    const later = [], kinds = new Map(); for (let k = 0; k < count; k++) { const at = parts + 1 + k * P, name = thing(at); if (name === 'glass') { later.push(at); continue; } const t = this.thing(name), m = t.mesh || t.marks; if (!m) continue; const w = this.#frame(at + 2, at + 5, at + 9), s = Math.max(f[at + 9], f[at + 10], f[at + 11]), x = w[0] * m.x + w[4] * m.y + w[8] * m.z + w[12], y = w[1] * m.x + w[5] * m.y + w[9] * m.z + w[13], z = w[2] * m.x + w[6] * m.y + w[10] * m.z + w[14]; if (!this.#sees(x, y, z, m.r * s)) continue; let g = kinds.get(name); if (!g) kinds.set(name, g = { t, all: [] }); g.all.push(at); }
    if (kinds.size) { u = this.#use('thing'); for (const [name, { t, all }] of kinds) if (t.mesh) this.#many(u, t.mesh, all, f, i, lamp, name, mirror); }
    for (const [, k] of near) { const r = this.rooms[k]; if (!r.solid) continue; u = this.#use('facility'); this.#room(u, k, lamp(k)); this.#draw(r.solid); }
    if (mirror) return; if (this.isFine) gl.drawBuffers([gl.COLOR_ATTACHMENT0, gl.NONE]);
    gl.enable(gl.BLEND); gl.blendFuncSeparate(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA, gl.ZERO, gl.ONE); gl.depthMask(false); gl.enable(gl.POLYGON_OFFSET_FILL); gl.polygonOffset(-1, -1);
    for (const [, k] of near) { const r = this.rooms[k]; if (!r.marks) continue; u = this.#use('marks'); this.#room(u, k, lamp(k)); this.#draw(r.marks); }
    for (const { t, all } of kinds.values()) if (t.marks) this.#many(this.#use('thingMarks'), t.marks, all, f, i, lamp);
    gl.disable(gl.POLYGON_OFFSET_FILL); gl.disable(gl.CULL_FACE); const panes = later; panes.sort((p, q) => this.#far(q, f) - this.#far(p, f)); for (const at of panes) { u = this.#use('glass'); this.#thing(u, at, f, i, lamp); gl.uniformMatrix4fv(u.uModel, false, this.#frame(at + 2, at + 5, at + 9)); gl.uniform3f(u.uSize, f[at + 9], f[at + 10], f[at + 11]); this.#draw(this.pane); }
    const smoke = core.part(3), puffs = i[smoke]; if (puffs) { if (!this.smokeIn) { this.smokeIn = true; this.#fill(this.smoke, core.u8.subarray(i[smoke + 1], i[smoke + 1] + puffs * 112)); } u = this.#use('puff'); gl.blendFuncSeparate(gl.ONE, gl.ONE_MINUS_SRC_ALPHA, gl.ZERO, gl.ONE); this.#draw(this.smoke, puffs * 6); gl.blendFuncSeparate(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA, gl.ZERO, gl.ONE); }
    const spells = i[smoke + 2]; if (spells) { if (!this.spellsIn) { this.spellsIn = true; this.#fill(this.spells, core.u8.subarray(i[smoke + 3], i[smoke + 3] + spells * 160)); } u = this.#use('magic'); gl.blendFuncSeparate(gl.ONE, gl.ONE_MINUS_SRC_ALPHA, gl.ZERO, gl.ONE); this.#draw(this.spells, spells * 6); gl.blendFuncSeparate(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA, gl.ZERO, gl.ONE); }
    this.#panels(core, f, i, o);
  }
  #far(at, f) { return Math.hypot(f[at + 2] - this.eye[0], f[at + 3] - this.eye[1], f[at + 4] - this.eye[2]); }
  /** Things of one kind, as many in one go as the programs take. all: where each stands in the list. */
  #many(u, m, all, f, i, lamp, name, mirror) {
    const gl = this.gl, b = this.batch; for (let from = 0; from < all.length; from += MANY) {
      const n = Math.min(MANY, all.length - from); for (let j = 0; j < n; j++) {
        const at = all[from + j], k = Math.max(0, i[at + 1]), r = this.rooms[k] || this.rooms[0], w = this.#frame(at + 2, at + 5, at + 9), p = j * 12; b.model.set(w, j * 16); b.cube.set(f.subarray(at + 15, at + 33), j * 18); b.own.set(f.subarray(at + 12, at + 15), j * 3);
        b.place.set(r.min, p); b.place[p + 3] = k; b.place.set(r.max, p + 4); b.place[p + 7] = lamp(k); b.place.set(r.eye, p + 8); if (u.uModelsWas) b.was.set(mirror ? w : this.#before(name, w[12], w[13], w[14], w), j * 16);
      }
      gl.uniformMatrix4fv(u.uModels, false, b.model, 0, n * 16); if (u.uModelsWas) gl.uniformMatrix4fv(u.uModelsWas, false, b.was, 0, n * 16); gl.uniform3fv(u.uCube, b.cube, 0, n * 18); if (u.uOwn) gl.uniform3fv(u.uOwn, b.own, 0, n * 3); gl.uniform4fv(u.uPlace, b.place, 0, n * 12); this.#draw(m, m.count, n);
    }
  }
  #thing(u, at, f, i, lamp) { const gl = this.gl, k = Math.max(0, i[at + 1]); this.#room(u, k, lamp(k)); gl.uniform3fv(u.uCube, f, at + 15, 18); if (u.uOwn) gl.uniform3fv(u.uOwn, f, at + 12, 3); }
  #body(a, f, i, lamp, mirror) {
    const kind = i[a], b = this.bodies[kind], gl = this.gl; if (!b || !this.#sees(f[a + 3], f[a + 4], f[a + 5], kind === 6 ? 20 : kind === 3 || kind === 5 || kind > 6 ? 4 : 1.9)) return; const u = this.#use('figure'), k = Math.max(0, i[a + 2]); this.#room(u, k, lamp(k)); gl.uniform3fv(u.uCube, f, a + 6, 18); let p = a + 24; for (const n of ['uSuit', 'uTrim', 'uGlow', 'uGloveL', 'uGloveR']) { gl.uniform3fv(u[n], f, p, 3); p += 3; } gl.uniform4fv(u.uFace, f, p, 4); gl.uniform4fv(u.uFace2, f, p + 4, 4); p += 8; for (const n of ['uPulse', 'uInfected', 'uPattern', 'uFlash', 'uSolid']) gl.uniform1f(u[n], f[p++]); gl.uniform4fv(u.uInner, f, p, 4); gl.uniform4fv(u.uSmear, f, p + 4, 4); gl.uniform4fv(u.uWound, f, p + 8, 32); p += 40; gl.uniform4fv(u.uBone, f, p, 480); if (u.uBoneWas) { const now = f.subarray(p, p + 480); gl.uniform4fv(u.uBoneWas, mirror || i[a + 1] ? now : this.#before('body' + kind, f[a + 3], f[a + 4], f[a + 5], now)); } gl.uniform1f(u.uMask, kind === 0 ? 1 : 0);
    gl.activeTexture(gl.TEXTURE6); gl.bindTexture(gl.TEXTURE_2D, b.A); gl.activeTexture(gl.TEXTURE7); gl.bindTexture(gl.TEXTURE_2D, b.B); this.#draw(b, i[a + 1] ? b.arms : b.count);
  }
  /** The drawings on the screens that have changed. Has to be done once for every step of the game, whether or not it is drawn. */
  fresh() { if (this.taken === this.core.steps) return; this.taken = this.core.steps; const { f, i, u8 } = this.core; let a = this.core.part(4), n = i[a++]; this.shown = []; for (; n > 0; n--) { const name = i[a], count = i[a + 10], fresh = i[a + 11]; let s = this.slabs.get(name); if (!s) this.slabs.set(name, s = this.#slab()); if (fresh) { this.#fill(s, u8.subarray((a + 12) * 4, (a + 12 + count * 10) * 4)); s.count = count; } this.shown.push([a, s]); a += 12 + (fresh ? count * 10 : 0); } }
  #panels(core, f, i) {
    const gl = this.gl; let u; this.shown.sort((p, q) => this.#far(q[0], f) - this.#far(p[0], f)); for (const [a, s] of this.shown) { if (!s.count || i[a + 1] === 2) continue; u = this.#use('panel'); gl.uniformMatrix4fv(u.uModel, false, this.#frame(a + 2, a + 5, -1)); gl.uniform1f(u.uBright, f[a + 9]); this.#draw(s, s.count / 4 * 6); }
    // The two rays: ribbons that always turn their flat side to the eye.
    const at = core.part(5), v = new Float32Array(this.beamData), c = new Uint32Array(this.beamData), E = this.eye; let any = false; for (let h = 0; h < 2; h++) {
      const q = at + h * 7, on = f[q] > .5; any ||= on; const A = [f[q + 1], f[q + 2], f[q + 3]], B = [f[q + 4], f[q + 5], f[q + 6]], unit = (x) => { const l = Math.hypot(...x) || 1; return x.map((y) => y / l); }, cross = (x, y) => [x[1] * y[2] - x[2] * y[1], x[2] * y[0] - x[0] * y[2], x[0] * y[1] - x[1] * y[0]], wide = unit(cross(unit(B.map((x, k) => x - A[k])), unit(A.map((x, k) => x - E[k])))).map((x) => x * (on ? .0014 : 0));
      for (let k = 0; k < 4; k++) { const p = (h * 4 + k) * 10, e = k >= 2 ? B : A, s = k === 1 || k === 2 ? 1 : -1; v[p] = e[0] + wide[0] * s; v[p + 1] = e[1] + wide[1] * s; v[p + 2] = e[2] + wide[2] * s; v[p + 3] = s; v[p + 4] = k >= 2 ? 100 : -100; v[p + 5] = 1; v[p + 6] = 100; v[p + 7] = 0; v[p + 8] = 1; c[p + 9] = (k >= 2 ? 0xBF6FE6F4 : 0x0D6FE6F4) >>> 0; }
    } if (!any) return; this.#fill(this.beams, new Uint8Array(this.beamData)); u = this.#use('panel'); this.m.fill(0); this.m[0] = this.m[5] = this.m[10] = this.m[15] = 1; gl.uniformMatrix4fv(u.uModel, false, this.m); gl.uniform1f(u.uBright, 1); this.#draw(this.beams, 12);
  }
  /** What can be read even in the dark. */
  #over(f, i) {
    const gl = this.gl; for (const [a, s] of this.shown) { if (!s.count || i[a + 1] !== 2) continue; const u = this.#use('panel'); gl.activeTexture(gl.TEXTURE9); gl.bindTexture(gl.TEXTURE_2D, this.letters); gl.disable(gl.CULL_FACE); gl.disable(gl.DEPTH_TEST); gl.depthMask(false); gl.enable(gl.BLEND); gl.blendFuncSeparate(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA, gl.ZERO, gl.ONE); gl.uniformMatrix4fv(u.uModel, false, this.#frame(a + 2, a + 5, -1)); gl.uniform1f(u.uBright, f[a + 9]); this.#draw(s, s.count / 4 * 6); gl.enable(gl.DEPTH_TEST); }
  }
  #veil(f, o) { const gl = this.gl, dark = f[o + 6], hurt = f[o + 75], edge = f[o + 7]; if (dark <= .004 && edge <= .01 && hurt <= .01) return; const u = this.#use('veil'); gl.disable(gl.CULL_FACE); gl.disable(gl.DEPTH_TEST); gl.depthMask(false); gl.enable(gl.BLEND); gl.blendFuncSeparate(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA, gl.ZERO, gl.ONE); gl.uniform1f(u.uDark, dark); gl.uniform1f(u.uHurt, hurt); gl.uniform1f(u.uEdge, edge > .01 ? Math.cos((62 - 36 * edge) * Math.PI / 180) : -2); this.#draw(this.bowl); gl.enable(gl.DEPTH_TEST); }
}
