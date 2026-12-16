/* Corridor/: the first-person corridor per chapter theme, static picture only, plus the torch flame frames.
 *
 * The pictures are painted (2026-11-03): chapter 1 is the user's own picture, chapters 2-4 were drawn by ChatGPT
 * from it at the same spots (project "[Hybrid Team] Lion Fantasy Artstyle"), all with EMPTY torch holders, in
 * tools/mimic/bake/source/corridor/corridor_{theme}.png (1600 x 1096 = the box below at k = 2). The flames are
 * sprites (source/corridor/flame_{theme}.png, also ChatGPT), so they flicker in the game; CORRIDOR_TORCHES says
 * where each holder's cup is. CorridorTheme_{theme}.asset carries the same spots, edited by hand.
 * Since 2026-12-16 the pictures are outdoor roads up to each chapter's landmark (docs/Mimic/field-view.md), with no
 * torches: source/corridor/corridor_{theme}.png are copies of Assets/_Mimic/Art/Corridor/.
 *
 * corridor_{theme}.png covers logical x -40..760, y 76..624: the view rect (hudH..viewBot)
 * plus 40 px each side for the camera pan and 8 px above / below for the head bob.
 * The demo's mist and motes are still listed in tools/mimic/bake/out/tables/corridor_{theme}.json.
 */
'use strict';

// per theme: the top middle of each torch holder's cup, logical px at camX = 0 (flame base sits there).
// Empty since 2026-12-16: the pictures are outdoor roads now (gpt-image preset road_map), with no torch holders.
const CORRIDOR_TORCHES = {
  dungeon: [],
  mine: [],
  tomb: [],
  lair: [],
};
const FLAME_H = 58;            // flame height at scale 1, logical px
const FLAME_SINK = 4;          // the flame's base sits this far inside the cup
const FLAME_FRAMES = 7;        // flicker f = -0.28 .. 0.28 (CorridorView picks the frame)
const CORRIDOR_PIC = {};       // theme -> { pic, flame } images

BAKE_LOADS.push(Promise.all(Object.keys(CORRIDOR_TORCHES).map(async (theme) => {
  const load = async (name) => { const img = new Image(); img.src = 'source/corridor/' + name + '.png'; await img.decode(); return img; };
  CORRIDOR_PIC[theme] = { pic: await load('corridor_' + theme), flame: await load('flame_' + theme) };
})));

const corridorBox = () => [-Split.PAN, L.hudH - Split.BOB, CFG.W + 2 * Split.PAN, CFG.FPV.viewBot - L.hudH + 2 * Split.BOB];

// the painted corridor, filling its box
function paintCorridor(g, theme) {
  const [x, y, w, h] = corridorBox();
  g.save(); g.imageSmoothingEnabled = true; g.imageSmoothingQuality = 'high';
  g.drawImage(CORRIDOR_PIC[theme].pic, x, y, w, h);
  g.restore();
}

// one flame with its base at (0, 0) for flicker f: taller and narrower as f grows, leaning with it
function paintFlame(g, theme, f) {
  const img = CORRIDOR_PIC[theme].flame, s = FLAME_H / img.height;
  g.save(); g.imageSmoothingEnabled = true; g.imageSmoothingQuality = 'high';
  g.transform(1 - f * 0.25, 0, -f * 0.3, 1 + f * 0.4, 0, 0);
  g.scale(s, s);
  g.drawImage(img, -img.width / 2, -img.height);
  g.restore();
}

// the corridor as the menu shows it: picture + steady flames
function paintCorridorScene(g, theme) {
  paintCorridor(g, theme);
  for (const [x, y] of CORRIDOR_TORCHES[theme]) { g.save(); g.translate(x, y + FLAME_SINK); paintFlame(g, theme, 0); g.restore(); }
}

job('corridor', async () => {
  const P = CFG.FPV, box = corridorBox();
  for (const theme of Object.keys(THEMES)) {
    R.themeId = theme;
    // the demo's mist / motes spots still come from its own corridor code, drawn on a scratch canvas
    const anim = Split.newAnim();
    Split.corridor(makeCanvas(1, 1).getContext('2d'), theme, anim);
    anim.torches = CORRIDOR_TORCHES[theme].map(([x, y]) => ({ x, y, flameY: y + FLAME_SINK, scale: 1 }));
    anim.glows = []; anim.twinkles = []; anim.dots = [];
    await bake(`Corridor/corridor_${theme}.png`, { box, pivot: [360, L.hudH], crop: false,
      src: `source/corridor/corridor_${theme}.png (painted)`,
      note: 'Pivot = (360, hudH) at camX = 0. Pan: shift x by -camX*kx*s. Torch holders are empty; the flames are sprites.' },
    (g) => paintCorridor(g, theme));
    for (let i = 0; i < FLAME_FRAMES; i++) {
      const f = -0.28 + i * 0.56 / (FLAME_FRAMES - 1);
      await bake(`Corridor/torch_flame_${theme}_${i}.png`, { box: [-FLAME_H * 0.6, -FLAME_H * 1.2, FLAME_H * 1.2, FLAME_H * 1.25], pivot: [0, 0], scale: 4,
        src: `source/corridor/flame_${theme}.png`,
        note: `Flame for flicker f = ${f.toFixed(3)} (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + ${FLAME_SINK}), scale 1.` },
      (g) => paintFlame(g, theme, f));
    }
    TABLES[`corridor_${theme}`] = {
      theme, palette: THEMES[theme], camera: { camX: 0, bob: 0, kx: P.kx, camFollow: P.camFollow, camClamp: 60 },
      sprite: `Corridor/corridor_${theme}.png`, overscan: { x: Split.PAN, y: Split.BOB },
      sprites: { mist: 'Fx/dot.png (radius 16)', mote: 'Fx/dot.png', flame: `Corridor/torch_flame_${theme}_{0..6}.png` },
      ...anim,
    };
  }
});
