/* Talent pictures, in the GUI Pro-FantasyHero pack's icon style (its ItemIcon_* sprites, the stats bar's sword and
 * heart among them), not the item pictures' (2026-11-09, the user's call: the talents must not look like the
 * roguelike's mutation icons, which are item-style pictures with a badge). So a talent icon is:
 *   - ONE object, no badge, filling the square;
 *   - flat bright colours cut into two-tone facets (the lit half up and to the left, the shaded half down and to the
 *     right), a shaded band of thickness along the bottom-right edge, a small white spot;
 *   - a thick navy outline (the pack's ink), no ink between most parts.
 * The objects are the pack's own symbols for a stat where it has one (sword = damage, sword and red slash = crit,
 * red burst = crit damage, shield = defense) and otherwise a thing of the game's world (the Mimic's chest, its tongue,
 * the belly's cells, a die for the REROLL, a gift, coins, an item's stars).
 *
 * Drawn in a 1 x 1 box (1 unit = the icon's art square); jobs_icons.js fits it like a 1x1 item's picture. Uses the
 * item painter's layers and mask builders (item_art.js), so it loads after it.
 * Talent ids are Talents.asset's (the Unity table is the source of truth, not the demo's CFG.TALENTS).
 */
'use strict';

const PK_INK = '#151428';   // the pack's navy ink
const PK_EDGE = 0.045;      // ink round the whole picture
const PK_LINE = 0.02;       // ink round a part that must stand off the one under it
const PK_SPOT = 'rgba(255,255,255,.88)';

// [base, lit, shade]
const PK = {
  blade: ['#c6d3dd', '#eef4f8', '#93a6b5'],
  gold: ['#f6b73c', '#ffd85e', '#d4862a'],
  grip: ['#a8553a', '#c96d4b', '#7a3a28'],
  slash: ['#ff3b3b', '#ff7566', '#c41e2e'],
  burst: ['#ff4436', '#ff7058', '#cc2630'],
  burstMid: ['#ff9a2a', '#ffbe4a', '#e0701a'],
  burstCore: ['#ffe066', '#fff4b0', '#ffc030'],
  steel: ['#c3cfdc', '#e9eff5', '#8d9cb0'],
  blue: ['#4a73dc', '#6f95f2', '#3352aa'],
  heart: ['#f2465a', '#ff7f8c', '#c32a44'],
  wood: ['#c27a42', '#dd9a5c', '#8f5228'],
  glass: ['#d6f1fb', '#ffffff', '#a6d4e8'],
  sand: ['#ffc94a', '#ffe08a', '#e09a2a'],
  leather: ['#b07a4a', '#cb9864', '#835530'],
  rope: ['#e8c27a', '#fbe0a6', '#b88e48'],
  box: ['#ffbf3a', '#ffd970', '#e0952a'],
  ribbon: ['#e8363a', '#ff6a5a', '#b0202a'],
  ivory: ['#f6f1e6', '#ffffff', '#d3c8b4'],
};

// the half-plane left of the line from (x0, y0) to (x1, y1), as you walk it (y down)
const side = (x0, y0, x1, y1) => (g) => {
  const dx = (x1 - x0) * 9, dy = (y1 - y0) * 9;
  g.moveTo(x0 - dx, y0 - dy); g.lineTo(x1 + dx, y1 + dy); g.lineTo(x1 + dx + dy, y1 + dy - dx); g.lineTo(x0 - dx + dy, y0 - dy - dx);
};
// the left half of a thing standing on x, and the half above the down-right diagonal through (x, y)
const leftOf = (x) => side(x, 1, x, 0);
const upLeftOf = (x, y) => side(x - 1, y + 1, x + 1, y - 1);

/* One part, flat: `mask` fills in the base colour; o.lit (a path) fills in the lit colour and o.dark in the shade
 * colour, kept inside the part (the facets); a band of the shade colour o.rim wide (default 0.045, 0 = none) along the
 * bottom-right edge; o.detail paints over it, clipped to it; o.line = navy ink round it. */
function pkPart(g, mask, mat, o = {}) {
  const [base, lit, shade] = mat, u = artUnit(g), l = artLayer(g);
  l.fillStyle = l.strokeStyle = base; mask(l);
  l.save(); l.globalCompositeOperation = 'source-atop';
  if (o.lit) { l.fillStyle = lit; l.beginPath(); o.lit(l); l.fill(); }
  if (o.dark) { l.fillStyle = shade; l.beginPath(); o.dark(l); l.fill(); }
  l.restore();
  const rim = (o.rim == null ? 0.045 : o.rim) * u;
  if (rim > 0) artRim(l, mask, shade, -rim, -rim);
  if (o.detail) { l.save(); l.globalCompositeOperation = 'source-atop'; o.detail(l); l.restore(); }
  if (o.line) artOutline(g, l, o.line * u, PK_INK);
  artBlit(g, l);
}
const spot = (g, x, y, rx, ry, a) => blob(g, PK_SPOT, (g) => g.ellipse(x, y, rx, ry, a || 0, 0, TAU));

// the pack's sword (ItemIcon_Skill_Attack), point up about (0, 0) before the turn: blade, guard, grip, pommel
function pkSword(g, cx, cy, a, s) {
  g.save(); g.translate(cx, cy); g.rotate(a); g.scale(s, s);
  const lit = leftOf(0);
  pkPart(g, rr(-0.075, 0.15, 0.15, 0.3, 0.03), PK.grip, { lit, rim: 0 });
  pkPart(g, disc(0, 0.5, 0.085), PK.gold, { lit, line: PK_LINE, rim: 0.03 });
  pkPart(g, soft((g) => { g.moveTo(-0.145, 0.08); g.lineTo(-0.145, -0.44); g.lineTo(0, -0.62); g.lineTo(0.145, -0.44); g.lineTo(0.145, 0.08); }, 0.03), PK.blade, {
    lit, rim: 0.03,
    detail: (g) => blob(g, PK_SPOT, (g) => { g.moveTo(-0.11, -0.42); g.lineTo(-0.05, -0.5); g.lineTo(-0.05, -0.2); g.lineTo(-0.11, -0.12); g.closePath(); }),
  });
  pkPart(g, rr(-0.27, 0.03, 0.54, 0.13, 0.05), PK.gold, { lit, line: PK_LINE, rim: 0.03 });
  g.restore();
}

// a gold coin seen a little from the side (ItemIcon_Coin_Gold): its edge thick on the bottom-right, a ring, a spot
function pkCoin(g, x, y, r, o = {}) {
  pkPart(g, disc(x, y, r), PK.gold, {
    rim: r * 0.22, line: o.line,
    detail: (g) => {
      ink(g, PK.gold[2], r * 0.12, (g) => g.arc(x - r * 0.06, y - r * 0.06, r * 0.56, 0, TAU));
      spot(g, x - r * 0.5, y - r * 0.42, r * 0.17, r * 0.11, -0.7);
    },
  });
}

// Painted talents (2026-11-10, the user's call: the drawn ones did not say what the Mimic does): ChatGPT drew them in
// this style from the drawn sheet, cut off a white ground and stripped of their own outer ink (the set's one outline
// goes round them like round the drawn ones), in source/talents/{id}.png (square, the picture touching its edges).
const TALENT_PAINTED = ['cells', 'magnet', 'hp', 'dodge', 'lifesteal', 'tray'];
const TALENT_PIC = {};
BAKE_LOADS.push(Promise.all(TALENT_PAINTED.map(async (id) => {
  const img = new Image(); img.src = 'source/talents/' + id + '.png'; await img.decode(); TALENT_PIC[id] = img;
})));

function pkPainted(g, id) {
  g.save(); g.imageSmoothingEnabled = true; g.imageSmoothingQuality = 'high';
  g.drawImage(TALENT_PIC[id], 0, 0, 1, 1);
  g.restore();
}

const TALENT_ART = {
  // Born Big (start with more belly cells): painted, the open chest's belly of tan cells, a new green column, arrows out
  cells(g) { pkPainted(g, 'cells'); },

  // Treasure Nose (drops may come a star higher): painted, the chest sniffing out a gold star
  magnet(g) { pkPainted(g, 'magnet'); },

  // Steel Teeth (all items deal more damage): the sword
  dmg(g) { pkSword(g, 0.5, 0.5, Math.PI / 4, 1.05); },

  // Change of Heart (reward rerolls): the REROLL's die, a red heart for its top pip
  reroll(g) {
    const N = [0.5, 0.05], E = [0.93, 0.27], S = [0.5, 0.49], W = [0.07, 0.27], SE = [0.93, 0.74], SS = [0.5, 0.96], SW = [0.07, 0.74];
    const face = (...p) => (g) => { g.moveTo(...p[0]); p.slice(1).forEach(q => g.lineTo(...q)); g.closePath(); };
    pkPart(g, soft(face(N, E, SE, SS, SW, W), 0.06), PK.ivory, {
      rim: 0,
      detail: (g) => {
        blob(g, PK.ivory[1], face(N, E, S, W));
        blob(g, PK.ivory[2], face(S, E, SE, SS));
        for (const [x, y, a] of [[0.205, 0.47, 0.45], [0.375, 0.75, 0.45], [0.605, 0.55, -0.45], [0.71, 0.615, -0.45], [0.815, 0.68, -0.45]]) {
          blob(g, PK_INK, (g) => g.ellipse(x, y, 0.045, 0.058, a, 0, TAU));
        }
      },
    });
    g.save(); g.translate(0.5, 0.27); g.scale(1, 0.56); g.translate(-0.5, -0.27);
    pkPart(g, heartMask(0.5, 0.29, 0.34), PK.heart, { lit: leftOf(0.5), rim: 0.04 });
    g.restore();
  },

  // Stout Lid (less damage taken): the shield (ItemIcon_Skill_Defense)
  defense(g) {
    const outer = shape((g) => {
      g.moveTo(0.08, 0.16); g.quadraticCurveTo(0.5, 0.02, 0.92, 0.16); g.lineTo(0.92, 0.5);
      g.bezierCurveTo(0.92, 0.76, 0.72, 0.9, 0.5, 0.98); g.bezierCurveTo(0.28, 0.9, 0.08, 0.76, 0.08, 0.5);
    });
    const inner = shape((g) => {
      g.moveTo(0.2, 0.25); g.quadraticCurveTo(0.5, 0.14, 0.8, 0.25); g.lineTo(0.8, 0.5);
      g.bezierCurveTo(0.8, 0.7, 0.66, 0.8, 0.5, 0.86); g.bezierCurveTo(0.34, 0.8, 0.2, 0.7, 0.2, 0.5);
    });
    pkPart(g, outer, PK.steel, { lit: leftOf(0.5), rim: 0.04 });
    pkPart(g, inner, PK.blue, { lit: leftOf(0.5), rim: 0, line: PK_LINE, detail: (g) => spot(g, 0.3, 0.33, 0.035, 0.06, 0.2) });
  },

  // Furnace Gut (items charge faster): an hourglass, the sand running
  spd(g) {
    pkPart(g, shape((g) => {
      g.moveTo(0.3, 0.14); g.lineTo(0.7, 0.14); g.bezierCurveTo(0.72, 0.36, 0.56, 0.42, 0.545, 0.5);
      g.bezierCurveTo(0.56, 0.58, 0.72, 0.64, 0.7, 0.86); g.lineTo(0.3, 0.86); g.bezierCurveTo(0.28, 0.64, 0.44, 0.58, 0.455, 0.5);
      g.bezierCurveTo(0.44, 0.42, 0.28, 0.36, 0.3, 0.14);
    }), PK.glass, {
      lit: leftOf(0.5), rim: 0, line: PK_LINE,
      detail: (g) => {
        blob(g, PK.sand[0], (g) => { g.moveTo(0.2, 0.3); g.quadraticCurveTo(0.5, 0.36, 0.8, 0.3); g.lineTo(0.8, 0.46); g.lineTo(0.2, 0.46); g.closePath(); });
        blob(g, PK.sand[0], (g) => { g.moveTo(0.2, 0.88); g.lineTo(0.2, 0.76); g.quadraticCurveTo(0.5, 0.58, 0.8, 0.76); g.lineTo(0.8, 0.88); g.closePath(); });
        blob(g, PK.sand[2], (g) => { g.moveTo(0.5, 0.64); g.quadraticCurveTo(0.66, 0.68, 0.8, 0.76); g.lineTo(0.8, 0.88); g.lineTo(0.5, 0.88); g.closePath(); });
        ink(g, PK.sand[0], 0.03, (g) => { g.moveTo(0.5, 0.46); g.lineTo(0.5, 0.7); });
        spot(g, 0.36, 0.22, 0.025, 0.05, 0.2);
      },
    });
    for (const x of [0.15, 0.77]) pkPart(g, rr(x, 0.12, 0.08, 0.76, 0.03), PK.wood, { lit: leftOf(x + 0.04), rim: 0.02, line: PK_LINE });
    for (const y of [0.03, 0.84]) pkPart(g, rr(0.1, y, 0.8, 0.13, 0.05), PK.gold, { lit: side(0, y + 0.065, 1, y + 0.065), rim: 0.03, line: PK_LINE });
  },

  // Ironwood Shell (+max HP): painted, the shut chest armoured in iron plates, a red heart, a green up arrow
  hp(g) { pkPainted(g, 'hp'); },

  // Slippery Tongue (chance to dodge): painted, the chest's tongue bending out of the way of an arrow
  dodge(g) { pkPainted(g, 'dodge'); },

  // Greedy Purse (more coins): a coin pouch, a coin on top
  purse(g) {
    pkCoin(g, 0.62, 0.21, 0.17);
    pkPart(g, shape((g) => {
      g.moveTo(0.34, 0.44); g.lineTo(0.2, 0.3); g.quadraticCurveTo(0.27, 0.24, 0.34, 0.3); g.quadraticCurveTo(0.42, 0.2, 0.5, 0.3);
      g.quadraticCurveTo(0.58, 0.2, 0.66, 0.3); g.quadraticCurveTo(0.73, 0.24, 0.8, 0.3); g.lineTo(0.66, 0.44);
    }), PK.leather, { lit: leftOf(0.5), rim: 0.02, line: PK_LINE });
    pkPart(g, shape((g) => {
      g.moveTo(0.36, 0.42); g.bezierCurveTo(0.02, 0.52, 0.02, 0.97, 0.5, 0.97); g.bezierCurveTo(0.98, 0.97, 0.98, 0.52, 0.64, 0.42);
    }), PK.leather, { lit: leftOf(0.5), rim: 0.05, line: PK_LINE, detail: (g) => spot(g, 0.22, 0.66, 0.035, 0.07, 0.3) });
    pkPart(g, rr(0.31, 0.39, 0.38, 0.08, 0.04), PK.rope, { lit: leftOf(0.5), rim: 0.02, line: PK_LINE });
  },

  // Keen Teeth (chance to crit): the sword and a red slash (ItemIcon_Skill_Critical)
  critrate(g) {
    pkPart(g, shape((g) => {
      g.moveTo(0.5, 0.02); g.quadraticCurveTo(1.04, 0.28, 0.88, 0.72); g.quadraticCurveTo(0.78, 0.94, 0.44, 0.99);
      g.quadraticCurveTo(0.72, 0.84, 0.75, 0.6); g.quadraticCurveTo(0.8, 0.28, 0.5, 0.02);
    }), PK.slash, { lit: side(0.6, 1, 0.95, 0), rim: 0.03 });
    pkSword(g, 0.41, 0.53, Math.PI / 4, 0.92);
  },

  // Savage Bite (crits hit harder): a red burst (ItemIcon_Skill_Damage)
  critdmg(g) {
    const R = [0.5, 0.36, 0.47, 0.38, 0.5, 0.37, 0.46, 0.36, 0.48];
    const burst = (k, rin) => soft((g) => {
      R.forEach((r, i) => {
        const a = -Math.PI / 2 + i * TAU / R.length, b = a + Math.PI / R.length;
        const px = 0.5 + Math.cos(a) * r * k, py = 0.53 + Math.sin(a) * r * k * 0.94;
        if (i) g.lineTo(px, py); else g.moveTo(px, py);
        g.lineTo(0.5 + Math.cos(b) * rin, 0.53 + Math.sin(b) * rin * 0.94);
      });
    }, 0.04 * k);
    pkPart(g, burst(1, 0.27), PK.burst, { lit: upLeftOf(0.5, 0.53), rim: 0.04 });
    pkPart(g, burst(0.6, 0.15), PK.burstMid, { lit: upLeftOf(0.5, 0.53), rim: 0.03 });
    pkPart(g, burst(0.3, 0.08), PK.burstCore, { rim: 0 });
  },

  // Hungry Maw (heal from the damage dealt): painted, the open chest's fangs biting a heart
  lifesteal(g) { pkPainted(g, 'lifesteal'); },

  // Tray Column (more loot tray columns): painted, the loot tray alone, holding loot, a new green column and a green plus
  tray(g) { pkPainted(g, 'tray'); },

  // Dowry (start runs with items): a gift box (ItemIcon_Gift_Yellow)
  gift(g) {
    const ribbon = (y0, y1) => (g) => { blob(g, PK.ribbon[0], (g) => g.rect(0.42, y0, 0.16, y1 - y0)); blob(g, PK.ribbon[1], (g) => g.rect(0.42, y0, 0.07, y1 - y0)); };
    for (const [x, a] of [[0.34, 0.45], [0.66, -0.45]]) pkPart(g, oval(x, 0.2, 0.16, 0.1, a), PK.ribbon, { lit: upLeftOf(x, 0.2), rim: 0.03, line: PK_LINE });
    pkPart(g, rr(0.12, 0.45, 0.76, 0.5, 0.05), PK.box, { lit: leftOf(0.5), rim: 0.05, detail: ribbon(0, 1) });
    pkPart(g, rr(0.06, 0.3, 0.88, 0.18, 0.05), PK.box, { lit: leftOf(0.5), rim: 0.035, line: PK_LINE, detail: ribbon(0, 1) });
    pkPart(g, disc(0.5, 0.27, 0.075), PK.ribbon, { lit: leftOf(0.5), rim: 0.02, line: PK_LINE });
  },
};

// the whole picture of a talent, in its 1 x 1 box, with the pack's navy ink round it
function paintTalentArt(g, id) {
  const l = artLayer(g);
  TALENT_ART[id](l);
  artOutline(g, l, PK_EDGE * artUnit(g), PK_INK);
  artBlit(g, l);
}
