/* Corridor/: the first-person corridor per chapter theme, static picture only.
 *
 * The pictures were painted (2026-11-03: chapter 1 the user's own, chapters 2-4 by ChatGPT from it) with torch
 * holders whose flames were separate sprites. Since 2026-12-16 they are outdoor roads up to each chapter's landmark
 * (docs/Mimic/field-view.md): source/corridor/corridor_{theme}.png (1600 x 1096 = the box below at k = 2) are copies
 * of Assets/_Mimic/Art/Corridor/, and the torch flames (their sources and sprites) were removed the same day.
 *
 * corridor_{theme}.png covers logical x -40..760, y 76..624: the view rect (hudH..viewBot)
 * plus 40 px each side for the camera pan and 8 px above / below for the head bob.
 * The demo's mist and motes are still listed in tools/mimic/bake/out/tables/corridor_{theme}.json.
 */
'use strict';

const CORRIDOR_THEMES = ['dungeon', 'mine', 'tomb', 'lair'];
const CORRIDOR_PIC = {};       // theme -> { pic } image

BAKE_LOADS.push(Promise.all(CORRIDOR_THEMES.map(async (theme) => {
  const img = new Image(); img.src = 'source/corridor/corridor_' + theme + '.png'; await img.decode();
  CORRIDOR_PIC[theme] = { pic: img };
})));

const corridorBox = () => [-Split.PAN, L.hudH - Split.BOB, CFG.W + 2 * Split.PAN, CFG.FPV.viewBot - L.hudH + 2 * Split.BOB];

// the painted corridor, filling its box
function paintCorridor(g, theme) {
  const [x, y, w, h] = corridorBox();
  g.save(); g.imageSmoothingEnabled = true; g.imageSmoothingQuality = 'high';
  g.drawImage(CORRIDOR_PIC[theme].pic, x, y, w, h);
  g.restore();
}

job('corridor', async () => {
  const P = CFG.FPV, box = corridorBox();
  for (const theme of Object.keys(THEMES)) {
    R.themeId = theme;
    // the demo's mist / motes spots still come from its own corridor code, drawn on a scratch canvas
    const anim = Split.newAnim();
    Split.corridor(makeCanvas(1, 1).getContext('2d'), theme, anim);
    anim.torches = []; anim.glows = []; anim.twinkles = []; anim.dots = [];
    await bake(`Corridor/corridor_${theme}.png`, { box, pivot: [360, L.hudH], crop: false,
      src: `source/corridor/corridor_${theme}.png (painted)`,
      note: 'Pivot = (360, hudH) at camX = 0. Pan: shift x by -camX*kx*s.' },
    (g) => paintCorridor(g, theme));
    TABLES[`corridor_${theme}`] = {
      theme, palette: THEMES[theme], camera: { camX: 0, bob: 0, kx: P.kx, camFollow: P.camFollow, camClamp: 60 },
      sprite: `Corridor/corridor_${theme}.png`, overscan: { x: Split.PAN, y: Split.BOB },
      sprites: { mist: 'Fx/dot.png (radius 16)', mote: 'Fx/dot.png' },
      ...anim,
    };
  }
});
