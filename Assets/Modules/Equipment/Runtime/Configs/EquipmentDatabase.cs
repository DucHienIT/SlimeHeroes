using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imba.Equipment
{
    /// <summary>Single entry point for all equipment configuration. Pass it to <see cref="EquipmentService.Initialize"/>.</summary>
    [CreateAssetMenu(fileName = "EquipmentDatabase", menuName = "Imba/Equipment/Equipment Database", order = 1)]
    public class EquipmentDatabase : ScriptableObject
    {
        [Serializable]
        public struct BonusFormat
        {
            public TypeBonus type;
            [Tooltip("string.Format pattern, {0} = value")]
            public string format;
        }

        [Header("Configs")]
        public EquipmentInfoConfig items;
        public RankUpBonusInfoConfig rankUp;
        public UpgradeCostInfoConfig upgradeCost;
        [Tooltip("Optional. The blueprint types (one per slot) an upgrade costs besides coins.")]
        public BlueprintInfoConfig blueprints;
        public RarityTypeColors rarityColors;
        [Tooltip("Optional. Used as icon provider when the game does not pass its own.")]
        public EquipmentIconDatabase icons;

        [Header("Rules")]
        [Tooltip("Number of identical items consumed by one merge. The Merge UI has 3 input slots.")]
        public int mergeCount = 3;
        [Tooltip("Item ids given once on first launch.")]
        public List<string> starterItemIds = new List<string>();
        [Tooltip("Slots whose items grow Damage on level up and merge (DamageLevelUp / DamageRankUp). Every other slot grows HP (HPLevelUp / HPRankUp).")]
        public List<TypeEquipment> damageSlots = new List<TypeEquipment> { TypeEquipment.SubWeapon, TypeEquipment.Ring, TypeEquipment.Necklace };

        [Header("Save keys")]
        public string bagSaveKey = "BagEquipment";
        public string heroSaveKey = "HeroEquipment";
        public string blueprintSaveKey = "BlueprintEquipment";
        public string starterGivenKey = "Equipment_StarterGiven";

        [Header("Texts")]
        public List<BonusFormat> bonusFormats = DefaultBonusFormats();

        public string GetBonusFormat(TypeBonus type)
        {
            foreach (var f in bonusFormats)
                if (f.type == type)
                    return f.format;
            return type + " +{0}%";
        }

        public static List<BonusFormat> DefaultBonusFormats() => new List<BonusFormat>
        {
            new BonusFormat { type = TypeBonus.BonusDamage, format = "Damage +{0}%" },
            new BonusFormat { type = TypeBonus.BonusAtkRate, format = "Attack Speed +{0}%" },
            new BonusFormat { type = TypeBonus.BonusAtkRange, format = "Attack Range +{0}%" },
            new BonusFormat { type = TypeBonus.BonusCritChance, format = "Critical Chance +{0}%" },
            new BonusFormat { type = TypeBonus.BonusCritDamage, format = "Critical Damage +{0}%" },
            new BonusFormat { type = TypeBonus.BonusResourceGenerate, format = "Resource Gain Per Tap +{0}%" },
            new BonusFormat { type = TypeBonus.BonusBulletSpd, format = "Projectile Speed +{0}%" },
            new BonusFormat { type = TypeBonus.BonusReduceDmgFromMob, format = "Reduce Damage from Mob +{0}%" },
            new BonusFormat { type = TypeBonus.BonusReduceCooldown, format = "Reduce Cooldown +{0}%" },
            new BonusFormat { type = TypeBonus.BonusGoldFromBattle, format = "Gold Gain +{0}%" },
            new BonusFormat { type = TypeBonus.BonusMaxHP, format = "Max HP +{0}%" },
        };
    }
}
