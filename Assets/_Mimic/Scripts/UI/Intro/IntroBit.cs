using DG.Tweening;
using UnityEngine;

// A piece of an intro panel's own art (a speech bubble, alert strokes, the zZ) cut out and laid exactly over itself
// in the panel (tools/mimic/intro/cut_intro.py). When its panel lands it hits (grows, springs back) and may then keep
// breathing. It only ever grows over its copy in the panel (scale >= 1), so that copy never shows from under it.
public class IntroBit : MonoBehaviour
{
    // Seconds after its panel lands.
    [SerializeField] private float _delay;
    // Played with the hit as Audio/sfx_<name>; empty = silent.
    [SerializeField] private string _sfx;
    // The hit: grows by this share (0.35 = x1.35) and springs back over _hitTime. 0 = no hit.
    [SerializeField] private float _hit;
    [SerializeField] private float _hitTime;
    // Then swells by this share and back, once every _breatheTime, until the intro ends. 0 = still.
    [SerializeField] private float _breathe;
    [SerializeField] private float _breatheTime;

    public void Rest()
    {
        DOTween.Kill(this);
        transform.localScale = Vector3.one;
    }

    public void Play()
    {
        Rest();
        var s = DOTween.Sequence().SetId(this).SetLink(gameObject);
        s.AppendInterval(_delay);
        if (!string.IsNullOrEmpty(_sfx)) s.AppendCallback(() => UiSfx.Play(_sfx));
        // elasticity 0: the punch swings between x1 and its peak, never under x1
        if (_hit > 0f) s.Append(transform.DOPunchScale(Vector3.one * _hit, _hitTime, 6, 0f));
        if (_breathe > 0f) s.AppendCallback(Breathe);
    }

    private void Breathe()
    {
        transform.DOScale(1f + _breathe, _breatheTime * 0.5f).SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo).SetId(this).SetLink(gameObject);
    }
}
