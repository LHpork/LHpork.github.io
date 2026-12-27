// The game itself: Outbreak.Simulation, the same C# that the Unity project runs, compiled to WebAssembly (Tools/Web). Everything here is about the two
// pieces of memory that both sides share; Tools/Web/Browser.cs writes and reads them in the same order.
export const IN = { dt: 0, desk: 1, head: 2, hands: 9, keys: 23, deskKeys: 40, mail: 60, speech: 61, mic: 62, micRate: 63, micData: 64, deskMore: 8300 };

export async function load(progress) {
  const { dotnet } = await import('../_framework/dotnet.js'), rt = await dotnet.withModuleConfig({ onDownloadResourceProgress: (n, all) => progress?.(n, all) }).withConfig({ maxParallelDownloads: 8 }).create();
  const all = await rt.getAssemblyExports('outbreak'), game = all.Outbreak.Web.Browser; return new Core(rt, game);
}

class Core {
  constructor(rt, game) { this.rt = rt; this.game = game; const a = [0, 1, 2, 3].map((i) => game.Address(i)); this.out = a[0] >> 2; this.in = a[1] >> 2; this.mailIn = a[2]; this.mailOut = a[3]; this.names = []; this.post = []; this.mic = null; this.#views(); }
  /** The memory may have grown, and moved, since last time. */
  #views() { const f = this.rt.localHeapViewF32(); if (this.heap !== f.buffer) { this.heap = f.buffer; this.f = f; this.i = this.rt.localHeapViewI32(); this.u8 = this.rt.localHeapViewU8(); } }
  name(k) { return this.names[k] ??= this.game.Name(k); }
  set(at, ...v) { this.#views(); for (let k = 0; k < v.length; k++) this.f[this.in + at + k] = +v[k]; }

  /** One step. Packets that have arrived go in, packets to be sent come out through carry(line, peer, bytes). */
  frame(dt, speech, carry) {
    this.steps = (this.steps || 0) + 1;
    this.#views(); let at = this.mailIn; const end = at + (1 << 20); for (const p of this.post) { const n = p.data.byteLength; if (at + 12 + n + 4 > end) break; this.i[at >> 2] = p.line; this.i[(at >> 2) + 1] = p.peer; this.i[(at >> 2) + 2] = n; this.u8.set(p.data, at + 12); at += 12 + ((n + 3) & ~3); } this.post.length = 0;
    const o = this.in; this.f[o + IN.dt] = dt; this.f[o + IN.mail] = at - this.mailIn; this.f[o + IN.speech] = speech; const m = this.mic; let n = 0; if (m) { while (m.length && n + m[0].length <= 8192) { this.f.set(m[0], o + IN.micData + n); n += m.shift().length; } } this.f[o + IN.mic] = n; this.f[o + IN.micRate] = m ? 16000 : 0;
    this.last(this.game.Frame(), carry);
  }
  /** Hands on the packets that the game has written down. */
  last(out, carry) {
    this.#views(); for (let a = this.mailOut, e = a + out; a < e;) { const k = a >> 2, len = this.i[k + 2]; carry(this.i[k], this.i[k + 1], this.u8.slice(a + 12, a + 12 + len)); a += 12 + ((len + 3) & ~3); }
  }
  /** Where a part of the picture begins, as an index into f and i. */
  part(k) { return this.out + this.i[this.out + 80 + k]; }
}
