using System.Reflection;
using NUnit.Framework;

namespace Mimic.Tests
{
    // A Resource item makes coins after each wave cleared while it lies in the belly (the GD's sheet, 2026-11-19: the Coin
    // Pouch makes 1 / 2 / 4 / 8 by star, doubled each star). They are paid as the draft is taken, or with the win after
    // the last wave; the tray's make none.
    public class ResourceItemTests
    {
        private const int Seed = 5;
        private const string Pouch = "pouch";

        private GameData _data;
        private RunManager _run;
        private UIManager _meta;

        [OneTimeSetUp]
        public void Load() => _data = MimicTestData.Load();

        [SetUp]
        public void Fresh()
        {
            _run = MimicTestData.NewRun(_data, Seed, out _meta);
            _run.Feedback.Enabled = false;
            _run.NewRun(0, false);
        }

        private void WaveClear() =>
            typeof(RunManager).GetMethod("WaveClear", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_run, null);

        private int PaidEvents(out int coins)
        {
            int n = 0;
            coins = 0;
            for (int i = 0; i < _run.Feedback.Count; i++)
            {
                if (_run.Feedback[i].Kind != FxKind.Paid) continue;
                n++;
                coins += (int)_run.Feedback[i].Value;
            }
            return n;
        }

        [Test]
        public void PouchIsAResourceWhoseCoinsDoubleEachStar()
        {
            var d = _data.Item(Pouch);
            Assert.IsNotNull(d, "no Coin Pouch in Items.asset");
            Assert.AreEqual(ItemTags.Resource, d.Type, "the Coin Pouch's first tag");
            int[] want = { 1, 2, 4, 8, 16 };
            for (int s = 1; s <= _data.Rules.Star.Max; s++)
                Assert.AreEqual(want[s - 1], JsMath.Round(d.At(ItemStat.Coins, s, _data.Rules)), "coins at star " + s);
            foreach (var it in _data.Items)
                if (it.Id != Pouch) Assert.AreEqual(0f, it.Coins, it.Id + " makes coins");
        }

        [Test]
        public void BellyPouchesPayWithTheDraft()
        {
            _run.StartWave();
            MimicTestData.EmptyTray(_run);
            var belly = _run.MakeItem(Pouch, 3);
            Assert.IsTrue(_run.AutoPlace(belly), "no room for the pouch in the belly");
            Assert.IsTrue(_run.AddToTray(_run.MakeItem(Pouch, 1)), "no room for the pouch in the tray");
            WaveClear();
            Assert.AreEqual(RunPhase.Reward, _run.Phase);
            int wallet = _meta.Coins.Coins, earned = _run.Earned.Coins;
            _run.Feedback.Enabled = true;
            _run.PickReward(0);
            Assert.AreEqual(RunPhase.Prep, _run.Phase);
            Assert.AreEqual(wallet + 4, _meta.Coins.Coins, "the wallet did not get the star-3 pouch's 4 coins (or the tray's paid)");
            Assert.AreEqual(earned + 4, _run.Earned.Coins, "the run did not earn the pouch's coins");
            Assert.AreEqual(1, PaidEvents(out int coins), "one Paid event per belly pouch");
            Assert.AreEqual(4, coins);
        }

        [Test]
        public void LastWavePaysWithTheWin()
        {
            _run.CheatJumpToWave(_run.WaveCount - 1);
            _run.StartWave();
            Assert.IsTrue(_run.AutoPlace(_run.MakeItem(Pouch, 4)), "no room for the pouch in the belly");
            int earned = _run.Earned.Coins;
            var ch = _run.Chapter;
            int reward = _meta.Chapters.WaveReward(ch, false, _run.WaveCount, ch.Waves[_run.WaveCount - 1].IsBoss, _run.Talents).Coins
                + _meta.Chapters.WinReward(ch, false, _run.Talents).Coins;
            WaveClear();
            Assert.AreEqual(RunPhase.Over, _run.Phase);
            Assert.IsTrue(_run.Win);
            Assert.AreEqual(earned + reward + 8, _run.Earned.Coins, "the last wave's 8 coins from a star-4 pouch");
        }
    }
}
