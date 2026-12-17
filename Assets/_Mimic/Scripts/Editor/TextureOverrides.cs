using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

// Texture compression for the two build targets. Both run on phones (the WebGL build is played in a
// mobile browser), so both get ASTC: 4x4 where thin edges show (UI chrome, the intro comic, branding),
// 6x6 for the rest. DXT, WebGL's desktop default, is not decoded by phone GPUs: the browser would unpack
// every texture to RGBA32 at load (4-8x the memory). Set as explicit Android / WebGL overrides, never
// through Default, so the editor and any other target keep their own settings.
//
// A packed sprite ships as its atlas page, and the atlas packs the pixels its source was imported with:
// a compressed source would put two compressions' loss on the page. So an atlas source is kept
// uncompressed (it never ships) and the atlas row does the one compression.
//
// The baked art is also shipped smaller than it is baked, through the same overrides' max size (see
// MaxSizeFor): the source PNGs stay as the bake draws them. The atlases pack the downsized sources.
//
// MimicArtPostprocessor calls Apply on every import under Art/; Apply Texture Overrides re-applies the
// table to what is already imported (after changing the table, or after adding a sprite to an atlas), after
// RoadPropAtlases has packed each road map's props into its own atlas.
public static class TextureOverrides
{
    private static readonly string[] Platforms = { "Android", "WebGL" };
    private static readonly string[] TextureRoots = { "Assets/_Mimic/Art", "Assets/_Mimic/Branding" };
    private const string ArtRoot = "Assets/_Mimic/Art/";

    // Normal: the encoder's effort, not the look (the block size sets that).
    private const int Quality = 50;
    // No texture over 2048 on a phone (the user's call, 2026-11-04): an atlas that outgrows it adds a page.
    private const int AtlasMaxSize = 2048;
    private const string AtlasFolder = "Assets/_Mimic/Atlases/";
    private const string AuditFile = "Logs/texture_audit.txt";

    // GUI Pro-FantasyHero sprites the UI atlas packs bigger than needed: the Android / WebGL max size each
    // ships at. Named one by one: their .meta is the bought pack's, so only these rows of it are ours.
    // Measured 2026-11-04 on a 1080-wide phone (1.5 px per canvas unit): the result banners and the 9-sliced
    // lines are drawn 1:1, so 512 makes them ~1.5x softer; rays and glows are blurs and lose nothing.
    private const string PackSprites = "Assets/Layer Lab/GUI Pro-FantasyHero/ResourcesData/Sptites/";
    private static readonly KeyValuePair<string, int>[] PackSizes =
    {
        new KeyValuePair<string, int>(PackSprites + "Demo/Demo_Image/Effect_Lihgt_02.png", 256),             // 831x855, drawn 554 units
        new KeyValuePair<string, int>(PackSprites + "Demo/Demo_Image/Image_Glow_Circle_03.png", 256),        // 597, drawn 419
        new KeyValuePair<string, int>(PackSprites + "Demo/Demo_Image/Image_Glow_Oval_01.png", 256),          // 851x155, drawn 230x54
        new KeyValuePair<string, int>(PackSprites + "Components/Title/Title_Result_Victory.png", 512),       // 753x401, drawn 502
        new KeyValuePair<string, int>(PackSprites + "Components/Title/Title_Result_Defeat.png", 512),        // 753x406, drawn 502
        new KeyValuePair<string, int>(PackSprites + "Components/Title/Title_LineTopBottom_03_Line.png", 512), // 776x121, sliced
        new KeyValuePair<string, int>(PackSprites + "Components/Title/Title_LineTopBottom_03_Bg.png", 512),   // 761x25, sliced
        new KeyValuePair<string, int>(PackSprites + "Components/UI_Etc/ToastMessage_01_Line.png", 512),      // 920x36, sliced
    };

    private static readonly KeyValuePair<string, TextureImporterFormat>[] MainAtlases =
    {
        new KeyValuePair<string, TextureImporterFormat>("Field", TextureImporterFormat.ASTC_6x6),
        new KeyValuePair<string, TextureImporterFormat>("Belly", TextureImporterFormat.ASTC_6x6),
        new KeyValuePair<string, TextureImporterFormat>("Icons", TextureImporterFormat.ASTC_6x6),
        new KeyValuePair<string, TextureImporterFormat>("UI", TextureImporterFormat.ASTC_4x4),
    };

    // The four above, then a Props_<theme> per road map (RoadPropAtlases), at 6x6 like the field they are drawn in.
    private static List<KeyValuePair<string, TextureImporterFormat>> Atlases()
    {
        var list = new List<KeyValuePair<string, TextureImporterFormat>>(MainAtlases);
        if (!Directory.Exists(AtlasFolder)) return list;
        foreach (string file in Directory.GetFiles(AtlasFolder, RoadPropAtlases.Prefix + "*.spriteatlasv2"))
            list.Add(new KeyValuePair<string, TextureImporterFormat>(Path.GetFileNameWithoutExtension(file), TextureImporterFormat.ASTC_6x6));
        return list;
    }

    private static TextureImporterFormat FormatFor(string path)
    {
        if (IsPacked(path)) return TextureImporterFormat.RGBA32;
        return path.StartsWith("Assets/_Mimic/Art/Intro/") || path.StartsWith("Assets/_Mimic/Branding/")
            ? TextureImporterFormat.ASTC_4x4
            : TextureImporterFormat.ASTC_6x6;
    }

    // Texture format Automatic follows the build subtarget, and WebGL's falls back to the Player
    // Settings default. The subtarget lives in Library, so it is set again on every load, one tick
    // late: a value set during InitializeOnLoad itself is lost by the time the reload ends (Unity 6.0).
    [InitializeOnLoadMethod]
    private static void EnsureWebGLSubtargetAfterLoad()
    {
        EditorApplication.delayCall += EnsureWebGLSubtarget;
    }

    private static void EnsureWebGLSubtarget()
    {
        if (EditorUserBuildSettings.webGLBuildSubtarget != WebGLTextureSubtarget.ASTC)
            EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC;
    }

    // Texture px per logical px a baked texture ships at; 0 ships it as baked. The bake draws at 2 (a few
    // small Fx at 4; the big soft pictures at 0.5-1.5 already), and a 1080-wide phone shows 1.5 screen px
    // per logical px. roundUp: never below the target (the foes, drawn up to 2x at the mouth; the Mimic).
    private static float TargetDensity(string rel, float baked, out bool roundUp)
    {
        roundUp = false;
        if (rel.StartsWith("Intro/")) return 0f;   // cut from a picture, not baked: PPU says nothing
        if (rel.StartsWith("Ui/Skin/")) return 0f; // the UI skin: drawn at 2x the pack's density for crisp 9-slice edges
        if (rel.StartsWith("Slime/")) return 0f;   // the slime fight's sprites (build_slime.py): 2x, as drawn
        if (rel.StartsWith("Menu/stage_")) return 0f; // the Play page's full-screen stages: 1080 wide, as drawn
        if (rel.StartsWith("Menu/hero_")) return 0f;  // the Play page's hero: drawn at 2x its size on the page
        if (rel.StartsWith("Runes/")) return 0f;      // rune stones and glyphs (gpt-image): 256, up to ~150 on the page
        if (rel.StartsWith("Skills/")) return 0f;     // skill tree icons (gpt-image + skin icons): 256, ~80 on the page
        if (rel.StartsWith("Guide/")) return 0f;      // the tutorial guide's portrait (gpt-image): 512, 190 on the dialog
        // The foes' gpt-image pictures (tools/mimic/foes/install_foes.py, 2026-12-17): drawn at 4x, as a foe is drawn
        // x2.25 and up to K 1.43 at the mouth (~4.8 screen px a logical px on a 1080-wide phone). The burrow mounds
        // are still the bake's (2x, below).
        if (rel.StartsWith("Enemies/") && baked > 2.01f) return 0f;
        if (rel.StartsWith("Icons/"))
        {
            // Item, foe and mutation icons fill 126-200 canvas units; the rest at most 100.
            if (rel.StartsWith("Icons/item_") || rel.StartsWith("Icons/enemy_") || rel.StartsWith("Icons/mut_")) return 0f;
            return 1f;
        }
        if (baked > 3.5f) return 2f;
        if (Mathf.Abs(baked - 2f) > 0.01f) return 0f;
        if (rel.StartsWith("Enemies/"))
        {
            roundUp = true;
            return 1.5f;
        }
        if (rel.StartsWith("Mimic/"))
        {
            roundUp = true;
            return 1.25f;
        }
        if (rel.StartsWith("Fx/Tele/")) return 1f;   // flat soft cell fills
        return 1.25f;
    }

    /// <summary>
    /// The override's max size: the power of two nearest the size that gives the texture its target
    /// density (a max size can only be a power of two), never above the Default row's. Unity scales a
    /// downsized sprite's rect, border and pixels-per-unit with it, so it keeps its size in the world.
    /// </summary>
    private static int MaxSizeFor(TextureImporter importer, string path, TextureImporterPlatformSettings current)
    {
        foreach (KeyValuePair<string, int> pack in PackSizes)
            if (pack.Key == path) return Mathf.Min(pack.Value, importer.maxTextureSize);
        int keep = current.overridden ? current.maxTextureSize : importer.maxTextureSize;
        if (!path.StartsWith(ArtRoot)) return keep;   // Branding: set by hand
        float baked = importer.spritePixelsPerUnit / LogicalFrame.PixelsPerUnit;
        float target = TargetDensity(path.Substring(ArtRoot.Length), baked, out bool roundUp);
        int side = LongestSide(path);
        if (target <= 0f || side <= 0) return importer.maxTextureSize;

        float want = side * target / baked;
        int lo = Mathf.ClosestPowerOfTwo(Mathf.Max(1, (int)want));
        if (lo > want) lo /= 2;
        int pot = roundUp || want / lo >= 1.41421356f ? lo * 2 : lo;
        return pot >= side ? importer.maxTextureSize : Mathf.Min(pot, importer.maxTextureSize);
    }

    // From the PNG header: the importer only knows the source size after an import, and this runs in one.
    private static int LongestSide(string path)
    {
        try
        {
            using (var stream = File.OpenRead(path))
            {
                var head = new byte[24];
                if (stream.Read(head, 0, 24) < 24 || head[1] != 'P' || head[2] != 'N' || head[3] != 'G') return 0;
                int w = (head[16] << 24) | (head[17] << 16) | (head[18] << 8) | head[19];
                int h = (head[20] << 24) | (head[21] << 16) | (head[22] << 8) | head[23];
                return Mathf.Max(w, h);
            }
        }
        catch (IOException)
        {
            return 0;
        }
    }

    /// <summary>Writes the Android and WebGL rows onto the importer; true when anything changed.</summary>
    public static bool Apply(TextureImporter importer, string path)
    {
        TextureImporterFormat format = FormatFor(path);
        bool changed = false;
        foreach (string platform in Platforms)
        {
            TextureImporterPlatformSettings ps = importer.GetPlatformTextureSettings(platform);
            int maxSize = MaxSizeFor(importer, path, ps);
            if (Matches(ps, format, maxSize)) continue;
            Fill(ps, platform, format, maxSize);
            importer.SetPlatformTextureSettings(ps);
            changed = true;
        }
        return changed;
    }

    [MenuItem("Tools/Mimic/Build/Apply Texture Overrides", false, 30)]
    private static void ApplyAll()
    {
        // The road props' atlases and sizes first: the formats below follow what is packed.
        RoadPropAtlases.Sync();
        _packed = null;
        int textures = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
            var paths = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", TextureRoots))
            {
                // A font (.ttf, TMP SDF asset, Art/Fonts) holds its atlas as a sub-asset texture: not an image file.
                string found = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(found) is TextureImporter) paths.Add(found);
            }
            foreach (KeyValuePair<string, int> pack in PackSizes)
                paths.Add(pack.Key);

            foreach (string path in paths)
            {
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                {
                    Debug.LogError("[Textures] No texture at " + path);
                    continue;
                }
                if (!Apply(importer, path)) continue;
                importer.SaveAndReimport();
                textures++;
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        int atlases = 0;
        foreach (KeyValuePair<string, TextureImporterFormat> atlas in Atlases())
            if (ApplyAtlas(AtlasFolder + atlas.Key + ".spriteatlasv2", atlas.Value)) atlases++;

        Debug.Log("[Textures] Overrides written: " + textures + " texture(s), " + atlases + " atlas(es).");
        Audit();
    }

    // Through SpriteAtlasImporter: SpriteAtlasExtensions.SetPlatformSettings on a V2 atlas does not persist.
    private static bool ApplyAtlas(string path, TextureImporterFormat format)
    {
        if (!(AssetImporter.GetAtPath(path) is SpriteAtlasImporter importer))
        {
            Debug.LogError("[Textures] No sprite atlas at " + path);
            return false;
        }

        bool changed = false;
        // Default sets the page size the editor packs, kept equal to the builds' so a page seen in the
        // inspector is the page a build gets.
        TextureImporterPlatformSettings def = importer.GetPlatformSettings("DefaultTexturePlatform");
        if (def.maxTextureSize != AtlasMaxSize)
        {
            def.maxTextureSize = AtlasMaxSize;
            importer.SetPlatformSettings(def);
            changed = true;
        }

        foreach (string platform in Platforms)
        {
            TextureImporterPlatformSettings ps = importer.GetPlatformSettings(platform);
            if (Matches(ps, format, AtlasMaxSize)) continue;
            Fill(ps, platform, format, AtlasMaxSize);
            importer.SetPlatformSettings(ps);
            changed = true;
        }

        // Always repacked: its sources may have just changed format.
        importer.SaveAndReimport();
        return changed;
    }

    private static TextureImporterCompression CompressionOf(TextureImporterFormat format)
    {
        return format == TextureImporterFormat.RGBA32 ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
    }

    private static bool Matches(TextureImporterPlatformSettings ps, TextureImporterFormat format, int maxSize)
    {
        return ps.overridden && ps.format == format && ps.maxTextureSize == maxSize
            && ps.textureCompression == CompressionOf(format) && ps.compressionQuality == Quality
            && !ps.crunchedCompression;
    }

    private static void Fill(TextureImporterPlatformSettings ps, string platform, TextureImporterFormat format, int maxSize)
    {
        ps.name = platform;
        ps.overridden = true;
        ps.format = format;
        ps.maxTextureSize = maxSize;
        ps.textureCompression = CompressionOf(format);
        ps.compressionQuality = Quality;
        ps.crunchedCompression = false;
    }

    // What the atlases pack, read from their files rather than loaded: this runs inside texture
    // imports. An entry ending in '/' is a packed folder (everything under it).
    private static List<string> _packed;
    private static DateTime _packedStamp;
    private static int _packedAtlases;
    private static readonly Regex GuidRef = new Regex("guid: ([0-9a-f]{32})");

    private static bool IsPacked(string path)
    {
        var atlases = Atlases();
        DateTime stamp = DateTime.MinValue;
        foreach (KeyValuePair<string, TextureImporterFormat> atlas in atlases)
        {
            string file = AtlasFolder + atlas.Key + ".spriteatlasv2";
            if (File.Exists(file) && File.GetLastWriteTimeUtc(file) > stamp) stamp = File.GetLastWriteTimeUtc(file);
        }

        if (_packed == null || stamp != _packedStamp || atlases.Count != _packedAtlases)
        {
            _packed = new List<string>();
            foreach (KeyValuePair<string, TextureImporterFormat> atlas in atlases)
            {
                string file = AtlasFolder + atlas.Key + ".spriteatlasv2";
                if (!File.Exists(file)) continue;
                foreach (Match m in GuidRef.Matches(File.ReadAllText(file)))
                {
                    string packable = AssetDatabase.GUIDToAssetPath(m.Groups[1].Value);
                    if (string.IsNullOrEmpty(packable)) continue;
                    _packed.Add(AssetDatabase.IsValidFolder(packable) ? packable + "/" : packable);
                }
            }
            _packedStamp = stamp;
            _packedAtlases = atlases.Count;
        }

        foreach (string packable in _packed)
            if (packable.EndsWith("/") ? path.StartsWith(packable, StringComparison.Ordinal) : path == packable)
                return true;
        return false;
    }

    /// <summary>
    /// Lists every texture the build pulls in (the build scenes and every Resources folder, with their
    /// dependencies) with the format it ships in on each target, and flags whatever is not ASTC, and any
    /// atlas source of ours imported compressed.
    /// </summary>
    [MenuItem("Tools/Mimic/Build/Audit Texture Formats", false, 31)]
    private static void Audit()
    {
        var roots = new List<string>();
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            if (scene.enabled) roots.Add(scene.path);
        foreach (string path in AssetDatabase.GetAllAssetPaths())
            if (path.Contains("/Resources/") && !path.Contains("/Editor/") && !AssetDatabase.IsValidFolder(path))
                roots.Add(path);

        var atlases = new List<SpriteAtlas>();
        foreach (KeyValuePair<string, TextureImporterFormat> entry in Atlases())
            atlases.Add(AssetDatabase.LoadAssetAtPath<SpriteAtlas>(AtlasFolder + entry.Key + ".spriteatlasv2"));

        var report = new StringBuilder();
        var packNotes = new StringBuilder();
        int loose = 0, packed = 0, packCompressed = 0, packages = 0, bad = 0;
        foreach (string path in AssetDatabase.GetDependencies(roots.ToArray(), true))
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
            // Package textures are read-only (URP's 32 px debug UI, TMP's editor gizmos): nothing to set.
            if (!path.StartsWith("Assets/"))
            {
                packages++;
                continue;
            }

            string atlas = AtlasOf(path, atlases);
            var line = new StringBuilder(path);
            bool astc = true, compressed = false;
            foreach (string platform in Platforms)
            {
                TextureImporterPlatformSettings ps = importer.GetPlatformTextureSettings(platform);
                TextureImporterFormat format = ps.overridden ? ps.format : importer.GetAutomaticFormat(platform);
                astc &= IsAstc(format);
                compressed |= !IsUncompressed(format);
                line.Append("  " + platform + "=" + format + (ps.overridden ? "" : "(auto)") + "@" + ps.maxTextureSize);
            }

            if (atlas == null)
            {
                loose++;
                if (!astc) bad++;
                report.AppendLine((astc ? "ok        " : "NOT ASTC  ") + line);
            }
            else
            {
                packed++;
                if (!compressed) continue;
                // Ours is fixed by Apply; a bought pack's sprite stays as the pack ships it.
                if (path.StartsWith("Assets/_Mimic/"))
                {
                    bad++;
                    report.AppendLine("COMPRESSED SOURCE (" + atlas + ")  " + line);
                }
                else
                {
                    packCompressed++;
                    packNotes.AppendLine("  " + atlas + "  " + line);
                }
            }
        }

        foreach (KeyValuePair<string, TextureImporterFormat> entry in Atlases())
        {
            string path = AtlasFolder + entry.Key + ".spriteatlasv2";
            var importer = AssetImporter.GetAtPath(path) as SpriteAtlasImporter;
            if (importer == null) continue;
            var line = new StringBuilder(path);
            bool ok = true;
            foreach (string platform in Platforms)
            {
                TextureImporterPlatformSettings ps = importer.GetPlatformSettings(platform);
                ok &= ps.overridden && IsAstc(ps.format);
                line.Append("  " + platform + "=" + (ps.overridden ? ps.format.ToString() : "auto") + "@" + ps.maxTextureSize);
            }
            if (!ok) bad++;
            report.AppendLine((ok ? "ok        " : "NOT ASTC  ") + line);
        }

        if (packCompressed > 0)
        {
            report.AppendLine();
            report.AppendLine("Pack sprites packed from compressed pixels (not counted as problems):");
            report.Append(packNotes);
        }

        string summary = string.Format(
            "{0} loose texture(s), {1} packed sprite texture(s) ({2} pack sprite(s) packed from compressed pixels), " +
            "{3} package texture(s) skipped, {4} problem(s); WebGL subtarget {5}",
            loose, packed, packCompressed, packages, bad, EditorUserBuildSettings.webGLBuildSubtarget);
        report.Insert(0, summary + "\n\n");
        Directory.CreateDirectory(Path.GetDirectoryName(AuditFile));
        File.WriteAllText(AuditFile, report.ToString());
        if (bad == 0) Debug.Log("[Textures] " + summary + ". Report: " + AuditFile);
        else Debug.LogWarning("[Textures] " + summary + ". Report: " + AuditFile);
    }

    // Null when no atlas packs the texture's sprite.
    private static string AtlasOf(string path, List<SpriteAtlas> atlases)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) return null;
        foreach (SpriteAtlas atlas in atlases)
            if (atlas != null && atlas.CanBindTo(sprite)) return atlas.name;
        return null;
    }

    private static bool IsAstc(TextureImporterFormat format)
    {
        return format.ToString().StartsWith("ASTC");
    }

    private static bool IsUncompressed(TextureImporterFormat format)
    {
        return format == TextureImporterFormat.RGBA32 || format == TextureImporterFormat.ARGB32
            || format == TextureImporterFormat.RGB24 || format == TextureImporterFormat.Alpha8
            || format == TextureImporterFormat.R8 || format == TextureImporterFormat.RGBA16;
    }
}
