using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Mimic/Talent Table", fileName = "TalentTableAsset")]
public class TalentTableAsset : ScriptableObject
{
    [SerializeField] private List<TalentDef> _talents = new List<TalentDef>();
    // GameData.TalentPath: the order the Talents page draws cards in, each talent id exactly Max times.
    [SerializeField] private List<string> _drawPath = new List<string>();

    public List<TalentDef> Talents => _talents;
    public List<string> DrawPath => _drawPath;

#if UNITY_EDITOR
    // Level 1 of every talent in table order, then level 2, and so on.
    [ContextMenu("Reset Draw Path (level by level)")]
    private void ResetDrawPath()
    {
        UnityEditor.Undo.RecordObject(this, "Reset Draw Path");
        _drawPath = new List<string>();
        for (int level = 1; ; level++)
        {
            int added = 0;
            foreach (var t in _talents)
                if (level <= t.Max) { _drawPath.Add(t.Id); added++; }
            if (added == 0) break;
        }
        UnityEditor.EditorUtility.SetDirty(this);
    }

    private void OnValidate()
    {
        var counts = new Dictionary<string, int>();
        foreach (var id in _drawPath)
        {
            counts.TryGetValue(id ?? "", out int n);
            counts[id ?? ""] = n + 1;
        }
        foreach (var t in _talents)
        {
            counts.TryGetValue(t.Id, out int n);
            if (n != t.Max) Debug.LogWarning("[Talents] draw path holds " + t.Id + " " + n + " times, its Max is " + t.Max, this);
            counts.Remove(t.Id);
        }
        foreach (var id in counts.Keys) Debug.LogWarning("[Talents] draw path names an unknown talent '" + id + "'", this);
    }
#endif
}
