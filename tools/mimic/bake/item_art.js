/* Item pictures: one cartoon drawing per item, laid over the item's whole shape (the look of the belly
 * mock-up: thick dark-brown ink, flat two-tone shading lit from the top-left, white glints).
 *
 * Each drawing is made in the item's rotation-0 box, 1 unit = 1 cell. jobs_items.js bakes it once, in that
 * box (Items/item_{id}_art.png; the belly and the menu turn the sprite with the item), shrunk so its ink
 * stays inside the item's tiles (drawItemArt), and jobs_icons.js fits it in the icon square
 * (Icons/item_{id}.png, long ones turned 45 deg). The shade and light rims are offset in device pixels, not
 * in the drawing's (turned) units, so the light is top-left as baked.
 *
 * TILE is the colour of the block under the picture, by the item's first tag, so the synergy groups
 * (melee, ranged, magic) read at a glance. Each colour has a name: the blocks are baked once per colour
 * and shape (jobs_items.js), so items that share both share the sprite.
 */
'use strict';

// The GD's item types and their colours, named by type; TILE maps the demo's tags on them (beast and blade are both
// melee). The hues are the GD's tag sheet (2026-11-06), softened the same day at the user's call (the sheet's neon
// green / cyan / yellow glared): ranged is the old green again, defense and heal keep the sheet's. Melee is royal blue
// since 2026-11-09 (the user's call; brown-red before), swapped with defense's steel blue on 2026-11-10 (defense is
// the light periwinkle then); magic is purple since 2026-11-10 (cyan before); defense is teal since 2026-11-11 (the
// user's call: the periwinkle read as a second melee blue); boost is pink since 2026-11-12 (the user's call: the
// yellow block hid the yellow star row; #e8c440 before). Resource (2026-11-19, the Coin Pouch) is a leather brown, not
// gold, for the same reason.
const TILE_COLOR = {
  melee: '#3d85c6', ranged: '#5cb848', magic: '#9b6ad8', defense: '#2fae9a',
  boost: '#d0559e', explosion: '#f08a2e', heal: '#e06666', holy: '#e9e1c6', resource: '#9c6438', tan: '#c9a679',
};
const TILE = {
  beast: 'melee', blade: 'melee', ranged: 'ranged', magic: 'magic', guard: 'defense',
  heal: 'heal', holy: 'holy', gold: 'boost', boom: 'explosion', resource: 'resource',
};
// Items whose first tag in the port (Items.asset, the source of truth) is not the demo's: the Holy Bell is Holy only
// there (the demo: heal, holy); the Bullseye, the Anvil and the Spellbook are Boost since 2026-11-11 (the demo:
// ranged, blade, magic; the user's call: every item that buffs its neighbours is Boost).
const PORT_TILE = { bell: 'holy', target: 'boost', whet: 'boost', tome: 'boost' };
// Unity's MimicPalette holds these colours again by ItemTags (MimicCatalogBuilder.TypeHex, the info card): keep in step.
const tileName = (id) => PORT_TILE[id] || TILE[CFG.ITEMS[id].tags[0]] || 'tan';
const tileColor = (id) => TILE_COLOR[tileName(id)];
// the tile of one cell: inset from the cell edge and corner radius, logical px at cs 88 (item blocks and the
// belly sockets share it)
const TILE_PAD = 4, TILE_RAD = 11;

function mixColor(a, b, t) {
  const p = (c) => [1, 3, 5].map(i => parseInt(c.slice(i, i + 2), 16));
  const x = p(a), y = p(b);
  return '#' + x.map((v, i) => Math.round(v + (y[i] - v) * t).toString(16).padStart(2, '0')).join('');
}

const ART_INK = '#2a1810';
const ART_LINE = 0.022;   // ink between parts, in cells
const ART_EDGE = 0.03;    // ink round the whole picture
// In the belly a picture keeps its ink this far inside its cell box (cells): the tile's inset (TILE_PAD)
// plus a breath, so nothing spills over the tile edge. drawItemArt shrinks it about the box centre to fit.
const ART_FIT = 0.1;
const ART_SHADE = 0.075;  // shade rim, bottom-right
const ART_LIGHT = 0.045;  // light rim, top-left

// [base, shade, light]
const MAT = {
  steel: ['#dce5ee', '#93a4b9', '#ffffff'],
  blade: ['#b7c5d5', '#7a8ba1', '#eef3f8'],
  iron: ['#7f8b9b', '#4f5868', '#b1bccb'],
  gold: ['#f9c84b', '#cf8a1a', '#fff2a8'],
  goldDeep: ['#e5a42c', '#a8670f', '#f9d27c'],
  wood: ['#c27d43', '#82491f', '#e8ad70'],
  woodDark: ['#8d5329', '#5a311a', '#b67a44'],
  leather: ['#80472a', '#4d2716', '#ad6a42'],
  wrap: ['#d5432f', '#97211c', '#ff8b6e'],
  ivory: ['#fbf3df', '#d2bf96', '#ffffff'],
  gum: ['#ee7189', '#b43a56', '#ffb3c2'],
  paper: ['#fbf0d6', '#d6bf90', '#ffffff'],
  cover: ['#3d5fcf', '#24398c', '#809ff3'],
  glass: ['#e3f5f8', '#a3c9d3', '#ffffff'],
  potion: ['#e9304a', '#a2122e', '#ff8a98'],
  orb: ['#5e8ff3', '#3350b6', '#abc8ff'],
  fire: ['#ff8c1f', '#d9461a', '#ffd84f'],
  flameCore: ['#ffe066', '#ffb02a', '#fff7c4'],
  bomb: ['#3e4452', '#1f232b', '#7d889c'],
  rope: ['#d8af74', '#9a7240', '#f4d6a0'],
  stone: ['#a1aab4', '#68717c', '#d4dbe2'],
  stoneDark: ['#7b848f', '#525a64', '#a7b0ba'],
  bone: ['#f2ede1', '#b4a6c6', '#ffffff'],
  wax: ['#f8eecd', '#d6c08a', '#ffffff'],
  scale: ['#4cc070', '#267a4a', '#adf0ae'],
  scalePlate: ['#2f8a52', '#1d5a36', '#4fb070'],
  gem: ['#56c9ff', '#2a80d4', '#c7f0ff'],
  straw: ['#f4ead0', '#cbb98f', '#ffffff'],
  target: ['#e3443b', '#a11e25', '#ff8f7a'],
  tnt: ['#e2433a', '#9e1f22', '#ff9580'],
  leaf: ['#6ccf4f', '#3b8a2c', '#b8f59a'],
  bag: ['#b9753f', '#7c4520', '#dda06a'],
  violet: ['#3b1a4f', '#24102f', '#5a2d73'],
};

// ---------------------------------------------------------------- painter
function artLayer(g) {
  const c = makeCanvas(g.canvas.width, g.canvas.height), l = c.getContext('2d');
  l.setTransform(g.getTransform());
  return l;
}
// device px per drawing unit
function artUnit(g) { const m = g.getTransform(); return Math.hypot(m.a, m.b); }
function artBlit(dst, src, op) {
  dst.save(); dst.setTransform(1, 0, 0, 1, 0, 0);
  if (op) dst.globalCompositeOperation = op;
  dst.drawImage(src.canvas || src, 0, 0);
  dst.restore();
}
function artTint(src, color) {
  const s = src.canvas || src, c = makeCanvas(s.width, s.height), x = c.getContext('2d');
  x.drawImage(s, 0, 0); x.globalCompositeOperation = 'source-in'; x.fillStyle = color; x.fillRect(0, 0, c.width, c.height);
  return c;
}
// ink r device px wide round everything on src, painted on dst (the silhouette stamped round a circle)
function artOutline(dst, src, r, color) {
  if (r <= 0) return;
  const t = artTint(src, color), n = Math.max(12, Math.ceil(r * 3));
  dst.save(); dst.setTransform(1, 0, 0, 1, 0, 0);
  for (const rr of [r, r * 0.66, r * 0.33]) for (let i = 0; i < n; i++) {
    const a = i / n * Math.PI * 2;
    dst.drawImage(t, Math.cos(a) * rr, Math.sin(a) * rr);
  }
  dst.restore();
}
// mask in colour on l, less the mask moved (dx, dy) device px: the rim on the far side of the move
function artRim(l, mask, color, dx, dy) {
  const b = artLayer(l);
  b.fillStyle = b.strokeStyle = color; mask(b);
  const m = b.getTransform();
  b.setTransform(m.a, m.b, m.c, m.d, m.e + dx, m.f + dy);
  b.globalCompositeOperation = 'destination-out'; b.fillStyle = b.strokeStyle = '#000'; mask(b);
  artBlit(l, b, 'source-atop');
}

/* One part: `mask` fills / strokes with whatever style is set, `mat` = [base, shade, light].
 * o.detail(l) paints over the part, clipped to it; o.line = ink width (cells, 0 = none);
 * o.shade / o.light = false to skip a rim; o.sd / o.ld = rim widths. */
function part(g, mask, mat, o = {}) {
  const [base, shade, light] = mat, u = artUnit(g), l = artLayer(g);
  l.fillStyle = l.strokeStyle = base; mask(l);
  const sd = (o.sd || ART_SHADE) * u, ld = (o.ld || ART_LIGHT) * u;
  if (o.shade !== false) artRim(l, mask, shade, -sd, -sd);
  if (o.light !== false) artRim(l, mask, light, ld, ld);
  if (o.detail) { l.save(); l.globalCompositeOperation = 'source-atop'; o.detail(l); l.restore(); }
  artOutline(g, l, (o.line == null ? ART_LINE : o.line) * u, ART_INK);
  artBlit(g, l);
}

// the whole picture of an item, in its rotation-0 box, with the outer ink, as drawn (the icon square uses it)
function paintItemArt(g, id) {
  const l = artLayer(g);
  ITEM_ART[id](l);
  artOutline(g, l, ART_EDGE * artUnit(g), ART_INK);
  artBlit(g, l);
}

// the scale about the box centre that brings the picture's ink ART_FIT inside its box (at most 1), measured
// once per item on a rotation-0 bake at 100 px per cell
const ART_SCALE = {};
function artScale(id) {
  if (ART_SCALE[id] != null) return ART_SCALE[id];
  const b = U.bounds(CFG.ITEMS[id].shape), P = 100, M = 1;
  const cv = makeCanvas((b.w + 2 * M) * P, (b.h + 2 * M) * P), g = cv.getContext('2d');
  g.setTransform(P, 0, 0, P, M * P, M * P);
  paintItemArt(g, id);
  const r = alphaBounds(cv, 0);
  const x0 = r.x / P - M, y0 = r.y / P - M, x1 = (r.x + r.w) / P - M, y1 = (r.y + r.h) / P - M;
  const cx = b.w / 2, cy = b.h / 2;
  const fit = (room, reach) => reach > 0 ? room / reach : 1;
  return (ART_SCALE[id] = Math.min(1, fit(cx - ART_FIT, cx - x0), fit(cx - ART_FIT, x1 - cx), fit(cy - ART_FIT, cy - y0), fit(cy - ART_FIT, y1 - cy)));
}

// the picture as the belly shows it: shrunk to keep inside the item's tiles
function drawItemArt(g, id) {
  const b = U.bounds(CFG.ITEMS[id].shape), s = artScale(id);
  g.save();
  g.translate(b.w / 2, b.h / 2); g.scale(s, s); g.translate(-b.w / 2, -b.h / 2);
  paintItemArt(g, id);
  g.restore();
}

// ---------------------------------------------------------------- mask builders (units = cells)
const TAU = Math.PI * 2;
const rr = (x, y, w, h, r) => (g) => { g.beginPath(); g.roundRect(x, y, w, h, r); g.fill(); };
const disc = (x, y, r) => (g) => { g.beginPath(); g.arc(x, y, r, 0, TAU); g.fill(); };
const oval = (x, y, rx, ry, a) => (g) => { g.beginPath(); g.ellipse(x, y, rx, ry, a || 0, 0, TAU); g.fill(); };
const poly = (...pts) => (g) => { g.beginPath(); pts.forEach(([x, y], i) => i ? g.lineTo(x, y) : g.moveTo(x, y)); g.closePath(); g.fill(); };
const shape = (fn) => (g) => { g.beginPath(); fn(g); g.closePath(); g.fill(); };
const bar = (w, fn) => (g) => { g.beginPath(); fn(g); g.lineWidth = w; g.lineCap = 'round'; g.lineJoin = 'round'; g.stroke(); };
const turned = (x, y, a, mask) => (g) => { g.save(); g.translate(x, y); g.rotate(a); mask(g); g.restore(); };
const both = (...masks) => (g) => masks.forEach(m => m(g));
// a filled path with its corners rounded by a stroke of the same colour
const soft = (fn, w) => (g) => { g.beginPath(); fn(g); g.closePath(); g.fill(); g.lineJoin = 'round'; g.lineWidth = w; g.stroke(); };
// a heart centred on (x, y), about w wide
const heartMask = (x, y, w) => shape((g) => {
  const s = w / 0.6;
  const P = (px, py) => [x + (px - 0.5) * s, y + (py - 0.54) * s];
  g.moveTo(...P(0.5, 0.84));
  g.bezierCurveTo(...P(0.14, 0.62), ...P(0.18, 0.26), ...P(0.36, 0.26));
  g.bezierCurveTo(...P(0.44, 0.26), ...P(0.5, 0.32), ...P(0.5, 0.38));
  g.bezierCurveTo(...P(0.5, 0.32), ...P(0.56, 0.26), ...P(0.64, 0.26));
  g.bezierCurveTo(...P(0.82, 0.26), ...P(0.86, 0.62), ...P(0.5, 0.84));
});

// details: plain strokes and fills in a given colour
function ink(g, color, w, fn) {
  g.save(); g.beginPath(); fn(g); g.strokeStyle = color; g.lineWidth = w; g.lineCap = 'round'; g.lineJoin = 'round'; g.stroke(); g.restore();
}
function blob(g, color, fn) { g.save(); g.beginPath(); fn(g); g.fillStyle = color; g.fill(); g.restore(); }
const GLINT = 'rgba(255,255,255,.9)';
const glint = (g, x, y, rx, ry, a) => blob(g, GLINT, (g) => g.ellipse(x, y, rx, ry, a || 0, 0, TAU));
function star(g, x, y, r, inner, n) {
  for (let i = 0; i < n * 2; i++) {
    const a = -Math.PI / 2 + i * Math.PI / n, d = i % 2 ? r * inner : r;
    if (i) g.lineTo(x + Math.cos(a) * d, y + Math.sin(a) * d); else g.moveTo(x + Math.cos(a) * d, y + Math.sin(a) * d);
  }
  g.closePath();
}

// ---------------------------------------------------------------- the items
const ITEM_ART = {
  // 1x1: a big molar, crown up (the mock-up's tooth)
  fang(g) {
    part(g, shape((g) => {
      g.moveTo(0.2, 0.38); g.bezierCurveTo(0.14, 0.12, 0.38, 0.06, 0.5, 0.18); g.bezierCurveTo(0.62, 0.06, 0.86, 0.12, 0.8, 0.38);
      g.bezierCurveTo(0.78, 0.5, 0.74, 0.56, 0.72, 0.66); g.bezierCurveTo(0.7, 0.8, 0.67, 0.9, 0.61, 0.9); g.bezierCurveTo(0.55, 0.9, 0.55, 0.72, 0.5, 0.66);
      g.bezierCurveTo(0.45, 0.72, 0.45, 0.9, 0.39, 0.9); g.bezierCurveTo(0.33, 0.9, 0.3, 0.8, 0.28, 0.66); g.bezierCurveTo(0.26, 0.56, 0.22, 0.5, 0.2, 0.38);
    }), MAT.ivory, {
      detail: (g) => {
        ink(g, GLINT, 0.055, (g) => { g.moveTo(0.27, 0.36); g.quadraticCurveTo(0.26, 0.2, 0.38, 0.18); });
        ink(g, MAT.ivory[1], 0.03, (g) => { g.moveTo(0.42, 0.3); g.quadraticCurveTo(0.5, 0.36, 0.58, 0.3); });
      },
    });
  },

  // 1x1: a short dagger, point to the top-right
  dagger(g) {
    const t = (m) => turned(0.5, 0.5, Math.PI / 4, m);
    part(g, t(poly([0, -0.6], [0.105, -0.42], [0.105, 0.07], [-0.105, 0.07], [-0.105, -0.42])), MAT.steel, {
      detail: (g) => { g.save(); g.translate(0.5, 0.5); g.rotate(Math.PI / 4); ink(g, MAT.steel[1], 0.03, (g) => { g.moveTo(0, -0.46); g.lineTo(0, 0.04); }); g.restore(); },
    });
    part(g, t(rr(-0.06, 0.15, 0.12, 0.27, 0.03)), MAT.leather, {
      detail: (g) => { g.save(); g.translate(0.5, 0.5); g.rotate(Math.PI / 4); for (const y of [0.22, 0.3, 0.38]) ink(g, MAT.leather[1], 0.022, (g) => { g.moveTo(-0.06, y); g.lineTo(0.06, y - 0.04); }); g.restore(); },
    });
    part(g, t(rr(-0.24, 0.06, 0.48, 0.11, 0.05)), MAT.gold);
    part(g, t(disc(0, 0.48, 0.075)), MAT.gold);
  },

  // 1x3: a long sword, point up
  sword(g) {
    part(g, poly([0.5, 0.1], [0.67, 0.32], [0.67, 2.0], [0.33, 2.0], [0.33, 0.32]), MAT.steel, {
      detail: (g) => { ink(g, MAT.steel[1], 0.06, (g) => { g.moveTo(0.5, 0.42); g.lineTo(0.5, 1.92); }); ink(g, GLINT, 0.035, (g) => { g.moveTo(0.4, 0.4); g.lineTo(0.4, 1.4); }); },
    });
    part(g, rr(0.42, 2.08, 0.16, 0.6, 0.05), MAT.wrap, {
      detail: (g) => { for (let y = 2.16; y < 2.66; y += 0.11) ink(g, MAT.wrap[1], 0.03, (g) => { g.moveTo(0.42, y); g.lineTo(0.58, y + 0.06); }); },
    });
    part(g, shape((g) => {
      g.moveTo(0.1, 1.95); g.quadraticCurveTo(0.5, 2.05, 0.9, 1.95); g.lineTo(0.9, 2.07);
      g.quadraticCurveTo(0.5, 2.19, 0.1, 2.07);
    }), MAT.gold, { detail: (g) => blob(g, MAT.wrap[0], (g) => g.arc(0.5, 2.07, 0.045, 0, TAU)) });
    part(g, disc(0.5, 2.76, 0.09), MAT.gold, { detail: (g) => glint(g, 0.47, 2.72, 0.035, 0.025) });
  },

  // 2x2 L (top row + left column): a battle axe, head to the right
  axe(g) {
    part(g, rr(0.4, 0.12, 0.2, 1.74, 0.08), MAT.wood, {
      detail: (g) => ink(g, MAT.wood[1], 0.025, (g) => { g.moveTo(0.47, 0.9); g.lineTo(0.47, 1.3); }),
    });
    part(g, rr(0.37, 1.42, 0.26, 0.42, 0.07), MAT.leather, {
      detail: (g) => { for (const y of [1.52, 1.64, 1.76]) ink(g, MAT.leather[1], 0.025, (g) => { g.moveTo(0.37, y); g.lineTo(0.63, y - 0.05); }); },
    });
    part(g, shape((g) => {
      g.moveTo(0.55, 0.26); g.lineTo(1.0, 0.3); g.bezierCurveTo(1.22, 0.18, 1.42, 0.11, 1.6, 0.12);
      g.bezierCurveTo(1.92, 0.33, 1.92, 0.67, 1.6, 0.88); g.bezierCurveTo(1.42, 0.89, 1.22, 0.82, 1.0, 0.7); g.lineTo(0.55, 0.74);
    }), MAT.blade, {
      detail: (g) => {
        blob(g, MAT.steel[0], (g) => { g.moveTo(1.5, 0.1); g.bezierCurveTo(1.96, 0.32, 1.96, 0.68, 1.5, 0.9); g.bezierCurveTo(1.72, 0.64, 1.72, 0.36, 1.5, 0.1); });
        ink(g, MAT.blade[1], 0.025, (g) => { g.moveTo(1.5, 0.12); g.bezierCurveTo(1.72, 0.36, 1.72, 0.64, 1.5, 0.88); });
        ink(g, GLINT, 0.04, (g) => { g.moveTo(1.65, 0.24); g.bezierCurveTo(1.8, 0.4, 1.8, 0.6, 1.65, 0.76); });
      },
    });
    part(g, rr(0.32, 0.14, 0.36, 0.72, 0.07), MAT.iron, { detail: (g) => { blob(g, MAT.iron[2], (g) => g.arc(0.5, 0.3, 0.04, 0, TAU)); blob(g, MAT.iron[2], (g) => g.arc(0.5, 0.7, 0.04, 0, TAU)); } });
  },

  // 1x2: a recurve bow, string on the right
  bow(g) {
    part(g, bar(0.035, (g) => { g.moveTo(0.68, 0.16); g.lineTo(0.68, 1.84); }), ['#f3ead6', '#c9bd9f', '#ffffff'], { line: 0.022, shade: false, light: false });
    part(g, shape((g) => {
      g.moveTo(0.7, 0.12); g.quadraticCurveTo(-0.4, 1.0, 0.7, 1.88); g.lineTo(0.66, 1.8); g.quadraticCurveTo(-0.12, 1.0, 0.66, 0.2);
    }), MAT.wood, { detail: (g) => ink(g, GLINT, 0.03, (g) => { g.moveTo(0.42, 0.34); g.quadraticCurveTo(0.2, 0.6, 0.18, 0.84); }) });
    part(g, disc(0.7, 0.14, 0.06), MAT.woodDark);
    part(g, disc(0.7, 1.86, 0.06), MAT.woodDark);
    part(g, rr(0.06, 0.84, 0.26, 0.32, 0.06), MAT.leather, {
      detail: (g) => { for (const y of [0.92, 1.0, 1.08]) ink(g, MAT.leather[1], 0.022, (g) => { g.moveTo(0.06, y); g.lineTo(0.32, y); }); },
    });
    part(g, oval(0.6, 0.4, 0.11, 0.05, -0.9), MAT.leaf);
    part(g, oval(0.46, 0.3, 0.1, 0.045, -0.3), MAT.leaf);
  },

  // 3x2 T (top row + middle below): a trident, prongs up
  trident(g) {
    part(g, rr(1.41, 0.8, 0.18, 1.08, 0.08), MAT.woodDark, {
      detail: (g) => { for (const y of [1.3, 1.5, 1.7]) ink(g, MAT.woodDark[1], 0.025, (g) => { g.moveTo(1.41, y); g.lineTo(1.59, y - 0.05); }); },
    });
    const head = (x, top, a) => turned(x, top, a, poly([0, 0], [0.19, 0.3], [0.08, 0.27], [0.08, 0.5], [-0.08, 0.5], [-0.08, 0.27], [-0.19, 0.3]));
    part(g, head(0.42, 0.1, -0.18), MAT.gold);
    part(g, head(2.58, 0.1, 0.18), MAT.gold);
    part(g, shape((g) => {
      g.moveTo(0.3, 0.5); g.quadraticCurveTo(0.42, 0.86, 1.5, 0.86); g.quadraticCurveTo(2.58, 0.86, 2.7, 0.5);
      g.lineTo(2.48, 0.5); g.quadraticCurveTo(2.4, 0.66, 1.5, 0.66); g.quadraticCurveTo(0.6, 0.66, 0.52, 0.5);
    }), MAT.gold, { detail: (g) => ink(g, GLINT, 0.03, (g) => { g.moveTo(0.5, 0.64); g.quadraticCurveTo(0.7, 0.76, 1.1, 0.78); }) });
    part(g, head(1.5, 0.06, 0), MAT.gold, { detail: (g) => ink(g, GLINT, 0.03, (g) => { g.moveTo(1.46, 0.18); g.lineTo(1.46, 0.5); }) });
    part(g, rr(1.42, 0.5, 0.16, 0.24, 0.03), MAT.gold, { line: 0.02 });
    part(g, rr(1.32, 0.72, 0.36, 0.16, 0.06), MAT.goldDeep, { detail: (g) => blob(g, '#4fc3ff', (g) => g.arc(1.5, 0.8, 0.045, 0, TAU)) });
  },

  // 1x2: an archery target on its stand, an arrow in the gold
  target(g) {
    part(g, bar(0.09, (g) => { g.moveTo(0.42, 0.9); g.lineTo(0.22, 1.9); }), MAT.wood);
    part(g, bar(0.09, (g) => { g.moveTo(0.58, 0.9); g.lineTo(0.78, 1.9); }), MAT.wood);
    part(g, bar(0.07, (g) => { g.moveTo(0.28, 1.6); g.lineTo(0.72, 1.6); }), MAT.woodDark);
    part(g, disc(0.5, 0.66, 0.42), MAT.straw, {
      detail: (g) => {
        blob(g, MAT.target[0], (g) => g.arc(0.5, 0.66, 0.33, 0, TAU));
        blob(g, MAT.straw[0], (g) => g.arc(0.5, 0.66, 0.23, 0, TAU));
        blob(g, MAT.target[0], (g) => g.arc(0.5, 0.66, 0.13, 0, TAU));
        for (const r of [0.33, 0.23, 0.13]) ink(g, ART_INK, 0.018, (g) => g.arc(0.5, 0.66, r, 0, TAU));
        blob(g, 'rgba(0,0,0,.18)', (g) => { g.arc(0.5, 0.66, 0.42, -0.2, Math.PI * 0.8); g.arc(0.46, 0.62, 0.4, Math.PI * 0.8, -0.2, true); });
      },
    });
    part(g, bar(0.045, (g) => { g.moveTo(0.52, 0.64); g.lineTo(0.86, 0.22); }), MAT.woodDark, { line: 0.022 });
    part(g, poly([0.86, 0.22], [0.95, 0.06], [0.98, 0.2], [0.9, 0.3]), MAT.wrap, { line: 0.022 });
    part(g, poly([0.86, 0.22], [0.7, 0.13], [0.8, 0.1], [0.92, 0.17]), MAT.wrap, { line: 0.022 });
  },

  // 1x3: a fire staff, flame up
  flame(g) {
    part(g, rr(0.42, 0.86, 0.16, 2.04, 0.07), MAT.woodDark, {
      detail: (g) => { for (let y = 1.3; y < 2.8; y += 0.32) ink(g, MAT.woodDark[2], 0.03, (g) => { g.moveTo(0.42, y); g.quadraticCurveTo(0.5, y - 0.1, 0.58, y - 0.14); }); },
    });
    part(g, rr(0.38, 2.3, 0.24, 0.12, 0.04), MAT.gold);
    part(g, shape((g) => {
      g.moveTo(0.52, 0.04); g.bezierCurveTo(0.64, 0.22, 0.86, 0.34, 0.82, 0.58); g.bezierCurveTo(0.8, 0.78, 0.64, 0.86, 0.5, 0.86);
      g.bezierCurveTo(0.36, 0.86, 0.2, 0.78, 0.18, 0.58); g.bezierCurveTo(0.16, 0.4, 0.3, 0.36, 0.34, 0.2); g.bezierCurveTo(0.42, 0.3, 0.46, 0.18, 0.52, 0.04);
    }), MAT.fire);
    part(g, shape((g) => {
      g.moveTo(0.52, 0.36); g.bezierCurveTo(0.6, 0.48, 0.7, 0.56, 0.66, 0.68); g.bezierCurveTo(0.62, 0.78, 0.38, 0.78, 0.34, 0.68); g.bezierCurveTo(0.32, 0.56, 0.44, 0.5, 0.52, 0.36);
    }), MAT.flameCore, { line: 0, shade: false });
    part(g, bar(0.09, (g) => { g.moveTo(0.18, 0.5); g.quadraticCurveTo(0.2, 0.96, 0.5, 0.96); g.quadraticCurveTo(0.8, 0.96, 0.82, 0.5); }), MAT.gold);
  },

  // 1x1: a lightning orb on a little stand
  orb(g) {
    part(g, poly([0.28, 0.92], [0.72, 0.92], [0.63, 0.76], [0.37, 0.76]), MAT.gold);
    part(g, disc(0.5, 0.46, 0.34), MAT.orb, {
      detail: (g) => {
        blob(g, '#ffe14a', (g) => { g.moveTo(0.56, 0.18); g.lineTo(0.36, 0.5); g.lineTo(0.5, 0.5); g.lineTo(0.42, 0.76); g.lineTo(0.66, 0.4); g.lineTo(0.52, 0.4); g.lineTo(0.62, 0.18); g.closePath(); });
        ink(g, ART_INK, 0.022, (g) => { g.moveTo(0.56, 0.18); g.lineTo(0.36, 0.5); g.lineTo(0.5, 0.5); g.lineTo(0.42, 0.76); g.lineTo(0.66, 0.4); g.lineTo(0.52, 0.4); g.lineTo(0.62, 0.18); g.closePath(); });
        glint(g, 0.33, 0.3, 0.07, 0.04, -0.6);
      },
    });
  },

  // 2x1: an open spellbook
  tome(g) {
    part(g, shape((g) => {
      g.moveTo(0.08, 0.3); g.lineTo(0.94, 0.26); g.lineTo(1.0, 0.32); g.lineTo(1.06, 0.26); g.lineTo(1.92, 0.3);
      g.lineTo(1.92, 0.88); g.lineTo(1.06, 0.88); g.lineTo(1.0, 0.94); g.lineTo(0.94, 0.88); g.lineTo(0.08, 0.88);
    }), MAT.cover);
    const page = (s) => shape((g) => {
      g.moveTo(1.0, 0.24); g.quadraticCurveTo(1 + s * 0.42, 0.08, 1 + s * 0.85, 0.18); g.lineTo(1 + s * 0.85, 0.82);
      g.quadraticCurveTo(1 + s * 0.42, 0.72, 1.0, 0.86);
    });
    const lines = (s) => (g) => { for (const y of [0.34, 0.46, 0.58, 0.7]) ink(g, '#b89c74', 0.022, (g) => { g.moveTo(1 + s * 0.16, y); g.quadraticCurveTo(1 + s * 0.4, y - 0.06, 1 + s * 0.7, y - 0.02); }); };
    part(g, page(-1), MAT.paper, { detail: lines(-1) });
    part(g, page(1), MAT.paper, {
      detail: (g) => {
        lines(1)(g);
        blob(g, '#a05ae8', (g) => star(g, 1.44, 0.5, 0.17, 0.42, 4));
        ink(g, ART_INK, 0.02, (g) => star(g, 1.44, 0.5, 0.17, 0.42, 4));
      },
    });
    part(g, poly([0.95, 0.84], [1.05, 0.84], [1.05, 0.98], [1.0, 0.93], [0.95, 0.98]), MAT.wrap, { line: 0.022 });
  },

  // 2x2: a round wooden shield with an iron rim and boss
  shield(g) {
    part(g, disc(1, 1, 0.9), MAT.steel, {
      detail: (g) => { for (let i = 0; i < 8; i++) { const a = i / 8 * TAU + 0.39; blob(g, MAT.steel[1], (g) => g.arc(1 + Math.cos(a) * 0.82, 1 + Math.sin(a) * 0.82, 0.04, 0, TAU)); } },
    });
    part(g, disc(1, 1, 0.72), MAT.wood, {
      detail: (g) => {
        for (const x of [0.6, 1.0, 1.4]) ink(g, MAT.wood[1], 0.03, (g) => { g.moveTo(x, 0.2); g.lineTo(x, 1.8); });
        ink(g, MAT.wood[1], 0.022, (g) => { g.moveTo(0.78, 0.5); g.quadraticCurveTo(0.82, 0.7, 0.78, 0.86); });
        ink(g, MAT.wood[1], 0.022, (g) => { g.moveTo(1.22, 1.2); g.quadraticCurveTo(1.18, 1.36, 1.22, 1.5); });
      },
    });
    part(g, disc(1, 1, 0.25), MAT.steel, { detail: (g) => glint(g, 0.92, 0.92, 0.08, 0.05, -0.6) });
  },

  // 1x1: a round red potion with a cork
  potion(g) {
    const body = both(disc(0.5, 0.6, 0.32), rr(0.4, 0.16, 0.2, 0.3, 0.03));
    part(g, body, MAT.glass);
    part(g, (g) => { g.save(); g.beginPath(); g.rect(0, 0.46, 1, 1); g.clip(); g.beginPath(); g.arc(0.5, 0.6, 0.255, 0, TAU); g.fill(); g.restore(); }, MAT.potion, { line: 0.02 });
    part(g, rr(0.36, 0.19, 0.28, 0.07, 0.03), MAT.glass, { line: 0.022 });
    part(g, rr(0.39, 0.06, 0.22, 0.14, 0.04), MAT.wood);
    glint(g, 0.38, 0.5, 0.06, 0.035, -0.7);
    glint(g, 0.66, 0.72, 0.025, 0.025);
  },

  // 3x2 (middle top + bottom row): a holy bell
  bell(g) {
    part(g, bar(0.08, (g) => g.arc(1.5, 0.24, 0.13, Math.PI * 0.85, Math.PI * 2.15)), MAT.goldDeep);
    part(g, disc(1.5, 1.78, 0.09), MAT.goldDeep);
    part(g, shape((g) => {
      g.moveTo(1.15, 0.5); g.bezierCurveTo(1.15, 0.22, 1.85, 0.22, 1.85, 0.5); g.bezierCurveTo(1.86, 0.8, 1.86, 0.98, 1.97, 1.12);
      g.bezierCurveTo(2.2, 1.38, 2.5, 1.5, 2.8, 1.58);
      g.lineTo(2.8, 1.66); g.quadraticCurveTo(1.5, 1.78, 0.2, 1.66); g.lineTo(0.2, 1.58);
      g.bezierCurveTo(0.5, 1.5, 0.8, 1.38, 1.03, 1.12); g.bezierCurveTo(1.14, 0.98, 1.14, 0.8, 1.15, 0.5);
    }), MAT.gold, {
      detail: (g) => {
        ink(g, MAT.gold[1], 0.035, (g) => { g.moveTo(1.13, 0.8); g.quadraticCurveTo(1.5, 0.9, 1.87, 0.8); });
        ink(g, GLINT, 0.05, (g) => { g.moveTo(1.3, 0.42); g.quadraticCurveTo(1.24, 0.8, 1.06, 1.12); });
      },
    });
    part(g, shape((g) => { g.moveTo(0.14, 1.56); g.quadraticCurveTo(1.5, 1.7, 2.86, 1.56); g.lineTo(2.86, 1.7); g.quadraticCurveTo(1.5, 1.84, 0.14, 1.7); }), MAT.goldDeep);
  },

  // 1x1: a war crown (id coin: the item was the demo's money bag, 2026-11-05), three spikes and a jewelled band
  coin(g) {
    part(g, poly([0.14, 0.72], [0.12, 0.3], [0.32, 0.5], [0.5, 0.2], [0.68, 0.5], [0.88, 0.3], [0.86, 0.72]), MAT.gold, {
      detail: (g) => {
        ink(g, MAT.gold[1], 0.03, (g) => { g.moveTo(0.5, 0.3); g.lineTo(0.5, 0.62); });
        ink(g, GLINT, 0.04, (g) => { g.moveTo(0.2, 0.42); g.lineTo(0.21, 0.6); });
      },
    });
    for (const [x, y, r] of [[0.12, 0.27, 0.06], [0.5, 0.16, 0.065], [0.88, 0.27, 0.06]]) part(g, disc(x, y, r), MAT.gold);
    part(g, rr(0.1, 0.62, 0.8, 0.22, 0.06), MAT.goldDeep, {
      detail: (g) => {
        blob(g, MAT.wrap[0], (g) => g.arc(0.5, 0.73, 0.065, 0, TAU));
        ink(g, ART_INK, 0.018, (g) => g.arc(0.5, 0.73, 0.065, 0, TAU));
        for (const x of [0.27, 0.73]) {
          blob(g, MAT.gem[0], (g) => g.arc(x, 0.73, 0.045, 0, TAU));
          ink(g, ART_INK, 0.016, (g) => g.arc(x, 0.73, 0.045, 0, TAU));
        }
        glint(g, 0.48, 0.71, 0.022, 0.016, -0.5);
      },
    });
  },

  // 1x1: a golden pocket watch at ten past ten (id gem: the item was the demo's cut gem, 2026-11-05)
  gem(g) {
    part(g, bar(0.05, (g) => g.arc(0.5, 0.13, 0.075, 0, TAU)), MAT.goldDeep);
    part(g, rr(0.43, 0.17, 0.14, 0.11, 0.035), MAT.goldDeep);
    part(g, disc(0.5, 0.6, 0.34), MAT.gold, {
      detail: (g) => {
        ink(g, MAT.gold[1], 0.03, (g) => g.arc(0.5, 0.6, 0.3, 0, TAU));
        glint(g, 0.3, 0.42, 0.05, 0.025, -0.8);
      },
    });
    part(g, disc(0.5, 0.6, 0.26), MAT.ivory, {
      line: 0.02,
      detail: (g) => {
        for (let i = 0; i < 12; i++) {
          const a = i / 12 * TAU, r0 = i % 3 === 0 ? 0.17 : 0.2, s = Math.sin(a), c = Math.cos(a);
          ink(g, ART_INK, i % 3 === 0 ? 0.03 : 0.018, (g) => { g.moveTo(0.5 + s * r0, 0.6 - c * r0); g.lineTo(0.5 + s * 0.235, 0.6 - c * 0.235); });
        }
        ink(g, ART_INK, 0.034, (g) => { g.moveTo(0.5, 0.6); g.lineTo(0.5 - 0.12 * Math.sin(Math.PI / 3), 0.6 - 0.12 * Math.cos(Math.PI / 3)); });
        ink(g, ART_INK, 0.026, (g) => { g.moveTo(0.5, 0.6); g.lineTo(0.5 + 0.18 * Math.sin(Math.PI / 3), 0.6 - 0.18 * Math.cos(Math.PI / 3)); });
        blob(g, MAT.goldDeep[0], (g) => g.arc(0.5, 0.6, 0.03, 0, TAU));
      },
    });
  },

  // 2x1: a smith's anvil, horn to the left, sparks off the face (id whet: the item was the demo's whetstone,
  // 2026-11-05)
  whet(g) {
    part(g, shape((g) => {
      g.moveTo(0.08, 0.3); g.quadraticCurveTo(0.42, 0.24, 0.6, 0.22); g.lineTo(1.84, 0.22); g.lineTo(1.84, 0.44);
      g.lineTo(1.46, 0.46); g.quadraticCurveTo(1.32, 0.52, 1.32, 0.66); g.lineTo(1.6, 0.7); g.lineTo(1.64, 0.86);
      g.lineTo(0.46, 0.86); g.lineTo(0.5, 0.7); g.lineTo(0.78, 0.66); g.quadraticCurveTo(0.78, 0.52, 0.62, 0.46);
      g.quadraticCurveTo(0.36, 0.4, 0.08, 0.3);
    }), MAT.iron, {
      detail: (g) => {
        blob(g, MAT.steel[0], (g) => { g.moveTo(0.42, 0.25); g.quadraticCurveTo(0.5, 0.22, 0.6, 0.22); g.lineTo(1.84, 0.22); g.lineTo(1.84, 0.29); g.lineTo(0.6, 0.29); g.closePath(); });
        ink(g, MAT.iron[1], 0.025, (g) => { g.moveTo(0.42, 0.3); g.lineTo(1.84, 0.3); });
        ink(g, GLINT, 0.035, (g) => { g.moveTo(0.8, 0.25); g.lineTo(1.4, 0.25); });
        blob(g, MAT.iron[1], (g) => g.rect(1.6, 0.25, 0.08, 0.04));
        ink(g, MAT.iron[1], 0.025, (g) => { g.moveTo(0.5, 0.72); g.lineTo(1.6, 0.72); });
      },
    });
    blob(g, '#ffe14a', (g) => star(g, 1.24, 0.12, 0.13, 0.38, 4));
    ink(g, ART_INK, 0.02, (g) => star(g, 1.24, 0.12, 0.13, 0.38, 4));
    blob(g, '#ffb02a', (g) => star(g, 1.48, 0.07, 0.07, 0.4, 4));
  },

  // 1x1: a round bomb, fuse lit
  bomb(g) {
    part(g, bar(0.05, (g) => { g.moveTo(0.7, 0.24); g.quadraticCurveTo(0.76, 0.06, 0.88, 0.1); }), MAT.rope, { line: 0.022 });
    part(g, disc(0.45, 0.58, 0.33), MAT.bomb, { detail: (g) => glint(g, 0.33, 0.45, 0.08, 0.045, -0.7) });
    part(g, turned(0.66, 0.31, 0.75, rr(-0.1, -0.075, 0.2, 0.15, 0.03)), MAT.iron);
    blob(g, '#ffe14a', (g) => star(g, 0.88, 0.1, 0.11, 0.4, 5));
    ink(g, ART_INK, 0.018, (g) => star(g, 0.88, 0.1, 0.11, 0.4, 5));
    blob(g, '#ff8c1f', (g) => g.arc(0.88, 0.1, 0.035, 0, TAU));
  },

  // 2x2 L (top row + right column): a pickaxe, head across the top
  pick(g) {
    part(g, rr(1.4, 0.24, 0.2, 1.62, 0.08), MAT.wood, {
      detail: (g) => ink(g, MAT.wood[1], 0.025, (g) => { g.moveTo(1.47, 0.7); g.lineTo(1.47, 1.1); }),
    });
    part(g, rr(1.37, 1.42, 0.26, 0.42, 0.07), MAT.leather, {
      detail: (g) => { for (const y of [1.52, 1.64, 1.76]) ink(g, MAT.leather[1], 0.025, (g) => { g.moveTo(1.37, y); g.lineTo(1.63, y - 0.05); }); },
    });
    part(g, shape((g) => {
      g.moveTo(0.1, 0.86); g.quadraticCurveTo(0.42, 0.02, 1.5, 0.05); g.quadraticCurveTo(1.86, 0.07, 1.93, 0.58);
      g.quadraticCurveTo(1.76, 0.34, 1.5, 0.34); g.quadraticCurveTo(0.66, 0.32, 0.1, 0.86);
    }), MAT.blade, { detail: (g) => ink(g, GLINT, 0.04, (g) => { g.moveTo(0.3, 0.6); g.quadraticCurveTo(0.6, 0.16, 1.22, 0.14); }) });
    part(g, rr(1.34, 0.06, 0.32, 0.44, 0.06), MAT.iron);
  },

  // 2x1: three sticks of dynamite and a lit fuse
  tnt(g) {
    const stick = (y) => rr(0.12, y, 1.52, 0.24, 0.06);
    const end = (y) => (g) => blob(g, MAT.tnt[2], (g) => g.ellipse(0.2, y + 0.12, 0.05, 0.09, 0, 0, TAU));
    part(g, stick(0.16), MAT.tnt, { detail: end(0.16) });
    part(g, stick(0.62), MAT.tnt, { detail: end(0.62) });
    part(g, stick(0.39), MAT.tnt, { detail: end(0.39) });
    for (const x of [0.5, 1.2]) part(g, rr(x, 0.12, 0.13, 0.78, 0.04), MAT.rope, { line: 0.024 });
    part(g, bar(0.045, (g) => { g.moveTo(1.64, 0.5); g.quadraticCurveTo(1.82, 0.5, 1.82, 0.26); }), MAT.rope, { line: 0.022 });
    blob(g, '#ffe14a', (g) => star(g, 1.83, 0.17, 0.11, 0.4, 5));
    ink(g, ART_INK, 0.018, (g) => star(g, 1.83, 0.17, 0.11, 0.4, 5));
    blob(g, '#ff8c1f', (g) => g.arc(1.83, 0.17, 0.035, 0, TAU));
  },

  // 1x1: a cursed skull with glowing eyes
  skull(g) {
    part(g, both(disc(0.5, 0.44, 0.35), rr(0.3, 0.56, 0.4, 0.32, 0.09)), MAT.bone, {
      detail: (g) => {
        for (const x of [0.37, 0.63]) {
          blob(g, MAT.violet[0], (g) => g.ellipse(x, 0.5, 0.1, 0.11, 0, 0, TAU));
          blob(g, '#d38cff', (g) => g.arc(x, 0.52, 0.04, 0, TAU));
        }
        blob(g, MAT.violet[0], (g) => { g.moveTo(0.5, 0.6); g.lineTo(0.45, 0.69); g.lineTo(0.55, 0.69); g.closePath(); });
        ink(g, MAT.bone[1], 0.022, (g) => { for (const x of [0.42, 0.5, 0.58]) { g.moveTo(x, 0.76); g.lineTo(x, 0.86); } g.moveTo(0.34, 0.76); g.lineTo(0.66, 0.76); });
        ink(g, MAT.bone[1], 0.022, (g) => { g.moveTo(0.62, 0.12); g.lineTo(0.58, 0.22); g.lineTo(0.64, 0.28); });
      },
    });
  },

  // 1x2: a holy candle in its holder
  candle(g) {
    part(g, rr(0.12, 1.66, 0.76, 0.18, 0.08), MAT.gold);
    part(g, rr(0.32, 0.62, 0.36, 1.1, 0.06), MAT.wax, {
      detail: (g) => {
        blob(g, MAT.wax[1], (g) => { g.moveTo(0.32, 0.72); g.quadraticCurveTo(0.4, 0.78, 0.42, 0.72); g.lineTo(0.44, 0.92); g.arc(0.43, 0.94, 0.03, 0, Math.PI); g.lineTo(0.4, 0.8); g.closePath(); });
        glint(g, 0.4, 1.1, 0.025, 0.2);
      },
    });
    part(g, bar(0.03, (g) => { g.moveTo(0.5, 0.62); g.lineTo(0.5, 0.5); }), MAT.woodDark, { line: 0.02 });
    part(g, shape((g) => {
      g.moveTo(0.5, 0.06); g.bezierCurveTo(0.62, 0.2, 0.7, 0.32, 0.65, 0.44); g.bezierCurveTo(0.61, 0.52, 0.39, 0.52, 0.35, 0.44);
      g.bezierCurveTo(0.3, 0.32, 0.38, 0.2, 0.5, 0.06);
    }), MAT.fire, { detail: (g) => blob(g, MAT.flameCore[0], (g) => g.ellipse(0.5, 0.38, 0.07, 0.1, 0, 0, TAU)) });
  },

  // 1x1: a coin pouch (id pouch, port only: the Resource item, 2026-11-19), a burlap sack tied with rope, a gold coin
  // stamped on its front and one more at its foot
  pouch(g) {
    part(g, poly([0.36, 0.34], [0.24, 0.12], [0.38, 0.19], [0.5, 0.09], [0.62, 0.19], [0.76, 0.12], [0.64, 0.34]), MAT.straw);
    part(g, shape((g) => { g.moveTo(0.37, 0.32); g.bezierCurveTo(0.08, 0.46, 0.08, 0.92, 0.48, 0.92); g.bezierCurveTo(0.9, 0.92, 0.9, 0.46, 0.63, 0.32); }), MAT.straw, {
      detail: (g) => {
        ink(g, MAT.straw[1], 0.025, (g) => { g.moveTo(0.3, 0.5); g.quadraticCurveTo(0.26, 0.66, 0.32, 0.8); });
        ink(g, GLINT, 0.04, (g) => { g.moveTo(0.24, 0.6); g.quadraticCurveTo(0.24, 0.5, 0.3, 0.44); });
      },
    });
    part(g, rr(0.33, 0.28, 0.34, 0.08, 0.04), MAT.rope, { line: 0.024 });
    part(g, disc(0.47, 0.63, 0.16), MAT.gold, {
      detail: (g) => {
        ink(g, MAT.gold[1], 0.026, (g) => g.arc(0.47, 0.63, 0.105, 0, TAU));
        blob(g, MAT.goldDeep[0], (g) => star(g, 0.47, 0.635, 0.06, 0.45, 5));
        glint(g, 0.4, 0.55, 0.035, 0.02, -0.7);
      },
    });
    part(g, oval(0.76, 0.84, 0.13, 0.085), MAT.goldDeep, {
      detail: (g) => ink(g, MAT.goldDeep[1], 0.02, (g) => g.ellipse(0.76, 0.84, 0.08, 0.045, 0, 0, TAU)),
    });
  },

  // 2x1: a plate of overlapping dragon scales
  scale(g) {
    const scales = (g) => {
      for (let row = 0; row < 3; row++) {
        const y = 0.12 + row * 0.24, off = row % 2 ? 0.19 : 0;
        for (let x = 0.12 + off; x < 2.1; x += 0.38) {
          const sc = (g) => { g.moveTo(x - 0.2, y); g.bezierCurveTo(x - 0.2, y + 0.22, x - 0.07, y + 0.32, x, y + 0.36); g.bezierCurveTo(x + 0.07, y + 0.32, x + 0.2, y + 0.22, x + 0.2, y); };
          blob(g, MAT.scale[0], sc);
          blob(g, MAT.scale[1], (g) => { g.moveTo(x + 0.02, y + 0.35); g.bezierCurveTo(x + 0.13, y + 0.27, x + 0.2, y + 0.16, x + 0.2, y); g.lineTo(x + 0.12, y); g.bezierCurveTo(x + 0.12, y + 0.16, x + 0.08, y + 0.27, x + 0.02, y + 0.35); });
          ink(g, MAT.scale[2], 0.03, (g) => { g.moveTo(x - 0.13, y + 0.06); g.quadraticCurveTo(x - 0.12, y + 0.16, x - 0.05, y + 0.23); });
          ink(g, ART_INK, 0.026, sc);
        }
      }
    };
    part(g, shape((g) => {
      g.moveTo(0.1, 0.32); g.quadraticCurveTo(0.1, 0.14, 0.3, 0.14); g.quadraticCurveTo(1.0, 0.04, 1.7, 0.14); g.quadraticCurveTo(1.9, 0.14, 1.9, 0.32);
      g.lineTo(1.9, 0.66); g.quadraticCurveTo(1.9, 0.86, 1.7, 0.86); g.quadraticCurveTo(1.0, 0.96, 0.3, 0.86); g.quadraticCurveTo(0.1, 0.86, 0.1, 0.66);
    }), MAT.scalePlate, { shade: false, light: false, detail: scales });
    part(g, bar(0.07, (g) => { g.moveTo(0.3, 0.14); g.quadraticCurveTo(1.0, 0.04, 1.7, 0.14); }), MAT.gold, { line: 0.022 });
  },
};
