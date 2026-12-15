using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Imba.Equipment.Editor
{
    /// <summary>Menu: Tools/Imba Equipment/...</summary>
    public static class EquipmentModuleTools
    {
        public const string ModuleRoot = "Assets/Modules/Equipment";
        public const string ManifestPath = ModuleRoot + "/ExternalDependencies.json";
        public const string SkillSource = ModuleRoot + "/Claude/SKILL.md";
        const string IconsFolder = ModuleRoot + "/Art/Icons";
        const string IconDbPath = ModuleRoot + "/Configs/EquipmentIconDatabase.asset";

        /// <summary>Assets under these roots are NOT exported (expected to exist in the target project:
        /// Asset Store packs keep their GUIDs, TMP Essentials are standard). They are listed in the manifest
        /// so the remapper can find replacements if they are missing.</summary>
        static readonly string[] ExcludedRoots =
        {
            "Packages/",
            "Assets/Layer Lab/",
            "Assets/TextMesh Pro/",
            "Assets/ParticleEffectForUGUI-main/",
        };

        static readonly Regex RefRegex = new Regex(@"fileID: (-?\d+), guid: ([0-9a-f]{32})", RegexOptions.Compiled);

        #region Icon database

        [MenuItem("Tools/Imba Equipment/Build Icon Database From Art/Icons")]
        public static void BuildIconDatabase()
        {
            var db = AssetDatabase.LoadAssetAtPath<EquipmentIconDatabase>(IconDbPath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<EquipmentIconDatabase>();
                AssetDatabase.CreateAsset(db, IconDbPath);
            }

            db.icons.Clear();
            foreach (var guid in AssetDatabase.FindAssets("t:Sprite", new[] { IconsFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null)
                    db.icons.Add(new EquipmentIconDatabase.Entry { key = Path.GetFileNameWithoutExtension(path), sprite = sprite });
            }
            db.icons.Sort((a, b) => string.CompareOrdinal(a.key, b.key));
            EditorUtility.SetDirty(db);

            foreach (var guid in AssetDatabase.FindAssets("t:EquipmentDatabase"))
            {
                var equipmentDb = AssetDatabase.LoadAssetAtPath<EquipmentDatabase>(AssetDatabase.GUIDToAssetPath(guid));
                if (equipmentDb.icons == null)
                {
                    equipmentDb.icons = db;
                    EditorUtility.SetDirty(equipmentDb);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Equipment] Icon database: {db.icons.Count} icons → {IconDbPath}");
        }

        #endregion

        #region Export

        [Serializable]
        public class ExternalRef
        {
            public string guid;
            public long fileID;
            public string path;
            public string objectName;
            public string type;
            public int width;
            public int height;
        }

        [Serializable]
        public class Manifest
        {
            public string exportedFrom;
            public string exportedAt;
            public List<string> includedExternalPaths = new List<string>();
            public List<ExternalRef> excludedRefs = new List<ExternalRef>();
        }

        [MenuItem("Tools/Imba Equipment/Export Package...")]
        public static void ExportPackage()
        {
            string target = EditorUtility.SaveFilePanel("Export Equipment Module", Path.GetDirectoryName(Application.dataPath),
                "EquipmentModule_" + DateTime.Now.ToString("yyyyMMdd"), "unitypackage");
            if (string.IsNullOrEmpty(target)) return;
            ExportPackageTo(target);
        }

        public static string ExportPackageTo(string target)
        {
            var moduleFiles = AssetDatabase.FindAssets("", new[] { ModuleRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => !AssetDatabase.IsValidFolder(p))
                .Distinct().ToList();

            var deps = AssetDatabase.GetDependencies(moduleFiles.ToArray(), true);
            var included = new List<string>();
            var manifest = new Manifest { exportedFrom = Application.productName, exportedAt = DateTime.Now.ToString("s") };

            foreach (var dep in deps)
            {
                if (dep.StartsWith(ModuleRoot + "/") || IsExcluded(dep)) continue;
                if (dep.EndsWith(".cs") || dep.EndsWith(".asmdef") || dep.EndsWith(".dll"))
                {
                    Debug.LogWarning("[Equipment] Module depends on game code, not exported: " + dep);
                    continue;
                }
                included.Add(dep);
            }
            manifest.includedExternalPaths = included.OrderBy(p => p).ToList();

            // Every reference (from any exported text asset) to an excluded asset is recorded with its object name,
            // so the target project can find a replacement by name if the GUID is unknown there.
            var seen = new HashSet<string>();
            foreach (var file in moduleFiles.Concat(included))
            {
                if (!IsYamlAsset(file)) continue;
                foreach (Match m in RefRegex.Matches(File.ReadAllText(file)))
                {
                    string guid = m.Groups[2].Value;
                    long fileId = long.Parse(m.Groups[1].Value);
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (string.IsNullOrEmpty(path) || !IsExcluded(path) || path.EndsWith(".cs")) continue;
                    if (!seen.Add(guid + ":" + fileId)) continue;
                    var obj = FindObject(path, fileId);
                    var size = GetPixelSize(obj);
                    manifest.excludedRefs.Add(new ExternalRef
                    {
                        guid = guid, fileID = fileId, path = path,
                        objectName = obj != null ? obj.name : Path.GetFileNameWithoutExtension(path),
                        type = obj != null ? obj.GetType().Name : "Unknown",
                        width = size.x, height = size.y
                    });
                }
            }

            File.WriteAllText(ManifestPath, JsonUtility.ToJson(manifest, true));
            AssetDatabase.ImportAsset(ManifestPath);

            var all = AssetDatabase.FindAssets("", new[] { ModuleRoot }).Select(AssetDatabase.GUIDToAssetPath)
                .Concat(included).Distinct().ToArray();
            AssetDatabase.ExportPackage(all, target, ExportPackageOptions.Default);
            Debug.Log($"[Equipment] Exported {all.Length} assets ({included.Count} external dependencies, " +
                      $"{manifest.excludedRefs.Count} excluded references listed in manifest) → {target}");
            return target;
        }

        static bool IsExcluded(string path) => ExcludedRoots.Any(path.StartsWith);

        #endregion

        #region Claude skill

        [MenuItem("Tools/Imba Equipment/Install Claude Skill")]
        public static void InstallSkill()
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string dir = Path.Combine(projectRoot, ".claude", "skills", "equipment-integration");
            Directory.CreateDirectory(dir);
            File.Copy(Path.Combine(projectRoot, SkillSource), Path.Combine(dir, "SKILL.md"), true);
            Debug.Log("[Equipment] Claude skill installed → " + dir);
        }

        #endregion

        #region Shared helpers

        internal static bool IsYamlAsset(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            return ext == ".prefab" || ext == ".asset" || ext == ".mat" || ext == ".unity" || ext == ".controller" ||
                   ext == ".anim" || ext == ".rendertexture";
        }

        internal static UnityEngine.Object FindObject(string path, long fileId)
        {
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
                if (obj != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out _, out long id) && id == fileId)
                    return obj;
            return AssetDatabase.LoadMainAssetAtPath(path);
        }

        internal static Regex ReferenceRegex => RefRegex;

        /// <summary>Pixel size of a Sprite/Texture (0,0 for other types). Used to avoid remapping to an unrelated image that only shares a name.</summary>
        internal static Vector2Int GetPixelSize(UnityEngine.Object obj)
        {
            if (obj is Sprite s) return new Vector2Int(Mathf.RoundToInt(s.rect.width), Mathf.RoundToInt(s.rect.height));
            if (obj is Texture t) return new Vector2Int(t.width, t.height);
            return Vector2Int.zero;
        }

        #endregion
    }
}
