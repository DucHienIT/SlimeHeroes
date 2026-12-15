using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pause (demo #pause), laid out after the user's reference (2026-11-05): no popup box, a title, the mutations
// taken this run, a row of three square buttons (sound, vibration, home: asks, then the run ends, nothing kept to
// continue) and a big resume under them. MimicGame holds Time.timeScale at 0 meanwhile; every tween here is
// SetUpdate(true).
public class PauseOverlay : UiOverlay
{
    // A square on / off button: the plate goes grey and the icon dims while off.
    [Serializable]
    private class Toggle
    {
        public Button Button;
        public Image Plate;
        public Image Icon;
    }

    [SerializeField] private Button _resume;
    [SerializeField] private Button _quit;
    [SerializeField] private Toggle _sound;
    [SerializeField] private Toggle _haptic;
    [Header("Mutations")]
    // One tile per mutation the run has, in the data's order (the grid's inactive template child). A tap rings
    // the tile and shows its name and line under the grid; a second tap hides them. Nothing is picked on open.
    [SerializeField] private MutationTile _tile;
    [SerializeField] private GameObject _grid;
    [SerializeField] private GameObject _empty;
    [SerializeField] private GameObject _detail;
    [SerializeField] private TMP_Text _detailName;
    [SerializeField] private TMP_Text _detailDesc;
    [Header("Look")]
    [SerializeField] private Sprite _soundOn;
    [SerializeField] private Sprite _soundOff;
    [SerializeField] private Sprite _plateOn;
    [SerializeField] private Sprite _plateOff;
    [SerializeField] private Color _iconOn;
    [SerializeField] private Color _iconOff;

    private UiRows<MutationTile> _tiles;
    private Action<MutationTile> _onTile;
    private int _shown;
    private MutationTile _picked;

    protected override void OnInit()
    {
        _tiles = new UiRows<MutationTile>(_tile);
        _onTile = OnTile;
        _resume.onClick.AddListener(() =>
        {
            UiSfx.Play(UiSfx.Tap);
            Ctx.Game.Resume();
        });
        _sound.Button.onClick.AddListener(() =>
        {
            SetSound(!SoundOn);
            UiSfx.Play(UiSfx.Tap);
            ShowToggles();
        });
        _haptic.Button.onClick.AddListener(() =>
        {
            GameSettings.HapticOn = !GameSettings.HapticOn;
            UiSfx.Play(UiSfx.Tap);
            ShowToggles();
        });
        _quit.onClick.AddListener(AskQuit);
    }

    // Home asks first (2026-11-12, feedback): the run is dropped for good. Cancel or a tap outside keeps the pause.
    private void AskQuit()
    {
        UiSfx.Play(UiSfx.Tap);
        // A Tower climb: in its prep it is kept (Next Dungeon carries on); in the draft or a fight it ends, the floor reached stays.
        var run = Ctx.Run;
        string note = !run.IsTower ? "Your current progress will be lost."
            : run.Phase == RunPhase.Prep ? "Your climb is kept: Next Dungeon carries on with it."
            : "Leaving now ends your climb. The floor you reached stays.";
        Ctx.Dialogs.Confirm.Show("Are you sure you want to quit?", note, "Quit", true,
            () => { UiSfx.Play(UiSfx.Tap); Ctx.Game.QuitToMenu(); });
    }

    public void Refresh()
    {
        ShowToggles();
        ShowMutations();
    }

    // The pause has one sound switch for everything (2026-11-20, feedback: it muted the effects only): music and
    // effects go off and on together. It reads on while either still plays (Settings keeps them apart).
    private static bool SoundOn => GameSettings.SfxOn || GameSettings.MusicOn;

    private static void SetSound(bool on)
    {
        GameSettings.SfxOn = on;
        GameSettings.MusicOn = on;
        var audio = AudioManager.Instance;
        if (audio != null) audio.SetMusicMuted(!on);
    }

    private void ShowToggles()
    {
        bool sound = SoundOn;
        Show(_sound, sound);
        _sound.Icon.sprite = sound ? _soundOn : _soundOff;
        Show(_haptic, GameSettings.HapticOn);
    }

    private void Show(Toggle t, bool on)
    {
        t.Plate.sprite = on ? _plateOn : _plateOff;
        t.Icon.color = on ? _iconOn : _iconOff;
    }

    private void ShowMutations()
    {
        var run = Ctx.Run;
        var all = Ctx.Data.Mutations;
        _shown = 0;
        for (int i = 0; i < all.Count; i++)
        {
            int level = run.MutationLevel(all[i].Id);
            if (level <= 0) continue;
            _tiles.Get(_shown++).Set(all[i], Ctx.Icons.Get("mut", all[i].Id), level, _onTile);
        }
        _tiles.Trim(_shown);
        _grid.SetActive(_shown > 0);
        _empty.SetActive(_shown == 0);
        Pick(null);
    }

    private void OnTile(MutationTile tile)
    {
        UiSfx.Play(UiSfx.Tap);
        Pick(tile == _picked ? null : tile);
    }

    private void Pick(MutationTile tile)
    {
        _picked = tile;
        for (int i = 0; i < _shown; i++)
        {
            var t = _tiles.Get(i);
            t.SetSelected(t == tile);
        }
        _detail.SetActive(tile != null);
        if (tile == null) return;
        _detailName.text = tile.Def.Name;
        _detailDesc.text = tile.Def.Desc;
    }
}
