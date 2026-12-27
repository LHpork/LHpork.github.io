// Fetches what the art and audio tools have made. The files are the ones Unity uses, straight out of Assets/OUTBREAK/Resources.
export const ROOT = new URL('../../Assets/OUTBREAK/Resources/', import.meta.url).href; const counted = { done: 0, all: 0, tell: null };
export const watch = (tell) => { counted.done = counted.all = 0; counted.tell = tell; };

/** A file, or null if there is none. Tries again if the line was cut. */
export async function get(path, how = 'arrayBuffer', base = ROOT) {
  counted.all++; for (let k = 0; ; k++) try { const r = await fetch(base + path); if (r.status === 404) { counted.done++; return null; } if (!r.ok) throw new Error(path + ': ' + r.status); const d = await r[how](); counted.done++; counted.tell?.(counted.done / Math.max(1, counted.all)); return d; } catch (e) { if (k > 3) throw e; await new Promise((f) => setTimeout(f, 400 << k)); }
}
let have = null;
/** A mesh, or null if there is none by that name (Tools/Web/build.sh writes the list). */
export async function shape(path) { have ??= fetch(new URL('../have.json', import.meta.url)).then((r) => r.json()).then((l) => new Set(l)); return (await have).has(path) ? get(path + '.bytes') : null; }
/** Runs through a list, a few at a time. */
export async function each(list, some, f) { let k = 0; await Promise.all(Array.from({ length: Math.min(some, list.length) }, async () => { while (k < list.length) { const i = k++; await f(list[i], i); } })); }

/** Every file of a place, still packed. tell(part) hears how much of it is there. plan: what Browser.Place says of it. */
export async function place(id, plan, tell) {
  const at = `Levels/${id}/`, out = { rooms: plan.rooms.map(() => [null, null]) }, need = async (name, how) => { const d = await get(at + name, how); if (!d) throw new Error(at + name + ' is missing'); return d; }, jobs = [
    async () => { out.probes = await need('probes.bytes'); }, async () => { out.info = await need('info.json'); }, async () => { out.light = await need('light.png', 'blob'); }, async () => { out.mains = await need('reflect_mains.png', 'blob'); }, async () => { out.emergency = await need('reflect_emergency.png', 'blob'); },
    ...plan.rooms.flatMap((r, i) => ['', '_d'].map((end, k) => async () => { out.rooms[i][k] = await shape(at + r.name + end); }))]; let done = 0; await each(jobs, 10, async (job) => { await job(); tell?.(++done / jobs.length); }); return out;
}

/** A picture as numbers: nothing about its colours is changed, and its lowest row comes first, as Unity has it. */
export async function picture(path) { const b = await get(path, 'blob'); if (!b) throw new Error(path + ' is missing'); return unpack(b); }
export function unpack(b) { return createImageBitmap(b, { imageOrientation: 'flipY', premultiplyAlpha: 'none', colorSpaceConversion: 'none' }); }

/** A mesh or a body as the art tools write it (Tools/Art/kit.py, figure.py). The numbers go to the graphics card as they are. */
export function mesh(gl, b, figure) {
  const d = new DataView(b), magic = d.getUint32(0, true); if (magic !== (figure ? 0x3146424F : 0x314D424F)) throw new Error('not a mesh'); const wide = !figure && d.getUint16(6, true) & 1, n = d.getUint32(figure ? 4 : 8, true), m = d.getUint32(figure ? 8 : 12, true), S = figure ? 32 : 36, o = figure ? 44 : 40, box = figure ? 20 : 16; if (!m) return null;
  const vao = gl.createVertexArray(), points = gl.createBuffer(), order = gl.createBuffer(); gl.bindVertexArray(vao); gl.bindBuffer(gl.ARRAY_BUFFER, points); gl.bufferData(gl.ARRAY_BUFFER, new Uint8Array(b, o, n * S), gl.STATIC_DRAW); gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, order); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new Uint8Array(b, o + n * S, m * (wide ? 4 : 2)), gl.STATIC_DRAW);
  const f = (i, size, type, normal, at) => { gl.enableVertexAttribArray(i); gl.vertexAttribPointer(i, size, type, normal, S, at); }; f(0, 3, gl.FLOAT, false, 0); f(1, 3, gl.BYTE, true, 12); f(2, 4, gl.BYTE, true, 16);
  if (figure) { f(3, 2, gl.UNSIGNED_SHORT, true, 20); gl.enableVertexAttribArray(4); gl.vertexAttribIPointer(4, 4, gl.UNSIGNED_BYTE, S, 24); f(5, 4, gl.UNSIGNED_BYTE, true, 28); } else { f(3, 4, gl.UNSIGNED_BYTE, true, 20); f(4, 4, gl.HALF_FLOAT, false, 24); f(5, 2, gl.UNSIGNED_SHORT, true, 32); } gl.bindVertexArray(null);
  const v = [0, 1, 2, 3, 4, 5].map((k) => d.getFloat32(box + k * 4, true)); return { vao, points, order, count: m, arms: figure ? d.getUint32(16, true) : 0, type: wide ? gl.UNSIGNED_INT : gl.UNSIGNED_SHORT, x: (v[0] + v[3]) / 2, y: (v[1] + v[4]) / 2, z: (v[2] + v[5]) / 2, r: Math.hypot(v[3] - v[0], v[4] - v[1], v[5] - v[2]) / 2 };
}
export const drop = (gl, m) => { if (!m) return; gl.deleteVertexArray(m.vao); gl.deleteBuffer(m.points); gl.deleteBuffer(m.order); };
