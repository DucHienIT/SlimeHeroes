using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

// What a caller wants from one item drawing (demo: drawItem's x, y, cs and options).
public struct ItemPose
{
    // Top-left of the item's cell grid, logical px.
    public float X;
    public float Y;
    public float Cell;
    // Degrees clockwise about the grid's centre (a shelf item lies tossed, BellyLayout.LayShelf).
    public float Tilt;
    public float Alpha;
    // Charge progress 0..1 (the picture fills with colour from the bottom), or below 0 for none (demo: o.charge,
    // shown in the belly during a fight).
    public float Charge;
    // Gold glow round the shape: the item a drag would merge into (demo: o.glow).
    public bool MergeGlow;
    // Flash and plague overlays, drawn only in the belly (demo: drawItemInBag).
    public bool InBag;
    // The picture alone, without its tile block or what is drawn on the shape (evolve ring, sweep, aura): loot lying
    // loose on the shelf, an item floating behind the slime in a fight.
    public bool Bare;
    // No star pips or evolve badge: the info card shows the stars by the item's name.
    public bool NoStars;
    // A "NEW" tag on the box's top-right corner: a kind the player has never had (shelf loot, RunManager.IsNewItem).
    public bool New;
    // No fire flash over the tile's shape when it fires: an item floating bare behind the slime in a fight (its pop
    // shows the shot).
    public bool NoFlash;
}

// One item drawn out of baked layers, the demo's way (R.drawItem / drawItemInBag / drawAura / evoBadge) except
// the icon: a tile block in the colour of the item's type (its role) and the item's picture over the whole shape
// (Art/Items; every layer is baked once and turned with the item; the block was dropped and brought back on 2026-12-17,
// the user's calls, in new colours: tools/mimic/items_art/blocks.py), and the charge, which fills the picture with colour from the bottom up instead of the demo's ring round it. The art is
// baked at cs = 88 and the root is scaled by
// cs / 88; the root sits on the top-left of the item's cell grid and every child is placed in 88-px cell
// units. Everything is recomputed from the item each frame, so the bag, the tray, the drag ghost and the
// info card can each show any item.
public class ItemView : MonoBehaviour
{
    public const float BakedCell = 88f;

    // How a sick item looks (a Sick hex: it charges slower): the cells' tint, the specks over them and the mark in the
    // first cell's corner. Speed: how many times a second a speck crosses its cell, up (bubbles) or, negative, down.
    [System.Serializable]
    private struct SickStyle
    {
        public Color Tint;
        public Color Bubble;
        public Sprite Mark;
        public float Speed;
    }

    private const int MaxPips = 3;
    private const int BubblesPerCell = 3;
    // demo R.drawItem / drawAura / evoBadge proportions of the cell size.
    private const float PipRadius = 0.1f;
    private const float StarSpriteRadius = 12f;
    private const float DotSpriteRadius = 16f;
    private const float GlowSpriteRadius = 64f;
    // Mimic/SpriteGrey's charge line (per renderer): the grey copy shows only above it.
    private static readonly int ChargeLineId = Shader.PropertyToID("_ChargeLine");
    // A pop (merge, landing) swells the picture by this share; its shadow drops this share of a cell.
    private const float PopSwell = 0.22f;
    // The top of a merge's bounce, in cells.
    private const float HopHeight = 0.3f;
    // The top of a quake's bounce toward the camera (ItemInstance.HopToCamera): this share bigger, times HopHigh; its
    // shadow on the cells falls this many cells down the screen at a full bounce (more than half the swell shows it).
    private const float HopSwell = 0.12f;
    private const float LiftShadowFall = 0.16f;
    // How far a top-star landing's stomp presses it into its cells (ItemInstance.Press): this share smaller at 1.
    private const float StompPress = 0.22f;
    private const float ShadowDrop = 0.03f;
    private const float RaysSpriteLength = 125f;
    private const float SweepSpriteLength = 300f;
    // The "NEW" tag's centre: this far in from the box's right edge and down from its top, in cells (it hangs a little
    // off the corner).
    private const float NewTagIn = 0.2f;
    private const float NewTagDown = 0.12f;
    // FX_CardRimLine (the top star): the shape's edge as the ring draws it (bake TILE_PAD / TILE_RAD, 88-px cells),
    // the comets running round it, the points one rounded corner is cut into, and the most points an outline can have.
    private const float RimPad = 4f;
    private const float RimRadius = 11f;
    private const int RimComets = 2;
    private const int RimArcSteps = 4;
    private const int RimMaxPoints = 160;
    // A buff badge (DrawBuffs): a disc BuffDisc screen px across, the booster's picture BuffPicture of it (its sprite's
    // box, whose art fills about 0.6 of it: the picture itself about 0.7 of the disc); the first BuffIn
    // of a disc in from the box's bottom-right corner, each next BuffStep of a disc to its left. On its way the picture
    // flies on a bow BuffBow px high at its middle, in a glow, and its disc comes in from BuffDiscFrom to BuffDiscTo of the
    // way; it swells by BuffPop over the last stretch from BuffPopFrom. At rest the glow behind it breathes between
    // BuffGlowRest - BuffGlowBreath and BuffGlowRest + BuffGlowBreath at BuffGlowSpeed rad/s, BuffGlow discs across.
    private const float BuffDisc = 42f;
    private const float BuffPicture = 1.15f;
    private const float BuffIn = 0.3f;
    private const float BuffStep = 0.8f;
    private const float BuffBow = 60f;
    private const float BuffPictureIn = 0.12f;
    private const float BuffDiscFrom = 0.55f;
    private const float BuffDiscTo = 0.9f;
    private const float BuffPop = 0.3f;
    private const float BuffPopFrom = 0.75f;
    private const float BuffGlow = 2.2f;
    private const float BuffGlowRest = 0.5f;
    private const float BuffGlowBreath = 0.15f;
    private const float BuffGlowSpeed = 3f;
    // Ui/Skin/menu_round.png: 304 px at 200 px a unit, 152 logical px across.
    private const float DiscSpriteSize = 152f;

    [SerializeField] private BellyArt _art;
    [SerializeField] private SortingGroup _group;

    [Header("Layers, back to front")]
    // A quake's bounce toward the camera (ItemInstance.HopToCamera; the user's call, 2026-12-07: "as if the items fly a
    // little out of their cells"): the shape's shadow left on its cells, as big as the cells while the item swells, and
    // falling LiftShadowFall cells down the screen at a full bounce, in _liftShadowColor. Only ItemView.prefab has it
    // (the menu's and the HUD's copies leave it empty: nothing quakes there).
    [SerializeField] private SpriteRenderer _liftShadow;
    [SerializeField] private SpriteRenderer _rays;
    // FX_CardRimLine: the glow dots of the comets running round a top-star tile, split evenly between RimComets (head
    // first). Additive (FX_CardRimLine.mat), over the ring.
    [FormerlySerializedAs("_sparks")] [SerializeField] private SpriteRenderer[] _rimDots;
    [SerializeField] private SpriteRenderer _aura;
    [SerializeField] private SpriteRenderer _mergeGlow;
    [SerializeField] private SpriteRenderer _chargeFull;
    [SerializeField] private SpriteRenderer _block;
    [SerializeField] private SpriteRenderer _ring;
    [SerializeField] private SpriteRenderer _sweep;
    [SerializeField] private SpriteMask _sweepMask;
    [SerializeField] private SpriteRenderer _iconGlow;
    [SerializeField] private SpriteRenderer _iconShadow;
    [SerializeField] private SpriteRenderer _icon;
    // The picture in greys (Mimic/SpriteGrey) over the coloured one, shown only above the charge line (the shader clips
    // it there): the part still to charge.
    [SerializeField] private SpriteRenderer _iconEmpty;
    [SerializeField] private SpriteRenderer[] _pips;
    [SerializeField] private SpriteRenderer _badgeGlow;
    [SerializeField] private SpriteRenderer _badge;
    [SerializeField] private SpriteRenderer _stone;
    [SerializeField] private SpriteRenderer _stonePill;
    [SerializeField] private TMP_Text _stoneTimer;
    [SerializeField] private SpriteRenderer _flash;
    [SerializeField] private SpriteRenderer _sick;
    [SerializeField] private SpriteRenderer[] _bubbles;
    [SerializeField] private SpriteRenderer _sickMark;
    // The "NEW" tag (ItemPose.New): its root, placed on the box's corner; the pill and the label are laid out under it.
    [SerializeField] private Transform _newTag;
    [SerializeField] private SpriteRenderer _newPill;
    [SerializeField] private TMP_Text _newLabel;
    [SerializeField] private Sprite _badgeStar4;
    [SerializeField] private Sprite _badgeMax;
    // A badge each for the boosters that stay in the belly in a fight and buff this item (DrawBuffs): the glow behind it,
    // the round disc and the booster's picture, over everything else. Only ItemView.prefab has them.
    [SerializeField] private SpriteRenderer[] _buffGlows;
    [SerializeField] private SpriteRenderer[] _buffDiscs;
    [SerializeField] private SpriteRenderer[] _buffIcons;

    [Header("Colours")]
    [SerializeField] private Color _plain;
    [SerializeField] private Color _aura4;
    // Star 5 cycles through this by hue (demo: hsl(time * 90, 100%, 66%)).
    [SerializeField] private Gradient _auraRainbow;
    [SerializeField] private Color _mergeGlowColor;
    // Tint of the grey picture above the charge line.
    [SerializeField] private Color _chargeEmptyColor;
    [SerializeField] private Color _chargeFullColor;
    [SerializeField] private Color _iconShadowColor;
    // The quake's shadow under a bouncing item (_liftShadow), its alpha at a full bounce.
    [SerializeField] private Color _liftShadowColor;
    // Peak alpha of the aura-coloured glow behind an evolved icon and its badge.
    [Range(0f, 1f)] [SerializeField] private float _evolveGlowAlpha;
    [SerializeField] private Color _flashColor;
    // A sick item's look, by the hex that made it sick (ItemInstance.SickLook): the demo's plague (Stone), frost (Ice),
    // mud (Mud), spores (Vine), blood drops (Blood).
    [SerializeField] private SickStyle _plague;
    [SerializeField] private SickStyle _frost;
    [SerializeField] private SickStyle _mud;
    [SerializeField] private SickStyle _spore;
    [SerializeField] private SickStyle _blood;
    [SerializeField] private Color _stonePillColor;
    [SerializeField] private Color _newColor;
    // The glow behind a buff badge, on its way and at rest.
    [SerializeField] private Color _buffGlowColor;

    [Header("FX_CardRimLine (top star)")]
    // Alpha of the steady rainbow bloom round the tile (the shape's glow, no pulse).
    [Range(0f, 1f)] [SerializeField] private float _rimBloomAlpha;
    // Laps a second, one streak's length (a share of the outline), how thick it is at its brightest (baked px), and how
    // far its core is lit towards white (low: the streak keeps the ring's colour as it cycles, the user's call).
    [SerializeField] private float _rimSpeed;
    [Range(0f, 0.5f)] [SerializeField] private float _rimTrail;
    [SerializeField] private float _rimDotRadius;
    [Range(0f, 1f)] [SerializeField] private float _rimWhite;

    private static string[] _seconds;

    private ItemInstance _item;
    private int _rot = -1;
    private int _star = -1;
    private int _bw, _bh;
    private int _pipCount;
    // Icon centre (rays, sparks, stone pill) and first cell, in 88-px cell units.
    private float _mx, _my;
    // The middle of the item's cell box, root-local (where the shape layers sit).
    private Vector3 _boxCentre;
    private Cell _first;
    private int _timerShown = -1;
    // The bound item's sprites, the coat _stone wears (HexLook: stone, ice or mud) and the sick look drawn.
    private BellyArt.ItemLayers _layers;
    private HexLook _coat;
    private HexLook _sickShown;
    private int _authoredOrder = int.MinValue;
    // The tile's outline, in 88-px cell space (y down), clockwise; _rimAt[i] is the length run up to point i.
    private readonly Vector2[] _rimPoints = new Vector2[RimMaxPoints];
    private readonly float[] _rimAt = new float[RimMaxPoints];
    private int _rimCount;
    private float _rimLength;
    // Buff badges drawn last frame (the rest are off).
    private int _buffsShown;
    // _iconEmpty's charge line (made on the first Bind).
    private MaterialPropertyBlock _chargeLine;

    public ItemInstance Item => _item;
    public int SortingOrder { get => _group.sortingOrder; set => _group.sortingOrder = value; }

    // In ItemFlight's band while the item it shows flies to its place after a swap, else at its own order as authored
    // (read the first time, so the pools keep their item-by-item order).
    public void SetFlying(bool flying)
    {
        if (_authoredOrder == int.MinValue) _authoredOrder = _group.sortingOrder;
        int order = flying ? ItemFlight.Order : _authoredOrder;
        if (_group.sortingOrder != order) _group.sortingOrder = order;
    }

    private void Awake()
    {
        if (_seconds != null) return;
        _seconds = new string[100];
        for (int i = 0; i < _seconds.Length; i++) _seconds[i] = i + "s";
    }

    public void Hide()
    {
        _item = null;
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }

    // The evolve aura colour for a star count right now (also used by the info card frame).
    public Color AuraColor(int star, int maxStar, float time) =>
        star >= maxStar ? _auraRainbow.Evaluate(Mathf.Repeat(time * 90f, 360f) / 360f) : _aura4;

    public void Render(ItemInstance it, StarRules stars, float time, in ItemPose pose)
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        if (it != _item || it.Rot != _rot || it.Star != _star) Bind(it, stars);
        var t = transform;
        // A bounce (ItemInstance.HopLift, HopHigh times as high): a merge's lifts the whole item straight up the screen;
        // a top-star landing's quake (HopToCamera) throws it at the camera, bigger. That landing's stomp
        // (ItemInstance.Press) presses the top-star item down into its cells, smaller, and springs it back. Both about
        // its grid's centre.
        float lift = it.HopLift * it.HopHigh;
        float cell = pose.Cell, x = pose.X, y = pose.Y;
        float grow = cell * ((it.HopToCamera ? lift * HopSwell : 0f) - it.Press * StompPress);
        x -= _bw * grow / 2f;
        y -= _bh * grow / 2f;
        cell += grow;
        if (!it.HopToCamera) y -= lift * HopHeight * pose.Cell;
        float k = cell / BakedCell;
        t.localScale = new Vector3(k, k, 1f);
        // The root is the grid's top-left: a tilt about the grid's centre swings it round that centre.
        var turn = Quaternion.Euler(0f, 0f, -pose.Tilt);
        var half = Local(_bw * cell / 2f, _bh * cell / 2f);
        t.localRotation = turn;
        t.localPosition = LogicalFrame.ToWorld(x, y) + half - turn * half;

        float a = pose.Alpha;
        bool evo = it.Star >= stars.EvolveAt;
        bool max = it.Star >= stars.Max;
        var aura = AuraColor(it.Star, stars.Max, time);

        bool tile = !pose.Bare;
        DrawLiftShadow(tile && it.HopToCamera ? lift : 0f, pose.Cell / cell, a);
        DrawAura(it, evo, max, tile, aura, time, a);
        Tint(_mergeGlow, pose.MergeGlow, _mergeGlowColor, a);
        Tint(_block, tile, _plain, a);
        Tint(_ring, evo && tile, aura, a);
        DrawSweep(it, evo && tile, time, a);
        DrawCharge(it, pose, time, a);
        DrawPicture(it, evo, !pose.NoStars, aura, a);
        DrawStone(it, a);
        DrawBagOverlays(it, pose.InBag, !pose.NoFlash, time, a);
        DrawNew(pose.New, a);
    }

    private void Bind(ItemInstance it, StarRules stars)
    {
        if (_chargeLine == null) _chargeLine = new MaterialPropertyBlock();
        _item = it;
        _rot = it.Rot;
        _star = it.Star;
        var art = _art.Item(it.Id);
        _block.sprite = art.Block;
        _ring.sprite = art.Ring;
        _aura.sprite = art.Glow;
        _mergeGlow.sprite = art.Glow;
        _chargeFull.sprite = art.Glow;
        _layers = art;
        _coat = HexLook.Stone;
        _stone.sprite = art.Stone;
        _sickShown = HexLook.Stone;
        _sickMark.sprite = _plague.Mark;
        _sweepMask.sprite = art.Shape;
        _flash.sprite = art.Shape;
        _sick.sprite = art.Shape;
        if (_liftShadow != null) _liftShadow.sprite = art.Shape;
        var picture = art.PictureAt(it.Star, stars.Max);
        _icon.sprite = picture;
        _iconEmpty.sprite = picture;
        _iconShadow.sprite = picture;

        ShapeMath.Bounds(it.Cells, out _bw, out _bh);
        BellyLayout.IconPos(it.Cells, out _mx, out _my);
        _first = BellyLayout.FirstCell(it.Cells);

        // Every sprite is baked once with its pivot on the centre of its cell box, so turning it clockwise
        // about the pivot lands it on this rotation's box. The evolve glow sits behind the picture, as wide
        // as the box's short side.
        var centre = Local(_bw * BakedCell / 2f, _bh * BakedCell / 2f);
        _boxCentre = centre;
        var shapeTurn = BellyArt.ItemLayers.Quarter(art.Turn + _rot);
        if (_liftShadow != null) Place(_liftShadow.transform, centre, shapeTurn);
        Place(_aura.transform, centre, shapeTurn);
        Place(_mergeGlow.transform, centre, shapeTurn);
        Place(_chargeFull.transform, centre, shapeTurn);
        Place(_block.transform, centre, shapeTurn);
        Place(_ring.transform, centre, shapeTurn);
        Place(_sweepMask.transform, centre, shapeTurn);
        Place(_stone.transform, centre, shapeTurn);
        Place(_flash.transform, centre, shapeTurn);
        Place(_sick.transform, centre, shapeTurn);
        var turn = BellyArt.ItemLayers.Quarter(_rot);
        Place(_icon.transform, centre, turn);
        Place(_iconEmpty.transform, centre, turn);
        Place(_iconShadow.transform, centre + Local(0f, BakedCell * ShadowDrop), turn);
        _iconGlow.transform.localPosition = centre;
        float glow = (Mathf.Min(_bw, _bh) * BakedCell * 0.5f + BakedCell * 0.22f) / GlowSpriteRadius;
        _iconGlow.transform.localScale = new Vector3(glow, glow, 1f);

        var iconAt = Local(_mx * BakedCell, _my * BakedCell);
        _rays.transform.localPosition = iconAt;
        _stonePill.transform.localPosition = iconAt;
        _stoneTimer.transform.localPosition = Local(_mx * BakedCell, _my * BakedCell + 1f);
        float rays = 1.25f * Mathf.Max(_bw, _bh) * BakedCell * 0.75f / RaysSpriteLength;
        _rays.transform.localScale = new Vector3(rays, rays, 1f);

        bool evo = it.Star >= stars.EvolveAt;
        _pipCount = evo || it.Star < 2 ? 0 : Mathf.Min(it.Star, MaxPips);
        float pip = BakedCell * PipRadius / StarSpriteRadius;
        for (int i = 0; i < _pips.Length; i++)
        {
            _pips[i].transform.localPosition = Local(_first.X * BakedCell + BakedCell * (0.2f + i * 0.19f), _first.Y * BakedCell + BakedCell * 0.2f);
            _pips[i].transform.localScale = new Vector3(pip, pip, 1f);
        }
        _badge.sprite = it.Star >= stars.Max ? _badgeMax : _badgeStar4;
        var badgeAt = Local(_first.X * BakedCell + BakedCell * 0.22f, _first.Y * BakedCell + BakedCell * 0.22f);
        _badge.transform.localPosition = badgeAt;
        _badgeGlow.transform.localPosition = badgeAt;

        var mark = it.Cells[0];
        _sickMark.transform.localPosition = Local((mark.X + 0.82f) * BakedCell, (mark.Y + 0.18f) * BakedCell);
        _newTag.localPosition = Local((_bw - NewTagIn) * BakedCell, NewTagDown * BakedCell);
        int bubbles = it.Cells.Count * BubblesPerCell;
        for (int i = bubbles; i < _bubbles.Length; i++) _bubbles[i].enabled = false;

        // The demo's sweep gradient runs from (x - cs/2, y) to (x + cs/2, y + cs): sqrt 2 cells across, at 45
        // degrees. The baked band is one cell wide and 300 long, stretched to cross the whole bounding box.
        float diag = Mathf.Max(_bw, _bh) * BakedCell * 1.5f;
        _sweep.transform.localScale = new Vector3(Mathf.Sqrt(2f), Mathf.Max(1f, diag / SweepSpriteLength), 1f);
        _sweep.transform.localRotation = Quaternion.Euler(0f, 0f, -45f);
        _timerShown = -1;
        BuildRim(it);
    }

    // The shape's outline (the demo's shapePath: each cell inset by TILE_PAD, convex corners rounded by TILE_RAD, the
    // inside corners sharp) as a closed polyline: the cells' border walked clockwise, every corner pushed in by the pad.
    private void BuildRim(ItemInstance it)
    {
        _rimCount = 0;
        _rimLength = 0f;
        // The border edges, each walked clockwise round its cell (y down): heading 0 right (top side), 1 down (right
        // side), 2 left (bottom side), 3 up (left side); edge e starts at grid corner (_edgeX[e], _edgeY[e]).
        var cells = it.Cells;
        int edges = 0;
        for (int i = 0; i < cells.Count && edges + 4 <= _edgeX.Length; i++)
        {
            int x = cells[i].X, y = cells[i].Y;
            if (!Has(cells, x, y - 1)) AddEdge(ref edges, x, y, 0);
            if (!Has(cells, x + 1, y)) AddEdge(ref edges, x + 1, y, 1);
            if (!Has(cells, x, y + 1)) AddEdge(ref edges, x + 1, y + 1, 2);
            if (!Has(cells, x - 1, y)) AddEdge(ref edges, x, y + 1, 3);
        }
        if (edges == 0) return;
        // Chain them from edge 0: the next edge starts where this one ends (a right turn first where two cells touch
        // only at a corner), and keep the corners where the heading changes.
        int corners = 0, e = 0;
        for (int step = 0; step < edges; step++)
        {
            int ex = _edgeX[e] + Dx(_edgeDir[e]), ey = _edgeY[e] + Dy(_edgeDir[e]);
            int next = -1;
            for (int turn = 1; turn >= -1 && next < 0; turn--)
            {
                int want = (_edgeDir[e] + turn + 4) & 3;
                for (int j = 0; j < edges; j++)
                    if (_edgeX[j] == ex && _edgeY[j] == ey && _edgeDir[j] == want) { next = j; break; }
            }
            if (next < 0) break;
            if (_edgeDir[next] != _edgeDir[e])
            {
                _cornerX[corners] = ex; _cornerY[corners] = ey; _cornerIn[corners] = _edgeDir[e]; _cornerDir[corners] = _edgeDir[next];
                corners++;
            }
            e = next;
            if (e == 0) break;
        }
        // Each corner pushed in by the pad (the inward normal of a clockwise edge is its heading turned a quarter
        // clockwise); a convex one (a right turn) rounded.
        for (int i = 0; i < corners; i++)
        {
            int dIn = _cornerIn[i], dOut = _cornerDir[i];
            var nIn = new Vector2(-Dy(dIn), Dx(dIn));
            var nOut = new Vector2(-Dy(dOut), Dx(dOut));
            var p = new Vector2(_cornerX[i], _cornerY[i]) * BakedCell + RimPad * (nIn + nOut);
            if (((dIn + 1) & 3) != dOut) { AddRim(p); continue; }
            var centre = p + RimRadius * (nIn + nOut);
            for (int s = 0; s <= RimArcSteps; s++)
            {
                float k = s * Mathf.PI * 0.5f / RimArcSteps;
                AddRim(centre - RimRadius * (nIn * Mathf.Cos(k) + nOut * Mathf.Sin(k)));
            }
        }
        if (_rimCount > 0) _rimLength = _rimAt[_rimCount - 1] + Vector2.Distance(_rimPoints[_rimCount - 1], _rimPoints[0]);
    }

    private const int RimMaxEdges = 64;
    private readonly int[] _edgeX = new int[RimMaxEdges];
    private readonly int[] _edgeY = new int[RimMaxEdges];
    private readonly int[] _edgeDir = new int[RimMaxEdges];
    private readonly int[] _cornerX = new int[RimMaxEdges];
    private readonly int[] _cornerY = new int[RimMaxEdges];
    private readonly int[] _cornerDir = new int[RimMaxEdges];
    private readonly int[] _cornerIn = new int[RimMaxEdges];

    private void AddEdge(ref int edges, int x, int y, int dir)
    {
        _edgeX[edges] = x; _edgeY[edges] = y; _edgeDir[edges] = dir;
        edges++;
    }

    private void AddRim(Vector2 p)
    {
        if (_rimCount >= RimMaxPoints) return;
        _rimAt[_rimCount] = _rimCount == 0 ? 0f : _rimAt[_rimCount - 1] + Vector2.Distance(_rimPoints[_rimCount - 1], p);
        _rimPoints[_rimCount++] = p;
    }

    private static int Dx(int dir) => dir == 0 ? 1 : dir == 2 ? -1 : 0;
    private static int Dy(int dir) => dir == 1 ? 1 : dir == 3 ? -1 : 0;

    private static bool Has(System.Collections.Generic.List<Cell> cells, int x, int y)
    {
        for (int i = 0; i < cells.Count; i++)
            if (cells[i].X == x && cells[i].Y == y) return true;
        return false;
    }

    // A point `d` baked px along the outline (wrapping), and the outline's heading there.
    private Vector2 RimPoint(float d, out Vector2 heading)
    {
        d = Mathf.Repeat(d, _rimLength);
        int i = 0;
        while (i + 1 < _rimCount && _rimAt[i + 1] <= d) i++;
        var a = _rimPoints[i];
        var b = _rimPoints[i + 1 < _rimCount ? i + 1 : 0];
        float len = (i + 1 < _rimCount ? _rimAt[i + 1] : _rimLength) - _rimAt[i];
        heading = len > 0f ? (b - a) / len : Vector2.right;
        return len > 0f ? Vector2.Lerp(a, b, (d - _rimAt[i]) / len) : a;
    }

    // demo drawAura, cut down: star 4 keeps the pulsing aura stroke round the tile; the demo's rays and orbiting sparks
    // are gone (the user's calls, 2026-12-04: the halo was blinding, the white dots were noise). The top star wears
    // FX_CardRimLine instead (the user's call, same day, after a glowing card frame): its rainbow ring, a steady
    // rainbow bloom, and RimComets bright streaks running round the edge, each changing colour all the time.
    private void DrawAura(ItemInstance it, bool evo, bool max, bool tile, Color aura, float time, float a)
    {
        Tint(_rays, false, _plain, a);
        float pulse = (0.25f + 0.12f * Mathf.Sin(time * 5f + it.Uid)) / 0.37f;
        if (max) Tint(_aura, tile, aura, a * _rimBloomAlpha);
        else Tint(_aura, evo && tile, aura, a * pulse);
        DrawRim(it, max && tile && _rimCount > 1, aura, time, a);
    }

    // Each comet is a line of overlapping glow dots stretched along the edge, tapered at both ends (brightest a little
    // behind its head), in the ring's own colour right now: like the light running round a glowing card frame.
    private void DrawRim(ItemInstance it, bool on, Color aura, float time, float a)
    {
        int perComet = _rimDots.Length / RimComets;
        float trail = _rimTrail * _rimLength;
        float gap = perComet > 1 ? trail / (perComet - 1) : 0f;
        for (int i = 0; i < _rimDots.Length; i++)
        {
            var dot = _rimDots[i];
            int comet = perComet > 0 ? i / perComet : RimComets;
            if (!on || comet >= RimComets) { dot.enabled = false; continue; }
            // 0 at the head, 1 at the end of the tail.
            float u = perComet > 1 ? (float)(i - comet * perComet) / (perComet - 1) : 0f;
            float w = Mathf.Sin(Mathf.PI * Mathf.Lerp(0.12f, 1f, u));
            float head = (time * _rimSpeed + it.Uid * 0.137f + (float)comet / RimComets) * _rimLength;
            var p = RimPoint(head - u * trail, out var heading);
            var t = dot.transform;
            t.localPosition = Local(p.x, p.y);
            t.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg);
            float thick = _rimDotRadius * (0.45f + 0.55f * w) / GlowSpriteRadius;
            t.localScale = new Vector3(Mathf.Max(thick, gap * 1.4f / GlowSpriteRadius), thick, 1f);
            Tint(dot, true, Color.Lerp(aura, Color.white, _rimWhite * w), a * w);
        }
    }

    // demo: a white band swept diagonally across an evolved item, clipped to its shape.
    private void DrawSweep(ItemInstance it, bool evo, float time, float a)
    {
        _sweepMask.enabled = evo;
        Tint(_sweep, evo, _plain, a);
        if (!evo) return;
        float sw = Mathf.Repeat(time * 0.6f + it.Uid * 0.37f, 1.6f) - 0.3f;
        float x = _bw * BakedCell * sw, midY = _bh * BakedCell / 2f;
        // The band's centre line runs through (x, cs / 2) at 45 degrees; move along it to the box's middle row.
        _sweep.transform.localPosition = Local(x - (midY - BakedCell / 2f), midY);
    }

    // The picture fills with colour from the bottom up as the item charges (demo: a ring round the icon): the
    // grey copy over it shows only above the charge line (Mimic/SpriteGrey clips it there, in world space: the line's
    // point and the item's up, which turns with its tilt). A full charge glows gold round the tile.
    private void DrawCharge(ItemInstance it, in ItemPose pose, float time, float a)
    {
        bool show = pose.Charge >= 0f && it.IsActive && it.Stun <= 0f;
        bool full = show && pose.Charge >= 1f;
        bool filling = show && !full;
        // The full charge's glow is the tile's shape: none on a bare picture (an item floating behind the slime in a fight,
        // where it read as a box round it); its picture in full colour says it is ready.
        Tint(_chargeFull, full && !pose.Bare, _chargeFullColor, a * (10f + Mathf.Sin(time * 10f) * 6f) / 16f);
        Tint(_iconEmpty, filling, _chargeEmptyColor, a);
        if (!filling) return;
        // The picture's box swells with a pop about its centre; the line climbs that swollen box.
        float sc = 1f + it.Pop * PopSwell;
        _iconEmpty.transform.localScale = new Vector3(sc, sc, 1f);
        float half = _bh * BakedCell * sc / 2f, mid = _bh * BakedCell / 2f;
        float line = mid + half - 2f * half * pose.Charge;
        var root = transform;
        Vector3 at = root.TransformPoint(Local(_bw * BakedCell / 2f, line));
        Vector3 up = root.TransformDirection(Vector3.up);
        _chargeLine.SetVector(ChargeLineId, new Vector4(at.x, at.y, up.x, up.y));
        _iconEmpty.SetPropertyBlock(_chargeLine);
    }

    // The picture over the whole shape, swollen by a pop, with a drop shadow (positions are set in Bind); stars: its
    // star pips or evolve badge.
    private void DrawPicture(ItemInstance it, bool evo, bool stars, Color aura, float a)
    {
        float sc = 1f + it.Pop * PopSwell;
        var scale = new Vector3(sc, sc, 1f);
        _icon.transform.localScale = scale;
        Tint(_icon, true, _plain, a);
        Tint(_iconShadow, !evo, _iconShadowColor, a);
        if (!evo) _iconShadow.transform.localScale = scale;
        // An evolved picture and its badge glow in the aura colour instead of casting a shadow.
        Tint(_iconGlow, evo, aura, a * _evolveGlowAlpha);
        Tint(_badgeGlow, evo && stars, aura, a * _evolveGlowAlpha);
        for (int i = 0; i < _pips.Length; i++) Tint(_pips[i], stars && i < _pipCount, _plain, a);
        Tint(_badge, evo && stars, _plain, a);
    }

    // demo: a petrified item gets a stone coat and a seconds-left pill. The coat is the stunning hex's (TeleDef.Look):
    // stone, or a chapter's ice or mud.
    private void DrawStone(ItemInstance it, float a)
    {
        bool stoned = it.Stun > 0f;
        if (stoned && it.StunLook != _coat)
        {
            _coat = it.StunLook;
            _stone.sprite = _layers.Coat(_coat);
        }
        Tint(_stone, stoned, _plain, a);
        Tint(_stonePill, stoned, _stonePillColor, a);
        _stoneTimer.enabled = stoned;
        if (!stoned) return;
        int s = Mathf.Min(_seconds.Length - 1, Mathf.CeilToInt(it.Stun));
        if (s != _timerShown)
        {
            _timerShown = s;
            _stoneTimer.text = _seconds[s];
        }
        _stoneTimer.alpha = a;
    }

    private SickStyle SickOf(HexLook look) =>
        look == HexLook.Ice ? _frost : look == HexLook.Mud ? _mud : look == HexLook.Vine ? _spore
        : look == HexLook.Blood ? _blood : _plague;

    // demo drawItemInBag: the fire flash and the plague tint with rising bubbles (or the sick hex's own look: frost,
    // mud).
    private void DrawBagOverlays(ItemInstance it, bool inBag, bool flashes, float time, float a)
    {
        bool flash = inBag && flashes && it.Flash > 0f;
        float fire = flash ? Mathf.Min(1f, it.Flash * 2.4f) : 0f;
        Tint(_flash, flash, _flashColor, a * fire);
        bool sick = inBag && it.Sick > 0f && it.Stun <= 0f;
        var look = SickOf(it.SickLook);
        if (sick && it.SickLook != _sickShown)
        {
            _sickShown = it.SickLook;
            _sickMark.sprite = look.Mark;
        }
        Tint(_sick, sick, look.Tint, a);
        Tint(_sickMark, sick, _plain, a);
        int n = it.Cells.Count * BubblesPerCell;
        for (int b = 0; b < n && b < _bubbles.Length; b++)
        {
            var s = _bubbles[b];
            s.enabled = sick;
            if (!sick) continue;
            var c = it.Cells[b / BubblesPerCell];
            int i = b % BubblesPerCell;
            // bubbles rise up the cell; frost specks drift down it (a negative Speed)
            float u = Mathf.Repeat(time * Mathf.Abs(look.Speed) + i / 3f + c.X * 0.3f, 1f);
            float y = look.Speed >= 0f ? c.Y + 1f - u : c.Y + u;
            s.transform.localPosition = Local((c.X + 0.25f + i * 0.25f) * BakedCell, y * BakedCell);
            float r = (4f + u * 4f) / DotSpriteRadius;
            s.transform.localScale = new Vector3(r, r, 1f);
            s.color = Faded(look.Bubble, a * (1f - u));
        }
    }

    // A kind the player has never had: the "NEW" tag on the box's top-right corner (placed in Bind), over everything.
    private void DrawNew(bool on, float a)
    {
        Tint(_newPill, on, _newColor, a);
        _newLabel.enabled = on;
        if (on) _newLabel.alpha = a;
    }

    // The boosters that stay in the belly in a fight (ItemInstance.BuffOnly; the user's call, 2026-12-16: "show which
    // items it buffs with an effect flying into them, and its icon on them") on this item they buff, a badge each, as many
    // as there are slots: a round disc with the booster's picture on the box's bottom-right corner, a soft glow breathing
    // behind it. `show` is the fight's way out (BellyFrame.Fight): each picture flies out of its booster's cells (where
    // the belly draws them now, shrinking away with the board) on a bow, in a glow, as this item flies to the ring, gains
    // its disc and swells as it lands; back the same way when the fight ends. `shrink`: this item's size now over its
    // size in the ring (a dash takes it smaller). Called after Render.
    public void DrawBuffs(ItemInstance it, BellyFrame fr, StarRules stars, float show, float shrink, float time)
    {
        int n = 0, slots = BuffSlots;
        var t = transform;
        float k = t.localScale.x;
        if (show > 0f && k > 0f)
        {
            var buffs = it.Buffs;
            for (int b = 0; b < buffs.Count && n < slots; b++)
            {
                var from = buffs[b];
                if (!from.BuffOnly || !from.InBag) continue;
                PlaceBuff(n++, from, fr, stars, show, BuffDisc * shrink, k, t.localPosition, time);
            }
        }
        HideBuffs(n);
    }

    public void HideBuffs() => HideBuffs(0);

    private int BuffSlots => _buffIcons == null || _buffDiscs == null || _buffGlows == null ? 0
        : Mathf.Min(_buffIcons.Length, Mathf.Min(_buffDiscs.Length, _buffGlows.Length));

    // Badges from `shown` on off.
    private void HideBuffs(int shown)
    {
        for (int i = shown; i < _buffsShown; i++)
        {
            _buffGlows[i].enabled = false;
            _buffDiscs[i].enabled = false;
            _buffIcons[i].enabled = false;
        }
        _buffsShown = shown;
    }

    // Badge i of booster `from`, `u` of its way from the booster to its place (0..1); `disc` screen px across at rest;
    // `k` and `root` this item's scale and place as Render left them (no tilt in the belly).
    private void PlaceBuff(int i, ItemInstance from, BellyFrame fr, StarRules stars, float u, float disc, float k, Vector3 root, float time)
    {
        // Screen px to this root's units.
        float unit = 1f / (k * LogicalFrame.PixelsPerUnit);
        var rest = Local(_bw * BakedCell, _bh * BakedCell) + new Vector3(-(BuffIn + i * BuffStep) * disc, BuffIn * disc, 0f) * unit;
        fr.ItemCenter(from, out float fx, out float fy);
        var start = (LogicalFrame.ToWorld(fx, fy) - root) / k;
        // As big as the booster shows there (its first cell's spot, its box's longer side).
        ShapeMath.Bounds(from.Cells, out int fbw, out int fbh);
        var c0 = from.Cells[0];
        int sx = from.Gx + c0.X, sy = from.Gy + c0.Y;
        float startSize = (fr.InGrid(sx, sy) ? fr.SpotCell(sx, sy) : fr.Cell) * Mathf.Max(fbw, fbh);
        var at = Vector3.Lerp(start, rest, u) + new Vector3(0f, BuffBow * Mathf.Sin(Mathf.PI * u) * unit, 0f);
        float pop = u > BuffPopFrom ? 1f + BuffPop * Mathf.Sin(Mathf.PI * (u - BuffPopFrom) / (1f - BuffPopFrom)) : 1f;

        var icon = _buffIcons[i];
        var picture = _art.Item(from.Id).PictureAt(from.Star, stars.Max);
        if (icon.sprite != picture) icon.sprite = picture;
        var size = picture != null ? picture.bounds.size : Vector3.one;
        float side = Mathf.Max(size.x, size.y) * LogicalFrame.PixelsPerUnit;
        float px = Mathf.Lerp(startSize, disc * BuffPicture, u) * pop;
        Badge(icon, at, side > 0f ? px / (side * k) : 0f, _plain, Mathf.Clamp01(u / BuffPictureIn));

        float d = Mathf.Clamp01((u - BuffDiscFrom) / (BuffDiscTo - BuffDiscFrom));
        Badge(_buffDiscs[i], at, disc * pop / (DiscSpriteSize * k), _plain, d * d * (3f - 2f * d));

        float rest01 = BuffGlowRest + BuffGlowBreath * Mathf.Sin(time * BuffGlowSpeed + i * 1.3f);
        float glow = Mathf.Max(Mathf.Sin(Mathf.PI * u), u * rest01);
        Badge(_buffGlows[i], at, disc * BuffGlow * pop / 2f / (GlowSpriteRadius * k), _buffGlowColor, glow);
    }

    private static void Badge(SpriteRenderer sr, Vector3 at, float scale, Color c, float alpha)
    {
        Tint(sr, alpha > 0f, c, alpha);
        if (alpha <= 0f) return;
        var t = sr.transform;
        t.localPosition = at;
        t.localScale = new Vector3(scale, scale, 1f);
    }

    // The quake's shadow (see _liftShadow) at `lift` (HopLift x HopHigh; 0 hides it): back to the cells' size against
    // the root's swell (`shrink`: the cells' size over the drawn one), LiftShadowFall cells further down the screen and
    // as dark as _liftShadowColor at a full bounce.
    private void DrawLiftShadow(float lift, float shrink, float a)
    {
        if (_liftShadow == null) return;
        bool on = lift > 0f;
        Tint(_liftShadow, on, _liftShadowColor, a * Mathf.Clamp01(lift));
        if (!on) return;
        var t = _liftShadow.transform;
        t.localScale = new Vector3(shrink, shrink, 1f);
        t.localPosition = _boxCentre + Local(0f, BakedCell * lift * LiftShadowFall * shrink);
    }

    private static void Place(Transform t, Vector3 at, Quaternion turn)
    {
        t.localPosition = at;
        t.localRotation = turn;
    }

    private static void Tint(SpriteRenderer r, bool on, Color c, float alpha)
    {
        r.enabled = on;
        if (on) r.color = Faded(c, alpha);
    }

    private static Color Faded(Color c, float alpha)
    {
        c.a *= alpha;
        return c;
    }

    // A point in the item's 88-px cell space (y down) as a local position (y up).
    private static Vector3 Local(float x, float y) => new Vector3(x / LogicalFrame.PixelsPerUnit, -y / LogicalFrame.PixelsPerUnit, 0f);
}
