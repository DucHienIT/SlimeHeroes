# HUD, scene and the shared view plumbing

## The scene

`Assets/_Mimic/Scene/Gameplay.unity` is edited by hand: it holds the prefab instances and the few
references a prefab cannot hold. (Until 2026-10-29 a scene builder made and wired it; it was retired with
the other builders.)

```
Main Camera   Camera (orthographic) + FrameCamera + AudioListener
Game          MimicGameManager (_database, _ui, _run) + RunManager (_battle) + FeedbackRouter + FpvEye + ScreenShake
              + KeyboardShortcuts
  Battle      BattleManager + EnemyManager, DamageSystem, ItemFiring, ProjectileManager, HexManager, LootManager
              (prefabs + pool parents: foes, shots, fire pools, floor loot on the FieldView's layers)
  Belly       Bag (the belly grid)
World         shaken by ScreenShake: FieldView, BellyView
HudCanvas     in-run HUD (overlay, sortingOrder 10)
UIRoot        menu + overlays + meta managers (UIManager; sorts above the HUD)
AudioManager, EventSystem
```

⚠️ **One AudioListener, on Main Camera.** `Prefabs/Shared/AudioManager.prefab` carries none (it used to,
which made two). Every sound is 2D, so where the listener sits doesn't change the mix.
`SceneIntegrityTests` fails any build scene that doesn't have exactly one.

⚠️ **Scene wiring.** A view root asks for scene objects as `[SerializeField]` fields on its root component
(`MimicGameManager`, `FeedbackRouter`, `FpvEye`, `Camera`, `AudioManager`) and is wired on its scene
instance. The pooled entities' parents are wired there too: EnemyManager `_root` = FieldView/Foes,
BattleManager `_shotRoot` / `_zoneRoot` = FieldView/Shots / Zones, LootManager `_root` = FieldView/Loot, and on UIRoot
`TutorialManager._belly` / `_hud` = BellyView / HudView (the first-run guide points at the belly and FIGHT;
[tutorial.md](tutorial.md)). When
you add such a field, wire it in the scene; nothing fills it for you.

## Coordinates and screens

- **One frame for everything:** the demo's 720×1280 logical frame (y down). `LogicalFrame.ToWorld` maps it
  to world units (1 px = 0.01, centred, y up). The sim's numbers, the demo's layout and the baked art
  (PPU 200 at 2×) all use it unchanged.
- `FrameCamera` fits the full 720 width on tall phones and puts the frame's top under the safe area.
  Extra height goes below the shelf. On screens wider than 9:16 the frame fills the height.
- `FrameRect` does the same for a canvas: a 720×1280 RectTransform exactly over the world frame, so UI
  laid out in logical pixels (anchored top-left) lines up with the field and the belly. With
  `_stretched` (the menu only) the top stays and the bottom reaches down to `_bottomGap` above the
  screen bottom, so pages fill tall screens (see [ui.md](ui.md) "Layout").
- `SortingBand` holds one sorting-order band per layer of the demo's draw order. Never cross a band.

## Feedback

`FeedbackRouter` is the **only** reader of `RunManager.Feedback`. It dispatches each event to the handlers
subscribed for its `FxKind`, plays `Sound` events through `AudioManager.PlayThrottled("sfx_<name>", gap)` (how loud:
`Data/SfxMix.asset`, [art-and-audio.md](art-and-audio.md) "The mix"),
then clears the buffer. Views subscribe in `OnEnable` and run their LateUpdate at
`[DefaultExecutionOrder(100)]`, after the router; `HudView` runs at 110, after the views that set the flags it steps
aside for (`MimicGameManager.ItemHeld` from `BellyView`, `Arriving` from `FieldView`). Cell lists (`StoneBurst`, `Grow`) live in
`Feedback.Cells` only during dispatch, so copy them there.

**Vibration** (Android only) comes from the router too: each `Sound` event and the boss's `BossSpawned` /
`BossDown` look up a buzz (ms, strength 1-255, gap) in `Data/Haptics.asset` (`HapticTable`, `FeedbackRouter._haptics`)
and go through `GameSettings.Vibrate`, which does nothing with the Vibration switch off. A sound with no row does not
buzz: hits, kills, shots and gulps stay quiet, or a fight would buzz without a break. A row buzzes again only after its
gap, and a buzz never cuts off a stronger one still going (a new Android buzz replaces the old). The rows (2026-11-13):

| Buzz | Ms / strength / gap |
|---|---|
| Place (an item set down or turned) | 20 / 60 / 0.05 |
| Bad (a move refused) | 40 / 120 / 0.15 |
| Merge | 40 / 150 |
| Evolve (the banner goes up; the landing is a Boom) | 80 / 255 |
| Spit | 30 / 120 / 0.1 |
| Wave (FIGHT) | 30 / 100 |
| Hurt (the mimic takes damage) | 40 / 140 / 0.3 |
| Boom (bombs, sappers, a boss down, an evolved item landing) | 60 / 200 / 0.15 |
| Steal, Stone | 50 / 160 / 0.2 |
| Win / Lose | 120 / 255, 200 / 255 |
| Boss appears / boss down | 120 / 255, 150 / 255 |

The permission comes from Unity itself: `MyAssets/Scripts/Vibration.cs` (RDG) names `Handheld.Vibrate`, so the build's
manifest gets `android.permission.VIBRATE`. The menu does not buzz (it has no Feedback).

Pausing sets `Time.timeScale = 0`, which freezes every view animation. The sim runs on its own clock
(`MimicGameManager`, fixed 1/60 s, ×2 only in a fight; ×4 and ×8 too in the Editor). Anything that must animate while paused uses
`SetUpdate(true)`.

## Keys and cheats

`Input/KeyboardShortcuts` gives the demo's desktop keys: Space = FIGHT in prep, Esc = pause / resume
(R, rotate while dragging, lives in `BellyInput`).

**Tools ▸ Mimic ▸ Cheats** opens the cheat window (`Editor/MimicCheatsWindow.cs`; the cheats themselves are
`Editor/MimicCheats.cs`, each returning the line the window shows as a notification and logs). It replaced the
Cheats submenu on 2026-12-14 and keeps its names: "Cheats ▸ Heal Mimic" in these docs is the window's
button of that name. The window has a header with the game as it stands (phase, chapter, wave, HP, coins,
speed, the guide's step; live in Play mode), a search box that finds a cheat across the tabs, and four tabs:

| Tab | Groups |
|---|---|
| Run | **Run**: Start Run (chapter + Nightmare, from the menu, no dive), Continue Saved Run, Quit To Menu, Heal Mimic, **Win Now** (`RunManager.CheatWin`: as the last wave's end wins it, the waves left paying nothing; the win goes into the save). **Prep**: Jump To Wave N (any later wave) and to boss wave 5 / 10 (`RunManager.CheatJumpToWave`), Grow The Belly (plays its cells' unlock, belly-and-input.md; Open A Tray Column went with the tray), **Show A Chapter Gift** (sim.md "A chapter's gift"), **Give A Random Star-5 Item** (`RunManager.CheatTopStar`: any item of the data, a star below the top into the belly's first free spot, then evolved there as a merge does it, so the showcase, the flight down and the stomp all play; it counts as a merge). **Items**: Give Item (any item, any star: onto the shelf in prep, else into the belly, `RunManager.CheatGive`), Give Evolution Pair (Bow, Sword) |
| Meta | Add Coins (N), Skill Tree: Unlock All, Skill Tree: Reset, Unlock All Chapters + Nightmare, Unlock Next Chapters (N, 10 by default: Normal only, the loops too), Chapter Gifts: Introduce Again |
| Tutorial | the first-run guide's ladder, each step with a Jump button, and Skip This Step / Back One Step / Skip All / Reset / Skip The First Run / Skip To The Encyclopedia Reveal / Feature Lessons: Play Again (tutorial.md, "Cheats") |
| Save | Clear All PlayerPrefs (a fresh install, outside Play mode, asks first) |

A button greys out where its cheat does nothing; its tooltip says where it works (Play mode, the menu, a run, a prep).
Only the Tutorial and Save tabs work outside Play mode (on the saved game). The mechanics on test that sat in a Rules
tab (Lock Belly In Fight, Loot Waits For Wave End) went on 2026-12-14 (the user's call): the belly is never locked and
loot always waits for the wave's end. The meta cheats write
the real save; the game has no erase button (Settings is the three switches only), so clear it with **Save ▸ Clear
All PlayerPrefs** (or Edit ▸ Clear All PlayerPrefs) outside Play mode.

**Each checkout has its own save in the Editor** (2026-12-16). Every Editor of the game keeps its PlayerPrefs in one
place (keyed by company and product name alone), so two checkouts open side by side (here `C:\Users\PC0129\Lion` and an
older `D:\_WORK\Lion`) read and wrote one save: the older one's guide (14 steps, version 4) wrote `Tutorial` 14, which
this ladder (11) reads as done, so the guide never showed, and each checkout dropped the fields it did not know as it
wrote the save back (runes and skill tree here, equipment there). In the Editor `SaveStore.Key` is the shared key
`mimicGobble.save.v1` plus `@` and a hash of the checkout's `Assets` path; the first time, it starts from the shared
save (an EditorPrefs flag, `Mimic.SaveAdopted.<key>`, so it happens once and Clear All PlayerPrefs then gives a fresh
save). A build uses the shared key. Clear All PlayerPrefs still clears every checkout's save, and the settings keys
(`GameSettings`) are still shared.

**Tools ▸ Mimic ▸ Fight Snapshot ▸ Prep / Fight** (`Editor/FightSnapshot.cs`, 2026-12-15) draws a frame of the run with
the real prefabs (FieldView, BellyView, HudCanvas) into `Captures/fight_prep.png` / `fight_fight.png`, without Play
mode: the views stand in a preview scene on a run built as the tests build one (`MetaRig` + `GameRig`, an in-memory
save; in a fight the bot puts the start kit in the belly first), the views' `Awake` / `Start` / `LateUpdate` called by
reflection, the HUD moved onto the snapshot's camera, tweens completed. The open scene and the save are not touched.
The feedback router is left out (it plays sounds), so sparks, toasts and banners do not show; the floating texts
(damage numbers) are handed to the field by hand (2026-12-16), so their colours can be checked.
`FightSnapshot.Render(fight, chapter, seconds, width, height, path, give)` takes another chapter, a longer fight, a taller
screen (e.g. 720 x 1560 for 9:19.5) or item ids to put in the belly's free cells as the wave starts (star 2), for a fuller
ring. The items' way back from a fight runs on screen time, which edit mode may not advance, so a fight is drawn with
the way out done (`BellyView._fightT` 1). `FightSnapshot.RenderStrip(chapter, wave, times, width, height, path, give)`
draws the FIGHT press frame by frame into one strip (the prep just before it, then each moment of `times`, seconds of
the sim after it, side by side, 360 x 640 each by default): the way into the fight and, from the second wave on, the
walk to the next tunnel.

**Tools ▸ Mimic ▸ Auto Play ▸ Play** (`Editor/MimicAutoPlay.cs`) lets the greedy bot play the real game in Play mode,
for soak tests, balance runs and watching a chapter. Switched on before Play mode, it starts when Play mode does.
The bot is `Editor/GreedyBot.cs`, the same one the EditMode suite runs whole runs with. It acts through the calls a
finger makes, with their sounds and pop-ups:
- **Prep**: it takes the shelf (onto a belly twin, into the belly), then presses FIGHT. The shelf holds all of a wave's
  loot, the reward's item and the kit's loose items.
- **Fight**: nothing to touch since 2026-12-15 (the items fight on their own behind the slime; the tray and the spit went).
- **Reward**: it takes an owned item first, then an item, then the mutation it likes best.
- **Over**: it logs the run (chapter, wave, game time, kills, merges, coins) and the session's tally. With
  **Loop Runs** (kept in EditorPrefs, on by default) it goes back to the menu and starts the same chapter and mode.

From the menu it continues a saved run if there is one; otherwise it starts the run the menu has selected. It skips
the dive and closes any popup silently. Its pauses are real seconds at x1, shorter at x2 to x8, so a run can be
watched at x1 and soaked at x8. It waits while the game is paused or a finger holds an item. It also waits while the
first-run guide's guided-run lessons (DragItem to ThrowItem) are still to come: a warning points to **Cheats ▸ Tutorial:
Skip All**. A run left for the menu any other way (Quit, Home) is not followed by another. Runs pay into the real
save, as a player's do. It lives only in the Editor; there is nothing in the scene or the build.

## No ads, no analytics

The game has no ads, no analytics and no publisher SDK (Lion, MAX, Adjust, Facebook, Firebase, Unity Ads and IAP were
removed on 2026-12-15, the user's call: "just the game"). The rewarded-ad features went with them: the revive offer,
the Rapid Fire booster, the free belly slots, the draft's REROLL and GET ALL, the game over's x2 coins, and the x2
speed lock (x2 is a plain toggle now). A fall with no Phoenix Tear left ends the run at once. The splash is Unity's own,
with the Imba logo alone on white (Player Settings).

## The HUD (`HudCanvas.prefab`, `Scripts/UI/HUD`)

Edit the prefab by hand (it was scaffolded once by a builder, retired since). It follows the demo's
`drawHud`, `drawPreview`, toasts, `drawBanner` and `bubble`, at the same logical positions, drawn with
the GUI Pro-FantasyHero pack ([ui.md](ui.md), "Look"): a navy top bar with the pack's two bottom lines,
the boss bar as `Slider_Border_Tapered_01` (track, fill, `TrackBorder` over the fill;
`BarFill` sits in a `Clip`, the track sprite as a `Mask` inset 3 / 2 px, so its square left end does not poke out
of the tapered cap, see [ui.md](ui.md) "Bars"). The Mimic's HP bar, the same art, was on the top bar until
2026-11-05 and is now on the belly under the stats bar ([belly-and-input.md](belly-and-input.md) "The HP bar"). Then
the FIGHT button (`HudWavePreview` below), toasts on `BaseFrame_Border_Rectangle_H50`, the speech bubble
`BubbleFrame_01`, and a pause button of two drawn bars (the pack has no pause pictogram). The banner's
rays, glows and evolve badges are game FX and stay baked.

| Part | Reads |
|---|---|
| `HudTopBar` | **One row on the dark band over the field since 2026-12-16** (the user's call, with a screenshot: the pause / speed buttons hung over the field once the HP under them had gone to the fight panel; "đổi UI là phải đổi cả UX": the row was laid out anew, not patched). Nothing of the HUD hangs over the field's top any more but the boss bar. Centre y 42, in the band (y 0..84; `TopBar/Bar` stays off). **Left, the coins** this run has earned (`CoinsBg` 156 x 52 at (92, -42), `Coin` 40 px at (36, -42), the number 30 pt from x 60; on the right until 2026-12-17, the user's call: "coin nên để góc trên bên trái"). **Middle, the wave pill** (`WaveBg` 250 x 66 at (360, -42)): `HudMessages.Wave` ("Wave 2/11", 28 pt, at y -32) over **the wave bar** (`WaveBar`, 200 x 14 at (360, -58): a rank row's `Track`, `Area` / `Fill` (`Fill_Yellow`) and `Border`, cloned), how much of this wave is beaten: empty in prep, in a fight 1 - `RunManager.FoesLeft` / `WaveFoes` (the wave's spawn list; a summon adds foes, so the share never goes back within a fight), sliding at most `_waveFillSpeed` 1.5 of the bar a second on screen time, full once the wave is cleared, empty again at the next prep. **Right, what the hand does**: speed and pause (`menu_round`, 60 px, top-left corners (576, -12) and (646, -12); on the left at (84, -12) / (14, -12) until 2026-12-17). The slime's HP is not up here any more (`HudHp`, below). Until 2026-12-16 (two rows): row 1 the coins pill on the left (160 x 52 at x 92) and the wave pill (236 x 52) centred at (360, -34); row 2 (centre y 88) the HP bar and the pause / speed buttons at (568, -58) and (642, -58). Until 2026-12-15 (one 84-px teal bar): the coin 44 px at (34, -40), the number 34 pt from x 62, the wave line at (360, -40), pause / speed 52-px grey plates; pause / speed buttons (the speed button cycles x1 / x2, and x4 / x8 too in the Editor: `MimicGameManager.ToggleSpeed`, label "x{Speed}"). x2 is always open (from 2026-12-11 to 2026-12-15 it was paid with a rewarded ad). Both buttons are off, and Esc pauses nothing, in the first-run guide's run (chapter 1 until the first run ends, `TutorialRuntime.LocksRunButtons`, the user's call, 2026-11-13; sending the app to the background still pauses the fight (`OnApplicationPause`); a lost focus alone (a click outside the Game view, the notification shade) pauses nothing, anywhere, the user's call, 2026-12-17). Laid out from the user's sketch (2026-11-04): the wave box and its PREP / "N left" line went. The HP group (heart, bar, label, shield badge) that sat between the coins and the buttons went down to the belly on 2026-11-05 ([belly-and-input.md](belly-and-input.md) "The HP bar"). On 2026-11-06 (the user's call) the mutation chips went off the bar (the run's mutations are no longer shown in a fight), the wave line moved from under the coins to the middle, and the coin icon and number grew (30 → 44 px, 24 → 34 pt) |
| `HudHp` | The slime's HP (moved here from the belly on 2026-12-15, script `MimicHpView` renamed; how it reads and lays its line out: [belly-and-input.md](belly-and-input.md) "The HP bar"). **Between waves on the stats strip's left half** (2026-12-16; on the top bar's second row, centred at (268, -88), until then): `Frame/SlimeHp` (680 x 52, a `CanvasGroup`, `HudView._hpRoot` / `_hpGroup`) sits on the strip's middle (y = `BellyFrame.StatsY`) and grows, shrinks and fades with it (`BellyFrame.Board`, which `BellyView` sets: 1 in prep, 0 once the fight took the board), so at FIGHT it goes with the strip and the fight panel's copy comes in; `SlimeHp/Hp` at (-122, 0), x0.8 (the panel's copy's place and size), 470 x 44, the pack's tapered bar (`HpFrame`, `HpArea` with `Ghost` and `Fill`, `HpBorder`), the fill red (`skin_Slider_Border_Tapered_01_Fill_Red`, both `_sprite` and `_lowSprite` since 2026-12-16, the user's call: "Thanh Hp thì nên màu đỏ"; it was lime with red only below `_lowHpRatio` from 2026-12-15, red / orange on the belly before), the slime's own picture (`Heart`, now `Slime/slime_back`, 76 x 46) on its left cap, `HpLabel` (and the shield tag) on it. `HudView` ticks it on screen time, not while the strip is gone. **In a fight the HP is the fight panel's** (below) |
| `HudFightPanel` | **The slime's card under it in a fight** (2026-12-16, the user's call, with a reference's hero panel: "put the character's info in the empty space under the slime"). `Frame/FightPanel`, right after `BossBar` (toasts, banners and the bubble draw over it): `Slime/tray_panel` sliced, 680 wide, its top `_gap` 8 px under the slime's feet in the fight (`BellyFrame.FightFeetY`, 1006 on every screen), rising `_rise` 40 px into place and fading in (`CanvasGroup`) as `BellyFrame.Fight` goes from `_inFrom` 0.55 to 1 (the slime landing), out the same way as the items fly home; off at rest and in prep. Nothing in it takes a touch. Down it: **the HP** (a copy of `SlimeHp/Hp` at x0.8, its own `HudHp`; label 28.8 px; the stats strip's line between waves is laid out the same, 2026-12-16), **attack / DEF / heal** on its right (`RunManager.BellyStats`, what the stats strip over the board shows between waves, its icons: `Gear_Sword`, `Skill_Defense`, `Skill_Health`; 26 pt, auto-sized down to 20), the title **DAMAGE** (24) between two thin teal lines, then **the damage ranking**: the belly's items that hit foes (`ActDef.HitsFoes`) and any other that dealt damage, best first by `ItemInstance.Dealt` (a tie keeps the belly's order), one standing `HudRankRow` card each (108 x 140; since 2026-12-17, the user's call: "the icon bigger, only the text", in place of the 48-px rows with a bar): its picture big (74 px) on an 88-px tile in its role's colour (`ItemFrame_Square_02` tinted `MimicPalette.ItemType`), its place on the tile's top-left corner (`ItemIcon_Medal_Gold_1` / `Silver_1` / `Bronze_1` from the FantasyHero pack for the first three, else its number), up to 3 badges of the boosters buffing it from the belly down the tile's right edge (`ItemInstance.Buffs`, the `BuffOnly` ones, on `menu_round` discs, as the ring's badges) and under the tile its damage as text only (in full under 10 000, then 12.3K, 4.56M; 28, auto-sized down to 20). The cards go left to right, `_perLine` 6 a line (`_cardWidth` 108), each line centred, the first line's top `_rowsTop` 94 under the panel's, the lines `_lineHeight` 144 apart (`HudFightPanel.Lay` places them). It shows as many lines as fit down to the screen's bottom less `_bottomMargin` 6 (1 line, 6 cards on 9:16; 2 lines, 12 cards on 9:19.5 and taller), and is as tall as the lines it shows (`_baseHeight` 106 + 144 a line; `_bareHeight` with no card). **What counts**: `ItemInstance.Dealt`, from 0 at each FIGHT (`RunManager.StartWave`): every hit whose `HitOpts.By` is the item (`ItemFiring.HitOptsOf` sets it; the Quartz Shell's burst, the Phoenix Tear's blast and the reflect of the item that gives it too), the burn and poison it left on foes (`Enemy.BurnBy` / `PoisonBy`, the stronger one's; a burn spread passes it on; the Lava Shell's scorch is its), its fire pools (`Zone.By`). Overkill counts, as the floating numbers do; the mutations' thorns, a sapper's chain and the like count on no item. Bookkeeping only: the sim's numbers and balance are unchanged. Test: `DamageRankingTests`; look: `FightSnapshot.Render(true, ...)` |
| `HudBossBar` | `RunManager.Boss`: the boss's name on the bar, HP only as the fill (no number, 2026-11-26). Its `Panel` sits right under the top bar's one row since 2026-12-16 (the frame at y 94..148; 34 px lower, under the HP row, from 2026-12-15) |
| `HudWavePreview` | prep only: the FIGHT button → `MimicGameManager.StartWave`. **No wave info** (2026-12-17, the user's call: "bỏ luôn cái này, ko cần hiện nữa"): the next wave's name and foes are not shown; the wave number is only the top bar's. From 2026-12-16 to 2026-12-17 the foes stood waiting at the road's gate (slots with a shadow and an "xN" pill, the name on a pill over them); before that, from 2026-11-04, it was the pack's wave title `Title_LineTopBottom_03` (a strip between two lines with an emblem, y 120..340). `Content` holds only `Fight`. **FIGHT** (`Fight`, 360 x 96 at y -312, so y 312..408: the speech bubble (y 432..496, below) fits between it and the slime's top; at y -400 until 2026-12-17 the bubble hid the button's lower half, the user's screenshot; 300 wide until 2026-12-16, when the old "Recycle & Fight" label spilled past its ends: its `Text` spans the button less 22 px a side, no wrap, auto-sized 28..40; its pivot (0.5, 1) is the old flip's). **The shelf warning** (the user's call, 2026-12-17, in place of the "Recycle & Fight" flip of 2026-11-26, itself in place of a confirm popup tried and dropped that day): loot still on the shelf is sold with the press that starts the wave, so **the run's first FIGHT press while the shelf holds any** (`Combat.Floor` not empty) starts nothing (`MimicGameManager.WarnShelf` -> `RunManager.WarnShelf`): a toast (`ToastKind.ShelfSold`, "Leftover treasure turns into coins!", coral `#ff8a6a`, `HudToasts` as any toast) and every item on the shelf hops straight up the screen (a merge's bounce, `ItemInstance.StartHop` at `ShelfWarnHop` 1, not toward the camera: the user asked for "giật lên"), left to right over `ShelfWarnRipple` 0.12 s by where each lies (`FloorLoot.ShelfX`), with `UiSfx.Denied`. The button itself does not change. **Once a run** (`RunManager.ShelfWarned`, cleared by `Setup`, so a new run and a continued one warn again): any later press, in that prep or a later one, starts the wave and sells. An empty shelf warns of nothing and keeps the warning for later. The first-run guide's run warns too: its hand points at FIGHT only in the run's first prep (StartFight), and while a lesson keeps FIGHT shut (`TutorialRuntime.AllowsFight`) a press does nothing. The Space key starts the wave without the warning. `OnlyTheRunsFirstFightPressWithLootOnTheShelfWarns`, `AnEmptyShelfWarnsOfNothing`. Hidden while `MimicGameManager.ItemHeld` (set by `BellyView`): the item info card and the drag ghost are world sprites under this overlay. A run's first prep shows nothing until the field's walk out of the dark has played (`MimicGameManager.Arriving`, set by `FieldView`: 2026-11-04, the user's call), and FIGHT fades in over `_fadeTime` 0.25 s each wave as it first shows (a `CanvasGroup` on `Content`; not again after an item is let go) |
| `HudToasts` | `FxKind.Toast`, three rows, colours from `MimicPalette.Toast`. Each lives `_life` 1.6 s, the last 0.5 s fading (2026-12-14, the user's call: toasts stayed too long; it was 2.4 s). No toast when a foe calls its guards or summons ("The Paladin calls his guards!", "calls for help"), nor when a boss falls ("... defeated!"): the user's call, 2026-12-09. Their `ToastKind`s and templates stay, since the palette and `HudMessages` index by the enum |
| `HudBanner` | `FxKind.Banner` (evolve, phoenix; the ultimate evolve only when no showcase is up for its item). No card (the user's call, 2026-11-12: the dark card it had for a while went): it stands straight on the run (dimmed behind it, below), centred at logical (360, 640), the screen's middle (the user's call, 2026-11-12), and the fonts' dark outline and underlay keep it readable; the title (56, purple gradient), the glow and the rays behind the item (`Icon`, 170-px box at (360, 610): `ItemFlight.Banner*` must match), a row of `Grade_Star`s under it (`_stars`, one a star of an evolved item, centred, `_starStep` 46; it replaced the "4" badge), the new name (`Sub`, 40, auto-sized down to 26) and what it does now (`Desc`, 24, wraps on 2 lines, auto-sized down to 18). It pops in from x0.7 with a little overshoot over 0.3 s. A star-4 evolution's item is up in the banner (`ItemInstance.InBanner`): when it leaves to fly down into its place, the banner hides its picture and fades out over 0.5 s ([belly-and-input.md](belly-and-input.md), "Evolutions"). Meanwhile `Banner/Dim` (first child, under `Content`, so it neither pops nor fades with the banner; black at 0.93 on its Image, its `CanvasGroup` driven by `HudBanner`, no raycast; stretched over the frame and 1280 px below it, since the canvas matches 720 wide) dims the run and the HUD under the banner (the user's call, 2026-11-12). It comes in over 0.2 s and is gone by the end of the item's hold (its last 0.3 s), before the item flies down under it. A phoenix banner has none |
| `HudShowcase` | The top star's showcase (the user's call, 2026-11-12, from a reference video's "GEAR MAXED" screen, then made calmer: "không cần giống ref"): `FxKind.Banner` `EvolveMax` for `RunManager.Showcase`'s item. The run stands still under it (`RunManager.StandsStill`, `Time.timeScale` 0), so it runs on screen time (DOTween `SetUpdate(true)`), one sequence. `Showcase` is `HudCanvas`'s last child (over the whole HUD), `Root` off at rest: `Dim` (full screen, 0.96: the project blends in linear space, so a lighter dim lets the run show through brightly; a raycast target, so no click gets past it), `Stage` (720 x 1280 on the frame's top), `Blink` (full-screen, warm). Laid out down the screen: title at y 250, the item at 470, stars 630, name 700, tags 758, the power card at 905. The beats (timings are fields in the Inspector): **1** the dim comes in over 0.15 s with the one screen flash, soft (`_openBlink` 0.3, out in 0.3 s), the item (`Icon`, 230-px box at (360, 470): `ItemFlight.Showcase*` must match; its top star's own picture, `IconCatalog.Item`) bursts in from 0 with an overshoot and a turn, on gold rays (`banner_rays_gold`, 600) over faint purple ones (`banner_rays_purple`, 680, alpha 0.3) turning the other way, a breathing glow (`glow_torch`), a shock ring (`ring_glow`, alpha 0.6) and 12 sparks (`twinkle`) flying out; **2** the title (`HudMessages` banner title for `EvolveMax`, gold gradient) comes down from x2.6 (`_slamSfx` boom); **3** the stars (`Grade_Star`) pop in one by one (`_starSfx` place), the top one slams from x2.4 (`_lastStarSfx` merge); the item's own name (`ItemDef.Name`) rises in and its tag pills pop (palette colours, text dark or light by `MimicPalette.DarkTextAbove`, in the plain `AfacadFlux-ExtraBold SDF` like the info card's: the `_OutlineDark` one's navy outline swallowed the dark text on a light pill); **4** the power card (620 x 196: its top evolution's name, 30 auto-sized, and line, 22, wrapping, auto-sized down to 17) rises with a shade, a lock and the locked header "5-STAR POWER" (both headers are `ribbon_gold`, 320 x 72 at y 90 over the card's top edge, pixels-per-unit multiplier 0.95 so the ends scale with the height; their text is boxed on the plate, 256 x 39 at y +7.5, not on the whole rect: the ribbon's lower part is its baked shadow, and text centred on the rect spilled out under the plate); it sits locked `_lockedHold` 0.3 s, then breaks open: the lock flies off, the shade goes, the card alone flashes (`_cardFlashPeak` 0.7), "NEW POWER!" pops, a gold ring (`BadgeRing`) swells out of the lock's badge and 8 sparks fly out of it (`_unlockSfx` evolve); **5** it stays `_readHold` 1.2 s for the card to be read, then closes itself (no TAP TO CONTINUE, the user's call, 2026-11-12). Nothing shakes or wobbles in it, and the screen flashes only once (the user's calls, 2026-11-12). No tap skips or closes it (the user's call, 2026-11-12: it always plays to the end). Closing calls `MimicGameManager.CloseShowcase`: the picture goes (the item flies down from there now) and the rest fades out over `_fadeOut` 0.25 s, taking no touch. Closed under it (the run left from the pause), it goes at once (`Tick`). |
| `HudNewItem` | A chapter's gift's introduction, once per item (`BannerKind.NewItem` for `RunManager.Showcase`'s item; the user's calls, 2026-11-19 from a reference video's "New Gear!" screen, and 2026-11-20: played on `HudShowcase` it looked like the top star's; [sim.md](sim.md) "A chapter's gift"). `NewItem` is `HudCanvas`'s child right after `Showcase`, `Root` off at rest; the run stands still under it and it runs on screen time, as the showcase. **A basic popup the player answers since 2026-12-17** (the user's call, with a screenshot: "sửa lại UX cho popup này luôn, để không giống game cũ"; from 2026-11-20 it was a free-standing screen on a teal dim: a big "NEW ITEM!", the item floating on cyan glows, a dark panel with its shape on belly cells, and it closed itself after 2.5 s). `Root/Dim` (`#050D10` 0.96, a raycast target), then `Stage/Panel`, a clone of the Confirm popup's panel ([ui.md](ui.md) "Basic popups"), 600 x 876 from stage y 228 (no layout group: the picture must sit where the flight starts). Down it: the title band ("New item!", `HudMessages` banner title); the item on a 264 jelly slot (`Slot`, `draft_slot_green`, the draft's item colour) on a soft cyan light (`Glow`, `glow_torch` 460, under the band), the picture (`Icon`, the 230 box at stage (360, 470) that `ItemFlight.Showcase*` flies from); its tag pills on the slot's foot (palette colours, text dark or light by `MimicPalette.DarkTextAbove`); its name (Nunito Black 46, auto-sized down to 30); `About`: what it does (`ItemDef.Desc`, 26, auto down to 22, two lines) over its numbers now as dark pills (`Chips/Chip0..2`, `popup_well`, icon 36 + Nunito Black 30, laid out by a row: damage, or heal / shield, or armor, or coins a wave, then the cooldown; no neighbours yet); `Evo`, its top evolution locked in a dark well (the top star's own picture on a slate badge with a lock, "Unlocks at 5 stars" 22, the name gold 28, its line 22); and **Take it!** (`Take`, a lime pill 340 x 92). No item shape on cells any more (the reward cards dropped theirs as "stray squares", 2026-12-16). The beats (fields in the Inspector): **1** the dim comes in, the popup pops from x0.85 (`_openSfx` reward_appear); **2** the item drops onto its slot from x0.4 and 60 px up (`_itemSfx` card_revealed), the light swells; then the item floats 6 px and the light breathes; **3** the name rises and the tag pills pop, then `About`, then `Evo`, 0.15 s apart; **4** **Take it!** pops in, and only then takes a press (its `CanvasGroup` is not interactable before: no tap skips the intro). The press (`_takeSfx` place) calls `MimicGameManager.CloseShowcase`: the picture flies down into its place as a top star's does, the rest fades over `_fadeOut` 0.25 s. It never closes by itself. |
| `HudCoinFly` | `FxKind.Sold`: the shelf's leftovers sold at the FIGHT press ([belly-and-input.md](belly-and-input.md) "Sold at FIGHT"; the user's call, 2026-11-04); and `FxKind.Paid`: a belly Resource item's coins after a wave, from its cell point turned into the screen by `HudView` through `MimicGameManager.BellyFrame` ([sim.md](sim.md) "Resource items", 2026-11-19). The sales of one frame fly as a lot (`Tick`, after the router): from where each item lay, 1 coin per `_valuePerCoin` 4 of its coins (at most `_coinsPerItem` 3) pops out (`_popTime` 0.2 s, items `_itemStagger` 0.07 s apart), waits `_holdTime` 0.15 s, then flies on a bowed curve (`_bow` 90 px, every other coin the other way) into the top bar's `Coin` (`_flyTime` 0.55 s, ease in, to `_endScale` 1.1, the 40-px coin landing at the top bar's 44-px `Coin`); as an item's last coin lands the icon punches and `sfx_ui_collect_coin` plays (`_landSfx`, at most every 0.05 s; `sfx_heal` until 2026-11-13). Meanwhile "+N" for the lot (`Gain`: coin icon + `GainText`, gold `AfacadFlux-ExtraBold SDF_OutlineDark` 44) pops at (360, 280) over the shelf, rises 50 px and fades over 1.2 s. The top bar counts the coins in as they land: `HudTopBar.Tick` shows `Earned.Coins` less `HudCoinFly.Flying`. `CoinFly` is the `Frame`'s last child (the coins over the top bar) with 30 authored coins (`Coin0..29`, off at rest; with none free a coin is just counted in); back to the menu, `Stop` drops what still flies |
| `HudSpeech` | `FxKind.Speech`, hidden under a banner or the showcase. The pack's `BubbleFrame_01` at 2/3 (2026-11-04, the user's call: the tail hung inside the bubble, anchored 55 px under the top of a 92-px bubble): `Bubble` (`_Bg`, sliced ppu x1.5, 64 tall, its bottom-centre at (420, 496), its tail on the slime's top right (at (200, 512) over the Mimic's mouth until 2026-12-15), going down with the slime's top in a fight (`Tick`'s `drop`, `BellyFrame.HeroTopDrop`, 2026-12-16), width = text + `_padding`) with `BgShadow` along its bottom, `Tail` (`_ArrowBg`) anchored on the bottom edge 5.5 px down, so it covers the border and its tip reaches the jaw, and `TailShadow` over it; nothing in it takes a touch |
| hurt flash | `RunManager.HurtFlash` |
| `BlockTouches` | `HudCanvas`'s child between `Frame` and `Showcase`, off at rest. It is an invisible full-canvas raycast target that `HudView` turns on from an evolution's banner event (star 4 or the top star) until its item lands, so no click reaches the run meanwhile; under the showcase its `Dim` takes the clicks ([belly-and-input.md](belly-and-input.md), "Evolutions": No click meanwhile) |

Every word is in `HudMessages.asset` (toast templates with `{item} {enemy} {chapter} {n} {text}`, the
Mimic's lines, banner titles, labels). Labels are rewritten only when their value changes.
