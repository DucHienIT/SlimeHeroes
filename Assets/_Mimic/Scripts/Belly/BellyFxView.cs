using UnityEngine;

// The belly's own feedback (demo: R.drawFxBelly): rings on an item that
// merged, evolved or shrugged a hex off, and glowing cells where a hex landed: they flash in the hex's colour and
// fade through the stone colour, with a ring burst on the hex's centre (the demo had the stone glow only). A hex
// broken by its caster's death flashes its cells out the same way in the spell-broken colour, and the cells an item
// a foe took lay on flash out in the stolen colour (BellyView flies the item up to the foe). (Cells the belly grows
// unlock with ChestView's CellUnlockFx.) A ring
// follows its item (behind the slime in a fight, or where a shelf twin merged); it is not drawn while the item is held
// or gone.
public class BellyFxView : MonoBehaviour
{
    private const int MaxCells = 30;

    private struct Effect
    {
        public FxKind Kind;
        public ItemInstance Item;
        public float Life;
        public float Max;
        public int CellCount;
        // StoneBurst: the hex's colour; HexBroken: the spell-broken colour; Stolen: _stolenColor.
        public Color Color;
    }

    [SerializeField] private RingBurst[] _bursts;
    [SerializeField] private SpriteRenderer[] _cellGlows;
    [SerializeField] private int _bellyOrder;
    // Over the shelf's items (ShelfView: 1710 + place).
    [SerializeField] private int _shelfOrder;

    [Header("Lifetimes (s)")]
    [SerializeField] private float _sparkleLife;
    [SerializeField] private float _mergeLife;
    [SerializeField] private float _evolveLife;
    [SerializeField] private float _stoneLife;
    [SerializeField] private float _brokenLife;
    [SerializeField] private float _stolenLife;

    [Header("Colours")]
    [SerializeField] private Color _sparkleColor;
    [SerializeField] private Color _mergeColor;
    [SerializeField] private Color _evolveColor;
    [SerializeField] private Color _evolveMaxColor;
    [SerializeField] private Color _evolveFlashColor;
    [SerializeField] private Color _stoneColor;
    [SerializeField] private Color _stolenColor;

    private Effect[] _effects;
    private Cell[][] _cells;
    private int _burstsUsed;
    private int _glowsUsed;
    private int _glowsShown;

    private void Awake()
    {
        _effects = new Effect[_bursts.Length];
        _cells = new Cell[_effects.Length][];
        for (int i = 0; i < _cells.Length; i++) _cells[i] = new Cell[MaxCells];
    }

    public void Clear()
    {
        for (int i = 0; i < _effects.Length; i++) _effects[i].Life = 0f;
    }

    public void OnItemFx(in FxEvent e)
    {
        float life = e.Kind == FxKind.Evolve ? _evolveLife : e.Kind == FxKind.MergeFx ? _mergeLife : _sparkleLife;
        int i = Free();
        _effects[i] = new Effect { Kind = e.Kind, Item = e.Item, Life = life, Max = life };
    }

    // Feedback.Cells is cleared after the router's dispatch, so the cells are copied out now. color: the event's
    // tint resolved (the hex's colour for a StoneBurst, the spell-broken one for a HexBroken).
    public void OnCellFx(in FxEvent e, Feedback fb, Color color) =>
        AddCells(e, fb, e.Kind == FxKind.HexBroken ? _brokenLife : _stoneLife, color);

    // The cells a stolen item left (FxKind.Stolen).
    public void OnStolen(in FxEvent e, Feedback fb) => AddCells(e, fb, _stolenLife, _stolenColor);

    private void AddCells(in FxEvent e, Feedback fb, float life, Color color)
    {
        int i = Free();
        int n = Mathf.Min(e.CellCount, MaxCells);
        for (int c = 0; c < n; c++) _cells[i][c] = fb.Cells[e.CellStart + c];
        _effects[i] = new Effect { Kind = e.Kind, Life = life, Max = life, CellCount = n, Color = color };
    }

    private int Free()
    {
        int oldest = 0;
        for (int i = 0; i < _effects.Length; i++)
        {
            if (_effects[i].Life <= 0f) return i;
            if (_effects[i].Life < _effects[oldest].Life) oldest = i;
        }
        return oldest;
    }

    public void Tick(RunManager run, BellyFrame fr, float dt, StarRules stars)
    {
        _burstsUsed = 0;
        _glowsUsed = 0;
        for (int i = 0; i < _effects.Length; i++)
        {
            ref var f = ref _effects[i];
            if (f.Life <= 0f) continue;
            f.Life -= dt;
            if (f.Life <= 0f) { f.Item = null; continue; }
            float a = f.Life / f.Max;
            if (f.Kind == FxKind.StoneBurst) HexCells(fr, _cells[i], f.CellCount, Color.Lerp(_stoneColor, f.Color, a * a), f.Color, a, true);
            else if (f.Kind == FxKind.HexBroken) HexCells(fr, _cells[i], f.CellCount, f.Color, f.Color, a, true);
            else if (f.Kind == FxKind.Stolen) HexCells(fr, _cells[i], f.CellCount, f.Color, f.Color, a, false);
            else DrawRing(run, fr, f, a, stars);
        }
        for (int i = _burstsUsed; i < _bursts.Length; i++) if (_bursts[i].InUse) _bursts[i].Hide();
        for (int i = _glowsUsed; i < _glowsShown; i++) _cellGlows[i].enabled = false;
        _glowsShown = _glowsUsed;
    }

    // A hex's cells glowing, and a ring burst on their centre (the warning's, HexView: the middle of their bounds on the
    // grid; in a fight the middle of those that show, out on the items, or the slime's when none does and `onHero`).
    private void HexCells(BellyFrame fr, Cell[] cells, int n, Color cellColor, Color ringColor, float a, bool onHero)
    {
        int shown = DrawCells(fr, cells, n, cellColor, a, out float sx, out float sy);
        if (n == 0) return;
        float x, y;
        if (fr.Fight <= 0f)
        {
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            for (int i = 0; i < n; i++)
            {
                minX = Mathf.Min(minX, cells[i].X); minY = Mathf.Min(minY, cells[i].Y);
                maxX = Mathf.Max(maxX, cells[i].X); maxY = Mathf.Max(maxY, cells[i].Y);
            }
            float cs = fr.Cell;
            x = fr.CellX(minX) + (maxX - minX + 1) * cs / 2f;
            y = fr.CellY(minY) + (maxY - minY + 1) * cs / 2f;
        }
        else if (shown > 0)
        {
            x = sx / shown;
            y = sy / shown;
        }
        else if (onHero)
        {
            x = fr.HeroX;
            y = fr.HeroMidY;
        }
        else return;
        Burst(x, y, a, ringColor, _bellyOrder);
    }

    // The cells that show, where they are drawn (BellyFrame.Spot*): how many, and the sum of their centres.
    private int DrawCells(BellyFrame fr, Cell[] cells, int n, Color color, float a, out float sx, out float sy)
    {
        var c = color;
        c.a *= a;
        sx = sy = 0f;
        int shown = 0;
        for (int i = 0; i < n && _glowsUsed < _cellGlows.Length; i++)
        {
            int x = cells[i].X, y = cells[i].Y;
            if (!fr.InGrid(x, y) || !fr.SpotOn(x, y)) continue;
            float cell = fr.SpotCell(x, y), k = cell / ItemView.BakedCell;
            var g = _cellGlows[_glowsUsed++];
            g.enabled = true;
            g.color = c;
            g.transform.localScale = new Vector3(k, k, 1f);
            g.transform.localPosition = LogicalFrame.ToWorld(fr.SpotX(x, y), fr.SpotY(x, y));
            sx += fr.SpotX(x, y) + cell / 2f;
            sy += fr.SpotY(x, y) + cell / 2f;
            shown++;
        }
        return shown;
    }

    private void DrawRing(RunManager run, BellyFrame fr, in Effect f, float a, StarRules stars)
    {
        var it = f.Item;
        // Only merges and evolutions show on the shelf; none while it is up in the evolve banner.
        if (it.InBanner || (!it.InBag && f.Kind == FxKind.Sparkle)) return;
        if (!fr.Locate(it, run.Phase == RunPhase.Prep ? run.Combat.Floor : null, out float x, out float y)) return;
        int order = it.InBag ? _bellyOrder : _shelfOrder;
        if (f.Kind == FxKind.Sparkle) Burst(x, y, a, _sparkleColor, order);
        else if (f.Kind == FxKind.MergeFx) Burst(x, y, a, _mergeColor, order);
        else if (!it.InBag) Burst(x, y, a, _evolveColor, order);
        else
        {
            Burst(x, y, a, it.Star >= stars.Max ? _evolveMaxColor : _evolveColor, order);
            Burst(x, y, Mathf.Max(0f, a - 0.3f), _evolveFlashColor, order);
        }
    }

    private void Burst(float x, float y, float a, Color c, int order)
    {
        if (_burstsUsed >= _bursts.Length) return;
        _bursts[_burstsUsed++].Draw(x, y, a, c, order);
    }
}
