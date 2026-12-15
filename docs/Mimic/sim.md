# The game logic (ported sim)

The whole game logic, ported from the demo's `config/util/bag/combat/game/meta.js` as plain C# classes.
Since the 2026-10-29 restructure it lives in Assembly-CSharp with no namespace (`Core/`, `Battle/`, `Belly/`,
`Draft/`, `Meta/`, `Save/`, `FX/`, `Data/`, `Utils/`) and is being turned into MonoBehaviours.

## Where the demo's code went

| Demo | C# | Notes |
|---|---|---|
| `config.js` | `Sim/Data/*Def`, `Sim/Rules/*` → `Data/*.asset` | `node tools/mimic/export_config.js` → `config.json` → Import Config, once (the menu was removed on 2026-12-08: the assets are the source of truth) |
| inline literals in combat/game/bag.js | `Rules.Combat` (`CombatTuning`) | named, tunable, demo values |
| `bag.js` | `Belly/Bag`, `Belly/ItemInstance`, `Utils/ShapeMath` | neighbour order kept (first-seen), grants replace like the demo |
| `game.js` | `Core/RunManager` (MonoBehaviour on the Game object) | phases, setup / resume / save, waves, rewards, tray, merge, game over |
| `combat.js` | `Battle/BattleManager` + six systems (MonoBehaviours on the Battle object under Game) | `EnemyManager`, `DamageSystem`, `ItemFiring`, `ProjectileManager`, `HexManager`, `LootManager` |
| `meta.js` + bests of `game.js` | `Meta/*Manager` on the UI root (see [ui.md](ui.md)) | save document `SaveFile` (JSON in PlayerPrefs via `Save/SaveStore`, held by `SaveManager`) |
| `G.fx / texts / toasts / say / banner`, `SFX.play` | `Feedback/Feedback` (`FxEvent` ring) | kinds + numbers only; the view owns every string, colour and sprite |

Update order inside a fight step is the demo's: spawns → recompute buffs → foes → items → shots →
hexes → floor loot → burp → fire pools → drop the dead → wave-clear check.

## Where it leaves the demo: talents are drawn, not bought

The demo buys any talent at any time. Since 2026-10-29 the menu draws them like the old ColorTD menu
(the user's call; UI in [ui.md](ui.md)): `GameData.TalentPath` (`Talents.asset ▸ _drawPath`) lists one
talent id per step, each talent exactly `Max` times. `TalentManager.NextDraw` walks it and returns
the first step the saved levels have not reached, so **the save is still the per-talent levels** (no
new field, and any old save resumes at its first gap). `TryDraw` pays, applies and saves that step.

Since 2026-11-04 the table and path follow the design sheets `Stats - Talents` and `Stats - Talent_DrawPath`
(no longer the demo's): 13 talents (bonus = `Per` x level, most to level 10) on a 111-step path. A step's
price grows with its place on the path, not with the level it gives: `MetaRules.TalentCost(step)` =
`TalentCostBase` (10) + `TalentCostStep` (10) x step, so step 1 costs 10, step 111 costs 1,110, the whole
path 62,160.

The sheet struck `reroll` (Extra Reroll) off on 2026-11-11: it is out of the table and the path, so a run
starts with 0 free rerolls (REROLL is paid with a rewarded video since 2026-12-03, `RunManager.AdReroll`, see
ui.md "Reward"). The code behind it (`TalentEffects.Reroll`,
`RunManager.Reroll`) is left in place. `gift` (Start Items, Epic, 1 free item per level, max 3) left with it
that day and came back on 2026-11-13, on its three old path steps (18, 57, 94 counting from 1).

Five talents are not the demo's; each hooks into `DamageSystem` and only rolls the RNG when its level is
above 0, so a run without them plays exactly as before:

| Talent | Effect | Hook |
|---|---|---|
| `defense` Defense | foe hits x (1 - Defense), after armor, min 1 | `HurtMimic` |
| `dodge` Dodge Chance | a foe hit misses completely ("dodge!" float) | `HurtMimic`, before shield |
| `critrate` Critical Chance | an item hit crits: x `RunManager.CritMul` (`CombatTuning.CritBase` 2 + CritDmg) | `Hit`, when `HitOpts.Item` |
| `critdmg` Critical Damage | adds to the crit multiplier | 〃 |
| `lifesteal` Lifesteal | heals that share of item damage dealt, in whole points | `Hit` → `Leech` |

`HitOpts.Item` marks an item's hit: every shot `ItemFiring` makes (bite, throw, arrow, pierce, chain, bell toll) and
every `Aoe` (fireball, bomb, spat item, stolen bomb). Fire pools, bleed, Fire Breath, thorns, reflect and the
Phoenix blast are not item hits. A crit floats `FloatKind.Crit` (big, gold) in place of the damage number.

**Crit for every weapon** (2026-12-07, the GD's sheet, rows 89-90): an item hit has no crit chance of its own (0 %), and
a crit deals x2 (`CritBase` 2, was 1.5). `RunManager.CritChance` = the critrate talent + the Equipment's crit chance +
Lucky Hits (`critrate` mutation, `MutVal.CritRate` 5 % a pick, Max 4); `RunManager.CritMul` = `CritBase` + the critdmg
talent + the Equipment's crit damage + Brutal Crits (`critdmg` mutation, `MutVal.CritDmg` +50 % a pick, Max 3, so x2.5,
x3, x3.5). Both mutations are offered from chapter 1; Brutal Crits only once the run has some crit chance (it would do
nothing). The roll still happens only with a chance above 0, so a run without any draws the same numbers as before.

- Reorder the path in the Inspector; `OnValidate` warns when a talent's count is not its `Max`
  (**Talents ▸ Reset Draw Path** rebuilds it level by level, which loses the sheet's order).
- `TalentDef.Grade` (Common / Rare / Epic) only colours the card; it is the sheet's Rarity.

## Where it leaves the demo: the Holy Bell tolls, it does not heal

Since 2026-11-05 (the user's call: a bell that heals did not read as a bell) the Holy Bell (`bell`) uses an act type
the demo does not have, `ActType.Ring` (`ItemFiring.Ring`): each charge it hits every foe within `Range` of the
mouth, fliers too (8 dmg x star power, `ArmorBreak`, 0.5 s stun; a boss takes `BossStunMul` of it) and cleanses
the items next to it as a heal does (`ItemFiring.Cleanse`, shared with `Heal`). It holds its charge while no foe
is in reach and nothing needs curing. Feedback: a gold `Blast` ring at the mouth, `Sfx.Bell`. Its star 4 / 5 keep
the demo's CleanseAll / Ward and stun 0.7 / 1 s. It no longer heals, so its tags are Holy only. Its hits are item
hits (crit, lifesteal).

The same day `coin`, `gem` and `whet` kept their numbers but became the War Crown, the Golden Pocket Watch and the Anvil (names, text,
pictures; see [art-and-audio.md](art-and-audio.md)), and every item description was rewritten: what it does in
plain words, and no number that grows with stars (the info card shows those).

## Where it leaves the demo: starters can be offered again

The demo leaves rarity-0 items (the starter Fang) out of the "owned" copies, the draft's owned item card
(`RunManager.RollReward`) and the owned floor drop (`LootManager.Roll`, off while `DropOwned` is 0). Since
2026-10-30 they count like any owned item (the user's call): with only the two ★1 Fangs a run starts with,
their ★4/★5 evolutions could never be reached. They still never enter the random item pool.

## Where it leaves the demo: floor loot never expires, waits between waves, drops per wave

Since 2026-11-02 (the user's call):

- **Floor loot never expires in a fight.** The demo lost a dropped item after `floorLife` (9 s) on the floor,
  blinking for the last 3 s. Here it stays (no `FloorLife` in `LootRules`, no blink in `LootView`) until the
  wave ends: the tongue takes nothing in a fight (a mechanic on test from 2026-11-06, `LootWaitsForWaveEnd`; the only
  rule since 2026-12-14, the user's call). Until then the tongue pulled a drop into the tray whenever
  `RunManager.TrayFits` found it a spot, and `LootManager.TrayBlocked` drove a "Tray full!" warning. The prep save keeps each tray item's cell (`RunSave.Tray`, in
  `Gx` / `Gy`) and the open columns (`TrayCap`); a save from before the grid (slots, one per column now) resumes with
  its items on the first spots that fit, the rest on the floor.
- **Loot left on the floor at the end of a wave is not lost at once.** The demo swept it into the tray and lost
  what did not fit. `LootManager.SweepFloor` puts none of it into the tray: it lines it all up in one row in
  front of the mouth (`MouthY - FloorMouthGap`, at most 80 px apart over 560 px) with `Age` 0. The floor is
  not ticked between waves, so nothing moves by itself: in the prep phase the leftovers wait on
  the shelf for the finger (`ShelfView`, see [belly-and-input.md](belly-and-input.md)). A dragged one is
  `FloorState.Held` (it keeps its place; `Hold` / `PutBack` / `Take`). **Pressing FIGHT gives up what is left**
  (`RunManager.StartWave` clears the floor; the user's call, 2026-11-02), so it is now or never. Space does the
  same, but not while an item is held, like the button (hidden then). A reward item with no room in the tray or the belly
  joins the leftovers (`LootManager.Leave`) instead of vanishing, and the prep save keeps them (`RunSave.Floor`,
  lined up again on resume).
- **Drops per wave, not per kill** (since 2026-11-06, the user's call; it replaced `DropMul` 0.5, which halved
  the demo's per-kill chance). `Rules.asset ▸ Loot ▸ WaveDrops` holds bands: from wave `From` (counted from 1)
  until the next band, a wave's foes drop `Min..Max` items between them, bosses included. Now (the user's sheet,
  2026-11-09) waves 1-2: 1-2, 3-4: 2-3, 5: 2-4, 6-7: 3-5, 8: 4-5, 9-10: 5-7 (the per-kill chance used to give 2 to 9
  by wave, few early and many late). `LootManager.BeginWave`
  (from `RunManager.StartWave`, once the spawn queue is built) rolls the count and takes `BossDrops` 1 (demo 2,
  hard-coded in combat.js) out of it for each boss in the queue; a boss still drops those on its own kill.
  `BudgetShare` hands the rest out as normal foes die: the drops left over the normal foes still to die (in the
  queue, and alive on the field with this one), each by its `Drop` (Enemies.asset, now a weight), and never fewer
  than the rest could still make up one each, so the last of them spends the budget. Summoned foes join as they
  come. What foes that blew up at the mouth or fled leave unspent drops at the wave's end from the last normal foe
  killed (`SweepFloor`, before the sweep), so a cleared wave always has its `Min`. Nothing adds to the band:
  Magnet (mutation, talent, gear, items) is a chance per drop of one star more, up to `Loot.MagnetMaxStar` 3
  (`LootManager.Roll`; since 2026-11-09, the user's call: as the demo's per-kill chance on top of the budget it gave
  10+ items a wave late with the mutation at 2, wave 8 has 28 foes). Only stolen items a killed thief drops come on top.
  `config.json` has no bands: a re-import empties them (only bosses drop, and the Designer's Check flags it).
- **The run's last wave drops no item; the win's Equipment comes out instead** (2026-12-09, the user's call: the run
  ends with that wave, so a drop could only be lost). `LootManager.BeginWave` sees `RunManager.LastWave` and spends no
  budget at all (no band, no `BossDrops`, no guided-run loot), and `RollDrops` only notes where each foe fell. What a
  killed thief or robbing boss carried does not fall either (`LootManager.DropCarried`, same day: the user still saw
  a robbed item drop): it flies straight back in through the mouth (`ItemInstance.StartFly` from `(W/2, MouthGapY)`,
  a gulp) onto a free belly spot (`AutoPlace`, it fights again) or else into the tray; only with no room anywhere does
  it fall. `FloorLootTests.AStolenItemComesBackOnTheLastWaveWithoutDropping`. When the last wave's field is empty (`BattleManager.Tick`, the same
  test as the clear delay), `RunManager.DropWinGear` rolls the win's Equipment items once
  (`EquipmentManager.RollWin`: the win's 1-2, FIRST, PERFECT, as ui.md "Where items come from"; perfect is read
  then) and `LootManager.DropGear` lays them out where the last foe fell, in one row (80 px apart, inside the 560 px
  the leftovers use, at most `MouthY - FloorMouthGap`), on `BattleManager.GearList` (`FloorLoot.Gear`, from the
  loot pool; never picked up, never in the floor list, cleared with the floor). That wave's clear delay is
  `Combat.WinClearDelay` 2.4 s (others `ClearDelay` 1.1 s), so the end panel comes after them. `GameOver(true)`
  then gives exactly those (`EquipmentManager.GiveWin`; it rolls them itself when nothing did, a test or a cheat
  ending the wave). A Mimic that falls in that delay loses them with the run. `FloorLootTests.TheLastWaveDropsTheWinsEquipmentInsteadOfItems`.
- **Later foes grow faster** (since 2026-11-06, the user's call). `Rules.asset ▸ Scale`: on top of the demo's
  `HpPerWave` 0.19 / `DmgPerWave` 0.07, from the wave after `LateFrom` 2 (so from wave 4) a foe gets
  `HpLatePerWave` 0.1 / `DmgLatePerWave` 0.05 more per wave (`ScaleRules.Hp / Dmg`, read by `EnemyManager.ScaleOf`
  and the sapper chain blast): wave 9 HP x3.12 instead of x2.52 (+24%), damage x1.86 instead of x1.56 (+19%).
  Bosses do not scale, as in the demo. A re-import sets the three to 0.

## A run meets every kind of item, as in the demo

From 2026-11-11 to 2026-11-16 a run met at most 10 kinds of item (`Loot.RunKinds`, `RunCore`, `RunManager.RollKinds`);
the user took the limit out on 2026-11-16. A foe drops from its whole loot table and a new-item card draws from every
item the chapter unlocks (less a booster with nothing to boost, below). A save from those days still carries a
`Kinds` list; the loader ignores it.

The chapter an item unlocks in is `ItemDef.Chapter`, held against `RunManager.ItemChapter`: the run's chapter, but
**chapter 1's Nightmare takes chapter 5's** (its first loop, so every item: the Pickaxe, the Dynamite, the Cursed Skull,
the Holy Candle and the Dragon Scale too; the user's call, 2026-11-25: chapter 1's Nightmare has chapter 5 Nightmare's
items). Chapters 2-4 Nightmare and the mutations still go by their own chapter.
`RewardPoolTests.ChapterOneNightmareOffersChapterFivesItems`.

## Where it leaves the demo: a chapter's own start kit

**A chapter's own start kit** (`ChapterDef.OwnKit`, `Starter`, `StarterTray`; the user's call, 2026-11-13): chapter 1
(`Chapter_crypt.asset`) starts on Normal with an empty belly and the bow, the dagger and the coin in the tray (the
first-run guide's kit, docs/Tutorial.png); every other chapter, every loop (`MimicDatabase.AddLoops` turns it off)
and **every Nightmare, chapter 1's too** (the user's call, 2026-11-23: set out in the belly, as many items as the
others) starts with `Rules.asset ▸ Mimic`'s. `RunManager.Setup` reads `ChapterDef.KitBelly / KitTray(rules, hard)`.
Chapter 1 has no chapter gift, so its Nightmare starts with the kit alone. `SaveResumeTests` (`ChapterOneNightmareIsTenWavesAndResumesPastFive`, `ChapterOneNormalKeepsItsOwnKit`).

## Where it leaves the demo: chapter 1's mutations, and no booster with nothing to boost

Since 2026-11-12 (the user's calls, from the GD's skill sheet):

- **Mutations by chapter**: `MutationDef.Chapter` (Mutations.asset; the Designer's *First chapter*) is the first
  chapter whose reward cards offer it, as an item's `Chapter` is. Chapter 1 keeps to the plain ones; Acid Spit,
  Third Eye, Leftovers and Good Taste wait for chapter 2. Nightmare goes by the chapter too. `config.json` has no
  such field: a re-import puts every mutation back in chapter 1.
- **No booster with nothing to boost** (`RunManager.BoostsNothing`): an item whose passive buffs one type only
  (`Passive.ToTag`, not `ToAll`: the Spellbook Magic, the Bullseye Ranged, the Anvil Melee) is left out of new-item
  cards, foe drops and the Gift talent while the belly and the tray hold no active item it buffs (`Bag.PassesTo`).
  Owned copies never ask. With today's kit only the Spellbook waits (the fangs and the bow start the run), or the
  Bullseye / the Anvil once the last Ranged / Melee item is spat away or stolen. A foe whose whole table is such
  boosters drops one of the chapter's other items instead (`RunManager.Droppable`; none does today).
- **No Long Fangs without a Fang**: `shark` buffs the Fang alone, which a chapter 1 Normal run starts without (its own kit),
  so the draft leaves it out while the belly and the tray hold none.
- Tests: `RewardPoolTests`.

## Where it leaves the demo: a walk to the next tunnel before every wave after the first

Since 2026-11-03 (the user's call): the Mimic moves on after each wave. Pressing FIGHT on wave 2 or later
starts the fight (`Phase` Fight, the wave sound (no wave toast since 2026-11-16, the user's call), the floor cleared, charge capped) with
`RunManager.WalkT` = `Rules.asset ▸ Combat ▸ WalkTime` (1.8 s; `walkTime` in `export_config.js`, so a re-import
keeps it). While it runs down, `RunManager.Tick` does not tick `BattleManager`: no foe spawns, no item charges, the
wave clock `WaveT` waits, and belly pops settle as in prep. The ×2 speed and the pause apply to it like to the fight.
The field view draws the walk from it ([field-view.md](field-view.md) "Walk to the next tunnel"). Nothing about it
is saved: the run is saved in prep only.

## Where it leaves the demo: a 6 x 4 belly

Since 2026-11-03 (the user's call) the belly is 6 x 4, not the demo's 6 x 5: `Rules.asset ▸ Layout ▸ Rows` 4, and
`Mimic ▸ GrowOrder` without the fifth row's six cells (12 cells to grow, not 18). `GrowPerWave` is 1 since 2026-12-03 (the user's
call: 2 opened it too fast), so the waves alone open 10 of the 12 cells in a 10-wave chapter; Big Belly, the
Belly Slot talent and the free slots for an ad ("Free belly slots for an ad", below) open the rest. The start cells and the starter items were all above it. A column hex (`CastShape.Col`) is 4
cells tall. `export_config.js` writes it (`ROWS`), so a re-import keeps it. A prep save from the 6 x 5 belly resumes
on the smaller one: `Bag.LoadOpen` drops the fifth row and takes the grow index back to the first cell of `GrowOrder`
still closed, and `RunManager.ResumeRun` puts an item that no longer fits in the tray (or on the floor)
(`SaveResumeTests.SixByFiveSaveResumesOnTheSmallerBelly`).

The room the row left holds the Mimic's stats bar ([belly-and-input.md](belly-and-input.md) "The stats bar"). Its
attack is `ItemFiring.BellyDamage`: the sum of `ItemDamage` (what each item's info card shows by its sword) over the belly's
firing items, petrified ones left out, as `Bag.Armor` leaves them out. Its HP is `ItemFiring.BellyHeal`: the `Amount` of
every unstunned `Heal` item in the belly (items only, since 2026-11-10; max HP from talents, Equipment and mutations is
on the HP bar, not here). While an item is dragged,
`RunManager.BellyStatsIf` reads attack, DEF and heal as the drop would leave them (a `BellyDrop`: a place, a merge, or a swap
with another item, which may move too). It makes the drop on the bag, recomputes,
reads, then undoes it, so a view can call it and the bag comes back unchanged (`BellyGesturesTests`, "the stats bar while
an item is dragged").

## Where it leaves the demo: slower, bigger item shots

Since 2026-11-09 (the user's call: an axe flew too small and too fast to follow): the item shots fly at about
x0.65 the demo's speed. `Rules.asset ▸ Combat`: `ThrowSpeed` 540 (demo 820), `ArrowSpeed` 680 (1000),
`PierceSpeed` 600 (900), `LobSpeed` 400 (560), `FireballSpeed` 420 (620); `Spit ▸ Speed` 720 (1100). Foe shots
keep the demo's. `export_config.js` writes them, so a re-import keeps them. Shots home on their target, so only
when the damage lands moves (a shot across the field takes about 0.3 s longer). The `ShotView` prefab draws the
item icons bigger in flight: throw 48 (demo 32), pierce 56 (42), bomb 52 (40), spit 56 (48); the throw and spit trails
grow with the icon, and `_pierceTrailTime` 0.135 (0.09) keeps the pierce streak as long as before.

## Where it leaves the demo: shot items have a reach

Since 2026-11-10 (the user's call: the shooting items reach 10% less far) the shot acts (Throw, Cleave, Snipe, Pierce,
Fireball, Bomb) read `Act.Range` as how far up from the mouth they aim (`ItemFiring.ShotMinY`, with the Equipment's
range bonus). In the demo they aim at any foe past the gate (`FillLive`: `GateY` + `LiveMargin`, 402 px from the
mouth), which is still what Range 0 means. Every shot item has 362 (90%), its ★4/★5 acts too where they replace the act
(sword, bomb): dagger, sword, axe, bow, trident, flame, bomb, pick, tnt, skull. A shot item holds its charge while no foe
is in reach; a fireball or bomb aims at the thickest crowd within reach, the crowd round it counted in full. The
farthest a foe stops is the cleric's 205 − `StopJitter` 18 = 187, inside the 158 a shot reaches. A thief fleeing
past it gets away (before: past 118). Bite, Chain and Ring keep their Range. `export_config.js` writes 362 for every
shot act (`SHOT_REACH`), so a re-import keeps it.

## Where it leaves the demo: chapter 1 at half HP, one item card again

Since 2026-11-09 (the user's call: a first run died at wave 4; the target is the demo's SPEC.md row, greedy bot
~70% on chapter 1 with no talents). The same day's smaller early drop bands (waves 1-4: 1-3 items, not 3-4), the
mutation-only rewards and the slower item shots had taken that bot from about 31% to 0%: it died at wave 4 in
three runs out of four. Now:

- `Rules.asset ▸ Reward ▸ ItemCards` 1 (it was 0 that morning): one item card and two mutation cards.
- `Chapter_crypt.asset ▸ HpMul` 0.5 (demo 1): chapter 1's normal foes, summons included, have half the HP.
  `DmgMul` stays 1.
- `Enemies.asset`: Paladin of Light 750 HP (demo 1500), Legendary Hero 1800 (demo 3600). Bosses ignore `HpMul`, and
  both appear in chapter 1 only.

Measured with `GreedyBot` as Auto Play drives it (it also takes the shelf in prep, unlike `BotRunTests`), talents 0,
normal mode, and fresh seeds for the check:

| Chapter 1 | Win | Waves cleared (avg) |
|---|---|---|
| before (mutation-only, HP x1) | 0% | 3.1 |
| one item card only | 11% | 4.8 |
| foes only (HP x0.5, damage x0.7, bosses x0.45) | 40% | 8.7 |
| item card + HP x0.7 + bosses x0.6 | 46% | 7.9 |
| **now** (item card + HP x0.5 + bosses x0.5), 120 runs | **73%** | **9.3** |

More Mimic HP (360) did nothing (still dead at wave 4): the runs are lost on damage, not on HP. Wins end at about 90%
HP; most losses are the bosses (waves 5 and 10). Chapter 2 with no talents was 0% before (demo 32%); it was
retuned on 2026-11-10 (below), chapter 4 on 2026-11-16 (to ~25%). Chapter 1 Nightmare gets easier too (same multipliers).

### Chapter 1's warriors at x2.5 HP, its foes at x0.6 damage

Same day, later (the user's call: at half HP a wave 1 warrior, 28 HP, died 1.7 s after the gate, before the player saw
it). Now:

- `SpawnDef.HpMul` (new, not in the demo; 1 everywhere else, and summons always 1): a wave's spawn line can scale its
  foes' HP on top of the wave, chapter and Nightmare. `Chapter_crypt.asset`: every warrior line 2.5, so a wave 1
  warrior has 70 HP (28 before, the demo's 56 at chapter x1).
- `Chapter_crypt.asset ▸ DmgMul` 0.6 (it was 1): every normal foe of chapter 1 hits for 60%. Bosses ignore it.
- `Enemies.asset` is untouched: warriors are also the wave 1-2 foes of the Mine and the Lair, and the Mine's first wave
  with a 140 HP warrior killed the no-talent bot at wave 1-2 (0.4 waves cleared, 3.0 before).

What the same bot measured (120 runs, same seeds for both rows; "life" is gate to death, "mouth" the share that walked
all the way to the mouth):

| Chapter 1 | Win | Waves (avg) | Wave 1 warrior | Wave 1 archer | Wave 3 warrior |
|---|---|---|---|---|---|
| before (HP x0.5, damage x1) | 72% | 9.0 | 28 HP, 1.7 s, 0% | 0.9 s | 1.9 s |
| **now** (warriors x2.5, damage x0.6) | **73%** | **9.0** | **70 HP, 5.3 s, 0%** | **1.5 s** | **4.5 s** |

Why it is the warriors only, and why the damage cut is chapter-wide: 40-run probes put every melee foe (warrior,
thief, knight, ogre) at x2.5 HP plus damage x0.6 at 43% (knights lived 13 s, thieves stole 3.6 items a run), and
warriors at x3 HP with **no** damage of their own at 50%. A sturdier warrior costs the run by holding the items' fire
while the archers, mages and thieves behind it get time, not by its own hits, so cutting the warriors' damage alone
gives nothing back; cutting every foe's damage does. Thieves stole 1.4 items a run (0.8 before). A wave 1 warrior still
dies before the mouth: that needs about x6 HP.

## Where it leaves the demo: chapters 2 and 3 at ~40%

Since 2026-11-10 (the user's call: chapter 2 was too hard, a run died at wave 3; targets: chapter 2 wins 50%,
chapter 3 40%; later the same day chapter 2 at 40% too). The same no-talent bot (`GreedyBot` with the shelf, normal mode) won 0% of both: chapter 2 died
at waves 3-4, chapter 3 at wave 1. Now:

- `Chapter_mine.asset`: `HpMul` 0.55 (was 1; 0.5 gave ~50%), `DmgMul` 0.75 (was 1), and its two warrior lines (waves 1-2)
  `SpawnDef.HpMul` 2, so a wave 1 warrior keeps the demo's 56 HP instead of dying before it is seen (the
  chapter 1 problem). Sturdier warriors cost the bot about 10 points of wins, paid back by the chapter's HP.
- `Chapter_tomb.asset`: `HpMul` 0.78 (was 2.05), `DmgMul` 0.8 (was 1.35).
- `Enemies.asset` (bosses ignore the chapter's multipliers, and each of these appears in its chapter only):
  Crystal Golem 1020 HP (1700), Drill King 2100 (3500), Ancient Lich 1200 (2400), Death Knight 2200 (4400).
  The Lich's own bolt 10 damage (16): it stands back out of the fangs' reach, so at 16 the bot died about 50 s
  into wave 5 with the Lich still at 20-40% HP, whatever its HP was (x0.4 and x0.5 boss HP both ~35%).

| Bot, talents 0 | before | **now** | runs | where losses are |
|---|---|---|---|---|
| Chapter 2 (Mine) | 0%, dead at wave 3-4 | **~42%** (35 / 47 / 41 / 43 / 46% on five seed sets) | 400 | waves 5 (Golem) and 9-10, lost on wave ~7 on average |
| Chapter 3 (Tomb) | 0%, dead at wave 1 | **~39%** (46 / 46 / 25 / 40% on four seed sets) | 320 | waves 4-5 (Lich), lost on wave ~5 on average |

One 80-run set swings ±10 points, so a single set says little; the rows above average several.

### Chapter 3's Lich: its curse stuns for 4 s

Since 2026-12-03 (the user's call: the wave 5 boss was too hard; target, about 85% of the runs that reach wave 5 get
past it). `Enemies.asset ▸ lich ▸ Skills[1]` (the cross-shaped `curse` hex) `Stun` 4 (was 5, the demo's). The Lich,
its bolt (10), its HP (1200) and its skeletons are unchanged. It hits the Lich wherever it plays: Nightmare and the
loop chapters (Necropolis II on) too. The Encyclopedia reads the number (`FoeNotes`).

Probes, one lever at a time (same bot, talents 0, normal mode, `GrowPerWave` 1). Seeds 1-8 = eight 80-run sets,
446 runs reach wave 5; seeds 1-4 = four sets, 218 reach it.

| Lich | Past wave 5, seeds 1-8 | Seeds 1-4 | Chapter win, seeds 1-4 |
|---|---|---|---|
| before (curse stun 5, every 8 s) | 72% | 75% | 39% |
| curse every 10 s | 80% | 85% | 45% |
| curse stun 4.5 | 81% | 85% | 49% |
| **curse stun 4** | **88%** | **89%** | **47%** (49% on seeds 5-8) |
| curse stun 3 | - | 93% | 49% |
| bolt 7 (was 10) | - | 84% | 43% |
| 2 skeletons a cast (was 3) | - | 89% | 47% |

The curse is the lever: it stops the items the run's damage comes from, and the bot lost wave 5 about 45 s in, with the
Lich still at about half its HP. The chapter's win rate goes from ~39% to ~48%. Wave 4 (skeletons, ghosts, knights and
a necromancer) is now where most runs end (91 of 170 losses on seeds 1-4), not the boss. Seeds 1-4 and 5-8 differ by up
to 10 points here, so read the eight-set column.

### Chapter 4 at ~25%

Since 2026-11-16 (the user's calls: chapter 4 was close to impossible; then a win rate of about 25%). It still had the
demo's numbers, and the same no-talent bot won 0% (dead at waves 1-2, 0.9 waves cleared), and 0% with 5 talent steps
too (dead at wave 2). Now:

- `Chapter_lair.asset`: `HpMul` 0.6 (was 1.25), `DmgMul` 0.8 (was 1.05), and its two warrior lines (waves 1-2)
  `SpawnDef.HpMul` 2, so a wave 1 warrior has 67 HP (the demo's 70) instead of 34.
- `Enemies.asset` (both bosses appear in the lair only): Dragon Huntress 1000 HP (2000), her arrow 7 damage (10) and
  her volley 4 per arrow (5). The Dragonslayer keeps the demo's 4800 HP: the chapter's last 15 points come off at
  the final boss, not at waves 2-3.

| Chapter 4 (Lair) | before | **now** | runs |
|---|---|---|---|
| talents 0 | 0%, dead at waves 1-2 | **23%** (20 / 32 / 19 / 20% on four seed sets), lost on wave ~6.6 on average | 320 |
| talent steps 5 | 0%, dead at wave 2 | **39%** | 160 |
| chapter 8 (`lair_2`, loop 1, x1.1), talents 0 | - | 16% | 160 |

Where the no-talent losses are now (247): wave 10 (Dragonslayer) 73, wave 5 (Huntress) 69, wave 3 (35), wave 7 (20),
wave 9 (19). Wins end at about 58% HP. The bot turns the revive down; a player can watch the ad once a run.

What the probes showed (talents 0, 160 runs each, or 320 where four seed sets were played):

- The Huntress's HP does not decide wave 5 (probed at `DmgMul` 0.75, Dragonslayer 2400): at 700 HP the bot won 41%,
  at 1000 38%, still about half its losses there. She stands back at `StopY` 285, as the Lich does, and the run is
  lost on her arrows. Arrow 7 / volley 4 took wave 5 from 56 to 37 losses.
- The Dragonslayer's HP is the cleanest lever for the last points (`HpMul` 0.6, `DmgMul` 0.8): 2400 HP 42%,
  3600 34%, 4200 30%, 4800 23%. Each step adds losses at wave 10 only.
- The chapter's `HpMul` is the strong lever, and it costs early waves: 0.7 gave 23% too, but with a third of all runs
  lost at waves 2-3 (53 of 123 losses); 0.65 with `DmgMul` 0.85 and a 4000 HP Dragonslayer 23%, 89 of 248 at waves
  2-3. `DmgMul` moves little: 0.95 instead of 0.8 gave 36% against 42%.

Measured with the Bot Lab's loop (`GreedyBot`, the shelf taken, normal mode, the same seeds), run in edit mode with
the revive turned down.

### The four chapters re-measured, 2026-12-08

Before chapters 5 and 6 ([NEW_CHAPTERS_PLAN.md](NEW_CHAPTERS_PLAN.md)) the four were measured again with the same bot
(edit mode, normal, no chapter gift, no revive, no equipment), four 80-run seed sets per cell. Chapter 1 is its 5-wave
first round.

| Talent steps | 0 | 10 | 20 | 30 |
|---|---|---|---|---|
| Chapter 1 (crypt) | 83% | 89% | 95% | 97% |
| Chapter 2 (mine) | 39% | 60% | 71% | 85% |
| Chapter 3 (tomb) | 48% | 57% | 78% | 88% |
| Chapter 4 (lair) | 9% | 13% | 21% | 38% |

Chapter 4 is down from the 23% above, by the user's own calls since: the belly opens one cell a wave
(`GrowPerWave` 1 since 2026-12-03; at 2 the same seeds give 13%), and, almost surely, the end of the 10-kinds-a-run
limit (2026-11-16, the same commit as the retune: the lair offers the most item kinds). The Coin Pouch changes nothing
(8% without it). Not retuned.

How many talent steps a player has when a chapter opens (24 journeys from a fresh save: the bot plays the furthest open
chapter, opens every chest, collects the Encyclopedia's coins and draws talents after each run; no AFK, Daily Login,
quests, game-over x2 or equipment, so a real player has more): chapter 2 at about 12, chapter 3 at 20, chapter 4 at 27,
**chapter 5 at 31** (26-35, after 4-6 runs). Chapters 5 and 6 are tuned at 30 talent steps. Run on to chapter 7
(2026-12-08, the same 24 journeys with chapters 5 and 6 in): chapter 6 opens at 35 (28-42), chapter 7 at 43 (34-50, after
about 7 runs). Step 35 is a belly cell, so chapter 6 jumps from 27% at 30 steps to 49% at 35; at 43 steps the bot wins
the Lair 58%, chapter 5 66%, chapter 6 55% ([CHAPTER7_PLAN.md](CHAPTER7_PLAN.md) "Cân bằng"). Run on to chapter 8
(2026-12-09, the same 24 journeys with chapter 7 in): chapter 7 still opens at 43, **chapter 8 at 49** (40-59, after about
8 runs). Run on to chapter 9 (2026-12-10, with chapter 8 in): chapter 8 still opens at about 49, **chapter 9 at 58**
(46-68, after about 9 runs).

### Chapter 5 (Frostfang Caverns) at ~33%, 30 talent steps

Since 2026-12-08 (the user's calls: 30 talent steps, chapter 5 about 5 points under the Lair's 38%). Its foes are
mostly the plain kinds (raiders with a warrior's numbers, archers, fast wolf riders, snowmen that blow up), with none of
the Lair's armour auras, flyers or burns, so its first numbers (`HpMul` 0.65, Ice Queen 2400 HP / 11) won 100% with
wins at 98% HP. Retuned with numbers only (no foe does anything new):

- `Chapter_glacier.asset ▸ HpMul` 2.0 (`DmgMul` 0.85 kept). Its loop (`glacier_2`) is x2.2.
- `Enemies.asset ▸ queen`: 8000 HP, bolt 33. She stands back at `StopY` 290 like the Lich; at 2400-9000 HP with her
  bolt at 11 she lost the bot nothing (wins still at 82% HP): the last points come from her damage with her HP.

| 30 talent steps, 80 runs a set | Win | Seeds |
|---|---|---|
| first numbers (`HpMul` 0.65) | 100% | 1-4 |
| `HpMul` 1.0 / 2.0 | 100% / 60% | 1 |
| `HpMul` 2.0, Queen 9000 HP, bolt 11 | 57% (2 losses at wave 10) | 1 |
| `HpMul` 1.8, Queen 5000 / 24, 7000 / 32 | 70% / 57% | 1 |
| `HpMul` 2.0, Queen 7000 / 32 | 41% | 1-4 |
| `HpMul` 2.0, Queen 8500 / 34 | 30% | 1-4 |
| **now** (`HpMul` 2.0, Queen 8000 / 33) | **34%** (39% / 29%) | 1-4 / 5-8 |

Where the 421 losses of the 640 runs are now: wave 10 (the Queen) 224, wave 9 83, wave 6 44, waves 1-3 11 (3%), wave 5
(the Great Yeti) 15. The most foes on the field at once (alive and dead not yet recycled): 21, at wave 9. Wins end at
about 51% HP. At 20 talent steps it is 10% (the Lair's 21%), its losses spread over waves 3-10.

### Chapter 6 (Sunken Swamp) at ~28%, 30 talent steps

Since 2026-12-08 (the user's call: about 5 points under chapter 5). Its foes heal (Frog Shaman, a cleric's heal with a
mage's 2x2 Mud Bomb), swim out of reach (Croc Brute, armour 3, under the water for 70% of the way: the miner's
`Burrow`), split (Bloated Toad: 2 Froglets when killed, `EnemyDef.SplitType` / `SplitN`), so it needs far less HP than
chapter 5: at chapter 5's `HpMul` 2.0 the bot won 6%, with a wall at wave 4 (Frog Magic: 126 of the 301 losses).
Retuned with numbers only:

- `Chapter_swamp.asset ▸ HpMul` 1.4 (`DmgMul` 0.9). Its loop (`swamp_2`) is x1.54.
- `Enemies.asset ▸ bogwitch`: 7000 HP, bolt 35, at `StopY` 290 like the Ice Queen; Quagmire (Sick, 3x2, 7 s) every
  10 s, 2 Froglets every 12 s. King Croc (wave 5): 1200 HP, armour 5, under the water for 60% of the way, Tail Sweep
  (a ROW, 4 s), berserk under 30%.

| 30 talent steps, 80 runs a set | Win | Seeds |
|---|---|---|
| first numbers (`HpMul` 2.0, Witch 9000) | 6% (wave 4: 126 losses) | 1-4 |
| `HpMul` 1.5, Witch 9000 / 7500 | 21% / 23% | 1-4 |
| `HpMul` 1.4, Witch 9000 | 24% | 1-4 |
| **now** (`HpMul` 1.4, Witch 7000) | **27%** (28% on 1-4) | 1-8 |

Where the 461 losses of the 640 runs are now: wave 9 (The Whole Tribe) 199, wave 10 (the Witch, left at about 35% HP)
174, wave 6 34, wave 7 20, wave 5 (King Croc) 19, wave 4 12, waves 1-3 1. The most foes on the field at once (alive,
dead not yet recycled and Froglets): 20, at wave 9. Wins end at about 62% HP. At 20 talent steps it is 9% (chapter 5's
10%), its losses at waves 4-5 and 9-10.

### Chapter 7 (Elderwood) at ~33%, 43 talent steps

Since 2026-12-08 ([CHAPTER7_PLAN.md](CHAPTER7_PLAN.md); the user's calls: tuned at the talent steps a player has when it
opens, 43, at chapter 5's feel when it opened, ~33%). Its foes: Elf Wardens and Archers that dodge 15% of item hits
(`EnemyDef.Dodge`, "A foe that dodges" below), Elf Scouts that phase like the Ghost (the Holy Candle shows them), flying
Pixies, Treants (armour 3), Dryads (+2 armour to those around, a 2x2 Spore Cloud that slows items), Elf Druids (2x2
Entangle). Retuned with numbers only:

- `Chapter_forest.asset ▸ HpMul` 1.75 (`DmgMul` 0.9). Its loop (`forest_2`) is x1.93.
- `Enemies.asset ▸ elfqueen`: 8000 HP, arrows 34, a 6-arrow volley, Thorn Storm (5 scattered cells), 2 Elf Wardens every
  14 s. The Elder Treant (wave 5): 1300 HP, armour 5, Root Slam (a ROW), 2 Pixies every 13 s.

| 43 talent steps, 80 runs a set | Win | Seeds |
|---|---|---|
| first numbers (`HpMul` 1.6, Queen 7000) | 45% | 1-4 |
| `HpMul` 1.85 / 1.75 | 30% / 40% | 1-4 |
| `HpMul` 1.75, Queen 9000 | 27% | 1-4 |
| **now** (`HpMul` 1.75, Queen 8000) | **32%** (33% on 1-4) | 1-8 |
| the same with no dodge | 39% | 1-4 |

Where the 429 losses of the 640 runs are now: wave 9 (The Whole Court) 190, wave 10 (the Queen, left at about 28% HP) 132,
waves 7 30, 5 (the Elder Treant) 30, 4 27, 6 19, waves 1-3 1. The most foes on the field at once: 25, at wave 9. Wins end
at about 55% HP. At 30 talent steps it is 9%.

### Chapter 8 (Gravemoor) at ~33%, 49 talent steps

Since 2026-12-09 ([CHAPTER8_9_PLAN.md](CHAPTER8_9_PLAN.md); the same calls as chapter 7: tuned at the talent steps a
player has when it opens, 49, at ~33%). It brings back four of the Necropolis' foes as they are (Skeleton, Ghost,
Necromancer, Plague Doctor) beside the Ogre and the Thief; its own: Zombies (84 HP, slow, they dig up a third of the way in
like the Dwarf Miner and get back up once at 40%, "A Holy kill" below), Grave Crows (fly), Pumpkin Heads (blow up at the
mouth). Retuned with numbers only:

- `Chapter_graveyard.asset ▸ HpMul` 1.85 (`DmgMul` 0.95). Its loop (`graveyard_2`) is x2.04.
- `Enemies.asset ▸ ghoulking` (wave 5): 1000 HP, armour 3, comes up halfway (`Burrow` 0.5), Grave Grasp (a COLUMN),
  2 Zombies every 13 s, berserk under 40%. `horseman` (wave 10): 10000 HP, fire pumpkins 34 (a bolt), a 5-pumpkin
  volley, Pumpkin Blaze (4 scattered cells, burns), 3 Grave Crows every 14 s, berserk under 30%.

| 49 talent steps, 80 runs a set | Win | Seeds |
|---|---|---|
| first numbers (`HpMul` 1.9, Ghoul King 1500, Horseman 8500) | 27% (the Ghoul King: 46% of the losses) | 1-4 |
| Ghoul King 1100 | 34% | 1-4 |
| `HpMul` 1.8, Horseman 10000 / `HpMul` 1.9, Horseman 11000 | 38% / 29% | 1-4 (part) |
| **now** (`HpMul` 1.85, Ghoul King 1000, Horseman 10000) | **35%** | 1-8 |

Where the 414 losses of the 640 runs are now: wave 5 (the Ghoul King) 143, wave 9 (The Dead Rise) 132, wave 10 (the
Horseman, left at about 26% HP) 65, wave 4 (The Raiser) 52, waves 1-3 22. The most foes on the field at once: 26, at
wave 9. Wins end at about 67% HP.

### Chapter 9 (Castle Nocturne) at ~33%, 58 talent steps

Since 2026-12-10 ([CHAPTER8_9_PLAN.md](CHAPTER8_9_PLAN.md); the same calls: tuned at the talent steps a player has when it
opens, 58, at ~33%). Its foes: Blood Thralls (a warrior's numbers), Vampire Bats (fly, drink blood), Fledgling Vampires
(drink blood, burst into 2 bats), Werewolves (fast, berserk under 50%), Gargoyles (fly, armour 3), Blood Mages (a 2x2
Blood Curse that slows items), Vampire Brides (heal their allies, phase like the Ghost), Stitched Brutes (an ogre-like tank,
240 HP, armour 2, slow; added 2026-12-11 to waves 6, 8 and 9 with 3 / 0 / 4 fewer Thralls, **not re-measured yet**),
and the Thief. The Vampires drink
half the damage they deal ("A foe that drinks blood" below). Retuned with numbers only:

- `Chapter_castle.asset ▸ HpMul` 2.5 (`DmgMul` 1.0). Its loop (`castle_2`) is x2.75.
- `Enemies.asset ▸ alpha` (wave 5): 650 HP, armour 3, Howl (a ROW), 2 Werewolves every 14 s, berserk under 50%.
  `vampirelord` (wave 10): 13000 HP, blood bolts 32 that heal him half, a 6-drop Blood Rain, Crimson Night (a cross),
  3 Vampire Bats every 14 s, rises once from his coffin at 35% (a Holy kill keeps him down).

| 58 talent steps, 80 runs a set | Win | Seeds |
|---|---|---|
| first numbers (`HpMul` 2.1, Alpha 1100, Lord 10000) | 46% (the Alpha: 49% of the losses) | 1-4 |
| `HpMul` 2.4, Alpha 850, Lord 11000 | 37% | 1-4 |
| `HpMul` 2.5, Alpha 850, Lord 13000 | 35% (the Alpha: 38% of the losses) | 1-4 |
| **now** (`HpMul` 2.5, Alpha 650, Lord 13000) | **33%** (32% on 1-4) | 1-8 |
| the same with no lifesteal | 35% | 1-4 |

Where the 427 losses of the 640 runs are now: wave 9 (The Night Court) 120, wave 5 (the Alpha) 97, wave 4 (Full Moon) 76,
wave 10 (the Vampire Lord, left at about 29% HP) 56, waves 1-3 33, waves 6-7 45. The most foes on the field at once: 23,
at wave 9. Wins end at about 81% HP.

## Where it leaves the demo: chapter 1 is 5 waves, then the chapters loop

Since 2026-11-12 (the user's call: a new player should win chapter 1 sooner, and the game should not end after
chapter 4).

- **Chapter 1's first round is its first 5 waves on Normal** (`ChapterDef.FirstWaves`, 5 on `Chapter_crypt.asset`,
  0 = all), so it ends on the Paladin. **Its Nightmare plays all ten**, as every other chapter's (the user's call,
  2026-11-23). The asset keeps all ten: `MimicDatabase.Build` puts a copy cut to `FirstWaves` in `Data.Chapters`
  (sharing the wave objects) and hangs the asset's own on it as `Uncut`. `ChapterDef.Played(hard)` is the chapter a
  run in that mode plays (Nightmare: `Uncut` when there is one); `RunManager.Setup` sets `Run.Chapter` to it, so
  everything in a run reads the count from `Chapter.Waves` (the wave track, "Wave N/5" or "N/10", the game-over line,
  the last wave's win). Outside a run, what counts a mode's waves goes through `Played` too (the chests, the chest
  popup, the resume popup, `ResumeRun`'s check). Same id, so bests, chests and saves are keyed as before. Chapter 2
  still opens at its wave 5. The Bot Lab plays the cut chapter on Normal, the whole one on Nightmare.
- **Chest waves follow the chapter's length in that mode** (`ChestManager.ChestWave(ch, hard, i)`): `Meta.ChestAt`
  (3, 6, 10) is a full chapter's; a shorter one has its chests at the same shares of its own waves, rounded down: 1,
  3, 5 for chapter 1 on Normal (3, 6, 10 on Nightmare). The chest popup draws its markers and labels from it. Saves
  keep their opened chests (the keys are by index).
- **Loops** (`Rules ▸ Loop`, `LoopRules`): after the four authored chapters, `MimicDatabase` appends `Count` (10)
  loops, each every authored chapter again in order, **all ten waves** (chapter 5 is the crypt with its Legendary
  Hero). A loop chapter is a plain `ChapterDef` copy, so the menu, the bests, the chests, Nightmare, the saves and the
  analytics need nothing new: id `crypt_2` (`{id}_{loop + 1}`), name "Ancient Dungeon II", `Loop` k, `Source` the
  authored id (`ArtId`: the menu picture and the dive show the replayed chapter's, the corridor its `Theme`).
  Its `HpMul`, `DmgMul` and `Reward` are the replayed chapter's x `Hp`^k, `Dmg`^k, `Reward`^k (1.1 each since
  2026-11-16, the user's call: every loop is the round before it +10%, compounding, so chapter 5 is the crypt x1.1
  and chapter 9 x1.21, loop 10 x2.59. A loop's first chapter is then easier than the loop before ended: chapter 5's
  HP 0.55 against chapter 4's 0.6. Before, 2.5, 1.75, 3.2 started each loop where the one before ended). It opens at `UnlockWave` (5) of the chapter
  before it. Item and mutation pools take everything past chapter 4 (`Chapter <= ChapterIndex`). Not balanced with
  the Bot Lab yet: the numbers are first guesses, tune them in `Rules.asset`.
- The Encyclopedia lists only the chapters that bring a foe of their own (`MenuData.FoeChapters`: chapters 1-4, and
  chapter 5 for the Legendary Hero, now only in the crypt's later waves); a foe's "Appears in" names a loop chapter
  only when the chapter it replays does not have it.
- A saved run its chapter cannot hold any more (a chapter 1 Normal run past wave 5 from before the cut) is dropped on
  Continue (`RunManager.ResumeRun`), with the "could not be loaded" toast. A Nightmare one resumes.
- The Encyclopedia still lists the foes by the Normal rounds (`MenuData`): the Legendary Hero, in chapter 1's waves
  6-10, stays under chapter 5.
- `DataIntegrityTests` (`ChapterOneIsFiveWavesOnItsFirstRound`, which also checks every Nightmare is ten,
  `LoopChaptersReplayTheAuthoredOnesHarder`, the bosses-at-5-and-10 check now honouring `FirstWaves`),
  `MetaEconomyTests.ShortChapterChestsOpenAtOneThreeFive` (Nightmare's 3, 6, 10 too),
  `SaveResumeTests.ChapterOneNightmareIsTenWavesAndResumesPastFive`.

## Where it leaves the demo: a third of the wave and win coins

Since 2026-11-16 (the user's call: a run paid too much) the coins a run pays are a third of the demo's:
`Rules.asset ▸ Meta` `WaveCoinsBase` 2 (was 6), `WaveCoinsPer` 1 (3), `BossCoins` 12 (35), `WinCoins` 40 (120).
The formulas (`ChapterManager.WaveReward / WinReward`), the chapter `Reward`, `HardMul` and Gold Rush are unchanged,
and so are the XP, the level-up coins, the chests, the shelf sale and the Encyclopedia stars.
Chapter 1's first round (5 waves, Normal, no Gold Rush) now pays 77 coins (was 230), a full chapter 1 139 (415),
chapter 4 446 (1,328). The talent DRAW path (62,160) takes three times as many clears (the Designer's "Draw path &
economy" reads the rules). The coins column of "Parity with the demo" below is from before. `MetaEconomyTests` holds
the new numbers.

## Resource items: coins after each wave (not in the demo)

Since 2026-11-19 (the GD's sheet: "Coin Pouch, 1 Gold Coin a wave, doubled each upgrade") an item can make coins:
`ItemDef.Coins` at star 1, doubled each star (`ItemStat.Coins`, typed per star in the Designer if need be). The one
such item is the **Coin Pouch** (`pouch`, tag `Resource`, 1x1, common, a basic item: chapter 1 on (`Chapter` 0;
2026-11-20, the user's call: it was chapter 2's, one of its new items); the guided first run alone keeps it off its
cards and drops (`RunManager.Offered`, `TutorialRuntime.KeepsItemOff`, tutorial.md), so that run plays as measured):
1 / 2 / 4 / 8 / 16 coins at star 1-5, evolving into the Treasure
Sack and the Bottomless Purse (names only). It never attacks; spat, it is a weak bomb (spit 20).

`RunManager.PayResources` pays every belly item's coins (the tray's make none) to the wallet and `Earned` (so the
game-over x2 doubles them), and pushes `FxKind.Paid` per item: `HudView` turns its cell point into the screen through
`MimicGameManager.BellyFrame` (BellyView sets it) and `HudCoinFly` flies the coins up from the pouch, as the shelf
sale's. It runs **as the draft is taken** (`PickReward`, before the card's item comes in, so that item makes none for
a wave it missed): the reward overlay is over the HUD while the draft is up, so the coins fly as it goes and the belly
shows; the save the pick writes holds them, so a run continued at its draft pays once. The last wave has no draft:
its coins are paid with the win (`WaveClear`, before `GameOver`). A death pays nothing for the wave it ends.
`ResourceItemTests` holds this. The greedy bot takes a pouch like any item and gets nothing for it in a fight, so a
Bot Lab win rate of every chapter goes down a little with it (chapter 1's too since 2026-11-20).

## A chapter's gift (not in the demo)

Since 2026-11-19 (the user's call, from a reference video's "New Gear!" screen) **every run of a chapter from
chapter 2 on**, either mode, is given one item at star 1. Since 2026-11-20 (the user's call; before it was an item
the player never had, drawn at random) the item is **fixed per chapter and per round**: `ChapterDef.Gifts` on the
chapter asset, one id per round, `[0]` the authored round, `[1]` its first loop (II), and so on; past the end the
list starts over, and an empty id gives nothing that round (`ChapterDef.Gift`). Today:

| Chapter | I | II | III | IV on |
|---|---|---|---|---|
| 1 Ancient Dungeon | - (the tutorial's) | - | - | - |
| 2 Crystal Mine | Pickaxe | Dynamite | Pickaxe | ... |
| 3 Necropolis | Cursed Skull | Holy Candle | Cursed Skull | ... |
| 4 Sleeping Dragon's Lair | Dragon Scale | Dragon Scale | ... | ... |

So chapter 2 introduces the Pickaxe and every later run of it gives the Pickaxe again, silently; chapter 6 (Crystal
Mine II) introduces the Dynamite. Chapter 1's own round never gives one, whatever its list says (`ChapterIndex < 1`,
the tutorial); its loops do if their list names one. GDs set the lists in **Designer ▸ Roguelike ▸ Start kit ▸
Chapter gifts** (a rename or a delete of an item follows them; Check flags an unknown id).

- **Where it goes**: the belly's first free spot (`AutoPlace`), else the tray, else the floor, at once, so the prep
  save holds it; and into the Encyclopedia (`CollectionManager.NoteItem`). A run continued from the save has it in
  place, with no showcase.
- **Introduced once per item**: the first time an item is given this way it is introduced, and
  `MetaSave.GiftsShown` keeps it at once (written with the run's first prep save, so quitting before it shows does
  not show it again). Every later gift of it, in any chapter, comes in silently, already in its place.
- **The introduction**: it waits up in the showcase unseen (`ItemInstance.InBanner`, `RunManager.ChapterGift`) while
  the run walks into its tunnel; once `MimicGameManager.Arriving` is off, `HudView` calls `ShowChapterGift`:
  `Showcase` is set (the run stands still) and `FxKind.Banner` `BannerKind.NewItem`; `HudNewItem`, its own screen,
  plays "NEW ITEM!" with its own sounds ([hud-and-scene.md](hud-and-scene.md), `HudNewItem`), then it flies down into
  its place as a top star's item does ([belly-and-input.md](belly-and-input.md), "Evolutions"). With no HUD (a bot
  run, a test) it comes down by itself after `GiftWait` (5 s).
- **Bot Lab**: `RunManager.ChapterGiftsOff` (set in `BotLab.Awake`): no gift, as the chapters were tuned. The gift
  is the same every run now, so turning it on would still give the same numbers batch after batch.
- **Cheats** (Tools ▸ Mimic ▸ Cheats): **Prep: Show A Chapter Gift** (`RunManager.CheatChapterGift`) gives and
  introduces the running round's gift now (any item the run could find if it has none), introduced or not before,
  and keeps no introduction; **Chapter Gifts: Introduce Again** empties `GiftsShown`; **Unlock Next 10 Chapters**
  opens the loops ten at a time to reach them.
- Tests: `ChapterGiftTests`.

## The Rapid Fire booster (not in the demo)

Since 2026-11-26 (the user's call): in a fight of a run of **chapter 2 or later**, either mode, a rewarded ad makes
**every belly item charge twice as fast for a minute of fighting**, **once a run**. The numbers are
`Rules.Haste` (`HasteRules`, in `Rules.asset`): `FromChapter` 2 (1-based), `CdMul` 0.5, `Time` 60.

- **Offered** (`RunManager.HasteOffered`): not taken yet this run (`HasteUsed`), the phase is Fight (the walk to the
  tunnel counts), no revive offer is up, and the chapter is `FromChapter` or later. The HUD shows the button then
  ([hud-and-scene.md](hud-and-scene.md), `HudHaste`).
- **Taken** (`RunManager.StartHaste`, through `MimicGameManager.StartHaste` once the ad was watched to its reward):
  `HasteUsed`, `HasteLeft` = `Time`. Written into the prep save at once (as the shelf's sale is), so a run continued
  after leaving mid-fight replays the wave with the booster on and its whole time left, and offers no second one.
- **What it does**: `ItemFiring.Tick` multiplies each item's cooldown by `HasteCdMul` (`CdMul` while it lasts, in a
  fight; else 1), on top of the item's own number, its neighbours' buff, Gut and the speed talent. Every item that charges: weapons, healers, the Bell. `ItemFiring.ItemCooldown` (the
  info card) counts it in a fight only, so a card in prep shows the item's own cooldown.
- **Its clock** runs in `RunManager.Tick` only while the items charge (fighting: not during the walk to the next
  tunnel, the revive offer, prep or the draft), at the fight's speed (x2 eats it twice as fast: it buys a minute of
  fighting, not of the wall clock). What is left waits for the next fight, and the prep save keeps it
  (`RunSave.HasteUsed`, `HasteLeft`).
- **The hold**: while its ad is up and its burst plays the run stands still (`MimicGameManager.Hold`, `Held` in
  `Frozen`), and `Pause` does nothing then (the ad sends the app to the background, as the revive's does).
- **Bot Lab**: the bots never take it.
- **Cheat**: **Rapid Fire: Offer Again** (`RunManager.CheatHasteAgain`) drops what is left and offers it again.
- Tests: `HasteTests`.

## Free belly slots for an ad (not in the demo)

Since 2026-12-08 (the GD's sheet): in the prep of **wave 3 or wave 7** of a run of **chapter 2 or later**, either
mode, a button beside FIGHT may offer **2 belly cells for a rewarded ad**, at a **30%** chance; the first time a run of
**chapter 2** gets to its **wave 3**, it is **always** offered. Waves 3 and 7 so the belly still has closed cells (it
grows one a wave). The numbers are `Rules.SlotAd` (`SlotAdRules`, in `Rules.asset`): `FromChapter` 2, `Waves` [3, 7]
(1-based, as the top bar counts), `Chance` 0.3, `Cells` 2, `SureChapter` 2, `SureWave` 3.

- **Offered** (`RunManager.SlotAdOffered`): decided once, as the prep begins (`RollSlotAd`: `NewRun`, `PickReward`,
  `CheatJumpToWave`), and never with no closed cell left (`Bag.ClosedCount`). **The first time** is read as the run
  starts (`Setup`, `_slotAdSure`): the chapter's Normal best (`ChapterManager.Best`) has not cleared `SureWave - 1`
  waves yet, so a first run of chapter 2 that falls before wave 3 leaves the sure offer for the next one. The chance
  rolls on the run's own `_adDice`, not its `Rng`, so a seeded run (the Bot Lab, the tests) draws what it drew before.
  The prep save keeps the offer (`RunSave.SlotAd`): a run continued there shows the same. FIGHT ends it.
- **Taken** (`RunManager.TakeSlotAd`, through `MimicGameManager.TakeSlotAd` once the ad was watched to its reward):
  `SlotAdCells` (`Cells`, fewer if fewer are closed) closed cells open, one at a time **at random among the closed cells
  of `GrowOrder` next to an open cell** (`Bag.OpenRandom`), so the belly stays one piece. They unlock as a wave's grown
  cells do (`FxKind.Grow`, `ChestView`'s `CellUnlockFx`), and the prep save is written with them at once. Once a prep.
- **With `GrowOrder`**: `Grow` skips a cell already open (it always did), so the waves open the rest in order;
  `OpenRandom` moves `GrowIdx` past the open cells it reaches, and `Bag.Full` is "no closed cell left"
  (`ClosedCount`), no longer `GrowIdx` at the end, so Big Belly is not offered on a belly the ad filled.
- **Bot Lab**: the bots never take it.
- **Cheat**: **Prep: Offer Free Slots** (`RunManager.CheatSlotAd`) offers it in this prep, any chapter and wave.
- The button: [hud-and-scene.md](hud-and-scene.md), `HudWavePreview`. Tests: `SlotAdTests`.

## GET ALL for an ad (not in the demo)

Since 2026-12-11 (the user's call): beside REROLL, **GET ALL** takes **every card of the set for a rewarded ad**.
Since 2026-12-14 (the GD's sheet, "Reroll: 3 a chapter / a play of a Game Mode, Get All: 1"), both are counted **a
run**, a chapter run (Normal or Nightmare) or a Tower climb, and spent in any of its drafts: **GET ALL once a run**
(it was on every draft), the **ad REROLL 3 times a run** (it was once a draft). The numbers are `Rules.Reward`
(`RewardRules`, in `Rules.asset`): `AdTakeAllFrom` 1, the first chapter (1-based) whose drafts offer GET ALL (1 = every
chapter, either mode; 0 = never); `AdTakeAlls` 1, GET ALLs a run; `AdRerolls` 3, ad rerolls a run (0 = none of either).

- **Counted** (`RunManager.TakeAllsUsed`, `AdRerollsUsed`): 0 as a run starts (`Setup`: `NewRun`, `NewTowerRun`), one
  more for each ad watched to its reward, and **kept in the run save** (`RunSave.TakeAllsUsed`, `AdRerollsUsed`, written
  with each prep and a climb's floor result), so leaving and continuing gives none back. A save from before has 0 used.
  A Tower climb drafts only at its start (`Tower.Picks` sets), so its 3 rerolls are for those picks.
  `RunManager.AdRerolls` is the ad rerolls left (`AdRerolls - AdRerollsUsed`), which REROLL's label counts.
- **Offered** (`RunManager.TakeAllOffered`): the phase is Reward, the set has two cards or more, the run's chapter is
  `AdTakeAllFrom` or later, the run has a GET ALL left (`TakeAllsUsed < AdTakeAlls`), and a Tower draft only with
  `Tower.TakeAll` (false, as the Tower's other ads). The ad REROLL (`AdRerollOffered`): the phase is Reward, the free
  rerolls are spent, and the run has one left.
- **Taken** (`RunManager.AdTakeAll`, through `MimicGameManager.AdTakeAll` once the ad was watched to its reward): the
  belly's Resource coins are paid once (as a pick pays them), then **the mutation cards first** (so Big Belly or Second
  Stomach makes room), then every item card, each as a tapped card's (`TakeCard`: the tray, else the belly
  (`AutoPlace`), else the floor), its item flying in from its own card's picture. It counts as one pick (`EndPick`):
  the prep comes (a Tower climb's opening draft deals its next set), the `picks` quest counts every card.
- **Bot Lab**: the bots never take it.
- The button: [ui.md](ui.md), "Reward". Tests: `RewardedBoostTests`.

## x2 speed for an ad (not in the demo)

Since 2026-12-11 (the user's call): x2 is no longer free. The speed button is shut until a **rewarded ad** is watched;
then **x2 is open for 60 minutes of real time**, in and out of runs and across launches, and turns on at once. The
number is `Rules.Meta.SpeedAdMinutes` (60); 0 makes x2 free again, with no ad.

- **State** (`MimicGameManager`): `MetaSave.SpeedUntil`, the UTC ticks it is open until (0 = never watched).
  `SpeedLocked` = minutes set and no time left; `SpeedLeft` = the real time left. `Clock` (UTC now) is swapped in tests.
- **Watched** (`UnlockSpeed`): `SpeedUntil` = now + the minutes (the save is written at once), and `Speed` = 2.
- **While open**, `ToggleSpeed` cycles x1 / x2 (x4 / x8 too in the Editor) as before; while shut it does nothing.
- **Running out**: `Update` drops `Speed` to 1 the moment it is shut again, mid-fight too; the button asks for the ad
  again. A new ad while open starts the 60 minutes again from now (no stacking).
- **Cheat**: **x2 Speed: Shut Again** sets `SpeedUntil` to 0.
- The button: [hud-and-scene.md](hud-and-scene.md), `HudTopBar`. Tests: `RewardedBoostTests`.

## A foe that splits (not in the demo)

Since 2026-12-08, for chapter 6's Bloated Toad ([NEW_CHAPTERS_PLAN.md](NEW_CHAPTERS_PLAN.md)): `EnemyDef.SplitType` /
`SplitN`. When such a foe dies for good (`DamageSystem.Kill`, after any revive) its `SplitN` young of `SplitType` spring
up where it fell (`DamageSystem.Split`): at its depth (never above the gate), spread across the lane as a summon's
(`Combat.SummonSpread` apart, inside `SummonClamp`), scaled by the wave and chapter like any spawn (a spawn line's
`HpMul` does not reach them). They are appended to the foe list mid-step, as summons are, so the wave goes on until
they are dead too; they come from the same pool (72). The Encyclopedia says "When killed it splits into 2 ..."
(`FoeNotes`) and lists the young under the chapter of the foe that splits (`MenuData`). The Bloated Toad splits into
2 Froglets (chapter 6). `FoeSplitTests`.

## A foe that dodges (not in the demo)

Since 2026-12-08, for chapter 7's elves ([CHAPTER7_PLAN.md](CHAPTER7_PLAN.md)): `EnemyDef.Dodge`, the share of item hits
the foe dodges (Elf Warden and Elf Archer 0.15). `DamageSystem.Hit` rolls it first, for an item's hit only
(`HitOpts.Item`): a dodged hit deals nothing, carries no on-hit effect and floats "dodge!" over the foe (`FloatKind.Dodged`,
the Mimic's own dodge's word). A blast is never dodged (`HitOpts.Blast`, set by `DamageSystem.Aoe`: fireballs, bombs,
spat items), nor the Mimic's own hits (burp, thorns, the phoenix blast), nor bleed and burn ticks. The roll only happens
for a foe that dodges, so the other chapters draw the same random numbers as before. The Encyclopedia says "Dodges 15%
of item hits (blasts always hit)". At chapter 7's numbers the dodge is worth about 6 points of win rate (39% without it).
`FoeDodgeTests`.

## A foe that drinks blood (not in the demo)

Since 2026-12-10, for chapter 9's vampires ([CHAPTER8_9_PLAN.md](CHAPTER8_9_PLAN.md)): `EnemyDef.Lifesteal`, the share of
the damage a foe deals the Mimic that it heals back (Vampire Bat, Fledgling Vampire, the Vampire Lord: 0.5).
`DamageSystem.HurtMimic` does it after the hit lands (after the dodge talent, the belly's armour, the defence talent and
the shield), for any hit with a living source (a bite, an arrow, a bolt), in whole points, never over the foe's max HP,
and floats the heal like the Cleric's (`FloatKind.EnemyHeal`). The Encyclopedia says "Drinks your blood: heals 50% of the
damage it deals you". At chapter 9's numbers it is worth about 3 points of win rate (35% without it).
`FoeLifestealTests`.

## A Holy kill keeps the dead down (not in the demo)

Since 2026-12-09, for chapter 8's Zombies ([CHAPTER8_9_PLAN.md](CHAPTER8_9_PLAN.md), the user's call: one rule for every
foe that gets back up): a foe with `EnemyDef.Revive` (Skeleton, Death Knight, Zombie) stays down when the hit that kills it
is a Holy item's (`HitOpts.Holy`, set by `ItemFiring` from the firing item's `ItemTags.Holy`, and by
`DamageSystem.Aoe` / `Explode` for a Holy item's blast: the Holy Water's flask, a spat Holy Bell or Holy Candle).
`DamageSystem.Kill(e, holy)` then skips the revive and floats "purified!" (`FloatKind.Purified`). Bleed, burn and fire pool
ticks are never Holy. Holy items: the Holy Bell (its ring hurts foes at the mouth), the Holy Candle (heals only, so only
when spat), chapter 8's Holy Water. The Encyclopedia's revive line ends "unless a Holy item finishes it". It reaches the
Necropolis too: at 20 talent steps the bot wins chapter 3 76.4% with it and 75.3% with every item's Holy tag taken off
(8 seed sets, the same seeds). `FoeHolyTests`.

## Hex coats: stone, ice, mud, roots, blood (not in the demo)

Since 2026-12-08: a hex has a look, `TeleDef.Look` (`HexLook` Stone, Ice, Mud, Vine, Blood; Stone for every demo hex and
chapter 8's; Vine for chapter 7's root hexes; Blood, 2026-12-10, for chapter 9's). It is a look
only: a stun is the demo's petrification whatever its coat (no charge, no move, the seconds pill), so the bot, the saves
and the balance do not see it. `HexManager.Land` notes the stunning hex's look on the item (`ItemInstance.StunLook`, not
saved: a run is saved in prep, when nothing is stunned) and `ItemView` draws that coat instead of the stone
(`BellyArt.ItemLayers.Coat`, the `coats` bake job, see [art-and-audio.md](art-and-audio.md)). The Encyclopedia says
"freezes items", "buries items in mud", "wraps items in roots" or "seals items in blood" for such a hex (`FoeNotes`). A Sick hex (charge slower) has its look too
(the user's call, 2026-12-08): `ItemInstance.SickLook`, and `ItemView` draws the demo's plague (green tint, rising
bubbles, skull), frost (pale ice tint, snow drifting down, snowflake), mud (brown tint, slow bubbles, snail), spores
(lilac tint, spores drifting up slowly, mushroom) or blood (deep red tint, pink drops, blood drop); the Encyclopedia says
"items hit are PLAGUED", "get FROSTBITE", "are BOGGED DOWN", "are covered in SPORES" or "are DRAINED". `HexTests.AStunWearsItsHexsCoat`,
`ASickHexMarksItsLook`.

## Bot Lab (`Assets/_Mimic/Scene/BotLab.unity`)

The balance bench every win rate in this file is measured with (since 2026-11-10; before, the same loop ran as
throwaway editor code). Open the scene, press Play: `GreedyBot` plays `Runs` whole runs of each chapter on the
`BotLab` object, with no view, and the Game view shows per chapter the win rate, the average waves cleared, the HP
left on a win, the average wave a lost run ended on, and how many lost runs ended on each wave. The finished report
also goes to the Console.
- **What the bot has**: talents from `Talent Steps` (through `TalentManager.Effects`, as a real run). **No
  equipment bonus**: the in-memory save gets the starter items into the gear bag, and won items go there too, but
  nothing is worn, so `EquipmentManager.Apply` adds 0. In the run it takes reward cards (an owned copy first, then an
  item card, then mutations in `GreedyBot.MutPref` order) and never rerolls; it merges and places tray items, spits
  what does not fit, and takes the whole shelf in prep.

- **Settings** (the `BotLab` object): `Chapters` (chapter assets, in the order played), `Runs` per chapter, `Seed`
  (run *i* plays on seed *i* × 7919 + Seed; same seed and data, same result), `Nightmare`, `Talent Steps` (the
  first N steps of the talent DRAW path owned; 0 = a new player), `Run On Play`, `Frame Budget Ms`.
- **Retune loop**: stay in Play mode, edit a chapter, `Enemies.asset` or `Rules.asset` in the Inspector, press
  **RUN**. Table edits stay after Play (they are ScriptableObjects) and every batch rebuilds `GameData`, so it
  reads them. Changes on the `BotLab` component itself are lost when Play stops, as with any component.
- **One run** = what the EditMode suite and Auto Play do: prep (tidy, take the shelf, tidy, FIGHT), a tidy every
  `GreedyBot.BagEvery` steps, the reward pick, ticks of `GreedyBot.Step` until Over (400000 steps at most).
- **The scene**: `Meta` holds the meta managers wired as on the UI root, on an in-memory save (`BotLab.Awake`, at
  execution order -100, before `EquipmentManager.Awake` reads it; nothing reaches PlayerPrefs). Its `UIManager`
  is disabled: it only hands the managers to the run. `Game` is the run as in Gameplay.unity (`RunManager`, `Battle`
  with its systems, `Belly`, pool layers) with no view; one `RunManager` plays every run (`Init` with the run's
  seed, then `NewRun`). The camera draws nothing; the overlay canvas is the picture. Not in Build Settings.
- Speed: 80 runs of a chapter take about 8-15 s; a chapter the bot loses early is faster.
- `GreedyBot` lives in `Scripts/Bot/` (runtime) for this; the suite and `MimicAutoPlay` use it from there.

## The belly on screen is not the logic's

Since 2026-11-03 the belly and the tray are drawn where the screen has room (`BellyFrame`, see
[belly-and-input.md](belly-and-input.md) "Size"), not at `Rules.Layout`'s numbers. The logic still uses those, the
demo's: the belly's edge `Layout.BellyX0` (96) for the foes' lanes (`Enemy.Tx`), the volley and enemy-shot spans,
and where a shot leaves the mouth (`BattleManager.ItemCenter`), so a run plays the same on every screen. No view
reads `BattleManager` for a belly position. `Layout.CellMax` (not in the demo) is the views' alone.

## Rules that are easy to break

- ⚠️ **JS `Math.round` is not `Math.Round`.** Halves go up in JS and to even in C#. Use `JsMath.Round`
  anywhere the demo rounds (HP, damage, rewards), or the economy drifts.
- ⚠️ **Lists are iterated by index, and things appended mid-loop are visited**, exactly like the demo's
  `for…of` over a live array: summons spawned by a foe's skill act in the same step.
- ⚠️ **A dead foe goes back to the pool only when the field is cleared.** Foes, shots, fire pools and floor loot
  are prefabs pooled by their manager. Shots and hexes keep references to foes (`Target`, `Caster`), so
  `EnemyManager.Bury` only hides a dead foe; `Recycle` (a wave or a run starting) returns them. Never hand a
  dead foe back sooner, or it comes back as a live foe under an old reference.
- `Feedback` is drained by the view: read `Count` / `this[i]`, then `Clear()` once a frame. With
  `Enabled = false` (balance runs) it records nothing.
- Logic never builds a string, colour or sprite. A new floating text = a `FloatKind`; a new colour = a `Tint`.

## Parity with the demo

**Retired 2026-10-29** with the restructure (the logic no longer compiles outside Unity). It ran whole runs
with the demo's greedy/lazy bot (`tools/mimic/SimParity`, `parity_table.py`, both in git before that date)
and put each row of the SPEC.md balance table next to `node mimic-gobble-fpv/tools/sim.js`. The last
result (JS 80 runs per row, C# 400):

| Row | Win JS | Win C# | Coins/run JS | C# |
|---|---|---|---|---|
| ch1 normal, talents 0 | 66% | 71% | 346 | 346 |
| ch2 normal, talents 0 | 25% | 32% | 304 | 342 |
| ch3 normal, talents 2 | 55% | 55% | 711 | 711 |
| ch4 normal, talents 5 | 55% | 55% | 1545 | 1484 |
| ch4 nightmare, talents 5 | 13% | 8% | 1095 | 949 |

All 11 rows were inside run-to-run noise (about ±10 points at 80 runs).
