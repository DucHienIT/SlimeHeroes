using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

// Tools > Mimic > Designer: one window for game design. It edits the tables the game reads (through MimicDatabase),
// so what you see here is what a run plays. Every edit is undoable; Save writes the assets (Ctrl+S does too).
//   Items      Design (one item), Balance (all items side by side), Drops (reward and foe odds)
//   Roguelike  Mutations (the draft between waves), Rewards & loot (cards, rarity, drops, between waves),
//              Start kit (belly cells, growth order, starting items, tray)
//   Talents    Talents (the cards and their levels), Draw path & economy (the DRAW order, prices, coin income)
//   Check      every data problem, with a fix where one is obvious
// In Play mode a field edit is live (the game holds the assets' own rows) and Give puts an item in the tray.
// docs/Mimic/designer.md
public partial class MimicDesignerWindow : EditorWindow
{
    private enum Mode { Items, Roguelike, Talents, Check }
    private enum ItemTab { Design, Balance, Drops }
    private enum RunTab { Mutations, Rewards, StartKit }
    private enum TalentTab { Talents, DrawPath }

    private static readonly string[] ItemTabNames = { "Design", "Balance", "Drops" };
    private static readonly string[] RunTabNames = { "Mutations", "Rewards & loot", "Start kit" };
    private static readonly string[] TalentTabNames = { "Talents", "Draw path & economy" };
    private static readonly string[] RarityNames = { "Starter", "Common", "Rare", "Epic" };
    private const float ListWidth = 250f;
    private const float RowHeight = 38f;
    private const float WideLayout = 1140f;
    private const float PreviewWidth = 420f;

    [SerializeField] private Mode _mode;
    [SerializeField] private ItemTab _itemTab;
    [SerializeField] private RunTab _runTab;
    [SerializeField] private TalentTab _talentTab;
    [SerializeField] private string _selectedId;
    [SerializeField] private string _selectedMutation;
    [SerializeField] private string _selectedTalent;
    [SerializeField] private string _search = "";
    // -1 = every rarity.
    [SerializeField] private int _rarityFilter = -1;
    // -1 = every kind, -2 = no act, else an ActType.
    [SerializeField] private int _kindFilter = -1;
    [SerializeField] private int _crowd = 5;
    [SerializeField] private int _dropChapter;
    [SerializeField] private int _dropWave = 5;
    [SerializeField] private int _sortColumn = 1;
    [SerializeField] private bool _sortDescending;
    [SerializeField] private bool _hidePassives;

    private DesignData _data;
    private List<CheckIssue> _issues;
    private bool _issuesDirty = true;
    private Vector2 _listScroll, _editScroll, _previewScroll, _tableScroll;
    // Structural changes (add, delete, move, rename) run after the GUI pass, never in the middle of a layout.
    private readonly List<Action> _after = new List<Action>();
    // The asset the field helpers record before a change: the item table unless a section says otherwise.
    private UnityEngine.Object _target;

    [MenuItem("Tools/Mimic/Designer", false, 100)]
    public static void Open()
    {
        var w = GetWindow<MimicDesignerWindow>();
        w.minSize = new Vector2(760f, 480f);
        w.Show();
    }

    private void OnEnable()
    {
        titleContent = new GUIContent("Mimic Designer", EditorGUIUtility.IconContent("d_ScriptableObject Icon").image);
        Undo.undoRedoPerformed += OnUndoRedo;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        Load();
    }

    private void OnDisable()
    {
        Undo.undoRedoPerformed -= OnUndoRedo;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
    }

    private void OnFocus()
    {
        _data?.Refresh();
        _issuesDirty = true;
    }

    private void OnProjectChange()
    {
        _data?.Refresh();
        _issuesDirty = true;
        Repaint();
    }

    private void OnUndoRedo()
    {
        _issuesDirty = true;
        _data?.Reindex();
        if (_data?.Table != null && Selected() == null && _data.Items.Count > 0) _selectedId = _data.Items[0].Id;
        Repaint();
    }

    private void OnPlayModeChanged(PlayModeStateChange s)
    {
        if (s == PlayModeStateChange.EnteredPlayMode || s == PlayModeStateChange.EnteredEditMode) Load();
        Repaint();
    }

    // Repaint while playing so the Give buttons follow the run's phase.
    private void OnInspectorUpdate()
    {
        if (Application.isPlaying) Repaint();
    }

    private void Load()
    {
        _data = new DesignData();
        if (!_data.Load()) return;
        _issuesDirty = true;
        if (Selected() == null && _data.Items.Count > 0) _selectedId = _data.Items[0].Id;
        if (_data.MutationIndex(_selectedMutation) < 0 && _data.Mutations.Count > 0) _selectedMutation = _data.Mutations[0].Id;
        if (_data.TalentIndex(_selectedTalent) < 0 && _data.Talents.Count > 0) _selectedTalent = _data.Talents[0].Id;
    }

    private void OnGUI()
    {
        if (_data == null || _data.Table == null)
        {
            EditorGUILayout.HelpBox(_data?.Problem ?? "Tables not loaded.", MessageType.Error);
            if (GUILayout.Button("Reload")) Load();
            return;
        }
        if (_issuesDirty || _issues == null)
        {
            _issues = ItemChecks.Run(_data, Edit);
            RunChecks.Run(_data, _issues, Edit);
            _issues.Sort((x, y) => x.Level != y.Level ? x.Level.CompareTo(y.Level) : x.Area != y.Area ? x.Area.CompareTo(y.Area) : x.Item.CompareTo(y.Item));
            _issuesDirty = false;
        }
        _target = _data.Table;

        DrawToolbar();
        switch (_mode)
        {
            case Mode.Items:
                _itemTab = (ItemTab)SubTabs((int)_itemTab, ItemTabNames);
                if (_itemTab == ItemTab.Design) DrawDesignTab();
                else if (_itemTab == ItemTab.Balance) DrawBalanceTab();
                else DrawDropsTab();
                break;
            case Mode.Roguelike:
                _runTab = (RunTab)SubTabs((int)_runTab, RunTabNames);
                if (_runTab == RunTab.Mutations) DrawMutationsTab();
                else if (_runTab == RunTab.Rewards) DrawRewardsTab();
                else DrawStartKitTab();
                break;
            case Mode.Talents:
                _talentTab = (TalentTab)SubTabs((int)_talentTab, TalentTabNames);
                if (_talentTab == TalentTab.Talents) DrawTalentsTab();
                else DrawPathTab();
                break;
            case Mode.Check:
                DrawCheckTab();
                break;
        }

        if (_after.Count > 0)
        {
            var run = _after.ToArray();
            _after.Clear();
            foreach (var a in run) a();
            _issuesDirty = true;
            GUIUtility.keyboardControl = 0;
            Repaint();
        }
    }

    private void DrawToolbar()
    {
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            int errors = 0, warnings = 0;
            foreach (var i in _issues) if (i.Level == CheckLevel.Error) errors++; else warnings++;
            var names = new[]
            {
                "Items", "Roguelike", "Talents",
                errors > 0 ? "Check (" + errors + " errors)" : warnings > 0 ? "Check (" + warnings + ")" : "Check",
            };
            _mode = (Mode)GUILayout.Toolbar((int)_mode, names, EditorStyles.toolbarButton, GUILayout.Width(470f));
            GUILayout.FlexibleSpace();
            if (Application.isPlaying) GUILayout.Label("Play mode: edits are live and kept", EditorStyles.miniLabel);
            bool dirty = _data.AnyDirty();
            GUILayout.Label(dirty ? "Unsaved changes" : "Saved", EditorStyles.miniLabel);
            using (new EditorGUI.DisabledScope(!dirty))
                if (GUILayout.Button("Save", EditorStyles.toolbarButton, GUILayout.Width(50f))) _after.Add(() => Save(errors));
            if (GUILayout.Button(new GUIContent("Reload", "Re-read the tables and the art (after a bake, Build Catalogs or Refresh Belly Art)."),
                    EditorStyles.toolbarButton, GUILayout.Width(56f)))
                _after.Add(Load);
            if (GUILayout.Button(new GUIContent("Ping", "Show this mode's asset in the Project window."), EditorStyles.toolbarButton, GUILayout.Width(40f)))
                EditorGUIUtility.PingObject(_mode == Mode.Roguelike ? (_runTab == RunTab.Mutations ? (UnityEngine.Object)_data.MutationTable : _data.RulesAsset)
                    : _mode == Mode.Talents ? _data.TalentTable : _data.Table);
        }
    }

    private static int SubTabs(int current, string[] names)
    {
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            int n = GUILayout.Toolbar(current, names, EditorStyles.toolbarButton, GUILayout.Width(names.Length * 150f));
            GUILayout.FlexibleSpace();
            return n;
        }
    }

    // An item without its sprites throws in the belly (ItemView) and on the Items page (ItemArt): say so before it is written.
    private void Save(int errors)
    {
        if (errors > 0 && !EditorUtility.DisplayDialog("Save design tables",
                errors + " error(s) in the Check tab. An item without its icon or belly art breaks the Items page and the belly "
                + "until it is baked, a mutation id the code does not know throws when picked, and a dangling item id throws "
                + "when a foe drops it.\n\nSave anyway?", "Save anyway", "Cancel"))
        {
            _mode = Mode.Check;
            return;
        }
        _data.SaveAll();
    }

    // ---- edits ------------------------------------------------------------------------------------------------

    // Call before the value lands: x = Field(...) records _target, then the assignment is the recorded change.
    private void Record(string what)
    {
        var target = _target != null ? _target : _data.Table;
        Undo.RecordObject(target, string.IsNullOrEmpty(what) ? "Edit design" : what);
        EditorUtility.SetDirty(target);
        _issuesDirty = true;
    }

    private void Edit(string what, Action change) => Edit(_data.Table, what, change);

    private void Edit(UnityEngine.Object target, string what, Action change)
    {
        Undo.RecordObject(target, what);
        change();
        EditorUtility.SetDirty(target);
        _issuesDirty = true;
        _data.Reindex();
        Repaint();
    }

    // ---- shared panes -----------------------------------------------------------------------------------------

    private static bool Section(string key, string title)
    {
        string k = "Mimic.Designer." + key;
        bool open = SessionState.GetBool(k, true);
        EditorGUILayout.Space(4f);
        bool now = EditorGUILayout.BeginFoldoutHeaderGroup(open, title);
        EditorGUILayout.EndFoldoutHeaderGroup();
        if (now != open) SessionState.SetBool(k, now);
        return now;
    }

    // A plain list of rows (mutations, talents): icon, title, sub line, a strip colour; click selects.
    private string DrawRows(int count, Func<int, string> idOf, Func<int, Sprite> icon, Func<int, string> title, Func<int, string> sub,
        Func<int, Color> strip, CheckArea area, string selected)
    {
        _listScroll = EditorGUILayout.BeginScrollView(_listScroll, GUI.skin.box);
        for (int i = 0; i < count; i++)
        {
            var r = GUILayoutUtility.GetRect(ListWidth - 24f, RowHeight, GUILayout.ExpandWidth(true));
            string id = idOf(i);
            if (Event.current.type == EventType.Repaint)
            {
                if (id == selected) EditorGUI.DrawRect(r, DesignerStyle.Selection);
                EditorGUI.DrawRect(new Rect(r.x, r.y + 2f, 4f, r.height - 4f), strip(i));
            }
            DesignerStyle.DrawSprite(new Rect(r.x + 8f, r.y + 3f, 32f, 32f), icon(i));
            GUI.Label(new Rect(r.x + 46f, r.y + 3f, r.width - 50f, 18f), title(i), EditorStyles.boldLabel);
            GUI.Label(new Rect(r.x + 46f, r.y + 19f, r.width - 50f, 16f), sub(i), EditorStyles.miniLabel);
            if (HasError(area, i)) GUI.Label(new Rect(r.xMax - 22f, r.y + 3f, 20f, 20f), EditorGUIUtility.IconContent("console.erroricon.sml"));
            if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition))
            {
                selected = id;
                GUIUtility.keyboardControl = 0;
                Event.current.Use();
                Repaint();
            }
        }
        EditorGUILayout.EndScrollView();
        return selected;
    }

    private bool HasError(CheckArea area, int index)
    {
        foreach (var i in _issues) if (i.Area == area && i.Item == index && i.Level == CheckLevel.Error) return true;
        return false;
    }

    private void DrawIssues(CheckArea area, int index)
    {
        bool any = false;
        foreach (var i in _issues)
        {
            if (i.Area != area || i.Item != index) continue;
            if (!any) { EditorGUILayout.Space(4f); GUILayout.Label("Problems", EditorStyles.boldLabel); any = true; }
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.HelpBox(i.Text, i.Level == CheckLevel.Error ? MessageType.Error : MessageType.Warning);
                if (i.Fix != null && GUILayout.Button(i.FixLabel, GUILayout.Width(96f), GUILayout.Height(38f))) { var fix = i.Fix; _after.Add(() => fix()); }
            }
        }
    }

    // Moves row i of a list by `by` inside one recorded edit.
    private void MoveRow<T>(UnityEngine.Object target, List<T> rows, int i, int by)
    {
        int j = i + by;
        if (i < 0 || j < 0 || j >= rows.Count) return;
        Edit(target, "Move row", () =>
        {
            var x = rows[i];
            rows.RemoveAt(i);
            rows.Insert(j, x);
        });
    }

    private static string RarityName(int r) => r >= 0 && r < RarityNames.Length ? RarityNames[r] : "?" + r;

    // ---- fields: x = Field(label, x) records _target only when the value changes --------------------------------

    private float Float(string label, float v, string help = null, float width = 0f) => Float(new GUIContent(label, help), v, width);

    private float Float(GUIContent label, float v, float width = 0f)
    {
        EditorGUI.BeginChangeCheck();
        float old = EditorGUIUtility.labelWidth;
        if (width > 0f) EditorGUIUtility.labelWidth = width;
        float n = EditorGUILayout.FloatField(label, v);
        EditorGUIUtility.labelWidth = old;
        if (!EditorGUI.EndChangeCheck()) return v;
        Record(label.text);
        return Mathf.Max(0f, n);
    }

    // Stored as a share (0.35), shown as a percent (35).
    private float Percent(string label, float v, string help = null) => Percent(new GUIContent(label, help), v);

    private float Percent(GUIContent label, float v, float width = 0f)
    {
        EditorGUI.BeginChangeCheck();
        float n = width > 0f
            ? EditorGUILayout.FloatField(label, v * 100f, GUILayout.Width(width))
            : EditorGUILayout.FloatField(new GUIContent(label.text + " %", label.tooltip), v * 100f);
        if (!EditorGUI.EndChangeCheck()) return v;
        Record(label.text);
        return Mathf.Max(0f, n) / 100f;
    }

    private int Int(string label, int v, string help = null) => Int(new GUIContent(label, help), v);

    private int Int(GUIContent label, int v)
    {
        EditorGUI.BeginChangeCheck();
        int n = EditorGUILayout.IntField(label, v);
        if (!EditorGUI.EndChangeCheck()) return v;
        Record(label.text);
        return Mathf.Max(0, n);
    }

    // Clamped only when the designer changes it, so a value already out of range is never rewritten unrecorded.
    private int IntIn(string label, int v, int min, int max, string help = null)
    {
        int n = Int(label, v, help);
        return n == v ? v : Mathf.Clamp(n, min, max);
    }

    private float PercentUpTo1(string label, float v, string help = null)
    {
        float n = Percent(label, v, help);
        return n == v ? v : Mathf.Min(1f, n);
    }

    private bool Toggle(string label, bool v, string help = null)
    {
        EditorGUI.BeginChangeCheck();
        bool n = EditorGUILayout.Toggle(new GUIContent(label, help), v);
        if (!EditorGUI.EndChangeCheck()) return v;
        Record(label);
        return n;
    }

    private string Text(string label, string v, string help = null)
    {
        EditorGUI.BeginChangeCheck();
        string n = EditorGUILayout.TextField(new GUIContent(label, help), v ?? "");
        if (!EditorGUI.EndChangeCheck()) return v;
        Record(label);
        return n;
    }

    private string TextArea(string label, string v, string help = null)
    {
        v = v ?? "";
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.PrefixLabel(new GUIContent(label, help));
            GUILayout.FlexibleSpace();
            GUILayout.Label(v.Length + " / 80", v.Length > 80 ? EditorStyles.boldLabel : EditorStyles.miniLabel);
        }
        EditorGUI.BeginChangeCheck();
        string n = EditorGUILayout.TextArea(v, DesignerStyle.TextArea, GUILayout.MinHeight(34f));
        if (!EditorGUI.EndChangeCheck()) return v;
        Record(label);
        return n.Replace("\n", " ");
    }

    // A list of whole numbers in one text field: "3, 6, 10".
    private List<int> IntList(string label, List<int> v, string help = null)
    {
        string text = string.Join(", ", v);
        EditorGUI.BeginChangeCheck();
        string n = EditorGUILayout.DelayedTextField(new GUIContent(label, help), text);
        if (!EditorGUI.EndChangeCheck() || n == text) return v;
        var list = new List<int>();
        foreach (var part in n.Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries))
            if (int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out int x)) list.Add(Mathf.Max(0, x));
        Record(label);
        return list;
    }

    private static string Join(List<float> table, int from)
    {
        var parts = new List<string>();
        for (int i = from; i < table.Count; i++) parts.Add(table[i].ToString("0.##", CultureInfo.InvariantCulture));
        return string.Join(", ", parts);
    }

    private static string Pct(float v) => (v * 100f).ToString("0", CultureInfo.InvariantCulture) + "%";

    private static string Pct0(float v) => v <= 0f ? "-" : (v * 100f).ToString(v < 0.1f ? "0.0" : "0", CultureInfo.InvariantCulture) + "%";

    private static string N(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);
}

// The window's own chrome (editor only, not the game's look: CODE_RULES 4 is about runtime colours).
public static class DesignerStyle
{
    public static Color Selection => EditorGUIUtility.isProSkin ? new Color(0.17f, 0.36f, 0.53f) : new Color(0.55f, 0.72f, 0.95f);
    public static Color EmptyCell => EditorGUIUtility.isProSkin ? new Color(0.16f, 0.16f, 0.16f) : new Color(0.72f, 0.72f, 0.72f);
    public static Color OpenCell => EditorGUIUtility.isProSkin ? new Color(0.36f, 0.31f, 0.24f) : new Color(0.86f, 0.8f, 0.68f);
    public static Color CellEdge => EditorGUIUtility.isProSkin ? new Color(0.08f, 0.08f, 0.08f) : new Color(0.45f, 0.45f, 0.45f);
    public static Color Bar => EditorGUIUtility.isProSkin ? new Color(0.25f, 0.5f, 0.3f, 0.55f) : new Color(0.45f, 0.8f, 0.5f, 0.55f);
    public static Color Heat => EditorGUIUtility.isProSkin ? new Color(0.85f, 0.55f, 0.15f) : new Color(0.95f, 0.6f, 0.2f);
    public static Color RowAlt => EditorGUIUtility.isProSkin ? new Color(1f, 1f, 1f, 0.03f) : new Color(0f, 0f, 0f, 0.04f);
    public static Color Neutral => EditorGUIUtility.isProSkin ? new Color(0.45f, 0.45f, 0.45f) : new Color(0.6f, 0.6f, 0.6f);

    private static readonly Color[] RarityColors =
    {
        new Color(0.55f, 0.55f, 0.55f), new Color(0.35f, 0.75f, 0.35f), new Color(0.25f, 0.55f, 1f), new Color(0.7f, 0.35f, 1f),
    };

    public static Color Rarity(int r) => r >= 0 && r < RarityColors.Length ? RarityColors[r] : Color.red;

    public static void DrawSprite(Rect r, Sprite s)
    {
        if (s == null)
        {
            GUI.Box(r, "?");
            return;
        }
        Texture2D tex;
        Rect tr;
        try
        {
            tex = s.texture;
            tr = s.textureRect;
        }
        catch (Exception)
        {
            var preview = AssetPreview.GetAssetPreview(s);
            if (preview != null) GUI.DrawTexture(r, preview, ScaleMode.ScaleToFit);
            return;
        }
        if (tex == null || tr.width <= 0f || tr.height <= 0f) return;
        var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
        float aspect = tr.width / tr.height;
        Rect fit = r;
        if (aspect > r.width / r.height)
        {
            float h = r.width / aspect;
            fit = new Rect(r.x, r.y + (r.height - h) / 2f, r.width, h);
        }
        else
        {
            float w = r.height * aspect;
            fit = new Rect(r.x + (r.width - w) / 2f, r.y, w, r.height);
        }
        GUI.DrawTextureWithTexCoords(fit, tex, uv);
    }

    private static GUIStyle _wrap;
    public static GUIStyle Wrap => _wrap ?? (_wrap = new GUIStyle(EditorStyles.label) { wordWrap = true });

    private static GUIStyle _miniWrap;
    public static GUIStyle MiniWrap => _miniWrap ?? (_miniWrap = new GUIStyle(EditorStyles.miniLabel) { wordWrap = true });

    private static GUIStyle _textArea;
    public static GUIStyle TextArea => _textArea ?? (_textArea = new GUIStyle(EditorStyles.textArea) { wordWrap = true });

    private static GUIStyle _title;
    public static GUIStyle Title => _title ?? (_title = new GUIStyle(EditorStyles.boldLabel) { fontSize = 16 });

    private static GUIStyle _cell;
    public static GUIStyle Cell => _cell ?? (_cell = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleRight, padding = new RectOffset(2, 4, 0, 0) });

    private static GUIStyle _cellLeft;
    public static GUIStyle CellLeft => _cellLeft ?? (_cellLeft = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleLeft, padding = new RectOffset(4, 2, 0, 0) });

    private static GUIStyle _centre;
    public static GUIStyle Centre => _centre ?? (_centre = new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleCenter });

    private static GUIStyle _columnHead;
    public static GUIStyle ColumnHead => _columnHead ?? (_columnHead = new GUIStyle(EditorStyles.miniBoldLabel)
        { alignment = TextAnchor.LowerCenter, wordWrap = true, clipping = TextClipping.Clip });

    private static GUIStyle _header;
    public static GUIStyle Header => _header ?? (_header = new GUIStyle(EditorStyles.miniButton) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold });
}
