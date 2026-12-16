using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mimic.Tests
{
    // CODE_RULES 5.1 for the belly: once warm, a frame of BellyView (full bag mid-fight, and a drag in progress between
    // waves) allocates nothing. The prefab is drawn in a preview scene, driven through its private Draw, nothing rendered.
    // Every touch is a prep phase's (2026-12-15: in a fight the items are out behind the slime and none is touched).
    public class BellyViewAllocationTests
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const float Dt = 1f / 60f;
        private const int WarmFrames = 5;
        private const int Frames = 120;
        private const int Repeats = 3;

        private Scene _scene;
        private BellyView _view;
        private Action<RunManager, float> _draw;
        private GameData _data;
        private RunManager _run;
        private BellyGestures _gestures;

        [SetUp]
        public void Build()
        {
            _data = MimicTestData.Load();
            _run = MimicTestData.NewRun(_data, 9, out _);
            _scene = EditorSceneManager.NewPreviewScene();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Mimic/Prefabs/Belly/BellyView.prefab");
            var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, _scene);
            _view = root.GetComponent<BellyView>();
            var eyeGo = new GameObject("Eye");
            SceneManager.MoveGameObjectToScene(eyeGo, _scene);
            var eye = eyeGo.AddComponent<FpvEye>();
            eye.Set(12f, 2f, 0f);
            _gestures = new BellyGestures(_run, new BellyFrame(_data.Rules));
            typeof(BellyView).GetField("_eye", Any).SetValue(_view, eye);
            typeof(BellyView).GetField("_gestures", Any).SetValue(_view, _gestures);
            _draw = (Action<RunManager, float>)Delegate.CreateDelegate(typeof(Action<RunManager, float>), _view, typeof(BellyView).GetMethod("Draw", Any));
            // Edit mode runs no Awake: call the two that set up runtime buffers.
            var items = (ItemView[])typeof(BellyView).GetField("_bagItems", Any).GetValue(_view);
            typeof(ItemView).GetMethod("Awake", Any).Invoke(items[0], null);
            var fx = typeof(BellyView).GetField("_fx", Any).GetValue(_view);
            typeof(BellyFxView).GetMethod("Awake", Any).Invoke(fx, null);
        }

        [TearDown]
        public void Close()
        {
            EditorSceneManager.ClosePreviewScene(_scene);
        }

        // A full belly in a fight: every star look, stone, plague, charge fills, a hex with its line.
        private void FullBagFight() => FullBag(true);

        // The same belly between waves, with loot on the shelf (the kit's loose items and a gem), for the touches.
        private void FullBagPrep() => FullBag(false);

        private void FullBag(bool fight)
        {
            _run.NewRun(0, false);
            foreach (var it in new System.Collections.Generic.List<ItemInstance>(_run.Bag.Items)) _run.Bag.Remove(it);
            _run.Bag.Grow(_run.Bag.Cols * _run.Bag.Rows, null);
            string[] ids = { "snowball", "froststar", "clover", "bomb", "gem", "potion" };
            int n = 0;
            for (int y = 0; y < _run.Bag.Rows; y++)
                for (int x = 0; x < _run.Bag.Cols; x++, n++)
                {
                    var it = _run.MakeItem(ids[n % ids.Length], 1 + n % 5);
                    _run.Bag.Place(it, x, y);
                    it.Charge = (n % 4) / 3f;
                    if (n % 7 == 3) it.Stun = 2.5f;
                    if (n % 11 == 5) it.Sick = 2f;
                }
            _run.Combat.Loot.Drop(_run.MakeItem("gem", 3), 360f, 250f);
            if (fight) _run.StartWave();
            Assert.AreEqual(fight ? RunPhase.Fight : RunPhase.Prep, _run.Phase);
            _run.Feedback.Clear();
        }

        // Picks up the (unpetrified) dagger at cell 1,3 and starts dragging it.
        private void LiftDagger()
        {
            var fr = _gestures.Frame;
            float x = fr.CellX(1) + fr.Cell / 2f, y = fr.CellY(3) + fr.Cell / 2f;
            Assert.AreEqual("froststar", _run.Bag.At(1, 3).Id);
            Assert.IsTrue(_gestures.Down(x, y, 0f, 1));
            _gestures.Move(x + 20f, y - 20f, 1);
            Assert.IsTrue(_gestures.Dragging, "the dagger did not lift");
        }

        private long QuietestFrames(Action perFrame)
        {
            long best = long.MaxValue;
            using (var alloc = new AllocCounter())
            {
                for (int r = 0; r < Repeats; r++)
                {
                    long before = alloc.Now;
                    for (int f = 0; f < Frames; f++) perFrame();
                    best = Math.Min(best, alloc.Now - before);
                }
            }
            return best;
        }

        [Test]
        public void FullBagFightFrameAllocatesNothing()
        {
            FullBagFight();
            for (int f = 0; f < WarmFrames; f++) _draw(_run, Dt);
            long bytes = QuietestFrames(() => _draw(_run, Dt));
            TestContext.WriteLine("full bag, fight: " + bytes + " B over " + Frames + " frames");
            Assert.AreEqual(0, bytes);
        }

        [Test]
        public void DragFrameAllocatesNothing()
        {
            FullBagPrep();
            // Free a cell next to a coin, then hold a dagger over it, wiggling the finger every frame.
            var target = _run.Bag.At(3, 2);
            _run.Bag.Remove(target);
            LiftDagger();
            var fr = _gestures.Frame;
            float tx = fr.CellX(3) + fr.Cell / 2f, ty = fr.CellY(2) + fr.Cell / 2f + _data.Rules.Layout.DragLift;
            int frame = 0;
            Action step = () =>
            {
                _gestures.Move(tx + (frame++ % 2), ty, 1);
                _draw(_run, Dt);
            };
            // Held long enough for the boost arrow (BoostView) and the merge lines to show.
            _gestures.Tick(1f);
            for (int f = 0; f < WarmFrames; f++) step();
            long bytes = QuietestFrames(step);
            Assert.AreEqual(DropZone.Bag, _gestures.Zone);
            Assert.IsTrue(BoostRenderer("_ghostArrow").enabled, "the dagger next to the coin and the gem should carry the boost arrow");
            TestContext.WriteLine("drag in the belly: " + bytes + " B over " + Frames + " frames");
            Assert.AreEqual(0, bytes);
            _gestures.Cancel();
        }

        // The dagger held over the bomb: a swap (the bomb would take the dagger's cell), every frame working out where
        // both would lie (BellyGestures.FindSwap), their cells (DragView) and the bar's preview with both moved.
        [Test]
        public void SwapDragFrameAllocatesNothing()
        {
            FullBagPrep();
            Assert.AreEqual("bomb", _run.Bag.At(3, 2).Id);
            LiftDagger();
            var fr = _gestures.Frame;
            float tx = fr.CellX(3) + fr.Cell / 2f, ty = fr.CellY(2) + fr.Cell / 2f + _data.Rules.Layout.DragLift;
            int frame = 0;
            Action step = () =>
            {
                _gestures.Move(tx + (frame++ % 2), ty, 1);
                _draw(_run, Dt);
            };
            _gestures.Tick(1f);
            for (int f = 0; f < WarmFrames; f++) step();
            long bytes = QuietestFrames(step);
            Assert.IsNotNull(_gestures.Swap, "the dagger does not swap with the bomb");
            TestContext.WriteLine("swap drag: " + bytes + " B over " + Frames + " frames");
            Assert.AreEqual(0, bytes);
            _gestures.Cancel();
        }

        // The dagger let go on the bomb: both flying to their places (held at mid-flight every frame).
        [Test]
        public void SwapFlightFrameAllocatesNothing()
        {
            FullBagPrep();
            var bomb = _run.Bag.At(3, 2);
            var dagger = _run.Bag.At(1, 3);
            LiftDagger();
            var fr = _gestures.Frame;
            _gestures.Move(fr.CellX(3) + fr.Cell / 2f, fr.CellY(2) + fr.Cell / 2f + _data.Rules.Layout.DragLift, 1);
            Assert.AreSame(bomb, _gestures.Swap);
            _gestures.Up(1, false);
            Assert.Greater(bomb.Fly, 0f);
            Action step = () =>
            {
                bomb.Fly = bomb.FlyFor / 2f;
                dagger.Fly = dagger.FlyFor / 2f;
                _draw(_run, Dt);
            };
            for (int f = 0; f < WarmFrames; f++) step();
            long bytes = QuietestFrames(step);
            TestContext.WriteLine("swap flight: " + bytes + " B over " + Frames + " frames");
            Assert.AreEqual(0, bytes);
        }

        // An evolved item up in the evolve banner (or the showcase), then on its way down from it (each held there every
        // frame).
        [TestCase(false)]
        [TestCase(true)]
        public void BannerFlightFrameAllocatesNothing(bool showcase)
        {
            FullBagFight();
            var dagger = _run.Bag.At(1, 3);
            dagger.StartFromBanner(showcase);
            Action up = () =>
            {
                dagger.BannerHold = ItemInstance.EvolveHold / 2f;
                _draw(_run, Dt);
            };
            Action down = () =>
            {
                dagger.BannerHold = 0f;
                dagger.Fly = dagger.FlyFor / 2f;
                _draw(_run, Dt);
            };
            for (int f = 0; f < WarmFrames; f++) up();
            long bytes = QuietestFrames(up);
            TestContext.WriteLine("up in the banner: " + bytes + " B over " + Frames + " frames");
            Assert.AreEqual(0, bytes);
            for (int f = 0; f < WarmFrames; f++) down();
            bytes = QuietestFrames(down);
            TestContext.WriteLine("down from the banner: " + bytes + " B over " + Frames + " frames");
            Assert.AreEqual(0, bytes);
        }

        // A hex in its last moments: the warning, its spell flying down the tele line, the stretch of line ahead of it.
        [Test]
        public void HexInFlightFrameAllocatesNothing()
        {
            FullBagFight();
            Enemy caster = null;
            SkillDef cast = null;
            foreach (var d in _data.Enemies)
                foreach (var s in d.Skills)
                    if (cast == null && !d.Boss && s.Kind == SkillKind.Cast)
                    {
                        cast = s;
                        caster = _run.Combat.Foes.Spawn(d.Id);
                    }
            Assert.IsNotNull(cast, "no foe in the data casts a hex");
            _run.Combat.Hexes.CastOnBelly(caster, cast);
            Assert.AreEqual(1, _run.Combat.HexesOnBelly.Count, "the cast put no hex on the belly");
            var h = _run.Combat.HexesOnBelly[0];
            h.T = h.Dur - HexView.ReleaseTime / 2f;
            _run.Feedback.Clear();
            for (int f = 0; f < WarmFrames; f++) _draw(_run, Dt);
            long bytes = QuietestFrames(() => _draw(_run, Dt));
            var views = (HexView[])typeof(BellyView).GetField("_hexes", Any).GetValue(_view);
            var orb = (SpriteRenderer)typeof(HexView).GetField("_orb", Any).GetValue(views[0]);
            Assert.IsTrue(orb.enabled, "the spell is not on its way");
            TestContext.WriteLine("hex in flight: " + bytes + " B over " + Frames + " frames");
            Assert.AreEqual(0, bytes);
        }

        private object Boost => typeof(BellyView).GetField("_boost", Any).GetValue(_view);
        private SpriteRenderer BoostRenderer(string field) => (SpriteRenderer)typeof(BoostView).GetField(field, Any).GetValue(Boost);
        private T[] BoostPool<T>(string field) => (T[])typeof(BoostView).GetField(field, Any).GetValue(Boost);

        private static int Shown(SpriteRenderer[] pool)
        {
            int n = 0;
            foreach (var sr in pool) if (sr.enabled) n++;
            return n;
        }

        // A coin held over a cell among active items: its zone squares, and an arrow on each of them.
        [Test]
        public void BoosterDragFrameAllocatesNothing()
        {
            FullBagPrep();
            _run.Bag.Remove(_run.Bag.At(1, 2));
            var fr = _gestures.Frame;
            float x = fr.CellX(2) + fr.Cell / 2f, y = fr.CellY(3) + fr.Cell / 2f;
            Assert.AreEqual("clover", _run.Bag.At(2, 3).Id);
            Assert.IsTrue(_gestures.Down(x, y, 0f, 1));
            _gestures.Move(x + 20f, y - 20f, 1);
            Assert.IsTrue(_gestures.Dragging, "the coin did not lift");
            _gestures.Tick(1f);
            float tx = fr.CellX(1) + fr.Cell / 2f, ty = fr.CellY(2) + fr.Cell / 2f + _data.Rules.Layout.DragLift;
            int frame = 0;
            Action step = () =>
            {
                _gestures.Move(tx + (frame++ % 2), ty, 1);
                _draw(_run, Dt);
            };
            for (int f = 0; f < WarmFrames; f++) step();
            long bytes = QuietestFrames(step);
            Assert.IsTrue(_gestures.Valid, "the coin does not fit the freed cell");
            int zone = Shown(BoostPool<SpriteRenderer>("_zoneFills")), arrows = Shown(BoostPool<SpriteRenderer>("_arrows"));
            Assert.Greater(zone, 0, "no zone squares round the coin");
            Assert.Greater(arrows, 0, "no arrow on the fang and daggers round it");
            TestContext.WriteLine("booster drag: " + bytes + " B over " + Frames + " frames (zone " + zone + ", arrows " + arrows + ")");
            Assert.AreEqual(0, bytes);
            _gestures.Cancel();
        }

        // A coin pressed on the shelf, then lifted over it: its reach round it as it shows, over the shelf, no arrow (it
        // shows nothing off the belly).
        [Test]
        public void HeldShelfBoosterShowsItsReach()
        {
            FullBagPrep();
            MimicTestData.EmptyShelf(_run);
            var coin = _run.MakeItem("clover", 1);
            _run.Combat.Loot.Drop(coin, 360f, 250f);
            var fr = _gestures.Frame;
            var spots = new ShelfSpot[BellyLayout.ShelfCapacity];
            Assert.AreEqual(1, BellyLayout.LayShelf(fr, _run.Combat.Floor, spots));
            float px = spots[0].X, py = spots[0].Y;
            Assert.IsTrue(_gestures.Down(px, py, 0f, 1));
            Assert.AreSame(coin, _gestures.Item);
            _gestures.Tick(1f);
            for (int f = 0; f < WarmFrames; f++) _draw(_run, Dt);
            long bytes = QuietestFrames(() => _draw(_run, Dt));
            var fills = BoostPool<SpriteRenderer>("_zoneFills");
            Assert.AreEqual(4, Shown(fills), "the coin's four sides");
            Assert.AreEqual(0, Shown(BoostPool<SpriteRenderer>("_arrows")));
            Assert.Less(Vector3.Distance(fills[0].transform.localPosition, LogicalFrame.ToWorld(px, py)), LogicalFrame.Units(2f * fr.Cell),
                "the squares are not round the coin on the shelf");
            Assert.Greater(fills[0].sortingOrder, SortingBand.Shelf, "the squares are under the shelf");
            Assert.Less(fills[0].sortingOrder, SortingBand.Drag, "the squares are over the held item");
            TestContext.WriteLine("booster held on the shelf: " + bytes + " B over " + Frames + " frames");
            Assert.AreEqual(0, bytes);

            _gestures.Move(px + 20f, py - 20f, 1);
            Assert.IsTrue(_gestures.Dragging, "the coin did not lift");
            _draw(_run, Dt);
            Assert.AreEqual(DropZone.Shelf, _gestures.Zone);
            Assert.AreEqual(4, Shown(fills), "no squares round the lifted coin");
            _gestures.Cancel();
        }

        // The motes, the ring and the pop-ups of a booster's boosts in flight (started outside the counted frames).
        [Test]
        public void BoostFlightFrameAllocatesNothing()
        {
            FullBagFight();
            var coin = _run.Bag.At(2, 2);
            Assert.AreEqual("clover", coin.Id);
            var view = (BoostView)Boost;
            long best = long.MaxValue;
            using (var alloc = new AllocCounter())
            {
                for (int r = 0; r < Repeats; r++)
                {
                    view.Play(_run, coin, false);
                    for (int f = 0; f < 3; f++) _draw(_run, Dt);
                    long before = alloc.Now;
                    for (int f = 0; f < 40; f++) _draw(_run, Dt);
                    best = Math.Min(best, alloc.Now - before);
                }
            }
            Assert.IsTrue(BoostPool<TMPro.TMP_Text>("_texts")[0].enabled, "the first boost's number is not up");
            TestContext.WriteLine("boost flight: " + best + " B over 40 frames");
            Assert.AreEqual(0, best);
        }

        // A booster that never attacks (a clover between a frost star and a snowball) out in a fight (2026-12-16): it
        // takes no place in the half ring, stays in the belly (gone with the board), and its picture sits as a badge on
        // each item it buffs. Then a frame with the badges on allocates nothing.
        [Test]
        public void BoosterStaysInTheBellyAndBadgesWhatItBuffs()
        {
            _run.NewRun(0, false);
            foreach (var it in new System.Collections.Generic.List<ItemInstance>(_run.Bag.Items)) _run.Bag.Remove(it);
            _run.Bag.Grow(_run.Bag.Cols * _run.Bag.Rows, null);
            var star = _run.MakeItem("froststar", 1);
            var clover = _run.MakeItem("clover", 1);
            var ball = _run.MakeItem("snowball", 1);
            _run.Bag.Place(star, 1, 1);
            _run.Bag.Place(clover, 2, 1);
            _run.Bag.Place(ball, 3, 1);
            _run.Bag.Recompute(0);
            Assert.IsTrue(clover.BuffOnly, "the clover should be a booster that never attacks");
            Assert.IsFalse(star.BuffOnly);
            Assert.Contains(clover, star.Buffs, "the clover does not buff the frost star next to it");
            _run.StartWave();
            _run.Feedback.Clear();
            // All the way out (the way out is the sim's; FightSnapshot does the same).
            typeof(BellyView).GetField("_fightT", Any).SetValue(_view, 1f);
            for (int f = 0; f < WarmFrames; f++) _draw(_run, Dt);

            var fr = _gestures.Frame;
            var views = (ItemView[])typeof(BellyView).GetField("_bagItems", Any).GetValue(_view);
            int ci = IndexOf(clover), si = IndexOf(star), bi = IndexOf(ball);
            Assert.IsFalse(views[ci].gameObject.activeSelf, "the clover should be gone with the board");
            Assert.AreEqual(fr.HeroX, clover.ShowX, 0.01f, "a thief should pull the clover out of the slime's middle");
            // Two in the ring, evenly: a quarter and three quarters of the half circle.
            Assert.Less(star.RingX, 0f);
            Assert.Greater(ball.RingX, 0f);
            Assert.AreEqual(-star.RingX, ball.RingX, 0.01f, "the two attackers are not evenly round the slime");

            var picture = ((BellyArt)typeof(ItemView).GetField("_art", Any).GetValue(views[si])).Item("clover").PictureAt(1, _data.Rules.Star.Max);
            foreach (int v in new[] { si, bi })
            {
                var icons = (SpriteRenderer[])typeof(ItemView).GetField("_buffIcons", Any).GetValue(views[v]);
                var discs = (SpriteRenderer[])typeof(ItemView).GetField("_buffDiscs", Any).GetValue(views[v]);
                Assert.IsTrue(icons[0].enabled && discs[0].enabled, "no clover badge on " + views[v].Item.Id);
                Assert.AreSame(picture, icons[0].sprite);
                Assert.IsFalse(icons[1].enabled, "one booster, one badge");
            }

            long bytes = QuietestFrames(() => _draw(_run, Dt));
            TestContext.WriteLine("fight with buff badges: " + bytes + " B over " + Frames + " frames");
            Assert.AreEqual(0, bytes);
        }

        private int IndexOf(ItemInstance it)
        {
            var items = _run.Bag.Items;
            for (int i = 0; i < items.Count; i++) if (items[i] == it) return i;
            Assert.Fail(it.Id + " is not in the belly");
            return -1;
        }

        // The dagger held over the shelf: where it would lie there worked out every frame (BellyLayout.ShelfDropAt, the
        // shelf twins it could merge into), the ghost lying bare over the pile of the kit's loose items and a gem.
        [Test]
        public void ShelfDragFrameAllocatesNothing()
        {
            FullBagPrep();
            LiftDagger();
            var fr = _gestures.Frame;
            float tx = LogicalFrame.Width / 2f;
            float ty = fr.ShelfY + fr.ShelfH / 2f + _run.Data.Rules.Layout.DragLift;
            int frame = 0;
            Action step = () =>
            {
                _gestures.Move(tx + (frame++ % 2), ty, 1);
                _draw(_run, Dt);
            };
            _gestures.Tick(1f);
            for (int f = 0; f < WarmFrames; f++) step();
            long bytes = QuietestFrames(step);
            Assert.AreEqual(DropZone.Shelf, _gestures.Zone);
            Assert.IsTrue(_gestures.Valid, "the dagger finds no place on the shelf");
            TestContext.WriteLine("drag over the shelf: " + bytes + " B over " + Frames + " frames");
            Assert.AreEqual(0, bytes);
            _gestures.Cancel();
        }
    }
}
