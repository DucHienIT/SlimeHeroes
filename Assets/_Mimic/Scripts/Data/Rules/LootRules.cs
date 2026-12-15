using System;
using System.Collections.Generic;

[Serializable]
public class LootRules
{
    public float RarityCommon;
    public float RarityRareBase;
    public float RarityRarePerWave;
    public float RarityEpicPerWave;
    // Star-2 / star-3 drop chance = max(0, (wave - From) x Per).
    public float Star2From;
    public float Star2Per;
    public float Star3From;
    public float Star3Per;
    // Magnet (mutation, talent, gear, items) raises a drop a star with its chance, never past this; it never adds drops
    // (LootManager.Roll; the user's call, 2026-11-09). Initialized so a reload that misses it keeps the effect on.
    public int MagnetMaxStar = 3;
    public int BossStar;
    public int BossStarLate;
    public int BossStarLateFrom;
    // Item reward card: chance it is a copy of an item you own.
    public float OwnedChance;
    // Copy star cap = 1 + number of thresholds <= waves cleared.
    public List<int> OwnedStarCapAt = new List<int>();
    // Items the foes of a wave drop between them, bosses included (LootManager.BeginWave; not in the demo, where every
    // kill rolled its own chance: the user's call, 2026-11-06). Sorted by From; no band = no drops but the bosses'.
    // Nothing adds to it: Magnet raises the star instead.
    public List<WaveDropBand> WaveDrops = new List<WaveDropBand>();
    // Items a boss always drops (the demo: 2), out of its wave's WaveDrops.
    public int BossDrops;
    public float DropOwned;
    public int DropOwnedMaxStar;
    public float TongueTime;
    // Coins a floor item still lying there at the FIGHT press is sold for, by its star (index = star). Not in the demo,
    // which lost it (the user's call, 2026-11-04).
    public List<int> ShelfCoins = new List<int>();

    public int ShelfPrice(int star) => ShelfCoins.Count == 0 ? 0 : ShelfCoins[Math.Min(star, ShelfCoins.Count - 1)];

    public float RarityWeight(int rarity, int wave)
    {
        switch (rarity)
        {
            case 1: return RarityCommon;
            case 2: return RarityRareBase + wave * RarityRarePerWave;
            case 3: return wave * RarityEpicPerWave;
            default: return 0f;
        }
    }

    public float Star2Chance(int wave) => Math.Max(0f, (wave - Star2From) * Star2Per);
    public float Star3Chance(int wave) => Math.Max(0f, (wave - Star3From) * Star3Per);
    public int BossDropStar(int wave) => wave >= BossStarLateFrom ? BossStarLate : BossStar;

    // The drops of a wave (0-based, as RunManager.Wave): the last band starting at or before it.
    public void WaveDropRange(int wave, out int min, out int max)
    {
        min = max = 0;
        for (int i = 0; i < WaveDrops.Count; i++)
        {
            var b = WaveDrops[i];
            if (b.From - 1 > wave) break;
            min = Math.Max(0, b.Min);
            max = Math.Max(min, b.Max);
        }
    }

    public int OwnedStarCap(int wavesCleared)
    {
        int cap = 1;
        for (int i = 0; i < OwnedStarCapAt.Count; i++) if (wavesCleared >= OwnedStarCapAt[i]) cap++;
        return cap;
    }
}

// How many items the foes of a run of waves drop between them: from wave From (counted from 1, as on the HUD) until
// the next band's From, each wave rolls Min..Max at its start.
[Serializable]
public class WaveDropBand
{
    public int From;
    public int Min;
    public int Max;
}
