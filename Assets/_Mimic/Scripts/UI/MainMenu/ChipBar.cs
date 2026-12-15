using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The chapter filter chips over the Bestiary grid (demo .chips): All, then the number of each chapter it lists
// (MenuData.FoeChapters).
public class ChipBar : MonoBehaviour
{
    [SerializeField] private Chip _template;

    private UiRows<Chip> _chips;

    public void Set(UiContext ctx, MenuData lists, string filter, Action<string> pick)
    {
        if (_chips == null) _chips = new UiRows<Chip>(_template);
        var chapters = ctx.Data.Chapters;
        var shown = lists.FoeChapters;
        _chips.Get(0).Set(null, "All", filter == "", () => pick(""));
        for (int i = 0; i < shown.Count; i++)
        {
            var ch = chapters[shown[i]];
            string id = ch.Id;
            // the chapter's number alone, no icon: "Chapter N" on nine chips ran off the row
            _chips.Get(i + 1).Set(null, (shown[i] + 1).ToString(), filter == id, () => pick(id));
        }
        _chips.Trim(shown.Count + 1);
    }
}
