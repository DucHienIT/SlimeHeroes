using NUnit.Framework;

namespace Mimic.Tests
{
    // A foe with EnemyDef.Dodge (chapter 7's elves) dodges that share of item hits: no damage, a "dodge!" float. A blast
    // and the Mimic's own hits always land. The tests lend a warrior a dodge of 1 (always) so the roll cannot miss.
    public class FoeDodgeTests
    {
        private const int Seed = 33;
        private const string Foe = "warrior";

        private static RunManager Fighting(GameData data)
        {
            var run = MimicTestData.NewRun(data, Seed, out _);
            run.Feedback.Enabled = false;
            run.NewRun(0, false);
            run.StartWave();
            return run;
        }

        [Test]
        public void AnItemHitIsDodged()
        {
            var data = MimicTestData.Load();
            var run = Fighting(data);
            var def = data.Enemy(Foe);
            float dodge = def.Dodge;
            def.Dodge = 1f;
            try
            {
                var e = run.Combat.Foes.Spawn(Foe, 360f, 420f);
                float hp = e.Hp;
                float dealt = run.Combat.Damage.Hit(e, 10f, new HitOpts { Item = true });
                Assert.AreEqual(0f, dealt);
                Assert.AreEqual(hp, e.Hp, "a dodged hit took HP");
            }
            finally { def.Dodge = dodge; }
        }

        [Test]
        public void ABlastAndTheMimicsOwnHitsAreNotDodged()
        {
            var data = MimicTestData.Load();
            var run = Fighting(data);
            var def = data.Enemy(Foe);
            float dodge = def.Dodge;
            def.Dodge = 1f;
            try
            {
                var e = run.Combat.Foes.Spawn(Foe, 360f, 420f);
                float hp = e.Hp;
                run.Combat.Damage.Aoe(e.X, e.Y, 40f, 10f, default);
                Assert.Less(e.Hp, hp, "the blast was dodged");
                hp = e.Hp;
                run.Combat.Damage.Hit(e, 10f, HitOpts.Pierce(Tint.Burp));
                Assert.Less(e.Hp, hp, "the Mimic's own hit was dodged");
            }
            finally { def.Dodge = dodge; }
        }

        [Test]
        public void TheEncyclopediaSaysItDodges()
        {
            var data = MimicTestData.Load();
            var def = data.Enemy(Foe);
            float dodge = def.Dodge;
            def.Dodge = 0.15f;
            try
            {
                var lines = new System.Collections.Generic.List<string>();
                FoeNotes.Traits(data, def, lines);
                Assert.Contains("Dodges 15% of item hits (blasts always hit)", lines);
            }
            finally { def.Dodge = dodge; }
        }
    }
}
