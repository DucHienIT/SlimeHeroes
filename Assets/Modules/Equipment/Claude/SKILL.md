---
name: equipment-integration
description: Integrate, configure or debug the Imba Equipment module (Assets/Modules/Equipment) — hero equipment screen with bag, 6 slots, merge 3→1 and coin upgrades, imported from ButtonClash as a .unitypackage. Use when importing/wiring the equipment package, hooking it to this project's heroes/coins/save, placing the equipment UI, remapping its sprites/fonts to this project's art, adding items, or when the equipment UI shows missing sprites, pink materials, NullReferenceException in EquipmentService, or empty lists.
---

# Equipment module integration

The module is self-contained: `Assets/Modules/Equipment` (asmdefs `Imba.Equipment`, `Imba.Equipment.UI`, `Imba.Equipment.Editor`).
It must never reference game code. All game-specific behaviour goes through interfaces implemented in a **bridge class inside the game's own folders**.

## Folder map

| Path | Content |
|---|---|
| `Runtime/EquipmentService.cs` | All state + rules: bag, equip/unequip, merge, upgrade, stats, save. Singleton `EquipmentService.Instance`. |
| `Runtime/IEquipmentProviders.cs` | `IEquipmentHeroProvider`, `ICurrencyProvider`, `IEquipmentIconProvider`, `IEquipmentHeroPreview`, `IEquipmentStorage` |
| `Runtime/EquipmentBootstrap.cs` | Drop-in initializer (heroes in inspector, coins in PlayerPrefs) for projects without their own systems |
| `Runtime/Configs/` | ScriptableObject types. `EquipmentDatabase` is the single entry point |
| `Configs/EquipmentDatabase.asset` | Links items, rank-up rules, upgrade costs, rarity colors, icon DB, starter items, save keys, bonus texts |
| `Configs/*.csv` | Source spreadsheets of the configs (reference only, no importer) |
| `UI/` | `EquipmentUI`, `MergeUI`, `InfoItemEquipmentPopup`, `MergeCompletePopup`, `ItemEquipmentUI`, `BonusItemListUI`… + `EquipmentUIEvents` |
| `Prefabs/EquipmentScreen.prefab` | **Use this one**: Equipment + Merge + Info popup, already wired together |
| `Art/Icons/NN.png` | Item icons, keyed by the last 2 digits of the item id |
| `Editor/` | Menu `Tools/Imba Equipment/…` (icon DB, export, remap, install skill) |
| `ExternalDependencies.json` | Written at export: assets that were NOT shipped (Layer Lab GUI pack, TMP, ParticleEffectForUGUI) |

## Integration steps (do them in order, check the console after each)

### 1. Prerequisites
Read `Packages/manifest.json`. Required: `com.unity.textmeshpro` (+ TMP Essential Resources imported), `com.unity.ugui`, `com.unity.nuget.newtonsoft-json`. Add what is missing with `manage_packages`, then `refresh_unity` and `read_console`.
The module asmdefs reference `Unity.TextMeshPro` and `UnityEngine.UI`; no DOTween/Addressables needed.

### 2. Fix art references
Some sprites come from the **Layer Lab "GUI Pro-SuperCasual"** pack and were not exported. If this project has that pack, GUIDs match and nothing is needed.
Otherwise, and also to make the module reuse this project's own sprites/fonts that have the same names as the shipped copies, run via `execute_code`:
```csharp
return Imba.Equipment.Editor.EquipmentReferenceRemapper.AutoRemap(preferProjectAssets: true);
```
Report the MISSING lines without candidate to the user — they need a manual sprite choice (window: `Tools/Imba Equipment/Remap Sprites & Fonts...`, the user picks per row).
`CornerDeco` images use `UI_addtive.mat` whose shader comes from ParticleEffectForUGUI; if it renders pink, set those Images' material to None.

### 3. Initialize the service (before any equipment UI is enabled)
Pick ONE:
- **Project already has heroes/currency/save** → write a bridge in the game's scripts folder (NOT in Modules/Equipment):
  ```csharp
  public class GameEquipmentBridge : IEquipmentHeroProvider, ICurrencyProvider /*, IEquipmentHeroPreview, IEquipmentIconProvider */
  {
      public static void Initialize(EquipmentDatabase db)
      {
          var b = new GameEquipmentBridge();
          var s = EquipmentService.Initialize(db, b, b);   // icons default to db.icons
          // s.HeroPreview = b;                              // optional 3D hero preview
          // s.Changed += () => /* update menu red dot: s.CanMergeAny() */;
          // EquipmentUIEvents.ButtonClicked += () => /* click sound */;
      }
      // IEquipmentHeroProvider: HeroIds, GetHeroName, GetBaseHP/GetBaseDamage (stats BEFORE equipment, incl. other bonuses), IsHeroUnlocked
      // ICurrencyProvider: Coins, TrySpend(amount) → false when not enough, must also refresh the game's coin UI
  }
  ```
  Call `GameEquipmentBridge.Initialize(database)` from the game's existing bootstrap/data manager `Awake`, after the game's own data is loaded.
  A full real example is ButtonClash's `ButtonClashEquipmentBridge` (heroes from config + talents, coins, Addressables icons, Hero3dUI preview, tutorial hooks).
- **No such systems** → add `EquipmentBootstrap` to a GameObject in the first scene, assign `Configs/EquipmentDatabase.asset`, list heroes (one entry is fine for a single-character game).

### 4. Place the UI
Instantiate `Prefabs/EquipmentScreen.prefab` under the menu Canvas (designed for Screen Space Overlay, CanvasScaler Scale With Screen Size 1080×1920, match = 1 (height)).
Open it with `SetActive(true)` on the `Equipment` child (or the root); Merge/Info popups are opened by the screen itself.
Hero preview: the `RawImage` uses `Art/EquipmentHeroPreview.renderTexture`. Without an `IEquipmentHeroPreview`, the RawImage hides itself.
A single hero automatically hides the prev/next buttons.

### 5. Use equipment in gameplay
- Stats: `EquipmentService.Instance.GetHeroHP(heroId)`, `GetHeroDamage(heroId)` (base + flat + Max HP% / Damage%),
  other bonuses: `GetTotalBonusPercent(heroId, TypeBonus.BonusAtkRate)` etc.
- Rewards: `EquipmentService.Instance.AddToBag(listOfEquipmentInfData)`; random pick from `EquipmentService.Instance.AllItems`.
- Events: `Changed`, `ItemEquipped`, `ItemUnequipped`, `ItemMerged`, `ItemUpgraded`; UI hooks in `EquipmentUIEvents` (`ButtonClicked`, `ItemInfoOpened`, `EquipPressed`, `ScreenShown`).

### 6. Verify (play mode, via `execute_code`)
```csharp
var s = Imba.Equipment.EquipmentService.Instance; if (s == null) return "NOT INITIALIZED";
var hero = s.Heroes.HeroIds[0]; var info = s.GetInfo("100002");
s.AddToBag(new System.Collections.Generic.List<Imba.Equipment.EquipmentInfData>{info,info,info});
var three = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Take(System.Linq.Enumerable.Where(s.Bag, i => i.Id == "100002"), 3));
var merged = s.Merge(three);                       // expect 100102 Rare
var up = s.TryUpgrade(merged);                     // Success or NotEnoughCoins
int before = s.GetHeroDamage(hero); s.Equip(hero, merged);
return $"merged={merged?.Id} {merged?.Rarity} upgrade={up} dmg {before}->{s.GetHeroDamage(hero)}";
```
Then enable the screen and check `read_console` for errors. Back up / restore PlayerPrefs keys `BagEquipment`, `HeroEquipment` if the test must not leave items.

## Data rules (do not break)
- Item id `TTRRNN`: TT = slot type (10 SubWeapon, 11 Ring, 12 Necklace, 13 Shirt, 14 Hat, 15 Gloves), RR = rarity index, NN = item number (icon `Art/Icons/NN.png`).
  `EquipmentInfData.Type` must match TT. Merge result = same TT/NN with RR+1 (fallback: same `Name`, next rarity).
- Rows with the same `Name` are one item's rarity chain; their `Bonus*` values unlock as the item ranks up.
- `TypeRarity` / `TypeEquipment` are serialized as int — only append new values at the end.
- Item stats = `EquipmentService.ApplyStats` (Mimic Gobble, 2026-12-04): the rarity's row + the `DamageRankUp`/`HPRankUp`
  of every rarity up to the item's + `Level` x its rarity's `DamageLevelUp`/`HPLevelUp`. Slots in
  `EquipmentDatabase.damageSlots` gain the Damage columns only, the other slots the HP columns only.
- Upgrade: price = `UpgradeCostInfoConfig` row with `Level == item.Level + 2`: its `Coin` (the host's `ICurrencyProvider`)
  and its `Blueprint` count of the item's slot type (Mimic Gobble, 2026-12-04); then `Level + 1` and `ApplyStats`;
  max = `UpgradeLvMax`. Short of either, nothing is spent (`UpgradeResult.NotEnoughCoins` / `NotEnoughBlueprints`; the
  popup raises `EquipmentUIEvents.UpgradeFailed` for the host to tell the player).
- Blueprints: one type per `TypeEquipment` (`BlueprintInfoConfig` on `EquipmentDatabase.blueprints`: name, icon, and a
  `Generic` icon). Owned counts live in the service (`GetBlueprints`, `AddBlueprints`), saved under
  `blueprintSaveKey`; the host gives them (rewards). With `Blueprint` 0 in the cost rows, upgrades cost coins only.
- Merge: 3 identical items (same id). The result is the next rarity at the kept (highest) item's level, through
  `ApplyStats`, so a merged item equals a dropped one of that rarity and level.
- Hero stats on the screen show the gear's share (`GetHeroHP/GetHeroDamage` minus the provider's base), not totals
  (Mimic Gobble, 2026-11-06).
- Save: JSON in PlayerPrefs keys from `EquipmentDatabase` (`bagSaveKey`, `heroSaveKey`); swap with a custom `IEquipmentStorage` for cloud saves.
- New icons: drop `NN.png` (Sprite) into `Art/Icons`, run `Tools/Imba Equipment/Build Icon Database From Art/Icons`.

## Troubleshooting
| Symptom | Cause / fix |
|---|---|
| `EquipmentService.Initialize must be called…` | UI enabled before init → initialize earlier (bootstrap `Awake`, execution order) |
| Empty icons | `EquipmentDatabase.icons` not set or keys don't match NN → rebuild icon DB, or pass an `IEquipmentIconProvider` |
| Pink corner decorations | `UI_addtive.mat` shader missing → material None or install ParticleEffectForUGUI |
| Missing sprites (white boxes) | Layer Lab pack absent → run `AutoRemap` / the remap window, pick project sprites |
| Merge button never shows | Items must be the same id and not max rarity (`Immortal2`) |
