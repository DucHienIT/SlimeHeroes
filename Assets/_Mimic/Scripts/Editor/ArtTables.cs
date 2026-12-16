using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

// Tools > Mimic > Art Tables: the two sprite tables the views look art up in, refilled from the baked file
// names after a re-bake (tools/mimic/bake). They only list what is on disk; prefabs are not touched.
// Items come from Art/item_sprites.json, which the bake writes: the blocks and shape layers are shared by
// every item with the same shape (each turned its own way), so a file name alone does not say which item
// uses it.
//   Refresh Belly Art: BellyArt.asset (per item: item_{id}_art, block_{tile}_{fp}, shape_{fp}[_ring|_glow|
//                      _stone] and their turn; Fx/Tele/tele_{id}_*, Mimic/stage_bg_{theme}, Icons/)
//   Refresh UiArt:     UiArt.asset (BellyArt for the items, chapter pictures menu_{chapter}, Runes/ stones and glyphs,
//                      Skills/ icons)
public static class ArtTables
{
    private const string Art = "Assets/_Mimic/Art/";
    private const string ItemSpritesFile = Art + "item_sprites.json";
    private const string BellyArtPath = "Assets/_Mimic/Prefabs/Belly/BellyArt.asset";
    private const string UiArtPath = "Assets/_Mimic/Prefabs/UI/UiArt.asset";

    // The stage and carpet of each chapter theme (Mimic/stage_bg_{theme}, carpet_{theme}; the bake makes them from
    // THEMES, port_config.js adds the port's).
    private static readonly string[] Themes = { "dungeon", "mine", "tomb", "lair", "glacier", "swamp", "forest", "graveyard", "castle" };

    // JsonUtility DTOs for item_sprites.json: file names under Items/; turn = clockwise quarter turns that put
    // the block and shape sprites on the item's rotation 0
    [System.Serializable]
    private class ItemSprites
    {
        public string id = "";
        public string art = "";
        public string block = "";
        public string shape = "";
        public int turn = 0;
    }

    [System.Serializable]
    private class ItemSpriteList
    {
        public ItemSprites[] items = null;
    }

    private static ItemSprites[] ItemSpriteTable()
    {
        if (!File.Exists(ItemSpritesFile))
        {
            Debug.LogError("[ArtTables] missing " + ItemSpritesFile + " (run node tools/mimic/bake/bake.js items)");
            return new ItemSprites[0];
        }
        return JsonUtility.FromJson<ItemSpriteList>(File.ReadAllText(ItemSpritesFile)).items;
    }

    [MenuItem("Tools/Mimic/Art Tables/Refresh Belly Art")]
    public static void RefreshBellyArt()
    {
        var art = AssetDatabase.LoadAssetAtPath<BellyArt>(BellyArtPath);
        if (art == null)
        {
            art = ScriptableObject.CreateInstance<BellyArt>();
            AssetDatabase.CreateAsset(art, BellyArtPath);
        }
        art.Fill(Items(), Teles(), Stages());
        EditorUtility.SetDirty(art);
        AssetDatabase.SaveAssets();
        Debug.Log("[ArtTables] " + BellyArtPath + " filled");
    }

    private static List<BellyArt.ItemLayers> Items()
    {
        var list = new List<BellyArt.ItemLayers>();
        foreach (var i in ItemSpriteTable())
        {
            string shape = "Items/" + i.shape;
            list.Add(new BellyArt.ItemLayers
            {
                Id = i.id,
                Picture = Sprite("Items/" + i.art),
                // The ultimate evolution's own picture: optional (none = the item's picture at every star).
                PictureMax = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "Items/Max/item_" + i.id + "_max_art.png"),
                Turn = i.turn,
                Block = Sprite("Items/" + i.block),
                Shape = Sprite(shape),
                Ring = Sprite(shape + "_ring"),
                Glow = Sprite(shape + "_glow"),
                Stone = Sprite(shape + "_stone"),
                // Optional: a shape with no coat of its own wears the stone (ItemLayers.Coat).
                Ice = AssetDatabase.LoadAssetAtPath<Sprite>(Art + shape + "_ice.png"),
                Mud = AssetDatabase.LoadAssetAtPath<Sprite>(Art + shape + "_mud.png"),
                Vine = AssetDatabase.LoadAssetAtPath<Sprite>(Art + shape + "_vine.png"),
                Blood = AssetDatabase.LoadAssetAtPath<Sprite>(Art + shape + "_blood.png"),
            });
        }
        list.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
        return list;
    }

    private static List<BellyArt.TeleLayers> Teles()
    {
        var ids = new SortedSet<string>();
        var rx = new Regex(@"^tele_(.+)_rune\.png$");
        foreach (var f in Directory.GetFiles(Art + "Fx/Tele", "tele_*_rune.png"))
        {
            var m = rx.Match(Path.GetFileName(f));
            if (m.Success) ids.Add(m.Groups[1].Value);
        }
        var list = new List<BellyArt.TeleLayers>();
        var rect = new Regex(@"_(\d+)x(\d+)_fill\.png$");
        foreach (var id in ids)
        {
            string b = "Fx/Tele/tele_" + id;
            var l = new BellyArt.TeleLayers
            {
                Id = id,
                Icon = Sprite("Icons/tele_" + id),
                CellFill = Sprite(b + "_cell_fill"),
                CellBorder = Sprite(b + "_cell_border"),
                Rune = Sprite(b + "_rune"),
            };
            foreach (var f in Directory.GetFiles(Art + "Fx/Tele", "tele_" + id + "_*x*_fill.png"))
            {
                var m = rect.Match(Path.GetFileName(f));
                if (!m.Success) continue;
                int w = int.Parse(m.Groups[1].Value), h = int.Parse(m.Groups[2].Value);
                l.Rects.Add(new BellyArt.TeleRect
                {
                    W = w, H = h,
                    Fill = Sprite(b + "_" + w + "x" + h + "_fill"),
                    Border = Sprite(b + "_" + w + "x" + h + "_border"),
                });
            }
            list.Add(l);
        }
        return list;
    }

    private static List<BellyArt.ThemeStage> Stages()
    {
        var list = new List<BellyArt.ThemeStage>();
        foreach (var t in Themes) list.Add(new BellyArt.ThemeStage { Theme = t, Sprite = Sprite("Mimic/stage_bg_" + t), Carpet = Sprite("Mimic/carpet_" + t) });
        return list;
    }

    private static Sprite Sprite(string path)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(Art + path + ".png");
        if (s == null) Debug.LogError("[ArtTables] missing sprite " + path);
        return s;
    }

    [MenuItem("Tools/Mimic/Art Tables/Refresh UiArt")]
    public static void RefreshUiArt()
    {
        var art = AssetDatabase.LoadAssetAtPath<UiArt>(UiArtPath);
        if (art == null)
        {
            art = ScriptableObject.CreateInstance<UiArt>();
            AssetDatabase.CreateAsset(art, UiArtPath);
        }
        var items = AssetDatabase.LoadAssetAtPath<BellyArt>(BellyArtPath);
        if (items == null) Debug.LogError("[ArtTables] missing " + BellyArtPath + " (run Refresh Belly Art first)");
        var entries = new List<UiArt.Entry>();
        var scene = new Regex(@"^menu_([a-z0-9]+)$");
        var stage = new Regex(@"^stage_([a-z0-9]+)$");
        foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { Art + "Menu" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string file = Path.GetFileNameWithoutExtension(path);
            var m = scene.Match(file);
            if (m.Success && m.Groups[1].Value != "jaws") entries.Add(new UiArt.Entry { Key = "scene_" + m.Groups[1].Value, Sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path) });
            var st = stage.Match(file);
            if (st.Success) entries.Add(new UiArt.Entry { Key = "stage_" + st.Groups[1].Value, Sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path) });
        }
        // The rune stones (runestone_{tier}, 1-based) and glyphs (rune_{id}), and the skill tree's icons (skill_{id}),
        // under their own names.
        foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { Art + "Runes", Art + "Skills" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            entries.Add(new UiArt.Entry { Key = Path.GetFileNameWithoutExtension(path), Sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path) });
        }
        entries.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
        art.Fill(items, entries);
        EditorUtility.SetDirty(art);
        AssetDatabase.SaveAssets();
        Debug.Log("[ArtTables] UiArt: items from " + BellyArtPath + ", " + entries.Count + " chapter pictures, rune and skill sprites");
    }
}
