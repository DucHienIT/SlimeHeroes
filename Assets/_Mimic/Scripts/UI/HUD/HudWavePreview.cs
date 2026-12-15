using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Prep phase only: what the next wave brings (demo: R.drawPreview) and the FIGHT button (demo: #btnGo).
// The pack's wave title (Title_LineTopBottom_03; the user's call, 2026-11-04: the boxed panel under a ribbon read
// heavy): a see-through strip between two thin lines, an emblem on top, the wave's name and its foes on the strip. The
// wave number is the top bar's. A boss wave turns the emblem and the lines red.
// While the last wave's loot waits on the shelf (ShelfView, in the strip's place) only FIGHT stays, moved down under
// the shelf's board.
// A run's first prep waits for the field's walk out of the dark; each wave's preview fades in as it first shows.
// A prep that offers free belly slots for an ad (RunManager.SlotAdOffered) puts FREE n SLOTS on FIGHT's left, FIGHT
// moved right: a tap shows a rewarded ad (AdsManager, placement RV_FreeSlots), and watched to its reward the cells open
// (RunManager.TakeSlotAd), the button goes and FIGHT slides back to the middle. An ad that did not show or was skipped
// leaves it, with the toast.
public class HudWavePreview : MonoBehaviour
{
    private const string SlotAdPlacement = "RV_FreeSlots";

    [SerializeField] private GameObject _root;
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private float _fadeTime;
    // Everything but the FIGHT button.
    [SerializeField] private GameObject[] _details;
    [SerializeField] private Image _lines;
    [SerializeField] private Image _emblem;
    [SerializeField] private Image _emblemIcon;
    [SerializeField] private TMP_Text _waveName;
    [SerializeField] private Image[] _foeIcons;
    [SerializeField] private TMP_Text[] _foeCounts;
    [SerializeField] private Button _fightButton;
    [SerializeField] private TMP_Text _fightText;

    [Header("Look")]
    [SerializeField] private Sprite _emblemNormal;
    [SerializeField] private Sprite _emblemBoss;
    [SerializeField] private Sprite _iconNormal;
    [SerializeField] private Sprite _iconBoss;
    [SerializeField] private Color _linesNormal;
    [SerializeField] private Color _linesBoss;
    [SerializeField] private Color _nameNormal;
    [SerializeField] private Color _nameBoss;
    [SerializeField] private float _foeRowWidth;
    [SerializeField] private float _foeMaxGap;
    // The FIGHT button's anchored y while loot waits: under the shelf's board (BellyLayout.ShelfTop + ShelfHeight).
    [SerializeField] private float _compactFightY;

    [Header("Recycle & Fight")]
    // FIGHT pressed while loot lies on the shelf (sold with the press) flips over to "Recycle & Fight" first: one flip
    // takes _flipTime, and the recycle side stays up _recycleHold (screen time, frozen while paused) before it flips back.
    [SerializeField] private float _flipTime;
    [SerializeField] private float _recycleHold;

    [Header("Free slots for an ad")]
    // Beside FIGHT, at its own authored x and FIGHT's y; FIGHT stands at _pairFightX while it shows, and slides back to its
    // authored x over _slideTime once the ad is taken.
    [SerializeField] private Button _slotAdButton;
    [SerializeField] private TMP_Text _slotAdText;
    [SerializeField] private float _pairFightX;
    [SerializeField] private float _slideTime;

    private readonly List<string> _types = new List<string>(8);
    private readonly Dictionary<string, int> _counts = new Dictionary<string, int>();
    private MimicGameManager _game;
    private HudMessages _messages;
    private IconCatalog _icons;
    private WaveDef _shown;
    private bool _compact;
    private RectTransform _fight;
    private float _fightY;
    private Sequence _flip;
    // A flip is under way (a press does nothing); the recycle side is up and still (a press starts the wave).
    private bool _flipping;
    private bool _recycleUp;
    // Which words the label shows now.
    private bool _recycleText;
    private RectTransform _slotAd;
    private float _fightX;
    private bool _slotShown;
    private int _slotCells = -1;
    // The free slots' ad is on screen: neither button takes a tap.
    private bool _slotAsking;

    // For the first-run guide's hand: the FIGHT button, and whether it is on screen and faded in.
    public RectTransform Fight => _fight;
    public bool FightShown => _fight != null && _root.activeInHierarchy && _group.alpha >= 0.99f;

    public void Bind(MimicGameManager game, HudMessages messages, IconCatalog icons)
    {
        _game = game;
        _messages = messages;
        _icons = icons;
        _fightButton.onClick.AddListener(OnFight);
        _fight = (RectTransform)_fightButton.transform;
        _fightY = _fight.anchoredPosition.y;
        _fightX = _fight.anchoredPosition.x;
        _slotAdButton.onClick.AddListener(OnSlotAd);
        _slotAd = (RectTransform)_slotAdButton.transform;
        _slotAd.gameObject.SetActive(false);
    }

    // Loot still on the shelf is sold with the FIGHT press (RunManager.SellFloor), so the first press only flips the
    // button over to "Recycle & Fight" (the user's call, 2026-11-26); a press on that side starts the wave, and left
    // alone it flips back. No press counts while it turns. The first-run guide's run too (2026-11-26, feedback): its hand
    // points at FIGHT only in the run's first prep (StartFight), before any loot; while a lesson keeps FIGHT shut a press
    // does nothing, as before.
    private void OnFight()
    {
        if (_flipping || _slotAsking) return;
        bool warn = !_recycleUp && _game.Run.Combat.Floor.Count > 0 && TutorialRuntime.AllowsFight;
        if (!warn)
        {
            // The preview hides as the wave starts, and Tick puts the button back on its FIGHT side then.
            _game.StartWave();
            return;
        }
        UiSfx.Play(UiSfx.Tap);
        _flipping = true;
        _flip = DOTween.Sequence()
            .Append(Turn(true))
            .AppendCallback(() => { _flipping = false; _recycleUp = true; })
            .AppendInterval(_recycleHold)
            .AppendCallback(() => { _flipping = true; _recycleUp = false; })
            .Append(Turn(false))
            .AppendCallback(() => { _flipping = false; _flip = null; })
            .SetLink(gameObject);
    }

    // One flip about the button's upright middle (its pivot): up to 90 degrees the side it leaves shows, past them the
    // side it comes to, drawn turned from -90 back to 0 so its words never read mirrored.
    private Tween Turn(bool toRecycle)
    {
        float deg = 0f;
        return DOTween.To(() => deg, v =>
        {
            deg = v;
            bool past = v >= 90f;
            SetSide(past == toRecycle);
            _fight.localEulerAngles = new Vector3(0f, past ? v - 180f : v, 0f);
        }, 180f, _flipTime).SetEase(Ease.InOutSine);
    }

    private void SetSide(bool recycle)
    {
        if (_recycleText == recycle) return;
        _recycleText = recycle;
        _fightText.text = recycle ? _messages.RecycleFight : _messages.Fight;
    }

    // ---- the free slots for an ad
    private void OnSlotAd()
    {
        if (_slotAsking || _flipping || _game == null || !_game.Run.SlotAdOffered) return;
        UiSfx.Play(UiSfx.Tap);
        var ads = AdsManager.Instance;
        if (ads == null)
        {
            NoAd();
            return;
        }
        _slotAsking = true;
        _slotAdButton.interactable = false;
        ads.ShowRewardedAd(OnSlotAdEarned, OnSlotAdRefused, SlotAdPlacement);
    }

    // Exactly one of the two comes back, maybe inside the call (AdsManager).
    private void OnSlotAdEarned()
    {
        EndAsk();
        _game.TakeSlotAd();
    }

    private void OnSlotAdRefused()
    {
        EndAsk();
        NoAd();
    }

    private void EndAsk()
    {
        _slotAsking = false;
        _slotAdButton.interactable = true;
    }

    private void NoAd() => _game.UI.Toast.Show(_messages.HasteNoAd, true);

    // The button on FIGHT's left (FIGHT moved right) while the prep offers the slots; gone, FIGHT goes back to the
    // middle, sliding if the preview is on screen (the ad was taken), at once if not.
    private void ShowSlotAd(RunManager run, bool offer, bool slide)
    {
        if (offer != _slotShown)
        {
            _slotShown = offer;
            _slotAd.gameObject.SetActive(offer);
            _fight.DOKill();
            float x = offer ? _pairFightX : _fightX;
            if (slide && !offer) _fight.DOAnchorPosX(x, _slideTime).SetEase(Ease.OutCubic).SetLink(gameObject);
            else _fight.anchoredPosition = new Vector2(x, _fight.anchoredPosition.y);
        }
        if (!offer) return;
        _slotAd.anchoredPosition = new Vector2(_slotAd.anchoredPosition.x, _fight.anchoredPosition.y);
        int n = run.SlotAdCells;
        if (n == _slotCells) return;
        _slotCells = n;
        _slotAdText.text = _messages.SlotAd(n);
    }

    // Back on the FIGHT side at once (the preview hid: the wave started, or an item was taken up).
    private void ResetFlip()
    {
        if (_flip == null && !_recycleText) return;
        _flip?.Kill();
        _flip = null;
        _flipping = _recycleUp = false;
        _fight.localEulerAngles = Vector3.zero;
        SetSide(false);
    }

    // itemHeld: a belly item's info card or drag ghost is up. The demo draws them over the preview; here they
    // are world sprites under this overlay, so the preview hides until the finger lets go.
    // arriving: the run's walk out of the dark (FieldView) still plays.
    public void Tick(RunManager run, bool itemHeld, bool arriving)
    {
        bool show = run.Phase == RunPhase.Prep && run.CurrentWave != null && !arriving;
        bool visible = show && !itemHeld;
        if (_root.activeSelf != visible) _root.SetActive(visible);
        if (!visible) ResetFlip();
        if (!show)
        {
            _shown = null;
            ShowSlotAd(run, false, false);
            return;
        }
        bool compact = run.Combat.Floor.Count > 0;
        if (compact != _compact)
        {
            _compact = compact;
            foreach (var d in _details) d.SetActive(!compact);
            _fight.anchoredPosition = new Vector2(_fight.anchoredPosition.x, compact ? _compactFightY : _fightY);
        }
        ShowSlotAd(run, run.SlotAdOffered && !TutorialRuntime.LocksRunButtons, visible);
        if (!visible || run.CurrentWave == _shown) return;
        _shown = run.CurrentWave;
        Rebuild(run, _shown);
        DOTween.Kill(_group);
        _group.alpha = 0f;
        _group.DOFade(1f, _fadeTime).SetLink(gameObject);
    }

    private void Rebuild(RunManager run, WaveDef w)
    {
        bool boss = w.IsBoss;
        _emblem.sprite = boss ? _emblemBoss : _emblemNormal;
        _emblemIcon.sprite = boss ? _iconBoss : _iconNormal;
        _lines.color = boss ? _linesBoss : _linesNormal;
        _waveName.text = run.Hard ? w.Name + _messages.NightmareSuffix : w.Name;
        _waveName.color = boss ? _nameBoss : _nameNormal;
        _fightText.text = _messages.Fight;

        _types.Clear();
        _counts.Clear();
        foreach (var s in w.Spawns)
        {
            if (!_counts.ContainsKey(s.Type)) { _types.Add(s.Type); _counts[s.Type] = 0; }
            _counts[s.Type] += s.N;
        }
        int n = Mathf.Min(_types.Count, _foeIcons.Length);
        float gap = Mathf.Min(_foeMaxGap, _foeRowWidth / Mathf.Max(1, n));
        for (int i = 0; i < _foeIcons.Length; i++)
        {
            bool on = i < n;
            _foeIcons[i].gameObject.SetActive(on);
            _foeCounts[i].gameObject.SetActive(on);
            if (!on) continue;
            float x = -(n - 1) * gap / 2f + i * gap;
            _foeIcons[i].sprite = _icons.Get("enemy", _types[i]);
            _foeIcons[i].rectTransform.anchoredPosition = new Vector2(x, _foeIcons[i].rectTransform.anchoredPosition.y);
            _foeCounts[i].text = "x" + _counts[_types[i]];
            _foeCounts[i].rectTransform.anchoredPosition = new Vector2(x, _foeCounts[i].rectTransform.anchoredPosition.y);
        }
    }
}
