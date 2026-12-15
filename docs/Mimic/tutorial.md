# First-run guide (tutorial)

A first-run guide (FTUE): a fixed ladder of steps that walks a new player through a guided first run, the menu's
Equipment, a second run and the first talent draw, with **a dim with a hole cut out, a hand that taps or drags, and one
caption**. The steps, their words and their analytics names are the designer's: **[docs/Tutorial.png](../Tutorial.png)**
(2026-11-13), and LootTray from the feedback sheet (2026-11-20, below). The system is the old ColorTD / Route Raid tutorial's (`git show bd7f4d84^:docs/TutorialSystem/TUTORIAL_PORT.md`)
ported to the Mimic on 2026-11-04 (a first ladder of 6 steps, retired on 2026-11-13 with its save, see "Save").

| | |
|---|---|
| Code | `Assets/_Mimic/Scripts/Tutorial/`: `TutorialManager` (steps, the guided run's script), `TutorialOverlay` (view), `TutorialRuntime` (the door gameplay asks), `TutorialProgress` (save), `TutorialStepId` (the ladder) |
| Prefab | `UIRoot.prefab`: `TutorialManager` on the root (beside the meta managers), the overlay at `UIRoot/Tutorial` |
| Scene | `TutorialManager._belly` (BellyView) and `_hud` (HudView), wired on the UIRoot instance in `Gameplay.unity` |
| Save | `MetaSave.Tutorial` (ladder steps passed), `TutorialVersion` (4), `TutorialSeen` (keys `begin`, `equipment`, `encyclopedia`, `talents`, `gift`) |
| Art | the pack's `UI_Etc/Tutorial_Hand` (pivot on the fingertip: 0.12, 0.96), `BaseFrame_Border_Rectangle_H60_InnerGlow` (the hole's soft edge), the HUD toast's `H50_Bg` / `_Border` plate |
| Tests | `TutorialTests` (save, migration, runtime defaults), `TutorialPrefabTests` (prefab and scene wiring, one ASCII caption and the spec's analytics name per step, the script names real items, the guided loot ends one star under the top) |
| Cheats | **Tools ▸ Mimic ▸ Cheats**, Tutorial tab: the ladder with a Jump on every step, Skip This Step, Back One Step, Skip All, Reset (in or out of Play mode; below, "Cheats") |

## The steps

```
 First run (guided)
 1 DragItem -> 2 LootTray -> 3 StartFight -> 4 RoguelikeSkill -> 5 MergeItem -> 6 MergeMaxItem -> 7 ThrowItem -> 8 FinishRun
   kit: tray->belly  the tray lit:  FIGHT       wave 1's draft      shelf bow        bow pairs; after      wave 3:      (no hand)
   one by one        what it is for             (scripted)          onto belly twin  wave 2 a gift -> top  throw it
 Menu                                                 Second run      Menu
 9 EquipmentMenu -> 10 AutoEquip -> 11 NextMatch -> 12 FinishSecondRun -> 13 TalentMenu -> 14 TalentLearn
   Equipment tab     Auto Equip     PLAY            (no hand)             Talents tab      DRAW
```

| Step | Analytics | Cutout / hand | Passed when | Refused meanwhile |
|---|---|---|---|---|
| DragItem | drag_item | belly + tray; drags the bow, then the crown next to it (`_buffCaption`), then the dagger next to the crown (below) | no tray item fits the belly any more (all in) | every move but that item into the belly (any free spot, below); FIGHT |
| LootTray | loot_tray | the loot tray (board + LOOT plaque), caption only, no hand ("Items can be stored here for later use"), `_lootDelay` after the kit is in; first DragItem's walk again while a tray item still fits the belly (below) | a tap anywhere once it has been up `_lootRead`, or by itself after `_lootTime` | every item move (but the walked one); FIGHT |
| StartFight | start_fight | the FIGHT button; first DragItem's walk again while a tray item still fits the belly (below) | the phase becomes Fight | every item move (but the walked one) |
| RoguelikeSkill | roguelike_skill | the dealt cards (after `_rewardDelay`), caption only, no hand (a hand on the middle card read as the one to take, the user's call, 2026-11-14) | the draft is picked (Reward -> Prep) | reroll, the eye (outside the hole) |
| MergeItem | merge_item | from wave index 1's prep: shelf + belly + tray; drags the best `_giftItem` (bow) pair's twin onto the other | `RunStats.Merges` goes up | every move but that twin onto the other; FIGHT |
| MergeMaxItem | merge_max_item | every bow pair left, with MergeItem's words; from `_giftWave`'s prep with no bow pair left a gift box over the whole dim, the hand tapping it ("Here's a gift for you!", below); it bursts into a copy of the best bow on the shelf, walked onto it with MergeItem's words; before that wave, once no bow pair is left, nothing: the prep is the player's (below) | no bow pair left after the copy | the same; FIGHT while a bow pair, the box or the copy waits; nothing once the prep is the player's |
| ThrowItem | throw_item | its prep is the player's (nothing shown); then a fight with a foe in reach: the fight freezes, `_throwItem` goes into the tray (when it has room; else the cheapest tray item is used, at once) and is seen arriving (below), then the hand drags it at the foe | `RunStats.Spits` goes up | in the hold the fight's clock and every move but that item thrown |
| FinishRun | (none) | nothing in the run | the phase becomes Over or Menu | |
| EquipmentMenu | equipment_menu | the Equipment tab, after its unlock reveal ("Equipment unlocked!") | the Equipment page is up and settled | |
| AutoEquip | auto_equip | the Equipment page's Auto Equip ("Wear your best gear in one tap"; the tab first) | nothing in the gear bag beats what is on (`EquipmentService.CanAutoEquip` false): Auto Equip pressed | |
| NextMatch | next_match | nothing until the player is back on the Play tab on their own (below), then PLAY ("Try your new gear in battle!") | a run starts (Menu -> Prep) | off the Play tab nothing; on it everything but PLAY |
| FinishSecondRun | (none) | nothing | the phase becomes Over or Menu | |
| TalentMenu | talent_menu | the Talents tab, after the Nightmare's reveal (below), the Encyclopedia's unlock reveal and its own | the Talents page is up and settled | |
| TalentLearn | talent_learn | DRAW (the tab while the page is not up) | the draw path moved on (after the reveal closes) | |

`tutorial_begin` goes when the first run starts on a fresh save (key `begin`), `tutorial_complete` with TalentLearn.
They are Lion's `MissionStarted` / `MissionStep` / `MissionCompleted` of an own mission (`tutorial`, `ftue`): `step_name`
is `ftue` (the only word the spec allows), the step's name in `additional_data.ftue_step_name` (`MimicAnalytics`). A step
with a blank analytics name (FinishRun, FinishSecondRun) is not reported. Check the scheme against Lion's spec.

**A lesson takes nothing but what its hand shows** (the user's call, 2026-11-13: "100%"). The manager sets a lock each
frame from the step's state (`Guide`: None, Block, Drag, Merge, Throw), not from the dim, so it holds while the dim waits
for the field or an evolution's banner. Under it: only the pointed item can be taken up (`AllowsPick`; the twin the hand
goes to cannot be dragged the other way), only the drop the hand shows is taken (`AllowsDrop`: DragItem into the belly,
a merge onto its twin, the throw a throw; anything else, the tray, the shelf, a swap, another merge, shows no place
and goes back with the refusal sound), no tap turns an item (`AllowsTurn`), and the held item's merge
lines show its twin alone (`AllowsMerge`, `RunManager.CollectTwins`). Block (the hand on FIGHT, an evolution up, the
gift box up) takes no item at all. The fights before ThrowItem stay free (items may be moved in the belly), but
nothing may be thrown (`AllowsSpit`).

**DragItem takes any free belly spot** (the designer's feedback, 2026-11-14: step 1 only asks for the item to go into
the belly, not into the exact slot). The hand and the target still show the spot nearest the middle, as a hint; the
pointed item let go on any free cells of the belly lands there (turned to fit if it has to, as any drop), and the hand
then walks the next tray item to the free spot nearest the middle. It is still the pointed item that goes, and a drop
onto a kit item already in (a swap) still goes back.

**The crown comes second, next to the bow** (the designer's flow, 2026-11-26). The kit is walked bow, War Crown
(`coin`), dagger, not in tray order (bow, dagger, crown): `PickDragIn` takes first a booster (a passive item) that can
land next to an item it buffs, else the tray's order with the boosters last. Each hint spot is one where a buff touches
(the crown next to the bow, the dagger next to the crown, as `Bag.Recompute` counts it), the one nearest the middle among
them: on an empty 6 x 4 belly the bow at (2, 1), the crown at (3, 1), the dagger at (3, 2) under it. The bow and the
dagger take DragItem's words ("Drag the gears into the belly cell"); the crown, while it goes next to an item it buffs,
takes `_buffCaption` ("Some gear can buff items next to it"). The drop is still any free spot: a crown dropped away from
the bow is taken, and the dagger's hint then goes next to the crown wherever it is.

**The merges** (MergeItem, MergeMaxItem): the hand walks every merge of `_giftItem` (the bow) and of nothing else. A
pair is two bows that are twins (`RunManager.CanMerge`) among the belly, the tray and the shelf's items; the one walked
next goes onto a belly twin first, a shelf item taken first. So after wave 1 (kit bow + 3 bows on the shelf): shelf
bow onto the belly bow, shelf bow onto shelf bow, that onto the belly bow (star 3). After wave 2 (2 bows at star 2, a
bow, a dagger): star 2 onto star 2 on the shelf, that onto the belly's star 3 (the star 4 banner), then the copy (a
star 4 bow) onto it: the top star's showcase.

**Every other merge is the player's** (bug, 2026-11-14, the tester's report: "the game still makes the player merge an
item of the tray with its twin in the belly though the guide does not teach it"; the designer's spec, docs/Tutorial.png:
"merge all the items (the bow to level 4)"). The first cut walked every pair, so after the bows the hand forced the
dagger and the crown onto their twins, and the hand then sat on FIGHT with every move refused. Now, once no bow pair is
left (wave 1's prep, and ThrowItem's prep after the copy), the prep is the player's: no dim, no hand, every move and
every merge, FIGHT open (`Guide.None`). A dagger or crown left on the shelf is sold at FIGHT, as in any run. Nothing
points while an evolution is up in its banner or
the showcase (`Celebrating`). The copy is given once a run (key `gift`, forgotten when a fresh run starts) and lies on
the shelf in the prep save (`RunManager.GiftToShelf`), so a resumed run does not get a second one.

**The copy is a gift** (the designer's feedback, 2026-11-14: "a popup: Here's a gift for you, a tap spawns the bow", so
the player knows the bow is given, not fallen from the sky; the first cut put it on the shelf with "Wait, I found
something!"). With no bow pair left in `_giftWave`'s prep, the screen dims whole and a gift box pops up over the middle
of the shelf's well (`GiftX`, `GiftY`), rays turning behind it, MergeMaxItem's words above it (`captionGap` 130 from the
box's centre) and the hand tapping its lower right (`handOffset` 55, -45). Only the box takes the tap (its Button; the
dim takes the rest). Tapped, it swells and bursts: the copy (the best bow's star, `GiftStar`) is put on the shelf right
there (`BellyLayout.ShelfDropAt`, `RunManager.GiftToShelf(it, place)`) as the dim fades with the burst, and after
`_giftBeat` (0.35 s) of the bow in full light the hand walks it onto its twin. A pause before the tap takes the box down;
it pops up again after.

**The Equipment, Encyclopedia and Talents tabs are shut until their lessons** (Talents 2026-11-10, Equipment
2026-11-13, the user's calls; the Equipment unlock replaces the Enemies' unlock news, which is gone, see ui.md; the
Encyclopedia with the Talents since the unlock table, 2026-12-04, it was always open before): each shows its lock
(no level; a tap toasts "Equipment opens after your first run" / "Encyclopedia opens after your second run" /
"Talents open after your second run") while `TutorialProgress.EquipmentShut` / `EncyclopediaShut` / `TalentsShut`
(EquipmentMenu / TalentMenu / TalentMenu not passed and the `equipment` / `encyclopedia` / `talents` key not seen;
`MenuScreen` asks `TutorialRuntime`, so with no guide bound they are open). EquipmentMenu first plays the menu's unlock
reveal onto its tab (`MenuScreen.RevealTab`, the tab's own icon, "Equipment unlocked!", `FeatureReveal` as for the
unlock news, see ui.md); TalentMenu plays two, the Encyclopedia's ("Encyclopedia unlocked!") then the Talents', so
the hand follows the reveal of the tab it points at. Each marks its key seen as the icon lands, and the hand comes
once the dim has gone. A reveal cut short plays again; a save already past the lesson, or
skipped, has the tab open. With no gear to put on (none at all: `CanAutoEquip` false) the Equipment steps are passed
and the tab opens with no reveal.

**One tap puts the gear on** (the user's call, 2026-12-03: cut the Equipment lesson's taps). It was three steps, the
tab, a gear card (SelectEquipment, the item info popup) and the popup's Equip (EquipItem); it is two, the tab and the
page's Auto Equip (`EquipmentUI.autoEquipButton`, `Button_AutoEquip` in EquipmentScreen.prefab), which puts the bag's
best item on every slot it beats. The step is read from the gear, not from the press: it passes once nothing in the bag
beats what is on, so gear put on some other way passes it too, and a bag with nothing better never shows the hand.

**The throw's weapon is seen arriving** (the user's call, 2026-11-14: it was just there in the tray, the hand already
throwing it, and the player could miss where it came from). As the fight freezes, the dim comes with a hole round the
tray cells it was put on alone, captioned `_throwCaption` ("Here's something to throw!"), the item hidden; `_throwDelay`
(0.35 s) later it pops in there (`TrayView.PopIn` through `BellyView.PopInTray`: a back-out from nothing over `_throwPop`
0.4 s, drawn over the board) with the merge's ring and chime; `_throwLook` (1.2 s) after the pop began the hole eases
open up to the enemy (`TutorialOverlay._holeMoveTime` 0.35 s, `ShowDrag(..., ease)`) and the hand throws it. Nothing can
be taken meanwhile (`Guide.Block`). The clock is the guide's own (unscaled): the fight is held, so no sim pop runs. A
tray item used instead (the tray was full) is thrown at once.

**After Auto Equip the menu is the player's** (the designer's feedback, 2026-11-14, when the lesson ended on a single
Equip: the hand went straight to the Play tab as it was pressed, so nothing else could be put on). NextMatch shows nothing off the Play tab: the Equipment page,
the popups and the other tabs stay live. Once the player is back on the Play tab on their own (and its page has
settled), the menu dims round PLAY with "Try your new gear in battle!" and the hand on it, as for any lesson: the
tabs, the chapter arrows, the mode toggle and the top bar are under the dim, so the second run has to be played (the
user's call, 2026-12-10). From 2026-11-14 to 12-10 it was a hint (the designer's feedback, with a reference video):
the hand alone on PLAY, no dim, no words, every tab still live, so the player could wander off again; the first cut
(before 11-14) dimmed round PLAY as now.

A run step (DragItem to FinishRun, and FinishSecondRun) seen on the menu (the app was killed mid-run, the run was lost
or left before its lessons) dims the menu and points at the Play tab, then PLAY, captioned "Back into the fight!"
(FinishRun's). After a kill the menu first offers the saved run in the resume popup (ui.md); the guide waits for it
(`MenuScreen.ResumePending`). Every run until MergeMaxItem is passed is the guided run again.

**The loot tray's words** (the feedback sheet, 2026-11-20, row 67, with the designer's flow: testers could not tell the
belly from the loot tray, so "a short lesson on what the loot tray is for, after the player has put the items into the
belly and before FIGHT"). Once the kit is in, `_lootDelay` (0.4 s) lets the last item land in full light; then the screen
dims round the tray's board and its LOOT plaque (`_lootRise` 30 logical px above the board's top, `_lootPad` 10 round
it) with "Items can be stored here for later use" above it, and no hand: there is nothing to do but read. Nothing moves
and FIGHT waits. A tap anywhere moves on once it has been up `_lootRead` (0.8 s: a stray tap does not skip it unread),
and it moves on by itself after `_lootTime` (4 s), so a player who does not think to tap is never stuck; no "tap to
continue" is written. Then the hand goes to FIGHT. A wave started some other way on LootTray passes StartFight with it.

**The kit back in the tray on StartFight** (bug, 2026-11-13: the user's report). The run is saved at the start of a
prep phase only (`RunManager.SaveRun`), but a lesson is saved as it passes. An app killed after DragItem resumed the run
with the kit back in the tray and the guide on StartFight, which refused every item move: the first fight went in with
an empty belly. Leaving the run in its first prep and pressing PLAY did the same. So StartFight walks the kit in again
first, as DragItem does (`WalkKit`, DragItem's caption, nothing passed or reported again), and points at FIGHT once
nothing left in the tray fits the belly. LootTray does the same before it lights the tray.

Captions, caption gaps (design px above the cutout; negative = below; the plate flips side when there is no room),
hand offsets and analytics names are `TutorialManager._steps` on the prefab; a tab-bar tab takes `_tabHandOffset`
whatever the step. Two moments have their own words at their step's gap: `_buffCaption` (DragItem's crown) and
`_throwCaption` (ThrowItem's weapon arriving). Timings and paddings are the manager's and the overlay's fields.

A tapped button gets a cutout that hugs it (`_uiPad` 2) with a short soft edge (`_featherWidth` 18), and the fingertip
sits on its lower right (`handOffset`, e.g. FIGHT (95, -16)) so the hand does not cover the label. The first cut (pad 10,
edge 28, fingertip in the middle) showed a band of bright floor round FIGHT that read as a stray panel, and hid the
word (the user's call, 2026-11-04).

## The guided run's script

On `TutorialManager` (UIRoot.prefab), asked by gameplay through `TutorialRuntime` while MergeMaxItem is not passed:

| Field | Today | Used by |
|---|---|---|
| `_waveLoot` | wave 0: bow x3, dagger, crown (`coin`), all star 1; wave 1: bow star 2 x2, bow, dagger | `LootManager.BeginWave` / `Roll`: the wave's normal foes drop exactly these between them (`TutorialRuntime.WaveLoot`), the rest at the wave's end in front of the mouth; a boss still rolls its own |
| `_draftMutations` | `hide` (Iron Skin), `gut` (Hiccups) | `RunManager.RollReward` while RoguelikeSkill is the step (`TutorialRuntime.Draft`): these cards, then new items (kinds held nowhere, star 1) up to `Reward.Cards`, in that order |
| `_giftItem`, `_giftWave`, `_giftBeat` | `bow`, 2, 0.35 s | MergeMaxItem's pairs, its gift box and the copy in it; the copy's breath on the shelf before the hand |
| `_throwItem` | `dagger` | ThrowItem's weapon (its arrival: `_throwCaption`, `_throwDelay`, `_throwPop`, `_throwLook`, above) |
| `_waveTuning` | per wave (index 0-4): HP x 1.2 / 1.5 / 7 / 4.2 / 1.8, damage x 1.1 / 1.2 / 1.6 / 1.4 / 1.3, pace 0.85 / 0.85 / 0.7 / 0.7 / 0.75 | `EnemyManager.ScaleOf` (every foe of the wave, bosses and summons too) and `RunManager.StartWave` (every spawn time x pace, so the gaps too) through `TutorialRuntime.WaveTuning`, for the whole guided run (chapter 1 until FinishRun, whichever try), not only until MergeMaxItem |

**Why the guided run's foes are tuned** (the user's call, 2026-11-13): the script's loot makes the bow star 3 for wave 2
and star 5 for wave 3, and the run was won without a scratch. Measured in edit mode with the greedy bot on the
script's loadouts (kit at star 1; bow 3, dagger 2, crown 2; bow 5 from wave 3; Iron Skin picked; 24 seeds; the same
loop as `TutorialPrefabTests.GuidedRunStaysWinnable`):

| | wave 1 | wave 2 | wave 3 | wave 4 | wave 5 (boss) | won | HP left |
|---|---|---|---|---|---|---|---|
| untuned: HP lost (avg) | 0% | 0% | 0% | 0% | 0% | 12/12 | 100% |
| tuned: HP lost (avg) / lowest HP | 8% / 90% | 0% / 97% | 19% / 67% | 11% / 49% | 4% / 24% | 24/24 | 87% |
| tuned, dagger and crown left at star 1: lowest HP | 90% | 85% | 61% | 35% | 23% | 12/12 | 63% |

The last row (2026-11-14, 12 seeds) is the weakest guided player since the dagger's and the crown's merges became
the player's (see "The merges"): one who leaves them on the shelf to be sold. `GuidedRunStaysWinnable` plays that case.

The edges are steep: wave 2 at HP x 2 with damage x 1.5 lost every seed (the bow is only star 3 there), wave 3 went
from 3% at HP x 6 to 55% at x 8, wave 4 from 6% at x 4 to 91% at x 6, and the boss at HP x 2.6 lost 2 seeds of 24.
Retune in small steps; `GuidedRunStaysWinnable` fails when a seed is lost.

**The boss at HP x 1.8** (was 2.2; 2026-12-03): the belly now grows one cell a wave, not two (sim.md), and the
weakest guided player lost 1 seed of 24 at the boss at x 2.2 and at x 2.0 (damage x 1.3 or 1.2). At x 1.8, damage
x 1.3: 24/24 won, lowest HP per wave 100% / 82% / 63% / 23% / 27%, 78% left on average.

The start kit itself is chapter 1's own (`Chapter_crypt.asset ▸ OwnKit / Starter / StarterTray`, see sim.md): an empty
belly and the bow, the dagger and the coin in the tray, in every chapter 1 Normal run (the user's call, 2026-11-13: chapter 1
only; the other chapters, and every Nightmare since 2026-11-23, keep `Rules.asset ▸ Mimic`'s fangs). The intro starts the guided run in chapter 1.
`TutorialPrefabTests.GuidedLootEndsOneStarUnderTheTop` checks that chapter 1's kit + the loot merge the gift item to
star 4, so the copy makes star 5.

docs/Tutorial.png names the mutations "Ironwood Hide" and "Fast Digestion": the game's `hide` and `gut` (their names
in Mutations.asset are the designer's to keep).

## Cheats

**Tools ▸ Mimic ▸ Cheats ▸ Tutorial** (`MimicCheatsWindow`, 2026-12-14) shows the ladder above with where the guide is
(passed, current, to come), the keys seen, and a **Jump** on every step: the guide is put on that step, back or forth
(`MimicCheats.TutorialJump`). Beside it: **Skip This Step**, **Back One Step**, **Tutorial: Skip All** (a jump past the
end), **Tutorial: Reset** (a jump onto DragItem), **Skip The First Run** (onto EquipmentMenu) and **Skip To The Talents
Lesson** (onto TalentMenu). Nothing is reported to analytics.

- **The save** (`TutorialProgress.JumpTo`): `Tutorial` = the steps before it, the current `TutorialVersion`, and the
  keys as a save that got there has them: `equipment` only past EquipmentMenu, `encyclopedia` and `talents` only past
  TalentMenu (a jump onto a tab's lesson plays its reveal again; a jump before it shuts the tab again), `gift` dropped
  before MergeMaxItem is passed (the box comes again), `begin` only once DragItem is passed.
- **In Play mode** through the running guide (`TutorialManager.CheatJump`): it lets go of a hold and the dim
  (`ResetMoment`, what a phase change does), enters the new step, and the next frame finds its moment in the game's
  state, as for any step (rule 6). A step whose moment is elsewhere waits for it: a run step on the menu points at
  PLAY, MergeItem waits for wave index 1's prep. The window says so under the ladder, with a button that goes there
  (Start Chapter 1 Run, Quit To Menu), and warns when the Equipment steps would pass at once for want of gear to put
  on (with Give One Of Each Item). A jump onto ThrowItem and PLAY on chapter 1 goes straight to the throw in the
  first fight with an enemy in reach; a jump onto MergeItem or MergeMaxItem gets the script's loot (until MergeMaxItem
  is passed), so the bows to merge drop as in the guided run.
- **Outside Play mode** straight in the saved document (`SaveStore`, migrated first); the guide reads it on the next Play.

`JumpGoesBothWaysWithItsKeys` (TutorialTests) checks the save side.

## The rules (kept from the old system)

1. **The save is one integer.** `MarkCompleted` only moves forward; a later step banks the ones before it.
2. **Enum values are the save: never renumber without a migration.** A new step at the end takes the next number and
   moves `TutorialProgress.StepCount`. A step put inside the ladder (LootTray) moves the ones after it up, one taken out
   (SelectEquipment + EquipItem -> AutoEquip) moves them down: that, or a whole new ladder, takes a new
   `TutorialProgress.Version` and a `Migrate` rule, and the `_steps` ids on the prefab move with them (they are stored
   as numbers).
3. **A lesson's moment is in its state, not its number.** MergeItem waits for wave index 1's prep, ThrowItem for a fight
   with a foe in reach, the copy for `_giftWave`; before its moment a step shows nothing and gates nothing.
4. **Gameplay never holds the manager.** It asks `TutorialRuntime`; with no manager bound (tests, bots, previews) every
   answer is "allowed" and nothing is scripted.
5. **Hold is not pause.** ThrowItem freezes the run (`MimicGameManager.Update` skips `Run.Tick` while
   `TutorialRuntime.IsHolding`) but the belly's touches stay live; a refused pick plays `bad`, like any refusal.
6. **Every step is resolved each frame from the state, not scripted.** A step names its goal; the hand points at what
   has to be done next from where the game really is (an item the player moved, a page mid-slide, a popup open).
7. **Never strand the player.** No target once its moment has come (nothing fits, no pair, no gear, no talent left):
   the step is passed (a log line). The guided talent draw tops the wallet up to its price once, so DRAW never refuses.
8. **Analytics fire on the way out of a step** (`TutorialRuntime.StepPassed`), `tutorial_begin` on the way in.

## How it hooks into the game

| Where | What |
|---|---|
| `MimicGameManager.StartWave` | the one door to a wave (FIGHT, Space): shut while a prep lesson waits (`AllowsFight`, set each frame by the manager) |
| `MimicGameManager.Update` | no sim step while a hold is on |
| `BellyGestures.Down` | `AllowsPick(item)`, refused with `bad` |
| `BellyGestures.EvalDrop` / `Drop` / `Tap` / `RotateHeld` | `AllowsDrop` after the drop is worked out (`EvalPlace`): refused, it shows no place and goes back with `bad`; `AllowsTurn` |
| `RunManager.CollectTwins` | `AllowsMerge`: the merge lines show the lesson's twin alone |
| `BellyGestures.EvalField` / `ShelfWanted` | the shelf zone is shut while DragItem shows (an item put on the shelf would be sold); in a fight the spit zone is shut in the guided run before ThrowItem (`AllowsSpit`: an item thrown away breaks the merges, docs/Tutorial.png's note), the item goes back |
| `LootManager.BeginWave` / `Roll` / `SweepFloor` | the guided waves' loot (`WaveLoot`) |
| `RunManager.RollReward` | the guided draft (`Draft`); `GiftToShelf` for the copy |
| `RunManager.Offered` | `KeepsItemOff`: no Resource item (the Coin Pouch, chapter 1's since 2026-11-20) on any card or drop the guided run rolls (chapter 1, FinishRun not passed): it never attacks, and the guided run stays as it was measured (`GuidedRunStaysWinnable`) |
| `MimicAnalytics` | `Began` -> MissionStarted, `StepPassed` -> MissionStep, the last step -> MissionCompleted |
| Equipment module | the screen's Auto Equip Button (`TutorialManager._autoEquip`, wired on the prefab to `Button_AutoEquip` of the nested EquipmentScreen) and `EquipmentService.CanAutoEquip` (`EquipmentManager.MimicId`); the module's code is untouched |
| `HudTopBar` / `KeyboardShortcuts` | `LocksRunButtons`: in the guided run (chapter 1, FinishRun not passed) the x2 and pause buttons are off and Esc pauses nothing (the user's call, 2026-11-13); leaving the app still pauses the fight |
| `MenuScreen` | `Locked`: the Equipment / Encyclopedia / Talents tab while `EquipmentShut` / `EncyclopediaShut` / `TalentsShut`; `RevealTab` plays a tab's unlock; `Greeting`: the popups it offers as it opens (resume, Daily Login, AFK) are still to come, the guide waits |
| read-only getters | `HudView.FightButton/FightShown`, `BellyView.Camera/Eye/Gestures`, `RewardOverlay.Card/CardSlots/DealTime`, `MenuScreen.CurrentTab/TabRect`, `MenuPage.IsSettled`, `PlayPage.StartButton`, `TalentPage.DrawButton`, `TalentReveal.Playing`, `MenuScreen.Revealing`, `MenuScreen.NewsWaiting`, `UIManager.Game` |

The manager watches the phase itself (`OnPhase`): nothing in the game calls it. It waits, with nothing on screen, while
the menu has anything else going on: the intro comic, the PLAY bite, a popup, a saved run still to offer, the talent
reveal, unlock news still to play or playing (`MenuScreen.NewsWaiting`). A Nightmare's unlock news is held until the
second run is played (`TutorialRuntime.HoldsNightmare`, `TutorialProgress.NightmareHeld`: FinishSecondRun not
passed), since the guided run's win opens chapter 1's Nightmare and its reveal would land in the Equipment lesson.
Since 2026-11-20 Nightmare opens only with a later chapter's win (chapter 5 since 2026-12-04, ui.md, "Nightmare opens
after chapter 5"), so no run of the
guide opens one and the hold waits on nothing; it matters again only with `Rules.Meta.HardChapter` 0.
The Daily Login opens from the second app launch (the unlock table, 2026-12-04; until then it was held until the whole
guide was done, `TutorialRuntime.HoldsDailyLogin`, gone), so its popup may come mid-guide: the guide waits, with nothing
on screen, while the menu still has a popup to offer as it opens (`MenuScreen.Greeting` in `MenuReady`), so it never
lands in a lesson (ui.md, "Daily Login").
**Back on the menu after the second run** (the user's call, 2026-11-14) the order is: the Nightmare's reveal (on the
Play tab, as the menu opens; one reveal, on chapter 2 if the second run won it too, ui.md), then the Encyclopedia's and the Talents' reveals, then TalentMenu's hand and
TalentLearn. Before, the Nightmare waited for the whole guide and came after the talent draw (ui.md, "Nightmare's
reveal"). A second run that opened no Nightmare goes straight to the Talents' reveal. That is the save's one Nightmare
reveal: past the second run, a chapter's Nightmare opens with none once any Nightmare is open (2026-11-16, ui.md). A popup up as the news is due
asks again a beat later (`MenuScreen.NextNews`), or the guide would wait on it for ever.
While the game is paused the dim comes off (the pause panel is under it);
a hold stays on.

Coordinates: the belly and the field are logical px (`BellyFrame`, `FpvProjection`), turned into the overlay's space
through `LogicalFrame.ToWorld` and the camera's viewport; a shelf item at its `FloorLoot.ShelfX/Y`; UI targets through
`TutorialOverlay.LocalRectOf` (both canvases are screen-space overlay under the same 720 x 1280 scaler). **The drag hand
goes from the item to where the item goes** (the twin, the belly spot, the foe), not to where the real finger ends: a
held item is drawn `DragLift` (belly, field) or `TrayDragLift` (tray) above the finger, and the first cut stopped the hand
that far below the target, which read as pointing at the wrong cell (the user's call, 2026-11-04: "drag from this tooth
to that tooth"). The player drops by the lifted item and its drop highlight. A throw hand is kept above the spit line.

## Save

`MetaSave.TutorialVersion` says which ladder `Tutorial` counts. `TutorialProgress.Migrate` (in `TutorialManager.Awake`)
moves an older save once: a save of the first ladder (version 0) that had started it (`Tutorial > 0`) has played and is
marked done (its numbers would land on other steps), its one-shot keys `spit` / `shelf` dropped; a fresh one starts at
DragItem. A save of version 2 (this ladder before LootTray, 2026-11-13 to 11-20, every step from StartFight on one number
lower) past DragItem moves one number up, LootTray banked with the steps it passed; one with DragItem passed and no more
meets LootTray. A save of version 3 (2026-11-20 to 12-03, SelectEquipment 10 and EquipItem 11 where AutoEquip 10 is now)
at 10 or past moves one number down: one on EquipItem meets AutoEquip, one past it has AutoEquip passed. A version 2 save
takes both moves. Reset and Skip All write the current version.

## The overlay

```
UIRoot/Tutorial   Canvas (override sorting, order 150 > UIRoot's 100) · GraphicRaycaster · CanvasGroup (interactable) · TutorialOverlay
├── Dim/Top, Bottom, Left, Right   Image, dim colour (tinted in code: the run's or the menu's), raycast target (laid round the hole in code)
├── Feather                        InnerGlow 9-slice, dim colour, ppu x0.75 (the soft edge, _featherWidth 18); a raycast target only while a tap anywhere is waited for (_featherImage)
├── Gift                           off until ShowGift; placed in code (MergeMaxItem's gift box)
│   ├── Rays                       Fx/banner_rays_gold 460, gold tint, turning (_giftRaysSpeed 40 deg/s)
│   ├── Glow                       Fx/glow_linear 300, warm, grows x3 as the box bursts
│   └── Box                        FantasyHero ItemIcon_Gift_Yellow 200 · Button (Transition None: no grey as it bursts)
├── Caption                        H50_Bg navy plate (+ Frame: H50_Border yellow, Text: Afacad Flux 28 white), sized to the text
└── Hand                           Tutorial_Hand 128 x 141, pivot on the fingertip, its own CanvasGroup (the drag fade)
```

**The menu's lessons dim lighter than the run's** (the designer's feedback, 2026-11-20, on Equipment / Talents, with a
Bag Master Isekai reference: "a little dark, not pitch black"; the user kept the run's lessons as they were). The
overlay tints the panels and Feather itself as a dim opens: `_dimColor` (navy, alpha 0.9) in a run, `_menuDimColor`
(alpha 0.78) while `TutorialManager` says the phase is Menu (`SetMenuDim`; a run step's "Back into the fight!" on the
menu too). A dim already up or fading keeps its colour. UI blends in linear space, so a black at alpha `a` keeps about
`(1 - a)^(1/2.2)` of the brightness under it: 0.9 keeps ~35%, 0.78 ~50% (the reference ~45%). `TutorialIsWired`
checks the menu's is the lighter.

**No frame on the drop spot** (the user's call, 2026-11-14): a pulsing gold frame round the cells the hand's item takes
went in on 2026-11-13 and came out the next day. The hand alone shows where the item goes; while the finger drags, the
belly's own drop highlight does.

**A small hole focuses in as it opens** (the user's call, 2026-11-25: the focus more lively, then only on small areas
such as buttons). A Show that is not easing over from another hole, with a hole of at most `_holeFocusMaxShare` (0.1)
of the screen's area, starts it `_holeFocusScale` (2.2) times its size round its own centre and closes it onto the
target over `_holeFocusTime` (0.5 s, `_holeFocusEase` OutBack: a little past, then back), in `TickHole` beside the
throw's ease, unscaled. That takes every button (PLAY, the biggest, 444 x 124, ~6% of 720 x 1280; FIGHT, the tabs, the
Auto Equip, the talent draw) and ThrowItem's weapon cell in the tray; the loot tray (~580 x 262, ~16%), the
draft's cards, the belly and the throw's column open where they are. Its words stand by where the hole ends from the
first frame (a plate chasing the closing hole would jump sides once there was room above it). A target that moves
meanwhile (`Move`) is closed onto where it went; the gift's point hole has none.

`ShowTap` (DOTween yoyo press), `ShowHole` (the dim and the caption, no hand: the draft; with `tapped`, LootTray's,
the soft frame takes raycasts too so a tap anywhere, the hole as well, runs it through `OnPointerClick`), `ShowGift` (the whole dim, the
box popping up and breathing, the hand tapping it; `GiftShowing` until its burst has faded, `opened` called as it
bursts) and `ShowDrag` (a loop in `Update`, unscaled: appear, press, slide, hold, lift, rest),
`Move` / `MoveDrag` to follow a moving target without restarting, `SetHandVisible(false)` while the player's own finger
is down, `Hide`. Hidden through its CanvasGroup, never switched off.

## Traps

- ⚠️ **Spell steps out in a `switch`** rather than comparing with `>=`, except where the meaning is "the guided run"
  (`Passed(MergeMaxItem)`): the ladder mixes run and menu steps.
- ⚠️ **Release the hold before passing the step** (`ReleaseHold()` then `Pass`), or the throw waits on a dead clock.
- ⚠️ **A hold must end with the fight**: `OnPhase` releases it on any phase change (Home from the pause panel).
- ⚠️ **The dim blocks the belly through `BellyInput.OverUi`**, so a press outside the hole never reaches the belly; inside
  the hole the gating is `AllowsPick`.
- ⚠️ **The overlay's CanvasGroup stays interactable** (`TutorialIsWired` checks). A Button under a group that is not
  interactable ignores every tap: the gift box shipped that way and could not be opened.
- ⚠️ **The script's loot only applies while MergeMaxItem is not passed**: a test of the guided waves needs a fresh save
  (Tutorial: Reset), and Skip All gives normal loot.
- ⚠️ **Art under `Assets/_Mimic/Art/` takes its 9-slice border from the bake's `art_pivots.json`.** A hand-made PNG
  there loses its border on import; the soft edge is the pack's InnerGlow for that reason.
- ⚠️ **Captions are ASCII** (`TutorialPrefabTests` checks): one missing glyph blanks a TMP text.
