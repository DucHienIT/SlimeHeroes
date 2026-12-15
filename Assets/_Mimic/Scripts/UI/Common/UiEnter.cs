using DG.Tweening;
using UnityEngine;

// One piece of a menu screen coming in as the screen or its page shows: it slides in from _offset and / or grows
// from _fromScale, after _delay. Slide only what no layout group places (its rest is read once, from the prefab);
// a layout child only grows. Play hides it at its start at once and starts the motion on the next calm frame: a
// tween built in the first frames after a load gets that long first tick in one go and jumps to its end.
public class UiEnter : MonoBehaviour
{
    private const float CalmFrame = 0.1f;

    [SerializeField] private Vector2 _offset;
    // 1: no growing.
    [SerializeField] private float _fromScale;
    [SerializeField] private float _delay;
    [SerializeField] private float _time;
    [SerializeField] private Ease _ease;

    private RectTransform _rect;
    private Vector2 _rest;
    private bool _armed;

    private RectTransform Rect
    {
        get
        {
            if (_rect == null)
            {
                _rect = (RectTransform)transform;
                _rest = _rect.anchoredPosition;
            }
            return _rect;
        }
    }

    public void Play()
    {
        DOTween.Kill(this);
        var rt = Rect;
        if (_offset != Vector2.zero) rt.anchoredPosition = _rest + _offset;
        if (_fromScale != 1f) rt.localScale = Vector3.one * _fromScale;
        _armed = true;
    }

    private void Update()
    {
        if (!_armed || Time.unscaledDeltaTime > CalmFrame) return;
        _armed = false;
        var rt = Rect;
        var s = DOTween.Sequence().SetId(this).SetUpdate(true).SetLink(gameObject);
        if (_offset != Vector2.zero) s.Insert(_delay, rt.DOAnchorPos(_rest, _time).SetEase(_ease));
        if (_fromScale != 1f) s.Insert(_delay, rt.DOScale(1f, _time).SetEase(_ease));
    }

    // Hidden mid-way (a tab switch, the run starting): back to rest, so the next show starts clean.
    private void OnDisable()
    {
        if (_rect == null) return;
        _armed = false;
        DOTween.Kill(this);
        if (_offset != Vector2.zero) _rect.anchoredPosition = _rest;
        _rect.localScale = Vector3.one;
    }
}
