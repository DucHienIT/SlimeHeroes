using DG.Tweening;
using UnityEngine;

// A full-screen in-run overlay (demo .ov): dim backdrop + panel, fades in when shown.
public abstract class UiOverlay : MonoBehaviour
{
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private RectTransform _panel;
    [SerializeField] private float _fadeTime;
    [SerializeField] private float _popScale;

    protected UiContext Ctx { get; private set; }
    // The dim and the panel together (what shows and fades).
    protected CanvasGroup Group => _group;
    // The panel alone: what a bubble over a tile of it stays inside.
    protected RectTransform Panel => _panel;
    public bool Visible => gameObject.activeSelf;

    public void Init(UiContext ctx)
    {
        Ctx = ctx;
        OnInit();
        gameObject.SetActive(false);
    }

    protected virtual void OnInit() { }

    // Played as it comes up; null for an overlay that brings its own sound.
    protected virtual string OpenSfx => UiSfx.Popup;

    public void SetVisible(bool show)
    {
        if (show == Visible) return;
        DOTween.Kill(_group);
        DOTween.Kill(_panel);
        if (!show)
        {
            gameObject.SetActive(false);
            return;
        }
        gameObject.SetActive(true);
        UiSfx.Play(OpenSfx);
        _group.alpha = 0f;
        _group.DOFade(1f, _fadeTime).SetUpdate(true).SetLink(gameObject);
        _panel.localScale = Vector3.one * _popScale;
        _panel.DOScale(1f, _fadeTime).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
    }
}
