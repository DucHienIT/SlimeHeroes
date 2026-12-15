/* Items/: the item blocks at the belly cell size (cs = L.cell = 88) and the item pictures.
 *
 * Rotation = setItemRot, 90 deg clockwise steps. Every sprite is baked once and the views turn it with the
 * item (its light turns with it), so each has its pivot on the centre of its cell box: turned about the
 * pivot, it lands on any rotation's box. The picture is baked at the item's rotation 0; everything else
 * depends on the cells alone, so it is baked once per shape {fp}, in the shape's canonical turn (canonOf:
 * of its four rotations, the one with the smallest shapeKey, e.g. 2x2_0111 for every L of three cells),
 * and shared by every item with that shape:
 *   item_{id}_art.png         the item's picture over its rotation-0 shape (item_art.js)
 *   block_{tile}_{fp}.png     block: one tile per cell in a tile colour (TILE, item_art.js), joined
 *                             across the item's own seams, bottom bevel, top light, dark rim
 *   shape_{fp}.png            white silhouette: flash, sick tint, drag highlight, sweep mask
 *   shape_{fp}_ring.png       white evolve outline (star 4+); tint with the aura colour, over the block
 *   shape_{fp}_glow.png       white blurred aura stroke (star 4+, merge glow); tint, behind the block
 *   shape_{fp}_stone.png      petrified overlay (stun), without the "Ns" timer
 * What each item uses is written to Art/item_sprites.json (ArtTables reads it): { items: [{ id, art, block,
 * shape, turn }] }, file names without folder or extension; turn = clockwise quarter turns that put the
 * block and shape sprites on the item's rotation 0 (at rotation r, turn + r).
 * Block and picture are not cropped: both fill the cell box plus PIC_MARGIN, so the menu can lay one over
 * the other (ItemArt, two preserve-aspect Images over the same rect, each turned with its sides swapped).
 * Layer order: glow < block < ring < sweep (masked by shape) < picture < star pips / evo badge < stone.
 */
'use strict';

// the item's cells as one joined block of tiles (shapePath: a tile per cell plus bridges over the seams)
function blockPath(g, cells, cs, d) {
  const u = cs / 88;
  R.shapePath(g, cells, 0, 0, cs, (TILE_PAD + (d || 0)) * u, Math.max(1, (TILE_RAD - (d || 0)) * u));
}

function drawBlock(g, cells, cs, col) {
  const u = cs / 88, has = new Set(cells.map(c => c.join()));
  const dark = mixColor(col, ART_INK, 0.36), light = mixColor(col, '#ffffff', 0.4), rim = mixColor(col, ART_INK, 0.62);
  const l = artLayer(g);
  // body over its bottom bevel
  blockPath(l, cells, cs); l.fillStyle = dark; l.fill();
  l.save(); blockPath(l, cells, cs); l.clip(); l.translate(0, -5 * u); blockPath(l, cells, cs); l.fillStyle = col; l.fill(); l.restore();
  // light band along the top edges
  const t = artLayer(g);
  blockPath(t, cells, cs); t.fillStyle = light; t.fill();
  t.translate(0, 3.5 * u); t.globalCompositeOperation = 'destination-out'; blockPath(t, cells, cs); t.fill();
  artBlit(l, t, 'source-atop');
  // seams between the item's own cells: a groove, so each cell still reads as a tile
  l.lineCap = 'round';
  for (const [cx, cy] of cells) {
    const x0 = cx * cs, y0 = cy * cs, e = (TILE_PAD + TILE_RAD) * u;
    if (has.has([cx + 1, cy].join())) {
      l.strokeStyle = dark; l.lineWidth = 2.5 * u; l.beginPath(); l.moveTo(x0 + cs, y0 + e); l.lineTo(x0 + cs, y0 + cs - e); l.stroke();
      l.strokeStyle = light; l.lineWidth = 1.5 * u; l.beginPath(); l.moveTo(x0 + cs + 2.2 * u, y0 + e); l.lineTo(x0 + cs + 2.2 * u, y0 + cs - e); l.stroke();
    }
    if (has.has([cx, cy + 1].join())) {
      l.strokeStyle = dark; l.lineWidth = 2.5 * u; l.beginPath(); l.moveTo(x0 + e, y0 + cs); l.lineTo(x0 + cs - e, y0 + cs); l.stroke();
      l.strokeStyle = light; l.lineWidth = 1.5 * u; l.beginPath(); l.moveTo(x0 + e, y0 + cs + 2.2 * u); l.lineTo(x0 + cs - e, y0 + cs + 2.2 * u); l.stroke();
    }
  }
  // dark rim straddling the edge (the inset cut keeps it off the seams)
  const o = artLayer(g);
  blockPath(o, cells, cs); o.strokeStyle = rim; o.lineWidth = 3.2 * u; o.lineJoin = 'round'; o.stroke();
  o.globalCompositeOperation = 'destination-out'; blockPath(o, cells, cs, 1.6); o.fill();
  artBlit(l, o);
  artBlit(g, l);
}

// the cells as a file-name key: box size, then the box row by row (1 = a cell), e.g. 2x2_1110
function shapeKey(cells) {
  const b = U.bounds(cells), has = new Set(cells.map(c => c.join()));
  let bits = '';
  for (let y = 0; y < b.h; y++) for (let x = 0; x < b.w; x++) bits += has.has([x, y].join()) ? '1' : '0';
  return `${b.w}x${b.h}_${bits}`;
}

// a shape's canonical turn: of its four rotations (U.rotCells, clockwise), the one with the smallest key;
// turn = the clockwise quarter turns from it back to the shape as given
function canonOf(shape) {
  let best = null;
  for (let k = 0; k < 4; k++) {
    const cells = U.rotCells(shape, k), key = shapeKey(cells);
    if (!best || key < best.key) best = { key, cells, k };
  }
  return { key: best.key, cells: best.cells, turn: (4 - best.k) & 3 };
}

job('items', async () => {
  const cs = L.cell, M = 24, PIC_MARGIN = 8;
  const picBoxOf = (b) => [-PIC_MARGIN, -PIC_MARGIN, b.w * cs + 2 * PIC_MARGIN, b.h * cs + 2 * PIC_MARGIN];
  const centreOf = (b) => [b.w * cs / 2, b.h * cs / 2];
  // first pass: which shared sprite each item uses (and who uses each, for the manifest)
  const table = [], blocks = new Map(), shapes = new Map();
  for (const id of Object.keys(CFG.ITEMS)) {
    const c = canonOf(CFG.ITEMS[id].shape), tile = tileName(id), user = c.turn ? `${id} (turned ${c.turn * 90})` : id;
    table.push({ id, art: `item_${id}_art`, block: `block_${tile}_${c.key}`, shape: `shape_${c.key}`, turn: c.turn });
    if (!blocks.has(`${tile}_${c.key}`)) blocks.set(`${tile}_${c.key}`, { cells: c.cells, tile, users: [] });
    if (!shapes.has(c.key)) shapes.set(c.key, { cells: c.cells, users: [] });
    blocks.get(`${tile}_${c.key}`).users.push(user);
    shapes.get(c.key).users.push(user);
  }

  for (const { id, art } of table) {
    const b = U.bounds(CFG.ITEMS[id].shape);
    await bake(`Items/${art}.png`, { box: picBoxOf(b), crop: false, pivot: centreOf(b), src: 'item_art.js ITEM_ART',
      note: 'Picture over the rotation-0 shape; the views turn it with the item.' },
    (g) => { g.scale(cs, cs); drawItemArt(g, id); });
  }

  for (const [key, { cells, tile, users }] of blocks) {
    const b = U.bounds(cells), col = TILE_COLOR[tile];
    await bake(`Items/block_${key}.png`, { box: picBoxOf(b), crop: false, pivot: centreOf(b), src: 'jobs_items drawBlock',
      note: `cells ${JSON.stringify(cells)} (${b.w}x${b.h}), tile ${tile} ${col}. Used by ${users.join(', ')}.` },
    (g) => drawBlock(g, cells, cs, col));
  }

  for (const [fp, { cells, users }] of shapes) {
    const b = U.bounds(cells), pivot = centreOf(b);
    const box = [-M, -M, b.w * cs + 2 * M, b.h * cs + 2 * M];
    const base = `Items/shape_${fp}`, usedBy = ` Used by ${users.join(', ')}.`;
    const path = (g) => blockPath(g, cells, cs);
    // shapePath is a union of overlapping rects: stroking it also strokes the seams between
    // cells. Cutting out the shape inset by d removes them.
    const inset = (g, d) => blockPath(g, cells, cs, d * 88 / cs);

    await bake(`${base}.png`, { box, pivot, src: 'jobs_items blockPath', note: 'White silhouette.' + usedBy },
      (g) => { path(g); g.fillStyle = '#fff'; g.fill(); });
    // The evolve outline and the aura stroke are thinner than the demo's (cs*0.1 out, a cs*0.08 stroke): the
    // user's call, 2026-11-04, a star-4 / star-5 item's border read too thick.
    await bake(`${base}_ring.png`, { box, pivot, src: 'R.drawItem evo outline',
      note: 'White band from 2.5 px inside the edge to cs*0.035 outside (hides the block rim; the demo: cs*0.1).' + usedBy },
    (g) => {
      g.lineJoin = 'round'; g.strokeStyle = '#fff';
      path(g); g.lineWidth = cs * 0.035 * 2; g.stroke();
      g.globalCompositeOperation = 'destination-out'; inset(g, 2.5); g.fill();
    });
    await bake(`${base}_glow.png`, { box, pivot, src: 'R.drawAura',
      note: 'White stroke cs*0.05 (the demo: cs*0.08) with blur cs*0.25 (the demo pulses blur 0.13-0.37 cs: pulse alpha/scale). Purple #c77dff at star 4, rainbow at 5, gold #f0c04e for merge glow.' + usedBy },
    (g) => {
      path(g); g.shadowColor = '#fff'; g.shadowBlur = cs * 0.25; g.strokeStyle = '#fff'; g.lineWidth = cs * 0.05; g.stroke();
      g.shadowColor = 'transparent'; g.globalCompositeOperation = 'destination-out'; inset(g, cs * 0.04); g.fill();
    });
    await bake(`${base}_stone.png`, { box, pivot, src: 'R.drawItem stun overlay', note: 'Timer pill + text are runtime.' + usedBy },
    (g) => {
      const x = 0, y = 0;
      g.save(); path(g); g.clip();
      const sg = g.createLinearGradient(x, y, x, y + b.h * cs);
      sg.addColorStop(0, 'rgba(170,165,180,.92)'); sg.addColorStop(1, 'rgba(95,90,105,.92)');
      g.fillStyle = sg; g.fillRect(x - 4, y - 4, b.w * cs + 8, b.h * cs + 8);
      g.strokeStyle = 'rgba(40,36,48,.75)'; g.lineWidth = 2;
      for (const [cx, cy] of cells) {
        const px = x + cx * cs, py = y + cy * cs;
        g.beginPath(); g.moveTo(px + cs * 0.15, py + cs * 0.2); g.lineTo(px + cs * 0.42, py + cs * 0.48); g.lineTo(px + cs * 0.34, py + cs * 0.86);
        g.moveTo(px + cs * 0.42, py + cs * 0.48); g.lineTo(px + cs * 0.82, py + cs * 0.56); g.stroke();
        g.fillStyle = 'rgba(255,255,255,.15)'; g.beginPath(); g.arc(px + cs * 0.7, py + cs * 0.25, cs * 0.06, 0, 7); g.fill();
      }
      g.restore();
    });
  }

  // read by ArtTables (Refresh Belly Art / Refresh UiArt); an array, not a map, for JsonUtility
  await post('/json', { path: 'art:item_sprites.json', data: { items: table } });

  // evolve badge (star 4 / 5): big star with the number, at cell c0 top-left + cs*0.22
  for (const star of [4, 5]) {
    await bake(`Items/evo_badge_${star}.png`, { box: [-26, -26, 52, 52], pivot: [0, 0], scale: 4, src: 'R.evoBadge',
      note: `Base cs = 88 (r = 17.6). Without the aura-coloured blur. Pivot = badge centre = top-left of the first cell (top row, leftmost) + cs*0.22.` },
    (g) => {
      const bx = 0, by = 0, r = cs * 0.2;
      g.beginPath();
      for (let i = 0; i < 10; i++) { const a = -Math.PI / 2 + i * Math.PI / 5, rr = i % 2 ? r * 0.55 : r; g.lineTo(bx + Math.cos(a) * rr, by + Math.sin(a) * rr); }
      g.closePath();
      const gr = g.createLinearGradient(0, by - r, 0, by + r);
      if (star >= CFG.STAR.max) { gr.addColorStop(0, '#fff6c0'); gr.addColorStop(1, '#ff9a20'); } else { gr.addColorStop(0, '#f2d8ff'); gr.addColorStop(1, '#9a4ae0'); }
      g.fillStyle = gr; g.fill();
      g.strokeStyle = '#2a0a3a'; g.lineWidth = 2; g.stroke();
      g.font = `900 ${r * 0.95}px ${UI_FONT}`; g.textAlign = 'center'; g.textBaseline = 'middle';
      g.fillStyle = '#2a0a3a'; g.fillText(star, bx, by + r * 0.08);
    });
  }
});
