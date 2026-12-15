using TMPro;
using UnityEngine;

// Level detail (demo Menu.showLevel): XP bar, the coins per level, and what opens the Enemies and Quests: a level for
// the Enemies, beating a chapter for the Quests (the unlock table, 2026-12-04).
public class LevelDialog : UiDialog
{
    [SerializeField] private TMP_Text _title;
    [SerializeField] private UiBar _xpBar;
    [SerializeField] private TMP_Text _xpText;
    [SerializeField] private TMP_Text _coinsLine;
    [SerializeField] private UnlockRow _bestiaryRow;
    [SerializeField] private UnlockRow _questRow;

    public void Show()
    {
        var account = Ctx.Account;
        var rules = Ctx.MetaRules;
        int need = account.XpNeeded(account.Level);
        _title.text = "Level " + account.Level;
        _xpBar.Set(need > 0 ? (float)account.Xp / need : 0f);
        _xpText.text = UiFormat.N(account.Xp) + " / " + UiFormat.N(need) + " XP";
        _coinsLine.text = "Level up: " + UiFormat.Hi("+" + rules.LevelCoins + " coins");
        // the level's own unlock first, then the chapter's
        _bestiaryRow.transform.SetSiblingIndex(0);
        _bestiaryRow.Set("Level " + account.EnemiesLevel + ": Enemies", account.EnemiesOpen);
        _questRow.Set(UiFormat.ChapterLabel(rules.QuestChapter - 1) + ": Quests", Ctx.Chapters.QuestsOpen);
        _questRow.gameObject.SetActive(Ctx.Quests.Shown);
        Ctx.Dialogs.Open(this);
    }
}
