using NUnit.Framework;

namespace Mimic.Tests
{
    // A foe with EnemyDef.Lifesteal (chapter 9's vampires) heals that share of the damage it deals the Mimic, never over
    // its max HP. The tests lend a warrior a lifesteal of 0.5.
    public class FoeLifestealTests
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
        public void ItsHitOnTheMimicHealsIt()
        {
            var data = MimicTestData.Load();
            var run = Fighting(data);
            var def = data.Enemy(Foe);
            float was = def.Lifesteal;
            def.Lifesteal = 0.5f;
            try
            {
                var e = run.Combat.Foes.Spawn(Foe, 360f, 420f);
                e.Hp = JsMath.Round(e.MaxHp * 0.25f);
                float hp = e.Hp, mimic = run.Hp;
                run.Combat.Damage.HurtMimic(20f, e);
                float dealt = mimic - run.Hp;
                Assert.Greater(dealt, 0f, "the Mimic took no damage");
                Assert.AreEqual(hp + JsMath.Round(dealt * 0.5f), e.Hp, 0.01f);
            }
            finally { def.Lifesteal = was; }
        }

        [Test]
        public void ItNeverHealsOverItsMaxHp()
        {
            var data = MimicTestData.Load();
            var run = Fighting(data);
            var def = data.Enemy(Foe);
            float was = def.Lifesteal;
            def.Lifesteal = 0.5f;
            try
            {
                var e = run.Combat.Foes.Spawn(Foe, 360f, 420f);
                run.Combat.Damage.HurtMimic(20f, e);
                Assert.AreEqual(e.MaxHp, e.Hp);
            }
            finally { def.Lifesteal = was; }
        }

        [Test]
        public void AFoeWithoutItDoesNotHeal()
        {
            var data = MimicTestData.Load();
            var run = Fighting(data);
            Assert.AreEqual(0f, data.Enemy(Foe).Lifesteal, "the test needs a foe without lifesteal");
            var e = run.Combat.Foes.Spawn(Foe, 360f, 420f);
            e.Hp = JsMath.Round(e.MaxHp * 0.25f);
            float hp = e.Hp;
            run.Combat.Damage.HurtMimic(20f, e);
            Assert.AreEqual(hp, e.Hp);
        }

        [Test]
        public void TheEncyclopediaSaysItDrinksBlood()
        {
            var data = MimicTestData.Load();
            var def = data.Enemy(Foe);
            float was = def.Lifesteal;
            def.Lifesteal = 0.5f;
            try
            {
                var lines = new System.Collections.Generic.List<string>();
                FoeNotes.Traits(data, def, lines);
                Assert.Contains("Drinks your blood: heals 50% of the damage it deals you", lines);
            }
            finally { def.Lifesteal = was; }
        }
    }
}
