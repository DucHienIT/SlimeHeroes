/* Enemies/: every enemy type, pivot at the feet = the floor point the demo projects
 * (withProj yOff = r*0.95, r = d.r * L.enemyDraw). Drawn with R.drawEnemy at G.time = 0.
 * The foes in soldier_art.js SOLDIER_TALL are painted pictures: soldier_art.js wraps R.drawEnemy and gives the
 * rider its wing picture.
 *
 * Left out of the body (runtime sprites, see Fx/): ground shadow, boss / enrage glow,
 * aura ring, shieldbearer arc, status (slow ring, bleed drop, stun stars), carried item,
 * hp bar. The walk bob (|sin(walkT*9)|*4 up), lunge (lunge*10 down) and the flyer's
 * hover wobble (+-6) are offsets applied to the whole sprite.
 *
 * Per type:   enemy_{type}.png        idle / neutral legs
 *             enemy_{type}_stepA.png  legs at sin(walkT*9) = +1 (left leg down 4, right up 4)
 *             enemy_{type}_stepB.png  legs at sin(walkT*9) = -1
 *             enemy_{type}_flash.png  hit flash (the demo whitens fills, keeps ink)
 * Variants:   _enraged (berserker, slayer; golem -> _broken), _burrow0..3 (miner mound),
 *             _bones (skeleton, deathknight revive pile), rider wing as its own sprite.
 */
'use strict';

function fakeEnemy(type, extra) {
  return Object.assign({
    id: 0, type, d: CFG.ENEMIES[type], x: 0, y: 0, lunge: 0, walkT: 0, state: 'idle', flash: 0,
    carry: [], hp: 1, maxHp: 1, armor: 0, auraArmor: 0, enraged: false, phased: false, under: false, reviveT: 0,
  }, extra);
}

job('enemies', async () => {
  for (const [type, D] of Object.entries(CFG.ENEMIES)) {
    const r = D.r * L.enemyDraw, lk = D.look || {};
    const isForm = !!lk.form;
    // the demo's forms had no legs; the golem's painted picture has, only the ghost floats
    const legs = !isForm || (SOLDIER_TYPES.includes(type) && lk.form !== 'ghost');
    // body-only copy of the definition: no boss glow, no aura ring, wings drawn separately
    const body = Object.assign({}, D, { boss: false, aura: undefined, look: lk.wings ? Object.assign({}, lk, { wings: undefined }) : D.look });
    const box = [-4.2 * r, -4.2 * r - 50, 8.4 * r, 5.6 * r + 50];
    const feet = [0, r * 0.95];
    const air = D.fly ? ' Flyer: the body is baked 34 px above the feet (hover), add sin(3t + id)*6.' : '';
    const draw = (extra, skip) => (g) => seeded(11, () => R.drawEnemy(skipFills(g, skip), fakeEnemy(type, Object.assign({ d: body }, extra))));
    const stepT = { A: (Math.PI / 2) / 9, B: (3 * Math.PI / 2) / 9 };

    const variants = [['', {}, 1]];
    if (D.enrage) variants.push([lk.form === 'golem' ? '_broken' : '_enraged', { enraged: true }, 2]);
    for (const [suffix, extra, skip] of variants) {
      const name = `Enemies/enemy_${type}${suffix}`;
      await bake(`${name}.png`, { box, pivot: feet, src: 'R.drawEnemy' + (lk.form ? ` / Scenery.form(${lk.form})` : ''), note: `r = ${r}.${air}` }, draw(extra, skip));
      if (legs) {
        for (const k of ['A', 'B']) {
          // state 'walk' lifts the body by the bob; e.y = 4 puts it back so only the legs move
          await bake(`${name}_step${k}.png`, { box, pivot: feet, src: 'R.drawEnemy walk legs', note: `sin(walkT*9) = ${k === 'A' ? '+1' : '-1'}.` },
            draw(Object.assign({ state: 'walk', walkT: stepT[k], y: 4 }, extra), skip));
        }
      }
      await bake(`${name}_flash.png`, { box, pivot: feet, src: 'R.drawEnemy flash', note: 'Hit flash, shown for e.flash > 0.' },
        draw(Object.assign({ flash: 1 }, extra), skip));
    }

    if (lk.wings) {
      for (const fl of [0, 1]) {
        await bake(`Enemies/enemy_${type}_wing${fl ? '_flash' : ''}.png`, { box: [-r * 0.3, -r * 1.8, r * 2.2, r * 2.6], pivot: [0, 0], src: soldierVariant(type, 'wing') ? 'soldier_art.js wing picture' : 'Scenery.wings',
          note: `Right wing at rest, pivot = wing root. Per side s = +-1: root at feet + (s*0.4r, -1.05r - 34), rotate s*(-0.3 + 0.35*sin(10(t + id))), mirror x for s = -1. Drawn behind the body.` },
        (g) => {
          if (soldierVariant(type, 'wing')) return paintSoldierWing(g, type, r, fl);
          const C = (c) => fl ? '#ffffff' : c;
          g.fillStyle = C(lk.wings); g.strokeStyle = PAL.ink; g.lineWidth = 2.5; g.lineJoin = 'round';
          g.beginPath(); g.moveTo(0, 0); g.lineTo(r * 1.6, -r * 0.9); g.lineTo(r * 1.3, -r * 0.2); g.lineTo(r * 1.5, r * 0.3);
          g.lineTo(r * 0.9, r * 0.1); g.lineTo(r * 0.8, r * 0.55); g.lineTo(0, r * 0.3); g.closePath(); g.fill(); g.stroke();
          g.strokeStyle = 'rgba(0,0,0,.3)'; g.lineWidth = 1.5; g.beginPath(); g.moveTo(0, 0); g.lineTo(r * 1.3, -r * 0.2); g.moveTo(0, 0); g.lineTo(r * 0.9, r * 0.1); g.stroke();
        });
      }
    }

    if (D.burrow) {
      for (let f = 0; f < 4; f++) {
        const walkT = f / 4 * (2 * Math.PI / 14);
        await bake(`Enemies/enemy_${type}_burrow${f}.png`, { box, pivot: feet, src: 'Scenery.mound',
          note: `Digging mound, frame ${f}/4 of the sin(walkT*14) wobble (period 0.45 s of walkT). Has its own shadow.` },
        (g) => R.drawEnemy(g, fakeEnemy(type, { under: true, walkT })));
      }
    }

    if (D.revive) {
      await bake(`Enemies/enemy_${type}_bones.png`, { box, pivot: feet, src: 'Scenery.bonePile',
        note: 'Bone pile waiting to stand up (reviveT = 0.5; the demo brightens the green glow as it counts down and shakes x by sin(30t)*0.6, *2 in the last 0.5 s). Has its own shadow.' },
      (g) => R.drawEnemy(g, fakeEnemy(type, { reviveT: 0.5 })));
    }
  }
});
