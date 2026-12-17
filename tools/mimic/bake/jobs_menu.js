/* Menu/: the jaws at rest (render.js drawMenuScene's), same for every chapter:
 *   menu_jaws.png       frame y 0..viewBot+40, pivot = frame top-left (0, 0)
 * The chapter pictures it went over (menu_{chapter}.png: wood strip + the painted corridor with steady torch
 * flames) were removed on 2026-12-16: the Play page shows Menu/stage_{chapter}.png, painted (tools/mimic/road/stages.py).
 */
'use strict';

job('menu', async () => {
  const P = CFG.FPV;
  G.time = 0;
  await bake('Menu/menu_jaws.png', { box: [0, 0, CFG.W, P.viewBot + 40], pivot: [0, 0], crop: false, scale: 1.5, src: 'R.drawJaws at rest',
    note: 'Vignette, cheeks, tongue, both jaws and the rim, mouth at rest. Baked at 1.5 px per logical px.' },
  (g) => R.drawJaws(g));
});
