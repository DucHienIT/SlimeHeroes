using System;
using System.Collections.Generic;

public enum DragSource { Bag, Tray, Floor }

public enum DropZone { None, Bag, Tray, Spit, Shelf }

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

// Every touch on the belly and the tray, as the demo's ui.js handles it: tap = rotate (not a 1x1 / 2x2), hold = item info,
// drag = place / move / merge / store in the tray / spit on the field. Logical points in (720x1280, y down; the belly
// and the tray where BellyFrame draws them), Run calls out; the views read the drag state back. Pause, phase and UI gating stay with the caller.
// Not in the demo: in the prep phase the loot the last wave left (on the shelf, ShelfView) can be held and
// dragged too, and a belly or tray item let go over the field goes onto the shelf instead of being refused as a spit
// (or merges there into a shelf twin); an item let go on another item it cannot merge with trades places with it
// where both fit (Swap).
public class BellyGestures
{
    // A press becomes a drag past 12 px and shows the info card after 380 ms (ui.js move / frame).
    public const float DragThreshold = 12f;
    public const float HoldSeconds = 0.38f;
    // The tray zone starts this far above TrayY (ui.js evalDrop).
    private const float TrayZoneLead = 6f;
    // Over the tray, at the bottom of the screen, the item is lifted only this far above the finger (DragLift over the
    // belly), so its bottom row can be reached.
    public const float TrayDragLift = 36f;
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
    // The held item's turn as the player left it (its own, or R): over the belly or the tray it may turn to fit, and
    // it turns back to this wherever it does not.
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

    // Where the belly and the tray are on the screen.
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
    // Cell of the zone's grid (belly or tray) the item's origin would land on, and whether it fits there.
    public int Gx { get; private set; }
    public int Gy { get; private set; }
    public bool Valid { get; private set; }
    // Where the held item's centre shows: a shelf item stays where the finger took it, in every zone, so it never
    // jumps off the finger; anything else is lifted DragLift above the finger (TrayDragLift over the tray). The drop
    // is worked out from this point.
    public float HeldX { get; private set; }
    public float HeldY { get; private set; }
    // Over the shelf (prep): where the item would lie on it, its centre on HeldX / HeldY as far as the well allows
    // (BellyLayout.ShelfDropAt).
    public ShelfSpot ShelfDrop { get; private set; }
    // The item the drop would merge into, in the bag, the tray or on the shelf.
    public ItemInstance Merge { get; private set; }
    // Over the shelf: where that twin lies (X / Y: its grid's centre), for its ring and tag (DragView).
    public ShelfSpot MergeSpot { get; private set; }
    // The belly or tray item the drop would trade places with (RunManager.CanSwap, FindSwap; any item since 2026-11-11,
    // a copy of the held item before): the held item lies on (Gx, Gy) turned as it shows (Valid), over that item's
    // cells, and that item goes where the held item came from: on (SwapGx, SwapGy) turned SwapRot (its cells there:
    // SwapCells) in the belly or the tray it left, or to its floor place (From Floor: no SwapCells).
    public ItemInstance Swap { get; private set; }
    public int SwapGx { get; private set; }
    public int SwapGy { get; private set; }
    public int SwapRot { get; private set; }
    public IReadOnlyList<Cell> SwapCells => _swapCells;
    // The item whose info card is up from a hold (demo: UI.info).
    public ItemInstance Info { get; private set; }

    // A belly or tray item taken up out of the belly, over the field (above SpitLineY), in the prep phase: on its way
    // to the shelf, which shows for it even empty (ShelfView). Moved about in the belly or the tray, it does not (the
    // user's call, 2026-11-04).
    public bool ShelfWanted => Dragging && From != DragSource.Floor && _run.Phase == RunPhase.Prep && Y < R.Layout.SpitLineY &&
                               TutorialRuntime.AllowsShelf;

    private Rules R => _run.Data.Rules;
    private Feedback Fb => _run.Feedback;

    // camX / bob: where the eyes look this frame, for finding an item on the floor.
    public bool Down(float x, float y, float now, int pointerId, float camX = 0f, float bob = 0f)
    {
        if (Pressed) Cancel();
        if (_run.Phase != RunPhase.Prep && _run.Phase != RunPhase.Fight) return false;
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
        _fromGx = from == DragSource.Tray ? it.Tx : it.Gx;
        _fromGy = from == DragSource.Tray ? it.Ty : it.Gy;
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

    // camX / bob: where the eyes look this frame, for aiming a spit.
    public void Up(int pointerId, bool cancel, float camX, float bob)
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
            Drop(camX, bob);
        }
        // A floor item that was not put back went into the belly, the tray or a merge: its place goes.
        if (From == DragSource.Floor && _floor.State == FloorState.Held) _run.Combat.Loot.Take(_floor);
        Reset();
    }

    // Drops whatever is held back where it came from (the wave ended, the game paused, a second press).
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
    // item with its origin on (Gx, Gy), a belly twin a star up, or a swap (the held item on the other's place if that is
    // in the belly, the other on the held item's if that was). A belly item let go where it cannot go is back on its own
    // cells. False when the belly does not get it: a spit, the tray, the shelf, or a tray or shelf item going back.
    public bool BellyLanding(out BellyDrop drop)
    {
        drop = default;
        if (!Dragging || Zone == DropZone.Spit) return false;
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
        var tray = _run.Tray;
        it = y >= fr.TrayTop ? tray.At(fr.TrayCellAtX(tray, x), fr.TrayCellAtY(y)) : null;
        from = DragSource.Tray;
        if (it != null || _run.Phase != RunPhase.Prep) return it != null;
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
        int shelved = BellyLayout.LayShelf(Frame.Cell, floor, _shelf);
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
        // Its cells stay the item's until the drop, or loot reaching the tray meanwhile would take them.
        else if (From == DragSource.Tray) _run.Tray.Hold(Item);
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
        bool turned = From == DragSource.Tray ? _run.Tray.TryRotate(Item) : _run.Bag.TryRotate(Item);
        if (turned)
        {
            Fb.Sound(Sfx.Place);
            _run.NoteTurn();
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
        // Back to the player's turn; over the belly or the tray it may turn again to fit (TurnToFit).
        it.SetRot(_dragRot);
        var fr = Frame;
        bool overTray = Y > fr.TrayY - TrayZoneLead;
        HeldX = X - (_fromShelf ? _grabX : 0f);
        HeldY = Y - (_fromShelf ? _grabY : overTray ? TrayDragLift : l.DragLift);
        if (Y < l.SpitLineY) { EvalField(it); return; }
        if (overTray)
        {
            Zone = DropZone.Tray;
            EvalTray(it);
            return;
        }
        Zone = DropZone.Bag;
        TurnTo(it, _dragRot, false);
        var under = _run.Bag.At(fr.CellAtX(HeldX), fr.CellAtY(HeldY));
        if (_run.CanMerge(it, under)) { Merge = under; return; }
        if (FindSwap(it, under, false)) return;
        if (TurnToFit(it, false, out int shown)) { Valid = true; return; }
        SwapWithBlocker(it, false, shown);
    }

    // Where no turn fits under the held point, the one item in the way (the user's call, 2026-11-11): at the first turn
    // (TurnToTry) whose cells, centred on the held point, meet one item alone, the rest open and free, the held item
    // swaps with it where both fit (FindSwap). The held point need not be on it: a 2x2's centre is the corner between
    // four cells, so held half over a 1x2 at the belly's edge it was on the free cell beside it and the drop was only
    // blocked. A twin in the way (same item, same star: CanMerge) takes a merge, never a swap (the user's call,
    // 2026-12-14): held in the gap of an L-shaped pickaxe, or just off a twin in a full belly, it showed SWAP. Else it
    // is left at `shown` (TurnToFit) and the drop goes on as before.
    private bool SwapWithBlocker(ItemInstance it, bool tray, int shown)
    {
        int tries = it.Def.Turns ? RotPreference.Length : 1;
        for (int i = 0; i < tries; i++)
        {
            if (!TurnTo(it, TurnToTry(i), tray)) continue;
            var blocker = SoleBlocker(it, tray);
            if (blocker == null) continue;
            if (_run.CanMerge(it, blocker))
            {
                Merge = blocker;
                return true;
            }
            if (FindSwap(it, blocker, tray)) return true;
        }
        TurnTo(it, shown, tray);
        return false;
    }

    // The one item under the held item's cells on (Gx, Gy) in the belly or the tray, its other cells open and free;
    // null when none, more than one, or a cell is shut.
    private ItemInstance SoleBlocker(ItemInstance it, bool tray)
    {
        ItemInstance blocker = null;
        var cells = it.Cells;
        for (int i = 0; i < cells.Count; i++)
        {
            int x = Gx + cells[i].X, y = Gy + cells[i].Y;
            if (tray ? !_run.Tray.IsOpen(x, y) : !_run.Bag.IsOpen(x, y)) return null;
            var on = tray ? _run.Tray.At(x, y) : _run.Bag.At(x, y);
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

    // Let go on another item it cannot merge with, in the belly or the tray (`tray`), the held item trades places with
    // it where both fit (the user's call, 2026-11-11; from 2026-11-05 only a copy of the held item swapped, and took its
    // cells): the held item lies over as many of the other's cells as it can, and the other over as many of the cells
    // the held item left (its belly or tray cells; a shelf item's partner goes to its shelf place instead), each
    // turned if it must, and never on each other. Ties go to the held item at the player's turn (TurnToTry), centred
    // nearest the held point, and to the other at its own turn, centred nearest the middle of the cells it takes. So
    // two items of one shape take each other's cells exactly. False when they cannot: the drop works out as over any
    // item (it turns to fit, else goes back).
    private bool FindSwap(ItemInstance it, ItemInstance other, bool tray)
    {
        if (!_run.CanSwap(it, other)) return false;
        var fr = Frame;
        float cs = fr.Cell;
        // The held point in the zone grid's cells.
        float px = (HeldX - (tray ? fr.TrayX0(_run.Tray) : fr.X0)) / cs;
        float py = (HeldY - (tray ? fr.TrayTop : fr.Top)) / cs;
        int ox = tray ? other.Tx : other.Gx, oy = tray ? other.Ty : other.Gy;
        ShapeMath.Bounds(other.Cells, out int obw, out int obh);
        bool home = From != DragSource.Floor;
        // Whether the other goes back into the grid the held item lands in, where the two must not meet.
        bool sameGrid = home && (From == DragSource.Tray) == tray;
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
                    if (score <= best || !Free(_tryHeld, x, y, tray, other, null, 0, 0)) continue;
                    int hx = 0, hy = 0, hr = 0;
                    if (home && !FindHome(other, sameGrid ? _tryHeld : null, x, y, out hx, out hy, out hr)) continue;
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

    // Where the other item of a swap goes in the grid the held item left: over as many of the cells it left as it can
    // (_fromCells on the held item's old origin), its own turn first, centred nearest their middle, clear of `held`
    // (the held item's cells on (hx, hy), when it lands in that grid too).
    private bool FindHome(ItemInstance other, List<Cell> held, int hx, int hy, out int gx, out int gy, out int rot)
    {
        bool tray = From == DragSource.Tray;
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
                    if (score <= best || !Free(_tryOther, x, y, tray, other, held, hx, hy)) continue;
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

    // Whether cells on (x, y) are open in the belly or the tray with nothing on them but `other` (the swap's other
    // item, leaving), and none of them on `held` on (hx, hy).
    private bool Free(List<Cell> cells, int x, int y, bool tray, ItemInstance other, List<Cell> held, int hx, int hy)
    {
        for (int i = 0; i < cells.Count; i++)
        {
            int cx = x + cells[i].X, cy = y + cells[i].Y;
            ItemInstance on;
            if (tray)
            {
                if (!_run.Tray.IsOpen(cx, cy)) return false;
                on = _run.Tray.At(cx, cy);
            }
            else
            {
                if (!_run.Bag.IsOpen(cx, cy)) return false;
                on = _run.Bag.At(cx, cy);
            }
            if (on != null && on != other) return false;
            if (held == null) continue;
            for (int k = 0; k < held.Count; k++)
                if (hx + held[k].X == cx && hy + held[k].Y == cy) return false;
        }
        return true;
    }

    // Turns the held item to fit under the held point, in the belly or the tray (the user's calls, 2026-11-09): the
    // player's own turn first, then the others (TurnToTry), each centred on the held point; it keeps the first that
    // fits, so the ghost and its cells show how it will lie. False when none fits: it is left at `shown`, the first
    // of those turns the grid can hold (in the belly, the player's own), and so are Gx / Gy.
    private bool TurnToFit(ItemInstance it, bool tray, out int shown)
    {
        int tries = it.Def.Turns ? RotPreference.Length : 1;
        shown = -1;
        for (int i = 0; i < tries; i++)
        {
            int rot = TurnToTry(i);
            if (!TurnTo(it, rot, tray)) continue;
            if (shown < 0) shown = rot;
            if (tray ? _run.Tray.CanPlace(it, Gx, Gy) : _run.Bag.CanPlace(it, Gx, Gy)) return true;
        }
        if (shown < 0) shown = _dragRot;
        TurnTo(it, shown, tray);
        return false;
    }

    // Turns the held item to `rot` and puts its origin (Gx, Gy) where its grid is centred on the held point: in the
    // belly as the demo has it, in the tray kept inside the grid. False when the tray is too narrow or too short for
    // that turn (the belly holds every turn).
    private bool TurnTo(ItemInstance it, int rot, bool tray)
    {
        it.SetRot(rot);
        ShapeMath.Bounds(it.Cells, out int bw, out int bh);
        var fr = Frame;
        float cs = fr.Cell;
        if (!tray)
        {
            Gx = JsMath.Round((HeldX - bw * cs / 2f - fr.X0) / cs);
            Gy = JsMath.Round((HeldY - bh * cs / 2f - fr.Top) / cs);
            return true;
        }
        var t = _run.Tray;
        Gx = Math.Max(0, Math.Min(t.Cols - bw, JsMath.Round((HeldX - bw * cs / 2f - fr.TrayX0(t)) / cs)));
        Gy = Math.Max(0, Math.Min(t.Rows - bh, JsMath.Round((HeldY - bh * cs / 2f - fr.TrayTop) / cs)));
        return bw <= t.Cols && bh <= t.Rows;
    }

    // Over the field: in a fight, a spit. In the prep phase it is the shelf (the user's calls, 2026-11-04; the demo
    // refused the spit) while the item shows over its board: let go, it lies on top of the pile where it shows, a shelf
    // item at its own turn, a belly or tray item square (while the shelf has room). Once its centre is under the board
    // it is off the shelf, on its way down, and lands nowhere (let go, it goes back), so pulling an item off the shelf
    // never drags it along the well's bottom. A leftover past the shelf (the shelf is full) lands nowhere there either.
    // Over a shelf twin (same item, same star) it merges into it there instead (the user's call, 2026-11-06), even
    // with the shelf full or for a leftover past it: a merge takes no place.
    private void EvalField(ItemInstance it)
    {
        // The guided run keeps its items until its throw lesson (TutorialRuntime.AllowsSpit): over the field it goes back.
        if (_run.Phase == RunPhase.Fight) { Zone = TutorialRuntime.AllowsSpit ? DropZone.Spit : DropZone.None; return; }
        // A belly lesson walks this item into the belly: the shelf (sold at FIGHT) is shut meanwhile.
        if (!TutorialRuntime.AllowsShelf || HeldY >= BellyLayout.ShelfBottom) { Zone = DropZone.None; return; }
        if (ShelfTwin(it)) { Zone = DropZone.Shelf; return; }
        if (From == DragSource.Floor && !_fromShelf) { Zone = DropZone.None; return; }
        Zone = DropZone.Shelf;
        ShapeMath.Bounds(it.Cells, out int bw, out int bh);
        Valid = _fromShelf || _run.Combat.Floor.Count < BellyLayout.ShelfCapacity;
        ShelfDrop = BellyLayout.ShelfDropAt(Frame.Cell, bw, bh, _fromShelf ? _floor.Shelf.Turn : 0f, HeldX, HeldY);
    }

    // The topmost shelf item under the held item's centre it can merge with (Merge, MergeSpot), even one partly
    // under another item: the pile is messy, and only a twin takes the drop.
    private bool ShelfTwin(ItemInstance it)
    {
        var floor = _run.Combat.Floor;
        int n = BellyLayout.LayShelf(Frame.Cell, floor, _shelf);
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

    // Over the tray the item lands on the cells under it, kept inside the grid. Dropped on an identical item of the
    // same star it merges there, and on another item it swaps with it where
    // both fit (FindSwap). Else it turns to fit under the finger (TurnToFit), so a sword, three tall, lies down over
    // the two-row tray and a bow lies flat where only a row is free. Where no turn fits, it swaps with the one tray
    // item in its way where both fit (SwapWithBlocker; a shelf item's partner takes its shelf place), else goes to the
    // first spot it fits, turned if it must; with none, it shows at the first turn the grid can hold, and goes back.
    private void EvalTray(ItemInstance it)
    {
        var tray = _run.Tray;
        var fr = Frame;
        int ux = Math.Max(0, Math.Min(tray.Cols - 1, fr.TrayCellAtX(tray, HeldX)));
        int uy = Math.Max(0, Math.Min(tray.Rows - 1, fr.TrayCellAtY(HeldY)));
        var under = tray.At(ux, uy);
        if (_run.CanMerge(it, under)) { Merge = under; return; }
        if (FindSwap(it, under, true)) return;
        if (TurnToFit(it, true, out int shown)) { Valid = true; return; }
        if (SwapWithBlocker(it, true, shown)) return;
        it.SetRot(_dragRot);
        if (tray.FirstSpot(it, out int x, out int y, out int turn))
        {
            Valid = true;
            it.SetRot(_dragRot + turn);
            Gx = x;
            Gy = y;
            return;
        }
        TurnTo(it, shown, true);
    }

    private void Drop(float camX, float bob)
    {
        var it = Item;
        // Let go between the shelf and the belly (or a leftover past the shelf over the field): it just goes back. A drop
        // a lesson refused goes back with the refusal.
        if (Zone == DropZone.None)
        {
            if (_refused) Fb.Sound(Sfx.Bad);
            Restore();
            return;
        }
        if (Zone == DropZone.Shelf) { DropOnShelf(it); return; }
        // Only a fight aims a spit (EvalField).
        if (Zone == DropZone.Spit)
        {
            FpvProjection.Unproject(R, HeldX, HeldY, camX, bob, out float wx, out float wy);
            _run.Spit(it, wx, wy);
            return;
        }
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
        if (Zone == DropZone.Tray) { DropInTray(it); return; }
        if (Valid)
        {
            _run.Bag.Place(it, Gx, Gy);
            Fb.Sound(Sfx.Place);
            Fb.Boost(it, false);
            _run.MouthOpen = PlaceMouthOpen;
            if (From != DragSource.Bag) _run.NoteStored();
            return;
        }
        Fb.Sound(Sfx.Bad);
        Restore();
    }

    private void DropInTray(ItemInstance it)
    {
        if (!Valid)
        {
            Fb.Sound(Sfx.Bad);
            Restore();
            return;
        }
        // EvalTray left it turned the way it lies there.
        _run.PlaceInTray(it, Gx, Gy);
        Fb.Sound(Sfx.Place);
    }

    // The held item and another item trade places (not in the demo; the user's calls, 2026-11-05 for a copy, 2026-11-11
    // for any item): the held item lies where FindSwap put it (Gx, Gy, turned), over the other's cells, and the other
    // goes where the held item came from: on (SwapGx, SwapGy) turned SwapRot in the belly or the tray it left, or to its
    // shelf place.
    private void DropSwap(ItemInstance it, ItemInstance other)
    {
        // Where the other shows now and its turn, for its flight to its new place (ItemFlight).
        GridCentre(other, out float ox, out float oy);
        int otherRot = other.Rot;
        _run.Detach(other);
        if (Zone == DropZone.Bag)
        {
            _run.Bag.Place(it, Gx, Gy);
            _run.MouthOpen = PlaceMouthOpen;
        }
        else _run.PlaceInTray(it, Gx, Gy);
        Fb.Sound(Sfx.Place);
        // A held tray item's cells are kept for it alone: the other takes them now.
        _run.Tray.Release();
        GoHome(other);
        // They move there (the user's call, 2026-11-11): the held item settles in from its ghost, the other hops over
        // from its old cells, turning from its old turn to its new one.
        it.StartFly(HeldX, HeldY, ItemInstance.SwapSettleTime, ItemInstance.SwapSettleArc, 0f);
        other.StartFly(ox, oy, ItemInstance.SwapFlyTime, ItemInstance.SwapFlyArc, ItemInstance.TurnBack(otherRot, other.Rot));
        // Both landed: what each gives and gets where it lies now.
        if (it.InBag) Fb.Boost(it, false);
        if (other.InBag) Fb.Boost(other, false);
    }

    // The centre of an item's grid where it lies in the belly or the tray, logical px.
    private void GridCentre(ItemInstance it, out float x, out float y)
    {
        var fr = Frame;
        ShapeMath.Bounds(it.Cells, out int bw, out int bh);
        bool tray = !it.InBag;
        x = (tray ? fr.TrayX0(_run.Tray) + it.Tx * fr.Cell : fr.CellX(it.Gx)) + bw * fr.Cell / 2f;
        y = (tray ? fr.TrayTop + it.Ty * fr.Cell : fr.CellY(it.Gy)) + bh * fr.Cell / 2f;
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
        if (From == DragSource.Bag && _run.Bag.CanPlace(other, SwapGx, SwapGy)) { _run.Bag.Place(other, SwapGx, SwapGy); return; }
        if (From == DragSource.Tray && _run.Tray.CanPlace(other, SwapGx, SwapGy)) { _run.PlaceInTray(other, SwapGx, SwapGy); return; }
        other.SetRot(rot);
        SendHome(other);
    }

    // On a shelf twin it merges into it there (the held item's own floor place goes in Up). Else on top of the pile
    // where it shows: a shelf item moves there, a belly or tray item (both let it go when the drag began) joins the
    // pile; a full shelf sends it back.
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
    // the first spot in the tray, any spot in the belly, or the floor. Not at a turn the tray gave it.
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
        if (From == DragSource.Bag && _run.Bag.CanPlace(it, _fromGx, _fromGy)) { _run.Bag.Place(it, _fromGx, _fromGy); return; }
        if (From == DragSource.Tray && _run.Tray.CanPlace(it, _fromGx, _fromGy)) { _run.PlaceInTray(it, _fromGx, _fromGy); return; }
        it.SetRot(rot);
        if (_run.AddToTray(it)) return;
        if (_run.AutoPlace(it)) return;
        var l = R.Layout;
        _run.Combat.Loot.Drop(it, l.W / 2f, l.MouthY - FloorDropRise);
    }

    private void Reset()
    {
        _run.Tray.Release();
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
