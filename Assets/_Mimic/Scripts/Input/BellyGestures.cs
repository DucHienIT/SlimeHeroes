using System;
using System.Collections.Generic;

public enum DragSource { Bag, Floor }

public enum DropZone { None, Bag, Shelf }

// What a drop leaves in the belly, for the stats bar (BellyGestures.BellyLanding, RunManager.BellyStatsIf).
public struct BellyDrop
{
    // The held item lies with its origin on (Gx, Gy) at turn Rot, as a Star item.
    public bool Lands;
    public int Gx, Gy, Rot, Star;
    // A merge's belly twin, which becomes an IntoStar one (its star + 1).
    public ItemInstance Into;
    public int IntoStar;
    // A swap's other item: it leaves its belly cells (if it is in the belly), and with OtherLands it lies with its
    // origin on (OtherGx, OtherGy) at turn OtherRot in the belly instead.
    public ItemInstance Other;
    public bool OtherLands;
    public int OtherGx, OtherGy, OtherRot;
}

// Every touch on the belly and the shelf, as the demo's ui.js handles it: tap = rotate (not a 1x1 / 2x2), hold = item
// info, drag = place / move / merge. Logical points in (720x1280, y down; the belly and the shelf where BellyFrame draws
// them), Run calls out; the views read the drag state back. Pause, phase and UI gating stay with the caller.
// Between waves only (2026-12-15, the user's call: in a fight the items are out behind the slime, and nothing is
// arranged or spat any more; the loot tray went with it). Not in the demo: the loot the last wave left (on the shelf
// under the belly, ShelfView) can be held and dragged too, and a belly item let go over the shelf goes onto it (or
// merges there into a shelf twin); an item let go on another item it cannot merge with trades places with it where
// both fit (Swap).
public class BellyGestures
{
    // A press becomes a drag past 12 px and shows the info card after 380 ms (ui.js move / frame).
    public const float DragThreshold = 12f;
    public const float HoldSeconds = 0.38f;
    // The shelf's zone starts where the held item's centre comes this far above its board (the tray's lead in ui.js
    // evalDrop). A belly item stays lifted DragLift there (the tray lifted it less, which put the zone's edge under the
    // belly's bottom row, where the finger then dropped onto the shelf); a drop low in the well lies as low as the well
    // lets it (BellyLayout.ShelfDropAt).
    public const float ShelfZoneLead = 6f;
    // "stoned!" / "stuck!" / "locked!" float this far above the finger.
    private const float TextRise = 30f;
    // restore()'s last resort drops the item on the floor this far before the mouth.
    private const float FloorDropRise = 40f;
    // A good place opens the mouth a little (G.mouthOpen = 0.4).
    private const float PlaceMouthOpen = 0.4f;
    // Leftovers past the shelf's capacity stay on the floor: picked within this radius of their picture, which floats
    // 20 px (x k) off the floor (LootView).
    private const float FloorPickRadius = 48f;
    private const float FloorPickLift = 20f;
    // Where the held item does not fit at the player's turn, it tries the other turns in this order (TurnToTry):
    // upright, a quarter clockwise, a quarter back, upside down. A sword's cells are the same at 0 and 2, at 1 and 3,
    // so it stands up blade up and lies down blade right, never upside down.
    private static readonly int[] RotPreference = { 0, 1, 3, 2 };

    private readonly RunManager _run;
    private readonly ShelfSpot[] _shelf = new ShelfSpot[BellyLayout.ShelfCapacity];
    // FindSwap's cells: the held item at a turn it tries, the other item at a turn it tries, the cells the held item
    // left, and the other item's cells where it goes (SwapCells).
    private readonly List<Cell> _tryHeld = new List<Cell>(4);
    private readonly List<Cell> _tryOther = new List<Cell>(4);
    private readonly List<Cell> _fromCells = new List<Cell>(4);
    private readonly List<Cell> _swapCells = new List<Cell>(4);
    private int _fromGx, _fromGy, _fromRot;
    // The held item's turn as the player left it (its own, or R): over the belly it may turn to fit, and it turns back
    // to this wherever it does not.
    private int _dragRot;
    private float _startX, _startY, _startTime;
    // The floor item under the finger; once lifted it keeps its place (FloorState.Held) until the drop. _fromShelf: it
    // was taken off the shelf, not off the floor past it; _grabX / _grabY: where the finger took it, from its centre as
    // it lay, so it follows the finger over the shelf without a jump.
    private FloorLoot _floor;
    private bool _fromShelf;
    // The first-run guide refused the drop evaluated last (EvalDrop).
    private bool _refused;
    private float _grabX, _grabY;

    public BellyGestures(RunManager run, BellyFrame frame)
    {
        _run = run;
        Frame = frame;
    }

    // Where the belly and the shelf are on the screen.
    public BellyFrame Frame { get; }

    // A finger is down on an item (demo: UI.drag != null).
    public bool Pressed { get; private set; }
    // It moved far enough to lift the item out (demo: drag.active).
    public bool Dragging { get; private set; }
    // Seconds since the finger went down on the item (as of the last Tick).
    public float HeldFor { get; private set; }
    public int PointerId { get; private set; }
    public ItemInstance Item { get; private set; }
    public DragSource From { get; private set; }
    public float X { get; private set; }
    public float Y { get; private set; }
    public DropZone Zone { get; private set; }
    // Cell of the belly the item's origin would land on, and whether it fits there.
    public int Gx { get; private set; }
    public int Gy { get; private set; }
    public bool Valid { get; private set; }
    // Where the held item's centre shows: a shelf item stays where the finger took it, in every zone, so it never
    // jumps off the finger; anything else is lifted DragLift above the finger. The drop is worked out from this point.
    public float HeldX { get; private set; }
    public float HeldY { get; private set; }
    // Over the shelf: where the item would lie on it, its centre on HeldX / HeldY as far as the well allows
    // (BellyLayout.ShelfDropAt).
    public ShelfSpot ShelfDrop { get; private set; }
    // The item the drop would merge into, in the bag or on the shelf.
    public ItemInstance Merge { get; private set; }
    // Over the shelf: where that twin lies (X / Y: its grid's centre), for its ring and tag (DragView).
    public ShelfSpot MergeSpot { get; private set; }
    // The belly item the drop would trade places with (RunManager.CanSwap, FindSwap; any item since 2026-11-11, a copy
    // of the held item before): the held item lies on (Gx, Gy) turned as it shows (Valid), over that item's cells, and
    // that item goes where the held item came from: on (SwapGx, SwapGy) turned SwapRot (its cells there: SwapCells) in
    // the belly, or to its floor place (From Floor: no SwapCells).
    public ItemInstance Swap { get; private set; }
    public int SwapGx { get; private set; }
    public int SwapGy { get; private set; }
    public int SwapRot { get; private set; }
    public IReadOnlyList<Cell> SwapCells => _swapCells;
    // The item whose info card is up from a hold (demo: UI.info).
    public ItemInstance Info { get; private set; }

    private Rules R => _run.Data.Rules;
    private Feedback Fb => _run.Feedback;

    // camX / bob: where the eyes look this frame, for finding an item on the floor.
    public bool Down(float x, float y, float now, int pointerId, float camX = 0f, float bob = 0f)
    {
        if (Pressed) Cancel();
        // In a fight the items are out behind the slime: nothing to take (2026-12-15).
        if (_run.Phase != RunPhase.Prep) return false;
        if (!PickAt(x, y, camX, bob, out var it, out var from)) return false;
        // Up in the evolve banner it is not where it lies yet: nothing is there to take.
        if (it.InBanner) return false;
        if (it.Stun > 0f)
        {
            Fb.BellyFloat(FloatKind.Stoned, x, y - TextRise, Tint.Muted);
            Fb.Sound(Sfx.Bad);
            return true;
        }
        // The first-run guide points at other items: this one only gets the refusal (TutorialRuntime).
        if (!TutorialRuntime.AllowsPick(it))
        {
            Fb.Sound(Sfx.Bad);
            return true;
        }
        Pressed = true;
        Dragging = false;
        PointerId = pointerId;
        Item = it;
        From = from;
        _fromGx = it.Gx;
        _fromGy = it.Gy;
        _fromRot = it.Rot;
        _startX = X = x;
        _startY = Y = y;
        _startTime = now;
        return true;
    }

    public void Move(float x, float y, int pointerId)
    {
        if (!Pressed || pointerId != PointerId) return;
        X = x;
        Y = y;
        float dx = x - _startX, dy = y - _startY;
        if (!Dragging && dx * dx + dy * dy > DragThreshold * DragThreshold) Begin();
        if (Dragging) EvalDrop();
    }

    // Holding still long enough opens the info card.
    public void Tick(float now)
    {
        if (!Pressed) return;
        HeldFor = now - _startTime;
        if (!Dragging && Info == null && HeldFor > HoldSeconds) Info = Item;
    }

    public void Up(int pointerId, bool cancel)
    {
        if (!Pressed || pointerId != PointerId) return;
        bool wasInfo = Info != null;
        Info = null;
        if (!Dragging)
        {
            if (!cancel && !wasInfo) Tap();
            Reset();
            return;
        }
        if (cancel) Restore();
        else
        {
            EvalDrop();
            Drop();
        }
        // A floor item that was not put back went into the belly or a merge: its place goes.
        if (From == DragSource.Floor && _floor.State == FloorState.Held) _run.Combat.Loot.Take(_floor);
        Reset();
    }

    // Drops whatever is held back where it came from (the wave started, the game paused, a second press).
    public void Cancel()
    {
        if (Dragging) Restore();
        Info = null;
        Reset();
    }

    // R while dragging turns the held item (ui.js key()).
    public void RotateHeld()
    {
        if (!Dragging || !Item.Def.Turns || !TutorialRuntime.AllowsTurn) return;
        _dragRot = (_dragRot + 1) & 3;
        EvalDrop();
    }

    // What the belly gets if the held item is let go now (Drop), for the stats bar (RunManager.BellyStatsIf): the held
    // item with its origin on (Gx, Gy), a belly twin a star up, or a swap (the held item on the other's place, the other
    // on the held item's if that was in the belly). A belly item let go where it cannot go is back on its own cells.
    // False when the belly does not get it: the shelf, or a shelf item going back.
    public bool BellyLanding(out BellyDrop drop)
    {
        drop = default;
        if (!Dragging) return false;
        if (Merge != null)
        {
            if (!Merge.InBag) return false;
            drop.Into = Merge;
            drop.IntoStar = Merge.Star + 1;
            return true;
        }
        if (Swap != null)
        {
            drop.Other = Swap;
            if (Zone == DropZone.Bag) Lands(ref drop, Gx, Gy, Item.Rot, Item.Star);
            if (From == DragSource.Bag)
            {
                drop.OtherLands = true;
                drop.OtherGx = SwapGx;
                drop.OtherGy = SwapGy;
                drop.OtherRot = SwapRot;
            }
            return drop.Lands || drop.OtherLands;
        }
        if (Valid)
        {
            if (Zone != DropZone.Bag) return false;
            Lands(ref drop, Gx, Gy, Item.Rot, Item.Star);
            return true;
        }
        if (From != DragSource.Bag) return false;
        Lands(ref drop, _fromGx, _fromGy, _fromRot, Item.Star);
        return true;
    }

    // Where the held item would lie in the belly if let go now, for its boost zone and arrows (BoostView): its own cells
    // on (Gx, Gy) at a good place or a swap (the item it swaps with leaves its place: `replaces`), or the cells of the
    // belly twin it merges into (a star up), which leaves that place too. False when it would not land in the belly.
    public bool BellySpot(out int gx, out int gy, out IReadOnlyList<Cell> cells, out int star, out ItemInstance replaces)
    {
        gx = gy = star = 0;
        cells = null;
        replaces = null;
        if (!Dragging || Zone != DropZone.Bag) return false;
        if (Merge != null)
        {
            if (!Merge.InBag) return false;
            gx = Merge.Gx;
            gy = Merge.Gy;
            cells = Merge.Cells;
            star = Merge.Star + 1;
            replaces = Merge;
            return true;
        }
        if (!Valid) return false;
        gx = Gx;
        gy = Gy;
        cells = Item.Cells;
        star = Item.Star;
        replaces = Swap;
        return true;
    }

    private static void Lands(ref BellyDrop drop, int gx, int gy, int rot, int star)
    {
        drop.Lands = true;
        drop.Gx = gx;
        drop.Gy = gy;
        drop.Rot = rot;
        drop.Star = star;
    }

    private bool PickAt(float x, float y, float camX, float bob, out ItemInstance it, out DragSource from)
    {
        var fr = Frame;
        it = _run.Bag.At(fr.CellAtX(x), fr.CellAtY(y));
        from = DragSource.Bag;
        _floor = null;
        _fromShelf = false;
        if (it != null && y >= fr.Top) return true;
        _floor = FloorAt(x, y, camX, bob);
        it = _floor != null ? _floor.Item : null;
        from = DragSource.Floor;
        return it != null;
    }

    // The waiting floor item on top on the shelf under the finger; past the shelf's capacity, the one on the floor
    // whose picture is nearest the finger, within FloorPickRadius.
    private FloorLoot FloorAt(float x, float y, float camX, float bob)
    {
        var floor = _run.Combat.Floor;
        int shelved = BellyLayout.LayShelf(Frame, floor, _shelf);
        int slot = BellyLayout.ShelfPickAt(_shelf, shelved, x, y);
        _fromShelf = slot >= 0;
        if (slot >= 0)
        {
            _grabX = x - _shelf[slot].X;
            _grabY = y - _shelf[slot].Y;
            return floor[slot].State == FloorState.Floor ? floor[slot] : null;
        }
        FloorLoot best = null;
        float bestD = FloorPickRadius * FloorPickRadius;
        for (int i = shelved; i < floor.Count; i++)
        {
            var f = floor[i];
            if (f.State != FloorState.Floor) continue;
            var p = FpvProjection.Project(R, f.X, f.Y, camX, bob);
            float dx = x - p.X, dy = y - (p.Y - FloorPickLift * p.K);
            float d = dx * dx + dy * dy;
            if (d >= bestD) continue;
            best = f;
            bestD = d;
        }
        return best;
    }

    private void Begin()
    {
        if (Item.Stun > 0f || (From == DragSource.Floor && (_floor.Item != Item || !_run.Combat.Loot.Hold(_floor)))) { Reset(); return; }
        Dragging = true;
        Info = null;
        _dragRot = Item.Rot;
        // Taken up again mid-flight (after a swap, or on its way down from the evolve banner): it is under the finger now.
        Item.StopFly();
        if (From == DragSource.Bag) _run.Bag.Remove(Item);
        Fb.Sound(Sfx.Place);
    }

    private void Tap()
    {
        // A floor item has no turn to show; it waits for a drag.
        if (From == DragSource.Floor) return;
        // A 1x1 or 2x2 shape is the same turned: nothing to do (ItemDef.Turns).
        if (!Item.Def.Turns) return;
        // A lesson's item keeps its turn (TutorialRuntime.AllowsTurn).
        if (!TutorialRuntime.AllowsTurn)
        {
            Fb.Sound(Sfx.Bad);
            return;
        }
        if (_run.Bag.TryRotate(Item))
        {
            Fb.Sound(Sfx.Place);
            return;
        }
        Fb.Sound(Sfx.Bad);
        Fb.BellyFloat(FloatKind.Jammed, X, Y - TextRise, Tint.Jammed);
    }

    // Where the held item would go if let go now; a first-run lesson then keeps only the drop its hand shows
    // (TutorialRuntime.AllowsDrop): any other shows no place and goes back (_refused, with the refusal sound).
    private void EvalDrop()
    {
        EvalPlace();
        _refused = !TutorialRuntime.AllowsDrop(Item, Zone, Gx, Gy, Merge, Swap, Valid);
        // Over a twin it shows turned the way the twin lies, as the merged item will (the user's call, 2026-11-23);
        // EvalPlace turns it back to the player's turn next frame.
        if (!_refused && Merge != null) Item.SetRot(Merge.Rot);
        if (!_refused) return;
        Zone = DropZone.None;
        Merge = null;
        MergeSpot = default;
        Swap = null;
        Valid = false;
    }

    private void EvalPlace()
    {
        var l = R.Layout;
        var it = Item;
        Merge = null;
        Swap = null;
        Valid = false;
        Zone = DropZone.None;
        // Back to the player's turn; over the belly it may turn again to fit (TurnToFit).
        it.SetRot(_dragRot);
        var fr = Frame;
        HeldX = X - (_fromShelf ? _grabX : 0f);
        HeldY = Y - (_fromShelf ? _grabY : l.DragLift);
        // Over the shelf while its centre shows over the board.
        if (HeldY >= fr.ShelfY - ShelfZoneLead) { EvalShelf(it); return; }
        // Over the field there is nothing to drop on between waves: let go there, it goes back.
        if (Y < l.SpitLineY) return;
        Zone = DropZone.Bag;
        TurnTo(it, _dragRot);
        var under = _run.Bag.At(fr.CellAtX(HeldX), fr.CellAtY(HeldY));
        if (_run.CanMerge(it, under)) { Merge = under; return; }
        if (FindSwap(it, under)) return;
        if (TurnToFit(it, out int shown)) { Valid = true; return; }
        SwapWithBlocker(it, shown);
    }

    // Where no turn fits under the held point, the one item in the way (the user's call, 2026-11-11): at the first turn
    // (TurnToTry) whose cells, centred on the held point, meet one item alone, the rest open and free, the held item
    // swaps with it where both fit (FindSwap). The held point need not be on it: a 2x2's centre is the corner between
    // four cells, so held half over a 1x2 at the belly's edge it was on the free cell beside it and the drop was only
    // blocked. A twin in the way (same item, same star: CanMerge) takes a merge, never a swap (the user's call,
    // 2026-12-14): held in the gap of an L-shaped pickaxe, or just off a twin in a full belly, it showed SWAP. Else it
    // is left at `shown` (TurnToFit) and the drop goes on as before.
    private bool SwapWithBlocker(ItemInstance it, int shown)
    {
        int tries = it.Def.Turns ? RotPreference.Length : 1;
        for (int i = 0; i < tries; i++)
        {
            TurnTo(it, TurnToTry(i));
            var blocker = SoleBlocker(it);
            if (blocker == null) continue;
            if (_run.CanMerge(it, blocker))
            {
                Merge = blocker;
                return true;
            }
            if (FindSwap(it, blocker)) return true;
        }
        TurnTo(it, shown);
        return false;
    }

    // The one item under the held item's cells on (Gx, Gy) in the belly, its other cells open and free; null when
    // none, more than one, or a cell is shut.
    private ItemInstance SoleBlocker(ItemInstance it)
    {
        ItemInstance blocker = null;
        var cells = it.Cells;
        for (int i = 0; i < cells.Count; i++)
        {
            int x = Gx + cells[i].X, y = Gy + cells[i].Y;
            if (!_run.Bag.IsOpen(x, y)) return null;
            var on = _run.Bag.At(x, y);
            if (on == null || on == blocker) continue;
            if (blocker != null) return null;
            blocker = on;
        }
        return blocker;
    }

    // The i-th turn the held item tries where it does not fit (i in 0..3): the player's own, then the others in
    // RotPreference order.
    private int TurnToTry(int i) => TurnFrom(_dragRot, i);

    // The i-th of the four turns from `own`: `own`, then the others in RotPreference order.
    private static int TurnFrom(int own, int i)
    {
        if (i == 0) return own;
        for (int k = 0, n = 0; k < RotPreference.Length; k++)
        {
            if (RotPreference[k] == own) continue;
            if (++n == i) return RotPreference[k];
        }
        return own;
    }

    // Let go on another item it cannot merge with, in the belly, the held item trades places with it where both fit
    // (the user's call, 2026-11-11; from 2026-11-05 only a copy of the held item swapped, and took its cells): the held
    // item lies over as many of the other's cells as it can, and the other over as many of the cells the held item left
    // (a shelf item's partner goes to its shelf place instead), each turned if it must, and never on each other. Ties go
    // to the held item at the player's turn (TurnToTry), centred nearest the held point, and to the other at its own
    // turn, centred nearest the middle of the cells it takes. So two items of one shape take each other's cells
    // exactly. False when they cannot: the drop works out as over any item (it turns to fit, else goes back).
    private bool FindSwap(ItemInstance it, ItemInstance other)
    {
        if (!_run.CanSwap(it, other)) return false;
        var fr = Frame;
        float cs = fr.Cell;
        // The held point in the belly's cells.
        float px = (HeldX - fr.X0) / cs;
        float py = (HeldY - fr.Top) / cs;
        int ox = other.Gx, oy = other.Gy;
        ShapeMath.Bounds(other.Cells, out int obw, out int obh);
        // From the belly, the other goes back into the belly the held item lands in, where the two must not meet.
        bool home = From == DragSource.Bag;
        if (home) ShapeMath.Rotate(it.Def.Shape, _fromRot, _fromCells);
        float best = float.MinValue;
        int bestRot = 0, bestX = 0, bestY = 0, homeX = 0, homeY = 0, homeRot = 0;
        int tries = it.Def.Turns ? RotPreference.Length : 1;
        for (int i = 0; i < tries; i++)
        {
            int rot = TurnToTry(i);
            ShapeMath.Rotate(it.Def.Shape, rot, _tryHeld);
            ShapeMath.Bounds(_tryHeld, out int bw, out int bh);
            for (int y = oy - bh + 1; y < oy + obh; y++)
                for (int x = ox - bw + 1; x < ox + obw; x++)
                {
                    int overlap = Overlap(_tryHeld, x, y, other.Cells, ox, oy);
                    if (overlap == 0) continue;
                    float dx = x + bw / 2f - px, dy = y + bh / 2f - py;
                    float score = overlap * 1000f - i * 100f - (dx * dx + dy * dy);
                    if (score <= best || !Free(_tryHeld, x, y, other, null, 0, 0)) continue;
                    int hx = 0, hy = 0, hr = 0;
                    if (home && !FindHome(other, _tryHeld, x, y, out hx, out hy, out hr)) continue;
                    best = score;
                    bestRot = rot;
                    bestX = x;
                    bestY = y;
                    homeX = hx;
                    homeY = hy;
                    homeRot = hr;
                }
        }
        if (best == float.MinValue) return false;
        it.SetRot(bestRot);
        Gx = bestX;
        Gy = bestY;
        Swap = other;
        SwapGx = homeX;
        SwapGy = homeY;
        SwapRot = homeRot;
        if (home) ShapeMath.Rotate(other.Def.Shape, homeRot, _swapCells);
        else _swapCells.Clear();
        Valid = true;
        return true;
    }

    // Where the other item of a swap goes in the belly the held item left: over as many of the cells it left as it can
    // (_fromCells on the held item's old origin), its own turn first, centred nearest their middle, clear of `held`
    // (the held item's cells on (hx, hy)).
    private bool FindHome(ItemInstance other, List<Cell> held, int hx, int hy, out int gx, out int gy, out int rot)
    {
        ShapeMath.Bounds(_fromCells, out int fw, out int fh);
        float mx = _fromGx + fw / 2f, my = _fromGy + fh / 2f;
        float best = float.MinValue;
        gx = gy = rot = 0;
        int tries = other.Def.Turns ? RotPreference.Length : 1;
        for (int j = 0; j < tries; j++)
        {
            int r = TurnFrom(other.Rot, j);
            ShapeMath.Rotate(other.Def.Shape, r, _tryOther);
            ShapeMath.Bounds(_tryOther, out int bw, out int bh);
            for (int y = _fromGy - bh + 1; y < _fromGy + fh; y++)
                for (int x = _fromGx - bw + 1; x < _fromGx + fw; x++)
                {
                    int overlap = Overlap(_tryOther, x, y, _fromCells, _fromGx, _fromGy);
                    if (overlap == 0) continue;
                    float dx = x + bw / 2f - mx, dy = y + bh / 2f - my;
                    float score = overlap * 1000f - j * 100f - (dx * dx + dy * dy);
                    if (score <= best || !Free(_tryOther, x, y, other, held, hx, hy)) continue;
                    best = score;
                    gx = x;
                    gy = y;
                    rot = r;
                }
        }
        return best > float.MinValue;
    }

    // How many of cells `a` on (ax, ay) are cells `b` on (bx, by).
    private static int Overlap(List<Cell> a, int ax, int ay, List<Cell> b, int bx, int by)
    {
        int n = 0;
        for (int i = 0; i < a.Count; i++)
        {
            int x = ax + a[i].X, y = ay + a[i].Y;
            for (int k = 0; k < b.Count; k++)
                if (bx + b[k].X == x && by + b[k].Y == y) { n++; break; }
        }
        return n;
    }

    // Whether cells on (x, y) are open in the belly with nothing on them but `other` (the swap's other item, leaving),
    // and none of them on `held` on (hx, hy).
    private bool Free(List<Cell> cells, int x, int y, ItemInstance other, List<Cell> held, int hx, int hy)
    {
        for (int i = 0; i < cells.Count; i++)
        {
            int cx = x + cells[i].X, cy = y + cells[i].Y;
            if (!_run.Bag.IsOpen(cx, cy)) return false;
            var on = _run.Bag.At(cx, cy);
            if (on != null && on != other) return false;
            if (held == null) continue;
            for (int k = 0; k < held.Count; k++)
                if (hx + held[k].X == cx && hy + held[k].Y == cy) return false;
        }
        return true;
    }

    // Turns the held item to fit under the held point (the user's calls, 2026-11-09): the player's own turn first, then
    // the others (TurnToTry), each centred on the held point; it keeps the first that fits, so the ghost and its cells
    // show how it will lie. False when none fits: it is left at the player's own turn, `shown`, and so are Gx / Gy.
    private bool TurnToFit(ItemInstance it, out int shown)
    {
        int tries = it.Def.Turns ? RotPreference.Length : 1;
        shown = _dragRot;
        for (int i = 0; i < tries; i++)
        {
            TurnTo(it, TurnToTry(i));
            if (_run.Bag.CanPlace(it, Gx, Gy)) return true;
        }
        TurnTo(it, shown);
        return false;
    }

    // Turns the held item to `rot` and puts its origin (Gx, Gy) where its grid is centred on the held point, as the demo
    // has it.
    private void TurnTo(ItemInstance it, int rot)
    {
        it.SetRot(rot);
        ShapeMath.Bounds(it.Cells, out int bw, out int bh);
        var fr = Frame;
        float cs = fr.Cell;
        Gx = JsMath.Round((HeldX - bw * cs / 2f - fr.X0) / cs);
        Gy = JsMath.Round((HeldY - bh * cs / 2f - fr.Top) / cs);
    }

    // Over the shelf (the user's calls, 2026-11-04; at the screen's bottom since 2026-12-15): let go, the item lies on
    // top of the pile where it shows, a shelf item at its own turn, a belly item square (while the shelf has room). Over
    // a shelf twin (same item, same star) it merges into it there instead (the user's call, 2026-11-06), even with the
    // shelf full or for a leftover past it: a merge takes no place. A leftover past the shelf lands nowhere else there.
    private void EvalShelf(ItemInstance it)
    {
        // A belly lesson walks this item into the belly: the shelf (sold at FIGHT) is shut meanwhile.
        if (!TutorialRuntime.AllowsShelf) return;
        if (ShelfTwin(it)) { Zone = DropZone.Shelf; return; }
        if (From == DragSource.Floor && !_fromShelf) return;
        Zone = DropZone.Shelf;
        ShapeMath.Bounds(it.Cells, out int bw, out int bh);
        Valid = _fromShelf || _run.Combat.Floor.Count < BellyLayout.ShelfCapacity;
        ShelfDrop = BellyLayout.ShelfDropAt(Frame, bw, bh, _fromShelf ? _floor.Shelf.Turn : 0f, HeldX, HeldY);
    }

    // The topmost shelf item under the held item's centre it can merge with (Merge, MergeSpot), even one partly
    // under another item: the pile is messy, and only a twin takes the drop.
    private bool ShelfTwin(ItemInstance it)
    {
        var floor = _run.Combat.Floor;
        int n = BellyLayout.LayShelf(Frame, floor, _shelf);
        for (int i = n - 1; i >= 0; i--)
        {
            var f = floor[i];
            if (f.State != FloorState.Floor || !_run.CanMerge(it, f.Item) || !BellyLayout.ShelfHolds(_shelf[i], HeldX, HeldY)) continue;
            Merge = f.Item;
            MergeSpot = _shelf[i];
            return true;
        }
        return false;
    }

    private void Drop()
    {
        var it = Item;
        // Let go over the field (or a leftover past the shelf over the shelf): it just goes back. A drop a lesson
        // refused goes back with the refusal.
        if (Zone == DropZone.None)
        {
            if (_refused) Fb.Sound(Sfx.Bad);
            Restore();
            return;
        }
        if (Zone == DropZone.Shelf) { DropOnShelf(it); return; }
        if (Merge != null)
        {
            if (!_run.TryMerge(it, Merge)) Restore();
            return;
        }
        if (Swap != null)
        {
            if (_run.CanSwap(it, Swap)) DropSwap(it, Swap);
            else Restore();
            return;
        }
        if (Valid)
        {
            _run.Bag.Place(it, Gx, Gy);
            Fb.Sound(Sfx.Place);
            Fb.Boost(it, false);
            _run.MouthOpen = PlaceMouthOpen;
            return;
        }
        Fb.Sound(Sfx.Bad);
        Restore();
    }

    // The held item and another item trade places (not in the demo; the user's calls, 2026-11-05 for a copy, 2026-11-11
    // for any item): the held item lies where FindSwap put it (Gx, Gy, turned), over the other's cells, and the other
    // goes where the held item came from: on (SwapGx, SwapGy) turned SwapRot in the belly, or to its shelf place.
    private void DropSwap(ItemInstance it, ItemInstance other)
    {
        // Where the other shows now and its turn, for its flight to its new place (ItemFlight).
        GridCentre(other, out float ox, out float oy);
        int otherRot = other.Rot;
        _run.Detach(other);
        _run.Bag.Place(it, Gx, Gy);
        _run.MouthOpen = PlaceMouthOpen;
        Fb.Sound(Sfx.Place);
        GoHome(other);
        // They move there (the user's call, 2026-11-11): the held item settles in from its ghost, the other hops over
        // from its old cells, turning from its old turn to its new one.
        it.StartFly(HeldX, HeldY, ItemInstance.SwapSettleTime, ItemInstance.SwapSettleArc, 0f);
        other.StartFly(ox, oy, ItemInstance.SwapFlyTime, ItemInstance.SwapFlyArc, ItemInstance.TurnBack(otherRot, other.Rot));
        // Both landed: what each gives and gets where it lies now.
        if (it.InBag) Fb.Boost(it, false);
        if (other.InBag) Fb.Boost(other, false);
    }

    // The centre of a belly item's grid where it lies, logical px.
    private void GridCentre(ItemInstance it, out float x, out float y)
    {
        var fr = Frame;
        ShapeMath.Bounds(it.Cells, out int bw, out int bh);
        x = fr.X0 + (it.Gx + bw / 2f) * fr.Cell;
        y = fr.Top + (it.Gy + bh / 2f) * fr.Cell;
    }

    // The swap's other item to the place FindSwap found for it where the held item was (its shelf place for a shelf
    // item); should that no longer be free, wherever SendHome finds room.
    private void GoHome(ItemInstance other)
    {
        if (From == DragSource.Floor)
        {
            _run.Combat.Loot.PutBack(_floor, other);
            return;
        }
        int rot = other.Rot;
        other.SetRot(SwapRot);
        if (_run.Bag.CanPlace(other, SwapGx, SwapGy)) { _run.Bag.Place(other, SwapGx, SwapGy); return; }
        other.SetRot(rot);
        SendHome(other);
    }

    // On a shelf twin it merges into it there (the held item's own floor place goes in Up). Else on top of the pile
    // where it shows: a shelf item moves there, a belly item (the belly let it go when the drag began) joins the pile; a
    // full shelf sends it back.
    private void DropOnShelf(ItemInstance it)
    {
        if (Merge != null)
        {
            if (!_run.TryMerge(it, Merge)) Restore();
            return;
        }
        if (!Valid)
        {
            Fb.Sound(Sfx.Bad);
            Restore();
            return;
        }
        if (From == DragSource.Floor) _run.Combat.Loot.Reshelve(_floor, ShelfDrop.Place);
        else _run.Combat.Loot.Shelve(it, ShelfDrop.Place);
        Fb.Sound(Sfx.Place);
    }

    // Back where it came from (a floor item to the place it kept, as it lay: the user's call, 2026-11-04); failing that
    // any spot in the belly, or the floor.
    private void Restore()
    {
        Item.SetRot(_dragRot);
        SendHome(Item);
    }

    // To the held item's place: the held item itself, or a swap's other item where its own place is gone (GoHome).
    private void SendHome(ItemInstance it)
    {
        if (From == DragSource.Floor)
        {
            _run.Combat.Loot.PutBack(_floor, it);
            return;
        }
        int rot = it.Rot;
        it.SetRot(_fromRot);
        if (_run.Bag.CanPlace(it, _fromGx, _fromGy)) { _run.Bag.Place(it, _fromGx, _fromGy); return; }
        it.SetRot(rot);
        if (_run.AutoPlace(it)) return;
        var l = R.Layout;
        _run.Combat.Loot.Drop(it, l.W / 2f, l.MouthY - FloorDropRise);
    }

    private void Reset()
    {
        Pressed = false;
        Dragging = false;
        HeldFor = 0f;
        Item = null;
        _floor = null;
        _fromShelf = false;
        _grabX = _grabY = 0f;
        HeldX = HeldY = 0f;
        Merge = null;
        MergeSpot = default;
        Swap = null;
        SwapGx = SwapGy = SwapRot = 0;
        _swapCells.Clear();
        Zone = DropZone.None;
        _dragRot = 0;
        ShelfDrop = default;
        _refused = false;
    }
}
