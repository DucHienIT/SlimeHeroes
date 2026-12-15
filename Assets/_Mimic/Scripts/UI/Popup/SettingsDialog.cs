using UnityEngine;

// Settings (demo Menu.showSettings): sound, music and vibration switches (GameSettings), nothing else.
public class SettingsDialog : UiDialog
{
    [SerializeField] private UiSwitch _sfx;
    [SerializeField] private UiSwitch _music;
    [SerializeField] private UiSwitch _haptic;

    protected override void OnInit()
    {
        _sfx.Button.onClick.AddListener(() =>
        {
            GameSettings.SfxOn = !GameSettings.SfxOn;
            _sfx.Set(GameSettings.SfxOn, true);
            UiSfx.Play(UiSfx.Tap);
        });
        _music.Button.onClick.AddListener(() =>
        {
            GameSettings.MusicOn = !GameSettings.MusicOn;
            _music.Set(GameSettings.MusicOn, true);
            var audio = AudioManager.Instance;
            if (audio != null) audio.SetMusicMuted(!GameSettings.MusicOn);
            UiSfx.Play(UiSfx.Tap);
        });
        _haptic.Button.onClick.AddListener(() =>
        {
            GameSettings.HapticOn = !GameSettings.HapticOn;
            _haptic.Set(GameSettings.HapticOn, true);
            UiSfx.Play(UiSfx.Tap);
        });
    }

    public void Show()
    {
        _sfx.Set(GameSettings.SfxOn, false);
        _music.Set(GameSettings.MusicOn, false);
        _haptic.Set(GameSettings.HapticOn, false);
        Ctx.Dialogs.Open(this);
    }
}
