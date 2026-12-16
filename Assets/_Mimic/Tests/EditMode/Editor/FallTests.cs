using System.Reflection;
using NUnit.Framework;

namespace Mimic.Tests
{
    // The Mimic's fall (RunManager.Fall): its HP at 0 with no Phoenix Tear left ends the run at once, lost, and
    // drops the run's save. There is no revive offer (the ads went on 2026-12-15).
    public class FallTests
    {
        private const int Seed = 91;
        private static readonly MethodInfo FallMethod =
            typeof(RunManager).GetMethod("Fall", BindingFlags.NonPublic | BindingFlags.Instance);

        [Test]
        public void TheFirstFallEndsTheRun()
        {
            var data = MimicTestData.Load();
            var run = MimicTestData.NewRun(data, Seed, out var meta);
            run.Feedback.Enabled = false;
            run.NewRun(0, false);
            run.StartWave();
            Assert.AreEqual(RunPhase.Fight, run.Phase);

            FallMethod.Invoke(run, null);
            Assert.AreEqual(RunPhase.Over, run.Phase);
            Assert.IsFalse(run.Win);
            Assert.AreEqual(0f, run.Hp);
            Assert.IsFalse(run.StandsStill, "nothing waits on the player");
            Assert.IsNull(meta.Save.File.Run, "the lost run is still saved");
        }
    }
}
