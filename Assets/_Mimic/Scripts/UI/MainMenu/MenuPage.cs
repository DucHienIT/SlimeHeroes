using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

// One tab's content. The menu shows one page at a time and calls Refresh whenever the meta changes.
// Each time it shows, its pieces come in (_enter: the header, a button) and its cards pop in one by one.
public abstract class MenuPage : MonoBehaviour
{
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private float _fadeTime;
    [Header("Coming in")]
    [SerializeField] private UiEnter[] _enter;
    // The cards pop in one after another (Cascade): each over _cascadeTime, _cascadeStep apart, the first
    // _cascadeMax only (the rest are below the fold).
    [SerializeField] private float _cascadeTime;
    [SerializeField] private float _cascadeStep;
    [SerializeField] private int _cascadeMax;

    private readonly List<Transform> _cascade = new List<Transform>();

    protected UiContext Ctx { get; private set; }
    protected MenuScreen Menu { get; private set; }

    // On screen and done sliding / fading in: a page mid-switch is not something to point at (the first-run guide).
    public bool IsSettled =>
        isActiveAndEnabled && _group.alpha >= 0.99f && Mathf.Abs(((RectTransform)transform).anchoredPosition.x) < 1f;

    public void Init(UiContext ctx, MenuScreen menu)
    {
        Ctx = ctx;
        Menu = menu;
        OnInit();
    }

    protected virtual void OnInit() { }

    // fade: a tab switch (the old menu's page fade), sliding in from fromX (the side of the old tab); the menu
    // opening shows the page at once.
    public void Show(bool fade, float fromX, float slideTime)
    {
        gameObject.SetActive(true);
        var rt = (RectTransform)transform;
        DOTween.Kill(_group);
        DOTween.Kill(rt);
        _group.alpha = fade ? 0f : 1f;
        rt.anchoredPosition = new Vector2(fade ? fromX : 0f, 0f);
        if (fade)
        {
            _group.DOFade(1f, _fadeTime).SetUpdate(true).SetLink(gameObject);
            rt.DOAnchorPosX(0f, slideTime).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
        }
        OnShown();
    }

    // After the first Refresh of a show: the pieces and the cards come in.
    public void Enter()
    {
        foreach (var e in _enter) e.Play();
        _cascade.Clear();
        Cascade(_cascade);
        int n = Mathf.Min(_cascade.Count, _cascadeMax);
        for (int i = 0; i < n; i++) UiTween.Pop(_cascade[i], _cascadeTime, i * _cascadeStep);
        OnEnter();
    }

    // After the pieces and the cards: a page holding pages brings its shown one in.
    protected virtual void OnEnter() { }

    // The tab was just opened (before the first Refresh): reset scroll.
    protected virtual void OnShown() { }

    // The page's cards, top to bottom, for the cascade (none by default).
    protected virtual void Cascade(List<Transform> into) { }

    public abstract void Refresh();
}
