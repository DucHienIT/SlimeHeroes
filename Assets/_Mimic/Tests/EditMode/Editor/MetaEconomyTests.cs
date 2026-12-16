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
            float k = ch.Reward * (hard ? HardMul : 1f);
            for (int w = 1; w <= ch.Waves.Count; w++)
            {
                bool boss = ch.Waves[w - 1].IsBoss;
                var r = meta.Chapters.WaveReward(ch, hard, w, boss);
                Assert.AreEqual(JsMath.Round((WaveCoinsBase + WaveCoinsPer * w + (boss ? BossCoins : 0f)) * k), r.Coins, ch.Id + " wave " + w + " coins");
                Assert.AreEqual(JsMath.Round((WaveXpBase + WaveXpPer * w + (boss ? BossXp : 0f)) * k), r.Xp, ch.Id + " wave " + w + " xp");
            }
            var win = meta.Chapters.WinReward(ch, hard);
            Assert.AreEqual(JsMath.Round(WinCoins * k), win.Coins, "win coins");
            Assert.AreEqual(JsMath.Round(WinXp * k), win.Xp, "win xp");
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
            // The Enemies open with no reveal (2026-11-13).
            Assert.AreEqual(0, meta.Save.Meta.News.Count, "a level queued an unlock news");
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
