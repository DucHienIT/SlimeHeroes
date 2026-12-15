using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A drawn talent's details (the old menu's TalentDetailPopup): grade as name and frame colour (no
// stars: stars are an item's merge level), the level, what it does now and at the next level. Both
// numbers come from the level asked about, never from anything accumulated, so the card cannot promise
// a value the run does not apply.
public class TalentDialog : UiDialog
{
    [SerializeField] private Image _frame;
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _grade;
    [SerializeField] private TMP_Text _level;
    [SerializeField] private TMP_Text _now;
    [SerializeField] private TMP_Text _next;

    private static readonly string[] GradeNames = { "Common", "Rare", "Epic" };

    public void Show(TalentDef d)
    {
        int level = Ctx.Talents.LevelOf(d.Id);
        _frame.color = Ctx.Palette.Grade(d.Grade);
        _icon.sprite = Ctx.Icons.Get("talent", d.Id);
        _title.text = d.Name;
        _grade.text = GradeNames[(int)d.Grade];
        _level.text = "Level " + level + " / " + d.Max;
        _now.text = UiFormat.Talent(d, level);
        _next.text = level < d.Max
            ? "Next level: " + UiFormat.Good(UiFormat.Talent(d, level + 1))
            : UiFormat.Hi("Max level reached");
        Ctx.Dialogs.Open(this);
    }
}
