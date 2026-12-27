// Playing together without a server of our own. Browsers find each other through the free public meeting service of PeerJS, which only passes on the
// introductions; after that everyone is connected straight to the player who hosts, and packets, speech included, go nowhere else. Because the
// connection is direct, the people in a lobby could find out each other's internet address; the start page says so.
const NAME = 'outbreak9', LETTERS = 'ABCDEFGHJKMNPQRSTUVWXYZ23456789', PUBLIC = 8, GUESTS = 12;
const HOME = () => globalThis.OUTBREAK_MEET || {}, ICE = { iceServers: [{ urls: ['stun:stun.l.google.com:19302', 'stun:stun.cloudflare.com:3478'] }, { urls: ['turn:eu-0.turn.peerjs.com:3478', 'turn:us-0.turn.peerjs.com:3478'], username: 'peerjs', credential: 'peerjsp' }] };
const wait = (ms) => new Promise((r) => setTimeout(r, ms)), random = (n) => Array.from(crypto.getRandomValues(new Uint8Array(n)), (b) => LETTERS[b % LETTERS.length]).join(''), room = (code) => `${NAME}-room-${code}`, heir = (code, seat) => `${room(code)}-${seat}`, beacon = (k) => `${NAME}-public-${k}`, friendly = (tag) => `${NAME}-friend-${tag}`;
const tidy = (s, most = 6) => String(s || '').toUpperCase().split('').filter((c) => LETTERS.includes(c)).join('').slice(0, most), words = (s) => String(s || '').replace(/[^\p{L}\p{N} ._'-]/gu, '').slice(0, 20);
const library = () => globalThis.peerjs ? Promise.resolve() : new Promise((done, fail) => { const s = document.createElement('script'); s.src = new URL('../vendor/peerjs.min.js', import.meta.url); s.onload = done; s.onerror = () => { s.remove(); fail(new Error('PeerJS did not load')); }; document.head.append(s); });
const NONE = 'There is no way to the meeting service just now. Check your internet connection.';

/** Our seat at the meeting service, under one name. */
class Desk {
  constructor(id) { this.id = id; this.closed = false; this.pause = 1500; this.absent = new Map(); }
  /** Resolves 'open', 'taken' or 'down'. */
  async sit() {
    try { await library(); } catch { return 'down'; } if (this.closed) return 'down'; return new Promise((done) => {
      const p = this.peer = new globalThis.peerjs.Peer(this.id, { debug: 0, config: ICE, ...HOME() }), late = setTimeout(() => done('down'), 10000); p.on('open', () => { clearTimeout(late); this.pause = 1500; done('open'); }); p.on('connection', (c) => this.onCall ? this.onCall(new Wire(c)) : c.close());
      p.on('error', (e) => { if (e.type === 'peer-unavailable') { const who = String(e.message).split(' ').pop(); this.absent.get(who)?.(); return; } clearTimeout(late); done(e.type === 'unavailable-id' ? 'taken' : 'down'); });
      p.on('disconnected', () => { if (!this.closed) setTimeout(() => { if (!this.closed && !p.destroyed && p.disconnected) try { p.reconnect(); } catch { /* the next time */ } }, this.pause = Math.min(30000, this.pause * 1.7)); }); });
  }
  get open() { return !!this.peer && this.peer.open && !this.closed; }
  /** Calls somebody. Gives an open wire, or null if nobody picks up. */
  call(them, ms, about) {
    return new Promise((done) => { if (!this.open) { done(null); return; } let c; try { c = this.peer.connect(them, { serialization: 'raw', reliable: true, metadata: about }); } catch { c = null; } if (!c) { done(null); return; } const w = new Wire(c), end = (r) => { clearTimeout(late); if (this.absent.get(them) === gone) this.absent.delete(them); if (!r) w.end(); done(r); }, late = setTimeout(() => end(null), ms), gone = () => end(null); this.absent.set(them, gone); w.onOpen = () => end(w); w.onEnd = gone; });
  }
  leave() { this.closed = true; try { this.peer?.destroy(); } catch { /* already gone */ } }
}

/** One straight connection: say() for what has to arrive, send() for packets, which the game itself sends again if it needs to. */
class Wire {
  constructor(c) { this.c = c; c.on('open', () => this.#quick()); c.on('close', () => this.end()); c.on('error', () => this.end()); c.on('data', (d) => { if (typeof d !== 'string' || d.length > 8192) return; let m; try { m = JSON.parse(d); } catch { return; } if (m && typeof m === 'object') { if (this.onSay) this.onSay(m); else (this.early ??= []).push(m); } }); }
  #quick() { try { const q = this.q = this.c.peerConnection.createDataChannel('packets', { negotiated: true, id: 100, ordered: false, maxRetransmits: 0 }); q.binaryType = 'arraybuffer'; q.onopen = () => { this.ready = true; this.onOpen?.(); }; q.onmessage = (e) => { if (e.data instanceof ArrayBuffer && e.data.byteLength <= 16384) this.onPacket?.(new Uint8Array(e.data)); }; q.onclose = () => this.end(); this.c.peerConnection.addEventListener('connectionstatechange', () => { if (['failed', 'closed'].includes(this.c.peerConnection?.connectionState)) this.end(); }); } catch { this.end(); } }
  hear(f) { this.onSay = f; for (const m of this.early || []) f(m); this.early = null; }
  say(m) { if (this.c.open) try { this.c.send(JSON.stringify(m)); } catch { this.end(); } }
  send(b) { if (this.q?.readyState === 'open' && this.q.bufferedAmount < 200000) try { this.q.send(b); } catch { /* lost, like any other packet */ } }
  end() { if (this.over) return; this.over = true; try { this.c.close(); } catch { /* already closed */ } this.onEnd?.(); }
}

/** Who this player is to their friends: a key that never leaves this browser. What friends type in is a mark of its public half, so nobody else can answer to it. */
class Self {
  static async load() {
    const s = new Self(); try { const kept = JSON.parse(localStorage.getItem('outbreak9.self') || 'null'), K = { name: 'ECDSA', namedCurve: 'P-256' }; let a = kept && await crypto.subtle.importKey('jwk', kept.key, K, false, ['sign']).catch(() => null); if (a) { s.key = a; s.open = kept.open; } else { const p = await crypto.subtle.generateKey(K, true, ['sign', 'verify']); s.key = p.privateKey; s.open = Self.text(await crypto.subtle.exportKey('raw', p.publicKey)); localStorage.setItem('outbreak9.self', JSON.stringify({ key: await crypto.subtle.exportKey('jwk', p.privateKey), open: s.open })); }
      s.tag = await Self.mark(s.open, 'tag', 8); s.account = 'web-' + (await Self.mark(s.open, 'account', 16)).toLowerCase(); return s; } catch (e) { console.info('No friends here: ' + e.message); return null; }
  }
  static text(b) { return btoa(String.fromCharCode(...new Uint8Array(b))); } static bytes(t) { return Uint8Array.from(atob(t), (c) => c.charCodeAt(0)); }
  static async mark(open, what, n) { const h = new Uint8Array(await crypto.subtle.digest('SHA-256', new TextEncoder().encode(what + ':' + open))); return Array.from(h.slice(0, n), (b) => LETTERS[b % LETTERS.length]).join(''); }
  async sign(t) { return Self.text(await crypto.subtle.sign({ name: 'ECDSA', hash: 'SHA-256' }, this.key, new TextEncoder().encode(t))); }
  static async signed(open, t, by) { try { const k = await crypto.subtle.importKey('raw', Self.bytes(open), { name: 'ECDSA', namedCurve: 'P-256' }, false, ['verify']); return await crypto.subtle.verify({ name: 'ECDSA', hash: 'SHA-256' }, k, Self.bytes(by), new TextEncoder().encode(t)); } catch { return false; } }
}

export class Net {
  constructor(core, version, name) { this.core = core; this.version = version; this.name = name; this.lines = new Map(); this.next = 1; this.hosting = null; this.friends = new Map(); this.links = new Map(); this.turned = new Set(); this.ready = false; }

  async start() { this.self = await Self.load(); this.#recall(); this.#keep(); setInterval(() => this.#round(), 20000); }
  /** Stays at the meeting service, under the name friends know, for as long as the game runs. */
  async #keep() {
    for (let taken = 0; ;) {
      const own = this.self && taken < 3, d = new Desk(own ? friendly(this.self.tag) : `${NAME}-guest-${random(16)}`), r = await d.sit(); if (r === 'open') { this.desk = d; this.reachable = own; d.onCall = (w) => this.#called(w); this.#tell(true, 'Connected to the meeting service.'); this.#round(); let quiet = 0; while (quiet < 6) { await wait(5000); quiet = d.open ? 0 : quiet + 1; if (quiet === 3) this.#tell(false, 'The connection to the meeting service was lost. Trying again…'); else if (!quiet && !this.ready) this.#tell(true, 'Connected to the meeting service.'); } this.#tell(false, NONE); d.leave(); taken = 0; }
      else { d.leave(); if (r === 'taken') { taken++; this.#tell(false, 'Waiting for an earlier visit to end…'); await wait(4000); } else { this.#tell(false, NONE); await wait(12000); } }
    }
  }
  #tell(ready, status) { this.ready = ready; this.core.game.Online(ready, status, this.self?.account || '', this.reachable && this.self ? this.self.tag : ''); }

  // ---- what the game asks for

  /** Called when the game has wishes: one line for each. */
  wishes(text) { for (const l of text.split('\n')) { if (!l) continue; const [n, what, ...a] = l.split('\t'); this.#wish(+n, what, a).catch((e) => { console.warn(what, e); if (+n && ['host', 'join', 'quick'].includes(what)) this.core.game.Opened(+n, 0, '', 'That did not work. Please try again.'); }); } }
  async #wish(n, what, a) {
    const g = this.core.game; switch (what) {
      case 'host': { const h = await this.#host(a[0] === '1', +a[1], a[2]); if (typeof h === 'string') g.Opened(n, 0, '', h); else g.Opened(n, h.id, h.code, ''); break; }
      case 'join': { const l = await this.#join(tidy(a[0])); if (typeof l === 'string') g.Opened(n, 0, '', l); else g.Opened(n, l.id, l.code, ''); break; }
      case 'quick': { const l = await this.#quick(a[0] === '' ? null : +a[0]); if (!l) g.Opened(n, 0, '', 'none'); else g.Opened(n, l.id, l.code, ''); break; }
      case 'describe': if (this.hosting) { Object.assign(this.hosting.about, { players: +a[0], mode: +a[1], playing: a[3] === '1' }); this.#shine(a[2] === '1'); this.#state(); } break;
      case 'leave': this.#leave(); break; case 'close': this.#close(+a[0]); break; case 'forget': { const l = this.lines.get(+a[0]), w = l?.wires.get(+a[1]); if (w) setTimeout(() => w.end(), 400); break; }
      case 'follow': { const l = this.lines.get(+a[0]); if (l) { l.place = heir(l.code, +a[1]); l.wires.get(1)?.end(); this.#reach(l); } break; } case 'take': { const l = this.lines.get(+a[0]); if (l) this.#take(l, +a[1]); break; } case 'return': { const l = this.lines.get(+a[0]); if (l) this.#return(l); break; }
      case 'befriend': g.Said(n, await this.#befriend(tidy(a[0], 8))); break; case 'accept': { const f = this.#by(a[0]); if (f) { f.asks = false; this.#store(); this.links.get(f.tag)?.say({ t: 'yes' }); this.#state(); this.#visit(f); } break; }
      case 'unfriend': { const f = this.#by(a[0]); if (f) { if (f.asks) this.turned.add(f.tag); this.links.get(f.tag)?.say({ t: 'no' }); this.links.get(f.tag)?.end(); this.friends.delete(f.tag); this.#store(); this.#list(); } break; }
      case 'invite': { const f = this.#by(a[0]); if (f && !f.asks) this.links.get(f.tag)?.say({ t: 'invite', code: tidy(a[1]) }); break; }
    }
  }

  // ---- lobbies

  /** A place where others can call. The code is where they find it. */
  async #host(open, mode, name) {
    if (!this.ready) return NONE; this.#leave(); for (let k = 0; k < 4; k++) {
      const code = random(6), d = new Desk(room(code)), r = await d.sit(); if (r === 'taken') { d.leave(); continue; } if (r !== 'open') { d.leave(); return NONE; } const l = { id: this.next++, code, desks: [d], wires: new Map(), next: 2, host: true, about: { t: 'room', v: this.version, code, players: 1, mode, playing: false, name: words(name) } }; this.lines.set(l.id, l); this.hosting = l; this.#welcome(l, d); this.#shine(open); this.#state(); return l; } return 'No free code was found. Please try again.';
  }
  /** Whoever calls at this desk becomes a guest on this line. */
  #welcome(l, d) { d.onCall = (w) => { if (l.wires.size >= GUESTS) { w.end(); return; } const p = l.next++; w.onOpen = () => l.wires.set(p, w); this.#listen(l, w, p); w.onEnd = () => l.wires.delete(p); setTimeout(() => { if (!w.ready) w.end(); }, 15000); }; }
  #listen(l, w, p) { w.onPacket = (data) => this.core.post.push({ line: l.id, peer: p, data }); }
  /** The host is gone and this player is next. The others look for them under a name made of the code and the seat. */
  async #take(l, seat) {
    l.host = true; l.next = 2; l.about = { t: 'room', v: this.version, code: l.code, players: 1, mode: 0, playing: true, name: words(this.name()) }; l.desks = []; this.hosting = l; const mine = () => l.host && !l.closed, open = async (name, tries, pause) => { for (let k = 0; k < tries && mine(); k++) { const d = new Desk(name), r = await d.sit(); if (r === 'open' && mine()) { this.#welcome(l, d); l.desks.push(d); return; } d.leave(); await wait(pause); } };
    open(heir(l.code, seat), 12, 1500); for (const until = Date.now() + 20000; mine() && Date.now() < until;) { if (!l.wires.has(1) && this.desk?.open) { const w = await this.desk.call(l.place, 5000); if (w && mine()) { l.wires.set(1, w); this.#listen(l, w, 1); w.onEnd = () => { if (l.wires.get(1) === w) l.wires.delete(1); }; } else w?.end(); } await wait(1000); }
    if (!mine()) return; l.wires.get(1)?.end(); open(room(l.code), 20, 15000);      // from now on the code leads here
  }
  #return(l) { l.host = false; if (this.hosting === l) this.#leave(); for (const d of l.desks || []) d.leave(); for (const [p, w] of l.wires) if (p !== 1) w.end(); if (l.wires.has(1)) this.#hold(l, l.wires.get(1)); else this.#reach(l); }
  /** A public lobby also answers at one of a few names that everybody knows. */
  async #shine(on) {
    const l = this.hosting; if (!l || !!l.shining === on) return; l.shining = on; if (!on) { l.lamp?.leave(); l.lamp = null; return; } const order = Array.from({ length: PUBLIC }, (_, k) => k + 1).sort(() => Math.random() - .5);
    for (const k of order) { if (this.hosting !== l || !l.shining) return; const d = new Desk(beacon(k)), r = await d.sit(); if (r !== 'open' || this.hosting !== l || !l.shining) { d.leave(); if (r === 'down') { l.shining = false; return; } continue; } l.lamp = d; d.onCall = (w) => { w.onOpen = () => { w.say(l.about); setTimeout(() => w.end(), 4000); }; }; return; } console.info('All public places are taken; this lobby can still be joined by its code.');
  }
  #leave() { const l = this.hosting; if (!l) return; this.hosting = null; l.lamp?.leave(); l.lamp = null; l.shining = false; const desks = l.desks || []; setTimeout(() => { for (const d of desks) d.leave(); }, 500); this.#state(); }
  #close(id) { const l = this.lines.get(id); if (!l) return; this.lines.delete(id); l.closed = true; if (l === this.hosting) this.#leave(); setTimeout(() => { for (const w of l.wires.values()) w.end(); for (const d of l.desks || []) d.leave(); }, 500); }

  async #join(code) {
    if (code.length !== 6) return 'A code has six letters or numbers.'; if (!this.ready) return NONE; const w = await this.desk.call(room(code), 12000, { v: this.version }); if (!w) return 'There is no open lobby with the code ' + code + '.'; const l = { id: this.next++, code, place: room(code), wires: new Map() }; this.lines.set(l.id, l); this.#hold(l, w); return l;
  }
  /** If the way to the host breaks, call again: the game keeps the seat for a minute. */
  #hold(l, w) { l.wires.set(1, w); this.#listen(l, w, 1); w.onEnd = () => { if (l.wires.get(1) === w) l.wires.delete(1); this.#reach(l); }; if (w.over) w.onEnd(); }
  async #reach(l) { l.until = Date.now() + 60000; if (l.reaching) return; l.reaching = true; while (!l.closed && !l.host && Date.now() < l.until) { const place = l.place, w = this.desk?.open ? await this.desk.call(place, 6000) : null; if (w && !l.closed && !l.host && place === l.place) { l.reaching = false; this.#hold(l, w); return; } w?.end(); await wait(700); } l.reaching = false; }
  async #quick(mode) {
    if (!this.ready) return null; const found = [], ask = async (k) => { const w = await this.desk.call(beacon(k), 5000, { v: this.version }); if (!w) return; await new Promise((done) => { setTimeout(done, 2000); w.hear((m) => { if (m.t === 'room' && m.v === this.version && m.players < 8 && (mode === null || +m.mode === mode) && m.code !== this.hosting?.code) found.push({ code: tidy(m.code), players: +m.players || 1, playing: !!m.playing }); done(); }); }); w.end(); };
    await Promise.all(Array.from({ length: PUBLIC }, (_, k) => ask(k + 1))); found.sort((a, b) => a.playing - b.playing || b.players - a.players || (a.code < b.code ? -1 : 1)); for (const f of found.slice(0, 3)) { const l = await this.#join(f.code); if (typeof l !== 'string') return l; } return null;
  }
  /** One packet from the game. */
  carry(line, peer, bytes) { this.lines.get(line)?.wires.get(peer)?.send(bytes); }

  // ---- friends

  #recall() { try { for (const f of JSON.parse(localStorage.getItem('outbreak9.friends') || '[]')) if (tidy(f.tag, 8).length === 8) this.friends.set(f.tag, { tag: f.tag, name: words(f.name), asks: !!f.asks, sent: !!f.sent, online: false, code: '' }); } catch { /* none, then */ } this.#list(); }
  #store() { localStorage.setItem('outbreak9.friends', JSON.stringify([...this.friends.values()].map(({ tag, name, asks, sent }) => ({ tag, name, asks, sent })))); }
  #list() { this.core.game.Friends([...this.friends.values()].sort((a, b) => b.asks - a.asks || b.online - a.online || a.name.localeCompare(b.name)).map((f) => [f.tag, (f.name || f.tag) + (f.sent ? ' (asked)' : ''), f.code, +(f.online && !f.sent), +f.asks].join('\t')).join('\n')); }
  #by(tag) { return this.friends.get(tag); }
  #round() { if (!this.desk?.open || !this.self) return; for (const f of this.friends.values()) if (!this.links.has(f.tag)) this.#visit(f); }
  async #visit(f) { if (f.busy || this.links.has(f.tag) || !this.desk?.open) return; f.busy = true; const w = await this.desk.call(friendly(f.tag), 7000, { v: this.version }); f.busy = false; if (w) this.#greet(w, f.tag); }
  #called(w) { w.onOpen = () => this.#greet(w, null); setTimeout(() => { if (!w.ready) w.end(); }, 15000); }
  /** Both sides prove who they are before anything else is said. */
  #greet(w, expected) {
    if (!this.self) { w.end(); return; } const mine = random(20); let tag = null, open = ''; const late = setTimeout(() => { if (!tag) w.end(); }, 10000); w.say({ t: 'hello', key: this.self.open, ask: mine, name: words(this.name()) }); w.hear(async (m) => {
      if (m.t === 'hello' && !open) { open = String(m.key).slice(0, 200); w.called = words(m.name); w.say({ t: 'proof', by: await this.self.sign(`${NAME}:${String(m.ask).slice(0, 40)}:${open}`) }); return; }
      if (m.t === 'proof' && open && !tag) { const t = await Self.mark(open, 'tag', 8); if (expected && t !== expected || t === this.self.tag || !await Self.signed(open, `${NAME}:${mine}:${this.self.open}`, String(m.by))) { w.end(); return; } tag = t; clearTimeout(late); const old = this.links.get(tag); this.links.set(tag, w); if (old && old !== w) old.end(); const f = this.friends.get(tag); if (f) { f.name = w.called || f.name; f.online = !f.asks; if (f.sent) w.say({ t: 'ask' }); else if (!f.asks) w.say({ t: 'yes' }); this.#store(); this.#list(); } this.#state(w); return; }
      if (!tag) return; const f = this.friends.get(tag); switch (m.t) {
        case 'ask': if (f && !f.asks) { f.sent = false; f.online = true; w.say({ t: 'yes' }); this.#store(); this.#state(w); } else if (!f && !this.turned.has(tag) && [...this.friends.values()].filter((x) => x.asks).length < 6) { this.friends.set(tag, { tag, name: w.called, asks: true, sent: false, online: false, code: '' }); this.#store(); } this.#list(); break;
        case 'yes': if (f?.sent) { f.sent = false; f.online = true; this.#store(); this.#state(w); this.#list(); } break; case 'no': if (f) { this.friends.delete(tag); this.#store(); this.#list(); } break;
        case 'at': if (f && !f.asks) { f.code = tidy(m.code); f.online = true; this.#list(); } break; case 'invite': if (f && !f.asks && !f.sent) this.core.game.Invitation(f.name || tag, tidy(m.code)); break; } });
    w.onEnd = () => { clearTimeout(late); if (tag && this.links.get(tag) === w) { this.links.delete(tag); const f = this.friends.get(tag); if (f) { f.online = false; f.code = ''; this.#list(); } } };
  }
  /** Friends, and nobody else, are told which lobby one is in. */
  #state(only) { const l = this.hosting || [...this.lines.values()].find((x) => !x.host && !x.closed), code = l && !l.about?.playing ? l.code : ''; for (const [tag, w] of this.links) { const f = this.friends.get(tag); if (f && !f.asks && !f.sent && (!only || only === w)) w.say({ t: 'at', code }); } }
  async #befriend(tag) {
    if (tag.length !== 8) return 'A friend code has eight letters or numbers.'; if (!this.self || !this.ready) return NONE; if (tag === this.self.tag) return 'That is your own code.'; const f = this.friends.get(tag); if (f && !f.asks) return f.sent ? 'You have already asked them.' : 'You are friends already.'; if (f) { await this.#wish(0, 'accept', [tag]); return 'You are friends now.'; }
    this.turned.delete(tag); this.friends.set(tag, { tag, name: tag, asks: false, sent: true, online: false, code: '' }); this.#store(); this.#list(); this.#visit(this.friends.get(tag)); return 'Your request is on its way. They see it as soon as they are playing.';
  }
}
