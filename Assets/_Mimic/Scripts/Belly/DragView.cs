using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

// The item under the finger (demo: R.drawDrag), where BellyGestures shows it (HeldX / HeldY: lifted DragLift above
// the finger, or a shelf item where the finger took it): green / red cells where it
// would land, a gold ring and tag on a merge or swap target. The boosts it would give or get are BoostView's (the
// demo's dashed synergy rings and stars were dropped for them, 2026-11-06). From a press on, dashed lines run from it
// to every twin it could merge with now (RunManager.CollectTwins; not in the demo). Over the shelf (prep, not in the
// demo) it is drawn where it will lie, as the shelf draws it, or, over a shelf twin, lifted with the ring and tag on the
// twin. Only between waves: the spit aim over the field went on 2026-12-15 with every touch in a fight, the tray's cells
// with the tray.
public class DragView : MonoBehaviour
{
    private const float CellDotSprite = 16f;
    private const float RingSpriteRadius = 50f;
    private const float MergeRingRadius = 44f;
    private const float MergeTagLift = 60f;
    // The ghost grows a little over the belly.
    private const float LiftScale = 1.06f;
    // The merge lines (the user's call, 2026-11-06): from LineDelay after the press (so a tap hardly shows them) they
    // fade in over LineFade; each keeps LineTrim of a cell off both items' centres, and its dashes walk to the twin.
    private const float LineDelay = 0.1f;
    private const float LineFade = 0.15f;
    private const float LineTrim = 0.4f;
    private const float LineDash = 14f;
    private const float LineGap = 10f;
    private const float LineWidth = 6f;
    private const float LineSpeed = 70f;

    [SerializeField] private ItemView _ghost;
    // The drop cells: the held item's (4 at most), then, for a swap, the other item's where it goes.
    [SerializeField] private SpriteRenderer[] _cells;
    // The merge lines' dashes, under the ghost and over the belly and shelf items.
    [SerializeField] private DashPool _mergeLines;
    [SerializeField] private SpriteRenderer _mergeRing;
    [SerializeField] private MergeTag _mergeTag;

    [Header("Ghost alpha per zone")]
    [SerializeField] private float _alphaBag;
    [FormerlySerializedAs("_alphaTray")] [SerializeField] private float _alphaShelf;

    [Header("Colours")]
    [SerializeField] private Color _fits;
    [SerializeField] private Color _blocked;
    // The cells a swap's other item goes to.
    [SerializeField] private Color _swapTo;
    [SerializeField] private Color _gold;
    [SerializeField] private Color _mergeLine;

    private readonly List<ItemInstance> _twins = new List<ItemInstance>(8);

    // The ghost's top edge as drawn this frame (logical y), or -1 with nothing held: ItemInfoCard keeps out of its way.
    public float GhostTop { get; private set; } = -1f;
    // The ghost as drawn this frame, lifted with its block (BoostView puts its arrow on it); GhostLifted is false with
    // nothing held or with the ghost lying bare over the shelf.
    public bool GhostLifted { get; private set; }
    public ItemPose GhostPose { get; private set; }

    public void Tick(RunManager run, BellyGestures g, float time)
    {
        bool active = g != null && g.Dragging;
        int cellsUsed = 0;
        bool merge = false;
        GhostLifted = false;
        if (active)
        {
            var it = g.Item;
            float cx = g.HeldX, cy = g.HeldY;
            // A merge target wears the ring and tag instead of drop cells. A swap's other item wears them too, over the
            // held item's drop cells, and the cells it goes to show in _swapTo.
            bool target = g.Merge != null;
            if (g.Zone == DropZone.Bag)
            {
                if (!target) cellsUsed = DrawCells(run, g);
                merge = target || g.Swap != null;
            }
            if (g.Swap != null) cellsUsed = DrawSwapCells(run, g, cellsUsed);
            // A shelf twin (prep) wears the ring and tag where it lies.
            if (g.Zone == DropZone.Shelf) merge = g.Merge != null;
            if (merge) DrawMerge(run, g, time);
            DrawGhost(run, g, it, cx, cy, time);
        }
        else
        {
            _ghost.Hide();
            GhostTop = -1f;
        }
        DrawMergeLines(run, g, time);
        for (int i = cellsUsed; i < _cells.Length; i++) _cells[i].enabled = false;
        _mergeRing.enabled = merge;
        if (!merge) _mergeTag.Hide();
    }

    private int DrawCells(RunManager run, BellyGestures g)
    {
        int used = 0;
        var bag = run.Bag;
        var c = g.Valid ? _fits : _blocked;
        var fr = g.Frame;
        float k = fr.ArtScale;
        foreach (var cell in g.Item.Cells)
        {
            int x = g.Gx + cell.X, y = g.Gy + cell.Y;
            if (!bag.Inside(x, y) || used >= _cells.Length) continue;
            var sr = _cells[used++];
            sr.enabled = true;
            sr.color = c;
            sr.transform.localScale = new Vector3(k, k, 1f);
            sr.transform.localPosition = LogicalFrame.ToWorld(fr.CellX(x), fr.CellY(y));
        }
        return used;
    }

    // Where a swap's other item goes (BellyGestures.SwapCells on SwapGx / SwapGy), in the belly the held item left;
    // nothing for a shelf item's partner, which goes to the shelf. After the `used` cells; returns the cells used.
    private int DrawSwapCells(RunManager run, BellyGestures g, int used)
    {
        if (g.From == DragSource.Floor) return used;
        var fr = g.Frame;
        float x0 = fr.X0, top = fr.Top, cs = fr.Cell, k = fr.ArtScale;
        var cells = g.SwapCells;
        for (int i = 0; i < cells.Count && used < _cells.Length; i++)
        {
            int x = g.SwapGx + cells[i].X, y = g.SwapGy + cells[i].Y;
            var sr = _cells[used++];
            sr.enabled = true;
            sr.color = _swapTo;
            sr.transform.localScale = new Vector3(k, k, 1f);
            sr.transform.localPosition = LogicalFrame.ToWorld(x0 + x * cs, top + y * cs);
        }
        return used;
    }

    // The belly or shelf item a drop merges into ("MERGE" / "EVOLVE" and its next star) or the belly item it swaps with
    // ("SWAP" and the held item's star, which that place gets).
    private void DrawMerge(RunManager run, BellyGestures g, float time)
    {
        var fr = g.Frame;
        bool swap = g.Merge == null;
        var target = swap ? g.Swap : g.Merge;
        float px, py;
        if (g.Zone == DropZone.Shelf)
        {
            px = g.MergeSpot.X;
            py = g.MergeSpot.Y;
        }
        else fr.ItemCenter(target, out px, out py);
        float r = (MergeRingRadius * fr.ArtScale + Mathf.Sin(time * 12f) * 4f) / RingSpriteRadius;
        _mergeRing.transform.localPosition = LogicalFrame.ToWorld(px, py);
        _mergeRing.transform.localScale = new Vector3(r, r, 1f);
        _mergeRing.color = _gold;
        int next = swap ? g.Item.Star : target.Star + 1;
        _mergeTag.Show(px, py - MergeTagLift, next, next >= run.Data.Rules.Star.EvolveAt, swap);
    }

    // From the pressed item (where it lies, or where it shows once lifted) to each twin where it lies.
    private void DrawMergeLines(RunManager run, BellyGestures g, float time)
    {
        _mergeLines.Begin();
        float a = g != null && g.Pressed ?Mathf.Clamp01((g.HeldFor - LineDelay) / LineFade) : 0f;
        if (a > 0f) run.CollectTwins(g.Item, _twins);
        else _twins.Clear();
        if (_twins.Count > 0)
        {
            var fr = g.Frame;
            var shelf = run.Phase == RunPhase.Prep ? run.Combat.Floor : null;
            float fx, fy;
            if (g.Dragging)
            {
                fx = g.HeldX;
                fy = g.HeldY;
            }
            else if (!fr.Locate(g.Item, shelf, out fx, out fy))
            {
                fx = g.X;
                fy = g.Y;
            }
            var c = _mergeLine;
            c.a *= a;
            var style = new DashPool.Style { Dash = LineDash, Gap = LineGap, Offset = -time * LineSpeed, Width = LineWidth, Color = c };
            float trim = LineTrim * fr.Cell;
            var from = new Vector2(fx, fy);
            for (int i = 0; i < _twins.Count; i++)
            {
                if (!fr.Locate(_twins[i], shelf, out float tx, out float ty)) continue;
                var to = new Vector2(tx, ty);
                var d = to - from;
                float len = d.magnitude;
                if (len <= 2f * trim) continue;
                d /= len;
                _mergeLines.Line(from + d * trim, to - d * trim, style);
            }
        }
        _mergeLines.End();
    }

    private void DrawGhost(RunManager run, BellyGestures g, ItemInstance it, float cx, float cy, float time)
    {
        // Over the shelf it lies where it will land: the bare picture, at the shelf's size and turn. A full shelf takes
        // nothing: it stays under the finger.
        if (g.Zone == DropZone.Shelf && g.Valid)
        {
            var s = g.ShelfDrop;
            var lie = new ItemPose
            {
                X = s.X - s.Bw * s.Cell / 2f, Y = s.Y - s.Bh * s.Cell / 2f, Cell = s.Cell, Tilt = s.Tilt,
                Alpha = _alphaShelf, Charge = -1f, Bare = true,
            };
            _ghost.Render(it, run.Data.Rules.Star, time, lie);
            GhostTop = lie.Y;
            return;
        }
        float cell = g.Frame.Cell;
        float cs = g.Zone == DropZone.Shelf ? cell : cell * LiftScale;
        ShapeMath.Bounds(it.Cells, out int bw, out int bh);
        float alpha = g.Zone == DropZone.Bag ? _alphaBag : _alphaShelf;
        var pose = new ItemPose
        {
            X = cx - bw * cs / 2f, Y = cy - bh * cs / 2f, Cell = cs, Alpha = alpha, Charge = -1f,
            MergeGlow = g.Merge != null || g.Swap != null,
        };
        _ghost.Render(it, run.Data.Rules.Star, time, pose);
        GhostTop = pose.Y;
        GhostPose = pose;
        GhostLifted = true;
    }
}
