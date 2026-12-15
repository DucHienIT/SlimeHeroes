using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace Mimic.Tests
{
    // CODE_RULES 5.1: no garbage in the fight loop. The greedy bot fights with Feedback on (as in the game);
    // after ~10 s of warm-up, 600 steps of Run.Tick(1/60) + Feedback.Clear are measured one by one.
    // Accepted: a new Enemy per spawn, MakeItem per floor drop, and the once-per-wave payout. Every other step
    // must allocate nothing. A second pass steps the Combat systems one at a time to say where bytes come from.
    public class FightAllocationTests
    {
        private const float Dt = 1f / 60f;
        private const int WarmupSteps = 600;
        private const int MeasuredSteps = 600;
        private const int BagEvery = 30;
        private const int Repeats = 3;
        private const int Seed = 101;

        private static readonly string[] Systems =
        {
            "Foes.Update", "Items.Update", "Projectiles.Update", "Hexes.Update", "Loot.UpdateFloor", "Items.UpdateBurp",
            "Projectiles.UpdateZones", "Feedback.Clear",
        };

        private struct Tally
        {
            public long CleanBytes;
            public int CleanSteps;
            public long AcceptedBytes;
            public int Spawns;
            public int Drops;
            public int WaveEnds;
            public int Steps;
        }

        [TestCase(0)]
        [TestCase(3)]
        public void FightStepsAllocateNothingButAcceptedEvents(int chapter)
        {
            var data = MimicTestData.Load();
            var best = new Tally { CleanBytes = long.MaxValue };
            for (int r = 0; r < Repeats; r++)
            {
                var t = Measure(data, chapter);
                if (t.CleanBytes < best.CleanBytes) best = t;
            }
            TestContext.WriteLine(data.Chapters[chapter].Id + ": " + best.Steps + " fight steps, clean " + best.CleanSteps + " steps = " + best.CleanBytes + " B ("
                + (best.CleanBytes / (double)Math.Max(1, best.CleanSteps)).ToString("0.0") + " B/step); accepted " + best.AcceptedBytes + " B over "
                + best.Spawns + " spawns, " + best.Drops + " drops, " + best.WaveEnds + " wave ends");
            TestContext.WriteLine(Breakdown(data, chapter));
            Assert.Greater(best.CleanSteps, MeasuredSteps / 2, "too few clean steps to judge");
            Assert.AreEqual(0, best.CleanBytes, "fight steps without a spawn, a drop or a wave end allocated " + best.CleanBytes + " B");
        }

        private static Tally Measure(GameData data, int chapter)
        {
            var run = MimicTestData.NewRun(data, Seed, out _);
            var bot = new GreedyBot(run);
            bool dropped = false;
            Action<FloorLoot> onDrop = _ => dropped = true;
            run.Combat.Loot.Dropped += onDrop;
            run.NewRun(chapter, false);
            Warm(run, bot);

            var t = new Tally();
            using (var alloc = new AllocCounter())
            {
                int guard = 0;
                while (t.Steps < MeasuredSteps && guard++ < 20 * MeasuredSteps)
                {
                    if (!Drive(run, bot)) break;
                    if (run.Phase != RunPhase.Fight) { run.Tick(Dt); run.Feedback.Clear(); continue; }
                    int uid = MaxUid(run);
                    dropped = false;
                    long before = alloc.Now;
                    run.Tick(Dt);
                    run.Feedback.Clear();
                    long bytes = alloc.Now - before;
                    t.Steps++;
                    bool spawned = MaxUid(run) > uid, waveEnded = run.Phase != RunPhase.Fight;
                    if (spawned) t.Spawns++;
                    if (dropped) t.Drops++;
                    if (waveEnded) t.WaveEnds++;
                    if (spawned || dropped || waveEnded) t.AcceptedBytes += bytes;
                    else { t.CleanBytes += bytes; t.CleanSteps++; }
                    if (t.Steps % BagEvery == 0) bot.ManageBag();
                }
            }
            run.Combat.Loot.Dropped -= onDrop;
            return t;
        }

        // ~10 s of fight, through as many waves as that takes, so pools and lists reach their working size.
        private static void Warm(RunManager run, GreedyBot bot)
        {
            int fight = 0, guard = 0;
            while (fight < WarmupSteps && guard++ < 50 * WarmupSteps)
            {
                if (!Drive(run, bot)) Assert.Fail("the run ended during warm-up");
                run.Tick(Dt);
                run.Feedback.Clear();
                if (run.Phase == RunPhase.Fight) fight++;
                if (guard % BagEvery == 0) bot.ManageBag();
            }
        }

        private static bool Drive(RunManager run, GreedyBot bot)
        {
            if (run.Phase == RunPhase.Over) return false;
            if (run.Phase == RunPhase.Prep) { bot.ManageBag(); run.StartWave(); }
            if (run.Phase == RunPhase.Reward) bot.PickReward();
            if (run.ReviveOpen) run.DeclineRevive();
            return run.Phase != RunPhase.Over;
        }

        private static int MaxUid(RunManager run)
        {
            int m = 0;
            var es = run.Combat.Enemies;
            for (int i = 0; i < es.Count; i++) if (es[i].Uid > m) m = es[i].Uid;
            return m;
        }

        // Steps the fight like Combat.Update does, one public system at a time, and sums each system's bytes over
        // the clean steps. It mirrors Combat.Update's order: keep the two in step if that order changes.
        private static string Breakdown(GameData data, int chapter)
        {
            var run = MimicTestData.NewRun(data, Seed, out _);
            var bot = new GreedyBot(run);
            bool dropped = false;
            Action<FloorLoot> onDrop = _ => dropped = true;
            run.Combat.Loot.Dropped += onDrop;
            run.NewRun(chapter, false);
            Warm(run, bot);
            var step = new FightStep(run);
            var bytes = new long[Systems.Length];
            int steps = 0, guard = 0;
            using (var alloc = new AllocCounter())
            {
                while (steps < MeasuredSteps && guard++ < 20 * MeasuredSteps)
                {
                    if (!Drive(run, bot)) break;
                    if (run.Phase != RunPhase.Fight) { run.Tick(Dt); run.Feedback.Clear(); continue; }
                    int uid = MaxUid(run);
                    dropped = false;
                    step.Run(Dt, alloc, bytes, () => MaxUid(run) > uid || dropped);
                    steps++;
                    if (steps % BagEvery == 0) bot.ManageBag();
                }
            }
            run.Combat.Loot.Dropped -= onDrop;
            var s = "  per system over " + steps + " steps, clean ones only:";
            for (int i = 0; i < Systems.Length; i++) if (bytes[i] != 0) s += "\n    " + Systems[i] + ": " + bytes[i] + " B";
            return s;
        }

        // One fight step through the public systems, the sim's internals reached by reflection outside the measured calls.
        private class FightStep
        {
            private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            private readonly RunManager _run;
            private readonly BattleManager _c;
            private readonly List<SpawnEntry> _queue;
            private readonly FieldInfo _spawnNext;
            private readonly List<Enemy> _enemies;
            private readonly FieldInfo _clearT;
            private readonly MethodInfo _waveClear;
            private readonly PropertyInfo _waveT;
            private readonly PropertyInfo _time;
            private readonly long[] _part = new long[Systems.Length];

            public FightStep(RunManager run)
            {
                _run = run;
                _c = run.Combat;
                _queue = (List<SpawnEntry>)typeof(RunManager).GetField("SpawnQueue", Any).GetValue(run);
                _spawnNext = typeof(RunManager).GetField("SpawnNext", Any);
                _enemies = (List<Enemy>)typeof(BattleManager).GetField("EnemyList", Any).GetValue(_c);
                _clearT = typeof(BattleManager).GetField("ClearT", Any);
                _waveClear = typeof(RunManager).GetMethod("WaveClear", Any);
                _waveT = typeof(RunManager).GetProperty("WaveT", Any);
                _time = typeof(RunManager).GetProperty("Time", Any);
            }

            public void Run(float dt, AllocCounter alloc, long[] total, Func<bool> accepted)
            {
                var run = _run;
                _time.SetValue(run, run.Time + dt);
                _waveT.SetValue(run, run.WaveT + dt);
                int next = (int)_spawnNext.GetValue(run);
                while (next < _queue.Count && _queue[next].T <= run.WaveT)
                {
                    var s = _queue[next++];
                    _c.Foes.Spawn(s.Type, hpMul: s.HpMul);
                }
                _spawnNext.SetValue(run, next);
                if (run.Bag.Dirty) run.Bag.Recompute(run.Mut(MutationId.Greed));

                long t = alloc.Now;
                _c.Foes.Tick(dt); t = Mark(alloc, 0, t);
                _c.Items.Tick(dt); t = Mark(alloc, 1, t);
                _c.Projectiles.Tick(dt); t = Mark(alloc, 2, t);
                _c.Hexes.Tick(dt); t = Mark(alloc, 3, t);
                _c.Loot.TickFloor(dt); t = Mark(alloc, 4, t);
                _c.Items.TickBurp(dt); t = Mark(alloc, 5, t);
                _c.Projectiles.TickZones(dt); t = Mark(alloc, 6, t);

                for (int i = _enemies.Count - 1; i >= 0; i--) if (_enemies[i].Dead) _enemies.RemoveAt(i);
                bool fieldEmpty = next >= _queue.Count && _enemies.Count == 0;
                if (run.Phase == RunPhase.Fight && fieldEmpty)
                {
                    float clear = (float)_clearT.GetValue(_c) + dt;
                    _clearT.SetValue(_c, clear);
                    if (clear > run.Data.Rules.Combat.ClearDelay) _waveClear.Invoke(run, null);
                }
                else _clearT.SetValue(_c, 0f);
                run.Shake = Math.Max(0f, run.Shake - dt * 30f);
                run.HurtFlash = Math.Max(0f, run.HurtFlash - dt);
                run.MouthOpen = Math.Max(0f, run.MouthOpen - dt * 4f);

                t = alloc.Now;
                run.Feedback.Clear();
                Mark(alloc, 7, t);
                if (accepted() || run.Phase != RunPhase.Fight) return;
                for (int i = 0; i < _part.Length; i++) total[i] += _part[i];
            }

            private long Mark(AllocCounter alloc, int i, long t0)
            {
                _part[i] = alloc.Now - t0;
                return alloc.Now;
            }
        }
    }
}
