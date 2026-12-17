using DG.Tweening;
using UnityEngine;

// One panel of the intro comic, a manga panel: its Art (a Mask cut to the panel's shape) holding its Picture (with the
// picture's lights and light bits), its ink Line over it, the sticker bits on it, how it comes in, and what its landing
// does (sound and screen flash; IntroComic plays those). Once it has landed, the Picture moves inside the shape over
// the hold (pushes in, slides along: a camera inside the panel), as a motion comic keeps a still picture alive. The
// layout puts it in a slot (Place): it takes the slot's place, width and tilt, and its entrance runs from there. The
// first panel of a page clears the page before it (IntroComic sends the panels before it off with Leave).
public class IntroPanel : MonoBehaviour
{
    public enum Entrance { Fade, Slide, Drop, Pop, Slam, SlideLeft, Rise }

    // Leave: the page shrinks to this scale as it fades.
    private const float LeaveTo = 0.94f;

    // Pop / Slam start at this scale of the rest scale.
    private const float PopFrom = 0.8f;
    private const float SlamFrom = 1.35f;

    [SerializeField] private RectTransform _rect;
    [SerializeField] private CanvasGroup _group;
    // The picture inside the panel's shape, where it starts. Over the hold it grows by _push (0.05 = x1.05, over twice
    // the hold) and slides by _scroll logical px (over the hold).
    [SerializeField] private RectTransform _picture;
    [SerializeField] private float _push;
    [SerializeField] private Vector2 _scroll;
    // The small blurred copy stretched over the screen behind the comic while this panel is on.
    [SerializeField] private Sprite _blur;
    [SerializeField] private Entrance _entrance;
    // It comes in turned this many degrees more than its slot (anticlockwise) and settles with an OutBack.
    [SerializeField] private float _tilt;
    // Seconds the camera stays on it once it has landed.
    [SerializeField] private float _hold;
    // The first panel of a new page: the panels before it leave first.
    [SerializeField] private bool _newPage;
    [Header("Landing")]
    [SerializeField] private string _sfx;
    // Screen flash; alpha 0 = none.
    [SerializeField] private Color _flash;
    [SerializeField] private IntroBit[] _bits;
    [SerializeField] private IntroLight[] _lights;

    private Vector2 _rest;
    private float _scale = 1f;
    private float _angle;
    // The picture's start, read before anything moves it.
    private bool _read;
    private Vector2 _pictureStart;

    public Sprite Blur => _blur;
    public float Hold => _hold;
    public bool NewPage => _newPage;
    public string Sfx => _sfx;
    public Color Flash => _flash;

    public void Place(RectTransform slot)
    {
        _rest = slot.anchoredPosition;
        _scale = slot.rect.width / _rect.rect.width;
        _angle = slot.localEulerAngles.z;
        Hide();
    }

    public void Hide()
    {
        DOTween.Kill(this);
        if (!_read)
        {
            _read = true;
            _pictureStart = _picture.anchoredPosition;
        }
        _picture.anchoredPosition = _pictureStart;
        _picture.localScale = Vector3.one;
        _rect.anchoredPosition = _rest;
        _rect.localScale = Vector3.one * _scale;
        _rect.localEulerAngles = new Vector3(0f, 0f, _angle);
        _group.alpha = 0f;
        foreach (var b in _bits) b.Rest();
        foreach (var l in _lights) l.Rest();
    }

    // Comes in over `time`; slide is how far a Slide / Drop comes from, as a share of its size.
    public void Enter(float time, float slide)
    {
        Hide();
        Vector2 size = _rect.rect.size * _scale;
        var s = DOTween.Sequence().SetId(this).SetLink(gameObject);
        switch (_entrance)
        {
            case Entrance.Fade:
                s.Append(_group.DOFade(1f, time).SetEase(Ease.OutQuad));
                break;
            case Entrance.Slide:
            case Entrance.SlideLeft:
            case Entrance.Drop:
            case Entrance.Rise:
                _rect.anchoredPosition = _rest + From(size * slide);
                s.Append(_rect.DOAnchorPos(_rest, time).SetEase(Ease.OutCubic));
                s.Join(_group.DOFade(1f, time * 0.6f));
                break;
            case Entrance.Pop:
            case Entrance.Slam:
                bool slam = _entrance == Entrance.Slam;
                _rect.localScale = Vector3.one * (_scale * (slam ? SlamFrom : PopFrom));
                s.Append(_rect.DOScale(_scale, time).SetEase(slam ? Ease.InQuad : Ease.OutBack));
                s.Join(_group.DOFade(1f, time * (slam ? 0.5f : 0.6f)));
                break;
        }
        if (_tilt != 0f)
        {
            _rect.localEulerAngles = new Vector3(0f, 0f, _angle + _tilt);
            s.Join(_rect.DOLocalRotate(new Vector3(0f, 0f, _angle), time).SetEase(Ease.OutBack));
        }
    }

    // Its bits and lights start, and its picture starts moving (call when it has landed).
    public void Land()
    {
        foreach (var b in _bits) b.Play();
        foreach (var l in _lights) l.Play();
        if (_scroll != Vector2.zero)
            _picture.DOAnchorPos(_pictureStart + _scroll, _hold).SetEase(Ease.InOutSine).SetId(this).SetLink(gameObject);
        if (_push > 0f)
            _picture.DOScale(1f + _push, _hold * 2f).SetEase(Ease.OutSine).SetId(this).SetLink(gameObject);
    }

    // A new page clears this one: it fades out as it shrinks a little, over `time`.
    public void Leave(float time)
    {
        DOTween.Kill(this);
        var s = DOTween.Sequence().SetId(this).SetLink(gameObject);
        s.Append(_group.DOFade(0f, time).SetEase(Ease.InQuad));
        s.Join(_rect.DOScale(_scale * LeaveTo, time).SetEase(Ease.InQuad));
    }

    // Where a Slide / Drop / Rise starts from its place: `away` is how far, per axis.
    private Vector2 From(Vector2 away)
    {
        switch (_entrance)
        {
            case Entrance.Slide: return new Vector2(away.x, 0f);
            case Entrance.SlideLeft: return new Vector2(-away.x, 0f);
            case Entrance.Drop: return new Vector2(0f, away.y);
            default: return new Vector2(0f, -away.y);
        }
    }
}
