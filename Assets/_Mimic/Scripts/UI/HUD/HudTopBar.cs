using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The bar across the top of a run (demo: R.drawHud): the coins this run has earned on the left, the wave line in the
// middle, and the speed / pause buttons (off in the first-run guide's run, TutorialRuntime.LocksRunButtons). The
// Mimic's HP is on the belly, under the stats bar (MimicHpView).
// x2 is paid with a rewarded ad (the user's call, 2026-12-11; MimicGameManager.SpeedLocked): while it is shut the speed
// button reads "x2" with the video badge, and a tap shows the ad (AdsManager, placement RV_Speed; a fight is held
// meanwhile, as HudHaste's, since the ad sends the app to the background). Watched to its reward, x2 is on and open for
// Rules.Meta.SpeedAdMinutes; the tag under the button counts the time left. An ad that did not show or was skipped
// leaves it, with the toast.
public class HudTopBar : MonoBehaviour
{
    private const string SpeedPlacement = "RV_Speed";

    [SerializeField] private TMP_Text _coins;
    [SerializeField] private TMP_Text _waveText;
    [SerializeField] private Button _pauseButton;
    [SerializeField] private Button _speedButton;
    [SerializeField] private TMP_Text _speedLabel;
    // On the speed button while x2 is shut: its ad.
    [SerializeField] private GameObject _speedAd;
    // Under the speed button while x2 is open: the time it has left.
    [SerializeField] private GameObject _speedTag;
    [SerializeField] private TMP_Text _speedTagText;

    private MimicGameManager _game;
    private HudMessages _messages;
    private int _shownCoins = -1, _shownWave = -1, _shownCount = -1, _shownSpeed = -1;
    // 1: the buttons show, 0: they are off, -1: not set yet.
    private int _shownButtons = -1;
    // x2 shut (1) or open (0), -1: not set yet; the time left as last shown (minutes, or seconds in the last minute: -n).
    private int _shownLocked = -1, _shownLeft = int.MinValue;
    // x2's ad is on screen: the button takes no second tap. _holding: this bar holds the fight meanwhile.
    private bool _asking, _holding;

    public void Bind(MimicGameManager game, HudMessages messages)
    {
        _game = game;
        _messages = messages;
        _pauseButton.onClick.AddListener(() => { UiSfx.Play(UiSfx.Tap); game.Pause(); });
        _speedButton.onClick.AddListener(OnSpeed);
    }

    // x2 open: x1 / x2 at once; shut: its ad first.
    private void OnSpeed()
    {
        if (_asking) return;
        UiSfx.Play(UiSfx.Tap);
        if (!_game.SpeedLocked)
        {
            _game.ToggleSpeed();
            return;
        }
        // The Rapid Fire booster's ad or burst holds the run (HudHaste): not now.
        if (_game.Held) return;
        var ads = AdsManager.Instance;
        if (ads == null)
        {
            NoAd();
            return;
        }
        _asking = true;
        if (_game.Phase == RunPhase.Fight)
        {
            _holding = true;
            _game.Hold(true);
        }
        ads.ShowRewardedAd(OnSpeedEarned, OnSpeedRefused, SpeedPlacement);
    }

    // Exactly one of the two comes back, maybe inside the call (AdsManager).
    private void OnSpeedEarned()
    {
        Release();
        _game.UnlockSpeed();
    }

    private void OnSpeedRefused()
    {
        Release();
        NoAd();
    }

    private void Release()
    {
        _asking = false;
        if (!_holding) return;
        _holding = false;
        _game.Hold(false);
    }

    private void NoAd() => _game.UI.Toast.Show(_messages.HasteNoAd, true);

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

    // Shut, the button offers x2 for the ad; open, it reads the speed and the tag under it the time left.
    private void TickSpeed()
    {
        bool locked = _game.SpeedLocked;
        int speed = locked ? 2 : _game.Speed;
        if (speed != _shownSpeed)
        {
            _shownSpeed = speed;
            _speedLabel.SetText("x{0}", speed);
        }
        if ((locked ? 1 : 0) != _shownLocked)
        {
            _shownLocked = locked ? 1 : 0;
            _speedAd.SetActive(locked);
            _shownLeft = int.MinValue;
        }
        var left = _game.SpeedLeft;
        bool timed = !locked && left > System.TimeSpan.Zero;
        if (_speedTag.activeSelf != timed) _speedTag.SetActive(timed);
        if (!timed) return;
        // Whole minutes, rounded up; the last minute in seconds.
        int shown = left.TotalSeconds > 60 ? Mathf.CeilToInt((float)left.TotalMinutes) : -Mathf.CeilToInt((float)left.TotalSeconds);
        if (shown == _shownLeft) return;
        _shownLeft = shown;
        if (shown > 0) _speedTagText.SetText(_messages.SpeedMinutes, shown);
        else _speedTagText.SetText(_messages.SpeedSeconds, -shown);
    }

    private void CoinsAndWave(RunManager run, int coinsFlying)
    {
        int coins = Mathf.Max(0, run.Earned.Coins - coinsFlying);
        if (coins != _shownCoins)
        {
            _shownCoins = coins;
            _coins.SetText("{0}", coins);
        }
        // A Tower floor is one wave: its line is the floor's number alone.
        int count = run.IsTower ? 0 : run.WaveCount;
        int wave = run.IsTower ? run.Floor : Mathf.Min(run.Wave + 1, count);
        if (wave == _shownWave && count == _shownCount) return;
        _shownWave = wave;
        _shownCount = count;
        _waveText.text = run.IsTower ? _messages.Floor(wave) : _messages.Wave(wave, count);
    }
}
