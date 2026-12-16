using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The top of a run (demo: R.drawHud): one row on the dark band over the field (2026-12-16; nothing of it hangs over the
// field any more). Left, what the hand does: the pause and speed buttons (off in the first-run guide's run,
// TutorialRuntime.LocksRunButtons; the speed button steps x1 / x2, MimicGameManager.ToggleSpeed). Middle, the wave pill:
// "Wave 2/10" over a bar of how much of this wave is beaten (empty in prep, filling as its foes die, full once it is
// cleared). Right, the coins this run has earned. The slime's HP is not up here: it sits under the slime (HudView).
public class HudTopBar : MonoBehaviour
{
    [SerializeField] private TMP_Text _coins;
    [SerializeField] private TMP_Text _waveText;
    // The wave bar's fill (sliced, pivot on its left, as HudRankRow's): as wide as the share beaten of its parent, off at 0.
    [SerializeField] private RectTransform _waveFill;
    // Share of the bar per second the lit part moves at most (screen time), so a kill slides it instead of jumping.
    [SerializeField] private float _waveFillSpeed;
    [SerializeField] private Button _pauseButton;
    [SerializeField] private Button _speedButton;
    [SerializeField] private TMP_Text _speedLabel;

    private MimicGameManager _game;
    private HudMessages _messages;
    private int _shownCoins = -1, _shownWave = -1, _shownCount = -1, _shownSpeed = -1;
    // 1: the buttons show, 0: they are off, -1: not set yet.
    private int _shownButtons = -1;
    // The wave bar: the share beaten (never goes back within a fight, though a summon adds foes) and as drawn.
    private float _beaten, _drawn;

    public void Bind(MimicGameManager game, HudMessages messages)
    {
        _game = game;
        _messages = messages;
        _pauseButton.onClick.AddListener(() => { UiSfx.Play(UiSfx.Tap); game.Pause(); });
        _speedButton.onClick.AddListener(() => { UiSfx.Play(UiSfx.Tap); game.ToggleSpeed(); });
    }

    // coinsFlying: coins sold off the shelf whose picture is still on its way here (HudCoinFly), counted in as they land.
    // dt: screen time.
    public void Tick(RunManager run, int coinsFlying, float dt)
    {
        CoinsAndWave(run, coinsFlying);
        TickWaveBar(run, dt);
        int buttons = TutorialRuntime.LocksRunButtons ? 0 : 1;
        if (buttons != _shownButtons)
        {
            _shownButtons = buttons;
            _pauseButton.gameObject.SetActive(buttons == 1);
            _speedButton.gameObject.SetActive(buttons == 1);
        }
        TickSpeed();
    }

    private void TickWaveBar(RunManager run, float dt)
    {
        if (run.Phase == RunPhase.Prep) _beaten = 0f;
        else if (run.Phase == RunPhase.Fight)
        {
            int left = run.FoesLeft;
            int all = Mathf.Max(run.WaveFoes, left);
            if (all > 0) _beaten = Mathf.Max(_beaten, 1f - (float)left / all);
        }
        // Back to empty at once (a new wave); forward at _waveFillSpeed.
        float drawn = _beaten < _drawn ? _beaten : Mathf.MoveTowards(_drawn, _beaten, _waveFillSpeed * dt);
        if (drawn == _drawn) return;
        _drawn = drawn;
        float w = drawn * ((RectTransform)_waveFill.parent).rect.width;
        if (_waveFill.gameObject.activeSelf != w > 0f) _waveFill.gameObject.SetActive(w > 0f);
        _waveFill.sizeDelta = new Vector2(w, _waveFill.sizeDelta.y);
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
