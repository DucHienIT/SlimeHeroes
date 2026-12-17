using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Something laid over an intro panel that comes alive when its panel lands (tools/mimic/intro/make_intro.py places
// them). A Pop is a sticker or an effect (the "!?", POW!, a star, the crown, smoke, a swirl, light rays): hidden until
// it pops in, or falls in from above and lands with one bump; then it may drift by _move, breathe and turn, and fade
// out after _life. A Burst is a flash (an impact, a ring, a light burst): it grows from small while it fades out, once,
// maybe drifting. Nothing shakes.
public class IntroBit : MonoBehaviour
{
    public enum Kind { Pop, Burst }

    [SerializeField] private Kind _kind;
    [SerializeField] private Graphic _graphic;
    // Seconds after its panel lands.
    [SerializeField] private float _delay;
    // Played as it pops in, lands from its fall, or flashes, as Audio/sfx_<name>; empty = silent.
    [SerializeField] private string _sfx;
    // Pop: grows in over _inTime (an OutBack pop), or falls from _drop logical px above its place in _inTime and lands
    // with a bump of _bump (0.15 = x1.15 and back). Burst: grows from _from to x1 over _inTime as it fades out.
    [SerializeField] private float _inTime;
    [SerializeField] private float _drop;
    [SerializeField] private float _bump;
    [SerializeField] private float _from;
    // Pop, once in: swells by this share and back once every _breatheTime (0 = still), and turns _spin degrees a
    // second (0 = still).
    [SerializeField] private float _breathe;
    [SerializeField] private float _breatheTime;
    [SerializeField] private float _spin;
    // Once in, it drifts by _move logical px over _moveTime (a tear falling, smoke rising); a Burst drifts while it
    // fades. A Pop fades out _life seconds after it is in (0 = stays).
    [SerializeField] private Vector2 _move;
    [SerializeField] private float _moveTime;
    [SerializeField] private float _life;

    private const float FadeOut = 0.3f;

    // The prefab's place, angle and alpha, read before anything moves them.
    private bool _read;
    private Vector2 _place;
    private float _angle;
    private float _alpha;

    private RectTransform Rect => (RectTransform)transform;

    public void Rest()
    {
        Read();
        DOTween.Kill(this);
        Rect.anchoredPosition = _place;
        Rect.localEulerAngles = new Vector3(0f, 0f, _angle);
        Rect.localScale = Vector3.zero;
        SetAlpha(_alpha);
    }

    public void Play()
    {
        Rest();
        var s = DOTween.Sequence().SetId(this).SetLink(gameObject);
        s.AppendInterval(_delay);
        if (_kind == Kind.Burst)
        {
            s.AppendCallback(() =>
            {
                Sound();
                Rect.localScale = Vector3.one * _from;
            });
            s.Append(Rect.DOScale(1f, _inTime).SetEase(Ease.OutCubic));
            s.Join(_graphic.DOFade(0f, _inTime).SetEase(Ease.InQuad));
            if (_move != Vector2.zero) s.Join(Rect.DOAnchorPos(_place + _move, _inTime).SetEase(Ease.OutQuad));
            return;
        }

        if (_spin != 0f) s.AppendCallback(Spin);
        if (_drop > 0f)
        {
            s.AppendCallback(() => Rect.anchoredPosition = _place + new Vector2(0f, _drop));
            s.Append(Rect.DOAnchorPos(_place, _inTime).SetEase(Ease.InQuad));
            s.Join(Rect.DOScale(1f, _inTime * 0.4f).SetEase(Ease.OutQuad));
            s.AppendCallback(Sound);
            if (_bump > 0f)
            {
                s.Append(Rect.DOScale(1f + _bump, 0.08f).SetEase(Ease.OutQuad));
                s.Append(Rect.DOScale(1f, 0.25f).SetEase(Ease.OutBack));
            }
        }
        else
        {
            s.AppendCallback(Sound);
            s.Append(Rect.DOScale(1f, _inTime).SetEase(Ease.OutBack));
        }
        float inAt = s.Duration(false);
        if (_breathe > 0f) s.AppendCallback(Breathe);
        if (_move != Vector2.zero) s.Insert(inAt, Rect.DOAnchorPos(_place + _move, _moveTime).SetEase(Ease.OutQuad));
        if (_life > 0f) s.Insert(inAt + _life, _graphic.DOFade(0f, FadeOut).SetEase(Ease.InQuad));
    }

    private void Read()
    {
        if (_read) return;
        _read = true;
        _place = Rect.anchoredPosition;
        _angle = Rect.localEulerAngles.z;
        _alpha = _graphic.color.a;
    }

    private void Sound()
    {
        if (!string.IsNullOrEmpty(_sfx)) UiSfx.Play(_sfx);
    }

    private void Breathe()
    {
        Rect.DOScale(1f + _breathe, _breatheTime * 0.5f).SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo).SetId(this).SetLink(gameObject);
    }

    private void Spin()
    {
        Rect.DOLocalRotate(new Vector3(0f, 0f, _angle + Mathf.Sign(_spin) * 360f), 360f / Mathf.Abs(_spin), RotateMode.FastBeyond360)
            .SetEase(Ease.Linear).SetLoops(-1, LoopType.Incremental).SetId(this).SetLink(gameObject);
    }

    private void SetAlpha(float a)
    {
        var c = _graphic.color;
        c.a = a;
        _graphic.color = c;
    }
}
