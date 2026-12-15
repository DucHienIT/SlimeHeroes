using System.Collections.Generic;
using NUnit.Framework;

namespace Mimic.Tests
{
    // The demo's ui.js touch rules, driven through BellyGestures with logical points. Every test starts from an
    // empty, fully open belly and an empty tray (its first columns open, as a run starts), then places exactly what
    // it needs.
    public class BellyGesturesTests
    {
        private const int Pointer = 1;
        private const float Away = 20f;

        private GameData _data;
        private RunManager _run;
        private BellyGestures _g;
        private LayoutRules _l;
        private float _now;

        [OneTimeSetUp]
        public void Load() => _data = MimicTestData.Load();

        [SetUp]
        public void Fresh()
        {
            _run = MimicTestData.NewRun(_data, 5, out _);
            _run.NewRun(0, false);
            foreach (var it in new System.Collections.Generic.List<ItemInstance>(_run.Bag.Items)) _run.Bag.Remove(it);
            MimicTestData.EmptyTray(_run);
            _run.Bag.Grow(_run.Bag.Cols * _run.Bag.Rows, null);
            _run.Feedback.Clear();
            _l = _data.Rules.Layout;
            _g = new BellyGestures(_run, new BellyFrame(_data.Rules));
            _now = 0f;
        }

        // ---- helpers ----
        private ItemInstance Put(string id, int x, int y, int star = 1)
        {
            var it = _run.MakeItem(id, star);
            Assert.IsTrue(_run.Bag.CanPlace(it, x, y), id + " does not fit at " + x + "," + y);
            _run.Bag.Place(it, x, y);
            return it;
        }

        // Tray cells in these tests count from the first open column (the open ones are the middle ones).
        private int OpenX(int x) => _run.Tray.FirstOpen + x;
        private ItemInstance TrayAt(int x, int y) => _run.Tray.At(OpenX(x), y);

        private ItemInstance Stow(string id, int x, int y, int star = 1)
        {
            var it = _run.MakeItem(id, star);
            x = OpenX(x);
            Assert.IsTrue(_run.Tray.CanPlace(it, x, y), id + " does not fit the tray at " + x + "," + y);
            _run.PlaceInTray(it, x, y);
            return it;
        }

        private float CellX(int x) => _g.Frame.CellX(x) + _g.Frame.Cell / 2f;
        private float CellY(int y) => _g.Frame.CellY(y) + _g.Frame.Cell / 2f;

        // The centre of tray cell (x, y), and the finger point that lifts a 1x1 item onto it.
        private float TrayX(int x) => _g.Frame.TrayX0(_run.Tray) + (OpenX(x) + 0.5f) * _g.Frame.Cell;
        private float TrayY(int y) => _g.Frame.TrayTop + (y + 0.5f) * _g.Frame.Cell;
        private float TrayLiftY(int y) => TrayY(y) + BellyGestures.TrayDragLift;

        // The finger point that lifts a 1x1 item onto the centre of cell (x, y).
        private float LiftY(int y) => CellY(y) + _l.DragLift;

        private void Press(float x, float y) => Assert.IsTrue(_g.Down(x, y, _now, Pointer), "nothing picked at " + x + "," + y);

        private void DragTo(float fromX, float fromY, float toX, float toY)
        {
            Press(fromX, fromY);
            _g.Move(fromX + Away, fromY + Away, Pointer);
            Assert.IsTrue(_g.Dragging, "the press did not turn into a drag");
            _g.Move(toX, toY, Pointer);
        }

        private void Release() => _g.Up(Pointer, false, 0f, 0f);

        private bool Fed(FxKind kind, int code = -1)
        {
            var fb = _run.Feedback;
            for (int i = 0; i < fb.Count; i++) if (fb[i].Kind == kind && (code < 0 || fb[i].Code == code)) return true;
            return false;
        }

        // ---- tap / hold ----
        [Test]
        public void TapRotatesBellyItem()
        {
            var bow = Put("bow", 2, 1);
            Press(CellX(2), CellY(1));
            Release();
            Assert.AreEqual(1, bow.Rot);
            Assert.IsTrue(Fed(FxKind.Sound, (int)Sfx.Place));
        }

        [Test]
        public void TapRotatesTrayItem()
        {
            var bow = Stow("bow", 0, 0);
            Press(TrayX(0), TrayY(1));
            Release();
            Assert.AreEqual(1, bow.Rot);
            Assert.AreSame(bow, TrayAt(1, 0), "the turned bow does not lie along the top row");
            Assert.IsNull(TrayAt(0, 1));
        }

        // The tray has two rows: a bow standing at the left with fangs beside it has nowhere to lie down.
        [Test]
        public void JammedTrayItemFloatsStuck()
        {
            var bow = Stow("bow", 0, 0);
            Stow("fang", 1, 0);
            Stow("fang", 1, 1);
            Press(TrayX(0), TrayY(0));
            Release();
            Assert.AreEqual(0, bow.Rot);
            Assert.IsTrue(Fed(FxKind.Float, (int)FloatKind.Jammed));
        }

        // Bug 26: a bow standing in the tray's last open column, a potion left of its top, lies down on the bottom row
        // (on the free cell left of its foot), which none of the demo's eight nudges tried.
        [Test]
        public void TrayItemAtTheEdgeLiesDownOnTheRowThatIsFree()
        {
            int last = _run.Tray.OpenCols - 1;
            Assert.GreaterOrEqual(last, 1, "the tray opens fewer than two columns");
            var bow = Stow("bow", last, 0);
            Stow("fang", last - 1, 0);
            Press(TrayX(last), TrayY(0));
            Release();
            Assert.AreEqual(1, bow.Rot);
            Assert.AreSame(bow, TrayAt(last - 1, 1));
            Assert.AreSame(bow, TrayAt(last, 1));
            Assert.IsNull(TrayAt(last, 0));
            Assert.IsFalse(Fed(FxKind.Float, (int)FloatKind.Jammed));
        }

        // The same corner in the belly: right edge, top row, a fang left of the bow's top.
        [Test]
        public void BellyItemAtTheEdgeLiesDownOnTheRowThatIsFree()
        {
            int right = _run.Bag.Cols - 1;
            var bow = Put("bow", right, 0);
            Put("fang", right - 1, 0);
            Press(CellX(right), CellY(0));
            Release();
            Assert.AreEqual(1, bow.Rot);
            Assert.AreSame(bow, _run.Bag.At(right - 1, 1));
            Assert.AreSame(bow, _run.Bag.At(right, 1));
            Assert.IsNull(_run.Bag.At(right, 0));
        }

        // Every spot a turn in place tries keeps the demo's eight first, in their order, and comes once.
        [Test]
        public void TurnNudgesKeepTheDemosOrderFirst()
        {
            var bow = new List<Cell> { new Cell(0, 0), new Cell(0, 1) };
            var turned = new List<Cell>();
            ShapeMath.Rotate(bow, 1, turned);
            var tries = new List<Cell>();
            ShapeMath.TurnNudges(bow, turned, tries);
            int[] demo = { 0, 0, -1, 0, 0, -1, -1, -1, 1, 0, 0, 1, -2, 0, 0, -2 };
            for (int i = 0; i < demo.Length / 2; i++)
                Assert.AreEqual(new Cell(demo[2 * i], demo[2 * i + 1]), tries[i], "try " + i);
            Assert.AreEqual(new Cell(-1, 1), tries[8], "the one the demo missed");
            Assert.AreEqual(9, tries.Count);
        }

        [Test]
        public void JammedRotateFloatsStuck()
        {
            var sword = Put("sword", 0, 0);
            for (int y = 0; y < _run.Bag.Rows; y++)
                for (int x = 0; x < _run.Bag.Cols; x++)
                    if (_run.Bag.At(x, y) == null) Put("fang", x, y);
            Press(CellX(0), CellY(0));
            Release();
            Assert.AreEqual(0, sword.Rot);
            Assert.IsTrue(Fed(FxKind.Sound, (int)Sfx.Bad));
            Assert.IsTrue(Fed(FxKind.Float, (int)FloatKind.Jammed));
        }

        // A 1x1 (fang) is the same turned: a tap leaves it at 0 and says nothing.
        [Test]
        public void TapDoesNotTurnASymmetricItem()
        {
            var fang = Put("fang", 2, 1);
            Assert.IsFalse(fang.Def.Turns);
            Press(CellX(2), CellY(1));
            Release();
            Assert.AreEqual(0, fang.Rot);
            Assert.IsFalse(Fed(FxKind.Sound, (int)Sfx.Place));
            Assert.IsFalse(Fed(FxKind.Float, (int)FloatKind.Jammed));
            fang.SetRot(1);
            Assert.AreEqual(0, fang.Rot, "SetRot turned a 1x1");
        }

        [Test]
        public void OnlyShapesTheSameFromEverySideDoNotTurn()
        {
            System.Func<int[], bool> turns = xy =>
            {
                var s = new System.Collections.Generic.List<Cell>();
                for (int i = 0; i < xy.Length; i += 2) s.Add(new Cell(xy[i], xy[i + 1]));
                return ShapeMath.Turns(s);
            };
            Assert.IsFalse(turns(new[] { 0, 0 }), "1x1");
            Assert.IsFalse(turns(new[] { 0, 0, 1, 0, 0, 1, 1, 1 }), "2x2");
            Assert.IsFalse(turns(new[] { 1, 0, 0, 1, 1, 1, 2, 1, 1, 2 }), "plus");
            Assert.IsTrue(turns(new[] { 0, 0, 1, 0 }), "1x2");
            Assert.IsTrue(turns(new[] { 0, 0, 0, 1, 1, 1 }), "L");
            Assert.IsTrue(turns(new[] { 0, 0, 1, 0, 2, 0 }), "1x3");
        }

        [Test]
        public void HoldOpensInfoAndDoesNotRotate()
        {
            var bow = Put("bow", 2, 1);
            Press(CellX(2), CellY(1));
            _g.Tick(_now + BellyGestures.HoldSeconds * 0.5f);
            Assert.IsNull(_g.Info, "info opened too early");
            _g.Tick(_now + BellyGestures.HoldSeconds + 0.05f);
            Assert.AreSame(bow, _g.Info);
            Release();
            Assert.AreEqual(0, bow.Rot, "releasing a hold rotated the item");
            Assert.IsNull(_g.Info);
        }

        [Test]
        public void PetrifiedItemCannotBePicked()
        {
            var fang = Put("fang", 2, 1);
            fang.Stun = 3f;
            Assert.IsTrue(_g.Down(CellX(2), CellY(1), _now, Pointer));
            Assert.IsFalse(_g.Pressed);
            Assert.IsTrue(Fed(FxKind.Float, (int)FloatKind.Stoned));
            Assert.IsTrue(fang.InBag);
        }

        // ---- belly drops ----
        [Test]
        public void DragPlacesItemAndOpensTheMouth()
        {
            var dagger = Put("dagger", 1, 1);
            DragTo(CellX(1), CellY(1), CellX(4), LiftY(2));
            Assert.IsFalse(dagger.InBag, "the lifted item should leave the belly");
            Assert.AreEqual(DropZone.Bag, _g.Zone);
            Assert.IsTrue(_g.Valid);
            Release();
            Assert.AreEqual(4, dagger.Gx);
            Assert.AreEqual(2, dagger.Gy);
            Assert.AreEqual(0.4f, _run.MouthOpen, 1e-4f);
        }

        // ---- boosts (BoostView: the zone and arrows while held, the motes once let go) ----
        private bool FedBoost(ItemInstance it, int code)
        {
            var fb = _run.Feedback;
            for (int i = 0; i < fb.Count; i++) if (fb[i].Kind == FxKind.Boost && fb[i].Item == it && fb[i].Code == code) return true;
            return false;
        }

        [Test]
        public void DraggedNextToABoosterItIsBoostedThere()
        {
            var coin = Put("coin", 2, 1);
            var dagger = Put("dagger", 0, 3);
            DragTo(CellX(0), CellY(3), CellX(3), LiftY(1));
            Assert.IsTrue(_g.BellySpot(out int gx, out int gy, out var cells, out _, out var replaces));
            Assert.AreEqual(3, gx);
            Assert.AreEqual(1, gy);
            Assert.IsNull(replaces);
            var boosters = new List<ItemInstance>();
            _run.Bag.CollectBoosters(dagger, cells, gx, gy, replaces, boosters);
            CollectionAssert.AreEqual(new[] { coin }, boosters);
            _g.Cancel();
        }

        [Test]
        public void DraggedBoosterShowsItsZoneAndWhatItWouldBoost()
        {
            var dagger = Put("dagger", 3, 1);
            Put("bomb", 2, 2);
            var coin = Put("coin", 0, 3);
            DragTo(CellX(0), CellY(3), CellX(2), LiftY(1));
            Assert.IsTrue(_g.BellySpot(out int gx, out int gy, out var cells, out int star, out var replaces));
            var zone = new List<Cell>();
            _run.Bag.ZoneCells(cells, gx, gy, Bag.ReachesDiagonally(coin.Def, star), zone);
            CollectionAssert.AreEquivalent(new[] { new Cell(1, 1), new Cell(3, 1), new Cell(2, 0), new Cell(2, 2) }, zone);
            var boosted = new List<ItemInstance>();
            _run.Bag.CollectBoosted(coin, star, cells, gx, gy, replaces, boosted);
            CollectionAssert.AreEqual(new[] { dagger }, boosted, "the bomb is no active item: nothing to boost");
            _g.Cancel();
        }

        // Off the belly a booster shows its whole reach round it: the cells round its own, on its own grid.
        [Test]
        public void ReachIsTheRingRoundTheShape()
        {
            var reach = new List<Cell>();
            var one = new List<Cell> { new Cell(0, 0) };
            Bag.ReachCells(one, false, reach);
            CollectionAssert.AreEquivalent(new[] { new Cell(-1, 0), new Cell(1, 0), new Cell(0, -1), new Cell(0, 1) }, reach);
            Bag.ReachCells(one, true, reach);
            Assert.AreEqual(8, reach.Count);
            var bar = new List<Cell> { new Cell(0, 0), new Cell(1, 0) };
            Bag.ReachCells(bar, false, reach);
            Assert.AreEqual(6, reach.Count);
            Bag.ReachCells(bar, true, reach);
            Assert.AreEqual(10, reach.Count);
        }

        // Over a belly twin the booster would land on the twin's cells, a star up.
        [Test]
        public void BoosterOverATwinLandsOnItsCells()
        {
            var twin = Put("coin", 3, 1);
            Put("coin", 0, 3);
            DragTo(CellX(0), CellY(3), CellX(3), LiftY(1));
            Assert.IsTrue(_g.BellySpot(out int gx, out int gy, out _, out int star, out var replaces));
            Assert.AreSame(twin, replaces);
            Assert.AreEqual(3, gx);
            Assert.AreEqual(1, gy);
            Assert.AreEqual(2, star);
            _g.Cancel();
        }

        [Test]
        public void NoBellySpotOverTheTray()
        {
            Put("coin", 0, 3);
            DragTo(CellX(0), CellY(3), TrayX(1), TrayLiftY(0));
            Assert.AreEqual(DropZone.Tray, _g.Zone);
            Assert.IsFalse(_g.BellySpot(out _, out _, out _, out _, out _));
            _g.Cancel();
        }

        [Test]
        public void DropInTheBellyPlaysItsBoosts()
        {
            Put("coin", 2, 1);
            var dagger = Put("dagger", 0, 3);
            DragTo(CellX(0), CellY(3), CellX(3), LiftY(1));
            _run.Feedback.Clear();
            Release();
            Assert.IsTrue(FedBoost(dagger, 0));
        }

        [Test]
        public void DropThatGoesBackPlaysNoBoost()
        {
            var dagger = Put("dagger", 0, 3);
            // A 1x1 over a cell a stoned item takes (no swap with it): blocked, so it goes back.
            Put("bow", 4, 1).Stun = 5f;
            DragTo(CellX(0), CellY(3), CellX(4), LiftY(1));
            Assert.IsFalse(_g.Valid);
            _run.Feedback.Clear();
            Release();
            Assert.IsTrue(dagger.InBag);
            Assert.IsFalse(Fed(FxKind.Boost));
        }

        [Test]
        public void MergedBoosterPlaysItsBoostsAgain()
        {
            Put("coin", 1, 1);
            var b = Put("coin", 3, 1);
            DragTo(CellX(1), CellY(1), CellX(3), LiftY(1));
            _run.Feedback.Clear();
            Release();
            Assert.AreEqual(2, b.Star);
            Assert.IsTrue(FedBoost(b, 1));
        }

        [Test]
        public void MergedActiveItemPlaysNoBoost()
        {
            Put("fang", 1, 1);
            var b = Put("fang", 3, 1);
            Put("coin", 4, 1);
            DragTo(CellX(1), CellY(1), CellX(3), LiftY(1));
            _run.Feedback.Clear();
            Release();
            Assert.AreEqual(2, b.Star);
            Assert.IsFalse(Fed(FxKind.Boost));
        }

        // The boost lists (BoostView) say what Bag.Recompute buffs: every booster at every star (an evolution reaches
        // diagonally), among actives of every tag and other boosters.
        [Test]
        public void BoostListsMatchRecompute()
        {
            string[] fill = { "fang", "orb", "coin", "potion", "bow", "skull", "gem", "dagger", "bomb" };
            var bag = _run.Bag;
            var got = new List<ItemInstance>();
            var want = new List<ItemInstance>();
            int checkedBoosts = 0;
            foreach (var def in _data.Items)
            {
                if (!def.Passive.IsPassive) continue;
                for (int star = 1; star <= _data.Rules.Star.Max; star++)
                {
                    foreach (var it in new List<ItemInstance>(bag.Items)) bag.Remove(it);
                    var p = _run.MakeItem(def.Id, star);
                    Assert.IsTrue(bag.CanPlace(p, 2, 1), def.Id + " does not fit at 2,1");
                    bag.Place(p, 2, 1);
                    int n = 0;
                    for (int y = 0; y < bag.Rows; y++)
                        for (int x = 0; x < bag.Cols; x++, n++)
                        {
                            var f = _run.MakeItem(fill[n % fill.Length], 1 + n % _data.Rules.Star.Max);
                            if (bag.CanPlace(f, x, y)) bag.Place(f, x, y);
                        }
                    bag.Recompute(0);
                    foreach (var it in bag.Items)
                    {
                        want.Clear();
                        foreach (var t in bag.Items) if (t.Buffs.Contains(it)) want.Add(t);
                        bag.CollectBoosted(it, it.Star, it.Cells, it.Gx, it.Gy, null, got);
                        CollectionAssert.AreEquivalent(want, got, it.Id + " *" + it.Star + " boosts other items than Recompute says");
                        checkedBoosts += got.Count;
                        bag.CollectBoosters(it, it.Cells, it.Gx, it.Gy, null, got);
                        CollectionAssert.AreEquivalent(it.Buffs, got, it.Id + " *" + it.Star + " is boosted by others than Recompute says");
                    }
                }
            }
            Assert.Greater(checkedBoosts, 0);
        }

        [Test]
        public void DropOnTwinMerges()
        {
            var a = Put("fang", 1, 1);
            var b = Put("fang", 3, 1);
            DragTo(CellX(1), CellY(1), CellX(3), LiftY(1));
            Assert.AreSame(b, _g.Merge);
            Release();
            Assert.AreEqual(2, b.Star);
            Assert.IsFalse(a.InBag);
            Assert.AreEqual(1, _run.Bag.Items.Count);
            Assert.IsTrue(Fed(FxKind.MergeFx));
        }

        // The shield's 2x2 centred on the free cell (3, 1) reaches the fangs on (3, 2) and (4, 2): no item under the held
        // point, and two in the way, so no swap: it is blocked and goes back.
        [Test]
        public void BlockedDropGoesHome()
        {
            var shield = Put("shield", 0, 0);
            Put("fang", 3, 2);
            Put("fang", 4, 2);
            DragTo(CellX(0), CellY(0), CellX(3), LiftY(1));
            Assert.IsFalse(_g.Valid);
            Assert.IsNull(_g.Merge);
            Assert.IsNull(_g.Swap);
            Release();
            Assert.AreEqual(0, shield.Gx);
            Assert.AreEqual(0, shield.Gy);
            Assert.IsTrue(Fed(FxKind.Sound, (int)Sfx.Bad));
        }

        [Test]
        public void CancelRestoresCellAndRotation()
        {
            var bow = Put("bow", 2, 1);
            DragTo(CellX(2), CellY(1), CellX(4), LiftY(3));
            _g.RotateHeld();
            Assert.AreEqual(1, bow.Rot);
            _g.Cancel();
            Assert.IsTrue(bow.InBag);
            Assert.AreEqual(2, bow.Gx);
            Assert.AreEqual(1, bow.Gy);
            Assert.AreEqual(0, bow.Rot);
            Assert.IsFalse(_g.Pressed);
        }

        // ---- tray ----
        [Test]
        public void DropOnTrayLandsOnTheCellsUnderIt()
        {
            var coin = Put("coin", 2, 1);
            DragTo(CellX(2), CellY(1), TrayX(3), TrayLiftY(1));
            Assert.AreEqual(DropZone.Tray, _g.Zone);
            Assert.IsTrue(_g.Valid);
            Assert.AreEqual(OpenX(3), _g.Gx);
            Assert.AreEqual(1, _g.Gy);
            Release();
            Assert.AreSame(coin, TrayAt(3, 1));
            Assert.IsFalse(coin.InBag);
        }

        // On the bow, with no room round the coin's cell for the bow to swap into, the coin goes to the first free spot.
        [Test]
        public void DropOnATakenSpotWithNoSwapGoesToTheFirstFreeOne()
        {
            Stow("fang", 0, 0);
            Stow("bow", 2, 0);
            var coin = Put("coin", 2, 1);
            Put("fang", 1, 1);
            Put("fang", 3, 1);
            Put("fang", 2, 0);
            Put("fang", 2, 2);
            DragTo(CellX(2), CellY(1), TrayX(2), TrayLiftY(1));
            Assert.IsNull(_g.Swap);
            Assert.IsTrue(_g.Valid);
            Release();
            Assert.AreSame(coin, TrayAt(0, 1));
        }

        // A sword stands three cells tall: over the two-row tray it lies down under the finger (the user's call,
        // 2026-11-09: it used to go to the first spot it fitted), turned while still held so the ghost shows it.
        [Test]
        public void TallItemTurnsToFitTheTray()
        {
            var sword = Put("sword", 0, 0);
            DragTo(CellX(0), CellY(1), TrayX(2), TrayLiftY(0));
            Assert.IsTrue(_g.Valid);
            Assert.AreEqual(1, sword.Rot, "the held sword did not lie down over the tray");
            Assert.AreEqual(OpenX(1), _g.Gx, "the sword is not centred under the finger");
            Assert.AreEqual(0, _g.Gy);
            Release();
            Assert.AreEqual(1, sword.Rot);
            Assert.AreSame(sword, TrayAt(1, 0));
            Assert.AreSame(sword, TrayAt(3, 0));
            Assert.IsNull(TrayAt(0, 0));
        }

        // Where only the top row is free, a bow (two tall) lies flat under the finger instead of going elsewhere.
        [Test]
        public void ItemTurnsToFitTheFreeCellsUnderIt()
        {
            for (int x = 0; x < _run.Tray.OpenCols; x++) Stow("fang", x, 1);
            var bow = Put("bow", 2, 1);
            // The finger on the line between tray columns 1 and 2.
            DragTo(CellX(2), CellY(1), TrayX(1) + _g.Frame.Cell / 2f, TrayLiftY(0));
            Assert.IsTrue(_g.Valid);
            Assert.AreEqual(1, bow.Rot);
            Assert.AreEqual(OpenX(1), _g.Gx);
            Assert.AreEqual(0, _g.Gy);
            Release();
            Assert.AreEqual(1, bow.Rot);
            Assert.AreSame(bow, TrayAt(1, 0));
            Assert.AreSame(bow, TrayAt(2, 0));
        }

        // The tray's turn is the tray's alone: back over the belly the sword stands again, as the player left it.
        [Test]
        public void ItemTurnedByTheTrayTurnsBackOverTheBelly()
        {
            var sword = Put("sword", 0, 0);
            DragTo(CellX(0), CellY(1), TrayX(2), TrayLiftY(0));
            Assert.AreEqual(1, sword.Rot);
            _g.Move(CellX(4), LiftY(1), Pointer);
            Assert.AreEqual(DropZone.Bag, _g.Zone);
            Assert.AreEqual(0, sword.Rot, "the sword left the tray lying down");
            Assert.IsTrue(_g.Valid);
            Release();
            Assert.IsTrue(sword.InBag);
            Assert.AreEqual(0, sword.Rot);
            Assert.AreEqual(4, sword.Gx);
            Assert.AreEqual(0, sword.Gy);
        }

        // The belly turns it too (the user's call, 2026-11-09): a sword lying in the tray, dragged over the belly where
        // there are no three free cells in a row, stands up into three in a column, blade up (turn 0, not 2).
        [Test]
        public void ItemTurnsToFitTheBelly()
        {
            var sword = _run.MakeItem("sword", 1);
            sword.SetRot(1);
            Assert.IsTrue(_run.Tray.CanPlace(sword, OpenX(0), 0));
            _run.PlaceInTray(sword, OpenX(0), 0);
            Put("fang", 1, 1);
            Put("fang", 3, 1);
            DragTo(TrayX(1), TrayY(0), CellX(2), LiftY(1));
            Assert.AreEqual(DropZone.Bag, _g.Zone);
            Assert.IsTrue(_g.Valid, "the sword found no turn that fits");
            Assert.AreEqual(0, sword.Rot, "the sword did not stand up blade up");
            Assert.AreEqual(2, _g.Gx);
            Assert.AreEqual(0, _g.Gy);
            Release();
            Assert.IsTrue(sword.InBag);
            Assert.AreEqual(0, sword.Rot);
            Assert.AreSame(sword, _run.Bag.At(2, 0));
            Assert.AreSame(sword, _run.Bag.At(2, 2));
        }

        // Where its own turn fits, the held item keeps it: a lying sword with room in a row stays lying.
        [Test]
        public void ItemKeepsItsTurnWhereItFits()
        {
            var sword = _run.MakeItem("sword", 1);
            sword.SetRot(1);
            _run.PlaceInTray(sword, OpenX(0), 0);
            DragTo(TrayX(1), TrayY(0), CellX(2), LiftY(1));
            Assert.IsTrue(_g.Valid);
            Assert.AreEqual(1, sword.Rot);
            Release();
            Assert.AreSame(sword, _run.Bag.At(1, 1));
            Assert.AreSame(sword, _run.Bag.At(3, 1));
        }

        // With no room, the sword still shows lying down over the tray, and goes back standing.
        [Test]
        public void TurnedItemGoesHomeAtItsOwnTurn()
        {
            MimicTestData.FillTray(_run, "fang");
            var sword = Put("sword", 0, 0);
            DragTo(CellX(0), CellY(1), TrayX(1), TrayLiftY(0));
            Assert.IsFalse(_g.Valid);
            Assert.AreEqual(1, sword.Rot, "over the full tray the sword does not show lying down");
            Release();
            Assert.IsTrue(sword.InBag);
            Assert.AreEqual(0, sword.Rot);
            Assert.AreEqual(0, sword.Gx);
            Assert.AreEqual(0, sword.Gy);
        }

        // A 2x2 over a tray full of 1x1 fangs: no spot, and no swap (it would cover four of them).
        [Test]
        public void DropOnAFullTrayGoesHome()
        {
            MimicTestData.FillTray(_run, "fang");
            var shield = Put("shield", 2, 1);
            DragTo(CellX(2), CellY(1), TrayX(1), TrayLiftY(0));
            Assert.IsFalse(_g.Valid);
            Assert.IsNull(_g.Swap);
            Release();
            Assert.AreEqual(2, shield.Gx);
            Assert.AreEqual(1, shield.Gy);
            Assert.IsTrue(Fed(FxKind.Sound, (int)Sfx.Bad));
        }

        [Test]
        public void TrayTwinMergesInTheTray()
        {
            var a = Stow("coin", 0, 0);
            var b = Stow("coin", 2, 0);
            DragTo(TrayX(0), TrayY(0), TrayX(2), TrayLiftY(0));
            Assert.AreSame(b, _g.Merge);
            Release();
            Assert.AreEqual(2, b.Star);
            Assert.IsFalse(a.InTray);
            Assert.AreEqual(1, _run.Tray.Items.Count);
        }

        [Test]
        public void TrayItemMovesInTheTray()
        {
            var bow = Stow("bow", 0, 0);
            DragTo(TrayX(0), TrayY(0), TrayX(3), TrayLiftY(0) + _g.Frame.Cell / 2f);
            Assert.IsTrue(_g.Valid);
            Release();
            Assert.AreSame(bow, TrayAt(3, 0));
            Assert.AreSame(bow, TrayAt(3, 1));
            Assert.IsNull(TrayAt(0, 0));
        }

        [Test]
        public void TrayItemGoesIntoTheBelly()
        {
            var bow = Stow("bow", 0, 0);
            // The bow is 1x2: lift its centre onto the line between cells (4,1) and (4,2).
            DragTo(TrayX(0), TrayY(0), CellX(4), CellY(1) + _g.Frame.Cell / 2f + _l.DragLift);
            Assert.IsTrue(_g.Valid);
            Release();
            Assert.AreEqual(4, bow.Gx);
            Assert.AreEqual(1, bow.Gy);
            Assert.IsFalse(bow.InTray);
            Assert.IsNull(_run.Tray.Holder, "the dropped item's cells are still held");
            Assert.IsTrue(_run.Tray.CanPlace(_run.MakeItem("shield", 1), OpenX(0), 0), "the dropped item's cells are still held");
        }

        [Test]
        public void LootPassesByTheCellsOfAHeldTrayItem()
        {
            var bow = Stow("bow", 0, 0);
            MimicTestData.FillTray(_run, "fang");
            // Stoned: no swap with it, so the bow goes back.
            Put("dagger", 3, 1).Stun = 5f;
            DragTo(TrayX(0), TrayY(0), CellX(3), LiftY(1));
            Assert.IsFalse(bow.InTray);
            var coin = _run.MakeItem("coin", 1);
            Assert.IsFalse(_run.TrayFits(coin, new System.Collections.Generic.List<ItemInstance>()), "the held item's cells count as free");
            Assert.IsFalse(_run.AddToTray(coin), "loot took the held item's cells");
            Assert.IsFalse(_g.Valid);
            Release();
            Assert.AreSame(bow, TrayAt(0, 0));
            Assert.AreSame(bow, TrayAt(0, 1));
            Assert.IsFalse(bow.InBag);
        }

        // The tongue reaches only for what still fits once the loot on its way has landed.
        [Test]
        public void TrayFitsCountsTheLootOnItsWay()
        {
            MimicTestData.FillTray(_run, "fang");
            _run.Tray.Remove(TrayAt(2, 0));
            _run.Tray.Remove(TrayAt(2, 1));
            var none = new System.Collections.Generic.List<ItemInstance>();
            Assert.IsTrue(_run.TrayFits(_run.MakeItem("bow", 1), none));
            Assert.IsFalse(_run.TrayFits(_run.MakeItem("shield", 1), none), "a 2x2 fits one free column");
            var coming = new System.Collections.Generic.List<ItemInstance> { _run.MakeItem("coin", 1) };
            Assert.IsTrue(_run.TrayFits(_run.MakeItem("gem", 1), coming));
            Assert.IsFalse(_run.TrayFits(_run.MakeItem("bow", 1), coming), "the coin on its way leaves one cell");
        }

        [Test]
        public void LongTongueOpensATrayColumn()
        {
            int open = _run.Tray.OpenCols;
            Assert.Less(open, _run.Tray.Cols, "the tray starts fully open");
            typeof(RunManager).GetMethod("ApplyMutation", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(_run, new object[] { "tongue" });
            Assert.AreEqual(open + 1, _run.Tray.OpenCols);
            Assert.IsTrue(_run.Tray.IsOpen(open, _run.Tray.Rows - 1));
        }

        // ---- spit (in the prep phase the field is the shelf's: see the shelf's tests) ----
        [Test]
        public void SpitDuringFightLaunchesTheItem()
        {
            var fang = Put("fang", 2, 1);
            _run.StartWave();
            Assert.AreEqual(RunPhase.Fight, _run.Phase);
            int shots = _run.Combat.Shots.Count;
            DragTo(CellX(2), CellY(1), _l.W / 2f, _l.SpitLineY - 200f);
            Release();
            Assert.AreEqual(shots + 1, _run.Combat.Shots.Count);
            Assert.AreEqual(1, _run.Stats.Spits);
            Assert.IsFalse(fang.InBag);
            Assert.IsFalse(fang.InTray);
        }

        // ---- swap: an item let go on a copy of itself it cannot merge with trades places with it (not in the demo) ----
        [Test]
        public void HigherStarSwapsWithItsLowerCopyInTheBelly()
        {
            var high = Put("fang", 1, 1, 2);
            var low = Put("fang", 3, 1);
            DragTo(CellX(1), CellY(1), CellX(3), LiftY(1));
            Assert.AreSame(low, _g.Swap);
            Assert.IsNull(_g.Merge);
            Release();
            Assert.AreEqual(3, high.Gx);
            Assert.AreEqual(1, high.Gy);
            Assert.AreEqual(1, low.Gx, "the copy did not take the held item's place");
            Assert.AreEqual(1, low.Gy);
            Assert.AreEqual(2, high.Star);
            Assert.AreEqual(1, low.Star);
            Assert.AreEqual(2, _run.Bag.Items.Count);
            Assert.AreEqual(0, _run.Stats.Merges);
            Assert.IsTrue(Fed(FxKind.Sound, (int)Sfx.Place));
        }

        [Test]
        public void LowerStarSwapsToo()
        {
            var low = Put("fang", 1, 1);
            var high = Put("fang", 3, 1, 2);
            DragTo(CellX(1), CellY(1), CellX(3), LiftY(1));
            Assert.AreSame(high, _g.Swap);
            Release();
            Assert.AreEqual(3, low.Gx);
            Assert.AreEqual(1, high.Gx);
            Assert.AreEqual(1, low.Star);
            Assert.AreEqual(2, high.Star);
        }

        // Twins of the same star merge rather than swap; at the top star, where no merge is left, they swap.
        [Test]
        public void TwinsMergeAndTopStarTwinsSwap()
        {
            var a = Put("fang", 1, 1, 2);
            var b = Put("fang", 3, 1, 2);
            DragTo(CellX(1), CellY(1), CellX(3), LiftY(1));
            Assert.AreSame(b, _g.Merge);
            Assert.IsNull(_g.Swap);
            _g.Cancel();
            int top = _data.Rules.Star.Max;
            a.SetStar(top);
            b.SetStar(top);
            DragTo(CellX(1), CellY(1), CellX(3), LiftY(1));
            Assert.IsNull(_g.Merge);
            Assert.AreSame(b, _g.Swap);
            Release();
            Assert.AreEqual(3, a.Gx);
            Assert.AreEqual(1, b.Gx);
        }

        // The user's screenshot (2026-12-14): held in the gap of an L-shaped pickaxe twin, every turn blocked (the
        // twin, a dagger under the gap), the twin alone in the way at the player's turn: it merges, never swaps.
        [Test]
        public void TwinInTheWayMergesNeverSwaps()
        {
            Put("pick", 0, 0);
            var twin = Put("pick", 3, 1);
            Put("dagger", 3, 3);
            Assert.IsNull(_run.Bag.At(3, 2), "the pickaxe's gap is not on (3, 2)");
            float nudge = _g.Frame.Cell * 0.1f;
            DragTo(CellX(0), CellY(0), CellX(3) + nudge, LiftY(2) + nudge);
            Assert.AreSame(twin, _g.Merge);
            Assert.IsNull(_g.Swap, "a twin showed SWAP");
            Release();
            Assert.AreEqual(2, twin.Star);
            Assert.AreEqual(2, _run.Bag.Items.Count);
            Assert.AreEqual(1, _run.Stats.Merges);
        }

        // ---- any two items swap where both fit (the user's call, 2026-11-11) ----
        [Test]
        public void DifferentItemsSwapPlaces()
        {
            var fang = Put("fang", 1, 1, 3);
            var dagger = Put("dagger", 3, 1);
            DragTo(CellX(1), CellY(1), CellX(3), LiftY(1));
            Assert.AreSame(dagger, _g.Swap);
            Assert.IsTrue(_g.Valid);
            Release();
            Assert.AreSame(fang, _run.Bag.At(3, 1));
            Assert.AreSame(dagger, _run.Bag.At(1, 1));
            Assert.AreEqual(2, _run.Bag.Items.Count);
            Assert.IsTrue(Fed(FxKind.Sound, (int)Sfx.Place));
            Assert.IsFalse(Fed(FxKind.Sound, (int)Sfx.Bad));
        }

        // They move to their places instead of jumping (the user's call, 2026-11-11): each starts where it showed (the
        // dagger on its old cell, the fang where its ghost was) and lands where it lies once its flight runs out.
        [Test]
        public void SwappedItemsFlyToTheirPlaces()
        {
            var fang = Put("fang", 1, 1, 3);
            var dagger = Put("dagger", 3, 1);
            var fr = _g.Frame;
            DragTo(CellX(1), CellY(1), CellX(3), LiftY(1));
            float ghostX = _g.HeldX, ghostY = _g.HeldY;
            Release();
            Assert.Greater(dagger.Fly, 0f);
            Assert.Greater(fang.Fly, 0f);
            var pose = new ItemPose { X = fr.CellX(dagger.Gx), Y = fr.CellY(dagger.Gy), Cell = fr.Cell };
            Assert.IsTrue(ItemFlight.Apply(dagger, ref pose));
            Assert.AreEqual(CellX(3), pose.X + pose.Cell / 2f, 0.01f, "the dagger does not start on its old cell");
            Assert.AreEqual(CellY(1), pose.Y + pose.Cell / 2f, 0.01f);
            pose = new ItemPose { X = fr.CellX(fang.Gx), Y = fr.CellY(fang.Gy), Cell = fr.Cell };
            Assert.IsTrue(ItemFlight.Apply(fang, ref pose));
            Assert.AreEqual(ghostX, pose.X + pose.Cell / 2f, 0.01f, "the fang does not start where its ghost was");
            Assert.AreEqual(ghostY, pose.Y + pose.Cell / 2f, 0.01f);
            _run.Tick(ItemInstance.SwapFlyTime);
            Assert.AreEqual(0f, dagger.Fly);
            Assert.AreEqual(0f, fang.Fly);
            pose = new ItemPose { X = fr.CellX(dagger.Gx), Y = fr.CellY(dagger.Gy), Cell = fr.Cell };
            Assert.IsFalse(ItemFlight.Apply(dagger, ref pose));
            Assert.AreEqual(fr.CellX(1), pose.X, "the landed dagger is not on its new cell");
        }

        // A bow standing in the tray, swapped onto a belly tome lying flat, flies up turning from flat to standing.
        [Test]
        public void SwappedItemTurnsOnItsWay()
        {
            var tome = _run.MakeItem("tome", 1);
            _run.Bag.Place(tome, 2, 1);
            var bow = Stow("bow", 0, 0);
            DragTo(TrayX(0), TrayY(0), CellX(2), LiftY(1));
            Assert.AreSame(tome, _g.Swap);
            Release();
            Assert.IsTrue(tome.InTray);
            Assert.AreEqual(1, tome.Rot, "the tome does not stand in the bow's cells");
            Assert.AreEqual(-90f, tome.FlyTurn, "the tome does not start flat");
            Assert.AreEqual(0f, bow.FlyTurn);
        }

        // A tray bow let go on a belly dagger lies over the dagger's cell (and the free one under it: the fang above
        // takes the other), and the dagger takes one of the two cells the bow left in the tray, shown as SwapCells.
        [Test]
        public void BiggerItemLiesOverTheOtherWhichTakesItsOldCells()
        {
            var dagger = Put("dagger", 2, 1);
            Put("fang", 2, 0);
            var bow = Stow("bow", 0, 0);
            DragTo(TrayX(0), TrayY(0), CellX(2), LiftY(1));
            Assert.AreSame(dagger, _g.Swap);
            Assert.AreEqual(2, _g.Gx);
            Assert.AreEqual(1, _g.Gy);
            Assert.AreEqual(0, bow.Rot);
            Assert.AreEqual(1, _g.SwapCells.Count);
            Release();
            Assert.AreSame(bow, _run.Bag.At(2, 1));
            Assert.AreSame(bow, _run.Bag.At(2, 2));
            Assert.IsTrue(dagger.InTray);
            Assert.IsTrue(TrayAt(0, 0) == dagger || TrayAt(0, 1) == dagger, "the dagger did not take the bow's old cells");
            Assert.IsNull(_run.Tray.Holder, "the held tray cells were not let go");
        }

        // Two items of one shape take each other's cells exactly, each turned to fit them.
        [Test]
        public void SameShapesTakeEachOthersCells()
        {
            var bow = Put("bow", 1, 1);
            var tome = _run.MakeItem("tome", 1);
            _run.Bag.Place(tome, 3, 2);
            DragTo(CellX(1), CellY(1), CellX(3), LiftY(2));
            Assert.AreSame(tome, _g.Swap);
            Release();
            Assert.AreSame(bow, _run.Bag.At(3, 2));
            Assert.AreSame(bow, _run.Bag.At(4, 2));
            Assert.AreSame(tome, _run.Bag.At(1, 1));
            Assert.AreSame(tome, _run.Bag.At(1, 2));
        }

        // The user's screenshot (2026-11-11): a 2x2 held half over a 1x2 standing at the belly's edge. Its centre, the
        // corner between four cells, is on the free cell beside the 1x2, so nothing is under the held point; its cells
        // land on that free column and the 1x2's, and the 1x2 alone is in the way: they swap.
        [Test]
        public void HeldHalfOverAnItemSwapsWithItThoughTheHeldPointIsBesideIt()
        {
            var shield = Put("shield", 0, 0);
            var tnt = _run.MakeItem("tnt", 1);
            tnt.SetRot(1);
            _run.Bag.Place(tnt, 5, 2);
            // The shield's centre a quarter cell right of column 4's middle (its cells: columns 4 and 5), on the line
            // between rows 2 and 3.
            DragTo(CellX(0), CellY(0), CellX(4) + _g.Frame.Cell / 4f, _g.Frame.CellY(3) + _l.DragLift);
            Assert.AreEqual(4, _g.Gx, "the shield's cells are not on columns 4 and 5");
            Assert.IsNull(_run.Bag.At(4, 2));
            Assert.IsNull(_run.Bag.At(4, 3));
            Assert.AreSame(tnt, _g.Swap);
            Assert.IsTrue(_g.Valid);
            Release();
            Assert.AreSame(shield, _run.Bag.At(4, 2));
            Assert.AreSame(shield, _run.Bag.At(5, 3));
            Assert.IsTrue(tnt.InBag);
            Assert.IsTrue(_run.Bag.At(0, 0) == tnt || _run.Bag.At(1, 0) == tnt, "the tnt did not take the shield's old cells");
            Assert.IsFalse(Fed(FxKind.Sound, (int)Sfx.Bad));
        }

        // The shield in the belly has no 2x2 round the dagger's tray cell to go to: no swap, the dagger goes back.
        [Test]
        public void NoSwapWhereTheOtherCannotGoBack()
        {
            var shield = Put("shield", 3, 1);
            var dagger = Stow("dagger", 0, 0);
            Stow("fang", 1, 1);
            DragTo(TrayX(0), TrayY(0), CellX(3), LiftY(1));
            Assert.IsNull(_g.Swap);
            Assert.IsFalse(_g.Valid);
            Release();
            Assert.AreSame(dagger, TrayAt(0, 0));
            Assert.AreSame(shield, _run.Bag.At(3, 1));
            Assert.IsTrue(Fed(FxKind.Sound, (int)Sfx.Bad));
        }

        [Test]
        public void BellyItemSwapsWithAnotherTrayItem()
        {
            var bow = Stow("bow", 2, 0);
            var coin = Put("coin", 2, 1);
            DragTo(CellX(2), CellY(1), TrayX(2), TrayLiftY(1));
            Assert.AreSame(bow, _g.Swap);
            Release();
            Assert.IsTrue(coin.InTray);
            Assert.IsTrue(TrayAt(2, 0) == coin || TrayAt(2, 1) == coin);
            Assert.AreSame(bow, _run.Bag.At(2, 1), "the bow does not lie on the coin's old cell");
        }

        // A shelf item's partner goes to its shelf place.
        [Test]
        public void ShelfItemSwapsWithAnotherBellyItem()
        {
            var dagger = Put("dagger", 2, 1);
            var bow = Leave("bow");
            ShelfPoint(0, out float x, out float y);
            DragTo(x, y, CellX(2), CellY(1));
            Assert.AreSame(dagger, _g.Swap);
            Assert.AreEqual(0, _g.SwapCells.Count);
            Release();
            Assert.AreSame(bow, _run.Bag.At(2, 1));
            Assert.IsFalse(dagger.InBag);
            Assert.AreEqual(1, _run.Combat.Floor.Count);
            Assert.AreSame(dagger, _run.Combat.Floor[0].Item, "the dagger did not take the shelf place");
            Assert.AreEqual(FloorState.Floor, _run.Combat.Floor[0].State);
        }

        // The tray item takes the belly copy's cells at the copy's turn; the copy lies in the tray as the held one lay.
        [Test]
        public void TrayItemSwapsIntoTheBellyAtTheCopysTurn()
        {
            var low = _run.MakeItem("bow", 1);
            low.SetRot(1);
            Assert.IsTrue(_run.Bag.CanPlace(low, 1, 1));
            _run.Bag.Place(low, 1, 1);
            var high = Stow("bow", 0, 0, 3);
            DragTo(TrayX(0), TrayY(0), CellX(1), LiftY(1));
            Assert.AreSame(low, _g.Swap);
            Release();
            Assert.IsTrue(high.InBag);
            Assert.AreEqual(1, high.Gx);
            Assert.AreEqual(1, high.Gy);
            Assert.AreEqual(1, high.Rot);
            Assert.IsTrue(low.InTray);
            Assert.AreEqual(0, low.Rot);
            Assert.AreSame(low, TrayAt(0, 0));
            Assert.AreSame(low, TrayAt(0, 1));
            Assert.IsNull(_run.Tray.Holder, "the held tray cells were not let go");
        }

        [Test]
        public void HigherStarSwapsWithItsLowerCopyInTheTray()
        {
            var high = Stow("coin", 0, 0, 2);
            var low = Stow("coin", 2, 0);
            DragTo(TrayX(0), TrayY(0), TrayX(2), TrayLiftY(0));
            Assert.AreSame(low, _g.Swap);
            Release();
            Assert.AreSame(high, TrayAt(2, 0));
            Assert.AreSame(low, TrayAt(0, 0));
        }

        [Test]
        public void LeftoverSwapsWithItsLowerCopyAndTheCopyTakesTheShelfPlace()
        {
            var low = Put("dagger", 2, 2);
            var high = Leave("dagger");
            high.SetStar(2);
            ShelfPoint(0, out float x, out float y);
            DragTo(x, y, CellX(2), CellY(2));
            Assert.AreSame(low, _g.Swap);
            Release();
            Assert.IsTrue(high.InBag);
            Assert.AreEqual(2, high.Gx);
            Assert.AreEqual(2, high.Gy);
            Assert.IsFalse(low.InBag);
            Assert.AreEqual(1, _run.Combat.Floor.Count);
            Assert.AreSame(low, _run.Combat.Floor[0].Item, "the copy did not take the shelf place");
            Assert.AreEqual(FloorState.Floor, _run.Combat.Floor[0].State);
        }

        [Test]
        public void StonedCopyDoesNotSwap()
        {
            Put("fang", 1, 1, 2);
            var low = Put("fang", 3, 1);
            low.Stun = 5f;
            DragTo(CellX(1), CellY(1), CellX(3), LiftY(1));
            Assert.IsNull(_g.Swap);
            _g.Cancel();
        }

        [Test]
        public void NothingIsPickedOutsidePrepAndFight()
        {
            Put("fang", 2, 1);
            _run.Quit();
            Assert.IsFalse(_g.Down(CellX(2), CellY(1), _now, Pointer));
            Assert.IsFalse(_g.Pressed);
        }

        // ---- the shelf: loot the last wave left (prep only; not in the demo) ----
        // Fills the tray with fangs and leaves `id` on the floor, which puts it on the shelf in prep.
        private ItemInstance Leave(string id)
        {
            MimicTestData.FillTray(_run, "fang");
            var it = _run.MakeItem(id, 1);
            _run.Combat.Loot.Drop(it, _l.W / 2f, _l.MouthY);
            return it;
        }

        // The shelf as laid out now, and the centre of its item i.
        private ShelfSpot[] ShelfNow()
        {
            var spots = new ShelfSpot[BellyLayout.ShelfCapacity];
            BellyLayout.LayShelf(_g.Frame.Cell, _run.Combat.Floor, spots);
            return spots;
        }

        private void ShelfPoint(int i, out float x, out float y)
        {
            var spots = ShelfNow();
            x = spots[i].X;
            y = spots[i].Y;
        }

        // The belly's cell as drawn on a 9:16 screen, and the most it gets on a tall one (Layout.CellMax).
        private const float Cell916 = 82f;
        private const float CellTall = 100f;

        // Drops items of these grid sizes on the shelf (toss seeds seed, seed + 1, ...) at this cell size.
        private static ShelfSpot[] Shelf(float cell, int seed, params (int w, int h)[] shapes)
        {
            var spots = new ShelfSpot[shapes.Length];
            for (int i = 0; i < shapes.Length; i++)
            {
                spots[i].Bw = shapes[i].w;
                spots[i].Bh = shapes[i].h;
                spots[i].Place.Seed = seed + i;
            }
            BellyLayout.LayShelf(cell, shapes.Length, spots);
            return spots;
        }

        private static (int, int)[] Many(int n, (int, int) shape)
        {
            var list = new (int, int)[n];
            for (int i = 0; i < n; i++) list[i] = shape;
            return list;
        }

        private static bool LiesAt(ShelfSpot a, ShelfSpot b) => a.X == b.X && a.Y == b.Y && a.Tilt == b.Tilt;

        // The area the boxes round two laid items' tilted grids share.
        private static float Overlap(ShelfSpot a, ShelfSpot b, out float areaA, out float areaB)
        {
            BellyLayout.ShelfBox(a, out float ahw, out float ahh);
            BellyLayout.ShelfBox(b, out float bhw, out float bhh);
            areaA = 4f * ahw * ahh;
            areaB = 4f * bhw * bhh;
            float ox = System.Math.Min(a.X + ahw, b.X + bhw) - System.Math.Max(a.X - ahw, b.X - bhw);
            float oy = System.Math.Min(a.Y + ahh, b.Y + bhh) - System.Math.Max(a.Y - ahh, b.Y - bhh);
            return ox > 0f && oy > 0f ? ox * oy : 0f;
        }

        // How much of the smaller of the two it is.
        private static float Share(ShelfSpot a, ShelfSpot b) => Overlap(a, b, out float areaA, out float areaB) / System.Math.Min(areaA, areaB);

        // The board's dark well (the frame less 14 / 18 / 14 / 14).
        private float WellLeft => (_l.W - BellyLayout.ShelfWidth) / 2f + 14f;
        private float WellRight => (_l.W + BellyLayout.ShelfWidth) / 2f - 14f;
        private static float WellTop => BellyLayout.ShelfTop + 18f;
        private static float WellBottom => BellyLayout.ShelfTop + BellyLayout.ShelfHeight - 14f;

        private static readonly (int, int)[] Shapes = { (1, 1), (2, 1), (1, 2), (2, 2), (3, 1), (1, 3), (3, 2), (2, 3) };

        // n items of mix `mix` of the items' grids.
        private static (int, int)[] Mix(int mix, int n)
        {
            var list = new (int, int)[n];
            for (int i = 0; i < n; i++) list[i] = Shapes[(mix + i * (mix + 1)) % Shapes.Length];
            return list;
        }

        // Every count up to a full shelf, every mix of the items' grids, on a 9:16 and a tall screen: each item is
        // drawn at the belly's cell size, so it looks as it will in the belly; one too tall for the well lies on its
        // side; each is tossed inside the well the same way for the same pile, and the finger finds the one on top
        // under it.
        [Test]
        public void ShelfItemsLieAtTheBellysSizeInTheWell()
        {
            foreach (float cell in new[] { Cell916, CellTall })
                for (int mix = 0; mix < Shapes.Length; mix++)
                    for (int n = 1; n <= BellyLayout.ShelfCapacity; n++)
                    {
                        var spots = Shelf(cell, 1 + 100 * mix, Mix(mix, n));
                        var again = Shelf(cell, 1 + 100 * mix, Mix(mix, n));
                        for (int i = 0; i < n; i++)
                        {
                            var s = spots[i];
                            string at = " (" + s.Bw + "x" + s.Bh + ", item " + i + " of " + n + ", mix " + mix + ", cell " + cell + ")";
                            Assert.IsTrue(LiesAt(s, again[i]), "the same pile was tossed another way" + at);
                            Assert.AreEqual(cell, s.Cell, "not drawn at the belly's cell size" + at);
                            float square = s.Bh == 3 ? 90f : 0f;
                            Assert.LessOrEqual(System.Math.Abs(s.Tilt - square), BellyLayout.ShelfMaxTilt + 0.001f, "tilted too far, or a 3-tall item not on its side" + at);
                            BellyLayout.ShelfBox(s, out float hw, out float hh);
                            Assert.IsTrue(s.X - hw >= WellLeft && s.X + hw <= WellRight && s.Y - hh >= WellTop && s.Y + hh <= WellBottom, "leaves the well" + at);
                            Assert.GreaterOrEqual(BellyLayout.ShelfPickAt(spots, n, s.X, s.Y), i, "picks one under it" + at);
                        }
                        Assert.AreEqual(n - 1, BellyLayout.ShelfPickAt(spots, n, spots[n - 1].X, spots[n - 1].Y), "the top item is not picked");
                    }
            // A few lie tossed, not square.
            var four = Shelf(Cell916, 1, Many(4, (1, 1)));
            float minTilt = float.MaxValue, maxTilt = float.MinValue;
            foreach (var s in four) { minTilt = System.Math.Min(minTilt, s.Tilt); maxTilt = System.Math.Max(maxTilt, s.Tilt); }
            Assert.Greater(maxTilt - minTilt, 15f, "4 leftovers lie almost square");
        }

        // The pile stays put (the user's call, 2026-11-03: dig through it): whichever item is taken, the rest lie where
        // they lay.
        [Test]
        public void ShelfPileStaysPutAsItemsComeAndGo()
        {
            foreach (float cell in new[] { Cell916, CellTall })
                for (int mix = 0; mix < Shapes.Length; mix++)
                    for (int n = 1; n <= BellyLayout.ShelfCapacity; n++)
                    {
                        var pile = Shelf(cell, 1 + 100 * mix, Mix(mix, n));
                        string at = " (" + n + " items, mix " + mix + ", cell " + cell + ")";
                        for (int k = 0; k < n; k++)
                        {
                            var rest = new ShelfSpot[n - 1];
                            for (int j = 0; j < n - 1; j++) rest[j] = pile[j < k ? j : j + 1];
                            BellyLayout.LayShelf(cell, n - 1, rest);
                            for (int j = 0; j < n - 1; j++) Assert.IsTrue(LiesAt(rest[j], pile[j < k ? j : j + 1]), "taking item " + k + " moved another" + at);
                        }
                    }
        }

        // A few leftovers lie partly over each other even with room left (a messy pile), but none hides another.
        [Test]
        public void FewShelfItemsLieMessyButInSight()
        {
            var sets = new[] { Many(3, (1, 1)), new[] { (1, 2), (1, 1), (2, 1) }, new[] { (2, 2), (1, 1) } };
            foreach (float cell in new[] { Cell916, CellTall })
                for (int seed = 1; seed < 60; seed += 7)
                    foreach (var set in sets)
                    {
                        var spots = Shelf(cell, seed, set);
                        for (int i = 0; i < spots.Length; i++)
                            for (int k = 0; k < i; k++)
                                Assert.LessOrEqual(Share(spots[i], spots[k]), 0.5f, "item " + i + " hides item " + k + " (seed " + seed + ", cell " + cell + ")");
                    }
            int messy = 0;
            for (int seed = 1; seed <= 30; seed++)
            {
                var coins = Shelf(Cell916, seed, Many(3, (1, 1)));
                if (Share(coins[0], coins[1]) > 0.05f || Share(coins[0], coins[2]) > 0.05f || Share(coins[1], coins[2]) > 0.05f) messy++;
            }
            Assert.Greater(messy, 15, "3 leftovers mostly lie neatly apart");
            // Three shields and a sword on a tall screen: the sword lies on its side, on top, picked first.
            var shields = Shelf(CellTall, 1, (2, 2), (2, 2), (2, 2), (1, 3));
            Assert.AreEqual(90f, shields[3].Tilt, BellyLayout.ShelfMaxTilt, "the sword does not lie on its side");
            Assert.AreEqual(3, BellyLayout.ShelfPickAt(shields, 4, shields[3].X, shields[3].Y), "the sword on top is not picked");
        }

        [Test]
        public void LeftoverDragsFromTheShelfIntoTheBelly()
        {
            var bow = Leave("bow");
            ShelfPoint(0, out float x, out float y);
            // Taken at its centre, the bow is held there: its centre on the line between rows 1 and 2.
            DragTo(x, y, CellX(4), CellY(1) + _g.Frame.Cell / 2f);
            Assert.AreEqual(DragSource.Floor, _g.From);
            Assert.AreEqual(FloorState.Held, _run.Combat.Floor[0].State, "the lifted item gave up its shelf place");
            Assert.IsTrue(_g.Valid);
            Release();
            Assert.IsTrue(bow.InBag);
            Assert.AreEqual(4, bow.Gx);
            Assert.AreEqual(1, bow.Gy);
            Assert.AreEqual(0, _run.Combat.Floor.Count, "the placed item is still on the shelf");
        }

        [Test]
        public void LeftoverMergesIntoItsTwin()
        {
            var twin = Put("dagger", 2, 2);
            Leave("dagger");
            ShelfPoint(0, out float x, out float y);
            DragTo(x, y, CellX(2), CellY(2));
            Assert.AreSame(twin, _g.Merge);
            Release();
            Assert.AreEqual(2, twin.Star);
            Assert.AreEqual(0, _run.Combat.Floor.Count);
        }

        // Twins merge on the shelf too (the user's call, 2026-11-06): a shelf item let go with its centre over a twin
        // (same item, same star) merges into it there; the twin stays where it lay.
        [Test]
        public void ShelfTwinsMergeOnTheShelf()
        {
            var twin = Leave("dagger");
            var other = Leave("dagger");
            var before = ShelfNow();
            // Taken at its centre (it lies on top), it is held there: its centre on the twin's.
            DragTo(before[1].X, before[1].Y, before[0].X, before[0].Y);
            Assert.AreSame(other, _g.Item);
            Assert.AreEqual(DropZone.Shelf, _g.Zone);
            Assert.AreSame(twin, _g.Merge);
            Assert.AreEqual(before[0].X, _g.MergeSpot.X, 0.01f, "the ring is not on the twin");
            Assert.AreEqual(before[0].Y, _g.MergeSpot.Y, 0.01f, "the ring is not on the twin");
            Assert.IsFalse(_g.BellyLanding(out _), "a shelf merge counts in the belly");
            Release();
            Assert.AreEqual(2, twin.Star);
            var floor = _run.Combat.Floor;
            Assert.AreEqual(1, floor.Count, "the merged item is still on the shelf");
            Assert.AreSame(twin, floor[0].Item);
            Assert.AreEqual(FloorState.Floor, floor[0].State);
            Assert.IsTrue(LiesAt(ShelfNow()[0], before[0]), "the twin moved");
            Assert.IsTrue(Fed(FxKind.MergeFx));
        }

        // A copy at another star is no twin: it just lies on top of the pile.
        [Test]
        public void ShelfCopyOfAnotherStarDoesNotMerge()
        {
            var low = Leave("dagger");
            var high = Leave("dagger");
            high.SetStar(2);
            var before = ShelfNow();
            DragTo(before[1].X, before[1].Y, before[0].X, before[0].Y);
            Assert.AreEqual(DropZone.Shelf, _g.Zone);
            Assert.IsNull(_g.Merge);
            Assert.IsTrue(_g.Valid);
            Release();
            Assert.AreEqual(1, low.Star);
            Assert.AreEqual(2, high.Star);
            Assert.AreEqual(2, _run.Combat.Floor.Count);
        }

        // A belly item let go over a shelf twin merges into it, even with the shelf full: a merge takes no place.
        [Test]
        public void BellyItemMergesIntoItsShelfTwinEvenWithTheShelfFull()
        {
            for (int i = 0; i < BellyLayout.ShelfCapacity - 1; i++) Leave("coin");
            var twin = Leave("dagger");
            var dagger = Put("dagger", 2, 1);
            var s = ShelfNow()[BellyLayout.ShelfCapacity - 1];
            DragTo(CellX(2), CellY(1), s.X, s.Y + _l.DragLift);
            Assert.AreEqual(DropZone.Shelf, _g.Zone);
            Assert.AreSame(twin, _g.Merge);
            Release();
            Assert.IsFalse(dagger.InBag);
            Assert.AreEqual(2, twin.Star);
            Assert.AreEqual(BellyLayout.ShelfCapacity, _run.Combat.Floor.Count);
            Assert.IsFalse(Fed(FxKind.Sound, (int)Sfx.Bad));
        }

        [Test]
        public void LeftoverTradesPlacesWithATrayItem()
        {
            Leave("bow");
            var gem = Leave("gem");
            var fang = TrayAt(1, 0);
            ShelfPoint(1, out float x, out float y);
            DragTo(x, y, TrayX(1), TrayY(0));
            Assert.AreSame(fang, _g.Swap);
            Release();
            Assert.AreSame(gem, TrayAt(1, 0));
            Assert.AreEqual(2, _run.Combat.Floor.Count);
            Assert.AreSame(fang, _run.Combat.Floor[1].Item, "the tray item did not take the shelf place");
            Assert.AreEqual(FloorState.Floor, _run.Combat.Floor[1].State);
        }

        // A point on shelf item i that picks it, not one lying over it (a few points over its grid, as drawn).
        private bool ShelfFreePoint(int i, out float x, out float y)
        {
            var spots = ShelfNow();
            int n = BellyLayout.Shelved(_run.Combat.Floor.Count);
            var s = spots[i];
            double turn = s.Tilt * System.Math.PI / 180.0;
            float cos = (float)System.Math.Cos(turn), sin = (float)System.Math.Sin(turn);
            for (int a = -2; a <= 2; a++)
                for (int b = -2; b <= 2; b++)
                {
                    float u = a * 0.2f * s.Bw * s.Cell, v = b * 0.2f * s.Bh * s.Cell;
                    x = s.X + u * cos - v * sin;
                    y = s.Y + u * sin + v * cos;
                    if (BellyLayout.ShelfPickAt(spots, n, x, y) == i) return true;
                }
            x = y = 0f;
            return false;
        }

        // Moved on the shelf (the user's call, 2026-11-04: arrange it), a shelf item follows the finger as it was taken,
        // keeps its turn and lies on top exactly where it showed; the rest stay put. No spit, no bad drop.
        [Test]
        public void LeftoverMovedOnTheShelfLiesWhereItWasLetGo()
        {
            var coin = Leave("coin");
            var gem = Leave("gem");
            var before = ShelfNow();
            Assert.IsTrue(ShelfFreePoint(0, out float x, out float y), "the coin lies hidden under the gem");
            // Towards the middle of the well, so it does not meet an edge.
            float dx = before[0].X < _l.W / 2f ? 40f : -40f;
            float dy = before[0].Y < BellyLayout.ShelfTop + BellyLayout.ShelfHeight / 2f ? 30f : -30f;
            DragTo(x, y, x + dx, y + dy);
            Assert.AreSame(coin, _g.Item, "the coin was not picked");
            Assert.AreEqual(DropZone.Shelf, _g.Zone);
            Assert.IsTrue(_g.Valid);
            var shown = _g.ShelfDrop;
            Assert.AreEqual(before[0].X + dx, shown.X, 0.01f, "the coin does not follow the finger as it was taken");
            Assert.AreEqual(before[0].Y + dy, shown.Y, 0.01f, "the coin does not follow the finger as it was taken");
            Assert.AreEqual(before[0].Tilt, shown.Tilt, 0.001f, "the coin lost its turn");
            _run.Feedback.Clear();
            Release();
            var floor = _run.Combat.Floor;
            Assert.AreEqual(2, floor.Count);
            Assert.AreSame(gem, floor[0].Item);
            Assert.AreSame(coin, floor[1].Item, "the moved coin is not on top of the pile");
            Assert.AreEqual(FloorState.Floor, floor[1].State);
            var after = ShelfNow();
            Assert.IsTrue(LiesAt(after[0], before[1]), "the gem moved");
            Assert.IsTrue(LiesAt(after[1], shown), "the coin does not lie where it showed");
            Assert.IsTrue(Fed(FxKind.Sound, (int)Sfx.Place));
            Assert.IsFalse(Fed(FxKind.Sound, (int)Sfx.Bad));
            Assert.IsFalse(Fed(FxKind.Toast, (int)ToastKind.SpitFightOnly), "a shelf item moved on the shelf is a spit");
        }

        // Pulled off the shelf (the user's call, 2026-11-04: it was hard), a shelf item stays where the finger took it,
        // with no jump: once its centre is under the board it is off the shelf (let go there, it goes back where it
        // lay), and further down it lands in the belly under where it shows.
        [Test]
        public void LeftoverPulledOffTheShelfStaysOnTheFinger()
        {
            var bow = Leave("bow");
            var before = ShelfNow();
            Assert.IsTrue(ShelfFreePoint(0, out float x, out float y));
            float gx = x - before[0].X, gy = y - before[0].Y;
            Assert.Greater(gx * gx + gy * gy, 1f, "the bow was taken at its centre: no offset to keep");
            float fy = BellyLayout.ShelfBottom + gy + 10f;
            Assert.Less(fy, _l.SpitLineY);
            DragTo(x, y, x, fy);
            Assert.AreEqual(DropZone.None, _g.Zone, "the bow pulled off the board is still on the shelf");
            Assert.AreEqual(x - gx, _g.HeldX, 0.01f, "the bow jumped off the finger");
            Assert.AreEqual(fy - gy, _g.HeldY, 0.01f, "the bow jumped off the finger");
            // Moved back up over the board, it is on the shelf again, where it shows.
            _g.Move(x, BellyLayout.ShelfBottom + gy - 10f, Pointer);
            Assert.AreEqual(DropZone.Shelf, _g.Zone);
            Assert.AreEqual(BellyLayout.ShelfBottom - 10f, _g.HeldY, 0.01f);
            _g.Move(x, fy, Pointer);
            Release();
            Assert.IsTrue(LiesAt(ShelfNow()[0], before[0]), "the bow let go off the shelf did not go back where it lay");
            // On into the belly: held the same way, it lands at (2, 1), its centre on the line between rows 1 and 2.
            DragTo(x, y, CellX(2) + gx, _g.Frame.CellY(2) + gy);
            Assert.AreEqual(DropZone.Bag, _g.Zone);
            Assert.AreEqual(CellX(2), _g.HeldX, 0.01f);
            Assert.IsTrue(_g.Valid);
            Assert.AreEqual(2, _g.Gx);
            Assert.AreEqual(1, _g.Gy);
            Release();
            Assert.IsTrue(bow.InBag);
            Assert.AreEqual(2, bow.Gx);
            Assert.AreEqual(1, bow.Gy);
            Assert.AreEqual(0, _run.Combat.Floor.Count);
        }

        // Let go with no place for it, a shelf item goes back where it lay, in its place in the pile (the user's call,
        // 2026-11-04: it used to be thrown back under the pile, elsewhere).
        [Test]
        public void LeftoverLetGoWithNoPlaceGoesBackWhereItLay()
        {
            var coin = Leave("coin");
            var bow = Leave("bow");
            for (int y = 0; y < _run.Bag.Rows; y++)
                for (int x = 0; x < _run.Bag.Cols; x++)
                    Put("fang", x, y);
            var before = ShelfNow();
            ShelfPoint(1, out float px, out float py);
            DragTo(px, py, CellX(2), CellY(1));
            Assert.AreSame(bow, _g.Item, "the bow on top was not picked");
            Assert.AreEqual(DropZone.Bag, _g.Zone);
            Assert.IsFalse(_g.Valid, "the full belly takes the bow");
            Release();
            var floor = _run.Combat.Floor;
            Assert.AreSame(coin, floor[0].Item);
            Assert.AreSame(bow, floor[1].Item, "the bow did not go back to its place in the pile");
            Assert.AreEqual(FloorState.Floor, floor[1].State);
            var after = ShelfNow();
            Assert.IsTrue(LiesAt(after[0], before[0]), "the coin moved");
            Assert.IsTrue(LiesAt(after[1], before[1]), "the bow did not go back where it lay");
            Assert.IsTrue(Fed(FxKind.Sound, (int)Sfx.Bad));
        }

        // A shelf sword lies down over the (full) tray, and goes back on the shelf at its own turn.
        [Test]
        public void LeftoverTurnedOverTheTrayGoesBackAtItsOwnTurn()
        {
            var sword = Leave("sword");
            ShelfPoint(0, out float x, out float y);
            DragTo(x, y, TrayX(1), TrayY(0));
            Assert.AreEqual(DropZone.Tray, _g.Zone);
            Assert.IsFalse(_g.Valid, "the full tray takes the sword");
            Assert.AreEqual(1, sword.Rot, "over the tray the sword does not lie down");
            Release();
            Assert.AreEqual(0, sword.Rot);
            Assert.AreSame(sword, _run.Combat.Floor[0].Item);
            Assert.AreEqual(FloorState.Floor, _run.Combat.Floor[0].State);
        }

        [Test]
        public void LeftoverPastTheShelfIsPickedOnTheFloor()
        {
            for (int i = 0; i < BellyLayout.ShelfCapacity; i++) Leave("coin");
            var bow = Leave("bow");
            var f = _run.Combat.Floor[BellyLayout.ShelfCapacity];
            var p = FpvProjection.Project(_data.Rules, f.X, f.Y, 0f, 0f);
            DragTo(p.X, p.Y - 20f * p.K, p.X, p.Y - 80f * p.K);
            Assert.AreSame(bow, _g.Item);
            Release();
            Assert.AreSame(f, _run.Combat.Floor[BellyLayout.ShelfCapacity], "a leftover past the shelf let go left its place on the floor");
            Assert.AreSame(bow, f.Item);
        }

        // Let go on the shelf, an item lies where it was let go at the turn it is given (a shelf item moved keeps its
        // own, one from the belly or the tray lies square), kept inside the well (a 3-tall one on its side), and stays
        // there while the pile changes round it.
        [Test]
        public void ItemLetGoOnTheShelfLiesWhereItWasLetGo()
        {
            foreach (float cell in new[] { Cell916, CellTall })
                foreach (var (w, h) in Shapes)
                    foreach (float turn in new[] { 0f, 0.7f, -0.7f })
                        foreach (var (x, y) in new[] { (360f, 280f), (0f, 0f), (720f, 600f) })
                    {
                        var s = BellyLayout.ShelfDropAt(cell, w, h, turn, x, y);
                        string at = " (" + w + "x" + h + " turn " + turn + " at " + x + "," + y + ", cell " + cell + ")";
                        float square = h == 3 ? 90f : 0f;
                        Assert.AreEqual(turn, s.Place.Turn, "its turn was not kept" + at);
                        if (turn == 0f) Assert.AreEqual(square, s.Tilt, 0.001f, "tilted, or a 3-tall item not on its side" + at);
                        else Assert.LessOrEqual(System.Math.Abs(s.Tilt - square), BellyLayout.ShelfMaxTilt * 0.7f + 0.001f, "tilted too far" + at);
                        Assert.AreEqual(cell, s.Cell, "not drawn at the belly's cell size" + at);
                        BellyLayout.ShelfBox(s, out float hw, out float hh);
                        Assert.IsTrue(s.X - hw >= WellLeft - 0.01f && s.X + hw <= WellRight + 0.01f && s.Y - hh >= WellTop - 0.01f && s.Y + hh <= WellBottom + 0.01f, "leaves the well" + at);
                        if (x == 360f)
                        {
                            Assert.AreEqual(x, s.X, 0.01f, "not where it was let go" + at);
                            Assert.AreEqual(y, s.Y, 0.01f, "not where it was let go" + at);
                        }
                        else Assert.AreEqual(x == 0f ? WellLeft + 6f : WellRight - 6f, x == 0f ? s.X - hw : s.X + hw, 0.01f, "not pushed into the nearest corner" + at);
                        var pile = new ShelfSpot[3];
                        pile[0] = new ShelfSpot { Bw = 1, Bh = 1, Place = new ShelfPlace { Seed = 3 } };
                        pile[1] = s;
                        pile[2] = new ShelfSpot { Bw = 2, Bh = 1, Place = new ShelfPlace { Seed = 4 } };
                        BellyLayout.LayShelf(cell, 3, pile);
                        Assert.IsTrue(LiesAt(pile[1], s), "the pile moved it" + at);
                    }
        }

        // An empty shelf stays hidden while an item is moved about in the belly or the tray, and shows only once one
        // is taken up over the field (the user's call, 2026-11-04: it popped up for any drag).
        [Test]
        public void EmptyShelfShowsOnlyForAnItemTakenUpOverTheField()
        {
            Put("fang", 2, 1);
            Assert.AreEqual(0, _run.Combat.Floor.Count);
            DragTo(CellX(2), CellY(1), CellX(4), CellY(2));
            Assert.AreEqual(DropZone.Bag, _g.Zone);
            Assert.IsFalse(_g.ShelfWanted, "the empty shelf shows for an item moved about in the belly");
            _g.Move(CellX(4), _l.SpitLineY + 10f, Pointer);
            Assert.IsFalse(_g.ShelfWanted, "the empty shelf shows before the item leaves the belly");
            _g.Move(CellX(4), _l.SpitLineY - 10f, Pointer);
            Assert.IsTrue(_g.ShelfWanted, "the shelf does not show for an item taken up over the field");
            _g.Move(CellX(4), CellY(2), Pointer);
            Assert.IsFalse(_g.ShelfWanted, "the shelf stays up after the item went back down into the belly");
            Release();
            Assert.IsFalse(_g.ShelfWanted);
            Stow("dagger", 0, 0);
            DragTo(TrayX(0), TrayY(0), TrayX(2), TrayY(0));
            Assert.AreEqual(DropZone.Tray, _g.Zone);
            Assert.IsFalse(_g.ShelfWanted, "the empty shelf shows for an item moved about in the tray");
            Release();
        }

        // In the prep phase the field is the shelf's (the user's call, 2026-11-04): a belly item let go there lies on
        // it where it was let go, instead of being refused as a spit.
        [Test]
        public void BellyItemLetGoOverTheFieldInPrepLiesOnTheShelf()
        {
            var fang = Put("fang", 2, 1);
            float x = _l.W / 2f + 100f, y = BellyLayout.ShelfTop + 140f;
            DragTo(CellX(2), CellY(1), x, y + _l.DragLift);
            Assert.AreEqual(DropZone.Shelf, _g.Zone);
            Assert.IsTrue(_g.Valid);
            _run.Feedback.Clear();
            Release();
            Assert.IsFalse(fang.InBag);
            Assert.IsFalse(fang.InTray);
            Assert.AreEqual(1, _run.Combat.Floor.Count);
            Assert.AreSame(fang, _run.Combat.Floor[0].Item);
            Assert.AreEqual(FloorState.Floor, _run.Combat.Floor[0].State);
            var s = ShelfNow()[0];
            Assert.AreEqual(x, s.X, 0.01f, "the fang does not lie where it was let go");
            Assert.AreEqual(y, s.Y, 0.01f, "the fang does not lie where it was let go");
            Assert.AreEqual(0f, s.Tilt);
            Assert.IsTrue(Fed(FxKind.Sound, (int)Sfx.Place));
            Assert.IsFalse(Fed(FxKind.Toast, (int)ToastKind.SpitFightOnly), "refused as a spit");
        }

        // A tray item goes on top of the pile and gives its tray cells up; picked again, it goes back.
        [Test]
        public void TrayItemLetGoOverTheFieldInPrepLiesOnTopOfTheShelf()
        {
            var coin = Leave("coin");
            var fang = TrayAt(0, 0);
            DragTo(TrayX(0), TrayY(0), _l.W / 2f, BellyLayout.ShelfTop + 140f + _l.DragLift);
            Assert.AreEqual(DropZone.Shelf, _g.Zone);
            Release();
            Assert.IsFalse(fang.InTray);
            Assert.IsNull(TrayAt(0, 0));
            Assert.IsNull(_run.Tray.Holder, "the tray still keeps the cells of the item put on the shelf");
            Assert.AreEqual(2, _run.Combat.Floor.Count);
            Assert.AreSame(coin, _run.Combat.Floor[0].Item);
            Assert.AreSame(fang, _run.Combat.Floor[1].Item, "the fang is not on top of the pile");
            ShelfPoint(1, out float x, out float y);
            DragTo(x, y, TrayX(0), TrayY(0));
            Assert.AreSame(fang, _g.Item, "the fang on top was not picked");
            Release();
            Assert.AreSame(fang, TrayAt(0, 0));
            Assert.AreEqual(1, _run.Combat.Floor.Count);
        }

        [Test]
        public void FullShelfSendsTheItemBack()
        {
            for (int i = 0; i < BellyLayout.ShelfCapacity; i++) Leave("coin");
            var fang = Put("fang", 2, 1);
            DragTo(CellX(2), CellY(1), _l.W / 2f, BellyLayout.ShelfTop + 140f + _l.DragLift);
            Assert.AreEqual(DropZone.Shelf, _g.Zone);
            Assert.IsFalse(_g.Valid, "a full shelf takes more");
            Release();
            Assert.IsTrue(fang.InBag);
            Assert.AreEqual(2, fang.Gx);
            Assert.AreEqual(1, fang.Gy);
            Assert.AreEqual(BellyLayout.ShelfCapacity, _run.Combat.Floor.Count);
            Assert.IsTrue(Fed(FxKind.Sound, (int)Sfx.Bad));
        }

        [Test]
        public void ShelfGoesWithTheFightPress()
        {
            Leave("bow");
            ShelfPoint(0, out float x, out float y);
            _run.StartWave();
            Assert.AreEqual(0, _run.Combat.Floor.Count);
            Assert.IsFalse(_g.Down(x, y, _now, Pointer));
        }

        // A merge swells the picture (Pop). Outside a fight it settles too, in the belly, in the tray and on the shelf:
        // the demo only settled it in a fight, and our pictures fill their tiles, so a held swell spills over.
        [Test]
        public void MergePopSettlesInPrep()
        {
            Assert.AreEqual(RunPhase.Prep, _run.Phase);
            var inBag = Put("dagger", 0, 0);
            var inTray = Stow("dagger", 0, 0);
            var onShelf = Leave("dagger");
            Assert.IsTrue(_run.TryMerge(_run.MakeItem("dagger", 1), inBag));
            Assert.IsTrue(_run.TryMerge(_run.MakeItem("dagger", 1), inTray));
            Assert.IsTrue(_run.TryMerge(_run.MakeItem("dagger", 1), onShelf));
            Assert.Greater(inBag.Pop, 0f);
            Assert.Greater(inTray.Pop, 0f);
            Assert.Greater(onShelf.Pop, 0f);
            for (int i = 0; i < 60; i++) _run.Tick(1f / 60f);
            Assert.AreEqual(0f, inBag.Pop, "belly item still swollen after 1 s of prep");
            Assert.AreEqual(0f, inTray.Pop, "tray item still swollen after 1 s of prep");
            Assert.AreEqual(0f, onShelf.Pop, "shelf item still swollen after 1 s of prep");
        }

        // ---- merge hints (the user's calls, 2026-11-06; not in the demo) ----
        // The held item's merge lines run to its twins: same item and star, not stoned, in the belly, the tray and on
        // the shelf in prep.
        [Test]
        public void TwinsAreFoundInTheBellyTheTrayAndOnTheShelf()
        {
            var held = Put("dagger", 0, 0);
            var inBag = Put("dagger", 2, 0);
            var inTray = Stow("dagger", 0, 0);
            Put("dagger", 4, 0, 2);
            var stoned = Put("dagger", 0, 2);
            stoned.Stun = 5f;
            Put("fang", 2, 2);
            var onShelf = Leave("dagger");
            var twins = new System.Collections.Generic.List<ItemInstance>();
            _run.CollectTwins(held, twins);
            CollectionAssert.AreEquivalent(new[] { inBag, inTray, onShelf }, twins);
            held.Stun = 5f;
            _run.CollectTwins(held, twins);
            Assert.IsEmpty(twins, "a stoned item cannot be taken up to merge");
        }

        // The lines show only after the finger has been down a moment, so a tap hardly flashes them.
        [Test]
        public void PressTimeCountsWhileHeld()
        {
            Put("dagger", 0, 0);
            Press(CellX(0), CellY(0));
            _g.Tick(_now + 0.25f);
            Assert.AreEqual(0.25f, _g.HeldFor, 0.0001f);
            Release();
            Assert.AreEqual(0f, _g.HeldFor);
        }

        // Every merge knocks the screen a little; with a twin to merge with next, the merged item and that twin bounce,
        // and nothing else does.
        [Test]
        public void MergeKnocksAndBouncesTheNextPair()
        {
            var a = Put("dagger", 0, 0);
            var b = Put("dagger", 2, 0);
            var next = Stow("dagger", 0, 0, 2);
            var other = Put("fang", 4, 0);
            Assert.IsTrue(_run.TryMerge(a, b));
            Assert.Greater(_run.Shake, 0f, "a merge did not knock the screen");
            Assert.Greater(b.Hop, 0f, "the merged item did not bounce");
            Assert.Greater(next.Hop, 0f, "its twin did not bounce");
            Assert.IsFalse(b.HopToCamera, "a merge's bounce goes toward the camera (it goes up the screen)");
            Assert.AreEqual(0f, other.Hop);
            Assert.AreEqual(0f, b.HopLift, "the bounce did not wait for the merge's pop");
            for (int i = 0; i < 60; i++) _run.Tick(1f / 60f);
            Assert.AreEqual(0f, b.Hop, "still bouncing after 1 s");
            Assert.AreEqual(0f, next.Hop, "still bouncing after 1 s");
        }

        [Test]
        public void MergeWithNoTwinLeftDoesNotBounce()
        {
            var a = Put("dagger", 0, 0);
            var b = Put("dagger", 2, 0);
            var lone = Stow("dagger", 0, 0);
            Assert.IsTrue(_run.TryMerge(a, b));
            Assert.Greater(_run.Shake, 0f);
            Assert.AreEqual(0f, b.Hop);
            Assert.AreEqual(0f, lone.Hop, "a copy at the old star bounced");
        }

        // ---- an evolution (the user's calls, 2026-11-12) ----
        // Star 4 goes up into the evolve banner, hidden where it lies and out of a finger's reach; then it flies down
        // from the banner, as big as it showed there, into its cells, and lands with the evolve rings, a boom and a light
        // shake (none at the merge). The top star does the same from its showcase, which holds the run still until it is closed.
        [Test]
        public void EvolutionGoesUpIntoTheBannerAndSlamsIntoItsPlace()
        {
            int at = _data.Rules.Star.EvolveAt;
            Assert.Less(at, _data.Rules.Star.Max);
            var a = Put("dagger", 0, 0, at - 1);
            var b = Put("dagger", 2, 1, at - 1);
            Assert.IsTrue(_run.TryMerge(a, b));
            Assert.AreEqual(at, b.Star);
            Assert.AreEqual(0f, _run.Shake, "an evolution's merge knocked the screen (the user's call, 2026-11-12: no shake)");
            Assert.IsTrue(b.InBanner, "the evolution did not go up into the banner");
            Assert.IsFalse(b.FromShowcase);
            Assert.IsNull(_run.Showcase, "star 4 opened the showcase");
            Assert.IsFalse(_run.StandsStill);
            Assert.IsTrue(Fed(FxKind.Banner, (int)BannerKind.Evolve));
            Assert.IsFalse(Fed(FxKind.Evolve), "the evolve rings burst on its empty cells");
            Assert.IsFalse(_g.Down(CellX(2), CellY(1), _now, Pointer), "a finger took it out of the banner");
            Assert.IsFalse(_run.CanSwap(Put("fang", 4, 1), b), "it swapped from up in the banner");
            _run.Tick(ItemInstance.EvolveHold);
            Assert.IsFalse(b.InBanner);
            Assert.IsTrue(b.FromBanner);
            var fr = _g.Frame;
            var pose = new ItemPose { X = fr.CellX(b.Gx), Y = fr.CellY(b.Gy), Cell = fr.Cell };
            Assert.IsTrue(ItemFlight.Apply(b, ref pose));
            Assert.Greater(pose.Cell, fr.Cell * 1.3f, "it does not leave the banner big");
            Assert.Less(pose.Y + pose.Cell / 2f, fr.Top, "it does not leave from above the belly");
            _run.Feedback.Clear();
            const float step = 1f / 60f;
            _run.Tick(ItemInstance.EvolveFlyTime - step);
            Assert.IsFalse(Fed(FxKind.Evolve), "it landed before its flight was over");
            _run.Shake = 0f;
            _run.Tick(2f * step);
            Assert.AreEqual(0f, b.Fly);
            Assert.IsFalse(b.FromBanner);
            Assert.IsTrue(Fed(FxKind.Evolve), "no evolve rings where it landed");
            Assert.IsTrue(Fed(FxKind.Sound, (int)Sfx.Boom));
            Assert.Greater(_run.Shake, 0f, "the landing did not shake the screen");
            Assert.LessOrEqual(_run.Shake, RunManager.EvolveLandShake, "the landing shook harder than a light shake");
            pose = new ItemPose { X = fr.CellX(b.Gx), Y = fr.CellY(b.Gy), Cell = fr.Cell };
            Assert.IsFalse(ItemFlight.Apply(b, ref pose));
            Assert.AreEqual(fr.Cell, pose.Cell);
        }

        // The top star opens the showcase: the run stands still on it (its hold does not run out under a frozen game),
        // and once it closes the item flies down from the showcase's picture at once and lands with a light shake.
        [Test]
        public void TopStarOpensTheShowcaseAndFliesDownWhenItCloses()
        {
            int top = _data.Rules.Star.Max;
            var a = Put("dagger", 0, 0, top - 1);
            var b = Put("dagger", 2, 1, top - 1);
            Assert.IsTrue(_run.TryMerge(a, b));
            Assert.AreEqual(top, b.Star);
            Assert.AreSame(b, _run.Showcase, "the top star opened no showcase");
            Assert.AreEqual(0f, _run.Shake, "the top star's merge knocked the screen");
            Assert.IsTrue(_run.StandsStill);
            Assert.IsTrue(b.InBanner);
            Assert.IsTrue(b.FromShowcase);
            Assert.IsTrue(Fed(FxKind.Banner, (int)BannerKind.EvolveMax));
            Assert.IsFalse(Fed(FxKind.Evolve), "the evolve rings burst on its empty cells");
            Assert.IsFalse(_run.CanSwap(Put("fang", 4, 1), b), "it swapped from up in the showcase");

            _run.CloseShowcase();
            Assert.IsNull(_run.Showcase);
            Assert.IsFalse(_run.StandsStill);
            Assert.IsFalse(b.InBanner, "it waits on after the showcase closed");
            Assert.IsTrue(b.FromBanner);
            var fr = _g.Frame;
            var pose = new ItemPose { X = fr.CellX(b.Gx), Y = fr.CellY(b.Gy), Cell = fr.Cell };
            Assert.IsTrue(ItemFlight.Apply(b, ref pose));
            ShapeMath.Bounds(b.Cells, out int bw, out int bh);
            Assert.AreEqual(ItemFlight.ShowcaseY, pose.Y + bh * pose.Cell / 2f, 0.5f, "it does not leave from the showcase's picture");
            Assert.AreEqual(ItemFlight.ShowcaseBox, (bw > bh ? bw : bh) * pose.Cell, 0.5f, "it does not leave as big as the showcase showed it");

            _run.Shake = 0f;
            const float step = 1f / 60f;
            _run.Tick(ItemInstance.EvolveFlyTime - step);
            Assert.AreEqual(0f, _run.Shake, "it shook before it landed");
            _run.Tick(2f * step);
            Assert.IsFalse(b.FromBanner);
            Assert.IsFalse(b.FromShowcase);
            Assert.IsTrue(Fed(FxKind.Evolve), "no evolve rings where it landed");
            Assert.Greater(_run.Shake, 0f, "the landing did not shake the screen");
            Assert.LessOrEqual(_run.Shake, RunManager.EvolveLandShake);
        }

        // A run nobody plays (a bot run) closes the showcase itself once the item's hold runs out.
        [Test]
        public void ShowcaseClosesItselfWithNoPlayer()
        {
            int top = _data.Rules.Star.Max;
            var a = Put("dagger", 0, 0, top - 1);
            var b = Put("dagger", 2, 1, top - 1);
            Assert.IsTrue(_run.TryMerge(a, b));
            _run.Tick(ItemInstance.EvolveHold / 2f);
            Assert.AreSame(b, _run.Showcase);
            _run.Tick(ItemInstance.EvolveHold / 2f + 0.01f);
            Assert.IsNull(_run.Showcase);
            Assert.IsFalse(b.InBanner);
            Assert.IsTrue(b.FromBanner);
        }

        // A booster merged to the top star plays its boosts again once it has landed, not from up in the banner.
        [Test]
        public void TopStarBoosterPlaysItsBoostsWhenItLands()
        {
            int top = _data.Rules.Star.Max;
            Put("coin", 1, 1, top - 1);
            var b = Put("coin", 3, 1, top - 1);
            DragTo(CellX(1), CellY(1), CellX(3), LiftY(1));
            _run.Feedback.Clear();
            Release();
            Assert.AreEqual(top, b.Star);
            Assert.IsFalse(FedBoost(b, 1), "it boosted from up in the banner");
            _run.Tick(ItemInstance.EvolveHold);
            _run.Feedback.Clear();
            _run.Tick(ItemInstance.EvolveFlyTime + 0.05f);
            Assert.IsTrue(FedBoost(b, 1));
        }

        // Lifted on its way down, it is under the finger: no slam.
        [Test]
        public void TopStarLiftedOnItsWayDownLandsNoSlam()
        {
            int top = _data.Rules.Star.Max;
            var a = Put("dagger", 0, 0, top - 1);
            var b = Put("dagger", 2, 1, top - 1);
            Assert.IsTrue(_run.TryMerge(a, b));
            _run.Tick(ItemInstance.EvolveHold);
            DragTo(CellX(2), CellY(1), CellX(4), LiftY(2));
            Assert.AreEqual(0f, b.Fly);
            Assert.IsFalse(b.FromBanner);
            _run.Feedback.Clear();
            _run.Tick(ItemInstance.EvolveFlyTime + 0.05f);
            Assert.IsFalse(Fed(FxKind.Evolve));
            Assert.AreEqual(0f, b.Stomp, "lifted, it stomped");
            Release();
        }

        // The top star stomps in (the user's call, 2026-12-07): pressed into its cells as it lands, and every other belly
        // item bounces toward the camera, the one next to it first and highest, the far one later and lower; the loot
        // tray's items do not. Star 4 stomps nothing.
        [Test]
        public void TopStarLandingStompsAndQuakesTheOthers()
        {
            int top = _data.Rules.Star.Max;
            var a = Put("dagger", 0, 0, top - 1);
            var b = Put("dagger", 2, 1, top - 1);
            var near = Put("fang", 3, 1);
            var far = Put("fang", 5, 3);
            var stowed = Stow("fang", 0, 0);
            Assert.IsTrue(_run.TryMerge(a, b));
            _run.CloseShowcase();
            const float step = 1f / 60f;
            _run.Tick(ItemInstance.EvolveFlyTime - step);
            Assert.AreEqual(0f, b.Stomp, "it stomped before it landed");
            Assert.AreEqual(0f, near.Hop, "the quake came before the landing");
            _run.Tick(2f * step);
            Assert.Greater(b.Stomp, 0f, "the top star did not stomp");
            Assert.AreEqual(0f, b.Press, 0.05f, "it jumps in size as it lands (the press should go on from its flight)");
            Assert.AreEqual(0f, b.Hop, "the stomper bounced too");
            Assert.Greater(near.Hop, 0f, "its neighbour did not bounce");
            Assert.Greater(far.Hop, near.Hop, "the far item did not bounce later than the near one");
            Assert.Greater(near.HopHigh, far.HopHigh, "the near item does not bounce higher");
            Assert.IsTrue(near.HopToCamera, "the quake's bounce goes up the screen, not toward the camera");
            Assert.AreEqual(0f, stowed.Hop, "the loot tray bounced (the user's call: only the belly does)");
            float pressMax = 0f, pressMin = 0f;
            for (int i = 0; i < 60; i++)
            {
                _run.Tick(step);
                pressMax = System.Math.Max(pressMax, b.Press);
                pressMin = System.Math.Min(pressMin, b.Press);
            }
            Assert.Greater(pressMax, 0.5f, "it is not pressed down into its cells");
            Assert.Less(pressMin, 0f, "it never springs back at the camera");
            Assert.AreEqual(0f, b.Stomp, "still stomping after 1 s");
            Assert.AreEqual(0f, b.Press);
            Assert.AreEqual(0f, far.Hop, "still bouncing after 1 s");
            Assert.AreEqual(0f, stowed.Hop, "still bouncing after 1 s");

            int at = _data.Rules.Star.EvolveAt;
            var c = Put("dagger", 0, 3, at - 1);
            var d = Put("dagger", 1, 3, at - 1);
            Assert.IsTrue(_run.TryMerge(c, d));
            _run.Tick(ItemInstance.EvolveHold);
            _run.Tick(ItemInstance.EvolveFlyTime + 0.05f);
            Assert.AreEqual(0f, d.Stomp, "star 4 stomped");
            Assert.AreEqual(0f, near.Hop, "star 4 quaked the belly");
        }

        // The cheat's top-star item comes the way a merge's does: into the belly, up in the showcase, then down with a stomp.
        [Test]
        public void CheatTopStarEvolvesThroughTheShowcase()
        {
            var other = Put("fang", 5, 3);
            var it = _run.CheatTopStar();
            Assert.IsNotNull(it);
            Assert.AreEqual(_data.Rules.Star.Max, it.Star);
            Assert.IsTrue(it.InBag, "it is not in the belly");
            Assert.AreSame(it, _run.Showcase, "no showcase");
            Assert.IsNull(_run.CheatTopStar(), "a second one came under the showcase");
            _run.CloseShowcase();
            _run.Tick(ItemInstance.EvolveFlyTime + 0.02f);
            Assert.Greater(it.Stomp, 0f, "it did not stomp");
            Assert.Greater(other.Hop, 0f, "the belly did not quake");
        }

        // The bounce: still through HopDelay, then a hop up and back down, then a lower one, then still.
        [Test]
        public void BounceHopsTwiceAndLands()
        {
            var it = _run.MakeItem("dagger", 1);
            float total = ItemInstance.HopDelay + ItemInstance.HopTime;
            float peak = 0f, second = 0f;
            // 0: waiting / going up, 1: the first hop is up, 2: it landed once.
            int stage = 0;
            const int steps = 2000;
            for (int i = 0; i <= steps; i++)
            {
                it.Hop = total * (1f - i / (float)steps);
                float h = it.HopLift;
                Assert.GreaterOrEqual(h, 0f);
                Assert.LessOrEqual(h, 1f + 1e-4f);
                if (it.Hop > ItemInstance.HopTime) Assert.AreEqual(0f, h, "it moved before HopDelay was up");
                if (stage == 0 && h > 0.5f) stage = 1;
                if (stage == 1 && h < 0.05f) stage = 2;
                if (stage < 2) peak = System.Math.Max(peak, h);
                else second = System.Math.Max(second, h);
            }
            Assert.AreEqual(2, stage, "it never landed between the hops");
            Assert.AreEqual(1f, peak, 0.02f);
            Assert.Greater(second, 0.2f);
            Assert.Less(second, peak);
            it.Hop = 0f;
            Assert.AreEqual(0f, it.HopLift);
        }

        // ---- the stats bar while an item is dragged (BellyLanding + RunManager.BellyStatsIf) ----
        // The buffs worked out, as a tick does, then the bar's numbers.
        private void Settled(out float attack, out float armor)
        {
            _run.Bag.Recompute(_run.Mut(MutationId.Greed));
            _run.BellyStats(out attack, out armor, out _);
        }

        // What the bar reads for the held item let go now (MimicStatsView): true when the drop lands in the belly.
        private bool Preview(out float attack, out float armor)
        {
            if (_g.BellyLanding(out var drop) && _run.BellyStatsIf(_g.Item, drop, out attack, out armor, out _)) return true;
            _run.BellyStats(out attack, out armor, out _);
            return false;
        }

        [Test]
        public void TrayItemCountsOnlyOnceOverTheBelly()
        {
            var dagger = Put("dagger", 0, 1);
            Stow("coin", 0, 0);
            Settled(out float before, out _);
            DragTo(TrayX(0), TrayY(0), TrayX(2), TrayLiftY(0));
            Assert.IsFalse(Preview(out float attack, out _), "a tray item over the tray lands in the belly");
            Assert.AreEqual(before, attack, 1e-4f);
            _g.Move(CellX(1), LiftY(1), Pointer);
            Assert.AreEqual(DropZone.Bag, _g.Zone);
            Assert.IsTrue(Preview(out attack, out _));
            Assert.Greater(attack, before, "the coin next to the dagger should raise the attack");
            // The belly is left as it was.
            Assert.AreEqual(1, _run.Bag.Items.Count);
            Assert.IsNull(_run.Bag.At(1, 1));
            Assert.AreEqual(1f, dagger.DmgMul, 1e-4f, "the preview left the coin's buff on the dagger");
            Assert.IsFalse(_run.Bag.Dirty);
            Release();
            Settled(out float after, out _);
            Assert.AreEqual(attack, after, 1e-4f, "the drop did not give what the bar showed");
        }

        [Test]
        public void BellyItemStopsCountingOffTheBelly()
        {
            Put("shield", 2, 1);
            Settled(out _, out float before);
            Assert.Greater(before, 0f);
            float cs = _g.Frame.Cell;
            // Lifted and held over its own cells (the 2x2's centre on their middle), it still counts.
            DragTo(CellX(2), CellY(1), CellX(2) + cs / 2f, CellY(1) + cs / 2f + _l.DragLift);
            Assert.IsTrue(Preview(out _, out float armor));
            Assert.AreEqual(before, armor, 1e-4f);
            _g.Move(TrayX(3), TrayLiftY(0), Pointer);
            Assert.AreEqual(DropZone.Tray, _g.Zone);
            Assert.IsTrue(_g.Valid);
            Assert.IsFalse(Preview(out _, out armor), "a belly item let go in the tray lands in the belly");
            Assert.AreEqual(0f, armor, 1e-4f);
            Release();
            Settled(out _, out float after);
            Assert.AreEqual(0f, after, 1e-4f);
        }

        [Test]
        public void BellyItemLetGoWhereItCannotGoCountsOnItsOwnCells()
        {
            Put("fang", 1, 1);
            // Stoned: no swap with it.
            Put("dagger", 3, 1).Stun = 5f;
            Settled(out float before, out _);
            DragTo(CellX(1), CellY(1), CellX(3), LiftY(1));
            Assert.IsFalse(_g.Valid);
            Assert.IsTrue(_g.BellyLanding(out var drop));
            Assert.IsTrue(drop.Lands);
            Assert.AreEqual(1, drop.Gx);
            Assert.AreEqual(1, drop.Gy);
            Assert.IsNull(drop.Into);
            Assert.IsTrue(Preview(out float attack, out _));
            Assert.AreEqual(before, attack, 1e-4f);
            _g.Cancel();
        }

        [Test]
        public void MergeOnTheBellyReadsTheNextStar()
        {
            var inBag = Put("dagger", 1, 1);
            Stow("dagger", 0, 0);
            Settled(out float before, out _);
            DragTo(TrayX(0), TrayY(0), CellX(1), LiftY(1));
            Assert.AreSame(inBag, _g.Merge);
            Assert.IsTrue(Preview(out float attack, out _));
            Assert.Greater(attack, before);
            Assert.AreEqual(1, inBag.Star, "the preview left the merge's star");
            Release();
            Assert.AreEqual(2, inBag.Star);
            Settled(out float after, out _);
            Assert.AreEqual(attack, after, 1e-4f, "the merge did not give what the bar showed");
        }

        // What the info card reads for the held item let go now (BellyView.DrawInfo): the buffs it gets where it lands.
        private bool HeldBuffs(out float dmg, out float spd)
        {
            dmg = spd = 1f;
            return _g.BellyLanding(out var drop) && _run.HeldBuffsIf(_g.Item, drop, out dmg, out spd);
        }

        // Lifted out of the belly an item has no buff; its card shows the one it gets where it would land, none off the
        // belly, and the preview leaves it with none (the user's report, 2026-11-13: dragged out, it still read "Buff").
        [Test]
        public void HeldItemShowsTheBuffsWhereItLands()
        {
            Put("coin", 0, 0);
            var dagger = Put("dagger", 1, 0);
            Settled(out float before, out _);
            float buffed = dagger.DmgMul;
            Assert.Greater(buffed, 1f);
            DragTo(CellX(1), CellY(0), CellX(1), LiftY(0));
            Assert.AreEqual(1f, dagger.DmgMul, 1e-4f, "lifted, the dagger kept the coin's buff");
            Assert.IsTrue(HeldBuffs(out float dmg, out _));
            Assert.AreEqual(buffed, dmg, 1e-4f, "back on its cells, the coin should buff it as before");
            _g.Move(CellX(4), LiftY(2), Pointer);
            Assert.AreEqual(DropZone.Bag, _g.Zone);
            Assert.IsTrue(HeldBuffs(out dmg, out _));
            Assert.AreEqual(1f, dmg, 1e-4f, "away from the coin nothing buffs it");
            Assert.IsTrue(Preview(out float attack, out _));
            Assert.Less(attack, before, "away from the coin the dagger should hit softer");
            Assert.AreEqual(1f, dagger.DmgMul, 1e-4f, "the preview left a buff on the held dagger");
            _g.Move(TrayX(3), TrayLiftY(0), Pointer);
            Assert.AreEqual(DropZone.Tray, _g.Zone);
            Assert.IsFalse(HeldBuffs(out dmg, out _));
            Assert.AreEqual(1f, dmg, 1e-4f, "over the tray the card should show no buff");
            Release();
            Assert.IsTrue(dagger.InTray);
            Assert.AreEqual(1f, dagger.DmgMul, 1e-4f, "in the tray the dagger kept the coin's buff");
        }

        [Test]
        public void MergeShowsTheTwinsBuffs()
        {
            Put("coin", 0, 0);
            var twin = Put("dagger", 1, 0);
            Stow("dagger", 0, 0);
            Settled(out _, out _);
            DragTo(TrayX(0), TrayY(0), CellX(1), LiftY(0));
            Assert.AreSame(twin, _g.Merge);
            Assert.IsTrue(HeldBuffs(out float dmg, out _));
            Assert.Greater(dmg, 1f, "merged next to the coin, the dagger should show its buff");
            Assert.AreEqual(1, twin.Star, "the preview left the merge's star");
            _g.Cancel();
        }

        [Test]
        public void SwapIntoTheBellyReadsTheHeldStar()
        {
            var low = Put("dagger", 1, 1);
            var high = Stow("dagger", 0, 0, 3);
            Settled(out float before, out _);
            DragTo(TrayX(0), TrayY(0), CellX(1), LiftY(1));
            Assert.AreSame(low, _g.Swap);
            Assert.IsTrue(Preview(out float attack, out _));
            Assert.Greater(attack, before);
            Assert.AreEqual(1, low.Star, "the preview left the held item's star on the copy");
            Assert.IsFalse(_run.Bag.Dirty);
            Release();
            Assert.IsTrue(high.InBag);
            Settled(out float after, out _);
            Assert.AreEqual(attack, after, 1e-4f, "the swap did not give what the bar showed");
        }

        // A belly item swapped with a lower tray copy leaves the copy on its own cells: the belly reads the copy's star.
        [Test]
        public void SwapOutOfTheBellyReadsTheCopysStar()
        {
            Put("coin", 0, 1);
            var high = Put("dagger", 1, 1, 3);
            Stow("dagger", 0, 0);
            Settled(out float before, out _);
            DragTo(CellX(1), CellY(1), TrayX(0), TrayLiftY(0));
            Assert.AreEqual(DropZone.Tray, _g.Zone);
            Assert.IsNotNull(_g.Swap);
            Assert.IsTrue(Preview(out float attack, out _));
            Assert.Less(attack, before);
            Assert.AreEqual(3, high.Star, "the preview left the copy's star on the held item");
            Assert.IsFalse(high.InBag, "the preview left the held item in the belly");
            Release();
            Assert.IsTrue(high.InTray);
            Settled(out float after, out _);
            Assert.AreEqual(attack, after, 1e-4f, "the swap did not give what the bar showed");
        }

        // Two copies in the belly trade places: each place reads the other's star.
        [Test]
        public void SwapInsideTheBellyReadsBothPlaces()
        {
            Put("coin", 0, 1);
            var high = Put("dagger", 4, 2, 3);
            var low = Put("dagger", 1, 1);
            DragTo(CellX(4), CellY(2), CellX(1), LiftY(1));
            Assert.AreSame(low, _g.Swap);
            Assert.IsTrue(Preview(out float attack, out _));
            Assert.AreEqual(1, low.Star);
            Assert.AreEqual(3, high.Star);
            Release();
            Assert.AreEqual(1, high.Gx);
            Assert.AreEqual(4, low.Gx);
            Settled(out float after, out _);
            Assert.AreEqual(attack, after, 1e-4f, "the swap did not give what the bar showed");
        }

        // A tray fang swapped onto a belly dagger next to the coin: the bar reads the fang there, the dagger gone.
        [Test]
        public void SwapWithAnotherItemReadsTheHeldItemOnItsPlace()
        {
            Put("coin", 0, 1);
            var dagger = Put("dagger", 1, 1);
            var fang = Stow("fang", 0, 0, 3);
            Settled(out float before, out _);
            DragTo(TrayX(0), TrayY(0), CellX(1), LiftY(1));
            Assert.AreSame(dagger, _g.Swap);
            Assert.IsTrue(Preview(out float attack, out _));
            Assert.AreNotEqual(before, attack, "the bar did not move");
            Assert.AreSame(dagger, _run.Bag.At(1, 1), "the preview left the dagger out");
            Assert.IsFalse(_run.Bag.Dirty);
            Release();
            Assert.AreSame(fang, _run.Bag.At(1, 1));
            Settled(out float after, out _);
            Assert.AreEqual(attack, after, 1e-4f, "the swap did not give what the bar showed");
        }

        // Inside the belly the other item moves to the held item's old cells: the preview puts it back where it lay, in
        // its place in the belly's list (its draw and buff order).
        [Test]
        public void SwapPreviewKeepsTheBellysOrder()
        {
            var bow = Put("bow", 3, 0);
            var coin = Put("coin", 0, 0);
            var dagger = Put("dagger", 1, 1);
            Put("fang", 4, 2);
            DragTo(CellX(4), CellY(2), CellX(3), LiftY(0));
            Assert.AreSame(bow, _g.Swap);
            var order = new List<ItemInstance>(_run.Bag.Items);
            Assert.IsTrue(Preview(out float attack, out _));
            CollectionAssert.AreEqual(order, _run.Bag.Items, "the preview changed the belly's order");
            Assert.AreEqual(3, bow.Gx);
            Assert.AreEqual(0, bow.Gy);
            Release();
            Assert.IsTrue(bow.InBag);
            Assert.AreEqual(4, bow.Gx, "the bow did not take the fang's old cell");
            Settled(out float after, out _);
            Assert.AreEqual(attack, after, 1e-4f, "the swap did not give what the bar showed");
            Assert.IsTrue(coin.InBag && dagger.InBag);
        }
    }
}
