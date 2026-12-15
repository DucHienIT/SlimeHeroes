using DG.Tweening;
using UnityEngine;

// The Mimic on the Equipment tab, idling: it breathes (squashing on its feet), blinks now and then (the shut lids
// laid over its eyes), wags its tongue and every few seconds pulls the tongue in and sticks it out again. On the
// rig that holds the body, the tongue and the lids; the Equipment page's pop-in scales the Character above it.
public class MimicIdle : MonoBehaviour
{
    // Pivot on the chest's feet.
    [SerializeField] private RectTransform _rig;
    // Pivot at the tongue's root in the mouth.
    [SerializeField] private RectTransform _tongue;
    [SerializeField] private GameObject _eyesShut;

    [Header("Breathing (s)")]
    [SerializeField] private float _breathTime;
    // The height grows by this share while the width gives up half of it.
    [SerializeField] private float _breathSquash;

    [Header("Blink (s)")]
    // The next blink comes this long after the last, at random between x and y.
    [SerializeField] private Vector2 _blinkEvery;
    [SerializeField] private float _blinkTime;
    [SerializeField] private float _doubleBlinkChance;

    [Header("Tongue (s, degrees)")]
    [SerializeField] private float _wagAngle;
    [SerializeField] private float _wagTime;
    [SerializeField] private Vector2 _lickEvery;
    // The tongue shrinks to this scale toward its root, holds, and springs back out.
    [SerializeField] private Vector2 _lickInScale;
    [SerializeField] private float _lickInTime;
    [SerializeField] private float _lickHold;
    [SerializeField] private float _lickOutTime;

    private void OnEnable()
    {
        _rig.localScale = Vector3.one;
        _rig.DOScale(new Vector3(1f - _breathSquash / 2f, 1f + _breathSquash, 1f), _breathTime)
            .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetId(this).SetUpdate(true).SetLink(gameObject);

        _tongue.localScale = Vector3.one;
        _tongue.localRotation = Quaternion.Euler(0f, 0f, -_wagAngle);
        _tongue.DOLocalRotate(new Vector3(0f, 0f, _wagAngle), _wagTime)
            .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetId(this).SetUpdate(true).SetLink(gameObject);

        _eyesShut.SetActive(false);
        After(Random.Range(_blinkEvery.x, _blinkEvery.y), Blink);
        After(Random.Range(_lickEvery.x, _lickEvery.y), Lick);
    }

    private void OnDisable()
    {
        DOTween.Kill(this);
        _eyesShut.SetActive(false);
    }

    private void After(float delay, TweenCallback then)
    {
        DOVirtual.DelayedCall(delay, then).SetId(this).SetUpdate(true).SetLink(gameObject);
    }

    private void Blink()
    {
        bool twice = Random.value < _doubleBlinkChance;
        var s = DOTween.Sequence().SetId(this).SetUpdate(true).SetLink(gameObject);
        s.AppendCallback(() => _eyesShut.SetActive(true));
        s.AppendInterval(_blinkTime);
        s.AppendCallback(() => _eyesShut.SetActive(false));
        if (twice)
        {
            s.AppendInterval(_blinkTime);
            s.AppendCallback(() => _eyesShut.SetActive(true));
            s.AppendInterval(_blinkTime);
            s.AppendCallback(() => _eyesShut.SetActive(false));
        }
        s.OnComplete(() => After(Random.Range(_blinkEvery.x, _blinkEvery.y), Blink));
    }

    private void Lick()
    {
        var s = DOTween.Sequence().SetId(this).SetUpdate(true).SetLink(gameObject);
        s.Append(_tongue.DOScale(new Vector3(_lickInScale.x, _lickInScale.y, 1f), _lickInTime).SetEase(Ease.InBack));
        s.AppendInterval(_lickHold);
        s.Append(_tongue.DOScale(Vector3.one, _lickOutTime).SetEase(Ease.OutBack));
        s.OnComplete(() => After(Random.Range(_lickEvery.x, _lickEvery.y), Lick));
    }
}
