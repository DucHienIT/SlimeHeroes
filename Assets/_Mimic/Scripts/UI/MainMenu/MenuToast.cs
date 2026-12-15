using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The menu's one-line notice (demo .mtoast), in the middle of the screen (the user's call, 2026-11-06: it was under
// the top bar; its ToastFrame is stretched to the screen bottom): pops up from below (grows from _popFrom with an
// overshoot), holds, rises and fades. A "bad" toast (locked, not enough coins) has the red edge and shakes sideways
// once it has landed (2026-11-10, the user's call: bigger and clearer).
public class MenuToast : MonoBehaviour
{
    [SerializeField] private RectTransform _rect;
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private TMP_Text _text;
    [SerializeField] private Image _frame;
    [Header("Look")]
    [SerializeField] private Color _goodFrame;
    [SerializeField] private Color _badFrame;
    // how far below its place it comes in from, and how far above it leaves to
    [SerializeField] private float _slide;
    [SerializeField] private float _fadeTime;
    [SerializeField] private float _hold;
    [SerializeField] private float _popFrom;
    [SerializeField] private float _popTime;
    [SerializeField] private float _shake;
    [SerializeField] private float _shakeTime;

    private float _restY;

    public void Init()
    {
        _restY = _rect.anchoredPosition.y;
        _group.alpha = 0f;
        gameObject.SetActive(false);
    }

    public void Show(string text, bool bad)
    {
        _text.text = text;
        _frame.color = bad ? _badFrame : _goodFrame;
        DOTween.Kill(this);
        gameObject.SetActive(true);
        _rect.anchoredPosition = new Vector2(0f, _restY - _slide);
        _rect.localScale = Vector3.one * _popFrom;
        _group.alpha = 0f;
        var s = DOTween.Sequence().SetId(this).SetUpdate(true).SetLink(gameObject)
            .Join(_group.DOFade(1f, _fadeTime))
            .Join(_rect.DOAnchorPosY(_restY, _popTime).SetEase(Ease.OutCubic))
            .Join(_rect.DOScale(1f, _popTime).SetEase(Ease.OutBack));
        if (bad) s.Append(_rect.DOShakeAnchorPos(_shakeTime, new Vector2(_shake, 0f), 14, 0f, false, true));
        s.AppendInterval(_hold)
            .Append(_group.DOFade(0f, _fadeTime))
            .Join(_rect.DOAnchorPosY(_restY + _slide, _fadeTime).SetEase(Ease.InCubic))
            .OnComplete(() => gameObject.SetActive(false));
    }

    public void Hide()
    {
        DOTween.Kill(this);
        gameObject.SetActive(false);
    }
}
