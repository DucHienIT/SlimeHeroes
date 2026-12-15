using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Imba.Equipment.UI
{
    /// <summary>Item card: icon, rarity background, level, stars, a dot when it can merge or is new.</summary>
    public class ItemEquipmentUI : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private Image bgImage;
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private UIStarCtr uIStarCtr;
        [SerializeField] private Button button;
        [Tooltip("Optional red dot shown when 3 copies of this item can be merged, or the item is new.")]
        [SerializeField] private EquipmentNoticeDot noticeItem;

        private EquipmentItemData _item;

        public EquipmentItemData ItemEquipmentData => _item;

        public void SetItem(EquipmentItemData equipment, bool isEquipped, Action<EquipmentItemData, bool> onClick,
            bool showMergeNotice = false, bool isNew = false)
        {
            var service = EquipmentService.Instance;
            var info = equipment != null ? service?.GetInfo(equipment.Id) : null;
            if (info == null)
            {
                Clear();
                return;
            }

            _item = equipment;
            gameObject.SetActive(true);
            levelText.text = "Lv " + (equipment.Level + 1);
            bgImage.color = service.GetRarityColor(info.Rarity);

            int star = service.GetStar(info.Rarity);
            if (uIStarCtr != null)
            {
                uIStarCtr.gameObject.SetActive(star > 0);
                if (star > 0) uIStarCtr.DisplayStars(star);
            }

            LoadIcon(equipment.Id);

            button.onClick.RemoveAllListeners();
            if (onClick != null)
                button.onClick.AddListener(() =>
                {
                    EquipmentUIEvents.RaiseButtonClicked();
                    onClick(_item, isEquipped);
                });

            if (noticeItem != null)
                noticeItem.SetVisible(!isEquipped && (isNew || showMergeNotice && service.CanMerge(equipment.Id)));
        }

        private void LoadIcon(string id)
        {
            if (iconImage == null) return;
            EquipmentService.Instance.LoadIcon(id, sprite =>
            {
                // Card may have been reused/destroyed while an async icon was loading.
                if (this == null || iconImage == null || _item == null || _item.Id != id) return;
                iconImage.sprite = sprite;
            });
        }

        public bool IsSlotEmpty() => _item == null;

        public void Clear()
        {
            _item = null;
            if (button != null) button.onClick.RemoveAllListeners();
            gameObject.SetActive(false);
        }
    }
}
