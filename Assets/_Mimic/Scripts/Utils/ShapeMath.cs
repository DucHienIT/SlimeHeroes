using System.Collections.Generic;

public static class ShapeMath
{
    // The demo's nudges for a turn in place (Bag.tryRotate): where the turned shape's corner may go, from the item's own.
    private static readonly Cell[] DemoNudges =
    {
        new Cell(0, 0), new Cell(-1, 0), new Cell(0, -1), new Cell(-1, -1),
        new Cell(1, 0), new Cell(0, 1), new Cell(-2, 0), new Cell(0, -2),
    };

    // Where a turn in place may put the turned shape's corner, from the item's own corner, in the order to try
    // (Bag.TryRotate; the loot tray's too until it went): the demo's nudges, then every other spot where the turned shape still covers one of the
    // item's own cells, nearest its middle first. The demo's eight alone missed some: a bow standing at the tray's right
    // edge with a potion left of its top could not lie down on the free cell left of its bottom (bug 26, 2026-11-13).
    public static void TurnNudges(List<Cell> cells, List<Cell> turned, List<Cell> into)
    {
        into.Clear();
        for (int i = 0; i < DemoNudges.Length; i++) into.Add(DemoNudges[i]);
        int demo = into.Count;
        Bounds(cells, out int w, out int h);
        Bounds(turned, out int tw, out int th);
        for (int i = 0; i < cells.Count; i++)
        {
            for (int j = 0; j < turned.Count; j++)
            {
                var d = new Cell(cells[i].X - turned[j].X, cells[i].Y - turned[j].Y);
                if (IndexOf(into, d) >= 0) continue;
                int dist = OffMiddle(d, w, h, tw, th), at = into.Count;
                while (at > demo && OffMiddle(into[at - 1], w, h, tw, th) > dist) at--;
                into.Insert(at, d);
            }
        }
    }

    // How far the middle of a w x h box moves when it becomes a tw x th box with its corner moved by d (squared, in half
    // cells).
    private static int OffMiddle(Cell d, int w, int h, int tw, int th)
    {
        int dx = 2 * d.X + tw - w, dy = 2 * d.Y + th - h;
        return dx * dx + dy * dy;
    }

    private static int IndexOf(List<Cell> cells, Cell c)
    {
        for (int i = 0; i < cells.Count; i++) if (cells[i].X == c.X && cells[i].Y == c.Y) return i;
        return -1;
    }

    // Rotate 90 degrees clockwise (screen y down) rot times, then shift back to the (0,0) corner (demo: U.rotCells).
    public static void Rotate(List<Cell> shape, int rot, List<Cell> into)
    {
        into.Clear();
        int minX = int.MaxValue, minY = int.MaxValue;
        for (int i = 0; i < shape.Count; i++)
        {
            int x = shape[i].X, y = shape[i].Y;
            for (int r = 0; r < (rot & 3); r++) { int t = x; x = -y; y = t; }
            into.Add(new Cell(x, y));
            if (x < minX) minX = x;
            if (y < minY) minY = y;
        }
        for (int i = 0; i < into.Count; i++) into[i] = new Cell(into[i].X - minX, into[i].Y - minY);
    }

    // Whether a quarter turn changes the shape's cells (false for 1x1, 2x2 and anything else the same from every side).
    // Allocation-free: cell (x, y) turned and shifted back to the corner is (maxY - y, x - minX).
    public static bool Turns(List<Cell> shape)
    {
        if (shape.Count == 0) return false;
        int minX = int.MaxValue, minY = int.MaxValue, maxY = int.MinValue;
        for (int i = 0; i < shape.Count; i++)
        {
            if (shape[i].X < minX) minX = shape[i].X;
            if (shape[i].Y < minY) minY = shape[i].Y;
            if (shape[i].Y > maxY) maxY = shape[i].Y;
        }
        for (int i = 0; i < shape.Count; i++)
        {
            int tx = maxY - shape[i].Y, ty = shape[i].X - minX;
            bool found = false;
            for (int j = 0; j < shape.Count && !found; j++)
                found = shape[j].X - minX == tx && shape[j].Y - minY == ty;
            if (!found) return true;
        }
        return false;
    }

    public static void Bounds(List<Cell> cells, out int w, out int h)
    {
        w = 0; h = 0;
        foreach (var c in cells)
        {
            if (c.X + 1 > w) w = c.X + 1;
            if (c.Y + 1 > h) h = c.Y + 1;
        }
    }
}
