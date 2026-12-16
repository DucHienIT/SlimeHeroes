using NUnit.Framework;

namespace Mimic.Tests
{
    // A foe that gets back up once (EnemyDef.Revive: skeletons, chapter 8's zombies) stays down when a Holy item's hit
    // finishes it (HitOpts.Holy, set from the firing item's tags), a "purified!" float instead of the revive. Any other
    // kill lets it rise as before.
    public class FoeHolyTests
    {
        private const int Seed = 33;
        private const string Foe = "skeleton";

        private static RunManager Fighting(GameData data)
        {
            var run = MimicTestData.NewRun(data, Seed, out _);
            run.Feedback.Enabled = false;
            run.NewRun(0, false);
            run.StartWave();
            return run;
        }

        [Test]
        public void AHolyHitKeepsItDown()
        {
            var data = MimicTestData.Load();
            Assert.Greater(data.Enemy(Foe).Revive, 0f, "the test needs a foe that gets back up");
            var run = Fighting(data);
            var e = run.Combat.Foes.Spawn(Foe, 360f, 420f);
            run.Combat.Damage.Hit(e, 9999f, new HitOpts { Item = true, Holy = true });
            Assert.IsTrue(e.Dead, "a Holy kill let it rise");
            Assert.IsFalse(e.Revived);
        }

        [Test]
        public void AnyOtherKillLetsItRise()
        {
            var data = MimicTestData.Load();
            var run = Fighting(data);
            var e = run.Combat.Foes.Spawn(Foe, 360f, 420f);
            run.Combat.Damage.Hit(e, 9999f, new HitOpts { Item = true });
            Assert.IsFalse(e.Dead, "a plain item kill kept it down");
            Assert.IsTrue(e.Revived);
        }

        [Test]
        public void AHolyBlastKeepsItDown()
        {
            var data = MimicTestData.Load();
            var run = Fighting(data);
            var e = run.Combat.Foes.Spawn(Foe, 360f, 420f);
            run.Combat.Damage.Aoe(e.X, e.Y, 40f, 9999f, new HitOpts { Holy = true });
            Assert.IsTrue(e.Dead, "a Healer blast let it rise");
            var f = run.Combat.Foes.Spawn(Foe, 360f, 420f);
            run.Combat.Damage.Aoe(f.X, f.Y, 40f, 9999f, default);
            Assert.IsFalse(f.Dead, "a plain blast kept it down");
        }

        [Test]
        public void TheEncyclopediaSaysHolyKeepsItDown()
        {
            var data = MimicTestData.Load();
            var lines = new System.Collections.Generic.List<string>();
            FoeNotes.Traits(data, data.Enemy(Foe), lines);
            Assert.Contains("Gets back up once with 50% HP, unless a Healer item finishes it", lines);
        }
    }
}
