using DG.Tweening;
using UnityEngine;

// The demo's looping CSS animations: bob (ready chest, news icon) and pulse (ready buttons), plus a sweep (a light
// streak crossing a button, clipped by a RectMask2D on it, then waiting off to the side).
// Play(true) starts it, Play(false) stops it and puts the rect back. Only a bob or a sweep touches the position:
// a pulse target may sit in a layout group (the quest CLAIM button), and writing back a position read
// before the layout ran would throw it out of its slot.
public class UiLoop : MonoBehaviour
{
    public enum Kind { Bob, Pulse, Sweep }

    [SerializeField] private RectTransform _target;
    [SerializeField] private Kind _kind;
    // Bob: rise in canvas units. Pulse: peak scale. Sweep: the pass runs from x -amount to +amount.
    [SerializeField] private float _amount;
    // Seconds for one full cycle.
    [SerializeField] private float _period;
    // Sweep: seconds of the pass itself; the rest of the cycle it waits off to the side.
    [SerializeField] private float _sweepTime;

    private bool _on;
    private Vector2 _restPos;
    private bool _haveRest;

    public void Play(bool on)
    {
        if (on == _on) return;
        _on = on;
        Rest();
        if (!on) return;
        float half = _period * 0.5f;
        if (_kind == Kind.Bob)
            _target.DOAnchorPosY(_restPos.y + _amount, half).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);
        else if (_kind == Kind.Pulse)
            _target.DOScale(_amount, half).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);
        else
            DOTween.Sequence().SetTarget(_target).SetUpdate(true).SetLink(gameObject)
                .Append(_target.DOAnchorPosX(_amount, _sweepTime).SetEase(Ease.InOutSine))
                .AppendInterval(Mathf.Max(0f, _period - _sweepTime))
                .SetLoops(-1, LoopType.Restart);
    }

    private void OnDisable()
    {
        // a hidden page drops its loops; the next Play(true) restarts them
        if (!_on) return;
        _on = false;
        Rest();
    }

    private void Rest()
    {
        DOTween.Kill(_target);
        _target.localScale = Vector3.one;
        if (_kind == Kind.Pulse) return;
        if (!_haveRest)
        {
            _restPos = _target.anchoredPosition;
            _haveRest = true;
        }
        // a sweep rests at the start of its pass, off the button
        _target.anchoredPosition = _kind == Kind.Sweep ? new Vector2(-_amount, _restPos.y) : _restPos;
    }
}
