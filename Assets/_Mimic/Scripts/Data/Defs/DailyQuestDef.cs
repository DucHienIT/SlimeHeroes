using System;
using UnityEngine;

// One daily quest of the pool (DailyQuestTable): reach Goal more of a lifetime counter (QuestManager.Stat) within the
// UTC day, then claim its Points (and Coins, if it has any). Not in the demo (2026-12-01).
[Serializable]
public class DailyQuestDef
{
    public string Id;
    public string Desc;
    // A counter RunManager bumps: kills, waves, merges, evolves, spits, eaten, bosses, wins, runs, coins, picks, turns,
    // stored. Not "items" / "lv" (read live, they do not move within a day).
    public string Stat;
    public int Goal;
    // Onto the day's point track.
    public int Points;
    // Paid at once on the claim; 0 = points only (the user's call, 2026-12-10: a quest gives points, the chests pay).
    public int Coins;
    // Drawn only for a player at this level or above (0 = anyone).
    public int MinLevel;
    public Sprite Icon;
}

// A chest on the day's point track: opens once the day's points reach Points, then pays what it holds, all of it
// together: Coins, an Equipment item of GearRarity when Gear is on (any slot, as Daily Login's), and Blueprints, each of
// a slot type at random (as a won run's, 2026-12-10).
[Serializable]
public class DailyChestDef
{
    public int Points;
    public int Coins;
    public bool Gear;
    public Imba.Equipment.TypeRarity GearRarity;
    public int Blueprints;
}
