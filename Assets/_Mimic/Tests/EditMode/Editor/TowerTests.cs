using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Mimic.Tests
{
    // The Tower (the user's call, 2026-12-07; RunManager.Tower, TowerManager): floors that play a chapter's waves
    // harder, a ticket for each floor fought, a fresh kit and three picks for every climb, the floor kept and the build not.
    public class TowerTests
    {
        private const int Seed = 21;
        private const int MaxSteps = 200000;
        private static readonly DateTime T0 = new DateTime(2026, 12, 7, 8, 0, 0, DateTimeKind.Utc);

        private GameData _data;
        private DateTime _now;

        [OneTimeSetUp]
        public void Load() => _data = MimicTestData.Load();

        // The rules are the asset's own objects: a test that turns one off puts it back.
        private bool _fightAtOnce;
        private int _continueTickets;
        private bool _dropItems, _doubleCoins, _rapidFire;

        [SetUp]
        public void SetUp()
        {
            _now = T0;
            _fightAtOnce = R.FightAtOnce;
            _continueTickets = R.ContinueTickets;
            _dropItems = R.DropItems;
            _doubleCoins = R.DoubleCoins;
            _rapidFire = R.RapidFire;
        }

        [TearDown]
        public void TearDown()
        {
            R.FightAtOnce = _fightAtOnce;
            R.ContinueTickets = _continueTickets;
            R.DropItems = _dropItems;
            R.DoubleCoins = _doubleCoins;
            R.RapidFire = _rapidFire;
            MimicTestData.CloseRigs();
        }

        private TowerRules R => _data.Rules.Tower;

        private UIManager NewMeta(bool open = true)
        {
            var meta = MimicTestData.NewMeta();
            meta.Tower.Clock = () => _now;
            if (open) Open(meta);
            return meta;
        }

        // Chapter Rules.Tower.AfterChapter won on Normal, as a player gets there.
        private void Open(UIManager meta)
        {
            for (int i = 0; i < Math.Max(1, R.AfterChapter); i++)
                meta.Chapters.SetBest(_data.Chapters[i], false, _data.Chapters[i].Waves.Count, 1);
        }

        private RunManager NewRun(UIManager meta, int seed = Seed)
        {
            var run = MimicTestData.NewRun(_data, meta, seed);
            run.Feedback.Enabled = false;
            return run;
        }

        // The opening draft taken, the bot's way, to the first prep.
        private static void Pick(RunManager run, GreedyBot bot)
        {
            int guard = 0;
            while (run.Phase == RunPhase.Reward && guard++ < 10) bot.PickReward();
        }

        // Fights the prep's wave to the end of the floor; the bot tidies the belly as it does in a run.
        private static void Fight(RunManager run, GreedyBot bot)
        {
            int steps = 0;
            while (run.Phase != RunPhase.Over && steps < MaxSteps)
            {
                if (run.Phase == RunPhase.Prep)
                {
                    bot.ManageBag();
                    run.StartWave();
                }
                if (run.ReviveOpen) run.DeclineRevive();
                run.Tick(GreedyBot.Step);
                steps++;
                if (steps % GreedyBot.BagEvery == 0) bot.ManageBag();
            }
            Assert.AreEqual(RunPhase.Over, run.Phase, "still " + run.Phase + " after " + steps + " steps");
        }

        private static int Count(RunManager run, string id)
        {
            int n = 0;
            foreach (var it in run.Bag.Items) if (it.Id == id) n++;
            foreach (var it in run.Tray.Items) if (it.Id == id) n++;
            return n;
        }

        // ---- the floors
        // Ten floors to a chapter, chapters 1 to 4 and round again; a boss where the chapter's wave is one (5 and 10).
        [Test]
        public void FloorsPlayTheChaptersWavesInOrderAndRoundAgain()
        {
            Assert.AreEqual(0, R.ChapterOf(1));
            Assert.AreEqual(0, R.WaveOf(1));
            Assert.AreEqual(0, R.ChapterOf(10));
            Assert.AreEqual(9, R.WaveOf(10));
            Assert.AreEqual(1, R.ChapterOf(11));
            Assert.AreEqual(0, R.WaveOf(11));
            Assert.AreEqual(3, R.ChapterOf(40));
            Assert.AreEqual(9, R.WaveOf(40));
            Assert.AreEqual(0, R.ChapterOf(41), "round again");
            Assert.AreEqual(0, R.WaveOf(41));
            Assert.AreEqual(3, R.ChapterOf(71), "floors 71-80 are the fourth chapter of the second lap");

            for (int f = 1; f <= 120; f++)
            {
                var ch = _data.Chapters[R.ChapterOf(f)];
                var whole = ch.Uncut ?? ch;
                Assert.AreEqual(10, whole.Waves.Count, ch.Name + " has ten waves to give");
                Assert.AreEqual(f % 5 == 0, whole.Waves[R.WaveOf(f)].IsBoss, "floor " + f + " boss");
            }
        }

        // Upgrade material (the user's call, 2026-12-14): blueprints on every other floor, as many as the list says for the n-th such floor
        // (1, 1, then 2 x3, 4 x3, 6 x3, 8 x3, 10 x3), and after it +2 every 3 paying floors (12 x3, 14 x3, ...): the pattern goes on without end.
        // The defaults and the asset in play say the same.
        [Test]
        public void BlueprintsComeEveryOtherFloorByTheList()
        {
            int[] want = { 1, 1, 2, 2, 2, 4, 4, 4, 6, 6, 6, 8, 8, 8, 10, 10, 10 };
            var defaults = new TowerRules();
            foreach (var rules in new[] { defaults, R })
            {
                Assert.AreEqual(2, rules.BlueprintEvery, "every other floor");
                for (int n = 1; n <= want.Length; n++)
                {
                    Assert.AreEqual(want[n - 1], rules.BlueprintsOf(2 * n), "floor " + 2 * n);
                    Assert.AreEqual(0, rules.BlueprintsOf(2 * n - 1), "floor " + (2 * n - 1) + " pays none");
                }
                Assert.AreEqual(0, rules.BlueprintsOf(0));
                // past the list: 12 x3 from floor 36, then 14 x3 (42-46), 16 x3 (48-52)
                Assert.AreEqual(12, rules.BlueprintsOf(36), "floor 36");
                Assert.AreEqual(12, rules.BlueprintsOf(40), "floor 40");
                Assert.AreEqual(14, rules.BlueprintsOf(42), "floor 42");
                Assert.AreEqual(14, rules.BlueprintsOf(46), "floor 46");
                Assert.AreEqual(16, rules.BlueprintsOf(48), "floor 48");
                Assert.AreEqual(16, rules.BlueprintsOf(52), "floor 52");
                Assert.AreEqual(18, rules.BlueprintsOf(54), "floor 54");
                // the whole pattern as one formula: 1, 1, then 2 x floor(n / 3) for the n-th paying floor
                for (int n = 1; n <= 100; n++)
                    Assert.AreEqual(Math.Max(1, 2 * (n / 3)), rules.BlueprintsOf(2 * n), "the n-th paying floor, n = " + n);
            }
            defaults.BlueprintStep = 0;
            Assert.AreEqual(10, defaults.BlueprintsOf(36), "no step: the last count holds");
            Assert.AreEqual(10, defaults.BlueprintsOf(400));
            defaults.BlueprintEvery = 0;
            Assert.AreEqual(0, defaults.BlueprintsOf(2), "0 turns them off");
        }

        // A won even floor pays its blueprints into the Equipment store (each of a slot type at random), an odd floor none, and the result
        // shows this floor's alone, not the climb's running total.
        [Test]
        public void AWonEvenFloorPaysBlueprintsIntoTheStore()
        {
            R.FightAtOnce = true;
            var meta = NewMeta();
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Pick(run, bot);
            int stored = StoredBlueprints(meta), total = 0;
            for (int floor = 1; floor <= 4; floor++)
            {
                Fight(run, bot);
                string at = "floor " + floor + ": ";
                Assert.IsTrue(run.TowerCleared, at + "lost");
                int got = BlueprintsFrom(run, run.FloorBlueprintsFrom);
                Assert.AreEqual(R.BlueprintsOf(floor), got, at + "this floor's blueprints");
                total += got;
                Assert.AreEqual(stored + total, StoredBlueprints(meta), at + "all of them are in the store");
                if (floor < 4) Assert.IsTrue(run.TowerProceed(), at + "Next Battle");
            }
            Assert.AreEqual(R.BlueprintsOf(2) + R.BlueprintsOf(4), total, "floors 2 and 4 paid, 1 and 3 did not");
            Assert.Greater(total, 0);
        }

        private static int BlueprintsFrom(RunManager run, int from)
        {
            int n = 0;
            for (int i = from; i < run.Earned.Blueprints.Count; i++) n += run.Earned.Blueprints[i].Count;
            return n;
        }

        private static int StoredBlueprints(UIManager meta)
        {
            int n = 0;
            foreach (Imba.Equipment.TypeEquipment type in Enum.GetValues(typeof(Imba.Equipment.TypeEquipment))) n += meta.Equipment.Blueprints(type);
            return n;
        }

        // A floor's coins grow with every floor, the 5th ones too (the user's call, 2026-12-14: they paid x2, and the floor after one paid less than
        // it did): the win pay alone, and a whole floor as it is expected to pay: its win pay, the usual foes' drops and the boss's.
        [Test]
        public void TheCoinsOfAFloorGrowWithEveryFloorTheFifthToo()
        {
            Assert.AreEqual(R.CoinsBase + 4 * R.CoinsPerFloor, R.Coins(5), "floor 5 pays what the formula says, not double");
            for (int f = 2; f <= 100; f++)
            {
                Assert.Greater(R.Coins(f), R.Coins(f - 1), "win pay at floor " + f);
                Assert.Greater(WholeFloorCoins(f), WholeFloorCoins(f - 1), "a whole floor's coins at floor " + f);
            }
        }

        private float WholeFloorCoins(int floor) => R.Coins(floor) + R.Foes * R.FoeCoins(floor, false) + R.FoeCoins(floor, true);

        // Every floor is tougher than the one before it, and the climb gets past anything the chapters send. (Floor 1 was once held
        // under chapter 1's first wave, x0.5 HP / x0.6 damage, as the Tower opens late; the user doubled the curve on 2026-12-09
        // and it is no longer so.)
        [Test]
        public void EveryFloorIsTougherThanTheOneBefore()
        {
            for (int f = 2; f <= 100; f++)
            {
                Assert.Greater(R.Hp(f), R.Hp(f - 1), "HP at floor " + f);
                Assert.Greater(R.Dmg(f), R.Dmg(f - 1), "damage at floor " + f);
                Assert.Greater(R.Coins(f), R.Coins(f - 1), "coins at floor " + f);
            }
            // by floor 30 the foes are past chapter 4's last waves' (HP x2.0, damage x1.6)
            Assert.Greater(R.Hp(30), 2.0f);
            Assert.Greater(R.Dmg(30), 1.6f);
        }

        // For the tests that are about the x2's and the booster's gates and not about balance: floors 11 and 12 are lost by the bot's
        // own kit at the Tower's curve, so the build is given the power to win them whatever the draw.
        private static void Overpower(RunManager run)
        {
            run.Talents.Atk += 3000f;
            var hp = typeof(RunManager).GetProperty("MaxHp").GetSetMethod(true);
            hp.Invoke(run, new object[] { run.MaxHp + 5000f });
            typeof(RunManager).GetProperty("Hp").GetSetMethod(true).Invoke(run, new object[] { run.MaxHp });
        }

        // Every foe, a boss too, is as tough as the floor says (the floor's numbers replace the chapter's and the wave's).
        [Test]
        public void ScaleOfIsTheFloorsAloneForEveryFoe()
        {
            var meta = NewMeta();
            var run = NewRun(meta);
            var boss = _data.Enemy("paladin");
            Assert.IsTrue(boss.Boss);
            run.Combat.Foes.ScaleOf(boss, out float hp0, out float dmg0);
            Assert.AreEqual(1f, hp0, 1e-5f, "off the Tower a boss has no scale");
            meta.Tower.CheatSetFloor(31);
            Assert.IsTrue(run.NewTowerRun());
            run.Combat.Foes.ScaleOf(boss, out float hp, out float dmg);
            // a boss has the floor's HP whichever boss it is (TowerRules.BossHpRef), and the floor's damage
            Assert.AreEqual(R.BossHpRef * R.Hp(31), boss.Hp * hp, 0.01f, "a boss's HP on floor 31");
            Assert.AreEqual(R.Dmg(31), dmg, 1e-4f);
            run.Combat.Foes.ScaleOf(_data.Enemy("warrior"), out hp, out dmg);
            Assert.AreEqual(R.Hp(31), hp, 1e-4f, "a normal foe too, whatever its chapter and wave");
            Assert.AreEqual(R.Dmg(31), dmg, 1e-4f);
        }

        // ---- the tickets
        [Test]
        public void ANewSaveHasAFullSetOfTickets()
        {
            var meta = NewMeta();
            Assert.AreEqual(R.MaxTickets, meta.Tower.Tickets);
            Assert.AreEqual(TimeSpan.Zero, meta.Tower.UntilNext);
            Assert.AreEqual(1, meta.Tower.Floor);
            Assert.AreEqual(0, meta.Tower.Best);
        }

        // One ticket every Rules.Tower.TicketMinutes, the first spent from a full set starting the clock; never past the set.
        [Test]
        public void ATicketComesEveryEightHoursUpToThree()
        {
            Assert.AreEqual(480, R.TicketMinutes);
            Assert.AreEqual(3, R.MaxTickets);
            var meta = NewMeta();
            var tower = meta.Tower;
            Assert.IsTrue(tower.TrySpend());
            Assert.AreEqual(2, tower.Tickets);
            Assert.AreEqual(TimeSpan.FromHours(8), tower.UntilNext);

            _now = T0.AddHours(7).AddMinutes(59);
            Assert.AreEqual(2, tower.Tickets, "not yet");
            Assert.AreEqual(TimeSpan.FromMinutes(1), tower.UntilNext);
            _now = T0.AddHours(8);
            Assert.AreEqual(3, tower.Tickets, "the second set one back");
            Assert.AreEqual(TimeSpan.Zero, tower.UntilNext, "full: no clock");

            for (int i = 0; i < 3; i++) Assert.IsTrue(tower.TrySpend(), "ticket " + (i + 1));
            Assert.IsFalse(tower.TrySpend(), "none left");
            Assert.AreEqual(0, tower.Tickets);
            Assert.IsFalse(tower.HasTicket);

            // 20 hours: two tickets, and 4 hours to the third (the clock ran on from the spend, it did not restart).
            _now = T0.AddHours(8 + 20);
            Assert.AreEqual(2, tower.Tickets);
            Assert.AreEqual(TimeSpan.FromHours(4), tower.UntilNext);
            _now = T0.AddDays(30);
            Assert.AreEqual(3, tower.Tickets, "never more than the set");
        }

        // A spend does not move the clock of a ticket already coming, and the count survives a save and a load.
        [Test]
        public void ASpendKeepsTheClockRunningAndTheCountIsSaved()
        {
            var meta = NewMeta();
            var tower = meta.Tower;
            tower.TrySpend();
            _now = T0.AddHours(5);
            tower.TrySpend();
            Assert.AreEqual(1, tower.Tickets);
            Assert.AreEqual(TimeSpan.FromHours(3), tower.UntilNext, "the clock from the first spend, not the second");

            string json = JsonConvert.SerializeObject(meta.Save.File, MimicTestData.SaveSettings);
            var loaded = JsonConvert.DeserializeObject<SaveFile>(json, MimicTestData.SaveSettings);
            var again = MimicTestData.NewMeta(loaded);
            again.Tower.Clock = () => _now;
            Assert.AreEqual(1, again.Tower.Tickets);
            _now = T0.AddHours(8);
            Assert.AreEqual(2, again.Tower.Tickets);
        }

        // The device clock set back pays nothing and costs nothing: the wait starts over from there.
        [Test]
        public void AClockSetBackGivesNoTicket()
        {
            var meta = NewMeta();
            var tower = meta.Tower;
            tower.TrySpend();
            tower.TrySpend();
            _now = T0.AddHours(-12);
            Assert.AreEqual(1, tower.Tickets);
            Assert.AreEqual(TimeSpan.FromHours(8), tower.UntilNext);
            _now = T0.AddHours(-12).AddHours(8);
            Assert.AreEqual(2, tower.Tickets);
        }

        // The unlock table: after chapter 4 on Normal (the user's call, 2026-12-14; 3 with Quests and AFK until then): the Modes button's lock
        // says "Unlocks after beating Chapter 4".
        [Test]
        public void ShutUntilTheGateChapterIsBeaten()
        {
            Assert.AreEqual(4, R.AfterChapter);
            var meta = NewMeta(open: false);
            Assert.IsFalse(meta.Tower.IsOpen);
            var run = NewRun(meta);
            Assert.IsFalse(run.NewTowerRun(), "shut");
            Assert.AreEqual(R.MaxTickets, meta.Tower.Tickets, "and no ticket was spent");

            meta.Chapters.SetBest(_data.Chapters[R.AfterChapter - 1], false, 5, 0);
            Assert.IsFalse(meta.Tower.IsOpen, "reaching it is not beating it");
            Open(meta);
            Assert.IsTrue(meta.Tower.IsOpen);
            Assert.IsTrue(run.NewTowerRun());
        }

        // ---- a climb's start
        [Test]
        public void ANoTicketClimbIsRefused()
        {
            var meta = NewMeta();
            var run = NewRun(meta);
            for (int i = 0; i < R.MaxTickets; i++) meta.Tower.TrySpend();
            Assert.IsFalse(run.NewTowerRun());
            Assert.AreEqual(RunPhase.Menu, run.Phase);
            Assert.IsFalse(run.IsTower);
        }

        // The belly and the tray open all the way, the kit in them: attack items only, at the stars the kit gives.
        [Test]
        public void AClimbStartsOnTheFullBoardsAndTheKit()
        {
            var meta = NewMeta();
            var run = NewRun(meta);
            Assert.IsTrue(run.NewTowerRun());

            Assert.IsTrue(run.IsTower);
            Assert.AreEqual(1, run.Floor);
            Assert.AreEqual(R.MaxTickets - 1, meta.Tower.Tickets, "the floor's ticket");
            Assert.AreEqual(RunPhase.Reward, run.Phase, "the draft first");
            Assert.AreEqual(R.Picks, run.PicksLeft);
            Assert.AreEqual(_data.Rules.Mimic.StartCells.Count + _data.Rules.Mimic.GrowOrder.Count, run.Bag.OpenCount(), "the whole belly");
            Assert.AreEqual(run.Tray.Cols, run.Tray.OpenCols, "the whole tray");

            // the weapons are drawn (below): here, that what is on the boards is the slots' copies, at their stars, of attack
            // items that are each their own
            var byId = new System.Collections.Generic.Dictionary<string, int>();
            var starOf = new System.Collections.Generic.Dictionary<string, int>();
            int copies = 0, cells = 0;
            foreach (var list in new System.Collections.Generic.IEnumerable<ItemInstance>[] { run.Bag.Items, run.Tray.Items })
                foreach (var it in list)
                {
                    Assert.IsTrue(it.Def.Act.HitsFoes, it.Id + " is not an attack item");
                    byId[it.Id] = byId.TryGetValue(it.Id, out int n) ? n + 1 : 1;
                    if (starOf.TryGetValue(it.Id, out int s)) Assert.AreEqual(s, it.Star, it.Id + ": every copy at one star");
                    starOf[it.Id] = it.Star;
                    copies++;
                    cells += it.Def.Shape.Count;
                }
            var want = new System.Collections.Generic.List<int>();
            int slotCopies = 0;
            foreach (var k in R.Kit)
            {
                Assert.That(k.Star, Is.InRange(1, _data.Rules.Star.EvolveAt - 1), "a kit star stays below the evolution's");
                want.Add(k.Star * 100 + k.Belly + k.Tray);
                slotCopies += k.Belly + k.Tray;
            }
            var got = new System.Collections.Generic.List<int>();
            foreach (var kv in byId) got.Add(starOf[kv.Key] * 100 + kv.Value);
            want.Sort();
            got.Sort();
            CollectionAssert.AreEqual(want, got, "a weapon for each slot, its copies at its star");
            Assert.AreEqual(R.Kit.Count, byId.Count, "each slot its own weapon");
            Assert.AreEqual(slotCopies, copies);
            Assert.LessOrEqual(cells, R.KitMaxCells, "the kit's cells are inside the limit");
            Assert.AreEqual(0, run.Combat.Floor.Count, "the kit fits: nothing on the floor");
        }

        // Three sets of cards, one item card in each (the item an attack item), then the prep, which is saved.
        [Test]
        public void ThreePicksThenPrep()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                var meta = NewMeta();
                var run = NewRun(meta, seed);
                Assert.IsTrue(run.NewTowerRun());
                for (int pick = 1; pick <= R.Picks; pick++)
                {
                    Assert.AreEqual(RunPhase.Reward, run.Phase, "pick " + pick);
                    Assert.AreEqual(R.Picks - pick + 1, run.PicksLeft);
                    int items = 0;
                    foreach (var c in run.Rewards)
                    {
                        if (c.Kind != RewardKind.Item) continue;
                        items++;
                        Assert.IsTrue(_data.Item(c.Id).Act.HitsFoes, "seed " + seed + ": " + c.Id + " is not an attack item");
                    }
                    Assert.AreEqual(_data.Rules.Reward.ItemCards, items, "seed " + seed + ", pick " + pick + ": one item card");
                    int before = run.DealCount;
                    run.PickReward(pick % 3 == 1 ? 0 : run.Rewards.Count - 1);
                    if (pick < R.Picks) Assert.AreEqual(before + 1, run.DealCount, "a new set is dealt");
                }
                Assert.AreEqual(RunPhase.Prep, run.Phase);
                Assert.AreEqual(0, run.PicksLeft);
                Assert.IsNotNull(meta.Save.File.Tower, "the prep is saved, in the climb's own slot");
                Assert.IsNull(meta.Save.File.Run, "and not in the chapter run's");
                Assert.IsTrue(meta.Save.File.Tower.Tower);
                Assert.AreEqual(1, meta.Save.File.Tower.TowerFloor);
                MimicTestData.CloseRigs();
            }
        }

        // A climb starts on the floor the save stands on, in that floor's chapter and wave.
        [Test]
        public void AClimbStartsOnTheFloorTheSaveStandsOn()
        {
            var meta = NewMeta();
            meta.Tower.CheatSetFloor(27);
            var run = NewRun(meta);
            Assert.IsTrue(run.NewTowerRun());
            Assert.AreEqual(27, run.Floor);
            Assert.AreEqual(2, run.ChapterIndex, "chapter 3");
            Assert.AreEqual(_data.Chapters[2].Id, run.Chapter.Id);
            Assert.AreEqual(6, run.Wave, "its seventh wave");
            Assert.AreEqual(10, run.Chapter.Waves.Count);
            Assert.IsFalse(run.Hard);
        }

        // The aim is a star 5 item: merging the kit's copies two by two (a star n and a star n make the next) must be able to
        // make one, and not by a long way from the start.
        [Test]
        public void TheKitCanMakeAStarFive()
        {
            int max = _data.Rules.Star.Max;
            bool five = false;
            foreach (var k in R.Kit)
            {
                int power = (k.Belly + k.Tray) * (1 << (k.Star - 1));
                if (power >= 1 << (max - 1)) five = true;
            }
            Assert.IsTrue(five, "no kit item has copies enough for a star " + max);
        }

        // Each new climb deals its own weapons (the user's call, 2026-12-09): drawn from the pool, a different one for each slot, over
        // many climbs more than one kit, and the same seed the same kit.
        [Test]
        public void EachNewClimbDealsItsOwnWeapons()
        {
            var kits = new HashSet<string>();
            var seen = new HashSet<string>();
            string seven = null;
            for (int seed = 1; seed <= 30; seed++)
            {
                string kit = KitOf(seed);
                kits.Add(kit);
                var ids = kit.Split(',');
                Assert.AreEqual(R.Kit.Count, ids.Length, "seed " + seed + ": a weapon for each slot, none twice (" + kit + ")");
                foreach (var id in ids)
                {
                    seen.Add(id);
                    Assert.Contains(id, WeaponsUpTo(99), "seed " + seed + ": " + id + " is not one of the weapons collected");
                }
                if (seed == 7) seven = kit;
            }
            Assert.Greater(kits.Count, 5, "the kits differ from climb to climb");
            Assert.Greater(seen.Count, R.Kit.Count + 2, "and range over the pool");
            Assert.AreEqual(seven, KitOf(7), "the same seed deals the same kit");
        }

        // The weapon pool is what the Encyclopedia holds (the user's call, 2026-12-09): the weapons the player has collected, and as
        // they collect more the kits draw from more. With next to nothing collected the first chapter's weapons stand in; the
        // starter Fang and the epic Holy Bell stay out whatever is collected.
        [Test]
        public void TheWeaponPoolIsWhatTheEncyclopediaHolds()
        {
            var meta = NewMeta();
            // one run starts every climb below: each NewTowerRun sets everything up again, and its RNG moves on
            var run = NewRun(meta, 5);
            var firstChapter = new HashSet<string>(WeaponsUpTo(0));
            Assert.Greater(firstChapter.Count, R.Kit.Count, "the first chapter has weapons enough for a kit");

            // 1. nothing collected: the first chapter's weapons stand in
            var seen = DealKits(meta, run, 30);
            Assert.IsTrue(firstChapter.IsSupersetOf(seen), "nothing collected: " + string.Join(",", seen));

            // 2. three collected, none of them the first chapter's: the kits are exactly those three
            var three = new[] { "pick", "tnt", "skull" };
            foreach (var id in three) meta.Collection.NoteItem(id, 1);
            seen = DealKits(meta, run, 30);
            CollectionAssert.AreEquivalent(three, seen, "three collected");

            // 3. more collected: only what is held is dealt, and every held weapon comes up. The Fang (a starter) and the Bell
            // (epic) are collected too, and stay out.
            var held = new HashSet<string>(three);
            foreach (var id in new[] { "dagger", "sword", "axe", "bow", "fang", "bell" })
            {
                meta.Collection.NoteItem(id, 1);
                if (id != "fang" && id != "bell") held.Add(id);
            }
            seen = DealKits(meta, run, 60);
            CollectionAssert.AreEquivalent(held, seen, "collected: " + string.Join(",", held));
            CollectionAssert.DoesNotContain(seen, "fang");
            CollectionAssert.DoesNotContain(seen, "bell");
            foreach (var id in new[] { "flame", "trident", "orb" })
                CollectionAssert.DoesNotContain(seen, id, id + " was never collected");
        }

        // The weapons dealt over `climbs` new climbs on this run, each from a full set of tickets.
        private HashSet<string> DealKits(UIManager meta, RunManager run, int climbs)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < climbs; i++)
            {
                meta.Tower.CheatAddTickets(R.MaxTickets);
                foreach (var id in KitIdsOn(run)) seen.Add(id);
            }
            return seen;
        }

        // The weapons (attack items of rarity 1 to KitMaxRarity) of chapters up to index `chapter`; none for a chapter before the first.
        private List<string> WeaponsUpTo(int chapter)
        {
            var ids = new List<string>();
            foreach (var d in _data.Items)
                if (d.Act.HitsFoes && d.Rarity >= 1 && d.Rarity <= R.KitMaxRarity && d.Chapter <= chapter) ids.Add(d.Id);
            return ids;
        }

        // The weapons a fresh climb on this run holds.
        private static string[] KitIdsOn(RunManager run)
        {
            Assert.IsTrue(run.NewTowerRun());
            var ids = new SortedSet<string>();
            foreach (var it in run.Bag.Items) ids.Add(it.Id);
            foreach (var it in run.Tray.Items) ids.Add(it.Id);
            var list = new List<string>(ids);
            return list.ToArray();
        }

        // The floor's boss (the user's call, 2026-12-14): the bosses of the chapters the Tower opens after (1-4: eight of them), chapter by
        // chapter and in wave order, two floors apiece, round and round; the same floor, the same boss; and no Bestiary asked (a save that
        // has met none gets them all: chapter 1's Hero is its wave 10, which Normal never plays).
        [Test]
        public void TheBossesRotateEveryTwoFloorsThroughTheChaptersTheTowerOpensAfter()
        {
            Assert.AreEqual(4, R.AfterChapter);
            Assert.AreEqual(2, R.FloorsPerBoss);
            var meta = NewMeta();
            var run = NewRun(meta, 3);
            Assert.AreEqual(0, meta.Collection.FoesMet, "nothing met: the Bestiary is not asked");

            var order = ChapterBosses();
            CollectionAssert.AreEqual(new[] { "paladin", "hero", "golem", "dwarfking", "lich", "deathknight", "huntress", "slayer" }, order);

            for (int floor = 1; floor <= 40; floor++)
                Assert.AreEqual(order[(floor - 1) / 2 % order.Count], BossOn(meta, run, floor), "floor " + floor);

            Assert.AreEqual("paladin", BossOn(meta, run, 1), "floors 1-2");
            Assert.AreEqual("paladin", BossOn(meta, run, 2));
            Assert.AreEqual("hero", BossOn(meta, run, 3), "floors 3-4");
            Assert.AreEqual("hero", BossOn(meta, run, 4));
            Assert.AreEqual("golem", BossOn(meta, run, 5), "floors 5-6");
            Assert.AreEqual("golem", BossOn(meta, run, 6));
            Assert.AreEqual("huntress", BossOn(meta, run, 13), "floors 13-14: the seventh");
            Assert.AreEqual("slayer", BossOn(meta, run, 16), "floors 15-16: the eighth");
            Assert.AreEqual("paladin", BossOn(meta, run, 17), "round again, sixteen floors on");
            Assert.AreEqual(BossOn(meta, run, 7), BossOn(meta, run, 7), "a floor keeps its boss");
        }

        // The Tower opening after chapter 3 instead leaves chapter 4's two out: six bosses, twelve floors round.
        [Test]
        public void OpeningTheTowerAfterChapter3LeavesChapter4sBossesOut()
        {
            int was = R.AfterChapter;
            R.AfterChapter = 3;
            try
            {
                var meta = NewMeta();
                var run = NewRun(meta, 3);
                var order = new[] { "paladin", "hero", "golem", "dwarfking", "lich", "deathknight" };
                for (int floor = 1; floor <= 40; floor++)
                    Assert.AreEqual(order[(floor - 1) / 2 % order.Length], BossOn(meta, run, floor), "floor " + floor);
            }
            finally { R.AfterChapter = was; }
        }

        // The Modes button's lock says how it opens: "Unlocks after beating Chapter 4", the gate chapter, as AFK's lock does.
        [Test]
        public void TheModesLockSaysUnlocksAfterBeatingTheGateChapter()
        {
            var meta = NewMeta(open: false);
            Assert.AreEqual(_data.Chapters[3].Id, meta.Tower.Gate.Id, "the gate is chapter 4");
            Assert.AreEqual("Unlocks after beating <style=hi>Chapter 4</style>", ModesDialog.ShutText(meta.Tower.Gate, _data));
            Assert.AreEqual("Coming soon", ModesDialog.ShutText(null, _data), "no gate chapter");
        }

        // BossPool names the bosses and their order instead (a name that is no foe, or no boss, or a repeat, is left out), and
        // FloorsPerBoss how many floors each stays (0 counts as 1).
        [Test]
        public void BossPoolAndFloorsPerBossSetTheRotation()
        {
            var meta = NewMeta();
            var run = NewRun(meta, 3);
            var pool = R.BossPool;
            int stay = R.FloorsPerBoss;
            R.BossPool = new List<string> { "dwarfking", "nobody", "warrior", "hero", "dwarfking" };
            try
            {
                Assert.AreEqual("dwarfking", BossOn(meta, run, 1));
                Assert.AreEqual("dwarfking", BossOn(meta, run, 2));
                Assert.AreEqual("hero", BossOn(meta, run, 3));
                Assert.AreEqual("hero", BossOn(meta, run, 4));
                Assert.AreEqual("dwarfking", BossOn(meta, run, 5), "two bosses, round again");
                R.FloorsPerBoss = 1;
                Assert.AreEqual("dwarfking", BossOn(meta, run, 1));
                Assert.AreEqual("hero", BossOn(meta, run, 2));
                Assert.AreEqual("dwarfking", BossOn(meta, run, 3));
                R.FloorsPerBoss = 0;
                Assert.AreEqual("hero", BossOn(meta, run, 2), "0 counts as 1");
                R.FloorsPerBoss = 3;
                Assert.AreEqual("dwarfking", BossOn(meta, run, 3));
                Assert.AreEqual("hero", BossOn(meta, run, 4));
                Assert.AreEqual("hero", BossOn(meta, run, 6));
                Assert.AreEqual("dwarfking", BossOn(meta, run, 7));
            }
            finally { R.BossPool = pool; R.FloorsPerBoss = stay; }
        }

        // Nothing to choose from (BossPool names no boss): the chapter's own boss for the wave stands in.
        [Test]
        public void WithNoBossToChooseTheChapterOwnBossStandsIn()
        {
            var meta = NewMeta();
            var run = NewRun(meta, 3);
            var was = R.BossPool;
            R.BossPool = new List<string> { "nobody", "warrior" };
            try
            {
                Assert.AreEqual("paladin", BossOn(meta, run, 1), "chapter 1, waves 1-5: wave 5's boss");
                Assert.AreEqual("hero", BossOn(meta, run, 6), "chapter 1, waves 6-10: wave 10's boss");
                Assert.AreEqual("golem", BossOn(meta, run, 11), "chapter 2");
            }
            finally { R.BossPool = was; }
        }

        // A chapter's boss wave is named for its own boss ("BOSS: Paladin of Light"); a floor deals the rotation's, so the name follows it.
        [Test]
        public void ABossWaveFloorIsNamedForTheBossItBrings()
        {
            var meta = NewMeta();
            var run = NewRun(meta, 3);
            string first = _data.Chapters[0].Waves[0].Name;
            BossOn(meta, run, 1);
            Assert.AreEqual(first, run.CurrentWave.Name, "floor 1 is not a boss wave of the chapter: its own name");
            for (int floor = 1; floor <= 40; floor++)
            {
                string boss = BossOn(meta, run, floor);
                if (run.FloorIsBoss)
                    StringAssert.Contains(_data.Enemy(boss).Name, run.CurrentWave.Name, "floor " + floor + " is named for its boss");
            }
            BossOn(meta, run, 5);
            Assert.AreEqual("BOSS: " + _data.Enemy("golem").Name, run.CurrentWave.Name, "floor 5: the Golem's, not the Paladin's");
            BossOn(meta, run, 10);
            Assert.AreEqual("BOSS: " + _data.Enemy("lich").Name, run.CurrentWave.Name, "floor 10: the Lich's, not the Hero's");
        }

        // Whichever boss it is, its HP on a floor is BossHpRef x the floor's: their own HP runs from 750 to 4800. With BossHpRef 0 each
        // keeps its own.
        [Test]
        public void ABossHasTheFloorsHpWhicheverBossItIs()
        {
            var meta = NewMeta();
            var run = NewRun(meta, 3);
            Assert.Greater(R.BossHpRef, 0f);
            meta.Tower.CheatSetFloor(14);
            Assert.IsTrue(run.NewTowerRun());
            foreach (var d in _data.Enemies)
            {
                if (!d.Boss) continue;
                run.Combat.Foes.ScaleOf(d, out float hp, out float dmg);
                Assert.AreEqual(R.BossHpRef * R.Hp(14), d.Hp * hp, 0.01f, d.Name + "'s HP on floor 14");
                Assert.AreEqual(R.Dmg(14), dmg, 1e-4f, d.Name + "'s damage factor is the floor's");
            }
            float was = R.BossHpRef;
            R.BossHpRef = 0f;
            try
            {
                foreach (var d in _data.Enemies)
                {
                    if (!d.Boss) continue;
                    run.Combat.Foes.ScaleOf(d, out float hp, out _);
                    Assert.AreEqual(R.Hp(14), hp, 1e-4f, d.Name + " keeps its own HP with no reference");
                }
            }
            finally { R.BossHpRef = was; }
        }

        // The bosses of the chapters the Tower opens after, chapter by chapter and in wave order, as the assets list them.
        private List<string> ChapterBosses()
        {
            var order = new List<string>();
            for (int c = 0; c < R.AfterChapter; c++)
            {
                var ch = _data.Chapters[c];
                foreach (var w in (ch.Uncut ?? ch).Waves)
                    if (w.IsBoss && !order.Contains(w.Boss)) order.Add(w.Boss);
            }
            return order;
        }

        // The boss a climb starting on `floor` is dealt.
        private string BossOn(UIManager meta, RunManager run, int floor)
        {
            meta.Tower.CheatSetFloor(floor);
            meta.Tower.CheatAddTickets(R.MaxTickets);
            Assert.IsTrue(run.NewTowerRun());
            return run.CurrentWave.Boss;
        }

        // A slot with an Id keeps that weapon; the others are still drawn, and not the same one.
        [Test]
        public void ASlotWithAnIdKeepsItsWeapon()
        {
            var slot = R.Kit[0];
            string was = slot.Id;
            slot.Id = "axe";
            try
            {
                for (int seed = 1; seed <= 12; seed++)
                {
                    string kit = KitOf(seed);
                    Assert.Contains("axe", kit.Split(','), "seed " + seed + ": " + kit);
                    Assert.AreEqual(R.Kit.Count, kit.Split(',').Length, "seed " + seed + ": none twice (" + kit + ")");
                }
            }
            finally { slot.Id = was; }
        }

        // The weapons a fresh climb holds, with every weapon collected, sorted, as "axe,bow,flame".
        private string KitOf(int seed)
        {
            var meta = NewMeta();
            foreach (var id in WeaponsUpTo(99)) meta.Collection.NoteItem(id, 1);
            var run = NewRun(meta, seed);
            Assert.IsTrue(run.NewTowerRun());
            var ids = new SortedSet<string>();
            foreach (var it in run.Bag.Items) ids.Add(it.Id);
            foreach (var it in run.Tray.Items) ids.Add(it.Id);
            MimicTestData.CloseRigs();
            return string.Join(",", ids);
        }

        // With a star 3 kit the owned-copy cards must be able to offer a star 3 copy at the first wave (the waves' own cap is 1
        // there), and never one above PickStarCap.
        [Test]
        public void TheDraftOffersCopiesUpToThePickStarCap()
        {
            Assert.GreaterOrEqual(R.PickStarCap, 3);
            bool copyOfTheCap = false;
            for (int seed = 1; seed <= 30; seed++)
            {
                var meta = NewMeta();
                var run = NewRun(meta, seed);
                Assert.IsTrue(run.NewTowerRun());
                foreach (var c in run.Rewards)
                {
                    if (c.Kind != RewardKind.Item) continue;
                    Assert.LessOrEqual(c.Star, Math.Max(R.PickStarCap, 2), "seed " + seed + ": " + c.Id);
                    if (c.Owned && c.Star == R.PickStarCap) copyOfTheCap = true;
                }
                MimicTestData.CloseRigs();
            }
            Assert.IsTrue(copyOfTheCap, "no seed offered a copy of the star cap");
        }

        // A floor is ONE boss and about Rules.Tower.Foes other foes (the chapter wave's mix, scaled), the boss the rotation's (a chapter
        // boss wave brings the floor's boss, not its own); and the run sends the foes it says.
        [Test]
        public void AFloorIsOneBossAndTheRulesFoesComingFast()
        {
            Assert.Greater(R.Foes, 16, "more than the first design's 16 (the user's call, 2026-12-09)");
            Assert.GreaterOrEqual(R.SpawnSpeed, 1.5f, "arriving faster than the chapter's wave sends them");
            Assert.Less(R.Foes, 60, "inside the foe pool (72) with a boss and summons on top");
            var rotation = ChapterBosses();
            foreach (int floor in new[] { 1, 3, 5, 10, 17, 25, 38 })
            {
                var meta = NewMeta();
                meta.Tower.CheatSetFloor(floor);
                var run = NewRun(meta);
                var bot = new GreedyBot(run);
                Assert.IsTrue(run.NewTowerRun());
                Pick(run, bot);
                var ch = _data.Chapters[R.ChapterOf(floor)];
                var src = (ch.Uncut ?? ch).Waves[R.WaveOf(floor)];

                var wave = run.CurrentWave;
                int normal = 0, bosses = 0;
                foreach (var s in wave.Spawns) { if (_data.Enemy(s.Type).Boss) bosses += s.N; else normal += s.N; }
                string at = "floor " + floor + " (" + ch.Id + " wave " + (R.WaveOf(floor) + 1) + ")";
                // every line keeps one foe at least, so a wave of many lines may pass the count by a few
                Assert.That(normal, Is.InRange(R.Foes - src.Spawns.Count, R.Foes + src.Spawns.Count), at + ": the foes");
                Assert.AreEqual(1, bosses, at + ": one boss");
                Assert.IsTrue(wave.IsBoss, at);
                Assert.AreEqual(rotation[(floor - 1) / R.FloorsPerBoss % rotation.Count], wave.Boss, at + ": the floor's boss of the rotation");
                foreach (var s in wave.Spawns) Assert.AreEqual(1f, s.HpMul, at + ": the chapter's own HP factors are gone");

                // the foes come SpawnSpeed times as fast as the chapter's wave sends them (a line of one foe scaled up spaces its copies
                // a second apart, a bit longer: BuildFloorWave; with few foes in the wave the stream's tail is those copies)
                int srcFoes = 0;
                foreach (var s in src.Spawns) if (!_data.Enemy(s.Type).Boss) srcFoes += s.N;
                int copies = Math.Max(1, (int)Math.Round((float)R.Foes / srcFoes));
                float srcLast = 0f;
                foreach (var s in src.Spawns)
                    if (!_data.Enemy(s.Type).Boss) srcLast = Math.Max(srcLast, s.N > 1 ? s.T + (s.N - 1) * s.Gap : s.T + (copies - 1) * 1f);

                // the foes are the wave's own kinds, the boss the last to come
                foreach (var s in src.Spawns)
                    if (!_data.Enemy(s.Type).Boss) Assert.IsTrue(HasLine(wave, s.Type), at + ": " + s.Type);
                float last = 0f;
                foreach (var s in wave.Spawns) if (!_data.Enemy(s.Type).Boss) last = Math.Max(last, s.T + (s.N - 1) * s.Gap);
                foreach (var s in wave.Spawns) if (_data.Enemy(s.Type).Boss) Assert.GreaterOrEqual(s.T, last, at + ": the boss comes last");
                Assert.LessOrEqual(last, srcLast / R.SpawnSpeed + 2f, at + ": the foes come fast");

                run.StartWave();
                Assert.AreEqual(normal + bosses, run.WaveFoes, at + ": the foes the run sends");
                MimicTestData.CloseRigs();
            }
        }

        private static bool HasLine(WaveDef wave, string type)
        {
            foreach (var s in wave.Spawns) if (s.Type == type) return true;
            return false;
        }

        // ---- a floor won, and on
        [Test]
        public void AWonFloorIsPaidAndKeptAndTheClimbGoesOnForATicket()
        {
            // the prep after the proceed is what this checks: a proceed that waits there
            R.FightAtOnce = false;
            var meta = NewMeta();
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Pick(run, bot);
            int coinsBefore = meta.Coins.Coins;
            Fight(run, bot);

            Assert.IsTrue(run.Win, "floor 1 lost");
            Assert.IsTrue(run.TowerCleared);
            Assert.AreEqual(RunPhase.Over, run.Phase);
            Assert.AreEqual(2, meta.Tower.Floor, "the next floor kept");
            Assert.AreEqual(1, meta.Tower.Best);
            Assert.IsNotNull(meta.Save.File.Tower, "the climb lives on at the result (its build stays until death)");
            Assert.AreEqual(2, meta.Save.File.Tower.TowerFloor, "as the next floor's prep");
            Assert.IsNull(meta.Save.File.Run);
            int pay = JsMath.Round(R.Coins(1));
            Assert.GreaterOrEqual(run.Earned.Coins, pay, "the floor's coins");
            Assert.GreaterOrEqual(meta.Coins.Coins - coinsBefore, pay);
            Assert.AreEqual(JsMath.Round(R.Xp(1, false)), run.Earned.Xp, "the Tower pays no XP");
            Assert.AreEqual(0, run.Earned.Xp);
            Assert.AreEqual(R.Items, run.Earned.Equipment.Count, "the floor's Equipment");
            foreach (var g in run.Earned.Equipment) Assert.AreEqual(EquipmentGainKind.Tower, g.Kind);

            Assert.IsTrue(run.CanProceed);

            // On: a ticket, the same build, floor 2 in chapter 1 (wave 2), healed a little, saved in its prep.
            int belly = run.Bag.Items.Count, tray = run.Tray.Items.Count;
            int mutations = run.Mutations.Count;
            float hp = run.Hp;
            Assert.IsTrue(run.TowerProceed());
            Assert.AreEqual(RunPhase.Prep, run.Phase);
            Assert.AreEqual(2, run.Floor);
            Assert.AreEqual(1, run.Wave);
            Assert.IsFalse(run.TowerCleared);
            Assert.AreEqual(R.MaxTickets - 1, meta.Tower.Tickets, "only the climb's start cost a ticket: a floor of a going climb is free");
            Assert.AreEqual(belly, run.Bag.Items.Count, "the build goes with it");
            Assert.AreEqual(tray, run.Tray.Items.Count);
            Assert.AreEqual(mutations, run.Mutations.Count);
            Assert.GreaterOrEqual(run.Hp, hp);
            Assert.IsNotNull(meta.Save.File.Tower);
            Assert.AreEqual(2, meta.Save.File.Tower.TowerFloor);
        }

        // "Next Battle" (the user's call, 2026-12-09): the next floor's fight starts at once, harder foes, the Mimic walking to
        // its tunnel; the build, the HP and the mutations go with it, and no prep save is left to walk back into.
        [Test]
        public void NextBattleStartsTheNextFloorsFightAtOnce()
        {
            R.FightAtOnce = true;
            var meta = NewMeta();
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Pick(run, bot);
            Fight(run, bot);
            Assert.IsTrue(run.TowerCleared, "floor 1 lost");
            float hpOne = run.FloorHp;
            int belly = run.Bag.Items.Count, tray = run.Tray.Items.Count;

            Assert.IsTrue(run.TowerProceed());
            Assert.AreEqual(RunPhase.Fight, run.Phase, "the fight starts at once");
            Assert.AreEqual(2, run.Floor);
            Assert.Greater(run.FloorHp, hpOne, "harder foes");
            Assert.Greater(run.WalkT, 0f, "the Mimic walks to the next tunnel first");
            Assert.Greater(run.WaveFoes, 0, "the floor's foes are queued");
            Assert.AreEqual(R.MaxTickets - 1, meta.Tower.Tickets, "free: only the climb's start cost a ticket");
            Assert.AreEqual(belly, run.Bag.Items.Count, "the build goes with it");
            Assert.AreEqual(tray, run.Tray.Items.Count);
            Assert.IsNull(meta.Save.File.Tower, "no prep save while the floor is fought");
            Assert.IsFalse(run.TowerCleared);

            // and it can be won like the first
            Fight(run, bot);
            Assert.IsTrue(run.TowerCleared, "floor 2 lost");
            Assert.AreEqual(3, meta.Tower.Floor);
        }

        // A floor of a going climb is free, so Next Battle works with the ticket store empty (the user's report, 2026-12-09: the result's
        // button was grey with "Next ticket in 6h 22m" after a win at 0/3; GameOverOverlay now reads CanPayContinue, as this does).
        [Test]
        public void NextBattleIsLiveWithNoTicketInStore()
        {
            R.FightAtOnce = true;
            Assert.AreEqual(0, R.ContinueTickets, "the default rule: a continue is free");
            var meta = NewMeta();
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Pick(run, bot);
            Fight(run, bot);
            Assert.IsTrue(run.TowerCleared, "floor 1 lost");
            while (meta.Tower.TrySpend()) { }
            Assert.AreEqual(0, meta.Tower.Tickets);

            Assert.IsTrue(run.CanPayContinue, "free: no ticket needed");
            Assert.IsTrue(run.CanProceed);
            Assert.IsTrue(run.TowerProceed());
            Assert.AreEqual(2, run.Floor);
            Assert.AreEqual(0, meta.Tower.Tickets, "and it took none");
        }

        // The result shows THIS floor's pay and stats, not the climb's whole total: the result's grid takes a gear tile for each piece, and a
        // tile for every floor would add a row every five floors and push its buttons off the screen. Six floors, the fourth reached
        // through Home and Next Dungeon; a chapter run's result stays its whole run's.
        [Test]
        public void TheResultShowsThisFloorsPayAndStatsNotTheClimbsTotal()
        {
            R.FightAtOnce = true;
            var meta = NewMeta();
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Pick(run, bot);
            int killsBefore = 0;
            for (int floor = 1; floor <= 6; floor++)
            {
                Fight(run, bot);
                string at = "floor " + floor + ": ";
                Assert.IsTrue(run.TowerCleared, at + "lost");
                bool boss = run.IsBossFloor(floor);
                Assert.GreaterOrEqual(run.FloorCoins, JsMath.Round(R.Coins(floor)), at + "its own coins at least");
                if (floor > 1) Assert.Less(run.FloorCoins, run.Earned.Coins, at + "not the climb's total");
                Assert.AreEqual(boss ? R.BossItems : R.Items, run.Earned.Equipment.Count - run.FloorGearFrom, at + "this floor's gear alone");
                Assert.AreEqual(R.BlueprintsOf(floor), BlueprintsFrom(run, run.FloorBlueprintsFrom), at + "this floor's blueprints alone");
                Assert.AreEqual(0, run.FloorXp, at + "the Tower pays no XP");
                var stats = run.ResultStats();
                Assert.AreEqual(1, stats.Bosses, at + "the floor's one boss, not the bosses of the climb");
                Assert.Greater(stats.Kills, 0, at + "kills");
                Assert.AreEqual(run.Stats.Kills - killsBefore, stats.Kills, at + "the kills since the floor began");
                killsBefore = run.Stats.Kills;
                if (floor == 3)
                {
                    run.Quit();
                    Assert.IsTrue(run.ContinueTowerRun(), "Next Dungeon");
                }
                else if (floor < 6) Assert.IsTrue(run.TowerProceed(), at + "Next Battle");
            }

            // the x2 doubles the floor's coins, and the tile shows exactly them
            int floorCoins = run.FloorCoins;
            if (run.DoubleOffered)
            {
                Assert.IsTrue(run.DoubleCoins());
                Assert.AreEqual(2 * floorCoins, run.FloorCoins, "the doubled floor, not the climb's total");
            }

            // a chapter run's result is its whole run's
            var chapter = NewRun(meta, 9);
            chapter.NewRun(0, false);
            Assert.AreEqual(0, chapter.FloorGearFrom);
            Assert.AreEqual(chapter.Earned.Coins, chapter.FloorCoins);
            Assert.AreSame(chapter.Stats, chapter.ResultStats());
        }

        // No ticket, no next floor: the result stays up and the climb ends there if the player goes home.
        [Test]
        public void NoTicketNoProceed()
        {
            // with the rules charging a continue (the default is free): no ticket, no next floor
            R.ContinueTickets = 1;
            var meta = NewMeta();
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Pick(run, bot);
            Fight(run, bot);
            Assert.IsTrue(run.TowerCleared);
            while (meta.Tower.TrySpend()) { }
            Assert.IsFalse(run.CanProceed);
            Assert.IsFalse(run.TowerProceed());
            Assert.AreEqual(RunPhase.Over, run.Phase);
            Assert.AreEqual(1, run.Floor);
            Assert.IsTrue(meta.Tower.HasClimb, "the climb is not lost for want of a ticket");
            Assert.IsFalse(run.DoubleOffered, "no x2 in the Tower for now");

            // a ticket comes: it goes on
            _now = T0.AddHours(8);
            Assert.IsTrue(run.CanProceed);
            Assert.IsTrue(run.TowerProceed());
            Assert.AreEqual(2, run.Floor);
        }

        // A lost floor ends the climb and keeps the floor it was on.
        [Test]
        public void ALostFloorKeepsTheFloor()
        {
            var meta = NewMeta();
            meta.Tower.CheatSetFloor(6);
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Pick(run, bot);
            // Nothing to bite with: every item out of the belly and the tray.
            foreach (var it in new System.Collections.Generic.List<ItemInstance>(run.Bag.Items)) run.Detach(it);
            foreach (var it in new System.Collections.Generic.List<ItemInstance>(run.Tray.Items)) run.Detach(it);
            Fight(run, bot);

            Assert.IsFalse(run.Win);
            Assert.IsFalse(run.TowerCleared);
            Assert.IsFalse(run.TowerProceed());
            Assert.AreEqual(6, meta.Tower.Floor, "the floor stands");
            Assert.IsFalse(meta.Tower.HasClimb, "and the climb is over: its build resets");
        }

        // ---- a lost climb, and a new one
        // Nothing to bite with: every item out of the belly and the tray, so the floor is lost.
        private static void Strip(RunManager run)
        {
            foreach (var it in new List<ItemInstance>(run.Bag.Items)) run.Detach(it);
            foreach (var it in new List<ItemInstance>(run.Tray.Items)) run.Detach(it);
        }

        // A climb just started on `floor` is a climb like any other: its draft first, the whole kit and only it, a full Mimic, and
        // nothing of a dead climb left in the run (stats, coins, gear, mutations, revive, foes, loot, boss), nothing saved yet.
        private void AssertFreshClimb(RunManager run, UIManager meta, int floor, int ticketsLeft)
        {
            string at = "the new climb on floor " + floor + ": ";
            Assert.IsTrue(run.IsTower, at + "a Tower run");
            Assert.AreEqual(floor, run.Floor, at + "the floor kept");
            Assert.AreEqual(R.WaveOf(floor), run.Wave, at + "that floor's wave");
            Assert.AreEqual(R.Hp(floor), run.FloorHp, 1e-5f, at + "that floor's strength");
            Assert.AreEqual(RunPhase.Reward, run.Phase, at + "the draft first");
            Assert.AreEqual(R.Picks, run.PicksLeft, at + "all its picks");
            Assert.AreEqual(ticketsLeft, meta.Tower.Tickets, at + "one ticket paid for it");
            Assert.IsNull(meta.Save.File.Tower, at + "nothing saved before the picks are made");
            Assert.IsFalse(meta.Tower.HasClimb, at + "no living climb yet");

            Assert.AreEqual(run.MaxHp, run.Hp, at + "a full Mimic");
            Assert.AreEqual(0f, run.Shield, at + "no shield");
            Assert.IsFalse(run.Win, at + "no win");
            Assert.IsFalse(run.TowerCleared, at + "no result up");
            Assert.IsFalse(run.Doubled, at + "no x2 taken");
            Assert.AreEqual(0, run.DoubleMark, at + "no coins behind the x2's mark");
            Assert.IsFalse(run.ReviveUsed, at + "its own revive offer");
            Assert.IsFalse(run.ReviveOpen, at + "no revive waiting");
            Assert.AreEqual(0, run.Earned.Coins, at + "no coins earned yet");
            Assert.AreEqual(0, run.Earned.Xp, at + "no XP");
            Assert.AreEqual(0, run.Earned.Equipment.Count, at + "no gear earned yet");
            Assert.AreEqual(0, run.Stats.Kills, at + "no kills");
            Assert.AreEqual(0, run.Stats.Bosses, at + "no bosses");
            Assert.AreEqual(0, run.Stats.Taken, at + "no damage taken");
            Assert.AreEqual(0, run.Mutations.Count, at + "no mutation");
            Assert.AreEqual(0, run.Combat.Enemies.Count, at + "no foe left on the field");
            Assert.IsNull(run.Boss, at + "no boss");
            Assert.AreEqual(0, run.Combat.Floor.Count, at + "no loot left on the shelf");

            // the kit: every slot's copies and nothing else, none of it merged past the kit's own stars
            int kit = 0, topStar = 1;
            foreach (var k in R.Kit)
            {
                kit += k.Belly + k.Tray;
                topStar = Math.Max(topStar, Math.Min(k.Star, _data.Rules.Star.EvolveAt - 1));
            }
            Assert.AreEqual(kit, run.Bag.Items.Count + run.Tray.Items.Count, at + "the whole kit, and only it");
            foreach (var list in new IEnumerable<ItemInstance>[] { run.Bag.Items, run.Tray.Items })
                foreach (var it in list) Assert.LessOrEqual(it.Star, topStar, at + it.Id + " is a kit star, not one the dead climb had merged to");

            // the floor's own wave is built: one boss, the floor's foes
            Assert.IsNotNull(run.CurrentWave, at + "its wave");
            int bosses = 0;
            foreach (var s in run.CurrentWave.Spawns) if (_data.Enemy(s.Type).Boss) bosses += s.N;
            Assert.AreEqual(1, bosses, at + "one boss");
        }

        // A lost climb starts again (the user's call: the floor stays, the build does not): floors 1 and 2 won, floor 3 lost; Home;
        // Play costs a ticket (the loss gave none back) and opens a fresh climb on floor 3, which can then be won, its pay its own.
        [Test]
        public void ALostClimbStartsAgainOnTheFloorKeptWithAFreshBuild()
        {
            R.FightAtOnce = true;
            var meta = NewMeta();
            var run = NewRun(meta);
            var bot = new GreedyBot(run);

            Assert.IsTrue(run.NewTowerRun());
            Pick(run, bot);
            Fight(run, bot);
            Assert.IsTrue(run.TowerCleared, "floor 1 lost");
            Assert.IsTrue(run.TowerProceed());
            Fight(run, bot);
            Assert.IsTrue(run.TowerCleared, "floor 2 lost");
            Assert.IsTrue(run.TowerProceed());
            Assert.AreEqual(3, run.Floor);
            Assert.Greater(run.Stats.Kills, 0, "the first climb fought");
            Strip(run);
            Fight(run, bot);

            Assert.IsFalse(run.Win, "floor 3 is lost");
            Assert.IsFalse(run.TowerProceed(), "no next floor from a loss");
            int deadCoins = run.Earned.Coins;
            Assert.Greater(deadCoins, 0, "floors 1 and 2 paid");
            Assert.AreEqual(3, meta.Tower.Floor, "the floor stands");
            Assert.AreEqual(2, meta.Tower.Best);
            Assert.IsFalse(meta.Tower.HasClimb, "the build is gone");
            Assert.AreEqual(R.MaxTickets - 1, meta.Tower.Tickets, "only the climb's start cost a ticket, and the loss gave none back");
            int wallet = meta.Coins.Coins;

            run.Quit();
            Assert.AreEqual(RunPhase.Menu, run.Phase);
            Assert.IsFalse(meta.Tower.HasClimb);
            Assert.IsFalse(run.ContinueTowerRun(), "Next Dungeon has no climb to carry on");
            Assert.AreEqual(R.MaxTickets - 1, meta.Tower.Tickets, "and took no ticket trying");

            Assert.IsTrue(run.NewTowerRun(), "Play");
            AssertFreshClimb(run, meta, 3, R.MaxTickets - 2);
            Assert.AreEqual(wallet, meta.Coins.Coins, "the dead climb's coins stay paid, and are not paid twice");

            // and the new climb can be won: floor 3's pay is its own, not the dead climb's added on
            Pick(run, bot);
            Assert.IsNotNull(meta.Save.File.Tower, "the picks made, the prep is saved");
            Fight(run, bot);
            Assert.IsTrue(run.TowerCleared, "floor 3 lost again");
            int pay = JsMath.Round(R.Coins(3));
            Assert.GreaterOrEqual(run.Earned.Coins, pay, "floor 3's coins");
            Assert.Less(run.Earned.Coins, pay + deadCoins, "without the dead climb's");
            Assert.AreEqual(R.Items, run.Earned.Equipment.Count, "one floor's gear");
            Assert.AreEqual(1, run.Stats.Bosses, "one boss fought");
            Assert.AreEqual(4, meta.Tower.Floor);
            Assert.AreEqual(3, meta.Tower.Best);
            Assert.IsTrue(meta.Tower.HasClimb, "a living climb again");
        }

        // The result of a loss offers Home only, but a new climb must not depend on it: started straight from the result (no Home
        // between), it is as fresh as one from the menu.
        [Test]
        public void AClimbStartedStraightFromALossIsAsFreshAsOneFromTheMenu()
        {
            var meta = NewMeta();
            meta.Tower.CheatSetFloor(4);
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Pick(run, bot);
            Strip(run);
            Fight(run, bot);
            Assert.IsFalse(run.Win);
            Assert.AreEqual(RunPhase.Over, run.Phase);

            Assert.IsTrue(run.NewTowerRun());
            AssertFreshClimb(run, meta, 4, R.MaxTickets - 2);
        }

        // Losing refunds nothing: with every ticket gone, Play waits for the next one (one every 8 hours), and the floor is
        // still there when it comes.
        [Test]
        public void ALossWithNoTicketLeftWaitsForTheNextTicketToStartAgain()
        {
            var meta = NewMeta();
            meta.Tower.CheatSetFloor(5);
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Pick(run, bot);
            while (meta.Tower.TrySpend()) { }
            Strip(run);
            Fight(run, bot);
            Assert.IsFalse(run.Win);
            Assert.AreEqual(0, meta.Tower.Tickets, "a loss refunds nothing");

            run.Quit();
            Assert.IsFalse(run.NewTowerRun(), "no ticket, no new climb");
            Assert.AreEqual(RunPhase.Menu, run.Phase);
            Assert.AreEqual(5, meta.Tower.Floor, "the floor waits");
            Assert.IsFalse(meta.Tower.HasClimb);
            _now = T0.AddHours(7);
            Assert.IsFalse(run.NewTowerRun(), "an hour short of the ticket");
            _now = T0.AddHours(8);
            Assert.IsTrue(run.NewTowerRun(), "the ticket came");
            AssertFreshClimb(run, meta, 5, 0);
        }

        // The revive offer is once a climb: a climb that took it (the ad watched) and then fell for good gives its successor its own.
        [Test]
        public void TheReviveOfADeadClimbIsBackForTheNextOne()
        {
            var meta = NewMeta();
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Pick(run, bot);
            Strip(run);
            run.StartWave();
            int steps = 0, offers = 0;
            while (run.Phase != RunPhase.Over && steps++ < MaxSteps)
            {
                if (run.ReviveOpen)
                {
                    offers++;
                    run.Revive();
                    Assert.Greater(run.Hp, 0f, "the Mimic is up again");
                }
                run.Tick(GreedyBot.Step);
            }
            Assert.AreEqual(RunPhase.Over, run.Phase);
            Assert.AreEqual(1, offers, "the offer comes once, the second fall is the end");
            Assert.IsFalse(run.Win);
            Assert.IsTrue(run.ReviveUsed);
            Assert.IsFalse(meta.Tower.HasClimb);

            run.Quit();
            Assert.IsTrue(run.NewTowerRun());
            AssertFreshClimb(run, meta, 1, R.MaxTickets - 2);
        }

        // The floors have no end: far past anything a kit can take (floor 500, the chapters round and round) the wave still builds, the
        // floor is lost on its own strength, the floor stays, and a new climb starts there.
        [Test]
        public void AnImpossibleFloorIsLostAndAClimbStartsAgainThere()
        {
            var meta = NewMeta();
            meta.Tower.CheatSetFloor(500);
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Pick(run, bot);
            Assert.Greater(run.FloorHp, 40f, "foes with forty times the HP");
            Fight(run, bot);

            Assert.IsFalse(run.Win, "nothing a kit can build wins floor 500");
            Assert.AreEqual(500, meta.Tower.Floor);
            Assert.AreEqual(499, meta.Tower.Best);
            Assert.IsFalse(meta.Tower.HasClimb);
            run.Quit();
            Assert.IsTrue(run.NewTowerRun());
            AssertFreshClimb(run, meta, 500, R.MaxTickets - 2);
        }

        // The FIGHT press drops the climb's prep save (the climb's ticket was paid by Play): a kill mid-fight cannot walk back into a
        // floor about to be lost, and a floor lost leaves none either.
        [Test]
        public void AFloorFoughtLeavesNoSaveToWalkBackInto()
        {
            var meta = NewMeta();
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Pick(run, bot);
            Assert.IsNotNull(meta.Save.File.Tower, "the prep is saved");
            run.StartWave();
            Assert.AreEqual(RunPhase.Fight, run.Phase);
            Assert.IsNull(meta.Save.File.Tower, "no prep save once the floor is fought");

            var copy = MimicTestData.NewRun(_data, meta, Seed + 1);
            copy.Feedback.Enabled = false;
            Assert.IsFalse(copy.ContinueTowerRun(), "nothing to continue");
            Assert.AreEqual(R.MaxTickets - 1, meta.Tower.Tickets, "and no ticket came back");
        }

        // The x2 pays one more of the FLOOR's coins, never the climb's earlier ones again: taken on floor 11, then on floor 12,
        // the second doubles floor 12's coins alone. (Chapter 2 on: the x2 starts at Meta.DoubleFromChapter. It is off in the Tower for
        // now, TowerRules.DoubleCoins: this is the rule for the day it goes on.)
        [Test]
        public void TheDoubleOnlyDoublesTheFloorsOwnCoins()
        {
            R.DoubleCoins = true;
            var meta = NewMeta();
            meta.Tower.CheatSetFloor(11);
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Overpower(run);
            Pick(run, bot);
            Fight(run, bot);
            Assert.IsTrue(run.TowerCleared, "floor 11 lost");
            Assert.IsTrue(run.DoubleOffered);
            int first = run.Earned.Coins;
            int wallet = meta.Coins.Coins;
            Assert.IsTrue(run.DoubleCoins());
            Assert.AreEqual(2 * first, run.Earned.Coins);
            Assert.AreEqual(wallet + first, meta.Coins.Coins);
            Assert.IsFalse(run.DoubleOffered, "once a floor");

            Assert.IsTrue(run.TowerProceed());
            Assert.IsFalse(run.DoubleOffered, "a floor still to be won: no result up");
            // what the climb earned before floor 12 is behind the mark; what the next fight's foes drop comes after it
            int mark = run.DoubleMark;
            Assert.AreEqual(2 * first, mark, "the climb's coins so far: floor 11's, doubled");
            Fight(run, bot);
            Assert.IsTrue(run.TowerCleared, "floor 12 lost");
            Assert.IsTrue(run.DoubleOffered);
            Assert.AreEqual(mark, run.DoubleMark, "the mark stays through the fight");
            int total = run.Earned.Coins;
            int floorCoins = total - mark;
            Assert.GreaterOrEqual(floorCoins, JsMath.Round(R.Coins(12)), "floor 12's own pay is in it");
            wallet = meta.Coins.Coins;
            Assert.IsTrue(run.DoubleCoins());
            Assert.AreEqual(total + floorCoins, run.Earned.Coins, "this floor's coins twice, the climb's before it once");
            Assert.AreEqual(mark + 2 * floorCoins, run.Earned.Coins);
            Assert.AreEqual(wallet + floorCoins, meta.Coins.Coins);
        }

        // A Tower floor's foes drop coins and no items (TowerRules.DropItems, the user's call, 2026-12-09): each foe pays
        // FoeCoins the moment it dies (the boss a multiple), into the wallet and the floor's coins, and nothing is left on the
        // floor for the shelf: the floor's coins are its win pay and its foes' coins, no more.
        [Test]
        public void FoesOfATowerFloorDropCoinsAndNoItems()
        {
            Assert.IsFalse(R.DropItems, "the Tower's rule");
            var meta = NewMeta();
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Pick(run, bot);
            bot.ManageBag();
            run.StartWave();
            float purse = 1f + run.Talents.Purse;
            int floor = run.Floor;

            // the first foe to die pays at once
            int coins = run.Earned.Coins, wallet = meta.Coins.Coins, steps = 0;
            while (run.Stats.Kills < 1 && steps++ < MaxSteps) run.Tick(GreedyBot.Step);
            int died = run.Stats.Kills;
            Assert.GreaterOrEqual(died, 1, "a foe died");
            Assert.AreEqual(0, run.Stats.Bosses, "the boss comes last");
            int one = JsMath.Round(R.FoeCoins(floor, false) * purse);
            Assert.GreaterOrEqual(one, 1);
            Assert.AreEqual(died * one, run.Earned.Coins - coins, "each one's coins on the spot");
            Assert.AreEqual(died * one, meta.Coins.Coins - wallet, "in the wallet");
            Assert.AreEqual(0, run.Combat.Floor.Count, "no item on the floor");

            Fight(run, bot);
            Assert.IsTrue(run.TowerCleared);
            Assert.AreEqual(0, run.Combat.Floor.Count, "no loot for the shelf");
            Assert.AreEqual(0, run.Stats.Eaten, "no item was taken");
            int bosses = run.Stats.Bosses, foes = run.Stats.Kills - bosses;
            Assert.AreEqual(1, bosses);
            Assert.Greater(foes, 1);
            int expected = JsMath.Round(R.Coins(floor) * purse)
                + foes * JsMath.Round(R.FoeCoins(floor, false) * purse)
                + bosses * JsMath.Round(R.FoeCoins(floor, true) * purse);
            Assert.AreEqual(expected, run.FloorCoins, "the win pay and each foe's coins, the boss's more");
            Assert.Greater(R.FoeCoins(floor, true), R.FoeCoins(floor, false));
        }

        // The coins a foe leaves grow with the floor, a boss's a multiple of a foe's.
        [Test]
        public void FoeCoinsGrowWithTheFloor()
        {
            Assert.GreaterOrEqual(R.FoeCoins(1, false), 1);
            Assert.Greater(R.FoeCoins(40, false), R.FoeCoins(1, false), "grows over the floors");
            for (int f = 1; f <= 40; f += 7) Assert.Greater(R.FoeCoins(f, true), R.FoeCoins(f, false), "floor " + f);
        }

        // With DropItems on, a Tower floor drops the chapter's items instead (they wait on the shelf, and no foe pays coins).
        [Test]
        public void WithItemDropsOnAFloorsFoesLeaveLootNotCoins()
        {
            R.DropItems = true;
            var meta = NewMeta();
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Pick(run, bot);
            Fight(run, bot);
            Assert.IsTrue(run.TowerCleared);
            Assert.Greater(run.Combat.Floor.Count, 0, "the drops lie on the shelf");
            float purse = 1f + run.Talents.Purse;
            Assert.AreEqual(JsMath.Round(R.Coins(run.Floor) * purse), run.FloorCoins, "only the win pay");
        }

        // The Rapid Fire booster and the game-over x2 are off in the Tower for now (TowerRules.RapidFire / DoubleCoins, the user's
        // call, 2026-12-09), on a floor of a chapter their own gates would have opened them in; a rule turns each back on.
        [Test]
        public void RapidFireAndTheDoubleAreOffInTheTower()
        {
            int chapter = Math.Max(_data.Rules.Haste.FromChapter, _data.Rules.Meta.DoubleFromChapter);
            var meta = NewMeta();
            meta.Tower.CheatSetFloor((chapter - 1) * R.FloorsPerChapter + 1);
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Overpower(run);
            Pick(run, bot);
            Assert.GreaterOrEqual(run.ChapterIndex + 1, chapter, "a floor of a chapter the gates have opened");
            bot.ManageBag();
            run.StartWave();
            for (int i = 0; i < 30; i++) run.Tick(GreedyBot.Step);
            Assert.AreEqual(RunPhase.Fight, run.Phase);
            Assert.IsFalse(run.HasteOffered, "no Rapid Fire");
            Assert.IsFalse(run.StartHaste());
            R.RapidFire = true;
            Assert.IsTrue(run.HasteOffered, "the rule turns it back on");
            R.RapidFire = false;

            Fight(run, bot);
            Assert.IsTrue(run.TowerCleared, "floor " + run.Floor + " lost");
            Assert.Greater(run.Earned.Coins, run.DoubleMark);
            Assert.IsFalse(run.DoubleOffered, "no x2");
            Assert.IsFalse(run.DoubleCoins());
            R.DoubleCoins = true;
            Assert.IsTrue(run.DoubleOffered, "the rule turns it back on");
        }

        // The build stays until death (the user's call, 2026-12-09): a won floor leaves the climb saved, Home keeps it, a new climb is
        // refused while it lives, Next Dungeon carries it on free with the same build, and dying ends it (the floor stays).
        [Test]
        public void AWonFloorLeavesALivingClimbThatHomeKeepsUntilItDies()
        {
            R.FightAtOnce = true;
            var meta = NewMeta();
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Pick(run, bot);
            Fight(run, bot);
            Assert.IsTrue(run.TowerCleared, "floor 1 lost");
            Assert.IsTrue(meta.Tower.HasClimb, "the climb lives on at the result");
            int belly = run.Bag.Items.Count, tray = run.Tray.Items.Count;

            run.Quit();
            Assert.AreEqual(RunPhase.Menu, run.Phase);
            Assert.IsTrue(meta.Tower.HasClimb, "Home keeps the build");
            Assert.AreEqual(2, meta.Save.File.Tower.TowerFloor);
            Assert.AreEqual(2, meta.Tower.Floor);
            Assert.IsFalse(run.NewTowerRun(), "a living climb is not overwritten by a new one");
            Assert.AreEqual(R.MaxTickets - 1, meta.Tower.Tickets, "and no ticket went trying");

            Assert.IsTrue(run.ContinueTowerRun(), "Next Dungeon");
            Assert.AreEqual(RunPhase.Fight, run.Phase, "the fight starts at once");
            Assert.AreEqual(2, run.Floor);
            Assert.AreEqual(R.MaxTickets - 1, meta.Tower.Tickets, "free");
            Assert.AreEqual(belly, run.Bag.Items.Count, "the build carries on");
            Assert.AreEqual(tray, run.Tray.Items.Count);
            Assert.IsFalse(meta.Tower.HasClimb, "no save while the floor is fought");

            // nothing to bite with: it dies, the floor stays and the build is gone
            foreach (var it in new List<ItemInstance>(run.Bag.Items)) run.Detach(it);
            foreach (var it in new List<ItemInstance>(run.Tray.Items)) run.Detach(it);
            Fight(run, bot);
            Assert.IsFalse(run.Win);
            Assert.IsFalse(meta.Tower.HasClimb, "dying ends the climb");
            Assert.AreEqual(2, meta.Tower.Floor, "the floor stays");
            Assert.IsFalse(run.ContinueTowerRun(), "nothing to carry on");

            run.Quit();
            Assert.IsTrue(run.NewTowerRun(), "now a new climb starts, on the floor kept");
            Assert.AreEqual(2, run.Floor);
            Assert.AreEqual(R.Picks, run.PicksLeft, "with its draft");
        }

        // Home from the first prep (the picks made, the kit and anything that did not fit on the shelf) and then Next Dungeon puts that
        // prep back and nothing more: it does not start the fight at once (FightAtOnce) and sell the shelf unseen, and it charges
        // nothing, whatever the rules say a continue costs (that floor was paid for by Play).
        [Test]
        public void NextDungeonFromTheFirstPrepPutsThePrepBackAndStartsNothing()
        {
            R.FightAtOnce = true;
            R.ContinueTickets = 1;
            var meta = NewMeta();
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Pick(run, bot);
            Assert.AreEqual(RunPhase.Prep, run.Phase);
            Assert.IsNotNull(meta.Save.File.Tower, "the prep is saved");
            Assert.IsFalse(meta.Save.File.Tower.TowerResult, "a prep, not a floor's result");
            int items = run.Bag.Items.Count + run.Tray.Items.Count;
            while (meta.Tower.TrySpend()) { }

            run.Quit();
            Assert.IsTrue(meta.Tower.HasClimb);
            Assert.IsTrue(meta.Tower.ClimbAtPrep);
            Assert.AreEqual(0, run.ContinueCost, "a saved prep costs nothing");
            Assert.IsTrue(run.CanContinueClimb, "and needs no ticket: Play paid for this floor");
            Assert.IsTrue(run.ContinueTowerRun());
            Assert.AreEqual(RunPhase.Prep, run.Phase, "the prep, not the fight");
            Assert.AreEqual(1, run.Floor);
            Assert.AreEqual(0, meta.Tower.Tickets, "nothing charged");
            Assert.AreEqual(items, run.Bag.Items.Count + run.Tray.Items.Count, "the same build");
            Assert.IsNotNull(meta.Save.File.Tower, "still saved: Home again keeps it");
            run.Quit();
            Assert.IsTrue(meta.Tower.HasClimb);

            // and the floor is then fought as any prep's: FIGHT
            Assert.IsTrue(run.ContinueTowerRun());
            run.StartWave();
            Assert.AreEqual(RunPhase.Fight, run.Phase);
        }

        // A floor going on with FightAtOnce off is a saved prep too: Home and Next Dungeon neither heals nor charges for it a second time.
        [Test]
        public void NextDungeonFromAPrepOfAFloorGoingOnNeitherHealsNorChargesTwice()
        {
            R.FightAtOnce = false;
            R.ContinueTickets = 1;
            var meta = NewMeta();
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Pick(run, bot);
            Fight(run, bot);
            Assert.IsTrue(run.TowerCleared, "floor 1 lost");
            Assert.IsTrue(meta.Save.File.Tower.TowerResult, "a result: its next floor is still to be paid for");
            typeof(RunManager).GetProperty("Hp").GetSetMethod(true).Invoke(run, new object[] { 50f });
            Assert.IsTrue(run.TowerProceed());
            Assert.AreEqual(RunPhase.Prep, run.Phase, "the next floor's prep");
            Assert.AreEqual(R.MaxTickets - 2, meta.Tower.Tickets, "the continue was paid at Next Battle");
            float healed = run.Hp;
            Assert.Greater(healed, 50f, "Next Battle healed a little");
            Assert.IsFalse(meta.Save.File.Tower.TowerResult, "the saved prep");

            run.Quit();
            Assert.IsTrue(run.ContinueTowerRun());
            Assert.AreEqual(RunPhase.Prep, run.Phase);
            Assert.AreEqual(2, run.Floor);
            Assert.AreEqual(R.MaxTickets - 2, meta.Tower.Tickets, "not charged a second time for the same floor");
            Assert.AreEqual(healed, run.Hp, "not healed a second time");
        }

        // Next Battle leaves the walk to the tunnel for the next fight; with FightAtOnce off that fight may never come (Home from the
        // prep), and the walk must not carry over into a chapter run's first wave, which has none.
        [Test]
        public void ANextBattleLeftInPrepLeavesNoWalkForTheNextChapterRun()
        {
            R.FightAtOnce = false;
            var meta = NewMeta();
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Pick(run, bot);
            Fight(run, bot);
            Assert.IsTrue(run.TowerProceed());
            Assert.AreEqual(RunPhase.Prep, run.Phase);
            run.Quit();

            run.NewRun(0, false);
            run.StartWave();
            Assert.AreEqual(0f, run.WalkT, "a chapter run's first wave has no walk to its tunnel");
        }

        // With the rules charging a continue, Next Battle and Next Dungeon both pay it: Home and then Next Dungeon is no way round.
        [Test]
        public void ContinuingCostsTicketsWhenTheRulesSayAndEveryPathPaysIt()
        {
            R.ContinueTickets = 1;
            R.FightAtOnce = true;
            var meta = NewMeta();
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Pick(run, bot);
            Fight(run, bot);
            Assert.IsTrue(run.TowerCleared, "floor 1 lost");
            Assert.AreEqual(R.MaxTickets - 1, meta.Tower.Tickets);

            run.Quit();
            Assert.IsTrue(run.ContinueTowerRun(), "Next Dungeon pays");
            Assert.AreEqual(R.MaxTickets - 2, meta.Tower.Tickets);
            Fight(run, bot);
            Assert.IsTrue(run.TowerCleared, "floor 2 lost");
            Assert.IsTrue(run.TowerProceed(), "Next Battle pays");
            Assert.AreEqual(R.MaxTickets - 3, meta.Tower.Tickets);
            Fight(run, bot);
            Assert.IsTrue(run.TowerCleared, "floor 3 lost");

            // no ticket: neither goes on, and the climb is kept
            Assert.IsFalse(run.CanProceed);
            Assert.IsFalse(run.TowerProceed());
            run.Quit();
            Assert.IsFalse(run.ContinueTowerRun(), "no ticket for Next Dungeon");
            Assert.IsTrue(meta.Tower.HasClimb, "the climb waits");
            _now = T0.AddHours(8);
            Assert.IsTrue(run.ContinueTowerRun(), "a ticket came");
            Assert.AreEqual(4, run.Floor);
        }

        // A chapter run and a living climb each keep their own save.
        [Test]
        public void AChapterRunAndALivingClimbKeepTheirOwnSaves()
        {
            var meta = NewMeta();
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Pick(run, bot);
            Fight(run, bot);
            Assert.IsTrue(meta.Tower.HasClimb);

            var chapter = NewRun(meta, 9);
            chapter.NewRun(0, false);
            Assert.IsNotNull(meta.Save.File.Run, "the chapter run's prep is saved");
            Assert.IsFalse(meta.Save.File.Run.Tower);
            Assert.IsTrue(meta.Tower.HasClimb, "the climb is still there");
            chapter.Quit();
            Assert.IsNull(meta.Save.File.Run, "the chapter run's Home drops its own save");
            Assert.IsTrue(meta.Tower.HasClimb, "and not the climb's");
        }

        // A tower save an older build left in the chapter run's slot moves to the climb's.
        [Test]
        public void ATowerSaveInTheChapterSlotMovesToTheClimbSlot()
        {
            var file = new SaveFile { Run = new RunSave { Chapter = _data.Chapters[0].Id, Tower = true, TowerFloor = 5, Wave = 4 } };
            var meta = MimicTestData.NewMeta(file);
            NewRun(meta);
            Assert.IsNull(meta.Save.File.Run);
            Assert.IsNotNull(meta.Save.File.Tower);
            Assert.AreEqual(5, meta.Save.File.Tower.TowerFloor);
        }

        // A rewarded video gives a ticket while the store is not full, never past it, and the clock follows.
        [Test]
        public void AVideosTicketComesWhileTheStoreIsNotFull()
        {
            var meta = NewMeta();
            var tower = meta.Tower;
            Assert.IsFalse(tower.AddTicket(), "full: nothing for a video");
            Assert.IsTrue(tower.TrySpend(2), "two at once");
            Assert.AreEqual(R.MaxTickets - 2, tower.Tickets);
            Assert.IsFalse(tower.TrySpend(R.MaxTickets), "not more than there are");
            Assert.IsTrue(tower.AddTicket());
            Assert.AreEqual(R.MaxTickets - 1, tower.Tickets);
            Assert.AreNotEqual(TimeSpan.Zero, tower.UntilNext, "one more to wait for");
            Assert.IsTrue(tower.AddTicket());
            Assert.AreEqual(R.MaxTickets, tower.Tickets);
            Assert.AreEqual(TimeSpan.Zero, tower.UntilNext, "full again: no clock");
            Assert.IsFalse(tower.AddTicket());
        }

        // The Free Ticket videos are limited a UTC day (the user's call, 2026-12-14: Rules.Tower.AdTicketsPerDay, 2): each one watched takes one
        // of the day's, with none left no more ticket comes, a full store takes none and spends none, the next UTC day brings them back and the
        // device clock set back refunds nothing.
        [Test]
        public void TheFreeTicketVideosAreLimitedToTheRulesAUtcDay()
        {
            Assert.AreEqual(2, R.AdTicketsPerDay);
            var meta = NewMeta();
            var tower = meta.Tower;
            _now = new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc);
            Assert.AreEqual(2, tower.AdsLeft, "a new save has them all");

            Assert.IsFalse(tower.AddTicket(), "full: nothing for a video");
            Assert.AreEqual(2, tower.AdsLeft, "and no video spent");

            tower.CheatAddTickets(-99);
            Assert.IsTrue(tower.AddTicket());
            Assert.AreEqual(1, tower.AdsLeft);
            Assert.IsTrue(tower.AddTicket());
            Assert.AreEqual(0, tower.AdsLeft);
            Assert.AreEqual(2, tower.Tickets);
            Assert.IsFalse(tower.AddTicket(), "the day's videos are used up");
            Assert.AreEqual(2, tower.Tickets, "and no ticket came");

            _now = new DateTime(2026, 12, 14, 23, 59, 0, DateTimeKind.Utc);
            Assert.AreEqual(0, tower.AdsLeft, "still the same UTC day");

            _now = new DateTime(2026, 12, 15, 0, 1, 0, DateTimeKind.Utc);
            Assert.AreEqual(2, tower.AdsLeft, "a new UTC day brings them back");
            tower.CheatAddTickets(-99);
            Assert.IsTrue(tower.AddTicket());
            Assert.AreEqual(1, tower.AdsLeft);

            _now = new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);
            Assert.AreEqual(1, tower.AdsLeft, "the clock set back to the day before refunds none");

            // the count is in the save: a manager on the same save sees it
            var save = meta.Save;
            Assert.AreEqual(1, save.Meta.TowerAdCount);
            Assert.AreEqual(QuestManager.DayOf(new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc)), save.Meta.TowerAdDay);

            tower.CheatResetAds();
            Assert.AreEqual(2, tower.AdsLeft);
        }

        // A limit of 0 takes the Free Ticket away.
        [Test]
        public void ALimitOfZeroLeavesNoFreeTicketVideo()
        {
            int was = R.AdTicketsPerDay;
            try
            {
                R.AdTicketsPerDay = 0;
                var meta = NewMeta();
                meta.Tower.CheatAddTickets(-99);
                Assert.AreEqual(0, meta.Tower.AdsLeft);
                Assert.IsFalse(meta.Tower.AddTicket());
            }
            finally { R.AdTicketsPerDay = was; }
        }

        // The Tower's screens are on UIRoot.prefab and nothing on them is left unwired: a field added to a script is not wired by itself,
        // and an empty one would only show as an error in the menu (the Modes button on the Play tab, the Modes list, the Tower popup,
        // the Next Battle button, the draft's circles, the TowerManager).
        [Test]
        public void TheTowerScreensAreOnThePrefabAndWired()
        {
            var root = UnityEditor.PrefabUtility.LoadPrefabContents("Assets/_Mimic/Prefabs/UI/UIRoot.prefab");
            try
            {
                AssertWired(root.GetComponentInChildren<ModesDialog>(true), "ModesDialog");
                AssertWired(root.GetComponentInChildren<TowerDialog>(true), "TowerDialog");
                AssertWired(root.GetComponentInChildren<TowerManager>(true), "TowerManager");
                AssertWired(root.GetComponentInChildren<PlayPage>(true), "PlayPage", "_modes", "_modesBob", "_modesBadge", "_modesInfo", "_modesArt", "_modesLock");
                AssertWired(root.GetComponentInChildren<UiDialogs>(true), "UiDialogs", "_modes", "_tower");
                AssertWired(root.GetComponent<UIManager>(), "UIManager", "_tower");
                AssertWired(root.GetComponentInChildren<GameOverOverlay>(true), "GameOverOverlay", "_proceed", "_proceedLabel", "_tip");
                AssertWired(root.GetComponentInChildren<RewardOverlay>(true), "RewardOverlay", "_dots");
                AssertWired(root.GetComponentInChildren<PickDots>(true), "PickDots");

                // a popup opened over another comes after it, to draw on top (UiDialogs.OpenOver)
                var dialogs = root.transform.Find("Dialogs");
                Assert.Greater(dialogs.Find("Tower").GetSiblingIndex(), dialogs.Find("Modes").GetSiblingIndex(), "the Tower popup draws over the Modes list");
            }
            finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
        }

        // A tap on a result tile of gear or blueprints names it (the user's call, 2026-12-14): the tile has a see-through Image to take the tap
        // and a Button wired on the prefab; it says nothing while it has no name, and a pooled tile given none again forgets the last.
        [Test]
        public void AResultTileNamesItselfWhenTappedAndOnlyThen()
        {
            var root = UnityEditor.PrefabUtility.LoadPrefabContents("Assets/_Mimic/Prefabs/UI/UIRoot.prefab");
            try
            {
                var chip = root.GetComponentInChildren<GameOverOverlay>(true).GetComponentInChildren<GainChip>(true);
                AssertWired(chip, "GainChip", "_tap");
                var hit = chip.GetComponent<UnityEngine.UI.Image>();
                Assert.IsTrue(hit != null && hit.raycastTarget, "the tile's own pictures take no tap: its root Image does");
                // edit mode runs no Awake
                typeof(GainChip).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(chip, null);
                var button = chip.GetComponent<UnityEngine.UI.Button>();
                string heard = null;
                int calls = 0;
                Action<GainChip> hear = c => { heard = c.Name; calls++; };

                button.onClick.Invoke();
                Assert.AreEqual(0, calls, "no name: quiet");
                chip.Named("Iron Sword", hear);
                button.onClick.Invoke();
                Assert.AreEqual(1, calls);
                Assert.AreEqual("Iron Sword", heard);
                chip.Named(null, null);
                button.onClick.Invoke();
                Assert.AreEqual(1, calls, "named again with none: quiet");
            }
            finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
        }

        // The Modes button appears with the Tower (the user's call, 2026-12-14: the unlock reveal, as the tabs'): the win that first beats the
        // gate chapter opens it and queues its reveal once (the menu plays it on the Play tab). Not chapters before it, not a loss, not a
        // second win, and a save that opened the Tower by other means queues nothing.
        [Test]
        public void BeatingTheGateChapterOpensTheModesAndQueuesTheirRevealOnce()
        {
            var gameOver = typeof(RunManager).GetMethod("GameOver", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var run = MimicTestData.NewRun(_data, 11, out var meta);
            run.Feedback.Enabled = false;
            int gateIndex = Math.Max(1, R.AfterChapter) - 1;
            Assert.AreEqual(3, gateIndex, "the Tower opens after chapter 4");
            int ModesNews()
            {
                int n = 0;
                foreach (var item in meta.Save.Meta.News) if (item.Kind == NewsKind.Feature && item.Id == NewsItem.ModesId) n++;
                return n;
            }

            Assert.IsFalse(meta.Tower.ModesOpen, "a new save has no Modes");
            for (int c = 0; c < gateIndex; c++)
            {
                run.NewRun(c, false);
                gameOver.Invoke(run, new object[] { true });
                Assert.IsFalse(meta.Tower.ModesOpen, "chapter " + (c + 1) + "'s win opened the Modes");
                Assert.AreEqual(0, ModesNews());
            }
            run.NewRun(gateIndex, false);
            gameOver.Invoke(run, new object[] { false });
            Assert.IsFalse(meta.Tower.ModesOpen, "the gate chapter lost opened the Modes");
            Assert.AreEqual(0, ModesNews());

            run.NewRun(gateIndex, false);
            gameOver.Invoke(run, new object[] { true });
            Assert.IsTrue(meta.Tower.ModesOpen);
            Assert.AreEqual(1, ModesNews(), "the gate chapter's win queued the Modes reveal");

            run.NewRun(gateIndex, false);
            gameOver.Invoke(run, new object[] { true });
            Assert.AreEqual(1, ModesNews(), "a second win queued another");
        }

        // The gear tile's bubble names the rarities the floor can pay, not just "Random Gear" (the rarity is rolled piece by piece, and the
        // tile's colour is only the best of them): the rules' own weights, so a retune shows.
        [Test]
        public void TheGearTileNamesTheRaritiesAFloorCanPay()
        {
            Assert.AreEqual("Random Common or Rare Gear", TowerDialog.GearName(new List<float> { 80f, 20f }), "a floor");
            Assert.AreEqual("Random Rare or Epic Gear", TowerDialog.GearName(new List<float> { 0f, 70f, 30f }), "a boss floor");
            Assert.AreEqual("Random Epic Gear", TowerDialog.GearName(new List<float> { 0f, 0f, 5f }), "one rarity only");
            Assert.AreEqual("Random Common, Rare or Epic Gear", TowerDialog.GearName(new List<float> { 1f, 1f, 1f }), "three");
            Assert.AreEqual("Random Gear", TowerDialog.GearName(new List<float>()), "no weights");
            var t = new TowerRules();
            Assert.AreEqual("Random Common or Rare Gear", TowerDialog.GearName(t.RarityWeights), "the shipped floor");
            Assert.AreEqual("Random Rare or Epic Gear", TowerDialog.GearName(t.BossRarityWeights), "the shipped boss floor");
        }

        // A tap on a reward tile names it in a bubble (TipBubble): each tile is a Button whose frame takes the tap, the bubble is fully
        // wired and starts hidden, and it is out of the popup's layout so it neither moves the tiles nor grows the panel.
        [Test]
        public void TheRewardTilesHaveATapAndABubbleThatStartsHidden()
        {
            var root = UnityEditor.PrefabUtility.LoadPrefabContents("Assets/_Mimic/Prefabs/UI/UIRoot.prefab");
            try
            {
                var dialog = root.GetComponentInChildren<TowerDialog>(true);
                var so = new UnityEditor.SerializedObject(dialog);
                foreach (var field in new[] { "_coinsTile", "_gearTile", "_blueprintsTile" })
                {
                    var tile = so.FindProperty(field).objectReferenceValue as UnityEngine.UI.Button;
                    Assert.IsNotNull(tile, "TowerDialog." + field + " is not a Button");
                    Assert.IsNotNull(tile.targetGraphic, field + " has no frame to take the tap");
                    Assert.IsTrue(tile.targetGraphic.raycastTarget, field + "'s frame does not take raycasts: a tap would go to the backdrop and close the popup");
                    Assert.IsTrue(tile.targetGraphic.transform.IsChildOf(tile.transform), field + "'s frame is not inside its tile");
                }

                var tip = so.FindProperty("_tip").objectReferenceValue as TipBubble;
                Assert.IsNotNull(tip, "TowerDialog._tip is not a TipBubble");
                AssertWired(tip, "TipBubble");
                var bubble = (UnityEngine.RectTransform)new UnityEditor.SerializedObject(tip).FindProperty("_bubble").objectReferenceValue;
                Assert.IsFalse(bubble.gameObject.activeSelf, "the bubble starts hidden");
                Assert.IsTrue(tip.transform.IsChildOf(dialog.Panel), "the bubble is inside the popup's panel (it closes with it)");
                var ignore = tip.GetComponent<UnityEngine.UI.LayoutElement>();
                Assert.IsTrue(ignore != null && ignore.ignoreLayout, "the bubble's host is out of the panel's layout");
            }
            finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
        }

        // Every object reference of the component is set (none: `only` names the ones that must be).
        private static void AssertWired(UnityEngine.Object component, string label, params string[] only)
        {
            Assert.IsNotNull(component, label + " is not on the prefab");
            var so = new UnityEditor.SerializedObject(component);
            if (only.Length > 0)
            {
                foreach (var name in only)
                {
                    var prop = so.FindProperty(name);
                    Assert.IsNotNull(prop, label + "." + name + " does not exist");
                    Assert.IsNotNull(prop.objectReferenceValue, label + "." + name + " is not wired");
                }
                return;
            }
            var it = so.GetIterator();
            it.Next(true);
            while (it.Next(false))
                if (it.propertyType == UnityEditor.SerializedPropertyType.ObjectReference && !it.propertyPath.StartsWith("m_"))
                    Assert.IsNotNull(it.objectReferenceValue, label + "." + it.propertyPath + " is not wired");
        }

        // ---- save and resume
        [Test]
        public void ATowerClimbResumesFromItsPrep()
        {
            R.FightAtOnce = false;
            var meta = NewMeta();
            meta.Tower.CheatSetFloor(13);
            var run = NewRun(meta);
            var bot = new GreedyBot(run);
            Assert.IsTrue(run.NewTowerRun());
            Pick(run, bot);
            bot.ManageBag();
            run.SaveRun();

            string json = JsonConvert.SerializeObject(meta.Save.File, MimicTestData.SaveSettings);
            var loaded = JsonConvert.DeserializeObject<SaveFile>(json, MimicTestData.SaveSettings);
            var copy = MimicTestData.NewRun(_data, MimicTestData.NewMeta(loaded), Seed + 1);
            copy.Feedback.Enabled = false;
            Assert.IsTrue(copy.ContinueTowerRun(), "ContinueTowerRun refused the climb");

            Assert.AreEqual(RunPhase.Prep, copy.Phase);
            Assert.IsTrue(copy.IsTower);
            Assert.AreEqual(13, copy.Floor);
            Assert.AreEqual(run.Wave, copy.Wave);
            Assert.AreEqual(run.ChapterIndex, copy.ChapterIndex);
            Assert.AreEqual(run.Chapter.Id, copy.Chapter.Id);
            Assert.AreEqual(0, copy.PicksLeft);
            Assert.AreEqual(run.Bag.Items.Count, copy.Bag.Items.Count, "belly items");
            Assert.AreEqual(run.Tray.Items.Count, copy.Tray.Items.Count, "tray items");
            Assert.AreEqual(run.Bag.OpenCount(), copy.Bag.OpenCount(), "open cells");
            Assert.AreEqual(run.Tray.OpenCols, copy.Tray.OpenCols);
            foreach (var list in new System.Collections.Generic.IEnumerable<ItemInstance>[] { run.Bag.Items, run.Tray.Items })
                foreach (var it in list) Assert.AreEqual(Count(run, it.Id), Count(copy, it.Id), it.Id);
            Assert.AreEqual(run.FloorHp, copy.FloorHp, 1e-5f);
        }
    }
}
