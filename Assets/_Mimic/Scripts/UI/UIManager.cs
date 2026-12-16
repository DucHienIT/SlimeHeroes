using UnityEngine;

// Root of UIRoot.prefab (the old game's UIManager hub): the menu, the first-launch intro, the in-run overlays (reward,
// game over, pause), the popup layer, the menu toast, and the meta managers that sit on this same object (save,
// coins, account, chapters, chests, collection, runes). Follows MimicGame: the phase picks what
// shows, any manager's Changed redraws the menu, PauseChanged shows the pause panel. _game is the one
// scene reference, wired on the scene instance (a prefab cannot hold it).
public class UIManager : MonoBehaviour
{
    [SerializeField] private MimicGameManager _game;
    [SerializeField] private IconCatalog _icons;
    [SerializeField] private UiArt _art;
    [SerializeField] private MimicPalette _palette;
    [Header("Meta managers")]
    [SerializeField] private SaveManager _save;
    [SerializeField] private WalletManager _coins;
    [SerializeField] private AccountManager _account;
    [SerializeField] private ChapterManager _chapters;
    [SerializeField] private ChestManager _chests;
    [SerializeField] private CollectionManager _collection;
    [SerializeField] private RuneManager _runes;
    [SerializeField] private SkillTreeManager _skills;
    [Header("Parts")]
    [SerializeField] private MenuScreen _menu;
    [SerializeField] private IntroComic _intro;
    [SerializeField] private RewardOverlay _reward;
    [SerializeField] private GameOverOverlay _over;
    [SerializeField] private PauseOverlay _pause;
    [SerializeField] private UiDialogs _dialogs;
    [SerializeField] private MenuToast _toast;

    private bool _bound;

    public MimicGameManager Game => _game;
    public SaveManager Save => _save;
    public WalletManager Coins => _coins;
    public AccountManager Account => _account;
    public ChapterManager Chapters => _chapters;
    public ChestManager Chests => _chests;
    public CollectionManager Collection => _collection;
    // Null on a rig without it (the Bot Lab): runs then get no runes.
    public RuneManager Runes => _runes;
    public SkillTreeManager Skills => _skills;

    // Start, not Awake: MimicGame.Awake builds the run first.
    private void Start()
    {
        if (_game == null || _game.Run == null)
        {
            Debug.LogError("[UIManager] MimicGameManager is not wired or failed to start");
            enabled = false;
            return;
        }
        var ctx = new UiContext(_game, this, _icons, _art, _palette, _dialogs, _toast);
        _toast.Init();
        _dialogs.Init(ctx);
        _menu.Init(ctx);
        _intro.Init(ctx);
        _reward.Init(ctx);
        _over.Init(ctx);
        _pause.Init(ctx);

        _game.StateChanged += Sync;
        _game.PauseChanged += OnPause;
        SubscribeMeta(true);
        _bound = true;
        if (_intro.ForNewPlayer) _intro.Play();
        Sync();
    }

    private void OnDestroy()
    {
        if (!_bound) return;
        _game.StateChanged -= Sync;
        _game.PauseChanged -= OnPause;
        SubscribeMeta(false);
    }

    private void SubscribeMeta(bool on)
    {
        if (on)
        {
            _coins.Changed += OnMetaChanged;
            _account.Changed += OnMetaChanged;
            _chapters.Changed += OnMetaChanged;
            _chests.Changed += OnMetaChanged;
            _collection.Changed += OnMetaChanged;
            if (_runes != null) _runes.Changed += OnMetaChanged;
            if (_skills != null) _skills.Changed += OnMetaChanged;
        }
        else
        {
            _coins.Changed -= OnMetaChanged;
            _account.Changed -= OnMetaChanged;
            _chapters.Changed -= OnMetaChanged;
            _chests.Changed -= OnMetaChanged;
            _collection.Changed -= OnMetaChanged;
            if (_runes != null) _runes.Changed -= OnMetaChanged;
            if (_skills != null) _skills.Changed -= OnMetaChanged;
        }
    }

    // demo UI.syncState
    private void Sync()
    {
        var phase = _game.Phase;
        if (phase == RunPhase.Menu)
        {
            if (_menu.IsOpen) _menu.Refresh();
            // A new player's intro plays instead of the menu, and the run it starts takes over from it.
            else if (!_intro.Playing) _menu.Open();
        }
        else if (_menu.IsOpen) _menu.Hide();

        _reward.SetVisible(phase == RunPhase.Reward);
        if (phase == RunPhase.Reward) _reward.Refresh();
        _over.SetVisible(phase == RunPhase.Over);
        if (phase == RunPhase.Over) _over.Refresh();
        if (phase == RunPhase.Menu || phase == RunPhase.Over) _pause.SetVisible(false);
    }

    private void OnPause(bool paused)
    {
        _pause.SetVisible(paused);
        if (paused) _pause.Refresh();
        else if (_dialogs.IsOpen && _game.Phase != RunPhase.Menu) _dialogs.CloseSilently();
    }

    private void OnMetaChanged()
    {
        if (_menu.IsOpen) _menu.Refresh();
    }
}
