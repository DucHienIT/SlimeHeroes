using System.Reflection;
using NUnit.Framework;

namespace Mimic.Tests
{
    // The out-of-run economy against the formulas written in SPEC.md 0b (numbers copied from the spec on
    // purpose: the test guards the config against drifting from the design). The wave, boss and win coins are a
    // third of the spec's 6 + 3 / 35 / 120 (the user's call, 2026-11-16: runs paid too much); XP is the spec's.
    public class MetaEconomyTests
    {
        private const float WaveCoinsBase = 2f, WaveCoinsPer = 1f, BossCoins = 12f;
        private const float WaveXpBase = 14f, WaveXpPer = 5f, BossXp = 40f;
        private const float WinCoins = 40f, WinXp = 160f;
        private const float HardMul = 2f;
        private static readonly int[] ChestAt = { 3, 6, 10 };
        private static readonly int[] ChestCoins = { 70, 150, 300 };
        // Stats - Talent_DrawPath: step k (from 1) costs 10 x k, the whole 111-step path 62,160.
        private const int TalentStepCost = 10, TalentPathSteps = 111, TalentPathTotal = 62160;
        private const int XpBase = 120, XpStep = 70, LevelCoins = 40;

        private GameData _data;

        [OneTimeSetUp]
        public void Load() => _data = MimicTestData.Load();

        private UIManager FreshMeta() => MimicTestData.NewMeta();

        [TestCase(0, false)]
        [TestCase(0, true)]
        [TestCase(1, false)]
        [TestCase(1, true)]
        public void WaveAndWinRewardsFollowSpec(int chapter, bool hard)
        {
            var meta = FreshMeta();
            var ch = _data.Chapters[chapter];
            var tal = new TalentEffects();
            float k = ch.Reward * (hard ? HardMul : 1f);
            for (int w = 1; w <= ch.Waves.Count; w++)
            {
                bool boss = ch.Waves[w - 1].IsBoss;
                var r = meta.Chapters.WaveReward(ch, hard, w, boss, tal);
                Assert.AreEqual(JsMath.Round((WaveCoinsBase + WaveCoinsPer * w + (boss ? BossCoins : 0f)) * k), r.Coins, ch.Id + " wave " + w + " coins");
                Assert.AreEqual(JsMath.Round((WaveXpBase + WaveXpPer * w + (boss ? BossXp : 0f)) * k), r.Xp, ch.Id + " wave " + w + " xp");
            }
            var win = meta.Chapters.WinReward(ch, hard, tal);
            Assert.AreEqual(JsMath.Round(WinCoins * k), win.Coins, "win coins");
            Assert.AreEqual(JsMath.Round(WinXp * k), win.Xp, "win xp");
        }

        [Test]
        public void GreedyPurseRaisesCoinsOnly()
        {
            var meta = FreshMeta();
            var ch = _data.Chapters[0];
            var tal = new TalentEffects { Purse = 0.2f };
            var r = meta.Chapters.WaveReward(ch, false, 3, false, tal);
            Assert.AreEqual(JsMath.Round((WaveCoinsBase + WaveCoinsPer * 3) * ch.Reward * 1.2f), r.Coins);
            Assert.AreEqual(JsMath.Round((WaveXpBase + WaveXpPer * 3) * ch.Reward), r.Xp);
        }

        [Test]
        public void TalentPathHoldsEveryTalentMaxTimes()
        {
            foreach (var t in _data.Talents)
                Assert.AreEqual(t.Max, _data.TalentPath.FindAll(id => id == t.Id).Count, t.Id + " steps in the draw path");
            Assert.IsTrue(_data.TalentPath.TrueForAll(id => _data.TalentIndex(id) >= 0), "the draw path names an unknown talent");
        }

        // Every step costs more than the one before it, whatever talent it gives (Stats - Talent_DrawPath).
        [Test]
        public void TalentDrawsWalkThePathAtStepPrices()
        {
            var meta = FreshMeta();
            meta.Coins.Add(TalentPathTotal);
            var levels = new System.Collections.Generic.Dictionary<string, int>();
            int spent = 0;
            Assert.AreEqual(TalentPathSteps, _data.TalentPath.Count, "path length");
            for (int step = 0; step < _data.TalentPath.Count; step++)
            {
                string id = _data.TalentPath[step];
                levels.TryGetValue(id, out int lv);
                levels[id] = ++lv;
                int before = meta.Coins.Coins;
                Assert.IsTrue(meta.Talents.TryDraw(out var d), "step " + step + " not drawn");
                Assert.AreEqual(step, d.Step);
                Assert.AreEqual(id, d.Id, "step " + step + " talent");
                Assert.AreEqual(lv, d.Level, "step " + step + " level");
                Assert.AreEqual(TalentStepCost * (step + 1), d.Cost, "step " + step + " cost");
                Assert.AreEqual(before - d.Cost, meta.Coins.Coins, "step " + step + " coins");
                Assert.AreEqual(lv, meta.Talents.LevelOf(id));
                spent += d.Cost;
            }
            Assert.AreEqual(TalentPathTotal, spent, "whole path");
            Assert.AreEqual(0, meta.Coins.Coins, "coins left");
            Assert.IsFalse(meta.Talents.NextDraw().IsValid, "path should be used up");
            Assert.IsFalse(meta.Talents.TryDraw(out _), "drawn past the end");
            foreach (var t in _data.Talents) Assert.AreEqual(t.Max, meta.Talents.LevelOf(t.Id), t.Id + " should be maxed");
        }

        // DRAW X10 = ten DRAWs in a row: the same steps, levels and coins, from a fresh save and from one with
        // levels off the path; the whole path in tens leaves one step that X10 refuses (nothing spent).
        [Test]
        public void TalentDrawTenMatchesTenSingleDraws()
        {
            const int ten = 10;
            var single = FreshMeta();
            var many = FreshMeta();
            var odd = _data.Talents[_data.Talents.Count - 1];
            single.Save.Meta.Talents[odd.Id] = 2;
            many.Save.Meta.Talents[odd.Id] = 2;
            single.Coins.Add(TalentPathTotal);
            many.Coins.Add(TalentPathTotal);
            var drawn = new System.Collections.Generic.List<TalentDraw>();
            int rounds = 0;
            while (true)
            {
                many.Talents.NextDraws(ten, drawn);
                if (drawn.Count < ten) break;
                int price = TalentManager.TotalCost(drawn);
                Assert.IsTrue(many.Talents.TryDrawMany(ten, drawn), "X10 round " + rounds);
                Assert.AreEqual(ten, drawn.Count);
                Assert.AreEqual(price, TalentManager.TotalCost(drawn));
                for (int i = 0; i < ten; i++)
                {
                    Assert.IsTrue(single.Talents.TryDraw(out var d), "single " + i + " of round " + rounds);
                    Assert.AreEqual(d.Step, drawn[i].Step, "round " + rounds + " card " + i + " step");
                    Assert.AreEqual(d.Id, drawn[i].Id);
                    Assert.AreEqual(d.Level, drawn[i].Level);
                    Assert.AreEqual(d.Cost, drawn[i].Cost);
                }
                Assert.AreEqual(single.Coins.Coins, many.Coins.Coins, "coins after round " + rounds);
                foreach (var t in _data.Talents)
                    Assert.AreEqual(single.Talents.LevelOf(t.Id), many.Talents.LevelOf(t.Id), t.Id + " after round " + rounds);
                rounds++;
            }
            Assert.Greater(rounds, 0);
            int coins = many.Coins.Coins;
            Assert.IsFalse(many.Talents.TryDrawMany(ten, drawn), "X10 with fewer than ten left");
            Assert.AreEqual(0, drawn.Count);
            Assert.AreEqual(coins, many.Coins.Coins, "nothing spent");
        }

        [Test]
        public void TalentDrawTenNotDrawnWithoutCoins()
        {
            var meta = FreshMeta();
            var drawn = new System.Collections.Generic.List<TalentDraw>();
            meta.Talents.NextDraws(10, drawn);
            int price = TalentManager.TotalCost(drawn);
            meta.Coins.Add(price - 1);
            Assert.IsFalse(meta.Talents.TryDrawMany(10, drawn));
            Assert.AreEqual(0, drawn.Count);
            Assert.AreEqual(price - 1, meta.Coins.Coins);
            foreach (var t in _data.Talents) Assert.AreEqual(0, meta.Talents.LevelOf(t.Id), t.Id);
        }

        [Test]
        public void TalentNotDrawnWithoutCoins()
        {
            var meta = FreshMeta();
            var first = meta.Talents.NextDraw();
            meta.Coins.Add(first.Cost - 1);
            Assert.IsFalse(meta.Talents.CanAffordNextDraw);
            Assert.IsFalse(meta.Talents.TryDraw(out _));
            Assert.AreEqual(0, meta.Talents.LevelOf(first.Id));
            Assert.AreEqual(first.Cost - 1, meta.Coins.Coins);
        }

        // A save with levels off the path (bought in any order before the path existed) resumes at the
        // first step it has not reached.
        [Test]
        public void TalentDrawResumesAtTheFirstMissingStep()
        {
            var meta = FreshMeta();
            var last = _data.Talents[_data.Talents.Count - 1];
            meta.Save.Meta.Talents[last.Id] = last.Max;
            var next = meta.Talents.NextDraw();
            Assert.AreEqual(0, next.Step);
            Assert.AreEqual(_data.TalentPath[0], next.Id);
            meta.Save.Meta.Talents[_data.TalentPath[0]] = 1;
            Assert.AreEqual(1, meta.Talents.NextDraw().Step);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ChestsOpenAtWavesThreeSixTen(bool hard)
        {
            var meta = FreshMeta();
            var ch = _data.Chapters[1];
            float k = ch.Reward * (hard ? HardMul : 1f);
            for (int wave = 0; wave <= 10; wave++)
            {
                meta.Chapters.SetBest(ch, hard, wave, 0);
                for (int i = 0; i < ChestAt.Length; i++)
                {
                    var want = wave >= ChestAt[i] ? ChestState.Ready : ChestState.Locked;
                    Assert.AreEqual(want, meta.Chests.StateOf(ch, hard, i), "chest " + i + " at best wave " + wave);
                }
            }
            // The other mode's chests are separate.
            Assert.AreEqual(ChestState.Locked, meta.Chests.StateOf(ch, !hard, 0));
            for (int i = 0; i < ChestAt.Length; i++)
            {
                int before = meta.Coins.Coins;
                Assert.AreEqual(JsMath.Round(ChestCoins[i] * k), meta.Chests.TryOpen(ch, hard, i), "chest " + i + " coins");
                Assert.AreEqual(before + JsMath.Round(ChestCoins[i] * k), meta.Coins.Coins);
                Assert.AreEqual(ChestState.Opened, meta.Chests.StateOf(ch, hard, i));
                Assert.AreEqual(0, meta.Chests.TryOpen(ch, hard, i), "chest " + i + " opened twice");
            }
        }

        // The chest popup's OPEN opens every ready chest of the chapter and mode at once, and only those.
        [TestCase(false)]
        [TestCase(true)]
        public void OpenAllTakesEveryReadyChestOfTheChapter(bool hard)
        {
            var meta = FreshMeta();
            var ch = _data.Chapters[1];
            float k = ch.Reward * (hard ? HardMul : 1f);
            Assert.AreEqual(0, meta.Chests.TryOpenAll(ch, hard), "nothing ready");
            meta.Chapters.SetBest(ch, hard, ChestAt[1], 0);
            int before = meta.Coins.Coins;
            int want = JsMath.Round(ChestCoins[0] * k) + JsMath.Round(ChestCoins[1] * k);
            Assert.AreEqual(want, meta.Chests.TryOpenAll(ch, hard));
            Assert.AreEqual(before + want, meta.Coins.Coins);
            Assert.AreEqual(ChestState.Opened, meta.Chests.StateOf(ch, hard, 0));
            Assert.AreEqual(ChestState.Opened, meta.Chests.StateOf(ch, hard, 1));
            Assert.AreEqual(ChestState.Locked, meta.Chests.StateOf(ch, hard, 2));
            Assert.AreEqual(ChestState.Locked, meta.Chests.StateOf(ch, !hard, 0), "the other mode's chest was opened");
            Assert.AreEqual(0, meta.Chests.TryOpenAll(ch, hard), "opened twice");
            meta.Chapters.SetBest(ch, hard, ChestAt[2], 0);
            Assert.AreEqual(JsMath.Round(ChestCoins[2] * k), meta.Chests.TryOpenAll(ch, hard), "the last chest alone");
        }

        // Chapter 1's first round is 5 waves on Normal: its chests sit at the same shares of its waves (3/10, 6/10,
        // 10/10 -> 1, 3, 5). Its Nightmare is ten waves: 3, 6, 10.
        [Test]
        public void ShortChapterChestsOpenAtOneThreeFive()
        {
            var meta = FreshMeta();
            var ch = _data.Chapters[0];
            Assert.AreEqual(5, ch.Waves.Count);
            int[] at = { 1, 3, 5 };
            for (int i = 0; i < at.Length; i++) Assert.AreEqual(at[i], meta.Chests.ChestWave(ch, false, i), "chest " + i);
            for (int i = 0; i < ChestAt.Length; i++) Assert.AreEqual(ChestAt[i], meta.Chests.ChestWave(ch, true, i), "Nightmare chest " + i);
            meta.Chapters.SetBest(ch, false, 3, 0);
            Assert.AreEqual(ChestState.Ready, meta.Chests.StateOf(ch, false, 1));
            Assert.AreEqual(ChestState.Locked, meta.Chests.StateOf(ch, false, 2));
            Assert.AreEqual(2, meta.Chests.ReadyCount(ch, false));
            Assert.AreEqual(0, meta.Chests.ReadyCount(ch, true));
            meta.Chapters.SetBest(ch, true, 5, 0);
            Assert.AreEqual(ChestState.Ready, meta.Chests.StateOf(ch, true, 0));
            Assert.AreEqual(ChestState.Locked, meta.Chests.StateOf(ch, true, 1), "Nightmare's wave 5 opened the wave-6 chest");
        }

        [Test]
        public void LevelsNeedMoreXpAndPayCoins()
        {
            var meta = FreshMeta();
            for (int lv = 1; lv <= 5; lv++) Assert.AreEqual(XpBase + XpStep * (lv - 1), meta.Account.XpNeeded(lv), "xp for level " + lv);
            var ups = meta.Account.AddXp(XpBase + XpBase + XpStep);
            CollectionAssert.AreEqual(new[] { 2, 3 }, ups);
            Assert.AreEqual(3, meta.Account.Level);
            Assert.AreEqual(0, meta.Account.Xp);
            Assert.AreEqual(2 * LevelCoins, meta.Coins.Coins);
            // The Enemies open with no reveal (2026-11-13: the first-run guide reveals Equipment instead), and level 3 no
            // longer opens the Quests (2026-12-04: chapter 3 does).
            Assert.AreEqual(0, meta.Save.Meta.News.Count, "a level queued an unlock news");
            Assert.IsFalse(meta.Chapters.QuestsOpen, "level 3 opened the Quests");
        }

        // The unlock table (2026-12-04): the Quests tab and the AFK rewards open with chapter 3's first Normal win, which
        // queues their reveals once (the AFK rewards' since 2026-12-14): not chapters 1-2, not a loss, not chapter 3's
        // wave 5 (that opens chapter 4), not a second win.
        [Test]
        public void BeatingChapter3OpensTheQuestsAndAfk()
        {
            var gameOver = typeof(RunManager).GetMethod("GameOver", BindingFlags.Instance | BindingFlags.NonPublic);
            var run = MimicTestData.NewRun(_data, 11, out var meta);
            run.Feedback.Enabled = false;
            const int gateIndex = 2;
            Assert.AreEqual(gateIndex + 1, _data.Rules.Meta.QuestChapter, "Rules.Meta.QuestChapter is chapter 3");
            Assert.AreEqual(gateIndex + 1, _data.Rules.Afk.AfterChapter, "Rules.Afk.AfterChapter is chapter 3");
            int News(string id)
            {
                int n = 0;
                foreach (var item in meta.Save.Meta.News) if (item.Kind == NewsKind.Feature && item.Id == id) n++;
                return n;
            }
            int QuestNews() => News("quest");
            int AfkNews() => News(AfkManager.NewsId);

            for (int c = 0; c < gateIndex; c++)
            {
                run.NewRun(c, false);
                gameOver.Invoke(run, new object[] { true });
                Assert.IsFalse(meta.Chapters.QuestsOpen, "chapter " + (c + 1) + "'s win opened the Quests");
                Assert.IsFalse(meta.Afk.IsOpen, "chapter " + (c + 1) + "'s win opened the AFK rewards");
            }
            run.NewRun(gateIndex, false);
            gameOver.Invoke(run, new object[] { false });
            meta.Chapters.SetBest(_data.Chapters[gateIndex], false, _data.Chapters[gateIndex + 1].UnlockWave, 0);
            Assert.IsTrue(meta.Chapters.Unlocked(_data.Chapters[gateIndex + 1]), "chapter 4 is open");
            Assert.IsFalse(meta.Chapters.QuestsOpen, "chapter 3 lost opened the Quests");
            Assert.IsFalse(meta.Afk.IsOpen, "chapter 3 lost opened the AFK rewards");
            Assert.AreEqual(0, QuestNews());
            Assert.AreEqual(0, AfkNews());

            run.NewRun(gateIndex, false);
            gameOver.Invoke(run, new object[] { true });
            Assert.IsTrue(meta.Chapters.QuestsOpen);
            Assert.IsTrue(meta.Afk.IsOpen);
            Assert.AreEqual(1, QuestNews(), "chapter 3's win queued the Quests reveal");
            Assert.AreEqual(1, AfkNews(), "chapter 3's win queued the AFK rewards' reveal");

            run.NewRun(gateIndex, false);
            gameOver.Invoke(run, new object[] { true });
            Assert.AreEqual(1, QuestNews(), "a second win queued another");
            Assert.AreEqual(1, AfkNews(), "a second win queued another AFK reveal");
        }

        // The Encyclopedia: every star an item reaches pays ItemStarCoins once, collected by hand.
        [Test]
        public void ItemStarsPayOnceWhenCollected()
        {
            var meta = FreshMeta();
            var items = meta.Collection;
            const int star = 10;
            Assert.AreEqual(star, _data.Rules.Meta.ItemStarCoins);
            string a = _data.Items[0].Id, b = _data.Items[1].Id;

            items.NoteItem(a, 1);
            Assert.AreEqual(1, items.ItemStarsUnpaid(a), "found = 1 star");
            Assert.AreEqual(star, items.UnpaidCoins);
            items.NoteItem(a, 3);
            items.NoteItem(a, 2);
            Assert.AreEqual(3, items.ItemStarsUnpaid(a), "a new best pays every star it passed, a lower one nothing");
            Assert.AreEqual(0, meta.Coins.Coins, "nothing is paid until collected");

            Assert.AreEqual(3 * star, items.CollectItem(a));
            Assert.AreEqual(3 * star, meta.Coins.Coins);
            Assert.AreEqual(0, items.CollectItem(a), "collected twice");

            items.NoteItem(a, 4);
            items.NoteItem(b, 1);
            Assert.AreEqual(2, items.UnpaidItems);
            Assert.AreEqual(2 * star, items.CollectAllItems());
            Assert.AreEqual(5 * star, meta.Coins.Coins);
            Assert.AreEqual(0, items.UnpaidItems);
            Assert.AreEqual(0, items.CollectAllItems(), "nothing left");
        }

        // The Encyclopedia: every foe met pays FoeCoins once (a boss too), collected by hand, as the items' stars do.
        [Test]
        public void FoesMetPayOnceWhenCollected()
        {
            var meta = FreshMeta();
            var foes = meta.Collection;
            int pay = _data.Rules.Meta.FoeCoins;
            Assert.AreEqual(10, pay);
            string a = _data.Enemies[0].Id, b = _data.Enemies[1].Id, c = _data.Enemies[2].Id;

            Assert.IsFalse(foes.FoeUnpaid(a), "never met: nothing waits");
            foes.SeeFoe(a);
            foes.KillFoe(a, 5);
            Assert.IsTrue(foes.FoeUnpaid(a), "met");
            Assert.AreEqual(1, foes.UnpaidFoes, "kills add nothing to a foe met");
            Assert.AreEqual(pay, foes.UnpaidFoeCoins);
            Assert.AreEqual(0, meta.Coins.Coins, "nothing is paid until collected");

            Assert.AreEqual(pay, foes.CollectFoe(a));
            Assert.AreEqual(pay, meta.Coins.Coins);
            Assert.AreEqual(0, foes.CollectFoe(a), "collected twice");
            foes.KillFoe(a, 3);
            Assert.IsFalse(foes.FoeUnpaid(a), "killing it again pays nothing more");

            foes.KillFoe(b, 1);
            foes.SeeFoe(c);
            Assert.AreEqual(2, foes.UnpaidFoes);
            Assert.AreEqual(2 * pay, foes.CollectAllFoes());
            Assert.AreEqual(3 * pay, meta.Coins.Coins);
            Assert.AreEqual(0, foes.UnpaidFoes);
            Assert.AreEqual(0, foes.CollectAllFoes(), "nothing left");
            Assert.AreEqual(0, foes.UnpaidItems, "the items' rewards are their own");
        }

        // The game-over x2 pays every coin the run earned once more: only from chapter Meta.DoubleFromChapter on (2, the
        // user's call, 2026-12-03), only once the run is over, only once, and not at all when the run earned nothing.
        [Test]
        public void GameOverDoublePaysTheRunCoinsOnce()
        {
            var gameOver = typeof(RunManager).GetMethod("GameOver", BindingFlags.Instance | BindingFlags.NonPublic);
            var run = MimicTestData.NewRun(_data, 9, out var meta);
            run.Feedback.Enabled = false;
            int from = _data.Rules.Meta.DoubleFromChapter - 1;
            Assert.AreEqual(1, from, "from chapter 2 on");

            run.NewRun(from - 1, false);
            gameOver.Invoke(run, new object[] { true });
            Assert.Greater(run.Earned.Coins, 0, "a win pays coins");
            Assert.IsFalse(run.DoubleOffered, "offered before its chapter");
            Assert.IsFalse(run.DoubleCoins(), "doubled before its chapter");

            run.NewRun(from, false);
            Assert.IsFalse(run.DoubleCoins(), "doubled mid-run");
            gameOver.Invoke(run, new object[] { true });
            int wallet = meta.Coins.Coins, earned = run.Earned.Coins;
            Assert.Greater(earned, 0, "a win pays coins");
            Assert.IsTrue(run.DoubleOffered);
            Assert.IsTrue(run.DoubleCoins());
            Assert.IsTrue(run.Doubled);
            Assert.IsFalse(run.DoubleOffered, "offered once taken");
            Assert.AreEqual(wallet + earned, meta.Coins.Coins, "wallet");
            Assert.AreEqual(2 * earned, run.Earned.Coins, "the result screen's coins");
            Assert.IsFalse(run.DoubleCoins(), "doubled twice");
            Assert.AreEqual(wallet + earned, meta.Coins.Coins, "wallet after a second x2");

            run.NewRun(from, false);
            gameOver.Invoke(run, new object[] { false });
            Assert.IsFalse(run.Doubled, "the next run's game over starts undoubled");
            Assert.AreEqual(0, run.Earned.Coins);
            Assert.IsFalse(run.DoubleCoins(), "doubled nothing");
        }

        // Nightmare opens on every chapter with chapter 5's first Normal win (the unlock table, 2026-12-04; chapter 4 from
        // 2026-11-20), which queues the menu's one reveal on chapter 5: not a loss, not another chapter's win, not a second
        // win, not a Nightmare win.
        [Test]
        public void BeatingChapter5OpensNightmareEverywhere()
        {
            var gameOver = typeof(RunManager).GetMethod("GameOver", BindingFlags.Instance | BindingFlags.NonPublic);
            var run = MimicTestData.NewRun(_data, 11, out var meta);
            run.Feedback.Enabled = false;
            const int gateIndex = 4;
            var gate = _data.Chapters[gateIndex];
            Assert.AreEqual(gateIndex + 1, _data.Rules.Meta.HardChapter, "Rules.Meta.HardChapter is chapter 5");
            Assert.AreSame(gate, meta.Chapters.HardGate);
            int HardNews()
            {
                int n = 0;
                foreach (var item in meta.Save.Meta.News) if (item.Kind == NewsKind.Hard) n++;
                return n;
            }
            bool AnyOpen()
            {
                for (int i = 0; i < _data.Chapters.Count; i++) if (meta.Chapters.HardOpen(_data.Chapters[i])) return true;
                return false;
            }

            for (int c = 0; c < gateIndex; c++)
            {
                run.NewRun(c, false);
                gameOver.Invoke(run, new object[] { true });
                Assert.IsFalse(run.AnnouncesHard, "chapter " + (c + 1) + "'s win announced Nightmare");
            }
            run.NewRun(gateIndex, false);
            gameOver.Invoke(run, new object[] { false });
            Assert.IsFalse(AnyOpen(), "chapters 1-4 won and chapter 5 lost opened a Nightmare");
            Assert.AreEqual(0, HardNews());

            run.NewRun(gateIndex, false);
            gameOver.Invoke(run, new object[] { true });
            Assert.IsTrue(run.AnnouncesHard);
            for (int i = 0; i < _data.Chapters.Count; i++)
                Assert.IsTrue(meta.Chapters.HardOpen(_data.Chapters[i]), _data.Chapters[i].Id + "'s Nightmare is shut");
            Assert.IsTrue(meta.Account.HasNews(NewsKind.Hard, gate.Id), "chapter 5's win queued the Nightmare reveal");
            Assert.AreEqual(1, HardNews());

            run.NewRun(gateIndex, false);
            gameOver.Invoke(run, new object[] { true });
            Assert.IsFalse(run.AnnouncesHard);
            run.NewRun(0, true);
            gameOver.Invoke(run, new object[] { true });
            Assert.IsFalse(run.AnnouncesHard);
            if (_data.Chapters.Count > gateIndex + 1)
            {
                run.NewRun(gateIndex + 1, false);
                gameOver.Invoke(run, new object[] { true });
                Assert.IsFalse(run.AnnouncesHard, "a loop chapter's first win announced Nightmare again");
            }
            Assert.AreEqual(1, HardNews(), "a second win, a Nightmare win or a later chapter queued another");
        }

        // With no gate (Rules.Meta.HardChapter 0, the demo): a chapter's first Normal win opens its Nightmare; the
        // save's first one queues the menu's reveal for it, once: not a loss, not a second win, not a Nightmare win, not
        // a later chapter's first win (no guide holds the reveal here).
        [Test]
        public void WithNoGateFirstNormalWinQueuesTheNightmareReveal()
        {
            int gateWas = _data.Rules.Meta.HardChapter;
            _data.Rules.Meta.HardChapter = 0;
            try { FirstNormalWinOpensItsOwnNightmare(); }
            finally { _data.Rules.Meta.HardChapter = gateWas; }
        }

        private void FirstNormalWinOpensItsOwnNightmare()
        {
            var gameOver = typeof(RunManager).GetMethod("GameOver", BindingFlags.Instance | BindingFlags.NonPublic);
            var run = MimicTestData.NewRun(_data, 11, out var meta);
            run.Feedback.Enabled = false;
            var ch = _data.Chapters[0];
            Assert.IsNull(meta.Chapters.HardGate);
            int HardNews()
            {
                int n = 0;
                foreach (var item in meta.Save.Meta.News) if (item.Kind == NewsKind.Hard) n++;
                return n;
            }

            run.NewRun(0, false);
            gameOver.Invoke(run, new object[] { false });
            Assert.IsFalse(meta.Chapters.HardOpen(ch));
            Assert.AreEqual(0, HardNews(), "a loss opened nothing");

            run.NewRun(0, false);
            gameOver.Invoke(run, new object[] { true });
            Assert.IsTrue(run.AnnouncesHard);
            Assert.IsTrue(meta.Chapters.HardOpen(ch));
            Assert.IsTrue(meta.Account.HasNews(NewsKind.Hard, ch.Id), "the first win queued its Nightmare's reveal");
            Assert.AreEqual(1, HardNews());

            run.NewRun(0, false);
            gameOver.Invoke(run, new object[] { true });
            Assert.IsFalse(run.AnnouncesHard);
            run.NewRun(0, true);
            gameOver.Invoke(run, new object[] { true });
            Assert.IsFalse(run.AnnouncesHard);
            Assert.AreEqual(1, HardNews(), "a second win or a Nightmare win queued another");

            var next = _data.Chapters[1];
            run.NewRun(1, false);
            gameOver.Invoke(run, new object[] { true });
            Assert.IsTrue(meta.Chapters.HardOpen(next), "a later chapter's first win still opens its Nightmare");
            Assert.IsFalse(run.AnnouncesHard, "a later chapter's Nightmare opens unsaid");
            Assert.AreEqual(1, HardNews(), "a later chapter's first win queued a reveal");
        }

        // A save from before chapters 5 and 6 (2026-12-08) holds the Play tab's chapter as an index in the order of then:
        // the four authored chapters, then their loops. It is read as that chapter's id, wherever it sits now; a pick is
        // saved by id.
        [Test]
        public void LegacySelectedIndexMeansTheChapterOfThen()
        {
            Assert.AreEqual("crypt", ChapterManager.LegacyId(0));
            Assert.AreEqual("lair", ChapterManager.LegacyId(3));
            Assert.AreEqual("crypt_2", ChapterManager.LegacyId(4));
            Assert.AreEqual("lair_2", ChapterManager.LegacyId(7));
            Assert.AreEqual("crypt_3", ChapterManager.LegacyId(8));

            var save = new SaveFile();
            save.Meta.SelectedChapter = 7;
            var meta = MimicTestData.NewMeta(save);
            Assert.AreEqual("lair_2", _data.Chapters[meta.Chapters.Selected].Id, "old index 7 is the second Lair");

            meta.Chapters.Select(2, false);
            Assert.AreEqual(_data.Chapters[2].Id, save.Meta.SelectedChapterId);
            Assert.AreEqual(2, meta.Chapters.Selected);
            Assert.AreEqual(0, FreshMeta().Chapters.Selected, "a new save starts on chapter 1");
        }

        // A chapter the save has a record of stays open, whatever opens it now (2026-12-08: the loops moved behind the
        // new chapters 5 and 6).
        [Test]
        public void PlayedChapterStaysOpen()
        {
            var meta = FreshMeta();
            var loop = _data.Chapters[_data.Authored];
            Assert.IsFalse(string.IsNullOrEmpty(loop.UnlockChapter));
            Assert.IsFalse(meta.Chapters.Unlocked(loop), loop.Id + " open on a new save");
            meta.Chapters.SetBest(loop, false, 1, 0);
            Assert.IsTrue(meta.Chapters.Unlocked(loop), "a played chapter shut again");

            var hardOnly = FreshMeta();
            hardOnly.Chapters.SetBest(loop, true, 2, 0);
            Assert.IsTrue(hardOnly.Chapters.Unlocked(loop), "a chapter played on Nightmare shut again");
        }

        // With a gate, Nightmare is open for a Normal win of the gate or a later chapter, or once any Nightmare was played:
        // a save keeps the Nightmare it had when the gate moves on (2026-12-08). A win before the gate opens nothing.
        [Test]
        public void NightmareStaysOpenPastTheGate()
        {
            var probe = FreshMeta();
            var gate = probe.Chapters.HardGate;
            Assert.IsNotNull(gate, "Rules.Meta.HardChapter is a chapter number");
            int at = _data.ChapterIndex(gate.Id);
            Assert.Greater(_data.Chapters.Count, at + 1);
            var first = _data.Chapters[0];
            Assert.IsFalse(probe.Chapters.HardOpen(first));

            var before = FreshMeta();
            before.Chapters.SetBest(_data.Chapters[at - 1], false, 10, 1);
            Assert.IsFalse(before.Chapters.HardOpen(first), "a win before the gate opened Nightmare");
            Assert.IsFalse(before.Chapters.OpensHard(_data.Chapters[at - 1]));

            var later = FreshMeta();
            later.Chapters.SetBest(_data.Chapters[at + 1], false, 10, 1);
            Assert.IsTrue(later.Chapters.HardOpen(first), "a win past the gate left Nightmare shut");
            Assert.IsTrue(later.Chapters.OpensHard(_data.Chapters[at + 1]));
            Assert.IsTrue(later.Chapters.AnyHardOpen);

            var played = FreshMeta();
            played.Chapters.SetBest(first, true, 3, 0);
            Assert.IsTrue(played.Chapters.HardOpen(_data.Chapters[1]), "a save that played Nightmare lost it");
        }
    }
}
