using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Imba.Equipment.UI
{
    public class BonusItemUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI infoText;
        [SerializeField] private Image iconActive;
        [SerializeField] private Image iconLock;
        [SerializeField] private Color activeTextColor = Color.white;
        [SerializeField] private Color lockedTextColor = Color.gray;

        public void Setup(BonusItemData bonus)
        {
            gameObject.SetActive(true);
            infoText.text = bonus.TextInfo;
            Color rarityColor = EquipmentService.Instance.GetRarityColor(bonus.Rarity);
            bool active = bonus.Type == BonusItemType.Active;

            iconActive.gameObject.SetActive(active);
            iconLock.gameObject.SetActive(!active);
            (active ? iconActive : iconLock).color = rarityColor;
            infoText.color = active ? activeTextColor : lockedTextColor;
        }
    }
}
