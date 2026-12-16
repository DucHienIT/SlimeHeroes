using System;
using System.Collections.Generic;

// Out-of-run economy (SPEC.md 0b).
[Serializable]
public class MetaRules
{
    public float XpBase;
    public float XpStep;
    public int LevelCoins;
    public float WaveCoinsBase;
    public float WaveCoinsPer;
    public float WaveXpBase;
    public float WaveXpPer;
    public float BossCoins;
    public float BossXp;
    public float WinCoins;
    public float WinXp;
    public float HardMul;
    // 1-based: the chapter whose first Normal win opens Nightmare on every chapter (the unlock table, 2026-12-04: 5;
    // 4 from 2026-11-20). A number, not an id (the user's call, 2026-12-08): chapters put in before the loops move the
    // ids along, the number stays. 0: each chapter's own first Normal win opens its Nightmare (the demo).
    public int HardChapter;
    public List<int> ChestAt = new List<int>();
    public List<int> ChestCoins = new List<int>();
    public int UnlockFoeLevel;
    // Encyclopedia: coins for every star an item reaches (found = star 1), collected by hand. Not in the demo.
    public int ItemStarCoins;
    // Encyclopedia: coins for every foe met (a boss too), once, collected by hand. Not in the demo.
    public int FoeCoins;

    public float WaveCoins(int wave) => WaveCoinsBase + WaveCoinsPer * wave;
    public float WaveXp(int wave) => WaveXpBase + WaveXpPer * wave;
    public float XpNeeded(int level) => XpBase + XpStep * (level - 1);
}
