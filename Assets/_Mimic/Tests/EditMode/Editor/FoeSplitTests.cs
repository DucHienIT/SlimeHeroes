using NUnit.Framework;

namespace Mimic.Tests
{
    // A foe with EnemyDef.SplitType / SplitN (the Bloated Toad's 2 Froglets, chapter 6) leaves its young where it fell,
    // spread across the lane like a summon's, and the wave goes on until they are dead too. The first two tests lend a
    // warrior a split (any count, a parent whose numbers are known); the last checks the toad's own.
    public class FoeSplitTests
    {
        private const int Seed = 21;
        private const string Parent = "warrior", Young = "archer";

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void AKilledSplitterLeavesItsYoungWhereItFell(int n)
        {
            var data = MimicTestData.Load();
            var run = MimicTestData.NewRun(data, Seed, out _);
            run.Feedback.Enabled = false;
            run.NewRun(0, false);
            run.StartWave();
            var def = data.Enemy(Parent);
            string type = def.SplitType;
            int count = def.SplitN;
            def.SplitType = Young;
            def.SplitN = n;
            try
            {
                var foe = run.Combat.Foes.Spawn(Parent, 360f, 420f);
                int before = run.Combat.Enemies.Count;
                run.Combat.Damage.Kill(foe);
                Assert.IsTrue(foe.Dead);
                Assert.AreEqual(before + n, run.Combat.Enemies.Count, "young spawned");
                float spread = data.Rules.Combat.SummonSpread;
                for (int i = 0; i < n; i++)
                {
                    var y = run.Combat.Enemies[before + i];
                    Assert.AreEqual(Young, y.Def.Id);
                    Assert.IsFalse(y.Dead);
                    Assert.AreEqual(foe.Y, y.Y, 0.01f, "where it fell");
                    Assert.AreEqual(foe.X + (i - (n - 1) / 2f) * spread, y.X, 0.01f, "spread like a summon");
                }
                Assert.AreEqual(RunPhase.Fight, run.Phase, "the wave ended with the young alive");
            }
            finally
            {
                def.SplitType = type;
                def.SplitN = count;
            }
        }

        // The Encyclopedia says so, and lists the young under the chapter of the foe that splits.
        [Test]
        public void TheEncyclopediaNamesTheYoung()
        {
            var data = MimicTestData.Load();
            var def = data.Enemy(Parent);
            string type = def.SplitType;
            int count = def.SplitN;
            def.SplitType = Young;
            def.SplitN = 2;
            try
            {
                var lines = new System.Collections.Generic.List<string>();
                FoeNotes.Traits(data, def, lines);
                string name = data.Enemy(Young).Name;
                Assert.Contains("When killed it splits into 2 " + name + "s", lines);
            }
            finally
            {
                def.SplitType = type;
                def.SplitN = count;
            }
        }

        // Chapter 6's Bloated Toad splits into 2 Froglets, and the Encyclopedia says so.
        [Test]
        public void TheBloatedToadSplitsIntoTwoFroglets()
        {
            var data = MimicTestData.Load();
            var toad = data.Enemy("toad");
            Assert.AreEqual("froglet", toad.SplitType);
            Assert.AreEqual(2, toad.SplitN);
            var lines = new System.Collections.Generic.List<string>();
            FoeNotes.Traits(data, toad, lines);
            Assert.Contains("When killed it splits into 2 " + data.Enemy("froglet").Name + "s", lines);
        }
    }
}
