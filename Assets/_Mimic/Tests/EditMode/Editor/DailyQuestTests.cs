using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace Mimic.Tests
{
    // The daily quests (QuestManager, Data/DailyQuests.asset): a UTC day draws its quests once, progress is the counters'
    // rise since the draw, claimed points open the track's chests, and 0h UTC starts everything over.
    public class DailyQuestTests
    {
        private static readonly DateTime Noon = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

        private DateTime _now;

        private QuestManager Fresh(out UIManager meta)
        {
            meta = MimicTestData.NewMeta();
            _now = Noon;
            meta.Quests.Clock = () => _now;
            return meta.Quests;
        }

        [Test]
        public void TableIsSound()
        {
            var table = Fresh(out _).Daily;
            Assert.Greater(table.PerDay, 0);
            var stats = new HashSet<string>();
            foreach (var q in table.Quests)
            {
                Assert.IsFalse(string.IsNullOrEmpty(q.Id), "a quest without an id");
                Assert.IsNotNull(q.Icon, q.Id + " icon");
                Assert.Greater(q.Goal, 0, q.Id + " goal");
                Assert.Greater(q.Points, 0, q.Id + " points");
                Assert.GreaterOrEqual(q.Coins, 0, q.Id + " coins");
                Assert.AreNotEqual("items", q.Stat, q.Id + ": a live counter never moves within a day");
                Assert.AreNotEqual("lv", q.Stat, q.Id + ": a live counter never moves within a day");
                stats.Add(q.Stat);
            }
            Assert.GreaterOrEqual(stats.Count, table.PerDay, "fewer counters than quests a day");
            for (int i = 1; i < table.Chests.Count; i++)
                Assert.Greater(table.Chests[i].Points, table.Chests[i - 1].Points, "chests lowest first");
            foreach (var c in table.Chests)
                Assert.IsTrue(c.Coins > 0 || c.Gear || c.Blueprints > 0, c.Points + " points: an empty chest");
            // a level 1 player has quests for every slot, and the slots reach the last chest
            var need = new Dictionary<int, int>();
            int sum = 0;
            foreach (int p in table.Slots)
            {
                need[p] = need.TryGetValue(p, out int c) ? c + 1 : 1;
                sum += p;
            }
            foreach (var kv in need)
            {
                int have = 0;
                foreach (var q in table.Quests)
                    if (q.Points == kv.Key && q.MinLevel <= 1) have++;
                Assert.GreaterOrEqual(have, kv.Value, "too few " + kv.Key + "-point quests for a level 1 day");
            }
            Assert.GreaterOrEqual(sum, table.MaxPoints, "the day's points do not reach the last chest");
        }

        // The slots make every day worth the same points, whichever quests the shuffle gives.
        [Test]
        public void EveryDayAddsUpToTheSlotsPoints()
        {
            var quests = Fresh(out _);
            int want = 0;
            foreach (int p in quests.Daily.Slots) want += p;
            for (int d = 0; d < 60; d++)
            {
                _now = Noon.AddDays(d);
                int sum = 0;
                for (int i = 0; i < quests.TodayCount; i++) sum += quests.TodayAt(i).Points;
                Assert.AreEqual(want, sum, "day " + d + " is worth another total");
            }
        }

        [Test]
        public void DrawsOncePerDayOneQuestPerCounter()
        {
            var quests = Fresh(out _);
            Assert.AreEqual(quests.Daily.PerDay, quests.TodayCount);
            var ids = new List<string>();
            var stats = new HashSet<string>();
            for (int i = 0; i < quests.TodayCount; i++)
            {
                var q = quests.TodayAt(i);
                ids.Add(q.Id);
                Assert.IsTrue(stats.Add(q.Stat), "two quests on " + q.Stat);
                Assert.AreEqual(QuestState.Running, quests.StateOf(q));
                Assert.AreEqual(0, quests.Progress(q));
            }
            _now = Noon.AddHours(11);
            for (int i = 0; i < quests.TodayCount; i++) Assert.AreEqual(ids[i], quests.TodayAt(i).Id, "the same day drew again");
        }

        [Test]
        public void ProgressCountsFromTheDrawOnly()
        {
            var quests = Fresh(out var meta);
            var q = quests.TodayAt(0);
            quests.Bump(q.Stat, q.Goal - 1);
            Assert.AreEqual(q.Goal - 1, quests.Progress(q));
            Assert.AreEqual(QuestState.Running, quests.StateOf(q));
            quests.Bump(q.Stat, 5);
            Assert.AreEqual(q.Goal, quests.Progress(q), "progress stops at the goal");
            Assert.AreEqual(QuestState.Ready, quests.StateOf(q));
            Assert.AreEqual(0, quests.Points);
            int coins = meta.Coins.Coins;
            Assert.AreEqual(q.Points, quests.TryClaim(q));
            Assert.AreEqual(coins + q.Coins, meta.Coins.Coins, "the claim pays the quest's coins");
            Assert.AreEqual(QuestState.Done, quests.StateOf(q));
            Assert.AreEqual(0, quests.TryClaim(q), "claimed twice");
            Assert.AreEqual(coins + q.Coins, meta.Coins.Coins, "paid twice");
            Assert.AreEqual(q.Points, quests.Points);
        }

        // A CLAIM tap claims every ready quest, and only the ready ones: their points and their coins.
        [Test]
        public void ClaimAllTakesEveryReadyQuest()
        {
            var quests = Fresh(out var meta);
            Assert.AreEqual(0, quests.ClaimAll(out int paid), "nothing ready");
            Assert.AreEqual(0, paid);
            int want = 0, wantCoins = 0;
            for (int i = 0; i < quests.TodayCount - 1; i++)
            {
                var q = quests.TodayAt(i);
                quests.Bump(q.Stat, q.Goal);
                want += q.Points;
                wantCoins += q.Coins;
            }
            var last = quests.TodayAt(quests.TodayCount - 1);
            int coins = meta.Coins.Coins;
            Assert.AreEqual(want, quests.ClaimAll(out paid));
            Assert.AreEqual(wantCoins, paid);
            Assert.AreEqual(coins + wantCoins, meta.Coins.Coins);
            Assert.AreEqual(want, quests.Points);
            for (int i = 0; i < quests.TodayCount - 1; i++) Assert.AreEqual(QuestState.Done, quests.StateOf(quests.TodayAt(i)));
            Assert.AreEqual(QuestState.Running, quests.StateOf(last), "a running quest was claimed");
            Assert.AreEqual(0, quests.ClaimAll(out paid), "claimed twice");
            Assert.AreEqual(0, paid);
            Assert.AreEqual(coins + wantCoins, meta.Coins.Coins, "paid twice");
        }

        [Test]
        public void ChestsOpenOnPointsAndPayOnce()
        {
            var quests = Fresh(out var meta);
            var table = quests.Daily;
            Assert.AreEqual(ChestState.Locked, quests.ChestStateOf(0));
            Assert.IsFalse(quests.TryOpenChest(0, new Rng(), new DailyChestPay()), "opened while locked");
            for (int i = 0; i < quests.TodayCount; i++)
            {
                var q = quests.TodayAt(i);
                quests.Bump(q.Stat, q.Goal);
            }
            Assert.AreEqual(quests.TodayCount, quests.ReadyCount(), "every quest ready, no chest yet");
            for (int i = 0; i < quests.TodayCount; i++) quests.TryClaim(quests.TodayAt(i));
            Assert.GreaterOrEqual(quests.Points, table.MaxPoints);
            Assert.AreEqual(table.Chests.Count, quests.ReadyCount(), "every chest ready");
            int coins = meta.Coins.Coins;
            var pay = new DailyChestPay();
            Assert.IsTrue(quests.TryOpenChest(0, new Rng(), pay));
            Assert.AreEqual(table.Chests[0].Coins, pay.Coins);
            Assert.AreEqual(coins + table.Chests[0].Coins, meta.Coins.Coins);
            Assert.AreEqual(ChestState.Opened, quests.ChestStateOf(0));
            var again = new DailyChestPay();
            Assert.IsFalse(quests.TryOpenChest(0, new Rng(), again), "opened twice");
            Assert.AreEqual(0, again.Coins);
            Assert.AreEqual(coins + table.Chests[0].Coins, meta.Coins.Coins, "paid twice");
        }

        // Every chest pays what its def holds: its coins, an Equipment item of its rarity into the bag, its blueprints into
        // the store (each of a slot type at random, stacked by type).
        [Test]
        public void ChestsPayCoinsGearAndBlueprints()
        {
            var quests = Fresh(out var meta);
            var table = quests.Daily;
            var s = meta.Equipment.Service;
            for (int i = 0; i < quests.TodayCount; i++)
            {
                var q = quests.TodayAt(i);
                quests.Bump(q.Stat, q.Goal);
                quests.TryClaim(q);
            }
            int coins = meta.Coins.Coins, bag = s.Bag.Count, owned = Blueprints(meta);
            var pay = new DailyChestPay();
            Assert.IsTrue(quests.OpenAllChests(new Rng(), pay));
            int wantCoins = 0, wantGear = 0, wantBlueprints = 0;
            var rarities = new List<Imba.Equipment.TypeRarity>();
            foreach (var def in table.Chests)
            {
                wantCoins += def.Coins;
                wantBlueprints += def.Blueprints;
                if (!def.Gear) continue;
                wantGear++;
                rarities.Add(def.GearRarity);
            }
            Assert.AreEqual(wantCoins, pay.Coins);
            Assert.AreEqual(coins + wantCoins, meta.Coins.Coins);
            Assert.AreEqual(wantGear, pay.Gear.Count, "an item for every gear chest");
            Assert.AreEqual(bag + wantGear, s.Bag.Count, "the items are in the bag");
            for (int i = 0; i < pay.Gear.Count; i++)
                Assert.AreEqual(rarities[i], s.GetInfo(pay.Gear[i]).Rarity, "the item's rarity");
            int paidBlueprints = 0;
            foreach (var g in pay.Blueprints) paidBlueprints += g.Count;
            Assert.AreEqual(wantBlueprints, paidBlueprints, "the blueprints shown");
            Assert.AreEqual(owned + wantBlueprints, Blueprints(meta), "the blueprints are in the store");
        }

        private static int Blueprints(UIManager meta)
        {
            int n = 0;
            foreach (Imba.Equipment.TypeEquipment t in Enum.GetValues(typeof(Imba.Equipment.TypeEquipment)))
                n += meta.Equipment.Service.GetBlueprints(t);
            return n;
        }

        // A tap on a ready chest opens every ready one, and only the ready ones.
        [Test]
        public void OpenAllChestsTakesEveryReadyChest()
        {
            var quests = Fresh(out var meta);
            var table = quests.Daily;
            Assert.IsFalse(quests.OpenAllChests(new Rng(), new DailyChestPay()), "nothing ready");
            // claim quests until all but the last chest are ready
            int beforeLast = table.Chests[table.Chests.Count - 2].Points;
            for (int i = 0; i < quests.TodayCount && quests.Points < beforeLast; i++)
            {
                var q = quests.TodayAt(i);
                quests.Bump(q.Stat, q.Goal);
                quests.TryClaim(q);
            }
            Assume.That(quests.Points < table.MaxPoints, "one claim filled the whole track");
            int want = 0, wantGear = 0;
            for (int i = 0; i < table.Chests.Count - 1; i++)
            {
                want += table.Chests[i].Coins;
                if (table.Chests[i].Gear) wantGear++;
            }
            int coins = meta.Coins.Coins;
            var pay = new DailyChestPay();
            Assert.IsTrue(quests.OpenAllChests(new Rng(), pay));
            Assert.AreEqual(want, pay.Coins);
            Assert.AreEqual(wantGear, pay.Gear.Count, "a locked chest's item was given");
            Assert.AreEqual(coins + want, meta.Coins.Coins);
            for (int i = 0; i < table.Chests.Count - 1; i++) Assert.AreEqual(ChestState.Opened, quests.ChestStateOf(i));
            Assert.AreEqual(ChestState.Locked, quests.ChestStateOf(table.Chests.Count - 1), "a locked chest was opened");
            var again = new DailyChestPay();
            Assert.IsFalse(quests.OpenAllChests(new Rng(), again), "opened twice");
            Assert.AreEqual(0, again.Coins);
            Assert.AreEqual(0, again.Gear.Count);
        }

        [Test]
        public void MidnightUtcStartsOver()
        {
            var quests = Fresh(out _);
            var q = quests.TodayAt(0);
            quests.Bump(q.Stat, q.Goal);
            quests.TryClaim(q);
            Assert.AreEqual(TimeSpan.FromHours(12), quests.UntilReset);
            _now = new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc);
            Assert.AreEqual(TimeSpan.FromDays(1), quests.UntilReset);
            Assert.AreEqual(0, quests.Points, "yesterday's points carried over");
            for (int i = 0; i < quests.TodayCount; i++)
            {
                var t = quests.TodayAt(i);
                Assert.AreEqual(0, quests.Progress(t), t.Id + ": yesterday's progress carried over");
                Assert.AreEqual(QuestState.Running, quests.StateOf(t));
            }
            Assert.AreEqual(ChestState.Locked, quests.ChestStateOf(0));
        }

        // Every quest reads a counter something bumps (a typo would leave a quest at 0 forever).
        [Test]
        public void EveryQuestReadsABumpedCounter()
        {
            var bumped = new HashSet<string>
            { "kills", "waves", "merges", "evolves", "spits", "eaten", "bosses", "wins", "runs", "coins", "picks", "turns", "stored",
              "upgrades", "gearMerges" };
            foreach (var q in Fresh(out _).Daily.Quests) Assert.IsTrue(bumped.Contains(q.Stat), q.Id + " reads " + q.Stat);
        }

        // The rig runs no OnEnable (edit mode): this is the subscription to the Equipment a scene gets from it.
        private static void Listen(QuestManager quests) =>
            typeof(QuestManager).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(quests, null);

        // Three merged Equipment items count for "Merge equipment 1 time" (2026-12-12; EquipmentManager.Merged), and the
        // run's item merges ("merges") stay apart from them.
        [Test]
        public void EquipmentMergesCount()
        {
            const string Common = "100002";
            var meta = MimicTestData.NewMeta();
            Listen(meta.Quests);
            var s = meta.Equipment.Service;
            int before = meta.Quests.Stat("gearMerges"), items = meta.Quests.Stat("merges");
            for (int n = 1; n <= 2; n++)
            {
                var info = s.GetInfo(Common);
                s.AddToBag(new List<Imba.Equipment.EquipmentInfData> { info, info, info });
                var three = new List<Imba.Equipment.EquipmentItemData>();
                foreach (var it in s.Bag)
                    if (it.Id == Common && three.Count < 3) three.Add(it);
                Assert.IsNotNull(s.Merge(three), "merge " + n);
                Assert.AreEqual(before + n, meta.Quests.Stat("gearMerges"), "merge " + n);
            }
            Assert.AreEqual(items, meta.Quests.Stat("merges"), "an Equipment merge counted as an item merge");
        }

        // Each level an Equipment item gains counts for "Upgrade equipment 2 times" (2026-12-12; EquipmentManager.Upgraded):
        // a failed upgrade counts nothing.
        [Test]
        public void EquipmentUpgradesCount()
        {
            var meta = MimicTestData.NewMeta();
            Listen(meta.Quests);
            var s = meta.Equipment.Service;
            var item = s.Bag[0];
            var slot = s.GetEquipmentType(item.Id);
            int before = meta.Quests.Stat("upgrades");

            Assert.AreNotEqual(Imba.Equipment.UpgradeResult.Success, s.TryUpgrade(item), "an upgrade with no coins went through");
            Assert.AreEqual(before, meta.Quests.Stat("upgrades"), "a failed upgrade counted");
            for (int i = 1; i <= 2; i++)
            {
                meta.Coins.Add(s.GetUpgradePrice(item));
                s.AddBlueprints(slot, s.GetUpgradeBlueprints(item));
                Assert.AreEqual(Imba.Equipment.UpgradeResult.Success, s.TryUpgrade(item));
                Assert.AreEqual(before + i, meta.Quests.Stat("upgrades"), "upgrade " + i);
            }
        }

        // The belly moves the gestures report count for the day.
        [Test]
        public void TurnsAndStoresCount()
        {
            var meta = MimicTestData.NewMeta();
            var run = MimicTestData.NewRun(MimicTestData.Load(), meta, 1);
            int turns = meta.Quests.Stat("turns"), stored = meta.Quests.Stat("stored");
            run.NoteTurn();
            run.NoteStored();
            run.NoteStored();
            Assert.AreEqual(turns + 1, meta.Quests.Stat("turns"));
            Assert.AreEqual(stored + 2, meta.Quests.Stat("stored"));
        }

        // A run crossing midnight: what it banks after 0h counts for the new day.
        [Test]
        public void BumpAfterMidnightCountsForTheNewDay()
        {
            var quests = Fresh(out _);
            quests.TodayAt(0);
            _now = Noon.AddDays(1);
            // no read in between: the bump itself draws the new day first
            var stats = new HashSet<string>();
            foreach (var d in quests.Daily.Quests) stats.Add(d.Stat);
            foreach (var s in stats) quests.Bump(s, 1);
            for (int i = 0; i < quests.TodayCount; i++)
            {
                var t = quests.TodayAt(i);
                Assert.AreEqual(Math.Min(1, t.Goal), quests.Progress(t), t.Id);
            }
        }
    }
}
