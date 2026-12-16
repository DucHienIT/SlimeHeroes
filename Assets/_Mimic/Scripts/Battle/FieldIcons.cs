using System.Collections.Generic;
using UnityEngine;

// Item icons by definition, looked up in the IconCatalog once per item (the catalog keys are built strings).
public class FieldIcons
{
    // Emoji icons are baked at font size 108; a demo font size fs is a scale of fs / 108.
    public const float BakedFontSize = 108f;

    private readonly IconCatalog _catalog;
    private readonly Dictionary<ItemDef, Sprite> _items = new Dictionary<ItemDef, Sprite>(32);
    private readonly Dictionary<ItemDef, Sprite> _shots = new Dictionary<ItemDef, Sprite>(32);

    public FieldIcons(IconCatalog catalog, string bombKey, string coinKey)
    {
        _catalog = catalog;
        Bomb = catalog.Get(bombKey);
        Coin = catalog.Get(coinKey);
    }

    public Sprite Bomb { get; }
    public Sprite Coin { get; }

    // What a thrown item flies as: its own shot sprite when it has one (shot_<id>: the Bee Hive's bees), else its icon.
    public Sprite Shot(ItemDef d)
    {
        if (d == null) return null;
        if (_shots.TryGetValue(d, out var s)) return s;
        if (!_catalog.TryGet("shot_" + d.Id, out s)) s = Item(d);
        _shots[d] = s;
        return s;
    }

    public Sprite Item(ItemDef d)
    {
        if (d == null) return null;
        if (_items.TryGetValue(d, out var s)) return s;
        s = _catalog.Get("item", d.Id);
        _items[d] = s;
        return s;
    }

    public static float Scale(float fontSize) => fontSize / BakedFontSize;
}
