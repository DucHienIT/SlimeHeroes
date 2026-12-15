# Equipment reward sources (reference from ButtonClash)

The module itself only **stores** items. It does not decide when or what a player earns.
The game (bridge or gameplay code) grants items through:

```csharp
EquipmentService.Instance.AddToBag(IEnumerable<EquipmentInfData> items);  // from config rows
EquipmentService.Instance.AllItems   // IReadOnlyList<EquipmentInfData>, all config rows
EquipmentService.Instance.GetInfo(id)
```

The only source built into the module is the **starter items**: `EquipmentDatabase.starterItemIds`, given once
(flag key `starterGivenKey`). Shipped values: `100002`, `130010` (both Common).

Everything below lived in ButtonClash **game code** and was NOT shipped. Re-create the parts this project needs
in the project's own scripts (not in `Assets/Modules/Equipment`).

## 1. Level win drop (main source)

| | ButtonClash value |
|---|---|
| When | Level **won** only; a lost level gives coins only |
| Gate | No drop until tutorial step `Card_Menu` is completed (skip this if the project has no such tutorial) |
| Item count | 75% → 1 item, 25% → 2 items (avg 1.25 / win) |
| Rarity per item | **Common 80%, Rare 20%**; Epic and above never drop (only via merge) |
| Item pick | Uniform among all config rows of that rarity (18 per rarity), **any slot type**: no slot balancing, no pity |
| UI | Items shown on the win screen, then added to the bag |

## 2. Progress milestone chests (level menu)

One chest per clear type per level, collected once (state saved per level):

| Milestone | Condition | Reward (levels 0–4) |
|---|---|---|
| Partial clear | Reached ≥ 50% of waves | Coins: 500 × (level + 1) |
| Full clear | Won the level | 1 random **Common** item |
| Perfect clear | Won with base at full HP | 1 random **Epic** item |

Level 5: only 3000 coins at Partial clear. Levels 6+: no config rows, so no chest rewards (a content gap, not a design choice).
A random item of rarity X is picked uniformly from `AllItems.Where(i => i.Rarity == X)`.

## 3. Editor cheat
Key **R** (editor only) added the first 3 config rows. Debug only, not a design reference.

## Reference implementation (module API only)

Put this in the game's scripts and make the rates/counts configurable:

```csharp
using System.Collections.Generic;
using System.Linq;
using Imba.Equipment;
using UnityEngine;

public static class EquipmentDrops
{
    // ButtonClash defaults. Rates are weights, they don't need to sum to 100.
    public static readonly (TypeRarity rarity, float weight)[] LevelWinRates =
        { (TypeRarity.Common, 80f), (TypeRarity.Rare, 20f) };

    public static int RollLevelWinCount() => Random.value < 0.25f ? 2 : 1;

    public static EquipmentInfData RandomOfRarity(TypeRarity rarity)
    {
        var pool = EquipmentService.Instance.AllItems.Where(i => i.Rarity == rarity).ToList();
        return pool.Count == 0 ? null : pool[Random.Range(0, pool.Count)];
    }

    public static TypeRarity RollRarity((TypeRarity rarity, float weight)[] rates)
    {
        float r = Random.value * rates.Sum(x => x.weight);
        foreach (var x in rates) { if ((r -= x.weight) <= 0f) return x.rarity; }
        return rates[rates.Length - 1].rarity;
    }

    /// Roll, add to bag and return the items (to show on the win screen).
    public static List<EquipmentInfData> GrantLevelWin()
    {
        var items = new List<EquipmentInfData>();
        for (int i = RollLevelWinCount(); i > 0; i--)
        {
            var item = RandomOfRarity(RollRarity(LevelWinRates));
            if (item != null) items.Add(item);
        }
        EquipmentService.Instance.AddToBag(items);
        return items;
    }
}
```

Call `EquipmentDrops.GrantLevelWin()` from the project's level-complete flow, then display the result.
For milestone chests, call `AddToBag(new[] { EquipmentDrops.RandomOfRarity(TypeRarity.Epic) })`, for example.

## Decide with the user before copying blindly
- The rates (80/20, 75/25) were hard-coded in ButtonClash. Ask whether this project wants the same values.
- Should the drop prefer missing slot types, or have pity for Rare+?
- Is there a tutorial gate, and which coin amounts / chests exist in this project?
