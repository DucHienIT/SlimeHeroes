/* Enemy pictures: the foes in SOLDIER_TALL are painted pictures, not the demo's drawEnemy body. Source:
 * ChatGPT sheets (project "[Hybrid Team] Lion Fantasy Artstyle", chat "Create Character Sheet",
 * 2026-11-02/03), split into source/soldiers/{name}.png.
 *
 * Each picture is placed about the enemy's centre (e.x, e.y) with its feet at y = 0.95r like R.drawEnemy, and
 * scaled so it is SOLDIER_TALL[type] * r tall (r = d.r * L.enemyDraw): 2.7 for a common foe, 3 for a boss.
 * A variant picture (SOLDIER_VARIANT: enraged, the bone pile waiting to revive) is drawn at its base
 * picture's scale, so it keeps the size it has next to it on the sheet. A flyer (d.fly) hangs 34 px over its
 * feet like the demo's; its wing ({type}_wing, root at the picture's left edge) is baked by jobs_enemies.js.
 *   walk: the legs step like the demo's (one foot down, the other up, the body still): the bottom SOLDIER_LEG r
 *   of the picture is cut at the gap between the feet (soldierSplit; the middle under a robe) and the two
 *   halves are stretched / shrunk by SOLDIER_STEP r at the feet. Nothing tilts, so every foe faces the player;
 *   hit flash: every pixel lighter than the ink turns white (the demo whitens fills and keeps the ink).
 *
 * R.drawEnemy is wrapped (installSoldierArt) so every bake that draws an enemy (Enemies/, the bestiary
 * portraits in Icons/, the menu scenes) picks the pictures up. The wrapper still paints the ground shadow as
 * its first fill, which jobs_enemies.js swallows with skipFills like the demo's own.
 */
'use strict';

// picture height in r: about 2.7 for a common foe, 3 for a boss (a few keep the size they have on their sheet)
const SOLDIER_TALL = {
  warrior: 2.754, archer: 2.592, thief: 2.484, knight: 2.9295, mage: 2.74725,
  cleric: 2.7, ogre: 2.7, miner: 2.5, sapper: 2.4, gunner: 2.7, driller: 2.6,
  paladin: 3, hero: 3, golem: 3, dwarfking: 3,
  skeleton: 2.7, ghost: 2.4, necro: 3.343, plague: 2.7245,
  berserker: 2.6325, shieldbearer: 2.7, bard: 2.7591, rider: 3.0966, pyro: 2.8772,
  lich: 3.2, deathknight: 3, huntress: 3, slayer: 3,
};
// base type -> its other pictures: enraged (e.enraged), bones (e.reviveT > 0), wing (flyers)
const SOLDIER_VARIANT = {
  golem: { enraged: 'golem_broken' },
  berserker: { enraged: 'berserker_enraged' },
  skeleton: { bones: 'skeleton_bones' },
  rider: { wing: 'rider_wing' },
  deathknight: { bones: 'deathknight_bones' },
  slayer: { enraged: 'slayer_enraged' },
};
const SOLDIER_TYPES = Object.keys(SOLDIER_TALL);
const SOLDIER_WING = 1.6;    // wing picture width in r (the demo's wing reaches 1.6r)
const SOLDIER_LEG = 0.3;     // walk: height of the leg band (below the belt), in r
const SOLDIER_STEP = 0.15;   // walk: how far a foot moves, in r (4 px on a warrior, like the demo)
const SOLDIER_PIC = {};      // picture -> { img, footX, footY } (feet in source px)

// the feet: the middle of the opaque pixels in the picture's bottom 6 %
function soldierFeet(img) {
  const c = makeCanvas(img.width, img.height), x = c.getContext('2d');
  x.drawImage(img, 0, 0);
  const d = x.getImageData(0, 0, c.width, c.height).data, y0 = Math.floor(c.height * 0.94);
  let sx = 0, n = 0, yb = 0;
  for (let y = 0; y < c.height; y++) for (let i = 0; i < c.width; i++) {
    if (d[(y * c.width + i) * 4 + 3] <= 20) continue;
    yb = y;
    if (y >= y0) { sx += i; n++; }
  }
  return { footX: n ? sx / n : c.width / 2, footY: yb + 1 };
}

const soldierNames = () => SOLDIER_TYPES.concat(...Object.values(SOLDIER_VARIANT).map(v => Object.values(v)));
// a wing's root: the middle of the opaque pixels in the picture's leftmost 4 % of columns
function soldierRoot(img) {
  const c = makeCanvas(img.width, img.height), x = c.getContext('2d');
  x.drawImage(img, 0, 0);
  const d = x.getImageData(0, 0, c.width, c.height).data, x1 = Math.ceil(c.width * 0.04);
  let sy = 0, n = 0, x0 = c.width;
  for (let y = 0; y < c.height; y++) for (let i = 0; i < x1; i++) {
    if (d[(y * c.width + i) * 4 + 3] <= 20) continue;
    sy += y; n++; x0 = Math.min(x0, i);
  }
  return { rootX: x0, rootY: n ? sy / n : c.height / 2 };
}

BAKE_LOADS.push(Promise.all(soldierNames().map(async (name) => {
  const img = new Image();
  img.src = 'source/soldiers/' + name + '.png';
  await img.decode();
  SOLDIER_PIC[name] = Object.assign({ img }, name.endsWith('_wing') ? soldierRoot(img) : soldierFeet(img));
})));

// whiten everything but the ink
function soldierFlash(c) {
  const x = c.getContext('2d'), im = x.getImageData(0, 0, c.width, c.height), d = im.data;
  for (let i = 0; i < d.length; i += 4) {
    if (!d[i + 3]) continue;
    const lum = 0.3 * d[i] + 0.59 * d[i + 1] + 0.11 * d[i + 2], t = Math.min(1, Math.max(0, (lum - 45) / 30));
    d[i] += (255 - d[i]) * t; d[i + 1] += (255 - d[i + 1]) * t; d[i + 2] += (255 - d[i + 2]) * t;
  }
  x.putImageData(im, 0, 0);
}

function soldierImage(P, flash) {
  if (!flash) return P.img;
  const img = makeCanvas(P.img.width, P.img.height);
  img.getContext('2d').drawImage(P.img, 0, 0); soldierFlash(img);
  return img;
}
// where to cut a picture's leg band (source px from its top, rows y0..footY): the emptiest column near the
// feet's middle, judged on the band's lower half (the gap between the boots); the middle if nothing is empty
function soldierSplit(P, y0) {
  const key = Math.round(y0);
  if (P.split && P.split.key === key) return P.split.x;
  const img = P.img, c = makeCanvas(img.width, img.height), cx = c.getContext('2d');
  cx.drawImage(img, 0, 0);
  const ya = Math.round((y0 + P.footY) / 2), h = Math.max(1, P.footY - ya);
  const d = cx.getImageData(0, ya, c.width, h).data, reach = Math.round(c.width * 0.18);
  let best = Math.round(P.footX), bestN = Infinity;
  for (let x = Math.max(0, best - reach); x <= Math.min(c.width - 1, best + reach); x++) {
    let n = 0;
    for (let y = 0; y < h; y++) n += d[(y * c.width + x) * 4 + 3] > 40 ? 1 : 0;
    const score = n + Math.abs(x - P.footX) * 0.02 * h / reach;   // ties go to the middle
    if (score < bestN) { bestN = score; best = x; }
  }
  P.split = { key, x: best };
  return best;
}
const soldierVariant = (type, k) => SOLDIER_VARIANT[type] && SOLDIER_PIC[SOLDIER_VARIANT[type][k]];

// one soldier at (x, y) = its centre, r = its draw radius; o.step = -1..1 walk legs (+1: left foot down),
// o.flash = hit flash,
// o.pic = a variant ('enraged', 'bones') instead of the base picture
function paintSoldier(g, type, x, y, r, o = {}) {
  const base = SOLDIER_PIC[type], s = SOLDIER_TALL[type] * r / base.img.height;
  const P = (o.pic && soldierVariant(type, o.pic)) || base;
  const img = soldierImage(P, o.flash);
  g.save();
  g.imageSmoothingEnabled = true; g.imageSmoothingQuality = 'high';
  g.translate(x, y + r * 0.95);
  g.scale(s, s);
  const step = o.step || 0;
  if (!step) g.drawImage(img, -P.footX, -P.footY);
  else {
    // body above the leg band as is, then each half of the band stretched (foot down) or shrunk (foot up)
    const top = Math.max(1, Math.round(P.footY - SOLDIER_LEG * r / s)), band = P.footY - top;
    const cut = soldierSplit(P, top), dy = step * SOLDIER_STEP * r / s, W = P.img.width;
    g.drawImage(img, 0, 0, W, top + 1, -P.footX, -P.footY, W, top + 1);
    g.drawImage(img, 0, top, cut, band, -P.footX, top - P.footY, cut, band + dy);
    g.drawImage(img, cut, top, W - cut, band, cut - P.footX, top - P.footY, W - cut, band - dy);
  }
  g.restore();
}

// a flyer's right wing at rest, root at (0, 0), drawn to the right (jobs_enemies.js mirrors and flaps it)
function paintSoldierWing(g, type, r, flash) {
  const P = soldierVariant(type, 'wing'), s = SOLDIER_WING * r / P.img.width;
  g.save();
  g.imageSmoothingEnabled = true; g.imageSmoothingQuality = 'high';
  g.scale(s, s);
  g.drawImage(soldierImage(P, flash), -P.rootX, -P.rootY);
  g.restore();
}

// R.drawEnemy for the pictured foes: ground shadow (its first fill, as the demo's), walk bob, hover, lunge, wings, picture
function installSoldierArt() {
  const orig = R.drawEnemy;
  R.drawEnemy = function (ctx, e) {
    if (!SOLDIER_TYPES.includes(e.type) || e.under) return orig.call(this, ctx, e);
    const r = e.d.r * L.enemyDraw;
    if (e.reviveT > 0) {
      if (!soldierVariant(e.type, 'bones')) return orig.call(this, ctx, e);
      // bone pile: Scenery.bonePile's shadow and rising green light round the pile picture
      ctx.save();
      ctx.fillStyle = 'rgba(0,0,0,.4)'; ctx.beginPath(); ctx.ellipse(e.x, e.y + r * 0.6 + 4, r, r * 0.35, 0, 0, 7); ctx.fill();
      paintSoldier(ctx, e.type, e.x, e.y, r, { pic: 'bones', flash: e.flash > 0 });
      ctx.globalCompositeOperation = 'lighter';
      const gl = ctx.createRadialGradient(e.x, e.y + r * 0.2, 2, e.x, e.y + r * 0.2, r * 1.4);
      gl.addColorStop(0, `rgba(120,255,170,${0.35 + 0.3 * (1 - e.reviveT)})`); gl.addColorStop(1, 'rgba(120,255,170,0)');
      ctx.fillStyle = gl; ctx.beginPath(); ctx.arc(e.x, e.y + r * 0.2, r * 1.4, 0, 7); ctx.fill();
      ctx.restore();
      return;
    }
    const walking = e.state === 'walk' || e.state === 'flee';
    const bob = walking ? Math.abs(Math.sin(e.walkT * 9)) * 4 : 0;
    const air = e.d.fly ? 34 + Math.sin(G.time * 3 + (e.id || 0)) * 6 : 0;
    ctx.save();
    const sg = ctx.createRadialGradient(e.x, e.y + r * 0.9, 2, e.x, e.y + r * 0.9, r);
    sg.addColorStop(0, `rgba(0,0,0,${air ? 0.3 : 0.5})`); sg.addColorStop(1, 'rgba(0,0,0,0)');
    ctx.fillStyle = sg; ctx.beginPath(); ctx.ellipse(e.x, e.y + r * 0.9, r * (air ? 0.8 : 1), r * 0.38, 0, 0, 7); ctx.fill();
    ctx.restore();
    const by = e.y + e.lunge * 10 - bob - air;
    if (e.d.look && e.d.look.wings && soldierVariant(e.type, 'wing')) {
      // whole-figure draws (menu scene, bestiary) keep the wings behind the body; Enemies/ bakes them apart
      for (const s of [-1, 1]) {
        ctx.save();
        ctx.translate(e.x + s * 0.4 * r, by - 0.1 * r); ctx.scale(s, 1); ctx.rotate(-0.3 + 0.35 * Math.sin(10 * (G.time + (e.id || 0))));
        paintSoldierWing(ctx, e.type, r, e.flash > 0);
        ctx.restore();
      }
    }
    paintSoldier(ctx, e.type, e.x, by, r, {
      step: walking && bob ? Math.sin(e.walkT * 9) : 0, flash: e.flash > 0, pic: e.enraged ? 'enraged' : null,
    });
  };
}
installSoldierArt();
