using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// End of a run (demo #over, ui.js renderOver). Since 2026-12-17 (the user's call: "sửa luôn UX cho popup này", it read as
// the old game: the pack's Play_Result_Victory with its crown ribbon, reward tiles and an icon grid) a basic popup with
// the slime sitting on its title band, happy on a win, worried on a loss, on a soft glow: the band says "Victory!" or
// "Defeated", a dark pill says where the run ended, then what it earned as labelled rows (the coins counting up, and
// "Nightmare unlocked!" when this win opened it), the run's numbers as a labelled two-column list counting up, and
// Home, there from the start (the user's call, 2026-12-03: no wait for Home).
public class GameOverOverlay : UiOverlay
{
    [SerializeField] private RectTransform _hero;
    [SerializeField] private Image _slime;
    [SerializeField] private Sprite _winSlime;
    [SerializeField] private Sprite _loseSlime;
    [SerializeField] private Image _glow;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _where;
    [SerializeField] private TMP_Text _coins;
    // The Nightmare row: shown when this win opened Nightmare (RunManager.AnnouncesHard).
    [SerializeField] private GameObject _nightmare;
    // In order: kills, looted, damage, bosses, merges, evolves, stolen, lost.
    [SerializeField] private TMP_Text[] _statValues;
    // Back to the menu.
    [SerializeField] private Button _home;
    [Header("Words")]
    [SerializeField] private string _winTitle = "Victory!";
    [SerializeField] private string _loseTitle = "Defeated";
    [Header("Look")]
    [SerializeField] private Color _winGlow;
    [SerializeField] private Color _loseGlow;
    [Header("Motion")]
    // The slime lands from this scale over _popTime, then the glow behind it breathes.
    [SerializeField] private float _heroFrom = 0.5f;
    [SerializeField] private float _popTime = 0.35f;
    [SerializeField] private float _glowBreathe = 1.6f;
    [SerializeField] private float _glowScale = 1.08f;
    // The numbers count up from 0 over _countTime, the coins first (_countDelay in), each stat _statStep after the last.
    [SerializeField] private float _countDelay = 0.25f;
    [SerializeField] private float _countTime = 0.8f;
    [SerializeField] private float _statStep = 0.05f;

    private readonly float[] _values = new float[8];
    private bool _played;

    // the run's own win or lose sound plays
    protected override string OpenSfx => null;

    protected override void OnInit()
    {
        _home.onClick.AddListener(() => { UiSfx.Play(UiSfx.Tap); Ctx.Game.QuitToMenu(); });
    }

    public void Refresh()
    {
        var run = Ctx.Run;
        _slime.sprite = run.Win ? _winSlime : _loseSlime;
        _glow.color = run.Win ? _winGlow : _loseGlow;
        _title.text = run.Win ? _winTitle : _loseTitle;
        string chapter = UiFormat.ChapterLabel(run.ChapterIndex);
        string hard = run.Hard ? " - Nightmare" : "";
        _where.text = run.Win
            ? chapter + " - " + run.Chapter.Name + hard
            : chapter + hard + " - Wave " + (run.Wave + 1) + "/" + run.Chapter.Waves.Count;
        // A chapter opened by this run gets no row (the user's call, 2026-12-07): the fight's toast says it.
        _nightmare.SetActive(run.AnnouncesHard);

        var s = run.Stats;
        _values[0] = s.Kills; _values[1] = s.Eaten; _values[2] = s.Dmg; _values[3] = s.Bosses;
        _values[4] = s.Merges; _values[5] = s.Evolves; _values[6] = s.Stolen; _values[7] = s.Lost;
        if (!_played) PlayIn(run.Earned.Coins);
        else Settle(run.Earned.Coins);
    }

    // Once per show: the slime lands on the band, the glow breathes, the coins and the numbers count up.
    private void PlayIn(int coins)
    {
        _played = true;
        _hero.DOKill();
        _hero.localScale = Vector3.one * _heroFrom;
        _hero.DOScale(1f, _popTime).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        var glow = _glow.transform;
        glow.DOKill();
        glow.localScale = Vector3.one;
        glow.DOScale(_glowScale, _glowBreathe / 2f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);
        Count(_coins, coins, "+", _countDelay);
        for (int i = 0; i < _statValues.Length && i < _values.Length; i++)
            Count(_statValues[i], _values[i], "", _countDelay + (i + 1) * _statStep);
    }

    // A Refresh while it is up shows the numbers as they are, with no count.
    private void Settle(int coins)
    {
        _coins.DOKill();
        _coins.text = "+" + UiFormat.N(coins);
        for (int i = 0; i < _statValues.Length && i < _values.Length; i++)
        {
            _statValues[i].DOKill();
            _statValues[i].text = UiFormat.N(_values[i]);
        }
    }

    private void Count(TMP_Text text, float to, string prefix, float delay)
    {
        text.DOKill();
        text.text = prefix + "0";
        if (to <= 0f) return;
        float v = 0f;
        DOTween.To(() => v, x => { v = x; text.text = prefix + UiFormat.N(x); }, to, _countTime)
            .SetDelay(delay).SetEase(Ease.OutCubic).SetTarget(text).SetUpdate(true).SetLink(gameObject);
    }

    private void OnDisable()
    {
        _played = false;
        _glow.transform.DOKill();
    }
}
