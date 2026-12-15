# HUD, scene and the shared view plumbing

## The scene

`Assets/_Mimic/Scene/Gameplay.unity` is edited by hand: it holds the prefab instances and the few
references a prefab cannot hold. (Until 2026-10-29 a scene builder made and wired it; it was retired with
the other builders.)

```
Main Camera   Camera (orthographic) + FrameCamera + AudioListener
Game          MimicGameManager (_database, _ui, _run) + RunManager (_battle) + FeedbackRouter + FpvEye + ScreenShake
              + MimicAnalytics + KeyboardShortcuts
  Battle      BattleManager + EnemyManager, DamageSystem, ItemFiring, ProjectileManager, HexManager, LootManager
              (prefabs + pool parents: foes, shots, fire pools, floor loot on the FieldView's layers)
  Belly       Bag (the belly grid)
World         shaken by ScreenShake: FieldView, BellyView
HudCanvas     in-run HUD (overlay, sortingOrder 10)
UIRoot        menu + overlays + meta managers (UIManager; sorts above the HUD)
AudioManager, AdsManager, EventSystem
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
  Extra height goes below the tray. On screens wider than 9:16 the frame fills the height.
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
Cheats submenu on 2026-12-14 and keeps its names: "Cheats ▸ Tower: Fill Tickets" in these docs is the window's
button of that name. The window has a header with the game as it stands (phase, chapter, wave, HP, coins, level,
speed, the guide's step; live in Play mode), a search box that finds a cheat across the tabs, and five tabs:

| Tab | Groups |
|---|---|
| Run | **Run**: Start Run (chapter + Nightmare, from the menu, no dive), Continue Saved Run, Quit To Menu, Heal Mimic, **Win Now** (+N Equipment, 12 by default: `RunManager.CheatWin`: as the last wave's end wins it, the waves left paying nothing, with N Equipment items more than the win drops, so the result panel's tiles scroll past two rows; not in the Tower; the items and the win go into the save), **Rapid Fire: Offer Again** (sim.md "The Rapid Fire booster"). **Prep**: Jump To Wave N (any later wave) and to boss wave 5 / 10 (`RunManager.CheatJumpToWave`), Grow The Belly / Open A Tray Column (each plays its cells' unlock, belly-and-input.md), Offer Free Slots, **Show A Chapter Gift** (sim.md "A chapter's gift"), **Give A Random Star-5 Item** (`RunManager.CheatTopStar`: any item of the data, a star below the top into the belly's first free spot, else the tray, then evolved there as a merge does it, so the showcase, the flight down and the stomp all play; it counts as a merge). **Items**: Give Item (any item, any star, into the tray), Give Evolution Pair (Bow, Sword) |
| Meta | Add Coins (N), +1 Account Level, Unlock All Chapters + Nightmare, Unlock Next Chapters (N, 10 by default: Normal only, the loops too), Chapter Gifts: Introduce Again, Talents: Max All / Reset All (talents are snapshotted when a run starts, so set them in the menu), x2 Speed: Shut Again, the Equipment set (ui.md, "Equipment") |
| Features | Daily Login, **Daily Quests**: Complete All (`QuestManager.CheatCompleteAll`: each counter of the day's quests rises to its goal, so every quest waits ready to claim; nothing is claimed, so CLAIM then fills the track; the counters it raises are lifetime ones and stay raised) / Reset Today (`CheatResetDay`: the day drawn again, the same quests at no progress, nothing claimed, every chest shut), AFK (+1 hour, N hours, to the cap, greet again, refill Quick Patrol, unlock again), the Tower (tower.md) |
| Tutorial | the first-run guide's ladder, each step with a Jump button, and Skip This Step / Back One Step / Skip All / Reset / Skip The First Run / Skip To The Talents Lesson (tutorial.md, "Cheats") |
| Save | Clear All PlayerPrefs (a fresh install, outside Play mode, asks first) |

A button greys out where its cheat does nothing; its tooltip says where it works (Play mode, the menu, a run, a prep).
Only the Tutorial and Save tabs work outside Play mode (on the saved game). The mechanics on test that sat in a Rules
tab (Lock Belly In Fight, Loot Waits For Wave End) went on 2026-12-14 (the user's call): the belly is never locked and
loot always waits for the wave's end. The meta cheats write
the real save; the game has no erase button (Settings is the three switches only), so clear it with **Save ▸ Clear
All PlayerPrefs** (or Edit ▸ Clear All PlayerPrefs) outside Play mode.

**Tools ▸ Mimic ▸ Auto Play ▸ Play** (`Editor/MimicAutoPlay.cs`) lets the greedy bot play the real game in Play mode,
for soak tests, balance runs and watching a chapter. Switched on before Play mode, it starts when Play mode does.
The bot is `Editor/GreedyBot.cs`, the same one the EditMode suite runs whole runs with. It acts through the calls a
finger makes, with their sounds and pop-ups:
- **Prep**: it merges tray items into belly twins and places the rest. It takes the shelf (onto a belly or tray twin,
  into the belly, into the tray), then presses FIGHT. The shelf holds all of a wave's loot; the tests' runs skip the shelf.
- **Fight**: it tidies the tray every 0.5 s of game time. A tray item with no room is spat at the front foe.
- **Reward**: it takes an owned item first, then an item, then the mutation it likes best.
- **Over**: it logs the run (chapter, wave, game time, kills, merges, coins) and the session's tally. With
  **Loop Runs** (kept in EditorPrefs, on by default) it goes back to the menu and starts the same chapter and mode.

From the menu it continues a saved run if there is one; otherwise it starts the run the menu has selected. It skips
the dive and closes any popup silently. Its pauses are real seconds at x1, shorter at x2 to x8, so a run can be
watched at x1 and soaked at x8. It waits while the game is paused or a finger holds an item. It also waits while the
first-run guide's guided-run lessons (DragItem to ThrowItem) are still to come: a warning points to **Cheats ▸ Tutorial:
Skip All**. A run left for the menu any other way (Quit, Home) is not followed by another. Runs pay into the real
save, as a player's do. It lives only in the Editor; there is nothing in the scene or the build.

## Analytics

`Analytics/MimicAnalytics` sends Lion Analytics mission events from the phase machine and the run's `Fell` /
`Revived` events alone; gameplay never calls the SDK. Two missions are open at once, as in the old ColorTD
adapter's spec (2026-11-06): the chapter (`mission_type` `main`, `main_<chapterId>[_hard]`) and the wave inside
it (`mission_type` `level`, `wave_<n>[_hard]`). Both carry `mission_id` = chapter number and the chapter's
attempt (counted per chapter + mode in PlayerPrefs; a run continued after the app closed, `RunManager.Resumed`,
keeps its attempt). Prep with no chapter open → chapter started. Fight → wave started. Reward → wave completed.
Over → wave then chapter completed or failed (`mimic_destroyed`). Back to the menu → wave then chapter abandoned.

Soft fail / revive, on **both** missions, so the fail and revive rates read per chapter and per wave (2026-11-10):
the revive offer opening (the Mimic's first fall of the run, `RunManager.Fall` → `Fell`; see [ui.md](ui.md)
"Revive") is a `mission_step` `soft_fail` (`gameplay_data.soft_fail_reason` = `mimic_destroyed`); the rewarded
ad watched to its reward (`RunManager.Revive` → `Revived`) is a `mission_step` `revive`
(`gameplay_data.revive_source` = `rewarded_ad`). Turning it down (X / countdown) or a second fall sends the
fails at once, with no soft fail. The Phoenix Tear's rise is an item effect and sends nothing. Revive rate =
revive / soft_fail, fail rate = mission_failed / mission_started. `step_name` is validated against `soft_fail` /
`revive` / `ftue` only.

Ads: `MimicAnalytics` sets `AdsManager.AdContextProvider`, so every `reward_video_*` / `interstitial_*` event
LionAds fires carries the chapter mission in `mission_data` (type, name, id, attempt). The rewarded placements:
`RV_Revive` (the revive offer), `RV_DoubleCoins` (the game over's x2), `RV_RapidFire` (the booster, `HudHaste`),
`RV_Reroll` (the draft's reroll), `RV_FreeSlots` (the free belly slots beside FIGHT, `HudWavePreview`), `RV_GetAll`
(the draft's GET ALL, `RewardOverlay`), `RV_Speed` (x2 speed for 60 minutes, `HudTopBar`). The
boosters send no mission step of their own (`step_name` takes only `soft_fail` / `revive` / `ftue`).

Every mission event carries `additional_data`: `mission_data` (`is_tutorial`, and `step_count` on steps),
`gameplay_data` (`mission_progress`: the wave's dead foes / its foes, the chapter's (waves cleared + that) / waves;
`time_in_level`: `WaveT` / `Run.Time` in whole seconds), `economy_data.coin_balance`.

Firebase mirror (optional, for checking Lion's numbers): LionKit's `FirebaseMirror` copies `game_started`,
`mission_*` and the rewarded / interstitial show events to Firebase Analytics under Lion's names, with the
mission fields, `step_name`, `fail_reason`, `placement` and the `additional_data` keys above flattened. It only
listens to `LionAnalytics.OnLogEvent` (raised after Lion has sent), so Lion's sending is untouched. Compiled in
only with `FIREBASE_PRESENT` (Firebase installed through Lion's Settings Manager) and `LIONKIT_FIREBASE_MIRROR`
(**Tools ▸ LionKit ▸ Firebase Mirror**, a checkmark; the build log prints ON / OFF). Device builds only; check
it in Firebase DebugView (`adb shell setprop debug.firebase.analytics.app co.imba.mimicmunch`).

## The HUD (`HudCanvas.prefab`, `Scripts/UI/HUD`)

Edit the prefab by hand (it was scaffolded once by a builder, retired since). It follows the demo's
`drawHud`, `drawPreview`, toasts, `drawBanner` and `bubble`, at the same logical positions, drawn with
the GUI Pro-FantasyHero pack ([ui.md](ui.md), "Look"): a navy top bar with the pack's two bottom lines,
the boss bar as `Slider_Border_Tapered_01` (track, fill, `TrackBorder` over the fill;
`BarFill` sits in a `Clip`, the track sprite as a `Mask` inset 3 / 2 px, so its square left end does not poke out
of the tapered cap, see [ui.md](ui.md) "Bars"). The Mimic's HP bar, the same art, was on the top bar until
2026-11-05 and is now on the belly under the stats bar ([belly-and-input.md](belly-and-input.md) "The HP bar"). Then
the wave preview on the pack's wave title
`Title_LineTopBottom_03` (no box: see `HudWavePreview` below), toasts on `BaseFrame_Border_Rectangle_H50`, the speech bubble
`BubbleFrame_01`, and a pause button of two drawn bars (the pack has no pause pictogram). The banner's
rays, glows and evolve badges are game FX and stay baked.

| Part | Reads |
|---|---|
| `HudTopBar` | on the left the coins this run has earned (`RunManager.Earned.Coins`, `ItemIcon_Coin_Gold` 44 px at (34, -40), the number at 34 pt from x 62); the wave line (`HudMessages.Wave`: "Wave 2/11", 30 pt) centred on the bar at (360, -40); pause / speed buttons (the speed button cycles x1 / x2, and x4 / x8 too in the Editor: `MimicGameManager.ToggleSpeed`, label "x{Speed}"). **x2 for a video** (2026-12-11, the user's call; the rules in [sim.md](sim.md) "x2 speed for an ad"): while x2 is shut (`MimicGameManager.SpeedLocked`) the button reads "x2" and wears `Speed/Ad` (the Rapid Fire button's video badge, 24 px, its centre (48, -4) from the button's top-left corner, clear of the label and of Pause); a tap shows a rewarded ad (`RV_Speed`), a fight held meanwhile (`MimicGameManager.Hold`, as `HudHaste`'s; not while that booster holds the run), and watched to its reward x2 opens and turns on (`UnlockSpeed`). An ad that did not show or was skipped says the "No video" toast (`HudMessages._hasteNoAd`). While open, `Speed/Tag` (the Rapid Fire tag's navy pill, 64 x 24, centred on the button's bottom edge, 2 px up, so it stays inside the bar clear of its gold line; until 2026-12-14 it hung 6 px under the button, across the line) counts the time left: `HudMessages._speedMinutes` "{0}m" rounded up, the last minute `_speedSeconds` "{0}s", 20 pt; both are off, and Esc pauses nothing, in the first-run guide's run (chapter 1 until the first run ends, `TutorialRuntime.LocksRunButtons`, the user's call, 2026-11-13; leaving the app still pauses the fight, on a device only: in the Editor a lost focus pauses nothing, the user's call, 2026-11-23). Laid out from the user's sketch (2026-11-04): the wave box and its PREP / "N left" line went. The HP group (heart, bar, label, shield badge) that sat between the coins and the buttons went down to the belly on 2026-11-05 ([belly-and-input.md](belly-and-input.md) "The HP bar"). On 2026-11-06 (the user's call) the mutation chips went off the bar (the run's mutations are no longer shown in a fight), the wave line moved from under the coins to the middle, and the coin icon and number grew (30 → 44 px, 24 → 34 pt) |
| `HudBossBar` | `RunManager.Boss`: the boss's name on the bar, HP only as the fill (no number, 2026-11-26) |
| `HudHaste` | The Rapid Fire booster (the user's call, 2026-11-26; the rules in [sim.md](sim.md) "The Rapid Fire booster"). `Frame/Haste`, right after `Toasts` (under the banners and the speech bubble), the frame's whole rect. **The button** (`Slot`, centre (656, 330), 96 px; the frame 84 px, made small on the user's call): in a fight while `RunManager.HasteOffered` (not in the first-run guide's run, `TutorialRuntime.LocksRunButtons`), on the field's right edge, clear of the toasts' rows (124 / 176 + 52 a row) and the boss bar. The pack's skill frame (`SkillFrame_01_Bg` sliced in navy, a `Mask`; `SkillFrame_01_Border_Blue` over it), the bolt `ItemIcon_Energy_Blue` (64 px), a video badge (`Ad`: green circle + `Pictoicon_Movie`, the revive button's) on its top-right corner, and the tag under it (`Fx/pill` navy, `HudMessages._hasteTag` "RAPID FIRE", 18 pt). It pops in (`_popIn` 0.45 s OutBack), then only breathes, softly (x`_breatheScale` 1.04, `_breathe` 0.8 s each way): no rays, no glow, no ping while it waits (the user's call: fewer effects on the button). Its cyan glow (`Glow`, `glow_torch`) and its outline's ping (`Ping`) show only as the bolt lands, and the glow again as the booster ends. Out of a fight it goes, and comes back with the next one. It fades away while a finger holds an item (`MimicGameManager.ItemHeld`: the info card and the ghost are world sprites under the HUD). **The tap** shows a rewarded ad (`AdsManager.ShowRewardedAd`, placement `RV_RapidFire`), the run held meanwhile (`MimicGameManager.Hold`: the ad sends the app to the background and the pause stays shut). An ad that did not show or was skipped lets the run go and says `_hasteNoAd` ("No video right now, try again") on the menu toast (`UIManager.Toast`, as the revive's); the button stays. **The burst** (watched to its reward, `MimicGameManager.StartHaste`), over the still-held run on screen time (`SetUpdate(true)`; `Burst` is drawn over `Slot`): **1** the dim (`Dim`, 0.8, stretched over the frame and 1280 px below it like the banner's; a raycast target, so no tap gets through) and one soft cyan flash (`Flash`, 0.5, out in 0.35 s), the big bolt (`Icon`, 210 px at (360, 560)) bursting in from 0 with an overshoot and a turn (`_iconPop` 0.45 s) on two layers of rays turning opposite ways, a breathing glow, a shock ring (`ring_glow` to x3.2) and 12 white sparks (`Fx/dot` 11 x 40) flying out (`_openSfx` reward_appear); **2** "RAPID FIRE!" (`_hasteTitle`, white to cyan as `HudNewItem`'s title, 66 pt) comes down from x2.4 (`_slamSfx` ui_upgrade) and the line under it rises (`_hasteLine` "All weapons reload {x}x faster", `{x}` = 1 / `CdMul`, 30 pt); **3** read for `_read` 0.7 s, then all but the bolt fades out (`_fadeOut` 0.25 s) while the bolt flies on a bow into the button (`_flyTime` 0.42 s, ease in, down to the button bolt's size). It lands (~1.85 s after the ad): the button pops from x1.35, its glow flares, its outline pings once, the energy wedge (`Fill`, a radial wedge from the top clipped by the frame's `Mask`) sweeps full (`_fillSweep` 0.35 s), `_landSfx` merge, and the run goes on: the belly's items light up ([belly-and-input.md](belly-and-input.md), "Rapid Fire"). **Running**: the wedge drains with `HasteLeft / Time`, the tag counts `{0}s` (`_hasteSeconds`) on `_tagActive` blue, the button stays still; the last `_warnSeconds` 5 go warm (`_tagWarn`, `_fillWarn`), the tag popping from x1.35 each second. A fight that starts with time left brings it back popping in as the timer. **The end**: the bolt flares to x1.7 with the glow while the button fades out (`_endTime` 0.45 s, `_endSfx` ui_skill_rotate_done); gone for the run. Back to the menu, `Stop` drops it at once and lets go of a hold it keeps. Nothing shakes. |
| `HudWavePreview` | prep only: the next wave's name, foes and counts, and the FIGHT button → `MimicGameManager.StartWave`. **Recycle & Fight** (the user's call, 2026-11-26; a confirm popup was tried first and dropped the same day): while loot lies on the shelf (`Combat.Floor` not empty: it is sold with the press; the loot tray under the belly does not count), the first FIGHT press only flips the button over about its upright middle (`Fight`'s pivot is (0.5, 1) for it, x 360) to `HudMessages._recycleFight` "Recycle & Fight", `_flipTime` 0.3 s InOutSine, words swapped edge-on so they never read mirrored, with the tap sound. A press on that side starts the wave; left alone `_recycleHold` 2 s it flips back to FIGHT. No press counts while it turns. Scaled time: the pause freezes the flip and the 2 s. Hidden (the wave started, an item taken up) it is back on its FIGHT side at once. The first-run guide's run flips too (feedback, 2026-11-26: it was left out at first): its hand points at FIGHT only in the run's first prep (StartFight), before any loot, and while a lesson keeps FIGHT shut (`TutorialRuntime.AllowsFight`) a press does nothing. The Space key starts the wave without the flip. **Free slots for an ad** (the GD's sheet, 2026-12-08; the rules in [sim.md](sim.md) "Free belly slots for an ad"): while the prep offers them (`RunManager.SlotAdOffered`; not in the first-run guide's run, `TutorialRuntime.LocksRunButtons`) `FreeSlots` shows on FIGHT's left (x 200, FIGHT's y, so it goes down with it to `_compactFightY`) and FIGHT stands at `_pairFightX` 520 (300 wide each, 20 apart). It is FIGHT cloned: `Button_01_Mian_l_Bg_Mint` with FIGHT's `SkinDeco`, the `Pictoicon_Movie` clapper (`Ad`, 54 px) and the label (`HudMessages._slotAd` "FREE {n} SLOTS", `_slotAdOne` "FREE 1 SLOT": the cells the ad would open, `RunManager.SlotAdCells`), both in dark teal ink, the label auto-sized 34 down to 24. A tap shows a rewarded ad (`RV_FreeSlots`); no tap counts on either button meanwhile. Watched to its reward, `MimicGameManager.TakeSlotAd` opens the cells (their unlock plays in the belly), the button goes and FIGHT slides back to x 360 (`_slideTime` 0.25 s, OutCubic). An ad that did not show or was skipped leaves the button, with the "No video" toast (`HudMessages._hasteNoAd`). No hold on the run: a prep has no fight to freeze. Drawn as the pack's wave title `Title_LineTopBottom_03` from `Play_UI_Action` (the user's call, 2026-11-04: the `Popup_Box` panel under a `Title_Ribbon_01` "WAVE n / N" read heavy): `Strip` (`_Bg`, navy 70 %, fading at both ends) between `Lines` (thin cream lines, top one with the ring) and an `Emblem` on top (`_CenterBg_Navy` + `_CenterIcon_1`; a boss wave: `_CenterBg_Red` + the skull `_CenterIcon_2`, pink lines, gold name), from y 120 to 340; on the strip the wave's name (+ `NightmareSuffix` in Nightmare) and the foes. The wave number is only the top bar's, and FIGHT lost its "wave n" sub line (y -400, 44 px lower than before, the user's call). Hidden while `MimicGameManager.ItemHeld` (set by `BellyView`): the item info card and the drag ghost are world sprites under this overlay, where the demo draws them over the preview. While the last wave's loot waits on the shelf (`Combat.Floor` not empty; [belly-and-input.md](belly-and-input.md) "The shelf") only FIGHT stays: `_details` (strip, lines, emblem, wave name, foes) go off and the button moves down to `_compactFightY` (-436, under the shelf's board). A run's first prep shows nothing until the field's walk out of the dark has played (`MimicGameManager.Arriving`, set by `FieldView`: 2026-11-04, the user's call), and each wave's preview fades in over `_fadeTime` 0.25 s as it first shows (a `CanvasGroup` on `Content`; not again after an item is let go) |
| `HudToasts` | `FxKind.Toast`, three rows, colours from `MimicPalette.Toast`. Each lives `_life` 1.6 s, the last 0.5 s fading (2026-12-14, the user's call: toasts stayed too long; it was 2.4 s). No toast when a foe calls its guards or summons ("The Paladin calls his guards!", "calls for help"), nor when a boss falls ("... defeated!"): the user's call, 2026-12-09. Their `ToastKind`s and templates stay, since the palette and `HudMessages` index by the enum |
| `HudBanner` | `FxKind.Banner` (evolve, phoenix; the ultimate evolve only when no showcase is up for its item). No card (the user's call, 2026-11-12: the dark card it had for a while went): it stands straight on the run (dimmed behind it, below), centred at logical (360, 640), the screen's middle (the user's call, 2026-11-12), and the fonts' dark outline and underlay keep it readable; the title (56, purple gradient), the glow and the rays behind the item (`Icon`, 170-px box at (360, 610): `ItemFlight.Banner*` must match), a row of `Grade_Star`s under it (`_stars`, one a star of an evolved item, centred, `_starStep` 46; it replaced the "4" badge), the new name (`Sub`, 40, auto-sized down to 26) and what it does now (`Desc`, 24, wraps on 2 lines, auto-sized down to 18). It pops in from x0.7 with a little overshoot over 0.3 s. A star-4 evolution's item is up in the banner (`ItemInstance.InBanner`): when it leaves to fly down into its place, the banner hides its picture and fades out over 0.5 s ([belly-and-input.md](belly-and-input.md), "Evolutions"). Meanwhile `Banner/Dim` (first child, under `Content`, so it neither pops nor fades with the banner; black at 0.93 on its Image, its `CanvasGroup` driven by `HudBanner`, no raycast; stretched over the frame and 1280 px below it, since the canvas matches 720 wide) dims the run and the HUD under the banner (the user's call, 2026-11-12). It comes in over 0.2 s and is gone by the end of the item's hold (its last 0.3 s), before the item flies down under it. A phoenix banner has none |
| `HudShowcase` | The top star's showcase (the user's call, 2026-11-12, from a reference video's "GEAR MAXED" screen, then made calmer: "không cần giống ref"): `FxKind.Banner` `EvolveMax` for `RunManager.Showcase`'s item. The run stands still under it (`RunManager.StandsStill`, `Time.timeScale` 0), so it runs on screen time (DOTween `SetUpdate(true)`), one sequence like `TalentReveal`'s. `Showcase` is `HudCanvas`'s last child (over the whole HUD), `Root` off at rest: `Dim` (full screen, 0.96: the project blends in linear space, so a lighter dim lets the run show through brightly; a raycast target, so no click gets past it), `Stage` (720 x 1280 on the frame's top), `Blink` (full-screen, warm). Laid out down the screen: title at y 250, the item at 470, stars 630, name 700, tags 758, the power card at 905. The beats (timings are fields in the Inspector): **1** the dim comes in over 0.15 s with the one screen flash, soft (`_openBlink` 0.3, out in 0.3 s), the item (`Icon`, 230-px box at (360, 470): `ItemFlight.Showcase*` must match; its top star's own picture, `IconCatalog.Item`) bursts in from 0 with an overshoot and a turn, on gold rays (`banner_rays_gold`, 600) over faint purple ones (`banner_rays_purple`, 680, alpha 0.3) turning the other way, a breathing glow (`glow_torch`), a shock ring (`ring_glow`, alpha 0.6) and 12 sparks (`twinkle`) flying out; **2** the title (`HudMessages` banner title for `EvolveMax`, gold gradient) comes down from x2.6 (`_slamSfx` boom); **3** the stars (`Grade_Star`) pop in one by one (`_starSfx` place), the top one slams from x2.4 (`_lastStarSfx` merge); the item's own name (`ItemDef.Name`) rises in and its tag pills pop (palette colours, text dark or light by `MimicPalette.DarkTextAbove`, in the plain `AfacadFlux-ExtraBold SDF` like the info card's: the `_OutlineDark` one's navy outline swallowed the dark text on a light pill); **4** the power card (620 x 196: its top evolution's name, 30 auto-sized, and line, 22, wrapping, auto-sized down to 17) rises with a shade, a lock and the locked header "5-STAR POWER" (both headers are `ribbon_gold`, 320 x 72 at y 90 over the card's top edge, pixels-per-unit multiplier 0.95 so the ends scale with the height; their text is boxed on the plate, 256 x 39 at y +7.5, not on the whole rect: the ribbon's lower part is its baked shadow, and text centred on the rect spilled out under the plate); it sits locked `_lockedHold` 0.3 s, then breaks open: the lock flies off, the shade goes, the card alone flashes (`_cardFlashPeak` 0.7), "NEW POWER!" pops, a gold ring (`BadgeRing`) swells out of the lock's badge and 8 sparks fly out of it (`_unlockSfx` evolve); **5** it stays `_readHold` 1.2 s for the card to be read, then closes itself (no TAP TO CONTINUE, the user's call, 2026-11-12). Nothing shakes or wobbles in it, and the screen flashes only once (the user's calls, 2026-11-12). No tap skips or closes it (the user's call, 2026-11-12: it always plays to the end). Closing calls `MimicGameManager.CloseShowcase`: the picture goes (the item flies down from there now) and the rest fades out over `_fadeOut` 0.25 s, taking no touch. Closed under it (the run left from the pause), it goes at once (`Tick`). |
| `HudNewItem` | A chapter's gift's introduction, once per item (`BannerKind.NewItem` for `RunManager.Showcase`'s item; the user's calls, 2026-11-19 from a reference video's "New Gear!" screen, and 2026-11-20: played on `HudShowcase` it looked like the top star's; [sim.md](sim.md) "A chapter's gift"). `NewItem` is `HudCanvas`'s child right after `Showcase`, `Root` off at rest; the run stands still under it and it runs on screen time, as the showcase. A calm introduction in a cool teal, not a burst: no rays, no flash, no ring, no sparks, no stars. Laid out down the screen: the title (`HudMessages` banner title, "NEW ITEM!", white to cyan) at y 215, the item at 470 (`Icon`, the 230-px box `ItemFlight.Showcase*` flies from), name 640, tags 692, the panel (660 x 380, teal frame) at 920. The beats (fields in the Inspector): **1** the dim (dark teal, 0.95) and two soft cyan glows (`glow_torch`, 760 and 360) swell in (`_openSfx` reward_appear), the big one breathes; the item rises 80 px from x0.5, then floats up and down 8 px; **2** the title pops up from x0.6; **3** the name rises, the tag pills pop; **4** the panel rises (`_panelSfx` card_revealed): on its left the item's shape, wide side up as `ItemArt` draws it, on belly cells (`cell_plank`) with one cell all round, the cells popping in one by one and the item (`ItemArt` from `UiArt`: block and picture) dropping onto them (`_placeSfx` place); a booster's ring of cells is lit (`_cellLit`: the cells it gives its buff to); on its right `ItemDef.Desc` (24) and its numbers now as icon chips (the info card's icons: damage, or heal / shield, or armor, or coins a wave, then the cooldown; this run's talents count, no neighbours yet); under them its top evolution, locked: the strip "UNLOCKS AT 5 STARS", its picture on a slate badge with a small lock (the top star's own picture, `topIcon`), the evolution's name (gold, 26) and line (22). An item with no top evolution shows no evolution row. **5** it stays `_readHold` 2.5 s, then closes itself as the showcase does (`MimicGameManager.CloseShowcase`: the picture flies down into its place, the rest fades over `_fadeOut` 0.25 s). No tap skips it. |
| `HudCoinFly` | `FxKind.Sold`: the shelf's leftovers sold at the FIGHT press ([belly-and-input.md](belly-and-input.md) "Sold at FIGHT"; the user's call, 2026-11-04); and `FxKind.Paid`: a belly Resource item's coins after a wave, from its cell point turned into the screen by `HudView` through `MimicGameManager.BellyFrame` ([sim.md](sim.md) "Resource items", 2026-11-19). The sales of one frame fly as a lot (`Tick`, after the router): from where each item lay, 1 coin per `_valuePerCoin` 4 of its coins (at most `_coinsPerItem` 3) pops out (`_popTime` 0.2 s, items `_itemStagger` 0.07 s apart), waits `_holdTime` 0.15 s, then flies on a bowed curve (`_bow` 90 px, every other coin the other way) into the top bar's `Coin` (`_flyTime` 0.55 s, ease in, to `_endScale` 1.1, the 40-px coin landing at the top bar's 44-px `Coin`); as an item's last coin lands the icon punches and `sfx_ui_collect_coin` plays (`_landSfx`, at most every 0.05 s; `sfx_heal` until 2026-11-13). Meanwhile "+N" for the lot (`Gain`: coin icon + `GainText`, gold `AfacadFlux-ExtraBold SDF_OutlineDark` 44) pops at (360, 280) over the shelf, rises 50 px and fades over 1.2 s. The top bar counts the coins in as they land: `HudTopBar.Tick` shows `Earned.Coins` less `HudCoinFly.Flying`. `CoinFly` is the `Frame`'s last child (the coins over the top bar) with 30 authored coins (`Coin0..29`, off at rest; with none free a coin is just counted in); back to the menu, `Stop` drops what still flies |
| `HudSpeech` | `FxKind.Speech`, hidden under a banner or the showcase. The pack's `BubbleFrame_01` at 2/3 (2026-11-04, the user's call: the tail hung inside the bubble, anchored 55 px under the top of a 92-px bubble): `Bubble` (`_Bg`, sliced ppu x1.5, 64 tall, its bottom-centre at (200, 512) over the mouth, width = text + `_padding`) with `BgShadow` along its bottom, `Tail` (`_ArrowBg`) anchored on the bottom edge 5.5 px down, so it covers the border and its tip reaches the jaw, and `TailShadow` over it; nothing in it takes a touch |
| hurt flash | `RunManager.HurtFlash` |
| `BlockTouches` | `HudCanvas`'s child between `Frame` and `Showcase`, off at rest. It is an invisible full-canvas raycast target that `HudView` turns on from an evolution's banner event (star 4 or the top star) until its item lands, so no click reaches the run meanwhile; under the showcase its `Dim` takes the clicks ([belly-and-input.md](belly-and-input.md), "Evolutions": No click meanwhile) |

Every word is in `HudMessages.asset` (toast templates with `{item} {enemy} {chapter} {n} {text}`, the
Mimic's lines, banner titles, labels). Labels are rewritten only when their value changes.
