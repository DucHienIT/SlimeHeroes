using System;
using System.Collections.Generic;

// Where a shelf item lies, kept on its floor entry (FloorLoot.Shelf) so the pile stays put while items come and go:
// the seed of its toss and, once tossed (or put down by a finger, ShelfDropAt), its turn (-1..1 of the most it may
// tilt) and its place (U / V: 0..1 across the room its picture leaves in the well).
public struct ShelfPlace
{
    public int Seed;
    public bool Tossed;
    public float U, V, Turn;
}

// A shelf item laid out (BellyLayout.LayShelf). Bw / Bh: its grid in cells and Place: where it lies (both set by the
// caller; a toss fills Place in); X / Y: its grid's centre; Cell: its cell size; Tilt: degrees, clockwise (90 more
// when it lies on its side).
public struct ShelfSpot
{
    public int Bw, Bh;
    public ShelfPlace Place;
    public float X, Y, Cell, Tilt;
}

// Shelf and item-icon geometry shared by the belly views and the input (demo: R.iconPos). The belly's cells and the
// tray as drawn are BellyFrame's. Logical px, y down.
public static class BellyLayout
{
    // Slack around a shelf item when picking (ui.js's slot slack).
    private const float PickSlack = 4f;

    // The shelf (prep only, ShelfView): the loot the last wave left, on a second tray board in the field. No slots:
    // its first ShelfCapacity floor items lie in a pile in the board's well. The board's frame fills the field from
    // under the upper teeth (140) to 424, above the wave preview's FIGHT button, which is all the preview keeps while
    // loot waits and moves down to 436 meanwhile (HudWavePreview._compactFightY), just over the lower teeth.
    public const int ShelfCapacity = 20;
    public const float ShelfTop = 140f;
    // The board's frame (Mimic/tray.png 9-sliced, centred). Its dark well is inset 14 / 18 / 14 / 14; the items lie in
    // the well less a 6 px margin.
    public const float ShelfWidth = 704f;
    public const float ShelfHeight = 284f;
    // The board's bottom edge: a held item whose centre is under it is off the shelf (BellyGestures).
    public const float ShelfBottom = ShelfTop + ShelfHeight;
    private const float ShelfAreaLeft = (LogicalFrame.Width - ShelfWidth) / 2f + 20f;
    private const float ShelfAreaTop = ShelfTop + 24f;
    private const float ShelfAreaWidth = ShelfWidth - 40f;
    private const float ShelfAreaHeight = ShelfHeight - 44f;
    // The toss (the user's call, 2026-11-03: a messy pile). An item is turned up to ShelfMaxTilt degrees (as far as the
    // well allows) and tries a lattice of ShelfTossCols x ShelfTossRows places over the well, each jittered up to
    // ShelfJitter of a step. It takes the one where its share of overlap with the items lying there (as a share of the
    // smaller of each two) is nearest its own draw up to ShelfMess, so a pile lies partly over itself even with room
    // left and crowds into the least overlap once the well is full; ShelfTie breaks even places.
    private const int ShelfTossCols = 10;
    private const int ShelfTossRows = 3;
    private const float ShelfJitter = 0.45f;
    public const float ShelfMaxTilt = 30f;
    public const float ShelfMess = 0.35f;
    private const float ShelfTie = 0.001f;

    public static int Shelved(int floorCount) => Math.Min(floorCount, ShelfCapacity);

    // Lays the first Shelved(floor.Count) floor items on the shelf (see the other LayShelf) and returns their count.
    // A toss is kept on the floor entry, so the first call after a drop tosses it, the same whoever
    // calls (ShelfView, BellyGestures).
    public static int LayShelf(float cell, IReadOnlyList<FloorLoot> floor, ShelfSpot[] spots)
    {
        int n = Shelved(floor.Count);
        for (int i = 0; i < n; i++)
        {
            ShapeMath.Bounds(floor[i].Item.Cells, out spots[i].Bw, out spots[i].Bh);
            spots[i].Place = floor[i].Shelf;
        }
        LayShelf(cell, n, spots);
        for (int i = 0; i < n; i++)
        {
            var f = floor[i];
            f.Shelf = spots[i].Place;
            f.ShelfX = spots[i].X;
            f.ShelfY = spots[i].Y;
        }
        return n;
    }

    // Lays n items (Bw / Bh and Place set) on the shelf at their true size: `cell`, the belly's and the tray's cell as
    // drawn (BellyFrame.Cell). One taller than the well lies on its side, drawn turned 90 degrees on the shelf only.
    // One already tossed lies where it landed, whatever came and went since; the rest are tossed in order, each onto
    // the ones lying there (ShelfToss). ShelfView draws later items over earlier ones. None leaves the well.
    public static void LayShelf(float cell, int n, ShelfSpot[] spots)
    {
        for (int i = 0; i < n; i++) if (spots[i].Place.Tossed) ShelfLay(cell, ref spots[i]);
        for (int i = 0; i < n; i++) if (!spots[i].Place.Tossed) ShelfToss(cell, spots, n, i);
    }

    // The topmost of the n laid shelf items whose grid, as drawn, holds (px, py), or -1.
    public static int ShelfPickAt(ShelfSpot[] spots, int n, float px, float py)
    {
        for (int i = n - 1; i >= 0; i--) if (ShelfHolds(spots[i], px, py)) return i;
        return -1;
    }

    // A laid shelf item's grid, as drawn (turned, PickSlack round it), holds (px, py).
    public static bool ShelfHolds(in ShelfSpot s, float px, float py)
    {
        double turn = s.Tilt * Math.PI / 180.0;
        float cos = (float)Math.Cos(turn), sin = (float)Math.Sin(turn);
        float dx = px - s.X, dy = py - s.Y;
        // Into the item's own axes: undo its clockwise tilt.
        float u = dx * cos + dy * sin, v = dy * cos - dx * sin;
        return Math.Abs(u) <= s.Bw * s.Cell / 2f + PickSlack && Math.Abs(v) <= s.Bh * s.Cell / 2f + PickSlack;
    }

    // Half the box round a laid item's tilted grid.
    public static void ShelfBox(in ShelfSpot s, out float hw, out float hh) =>
        HalfBox(s.Bw * s.Cell, s.Bh * s.Cell, s.Tilt, out hw, out hh);

    // Where an item of bw x bh cells lies when a finger lets it go on the shelf (BellyGestures): at `turn` (a shelf
    // item moved keeps its own, one from the belly or the tray lies square; on its side if it is taller than the well),
    // its grid's centre as near (x, y) as the well allows. Its Place counts as tossed, so LayShelf keeps it there.
    public static ShelfSpot ShelfDropAt(float cell, int bw, int bh, float turn, float x, float y)
    {
        var s = new ShelfSpot { Bw = bw, Bh = bh, Place = new ShelfPlace { Tossed = true, Turn = turn } };
        ShelfLay(cell, ref s);
        ShelfBox(s, out float hw, out float hh);
        s.Place.U = RoomShare(x - ShelfAreaLeft - hw, ShelfAreaWidth - 2f * hw);
        s.Place.V = RoomShare(y - ShelfAreaTop - hh, ShelfAreaHeight - 2f * hh);
        ShelfLay(cell, ref s);
        return s;
    }

    private static float RoomShare(float d, float room) => room > 0f ? Math.Max(0f, Math.Min(1f, d / room)) : 0f;

    // Lays an item from its place: its turn is a share of the most it may tilt in the well, and U / V spread its centre
    // over the room its tilted picture leaves there.
    private static void ShelfLay(float cell, ref ShelfSpot s)
    {
        float w = s.Bw * cell, h = s.Bh * cell;
        bool side = h > ShelfAreaHeight && w < h;
        if (side) { float t = w; w = h; h = t; }
        float tilt = s.Place.Turn * Math.Min(ShelfMaxTilt, FitTilt(w, h, ShelfAreaWidth, ShelfAreaHeight));
        HalfBox(w, h, tilt, out float hw, out float hh);
        s.Cell = cell;
        s.Tilt = (side ? 90f : 0f) + tilt;
        s.X = ShelfAreaLeft + hw + s.Place.U * Math.Max(0f, ShelfAreaWidth - 2f * hw);
        s.Y = ShelfAreaTop + hh + s.Place.V * Math.Max(0f, ShelfAreaHeight - 2f * hh);
    }

    // Tosses item i onto the items tossed before it (see ShelfMess), by its own seed: the same every time for the same
    // pile.
    private static void ShelfToss(float cell, ShelfSpot[] spots, int n, int i)
    {
        ref var s = ref spots[i];
        int seed = s.Place.Seed;
        float turn = ShelfNoise(seed, 0), mess = ShelfMess * (ShelfNoise(seed, 1) + 1f) / 2f;
        float best = float.MaxValue, bestU = 0.5f, bestV = 0.5f;
        for (int r = 0; r < ShelfTossRows; r++)
            for (int c = 0; c < ShelfTossCols; c++)
            {
                int salt = 3 * (r * ShelfTossCols + c);
                s.Place.U = Math.Max(0f, Math.Min(1f, (c + ShelfJitter * ShelfNoise(seed, 2 + salt)) / (ShelfTossCols - 1)));
                s.Place.V = Math.Max(0f, Math.Min(1f, (r + ShelfJitter * ShelfNoise(seed, 3 + salt)) / (ShelfTossRows - 1)));
                s.Place.Turn = turn;
                ShelfLay(cell, ref s);
                float shared = 0f;
                bool alone = true;
                for (int k = 0; k < n; k++)
                {
                    if (k == i || !spots[k].Place.Tossed) continue;
                    shared += ShelfShare(s, spots[k]);
                    alone = false;
                }
                float score = ShelfTie * (ShelfNoise(seed, 4 + salt) + 1f) / 2f;
                if (!alone) score += (shared - mess) * (shared - mess);
                if (score >= best) continue;
                best = score;
                bestU = s.Place.U;
                bestV = s.Place.V;
            }
        s.Place = new ShelfPlace { Seed = seed, Tossed = true, U = bestU, V = bestV, Turn = turn };
        ShelfLay(cell, ref s);
    }

    // How much of the smaller of two laid items the boxes round their tilted grids share, 0..1.
    private static float ShelfShare(in ShelfSpot a, in ShelfSpot b)
    {
        ShelfBox(a, out float ahw, out float ahh);
        ShelfBox(b, out float bhw, out float bhh);
        return BoxOverlap(a.X, a.Y, ahw, ahh, b.X, b.Y, bhw, bhh) / (4f * Math.Min(ahw * ahh, bhw * bhh));
    }

    // The area two boxes (centre, half sizes) share.
    private static float BoxOverlap(float ax, float ay, float ahw, float ahh, float bx, float by, float bhw, float bhh)
    {
        float ox = Math.Min(ax + ahw, bx + bhw) - Math.Max(ax - ahw, bx - bhw);
        float oy = Math.Min(ay + ahh, by + bhh) - Math.Max(ay - ahh, by - bhh);
        return ox > 0f && oy > 0f ? ox * oy : 0f;
    }

    // Half the box round a w x h box turned `tilt` degrees.
    private static void HalfBox(float w, float h, float tilt, out float hw, out float hh)
    {
        double turn = tilt * Math.PI / 180.0;
        float cos = (float)Math.Abs(Math.Cos(turn)), sin = (float)Math.Abs(Math.Sin(turn));
        hw = (w * cos + h * sin) / 2f;
        hh = (w * sin + h * cos) / 2f;
    }

    // The largest tilt in degrees at which a w x h box still fits in roomW x roomH (0 if it only fits square).
    private static float FitTilt(float w, float h, float roomW, float roomH) =>
        (float)(Math.Min(FitAngle(w, h, roomH), FitAngle(h, w, roomW)) * 180.0 / Math.PI);

    // The largest angle t >= 0 with a sin t + b cos t <= c: a sin t + b cos t = r sin(t + atan2(b, a)).
    private static double FitAngle(double a, double b, double c)
    {
        if (b >= c) return 0.0;
        double r = Math.Sqrt(a * a + b * b);
        return c >= r ? Math.PI / 2.0 : Math.Asin(c / r) - Math.Atan2(b, a);
    }

    // A fixed pseudo-random value in -1..1 for a toss seed, one per salt.
    private static float ShelfNoise(int seed, int salt)
    {
        uint n = (uint)(seed * 374761393 + salt * 668265263);
        n = (n ^ (n >> 13)) * 1103515245u;
        n ^= n >> 16;
        return (n & 0xFFFFu) / 32767.5f - 1f;
    }

    // Icon centre in cell units: the mean of the cell centres, moved to the nearest cell when an L shape's mean
    // falls outside every cell.
    public static void IconPos(List<Cell> cells, out float mx, out float my)
    {
        float sx = 0f, sy = 0f;
        foreach (var c in cells) { sx += c.X + 0.5f; sy += c.Y + 0.5f; }
        mx = sx / cells.Count;
        my = sy / cells.Count;
        foreach (var c in cells) if (mx >= c.X && mx <= c.X + 1 && my >= c.Y && my <= c.Y + 1) return;
        var best = cells[0];
        float bestD = float.MaxValue;
        foreach (var c in cells)
        {
            float dx = c.X + 0.5f - mx, dy = c.Y + 0.5f - my, d = dx * dx + dy * dy;
            if (d < bestD) { bestD = d; best = c; }
        }
        mx = best.X + 0.5f;
        my = best.Y + 0.5f;
    }

    // The top row's leftmost cell: where the star pips and the evolve badge sit.
    public static Cell FirstCell(List<Cell> cells)
    {
        var a = cells[0];
        foreach (var c in cells) if (c.Y < a.Y || (c.Y == a.Y && c.X < a.X)) a = c;
        return a;
    }
}
