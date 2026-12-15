using System;
using DG.Tweening;
using UnityEngine;

// The points of a claim pouring from the CLAIM button into the track's medal (2026-12-14, the user's call: they
// just popped into the bar). Medal pictures, the authored `_drops` (off at rest, reused), pop out around each button
// that paid (one Play per button) one after another and fly in a bow to the medal, which punches as each one lands;
// each carries its share of the points and hands it to `onLand` as it arrives (DailyTrack grows the bar and counts the
// medal by it).
// Everything is in world positions. The layer is a stretched child of the page, outside the scroll view: the drops are
// not clipped by it and draw over the rows. The medal is read live while they fly, so a list that scrolls under them
// cannot make them miss it. Like HudCoinFly, which does the same for the top bar's coin.
// Where some of a claim's points come from: a CLAIM button's world position, and what its quest paid.
public struct PointSource
{
    public Vector3 From;
    public int Points;
}

public class PointFly : MonoBehaviour
{
    // The track's medal: where the drops fly to and what punches.
    [SerializeField] private RectTransform _target;
    // Off at rest.
    [SerializeField] private RectTransform[] _drops;
    [Header("Drops")]
    // One drop per this many points, up to the pool.
    [SerializeField] private int _pointsPerDrop;
    // Between one drop and the next.
    [SerializeField] private float _stagger;
    // A drop pops out this far from the button (canvas px), each on another side.
    [SerializeField] private float _spread;
    [SerializeField] private float _popTime;
    [SerializeField] private float _holdTime;
    [SerializeField] private float _flyTime;
    // The flight bows this far sideways, every other drop the other way.
    [SerializeField] private float _bow;
    [SerializeField] private float _endScale;
    [Header("Medal")]
    [SerializeField] private float _punch;
    [SerializeField] private float _punchTime;
    // Played as each drop lands (UiSfx), at most every _landSfxGap s.
    [SerializeField] private string _landSfx;
    [SerializeField] private float _landSfxGap;

    // Golden angle: neighbours in the pour never pop out on the same side.
    private const float GoldenAngle = 2.39996f;

    private int _next;

    // from: the CLAIM button's world position. The points split over the drops; `onLand(share)` runs as each lands.
    // `delay`: seconds before the first drop pops (a claim of several quests starts each button a little after the last).
    public void Play(Vector3 from, int points, float delay, Action<int> onLand)
    {
        int n = Mathf.Clamp(Mathf.CeilToInt(points / (float)Mathf.Max(1, _pointsPerDrop)), 1, _drops.Length);
        float scale = transform.lossyScale.x;
        int left = points;
        for (int k = 0; k < n; k++)
        {
            int worth = k == n - 1 ? left : points / n;
            left -= worth;
            var drop = NextDrop();
            // Every drop is flying: the points are not lost, they just arrive at once.
            if (drop == null)
            {
                onLand?.Invoke(worth);
                continue;
            }
            float angle = (_next + k) * GoldenAngle;
            var start = from + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * (_spread * scale * (0.6f + 0.4f * (k % 3) / 2f));
            Launch(drop, start, delay + k * _stagger, (k & 1) == 0 ? _bow : -_bow, worth, onLand);
        }
    }

    // Back to the page's start: whatever still flies is dropped (its points are shown at once by the track).
    public void Stop()
    {
        DOTween.Kill(this);
        DOTween.Kill(_target);
        _target.localScale = Vector3.one;
        for (int i = 0; i < _drops.Length; i++) _drops[i].gameObject.SetActive(false);
    }

    // A drop at rest, or null when all are flying.
    private RectTransform NextDrop()
    {
        for (int i = 0; i < _drops.Length; i++)
        {
            var d = _drops[(_next + i) % _drops.Length];
            if (d.gameObject.activeSelf) continue;
            _next = (_next + i + 1) % _drops.Length;
            return d;
        }
        return null;
    }

    private void Launch(RectTransform drop, Vector3 start, float delay, float bow, int worth, Action<int> onLand)
    {
        float scale = transform.lossyScale.x;
        drop.gameObject.SetActive(true);
        drop.position = start;
        drop.localScale = Vector3.zero;
        var seq = DOTween.Sequence().SetId(this).SetUpdate(true).SetLink(gameObject);
        seq.AppendInterval(delay);
        seq.Append(drop.DOScale(1f, _popTime).SetEase(Ease.OutBack));
        seq.AppendInterval(_holdTime);
        seq.Append(DOTween.To(t =>
        {
            // The medal as it is now: the list may be scrolling.
            Vector3 end = _target.position;
            Vector2 way = end - start;
            Vector3 mid = (start + end) * 0.5f + (Vector3)(Vector2.Perpendicular(way.normalized) * (bow * scale));
            float u = 1f - t;
            drop.position = u * u * start + 2f * u * t * mid + t * t * end;
        }, 0f, 1f, _flyTime).SetEase(Ease.InQuad));
        seq.Join(drop.DOScale(_endScale, _flyTime).SetEase(Ease.InQuad));
        seq.OnComplete(() =>
        {
            drop.gameObject.SetActive(false);
            Land();
            onLand?.Invoke(worth);
        });
    }

    // The medal takes a hit, and a tick.
    private void Land()
    {
        DOTween.Kill(_target);
        _target.localScale = Vector3.one;
        _target.DOPunchScale(Vector3.one * _punch, _punchTime, 1, 0f).SetId(_target).SetUpdate(true).SetLink(gameObject);
        var audio = AudioManager.Instance;
        if (audio != null && !string.IsNullOrEmpty(_landSfx)) audio.PlayThrottled("sfx_" + _landSfx, _landSfxGap);
    }
}
