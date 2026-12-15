using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The Rapid Fire booster on the HUD (the user's call, 2026-11-26; RunManager.HasteOffered / StartHaste). In a fight of a
// run of chapter 2 or later, a small skill button sits on the field's right edge (Slot): the bolt on the pack's skill
// frame, a video badge, "RAPID FIRE" under it; it pops in and breathes softly, nothing more (the user's call). A tap shows a
// rewarded ad (AdsManager, placement RV_RapidFire) while the run is held (MimicGameManager.Hold: the ad sends the app to
// the background, and the pause stays shut). An ad that did not show or was skipped lets the run go, with the toast, and
// the button stays. Watched to its reward, the booster starts and its burst plays over the held run, on screen time: a dim
// and one soft flash, the big bolt bursting in on turning rays with a shock ring and sparks, "RAPID FIRE!" coming down, the
// line under it rising; then everything fades but the bolt, which flies into the button. It lands with a pop, the
// button's energy (Fill, a radial wedge inside the frame) sweeps full, and the run goes on: the belly's items light up
// (BellyView). The wedge drains with the booster's time and the tag counts its seconds, the button still; the last ones
// tick in warm, each popping. When it runs out the bolt flares and the button fades away for good (once a run). Out of a
// fight the button goes (the booster's clock waits) and comes back with the next fight.
public class HudHaste : MonoBehaviour
{
    private const string Placement = "RV_RapidFire";

    private enum State { Hidden, Offer, Asking, Burst, Active, Ending }

    [Header("Rig: the button, then the timer (Slot)")]
    [SerializeField] private RectTransform _slot;
    // Fades the whole slot away while a finger holds an item (its info card and ghost are world sprites under the HUD).
    [SerializeField] private CanvasGroup _slotGroup;
    // Shows and hides the slot's content: the pop in, the fade out.
    [SerializeField] private CanvasGroup _content;
    // What breathes and pops: the frame, the bolt and the badge.
    [SerializeField] private RectTransform _body;
    [SerializeField] private Button _button;
    // The booster's time left, a radial wedge clipped to the frame.
    [SerializeField] private Image _fill;
    [SerializeField] private RectTransform _bolt;
    [SerializeField] private CanvasGroup _ad;
    // Out at rest; it flares as the bolt lands and as the booster ends.
    [SerializeField] private CanvasGroup _slotGlow;
    // The frame's outline swelling out and fading, once, as the bolt lands.
    [SerializeField] private CanvasGroup _ping;
    [SerializeField] private RectTransform _tag;
    [SerializeField] private Image _tagBg;
    [SerializeField] private TMP_Text _tagText;

    [Header("Rig: the burst (over the held run)")]
    [SerializeField] private GameObject _burst;
    [SerializeField] private CanvasGroup _dim;
    [SerializeField] private CanvasGroup _flash;
    [SerializeField] private CanvasGroup _raysBack;
    [SerializeField] private CanvasGroup _rays;
    [SerializeField] private CanvasGroup _glow;
    [SerializeField] private CanvasGroup _shock;
    [SerializeField] private RectTransform[] _sparks;
    // The big bolt: it bursts in, then flies into the button.
    [SerializeField] private RectTransform _icon;
    [SerializeField] private CanvasGroup _title;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private CanvasGroup _line;
    [SerializeField] private TMP_Text _lineText;

    [Header("Look")]
    [SerializeField] private Color _tagOffer;
    [SerializeField] private Color _tagActive;
    [SerializeField] private Color _tagWarn;
    [SerializeField] private Color _fillActive;
    [SerializeField] private Color _fillWarn;
    // The last seconds count in warm, each popping from this scale.
    [SerializeField] private int _warnSeconds = 5;
    [SerializeField] private float _warnPop = 1.35f;
    [SerializeField] private float _warnPopTime = 0.3f;

    [Header("Sound (sfx_<name>)")]
    [SerializeField] private string _openSfx = "reward_appear";
    [SerializeField] private string _slamSfx = "ui_upgrade";
    [SerializeField] private string _landSfx = "merge";
    [SerializeField] private string _endSfx = "ui_skill_rotate_done";

    [Header("Offer: it pops in and breathes softly")]
    [SerializeField] private float _popIn = 0.45f;
    [SerializeField] private float _breathe = 0.8f;
    [SerializeField] private float _breatheScale = 1.04f;
    [SerializeField] private float _pingTime = 0.8f;
    [SerializeField] private float _pingScale = 1.7f;
    [SerializeField] private float _pingAlpha = 0.9f;
    // Alpha a second the slot fades by while an item is held, and back.
    [SerializeField] private float _heldFade = 8f;

    [Header("Burst 1: the dim, the flash, the bolt bursts in")]
    [SerializeField] private float _dimAlpha = 0.8f;
    [SerializeField] private float _dimIn = 0.15f;
    [SerializeField] private float _flashPeak = 0.5f;
    [SerializeField] private float _flashOut = 0.35f;
    [SerializeField] private float _iconPop = 0.45f;
    [SerializeField] private float _iconOvershoot = 2.2f;
    [SerializeField] private float _iconTurn = -25f;
    [SerializeField] private float _raysIn = 0.45f;
    [SerializeField] private float _raysFromScale = 0.3f;
    [SerializeField] private float _raysBackAlpha = 0.5f;
    [SerializeField] private float _burstSpin = 7f;
    [SerializeField] private float _burstSpinBack = 11f;
    [SerializeField] private float _glowBreathe = 0.5f;
    [SerializeField] private float _glowBreatheScale = 1.1f;
    [SerializeField] private float _shockTime = 0.6f;
    [SerializeField] private float _shockScale = 3.2f;
    [SerializeField] private float _shockAlpha = 0.8f;
    [SerializeField] private float _sparkLife = 0.7f;
    [SerializeField] private float _sparkNear = 150f;
    [SerializeField] private float _sparkFar = 250f;

    [Header("Burst 2: the title comes down, the line rises")]
    [SerializeField] private float _titleAt = 0.2f;
    [SerializeField] private float _titleFromScale = 2.4f;
    [SerializeField] private float _titleTime = 0.2f;
    [SerializeField] private float _lineAt = 0.42f;
    [SerializeField] private float _lineTime = 0.3f;
    [SerializeField] private float _lineRise = 30f;
    // Once the line is in, read this long before the bolt flies.
    [SerializeField] private float _read = 0.7f;

    [Header("Burst 3: the bolt flies into the button")]
    [SerializeField] private float _flyTime = 0.42f;
    // The flight bows this far up off the straight line.
    [SerializeField] private float _flyBow = 140f;
    [SerializeField] private float _fadeOut = 0.25f;
    [SerializeField] private float _landPop = 1.35f;
    [SerializeField] private float _landTime = 0.4f;
    [SerializeField] private float _landGlowScale = 1.8f;
    [SerializeField] private float _fillSweep = 0.35f;

    [Header("End: the bolt flares, the button fades")]
    [SerializeField] private float _endTime = 0.45f;
    [SerializeField] private float _endScale = 1.7f;

    private MimicGameManager _game;
    private HudMessages _messages;
    private State _state;
    // This view holds the run (MimicGameManager.Hold): from the tap until the bolt has landed.
    private bool _holding;
    private int _shownSeconds = -1;
    // The wedge sweeps full as the bolt lands, then follows the time left.
    private bool _sweeping;
    private Vector2 _iconRest, _lineRest;
    private Vector2 _flyFrom, _flyTo;
    private float _flyScale;
    private Sequence _burstSeq, _endSeq;
    private Tween _breatheTween, _raysTween, _raysBackTween, _glowTween, _popTween, _fillTween;

    // The bolt's burst is up: the run is held under it.
    public bool Bursting => _state == State.Burst;

    private void Awake()
    {
        _iconRest = _icon.anchoredPosition;
        _lineRest = Rect(_line).anchoredPosition;
        _slot.gameObject.SetActive(false);
        _burst.SetActive(false);
        _state = State.Hidden;
    }

    public void Bind(MimicGameManager game, HudMessages messages)
    {
        _game = game;
        _messages = messages;
        _button.onClick.AddListener(OnTap);
    }

    // Each frame of a run (HudView), after the router.
    public void Tick(RunManager run, bool itemHeld)
    {
        bool fight = run.Phase == RunPhase.Fight && !TutorialRuntime.LocksRunButtons;
        switch (_state)
        {
            case State.Hidden:
                if (fight && run.HasteOffered) ShowOffer();
                else if (fight && run.HasteActive) ShowActive(run);
                break;
            case State.Offer:
                if (!fight || !run.HasteOffered) HideSlot();
                break;
            case State.Active:
                if (!run.HasteActive)
                {
                    if (fight) PlayEnd();
                    else HideSlot();
                }
                else if (!fight) HideSlot();
                else ShowTime(run);
                break;
        }
        if (!_slot.gameObject.activeSelf) return;
        float a = Mathf.MoveTowards(_slotGroup.alpha, itemHeld ? 0f : 1f, Time.unscaledDeltaTime * _heldFade);
        _slotGroup.alpha = a;
        _slotGroup.blocksRaycasts = _state == State.Offer && a > 0.5f;
    }

    // Back to the menu (HudView): everything goes at once, and a hold this view keeps is let go.
    public void Stop()
    {
        if (_state == State.Hidden && !_holding && !_burst.activeSelf && !_slot.gameObject.activeSelf) return;
        KillAll();
        Release();
        _burst.SetActive(false);
        _slot.gameObject.SetActive(false);
        _state = State.Hidden;
    }

    // ---- the offer
    private void ShowOffer()
    {
        _state = State.Offer;
        KillAll();
        OpenSlot();
        _ad.alpha = 1f;
        _fill.enabled = false;
        SetTag(_messages.HasteTag, _tagOffer);
        PopIn(() => _breatheTween = _body.DOScale(_breatheScale, _breathe).SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo).SetLink(gameObject));
    }

    private void OnTap()
    {
        if (_state != State.Offer || _game == null || !_game.Run.HasteOffered) return;
        UiSfx.Play(UiSfx.Tap);
        var ads = AdsManager.Instance;
        if (ads == null)
        {
            NoAd();
            return;
        }
        _state = State.Asking;
        Hold();
        _slotGroup.blocksRaycasts = false;
        ads.ShowRewardedAd(OnEarned, OnRefused, Placement);
    }

    // Exactly one of the two comes back, maybe inside the call (AdsManager).
    private void OnEarned()
    {
        if (_state != State.Asking) return;
        var run = _game.Run;
        if (!_game.StartHaste())
        {
            Release();
            HideSlot();
            return;
        }
        PlayBurst(run);
    }

    private void OnRefused()
    {
        if (_state != State.Asking) return;
        Release();
        _state = State.Offer;
        NoAd();
    }

    private void NoAd() => _game.UI.Toast.Show(_messages.HasteNoAd, true);

    // ---- the burst
    private void PlayBurst(RunManager run)
    {
        _state = State.Burst;
        KillAll();
        // The button waits for its bolt: no badge, no breath, the tag already counting (and whole, if it was tapped
        // while still popping in).
        _content.transform.localScale = Vector3.one;
        _content.alpha = 1f;
        _body.localScale = Vector3.one;
        _ping.alpha = 0f;
        _ad.alpha = 0f;
        _bolt.localScale = Vector3.zero;
        _fill.enabled = false;
        _shownSeconds = -1;
        ShowTime(run);

        _burst.SetActive(true);
        _dim.alpha = 0f;
        _flash.alpha = _flashPeak;
        Prime(_rays, _raysFromScale);
        Prime(_raysBack, _raysFromScale);
        Prime(_glow, 0.4f);
        Prime(_shock, 0.3f);
        for (int i = 0; i < _sparks.Length; i++) Park(_sparks[i]);
        _icon.gameObject.SetActive(true);
        _icon.anchoredPosition = _iconRest;
        _icon.localScale = Vector3.zero;
        _icon.localRotation = Quaternion.Euler(0f, 0f, _iconTurn);
        _titleText.text = _messages.HasteTitle;
        Prime(_title, _titleFromScale);
        _lineText.text = _messages.HasteLine(run.Data.Rules.Haste.CdMul);
        _line.alpha = 0f;
        Rect(_line).anchoredPosition = _lineRest - new Vector2(0f, _lineRise);

        _raysTween = Spin(_rays.transform, -360f, _burstSpin, true);
        _raysBackTween = Spin(_raysBack.transform, 360f, _burstSpinBack, true);
        var s = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        // 1: the dim, the one flash, the bolt bursts in on its rays, a shock ring and sparks
        s.InsertCallback(0f, () => Sfx(_openSfx));
        s.Insert(0f, _dim.DOFade(_dimAlpha, _dimIn));
        s.Insert(0f, _flash.DOFade(0f, _flashOut).SetEase(Ease.OutQuad));
        s.Insert(0f, _icon.DOScale(1f, _iconPop).SetEase(Ease.OutBack, _iconOvershoot));
        s.Insert(0f, _icon.DOLocalRotate(Vector3.zero, _iconPop).SetEase(Ease.OutBack));
        s.Insert(0f, _rays.DOFade(1f, _raysIn * 0.6f));
        s.Insert(0f, _rays.transform.DOScale(1f, _raysIn).SetEase(Ease.OutBack));
        s.Insert(0f, _raysBack.DOFade(_raysBackAlpha, _raysIn * 0.6f));
        s.Insert(0f, _raysBack.transform.DOScale(1f, _raysIn * 1.3f).SetEase(Ease.OutBack));
        s.Insert(0f, _glow.DOFade(1f, _raysIn * 0.6f));
        s.Insert(0f, _glow.transform.DOScale(1f, _raysIn).SetEase(Ease.OutCubic));
        s.InsertCallback(_raysIn, BreatheGlow);
        _shock.alpha = _shockAlpha;
        s.Insert(0f, _shock.transform.DOScale(_shockScale, _shockTime).SetEase(Ease.OutCubic));
        s.Insert(0f, _shock.DOFade(0f, _shockTime).SetEase(Ease.InQuad));
        Burst(s, 0.05f);
        // 2: the title comes down from big and lands with a sound; the line rises under it
        s.Insert(_titleAt, _title.DOFade(1f, _titleTime * 0.5f));
        s.Insert(_titleAt, _title.transform.DOScale(1f, _titleTime).SetEase(Ease.InQuad));
        s.InsertCallback(_titleAt + _titleTime, () => Sfx(_slamSfx));
        s.Insert(_lineAt, _line.DOFade(1f, _lineTime));
        s.Insert(_lineAt, Rect(_line).DOAnchorPos(_lineRest, _lineTime).SetEase(Ease.OutCubic));
        // 3: all but the bolt fades, and the bolt flies into the button
        float fly = _lineAt + _lineTime + _read;
        s.InsertCallback(fly, AimFlight);
        s.Insert(fly, _dim.DOFade(0f, _fadeOut));
        s.Insert(fly, _rays.DOFade(0f, _fadeOut));
        s.Insert(fly, _raysBack.DOFade(0f, _fadeOut));
        s.Insert(fly, _glow.DOFade(0f, _fadeOut));
        s.Insert(fly, _title.DOFade(0f, _fadeOut));
        s.Insert(fly, _line.DOFade(0f, _fadeOut));
        s.Insert(fly, DOVirtual.Float(0f, 1f, _flyTime, Fly).SetEase(Ease.InCubic));
        s.InsertCallback(fly + _flyTime, Land);
        _burstSeq = s;
    }

    // The flight starts where the bolt is and ends on the button's bolt, as big as it.
    private void AimFlight()
    {
        _flyFrom = _icon.anchoredPosition;
        var parent = (RectTransform)_icon.parent;
        Vector2 to = parent.InverseTransformPoint(_bolt.position);
        // The burst's anchors are its parent's top-left, the icon's anchor at that corner too: local = anchored + offset.
        _flyTo = _flyFrom + (to - (Vector2)_icon.localPosition);
        float big = Mathf.Max(1f, _icon.rect.width);
        _flyScale = _bolt.rect.width / big;
    }

    private void Fly(float u)
    {
        var mid = (_flyFrom + _flyTo) * 0.5f + new Vector2(0f, _flyBow);
        float v = 1f - u;
        _icon.anchoredPosition = v * v * _flyFrom + 2f * v * u * mid + u * u * _flyTo;
        _icon.localScale = Vector3.one * Mathf.Lerp(1f, _flyScale, u);
    }

    // The bolt is in the button: it pops, its energy sweeps full, and the run goes on.
    private void Land()
    {
        StopBurstLoops();
        _burst.SetActive(false);
        _icon.gameObject.SetActive(false);
        _state = State.Active;
        Sfx(_landSfx);
        _bolt.localScale = Vector3.one;
        _body.localScale = Vector3.one * _landPop;
        _popTween = _body.DOScale(1f, _landTime).SetEase(Ease.OutBack, 2f).SetLink(gameObject);
        var glow = _slotGlow.transform;
        glow.localScale = Vector3.one * _landGlowScale;
        _slotGlow.alpha = 1f;
        glow.DOScale(1f, _landTime).SetEase(Ease.OutCubic).SetLink(gameObject);
        _slotGlow.DOFade(0f, _landTime * 1.5f).SetEase(Ease.InQuad).SetLink(gameObject);
        _ping.alpha = _pingAlpha;
        _ping.transform.localScale = Vector3.one;
        _ping.transform.DOScale(_pingScale, _pingTime).SetEase(Ease.OutCubic).SetLink(gameObject);
        _ping.DOFade(0f, _pingTime).SetEase(Ease.InQuad).SetLink(gameObject);
        _fill.enabled = true;
        _fill.fillAmount = 0f;
        _sweeping = true;
        _fillTween = _fill.DOFillAmount(1f, _fillSweep).SetEase(Ease.OutCubic).SetLink(gameObject)
            .OnComplete(() => _sweeping = false);
        Release();
    }

    // ---- the booster running
    // A run continued with the booster on, or the next fight after one: the button comes back as the timer.
    private void ShowActive(RunManager run)
    {
        _state = State.Active;
        KillAll();
        OpenSlot();
        _ad.alpha = 0f;
        _fill.enabled = true;
        _sweeping = false;
        _shownSeconds = -1;
        ShowTime(run);
        PopIn(null);
    }

    private void ShowTime(RunManager run)
    {
        float total = run.Data.Rules.Haste.Time;
        int secs = Mathf.CeilToInt(run.HasteLeft);
        bool warn = secs <= _warnSeconds;
        if (!_sweeping) _fill.fillAmount = total > 0f ? Mathf.Clamp01(run.HasteLeft / total) : 0f;
        if (secs == _shownSeconds) return;
        bool tick = _shownSeconds >= 0;
        _shownSeconds = secs;
        _tagText.SetText(_messages.HasteSeconds, secs);
        _tagBg.color = warn ? _tagWarn : _tagActive;
        _fill.color = warn ? _fillWarn : _fillActive;
        if (!warn || !tick) return;
        _tag.DOKill();
        _tag.localScale = Vector3.one * _warnPop;
        _tag.DOScale(1f, _warnPopTime).SetEase(Ease.OutCubic).SetLink(gameObject);
    }

    // ---- the end: the bolt flares and the button fades away
    private void PlayEnd()
    {
        _state = State.Ending;
        KillAll();
        _slotGroup.blocksRaycasts = false;
        Sfx(_endSfx);
        _fill.fillAmount = 0f;
        var s = DOTween.Sequence().SetLink(gameObject);
        s.Insert(0f, _bolt.DOScale(_endScale, _endTime).SetEase(Ease.OutCubic));
        s.Insert(0f, _slotGlow.transform.DOScale(_landGlowScale, _endTime).SetEase(Ease.OutCubic));
        s.Insert(0f, _slotGlow.DOFade(1f, _endTime * 0.3f));
        s.Insert(_endTime * 0.3f, _content.DOFade(0f, _endTime * 0.7f).SetEase(Ease.InQuad));
        s.OnComplete(() =>
        {
            _slot.gameObject.SetActive(false);
            _state = State.Hidden;
        });
        _endSeq = s;
    }

    // ---- the slot
    private void OpenSlot()
    {
        _slot.gameObject.SetActive(true);
        _slotGroup.alpha = 1f;
        _content.alpha = 1f;
        _body.localScale = Vector3.one;
        _bolt.localScale = Vector3.one;
        _tag.localScale = Vector3.one;
        _ping.alpha = 0f;
        _slotGlow.alpha = 0f;
        _slotGlow.transform.localScale = Vector3.one;
    }

    private void PopIn(TweenCallback then)
    {
        _content.transform.localScale = Vector3.zero;
        _popTween = _content.transform.DOScale(1f, _popIn).SetEase(Ease.OutBack, 2f).SetLink(gameObject).OnComplete(then);
    }

    private void HideSlot()
    {
        KillAll();
        _slot.gameObject.SetActive(false);
        _state = State.Hidden;
    }

    private void SetTag(string text, Color bg)
    {
        _tagText.text = text;
        _tagBg.color = bg;
    }

    // ---- the hold on the run
    private void Hold()
    {
        _holding = true;
        _game.Hold(true);
    }

    private void Release()
    {
        if (!_holding) return;
        _holding = false;
        _game.Hold(false);
    }

    // ---- tween helpers
    private void BreatheGlow()
    {
        _glowTween = _glow.transform.DOScale(_glowBreatheScale, _glowBreathe).SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);
    }

    // The sparks fly out all round from the bolt, each turned along its way.
    private void Burst(Sequence s, float at)
    {
        int n = _sparks.Length;
        for (int i = 0; i < n; i++)
        {
            var spark = _sparks[i];
            float ang = (i + 0.5f) / n * Mathf.PI * 2f;
            float far = (i & 1) == 0 ? _sparkFar : _sparkNear;
            var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            s.InsertCallback(at, () =>
            {
                spark.gameObject.SetActive(true);
                spark.anchoredPosition = Vector2.zero;
                spark.localScale = Vector3.one;
                spark.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg - 90f);
            });
            s.Insert(at, spark.DOAnchorPos(dir * far, _sparkLife).SetEase(Ease.OutCubic));
            s.Insert(at + _sparkLife * 0.4f, spark.DOScale(0f, _sparkLife * 0.6f).SetEase(Ease.InQuad));
            s.InsertCallback(at + _sparkLife, () => spark.gameObject.SetActive(false));
        }
    }

    private Tween Spin(Transform t, float turn, float seconds, bool unscaled)
    {
        t.localRotation = Quaternion.identity;
        return t.DOLocalRotate(new Vector3(0f, 0f, turn), Mathf.Max(0.1f, seconds), RotateMode.FastBeyond360)
            .SetEase(Ease.Linear).SetLoops(-1).SetUpdate(unscaled).SetLink(gameObject);
    }

    private static void Prime(CanvasGroup g, float scale)
    {
        g.alpha = 0f;
        g.transform.localScale = Vector3.one * scale;
    }

    private static void Park(RectTransform t)
    {
        t.gameObject.SetActive(false);
        t.anchoredPosition = Vector2.zero;
    }

    private static RectTransform Rect(Component c) => (RectTransform)c.transform;

    private static void Sfx(string name) => UiSfx.Play(name);

    private void StopBurstLoops()
    {
        _raysTween?.Kill();
        _raysBackTween?.Kill();
        _glowTween?.Kill();
        _raysTween = _raysBackTween = _glowTween = null;
    }

    private void KillAll()
    {
        _burstSeq?.Kill();
        _endSeq?.Kill();
        _breatheTween?.Kill();
        _popTween?.Kill();
        _fillTween?.Kill();
        _burstSeq = _endSeq = null;
        _breatheTween = _popTween = _fillTween = null;
        StopBurstLoops();
        _tag.DOKill();
        _ping.DOKill();
        _ping.transform.DOKill();
        _slotGlow.DOKill();
        _slotGlow.transform.DOKill();
        _content.DOKill();
        _sweeping = false;
    }
}
