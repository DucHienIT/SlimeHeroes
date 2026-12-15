using DG.Tweening;
using Imba.Equipment.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The Equipment screen's power up / down effect (the user's call, 2026-12-07; redone the same day: fewer arrows, no
// ink; then no light behind the Mimic either). When the screen's Attack or HP moves while it is up (equip, unequip,
// Auto Equip, an equipped item levelled up; EquipmentUIEvents.HeroStatsChanged), a few glowing arrows rise over the
// Mimic from its foot (Fx/power_up) or sink from its top (Fx/power_down), and sparks drift the same way. Each stat
// that moved pops in its colour, holds, fades back, and its change ("+12", "-12") rises from over its row. A rise
// plays sfx ui_upgrade. When one stat rose and the other fell, the arrows take turns and there are no sparks.
// Everything is a pooled child; leaving the page stops it all and puts the numbers back as they were.
// After an equip it starts as the item's icon lands in its slot (EquipmentEquipFx.LandsIn, 2026-12-07); a level-up,
// an unequip or a redraw plays at once.
public class EquipmentPowerFx : MonoBehaviour
{
    [Header("Rig (above the page's screen)")]
    // The screen's Character: the Mimic's box, where it all plays.
    [SerializeField] private RectTransform _hero;
    // The equip effect: while an icon flies into its slot, this waits for it to land.
    [SerializeField] private EquipmentEquipFx _equip;
    // Fx/power_up or Fx/power_down, as drawn (not tinted).
    [SerializeField] private Image[] _arrows;
    [SerializeField] private Sprite _upArrow;
    [SerializeField] private Sprite _downArrow;
    // Fx/twinkle.
    [SerializeField] private Image[] _sparks;
    // The change of Attack [0] and HP [1].
    [SerializeField] private TextMeshProUGUI[] _floats;
    // the numbers and their change
    [SerializeField] private Color _rise;
    [SerializeField] private Color _fall;
    // the sparks
    [SerializeField] private Color _riseSpark;
    [SerializeField] private Color _fallSpark;

    [Header("Arrows")]
    // how much of the box's width they spread over, where they start and how far they go, in box heights: going up,
    // from over its foot to above its top; going down, from about its top to its middle (clear of the stats below)
    [SerializeField] private float _spread = 0.75f;
    [SerializeField] private Vector2 _startAt = new Vector2(0.1f, 0.35f);
    [SerializeField] private float _travel = 0.8f;
    [SerializeField] private Vector2 _downStartAt = new Vector2(-0.05f, 0.2f);
    [SerializeField] private float _downTravel = 0.6f;
    [SerializeField] private float _arrowTime = 0.75f;
    // one after another, this far apart, in a shuffled lane order
    [SerializeField] private float _arrowStep = 0.1f;
    [SerializeField] private Vector2 _arrowScale = new Vector2(1f, 1.3f);
    [SerializeField] private float _arrowIn = 0.1f;
    [SerializeField] private float _arrowOut = 0.3f;

    [Header("Sparks")]
    // across this much of the box's width; how far they drift (canvas units), for how long, starting within _sparkWindow
    [SerializeField] private float _sparkSpread = 0.9f;
    [SerializeField] private Vector2 _sparkTravel = new Vector2(60f, 130f);
    [SerializeField] private Vector2 _sparkTime = new Vector2(0.5f, 0.8f);
    [SerializeField] private float _sparkWindow = 0.45f;
    [SerializeField] private Vector2 _sparkScale = new Vector2(0.6f, 1.1f);

    [Header("Numbers")]
    [SerializeField] private float _popScale = 1.3f;
    [SerializeField] private float _popTime = 0.35f;
    [SerializeField] private float _holdTime = 0.9f;
    [SerializeField] private float _fadeTime = 0.4f;
    // the float: how far over the stat's row it starts, how far it rises, in how long
    [SerializeField] private float _floatLead = 4f;
    [SerializeField] private float _floatTravel = 30f;
    [SerializeField] private float _floatTime = 1.2f;
    [SerializeField] private float _floatOut = 0.35f;

    private readonly Vector3[] _corners = new Vector3[4];
    private readonly TextMeshProUGUI[] _texts = new TextMeshProUGUI[2];
    private readonly Color[] _textColor = new Color[2];
    private readonly Vector3[] _textScale = new Vector3[2];
    private int[] _order;
    private Sequence _play;
    // the start put off until an equip lands
    private Tween _wait;
    // the Mimic's box in this rect's space
    private Vector2 _min, _max;

    private void OnEnable()
    {
        EquipmentUIEvents.HeroStatsChanged += Play;
        Hide();
    }

    private void OnDisable()
    {
        EquipmentUIEvents.HeroStatsChanged -= Play;
        Stop();
    }

    private void Play(HeroStatsChange change)
    {
        Stop();
        float wait = _equip != null ? _equip.LandsIn : 0f;
        if (wait <= 0f) Begin(change);
        else _wait = DOVirtual.DelayedCall(wait, () => { _wait = null; Begin(change); }).SetUpdate(true).SetLink(gameObject);
    }

    // The box is taken now, after any wait.
    private void Begin(HeroStatsChange change)
    {
        bool up = change.AttackDelta > 0 || change.HpDelta > 0;
        bool down = change.AttackDelta < 0 || change.HpDelta < 0;
        _hero.GetWorldCorners(_corners);
        _min = transform.InverseTransformPoint(_corners[0]);
        _max = transform.InverseTransformPoint(_corners[2]);

        var s = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        if (up != down) PlaySparks(s, up, up ? _riseSpark : _fallSpark);
        PlayArrows(s, up, down);
        PlayNumber(s, 0, change.AttackText, change.AttackDelta);
        PlayNumber(s, 1, change.HpText, change.HpDelta);
        s.OnComplete(Finish);
        _play = s;
        if (up) UiSfx.Play(UiSfx.Upgrade);
    }

    // In even lanes across the box (a little jitter), one after another in a shuffled lane order, so neighbours fly
    // at different heights; the two ways taking turns when the stats moved both ways.
    private void PlayArrows(Sequence s, bool up, bool down)
    {
        float w = _max.x - _min.x, h = _max.y - _min.y, mid = (_min.x + _max.x) * 0.5f;
        int n = _arrows.Length;
        Shuffle(n);
        for (int i = 0; i < n; i++)
        {
            bool rising = up && (!down || i % 2 == 0);
            var arrow = _arrows[i];
            var rt = arrow.rectTransform;
            float lane = ((i + 0.5f) / n - 0.5f) * _spread * w;
            float x = mid + lane + Random.Range(-0.2f, 0.2f) * _spread * w / n;
            float y = rising ? _min.y + Random.Range(_startAt.x, _startAt.y) * h
                : _max.y + Random.Range(_downStartAt.x, _downStartAt.y) * h;
            float to = y + (rising ? _travel : -_downTravel) * h * Random.Range(0.85f, 1.15f);
            float size = Random.Range(_arrowScale.x, _arrowScale.y);
            float at = _order[i] * _arrowStep;

            arrow.gameObject.SetActive(true);
            arrow.sprite = rising ? _upArrow : _downArrow;
            arrow.color = Fade(Color.white, 0f);
            rt.localPosition = new Vector3(x, y, 0f);
            rt.localScale = Vector3.one * (size * 0.6f);
            s.Insert(at, arrow.DOFade(1f, _arrowIn));
            s.Insert(at, rt.DOScale(size, _arrowIn + 0.12f).SetEase(Ease.OutBack));
            s.Insert(at, rt.DOLocalMoveY(to, _arrowTime).SetEase(Ease.OutQuad));
            s.Insert(at + _arrowTime - _arrowOut, arrow.DOFade(0f, _arrowOut).SetEase(Ease.InQuad));
        }
    }

    // Twinkles drifting the arrows' way, each growing in and shrinking out.
    private void PlaySparks(Sequence s, bool up, Color tint)
    {
        float w = _max.x - _min.x, h = _max.y - _min.y, mid = (_min.x + _max.x) * 0.5f;
        for (int i = 0; i < _sparks.Length; i++)
        {
            var spark = _sparks[i];
            var rt = spark.rectTransform;
            float x = mid + Random.Range(-0.5f, 0.5f) * _sparkSpread * w;
            float y = up ? _min.y + Random.Range(0.1f, 0.7f) * h : _max.y - Random.Range(0f, 0.45f) * h;
            float to = y + (up ? 1f : -1f) * Random.Range(_sparkTravel.x, _sparkTravel.y);
            float time = Random.Range(_sparkTime.x, _sparkTime.y);
            float at = Random.Range(0f, _sparkWindow);
            float size = Random.Range(_sparkScale.x, _sparkScale.y);

            spark.gameObject.SetActive(true);
            spark.color = Fade(tint, 1f);
            rt.localPosition = new Vector3(x, y, 0f);
            rt.localScale = Vector3.zero;
            s.Insert(at, rt.DOLocalMoveY(to, time).SetEase(Ease.OutQuad));
            s.Insert(at, rt.DOScale(size, time * 0.35f).SetEase(Ease.OutBack));
            s.Insert(at + time * 0.35f, rt.DOScale(0f, time * 0.65f).SetEase(Ease.InQuad));
        }
    }

    // The number pops in its colour, holds, fades back; its change pops in over the stat's row and rises.
    private void PlayNumber(Sequence s, int k, TextMeshProUGUI text, int delta)
    {
        if (text == null || delta == 0) return;
        var c = delta > 0 ? _rise : _fall;
        _texts[k] = text;
        _textColor[k] = text.color;
        _textScale[k] = text.transform.localScale;
        text.color = c;
        s.Insert(0f, text.transform.DOScale(_textScale[k] * _popScale, _popTime * 0.3f).SetEase(Ease.OutQuad));
        s.Insert(_popTime * 0.3f, text.transform.DOScale(_textScale[k], _popTime * 0.7f).SetEase(Ease.OutBack));
        s.Insert(_holdTime, text.DOColor(_textColor[k], _fadeTime));

        var f = _floats[k];
        var rt = f.rectTransform;
        // Over the stat's row (the number's parent: icon, label, number), centred on the number (left-aligned: its
        // box's left edge plus half its width), so it clears the label as it rises.
        var box = text.rectTransform.rect;
        var number = text.rectTransform.TransformPoint(new Vector3(box.xMin + text.preferredWidth * 0.5f, 0f, 0f));
        var row = (RectTransform)text.transform.parent;
        var top = row.TransformPoint(new Vector3(0f, row.rect.yMax, 0f));
        var at = new Vector3(transform.InverseTransformPoint(number).x, transform.InverseTransformPoint(top).y + _floatLead, 0f);
        f.text = delta > 0 ? "+" + delta : delta.ToString();
        f.color = Fade(c, 0f);
        f.gameObject.SetActive(true);
        rt.localPosition = at;
        rt.localScale = Vector3.one * 0.6f;
        s.Insert(0f, f.DOFade(1f, 0.1f));
        s.Insert(0f, rt.DOScale(1f, 0.25f).SetEase(Ease.OutBack));
        s.Insert(0f, rt.DOLocalMoveY(at.y + _floatTravel, _floatTime).SetEase(Ease.OutCubic));
        s.Insert(_floatTime - _floatOut, f.DOFade(0f, _floatOut).SetEase(Ease.InQuad));
    }

    private void Shuffle(int n)
    {
        if (_order == null || _order.Length != n) _order = new int[n];
        for (int i = 0; i < n; i++) _order[i] = i;
        for (int i = n - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (_order[i], _order[j]) = (_order[j], _order[i]);
        }
    }

    // Cut short: the numbers back as they were, everything hidden.
    private void Stop()
    {
        _wait?.Kill();
        _wait = null;
        _play?.Kill();
        for (int k = 0; k < _texts.Length; k++)
        {
            var text = _texts[k];
            if (text == null) continue;
            text.color = _textColor[k];
            text.transform.localScale = _textScale[k];
        }
        Finish();
    }

    private void Finish()
    {
        _play = null;
        for (int k = 0; k < _texts.Length; k++) _texts[k] = null;
        Hide();
    }

    private void Hide()
    {
        foreach (var a in _arrows) a.gameObject.SetActive(false);
        foreach (var p in _sparks) p.gameObject.SetActive(false);
        foreach (var f in _floats) f.gameObject.SetActive(false);
    }

    private static Color Fade(Color c, float alpha)
    {
        c.a = alpha;
        return c;
    }
}
