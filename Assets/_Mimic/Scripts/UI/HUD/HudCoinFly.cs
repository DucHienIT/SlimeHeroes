using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

// The shelf's leftovers turning into coins at the FIGHT press (FxKind.Sold, RunManager.SellFloor; the user's call,
// 2026-11-04), and the coins the belly's Resource items make after a wave (FxKind.Paid, HudView). From where each item
// lay its coins pop out, then fly into the top bar's coin, which punches as each lands, while a "+N" for the lot rises
// over the shelf. HudTopBar counts the coins in as they land (Flying).
// The coins and the gain line are authored children, reused; a lot bigger than the coins shows fewer, worth more.
public class HudCoinFly : MonoBehaviour
{
    private struct Sale
    {
        public Vector2 At;
        public int Coins;
    }

    // This object's rect: the frame, its pivot on the top-left corner, so a screen point (x, y) is (x, -y) in it.
    [SerializeField] private RectTransform _space;
    // The top bar's coin.
    [SerializeField] private RectTransform _target;
    // Anchored on the top-left corner, off at rest.
    [SerializeField] private RectTransform[] _coins;
    [SerializeField] private RectTransform _gain;
    [SerializeField] private CanvasGroup _gainGroup;
    [SerializeField] private TMP_Text _gainText;
    // Played as each item's coins land (UiSfx), at most every _landSfxGap s.
    [SerializeField] private string _landSfx;
    [SerializeField] private float _landSfxGap;

    [Header("Coins")]
    // One coin per this many coins of an item, up to _coinsPerItem.
    [SerializeField] private int _valuePerCoin;
    [SerializeField] private int _coinsPerItem;
    // Between items, and between one item's coins.
    [SerializeField] private float _itemStagger;
    [SerializeField] private float _coinStagger;
    // One item's coins sit this far apart when they pop out.
    [SerializeField] private float _spread;
    [SerializeField] private float _popTime;
    [SerializeField] private float _holdTime;
    [SerializeField] private float _flyTime;
    // The flight bows this far sideways, every other coin the other way.
    [SerializeField] private float _bow;
    [SerializeField] private float _endScale;
    [SerializeField] private float _punch;
    [SerializeField] private float _punchTime;

    [Header("Gain line")]
    // Its centre: over the shelf's middle, a screen point.
    [SerializeField] private Vector2 _gainAt;
    // It pops from this scale to 1 over _gainPop, rising _gainRise over _gainTime, fading in the last third.
    [SerializeField] private float _gainScaleFrom;
    [SerializeField] private float _gainPop;
    [SerializeField] private float _gainRise;
    [SerializeField] private float _gainTime;

    private readonly List<Sale> _sales = new List<Sale>(BellyLayout.ShelfCapacity);
    private int _nextCoin;

    // Coins sold whose picture has not landed yet: the top bar shows the run's coins less these.
    public int Flying { get; private set; }

    public void Add(in FxEvent e) => Add(new Vector2(e.X, e.Y), (int)e.Value);

    // at: a screen point (logical px, y down).
    public void Add(Vector2 at, int coins) => _sales.Add(new Sale { At = at, Coins = coins });

    // After the FeedbackRouter: the sales of this frame fly as one lot.
    public void Tick()
    {
        if (_sales.Count == 0) return;
        int total = 0;
        for (int i = 0; i < _sales.Count; i++)
        {
            total += _sales[i].Coins;
            Fly(_sales[i], i * _itemStagger);
        }
        _sales.Clear();
        ShowGain(total);
    }

    // Back to the menu: whatever still flies is dropped.
    public void Stop()
    {
        _sales.Clear();
        if (Flying == 0 && !_gain.gameObject.activeSelf) return;
        DOTween.Kill(this);
        DOTween.Kill(_target);
        foreach (var c in _coins) c.gameObject.SetActive(false);
        _gain.gameObject.SetActive(false);
        _target.localScale = Vector3.one;
        Flying = 0;
    }

    private void Fly(Sale s, float delay)
    {
        int n = Mathf.Clamp(Mathf.CeilToInt(s.Coins / (float)_valuePerCoin), 1, _coinsPerItem);
        Flying += s.Coins;
        int left = s.Coins;
        Vector2 end = _space.InverseTransformPoint(_target.position);
        for (int k = 0; k < n; k++)
        {
            int worth = k == n - 1 ? left : s.Coins / n;
            left -= worth;
            var c = NextCoin();
            if (c == null) { Flying -= worth; continue; }
            var from = new Vector2(s.At.x + (k - (n - 1) / 2f) * _spread, -s.At.y);
            Launch(c, from, end, delay + k * _coinStagger, (_nextCoin & 1) == 0 ? _bow : -_bow, worth, k == n - 1);
        }
    }

    // A coin off at rest, or null when all are flying.
    private RectTransform NextCoin()
    {
        for (int i = 0; i < _coins.Length; i++)
        {
            var c = _coins[(_nextCoin + i) % _coins.Length];
            if (c.gameObject.activeSelf) continue;
            _nextCoin = (_nextCoin + i + 1) % _coins.Length;
            return c;
        }
        return null;
    }

    private void Launch(RectTransform c, Vector2 from, Vector2 end, float delay, float bow, int worth, bool last)
    {
        c.gameObject.SetActive(true);
        c.anchoredPosition = from;
        c.localScale = Vector3.zero;
        var mid = (from + end) / 2f + Vector2.Perpendicular((end - from).normalized) * bow;
        var seq = DOTween.Sequence().SetId(this).SetLink(gameObject);
        seq.AppendInterval(delay);
        seq.Append(c.DOScale(1f, _popTime).SetEase(Ease.OutBack));
        seq.AppendInterval(_holdTime);
        seq.Append(DOTween.To(t =>
        {
            float u = 1f - t;
            c.anchoredPosition = u * u * from + 2f * u * t * mid + t * t * end;
        }, 0f, 1f, _flyTime).SetEase(Ease.InQuad));
        seq.Join(c.DOScale(_endScale, _flyTime).SetEase(Ease.InQuad));
        seq.OnComplete(() =>
        {
            c.gameObject.SetActive(false);
            Flying -= worth;
            if (!last) return;
            DOTween.Kill(_target);
            _target.localScale = Vector3.one;
            _target.DOPunchScale(Vector3.one * _punch, _punchTime, 1, 0f).SetId(_target).SetLink(gameObject);
            var audio = AudioManager.Instance;
            if (audio != null) audio.PlayThrottled("sfx_" + _landSfx, _landSfxGap);
        });
    }

    private void ShowGain(int total)
    {
        _gainText.text = "+" + UiFormat.N(total);
        _gain.gameObject.SetActive(true);
        _gain.anchoredPosition = new Vector2(_gainAt.x, -_gainAt.y);
        _gain.localScale = Vector3.one * _gainScaleFrom;
        _gainGroup.alpha = 0f;
        var seq = DOTween.Sequence().SetId(this).SetLink(gameObject);
        seq.Append(_gainGroup.DOFade(1f, _gainPop));
        seq.Join(_gain.DOScale(1f, _gainPop).SetEase(Ease.OutBack));
        seq.Join(_gain.DOAnchorPosY(-_gainAt.y + _gainRise, _gainTime).SetEase(Ease.OutQuad));
        seq.Insert(_gainTime * 2f / 3f, _gainGroup.DOFade(0f, _gainTime / 3f));
        seq.OnComplete(() => _gain.gameObject.SetActive(false));
    }
}
