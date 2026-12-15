# Mimic Designer (Tools ▸ Mimic ▸ Designer)

One editor window for game design: the items, the roguelike layer of a run, and the talents. It edits the tables
the game reads (found through `MimicDatabase`, not by path), so what it shows is what a run plays.
Code: `Assets/_Mimic/Scripts/Editor/Designer/`.

| Mode | Tab | What it is for |
|---|---|---|
| **Items** | Design | One item: identity, shape, act, passive, belly extras, spit, **numbers per star** (each number at ★1-★5, typed by hand or from the formula), the star 4 / 5 evolutions. On the right: icon and belly picture, numbers per star, where players get it, its problems, **Give ★1-★5** in Play mode |
| | Balance | Every item side by side: cooldown, damage, DPS at ★1 / ★3 / ★5, best DPS (× foes hit), DPS per cell, heal / shield per second, buff, armor, spit, evolution names. Sort by header, double-click to edit |
| | Drops | For a chapter: each item's odds on a new-item reward card after each wave, and what each foe of a chosen wave drops |
| **Roguelike** | Mutations | The draft cards between waves: name, description (with one written from the numbers), max levels, the first chapter, the HP rule, the `Rules > MutVal` numbers behind each, the effect per level, how often it shows up, **Apply one level** in Play mode |
| | Rewards & loot | `Rules > Reward / Loot`: cards and item cards, rerolls for a video a run (`AdRerolls`), GET ALL for a video from chapter n (`AdTakeAllFrom`, 0 = never) and how many times a run (`AdTakeAlls`), owned-copy chance and star cap, star 2 / 3 chances, rarity weights, drops per wave (bands) and boss drops, plus belly growth and heal between waves. Each block has its per-wave table next to it |
| | Start kit | `Rules > Mimic`: a 6 × 4 belly you click (open cells, growth order, moving the starting items), max HP, tray size, starting belly and tray items. A chapter may start with its own kit instead on Normal (`Chapter_*.asset ▸ OwnKit / Starter / StarterTray`, in the Inspector; chapter 1 does, sim.md; every Nightmare starts with this one); a rename or a delete of an item follows it there too. **Chapter gifts**: the item every run of each chapter is given, one per round (I the chapter, II its first loop, ...; past the end the list starts over; `Chapter_*.asset ▸ Gifts`, sim.md "A chapter's gift"); the first time an item is given it is introduced (NEW ITEM!), then it comes in silently |
| **Talents** | Talents | The talent cards: name, `{v}` description (`{s}` for a plural: "{v} free item{s}"), grade, value per level, max level, percent; per level the card text, the draw that gives it, its price and the coins spent by then |
| | Draw path & economy | The DRAW order (move a step, rebuild level by level, fix counts), the price (`Meta.TalentCostBase / Step`), coin income per chapter clear (and the chapter the game-over x2 starts at, `Meta.DoubleFromChapter`) and how many clears the whole path costs |
| **Check** | | Every problem of every table, errors first, grouped by where it is fixed, with **Open** and a **Fix** button where the fix is obvious |

## What it writes

- **Items.asset**; **Mutations.asset**; **Talents.asset** (rows and the draw path); **Rules.asset** (`MutVal`,
  `Reward`, `Loot`, `Mimic`, `Meta` and `Combat.WaveHealFrac`).
- On an item **rename** or **delete**, also `Enemies.asset` (loot lists) and `Rules.Mimic.Starter / StarterTray`, so
  no id is left dangling. Deleting a talent also removes its draw steps.
- Nothing else. Art, icons, `BellyArt` and `MimicPalette` are read only (see *A new item's art*).

An item's **Colour** is read only: it is the item's background in game, the colour of its **type** (its first tag,
`ItemDef.Type`; `MimicPalette.ItemType`), which the belly block and the info card are drawn in (see
[belly-and-input.md](belly-and-input.md)). The shape grid, the rotations and the start kit draw the item in it too.
A GD changes an item's colour by its first tag. The block is baked from the demo's `config.js` tags: a first tag
changed here alone recolours the card, not the block, until `config.js` (or `PORT_TILE` in `item_art.js`) gets it
too and `items` is re-baked. The window reads the baked block's type from `Art/item_sprites.json`
(`block_<type>_<footprint>`) and flags the mismatch under Colour and in Check. (Until 2026-11-11 the item also had a
Designer-only colour, `ItemDef.Hue`; it was dropped because it showed a colour the game never drew.)
The **Tags** are the GD's item types (the tag sheet, 2026-11-06), in this order: Melee, Ranged, Magic, Defense,
Boost, Explosion, Heal, Holy, Resource (Boost was the sheet's Resource until 2026-11-09, the user's call: its two items,
the War Crown and the Golden Pocket Watch, boost every item next to them and are no resource; since 2026-11-11 every
item that buffs its neighbours is Boost, the Bullseye, the Anvil and the Spellbook too). Resource came back on
2026-11-19 for the items that make coins (the Coin Pouch; a leather-brown block, not gold, which would hide the star
row); Check warns about an item with coins and no Resource tag. The info card shows every
tag as a pill in its colour (see [belly-and-input.md](belly-and-input.md)); Boost passives grow with the Super Boost
mutation.

Every edit goes through `Undo` (`x = Float(label, x)` records `_target`, the asset the section edits, only when the
value changes; a rename or delete records every asset it touches as one step). **Save** (toolbar) or Ctrl+S writes
them; Save asks first while the Check tab has errors. A range a field enforces (`IntIn`, `PercentUpTo1`) is applied
only when the designer changes the value, so an out-of-range value already in the data is shown, flagged by Check,
and never rewritten behind the designer's back.

## Mutations and talents are code

A mutation's effect lives in code under its `MutationId` (`RunManager.ParseMutation` throws on an id it does not
know); a talent's lives in `TalentEffects.Set` (an unknown id does nothing). So the window can tune their text,
levels, grade and numbers, but **New** only offers ids the code has and the table does not: today every id is in
the tables, so New is disabled. A new effect needs code first, then a row in `MutationInfos` / `TalentInfos`
(`RunDesignInfo.cs`), which say what each id does, which numbers it reads, its effect per level and a description
written from the numbers. Keep them in step with the code they describe:

| Mutation | Numbers (`Rules > MutVal`) | Code |
|---|---|---|
| grow | GrowCells | `RunManager.ApplyMutation`, `Bag.Grow` (not offered once the belly is full) |
| hide | HideHp | `RunManager.ApplyMutation` |
| nap | - | `RunManager.ApplyMutation` (full heal; the row's Offered at HP keeps it for hurt Mimics) |
| acid | Acid | `ProjectileManager.Spit`, `DragView` |
| gut | Gut | `ItemFiring.Tick` |
| greed | Greed | `Bag.Recompute` (Boost-tagged passives) |
| tongue | - | `TrayGrid.Open` (not offered once the tray is full) |
| shark | SharkDmg, SharkRange | `ItemFiring.ItemDamage / Bite` |
| burp | BurpCd, BurpDmg, BurpReach | `ItemFiring.TickBurp` |
| owl | Owl | `HexManager` |
| thorns | Thorns | `DamageSystem.HurtMimic` |
| chew | Chew | `RunManager.Spit` |
| magnet | Magnet | `LootManager.Roll` (a star more, up to Loot `MagnetMaxStar`; never more drops) |
| critrate | CritRate | `RunManager.CritChance`, `DamageSystem.Hit` (adds to the talent and the Equipment) |
| critdmg | CritDmg | `RunManager.CritMul`, `DamageSystem.Hit` (on top of Combat `CritBase` x2; not offered while nothing can crit) |

The Check tab warns when a mutation's description no longer names one of its numbers (after a retune) and offers
the written one; the reach of Fire Breath is left out of that rule on purpose.

## Writing the texts

Players read these on a phone mid-run, so every description is one short, plain line (80 letters at most, Check
warns past that):

- Say what it does for the player, the number up front: "Take 4% less damage", "Spat items deal +50% damage."
  No story lead-in (the name and icon carry it), no ALL CAPS, "enemy" not "foe", "you" for the Mimic.
- Items and mutations are sentences with a full stop; talents are a bare line without one.
- A star 4 / 5 evolution's text **stands alone**: the info card and the reward card show it instead of the item's
  own, so never "As above" or "Its aura also...".
- Auras: "next to it" is the 4 touching cells, "in the 8 cells around it" adds the diagonals. Damage auras "hit
  harder", speed auras "charge faster".
- Item statuses are "stone" and "plague" (the Bestiary's words); "cures" clears both, "immune" is a ward.
- Leave out a number that grows with stars (a buff, armor, lightning jumps): the info card shows it.

## The numbers follow the sim

- **Items** (`ItemStats`): damage × `Star.Power[star]`, buff × `Star.Buff[star]`, armor × star, coins a wave × 2 each
  star (1 / 2 / 4 / 8 / 16 for 1 at star 1; paid after each wave, see [sim.md](sim.md) "Resource items"), spit ×
  `Spit.StarMul[star]`, fireball radius × (1 + `Combat.FireballStarGrow` × (star − 1)), chain jumps = base +
  (star − 1) unless the evolution sets `Jumps` (99 = every foe); an evolution with an act replaces the item's act.
  All before talents, mutations and the buffs of touching items. Each act type shows only the fields it reads
  (`ActInfo`); `Magic` is a label only.
- **Numbers per star** (its own section): every number above at ★1-★5 (`ItemStat`: cooldown, damage, range, radius,
  splash, spear width, jumps, heal / shield, the six on-hit numbers, passive buff, armor, spit damage and radius,
  booby blast, coins a wave). An unticked row shows the formula's numbers in grey; a ticked row is typed star by star
  (`ItemDef.PerStar`, one `StarValuesDef` a number, index = star − 1) and the game uses it as it is, no star power
  or multiplier on top; talents, mutations, touching items and evolution effects still add theirs (a typed on-hit
  number replaces the act's own, then grants and the evolution overlay it as before). `ItemDef.At(stat, star)` is the
  one place a number is read: `ItemFiring`, `Bag`, `ProjectileManager`, `EnemyManager` (booby trap), `DragView`,
  the info card, the collection dialog and `ItemStats` all ask it. Ticking fills the row from the formula, so nothing
  moves until a number is changed; the field it replaces then shows the typed numbers. Unticking writes star 1 back
  into the item's field and an evolution's star into its own act (number / power, radius / growth, jumps − stars),
  and the other stars follow the formula again. Rows show for numbers the item reads and that are not 0 (or are
  always shown for its kind); **Type another number per star** adds the rest. The fireball still aims at crowds by
  its act's R unless the radius is typed.
- **Reward cards** (`RunManager.RollReward`, which runs after `Wave++`, so after wave *w* `Wave` = *w*): there is no
  reward after the last wave; a card is an owned copy with `OwnedChance`, of the best star owned at or under
  `OwnedStarCap(w)` and at that star, so it always has a twin (bug 54, 2026-11-12: the best star was lowered to the
  cap, and a MERGE card merged with nothing); with nothing owned under the cap the chance is skipped. Else
  an item with rarity > 0 unlocked by the chapter, weighted by `RarityWeight(rarity, w + 1)`, star 2 with
  `Star2Chance(w + 2)`; never a booster of one type (Spellbook, Bullseye, Anvil) while the belly and the tray hold
  no item of that type (`RunManager.BoostsNothing`, 2026-11-12; foe drops and the Gift talent too). Mutation cards
  are drawn evenly from the mutations still on offer (their **first chapter** reached: chapter 1 keeps to the plain
  ones, 2026-11-12; see [sim.md](sim.md)), so one shows up in about (cards − item cards) / (mutations on offer) of
  rewards; the preview gives it per chapter. **Item cards: 1** (one item + two mutations). They were 0
  for part of 2026-11-09 (the colours read as rarity), and the same day went back to 1 for balance: with mutations
  only and the smaller early drop bands the greedy bot won no chapter 1 run (see [sim.md](sim.md) "Chapter 1 at
  half HP"). An item card's colour is its star, on the same scale as a mutation card's level (see
  [ui.md](ui.md), the reward overlay).
- **Foe drops** (`LootManager`, during wave *w*, `Wave` = *w* − 1): how many is `WaveDropRange(w − 1)`, shared
  by the wave's foes (a boss's `BossDrops` out of it, normal foes by their `Drop` weight; see
  [sim.md](sim.md) "drops per wave"); Magnet never adds any. The run's last wave drops none (its win's Equipment
  comes out instead, 2026-12-09), whatever its band says. Each drop is the foe's own loot list weighted by
  `RarityWeight(rarity, w − 1)`, a boss counting rare and epic × 3; star 3 / 2 with `Star3Chance` / `Star2Chance(w − 1)`;
  a boss drops `BossDropStar(w − 1)`; then Magnet's chance of one star more, up to `MagnetMaxStar` (Floor drops
  section; the Check tab warns outside 2 to the max star).
- **Belly growth**: after every wave `GrowPerWave` cells (1 since 2026-12-03) open along `GrowOrder` (the Start kit grid shows each
  closed cell's place and the wave it opens after, before Big Belly and Belly Slot).
- **Talent draws** (`TalentManager.NextDraw`): step *k* (from 0) costs `TalentCostBase + TalentCostStep × k`,
  whatever it gives; a talent listed fewer times than its Max can never be maxed (error), more times are skipped
  (warning). **Coin income** (`ChapterManager.WaveReward / WinReward`): wave *n* pays (`WaveCoins(n)` + boss bonus)
  × chapter reward (× `HardMul` in Nightmare), a win pays `WinCoins` × the same; chests, level-ups and Gold Rush
  are left out.

If one of those formulas changes in the code, change the window with it (`ItemStats`, `RunDesignInfo`,
`RewardOdds` / `FoeOdds`, `ClearCoins`).

## Play mode

The game holds the assets' own rows, so a field edit is live in a running fight and is kept after Play (as any
ScriptableObject edit). A new or renamed item needs the id map rebuilt; the window calls `GameData.Index()`.
**Give** (items) works in Prep, Fight and Reward for an item with its icon and belly art. **Apply one level**
(mutations) calls `RunManager.ApplyMutation` by reflection. Talents are taken when a run starts or a saved run is
continued: set levels with Tools ▸ Mimic ▸ Cheats, then start or continue a run.

## Check: what is an error

Errors break the game:
- **Items**: no or duplicate id, empty or split shape, a shape that does not fit the belly, rarity or chapter out of
  range, an active item with no cooldown, an evolution outside stars 4-5, a non-ASCII letter, **no icon or belly
  art** (`ItemArt.Set` on the Items page and `ItemView.Bind` in the belly throw on it), belly art baked for another
  shape, an unknown id in a loot list, a chapter with no item for its reward cards, a missing `fang` or `bomb`
  (the code names both).
- **Mutations / talents**: an id the code does not know, a duplicate, no name, Max below 1, a value per level of 0,
  a mutation's first chapter that does not exist.
- **Rewards & loot**: no cards, more item cards than cards, a chance above 100%, a boss drop star out of range, a core item not in the table, starting + core items that fill every kind per run (warning).
- **Start kit**: a belly cell outside the belly or listed twice, no open cell, a starting item that is unknown, on
  a closed cell or on another one, more open tray columns than columns; a chapter's own kit the same way; a
  chapter gift that is unknown (error) or on chapter 1's first round, which never gives one (warning).
- **Draw path**: an unknown talent on it, a talent listed fewer times than its levels.

A typed cooldown of 0 is an error too. Warnings are design smells: missing descriptions or icons, a passive that
buffs nobody, a typed damage, heal, buff or spit that is 0 or falls from one star to the next, a typed row with not
one number a star (**Fit**) or that no star reads (**Remove**), a talent whose Percent does
not match how the code reads it, levels that can never be used (tray or cell talents past the room there is, Long
Tongue past the closed tray columns), chances that reach 100%, a mutation the code has but no card offers.

## A new item's art

The tool can not draw art. Every item sprite is baked from the demo ([art-and-audio.md](art-and-audio.md)), and
the bake reads the demo's `CFG.ITEMS`, not the Unity tables. For a new item:

1. Add it to `mimic-gobble-fpv/js/config.js` `ITEMS` (id, shape, tags; the first tag picks the block colour) and
   give it a drawing in `ITEM_ART` (`tools/mimic/bake/item_art.js`), or the bake fails.
2. `node tools/mimic/bake/bake.js items`, then `node tools/mimic/bake/bake.js icons`.
3. In Unity: **Tools ▸ Mimic ▸ Build Catalogs** (icon) and **Art Tables ▸ Refresh Belly Art**, then **Reload**
   in the window.

A new item starts as Starter rarity so nothing hands it out before its art exists. A changed shape needs step 2
again (*belly art is baked for shape_X*). A renamed id keeps its old art files: re-bake under the new id.

## Files

| File | Holds |
|---|---|
| `MimicDesignerWindow.cs` | the window: modes, toolbar, Save, undo (`Record` / `Edit` on `_target`), the shared list, field helpers and styles |
| `MimicDesignerWindow.Items.cs` | Items ▸ Design: the item list and its edits (new, duplicate, delete, move, rename), the item editor and preview, Give |
| `MimicDesignerWindow.ItemTables.cs` | Items ▸ Balance and Drops |
| `MimicDesignerWindow.Roguelike.cs` | Roguelike ▸ Mutations, Rewards & loot, Start kit |
| `MimicDesignerWindow.Talents.cs` | Talents ▸ Talents, Draw path & economy |
| `MimicDesignerWindow.Check.cs` | the Check mode |
| `DesignData.cs` | the assets (through `MimicDatabase`), art lookups, palette rows, item references, rename / delete |
| `ItemStats.cs` | item numbers per star, footprint keys (the bake's `shapeKey` / `canonOf`) |
| `ItemDesignFields.cs` | what each act type reads (`ActInfo`) and the evolution effects (`EvoFxFields`) |
| `RunDesignInfo.cs` | what each mutation and talent id does (`MutationInfos`, `TalentInfos`), number formatting |
| `ItemChecks.cs`, `RunChecks.cs` | the Check rules (items; mutations, rewards, start kit, talents, draw path) |
