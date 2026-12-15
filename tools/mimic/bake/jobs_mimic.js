/* Mimic/: the chest you are. Upper jaw (lid edge), lower jaw, big tongue, view vignette,
 * chest body, belly board, sockets, locked plank, gold trim, tray, eye parts.
 * The belly and the tray have the look of the belly mock-up (2026-10-30): a light wooden frame
 * with dark ink round a dark board, sunken tan sockets, dark locked planks; the demo's flesh is gone.
 * Absolute parts are drawn at their place in the 720x1280 frame, and their pivot is a
 * named point of that frame (see each note), so placing the pivot at that point
 * reproduces the demo.
 */
'use strict';

// the belly mock-up's wood: frame light to dark, ink, the dark board, the cells
const WOOD = {
  hi: '#d79a5a', lo: '#a6662f', ink: '#3a2112', light: 'rgba(255,232,190,.5)',
  hurtHi: '#d8674a', hurtLo: '#a33a28',
  board: '#4a2b18', boardLo: '#3b2112', hurtBoard: '#5e2117', hurtBoardLo: '#47150e', boardInk: '#2a170c',
  socket: '#c8a578', socketRim: '#8a6440', plank: '#41291a', plankLo: '#352011', plankRim: '#24140a',
  lock: '#1f1209', lockEdge: '#80593a', slot: '#2f1c0f', slotRim: '#6b4a2e',
};

// a light wooden frame: top-to-bottom gradient, a bevel (light line inside the top, dark band along the bottom), ink
function woodFrame(g, x, y, w, h, r, hurt) {
  const frame = () => { g.beginPath(); g.roundRect(x, y, w, h, r); };
  const gr = g.createLinearGradient(0, y, 0, y + h);
  gr.addColorStop(0, hurt ? WOOD.hurtHi : WOOD.hi); gr.addColorStop(1, hurt ? WOOD.hurtLo : WOOD.lo);
  frame(); g.fillStyle = gr; g.fill();
  g.save(); frame(); g.clip();
  g.beginPath(); g.roundRect(x, y, w, h, r); g.roundRect(x, y - 6, w, h, r);
  g.fillStyle = 'rgba(60,25,8,.35)'; g.fill('evenodd');
  g.restore();
  g.strokeStyle = WOOD.light; g.lineWidth = 2.5; g.beginPath(); g.roundRect(x + 4.5, y + 4.5, w - 9, h - 9, Math.max(2, r - 4)); g.stroke();
  frame(); g.strokeStyle = WOOD.ink; g.lineWidth = 4; g.stroke();
}

// the dark board the cells sit on: inner shadow under the top edge, ink
function darkBoard(g, x, y, w, h, r, hurt) {
  const board = () => { g.beginPath(); g.roundRect(x, y, w, h, r); };
  const gr = g.createLinearGradient(0, y, 0, y + h);
  gr.addColorStop(0, hurt ? WOOD.hurtBoard : WOOD.board); gr.addColorStop(1, hurt ? WOOD.hurtBoardLo : WOOD.boardLo);
  board(); g.fillStyle = gr; g.fill();
  g.save(); board(); g.clip();
  const sh = g.createLinearGradient(0, y, 0, y + 30);
  sh.addColorStop(0, 'rgba(15,6,2,.6)'); sh.addColorStop(1, 'rgba(15,6,2,0)');
  g.fillStyle = sh; g.fillRect(x, y, w, 30);
  g.restore();
  board(); g.strokeStyle = WOOD.boardInk; g.lineWidth = 3; g.stroke();
}

// one cell tile (inset TILE_PAD, radius TILE_RAD, as the item blocks): fill, inner shadow under the top, rim
function cellTile(g, px, py, cs, fill, fillLo, rim) {
  const p = TILE_PAD, r = TILE_RAD, s = cs - 2 * p;
  const tile = () => { g.beginPath(); g.roundRect(px + p, py + p, s, s, r); };
  const gr = g.createLinearGradient(0, py + p, 0, py + p + s);
  gr.addColorStop(0, fill); gr.addColorStop(1, fillLo);
  tile(); g.fillStyle = gr; g.fill();
  g.save(); tile(); g.clip();
  const sh = g.createLinearGradient(0, py + p, 0, py + p + 14);
  sh.addColorStop(0, 'rgba(40,18,4,.42)'); sh.addColorStop(1, 'rgba(40,18,4,0)');
  g.fillStyle = sh; g.fillRect(px + p, py + p, s, 14);
  g.fillStyle = 'rgba(255,236,200,.18)'; g.fillRect(px + p, py + cs - p - 3, s, 3);
  g.restore();
  tile(); g.strokeStyle = rim; g.lineWidth = 2.4; g.stroke();
}

// the sunken lock of a closed cell (cell_locked) in a cell of size cs at the origin, in two parts so the tray's
// unlock (TrayUnlockFx) can swing the shackle open; lockC is the point both are drawn round
const lockC = (cs) => [cs / 2, cs / 2 + 6];
function lockShackle(g, cs) {
  const [cx, cy] = lockC(cs);
  const leg = (col, w) => {
    g.strokeStyle = col; g.lineWidth = w; g.lineCap = 'round';
    g.beginPath(); g.arc(cx, cy - 8, 10, Math.PI, 0); g.lineTo(cx + 10, cy - 4); g.moveTo(cx - 10, cy - 8); g.lineTo(cx - 10, cy - 4); g.stroke();
  };
  leg(WOOD.lockEdge, 9.5); leg(WOOD.lock, 5.5);
}
function lockBody(g, cs) {
  const [cx, cy] = lockC(cs);
  g.beginPath(); g.roundRect(cx - 16, cy - 6, 32, 25, 6);
  g.fillStyle = WOOD.lock; g.fill(); g.strokeStyle = WOOD.lockEdge; g.lineWidth = 2.2; g.stroke();
  g.fillStyle = WOOD.lockEdge; g.beginPath(); g.arc(cx, cy + 3, 3.6, 0, 7); g.fill(); g.fillRect(cx - 1.6, cy + 4, 3.2, 8);
}

job('mimic', async () => {
  const P = CFG.FPV, W = CFG.W, hud = L.hudH, vb = P.viewBot;

  // ---- stage background behind everything (seen around the chest and tray), tinted per theme. The demo's red carpet
  // under the chest is not in it but its own sprite, a child of the chest that scales and moves with it (the belly is
  // drawn to the screen, BellyFrame); it is cut from the same full stage, so its vignette and tint match.
  // buildBg's carpet (radius 10; its two gold lines lie inside) reaches 20 px under the demo's 5-row chest: it is drawn
  // as much shorter as the port's chest (L.rows) is.
  const CARPET = [46, 596, W - 92, L.bellyTop + L.rows * L.cell + 44 - 596], CARPET_CUT = 528 - CARPET[3];
  const corners = new Set(['46,596', '54,604', '62,612']);
  // buildBg with its three carpet rects (the fill, the gold line, the dashed line), told by their corner, left out or
  // shortened to the port's chest
  const withCarpet = (shown) => {
    const proto = CanvasRenderingContext2D.prototype, roundRect = proto.roundRect;
    proto.roundRect = function (x, y, w, h, ...rest) {
      if (!corners.has(x + ',' + y)) roundRect.call(this, x, y, w, h, ...rest);
      else if (shown) roundRect.call(this, x, y, w, h - CARPET_CUT, ...rest);
    };
    try { return R.buildBg(); } finally { proto.roundRect = roundRect; }
  };
  for (const theme of Object.keys(THEMES)) {
    R.themeId = theme; R.s = 1; R.dpr = 1;
    const full = withCarpet(true), bare = withCarpet(false);
    await bake(`Mimic/stage_bg_${theme}.png`, { box: [0, 0, W, CFG.H], pivot: [0, 0], crop: false, scale: 1, src: 'R.buildBg without the carpet',
      note: 'Full-frame stage behind the chest (slabs, side walls, vignette, theme tint; no carpet). Mostly covered; visible at the sides and around the tray. Pivot = frame top-left. 1 px per logical px.' },
    (g) => g.drawImage(bare, 0, 0, W, CFG.H));
    await bake(`Mimic/carpet_${theme}.png`, { box: CARPET, pivot: [CARPET[0], CARPET[1]], crop: false, scale: 1, src: 'R.buildBg carpet',
      note: 'The red carpet under the chest, cut from the full stage (its vignette and theme tint). A child of the chest; pivot = its top-left (46, 596). 1 px per logical px.' },
    (g) => { g.beginPath(); g.roundRect(CARPET[0], CARPET[1], CARPET[2], CARPET[3], 10); g.clip(); g.drawImage(full, 0, 0, W, CFG.H); });
  }

  // ---- view (upper half): vignette + cheeks, then the jaws
  await bake('Mimic/view_vignette.png', { box: [0, hud, W, vb - hud], pivot: [360, hud], crop: false, scale: 1, src: 'R.drawJaws mouth vignette + cheeks',
    note: 'Over the corridor, under the jaws. Pivot = (360, hudH). Baked at 1 px per logical px (gradients).' },
  (g) => {
    const vg = g.createRadialGradient(360, 360, 180, 360, 360, 480);
    vg.addColorStop(0, 'rgba(40,4,14,0)'); vg.addColorStop(1, 'rgba(40,4,14,.85)');
    g.fillStyle = vg; g.fillRect(0, hud, W, vb - hud);
    for (const side of [0, 1]) {
      const x0 = side ? W : 0, cg = g.createLinearGradient(x0, 0, side ? W - 70 : 70, 0);
      cg.addColorStop(0, 'rgba(90,14,34,.95)'); cg.addColorStop(1, 'rgba(90,14,34,0)');
      g.fillStyle = cg; g.fillRect(side ? W - 70 : 0, hud, 70, vb - hud);
    }
  });

  await bake('Mimic/jaw_upper_wood.png', { box: [0, 0, W, 32], pivot: [360, 0], crop: false, scale: 1, src: 'R.drawJaws lid wood',
    note: 'Wood of the lid edge, gradient woodLo -> wood. Stretch vertically from y = hudH to top + 16 (top = hudH + close - open). Pivot = top centre.' },
  (g) => { const lg = g.createLinearGradient(0, 0, 0, 32); lg.addColorStop(0, PAL.woodLo); lg.addColorStop(1, PAL.wood); g.fillStyle = lg; g.fillRect(0, 0, W, 32); });

  await bake('Mimic/jaw_upper.png', { box: [-60, -10, W + 120, 140], pivot: [360, 0], src: 'R.drawJaws upper jaw: goldBand + gum + teeth',
    note: 'Pivot = (360, top), top = hudH + close - open, close = jawClose()*jawSnap (95), open = mouthOpen*12. Clip to the view rect.' },
  (g) => {
    const top = 0;
    R.goldBand(g, -10, top + 8, W + 20, 8);
    const ug = g.createLinearGradient(0, top + 14, 0, top + 34);
    ug.addColorStop(0, '#5e1022'); ug.addColorStop(1, '#c4405e');
    g.fillStyle = ug; g.beginPath(); g.moveTo(0, top + 14); g.lineTo(W, top + 14); g.lineTo(W, top + 32); g.quadraticCurveTo(360, top + 14, 0, top + 32); g.closePath(); g.fill();
    R.teeth(g, -40, W + 40, top + 26, 1, 44, 7, 82);
  });

  await bake('Mimic/tongue_big.png', { box: [140, -50, 440, 140], pivot: [360, 0], src: 'R.drawJaws tongue',
    note: 'Pivot = (360 + tw, bot), tw = sin(tongueT*2.2)*18, bot = viewBot - close + open. Drawn before the lower jaw. Clip to the view rect.' },
  (g) => {
    const bot = 0, tw = 0;
    const tg = g.createLinearGradient(0, bot - 40, 0, bot + 40);
    tg.addColorStop(0, '#f0849c'); tg.addColorStop(1, '#a8304a');
    g.fillStyle = tg; g.strokeStyle = '#5e1022'; g.lineWidth = 3;
    g.beginPath(); g.ellipse(360 + tw, bot + 26, 200, 60, 0, Math.PI, 0); g.fill(); g.stroke();
    g.strokeStyle = 'rgba(110,20,40,.55)'; g.lineWidth = 4; g.beginPath(); g.moveTo(360 + tw, bot - 26); g.lineTo(360 + tw, bot + 20); g.stroke();
    g.fillStyle = 'rgba(255,255,255,.3)'; g.beginPath(); g.ellipse(290 + tw, bot - 8, 34, 9, -0.2, 0, 7); g.fill();
  });

  await bake('Mimic/jaw_lower.png', { box: [-50, -90, W + 100, 130], pivot: [360, 0], src: 'R.drawJaws lower jaw: gum + teeth',
    note: 'Pivot = (360, bot), bot = viewBot - close + open. Clip to the view rect (the gum runs to bot + 30).' },
  (g) => {
    const bot = 0;
    const gum = g.createLinearGradient(0, bot - 10, 0, bot + 30);
    gum.addColorStop(0, '#c4405e'); gum.addColorStop(1, '#5e1022');
    g.fillStyle = gum; g.beginPath(); g.moveTo(0, bot + 30); g.lineTo(0, bot - 4); g.quadraticCurveTo(360, bot + 26, W, bot - 4); g.lineTo(W, bot + 30); g.closePath(); g.fill();
    R.teeth(g, -30, W + 30, bot, -1, 38, 3, 78);
  });

  await bake('Mimic/rim.png', { box: [0, vb - 10, W, 44], pivot: [360, vb], src: 'R.drawJaws lower wood rim',
    note: 'Wood rim (the belly frame\'s wood) + gold band joining the view to the chest. Pivot = (360, viewBot). Not clipped.' },
  (g) => {
    const rg = g.createLinearGradient(0, vb - 4, 0, vb + 24);
    rg.addColorStop(0, WOOD.hi); rg.addColorStop(1, WOOD.lo);
    g.fillStyle = rg; g.beginPath(); g.roundRect(BELLY_X0 - 32, vb - 2, W - 2 * BELLY_X0 + 64, 26, 10); g.fill();
    g.strokeStyle = WOOD.ink; g.lineWidth = 3.5; g.stroke();
    R.goldBand(g, BELLY_X0 - 28, vb + 16, W - 2 * BELLY_X0 + 56, 6);
  });

  // ---- chest body + belly (drawMimic's sizes): the wooden frame and the dark board under the cells
  const bx0 = BELLY_X0 - 24, bx1 = W - BELLY_X0 + 24, by0 = 616, by1 = L.bellyTop + L.rows * L.cell + 24;
  const ix0 = BELLY_X0 - 8, iy0 = L.bellyTop - 10, iw = L.cols * L.cell + 16, ih = L.rows * L.cell + 18;
  const chestNote = `Absolute: pivot = top-left of the chest (${bx0}, ${by0}).`;
  await bake('Mimic/chest_shadow.png', { box: [0, by1 - 60, W, 120], pivot: [360, by1 + 4], scale: 1, src: 'R.drawMimic shadow',
    note: `Floor shadow under the chest. Pivot = (360, ${by1 + 4}).` },
  (g) => { const sh = g.createRadialGradient(360, by1, 40, 360, by1, 330); sh.addColorStop(0, 'rgba(0,0,0,.6)'); sh.addColorStop(1, 'rgba(0,0,0,0)'); g.fillStyle = sh; g.beginPath(); g.ellipse(360, by1 + 4, 330, 40, 0, 0, 7); g.fill(); });
  for (const hurt of [false, true]) {
    await bake(`Mimic/chest_body${hurt ? '_hurt' : ''}.png`, { box: [bx0 - 6, by0 - 6, bx1 - bx0 + 12, by1 - by0 + 12], pivot: [bx0, by0], src: 'jobs_mimic woodFrame',
      note: 'Light wooden frame, bevel, ink. ' + chestNote + (hurt ? ' Red wood, shown while hurtFlash > 0.' : '') },
    (g) => woodFrame(g, bx0, by0, bx1 - bx0, by1 - by0, 26, hurt));
    await bake(`Mimic/belly${hurt ? '_hurt' : ''}.png`, { box: [ix0 - 4, iy0 - 4, iw + 8, ih + 8], pivot: [ix0, iy0], src: 'jobs_mimic darkBoard',
      note: `Dark board under the cells, shadow under the top edge, ink. Pivot = top-left of the board (${ix0}, ${iy0}).` + (hurt ? ' Red, shown while hurtFlash > 0.' : '') },
    (g) => darkBoard(g, ix0, iy0, iw, ih, 16, hurt));
  }
  await bake('Mimic/belly_breathe.png', { box: [ix0 - 4, iy0 - 4, iw + 8, ih + 8], pivot: [ix0, iy0], src: 'jobs_mimic breathe glow',
    note: 'Warm glow over the board (the belly breathing). Alpha = breathe = 0.5 + 0.5*sin(1.6t). Same pivot as belly.' },
  (g) => {
    g.save(); g.beginPath(); g.roundRect(ix0, iy0, iw, ih, 16); g.clip();
    const gl = g.createRadialGradient(360, iy0 + ih * 0.5, 20, 360, iy0 + ih * 0.5, 320);
    gl.addColorStop(0, 'rgba(255,190,120,.12)'); gl.addColorStop(1, 'rgba(255,190,120,0)');
    g.fillStyle = gl; g.fillRect(ix0, iy0, iw, ih);
    g.restore();
  });

  const cell = L.cell;
  await bake('Mimic/socket.png', { box: [0, 0, cell, cell], pivot: [0, 0], src: 'jobs_mimic cellTile',
    note: 'Open belly cell: a sunken tan tile, the size of an item tile. Pivot = cell top-left (Combat.cellXY).' },
  (g) => cellTile(g, 0, 0, cell, WOOD.socket, mixColor(WOOD.socket, '#000000', 0.08), WOOD.socketRim));
  await bake('Mimic/cell_locked.png', { box: [0, 0, cell, cell], pivot: [0, 0], src: 'jobs_mimic cellTile + lock',
    note: 'Closed cell: a dark plank with a sunken lock. Pivot = cell top-left.' },
  (g) => {
    cellTile(g, 0, 0, cell, WOOD.plank, WOOD.plankLo, WOOD.plankRim);
    lockShackle(g, cell); lockBody(g, cell);
  });
  await bake('Mimic/corner.png', { box: [-4, -4, 52, 52], pivot: [0, 0], src: 'jobs_mimic corner cap',
    note: `Top-left gold cap round the frame's 26 px corner. Four copies: (${bx0}, ${by0}) as is, (${bx1}, ${by0}) flip X, (${bx0}, ${by1}) flip Y, (${bx1}, ${by1}) flip both.` },
  (g) => {
    const s = 46, r = 26, t = 10;
    g.beginPath(); g.moveTo(0, s); g.lineTo(0, r); g.arcTo(0, 0, r, 0, r); g.lineTo(s, 0); g.lineTo(s, t); g.lineTo(r, t);
    g.arcTo(t, t, t, r, r - t); g.lineTo(t, s); g.closePath();
    const gr = g.createLinearGradient(0, 0, s, s);
    gr.addColorStop(0, PAL.goldHi); gr.addColorStop(0.5, PAL.gold); gr.addColorStop(1, PAL.goldLo);
    g.fillStyle = gr; g.fill(); g.strokeStyle = WOOD.ink; g.lineWidth = 2.5; g.lineJoin = 'round'; g.stroke();
    g.fillStyle = WOOD.ink; g.beginPath(); g.arc(s - 7, t / 2, 2.2, 0, 7); g.arc(t / 2, s - 7, 2.2, 0, 7); g.fill();
  });
  await bake('Mimic/lock_plate.png', { box: [-30, -34, 60, 64], pivot: [0, 0], src: 'R.lockPlate', note: 'Gold lock plate, pivot = keyhole centre.' }, (g) => R.lockPlate(g, 0, 0));
  for (const h of [5, 6, 8]) {
    await bake(`Mimic/gold_band_${h}.png`, { box: [-2, -2, 64, h + 4], pivot: [0, 0], crop: false, border: [h / 2 + 2, 0, h / 2 + 2, 0], src: 'R.goldBand',
      note: `Gold band of height ${h}, 9-slice horizontally (keep the height). Pivot = left end top (x, y of goldBand) + 2 px margin.` },
    (g) => R.goldBand(g, 0, 0, 60, h));
  }

  // ---- tray (drawTray's sizes): the frame's wood round a dark well; the "LOOT" plaque is Ui/ribbon_gold + text.
  // 9-sliced for the shelf's bigger board (ShelfView): the borders hold the 24 px shadow margin, the wood, the well's
  // corners and, at the top, the well's inner shadow.
  const tx = 20, ty = L.trayY - 2, tw = W - 40, th = 154;
  await bake('Mimic/tray.png', { box: [0, ty - 24, W, th + 48], pivot: [360, ty], crop: false, border: [48, 52, 48, 72], src: 'jobs_mimic woodFrame + darkBoard',
    note: `Loot tray: wooden frame, dark well, 9-slice. Pivot = (360, ${ty}) (frame top centre). Plaque "LOOT" at (360, ${ty + 14}) = Ui/ribbon_gold + text.` },
  (g) => {
    g.save(); g.shadowColor = 'rgba(0,0,0,.55)'; g.shadowBlur = 16; g.shadowOffsetY = -2;
    g.fillStyle = WOOD.ink; g.beginPath(); g.roundRect(tx, ty, tw, th, 22); g.fill(); g.restore();
    woodFrame(g, tx, ty, tw, th, 22, false);
    darkBoard(g, tx + 14, ty + 18, tw - 28, th - 32, 14, false);
  });
  // ---- the Mimic's stats bar over the chest (not in the demo; MimicStatsView): the chest's wood round a dark board,
  // 9-sliced to the bar's width; its icons and numbers are the pack's icons and TMP.
  {
    const w = 160, h = 44, r = 14, m = 14;
    await bake('Mimic/stat_bar.png', { box: [-w / 2 - m, -h / 2 - m, w + 2 * m, h + 2 * m], pivot: [0, 0], crop: false, border: [m + 22, m + 18, m + 22, m + 18], src: 'jobs_mimic woodFrame + darkBoard',
      note: `Stats bar: wooden frame ${w}x${h} r ${r} round a dark board, drop shadow, 9-slice horizontally (keep the height; the borders hold the ${m} px margin, the wood and the round ends). Pivot = centre.` },
    (g) => {
      const x = -w / 2, y = -h / 2;
      g.save(); g.shadowColor = 'rgba(0,0,0,.55)'; g.shadowBlur = 10; g.shadowOffsetY = 3;
      g.fillStyle = WOOD.ink; g.beginPath(); g.roundRect(x, y, w, h, r); g.fill(); g.restore();
      woodFrame(g, x, y, w, h, r, false);
      darkBoard(g, x + 6, y + 6, w - 12, h - 12, r - 5, false);
    });
  }

  const S0 = L.traySlot;
  for (const hot of [false, true]) {
    await bake(`Mimic/tray_slot${hot ? '_hot' : ''}.png`, { box: [-2, -2, S0 + 4, S0 + 4], pivot: [0, 0], crop: false, border: [22, 22, 22, 22], src: 'jobs_mimic tray slot',
      note: `Tray slot ${S0}x${S0} (shrinks with more slots: 9-slice): a sunken dark tile. Pivot = slot top-left - 2 px margin.` + (hot ? ' Drop target highlight.' : '') },
    (g) => {
      const slot = () => { g.beginPath(); g.roundRect(1, 1, S0 - 2, S0 - 2, 12); };
      slot(); g.fillStyle = hot ? '#5c3c1c' : WOOD.slot; g.fill();
      g.save(); slot(); g.clip();
      const sh = g.createLinearGradient(0, 0, 0, 16); sh.addColorStop(0, 'rgba(0,0,0,.45)'); sh.addColorStop(1, 'rgba(0,0,0,0)');
      g.fillStyle = sh; g.fillRect(0, 0, S0, 16);
      g.fillStyle = 'rgba(255,220,170,.12)'; g.fillRect(0, S0 - 4, S0, 3);
      g.restore();
      slot(); g.strokeStyle = hot ? PAL.gold : WOOD.slotRim; g.lineWidth = hot ? 3 : 2; g.stroke();
    });
  }

  // ---- eye parts (R.eye; not shown in first person, used for menu / UI art). Pivot = eye centre.
  const E = (name, note, draw) => bake(`Mimic/eye_${name}.png`, { box: [-60, -60, 120, 120], pivot: [0, 0], src: 'R.eye', note }, draw);
  for (const angry of [false, true]) {
    const a = angry ? '_angry' : '';
    await E('socket' + a, 'Glowing dark socket.', (g) => { g.shadowColor = angry ? 'rgba(255,60,30,.9)' : 'rgba(255,150,60,.5)'; g.shadowBlur = angry ? 22 : 12; g.fillStyle = '#1a0a04'; g.beginPath(); g.ellipse(0, 0, 38, 29, 0, 0, 7); g.fill(); });
    await E('iris' + a, 'Iris r 15; offset (eyeX*12, eyeY*7).', (g) => { const ig = g.createRadialGradient(0, 0, 2, 0, 0, 15); ig.addColorStop(0, '#f6ff9a'); ig.addColorStop(0.5, angry ? '#ffb02a' : '#a6e030'); ig.addColorStop(1, angry ? '#8a2a00' : '#2f6a0e'); g.fillStyle = ig; g.beginPath(); g.arc(0, 0, 15, 0, 7); g.fill(); });
    await E('brow' + a, angry ? 'Angry brow for the right eye (side = +1); mirror X for the left.' : 'Brow.', (g) => {
      const side = 1; g.lineCap = 'round';
      const brow = () => { g.beginPath(); if (angry) { g.moveTo(-34 * side, -36); g.lineTo(26 * side, -22); } else { g.moveTo(-30, -30); g.quadraticCurveTo(0, -42, 30, -30); } };
      brow(); g.strokeStyle = PAL.woodDark; g.lineWidth = 11; g.stroke();
      brow(); g.strokeStyle = PAL.woodHi; g.lineWidth = 5; g.stroke();
    });
  }
  await E('white', 'Eyeball with red veins.', (g) => {
    const sg = g.createRadialGradient(-8, -8, 4, 0, 0, 32); sg.addColorStop(0, '#fffdf2'); sg.addColorStop(1, '#d9c8a0');
    g.fillStyle = sg; g.beginPath(); g.ellipse(0, 0, 32, 23, 0, 0, 7); g.fill();
    g.strokeStyle = 'rgba(200,40,40,.35)'; g.lineWidth = 1.2;
    for (const a of [0.3, 2.8, 3.6]) { g.beginPath(); g.moveTo(Math.cos(a) * 30, Math.sin(a) * 20); g.lineTo(Math.cos(a) * 18, Math.sin(a) * 12 + 3); g.stroke(); }
  });
  await E('pupil', 'Slit 4.5 x 12 (width + mouthOpen*1.5: scale X); with the iris offset.', (g) => { g.fillStyle = '#0a0a04'; g.beginPath(); g.ellipse(0, 0, 4.5, 12, 0, 0, 7); g.fill(); });
  await E('shine', 'Two highlights; with the iris offset.', (g) => { g.fillStyle = '#fff'; g.beginPath(); g.arc(-6, -7, 4, 0, 7); g.fill(); g.beginPath(); g.arc(5, 6, 1.8, 0, 7); g.fill(); });
  await E('lid', 'Closed wooden lid, shown while blinking (0.14 s every 2.2-5 s).', (g) => {
    const lg = g.createLinearGradient(0, -25, 0, 25); lg.addColorStop(0, PAL.woodHi); lg.addColorStop(1, PAL.wood);
    g.fillStyle = lg; g.beginPath(); g.ellipse(0, 0, 34, 25, 0, 0, 7); g.fill();
    g.strokeStyle = '#1a0a04'; g.lineWidth = 4; g.beginPath(); g.moveTo(-28, 2); g.quadraticCurveTo(0, 10, 28, 2); g.stroke();
  });
});

// The tray's unlock (TrayUnlockFx): cell_locked in its parts. The plank without the lock (pivot: the cell's top-left, as
// cell_locked), the shackle (pivot: the foot of its right leg, the hinge it swings open on) and the body (pivot: its
// centre). Each part's pivot is its point in the cell, so placed at the cell's top-left plus that point they redraw
// cell_locked exactly.
job('lockfx', async () => {
  const cell = L.cell, [cx, cy] = lockC(cell);
  await bake('Mimic/cell_plank.png', { box: [0, 0, cell, cell], pivot: [0, 0], src: 'jobs_mimic cellTile (plank)',
    note: 'cell_locked without its lock: the plank under the unlock. Pivot = cell top-left.' },
  (g) => cellTile(g, 0, 0, cell, WOOD.plank, WOOD.plankLo, WOOD.plankRim));
  await bake('Mimic/lock_shackle.png', { box: [0, 0, cell, cell], pivot: [cx + 10, cy - 4], src: 'jobs_mimic lockShackle',
    note: `cell_locked's shackle. Pivot = the foot of its right leg, (${cx + 10}, ${cy - 4}) from the cell's top-left.` },
  (g) => lockShackle(g, cell));
  await bake('Mimic/lock_body.png', { box: [0, 0, cell, cell], pivot: [cx, cy + 6.5], src: 'jobs_mimic lockBody',
    note: `cell_locked's lock body. Pivot = its centre, (${cx}, ${cy + 6.5}) from the cell's top-left.` },
  (g) => lockBody(g, cell));
});
