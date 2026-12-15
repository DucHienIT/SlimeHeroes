using System;
using System.Collections.Generic;
using UnityEngine;

// Every icon under Art/Icons by key "{kind}_{id}": item, enemy, mut, talent, quest, chapter, tele, ui.
// Built by Tools > Mimic > Build Catalogs from the file names.
[CreateAssetMenu(menuName = "Mimic/Icon Catalog", fileName = "IconCatalog")]
public class IconCatalog : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        public string Key;
        public Sprite Sprite;
    }

    [SerializeField] private List<Entry> _entries = new List<Entry>();

    private Dictionary<string, Sprite> _map;

    public Sprite Get(string kind, string id) => Get(kind + "_" + id);

    // An item at a star: its top star has its own picture (item_{id}_max, the ultimate evolution) when there is one.
    public Sprite Item(string id, int star, int maxStar)
    {
        if (star >= maxStar && TryGet("item_" + id + "_max", out var max)) return max;
        return Get("item", id);
    }

    public bool TryGet(string key, out Sprite sprite)
    {
        if (_map == null)
        {
            _map = new Dictionary<string, Sprite>(_entries.Count);
            foreach (var e in _entries) _map[e.Key] = e.Sprite;
        }
        return _map.TryGetValue(key, out sprite);
    }

    public Sprite Get(string key)
    {
        if (TryGet(key, out var s)) return s;
        Debug.LogWarning("[IconCatalog] no icon " + key);
        return null;
    }

#if UNITY_EDITOR
    public void Fill(List<Entry> entries)
    {
        _entries = entries;
        _map = null;
    }
#endif
}
