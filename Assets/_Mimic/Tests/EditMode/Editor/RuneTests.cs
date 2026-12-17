using System.Collections.Generic;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEditor;

namespace Mimic.Tests
{
    // The runes (RuneManager, 2026-12-15): the tab opens with chapter 2's first win and gives a gift as its reveal lands;
    // a rune is bought for coins at a climbing price; three of a kind and tier fuse into one of the next; slots open with
    // the account level and hold one rune of each kind; the runes in the open slots go into a run and stay with its save.
    public class RuneTests
    {
        private const int Seed = 7;

        private GameData _data;
        private RuneTableAsset _table;

        [OneTimeSetUp]
        public void Load()
        {
            _data = MimicTestData.Load();
            _table = AssetDatabase.LoadAssetAtPath<RuneTableAsset>(MetaRig.RunesPath);
            Assert.IsNotNull(_table, "no rune table at " + MetaRig.RunesPath);
        }

        // A meta past the reveal, with chapters 1 to `beaten` won, and these runes in the bag.
        private UIManager Meta(int beaten, params string[] bag)
        {
            var meta = MimicTestData.NewMeta();
            meta.Save.Meta.RunesShown = true;
            Beat(meta, beaten);
            for (int i = 0; i < bag.Length; i += 2) meta.Save.Meta.Runes[bag[i]] = int.Parse(bag[i + 1]);
            return meta;
        }

        // Chapters 1 to `chapters` won on Normal.
        private void Beat(UIManager meta, int chapters)
        {
            for (int i = 0; i < chapters; i++) meta.Chapters.SetBest(_data.Chapters[i], false, _data.Chapters[i].Waves.Count, 1);
        }

        [Test]
        public void EveryRuneHasSixRisingTiersAndItsArt()
        {
            var art = AssetDatabase.LoadAssetAtPath<UiArt>("Assets/_Mimic/Prefabs/UI/UiArt.asset");
            Assert.Greater(_table.Runes.Count, 0, "no runes");
            var ids = new HashSet<string>();
            foreach (var r in _table.Runes)
            {
                Assert.IsTrue(ids.Add(r.Id), "rune id twice: " + r.Id);
                Assert.AreEqual(RuneTableAsset.Tiers, r.Values.Count, r.Id + " tiers");
                for (int t = 1; t < r.Values.Count; t++) Assert.Greater(r.Values[t], r.Values[t - 1], r.Id + " tier " + (t + 1));
                Assert.IsNotEmpty(r.Name, r.Id + " name");
                StringAssert.Contains("{v}", r.Effect, r.Id + " effect");
                Assert.IsNotNull(art.RuneGlyph(r.Id), r.Id + " glyph");
            }
            for (int t = 0; t < RuneTableAsset.Tiers; t++) Assert.IsNotNull(art.RuneStone(t), "stone of tier " + (t + 1));
            Assert.IsNotNull(_table.Find(_table.GiftId), "the gift rune is not in the table");
            Assert.AreEqual(RuneTableAsset.Tiers, _table.BuyTiers.Count, "a buy weight per tier");
        }

        [Test]
        // The user's call, 2026-12-16: after the second run (it opened with chapter 2's first win until then).
        public void TheTabOpensAfterTheSecondRunAndItsRevealGivesTheGift()
        {
            var meta = MimicTestData.NewMeta();
            var runes = meta.Runes;
            Assert.IsFalse(runes.Open, "open on a fresh save");
            meta.Chapters.CountRun();
            Beat(meta, 2);
            Assert.IsFalse(runes.Open, "open after one run, even one that won chapters");
            meta.Chapters.CountRun();
            Assert.IsTrue(runes.Open, "not open after the second run");
            Assert.IsTrue(runes.RevealDue, "no reveal due");
            Assert.IsFalse(runes.HasNews, "a red dot before the reveal");
            runes.MarkShown();
            Assert.IsFalse(runes.RevealDue);
            Assert.AreEqual(1, runes.Count(_table.GiftId, 0), "the gift");
            Assert.IsTrue(runes.HasNews, "the gift waits for a slot: no red dot");
            runes.MarkShown();
            Assert.AreEqual(1, runes.Count(_table.GiftId, 0), "the gift given twice");
        }

        [Test]
        public void ARevealedTabStaysOpen()
        {
            var meta = MimicTestData.NewMeta();
            meta.Save.Meta.RunesShown = true;
            Assert.IsTrue(meta.Runes.Open, "a save revealed when it opened with chapter 2's win lost its tab");
            Assert.IsFalse(meta.Runes.RevealDue);
        }

        [Test]
        public void ARuneCostsAClimbingPrice()
        {
            var meta = Meta(0);
            var runes = meta.Runes;
            int first = _table.Price(0);
            Assert.AreEqual(first, runes.Price);
            Assert.IsFalse(runes.TryBuy(new Rng(Seed), out _, out _), "bought with no coins");
            meta.Coins.Add(first * 10);
            int before = meta.Coins.Coins;
            Assert.IsTrue(runes.TryBuy(new Rng(Seed), out var def, out int tier));
            Assert.IsNotNull(def);
            Assert.AreEqual(before - first, meta.Coins.Coins, "paid");
            Assert.AreEqual(1, runes.Count(def.Id, tier), "in the bag");
            Assert.AreEqual(_table.Price(1), runes.Price, "the next one");
            Assert.GreaterOrEqual(_table.Price(1), first, "the price went down");
            Assert.AreEqual(1, meta.Save.Meta.RunesBought);
        }

        [Test]
        public void ThreeOfAKindFuseIntoTheNextTier()
        {
            var meta = Meta(0, "power:0", "2");
            var runes = meta.Runes;
            Assert.IsFalse(runes.CanFuse("power", 0), "two fuse");
            Assert.IsFalse(runes.Fuse("power", 0));
            meta.Save.Meta.Runes["power:0"] = 4;
            Assert.IsTrue(runes.Fuse("power", 0));
            Assert.AreEqual(1, runes.Count("power", 0));
            Assert.AreEqual(1, runes.Count("power", 1));
        }

        [Test]
        public void FuseAllCarriesUpTheTiers()
        {
            var meta = Meta(0, "power:0", "10", "life:4", "3", "luck:5", "5");
            var made = new List<RuneManager.Stack>();
            // power 10 x T1 -> 1 left + 3 x T2 -> 1 x T3; life 3 x T5 -> 1 x T6; luck is top tier: it never fuses
            Assert.AreEqual(5, meta.Runes.FuseAll(made));
            Assert.AreEqual(1, meta.Runes.Count("power", 0));
            Assert.AreEqual(0, meta.Runes.Count("power", 1));
            Assert.AreEqual(1, meta.Runes.Count("power", 2));
            Assert.AreEqual(1, meta.Runes.Count("life", 5));
            Assert.AreEqual(5, meta.Runes.Count("luck", 5));
            Assert.IsFalse(meta.Runes.AnyFuse);
            Assert.AreEqual(0, meta.Runes.FuseAll(made));
        }

        [Test]
        // The slots open with chapter wins since the account level went (2026-12-16).
        public void SlotsOpenWithChapterWinsAndHoldOneOfAKind()
        {
            var meta = Meta(0, "power:0", "1", "power:1", "1", "life:0", "1", "luck:0", "1");
            var runes = meta.Runes;
            int open = 0;
            for (int i = 0; i < runes.SlotCount; i++) if (_table.SlotChapter(i) <= 0) open++;
            Assert.AreEqual(open, runes.OpenSlots, "slots with no chapter won");
            Assert.AreEqual(2, open, "two slots to start with (the table)");

            Assert.IsTrue(runes.TryEquip("power", 0));
            Assert.AreEqual(0, runes.SlotOf("power"));
            // the better one takes its kind's slot, the old one goes back
            Assert.IsTrue(runes.TryEquip("power", 1));
            Assert.AreEqual(0, runes.SlotOf("power"));
            Assert.IsTrue(runes.Slotted(0, out _, out int tier));
            Assert.AreEqual(1, tier);
            Assert.AreEqual(1, runes.Count("power", 0), "the old one is back in the bag");
            Assert.IsTrue(runes.TryEquip("life", 0));
            Assert.IsFalse(runes.TryEquip("luck", 0), "a third rune in two slots");
            Assert.IsFalse(runes.HasFreeSlot);

            Beat(meta, _table.SlotChapter(2));
            Assert.IsTrue(runes.TryEquip("luck", 0), "the third slot did not open with its chapter's win");
            Assert.AreEqual(2, runes.SlotOf("luck"));

            runes.Unequip(1);
            Assert.AreEqual(-1, runes.SlotOf("life"));
            Assert.AreEqual(1, runes.Count("life", 0));
        }

        [Test]
        public void TheSlottedRunesGoIntoTheRunAndStayWithItsSave()
        {
            var meta = Meta(_table.SlotChapter(_table.SlotCount - 1), "power:2", "1", "life:1", "1", "luck:3", "1", "fury:0", "1");
            var runes = meta.Runes;
            Assert.IsTrue(runes.TryEquip("power", 2));
            Assert.IsTrue(runes.TryEquip("life", 1));
            Assert.IsTrue(runes.TryEquip("luck", 3));
            Assert.IsTrue(runes.TryEquip("fury", 0));
            var power = _table.Find("power");
            var life = _table.Find("life");
            var luck = _table.Find("luck");
            var fury = _table.Find("fury");

            var run = MimicTestData.NewRun(_data, meta, Seed);
            run.Feedback.Enabled = false;
            run.NewRun(0, false);
            Assert.AreEqual(power.Value(2), run.Runes.Damage, 1e-5f);
            Assert.AreEqual(JsMath.Round(_data.Rules.Mimic.Hp * (1f + life.Value(1))), run.MaxHp, "max HP");
            Assert.AreEqual(luck.Value(3), run.CritChance, 1e-5f, "crit chance");
            Assert.AreEqual(_data.Rules.Combat.CritBase + fury.Value(0), run.CritMul, 1e-5f, "crit damage");
            var def = _data.Items.Find(d => d.Id != "hammer" && d.At(ItemStat.Dmg, 1, _data.Rules) > 0f);
            var item = run.MakeItem(def.Id, 1);
            float plain = def.At(ItemStat.Dmg, 1, _data.Rules) * item.DmgMul;
            Assert.AreEqual(plain * (1f + power.Value(2)), run.Combat.Items.ItemDamage(item), 1e-3f, "item damage");

            // a run continued keeps what it began with, whatever the slots hold now
            runes.Unequip(runes.SlotOf("power"));
            string json = JsonConvert.SerializeObject(meta.Save.File, MimicTestData.SaveSettings);
            var loaded = JsonConvert.DeserializeObject<SaveFile>(json, MimicTestData.SaveSettings);
            var copy = MimicTestData.NewRun(_data, MimicTestData.NewMeta(loaded), Seed + 1);
            copy.Feedback.Enabled = false;
            Assert.IsTrue(copy.ResumeRun());
            Assert.AreEqual(power.Value(2), copy.Runes.Damage, 1e-5f, "the resumed run lost its runes");
            Assert.AreEqual(run.MaxHp, copy.MaxHp);
        }

        [Test]
        public void ARunWithNoRunesPlaysAsBefore()
        {
            var meta = MimicTestData.NewMeta();
            var run = MimicTestData.NewRun(_data, meta, Seed);
            run.Feedback.Enabled = false;
            run.NewRun(0, false);
            Assert.AreEqual(_data.Rules.Mimic.Hp, run.MaxHp);
            Assert.AreEqual(0f, run.CritChance);
            Assert.AreEqual(_data.Rules.Combat.CritBase, run.CritMul);
        }
    }
}
