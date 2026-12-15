using Newtonsoft.Json;
using NUnit.Framework;

namespace Mimic.Tests
{
    // The run saved at the start of the 3rd prep phase survives the JSON round trip of SaveStore and resumes
    // into a fresh Run exactly as it was.
    public class SaveResumeTests
    {
        private const int Seed = 77;
        private const int TargetWave = 2;
        private const int MaxSteps = 200000;

        [Test]
        public void ThirdPrepPhaseRoundTrips()
        {
            var data = MimicTestData.Load();
            var run = MimicTestData.NewRun(data, Seed, out var meta);
            run.Feedback.Enabled = false;
            var bot = new GreedyBot(run);
            run.NewRun(0, false);
            PlayToPrep(run, bot, TargetWave);

            string json = JsonConvert.SerializeObject(meta.Save.File, MimicTestData.SaveSettings);
            var loaded = JsonConvert.DeserializeObject<SaveFile>(json, MimicTestData.SaveSettings);
            Assert.IsNotNull(loaded.Run, "no run in the save");
            var copy = MimicTestData.NewRun(data, MimicTestData.NewMeta(loaded), Seed + 1);
            copy.Feedback.Enabled = false;
            Assert.IsTrue(copy.ResumeRun(), "ResumeRun refused the saved run");

            Assert.AreEqual(RunPhase.Prep, copy.Phase);
            Assert.AreEqual(run.ChapterIndex, copy.ChapterIndex);
            Assert.AreEqual(run.Hard, copy.Hard);
            Assert.AreEqual(run.Wave, copy.Wave, "wave");
            Assert.AreEqual(run.Hp, copy.Hp, "hp");
            Assert.AreEqual(run.MaxHp, copy.MaxHp, "max hp");
            Assert.AreEqual(run.Tray.OpenCols, copy.Tray.OpenCols, "open tray columns");
            Assert.AreEqual(run.Rerolls, copy.Rerolls, "rerolls");
            Assert.AreEqual(run.Stats.Kills, copy.Stats.Kills, "kills");
            Assert.AreEqual(run.Stats.Merges, copy.Stats.Merges, "merges");
            Assert.AreEqual(run.Earned.Coins, copy.Earned.Coins, "coins earned");
            CollectionAssert.AreEquivalent(run.Mutations, copy.Mutations, "mutations");

            Assert.AreEqual(run.Bag.GrowIdx, copy.Bag.GrowIdx, "grow index");
            for (int y = 0; y < run.Bag.Rows; y++)
                for (int x = 0; x < run.Bag.Cols; x++)
                    Assert.AreEqual(run.Bag.IsOpen(x, y), copy.Bag.IsOpen(x, y), "cell " + x + "," + y + " open");

            Assert.AreEqual(run.Bag.Items.Count, copy.Bag.Items.Count, "bag item count");
            for (int i = 0; i < run.Bag.Items.Count; i++) AssertSameItem(run.Bag.Items[i], copy.Bag.Items[i], "bag item " + i);
            Assert.AreEqual(run.Tray.Items.Count, copy.Tray.Items.Count, "tray item count");
            for (int i = 0; i < run.Tray.Items.Count; i++) AssertSameItem(run.Tray.Items[i], copy.Tray.Items[i], "tray item " + i);
        }

        // A run saved on the 6x5 belly (before 2026-11-03): its fifth row is dropped, an item on it goes to the tray, and
        // the belly grows on from the first cell of GrowOrder still closed.
        [Test]
        public void SixByFiveSaveResumesOnTheSmallerBelly()
        {
            var data = MimicTestData.Load();
            var run = MimicTestData.NewRun(data, Seed, out var meta);
            run.Feedback.Enabled = false;
            run.NewRun(0, false);
            run.SaveRun();
            var r = meta.Save.File.Run;
            var order = data.Rules.Mimic.GrowOrder;
            // As the 6x5 belly saved it: GrowOrder's first 10 cells (the old order's too), then (1,4) and (4,4) grown,
            // and a dagger on (1,4).
            for (int i = 0; i < 10; i++) r.Open[order[i].Y * 6 + order[i].X] = true;
            for (int x = 0; x < 6; x++) r.Open.Add(x == 1 || x == 4);
            r.GrowIdx = 12;
            r.Items.Add(new ItemSave { Id = "dagger", Star = 2, Gx = 1, Gy = 4 });

            string json = JsonConvert.SerializeObject(meta.Save.File, MimicTestData.SaveSettings);
            var loaded = JsonConvert.DeserializeObject<SaveFile>(json, MimicTestData.SaveSettings);
            var copy = MimicTestData.NewRun(data, MimicTestData.NewMeta(loaded), Seed + 1);
            copy.Feedback.Enabled = false;
            Assert.IsTrue(copy.ResumeRun(), "ResumeRun refused the 6x5 save");

            Assert.AreEqual(4, copy.Bag.Rows);
            Assert.AreEqual(run.Bag.Items.Count, copy.Bag.Items.Count, "the starter items stay in the belly");
            Assert.AreEqual(10, copy.Bag.GrowIdx, "grow index");
            ItemInstance dagger = null;
            foreach (var it in copy.Tray.Items) if (it.Id == "dagger") dagger = it;
            Assert.IsNotNull(dagger, "the dagger on the fifth row should be on the tray");
            Assert.AreEqual(2, dagger.Star);
            var opened = new System.Collections.Generic.List<Cell>();
            copy.Bag.Grow(1, opened);
            Assert.AreEqual(order[10].X, opened[0].X);
            Assert.AreEqual(order[10].Y, opened[0].Y);
        }

        // Chapter 1 is cut to 5 waves on Normal only (2026-11-23): its Nightmare runs all ten, and a Nightmare run saved
        // past wave 5 resumes, where a Normal one is dropped.
        [Test]
        public void ChapterOneNightmareIsTenWavesAndResumesPastFive()
        {
            var data = MimicTestData.Load();
            var run = MimicTestData.NewRun(data, Seed, out var meta);
            run.Feedback.Enabled = false;
            run.NewRun(0, false);
            Assert.AreEqual(5, run.WaveCount, "chapter 1 Normal");
            run.NewRun(0, true);
            Assert.AreEqual(10, run.WaveCount, "chapter 1 Nightmare");
            Assert.AreEqual(data.Chapters[0].Id, run.Chapter.Id);
            Assert.IsTrue(run.Chapter.Waves[9].IsBoss, "chapter 1 Nightmare ends on its boss");
            AssertRulesKit(run, data);

            foreach (bool hard in new[] { true, false })
            {
                run.NewRun(0, hard);
                meta.Save.File.Run.Wave = 7;
                string json = JsonConvert.SerializeObject(meta.Save.File, MimicTestData.SaveSettings);
                var loaded = JsonConvert.DeserializeObject<SaveFile>(json, MimicTestData.SaveSettings);
                var copy = MimicTestData.NewRun(data, MimicTestData.NewMeta(loaded), Seed + 1);
                copy.Feedback.Enabled = false;
                Assert.AreEqual(hard, copy.ResumeRun(), (hard ? "Nightmare" : "Normal") + " wave 8 of chapter 1");
                if (hard) Assert.AreEqual(7, copy.Wave);
            }
        }

        // Chapter 1's Nightmare starts as every other chapter's (2026-11-23): Rules.Mimic's kit, set out in the belly
        // where the rules put it, the rest in the tray; its Normal keeps its own (an empty belly, three in the tray).
        private static void AssertRulesKit(RunManager run, GameData data)
        {
            var rules = data.Rules.Mimic;
            Assert.AreEqual(rules.Starter.Count, run.Bag.Items.Count, "Nightmare belly items");
            foreach (var s in rules.Starter)
            {
                var it = run.Bag.At(s.X, s.Y);
                Assert.IsNotNull(it, "nothing at " + s.X + "," + s.Y);
                Assert.AreEqual(s.Id, it.Id, "item at " + s.X + "," + s.Y);
            }
            Assert.AreEqual(rules.StarterTray.Count, run.Tray.Items.Count, "Nightmare tray items");
            for (int i = 0; i < rules.StarterTray.Count; i++) Assert.AreEqual(rules.StarterTray[i], run.Tray.Items[i].Id, "tray item " + i);
        }

        [Test]
        public void ChapterOneNormalKeepsItsOwnKit()
        {
            var data = MimicTestData.Load();
            var run = MimicTestData.NewRun(data, Seed, out _);
            run.Feedback.Enabled = false;
            run.NewRun(0, false);
            var ch = data.Chapters[0];
            Assert.IsTrue(ch.OwnKit, "chapter 1 has no own kit");
            Assert.AreEqual(ch.Starter.Count, run.Bag.Items.Count, "Normal belly items");
            Assert.AreEqual(ch.StarterTray.Count, run.Tray.Items.Count, "Normal tray items");
            for (int i = 0; i < ch.StarterTray.Count; i++) Assert.AreEqual(ch.StarterTray[i], run.Tray.Items[i].Id, "tray item " + i);
        }

        // Home (pause or game over) ends the run: nothing is left for CONTINUE, and a resume is refused.
        [Test]
        public void QuitDropsTheSavedRun()
        {
            var data = MimicTestData.Load();
            var run = MimicTestData.NewRun(data, Seed, out var meta);
            run.Feedback.Enabled = false;
            var bot = new GreedyBot(run);
            run.NewRun(0, false);
            PlayToPrep(run, bot, 1);
            run.StartWave();
            Assert.IsNotNull(meta.Save.File.Run, "no run saved mid-fight");

            run.Quit();
            Assert.AreEqual(RunPhase.Menu, run.Phase);
            Assert.IsNull(meta.Save.File.Run, "Home left the run saved");
            Assert.IsFalse(run.ResumeRun(), "a run quit with Home resumed");
        }

        // Plays until the prep phase of wave index `wave` begins: the moment the run was just saved.
        private static void PlayToPrep(RunManager run, GreedyBot bot, int wave)
        {
            for (int steps = 0; steps < MaxSteps; steps++)
            {
                if (run.Phase == RunPhase.Prep)
                {
                    if (run.Wave == wave) return;
                    bot.ManageBag();
                    run.StartWave();
                }
                if (run.Phase == RunPhase.Reward) { bot.PickReward(); continue; }
                Assert.IsFalse(run.ReviveOpen, "the bot fell before prep " + (wave + 1));
                Assert.AreNotEqual(RunPhase.Over, run.Phase, "the bot lost before prep " + (wave + 1));
                run.Tick(GreedyBot.Step);
                if (steps % GreedyBot.BagEvery == 0) bot.ManageBag();
            }
            Assert.Fail("never reached prep " + (wave + 1));
        }

        private static void AssertSameItem(ItemInstance a, ItemInstance b, string what)
        {
            Assert.IsNotNull(b, what + " missing");
            Assert.AreEqual(a.Id, b.Id, what + " id");
            Assert.AreEqual(a.Star, b.Star, what + " star");
            Assert.AreEqual(a.Rot, b.Rot, what + " rotation");
            Assert.AreEqual(a.Gx, b.Gx, what + " x");
            Assert.AreEqual(a.Gy, b.Gy, what + " y");
            Assert.AreEqual(a.Tx, b.Tx, what + " tray x");
            Assert.AreEqual(a.Ty, b.Ty, what + " tray y");
        }
    }
}
