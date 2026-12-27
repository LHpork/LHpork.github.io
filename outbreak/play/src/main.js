// OUTBREAK in a browser. Loads the game, shows the way in, and then runs it: input, one step, picture, sound, packets.
import { load } from './core.js';
import { get, shape, watch } from './files.js';
import { Picture } from './picture.js';
import { Sound } from './sound.js';
import { Headset } from './headset.js';
import { Desk } from './desk.js';
import { Net } from './net.js';
const $ = (id) => document.getElementById(id), VERSION = 4, KEPT = 'outbreak9.', BODIES = ['subject', 'stalker', 'howler', 'brute', 'spore'], q = new URLSearchParams(location.search), page = { ready: false, playing: false };

const kept = (name) => { try { const t = localStorage.getItem(KEPT + name); return t && Uint8Array.from(atob(t), (c) => c.charCodeAt(0)); } catch { return null; } };
const keep = (name, b) => { if (!b) return; let s = ''; for (let k = 0; k < b.length; k += 4096) s += String.fromCharCode(...b.subarray(k, k + 4096)); try { localStorage.setItem(KEPT + name, btoa(s)); } catch (e) { console.warn('The career could not be saved: ' + e.message); } };
const say = (t, k) => { $('say').textContent = t; if (k !== undefined) $('bar').style.setProperty('--k', k); }, trouble = (t) => { $('wrong').textContent = t; $('wrong').hidden = false; };

class Outbreak {
  async load() {
    const canvas = $('view'), gl = this.gl = canvas.getContext('webgl2', { antialias: true, alpha: false, depth: true, stencil: false, powerPreference: 'high-performance', xrCompatible: true }); if (!gl) throw new Error('This browser cannot show 3D pictures (WebGL 2).'); canvas.addEventListener('webglcontextlost', (e) => { e.preventDefault(); trouble('The graphics card has stopped. Reload the page to go on.'); this.headset?.leave(); });
    let game = 0, files = 0; const show = () => say('Opening the facility…', .06 + .5 * game + .34 * files); watch((k) => { files = Math.max(files, k); show(); }); const core = this.core = await load((n, all) => { game = n / Math.max(all, 1); show(); }), g = this.game = core.game, picture = this.picture = new Picture(gl, core); picture.prepare(false, false);
    await Promise.all([picture.start(), ...BODIES.map((n) => get(`Bodies/${n}.bytes`).then((b) => g.Put('Bodies/' + n, new Uint8Array(b)))), get('Look/letters.txt').then((b) => g.Put('letters', new Uint8Array(b))), get('Sound/bank.txt').then((b) => { g.Put('bank', new Uint8Array(b)); this.bank = new TextDecoder().decode(b); })]);
    for (const n of ['profile.sav', 'settings.sav']) { const b = kept(n); if (b) g.Put(n, b); } g.Start(); this.sound = new Sound(core); this.net = new Net(core, VERSION, () => g.Me()); this.desk = new Desk(gl, core); this.headset = new Headset(gl, core); this.headset.picture = picture; this.steps = 0; say('Lighting the containment block…', .92); await this.#enter(this.#level()); watch(null); say('Ready.', 1); this.#ahead();
  }
  #level() { this.desk.read(); this.core.frame(0, 0, () => {}); return this.core.name(this.core.f[this.core.out + 70]); }
  async #enter(id) { this.level = id; const g = this.game, at = `Levels/${id}/`, [probes, info] = await Promise.all([get(at + 'probes.bytes'), get(at + 'info.json')]); await this.picture.enter(id, JSON.parse(g.Place(id)), JSON.parse(new TextDecoder().decode(info))); if (this.level !== id) return; g.Put('probes', new Uint8Array(probes)); g.Put('info', new Uint8Array(info)); g.Entered(id); }
  /** What will be needed next is fetched while the player looks around. */
  async #ahead() {
    const g = this.game; this.nav = Promise.all(['training', 'site09'].map(async (id) => { g.Nav(id, new Uint8Array(await get(`Nav/${id}.bytes`))); })); await this.nav; const idle = () => new Promise((r) => (globalThis.requestIdleCallback || ((f) => setTimeout(f, 50)))(r)); for (const id of ['site09', 'training']) { await idle(); if (this.level !== id) g.Prepare(id); }
    const place = JSON.parse(g.Place('site09')), at = 'Levels/site09/'; for (const f of ['light.png', 'reflect_mains.png', 'reflect_emergency.png']) await get(at + f, 'blob').catch(() => {}); for (const r of place.rooms) for (const f of [r.name, r.name + '_d']) await shape(at + f).catch(() => {}); for (const n of place.things) await this.picture.thing(n, true);
  }

  /** One step of the game, however it is looked at. */
  step(dt) {
    const { core, net, sound } = this; core.frame(dt, sound.due, (l, p, b) => net.carry(l, p, b)); this.stepped = performance.now(); this.steps++; this.picture.fresh(); sound.follow(); const f = core.f, o = core.out, level = core.name(f[o + 70]); if (f[o + 69]) net.wishes(this.game.Wishes()); if (level !== this.level) this.#enter(level).catch((e) => trouble('A part of the facility did not arrive: ' + e.message));
    if (f[o + 67] > .5 !== sound.wanted) this.#listen(f[o + 67] > .5); const failed = this.steps % 60 ? '' : this.game.Failed(); if (failed) console.error(failed); if ((this.keepIn = (this.keepIn || 0) - dt) < 0) { this.keepIn = 2; this.save(false); }
  }
  /** The browser asks for the microphone on a flat page only, so inside the headset it is opened only if it has been allowed before. */
  async #listen(on) { if (on && this.headset.session) { if (this.asked) return; this.asked = true; const may = await navigator.permissions?.query({ name: 'microphone' }).catch(() => null); if (may && may.state !== 'granted') { console.info('Voice chat is off: the microphone was not allowed on the start page.'); return; } this.asked = false; } this.sound.microphone(on); }
  save(now) { if (this.game.Changed(now)) for (const n of ['profile.sav', 'settings.sav']) keep(n, this.game.Saved(n)); }

  async begin() {
    const net = this.net; if (this.begun) { this.sound.pause(false); return; } this.begun = true; await this.sound.start(); this.sound.stock(this.bank); this.net.start(); this.last = performance.now(); addEventListener('pagehide', (e) => { this.save(true); if (e.persisted) return; const n = this.game.Goodbye(); this.core.last(n, (l, p, b) => net.carry(l, p, b)); }); document.addEventListener('visibilitychange', () => { if (document.hidden) this.save(true); this.#rest(); });
    // While nothing is drawn (the page is hidden, the headset lies on the table), the game goes on for the others in the lobby.
    const w = new Worker(URL.createObjectURL(new Blob(['setInterval(() => postMessage(0), 50)'], { type: 'text/javascript' }))); w.onmessage = () => { const now = performance.now(), gap = now - this.stepped; if (gap < 400 && !this.away) return; if (this.resting) { this.away = false; return; } this.away = true; this.desk.read(); if (this.headset.session) this.core.set(1, 0); this.step(Math.min(.1, gap / 1000)); if (!document.hidden && !this.headset.asleep) this.away = false; };
  }
  /** Alone, the game waits; with others it cannot. */
  #rest() { const alone = document.hidden && !this.core.post.length && !this.net.hosting && ![...this.net.lines.values()].length; this.resting = alone; this.game.Pause(alone); this.sound.pause(alone); }
  flat() { const c = this.gl.canvas; this.desk.on = true; page.playing = true; document.body.classList.add('playing'); c.focus(); c.requestPointerLock?.()?.catch?.(() => {}); if (this.looping) return; this.looping = true; let last = performance.now(); const go = (t) => { requestAnimationFrame(go); const dt = Math.min(.1, Math.max(0, (t - last) / 1000)); last = t; if (this.headset.session || this.held) return; this.desk.read(); this.step(dt); this.desk.draw(this.picture); }; requestAnimationFrame(go); }
  async wear() {
    const s = await navigator.xr.requestSession('immersive-vr', { requiredFeatures: ['local-floor'], optionalFeatures: ['layers'] }); document.body.classList.add('playing'); s.addEventListener('visibilitychange', () => { this.headset.asleep = s.visibilityState === 'hidden'; }); await this.headset.enter(s, (dt) => this.step(dt), () => { document.body.classList.remove('playing'); this.save(true); this.game.Pause(false); });
  }
}

const game = globalThis.outbreak = new Outbreak(); game.page = page;
(async () => {
  const vr = await Headset.there(); $('wear').hidden = !vr; $('novr').hidden = vr; if (!vr && matchMedia('(hover: none) and (pointer: coarse)').matches) $('novr').textContent = 'This is a game for a VR headset, or for a computer with mouse and keyboard. Open this page there.'; $('flat').classList.toggle('first', !vr); try { await game.load(); } catch (e) { console.error(e); trouble(e.message || String(e)); say('The game could not be loaded.'); return; } page.ready = true; document.body.classList.add('ready'); for (const b of [$('wear'), $('flat')]) b.disabled = false;
  const start = async (how) => { try { await game.begin(); await game[how](); } catch (e) { console.error(e); document.body.classList.remove('playing'); trouble(how === 'wear' ? 'The headset did not start: ' + e.message : e.message); } }; $('wear').onclick = () => start('wear'); $('flat').onclick = () => start('flat'); if (q.has('flat')) $('flat').focus(); else if (vr) $('wear').focus();
  const mic = $('mic'), told = () => { mic.textContent = mic.dataset.ok ? 'Microphone allowed' : 'Allow the microphone'; }; if ((await navigator.permissions?.query({ name: 'microphone' }).catch(() => null))?.state === 'granted') mic.dataset.ok = '1'; told(); mic.onclick = async () => { try { (await navigator.mediaDevices.getUserMedia({ audio: true })).getTracks().forEach((t) => t.stop()); mic.dataset.ok = '1'; } catch { mic.dataset.ok = ''; trouble('The microphone was not allowed. Everything else works without it.'); } told(); };
  document.addEventListener('pointerlockchange', () => { if (!document.pointerLockElement && game.desk.on && !game.headset.session) { game.desk.on = game.desk.loose; if (!game.desk.loose) document.body.classList.remove('playing'); } });
})();
