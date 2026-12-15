using System;
using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mimic.Tests
{
    // Two rewarded ads (the user's calls, 2026-12-11): GET ALL takes every card of the set (RunManager.AdTakeAll; once a
    // run since the GD's sheet, 2026-12-14), and x2 speed is shut until its ad opens it for Rules.Meta.SpeedAdMinutes of real time
    // (MimicGameManager.SpeedLocked / UnlockSpeed).
    public class RewardedBoostTests
    {
        private const int Seed = 41;
        private static readonly MethodInfo WaveClearMethod =
            typeof(RunManager).GetMethod("WaveClear", BindingFlags.NonPublic | BindingFlags.Instance);

        private GameData _data;

        [OneTimeSetUp]
        public void Load() => _data = MimicTestData.Load();

        private static void ClearAWave(RunManager run)
        {
            run.StartWave();
            Assert.AreEqual(RunPhase.Fight, run.Phase);
            WaveClearMethod.Invoke(run, null);
            Assert.AreEqual(RunPhase.Reward, run.Phase);
        }

        // Items of this kind and star in the belly, the tray and on the floor.
        private static int Count(RunManager run, string id, int star)
        {
            int n = 0;
            var bag = run.Bag.Items;
            for (int i = 0; i < bag.Count; i++) if (bag[i].Id == id && bag[i].Star == star) n++;
            var tray = run.Tray.Items;
            for (int i = 0; i < tray.Count; i++) if (tray[i].Id == id && tray[i].Star == star) n++;
            var floor = run.Combat.Floor;
            for (int i = 0; i < floor.Count; i++)
                if (floor[i].Item != null && floor[i].Item.Id == id && floor[i].Item.Star == star) n++;
            return n;
        }

        [Test]
        public void TheRules()
        {
            Assert.AreEqual(1, _data.Rules.Reward.AdTakeAllFrom, "GET ALL from chapter");
            Assert.AreEqual(1, _data.Rules.Reward.AdTakeAlls, "GET ALLs a run");
            Assert.IsFalse(_data.Rules.Tower.TakeAll, "GET ALL in the Tower");
            Assert.AreEqual(60, _data.Rules.Meta.SpeedAdMinutes, "x2 minutes for an ad");
        }

        // GET ALL takes every card of the set, Reward.AdTakeAlls times a run (the GD's sheet, 2026-12-14: once), in any
        // draft; the drafts after offer none, and neither does the run continued from its save. Run with 2 a run too.
        [Test]
        public void GetAllTakesEveryCardAsOftenAsTheRunAllows([Values(1, 2)] int perRun)
        {
            var rules = _data.Rules.Reward;
            int was = rules.AdTakeAlls;
            try
            {
                rules.AdTakeAlls = perRun;
                TakeAllUpToTheRunsCount(perRun);
            }
            finally
            {
                rules.AdTakeAlls = was;
            }
        }

        private void TakeAllUpToTheRunsCount(int perRun)
        {
            var run = MimicTestData.NewRun(_data, Seed, out var meta);
            run.Feedback.Enabled = false;
            run.NewRun(0, false);
            Assert.IsFalse(run.TakeAllOffered, "offered in prep");
            Assert.IsFalse(run.AdTakeAll(null, null, null), "taken in prep");

            // a draft without it first: it waits for any later draft
            ClearAWave(run);
            Assert.IsTrue(run.TakeAllOffered, "the first draft offers no GET ALL");
            run.PickReward(0);

            for (int draft = 0; draft < perRun; draft++)
            {
                ClearAWave(run);
                Assert.IsTrue(run.TakeAllOffered, "GET ALL " + (draft + 1) + " of " + perRun + " not offered");
                var cards = new List<RewardCard>(run.Rewards);
                Assert.Greater(cards.Count, 1);
                var levels = new Dictionary<string, int>();
                var counts = new Dictionary<string, int>();
                var wanted = new Dictionary<string, int>();
                foreach (var c in cards)
                {
                    if (c.Kind == RewardKind.Mutation)
                    {
                        levels[c.Id] = run.MutationLevel(c.Id);
                        continue;
                    }
                    string key = c.Id + "*" + c.Star;
                    counts[key] = Count(run, c.Id, c.Star);
                    wanted[key] = wanted.TryGetValue(key, out int w) ? w + 1 : 1;
                }

                Assert.IsTrue(run.AdTakeAll(null, null, null));
                Assert.AreEqual(RunPhase.Prep, run.Phase, "the draft did not end");
                Assert.AreEqual(0, run.Rewards.Count, "cards left");
                foreach (var kv in levels)
                    Assert.AreEqual(kv.Value + 1, run.MutationLevel(kv.Key), "mutation " + kv.Key + " not taken");
                foreach (var kv in counts)
                {
                    string[] p = kv.Key.Split('*');
                    Assert.AreEqual(kv.Value + wanted[kv.Key], Count(run, p[0], int.Parse(p[1])), "item " + kv.Key + " not taken");
                }
                Assert.IsFalse(run.TakeAllOffered, "offered in prep");
                Assert.IsFalse(run.AdTakeAll(null, null, null), "taken twice");
            }
            Assert.AreEqual(perRun, meta.Save.File.Run.TakeAllsUsed, "the prep save left the count out");

            ClearAWave(run);
            Assert.IsFalse(run.TakeAllOffered, "offered past the run's count");
            Assert.IsFalse(run.AdTakeAll(null, null, null), "taken past the run's count");
            Assert.AreEqual(RunPhase.Reward, run.Phase);

            // the run continued from its last prep save offers none either
            string json = JsonConvert.SerializeObject(meta.Save.File, MimicTestData.SaveSettings);
            var loaded = JsonConvert.DeserializeObject<SaveFile>(json, MimicTestData.SaveSettings);
            var copy = MimicTestData.NewRun(_data, MimicTestData.NewMeta(loaded), Seed + 1);
            copy.Feedback.Enabled = false;
            Assert.IsTrue(copy.ResumeRun());
            ClearAWave(copy);
            Assert.IsFalse(copy.TakeAllOffered, "continuing gave GET ALL back");

            // a new run has them all again
            copy.NewRun(0, false);
            ClearAWave(copy);
            Assert.IsTrue(copy.TakeAllOffered, "a new run offers no GET ALL");
        }

        [Test]
        public void GetAllFromChapterZeroOffersNone()
        {
            var rules = _data.Rules.Reward;
            int was = rules.AdTakeAllFrom;
            try
            {
                rules.AdTakeAllFrom = 0;
                var run = MimicTestData.NewRun(_data, Seed, out _);
                run.Feedback.Enabled = false;
                run.NewRun(0, false);
                ClearAWave(run);
                Assert.IsFalse(run.TakeAllOffered);
                Assert.IsFalse(run.AdTakeAll(null, null, null));
                Assert.AreEqual(RunPhase.Reward, run.Phase);
                rules.AdTakeAllFrom = 2;
                Assert.IsFalse(run.TakeAllOffered, "offered in chapter 1 from chapter 2");
            }
            finally
            {
                rules.AdTakeAllFrom = was;
            }
        }

        // A bare MimicGameManager (edit mode runs no Awake) on an in-memory save, its clock set by the test.
        private MimicGameManager NewGame(out UIManager meta, Func<DateTime> clock)
        {
            meta = MimicTestData.NewMeta();
            var go = new GameObject("Game");
            go.transform.SetParent(meta.transform);
            var game = go.AddComponent<MimicGameManager>();
            typeof(MimicGameManager).GetField("_ui", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(game, meta);
            typeof(MimicGameManager).GetField("<Data>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(game, _data);
            game.Clock = clock;
            return game;
        }

        [Test]
        public void X2IsShutUntilItsAdThenOpenForAnHour()
        {
            var now = new DateTime(2026, 12, 11, 8, 0, 0, DateTimeKind.Utc);
            var game = NewGame(out var meta, () => now);
            try
            {
                Assert.IsTrue(game.SpeedLocked, "open with no ad watched");
                Assert.AreEqual(TimeSpan.Zero, game.SpeedLeft);
                game.ToggleSpeed();
                Assert.AreEqual(1, game.Speed, "x2 without the ad");

                game.UnlockSpeed();
                Assert.AreEqual(2, game.Speed, "the ad did not turn x2 on");
                Assert.IsFalse(game.SpeedLocked);
                Assert.AreEqual(TimeSpan.FromMinutes(60), game.SpeedLeft);
                Assert.AreEqual(now.AddMinutes(60).Ticks, meta.Save.File.Meta.SpeedUntil, "not in the save");
                game.ToggleSpeed();
                Assert.AreNotEqual(2, game.Speed, "the toggle did nothing while open");

                now = now.AddMinutes(59);
                Assert.IsFalse(game.SpeedLocked, "shut before its hour");
                Assert.AreEqual(TimeSpan.FromMinutes(1), game.SpeedLeft);
                now = now.AddMinutes(1);
                Assert.IsTrue(game.SpeedLocked, "still open after its hour");
                Assert.AreEqual(TimeSpan.Zero, game.SpeedLeft);
            }
            finally
            {
                Object.DestroyImmediate(game.gameObject);
            }
        }

        [Test]
        public void X2NeedsNoAdWithZeroMinutes()
        {
            var meta = _data.Rules.Meta;
            int was = meta.SpeedAdMinutes;
            var game = NewGame(out _, () => DateTime.UtcNow);
            try
            {
                meta.SpeedAdMinutes = 0;
                Assert.IsFalse(game.SpeedLocked);
                game.ToggleSpeed();
                Assert.AreEqual(2, game.Speed);
            }
            finally
            {
                meta.SpeedAdMinutes = was;
                Object.DestroyImmediate(game.gameObject);
            }
        }
    }
}
