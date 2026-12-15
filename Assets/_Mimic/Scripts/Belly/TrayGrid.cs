using System;
using System.Collections.Generic;

// The loot tray (not in the demo, which had a row of slots): a small grid under the belly, Rows x Cols, opened
// column by column (MimicRules.TrayCap, the tray talent, Forked Tongue). The open columns are the middle ones, the
// closed ones split between both sides (an odd count leaves the extra one on the right), so a column opening never
// closes another. Items keep their shape and turn in it as in the belly, but it only stores them: nothing in it fires
// or buffs. RunManager owns it.
public class TrayGrid
{
    private ItemInstance[,] _grid;
    // The cells of the item a finger holds, kept for it until the drop: loot, chew-backs and the wave-end sweep
    // pass them by, so the item can always go back (BellyGestures holds and releases it).
    private bool[,] _held;
    private ItemInstance _holder;
    // Taken cells while Fits plays loot in flight forward.
    private bool[,] _taken;
    private readonly List<ItemInstance> _items = new List<ItemInstance>(12);
    private readonly List<Cell> _rotated = new List<Cell>(4);
    private readonly List<Cell> _nudges = new List<Cell>(24);
    // An item's cells at each of the four turns from its own, for FindSpot.
    private readonly List<Cell>[] _turns = { new List<Cell>(4), new List<Cell>(4), new List<Cell>(4), new List<Cell>(4) };

    public int Cols { get; private set; }
    public int Rows { get; private set; }
    public int OpenCols { get; private set; }
    // The leftmost open column.
    public int FirstOpen => (Cols - OpenCols) / 2;
    public bool Full => OpenCols >= Cols;
    public ItemInstance Holder => _holder;

    public IReadOnlyList<ItemInstance> Items => _items;
    // The same list for the sim's own loops: List<T>'s enumerator is a struct, the interface's is boxed.
    internal List<ItemInstance> ItemList => _items;

    // A new run: an empty tray with its middle `open` columns open.
    public void Prepare(int cols, int rows, int open)
    {
        if (_grid == null || Cols != cols || Rows != rows)
        {
            Cols = cols;
            Rows = rows;
            _grid = new ItemInstance[rows, cols];
            _held = new bool[rows, cols];
            _taken = new bool[rows, cols];
        }
        Array.Clear(_grid, 0, _grid.Length);
        foreach (var it in _items) it.Tx = it.Ty = -1;
        _items.Clear();
        Release();
        OpenCols = Math.Max(0, Math.Min(open, cols));
    }

    public void Open(int cols) => OpenCols = Math.Min(Cols, OpenCols + cols);

    public bool Inside(int x, int y) => x >= 0 && y >= 0 && x < Cols && y < Rows;
    public bool IsOpen(int x, int y) => Inside(x, y) && x >= FirstOpen && x < FirstOpen + OpenCols;
    public ItemInstance At(int x, int y) => Inside(x, y) ? _grid[y, x] : null;

    public bool CanPlace(ItemInstance it, int x, int y) => CanPlace(it, it.Cells, x, y);

    private bool CanPlace(ItemInstance it, List<Cell> cells, int x, int y)
    {
        foreach (var c in cells)
        {
            int cx = x + c.X, cy = y + c.Y;
            if (!IsOpen(cx, cy)) return false;
            var o = _grid[cy, cx];
            if (o != null && o != it) return false;
            if (_held[cy, cx] && it != _holder) return false;
        }
        return true;
    }

    public void Place(ItemInstance it, int x, int y)
    {
        Remove(it);
        it.Tx = x;
        it.Ty = y;
        foreach (var c in it.Cells) _grid[y + c.Y, x + c.X] = it;
        _items.Add(it);
    }

    public void Remove(ItemInstance it)
    {
        int i = _items.IndexOf(it);
        if (i < 0) return;
        _items.RemoveAt(i);
        for (int y = 0; y < Rows; y++) for (int x = 0; x < Cols; x++) if (_grid[y, x] == it) _grid[y, x] = null;
        it.Tx = it.Ty = -1;
    }

    // Rotate in place, nudging if it no longer fits (as Bag.TryRotate).
    public bool TryRotate(ItemInstance it)
    {
        ShapeMath.Rotate(it.Def.Shape, it.Rot + 1, _rotated);
        ShapeMath.TurnNudges(it.Cells, _rotated, _nudges);
        int x = it.Tx, y = it.Ty;
        for (int i = 0; i < _nudges.Count; i++)
        {
            var d = _nudges[i];
            if (!CanPlace(it, _rotated, x + d.X, y + d.Y)) continue;
            Remove(it);
            it.SetRot(it.Rot + 1);
            Place(it, x + d.X, y + d.Y);
            return true;
        }
        return false;
    }

    // The leftmost open spot it fits, turned if it must (its own turn first). False if there is none.
    public bool Add(ItemInstance it)
    {
        if (!FirstSpot(it, out int x, out int y, out int turn)) return false;
        it.SetRot(it.Rot + turn);
        Place(it, x, y);
        return true;
    }

    // Where Add would put it: the spot and how many quarter turns more it would take.
    public bool FirstSpot(ItemInstance it, out int x, out int y, out int turn) => FindSpot(it, null, out x, out y, out turn);

    // Whether `it` would still find a spot once the items in `incoming` (loot on its way) had each taken the
    // spot Add gives them, in order.
    public bool Fits(ItemInstance it, List<ItemInstance> incoming)
    {
        for (int y = 0; y < Rows; y++) for (int x = 0; x < Cols; x++) _taken[y, x] = !IsOpen(x, y) || _grid[y, x] != null || _held[y, x];
        for (int i = 0; i < incoming.Count; i++)
        {
            if (!FindSpot(incoming[i], _taken, out int x, out int y, out int turn)) continue;
            foreach (var c in _turns[turn]) _taken[y + c.Y, x + c.X] = true;
        }
        return FindSpot(it, _taken, out _, out _, out _);
    }

    // Takes the item out but keeps its cells for it until Release.
    public void Hold(ItemInstance it)
    {
        Release();
        if (it.Tx < 0) return;
        foreach (var c in it.Cells) _held[it.Ty + c.Y, it.Tx + c.X] = true;
        _holder = it;
        Remove(it);
    }

    public void Release()
    {
        if (_held != null) Array.Clear(_held, 0, _held.Length);
        _holder = null;
    }

    // Open columns left to right, rows top to bottom, each of the four turns from the item's own (`turn` quarter turns
    // more): the first spot clear of taken cells (of the tray's own rules when null).
    private bool FindSpot(ItemInstance it, bool[,] taken, out int sx, out int sy, out int turn)
    {
        for (int r = 0; r < 4; r++) ShapeMath.Rotate(it.Def.Shape, it.Rot + r, _turns[r]);
        for (int x = FirstOpen; x < FirstOpen + OpenCols; x++)
        {
            for (int y = 0; y < Rows; y++)
            {
                for (turn = 0; turn < 4; turn++)
                {
                    var cells = _turns[turn];
                    if (taken != null ? !Free(taken, cells, x, y) : !CanPlace(it, cells, x, y)) continue;
                    sx = x;
                    sy = y;
                    return true;
                }
            }
        }
        sx = sy = turn = -1;
        return false;
    }

    private bool Free(bool[,] taken, List<Cell> cells, int x, int y)
    {
        foreach (var c in cells)
        {
            int cx = x + c.X, cy = y + c.Y;
            if (!Inside(cx, cy) || taken[cy, cx]) return false;
        }
        return true;
    }
}
