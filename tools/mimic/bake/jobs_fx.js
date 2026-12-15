/* Fx/: generic runtime sprites (glows, rings, dots), projectiles, combat fx, tele overlays.
 * Sprites whose colour the demo varies at runtime are baked WHITE and tinted from data;
 * sprites with a fixed demo colour keep it. "Base size" in a note = the logical size the
 * sprite was baked at; the runtime scale is (wanted size / base size).
 */
'use strict';

job('fx', async () => {
  const C = (x, y, r) => [x - r, y - r, 2 * r, 2 * r];

  // ---- generic shapes
  await bake('Fx/dot.png', { box: C(0, 0, 18), pivot: [0, 0], scale: 4, src: 'arc fills (sparks, motes, mist, embers)',
    note: 'White disc, base radius 16. Tint + alpha from data. Non-uniform scale gives the demo\'s ellipses (mist, hurt streaks).' },
  (g) => { g.fillStyle = '#fff'; g.beginPath(); g.arc(0, 0, 16, 0, 7); g.fill(); });

  await bake('Fx/glow_linear.png', { box: C(0, 0, 64), pivot: [0, 0], src: 'createRadialGradient glows',
    note: 'White, alpha 1 -> 0 linear over base radius 64. Tint with the glow colour, alpha = its peak. Additive where the demo uses lighter.' },
  (g) => { const gr = g.createRadialGradient(0, 0, 0, 0, 0, 64); gr.addColorStop(0, '#fff'); gr.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = gr; g.fillRect(-64, -64, 128, 128); });

  await bake('Fx/glow_torch.png', { box: C(0, 0, 64), pivot: [0, 0], src: 'render.js drawCorridor torch glow',
    note: 'White, 3-stop torch falloff (1, 0.333 at 0.4, 0) over base radius 64. Tint = theme light, alpha 0.42, additive.' },
  (g) => { const gr = g.createRadialGradient(0, 0, 0, 0, 0, 64); gr.addColorStop(0, '#fff'); gr.addColorStop(0.4, 'rgba(255,255,255,.3333)'); gr.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = gr; g.fillRect(-64, -64, 128, 128); });

  await bake('Fx/twinkle.png', { box: [-5, -13, 10, 26], pivot: [0, 0], scale: 4, src: 'scenery.js lair gold twinkle',
    note: 'Base size s = 2 (scale = s/2). Colour baked (#fff3b0).' },
  (g) => { const s = 2; g.fillStyle = '#fff3b0'; g.beginPath(); g.moveTo(0, -6 * s); g.lineTo(2 * s, 0); g.lineTo(0, 6 * s); g.lineTo(-2 * s, 0); g.fill(); });

  await bake('Fx/star.png', { box: C(0, 0, 16), pivot: [0, 0], scale: 4, src: 'R.star',
    note: 'Gold star, base radius 12 (scale = r/12). Stun stars, star pips on items and loot, synergy star.' },
  (g) => R.star(g, 0, 0, 12));

  await bake('Fx/ring.png', { box: C(0, 0, 54), pivot: [0, 0], src: 'drawFx blast ring',
    note: 'White circle stroke, base radius 50, width 4. Tint.' },
  (g) => { g.strokeStyle = '#fff'; g.lineWidth = 4; g.beginPath(); g.arc(0, 0, 50, 0, 7); g.stroke(); });

  await bake('Fx/ring_glow.png', { box: C(0, 0, 80), pivot: [0, 0], src: 'R.ringBurst',
    note: 'White glowing ring, base radius 50, width 5, blur 14. Tint (merge 255,217,74 / evolve 210,140,255 / sparkle 150,255,180). Radius 30+(1-a)*50; the 8 dots are Fx/dot.' },
  (g) => { g.shadowColor = '#fff'; g.shadowBlur = 14; g.strokeStyle = '#fff'; g.lineWidth = 5; g.beginPath(); g.arc(0, 0, 50, 0, 7); g.stroke(); });

  await bake('Fx/pill.png', { box: [-20, -8, 40, 16], pivot: [0, 0], crop: false, border: [8, 8, 8, 8], scale: 4, src: 'roundRect bars, pierce trail',
    note: 'White capsule 40x16, 9-slice. HP bars, pierce trail (round-cap line).' },
  (g) => { g.fillStyle = '#fff'; g.beginPath(); g.roundRect(-20, -8, 40, 16, 8); g.fill(); });

  await bake('Fx/sweep.png', { box: [-44, -150, 88, 300], pivot: [0, 0], crop: false, src: 'drawItem evo sweep',
    note: 'White band (0 -> .38 -> 0) one cell wide. Rotate 45 deg, move across the item under the item shape mask.' },
  (g) => { const gr = g.createLinearGradient(-44, 0, 44, 0); gr.addColorStop(0, 'rgba(255,255,255,0)'); gr.addColorStop(0.5, 'rgba(255,255,255,.38)'); gr.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = gr; g.fillRect(-44, -150, 88, 300); });

  await bake('Fx/square.png', { box: [-4, -4, 8, 8], pivot: [0, 0], crop: false, src: 'item charge fill',
    note: 'White square 8x8. Item charge: the mask over the part of the picture still to charge.' },
  (g) => { g.fillStyle = '#fff'; g.fillRect(-4, -4, 8, 8); });

  await bake('Fx/cell_glow.png', { box: [-70, -70, 140, 140], pivot: [-44, -44], src: 'drawFxBelly stoneBurst / grow',
    note: 'White rounded cell (inset 4, r 14) with blur 20, pivot = cell top-left. Tint grow 160,255,180 / stone 220,220,230; alpha = a*0.6 / a*0.8.' },
  (g) => { g.shadowColor = '#fff'; g.shadowBlur = 20; g.fillStyle = '#fff'; g.beginPath(); g.roundRect(-44 + 4, -44 + 4, 80, 80, 14); g.fill(); });

  // ---- the Equipment screen's power up / down (EquipmentPowerFx, not in the demo): glowing arrows without ink, their
  // colour baked (a light head, the body, the tail fading out, a halo)
  {
    const arrow = (g) => {
      g.beginPath(); g.moveTo(0, -26); g.lineTo(17, -6); g.lineTo(7, -6); g.lineTo(7, 26);
      g.lineTo(-7, 26); g.lineTo(-7, -6); g.lineTo(-17, -6); g.closePath();
    };
    const paint = (g, core, body, tail, glow) => {
      g.lineJoin = 'round';
      const fade = (stops) => { const gr = g.createLinearGradient(0, -26, 0, 26); for (const [t, c] of stops) gr.addColorStop(t, c); return gr; };
      // halo: strongest at the head
      g.save(); g.shadowColor = `rgba(${glow},.85)`; g.shadowBlur = 8; arrow(g);
      g.fillStyle = fade([[0, `rgba(${glow},1)`], [0.6, `rgba(${glow},.8)`], [1, `rgba(${glow},0)`]]); g.fill(); g.restore();
      // body: light at the head, its colour down the shaft, the tail fading out (rounded by a stroke of itself)
      const fill = fade([[0, `rgb(${core})`], [0.31, `rgb(${body})`], [0.65, `rgb(${body})`], [1, `rgba(${tail},0)`]]);
      arrow(g); g.fillStyle = fill; g.fill(); g.strokeStyle = fill; g.lineWidth = 5; g.stroke();
      // a bright inner head
      g.save(); g.translate(0, 2); g.scale(0.72, 0.72); arrow(g);
      g.fillStyle = fade([[0, 'rgba(255,255,255,.9)'], [0.35, 'rgba(255,255,255,.47)'], [0.73, 'rgba(255,255,255,0)']]); g.fill(); g.restore();
    };
    await bake('Fx/power_up.png', { box: [-24, -36, 48, 72], pivot: [0, 0], crop: false, src: 'jobs_fx power arrow',
      note: 'Green glowing up arrow 34 x 52, no ink, colour baked: not tinted. Pivot = centre.' },
    (g) => paint(g, '236,255,214', '110,240,70', '40,190,40', '90,255,60'));
    await bake('Fx/power_down.png', { box: [-24, -36, 48, 72], pivot: [0, 0], crop: false, src: 'jobs_fx power arrow',
      note: 'Red glowing down arrow 34 x 52 (the up one in red, turned over), no ink, colour baked: not tinted. Pivot = centre.' },
    (g) => { g.scale(1, -1); paint(g, '255,228,214', '255,96,76', '205,40,40', '255,70,50'); });
  }

  // ---- enemy-side runtime sprites
  await bake('Fx/enemy_shadow.png', { box: [-52, -22, 104, 44], pivot: [0, 0], src: 'drawEnemy ground shadow',
    note: 'Base r = 50 (scale = r/50), drawn at (e.x, e.y + r*0.9). Flyers: alpha x0.6, width x0.8.' },
  (g) => { const r = 50, sg = g.createRadialGradient(0, 0, 2, 0, 0, r); sg.addColorStop(0, 'rgba(0,0,0,.5)'); sg.addColorStop(1, 'rgba(0,0,0,0)'); g.fillStyle = sg; g.beginPath(); g.ellipse(0, 0, r, r * 0.38, 0, 0, 7); g.fill(); });

  for (const [n, r] of [[150, 150], [200, 200]]) {
    await bake(`Fx/aura_ring_${n}.png`, { box: [-r * 0.55 - 4, -r * 0.2 - 4, r * 1.1 + 8, r * 0.4 + 8], pivot: [0, 0], src: 'drawEnemy aura ring',
      note: `White dashed ellipse for aura radius ${r} (shieldbearer 150 armor 140,190,255 / bard 200 haste 255,140,220), alpha 0.35+0.15*sin(4t). The demo scrolls the dash.` },
    (g) => { g.strokeStyle = '#fff'; g.lineWidth = 3; g.setLineDash([10, 8]); g.beginPath(); g.ellipse(0, 0, r * 0.55, r * 0.2, 0, 0, 7); g.stroke(); });
  }
  await bake('Fx/aura_arc.png', { box: [-62, -62, 124, 70], pivot: [0, 0], src: 'drawEnemy auraArmor arc',
    note: 'Blue shield arc over an ally of the shieldbearer, base r = 50 (centre at body x, y - r*0.2).' },
  (g) => { const r = 50; g.strokeStyle = 'rgba(140,190,255,.55)'; g.lineWidth = 3; g.beginPath(); g.arc(0, 0, r * 1.15, Math.PI * 1.1, Math.PI * 1.9); g.stroke(); });

  await bake('Fx/slow_ring.png', { box: [-52, -22, 104, 44], pivot: [0, 0], src: 'R.drawStatus slow',
    note: 'Ice ring under the feet, base r = 50, at (e.x, e.y + r*0.9).' },
  (g) => { const r = 50; g.strokeStyle = 'rgba(140,210,255,.85)'; g.lineWidth = 3; g.beginPath(); g.ellipse(0, 0, r * 0.95, r * 0.35, 0, 0, 7); g.stroke(); g.fillStyle = 'rgba(160,220,255,.25)'; g.fill(); });

  await bake('Fx/bleed_drop.png', { box: [-5, -7, 10, 14], pivot: [0, 0], scale: 4, src: 'R.drawStatus bleed', note: 'Red drop 3 x 4.5.' },
  (g) => { g.fillStyle = '#e02a3a'; g.beginPath(); g.ellipse(0, 0, 3, 4.5, 0, 0, 7); g.fill(); });

  // ---- loot on the floor
  await bake('Fx/loot_glow.png', { box: C(0, 0, 38), pivot: [0, 0], src: 'drawFloorLoot glow', note: 'Radius 38, drawn behind the item icon.' },
  (g) => { const gl = g.createRadialGradient(0, 0, 2, 0, 0, 38); gl.addColorStop(0, 'rgba(255,230,120,.7)'); gl.addColorStop(1, 'rgba(255,200,60,0)'); g.fillStyle = gl; g.beginPath(); g.arc(0, 0, 38, 0, 7); g.fill(); });
  await bake('Fx/loot_rays.png', { box: C(0, 0, 46), pivot: [0, 0], src: 'drawFloorLoot rays', note: '6 rays, rotate at 1.2 rad/s.' },
  (g) => { g.fillStyle = 'rgba(255,240,170,.28)'; for (let i = 0; i < 6; i++) { g.rotate(Math.PI / 3); g.beginPath(); g.moveTo(-4, 0); g.lineTo(0, -44); g.lineTo(4, 0); g.fill(); } });

  // ---- combat fx
  const blasts = { yellow: '#ffcf4a', green: '#99ff66', orange: '#ff8a3a', lime: '#9be86a' };
  for (const [n, col] of Object.entries(blasts)) {
    await bake(`Fx/blast_${n}.png`, { box: C(0, 0, 100), pivot: [0, 0], src: 'R.drawFx blast',
      note: `Blast fill for ${col}, base radius 100 at a = 1. Radius f.r*(1.15 - a*0.4), alpha x a. Ring = Fx/ring tinted ${col}.` },
    (g) => { const gr = g.createRadialGradient(0, 0, 2, 0, 0, 100); gr.addColorStop(0, 'rgba(255,255,230,.9)'); gr.addColorStop(0.4, R.withA(col.length === 4 ? '#' + [...col.slice(1)].map(c => c + c).join('') : col, 0.6)); gr.addColorStop(1, R.withA(col.length === 4 ? '#' + [...col.slice(1)].map(c => c + c).join('') : col, 0)); g.fillStyle = gr; g.beginPath(); g.arc(0, 0, 100, 0, 7); g.fill(); });
  }

  await bake('Fx/slash.png', { box: C(0, 0, 100), pivot: [0, 0], src: 'R.drawFx slash',
    note: 'Arc at f.r = 100 (radius 80), a = 1. Rotate by (1 - a) rad, fade, scale f.r/100.' },
  (g) => { g.shadowColor = '#bfe0ff'; g.shadowBlur = 12; g.strokeStyle = '#f0f8ff'; g.lineWidth = 9; g.lineCap = 'round'; g.beginPath(); g.arc(0, 0, 80, -2.5, -0.5); g.stroke(); });

  for (let v = 0; v < 4; v++) {
    await bake(`Fx/bolt_${v}.png`, { box: [-20, -40, 240, 80], pivot: [0, 0], src: 'R.drawFx bolt',
      note: 'Lightning from (0,0) to (200,0); stretch/rotate to the two ends, pick a variant per frame.' },
    (g) => seeded(101 + v * 37, () => {
      g.shadowColor = '#fff27a'; g.shadowBlur = 16;
      const pts = [[0, 0]]; for (let i = 1; i < 6; i++) pts.push([200 * i / 6 + U.rand(-14, 14), U.rand(-14, 14)]); pts.push([200, 0]);
      for (const [w, c] of [[7, '#ffe23a'], [3, '#ffffff']]) { g.strokeStyle = c; g.lineWidth = w; g.beginPath(); pts.forEach(([x, y], i) => i ? g.lineTo(x, y) : g.moveTo(x, y)); g.stroke(); }
    }));
  }
  await bake('Fx/beam.png', { box: [-16, -16, 132, 32], pivot: [0, 0], src: 'R.drawFx beam',
    note: 'White line (0,0)->(100,0), width 6, blur 12. Tint f.color (cleric heal #ffe680); stretch to length.' },
  (g) => { g.shadowColor = '#fff'; g.shadowBlur = 12; g.strokeStyle = '#fff'; g.lineWidth = 6; g.beginPath(); g.moveTo(0, 0); g.lineTo(100, 0); g.stroke(); });

  for (const [n, s] of [['upper', -1], ['lower', 1]]) {
    await bake(`Fx/chomp_${n}.png`, { box: [-42, -24, 84, 48], pivot: [0, 0], src: 'R.drawFx chomp',
      note: `One half of the small wooden bite at the target. Place at y = ${s < 0 ? '-' : '+'}(4 + open*26), open = t < .45 ? 1 - t/.45 : 0; scale 1+(1-a)*0.15.` },
    (g) => {
      const oy = 0;
      g.fillStyle = PAL.wood; g.strokeStyle = PAL.woodDark; g.lineWidth = 3;
      g.beginPath(); g.roundRect(-38, oy + (s < 0 ? -14 : 0), 76, 14, 6); g.fill(); g.stroke();
      g.fillStyle = '#fff8e4'; g.strokeStyle = '#4e3a1c'; g.lineWidth = 2;
      for (let i = -2; i <= 2; i++) { g.beginPath(); g.moveTo(i * 14 - 7, oy); g.lineTo(i * 14, oy - s * 18); g.lineTo(i * 14 + 7, oy); g.closePath(); g.fill(); g.stroke(); }
    });
  }

  await bake('Fx/zone_base.png', { box: [-102, -62, 204, 124], pivot: [0, 0], src: 'R.drawZones',
    note: 'Fire zone pool at z.r = 100, a = 1 (scale z.r/100). Drawn flat on the floor (y squashed by 0.45).' },
  (g) => { const z = { x: 0, y: 0, r: 100 }; const gr = g.createRadialGradient(0, 0, 4, 0, 0, z.r); gr.addColorStop(0, 'rgba(255,220,90,.55)'); gr.addColorStop(0.6, 'rgba(255,90,20,.35)'); gr.addColorStop(1, 'rgba(120,20,0,0)'); g.fillStyle = gr; g.beginPath(); g.ellipse(0, 0, z.r, z.r * 0.6, 0, 0, 7); g.fill(); });
  for (let i = 0; i < 3; i++) {
    await bake(`Fx/zone_flame_${i}.png`, { box: [-8, -24, 16, 26], pivot: [0, 0], scale: 4, src: 'R.drawZones flame lick',
      note: `Flame lick colour ${i} (lick k uses k % 3), height 18; scale y = h/18 with h = 14 + 8*sin(12t + k*1.7). Pivot at the base.` },
    (g) => { const h = 18; g.fillStyle = `rgba(255,${150 + i * 30},40,.8)`; g.beginPath(); g.moveTo(-6, 0); g.quadraticCurveTo(-5, -h * 0.6, 0, -h); g.quadraticCurveTo(5, -h * 0.6, 6, 0); g.fill(); });
  }

  await bake('Fx/burp.png', { box: [0, L.hudH, CFG.W, CFG.FPV.viewBot - L.hudH], pivot: [360, CFG.FPV.viewBot], crop: false, scale: 1, src: 'R.drawJaws burp',
    note: 'Fire belch over the whole view at a = 1 (alpha x a). Pivot = throat (360, bot). Baked at 1 px per logical px.' },
  (g) => { const bot = CFG.FPV.viewBot; const gr = g.createRadialGradient(360, bot, 10, 360, bot - 120, 380); gr.addColorStop(0, 'rgba(255,235,120,1)'); gr.addColorStop(0.45, 'rgba(255,120,30,.75)'); gr.addColorStop(1, 'rgba(255,60,0,0)'); g.fillStyle = gr; g.fillRect(0, L.hudH, CFG.W, bot - L.hudH); });

  await bake('Fx/hurt_vignette.png', { box: [0, 0, CFG.W, CFG.H], pivot: [360, 640], crop: false, scale: 0.5, src: 'R.draw hurtFlash',
    note: 'Full-screen red vignette with edge alpha 1; runtime alpha = min(1, hurtFlash*1.4). Baked at 0.5 px per logical px (smooth gradient).' },
  (g) => { const v = g.createRadialGradient(360, 640, 300, 360, 640, 760); v.addColorStop(0, 'rgba(220,20,30,0)'); v.addColorStop(1, 'rgba(220,20,30,1)'); g.fillStyle = v; g.fillRect(0, 0, CFG.W, CFG.H); });

  // ---- banner / evolve rays (hue frozen at time 0; rotate at runtime)
  for (const gold of [true, false]) {
    await bake(`Fx/banner_rays_${gold ? 'gold' : 'purple'}.png`, { box: C(0, 0, 302), pivot: [0, 0], scale: 1, src: 'R.drawBanner rays',
      note: '16 rays of length 300, rotate at 0.6 rad/s. Baked at 1 px per logical px.' },
    (g) => { for (let i = 0; i < 16; i++) { g.rotate(Math.PI / 8); g.fillStyle = gold ? `hsla(${(i * 22) % 360},100%,70%,.18)` : 'rgba(220,170,255,.16)'; g.beginPath(); g.moveTo(-10, 0); g.lineTo(0, -300); g.lineTo(10, 0); g.fill(); } });
  }
  await bake('Fx/evo_rays.png', { box: C(0, 0, 128), pivot: [0, 0], src: 'R.drawAura star 5 rays',
    note: '10 rainbow rays of length 125 (R = 100) at cs = 88; scale = 1.25R/125, rotate 0.8 rad/s.' },
  (g) => { const cs = 88; for (let i = 0; i < 10; i++) { g.rotate(Math.PI / 5); g.fillStyle = `hsla(${(i * 36) % 360},100%,70%,.22)`; g.beginPath(); g.moveTo(-cs * 0.06, 0); g.lineTo(0, -125); g.lineTo(cs * 0.06, 0); g.fill(); } });

  // ---- projectiles (pointing +x, pivot = projectile position)
  const proj = (kind, extra) => Object.assign({ kind, x: 0, y: 0, tx: 100, ty: 0, ang: 0, spin: 0 }, extra);
  for (const kind of ['arrow', 'eArrow', 'eBolt', 'fireball']) {
    await bake(`Fx/proj_${kind.toLowerCase()}.png`, { box: [-64, -30, 100, 60], pivot: [0, 0], src: `R.drawProjs ${kind}`,
      note: 'Points along +x; rotate to the flight angle. Trail included.' },
    (g) => R.drawProjs(g, [proj(kind)]));
  }
  await bake('Fx/proj_throw_trail.png', { box: [-36, -6, 42, 12], pivot: [0, 0], src: 'R.drawProjs throw',
    note: 'White streak behind a thrown item (icon drawn on top, 32 px, spinning).' },
  (g) => { g.strokeStyle = 'rgba(255,255,255,.25)'; g.lineWidth = 8; g.lineCap = 'round'; g.beginPath(); g.moveTo(0, 0); g.lineTo(-30, 0); g.stroke(); });
  await bake('Fx/proj_spit_trail.png', { box: [-90, -36, 126, 72], pivot: [0, 0], src: 'R.drawProjs spit',
    note: 'Green slime trail + glow behind a spat item (icon drawn on top, 48 px, spinning).' },
  (g) => {
    for (let i = 1; i < 6; i++) { g.fillStyle = `rgba(170,240,100,${0.45 - i * 0.07})`; g.beginPath(); g.arc(-i * 14, 0, 18 - i * 2.5, 0, 7); g.fill(); }
    const gr = g.createRadialGradient(0, 0, 4, 0, 0, 34); gr.addColorStop(0, 'rgba(200,255,140,.8)'); gr.addColorStop(1, 'rgba(120,220,60,0)'); g.fillStyle = gr; g.beginPath(); g.arc(0, 0, 34, 0, 7); g.fill();
  });

  // ---- tongue tube segments (drawn as 25 circles: all outlines first, then all fills)
  await bake('Fx/tongue_seg_outline.png', { box: C(0, 0, 50), pivot: [0, 0], src: 'drawFloorLootFP tongue', note: 'Base r = 46 (+3 outline). Scale r/46.' },
  (g) => { g.fillStyle = '#6e1428'; g.beginPath(); g.arc(0, 0, 49, 0, 7); g.fill(); });
  await bake('Fx/tongue_seg_fill.png', { box: C(0, 0, 47), pivot: [0, 0], src: 'drawFloorLootFP tongue', note: 'Base r = 46. Scale r/46.' },
  (g) => { const r = 46; g.fillStyle = '#e8708a'; g.beginPath(); g.arc(0, 0, r, 0, 7); g.fill(); g.fillStyle = 'rgba(255,255,255,.18)'; g.beginPath(); g.arc(-r * 0.35, -r * 0.35, r * 0.3, 0, 7); g.fill(); });

  // ---- tele (spell warnings on the belly), one set per kind in its own colour
  const cell = L.cell, shapes = {};
  for (const d of Object.values(CFG.ENEMIES)) for (const s of d.skills || []) {
    if (s.k !== 'cast') continue;
    const set = shapes[s.tele] = shapes[s.tele] || new Set();
    if (s.shape === 'rect') set.add(`${s.w}x${s.h}`);
    else if (s.shape === 'col') set.add(`1x${L.rows}`);
    else if (s.shape === 'row') set.add(`${L.cols}x1`);
  }
  for (const [kind, TL] of Object.entries(CFG.TELE)) {
    const col = TL.col;
    const rects = [...(shapes[kind] || [])].map(s => s.split('x').map(Number));
    const fill = (g, w, h, r, inset) => { g.fillStyle = `rgba(${col},1)`; g.beginPath(); g.roundRect(inset, inset, w - 2 * inset, h - 2 * inset, r); g.fill(); };
    const border = (g, w, h, r, inset) => { g.shadowColor = `rgb(${col})`; g.shadowBlur = 16; g.strokeStyle = `rgba(${col},1)`; g.lineWidth = 4; g.setLineDash([14, 8]); g.beginPath(); g.roundRect(inset, inset, w - 2 * inset, h - 2 * inset, r); g.stroke(); };
    const tnote = 'Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s.';
    await bake(`Fx/Tele/tele_${kind}_cell_fill.png`, { box: [-20, -20, cell + 40, cell + 40], pivot: [0, 0], src: 'R.drawTeleCells (per-cell shapes)', note: 'One cell, inset 4, r 14. ' + tnote }, (g) => fill(g, cell, cell, 14, 4));
    await bake(`Fx/Tele/tele_${kind}_cell_border.png`, { box: [-20, -20, cell + 40, cell + 40], pivot: [0, 0], src: 'R.drawTeleCells (per-cell shapes)', note: 'One cell dashed border. ' + tnote }, (g) => border(g, cell, cell, 14, 4));
    for (const [w, h] of rects) {
      await bake(`Fx/Tele/tele_${kind}_${w}x${h}_fill.png`, { box: [-20, -20, w * cell + 40, h * cell + 40], pivot: [0, 0], src: 'R.drawTeleCells (rect shape)', note: `${w}x${h} cells, inset 3, r 16. ` + tnote }, (g) => fill(g, w * cell, h * cell, 16, 3));
      await bake(`Fx/Tele/tele_${kind}_${w}x${h}_border.png`, { box: [-20, -20, w * cell + 40, h * cell + 40], pivot: [0, 0], src: 'R.drawTeleCells (rect shape)', note: `${w}x${h} dashed border. ` + tnote }, (g) => border(g, w * cell, h * cell, 16, 3));
    }
    await bake(`Fx/Tele/tele_${kind}_rune.png`, { box: C(0, 0, 54), pivot: [0, 0], src: 'R.drawTeleCells rune ring',
      note: 'Base radius 50 (rr = min(w, h, 2 cells)*0.32; scale rr/50). Rotates 1.5 rad/s at the block centre.' },
    (g) => { const rr = 50; g.strokeStyle = `rgba(${col},.7)`; g.lineWidth = 2; g.beginPath(); g.arc(0, 0, rr, 0, 7); g.stroke(); for (let i = 0; i < 6; i++) { const a = i * Math.PI / 3; g.beginPath(); g.moveTo(Math.cos(a) * rr, Math.sin(a) * rr); g.lineTo(Math.cos(a + 2.1) * rr, Math.sin(a + 2.1) * rr); g.stroke(); } });
    await bake(`Fx/Tele/tele_${kind}_arc.png`, { box: C(0, 0, 36), pivot: [0, 0], scale: 4, src: 'R.drawTeleCells countdown arc',
      note: 'Full countdown ring r 30, width 7; the demo shows the remaining (1 - p) clockwise from 12 o\'clock (radial fill).' },
    (g) => { g.lineWidth = 7; g.strokeStyle = `rgba(${col},1)`; g.beginPath(); g.arc(0, 0, 30, 0, 7); g.stroke(); });
  }
});
