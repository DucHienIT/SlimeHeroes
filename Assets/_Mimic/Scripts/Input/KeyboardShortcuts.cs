using UnityEngine;

// The demo's desktop keys (README): Space = FIGHT during prep, Esc = pause / resume. R (rotate while dragging)
// lives in BellyInput with the drag it acts on.
public class KeyboardShortcuts : MonoBehaviour
{
    [SerializeField] private MimicGameManager _game;

    private void Update()
    {
        var phase = _game.Phase;
        if (phase == RunPhase.Menu) return;
        // Esc as the pause button, which the first-run guide's run has off.
        if (Input.GetKeyDown(KeyCode.Escape) && !TutorialRuntime.LocksRunButtons)
        {
            if (_game.IsPaused) _game.Resume();
            else _game.Pause();
            return;
        }
        // Like the FIGHT button, which hides while an item is held (a shelf item's place would go with the wave) and lies
        // under the top star's showcase.
        if (Input.GetKeyDown(KeyCode.Space) && phase == RunPhase.Prep && !_game.Frozen && !_game.ItemHeld) _game.StartWave();
    }
}
