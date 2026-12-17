using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Prep phase only: what the next wave brings (demo: R.drawPreview) and the FIGHT button (demo: #btnGo).
// Since 2026-12-16 (the user's call: "đổi UX thông tin của wave tiếp theo") the wave waits at the road's far end
// instead of on a title strip over the field: its foes step out of the gate and stand in a row on the horizon, each on
// its shadow with an "xN" pill at its feet (a boss bigger), the wave's name on a pill over them (a compass, or a skull
// and gold words for a boss wave). At FIGHT the preview goes and the real foes walk out of that same gate.
// The wave number is the top bar's. The shelf (the last wave's loot) is under the belly, so the preview always shows whole.
// A run's first prep waits for the field's walk out of the dark; each wave's preview fades in as it first shows.
public class HudWavePreview : MonoBehaviour
{
    [SerializeField] private GameObject _root;
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private float _fadeTime;
    [SerializeField] private RectTransform _namePill;
    [SerializeField] private Image _nameIcon;
    [SerializeField] private TMP_Text _waveName;
    // The pill's width is the name's plus this (the icon on its left and the round ends).
    [SerializeField] private float _namePad;
    [SerializeField] private float _nameMinWidth;
    // One slot a foe type: its CanvasGroup on the slot (shadow, picture, count pill), picture and count under it.
    [SerializeField] private CanvasGroup[] _slots;
    [SerializeField] private Image[] _foeIcons;
    [SerializeField] private TMP_Text[] _foeCounts;
    [SerializeField] private Button _fightButton;
    [SerializeField] private TMP_Text _fightText;

    [Header("Look")]
    [SerializeField] private Sprite _iconNormal;
    [SerializeField] private Sprite _iconBoss;
    [SerializeField] private Color _nameNormal;
    [SerializeField] private Color _nameBoss;
    [SerializeField] private float _foeRowWidth;
    [SerializeField] private float _foeMaxGap;
    // A boss type's slot is drawn this much bigger.
    [SerializeField] private float _bossScale;

    [Header("Step out of the gate")]
    // Each slot comes from the gate (the road's far end, in the row's own points: x 0 is the screen's middle) at
    // _fromScale, _stepTime long, _stepStagger apart.
    [SerializeField] private Vector2 _gate;
    [SerializeField] private float _fromScale;
    [SerializeField] private float _stepTime;
    [SerializeField] private float _stepStagger;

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
    // The row's height (the foes' feet), as authored: a slot may be parked at the gate when the next wave lays out.
    private float _rowY;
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
        _rowY = ((RectTransform)_slots[0].transform).anchoredPosition.y;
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
        int n = Rebuild(run, _shown);
        DOTween.Kill(_group);
        _group.alpha = 0f;
        _group.DOFade(1f, _fadeTime).SetLink(gameObject);
        StepOut(n);
    }

    // Lays the wave out and returns how many foe slots it uses.
    private int Rebuild(RunManager run, WaveDef w)
    {
        bool boss = w.IsBoss;
        _nameIcon.sprite = boss ? _iconBoss : _iconNormal;
        _waveName.text = run.Hard ? w.Name + _messages.NightmareSuffix : w.Name;
        _waveName.color = boss ? _nameBoss : _nameNormal;
        float width = Mathf.Max(_nameMinWidth, _waveName.GetPreferredValues(_waveName.text).x + _namePad);
        _namePill.sizeDelta = new Vector2(width, _namePill.sizeDelta.y);
        _fightText.text = _messages.Fight;

        _types.Clear();
        _counts.Clear();
        foreach (var s in w.Spawns)
        {
            if (!_counts.ContainsKey(s.Type)) { _types.Add(s.Type); _counts[s.Type] = 0; }
            _counts[s.Type] += s.N;
        }
        int n = Mathf.Min(_types.Count, _slots.Length);
        // The boss stands in the middle of the row.
        int bossAt = boss ? _types.IndexOf(w.Boss) : -1;
        if (bossAt >= 0 && bossAt < n)
        {
            _types.RemoveAt(bossAt);
            _types.Insert((n - 1) / 2, w.Boss);
        }
        float gap = Mathf.Min(_foeMaxGap, _foeRowWidth / Mathf.Max(1, n));
        for (int i = 0; i < _slots.Length; i++)
        {
            // The last wave's step out, if it still plays, would put its places back.
            DOTween.Kill(_slots[i].transform);
            DOTween.Kill(_slots[i]);
            bool on = i < n;
            _slots[i].gameObject.SetActive(on);
            if (!on) continue;
            var slot = (RectTransform)_slots[i].transform;
            slot.anchoredPosition = new Vector2(-(n - 1) * gap / 2f + i * gap, _rowY);
            var def = run.Data.Enemy(_types[i]);
            slot.localScale = Vector3.one * (def != null && def.Boss ? _bossScale : 1f);
            _foeIcons[i].sprite = _icons.Get("enemy", _types[i]);
            _foeCounts[i].text = "x" + _counts[_types[i]];
        }
        return n;
    }

    // The foes step out of the gate one after another into their places on the horizon (Rebuild killed the last ones).
    private void StepOut(int n)
    {
        for (int i = 0; i < n; i++)
        {
            var slot = (RectTransform)_slots[i].transform;
            var group = _slots[i];
            Vector2 to = slot.anchoredPosition;
            Vector3 size = slot.localScale;
            slot.anchoredPosition = _gate;
            slot.localScale = size * _fromScale;
            group.alpha = 0f;
            float at = i * _stepStagger;
            slot.DOAnchorPos(to, _stepTime).SetDelay(at).SetEase(Ease.OutCubic).SetLink(gameObject);
            slot.DOScale(size, _stepTime).SetDelay(at).SetEase(Ease.OutBack).SetLink(gameObject);
            group.DOFade(1f, _stepTime * 0.5f).SetDelay(at).SetLink(gameObject);
        }
    }
}
