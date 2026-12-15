using UnityEngine;

namespace Imba.Equipment.UI
{
    /// <summary>Red "can merge" dot on an item card. Put it on the dot GameObject itself.</summary>
    public class EquipmentNoticeDot : MonoBehaviour
    {
        public void SetVisible(bool visible) => gameObject.SetActive(visible);
    }
}
