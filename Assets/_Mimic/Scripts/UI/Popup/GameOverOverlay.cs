using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// End of a run (demo #over, ui.js renderOver), laid out as the pack's Play_Result_Victory / _Defeat:
// the win or lose emblem on its glow, where the run ended, what was earned and unlocked as reward
// tiles, the run's numbers, then x2 COINS (from chapter Meta.DoubleFromChapter) and HOME, both at once (the user's
// call, 2026-12-03: no wait for HOME).
public class GameOverOverlay : UiOverlay
{
    private const string Placement = "RV_DoubleCoins";

    [SerializeField] private RectTransform _emblem;
    [SerializeField] private GameObject _win;
    [SerializeField] private GameObject _lose;
    // The win emblem's light rays, turning while the panel is up.
    [SerializeField] private RectTransform _rays;
    [SerializeField] private TMP_Text _sub;
    [SerializeField] private GainChip _chipTemplate;
    // The tiles' list (the user's call, 2026-12-10: a big win pushed HOME off the screen): as tall as its tiles, up to
    // _maxGainsHeight (two rows); past that the tiles scroll.
    [SerializeField] private ScrollRect _gains;
    [SerializeField] private LayoutElement _gainsSize;
    [SerializeField] private float _maxGainsHeight;
    // The bubble that names the tile tapped (2026-12-14, the user's call: a tap on a tile says what it is: the gear's name, the blueprint's,
    // "Coins", "XP", "Level Up", "Nightmare").
    [SerializeField] private TipBubble _tip;
    // In order: kills, eaten, spits, bosses, merges, evolves, stolen, lost.
    [SerializeField] private TMP_Text[] _statValues;
    // Pays the run's coins once more once a rewarded ad is watched to its reward (AdsManager, placement
    // RV_DoubleCoins); fades out once taken, left out when it is not on offer (RunManager.DoubleOffered: chapter 1,
    // or no coin earned).
    [SerializeField] private Button _double;
    [SerializeField] private CanvasGroup _doubleGroup;
    // Back to the menu. A button fades in and out in its own slot, so HOME never moves.
    [SerializeField] private Button _home;
    [SerializeField] private CanvasGroup _homeGroup;
    [Header("Tower")]
    // On a won Tower floor: on to the next one (RunManager.TowerProceed; free unless the rules charge a continue, then the
    // wait for the next ticket when there is none). Off otherwise.
    [SerializeField] private Button _proceed;
    [SerializeField] private TMP_Text _proceedLabel;
    [Header("Motion")]
    // Seconds per turn of the rays.
    [SerializeField] private float _raysTurn;
    // The emblem lands from this scale; it and each tile take _popTime.
    [SerializeField] private float _emblemFrom;
    [SerializeField] private float _popTime;
    // The tiles pop one after another, the first _chipDelay after the panel shows.
    [SerializeField] private float _chipDelay;
    [SerializeField] private float _chipStep;
    // Seconds of a button's fade in or out.
    [SerializeField] private float _buttonFade;
    // The coins tile punches by this much when the x2 is taken.
    [SerializeField] private float _coinPunch;

    private UiRows<GainChip> _chips;
    private bool _played;
    // The ad is on screen: the x2 takes no second tap.
    private bool _asking;

    // the run's own win or lose sound plays
    protected override string OpenSfx => null;

    protected override void OnInit()
    {
        _chips = new UiRows<GainChip>(_chipTemplate);
        _double.onClick.AddListener(OnDouble);
        _home.onClick.AddListener(() => { UiSfx.Play(UiSfx.Tap); Ctx.Game.QuitToMenu(); });
        if (_proceed != null) _proceed.onClick.AddListener(OnProceed);
    }

    // The next Tower floor, with this build. Free unless the rules charge a continue: only then can a refusal be about a ticket
    // (a second tap on a button already pressed is refused too, the fight is on, and says nothing).
    private void OnProceed()
    {
        UiSfx.Play(UiSfx.Tap);
        if (!Ctx.Game.TowerProceed() && !Ctx.Run.CanPayContinue) Ctx.Toast.Show("No ticket right now", true);
    }

    // The proceed button: shown on a won floor. A floor of a going climb is free (TowerRules.ContinueTickets 0), so it is
    // live with no ticket in store; it greys and says when the next ticket comes only if the rules charge a continue and there is none.
    private void RefreshProceed(RunManager run)
    {
        if (_proceed == null) return;
        bool show = run.IsTower && run.TowerCleared;
        _proceed.gameObject.SetActive(show);
        if (!show) return;
        bool can = run.CanPayContinue;
        _proceed.interactable = can;
        if (_proceedLabel != null)
            _proceedLabel.text = can ? "Next Battle" : "Next ticket in " + DailyLoginDialog.Countdown(Ctx.Tower.UntilNext);
    }

    public void Refresh()
    {
        var run = Ctx.Run;
        _win.SetActive(run.Win);
        _lose.SetActive(!run.Win);
        string where = UiFormat.ChapterLabel(run.ChapterIndex) + " - " + run.Chapter.Name + (run.Hard ? " - Nightmare" : "");
        if (run.IsTower)
            _sub.text = (run.Win ? "Floor " + run.Floor + " cleared!" : "Fell on floor " + run.Floor) + "\n<size=88%>Endless Dungeon - " + run.Chapter.Name
                + " - Tickets " + Ctx.Tower.Tickets + "/" + Ctx.Tower.MaxTickets + "</size>";
        else
            _sub.text = run.Win ? where : "Fell on wave " + (run.Wave + 1) + " / " + run.Chapter.Waves.Count + "\n<size=88%>" + where + "</size>";
        RefreshProceed(run);

        int n = 0;
        var earned = run.Earned;
        // A Tower climb is one run over many floors: the result shows THIS floor's coins, gear and stats (the x2 doubles the floor's
        // coins alone), not the climb's total, whose gear tiles would pile up a row every five floors.
        int coins = run.IsTower ? run.FloorCoins : earned.Coins;
        Tile(n++, "Coins").Set(Ctx.Icons.Get("ui", "coin"), "+" + UiFormat.N(coins), GainChip.Look.Coins, null);
        // The Tower pays no XP (TowerRules.XpBase): no tile for it there.
        int xp = run.IsTower ? run.FloorXp : earned.Xp;
        if (!run.IsTower || xp > 0) Tile(n++, "XP").Set(Ctx.Icons.Get("ui", "xp"), "+" + UiFormat.N(xp), GainChip.Look.Xp, null);
        if (earned.LevelUps.Count > 0)
            Tile(n++, "Level Up").Set(Ctx.Icons.Get("ui", "level"), "Level " + earned.LevelUps[earned.LevelUps.Count - 1], GainChip.Look.LevelUp, "UP!");
        if (run.AnnouncesHard)
            Tile(n++, "Nightmare").Set(Ctx.Icons.Get("ui", "nightmare"), "Nightmare", GainChip.Look.Unlock, "NEW");
        // A chapter opened by this run gets no tile (the user's call, 2026-12-07): the fight's toast says it.
        var equipment = Ctx.Equipment.Service;
        for (int i = run.IsTower ? run.FloorGearFrom : 0; i < earned.Equipment.Count; i++)
        {
            var gain = earned.Equipment[i];
            var info = equipment.GetInfo(gain.Id);
            if (info == null) continue;
            var chip = Tile(n++, info.Name);
            equipment.LoadIcon(gain.Id, icon => chip.Set(icon, info.Rarity.ToString(), GainChip.Look.Equipment, GainTag(gain.Kind)));
        }
        for (int i = run.IsTower ? run.FloorBlueprintsFrom : 0; i < earned.Blueprints.Count; i++)
        {
            var bp = earned.Blueprints[i];
            var chip = Tile(n++, Ctx.Equipment.BlueprintName(bp.Type));
            chip.Set(Ctx.Equipment.BlueprintIcon(bp.Type), "+" + UiFormat.N(bp.Count), GainChip.Look.Equipment, null);
        }
        _chips.Trim(n);
        FitGains();

        var s = run.ResultStats();
        int[] values = { s.Kills, s.Eaten, s.Spits, s.Bosses, s.Merges, s.Evolves, s.Stolen, s.Lost };
        for (int i = 0; i < _statValues.Length && i < values.Length; i++) _statValues[i].text = UiFormat.N(values[i]);

        if (!_played) PlayIn(n, run.Win, run.DoubleOffered);
    }

    // A tile that says `name` when tapped (set every time: a pooled one keeps the last it had).
    private GainChip Tile(int i, string name)
    {
        var chip = _chips.Get(i);
        chip.Named(name, NameChip);
        return chip;
    }

    // A tap on a tile: its name in a bubble over it (a second tap on it closes the bubble).
    private void NameChip(GainChip chip)
    {
        UiSfx.Play(UiSfx.Tap);
        _tip.Show(chip.Name, (RectTransform)chip.transform, Panel);
    }

    // The tiles are laid out before the list is measured (as ChestDialog.FitList); the panel settles around the list
    // at the next layout pass.
    private void FitGains()
    {
        var content = _gains.content;
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        _gainsSize.preferredHeight = Mathf.Min(content.rect.height, _maxGainsHeight);
    }

    // Once per show: the emblem lands, the rays start turning, the tiles pop in turn; the x2 (when on offer) and HOME
    // are there from the start.
    private void PlayIn(int chips, bool win, bool canDouble)
    {
        _played = true;
        _emblem.DOKill();
        _emblem.localScale = Vector3.one * _emblemFrom;
        _emblem.DOScale(1f, _popTime).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        _rays.DOKill();
        _rays.localRotation = Quaternion.identity;
        if (win)
            _rays.DORotate(new Vector3(0f, 0f, -360f), _raysTurn, RotateMode.FastBeyond360)
                .SetEase(Ease.Linear).SetLoops(-1).SetUpdate(true).SetLink(gameObject);
        for (int i = 0; i < chips; i++)
        {
            var tile = _chips.Get(i).transform;
            tile.DOKill();
            tile.localScale = Vector3.zero;
            tile.DOScale(1f, _popTime).SetDelay(_chipDelay + i * _chipStep).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }
        // The list starts on its first row.
        _gains.StopMovement();
        _gains.content.anchoredPosition = Vector2.zero;
        // Set here, while the panel is still fading in, so HOME never moves later.
        _double.gameObject.SetActive(canDouble);
        Fade(_doubleGroup, canDouble, 0f, 0f);
        Fade(_homeGroup, true, 0f, 0f);
    }

    // The x2 shows a rewarded ad and pays only once it was watched to its reward. An ad that did not show or was
    // skipped leaves the x2 there, with the menu toast.
    private void OnDouble()
    {
        if (_asking) return;
        UiSfx.Play(UiSfx.Tap);
        var ads = AdsManager.Instance;
        if (ads == null)
        {
            NoAd();
            return;
        }
        _asking = true;
        Taps(_doubleGroup, false);
        ads.ShowRewardedAd(OnDoubleEarned, OnDoubleRefused, Placement);
    }

    private void OnDoubleRefused()
    {
        _asking = false;
        if (!Visible) return;
        Taps(_doubleGroup, true);
        NoAd();
    }

    private void NoAd() => Ctx.Toast.Show("No video right now, try again", true);

    private void OnDoubleEarned()
    {
        _asking = false;
        if (!Ctx.Game.DoubleRunCoins()) return;
        UiSfx.Play(UiSfx.Coins);
        Fade(_doubleGroup, false, 0f, _buttonFade);
        // Refresh already wrote the doubled amount (the run's StateChanged)
        var coins = _chips.Get(0).transform;
        coins.DOKill();
        coins.localScale = Vector3.one;
        coins.DOPunchScale(Vector3.one * _coinPunch, _popTime, 6, 0.5f).SetUpdate(true).SetLink(gameObject);
    }

    // A button shows or hides in its own slot, its alpha over `time` after `delay`. It takes taps from the moment
    // its fade in starts, and none from the moment it starts hiding.
    private void Fade(CanvasGroup group, bool show, float delay, float time)
    {
        group.DOKill();
        if (!show) Taps(group, false);
        if (time <= 0f && delay <= 0f)
        {
            group.alpha = show ? 1f : 0f;
            if (show) Taps(group, true);
            return;
        }
        var fade = group.DOFade(show ? 1f : 0f, time).SetDelay(delay).SetUpdate(true).SetLink(gameObject);
        if (show) fade.OnStart(() => Taps(group, true));
    }

    private static void Taps(CanvasGroup group, bool on)
    {
        group.interactable = on;
        group.blocksRaycasts = on;
    }

    private void OnDisable()
    {
        _played = false;
        _asking = false;
        _rays.DOKill();
    }

    private static string GainTag(EquipmentGainKind kind) =>
        kind == EquipmentGainKind.FirstWin ? "FIRST" : kind == EquipmentGainKind.PerfectWin ? "PERFECT" : null;
}
