using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The top star's showcase (the user's call, 2026-11-12, from a reference video's "gear maxed" screen; star 4 keeps the
// evolve banner). A merge to the top star (RunManager.Showcase) stops the run and fills the screen with it: the item
// bursts in on its rays with one soft flash, a shock ring and sparks, the title comes down, its stars pop in one by
// one, the last one slamming, its name and tags come up, then the card of its new power (its top evolution) rises
// locked and breaks open: the card alone flashes, a ring and sparks burst out of its lock. Nothing shakes, and the
// screen flashes once only
// (the user's calls, 2026-11-12). It stays
// _readHold for the card to be read, then closes itself (no TAP TO CONTINUE, the user's call). No tap skips it (the
// user's call, 2026-11-12): it always plays to the end, its Dim taking every click meanwhile.
// Closing (MimicGameManager.CloseShowcase): the picture is the item flying down into its place now (ItemFlight,
// from Icon's centre and box: keep ItemFlight.ShowcaseX / ShowcaseY / ShowcaseBox in step), and the rest fades out.
// Everything runs on screen time (SetUpdate(true)): the run, and Time.timeScale with it, stands still under it.
public class HudShowcase : MonoBehaviour
{
    [Header("Rig")]
    [SerializeField] private GameObject _root;
    [SerializeField] private CanvasGroup _group;
    // Full screen and a raycast target: no click gets past it while the showcase is up.
    [SerializeField] private CanvasGroup _dim;
    [SerializeField] private CanvasGroup _blink;
    [SerializeField] private CanvasGroup _raysBack;
    [SerializeField] private CanvasGroup _rays;
    [SerializeField] private CanvasGroup _glow;
    [SerializeField] private CanvasGroup _ring;
    [SerializeField] private RectTransform[] _sparks;
    [SerializeField] private Image _icon;
    [SerializeField] private CanvasGroup _title;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private RectTransform[] _stars;
    [SerializeField] private CanvasGroup _name;
    [SerializeField] private TMP_Text _nameText;
    // One pill a tag, in ItemTags order (the first is the type); an item with more tags shows the first ones.
    [SerializeField] private Image[] _tagPills;
    [SerializeField] private TMP_Text[] _tagTexts;
    [SerializeField] private CanvasGroup _card;
    [SerializeField] private Image _cardIcon;
    [SerializeField] private TMP_Text _powerName;
    [SerializeField] private TMP_Text _powerDesc;
    // Over the card while it is locked: a shade and the locked header. The lock flies off when it opens.
    [SerializeField] private CanvasGroup _locked;
    [SerializeField] private CanvasGroup _lock;
    [SerializeField] private CanvasGroup _openHeader;
    [SerializeField] private CanvasGroup _cardFlash;
    // On the lock's badge: a ring that swells out and fades, and sparks flying out all round, as it breaks open.
    [SerializeField] private CanvasGroup _badgeRing;
    [SerializeField] private RectTransform[] _cardSparks;
    [SerializeField] private MimicPalette _palette;

    [Header("Look")]
    // A tag's name on a dark pill, and on a light one (MimicPalette.DarkTextAbove).
    [SerializeField] private Color _tagTextLight;
    [SerializeField] private Color _tagTextDark;
    [SerializeField] private float _pillPadX = 16f;
    [SerializeField] private float _pillGap = 10f;

    [Header("Sound (sfx_<name>; the merge itself plays sfx_evolve)")]
    [SerializeField] private string _slamSfx = "boom";
    [SerializeField] private string _starSfx = "place";
    [SerializeField] private string _lastStarSfx = "merge";
    [SerializeField] private string _unlockSfx = "evolve";

    [Header("1 - open: dim, flash, the item bursts in")]
    [SerializeField] private float _dimIn = 0.15f;
    // The one full-screen flash, soft, as it opens (the user's call, 2026-11-12: it flashed too much).
    [SerializeField] private float _openBlink = 0.3f;
    [SerializeField] private float _openBlinkOut = 0.3f;
    [SerializeField] private float _popTime = 0.5f;
    [SerializeField] private float _popOvershoot = 2.2f;
    [SerializeField] private float _popTurn = -14f;
    [SerializeField] private float _raysIn = 0.5f;
    [SerializeField] private float _raysFromScale = 0.3f;
    [SerializeField] private float _raysBackAlpha = 0.3f;
    // Seconds a turn; the back rays turn the other way, slower.
    [SerializeField] private float _raysSpin = 14f;
    [SerializeField] private float _raysBackSpin = 22f;
    [SerializeField] private float _glowBreathe = 1.1f;
    [SerializeField] private float _glowBreatheScale = 1.08f;
    [SerializeField] private float _ringTime = 0.65f;
    [SerializeField] private float _ringScale = 3f;
    [SerializeField] private float _ringAlpha = 0.6f;
    [SerializeField] private float _sparkLife = 0.75f;
    [SerializeField] private float _sparkNear = 200f;
    [SerializeField] private float _sparkFar = 280f;

    [Header("2 - the title slams down")]
    [SerializeField] private float _titleAt = 0.35f;
    [SerializeField] private float _titleFromScale = 2.6f;
    [SerializeField] private float _titleTime = 0.22f;

    [Header("3 - stars, name, tags")]
    [SerializeField] private float _starsAt = 0.75f;
    [SerializeField] private float _starStep = 0.13f;
    [SerializeField] private float _starTime = 0.28f;
    [SerializeField] private float _lastStarFromScale = 2.4f;
    [SerializeField] private float _nameAfter = 0.15f;
    [SerializeField] private float _nameTime = 0.3f;
    [SerializeField] private float _nameRise = 24f;
    [SerializeField] private float _tagStep = 0.08f;
    [SerializeField] private float _tagTime = 0.25f;

    [Header("4 - the power card: in locked, then it breaks open")]
    [SerializeField] private float _cardAfter = 0.2f;
    [SerializeField] private float _cardTime = 0.35f;
    [SerializeField] private float _cardRise = 60f;
    // The card shows locked this long before it breaks open.
    [SerializeField] private float _lockedHold = 0.3f;
    [SerializeField] private float _lockFly = 0.3f;
    [SerializeField] private float _lockFlyUp = 40f;
    [SerializeField] private float _lockFlyScale = 1.8f;
    // The card's own flash as it opens (the screen does not flash).
    [SerializeField] private float _cardFlashPeak = 0.7f;
    [SerializeField] private float _flashIn = 0.06f;
    [SerializeField] private float _flashOut = 0.3f;
    [SerializeField] private float _headerFromScale = 2f;
    [SerializeField] private float _headerTime = 0.25f;
    [SerializeField] private float _badgeRingScale = 2.6f;
    [SerializeField] private float _badgeRingTime = 0.5f;
    [SerializeField] private float _cardSparkLife = 0.6f;
    [SerializeField] private float _cardSparkFar = 140f;
    [SerializeField] private float _cardSparkNear = 95f;

    [Header("5 - it closes itself")]
    // Once it has played it stays this long, for the card to be read, then the item flies down.
    [SerializeField] private float _readHold = 1.2f;
    [SerializeField] private float _fadeOut = 0.25f;

    private MimicGameManager _game;
    private ItemInstance _shown;
    private bool _closing;
    private Sequence _sequence;
    private Tween _raysTween, _raysBackTween, _glowTween, _fadeTween;
    private Vector2 _nameRest, _cardRest, _lockRest;

    // Up, or fading out once closed.
    public bool Active => _shown != null;

    private void Awake()
    {
        _nameRest = Rect(_name).anchoredPosition;
        _cardRest = Rect(_card).anchoredPosition;
        _lockRest = Rect(_lock).anchoredPosition;
        _root.SetActive(false);
    }

    public void Bind(MimicGameManager game) => _game = game;

    // Closed under it some other way (the run was left from the pause): gone at once.
    public void Tick(RunManager run)
    {
        if (_shown != null && !_closing && (run == null || run.Showcase != _shown)) Hide();
    }

    public void Show(string title, ItemInstance it, Sprite icon)
    {
        KillTweens();
        _shown = it;
        _closing = false;
        _root.SetActive(true);
        ResetRig(title, it, icon);

        _raysTween = Spin(_rays.transform, -360f, _raysSpin);
        _raysBackTween = Spin(_raysBack.transform, 360f, _raysBackSpin);
        var s = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        Open(s);
        float t = Title(s);
        t = Stars(s, t);
        t = NameAndTags(s, t);
        Card(s, t);
        s.AppendInterval(_readHold);
        s.OnComplete(Finished);
        _sequence = s;
    }

    private void ResetRig(string title, ItemInstance it, Sprite icon)
    {
        _group.alpha = 1f;
        _group.blocksRaycasts = true;
        _dim.alpha = 0f;
        _blink.alpha = 0f;
        Prime(_rays, _raysFromScale);
        Prime(_raysBack, _raysFromScale);
        Prime(_glow, 0.5f);
        Prime(_ring, 0.3f);
        for (int i = 0; i < _sparks.Length; i++) Park(_sparks[i]);
        _icon.sprite = icon;
        _icon.enabled = true;
        _icon.transform.localScale = Vector3.zero;
        _icon.transform.localRotation = Quaternion.Euler(0f, 0f, _popTurn);
        _titleText.text = title;
        Prime(_title, _titleFromScale);
        int stars = Mathf.Min(it.Star, _stars.Length);
        for (int i = 0; i < _stars.Length; i++)
        {
            _stars[i].gameObject.SetActive(i < stars);
            _stars[i].localScale = Vector3.zero;
        }
        _nameText.text = it.Def.Name;
        _name.alpha = 0f;
        Rect(_name).anchoredPosition = _nameRest - new Vector2(0f, _nameRise);
        FillTags(it.Def.Tags);
        _card.alpha = 0f;
        _card.transform.localScale = Vector3.one;
        Rect(_card).anchoredPosition = _cardRest - new Vector2(0f, _cardRise);
        _cardIcon.sprite = icon;
        _powerName.text = it.Name;
        _powerDesc.text = it.Evo != null ? it.Evo.Desc : "";
        _locked.alpha = 1f;
        _lock.alpha = 1f;
        _lock.transform.localScale = Vector3.one;
        _lock.transform.localRotation = Quaternion.identity;
        Rect(_lock).anchoredPosition = _lockRest;
        Prime(_openHeader, _headerFromScale);
        _cardFlash.alpha = 0f;
        Prime(_badgeRing, 0.6f);
        for (int i = 0; i < _cardSparks.Length; i++) Park(_cardSparks[i]);
    }

    // ---- 1: the dim comes over the run, a flash, and the item bursts in on its rays
    private void Open(Sequence s)
    {
        s.Insert(0f, _dim.DOFade(1f, _dimIn));
        _blink.alpha = _openBlink;
        s.Insert(0f, _blink.DOFade(0f, _openBlinkOut).SetEase(Ease.OutQuad));
        s.Insert(0f, _icon.transform.DOScale(1f, _popTime).SetEase(Ease.OutBack, _popOvershoot));
        s.Insert(0f, _icon.transform.DOLocalRotate(Vector3.zero, _popTime).SetEase(Ease.OutBack));
        s.Insert(0f, _rays.DOFade(1f, _raysIn * 0.6f));
        s.Insert(0f, _rays.transform.DOScale(1f, _raysIn).SetEase(Ease.OutBack));
        s.Insert(0f, _raysBack.DOFade(_raysBackAlpha, _raysIn * 0.6f));
        s.Insert(0f, _raysBack.transform.DOScale(1f, _raysIn * 1.3f).SetEase(Ease.OutBack));
        s.Insert(0f, _glow.DOFade(1f, _raysIn * 0.6f));
        s.Insert(0f, _glow.transform.DOScale(1f, _raysIn).SetEase(Ease.OutCubic));
        s.InsertCallback(_raysIn, Breathe);
        _ring.alpha = _ringAlpha;
        s.Insert(0f, _ring.transform.DOScale(_ringScale, _ringTime).SetEase(Ease.OutCubic));
        s.Insert(0f, _ring.DOFade(0f, _ringTime).SetEase(Ease.InQuad));
        Burst(s, 0.05f, _sparks, _sparkLife, _sparkFar, _sparkFar, _sparkNear);
    }

    // ---- 2: the title comes down from big and lands with a sound
    private float Title(Sequence s)
    {
        float t = _titleAt;
        s.Insert(t, _title.DOFade(1f, _titleTime * 0.5f));
        s.Insert(t, _title.transform.DOScale(1f, _titleTime).SetEase(Ease.InQuad));
        t += _titleTime;
        s.InsertCallback(t, () => Sfx(_slamSfx));
        return t;
    }

    // ---- 3: the stars pop in one by one, the last one slams down; then the name comes up and the tags pop
    private float Stars(Sequence s, float t)
    {
        t = Mathf.Max(t, _starsAt);
        int n = 0;
        for (int i = 0; i < _stars.Length; i++) if (_stars[i].gameObject.activeSelf) n++;
        for (int i = 0; i < n; i++)
        {
            var star = _stars[i];
            float at = t + i * _starStep;
            if (i < n - 1)
            {
                s.InsertCallback(at, () => Sfx(_starSfx));
                s.Insert(at, star.DOScale(1f, _starTime).SetEase(Ease.OutBack, 2f));
                continue;
            }
            // The top star comes down from big, a beat later.
            at += _starStep;
            s.InsertCallback(at, () => star.localScale = Vector3.one * _lastStarFromScale);
            s.Insert(at, star.DOScale(1f, _starTime * 0.7f).SetEase(Ease.InQuad));
            s.InsertCallback(at + _starTime * 0.7f, () => Sfx(_lastStarSfx));
            return at + _starTime;
        }
        return t;
    }

    private float NameAndTags(Sequence s, float t)
    {
        t += _nameAfter;
        s.Insert(t, _name.DOFade(1f, _nameTime));
        s.Insert(t, Rect(_name).DOAnchorPos(_nameRest, _nameTime).SetEase(Ease.OutCubic));
        float at = t + _nameTime * 0.5f;
        for (int i = 0; i < _tagPills.Length; i++)
        {
            if (!_tagPills[i].gameObject.activeSelf) continue;
            s.Insert(at, _tagPills[i].transform.DOScale(1f, _tagTime).SetEase(Ease.OutBack, 2f));
            at += _tagStep;
        }
        return Mathf.Max(t + _nameTime, at);
    }

    // ---- 4: the card rises locked, sits a moment, then breaks open: its flash, a ring and sparks out of the lock, the
    // new header
    private void Card(Sequence s, float t)
    {
        t += _cardAfter;
        s.Insert(t, _card.DOFade(1f, _cardTime));
        s.Insert(t, Rect(_card).DOAnchorPos(_cardRest, _cardTime).SetEase(Ease.OutCubic));
        t += _cardTime + _lockedHold;

        s.InsertCallback(t, () => Sfx(_unlockSfx));
        s.Insert(t, Rect(_lock).DOAnchorPos(_lockRest + new Vector2(0f, _lockFlyUp), _lockFly).SetEase(Ease.OutCubic));
        s.Insert(t, _lock.transform.DOScale(_lockFlyScale, _lockFly).SetEase(Ease.OutCubic));
        s.Insert(t, _lock.DOFade(0f, _lockFly).SetEase(Ease.InQuad));
        s.Insert(t, _locked.DOFade(0f, _flashOut * 0.6f));
        s.Insert(t, _cardFlash.DOFade(_cardFlashPeak, _flashIn));
        s.Insert(t + _flashIn, _cardFlash.DOFade(0f, _flashOut).SetEase(Ease.InQuad));
        s.Insert(t, _openHeader.DOFade(1f, _headerTime * 0.5f));
        s.Insert(t, _openHeader.transform.DOScale(1f, _headerTime).SetEase(Ease.OutBack, 2f));
        s.InsertCallback(t, () => _badgeRing.alpha = 1f);
        s.Insert(t, _badgeRing.transform.DOScale(_badgeRingScale, _badgeRingTime).SetEase(Ease.OutCubic));
        s.Insert(t, _badgeRing.DOFade(0f, _badgeRingTime).SetEase(Ease.InQuad));
        Burst(s, t, _cardSparks, _cardSparkLife, _cardSparkFar, _cardSparkFar, _cardSparkNear);
    }


    // Sparks fly out from their parent's centre all round, every other one less far (an ellipse rx by ry for the far
    // ones), swelling in and shrinking out, turning.
    private static void Burst(Sequence s, float at, RectTransform[] sparks, float life, float rx, float ry, float near)
    {
        int n = sparks.Length;
        for (int i = 0; i < n; i++)
        {
            var spark = sparks[i];
            float a = (i + (i % 2 == 0 ? 0f : 0.35f)) * Mathf.PI * 2f / n;
            float k = i % 2 == 0 ? 1f : near / Mathf.Max(1f, ry);
            var to = new Vector2(Mathf.Cos(a) * rx * k, Mathf.Sin(a) * ry * k);
            s.Insert(at, spark.DOAnchorPos(to, life).SetEase(Ease.OutCubic));
            s.Insert(at, spark.DOScale(1f, life * 0.3f).SetEase(Ease.OutBack));
            s.Insert(at + life * 0.3f, spark.DOScale(0f, life * 0.7f).SetEase(Ease.InQuad));
            s.Insert(at, spark.DOLocalRotate(new Vector3(0f, 0f, 180f), life, RotateMode.FastBeyond360).SetEase(Ease.OutCubic));
        }
    }

    // A pill a tag, lowest bit first, in the tag's colour with its name on it, the row centred.
    private void FillTags(ItemTags tags)
    {
        int n = 0;
        float total = 0f;
        for (int bits = (int)tags; bits != 0 && n < _tagPills.Length; bits &= bits - 1)
        {
            var tag = (ItemTags)(bits & -bits);
            string name = tag.ToString();
            var c = _palette.ItemType(tag);
            _tagPills[n].color = c;
            _tagTexts[n].color = MimicPalette.Luminance(c) > MimicPalette.DarkTextAbove ? _tagTextDark : _tagTextLight;
            _tagTexts[n].text = name;
            float w = _tagTexts[n].GetPreferredValues(name).x + 2f * _pillPadX;
            var rt = _tagPills[n].rectTransform;
            rt.sizeDelta = new Vector2(w, rt.sizeDelta.y);
            total += (n > 0 ? _pillGap : 0f) + w;
            n++;
        }
        float x = -total / 2f;
        for (int i = 0; i < _tagPills.Length; i++)
        {
            var pill = _tagPills[i];
            pill.gameObject.SetActive(i < n);
            if (i >= n) continue;
            var rt = pill.rectTransform;
            rt.anchoredPosition = new Vector2(x + rt.sizeDelta.x / 2f, 0f);
            rt.localScale = Vector3.zero;
            x += rt.sizeDelta.x + _pillGap;
        }
    }

    // Played and read (the sequence ends _readHold after its last beat): it closes itself.
    private void Finished()
    {
        _sequence = null;
        Close();
    }

    private void Close()
    {
        if (_shown == null || _closing) return;
        _closing = true;
        // The item flies down from here now, drawn where it lies (ItemFlight); the rest fades out over the run going on.
        _icon.enabled = false;
        _group.blocksRaycasts = false;
        if (_game != null) _game.CloseShowcase();
        _fadeTween = _group.DOFade(0f, _fadeOut).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject).OnComplete(Hide);
    }

    private void Hide()
    {
        KillTweens();
        _shown = null;
        _closing = false;
        _root.SetActive(false);
    }

    private void Breathe()
    {
        _glowTween?.Kill();
        _glowTween = _glow.transform.DOScale(_glowBreatheScale, _glowBreathe).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true).SetLink(gameObject);
    }

    // The spins run outside the sequence: a tween inside it would stop the moment it ends.
    private Tween Spin(Transform t, float degrees, float seconds) =>
        t.DOLocalRotate(new Vector3(0f, 0f, degrees), seconds, RotateMode.FastBeyond360).SetEase(Ease.Linear)
            .SetLoops(-1, LoopType.Restart).SetUpdate(true).SetLink(gameObject);

    private void Sfx(string name)
    {
        if (!string.IsNullOrEmpty(name)) UiSfx.Play(name);
    }

    private static void Prime(CanvasGroup g, float scale)
    {
        g.alpha = 0f;
        g.transform.localRotation = Quaternion.identity;
        g.transform.localScale = Vector3.one * scale;
    }

    private static void Park(RectTransform spark)
    {
        spark.anchoredPosition = Vector2.zero;
        spark.localScale = Vector3.zero;
        spark.localRotation = Quaternion.identity;
    }

    private static RectTransform Rect(Component c) => (RectTransform)c.transform;

    private void OnDisable() => KillTweens();

    private void KillTweens()
    {
        _sequence?.Kill();
        _sequence = null;
        _raysTween?.Kill();
        _raysBackTween?.Kill();
        _glowTween?.Kill();
        _fadeTween?.Kill();
        _raysTween = _raysBackTween = _glowTween = _fadeTween = null;
    }
}
