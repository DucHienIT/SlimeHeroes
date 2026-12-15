using System;
using System.Collections.Generic;

namespace Imba.Equipment
{
    /// <summary>An owned item instance (in the bag or equipped). Saved as JSON.</summary>
    [Serializable]
    public class EquipmentItemData
    {
        public string Id;
        public int Level;
        public int HP;
        public int Damage;
        public TypeRarity Rarity;
        /// <summary>Came into the bag (a drop, a reward) and not seen yet: its card wears a dot until its info is opened
        /// (<see cref="EquipmentService.MarkSeen"/>) or the equipment screen that showed it closes
        /// (<see cref="EquipmentService.MarkNoticedSeen"/>).</summary>
        public bool New;
        /// <summary>The equipment screen has been opened since this new item came in: the game's menu tab no longer
        /// counts it (<see cref="EquipmentService.HasNew"/>, <see cref="EquipmentService.NoticeNew"/>).</summary>
        public bool Noticed;
    }

    /// <summary>Static definition of an item, one row per (item, rarity) in <see cref="EquipmentInfoConfig"/>.
    /// Rows sharing the same <see cref="Name"/> form the rarity chain of one item; their bonuses unlock as the item ranks up.</summary>
    [Serializable]
    public class EquipmentInfData
    {
        public string ID;
        public string Name;
        public TypeEquipment Type;
        public TypeRarity Rarity;
        public int BasePrice;
        public int Damage;
        public int HP;
        public string Description;
        public float BonusDamage;
        public float BonusAtkRate;
        public float BonusAtkRange;
        public float BonusCritChance;
        public float BonusCritDamage;
        public float BonusResourceGenerate;
        public float BonusBulletSpd;
        public float BonusReduceDmgFromMob;
        public float BonusReduceCooldown;
        public float BonusGoldFromBattle;
        public float BonusMaxHP;

        public float GetBonus(TypeBonus type)
        {
            switch (type)
            {
                case TypeBonus.BonusDamage: return BonusDamage;
                case TypeBonus.BonusAtkRate: return BonusAtkRate;
                case TypeBonus.BonusAtkRange: return BonusAtkRange;
                case TypeBonus.BonusCritChance: return BonusCritChance;
                case TypeBonus.BonusCritDamage: return BonusCritDamage;
                case TypeBonus.BonusResourceGenerate: return BonusResourceGenerate;
                case TypeBonus.BonusBulletSpd: return BonusBulletSpd;
                case TypeBonus.BonusReduceDmgFromMob: return BonusReduceDmgFromMob;
                case TypeBonus.BonusReduceCooldown: return BonusReduceCooldown;
                case TypeBonus.BonusGoldFromBattle: return BonusGoldFromBattle;
                case TypeBonus.BonusMaxHP: return BonusMaxHP;
            }
            return 0f;
        }
    }

    /// <summary>Items equipped on one hero, keyed by <see cref="TypeEquipment"/> name.</summary>
    [Serializable]
    public class EquipmentHeroData
    {
        public Dictionary<string, EquipmentItemData> Equipment = new Dictionary<string, EquipmentItemData>();
    }

    /// <summary>The price to reach <see cref="Level"/>: coins, and blueprints of the item's slot.</summary>
    [Serializable]
    public class UpgradeCostData
    {
        public int Level;
        public int Coin;
        public int Blueprint;
    }

    /// <summary>One blueprint type: the upgrade material of one slot (<see cref="BlueprintInfoConfig"/>).</summary>
    [Serializable]
    public class BlueprintInfoData
    {
        public TypeEquipment Type;
        public string Name;
        public UnityEngine.Sprite Icon;
    }

    /// <summary>Per-rarity rules: max upgrade level, stats gained per upgrade, stats gained when merged into this rarity.</summary>
    [Serializable]
    public class RankUpBonusInfoData
    {
        public TypeRarity Rarity;
        public int UpgradeLvMax;
        public int DamageLevelUp;
        public int HPLevelUp;
        public int DamageRankUp;
        public int HPRankUp;
    }

    /// <summary>One line in the bonus list of an item popup.</summary>
    [Serializable]
    public class BonusItemData
    {
        public BonusItemType Type;
        public string TextInfo;
        public TypeRarity Rarity;
    }
}
