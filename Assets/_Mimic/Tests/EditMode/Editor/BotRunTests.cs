using NUnit.Framework;

namespace Mimic.Tests
{
    // A whole run per chapter with the greedy bot on a fixed seed: it must reach Over, without exceptions,
    // inside the step guard, with the Mimic's HP always a number.
    public class BotRunTests
    {
        private const int Seed = 1234;
        // About 3.7 hours of game time at 1/30 s: far beyond any real run.
        private const int MaxSteps = 400000;

        [TestCase(0, false)]
        [TestCase(1, false)]
        [TestCase(2, false)]
        [TestCase(3, false)]
        [TestCase(3, true)]
        [TestCase(4, false)]
        [TestCase(5, false)]
        [TestCase(6, false)]
        [TestCase(7, false)]
        [TestCase(8, false)]
        public void GreedyBotRunEndsInOver(int chapter, bool hard)
        {
            var data = MimicTestData.Load();
            var run = MimicTestData.NewRun(data, Seed + chapter, out _);
            run.Feedback.Enabled = false;
            var bot = new GreedyBot(run);
            run.NewRun(chapter, hard);
            int steps = 0;
            while (run.Phase != RunPhase.Over && steps < MaxSteps)
            {
                if (run.Phase == RunPhase.Prep)
                {
                    bot.ManageBag();
                    run.StartWave();
                }
                if (run.Phase == RunPhase.Reward) bot.PickReward();
                run.Tick(GreedyBot.Step);
                steps++;
                Assert.IsFalse(float.IsNaN(run.Hp) || float.IsInfinity(run.Hp), "HP became " + run.Hp + " at wave " + (run.Wave + 1) + ", step " + steps);
                Assert.IsFalse(float.IsNaN(run.MaxHp), "MaxHP became NaN at wave " + (run.Wave + 1));
                if (steps % GreedyBot.BagEvery == 0) bot.ManageBag();
            }
            Assert.AreEqual(RunPhase.Over, run.Phase, "still " + run.Phase + " at wave " + (run.Wave + 1) + " after " + steps + " steps");
            TestContext.WriteLine(data.Chapters[chapter].Id + (hard ? " hard" : "") + ": " + (run.Win ? "won" : "lost at wave " + (run.Wave + 1))
                + " in " + (steps * GreedyBot.Step / 60f).ToString("0.0") + " min, kills " + run.Stats.Kills + ", merges " + run.Stats.Merges);
        }

        // Rules.Loot.WaveDrops: the foes of every wave drop min..max items between them, a boss's own included, with
        // Magnet at 100% (it never adds drops, it raises each one a star up to Loot.MagnetMaxStar, so no new drop is
        // star 1). Stolen items a killed thief drops come on top: a wave with them keeps the min only and may show star 1.
        // The run's last wave drops none, whatever its band (2026-12-09: the run ends with it).
        // The Mimic is healed every step so the bot gets further; a wave it cannot finish in WaveSteps (its items all
        // stolen) ends the run there. Chapter 1 starts with three items on the shelf (ChapterDef.OwnKit), which the bot
        // takes into the belly between waves, so a thief can empty it early: one checked wave is enough.
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        [TestCase(8)]
        public void WaveDropsStayInTheirBand(int chapter)
        {
            var data = MimicTestData.Load();
            var run = MimicTestData.NewRun(data, Seed + chapter, out _);
            run.Feedback.Enabled = false;
            var bot = new GreedyBot(run);
            int drops = 0, starOne = 0;
            run.Combat.Loot.Dropped += f =>
            {
                if (run.Phase != RunPhase.Fight) return;
                drops++;
                if (f.Item.Star == 1) starOne++;
            };
            run.NewRun(chapter, false);
            // Magnet at 100% (or more) from the mutation alone.
            SetMutation.Invoke(run, new object[] { "magnet", (int)System.Math.Ceiling(1f / data.Rules.MutVal.Magnet) });
            int steps = 0, cleared = 0, wave = -1, stolen = 0, waveStart = 0;
            var log = new System.Text.StringBuilder();
            while (run.Phase != RunPhase.Over && steps < MaxSteps && (wave < 0 || steps - waveStart < WaveSteps))
            {
                if (run.Phase == RunPhase.Prep)
                {
                    bot.ManageBag();
                    run.StartWave();
                    wave = run.Wave;
                    waveStart = steps;
                    drops = starOne = 0;
                    stolen = run.Stats.Stolen;
                }
                if (run.Phase == RunPhase.Reward) bot.PickReward();
                if (run.Hp < run.MaxHp) HpProp.SetValue(run, run.MaxHp);
                run.Tick(GreedyBot.Step);
                steps++;
                if (wave >= 0 && run.Wave > wave)
                {
                    data.Rules.Loot.WaveDropRange(wave, out int min, out int max);
                    if (wave == run.WaveCount - 1) min = max = 0;
                    bool extra = run.Stats.Stolen != stolen;
                    string at = data.Chapters[chapter].Id + " wave " + (wave + 1) + ": " + drops + " drops (" + starOne + " star 1), band " + min + "-" + max;
                    log.Append(at).Append(extra ? " (stolen)" : "").AppendLine();
                    Assert.GreaterOrEqual(drops, min, at);
                    if (!extra)
                    {
                        Assert.LessOrEqual(drops, max, at);
                        Assert.AreEqual(0, starOne, at + ": Magnet 100% should raise every drop off star 1");
                    }
                    cleared++;
                    wave = -1;
                }
                if (steps % GreedyBot.BagEvery == 0) bot.ManageBag();
            }
            log.Append(run.Win ? "won" : "stopped at wave " + (run.Wave + 1) + " (" + run.Phase + ")");
            TestContext.WriteLine(log.ToString());
            Assert.GreaterOrEqual(cleared, 1, "the bot cleared no wave to test");
        }

        // Five minutes of game time: every wave of the five chapters is over well before.
        private const int WaveSteps = 9000;
        private static readonly System.Reflection.PropertyInfo HpProp = typeof(RunManager).GetProperty("Hp");
        private static readonly System.Reflection.MethodInfo SetMutation =
            typeof(RunManager).GetMethod("SetMutation", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    }
}
