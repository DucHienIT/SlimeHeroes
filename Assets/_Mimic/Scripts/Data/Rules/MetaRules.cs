using System;
using System.Collections.Generic;

// Out-of-run economy (SPEC.md 0b).
[Serializable]
public class MetaRules
{
    // (The account level's XP and its level-up coins, XpBase, XpStep, LevelCoins and the waves' and win's XP, went with
    // the level on 2026-12-16.)
    public float WaveCoinsBase;
    public float WaveCoinsPer;
    public float BossCoins;
    public float WinCoins;
    public float HardMul;
    // 1-based: the chapter whose first Normal win opens Nightmare on every chapter (the unlock table, 2026-12-04: 5;
    // 4 from 2026-11-20). A number, not an id (the user's call, 2026-12-08): chapters put in before the loops move the
    // ids along, the number stays. 0: each chapter's own first Normal win opens its Nightmare (the demo).
    public int HardChapter;
    public List<int> ChestAt = new List<int>();
    public List<int> ChestCoins = new List<int>();
    // Encyclopedia: coins for every star an item reaches (found = star 1), collected by hand. Not in the demo.
    public int ItemStarCoins;
    // Encyclopedia: coins for every foe met (a boss too), once, collected by hand. Not in the demo.
    public int FoeCoins;

    public float WaveCoins(int wave) => WaveCoinsBase + WaveCoinsPer * wave;
}
