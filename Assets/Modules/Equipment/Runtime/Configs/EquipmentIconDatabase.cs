using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imba.Equipment
{
    /// <summary>Item id → icon sprite. Lookup tries the full item id first, then the "image key"
    /// (last <see cref="imageKeyLength"/> characters of the id), so every rarity of an item can share one entry.</summary>
    [CreateAssetMenu(fileName = "EquipmentIconDatabase", menuName = "Imba/Equipment/Icon Database", order = 6)]
    public class EquipmentIconDatabase : ScriptableObject, IEquipmentIconProvider
    {
        [Serializable]
        public struct Entry
        {
            public string key;
            public Sprite sprite;
        }

        [Tooltip("0 = only match full ids.")]
        public int imageKeyLength = 2;
        public List<Entry> icons = new List<Entry>();

        private Dictionary<string, Sprite> _lookup;

        public Sprite GetIcon(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            if (_lookup == null || _lookup.Count != icons.Count) BuildLookup();

            if (_lookup.TryGetValue(itemId, out var sprite)) return sprite;
            if (imageKeyLength > 0 && itemId.Length >= imageKeyLength &&
                _lookup.TryGetValue(itemId.Substring(itemId.Length - imageKeyLength), out sprite))
                return sprite;
            return null;
        }

        public void LoadIcon(string itemId, Action<Sprite> onLoaded) => onLoaded?.Invoke(GetIcon(itemId));

        private void BuildLookup()
        {
            _lookup = new Dictionary<string, Sprite>();
            foreach (var e in icons)
                if (!string.IsNullOrEmpty(e.key) && e.sprite != null)
                    _lookup[e.key] = e.sprite;
        }

        private void OnValidate() => _lookup = null;
    }
}
