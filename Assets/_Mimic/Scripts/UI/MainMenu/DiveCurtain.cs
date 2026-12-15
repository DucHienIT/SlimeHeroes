using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// PLAY's way into a run: the Mimic lunges at the corridor, then bites shut (sound, shake) so only its teeth are left
// on black, the screen goes black, the run starts in the dark, and the black lifts on the Mimic walking out of it into
// its tunnel (FieldView's arrival). The picture and the jaws here are a copy of the Play page's own, laid exactly over
// them, so the page's titles and buttons vanish under the copy; the jaws are the same picture cut in two under the
// upper teeth (Upper, Lower), each with black behind it that swallows the picture as they close. On UIRoot over the
// menu, so it outlives the menu closing under it.
public class DiveCurtain : MonoBehaviour
{
    [SerializeField] private CanvasGroup _black;
    // The copy: leans in and shakes (pivot at the mouth's middle); the picture (clipped to the mouth) and the two jaws.
    [SerializeField] private CanvasGroup _copy;
    [SerializeField] private RectTransform _mouth;
    [SerializeField] private CanvasGroup _view;
    [SerializeField] private Image _scene;
    [SerializeField] private RectTransform _upper;
    [SerializeField] private RectTransform _lower;

    [Header("Motion (s, logical px)")]
    // The copy comes up over the page in this time, the black over the rest of the menu in twice it.
    [SerializeField] private float _coverTime;
    // The lunge: the picture zooms by _lungeZoom about _lungeAt (the archway) while the whole mouth leans in to _lean.
    [SerializeField] private float _lungeTime;
    [SerializeField] private Vector2 _lungeAt;
    [SerializeField] private float _lungeZoom;
    [SerializeField] private float _lean;
    // The bite: each jaw travels _bite px from its rest, to shut, as the mouth leans back.
    [SerializeField] private float _biteTime;
    [SerializeField] private float _bite;
    [SerializeField] private float _shakeTime;
    [SerializeField] private float _shakeStrength;
    // The shut mouth holds while the picture behind the teeth goes dark, then fades to black.
    [SerializeField] private float _holdTime;
    [SerializeField] private float _darkTime;
    [SerializeField] private float _revealTime;

    private Vector2 _upperRest;
    private Vector2 _lowerRest;

    public bool Playing => gameObject.activeSelf;

    // Runs on the first Play (the object starts inactive): the jaws' places in the prefab are their rest.
    private void Awake()
    {
        _upperRest = _upper.anchoredPosition;
        _lowerRest = _lower.anchoredPosition;
    }

    // inTheDark runs once the screen is black (it starts the run); then the black lifts.
    public void Play(Sprite scene, Action inTheDark)
    {
        DOTween.Kill(this);
        gameObject.SetActive(true);
        _scene.sprite = scene;
        // Zoom about the heroes: the pivot on them, the picture's top-left still on the view's (the page's picture top).
        var pic = _scene.rectTransform;
        var size = pic.rect.size;
        pic.pivot = new Vector2(_lungeAt.x / size.x, 1f - _lungeAt.y / size.y);
        pic.anchoredPosition = new Vector2(_lungeAt.x, -_lungeAt.y);
        pic.localScale = Vector3.one;
        _upper.anchoredPosition = _upperRest;
        _lower.anchoredPosition = _lowerRest;
        _mouth.anchoredPosition = Vector2.zero;
        _mouth.localScale = Vector3.one;
        _copy.alpha = 0f;
        _view.alpha = 1f;
        _black.alpha = 0f;

        var s = DOTween.Sequence().SetId(this).SetUpdate(true).SetLink(gameObject);
        s.Append(_copy.DOFade(1f, _coverTime));
        s.Join(_black.DOFade(1f, _coverTime * 2f));
        s.Insert(0f, DOVirtual.Float(1f, _lungeZoom, _lungeTime, v => pic.localScale = new Vector3(v, v, 1f)).SetEase(Ease.InQuad));
        s.Insert(0f, _mouth.DOScale(_lean, _lungeTime).SetEase(Ease.InOutQuad));
        s.Insert(_lungeTime, _upper.DOAnchorPosY(_upperRest.y - _bite, _biteTime).SetEase(Ease.InQuad));
        s.Insert(_lungeTime, _lower.DOAnchorPosY(_lowerRest.y + _bite, _biteTime).SetEase(Ease.InQuad));
        s.Insert(_lungeTime, _mouth.DOScale(1f, _biteTime).SetEase(Ease.InQuad));
        float hit = _lungeTime + _biteTime;
        s.InsertCallback(hit, () => UiSfx.Play(UiSfx.Chomp));
        s.Insert(hit, _mouth.DOShakeAnchorPos(_shakeTime, _shakeStrength, 30, 90f, false, true));
        s.Insert(hit, _view.DOFade(0f, _holdTime));
        s.Insert(hit + _holdTime, _copy.DOFade(0f, _darkTime).SetEase(Ease.InQuad));
        s.AppendCallback(() => inTheDark());
        s.Append(_black.DOFade(0f, _revealTime).SetEase(Ease.OutQuad));
        s.OnComplete(() => gameObject.SetActive(false));
    }
}
