using DG.Tweening;
using UnityEngine;

// One panel of the intro comic: its picture, the bits and lights on it, how it comes in, and what its landing does
// (sound and screen flash; IntroComic plays those). The layout puts it in a slot (Place): it takes the slot's place,
// width and tilt, and its entrance runs from there.
public class IntroPanel : MonoBehaviour
{
    public enum Entrance { Fade, Slide, Drop, Pop, Slam, SlideLeft }

    // Pop / Slam start at this scale of the rest scale.
    private const float PopFrom = 0.8f;
    private const float SlamFrom = 1.35f;

    [SerializeField] private RectTransform _rect;
    [SerializeField] private CanvasGroup _group;
    // The small blurred copy stretched over the screen behind the comic while this panel is on.
    [SerializeField] private Sprite _blur;
    [SerializeField] private Entrance _entrance;
    // It comes in turned this many degrees more than its slot (anticlockwise) and settles with an OutBack.
    [SerializeField] private float _tilt;
    // Seconds the camera stays on it once it has landed.
    [SerializeField] private float _hold;
    [Header("Landing")]
    [SerializeField] private string _sfx;
    // Screen flash; alpha 0 = none.
    [SerializeField] private Color _flash;
    [SerializeField] private IntroBit[] _bits;
    [SerializeField] private IntroLight[] _lights;

    private Vector2 _rest;
    private float _scale = 1f;
    private float _angle;

    public Sprite Blur => _blur;
    public float Hold => _hold;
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
                _rect.anchoredPosition = _rest + (_entrance == Entrance.Drop ? new Vector2(0f, size.y * slide)
                    : new Vector2(size.x * slide * (_entrance == Entrance.Slide ? 1f : -1f), 0f));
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

    // Its bits and lights start (call when it has landed).
    public void Land()
    {
        foreach (var b in _bits) b.Play();
        foreach (var l in _lights) l.Play();
    }
}
