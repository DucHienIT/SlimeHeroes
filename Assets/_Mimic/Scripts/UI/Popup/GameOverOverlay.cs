using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// End of a run (demo #over, ui.js renderOver), laid out as the pack's Play_Result_Victory / _Defeat:
// the win or lose emblem on its glow, where the run ended, what was earned and unlocked as reward
// tiles, the run's numbers, then HOME, there from the start (the user's call, 2026-12-03: no wait for HOME).
public class GameOverOverlay : UiOverlay
{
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
    // The bubble that names the tile tapped (2026-12-14, the user's call: a tap on a tile says what it is: "Coins", "XP",
    // "Level Up", "Nightmare").
    [SerializeField] private TipBubble _tip;
    // In order: kills, eaten, spits, bosses, merges, evolves, stolen, lost.
    [SerializeField] private TMP_Text[] _statValues;
    // Back to the menu.
    [SerializeField] private Button _home;
    [SerializeField] private CanvasGroup _homeGroup;
    [Header("Motion")]
    // Seconds per turn of the rays.
    [SerializeField] private float _raysTurn;
    // The emblem lands from this scale; it and each tile take _popTime.
    [SerializeField] private float _emblemFrom;
    [SerializeField] private float _popTime;
    // The tiles pop one after another, the first _chipDelay after the panel shows.
    [SerializeField] private float _chipDelay;
    [SerializeField] private float _chipStep;

    private UiRows<GainChip> _chips;
    private bool _played;

    // the run's own win or lose sound plays
    protected override string OpenSfx => null;

    protected override void OnInit()
    {
        _chips = new UiRows<GainChip>(_chipTemplate);
        _home.onClick.AddListener(() => { UiSfx.Play(UiSfx.Tap); Ctx.Game.QuitToMenu(); });
    }

    public void Refresh()
    {
        var run = Ctx.Run;
        _win.SetActive(run.Win);
        _lose.SetActive(!run.Win);
        string where = UiFormat.ChapterLabel(run.ChapterIndex) + " - " + run.Chapter.Name + (run.Hard ? " - Nightmare" : "");
        _sub.text = run.Win ? where : "Fell on wave " + (run.Wave + 1) + " / " + run.Chapter.Waves.Count + "\n<size=88%>" + where + "</size>";

        int n = 0;
        var earned = run.Earned;
        Tile(n++, "Coins").Set(Ctx.Icons.Get("ui", "coin"), "+" + UiFormat.N(earned.Coins), GainChip.Look.Coins, null);
        Tile(n++, "XP").Set(Ctx.Icons.Get("ui", "xp"), "+" + UiFormat.N(earned.Xp), GainChip.Look.Xp, null);
        if (earned.LevelUps.Count > 0)
            Tile(n++, "Level Up").Set(Ctx.Icons.Get("ui", "level"), "Level " + earned.LevelUps[earned.LevelUps.Count - 1], GainChip.Look.LevelUp, "UP!");
        if (run.AnnouncesHard)
            Tile(n++, "Nightmare").Set(Ctx.Icons.Get("ui", "nightmare"), "Nightmare", GainChip.Look.Unlock, "NEW");
        // A chapter opened by this run gets no tile (the user's call, 2026-12-07): the fight's toast says it.
        _chips.Trim(n);
        FitGains();

        var s = run.Stats;
        int[] values = { s.Kills, s.Eaten, s.Spits, s.Bosses, s.Merges, s.Evolves, s.Stolen, s.Lost };
        for (int i = 0; i < _statValues.Length && i < values.Length; i++) _statValues[i].text = UiFormat.N(values[i]);

        if (!_played) PlayIn(n, run.Win);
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

    // Once per show: the emblem lands, the rays start turning, the tiles pop in turn; HOME is there from the start.
    private void PlayIn(int chips, bool win)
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
        _homeGroup.DOKill();
        _homeGroup.alpha = 1f;
        _homeGroup.interactable = true;
        _homeGroup.blocksRaycasts = true;
    }

    private void OnDisable()
    {
        _played = false;
        _rays.DOKill();
    }
}
