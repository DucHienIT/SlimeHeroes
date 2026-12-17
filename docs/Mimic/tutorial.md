# First-run guide (tutorial)

A first-run guide (FTUE): a fixed ladder of steps that walks a new player through a guided first run and into a
second one, then opens the Encyclopedia, plus a short lesson for each feature tab as it opens (the Skill Tree, the
Rune tab). It shows **a dim with a hole cut out, a hand that taps or drags, and the guide's speaker in a dialog box**:
Lumi, the goddess of the intro comic, as a portrait standing on a box of words with her name plate.

**2026-12-16, the user's calls:** a dialog box with the speaker in place of the one-line caption ("from now on there
is a dialog like this instead of the old text", with a reference shot of a portrait + name + speech box), a new script
that **only introduces the basic mechanics** (the guided run before walked the bow up to star 4 and 5 with a gift box
and a throw), the **Skill Tree opening when chapter 1 is won** and the **Rune tab after the second run** (ui.md
"Feature unlocks"). The system is the old ColorTD / Route Raid tutorial's (`git show
bd7f4d84^:docs/TutorialSystem/TUTORIAL_PORT.md`), ported on 2026-11-04; the ladders before this one are in git
(this file before 2026-12-16).

| | |
|---|---|
| Code | `Assets/_Mimic/Scripts/Tutorial/`: `TutorialManager` (steps, lessons, the guided run's script), `TutorialOverlay` (view: dim, hand, dialog), `TutorialRuntime` (the door gameplay asks), `TutorialProgress` (save), `TutorialStepId` (the ladder) |
| Prefab | `UIRoot.prefab`: `TutorialManager` on the root (beside the meta managers), the overlay at `UIRoot/Tutorial` |
| Scene | `TutorialManager._belly` (BellyView) and `_hud` (HudView), wired on the UIRoot instance in `Gameplay.unity` |
| Save | `MetaSave.Tutorial` (ladder steps passed), `TutorialVersion` (6), `TutorialSeen` (keys `encyclopedia`, `skilltree`, `rune`) |
| Art | the speaker's portrait (`Art/Guide/guide_portrait`, on `Dialog/Box/Portrait`; see "The dialog"), the skin's `skin_Popup_Box_Bg` / `_Border` (the box), the old caption's `H50_Bg` / `_Border` plate (the name), `skin_Icon_Arrow_04` (the next mark), the pack's `UI_Etc/Tutorial_Hand` (pivot on the fingertip: 0.12, 0.96), `BaseFrame_Border_Rectangle_H60_InnerGlow` (the hole's soft edge) |
| Tests | `TutorialTests` (save, migration, runtime defaults), `TutorialPrefabTests` (prefab and scene wiring, ASCII words for every step and moment, the script names real items, wave 1 drops a twin for the merge, the guided run stays winnable) |
| Cheats | **Tools ▸ Mimic ▸ Cheats**, Tutorial tab: the ladder with a Jump on every step, Skip This Step, Back One Step, Skip All, Reset, Skip The First Run, Skip To The Encyclopedia Reveal, Feature Lessons: Play Again (below, "Cheats") |

## The steps

```
 First run (guided, chapter 1 Normal: its first round, 5 waves)
 1 Welcome -> 2 DragItem -> 3 StartFight -> 4 PickPower -> 5 Loot -> 6 MergeItem -> 7 Shelf -> 8 FinishRun
   talk: hello  kit: shelf    FIGHT         wave 1's       talk:      shelf bow     talk:      (no hand)
                ->belly                     draft          the shelf  onto its twin turn, sold
 Menu           Second run            Menu
 9 NextMatch -> 10 FinishSecondRun -> 11 EncyclopediaMenu
   PLAY           (no hand)             the tab's unlock reveal (no hand)
```

| Step | What shows | Passed when | Refused meanwhile |
|---|---|---|---|
| Welcome | the run's first prep, once the field has walked in: a talk over the whole dim ("Wake up, little slime! I'm Lumi, your guardian." / "Enemies are marching down the road. Let's get ready!") | its last line is tapped away | every touch; FIGHT |
| DragItem | belly + shelf; the hand drags the kit in, one shelf item after another (the bow, the frost star, the clover), each with "Pull it into your jelly to absorb it." | no shelf item fits the belly any more (all in) | every move but that item into the belly (any free spot); FIGHT |
| StartFight | the FIGHT button ("Tap FIGHT! Everything you absorbed battles for you."); first DragItem's walk again while a shelf item still fits the belly | the phase becomes Fight | every item move |
| PickPower | the dealt cards (after `_rewardDelay`), words only, no hand ("A blessing from me! Choose the one you like.") | the draft is picked (Reward -> Prep) | the eye (outside the hole) |
| Loot | wave index 1's prep: a talk with the shelf lit ("Beaten enemies drop treasure. It lands down here!") | its line is tapped away | every touch; FIGHT |
| MergeItem | belly + shelf; the hand drags the shelf's `_mergeItem` (the bow wave 1 dropped) onto the belly's ("Two of a kind! Drop one on the other to fuse them.") | `RunStats.Merges` goes up | every move but that twin onto the other; FIGHT |
| Shelf | a talk over the belly and the shelf ("Fused items gain a star and grow stronger." / "Tap an item in your jelly to rotate it." / "Treasure you don't absorb turns into coins at FIGHT.") | its last line is tapped away | every touch; FIGHT |
| FinishRun | nothing: the rest of the run is the player's | the phase becomes Over or Menu | |
| NextMatch | nothing until the player is on the Play tab (right after a feature lesson the hand shows the way back to it), then PLAY ("Ready for your next adventure? Tap PLAY!") | a run starts (Menu -> Prep) | off the Play tab nothing; on it everything but PLAY |
| FinishSecondRun | nothing | the phase becomes Over or Menu | |
| EncyclopediaMenu | no hand, no words: the Encyclopedia tab's unlock reveal | its icon lands on the tab (key `encyclopedia`) | |

**A lesson takes nothing but what its hand shows** (the user's call, 2026-11-13: "100%"). The manager sets a lock each
frame from the step's state (`Guide`: None, Block, Drag, Merge), not from the dim, so it holds while the dim waits for
the field. Under it: only the pointed item can be taken up (`AllowsPick`; the twin the hand goes to cannot be dragged the
other way), only the drop the hand shows is taken (`AllowsDrop`: DragItem into the belly, a merge onto its twin;
anything else, the shelf, a swap, another merge, shows no place and goes back with the refusal sound), no tap turns an
item (`AllowsTurn`), and the held item's merge lines show its twin alone (`AllowsMerge`, `RunManager.CollectTwins`).
Block (a talk, the hand on FIGHT) takes no item at all. A talk also shuts FIGHT. After Shelf every prep is the
player's: no dim, no hand, every move and merge, FIGHT open (`Guide.None`).

**DragItem takes any free belly spot** (the designer's feedback, 2026-11-14). The hand and the target show the spot
nearest the middle as a hint; the pointed item let go on any free cells of the belly lands there, and the hand then
walks the next shelf item, in the shelf's order (`PickDragIn`). **Boosters get no lesson** (the user's call,
2026-12-17: "drop the buff item's lesson"): from 2026-11-26 the clover came second, next to the bow, with words of its
own (`_buff`, removed). Each hint spot is still one where a buff touches when there is one (a booster next to an item
it buffs, an item next to a booster that buffs it), the one nearest the middle among them: a good spot, no word on it. The shelf
zone stays shut while the kit is walked (`AllowsShelf`: an item put back on the shelf would be sold at FIGHT).

**The kit walked in again on StartFight** (bug, 2026-11-13). The run is saved at the start of a prep only, but a lesson
is saved as it passes: an app killed after DragItem resumed with the kit back on the shelf and the guide on StartFight.
So StartFight walks the kit in again first, with DragItem's words, and points at FIGHT once nothing left fits.

**The merge** (MergeItem) walks a `_mergeItem` (bow) pair alone: a shelf bow onto the belly bow first. Any other pair
(the frost star wave 1 also drops) is the player's, after Shelf. With no bow pair (the player sold or lost it) the step
is passed (a log line).

**The Encyclopedia tab is shut until its reveal** (the unlock table, 2026-12-04): it shows its lock (a tap toasts
"Encyclopedia opens after your second run") while `TutorialProgress.EncyclopediaShut` (EncyclopediaMenu not passed and
the `encyclopedia` key not seen; `MenuScreen` asks `TutorialRuntime`, so with no guide bound it is open).
EncyclopediaMenu plays the menu's unlock reveal onto the tab (`MenuScreen.RevealTab`, "Encyclopedia unlocked!",
`FeatureReveal`, ui.md); the key is marked seen as the icon lands, which passes the step. A reveal cut short plays again.
The Rune tab's reveal waits for it (both open after the second run, runes.md), then plays as it lands.

**NextMatch waits for the Play tab** (the designer's feedback, 2026-11-14). It shows nothing off the Play tab: the
popups and the other tabs stay live. Once the player is on the Play tab (and its page has settled), the menu dims round
PLAY with the hand on it; the tabs, the chapter arrows, the mode toggle and the top bar are under the dim, so the second
run has to be played (the user's call, 2026-12-10). Right after a feature lesson (the Skill Tree's, when the guided run
won chapter 1) the hand points at the Play tab first (`_backToPlay`), since the lesson left the player on its tab.

A run step (Welcome to FinishRun, and FinishSecondRun) seen on the menu (the app was killed mid-run, the run was lost or
left before its lessons) dims the menu and points at the Play tab, then PLAY, with `_backToRun`'s words ("Your run is
still waiting. Hop back in!"). After a kill the menu first offers the saved run in the resume popup (ui.md); the guide waits for it
(`MenuScreen.ResumePending`). Every run until FinishRun is passed is the guided run again.

## Feature lessons

Outside the ladder, keyed in `MetaSave.TutorialSeen`: each plays once its tab is open and its own reveal has landed,
on the menu, before the ladder's next ask (`TickMenu`: the lessons first). A popup up hides it until it closes (the
Rune lesson's own popup excepted). Done, a lesson marks its key, and NextMatch then shows the way back to Play.

| Lesson | When | What shows | Done when |
|---|---|---|---|
| Skill Tree (`skilltree`) | chapter 1 won (the guided run's win for a new player) and the "Skill Tree unlocked!" reveal landed | the hand on the Skill Tree tab (`_skillTab`: "Chapter 1 cleared! I knew you could do it." / "Skills learned here stay with you forever."); on the page, the next node picked (`SkillTreePage.PickNext`) and the hand on UNLOCK (`_skillUnlock`: "Tap Unlock to learn your first skill!"); a wallet short of it gets a talk instead (`_skillShort`: "Not enough coins yet. Come back after a run!") | a node is unlocked (or the talk tapped away); a tree with a node already needs none |
| Rune (`rune`) | the second run played and the "Rune unlocked!" reveal landed (its gift rune in the bag) | the hand on the Rune tab (`_runeTab`: "Runes hold old magic that powers you up." / "I left a rune for you. Take a look!"); on the page the hand on the bag's first rune (`RunePage.FirstCell`, `_runeCell`: "Tap it to see what it does."); in its popup the hand on EQUIP (`RuneDialog.EquipButton`, `_runeEquip`: "Tap Equip so it helps you in every run!") | a rune is slotted; an empty bag needs none |

A save from before the lessons with the tab already used (a node unlocked, a rune slotted) gets none. The cheat
**Feature Lessons: Play Again** forgets both keys (`TutorialProgress.ForgetLessons`).

## The dialog

```
UIRoot/Tutorial   Canvas (override sorting, order 150 > UIRoot's 100) · GraphicRaycaster · CanvasGroup · TutorialOverlay
├── Dim/Top, Bottom, Left, Right   Image, dim colour (tinted in code: the run's or the menu's), raycast target (laid round the hole in code)
├── Feather                        InnerGlow 9-slice, dim colour, ppu x0.75 (the soft edge, _featherWidth 18); a raycast target only while a talk is up
├── Dialog                         680 wide, pivot on its top edge's middle, placed in code · CanvasGroup (the pop-in's fade)
│   └── Box                        skin_Popup_Box_Bg, cream #FFF8E6, ppu x1.7, along the dialog's bottom, as tall as the words (min 150) · raycast target
│       ├── Border                 skin_Popup_Box_Border, #12454D
│       ├── Portrait               190 x 190, pivot (0, 0.22): stands on the box's top-left, its bottom fifth inside the box
│       ├── Name                   the old caption's H50 plate, teal #19ADA6 + Frame #0E3E45, "Lumi" (the popups' title font, 28, white), on the box's top edge right of the portrait
│       ├── Text                   Afacad Flux 30, #24363C, top-left, 30 in from the sides, 58 under the top, 26 over the bottom
│       └── Next                   skin_Icon_Arrow_04 turned to point down, teal, bottom-right; a talk's line typed out, it bobs (8 px, 0.45 s)
└── Hand                           Tutorial_Hand 128 x 141, pivot on the fingertip, its own CanvasGroup (the drag fade), no raycast
```

- **Where it sits.** At the screen's top (`_dialogMargin` 56 under it) or its bottom, on the side of the hole with more
  room; at the top with no hole. A hole that eases or focuses in is judged where it ends. Moving to the other side
  glides (`_dialogMoveTime` 0.25 s).
- **How it comes.** It pops in (from x0.85, OutBack, `_dialogPopTime` 0.3 s, fading in) when the overlay opens; while
  the overlay stays up, new words type out in the same box (its height follows them, `Size`), and the same words for a
  new target (the next kit item) stay as they are.
- **The words type out** at `_typeSpeed` 45 characters a second (TMP `maxVisibleCharacters`, unscaled time). A tap
  anywhere on the overlay shows the line whole.
- **A talk** (`ShowTalk(hole, lines, done)`): its lines one after another; once a line is out the next mark bobs, and a
  tap moves on (`_talkSfx` `ui_tap`); the last line tapped away runs `done` (the manager passes the step or marks the
  lesson). The whole screen takes the tap, the hole too (the soft frame covers it): a talk is for looking. With no hole
  (Welcome, `_skillShort`) the dim covers the screen and the soft frame is off.
- **A lesson with a move** (`ShowTap`, `ShowDrag`, `ShowHole`) shows its lines all at once (a line each) with no next
  mark; taps outside the hole go nowhere but finish the typing.
- **The portrait** is the goddess of the intro comic: `Art/Guide/guide_portrait.png` (505 x 512, trimmed to her
  outline), drawn with preset `guide_portrait` (`.claude/gpt-image/presets/`, refs the intro's panel 5 and the slime
  sheet; draft 2 of 3, approved 2026-12-17). It is a loose texture, not in an atlas (`Art/Ui/` would pack it into the
  Belly atlas), and ships as drawn: `TextureOverrides` keeps `Guide/` at 512 (190 canvas units = 285 px on a
  1080-wide phone; the default 1.25 density would have cut it to 256).
- The menu's lessons dim lighter than the run's (`_menuDimColor` alpha 0.78 vs `_dimColor` 0.9, the designer's
  feedback, 2026-11-20; `SetMenuDim`). UI blends in linear space, so 0.9 keeps ~35% of the light, 0.78 ~50%.
- **A small hole focuses in as it opens** (the user's call, 2026-11-25): a hole of at most `_holeFocusMaxShare` (0.1)
  of the screen starts `_holeFocusScale` (2.2) times its size and closes onto the target over `_holeFocusTime` (0.5 s,
  OutBack). Buttons and tabs do; the belly, the shelf and the draft's cards open where they are.
- A tapped button gets a cutout that hugs it (`_uiPad` 2) with a short soft edge (`_featherWidth` 18), and the
  fingertip sits on its lower right (`handOffset`, e.g. FIGHT (95, -16), PLAY (130, -20)) so the hand does not cover
  the label. **The drag hand goes from the item to where it goes** (the twin, the belly spot), not to where the real
  finger ends: a held item is drawn `DragLift` above the finger (the user's call, 2026-11-04). **No frame on the drop
  spot** (2026-11-14): the hand alone shows where the item goes; while the finger drags, the belly's own highlight does.

Words and fingertips are `TutorialManager`'s on the prefab: `_steps` (a `Say` per ladder step that shows any: `id`,
`lines`, `handOffset`), and the moments of their own, `_backToRun`, `_skillTab`, `_skillUnlock`,
`_skillShort`, `_runeTab`, `_runeCell`, `_runeEquip`; a tab-bar tab takes `_tabHandOffset` whatever the step. The words
follow designer.md "Writing the texts" (short, friendly, "enemy" not "foe") and are ASCII (`TutorialPrefabTests`).
**They are not the old Mimic's words** (the user's call, 2026-12-17: "the tutorial's text must not be like the
old Mimic game's"): Lumi speaks to a slime, so items are pulled into its **jelly** and **absorbed**, a pair is
**fused**, what drops is **treasure**, the draft is her **blessing**; none of the old captions' "gear", "belly",
"shelf", "merge", "buff", "Back into the fight!", "Time for another run!" or "Here's a gift for you!".

## The guided run's script

On `TutorialManager` (UIRoot.prefab), asked by gameplay through `TutorialRuntime`:

| Field | Today | Used by |
|---|---|---|
| `_waveLoot` | wave 0: a bow and a frost star, star 1 (twins of the kit's) | `LootManager.BeginWave` / `Roll`: the wave's normal foes drop exactly these between them (`TutorialRuntime.WaveLoot`), the rest at the wave's end; a boss still rolls its own; until MergeItem is passed |
| `_draftMutations` | `hide` (Iron Skin), `gut` (Hiccups) | `RunManager.RollReward` while PickPower is the step (`TutorialRuntime.Draft`): these cards, then new items (kinds held nowhere, star 1) up to `Reward.Cards` |
| `_mergeItem` | `bow` | MergeItem's pair |
| `_waveTuning` | waves 3 / 4 / 5 (index 2-4): HP x 0.8 / 0.65 / 0.7, damage x 0.85 / 0.75 / 0.75, pace 1 | `EnemyManager.ScaleOf` and `RunManager.StartWave` through `TutorialRuntime.WaveTuning`, for the whole guided run (chapter 1 until FinishRun, whichever try) |

The start kit is chapter 1's own (`Chapter_crypt.asset ▸ OwnKit / StarterTray`: the bow, the frost star, the clover,
on the shelf, sim.md). The guided run keeps items that make coins off (`KeepsItemOff`: `ItemDef.Coins` > 0).

**Why the guided run's foes are made easier** (2026-12-16): the Skill Tree opens with chapter 1's win, so the guided
run should be won. Measured in edit mode with the greedy bot (it takes the shelf as the lessons teach: each item onto
a belly twin, else into the belly), the kit at star 1 for wave 1, 48 seeds (`1000 + 7919 s`), the same loop as
`TutorialPrefabTests.GuidedRunStaysWinnable` (12 of those seeds):

| | won | lowest HP, waves 1-5 |
|---|---|---|
| untuned, taught (the shelf from wave 2) | 21/24 | 100 / 93 / 17 / 0 / 30 % |
| untuned, lazy (after wave 1 only the lesson's merge, the shelf from wave 3) | 20/24 | 100 / 96 / 0 / 0 / 0 % |
| tuned, taught | 47/48 | 100 / 93 / 0 / 33 / 60 % |
| tuned, lazy | 48/48 | 100 / 96 / 97 / 68 / 78 % |

The taught loss (seed 28) is a thief: wave 2's thieves took the bow and the clover, and a shield and a frost star
could not hold wave 3; easier foes did not save it (0.65 lost it too). A player who never takes the shelf (the kit
and the merged bow alone) loses every seed at waves 3-4 even at HP x 0.5: the lessons do teach the shelf. Retune in
small steps; `GuidedRunStaysWinnable` fails when one of its seeds is lost.

## Cheats

**Tools ▸ Mimic ▸ Cheats ▸ Tutorial** (`MimicCheatsWindow`) shows the ladder with where the guide is (passed, current,
to come), the keys seen, and a **Jump** on every step (`MimicCheats.TutorialJump`). Beside it: **Skip This Step**,
**Back One Step**, **Tutorial: Skip All** (a jump past the end), **Tutorial: Reset** (a jump onto Welcome), **Skip The
First Run** (onto NextMatch), **Skip To The Encyclopedia Reveal** (onto EncyclopediaMenu) and **Feature Lessons: Play
Again** (the Skill Tree's and the Rune tab's lessons forgotten).

- **The save** (`TutorialProgress.JumpTo`): `Tutorial` = the steps before it, the current `TutorialVersion`, and the
  `encyclopedia` key only past EncyclopediaMenu (a jump onto it plays the reveal again; a jump before it shuts the tab
  again). The feature lessons' keys are not the ladder's.
- **In Play mode** through the running guide (`TutorialManager.CheatJump`): it lets go of the dim (`ResetMoment`),
  enters the new step, and the next frame finds its moment in the game's state (rule 6). A step whose moment is
  elsewhere waits for it: a run step on the menu points at PLAY, Loot / MergeItem / Shelf wait for wave index 1's prep.
  The window says so under the ladder, with a button that goes there (Start Chapter 1 Run, Quit To Menu).
- **Outside Play mode** straight in the saved document (`SaveStore`, migrated first); the guide reads it on the next Play.

## The rules (kept from the old system)

1. **The save is one integer.** `MarkCompleted` only moves forward; a later step banks the ones before it.
2. **Enum values are the save: never renumber without a migration.** A new step at the end takes the next number and
   moves `TutorialProgress.StepCount`. A step put inside the ladder or taken out, or a whole new ladder, takes a new
   `TutorialProgress.Version` and a `Migrate` rule, and the `_steps` ids on the prefab move with them (they are stored
   as numbers).
3. **A lesson's moment is in its state, not its number.** Loot, MergeItem and Shelf wait for wave index 1's prep; a
   feature lesson for its tab's reveal; before its moment a step shows nothing and gates nothing.
4. **Gameplay never holds the manager.** It asks `TutorialRuntime`; with no manager bound (tests, bots, previews) every
   answer is "allowed" and nothing is scripted.
5. **Every step is resolved each frame from the state, not scripted.** A step names its goal; the hand points at what
   has to be done next from where the game really is (an item the player moved, a page mid-slide, a popup open).
6. **Never strand the player.** No target once its moment has come (nothing fits, no pair): the step is passed (a
   log line). A talk always ends with a tap.

## How it hooks into the game

| Where | What |
|---|---|
| `MimicGameManager.StartWave` | the one door to a wave (FIGHT, Space): shut while a prep lesson waits (`AllowsFight`, set each frame by the manager) |
| `BellyGestures.Down` | `AllowsPick(item)`, refused with `bad` |
| `BellyGestures.EvalDrop` / `Drop` / `Tap` / `RotateHeld` | `AllowsDrop` after the drop is worked out (`EvalPlace`): refused, it shows no place and goes back with `bad`; `AllowsTurn` |
| `RunManager.CollectTwins` | `AllowsMerge`: the merge lines show the lesson's twin alone |
| `BellyGestures.EvalField` / `ShelfWanted` | the shelf zone is shut while DragItem shows (an item put on the shelf would be sold) |
| `LootManager.BeginWave` / `Roll` / `SweepFloor` | the guided wave's loot (`WaveLoot`) |
| `RunManager.RollReward` | the guided draft (`Draft`) |
| `RunManager.Offered` | `KeepsItemOff`: no item that makes coins (the Coin Pouch) on any card or drop the guided run rolls |
| `HudTopBar` / `KeyboardShortcuts` | `LocksRunButtons`: in the guided run (chapter 1, FinishRun not passed) the x2 and pause buttons are off and Esc pauses nothing (the user's call, 2026-11-13); sending the app to the background still pauses the fight, a lost focus does not |
| `MenuScreen` | `Locked`: the Encyclopedia tab while `EncyclopediaShut`; `RevealTab` plays its unlock (then the next news: the Rune tab's reveal waits for it); `Greeting`: the popup it offers as it opens (the resume popup) is still to come, the guide waits |
| read-only getters | `HudView.FightButton/FightShown`, `BellyView.Camera/Eye/Gestures`, `RewardOverlay.Card/CardSlots/DealTime`, `MenuScreen.CurrentTab/TabRect/PageOf`, `MenuPage.IsSettled`, `PlayPage.StartButton`, `SkillTreePage.UnlockButton` (+ `PickNext`), `RunePage.FirstCell`, `RuneDialog.EquipButton`, `UiDialogs.Shows`, `MenuScreen.Revealing`, `MenuScreen.NewsWaiting`, `UIManager.Game` |

The manager watches the phase itself (`OnPhase`): nothing in the game calls it. On the menu it waits, with nothing on
screen, while the menu has anything else going on: the intro comic, the PLAY bite, a saved run still to offer, unlock
news still to play or playing (`MenuScreen.NewsWaiting`: the Nightmare's, the Skill Tree's and the Rune tab's
reveals); a popup up is each lesson's to judge. A Nightmare's unlock news is held until the second run is played
(`TutorialRuntime.HoldsNightmare`: FinishSecondRun not passed); Nightmare opens with chapter 5 (ui.md), so no run of
the guide opens one and the hold waits on nothing. **Back on the menu after the first run**, when it won chapter 1:
the Skill Tree's reveal, then its lesson, then NextMatch. **After the second run**: the Encyclopedia's reveal
(EncyclopediaMenu), the Rune tab's reveal, then the Rune lesson. While the game is paused the dim comes off (the pause
panel is under it).

Coordinates: the belly and the field are logical px (`BellyFrame`, `FpvProjection`), turned into the overlay's space
through `LogicalFrame.ToWorld` and the camera's viewport; a shelf item at its `FloorLoot.ShelfX/Y`; UI targets through
`TutorialOverlay.LocalRectOf` (both canvases are screen-space overlay under the same 720 x 1280 scaler).

## Save

`MetaSave.TutorialVersion` says which ladder `Tutorial` counts. `TutorialProgress.Migrate` (in `TutorialManager.Awake`)
moves an older save once, each version's rule after its own in turn: version 0 (the first ladder, 2026-11-04 to
11-13) started has played and is done; version 2 (no LootTray) past DragItem moves one up; version 3 (two Equipment
steps) from SelectEquipment on moves one down; version 4 (the Equipment and Talents lessons) on an Equipment step
meets NextMatch, past them moves two down, on or past TalentMenu is done. **Version 5** (2026-12-15 to 12-16: the
guided run that walked the bow up to the top star, DragItem 1 to ThrowItem 7) inside that run starts this ladder
again (0: the basics); from FinishRun (8) on the numbers are this ladder's. The old one-shot keys (`spit`, `shelf`,
`equipment`, `talents`, `gift`) are dropped. Reset and Skip All write the current version.

## Traps

- ⚠️ **Spell steps out in a `switch`** rather than comparing with `>=`, except where the meaning is "the guided run"
  (`Passed(FinishRun)`): the ladder mixes run and menu steps.
- ⚠️ **The dim blocks the belly through `BellyInput.OverUi`**, so a press outside the hole never reaches the belly;
  inside the hole the gating is `AllowsPick`.
- ⚠️ **The hand takes no raycast** (`TutorialIsWired` checks): it sits over the hole, and a hand that took the tap would
  leave the pointed button dead. The dialog's box does take taps (they move a talk on); its words do not.
- ⚠️ **The script's loot only applies while MergeItem is not passed**: a test of the guided wave needs a fresh save
  (Tutorial: Reset), and Skip All gives normal loot.
- ⚠️ **Art under `Assets/_Mimic/Art/` takes its 9-slice border from the bake's `art_pivots.json`.** A hand-made PNG
  there loses its border on import; the soft edge is the pack's InnerGlow for that reason.
- ⚠️ **Words are ASCII** (`TutorialPrefabTests` checks): one missing glyph blanks a TMP text.
