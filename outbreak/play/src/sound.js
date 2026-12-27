// Hands what the game wants to be heard to the ears (ears.worklet.js), fetches the recordings, and passes the player's own voice on while others are
// there. Speech is never kept: it goes from the microphone into packets, and from packets into the ears.
import { get, each } from './files.js';
export class Sound {
  constructor(core) { this.core = core; this.state = new Map(); this.time = 0; this.heard = null; this.wanted = false; /** Short sounds that were not here in time: too late is worse than not at all. */ this.missed = new Set(); }
  /** Has to be called from a click. */
  async start() { const c = this.context = new AudioContext({ sampleRate: 48000, latencyHint: 'interactive' }); c.resume(); await c.audioWorklet.addModule(new URL('ears.worklet.js', import.meta.url)); this.ears = new AudioWorkletNode(c, 'ears', { numberOfInputs: 0, outputChannelCount: [2] }); this.ears.port.onmessage = (e) => { this.heard = e.data; }; this.ears.connect(c.destination); this.last = c.currentTime; }
  /** Everything short is fetched in the background at once; long pieces of music when they are first needed, because they take much room. */
  async stock(bank) { const list = bank.trim().split('\n').slice(1).map((l) => l.trim().split(' ')).filter((f) => f.length > 4).map((f) => ({ name: f[0], seconds: +f[3], kind: f[1] })); this.long = new Map(list.map((c) => [c.name, c.seconds])); await each(list.filter((c) => c.seconds < 14).sort((a, b) => a.seconds - b.seconds), 6, (c) => this.fetch(c.name)); }
  async fetch(name) { const s = this.state.get(name); if (s) return; this.state.set(name, 'coming'); try { const b = await get(`Sound/${name}.ogg`); const d = await this.context.decodeAudioData(b), data = []; for (let k = 0; k < Math.min(2, d.numberOfChannels); k++) { const x = d.getChannelData(k), y = new Int16Array(x.length); for (let q = 0; q < y.length; q++) y[q] = Math.max(-1, Math.min(1, x[q])) * 32767; data.push(y); } this.ears.port.postMessage({ clip: name, data: { ...data, rate: d.sampleRate } }, data.map((x) => x.buffer)); this.state.set(name, 'here'); } catch (e) { console.warn('sound', name, e.message); this.state.set(name, 'none'); } }

  /** How many samples of speech the ears will need until the next frame. */
  get due() { if (!this.context || this.context.state !== 'running') return 0; const n = Math.round((this.context.currentTime - this.last) * 48000); if (n <= 0) return 0; this.last += n / 48000; if (n > 8000) return 0; return n; }
  follow() {
    if (!this.ears) return; const { core } = this, { f, i, out: o } = core, voices = [], speech = []; let a = core.part(6); for (let n = i[a++]; n > 0; n--, a += 13) { const clip = core.name(i[a + 1]); if (this.missed.has(i[a])) continue; if (this.state.get(clip) !== 'here') { this.fetch(clip); if (f[a + 2] < .5) this.missed.add(i[a]); continue; } voices.push({ id: i[a], clip, loop: f[a + 2] > .5, offset: f[a + 3], pitch: f[a + 4], x: f[a + 5], y: f[a + 6], z: f[a + 7], gain: f[a + 8], muffle: f[a + 9], wet: f[a + 10], flat: f[a + 11] > .5 }); }
    a = core.part(8); for (let n = i[a++]; n > 0; n--) { const len = i[a + 1]; speech.push({ id: i[a], x: f[a + 2], y: f[a + 3], z: f[a + 4], gain: f[a + 5], muffle: f[a + 6], wet: f[a + 7], flat: f[a + 8] > .5, pcm: f.slice(a + 9, a + 9 + len) }); a += 9 + len; }
    this.ears.port.postMessage({ echo: f[o + 62], under: f[o + 63] > .5, voices, speech });
  }
  pause(on) { if (on) this.context?.suspend(); else { this.context?.resume(); this.last = this.context?.currentTime || 0; } }

  /** The microphone is open only while the player allows it in the settings and somebody else is there to talk to. */
  async microphone(on) {
    if (on === this.wanted) return; this.wanted = on; if (!on) { this.core.mic = null; this.tape?.getTracks().forEach((t) => t.stop()); this.mouth?.close(); this.tape = this.mouth = null; return; }
    try { const tape = await navigator.mediaDevices.getUserMedia({ audio: { echoCancellation: true, noiseSuppression: true, autoGainControl: true, channelCount: 1 } }); if (!this.wanted) { tape.getTracks().forEach((t) => t.stop()); return; } this.tape = tape; const c = this.mouth = new AudioContext({ sampleRate: 16000 }); await c.audioWorklet.addModule(URL.createObjectURL(new Blob(["registerProcessor('mouth', class extends AudioWorkletProcessor { constructor() { super(); this.b = new Float32Array(320); this.n = 0; } process([[x]]) { if (x) for (const v of x) { this.b[this.n++] = v; if (this.n === 320) { this.port.postMessage(this.b); this.n = 0; } } return true; } });"], { type: 'text/javascript' })));
      const n = new AudioWorkletNode(c, 'mouth', { numberOfOutputs: 0 }), pieces = this.core.mic = []; n.port.onmessage = (e) => { if (pieces.length < 25) pieces.push(e.data); }; c.createMediaStreamSource(tape).connect(n); } catch (e) { console.info('No microphone: ' + e.message); this.core.mic = null; }
  }
}
