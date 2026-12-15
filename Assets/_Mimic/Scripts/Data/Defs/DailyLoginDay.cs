using System;
using Imba.Equipment;

// One day of the Daily Login week (DailyLoginTable): coins, Gear Equipment items of a rarity (any slot, each uniform
// among the config rows of that rarity, as a won run's), blueprints (all of one slot type rolled at the claim), or a
// mix (the designer's sheet, 2026-12-14). A small card shows one reward, so only the last day, the wide card, mixes:
// its row shows the coins and the blueprints beside the gear. Not in the demo (2026-12-01).
[Serializable]
public class DailyLoginDay
{
    public int Coins;
    // How many Equipment items (0: none). It was an on/off until 2026-12-14 (the saved 0/1 still read).
    public int Gear;
    public TypeRarity GearRarity;
    public int Blueprints;
}
