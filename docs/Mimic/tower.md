# The Tower (on screen: "Endless Dungeon")

> **Switched off on 2026-12-15** (the user's call, with the slime stage menu): the Modes button is gone and
> `TowerManager._enabled` is off on UIRoot, so the Tower never opens. Everything below still holds once `_enabled`
> is ticked again ([ui.md](ui.md), "Play tab: the stage").

**The name the player sees is "Endless Dungeon"** (the user's call, 2026-12-09: the popup's ribbon, the Modes card, the result's sub line, the
"could not be entered" toast). "Tower" stays the name in code, saves, analytics, cheats and this doc, so nothing already saved or
wired moves.

A second game mode (the user's call, 2026-12-07): one wave a floor, floor after floor. Each **climb** starts on a fresh kit
of attack items and three draft picks, fights the floor it stands on, and goes on to the next floor with the same build.
**The floor reached is kept; the build lives until the Mimic dies** (2026-12-09: a win may be left with Home and carried on later
from the Tower popup, Next Dungeon). A ticket pays for a new climb; the floors of a going climb are free.

Code: `Core/RunManager.Tower.cs` (a partial of `RunManager`), `Meta/TowerManager.cs`, `Data/Rules/TowerRules.cs`
(`Rules.Tower`). Tests: `TowerTests`.

## The rules, as the user set them

| | |
|---|---|
| Start | the belly (6 x 4, all 24 cells) and the tray (all 6 columns) open, with the kit in them |
| Kit | attack items only, **at stars 2 and 3, the aim a star 5 item**, **the weapons drawn at random for every new climb**. `TowerRules.Kit` is three slots: star 3 x4, star 3 x2, star 2 x4 copies, half in the belly and half in the tray (four star 3 copies merge into a star 5); each slot gets a different weapon from the pool of **weapons the player has collected in the Encyclopedia** (below). A kit star stays under the evolution's (4). Next Battle keeps the climb's weapons; a resumed climb has the ones it saved |
| Picks | 3 draft sets in a row before the first prep; each is `Rules.Reward.Cards` (3) cards, one of them an item (an attack item), two mutations |
| Fight | ONE wave, the floor's: **one boss and 45 other foes, coming twice as fast as the chapter's wave sends them** |
| Drops | **foes drop coins, no items** (a foe pays `TowerRules.FoeCoins` as it dies, a boss 10x); no Rapid Fire and no x2 coins for now |
| Win | coins (growing with the floor) + a random Equipment item, **and, on every other floor, blueprints** (the Equipment items' level-up material: 1, 1, 2, 2, 2, 4, 4, 4, ... 10, then +2 every 3 paying floors, each of a slot type at random), **no XP**; the floor is kept, the result opens |
| On | the result has two buttons: **Next Battle** (free; the next floor's fight starts at once, the foes harder, the build as it is) and **Home** (the main menu, the climb kept) |
| Home | the climb is **saved** (its own slot, `SaveFile.Tower`): the Tower popup then says **Next Dungeon** and carries on with the build, free |
| Loss | the climb ends (the save goes): the floor stays what it was, the build resets, the next climb is a new one (Play: fresh weapons, 3 picks) |
| Tickets | **1 for a new climb (Play)**; the floors of a going climb cost `ContinueTickets` (0, free), from Next Battle and Next Dungeon alike; one ticket comes every 8 h (`TicketMinutes` 480), at most 3 stored; a rewarded video gives one while the store is not full |
| Open | after chapter 4 is won on Normal (`AfterChapter` 4; the user's call, 2026-12-14, it was 3, with Quests and AFK); **until then the Modes button shows locked ("Unlocks after beating Chapter 4") and its unlock plays the reveal onto it** (below) |

## Floors

**What a floor sends.** The foes are the chapters': floor f takes the mix of wave `(f-1) % 10` of chapter `(f-1)/10 % 4`
(`TowerRules.ChapterOf` / `WaveOf`): floors 1-10 chapter 1's ten waves, 11-20 chapter 2's, 21-30 chapter 3's, 31-40 chapter 4's,
then round again (floor 41 is chapter 1's first wave's mix). `RunManager.BuildFloorWave` makes the floor's own `WaveDef`
(`CurrentWave`, which `StartWave` and the wave preview read; the chapter's is not touched):
- the chapter wave's **normal lines scaled to `Foes` (45) in all** (every line keeps at least one foe and each is rounded, so a
  floor sends 44-48 of them: **about the same count on every floor, it does not grow with the floor**; measured on floors 1-40),
  their times and gaps divided by `SpawnSpeed` (2), so the foes come twice as fast as the chapter's wave sends them (the user's
  call, 2026-12-09: the first design, 16 foes at the chapter's pace, was thin; then 30; then 45, half as many again). The foe pool
  holds 72 (`EnemyManager`'s prewarm, in Gameplay.unity, BotLab.unity and `GameRig`) and a dead foe stays in it until the next wave
  starts, with the boss and any summons on top; the sweeps below never ran it dry, and if it does the pool makes one more foe and
  warns (a small hitch), so raise the prewarm if a deep climb logs it;
- **one boss, and the bosses rotate every two floors** (the user's call, 2026-12-14; it began 2026-12-09 as one boss a floor from a
  pool that grew a chapter every ten floors, floors 1-10 the Paladin and the Hero alone), `BossDelay` (4 s) after the last of the
  other foes comes (`RunManager.PickBoss`, in `BuildFloorWave`). The rotation is the bosses of the chapters the Tower opens after
  (`AfterChapter` 4: Paladin of Light, Legendary Hero, Crystal Golem, Drill King, Ancient Lich, Death Knight, Dragon Huntress,
  Dragonslayer), chapter by chapter, each chapter's in wave order, **`FloorsPerBoss` (2) floors each**, round and round: floors 1-2 the
  Paladin, 3-4 the Hero, 5-6 the Golem, 7-8 the Drill King, 9-10 the Lich, 11-12 the Death Knight, 13-14 the Huntress, 15-16 the
  Dragonslayer, 17-18 the Paladin again (sixteen floors a round). With `AfterChapter` 3 the last two are left out: six bosses, twelve
  floors a round (`OpeningTheTowerAfterChapter3LeavesChapter4sBossesOut`). A floor keeps its
  boss from climb to climb. **The Bestiary is not asked**: every one is a boss of a chapter the player has won (the Tower opens only
  then), and asking left floors 1-10 with the Paladin alone for a player who opened the Tower on Normal: the Hero is chapter 1's
  wave 10, which Normal never plays (its first round is five waves). `BossPool` names the bosses, and their order, instead (a name
  that is no foe, or no boss, or a repeat, is left out). With none to choose from, the chapter's own boss for the wave stands in
  (floors 1-5 of a chapter the wave 5 boss, 6-10 that of wave 10). **A chapter's boss wave is named for its own boss** ("BOSS:
  Paladin of Light" at wave 5), so on a floor of that wave the name follows the boss the rotation brings ("BOSS: Crystal Golem" on
  floor 5): `BuildFloorWave`;
- the chapter's own `HpMul` per line (chapter 1's warriors x2.5, ...) is dropped.

A climb's `Chapter` is the authored chapter with **all ten waves** (`Uncut`, never chapter 1's five-wave first round) and
`Wave` the floor's wave in it, so the draft's rarity weights and the wave's name read as in that chapter (the drop bands,
`Loot.WaveDrops`, only matter with `TowerRules.DropItems` on: a Tower floor's foes drop coins).

**How tough they are is the floor's alone** (`RunManager.FloorHp` / `FloorDmg`, read by `EnemyManager.ScaleOf` and the sapper's
blast): HP x `HpBase 0.6 + HpPerFloor 0.36 x (floor-1)` and damage x `DmgBase 0.7 + DmgPerFloor 0.18 x (floor-1)` of what
`Enemies.asset` says, **bosses too**. They replace the chapter's `HpMul` / `DmgMul` and its wave-by-wave growth. **A boss's HP is
`BossHpRef` (1200) x the floor's HP factor, whichever boss it is** (their own base HP runs from 750 to 4800, and a boss that changes
every two floors would make the curve a saw; `EnemyManager.ScaleOf`, `RunManager.BossHpRef`; 0 gives each its own HP x the factor):
floor 1 about the Paladin's 750, floor 5 more than the Death Knight's 2200, floor 10 a little under the Dragonslayer's 4800.
Their damage is their own x the floor's damage factor, so the Lich (10) and the Death Knight (30) still differ. Anchors: chapter
1's own foes are x0.5 HP / x0.6 damage at its first wave and about x1.7 / x1.2 at its tenth; chapter 4's last waves x2.0 / x1.6.

| Floor | 1 | 5 | 10 | 15 | 20 | 30 | 40 |
|---|---|---|---|---|---|---|---|
| HP x | 0.60 | 2.04 | 3.84 | 5.64 | 7.44 | 11.04 | 14.64 |
| Damage x | 0.70 | 1.42 | 2.32 | 3.22 | 4.12 | 5.92 | 7.72 |
| Boss HP | 720 | 2448 | 4608 | 6768 | 8928 | 13248 | 17568 |

**The curve was raised twice on 2026-12-09** (the user's call: the Tower opens late, to a build far past chapter 1's, and was too
easy). First from 0.3 + 0.08 (HP) / 0.35 + 0.04 (damage) a floor to 0.3 + 0.18 / 0.35 + 0.09, so that floor 5 had the old floor 10;
then, still too easy, **HP and damage doubled again** to the numbers above (and the foes 30 -> 45). Floor 1 is now above chapter 1's
first wave (x0.5 / x0.6). HP passes chapter 4's last waves (x2.0) at floor 5 and damage (x1.6) at floor 6. A chapter's foes and
bosses have their own base HP, so the climb steps up a little where the chapter changes (floor 11, 21, 31).

**Measurements (2026-12-09, `GreedyBot`, the shipped numbers, free Next Battle; 20 seeds each, the last floor cleared):**

| Meta power | Floors cleared | Median |
|---|---|---|
| None, the curve of 0.3 + 0.08 (first) and 30 foes | 13 to 64 | 33 |
| None, 0.3 + 0.18 / 0.35 + 0.09 and 30 foes | 3 to 32 | 18 |
| The editor save's (talents 1-2, a Long Sword and two armour pieces: +3% damage, +5% speed, +9% defense, +1 Attack, +33 HP), **the shipped 0.6 + 0.36 / 0.7 + 0.18 and 45 foes** | 1 to 17 | 7 |
| All talents maxed, the shipped numbers | 2 to 32 | 16 |

Under the curve before this one, talents maxed with early gear (+30 Attack, +100 HP) reached a median of 72 and strong gear
(+150 Attack, +400 HP, +20% damage) 100 or more: **the Equipment's flat Attack is added to every hit of every item, so it outruns a
multiplicative curve**, and a late build has no ceiling. Those gear scenarios were assumptions, not a player's gear, and were not
re-run on the shipped curve. The spread is the random kit: a weak draw dies early, a lucky one carries on. It is one bot on one
seed set, a proxy: a player who merges better, and meta power, push it further. Move `HpBase` / `HpPerFloor` / `DmgBase` /
`DmgPerFloor`, `Foes`, the kit and the rewards from a fresh measurement (same approach: a throwaway test that climbs seeds with
`GreedyBot` and prints the floors reached; set a build's meta power through `run.Talents` after `NewTowerRun`). A boss's damage is
not normalised (only its HP is), so the floor's hits swing with the boss drawn.

A draft's owned-copy cards are offered up to `PickStarCap` (3) stars (the waves' own cap is 1 at the first waves, which would
hide the kit's star 3 items), so a pick can be a copy of a star 3 weapon of the kit.

## Tickets (`TowerManager`)

The save keeps `TowerTickets` (the count as of `TowerSince`) and `TowerSince` (UTC ticks where the next ticket's clock
started, 0 while the store is full); `Tickets` settles the clock first, so it is always right and asking writes nothing
unless it changed. A new save (`TowerTickets` -1) starts with all three. The first spend from a full set starts the clock;
later spends do not move it. A device clock set back refunds nothing: the wait starts over from there. That is the whole guard: setting the clock
forward, or back and then forward again, pays tickets, as it does for AFK rewards and the Daily Login.

**The Free Ticket videos are limited a UTC day** (2026-12-14, the user's call: `Rules.Tower.AdTicketsPerDay`, 2). The save keeps `TowerAdCount` watched on the UTC day
`TowerAdDay` (`QuestManager.DayOf`, the day the daily quests turn on); `TowerManager.AdsLeft` is the limit less those watched today (all of them on a
later day, so the day needs no reset), and `AddTicket` takes one of them with the ticket: it gives and spends nothing with the store full or none left. The
clock set back to an earlier day refunds none (the day only moves forward); set forward it brings them back, as it does tickets, above.
`UntilNext` is zero while full. `Clock` is a `Func<DateTime>` tests replace.

`TowerFloor` in `MetaSave` is the next floor to fight (0 = floor 1); `TowerManager.Cleared(floor)` moves it as a floor is
won, at once (an app closed on the result keeps it).

## The run (`RunManager.Tower.cs`)

- `NewTowerRun()` (via `MimicGameManager.StartTowerRun`): needs the Tower open and a ticket (both checked before anything is
  spent), then `Setup(chapter, false, talents, floor)`: the belly `Grow`n to the last cell, the tray opened to its last
  column, `GiveTowerKit()` (belly copies by first free spot, tray copies by first spot that fits; any left over waits on
  the shelf). No chapter gift, no `tal.Gift`. Phase `Reward` with `PicksLeft` = `Picks`.
- `PickReward` while `PicksLeft` > 0: deals the next set (a new `DealCount`, so the overlay re-deals), and after the last
  pick goes to Prep and saves. The draft's item cards are attack items only (`RunManager.Drafted`), for owned copies too;
  mutations as in the chapter (by the floor's chapter).
- The fight is the normal `StartWave`. **A climb has its own save slot, `SaveFile.Tower`** (a chapter run's is `SaveFile.Run`, and neither
  overwrites the other), written in two places: the **prep after the picks** (a prep save) and the **result of a won floor**
  (`SaveClimb`: the build, HP, mutations, tray, shelf and earnings as they stand, flagged `RunSave.TowerResult`: the next floor is not
  begun yet, so Next Dungeon pays and starts it, see `ContinueTowerRun`). Leaving during the picks loses the ticket and the
  kit. **The FIGHT press drops the save** (a chapter run keeps its own and replays the wave): a kept save would let a kill mid-fight
  walk back into a floor about to be lost, and, now that continuing is free, replay it without end. So an app killed mid-fight ends
  the climb (the floor kept); a plain background pause is not a kill (`MimicGameManager.OnApplicationPause` pauses the fight). Home
  (`RunManager.Quit`) leaves the climb's save alone; a death (`GameOver(false)`) clears it. A tower save an older build left in the
  chapter slot moves to its own at start (`RunManager.Init`).
- `WaveClear` on a tower floor calls `TowerWon()`: coins (`TowerRules.Coins`, x the Purse talent; the same on every 5th floor) and
  XP (`Xp`, 0 by default: the result shows no EXP tile), `EquipmentManager.GrantTower` (`Items` 1, `BossItems` 2, rarity by `RarityWeights` / `BossRarityWeights`), `EquipmentManager.GrantBlueprints` (`TowerRules.BlueprintsOf(floor)`: floors 2, 4, 6, ...),
  `TowerManager.Cleared`, the belly's Resource coins, `Bank()`; then **Phase Over, Win, `TowerCleared`**, and the climb is saved
  (`SaveClimb`) so Home, or the app closing, keeps it.
- `TowerProceed()` (via `MimicGameManager.TowerProceed`, the **Next Battle** button): free (`ContinueTickets`), then floor + 1: `ChapterIndex`,
  `Chapter` and `Wave` of the new floor, `WaveHealFrac` of max HP back, then **the fight starts at once** (`FightAtOnce`: the
  Mimic walks to the next tunnel first, `StartWave` drops the prep save as any tower fight does). Off, it stops in the new
  floor's prep (saved) for loot and merges before FIGHT. Items, mutations, stats, earnings, HP, the revive and the Rapid Fire
  booster (off for now) all carry on (**once a climb**, not once a floor).
- `ContinueTowerRun()` (via `MimicGameManager.ContinueTowerRun`, the popup's **Next Dungeon**): the same from the menu, and it reads
  **which save it holds** (`RunSave.TowerResult`, set by `SaveClimb`):
  - saved at a floor's **result** (the usual Home after a win): it loads `SaveFile.Tower` (`LoadRun`, the chapter run's resume code), pays the
    continue, heals `WaveHealFrac`, and begins the floor as Next Battle does (`BeginFloor`: the fight at once with `FightAtOnce`). The
    ticket rule is one (`RunManager.CanPayContinue` / `PayContinue`, `TowerRules.ContinueTickets`), so Home and then Next Dungeon is no way
    round a charge;
  - saved in a **prep** (the picks just made, or a floor going on with `FightAtOnce` off): that floor was paid and healed already and its prep
    (the kit, the shelf, FIGHT) is still to be played, so it is put back as it was and **nothing more happens**: no fight at once (that
    would sell the shelf unseen), no heal, no charge (`TowerManager.ClimbAtPrep`, `RunManager.CanContinueClimb` / `ContinueCost`, which the
    popup's button and pill read).
  `NewTowerRun` refuses while a climb lives (`TowerManager.HasClimb`): it is never overwritten. The pause screen's Home confirmation says
  what leaving does: in a prep the climb is kept, in the draft or a fight it ends (the floor reached stays).
  The opening draft's cards take no tap for the first moment after each deal (`RewardOverlay._tapFrom`): a pick deals the next set at once,
  and a double tap would take a card of it unseen.
- A Tower run has `Hard` false, `ChapterIndex` the floor's chapter (so the item pool, the mutations and the booster's
  "from chapter 2" read it), and **no chapter bests, chests, first-win items, `wins` quests or Nightmare news**.
- The game-over **x2 coins** (OFF in the Tower for now, `TowerRules.DoubleCoins`; the rule is kept for the day it goes on) doubles the
  floor's own coins: `RunManager.DoubleMark` is what the climb had earned when the floor began (set by `MarkFloor`), and the x2 pays
  one more of everything past it. On, it is offered on every floor's result (from chapter `Meta.DoubleFromChapter`), once a floor, and
  never doubles a floor's coins twice. The **Rapid Fire** booster is off too (`TowerRules.RapidFire`), and so is the draft's **GET ALL**
  (`TowerRules.TakeAll`, 2026-12-11; [sim.md](sim.md) "GET ALL for an ad"). The opening draft's REROLL for a video is on: 3 a climb
  (`Reward.AdRerolls`, counted a run since 2026-12-14), and the climb's save keeps the count.

## The screens (the user's reference, 2026-12-09: a "Modes" button beside PLAY, a Dungeon list, a popup for the mode)

All in `UIRoot.prefab`; `TowerManager` too (`UIManager._tower`), and in `MetaRig`. `TowerTests.TheTowerScreensAreOnThePrefabAndWired` fails on any
empty reference.
- **Modes button** (`PlayPage/Lower/Action/Modes`, a clone of the AFK plate: the pack's crossed swords `ItemIcon_Battle`, the label "Modes", the red "!" and
  the bob while a mode can be played): right of PLAY, 124x116, centred on PLAY's row and **out of the layout** (`ignoreLayout`, anchored to the
  action row, 290 right of centre), so it stays level with PLAY on any screen height. `PlayPage.RefreshModes` lights it when the Tower is open and has
  a ticket or a living climb (checked once a second, tickets come back with the clock). **Always there, locked until the Modes open** (the user's
  call, 2026-12-14, as the AFK button is; a version that hid it until then was dropped the same day): `TowerManager.ModesOpen` (the Tower's gate,
  chapter 4 beaten). Locked it wears AFK's lock (`Lock`, `PictoIcon_Lock`, 52 tall, on the art; `PlayPage._modesLock`), the art tinted
  (`_lockedArt`) and the label muted (`_lockedInfo`), and a tap plays Denied and toasts **"Unlocks after beating Chapter 4"** (`ModesDialog.ShutText`,
  from `TowerManager.Gate`, as AFK's says it; the Tower's card in the list says the same; "Unlocks at Chapter 5" was the first wording, dropped the
  same day: chapter 5 opens at wave 5 of chapter 4, before the Tower does). **The win that
  opens it queues the same unlock reveal the tabs have** (`FeatureReveal`, ui.md "Unlock news"): the portal icon pops up in the middle with
  "Modes unlocked!" and flies onto the button's art, which hops as the lock lifts (`MenuScreen.RevealModes`; the lock stays while the news is
  queued or in flight, `ModesHeld`, and a tap then says nothing). It plays on the Play tab. A save that already has the Tower open gets no
  reveal (the button is simply open); the cheat window's **Tower: Show Modes Unlock Again** (Tools ▸ Mimic ▸ Cheats, Features tab; `MimicCheats.TowerRevealAgain`) queues it again (pick another tab and
  then Play, or reopen the menu). `BeatingTheGateChapterOpensTheModesAndQueuesTheirRevealOnce`, `TheModesLockSaysUnlocksAfterBeatingTheGateChapter`.
- **Modes list** (`ModesDialog`, `Dialogs/Modes`): **a full-screen page** (the user's reference, 2026-12-09: the list fills the screen like a popup, with a back button at the
  bottom), the AFK popup's skin stretched over the whole canvas (no `ContentSizeFitter`), the ribbon "Modes" at the top, the cards in a column,
  and a **Back** button (a copy of the carousel's arrow plate) bottom-left on the page's foot bar, which closes it (it is the dialog's `_close`; there is no X).
  One card (210 tall) for the Tower, in the popups' own frame tinted a brighter violet so it stands out on the popup (Popup_Box Bg, Deco1 corner gems, InnerBorder1, Border; the pack's blue button skin until 2026-12-11, which read as a giant button, then the plain list frame, too dull; the user's calls): its name ("Endless Dungeon"), "Floor 7" in green, the coin and sword icons, the next boss's portrait, the tickets as 3/3 on a pill,
  the red "!"; "More modes coming soon" under it. Shut (the Tower before chapter 4 is beaten): a lock and "Unlocks after beating Chapter 4" over the dimmed
  card, a tap toasts it. A tap on an open card opens the popup **over** the page (`UiDialogs.OpenOver`; `Tower` is after `Modes` in the hierarchy, to draw on top).
- **Tower popup** (`TowerDialog`, `Dialogs/Tower`; ribbon "Endless Dungeon"): the floor, the boss it will have (`RunManager.BossOfFloor`) with its name, then a
  **Reward section** (`Panel/Reward`, the user's reference of 2026-12-09: a dark panel under a "Reward" header bar, square framed tiles with the amount under each):
  a gold-framed **coin tile** "x120" (coins as the run will pay them, with the Purse of talents and gear: `TowerDialog._coins` is the amount text) and a
  **gear tile** "x1", x2 on every 5th floor (`_gear`). The gear is a random piece of any slot: its icon is the random-equipment picture
  `Assets/_Mimic/Art/Ui/equip_random.png` (2026-12-10, the user's call: the dark see-through silhouette of the Equipment set's armour icon `11.png`, so it takes
  the card's tint, with a light "?" in the middle; Daily Login's gear days and the Modes card's pay row use it too), on the Equipment item card `equip_card` tinted by the module's
  `RarityTypeColors` with the best rarity the floor can pay (the last rarity with a weight in `RarityWeights` / `BossRarityWeights`:
  Rare on a normal floor, Epic on a boss floor; `TowerDialog._gearFrame`, `BestRarity`). **A tap on a tile names it** (2026-12-14, the user's call: a little
  tooltip saying what the reward is; the name alone is enough for now, not an icon, title and description): "Coins" or the gear's rarities (`TowerDialog.GearName`: "Random Common or Rare Gear" on a floor, "Random Rare or Epic Gear" on a boss floor, from the rarity weights, as each piece rolls its own) in a `TipBubble`
  (`Panel/Tip/Bubble`, see [ui.md](ui.md) "TipBubble") over the tile; a second tap on the same tile, 2 s, or closing the popup closes it. Each tile is a `Button` on its root
  (`TowerDialog._coinsTile` / `_gearTile` / `_blueprintsTile`) whose frame takes the tap, so it does not reach the backdrop and close the popup.
  **A third tile, Blueprints** (2026-12-14, the user's call: upgrade material every other floor; `Reward/Tiles/Blueprints`, a copy of the gear tile on a green card, the
  generic blueprint picture and "x2" under it) shows **only on a floor that pays them** (`TowerRules.BlueprintsOf(floor) > 0`: floors 2, 4, 6, ...; the row re-centres), and its
  tap says "Random Blueprints" (each blueprint is a slot's type at random, so which slot's is only known when the floor is won). More tiles are more
  children of `Reward/Tiles` (a centred horizontal row; a tile is a frame, an icon and an amount under it), then the **tickets on a dark pill**
  with the gold ticket (`ItemIcon_Ticket_Gold`, 256) and "1/3", "Next ticket in 7h 58m" under it (hidden while full), and two buttons side by side, **Free Ticket on the left and Play (or Next Dungeon) on the right** (2026-12-14, the user's call: they were the other way round; the
  order is the `Buttons` children's; Free Ticket is always there, so Play keeps its half of the row), **each a
  label over a cost pill** (the reference's): **Play** (yellow; the ticket and "x1"; grey without a ticket, a tap says why) or, while a climb lives, **Next Dungeon**
  with a **"Free" pill** (no ticket picture; the rules' `ContinueTickets` shows there if it is raised), and **Free Ticket** (green, the video icon, the pill "+1"; grey while
  the store is full): a rewarded video (`AdsManager`, placement `RV_TowerTicket`) gives one ticket once watched to its reward (`TowerManager.AddTicket`).
  **A green diamond badge on its top right says how many videos are left today** (2026-12-14, the user's call: "2" on the button; `Ad/Badge`, the Play tab's
  chest badge cloned with the pack's `Alert_Diamond_Single_Green`, `TowerDialog._adBadgeText`). It stays on the popup whatever the store holds (2026-12-14, the user's call: it vanished when the last video filled the store and Next Dungeon
  stretched across the row): with the store full or none left it goes grey as Play does without a ticket (the pack's grey button, `_playOff`, and
  `_playLabelOff` on the label; `_adBg`, `_adLabel`), the badge keeps the videos left (0 when they are used), and a tap says "Your tickets are full" or
  "No more free tickets today" and shows no ad; Play's own "No ticket" toast then stops pointing at a video. The badge and the grey follow the clock (the popup checks every second), so the count is back at midnight UTC.
  Play and Next Dungeon dive into the run as the Play tab's PLAY does (`DiveCurtain`, the picture of the floor's chapter).
- **In the run**: the HUD's top bar reads "FLOOR n"; the draft shows the climb's picks as numbered circles (`PickDots`, `Reward ▸ Panel ▸ Dots`: gold up to the pick being made);
  the result says "Floor 7 cleared!" / "Fell on floor 7" with the tickets left, shows no EXP tile, and has a green **Next Battle** button above Home
  (`GameOver ▸ Panel ▸ Buttons ▸ Next`; greyed with "Next ticket in …" only if the rules charge a continue and there is none; off on a loss;
  it reads `RunManager.CanPayContinue`, not the ticket count: a continue is free, so it is live at 0 tickets).
  **The result shows this floor's own coins, gear, blueprints and stats** (`RunManager.FloorCoins` / `FloorGearFrom` / `FloorBlueprintsFrom` / `FloorXp` / `ResultStats()`, marked by
  `MarkFloor()` as a floor begins: a new climb, Next Battle, Next Dungeon), not the climb's total: a climb is one run, so its `Earned` and `Stats`
  hold every floor, and a gear tile each would add a row to the result's 5-column grid every five floors and push Next Battle and Home off the
  screen. The coins tile is the floor's win pay plus what its foes dropped. A loss shows what the floor it fell on paid (the coins its foes dropped before it fell, no win pay);
  the coins and gear of earlier floors were paid as they were won. The HUD's coin counter during a climb stays the climb's total.
- **Cheats** (Tools ▸ Mimic ▸ Cheats, Features tab ▸ Tower: Open Now, Fill Tickets, Start Climb, Proceed To Next Floor, Next Floor +1 / +10, Back To Floor 1,
  Show Modes Unlock Again, Reset Ticket Videos, Set Next Floor, Add Hours To Ticket Clock (8 by default), Log State, Forget Climb) for the Editor.

## Analytics

A Tower run sends **nothing** (`MimicAnalytics` returns early): its floors are not chapter or wave missions of the partner's
spec, and would count as attempts of chapters 1 to 4. It needs its own mission type from the DA spec first.

## Knobs (all in `Rules.asset ▸ Tower`, after the first save from the Inspector; until then `TowerRules`' own numbers)

`AfterChapter`, `TicketMinutes`, `MaxTickets`, `AdTicketsPerDay` 2, `Chapters`, `FloorsPerChapter`, `Picks`, `HpBase` 0.6, `HpPerFloor` 0.36,
`DmgBase` 0.7, `DmgPerFloor` 0.18, `Foes` 45, `SpawnSpeed` 2, `BossDelay` 4, `BossPool` (empty: the bosses of chapters 1 to `AfterChapter`), `FloorsPerBoss` 2, `BossHpRef` 1200, `FightAtOnce`, `ContinueTickets` 0, `PickStarCap` 3, `Kit` (a slot
with no `Id` is drawn at random; an `Id` fixes it), `KitPool` (empty: derived from the Encyclopedia), `KitMaxRarity` 2, `KitMaxCells` 28,
`CoinsBase` 120 / `CoinsPerFloor` 30 (60 / 10 until 2026-12-14), `XpBase` 0 / `XpPerFloor` 0, `BossMul` 2 (XP only), `Items` 1 / `BossItems` 2,
`RarityWeights` 80/20, `BossRarityWeights` 0/70/30 (Common, Rare, Epic), `BlueprintEvery` 2 and `Blueprints` (1, 1, 2, 2, 2, 4, 4, 4, 6, 6, 6, 8, 8, 8, 10, 10, 10: the n-th paying floor's count; past its end the last grows by `BlueprintStep` 2 every `BlueprintStepEvery` 3 paying floors: 12 x3 from floor 36, 14 x3, ...), `Kit`. (Import Config is gone: the assets are the source of truth.) `Rules.asset` carries a Tower block now: its numbers are the ones in play, the field initializers in `TowerRules`
only fill what the asset lacks (a field added later).

## Decisions I made that the user did not spell out

- **"Upgrade material" was read as Equipment items** at first (the game has no material currency, and the module merges three items into the next rarity); on
  2026-12-14 the user asked for the **blueprints** too (what an item's level-up costs besides coins), every other floor, at random slots, in growing numbers:
  `BlueprintEvery` / `Blueprints` in the rules, `EquipmentManager.GrantBlueprints`. **Past the list's end the pattern goes on** (the user's call, 2026-12-14: +2 every 3 paying floors, so 12 on floors 36-40, 14 on 42-46, ...; the whole of it is
  `max(1, 2 x floor(n / 3))` for the n-th paying floor): `BlueprintStep` / `BlueprintStepEvery`, with `BlueprintStep` 0 to hold the last count. Each blueprint rolls its own slot (as a won chapter run's), not one type for the whole stack (as a Daily Login day's).
- **The tower has no end**: past floor 40 the chapters come round again and the floor growth keeps rising.
- **Rewards**: `BossItems` and `BossRarityWeights` go to every 5th floor (the chapter's own boss waves) only, though every floor has a boss. **Coins
  do not** (the user's call, 2026-12-14): they were x2 there, and the floor after paid less than the 5th (floor 5 about 260, floor 6 about 215); now the win pay
  is `CoinsBase + CoinsPerFloor x (floor - 1)` on every floor and a whole floor's coins rise with each one
  (`TheCoinsOfAFloorGrowWithEveryFloorTheFifthToo`). The 5th floors stay special by their 2 gear pieces and the better rarity.
- **"Not just EXP" read as no EXP**: the Tower pays coins that grow with the floor and a random material, and `XpBase` /
  `XpPerFloor` are 0 (the result hides a zero EXP tile). Put numbers back there if EXP was meant to stay.
- **"Next Battle" starts the fight at once** (no prep stop); `FightAtOnce` off stops in the prep.
- **Foes drop coins, not items** (the user's call, 2026-12-09). With the fight at once the shelf is never seen (loot waits for the wave's end,
  so a fight's drops lie on it, about 3.4 items a floor, and the FIGHT press sold them unseen), so a floor's drops became coins:
  `LootManager.RollDrops` / `BeginWave` skip the item roll on a Tower floor and `RunManager.TowerFoeCoins` pays the foe at once
  (`TowerRules.FoeCoins`: `FoeCoinBase` 1 + `FoeCoinPerFloor` 0.1 x (floor - 1), a boss x `BossCoinMul` 10, x the Purse talent) into the
  wallet and the floor's coins (`FloorCoins`, so the result and the top bar count them), with a small "+N" coin float over where it fell
  (`FloatKind.Coins`, its `Size` 22 in FieldLabels.asset; the win's own is `BigSize`). About 55 coins on floor 1 and 165 on floor 20, against
  the win's 120 and 690 (a floor's whole pay about 175 and 850). A thief's carried item still drops when it dies: it is the player's own. The build grows by the draft and
  merging the kit alone. `TowerRules.DropItems` on brings the chapter's item drops back.
- **No Rapid Fire and no game-over x2 coins in the Tower for now** (the user's call, 2026-12-09). Their chapter gates
  (`DoubleFromChapter` 2, `Haste.FromChapter` 2) read the floor's chapter, so they would have come on at floor 11: `TowerRules.DoubleCoins`
  and `RapidFire` (both false) are checked in `RunManager.DoubleOffered` / `HasteOffered`; on, they follow the gates again.
- **Only a new climb costs a ticket** (the user's answer, 2026-12-09: Next Dungeon is free). Next Battle follows it (one rule, `ContinueTickets`): charging one and not the
  other would be walked round with Home. The tickets therefore limit climbs, not floors: a build that keeps winning climbs on one ticket.
- **There is no Abandon for a living climb**: it ends by dying. Say if the popup needs a way to give one up.
- **The Modes list holds the Tower alone**: no placeholder modes (the reference lists several); it is a column of cards, one more is one more card.
- **A lost climb still costs its ticket**, and so does a floor entered and then left.
- **The pool is the weapons the player has collected** (the user's call, 2026-12-09): every attack item of rarity 1 to `KitMaxRarity` (the
  starter Fang is rarity 0, the Holy Bell epic; raise it to 3 to admit the Bell) with an Encyclopedia record (`CollectionManager.ItemBest`
  above 0; `RunManager.Bank` records a run's belly and tray at each wave's end, so a weapon counts from the end of the wave it was
  found in). It grows as they find more weapons, and a weapon added to the game joins once found. With fewer collected than the kit has
  slots (a player who got the Tower open by other means), the first chapter's seven weapons are in the pool too, so a kit is always a
  full one. A `KitPool` list replaces the choice: only those ids, still only once collected. Only the kit follows this: the draft's item
  cards and the foes' drops still use the floor's chapter (`RunManager.ItemChapter`).
- ⚠️ **A Tower climb's items are recorded in the Encyclopedia like any run's**, so the star 3 kit weapons earn their star rewards
  (`MetaRules.ItemStarCoins`, collected by hand there) the first time they are on the boards at a wave's end, and a star 5 reached
  here counts too. The kit is drawn from what is collected already, so it adds no new weapon; the stars are the side effect. Say if the
  Tower should be left out of the Encyclopedia.
- **The weapons are drawn once a climb** (`RunManager.DrawKit`, from the run's seeded RNG): a different weapon for each slot, the draw made
  again (up to 24 times) while the kit's cells pass `KitMaxCells` (28 of the 36 on the boards: four Tridents alone are 16), so the kit
  stays on the belly and tray. The kit's shape (stars and copies) is
  the same on every floor; a later chapter does not hand out a better one.
- **The reference video could not be read** (the page was a shell: title "BagMaster Iseka Gamde Modes 2", nothing else); the
  floor (one boss and a crowd, difficulty from the floor alone, starting below chapter 1, Next Battle or Home) is the user's own description of it.
