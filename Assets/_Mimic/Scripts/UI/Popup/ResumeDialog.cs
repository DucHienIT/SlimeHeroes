using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The run an app closed mid-run left (SaveFile.Run), offered as the menu opens (MenuScreen, PlayPage.OfferResume):
// Continue goes back into it, Abandon drops it. It replaces the Play page's CONTINUE (2026-11-11, the user's call),
// so it has to be answered: no X, and a tap outside does nothing.
public class ResumeDialog : UiDialog
{
    [SerializeField] private TMP_Text _text;
    [SerializeField] private Button _abandon;
    [SerializeField] private Button _continue;

    private Action _onContinue;
    private Action _onAbandon;

    public override bool Modal => true;

    protected override void OnInit()
    {
        _abandon.onClick.AddListener(() => Answer(false));
        _continue.onClick.AddListener(() => Answer(true));
    }

    public void Show(RunSave run, Action onContinue, Action onAbandon)
    {
        int chapter = Ctx.Data.ChapterIndex(run.Chapter);
        int waves = Ctx.Data.Chapters[chapter].Played(run.Hard).Waves.Count;
        // "Chapter 4 (Normal): Wave 2/10"
        _text.text = "Your last progress:\n" + UiFormat.Hi(UiFormat.ChapterLabel(chapter) + (run.Hard ? " (Nightmare)" : " (Normal)")
            + ": Wave " + (run.Wave + 1) + "/" + waves);
        _onContinue = onContinue;
        _onAbandon = onAbandon;
        Ctx.Dialogs.Open(this);
    }

    // Continue sounds with the dive's bite; Abandon with the place click, as a popup closing does.
    private void Answer(bool go)
    {
        var act = go ? _onContinue : _onAbandon;
        _onContinue = null;
        _onAbandon = null;
        if (!go) UiSfx.Play(UiSfx.Tap);
        Ctx.Dialogs.Close();
        act?.Invoke();
    }
}
