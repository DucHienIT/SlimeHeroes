using System;
using System.Collections.Generic;
using UnityEngine;

// Every colour the views pick between: the sim's Tint roles, toast colours, the item types, and per-foe /
// per-hex colours from the demo's config. Built by Tools > Mimic > Build Catalogs; tune here.
[CreateAssetMenu(menuName = "Mimic/Palette", fileName = "MimicPalette")]
public class MimicPalette : ScriptableObject
{
    [Serializable]
    public struct IdColor
    {
        public string Id;
        public Color Color;
    }

    // Indexed by Tint.
    [SerializeField] private Color[] _tints;
    // Indexed by ToastKind.
    [SerializeField] private Color[] _toasts;
    // In ItemTags order (None, Warrior, Ranger, Mage, Guardian, Healer, Treasure): a role's colour (MimicCatalogBuilder.TypeHex),
    // the colour of its belly blocks (Art/Items/block_<type>_*, tools/mimic/items_art/blocks.py). The info card is drawn
    // in the item's, and shows its type pill in it.
    [SerializeField] private Color[] _itemTypes;
    // In the same order: the type's colour for an item's damage numbers over the field (Tint.ItemType; the user's call,
    // 2026-12-16), lighter than its blocks so it reads over the floor and the foes (Treasure's brown turns gold).
    [SerializeField] private Color[] _itemTypeTexts;
    [SerializeField] private List<IdColor> _enemyBodies = new List<IdColor>();
    [SerializeField] private List<IdColor> _enemyTrims = new List<IdColor>();
    [SerializeField] private List<IdColor> _hexes = new List<IdColor>();
    // A rune tier's glow, Tier 1 first: the glyph's tint on its stone (RuneIcon) and the tier's name in the rune popup.
    [SerializeField] private Color[] _runeTiers;

    private Dictionary<string, Color> _bodyMap;
    private Dictionary<string, Color> _trimMap;
    private Dictionary<string, Color> _hexMap;

    // A tag pill's name is dark on a pill lighter than this (relative luminance: Ranger), else light.
    public const float DarkTextAbove = 0.35f;

    // Relative luminance (sRGB colour, linear weights).
    public static float Luminance(Color c)
    {
        var lin = c.linear;
        return 0.2126f * lin.r + 0.7152f * lin.g + 0.0722f * lin.b;
    }

    public Color Tint(Tint t) => (int)t < _tints.Length ? _tints[(int)t] : Color.white;
    public Color Toast(ToastKind k) => (int)k < _toasts.Length ? _toasts[(int)k] : Color.white;

    // type: one tag (ItemDef.Type, or any single tag for its tag pill), or None.
    public Color ItemType(ItemTags type)
    {
        int i = TypeIndex(type);
        return i < _itemTypes.Length ? _itemTypes[i] : Color.white;
    }
    public Color ItemTypeText(ItemTags type)
    {
        int i = TypeIndex(type);
        return _itemTypeTexts != null && i < _itemTypeTexts.Length ? _itemTypeTexts[i] : Color.white;
    }
    public Color EnemyBody(string id) => Lookup(ref _bodyMap, _enemyBodies, id);
    public Color EnemyTrim(string id) => Lookup(ref _trimMap, _enemyTrims, id);
    public Color Hex(string id) => Lookup(ref _hexMap, _hexes, id);
    public Color RuneTier(int tier) =>
        _runeTiers != null && _runeTiers.Length > 0 ? _runeTiers[Mathf.Clamp(tier, 0, _runeTiers.Length - 1)] : Color.white;

    // The colour an FxEvent asks for: Tint.EnemyBody / Tint.Tele / Tint.ItemType resolve through the event's subject.
    public Color Resolve(in FxEvent e, IReadOnlyList<TeleDef> tele)
    {
        if (e.Tint == global::Tint.EnemyBody && e.EnemyDef != null) return EnemyBody(e.EnemyDef.Id);
        if (e.Tint == global::Tint.ItemType && e.ItemDef != null) return ItemTypeText(e.ItemDef.Type);
        if (e.Tint == global::Tint.Tele && e.TintIndex >= 0 && e.TintIndex < tele.Count) return Hex(tele[e.TintIndex].Id);
        return Tint(e.Tint);
    }

    // None 0, then a tag's bit + 1: the tag's place in ItemTags.
    private static int TypeIndex(ItemTags type)
    {
        int bits = (int)type, i = 0;
        while (bits != 0)
        {
            i++;
            bits >>= 1;
        }
        return i;
    }

    private static Color Lookup(ref Dictionary<string, Color> map, List<IdColor> rows, string id)
    {
        if (map == null)
        {
            map = new Dictionary<string, Color>(rows.Count);
            foreach (var r in rows) map[r.Id] = r.Color;
        }
        return map.TryGetValue(id, out var c) ? c : Color.white;
    }

#if UNITY_EDITOR
    // The per-foe and per-hex rows as the asset holds them (Build Catalogs keeps them, see MimicCatalogBuilder).
    public IReadOnlyList<IdColor> EnemyBodyRows => _enemyBodies;
    public IReadOnlyList<IdColor> EnemyTrimRows => _enemyTrims;
    public IReadOnlyList<IdColor> HexRows => _hexes;

    public void Fill(Color[] tints, Color[] toasts, Color[] itemTypes, Color[] itemTypeTexts, List<IdColor> bodies, List<IdColor> trims,
        List<IdColor> hexes)
    {
        _tints = tints; _toasts = toasts; _itemTypes = itemTypes; _itemTypeTexts = itemTypeTexts;
        _enemyBodies = bodies; _enemyTrims = trims; _hexes = hexes;
        _bodyMap = _trimMap = _hexMap = null;
    }
#endif
}
