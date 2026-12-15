using System.Reflection;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Mimic.Tests
{
    // The revive offer (RunManager.Fall / Revive / DeclineRevive): the first fall of a run waits on the player, a
    // second one ends the run, and the save remembers that the offer was made.
    public class ReviveTests
    {
        private const int Seed = 91;
        private const BindingFlags Internal = BindingFlags.NonPublic | BindingFlags.Instance;
        private static readonly MethodInfo FallMethod = typeof(RunManager).GetMethod("Fall", Internal);
        private static readonly MethodInfo WaveClearMethod = typeof(RunManager).GetMethod("WaveClear", Internal);

        private static RunManager Fighting(out UIManager meta)
        {
            var data = MimicTestData.Load();
            var run = MimicTestData.NewRun(data, Seed, out meta);
            run.Feedback.Enabled = false;
            run.NewRun(0, false);
            run.StartWave();
            Assert.AreEqual(RunPhase.Fight, run.Phase);
            return run;
        }

        private static void Fall(RunManager run) => FallMethod.Invoke(run, null);

        [Test]
        public void FirstFallOffersReviveAndTheSecondEndsTheRun()
        {
            var run = Fighting(out _);
            int fell = 0, revived = 0;
            run.Fell += () => fell++;
            run.Revived += () => revived++;

            Fall(run);
            Assert.IsTrue(run.ReviveOpen, "no offer on the first fall");
            Assert.AreEqual(RunPhase.Fight, run.Phase);
            Assert.AreEqual(1, fell);
            Fall(run);
            Assert.AreEqual(1, fell, "a fall while the offer is up opened it again");

            run.Revive();
            Assert.IsFalse(run.ReviveOpen);
            Assert.AreEqual(RunPhase.Fight, run.Phase);
            Assert.AreEqual(1, revived);
            Assert.AreEqual(System.Math.Max(1f, JsMath.Round(run.MaxHp * run.Data.Rules.Combat.ReviveHp)), run.Hp, "hp after the revive");

            Fall(run);
            Assert.IsFalse(run.ReviveOpen, "a second offer in the same run");
            Assert.AreEqual(RunPhase.Over, run.Phase);
            Assert.IsFalse(run.Win);
            Assert.AreEqual(1, fell, "the second fall sent a soft fail");
        }

        [Test]
        public void DecliningEndsTheRun()
        {
            var run = Fighting(out _);
            int revived = 0;
            run.Revived += () => revived++;
            Fall(run);
            run.DeclineRevive();
            Assert.IsFalse(run.ReviveOpen);
            Assert.AreEqual(RunPhase.Over, run.Phase);
            Assert.AreEqual(0, revived);
        }

        [Test]
        public void TheSaveRemembersTheOfferWasMade()
        {
            var run = Fighting(out var meta);
            Fall(run);
            run.Revive();
            WaveClearMethod.Invoke(run, null);
            Assert.AreEqual(RunPhase.Reward, run.Phase);
            run.PickReward(0);
            Assert.AreEqual(RunPhase.Prep, run.Phase);

            string json = JsonConvert.SerializeObject(meta.Save.File, MimicTestData.SaveSettings);
            var loaded = JsonConvert.DeserializeObject<SaveFile>(json, MimicTestData.SaveSettings);
            var copy = MimicTestData.NewRun(run.Data, MimicTestData.NewMeta(loaded), Seed + 1);
            copy.Feedback.Enabled = false;
            Assert.IsTrue(copy.ResumeRun());
            Assert.IsTrue(copy.ReviveUsed, "a resumed run offered the revive again");
        }
    }
}
