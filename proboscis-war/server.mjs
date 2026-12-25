// Serves the game on this computer, for trying out changes. Nothing else needs a server: players online connect to each other.
//   node server.mjs            http://localhost:8090
//   CERT=cert.pem KEY=key.pem  https, which headsets need for any non-localhost address
import http from 'node:http'; import https from 'node:https'; import fs from 'node:fs'; import path from 'node:path'; import { fileURLToPath } from 'node:url';
const ROOT = path.dirname(fileURLToPath(import.meta.url)), PORT = +(process.env.PORT || 8090), PUBLIC = /^\/(index\.html|app\.webmanifest|sw\.js|(src|assets|vendor|tests)\/[\w./-]+)$/;
const TYPES = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript', '.json': 'application/json', '.mjs': 'text/javascript', '.jpg': 'image/jpeg', '.mp3': 'audio/mpeg', '.woff2': 'font/woff2', '.txt': 'text/plain', '.webp': 'image/webp', '.png': 'image/png', '.webmanifest': 'application/manifest+json' };

function serve(req, res) {
  let p; try { p = decodeURIComponent(new URL(req.url, 'http://x').pathname); } catch { res.writeHead(400).end(); return; }
  if (p === '/') p = '/index.html'; if (!PUBLIC.test(p) || p.includes('..')) { res.writeHead(404).end('Not found'); return; }
  fs.readFile(path.join(ROOT, p), (e, b) => e ? res.writeHead(404).end('Not found') : res.writeHead(200, { 'content-type': TYPES[path.extname(p)] || 'application/octet-stream', 'cache-control': 'no-cache' }).end(b));
}
const { CERT, KEY } = process.env, server = CERT && KEY ? https.createServer({ cert: fs.readFileSync(CERT), key: fs.readFileSync(KEY) }, serve) : http.createServer(serve);
server.listen(PORT, () => console.log(`Proboscis War on ${CERT ? 'https' : 'http'}://localhost:${PORT}`));
