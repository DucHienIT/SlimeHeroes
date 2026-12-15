using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A feature's unlock (port of the old menu's FeatureUnlockRevealUI): the screen dims, the feature's icon pops up
// in the middle with its caption under it, holds, then flies down an arc onto its tab, which hops as it lands.
// Theatre only: it reads no save and writes none; the caller opens the tab in onLanded.
// Shipped inactive; Play wakes it and the dim takes every tap from that frame. The sequence is built on the
// first frame with a normal delta: a SetUpdate(true) sequence built on a long frame (just after a scene load)
// runs all at once.
public class FeatureReveal : MonoBehaviour
{
    [Header("Parts")]
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _caption;

    [Header("Appear")]
    // Canvas pixels; the icon in the middle of the screen.
    [SerializeField] private float _heroSize;
    [SerializeField] private float _dimFade;
    [SerializeField] private float _popTime;
    // How long the icon stands in the middle before it flies, in seconds.
    [SerializeField] private float _hold;

    [Header("Flight")]
    [SerializeField] private float _flightTime;
    // How far the arc bulges off the straight line, away from the screen's centre line.
    [SerializeField] private float _arcHeight;
    [SerializeField] private Ease _flightEase;
    // The tab hops as the icon lands.
    [SerializeField] private float _landPunch;
    [SerializeField] private float _landPunchTime;
    // The dim lingers this long after the landing, so the hop is seen on the dark.
    [SerializeField] private float _landedHold;

    [Header("Sound")]
    [SerializeField] private string _appearSfx;
    [SerializeField] private string _landSfx;

    private const float MaxStartDelta = 0.1f;

    private Sequence _sequence;
    private bool _armed;
    private Sprite _armedIcon;
    private string _armedCaption;
    private RectTransform _armedTarget;
    private RectTransform _armedHop;
    private Action _onLanded;
    private Action _onDone;
    private readonly Vector3[] _corners = new Vector3[4];

    // From Play until the dim has gone.
    public bool Playing => gameObject.activeSelf;

    // icon flies onto landOn's rect; hop is the rect that hops (the whole tab). onLanded fires the frame it lands
    // (open the tab there), onDone once the dim has gone.
    public void Play(Sprite icon, string caption, RectTransform landOn, RectTransform hop, Action onLanded, Action onDone)
    {
        Kill();
        gameObject.SetActive(true);
        _group.alpha = 0f;
        _group.blocksRaycasts = true;
        _icon.rectTransform.localScale = Vector3.zero;
        _caption.alpha = 0f;
        _armed = true;
        _armedIcon = icon;
        _armedCaption = caption;
        _armedTarget = landOn;
        _armedHop = hop;
        _onLanded = onLanded;
        _onDone = onDone;
    }

    private void Update()
    {
        if (!_armed || Time.unscaledDeltaTime >= MaxStartDelta) return;
        _armed = false;
        Build();
    }

    private void Build()
    {
        var iconRect = _icon.rectTransform;
        var landOn = _armedTarget;
        Vector2 end = Vector2.zero, control = Vector2.zero;
        float landScale = 1f;
        _icon.sprite = _armedIcon;
        iconRect.sizeDelta = new Vector2(_heroSize, _heroSize);
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.localScale = Vector3.zero;
        _caption.text = _armedCaption;
        _caption.alpha = 0f;
        UiSfx.Play(_appearSfx);

        var s = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        s.Append(_group.DOFade(1f, _dimFade));
        s.Join(iconRect.DOScale(1f, _popTime).SetEase(Ease.OutBack));
        s.Join(_caption.DOFade(1f, _popTime).SetDelay(_dimFade * 0.5f));
        s.AppendInterval(_hold);

        // The tab is measured as the icon leaves, not when it appears: the tab bar may still be sliding in then.
        s.AppendCallback(() =>
        {
            Rect target = LocalRectOf(landOn);
            end = target.center;
            // Bulges outward: a tab right of the centre is reached round the right, so the arc never crosses the caption.
            Vector2 dir = end.normalized;
            Vector2 side = new Vector2(-dir.y, dir.x);
            if (Mathf.Sign(side.x) != Mathf.Sign(end.x == 0f ? 1f : end.x)) side = -side;
            control = end * 0.5f + side * _arcHeight;
            landScale = Mathf.Max(0.05f, Mathf.Min(target.width, target.height) / _heroSize);
        });
        // The caption goes as the icon leaves; the path and the shrink to tab size ride one clock.
        s.Append(_caption.DOFade(0f, _flightTime * 0.4f));
        float t = 0f;
        s.Join(DOTween.To(() => t, v =>
        {
            t = v;
            iconRect.anchoredPosition = Bezier(Vector2.zero, control, end, DOVirtual.EasedValue(0f, 1f, v, _flightEase));
            iconRect.localScale = Vector3.one * DOVirtual.EasedValue(1f, landScale, v, Ease.InQuad);
        }, 1f, _flightTime).SetEase(Ease.Linear));

        s.AppendCallback(() =>
        {
            UiSfx.Play(_landSfx);
            // the tab draws its own icon from here
            iconRect.localScale = Vector3.zero;
            var hop = _armedHop;
            if (hop != null)
            {
                DOTween.Kill(hop);
                hop.localScale = Vector3.one;
                hop.DOPunchScale(Vector3.one * _landPunch, _landPunchTime, 8, 0.7f).SetUpdate(true).SetLink(hop.gameObject);
            }
            var landed = _onLanded;
            _onLanded = null;
            landed?.Invoke();
        });
        s.AppendInterval(_landedHold);
        s.Append(_group.DOFade(0f, _dimFade));
        s.OnComplete(() =>
        {
            _sequence = null;
            var done = _onDone;
            Clear();
            done?.Invoke();
        });
        _sequence = s;
    }

    // Stops a reveal and clears the screen. The callbacks do not run.
    public void Kill()
    {
        _sequence?.Kill();
        _sequence = null;
        Clear();
    }

    private void Clear()
    {
        _armed = false;
        _armedIcon = null;
        _armedTarget = null;
        _armedHop = null;
        _onLanded = null;
        _onDone = null;
        _group.alpha = 0f;
        _group.blocksRaycasts = false;
        gameObject.SetActive(false);
    }

    private static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, float t)
    {
        float u = 1f - t;
        return u * u * a + 2f * u * t * b + t * t * c;
    }

    // The target's rect in the icon's parent space (both on the UI root's canvas).
    private Rect LocalRectOf(RectTransform target)
    {
        var space = (RectTransform)_icon.rectTransform.parent;
        target.GetWorldCorners(_corners);
        float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
        for (int i = 0; i < 4; i++)
        {
            Vector3 p = space.InverseTransformPoint(_corners[i]);
            xMin = Mathf.Min(xMin, p.x); xMax = Mathf.Max(xMax, p.x);
            yMin = Mathf.Min(yMin, p.y); yMax = Mathf.Max(yMax, p.y);
        }
        return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
    }
}
