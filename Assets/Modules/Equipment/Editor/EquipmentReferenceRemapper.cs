using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Imba.Equipment.Editor
{
    /// <summary>
    /// After importing the Equipment package into another project:
    ///  • Missing  — a referenced sprite/font/material was not exported (e.g. Layer Lab pack) and its GUID is unknown here:
    ///               pick an asset with the same name from this project.
    ///  • Same name — the package brought its own copy of an asset this project already has (same name, same type):
    ///               point the module to the project's asset so the UI matches the project's art.
    /// Rewrites the GUID/fileID pairs inside the module's prefabs/assets (and the dependencies that came with the package).
    /// </summary>
    public class EquipmentReferenceRemapper : EditorWindow
    {
        class Row
        {
            public string guid;
            public long fileID;
            public string name;
            public string type;
            public bool missing;
            public string currentPath;
            public Vector2Int size;
            public List<(string path, string guid, long fileID)> candidates = new List<(string, string, long)>();
            public int choice;
            public bool apply;
        }

        const string IconsFolder = EquipmentModuleTools.ModuleRoot + "/Art/Icons/";
        static readonly string[] RemappableTypes = { "Sprite", "Texture2D", "Font", "TMP_FontAsset", "Material" };

        List<Row> _rows = new List<Row>();
        List<string> _files = new List<string>();
        HashSet<string> _packagePaths = new HashSet<string>();
        Vector2 _scroll;
        bool _showUnresolved = true;

        [MenuItem("Tools/Imba Equipment/Remap Sprites && Fonts...")]
        public static void Open() => GetWindow<EquipmentReferenceRemapper>("Equipment Remap").Scan();

        /// <summary>Headless version (for scripts / Claude via MCP execute_code).
        /// Applies the first candidate for every missing reference, and for same-name duplicates when
        /// <paramref name="preferProjectAssets"/> is true. Returns a report.</summary>
        public static string AutoRemap(bool preferProjectAssets = true, bool dryRun = false)
        {
            var tool = CreateInstance<EquipmentReferenceRemapper>();
            try
            {
                tool.Scan();
                foreach (var row in tool._rows)
                    row.apply = row.candidates.Count > 0 && (row.missing || preferProjectAssets);
                var report = new System.Text.StringBuilder();
                foreach (var row in tool._rows)
                    report.AppendLine($"{(row.missing ? "MISSING" : "SAME-NAME")}\t{row.type}\t{row.name}\t→ " +
                                      (row.apply ? row.candidates[0].path : row.candidates.Count == 0 ? "(no candidate)" : "(kept)"));
                if (!dryRun && tool._rows.Any(r => r.apply)) tool.Apply();
                return report.Length > 0 ? report.ToString() : "Nothing to remap.";
            }
            finally
            {
                DestroyImmediate(tool);
            }
        }

        void Scan()
        {
            var manifest = File.Exists(EquipmentModuleTools.ManifestPath)
                ? JsonUtility.FromJson<EquipmentModuleTools.Manifest>(File.ReadAllText(EquipmentModuleTools.ManifestPath))
                : new EquipmentModuleTools.Manifest();
            var excludedInfo = manifest.excludedRefs.ToDictionary(r => r.guid + ":" + r.fileID, r => r);

            _packagePaths = new HashSet<string>(manifest.includedExternalPaths.Where(p => File.Exists(p)));
            _files = AssetDatabase.FindAssets("", new[] { EquipmentModuleTools.ModuleRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Concat(_packagePaths)
                .Where(EquipmentModuleTools.IsYamlAsset)
                .Distinct().ToList();

            var rows = new Dictionary<string, Row>();
            foreach (var file in _files)
            {
                foreach (System.Text.RegularExpressions.Match m in EquipmentModuleTools.ReferenceRegex.Matches(File.ReadAllText(file)))
                {
                    string guid = m.Groups[2].Value;
                    long fileId = long.Parse(m.Groups[1].Value);
                    string key = guid + ":" + fileId;
                    if (rows.ContainsKey(key)) continue;

                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    bool exists = !string.IsNullOrEmpty(path) && File.Exists(path);
                    Row row;
                    if (!exists)
                    {
                        if (!excludedInfo.TryGetValue(key, out var info)) continue; // scripts/built-ins
                        row = new Row { guid = guid, fileID = fileId, name = info.objectName, type = info.type, missing = true,
                                        size = new Vector2Int(info.width, info.height) };
                    }
                    else
                    {
                        if (!IsFromPackage(path)) continue; // already uses a project asset
                        if (path.StartsWith(IconsFolder)) continue; // item icons are data, handled by the icon database
                        var obj = EquipmentModuleTools.FindObject(path, fileId);
                        if (obj == null) continue;
                        if (obj is Material && !AssetDatabase.IsMainAsset(obj)) continue; // e.g. TMP font atlas material, follows its font
                        row = new Row { guid = guid, fileID = fileId, name = obj.name, type = obj.GetType().Name, currentPath = path,
                                        size = EquipmentModuleTools.GetPixelSize(obj) };
                    }
                    if (!RemappableTypes.Contains(row.type)) continue;

                    row.candidates = FindCandidates(row);
                    row.apply = row.candidates.Count > 0;
                    rows[key] = row;
                }
            }
            _rows = rows.Values.Where(r => r.missing || r.candidates.Count > 0)
                .OrderByDescending(r => r.missing).ThenBy(r => r.type).ThenBy(r => r.name).ToList();
        }

        bool IsFromPackage(string path) => path.StartsWith(EquipmentModuleTools.ModuleRoot + "/") || _packagePaths.Contains(path);

        List<(string, string, long)> FindCandidates(Row row)
        {
            var result = new List<(string, string, long)>();
            foreach (var assetGuid in AssetDatabase.FindAssets($"{row.name} t:{row.type}"))
            {
                string path = AssetDatabase.GUIDToAssetPath(assetGuid);
                if (IsFromPackage(path)) continue;
                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (obj == null || obj.name != row.name || obj.GetType().Name != row.type) continue;
                    if (obj is Material && !AssetDatabase.IsMainAsset(obj)) continue;
                    // Same name is not enough for images: require the same pixel size when it is known.
                    if (row.size != Vector2Int.zero && EquipmentModuleTools.GetPixelSize(obj) != row.size) continue;
                    if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out string g, out long id))
                        result.Add((path, g, id));
                }
            }
            return result;
        }

        void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "Missing: asset was not exported and is unknown in this project → choose a replacement.\n" +
                "Same name: the package brought a copy of an asset this project already has → use the project's asset.",
                MessageType.Info);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Rescan")) Scan();
                _showUnresolved = GUILayout.Toggle(_showUnresolved, "Show missing without candidates", GUILayout.Width(230));
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var row in _rows)
            {
                if (!_showUnresolved && row.candidates.Count == 0) continue;
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUI.enabled = row.candidates.Count > 0;
                    row.apply = EditorGUILayout.Toggle(row.apply, GUILayout.Width(18));
                    GUI.enabled = true;
                    var style = new GUIStyle(EditorStyles.label) { normal = { textColor = row.missing ? new Color(1f, .45f, .35f) : EditorStyles.label.normal.textColor } };
                    EditorGUILayout.LabelField(row.missing ? "Missing" : "Same name", style, GUILayout.Width(75));
                    EditorGUILayout.LabelField($"{row.name} ({row.type})", GUILayout.Width(260));
                    if (row.candidates.Count == 0)
                        EditorGUILayout.LabelField("— no asset with this name in the project —");
                    else
                        row.choice = EditorGUILayout.Popup(row.choice, row.candidates.Select(c => c.path.Replace('/', '∕')).ToArray());
                }
            }
            EditorGUILayout.EndScrollView();

            int count = _rows.Count(r => r.apply && r.candidates.Count > 0);
            GUI.enabled = count > 0;
            if (GUILayout.Button($"Apply {count} remap(s)", GUILayout.Height(30))) Apply();
            GUI.enabled = true;
        }

        void Apply()
        {
            var map = _rows.Where(r => r.apply && r.candidates.Count > 0).ToDictionary(
                r => r.guid + ":" + r.fileID,
                r => r.candidates[Mathf.Clamp(r.choice, 0, r.candidates.Count - 1)]);

            int changedFiles = 0;
            foreach (var file in _files)
            {
                string text = File.ReadAllText(file);
                string replaced = EquipmentModuleTools.ReferenceRegex.Replace(text, m =>
                    map.TryGetValue(m.Groups[2].Value + ":" + m.Groups[1].Value, out var to)
                        ? $"fileID: {to.Item3}, guid: {to.Item2}"
                        : m.Value);
                if (replaced == text) continue;
                File.WriteAllText(file, replaced);
                changedFiles++;
            }
            AssetDatabase.Refresh();
            Debug.Log($"[Equipment] Remapped {map.Count} reference(s) in {changedFiles} file(s). " +
                      "Imported duplicates that are no longer referenced can now be deleted.");
            Scan();
        }
    }
}
