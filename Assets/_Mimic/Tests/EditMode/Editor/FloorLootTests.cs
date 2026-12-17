using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Mimic.Tests
{
    // Floor loot never expires in a fight, and loot still on the floor when a wave ends is not lost at once (the demo
    // lost what the tray could not take): it lines up in front of the mouth, waits through the prep phase (on the
    // shelf, for the finger), the run save keeps it, and what is left is sold when FIGHT is pressed.
    public class FloorLootTests
    {
        private const float Dt = 1f / 60f;
        private const int Seed = 9;

        private GameData _data;
        private RunManager _run;
        private UIManager _meta;

        [OneTimeSetUp]
        public void Load() => _data = MimicTestData.Load();

        [SetUp]
        public void Fresh()
        {
            _run = MimicTestData.NewRun(_data, Seed, out _meta);
            _run.Feedback.Enabled = false;
            _run.NewRun(0, false);
        }

        // A wave cleared with `n` coins still lying about the field (the kit's loose items were sold with the FIGHT press).
        private void ClearWaveWithLeftovers(int n)
        {
            _run.StartWave();
            for (int i = 0; i < n; i++) _run.Combat.Loot.Drop(_run.MakeItem("clover", 1), 100f + i * 120f, 250f + i * 40f);
            typeof(RunManager).GetMethod("WaveClear", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_run, null);
            Assert.AreEqual(RunPhase.Reward, _run.Phase);
        }

        // Into the prep phase through a mutation card, which puts nothing on the shelf (an item card's item lies there).
        private void TakeAMutation()
        {
            for (int i = 0; i < _run.Rewards.Count; i++)
            {
                var c = _run.Rewards[i];
                if (c.Kind != RewardKind.Mutation) continue;
                _run.PickReward(i);
                Assert.AreEqual(RunPhase.Prep, _run.Phase);
                return;
            }
            Assert.Fail("no mutation card on offer");
        }

        private void Tick(float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt) _run.Tick(Dt);
        }

        // Nothing takes loot in a fight (though the belly has room), and when the wave ends the loot is all on the shelf,
        // none of it in the belly.
        [Test]
        public void LootWaitsForWaveEndShelvesEverything()
        {
            _run.StartWave();
            int belly = _run.Bag.Items.Count;
            var coin = _run.MakeItem("clover", 1);
            _run.Combat.Loot.Drop(coin, 360f, 250f);
            var f = _run.Combat.Floor[_run.Combat.Floor.Count - 1];
            for (float t = 0f; t < 5f && _run.Phase == RunPhase.Fight; t += Dt) _run.Tick(Dt);
            Assert.AreEqual(RunPhase.Fight, _run.Phase);
            Assert.AreEqual(FloorState.Floor, f.State, "something reached for it");
            Assert.IsFalse(coin.InBag);

            typeof(RunManager).GetMethod("WaveClear", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_run, null);
            Assert.IsFalse(coin.InBag, "the wave's end put loot in the belly");
            Assert.AreEqual(belly, _run.Bag.Items.Count, "the wave's end put loot in the belly");
            bool shelved = false;
            for (int i = 0; i < _run.Combat.Floor.Count; i++) shelved |= _run.Combat.Floor[i].Item == coin;
            Assert.IsTrue(shelved, "the drop is not on the shelf");
        }

        // Stats.Eaten: a dropped item a finger takes off the shelf counts (loot waits for the wave's end and the finger
        // takes it all); a belly item the finger put down on the shelf and took back is no pick-up.
        [Test]
        public void ADroppedItemTheFingerTakesCountsAsEaten()
        {
            var loot = _run.Combat.Loot;
            _run.StartWave();
            loot.Drop(_run.MakeItem("clover", 1), 360f, 250f);
            var dropped = _run.Combat.Floor[_run.Combat.Floor.Count - 1];
            Assert.IsTrue(loot.Hold(dropped));
            loot.Take(dropped);
            Assert.AreEqual(1, _run.Stats.Eaten, "a dropped item taken by a finger");

            loot.Shelve(_run.MakeItem("clover", 1), default(ShelfPlace));
            var own = _run.Combat.Floor[_run.Combat.Floor.Count - 1];
            Assert.IsTrue(loot.Hold(own));
            loot.Take(own);
            Assert.AreEqual(1, _run.Stats.Eaten, "the player's own item taken back is no pick-up");
        }

        // In a fight a dropped item stays on the floor (the demo lost what its tongue had no room for after 9 s).
        [Test]
        public void FloorLootNeverExpiresInAFight()
        {
            _run.StartWave();
            var coin = _run.MakeItem("clover", 1);
            _run.Combat.Loot.Drop(coin, 360f, 250f);
            var f = _run.Combat.Floor[_run.Combat.Floor.Count - 1];
            for (float t = 0f; t < 20f && _run.Phase == RunPhase.Fight; t += Dt) _run.Tick(Dt);
            Assert.AreSame(coin, f.Item, "the dropped item left the floor");
            Assert.AreEqual(FloorState.Floor, f.State);
        }

        // A thief's stoned or plagued item drops cured: on the shelf its stone clock would never run, and a stoned item
        // cannot be lifted.
        [Test]
        public void ADroppedItemLosesStoneAndPlague()
        {
            _run.StartWave();
            var fang = _run.MakeItem("snowball", 1);
            fang.Stun = 6f;
            fang.Sick = 4f;
            _run.Combat.Loot.Drop(fang, 360f, 250f);
            Assert.AreEqual(0f, fang.Stun, "still stoned on the floor");
            Assert.AreEqual(0f, fang.Sick, "still plagued on the floor");
        }

        [Test]
        public void LeftoversLineUpInFrontOfTheMouth()
        {
            ClearWaveWithLeftovers(3);
            var floor = _run.Combat.Floor;
            var l = _data.Rules.Layout;
            Assert.AreEqual(3, floor.Count, "leftovers were lost at the end of the wave");
            for (int i = 0; i < floor.Count; i++)
            {
                Assert.AreEqual(FloorState.Floor, floor[i].State);
                Assert.AreEqual(l.MouthY - _data.Rules.Combat.FloorMouthGap, floor[i].Y, 1e-3f, "leftover " + i + " is not in the row");
                Assert.AreEqual(0f, floor[i].Age);
                if (i > 0) Assert.Greater(floor[i].X, floor[i - 1].X, "leftovers overlap");
            }
            Assert.AreEqual(l.W, floor[0].X + floor[2].X, 1e-3f, "the row is not centred");
        }

        [Test]
        public void LeftoversWaitThroughThePrepPhase()
        {
            ClearWaveWithLeftovers(2);
            TakeAMutation();
            Tick(20f);
            Assert.AreEqual(2, _run.Combat.Floor.Count, "leftovers were lost during prep");
            Assert.AreEqual(0f, _run.Combat.Floor[0].Age, "a leftover aged during prep");
        }

        // On the shelf a leftover moves only by hand, and what is left is sold with the FIGHT press (the user's call,
        // 2026-11-04): its coins go to the wallet and the run, the prep save forgets it (leaving mid-fight cannot sell
        // it twice), and each one the shelf showed tells the HUD where it lay.
        [Test]
        public void LeftoversAreSoldWhenTheNextWaveStarts()
        {
            ClearWaveWithLeftovers(2);
            TakeAMutation();
            int belly = _run.Bag.Items.Count;
            Tick(1f);
            Assert.AreEqual(2, _run.Combat.Floor.Count, "a leftover left the shelf by itself");
            Assert.AreEqual(belly, _run.Bag.Items.Count, "a leftover went into the belly by itself");
            int price = _data.Rules.Loot.ShelfPrice(1);
            Assert.Greater(price, 0, "a star-1 leftover sells for nothing");
            int wallet = _meta.Coins.Coins, earned = _run.Earned.Coins;
            _run.Feedback.Enabled = true;
            _run.StartWave();
            Assert.AreEqual(0, _run.Combat.Floor.Count, "leftovers outlived the FIGHT press");
            Assert.AreEqual(belly, _run.Bag.Items.Count, "a leftover went into the belly at the FIGHT press");
            Assert.AreEqual(wallet + 2 * price, _meta.Coins.Coins, "the wallet did not get the leftovers' coins");
            Assert.AreEqual(earned + 2 * price, _run.Earned.Coins, "the run did not earn the leftovers' coins");
            Assert.AreEqual(0, _meta.Save.File.Run.Floor.Count, "the prep save still holds the sold leftovers");
            int sold = 0;
            for (int i = 0; i < _run.Feedback.Count; i++)
            {
                if (_run.Feedback[i].Kind != FxKind.Sold) continue;
                sold++;
                Assert.AreEqual(price, _run.Feedback[i].Value);
            }
            Assert.AreEqual(2, sold, "a sold leftover told the HUD nothing");
        }

        // The run's first FIGHT press with loot on the shelf only warns (the user's call, 2026-12-17): nothing is sold and
        // the wave waits, a toast goes up and every item there hops straight up the screen, then settles. Once a run: the
        // next press starts the wave and sells, a later prep's press does not warn, a new run warns again.
        [Test]
        public void OnlyTheRunsFirstFightPressWithLootOnTheShelfWarns()
        {
            var kit = MimicTestData.FloorItems(_run);
            Assert.Greater(kit.Count, 0, "the run starts with nothing on the shelf");
            int wallet = _meta.Coins.Coins;
            _run.Feedback.Enabled = true;
            _run.Feedback.Clear();
            Assert.IsTrue(_run.WarnShelf(), "the first press with loot on the shelf did not warn");
            Assert.AreEqual(RunPhase.Prep, _run.Phase, "the warning started the wave");
            Assert.AreEqual(kit.Count, _run.Combat.Floor.Count, "the warning sold the shelf");
            Assert.AreEqual(wallet, _meta.Coins.Coins, "the warning paid for the shelf");
            bool toast = false;
            for (int i = 0; i < _run.Feedback.Count; i++)
                toast |= _run.Feedback[i].Kind == FxKind.Toast && _run.Feedback[i].Code == (int)ToastKind.ShelfSold;
            Assert.IsTrue(toast, "no toast warned");
            foreach (var it in kit)
            {
                Assert.Greater(it.Hop, 0f, it.Id + " did not hop");
                Assert.IsFalse(it.HopToCamera, it.Id + " hopped at the camera, not up the screen");
            }
            Tick(RunManager.ShelfWarnRipple + ItemInstance.HopTime + 0.1f);
            foreach (var it in kit) Assert.AreEqual(0f, it.HopLift, it.Id + " is still up");

            Assert.IsFalse(_run.WarnShelf(), "the second press warned again");
            ClearWaveWithLeftovers(2);
            TakeAMutation();
            Assert.AreEqual(2, _run.Combat.Floor.Count);
            Assert.IsFalse(_run.WarnShelf(), "a later prep warned again in the same run");

            _run.NewRun(0, false);
            Assert.Greater(_run.Combat.Floor.Count, 0, "the new run starts with nothing on the shelf");
            Assert.IsTrue(_run.WarnShelf(), "a new run did not warn");
        }

        // With nothing on the shelf the press warns of nothing, and the run's warning is still to come.
        [Test]
        public void AnEmptyShelfWarnsOfNothing()
        {
            MimicTestData.EmptyShelf(_run);
            Assert.IsFalse(_run.WarnShelf(), "an empty shelf warned");
            Assert.IsFalse(_run.ShelfWarned);
            Assert.IsTrue(_run.CheatGive(_run.MakeItem("clover", 1)), "no clover on the shelf");
            Assert.IsTrue(_run.WarnShelf(), "the run's first press with loot on the shelf did not warn");
        }

        // ShelfView's "NEW" tag: a kind never in the Encyclopedia with no copy in the belly. A copy on the shelf (a
        // leftover, the kit's loose items) does not end it; one in the belly, or the Encyclopedia having the kind, does.
        [Test]
        public void OnlyANeverOwnedKindIsNew()
        {
            Assert.AreEqual(0, _meta.Collection.ItemBest("potion"), "the fresh save already has a potion");
            Assert.IsTrue(_run.IsNewItem("potion"));
            Assert.IsTrue(_run.CheatGive(_run.MakeItem("potion", 1)));
            Assert.IsTrue(_run.IsNewItem("potion"), "a kind on the shelf alone reads as had");
            var potion = _run.MakeItem("potion", 1);
            Assert.IsTrue(_run.AutoPlace(potion), "no room in the belly for a potion");
            Assert.IsFalse(_run.IsNewItem("potion"), "a kind in the belly reads as new");
            _run.Bag.Remove(potion);
            Assert.IsTrue(_run.IsNewItem("potion"));
            _meta.Collection.NoteItem("potion", 1);
            Assert.IsFalse(_run.IsNewItem("potion"), "a kind the Encyclopedia has reads as new");
        }

        [Test]
        public void LeftoversRoundTripTheRunSave()
        {
            ClearWaveWithLeftovers(2);
            TakeAMutation();
            Assert.AreEqual(2, _meta.Save.File.Run.Floor.Count, "the prep save left the floor out");

            string json = JsonConvert.SerializeObject(_meta.Save.File, MimicTestData.SaveSettings);
            var loaded = JsonConvert.DeserializeObject<SaveFile>(json, MimicTestData.SaveSettings);
            var copy = MimicTestData.NewRun(_data, MimicTestData.NewMeta(loaded), Seed + 1);
            copy.Feedback.Enabled = false;
            Assert.IsTrue(copy.ResumeRun());
            Assert.AreEqual(2, copy.Combat.Floor.Count, "the resumed run lost its leftovers");
            for (int i = 0; i < 2; i++) Assert.AreEqual("clover", copy.Combat.Floor[i].Item.Id);
        }

        // The run's last wave drops no item (the user's call, 2026-12-09: the run ends with it): every foe falls, the
        // floor stays bare, and the run is won once its field has cleared.
        [Test]
        public void TheLastWaveDropsNoItem()
        {
            _run.CheatJumpToWave(_run.WaveCount - 1);
            Assert.IsTrue(_run.LastWave);
            _run.StartWave();
            var alive = new List<Enemy>();
            for (float t = 0f; t < 300f && _run.Phase == RunPhase.Fight; t += Dt)
            {
                _run.Tick(Dt);
                alive.Clear();
                for (int i = 0; i < _run.Combat.Enemies.Count; i++)
                    if (!_run.Combat.Enemies[i].Dead) alive.Add(_run.Combat.Enemies[i]);
                foreach (var e in alive) _run.Combat.Damage.Kill(e);
                Assert.AreEqual(0, _run.Combat.Floor.Count, "an item dropped on the last wave");
            }
            Assert.AreEqual(RunPhase.Over, _run.Phase);
            Assert.IsTrue(_run.Win);
        }

        // What a foe stole falls where it is killed, except on the last wave: there it flies straight back into the
        // slime (a free belly spot) and nothing lies on the floor.
        [TestCase(false)]
        [TestCase(true)]
        public void AStolenItemComesBackOnTheLastWaveWithoutDropping(bool last)
        {
            if (last) _run.CheatJumpToWave(_run.WaveCount - 1);
            _run.StartWave();
            var it = _run.MakeItem("bow", 1);
            var thief = _run.Combat.Foes.Spawn("thief", 360f, 420f);
            thief.Carry.Add(it);
            _run.Combat.Damage.Kill(thief);
            if (!last)
            {
                Assert.AreEqual(1, _run.Combat.Floor.Count(f => f.Item == it), "a stolen item falls where the thief died");
                return;
            }
            Assert.AreEqual(0, _run.Combat.Floor.Count, "an item dropped on the last wave");
            Assert.IsTrue(it.InBag, "the stolen item was lost");
            Assert.Greater(it.Fly, 0f, "it came back without flying in");
        }
    }
}
