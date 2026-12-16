# CLAUDE.md — Mimic Gobble

## The game

**Mimic Gobble** is a portrait, one-finger Bag Fight + tower defence. Since 2026-12-15 the hero is a jelly **slime**
(the code still says Mimic) seen in **third person**: the top half of the screen is a corridor with the slime standing
at its near end; between waves the bottom half is its belly, a 6×4 Bag Fight grid on a jelly board, with the shelf of
loose items under it. Adventurers walk at it. At FIGHT the board goes and the items fly out to float behind the slime,
where they charge and fire; nothing is touched in a fight (no tray, no spit since 2026-12-15). What the dead drop waits
on the shelf for the wave's end; you drag it into the belly, rotate it, merge it up to ★5 (evolving at ★4/★5); what is
left on the shelf is sold at FIGHT. There are 9 chapters × 10 waves, Nightmare
mode, a mutation draft between waves, and a meta loop: level, coins, chapter chests, bestiary, collection, runes, skill tree.

It is a port of the HTML5 demo in `mimic-gobble-fpv/` (repo root). Its `README.md` + `SPEC.md` are the
design spec, and `js/config.js` holds every number. The port kept the demo's mechanics and its measured
balance (checked row by row against `node mimic-gobble-fpv/tools/sim.js` until the parity harness was
retired; see [sim.md](docs/Mimic/sim.md)). Route Raid and the whole ColorTD game (`Assets/_TDColor/`) were
deleted on 2026-10-29 when this port replaced them; the history of the port is in
[PORT_PLAN.md](docs/Mimic/PORT_PLAN.md).

**A traditional Unity game, on the old ColorTD structure** (the user's call, 2026-10-29, right after the port):
the old folder layout with no asmdef or namespace; meta as MonoBehaviour managers on the UI root; gameplay as
MonoBehaviour managers in the scene and entities as components on pooled prefabs; prefabs and the scene edited
by hand, no builders. The port's pure-C# sim and its demo-parity harness were given up for it.

## Where everything is

| | |
|---|---|
| Scene | `Assets/_Mimic/Scene/Gameplay.unity`, the only game scene (the only scene in Build Settings), edited by hand. `BotLab.unity` next to it is the balance bench, not in the build ([sim.md](docs/Mimic/sim.md) "Bot Lab") |
| Code | `Assets/_Mimic/Scripts/` (Assembly-CSharp, no namespace): `Core/` (MimicGameManager, Run, screen frame), `Battle/` (combat, foes, shots, field view), `Belly/` (bag, items, belly view), `Draft/` (reward cards, mutations), `Bot/` (GreedyBot, BotLab), `Meta/`, `Save/`, `Tutorial/`, `FX/` (feedback, shake), `Data/` (+ `Defs/`, `Rules/`), `UI/` (`MainMenu/`, `Popup/`, `HUD/`, `Common/`), `Input/`, `Utils/`, `Editor/` |
| Data | `Assets/_Mimic/Data/`: `MimicDatabase` + rules, items, enemies, hexes, mutations, chapters; `Runes`, `SkillTree`; `MimicPalette`, `IconCatalog` |
| Art / sound / fonts | `Assets/_Mimic/Art`, `Sound`. Art baked from the demo's own canvas code (`tools/mimic/bake/`), sound made with ElevenLabs (`tools/mimic/audio/`), emoji from Noto Color Emoji (OFL). UI chrome, most UI icons and every font: the Layer Lab GUI Pro-FantasyHero pack ([ui.md](docs/Mimic/ui.md), "Look") |
| Branding | `Assets/_Mimic/Branding/`: app icon and the Imba splash logo (ProjectSettings and LionSplash point at them by GUID) |
| Tests | `Assets/_Mimic/Tests/EditMode/Editor/`: EditMode suite on the real assets (data, bot runs, save/resume, economy, gestures, allocations) |
| Tools | `tools/mimic/`: `export_config.js`, `strings_en.json`, `compile_check.py`, `bake/`, `audio/` (ElevenLabs SFX + music), `intro/` (frames and lays out the intro comic) |

Kept on purpose: `Plugins/` (DOTween), TMP, URP, and every third-party pack. `MyAssets/Scripts/AudioManager` is
still the sound entry point. **No ads, analytics or publisher SDK** (Lion, MAX, Adjust, Facebook, Firebase, Unity
Ads, IAP and LionKit were removed on 2026-12-15; [hud-and-scene.md](docs/Mimic/hud-and-scene.md) "No ads, no
analytics"). The Android build menu is **Tools ▸ Mimic ▸ Build** (`Editor/MimicBuild.cs`).

## Feature docs — read the one your work is in

| Feature | Doc |
|---|---|
| The sim: what went where from the demo, the update order, parity | [sim.md](docs/Mimic/sim.md) |
| Scene, coordinates, feedback router, HUD, keys, cheats | [hud-and-scene.md](docs/Mimic/hud-and-scene.md) |
| The field: the corridor, foes, shots, the slime (third person) | [field-view.md](docs/Mimic/field-view.md) |
| Belly, items, shelf, the fight behind the slime, every touch | [belly-and-input.md](docs/Mimic/belly-and-input.md) |
| Menu, popups, reward / pause / game-over overlays | [ui.md](docs/Mimic/ui.md) |
| Runes: the Rune tab (buy, fuse, slots) and what they give a run | [runes.md](docs/Mimic/runes.md) |
| Skill Tree: the one-line tree of the old talents, bought for coins, and what it gives a run | [skill-tree.md](docs/Mimic/skill-tree.md) |
| First-run tutorial (dim + hand + caption, steps, hold) | [tutorial.md](docs/Mimic/tutorial.md) |
| Bake pipeline, sprites, pivots, SFX, fonts | [art-and-audio.md](docs/Mimic/art-and-audio.md) |
| Designer window (Tools ▸ Mimic ▸ Designer): items, roguelike layer (mutations, rewards, loot, start kit) | [designer.md](docs/Mimic/designer.md) |

⚠️ **A feature doc changes in the same change as the feature.** Feature detail goes there, not here. This
file only carries what bites you whatever you work on.

## The architecture in five lines

1. **Game logic**: `RunManager` (game.js, on the Game object) + `BattleManager` with six systems (combat.js, on
   its Battle child) + `Bag` (bag.js, on its Belly child) are MonoBehaviours ticked by `MimicGameManager` on a
   fixed clock (no per-object Update). Foes, shots, fire pools and floor loot are components on prefabs
   (`Enemy` + `FoeView`, ...), pooled. Items and hexes stay plain data (shelf, rewards, save).
   **Meta** (meta.js) is MonoBehaviour managers on the UI root (`SaveManager`, `WalletManager`,
   `ChestManager`, ...; see [ui.md](docs/Mimic/ui.md)). Data classes are `[Serializable]` DTOs.
2. **Data**: ScriptableObjects wrap the sim's data classes. The assets are the source of truth (the Import Config
   menu that first filled them from the demo's `config.json` was removed on 2026-12-08).
3. **Core**: `MimicGameManager` is the one entry point. It steps the sim on a fixed 1/60 s clock (×2 only in a
   fight) and runs the phase machine Menu → Prep → Fight → Reward → … → Over. UI and views talk to it alone.
4. **Feedback**: the sim never touches a view. It pushes `FxEvent`s; `FeedbackRouter` is their only reader.
5. **Views** read sim state each LateUpdate and own every string, colour and sprite.

## Traps — each of these cost time

- ⚠️ **JS `Math.round` ≠ C# `Math.Round`** (halves). Use `JsMath.Round` wherever the demo rounds, or the
  economy drifts away from the demo's balance.
- ⚠️ **`foreach` over an `IReadOnlyList`/`IReadOnlyDictionary` allocates** (boxed enumerator). The sim's own
  loops use `Bag.ItemList` / `BattleManager.EnemyList`; views use index loops. `FightAllocationTests` asserts 0 B
  per clean fight step.
- ⚠️ **A dead foe goes back to the pool only when the field is cleared.** Foes, shots, fire pools and floor loot
  are prefabs pooled by their manager. Shots and hexes keep references to foes (`Target`, `Caster`), so
  `EnemyManager.Bury` only hides a dead foe; `Recycle` (a wave or a run starting) returns them. Never hand a
  dead foe back sooner, or it comes back as a live foe under an old reference.
- ⚠️ **Nothing but `FeedbackRouter` may `Clear()` `RunManager.Feedback`.** Subscribe per `FxKind` in OnEnable, run
  your LateUpdate at `[DefaultExecutionOrder(100)]`, and copy `Feedback.Cells` inside the handler.
- ⚠️ **Prefabs and `Gameplay.unity` are the source of truth, edited by hand** (the builders were retired on
  2026-10-29, as the old game's were). Edit a prefab in prefab mode, never as overrides on its scene
  instance (CODE_RULES §4). A script change that adds a serialized field means wiring it on the prefab, and
  for a scene reference, on the scene object; nothing does it for you any more.
- ⚠️ **Scene references are the only wiring in the scene**: `UIManager._game` / `MimicGameManager._ui` and
  `_run`, the views' `_game`, `_router`, `_eye`, `_camera`, `_audio`, `TutorialManager._belly` / `_hud`, and the pool parents of
  EnemyManager / BattleManager / LootManager (the FieldView's Foes, Shots, Zones, Loot layers). A prefab can
  not hold them; everything else lives in the prefabs.
- ⚠️ **Screens taller than 9:16** show spare height below the 1280 frame (`FrameCamera`, `FrameRect`).
  Anything that belongs on the screen bottom (the menu tab bar) must not live in the frame, and every
  background must cover below it (`StageBelow`). The menu's frame is the exception: it is stretched
  down to the tab bar (`FrameRect._stretched`).
- ⚠️ **The field clips in its shader (`_FieldClip`), not with a SpriteMask.** A SpriteMask plus SortingGroups
  hid every other foe.
- ⚠️ **Pausing sets `Time.timeScale = 0`.** Anything that animates while paused needs `SetUpdate(true)`.
- ⚠️ **Edit mode runs no Awake.** Preview harnesses fill fields by reflection. Call
  `SortingGroup.UpdateAllSortingGroups()` before a manual `Camera.Render`.
- ⚠️ **`isCompiling` stays true while the Unity window is unfocused.** Click into Unity to let it finish.
  Scripts also never compile during Play mode.
- ⚠️ **The Editor is driven by the `unity` CLI (package `com.unity.pipeline`), not Unity MCP** (removed
  2026-12-16). Pass `--project-path` to this checkout on every call: another Lion checkout may be open
  and answers the same commands. Anything longer than a line of C# goes in a file **outside `Assets/`**
  (`unity command script eval --file` or `script run --file ... --entry Class.Method`); under `Assets/` it
  would be compiled into the game.

## Conventions

- **No colour is written in code** ([docs/CODE_RULES.md](docs/CODE_RULES.md) §4). Every `Color` field is a
  bare `[SerializeField] Color` with no initializer; the sim asks for a `Tint` role and `MimicPalette` maps it.
- `Assets/csc.rsp` carries `-nowarn:0649`: Unity warns CS0649 even on `[SerializeField] private` fields, and
  the colour rule forbids initializers.
- **No runtime bootstrap.** Nothing is created at runtime that could be authored. Anything spawned in a
  fight comes from a pool that is filled up front.
- **Data is a ScriptableObject.** A designer retunes an item, a foe or a chapter in the Inspector and no
  scene goes dirty for it.
- **Animation is DOTween**, always with `SetLink(gameObject)`.
- **Sound is `AudioManager.Play(name)`**. The sim emits `Sfx`, and the router plays `sfx_<name>` (throttled).
- **Text is English and ASCII.** Emoji are never in TMP text; icons are Images (`IconCatalog`).
- **Verify offline before touching Unity:** `python tools/mimic/compile_check.py` (Unity's own Roslyn and
  response files). A compile error blocks every Unity refresh.
- After changing game logic: the EditMode suite.
