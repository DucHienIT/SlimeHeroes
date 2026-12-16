using System;
using System.Collections.Generic;
using UnityEngine;

// Sprites the menu needs beyond IconCatalog: the items' block and picture (from the belly's own table,
// BellyArt, so both draw the same sprites), the chapter pictures (Menu/menu_{chapter}, keys "scene_{chapter}") and
// the Play page's full-screen stages (Menu/stage_{chapter}, keys "stage_{chapter}"), the rune stones and glyphs
// (Runes/runestone_{tier}, rune_{id}), the skill tree's icons (Skills/skill_{id}). Filled by Tools > Mimic > Art Tables > Refresh UiArt from the file names.
[CreateAssetMenu(menuName = "Mimic/UI Art", fileName = "UiArt")]
public class UiArt : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        public string Key;
        public Sprite Sprite;
    }

    [SerializeField] private BellyArt _items;
    [SerializeField] private List<Entry> _entries = new List<Entry>();

    private Dictionary<string, Sprite> _map;

    public BellyArt.ItemLayers Item(string itemId) => _items.Item(itemId);

    public Sprite Scene(string chapterId) => Get("scene_" + chapterId);

    // The Play page's full-screen picture (Menu/stage_{chapter}, the chapter picture outpainted to a portrait for the
    // slime skin's stage layout, 2026-12-15); the chapter picture when a chapter has none.
    public Sprite Stage(string chapterId) => Find("stage_" + chapterId) ?? Scene(chapterId);

    // A rune tier's stone (0-based tier; the files are 1-based) and a rune kind's glyph, laid over it (RuneIcon).
    public Sprite RuneStone(int tier) => Get("runestone_" + (tier + 1));
    public Sprite RuneGlyph(string runeId) => Get("rune_" + runeId);

    // A skill's icon on the skill tree (SkillDef.Id).
    public Sprite Skill(string skillId) => Get("skill_" + skillId);

    private Sprite Get(string key)
    {
        var s = Find(key);
        if (s == null) Debug.LogWarning("[UiArt] no sprite " + key);
        return s;
    }

    private Sprite Find(string key)
    {
        if (_map == null)
        {
            _map = new Dictionary<string, Sprite>(_entries.Count);
            foreach (var e in _entries) _map[e.Key] = e.Sprite;
        }
        return _map.TryGetValue(key, out var s) ? s : null;
    }

#if UNITY_EDITOR
    public void Fill(BellyArt items, List<Entry> entries)
    {
        _items = items;
        _entries = entries;
        _map = null;
    }
#endif
}
