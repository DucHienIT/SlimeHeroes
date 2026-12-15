using System.Collections.Generic;
using UnityEngine;

namespace Imba.Equipment
{
    [CreateAssetMenu(fileName = "RankUpBonusInfoConfig", menuName = "Imba/Equipment/Rank Up Bonus Config", order = 3)]
    public class RankUpBonusInfoConfig : ScriptableObject
    {
        public List<RankUpBonusInfoData> Data = new List<RankUpBonusInfoData>();
    }
}
