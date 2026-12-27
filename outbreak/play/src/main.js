// OUTBREAK in a browser. Loads the game, shows the way in, and then runs it: input, one step, picture, sound, packets.
import { load } from './core.js';
import { get, place, watch } from './files.js';
import { Picture } from './picture.js';
import { Sound } from './sound.js';
import { Headset, diary } from './headset.js';
import { Desk } from './desk.js';
import { Net } from './net.js';
const $ = (id) => document.getElementById(id), VERSION = 4, KEPT = 'outbreak9.', BODIES = ['subject', 'stalker', 'howler', 'brute', 'spore'], q = new URLSearchParams(location.search), page = { ready: false, playing: false };
/** These stay on the graphics card once they are there. The training makes room while a match is on. */
const STAYS = new Set(['lobby', 'site09']);

const kept = (name) => { try { const t = localStorage.getItem(KEPT + name); return t && Uint8Array.from(atob(t), (c) => c.charCodeAt(0)); } catch { return null; } };
const keep = (name, b) => { if (!b) return; let s = ''; for (let k = 0; k < b.length; k += 4096) s += String.fromCharCode(...b.subarray(k, k + 4096)); try { localStorage.setItem(KEPT + name, btoa(s)); } catch (e) { console.warn('The career could not be saved: ' + e.message); } };
const say = (t, k) => { $('say').textContent = t; if (k !== undefined) $('bar').style.setProperty('--k', k); }, trouble = (t) => { $('wrong').textContent = t; $('wrong').hidden = false; };

class Outbreak {
  async load() {
    const canvas = $('view'), gl = this.gl = canvas.getContext('webgl2', { antialias: true, alpha: false, depth: true, stencil: false, powerPreference: 'high-performance', xrCompatible: true }); if (!gl) throw new Error('This browser cannot show 3D pictures (WebGL 2).'); canvas.addEventListener('webglcontextlost', (e) => { e.preventDefault(); trouble('The graphics card has stopped. Reload the page to go on.'); this.headset?.leave(); });
    let game = 0, files = 0; const show = () => say('Opening the facility…', .06 + .5 * game + .34 * files); watch((k) => { files = Math.max(files, k); show(); }); const core = this.core = await load((n, all) => { game = n / Math.max(all, 1); show(); }), g = this.game = core.game, picture = this.picture = new Picture(gl, core); picture.prepare(false, false);
    await Promise.all([picture.start(), ...BODIES.map((n) => get(`Bodies/${n}.bytes`).then((b) => g.Put('Bodies/' + n, new Uint8Array(b)))), get('Look/letters.txt').then((b) => g.Put('letters', new Uint8Array(b))), get('Sound/bank.txt').then((b) => { g.Put('bank', new Uint8Array(b)); this.bank = new TextDecoder().decode(b); })]);
    for (const n of ['profile.sav', 'settings.sav']) { const b = kept(n); if (b) g.Put(n, b); } g.Start(); this.sound = new Sound(core); this.net = new Net(core, VERSION, () => g.Me()); this.desk = new Desk(gl, core); this.headset = new Headset(gl, core); this.headset.picture = picture; this.steps = 0; this.spots = new Map(); say('Lighting the containment block…', .92); await this.#enter(this.#level()); watch(null); await this.#warm(); say('Ready.', 1); this.#ahead();
  }
  #level() { this.desk.read(); this.core.frame(0, 0, () => {}); return this.core.name(this.core.f[this.core.out + 70]); }
  /** The programs for the headset are built before anybody puts it on. */
  async #warm() {
    say('Getting the picture ready…', .97); const cheap = this.core.f[this.core.out + 64] === 0; if (this.headset.mayBoth) this.headset.mayBoth = this.vr && !!(this.gl.getExtension('OCULUS_multiview') || this.gl.getExtension('OVR_multiview2')); const ways = this.headset.mayBoth ? [true, false] : [false]; for (const b of ways) this.picture.prepare(b, cheap);
    for (let k = 0; k < 600 && !ways.every((b) => this.picture.ready(b, cheap)); k++) await new Promise((r) => setTimeout(r, 50));
    try { this.headset.warm(cheap); } catch (e) { console.warn('warming up: ' + e.message); }      // what is wrong shows when it is drawn in earnest
  }
  /** What is known of a place: its files, and the place on the graphics card. Each is asked for once; after a failure it can be asked for again. */
  #spot(id) { let p = this.spots.get(id); if (!p) this.spots.set(id, p = { id, plan: JSON.parse(this.game.Place(id)), how: { slow: true }, files: null, built: null }); return p; }
  #files(p) { return p.files ??= place(p.id, p.plan, (k) => p.tell?.(.8 * k)).catch((e) => { p.files = null; throw e; }); }
  #built(p) { return p.built ??= this.#files(p).then((f) => this.picture.build(p.id, p.plan, f, p.how)).then((b) => { if (STAYS.has(p.id)) p.files = null; return b; }).catch((e) => { p.built = null; throw e; }); }
  async #enter(id) {
    this.level = id; const g = this.game, p = this.#spot(id); p.how.slow = false; let b; try { b = await this.#built(p); } catch (e) { p.missed = true; setTimeout(() => { if (this.level === id) this.level = ''; }, 3000); throw e; }      // the next step asks again
    if (this.level !== id) return; if (p.missed) { p.missed = false; $('wrong').hidden = true; } this.picture.enter(b); g.Put('probes', new Uint8Array(b.probes)); g.Put('info', new Uint8Array(b.info)); g.Entered(id); for (const o of this.spots.values()) if (o.id !== id && !STAYS.has(o.id)) if (id === 'lobby') { if (o.files && !o.built) { o.how.slow = true; this.#built(o).catch(() => {}); } } else if (o.built) { const old = o.built; o.built = null; old.then((x) => this.picture.forget(x), () => {}); }
  }
  /** What will be needed next is fetched and unpacked while the player looks around. No match begins before it is there, so that nobody stands in the dark. */
  #ahead() {
    const g = this.game, paths = {}; const path = (id) => paths[id] ??= get(`Nav/${id}.bytes`).then((b) => { g.Nav(id, new Uint8Array(b)); }).catch((e) => { paths[id] = null; throw e; });
    this.nav = Promise.all(['site09', 'training'].map(async (id) => {
      const p = this.#spot(id); let most = 0; p.tell = (k) => { if (k > most) g.Fetched(id, most = k); }; p.how.tell = (k) => p.tell(.8 + .15 * k); for (;;) try { await Promise.all([path(id), this.#built(p)]); break; } catch (e) { console.warn('Trying again: ' + e.message); await new Promise((r) => setTimeout(r, 3000)); }
      await new Promise((r) => setTimeout(r, 30)); if (this.level !== id) g.Prepare(id); p.tell = p.how.tell = null; g.Fetched(id, 1);
    }));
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
    const net = this.net; if (this.begun) { this.sound.pause(false); return; } this.begun = true; await this.sound.start(); this.sound.stock(this.bank); this.net.start(); this.last = performance.now(); addEventListener('pagehide', (e) => { this.save(true); if (diary.now) { diary.now.ended = true; diary.keep(); } if (e.persisted) return; const n = this.game.Goodbye(); this.core.last(n, (l, p, b) => net.carry(l, p, b)); }); document.addEventListener('visibilitychange', () => { if (document.hidden) this.save(true); this.#rest(); });
    // While nothing is drawn (the page is hidden, the headset lies on the table), the game goes on for the others in the lobby.
    const w = new Worker(URL.createObjectURL(new Blob(['setInterval(() => postMessage(0), 50)'], { type: 'text/javascript' }))); w.onmessage = () => { const now = performance.now(), gap = now - this.stepped; if (gap < 400 && !this.away) return; if (this.resting) { this.away = false; return; } this.away = true; this.desk.read(); if (this.headset.session) this.core.set(1, 0); this.step(Math.min(.1, gap / 1000)); if (!document.hidden && !this.headset.asleep) this.away = false; };
  }
  /** Alone, the game waits; with others it cannot. */
  #rest() { const alone = document.hidden && !this.core.post.length && !this.net.hosting && ![...this.net.lines.values()].length; this.resting = alone; this.game.Pause(alone); this.sound.pause(alone); }
  flat() { const c = this.gl.canvas; this.desk.on = true; page.playing = true; document.body.classList.add('playing'); c.focus(); c.requestPointerLock?.()?.catch?.(() => {}); if (this.looping) return; this.looping = true; let last = performance.now(); const go = (t) => { requestAnimationFrame(go); const dt = Math.min(.1, Math.max(0, (t - last) / 1000)); last = t; if (this.headset.session || this.held) return; this.desk.read(); this.step(dt); this.desk.draw(this.picture); }; requestAnimationFrame(go); }
  /** The headset is asked for at once, while the press of the button still counts; the rest follows. */
  async wear() {
    const w = this.gl.getExtension('WEBGL_debug_renderer_info'); diary.begin({ at: Date.now(), card: String(this.gl.getParameter(w ? w.UNMASKED_RENDERER_WEBGL : this.gl.RENDERER)).slice(0, 60) }); const s = await navigator.xr.requestSession('immersive-vr', this.headset.wants); document.body.classList.add('playing'); s.addEventListener('visibilitychange', () => { this.headset.asleep = s.visibilityState === 'hidden'; });
    try { await this.begin(); await this.headset.enter(s, (dt) => this.step(dt), (d) => { document.body.classList.remove('playing'); this.save(true); this.game.Pause(false); this.#after(d); }); } catch (e) { diary.trouble(e); s.end().catch(() => {}); throw e; }
  }
  /** If VR did not work, the start page says so, and what is known about it. */
  #after(d) { if (!d || d.pictures >= 100 && !this.headset.gaveUp) return; if (d.pictures < 3 || this.headset.gaveUp) { this.headset.gaveUp = false; trouble('VR stopped before there was a picture. Please send this line to whoever looks after the game: ' + diary.tell(d)); } }
}

const game = globalThis.outbreak = new Outbreak(); game.page = page;
(async () => {
  const vr = game.vr = await Headset.there(), d = diary.last; if (vr && d && !d.ended && !(Date.now() - d.at > 6e5)) { trouble('The last time, VR stopped suddenly. If it happens again, please send this line to whoever looks after the game: ' + diary.tell(d)); } $('wear').hidden = !vr; $('novr').hidden = vr; if (!vr && matchMedia('(hover: none) and (pointer: coarse)').matches) $('novr').textContent = 'This is a game for a VR headset, or for a computer with mouse and keyboard. Open this page there.'; $('flat').classList.toggle('first', !vr); try { await game.load(); } catch (e) { console.error(e); trouble(e.message || String(e)); say('The game could not be loaded.'); return; } page.ready = true; document.body.classList.add('ready'); for (const b of [$('wear'), $('flat')]) b.disabled = false;
  const start = async (how) => { $('wrong').hidden = true; try { if (how === 'flat') await game.begin(); await game[how](); } catch (e) { console.error(e); document.body.classList.remove('playing'); trouble(how === 'wear' ? 'The headset did not start: ' + e.message : e.message); } }; $('wear').onclick = () => start('wear'); $('flat').onclick = () => start('flat'); if (q.has('flat')) $('flat').focus(); else if (vr) $('wear').focus();
  const mic = $('mic'), told = () => { mic.textContent = mic.dataset.ok ? 'Microphone allowed' : 'Allow the microphone'; }; if ((await navigator.permissions?.query({ name: 'microphone' }).catch(() => null))?.state === 'granted') mic.dataset.ok = '1'; told(); mic.onclick = async () => { try { (await navigator.mediaDevices.getUserMedia({ audio: true })).getTracks().forEach((t) => t.stop()); mic.dataset.ok = '1'; } catch { mic.dataset.ok = ''; trouble('The microphone was not allowed. Everything else works without it.'); } told(); };
  document.addEventListener('pointerlockchange', () => { if (!document.pointerLockElement && game.desk.on && !game.headset.session) { game.desk.on = game.desk.loose; if (!game.desk.loose) document.body.classList.remove('playing'); } });
})();
