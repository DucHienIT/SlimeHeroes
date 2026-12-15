/* Static / animated split of the corridor.
 *
 * These are copies of render.js drawCorridor and scenery.js mine / lair with the
 * time-driven parts gated out: instead of being drawn they are recorded in `anim`
 * (logical position at camX = 0, bob = 0, plus the depth scale s so the pan can be
 * applied per instance). Everything else is the demo's code, line for line.
 * scenery.js tomb has nothing animated and is called as is.
 * If the demo's corridor changes, re-copy these three functions.
 */
'use strict';

const Split = {
  PAN: 40,   // logical px of overscan each side for the camera pan (camX is clamped to +-60, x moves by camX*s*kx)
  BOB: 8,    // logical px of overscan above / below for the head bob (+-3)

  newAnim() { return { mist: [], torches: [], glows: [], twinkles: [], dots: [], motes: null }; },

  // render.js drawCorridor, static parts only
  corridor(ctx, themeId, anim) {
    const P = CFG.FPV, X0 = 30, X1 = CFG.W - 30, H = P.wallH, T = Scenery.theme(themeId);
    const ox = -this.PAN, ow = CFG.W + 2 * this.PAN, oy = L.hudH - this.BOB, oh = P.viewBot + this.BOB - oy;
    const bg = ctx.createLinearGradient(0, L.hudH, 0, P.viewBot);
    bg.addColorStop(0, '#060408'); bg.addColorStop(1, '#1a1420');
    ctx.fillStyle = bg; ctx.fillRect(ox, oy, ow, oh);
    const yFar = L.gateY - 30, yNear = L.mouthY + P.near + 60;
    const rows = []; for (let y = yFar; y < yNear; y += 36) rows.push(y); rows.push(yNear);
    const lanes = []; for (let x = X0; x <= X1 + 1; x += 66) lanes.push(x);
    const quad = (a, b, cc, d) => { ctx.beginPath(); ctx.moveTo(a[0], a[1]); ctx.lineTo(b[0], b[1]); ctx.lineTo(cc[0], cc[1]); ctx.lineTo(d[0], d[1]); ctx.closePath(); };
    for (let i = 0; i < rows.length - 1; i++) {
      const a = R.proj(X0, rows[i]), b = R.proj(X1, rows[i]), cc = R.proj(X1, rows[i + 1]), d = R.proj(X0, rows[i + 1]);
      quad([a.x, a.y - H * a.s], [b.x, b.y - H * b.s], [cc.x, cc.y - H * cc.s], [d.x, d.y - H * d.s]);
      ctx.fillStyle = T.ceil[i % 2]; ctx.fill();
      ctx.strokeStyle = 'rgba(0,0,0,.5)'; ctx.lineWidth = 2; ctx.stroke();
    }
    for (let i = 0; i < rows.length - 1; i++) for (let j = 0; j < lanes.length - 1; j++) {
      const a = R.proj(lanes[j], rows[i]), b = R.proj(lanes[j + 1], rows[i]), cc = R.proj(lanes[j + 1], rows[i + 1]), d = R.proj(lanes[j], rows[i + 1]);
      const v = (i * 7 + j * 13 + ((i * j) % 5)) % 6;
      quad([a.x, a.y], [b.x, b.y], [cc.x, cc.y], [d.x, d.y]);
      ctx.fillStyle = `hsl(${T.fh + v * 3},${T.fs + v}%,${T.fl + v * 1.3 + i * 0.45}%)`; ctx.fill();
      ctx.strokeStyle = 'rgba(0,0,0,.5)'; ctx.lineWidth = Math.max(1, a.s * 1.6); ctx.stroke();
      if (v === 2 && themeId === 'dungeon') { ctx.fillStyle = 'rgba(90,140,70,.12)'; ctx.beginPath(); ctx.ellipse((a.x + cc.x) / 2, (a.y + cc.y) / 2, 10 * a.s, 4 * a.s, 0, 0, 7); ctx.fill(); }
    }
    const pn = R.proj(360, yNear), pf = R.proj(360, yFar);
    const path = ctx.createLinearGradient(0, pf.y, 0, P.viewBot);
    path.addColorStop(0, 'rgba(150,115,80,0)'); path.addColorStop(1, 'rgba(150,115,80,.16)');
    ctx.fillStyle = path;
    quad([pf.x - 40 * pf.s, pf.y], [pf.x + 40 * pf.s, pf.y], [pn.x + 170 * pn.s * P.kx, pn.y], [pn.x - 170 * pn.s * P.kx, pn.y]); ctx.fill();
    for (const side of [0, 1]) {
      const wx = side ? X1 : X0;
      for (let i = 0; i < rows.length - 1; i++) {
        const f0 = R.proj(wx, rows[i]), f1 = R.proj(wx, rows[i + 1]);
        quad([f0.x, f0.y], [f1.x, f1.y], [f1.x, f1.y - H * f1.s], [f0.x, f0.y - H * f0.s]);
        ctx.fillStyle = `hsl(${T.wh},${T.ws}%,${T.wl + ((i * 5 + side * 3) % 4) + i * 0.4}%)`; ctx.fill();
        ctx.strokeStyle = 'rgba(0,0,0,.45)'; ctx.lineWidth = 2; ctx.stroke();
        ctx.strokeStyle = 'rgba(0,0,0,.3)'; ctx.lineWidth = 1.5;
        for (let q = 1; q < 5; q++) { ctx.beginPath(); ctx.moveTo(f0.x, f0.y - H * f0.s * q / 5); ctx.lineTo(f1.x, f1.y - H * f1.s * q / 5); ctx.stroke(); }
      }
    }
    const bl = R.proj(X0, yFar), br = R.proj(X1, yFar);
    const top = bl.y - H * bl.s;
    ctx.fillStyle = T.back; ctx.fillRect(bl.x, top, br.x - bl.x, bl.y - top);
    ctx.strokeStyle = 'rgba(0,0,0,.35)'; ctx.lineWidth = 1;
    for (let yy = top + 10; yy < bl.y; yy += 10) { ctx.beginPath(); ctx.moveTo(bl.x, yy); ctx.lineTo(br.x, yy); ctx.stroke(); }
    const g = R.proj(360, yFar), gw = P.gateW * g.s * P.kx, gh = P.gateH * g.s;
    const arch = () => { ctx.beginPath(); ctx.moveTo(g.x - gw, g.y); ctx.lineTo(g.x - gw, g.y - gh + gw); ctx.arc(g.x, g.y - gh + gw, gw, Math.PI, 0); ctx.lineTo(g.x + gw, g.y); ctx.closePath(); };
    arch(); ctx.strokeStyle = T.arch; ctx.lineWidth = 14 * g.s; ctx.stroke();
    const dark = ctx.createRadialGradient(g.x, g.y - gh * 0.3, 2, g.x, g.y - gh * 0.3, gh);
    dark.addColorStop(0, '#000'); dark.addColorStop(1, '#0c0910');
    arch(); ctx.fillStyle = dark; ctx.fill();
    ctx.strokeStyle = T.bars; ctx.lineWidth = 4 * g.s;
    for (let i = -3; i <= 3; i++) { ctx.beginPath(); ctx.moveTo(g.x + i * gw / 3.5, g.y - gh); ctx.lineTo(g.x + i * gw / 3.5, g.y - gh * 0.82); ctx.stroke(); }
    // ANIM: gate mist, three ellipses drifting x = cx + sin(time*0.4 + i*2)*20
    for (let i = 0; i < 3; i++) {
      anim.mist.push({ x: g.x, y: g.y - 4 + i * 4, rx: gw * 1.6 + i * 10, ry: 10, rgb: T.mist, alpha: 0.08,
        drift: { amp: 20, freq: 0.4, phase: i * 2 }, s: g.s });
    }
    if (themeId === 'mine') this.mine(ctx, X0, X1, H, yFar, yNear, anim, 'static');
    else if (themeId === 'tomb') Scenery.tomb(ctx, X0, X1, H, yFar, yNear);
    else if (themeId === 'lair') this.lair(ctx, X0, X1, H, yFar, yNear, anim, 'static');
    const fogEnd = R.proj(360, L.gateY + 160).y;
    const fog = ctx.createLinearGradient(0, top, 0, fogEnd);
    fog.addColorStop(0, `rgba(${T.fog},.55)`); fog.addColorStop(1, `rgba(${T.fog},0)`);
    ctx.fillStyle = fog; ctx.fillRect(ox, top, ow, fogEnd - top);
    // torches: the stick + bracket stay in the static layer; glow and flame are instances
    for (const [wx, wy] of [[X0, 230], [X1, 230], [X0, 400], [X1, 400]]) {
      const p = R.proj(wx, wy), ty = p.y - P.torchH * p.s, sc = p.k * 1.3;
      ctx.save(); ctx.translate(p.x, ty); ctx.scale(sc, sc); ctx.translate(-p.x, -ty);
      const x = p.x, y = ty + 14;
      ctx.fillStyle = '#3a2416'; ctx.beginPath(); ctx.roundRect(x - 5, y - 6, 10, 26, 3); ctx.fill();
      ctx.fillStyle = '#6b6f78'; ctx.fillRect(x - 8, y - 8, 16, 5);
      ctx.restore();
      anim.torches.push({
        x: p.x, y: ty, scale: round4(sc), s: round4(p.s),
        glow: { r: 150 * p.s, rgb: T.light, peak: 0.42, flicker: { amp: 0.07, freq: 11, phase: wx + wy } },
        flame: { originY: ty + 14 * sc, colors: T.flame, f: '0.18*sin(t*13 + x + y) + 0.1*sin(t*7.7 + y)', x: wx, y: wy },
      });
    }
    anim.motes = { count: 46, rgb: T.mote, alpha: '0.2 + 0.25*sin(p*2)', radius: 'U.rand(1,2.6)*1.4', rise: 'U.rand(6,18) px/s',
      spawnY: [90, 590], sway: 8, panFactor: 0.5 };
  },

  // scenery.js mine; layer 'static' leaves out the crystal glow (pulses) and records it
  mine(ctx, X0, X1, H, yFar, yNear, anim) {
    const P = (x, y) => R.proj(x, y);
    ctx.lineCap = 'round';
    for (let y = yFar + 10; y < yNear; y += 26) {
      const a = P(318, y), b = P(402, y);
      ctx.strokeStyle = '#3a2412'; ctx.lineWidth = Math.max(2, 9 * a.s); ctx.beginPath(); ctx.moveTo(a.x, a.y); ctx.lineTo(b.x, b.y); ctx.stroke();
    }
    for (const rx of [332, 388]) {
      ctx.strokeStyle = '#8a8f99'; ctx.lineWidth = 3;
      ctx.beginPath();
      for (let y = yFar; y <= yNear; y += 12) { const p = P(rx, y); if (y === yFar) ctx.moveTo(p.x, p.y - 2); else ctx.lineTo(p.x, p.y - 2); }
      ctx.stroke();
    }
    for (const y of [200, 320, 450]) {
      const a = P(X0 + 8, y), b = P(X1 - 8, y), s = a.s;
      ctx.strokeStyle = '#2a1608'; ctx.lineWidth = 20 * s + 4;
      ctx.beginPath(); ctx.moveTo(a.x, a.y); ctx.lineTo(a.x, a.y - H * s); ctx.lineTo(b.x, b.y - H * s); ctx.lineTo(b.x, b.y); ctx.stroke();
      ctx.strokeStyle = '#7a4a22'; ctx.lineWidth = 20 * s;
      ctx.beginPath(); ctx.moveTo(a.x, a.y); ctx.lineTo(a.x, a.y - H * s); ctx.lineTo(b.x, b.y - H * s); ctx.lineTo(b.x, b.y); ctx.stroke();
      ctx.strokeStyle = 'rgba(255,220,160,.18)'; ctx.lineWidth = 4 * s;
      ctx.beginPath(); ctx.moveTo(a.x + 5 * s, a.y); ctx.lineTo(a.x + 5 * s, a.y - H * s + 5 * s); ctx.lineTo(b.x - 5 * s, b.y - H * s + 5 * s); ctx.stroke();
      const lp = P(360, y), ly = lp.y - H * s + 18 * s;
      ctx.strokeStyle = '#222'; ctx.lineWidth = 2; ctx.beginPath(); ctx.moveTo(lp.x, lp.y - H * s + 8 * s); ctx.lineTo(lp.x, ly); ctx.stroke();
      ctx.save(); ctx.globalCompositeOperation = 'lighter';
      const g = ctx.createRadialGradient(lp.x, ly + 8 * s, 1, lp.x, ly + 8 * s, 110 * s);
      g.addColorStop(0, 'rgba(255,200,110,.5)'); g.addColorStop(1, 'rgba(255,160,60,0)');
      ctx.fillStyle = g; ctx.beginPath(); ctx.arc(lp.x, ly + 8 * s, 110 * s, 0, 7); ctx.fill(); ctx.restore();
      ctx.fillStyle = '#ffe08a'; ctx.beginPath(); ctx.roundRect(lp.x - 6 * s, ly, 12 * s, 16 * s, 3 * s); ctx.fill();
    }
    const cr = [[X0, 260, 0.55], [X1, 230, 0.4], [X0, 380, 0.3], [X1, 400, 0.6], [X0, 470, 0.7], [X1, 160, 0.5]];
    for (const [wx, wy, hh] of cr) {
      const p = P(wx, wy), s = p.s, cx = p.x + (wx < 360 ? 4 : -4) * s, cy = p.y - H * s * hh;
      // ANIM: additive glow, alpha 0.45*(0.6 + 0.4*sin(time*2 + wy))
      anim.glows.push({ x: cx, y: cy, r: 70 * s, rgb: '110,230,255', peak: 0.45, profile: 'linear', additive: true,
        pulse: { base: 0.6, amp: 0.4, freq: 2, phase: wy }, s });
      for (let i = -1; i <= 1; i++) {
        const tx = cx + i * 9 * s, h = (26 - Math.abs(i) * 8) * s, a = i * 0.45 + (wx < 360 ? 0.3 : -0.3);
        ctx.save(); ctx.translate(tx, cy); ctx.rotate(a);
        ctx.fillStyle = i ? '#5ac8e8' : '#9ff0ff'; ctx.strokeStyle = '#1a4a5a'; ctx.lineWidth = 1.5;
        ctx.beginPath(); ctx.moveTo(-5 * s, 0); ctx.lineTo(0, -h); ctx.lineTo(5 * s, 0); ctx.closePath(); ctx.fill(); ctx.stroke();
        ctx.restore();
      }
    }
    const k = P(250, 330), s = k.s;
    ctx.fillStyle = '#4a4f58'; ctx.strokeStyle = '#141414'; ctx.lineWidth = 2;
    ctx.beginPath(); ctx.moveTo(k.x - 34 * s, k.y - 40 * s); ctx.lineTo(k.x + 34 * s, k.y - 40 * s); ctx.lineTo(k.x + 26 * s, k.y - 8 * s); ctx.lineTo(k.x - 26 * s, k.y - 8 * s); ctx.closePath(); ctx.fill(); ctx.stroke();
    ctx.fillStyle = '#c8a050'; for (let i = 0; i < 4; i++) { ctx.beginPath(); ctx.arc(k.x + (i - 1.5) * 13 * s, k.y - 42 * s, 7 * s, 0, 7); ctx.fill(); }
    ctx.fillStyle = '#1a1a1a'; for (const sx of [-1, 1]) { ctx.beginPath(); ctx.arc(k.x + sx * 18 * s, k.y - 6 * s, 7 * s, 0, 7); ctx.fill(); }
    ctx.lineCap = 'butt';
  },

  // scenery.js lair; layer 'static' = gold piles, emoji, dragon skull;
  // layer 'lava' = the lava cracks alone at full glow (they pulse)
  lair(ctx, X0, X1, H, yFar, yNear, anim, layer) {
    const P = (x, y) => R.proj(x, y);
    let seed = 19; const rnd = () => (seed = (seed * 16807) % 2147483647) / 2147483647;
    for (let i = 0; i < 6; i++) {
      let x = U.lerp(X0 + 80, X1 - 80, rnd()), y = U.lerp(yFar + 30, yNear - 60, rnd());
      const pts = [P(x, y)];
      for (let j = 0; j < 4; j++) { x += U.lerp(-30, 30, rnd()); y += U.lerp(10, 26, rnd()); pts.push(P(x, y)); }
      if (layer !== 'lava') continue;
      const glow = 1;
      ctx.save(); ctx.lineCap = 'round'; ctx.lineJoin = 'round';
      ctx.shadowColor = '#ff6a10'; ctx.shadowBlur = 14;
      ctx.strokeStyle = `rgba(255,${110 + 60 * glow},30,${0.7 + 0.3 * glow})`; ctx.lineWidth = Math.max(1.5, 4 * pts[0].s);
      ctx.beginPath(); pts.forEach((p, k) => k ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)); ctx.stroke();
      ctx.restore();
    }
    if (layer === 'lava') return;
    for (const side of [0, 1]) for (let wy = 150; wy < 520; wy += 55) {
      const p = P(side ? X1 - 30 - (wy % 3) * 12 : X0 + 30 + (wy % 3) * 12, wy), s = p.s;
      const hh = (40 + (wy % 4) * 14) * s, ww = (80 + (wy % 5) * 10) * s;
      const g = ctx.createLinearGradient(0, p.y - hh, 0, p.y);
      g.addColorStop(0, '#ffe27a'); g.addColorStop(0.5, '#d9a62e'); g.addColorStop(1, '#7a5410');
      ctx.fillStyle = g; ctx.beginPath(); ctx.moveTo(p.x - ww / 2, p.y); ctx.quadraticCurveTo(p.x, p.y - hh * 2, p.x + ww / 2, p.y); ctx.closePath(); ctx.fill();
      // ANIM: twinkle k shows while sin(time*3 + wy + k*2) > 0.7
      for (let k = 0; k < 4; k++) {
        anim.twinkles.push({ x: p.x + (k - 1.5) * ww * 0.2, y: p.y - hh * (0.4 + 0.15 * k), size: s, freq: 3, phase: wy + k * 2, threshold: 0.7, sprite: 'Fx/twinkle.png' });
      }
      if (wy % 110 === 40) { ctx.font = `${26 * s}px ${EMOJI_FONT}`; ctx.textAlign = 'center'; ctx.fillText(wy % 220 === 40 ? '👑' : '🏺', p.x, p.y - hh * 0.9); }
    }
    const g = P(360, yFar), s = g.s, gy = g.y - 250 * s;
    ctx.fillStyle = '#d8ccb0'; ctx.strokeStyle = '#3a2a1a'; ctx.lineWidth = 2;
    for (const sx of [-1, 1]) {
      ctx.beginPath(); ctx.moveTo(g.x + sx * 40 * s, gy); ctx.quadraticCurveTo(g.x + sx * 120 * s, gy - 30 * s, g.x + sx * 150 * s, gy - 90 * s); ctx.quadraticCurveTo(g.x + sx * 100 * s, gy - 30 * s, g.x + sx * 30 * s, gy + 14 * s); ctx.fill(); ctx.stroke();
    }
    ctx.beginPath(); ctx.ellipse(g.x, gy + 8 * s, 70 * s, 42 * s, 0, 0, 7); ctx.fill(); ctx.stroke();
    ctx.fillStyle = '#1a0806';
    for (const sx of [-1, 1]) { ctx.beginPath(); ctx.ellipse(g.x + sx * 26 * s, gy + 2 * s, 14 * s, 10 * s, sx * 0.3, 0, 7); ctx.fill(); }
    // ANIM: ember eyes, alpha 0.5 + 0.3*sin(time*3)
    for (const sx of [-1, 1]) anim.dots.push({ x: g.x + sx * 26 * s, y: gy + 3 * s, r: 4 * s, rgb: '255,90,20', alpha: { base: 0.5, amp: 0.3, freq: 3, phase: 0 }, sprite: 'Fx/dot.png' });
    for (let i = -3; i <= 3; i++) { ctx.fillStyle = '#efe6d0'; ctx.beginPath(); ctx.moveTo(g.x + i * 14 * s - 5 * s, gy + 40 * s); ctx.lineTo(g.x + i * 14 * s, gy + 56 * s); ctx.lineTo(g.x + i * 14 * s + 5 * s, gy + 40 * s); ctx.fill(); }
  },

  // the flame of render.js torch() alone, for a given flicker f (body is in the static layer)
  flame(ctx, x, y, flame, f) {
    const fl = ctx.createLinearGradient(0, y - 34, 0, y - 6);
    fl.addColorStop(0, 'rgba(255,90,20,0)'); fl.addColorStop(0.4, flame[0]); fl.addColorStop(1, flame[1]);
    ctx.fillStyle = fl;
    ctx.beginPath(); ctx.moveTo(x - 8, y - 8); ctx.quadraticCurveTo(x - 9, y - 22, x + f * 10, y - 34 - f * 6); ctx.quadraticCurveTo(x + 9, y - 22, x + 8, y - 8); ctx.closePath(); ctx.fill();
    ctx.fillStyle = '#fff6c8'; ctx.beginPath(); ctx.ellipse(x, y - 13, 3, 6, 0, 0, 7); ctx.fill();
  },
};
