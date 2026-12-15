using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Quests tab: the daily quests (2026-12-01, the user's call; they replaced the demo's lifetime quests). The time to the
// next draw (0h UTC), the point track with its chests, then the day's quests: ready first, claimed last.
public class QuestPage : MenuPage
{
    // Seconds the list takes to ease back to the top on a claim.
    private const float ScrollBackTime = 0.3f;

    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private TMP_Text _timer;
    [SerializeField] private DailyTrack _track;
    [SerializeField] private QuestRow _rowTemplate;
    [SerializeField] private CoinBurst _burst;

    private UiRows<QuestRow> _rows;
    private readonly List<int> _order = new List<int>();
    private int _shownMinutes = -1;
    // The CLAIM buttons a claim pays through (world position and the quest's points), kept while it runs: the Refresh it
    // brings pours the points from them into the track's medal instead of showing them at once.
    private readonly List<PointSource> _sources = new List<PointSource>();
    private readonly Vector3[] _corners = new Vector3[4];
    private bool _claiming;

    protected override void OnInit()
    {
        _rows = new UiRows<QuestRow>(_rowTemplate);
        // A scroll closes the chest bubble: it stands over the viewport and would not follow its chest.
        _scroll.onValueChanged.AddListener(_ => _track.HideHolds());
    }

    protected override void OnShown()
    {
        _scroll.verticalNormalizedPosition = 1f;
        _shownMinutes = -1;
        _track.Snap();
    }

    private void Update()
    {
        if (Ctx == null) return;
        var left = Ctx.Quests.UntilReset;
        int minutes = (int)left.TotalMinutes;
        if (minutes == _shownMinutes) return;
        _shownMinutes = minutes;
        _timer.text = "New quests in " + UiFormat.Hi(minutes >= 60 ? minutes / 60 + "h " + minutes % 60 + "m" : Mathf.Max(1, minutes) + "m");
    }

    public override void Refresh()
    {
        var manager = Ctx.Quests;
        _track.Set(manager, OpenChest, _claiming ? _sources : null);
        _order.Clear();
        foreach (var want in new[] { QuestState.Ready, QuestState.Running, QuestState.Done })
            for (int i = 0; i < manager.TodayCount; i++)
            {
                var q = manager.TodayAt(i);
                if (q != null && manager.StateOf(q) == want) _order.Add(i);
            }
        for (int r = 0; r < _order.Count; r++)
        {
            int index = _order[r];
            var q = manager.TodayAt(index);
            _rows.Get(r).Set(q, manager.Progress(q), manager.StateOf(q), ClaimAll);
        }
        _rows.Trim(_order.Count);
    }

    protected override void Cascade(List<Transform> into)
    {
        into.Add(_track.transform);
        _rows.AddShown(into);
    }

    // Any ready quest's CLAIM claims every ready one: their coins all burst from the button tapped, their points pour from
    // every button that paid them into the track's medal (PointFly; 2026-12-14, the user's call: first from the tapped one
    // only) and toast. The buttons' places are read before the claim, which sorts the rows again. A list scrolled down
    // eases back to the top, so the medal is in view.
    private void ClaimAll(QuestRow row)
    {
        var anchor = row.BurstAnchor;
        ReadSources(row);
        _claiming = true;
        int points = Ctx.Quests.ClaimAll(out int coins);
        _claiming = false;
        if (points <= 0) return;
        UiSfx.Play(coins > 0 ? UiSfx.Coins : UiSfx.Upgrade);
        if (coins > 0) _burst.Play(anchor, coins);
        if (_scroll.verticalNormalizedPosition < 0.99f)
        {
            _scroll.StopMovement();
            _scroll.DOVerticalNormalizedPos(1f, ScrollBackTime).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
        }
        Ctx.Toast.Show("+" + UiFormat.Hi(UiFormat.N(points)) + " points", false);
    }

    // Every ready quest's CLAIM button (it is about to be claimed) and what the quest pays. A ready quest scrolled out of
    // the list has no button to pour from: its points come from the one tapped.
    private void ReadSources(QuestRow tapped)
    {
        _sources.Clear();
        var quests = Ctx.Quests;
        _scroll.viewport.GetWorldCorners(_corners);
        int tappedAt = -1, hidden = 0;
        for (int r = 0; r < _order.Count; r++)
        {
            var q = quests.TodayAt(_order[r]);
            if (q == null || quests.StateOf(q) != QuestState.Ready) continue;
            var button = _rows.Get(r);
            Vector3 at = button.BurstAnchor.position;
            if (button == tapped) tappedAt = _sources.Count;
            else if (at.y < _corners[0].y || at.y > _corners[1].y)
            {
                hidden += q.Points;
                continue;
            }
            _sources.Add(new PointSource { From = at, Points = q.Points });
        }
        if (hidden == 0 || tappedAt < 0) return;
        var own = _sources[tappedAt];
        own.Points += hidden;
        _sources[tappedAt] = own;
    }

    // A ready chest opens every ready one, and the rewards popup shows what they gave: coins, Equipment, blueprints
    // (2026-12-07, the user's call; a coin burst from the chest before); a locked one shows what it holds in a bubble
    // over it (2026-12-11, the user's call; a toast line before). The bar still filling is not the day's points yet: its
    // chests wait for it.
    private void OpenChest(int i)
    {
        if (_track.Filling) return;
        var quests = Ctx.Quests;
        if (quests.ChestStateOf(i) == ChestState.Locked)
        {
            UiSfx.Play(UiSfx.Tap);
            _track.ShowHolds(i, Ctx);
            return;
        }
        _track.HideHolds();
        var pay = new DailyChestPay();
        if (!quests.OpenAllChests(new Rng(), pay)) return;
        Ctx.Dialogs.Rewards.ShowOver(pay.Coins, pay.Gear, pay.Blueprints);
    }
}
