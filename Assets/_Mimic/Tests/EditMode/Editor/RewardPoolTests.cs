using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace Mimic.Tests
{
    // What a reward card or a drop may hand out (the user's calls, 2026-11-12): chapter 1 keeps to the plain mutations
    // (MutationDef.Chapter, RunManager.RollReward), and a booster of one role only (the Anvil Warrior, the Bullseye
    // Ranger, the Spellbook Mage) is not handed out while the belly holds no item it would buff
    // (RunManager.BoostsNothing: cards, drops, the gift). And how a picked item card's item gets to its place: the shelf.
    public class RewardPoolTests
    {
        private const int Seed = 47;
        private const int Rolls = 300;

        private static readonly MethodInfo RollReward =
            typeof(RunManager).GetMethod("RollReward", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo RollDrop =
            typeof(LootManager).GetMethod("Roll", BindingFlags.Instance | BindingFlags.NonPublic);

        private GameData _data;

        [OneTimeSetUp]
        public void Load() => _data = MimicTestData.Load();

        private RunManager NewRun(int chapter, int seed)
        {
            var run = MimicTestData.NewRun(_data, seed, out _);
            run.Feedback.Enabled = false;
            run.NewRun(chapter, false);
            return run;
        }

        [Test]
        public void EveryMutationHasAChapter()
        {
            foreach (var m in _data.Mutations)
                Assert.That(m.Chapter, Is.InRange(0, _data.Chapters.Count - 1), m.Id + ": first chapter out of range");
        }

        // No mutation card before its chapter; from chapter 2 on, the later ones do show up.
        [Test]
        public void MutationsWaitForTheirChapter([Values(0, 1, 2, 3)] int chapter)
        {
            var run = NewRun(chapter, Seed + chapter);
            var seen = new HashSet<string>();
            for (int i = 0; i < Rolls; i++)
            {
                RollReward.Invoke(run, null);
                foreach (var c in run.Rewards)
                {
                    if (c.Kind != RewardKind.Mutation) continue;
                    var m = _data.Mutations[_data.MutationIndex(c.Id)];
                    Assert.LessOrEqual(m.Chapter, chapter, c.Id + " offered before its chapter");
                    seen.Add(c.Id);
                }
            }
            foreach (var m in _data.Mutations)
                if (m.Chapter > 0 && m.Chapter <= chapter && m.NeedHurt <= 0f)
                    CollectionAssert.Contains(seen, m.Id, m.Id + " never offered in chapter " + (chapter + 1));
        }

        // Chapter 1's Nightmare brings in the items chapter 5's Nightmare does (the user's call, 2026-11-25); its Normal
        // only chapter 1's. Both Nightmares start with the rules' kit, so not even a booster sits out in one alone.
        [Test]
        public void ChapterOneNightmareOffersChapterFivesItems()
        {
            var droppable = typeof(RunManager).GetMethod("Droppable", BindingFlags.Instance | BindingFlags.NonPublic);
            List<string> Pool(int chapter, bool hard)
            {
                var run = MimicTestData.NewRun(_data, Seed, out _);
                run.Feedback.Enabled = false;
                run.NewRun(chapter, hard);
                var list = new List<string>();
                droppable.Invoke(run, new object[] { list });
                return list;
            }
            int five = _data.Authored;
            Assert.Less(five, _data.Chapters.Count, "no chapter 5");
            var normal = Pool(0, false);
            var hard = Pool(0, true);
            CollectionAssert.AreEquivalent(Pool(five, true), hard, "chapter 1 Nightmare's items");
            foreach (var id in normal) Assert.AreEqual(0, _data.Item(id).Chapter, id + " in chapter 1 Normal");
            Assert.IsTrue(hard.Exists(id => _data.Item(id).Chapter > 0), "no later chapter's item in chapter 1 Nightmare");
        }

        // An item card is a MERGE card exactly when the belly holds its twin (bug 54): after wave 1 the copy star cap is
        // 1, and with every owned item at star 2 a copy used to come at star 1, a MERGE card with no twin. A copy on the
        // shelf is no twin: it is not the player's until a finger puts it in the belly.
        [Test]
        public void MergeCardsHaveATwin()
        {
            var run = NewRun(0, Seed);
            typeof(RunManager).GetProperty("Wave").SetValue(run, 1);
            Assert.AreEqual(1, _data.Rules.Loot.OwnedStarCap(run.Wave), "the copy star cap after wave 1 is not 1");
            // Chapter 1's kit waits on the shelf (its belly starts empty): a finger puts it in the belly.
            var kit = MimicTestData.FloorItems(run);
            Assert.IsNotEmpty(kit, "chapter 1's kit is not on the shelf");
            MimicTestData.EmptyShelf(run);
            foreach (var it in kit) Assert.IsTrue(run.AutoPlace(it), "no room in the belly for the kit's " + it.Id);
            foreach (var it in run.Bag.Items) it.SetStar(2);

            int merges = CheckMergeCards(run);
            Assert.AreEqual(0, merges, "a MERGE card with only star 2 items owned and the cap at 1");

            Assert.IsTrue(run.AutoPlace(run.MakeItem(run.Bag.Items[0].Id, 1)), "no room in the belly");
            merges = CheckMergeCards(run);
            Assert.Greater(merges, 0, "no MERGE card with a star 1 item owned");
        }

        // A picked item card's item flies onto the shelf out of the card's picture (the overlay says where it showed and
        // how big), starting there at that size, and lands with a pop; picked with no picture (bots) it is there at once.
        // On the shelf it is the player's own (FloorLoot.Own: taking it is no pick-up) and waits for the finger.
        [TestCase(true)]
        [TestCase(false)]
        public void APickedItemFliesInFromItsCard(bool fromCard)
        {
            const float x = 250f, y = 420f, box = 125f;
            var run = NewRun(0, Seed);
            run.StartWave();
            typeof(RunManager).GetMethod("WaveClear", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(run, null);
            Assert.AreEqual(RunPhase.Reward, run.Phase);
            int card = -1;
            for (int i = 0; i < run.Rewards.Count; i++) if (run.Rewards[i].Kind == RewardKind.Item) card = i;
            Assert.GreaterOrEqual(card, 0, "no item card");
            var want = run.Rewards[card];
            var before = new HashSet<ItemInstance>(run.Bag.Items);
            before.UnionWith(MimicTestData.FloorItems(run));
            int bellyBefore = run.Bag.Items.Count;

            if (fromCard) run.PickReward(card, x, y, box);
            else run.PickReward(card);
            Assert.AreEqual(RunPhase.Prep, run.Phase);
            Assert.AreEqual(bellyBefore, run.Bag.Items.Count, "the card's item went into the belly");
            ItemInstance it = null;
            FloorLoot lies = null;
            int at = -1;
            var floor = run.Combat.Floor;
            for (int i = 0; i < floor.Count; i++)
            {
                if (floor[i].Item == null || before.Contains(floor[i].Item)) continue;
                it = floor[i].Item;
                lies = floor[i];
                at = i;
            }
            Assert.IsNotNull(it, "the card's item is not on the shelf");
            Assert.AreEqual(want.Id, it.Id);
            Assert.AreEqual(want.Star, it.Star);
            Assert.IsTrue(lies.Own, "the card's item on the shelf is not the player's own");
            Assert.AreEqual(FloorState.Floor, lies.State);
            Assert.Less(at, BellyLayout.ShelfCapacity, "the card's item lies past the shelf");
            if (!fromCard)
            {
                Assert.AreEqual(0f, it.Fly, "it flew with no card to fly from");
                return;
            }
            Assert.IsTrue(it.FromCard && it.Fly > 0f, "it did not fly in");

            ShapeMath.Bounds(it.Cells, out int bw, out int bh);
            var pose = new ItemPose { X = 100f, Y = 1100f, Cell = 80f };
            Assert.IsTrue(ItemFlight.Apply(it, ref pose));
            Assert.AreEqual(box / System.Math.Max(bw, bh), pose.Cell, 0.01f, "it does not start as big as the card's picture");
            Assert.AreEqual(x, pose.X + bw * pose.Cell / 2f, 0.01f, "it does not start on the card's picture");
            Assert.AreEqual(y, pose.Y + bh * pose.Cell / 2f, 0.01f, "it does not start on the card's picture");

            for (int k = 0; k < 120 && it.Fly > 0f; k++) run.Tick(1f / 60f);
            Assert.AreEqual(0f, it.Fly, "it is still flying");
            Assert.IsFalse(it.FromCard);
            Assert.AreEqual(RunManager.CardLandPop, it.Pop, 0.001f, "it landed without a pop");
        }

        private int CheckMergeCards(RunManager run)
        {
            int merges = 0;
            for (int i = 0; i < Rolls; i++)
            {
                RollReward.Invoke(run, null);
                foreach (var c in run.Rewards)
                {
                    if (c.Kind != RewardKind.Item) continue;
                    bool twin = false;
                    foreach (var it in run.Bag.Items) twin |= it.Id == c.Id && it.Star == c.Star;
                    twin &= c.Star < _data.Rules.Star.Max;
                    Assert.AreEqual(twin, c.Owned, c.Id + " star " + c.Star + (c.Owned ? ": MERGE card with no twin" : ": ITEM card with a twin"));
                    if (c.Owned) merges++;
                }
            }
            return merges;
        }


        // A booster of one role (the Anvil Warrior, the Bullseye Ranger, the Spellbook Mage) is on no card and off no foe
        // while the belly holds no item of that type (one on the shelf does not count), not even off a foe whose table is
        // that booster alone; once one is held, it comes.
        [Test]
        public void NoBoosterBeforeAnItemItBuffs([Values(ItemTags.Warrior, ItemTags.Ranger, ItemTags.Mage)] ItemTags tag)
        {
            ItemDef booster = null, weapon = null;
            foreach (var d in _data.Items)
            {
                if (d.Rarity <= 0 || d.Chapter > 0) continue;
                if (booster == null && d.Passive.IsPassive && !d.Passive.ToAll && (d.Passive.ToTag & tag) != 0) booster = d;
                if (weapon == null && d.HasTag(tag) && d.Act.IsActive) weapon = d;
            }
            Assert.IsNotNull(booster, "no chapter 1 booster of " + tag + " items");
            Assert.IsNotNull(weapon, "no chapter 1 " + tag + " item");

            var run = NewRun(0, Seed);
            // The start kit's items of the type go from the belly (chapter 1's bow and dagger wait on the shelf, which
            // counts for nothing).
            foreach (var it in new List<ItemInstance>(run.Bag.Items)) if (Bag.PassesTo(booster, it)) run.Bag.Remove(it);
            var table = new List<string> { booster.Id, weapon.Id };
            var alone = new List<string> { booster.Id };

            for (int i = 0; i < Rolls; i++)
            {
                RollReward.Invoke(run, null);
                foreach (var c in run.Rewards)
                    Assert.IsFalse(c.Kind == RewardKind.Item && c.Id == booster.Id, booster.Id + " on a card with nothing " + tag + " held");
                var drop = (ItemInstance)RollDrop.Invoke(run.Combat.Loot, new object[] { table, false });
                Assert.AreNotEqual(booster.Id, drop.Id, booster.Id + " dropped with nothing " + tag + " held");
                drop = (ItemInstance)RollDrop.Invoke(run.Combat.Loot, new object[] { alone, false });
                Assert.AreNotEqual(booster.Id, drop.Id, booster.Id + " dropped off a table of it alone with nothing " + tag + " held");
            }

            var owned = run.MakeItem(weapon.Id, 1);
            Assert.IsTrue(run.AutoPlace(owned), "no room in the belly");
            bool card = false, dropped = false;
            for (int i = 0; i < Rolls && !(card && dropped); i++)
            {
                RollReward.Invoke(run, null);
                foreach (var c in run.Rewards) if (c.Kind == RewardKind.Item && c.Id == booster.Id && !c.Owned) card = true;
                var drop = (ItemInstance)RollDrop.Invoke(run.Combat.Loot, new object[] { table, false });
                if (drop.Id == booster.Id) dropped = true;
            }
            Assert.IsTrue(card, booster.Id + " never on a card once a " + tag + " item is held");
            Assert.IsTrue(dropped, booster.Id + " never dropped once a " + tag + " item is held");
        }
    }
}
