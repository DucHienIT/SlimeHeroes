# Mimic Gobble → Unity: port plan

Shared contract for the two Claude Code sessions doing the port (**lion-3e** = lead, **lion-90** =
art/audio/UI). Read this file, then [docs/CODE_RULES.md](../CODE_RULES.md). `CLAUDE.md` still
describes Route Raid until Phase 3 rewrites it; its *Conventions* section still applies.

Source of truth for gameplay: `mimic-gobble-fpv/` at the repo root (HTML5 demo, untracked).
`README.md` + `SPEC.md` there are the design spec; `js/config.js` holds every number.

## Status

| Phase | State |
|---|---|
| 0 | Done 2026-10-29: plan, `_TDColor` deleted, skeleton, config export, API |
| 1 sim | Done: full port, parity with the demo on every SPEC row ([sim.md](sim.md)); data assets imported; `MimicGame` live |
| 1 assets | Done (lion-90): 920 sprites, 24 SFX, 3 TMP fonts, AudioManager clips ([art-and-audio.md](art-and-audio.md)) |
| 2 | Done: field view (lion-7d), belly + input (lion-3c), menu + overlays (lion-90), HUD + scene + integration (lion-3e). First Play-mode run 2026-10-29: full loop works, all 4 themes verified |
| — | 2026-10-29: the user ended delegation; lion-3e carries on alone. The ownership table below is history |
| 3 | Done: analytics, keyboard shortcuts, cheats, hot-path allocations at 0 B/step (EditMode suite 42/42), tall-screen layout, docs, CLAUDE.md |

---

## Phase 2 split (four sessions, 2026-10-29)

| Session | Owns | Delivers |
|---|---|---|
| lion-3e (lead) | `Scripts/View/Common`, `Scripts/View/Hud`, `Scripts/Core`, `Scenes/`, `Prefabs/View/Hud` | HUD (HP/shield, wave, boss bar, mutations, pause/speed, GO), toasts / banner / speech, `Mimic.unity`, camera fit, screen shake, wiring, Build Settings, review |
| lion-7d | `Scripts/View/Field`, `Prefabs/View/Field`, `Scripts/Editor/Field`, `docs/Mimic/field-view.md` | `FieldView.prefab`: everything above the jaws (demo render.js draw(): corridor, foes, shots, field fx, floor loot + tongue, jaws, floating texts) |
| lion-3c | `Scripts/View/Belly`, `Scripts/Input`, `Prefabs/View/Belly`, `Scripts/Editor/Belly`, `docs/Mimic/belly-and-input.md`, `Tests/EditMode` | `BellyView.prefab`: chest, belly grid, items, hexes on the belly, tray, drag / tap / hold / merge / spit aim, item info card. EditMode tests on the real assets (`Tests/EditMode/Editor/`, no asmdef, so they compile into Assembly-CSharp-Editor and `compile_check.py` covers them): data integrity, a greedy-bot run per chapter, save/resume round trip, SPEC 0b economy, belly gestures |
| lion-90 | `Scripts/UI`, `Prefabs/UI`, `Scripts/Editor/UI` | `MimicUIRoot.prefab`: menu, reward / pause / game-over / how-to / settings overlays |

**Shared contracts** (lead-owned, ask before changing): `View/Common/LogicalFrame` (720x1280 frame, 1 px =
0.01 unit, y up in world), `SortingBand` (one band per layer, never cross), `FeedbackRouter` (the only
reader of `Run.Feedback`; subscribe per `FxKind` in OnEnable, copy `Feedback.Cells` inside the handler),
`Data/MimicPalette` (`Resolve(e, tele)` for any FxEvent colour), `Data/IconCatalog` (`Get(kind, id)`),
`Sim/Util/FpvProjection`. Views get `MimicGame` / `FeedbackRouter` / `FieldView` through serialized
fields that the lead wires on the scene instances (a prefab cannot hold a scene reference).

**Unity editor rules** (the user's editor is open, one MCP hub, four sessions): `set_active_instance
Lion@523d3faecabd8c2d` first. `python tools/mimic/compile_check.py` must be clean BEFORE any refresh,
because a compile error blocks every session. Allowed: refresh, read_console, your own builders' menu items,
execute_code that reads, or writes only your own assets. Not allowed: Play mode, opening / saving / changing
scenes (the lead alone builds `Mimic.unity`), touching another session's files, git writes.

---

## Decisions (user, 2026-10-29)

| | |
|---|---|
| Scope | Full port: FPV battle, belly grid, tray, merge/evolve, spit, 4 chapters × 10 waves, Nightmare, mutations, talents, chapter chests, quests, bestiary, collection, save/resume |
| Replaces | Route Raid entirely. Delete: Route Raid (Siege*), ColorTD gameplay + CPI, ColorTD shell/meta UI |
| Keep | SDKs (LionStudios, MaxSdk, Adjust, FacebookSDK, PlayServicesResolver), `Plugins/` (DOTween), TMP, URP assets, WebGLTemplates, `Resources/` IAP json, **all third-party packs** (Layer Lab, JMO, MyAssets, …) — the user did not pick them for deletion |
| UI | Built new, following the demo (dark dungeon + gold, 5 tabs). Not the ColorTD paper shell |
| Language | **English**. Every string from the demo is translated; UI text stays ASCII (no emoji in TMP text — icons are Images) |
| Look | **2D, faithful to the demo**: same projection math, same layout, art **baked from the demo's own canvas code** |

---

## Architecture

### Folders

```
Assets/_Mimic/
  Scripts/
    Sim/      asmdef Mimic.Sim (noEngineReferences) — pure C#: data model + bag/combat/run/meta/save
    Core/     MimicGame (the one MonoBehaviour entry point, state machine), GameSettings (moved, GUID kept)
    Data/     ScriptableObject wrappers around Sim data, ArtCatalog, palette
    View/     FPV projection, corridor, enemy/projectile/fx views + pools, jaws/tongue, belly, tray, HUD
    Input/    tap / hold / drag → Run API
    UI/       menu (top bar, 5 tabs, pages), overlays (reward, pause, game over, info, dialogs, toast)
    Audio/    sfx glue (AudioManager.Play)
    Editor/   config importer, prefab/scene builders, balance-sim runner, art import postprocessor
  Data/       .asset (rules, items, enemies, chapters, mutations, talents, quests, art catalog)
  Art/        Corridor/ Enemies/ Items/ Icons/ Mimic/ Fx/ Ui/ Menu/   (baked PNGs)
  Audio/      sfx_*.wav
  Fonts/
  Prefabs/    View/  UI/
  Scenes/     Mimic.unity     (Build Settings: Lion logo scene, then this)
tools/mimic/  (repo root, not in Assets)
  export_config.js   CFG → JSON (functions flattened to params) + English strings applied
  strings_en.json    id → English name / desc / intro / msg
  bake/              headless-Chromium harness over the demo's render code → PNGs
  synth_sfx.py       audio.js recipes → WAV
  SimParity/         dotnet console: compiles Scripts/Sim + a port of tools/sim.js
```

### Layers

1. **Sim (pure C#, no UnityEngine).** Port of `config/util/bag/combat/game/meta.js`. Plain
   `[Serializable]` data classes with public fields (the one place public fields are allowed: they
   are DTOs that must serialize from a non-Unity assembly). Own seeded `Rng`. Logic never touches
   views: it pushes **feedback events** (struct `FxEvent`: kind, position, colour id, text id,
   item ref …) into a ring buffer the view drains each frame — the C# twin of the demo's
   `G.fx / G.texts / G.toasts / SFX.play / G.say / G.banner`.
2. **Data (ScriptableObjects).** Each SO holds the Sim data class. `Tools ▸ Mimic ▸ Import Config`
   builds/refreshes the assets from `tools/mimic/config.json`. After the first import the assets are
   the source of truth (designers tune in the Inspector).
3. **Core.** `MimicGame` owns `Run`, `MetaProgress`, the save, the fixed-step clock (1/60 s,
   ×1/×2 speed in fight, clamped like the demo's 0.05 s), and the phase machine
   `Menu → Prep → Fight → Reward → Over`. UI and views talk to it only.
4. **View.** Orthographic camera on the 720×1280 logical frame; **1 logical px = 0.01 unit**
   (sprites baked at 2× → PPU 200). `FpvProjection` is `R.proj / R.unproj` verbatim. Every
   repeated object (enemy, projectile, fx, floating text, loot) comes from a pool.
5. **UI.** uGUI + TMP, reference 720×1280, match width, safe area. One `MimicUIRoot.prefab` holds
   menu + HUD + overlays so its internal wiring serializes inside the prefab.

### Contracts between the two sessions

- **Art naming** (lion-90 produces, lead consumes through `ArtCatalog`):
  `Items/item_{id}_r{0..3}.png` (block, no icon), `Icons/{kind}_{id}.png`
  (`item_`, `enemy_`, `mut_`, `talent_`, `quest_`, `chapter_`, `tele_`, `ui_`),
  `Enemies/{type}/enemy_{type}[_{state}].png` (pivot at feet; one folder per type since 2026-12-08), `Corridor/corridor_{theme}.png`,
  `Menu/menu_{chapter}.png`, `Mimic/*.png`, `Fx/*.png`, `Ui/*.png`. Exact list in
  `tools/mimic/bake/MANIFEST.md` (lion-90 writes it, lead reviews).
- **Emoji**: the demo draws system emoji (Segoe UI Emoji on Windows — not licensed for redistribution
  in a shipped game). Bake every emoji with **Noto Color Emoji** (OFL 1.1) loaded via `@font-face`.
- **Import settings**: an `AssetPostprocessor` for `_Mimic/Art/**` (Sprite, single, PPU 200, no
  mips, bilinear, alpha is transparency). No hand-written `.meta`.
- **UI ↔ game API**: lead publishes `MimicGame`'s public surface (methods + events + read-only
  views of Run/Meta) as a stub at the end of Phase 0. UI codes against that and nothing else.
- **Audio**: `AudioManager.Play(name)` from `MyAssets` stays the sound API; its clip array on
  `Prefabs/Shared/AudioManager.prefab` is replaced by the Mimic SFX (names = demo SFX names:
  chomp, throw, hit, arrow, fire, zap, heal, shield, gulp, spit, boom, hurt, merge, place, bad,
  steal, hex, stone, kill, wave, win, lose, evolve, burp).

### Ownership (no file is edited by both sessions)

| lion-3e (lead) | lion-90 |
|---|---|
| `Scripts/Sim`, `Core`, `Data`, `View`, `Input`, `Scripts/Editor` (importer, view/scene builders, sim runner) | `tools/mimic/bake`, `synth_sfx.py`, `Art/`, `Audio/`, `Fonts/` |
| `Data/*.asset`, `Prefabs/View`, `Scenes/` | `Scripts/UI`, `Scripts/Audio`, `Prefabs/UI`, `Scripts/Editor/UI` (UI builders, art postprocessor) |
| `tools/mimic/export_config.js`, `strings_en.json`, `SimParity/` | `AudioManager.prefab` clip list |
| Deletions, Build Settings, `CLAUDE.md`, `docs/Mimic/*` except the files below | `docs/Mimic/art-and-audio.md`, `docs/Mimic/ui.md` |

Need a change in the other side's files → `SendMessage` to its owner. **Only the lead runs Unity**
(batchmode or MCP): two Unity processes on one project lock each other. lion-90 asks the lead for an
import/compile run, or verifies offline (Roslyn compile-check, PIL contact sheets).

House rules for both: no git writes, no Play mode / editor screenshots without the user asking, no
colour in runtime code, DOTween with `SetLink`, no runtime bootstrap, no `GetComponent`/`Find`,
pools for anything spawned in a fight, English docs.

---

## Phases

### Phase 0: lead
- This plan; `_Mimic/` skeleton; `Mimic.Sim` asmdef.
- `export_config.js` + `strings_en.json` (English names for every item, evo, enemy, chapter, wave,
  mutation, talent, quest, tele).
- Delete the three groups (list below), move `GameSettings`, compile clean (Roslyn).
- Publish the `MimicGame` API stub → lion-90.

### Phase 1: in parallel
- **Lead: Sim port** (Bag, items/evo, enemies + generic flags/skills, hexes, projectiles, zones,
  loot/tongue/tray, spit, mutations, rewards, waves, meta economy, talents, chests, quests,
  bestiary/collection, save/resume). **Gate: parity.** `SimParity` reproduces `node tools/sim.js`
  for each chapter/mode/talent row of `SPEC.md` within the run-to-run noise (±15 pt at 40 runs).
- **lion-90: assets.** Bake harness + manifest, corridor ×4, menu scene ×4, enemies (all types and
  state variants), item blocks ×4 rotations, Mimic parts, belly/tray, fx, icons (Noto), fonts (OFL),
  SFX ×24. **Gate:** contact sheet PNG reviewed by the lead.

### Phase 2: in parallel
- **Lead: the battle.** Corridor + pan, enemies, projectiles, fx, jaws/chomp, tongue + floor loot,
  hex warnings on the belly, belly grid, item views (charge, stun, sick, star/evo frame), tray,
  input (drag / tap-rotate / hold-info / merge / spit aim), HUD, banner, speech bubble, the scene.
- **lion-90: the UI.** Menu (top bar: level/XP, coins, settings; tabs Play / Bestiary / Collection /
  Talents / Quests with lock levels and red dots; chapter carousel, Normal/Nightmare, wave track,
  chapter chests, PLAY/CONTINUE), overlays (reward cards + reroll, pause, game over, item info,
  how-to, settings, news popups, toast).

### Phase 3: lead
- Wire UI ↔ game in the scene, Build Settings, Lion analytics (mission start/complete/fail),
  TMP default font, `CLAUDE.md` rewritten for Mimic, feature docs under `docs/Mimic/`.
- Compile clean, batchmode smoke run (scripted run of a wave via `execute_code`), then hand the
  editor to the user for a playtest.

**Checkpoints for the user:** end of Phase 1 (parity numbers + contact sheet), end of Phase 2
(first playable run), end of Phase 3.

---

## Deletion list (Phase 0)

| Group | Paths |
|---|---|
| Route Raid | `_TDColor/Scripts/{Board,Routing,Input,Battle,Draft}`, Siege files in `Core/` `Data/` `UI/Hud`, `_TDColor/Data/Siege`, `Prefabs/Siege`, `Art/Siege`, `Editor/Siege*`, `Scene/SiegeDemo*.unity`, `docs/RouteRaid/`, `docs/SiegeSystem/` |
| ColorTD gameplay + CPI | root `Scripts/*.cs` (TD*, Turret*, Zombie*, Ammo*, …), `Skills/ FX/ Vfx/ AutoPlay/ Cpi/ Tutorial/`, `Enemies/`, `Resources/TDLevels`, `VFX/`, `Scene/CPI`, `Gameplay_AutoPlay.unity`, `Data/{Cpi,Skills,Turrets,Vfx,TDChapterLoop,TDSurvivorLevels}`, `Editor/{Cpi*,TD*}`, `docs/{CPI,SkillSystem,TutorialSystem,TowerSystem,UnitSystem,TalentSystem}` |
| ColorTD shell/meta | `Scripts/UI`, `Scripts/Meta`, `Scripts/Analytics`, `Prefabs/UI`, `Prefabs/UIRoot.prefab`, `Art/UI` and the rest of `Art/`, `Data/{Account,Rewards,Talents,Towers,Units}`, `Sound/`, `Font/` (Gaegu, replaced by the Mimic font), `Gameplay.unity`, `TDColorPalette` |

Net effect: `Assets/_TDColor/` goes away entirely except `GameSettings.cs` (moved to
`_Mimic/Scripts/Core`, `.meta` kept so `MyAssets/AudioManager` still compiles). Nothing under
`_TDColor` is local-only (checked: no untracked files), so all of it is recoverable from git.

---

## Open questions

- BGM: decided 2026-10-29: keep `MyAssets/Audio/BG_Loop20.wav` (AudioManager plays it on awake) for now.
- Bundle id: decided 2026-10-29: stays `co.imba.routeraid` for now.
- Verification: decided 2026-10-29: every session may render its own prefabs to PNG in an isolated
  preview scene; the lead runs the scripted Play-mode test on `Mimic.unity`.
- Ads: `AdsManager` stays in the scene; the demo has no ad placements. Candidates: rewarded reroll,
  rewarded revive, interstitial between runs. User decision, after the first playable run.
- Corridor pan (`camFollow`): v1 shifts the baked corridor by `camX·kx·s_ref`, overscanned so no
  edge shows. If the parallax looks flat, bake 2–3 depth layers.
