using System.Reflection;
using NUnit.Framework;

namespace Mimic.Tests
{
    // Crit for every weapon (the GD's sheet, 2026-12-07): an item hit has no crit chance of its own and a crit deals x2;
    // Lucky Hits (critrate) and Brutal Crits (critdmg) add to the talents and the Equipment, and Brutal Crits is not
    // offered while nothing can crit.
    public class CritTests
    {
        private const int Seed = 7;
        private static readonly MethodInfo SetMutationMethod =
            typeof(RunManager).GetMethod("SetMutation", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly MethodInfo RollRewardMethod =
            typeof(RunManager).GetMethod("RollReward", BindingFlags.NonPublic | BindingFlags.Instance);

        private GameData _data;

        [OneTimeSetUp]
        public void Load() => _data = MimicTestData.Load();

        private RunManager NewRun()
        {
            var run = MimicTestData.NewRun(_data, Seed, out _);
            run.Feedback.Enabled = false;
            run.NewRun(0, false);
            // nothing from the meta: the run's own crit only
            run.Talents.CritRate = 0f;
            run.Talents.CritDmg = 0f;
            return run;
        }

        [Test]
        public void ACritDealsTwiceAndNoWeaponCritsOnItsOwn()
        {
            Assert.AreEqual(2f, _data.Rules.Combat.CritBase);
            var run = NewRun();
            Assert.AreEqual(0f, run.CritChance);
            Assert.AreEqual(2f, run.CritMul);
        }

        [Test]
        public void TheMutationsAddToTheTalents()
        {
            var run = NewRun();
            var v = _data.Rules.MutVal;
            run.Talents.CritRate = 0.03f;
            run.Talents.CritDmg = 0.2f;
            SetMutationMethod.Invoke(run, new object[] { "critrate", 2 });
            SetMutationMethod.Invoke(run, new object[] { "critdmg", 3 });
            Assert.AreEqual(0.03f + 2 * v.CritRate, run.CritChance, 1e-5f);
            Assert.AreEqual(2f + 0.2f + 3 * v.CritDmg, run.CritMul, 1e-5f);
        }

        [Test]
        public void BrutalCritsWaitsForSomeCritChance()
        {
            var run = NewRun();
            for (int i = 0; i < 200; i++)
            {
                RollRewardMethod.Invoke(run, null);
                foreach (var c in run.Rewards)
                    Assert.IsFalse(c.Kind == RewardKind.Mutation && c.Id == "critdmg", "Brutal Crits offered with no crit chance");
            }
            SetMutationMethod.Invoke(run, new object[] { "critrate", 1 });
            bool seen = false;
            for (int i = 0; i < 200 && !seen; i++)
            {
                RollRewardMethod.Invoke(run, null);
                foreach (var c in run.Rewards) seen |= c.Kind == RewardKind.Mutation && c.Id == "critdmg";
            }
            Assert.IsTrue(seen, "Brutal Crits never offered once Lucky Hits was taken");
        }
    }
}
