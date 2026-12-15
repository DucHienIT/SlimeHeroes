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
    // 1-based: the chapter whose first Normal win opens the Quests tab, the daily quests (the unlock table, 2026-12-04:
    // 3; it opened at level 3 before).
    public int QuestChapter;
    // The talent draw path's price: step k (from 0) costs TalentCostBase + TalentCostStep x k.
    public int TalentCostBase;
    public int TalentCostStep;
    // Encyclopedia: coins for every star an item reaches (found = star 1), collected by hand. Not in the demo.
    public int ItemStarCoins;
    // Encyclopedia: coins for every foe met (a boss too), once, collected by hand. Not in the demo.
    public int FoeCoins;
    // 1-based: the game-over x2 (a rewarded ad pays the run's coins once more) shows in runs of this chapter and after
    // it (the user's call, 2026-12-03: 2, never in chapter 1).
    public int DoubleFromChapter;
    // x2 speed is paid with a rewarded ad (the user's call, 2026-12-11; MimicGameManager.UnlockSpeed): watched to its reward,
    // it is open for this many minutes of real time, in and out of runs and across launches; then the speed falls back to
    // x1 and the button asks again. 0: x2 is free, no ad.
    public int SpeedAdMinutes = 60;

    public float WaveCoins(int wave) => WaveCoinsBase + WaveCoinsPer * wave;
    public float WaveXp(int wave) => WaveXpBase + WaveXpPer * wave;
    public int TalentCost(int step) => TalentCostBase + TalentCostStep * step;
    public float XpNeeded(int level) => XpBase + XpStep * (level - 1);
}
