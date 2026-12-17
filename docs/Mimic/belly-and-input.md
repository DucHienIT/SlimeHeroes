# Belly view and input

The bottom half of the screen and every touch on it: the slime's stats strip, its jelly board with the 6x4 belly grid, the items, the hex
warnings, the shelf under the board (the loot between waves), the held item, and the item info card; in a fight, the items
floating in a half ring over the slime. It is a port of `render.js`
(`drawMimic`, `drawItem`, `drawItemInBag`, `drawAura`, `evoBadge`, `drawTeleCells`, `drawTeleLines`,
`drawFxBelly`, `drawTray`, `mergeTag`, `drawDrag`, `drawInfo`) and of the touch half of `ui.js`.

| | |
|---|---|
| Prefab | `Assets/_Mimic/Prefabs/Belly/BellyView.prefab` (instance under `World` in `Gameplay.unity`) |
| Item prefab | `Prefabs/Belly/ItemView.prefab`, nested 52 times (30 bag, 20 shelf, the drag ghost, the info card; the 12 tray ones went with the tray) |
| Sprites | `Prefabs/Belly/BellyArt.asset`: per item its picture (and its top star's, `PictureMax`, `PictureAt(star, max)`: [art-and-audio.md](art-and-audio.md), "The top star's pictures"), its shape's block, shape, ring, glow, stone and the ice, mud and root coats (shared by the items with that shape) and their turn, each baked once and turned with the item; hex sprites per kind, stage and carpet per theme. The menu's `UiArt` reads the items from it |
| Code | `Scripts/Belly/` (the `Bag` grid component and the views), `Scripts/Input/` (gestures) |

## The fight behind the slime, no loot tray, the shelf at the bottom (2026-12-15, the user's call)

From a reference video (a bag battler: the bag over a dimmed battle between waves, the items flying out to fight beside
the hero): "at FIGHT the belly frame and the loot disappear, the items fly behind the slime's back and attack from there
instead of staying in the bag; remove the loot tray, nothing is arranged during a fight any more; between waves the
temporary item area sits at the bottom, where the loot tray was". The user chose to have the corridor's floor go on
down the whole screen for it (the road's floor since 2026-12-16, [field-view.md](field-view.md) "The floor under the
slime and the items behind it").

- **Between waves** the screen is as before but for the bottom: the stats strip, the jelly board and, under it, the
  **shelf** (`ShelfView`, the last wave's loot, the reward's item, the kit's loose items) on the board the tray had
  (`tray_panel`, `BellyFrame.ShelfWidth` 704 wide, `ShelfRows` 2.1 cells tall plus its well; `BellyFrame.ShelfY`), shown
  whenever the belly is, empty or not. Behind them the floor shows as lit (dimmed as the reference's battle
  behind its bag until 2026-12-16, when the user asked for no darkening). The wave preview in the field keeps its whole panel and FIGHT where they are
  (`HudWavePreview`: the compact mode that made room for the shelf in the field is gone).
- **FIGHT**: over the sim's `Rules.Combat.DeployTime` (0.5 s, `RunManager.Deployed`: the wave waits for it, and the walk
  to the next tunnel comes after it, [sim.md](sim.md); `_fightOut` in screen time until 2026-12-16, when both played at
  once and read as a glitch) the board, the stats strip and the shelf shrink away about
  their middles (gone by `_boardGone` 0.6 of it; `ChestView` / `MimicStatsView` / `ShelfView` take a `size`), the
  **slime hops down the screen** `BellyFrame.FightDrop` 390 px (its feet from 616 to about 1006 on a 9:16 screen, the
  middle of the circle the user drew on 2026-12-16; the same on every screen, a taller one's spare height left under it;
  [field-view.md](field-view.md) "The slime") and the items fly out of their cells on a bow (`_fightArc` 0.7 cell) to
  float in a **half ring over it** (`BellyView.LayRing`; the user's call, 2026-12-16, after a first try that kept the
  belly's layout under the slime's feet: "the main character here, the items evenly along a half circle round it,
  over it a little is fine", the top half chosen over the bottom). The ring goes round the slime's middle
  (`BellyFrame.HeroMidY`, `HeroRise` 48 px over its feet times its size: it grows `HeroGrow` 1.6 x on the way down), the items evenly round its top half, half a step in from each
  end, left to right in the order they lie in the belly (by their middle's column, then row), so none crosses another
  on the way out. Its radius is `_ringRadius` 195 px or what `_ringGap` 88 px an item needs, up to `_ringMax` 300 (the
  screen's sides; past it they are drawn as much smaller as they are closer). A one-cell item is `_ringItem` 80 px
  there, a bigger one's longer side that times the root of the cells it spans (a 2x2 hammer about 113 px). The ring is
  laid as the items leave and kept all fight (`ItemInstance.RingX` / `RingY` / `RingCell` / `RingLaid`: a theft moves
  no one; an item come in during the fight lays it again). The items draw over the slime (`SortingBand.Items` over
  `Hero`) and over a foe biting it. Past halfway out they are **bare pictures** (no tile block), each bobbing
  `_hoverBob` 5 px at `_hoverFreq` 2.4 rad/s at its own phase, the charge filling them from the bottom as in the belly
  (no tile flash when one fires: `ItemPose.NoFlash`; its pop shows it; and no tile-shaped gold glow at a full charge,
  which read as a box round a bare picture: the full-colour picture says it).
- **A booster that never attacks stays in the belly** (`ItemInstance.BuffOnly`: no act, a passive; the Lucky Clover,
  the Golden Pocket Watch, the Anvil, the Bullseye, the Spellbook; the user's call, 2026-12-16: "a buff item that can't
  attack need not come out beside the slime; show which items it buffs with an effect flying into them, and its icon
  on them"). `LayRing` gives it no place (the ring is laid for the attackers alone) and `BellyView.StayHome` shrinks it
  away with the board about the board's middle (`BellyFrame.BoardMidX` / `BoardMidY`), its cells' spots the board's (a
  hex on it shows on the slime's middle, a thief pulls it out of there). Instead **its picture flies into each item it
  buffs** (`ItemInstance.Buffs`) and stays there as a **badge**: `ItemView.DrawBuffs`, called by `BellyView` after each
  ring item's `Render`, up to 3 per item (`_buffGlows` / `_buffDiscs` / `_buffIcons` in `ItemView.prefab`, orders 22-24,
  over everything else on the item). A badge is a `BuffDisc` 42-px round disc (`Ui/Skin/menu_round`, the menu's teal
  round) with the booster's picture on it, on the box's bottom-right corner, the next to its left, a soft gold glow
  (`_buffGlowColor`) breathing behind it. On the way out (the fight's `Fight` 0..1) the picture leaves the booster's
  cells as big as it is there, flies on a bow (`BuffBow` 60 px) in a glow peaking halfway, gains its disc over the last
  stretch and swells as it lands; it goes back the same way when the fight ends, the booster growing back with the
  board. Fixed px on any ring size; smaller with its item on a dash, gone with it while thrown. Items that neither attack
  nor buff (the Dragon Scale, the Coin Pouch, the Bomb at star 1 to 3) and the healers and shields still go to the ring.
  Test: `BoosterStaysInTheBellyAndBadgesWhatItBuffs`; look: `FightSnapshot.Render(.., give: { "target", "gem", "whet" })`.
- **The cells go with their items** (`BellyFrame.Spot*`): each frame `BellyView` lays every cell on the board (shrunk
  with it, `ClearSpots`), then each drawn item's cells where the item is (`LaySpots`; its home in the ring, not its
  dash). Whatever is drawn on cells uses the spots: a hex's warning cell by cell on its items and its tele line to
  their middle (on the slime's middle when it covers none; `HexView.Place`), a stone, broken-spell or theft flash
  (`BellyFxView`), a sparkle or evolve ring and the boosts' motes (`ItemCenter`), the coins an item pays after a wave
  (`HudView.OnPaid`). A theft flies up from where the item was drawn. The belly's grid itself never moves any more
  (`Cell` / `X0` / `Top`, the board's: one grid since 2026-12-16; the `Board*` names went).
- **They fight from there.** `BellyView` writes where it draws each item (`ItemInstance.ShowX` / `ShowY` / `ShowCell`),
  and an item's shot leaves from it (`Projectile.From`; `ShotView.FromItem` eases its first `_fromItemReach` 150 floor px
  from the item straight to where the sim will have it at that reach, so it never dips under the item to the sim's start
under the slime; the item's own picture shrinking from the item's size). An item whose shot is
  its own picture (a throw or cleave, a pierce, a lobbed bomb: `Projectile.Away`) is **away** while it flies
  (`ItemInstance.Thrown`; not drawn at its place) and **flies back** from where it ended (`ProjectileManager.ComeBack`,
  `StartDash(.., ThrowBackTime 0.3 s, back)`). A **bite** (the War Hammer, the Croc Tooth: a hit at the slime's feet)
  dashes out to the foe and back (`BellyView.Dash`, shrinking to `_dashScale` of the floor's sprite scale there, aimed
  `_dashLift` over its feet). A chain's first bolt leaves from the item (`Feedback.Line(.., from)`, `FieldFx`). The sim
  is unchanged: shots still set off from under the slime (`MouthGapY`), only their picture leaves the item. Heals,
  shields and rings sparkle on the item where it floats.
- **The attacks' look** (the user's call, 2026-12-16: "improve the weapons' attack animations, melee most of all"; view
  only, the sim and its numbers unchanged; the item's swing is `ItemPose.Tilt`, degrees clockwise about its middle):
  - **A melee strike** (a bite: the War Hammer, the Croc Tooth; `ItemInstance.BiteDashTime` 0.42 s, was 0.34;
    `BellyView.Strike`): a **wind-up** to `_windEnd` 0.12 of it (pulled `_windBack` 24 px back from the foe and
    `_windLift` 16 up, `_windGrow` 1.12 bigger, cocked `_windTurn` 55 degrees away from it), the **swing** to `_hitAt` 0.3
    (faster and faster, turning through to `_smashTurn` 40 degrees toward the foe: it lands about 0.13 s in, when the
    sim's bite snaps shut, `ChompView` `_closing` 0.45 of 0.28 s), **held on the foe** to `_holdEnd` 0.42 (swelling
    `_hitPunch` 0.2), then home. It swings clockwise when the foe is to its right.
  - **A cleave** (the Sword, the Thorn Whip: a `ProjKind.Throw` that spun like a thrown star until now) flies blade first
    (`ShotView.Slash`: along its way, its icon pointing up), cocked `_slashFrom` 75 degrees back to one side as it leaves
    and swinging through to `_slashTo` 55 the other way, faster and faster, as it reaches the foe (the hit's slash,
    `FxKind.Slash`, lands with it); it comes home still turning, `_cleaveSpin` 220 degrees as it leaves the foe, none at
    home. The Scythe, the Mace and the other throws still spin.
  - **A recoil** for an item that shoots from where it floats (a snipe, a fireball, a chain: `ItemInstance.Kick`, set by
    `ItemFiring`): it kicks `_recoil` 16 px back from its aim and `_recoilTurn` 12 degrees away as it fires, easing back
    with its pop (`Pop` squared; 1 as it fires, down 3 a second).
  - **What leaves an item is drawn over the slime** (the user's call, the same day: "items always over the slime"): an
    item's shot or its own thrown picture (`Projectile.From`; `ShotLayer`) in `SortingBand.ItemShots` 1050-1099, a
    chain's first bolt at 1099 (`FieldFx`); a foe's shots stay in `Shots` 700, under it. Before, a thrown weapon left
    its item under the slime's body.
  - Look at one offline: `FightSnapshot.RenderAttack(chapter, id, after[], .., give)` plays the fight until that item
    fires and draws the moments after it side by side (`Captures/attack_<id>.png`).
- **No touch in a fight.** `BellyGestures.Down` takes nothing outside the prep phase: no drag, no turn, no info card,
  **no spit** (the spit aim, its landing ellipses and the thrown item's curve went, and the Acid Spit and Leftovers
  mutations left the draft). The Bomb's star 1 to 3 no longer has a use in a fight but its booby trap.
- **When the fight ends** (the reward cards, a loss) the items fly back into their cells over `_fightBack` (0.45 s) and
  the board, the strip and the shelf grow back in its last stretch. A thrown or dashing item is home at once
  (`ItemInstance.StopDash` at the wave's end and when the shots are cleared).
- **Under the slime, the fight panel** (2026-12-16, the user's call: the empty floor under it shows the character's
  info): the HUD's `HudFightPanel` holds the HP, the stats strip's three numbers (the strip itself shrinks away with the
  board) and the damage ranking of the items this wave ([hud-and-scene.md](hud-and-scene.md), `HudFightPanel`).
- **The loot tray is gone** (`TrayGrid`, `TrayView`, `Tray` in `BellyView.prefab`, `RunManager.Tray`, `AddToTray`,
  `PlaceInTray`, `ItemInstance.Tx` / `Ty`, `DropZone.Tray`, `FxKind.TrayOpen`, `SortingBand.Tray`, `Rules.Mimic.TrayCap` /
  `TrayMax` / `TrayRows`): what went into it goes on the shelf ([sim.md](sim.md) "No loot tray"); Second Stomach left the
  draft and the skill tree's Tray Column nodes are Belly Slot's ([skill-tree.md](skill-tree.md)).

What follows below is kept as it was written; where it speaks of the tray, the spit or the shelf in the field, this
section is what holds now.

## Look

**The slime's jelly (2026-12-15, the user's call: the hero is a slime, the fight third person; concept
`GPTImage/ui_concept/img_sl2_fight.png`).** The belly is the slime's insides now, not a chest: a light-blue jelly board
(`Chest/Board`, `Art/Slime/board.png` 9-sliced, sized round the grid plus `BellyFrame.BoardRim` 16 px a side in the
prefab, 560 x 384 at a baked cell) under rounded jelly slots (`cell_open`), closed slots in a duller blue with a pale
padlock (`cell_locked`, its unlock parts `cell_closed`, `lock_shackle`, `lock_body`), the stats strip, the tray and the
shelf on one teal frame round a dark teal well (`tray_panel.png`), on a flat dark ground (`Stage` / `StageBelow`: the
white `ground.png` tinted `#241D3A`, the page grounds' navy, no chapter picture). The board flushes red while the slime
is hurt (`ChestView._hurt` over `_hurtTime` 0.25 s). The pieces were painted with gpt-image (preset `fight_slime`) and
cut into sprites by `tools/mimic/slime/build_slime.py` ([art-and-audio.md](art-and-audio.md) "The slime fight's
sprites"). The wood chest, its wet flesh and breathing, gold corners, the rim under the jaws, the red carpet and the
chapter's stage picture went (their PNGs are still in `Art/Mimic/`, unused). The items keep their look (below).

Until 2026-12-15 (the Mimic): since 2026-10-30 the belly had the look of the user's mock-up (an AI picture: only its style counts, the grid
stays regular; 6x4 since 2026-11-03, see [sim.md](sim.md)): a light wooden frame with dark ink round a dark board (`chest_body`, `belly`),
sunken tan tiles for open cells (`socket`), dark planks with a sunken lock for closed ones (`cell_locked`), and
the tray as the same wood round a dark well holding a small grid of the same cells and a gold "LOOT" plaque
(`Ui/ribbon_gold`, text in plain Afacad Flux, dark brown). An item is a tile block in its type's colour (since 2026-12-15 the six roles of
"The item set" below; before, the GD's tag sheet, 2026-11-06: melee royal blue since 2026-11-09, ranged
green, magic cyan, defense steel blue, boost pink (yellow until 2026-11-12), explosion orange, heal salmon, holy cream, softened from the sheet's, so the synergy
groups read at a glance) with a
cartoon picture over the whole shape, turned with the item. The demo's flesh, veins, gradient blocks, rarity
line and emoji icons are gone. All of it is baked (`tools/mimic/bake/item_art.js`, `jobs_items.js`,
`jobs_mimic.js`; see [art-and-audio.md](art-and-audio.md)).

## The item set (2026-12-15, the user's calls)

The same day, in steps: the art alone was not enough to differ from the old game, so the items got new names, types
and effects; a first set (elements, cores, a lamp that dazes, a mirror that pierces) read too hard to understand; a
second one (familiar fantasy gear in six roles, keeping the first set's rules) was better but most of it still did not
fit; so **the old Mimic items came back in 26 slots, and seven new ones stayed**: the War Hammer (now 2x2, the
starter), the Frost Star, the Reaper Scythe, the Thunder Ring, the Lucky Clover, the Boomerang and the Mace. The old
items are back with their old names and effects (an old bleed became poison on the Venom Flask and the Thorn Whip,
burn on the Hellfire Anvil; a slow is a chill), drawn again in the new style ([art-and-audio.md](art-and-audio.md):
plain gear at star 1, grand at the top star). The roles and the status rules below stay. Each item keeps its slot's
chapter, rarity and the foes that drop it (`Enemies.asset` loot). Balance was not re-measured (the user's call:
"không quan trọng cân bằng" for now).

**Roles** (`ItemTags`, one an item; the block colour, `MimicPalette.ItemType`): Warrior (red), Ranger (green), Mage
(purple), Guardian (blue), Healer (pink), Treasure (brown). A Healer's hits are holy: an undead it finishes stays down.

**Statuses** (`OnHitDef`, numbers in `Rules > Combat`), set by each item's own act, written in plain words in its text:

| Status | What it does |
|---|---|
| Burn (the Hellfire / Smith God's Anvil's Warrior items) | damage a second; a foe that dies burning hands its burn to the nearest foe within `BurnSpreadR` |
| Chill (frost star, snowball, frost spear, cursed skull, bow / trident evolved) | the slow; `ChillToFreeze` chills in a row (each within the last one's slow) **freeze** it for `FreezeTime` ("frozen!") |
| Shock (thunder ring) | the foe takes `ShockMul` (+25%) more from every hit while it lasts |
| Poison (venom flask, thorn whip) | stacks up to `PoisonMaxStacks` (5), each stack its own damage a second |
| Daze (mace, scythe, holy bell, sword / trident evolved) | the stun |
| Strip armor (scythe, croc tooth) | armor taken off for good (`Shred`) |

A boss takes `BossStunMul` of a daze or a freeze. **Shatter** (`EvoFxDef.Shatter`): more damage to a dazed or frozen foe.

**Synergy** (`Bag.Recompute`):
- **Resonance**: an active item gains `Combat.Resonance` (+10%) damage for each touching item of its role
  (`ItemInstance.Resonance`); its chips show it with the other buffs.
- **Boosters of one role** are back (the Anvil Warrior, the Bullseye Ranger, the Spellbook Mage: `PassiveDef.ToTag`),
  with the old rule that none is handed out while nothing of its role is held (`RunManager.BoostsNothing`,
  `NoBoosterBeforeAnItemItBuffs`). An evolution's `GrantOnHit` gives its status to the items it reaches (the Hellfire
  Anvil's burn; several add up, the stronger of a kind wins). `PassiveDef.Infuse` (a passive that gives a status from
  star 1) is still in the code; no item uses it now.
- **Lucky Clover**: `StatKind.Crit`, crit chance for the items next to it (the info card's crit chip); its star 5
  adds `CritDmg`. Brutal Crits is offered once a Lucky Clover is held (`RunManager.HoldsCrit`).
- **Golden Seed**: `PassiveDef.PerWave`: its buff x waves cleared (`Bag.Waves`, kept by `RunManager.Wave`).
- Super Boost (`greed`) grows Treasure passives; Mighty Swing (`shark`, the old Long Fangs) the War Hammer
  (`ItemFiring.FistId`).

New effects: `ActDef.Shots` (targets from star 1: the Boomerang's 2), knockback on a bite, a
throw / cleave, a lob and a ring (`DamageSystem.Knock`), lifesteal on a ring, `EvoFxDef.Overheal` (healing past max HP
becomes shield), `EvoFxDef.ShieldBurst` (a broken shield bursts on every foe within `ShieldBurstReach`),
`ItemDef.Scorch` (a melee attacker burns for `ScorchDur`). Blasts carry the item's statuses (`DamageSystem.Aoe` takes
its `HitOpts`); a spat item's blast carries its act's (`ProjectileManager.SpitHit`). A thrown item flies as
`Icons/shot_<id>` when there is one (`FieldIcons.Shot`; none today), else its icon.

| Item | Role | Cells | Star 1 | Star 4 / star 5 |
|---|---|---|---|---|
| **War Hammer** (new, starter) | Warrior | 2x2 | smashes the closest foe at your feet | Iron Hammer: knockback / Titan Hammer: every foe at your feet, far knockback |
| Sword | Warrior | 1x3 | slash, half damage around | Whirlwind Blade: full / Dawnbringer: huge, daze |
| **Reaper Scythe** (new) | Warrior | L | throw through armor, strips 1 armor | Grim Scythe: daze / Death Scythe: bursts, half around, strips 2 |
| Anvil | Warrior | 2x1 | Warrior items next to it hit harder | Hellfire Anvil: 8 cells, they burn / Smith God's Anvil: burn, pierce armor |
| Croc Tooth (ch 6) | Warrior | 1x2 | bites at your feet, strips armor | Croc Jaw: strips 2 / Kingjaw: every foe at your feet, strips 3 |
| Thorn Whip (ch 7) | Warrior | 1x3 | lash, half around, poison | Briar Lash: full, more poison / Worldroot Whip: huge, roots, deadly poison |
| **Mace** (new, ch 8) | Warrior | 1x2 | throw, daze | Spiked Mace: longer / King Mace: 2, Shatter |
| **Frost Star** (new) | Ranger | 1x1 | throws at the closest foe, chills | Twin Stars: 2 / Blizzard Star: 4, Shatter |
| Bow | Ranger | 1x2 | shoots the farthest | Triple-Shot Bow: 3, chill / Moonlight Bow: 5 through armor, chill |
| Trident | Ranger | T | pierces a line | Tidal Trident: knockback, chill / Sea King's Trident: fan of 3, daze |
| Bullseye | Ranger | 1x2 | Ranger items next to it charge faster | Hawk Eye: 8 cells / Eye of Heaven: 8 cells, +30% damage |
| Bomb | Ranger | 1x1 | never attacks; spit it, booby trap | Cluster Bomb: throws itself every 9s / Mini Nuke: every 6.5s |
| **Boomerang** (new, ch 2) | Ranger | L | hits the 2 closest foes | Hunter Boomerang: 3 / Golden Boomerang: 4 through armor |
| Dynamite (ch 2) | Ranger | 2x1 | every 8s a blast at a crowd | Chain Detonator: 2 / Cave-In: 3, fire on the ground |
| Frost Spear (ch 5) | Ranger | 1x3 | pierces a line, chills | Glacier Pike: more chill / Everfrost Lance: fan of 3, freeze |
| Snowball (ch 5) | Ranger | 1x1 | throws at the closest, chills | Ice Boulder: 2 / Frozen Comet: 3, freeze |
| Elven Longbow (ch 7) | Ranger | 1x3 | the farthest through armor | Thornwood Bow: 2 / Starsong Bow: 3, execute 15% |
| Silver Crossbow (ch 9) | Ranger | T | heavy bolt at the farthest | Hunter's Crossbow: 2 / Nightbane Crossbow: 3 through armor |
| Fire Staff | Mage | 1x3 | fireball at the biggest crowd | Hellfire Staff: burning ground / Meteor Staff: 2, burning ground |
| **Thunder Ring** (new) | Mage | 1x1 | chain, shocks | Storm Ring: 6 jumps / Tempest Ring: every foe |
| Spellbook | Mage | 2x1 | Mage items next to it hit harder | Ancient Grimoire: 8 cells / Celestial Tome: 8 cells, charge faster |
| Cursed Skull (ch 3) | Mage | 1x1 | the farthest through armor, chills | Lich Skull: 2 / Crown of the Dead: 3, execute 20% |
| Venom Flask (ch 6) | Mage | 1x1 | throws poison at the closest | Toxic Brew: 2, more poison / Witch's Venom: 3 through armor |
| Shield | Guardian | 2x2 | shield, armor | Spiked Shield: reflects 60% / Unbreakable Bastion: shield up to max HP, reflects all |
| Dragon Scale (ch 4) | Guardian | 2x1 | armor | Dragonscale Armor: reflects 40% / Dragon God's Aegis: reflects 80%, ward |
| Health Potion | Healer | 1x1 | heals | Cleansing Flask: cures all / Phoenix Tear: revives once a wave |
| Holy Bell | Healer | T | ring: hurts, dazes, cures next to it | Grand Holy Bell: cures all / Angel's Bell: ward |
| Holy Candle (ch 3) | Healer | 1x2 | heals, reveals | Cathedral Lamp: cures all / Eternal Flame: ward |
| Holy Water (ch 8) | Healer | 1x1 | lob at a crowd | Blessed Vial: 2 / Saint's Grace: 3 |
| Wooden Stake (ch 9) | Healer | 1x2 | pierces a line | Ashwood Stake: execute 15% / Sunpiercer: fan of 3, execute 25% |
| **Lucky Clover** (new) | Treasure | 1x1 | crit chance next to it, bait | Four-Leaf Charm: 8 cells / Golden Clover: crits x3 |
| Golden Pocket Watch | Treasure | 1x1 | all items next to it charge faster, bait | Chronomancer's Watch: 8 cells / Watch of Eternity: +20% damage |
| Coin Pouch | Treasure | 1x1 | coins after each wave | Treasure Sack / Bottomless Purse |

The start kit (`Rules > Mimic > Starter`, every chapter but chapter 1's own kit): the War Hammer at (2, 0), the Frost
Star at (1, 1), the Lucky Clover at (4, 1) (two 1x1 Fangs before). Tests that used the Fang as a 1x1 filler use the
Snowball.

On a foe (`FoeView`): a small flame rises up its side while it burns (`_burn`, `Fx/zone_flame_0`), a green dot up the
other while poisoned (`_poison`, `Fx/dot` in `_poisonColor`), its body turns `_frozenTint` while frozen and flickers
to `_shockTint` at `_shockFreq` while shocked; the chill keeps the old slow ring. The pictures: [art-and-audio.md](art-and-audio.md).
Tests that read the new rules: `HeldItemShowsTheBuffsWhereItLands`, `MergeShowsTheTwinsBuffs`,
`TrayItemCountsOnlyOnceOverTheBelly` (resonance of two Rangers), `BrutalCritsWaitsForSomeCritChance` (a clover),
`NoBoosterBeforeAnItemItBuffs` (boosters of one role).

## Size: drawn to the screen (not the demo's)

Since 2026-11-03 (the user's call) the stats strip, the belly and the tray fill the height under the field, as big as the
height under the field allows, and the field keeps the demo's size on every screen (down to `Fpv.ViewBot` 616). The logic keeps the
demo's belly (`Layout.CellSize` 88 from `BellyTop` 640: its edge `BellyX0` sets the foes' lanes; see [sim.md](sim.md));
the views and the touches use `BellyFrame` instead (`BellyGestures.Frame`). `BellyView` fits it every frame to the
camera's bottom, which `FrameCamera` puts below the 1280 frame on a tall screen. Its cell shares the height from
`ViewBot` to the screen's bottom, less the stats strip (`BellyFrame.StatsH` 54 + `StatsGap` 2, not scaled), among 4
belly rows, 2 tray rows, the board's rim (`BoardRim` 16 a side, scaled with it), the gap to the tray (`TrayGap` 6) and
the tray's frame (not scaled), at most `Layout.CellMax` (100). The slime's HP bar has no row of its own since
2026-12-15 (it had its own 36-px strip here from 2026-11-05; since 2026-12-16 it shares the stats strip), so the cells grew:

- 9:16 (bottom 1280): cells of about 88.9, the stats strip 616..670 right under the field, the board's top on 672, the
  tray's frame 1066..1276. (Cells of 80.7 while the HP bar had its strip, 86 before that.)
- From about 9:16.9 (bottom 1351): cells of 100. On a taller screen the strip, the board and the tray stay right under the field,
  as on 9:16, and the height left over is under the tray (`StageBelow`'s ground). Until 2026-11-05 they stayed on the
  screen's bottom and the wall showed between the field and the stats bar; the user wanted the stack pulled up so
  nothing reads as empty there.

The cell art is baked for 88-px cells (`ItemView.BakedCell`). `ItemView` scales by `pose.Cell / BakedCell`, the views
by `BellyFrame.ArtScale` (drop cells, cell glows, hex tiles, tray cells, the boost zone, arrows and motes, the merge rings), and `ChestView`
scales `Content/Chest` as a whole (the jelly board and every slot) so that its first slot lands on the frame's
top-left corner. The prefab holds a 9:16 layout (the tray still at the cells of 86); in play the stats strip, the
board, the tray and the hexes are laid out again whenever the frame changes (`BellyFrame.Version`).

## The stats bar (not in the demo)

Since 2026-11-03 (the user's call, from a UX sketch: sword, shield, heart, a number each) what the belly's items add
to the slime sits on a strip right under the field, in the room the belly's fifth row left. `Content/Stats`
(`MimicStatsView`) is centred on `BellyFrame.StatsY`, `StatsGap` over the board's top edge. Its board (`Stats/Main/Bar`)
is the tray's teal frame (`tray_panel`, sliced, x0.8, 680 x 52 since 2026-12-16; 440 wide before, the wooden
`stat_bar` until 2026-12-15); it must stay inside x ±340 (`StatsTooltipTests.TapRightOfTheBoardIsNotTheBars` taps at
352). **Its left half is the slime's HP** (the HUD's, below), its right half the three numbers, laid out as the fight
panel's top line (`HudFightPanel`), so at FIGHT the strip goes and the same line comes back in the panel: 34-px icons
(scale 0.267) centred at x 450 / 535 / 620, each number (26 px, left-aligned) from 19 px right of its icon. A press on
the HP half opens no tip (`MimicStatsView.StatAt`; `TapOnTheHpHalfIsNotTheBars`). Each number is the items' share only
(2026-11-04, the user's call, from a second sketch); the slime's total HP is on the HP bar (below).

| Icon (pack, `Icon_ItemIcons/128`) | Number | Reads |
|---|---|---|
| `ItemIcon_Gear_Sword` | attack: the belly's damage per shot | `ItemFiring.BellyDamage` (sum of each firing item's info-card DMG, petrified ones left out; see [sim.md](sim.md)) |
| `ItemIcon_Skill_Defense` | DEF the items add, taken off every hit the Mimic takes (the Mimic has none of its own) | `Bag.Armor` (one decimal when it has one: an item gives 1.5 a star) |
| `ItemIcon_Skill_Health` (red, the set of `_Skill_Defense`; the pink `ItemIcon_Heart` until 2026-11-04) + a green `Plus` (`Demo_IconMisc/Icon_Add_02`, tinted in the prefab) | HP the belly's healers give back each time they go off, 0 with none | `ItemFiring.BellyHeal` (the `Amount` at its star of every unstunned `Heal` item, e.g. the potion; the user's call, 2026-11-10: items only. Max HP from the Hide mutation is not counted here and still goes on the HP bar; until then this was `MaxHp − Rules.Mimic.Hp`) |

when it changes (`SetText`, no allocation), and a number that goes up pops (`DOPunchScale`, `SetLink`).

**While an item is dragged** (the user's call, 2026-11-04) the bar reads what the belly will have if the item is let
go now, and only a drop that lands in the belly counts:

- `BellyGestures.BellyLanding` says what `Drop` would leave in the belly, as a `BellyDrop`: the held item on `Gx, Gy`
  (a good place; `Lands`), a belly twin a star up (`Merge`; `Into`, `IntoStar`), a swap (see Touch: the held item on
  `Gx, Gy` if it swaps into the belly, and the other item, `Other`, out of its belly cells and, for a belly item, on
  the cells the held one left, `OtherLands` on `OtherGx, OtherGy` at `OtherRot`), or, for a belly item let go where it
  cannot go, back on its own cells. A spit, the tray, the shelf, or a tray or shelf item going back land nowhere in it
  (`false`).
- `RunManager.BellyStatsIf` makes that drop on the belly (`Bag.Place`, `Into` at `IntoStar`, a swap's `Other` moved),
  works the buffs out (`Bag.Recompute`), reads the numbers (`BellyStats`: `BellyDamage`, `Armor`), then undoes all of
  it; a swap's other item goes back at its place in the belly's list (`Bag.PlaceAt`), so the draw and buff order never
  shifts while the finger moves. So the preview
  is what the drop gives, with the buffs it gives and takes from its neighbours, and the belly is left as it was:
  `Dirty`, and the held item's own `DmgMul` / `SpdMul` (none: `Bag.Remove` clears an item's buffs, so one out of the
  belly, held, in the tray or stolen, carries no stale "+15%"), are put back too. `RunManager.HeldBuffsIf` is the same
  drop for the info card: the buffs the held item gets where it lands (a merge: the twin's, a star up), 1 and 1 when
  it lands nowhere in the belly (`BellyView.DrawInfo`).
- So a tray or shelf item counts only once it is over the belly. A belly item counts until it leaves the belly; the
  lift takes it out of the `Bag` (`Begin`), but the preview puts it back where it would land.
- Each number is measured from the one shown before the item was taken up. Above it, it is drawn `_rise` (green) with
  an up arrow; below it, `_fall` (red) with the arrow turned over (`flipY`); equal, `_plain`, no arrow. After the drop
  it stays so `HoldTime` (1.2 s, real time), and fades back to plain over the last `FadeTime` (0.3 s). A new drag
  starts from the numbers as they are.
- The arrows are `Stats/Attack/AttackArrow`, `Armor/ArmorArrow`, `Hp/HpArrow`: `Ui/stat_arrow` (`jobs_ui.js`, white
  with dark ink, 18 x 22, so one sprite takes both tints), x0.85, inactive until a number changes. Each one is a
  child of its number and sits `ArrowLead` (14 px) after the number's right edge (`TMP_Text.preferredWidth`, measured
  only when the text changes), so it pops with the number. The colours are on the prefab's `MimicStatsView`.
- Max HP never moves with a drag (no item raises it), so its arrow only shows if it changes during the hold.

**Tooltips** (the GD's mock-up, 2026-11-20). A tap on a number shows what it is, in the pack's bubble
(`BubbleFrame_01`) over the bar, its tail on the number's icon:

| Number | Title | Line |
|---|---|---|
| attack | Attack Damage | Total damage of all items in your belly |
| DEF | Defense | Total armor of your belly items. Each enemy hit is reduced by this much. |
| heal | Healing | Total heal of all your healing items, added up per item trigger. |

The titles are the mock-up's, except the heart's (the user's call, 2026-11-23): the mock-up called it "HP" (it reads
as the HP bar under it), here it is "Healing". The lines say what each number really is: the mock-up's Defense line
was a copy of Attack's, and the heart is the sum of every healing item's heal per trigger (`ItemFiring.BellyHeal`), not
total HP and not what one trigger heals. The Defense line was reworded on 2026-11-23 to say where the number comes
from. They are `MimicStatsView._tips` on the prefab (title, line), in the bar's order.

- **Where a tap counts.** `BellyInput` gives a new press to the items first (`BellyGestures.Down`); one no item takes
  goes to `MimicStatsView.Press` (a world point). It counts on the board (`_mainBar`'s box), split 8 px (`HitGap`)
  left of the DEF and heal icons, and only within the bar's strip (`BellyFrame.StatsH`, ±27 px). A press over UI never gets here.
- **Open and close.** A tap on a number opens its tooltip; the same tap again closes it, a tap on another number
  switches. It closes on the next press anywhere (`Input`, so a HUD button counts too; not the press that opened
  it), when a drag starts, on a phase change or a pause (`BellyView.OnStateChanged` / `OnPauseChanged` ->
  `CloseTip`), or after `TipLife` (4 s, real time). It pops in from x0.85 (`TipInTime` 0.14 s, OutBack) and fades out
  over `TipOutTime` (0.1 s). Hidden with the belly (the run left), it is gone at once.
- **Look.** `Stats/Tip` is a world-space `Canvas` (sorting order 1860: over the info card, under the floating texts;
  no raycaster, so it takes no touch), scale 0.01 (1 unit = 1 logical px), off until a tooltip shows, with a
  `CanvasGroup` for the fade. Its pivot is the tail's tip, `TipY` (19) px over the bar's centre, just inside the
  wood. `Box` (pivot bottom centre, `TailH` 18 px up) holds `Bg` and `BgShadow`, the pack's sprites sliced at
  `pixelsPerUnitMultiplier` 1.5 (the pack's 1080-wide layout at 2/3), `Title` (Germania One `SDF`, 26,
  `#282338`) and `Text` (Afacad Flux ExtraBold `SDF`, 22, `#443D5E`), left-aligned as in the mock-up. `ArrowBg` and
  `ArrowShadow` are the tail, 7 px right of the pivot (the sprite's tip is left of its centre). Colours are the
  pack's (bubble `#EFEBF8`, shading `#7E87CB`).
- **Layout** (`OpenTip`, constants in `MimicStatsView`). The box is as wide as the title or the line (at most
  `TipMaxText` 560, then the line wraps and the box grows) plus `TipPadX` 16 a side, centred on the icon as far as
  the screen's sides allow (12 px off them), the tail at least 24 px in from its ends. One line tall the box's top is
  at about 534, so it clears the FIGHT button's bottom while loot waits on the shelf (532): the HUD is an overlay and
  would draw over it. Keep the lines to one.

Tests: `StatsTooltipTests` (each number's tap opens its tooltip with the tail on its icon and the box on the screen,
the same tap closes it, the split left of an icon, taps off the bar,
`CloseTip`).

## The HP bar (not in the demo; on the HUD since 2026-12-15)

**On the HUD since 2026-12-15** (the third-person fight's concept): the same objects with the slime's picture in place
of the heart, its script `HudHp` (was `MimicHpView`) ticked by `HudView`. On the top bar's second row until 2026-12-16;
since then **on the stats strip's left half** (`HudCanvas/Frame/SlimeHp/Hp`, x0.8), so between waves and in a fight
(the fight panel's copy) the HP is always the line right under the slime; see [hud-and-scene.md](hud-and-scene.md)
"The HUD". What follows is how it was laid out on the belly.

Since 2026-11-05 (the user's call, after Bag Master Isekai: the stats row, then a heart and the HP bar under it) the
Mimic's total HP sat right under the stats bar, over the chest; it was on the HUD's top bar. `Content/Hp`
(`MimicHpView`, ticked by `BellyView` after the stats) is centred on `BellyFrame.HpY`, `HpH / 2` over the chest's wood.
`HpH` (36) is a shade under the frame's 40 px, so the frame comes within about 3 px of the stats bar (the user found
the first cut's gap too wide, 2026-11-05) and just touches the chest's rim.

It is the HUD's bar art, on a **world-space `Canvas`** (sorting order 1106, in the stats bar's band; layer Default;
scale 0.009, so 1 canvas unit = 0.9 logical px). A canvas in the world and not the HUD's overlay, so the dragged item
(1800+) and the info card (1850+) draw over it, as over the stats bar. The track hugs the fill, as in the pack's own
`Slider_Border_Tapered_01_*` prefab (track and border 52 px, fill 50 px at one scale) and in Bag Master Isekai; the
HUD's first cut had the fill inset 8 in a thick navy track, which the user found too big (2026-11-05). Every sliced
image of it is at `pixelsPerUnitMultiplier` 52 / 44 (1.18), so its tapered caps keep the pack's proportions. In canvas
units, from its centre: `HpFrame` (`_Bg`) and `HpBorder` (`_Border`, the dark outline over the fill) 470 x 44 from x
-226, so the bar ends with the stats bar (logical 580); `HpArea` 466 x 42 from x -225 (inset 1, the fill's tapered tip
inside the track's) with `Ghost` (`_Fill_OffWhite`) and `Fill` (`_Fill_Red`, `_Fill_Orange` below `_lowHpRatio` 0.3)
(the shield has no strip on the bar since 2026-11-05, the user's call: only its number in the line); the `Heart` (`ItemIcon_Skill_Health`, 50) on the frame's left cap at
x -220, over the fill's square left end, its left edge on the stats bar's.

On the bar, one line centred on `_lineX` 19 (y -1), all `AfacadFlux-ExtraBold SDF_OutlineDark` 36 (taller than the
bar's fill, so it may run past the bar: the user's call, 2026-11-05; the dark outline keeps it readable on the wood):
`HpLabel` the current HP alone (white; no "/ max" since 2026-11-06, the user's call), then, only while
`RunManager.Shield` > 0, `ShieldTag` `_shieldGap` 8 after it: `Open` "(", the shield `Icon` (`ItemIcon_Skill_Defense`,
38), `Value` "n" (white) and `Close` ")" — "189 (🛡12)", the brackets light blue (the shield strip's blue, set on the two TMPs in the prefab) (the user's call,
2026-11-05; before that the shield was a badge on the heart's lower-left corner, and "+n" in the label before that).
The texts are left-aligned with their pivot on their left edge; `MimicHpView.LayLine` measures them
(`preferredWidth`) only when one changes, puts `Close` after the number and sets the x of the label and the tag so
the line stays centred. The fill is `_width` 466 at full HP (at least `_minWidth` 16 while alive), the damage ghost
drains `_ghostDrain` 0.6 of max HP a second on screen time (not the fight's x2), and the texts are written with
`SetText` (no allocation).

## The tray (2026-11-03 to 2026-12-15, gone)

A 2 x 6 grid under the belly (`TrayGrid`, `TrayView`), 4 columns open at the start, Second Stomach and the Tray Column
skill opening more, where loot, rewards and the kit's loose items waited and from which items were spat in a fight. It
went with the fight behind the slime (above); its place under the board is the shelf's. Its history is in git
(`TrayView.cs`, this section before 2026-12-15).

**A cell unlocking** (2026-11-10, the belly since 2026-11-11). A closed cell that opens mid-run plays
`CellUnlockFx` on the belly (`Content/BellyUnlock`, 6 slots; parts over the belly's cells at orders 1201..1203, the ring
at 1510; the tray had its own until it went):
- **Belly.** The belly grows `GrowPerWave` cells at a wave's end and `GrowCells` with the Grow mutation, and each
  pushes `FxKind.Grow`. `ChestView.OnGrown` seals those cells: they stay locked while the reward cards are up, and
  the next `Tick` in a prep or a fight hands them over, staggered in growth order. A wave's cells and a Grow pick
  then unlock together, right after the pick. The green glow
  `BellyFxView` once drew for `Grow` is gone.
For each cell, the lock rattles while a gold glow builds over the cell. Then the shackle springs open on its right
leg with a flash, a ring (`RingBurst`, a copy of the belly fx's) and `sfx_ui_upgrade`, the cell opens, and the open
lock hops up and fades. During it the cell's renderer shows `cell_closed` (`_plankSprite`) and the lock is two sprites, `lock_shackle`
(pivot on the foot of its right leg) and `lock_body`, cut by `build_slime.py` from the same padlock it draws on
`cell_locked` (the bake's `lockfx` job made the Mimic's wooden ones). At `_hingeAt` (54.24, 45) / `_bodyAt` (44,
56.25), which the script prints, they redraw it exactly, and they take the cell's tint (0.7 on the tray). The parts are placed from the cell's own transform, so they work whether the cell is
scaled itself (tray) or through its board (the chest). At the click the cell's owner opens it through a callback.
All timings, distances and colours are on each component. A re-layout (the frame changing) or the run leaving ends
the unlock on the open cell. **Cheats ▸ Prep: Grow The Belly / Open A Tray Column** play them.

## The shelf (between waves, not in the demo)

**Under the belly since 2026-12-15** (the tray's place, see the top section): the board is `BellyFrame.ShelfWidth` 704 x
`ShelfH` (`ShelfRows` 2.1 cells plus its well, `ShelfWell` 14 and `ShelfPad` 6 a side), its top on `ShelfY`, laid out
with the belly (`BellyLayout` takes the frame: `LayShelf(fr, ..)`, `ShelfDropAt(fr, ..)`; the item area is
`ShelfLeft` / `ShelfTop` / `ShelfAreaWidth` / `ShelfAreaHeight`). It shows whenever the belly does, empty too; its items in
prep only. It also takes what the tray took: a reward card's item (flying in from its card), the kit's loose items
(`StarterTray`) and the Start Items skill's at a run's start, an old save's tray items. A belly item dragged down over it
(its centre, still lifted `DragLift` over the finger, past `ShelfY - ShelfZoneLead` 6) lies on it, as low in the well as
the well lets it; a shelf item is on it the same way. (Lifting it less over the shelf, as over the tray, put the zone's
edge under the belly's bottom row, which a finger then could hardly reach.) Over the field a drop goes back. The paragraphs below were written for the shelf in the field
(2026-11-02 to 2026-12-15: 140..424, the FIGHT button moved down while loot waited): the pile, the toss, the merges, the
NEW tag and the sale at FIGHT are unchanged.

Since 2026-11-02 the loot the last wave left (see [sim.md](sim.md)) waits between waves on the shelf, so the
player can take it with a finger instead of hunting small icons in the corridor. `Content/Shelf` in
`BellyView.prefab` (`ShelfView`) is the tray's board (`Slime/tray_panel.png` 9-sliced, no plaque) with 20 nested
`ItemView`s and **no slots** (the user's call: hold more, no slot layout). Since 2026-11-02 the board is bigger and
the items lie tossed in, not lined up (the user's call): its frame is 704 x 284 (`ShelfWidth` / `ShelfHeight`), from
`ShelfTop` 140 (under the HUD's HP row) down to 424. To make room, the FIGHT button moves down to y 426 while loot
waits (`HudWavePreview._compactFightY` -426, back to its authored -400 otherwise), its bottom at 522, just over the
slime's top (521; it was 436 / 532 over the Mimic's lower teeth until 2026-12-15). `ShelfView.PlaceBoard`
(`SpriteFit.Board`, shared with the tray) sizes the sliced sprite to the frame, its top on `ShelfTop`. The board
is in the field and does not follow `BellyFrame`; its items do (below).

**Loot waits for the wave's end** (a mechanic on test from 2026-11-06, `Rules.Mimic.LootWaitsForWaveEnd`; the game's
only rule since 2026-12-14, the user's call: the switch and the tongue's way are gone): in a fight the tongue takes no
loot (`LootManager.TickFloor` only ages it), and when the wave ends `LootManager.SweepFloor` puts none of it in the
tray: everything the wave dropped lies on the shelf for the finger to drag into the tray or the belly (what is still
there at FIGHT is sold, as always; past the shelf's 20 places it is sold unseen).
`FloorLootTests.LootWaitsForWaveEndShelvesEverything`. **A dropped item the finger takes counts as eaten**
(`LootManager.Take` adds to `Stats.Eaten`, 2026-12-12; only the tongue's gulp did before, so the result's Eaten
tile never moved). A belly or tray item the finger put down on the shelf
(`Shelve`, `FloorLoot.Own`) is the player's own: taking it back counts nothing.
`FloorLootTests.ADroppedItemTheFingerTakesCountsAsEaten`.

**The belly's size, in a messy pile** (the user's calls, 2026-11-03). Every shelf item is drawn at the belly's and
the tray's cell as drawn (`BellyFrame.Cell`: 82 px on a 9:16 screen, up to 100 on a tall one), whatever the count, so
it looks on the shelf as it will in the belly (a dagger one cell, a bow two, a shield 2 x 2). The first
`ShelfCapacity` (20) floor items lie in a pile in the item area (the well less 6 px: 664 x 240), drawn in floor-list
order (`ShelfItem<i>` sorts at `1710 + i`, so later ones lie on top). An item taller than the area (a sword or a
flame, 1 x 3) lies on its side: drawn turned 90 degrees, on the shelf only; it is lifted with its own turn.

Each item is **tossed once** and then stays put: `BellyLayout.LayShelf` keeps where it landed on its floor entry
(`FloorLoot.Shelf`, a `ShelfPlace`: its turn, and its centre as 0..1 of the room its tilted picture leaves in the
area), so taking one never moves the others, and digging through the pile works. A toss is seeded per item
(`LootManager` gives each drop a new seed), so it is the same whoever lays the pile first
(`ShelfView` every frame, `BellyGestures` on a press). It tilts the item up to 30 degrees (`ShelfMaxTilt`, as far as
the area allows: a shield on a tall screen only ~13) and tries a jittered 10 x 3 lattice of places over the area. It
takes the place whose overlap with the items already there (box round each tilted grid, as a share of the smaller
of each two) is nearest the item's own draw between 0 and `ShelfMess` 0.35. So a few items lie partly over each
other even with room left (a messy pile, none hidden), and a full shelf crowds into the least overlap.

**Arranged by hand** (the user's calls, 2026-11-04; on 2026-11-03 an item let go was thrown back under the pile,
elsewhere, which moved it too far from where the finger left it). A shelf item is held where the finger took it, in
every zone (`BellyGestures` keeps the finger's offset from its centre, `_grabX` / `_grabY`; `HeldX` / `HeldY` is the
point the drop is worked out from and `DragView` draws at), so it never jumps off the finger: not when it is lifted,
not when it leaves the shelf, not over the belly or the tray (where anything else is lifted `DragLift` /
`TrayDragLift` above the finger). While its centre is over the board (above `BellyLayout.ShelfBottom`, 424, and the
finger above `SpitLineY`) it is in the zone `Shelf`, keeps its turn and is drawn bare where it will lie; let go, it
lies there on top of the pile (`LootManager.Reshelve`: the last shelf place in the floor list, so a leftover past the
shelf stays past it), and the rest stay put. Moving the top item aside is how the player digs to the ones below.
Once its centre is under the board it is off the shelf (zone `None`, drawn with its block, as lifted): pulling it out
toward the belly never drags it along the well's bottom (the user's call: with the shelf zone down to `SpitLineY`
it stuck there, then jumped `DragLift` up, and was hard to pull out). Let go there, or anywhere it cannot go (a full
belly, say), it goes back to its own place in the pile as it lay (`PutBack`), as does a leftover past the shelf, and a
tray item that trades with a shelf item takes the shelf item's place as it lies.
A shelf item is its picture alone (`ItemPose.Bare`, the user's call 2026-11-03): no tile block, and none of the
layers drawn on the tile's shape (evolve ring, sweep, aura stroke); its shadow or evolve glow, pips and badge
stay. It gets its block back once lifted (the drag ghost) and in the belly or the tray.

**A "NEW" tag on a kind never had** (the user's call, 2026-11-13). A shelf item wears it while
`RunManager.IsNewItem` holds: its kind is not in the Encyclopedia (`CollectionManager.ItemBest` 0; the Encyclopedia
notes the belly and the tray at each wave's end, `Bank`) and no copy is in the belly or the tray. So it goes from every
copy as soon as one is taken into the belly or the tray, is never on the starter kit, and does not follow the item
when lifted (the drag ghost has none). Only the shelf shows it (`ShelfView` sets `ItemPose.New`). Each `ItemView`
has it (`NewTag`: `Pill`, the white `Fx/pill` 9-sliced 56 x 28 and tinted `_newColor`, the Encyclopedia's red NEW mark;
`Label`, "NEW" in `AfacadFlux-ExtraBold SDF_OutlineDark` 2), its centre `NewTagIn` 0.2 cell in from the box's right edge
and `NewTagDown` 0.12 down from its top, so it hangs a little off the corner, turned with the item's tilt, over the
item's other layers (orders 21 / 22) but under the items lying on top of it. `FloorLootTests.OnlyANeverOwnedKindIsNew`.
Nothing on the floor or the shelf is stoned or plagued: `LootManager.Drop` cures both, as the tray does (2026-11-10:
a thief's stoned item dropped stoned and lay on the shelf as a grey "6s" block, its clock stopped, since it only runs
in the belly, and no finger could lift it). `FloorLootTests.ADroppedItemLosesStoneAndPlague`.
The finger picks the topmost item whose grid, as drawn (turned, 4 px slack), holds it (`ShelfPickAt`; `ShelfView`
and `BellyGestures` each lay out into their own `ShelfSpot[]`). The grid is a rectangle, so a round shield's empty
corners still pick the shield over an item showing under them. The shelf shows while the phase is Prep; the field's
`LootLayer` hides those items (and a held one) meanwhile. Whatever is still on the shelf when FIGHT is pressed
is gone (see [sim.md](sim.md)). While loot waits, the wave
preview keeps only its FIGHT button, moved down (`HudWavePreview._details` off; the wave number is on the top bar
and the button), since the shelf takes the panel's place.

**Put on the shelf** (the user's call, 2026-11-04). In prep the shelf is also a scratch space: a belly or tray item
dragged over the field (above `SpitLineY`, where a fight would aim a spit) is in the zone `Shelf`, and let go there it
lies on top of the pile (last in the floor list, `LootManager.Shelve`) where it was let go: untilted (on its side if
it is 3 tall), its grid's centre on the lifted point as far as the item area allows (`BellyLayout.ShelfDropAt`, a
place already tossed, so the pile never moves it). The zone starts once the lifted point is over the board (above
`ShelfBottom`); between the board and the belly the drop goes back. An empty shelf is hidden, and shows for such an
item only once the finger takes it up over the field (`BellyGestures.ShelfWanted`, `ShelfView.Tick`'s `open`), not
while it is moved about in the belly or the tray (the user's call, 2026-11-04: it popped up for any drag). Over it the ghost is drawn where it will lie, a bare picture as on the shelf
(`DragView`), and the info card goes down over the belly so it does not hide the shelf. A full shelf (`ShelfCapacity`
floor items) takes nothing: the drop goes back with `bad`. From there it is shelf loot like any other: taken back
with a finger, and **sold with the FIGHT press** like the rest. A shelf item moved over it lies where it is let go
(above, "Arranged by hand").

**Merge on the shelf** (the user's call, 2026-11-06). Any held item (a shelf item, a belly or tray item, a leftover
past the shelf) whose centre (`HeldX` / `HeldY`) is over a shelf twin (same item, same star: `RunManager.CanMerge`)
merges into it there. `BellyGestures.ShelfTwin` takes the topmost twin whose grid holds that point
(`BellyLayout.ShelfHolds`), even one partly under another item, before the zone's other checks, so it works with the
shelf full and for a leftover past it (a merge takes no place). The twin stays where it lay, a star up; the held
item's floor place goes (`Take`). While the drop would merge, the twin glows (`ShelfView`, `MergeGlow`), `DragView`
draws the gold ring and the "MERGE" / "EVOLVE" tag on it (`BellyGestures.MergeSpot`) and the ghost lifted with its
glow instead of lying bare. The merge rings burst where it lies (`BellyFxView`, `_shelfOrder` 1730, over the shelf's
items) and its pop settles in prep (`RunManager.Tick`). A copy at another star does not swap on the shelf: it lies on
top as before. `ShelfTwinsMergeOnTheShelf`, `ShelfCopyOfAnotherStarDoesNotMerge`,
`BellyItemMergesIntoItsShelfTwinEvenWithTheShelfFull`.

**Sold at FIGHT** (the user's call, 2026-11-04; until then what was left was given up for nothing, as in the demo).
`RunManager.StartWave` sells every floor item still there (`SellFloor`, before `ClearFloor`) for
`Rules.Loot.ShelfPrice(star)` coins (`ShelfCoins`, by star: 0, 2, 4, 8, 16, 32 in `Rules.asset`, no chapter or Nightmare
multiplier): into the wallet and `RunManager.Earned`, the prep save's floor emptied and the save written at
once, so leaving mid-fight and resuming cannot sell the same items twice. Each one the shelf showed (the first
`ShelfCapacity`) pushes `FxKind.Sold` with where it lay: `BellyLayout.LayShelf` keeps each laid item's centre on its
floor entry (`FloorLoot.ShelfX` / `ShelfY`, screen px), as it keeps its toss. The HUD flies the coins up
([hud-and-scene.md](hud-and-scene.md), `HudCoinFly`).

## Merge hints (the user's calls, 2026-11-06; not in the demo)

**Twins.** `RunManager.CollectTwins(it, list)` lists what `it` could merge with right now: its twins (`CanMerge`: same
item and star, below ★5, not stoned; `it` itself not stoned) in the belly and the tray, and in prep on the shelf (the
first `ShelfCapacity` floor items lying there, not while a lesson keeps the shelf shut, `TutorialRuntime.AllowsShelf`).
While a first-run lesson walks a merge, only its twin counts (`TutorialRuntime.AllowsMerge`; the lessons also refuse
every pick, drop and turn but the one their hand shows, see tutorial.md).

**Merge lines while held.** From a press on an item (`BellyGestures.Pressed`),
`DragView` draws a dashed straight line from it to each twin where it lies (`BellyFrame.Locate`: the middle of its
cells in the belly or the tray, its laid centre on the shelf). The line starts where the held item is (where it lies
until the drag begins, then its ghost, `HeldX` / `HeldY`; a leftover past the shelf, the finger), keeps 0.4 of a cell
off both centres, and its dashes walk toward the twin (`DashPool.Line`; dash 14, gap 10, width 6, 70 px/s). It
shows 0.1 s after the press (`BellyGestures.HeldFor`, so a tap hardly flashes it) and fades in over 0.15 s. Its
own pool, `Drag/MergeLines` (160 dashes, a copy of `Drag/Dashes`), sorts at 1790: over the belly, tray and shelf
items, under the ghost. Colour `DragView._mergeLine` (warm cream, 0.95 alpha).

**On a merge.** `RunManager.Merge` knocks the screen lightly (`Shake` at least 6; an evolution's merge shakes nothing,
and its landing gives a light shake of 8, below)
and, if the merged item has a twin now (`CollectTwins`), it and every such twin bounce: `ItemInstance.Hop` is set to
`HopDelay` (0.12 s, so the merge's pop reads first) + `HopTime` (0.55 s) and runs out in `RunManager.Tick` in every
phase (belly, tray, shelf). `ItemInstance.HopLift` (0..1) is a hop up and down over the first 60% of `HopTime` and a
second one 0.45 as high; `ItemView.Render` lifts the whole item by it x `HopHigh` (1 for a merge; a top-star quake
sets more or less, below) x 0.3 of a cell, straight up the screen. `ItemInstance.StartHop(delay, high, toCamera)`
starts one; a quake's goes toward the camera instead (`HopToCamera`, below).
Tests: `TwinsAreFoundInTheBellyTheTrayAndOnTheShelf`, `PressTimeCountsWhileHeld`, `MergeKnocksAndBouncesTheNextPair`, `MergeWithNoTwinLeftDoesNotBounce`,
`BounceHopsTwiceAndLands`.

## Evolutions: up into the banner or the showcase, down into its place (the user's calls, 2026-11-12, from reference videos; not in the demo)

An evolution sends the item up and brings it down into its place with a slam (rings and a boom; no screen shake since
the user's call later on 2026-11-12: the big shakes were unpleasant). Star 4 (`Star.EvolveAt`) goes up into the
evolve banner (`HudBanner`, "EVOLVED!"). The top star (`Star.Max`, 5) gets the showcase instead (`HudShowcase`, a
full-screen "gear maxed" moment, see [hud-and-scene.md](hud-and-scene.md)), which stops the run until it closes by itself once played (no tap skips it, the user's call, 2026-11-12).
(The banner's flight was the top star's first; it moved to star 4 the same day, when the top star got the showcase.)
A chapter's gift being introduced (since 2026-11-19, [sim.md](sim.md) "A chapter's gift") takes the same way down from the
showcase's place (its own screen, `HudNewItem`, "NEW ITEM!"): `RunManager.GiveChapterGift` starts it with `StartFromBanner(true)` and a longer hold
(`GiftWait`, 5 s) while the run walks in, then `ShowChapterGift` makes it the `Showcase`.

1. **Merge.** `RunManager.Merge` calls `ItemInstance.StartFromBanner(showcase)`: `BannerHold` = `EvolveHold` (1.9 s),
   then a flight (`Fly`, `FromBanner`, `FromShowcase` for the top star) of `EvolveFlyTime` (0.6 s), starting upright
   (`FlyTurn` = `ItemInstance.TurnBack(0, Rot)`, the swap's helper). It pushes the banner (`BannerKind.Evolve` or
   `EvolveMax`), `sfx_evolve` and the Mimic's line (no knock), but not the evolve rings or a booster's boosts: those
   wait for the landing. The top star also sets `RunManager.Showcase` and raises
   `StateChanged`: `RunManager.StandsStill` is true, so `MimicGameManager.Frozen` steps nothing and `Time.timeScale` is 0
   (as for a pause), belly touches are off (`BellyInput`) and Space starts no wave.
2. **Up there** (`InBanner`, while `BannerHold` runs). `BellyView`, `TrayView` and `ShelfView` hide the item, so its
   cells show empty, and `BellyFxView` draws no ring on it. A finger cannot take it (`BellyGestures.Down` picks
   nothing), nothing swaps with it (`RunManager.CanSwap`) and nothing merges into it (`RunManager.CanMerge`). In a
   fight it still fires. Under the showcase the run stands still, so its hold does not run out: it waits for the showcase to close.
   **Closing.** The showcase closes itself once played and read (never at a tap) and calls `MimicGameManager.CloseShowcase` -> `RunManager.CloseShowcase`: `Showcase`
   is null, `BannerHold` 0, so the flight starts on the next step. With nobody to tap (a bot run, a test) the run is
   not frozen, the hold runs out and closes it the same way (`Settle`).
3. **Down.** When the hold runs out, `HudBanner` sees the item leave (`!InBanner`): it hides its picture and
   fades the rest out over 0.5 s (its own `_life` of 2.6 s is the cap); `HudShowcase` hides its picture and fades out
   over 0.25 s. On the same frame `ItemFlight.Arrive` draws the item at the picture's centre, as big as it showed there
   (its longer side on the box), upright: the banner's (logical 360, 610, 170-px box: `HudCanvas.prefab`
   `Banner/Content/Icon`; `BannerX` / `BannerY` / `BannerBox`) or the showcase's (360, 470, 230-px box:
   `Showcase/Root/Stage/Icon`; `ShowcaseX` / `ShowcaseY` / `ShowcaseBox`). Keep them in step with the prefab. Over the
   first `TravelShare` (0.7) of the flight it comes down over its place (smoothstep), shrinking to `HoverSwell` (0.35)
   over its cells and turning to its own turn. It then drops into its cells, faster and faster (w²). It draws at
   `ItemFlight.Order` 1760, over the jaws, the belly, the tray and the shelf.
4. **Land.** `RunManager.Land` (when the flight runs out): `FxKind.Evolve` (the evolve rings and flash burst where it
   lies), `sfx_boom`, and for a booster in the belly its boosts again (`Feedback.Boost`, `Code` 1). A light `Shake`, `RunManager.EvolveLandShake` 8 (the user's call, 2026-11-12, after the landing's 16 was dropped as too strong: ±4 px, gone in about 0.27 s). Nothing lands for an item gone meanwhile, out of the belly
   and the tray in a fight.
5. **The top star stomps** (`RunManager.Quake`; the user's call, 2026-12-07: "like an earthquake, it stomps down and
   the other items bounce"). Star `Max` only (a chapter gift down from the showcase does not, being star 1; star 4
   does not either). The item itself: `ItemInstance.Stomp` = `StompTime` (0.45 s), and `Press` (`(1-u)² sin(3πu)`:
   0 as it lands, so it goes on shrinking as its flight shrank it; then into its cells, back at the camera, a little
   in, still) presses it in `ItemView.Render`, `StompPress` (0.22) smaller at 1, about its grid's centre: about 84%
   of its size at the deepest, 0.07 s in, and 106% on the way back (since the user's call the same day: the first try
   squashed it wider and lower, a side view, out of step with the quake's bounce toward the camera). Every other item in the belly
   bounces (`StartHop`), as a wave out from it; the loot tray's items do not (the user's call, the same day): `Gap` is the cells between their nearest cells (0 side by side), the
   delay `QuakeDelay` 0.04 + `Gap` x `QuakeRipple` 0.05 s, the height `HopHigh` = `QuakeHigh` 1.6 - `Gap` x
   `QuakeFalloff` 0.2, at least `QuakeLow` 0.6. The bounce goes toward the camera, not up the screen (`HopToCamera`;
   the user's call the same day, after the first try lifted them up the screen): the item grows about its grid's
   centre by `HopLift` x `HopHigh` x `ItemView.HopSwell` (0.12), so about 19% bigger at its top next to the stomp and 7%
   far off, and shrinks back into its cells, twice. So that it seems to fly a little out of its cells (the user's call,
   the same day), its shape's shadow stays on them (`ItemView._liftShadow`, the `LiftShadow` layer of `ItemView.prefab`,
   order -1 under every other layer, `art.Shape`): kept at the cells' size against the swell, it falls
   `LiftShadowFall` (0.16) x lift cells down the screen and is as dark as `_liftShadowColor` (black, 0.4) at lift 1 and
   up, so a strip of it shows under the swollen item. The menu's and the HUD's ItemView copies (UIRoot, HudCanvas) have
   no such layer and draw none. A top star landed outside the belly (tray, shelf) counts every belly item `QuakeFar`
   5 cells off. Items up in a banner or still flying down are left out. No more shake than the
   landing's 8: the quake is the bounce. Lifted on its way down (`StopFly`) it stomps nothing.

**A black backdrop behind the banner** (the user's call, 2026-11-12). While a star-4 item is up in the banner,
`HudBanner` shows `Banner/Dim`, black at 0.93 on its Image, over the run and the HUD under the banner. It takes no
touch. It fades in over `DimIn` (0.2 s) and fades out over the last `DimOut` (0.3 s) of the item's `BannerHold`, so it
is gone by the time the item flies down. The item flies as a world sprite under the HUD and would otherwise be dark
under it. The showcase has its own `Dim`.

**No click meanwhile** (the user's call, 2026-11-12, star 4 and the top star). From the evolution's banner event until
its item has landed (`InBanner` or `FromBanner`), `HudView` turns on `HudCanvas/BlockTouches`. It is an invisible Image
over the whole canvas: a raycast target with colour alpha 0 and `cullTransparentMesh`, so it draws nothing.
`BellyInput` ignores a press over UI, so the belly, the tray, the shelf, FIGHT, pause and speed all wait. It sits
between `Frame` and `Showcase`; the showcase's own `Dim` takes every click while it is up. It goes off once the item lands, when the run
leaves, or after `HudView.BlockMax` seconds of screen time (`EvolveHold` + `EvolveFlyTime` + 0.5). That clock stops
while the game is paused and under the showcase, since `Time.deltaTime` is 0 then. The cap is there in case the item
never comes down, for instance under a tutorial hold.

Hold and flight run in `RunManager.Tick` with `Hop` and `Fly` (screen time, x2 in a fight). At x2 the banner leaves
with its item, so it shows about half as long. Lifted on its way down, the item stops flying (`StopFly`) and does not
slam. `LootManager.Drop` stops it too (a thief took it). Tests: `EvolutionGoesUpIntoTheBannerAndSlamsIntoItsPlace`,
`TopStarOpensTheShowcaseAndFliesDownWhenItCloses`, `ShowcaseClosesItselfWithNoPlayer`,
`TopStarBoosterPlaysItsBoostsWhenItLands`, `TopStarLiftedOnItsWayDownLandsNoSlam`, `TopStarLandingStompsAndQuakesTheOthers`,
`BannerFlightFrameAllocatesNothing` (banner and showcase).

## Boosts (the user's calls, 2026-11-06, from a reference video; not in the demo)

A **booster** is an item with a passive (`ItemDef.Passive`: the crown, the watch, the anvil, the target, the tome). It
buffs the active items touching it (`Bag.Recompute`: sharing an edge, or any of the 8 cells round each of its cells
from the evolution that has `Fx.Diag`; the tag ones only items of their tag). `Content/Boost` (`BoostView`, ticked by
`BellyView` after `DragView`) shows that. It replaced the demo's dashed gold ring and star on each item a drag would
team up with (`DragView.DrawSynergy`, `BellyGestures.Synergy`, `Drag/SynergyStar0..7`, all gone).

**Where it would land.** `BellyGestures.BellySpot` says where the held item would lie in the belly if let go now: its
own cells on `Gx, Gy` at a good place or a swap (the item it swaps with leaves: `replaces`; where that item goes is
not counted), or the cells of the belly twin it merges into (a star up; `replaces` too). False over the tray, the shelf or the field, and at a blocked place.
Before the drag begins (a press, a hold) `BoostView` takes
the cells the item lies on, if it is in the belly. The pure lists are on `Bag`, so the view and the tests share them:
`ZoneCells` (the open cells a shape on a spot reaches, not its own, an item on them or not), `CollectBoosted` (the
belly items a booster would buff from a spot; its reach at the landing star, `ReachesDiagonally`), `CollectBoosters`
(the belly boosters that would buff an item on a spot), `BuffValue` (what a booster gives, Greed included, as
`Recompute` adds it). `BoostListsMatchRecompute` checks the lists against `Recompute` for every booster at every star.

**Held (zone and arrows).** Like the merge lines, from 0.1 s after the press, fading in over 0.15 s:

- A held booster shows its **zone**: on every cell of `ZoneCells`, `Zone/Fill<i>` (`Fx/cell_glow`, the drop cells'
  sprite, `_zoneFill` gold at 0.45, its alpha dipping by up to 35 % at 5 rad/s) and `Zone/Frame<i>` (`Ui/box_frame`
  sliced, `_zoneFrame` gold, 6 px inside the cell). Over the items (1490 / 1491), so a cell with an item on it shows too.
  An **up arrow** (`Arrows/Arrow<i>`, `Ui/stat_arrow` in `_arrow`, the stats bar's green; x1.5 at a baked cell) bobs
  3 px on each item of `CollectBoosted`, its centre 0.24 of a cell in from the top-right corner of the item's top row.
  An item in the zone it would not buff (a bomb, an item of another tag) gets the square but no arrow.
- **Off the belly** (the tester's feedback, 2026-11-09: holding a booster outside the board showed nothing): a booster
  pressed in the tray or on the shelf, or dragged where `BellySpot` is false (over the tray, the shelf, the field in
  prep, a blocked belly spot), shows its whole reach round it as it shows: `Bag.ReachCells` (the cells round
  its own on its own grid, at its own star, not clipped to any grid), the same squares at its cell size, on its tray
  cells, round the ghost (`DragView.GhostPose`), or round its shelf spot, turned with its tilt about its grid's centre
  (`BellyLayout.LayShelf` / `BellyGestures.ShelfDrop`). No arrows (nothing to boost there), and none while it aims a
  spit. These squares go at 1780 / 1781 (over the tray, the shelf and their items, under the merge lines and the
  ghost); back in the belly they take the prefab's 1490 / 1491 again.
- A held active item over a spot where a belly booster would buff it carries the arrow itself, on the ghost
  (`Arrows/GhostArrow`, 1821, over the ghost's 1820; `DragView.GhostPose` / `GhostLifted`).

**Let go (motes, ring, number).** `FxKind.Boost` (`Feedback.Boost`) starts them:

- `BellyGestures` pushes it (`Code` 0) for an item that lands in the belly: a good place (`Drop`), and both items of a
  swap that end in the belly (`DropSwap`). The view plays what it gives (a booster) and what it gets (an active item
  let go next to a booster: the motes fly from the booster to it). A drop that goes back pushes nothing.
- `RunManager.Merge` pushes it (`Code` 1) for a booster a merge raised in the belly: it plays what it gives again, at
  its new star, 0.3 s after the merge (after its pop). A merged active item pushes nothing.

Each boost (a booster, an item it buffs) takes a slot (8; the same pair playing again takes its own slot back, else
the one furthest along): 5 motes (`Motes/Mote<i>`, `Fx/dot`, `_mote` cream, radius up to 7 px, over `Motes/Glow<i>`,
`Fx/glow_linear`, `_moteGlow`, 2.8x as wide), 0.06 s apart, each flying 0.42 s (smoothstep) on a quadratic bow from
the booster's middle to the item's, bowed 0.28 of the way out to one side (the next slot's to the other), fanned 0.09
apart and lifted 0.2. Where the first lands, `Rings/Ring<i>` (`Fx/ring_glow`, `_ring` gold) widens from 22 to 58 px over
0.35 s, and the number pops up over the item for 1.1 s: `Pops/Text<2s>` "+15%" (`_text`, the gain green; a copy of
`Drag/SpitLabel`, 30 px) with `Pops/Icon<2s>` before it (the info card's sword for damage, timer for speed, 30 px),
swelling to x1.2 in 0.12 s, rising 34 px from 0.3 of a cell over the item's middle, fading over its last 0.3 s. An
evolution's extra stat on the other stat is a second row (`Pops/*<2s + 1>`), 32 px higher and 0.12 s later; a second
boost on the same item goes over the rows already there. Everything follows the items as they lie; a boost whose
booster or item leaves the belly (lifted again, spat) stops. Screen time, x2 in a fight like the merge rings.

Tests: `DraggedNextToABoosterItIsBoostedThere`, `DraggedBoosterShowsItsZoneAndWhatItWouldBoost`,
`ReachIsTheRingRoundTheShape`, `HeldTrayBoosterShowsItsReach` (also no allocation),
`BoosterOverATwinLandsOnItsCells`, `NoBellySpotOverTheTray`, `DropInTheBellyPlaysItsBoosts`,
`DropThatGoesBackPlaysNoBoost`, `MergedBoosterPlaysItsBoostsAgain`, `MergedActiveItemPlaysNoBoost`,
`BoostListsMatchRecompute`; no allocation: `DragFrameAllocatesNothing` (the arrow on the ghost),
`BoosterDragFrameAllocatesNothing`, `BoostFlightFrameAllocatesNothing`.

## The item info card (the user's sketch, 2026-11-04)

Holding an item (or dragging it, or pressing a belly item while the belly is locked in a fight) shows
`Content/InfoCard` (`ItemInfoCard`; where it sits: see Touch, "Hold"). Let go, it does not vanish but fades out where it
was, the last item still on it, over `FadeTime` (0.25 s of screen time, so also through a pause; the user's call,
2026-11-05): `ItemInfoCard.Fade` multiplies the alpha of every part (the prefab's own colours read at the first fade; the
frame, the slot and the pills are coloured every frame).
A new press brings it back at full alpha at once. It
was the demo's `drawInfo` text lines ("DMG 26 EVERY 0.8s BUFF ... SPIT 86" and a "Star 4: ..." line); since
2026-11-04 it follows the user's UX sketch:

- **The type colour** (the user's call, 2026-11-05: tell the kinds of item apart): the slot is drawn in the item's
  type (since 2026-11-10 the slot alone, the GD's feedback: the whole card tinted by type read badly, so the card
  itself looks the same for every item), `ItemDef.Type` = its type (since 2026-12-15 its role, one of the six of "The
  item set" above, in the colours there; one pill), through `MimicPalette.ItemType`. Until then the tags were the GD's tag sheet (2026-11-06), in this order in `ItemTags`, in the sheet's hues
  softened the same day (the user's call: the sheet's neon green, cyan and yellow glared; Ranged is the old green
  again; Melee is royal blue since 2026-11-09, the user's call, until then a dark brown-red `#9c4636`; on 2026-11-10
  Melee and Defense swapped blues, the user's call: Melee takes the sheet's steel blue, Defense a light periwinkle
  `#7d95f0`; Magic is purple since 2026-11-10, the user's call, cyan `#3fb6c8` before; Defense is teal since 2026-11-11,
  the user's call: the periwinkle read as a second Melee blue; Boost is pink since 2026-11-12, the user's call: the
  yellow `#e8c440` block hid the yellow star row): Melee `#3d85c6`, Ranged `#5cb848`, Magic
  `#9b6ad8`, Defense `#2fae9a`, Boost `#d0559e`, Explosion `#f08a2e`, Heal `#e06666`, Holy `#e9e1c6` (cream); none tan. (The sheet:
  `#a52a2a`, `#00ff00`, `#00ffff`, `#3d85c6`, `#ffff00`, `#ff9900`, `#e06666`, `#f3f3f3`.) The demo's beast and blade are both Melee (the Fang is
  Melee, so the Anvil buffs it too), guard is Defense, gold Boost (the sheet's Resource, renamed 2026-11-09: the War Crown
  and the Golden Pocket Watch boost their neighbours, they are no resource), boom Explosion. These are the colours the belly
  blocks are baked in (`item_art.js` `TILE`), so the card matches the item's block; `MimicCatalogBuilder.TypeHex`
  holds them again, keep the two in step. The slot's border takes it (the evolve aura from star 4 instead)
  and the slot is `_slotColor` mixed `_slotTypeMix` (0.3) toward it. The card's frame is `_frameColor` (a muted
  gold, `#d6ad61`) for every item (the evolve aura from star 4), on the plain dark `Ui/panel_fill`; the type wash over
  the fill (`Ui/panel_wash`, 2026-11-05) was dropped with the feedback (the sprite is still baked, unused). The Designer's Colour shows this same type colour (read only).
- **Slot** on the left, 112 px: `Ui/box_fill` + `Ui/box_frame`, with the item's picture alone in it (`Bare`: no tile
  block, so no second frame inside the slot, the user's call 2026-11-06; nor the evolve ring, sweep or aura, the slot's
  border takes the aura colour; `NoStars`: no pips or badge, the stars are by the name) as big as it fits (cell at
  most 80 px, inside the slot's 14 px inset). The two boxes are
  baked (`jobs_ui.js`, white, r 12): the pack's frames are Tight-mesh sprites, which a `SpriteRenderer` cannot 9-slice
  (only their corners draw).
- On its right, **the name and its stars**; under them **the numbers as icon chips**, left to right, only those the
  item has: attack (`ItemIcon_Gear_Sword`, `ItemFiring.ItemDamage`) or heal (`ItemIcon_Skill_Health`) or shield
  (`ItemIcon_Gear_Shield_Metal`), cooldown (`ItemIcon_Timer_Gold`, `ItemFiring.ItemCooldown`, "0.8s"), armor
  (`ItemIcon_Skill_Defense`, as `Bag.Armor` counts it), the coins a Resource item makes after each wave
  (`ItemIcon_Coin_Gold`, "+4", as `RunManager.PayResources` pays them; 2026-11-19), spit (`Icons/ui_spit`) and, last,
  for an item that hits (the sword chip), **the crit chance** (`Icons/mut_critrate`, the Lucky Hits icon; the user's
  call, 2026-12-14): `RunManager.CritChance`, Lucky Hits alone, as `DamageSystem.Hit` rolls it on every item hit,
  so the same for every item, "0%" too. Each other
  number at the item's star from
  `ItemDef.At` (typed per star in the Designer, or the star rules). Sword and shield are the stats bar's icons. The
  prefab has 5 chips (`ChipIcon0..4` / `ChipValue0..4`). A chip that would run past the card's right padding starts a
  second row 40 px lower (`ChipRows`, `ChipRowStep`) and the description goes down with it: a buffed attack, a
  buffed cooldown, spit and crit do not fit one row.
  **A buff from the neighbours** (the user's calls, 2026-11-13: the band's "Buff +15% Damage" line read as the item's
  description, and the number without the buff followed by "+15%" made the player work it out): the number it changes
  is the one it gives, as the hits and the stats bar count it, in `_gainColor` (green), with the buff after it in
  brackets at `BuffNoteSize` (75 %): the damage `ItemFiring.OwnDamage(it, dmgMul)` "16 (+15%)"; the cooldown `ItemCooldown(it, spdMul)` "1.9s (-15%)", how much shorter the buff makes it
  (for +18% speed; a "+" by a timer read as slower). The buffs are the item's `DmgMul` / `SpdMul` on a hold, and while
  dragged the ones it gets where it would land (`RunManager.HeldBuffsIf`; none over the tray, the shelf or the
  field), so the number turns green and goes up as it nears a booster; a change refills the chips alone. Then **what it
  does** (the evolution's text from star 4), 24 px on up to two lines, shrinking to 22 to fit. The top part is as tall as the slot
  needs (148) or as the description's lines need (30 a line), whichever is taller. Tag pill names are 22 px.
- **The tags** (the GD's mock-up, 2026-11-06): every tag of the item (`ItemDef.Tags`, in `ItemTags` order, so the
  type first; the Holy Candle shows Heal and Holy) as a pill in the tag's colour, right-aligned at the bottom right of
  the top part (`PillBottom` 10 px over its bottom, 30 px tall, 12 px in from each end, 8 px apart). A pill is
  `Ui/box_fill` placed by `SpriteFit.ContentRect` (`Fx/pill` was tried: its slices cover its whole height, so a taller
  pill has no middle row and shows a dark band). The name is `_tagTextDark` on a light tag (relative luminance over
  `DarkTagTextAbove` 0.35: Ranged, Magic, Boost, Explosion, Holy) and `_tagTextLight` on a dark one (Melee,
  Defense, Heal). When a description line would run under the pills, they go under the description instead
  (`HeadHeight`: the top part grows to the last line + 6 + 30 + 10). The prefab has 3 pills (`TagPill0..2` /
  `TagText0..2`); an item with more tags shows the first three.
- **The band** (`Ui/box_fill`, white 8 %: a grey strip on the dark card, as the sketch's; black read as nothing; inset
  10 px), only when it has
  something to say: what a passive gives its neighbours ("Adjacent +27% Damage", "Adjacent Magic +63% Damage", the
  star's `Star.Buff`), the "+n%" in `_gainColor` (green). The buff an active item gets from them was a second line
  ("Buff +15% Damage +18% Speed") until 2026-11-13; it is on the chips now. With no line the band is off and the card
  is shorter. The card keeps its bottom on the jaw, so a taller card reaches higher.
- **A buff item names the tags it buffs in their colour** (the user's call, 2026-11-11): the tags of
  `PassiveDef.ToTag` (Anvil: Melee, Tome: Magic, Target: Ranged) are drawn in the tag's colour (`MimicPalette.ItemType`,
  the colour of their pill and of those items' blocks), on the band ("Adjacent **Melee** +40% Damage") and wherever the
  description says the tag as a whole word, any case (`BuffedTagWords`). The Coin and the Gem buff every item
  (`ToAll`) and name no tag. On the dark card a dark tag colour is brightened, hue and saturation kept, just far
  enough to reach `_tagWordMinLuminance` (0.4; `TagWordColor`); one still too dark at full brightness gives up only
  the saturation it must. Mixed toward white it read washed out (the user's call, 2026-11-11). Melee `#3d85c6` reads
  as `#57afff`, Magic `#c494ff`, Heal `#ff8686`, Defense, Ranged, Explosion a little brighter; Boost and Holy as they
  are. The pills keep the tag's own colour. The description's TMP
  has Rich Text on for it (it was off and showed the `<color>` tags as text).

The next evolution's line ("Star 4: ...", "FULLY EVOLVED") was dropped with the sketch. Everything is laid out from
the constants at the top of `ItemInfoCard` (logical px); the prefab holds the sprites, fonts and colours. The numbers
are read when the card first shows an item (or the item's star changes), as before.

## Hexes: from the cast to the hit (the user's call, 2026-11-11; the demo's warning alone read unclear)

A foe's hex (`HexManager.CastOnBelly`) waits `Dur` (`Warn`, 1.8-2.2 s) on the belly, then lands. The sim is the
demo's; everything below is view only and reads `Hex.T / Dur`, so it pauses and runs x2 with the fight.

| Beat | On the caster (`FoeView`, [field-view.md](field-view.md)) | On the belly (`HexView`, `BellyView`, `BellyFxView`) |
|---|---|---|
| Cast (T = 0) | Its rune ring (the hex's own `tele_<id>_rune`) opens behind it, easeOutBack over `_castOpen` 0.3 s, in a glow of the hex's colour | The warning stamps in: fades up over `_appearTime` 0.18 s, its icon pops from x1.8 over `_iconPopTime` 0.35 s. `hex` sound |
| Channel | The ring turns, the glow pulses faster as the hex runs out (`_castPulseFreq` 6 + up to `_castPulseRamp` 18 rad/s). It marks who to kill: a normal foe's hex breaks with it | The demo's warning (pulsing fill, countdown arc, rune, icon) and the dashed tele line from the caster's ring (`FoeView.CastPoint`, its body centre as last drawn) to the warning's centre (`HexView.Centre`; the demo's ran to the first cell) |
| Release (last `HexView.ReleaseTime` 0.4 s) | The ring grows to x`_castFlare` 2 and fades, the glow with it | The spell flies down the tele line as an orb (`Orb`, `glow_linear` in the hex colour, `_orbFromR` 20 to `_orbToR` 48 px) carrying the hex icon (`OrbIcon`, 22 to 36 px), speeding up (`u²`), and reaches the centre as the sim lands the hex. Only the line ahead of it is drawn (the curve split at the orb). The fill brightens |
| Hit | | `StoneBurst`: the cells flash in the hex colour and fade through `_stoneColor` over `_stoneLife` 0.5 s, and a ring burst on the warning's centre in the hex colour. `stone` sound, shake when an item was hit |
| Broken (a normal foe's caster died first) | The float "spell broken" | `HexBroken` (not in the demo, `HexManager.Tick`): the cells flash out in the spell-broken colour over `_brokenLife` 0.45 s with a ring burst; `shield` sound. The demo's warning just vanished |

The warning's fill (block or cells) is drawn under the items as in the demo, but its border, rune ring, countdown
arc and icon are over them (1480-1483), so the area stays marked over the items it will hit (the demo's border hid
under them). A boss's hex outlives its caster: with the caster gone there is no line, no orb and no ring, and it
lands as before. `HexTests` (land / break events) and `BellyViewAllocationTests.HexInFlightFrameAllocatesNothing`.

## Thefts: the item flies up to the thief (the user's call, 2026-11-13; the demo's item just vanished)

A thief at the mouth (`EnemyManager.Steal`) or a boss's rob (`EnemyManager.Rob`) takes a belly item. The sim is the
demo's; it also pushes `FxKind.Stolen` (`Feedback.Stolen`: the item, its old `Gx` / `Gy` in X / Y, the cells it
left). Everything below is view only and runs on `Run.Time`, so it pauses and runs x2 with the fight.

| Beat | On the belly (`BellyView`, `BellyFxView`) | On the thief (`FoeView`, [field-view.md](field-view.md)) |
|---|---|---|
| Taken (T = 0) | The cells it left flash in `_stolenColor` (red) and fade over `_stolenLife` 0.9 s, with a ring burst on their centre. `steal` sound and the toast, as before | The "!!" flee mark, as before; the carried item is not drawn yet |
| Flight (`ItemFlight.StealTime` 0.55 s) | `ItemFlight.Steal`: the item (bare picture, no tile block) rises out of its cells swelling x1.2 in the first quarter, then is yanked up to the thief's hand (`FoeView.CarryPoint`), faster and faster (`v²`), shrinking to the carried picture's size (`FoeView.CarryBox`) and turning 25 degrees. It is drawn on a bag `ItemView` the bag leaves free (a theft always frees one), in `ItemFlight.Order` over the jaws | |
| Landed | | The carried item shows with one swell, x(1 + `_carryPop` 0.45) and back over `_carryPopTime` 0.25 s; then its glow throbs up to x(1 + `_carryPulse` 0.3) at `_carryPulseFreq` 9 rad/s while it is held. Drawn bigger than the demo's (`_carryIconSize` 1.4, `_carryGlowR` 1.2) |

A flight stops at once when its thief lets go of the item (killed mid-flight: the item falls on the floor; a stolen
booby bomb that went off) or the run leaves. Up to four fly at once (`BellyView.MaxThefts`). `HexTests.AThiefsTheftTellsTheBellyWhatLeftAndFromWhere`.

## A reward card's item flies in from the card (the user's call, 2026-12-09; it just appeared in the tray)

A tap on an ITEM or MERGE card ([ui.md](ui.md) "Reward") reads the card's picture as it shows (`RewardCardView.Icon`,
its world corners into the overlay's `_frame`, `UIRoot/ToastFrame`, whose top centre is the logical frame's) and
calls `MimicGameManager.PickReward(index, from, box)`. `RunManager.PickReward` puts the item where it always did (the
tray, else the belly, else the shelf), then `ItemInstance.StartFromCard`: a flight (`Fly`, as a swap's) from the
picture's centre, `CardFlyTime` 0.6 s, bowing `CardFlyArc` 1 cell high and turning from upright to its own turn.
`FlyBox` (the picture's longer side) makes `ItemFlight.Apply` start it as big as the picture showed and shrink it to
its cells on the same smoothstep as the move (times the bow's swell). The overlay hides on the same frame, so the
item seems to leave the card. It draws in `ItemFlight.Order`, tile and all. Landing (`RunManager.Catch`, when `Fly`
runs out with `FlyBox` set): the picture pops (`Pop` = `CardLandPop` 1, as a shot's) and `sfx_place`. A mutation card
flies nothing; a pick with no picture (bots, tests: `PickReward(index)`) puts the item there at once. Lifted on its
way (`StopFly`) it lands no pop. `RewardPoolTests.APickedItemFliesInFromItsCard`.

## Building

- The prefabs are edited by hand (the builders were retired on 2026-10-29). Never delete a prefab to make it
  again: a new GUID leaves a missing prefab in the scene.
- **Tools > Mimic > Art Tables > Refresh Belly Art** re-lists `BellyArt.asset` from the baked files (the items
  from `Art/item_sprites.json`, which the bake writes). Run it after a re-bake that adds an item, changes a
  shape or adds a hex kind.

The root `BellyView` takes `MimicGameManager`, `FeedbackRouter`, `FpvEye` and `Camera` from the scene (wired on the
scene instance). Everything else (palette, art, children) is wired in the prefab. Colours are the demo's,
authored on the prefabs; no script builds a colour.

## How it runs

`BellyView` is the only `Update`/`LateUpdate` (`[DefaultExecutionOrder(100)]`, after the router):

1. `Update` polls `BellyInput`: legacy touch and mouse, then the camera, then the root's local space, then
   logical px. It ignores everything while `MimicGameManager.IsPaused` and ignores a press that starts over UI. A
   press no item takes goes to the stats bar (`MimicStatsView.Press`, its tooltips).
2. `LateUpdate` draws from the run: `ChestView`, `HexView` x8 plus the tele lines, the bag `ItemView`s,
   `BellyFxView`, `TrayView`, `ShelfView`, `DragView`, `BoostView`, `ItemInfoCard`. Animation time is `RunManager.Time` (the demo's `G.time`),
   so it stops on pause and doubles at x2 speed. In the Menu phase only the ground shows.
   The ground is two sprites: `Stage` (720x1280 over the frame) and `StageBelow` under it, because on screens taller
   than 9:16 `FrameCamera` shows the spare height below the tray. Both are `Slime/ground.png` tinted in the prefab
   (since 2026-12-15; until then the chapter's stage picture, `BellyArt.Stage`, with the red carpet, `Chest/Carpet`,
   under the chest; `BellyArt` still lists both, nothing draws them).
3. The router hands over `Sparkle`, `Evolve`, `MergeFx` (rings that follow the item into the tray),
   `StoneBurst` / `HexBroken` (glowing cells and a ring, copied out of `Feedback.Cells` inside the handler; see
   Hexes), `Grow` / `TrayOpen` (the cells'
   unlock, see the tray) and `Boost` (`BoostView.Play`, see Boosts).

Views keep no per-item state that outlives a frame, so an `ItemView` can show a different item every frame.

## Touch (BellyGestures, a 1:1 port of ui.js)

| Gesture | Result |
|---|---|
| Tap an item | `Bag.TryRotate` / `TrayGrid.TryRotate` (turn, nudged if it must), or `bad` + float "stuck!" (`FloatKind.Jammed`). The nudges are `ShapeMath.TurnNudges`: the demo's eight first, in its order, then every other spot where the turned item still covers one of its own cells, nearest its middle first (bug 26, 2026-11-13: the demo's eight missed some, so a bow standing in the tray's last open column with a potion left of its top was "stuck!" though the cell left of its foot was free; `TrayItemAtTheEdgeLiesDownOnTheRowThatIsFree`, `BellyItemAtTheEdgeLiesDownOnTheRowThatIsFree`). A shape the same after a quarter turn (1x1, 2x2: `ItemDef.Turns` false) never turns: the tap does nothing, and `ItemInstance.SetRot` keeps it at 0 everywhere (tray spots, auto-place, swaps, old saves), so its picture never turns either (the user's call, 2026-11-05) |
| Touch a petrified item | `bad` + float "stoned!" (`FloatKind.Stoned`), nothing picked |
| Tap a number on the stats bar (no item there) | Its tooltip, until the next press (see The stats bar, "Tooltips") |
| Hold 380 ms without moving | Item info card until release (no rotate on release), then it fades out where it was (see The item info card), just over the slime (`ItemInfoCard`: its bottom `OverHero` 100 px over `Fpv.ViewBot`, 86 over the Mimic's teeth until 2026-12-15; the user's call, 2026-11-04, it was at the top of the screen). During a drag it stays there until the ghost reaches up to it (`DragView.GhostTop`), then goes down over the belly (`TopLow` 924) out of its way. While the card (fading out too) or a drag is up, `MimicGameManager.ItemHeld` is true and the HUD hides the prep wave preview, which would cover both |
| Move 12 px | The item lifts out of the belly (`place` sound) and is drawn `DragLift` above the finger. Between waves only: in a fight nothing is touched (2026-12-15) |
| Release over the belly | Merge into an identical item under the lifted point (over a twin, in the belly, the tray or on the shelf, the ghost shows turned the way the twin lies, as the merged item will: `BellyGestures.EvalDrop` sets the twin's `Rot`, and the next frame's `EvalPlace` turns it back to `_dragRot`; the user's call, 2026-11-23), else swap with the item under it where both fit (below), else place if it fits, **turned to fit** (`place`, mouth opens 0.4), else swap with the one item in the way (below), else `bad` and back. Turned to fit (not in the demo; the user's calls, 2026-11-09, belly and tray alike, `BellyGestures.TurnToFit`): where the held item does not fit at the player's turn (`_dragRot`: its own, or R), it tries the others, upright, a quarter clockwise, a quarter back, upside down (`RotPreference`), each centred on the lifted point, and takes the first that fits at once, so the ghost, its cells, the boost zone and the stats bar show how it will lie. A sword lying in the tray with no three free cells in a row under it stands up into three in a column; since its cells are the same at turns 0 and 2, and at 1 and 3, it stands blade up and lies blade right, never upside down. Where nothing fits it shows at the player's turn. Wherever it does not fit it turns back, and a drop that goes back (`Restore`) goes back at that turn. `ItemTurnsToFitTheBelly`, `ItemKeepsItsTurnWhereItFits` |
| Release on another item (belly or tray; not in the demo, the user's calls: 2026-11-05 a copy of itself, 2026-11-11 any item) | **Swap** where both fit (`BellyGestures.FindSwap`, `RunManager.CanSwap`: any item, any stars, not petrified). Twins that can merge merge instead; ★5 twins, with no merge left, swap. The other item is the one under the lifted point or, where the held item fits under it at no turn, the one item alone its cells would land on, the rest open and free (`SwapWithBlocker`, each turn in `TurnToTry` order; the user's screenshot, 2026-11-11: a 2x2's centre is the corner between four cells, so held half over a 1x2 standing at the belly's edge it was on the free cell beside it, and the drop was only blocked). When that one item is a twin it can merge with, it is a merge, never a swap (the user's call, 2026-12-14: held in the gap of an L-shaped pickaxe twin, or just off a twin in a full belly, it showed "SWAP"; `TwinInTheWayMergesNeverSwaps`). The held item lies over as many of the other's cells as it can, and the other over as many of the cells the held item left, in the belly or the tray it came from (a shelf item's partner goes to its shelf place, `PutBack`); each turns if it must, never on the other, on open cells free of anything else. Ties go to the held item at the player's turn (`TurnToTry`), centred nearest the lifted point, and to the other at its own turn, centred nearest the middle of the cells it takes. So two items of one shape (a copy, a bow and a tome) take each other's cells exactly, and a bow on a dagger lies over the dagger's cell and a free one next to it while the dagger takes one of the bow's. Where there is no such pair of places it is not a swap: the drop works out as over any item (turn to fit, the first tray spot, else `bad` and back). If the other's place is gone at the drop it goes where a cancel would. `place` sound, mouth opens 0.4 when the held item goes into the belly. Drawn as a merge: gold ring, glow, and the tag "SWAP" + star + the held item's star over the other (`MergeTag.Show(..., swap)`, `DragView` in the belly, `TrayView` in the tray), with the held item's landing cells green and the cells the other goes to in `DragView._swapTo` (gold, `Drag/DropCell4..7`; none for a shelf item's partner). `DifferentItemsSwapPlaces`, `BiggerItemLiesOverTheOtherWhichTakesItsOldCells`, `SameShapesTakeEachOthersCells`, `HeldHalfOverAnItemSwapsWithItThoughTheHeldPointIsBesideIt`, `NoSwapWhereTheOtherCannotGoBack`, `BellyItemSwapsWithAnotherTrayItem`, `ShelfItemSwapsWithAnotherBellyItem`, `SwapPreviewKeepsTheBellysOrder`, `SwapDragFrameAllocatesNothing`. **They move there** (the user's call, 2026-11-11): `DropSwap` starts a flight on each (`ItemInstance.StartFly`: `Fly` seconds left of `FlyFor`, from `FlyX, FlyY`, the logical px its grid's centre showed at, `FlyArc` cells of bow, `FlyTurn` degrees of turn). The held item settles in from where its ghost was (`SwapSettleTime` 0.16 s, a 0.12-cell bow); the other hops over from its old cells (`SwapFlyTime` 0.32 s, a 0.55-cell bow, swelling up to 1 + 0.25 x bow at the top) turning from its old turn to its new one the short way. `ItemFlight.Apply` moves the pose of the views that draw items where they lie (`BellyView`, `TrayView`, `ShelfView`): the centre eased (smoothstep) from there to where it lies, lifted on the bow, the leftover turn as `Tilt`. While it flies its `ItemView` draws at `ItemFlight.Order` (1760, `ItemView.SetFlying`: over the belly, the tray and the shelf, so a tray item flying into the belly does not pass under the tray board; under the drag), then back at its own order. `RunManager.Tick` runs `Fly` out with `Hop` (screen time, x2 in a fight); lifting the item again ends it. A shelf item's partner flies to its shelf place, keeping its toss's tilt from the start. `SwappedItemsFlyToTheirPlaces`, `SwappedItemTurnsOnItsWay`, `SwapFlightFrameAllocatesNothing` |
| Release over the shelf (the held centre past `BellyFrame.ShelfY - 6`) | Onto the shelf where it shows, or into a shelf twin under it (see The shelf). The tray this row was about went on 2026-12-15 |
| Release above `SpitLineY` (over the field) | Back where it came from. Until 2026-12-15 a fight spat it there (`RunManager.Spit`, the aim's arc and landing ellipse) and prep put it on the shelf, which was in the field then |
| Cancel (phase ends, pause, app loses the finger) | Back to its cell and rotation (belly or tray), else the first tray spot, any fit in the belly, or the floor |
| Prep only: press an item on the shelf (not in the demo) | Picked on top under the finger (`BellyLayout.ShelfPickAt`); hold = info card, tap = nothing. The drag holds its floor entry (`LootManager.Hold`, `FloorState.Held`: its place stays, empty) and drops like a tray item: belly, merge, a tray spot, then `Take`. On another item, or over a tray item that alone is in its way, the two swap (`PutBack`: that item takes the shelf place). It is held where the finger took it, in every zone (no `DragLift`). With its centre over the board its zone is `Shelf` and it merges into a shelf twin under it (see The shelf: "Merge on the shelf"), else lies on top where it is let go (`Reshelve`, "Arranged by hand"); under the board but above `SpitLineY`, `None`. Let go there or anywhere else it cannot go, it goes back to its place as it lay (`PutBack`). A leftover past the shelf has zone `None` over the field (unless over a shelf twin, which it merges into) and goes back to its place on the floor. Leftovers past the shelf's 20 stay on the floor and are picked within 48 px of their picture, projected with `FpvEye` (`Down` takes `camX`, `bob`). In a fight nothing takes floor loot: it waits for the wave's end (The shelf; the demo's tongue took it) |
| R while dragging | Rotate the held item (keyboard, editor convenience; not a 1x1 / 2x2). It turns the player's turn: over the belly or the tray it is still turned from there to fit |

`BellyView.Gestures` exposes the gesture object. Tests drive it with logical points (`Down / Move / Tick / Up`)
and read the run.

## Draw order

Bands from `SortingBand`: ground 0, the slime 1000-1002 and what leaves an item in a fight 1050-1099 (`ItemShots`: shots,
thrown weapons, a chain's first bolt), the jelly board 1101, stats strip 1105-1107, slots 1200, hex fills 1210 (under the items, as in the
demo), items `1300 + i` (one `SortingGroup` per item, so the order is item by item like the demo), hex borders, rune,
countdown arc and icon 1480-1483 (over the items, see Hexes), the boost zone 1490-1491
(fill, frame: over the items), cell glows and rings 1500-1511, boost arrows 1516, boost mote glows and rings 1517,
motes 1518, boost numbers and icons 1519, tele lines 1520, a hex's spell in flight 1525-1526 (orb, icon), shelf 1700-1729 (rings on shelf items 1730), a swap's items in flight, a top-star item coming down from the evolve banner and the items on their way to or from the fight, or dashing out, 1760 (`ItemFlight.Order`), the boost zone off the belly 1780-1781, merge lines 1790, drag 1800-1820 (the boost arrow on the ghost 1821), info card
1849-1856 (shadow, fill, wash, band and slot, frame and slot border, item, stars and chip icons, texts), the stats
bar's tooltip canvas 1860. Inside an item: rays, aura, merge glow and full-charge glow, block, evolve ring, the top star's rim comets (order 6), sweep
(`SpriteMask` from the item's `_shape`, custom range inside the group), picture (its shadow, or its evolve glow,
behind it), the grey picture of the charge (`ChargeMask`, custom range 8-9: `IconEmpty` alone), pips / badge,
stone, flash, plague, the NEW tag (21), and in a fight the buff badges (22-24: glow, disc, picture). The stone layer wears the coat of the hex that stunned the item (`ItemInstance.StunLook`,
`BellyArt.ItemLayers.Coat`: stone, ice, mud, roots or blood, 2026-12-08 / 2026-12-10; see [sim.md](sim.md) "Hex coats"). The plague layer (the
shape tinted, the specks, the corner mark) is drawn in the sick hex's style (`ItemView` `_plague`, `_frost`, `_mud`, `_spore`, `_blood`:
`SickStyle` tint, speck colour, mark sprite, speck speed; negative = the specks drift down, the frost's snow).

## Charge

In a fight an active item's picture fills with colour from the bottom up as it charges. `IconEmpty` is the
picture again in `Mimic/SpriteGrey` (luminance x `_chargeEmptyColor`) over the coloured one, shown only inside
`ChargeMask`: `Fx/square` stretched from above the picture's box down to the charge line, which climbs that box
(swollen by a pop, so a shot's swell does not show colour below the line). At a full charge the grey copy and
the mask are off and the shape's glow pulses gold behind the tile (`_chargeFull`, the merge glow's sprite). A
petrified, passive or out-of-fight item draws neither. Each filling item costs the mask's two stencil draws
plus the grey picture's draw.

## Differences from the demo

- Canvas `shadowBlur` is approximated with baked blurred sprites: a pulse of the blur becomes a pulse of
  alpha (aura, full charge). The picture's drop shadow is the picture tinted black and offset, with no blur.
- The demo's emoji icon (sized to the cell, at the cells' mean) is a picture over the whole shape. The tray no
  longer enlarges small icons (`iconMin`): items lie on its grid at its cell size.
- The demo's tray was a row of slots, one item each (`trayCap` 4 to `trayMax` 6, +1 per Long Tongue / talent level).
  Here it is a 2 x 6 grid opened by column (see The tray); `TrayCap` / `TrayMax` count columns.
- The demo's charge ring round the icon is the picture filling with colour from the bottom (see Charge), and
  its gold full-charge ring is the shape's glow behind the tile.
- A star-4 / star-5 item's evolve outline (`shape_*_ring`) reaches cs x 0.035 outside the tile, not the demo's
  cs x 0.1 (about 5.6 px across instead of 11.3 at an 88-px cell), and its aura stroke (`shape_*_glow`) is cs x 0.05
  wide, not 0.08 (the user's call, 2026-11-04: the border read too thick). Both are baked (`jobs_items.js`), so the
  menu's items match.
- Neither evolved star draws the demo's rotating rays or orbiting sparks (the user's calls, 2026-12-04: the halo was
  blinding, the white dots circling star 4 were noise). Star 4 keeps its pulsing gold aura glow. The top star (5) wears
  **FX_CardRimLine** (`ItemView.DrawAura` / `DrawRim`; the user's call, same day, after a glowing card frame):
  - its rainbow evolve ring;
  - a steady rainbow bloom, the shape's aura stroke with no pulse (`_rimBloomAlpha`);
  - two short light streaks running round the tile's edge, half a lap apart, each 12% of the outline long
    (`_rimTrail`; the user's call: 30% looked odd, back to short). They are tapered at both ends and wear the ring's own colour as it
    cycles, core included, only a little lit toward white (`_rimWhite`). The user's call: the white core must change
    colour too, like the reference cards.
  The streaks are the `_rimDots` renderers (16 on the prefab, 8 a streak, head first). Each is `Fx/glow_linear`
  stretched along the edge, overlapping the next, additive (`Materials/FX_CardRimLine.mat`), at order 6, over the
  ring. `BuildRim` traces their path once per bind, from `it.Cells`: the block's own outline, the cells inset by the
  bake's `TILE_PAD` (4) with convex corners rounded by `TILE_RAD` (11). Nothing allocates per frame. Speed and
  thickness are `_rimSpeed` and `_rimDotRadius` on the prefab.
  The sweep and the glow behind an evolved picture stay for both.
- Dashed lines (tele lines, merge lines, spit aim) are pill sprites from a pool. The demo's dashed synergy rings and
  stars on the items a drag would team up with are gone: see Boosts. The hex borders are
  baked, so their dashes do not scroll.
- Text is English ASCII: "MERGE" / "EVOLVE" / "SWAP" + star sprite, "SPIT! 26", "LOOT". On the info card, numbers on icon chips (a buffed number green with the buff after it: "16 (+15%)", "1.9s (-15%)") and the band's "Adjacent [Tag] +n% Damage / Speed" (see The item info card). The description shrinks to fit its two lines instead of
  running past the panel.
- An item's `Pop` (the swell after a merge or a shot, x1.22 per unit, a merge sets 1.5) settles in every
  phase: `RunManager.Tick` settles the tray always and the belly outside a fight (`ItemFiring` does it in a
  fight, as the demo). The demo settled it only in a fight, which was harmless on a half-cell emoji; our
  picture fills its tiles, so a merge in prep left it a third too big over the cells around it.
- A manual `Camera.Render` in edit mode needs `SortingGroup.UpdateAllSortingGroups()` first, or no item draws.
