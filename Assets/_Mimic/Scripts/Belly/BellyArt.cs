using System;
using System.Collections.Generic;
using UnityEngine;

// Every baked sprite the belly picks per item, hex kind or chapter theme. Filled by
// Tools > Mimic > Art Tables > Refresh Belly Art from Art/Items, Art/Fx/Tele, Art/Mimic and Art/Icons.
[CreateAssetMenu(menuName = "Mimic/Belly Art", fileName = "BellyArt")]
public class BellyArt : ScriptableObject
{
    [Serializable]
    public class ItemLayers
    {
        public string Id;
        // Every sprite has its pivot on the centre of its cell box and is turned with the item.
        // The item's picture over its rotation-0 shape: turned Rot quarter turns clockwise.
        public Sprite Picture;
        // Its top star's picture (Art/Items/Max, the ultimate evolution), the same canvas as Picture; none = Picture.
        public Sprite PictureMax;
        // Its shape's block (in its tile colour) and shape layers, shared by every item with that shape and
        // baked in the shape's canonical turn: turned Turn + Rot quarter turns clockwise.
        public int Turn;
        public Sprite Block;
        public Sprite Shape;
        public Sprite Ring;
        public Sprite Glow;
        public Sprite Stone;
        // The other coats a stun can put on (HexLook): ice, mud, roots and blood, baked per shape like Stone (bake job
        // `coats`). None = Stone.
        public Sprite Ice;
        public Sprite Mud;
        public Sprite Vine;
        public Sprite Blood;

        public Sprite PictureAt(int star, int maxStar) => star >= maxStar && PictureMax != null ? PictureMax : Picture;

        public Sprite Coat(HexLook look)
        {
            var s = look == HexLook.Ice ? Ice : look == HexLook.Mud ? Mud : look == HexLook.Vine ? Vine
                : look == HexLook.Blood ? Blood : null;
            return s != null ? s : Stone;
        }

        public static Quaternion Quarter(int turns) => Quaternion.Euler(0f, 0f, -90f * (turns & 3));
    }

    [Serializable]
    public class TeleRect
    {
        public int W;
        public int H;
        public Sprite Fill;
        public Sprite Border;
    }

    [Serializable]
    public class TeleLayers
    {
        public string Id;
        public Sprite Icon;
        public Sprite CellFill;
        public Sprite CellBorder;
        public Sprite Rune;
        // Whole-block sprites for the rectangles the foes' skills cast; anything else is drawn cell by cell.
        public List<TeleRect> Rects = new List<TeleRect>();

        public TeleRect Rect(int w, int h)
        {
            foreach (var r in Rects) if (r.W == w && r.H == h) return r;
            return null;
        }
    }

    [Serializable]
    public struct ThemeStage
    {
        public string Theme;
        public Sprite Sprite;
        // The red carpet under the chest, cut from the same stage: the chest's, so it follows the belly as drawn.
        public Sprite Carpet;
    }

    [SerializeField] private List<ItemLayers> _items = new List<ItemLayers>();
    [SerializeField] private List<TeleLayers> _teles = new List<TeleLayers>();
    [SerializeField] private List<ThemeStage> _stages = new List<ThemeStage>();

    private Dictionary<string, ItemLayers> _itemMap;
    private Dictionary<string, TeleLayers> _teleMap;

    public ItemLayers Item(string id)
    {
        if (_itemMap == null)
        {
            _itemMap = new Dictionary<string, ItemLayers>(_items.Count);
            foreach (var i in _items) _itemMap[i.Id] = i;
        }
        if (_itemMap.TryGetValue(id, out var l)) return l;
        Debug.LogError("[BellyArt] no sprites for item " + id);
        return null;
    }

    public TeleLayers Tele(string id)
    {
        if (_teleMap == null)
        {
            _teleMap = new Dictionary<string, TeleLayers>(_teles.Count);
            foreach (var t in _teles) _teleMap[t.Id] = t;
        }
        if (_teleMap.TryGetValue(id, out var l)) return l;
        Debug.LogError("[BellyArt] no sprites for hex " + id);
        return null;
    }

    public Sprite Stage(string theme) => StageOf(theme).Sprite;

    public Sprite Carpet(string theme) => StageOf(theme).Carpet;

    private ThemeStage StageOf(string theme)
    {
        foreach (var s in _stages) if (s.Theme == theme) return s;
        return _stages.Count > 0 ? _stages[0] : default;
    }

#if UNITY_EDITOR
    public void Fill(List<ItemLayers> items, List<TeleLayers> teles, List<ThemeStage> stages)
    {
        _items = items;
        _teles = teles;
        _stages = stages;
        _itemMap = null;
        _teleMap = null;
    }
#endif
}
