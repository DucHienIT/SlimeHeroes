using System;
using TMPro;
using UnityEngine;

namespace Imba.Equipment.UI
{
    /// <summary>UI-level hooks for the host game (tutorial steps, click sounds, analytics).
    /// Data changes are exposed on <see cref="EquipmentService"/> events instead.</summary>
    public static class EquipmentUIEvents
    {
        /// <summary>Any button of the equipment UI was clicked (play a click sound here).</summary>
        public static event Action ButtonClicked;

        /// <summary>The item info popup was opened for an item.</summary>
        public static event Action<EquipmentItemData> ItemInfoOpened;

        /// <summary>"Equip" pressed in the item info popup (raised before the item is equipped).</summary>
        public static event Action<EquipmentItemData> EquipPressed;

        /// <summary>Equipment screen (true) or merge screen (false) became visible.</summary>
        public static event Action<bool> ScreenShown;

        /// <summary>"Level Up" pressed and refused: short of coins or blueprints, or at max level (tell the player).</summary>
        public static event Action<UpgradeResult> UpgradeFailed;

        /// <summary>The screen's Attack or HP changed while it was up (equip, unequip, auto equip, an equipped item
        /// levelled up): play the power up / down effect here. Not raised on the screen's first draw or a hero switch.</summary>
        public static event Action<HeroStatsChange> HeroStatsChanged;

        /// <summary>An item went into its slot on the equipment screen (the info popup's Equip, or once per slot Auto
        /// Equip filled), from its bag card: play the equip animation here. Raised right after the item is equipped and before the screen
        /// redraws, so it comes before <see cref="HeroStatsChanged"/>; read the rects at once (bag cards are rebuilt).
        /// The data-side event is <see cref="EquipmentService.ItemEquipped"/>.</summary>
        public static event Action<ItemEquip> ItemEquipped;

        /// <summary>The host game's merge animation (null: none, the merge happens on the tap).</summary>
        public static IEquipmentMergeEffect MergeEffect { get; set; }

        internal static void RaiseButtonClicked() => ButtonClicked?.Invoke();
        internal static void RaiseItemInfoOpened(EquipmentItemData item) => ItemInfoOpened?.Invoke(item);
        internal static void RaiseEquipPressed(EquipmentItemData item) => EquipPressed?.Invoke(item);
        internal static void RaiseScreenShown(bool equipmentScreen) => ScreenShown?.Invoke(equipmentScreen);
        internal static void RaiseUpgradeFailed(UpgradeResult result) => UpgradeFailed?.Invoke(result);
        internal static void RaiseHeroStatsChanged(HeroStatsChange change) => HeroStatsChanged?.Invoke(change);
        internal static void RaiseItemEquipped(ItemEquip equip) => ItemEquipped?.Invoke(equip);
    }

    /// <summary>How the equipment screen's stats moved (<see cref="EquipmentUIEvents.HeroStatsChanged"/>): the change of
    /// each, and the texts that show them.</summary>
    public readonly struct HeroStatsChange
    {
        public readonly int AttackDelta;
        public readonly int HpDelta;
        public readonly TextMeshProUGUI AttackText;
        public readonly TextMeshProUGUI HpText;

        public HeroStatsChange(int attackDelta, int hpDelta, TextMeshProUGUI attackText, TextMeshProUGUI hpText)
        {
            AttackDelta = attackDelta;
            HpDelta = hpDelta;
            AttackText = attackText;
            HpText = hpText;
        }
    }

    /// <summary>An item equipped on the screen (<see cref="EquipmentUIEvents.ItemEquipped"/>): the item, the one it
    /// replaced in its slot (null: the slot was empty), its bag card (null: none shown), and its slot's card.</summary>
    public readonly struct ItemEquip
    {
        public readonly EquipmentItemData Item;
        public readonly EquipmentItemData Previous;
        public readonly RectTransform From;
        public readonly RectTransform Slot;

        public ItemEquip(EquipmentItemData item, EquipmentItemData previous, RectTransform from, RectTransform slot)
        {
            Item = item;
            Previous = previous;
            From = from;
            Slot = slot;
        }
    }
}
