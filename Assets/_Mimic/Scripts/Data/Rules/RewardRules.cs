using System;

[Serializable]
public class RewardRules
{
    public int Cards;
    public int ItemCards;
    // Rerolls a run offers for a rewarded ad once the free ones (the Extra Reroll talent) are spent, spent in any of its
    // drafts (the user's call, 2026-12-03; the GD's sheet, 2026-12-14: 3 a chapter run or a Tower climb, no longer 1 a
    // draft; RunManager.AdReroll). 0: none.
    public int AdRerolls;
    // 1-based: the first chapter whose drafts offer GET ALL, every card of the set for a rewarded ad (the user's call,
    // 2026-12-11; RunManager.AdTakeAll). 1 = every chapter, Normal or Nightmare; 0: never. A Tower draft only with
    // Tower.TakeAll.
    public int AdTakeAllFrom = 1;
    // GET ALLs a run offers, in any of its drafts (the GD's sheet, 2026-12-14: 1 a chapter run or a Tower climb). 0: none.
    public int AdTakeAlls = 1;
}
