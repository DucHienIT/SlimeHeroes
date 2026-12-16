using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Import settings for the baked art under Assets/_Mimic/Art (tools/mimic/bake/): single sprite,
// no mips, bilinear, clamp, alpha is transparency. Pivot, pixels-per-unit and 9-slice border come
// from Art/art_pivots.json, written by the bake next to the PNGs: the PPU is 100 per texture px per
// logical px, so every sprite is its demo size (1 logical px = 0.01 unit) whatever scale it was
// baked at. A PNG missing from the json gets PPU 200 and a centred pivot. The Android / WebGL
// compression rows come from TextureOverrides.
public class MimicArtPostprocessor : AssetPostprocessor
{
    const string ArtRoot = "Assets/_Mimic/Art/";
    const string PivotFile = ArtRoot + "art_pivots.json";
    public const string SkinRoot = ArtRoot + "Ui/Skin/";
    // The slime fight's sprites (tools/mimic/slime/build_slime.py) write their own .meta too.
    public const string SlimeRoot = ArtRoot + "Slime/";
    // The corridors' near floors (painted on from each picture with gpt-image, 2026-12-15): their .meta is written by
    // hand (PPU 150: 1.5 texture px a logical px; pivot on the top edge's middle).
    public const string NearRoot = ArtRoot + "Corridor/Near/";
    // The road maps' roadside props (gpt-image, 2026-12-16): .meta written by their install script (PPU 100: one
    // texture px a logical px; pivot on the middle of the object's base).
    public const string PropsRoot = ArtRoot + "Corridor/Props/";
    // The road maps' ground tiles (gpt-image, 2026-12-16): plain textures, not sprites (mipmaps, repeat, trilinear for
    // the RoadGround shader), .meta written by their install script.
    public const string GroundRoot = ArtRoot + "Corridor/Ground/";
    const float DefaultPpu = 200f;
    const int MaxSize = 2048;

    // JsonUtility DTOs for art_pivots.json; the initializers are only defaults for a missing key
    [Serializable]
    class Entry
    {
        public string file = "";
        public float[] pivot = null;
        public float ppu = DefaultPpu;
        public float[] border = null;
    }

    [Serializable]
    class EntryList
    {
        public Entry[] entries = null;
    }

    static Dictionary<string, Entry> _entries;
    static DateTime _entriesStamp;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(ArtRoot, StringComparison.Ordinal)) return;
        var importer = (TextureImporter)assetImporter;
        // The UI skin (tools/mimic/skin/build_skin.py) and the slime fight's sprites (tools/mimic/slime/build_slime.py)
        // write their own .meta (PPU, pivot, 9-slice border): not in the json.
        if (!OwnMeta(assetPath)) Apply(importer, Lookup(assetPath));
        TextureOverrides.Apply(importer, assetPath);
    }

    // A re-bake that changes only pivots or borders rewrites the json but leaves PNGs byte-identical,
    // so Unity does not reimport them: catch that here and reimport the sprites whose settings differ.
    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        if (Array.IndexOf(imported, PivotFile) < 0) return;
        var justImported = new HashSet<string>(imported);
        var stale = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot.TrimEnd('/') }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (justImported.Contains(path) || OwnMeta(path)) continue;
            if (AssetImporter.GetAtPath(path) is TextureImporter importer && !Matches(importer, Lookup(path))) stale.Add(path);
        }
        if (stale.Count == 0) return;
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string path in stale) AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
    }

    static bool OwnMeta(string path) =>
        path.StartsWith(SkinRoot, StringComparison.Ordinal) || path.StartsWith(SlimeRoot, StringComparison.Ordinal) ||
        path.StartsWith(NearRoot, StringComparison.Ordinal) || path.StartsWith(PropsRoot, StringComparison.Ordinal) ||
        path.StartsWith(GroundRoot, StringComparison.Ordinal);

    static void Apply(TextureImporter importer, Entry entry)
    {
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.alphaIsTransparency = true;
        importer.sRGBTexture = true;
        if (importer.maxTextureSize < MaxSize) importer.maxTextureSize = MaxSize;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spritePixelsPerUnit = entry != null ? entry.ppu : DefaultPpu;
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = Pivot(entry);
        // 9-sliced sprites need a full-rect mesh; the rest keep Unity's tight mesh (less overdraw)
        settings.spriteMeshType = HasBorder(entry) ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
        importer.SetTextureSettings(settings);
        importer.spriteBorder = Border(entry);
    }

    static bool Matches(TextureImporter importer, Entry entry)
    {
        return importer.textureType == TextureImporterType.Sprite
            && Mathf.Approximately(importer.spritePixelsPerUnit, entry != null ? entry.ppu : DefaultPpu)
            && importer.spritePivot == Pivot(entry)
            && importer.spriteBorder == Border(entry);
    }

    static Vector2 Pivot(Entry entry)
    {
        return entry != null && entry.pivot != null && entry.pivot.Length == 2 ? new Vector2(entry.pivot[0], entry.pivot[1]) : new Vector2(0.5f, 0.5f);
    }

    // json order is left, bottom, right, top: the same as Sprite.border (x, y, z, w)
    static Vector4 Border(Entry entry)
    {
        return HasBorder(entry) ? new Vector4(entry.border[0], entry.border[1], entry.border[2], entry.border[3]) : Vector4.zero;
    }

    static bool HasBorder(Entry entry)
    {
        return entry != null && entry.border != null && entry.border.Length == 4
            && (entry.border[0] > 0 || entry.border[1] > 0 || entry.border[2] > 0 || entry.border[3] > 0);
    }

    // Read from disk rather than through the AssetDatabase: the json may import after the PNGs
    // in the same batch.
    static Entry Lookup(string assetPath)
    {
        string full = Path.GetFullPath(PivotFile);
        if (!File.Exists(full)) return null;
        DateTime stamp = File.GetLastWriteTimeUtc(full);
        if (_entries == null || stamp != _entriesStamp)
        {
            _entries = new Dictionary<string, Entry>();
            var list = JsonUtility.FromJson<EntryList>(File.ReadAllText(full));
            if (list != null && list.entries != null)
                foreach (Entry e in list.entries) _entries[e.file] = e;
            _entriesStamp = stamp;
        }
        _entries.TryGetValue(assetPath.Substring(ArtRoot.Length), out Entry entry);
        return entry;
    }
}
