using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pause (demo #pause), a basic popup since 2026-12-16 (the user's call: "đổi UI là phải đổi cả UX"; until then a bare
// full-screen layout of icon plates and a big arrow): the title band "Paused" with its X (resume), where the run is
// (chapter, wave) on a dark pill, the mutations taken this run on a dark card, two labelled switches (sound,
// vibration) and Quit (red, asks first: the run ends, nothing kept to continue) left of Resume (lime). MimicGame holds
// Time.timeScale at 0 meanwhile; every tween here is SetUpdate(true).
public class PauseOverlay : UiOverlay
{
    [SerializeField] private Button _resume;
    [SerializeField] private Button _close;
    [SerializeField] private Button _quit;
    [SerializeField] private UiSwitch _sound;
    [SerializeField] private UiSwitch _haptic;
    // "Chapter 4   Wave 2/10", as the resume popup words it
    [SerializeField] private TMP_Text _info;
    [Header("Mutations")]
    // One tile per mutation the run has, in the data's order (the grid's inactive template child). A tap rings
    // the tile and shows its name and line under the grid; a second tap hides them. Nothing is picked on open.
    [SerializeField] private MutationTile _tile;
    [SerializeField] private GameObject _grid;
    [SerializeField] private GameObject _empty;
    [SerializeField] private GameObject _detail;
    [SerializeField] private TMP_Text _detailName;
    [SerializeField] private TMP_Text _detailDesc;

    private UiRows<MutationTile> _tiles;
    private Action<MutationTile> _onTile;
    private int _shown;
    private MutationTile _picked;

    protected override void OnInit()
    {
        _tiles = new UiRows<MutationTile>(_tile);
        _onTile = OnTile;
        _resume.onClick.AddListener(Resume);
        _close.onClick.AddListener(Resume);
        _sound.Button.onClick.AddListener(() =>
        {
            SetSound(!SoundOn);
            _sound.Set(SoundOn, true);
            UiSfx.Play(UiSfx.Tap);
        });
        _haptic.Button.onClick.AddListener(() =>
        {
            GameSettings.HapticOn = !GameSettings.HapticOn;
            _haptic.Set(GameSettings.HapticOn, true);
            UiSfx.Play(UiSfx.Tap);
        });
        _quit.onClick.AddListener(AskQuit);
    }

    private void Resume()
    {
        UiSfx.Play(UiSfx.Tap);
        Ctx.Game.Resume();
    }

    // Quit asks first (2026-11-12, feedback): the run is dropped for good. Cancel or a tap outside keeps the pause.
    private void AskQuit()
    {
        UiSfx.Play(UiSfx.Tap);
        Ctx.Dialogs.Confirm.Show("Quit?", "Your current progress will be lost.", "Quit", true,
            () => { UiSfx.Play(UiSfx.Tap); Ctx.Game.QuitToMenu(); });
    }

    public void Refresh()
    {
        _sound.Set(SoundOn, false);
        _haptic.Set(GameSettings.HapticOn, false);
        ShowInfo();
        ShowMutations();
    }

    private void ShowInfo()
    {
        var run = Ctx.Run;
        int count = run.WaveCount;
        _info.text = UiFormat.ChapterLabel(run.ChapterIndex) + (run.Hard ? " Nightmare" : "") + "<space=0.6em>"
            + UiFormat.Hi("Wave " + Mathf.Min(run.Wave + 1, count) + "/" + count);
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
