/* Menu/: the chapter picture behind the Play tab (render.js drawMenuScene): the chapter's
 * empty corridor seen through the teeth (the demo's showcase horde is left out on purpose). Split so
 * the UI can dim a locked chapter between the picture and the jaws:
 *   menu_{chapter}.png  wood strip (0..hudH) + the painted corridor with steady torch flames (the gameplay's
 *                       own picture, jobs_corridor.js), frame y 0..viewBot
 *   menu_jaws.png       the jaws at rest, same for every chapter, frame y 0..viewBot+40
 * Pivot = frame top-left (0, 0) for the two full-width pictures.
 */
'use strict';

job('menu', async () => {
  const P = CFG.FPV;
  for (const ch of CFG.CHAPTERS) {
    R.themeId = ch.theme;
    G.time = 0.6;
    await bake(`Menu/menu_${ch.id}.png`, { box: [0, 0, CFG.W, P.viewBot], pivot: [0, 0], crop: false, scale: 1.5,
      src: 'render.js drawMenuScene (wood strip, painted corridor + flames; no showcase enemies)',
      note: 'Static frame (time 0.6). Locked chapter: dim with rgba(6,4,10,.72) over y hudH..viewBot, under menu_jaws. Baked at 1.5 px per logical px.' },
    (g) => seeded(9, () => {
      const wg = g.createLinearGradient(0, 0, 0, L.hudH);
      wg.addColorStop(0, '#2a140a'); wg.addColorStop(1, '#3a2014');
      g.fillStyle = wg; g.fillRect(0, 0, CFG.W, L.hudH);
      g.save(); R.clipView(g);
      paintCorridorScene(g, ch.theme);
      g.restore();
    }));
  }
  G.time = 0;
  await bake('Menu/menu_jaws.png', { box: [0, 0, CFG.W, P.viewBot + 40], pivot: [0, 0], crop: false, scale: 1.5, src: 'R.drawJaws at rest',
    note: 'Vignette, cheeks, tongue, both jaws and the rim, mouth at rest. Over menu_{chapter}. Baked at 1.5 px per logical px.' },
  (g) => R.drawJaws(g));
});
