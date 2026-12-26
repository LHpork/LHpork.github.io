// Keeps a copy of the game so that it still opens without a connection. The site is asked first, every time, so changes arrive on the next visit;
// the copy steps in when there is no answer, or an error of the site's own such as 503 or 429. Other games on this site have copies of their own.
const CACHE = 'pwar-3';
const FILES = ['./', 'index.html', 'app.webmanifest', 'assets/foliage.webp', 'assets/fur.webp', 'assets/hair.webp', 'assets/plain.woff2', 'assets/stencil.woff2', 'assets/scenes.webp', 'assets/gear.webp', 'assets/looks.webp', 'assets/monkey.bin', 'assets/monkey.webp', 'assets/monkey_n.webp', 'assets/surf.webp', 'assets/surf_n.webp', 'assets/sounds.mp3', 'assets/icon-192.png', 'vendor/three.module.js', 'vendor/three.core.js', 'vendor/peerjs.min.js',
  ...['geometries/ConvexGeometry', 'math/ConvexHull'].map((f) => `vendor/addons/${f}.js`),
  ...['ape', 'arsenal', 'audio', 'battle', 'battlefield', 'bots', 'carview', 'cockpit', 'config', 'cosmetics', 'driver', 'fleet', 'flora', 'fx', 'gallery', 'game', 'garage', 'grips', 'gunsmith', 'hud', 'input', 'kit', 'lamps', 'limbs', 'lobby', 'locomotion', 'main', 'maps', 'menu', 'modes', 'monkey', 'nav', 'net', 'parade', 'player', 'rng', 'samples', 'settings', 'show', 'signs', 'sky', 'soldierview', 'solid', 'structures', 'surfaces', 'terrain', 'textures', 'ui', 'uniform', 'vec', 'voice', 'waiting', 'war', 'warboard', 'wardrobe', 'water', 'wire'].map((f) => `src/${f}.js`)];
self.addEventListener('install', (e) => e.waitUntil(caches.open(CACHE).then((c) => c.addAll(FILES)).then(() => self.skipWaiting())));
self.addEventListener('activate', (e) => e.waitUntil(caches.keys().then((k) => Promise.all(k.filter((n) => /^pwar-/.test(n) && n !== CACHE).map((n) => caches.delete(n)))).then(() => self.clients.claim())));
self.addEventListener('fetch', (e) => {
  if (e.request.method !== 'GET' || new URL(e.request.url).origin !== location.origin) return;
  const kept = () => caches.open(CACHE).then((c) => c.match(e.request, { ignoreSearch: true }));
  e.respondWith(fetch(e.request, { cache: 'no-cache' }).then(async (r) => { if (r.ok) { const c = r.clone(); caches.open(CACHE).then((k) => k.put(e.request, c)); } return r.status === 429 || r.status >= 500 ? await kept() || r : r; }).catch(async (x) => { const c = await kept(); if (c) return c; throw x; }));
});
