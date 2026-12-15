using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Mimic.Tests
{
    // The free belly slots for a rewarded ad (the GD's sheet, 2026-12-08; RunManager.SlotAdOffered / TakeSlotAd): in the
    // prep of wave 3 or 7 of a run of chapter 2 on, at a chance, and always the first time a run of chapter 2 gets to its
    // wave 3. Watched, the ad opens closed cells next to the open belly; the save keeps the offer and the cells.
    public class SlotAdTests
    {
        private const int Seed = 41;
        private static readonly MethodInfo WaveClearMethod =
            typeof(RunManager).GetMethod("WaveClear", BindingFlags.NonPublic | BindingFlags.Instance);

        private GameData _data;

        [OneTimeSetUp]
        public void Load() => _data = MimicTestData.Load();

        private SlotAdRules S => _data.Rules.SlotAd;
        private int SureChapter => S.SureChapter - 1;

        private RunManager NewRun(out UIManager meta)
        {
            var run = MimicTestData.NewRun(_data, Seed, out meta);
            run.Feedback.Enabled = false;
            return run;
        }

        // Clears waves (the first card of each draft taken) up to the prep of 1-based wave `wave`.
        private static void ToPrepOf(RunManager run, int wave)
        {
            while (run.Wave + 1 < wave)
            {
                run.StartWave();
                WaveClearMethod.Invoke(run, null);
                Assert.AreEqual(RunPhase.Reward, run.Phase, "no draft after wave " + run.Wave);
                run.PickReward(0);
            }
            Assert.AreEqual(RunPhase.Prep, run.Phase);
            Assert.AreEqual(wave, run.Wave + 1);
        }

        // The rules' chance for the length of `body`, then back (the data is the shipped asset's own object).
        private void WithChance(float chance, System.Action body)
        {
            float was = S.Chance;
            S.Chance = chance;
            try { body(); }
            finally { S.Chance = was; }
        }

        // A save whose chapter 2 has been to its wave 3 already: no sure offer.
        private void Played(UIManager meta) => meta.Chapters.SetBest(_data.Chapters[SureChapter], false, S.SureWave, 0);

        [Test]
        public void TheRulesFollowTheSheet()
        {
            Assert.AreEqual(2, S.FromChapter, "from chapter 2 on");
            CollectionAssert.AreEqual(new[] { 3, 7 }, S.Waves, "waves 3 and 7");
            Assert.AreEqual(0.3f, S.Chance, 1e-6f, "30%");
            Assert.AreEqual(2, S.Cells, "2 cells");
            Assert.AreEqual(2, S.SureChapter, "always on chapter 2's first time");
            Assert.AreEqual(3, S.SureWave, "at its wave 3");
        }

        [Test]
        public void TheFirstRunOfChapterTwoToWaveThreeIsAlwaysOffered()
        {
            WithChance(0f, () =>
            {
                var run = NewRun(out _);
                run.NewRun(SureChapter, false);
                Assert.IsFalse(run.SlotAdOffered, "offered at wave 1");
                ToPrepOf(run, 2);
                Assert.IsFalse(run.SlotAdOffered, "offered at wave 2");
                ToPrepOf(run, S.SureWave);
                Assert.IsTrue(run.SlotAdOffered, "the first run of chapter 2 is not offered it at wave 3");
                ToPrepOf(run, S.SureWave + 1);
                Assert.IsFalse(run.SlotAdOffered, "offered at wave 4");
            });
        }

        [Test]
        public void ALaterRunOfChapterTwoRollsForIt()
        {
            WithChance(0f, () =>
            {
                var run = NewRun(out var meta);
                Played(meta);
                run.NewRun(SureChapter, false);
                ToPrepOf(run, S.SureWave);
                Assert.IsFalse(run.SlotAdOffered, "offered at chance 0 once chapter 2 was played to wave 3");
            });
            WithChance(1f, () =>
            {
                var run = NewRun(out var meta);
                Played(meta);
                run.NewRun(SureChapter, false);
                ToPrepOf(run, S.SureWave);
                Assert.IsTrue(run.SlotAdOffered, "not offered at chance 1");
            });
        }

        [Test]
        public void OnlyItsWavesFromChapterTwoOn()
        {
            WithChance(1f, () =>
            {
                var early = NewRun(out _);
                early.NewRun(S.FromChapter - 2, false);
                ToPrepOf(early, 3);
                Assert.IsFalse(early.SlotAdOffered, "chapter 1 offers it");

                var run = NewRun(out var meta);
                Played(meta);
                run.NewRun(S.FromChapter - 1, false);
                Assert.Greater(run.WaveCount, 7, "chapter 2 has no wave 8");
                for (int wave = 2; wave <= 8; wave++)
                {
                    ToPrepOf(run, wave);
                    if (run.Bag.ClosedCount() == 0) break;
                    Assert.AreEqual(S.Waves.Contains(wave), run.SlotAdOffered, "wave " + wave);
                }
            });
        }

        [Test]
        public void TheAdOpensClosedCellsNextToTheBelly()
        {
            var run = NewRun(out var meta);
            run.NewRun(SureChapter, false);
            ToPrepOf(run, S.SureWave);
            Assert.IsTrue(run.SlotAdOffered);
            var bag = run.Bag;
            var was = new bool[bag.Rows, bag.Cols];
            for (int y = 0; y < bag.Rows; y++) for (int x = 0; x < bag.Cols; x++) was[y, x] = bag.IsOpen(x, y);
            int closed = bag.ClosedCount();
            Assert.AreEqual(S.Cells, run.SlotAdCells);

            Assert.IsTrue(run.TakeSlotAd());
            Assert.AreEqual(closed - S.Cells, bag.ClosedCount(), "closed cells left");
            var opened = new List<Cell>();
            for (int y = 0; y < bag.Rows; y++)
                for (int x = 0; x < bag.Cols; x++)
                {
                    if (!was[y, x] && bag.IsOpen(x, y)) opened.Add(new Cell(x, y));
                    if (was[y, x]) Assert.IsTrue(bag.IsOpen(x, y), "cell " + x + "," + y + " shut");
                }
            Assert.AreEqual(S.Cells, opened.Count, "cells opened");
            foreach (var c in opened)
            {
                bool near = false;
                for (int y = 0; y < bag.Rows; y++)
                    for (int x = 0; x < bag.Cols; x++)
                        if (bag.IsOpen(x, y) && System.Math.Abs(x - c.X) + System.Math.Abs(y - c.Y) == 1
                            && (was[y, x] || opened.Exists(o => o.X == x && o.Y == y && (o.X != c.X || o.Y != c.Y))))
                            near = true;
                Assert.IsTrue(near, "cell " + c.X + "," + c.Y + " opened away from the belly");
            }

            Assert.IsFalse(run.SlotAdOffered, "still offered once taken");
            Assert.IsFalse(run.TakeSlotAd(), "taken twice");
            var save = meta.Save.File.Run;
            Assert.IsFalse(save.SlotAd, "the save still offers it");
            foreach (var c in opened) Assert.IsTrue(save.Open[c.Y * bag.Cols + c.X], "the save lost cell " + c.X + "," + c.Y);
        }

        [Test]
        public void FightEndsTheOffer()
        {
            var run = NewRun(out _);
            run.NewRun(SureChapter, false);
            ToPrepOf(run, S.SureWave);
            Assert.IsTrue(run.SlotAdOffered);
            run.StartWave();
            Assert.IsFalse(run.SlotAdOffered, "offered in the fight");
            Assert.IsFalse(run.TakeSlotAd(), "taken in the fight");
        }

        [Test]
        public void TheSaveKeepsTheOffer()
        {
            var run = NewRun(out var meta);
            run.NewRun(SureChapter, false);
            ToPrepOf(run, S.SureWave);
            Assert.IsTrue(run.SlotAdOffered);

            string json = JsonConvert.SerializeObject(meta.Save.File, MimicTestData.SaveSettings);
            var loaded = JsonConvert.DeserializeObject<SaveFile>(json, MimicTestData.SaveSettings);
            var copy = MimicTestData.NewRun(_data, MimicTestData.NewMeta(loaded), Seed + 1);
            copy.Feedback.Enabled = false;
            Assert.IsTrue(copy.ResumeRun());
            Assert.IsTrue(copy.SlotAdOffered, "the continued run lost the offer");
            Assert.IsTrue(copy.TakeSlotAd());
            Assert.AreEqual(run.Bag.ClosedCount() - S.Cells, copy.Bag.ClosedCount());
        }

        // Cells opened out of GrowOrder: Grow skips them, and Full holds once every cell is open.
        [Test]
        public void GrowAndFullAgreeWithCellsOpenedAtRandom()
        {
            var run = NewRun(out _);
            run.NewRun(SureChapter, false);
            var bag = run.Bag;
            int closed = bag.ClosedCount();
            Assert.Greater(closed, 2);
            var opened = new List<Cell>();
            bag.OpenRandom(2, new Rng(5), opened);
            Assert.AreEqual(2, opened.Count);
            Assert.AreEqual(closed - 2, bag.ClosedCount());

            opened.Clear();
            bag.Grow(closed - 2, opened);
            Assert.AreEqual(closed - 2, opened.Count, "Grow opened a cell twice or missed one");
            Assert.IsTrue(bag.Full);
            Assert.AreEqual(0, bag.ClosedCount());
            Assert.AreEqual(bag.Cols * bag.Rows, bag.OpenCount());

            opened.Clear();
            bag.OpenRandom(2, new Rng(5), opened);
            Assert.AreEqual(0, opened.Count, "opened a cell of a full belly");
        }

        [Test]
        public void NoOfferWithTheBellyFull()
        {
            WithChance(1f, () =>
            {
                var run = NewRun(out var meta);
                Played(meta);
                run.NewRun(SureChapter, false);
                run.Bag.OpenRandom(run.Bag.Cols * run.Bag.Rows, new Rng(1), null);
                Assert.IsTrue(run.Bag.Full);
                ToPrepOf(run, S.Waves[0]);
                Assert.IsFalse(run.SlotAdOffered, "offered with no closed cell");
            });
        }
    }
}
