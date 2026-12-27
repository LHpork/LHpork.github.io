// Keeps the game on the headset, so that it starts and can be played without a network. Every file is known by what is in it (all.json, written by
// Tools/Web/build.sh): one that has not changed is never fetched twice, and after an update the page never sees half of the old game and half of the new one.
const STORE = 'outbreak-files', BOOK = 'outbreak-book', here = new URL('./', self.location).href, root = new URL('../', self.location).href;
let book = null, busy = null;

/** The list of all files. With a network the newest one, otherwise the one from last time. */
async function open(fresh) {
  if (book && !fresh) return book; const shelf = await caches.open(BOOK);
  if (fresh || !book) try { const r = await fetch(here + 'all.json', { cache: 'no-cache', signal: AbortSignal.timeout?.(6000) }); if (r.ok) { const b = await r.clone().json(); await shelf.put(here + 'all.json', r); return book = b; } } catch { /* no network */ }
  if (!book) { const r = await shelf.match(here + 'all.json'); if (r) book = await r.json(); } return book;
}
const nameOf = (url) => { const u = url.split('#')[0].split('?')[0]; if (!u.startsWith(root)) return null; const n = u.slice(root.length); return n === 'play/' ? 'play/index.html' : n; };
const key = (n, mark) => `${root}${n}?v=${mark}`;
const markOf = async (d) => [...new Uint8Array(await crypto.subtle.digest('SHA-256', d))].slice(0, 6).map((x) => x.toString(16).padStart(2, '0')).join('');

/** A file from the shelf, or from the network and then onto the shelf. What does not match the list is passed on, but not kept. */
async function serve(n, request) {
  const b = await open(), f = b?.files[n]; if (!f) return fetch(request); const shelf = await caches.open(STORE), old = await shelf.match(key(n, f[0])); if (old) return old;
  const r = await fetch(root + n, { cache: 'no-cache' }); if (!r.ok) return r; const d = await r.clone().arrayBuffer(); if (await markOf(d) === f[0]) try { await shelf.put(key(n, f[0]), r.clone()); } catch { /* the headset is full: it goes on without */ } return r;
}

self.addEventListener('install', () => self.skipWaiting());
self.addEventListener('activate', (e) => e.waitUntil(self.clients.claim()));
self.addEventListener('fetch', (e) => {
  const q = e.request, n = q.method === 'GET' ? nameOf(q.url) : null; if (!n || n === 'play/sw.js' || n === 'play/all.json') return;
  if (q.mode === 'navigate') { if (n === 'play/index.html') e.respondWith(open(true).then(() => serve(n, q)).catch(() => fetch(q))); return; } e.respondWith(serve(n, q));
});

/** What the page asks: how much is here ("count"), and to fetch the rest ("all"). Files nobody needs any more are thrown away afterwards. */
self.addEventListener('message', (e) => {
  const port = e.ports[0]; if (!port) return; if (e.data === 'stop') { if (busy) busy.stop = true; return; }
  e.waitUntil((async () => {
    const b = await open(); if (!b) { port.postMessage({ error: 'There is no list of files.' }); return; } const shelf = await caches.open(STORE), have = new Set((await shelf.keys()).map((r) => r.url)), want = Object.entries(b.files); let bytes = 0, there = 0; const rest = [];
    for (const [n, [mark, size]] of want) { bytes += size; if (have.has(key(n, mark))) there += size; else rest.push([n, size]); } const tell = (done, error) => port.postMessage({ bytes, there, done, error }); if (e.data !== 'all') { tell(rest.length === 0); return; }
    if (busy) busy.stop = true; const me = busy = { stop: false }; let k = 0, failed = 0; await Promise.all(Array.from({ length: 5 }, async () => { while (k < rest.length && !me.stop) { const [n, size] = rest[k++]; try { const r = await serve(n, root + n); if (!r.ok) throw new Error(n); await r.arrayBuffer(); there += size; tell(false); } catch { if (++failed > 8) me.stop = true; } } }));
    if (me.stop && failed === 0) { tell(false); return; } if (failed) { tell(false, 'Some of it did not arrive. Try again with a network.'); return; } const keep = new Set(want.map(([n, [mark]]) => key(n, mark))); for (const r of await shelf.keys()) if (!keep.has(r.url)) await shelf.delete(r); tell(true);
  })());
});
