using UnityEngine;

// The bottom half of the screen (demo: R.drawMimic, drawTeleLines, drawTray, drawDrag, drawInfo) and every
// touch on it. Update polls the input, LateUpdate draws the belly from the run. The belly's own feedback
// (merge / evolve / sparkle rings, stone and grow cells, the boosts' motes) arrives through the FeedbackRouter.
[DefaultExecutionOrder(100)]
public class BellyView : MonoBehaviour
{
    private const float TeleLineDash = 8f;
    private const float TeleLineGap = 10f;
    private const float TeleLineSpeed = 70f;
    private const float TeleLineWidth = 3f;
    // With no view to read, the line leaves the caster this many sprite-scale units above its feet. It bows out 60 px
    // to the right.
    private const float TeleLineRise = 20f;
    private const float TeleLineBow = 60f;
    // Stolen items flying up out of the belly at once (two thieves and a boss's rob, at most).
    private const int MaxThefts = 4;

    // A belly item a foe took (FxKind.Stolen): where it lay, and the Run.Time it was taken.
    private struct Theft
    {
        public ItemInstance Item;
        public int Gx, Gy;
        public float From;
    }

    [SerializeField] private MimicGameManager _game;
    [SerializeField] private FeedbackRouter _router;
    [SerializeField] private FpvEye _eye;
    [SerializeField] private Camera _camera;
    [SerializeField] private MimicPalette _palette;

    [SerializeField] private GameObject _content;
    [SerializeField] private ChestView _chest;
    [SerializeField] private MimicStatsView _stats;
    [SerializeField] private MimicHpView _hp;
    [SerializeField] private HexView[] _hexes;
    [SerializeField] private ItemView[] _bagItems;
    [SerializeField] private BellyFxView _fx;
    [SerializeField] private DashPool _teleLines;
    [SerializeField] private TrayView _tray;
    [SerializeField] private ShelfView _shelf;
    [SerializeField] private DragView _drag;
    [SerializeField] private BoostView _boost;
    [SerializeField] private ItemInfoCard _info;
    // The tele line's alpha (demo: the hex colour at .75).
    [Range(0f, 1f)] [SerializeField] private float _teleLineAlpha;
    // The Rapid Fire booster coming on (RunManager.HasteActive; HudHaste lets the run go as its bolt lands, or a fight
    // starts with it on): a flash runs down the belly, row by row, lighting each item's glow (ItemPose.Haste), and the
    // glow swells by _hasteSwell as the flash passes. Screen time.
    [SerializeField] private float _hasteDelay = 0.05f;
    [SerializeField] private float _hasteRowStep = 0.07f;
    [SerializeField] private float _hasteFlashTime = 0.45f;
    [SerializeField] private float _hasteSwell = 1.5f;

    private BellyGestures _gestures;
    private BellyInput _input;
    private FxHandler _onItemFx, _onCellFx, _onBoost, _onTrayOpen, _onGrow, _onStolen;
    private readonly Theft[] _thefts = new Theft[MaxThefts];
    private int _theftCount;
    private bool _shown = true;
    private bool _warnedHexes;
    private bool _hasteOn;
    private float _hasteT;

    // For tests and tools: the touch logic, driven with logical points.
    public BellyGestures Gestures => _gestures;
    // For the first-run guide, which points at items and foes: the camera the belly is drawn with, and the eyes.
    public Camera Camera => _camera;
    public FpvEye Eye => _eye;

    // The guide's throw lesson: this frame, a tray item pops into its cells at u (TrayView.PopIn).
    public void PopInTray(ItemInstance it, float u) => _tray.PopIn(it, u);

    private void Awake()
    {
        if (_game == null || _router == null || _eye == null || _camera == null || _palette == null)
        {
            Debug.LogError("[BellyView] wire MimicGameManager, FeedbackRouter, FpvEye, Camera and MimicPalette on " + name);
            enabled = false;
            return;
        }
        _onItemFx = OnItemFx;
        _onCellFx = OnCellFx;
        _onBoost = OnBoost;
        _onTrayOpen = OnTrayOpen;
        _onGrow = OnGrow;
        _onStolen = OnStolen;
    }

    private void Start()
    {
        if (_game.Run == null)
        {
            Debug.LogError("[BellyView] MimicGameManager has no run; the belly stays off");
            enabled = false;
            return;
        }
        _gestures = new BellyGestures(_game.Run, new BellyFrame(_game.Run.Data.Rules));
        _game.BellyFrame = _gestures.Frame;
        _input = new BellyInput(_game, _gestures, _eye, _camera, transform, _stats);
    }

    private void OnEnable()
    {
        if (_onItemFx == null) return;
        _router.Subscribe(FxKind.Sparkle, _onItemFx);
        _router.Subscribe(FxKind.Evolve, _onItemFx);
        _router.Subscribe(FxKind.MergeFx, _onItemFx);
        _router.Subscribe(FxKind.StoneBurst, _onCellFx);
        _router.Subscribe(FxKind.HexBroken, _onCellFx);
        _router.Subscribe(FxKind.Grow, _onGrow);
        _router.Subscribe(FxKind.Boost, _onBoost);
        _router.Subscribe(FxKind.TrayOpen, _onTrayOpen);
        _router.Subscribe(FxKind.Stolen, _onStolen);
        _game.StateChanged += OnStateChanged;
        _game.PauseChanged += OnPauseChanged;
    }

    private void OnDisable()
    {
        if (_onItemFx == null) return;
        _router.Unsubscribe(FxKind.Sparkle, _onItemFx);
        _router.Unsubscribe(FxKind.Evolve, _onItemFx);
        _router.Unsubscribe(FxKind.MergeFx, _onItemFx);
        _router.Unsubscribe(FxKind.StoneBurst, _onCellFx);
        _router.Unsubscribe(FxKind.HexBroken, _onCellFx);
        _router.Unsubscribe(FxKind.Grow, _onGrow);
        _router.Unsubscribe(FxKind.Boost, _onBoost);
        _router.Unsubscribe(FxKind.TrayOpen, _onTrayOpen);
        _router.Unsubscribe(FxKind.Stolen, _onStolen);
        _game.StateChanged -= OnStateChanged;
        _game.PauseChanged -= OnPauseChanged;
    }

    private void OnItemFx(in FxEvent e) => _fx.OnItemFx(e);

    private void OnCellFx(in FxEvent e) => _fx.OnCellFx(e, _game.Run.Feedback, _palette.Resolve(e, _game.Run.Data.Tele));

    private void OnGrow(in FxEvent e) => _chest.OnGrown(e, _game.Run.Feedback, _game.Run.Bag);

    private void OnTrayOpen(in FxEvent e) => _tray.OnOpened(e, _game.Run.Feedback, _game.Run.Tray);

    private void OnBoost(in FxEvent e) => _boost.Play(_game.Run, e.Item, e.Code == 1);

    // A foe took a belly item: the cells it left flash, and it flies from them up to the foe's hand (DrawThefts).
    private void OnStolen(in FxEvent e)
    {
        var run = _game.Run;
        _fx.OnStolen(e, run.Feedback);
        if (_theftCount == _thefts.Length) return;
        _thefts[_theftCount++] = new Theft { Item = e.Item, Gx = (int)e.X, Gy = (int)e.Y, From = run.Time };
    }

    // A held item goes back where it came from when the fight ends or the game pauses (demo: syncState), and a stats
    // tooltip closes.
    private void OnStateChanged()
    {
        _stats.CloseTip();
        var phase = _game.Phase;
        if (phase != RunPhase.Prep && phase != RunPhase.Fight) _gestures?.Cancel();
        if (phase == RunPhase.Menu)
        {
            _theftCount = 0;
            _fx.Clear();
            _boost.Clear();
            _tray.StopFx();
            _chest.StopFx();
        }
    }

    private void OnPauseChanged(bool paused)
    {
        if (!paused) return;
        _gestures?.Cancel();
        _stats.CloseTip();
    }

    private void Update() => _input?.Poll();

    private void LateUpdate()
    {
        var run = _game.Run;
        if (run == null) return;
        // The belly sits on the screen's bottom (FrameCamera leaves a tall screen's spare height there).
        float bottom = LogicalFrame.ToLogical(new Vector3(0f, _camera.transform.position.y - _camera.orthographicSize, 0f)).y;
        _gestures.Frame.Fit(bottom);
        Draw(run, Time.deltaTime * (run.Phase == RunPhase.Fight ? _game.Speed : 1));
        var g = _gestures;
        // The fading card too: the prep wave preview would pop up over it.
        _game.ItemHeld = g != null && (g.Dragging || g.Info != null || _info.IsUp);
    }

    // One frame of the belly. Apart from LateUpdate so the allocation tests can drive it without a MimicGame.
    private void Draw(RunManager run, float dt)
    {
        _chest.TickStage(run);
        bool show = run.Phase != RunPhase.Menu && run.Bag != null;
        if (show != _shown)
        {
            _shown = show;
            _content.SetActive(show);
            // A card fading out when the run left would come back with the next one.
            if (!show) _info.Hide();
        }
        if (!show) return;

        float time = run.Time;
        var stars = run.Data.Rules.Star;
        var g = _gestures;
        var fr = g.Frame;
        _chest.Tick(run, fr);
        _stats.Tick(run, fr, g);
        // The damage ghost drains on screen time, not the fight's x2 (as it did on the HUD).
        _hp.Tick(run, fr, Time.deltaTime);
        DrawHexes(run, fr, time);
        DrawBag(run, fr, stars, time);
        _fx.Tick(run, fr, dt, stars);
        _tray.Tick(run, fr, g, time);
        _shelf.Tick(run, fr, g.ShelfWanted, g.Dragging ? g.Merge : null, time);
        _drag.Tick(run, _gestures, _eye, time);
        _boost.Tick(run, _gestures, _drag, time, dt);
        DrawInfo(run, time);
    }

    // The booster's flash reaches an item's top row _hasteRowStep later per row; its glow is on from then.
    private void Haste(ItemInstance it, ref ItemPose pose)
    {
        float d = _hasteT - _hasteDelay - it.Gy * _hasteRowStep;
        if (d < 0f) return;
        float flash = d < _hasteFlashTime ? 1f - d / _hasteFlashTime : 0f;
        pose.HasteFlash = flash;
        pose.Haste = 1f + _hasteSwell * flash;
    }

    private void DrawBag(RunManager run, BellyFrame fr, StarRules stars, float time)
    {
        var items = run.Bag.Items;
        // The charge shows only while fighting (demo: drawItemInBag).
        bool fight = run.Phase == RunPhase.Fight;
        bool haste = fight && run.HasteActive && !_game.Held;
        if (haste != _hasteOn)
        {
            _hasteOn = haste;
            _hasteT = 0f;
        }
        if (haste) _hasteT += Time.unscaledDeltaTime;
        int n = Mathf.Min(items.Count, _bagItems.Length);
        for (int i = 0; i < n; i++)
        {
            var it = items[i];
            // Up in the evolve banner: it comes down into its cells from there (ItemFlight).
            if (it.InBanner) { _bagItems[i].Hide(); continue; }
            var pose = new ItemPose
            {
                X = fr.CellX(it.Gx), Y = fr.CellY(it.Gy), Cell = fr.Cell,
                Alpha = 1f, Charge = fight ? it.Charge : -1f, InBag = true,
            };
            if (haste) Haste(it, ref pose);
            _bagItems[i].SetFlying(ItemFlight.Apply(it, ref pose));
            _bagItems[i].Render(it, stars, time, pose);
        }
        n = DrawThefts(run, fr, stars, time, n);
        for (int i = n; i < _bagItems.Length; i++) _bagItems[i].Hide();
    }

    // The items foes took this moment, flying from the cells they left up to the foe's hand (ItemFlight.Steal), on the
    // bag views from `next` on (a theft leaves one free). One whose foe let go of it (killed: it fell to the floor; a
    // stolen bomb that went off) stops. Returns the first view still free.
    private int DrawThefts(RunManager run, BellyFrame fr, StarRules stars, float time, int next)
    {
        for (int i = _theftCount - 1; i >= 0; i--)
        {
            var t = _thefts[i];
            float u = (run.Time - t.From) / ItemFlight.StealTime;
            var hand = Carrier(run, t.Item);
            if (u < 0f || u >= 1f || hand == null)
            {
                _thefts[i] = _thefts[--_theftCount];
                continue;
            }
            if (next >= _bagItems.Length) continue;
            var pose = new ItemPose { X = fr.CellX(t.Gx), Y = fr.CellY(t.Gy), Cell = fr.Cell, Alpha = 1f, Charge = -1f, Bare = true };
            ItemFlight.Steal(t.Item, ref pose, hand.CarryPoint, hand.CarryBox, u);
            _bagItems[next].SetFlying(true);
            _bagItems[next].Render(t.Item, stars, time, pose);
            next++;
        }
        return next;
    }

    // The view of the living foe holding `it`, or null (none, or not drawn yet).
    private static FoeView Carrier(RunManager run, ItemInstance it)
    {
        var foes = run.Combat.Enemies;
        for (int i = 0; i < foes.Count; i++)
        {
            var e = foes[i];
            if (e.Dead || !e.Carry.Contains(it)) continue;
            var v = e.View;
            return v != null && v.Enemy == e && v.BoundUid == e.Uid ? v : null;
        }
        return null;
    }

    // Warnings on the belly, and the dashed line from each living caster to its warning (demo: drawTeleLines, which
    // ran to the first cell). In the hex's last HexView.ReleaseTime the spell flies down that line and only the
    // stretch ahead of it is still drawn.
    private void DrawHexes(RunManager run, BellyFrame fr, float time)
    {
        var hexes = run.Combat.HexesOnBelly;
        if (hexes.Count > _hexes.Length && !_warnedHexes)
        {
            _warnedHexes = true;
            Debug.LogWarning("[BellyView] " + hexes.Count + " hexes on the belly, more than the " + _hexes.Length + " views");
        }
        var r = run.Data.Rules;
        _teleLines.Begin();
        for (int i = 0; i < _hexes.Length; i++)
        {
            var view = _hexes[i];
            if (i >= hexes.Count) { view.Hide(); continue; }
            var h = hexes[i];
            var color = _palette.Hex(h.Tele.Id);
            view.Render(h, fr, color, time);
            if (h.Caster == null || h.Caster.Dead) { view.NoFlight(); continue; }
            var from = CastPoint(h.Caster, r);
            var to = view.Centre;
            var bow = new Vector2((from.x + to.x) / 2f + TeleLineBow, (from.y + to.y) / 2f);
            float u = view.Fly(h, from, bow, color);
            color.a *= _teleLineAlpha;
            var style = new DashPool.Style { Dash = TeleLineDash, Gap = TeleLineGap, Offset = -time * TeleLineSpeed, Width = TeleLineWidth, Color = color };
            // The part of the curve from u on: a quadratic split at u (de Casteljau).
            _teleLines.Quadratic(HexView.Bezier(from, bow, to, u), Vector2.Lerp(bow, to, u), to, style);
        }
        _teleLines.End();
    }

    // Where a caster's spell leaves from: its body as the field last drew it (FoeView, the ring behind it), or a
    // little above its projected feet when no view has drawn it yet.
    private Vector2 CastPoint(Enemy e, Rules r)
    {
        var v = e.View;
        if (v != null && v.Enemy == e && v.BoundUid == e.Uid) return v.CastPoint;
        var cp = FpvProjection.Project(r, e.X, e.Y, _eye.CamX, _eye.Bob);
        return new Vector2(cp.X, cp.Y - TeleLineRise * cp.K);
    }

    // While dragging the card follows the drag (and keeps out of the ghost's way, DragView having drawn it this
    // frame) and shows the buffs the item gets where it would land, none off the belly; otherwise it is up from a hold
    // with the buffs the item has. Let go, it fades out.
    private void DrawInfo(RunManager run, float time)
    {
        var g = _gestures;
        if (g != null && g.Dragging)
        {
            float dmg = 1f, spd = 1f;
            if (g.BellyLanding(out var drop)) run.HeldBuffsIf(g.Item, drop, out dmg, out spd);
            _info.Show(run, g.Item, dmg, spd, _drag.GhostTop, time);
        }
        else if (g != null && g.Info != null) _info.Show(run, g.Info, g.Info.DmgMul, g.Info.SpdMul, -1f, time);
        else _info.Fade(run, time, Time.unscaledDeltaTime);
    }
}
