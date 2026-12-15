using System.Collections.Generic;
using UnityEngine;

namespace Imba.Equipment
{
    /// <summary>The blueprint types, one per slot: levelling an item up costs blueprints of its slot
    /// (<see cref="UpgradeCostData.Blueprint"/>). <see cref="Generic"/> stands for a blueprint of a slot not known yet
    /// (a reward before it is rolled).</summary>
    [CreateAssetMenu(fileName = "BlueprintInfoConfig", menuName = "Imba/Equipment/Blueprint Config", order = 5)]
    public class BlueprintInfoConfig : ScriptableObject
    {
        public Sprite Generic;
        public List<BlueprintInfoData> Data = new List<BlueprintInfoData>();
    }
}
