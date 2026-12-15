using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Imba.Equipment.UI
{
    /// <summary>Item details: stats, bonus list, Equip/Unequip and Level up (coins and the slot's blueprints).</summary>
    public class InfoItemEquipmentPopup : MonoBehaviour
    {
        [SerializeField] private ItemEquipmentUI itemlUI;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI typeText;
        [SerializeField] private TextMeshProUGUI LevelText;
        [SerializeField] private TextMeshProUGUI desText;
        [SerializeField] private TextMeshProUGUI damageText;
        [SerializeField] private TextMeshProUGUI hpText;
        [SerializeField] private TextMeshProUGUI priceText;
        [SerializeField] private TextMeshProUGUI coinText;
        [Tooltip("Optional: the blueprints of the item's slot, owned / needed for the next level (their parent is the " +
                 "group, hidden at max level or when the level needs none).")]
        [SerializeField] private Image blueprintIcon;
        [SerializeField] private TextMeshProUGUI blueprintText;
        [SerializeField] private TextMeshProUGUI blueprintPriceText;
        [SerializeField] private Button equipButton;
        [SerializeField] private Button levelUpButton;
        [SerializeField] private TextMeshProUGUI actionButtonText;
        [SerializeField] private BonusItemListUI bonusItemListUI;
        [SerializeField] private Color notEnoughCoinsColor = Color.red;

        private EquipmentItemData _item;
        private EquipmentUI _equipmentUI;
        private bool _isEquipped;

        private static EquipmentService Service => EquipmentService.Instance;

        private void OnDisable()
        {
            if (_equipmentUI != null && _equipmentUI.isActiveAndEnabled) _equipmentUI.UpdateUI();
        }

        public void Setup(EquipmentItemData item, bool isEquipped, EquipmentUI equipmentUI)
        {
            _item = item;
            _isEquipped = isEquipped;
            _equipmentUI = equipmentUI;

            equipButton.onClick.RemoveAllListeners();
            equipButton.onClick.AddListener(OnEquipButtonClicked);
            levelUpButton.onClick.RemoveAllListeners();
            levelUpButton.onClick.AddListener(OnLevelUpButtonClicked);

            Refresh();
            EquipmentUIEvents.RaiseItemInfoOpened(item);
        }

        private void Refresh()
        {
            var info = Service.GetInfo(_item.Id);
            if (info == null) return;

            itemlUI.SetItem(_item, false, null);
            nameText.text = info.Name;
            typeText.text = info.Rarity.ToString();
            typeText.color = Service.GetRarityColor(info.Rarity);
            ShowStat(damageText, hpText, _item);
            LevelText.text = (_item.Level + 1) + "/" + Service.GetMaxLevel(_item);
            desText.text = " " + info.Description;

            int price = Service.GetUpgradePrice(_item);
            int coins = Service.Currency.Coins;
            priceText.text = price.ToString();
            coinText.text = coins.ToString();
            coinText.color = coins < price ? notEnoughCoinsColor : Color.white;
            actionButtonText.text = _isEquipped ? "Unequip" : "Equip";

            bool maxLevel = Service.IsMaxLevel(_item);
            priceText.transform.parent.gameObject.SetActive(!maxLevel);
            ShowBlueprints(info.Type, maxLevel);
            levelUpButton.interactable = !maxLevel;

            bonusItemListUI.Show(info);
        }

        private void ShowBlueprints(TypeEquipment slot, bool maxLevel)
        {
            if (blueprintText == null) return;
            int need = Service.GetUpgradeBlueprints(_item), have = Service.GetBlueprints(slot);
            var bp = Service.GetBlueprintInfo(slot);
            blueprintText.transform.parent.gameObject.SetActive(!maxLevel && need > 0 && bp != null);
            if (bp == null) return;
            if (blueprintIcon != null) blueprintIcon.sprite = bp.Icon;
            blueprintText.text = have.ToString();
            blueprintText.color = have < need ? notEnoughCoinsColor : Color.white;
            if (blueprintPriceText != null) blueprintPriceText.text = need.ToString();
        }

        /// <summary>Shows the one stat the item's slot gives: Attack on the damage slots
        /// (<see cref="EquipmentService.GrowsDamage"/>), HP on the others; no item, neither. A text's parent is its stat
        /// row (icon, label, value), and the two rows sit in the same place in the prefabs (this popup, the merge screen,
        /// the merge result).</summary>
        internal static void ShowStat(TextMeshProUGUI damageText, TextMeshProUGUI hpText, EquipmentItemData item)
        {
            var service = EquipmentService.Instance;
            var info = item != null ? service.GetInfo(item.Id) : null;
            bool damage = info != null && service.GrowsDamage(info.Type);
            damageText.transform.parent.gameObject.SetActive(info != null && damage);
            hpText.transform.parent.gameObject.SetActive(info != null && !damage);
            if (info == null) return;
            damageText.text = item.Damage.ToString();
            hpText.text = item.HP.ToString();
        }

        private void OnEquipButtonClicked()
        {
            EquipmentUIEvents.RaiseButtonClicked();
            if (_isEquipped)
            {
                _equipmentUI.UnequipItem(_item);
            }
            else
            {
                EquipmentUIEvents.RaiseEquipPressed(_item);
                _equipmentUI.EquipItem(_item);
            }
            gameObject.SetActive(false);
        }

        private void OnLevelUpButtonClicked()
        {
            EquipmentUIEvents.RaiseButtonClicked();
            var result = Service.TryUpgrade(_item);
            if (result == UpgradeResult.Success) Refresh();
            else EquipmentUIEvents.RaiseUpgradeFailed(result);
        }

        public void Close()
        {
            EquipmentUIEvents.RaiseButtonClicked();
            gameObject.SetActive(false);
        }
    }
}
