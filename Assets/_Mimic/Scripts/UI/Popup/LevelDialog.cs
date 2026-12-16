using TMPro;
using UnityEngine;

// Level detail (demo Menu.showLevel): XP bar, the coins per level, and what the level opens: the Enemies (the unlock
// table, 2026-12-04), and once the Rune tab is open the next rune slot (RuneTableAsset's slot levels).
public class LevelDialog : UiDialog
{
    [SerializeField] private TMP_Text _title;
    [SerializeField] private UiBar _xpBar;
    [SerializeField] private TMP_Text _xpText;
    [SerializeField] private TMP_Text _coinsLine;
    [SerializeField] private UnlockRow _bestiaryRow;
    [SerializeField] private UnlockRow _runeRow;

    public void Show()
    {
        var account = Ctx.Account;
        var rules = Ctx.MetaRules;
        int need = account.XpNeeded(account.Level);
        _title.text = "Level " + account.Level;
        _xpBar.Set(need > 0 ? (float)account.Xp / need : 0f);
        _xpText.text = UiFormat.N(account.Xp) + " / " + UiFormat.N(need) + " XP";
        _coinsLine.text = "Level up: " + UiFormat.Hi("+" + rules.LevelCoins + " coins");
        _bestiaryRow.Set("Level " + account.EnemiesLevel + ": Enemies", account.EnemiesOpen);
        // The next rune slot to open, none once all are.
        var runes = Ctx.Runes;
        int next = -1;
        if (runes != null && runes.Open && !runes.RevealDue)
            for (int i = 0; i < runes.SlotCount; i++)
                if (!runes.SlotOpen(i)) { next = i; break; }
        _runeRow.gameObject.SetActive(next >= 0);
        if (next >= 0) _runeRow.Set("Level " + runes.SlotLevel(next) + ": Rune Slot " + (next + 1), false);
        Ctx.Dialogs.Open(this);
    }
}
