using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// The Talents mode: the talent cards (Talents.asset rows: text, value per level, max level, grade) and the DRAW path
// (Talents.asset _drawPath: the fixed order the Talents page hands levels out in, step k costing
// Meta.TalentCostBase + TalentCostStep x k), with the coin income that pays for it (ChapterManager.WaveReward / WinReward).
public partial class MimicDesignerWindow
{
    private static readonly string[] GradeNames = { "Common", "Rare", "Epic" };

    // Selected step of the draw path, -1 = none.
    [SerializeField] private int _selectedStep = -1;
    private Vector2 _pathScroll;

    // ---- Talents ----------------------------------------------------------------------------------------------

    private void DrawTalentsTab()
    {
        var rows = _data.Talents;
        int index = _data.TalentIndex(_selectedTalent);
        using (new EditorGUILayout.HorizontalScope())
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(ListWidth)))
            {
                _selectedTalent = DrawRows(rows.Count, i => rows[i].Id, i => _data.IconOf("talent", rows[i].Id), i => rows[i].Name,
                    i => rows[i].Id + "  " + GradeNames[Mathf.Clamp((int)rows[i].Grade, 0, 2)] + "  max " + rows[i].Max
                         + "  " + Fmt.Value(rows[i].Per * rows[i].Max, rows[i].Pct),
                    i => _data.GradeColor(rows[i].Grade), CheckArea.Talents, _selectedTalent);
                using (new EditorGUILayout.HorizontalScope())
                {
                    var free = new List<TalentInfo>();
                    foreach (var t in TalentInfos.All) if (_data.TalentIndex(t.Id) < 0) free.Add(t);
                    using (new EditorGUI.DisabledScope(free.Count == 0))
                        if (GUILayout.Button(new GUIContent("New", free.Count == 0
                                ? "Every talent the code reads is in the table. A new effect needs code first (TalentEffects + where it acts)."
                                : "Add a talent the code reads but the table does not have.")))
                        {
                            var menu = new GenericMenu();
                            foreach (var t in free)
                            {
                                var info = t;
                                menu.AddItem(new GUIContent(info.Id), false, () => _after.Add(() => AddTalent(info)));
                            }
                            menu.ShowAsContext();
                        }
                    using (new EditorGUI.DisabledScope(index < 0))
                    {
                        if (GUILayout.Button("Delete")) _after.Add(DeleteTalent);
                        if (GUILayout.Button(new GUIContent("▲", "Order of the Talents page grid"), GUILayout.Width(24f)))
                            _after.Add(() => MoveRow(_data.TalentTable, rows, _data.TalentIndex(_selectedTalent), -1));
                        if (GUILayout.Button("▼", GUILayout.Width(24f))) _after.Add(() => MoveRow(_data.TalentTable, rows, _data.TalentIndex(_selectedTalent), 1));
                    }
                }
                GUILayout.Label(rows.Count + " talents, " + _data.DrawPath.Count + " draws", EditorStyles.centeredGreyMiniLabel);
            }
            if (index < 0)
            {
                GUILayout.Label("Select a talent on the left.", EditorStyles.centeredGreyMiniLabel);
                return;
            }
            var d = rows[index];
            bool wide = position.width >= WideLayout;
            _editScroll = EditorGUILayout.BeginScrollView(_editScroll);
            if (!wide) DrawTalentPreview(d, index);
            DrawTalentEditor(d);
            EditorGUILayout.EndScrollView();
            if (wide)
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(PreviewWidth)))
                {
                    _previewScroll = EditorGUILayout.BeginScrollView(_previewScroll);
                    DrawTalentPreview(d, index);
                    EditorGUILayout.EndScrollView();
                }
        }
    }

    private void DrawTalentEditor(TalentDef d)
    {
        EditorGUIUtility.labelWidth = 170f;
        _target = _data.TalentTable;
        var info = TalentInfos.Of(d.Id);
        if (Section("tal.card", "Card"))
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField(new GUIContent("Id", "The id TalentEffects reads. It can not be renamed: the code switches on it."),
                    new GUIContent(d.Id + (info == null ? "   (no code reads it)" : "")));
                if (info != null) EditorGUILayout.LabelField(" ", info.Does, DesignerStyle.MiniWrap);
                d.Name = Text("Name", d.Name, "Shown on the talent card.");
                d.Desc = TextArea("Description", d.Desc, "{v} becomes value per level x level (with % when Percent is on). {s} becomes s unless the value is 1: \"{v} free item{s}\".");
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.PrefixLabel(new GUIContent("Grade", "The card's frame colour and star count on the Talents page (MimicPalette grades)."));
                    int g = GUILayout.Toolbar(Mathf.Clamp((int)d.Grade, 0, 2), GradeNames);
                    if (g != (int)d.Grade) { Record("Talent grade"); d.Grade = (TalentGrade)g; }
                    var swatch = GUILayoutUtility.GetRect(18f, 18f, GUILayout.ExpandWidth(false));
                    if (Event.current.type == EventType.Repaint) EditorGUI.DrawRect(swatch, _data.GradeColor(d.Grade));
                }
            }
        if (Section("tal.value", "Value"))
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                d.Pct = Toggle("Percent", d.Pct, "On: the value is a share (0.03 shows as 3%). " + (info == null ? "" : info.Share
                    ? "The code reads this one as a share." : "The code reads this one as a count."));
                d.Per = d.Pct ? Percent("Per level", d.Per, "Added each level.") : Float("Per level", d.Per, "Added each level." + (info != null && info.Whole ? " The code rounds it." : ""));
                d.Max = IntIn("Max level", d.Max, 1, 99, "Levels the draw path hands out (it must list this talent this many times).");
                EditorGUILayout.LabelField("At max level", Fmt.Value(d.Per * d.Max, d.Pct));
            }
        if (Section("tal.levels", "Per level"))
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                var steps = StepsOf(d.Id);
                var meta = _data.Rules.Meta;
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("Lv", EditorStyles.miniBoldLabel, GUILayout.Width(26f));
                    GUILayout.Label("Card text", EditorStyles.miniBoldLabel);
                    GUILayout.Label("Draw", EditorStyles.miniBoldLabel, GUILayout.Width(44f));
                    GUILayout.Label("Price", EditorStyles.miniBoldLabel, GUILayout.Width(50f));
                    GUILayout.Label("Spent by then", EditorStyles.miniBoldLabel, GUILayout.Width(90f));
                }
                var spent = SpentBefore();
                for (int l = 1; l <= d.Max; l++)
                {
                    int step = l - 1 < steps.Count ? steps[l - 1] : -1;
                    var rect = EditorGUILayout.BeginHorizontal();
                    if (l % 2 == 0 && Event.current.type == EventType.Repaint) EditorGUI.DrawRect(rect, DesignerStyle.RowAlt);
                    GUILayout.Label(l.ToString(), GUILayout.Width(26f));
                    GUILayout.Label(Fmt.Talent(d, l), DesignerStyle.MiniWrap);
                    GUILayout.Label(step >= 0 ? "#" + (step + 1) : "never", DesignerStyle.Cell, GUILayout.Width(44f));
                    GUILayout.Label(step >= 0 ? meta.TalentCost(step).ToString() : "-", DesignerStyle.Cell, GUILayout.Width(50f));
                    GUILayout.Label(step >= 0 ? (spent[step] + meta.TalentCost(step)).ToString() : "-", DesignerStyle.Cell, GUILayout.Width(90f));
                    EditorGUILayout.EndHorizontal();
                }
            }
        _target = _data.Table;
        EditorGUIUtility.labelWidth = 0f;
    }

    private void DrawTalentPreview(TalentDef d, int index)
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                var icon = GUILayoutUtility.GetRect(72f, 72f, GUILayout.ExpandWidth(false));
                if (Event.current.type == EventType.Repaint) EditorGUI.DrawRect(new Rect(icon.x - 2f, icon.y - 2f, icon.width + 4f, icon.height + 4f), _data.GradeColor(d.Grade));
                DesignerStyle.DrawSprite(icon, _data.IconOf("talent", d.Id));
                using (new EditorGUILayout.VerticalScope())
                {
                    GUILayout.Label(d.Name, DesignerStyle.Title);
                    GUILayout.Label(GradeNames[Mathf.Clamp((int)d.Grade, 0, 2)] + ", " + d.Max + " levels", EditorStyles.miniLabel);
                    GUILayout.Label("Lv 1: " + Fmt.Talent(d, 1), DesignerStyle.MiniWrap);
                    GUILayout.Label("Lv " + d.Max + ": " + Fmt.Talent(d, d.Max), DesignerStyle.MiniWrap);
                }
            }
        }
        var steps = StepsOf(d.Id);
        if (steps.Count > 0)
        {
            var spent = SpentBefore();
            var meta = _data.Rules.Meta;
            int last = steps[Mathf.Min(steps.Count, d.Max) - 1];
            EditorGUILayout.Space(4f);
            GUILayout.Label("On the draw path", EditorStyles.boldLabel);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("First level at draw #" + (steps[0] + 1) + " (" + (spent[steps[0]] + meta.TalentCost(steps[0])) + " coins spent in all), max level at draw #"
                    + (last + 1) + " (" + (spent[last] + meta.TalentCost(last)) + " coins, about " + N(Clears(spent[last] + meta.TalentCost(last), 0)) + " clears of "
                    + _data.ChapterLabel(0) + ").", DesignerStyle.MiniWrap);
            }
        }
        DrawIssues(CheckArea.Talents, index);
        GUILayout.Label("Talents are snapshotted when a run starts: set levels with Tools > Mimic > Cheats > Talents, then start a run.", DesignerStyle.MiniWrap);
    }

    private void AddTalent(TalentInfo info)
    {
        var t = new TalentDef { Id = info.Id, Name = info.Id, Desc = "+{v}", Per = info.Share ? 0.02f : 1f, Max = 1, Pct = info.Share };
        Edit(_data.TalentTable, "New talent", () =>
        {
            _data.Talents.Add(t);
            _data.DrawPath.Add(t.Id);
        });
        _selectedTalent = t.Id;
    }

    private void DeleteTalent()
    {
        int i = _data.TalentIndex(_selectedTalent);
        if (i < 0) return;
        var t = _data.Talents[i];
        if (!EditorUtility.DisplayDialog("Delete talent", "Delete '" + t.Name + "' (" + t.Id + ") and its steps on the draw path? Saved levels stay in "
                + "players' saves but do nothing. Ctrl+Z puts it back.", "Delete", "Cancel")) return;
        Edit(_data.TalentTable, "Delete talent", () =>
        {
            _data.Talents.RemoveAt(i);
            _data.DrawPath.RemoveAll(x => x == t.Id);
        });
        _selectedTalent = _data.Talents.Count > 0 ? _data.Talents[Mathf.Clamp(i, 0, _data.Talents.Count - 1)].Id : null;
    }

    // The draw steps (0-based) that give this talent its levels, in order.
    private List<int> StepsOf(string id)
    {
        var list = new List<int>();
        var path = _data.DrawPath;
        for (int i = 0; i < path.Count; i++) if (path[i] == id) list.Add(i);
        return list;
    }

    // Coins spent on the steps before each step.
    private int[] SpentBefore()
    {
        var path = _data.DrawPath;
        var meta = _data.Rules.Meta;
        var spent = new int[path.Count + 1];
        for (int i = 0; i < path.Count; i++) spent[i + 1] = spent[i] + meta.TalentCost(i);
        return spent;
    }

    // ---- Draw path & economy ----------------------------------------------------------------------------------

    private void DrawPathTab()
    {
        var path = _data.DrawPath;
        var meta = _data.Rules.Meta;
        var spent = SpentBefore();
        using (new EditorGUILayout.HorizontalScope())
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(470f)))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("Draw path: " + path.Count + " draws, " + spent[path.Count] + " coins in all", EditorStyles.boldLabel);
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    bool has = _selectedStep >= 0 && _selectedStep < path.Count;
                    using (new EditorGUI.DisabledScope(!has))
                    {
                        if (GUILayout.Button(new GUIContent("▲", "Draw it one step earlier"), EditorStyles.miniButtonLeft, GUILayout.Width(28f))) _after.Add(() => MoveStep(-1));
                        if (GUILayout.Button(new GUIContent("▼", "Draw it one step later"), EditorStyles.miniButtonMid, GUILayout.Width(28f))) _after.Add(() => MoveStep(1));
                        if (GUILayout.Button(new GUIContent("Earlier x5"), EditorStyles.miniButtonMid)) _after.Add(() => MoveStep(-5));
                        if (GUILayout.Button(new GUIContent("Later x5"), EditorStyles.miniButtonRight)) _after.Add(() => MoveStep(5));
                    }
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button(new GUIContent("Level by level", "Rebuild: level 1 of every talent in table order, then level 2, and so on."), EditorStyles.miniButtonLeft))
                        _after.Add(() =>
                        {
                            if (EditorUtility.DisplayDialog("Rebuild the draw path", "Replace the whole draw path with level 1 of every talent, then level 2, and so on?", "Rebuild", "Cancel"))
                                Edit(_data.TalentTable, "Rebuild draw path", () => RunChecks.LevelByLevel(_data));
                        });
                    if (GUILayout.Button(new GUIContent("Fix counts", "Each talent exactly Max times: extras go, missing levels are added at the end."), EditorStyles.miniButtonRight))
                        _after.Add(() => Edit(_data.TalentTable, "Fix draw path", () => RunChecks.FixCounts(_data)));
                }
                DrawPathList(path, spent);
                GUILayout.Label("Each draw gives the next level of its talent. Players draw in this order only; the price grows with the step, "
                    + "whatever it gives. Click a row, then move it.", DesignerStyle.MiniWrap);
            }
            GUILayout.Space(12f);
            _previewScroll = EditorGUILayout.BeginScrollView(_previewScroll);
            DrawEconomy(spent);
            DrawIssues(CheckArea.DrawPath, -1);
            if (_selectedStep >= 0) DrawIssues(CheckArea.DrawPath, _selectedStep);
            EditorGUILayout.EndScrollView();
        }
    }

    private void DrawPathList(List<string> path, int[] spent)
    {
        var meta = _data.Rules.Meta;
        var level = new Dictionary<string, int>();
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.Label("#", EditorStyles.miniBoldLabel, GUILayout.Width(36f));
            GUILayout.Label("Talent", EditorStyles.miniBoldLabel, GUILayout.Width(200f));
            GUILayout.Label("Level", EditorStyles.miniBoldLabel, GUILayout.Width(50f));
            GUILayout.Label("Price", EditorStyles.miniBoldLabel, GUILayout.Width(50f));
            GUILayout.Label("Total", EditorStyles.miniBoldLabel, GUILayout.Width(70f));
        }
        _pathScroll = EditorGUILayout.BeginScrollView(_pathScroll, GUI.skin.box);
        for (int i = 0; i < path.Count; i++)
        {
            string id = path[i] ?? "";
            level.TryGetValue(id, out int lv);
            level[id] = ++lv;
            int t = _data.TalentIndex(id);
            var r = GUILayoutUtility.GetRect(440f, 24f, GUILayout.ExpandWidth(false));
            if (Event.current.type == EventType.Repaint)
            {
                if (i == _selectedStep) EditorGUI.DrawRect(r, DesignerStyle.Selection);
                else if ((i / 10) % 2 == 1) EditorGUI.DrawRect(r, DesignerStyle.RowAlt);
                if (t >= 0) EditorGUI.DrawRect(new Rect(r.x, r.y + 2f, 3f, r.height - 4f), _data.GradeColor(_data.Talents[t].Grade));
            }
            GUI.Label(new Rect(r.x + 6f, r.y, 30f, r.height), (i + 1).ToString(), EditorStyles.miniLabel);
            DesignerStyle.DrawSprite(new Rect(r.x + 36f, r.y + 2f, 20f, 20f), _data.IconOf("talent", id));
            GUI.Label(new Rect(r.x + 60f, r.y, 176f, r.height), t >= 0 ? _data.Talents[t].Name : "(unknown " + id + ")", DesignerStyle.CellLeft);
            bool over = t >= 0 && lv > _data.Talents[t].Max;
            GUI.Label(new Rect(r.x + 236f, r.y, 50f, r.height), over ? "skip" : t >= 0 ? lv + "/" + _data.Talents[t].Max : "-", DesignerStyle.Cell);
            GUI.Label(new Rect(r.x + 286f, r.y, 50f, r.height), meta.TalentCost(i).ToString(), DesignerStyle.Cell);
            GUI.Label(new Rect(r.x + 336f, r.y, 70f, r.height), (spent[i] + meta.TalentCost(i)).ToString(), DesignerStyle.Cell);
            if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition))
            {
                _selectedStep = i;
                if (Event.current.clickCount >= 2 && t >= 0) { _selectedTalent = id; _talentTab = TalentTab.Talents; }
                Event.current.Use();
                Repaint();
            }
        }
        EditorGUILayout.EndScrollView();
    }

    private void MoveStep(int by)
    {
        var path = _data.DrawPath;
        int i = _selectedStep, j = Mathf.Clamp(i + by, 0, path.Count - 1);
        if (i < 0 || i >= path.Count || i == j) return;
        Edit(_data.TalentTable, "Move draw step", () =>
        {
            var id = path[i];
            path.RemoveAt(i);
            path.Insert(j, id);
        });
        _selectedStep = j;
    }

    private void DrawEconomy(int[] spent)
    {
        var meta = _data.Rules.Meta;
        int total = spent[_data.DrawPath.Count];
        EditorGUIUtility.labelWidth = 190f;
        _target = _data.RulesAsset;
        GUILayout.Label("Price (Rules > Meta)", EditorStyles.boldLabel);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            meta.TalentCostBase = Int("First draw costs", meta.TalentCostBase, "Draw k (from 0) costs this + per draw x k.");
            meta.TalentCostStep = Int("Each draw costs more by", meta.TalentCostStep);
            var marks = new List<string>();
            int n = _data.DrawPath.Count;
            foreach (int s in new[] { 10, 25, 50, 75, 100 })
                if (s < n) marks.Add("draw " + s + ": " + spent[s] + " coins");
            marks.Add("all " + n + ": " + total + " coins");
            GUILayout.Label("Spent by " + string.Join(", ", marks) + ".", DesignerStyle.MiniWrap);
        }

        EditorGUILayout.Space(6f);
        GUILayout.Label("Coin income (Rules > Meta)", EditorStyles.boldLabel);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            meta.WaveCoinsBase = Float("Coins per wave", meta.WaveCoinsBase, "Wave n pays this + per wave x n, x the chapter's reward.");
            meta.WaveCoinsPer = Float("+ per wave number", meta.WaveCoinsPer);
            meta.BossCoins = Float("Boss wave bonus", meta.BossCoins);
            meta.WinCoins = Float("Chapter win", meta.WinCoins);
            meta.HardMul = Float("Nightmare x", meta.HardMul);
            meta.DoubleFromChapter = IntIn("Game-over x2 from chapter", meta.DoubleFromChapter, 1, _data.Chapters.Count + 1,
                "The result screen's x2 (a video pays the run's coins again) shows from this chapter on. One past the last chapter: never.");
            GUILayout.Label("Before the Gold Rush talent, chapter chests and level-up coins. The chapter's reward multiplier is on each chapter asset.", DesignerStyle.MiniWrap);
            EditorGUILayout.Space(4f);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Chapter", EditorStyles.miniBoldLabel, GUILayout.Width(150f));
                GUILayout.Label("x", EditorStyles.miniBoldLabel, GUILayout.Width(36f));
                GUILayout.Label("Full clear", EditorStyles.miniBoldLabel, GUILayout.Width(70f));
                GUILayout.Label("Nightmare", EditorStyles.miniBoldLabel, GUILayout.Width(70f));
                GUILayout.Label("Clears for all draws", EditorStyles.miniBoldLabel, GUILayout.Width(120f));
            }
            for (int c = 0; c < _data.Chapters.Count; c++)
            {
                int coins = ClearCoins(c, false);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(_data.ChapterLabel(c), GUILayout.Width(150f));
                    GUILayout.Label(N(_data.Chapters[c].Reward), DesignerStyle.Cell, GUILayout.Width(36f));
                    GUILayout.Label(coins.ToString(), DesignerStyle.Cell, GUILayout.Width(70f));
                    GUILayout.Label(ClearCoins(c, true).ToString(), DesignerStyle.Cell, GUILayout.Width(70f));
                    GUILayout.Label(coins > 0 ? N(Mathf.Round(total * 10f / coins) / 10f) : "-", DesignerStyle.Cell, GUILayout.Width(120f));
                }
            }
        }
        _target = _data.Table;
        EditorGUIUtility.labelWidth = 0f;
    }

    // Coins for clearing every wave of a chapter and winning it (ChapterManager.WaveReward / WinReward, no Purse).
    private int ClearCoins(int chapter, bool hard)
    {
        if (chapter < 0 || chapter >= _data.Chapters.Count) return 0;
        var ch = _data.Chapters[chapter];
        var meta = _data.Rules.Meta;
        float k = ch.Reward * (hard ? meta.HardMul : 1f);
        int coins = 0;
        for (int w = 1; w <= ch.Waves.Count; w++)
            coins += JsMath.Round((meta.WaveCoins(w) + (ch.Waves[w - 1].IsBoss ? meta.BossCoins : 0f)) * k);
        return coins + JsMath.Round(meta.WinCoins * k);
    }

    private float Clears(int coins, int chapter)
    {
        int per = ClearCoins(chapter, false);
        return per > 0 ? Mathf.Round(coins * 10f / per) / 10f : 0f;
    }
}
