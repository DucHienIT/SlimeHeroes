using System.Reflection;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Mimic.Tests
{
    // The draft's reroll for a rewarded ad (RunManager.AdReroll; the user's call, 2026-12-03): offered once the free
    // rerolls (the Extra Reroll talent) are spent, each deals a new set of cards. Rules.Reward.AdRerolls a run, spent in
    // any of its drafts (the GD's sheet, 2026-12-14: 3 a run, no longer 1 a draft); the run save keeps the count.
    public class AdRerollTests
    {
        private const int Seed = 41;
        private static readonly MethodInfo WaveClearMethod =
            typeof(RunManager).GetMethod("WaveClear", BindingFlags.NonPublic | BindingFlags.Instance);

        private GameData _data;

        [OneTimeSetUp]
        public void Load() => _data = MimicTestData.Load();

        private static void ClearAWave(RunManager run)
        {
            run.StartWave();
            Assert.AreEqual(RunPhase.Fight, run.Phase);
            WaveClearMethod.Invoke(run, null);
            Assert.AreEqual(RunPhase.Reward, run.Phase);
        }

        private static void AdReroll(RunManager run)
        {
            Assert.IsTrue(run.AdRerollOffered, "not offered with " + run.AdRerolls + " left");
            int dealt = run.DealCount;
            Assert.IsTrue(run.AdReroll());
            Assert.AreEqual(dealt + 1, run.DealCount, "no new set dealt");
            Assert.Greater(run.Rewards.Count, 0, "no cards");
            Assert.AreEqual(RunPhase.Reward, run.Phase);
        }

        [Test]
        public void TheRulesOfferThreeARun() => Assert.AreEqual(3, _data.Rules.Reward.AdRerolls);

        [Test]
        public void OfferedOnceTheFreeOnesAreSpentAndCountedAcrossTheRun()
        {
            int total = _data.Rules.Reward.AdRerolls;
            Assert.GreaterOrEqual(total, 2, "the test spends them over two drafts");
            var run = MimicTestData.NewRun(_data, Seed, out _);
            run.Feedback.Enabled = false;
            run.NewRun(0, false);
            Assert.AreEqual(total, run.AdRerolls, "a new run starts without all of them");
            Assert.IsFalse(run.AdRerollOffered, "offered in prep");
            Assert.IsFalse(run.AdReroll(), "rerolled in prep");

            ClearAWave(run);
            while (run.Rerolls > 0)
            {
                Assert.IsFalse(run.AdRerollOffered, "offered while free rerolls last");
                Assert.IsTrue(run.Reroll());
            }
            // all but one in the first draft
            for (int i = 0; i < total - 1; i++) AdReroll(run);
            Assert.AreEqual(1, run.AdRerolls);

            // the next draft has only the one left, not a new count
            run.PickReward(0);
            Assert.IsFalse(run.AdRerollOffered, "offered in prep");
            ClearAWave(run);
            AdReroll(run);
            Assert.AreEqual(0, run.AdRerolls);
            Assert.IsFalse(run.AdRerollOffered, "offered past the run's count");
            Assert.IsFalse(run.AdReroll(), "rerolled past the run's count");

            run.PickReward(0);
            ClearAWave(run);
            Assert.IsFalse(run.AdRerollOffered, "a later draft gave them back");
        }

        [Test]
        public void ARunContinuedGetsNoneBack()
        {
            var run = MimicTestData.NewRun(_data, Seed, out var meta);
            run.Feedback.Enabled = false;
            run.NewRun(0, false);
            ClearAWave(run);
            while (run.Rerolls > 0) run.Reroll();
            AdReroll(run);
            run.PickReward(0);
            Assert.AreEqual(RunPhase.Prep, run.Phase);
            Assert.AreEqual(1, meta.Save.File.Run.AdRerollsUsed, "the prep save left the count out");

            string json = JsonConvert.SerializeObject(meta.Save.File, MimicTestData.SaveSettings);
            var loaded = JsonConvert.DeserializeObject<SaveFile>(json, MimicTestData.SaveSettings);
            var copy = MimicTestData.NewRun(_data, MimicTestData.NewMeta(loaded), Seed + 1);
            copy.Feedback.Enabled = false;
            Assert.IsTrue(copy.ResumeRun());
            Assert.AreEqual(_data.Rules.Reward.AdRerolls - 1, copy.AdRerolls, "continuing gave a reroll back");

            // a new run starts with all of them again
            copy.NewRun(0, false);
            Assert.AreEqual(_data.Rules.Reward.AdRerolls, copy.AdRerolls);
        }
    }
}
