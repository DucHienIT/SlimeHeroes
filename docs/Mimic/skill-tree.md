# Skill Tree

The Skill Tree tab (2026-12-15, from the user's mockup `skill_tree_one_line.png`, in the tab bar slot the Talents had).
It is the old talents in a new shape: the thirteen talents the game had until that morning, with the same numbers, now
raised node by node on one line, for coins. The shape and the prices are the Horizon port's (`mimic_munch`,
`SkillTreeTable.ts`). The mockup was drawn in the old purple FantasyHero look; the page is built in the slime UI skin
(the user's ask: "thay UI mới của game vào"). Coins also buy runes ([runes.md](runes.md)).

## Where things are

| | |
|---|---|
| Numbers | `Assets/_Mimic/Data/SkillTree.asset` (`SkillTreeAsset`): the chapter that opens the tab (`OpenChapter` 1), the skills (`TreeSkillDef`: id, name, total's name, line, stat, per level, max) and the line, bottom to top (`SkillNodeDef`: skill, levels, cost). Its context menu **Rebuild Line** lays the line out again |
| Logic | `Scripts/Meta/SkillTreeManager.cs` on the UI root (`UIManager._skills`; `_chapters` for the tab's unlock): state of a node, unlock, levels, `Bonus()`, the tab's unlock and reveal; `Meta/SkillBonus.cs`: what a run gets |
| Save | `MetaSave.SkillNodes` (how many nodes are unlocked from the bottom: the line has one order, so a count is all it needs), `SkillTreeShown`; `RunSave.Skills` (the run's bonus) |
| Page | `UIRoot/Menu/Frame/Pages/SkillTreePage` (`SkillTreePage`, `SkillNodeView`) |
| Art | `Art/Skills/skill_{id}.png`, listed in `UiArt` (`Skill(id)`) by Tools ▸ Mimic ▸ Art Tables ▸ Refresh UiArt |
| Tests | `SkillTreeTests` (EditMode) |

(`SkillDef` / `SkillKind` are a foe's skills, not this: the tree's are `TreeSkillDef`.)

## The rules

- **The line.** 61 nodes. The first, at the bottom, is Belly Slot I. Then come ten blocks of six. Each block holds five
  common skills at 2 levels each, then one rare skill at 1 level. The commons are Damage, Max HP, Atk Speed, Defense
  and Gold Rush on even blocks, and Crit Chance, Dodge, Extra Star, Crit Damage and Lifesteal on odd blocks. The rares
  go in turn: Belly Slot, Start Item, Belly Slot, Belly Slot (Tray Column's until the loot tray went, 2026-12-15), and so on. Each skill's nodes add up to its Max (the
  test checks it). A node's name is its skill plus a numeral counting that skill's nodes from the bottom ("Damage II").
- **One at a time.** Each node is opened by the one under it: unlocked (`Done`), the next one (`Open`), or still shut
  (`Locked`). There is always exactly one node to buy.
- **Price.** `round((20 + 8 row + row² / 2) / 5) x 5` coins. The first node costs 20 and the top one 2,300, for 52,810
  in all, a little under the 62,160 that the old talent draws cost. Unlocking pays the price and raises the skill for
  good. A short wallet keeps UNLOCK lime with a red price; a tap toasts "Not enough coins".
- **The skills** (the old `Talents.asset`, by talent id):

  | Id | Node name | Per level | Max | Line on the card |
  |---|---|---|---|---|
  | `dmg` | Damage | +3% | 10 | Items deal +{v} damage |
  | `hp` | Max HP | +8 HP | 10 | +{v} max HP |
  | `spd` | Atk Speed | +2.5% | 10 | Items charge {v} faster |
  | `defense` | Defense | 2% | 10 | Take {v} less damage |
  | `purse` | Gold Rush | +6% | 10 | Earn {v} more coins |
  | `critrate` | Crit Chance | +1.5% | 10 | Items get +{v} crit chance |
  | `dodge` | Dodge | 1.5% | 10 | {v} chance to dodge attacks |
  | `magnet` | Extra Star | 1.5% | 10 | {v} chance for +1 star loot |
  | `critdmg` | Crit Damage | +10% | 10 | Crits deal +{v} damage |
  | `lifesteal` | Lifesteal | 0.5% | 10 | Heal {v} of the damage you deal |
  | `cells` | Belly Slot | +1 cell | 6 | Start with {v} extra belly cell{s} |
  | `gift` | Start Item | +1 item | 3 | Start with {v} free item{s} |

- **What a run gets** (`SkillTreeManager.Bonus`): every skill at its level, taken as the run starts and saved with it
  (`RunSave.Skills`), like the runes. A save from before the tree has none. Where each acts:

  | Stat | Where |
  |---|---|
  | Damage | `ItemFiring.OwnDamage`, added to the Power runes' share |
  | Health | `RunManager.Setup`: `MaxHp = Round((Mimic.Hp + Health) x (1 + Life runes))` |
  | Haste | `ItemFiring` (`gut`), added to Gut Growth and the Haste runes |
  | Defense | `DamageSystem.HurtMimic`: added to the Guard runes, `x (1 - share)`, at most 90% off |
  | Dodge | `DamageSystem.HurtMimic`: the hit misses ("Dodged"); rolled only with some, so a run without it draws the same numbers |
  | Lifesteal | `DamageSystem.Hit`: a share of every item hit heals, in whole points, never over max HP (`Leech`) |
  | CritChance, CritDamage | `RunManager.CritChance`, `CritMul` |
  | ExtraStar | `LootManager.Magnet`: the chance a drop comes one star up |
  | Coins | `RunManager.Boost`: the wave and win coins, added to the Gold runes |
  | BellyCells | `RunManager.Setup`: `Bag.Grow` after the start kit, in the order the belly grows |
  | TrayColumns | none since the loot tray went (2026-12-15): `SkillStat` keeps it so the later values keep their numbers; its two nodes are Belly Slot's (Max 6 -> 8) |
  | StartItems | `RunManager.Setup`: that many random rarity-1 items the run may bring in, on the shelf (into the tray until 2026-12-15) |

  ⚠️ The Bot Lab has no `SkillTreeManager`: its runs, and the balance numbers in [sim.md](sim.md), are without the tree.

## The unlock and the reveal

The tab opens with chapter 1's first win, either mode, or a win of any chapter after it (`SkillTree.asset`
`OpenChapter` 1, `SkillTreeManager.Open` through `ChapterManager.BeatenFrom`; the user's call, 2026-12-16: "done with
chapter 1, the Skill Tree"). For a new player that is the guided first run's win (chapter 1's first round is its
first 5 waves, sim.md). Until 2026-12-16 it opened with the Encyclopedia, after the second run. While locked, a tap
toasts "Skill Tree opens after beating Chapter 1". Once open, `MenuScreen.RevealSkills` plays this tab's reveal as the
menu opens ("Skill Tree unlocked!", the tab's icon flying onto it; it waits for nothing but the Nightmare news), and
the tab opens as it lands (`SkillTreeManager.MarkShown`). A save that already revealed it keeps it open
(`MetaSave.SkillTreeShown`). Cut short (a run starts), it plays again next time. The tab's "!" means the next node can
be paid for (`HasNews`).

Once it has landed the first-run guide's **Skill Tree lesson** plays (tutorial.md "Feature lessons"): the hand on the
tab ("Chapter 1 cleared! I knew you could do it. / Skills learned here stay with you forever."), then on UNLOCK with the first node picked
(`SkillTreePage.PickNext`; "Tap Unlock to learn your first skill!"), done once a node is unlocked. A wallet short of
the first node's 20 coins gets a talk instead ("Not enough coins yet. Come back after a run!"). A tree with a node
already unlocked needs no lesson.

## The page

Top to bottom (`SkillTreePage`, on the Rune page's ground):

- **"Skill Tree"** ribbon, and under it the count: "4 / 61 unlocked".
- **The map** (`Map`, a vertical `ScrollRect`). The line goes up from the bottom, 150 px between nodes (`_rowH`). Each
  node is a `SkillNodeView` copied from the inactive template (`UiRows`), with a rod between each pair, also a template
  copy. The page lays the line out from the table on show (`Layout`), so a longer line needs no prefab change.
  - Node looks: locked is a dim teal frame with a faded icon and a padlock; the next node is gold and breathes
    (scale 1.07, yoyo); unlocked is lime with a check. The picked node wears a glowing ring.
  - A rod takes the colour of the node it leads up to: dark, light gold or lime.
  - On show the map scrolls so the picked node sits at 62% of the viewport height (`_focus`).
- **The card** (the picked node): its frame and icon, its name, the line for its levels, the skill's total before and
  after it ("Defense: +0% > +4%"; an unlocked node shows the total now), and what stands in the way. The last line
  reads "Ready to unlock", "N more coins needed", "Unlock Damage II first" or "Unlocked".
- **The button**: UNLOCK with the price (lime) for the next node. For any other node it is grey and shut: "Locked"
  with the price, or "Unlocked" with none. Grey means it cannot be pressed (ui.md).

A tap on a node picks it. UNLOCK pays, pops the node, moves the pick up to the next one, and glides the map
(`_glideTime`) when that node sits near an edge. The pick is kept between visits, but moves on if it was unlocked
since. All the numbers above are serialized on the page and on the node template.

## Art

Thirteen icons, `Art/Skills/skill_{id}.png`, 256 px (fitted to 236), no json entry (PPU 200, centred pivot), no atlas;
`TextureOverrides` ships them as drawn. The mockup's icons are the old talent pictures, which show the mimic chest.
In the slime skin they were redone:

- **Six are the skin's own icons**, copied: `gift` (ItemIcon_Gift_Yellow), `defense` (Skill_Defense), `critrate`
  (Skill_Critical), `critdmg` (Skill_Damage, a burst), `hp` (Skill_Health), `spd` (Timer_Gold).
- **Seven were drawn with gpt-image**, preset `ui_slime`, each with its old talent icon and two skin icons as refs:
  `dmg`, `purse`, `dodge`, `magnet`, `lifesteal`, `cells` and `tray`. The three chest ones (`dodge`, `magnet`,
  `lifesteal`) became the slime.
- Drafts are in `GPTImage/ui_slime/sl_sk_*`.

## Cheats

Tools ▸ Mimic ▸ Cheats, Meta: **Skill Tree: Unlock All** (every node, nothing paid) and **Skill Tree: Reset** (none,
nothing refunded), `SkillTreeManager.CheatSetAll`.
