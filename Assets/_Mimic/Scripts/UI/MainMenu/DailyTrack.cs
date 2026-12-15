using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

// The daily quests' point track (top of the Quests page): the day's points on a medal, a bar, and the chests in equal
// columns along it, the last at the bar's end (2026-12-11, the user's call: they stood at their share of the points, so
// the gaps were uneven). The bar is drawn to the chests, not to point scale: 0 points at its left end, each chest's
// points at that chest, straight lines between (as the chapter chests' track). Points just claimed pour from every CLAIM
// button that paid them into the medal (PointFly, 2026-12-14, the user's call), and the bar grows and the number counts
// as each drop lands; a chest turns ready as the bar reaches it.
public class DailyTrack : MonoBehaviour
{
    [SerializeField] private TMP_Text _points;
    [SerializeField] private UiBar _bar;
    [SerializeField] private DailyChest _chestTemplate;
    [SerializeField] private RewardBubble _bubble;
    // The claimed points' flight into the medal. None: the bar just fills up over _fillTime.
    [SerializeField] private PointFly _fly;
    [Header("Motion")]
    // The fallback fill: seconds to run the bar's whole length, and the least any fill takes.
    [SerializeField] private float _fillTime;
    [SerializeField] private float _fillMin;
    // Seconds the bar takes to grow by the share of one landing drop.
    [SerializeField] private float _landTime;
    // A claim of several quests: each button starts pouring this long after the one above it.
    [SerializeField] private float _sourceGap;

    private UiRows<DailyChest> _chests;
    private QuestManager _quests;
    private Action<int> _onChest;
    private ChestState[] _drawn = new ChestState[0];
    private bool[] _opened = new bool[0];
    // The points the track shows (counting up while the drops land) and the points it is going to; -1: nothing shown yet.
    private float _shown = -1f;
    private int _target = -1;
    // The points that have landed of the pour that is running.
    private float _landed;
    private Tween _fill;

    public DailyChest Chest(int i) => _chests.Get(i);

    // The bar is still growing to the day's points: the chests turn ready as it reaches them, so a tap on one waits for it.
    public bool Filling => _target >= 0 && _shown < _target - 0.01f;

    // from: where the points were just claimed (each claimed quest's CLAIM button, world position and points), so they pour
    // from there and the bar grows as they land. Null or empty for a redraw for any other reason (the page showing, a new
    // day): the points show at once.
    public void Set(QuestManager quests, Action<int> onChest, IReadOnlyList<PointSource> from)
    {
        if (_chests == null) _chests = new UiRows<DailyChest>(_chestTemplate);
        _quests = quests;
        _onChest = onChest;
        int count = quests.Daily.Chests.Count;
        if (_drawn.Length != count)
        {
            _drawn = new ChestState[count];
            _opened = new bool[count];
        }
        for (int i = 0; i < count; i++) _opened[i] = quests.ChestStateOf(i) == ChestState.Opened;

        int points = quests.Points;
        if (points != _target)
        {
            // Whatever of an earlier pour is still in the air goes: the new one owes the bar all it lacks.
            _fill?.Kill();
            if (_fly != null) _fly.Stop();
            _bubble.Hide();
            bool grow = from != null && from.Count > 0 && _shown >= 0f && points > _shown;
            _target = points;
            if (!grow) _shown = points;
            else Pour(from);
        }
        Draw(true);
        _chests.Trim(count);
    }

    // The next Set shows the points at once, and nothing is left over from a visit before (the page just opened).
    public void Snap()
    {
        _fill?.Kill();
        if (_fly != null) _fly.Stop();
        _bubble.Hide();
        _target = -1;
    }

    // A locked chest's tap: the bubble over it shows what it holds.
    public void ShowHolds(int i, UiContext ctx) =>
        _bubble.Show(ctx, _quests.Daily.Chests[i], _chests.Get(i).Top, (RectTransform)transform);

    public void HideHolds() => _bubble.Hide();

    // The points the bar lacks pour from the claimed buttons into the medal, each drop growing the bar by its share as it
    // lands. What the buttons do not account for (a pour cut short by this claim left some behind) comes from the first.
    private void Pour(IReadOnlyList<PointSource> from)
    {
        if (_fly == null)
        {
            StartFill(_target);
            return;
        }
        int owed = Mathf.CeilToInt(_target - _shown), sum = 0;
        for (int i = 0; i < from.Count; i++) sum += from[i].Points;
        _landed = _shown;
        for (int i = 0; i < from.Count; i++)
        {
            int worth = from[i].Points + (i == 0 ? Mathf.Max(0, owed - sum) : 0);
            if (worth > 0) _fly.Play(from[i].From, worth, i * _sourceGap, Receive);
        }
    }

    private void Receive(int points)
    {
        _landed = Mathf.Min(_landed + points, _target);
        _fill?.Kill();
        _fill = DOTween.To(() => _shown, v => { _shown = v; Draw(false); }, _landed, _landTime)
            .SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject)
            .OnComplete(() => { _shown = _landed; Draw(false); });
    }

    // Without the flight: the bar grows to the points over a time that follows how far it goes.
    private void StartFill(int points)
    {
        float span = Mathf.Abs(Fill(points) - Fill(_shown));
        float time = Mathf.Max(_fillMin, _fillTime * span);
        _fill = DOTween.To(() => _shown, v => { _shown = v; Draw(false); }, (float)points, time)
            .SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject)
            .OnComplete(() => { _shown = _target; Draw(false); });
    }

    // The medal, the bar and the chests at `_shown` points. A chest is touched only when its state changes (or all, on
    // `force`): its bob would start over otherwise.
    private void Draw(bool force)
    {
        var chests = _quests.Daily.Chests;
        _points.text = UiFormat.N(Mathf.RoundToInt(_shown));
        _bar.Set(Fill(_shown));
        for (int i = 0; i < chests.Count; i++)
        {
            var def = chests[i];
            var state = _opened[i] ? ChestState.Opened : _shown >= def.Points ? ChestState.Ready : ChestState.Locked;
            if (!force && state == _drawn[i]) continue;
            _drawn[i] = state;
            int index = i;
            _chests.Get(i).Set(state, def.Points, (i + 1f) / chests.Count, () => _onChest(index));
        }
    }

    // The bar's fill (0..1) at `points`: the chests stand in equal columns, so it is straight lines between them.
    private float Fill(float points)
    {
        var chests = _quests.Daily.Chests;
        float prevX = 0f, prevPoints = 0f;
        for (int i = 0; i < chests.Count; i++)
        {
            float x = (i + 1f) / chests.Count, p = chests[i].Points;
            if (points <= p) return p > prevPoints ? prevX + (x - prevX) * (points - prevPoints) / (p - prevPoints) : x;
            prevX = x;
            prevPoints = p;
        }
        return 1f;
    }
}
