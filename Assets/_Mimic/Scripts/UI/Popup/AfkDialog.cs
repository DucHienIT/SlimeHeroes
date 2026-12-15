using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The Auto-Patrol popup (the AFK rewards; laid out after the user's Figma "Patrol (AFK Reward)", 2026-12-14, on the
// pack's PopupDimmed_Offline box; AfkManager): the patrol time ticking to the second, the coins an hour, the pile's
// rewards (each Equipment item, each blueprint stack, the XP, the coins) or an empty chest before Claim takes, the cap,
// then Quick Patrol (its count left today on the corner) and Claim (green with a "!" while it takes; yellow before, a
// tap shows the "No reward yet" bubble over it). The menu opens it once a launch after a long time away
// (MenuScreen.GreetSteps). The Figma's flow: it stays up through everything. Claim shows the rewards popup over it and
// it is back empty, the clock from 0; Quick Patrol opens over it (QuickPatrolDialog) and it is back as that closes.
public class AfkDialog : UiDialog
{
    // "Patrol time: 03h 20m 09s".
    [SerializeField] private TMP_Text _time;
    // "132/h", beside the coin.
    [SerializeField] private TMP_Text _rate;
    [Header("Rewards")]
    // The grid: hidden until Claim takes, the empty chest in its place.
    [SerializeField] private GameObject _itemsBlock;
    [SerializeField] private GainChip _itemTemplate;
    [SerializeField] private GameObject _empty;
    // "Max patrol time: 12h" and the line under it.
    [SerializeField] private TMP_Text _cap;
    [Header("Buttons")]
    [SerializeField] private Button _claim;
    [SerializeField] private Image _claimBg;
    [SerializeField] private TMP_Text _claimLabel;
    [SerializeField] private GameObject _claimBadge;
    // "No reward yet": the bubble over Claim, a tap on it before it takes (the Figma's tooltip).
    [SerializeField] private RectTransform _claimTip;
    [SerializeField] private Button _quick;
    // The Quick Patrols left today, on the button's corner; hidden at none.
    [SerializeField] private GameObject _quickBadge;
    [SerializeField] private TMP_Text _quickCount;
    [Header("Look")]
    // Claim: green while it takes, yellow before (still tappable: it says why not).
    [SerializeField] private Sprite _claimReady;
    [SerializeField] private Sprite _claimIdle;
    [SerializeField] private Color _claimLabelReady;
    [SerializeField] private Color _claimLabelIdle;
    [Header("Motion")]
    [SerializeField] private float _popTime;
    [SerializeField] private float _tileDelay;
    [SerializeField] private float _tileStep;
    // How long the "No reward yet" bubble stays.
    [SerializeField] private float _tipHold;

    private UiRows<GainChip> _items;
    private int _shownMinutes = -1;
    private int _shownSeconds = -1;
    private int _shownTiles;
    private int _shownQuick = -1;
    private float _tick;

    protected override void OnInit()
    {
        _items = new UiRows<GainChip>(_itemTemplate);
        _claim.onClick.AddListener(OnClaim);
        _quick.onClick.AddListener(OnQuick);
    }

    // onClosed: the menu's greeting goes on.
    public void Show(Action onClosed)
    {
        _shownMinutes = -1;
        _shownSeconds = -1;
        _shownTiles = 0;
        _shownQuick = -1;
        HideTip();
        Refresh(true);
        Ctx.Dialogs.Open(this, onClosed);
    }

    // The time ticks by the second, the badge follows the Quick Patrols (spent over it, or a new day); the rest follows
    // the pile's minutes.
    private void Update()
    {
        _tick -= Time.unscaledDeltaTime;
        if (_tick > 0f) return;
        _tick = 0.2f;
        var afk = Ctx.Afk;
        if (afk.Minutes != _shownMinutes) Refresh(false);
        else
        {
            ShowTime(afk.Elapsed);
            ShowQuick(afk.QuickLeft, false);
        }
    }

    private void ShowTime(TimeSpan elapsed)
    {
        int secs = (int)elapsed.TotalSeconds;
        if (secs == _shownSeconds) return;
        _shownSeconds = secs;
        _time.text = "Patrol time: " + UiFormat.Hi(Clock(secs));
    }

    private void ShowQuick(int left, bool opening)
    {
        if (left == _shownQuick) return;
        _shownQuick = left;
        _quickCount.text = left.ToString();
        Badge(_quickBadge, left > 0, opening);
    }

    // "03h 20m 09s".
    private static string Clock(int secs) =>
        (secs / 3600).ToString("00") + "h " + (secs / 60 % 60).ToString("00") + "m " + (secs % 60).ToString("00") + "s";

    // "45m", "8h", "12h 30m".
    private static string Duration(int minutes)
    {
        int h = minutes / 60, m = minutes % 60;
        if (h == 0) return m + "m";
        return m == 0 ? h + "h" : h + "h " + m + "m";
    }

    private void Refresh(bool opening)
    {
        var afk = Ctx.Afk;
        _shownMinutes = afk.Minutes;
        bool ready = afk.Ready;
        ShowTime(afk.Elapsed);
        _rate.text = UiFormat.N(afk.CoinsPerHour) + "/h";
        _cap.text = "Max patrol time: " + UiFormat.Hi(Duration(afk.CapMinutes)) + "\nLater chapters give better rewards.";

        // what Claim takes: the items, the blueprints' stacks, the XP, the coins (none before it takes)
        int tiles = ready ? FillTiles(afk) : 0;
        for (int i = 0; i < tiles; i++)
        {
            // a tile that came in while the popup is up pops in; on opening they pop one by one
            if (i < _shownTiles && !opening) continue;
            var t = _items.Get(i).transform;
            t.DOKill();
            t.localScale = Vector3.zero;
            t.DOScale(1f, _popTime).SetDelay(opening ? _tileDelay + i * _tileStep : 0f).SetEase(Ease.OutBack)
                .SetUpdate(true).SetLink(gameObject);
        }
        _items.Trim(tiles);
        _shownTiles = tiles;
        _itemsBlock.SetActive(tiles > 0);
        _empty.SetActive(tiles == 0);

        _claimBg.sprite = ready ? _claimReady : _claimIdle;
        _claimLabel.color = ready ? _claimLabelReady : _claimLabelIdle;
        Badge(_claimBadge, ready, opening);
        if (ready) HideTip();
        ShowQuick(afk.QuickLeft, opening);
        if (!opening) LayoutRebuilder.ForceRebuildLayoutImmediate(Panel);
    }

    private int FillTiles(AfkManager afk)
    {
        var ids = afk.Items;
        var blueprints = afk.Blueprints;
        var equipment = Ctx.Equipment.Service;
        int n = 0;
        for (int i = 0; i < ids.Count; i++)
        {
            var chip = _items.Get(n++);
            var info = equipment.GetInfo(ids[i]);
            string rarity = info != null ? info.Rarity.ToString() : "";
            equipment.LoadIcon(ids[i], icon => chip.Set(icon, rarity, GainChip.Look.Equipment, null));
        }
        for (int i = 0; i < blueprints.Count; i++)
            _items.Get(n++).Set(Ctx.Equipment.BlueprintIcon(blueprints[i].Type), "+" + UiFormat.N(blueprints[i].Count),
                GainChip.Look.Equipment, null);
        int xp = afk.Xp, coins = afk.Coins;
        if (xp > 0) _items.Get(n++).Set(Ctx.Icons.Get("ui", "xp"), "+" + UiFormat.N(xp), GainChip.Look.Xp, null);
        if (coins > 0) _items.Get(n++).Set(Ctx.Icons.Get("ui", "coin"), "+" + UiFormat.N(coins), GainChip.Look.Coins, null);
        return n;
    }

    // A badge that comes up while the popup is up pops in.
    private void Badge(GameObject badge, bool on, bool opening)
    {
        if (on && !badge.activeSelf && !opening) UiTween.Pop(badge.transform, _popTime);
        badge.SetActive(on);
    }

    // Before it takes, the bubble over Claim says so and goes by itself; once it takes, Claim pays, the rewards popup
    // shows what came in over this one, and this one is already empty behind it.
    private void OnClaim()
    {
        var afk = Ctx.Afk;
        if (!afk.Ready)
        {
            UiSfx.Play(UiSfx.Denied);
            ShowTip();
            return;
        }
        int coins = afk.Coins, xp = afk.Xp;
        var gear = new List<string>(afk.Items);
        var blueprints = new List<BlueprintGain>(afk.Blueprints);
        if (!afk.Claim()) return;
        Refresh(false);
        Ctx.Dialogs.Rewards.ShowOver(coins, gear, blueprints, xp);
    }

    private void ShowTip()
    {
        DOTween.Kill(_claimTip);
        _claimTip.gameObject.SetActive(true);
        _claimTip.localScale = Vector3.zero;
        DOTween.Sequence().SetId(_claimTip).SetUpdate(true).SetLink(gameObject)
            .Append(_claimTip.DOScale(1f, _popTime).SetEase(Ease.OutBack))
            .AppendInterval(_tipHold)
            .Append(_claimTip.DOScale(0f, _popTime * 0.6f).SetEase(Ease.InBack))
            .OnComplete(HideTip);
    }

    private void HideTip()
    {
        DOTween.Kill(_claimTip);
        _claimTip.gameObject.SetActive(false);
    }

    // Quick Patrol opens over this popup, which is back as it closes.
    private void OnQuick()
    {
        UiSfx.Play(UiSfx.Tap);
        HideTip();
        Ctx.Dialogs.QuickPatrol.Show();
    }

    private void OnDisable() => DOTween.Kill(_claimTip);
}
