using UnityEditor;
using UnityEngine;

// The Check mode: every problem of every table, errors first, grouped by where it is fixed. Open goes there.
public partial class MimicDesignerWindow
{
    private static readonly string[] AreaNames = { "Items", "Roguelike: mutations", "Roguelike: rewards & loot", "Roguelike: start kit", "Talents", "Talents: draw path" };

    private void DrawCheckTab()
    {
        int errors = 0, warnings = 0;
        foreach (var i in _issues) if (i.Level == CheckLevel.Error) errors++; else warnings++;
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            GUILayout.Label(errors + " errors, " + warnings + " warnings", EditorStyles.miniBoldLabel);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Check again", EditorStyles.toolbarButton, GUILayout.Width(90f)))
            {
                _data.Refresh();
                _issuesDirty = true;
            }
        }
        GUILayout.Label("Errors break the game (a missing sprite, an id the code does not know, a starting item on a closed cell). "
            + "Warnings are design smells. The EditMode suite (DataIntegrityTests) checks the same ids.", DesignerStyle.MiniWrap);
        _tableScroll = EditorGUILayout.BeginScrollView(_tableScroll);
        if (_issues.Count == 0) EditorGUILayout.HelpBox("Everything checks out.", MessageType.Info);
        foreach (var level in new[] { CheckLevel.Error, CheckLevel.Warning })
            for (int a = 0; a < AreaNames.Length; a++)
            {
                bool header = false;
                foreach (var issue in _issues)
                {
                    if (issue.Level != level || (int)issue.Area != a) continue;
                    if (!header)
                    {
                        EditorGUILayout.Space(4f);
                        GUILayout.Label(AreaNames[a] + (level == CheckLevel.Error ? " - errors" : " - warnings"), EditorStyles.boldLabel);
                        header = true;
                    }
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.HelpBox(issue.Text, level == CheckLevel.Error ? MessageType.Error : MessageType.Warning);
                        using (new EditorGUILayout.VerticalScope(GUILayout.Width(96f)))
                        {
                            if (GUILayout.Button("Open")) { var go = issue; _after.Add(() => OpenIssue(go)); }
                            if (issue.Fix != null && GUILayout.Button(issue.FixLabel)) { var fix = issue.Fix; _after.Add(() => fix()); }
                        }
                    }
                }
            }
        EditorGUILayout.EndScrollView();
    }

    private void OpenIssue(CheckIssue issue)
    {
        GUIUtility.keyboardControl = 0;
        switch (issue.Area)
        {
            case CheckArea.Items:
                if (issue.Item >= 0) Select(issue.Item);
                else { _mode = Mode.Items; _itemTab = ItemTab.Drops; }
                break;
            case CheckArea.Mutations:
                _mode = Mode.Roguelike; _runTab = RunTab.Mutations;
                if (issue.Item >= 0 && issue.Item < _data.Mutations.Count) _selectedMutation = _data.Mutations[issue.Item].Id;
                break;
            case CheckArea.Rewards: _mode = Mode.Roguelike; _runTab = RunTab.Rewards; break;
            case CheckArea.StartKit: _mode = Mode.Roguelike; _runTab = RunTab.StartKit; break;
            case CheckArea.Talents:
                _mode = Mode.Talents; _talentTab = TalentTab.Talents;
                if (issue.Item >= 0 && issue.Item < _data.Talents.Count) _selectedTalent = _data.Talents[issue.Item].Id;
                break;
            case CheckArea.DrawPath:
                _mode = Mode.Talents; _talentTab = TalentTab.DrawPath;
                if (issue.Item >= 0) _selectedStep = issue.Item;
                break;
        }
    }
}
