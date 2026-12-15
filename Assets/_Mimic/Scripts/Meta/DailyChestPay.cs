using System.Collections.Generic;

// What the daily quests' chests paid on one opening (QuestManager.OpenAllChests), for the rewards popup: the coins, each
// Equipment item put in the bag, and the blueprints stacked by type put in the store.
public class DailyChestPay
{
    public int Coins;
    public readonly List<string> Gear = new List<string>();
    public readonly List<BlueprintGain> Blueprints = new List<BlueprintGain>();
}
