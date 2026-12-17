/* Mimic Gobble bake harness: boots the demo's render code in a page and bakes every asset.
 *
 * Coordinates are the demo's logical 720x1280 frame. Everything is drawn at S = 2
 * (1 logical px = 2 texture px), which with PPU 200 gives 1 logical px = 0.01 unit.
 * Each job draws into a logical box, the result is alpha-cropped, and the pivot
 * (a logical point) is converted to Unity's normalized pivot (0,0 = bottom-left).
 */
'use strict';

const S = 2;
const ONLY = new URLSearchParams(location.search).get('only') || '';
const DEMO = '/mimic-gobble-fpv/js/';
const DEMO_FILES = ['config', 'util', 'audio', 'bag', 'combat', 'meta', 'game', 'scenery', 'render', 'menu'];
const JOB_FILES = ['split', 'item_art', 'talent_art', 'jobs_mutations', 'soldier_art', 'jobs_fx', 'jobs_icons', 'jobs_items', 'jobs_enemies', 'jobs_mimic', 'jobs_corridor', 'jobs_menu', 'jobs_ui'];
const JOBS = [];          // { group, run }
const MANIFEST = [];      // one row per written file
const TABLES = {};        // instance / palette tables written next to the manifest
const BAKE_LOADS = [];    // promises a job file pushes for what it must load (pictures) before any job runs

const logEl = document.getElementById('log');
function post(url, body) {
  return fetch(url, { method: 'POST', body: typeof body === 'string' ? body : JSON.stringify(body) });
}
function log(msg) { logEl.textContent += msg + '\n'; return post('/log', String(msg)); }
function fail(msg) { logEl.textContent += 'ERROR ' + msg + '\n'; return post('/error', String(msg)); }
window.addEventListener('error', (e) => fail(`${e.message} @ ${e.filename}:${e.lineno}`));
window.addEventListener('unhandledrejection', (e) => fail('unhandled: ' + (e.reason && e.reason.stack || e.reason)));

function injectScript(text, name) {
  const s = document.createElement('script');
  s.textContent = text + '\n//# sourceURL=' + name;
  document.head.appendChild(s);
}

// The demo draws emoji with system fonts (Segoe UI Emoji is not redistributable) and text
// with system-ui. Both constants are swapped for the OFL fonts loaded below; nothing else
// in the demo code is changed.
function patchFonts(src) {
  const emoji = /const EMOJI_FONT = [^\n]*;/, ui = /const UI_FONT = [^\n]*;/;
  if (!emoji.test(src) || !ui.test(src)) throw new Error('render.js font constants not found');
  return src.replace(emoji, "const EMOJI_FONT = '\"NotoEmojiBake\"';").replace(ui, "const UI_FONT = '\"NunitoBake\"';");
}

async function loadFonts() {
  const faces = [
    new FontFace('NotoEmojiBake', 'url(/tools/mimic/bake/vendor/Noto-COLRv1.ttf)'),
    new FontFace('NunitoBake', 'url(/tools/mimic/bake/vendor/Nunito-ExtraBold.ttf)', { weight: '100 850' }),
    new FontFace('NunitoBake', 'url(/tools/mimic/bake/vendor/Nunito-Black.ttf)', { weight: '851 1000' }),
  ];
  for (const f of faces) { await f.load(); document.fonts.add(f); }
}

// ---------------------------------------------------------------- canvas helpers
function makeCanvas(w, h) {
  const c = document.createElement('canvas');
  c.width = Math.max(1, Math.ceil(w)); c.height = Math.max(1, Math.ceil(h));
  return c;
}

// tight alpha bounds of a canvas, padded; null when empty
function alphaBounds(cv, pad) {
  const { width: w, height: h } = cv;
  const d = cv.getContext('2d').getImageData(0, 0, w, h).data;
  let x0 = w, y0 = h, x1 = -1, y1 = -1;
  for (let y = 0; y < h; y++) {
    const row = y * w * 4;
    for (let x = 0; x < w; x++) {
      if (d[row + x * 4 + 3] > 1) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
    }
  }
  if (x1 < 0) return null;
  pad = pad == null ? 2 : pad;
  x0 = Math.max(0, x0 - pad); y0 = Math.max(0, y0 - pad); x1 = Math.min(w - 1, x1 + pad); y1 = Math.min(h - 1, y1 + pad);
  return { x: x0, y: y0, w: x1 - x0 + 1, h: y1 - y0 + 1 };
}

/**
 * Bake one PNG.
 *   file   path under Assets/_Mimic/Art, e.g. 'Enemies/enemy_warrior.png'
 *   o.box  [x, y, w, h] logical region drawn (default 0,0,720,1280)
 *   o.pivot [lx, ly] logical point that becomes the sprite pivot (default box centre)
 *   o.crop  alpha-crop to content (default true)
 *   o.src   demo function(s) that draw it, for the manifest
 *   o.note  free text for the manifest
 *   o.scale texture px per logical px (default S)
 *   draw(ctx) draws in logical coordinates
 */
async function bake(file, o, draw) {
  const k = o.scale || S;
  const [bx, by, bw, bh] = o.box || [0, 0, 720, 1280];
  const cv = makeCanvas(bw * k, bh * k);
  const ctx = cv.getContext('2d');
  ctx.setTransform(k, 0, 0, k, -bx * k, -by * k);
  ctx.save(); draw(ctx); ctx.restore();
  const [px, py] = o.pivot || [bx + bw / 2, by + bh / 2];
  let out = cv, rect = { x: 0, y: 0, w: cv.width, h: cv.height };
  if (o.crop !== false) {
    const b = alphaBounds(cv, o.pad);
    if (!b) { await fail('empty bake: ' + file); return null; }
    // grow the crop to contain the pivot, so every pivot stays inside 0..1
    const ppx = Math.round((px - bx) * k), ppy = Math.round((py - by) * k);
    const x0 = Math.max(0, Math.min(b.x, ppx - 1)), y0 = Math.max(0, Math.min(b.y, ppy - 1));
    const x1 = Math.min(cv.width, Math.max(b.x + b.w, ppx + 1)), y1 = Math.min(cv.height, Math.max(b.y + b.h, ppy + 1));
    rect = { x: x0, y: y0, w: x1 - x0, h: y1 - y0 };
    out = makeCanvas(rect.w, rect.h);
    out.getContext('2d').drawImage(cv, rect.x, rect.y, rect.w, rect.h, 0, 0, rect.w, rect.h);
  }
  const pu = ((px - bx) * k - rect.x) / rect.w, pv = 1 - ((py - by) * k - rect.y) / rect.h;
  const row = {
    file, w: rect.w, h: rect.h, pivot: [round4(pu), round4(pv)], anchor: [round2(px), round2(py)],
    origin: [round2(bx + rect.x / k), round2(by + rect.y / k)],   // logical position of the sprite's top-left
    scale: k, src: o.src || '', note: o.note || '', group: CURRENT_GROUP,
  };
  if (o.border) row.border = o.border.map(v => Math.round(v * k));   // 9-slice, given in logical px
  if (o.crop !== false && o.border) await fail('9-slice sprite must not be cropped: ' + file);
  MANIFEST.push(row);
  await post('/save', { path: file, png: out.toDataURL('image/png').split(',')[1] });
  return row;
}

const round2 = (v) => Math.round(v * 100) / 100;
const round4 = (v) => Math.round(v * 10000) / 10000;

// Canvas proxy that swallows the first `n` fill() calls: used to leave out the
// ground shadow / boss glow that drawEnemy paints before the body (they become
// separate runtime sprites).
function skipFills(ctx, n) {
  const st = { n };
  return new Proxy(ctx, {
    get(t, k) {
      if (k === 'fill' && st.n > 0) return () => { st.n--; };
      const v = t[k];
      return typeof v === 'function' ? v.bind(t) : v;
    },
    set(t, k, v) { t[k] = v; return true; },
  });
}

// reset the demo's global state to a quiet, deterministic frame
function quietState() {
  G.time = 0; G.mouthOpen = 0; G.hurtFlash = 0; G.shake = 0;
  G.fx = []; G.texts = []; G.toasts = []; G.enemies = []; G.projs = []; G.zones = []; G.floor = [];
  G.tele = []; G.tray = []; G.mut = {}; G.speech = null; G.banner = null; G.state = 'prep';
  R.camX = 0; R.bob = 0; R.blink = 0; R.tongueT = 0; R.eyeX = 0; R.eyeY = 0;
  R.s = 1; R.dpr = 1;
}

// a deterministic Math.random for the duration of fn (the demo uses it for a few jitters)
function seeded(seed, fn) {
  const orig = Math.random;
  let s = seed >>> 0 || 1;
  Math.random = () => ((s = (s * 16807) % 2147483647) / 2147483647);
  try { return fn(); } finally { Math.random = orig; }
}

let CURRENT_GROUP = '';
function job(group, run) { JOBS.push({ group, run }); }

// ---------------------------------------------------------------- boot
(async () => {
  try {
    // Fixed-size replacement sprites need neither the legacy demo nor a rewrite of shared pivots.
    if (ONLY === 'icons-mutation') {
      injectScript(await (await fetch('jobs_mutations.js')).text(), 'jobs_mutations.js');
      CURRENT_GROUP = ONLY;
      await JOBS.find(j => j.group === ONLY).run();
      return await post('/done', '');
    }
    for (const f of DEMO_FILES) {
      let src = await (await fetch(DEMO + f + '.js')).text();
      if (f === 'render') src = patchFonts(src);
      injectScript(src, f + '.js');
    }
    // The port's belly is 6 x 4 (Rules.asset; the user's call, 2026-11-03), the demo's 6 x 5: the chest, its board, the
    // carpet and the column hexes are baked for the port's.
    CFG.LAYOUT.rows = 4;
    await loadFonts();
    for (const f of JOB_FILES) injectScript(await (await fetch(f + '.js')).text(), f + '.js');
    await Promise.all(BAKE_LOADS);
    quietState();
    let prev = [];
    if (ONLY) { try { prev = await (await fetch('out/manifest.json')).json(); } catch (e) { prev = []; } }
    for (const j of JOBS) {
      if (ONLY && !j.group.includes(ONLY)) continue;
      CURRENT_GROUP = j.group;
      const n0 = MANIFEST.length, t0 = performance.now();
      quietState();
      await j.run();
      await log(`${j.group}: ${MANIFEST.length - n0} files, ${Math.round(performance.now() - t0)} ms`);
    }
    // partial runs keep the rows of the groups they did not touch (a group that ran keeps only what it
    // wrote this time, so a file it no longer bakes drops out)
    const files = new Set(MANIFEST.map(r => r.file));
    const ran = new Set(JOBS.filter(j => !ONLY || j.group.includes(ONLY)).map(j => j.group));
    const all = prev.filter(r => !ran.has(r.group) && !files.has(r.file)).concat(MANIFEST).sort((a, b) => a.file.localeCompare(b.file));
    await post('/json', { path: 'manifest.json', data: all });
    // read by MimicArtPostprocessor: pivot, pixels-per-unit (100 per bake scale, so 1 logical px
    // is always 0.01 unit) and an optional 9-slice border [left, bottom, right, top] in texture px
    // (an array, not a map: Unity's JsonUtility cannot read dictionaries)
    const entries = all.map(r => ({ file: r.file, pivot: r.pivot, ppu: 100 * r.scale, border: r.border || [0, 0, 0, 0] }));
    await post('/json', { path: 'art:art_pivots.json', data: { entries } });
    for (const [name, data] of Object.entries(TABLES)) await post('/json', { path: 'tables/' + name + '.json', data });
  } catch (e) {
    await fail(e.stack || String(e));
  }
  await post('/done', '');
})();
