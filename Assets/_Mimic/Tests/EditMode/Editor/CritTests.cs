using System.Reflection;
using NUnit.Framework;

namespace Mimic.Tests
{
    // Crit for every weapon (the GD's sheet, 2026-12-07): an item hit has no crit chance of its own and a crit deals x2;
    // Lucky Hits (critrate) and Brutal Crits (critdmg) give the crit, and Brutal Crits is not offered while nothing can
    // crit.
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
        public void TheMutationsGiveTheCrit()
        {
            var run = NewRun();
            var v = _data.Rules.MutVal;
            SetMutationMethod.Invoke(run, new object[] { "critrate", 2 });
            SetMutationMethod.Invoke(run, new object[] { "critdmg", 3 });
            Assert.AreEqual(2 * v.CritRate, run.CritChance, 1e-5f);
            Assert.AreEqual(2f + 3 * v.CritDmg, run.CritMul, 1e-5f);
        }

        [Test]
        public void BrutalCritsWaitsForSomeCritChance()
        {
            var run = NewRun();
            // No Lucky Clover in the belly either (the start kit may have one): it gives the items next to it crit chance.
            // The kit's one on the shelf gives nothing.
            foreach (var it in new System.Collections.Generic.List<ItemInstance>(run.Bag.Items))
                if (it.Def.Passive.Stat == StatKind.Crit) run.Bag.Remove(it);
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
