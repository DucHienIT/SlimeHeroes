using TMPro;
using UnityEngine;

namespace Imba.Equipment.UI
{
    public class MergeCompletePopup : MonoBehaviour
    {
        [SerializeField] private ItemEquipmentUI itemlUI;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI typeText;
        [SerializeField] private TextMeshProUGUI damageText;
        [SerializeField] private TextMeshProUGUI hpText;
        [SerializeField] private BonusItemListUI bonusItemListUI;

        /// <summary>The new item's card (for the host's reveal effect).</summary>
        public RectTransform Card => (RectTransform)itemlUI.transform;

        public void Setup(EquipmentItemData item)
        {
            var service = EquipmentService.Instance;
            var info = service.GetInfo(item.Id);
            if (info == null) return;

            gameObject.SetActive(true);
            itemlUI.SetItem(item, false, null);
            nameText.text = info.Name;
            typeText.text = info.Rarity.ToString();
            typeText.color = service.GetRarityColor(info.Rarity);
            InfoItemEquipmentPopup.ShowStat(damageText, hpText, item);
            bonusItemListUI.Show(info);
        }
    }
}
