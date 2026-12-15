namespace Imba.Equipment
{
    /// <summary>Equipment slot. Saved by name (ToString) as the key of <see cref="EquipmentHeroData.Equipment"/>.</summary>
    public enum TypeEquipment
    {
        SubWeapon,
        Ring,
        Necklace,
        Hat,
        Shirt,
        Gloves
    }

    /// <summary>Rarity tiers in merge order: 3 items of a tier merge into 1 item of the next tier.
    /// Values are serialized as int, so only append new tiers at the end.</summary>
    public enum TypeRarity
    {
        Common,
        Rare,
        Epic,
        Epic1,
        Epic2,
        Legendary,
        Legendary1,
        Legendary2,
        Immortal,
        Immortal1,
        Immortal2
    }

    public enum TypeBonus
    {
        BonusDamage,
        BonusAtkRate,
        BonusAtkRange,
        BonusCritChance,
        BonusCritDamage,
        BonusResourceGenerate,
        BonusBulletSpd,
        BonusReduceDmgFromMob,
        BonusReduceCooldown,
        BonusGoldFromBattle,
        BonusMaxHP
    }

    public enum BonusItemType
    {
        Active,
        Lock
    }

    public enum UpgradeResult
    {
        Success,
        MaxLevel,
        NotEnoughCoins,
        InvalidItem,
        NotEnoughBlueprints
    }
}
