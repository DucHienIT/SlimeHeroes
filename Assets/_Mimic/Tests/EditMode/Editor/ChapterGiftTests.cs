using NUnit.Framework;

namespace Mimic.Tests
{
    // Every run of a chapter from chapter 2 on brings the item its round names (ChapterDef.Gifts; the user's calls,
    // 2026-11-19 and 2026-11-20): in its place at once. The first time an item is given it is introduced: up unseen until
    // the HUD shows it ("NEW ITEM!"), then down into its place; every later gift of it comes in silently. Each loop of a
    // chapter is a round of its own (its next gift). Either mode; never in chapter 1.
    public class ChapterGiftTests
    {
        private const int Seed = 11;

        private GameData _data;

        [OneTimeSetUp]
        public void Load() => _data = MimicTestData.Load();

        private RunManager NewRun(out UIManager meta)
        {
            var run = MimicTestData.NewRun(_data, Seed, out meta);
            run.Feedback.Enabled = false;
            return run;
        }

        private static void Tick(RunManager run, float seconds)
        {
            for (float t = 0f; t < seconds; t += GreedyBot.Step) run.Tick(GreedyBot.Step);
        }

        // The belly's items, then the shelf's (a gift with no room in the belly lies there, as do the kit's loose items).
        private static System.Collections.Generic.List<ItemInstance> Owned(RunManager run)
        {
            var list = new System.Collections.Generic.List<ItemInstance>(run.Bag.Items);
            list.AddRange(MimicTestData.FloorItems(run));
            return list;
        }

        private static bool Holds(RunManager run, string id, bool waiting)
        {
            foreach (var it in Owned(run)) if (it.Id == id && it.InBanner == waiting) return true;
            return false;
        }

        private static int Count(RunManager run, string id)
        {
            int n = 0;
            foreach (var it in Owned(run)) if (it.Id == id) n++;
            return n;
        }

        private static bool AnyWaiting(RunManager run)
        {
            foreach (var it in Owned(run)) if (it.InBanner) return true;
            return false;
        }

        [Test]
        public void ChapterOneBringsNone()
        {
            var run = NewRun(out var meta);
            run.NewRun(0, false);
            Assert.IsNull(run.ChapterGift);
        }

        // Chapter 2 on, each authored chapter's own round gives an item; every gift named is an item.
        [Test]
        public void EveryChapterFromTheSecondHasAGift()
        {
            for (int i = 1; i < _data.Authored; i++)
                Assert.IsNotNull(_data.Chapters[i].Gift, _data.Chapters[i].Name + " gives nothing");
            foreach (var ch in _data.Chapters)
                foreach (var id in ch.Gifts)
                    Assert.IsTrue(string.IsNullOrEmpty(id) || _data.HasItem(id), ch.Name + "'s gift " + id + " is not an item");
        }

        // Round k takes the list's place k, over and over; an empty place gives nothing.
        [Test]
        public void ARoundsGiftIsItsPlaceInTheListOverAndOver()
        {
            var ch = new ChapterDef { Gifts = new System.Collections.Generic.List<string> { "a", "", "b" } };
            string[] want = { "a", null, "b", "a", null, "b", "a" };
            for (int k = 0; k < want.Length; k++)
            {
                ch.Loop = k;
                Assert.AreEqual(want[k], ch.Gift, "round " + (k + 1));
            }
            ch.Gifts.Clear();
            Assert.IsNull(ch.Gift);
        }

        [Test]
        public void EveryRunOfAChapterBringsItsGiftIntroducedOnlyTheFirstTime([Values(1, 2, 3)] int chapter)
        {
            string id = _data.Chapters[chapter].Gift;
            Assert.IsNotNull(id, "chapter " + (chapter + 1) + " gives nothing");
            var run = NewRun(out var meta);
            run.ChapterGiftsOff = true;
            run.NewRun(chapter, false);
            int kit = Count(run, id);
            run.ChapterGiftsOff = false;

            run.NewRun(chapter, false);
            var gift = run.ChapterGift;
            Assert.IsNotNull(gift, "the first run did not introduce its gift");
            Assert.AreEqual(id, gift.Id);
            Assert.AreEqual(1, gift.Star);
            Assert.AreEqual(kit + 1, Count(run, id));
            Assert.IsTrue(gift.InBag || MimicTestData.FloorItems(run).Contains(gift), "the gift lies nowhere");
            Assert.IsTrue(gift.InBanner && gift.FromShowcase, "the gift is not waiting up unseen");
            Assert.IsTrue(meta.Save.Meta.GiftsShown.Contains(id), "the introduction is not kept");
            bool saved = false;
            foreach (var o in meta.Save.File.Run.Items) saved |= o.Id == gift.Id;
            foreach (var o in meta.Save.File.Run.Floor) saved |= o.Id == gift.Id;
            Assert.IsTrue(saved, "the prep save does not hold the gift");

            // Again, either mode: given, silently.
            for (int n = 0; n < 2; n++)
            {
                run.NewRun(chapter, n == 1);
                Assert.IsNull(run.ChapterGift, "run " + (n + 2) + " introduced it again");
                Assert.AreEqual(kit + 1, Count(run, id), "run " + (n + 2) + " was not given it");
                Assert.IsFalse(AnyWaiting(run), "a silent gift waits up");
            }
        }

        // Every chapter of every loop in play order: its round's gift, introduced when it is the item's first.
        [Test]
        public void EachLoopBringsItsRoundsGift()
        {
            var run = NewRun(out var meta);
            var shown = meta.Save.Meta.GiftsShown;
            for (int i = 1; i < _data.Chapters.Count; i++)
            {
                var ch = _data.Chapters[i];
                if (ch.Loop > 0)
                {
                    var src = _data.Chapters[_data.ChapterIndex(ch.Source)];
                    string want = src.Gifts.Count == 0 ? null : src.Gifts[ch.Loop % src.Gifts.Count];
                    Assert.AreEqual(string.IsNullOrEmpty(want) ? null : want, ch.Gift, ch.Name + " is not its round's gift");
                }
                string id = ch.Gift;
                bool first = id != null && !shown.Contains(id);
                run.NewRun(i, false);
                if (first)
                {
                    Assert.IsNotNull(run.ChapterGift, ch.Name + " did not introduce " + id);
                    Assert.AreEqual(id, run.ChapterGift.Id);
                }
                else Assert.IsNull(run.ChapterGift, ch.Name + " introduced " + (run.ChapterGift != null ? run.ChapterGift.Id : "") + " again");
            }
            for (int i = 1; i < _data.Chapters.Count; i++)
            {
                string id = _data.Chapters[i].Gift;
                if (id != null) Assert.IsTrue(shown.Contains(id), id + " was never introduced");
            }
        }

        // The Bot Lab's runs bring none.
        [Test]
        public void GiftsOffBringsNone()
        {
            var run = NewRun(out _);
            run.ChapterGiftsOff = true;
            run.NewRun(1, false);
            Assert.IsNull(run.ChapterGift);
        }

        [Test]
        public void ShownGiftStandsTheRunStillThenComesDown()
        {
            var run = NewRun(out _);
            run.NewRun(1, false);
            var gift = run.ChapterGift;
            run.Feedback.Enabled = true;
            run.Feedback.Clear();
            run.ShowChapterGift();
            Assert.AreSame(gift, run.Showcase, "the showcase did not open on the gift");
            Assert.IsTrue(run.StandsStill);
            Assert.IsNull(run.ChapterGift);
            bool banner = false;
            for (int i = 0; i < run.Feedback.Count; i++)
                banner |= run.Feedback[i].Kind == FxKind.Banner && run.Feedback[i].Code == (int)BannerKind.NewItem && run.Feedback[i].Item == gift;
            Assert.IsTrue(banner, "no NEW ITEM banner for the HUD");

            run.CloseShowcase();
            Assert.IsNull(run.Showcase);
            Assert.IsFalse(gift.InBanner);
            Assert.IsTrue(gift.FromBanner && gift.Fly > 0f, "the gift does not fly down");
            Tick(run, ItemInstance.EvolveFlyTime + 0.1f);
            Assert.IsFalse(gift.FromBanner, "the gift never landed");
        }

        // With no HUD (a bot run) the gift waits past the walk in, then comes down by itself and is shown no more.
        [Test]
        public void UnshownGiftComesDownByItself()
        {
            var run = NewRun(out _);
            run.NewRun(1, false);
            var gift = run.ChapterGift;
            Tick(run, 1.5f);
            Assert.AreSame(gift, run.ChapterGift, "the gift stopped waiting before the walk in was over");
            Tick(run, 5f);
            Assert.IsNull(run.ChapterGift);
            Assert.IsFalse(gift.InBanner || gift.FromBanner, "the gift never came down");
            run.ShowChapterGift();
            Assert.IsNull(run.Showcase, "a gift that came down showed");
        }

        // The cheat introduces one any time in prep, even in chapter 1 and once introduced already, and keeps no
        // introduction.
        [Test]
        public void CheatGivesOneInAnyPrep()
        {
            var run = NewRun(out var meta);
            run.NewRun(0, false);
            Assert.IsNull(run.ChapterGift);
            run.CheatChapterGift();
            Assert.IsNotNull(run.ChapterGift);
            Assert.AreEqual(0, run.ChapterGift.Def.Chapter);
            Assert.IsTrue(run.ChapterGift.InBanner);
            Assert.AreEqual(0, meta.Save.Meta.GiftsShown.Count, "the cheat kept an introduction");

            run.NewRun(1, false);
            run.NewRun(1, false);
            Assert.IsNull(run.ChapterGift);
            run.CheatChapterGift();
            Assert.IsNotNull(run.ChapterGift, "no cheat gift once introduced");
            Assert.AreEqual(_data.Chapters[1].Gift, run.ChapterGift.Id);
        }

        // An app closed before the gift showed: the continued run has it in place, not waiting.
        [Test]
        public void AContinuedRunHasTheGiftInPlace()
        {
            var run = NewRun(out _);
            run.NewRun(1, false);
            string id = run.ChapterGift.Id;
            Assert.IsTrue(run.ResumeRun());
            Assert.IsNull(run.ChapterGift);
            Assert.IsTrue(Holds(run, id, false), "the continued run lost the gift");
        }
    }
}
