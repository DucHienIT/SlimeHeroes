using System.Collections.Generic;
using NUnit.Framework;

namespace Mimic.Tests
{
    // Every id the content points at exists, and the chapter shape matches SPEC.md 0b.
    public class DataIntegrityTests
    {
        // SPEC.md 0b: 10 waves a chapter, bosses at waves 5 and 10.
        private const int WavesPerChapter = 10;
        private static readonly int[] BossWaves = { 5, 10 };

        private GameData _data;
        private HashSet<string> _items, _enemies, _teles;

        [OneTimeSetUp]
        public void Load()
        {
            _data = MimicTestData.Load();
            _items = new HashSet<string>();
            foreach (var d in _data.Items) _items.Add(d.Id);
            _enemies = new HashSet<string>();
            foreach (var d in _data.Enemies) _enemies.Add(d.Id);
            _teles = new HashSet<string>();
            foreach (var d in _data.Tele) _teles.Add(d.Id);
        }

        [Test]
        public void EnemyLootSkillsAndHexesResolve()
        {
            var problems = new List<string>();
            foreach (var e in _data.Enemies)
            {
                foreach (var id in e.Loot) if (!_items.Contains(id)) problems.Add(e.Id + " drops unknown item " + id);
                if (e.SplitN > 0 && !_enemies.Contains(e.SplitType)) problems.Add(e.Id + " splits into unknown foe '" + e.SplitType + "'");
                foreach (var s in e.Skills)
                {
                    if (s.Kind == SkillKind.Cast && !_teles.Contains(s.Tele)) problems.Add(e.Id + " casts unknown hex '" + s.Tele + "'");
                    if (s.Kind == SkillKind.Summon && !_enemies.Contains(s.SummonType)) problems.Add(e.Id + " summons unknown foe '" + s.SummonType + "'");
                    if (s.Kind != SkillKind.Party) continue;
                    if (s.Types.Count == 0) problems.Add(e.Id + " calls an empty party");
                    foreach (var t in s.Types) if (!_enemies.Contains(t)) problems.Add(e.Id + " calls unknown party member '" + t + "'");
                }
            }
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        [Test]
        public void WaveSpawnsAndBossesResolve()
        {
            var problems = new List<string>();
            foreach (var ch in _data.Chapters)
            {
                for (int w = 0; w < ch.Waves.Count; w++)
                {
                    var wave = ch.Waves[w];
                    foreach (var s in wave.Spawns)
                    {
                        if (!_enemies.Contains(s.Type)) problems.Add(ch.Id + " wave " + (w + 1) + " spawns unknown foe '" + s.Type + "'");
                        if (s.N <= 0) problems.Add(ch.Id + " wave " + (w + 1) + " spawns " + s.N + " " + s.Type);
                        if (!(s.HpMul > 0)) problems.Add(ch.Id + " wave " + (w + 1) + " spawns " + s.Type + " at HP x" + s.HpMul);
                    }
                    if (!wave.IsBoss) continue;
                    if (!_enemies.Contains(wave.Boss)) { problems.Add(ch.Id + " wave " + (w + 1) + " boss '" + wave.Boss + "' is unknown"); continue; }
                    if (!_data.Enemy(wave.Boss).Boss) problems.Add(ch.Id + " wave " + (w + 1) + " boss '" + wave.Boss + "' is not flagged Boss");
                }
            }
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        [Test]
        public void ItemsWithoutAnActHaveNoCooldown()
        {
            var problems = new List<string>();
            foreach (var d in _data.Items)
                if (d.Act.Type == ActType.None && d.Act.Cd != 0f) problems.Add(d.Id + " has no act but Cd " + d.Act.Cd);
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        // A chapter cut by FirstWaves (chapter 1: 5 waves, the user's call 2026-11-12) plays its first waves on its first
        // round, so it still ends on the wave-5 boss; its loops play all ten.
        [Test]
        public void ChaptersHaveTenWavesWithBossesAtFiveAndTen()
        {
            var problems = new List<string>();
            foreach (var ch in _data.Chapters)
            {
                int want = ch.Loop == 0 && ch.FirstWaves > 0 ? ch.FirstWaves : WavesPerChapter;
                if (ch.Waves.Count != want) { problems.Add(ch.Id + " has " + ch.Waves.Count + " waves, not " + want); continue; }
                for (int w = 1; w <= want; w++)
                {
                    bool boss = System.Array.IndexOf(BossWaves, w) >= 0;
                    if (ch.Waves[w - 1].IsBoss != boss) problems.Add(ch.Id + " wave " + w + (boss ? " has no boss" : " has a boss"));
                }
                if (!ch.Waves[want - 1].IsBoss) problems.Add(ch.Id + " does not end on a boss");
            }
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        // Normal cuts chapter 1 to 5 waves; Nightmare plays all ten (the user's call, 2026-11-23), every chapter does.
        [Test]
        public void ChapterOneIsFiveWavesOnItsFirstRound()
        {
            var ch = _data.Chapters[0];
            Assert.AreEqual(5, ch.Played(false).Waves.Count, "chapter 1");
            Assert.IsTrue(ch.Waves[4].IsBoss, "chapter 1 ends on its boss");
            var hard = ch.Played(true);
            Assert.AreEqual(ch.Id, hard.Id, "chapter 1 Nightmare");
            Assert.AreEqual(WavesPerChapter, hard.Waves.Count, "chapter 1 Nightmare");
            Assert.IsTrue(hard.Waves[WavesPerChapter - 1].IsBoss, "chapter 1 Nightmare ends on its boss");
            foreach (var c in _data.Chapters)
                Assert.AreEqual(WavesPerChapter, c.Played(true).Waves.Count, c.Id + " Nightmare");
        }

        // Floats: a relative tolerance (the later loops' numbers run into the thousands).
        private static void Near(double want, float got, string what) =>
            Assert.AreEqual(want, got, System.Math.Abs(want) * 1e-5 + 1e-5, what);

        // The loops: every authored chapter again, in order, all its waves, foes and pay up by Rules.Loop (compounding),
        // each opened by the chapter before it; the pictures are the replayed chapter's.
        [Test]
        public void LoopChaptersReplayTheAuthoredOnesHarder()
        {
            var loop = _data.Rules.Loop;
            int n = _data.Authored;
            Assert.Greater(loop.Count, 0, "no loops");
            Assert.AreEqual(n * (1 + loop.Count), _data.Chapters.Count, "chapters");
            for (int i = n; i < _data.Chapters.Count; i++)
            {
                var c = _data.Chapters[i];
                var src = _data.Chapters[i % n];
                int k = i / n;
                Assert.AreEqual(k, c.Loop, c.Id + " loop");
                Assert.AreEqual(src.Id, c.ArtId, c.Id + " pictures");
                Assert.AreEqual(src.Id + "_" + (k + 1), c.Id);
                Assert.AreEqual(WavesPerChapter, c.Waves.Count, c.Id + " waves");
                Near(src.HpMul * System.Math.Pow(loop.Hp, k), c.HpMul, c.Id + " hp");
                Near(src.DmgMul * System.Math.Pow(loop.Dmg, k), c.DmgMul, c.Id + " dmg");
                Near(src.Reward * System.Math.Pow(loop.Reward, k), c.Reward, c.Id + " reward");
                Assert.AreEqual(_data.Chapters[i - 1].Id, c.UnlockChapter, c.Id + " opens after");
                Assert.AreEqual(loop.UnlockWave, c.UnlockWave, c.Id + " unlock wave");
                Assert.AreEqual(i, _data.ChapterIndex(c.Id), c.Id + " id is unique");
            }
            // Each loop is harder and better paid than the round before it, chapter by chapter.
            for (int i = n; i < _data.Chapters.Count; i++)
            {
                ChapterDef c = _data.Chapters[i], before = _data.Chapters[i - n];
                Assert.Greater(c.HpMul, before.HpMul, c.Id + " hp over " + before.Id);
                Assert.Greater(c.DmgMul, before.DmgMul, c.Id + " dmg over " + before.Id);
                Assert.Greater(c.Reward, before.Reward, c.Id + " reward over " + before.Id);
            }
        }
    }
}
