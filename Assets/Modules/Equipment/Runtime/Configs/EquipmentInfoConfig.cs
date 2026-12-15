using System.Collections.Generic;
using UnityEngine;

namespace Imba.Equipment
{
    [CreateAssetMenu(fileName = "EquipmentInfoConfig", menuName = "Imba/Equipment/Equipment Info Config", order = 2)]
    public class EquipmentInfoConfig : ScriptableObject
    {
        public List<EquipmentInfData> Data = new List<EquipmentInfData>();
    }
}
