/* Icons/: every emoji the demo shows (config + UI), baked with Noto Color Emoji (OFL),
 * except the items, talents and mutations, whose icon is their cartoon picture (item_art.js, talent_art.js,
 * mutation_art.js),
 * except the UI icons the GUI Pro-FantasyHero pack replaces (only the ones it has no match for stay),
 * except the UI icons drawn here in the pack's style (UI_DRAWN: the spit arrow, the word EXP),
 * plus the vector crown of one quest (the demo used a font glyph for it),
 * plus enemy portraits (the demo has no emoji for enemies; the bestiary draws them).
 *
 * Emoji icons: glyph at font size 108, ink-centred in a 128 x 128 logical square (256 px).
 * Runtime scale for a demo font size fs = fs / 108.
 */
'use strict';

const ICON_BOX = 128, ICON_FONT = 108;

// UI emoji -> file name (ui_<name>), from index.html, menu.js, ui.js, game.js, render.js. Only the ones
// the GUI Pro-FantasyHero pack has no icon for: the rest of the UI icons come from the pack
// (MimicCatalogBuilder.PackIcons, docs/Mimic/ui.md).
const UI_EMOJI = {
  unlock: '🔓', dice: '🎲', pause: '⏸️', rotate: '🔄', tap: '👆', stolen: '🦹', lost: '💸',
  yum: '😋', lips: '👄', sick: '☠️',
};

// UI icons drawn here, in the pack's icon style (talent_art.js pkPart), where neither the pack nor an emoji fits.
// Each in a 1 x 1 box, fitted like a talent's picture, the pack's navy ink round it.
const UI_DRAWN = {
  // Spit (2026-11-13, the user's call: the vomiting face 🤮 went): the curved arrow they picked, thrown up and over
  // and down to the right, a thin swoosh under its tail.
  spit(g) {
    const green = ['#4fcf45', '#8ef06a', '#2c963a'], lit = upLeftOf(0.5, 0.5);
    pkPart(g, shape((g) => {
      g.moveTo(0.06, 0.74); g.bezierCurveTo(0.04, 0.46, 0.14, 0.24, 0.33, 0.2);
      g.bezierCurveTo(0.45, 0.18, 0.55, 0.24, 0.62, 0.36);
      g.bezierCurveTo(0.5, 0.29, 0.36, 0.27, 0.26, 0.33); g.bezierCurveTo(0.14, 0.41, 0.08, 0.56, 0.06, 0.74);
    }), green, { lit, rim: 0.03 });
    pkPart(g, shape((g) => {
      g.moveTo(0.19, 0.17); g.bezierCurveTo(0.31, 0.05, 0.5, 0.0, 0.66, 0.07);
      g.bezierCurveTo(0.84, 0.16, 0.92, 0.42, 0.9, 0.67);
      g.lineTo(0.99, 0.65); g.lineTo(0.84, 0.97); g.lineTo(0.68, 0.73); g.lineTo(0.78, 0.7);
      g.bezierCurveTo(0.78, 0.46, 0.69, 0.28, 0.55, 0.19); g.bezierCurveTo(0.43, 0.12, 0.3, 0.12, 0.19, 0.17);
    }), green, { lit, rim: 0.045, detail: (g) => spot(g, 0.42, 0.08, 0.06, 0.025, -0.25) });
  },

  // XP (2026-11-25, the user's call: the sparkles ✨ did not read as XP): the word EXP in the UI font's black weight,
  // yellow like the pack's gold coin, its top half lit, wider than the 1 x 1 box so the word reads small.
  xp(g) {
    const word = (g) => {
      g.save(); g.scale(0.01, 0.01);   // text at 100 px: the font is not drawn at a size below 1 px
      g.font = `900 100px ${UI_FONT}`; g.textAlign = 'center'; g.textBaseline = 'alphabetic';
      const m = g.measureText('EXP'), k = XP_WIDTH * 100 / (m.actualBoundingBoxLeft + m.actualBoundingBoxRight);
      g.translate(50, 50); g.scale(k, k);
      g.fillText('EXP', (m.actualBoundingBoxLeft - m.actualBoundingBoxRight) / 2, (m.actualBoundingBoxAscent - m.actualBoundingBoxDescent) / 2);
      g.restore();
    };
    pkPart(g, word, ['#ffcc00', '#ffe95a', '#d9802a'], { lit: (g) => g.rect(-1, -1, 3, 1.5), rim: 0.04 });
  },
};
const XP_WIDTH = 1.06;   // the word's ink, in boxes (its ink round it stays inside the icon square)

function paintUiDrawn(g, id) {
  const l = artLayer(g);
  UI_DRAWN[id](l);
  artOutline(g, l, PK_EDGE * artUnit(g), PK_INK);
  artBlit(g, l);
}

function drawEmojiIcon(g, ch, font) {
  g.font = `${ICON_FONT}px ${font}`;
  g.textAlign = 'left'; g.textBaseline = 'alphabetic';
  const m = g.measureText(ch);
  const iw = m.actualBoundingBoxLeft + m.actualBoundingBoxRight, ih = m.actualBoundingBoxAscent + m.actualBoundingBoxDescent;
  const x = (ICON_BOX - iw) / 2 + m.actualBoundingBoxLeft, y = (ICON_BOX - ih) / 2 + m.actualBoundingBoxAscent;
  g.fillText(ch, x, y);
}

// a glyph that Noto lacks would silently fall back to a system font: compare against Segoe
function emojiFromNoto(ch) {
  const a = makeCanvas(64, 64), b = makeCanvas(64, 64);
  for (const [cv, f] of [[a, EMOJI_FONT], [b, '"Segoe UI Emoji"']]) {
    const g = cv.getContext('2d'); g.font = `48px ${f}`; g.textBaseline = 'middle'; g.textAlign = 'center'; g.fillText(ch, 32, 32);
  }
  const da = a.getContext('2d').getImageData(0, 0, 64, 64).data, db = b.getContext('2d').getImageData(0, 0, 64, 64).data;
  let ink = 0, diff = 0;
  for (let i = 3; i < da.length; i += 4) { if (da[i] > 8) ink++; if (Math.abs(da[i] - db[i]) > 8 || Math.abs(da[i - 1] - db[i - 1]) > 8) diff++; }
  return ink > 50 && diff > 30;
}

async function emojiIcon(name, ch, src) {
  if (!emojiFromNoto(ch)) await fail(`emoji ${ch} (${name}) does not come from Noto Color Emoji`);
  const cps = [...ch].map(c => c.codePointAt(0).toString(16)).join('-');
  return bake(`Icons/${name}.png`, { box: [0, 0, ICON_BOX, ICON_BOX], pivot: [ICON_BOX / 2, ICON_BOX / 2], crop: false, src,
    note: `${ch} U+${cps}` },
  (g) => drawEmojiIcon(g, ch, EMOJI_FONT));
}

// ---- the vector crown of the quest whose demo icon is the text glyph U+265B (white; tinted gold below)
const GLYPHS = {
  level: { note: 'Crown for the level badge (demo: text glyph U+265B, gold). White, tint gold.', draw: (g) => {
    g.fillStyle = '#fff'; g.beginPath();
    g.moveTo(14, 96); g.lineTo(8, 40); g.lineTo(38, 66); g.lineTo(64, 24); g.lineTo(90, 66); g.lineTo(120, 40); g.lineTo(114, 96); g.closePath(); g.fill();
    g.fillRect(14, 102, 100, 14);
    for (const x of [8, 64, 120]) { g.beginPath(); g.arc(x, x === 64 ? 20 : 36, 9, 0, 7); g.fill(); }
  } },
};

// ---- item icons: the item's picture (item_art.js) fitted to the square, long ones laid diagonally.
// The trident stays point-up: the pierce shot turns it by a quarter turn from up.
const ICON_ART = 106;
const ICON_TURN = { sword: Math.PI / 4, flame: Math.PI / 4, bow: Math.PI / 4 };

async function itemIcon(id) {
  const b = U.bounds(CFG.ITEMS[id].shape), a = ICON_TURN[id] || 0;
  const c = Math.abs(Math.cos(a)), s = Math.abs(Math.sin(a));
  const k = ICON_ART / Math.max(b.w * c + b.h * s, b.w * s + b.h * c);
  return bake(`Icons/item_${id}.png`, { box: [0, 0, ICON_BOX, ICON_BOX], pivot: [ICON_BOX / 2, ICON_BOX / 2], crop: false, src: 'item_art.js ITEM_ART',
    note: `Picture of the ${b.w}x${b.h} item, ${a ? 'turned 45 deg, ' : ''}${Math.round(k)} px per cell, fitted to ${ICON_ART} px.` },
  (g) => { g.translate(ICON_BOX / 2, ICON_BOX / 2); g.rotate(a); g.scale(k, k); g.translate(-b.w / 2, -b.h / 2); paintItemArt(g, id); });
}

// ---- talent and mutation icons: their picture (talent_art.js, mutation_art.js) drawn in a 1 x 1 box, fitted like a
// 1x1 item's
async function pictureIcon(file, src, paint) {
  const o = (ICON_BOX - ICON_ART) / 2;
  return bake(file, { box: [0, 0, ICON_BOX, ICON_BOX], pivot: [ICON_BOX / 2, ICON_BOX / 2], crop: false, src,
    note: `Picture fitted to ${ICON_ART} px like a 1x1 item.` },
  (g) => { g.translate(o, o); g.scale(ICON_ART, ICON_ART); paint(g); });
}

// their own groups, so `bake.js icons-talent` / `icons-mutation` / `icons-drawn` redo one set alone (`icons` bakes them
// with the rest).
// Ids are the Unity tables' (Talents.asset, Mutations.asset); the demo's CFG lists only check that none is missing.
job('icons-talent', async () => {
  for (const t of CFG.TALENTS) if (!TALENT_ART[t.id]) await fail(`talent ${t.id} has no picture in talent_art.js`);
  for (const id of Object.keys(TALENT_ART)) await pictureIcon(`Icons/talent_${id}.png`, 'talent_art.js TALENT_ART', (g) => paintTalentArt(g, id));
});
job('icons-mutation', async () => {
  for (const id of Object.keys(CFG.MUTATIONS)) if (!MUTATION_ART[id]) await fail(`mutation ${id} has no picture in mutation_art.js`);
  for (const id of Object.keys(MUTATION_ART)) await pictureIcon(`Icons/mut_${id}.png`, 'mutation_art.js MUTATION_ART', (g) => paintMutationArt(g, id));
});
job('icons-drawn', async () => {
  for (const id of Object.keys(UI_DRAWN)) await pictureIcon(`Icons/ui_${id}.png`, 'jobs_icons.js UI_DRAWN', (g) => paintUiDrawn(g, id));
});

job('icons', async () => {
  for (const id of Object.keys(CFG.ITEMS)) await itemIcon(id);
  for (const q of CFG.QUESTS) {
    if (q.icon === '♛') {   // the one text glyph among quest icons: use the vector crown
      await bake(`Icons/quest_${q.id}.png`, { box: [0, 0, ICON_BOX, ICON_BOX], pivot: [64, 64], crop: false, src: 'CFG.QUESTS icon', note: 'U+265B as the vector crown, gold.' },
        (g) => { GLYPHS.level.draw(g); g.globalCompositeOperation = 'source-in'; g.fillStyle = PAL.gold; g.fillRect(0, 0, ICON_BOX, ICON_BOX); });
    } else await emojiIcon(`quest_${q.id}`, q.icon, 'CFG.QUESTS icon');
  }
  for (const c of CFG.CHAPTERS) await emojiIcon(`chapter_${c.id}`, c.icon, 'CFG.CHAPTERS icon');
  for (const [k, t] of Object.entries(CFG.TELE)) await emojiIcon(`tele_${k}`, t.icon, 'CFG.TELE icon');
  for (const [n, ch] of Object.entries(UI_EMOJI)) await emojiIcon(`ui_${n}`, ch, 'UI emoji (index.html / menu.js / ui.js / render.js)');
  // enemy portraits for lists (bestiary cards); full-size enemy sprites are under Enemies/
  for (const type of Object.keys(CFG.ENEMIES)) {
    await bake(`Icons/enemy_${type}.png`, { box: [0, 0, ICON_BOX, ICON_BOX], pivot: [64, 64], crop: false, src: 'menu.js foeArt',
      note: 'Portrait fitted to the square like the bestiary card. Unknown = tint dark (#2a1c18) + "?".' },
    (g) => seeded(7, () => Menu.foeArt(g, ICON_BOX, ICON_BOX, type, false)));
  }
});
