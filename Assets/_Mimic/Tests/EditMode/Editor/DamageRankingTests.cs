using NUnit.Framework;

namespace Mimic.Tests
{
    // The fight panel's damage ranking (HudFightPanel) reads ItemInstance.Dealt: the damage each belly item has dealt this
    // wave, its hits (HitOpts.By) and the burn it left counted on it, from 0 at each FIGHT; a whole wave's adds up to no
    // more than the run's damage counter.
    public class DamageRankingTests
    {
        private const int Seed = 41;
        private const float Dt = 1f / 60f;

        // A run's first wave started, the start kit in the belly (it waits on the shelf until the bot puts it in).
        private static RunManager Fighting(GameData data, out GreedyBot bot)
        {
            var run = MimicTestData.NewRun(data, Seed, out _);
            run.Feedback.Enabled = false;
            bot = new GreedyBot(run);
            run.NewRun(0, false);
            bot.ManageBag();
            run.StartWave();
            return run;
        }

        [Test]
        public void AHitAndItsBurnCountOnTheItem()
        {
            var data = MimicTestData.Load();
            var run = Fighting(data, out _);
            var it = new ItemInstance(data.Item("sword"), 1, 0f);
            var e = run.Combat.Foes.Spawn("thief", 360f, 420f);
            e.Hp = e.MaxHp = 100000f;
            float dealt = run.Combat.Damage.Hit(e, 10f, new HitOpts { PierceArmor = true, By = it, HasOnHit = true, BurnDps = 5f, BurnDur = 2f });
            Assert.Greater(dealt, 0f);
            Assert.AreEqual(dealt, it.Dealt, 1e-4f, "the hit was not counted on its item");
            Assert.AreSame(it, e.BurnBy, "the burn does not know its item");
            run.Combat.Damage.Dot(e, 3f, Tint.Burn, Dt, e.BurnBy);
            Assert.AreEqual(dealt + 3f, it.Dealt, 1e-4f, "the burn was not counted on its item");
            run.Combat.Damage.Hit(e, 10f, HitOpts.Pierce(Tint.Plain));
            Assert.AreEqual(dealt + 3f, it.Dealt, 1e-4f, "a hit of no item's was counted on it");
        }

        [Test]
        public void AWaveCountsItsOwnAndAddsUpToTheRunsDamage()
        {
            var data = MimicTestData.Load();
            var run = Fighting(data, out var bot);
            Assume.That(run.Bag.Items.Count > 0, "the bot put nothing in the belly");
            for (int i = 0; i < 60 * 180 && run.Phase == RunPhase.Fight; i++)
            {
                run.Tick(Dt);
                run.Feedback.Clear();
            }
            Assume.That(run.Phase != RunPhase.Fight, "the wave did not end");
            float sum = 0f;
            foreach (var it in run.Bag.Items) sum += it.Dealt;
            Assert.Greater(sum, 0f, "no item dealt any damage in a whole wave");
            Assert.LessOrEqual(sum, run.Stats.Dmg + 1e-3f);

            for (int i = 0; i < 60 * 10 && run.Phase != RunPhase.Prep; i++)
            {
                if (run.Phase == RunPhase.Reward) bot.PickReward();
                run.Tick(Dt);
                run.Feedback.Clear();
            }
            Assume.That(run.Phase == RunPhase.Prep, "the wave did not end in a prep");
            run.StartWave();
            foreach (var it in run.Bag.Items) Assert.AreEqual(0f, it.Dealt, "FIGHT did not start the count again");
        }
    }
}
