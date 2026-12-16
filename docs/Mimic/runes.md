# Runes

The Rune tab (2026-12-15, the user's calls, in the tab bar slot Equipment had): runes are bought with coins, three of a
kind and tier fuse into one of the next tier, and the runes in the open slots make every run a little stronger. Coins
also buy the skill tree's nodes ([skill-tree.md](skill-tree.md)); their shares add to the runes' in a run.

## Where things are

| | |
|---|---|
| Numbers | `Assets/_Mimic/Data/Runes.asset` (`RuneTableAsset`): the kinds of rune and their values per tier, the unlock chapter, the gift, the slot levels, the fuse count, the price, the buy tier weights |
| Logic | `Scripts/Meta/RuneManager.cs` on the UI root (`UIManager._runes`): unlock, bag, buy, fuse, slots, `Bonus()`; `Meta/RuneBonus.cs`: what a run gets |
| Save | `MetaSave.Runes` (bag counts by `"id:tier"`), `RuneSlots` (one key per slot, `""` empty), `RunesBought`, `RunesShown`; `RunSave.Runes` (the run's bonus) |
| Page | `UIRoot/Menu/Frame/Pages/RunePage` (`RunePage`, `RuneSlot`, `RuneCell`); the popup `UIRoot/Dialogs/Rune` (`RuneDialog`) |
| Art | `Art/Runes/`: `runestone_1..6` (a stone per tier) and `rune_{id}` (a white glyph per kind), drawn together by `RuneIcon`; the glyph's tint per tier is `MimicPalette._runeTiers`. Listed in `UiArt` (`RuneStone`, `RuneGlyph`) by Tools ▸ Mimic ▸ Art Tables ▸ Refresh UiArt |
| Tests | `RuneTests` (EditMode) |

## The rules

- **Kinds and tiers.** Eight kinds, each raising one `RuneStat`, at six tiers: grey, blue, green, orange, red, purple
  (Tier 1 to 6; 0-based in code and saves). Values are shares (0.05 = +5%), one per tier, rising.

  | Id | Name | Gives | Tier 1 → 6 |
  |---|---|---|---|
  | `power` | Power Rune | item damage | 4 8 13 19 26 35 % |
  | `life` | Life Rune | max HP | 5 10 16 23 31 40 % |
  | `luck` | Luck Rune | crit chance | 2 4 6 9 12 16 % |
  | `fury` | Fury Rune | crit damage (added to `CritBase` x2) | 10 20 35 50 70 100 % |
  | `haste` | Haste Rune | items charge faster | 3 6 10 14 19 25 % |
  | `guard` | Guard Rune | less damage taken | 3 6 9 13 17 22 % |
  | `gold` | Gold Rune | coins from the run's waves and win | 5 10 16 23 31 40 % |
  | `wisdom` | Wisdom Rune | XP from the run's waves and win | 5 10 16 23 31 40 % |

  These are my first numbers, not the GD's: tune them in `Runes.asset`. `RuneDef.Effect` is the popup's line, `{v}`
  standing for the value ("+{v} item damage").
- **Unlock.** The tab opens with the first win of chapter `OpenChapter` (2), either mode, or of any chapter after it
  (`RuneManager.Open`). Until then it shows its lock and a tap toasts "Rune opens after beating Chapter 2". Once open
  the menu plays its reveal (below); the tab stays locked until that lands (`RevealDue`).
- **Buy.** BUY takes `Price` coins: `BuyCost` 100 + `BuyStep` 10 per rune bought before, at most `BuyMax` 400
  (`RunesBought`). The rune is any kind, evenly, at a tier by `BuyTiers` (80 / 17 / 3 / 0 / 0 / 0). A short wallet
  toasts "Not enough coins" (the button stays green: it is live, the price turns red).
- **Fuse.** `FuseCount` (3) runes of one kind and tier make one of the next tier. The popup's FUSE does one; FUSE ALL
  does every fuse there is, lowest tier first, so a chain carries up in one press. Tier 6 never fuses.
- **Slots.** Six, opening with the account level (`SlotLevels` 1, 1, 5, 8, 12, 16: two to start with). A slot holds
  one rune, and only one rune of a kind is slotted: EQUIP puts the rune in the slot that holds its kind (that one goes
  back to the bag), else in the first free open slot; with none free it toasts "Every slot is full: remove a rune
  first". A slotted rune is out of the bag (its count does not include it). REMOVE puts it back. The Level popup
  lists the next slot to open ("Level 8: Rune Slot 4").
- **What a run gets** (`RuneManager.Bonus`): the runes in the open slots, summed per stat, taken as the run starts
  (`RunManager.NewRun`) and saved with it (`RunSave.Runes`), so a run continued after a relaunch plays with what it
  began with. A save from before the runes has none. Where each stat acts:

  | Stat | Where |
  |---|---|
  | Damage | `ItemFiring.OwnDamage`: every item hit, the info card too |
  | Health | `RunManager.Setup`: `MaxHp = Round(Mimic.Hp x (1 + Health))` |
  | CritChance, CritDamage | `RunManager.CritChance`, `CritMul`, before the mutations add theirs |
  | Haste | `ItemFiring`: added to Gut Growth's share in the charge time (`gut`) |
  | Armor | `DamageSystem.HurtMimic`: after the belly's armor, `x (1 - Armor)`, capped at 90% off |
  | Coins, Xp | `RunManager.Boost`: the wave and win rewards, before `Earn` (the shelf sales and the Coin Pouch are not boosted) |

  ⚠️ The Bot Lab has no `RuneManager` (`UIManager.Runes` null): its runs, and the balance numbers in
  [sim.md](sim.md), are without runes.
- **Gift.** The reveal landing gives one Tier 1 `GiftId` rune (`power`) to the bag (`RuneManager.MarkShown`), so the
  first visit has a rune to slot.

## The reveal

`MenuScreen.RevealRunes`: the tab's own icon pops up with "Rune unlocked!" and flies onto the tab (`FeatureReveal`, as
the Encyclopedia's); as it lands the tab opens (`RunesShown`) and the gift is given. It plays on any tab, after the
unlock news (`NextNews`), and **not while the first-run guide still has the Encyclopedia shut**
(`TutorialRuntime.EncyclopediaShut`): a second run that wins chapter 2 has both, and the guide's Encyclopedia reveal
goes first; when it lands, `RevealTab` asks `NextNews` again and the Rune reveal follows. `NewsWaiting` counts it, so
the guide waits for it too. Cut short (a run starts), it plays again next time.

## The page

Top to bottom (`RunePage`, the Encyclopedia page's ground and ribbons):

- **Rune Slots**: six `RuneSlot` tiles in 3 x 2 (150 px): a slotted rune with its value under it ("+8%"), an empty
  open slot (a "+"; a tap toasts "Tap a rune below to slot it"), or a lock with the level it opens at (a tap toasts
  "Opens at Level 8"). A slotted rune's tap opens the popup with REMOVE.
- **Your Runes N**: the bag, one `RuneCell` per kind and tier (112 px, 5 a row), best tier first, then the table's
  order; "x3" when more than one; a red "!" when it can fuse or beats the slotted rune of its kind. Empty: "Buy runes
  with coins". A rune just bought or fused pops.
- **FUSE ALL** (purple, only while some three can fuse) and **BUY** (green, coin + price), side by side over the tab bar
  (a row with a layout, so BUY centres alone).

The tab's red "!" (`RuneManager.HasNews`): something can fuse, a bag rune beats the slotted one of its kind, or a slot
is free and the bag holds a kind no slot has.

**The popup** (`RuneDialog`, the confirm popup's copy): the name (or "New Rune!" after BUY, "Fused!" after a fuse), the
tier in its glow colour, the rune (164 px), what it gives, what the next tier gives ("Top tier" at 6), then FUSE
(purple "Fuse 2/3", grey until there are three; a tap then toasts how many it takes) and EQUIP (green), or REMOVE (red)
for a slotted rune. A fuse shows the rune it made, in place.

## Art

Drawn with the gpt-image skill, preset `rune` (`.claude/gpt-image/presets/rune.json`, refs: the Rune tab icon
`Art/Ui/Skin/icon_tab_rune.png` and the slime concept's tab bar), drafts in `GPTImage/rune/`: the tier 1 stone first,
the other stones with it as a reference, one glyph (the sword), the other glyphs with it as a reference. A stone with
an "empty" face came back with a hole in it twice: ask for a "solid, fully opaque" face. The picked drafts were
trimmed and centred on 256-px canvases (stones 244 px across, glyphs 240) into `Art/Runes/`. `RuneIcon` lays the glyph
at 54% of the stone, tinted with the tier's glow (`#8FF4FF`, `#D9FBFF`, `#F3FFB0`, `#FFF2B0`, `#FFE38A`, `#FFD9FF`).
`TextureOverrides` ships `Runes/` as drawn (256 px: the popup shows them at 164).
