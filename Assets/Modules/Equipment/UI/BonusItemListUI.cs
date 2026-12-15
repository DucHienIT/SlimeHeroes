using System.Collections.Generic;
using UnityEngine;

namespace Imba.Equipment.UI
{
    /// <summary>Lists every bonus of an item's rarity chain: unlocked ones active, higher-rarity ones locked.</summary>
    public class BonusItemListUI : MonoBehaviour
    {
        [SerializeField] private Transform listViewContent;
        [SerializeField] private GameObject bonusItemPrefab;

        private readonly List<BonusItemUI> _items = new List<BonusItemUI>();

        public void Show(EquipmentInfData info)
        {
            foreach (var item in _items) Destroy(item.gameObject);
            _items.Clear();

            foreach (var line in EquipmentService.Instance.GetBonusLines(info))
            {
                var itemUI = Instantiate(bonusItemPrefab, listViewContent).GetComponent<BonusItemUI>();
                itemUI.Setup(line);
                _items.Add(itemUI);
            }
        }
    }
}
