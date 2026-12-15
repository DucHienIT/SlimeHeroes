using System;
using UnityEngine;

namespace Imba.Equipment
{
    [CreateAssetMenu(fileName = "RarityTypeColors", menuName = "Imba/Equipment/Rarity Colors", order = 5)]
    public class RarityTypeColors : ScriptableObject
    {
        [Serializable]
        public struct RarityTypeColorPair
        {
            public TypeRarity type;
            public Color color;
        }

        public RarityTypeColorPair[] colorMapping;

        public Color GetColor(TypeRarity type)
        {
            if (colorMapping == null) return Color.white;
            var pair = Array.Find(colorMapping, p => p.type == type);
            return pair.color;
        }
    }
}
