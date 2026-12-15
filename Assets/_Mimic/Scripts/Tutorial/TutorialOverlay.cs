using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The first-run guide's view (the old ColorTD TutorialOverlayUI, ported): a dim with a hole cut out of it, a hand that
// taps a button or drags an item from one point to another, and one line of words on a plate beside the hole; or, once, a gift box over the whole dim that the hand taps open;
// or a hole and words that a tap anywhere
// moves on from (ShowHole with `tapped`). It knows
// nothing about the game: TutorialManager hands it a rect, points and a string, all in its own space (design px,
// origin at the screen's centre), and it draws them.
//
// Its own canvas (UIRoot/Tutorial, sort order above the popup layer): the hand moves every frame while a lesson is up,
// and a moving RectTransform dirties its canvas; on UIRoot's canvas that would rebuild every menu label with it. And it
// must cover the popups, or a hand pointing at a button inside one would leave the whole popup live.
//
// The dim is four panels laid round the hole in code (uGUI has no cutout). They take raycasts on purpose: the HUD, the
// menu and the belly under the dim are dead while a lesson is up (BellyInput ignores a press over UI). The hole holds
// nothing, so a press there lands where it always did. A soft 9-sliced frame covers the seam; it takes raycasts too
// while a hole is only there to be looked at (ShowHole with `tapped`), so the whole screen takes the tap then.
//
// Hidden through its CanvasGroup, never by switching the object off, so LocalPointOf / LocalRectOf answer before the
// first Show. Every tween runs unscaled (a pause sets timeScale 0) and is linked to this object.
public class TutorialOverlay : MonoBehaviour, IPointerClickHandler
{
    [Header("Parts")]
    [SerializeField] private CanvasGroup _group;
    // Anchored and pivoted at the centre: Lay sizes and places them round the hole.
    [SerializeField] private RectTransform _dimTop;
    [SerializeField] private RectTransform _dimBottom;
    [SerializeField] private RectTransform _dimLeft;
    [SerializeField] private RectTransform _dimRight;
    // A 9-sliced frame, clear in the middle, fading out to the dim colour at its edge, laid over the seam.
    [SerializeField] private RectTransform _feather;
    // Its Image: a raycast target only while a tap anywhere is waited for (it covers the hole).
    [SerializeField] private Image _featherImage;
    // How far the fade reaches outside the hole, design px; the panels start where it ends.
    [SerializeField] private float _featherWidth;
    // The panels' and the soft frame's colour over a run, and over the menu (lighter: the designer's feedback,
    // 2026-11-20, with a Bag Master Isekai reference, "a little dark, not pitch black"; the run's lessons kept theirs).
    // UI blends in linear space: alpha a keeps about (1 - a)^(1/2.2) of what is under it (0.9 ~35%, 0.78 ~50%).
    [SerializeField] private Color _dimColor;
    [SerializeField] private Color _menuDimColor;
    // Its pivot is on the fingertip, so the point handed in is what the finger touches.
    [SerializeField] private RectTransform _hand;
    [SerializeField] private CanvasGroup _handGroup;
    // The plate (sized to the words here) and its text, stretched inside it.
    [SerializeField] private RectTransform _caption;
    [SerializeField] private TMP_Text _captionText;
    [SerializeField] private float _captionPadX;
    [SerializeField] private float _captionPadY;
    [SerializeField] private float _captionMaxWidth;
    // Kept clear between the plate and the screen's top and bottom.
    [SerializeField] private float _captionMargin;
    // A present from the guide (the designer's feedback, 2026-11-14: a bow that just appeared on the shelf read as fallen
    // from the sky): the box over the whole dim, rays turning behind it, a glow that flashes out as it bursts. The group
    // is placed in code; the box's Button opens it.
    [SerializeField] private RectTransform _gift;
    [SerializeField] private RectTransform _giftRays;
    [SerializeField] private RectTransform _giftGlow;
    [SerializeField] private RectTransform _giftBox;
    [SerializeField] private Button _giftButton;

    [Header("Motion")]
    [SerializeField] private float _fadeTime;
    // A tap: the hand presses down to this scale and comes back, looping.
    [SerializeField] private float _tapScale;
    [SerializeField] private float _tapTime;
    [SerializeField] private Ease _tapEase;
    // A drag, looping: the hand fades in on the start, presses, slides to the end, waits, lets go fading out, rests.
    [SerializeField] private float _dragAppear;
    [SerializeField] private float _dragPress;
    [SerializeField] private float _dragMove;
    [SerializeField] private Ease _dragEase;
    [SerializeField] private float _dragHold;
    [SerializeField] private float _dragLift;
    [SerializeField] private float _dragRest;
    // A Show asked to ease, while a hole is up, moves the hole there over this long (smoothstep) instead of jumping:
    // the throw's, from the tray cell its weapon popped into out to the column up to the enemy.
    [SerializeField] private float _holeMoveTime;
    // A hole that opens (not one easing over from another hole) starts this many times its size round its own centre
    // and closes in on what it shows (the user's call, 2026-11-25: the focus more lively); its words wait by where it
    // ends. A scale of 1 or a time of 0 is off.
    [SerializeField] private float _holeFocusScale;
    [SerializeField] private float _holeFocusTime;
    [SerializeField] private Ease _holeFocusEase;
    // Only a small hole focuses in (a button, a weapon's tray cell: the user's call, 2026-11-25): one up to this share
    // of the screen's area. A bigger one (the belly, the loot tray, the draft's cards) opens where it is.
    [SerializeField] private float _holeFocusMaxShare;
    // The gift: it pops up, breathes (up to this scale and back, each way in this time) while its rays turn (degrees a
    // second); tapped, it swells, then bursts: the box shrinks away and the glow grows to _giftBurstScale while the
    // whole overlay fades out.
    [SerializeField] private float _giftPopTime;
    [SerializeField] private float _giftBreathScale;
    [SerializeField] private float _giftBreathTime;
    [SerializeField] private float _giftRaysSpeed;
    [SerializeField] private float _giftSwellScale;
    [SerializeField] private float _giftSwellTime;
    [SerializeField] private float _giftBurstScale;
    [SerializeField] private float _giftBurstTime;

    [Header("Sound")]
    [SerializeField] private string _giftAppearSfx;
    [SerializeField] private string _giftOpenSfx;

    private readonly Vector3[] _corners = new Vector3[4];
    private RectTransform _self;
    private Vector3 _handRest = Vector3.one;
    private Rect _hole;
    private float _gap;
    private bool _drag;
    private float _dragT;
    private Vector2 _from, _to;
    // The hole easing from one rect to the other (_holeMoveTime, or _holeFocusTime while _holeFocus); _holeT below 0:
    // not easing.
    private Rect _holeFrom, _holeTo;
    private float _holeT = -1f;
    private bool _holeFocus;
    // ShowHole's `tapped`: a tap anywhere on the overlay (the dim, the soft frame over the hole) runs it.
    private Action _tapped;
    // SetMenuDim's ask, and which colour the dim's images were last given (-1: none yet, 0: the run's, 1: the menu's).
    private bool _menuDim;
    private int _dimTint = -1;
    private Image[] _dimImages;
    private Action _giftOpened;
    private bool _giftOpening;
    private Sequence _giftBurst;

    public bool IsShowing { get; private set; }

    // From ShowGift until the box has burst and the overlay has faded (or a Hide before the tap).
    public bool GiftShowing { get; private set; }

    // This overlay's rect in its own design px: the screen, as far as callers are concerned.
    public Rect Bounds => Self.rect;

    private RectTransform Self => _self != null ? _self : (_self = (RectTransform)transform);

    private void Awake()
    {
        _handRest = _hand.localScale;
        // Whatever the prefab was saved with, the overlay starts hidden.
        _group.alpha = 0f;
        _group.blocksRaycasts = false;
        _gift.gameObject.SetActive(false);
        _giftButton.onClick.AddListener(OpenGift);
    }

    // A world point in this overlay's space. Through the viewport, not screen pixels: the overlay covers the screen,
    // so a viewport fraction maps straight onto its rect, and the camera's pixel rect (in the editor, whatever view
    // rendered last) never enters into it.
    public Vector2 LocalPointOf(Vector3 world, Camera camera)
    {
        if (camera == null) return Vector2.zero;
        Vector3 v = camera.WorldToViewportPoint(world);
        Rect r = Self.rect;
        return new Vector2(r.xMin + v.x * r.width, r.yMin + v.y * r.height);
    }

    // A UI element's rect in this overlay's space, whatever canvas it is on. Both ends are screen-space overlay
    // canvases under one scaler (UIRoot, HudCanvas), so the round trip through screen pixels is exact.
    public Rect LocalRectOf(RectTransform target)
    {
        target.GetWorldCorners(_corners);
        float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
        for (int i = 0; i < 4; i++)
        {
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, _corners[i]);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Self, screen, null, out Vector2 local);
            xMin = Mathf.Min(xMin, local.x);
            xMax = Mathf.Max(xMax, local.x);
            yMin = Mathf.Min(yMin, local.y);
            yMax = Mathf.Max(yMax, local.y);
        }
        return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
    }

    // Dims everything outside the hole and taps at the point, looping; the caption sits captionGap above the hole
    // (below it when negative). An empty caption hides the plate.
    public void ShowTap(Rect hole, Vector2 point, string caption, float captionGap)
    {
        Open(hole, caption, captionGap);
        TapAt(point);
    }

    // Dims the whole screen and pops a gift box up at `at`, the hand tapping it (fingertip at at + handOffset), the
    // caption captionGap above `at`. Tapped, the box swells and bursts: `opened` runs as it bursts (the present is put
    // where the box was, under the glow), and the overlay fades out with the burst (GiftShowing until it is gone).
    public void ShowGift(Vector2 at, Vector2 handOffset, string caption, float captionGap, Action opened)
    {
        Open(new Rect(at, Vector2.zero), caption, captionGap);
        _giftOpened = opened;
        GiftShowing = true;
        _gift.anchoredPosition = at;
        _gift.gameObject.SetActive(true);
        _giftButton.interactable = true;
        _giftGlow.localScale = Vector3.one;
        _giftRays.localRotation = Quaternion.identity;
        _giftRays.DOLocalRotate(new Vector3(0f, 0f, -360f), 360f / Mathf.Max(1f, _giftRaysSpeed), RotateMode.FastBeyond360)
                 .SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart).SetUpdate(true).SetLink(gameObject);
        _giftBox.localScale = Vector3.zero;
        _giftBox.DOScale(1f, _giftPopTime).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject)
                .OnComplete(() => _giftBox.DOScale(_giftBreathScale, _giftBreathTime).SetEase(Ease.InOutSine)
                                          .SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject));
        UiSfx.Play(_giftAppearSfx);
        TapAt(at + handOffset);
    }

    // The box's Button: once, it swells and bursts.
    private void OpenGift()
    {
        if (!GiftShowing || _giftOpening) return;
        _giftOpening = true;
        _giftButton.interactable = false;
        DOTween.Kill(_hand);
        SetHandVisible(false);
        DOTween.Kill(_giftBox);
        var s = _giftBurst = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        s.Append(_giftBox.DOScale(_giftSwellScale, _giftSwellTime).SetEase(Ease.OutQuad));
        s.AppendCallback(() =>
        {
            UiSfx.Play(_giftOpenSfx);
            var opened = _giftOpened;
            _giftOpened = null;
            opened?.Invoke();
            // The screen comes back to life as it bursts; the dim, the words and the glow fade with it.
            IsShowing = false;
            DOTween.Kill(_group);
            _group.blocksRaycasts = false;
            _group.DOFade(0f, _giftBurstTime).SetEase(Ease.InQuad).SetUpdate(true).SetLink(gameObject);
        });
        s.Append(_giftBox.DOScale(0f, _giftBurstTime).SetEase(Ease.InBack));
        s.Join(_giftGlow.DOScale(_giftBurstScale, _giftBurstTime).SetEase(Ease.OutQuad));
        s.OnComplete(() =>
        {
            _giftBurst = null;
            StopGift(true);
        });
    }

    // The gift's tweens stopped and no tap taken; `clear` also takes it off the screen (else it fades with the dim).
    private void StopGift(bool clear)
    {
        if (!GiftShowing && !_gift.gameObject.activeSelf) return;
        GiftShowing = false;
        _giftOpening = false;
        _giftOpened = null;
        _giftButton.interactable = false;
        // The burst's tweens are in its sequence, which a kill by target does not reach.
        _giftBurst?.Kill();
        _giftBurst = null;
        DOTween.Kill(_giftBox);
        DOTween.Kill(_giftRays);
        if (clear) _gift.gameObject.SetActive(false);
    }

    // The hand at `point`, pressing and letting go, looping.
    private void TapAt(Vector2 point)
    {
        _drag = false;
        SetHandVisible(true);
        _handGroup.alpha = 1f;
        _hand.anchoredPosition = point;
        DOTween.Kill(_hand);
        _hand.localScale = _handRest;
        _hand.DOScale(_handRest * _tapScale, _tapTime).SetEase(_tapEase).SetLoops(-1, LoopType.Yoyo)
             .SetUpdate(true).SetLink(gameObject);
    }


    // Dims everything outside the hole, with the caption and no hand: a choice that is the player's own (the draft's
    // cards; a hand on one card read as "take this one", the user's call, 2026-11-14). With `tapped`, the hole is there
    // to be looked at (the loot tray's words): the whole screen, the hole too, takes the tap, and each tap runs it.
    public void ShowHole(Rect hole, string caption, float captionGap, Action tapped = null)
    {
        Open(hole, caption, captionGap);
        SetTapped(tapped);
        _drag = false;
        DOTween.Kill(_hand);
        _hand.localScale = _handRest;
        SetHandVisible(false);
    }

    // A tap on the dim or the soft frame (the event comes up from them): ShowHole's `tapped`, if it waits for one.
    public void OnPointerClick(PointerEventData eventData)
    {
        if (IsShowing) _tapped?.Invoke();
    }

    private void SetTapped(Action tapped)
    {
        _tapped = tapped;
        _featherImage.raycastTarget = tapped != null;
    }

    // Dims everything outside the hole and drags from one point to the other, looping. ease: a hole already up moves
    // there over _holeMoveTime.
    public void ShowDrag(Rect hole, Vector2 from, Vector2 to, string caption, float captionGap, bool ease = false)
    {
        Open(hole, caption, captionGap, ease);
        DOTween.Kill(_hand);
        _hand.localScale = _handRest;
        _drag = true;
        _dragT = 0f;
        _from = from;
        _to = to;
        SetHandVisible(true);
        TickDrag(0f);
    }

    // The same tap target somewhere else (a button sliding in, a page settling): moves the hole and the hand without
    // restarting the fade or the loop.
    public void Move(Rect hole, Vector2 point)
    {
        MoveHole(hole);
        if (!_drag) _hand.anchoredPosition = point;
    }

    // The same drag with its ends moved (an item turned, the screen re-laid).
    public void MoveDrag(Rect hole, Vector2 from, Vector2 to)
    {
        MoveHole(hole);
        _from = from;
        _to = to;
    }

    // Whether the hand is drawn: off while the player's own finger is doing what it shows. Show puts it back.
    public void SetHandVisible(bool on)
    {
        if (_hand.gameObject.activeSelf != on) _hand.gameObject.SetActive(on);
    }

    public void Hide()
    {
        if (!IsShowing) return;
        IsShowing = false;
        _drag = false;
        _holeT = -1f;
        SetTapped(null);
        StopGift(false);
        DOTween.Kill(_hand);
        _hand.localScale = _handRest;
        DOTween.Kill(_group);
        // The screen comes back to life on the call, not after the fade.
        _group.blocksRaycasts = false;
        _group.DOFade(0f, _fadeTime).SetUpdate(true).SetLink(gameObject);
    }

    private void Update()
    {
        if (_holeT >= 0f && IsShowing) TickHole(Time.unscaledDeltaTime);
        if (_drag && IsShowing) TickDrag(Time.unscaledDeltaTime);
    }

    // ease: a hole already up moves to this one over _holeMoveTime (TickHole); else the hole focuses in on it.
    private void Open(Rect hole, string caption, float captionGap, bool ease = false)
    {
        bool easing = ease && IsShowing && _holeMoveTime > 0f;
        bool focusing = !easing && FocusesIn(hole);
        StopGift(true);
        SetTapped(null);
        IsShowing = true;
        ShowDim();
        _gap = captionGap;
        SetCaption(caption);
        if (easing)
        {
            BeginHoleEase(_hole, hole, false);
            // The new words' plate beside the hole where it is now.
            Lay(_hole);
        }
        else if (focusing)
        {
            BeginHoleEase(Grown(hole, _holeFocusScale), hole, true);
            Lay(_holeFrom, hole);
        }
        else
        {
            _holeT = -1f;
            Lay(hole);
        }
        DOTween.Kill(_group);
        _group.blocksRaycasts = true;
        _group.DOFade(1f, _fadeTime).SetUpdate(true).SetLink(gameObject);
    }

    // The menu's lighter dim (or the run's) from the next Show on; a dim up or fading keeps its colour.
    public void SetMenuDim(bool menu) => _menuDim = menu;

    // The four panels and the soft frame, in SetMenuDim's colour.
    private void ShowDim()
    {
        TintDim();
        SetActive(_dimTop, true);
        SetActive(_dimBottom, true);
        SetActive(_dimLeft, true);
        SetActive(_dimRight, true);
        SetActive(_feather, true);
    }

    private void TintDim()
    {
        int tint = _menuDim ? 1 : 0;
        if (_dimTint == tint) return;
        _dimTint = tint;
        if (_dimImages == null)
            _dimImages = new[]
            {
                _dimTop.GetComponent<Image>(), _dimBottom.GetComponent<Image>(), _dimLeft.GetComponent<Image>(),
                _dimRight.GetComponent<Image>(), _featherImage,
            };
        Color c = _menuDim ? _menuDimColor : _dimColor;
        for (int i = 0; i < _dimImages.Length; i++) _dimImages[i].color = c;
    }

    private static void SetActive(RectTransform rt, bool on)
    {
        if (rt.gameObject.activeSelf != on) rt.gameObject.SetActive(on);
    }

    private void SetCaption(string caption)
    {
        bool has = !string.IsNullOrEmpty(caption);
        if (_caption.gameObject.activeSelf != has) _caption.gameObject.SetActive(has);
        if (!has) return;
        _captionText.text = caption;
        Vector2 size = _captionText.GetPreferredValues(caption, _captionMaxWidth - 2f * _captionPadX, 0f);
        _caption.sizeDelta = new Vector2(Mathf.Min(_captionMaxWidth, size.x + 2f * _captionPadX), size.y + 2f * _captionPadY);
    }

    // A moved hole: while it eases, the ease goes on to the new place; else it is laid there now.
    private void MoveHole(Rect hole)
    {
        if (_holeT >= 0f) _holeTo = hole;
        else Lay(hole);
    }

    // The gift's hole is a point: nothing to close in on.
    private bool FocusesIn(Rect hole)
    {
        if (_holeFocusTime <= 0f || _holeFocusScale <= 1f || hole.width <= 0f || hole.height <= 0f) return false;
        Rect screen = Self.rect;
        return hole.width * hole.height <= _holeFocusMaxShare * screen.width * screen.height;
    }

    private void BeginHoleEase(Rect from, Rect to, bool focus)
    {
        _holeFrom = from;
        _holeTo = to;
        _holeFocus = focus;
        _holeT = 0f;
    }

    private static Rect Grown(Rect r, float scale)
    {
        Vector2 size = r.size * scale;
        return new Rect(r.center - size * 0.5f, size);
    }

    private void TickHole(float dt)
    {
        _holeT += dt;
        float time = _holeFocus ? _holeFocusTime : _holeMoveTime;
        float u = Mathf.Clamp01(_holeT / Mathf.Max(0.001f, time));
        // Unclamped: the focus's ease may overshoot (OutBack closes a little past the target and opens back to it).
        float e = _holeFocus ? DOVirtual.EasedValue(0f, 1f, u, _holeFocusEase) : u * u * (3f - 2f * u);
        Rect at = Rect.MinMaxRect(Mathf.LerpUnclamped(_holeFrom.xMin, _holeTo.xMin, e),
                                  Mathf.LerpUnclamped(_holeFrom.yMin, _holeTo.yMin, e),
                                  Mathf.LerpUnclamped(_holeFrom.xMax, _holeTo.xMax, e),
                                  Mathf.LerpUnclamped(_holeFrom.yMax, _holeTo.yMax, e));
        if (_holeFocus) Lay(at, _holeTo);
        else Lay(at);
        if (u >= 1f) _holeT = -1f;
    }

    private void Lay(Rect hole) => Lay(hole, hole);

    // The panels round the hole, the soft frame over the seam, the caption beside `wordsBy` (the hole itself, but where
    // the hole ends while it focuses in: words chasing a closing hole would jump sides as it got small enough).
    private void Lay(Rect hole, Rect wordsBy)
    {
        _hole = hole;
        Rect screen = Self.rect;
        float f = Mathf.Max(0f, _featherWidth);
        Rect outer = Rect.MinMaxRect(hole.xMin - f, hole.yMin - f, hole.xMax + f, hole.yMax + f);
        _feather.sizeDelta = outer.size;
        _feather.anchoredPosition = outer.center;
        Place(_dimTop, screen.xMin, screen.xMax, outer.yMax, screen.yMax);
        Place(_dimBottom, screen.xMin, screen.xMax, screen.yMin, outer.yMin);
        Place(_dimLeft, screen.xMin, outer.xMin, outer.yMin, outer.yMax);
        Place(_dimRight, outer.xMax, screen.xMax, outer.yMin, outer.yMax);
        PlaceCaption(screen, wordsBy);
    }

    // On the side of the hole the step asked for, or on the other one when the screen has no room there.
    private void PlaceCaption(Rect screen, Rect hole)
    {
        if (!_caption.gameObject.activeSelf) return;
        float h = _caption.sizeDelta.y;
        float top = screen.yMax - _captionMargin - h / 2f;
        float bottom = screen.yMin + _captionMargin + h / 2f;
        float gap = Mathf.Abs(_gap);
        float above = hole.yMax + gap + h / 2f;
        float below = hole.yMin - gap - h / 2f;
        float y = _gap >= 0f ? (above <= top ? above : below) : (below >= bottom ? below : above);
        _caption.anchoredPosition = new Vector2(0f, Mathf.Clamp(y, bottom, top));
    }

    private void TickDrag(float dt)
    {
        float appear = Mathf.Max(0.001f, _dragAppear), press = Mathf.Max(0.001f, _dragPress);
        float move = Mathf.Max(0.001f, _dragMove), hold = Mathf.Max(0f, _dragHold);
        float lift = Mathf.Max(0.001f, _dragLift), rest = Mathf.Max(0f, _dragRest);
        _dragT = (_dragT + dt) % (appear + press + move + hold + lift + rest);
        float t = _dragT, scale = 1f, alpha = 1f;
        Vector2 at = _to;
        if (t < appear) { at = _from; alpha = t / appear; }
        else if ((t -= appear) < press) { at = _from; scale = Mathf.Lerp(1f, _tapScale, t / press); }
        else if ((t -= press) < move)
        {
            scale = _tapScale;
            at = Vector2.LerpUnclamped(_from, _to, DOVirtual.EasedValue(0f, 1f, t / move, _dragEase));
        }
        else if ((t -= move) < hold) scale = _tapScale;
        else if ((t -= hold) < lift)
        {
            float k = t / lift;
            scale = Mathf.Lerp(_tapScale, 1f, k);
            alpha = 1f - k;
        }
        else alpha = 0f;
        _hand.anchoredPosition = at;
        _hand.localScale = _handRest * scale;
        _handGroup.alpha = alpha;
    }

    // A panel between two x edges and two y edges; a span that closes up (a hole touching the screen's edge) collapses
    // the panel rather than flipping it.
    private static void Place(RectTransform panel, float xMin, float xMax, float yMin, float yMax)
    {
        float w = Mathf.Max(0f, xMax - xMin);
        float h = Mathf.Max(0f, yMax - yMin);
        panel.sizeDelta = new Vector2(w, h);
        panel.anchoredPosition = new Vector2(xMin + w * 0.5f, yMin + h * 0.5f);
    }
}
