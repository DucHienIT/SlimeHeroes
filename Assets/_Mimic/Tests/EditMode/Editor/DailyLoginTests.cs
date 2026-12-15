using System;
using NUnit.Framework;

namespace Mimic.Tests
{
    // Daily Login (DailyLoginManager) on in-memory saves and a set clock: one claim a UTC day, a missed day costs
    // nothing, the week starts over after its last day, and each day pays what DailyLogin.asset says.
    public class DailyLoginTests
    {
        private static readonly DateTime Monday = new DateTime(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc);

        private static DailyLoginManager Daily(DateTime now)
        {
            var d = MimicTestData.NewMeta().DailyLogin;
            d.Clock = () => now;
            return d;
        }

        [Test]
        public void TableIsAWeekEndingOnGear()
        {
            var table = Daily(Monday).Table;
            Assert.IsNotNull(table, "MetaRig wires Data/DailyLogin.asset");
            Assert.AreEqual(7, table.Count, "a 7-day week");
            Assert.Greater(table.Days[table.Count - 1].Gear, 0, "the last day (the wide card) gives gear");
            for (int i = 0; i < table.Count; i++)
            {
                var d = table.Days[i];
                int kinds = (d.Coins > 0 ? 1 : 0) + (d.Gear > 0 ? 1 : 0) + (d.Blueprints > 0 ? 1 : 0);
                Assert.Greater(kinds, 0, "day " + (i + 1) + " gives something");
                Assert.GreaterOrEqual(d.Gear, 0);
                if (i < table.Count - 1) Assert.AreEqual(1, kinds, "day " + (i + 1) + ": a small card shows one reward (only the wide card mixes)");
            }
            Assert.IsTrue(table.Days.Exists(d => d.Blueprints > 0), "the week gives blueprints (2026-12-04)");
        }

        // A blueprint day gives its count, all of one slot type rolled at the claim.
        [Test]
        public void BlueprintDaysGiveBlueprintsOfOneType()
        {
            var now = Monday;
            var meta = MimicTestData.NewMeta();
            var daily = meta.DailyLogin;
            daily.Clock = () => now;
            var s = meta.Equipment.Service;
            int seen = 0;
            for (int i = 0; i < daily.Table.Count; i++)
            {
                var def = daily.Table.Days[i];
                var claim = daily.TryClaim(new Rng(i));
                Assert.AreEqual(def.Blueprints, claim.Blueprints, "day " + (i + 1));
                if (def.Blueprints > 0)
                {
                    seen += def.Blueprints;
                    Assert.GreaterOrEqual(s.GetBlueprints(claim.BlueprintType), def.Blueprints, "into the store");
                }
                now = now.AddDays(1);
            }
            int owned = 0;
            foreach (Imba.Equipment.TypeEquipment t in System.Enum.GetValues(typeof(Imba.Equipment.TypeEquipment))) owned += s.GetBlueprints(t);
            Assert.AreEqual(seen, owned, "the week's blueprints, nothing more");
        }

        // The unlock table (2026-12-04): the Daily Login opens from the second app launch, counted as the manager wakes
        // (its Awake, which edit mode never runs by itself). A save from before launches were counted that has played is
        // past its first; one that has not is on it.
        [Test]
        public void OpensFromTheSecondLaunch()
        {
            var wake = typeof(DailyLoginManager).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var meta = MimicTestData.NewMeta();
            var daily = meta.DailyLogin;
            daily.Clock = () => Monday;
            Assert.AreEqual(2, daily.Table.FromSession, "from the second launch");

            wake.Invoke(daily, null);
            Assert.AreEqual(1, meta.Save.Meta.Sessions);
            Assert.IsFalse(daily.IsOpen, "the first launch");
            Assert.IsFalse(daily.ShouldGreet, "no popup on the first launch");
            Assert.IsTrue(daily.CanClaim, "nothing is lost meanwhile: the week starts with the first claim");

            var again = MimicTestData.NewMeta(meta.Save.File).DailyLogin;
            again.Clock = () => Monday;
            wake.Invoke(again, null);
            Assert.AreEqual(2, meta.Save.Meta.Sessions);
            Assert.IsTrue(again.IsOpen, "the second launch");
            Assert.IsTrue(again.ShouldGreet);

            var played = MimicTestData.NewMeta(new SaveFile { Runs = 3 }).DailyLogin;
            wake.Invoke(played, null);
            Assert.IsTrue(played.IsOpen, "an older save that has played");
            var fresh = MimicTestData.NewMeta(new SaveFile()).DailyLogin;
            wake.Invoke(fresh, null);
            Assert.IsFalse(fresh.IsOpen, "an older save that has not played");
        }

        // A return from the background after SessionGapMinutes (30) is a new play session too, the same day: a phone
        // keeps the app alive, so the next launch alone often comes the next day (the user's call, 2026-12-04).
        [Test]
        public void OpensOnAReturnAfterTheSessionGap()
        {
            const System.Reflection.BindingFlags Private = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var wake = typeof(DailyLoginManager).GetMethod("Awake", Private);
            var pause = typeof(DailyLoginManager).GetMethod("OnApplicationPause", Private);
            var now = Monday;
            var meta = MimicTestData.NewMeta();
            var daily = meta.DailyLogin;
            daily.Clock = () => now;
            int gap = daily.Table.SessionGapMinutes;
            Assert.AreEqual(30, gap, "30 minutes away");

            wake.Invoke(daily, null);
            Assert.IsFalse(daily.IsOpen, "the first session");
            pause.Invoke(daily, new object[] { true });
            now = now.AddMinutes(gap - 1);
            pause.Invoke(daily, new object[] { false });
            Assert.AreEqual(1, meta.Save.Meta.Sessions, "a short look away is the same session");
            Assert.IsFalse(daily.IsOpen);

            pause.Invoke(daily, new object[] { true });
            now = now.AddMinutes(gap);
            pause.Invoke(daily, new object[] { false });
            Assert.AreEqual(2, meta.Save.Meta.Sessions);
            Assert.IsTrue(daily.IsOpen, "back after the gap, the same day");
            Assert.IsTrue(daily.ShouldGreet);

            pause.Invoke(daily, new object[] { false });
            Assert.AreEqual(2, meta.Save.Meta.Sessions, "a focus without a pause counts nothing");
        }

        [Test]
        public void OneClaimADay()
        {
            var now = Monday;
            var meta = MimicTestData.NewMeta();
            var daily = meta.DailyLogin;
            daily.Clock = () => now;

            Assert.IsTrue(daily.CanClaim);
            Assert.AreEqual(0, daily.CurrentDay);
            int coins = meta.Coins.Coins;
            var claim = daily.TryClaim(new Rng(1));
            Assert.IsNotNull(claim);
            Assert.AreEqual(0, claim.Day);
            Assert.AreEqual(coins + daily.Table.Days[0].Coins, meta.Coins.Coins, "day 1's coins are paid");
            Assert.IsFalse(daily.CanClaim);
            Assert.IsNull(daily.TryClaim(new Rng(1)), "a second claim the same day gives nothing");
            Assert.AreEqual(0, daily.CurrentDay, "TODAY stays on the day claimed");
            Assert.IsTrue(daily.Claimed(0));
            Assert.IsFalse(daily.Claimed(1));

            now = now.AddHours(14); // 23h UTC: still the same day
            Assert.IsFalse(daily.CanClaim, "not before 0h UTC");
            now = now.AddHours(2); // 1h UTC the next day
            Assert.IsTrue(daily.CanClaim, "the next UTC day can be claimed");
            Assert.AreEqual(1, daily.CurrentDay);
            Assert.IsFalse(daily.Claimed(1));
        }

        [Test]
        public void AMissedDayCostsNothing()
        {
            var now = Monday;
            var daily = MimicTestData.NewMeta().DailyLogin;
            daily.Clock = () => now;
            daily.TryClaim(new Rng(1));
            now = now.AddDays(5);
            Assert.IsTrue(daily.CanClaim);
            Assert.AreEqual(1, daily.CurrentDay, "the next claim is day 2, whatever the gap");
        }

        [Test]
        public void WeekStartsOverAfterItsLastDay()
        {
            var now = Monday;
            var daily = MimicTestData.NewMeta().DailyLogin;
            daily.Clock = () => now;
            int week = daily.Table.Count;
            for (int i = 0; i < week; i++)
            {
                Assert.AreEqual(i, daily.CurrentDay);
                Assert.IsNotNull(daily.TryClaim(new Rng(i)));
                now = now.AddDays(1);
            }
            Assert.AreEqual(0, daily.CurrentDay, "day 1 again");
            for (int i = 0; i < week; i++) Assert.IsFalse(daily.Claimed(i), "a new week starts unclaimed");
        }

        [Test]
        public void GearDaysPutTheirItemsOfTheirRarityInTheBag()
        {
            var now = Monday;
            var meta = MimicTestData.NewMeta();
            var daily = meta.DailyLogin;
            daily.Clock = () => now;
            var s = meta.Equipment.Service;
            bool several = false;
            for (int i = 0; i < daily.Table.Count; i++)
            {
                var def = daily.Table.Days[i];
                int bag = s.Bag.Count;
                var claim = daily.TryClaim(new Rng(i));
                Assert.AreEqual(def.Gear, claim.Gear.Count, "day " + (i + 1) + " gives its items");
                for (int k = 0; k < claim.Gear.Count; k++) Assert.AreEqual(def.GearRarity, s.GetInfo(claim.Gear[k]).Rarity);
                Assert.AreEqual(bag + def.Gear, s.Bag.Count, "into the bag");
                several |= def.Gear > 1;
                now = now.AddDays(1);
            }
            Assert.IsTrue(several, "a day gives two items (the designer's sheet, 2026-12-14)");
        }

        // The last day pays all three: its items, its coins and its blueprints (the designer's sheet, 2026-12-14).
        [Test]
        public void TheLastDayPaysEverythingItShows()
        {
            var now = Monday;
            var meta = MimicTestData.NewMeta();
            var daily = meta.DailyLogin;
            daily.Clock = () => now;
            int last = daily.Table.Count - 1;
            for (int i = 0; i < last; i++)
            {
                daily.TryClaim(new Rng(i));
                now = now.AddDays(1);
            }
            var def = daily.Table.Days[last];
            int coins = meta.Coins.Coins;
            var claim = daily.TryClaim(new Rng(7));
            Assert.AreEqual(last, claim.Day);
            Assert.AreEqual(def.Coins, claim.Coins);
            Assert.AreEqual(coins + def.Coins, meta.Coins.Coins, "the coins into the wallet");
            Assert.AreEqual(def.Gear, claim.Gear.Count);
            Assert.AreEqual(def.Blueprints, claim.Blueprints);
        }

        [Test]
        public void ClaimsLiveInTheSave()
        {
            var now = Monday;
            var meta = MimicTestData.NewMeta();
            meta.DailyLogin.Clock = () => now;
            meta.DailyLogin.TryClaim(new Rng(1));

            var again = MimicTestData.NewMeta(meta.Save.File).DailyLogin;
            again.Clock = () => now;
            Assert.IsFalse(again.CanClaim, "today's claim is saved");
            now = now.AddDays(1);
            Assert.AreEqual(1, again.CurrentDay);
        }
    }
}
