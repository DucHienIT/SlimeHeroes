using UnityEngine;

// The bottom half of the screen (demo: R.drawMimic, drawTeleLines, drawDrag, drawInfo) and every touch on it. Update
// polls the input, LateUpdate draws the belly from the run. The belly's own feedback (merge / evolve / sparkle rings,
// stone and grow cells, the boosts' motes) arrives through the FeedbackRouter.
// The fight (2026-12-15, the user's call, after a reference video; the ring since 2026-12-16): at FIGHT the board, the
// stats strip and the shelf shrink away, the slime comes down the screen (BellyFrame.HeroDrop, FieldView) and the items
// fly out of their cells to float in a half ring over it (LayRing), bare pictures bobbing in the air, where they charge
// and fire (ShotView and FieldFx start their shots from them, ItemInstance.ShowX); one that strikes or throws itself
// dashes out to the foe and back (ItemInstance.Dash, Thrown). A booster that never attacks (ItemInstance.BuffOnly; the
// user's call, 2026-12-16) stays in the belly and shrinks away with the board; its picture flies into each item it buffs
// instead and stays there as a badge (ItemView.DrawBuffs). When the fight ends they fly back into their cells and the
// board comes back.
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

    // A belly item a foe took (FxKind.Stolen): where it was drawn (its top-left corner and cell), and the Run.Time it was
    // taken.
    private struct Theft
    {
        public ItemInstance Item;
        public float X, Y, Cell;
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
    [SerializeField] private HexView[] _hexes;
    [SerializeField] private ItemView[] _bagItems;
    [SerializeField] private BellyFxView _fx;
    [SerializeField] private DashPool _teleLines;
    [SerializeField] private ShelfView _shelf;
    [SerializeField] private DragView _drag;
    [SerializeField] private BoostView _boost;
    [SerializeField] private ItemInfoCard _info;
    // The tele line's alpha (demo: the hex colour at .75).
    [Range(0f, 1f)] [SerializeField] private float _teleLineAlpha;

    [Header("The fight: the items in a half ring over the slime")]
    // The way out at FIGHT is the sim's (RunManager.Deployed, Rules.Combat.DeployTime: the wave waits for it, and the
    // walk to the next tunnel comes after it); the way back into the belly when the fight ends takes _fightBack screen
    // seconds. The board, the stats strip and the shelf are gone by _boardGone of the way out (and back from there on
    // the way in).
    [SerializeField] private float _fightBack = 0.45f;
    [SerializeField] private float _boardGone = 0.6f;
    // The bow the items fly on, in cells over the straight way, at its middle.
    [SerializeField] private float _fightArc = 0.7f;
    // Round the slime's middle (BellyFrame.HeroMidY), one half ring: at least _ringRadius across, wider as the items need
    // _ringGap each round it, up to _ringMax (the screen's sides); past that they are drawn closer and as much smaller.
    [SerializeField] private float _ringRadius = 195f;
    [SerializeField] private float _ringMax = 300f;
    [SerializeField] private float _ringGap = 88f;
    // A one-cell item's picture out there (px); a bigger one's longer side is this x the root of the cells it spans.
    [SerializeField] private float _ringItem = 80f;
    // Each bobs _hoverBob px at _hoverFreq rad/s, at its own phase.
    [SerializeField] private float _hoverBob = 5f;
    [SerializeField] private float _hoverFreq = 2.4f;
    // At the far end of a dash (a strike, a thrown copy's end) the picture is this share of the floor's sprite scale
    // there, at most its size at home.
    [SerializeField] private float _dashScale = 0.55f;
    // It reaches the foe's body, this many sprite-scale px over its feet.
    [SerializeField] private float _dashLift = 30f;

    [Header("Attacks (the user's call, 2026-12-16: better weapon attacks, melee most of all)")]
    // A melee strike (a bite: the War Hammer, the Croc Tooth; ItemInstance.BiteDashTime long), in shares of it: the
    // wind-up to _windEnd (pulled _windBack px back from the foe and _windLift up, _windGrow bigger, cocked _windTurn
    // degrees away from it), the swing to _hitAt (accelerating, turning through to _smashTurn degrees toward it: it lands
    // when the sim's bite snaps shut, ChompView), held on the foe to _holdEnd (swelling _hitPunch), then home.
    [SerializeField] private float _windEnd = 0.12f;
    [SerializeField] private float _hitAt = 0.3f;
    [SerializeField] private float _holdEnd = 0.42f;
    [SerializeField] private float _windBack = 24f;
    [SerializeField] private float _windLift = 16f;
    [SerializeField] private float _windGrow = 1.12f;
    [SerializeField] private float _windTurn = 55f;
    [SerializeField] private float _smashTurn = 40f;
    [SerializeField] private float _hitPunch = 0.2f;
    // A cleave (the Sword, the Thorn Whip) comes home from its slash still turning: this many degrees as it leaves the
    // foe, none once home (ShotView swings it on the way out).
    [SerializeField] private float _cleaveSpin = 220f;
    // An item that shoots from where it floats (an arrow, a fireball, a bolt) kicks _recoil px back from its aim and
    // _recoilTurn degrees away as it fires, easing back with its pop (ItemInstance.Kicked, Pop).
    [SerializeField] private float _recoil = 16f;
    [SerializeField] private float _recoilTurn = 12f;

    private BellyGestures _gestures;
    private BellyInput _input;
    private FxHandler _onItemFx, _onCellFx, _onBoost, _onGrow, _onStolen;
    private readonly Theft[] _thefts = new Theft[MaxThefts];
    private int _theftCount;
    private bool _shown = true;
    private bool _warnedHexes;
    // How far the items are on their way out to the fight (0: in the belly, 1: over the slime), linear, screen time; the
    // ring laid as they leave (its number: ItemInstance.RingLaid).
    private float _fightT;
    private bool _ringTaken;
    private int _ring;
    // LayRing's scratch: the items in their order and their sort keys.
    private int[] _order;
    private float[] _keys;

    // For tests and tools: the touch logic, driven with logical points.
    public BellyGestures Gestures => _gestures;
    // For the first-run guide, which points at items and foes: the camera the belly is drawn with, and the eyes.
    public Camera Camera => _camera;
    public FpvEye Eye => _eye;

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
        _router.Unsubscribe(FxKind.Stolen, _onStolen);
        _game.StateChanged -= OnStateChanged;
        _game.PauseChanged -= OnPauseChanged;
    }

    private void OnItemFx(in FxEvent e) => _fx.OnItemFx(e);

    private void OnCellFx(in FxEvent e) => _fx.OnCellFx(e, _game.Run.Feedback, _palette.Resolve(e, _game.Run.Data.Tele));

    private void OnGrow(in FxEvent e) => _chest.OnGrown(e, _game.Run.Feedback, _game.Run.Bag);

    private void OnBoost(in FxEvent e) => _boost.Play(_game.Run, e.Item, e.Code == 1);

    // A foe took a belly item: the cells it left flash, and it flies from where it was drawn up to the foe's hand
    // (DrawThefts).
    private void OnStolen(in FxEvent e)
    {
        var run = _game.Run;
        _fx.OnStolen(e, run.Feedback);
        if (_theftCount == _thefts.Length) return;
        var it = e.Item;
        var fr = _gestures.Frame;
        var t = new Theft { Item = it, X = fr.CellX((int)e.X), Y = fr.CellY((int)e.Y), Cell = fr.Cell, From = run.Time };
        // From where it floated, out in a fight.
        if (it.ShowCell > 0f)
        {
            ShapeMath.Bounds(it.Cells, out int bw, out int bh);
            t.X = it.ShowX - bw * it.ShowCell / 2f;
            t.Y = it.ShowY - bh * it.ShowCell / 2f;
            t.Cell = it.ShowCell;
        }
        _thefts[_theftCount++] = t;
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
            _chest.StopFx();
            // A new run starts with its items in the belly.
            _fightT = 0f;
            _ringTaken = false;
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
        float board = Fight(run, fr);
        fr.SetBoard(board);
        // The items first: the cells go where they are (BellyFrame.Spot*), and the rest is drawn on them.
        fr.ClearSpots(board);
        DrawBag(run, fr, stars, time, board);
        fr.EndSpots();
        _chest.Tick(run, fr, board);
        _stats.Tick(run, fr, g, board);
        DrawHexes(run, fr, time);
        _fx.Tick(run, fr, dt, stars);
        _shelf.Tick(run, fr, board, g.Dragging ? g.Merge : null, time);
        _drag.Tick(run, _gestures, time);
        _boost.Tick(run, _gestures, _drag, time, dt);
        DrawInfo(run, time);
    }

    // The items on their way out to the fight (the sim's clock) or back (screen time, the pause stops it;
    // BellyFrame.SetFight), to the ring laid as they leave (and again for an item come in during the fight). Returns how
    // much of the board, the stats strip and the shelf shows, 1..0: they shrink away in the first _boardGone of the way
    // out, and grow back in its last on the way in.
    private float Fight(RunManager run, BellyFrame fr)
    {
        bool fight = run.Phase == RunPhase.Fight;
        float dt = Time.deltaTime;
        if (fight) _fightT = Mathf.Max(_fightT, run.Deployed);
        else _fightT = Mathf.Max(0f, _fightT - (_fightBack > 0f ? dt / _fightBack : 1f));
        if (_fightT <= 0f) _ringTaken = false;
        else if (!_ringTaken || Unlaid(run.Bag)) LayRing(run.Bag);
        float e = _fightT * _fightT * (3f - 2f * _fightT);
        fr.SetFight(e);
        float gone = _boardGone > 0f ? Mathf.Clamp01(_fightT / _boardGone) : 1f;
        return 1f - gone * gone * (3f - 2f * gone);
    }

    private bool Unlaid(Bag bag)
    {
        var items = bag.Items;
        for (int i = 0; i < items.Count; i++)
            if (items[i].RingLaid != _ring) return true;
        return false;
    }

    // The half ring over the slime (the user's call, 2026-12-16: "evenly along a half circle"): the items evenly round
    // its top half, half a step in from each end, left to right in the order they lie in the belly (by their middle's
    // column, then row), so none crosses another on the way out. A booster that never attacks takes no place in it
    // (ItemInstance.BuffOnly: it stays in the belly).
    private void LayRing(Bag bag)
    {
        _ringTaken = true;
        _ring++;
        if (_order == null)
        {
            _order = new int[_bagItems.Length];
            _keys = new float[_bagItems.Length];
        }
        var items = bag.Items;
        // _order[s] is the item index in place s, sorted by _keys[s] as they come (an insertion sort).
        int n = 0;
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            // Laid for this fight with a place or without (one past the views: never, the bag has fewer cells).
            it.RingLaid = _ring;
            if (it.BuffOnly || n == _order.Length) continue;
            ShapeMath.Bounds(it.Cells, out int bw, out int bh);
            float key = (it.Gx + bw / 2f) * 100f + it.Gy + bh / 2f;
            int j = n++;
            for (; j > 0 && _keys[j - 1] > key; j--)
            {
                _keys[j] = _keys[j - 1];
                _order[j] = _order[j - 1];
            }
            _keys[j] = key;
            _order[j] = i;
        }
        float r = Mathf.Max(_ringRadius, n * _ringGap / Mathf.PI), crowd = 1f;
        if (r > _ringMax)
        {
            crowd = _ringMax / r;
            r = _ringMax;
        }
        for (int s = 0; s < n; s++)
        {
            var it = items[_order[s]];
            float a = Mathf.PI * (s + 0.5f) / n;
            ShapeMath.Bounds(it.Cells, out int bw, out int bh);
            it.RingX = -r * Mathf.Cos(a);
            it.RingY = -r * Mathf.Sin(a);
            it.RingCell = _ringItem * crowd / Mathf.Sqrt(Mathf.Max(bw, bh));
        }
    }

    // `board`: how much of the board shows (Fight), which a booster that stays in the belly shrinks away with.
    private void DrawBag(RunManager run, BellyFrame fr, StarRules stars, float time, float board)
    {
        var items = run.Bag.Items;
        // The charge shows only while fighting (demo: drawItemInBag).
        bool fight = run.Phase == RunPhase.Fight;
        float e = fr.Fight;
        // Past halfway out the items are bare pictures, as they float over the slime.
        bool bare = e > 0.5f;
        float bow = Mathf.Sin(e * Mathf.PI) * _fightArc * fr.Cell;
        // The ring's middle: the slime's, where it is now.
        float midX = fr.HeroX, midY = fr.HeroMidY;
        int n = Mathf.Min(items.Count, _bagItems.Length);
        for (int i = 0; i < n; i++)
        {
            var it = items[i];
            var view = _bagItems[i];
            // Up in the evolve banner: it comes down into its cells from there (ItemFlight).
            if (it.InBanner) { view.Hide(); continue; }
            ShapeMath.Bounds(it.Cells, out int bw, out int bh);
            float cell = fr.Cell;
            float cx = fr.CellX(it.Gx) + bw * cell / 2f;
            float cy = fr.CellY(it.Gy) + bh * cell / 2f;
            if (e > 0f && it.RingLaid == _ring && it.BuffOnly)
            {
                if (!StayHome(it, fr, board, bw, bh, ref cx, ref cy, ref cell)) { view.Hide(); continue; }
                var home = new ItemPose { X = cx - bw * cell / 2f, Y = cy - bh * cell / 2f, Cell = cell, Alpha = 1f, Charge = -1f, InBag = true };
                view.SetFlying(ItemFlight.Apply(it, ref home));
                view.Render(it, stars, time, home);
                view.HideBuffs();
                continue;
            }
            if (e > 0f && it.RingLaid == _ring)
            {
                cx += (midX + it.RingX - cx) * e;
                cy += (midY + it.RingY - cy) * e - bow - Mathf.Sin(time * _hoverFreq + it.Uid * 1.7f) * _hoverBob * e;
                cell += (it.RingCell - cell) * e;
            }
            it.ShowX = cx;
            it.ShowY = cy;
            it.ShowCell = cell;
            fr.LaySpots(it, cx - bw * cell / 2f, cy - bh * cell / 2f, cell);
            // Thrown at a foe: the picture in flight is the item (ShotView); it is not here meanwhile.
            if (fight && it.Thrown > 0) { view.Hide(); continue; }
            float tilt = 0f;
            bool dashing = fight && Dash(it, ref cx, ref cy, ref cell, Mathf.Max(bw, bh), out tilt);
            if (fight && !dashing && e >= 1f) Recoil(it, ref cx, ref cy, ref tilt);
            var pose = new ItemPose
            {
                X = cx - bw * cell / 2f, Y = cy - bh * cell / 2f, Cell = cell, Tilt = tilt,
                Alpha = 1f, Charge = fight ? it.Charge : -1f, InBag = true, Bare = bare, NoFlash = bare,
            };
            view.SetFlying(ItemFlight.Apply(it, ref pose) || dashing || e > 0f && e < 1f);
            view.Render(it, stars, time, pose);
            // The boosters that stayed in the belly, on it as badges (smaller with it on a dash).
            view.DrawBuffs(it, fr, stars, e, it.RingCell > 0f ? Mathf.Min(1f, cell / it.RingCell) : 1f, time);
        }
        n = DrawThefts(run, stars, time, n);
        for (int i = n; i < _bagItems.Length; i++) _bagItems[i].Hide();
    }

    // A booster that never attacks, in a fight (ItemInstance.BuffOnly): it stays in its cells and shrinks away with the
    // board about its middle, as an empty cell does (its cells' spots are the board's, ClearSpots). Moves its centre
    // and cell there; false once the board is gone. Where it shows is where a thief pulls it from: out of the slime's
    // middle once the board is gone.
    private bool StayHome(ItemInstance it, BellyFrame fr, float board, int bw, int bh, ref float cx, ref float cy, ref float cell)
    {
        float mx = fr.BoardMidX, my = fr.BoardMidY;
        cx = mx + (cx - mx) * board;
        cy = my + (cy - my) * board;
        cell *= board;
        bool shows = cell > 0f;
        it.ShowX = shows ? cx : fr.HeroX;
        it.ShowY = shows ? cy : fr.HeroMidY;
        it.ShowCell = shows ? cell : _ringItem / Mathf.Sqrt(Mathf.Max(bw, bh));
        return shows;
    }

    // The items foes took this moment, flying from where they were drawn up to the foe's hand (ItemFlight.Steal), on the
    // bag views from `next` on (a theft leaves one free). One whose foe let go of it (killed: it fell to the floor; a
    // stolen bomb that went off) stops. Returns the first view still free.
    private int DrawThefts(RunManager run, StarRules stars, float time, int next)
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
            var pose = new ItemPose { X = t.X, Y = t.Y, Cell = t.Cell, Alpha = 1f, Charge = -1f, Bare = true };
            ItemFlight.Steal(t.Item, ref pose, hand.CarryPoint, hand.CarryBox, u);
            _bagItems[next].SetFlying(true);
            _bagItems[next].Render(t.Item, stars, time, pose);
            _bagItems[next].HideBuffs();
            next++;
        }
        return next;
    }

    // An item on its dash (a strike at a foe, or back from a thrown copy's end): its centre, cell and tilt (degrees
    // clockwise, its swing) moved out toward the floor point it dashes to (projected where the eyes look now), shrinking
    // to _dashScale of the floor's sprite scale there. False when it is home.
    private bool Dash(ItemInstance it, ref float cx, ref float cy, ref float cell, int box, out float tilt)
    {
        tilt = 0f;
        if (it.Dash <= 0f || it.DashFor <= 0f) return false;
        var p = FpvProjection.Project(_game.Run.Data.Rules, it.DashX, it.DashY, _eye.CamX, _eye.Bob, _eye.Drop);
        float tx = p.X, ty = p.Y - _dashLift * p.K;
        float far = Mathf.Min(cell, p.K * _dashScale * ItemView.BakedCell / box);
        // It swings toward the side the foe is on: clockwise when it is to the right.
        float side = tx >= cx ? 1f : -1f;
        float u = 1f - it.Dash / it.DashFor;
        if (it.DashBack)
        {
            // Back from where its thrown copy ended; a cleave still turning out of its slash.
            float v = 1f - u, back = v * v * (3f - 2f * v);
            cx += (tx - cx) * back;
            cy += (ty - cy) * back;
            cell += (far - cell) * back;
            if (it.Act.Type == ActType.Cleave) tilt = side * _cleaveSpin * back * back;
            return true;
        }
        Strike(u, side, tx, ty, far, ref cx, ref cy, ref cell, out tilt);
        return true;
    }

    // A melee strike `u` of the way (see _windEnd): from home (cx, cy, cell) to the foe (tx, ty, far) and back.
    private void Strike(float u, float side, float tx, float ty, float far, ref float cx, ref float cy, ref float cell, out float tilt)
    {
        float hx = cx, hy = cy, hc = cell;
        float dx = tx - hx, dy = ty - hy, d = Mathf.Sqrt(dx * dx + dy * dy);
        float ux = d > 0f ? dx / d : 0f, uy = d > 0f ? dy / d : -1f;
        // The wind-up: pulled back from the foe and up, a little bigger (nearer the camera), cocked away from it.
        float wx = hx - ux * _windBack, wy = hy - uy * _windBack - _windLift, wc = hc * _windGrow, wt = -side * _windTurn;
        if (u < _windEnd)
        {
            float w = Smooth(u / _windEnd);
            cx = hx + (wx - hx) * w;
            cy = hy + (wy - hy) * w;
            cell = hc + (wc - hc) * w;
            tilt = wt * w;
        }
        else if (u < _hitAt)
        {
            // The swing: faster and faster, turning through toward the foe.
            float v = (u - _windEnd) / (_hitAt - _windEnd), s = v * v;
            cx = wx + (tx - wx) * s;
            cy = wy + (ty - wy) * s;
            cell = wc + (far - wc) * s;
            tilt = wt + (side * _smashTurn - wt) * s;
        }
        else if (u < _holdEnd)
        {
            // On the foe: it swells with the blow and settles a little back.
            float v = (u - _hitAt) / (_holdEnd - _hitAt), bump = Mathf.Sin(Mathf.PI * v);
            cx = tx;
            cy = ty;
            cell = far * (1f + _hitPunch * bump);
            tilt = side * _smashTurn * (1f - 0.25f * v);
        }
        else
        {
            float e = Smooth((u - _holdEnd) / (1f - _holdEnd));
            cx = tx + (hx - tx) * e;
            cy = ty + (hy - ty) * e;
            cell = far + (hc - far) * e;
            tilt = side * _smashTurn * 0.75f * (1f - e);
        }
    }

    // An item that just shot from where it floats (ItemInstance.Kicked) kicks back from its aim and away from it, easing
    // back with its pop (ItemFiring: 1 when it fires, down 3 a second).
    private void Recoil(ItemInstance it, ref float cx, ref float cy, ref float tilt)
    {
        if (!it.Kicked || it.Pop <= 0f) return;
        var p = FpvProjection.Project(_game.Run.Data.Rules, it.KickX, it.KickY, _eye.CamX, _eye.Bob, _eye.Drop);
        float dx = p.X - cx, dy = p.Y - cy, d = Mathf.Sqrt(dx * dx + dy * dy);
        if (d <= 0f) return;
        float k = it.Pop * it.Pop;
        cx -= dx / d * _recoil * k;
        cy -= dy / d * _recoil * k;
        tilt = -(dx >= 0f ? 1f : -1f) * _recoilTurn * k;
    }

    private static float Smooth(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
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
        var cp = FpvProjection.Project(r, e.X, e.Y, _eye.CamX, _eye.Bob, _eye.Drop);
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
            _info.Show(run, g.Item, dmg, spd, _drag.GhostTop, time, Time.unscaledDeltaTime);
        }
        else if (g != null && g.Info != null) _info.Show(run, g.Info, g.Info.DmgMul, g.Info.SpdMul, -1f, time, Time.unscaledDeltaTime);
        else _info.Fade(run, time, Time.unscaledDeltaTime);
    }
}
