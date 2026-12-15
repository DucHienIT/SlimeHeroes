using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Everything the Mimic Designer reads or writes: the database's own tables (found through MimicDatabase, so the
// tool edits what the game reads), the palette, icon and belly art tables (read only), and every place that names
// an item by id. Lookups are rebuilt by Refresh(); nothing here is cached across a domain reload.
public class DesignData
{
    private const string DataDir = "Assets/_Mimic/Data/";
    private const string BellyArtPath = "Assets/_Mimic/Prefabs/Belly/BellyArt.asset";
    private const string ItemSpritesFile = "Assets/_Mimic/Art/item_sprites.json";
    private const string ItemArtDir = "Assets/_Mimic/Art/Items/";

    // Item ids the code itself names; the reason is shown in the Check tab.
    public static readonly Dictionary<string, string> CodeIds = new Dictionary<string, string>
    {
        { "fang", "the Shark mutation and the bestiary notes (ItemFiring, FoeNotes)" },
        { "bomb", "the blast look of every lobbed bomb (ProjectileManager, DamageSystem)" },
    };

    public MimicDatabase Db { get; private set; }
    public ItemTableAsset Table { get; private set; }
    public RulesAsset RulesAsset { get; private set; }
    public EnemyTableAsset Enemies { get; private set; }
    public MutationTableAsset MutationTable { get; private set; }
    public TalentTableAsset TalentTable { get; private set; }
    public MimicPalette Palette { get; private set; }
    public IconCatalog Icons { get; private set; }
    public BellyArt Belly { get; private set; }
    public readonly List<ChapterDef> Chapters = new List<ChapterDef>();
    // The authored chapter assets (a chapter may hold its own start kit, ChapterDef.OwnKit).
    public readonly List<ChapterAsset> ChapterAssets = new List<ChapterAsset>();

    public List<ItemDef> Items => Table.Items;
    public List<MutationDef> Mutations => MutationTable.Mutations;
    public List<TalentDef> Talents => TalentTable.Talents;
    public List<string> DrawPath => TalentTable.DrawPath;
    public Rules Rules => RulesAsset.Rules;
    public string Problem { get; private set; }

    private readonly Dictionary<string, Sprite> _icons = new Dictionary<string, Sprite>();
    private readonly Dictionary<string, Sprite> _pictures = new Dictionary<string, Sprite>();
    private readonly Dictionary<string, string> _artShape = new Dictionary<string, string>();
    private readonly Dictionary<string, string> _artBlock = new Dictionary<string, string>();

    [System.Serializable]
    private class ItemSprites
    {
        public string id = "";
        public string block = "";
        public string shape = "";
    }

    [System.Serializable]
    private class ItemSpriteList
    {
        public ItemSprites[] items = null;
    }

    public bool Load()
    {
        Problem = null;
        Db = AssetDatabase.LoadAssetAtPath<MimicDatabase>(DataDir + "MimicDatabase.asset");
        if (Db == null) { Problem = "No " + DataDir + "MimicDatabase.asset."; return false; }
        var so = new SerializedObject(Db);
        Table = so.FindProperty("_items").objectReferenceValue as ItemTableAsset;
        RulesAsset = so.FindProperty("_rules").objectReferenceValue as RulesAsset;
        Enemies = so.FindProperty("_enemies").objectReferenceValue as EnemyTableAsset;
        MutationTable = so.FindProperty("_mutations").objectReferenceValue as MutationTableAsset;
        TalentTable = so.FindProperty("_talents").objectReferenceValue as TalentTableAsset;
        Chapters.Clear();
        ChapterAssets.Clear();
        var ch = so.FindProperty("_chapters");
        for (int i = 0; i < ch.arraySize; i++)
            if (ch.GetArrayElementAtIndex(i).objectReferenceValue is ChapterAsset c)
            {
                Chapters.Add(c.Chapter);
                ChapterAssets.Add(c);
            }
        Palette = AssetDatabase.LoadAssetAtPath<MimicPalette>(DataDir + "MimicPalette.asset");
        Icons = AssetDatabase.LoadAssetAtPath<IconCatalog>(DataDir + "IconCatalog.asset");
        Belly = AssetDatabase.LoadAssetAtPath<BellyArt>(BellyArtPath);
        if (Table == null || RulesAsset == null || Enemies == null || MutationTable == null || TalentTable == null)
        {
            Problem = "MimicDatabase is not wired to its item, rules, enemy, mutation and talent tables.";
            return false;
        }
        Refresh();
        return true;
    }

    // Rebuilds the art lookups (after a bake, Build Catalogs or Refresh Belly Art).
    public void Refresh()
    {
        _icons.Clear();
        if (Icons != null)
        {
            var e = new SerializedObject(Icons).FindProperty("_entries");
            for (int i = 0; i < e.arraySize; i++)
            {
                var row = e.GetArrayElementAtIndex(i);
                _icons[row.FindPropertyRelative("Key").stringValue] = row.FindPropertyRelative("Sprite").objectReferenceValue as Sprite;
            }
        }
        _pictures.Clear();
        if (Belly != null)
        {
            var e = new SerializedObject(Belly).FindProperty("_items");
            for (int i = 0; i < e.arraySize; i++)
            {
                var row = e.GetArrayElementAtIndex(i);
                _pictures[row.FindPropertyRelative("Id").stringValue] = row.FindPropertyRelative("Picture").objectReferenceValue as Sprite;
            }
        }
        _artShape.Clear();
        _artBlock.Clear();
        if (File.Exists(ItemSpritesFile))
        {
            var list = JsonUtility.FromJson<ItemSpriteList>(File.ReadAllText(ItemSpritesFile));
            if (list?.items != null)
                foreach (var i in list.items)
                {
                    _artShape[i.id] = i.shape;
                    _artBlock[i.id] = i.block;
                }
        }
    }

    // IconCatalog key "{kind}_{id}": item, mut, talent ...
    public Sprite IconOf(string kind, string id) => _icons.TryGetValue(kind + "_" + id, out var s) ? s : null;
    public Sprite Icon(string itemId) => IconOf("item", itemId);
    public bool HasBellyArt(string id) => _pictures.TryGetValue(id, out var s) && s != null;
    public Sprite Picture(string id) => _pictures.TryGetValue(id, out var s) ? s : null;

    // The shape layer the bake made this item's belly art for ("shape_2x2_0111"), null if it was never baked.
    public string ArtShape(string id) => _artShape.TryGetValue(id, out var s) ? s : null;

    public static bool ShapeLayersExist(string footprint) => File.Exists(ItemArtDir + "shape_" + footprint + ".png");

    public int IndexOf(string id)
    {
        for (int i = 0; i < Items.Count; i++) if (Items[i].Id == id) return i;
        return -1;
    }

    public int MutationIndex(string id)
    {
        for (int i = 0; i < Mutations.Count; i++) if (Mutations[i].Id == id) return i;
        return -1;
    }

    public int TalentIndex(string id)
    {
        for (int i = 0; i < Talents.Count; i++) if (Talents[i].Id == id) return i;
        return -1;
    }

    public string ChapterLabel(int index) =>
        index >= 0 && index < Chapters.Count ? (index + 1) + " " + Chapters[index].Name : "Chapter " + (index + 1);

    public string[] ChapterLabels()
    {
        var labels = new string[Mathf.Max(1, Chapters.Count)];
        for (int i = 0; i < labels.Length; i++) labels[i] = ChapterLabel(i);
        return labels;
    }

    // ---- palette ---------------------------------------------------------------------------------------------

    // An item's colour is the game's: its type's (the first tag, ItemDef.Type), the colour of its belly block and info card.
    public Color ItemColor(string id)
    {
        int i = IndexOf(id);
        return i >= 0 ? TypeColor(Items[i].Type) : Color.white;
    }

    public Color TypeColor(ItemTags type) => Palette != null ? Palette.ItemType(type) : Color.white;

    // The type whose colour the item's belly block is baked in ("block_ranged_1x2_11": Ranged; "tan": None), false if it
    // was never baked. It goes stale when the first tag changes here alone (see ItemChecks).
    public bool BakedType(string id, out ItemTags type)
    {
        type = ItemTags.None;
        if (!_artBlock.TryGetValue(id, out var block) || string.IsNullOrEmpty(block)) return false;
        var parts = block.Split('_');
        return parts.Length > 1 && (parts[1] == "tan" || System.Enum.TryParse(parts[1], true, out type));
    }

    public Color GradeColor(TalentGrade g) => Palette != null ? Palette.Grade(g) : Color.white;

    // ---- item references --------------------------------------------------------------------------------------

    public List<EnemyDef> DroppedBy(string id)
    {
        var list = new List<EnemyDef>();
        foreach (var e in Enemies.Enemies) if (e.Loot.Contains(id)) list.Add(e);
        return list;
    }

    public int StarterCount(string id)
    {
        int n = 0;
        foreach (var s in Rules.Mimic.Starter) if (s.Id == id) n++;
        foreach (var s in Rules.Mimic.StarterTray) if (s == id) n++;
        foreach (var c in Chapters)
        {
            if (!c.OwnKit) continue;
            foreach (var s in c.Starter) if (s.Id == id) n++;
            foreach (var s in c.StarterTray) if (s == id) n++;
        }
        return n;
    }

    // Every place outside the item table that names this id, one line each.
    public List<string> References(string id)
    {
        var list = new List<string>();
        foreach (var e in DroppedBy(id)) list.Add("dropped by " + e.Name + " (" + e.Id + ")");
        foreach (var s in Rules.Mimic.Starter) if (s.Id == id) list.Add("starts in the belly at " + s.X + "," + s.Y);
        foreach (var s in Rules.Mimic.StarterTray) if (s == id) list.Add("starts in the tray");
        foreach (var c in Chapters)
        {
            if (!c.OwnKit) continue;
            foreach (var s in c.Starter) if (s.Id == id) list.Add("starts in " + c.Name + "'s belly at " + s.X + "," + s.Y);
            foreach (var s in c.StarterTray) if (s == id) list.Add("starts in " + c.Name + "'s tray");
        }
        foreach (var c in Chapters)
            for (int r = 0; c.Gifts != null && r < c.Gifts.Count; r++)
                if (c.Gifts[r] == id) list.Add("the gift of " + c.Name + " " + MimicDatabase.Roman(r + 1));
        if (CodeIds.TryGetValue(id, out var why)) list.Add("named in code: " + why);
        return list;
    }

    // Record every asset an id change or a delete touches, so one Ctrl+Z puts them all back.
    public void RecordAll(string what)
    {
        var touched = new List<Object> { Table, Enemies, RulesAsset };
        touched.AddRange(ChapterAssets);
        Undo.RecordObjects(touched.ToArray(), what);
    }

    public void DirtyAll()
    {
        EditorUtility.SetDirty(Table);
        EditorUtility.SetDirty(Enemies);
        EditorUtility.SetDirty(RulesAsset);
        foreach (var c in ChapterAssets) EditorUtility.SetDirty(c);
        Reindex();
    }

    // The data references follow a renamed id. Art is named by file (item_{id}.png, item_{id}_art.png), so it does not.
    public void Rename(string from, string to)
    {
        RecordAll("Rename item " + from);
        foreach (var d in Items) if (d.Id == from) d.Id = to;
        foreach (var e in Enemies.Enemies)
            for (int i = 0; i < e.Loot.Count; i++) if (e.Loot[i] == from) e.Loot[i] = to;
        foreach (var s in Rules.Mimic.Starter) if (s.Id == from) s.Id = to;
        var tray = Rules.Mimic.StarterTray;
        for (int i = 0; i < tray.Count; i++) if (tray[i] == from) tray[i] = to;
        foreach (var c in Chapters)
        {
            foreach (var s in c.Starter) if (s.Id == from) s.Id = to;
            for (int i = 0; i < c.StarterTray.Count; i++) if (c.StarterTray[i] == from) c.StarterTray[i] = to;
            for (int i = 0; c.Gifts != null && i < c.Gifts.Count; i++) if (c.Gifts[i] == from) c.Gifts[i] = to;
        }
        DirtyAll();
    }

    // Removes the row and every data reference to it (loot tables, starters, chapter gifts). Art stays.
    public void Delete(int index)
    {
        string id = Items[index].Id;
        RecordAll("Delete item " + id);
        Items.RemoveAt(index);
        foreach (var e in Enemies.Enemies) e.Loot.RemoveAll(x => x == id);
        Rules.Mimic.Starter.RemoveAll(s => s.Id == id);
        Rules.Mimic.StarterTray.RemoveAll(s => s == id);
        foreach (var c in Chapters)
        {
            c.Starter.RemoveAll(s => s.Id == id);
            c.StarterTray.RemoveAll(s => s == id);
            // A round keeps its place in the list: nothing given that round.
            for (int i = 0; c.Gifts != null && i < c.Gifts.Count; i++) if (c.Gifts[i] == id) c.Gifts[i] = "";
        }
        DirtyAll();
    }

    // A running game holds the asset's own lists, so a field edit is live; an added or renamed row needs the id map
    // rebuilt (GameData.Index) before the game can look it up.
    public void Reindex()
    {
        if (!Application.isPlaying) return;
        var game = Object.FindFirstObjectByType<MimicGameManager>();
        if (game != null && game.Data != null) game.Data.Index();
    }

    private IEnumerable<Object> Saved
    {
        get
        {
            yield return Table;
            yield return Enemies;
            yield return RulesAsset;
            yield return MutationTable;
            yield return TalentTable;
            foreach (var c in ChapterAssets) yield return c;
        }
    }

    public void SaveAll()
    {
        foreach (var o in Saved)
            if (o != null) AssetDatabase.SaveAssetIfDirty(o);
    }

    public bool AnyDirty()
    {
        foreach (var o in Saved)
            if (o != null && EditorUtility.IsDirty(o)) return true;
        return false;
    }
}
