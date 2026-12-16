using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Prep phase only: what the next wave brings (demo: R.drawPreview) and the FIGHT button (demo: #btnGo).
// The pack's wave title (Title_LineTopBottom_03; the user's call, 2026-11-04: the boxed panel under a ribbon read
// heavy): a see-through strip between two thin lines, an emblem on top, the wave's name and its foes on the strip. The
// wave number is the top bar's. A boss wave turns the emblem and the lines red.
// Since 2026-12-15 the shelf (the last wave's loot) is under the belly, so the preview always shows whole (it kept only
// FIGHT, moved down, while the shelf took its place in the field).
// A run's first prep waits for the field's walk out of the dark; each wave's preview fades in as it first shows.
public class HudWavePreview : MonoBehaviour
{
    [SerializeField] private GameObject _root;
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private float _fadeTime;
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

    [Header("Recycle & Fight")]
    // FIGHT pressed while loot lies on the shelf (sold with the press) flips over to "Recycle & Fight" first: one flip
    // takes _flipTime, and the recycle side stays up _recycleHold (screen time, frozen while paused) before it flips back.
    [SerializeField] private float _flipTime;
    [SerializeField] private float _recycleHold;

    private readonly List<string> _types = new List<string>(8);
    private readonly Dictionary<string, int> _counts = new Dictionary<string, int>();
    private MimicGameManager _game;
    private HudMessages _messages;
    private IconCatalog _icons;
    private WaveDef _shown;
    private RectTransform _fight;
    private Sequence _flip;
    // A flip is under way (a press does nothing); the recycle side is up and still (a press starts the wave).
    private bool _flipping;
    private bool _recycleUp;
    // Which words the label shows now.
    private bool _recycleText;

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
    }

    // Loot still on the shelf is sold with the FIGHT press (RunManager.SellFloor), so the first press only flips the
    // button over to "Recycle & Fight" (the user's call, 2026-11-26); a press on that side starts the wave, and left
    // alone it flips back. No press counts while it turns. The first-run guide's run too (2026-11-26, feedback): its hand
    // points at FIGHT only in the run's first prep (StartFight), before any loot; while a lesson keeps FIGHT shut a press
    // does nothing, as before.
    private void OnFight()
    {
        if (_flipping) return;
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
            return;
        }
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
