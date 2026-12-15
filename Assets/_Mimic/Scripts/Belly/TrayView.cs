using UnityEngine;

// The loot tray under the chest (demo: R.drawTray, a row of slots there): the TrayGrid's cells on the tray board,
// open ones as the belly's sockets and the rest as its locked planks, each tray item on its cells, a merge tag over
// the item a drop would merge into (or swap with). It sits where BellyFrame puts it, its "LOOT" plaque on the board's
// top edge. The held item's green / red cells are DragView's. A column that opens unlocks with CellUnlockFx.
public class TrayView : MonoBehaviour
{
    private const float MergeTagLift = 8f;

    [SerializeField] private SpriteRenderer _board;
    // The ribbon and its text, their origin on the board's frame top.
    [SerializeField] private Transform _plaque;
    // One per tray cell, row-major (Rows x Cols); each shows _openSprite or _lockedSprite.
    [SerializeField] private SpriteRenderer[] _cells;
    [SerializeField] private Sprite _openSprite;
    [SerializeField] private Sprite _lockedSprite;
    // One per tray cell: as many items as the tray can hold.
    [SerializeField] private ItemView[] _items;
    [SerializeField] private MergeTag _mergeTag;
    [SerializeField] private CellUnlockFx _unlock;

    // An item drawn popping into its cells (PopIn), for the frame it was asked for only: the first-run guide's weapon for
    // the throw lesson, put into the tray while the fight is held (no sim clock runs then for a pop of the item's own).
    private const float PopOvershoot = 1.70158f;
    private ItemInstance _popItem;
    private float _popU;
    private int _popFrame = -1;
    private int _laidOut = -1;
    private int _laidOutFrame = -1;
    // Cells a TrayOpen named, unlocked at the next Tick once they are laid out.
    private Cell[] _opening;
    private int _openingCount;

    // FxKind.TrayOpen. The cells keep their lock till the next Tick plays the unlock (Feedback.Cells is cleared after
    // the dispatch, so they are copied out now).
    public void OnOpened(in FxEvent e, Feedback fb, TrayGrid tray)
    {
        if (_opening == null) _opening = new Cell[_cells.Length];
        for (int c = 0; c < e.CellCount && _openingCount < _opening.Length; c++)
        {
            var cell = fb.Cells[e.CellStart + c];
            int i = cell.Y * tray.Cols + cell.X;
            if (i < 0 || i >= _cells.Length) continue;
            _opening[_openingCount++] = cell;
            _cells[i].sprite = _lockedSprite;
        }
    }

    // This frame, `it` pops into its tray cells at u: hidden below 0, from nothing past its size and back to it over 0..1
    // (back-out), as it lies from 1. Asked again each frame it applies (TutorialManager); any other frame it lies as is.
    public void PopIn(ItemInstance it, float u)
    {
        _popItem = it;
        _popU = u;
        _popFrame = Time.frameCount;
    }

    // A run left: no unlock carries over.
    public void StopFx()
    {
        _openingCount = 0;
        _unlock.Stop();
    }

    public void Tick(RunManager run, BellyFrame fr, BellyGestures g, float time)
    {
        var stars = run.Data.Rules.Star;
        var tray = run.Tray;
        if (tray.OpenCols != _laidOut || fr.Version != _laidOutFrame) Layout(fr, tray);
        for (int c = 0; c < _openingCount; c++)
        {
            var sr = _cells[_opening[c].Y * tray.Cols + _opening[c].X];
            _unlock.Play(sr, _opening[c].Y, () => sr.sprite = _openSprite);
        }
        _openingCount = 0;
        float x0 = fr.TrayX0(tray), top = fr.TrayTop, cs = fr.Cell;
        bool dragging = g != null && g.Dragging;
        ItemInstance mergeInto = null;
        float tagX = 0f, tagY = 0f;
        // A held tray item is out of the grid until the drop (TrayGrid.Hold): DragView draws it.
        var items = tray.Items;
        int n = Mathf.Min(items.Count, _items.Length);
        for (int i = 0; i < n; i++)
        {
            var it = items[i];
            // Up in the evolve banner: it comes down into its cells from there (ItemFlight).
            if (it.InBanner) { _items[i].Hide(); continue; }
            bool popping = it == _popItem && _popFrame == Time.frameCount && _popU < 1f;
            if (popping && _popU <= 0f) { _items[i].Hide(); continue; }
            // A swap's other item is marked as a merge's twin, its tag reading "SWAP".
            bool merge = dragging && (g.Merge == it || g.Swap == it);
            var pose = new ItemPose { X = x0 + it.Tx * cs, Y = top + it.Ty * cs, Cell = cs, Alpha = 1f, Charge = -1f, MergeGlow = merge };
            // A swap's flight (ItemFlight) moves it there, over the board; a pop draws it over the board too.
            bool flying = ItemFlight.Apply(it, ref pose);
            if (popping)
            {
                Pop(it, ref pose, _popU);
                flying = true;
            }
            _items[i].SetFlying(flying);
            _items[i].Render(it, stars, time, pose);
            if (flying) pose = new ItemPose { X = x0 + it.Tx * cs, Y = top + it.Ty * cs, Cell = cs };
            if (!merge) continue;
            ShapeMath.Bounds(it.Cells, out int bw, out _);
            mergeInto = it;
            tagX = pose.X + bw * cs / 2f;
            tagY = pose.Y - MergeTagLift;
        }
        for (int i = n; i < _items.Length; i++) _items[i].Hide();
        if (mergeInto == null) _mergeTag.Hide();
        else if (mergeInto == g.Swap) _mergeTag.Show(tagX, tagY, g.Item.Star, false, true);
        else _mergeTag.Show(tagX, tagY, mergeInto.Star + 1, mergeInto.Star + 1 >= stars.EvolveAt, false);
    }

    // The pose swollen about its centre on a back-out from nothing (PopIn), fading in over the first quarter.
    private static void Pop(ItemInstance it, ref ItemPose pose, float u)
    {
        float v = u - 1f, s = 1f + (PopOvershoot + 1f) * v * v * v + PopOvershoot * v * v;
        ShapeMath.Bounds(it.Cells, out int bw, out int bh);
        float cx = pose.X + bw * pose.Cell / 2f, cy = pose.Y + bh * pose.Cell / 2f;
        pose.Cell *= s;
        pose.X = cx - bw * pose.Cell / 2f;
        pose.Y = cy - bh * pose.Cell / 2f;
        pose.Alpha = Mathf.Clamp01(u * 4f);
    }

    // The cells (a locked one opens when a column does), the board round them and its plaque. The cell
    // sprites are the belly's, the same size, their pivot on the top-left corner.
    private void Layout(BellyFrame fr, TrayGrid tray)
    {
        // an unlock under way ends where the cells move
        _unlock.Stop();
        _laidOut = tray.OpenCols;
        _laidOutFrame = fr.Version;
        float x0 = fr.TrayX0(tray), top = fr.TrayTop, cs = fr.Cell;
        float k = fr.ArtScale;
        float inset = (cs - _openSprite.bounds.size.x * LogicalFrame.PixelsPerUnit * k) / 2f;
        for (int i = 0; i < _cells.Length; i++)
        {
            int x = i % tray.Cols, y = i / tray.Cols;
            var sr = _cells[i];
            bool on = y < tray.Rows;
            sr.gameObject.SetActive(on);
            if (!on) continue;
            sr.sprite = tray.IsOpen(x, y) ? _openSprite : _lockedSprite;
            sr.transform.localScale = new Vector3(k, k, 1f);
            sr.transform.localPosition = LogicalFrame.ToWorld(x0 + x * cs + inset, top + y * cs + inset);
        }
        fr.TrayFrame(tray, out float w, out float h);
        SpriteFit.Board(_board, LogicalFrame.Width / 2f, fr.TrayY, w, h);
        _plaque.localPosition = LogicalFrame.ToWorld(LogicalFrame.Width / 2f, fr.TrayY);
    }
}
