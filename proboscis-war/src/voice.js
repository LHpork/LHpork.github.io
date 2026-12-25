// Talking to each other (taken over from Sworm). A voice goes straight from one player to the next, in an encrypted call of its own, and nothing is ever
// recorded; the lobby only passes on the introductions. No drawing in here and nothing of the game, so it can be tested without a browser.
import { ICE } from './lobby.js';

const NEAR = 7, FAR = 10, MOST = 12;                                // in a big lobby you are connected to those around you: from being one of the nearest NEAR until no longer among the nearest FAR, and never to more than MOST
const RING = 15, AGAIN = 4, WAIT = 7, GRACE = 20, PAUSES = [2, 5, 10, 20];     // seconds: to get through, until a call without an answer is repeated, for a bad connection to recover, for somebody to come back after the host has left, and between two tries
const TALKING = 0.16;                                               // quieter than this is breathing
const newId = () => Array.from(crypto.getRandomValues(new Uint8Array(8)), (b) => b.toString(16).padStart(2, '0')).join('');
/** Nothing but one voice may come in: no video, no files. */
const plain = (s) => typeof s === 'string' && s.length < 12000 && s.startsWith('v=0') && (s.match(/^m=/gm) || []).length === 1 && /^m=audio /m.test(s);
/** 28 kilobits a second while somebody talks, and next to nothing while they do not. */
const thrifty = (s) => s.replace(/^(a=fmtp:\d+ .*useinbandfec=1.*?)(\r?)$/m, '$1;usedtx=1;maxaveragebitrate=28000$2');
/** How well a voice carries over so many metres. least: how much of it is left at the other end of the map. */
export const carries = (metres, least) => Math.max(least, 3 / (3 + 0.3 * Math.max(0, metres - 3)));

/** One call with one other player. say(message): tells them something, through the lobby. */
class Call {
  constructor(Phone, n, say, now) {
    Object.assign(this, { n, say, since: now, nudge: now + AGAIN, level: 0, loud: 0, hush: 0, lost: 0, bad: 0, live: false, over: false, early: [], found: [], told: [], ear: null }); const pc = this.pc = new Phone(ICE);
    pc.onicecandidate = ({ candidate: c }) => { if (!c?.candidate || this.over) return; this.found.push([c.candidate, c.sdpMid, c.sdpMLineIndex]); this.later ??= setTimeout(() => { this.later = null; if (this.over) return; const c = this.found.splice(0); this.told.push(...c); say({ k: 'ice', n, c }); }, 120); };
    pc.ontrack = (e) => { this.voice = e.track; }; pc.onconnectionstatechange = () => { this.state = pc.connectionState; if (this.state === 'connected') { this.live = true; this.bad = 0; } };
  }
  /** We call them. */
  async ring(mine) { const pc = this.pc; this.caller = true; this.line = pc.addTransceiver('audio', { direction: 'sendrecv' }); this.speak(mine); await pc.setLocalDescription(); if (!this.over) this.say({ k: 'offer', n: this.n, s: pc.localDescription.sdp }); }
  /** They call us. */
  async answer(sdp, mine) { const pc = this.pc; await pc.setRemoteDescription({ type: 'offer', sdp: thrifty(sdp) }); this.line = pc.getTransceivers()[0]; this.line.direction = 'sendrecv'; this.speak(mine); await pc.setLocalDescription(); if (this.over) return; this.say({ k: 'answer', n: this.n, s: pc.localDescription.sdp }); this.#met(); }
  async answered(sdp) { if (this.met || this.pc.signalingState !== 'have-local-offer') return; await this.pc.setRemoteDescription({ type: 'answer', sdp: thrifty(sdp) }); this.#met(); }
  #met() { this.met = true; for (const c of this.early.splice(0)) this.#way(c); }
  /** Everything once more, in case it got lost on the way. */
  again(now) { this.nudge = now + AGAIN; const s = this.pc.localDescription?.sdp; if (!s || this.over) return; this.say({ k: this.caller ? 'offer' : 'answer', n: this.n, s }); if (this.told.length) this.say({ k: 'ice', n: this.n, c: this.told }); }
  /** Ways to reach them. They can arrive before we know who is calling. */
  ways(list) { for (const c of list) if (this.met) this.#way(c); else if (this.early.length < 60) this.early.push(c); }
  #way([candidate, sdpMid, sdpMLineIndex]) { this.pc.addIceCandidate({ candidate, sdpMid, sdpMLineIndex }).catch(() => {}); }
  /** What they hear of us. Null: silence. */
  speak(track) { this.line?.sender.replaceTrack(track).catch(() => {}); }
  end() { if (this.over) return; this.over = true; clearTimeout(this.later); this.ear?.stop(); this.ear = null; this.pc.close(); }
}

export class Voice {
  /** send(slot, message): passes something on through the lobby. ear(track): lets us hear somebody, see audio.js; null as long as no sound may play. */
  constructor({ send, ear, Phone = globalThis.RTCPeerConnection, now = () => performance.now() / 1000 }) { Object.assign(this, { send, ear, Phone, now }); this.id = newId(); this.folk = new Map(); this.calls = new Map(); this.muted = new Set(); this.mine = null; this.n = 0; this.due = 0; }

  // ---- who is there ------------------------------------------------------------------------
  #one(slot) { let p = this.folk.get(slot); if (!p) { p = { slot, id: '', on: false, shut: false, here: false, since: this.now(), far: 0, next: 0, tries: 0, rang: -9 }; this.folk.set(slot, p); } return p; }
  /** on: they can hear us. shut: we do not want to hear them, and they do not get to hear us either. ask: tell me who you are. */
  #hello(p, ask) { this.send(p.slot, { k: 'hi', id: this.id, on: this.mine ? 1 : 0, shut: this.#shut(p) ? 1 : 0, ask: ask ? 1 : 0 }); }
  #shut(p) { return p.id ? this.muted.has(p.id) : !!p.mute; }
  #pause(p) { p.next = this.now() + PAUSES[Math.min(p.tries++, PAUSES.length - 1)]; }
  /** Somebody is in our lobby. */
  enter(slot) { if (!this.Phone) return; const p = this.#one(slot); p.here = true; if (!p.id) { this.#hello(p, true); this.#pause(p); } }
  /** They are gone. moved: only because the lobby is looking for a new host. Calls do not need one, so we keep on talking. */
  exit(slot, moved) { const p = this.folk.get(slot); if (!p) return; this.folk.delete(slot); const c = this.calls.get(p.id); if (!c) return; if (moved) c.lost = this.now() + GRACE; else this.#hang(p.id); }
  /** We leave the lobby. */
  leave() { for (const id of [...this.calls.keys()]) this.#hang(id); this.folk.clear(); }

  /** Something another player says through the lobby. Anything that makes no sense is dropped. */
  hear(slot, d) {
    if (!this.Phone || !d || typeof d !== 'object') return; const p = this.#one(slot);
    if (d.k === 'hi') {
      if (typeof d.id !== 'string' || !/^[0-9a-f]{16}$/.test(d.id) || d.id === this.id) return; for (const q of this.folk.values()) if (q !== p && q.id === d.id) return;      // nobody gets to be somebody else
      if (p.id !== d.id) { if (p.id) { this.#hang(p.id); p.mute = false; } p.id = d.id; p.tries = p.next = 0; if (p.mute) this.muted.add(p.id); } p.on = !!d.on; p.shut = !!d.shut; const c = this.calls.get(p.id); if (c) { c.lost = 0; if (p.shut) this.#hang(p.id); } if (d.ask) this.#hello(p, false); return;
    }
    if (!p.id) { if (this.now() > p.next) { this.#hello(p, true); this.#pause(p); } return; } let c = this.calls.get(p.id);
    if (d.k === 'offer' && p.id < this.id && Number.isInteger(d.n) && plain(d.s) && !this.#shut(p)) {      // of every two players the one with the smaller number calls, so that they never call each other at the same moment
      if (c?.n === d.n) { c.again(this.now()); return; } if (this.now() - p.rang < 1) return; p.rang = this.now(); if (c) this.#hang(p.id); if (!this.#room(p)) { this.send(slot, { k: 'no', n: d.n }); return; } c = this.#call(p, d.n); if (c) c.answer(d.s, this.mine).catch(() => this.#fail(p.id, c)); return;
    }
    if (!c || c.n !== d.n) return;
    if (d.k === 'answer' && plain(d.s)) c.answered(d.s).catch(() => this.#fail(p.id, c)); else if (d.k === 'ice' && Array.isArray(d.c)) c.ways(d.c.slice(0, 40).filter((w) => Array.isArray(w) && typeof w[0] === 'string' && w[0].length < 500));
    else if (d.k === 'bye' || d.k === 'no') { this.#hang(p.id); this.#pause(p); }
  }

  // ---- calls ---------------------------------------------------------------------------------
  #call(p, n) { try { const c = new Call(this.Phone, n, (d) => { const q = [...this.folk.values()].find((o) => o.id === p.id); if (q) this.send(q.slot, d); }, this.now()); this.calls.set(p.id, c); return c; } catch { this.#pause(p); return null; } }
  /** With everybody we can take on the line, whoever stands furthest away makes room for somebody nearer. */
  #room(p) { if (this.calls.size < MOST) return true; let last = null; for (const q of this.folk.values()) if (this.calls.has(q.id) && q.far > (last?.far ?? p.far + 1)) last = q; if (!last) return false; this.#hang(last.id, true); this.#pause(last); return true; }
  #hang(id, tell) { const c = this.calls.get(id); if (!c) return; this.calls.delete(id); if (tell) c.say({ k: 'bye', n: c.n }); c.end(); }
  #fail(id, c) { if (this.calls.get(id) !== c) return; this.#hang(id, true); for (const p of this.folk.values()) if (p.id === id) this.#pause(p); }
  /** Who should be talking with whom? places: [[slot, head], ...] of everybody, ourselves first, or null while we are nowhere yet. */
  #tend(places) {
    const t = this.now(), big = places && places.length > NEAR + 1, rank = (a, b) => { const d = a.distanceTo(b); let n = -1; for (const [, h] of places) if (h !== a && h.distanceTo(a) <= d) n++; return n; }, where = big && new Map(places), me = big && places[0][1];
    for (const p of [...this.folk.values()]) {
      if (!p.here && t > p.since + 10) { this.exit(p.slot); continue; }      // a last word from somebody who had already left
      if (!p.id) { if (t > p.next) { this.#hello(p, true); this.#pause(p); } continue; } const c = this.calls.get(p.id), head = big && where.get(p.slot), k = head ? Math.min(rank(me, head), rank(head, me)) : big ? FAR : 0, still = !this.mine && !p.on; p.far = head ? me.distanceTo(head) : 0;
      if (this.#shut(p) || p.shut) { if (c) this.#hang(p.id, true); continue; } if (this.id > p.id) continue;      // it is up to them
      if (c) { if (k >= FAR) this.#hang(p.id, true); } else if (!still && k < NEAR && t > p.next && this.#room(p)) { const c = this.#call(p, this.n = (this.n + 1) % 1e6); c?.ring(this.mine).catch(() => this.#fail(p.id, c)); }
    }
    for (const [id, c] of [...this.calls]) {
      if (c.lost) { if (t > c.lost || c.state === 'failed' || c.state === 'closed') this.#hang(id); continue; } if (c.live && c.state === 'connected') { for (const p of this.folk.values()) if (p.id === id) p.tries = 0; continue; }
      if (c.state === 'failed' || c.state === 'closed') this.#fail(id, c); else if (!c.live) { if (t > c.since + RING) this.#fail(id, c); else if (c.caller && !c.met && t > c.nudge) c.again(t); } else if (!c.bad) c.bad = t + WAIT; else if (t > c.bad) this.#fail(id, c);
    }
  }
  /** Once a frame. places(): where everybody is, see above. */
  tick(dt, places = () => null) {
    if ((this.due -= dt) < 0) { this.due = 0.4; this.#tend(places()); }
    for (const c of this.calls.values()) { if (!c.ear && c.voice) c.ear = this.ear(c.voice); const n = c.ear ? c.ear.level() : 0; c.level += (n - c.level) * Math.min(1, dt * (n > c.level ? 30 : 12)); if (c.level > TALKING) c.hush = 0.35; else c.hush -= dt; }
  }

  // ---- for the game and the menus --------------------------------------------------------------
  #of(slot) { const p = this.folk.get(slot); return p?.id ? this.calls.get(p.id) : undefined; }
  /** Our own voice for everybody: a track, or null for silence. */
  speak(track) { if (track === this.mine) return; const was = !!this.mine; this.mine = track; for (const c of this.calls.values()) c.speak(track); if (was !== !!track) for (const p of this.folk.values()) this.#hello(p, false); }
  /** Where somebody's voice comes from, and how much of it arrives. */
  place(slot, pos, loud) { this.#of(slot)?.ear?.at(pos, loud); }
  /** Mutes somebody, both ways: they cannot hear you either. It lasts until you or they close the game. */
  mute(slot, yes) { const p = this.#one(slot); p.mute = yes; if (p.id) { if (yes) { this.muted.add(p.id); this.#hang(p.id, true); } else this.muted.delete(p.id); this.#hello(p, false); } }
  silenced(slot) { const p = this.folk.get(slot); return !!p && this.#shut(p); }
  /** 0 to 1: how loud somebody is right now. */
  loud(slot) { const c = this.#of(slot); return c && c.hush > 0 ? c.level : 0; }
  /** The sign beside a name: 0 none, 1 talking, 2 muted. */
  sign(slot) { return this.silenced(slot) ? 2 : (this.#of(slot)?.hush || 0) > 0 ? 1 : 0; }
  linked(slot) { return !!this.#of(slot)?.live; }
}

/** Our own microphone. It is open only while somebody asks for it; the browser shows a sign as long as it is. */
export class Mic {
  constructor({ ear, changed = () => {}, media = globalThis.navigator?.mediaDevices, rights = globalThis.navigator?.permissions }) { Object.assign(this, { ear, changed, media, rights }); this.track = null; this.level = 0; this.why = ''; this.quiet = false; }
  /** Is there any chance? Not in an old browser, nor in a page that is shown inside another one without permission for it. */
  get able() { return !!this.media?.getUserMedia && (globalThis.document?.featurePolicy?.allowsFeature?.('microphone') ?? true); }
  /** May we open it? 'granted', 'denied', or 'prompt': the browser will ask the player first. */
  async may() { try { return (await this.rights.query({ name: 'microphone' })).state; } catch { return 'prompt'; } }
  /** Opens it. True if that worked; if not, `why` says: 'denied', 'none' or 'busy'. The browser may put a question on the screen and wait for the player. */
  async open() {
    this.want = true; if (this.track) return true; if (!this.able) { this.why = 'none'; return false; }
    if (this.opening) return this.opening; const job = this.opening = (async () => {
      try {
        const s = await this.media.getUserMedia({ audio: { echoCancellation: true, noiseSuppression: true, autoGainControl: true, channelCount: 1 } }), [t] = s.getAudioTracks(); this.why = ''; if (!this.want) { t.stop(); return false; }
        t.enabled = !this.quiet; t.onended = () => { if (this.track === t) { this.close(); this.why = 'busy'; this.changed(); } }; this.track = t; this.changed(); return true;
      } catch (e) { this.why = { NotAllowedError: 'denied', SecurityError: 'denied', NotFoundError: 'none', OverconstrainedError: 'none' }[e?.name] || 'busy'; this.changed(); return false; }
    })(); job.finally(() => { this.opening = null; }); return job;
  }
  close() { this.want = false; const t = this.track; if (!t) return; this.track = null; this.tap?.stop(); this.tap = null; this.level = 0; t.onended = null; t.stop(); this.changed(); }
  /** Nobody hears a headset that is lying on the table. */
  still(on) { this.quiet = on; if (this.track) this.track.enabled = !on; }
  tick(dt) { if (!this.track) return; this.tap ??= this.ear(this.track, true); const n = this.tap && !this.quiet ? this.tap.level() : 0; this.level += (n - this.level) * Math.min(1, dt * (n > this.level ? 30 : 9)); }
}
