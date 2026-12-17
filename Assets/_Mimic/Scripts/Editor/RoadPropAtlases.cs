using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;

// The road maps' roadside props (CorridorTheme.Props and its FencePost) pack into one atlas per theme,
// Atlases/Props_<theme>, so a road's props draw in one batch (behind the crest) and one more (on the ground). Loose, each
// prop texture was a draw call of its own: ~60 a frame on a road, in every phase (2026-12-17).
//
// A theme fits one 2048 page because each prop ships at the size it is ever drawn at: the smallest power of two that
// still gives it ScreenPxPerLogical texels a logical px at the biggest CorridorView.Stand draws it (its nearest depth
// still on the screen). The trees stay as drawn (1024); the bushes, rocks and posts by the road go to 128-512. The size is
// the texture's Default max size, which TextureOverrides copies into the Android / WebGL rows; Unity shrinks the sprite's
// rect and pixels per unit together, so it keeps its size in the world (CorridorView sizes props by rect / ppu). A packed
// prop gets a tight mesh too (the install scripts wrote FullRect), so the atlas can turn it and pack it by its outline.
//
// Run by Apply Texture Overrides (Tools > Mimic > Build), before it applies the formats and repacks: after adding a prop
// to a theme, changing its Height or Out, or a new theme, run that.
public static class RoadPropAtlases
{
    public const string Prefix = "Props_";
    private const string AtlasFolder = "Assets/_Mimic/Atlases/";
    // The atlas whose importer settings a props atlas copies (padding 4, alpha dilation, no mips, bilinear), but for rotation
    // and tight packing, which it turns on.
    private const string TemplateAtlas = AtlasFolder + "Field.spriteatlasv2";
    private const string FieldPrefab = "Assets/_Mimic/Prefabs/Battle/FieldView.prefab";
    private const string Database = "Assets/_Mimic/Data/MimicDatabase.asset";
    // A 1080-wide phone: screen px a logical px.
    private const float ScreenPxPerLogical = 1080f / LogicalFrame.Width;
    // How far past the screen's side a prop is still drawn (CorridorView.Stand).
    private const float OffScreen = 40f;
    private const int AsDrawn = 2048;
    private static readonly Regex GuidRef = new Regex("guid: ([0-9a-f]{32})");

    // Writes each theme's atlas and each prop's max size; true when anything changed (the caller repacks).
    public static bool Sync()
    {
        var view = AssetDatabase.LoadAssetAtPath<GameObject>(FieldPrefab).GetComponentInChildren<CorridorView>(true);
        var so = new SerializedObject(view);
        float propNear = so.FindProperty("_propNear").floatValue;
        float groundDepth = so.FindProperty("_groundDepth").floatValue;
        var themes = so.FindProperty("_themes");
        var rules = AssetDatabase.LoadAssetAtPath<MimicDatabase>(Database).Data.Rules;
        float width = rules.Layout.W, focal = rules.Fpv.F, kx = rules.Fpv.Kx;

        bool changed = false;
        var log = new StringBuilder();
        for (int i = 0; i < themes.arraySize; i++)
        {
            var theme = themes.GetArrayElementAtIndex(i).objectReferenceValue as CorridorTheme;
            if (theme == null || theme.Props.Length == 0) continue;
            float edge = theme.RoadHalf > 0f ? theme.RoadHalf : width / 2f;

            // Each sprite's biggest height on screen (logical px), over every row of the theme that uses it.
            var tallest = new Dictionary<Sprite, float>();
            foreach (var prop in theme.Props)
                Need(tallest, prop.Sprite, prop.Height, edge + prop.Out.x);
            Need(tallest, theme.FencePost, theme.FencePostHeight, edge + theme.FenceOut);

            log.Append(theme.Id).Append(':');
            var textures = new List<Texture2D>();
            foreach (var pair in tallest)
            {
                // The sprite's own file: once packed, sprite.texture is its atlas page, in the editor too.
                string path = AssetDatabase.GetAssetPath(pair.Key);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                {
                    Debug.LogError("[Textures] " + theme.Id + ": prop " + pair.Key.name + " is not from a texture file (" + path + ")");
                    continue;
                }
                textures.Add(AssetDatabase.LoadAssetAtPath<Texture2D>(path));
                int size = ShipSize(path, pair.Value * ScreenPxPerLogical);
                log.Append(' ').Append(Path.GetFileNameWithoutExtension(path)).Append('@').Append(size == AsDrawn ? "drawn" : size.ToString());
                // A tight mesh: the atlas may turn it and pack it by its outline (a FullRect sprite is packed upright by
                // its rect), and a tree no longer draws its whole transparent box.
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                bool tight = settings.spriteMeshType == SpriteMeshType.Tight;
                if (importer.maxTextureSize == size && tight) continue;
                importer.maxTextureSize = size;
                if (!tight)
                {
                    settings.spriteMeshType = SpriteMeshType.Tight;
                    importer.SetTextureSettings(settings);
                }
                importer.SaveAndReimport();
                changed = true;
            }
            log.AppendLine();
            changed |= WriteAtlas(AtlasFolder + Prefix + theme.Id + ".spriteatlasv2", textures);
        }
        Debug.Log("[Textures] Road prop atlases" + (changed ? " updated" : " up to date") + ":\n" + log);
        return changed;

        // CorridorView.Stand at camX 0: at depth z a prop `height` tall (logical px where s = 1) is height * groundDepth * F / z
        // tall on screen, and it is drawn while its inner edge is on the screen (lateral: its base's distance from the
        // middle, the nearest it stands). Its biggest is at the nearest such depth, never nearer than propNear.
        void Need(Dictionary<Sprite, float> into, Sprite sprite, float height, float lateral)
        {
            if (sprite == null || height <= 0f) return;
            float aspect = sprite.rect.width / sprite.rect.height;
            float reach = lateral * kx - aspect * height / 2f;
            float z = Mathf.Max(propNear, reach <= 0f ? 0f : groundDepth * focal * reach / (width / 2f + OffScreen));
            float onScreen = height * groundDepth * focal / z;
            into[sprite] = into.TryGetValue(sprite, out float had) ? Mathf.Max(had, onScreen) : onScreen;
        }
    }

    // The smallest power-of-two max size that keeps the picture at least `needPx` texels tall; AsDrawn when only the
    // source's own size does (no max size under its longer side).
    private static int ShipSize(string path, float needPx)
    {
        var size = PngSize(path);
        int longest = Mathf.Max(size.x, size.y);
        for (int max = 128; max < longest; max *= 2)
            if (size.y * (float)max / longest >= needPx) return max;
        return AsDrawn;
    }

    // From the PNG header: the importer's own size is the downsized one.
    private static Vector2Int PngSize(string path)
    {
        using (var stream = File.OpenRead(path))
        {
            var head = new byte[24];
            stream.Read(head, 0, 24);
            int w = (head[16] << 24) | (head[17] << 16) | (head[18] << 8) | head[19];
            int h = (head[20] << 24) | (head[21] << 16) | (head[22] << 8) | head[23];
            return new Vector2Int(w, h);
        }
    }

    // The atlas packs exactly these textures, with the template's importer settings but for rotation and tight packing,
    // which props allow (SpriteRenderers, no 9-slice, no UI Image): a theme with three trees 1024 tall does not fit a 2048
    // page upright (two rows of 1024 and the padding overflow it). True when anything was written.
    private static bool WriteAtlas(string path, List<Texture2D> textures)
    {
        var want = new Dictionary<string, Texture2D>();
        foreach (var t in textures) want[AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(t))] = t;
        bool exists = File.Exists(path);
        var have = exists ? Listed(path) : new HashSet<string>();
        bool changed = false;
        if (!exists || !have.SetEquals(want.Keys))
        {
            var asset = exists ? SpriteAtlasAsset.Load(path) : new SpriteAtlasAsset();
            var drop = new List<Object>();
            foreach (string guid in have)
                if (!want.ContainsKey(guid) && AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid)) is Object gone) drop.Add(gone);
            if (drop.Count > 0) asset.Remove(drop.ToArray());
            var add = new List<Object>();
            foreach (var pair in want)
                if (!have.Contains(pair.Key)) add.Add(pair.Value);
            if (add.Count > 0) asset.Add(add.ToArray());
            SpriteAtlasAsset.Save(asset, path);
            AssetDatabase.ImportAsset(path);
            changed = true;
        }

        var template = (SpriteAtlasImporter)AssetImporter.GetAtPath(TemplateAtlas);
        var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(path);
        var packing = template.packingSettings;
        packing.enableRotation = true;
        packing.enableTightPacking = true;
        var def = template.GetPlatformSettings("DefaultTexturePlatform");
        var had = importer.GetPlatformSettings("DefaultTexturePlatform");
        if (!SamePacking(importer.packingSettings, packing) || importer.includeInBuild != template.includeInBuild
            || !SameTexture(importer.textureSettings, template.textureSettings) || had.maxTextureSize != def.maxTextureSize
            || had.format != def.format || had.textureCompression != def.textureCompression)
        {
            importer.packingSettings = packing;
            importer.textureSettings = template.textureSettings;
            importer.includeInBuild = template.includeInBuild;
            importer.SetPlatformSettings(def);
            importer.SaveAndReimport();
            changed = true;
        }
        if (!Listed(path).SetEquals(want.Keys)) Debug.LogError("[Textures] " + path + " did not take its prop list");
        return changed;
    }

    // The GUIDs an atlas file lists (read from the file: what is on disk is what packs).
    private static HashSet<string> Listed(string path)
    {
        var listed = new HashSet<string>();
        foreach (Match m in GuidRef.Matches(File.ReadAllText(path))) listed.Add(m.Groups[1].Value);
        return listed;
    }

    private static bool SamePacking(SpriteAtlasPackingSettings a, SpriteAtlasPackingSettings b) =>
        a.padding == b.padding && a.blockOffset == b.blockOffset && a.enableRotation == b.enableRotation
        && a.enableTightPacking == b.enableTightPacking && a.enableAlphaDilation == b.enableAlphaDilation;

    private static bool SameTexture(SpriteAtlasTextureSettings a, SpriteAtlasTextureSettings b) =>
        a.filterMode == b.filterMode && a.generateMipMaps == b.generateMipMaps && a.sRGB == b.sRGB && a.readable == b.readable;
}
