/* Ui/: canvas-drawn pieces the belly still draws in world space (render.js), without their text
 * (text is TMP): the item info card's panel and shadow, the tray's "LOOT" plaque, the merge tag. The menu,
 * the popups and the HUD are drawn with the GUI Pro-FantasyHero pack instead (docs/Mimic/ui.md).
 * 9-slice sprites carry their border in art_pivots.json; the postprocessor applies it.
 */
'use strict';

job('ui', async () => {
  const W = CFG.W, H = L.hudH;

  // ---- panel (R.panel): fill and frame split so the frame colour can vary
  const pw = 160, ph = 120;
  await bake('Ui/panel_fill.png', { box: [-2, -2, pw + 4, ph + 4], pivot: [0, 0], crop: false, border: [26, 26, 26, 26], src: 'R.panel fill',
    note: 'Dark panel with the inner highlight line, 9-slice. Drop shadow = Ui/soft_shadow.' },
  (g) => {
    const gr = g.createLinearGradient(0, 0, 0, ph); gr.addColorStop(0, 'rgba(40,24,30,.95)'); gr.addColorStop(1, 'rgba(18,10,16,.95)');
    g.fillStyle = gr; g.beginPath(); g.roundRect(0, 0, pw, ph, 20); g.fill();
    g.strokeStyle = 'rgba(255,255,255,.06)'; g.lineWidth = 2; g.beginPath(); g.roundRect(6, 6, pw - 12, ph - 12, 15); g.stroke();
  });
  await bake('Ui/panel_frame.png', { box: [-2, -2, pw + 4, ph + 4], pivot: [0, 0], crop: false, border: [26, 26, 26, 26], src: 'R.panel border',
    note: 'White 3 px frame r 20, 9-slice. Tint: gold #f0c04e, item type colour, aura colour.' },
  (g) => { g.strokeStyle = '#fff'; g.lineWidth = 3; g.beginPath(); g.roundRect(0, 0, pw, ph, 20); g.stroke(); });
  // Not in the demo: the info card is washed in the item's type colour (ItemInfoCard), strongest at the top.
  await bake('Ui/panel_wash.png', { box: [-2, -2, pw + 4, ph + 4], pivot: [0, 0], crop: false, border: [26, 26, 26, 26], src: 'jobs_ui panel wash',
    note: 'White panel r 20 over Ui/panel_fill, alpha 1 at the top fading to .25 at the bottom, 9-slice. Tint: the item type colour.' },
  (g) => {
    const gr = g.createLinearGradient(0, 0, 0, ph); gr.addColorStop(0, 'rgba(255,255,255,1)'); gr.addColorStop(1, 'rgba(255,255,255,.25)');
    g.fillStyle = gr; g.beginPath(); g.roundRect(0, 0, pw, ph, 20); g.fill();
  });
  await bake('Ui/soft_shadow.png', { box: [-24, -24, pw + 48, ph + 48], pivot: [0, 0], crop: false, border: [48, 48, 48, 48], src: 'R.panel shadow',
    note: 'Blurred black rounded rect (blur 20), 9-slice; place 24 px outside the panel and 8 px lower.' },
  (g) => { g.shadowColor = 'rgba(0,0,0,.6)'; g.shadowBlur = 20; g.shadowOffsetY = 0; g.fillStyle = '#000'; g.beginPath(); g.roundRect(0, 0, pw, ph, 20); g.fill(); g.globalCompositeOperation = 'destination-out'; g.shadowColor = 'transparent'; g.fill(); });

  // ---- the tray's "LOOT" plaque (the belly mock-up's gold tab) without text: 9-slice horizontally, keep the height
  {
    const w = 120, h = 34, r = 9;
    await bake('Ui/ribbon_gold.png', { box: [-w / 2 - 30, -h / 2 - 10, w + 60, h + 34], pivot: [0, 0], crop: false, border: [84, 0, 84, 0], src: 'jobs_ui plaque',
      note: 'Gold plaque with side tabs, bevel and dark ink, 9-slice horizontally (the borders hold the rounded ends). Pivot = centre. Text: TMP over it, dark brown.' },
    (g) => {
      const x = -w / 2, y = -h / 2, ink = '#3a2112';
      const plate = () => { g.beginPath(); g.roundRect(x, y, w, h, r); };
      g.save(); g.shadowColor = 'rgba(0,0,0,.45)'; g.shadowBlur = 6; g.shadowOffsetY = 3;
      for (const s of [-1, 1]) {
        g.beginPath(); g.roundRect(s < 0 ? x - 10 : x + w - 6, y + 6, 16, h - 12, 4);
        g.fillStyle = PAL.goldLo; g.fill(); g.strokeStyle = ink; g.lineWidth = 2.5; g.stroke();
      }
      plate(); g.fillStyle = ink; g.fill();
      g.restore();
      const gr = g.createLinearGradient(0, y, 0, y + h); gr.addColorStop(0, '#ffd866'); gr.addColorStop(1, '#f0a92a');
      plate(); g.fillStyle = gr; g.fill();
      g.save(); plate(); g.clip();
      g.beginPath(); g.roundRect(x, y, w, h, r); g.roundRect(x, y - 5, w, h, r); g.fillStyle = 'rgba(150,80,10,.45)'; g.fill('evenodd');
      g.fillStyle = 'rgba(255,250,210,.7)'; g.fillRect(x, y + 2, w, 2.5);
      g.restore();
      plate(); g.strokeStyle = ink; g.lineWidth = 3; g.stroke();
    });
  }

  // ---- the stats bar's change arrow (MimicStatsView): white, tinted green pointing up or red turned over
  await bake('Ui/stat_arrow.png', { box: [-14, -16, 28, 32], pivot: [0, 0], crop: false, src: 'jobs_ui stat arrow',
    note: 'Chunky up arrow 18 x 22, white with a grey lower half and dark ink, for the stats bar: tinted green (up) or red with flipY (down). Pivot = centre.' },
  (g) => {
    const ink = '#2a1810';
    const arrow = () => {
      g.beginPath(); g.moveTo(0, -11); g.lineTo(9, -1); g.lineTo(4, -1); g.lineTo(4, 11);
      g.lineTo(-4, 11); g.lineTo(-4, -1); g.lineTo(-9, -1); g.closePath();
    };
    g.lineJoin = 'round';
    arrow(); g.strokeStyle = ink; g.lineWidth = 5; g.stroke();
    arrow(); g.fillStyle = '#fff'; g.fill();
    g.save(); arrow(); g.clip(); g.fillStyle = '#c8c8c8'; g.fillRect(-10, 4, 20, 8); g.restore();
  });

  // ---- the item info card's slot and band (ItemInfoCard): a white rounded box and its 3 px frame, tinted
  {
    const s = 64, r = 12;
    await bake('Ui/box_fill.png', { box: [-2, -2, s + 4, s + 4], pivot: [0, 0], crop: false, border: [18, 18, 18, 18], src: 'jobs_ui box',
      note: 'White rounded box r 12, 9-slice. Tinted in the info card: the item slot (dark, toward the type colour) and the band (white, 8 %).' },
    (g) => { g.fillStyle = '#fff'; g.beginPath(); g.roundRect(0, 0, s, s, r); g.fill(); });
    await bake('Ui/box_frame.png', { box: [-2, -2, s + 4, s + 4], pivot: [0, 0], crop: false, border: [18, 18, 18, 18], src: 'jobs_ui box frame',
      note: 'White 3 px frame r 12 over Ui/box_fill, 9-slice. Tint: the item type colour (the info card slot).' },
    (g) => { g.strokeStyle = '#fff'; g.lineWidth = 3; g.beginPath(); g.roundRect(0, 0, s, s, r); g.stroke(); });
  }

  // ---- merge tag
  await bake('Ui/merge_tag.png', { box: [-18, -18, 136, 68], pivot: [0, 0], crop: false, border: [34, 34, 34, 34], src: 'R.mergeTag',
    note: 'Merge / evolve tag 100 x 32 with gold glow, 9-slice (width = text + 24). Text: TMP over it (Afacad Flux).' },
  (g) => {
    g.save(); g.shadowColor = '#ffd94a'; g.shadowBlur = 14; g.fillStyle = '#3a2000'; g.beginPath(); g.roundRect(0, 0, 100, 32, 16); g.fill(); g.restore();
    g.strokeStyle = PAL.gold; g.lineWidth = 2; g.beginPath(); g.roundRect(0, 0, 100, 32, 16); g.stroke();
  });
});
