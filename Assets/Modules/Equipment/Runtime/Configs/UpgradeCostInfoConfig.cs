using System.Collections.Generic;
using UnityEngine;

namespace Imba.Equipment
{
    [CreateAssetMenu(fileName = "UpgradeCostInfoConfig", menuName = "Imba/Equipment/Upgrade Cost Config", order = 4)]
    public class UpgradeCostInfoConfig : ScriptableObject
    {
        public List<UpgradeCostData> Data = new List<UpgradeCostData>();
    }
}
