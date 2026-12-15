using System;
using NUnit.Framework;

namespace Mimic.Tests
{
    // AFK rewards (AfkManager) on in-memory saves and a test clock: shut until chapter AfterChapter is beaten, then the pile
    // grows from the clock's start up to the cap, Claim pays it and starts a new one; Quick Patrol pays QuickMinutes of it
    // at once, QuickPerDay times a UTC day, and leaves the pile alone.
    public class AfkTests
    {
        private static readonly DateTime T0 = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);

        private DateTime _now;
        private UIManager _meta;

        private static AfkRules R => MimicTestData.Load().Rules.Afk;

        [SetUp]
        public void SetUp()
        {
            _now = T0;
            _meta = MimicTestData.NewMeta();
            _meta.Afk.Clock = () => _now;
        }

        [TearDown]
        public void TearDown() => MimicTestData.CloseRigs();

        // Every chapter up to the gate won on Normal, as a player gets there.
        private void OpenGate()
        {
            var gate = _meta.Afk.Gate;
            if (gate == null) { Assert.AreEqual(0, _meta.Afk.Minutes); return; }
            var data = MimicTestData.Load();
            for (int i = 0; i <= data.ChapterIndex(gate.Id); i++)
                _meta.Chapters.SetBest(data.Chapters[i], false, data.Chapters[i].Waves.Count, 1);
            // the menu asks as it redraws: the clock starts at T0
            Assert.AreEqual(0, _meta.Afk.Minutes);
        }

        // The unlock table (2026-12-04): AFK rewards after beating chapter 3. The chapter after it open (clearing wave 5 of
        // chapter 3) is not enough, nor a loss.
        [Test]
        public void ShutUntilItsChapterIsBeaten()
        {
            Assert.AreEqual(3, R.AfterChapter, "after chapter 3");
            var gate = _meta.Afk.Gate;
            Assert.IsNotNull(gate);
            var data = MimicTestData.Load();
            Assert.AreEqual(2, data.ChapterIndex(gate.Id), "the gate is chapter 3");
            _now = T0.AddHours(5);
            Assert.IsFalse(_meta.Afk.IsOpen);
            Assert.AreEqual(0, _meta.Afk.Minutes);
            Assert.AreEqual(0L, _meta.Save.Meta.AfkSince, "the clock does not start while shut");
            Assert.IsFalse(_meta.Afk.Claim());

            for (int i = 0; i < 2; i++) _meta.Chapters.SetBest(data.Chapters[i], false, data.Chapters[i].Waves.Count, 1);
            _meta.Chapters.SetBest(gate, false, data.Chapters[3].UnlockWave, 0);
            Assert.IsTrue(_meta.Chapters.Unlocked(data.Chapters[3]), "chapter 4 is open");
            Assert.IsFalse(_meta.Afk.IsOpen, "chapter 3 not won yet");

            OpenGate();
            Assert.IsTrue(_meta.Afk.IsOpen);
            Assert.AreEqual(0, _meta.Afk.Minutes, "the clock starts as it opens: nothing for the time before");
        }

        [Test]
        public void PilesUpToTheCap()
        {
            OpenGate();
            Assert.AreEqual(0, _meta.Afk.Minutes);
            _now = T0.AddMinutes(90);
            Assert.AreEqual(90, _meta.Afk.Minutes);
            Assert.Greater(_meta.Afk.Coins, 0);
            Assert.Greater(_meta.Afk.Xp, 0);
            int coins90 = _meta.Afk.Coins;

            _now = T0.AddDays(3);
            Assert.AreEqual(R.CapMinutes, _meta.Afk.Minutes);
            Assert.IsTrue(_meta.Afk.Full);
            Assert.AreEqual(R.CapMinutes / R.ItemMinutes, _meta.Afk.Items.Count);
            Assert.Greater(_meta.Afk.Coins, coins90);
        }

        [Test]
        public void ItemsStayTheSameUntilClaimed()
        {
            OpenGate();
            _now = T0.AddMinutes(R.ItemMinutes * 2);
            var first = string.Join(",", _meta.Afk.Items);
            Assert.AreEqual(2, _meta.Afk.Items.Count);

            var again = MimicTestData.NewMeta(_meta.Save.File);
            again.Afk.Clock = () => _now;
            Assert.AreEqual(first, string.Join(",", again.Afk.Items), "a relaunch shows the same items");

            _now = T0.AddMinutes(R.ItemMinutes * 3);
            Assert.AreEqual(first, string.Join(",", _meta.Afk.Items).Substring(0, first.Length), "a longer pile keeps the first ones");
        }

        [Test]
        public void ClaimPaysAndStartsANewPile()
        {
            OpenGate();
            _now = T0.AddMinutes(R.ItemMinutes);
            int coins = _meta.Afk.Coins, xp = _meta.Afk.Xp, bag = _meta.Equipment.Service.Bag.Count;
            int wallet = _meta.Coins.Coins;
            int level = _meta.Account.Level, xpBefore = _meta.Account.Xp;
            Assert.IsTrue(_meta.Afk.Claim());
            Assert.GreaterOrEqual(_meta.Coins.Coins, wallet + coins, "the coins (and any level's coins) are paid");
            Assert.IsTrue(_meta.Account.Level > level || _meta.Account.Xp == xpBefore + xp, "the XP is paid");
            Assert.AreEqual(bag + 1, _meta.Equipment.Service.Bag.Count, "the item goes into the bag");
            Assert.AreEqual(0, _meta.Afk.Minutes, "a new pile starts");
            Assert.AreEqual(0, _meta.Afk.Items.Count);
            Assert.IsFalse(_meta.Afk.Claim(), "nothing to take right after");
        }

        // One blueprint every BlueprintMinutes, stacked by slot type; the same ones until claimed; the claim gives
        // them once, and the next pile starts empty.
        [Test]
        public void BlueprintsPileUpAndAreGivenOnce()
        {
            Assert.Greater(R.BlueprintMinutes, 0, "the pile has blueprints");
            OpenGate();
            _now = T0.AddDays(3);
            Assert.AreEqual(R.CapMinutes / R.BlueprintMinutes, Total(_meta.Afk.Blueprints), "the cap's blueprints");

            _now = T0.AddMinutes(R.BlueprintMinutes * 5);
            var first = Describe(_meta.Afk.Blueprints);
            Assert.AreEqual(5, Total(_meta.Afk.Blueprints));
            var again = MimicTestData.NewMeta(_meta.Save.File);
            again.Afk.Clock = () => _now;
            Assert.AreEqual(first, Describe(again.Afk.Blueprints), "a relaunch shows the same blueprints");

            var stacks = new System.Collections.Generic.List<BlueprintGain>(_meta.Afk.Blueprints);
            Assert.IsTrue(_meta.Afk.Claim());
            foreach (var g in stacks)
                Assert.AreEqual(g.Count, _meta.Equipment.Service.GetBlueprints(g.Type), g.Type + " given once");
            Assert.AreEqual(0, Total(_meta.Afk.Blueprints), "a new pile starts empty");
        }

        private static int Total(System.Collections.Generic.IReadOnlyList<BlueprintGain> gains)
        {
            int n = 0;
            for (int i = 0; i < gains.Count; i++) n += gains[i].Count;
            return n;
        }

        private static string Describe(System.Collections.Generic.IReadOnlyList<BlueprintGain> gains)
        {
            var parts = new System.Collections.Generic.List<string>();
            for (int i = 0; i < gains.Count; i++) parts.Add(gains[i].Type + "x" + gains[i].Count);
            return string.Join(",", parts);
        }

        [Test]
        public void ClaimWaitsForReadyMinutes()
        {
            OpenGate();
            _now = T0.AddMinutes(Math.Max(1, R.ReadyMinutes) - 1);
            Assert.IsFalse(_meta.Afk.Ready);
            Assert.IsFalse(_meta.Afk.Claim());
            _now = T0.AddMinutes(Math.Max(1, R.ReadyMinutes));
            Assert.IsTrue(_meta.Afk.Ready);
        }

        // The Figma (2026-12-14): a few a day (Rules.Afk.QuickPerDay), each paying QuickMinutes of the pile at once
        // (coins, XP, items, blueprints); the pile goes on untouched; a new UTC day gives them back.
        [Test]
        public void QuickPatrolPaysAFewTimesADay()
        {
            Assert.Greater(R.QuickPerDay, 0);
            Assert.Greater(R.QuickMinutes, 0);
            var items = new System.Collections.Generic.List<string>();
            var blueprints = new System.Collections.Generic.List<BlueprintGain>();
            Assert.AreEqual(0, _meta.Afk.QuickLeft, "none while shut");
            Assert.IsFalse(_meta.Afk.QuickPatrol(items, blueprints));

            OpenGate();
            _now = T0.AddMinutes(90);
            Assert.AreEqual(R.QuickPerDay, _meta.Afk.QuickLeft);
            int coins = _meta.Afk.QuickCoins, wallet = _meta.Coins.Coins, level = _meta.Account.Level;
            int bag = _meta.Equipment.Service.Bag.Count;
            Assert.Greater(coins, 0);
            Assert.IsTrue(_meta.Afk.QuickPatrol(items, blueprints));
            int levelCoins = (_meta.Account.Level - level) * MimicTestData.Load().Rules.Meta.LevelCoins;
            Assert.AreEqual(wallet + coins + levelCoins, _meta.Coins.Coins, "its coins are paid");
            Assert.AreEqual(_meta.Afk.QuickItems, items.Count, "its items are rolled");
            Assert.AreEqual(bag + items.Count, _meta.Equipment.Service.Bag.Count, "and go into the bag");
            Assert.AreEqual(_meta.Afk.QuickBlueprints, Total(blueprints), "its blueprints are rolled");
            Assert.AreEqual(90, _meta.Afk.Minutes, "the pile goes on");
            Assert.AreEqual(R.QuickPerDay - 1, _meta.Afk.QuickLeft);

            for (int i = 1; i < R.QuickPerDay; i++) Assert.IsTrue(_meta.Afk.QuickPatrol(items, blueprints));
            Assert.AreEqual(0, _meta.Afk.QuickLeft);
            wallet = _meta.Coins.Coins;
            Assert.IsFalse(_meta.Afk.QuickPatrol(items, blueprints), "none left today");
            Assert.AreEqual(wallet, _meta.Coins.Coins);

            var again = MimicTestData.NewMeta(_meta.Save.File);
            again.Afk.Clock = () => _now;
            Assert.AreEqual(0, again.Afk.QuickLeft, "a relaunch keeps the count");

            _now = new DateTime(T0.Year, T0.Month, T0.Day, 0, 0, 0, DateTimeKind.Utc).AddDays(1);
            Assert.AreEqual(R.QuickPerDay, _meta.Afk.QuickLeft, "a new UTC day gives them back");
        }

        // QuickMinutes of the pile: the same coins a claim of that long would pay.
        [Test]
        public void QuickPatrolPaysWhatThePileWouldIn()
        {
            OpenGate();
            _now = T0.AddMinutes(R.QuickMinutes);
            Assert.AreEqual(_meta.Afk.Coins, _meta.Afk.QuickCoins);
            Assert.AreEqual(_meta.Afk.Xp, _meta.Afk.QuickXp);
            Assert.AreEqual(_meta.Afk.Items.Count, _meta.Afk.QuickItems);
            Assert.AreEqual(Total(_meta.Afk.Blueprints), _meta.Afk.QuickBlueprints);
        }

        // The popup's patrol time ticks to the second and stops at the cap.
        [Test]
        public void ElapsedTicksBySecondsUpToTheCap()
        {
            OpenGate();
            _now = T0.AddSeconds(9);
            Assert.AreEqual(9, (int)_meta.Afk.Elapsed.TotalSeconds);
            Assert.AreEqual(0, _meta.Afk.Minutes);
            _now = T0.AddDays(2);
            Assert.AreEqual(R.CapMinutes * 60, (int)_meta.Afk.Elapsed.TotalSeconds);
        }

        [Test]
        public void AClockSetBackPaysNothing()
        {
            OpenGate();
            _now = T0.AddHours(-3);
            Assert.AreEqual(0, _meta.Afk.Minutes, "the pile restarts from the earlier time");
            _now = T0;
            Assert.AreEqual(180, _meta.Afk.Minutes, "and grows from there");
        }
    }
}
