using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Yes / no question (demo Menu.confirm): Cancel closes, the other button closes then acts.
public class ConfirmDialog : UiDialog
{
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _text;
    [SerializeField] private Button _cancel;
    [SerializeField] private Button _ok;
    [SerializeField] private Image _okBg;
    [SerializeField] private TMP_Text _okLabel;
    [Header("Look")]
    [SerializeField] private Sprite _okSprite;
    [SerializeField] private Sprite _dangerSprite;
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
        _onOk = onOk;
        Ctx.Dialogs.Open(this);
    }
}
