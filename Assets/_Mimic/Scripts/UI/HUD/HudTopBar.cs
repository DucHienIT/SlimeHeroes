using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The top of a run (demo: R.drawHud), two rows over the corridor's top (the third-person fight's concept, 2026-12-15):
// the coins this run has earned on the left and the wave pill in the middle, then under them the slime's HP bar
// (HudHp, ticked by HudView) with the pause / speed buttons on its right (off in the first-run guide's run,
// TutorialRuntime.LocksRunButtons). The speed button steps x1 / x2 (MimicGameManager.ToggleSpeed).
public class HudTopBar : MonoBehaviour
{
    [SerializeField] private TMP_Text _coins;
    [SerializeField] private TMP_Text _waveText;
    [SerializeField] private Button _pauseButton;
    [SerializeField] private Button _speedButton;
    [SerializeField] private TMP_Text _speedLabel;

    private MimicGameManager _game;
    private HudMessages _messages;
    private int _shownCoins = -1, _shownWave = -1, _shownCount = -1, _shownSpeed = -1;
    // 1: the buttons show, 0: they are off, -1: not set yet.
    private int _shownButtons = -1;

    public void Bind(MimicGameManager game, HudMessages messages)
    {
        _game = game;
        _messages = messages;
        _pauseButton.onClick.AddListener(() => { UiSfx.Play(UiSfx.Tap); game.Pause(); });
        _speedButton.onClick.AddListener(() => { UiSfx.Play(UiSfx.Tap); game.ToggleSpeed(); });
    }

    // coinsFlying: coins sold off the shelf whose picture is still on its way here (HudCoinFly), counted in as they land.
    public void Tick(RunManager run, int coinsFlying)
    {
        CoinsAndWave(run, coinsFlying);
        int buttons = TutorialRuntime.LocksRunButtons ? 0 : 1;
        if (buttons != _shownButtons)
        {
            _shownButtons = buttons;
            _pauseButton.gameObject.SetActive(buttons == 1);
            _speedButton.gameObject.SetActive(buttons == 1);
        }
        TickSpeed();
    }

    private void TickSpeed()
    {
        int speed = _game.Speed;
        if (speed == _shownSpeed) return;
        _shownSpeed = speed;
        _speedLabel.SetText("x{0}", speed);
    }

    private void CoinsAndWave(RunManager run, int coinsFlying)
    {
        int coins = Mathf.Max(0, run.Earned.Coins - coinsFlying);
        if (coins != _shownCoins)
        {
            _shownCoins = coins;
            _coins.SetText("{0}", coins);
        }
        int count = run.WaveCount;
        int wave = Mathf.Min(run.Wave + 1, count);
        if (wave == _shownWave && count == _shownCount) return;
        _shownWave = wave;
        _shownCount = count;
        _waveText.text = _messages.Wave(wave, count);
    }
}
