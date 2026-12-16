using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Yes / no question (demo Menu.confirm): Cancel closes, the other button closes then acts. The answer the game
// hopes for sits on the right (the popups' rule, 2026-12-15): a danger OK (Quit) goes left of Cancel, a plain OK right.
public class ConfirmDialog : UiDialog
{
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _text;
    // The slime under the title: worried for a danger question, happy otherwise.
    [SerializeField] private Image _picture;
    [SerializeField] private Button _cancel;
    [SerializeField] private Button _ok;
    [SerializeField] private Image _okBg;
    [SerializeField] private TMP_Text _okLabel;
    [Header("Look")]
    [SerializeField] private Sprite _okSprite;
    [SerializeField] private Sprite _dangerSprite;
    [SerializeField] private Sprite _okPicture;
    [SerializeField] private Sprite _dangerPicture;
    [SerializeField] private Color _okLabelColor;
    [SerializeField] private Color _dangerLabelColor;

    private Action _onOk;

    protected override void OnInit()
    {
        _cancel.onClick.AddListener(Dismiss);
        _ok.onClick.AddListener(() =>
        {
            var act = _onOk;
            _onOk = null;
            Ctx.Dialogs.Close();
            act?.Invoke();
        });
    }

    public void Show(string title, string text, string ok, bool danger, Action onOk)
    {
        _title.text = title;
        _text.text = text;
        _okLabel.text = ok;
        _okBg.sprite = danger ? _dangerSprite : _okSprite;
        _okLabel.color = danger ? _dangerLabelColor : _okLabelColor;
        _picture.sprite = danger ? _dangerPicture : _okPicture;
        _ok.transform.SetSiblingIndex(danger ? 0 : _ok.transform.parent.childCount - 1);
        _onOk = onOk;
        Ctx.Dialogs.Open(this);
    }
}
