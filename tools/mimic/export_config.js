/* Mimic Gobble — export the demo's config.js into the shape of GameData (Assets/_Mimic/Scripts/Data).
     node tools/mimic/export_config.js
   Writes tools/mimic/config.json. Functions in CFG are flattened to parameters and checked against
   the originals; every translatable string is taken from strings_en.json (missing key = hard error). */
const fs = require('fs'), path = require('path'), vm = require('vm');
const root = path.join(__dirname, '..', '..');
const demo = path.join(root, 'mimic-gobble-fpv', 'js', 'config.js');
const ctx = {}; vm.createContext(ctx);
vm.runInContext(fs.readFileSync(demo, 'utf8') + '\n;this.CFG = CFG;', ctx);
const CFG = ctx.CFG;
const EN = JSON.parse(fs.readFileSync(path.join(__dirname, 'strings_en.json'), 'utf8'));

const errors = [];
const need = (v, where) => { if (v == null || v === '') errors.push('missing string: ' + where); return v; };
const cap = s => s[0].toUpperCase() + s.slice(1);
const cells = arr => arr.map(([x, y]) => ({ x, y }));
// The demo's tags to ItemTags, the GD's tag sheet (2026-11-06): beast and blade are both Melee.
const TAG = { beast: 'Melee', blade: 'Melee', ranged: 'Ranged', magic: 'Magic', guard: 'Defense', heal: 'Heal', holy: 'Holy', gold: 'Boost', boom: 'Explosion' };
const tags = list => list.length ? list.map(t => TAG[t] || (errors.push('tag ' + t), t)).join(', ') : 'None';

function onHit(o) {
  o = o || {};
  return {
    slowPct: o.slow ? o.slow[0] : 0, slowDur: o.slow ? o.slow[1] : 0, stun: o.stun || 0,
    bleedDps: o.bleed ? o.bleed[0] : 0, bleedDur: o.bleed ? o.bleed[1] : 0, shred: o.shred || 0,
  };
}
// Not the demo's: a shot act aims only this far up from the mouth, 90% of the demo's whole corridor (402 px past the
// gate's live margin; the user's call, 2026-11-10). 0 would be the demo's any foe past the gate.
const SHOT_ACTS = new Set(['Throw', 'Cleave', 'Snipe', 'Pierce', 'Fireball', 'Bomb']);
const SHOT_REACH = 362;
function act(a) {
  if (!a) return { type: 'None', onHit: onHit() };
  const type = cap(a.type);
  return {
    type, cd: a.cd || 0, dmg: a.dmg || 0, range: a.range || (SHOT_ACTS.has(type) ? SHOT_REACH : 0), splash: a.splash || 0, r: a.r || 0,
    armorBreak: !!a.armorBreak, width: a.width || 0, jumps: a.jumps || 0, magic: !!a.magic,
    amount: a.amount || 0, cleanse: !!a.cleanse, onHit: onHit(a.onHit),
  };
}
function evoFx(f) {
  f = f || {};
  return {
    lifesteal: f.lifesteal || 0, biteAll: !!f.biteAll, shots: f.shots || 0, fan: f.fan || 0, knock: f.knock || 0,
    onHit: onHit(f.onHit), execute: f.execute || 0, pierceArmor: !!f.pierceArmor,
    zoneDps: f.zone ? f.zone.dps : 0, zoneDur: f.zone ? f.zone.dur : 0, jumps: f.jumps || 0,
    cleanseAll: !!f.cleanseAll, phoenix: f.phoenix || 0, ward: !!f.ward, reflect: f.reflect || 0,
    shieldCap: f.shieldCap || 0, diag: !!f.diag,
    extraStat: f.extra ? cap(f.extra.stat) : 'Dmg', extraVal: f.extra ? f.extra.val : 0,
    magnet: f.magnet || 0, grantOnHit: onHit(f.grantOnHit), grantPierce: !!f.grantPierce,
  };
}

// ---- items + evolutions ----
const items = Object.entries(CFG.ITEMS).map(([id, d]) => {
  const en = EN.items[id] || {};
  const evo = CFG.EVO[id] || {};
  const pv = d.passive;
  return {
    id, name: need(en.name, 'items.' + id + '.name'), desc: need(en.desc, 'items.' + id + '.desc'),
    tags: tags(d.tags), rarity: d.rarity, chapter: d.ch || 0, shape: cells(d.shape), act: act(d.act),
    passive: pv ? { stat: cap(pv.stat), val: pv.val, toAll: pv.to === 'all', toTag: pv.to === 'all' ? 'None' : TAG[pv.to] }
                : { stat: 'Dmg', val: 0, toAll: false, toTag: 'None' },
    armor: d.armor || 0, bait: !!d.bait, booby: !!d.booby, reveal: !!d.reveal, spit: d.spit, spitR: d.spitR,
    evos: Object.keys(evo).map(Number).sort().map(star => {
      const e = evo[star], een = ((EN.evo[id] || {})[star]) || {};
      return {
        star, name: need(een.name, `evo.${id}.${star}.name`), desc: need(een.desc, `evo.${id}.${star}.desc`),
        fx: evoFx(e.fx), act: e.act ? act(Object.assign({}, d.act, e.act)) : act(null),
      };
    }),
  };
});

// ---- enemies ----
function skill(s, msg) {
  const cd = Array.isArray(s.cd) ? s.cd : [s.cd || 10, s.cd || 10];
  return {
    kind: cap(s.k), cdMin: cd[0], cdMax: cd[1], first: s.first != null ? s.first : 0.6, msg: msg || '',
    tele: s.tele || '', shape: s.shape ? cap(s.shape) : 'Rect', w: s.w || 2, h: s.h || 2,
    warn: s.warn || 0, stun: s.stun || 0, burn: s.burn || 0,
    n: s.n || 0, summonType: s.type || '', at: s.at || [], types: s.types || [], dmg: s.dmg || 0,
  };
}
const enemies = Object.entries(CFG.ENEMIES).map(([id, d]) => {
  const en = EN.enemies[id] || {};
  const msgs = en.msgs || [];
  (d.skills || []).forEach((s, i) => { if (s.msg && !msgs[i]) errors.push(`enemies.${id}.msgs[${i}]`); });
  return {
    id, name: need(en.name, 'enemies.' + id), intro: d.intro ? need(en.intro, 'enemies.' + id + '.intro') : '',
    hp: d.hp, spd: d.spd, armor: d.armor, r: d.r, stopAtMouth: d.stopY === 'mouth', stopY: d.stopY === 'mouth' ? 0 : d.stopY,
    atk: { kind: cap(d.atk.kind), dmg: d.atk.dmg, cd: d.atk.cd, heal: d.atk.heal || 0, range: d.atk.range || 0 },
    drop: d.drop, loot: d.loot, boss: !!d.boss, ranged: !!d.ranged, thief: !!d.thief,
    burrow: d.burrow || 0, sapper: !!d.sapper, sapperBlast: d.sapper ? d.sapper.blast : 0, sapperR: d.sapper ? d.sapper.r : 0,
    revive: d.revive || 0, phaseShow: d.phase ? d.phase[0] : 0, phaseHide: d.phase ? d.phase[1] : 0, fly: !!d.fly,
    auraR: d.aura && d.aura.r ? d.aura.r : 0, auraArmor: (d.aura && d.aura.armor) || 0, auraHaste: (d.aura && d.aura.haste) || 0,
    enrageAt: d.enrage ? d.enrage.at : 0, enrageSpd: d.enrage ? (d.enrage.spd || 1) : 1, enrageAtk: d.enrage ? (d.enrage.atk || 1) : 1,
    enrageArmor: d.enrage && d.enrage.armor != null ? d.enrage.armor : -1,
    skills: (d.skills || []).map((s, i) => skill(s, msgs[i])),
  };
});

// ---- chapters ----
const chapters = CFG.CHAPTERS.map(c => {
  const en = EN.chapters[c.id] || {};
  return {
    id: c.id, name: need(en.name, 'chapters.' + c.id), horde: need(en.horde, 'chapters.' + c.id + '.horde'),
    blurb: need(en.blurb, 'chapters.' + c.id + '.blurb'), theme: c.theme,
    hpMul: c.hpMul, dmgMul: c.dmgMul, reward: c.reward,
    unlockChapter: c.unlock ? c.unlock[0] : '', unlockWave: c.unlock ? c.unlock[1] : 0,
    waves: c.waves.map((w, i) => ({
      name: need((en.waves || [])[i], `chapters.${c.id}.waves[${i}]`), boss: w.boss || '',
      spawns: w.spawns.map(([t, type, n, gap]) => ({ t, type, n, gap })),
    })),
  };
});

const tele = Object.entries(CFG.TELE).map(([id, t]) => ({ id, name: need(EN.tele[id], 'tele.' + id), eff: cap(t.eff) }));
const mutations = Object.entries(CFG.MUTATIONS).map(([id, m]) => ({
  id, name: need((EN.mutations[id] || {}).name, 'mutations.' + id), desc: need((EN.mutations[id] || {}).desc, 'mutations.' + id + '.desc'),
  max: m.max, needHurt: m.needHurt || 0,
}));
const talents = CFG.TALENTS.map(t => ({
  id: t.id, name: need((EN.talents[t.id] || {}).name, 'talents.' + t.id), desc: need((EN.talents[t.id] || {}).desc, 'talents.' + t.id + '.desc'),
  per: t.per, max: t.max, pct: !!t.pct,
  // not in the demo: the card grade on the Talents page, from how few levels the talent has
  grade: t.max <= 2 ? 'Epic' : t.max === 3 ? 'Rare' : 'Common',
}));
// not in the demo (it buys any talent): the fixed order the Talents page draws cards in,
// level 1 of every talent in table order, then level 2, and so on
const talentPath = [];
for (let lv = 1; talents.some(t => t.max >= lv); lv++) for (const t of talents) if (t.max >= lv) talentPath.push(t.id);
const quests = CFG.QUESTS.map(q => ({
  id: q.id, name: need((EN.quests[q.id] || {}).name, 'quests.' + q.id), desc: need((EN.quests[q.id] || {}).desc, 'quests.' + q.id + '.desc'),
  stat: q.stat, goal: q.goal, coins: q.coins,
}));

// ---- rules ----
const L = CFG.LAYOUT, F = CFG.FPV, M = CFG.MIMIC, LO = CFG.LOOT, ME = CFG.META;
const loot = {
  rarityCommon: LO.rarityW(1, 0), rarityRareBase: LO.rarityW(2, 0), rarityRarePerWave: Math.round((LO.rarityW(2, 1) - LO.rarityW(2, 0)) * 1e9) / 1e9,
  rarityEpicPerWave: LO.rarityW(3, 1),
  star2From: 4, star2Per: 0.06, star3From: 7, star3Per: 0.04,
  bossStar: LO.bossStar(0), bossStarLate: LO.bossStar(99), bossStarLateFrom: 9,
  ownedChance: LO.ownedChance, ownedStarCapAt: [2, 4, 9],
  dropMul: LO.dropMul(0), bossDrops: 2, dropOwned: LO.dropOwned, dropOwnedMaxStar: LO.dropOwnedMaxStar,
  tongueTime: LO.tongueTime,
};
const meta = {
  xpBase: ME.XP_BASE, xpStep: ME.XP_STEP, levelCoins: ME.LEVEL_COINS,
  waveCoinsBase: ME.WAVE_COINS(0), waveCoinsPer: ME.WAVE_COINS(1) - ME.WAVE_COINS(0),
  waveXpBase: ME.WAVE_XP(0), waveXpPer: ME.WAVE_XP(1) - ME.WAVE_XP(0),
  bossCoins: ME.BOSS_COINS, bossXp: ME.BOSS_XP, winCoins: ME.WIN_COINS, winXp: ME.WIN_XP, hardMul: ME.HARD_MUL,
  chestAt: ME.CHEST_AT, chestCoins: ME.CHEST_COINS, unlockFoeLevel: ME.UNLOCK.foe, unlockQuestLevel: ME.UNLOCK.quest,
  talentCost: CFG.TALENT_COST,
  // the port's own: coins for every star an item reaches, collected in the Encyclopedia (not in the demo)
  itemStarCoins: 10,
};
// the flattened parameters must reproduce every function they replace
const near = (a, b) => Math.abs(a - b) < 1e-9;
for (let w = 0; w <= 14; w++) {
  for (const r of [0, 1, 2, 3]) {
    const v = r === 1 ? loot.rarityCommon : r === 2 ? loot.rarityRareBase + w * loot.rarityRarePerWave : r === 3 ? w * loot.rarityEpicPerWave : 0;
    if (!near(v, LO.rarityW(r, w))) errors.push(`rarityW(${r},${w})`);
  }
  if (!near(Math.max(0, (w - loot.star2From) * loot.star2Per), LO.star2Chance(w))) errors.push('star2Chance ' + w);
  if (!near(Math.max(0, (w - loot.star3From) * loot.star3Per), LO.star3Chance(w))) errors.push('star3Chance ' + w);
  if ((w >= loot.bossStarLateFrom ? loot.bossStarLate : loot.bossStar) !== LO.bossStar(w)) errors.push('bossStar ' + w);
  if (1 + loot.ownedStarCapAt.filter(t => w >= t).length !== LO.ownedStarCap(w)) errors.push('ownedStarCap ' + w);
  if (LO.dropMul(w) !== loot.dropMul) errors.push('dropMul ' + w);
  if (!near(meta.waveCoinsBase + meta.waveCoinsPer * w, ME.WAVE_COINS(w))) errors.push('WAVE_COINS ' + w);
  if (!near(meta.waveXpBase + meta.waveXpPer * w, ME.WAVE_XP(w))) errors.push('WAVE_XP ' + w);
}

// Not in the demo: the belly is 6 x 4 (the user's call, 2026-11-03; the demo's is 6 x 5). Its bottom row is gone, and
// with it the grow order's cells on that row.
const ROWS = 4;
for (const [x, y] of [...M.startCells, ...M.starter.map(s => [s.x, s.y])]) if (y >= ROWS) errors.push(`start cell ${x},${y} below the belly`);

const rules = {
  layout: {
    w: CFG.W, h: CFG.H, hudH: L.hudH, fieldTop: L.fieldTop, gateY: L.gateY, mouthY: L.mouthY, lidTop: L.lidTop,
    mouthGapY: L.mouthGapY, bellyTop: L.bellyTop, cols: L.cols, rows: ROWS, cellSize: L.cell,
    // Not in the demo: the belly and its tray (a grid of the same cells) are drawn on the screen's bottom, their cells
    // up to this (BellyFrame).
    cellMax: 100, spitLineY: L.spitLineY, dragLift: L.dragLift, enemyDraw: L.enemyDraw,
  },
  fpv: {
    h0: F.H0, f: F.F, d0: F.D0, hgt: F.h, kx: F.kx, near: F.near, dMin: F.dMin, k0: F.k0, k1: F.k1, kExp: F.kExp,
    wallH: F.wallH, torchH: F.torchH, gateW: F.gateW, gateH: F.gateH, viewBot: F.viewBot, jawSnap: F.jawSnap, camFollow: F.camFollow,
  },
  mimic: {
    hp: M.hp, startCells: cells(M.startCells), growOrder: cells(M.growOrder.filter(([, y]) => y < ROWS)), growPerWave: M.growPerWave,
    trayCap: M.trayCap, trayMax: M.trayMax, trayRows: 2, starterTray: M.starterTray, starter: M.starter,
  },
  star: { max: CFG.STAR.max, evolveAt: CFG.STAR.evolveAt, power: CFG.STAR.power, buff: CFG.STAR.buff },
  scale: { hpPerWave: CFG.SCALE.hpPerWave, dmgPerWave: CFG.SCALE.dmgPerWave },
  hex: { warn: CFG.HEX.warn, stun: CFG.HEX.stun, sickSlow: CFG.SICK_SLOW },
  thief: { fleeSpd: CFG.THIEF.fleeSpd, exitY: CFG.THIEF.exitY, smallCells: 2 },
  // Not the demo's 1100: slower so the spat item can be followed by eye (2026-11-09).
  spit: { speed: 720, starMul: CFG.SPIT.starMul },
  loot,
  hard: { hp: CFG.HARD.HP, atk: CFG.HARD.ATK, boss: CFG.HARD.BOSS },
  mutVal: CFG.MUT_VAL,
  reward: { cards: CFG.REWARD.cards, itemCards: CFG.REWARD.itemCards },
  meta,
  // literals from combat.js / game.js / bag.js, kept with the demo's values
  combat: {
    spawnSpread: 110, targetMargin: 30, rangedTargetMargin: 140, stopJitter: 18, spdJitter: 0.08,
    mouthStopRatio: 0.4, separation: 1.05, clampX: 60, liveMargin: 6, auraMinY: 20, skillMinY: 150,
    reviveLie: 1.4, reviveLieBoss: 2, bossStunMul: 0.3, mouthMargin: 20,
    // Not the demo's: the item shot speeds are about x0.65 (820/1000/900/560/620) so a shot can be followed by eye
    // (2026-11-09).
    throwSpeed: 540, throwStep: 8, arrowSpeed: 680, arrowStep: 10, pierceSpeed: 600, pierceLife: 1.2,
    pierceOffscreen: 40, fanSpread: 0.28, lobSpeed: 400, fireballSpeed: 420, fireballStarGrow: 0.12, projHitSlack: 4,
    enemyShotSpeed: 520, enemyShotSpread: 40, enemyShotMargin: 20, volleySpeed: 480, volleySpeedStep: 25,
    volleyStep: 10, volleyMargin: 30, zoneRadiusFireball: 0.85, zoneRadiusLob: 0.8, aoeBodyK: 0.5, zoneBodyK: 0.4,
    knockMinY: 20, phoenixBlastDmg: 60, phoenixBlastReach: 160, summonSpread: 50, summonClamp: 80, summonBack: 30,
    castJitter: 0.5, dropJitter: 24, carryDropJitter: 20, floorMouthGap: 20, tongueDelay: 0.25, lootFlyTime: 0.35,
    clearDelay: 1.1, waveHealFrac: 0.1, chewDelay: 0.6, chargeCapAtWaveStart: 0.6, startChargeMax: 0.3,
    // not the demo's: the walk to the next tunnel before every wave after the first
    walkTime: 1.8,
  },
};

// ---- visual tables (view side only; not part of GameData) ----
const visual = {
  items: Object.entries(CFG.ITEMS).map(([id, d]) => ({ id, color: d.color, emoji: d.emoji })),
  enemies: Object.entries(CFG.ENEMIES).map(([id, d]) => ({ id, body: d.body, trim: d.trim, glow: d.aura && d.aura.glow || '', cape: d.cape || '', look: d.look || null })),
  tele: Object.entries(CFG.TELE).map(([id, t]) => ({ id, col: t.col, icon: t.icon })),
  chapters: CFG.CHAPTERS.map(c => ({ id: c.id, icon: c.icon, theme: c.theme })),
  mutations: Object.entries(CFG.MUTATIONS).map(([id, m]) => ({ id, emoji: m.emoji })),
  talents: CFG.TALENTS.map(t => ({ id: t.id, icon: t.icon })),
  quests: CFG.QUESTS.map(q => ({ id: q.id, icon: q.icon })),
};

if (errors.length) { console.error('export failed:\n  ' + errors.join('\n  ')); process.exit(1); }
const out = { rules, items, enemies, chapters, tele, mutations, talents, talentPath, quests, visual };
fs.writeFileSync(path.join(__dirname, 'config.json'), JSON.stringify(out, null, 1));
console.log(`config.json: ${items.length} items, ${enemies.length} enemies, ${chapters.length} chapters, ` +
  `${tele.length} tele, ${mutations.length} mutations, ${talents.length} talents, ${quests.length} quests`);
