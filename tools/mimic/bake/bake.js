#!/usr/bin/env node
/* Mimic Gobble art bake: runs the demo's own canvas code in headless Chromium and writes PNGs.
 *
 *   node tools/mimic/bake/bake.js            bake everything
 *   node tools/mimic/bake/bake.js corridor   bake only the jobs whose group matches
 *
 * No npm packages. A tiny HTTP server serves the repo root (so the harness can load
 * mimic-gobble-fpv/js/*.js and the fonts without file:// CORS trouble), the harness page
 * POSTs each PNG back, and this script writes it under Assets/_Mimic/Art/.
 */
'use strict';
const http = require('http');
const fs = require('fs');
const path = require('path');
const { spawn } = require('child_process');

const REPO = path.resolve(__dirname, '..', '..', '..');
const ART = path.join(REPO, 'Assets', '_Mimic', 'Art');
const OUT = path.join(__dirname, 'out');
const filter = process.argv[2] || '';

const CHROME = [
  process.env.CHROME,
  'C:/Program Files/Google/Chrome/Application/chrome.exe',
  'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',
  'C:/Program Files/Microsoft/Edge/Application/msedge.exe',
].find(p => p && fs.existsSync(p));
if (!CHROME) { console.error('No Chrome/Edge found; set CHROME=path'); process.exit(1); }

const TYPES = { '.html': 'text/html', '.js': 'text/javascript', '.css': 'text/css', '.ttf': 'font/ttf', '.json': 'application/json', '.png': 'image/png' };

// a published path must stay inside its root: no absolute paths, no '..'
function inside(root, rel) {
  const p = path.resolve(root, rel);
  if (!p.startsWith(root + path.sep)) throw new Error('path escapes root: ' + rel);
  return p;
}

let saved = 0, errors = 0, chrome = null;
const started = Date.now();

// PNGs under Art/ that no job bakes any more: the bake never deletes, so a renamed or dropped sprite
// stays on disk (and in its atlas) until someone removes it with its .meta
function orphans() {
  let baked;
  try { baked = new Set(JSON.parse(fs.readFileSync(path.join(OUT, 'manifest.json'), 'utf8')).map(r => r.file)); } catch (e) { return; }
  const found = [];
  const walk = (dir) => {
    for (const e of fs.readdirSync(dir, { withFileTypes: true })) {
      const p = path.join(dir, e.name);
      if (e.isDirectory()) walk(p);
      else if (e.name.endsWith('.png') && !baked.has(path.relative(ART, p).split(path.sep).join('/'))) found.push(path.relative(ART, p));
    }
  };
  walk(ART);
  if (found.length) console.warn(`\n${found.length} PNG(s) under Art/ are no longer baked; delete them with their .meta:\n  ` + found.join('\n  '));
}

function finish(code) {
  console.log(`\n${saved} files written, ${errors} errors, ${((Date.now() - started) / 1000).toFixed(1)} s`);
  if (code === 0 && filter !== 'icons-mutation') orphans();
  if (chrome) chrome.kill();
  server.close();
  process.exit(code);
}

const server = http.createServer((req, res) => {
  const url = new URL(req.url, 'http://x');
  if (req.method === 'GET') {
    let file;
    try { file = inside(REPO, decodeURIComponent(url.pathname).replace(/^\/+/, '')); } catch (e) { res.writeHead(403); return res.end(); }
    fs.readFile(file, (err, buf) => {
      if (err) { res.writeHead(404); return res.end(); }
      res.writeHead(200, { 'Content-Type': TYPES[path.extname(file)] || 'application/octet-stream', 'Cache-Control': 'no-store' });
      res.end(buf);
    });
    return;
  }
  const chunks = [];
  req.on('data', c => chunks.push(c));
  req.on('end', () => {
    const body = Buffer.concat(chunks).toString('utf8');
    try {
      if (url.pathname === '/save') {          // { path: 'Enemies/enemy_x.png', png: <base64> }
        const j = JSON.parse(body);
        const file = inside(ART, j.path);
        fs.mkdirSync(path.dirname(file), { recursive: true });
        fs.writeFileSync(file, Buffer.from(j.png, 'base64'));
        saved++;
        if (saved % 50 === 0) process.stdout.write(`  ${saved}…`);
      } else if (url.pathname === '/json') {   // { path: 'out/x.json' | 'art:x.json', data }
        const j = JSON.parse(body);
        const file = j.path.startsWith('art:') ? inside(ART, j.path.slice(4)) : inside(OUT, j.path);
        fs.mkdirSync(path.dirname(file), { recursive: true });
        fs.writeFileSync(file, JSON.stringify(j.data, null, 1) + '\n');
        saved++;
      } else if (url.pathname === '/log') {
        console.log('[page] ' + body);
      } else if (url.pathname === '/error') {
        errors++; console.error('[page ERROR] ' + body);
      } else if (url.pathname === '/done') {
        res.writeHead(200); res.end();
        return finish(errors ? 1 : 0);
      }
      res.writeHead(200); res.end();
    } catch (e) {
      errors++; console.error('[server ERROR] ' + e.message);
      res.writeHead(500); res.end(e.message);
    }
  });
});

server.listen(0, '127.0.0.1', () => {
  const port = server.address().port;
  const page = `http://127.0.0.1:${port}/tools/mimic/bake/harness.html?only=${encodeURIComponent(filter)}`;
  const profile = path.join(require('os').tmpdir(), 'mimic-bake-chrome');
  console.log(`bake: ${page}\nchrome: ${CHROME}`);
  chrome = spawn(CHROME, [
    '--headless=new', '--disable-gpu', '--hide-scrollbars', '--mute-audio', '--no-first-run',
    '--no-default-browser-check', '--disable-extensions', `--user-data-dir=${profile}`,
    '--force-device-scale-factor=1', page,
  ], { stdio: 'ignore' });
  chrome.on('exit', (code) => { if (server.listening) { console.error('chrome exited early: ' + code); finish(1); } });
  setTimeout(() => { console.error('timeout'); finish(1); }, 10 * 60 * 1000);
});
