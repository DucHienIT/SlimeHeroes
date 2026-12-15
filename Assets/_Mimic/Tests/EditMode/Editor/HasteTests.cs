using System.Reflection;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Mimic.Tests
{
    // The Rapid Fire booster (RunManager.StartHaste; the user's call, 2026-11-26): offered once a run, in a fight, from
    // chapter Rules.Haste.FromChapter on; its ad watched, every belly item charges in Haste.CdMul of its time for
    // Haste.Time seconds of fighting. Its clock waits out of a fight, and the save keeps it.
    public class HasteTests
    {
        private const int Seed = 37;
        private const float Dt = 1f / 60f;
        private static readonly MethodInfo WaveClearMethod =
            typeof(RunManager).GetMethod("WaveClear", BindingFlags.NonPublic | BindingFlags.Instance);

        private GameData _data;

        [OneTimeSetUp]
        public void Load() => _data = MimicTestData.Load();

        private RunManager Fighting(int chapter, out UIManager meta)
        {
            var run = MimicTestData.NewRun(_data, Seed, out meta);
            run.Feedback.Enabled = false;
            run.NewRun(chapter, false);
            Assert.IsFalse(run.HasteOffered, "offered in prep");
            run.StartWave();
            Assert.AreEqual(RunPhase.Fight, run.Phase);
            return run;
        }

        private static void Steps(RunManager run, int n)
        {
            for (int i = 0; i < n; i++) run.Tick(Dt);
        }

        private static ItemInstance AnActiveItem(RunManager run)
        {
            foreach (var it in run.Bag.Items) if (it.IsActive) return it;
            Assert.Fail("no item that charges in the belly");
            return null;
        }

        private int FirstChapter => _data.Rules.Haste.FromChapter - 1;

        [Test]
        public void TheRulesTurnItOn()
        {
            var h = _data.Rules.Haste;
            Assert.AreEqual(2, h.FromChapter, "from chapter 2 on");
            Assert.AreEqual(0.5f, h.CdMul, 1e-6f, "cooldown -50%");
            Assert.AreEqual(60f, h.Time, 1e-6f, "for a minute");
        }

        [Test]
        public void ChaptersBeforeItOfferNone()
        {
            var run = Fighting(0, out _);
            Assert.IsFalse(run.HasteOffered);
            Assert.IsFalse(run.StartHaste());
            Assert.IsFalse(run.HasteActive);
        }

        [Test]
        public void OfferedOnceAndItHalvesEveryCooldown()
        {
            var run = Fighting(FirstChapter, out _);
            Assert.IsTrue(run.HasteOffered, "not offered in a chapter 2 fight");
            var it = AnActiveItem(run);
            float before = run.Combat.Items.ItemCooldown(it);

            Assert.IsTrue(run.StartHaste());
            Assert.IsTrue(run.HasteUsed);
            Assert.IsTrue(run.HasteActive);
            Assert.AreEqual(_data.Rules.Haste.Time, run.HasteLeft, 1e-6f);
            Assert.AreEqual(before * _data.Rules.Haste.CdMul, run.Combat.Items.ItemCooldown(it), 1e-4f, "cooldown on the card");
            Assert.IsFalse(run.HasteOffered, "offered again after it was taken");
            Assert.IsFalse(run.StartHaste(), "taken twice");
        }

        [Test]
        public void ItemsChargeFasterWhileItLasts()
        {
            var run = Fighting(FirstChapter, out _);
            var it = AnActiveItem(run);
            it.Charge = 0f;
            run.Combat.Items.Tick(Dt);
            float plain = it.Charge;
            Assert.Greater(plain, 0f);

            run.StartHaste();
            it.Charge = 0f;
            run.Combat.Items.Tick(Dt);
            Assert.AreEqual(plain / _data.Rules.Haste.CdMul, it.Charge, 1e-5f, "charge a step with the booster on");
        }

        [Test]
        public void ItsClockRunsOnlyInAFightAndRunsOut()
        {
            var run = Fighting(FirstChapter, out _);
            var it = AnActiveItem(run);
            float plain = run.Combat.Items.ItemCooldown(it);
            run.StartHaste();
            float time = run.HasteLeft;
            Steps(run, 60);
            Assert.AreEqual(time - 1f, run.HasteLeft, 1e-3f, "a second of fighting");

            WaveClearMethod.Invoke(run, null);
            Assert.AreEqual(RunPhase.Reward, run.Phase);
            float left = run.HasteLeft;
            Steps(run, 120);
            Assert.AreEqual(left, run.HasteLeft, 1e-6f, "its clock ran out of a fight");
            Assert.IsTrue(run.HasteActive);
            Assert.AreEqual(plain, run.Combat.Items.ItemCooldown(it), 1e-4f, "the card out of a fight shows the item's own cooldown");

            run.PickReward(0);
            run.StartWave();
            Assert.IsFalse(run.HasteOffered);
            Assert.Greater(run.WalkT, 0.5f);
            Steps(run, 30);
            Assert.AreEqual(left, run.HasteLeft, 1e-6f, "its clock ran during the walk to the next tunnel");

            // Fight on, wave after wave, until it runs out.
            int guard = 0;
            while (run.HasteActive && guard++ < 200000)
            {
                if (run.Phase == RunPhase.Reward) run.PickReward(0);
                if (run.Phase == RunPhase.Prep) run.StartWave();
                if (run.Phase == RunPhase.Over) break;
                run.Tick(Dt);
                run.CheatHeal();
            }
            Assert.IsFalse(run.HasteActive, "it never ran out");
            Assert.AreEqual(0f, run.HasteLeft);
            Assert.AreEqual(1f, run.HasteCdMul, "the cooldowns after it ran out");
        }

        [Test]
        public void TheSaveKeepsItAndOffersNoSecond()
        {
            var run = Fighting(FirstChapter, out var meta);
            run.StartHaste();
            Assert.IsTrue(meta.Save.File.Run.HasteUsed, "not written into the save at once");
            Assert.AreEqual(run.HasteLeft, meta.Save.File.Run.HasteLeft, 1e-6f);
            Steps(run, 60);
            WaveClearMethod.Invoke(run, null);
            run.PickReward(0);
            Assert.AreEqual(RunPhase.Prep, run.Phase);
            float left = run.HasteLeft;

            string json = JsonConvert.SerializeObject(meta.Save.File, MimicTestData.SaveSettings);
            var loaded = JsonConvert.DeserializeObject<SaveFile>(json, MimicTestData.SaveSettings);
            var copy = MimicTestData.NewRun(run.Data, MimicTestData.NewMeta(loaded), Seed + 1);
            copy.Feedback.Enabled = false;
            Assert.IsTrue(copy.ResumeRun());
            Assert.IsTrue(copy.HasteUsed, "a resumed run offers the booster again");
            Assert.AreEqual(left, copy.HasteLeft, 1e-4f, "the time left");
            copy.StartWave();
            Assert.IsFalse(copy.HasteOffered);
            Assert.IsTrue(copy.HasteActive);
        }
    }
}
