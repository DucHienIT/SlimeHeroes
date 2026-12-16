using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// PLAY's way into a run (the slime's since 2026-12-15; the Mimic bit the screen shut with its jaws): a copy of the Play
// page's stage picture and slime is laid exactly over them, so the page's titles and buttons vanish under it while the
// rest of the menu goes black; the slime crouches and hops into the corridor's far end, shrinking into the distance, as
// the picture zooms into it; the copy goes dark, the run starts in the dark, and the black lifts on the slime hopping
// into its tunnel (FieldView's arrival). Nothing shakes. On UIRoot over the menu, so it outlives the menu closing under
// it; IntroComic plays it too.
public class DiveCurtain : MonoBehaviour
{
    [SerializeField] private CanvasGroup _black;
    // The copy (picture and slime) as a whole.
    [SerializeField] private CanvasGroup _copy;
    [SerializeField] private Image _scene;
    [SerializeField] private Image _hero;
    // The Play page's own picture and slime, which the copy is laid over while the page is up (else the copy keeps its
    // authored place, the page's on a 9:16 screen).
    [SerializeField] private RectTransform _pageScene;
    [SerializeField] private RectTransform _pageHero;

    [Header("Motion (s, canvas units)")]
    // The copy comes up over the page in this time, the black over the rest of the menu in twice it.
    [SerializeField] private float _coverTime;
    // The corridor's far end, as a share of the picture from its top-left: the zoom's centre and where the slime lands.
    [SerializeField] private Vector2 _gate;
    // The crouch before the hop: the slime's scale at its bottom.
    [SerializeField] private float _crouchTime;
    [SerializeField] private Vector2 _crouch;
    // The hop into the corridor: the arc rises this far over the straight way, the slime shrinks to _hopEndScale, and
    // the picture zooms by _lungeZoom about the gate meanwhile.
    [SerializeField] private float _hopTime;
    [SerializeField] private float _hopHeight;
    [SerializeField] private float _hopEndScale;
    [SerializeField] private float _lungeZoom;
    [SerializeField] private string _hopSfx;
    // The copy goes dark after the hop, the run starts, then the black lifts.
    [SerializeField] private float _darkTime;
    [SerializeField] private float _revealTime;

    private readonly Vector3[] _corners = new Vector3[4];

    public bool Playing => gameObject.activeSelf;

    // scene: the chapter's stage picture (the page's). inTheDark runs once the screen is black (it starts the run); then
    // the black lifts.
    public void Play(Sprite scene, Action inTheDark)
    {
        DOTween.Kill(this);
        gameObject.SetActive(true);
        _scene.sprite = scene;
        var pic = _scene.rectTransform;
        var hero = _hero.rectTransform;
        pic.localScale = Vector3.one;
        hero.localScale = Vector3.one;
        LayOver(pic, _pageScene);
        LayOver(hero, _pageHero);
        // Zoom about the gate: the pivot on it, the picture where it was. The slime's feet (its pivot) land there.
        SetPivot(pic, new Vector2(_gate.x, 1f - _gate.y));
        var parent = (RectTransform)hero.parent;
        Vector2 from = hero.anchoredPosition;
        Vector2 to = from + (Vector2)(parent.InverseTransformPoint(pic.position) - parent.InverseTransformPoint(hero.position));
        _copy.alpha = 0f;
        _black.alpha = 0f;

        var s = DOTween.Sequence().SetId(this).SetUpdate(true).SetLink(gameObject);
        s.Append(_copy.DOFade(1f, _coverTime));
        s.Join(_black.DOFade(1f, _coverTime * 2f));
        s.Insert(0f, hero.DOScale(new Vector3(_crouch.x, _crouch.y, 1f), _crouchTime).SetEase(Ease.OutQuad));
        float jump = _crouchTime;
        s.InsertCallback(jump, () => UiSfx.Play(_hopSfx));
        s.Insert(jump, DOVirtual.Float(0f, 1f, _hopTime, u =>
        {
            float along = 1f - (1f - u) * (1f - u);
            hero.anchoredPosition = Vector2.Lerp(from, to, along) + Vector2.up * (Mathf.Sin(u * Mathf.PI) * _hopHeight);
        }).SetEase(Ease.Linear));
        s.Insert(jump, hero.DOScale(_hopEndScale, _hopTime).SetEase(Ease.InQuad));
        s.Insert(jump, DOVirtual.Float(1f, _lungeZoom, _hopTime, v => pic.localScale = new Vector3(v, v, 1f)).SetEase(Ease.InQuad));
        s.Insert(jump + _hopTime, _copy.DOFade(0f, _darkTime).SetEase(Ease.InQuad));
        s.AppendCallback(() => inTheDark());
        s.Append(_black.DOFade(0f, _revealTime).SetEase(Ease.OutQuad));
        s.OnComplete(() => gameObject.SetActive(false));
    }

    // The copy's rect on the page's (world corners into the copy's parent), keeping the copy's pivot. A page that is not
    // up leaves the copy where it was authored.
    private void LayOver(RectTransform copy, RectTransform target)
    {
        if (target == null || !target.gameObject.activeInHierarchy) return;
        var parent = (RectTransform)copy.parent;
        target.GetWorldCorners(_corners);
        Vector2 min = parent.InverseTransformPoint(_corners[0]), max = parent.InverseTransformPoint(_corners[2]);
        copy.anchorMin = copy.anchorMax = new Vector2(0.5f, 0.5f);
        copy.sizeDelta = max - min;
        copy.anchoredPosition = min + Vector2.Scale(copy.pivot, max - min) - parent.rect.center;
    }

    // A new pivot, the rect staying where it is (unscaled).
    private static void SetPivot(RectTransform rt, Vector2 pivot)
    {
        var size = rt.rect.size;
        var d = pivot - rt.pivot;
        rt.pivot = pivot;
        rt.anchoredPosition += new Vector2(d.x * size.x, d.y * size.y);
    }
}
