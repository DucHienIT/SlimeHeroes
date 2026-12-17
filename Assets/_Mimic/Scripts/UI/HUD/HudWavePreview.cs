using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Prep phase only: the FIGHT button (demo: #btnGo). What the next wave brings is not shown any more (2026-12-17, the
// user's call: "bỏ luôn cái này, ko cần hiện nữa"); the wave number stays on the top bar.
// A run's first prep waits for the field's walk out of the dark; each wave's button fades in as it first shows.
public class HudWavePreview : MonoBehaviour
{
    [SerializeField] private GameObject _root;
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private float _fadeTime;
    [SerializeField] private Button _fightButton;
    [SerializeField] private TMP_Text _fightText;

    private MimicGameManager _game;
    private HudMessages _messages;
    private WaveDef _shown;
    private RectTransform _fight;

    // For the first-run guide's hand: the FIGHT button, and whether it is on screen and faded in.
    public RectTransform Fight => _fight;
    public bool FightShown => _fight != null && _root.activeInHierarchy && _group.alpha >= 0.99f;

    public void Bind(MimicGameManager game, HudMessages messages)
    {
        _game = game;
        _messages = messages;
        _fightButton.onClick.AddListener(OnFight);
        _fight = (RectTransform)_fightButton.transform;
    }

    // Loot still on the shelf is sold with the FIGHT press (RunManager.SellFloor), so the run's first press with loot
    // there starts nothing: it warns, a toast and the shelf's items hopping (RunManager.WarnShelf; the user's call,
    // 2026-12-17, in place of the "Recycle & Fight" flip of 2026-11-26). The button itself does not change. Any later
    // press, this prep or the next, starts the wave. The first-run guide's run too: its hand points at FIGHT only in the
    // run's first prep (StartFight); while a lesson keeps FIGHT shut a press does nothing, as before.
    private void OnFight()
    {
        if (_game.WarnShelf())
        {
            UiSfx.Play(UiSfx.Denied);
            return;
        }
        _game.StartWave();
    }

    // itemHeld: a belly item's info card or drag ghost is up. They are world sprites under this overlay, so the button
    // hides until the finger lets go.
    // arriving: the run's walk out of the dark (FieldView) still plays.
    public void Tick(RunManager run, bool itemHeld, bool arriving)
    {
        bool show = run.Phase == RunPhase.Prep && run.CurrentWave != null && !arriving;
        bool visible = show && !itemHeld;
        if (_root.activeSelf != visible) _root.SetActive(visible);
        if (!show)
        {
            _shown = null;
            return;
        }
        if (!visible || run.CurrentWave == _shown) return;
        _shown = run.CurrentWave;
        _fightText.text = _messages.Fight;
        DOTween.Kill(_group);
        _group.alpha = 0f;
        _group.DOFade(1f, _fadeTime).SetLink(gameObject);
    }
}
