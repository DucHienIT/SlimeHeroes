using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// A soft light on an intro panel (glowing eyes, a torch, the doorway, a mage's orb): the white glow sprite tinted in
// the prefab, whose alpha there is its full strength. It comes up when its panel lands, then pulses (a slow dip and
// back) or flickers (random dips, for flames) until the intro ends.
public class IntroLight : MonoBehaviour
{
    private const int FlickerSteps = 6;

    [SerializeField] private Image _image;
    // Seconds after its panel lands, then the time it takes to come up.
    [SerializeField] private float _delay;
    [SerializeField] private float _fadeTime;
    // The lowest alpha of the pulse or flicker, as a share of full.
    [SerializeField] private float _low;
    // Pulse: one dip and back. Flicker: the average step.
    [SerializeField] private float _period;
    [SerializeField] private bool _flicker;

    // The prefab's alpha, read before anything dims it.
    private float _full = -1f;

    public void Rest()
    {
        if (_full < 0f) _full = _image.color.a;
        DOTween.Kill(this);
        SetAlpha(0f);
    }

    public void Play()
    {
        Rest();
        var s = DOTween.Sequence().SetId(this).SetLink(gameObject);
        s.AppendInterval(_delay);
        s.Append(_image.DOFade(_full, _fadeTime));
        s.AppendCallback(_flicker ? (TweenCallback)Flicker : Pulse);
    }

    private void Pulse()
    {
        _image.DOFade(_full * _low, _period * 0.5f).SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo).SetId(this).SetLink(gameObject);
    }

    private void Flicker()
    {
        var s = DOTween.Sequence().SetId(this).SetLink(gameObject).SetLoops(-1);
        for (int i = 0; i < FlickerSteps; i++)
            s.Append(_image.DOFade(_full * Random.Range(_low, 1f), _period * Random.Range(0.6f, 1.4f)));
        s.Append(_image.DOFade(_full, _period));
    }

    private void SetAlpha(float a)
    {
        var c = _image.color;
        c.a = a;
        _image.color = c;
    }
}
