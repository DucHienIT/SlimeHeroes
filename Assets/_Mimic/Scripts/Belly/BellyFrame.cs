using System;

// The belly and the loot tray as drawn on this screen, for the belly's views and its touches. The logic keeps the
// demo's belly (Rules.Layout: 88-px cells from 640, whose edge sets the foes' lanes); the screen's is this one. The
// field above keeps its size down to Fpv.ViewBot; the Mimic's stats bar, its HP bar, the chest and the tray fill the
// height under it, the cells as big as it allows, up to Layout.CellMax: about 81 px on a 9:16 screen, the most from
// about 9:17.6 on. On a taller screen they stay right under the jaws and the height left over goes under the tray.
// Logical px, y down.
public class BellyFrame
{
    // The tray board's dark well round its grid (Mimic/tray.png 9-sliced, its frame's top on TrayY; inset 14 / 18 /
    // 14 / 14, as on the shelf), with TrayPad round the cells.
    public const float TrayWellSide = 14f;
    public const float TrayWellTop = 18f;
    public const float TrayWellBottom = 14f;
    public const float TrayPad = 2f;
    // The chest's wood above and below its grid and the gap down to the tray's frame, at a baked cell (chest_body);
    // the margin under the tray.
    private const float ChestAbove = 24f;
    private const float ChestBelow = 27f;
    private const float TrayGap = 3f;
    private const float BottomMargin = 4f;
    // The stats bar's strip under the jaws (MimicStatsView, centred in it), and the HP bar's under it, right over the
    // chest (MimicHpView); not scaled with the cells.
    public const float StatsH = 54f;
    // A shade under the HP frame's height (40), so the frame comes within about 3 px of the stats bar.
    public const float HpH = 36f;

    private readonly LayoutRules _l;
    private readonly float _viewBot;
    private readonly int _trayRows;

    public BellyFrame(Rules r)
    {
        _l = r.Layout;
        _viewBot = r.Fpv.ViewBot;
        _trayRows = r.Mimic.TrayRows;
        Fit(_l.H);
    }

    // The screen's bottom it was fitted to, and a count that goes up whenever it changed (views re-lay on it).
    public float Bottom { get; private set; }
    public int Version { get; private set; }
    public float Cell { get; private set; }
    // The belly grid's top-left corner, and the tray board's frame top.
    public float X0 { get; private set; }
    public float Top { get; private set; }
    public float TrayY { get; private set; }
    // The stats bar's centre, and the HP bar's under it, HpH / 2 above the chest's wood. The two strips run from
    // StatsY - StatsH / 2 down to the wood.
    public float StatsY { get; private set; }
    public float HpY { get; private set; }
    // Cell art (sockets, cell glows, hex tiles, item blocks) is baked for an ItemView.BakedCell cell.
    public float ArtScale => Cell / ItemView.BakedCell;

    // bottom: the screen's bottom in logical y (1280 on 9:16, more on a taller screen).
    public void Fit(float bottom)
    {
        if (Version > 0 && bottom == Bottom) return;
        Bottom = bottom;
        Version++;
        float trayFrame = TrayWellTop + TrayWellBottom + 2f * TrayPad;
        float perCell = _l.Rows + _trayRows + (ChestAbove + ChestBelow + TrayGap) / ItemView.BakedCell;
        float fixedH = StatsH + HpH + trayFrame + BottomMargin;
        Cell = Math.Min(_l.CellMax, (bottom - _viewBot - fixedH) / perCell);
        // Once the cells are at their most, the stack stays under the jaws (no wall between them and the stats bar:
        // the user's call, 2026-11-05) and the rest of a tall screen is left under the tray.
        float stackBottom = Math.Min(bottom, _viewBot + fixedH + perCell * Cell);
        float k = ArtScale;
        TrayY = stackBottom - BottomMargin - trayFrame - _trayRows * Cell;
        Top = TrayY - (TrayGap + ChestBelow) * k - _l.Rows * Cell;
        X0 = (_l.W - _l.Cols * Cell) / 2f;
        HpY = Top - ChestAbove * k - HpH / 2f;
        StatsY = HpY - HpH / 2f - StatsH / 2f;
    }

    public float CellX(int x) => X0 + x * Cell;
    public float CellY(int y) => Top + y * Cell;
    public int CellAtX(float px) => (int)Math.Floor((px - X0) / Cell);
    public int CellAtY(float py) => (int)Math.Floor((py - Top) / Cell);

    // The middle of a belly item's cells.
    public void ItemCenter(ItemInstance it, out float x, out float y)
    {
        var cells = it.Cells;
        float sx = 0f, sy = 0f;
        for (int i = 0; i < cells.Count; i++) { sx += cells[i].X + 0.5f; sy += cells[i].Y + 0.5f; }
        x = X0 + (it.Gx + sx / cells.Count) * Cell;
        y = Top + (it.Gy + sy / cells.Count) * Cell;
    }

    // Where an item lies on the screen: the middle of its cells in the belly or the tray, or its centre on the shelf
    // as last laid (FloorLoot.ShelfX / ShelfY; `shelf`: the floor list in prep, else null). False when it is none of
    // these (held, spat, on the floor past the shelf).
    public bool Locate(ItemInstance it, TrayGrid tray, System.Collections.Generic.IReadOnlyList<FloorLoot> shelf, out float x, out float y)
    {
        x = y = 0f;
        if (it.InBag)
        {
            ItemCenter(it, out x, out y);
            return true;
        }
        if (it.InTray)
        {
            ShapeMath.Bounds(it.Cells, out int bw, out int bh);
            x = TrayX0(tray) + (it.Tx + bw / 2f) * Cell;
            y = TrayTop + (it.Ty + bh / 2f) * Cell;
            return true;
        }
        if (shelf == null) return false;
        int n = BellyLayout.Shelved(shelf.Count);
        for (int i = 0; i < n; i++)
        {
            var f = shelf[i];
            if (f.Item != it || f.State != FloorState.Floor) continue;
            x = f.ShelfX;
            y = f.ShelfY;
            return true;
        }
        return false;
    }

    // The loot tray: the TrayGrid's cells, centred, under the belly's columns.
    public float TrayX0(TrayGrid t) => (_l.W - t.Cols * Cell) / 2f;
    public float TrayTop => TrayY + TrayWellTop + TrayPad;
    public int TrayCellAtX(TrayGrid t, float px) => (int)Math.Floor((px - TrayX0(t)) / Cell);
    public int TrayCellAtY(float py) => (int)Math.Floor((py - TrayTop) / Cell);

    // The board's frame round the tray's grid.
    public void TrayFrame(TrayGrid t, out float w, out float h)
    {
        w = t.Cols * Cell + 2f * (TrayPad + TrayWellSide);
        h = t.Rows * Cell + 2f * TrayPad + TrayWellTop + TrayWellBottom;
    }
}
