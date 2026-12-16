using System;

// The belly and the shelf as drawn on this screen, for the belly's views and its touches. The logic keeps the demo's
// belly (Rules.Layout: 88-px cells from 640, whose edge sets the foes' lanes); the screen's is this one. The field above
// keeps its size down to Fpv.ViewBot; the stats strip, the slime's jelly board and the shelf (the loot the last wave
// left, between waves; the loot tray's place until 2026-12-15) fill the height under it, the cells as big as it allows,
// up to Layout.CellMax: about 86 px on a 9:16 screen. On a taller screen they stay right under the field and the height
// left over goes under the shelf. Logical px, y down.
//
// The fight (2026-12-15, the user's call, after a reference video; laid out again on 2026-12-16): at FIGHT the board, the
// stats strip and the shelf go, the slime comes down the screen FightDrop px (the floor drawn longer with it, the foes
// walking on down to it: FpvProjection.Project) and the belly's items fly out to float in a half ring over it, where they
// fight from (BellyView lays the ring). The cells go with their items (Spot*), so everything drawn on a cell (a hex's
// warning, a stone, a burst) follows its item out there; an empty cell shrinks away with the board.
public class BellyFrame
{
    // The shelf's board (Slime/tray_panel.png 9-sliced, ShelfWidth wide): its dark well inset ShelfWell on every side,
    // the items lying in the well less ShelfPad, which is ShelfRows cells tall.
    public const float ShelfWidth = 704f;
    public const float ShelfWell = 14f;
    public const float ShelfPad = 6f;
    public const float ShelfRows = 2.1f;
    // The jelly board's rim round its grid, at a baked cell (ChestView sizes the board to the grid plus this on every
    // side); the gap down to the shelf's frame; the margin under the shelf.
    public const float BoardRim = 16f;
    private const float ShelfGap = 6f;
    private const float BottomMargin = 4f;
    // The stats strip under the field (MimicStatsView, centred in it), right over the board; not scaled with the cells.
    public const float StatsH = 54f;
    // The room between the strip and the board's top edge.
    private const float StatsGap = 2f;
    // How far the slime comes down the screen for the fight, from the field's bottom (Fpv.ViewBot 616): its feet at about
    // 1006, in the middle of the circle the user drew on a 9:16 screen (2026-12-16). The same on every screen: a taller
    // one's spare height stays under it.
    public const float FightDrop = 390f;
    // And it grows this much on the way (nearer the camera; the user's call, 2026-12-16: bigger), to about 260 x 152 px.
    public const float HeroGrow = 1.6f;
    // The slime's middle, this far over its feet at its prep size (SlimeView: about 95 px tall): the items' ring goes
    // round it.
    public const float HeroRise = 48f;

    private readonly LayoutRules _l;
    private readonly float _viewBot;
    // Where each cell is drawn (Spot*), x + y * Cols.
    private readonly float[] _spotX, _spotY, _spotCell;
    private readonly bool[] _spotOn;
    private bool _spotsMoved;

    public BellyFrame(Rules r)
    {
        _l = r.Layout;
        _viewBot = r.Fpv.ViewBot;
        int n = _l.Cols * _l.Rows;
        _spotX = new float[n];
        _spotY = new float[n];
        _spotCell = new float[n];
        _spotOn = new bool[n];
        Fit(_l.H);
    }

    // The screen's bottom it was fitted to, and a count that goes up whenever it changed (views re-lay on it).
    public float Bottom { get; private set; }
    public int Version { get; private set; }
    // A count that goes up whenever a cell's spot moved (a re-fit; every frame of a fight, the items bobbing).
    public int SpotsVersion { get; private set; }

    // The belly's grid: its cell, top-left corner, and the scale cell art is drawn at (cell glows, hex tiles, item
    // blocks, the board: baked for an ItemView.BakedCell cell).
    public float Cell { get; private set; }
    public float X0 { get; private set; }
    public float Top { get; private set; }
    public float ArtScale => Cell / ItemView.BakedCell;
    // How far the fight has come in, 0 (the board) .. 1 (the items over the slime), eased (BellyView drives it).
    public float Fight { get; private set; }
    // How much of the board and the stats strip over it shows, 1 in prep .. 0 once the fight has taken it away (BellyView
    // drives it; the HUD's HP on the strip's left grows and shrinks with it).
    public float Board { get; private set; }
    // How far under the field's bottom the slime stands now, its feet, its size (x its prep size), its middle, and how
    // far its top has come down (the HUD's speech bubble over it).
    public float HeroDrop => FightDrop * Fight;
    public float HeroY => _viewBot + HeroDrop;
    public float HeroX => _l.W / 2f;
    public float HeroScale => 1f + (HeroGrow - 1f) * Fight;
    public float HeroMidY => HeroY - HeroRise * HeroScale;
    public float HeroTopDrop => HeroDrop - 2f * HeroRise * (HeroScale - 1f);
    // Its feet once the fight is in (Fight 1): the HUD's fight panel hangs under them (HudFightPanel).
    public float FightFeetY => _viewBot + FightDrop;

    // The shelf board's frame: its top, and its height (ShelfWidth wide, centred).
    public float ShelfY { get; private set; }
    public float ShelfH { get; private set; }
    // The well's room the shelf's items lie in.
    public float ShelfLeft => (_l.W - ShelfWidth) / 2f + ShelfWell + ShelfPad;
    public float ShelfTop => ShelfY + ShelfWell + ShelfPad;
    public float ShelfAreaWidth => ShelfWidth - 2f * (ShelfWell + ShelfPad);
    public float ShelfAreaHeight => ShelfH - 2f * (ShelfWell + ShelfPad);
    // The stats strip's centre, StatsH / 2 + StatsGap over the board's top edge.
    public float StatsY { get; private set; }

    // bottom: the screen's bottom in logical y (1280 on 9:16, more on a taller screen).
    public void Fit(float bottom)
    {
        if (Version > 0 && bottom == Bottom) return;
        Bottom = bottom;
        Version++;
        float shelfFrame = 2f * (ShelfWell + ShelfPad);
        float perCell = _l.Rows + ShelfRows + (2f * BoardRim + ShelfGap) / ItemView.BakedCell;
        float fixedH = StatsH + StatsGap + shelfFrame + BottomMargin;
        Cell = Math.Min(_l.CellMax, (bottom - _viewBot - fixedH) / perCell);
        // Once the cells are at their most, the stack stays under the field (no wall between them and the stats strip:
        // the user's call, 2026-11-05) and the rest of a tall screen is left under the shelf.
        float stackBottom = Math.Min(bottom, _viewBot + fixedH + perCell * Cell);
        float k = ArtScale;
        ShelfH = ShelfRows * Cell + shelfFrame;
        ShelfY = stackBottom - BottomMargin - ShelfH;
        Top = ShelfY - (ShelfGap + BoardRim) * k - _l.Rows * Cell;
        X0 = (_l.W - _l.Cols * Cell) / 2f;
        StatsY = Top - BoardRim * k - StatsGap - StatsH / 2f;
        ClearSpots(1f);
        EndSpots();
    }

    // How far the fight has come in (0..1, eased).
    public void SetFight(float fight) => Fight = fight;
    public void SetBoard(float board) => Board = board;

    public float CellX(int x) => X0 + x * Cell;
    public float CellY(int y) => Top + y * Cell;
    // The cell under a point (the touches: prep only).
    public int CellAtX(float px) => (int)Math.Floor((px - X0) / Cell);
    public int CellAtY(float py) => (int)Math.Floor((py - Top) / Cell);

    // Where cell (x, y) is drawn now: its top-left corner, its size, and whether it shows at all (an empty cell once the
    // board is gone). The grid between waves.
    public float SpotX(int x, int y) => _spotX[x + y * _l.Cols];
    public float SpotY(int x, int y) => _spotY[x + y * _l.Cols];
    public float SpotCell(int x, int y) => _spotCell[x + y * _l.Cols];
    public bool SpotOn(int x, int y) => _spotOn[x + y * _l.Cols];
    public bool InGrid(int x, int y) => x >= 0 && y >= 0 && x < _l.Cols && y < _l.Rows;
    // The grid's middle, which the board shrinks away about in a fight (ClearSpots, ChestView).
    public float BoardMidX => X0 + _l.Cols * Cell / 2f;
    public float BoardMidY => Top + _l.Rows * Cell / 2f;

    // A frame's spots (BellyView): every cell on the board, shrunk to `board` of its size about the board's middle (as
    // ChestView draws it), then each drawn item's cells where it is (LaySpots), then EndSpots.
    public void ClearSpots(float board)
    {
        float mx = BoardMidX, my = BoardMidY;
        for (int y = 0; y < _l.Rows; y++)
            for (int x = 0; x < _l.Cols; x++)
                SetSpot(x + y * _l.Cols, mx + (CellX(x) - mx) * board, my + (CellY(y) - my) * board, Cell * board, board > 0f);
    }

    // A belly item's cells, drawn with its top-left corner at (left, top), `cell` px a cell.
    public void LaySpots(ItemInstance it, float left, float top, float cell)
    {
        var cells = it.Cells;
        for (int i = 0; i < cells.Count; i++)
        {
            int x = it.Gx + cells[i].X, y = it.Gy + cells[i].Y;
            if (InGrid(x, y)) SetSpot(x + y * _l.Cols, left + cells[i].X * cell, top + cells[i].Y * cell, cell, true);
        }
    }

    public void EndSpots()
    {
        if (!_spotsMoved) return;
        _spotsMoved = false;
        SpotsVersion++;
    }

    private void SetSpot(int i, float x, float y, float cell, bool on)
    {
        if (_spotX[i] == x && _spotY[i] == y && _spotCell[i] == cell && _spotOn[i] == on) return;
        _spotX[i] = x;
        _spotY[i] = y;
        _spotCell[i] = cell;
        _spotOn[i] = on;
        _spotsMoved = true;
    }

    // The middle of a belly item's cells, where they are drawn now (out over the slime in a fight).
    public void ItemCenter(ItemInstance it, out float x, out float y)
    {
        var cells = it.Cells;
        float sx = 0f, sy = 0f;
        int n = 0;
        for (int i = 0; i < cells.Count; i++)
        {
            int cx = it.Gx + cells[i].X, cy = it.Gy + cells[i].Y;
            if (!InGrid(cx, cy)) continue;
            float c = SpotCell(cx, cy);
            sx += SpotX(cx, cy) + c / 2f;
            sy += SpotY(cx, cy) + c / 2f;
            n++;
        }
        x = n > 0 ? sx / n : CellX(it.Gx);
        y = n > 0 ? sy / n : CellY(it.Gy);
    }

    // Where an item lies on the screen: the middle of its cells in the belly, or its centre on the shelf as last laid
    // (FloorLoot.ShelfX / ShelfY; `shelf`: the floor list in prep, else null). False when it is neither (held, on the
    // floor past the shelf).
    public bool Locate(ItemInstance it, System.Collections.Generic.IReadOnlyList<FloorLoot> shelf, out float x, out float y)
    {
        x = y = 0f;
        if (it.InBag)
        {
            ItemCenter(it, out x, out y);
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
}
