using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The first-run guide's view (the old ColorTD TutorialOverlayUI, ported): a dim with a hole cut out of it, a hand that
// taps a button or drags an item from one point to another, and the guide's speaker in a dialog box (2026-12-16, the
// user's call: a portrait, a name plate and a box of words, in place of the one-line caption of before). A lesson that
// asks for a move shows its words with the hand; a talk (ShowTalk) shows its lines one after another, each typed out,
// and a tap anywhere moves it on. It knows nothing about the game: TutorialManager hands it a rect, points and words,
// all in its own space (design px, origin at the screen's centre), and it draws them.
//
// Its own canvas (UIRoot/Tutorial, sort order above the popup layer): the hand moves every frame while a lesson is up,
// and a moving RectTransform dirties its canvas; on UIRoot's canvas that would rebuild every menu label with it. And it
// must cover the popups, or a hand pointing at a button inside one would leave the whole popup live.
//
// The dim is four panels laid round the hole in code (uGUI has no cutout). They take raycasts on purpose: the HUD, the
// menu and the belly under the dim are dead while a lesson is up (BellyInput ignores a press over UI). The hole holds
// nothing, so a press there lands where it always did. A soft 9-sliced frame covers the seam; it takes raycasts too
// while a talk is up, so the whole screen takes the tap then. A talk with no hole dims the whole screen.
//
// The dialog sits at the screen's top or bottom, on the side of the hole with more room (the top with no hole). Its
// pivot is its top edge's middle; the box under the portrait grows with the words.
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
    // Its Image: a raycast target only while a talk waits for a tap (it covers the hole).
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

    [Header("Dialog")]
    // The speaker's box: the portrait standing on the box, the name plate on its top edge, the words in it. Pivot on its
    // top edge's middle, placed in code.
    [SerializeField] private RectTransform _dialog;
    [SerializeField] private CanvasGroup _dialogGroup;
    // Stretched along the dialog's bottom; its height follows the words (Size).
    [SerializeField] private RectTransform _box;
    // Stretched inside the box, top-left aligned, _textPadX from its sides, _textPadTop under its top edge (the name
    // plate sits there) and _textPadBottom over its bottom.
    [SerializeField] private TMP_Text _text;
    [SerializeField] private float _textPadX;
    [SerializeField] private float _textPadTop;
    [SerializeField] private float _textPadBottom;
    [SerializeField] private float _boxMinHeight;
    // How far the portrait stands out over the box: the dialog's height is the box's plus this.
    [SerializeField] private float _portraitRise;
    // A talk's "tap on" mark in the box's corner, shown once the line is typed out.
    [SerializeField] private RectTransform _next;
    // Kept clear between the dialog and the screen's top or bottom.
    [SerializeField] private float _dialogMargin;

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
    // A Show asked to ease, while a hole is up, moves the hole there over this long (smoothstep) instead of jumping.
    [SerializeField] private float _holeMoveTime;
    // A hole that opens (not one easing over from another hole) starts this many times its size round its own centre
    // and closes in on what it shows (the user's call, 2026-11-25: the focus more lively). A scale of 1 or a time of 0
    // is off.
    [SerializeField] private float _holeFocusScale;
    [SerializeField] private float _holeFocusTime;
    [SerializeField] private Ease _holeFocusEase;
    // Only a small hole focuses in (a button: the user's call, 2026-11-25): one up to this share of the screen's area.
    // A bigger one (the belly, the shelf, the draft's cards) opens where it is.
    [SerializeField] private float _holeFocusMaxShare;
    // The dialog pops in from this scale over this time; it moves to the other side of the screen over _dialogMoveTime.
    [SerializeField] private float _dialogPopScale;
    [SerializeField] private float _dialogPopTime;
    [SerializeField] private float _dialogMoveTime;
    // Characters a second a line types out at (a tap shows it whole at once).
    [SerializeField] private float _typeSpeed;
    // The next mark bobs down this far and back, each way in this time.
    [SerializeField] private float _nextBob;
    [SerializeField] private float _nextBobTime;

    [Header("Sound")]
    // A talk moving on to its next line, or ending.
    [SerializeField] private string _talkSfx;

    private readonly Vector3[] _corners = new Vector3[4];
    private RectTransform _self;
    private Vector3 _handRest = Vector3.one;
    private Rect _hole;
    private bool _noHole;
    private bool _drag;
    private float _dragT;
    private Vector2 _from, _to;
    // The hole easing from one rect to the other (_holeMoveTime, or _holeFocusTime while _holeFocus); _holeT below 0:
    // not easing.
    private Rect _holeFrom, _holeTo;
    private float _holeT = -1f;
    private bool _holeFocus;
    // SetMenuDim's ask, and which colour the dim's images were last given (-1: none yet, 0: the run's, 1: the menu's).
    private bool _menuDim;
    private int _dimTint = -1;
    private Image[] _dimImages;
    // The dialog: up (since the last Hide), on the top side and where its top edge goes, the words in it, how far they
    // are typed.
    private bool _dialogUp;
    private bool _dialogTop;
    private float _dialogY;
    private string _words;
    private float _typed;
    private int _wordsLength;
    private float _nextRest;
    // A talk: its lines, the one shown, and who hears it end (null: not a talk).
    private string[] _talk;
    private int _talkLine;
    private Action _talkDone;

    public bool IsShowing { get; private set; }

    // A talk is up and waits for taps.
    public bool Talking => IsShowing && _talk != null;

    // This overlay's rect in its own design px: the screen, as far as callers are concerned.
    public Rect Bounds => Self.rect;

    private RectTransform Self => _self != null ? _self : (_self = (RectTransform)transform);

    private void Awake()
    {
        _handRest = _hand.localScale;
        _nextRest = _next.anchoredPosition.y;
        // Whatever the prefab was saved with, the overlay starts hidden.
        _group.alpha = 0f;
        _group.blocksRaycasts = false;
        _next.gameObject.SetActive(false);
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

    // Dims everything outside the hole and taps at the point, looping, with the speaker's words.
    public void ShowTap(Rect hole, Vector2 point, string words)
    {
        Open(hole, false);
        SetWords(words, false);
        TapAt(point);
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

    // Dims everything outside the hole, with the words and no hand: a choice that is the player's own (the draft's
    // cards; a hand on one card read as "take this one", the user's call, 2026-11-14).
    public void ShowHole(Rect hole, string words)
    {
        Open(hole, false);
        SetWords(words, false);
        NoHand();
    }

    // A talk: the lines one after another, each typed out; a tap anywhere shows a line whole, then the next one; `done`
    // runs once as the last one is tapped away (the overlay stays up until the next Show or Hide). The hole is there to
    // be looked at (it takes the tap too); `hole` null dims the whole screen.
    public void ShowTalk(Rect? hole, string[] lines, Action done)
    {
        Open(hole ?? default, hole == null);
        NoHand();
        _talk = lines != null && lines.Length > 0 ? lines : new[] { "" };
        _talkLine = 0;
        _talkDone = done;
        _featherImage.raycastTarget = true;
        SetWords(_talk[0], true);
    }

    private void NoHand()
    {
        _drag = false;
        DOTween.Kill(_hand);
        _hand.localScale = _handRest;
        SetHandVisible(false);
    }

    // A tap on the dim, the soft frame or the dialog (the event comes up from them): the line shows whole, then a talk
    // moves on.
    public void OnPointerClick(PointerEventData eventData)
    {
        if (!IsShowing) return;
        if (_typed < _wordsLength)
        {
            _typed = _wordsLength;
            ShowTyped();
            return;
        }
        if (_talk == null) return;
        UiSfx.Play(_talkSfx);
        if (_talkLine + 1 < _talk.Length)
        {
            _talkLine++;
            SetWords(_talk[_talkLine], true);
            return;
        }
        var done = _talkDone;
        EndTalk();
        done?.Invoke();
    }

    private void EndTalk()
    {
        _talk = null;
        _talkDone = null;
        _featherImage.raycastTarget = false;
        _next.gameObject.SetActive(false);
        DOTween.Kill(_next);
    }

    // Dims everything outside the hole and drags from one point to the other, looping. ease: a hole already up moves
    // there over _holeMoveTime.
    public void ShowDrag(Rect hole, Vector2 from, Vector2 to, string words, bool ease = false)
    {
        Open(hole, false, ease);
        SetWords(words, false);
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
        _dialogUp = false;
        _words = null;
        EndTalk();
        DOTween.Kill(_hand);
        _hand.localScale = _handRest;
        DOTween.Kill(_group);
        // The screen comes back to life on the call, not after the fade.
        _group.blocksRaycasts = false;
        _group.DOFade(0f, _fadeTime).SetUpdate(true).SetLink(gameObject);
    }

    private void Update()
    {
        if (!IsShowing) return;
        float dt = Time.unscaledDeltaTime;
        if (_holeT >= 0f) TickHole(dt);
        if (_drag) TickDrag(dt);
        if (_typed < _wordsLength)
        {
            _typed = Mathf.Min(_wordsLength, _typed + dt * Mathf.Max(1f, _typeSpeed));
            ShowTyped();
        }
    }

    // ease: a hole already up moves to this one over _holeMoveTime (TickHole); else the hole focuses in on it. noHole:
    // the whole screen dimmed (a talk about nothing in particular).
    private void Open(Rect hole, bool noHole, bool ease = false)
    {
        bool easing = !noHole && ease && IsShowing && !_noHole && _holeMoveTime > 0f;
        bool focusing = !noHole && !easing && FocusesIn(hole);
        EndTalk();
        IsShowing = true;
        _noHole = noHole;
        ShowDim();
        if (easing)
        {
            BeginHoleEase(_hole, hole, false);
            Lay(_hole, hole);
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
        SetActive(_feather, !_noHole);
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

    // ---- the dialog ----

    // New words type out from the start (the same words again, for a new target, stay as they are); the box takes
    // their height. talk: the next mark shows once they are out.
    private void SetWords(string words, bool talk)
    {
        words = words ?? "";
        if (words != _words)
        {
            _words = words;
            _text.text = words;
            _text.maxVisibleCharacters = 0;
            _text.ForceMeshUpdate();
            _wordsLength = _text.textInfo.characterCount;
            _typed = 0f;
            Size();
            PlaceDialog(_hole);
        }
        _next.gameObject.SetActive(false);
        DOTween.Kill(_next);
        ShowTyped();
        if (!_dialogUp) PopDialog();
    }

    // The words typed so far; a talk's next mark once they are all out.
    private void ShowTyped()
    {
        bool done = _typed >= _wordsLength;
        _text.maxVisibleCharacters = done ? int.MaxValue : Mathf.FloorToInt(_typed);
        bool next = done && _talk != null;
        if (next == _next.gameObject.activeSelf) return;
        _next.gameObject.SetActive(next);
        DOTween.Kill(_next);
        if (!next) return;
        _next.anchoredPosition = new Vector2(_next.anchoredPosition.x, _nextRest);
        _next.DOAnchorPosY(_nextRest - _nextBob, _nextBobTime).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo)
             .SetUpdate(true).SetLink(gameObject);
    }

    // The box as tall as the words (at least _boxMinHeight), the portrait standing _portraitRise over it.
    private void Size()
    {
        float width = Mathf.Max(1f, _box.rect.width - 2f * _textPadX);
        float textH = _text.GetPreferredValues(_words, width, 0f).y;
        float boxH = Mathf.Max(_boxMinHeight, _textPadTop + textH + _textPadBottom);
        _box.sizeDelta = new Vector2(_box.sizeDelta.x, boxH);
        _dialog.sizeDelta = new Vector2(_dialog.sizeDelta.x, boxH + _portraitRise);
    }

    // Pops in on its side of the screen (a dialog already up stays where it is, or moves to its new side).
    private void PopDialog()
    {
        _dialogUp = true;
        DOTween.Kill(_dialog);
        DOTween.Kill(_dialogGroup);
        _dialogY = DialogY(_dialogTop);
        _dialog.anchoredPosition = new Vector2(0f, _dialogY);
        _dialog.localScale = Vector3.one * _dialogPopScale;
        _dialog.DOScale(1f, _dialogPopTime).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        _dialogGroup.alpha = 0f;
        _dialogGroup.DOFade(1f, _dialogPopTime * 0.6f).SetUpdate(true).SetLink(gameObject);
    }

    // The top side with no hole, else the side of the hole with more room.
    private void PlaceDialog(Rect hole)
    {
        Rect screen = Self.rect;
        _dialogTop = _noHole || screen.yMax - hole.yMax >= hole.yMin - screen.yMin;
        if (!_dialogUp) return;
        float y = DialogY(_dialogTop);
        if (Mathf.Approximately(y, _dialogY)) return;
        _dialogY = y;
        DOTween.Kill(_dialog, false);
        _dialog.localScale = Vector3.one;
        _dialog.DOAnchorPosY(y, _dialogMoveTime).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
    }

    // The dialog's top edge: _dialogMargin under the screen's top, or as high as its height over the screen's bottom.
    private float DialogY(bool top)
    {
        Rect screen = Self.rect;
        return top ? screen.yMax - _dialogMargin : screen.yMin + _dialogMargin + _dialog.sizeDelta.y;
    }

    // ---- the hole ----

    // A moved hole: while it eases, the ease goes on to the new place; else it is laid there now.
    private void MoveHole(Rect hole)
    {
        if (_holeT >= 0f) _holeTo = hole;
        else Lay(hole);
    }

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
        Lay(at, _holeTo);
        if (u >= 1f) _holeT = -1f;
    }

    private void Lay(Rect hole) => Lay(hole, hole);

    // The panels round the hole (over the whole screen with none), the soft frame over the seam, the dialog on the side
    // of `wordsBy` with more room (where the hole ends while it eases or focuses in: a dialog chasing a moving hole would
    // jump sides on the way).
    private void Lay(Rect hole, Rect wordsBy)
    {
        _hole = wordsBy;
        Rect screen = Self.rect;
        if (_noHole)
        {
            Place(_dimTop, screen.xMin, screen.xMax, screen.yMin, screen.yMax);
            Place(_dimBottom, 0f, 0f, 0f, 0f);
            Place(_dimLeft, 0f, 0f, 0f, 0f);
            Place(_dimRight, 0f, 0f, 0f, 0f);
        }
        else
        {
            float f = Mathf.Max(0f, _featherWidth);
            Rect outer = Rect.MinMaxRect(hole.xMin - f, hole.yMin - f, hole.xMax + f, hole.yMax + f);
            _feather.sizeDelta = outer.size;
            _feather.anchoredPosition = outer.center;
            Place(_dimTop, screen.xMin, screen.xMax, outer.yMax, screen.yMax);
            Place(_dimBottom, screen.xMin, screen.xMax, screen.yMin, outer.yMin);
            Place(_dimLeft, screen.xMin, outer.xMin, outer.yMin, outer.yMax);
            Place(_dimRight, outer.xMax, screen.xMax, outer.yMin, outer.yMax);
        }
        if (_words != null) PlaceDialog(wordsBy);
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
