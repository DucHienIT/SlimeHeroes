using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

// Tools > Mimic > Build Catalogs: fills MimicPalette (the hex values the demo wrote inline for each Tint and the item
// hues below; the per-foe and per-hex colours already on it are kept, config.json "visual" only adds missing ids) and
// IconCatalog (from Art/Icons file names,
// plus the UI icons taken from the GUI Pro-FantasyHero pack, PackIcons, or their slime-skin twins, SkinOr).
// This tool is where those colours are authored; after it runs, tune them on the assets.
public static class MimicCatalogBuilder
{
    private const string DataDir = "Assets/_Mimic/Data/";
    private const string IconDir = "Assets/_Mimic/Art/Icons";
    private const string PackDir = "Assets/Layer Lab/GUI Pro-FantasyHero/ResourcesData/Sptites/";
    private const string SkinDir = "Assets/_Mimic/Art/Ui/Skin/";

    // The "Slime jelly" skin's twin of a pack sprite when it has one (tools/mimic/skin/build_skin.py, out_name:
    // skin_<name>, _<size> for the pack's 64 / 256 / 512 copies), else the pack sprite.
    private static string SkinOr(string packRel)
    {
        string folder = Path.GetFileName(Path.GetDirectoryName(packRel));
        string suffix = folder == "64" || folder == "256" || folder == "512" ? "_" + folder : "";
        string skin = SkinDir + "skin_" + Path.GetFileNameWithoutExtension(packRel) + suffix + ".png";
        return File.Exists(skin) ? skin : PackDir + packRel;
    }

    // UI icons drawn from the pack instead of the baked emoji (see docs/Mimic/ui.md, "Look").
    // A key here wins over a file of the same name in Art/Icons.
    private static readonly Dictionary<string, string> PackIcons = new Dictionary<string, string>
    {
        { "ui_arrow_right", "Demo/Demo_IconMisc/Icon_Arrow_04.png" },
        { "ui_bomb", "Components/Icon_ItemIcons/128/ItemIcon_Bomb.png" },
        { "ui_boss", "Components/Icon_ItemIcons/128/ItemIcon_Skull_Boss.png" },
        { "ui_check", "Demo/Demo_IconMisc/Icon_Check_01.png" },
        { "ui_chest", "Components/Icon_ItemIcons/128/ItemIcon_Chest_Wood.png" },
        { "ui_coin", "Components/Icon_ItemIcons/128/ItemIcon_Coin_Gold.png" },
        { "ui_cross", "Demo/Demo_IconMisc/Icon_Close_02.png" },
        { "ui_crown", "Components/Icon_ItemIcons/128/ItemIcon_Crown_2.png" },
        { "ui_diamond", "Components/UI_Etc/Grade_Gem_Purple.png" },
        { "ui_eaten", "Components/Icon_ItemIcons/128/ItemIcon_Meat.png" },
        { "ui_evolve", "Components/Icon_PictoIcons/128/PictoIcon_Upgrade.Png" },
        { "ui_gear", "Demo/Demo_IconMisc/Icon_Setting.png" },
        { "ui_gift", "Components/Icon_ItemIcons/128/ItemIcon_Gift_Yellow.png" },
        { "ui_heart", "Components/Icon_ItemIcons/128/ItemIcon_Skill_Health.png" },
        { "ui_help", "Demo/Demo_IconMisc/Icon_help.png" },
        { "ui_home", "Demo/Demo_IconMisc/Icon_Home.png" },
        { "ui_level", "Components/Icon_ItemIcons/128/ItemIcon_Badge_Token_Crown.png" },
        { "ui_lock", "Demo/Demo_IconMisc/Icon_Lock_02.png" },
        { "ui_map", "Components/Icon_ItemIcons/128/ItemIcon_Map.png" },
        { "ui_mute", "Components/Icon_PictoIcons/128/PictoIcon_Sound_Mute.Png" },
        { "ui_nightmare", "Components/Icon_ItemIcons/128/ItemIcon_Skull_Boss_Red.png" },
        { "ui_note", "Components/Icon_PictoIcons/128/PictoIcon_Music.Png" },
        { "ui_play", "Demo/Demo_IconMisc/Icon_Arrow_03_Next.png" },
        { "ui_shield", "Components/Icon_ItemIcons/128/ItemIcon_Skill_Defense.png" },
        { "ui_sound", "Components/Icon_PictoIcons/128/PictoIcon_Sound.Png" },
        { "ui_star", "Components/UI_Etc/Grade_Star.png" },
        { "ui_tab_foe", "Components/Icon_ItemIcons/128/ItemIcon_Skull_Boss.png" },
        { "ui_tab_items", "Components/Icon_ItemIcons/128/ItemIcon_Bag.png" },
        { "ui_tab_play", "Components/Icon_ItemIcons/128/ItemIcon_Battle.png" },
        { "ui_tab_quest", "Components/Icon_ItemIcons/128/ItemIcon_Scroll.png" },
        { "ui_tab_talent", "Components/Icon_ItemIcons/128/ItemIcon_Card_2_Purple.png" },
        { "ui_timer", "Components/Icon_ItemIcons/128/ItemIcon_Timer_Gold.png" },
        { "ui_trash", "Demo/Demo_IconMisc/Icon_Trash.png" },
        { "ui_trophy", "Components/Icon_ItemIcons/128/ItemIcon_Trophy.png" },
        { "ui_undo", "Demo/Demo_IconMisc/Icon_Back.png" },
    };

    // The demo's inline colour for each Tint, in Tint order (combat.js / game.js call sites).
    private static readonly string[] TintHex =
    {
        "#ffffff", "#99ffff", "#ffe9b0", "#bbffff", "#ff4a4a", "#ff5a5a", "#ff5a5a", "#e8e0cc", "#c8ffd8",
        "#ffffff", "#ffcf4a", "#99ff66", "#ff8a3a", "#9be86a", "#b6f07a", "#77ff77", "#66ff66", "#99ccff", "#ff7aa0",
        "#ffa040", "#ffb35a", "#fff27a", "#aaaaaa", "#c9a6ff", "#e0b070", "#8a6a3a", "#ff5a3a", "#ffe08a", "#ffe680", "#ffffff", "#ffd84a",
        "#cccccc", "#ff8888",
    };

    // The demo's toast colour for each ToastKind, in ToastKind order.
    private static readonly string[] ToastHex =
    {
        "#ffe08a", "#ffe08a", "#ffe08a", "#ffe08a", "#b6f07a", "#9fffe0", "#ff8a6a", "#ff8a8a",
        "#c8ffb0", "#ffe08a", "#ffb36b", "#ffcf6b", "#ffcf6b", "#b6f07a", "#99ff99", "#cccccc", "#ffcf4a", "#b6f07a",
    };

    // Talent card frames, in TalentGrade order (not in the demo: the old menu's card grades, in the
    // GUI Pro-FantasyHero rarity colours).
    private static readonly string[] GradeHex = { "#8f86b3", "#3e8bff", "#b65cff" };

    // Item type colours, in ItemTags order (None, Melee, Ranged, Magic, Defense, Boost, Explosion, Heal, Holy,
    // Resource): the GD's tag sheet's hues (2026-11-06), softened at the user's call (Ranged back to the old green; None
    // keeps the old tan; Melee royal blue since 2026-11-09, brown-red before; Defense teal since 2026-11-11, periwinkle
    // before; Boost pink since 2026-11-12, yellow before: it hid the star row; Resource leather brown, 2026-11-19, not
    // gold for the same reason), and the belly block colours of tools/mimic/bake/item_art.js (TILE_COLOR by TILE). Keep
    // the two in step.
    private static readonly string[] TypeHex =
    {
        "#c9a679", "#3d85c6", "#5cb848", "#9b6ad8", "#2fae9a", "#d0559e", "#f08a2e", "#e06666", "#e9e1c6", "#9c6438",
    };

    [MenuItem("Tools/Mimic/Build Catalogs")]
    public static void Build()
    {
        if (TintHex.Length != Enum.GetValues(typeof(Tint)).Length || ToastHex.Length != Enum.GetValues(typeof(ToastKind)).Length
            || GradeHex.Length != Enum.GetValues(typeof(TalentGrade)).Length || TypeHex.Length != Enum.GetValues(typeof(ItemTags)).Length)
        {
            Debug.LogError("[MimicCatalog] TintHex / ToastHex / GradeHex / TypeHex out of step with the Tint / ToastKind / TalentGrade / "
                + "ItemTags enums");
            return;
        }
        BuildPalette();
        BuildIcons();
        AssetDatabase.SaveAssets();
    }

    // The per-foe and per-hex colours already on the palette are kept: they are tuned there, and a foe or hex the demo
    // never had (chapters 5 on) has its colour only there. config.json's "visual" only adds the ids the palette lacks.
    // (Until 2026-12-08 it rebuilt them from config.json and dropped every other row.)
    private static void BuildPalette()
    {
        string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "tools", "mimic", "config.json"));
        var visual = JObject.Parse(File.ReadAllText(path))["visual"];
        var palette = Load<MimicPalette>("MimicPalette");
        var bodies = new List<MimicPalette.IdColor>(palette.EnemyBodyRows);
        var trims = new List<MimicPalette.IdColor>(palette.EnemyTrimRows);
        var hexes = new List<MimicPalette.IdColor>(palette.HexRows);
        int added = 0;
        foreach (var e in visual["enemies"])
        {
            added += AddMissing(bodies, Row((string)e["id"], (string)e["body"]));
            added += AddMissing(trims, Row((string)e["id"], (string)e["trim"]));
        }
        foreach (var t in visual["tele"]) added += AddMissing(hexes, new MimicPalette.IdColor { Id = (string)t["id"], Color = Rgb((string)t["col"]) });

        palette.Fill(Parse(TintHex), Parse(ToastHex), Parse(TypeHex), bodies, trims, hexes, Parse(GradeHex));
        EditorUtility.SetDirty(palette);
        Debug.Log($"[MimicCatalog] palette: {TintHex.Length} tints, {TypeHex.Length} item types, {bodies.Count} foes, {hexes.Count} hexes"
            + $" ({added} rows added from config.json)");
    }

    private static int AddMissing(List<MimicPalette.IdColor> rows, MimicPalette.IdColor row)
    {
        foreach (var r in rows) if (r.Id == row.Id) return 0;
        rows.Add(row);
        return 1;
    }

    private static void BuildIcons()
    {
        var entries = new List<IconCatalog.Entry>();
        foreach (var guid in AssetDatabase.FindAssets("t:Sprite", new[] { IconDir }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            string key = Path.GetFileNameWithoutExtension(p);
            if (PackIcons.ContainsKey(key)) continue;
            entries.Add(new IconCatalog.Entry { Key = key, Sprite = AssetDatabase.LoadAssetAtPath<Sprite>(p) });
        }
        foreach (var kv in PackIcons)
        {
            string path = SkinOr(kv.Value);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogError("[MimicCatalog] pack icon missing: " + path);
            entries.Add(new IconCatalog.Entry { Key = kv.Key, Sprite = sprite });
        }
        entries.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
        var catalog = Load<IconCatalog>("IconCatalog");
        catalog.Fill(entries);
        EditorUtility.SetDirty(catalog);
        Debug.Log($"[MimicCatalog] icons: {entries.Count}");
    }

    private static MimicPalette.IdColor Row(string id, string hex) => new MimicPalette.IdColor { Id = id, Color = Hex(hex) };

    private static Color[] Parse(string[] hex)
    {
        var c = new Color[hex.Length];
        for (int i = 0; i < hex.Length; i++) c[i] = Hex(hex[i]);
        return c;
    }

    private static Color Hex(string hex)
    {
        if (string.IsNullOrEmpty(hex)) return Color.white;
        // the demo also writes 3-digit '#9f6'
        if (hex.Length == 4) hex = "#" + hex[1] + hex[1] + hex[2] + hex[2] + hex[3] + hex[3];
        return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.white;
    }

    // The demo's tele colours are "r,g,b".
    private static Color Rgb(string rgb)
    {
        var p = rgb.Split(',');
        return new Color32(byte.Parse(p[0]), byte.Parse(p[1]), byte.Parse(p[2]), 255);
    }

    private static T Load<T>(string name) where T : ScriptableObject
    {
        string assetPath = DataDir + name + ".asset";
        var asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, assetPath);
        return asset;
    }
}
