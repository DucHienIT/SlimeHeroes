using DG.Tweening;
using TMPro;
using UnityEngine;

// What the slime has on top of its own, on a teal strip right under the corridor (not in the demo): damage per shot
// (ItemFiring.BellyDamage), DEF (Bag.Armor; the slime has none of its own) and the HP the belly's healers give back each
// time they go off (ItemFiring.BellyHeal: items only, 0 with none; the user's call, 2026-11-10: max HP from mutations is
// not counted here). The slime's own HP sits on the strip's left half, drawn by the HUD (HudView's HudHp, 2026-12-16), so
// the three numbers are on its right half, laid out as the fight panel's top row (HudFightPanel) that takes over from
// the strip at FIGHT. The bar is laid out in the prefab; it sits on BellyFrame.StatsY, and a number pops when it goes up.
// While an item is dragged the bar reads what the belly will have if it is let go now (the user's call, 2026-11-04):
// only a drop that lands in the belly counts (BellyGestures.BellyLanding, RunManager.BellyStatsIf), so a shelf
// item adds once it is over the belly, and a belly item stops counting once it leaves it. A number above the one shown
// before the item was taken up is drawn _rise with an up arrow, one below _fall with a down arrow; after the drop they
// stay so HoldTime, then fade back to _plain.
// One board, _main: the belly's three (attack, DEF, +HP). (The Equipment's +Attack had a second board beside it until
// 2026-12-15.)
// A tap on a number shows what it is (the GD's mock-up, 2026-11-20): the pack's bubble (BubbleFrame_01) over the bar,
// its tail on the number's icon, its title and one line from _tips. BellyInput hands over a press no item took
// (Press); the next press anywhere, a drag, a phase change or a pause (CloseTip), or TipLife seconds close it.
public class MimicStatsView : MonoBehaviour
{
    private const float PopScale = 0.3f;
    private const float PopTime = 0.3f;
    // After the drop the change stays coloured this long (s, real time), the last FadeTime of it fading out.
    private const float HoldTime = 1.2f;
    private const float FadeTime = 0.3f;
    // Logical px between a number's right edge and its arrow's centre.
    private const float ArrowLead = 14f;

    // The tooltip, in logical px (1 canvas unit of _tip). Its tail's tip is TipY above the bar's centre (just inside
    // the wooden rim, whose top is 22 up), the box TailH above that. Kept one line tall, so the box's top (about 534)
    // stays under the FIGHT button's bottom while loot waits on the shelf (532, HudWavePreview._compactFightY): the
    // HUD is an overlay and would draw over it.
    private const float TipY = 19f;
    private const float TailH = 18f;
    private const float TipPadX = 16f;
    private const float TitleTop = 7f;
    private const float TitleH = 30f;
    private const float TextTop = 35f;
    private const float TipPadBottom = 8f;
    // A longer line wraps (and the box grows).
    private const float TipMaxText = 560f;
    // The box keeps this far off the screen's sides, and its ends this far past the tail (off the round corners).
    private const float TipMargin = 12f;
    private const float TailInset = 24f;
    // Seconds it stays up with no press, its pop in and fade out (real time, so a pause does not hold it).
    private const float TipLife = 4f;
    private const float TipInTime = 0.14f;
    private const float TipOutTime = 0.1f;
    private const float TipInScale = 0.85f;
    // A press this far left of the DEF or heal icon still counts for the number before it.
    private const float HitGap = 8f;

    // A tooltip's text, one per number in _stats' order: attack, DEF, heal.
    [System.Serializable]
    private struct TipText
    {
        public string Title;
        [TextArea] public string Text;
    }

    [SerializeField] private TMP_Text _attack;
    [SerializeField] private TMP_Text _armor;
    [SerializeField] private TMP_Text _hp;
    // One arrow per number, a child of it: the white Ui/stat_arrow, tinted _rise pointing up or _fall turned over.
    [SerializeField] private SpriteRenderer _attackArrow;
    [SerializeField] private SpriteRenderer _armorArrow;
    [SerializeField] private SpriteRenderer _hpArrow;
    [SerializeField] private Color _plain;
    [SerializeField] private Color _rise;
    [SerializeField] private Color _fall;

    [Header("Tooltip")]
    // Where a press counts: the board (its sprite's box), split at the DEF and heal icons. The tail points at the
    // number's icon.
    [SerializeField] private SpriteRenderer _mainBar;
    [SerializeField] private SpriteRenderer _attackIcon;
    [SerializeField] private SpriteRenderer _armorIcon;
    [SerializeField] private SpriteRenderer _hpIcon;
    // A world-space canvas (1 unit = 1 logical px) whose pivot is the tail's tip; off while no tooltip shows. _tipBox
    // (pivot bottom centre) holds the bubble, the title and the line; the tail is drawn under it at the pivot.
    [SerializeField] private RectTransform _tip;
    [SerializeField] private CanvasGroup _tipGroup;
    [SerializeField] private RectTransform _tipBox;
    [SerializeField] private TMP_Text _tipTitle;
    [SerializeField] private TMP_Text _tipText;
    [SerializeField] private TipText[] _tips;

    // One number on the bar, in tenths for DEF (an item gives 1.5 a star).
    private sealed class Stat
    {
        public TMP_Text Text;
        public SpriteRenderer Arrow;
        public SpriteRenderer Icon;
        public bool Tenths;
        public int Shown = -1;
        // The number before the held item was taken up, which a change is measured from.
        public int Rest;
        public int Value;
        // As drawn: -1 down, 0 none, 1 up, and how far it has faded back (1 = plain).
        public int Trend;
        public float Fade = -1f;
    }

    private readonly Stat[] _stats = { new Stat(), new Stat { Tenths = true }, new Stat() };
    private int _laidOut = -1;
    private bool _dragging;
    // Seconds the change after a drop still shows.
    private float _hold;
    // The number whose tooltip is up (-1: none), the seconds it has left, and the frame of the press that opened it
    // (which must not close it again).
    private int _tipStat = -1;
    private float _tipLeft;
    private int _tipFrame;
    private bool _tipStale;
    private Vector3 _tipScale;
    private TweenCallback _hideTip;

    // size: how much of the strip shows (1 in prep; at FIGHT it shrinks away about its middle with the board,
    // BellyView, and grows back when the fight ends).
    public void Tick(RunManager run, BellyFrame fr, BellyGestures g, float size)
    {
        if (_stats[0].Text == null) Bind();
        if (fr.Version != _laidOut)
        {
            _laidOut = fr.Version;
            transform.localPosition = LogicalFrame.ToWorld(LogicalFrame.Width / 2f, fr.StatsY);
        }
        bool on = size > 0f;
        if (gameObject.activeSelf != on)
        {
            if (!on) CloseTip();
            gameObject.SetActive(on);
        }
        if (!on) return;
        if (transform.localScale.x != size) transform.localScale = new Vector3(size, size, 1f);
        bool dragging = g != null && g.Dragging;
        float attack, armor, heal;
        if (!dragging || !g.BellyLanding(out var drop) || !run.BellyStatsIf(g.Item, drop, out attack, out armor, out heal))
            run.BellyStats(out attack, out armor, out heal);
        _stats[0].Value = JsMath.Round(attack);
        _stats[1].Value = JsMath.Round(armor * 10f);
        _stats[2].Value = JsMath.Round(heal);

        // Taken up: what the bar showed until now is what a change is measured from. Let go: the change shows a while.
        if (dragging && !_dragging) { for (int i = 0; i < _stats.Length; i++) _stats[i].Rest = _stats[i].Shown; _hold = 0f; }
        else if (!dragging && _dragging) _hold = HoldTime;
        _dragging = dragging;
        if (!dragging) _hold = Mathf.Max(0f, _hold - Time.unscaledDeltaTime);
        bool marked = dragging || _hold > 0f;
        float fade = dragging ? 0f : 1f - Mathf.Clamp01(_hold / FadeTime);

        for (int i = 0; i < _stats.Length; i++)
        {
            var s = _stats[i];
            if (!marked) s.Rest = s.Value;
            Show(s);
            int trend = s.Value > s.Rest ? 1 : s.Value < s.Rest ? -1 : 0;
            Mark(s, trend, fade);
        }
        TickTip(dragging);
    }

    // A press no item took (BellyInput, a world point): on a number it opens that number's tooltip, or closes it if
    // it is the one up. True when it was on a number.
    public bool Press(Vector3 world)
    {
        if (!gameObject.activeInHierarchy) return false;
        if (_stats[0].Text == null) Bind();
        int i = StatAt(world);
        if (i < 0) return false;
        if (i == _tipStat) CloseTip();
        else OpenTip(i);
        return true;
    }

    // Fades the tooltip out, if one is up.
    public void CloseTip()
    {
        if (_tipStat < 0) return;
        _tipStat = -1;
        _tip.DOKill();
        _tipGroup.DOKill();
        _tipGroup.DOFade(0f, TipOutTime).SetUpdate(true).SetLink(_tip.gameObject).OnComplete(_hideTip);
    }

    // Hidden with the belly (the run left): gone at once, so it does not come back with the next run. Its object is
    // turned off on the next tick (not while its parent is being turned off).
    private void OnDisable()
    {
        if (_tipStat < 0) return;
        _tipStat = -1;
        _tip.DOKill();
        _tipGroup.DOKill();
        _tipGroup.alpha = 0f;
        _tipStale = true;
    }

    private void TickTip(bool dragging)
    {
        if (_tipStale)
        {
            _tipStale = false;
            _tip.gameObject.SetActive(false);
        }
        if (_tipStat < 0) return;
        _tipLeft -= Time.unscaledDeltaTime;
        if (_tipLeft <= 0f || dragging || (Time.frameCount != _tipFrame && AnyPress())) CloseTip();
    }

    // The number under a world point, or -1: the board's strip (BellyFrame.StatsH tall) split just left of the DEF and
    // heal icons.
    private int StatAt(Vector3 p)
    {
        if (!Inside(_mainBar.bounds, p)) return -1;
        float gap = LogicalFrame.Units(HitGap);
        // The strip's left half is the HP's.
        if (p.x < _attackIcon.bounds.min.x - gap) return -1;
        if (p.x < _armorIcon.bounds.min.x - gap) return 0;
        return p.x < _hpIcon.bounds.min.x - gap ? 1 : 2;
    }

    private bool Inside(Bounds b, Vector3 p) =>
        p.x >= b.min.x && p.x <= b.max.x && Mathf.Abs(p.y - transform.position.y) <= LogicalFrame.Units(BellyFrame.StatsH / 2f);

    // Lays the bubble round number i's text and pops it in, its tail on the number's icon, the box over it as far as
    // the screen's sides allow. Everything is in this view's space, whose x 0 is the screen's middle.
    private void OpenTip(int i)
    {
        var tip = _tips[i];
        _tipTitle.text = tip.Title;
        _tipText.text = tip.Text;
        float textW = Mathf.Min(TipMaxText, Mathf.Max(_tipTitle.GetPreferredValues(tip.Title).x, _tipText.GetPreferredValues(tip.Text).x));
        float textH = _tipText.GetPreferredValues(tip.Text, textW, 0f).y;
        float w = textW + 2f * TipPadX;
        float tailX = transform.InverseTransformPoint(_stats[i].Icon.transform.position).x * LogicalFrame.PixelsPerUnit;
        float room = Mathf.Max(0f, LogicalFrame.Width / 2f - TipMargin - w / 2f);
        float boxX = Mathf.Clamp(Mathf.Clamp(tailX, -room, room), tailX - w / 2f + TailInset, tailX + w / 2f - TailInset);
        _tip.localPosition = new Vector3(LogicalFrame.Units(tailX), LogicalFrame.Units(TipY), 0f);
        _tipBox.anchoredPosition = new Vector2(boxX - tailX, TailH);
        _tipBox.sizeDelta = new Vector2(w, TextTop + textH + TipPadBottom);
        Lay(_tipTitle, TitleTop, textW, TitleH);
        Lay(_tipText, TextTop, textW, textH);

        _tipStat = i;
        _tipLeft = TipLife;
        _tipFrame = Time.frameCount;
        _tipStale = false;
        _tip.gameObject.SetActive(true);
        _tip.DOKill();
        _tipGroup.DOKill();
        _tip.localScale = _tipScale * TipInScale;
        _tip.DOScale(_tipScale, TipInTime).SetEase(Ease.OutBack).SetUpdate(true).SetLink(_tip.gameObject);
        _tipGroup.alpha = 0f;
        _tipGroup.DOFade(1f, TipInTime).SetUpdate(true).SetLink(_tip.gameObject);
    }

    // A text of the box, its top-left corner (TipPadX, top) down from the box's.
    private static void Lay(TMP_Text text, float top, float width, float height)
    {
        var rt = text.rectTransform;
        rt.anchoredPosition = new Vector2(TipPadX, -top);
        rt.sizeDelta = new Vector2(width, height);
    }

    private static bool AnyPress()
    {
        if (Input.GetMouseButtonDown(0)) return true;
        for (int i = 0; i < Input.touchCount; i++)
            if (Input.GetTouch(i).phase == TouchPhase.Began) return true;
        return false;
    }

    private void Bind()
    {
        _stats[0].Text = _attack;
        _stats[0].Arrow = _attackArrow;
        _stats[1].Text = _armor;
        _stats[1].Arrow = _armorArrow;
        _stats[2].Text = _hp;
        _stats[2].Arrow = _hpArrow;
        _stats[0].Icon = _attackIcon;
        _stats[1].Icon = _armorIcon;
        _stats[2].Icon = _hpIcon;
        _tipScale = _tip.localScale;
        _hideTip = () => _tip.gameObject.SetActive(false);
    }

    private static void Show(Stat s)
    {
        int v = s.Value;
        if (v == s.Shown) return;
        if (!s.Tenths || v % 10 == 0) s.Text.SetText("{0}", s.Tenths ? v / 10 : v);
        else s.Text.SetText("{0:1}", v / 10f);
        Pop(s.Text, v > s.Shown && s.Shown >= 0);
        s.Shown = v;
        // The arrow follows the number's right edge (left-aligned in its box).
        var box = ((RectTransform)s.Text.transform).rect;
        s.Arrow.transform.localPosition = new Vector3(box.xMin + s.Text.preferredWidth + LogicalFrame.Units(ArrowLead), 0f, 0f);
    }

    // The number's colour and its arrow for a change (trend), fading back to plain (fade 0..1).
    private void Mark(Stat s, int trend, float fade)
    {
        if (trend == 0) fade = 1f;
        if (trend == s.Trend && fade == s.Fade) return;
        if (trend != 0) s.Trend = trend;
        s.Fade = fade;
        var c = s.Trend > 0 ? _rise : s.Trend < 0 ? _fall : _plain;
        s.Text.color = Color.Lerp(c, _plain, fade);
        bool on = fade < 1f;
        if (s.Arrow.gameObject.activeSelf != on) s.Arrow.gameObject.SetActive(on);
        if (!on) { s.Trend = 0; return; }
        s.Arrow.flipY = s.Trend < 0;
        c.a *= 1f - fade;
        s.Arrow.color = c;
    }

    private static void Pop(TMP_Text text, bool up)
    {
        if (!up) return;
        var t = text.transform;
        t.DOKill(true);
        t.DOPunchScale(Vector3.one * PopScale, PopTime, 1, 0f).SetLink(text.gameObject);
    }
}
