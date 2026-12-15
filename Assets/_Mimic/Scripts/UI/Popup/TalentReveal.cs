using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The talent draw reveal (port of the old menu's TalentDrawRevealUI). Four card backs fan in, get
// shuffled and dealt, then spin down and turn into the drawn card. A new talent stops there; a level up
// splits into the owned card (OLD) and the drawn one (NEW), which merge in a flash, a ray burst and a
// screen blink, and the level badge ticks up inside the light. The effect line comes in last, then any
// tap closes it. The draw is already paid and saved when this starts, so it may be skipped at any time.
// A DRAW X10 (PlayMany) runs the same backs, then deals its ten cards out face down from where the backs
// dropped, into rows of 3-4-3, and turns them over one by one at the level each step gives; no effect line.
public class TalentReveal : MonoBehaviour
{
    public struct Card
    {
        public Sprite Icon;
        public string Name;
        public Color Grade;
        // 0 = a new talent.
        public int From;
        public int To;
        public int Max;
        public string Effect;
    }

    [Header("Rig")]
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private Button _close;
    [SerializeField] private CanvasGroup _exitLabel;
    [SerializeField] private CanvasGroup[] _backs;
    [SerializeField] private RectTransform _newRect;
    [SerializeField] private TalentCard _newCard;
    [SerializeField] private CanvasGroup _newFlash;
    [SerializeField] private CanvasGroup _newContent;
    [SerializeField] private RectTransform _oldRect;
    [SerializeField] private TalentCard _oldCard;
    [SerializeField] private CanvasGroup _oldFlash;
    [SerializeField] private CanvasGroup _oldLabel;
    [SerializeField] private CanvasGroup _newLabel;
    [SerializeField] private CanvasGroup _burst;
    [SerializeField] private CanvasGroup _glow;
    [SerializeField] private CanvasGroup _blink;
    [SerializeField] private CanvasGroup _effect;
    [SerializeField] private TMP_Text _effectText;
    // X10: the slots (authored at their rest place and size) and the card inside each, in deal order.
    [SerializeField] private RectTransform[] _manyRects;
    [SerializeField] private TalentCard[] _manyCards;

    [Header("Sound")]
    [SerializeField] private string _flipSfx;
    [SerializeField] private string _shuffleSfx;
    [SerializeField] private string _revealSfx;
    [SerializeField] private string _mergeSfx;

    [Header("Open")]
    [SerializeField] private float _fadeIn = 0.15f;

    [Header("1 - fan in")]
    [SerializeField] private float _fanTime = 0.40f;
    [SerializeField] private float _fanStagger = 0.10f;
    [SerializeField] private Vector2[] _fanFrom = { new Vector2(-10f, 0f), new Vector2(5f, 0f), new Vector2(-3f, 0f), new Vector2(20f, 0f) };
    [SerializeField] private float _fanFromScale = 2.5f;
    [SerializeField] private float[] _fanAngles = { 10f, -13f, 20f, -5f };
    [SerializeField] private float _fanHold = 0.40f;

    [Header("2 - gather, stack, deal, regather")]
    [SerializeField] private float _gatherTime = 0.20f;
    [SerializeField] private float _stackTime = 0.20f;
    [SerializeField] private Vector2 _stackAt = new Vector2(-180f, 87f);
    [SerializeField] private float _stackAngle = 20f;
    [SerializeField] private float _hopTime = 0.05f;
    [SerializeField] private Vector2[] _dealAt = { new Vector2(-180f, 87f), new Vector2(-60f, 117f), new Vector2(60f, 117f), new Vector2(180f, 87f) };
    [SerializeField] private float[] _dealAngles = { 20f, 7f, -7f, -20f };
    [SerializeField] private float _regatherTime = 0.15f;
    [SerializeField] private Vector2 _regatherAt = new Vector2(0f, 123f);

    [Header("3 - spin and drop")]
    [SerializeField] private float _dropTime = 0.40f;
    [SerializeField] private Vector2 _dropAt = new Vector2(0f, -133f);
    [SerializeField] private float _dropScale = 0.7f;

    [Header("4 - reveal")]
    [SerializeField] private float _backFade = 0.50f;
    [SerializeField] private float _riseTime = 0.50f;
    [SerializeField] private Vector2 _riseAt = new Vector2(0f, 180f);
    [SerializeField] private float _riseAngle = 20f;
    [SerializeField] private float _settleTime = 0.50f;
    // the flip size of a level up, shrunk again by the merge; a new talent flips straight to _cardScale
    [SerializeField] private float _flipScale = 2.4f;
    [SerializeField] private float _cardScale = 1.9f;
    [SerializeField] private float _revealHold = 0.50f;

    [Header("5 - level up: split and merge")]
    [SerializeField] private float _splitTime = 0.75f;
    [SerializeField] private float _splitX = 167f;
    [SerializeField] private float _mergeOutTime = 0.10f;
    [SerializeField] private float _mergeOutX = 180f;
    [SerializeField] private float _mergeInTime = 0.50f;
    [SerializeField] private float _mergeInX = 40f;
    [SerializeField] private float _mergeTime = 0.50f;
    [SerializeField] private float _cardGlowIn = 0.50f;
    [SerializeField] private float _flashHold = 0.15f;
    [SerializeField] private float _flashOut = 0.50f;
    [SerializeField] private float _contentDelay = 0.30f;
    [SerializeField] private float _contentIn = 0.40f;
    [SerializeField] private float _contentFromScale = 0.75f;

    [Header("6 - burst, glow, blink (on the merge)")]
    // measured back from the moment the two cards meet
    [SerializeField] private float _burstLead = 0.50f;
    [SerializeField] private float _burstAlpha = 0.6f;
    [SerializeField] private float _burstFromScale = 0.25f;
    [SerializeField] private float _burstScale = 1.75f;
    [SerializeField] private float _burstGrow = 0.80f;
    [SerializeField] private float _burstSpin = 6f;
    // turns the other way, slower: two bursts at one rate read as one shape
    [SerializeField] private float _glowFromScale = 0.4f;
    [SerializeField] private float _glowScale = 2.5f;
    [SerializeField] private float _glowSpin = 8f;
    [SerializeField] private float _glowLife = 1f;
    [SerializeField] private float _glowOut = 0.25f;
    [SerializeField] private float _blinkIn = 0.06f;
    [SerializeField] private float _blinkAlpha = 0.85f;

    [Header("7 - effect line, exit")]
    [SerializeField] private float _effectTime = 0.50f;
    [SerializeField] private float _effectRise = 13f;
    [SerializeField] private float _exitBlink = 0.60f;
    [SerializeField] private float _exitMinAlpha = 0.25f;

    [Header("X10 - deal face down, turn over in turn")]
    [SerializeField] private float _manyDealTime = 0.35f;
    [SerializeField] private float _manyDealStagger = 0.06f;
    [SerializeField] private float _manyFromScale = 0.3f;
    // each card leaves the pile tilted, alternately left and right
    [SerializeField] private float _manyDealAngle = 25f;
    [SerializeField] private float _manyDealHold = 0.25f;
    [SerializeField] private float _manyFlipTime = 0.24f;
    [SerializeField] private float _manyFlipStagger = 0.12f;

    private Sequence _sequence;
    private Tween _exitTween;
    private Tween _burstTween;
    private Tween _glowTween;
    private Action _onClosed;
    private Card _card;
    // X10's cards, empty for a single draw.
    private readonly List<Card> _many = new List<Card>();
    private Vector2 _effectRest;
    private Vector2[] _manyRest;
    private Vector3[] _manyScale;
    // a tap skipped to the end: the callbacks still run, their sounds do not
    private bool _skipping;

    // Shipped inactive; the first Play wakes it before ResetRig moves the effect line and the X10 slots.
    private void Awake()
    {
        _close.onClick.AddListener(() => { UiSfx.Play(UiSfx.Tap); Close(); });
        _effectRest = ((RectTransform)_effect.transform).anchoredPosition;
        _manyRest = new Vector2[_manyRects.Length];
        _manyScale = new Vector3[_manyRects.Length];
        for (int i = 0; i < _manyRects.Length; i++)
        {
            _manyRest[i] = _manyRects[i].anchoredPosition;
            _manyScale[i] = _manyRects[i].localScale;
        }
    }

    // On screen (it switches itself off once closed).
    public bool Playing => gameObject.activeSelf;

    public void Play(Card card, Action onClosed)
    {
        _card = card;
        _many.Clear();
        bool levelUp = card.From > 0;
        var s = Begin(onClosed);
        float t = Approach(s);
        t = Reveal(s, t, levelUp ? _flipScale : _cardScale, levelUp ? card.From : card.To);
        if (levelUp)
        {
            t = Split(s, t);
            t = Merge(s, t);
        }
        s.Insert(t, _effect.DOFade(1f, _effectTime).SetEase(Ease.InOutSine));
        s.Insert(t, ((RectTransform)_effect.transform).DOAnchorPos(_effectRest, _effectTime).SetEase(Ease.OutCubic));
        s.OnComplete(Finished);
        _sequence = s;
    }

    // X10: up to one card per slot, in path order.
    public void PlayMany(List<Card> cards, Action onClosed)
    {
        _card = default;
        _many.Clear();
        for (int i = 0; i < cards.Count && i < _manyRects.Length; i++) _many.Add(cards[i]);
        var s = Begin(onClosed);
        float t = Approach(s);
        DealMany(s, t);
        s.OnComplete(Finished);
        _sequence = s;
    }

    // The rig reset and on screen, fading in: the start of either reveal.
    private Sequence Begin(Action onClosed)
    {
        KillTweens();
        _onClosed = onClosed;
        _skipping = false;
        gameObject.SetActive(true);
        ResetRig();
        var s = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        s.Insert(0f, _group.DOFade(1f, _fadeIn));
        return s;
    }

    // Any tap: skips to the end if the reveal is still playing, closes it once it has finished.
    public void Close()
    {
        if (_sequence != null)
        {
            _skipping = true;
            _sequence.Complete(true);
            return;
        }
        KillTweens();
        gameObject.SetActive(false);
        var then = _onClosed;
        _onClosed = null;
        then?.Invoke();
    }

    private void ResetRig()
    {
        _group.alpha = 0f;
        for (int i = 0; i < _backs.Length; i++)
        {
            var b = _backs[i];
            b.gameObject.SetActive(true);
            b.alpha = 1f;
            var rt = (RectTransform)b.transform;
            rt.anchoredPosition = At(_fanFrom, i);
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one * _fanFromScale;
        }
        _newRect.gameObject.SetActive(false);
        _oldRect.gameObject.SetActive(false);
        if (_many.Count == 0)
        {
            _newCard.Set(_card.Icon, _card.Name, _card.Grade, Mathf.Max(1, _card.From), _card.Max, null);
            _newCard.HideLevel();
            _oldCard.Set(_card.Icon, _card.Name, _card.Grade, Mathf.Max(1, _card.From), _card.Max, null);
        }
        // every X10 slot waits on the pile, small, tilted and face down, until its deal shows it
        for (int i = 0; i < _manyRects.Length; i++)
        {
            var rt = _manyRects[i];
            rt.gameObject.SetActive(false);
            rt.anchoredPosition = _dropAt;
            rt.localScale = _manyScale[i] * _manyFromScale;
            rt.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? _manyDealAngle : -_manyDealAngle);
            _manyCards[i].transform.localScale = Vector3.one;
            _manyCards[i].Set(null, null, default, 0, 0, null);
        }
        _newFlash.alpha = 0f;
        _oldFlash.alpha = 0f;
        _newContent.alpha = 1f;
        _newContent.transform.localScale = Vector3.one;
        _oldLabel.gameObject.SetActive(false);
        _newLabel.gameObject.SetActive(false);
        Prime(_burst, _burstFromScale);
        Prime(_glow, _glowFromScale);
        _blink.alpha = 0f;
        _effectText.text = _card.Effect ?? "";
        _effect.alpha = 0f;
        ((RectTransform)_effect.transform).anchoredPosition = _effectRest + new Vector2(0f, _effectRise);
        _exitLabel.alpha = 0f;
    }

    private static void Prime(CanvasGroup g, float scale)
    {
        g.alpha = 0f;
        g.transform.localRotation = Quaternion.identity;
        g.transform.localScale = Vector3.one * scale;
    }

    // ---- 1-3: the backs fan in, gather, stack, deal out, regather, then spin down together
    private float Approach(Sequence s)
    {
        int n = _backs.Length;
        for (int i = 0; i < n; i++)
        {
            var card = _backs[i].transform;
            float start = i * _fanStagger;
            s.InsertCallback(start, () => Sfx(_flipSfx));
            s.Insert(start, card.DOScale(1f, _fanTime).SetEase(Ease.OutBack));
            s.Insert(start, card.DOLocalRotate(new Vector3(0f, 0f, At(_fanAngles, i)), _fanTime).SetEase(Ease.OutCubic));
        }
        float t = (n - 1) * _fanStagger + _fanTime + _fanHold;

        MoveAll(s, t, Vector2.zero, 0f, _gatherTime, Ease.InOutQuad);
        t += _gatherTime;
        MoveAll(s, t, _stackAt, _stackAngle, _stackTime, Ease.InOutSine);
        t += _stackTime;

        // every back leaves at once, back i walking waypoints 0..i
        s.InsertCallback(t, () => Sfx(_shuffleSfx));
        int hops = Mathf.Min(_dealAt.Length, _dealAngles.Length);
        for (int i = 0; i < n; i++)
        {
            var card = (RectTransform)_backs[i].transform;
            int walk = Mathf.Min(i, hops - 1);
            for (int hop = 0; hop <= walk; hop++)
            {
                float at = t + hop * _hopTime;
                s.Insert(at, card.DOAnchorPos(_dealAt[hop], _hopTime).SetEase(Ease.Linear));
                s.Insert(at, card.DOLocalRotate(new Vector3(0f, 0f, _dealAngles[hop]), _hopTime).SetEase(Ease.Linear));
            }
        }
        t += hops * _hopTime;

        MoveAll(s, t, _regatherAt, 0f, _regatherTime, Ease.InOutSine);
        t += _regatherTime;

        for (int i = 0; i < n; i++)
        {
            var card = (RectTransform)_backs[i].transform;
            s.Insert(t, card.DOAnchorPos(_dropAt, _dropTime).SetEase(Ease.InOutQuad));
            s.Insert(t, card.DOLocalRotate(new Vector3(0f, 360f, 0f), _dropTime, RotateMode.FastBeyond360).SetEase(Ease.InOutCubic));
            s.Insert(t, card.DOScale(_dropScale, _dropTime).SetEase(Ease.OutBack));
        }
        return t + _dropTime;
    }

    private void MoveAll(Sequence s, float at, Vector2 pos, float angle, float time, Ease ease)
    {
        for (int i = 0; i < _backs.Length; i++)
        {
            var card = (RectTransform)_backs[i].transform;
            s.Insert(at, card.DOAnchorPos(pos, time).SetEase(ease));
            s.Insert(at, card.DOLocalRotate(new Vector3(0f, 0f, angle), time).SetEase(ease));
        }
    }

    // ---- 4: the backs fade, the drawn card spins up out of them, settles, and shows its level
    private float Reveal(Sequence s, float t, float flipScale, int shownLevel)
    {
        s.InsertCallback(t, () => Sfx(_revealSfx));
        for (int i = 0; i < _backs.Length; i++) s.Insert(t, _backs[i].DOFade(0f, _backFade));

        float flipAt = t + _backFade;
        s.InsertCallback(flipAt, ShowNewCard);
        var spin = _newCard.transform;
        s.Insert(flipAt, spin.DOLocalRotate(new Vector3(0f, 720f, 0f), _riseTime + _settleTime, RotateMode.FastBeyond360).SetEase(Ease.Linear));
        s.Insert(flipAt, _newRect.DOScale(flipScale, _riseTime).SetEase(Ease.OutBack));
        s.Insert(flipAt, _newRect.DOAnchorPos(_riseAt, _riseTime).SetEase(Ease.InOutCubic));
        s.Insert(flipAt, _newRect.DOLocalRotate(new Vector3(0f, 0f, _riseAngle), _riseTime).SetEase(Ease.InOutCubic));

        float settleAt = flipAt + _riseTime;
        s.Insert(settleAt, _newRect.DOAnchorPos(Vector2.zero, _settleTime).SetEase(Ease.InOutQuad));
        s.Insert(settleAt, _newRect.DOLocalRotate(Vector3.zero, _settleTime).SetEase(Ease.InOutQuad));

        t = settleAt + _settleTime + _revealHold;
        s.InsertCallback(t, () => _newCard.ShowLevel(shownLevel, _card.Max));
        return t;
    }

    // ---- X10: the backs fade, the ten fly out face down from the pile to their slots, then turn over in turn
    private float DealMany(Sequence s, float t)
    {
        for (int i = 0; i < _backs.Length; i++) s.Insert(t, _backs[i].DOFade(0f, _backFade));
        s.InsertCallback(t + _backFade, HideBacks);

        // the cards leave while the backs are still fading, so the pile reads as dealing them
        float deal = t + _backFade * 0.5f;
        s.InsertCallback(deal, () => Sfx(_shuffleSfx));
        int n = _many.Count;
        for (int i = 0; i < n; i++)
        {
            int slot = i;
            var rect = _manyRects[i];
            float at = deal + i * _manyDealStagger;
            s.InsertCallback(at, () => _manyRects[slot].gameObject.SetActive(true));
            s.Insert(at, rect.DOAnchorPos(_manyRest[i], _manyDealTime).SetEase(Ease.OutCubic));
            s.Insert(at, rect.DOScale(_manyScale[i], _manyDealTime).SetEase(Ease.OutBack));
            s.Insert(at, rect.DOLocalRotate(Vector3.zero, _manyDealTime).SetEase(Ease.OutCubic));
        }
        t = deal + (n - 1) * _manyDealStagger + _manyDealTime + _manyDealHold;

        // a turn is a squash to nothing and back: the face swaps in at its thinnest
        float half = _manyFlipTime * 0.5f;
        for (int i = 0; i < n; i++)
        {
            int slot = i;
            var card = _manyCards[i].transform;
            float at = t + i * _manyFlipStagger;
            s.Insert(at, card.DOScaleX(0f, half).SetEase(Ease.InSine));
            s.InsertCallback(at + half, () => TurnUp(slot));
            s.Insert(at + half, card.DOScaleX(1f, half).SetEase(Ease.OutSine));
        }
        return t + (n - 1) * _manyFlipStagger + _manyFlipTime;
    }

    private void TurnUp(int slot)
    {
        var c = _many[slot];
        _manyCards[slot].Set(c.Icon, c.Name, c.Grade, c.To, c.Max, null);
        Sfx(slot == _many.Count - 1 ? _revealSfx : _flipSfx);
    }

    private void HideBacks()
    {
        for (int i = 0; i < _backs.Length; i++) _backs[i].gameObject.SetActive(false);
    }

    private void ShowNewCard()
    {
        HideBacks();
        _newRect.anchoredPosition = _dropAt;
        _newRect.localRotation = Quaternion.identity;
        _newRect.localScale = Vector3.one;
        _newCard.transform.localRotation = Quaternion.identity;
        _newRect.gameObject.SetActive(true);
    }

    // ---- 5: a level up moves the drawn card right and brings the owned one in on the left
    private float Split(Sequence s, float t)
    {
        s.Insert(t, _newRect.DOAnchorPos(new Vector2(_splitX, 0f), _splitTime).SetEase(Ease.InOutQuad));
        s.Insert(t, _newRect.DOScale(_cardScale, _splitTime).SetEase(Ease.OutBack));
        t += _splitTime;
        s.InsertCallback(t, ShowOldCard);
        return t;
    }

    private void ShowOldCard()
    {
        _oldRect.anchoredPosition = new Vector2(-_splitX, 0f);
        _oldRect.localRotation = Quaternion.identity;
        _oldRect.localScale = Vector3.one * _cardScale;
        _oldRect.gameObject.SetActive(true);
    }

    // The level changes only inside the light, when the two cards meet: any earlier gives the result away.
    private float Merge(Sequence s, float t)
    {
        float start = t;
        s.InsertCallback(t, () =>
        {
            Sfx(_mergeSfx);
            ShowLabel(_oldLabel);
            ShowLabel(_newLabel);
        });
        s.Insert(t, _newFlash.DOFade(1f, _cardGlowIn).SetEase(Ease.InOutSine));
        s.Insert(t, _oldFlash.DOFade(1f, _cardGlowIn).SetEase(Ease.InOutSine));

        MergeStep(s, t, _mergeOutX, _mergeOutTime, Ease.InOutQuad);
        t += _mergeOutTime;
        MergeStep(s, t, _mergeInX, _mergeInTime, Ease.InOutQuad);
        t += _mergeInTime;
        MergeStep(s, t, 0f, _mergeTime, Ease.OutCubic);
        s.Insert(t, _oldLabel.DOFade(0f, _mergeTime));
        s.Insert(t, _newLabel.DOFade(0f, _mergeTime));
        t += _mergeTime;

        // one cue for all three: the blink covers the frames the burst and the glow open in
        float burstAt = Mathf.Max(start, t - _burstLead);
        s.Insert(burstAt, _burst.DOFade(_burstAlpha, 0.12f).SetEase(Ease.OutQuad));
        s.Insert(burstAt, _burst.transform.DOScale(_burstScale, _burstGrow).SetEase(Ease.OutExpo));
        s.InsertCallback(burstAt, SpinBurst);
        float glowLife = _glowLife + _glowOut;
        s.Insert(burstAt, _glow.DOFade(1f, 0.1f).SetEase(Ease.OutQuad));
        s.Insert(burstAt, _glow.transform.DOScale(_glowScale, glowLife).SetEase(Ease.OutSine));
        s.InsertCallback(burstAt, SpinGlow);
        s.Insert(burstAt + _glowLife, _glow.DOFade(0f, _glowOut).SetEase(Ease.InQuad));
        s.Insert(burstAt, _blink.DOFade(_blinkAlpha, _blinkIn).SetEase(Ease.OutQuad));
        s.Insert(burstAt + _blinkIn, _blink.DOFade(0f, Mathf.Max(_burstGrow, _glowLife)).SetEase(Ease.InQuad));

        s.InsertCallback(t, MergeLanded);
        t += _flashHold;
        s.Insert(t, _newFlash.DOFade(0f, _flashOut).SetEase(Ease.OutQuad));
        t += _contentDelay;
        s.Insert(t, _newContent.DOFade(1f, _contentIn).SetEase(Ease.OutQuad));
        s.Insert(t, _newContent.transform.DOScale(1f, _contentIn).SetEase(Ease.OutBack));
        return t + _contentIn;
    }

    private void MergeStep(Sequence s, float at, float x, float time, Ease ease)
    {
        s.Insert(at, _oldRect.DOAnchorPos(new Vector2(-x, 0f), time).SetEase(ease));
        s.Insert(at, _newRect.DOAnchorPos(new Vector2(x, 0f), time).SetEase(ease));
    }

    private static void ShowLabel(CanvasGroup label)
    {
        label.gameObject.SetActive(true);
        label.alpha = 1f;
    }

    private void MergeLanded()
    {
        _oldRect.gameObject.SetActive(false);
        _oldLabel.gameObject.SetActive(false);
        _newLabel.gameObject.SetActive(false);
        _newCard.ShowLevel(_card.To, _card.Max);
        _newContent.alpha = 0f;
        _newContent.transform.localScale = Vector3.one * _contentFromScale;
    }

    // The two spins run outside the sequence: a tween inside it would stop the moment it ends.
    private void SpinBurst()
    {
        _burstTween?.Kill();
        _burstTween = _burst.transform.DOLocalRotate(new Vector3(0f, 0f, -360f), _burstSpin, RotateMode.FastBeyond360)
            .SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart).SetUpdate(true).SetLink(gameObject);
    }

    private void SpinGlow()
    {
        _glowTween?.Kill();
        _glowTween = _glow.transform.DOLocalRotate(new Vector3(0f, 0f, 360f), _glowSpin, RotateMode.FastBeyond360)
            .SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart).SetUpdate(true).SetLink(gameObject);
    }

    private void Finished()
    {
        _sequence = null;
        _exitLabel.alpha = 1f;
        _exitTween = _exitLabel.DOFade(_exitMinAlpha, _exitBlink).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine)
            .SetUpdate(true).SetLink(gameObject);
    }

    private void Sfx(string name)
    {
        if (!_skipping) UiSfx.Play(name);
    }

    private void OnDisable() => KillTweens();

    private void KillTweens()
    {
        _sequence?.Kill();
        _sequence = null;
        _exitTween?.Kill();
        _exitTween = null;
        _burstTween?.Kill();
        _burstTween = null;
        _glowTween?.Kill();
        _glowTween = null;
    }

    private static Vector2 At(Vector2[] values, int i) => values.Length == 0 ? Vector2.zero : values[Mathf.Clamp(i, 0, values.Length - 1)];
    private static float At(float[] values, int i) => values.Length == 0 ? 0f : values[Mathf.Clamp(i, 0, values.Length - 1)];
}
