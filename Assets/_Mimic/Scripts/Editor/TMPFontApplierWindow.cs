using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;

// Tools > Mimic > Apply TMP Font - bulk-assigns one TMP font asset to every TMP_Text inside every
// prefab under a folder, recursively, children and nested prefabs included.
//
// The rule that makes it safe to run twice: a text that belongs to a nested prefab is written in
// the prefab that OWNS it, not overridden in the parent. The queue therefore grows while it is
// walked - a nested source living outside the chosen folder is pulled in and processed like any
// other prefab - which is what "no prefab left out" actually means. Prefab assets are not
// undoable, so Preview first and commit before Apply.
public class TMPFontApplierWindow : EditorWindow
{
    private enum MaterialMode
    {
        FontDefault = 0,   // the new font's own material - the safe default
        KeepExisting = 1,  // leave the material alone (TMP still swaps one whose atlas mismatches)
        CustomPreset = 2,  // one authored material preset for every text touched
    }

    private enum NestedMode
    {
        EditSourcePrefab = 0, // recommended: write the source, clear any override on the instance
        OverrideInPlace = 1,  // stay inside the folder, override the nested instance instead
    }

    private struct Row
    {
        public string Path;
        public int Count;
        public bool PulledIn; // reached through a nested prefab, not found under the folder
        public bool Skipped;  // outside Assets/, so not writable
    }

    private const string FontKey = "TD.TMPFontApplier.Font";
    private const string PresetKey = "TD.TMPFontApplier.Preset";
    private const string FolderKey = "TD.TMPFontApplier.Folder";

    // Both halves of what a TMP label draws with. Reverting one without the other leaves a text
    // pointing at the new font through an atlas the old material still names.
    private static readonly string[] FontProperties = { "m_fontAsset", "m_sharedMaterial" };

    [SerializeField] private TMP_FontAsset _font;
    [SerializeField] private Material _preset;
    [SerializeField] private TMP_FontAsset _onlyFont;
    [SerializeField] private string _folder = "Assets";
    [SerializeField] private bool _filterByFont;
    [SerializeField] private MaterialMode _materialMode = MaterialMode.FontDefault;
    [SerializeField] private NestedMode _nestedMode = NestedMode.EditSourcePrefab;
    [SerializeField] private bool _ignoreFontWarnings;

    private readonly List<Row> _rows = new List<Row>();
    private Vector2 _scroll;
    private string _summary = string.Empty;
    private bool _lastWasPreview = true;
    private TMP_FontAsset _checkedFont;
    private string _fontIssue;

    [MenuItem("Tools/Mimic/Apply TMP Font...")]
    private static void Open()
    {
        Show(null);
    }

    [MenuItem("Assets/Mimic/Apply TMP Font to Prefabs...", false, 30)]
    private static void OpenFromProject()
    {
        Show(SelectedFolder());
    }

    [MenuItem("Assets/Mimic/Apply TMP Font to Prefabs...", true)]
    private static bool OpenFromProjectValidate()
    {
        return !string.IsNullOrEmpty(SelectedFolder());
    }

    private static void Show(string folder)
    {
        TMPFontApplierWindow window = GetWindow<TMPFontApplierWindow>(true, "Apply TMP Font", true);
        window.minSize = new Vector2(480f, 430f);
        if (!string.IsNullOrEmpty(folder))
        {
            window._folder = folder;
            window._rows.Clear();
            window._summary = string.Empty;
        }
        window.Show();
    }

    private static string SelectedFolder()
    {
        Object selection = Selection.activeObject;
        if (selection == null) return null;

        string path = AssetDatabase.GetAssetPath(selection);
        return AssetDatabase.IsValidFolder(path) ? path : null;
    }

    private void OnEnable()
    {
        TMP_FontAsset font = LoadPref<TMP_FontAsset>(FontKey);
        if (font != null) _font = font;

        Material preset = LoadPref<Material>(PresetKey);
        if (preset != null) _preset = preset;

        string folder = EditorPrefs.GetString(FolderKey, string.Empty);
        if (AssetDatabase.IsValidFolder(folder)) _folder = folder;
    }

    private void OnDisable()
    {
        SavePref(FontKey, _font);
        SavePref(PresetKey, _preset);
        EditorPrefs.SetString(FolderKey, _folder == null ? string.Empty : _folder);
    }

    private static T LoadPref<T>(string key) where T : Object
    {
        string guid = EditorPrefs.GetString(key, string.Empty);
        if (string.IsNullOrEmpty(guid)) return null;

        string path = AssetDatabase.GUIDToAssetPath(guid);
        return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<T>(path);
    }

    private static void SavePref(string key, Object asset)
    {
        string path = asset == null ? string.Empty : AssetDatabase.GetAssetPath(asset);
        string guid = string.IsNullOrEmpty(path) ? string.Empty : AssetDatabase.AssetPathToGUID(path);
        EditorPrefs.SetString(key, guid);
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("Font", EditorStyles.boldLabel);
        _font = (TMP_FontAsset)EditorGUILayout.ObjectField(
            new GUIContent("Font Asset", "The font every matching TMP_Text ends up on."),
            _font, typeof(TMP_FontAsset), false);

        _materialMode = (MaterialMode)EditorGUILayout.EnumPopup(
            new GUIContent("Material", "Font Default resets each label to the new font's material - the right " +
                "choice unless the prefabs share one authored preset. Keep Existing preserves outline and " +
                "gradient presets, but TMP still swaps a material whose atlas does not match the new font."),
            _materialMode);

        if (_materialMode == MaterialMode.CustomPreset)
        {
            EditorGUI.indentLevel++;
            _preset = (Material)EditorGUILayout.ObjectField("Preset", _preset, typeof(Material), false);
            if (_preset != null && _font != null && _preset.mainTexture != _font.atlasTexture)
            {
                EditorGUILayout.HelpBox(
                    "This preset does not use the chosen font's atlas - the text would render the wrong glyphs.",
                    MessageType.Warning);
            }
            EditorGUI.indentLevel--;
        }

        EditorGUILayout.Space(6f);
        EditorGUILayout.LabelField("Scope", EditorStyles.boldLabel);

        Object folderAsset = string.IsNullOrEmpty(_folder) ? null : AssetDatabase.LoadAssetAtPath<Object>(_folder);
        EditorGUI.BeginChangeCheck();
        folderAsset = EditorGUILayout.ObjectField(
            new GUIContent("Folder", "Every prefab under here, subfolders included."),
            folderAsset, typeof(DefaultAsset), false);
        if (EditorGUI.EndChangeCheck())
        {
            string picked = folderAsset == null ? string.Empty : AssetDatabase.GetAssetPath(folderAsset);
            if (AssetDatabase.IsValidFolder(picked)) _folder = picked;
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField(" ", _folder, EditorStyles.miniLabel);

            string selected = SelectedFolder();
            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(selected)))
            {
                if (GUILayout.Button("Use Selection", GUILayout.Width(110f))) _folder = selected;
            }

            if (GUILayout.Button("Browse", GUILayout.Width(70f)))
            {
                string absolute = EditorUtility.OpenFolderPanel("Folder of prefabs", _folder, string.Empty);
                if (!string.IsNullOrEmpty(absolute))
                {
                    string relative = ToProjectPath(absolute);
                    if (AssetDatabase.IsValidFolder(relative)) _folder = relative;
                    else EditorUtility.DisplayDialog("Apply TMP Font", "Pick a folder inside this project's Assets.", "OK");
                }
            }
        }

        _nestedMode = (NestedMode)EditorGUILayout.EnumPopup(
            new GUIContent("Nested Prefabs", "Edit Source Prefab writes the font where the text actually lives " +
                "and clears the override on the instance - it will follow a nested prefab out of the folder to " +
                "do so. Override In Place never touches a prefab outside the folder."),
            _nestedMode);

        _filterByFont = EditorGUILayout.Toggle(
            new GUIContent("Only Replace Font", "Off converts everything. On, only labels already using the named font are touched."),
            _filterByFont);
        if (_filterByFont)
        {
            EditorGUI.indentLevel++;
            _onlyFont = (TMP_FontAsset)EditorGUILayout.ObjectField("From", _onlyFont, typeof(TMP_FontAsset), false);
            EditorGUI.indentLevel--;
        }

        EditorGUILayout.Space(8f);
        DrawFontWarnings();

        bool ready = _font != null && AssetDatabase.IsValidFolder(_folder)
                     && (string.IsNullOrEmpty(_fontIssue) || _ignoreFontWarnings);
        bool canPreview = _font != null && AssetDatabase.IsValidFolder(_folder);
        using (new EditorGUILayout.HorizontalScope())
        {
            // Preview writes nothing, so a font that fails the check can still be measured.
            using (new EditorGUI.DisabledScope(!canPreview))
            {
                if (GUILayout.Button("Preview", GUILayout.Height(28f))) Run(true);
            }

            using (new EditorGUI.DisabledScope(!ready))
            {
                Color background = GUI.backgroundColor;
                GUI.backgroundColor = new Color(0.45f, 0.85f, 0.4f);
                bool apply = GUILayout.Button("Apply", GUILayout.Height(28f));
                GUI.backgroundColor = background;
                if (apply && Confirm()) Run(false);
            }
        }

        if (!canPreview)
        {
            EditorGUILayout.HelpBox("Pick a font asset and a folder inside the project.", MessageType.Info);
        }
        else if (ready)
        {
            EditorGUILayout.HelpBox(
                "Prefab assets are not undoable - run Preview first, and commit before Apply.",
                MessageType.None);
        }

        if (!string.IsNullOrEmpty(_summary))
        {
            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField(_lastWasPreview ? "Preview" : "Applied", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(_summary, EditorStyles.wordWrappedLabel);
        }

        if (_rows.Count == 0) return;

        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        for (int i = 0; i < _rows.Count; i++)
        {
            Row row = _rows[i];
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(RowLabel(row), EditorStyles.linkLabel))
                {
                    Object asset = AssetDatabase.LoadAssetAtPath<Object>(row.Path);
                    if (asset != null) EditorGUIUtility.PingObject(asset);
                }
                GUILayout.FlexibleSpace();
            }
        }
        EditorGUILayout.EndScrollView();
    }

    // The check this tool was missing the first time it ran: a font asset with no glyphs is not a
    // font swap, it is 121 labels rendering nothing. TMP answers a missing glyph by walking the
    // fallback chain, which ends at TMP_Settings.defaultFontAsset - so a broken asset there turns
    // every gap into an UnassignedReferenceException instead of a blank word.
    private void DrawFontWarnings()
    {
        if (_checkedFont != _font)
        {
            _checkedFont = _font;
            _fontIssue = FontIssue(_font);
        }

        if (!string.IsNullOrEmpty(_fontIssue))
        {
            EditorGUILayout.HelpBox(_fontIssue, MessageType.Error);
            _ignoreFontWarnings = EditorGUILayout.ToggleLeft(
                "Apply anyway - I know this font is incomplete", _ignoreFontWarnings);
        }
        else
        {
            _ignoreFontWarnings = false;
        }

        TMP_FontAsset fallback = TMP_Settings.defaultFontAsset;
        if (fallback != null && fallback.material == null)
        {
            EditorGUILayout.HelpBox(
                "TMP's default font (" + fallback.name + ") has a broken material reference. Any glyph missing " +
                "from a label's own font throws UnassignedReferenceException instead of falling back. Fix that " +
                "asset before relying on fallbacks.",
                MessageType.Warning);
        }
    }

    private static string FontIssue(TMP_FontAsset font)
    {
        if (font == null) return null;

        if (font.material == null)
            return "'" + font.name + "' has no material - every label assigned to it would render nothing.";

        // A dynamic font with its TTF still attached rasterises what it is missing on demand, so
        // only a static atlas (or a dynamic one whose source file is gone) can actually come up short.
        bool canGrow = font.atlasPopulationMode == AtlasPopulationMode.Dynamic && font.sourceFontFile != null;
        if (canGrow) return null;

        int missing = 0;
        for (char c = ' '; c <= '~'; c++)
        {
            if (!font.HasCharacter(c)) missing++;
        }
        if (missing == 0) return null;

        string why = font.atlasPopulationMode == AtlasPopulationMode.Dynamic
            ? " Its atlas is Dynamic but its source font file is missing, so it cannot add them either."
            : " Its atlas is Static, so it will never gain them.";

        return "'" + font.name + "' is missing " + missing + " of the 95 printable ASCII characters (it carries "
               + font.characterTable.Count + ")." + why;
    }

    private static string RowLabel(Row row)
    {
        if (row.Skipped) return row.Path + "  (skipped - outside Assets)";

        string count = row.Count + (row.Count == 1 ? " text" : " texts");
        return row.Path + "  (" + count + (row.PulledIn ? ", nested source" : string.Empty) + ")";
    }

    private bool Confirm()
    {
        string nested = _nestedMode == NestedMode.EditSourcePrefab
            ? "\n\nNested prefab sources outside that folder will be edited too."
            : string.Empty;

        return EditorUtility.DisplayDialog(
            "Apply TMP Font",
            "Assign '" + _font.name + "' to every TMP_Text in the prefabs under\n" + _folder + nested +
            "\n\nThis writes prefab assets and cannot be undone.",
            "Apply", "Cancel");
    }

    private static string ToProjectPath(string absolute)
    {
        string root = Application.dataPath.Replace('\\', '/');
        string picked = absolute.Replace('\\', '/');
        if (picked == root) return "Assets";

        return picked.StartsWith(root + "/") ? "Assets" + picked.Substring(root.Length) : picked;
    }

    private void Run(bool dryRun)
    {
        _rows.Clear();
        _summary = string.Empty;
        _lastWasPreview = dryRun;

        List<string> queue = new List<string>();
        HashSet<string> seen = new HashSet<string>();
        HashSet<string> inFolder = new HashSet<string>();

        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { _folder });
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (string.IsNullOrEmpty(path)) continue;

            inFolder.Add(path);
            if (seen.Add(path)) queue.Add(path);
        }

        if (queue.Count == 0)
        {
            _summary = "No prefab under " + _folder + ".";
            return;
        }

        int prefabsTouched = 0;
        int textsTouched = 0;
        int scanned = 0;
        bool cancelled = false;

        try
        {
            // Indexed, not foreach: ProcessPrefab appends nested sources to this same list and they
            // have to be walked in this pass, not left for a second run.
            for (int i = 0; i < queue.Count; i++)
            {
                string path = queue[i];
                if (EditorUtility.DisplayCancelableProgressBar(
                        dryRun ? "Previewing font change" : "Applying font",
                        path, (float)i / queue.Count))
                {
                    cancelled = true;
                    break;
                }

                scanned++;

                // A nested source can live in a package, where the prefab file is not writable.
                if (!path.StartsWith("Assets/"))
                {
                    _rows.Add(new Row { Path = path, Skipped = true });
                    continue;
                }

                int touched = ProcessPrefab(path, dryRun, queue, seen);
                if (touched <= 0) continue;

                prefabsTouched++;
                textsTouched += touched;
                _rows.Add(new Row { Path = path, Count = touched, PulledIn = !inFolder.Contains(path) });
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            if (!dryRun)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
        }

        _summary = (cancelled ? "Cancelled. " : string.Empty)
                   + scanned + " of " + queue.Count + " prefabs scanned, "
                   + prefabsTouched + " changed, " + textsTouched + " text components "
                   + (dryRun ? "would be written." : "written.");
        Debug.Log("[TMP Font] " + _summary);
        Repaint();
    }

    private int ProcessPrefab(string path, bool dryRun, List<string> queue, HashSet<string> seen)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        if (root == null) return 0;

        int touched = 0;
        try
        {
            // true: a panel authored inactive is exactly the case this tool exists for.
            TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                TMP_Text text = texts[i];
                if (text == null) continue;
                if (_filterByFont && text.font != _onlyFont) continue;

                // Inside prefab contents only a nested prefab reads as an instance - the prefab's
                // own objects do not - so this is the test for "somebody else owns this text".
                bool nested = PrefabUtility.IsPartOfPrefabInstance(text);
                if (nested && _nestedMode == NestedMode.EditSourcePrefab)
                {
                    Object source = PrefabUtility.GetCorrespondingObjectFromSource(text);
                    string sourcePath = source == null ? null : AssetDatabase.GetAssetPath(source);
                    if (!string.IsNullOrEmpty(sourcePath) && seen.Add(sourcePath)) queue.Add(sourcePath);

                    // The source is about to carry the new font, so an override here would only pin
                    // the old value back on top of it.
                    if (ClearOverrides(text)) touched++;
                    continue;
                }

                if (Apply(text)) touched++;
            }

            if (touched > 0 && !dryRun) PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        return touched;
    }

    private bool Apply(TMP_Text text)
    {
        bool changed = false;

        if (text.font != _font)
        {
            text.font = _font;
            changed = true;
        }

        Material wanted = WantedMaterial();
        if (wanted != null && text.fontSharedMaterial != wanted)
        {
            text.fontSharedMaterial = wanted;
            changed = true;
        }

        if (changed) EditorUtility.SetDirty(text);
        return changed;
    }

    private Material WantedMaterial()
    {
        switch (_materialMode)
        {
            case MaterialMode.CustomPreset: return _preset;
            case MaterialMode.KeepExisting: return null;
            default: return _font == null ? null : _font.material;
        }
    }

    private static bool ClearOverrides(TMP_Text text)
    {
        bool reverted = false;
        for (int i = 0; i < FontProperties.Length; i++)
        {
            // A fresh SerializedObject per property: RevertPropertyOverride writes straight to the
            // instance, which leaves anything else read off the same object stale.
            SerializedObject serialized = new SerializedObject(text);
            SerializedProperty property = serialized.FindProperty(FontProperties[i]);
            if (property == null || !property.prefabOverride) continue;

            PrefabUtility.RevertPropertyOverride(property, InteractionMode.AutomatedAction);
            reverted = true;
        }

        return reverted;
    }
}
