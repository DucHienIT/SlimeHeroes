# Mimic Designer (Tools ▸ Mimic ▸ Designer)

One editor window for game design: the items and the roguelike layer of a run. It edits the tables
the game reads (found through `MimicDatabase`, not by path), so what it shows is what a run plays.
Code: `Assets/_Mimic/Scripts/Editor/Designer/`.

| Mode | Tab | What it is for |
|---|---|---|
| **Items** | Design | One item: identity, shape, act, passive, belly extras, spit, **numbers per star** (each number at ★1-★5, typed by hand or from the formula), the star 4 / 5 evolutions. On the right: icon and belly picture, numbers per star, where players get it, its problems, **Give ★1-★5** in Play mode |
| | Balance | Every item side by side: cooldown, damage, DPS at ★1 / ★3 / ★5, best DPS (× foes hit), DPS per cell, heal / shield per second, buff, armor, spit, evolution names. Sort by header, double-click to edit |
| | Drops | For a chapter: each item's odds on a new-item reward card after each wave, and what each foe of a chosen wave drops |
| **Roguelike** | Mutations | The draft cards between waves: name, description (with one written from the numbers), max levels, the first chapter, the HP rule, the `Rules > MutVal` numbers behind each, the effect per level, how often it shows up, **Apply one level** in Play mode |
| | Rewards & loot | `Rules > Reward / Loot`: cards and item cards, owned-copy chance and star cap, star 2 / 3 chances, rarity weights, drops per wave (bands) and boss drops, plus belly growth and heal between waves. Each block has its per-wave table next to it |
| | Start kit | `Rules > Mimic`: a 6 × 4 belly you click (open cells, growth order, moving the starting items), max HP, tray size, starting belly and tray items. A chapter may start with its own kit instead on Normal (`Chapter_*.asset ▸ OwnKit / Starter / StarterTray`, in the Inspector; chapter 1 does, sim.md; every Nightmare starts with this one); a rename or a delete of an item follows it there too. **Chapter gifts**: the item every run of each chapter is given, one per round (I the chapter, II its first loop, ...; past the end the list starts over; `Chapter_*.asset ▸ Gifts`, sim.md "A chapter's gift"); the first time an item is given it is introduced (NEW ITEM!), then it comes in silently |
| **Check** | | Every problem of every table, errors first, grouped by where it is fixed, with **Open** and a **Fix** button where the fix is obvious |

## What it writes

- **Items.asset**; **Mutations.asset**; **Rules.asset** (`MutVal`, `Reward`, `Loot`, `Mimic` and
  `Combat.WaveHealFrac`).
- On an item **rename** or **delete**, also `Enemies.asset` (loot lists) and `Rules.Mimic.Starter / StarterTray`, so
  no id is left dangling.
- Nothing else. Art, icons, `BellyArt` and `MimicPalette` are read only (see *A new item's art*).

An item's **Colour** is read only: it is the item's background in game, the colour of its **type** (`ItemDef.Type`;
`MimicPalette.ItemType`), which the belly block and the info card are drawn in (see [belly-and-input.md](belly-and-input.md)).
The shape grid, the rotations and the start kit draw the item in it too. Since 2026-12-15 (the user's calls: the item set
of [belly-and-input.md](belly-and-input.md), "The item set") the **Role** row picks one of six: Warrior, Ranger, Mage,
Guardian, Healer, Treasure (the old tags Melee, Ranged, Magic, Defense, Boost, Explosion, Heal, Holy, Resource are gone).
The role gives the colour, resonance with touching items of the same role, a Healer's holy hits and a Treasure
passive's growth with Super Boost; the status an item leaves (burn, chill, shock, poison, daze, strip armor) is its
act's **on hit**, set by hand. The block is `block_<role>_<footprint>` in `Art/item_sprites.json`
(`tools/mimic/items_art/blocks.py` makes it and points the item at it); the window flags a block of another role under
Colour and in Check. Check warns about an item with coins that is not Treasure, with no role or with more than one.
The info card shows the role as a pill in its colour.

Every edit goes through `Undo` (`x = Float(label, x)` records `_target`, the asset the section edits, only when the
value changes; a rename or delete records every asset it touches as one step). **Save** (toolbar) or Ctrl+S writes
them; Save asks first while the Check tab has errors. A range a field enforces (`IntIn`, `PercentUpTo1`) is applied
only when the designer changes the value, so an out-of-range value already in the data is shown, flagged by Check,
and never rewritten behind the designer's back.

## Mutations are code

A mutation's effect lives in code under its `MutationId` (`RunManager.ParseMutation` throws on an id it does not
know). So the window can tune their text, levels, grade and numbers, but **New** only offers ids the code has and
the table does not: today every id is in the table, so New is disabled. A new effect needs code first, then a row
in `MutationInfos` (`RunDesignInfo.cs`), which say what each id does, which numbers it reads, its effect per level and a description
written from the numbers. Keep them in step with the code they describe:

| Mutation | Numbers (`Rules > MutVal`) | Code |
|---|---|---|
| grow | GrowCells | `RunManager.ApplyMutation`, `Bag.Grow` (not offered once the belly is full) |
| hide | HideHp | `RunManager.ApplyMutation` |
| nap | - | `RunManager.ApplyMutation` (full heal; the row's Offered at HP keeps it for hurt Mimics) |
| gut | Gut | `ItemFiring.Tick` |
| greed | Greed | `Bag.BuffValue` (requires a positive Treasure buff in the belly) |
| shark | SharkDmg, SharkRange | `ItemFiring.ItemDamage / Bite` (the War Hammer, `ItemFiring.FistId`; "Gel Hammer") |
| burp | BurpCd, BurpDmg, BurpReach | `ItemFiring.TickBurp` |
| owl | Owl | `HexManager` reduces item stun and sickness duration by Owl seconds per level |
| thorns | Thorns | `DamageSystem.HurtMimic` |
| magnet | Magnet | `LootManager.Roll` (a star more, up to Loot `MagnetMaxStar`; never more drops) |
| critrate | CritRate | `RunManager.CritChance`, `DamageSystem.Hit` (the only crit chance there is) |
| critdmg | CritDmg | `RunManager.CritMul`, `DamageSystem.Hit` (on top of Combat `CritBase` x2; not offered while nothing can crit: no crit chance and no Lucky Clover held) |

Acid Spit, Second Stomach and Leftovers (acid, tongue, chew) went with the spit and the loot tray on 2026-12-15: no row,
no `MutationInfo` (the `MutationId` enum keeps them for old saves).

The Check tab warns when a mutation's description no longer names one of its numbers (after a retune) and offers
the written one; the reach of Fire Breath is left out of that rule on purpose.

## Writing the texts

Players read these on a phone mid-run, so every description is one short, plain line (80 letters at most, Check
warns past that):

- Say what it does for the player, the number up front: "Take 4% less damage", "Spat items deal +50% damage."
  No story lead-in (the name and icon carry it), no ALL CAPS, "enemy" not "foe", "you" for the Mimic.
- Items and mutations are sentences with a full stop.
- A star 4 / 5 evolution's text **stands alone**: the info card and the reward card show it instead of the item's
  own, so never "As above" or "Its aura also...".
- Auras: "next to it" is the 4 touching cells, "in the 8 cells around it" adds the diagonals. Damage auras "hit
  harder", speed auras "charge faster".
- Item statuses are "stone" and "plague" (the Bestiary's words); "cures" clears both, "immune" is a ward.
- Foe statuses in plain words: burn, chill (3 in a row freeze), shock, poison, daze, strip armor. "Undead stay down"
  for a Healer that hits.
- Leave out a number that grows with stars (a buff, armor, lightning jumps): the info card shows it.

## The numbers follow the sim

- **Items** (`ItemStats`): damage × `Star.Power[star]`, buff × `Star.Buff[star]`, armor × star, coins a wave × 2 each
  star (1 / 2 / 4 / 8 / 16 for 1 at star 1; paid after each wave, see [sim.md](sim.md) "Resource items"), spit ×
  `Spit.StarMul[star]`, fireball radius × (1 + `Combat.FireballStarGrow` × (star − 1)), chain jumps = base +
  (star − 1) unless the evolution sets `Jumps` (99 = every foe); an evolution with an act replaces the item's act.
  All before mutations and the buffs of touching items. Each act type shows only the fields it reads
  (`ActInfo`); `Magic` is a label only.
- **Numbers per star** (its own section): every number above at ★1-★5 (`ItemStat`: cooldown, damage, range, radius,
  splash, spear width, jumps, heal / shield, the six on-hit numbers, passive buff, armor, spit damage and radius,
  booby blast, coins a wave). An unticked row shows the formula's numbers in grey; a ticked row is typed star by star
  (`ItemDef.PerStar`, one `StarValuesDef` a number, index = star − 1) and the game uses it as it is, no star power
  or multiplier on top; mutations, touching items and evolution effects still add theirs (a typed on-hit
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
  no item of that type (`RunManager.BoostsNothing`, 2026-11-12; foe drops too). Mutation cards
  are drawn evenly from the mutations still on offer (their **first chapter** reached: chapter 1 keeps to the plain
  ones, 2026-11-12; see [sim.md](sim.md)), so one shows up in about (cards − item cards) / (mutations on offer) of
  rewards; the preview gives it per chapter. **Item cards: 1** (one item + two mutations). They were 0
  for part of 2026-11-09 (the colours read as rarity), and the same day went back to 1 for balance: with mutations
  only and the smaller early drop bands the greedy bot won no chapter 1 run (see [sim.md](sim.md) "Chapter 1 at
  half HP"). An item card's colour is its star, on the same scale as a mutation card's level (see
  [ui.md](ui.md), the reward overlay).
- **Foe drops** (`LootManager`, during wave *w*, `Wave` = *w* − 1): how many is `WaveDropRange(w − 1)`, shared
  by the wave's foes (a boss's `BossDrops` out of it, normal foes by their `Drop` weight; see
  [sim.md](sim.md) "drops per wave"); Magnet never adds any. The run's last wave drops none (2026-12-09),
  whatever its band says. Each drop is the foe's own loot list weighted by
  `RarityWeight(rarity, w − 1)`, a boss counting rare and epic × 3; star 3 / 2 with `Star3Chance` / `Star2Chance(w − 1)`;
  a boss drops `BossDropStar(w − 1)`; then Magnet's chance of one star more, up to `MagnetMaxStar` (Floor drops
  section; the Check tab warns outside 2 to the max star).
- **Belly growth**: after every wave `GrowPerWave` cells (1 since 2026-12-03) open along `GrowOrder` (the Start kit grid shows each
  closed cell's place and the wave it opens after, before Big Belly and Belly Slot).

If one of those formulas changes in the code, change the window with it (`ItemStats`, `RunDesignInfo`,
`RewardOdds` / `FoeOdds`).

## Play mode

The game holds the assets' own rows, so a field edit is live in a running fight and is kept after Play (as any
ScriptableObject edit). A new or renamed item needs the id map rebuilt; the window calls `GameData.Index()`.
**Give** (items) works in Prep, Fight and Reward for an item with its icon and belly art. **Apply one level**
(mutations) calls `RunManager.ApplyMutation` by reflection.

## Check: what is an error

Errors break the game:
- **Items**: no or duplicate id, empty or split shape, a shape that does not fit the belly, rarity or chapter out of
  range, an active item with no cooldown, an evolution outside stars 4-5, a non-ASCII letter, **no icon or belly
  art** (`ItemArt.Set` on the Items page and `ItemView.Bind` in the belly throw on it), belly art baked for another
  shape, an unknown id in a loot list, a chapter with no item for its reward cards, a missing `hammer` (the code names it:
  `ItemFiring.FistId`).
- **Mutations**: an id the code does not know, a duplicate, no name, Max below 1, a value per level of 0,
  a mutation's first chapter that does not exist.
- **Rewards & loot**: no cards, more item cards than cards, a chance above 100%, a boss drop star out of range, a core item not in the table, starting + core items that fill every kind per run (warning).
- **Start kit**: a belly cell outside the belly or listed twice, no open cell, a starting item that is unknown, on
  a closed cell or on another one, more open tray columns than columns; a chapter's own kit the same way; a
  chapter gift that is unknown (error) or on chapter 1's first round, which never gives one (warning).

A typed cooldown of 0 is an error too. Warnings are design smells: missing descriptions or icons, a passive that
buffs nobody, a typed damage, heal, buff or spit that is 0 or falls from one star to the next, a typed row with not
one number a star (**Fit**) or that no star reads (**Remove**), levels that can never be used (Big Belly past the
closed cells, Second Stomach past the closed tray columns), chances that reach 100%, a mutation the code has but no
card offers.

## A new item's art

The tool can not draw art. Since 2026-12-15 the items are drawn with the gpt-image skill (preset `items_v11`, the
user's pick) and fitted into the game by `tools/mimic/items_art/items_v11.py` (see [art-and-audio.md](art-and-audio.md),
"Item art"). For a new item:

1. Give it a row in `ITEMS` of `items_v11.py` (its footprint word and what to draw at star 1 and at the top star) and a
   row in `Art/item_sprites.json` (its id, shape and turn; copy an item of the same shape).
2. Copy the four art files of an item with the same shape under the new id (`Art/Items/item_<id>_art.png`,
   `Items/Max/item_<id>_max_art.png`, `Icons/item_<id>.png`, `Icons/item_<id>_max.png`, each with its `.meta` and a new
   GUID), then `gen1 <id>`, `gen5 <id>`, look at the drafts, `install <id>`.
3. `python tools/mimic/items_art/blocks.py` (its type's block).
4. In Unity: **Tools ▸ Mimic ▸ Build Catalogs** (icon) and **Art Tables ▸ Refresh Belly Art**, then **Reload** in the
   window.

A new item starts as Starter rarity so nothing hands it out before its art exists. A changed shape needs new art and
a new block (*belly art is drawn for shape_X*). A renamed id keeps its old art files: rename them with it.

## Files

| File | Holds |
|---|---|
| `MimicDesignerWindow.cs` | the window: modes, toolbar, Save, undo (`Record` / `Edit` on `_target`), the shared list, field helpers and styles |
| `MimicDesignerWindow.Items.cs` | Items ▸ Design: the item list and its edits (new, duplicate, delete, move, rename), the item editor and preview, Give |
| `MimicDesignerWindow.ItemTables.cs` | Items ▸ Balance and Drops |
| `MimicDesignerWindow.Roguelike.cs` | Roguelike ▸ Mutations, Rewards & loot, Start kit |
| `MimicDesignerWindow.Check.cs` | the Check mode |
| `DesignData.cs` | the assets (through `MimicDatabase`), art lookups, palette rows, item references, rename / delete |
| `ItemStats.cs` | item numbers per star, footprint keys (the bake's `shapeKey` / `canonOf`) |
| `ItemDesignFields.cs` | what each act type reads (`ActInfo`) and the evolution effects (`EvoFxFields`) |
| `RunDesignInfo.cs` | what each mutation id does (`MutationInfos`), number formatting |
| `ItemChecks.cs`, `RunChecks.cs` | the Check rules (items; mutations, rewards, start kit) |
