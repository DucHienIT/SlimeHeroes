using System.Collections.Generic;
using System.Linq;
using Imba.Equipment;
using NUnit.Framework;

namespace Mimic.Tests
{
    // The Equipment module through EquipmentManager, on in-memory saves: the save document holds the bag, a
    // fresh save gets the starter items, coins come from the wallet, and what the Mimic wears reaches a run.
    public class EquipmentTests
    {
        private const string Common = "100002";
        private const string Rare = "100102";

        private static EquipmentItemData MergedRare(UIManager meta)
        {
            var s = meta.Equipment.Service;
            var info = s.GetInfo(Common);
            s.AddToBag(new List<EquipmentInfData> { info, info, info });
            return s.Merge(s.Bag.Where(i => i.Id == Common).Take(3).ToList());
        }

        [Test]
        public void FreshSaveGetsTheStarterItemsOnce()
        {
            var meta = MimicTestData.NewMeta();
            var starter = meta.Equipment.Service.Database.starterItemIds;
            Assert.AreEqual(starter.Count, meta.Equipment.Service.Bag.Count, "a fresh save starts with the starter items");

            var again = MimicTestData.NewMeta(meta.Save.File);
            Assert.AreEqual(starter.Count, again.Equipment.Service.Bag.Count, "the same save never gets them twice");
            Assert.AreEqual(starter.Count, MimicTestData.NewMeta().Equipment.Service.Bag.Count, "another fresh save gets them too");
        }

        [Test]
        public void BagAndSlotsLiveInTheSave()
        {
            var meta = MimicTestData.NewMeta();
            var rare = MergedRare(meta);
            Assert.AreEqual(Rare, rare.Id);
            meta.Equipment.Service.Equip(EquipmentManager.MimicId, rare);

            var reloaded = MimicTestData.NewMeta(meta.Save.File).Equipment.Service;
            Assert.AreEqual(Rare, reloaded.GetEquipped(EquipmentManager.MimicId, reloaded.GetEquipmentType(Rare))?.Id);
        }

        // A level up costs wallet coins and blueprints of the item's slot (2026-12-04): short of either, nothing is
        // spent and the item stays.
        [Test]
        public void UpgradeSpendsCoinsAndBlueprints()
        {
            var meta = MimicTestData.NewMeta();
            var rare = MergedRare(meta);
            var s = meta.Equipment.Service;
            var slot = s.GetEquipmentType(rare.Id);
            int price = s.GetUpgradePrice(rare), need = s.GetUpgradeBlueprints(rare);
            Assert.Greater(need, 0, "level 2 takes blueprints");
            Assert.AreEqual(0, s.GetBlueprints(slot));

            meta.Coins.Add(price);
            Assert.AreEqual(UpgradeResult.NotEnoughBlueprints, s.TryUpgrade(rare));
            Assert.AreEqual(price, meta.Coins.Coins, "no coins spent without the blueprints");
            Assert.AreEqual(0, rare.Level);

            meta.Coins.TrySpend(price);
            s.AddBlueprints(slot, need);
            Assert.AreEqual(UpgradeResult.NotEnoughCoins, s.TryUpgrade(rare));
            Assert.AreEqual(need, s.GetBlueprints(slot), "no blueprints spent without the coins");

            meta.Coins.Add(price);
            Assert.AreEqual(UpgradeResult.Success, s.TryUpgrade(rare));
            Assert.AreEqual(0, meta.Coins.Coins);
            Assert.AreEqual(0, s.GetBlueprints(slot));
            Assert.AreEqual(1, rare.Level);
        }

        // The prices are the sheet's (Equipment_UpgradeCost.xlsx, 2026-12-04): coins and blueprints for every level
        // past the first, the totals to a Common's and an Immortal2's cap as the sheet sums them.
        [Test]
        public void UpgradePricesAreTheSheets()
        {
            var rows = MimicTestData.NewMeta().Equipment.Service.Database.upgradeCost.Data;
            foreach (var row in rows)
                if (row.Level >= 2)
                {
                    Assert.Greater(row.Coin, 0, "level " + row.Level + " coins");
                    Assert.Greater(row.Blueprint, 0, "level " + row.Level + " blueprints");
                }
            var level2 = rows.First(r => r.Level == 2);
            Assert.AreEqual(100, level2.Coin);
            Assert.AreEqual(1, level2.Blueprint);
            Assert.AreEqual(25950, rows.Where(r => r.Level <= 30).Sum(r => (long)r.Coin), "a Common to level 30");
            Assert.AreEqual(302, rows.Where(r => r.Level <= 30).Sum(r => r.Blueprint));
            Assert.AreEqual(226453350L, rows.Where(r => r.Level <= 210).Sum(r => (long)r.Coin), "an Immortal2 to level 210");
            Assert.AreEqual(86802, rows.Where(r => r.Level <= 210).Sum(r => r.Blueprint));
        }

        // Six blueprint types, one per slot, each with a name and an icon; what is owned lives in the save.
        [Test]
        public void BlueprintsLiveInTheSave()
        {
            var meta = MimicTestData.NewMeta();
            var s = meta.Equipment.Service;
            foreach (TypeEquipment slot in System.Enum.GetValues(typeof(TypeEquipment)))
            {
                var info = s.GetBlueprintInfo(slot);
                Assert.IsNotNull(info, slot + " has a blueprint type");
                Assert.IsFalse(string.IsNullOrEmpty(info.Name), slot + " name");
                Assert.AreEqual(info.Name, meta.Equipment.BlueprintName(slot), slot + ": the name a result tile gives when tapped");
                Assert.IsNotNull(info.Icon, slot + " icon");
            }
            Assert.IsNotNull(s.GenericBlueprintIcon);

            s.AddBlueprints(TypeEquipment.Hat, 7);
            s.AddBlueprints(TypeEquipment.Ring, 2);
            s.AddBlueprints(TypeEquipment.Ring, -5);
            var reloaded = MimicTestData.NewMeta(meta.Save.File).Equipment.Service;
            Assert.AreEqual(7, reloaded.GetBlueprints(TypeEquipment.Hat));
            Assert.AreEqual(0, reloaded.GetBlueprints(TypeEquipment.Ring), "never below 0");
            Assert.AreEqual(0, reloaded.GetBlueprints(TypeEquipment.Gloves));
        }

        // A won run drops WinBlueprints x the chapter's reward multiplier, stacked by slot type, into the store.
        [Test]
        public void WinDropsBlueprints()
        {
            var meta = MimicTestData.NewMeta();
            var s = meta.Equipment.Service;
            int count = meta.Equipment.WinBlueprintCount(2f);
            Assert.Greater(count, 0);
            var gains = new List<BlueprintGain>();
            meta.Equipment.GrantWinBlueprints(2f, new Rng(5), gains);
            Assert.AreEqual(count, gains.Sum(g => g.Count));
            Assert.AreEqual(gains.Count, gains.Select(g => g.Type).Distinct().Count(), "one stack per type");
            foreach (var g in gains) Assert.AreEqual(g.Count, s.GetBlueprints(g.Type), g.Type + " into the store");
        }

        // Every bonus type other than Max HP % (that one is in the hero's HP) lands in its run value.
        [TestCase(TypeBonus.BonusDamage)]
        [TestCase(TypeBonus.BonusAtkRate)]
        [TestCase(TypeBonus.BonusReduceCooldown)]
        [TestCase(TypeBonus.BonusAtkRange)]
        [TestCase(TypeBonus.BonusCritChance)]
        [TestCase(TypeBonus.BonusCritDamage)]
        [TestCase(TypeBonus.BonusResourceGenerate)]
        [TestCase(TypeBonus.BonusBulletSpd)]
        [TestCase(TypeBonus.BonusReduceDmgFromMob)]
        [TestCase(TypeBonus.BonusGoldFromBattle)]
        public void EachBonusReachesItsRunValue(TypeBonus bonus)
        {
            var meta = MimicTestData.NewMeta();
            var s = meta.Equipment.Service;
            var info = s.AllItems.FirstOrDefault(i => s.GetActiveAndLocked(i).Active.Sum(r => r.GetBonus(bonus)) > 0f);
            if (info == null) Assert.Ignore("no item in the config has " + bonus);
            var item = s.CreateItem(info);
            s.AddToBag(item);
            s.Equip(EquipmentManager.MimicId, item);

            var before = meta.Talents.Effects();
            var after = meta.Equipment.Apply(meta.Talents.Effects());
            float want = s.GetTotalBonusPercent(EquipmentManager.MimicId, bonus) / 100f;
            Assert.Greater(want, 0f);
            Assert.AreEqual(want, RunValue(after, bonus) - RunValue(before, bonus), 1e-5f, info.ID + " " + bonus);
        }

        private static float RunValue(TalentEffects fx, TypeBonus bonus)
        {
            switch (bonus)
            {
                case TypeBonus.BonusDamage: return fx.Dmg;
                case TypeBonus.BonusAtkRate:
                case TypeBonus.BonusReduceCooldown: return fx.Spd;
                case TypeBonus.BonusAtkRange: return fx.Range;
                case TypeBonus.BonusCritChance: return fx.CritRate;
                case TypeBonus.BonusCritDamage: return fx.CritDmg;
                case TypeBonus.BonusResourceGenerate: return fx.Magnet;
                case TypeBonus.BonusBulletSpd: return fx.ShotSpd;
                case TypeBonus.BonusReduceDmgFromMob: return fx.Defense;
                case TypeBonus.BonusGoldFromBattle: return fx.Purse;
                default: throw new System.ArgumentOutOfRangeException(nameof(bonus));
            }
        }

        // Every level up to a rarity's cap has a price.
        [Test]
        public void UpgradePricesCoverEveryLevel()
        {
            var s = MimicTestData.NewMeta().Equipment.Service;
            foreach (var rule in s.Database.rankUp.Data)
                for (int level = 2; level <= rule.UpgradeLvMax; level++)
                    Assert.IsTrue(s.Database.upgradeCost.Data.Any(c => c.Level == level), rule.Rarity + " has no price for level " + level);
        }

        [Test]
        public void MergeEqualsADroppedItem()
        {
            var meta = MimicTestData.NewMeta();
            var rare = MergedRare(meta);
            var dropped = meta.Equipment.Service.CreateItem(meta.Equipment.Service.GetInfo(Rare));
            Assert.AreEqual(dropped.Damage, rare.Damage);
            Assert.AreEqual(dropped.HP, rare.HP);
        }

        // The left slots (weapon, ring, necklace) give Attack only, the right ones (hat, shirt, gloves) HP only: in
        // the rows, on level up and on merge.
        [Test]
        public void LeftSlotsGiveAttackRightSlotsHp()
        {
            var meta = MimicTestData.NewMeta();
            var s = meta.Equipment.Service;
            foreach (var row in s.AllItems)
            {
                bool left = row.Type == TypeEquipment.SubWeapon || row.Type == TypeEquipment.Ring || row.Type == TypeEquipment.Necklace;
                Assert.AreEqual(left, s.GrowsDamage(row.Type), row.ID);
                Assert.AreEqual(0, left ? row.HP : row.Damage, row.ID + " has the other side's stat");
            }

            meta.Coins.Add(100000);
            meta.Equipment.CheatBlueprints(100);
            foreach (TypeEquipment slot in System.Enum.GetValues(typeof(TypeEquipment)))
            {
                var item = Item(s, slot, TypeRarity.Rare);
                s.AddToBag(item);
                var rule = s.GetRankUpInfo(TypeRarity.Rare);
                int hp = item.HP, damage = item.Damage;
                Assert.AreEqual(UpgradeResult.Success, s.TryUpgrade(item));
                bool left = s.GrowsDamage(slot);
                Assert.AreEqual(damage + (left ? rule.DamageLevelUp : 0), item.Damage, slot + " level up");
                Assert.AreEqual(hp + (left ? 0 : rule.HPLevelUp), item.HP, slot + " level up");
            }
        }

        // A merge adds the new rarity's rank-up gain on top of the row: a merged Rare is its row plus Rare's gain, an
        // Epic its row plus Rare's and Epic's.
        [Test]
        public void MergeAddsTheRankUpGain()
        {
            var meta = MimicTestData.NewMeta();
            var s = meta.Equipment.Service;
            var rare = MergedRare(meta);
            var rareRule = s.GetRankUpInfo(TypeRarity.Rare);
            Assert.Greater(rareRule.DamageRankUp, 0);
            Assert.AreEqual(s.GetInfo(Rare).Damage + rareRule.DamageRankUp, rare.Damage);
            Assert.AreEqual(0, rare.HP, "a weapon has no HP");

            var hat = Item(s, TypeEquipment.Hat, TypeRarity.Common);
            for (int i = 0; i < 3; i++) s.AddToBag(s.CreateItem(s.GetInfo(hat.Id)));
            var rareHat = s.Merge(s.Bag.Where(i => i.Id == hat.Id).Take(3).ToList());
            Assert.AreEqual(s.GetInfo(rareHat.Id).HP + rareRule.HPRankUp, rareHat.HP);
            Assert.AreEqual(0, rareHat.Damage, "a hat has no Attack");

            var epic = Item(s, TypeEquipment.SubWeapon, TypeRarity.Epic);
            Assert.AreEqual(s.GetInfo(epic.Id).Damage + rareRule.DamageRankUp + s.GetRankUpInfo(TypeRarity.Epic).DamageRankUp,
                epic.Damage);
        }

        // A levelled item keeps its level through a merge: the new rarity's stats at that level.
        [Test]
        public void MergeKeepsLevelGains()
        {
            var meta = MimicTestData.NewMeta();
            var s = meta.Equipment.Service;
            var info = s.GetInfo(Common);
            s.AddToBag(new List<EquipmentInfData> { info, info, info });
            var three = s.Bag.Where(i => i.Id == Common).Take(3).ToList();
            meta.Coins.Add(1000);
            meta.Equipment.CheatBlueprints(10);
            Assert.AreEqual(UpgradeResult.Success, s.TryUpgrade(three[0]));
            var merged = s.Merge(three);
            var dropped = s.CreateItem(s.GetInfo(Rare));
            Assert.AreEqual(1, merged.Level);
            Assert.AreEqual(dropped.HP, merged.HP);
            Assert.AreEqual(dropped.Damage + s.GetRankUpInfo(TypeRarity.Rare).DamageLevelUp, merged.Damage);
        }

        // Items in a save carry stats baked by an older config: loading takes the current config's.
        [Test]
        public void SavedItemsTakeTheCurrentConfig()
        {
            var meta = MimicTestData.NewMeta();
            var s = meta.Equipment.Service;
            var item = s.CreateItem(s.GetInfo(Common));
            item.Damage = 999; item.HP = 999; item.Level = 1;
            s.AddToBag(item);

            var again = MimicTestData.NewMeta(meta.Save.File).Equipment.Service;
            var loaded = again.Bag.First(i => i.Id == Common && i.Level == 1);
            var row = again.GetInfo(Common);
            var rule = again.GetRankUpInfo(row.Rarity);
            Assert.AreEqual(row.Damage + rule.DamageRankUp + rule.DamageLevelUp, loaded.Damage);
            Assert.AreEqual(0, loaded.HP, "a weapon has no HP");
        }

        // ButtonClash's win drop (EquipmentRewards.asset): 1 item 75 % / 2 items 25 %, each Common 80 % / Rare 20 %.
        [Test]
        public void WinDropFollowsTheRewardRates()
        {
            var meta = MimicTestData.NewMeta();
            var s = meta.Equipment.Service;
            var rng = new Rng(7);
            int wins = 2000, items = 0, commons = 0;
            for (int i = 0; i < wins; i++)
            {
                var got = new List<EquipmentGain>();
                meta.Equipment.GrantWin("crypt", false, false, rng, got);
                Assert.That(got.Count, Is.InRange(1, 2));
                foreach (var g in got)
                {
                    var rarity = s.GetInfo(g.Id).Rarity;
                    Assert.That(rarity == TypeRarity.Common || rarity == TypeRarity.Rare, g.Id);
                    Assert.AreEqual(EquipmentGainKind.Win, g.Kind);
                    if (rarity == TypeRarity.Common) commons++;
                }
                items += got.Count;
            }
            Assert.AreEqual(1.25f, items / (float)wins, 0.05f, "items per win");
            Assert.AreEqual(0.8f, commons / (float)items, 0.03f, "Common share");
        }

        [Test]
        public void FirstAndPerfectWinsAddTheirItems()
        {
            var meta = MimicTestData.NewMeta();
            var s = meta.Equipment.Service;
            var rng = new Rng(1);

            var first = new List<EquipmentGain>();
            meta.Equipment.GrantWin("crypt", true, true, rng, first);
            var firstItem = first.Single(g => g.Kind == EquipmentGainKind.FirstWin);
            Assert.AreEqual(TypeRarity.Common, s.GetInfo(firstItem.Id).Rarity);
            var perfectItem = first.Single(g => g.Kind == EquipmentGainKind.PerfectWin);
            Assert.AreEqual(TypeRarity.Epic, s.GetInfo(perfectItem.Id).Rarity);

            var again = new List<EquipmentGain>();
            meta.Equipment.GrantWin("crypt", false, true, rng, again);
            Assert.IsFalse(again.Any(g => g.Kind != EquipmentGainKind.Win), "a mode's perfect item is given once");

            var otherMode = new List<EquipmentGain>();
            meta.Equipment.GrantWin("crypt_hard", false, true, rng, otherMode);
            Assert.AreEqual(1, otherMode.Count(g => g.Kind == EquipmentGainKind.PerfectWin), "each mode has its own");
        }

        // Gear changed in the menu while a run is saved reaches the run when it is continued: its numbers, and max HP
        // with HP by the same change. The talents laid out on the board (cells, tray, gift, rerolls) stay.
        [Test]
        public void ContinuedRunTakesTheGearWornNow()
        {
            var data = MimicTestData.Load();
            var meta = MimicTestData.NewMeta();
            var s = meta.Equipment.Service;
            foreach (var worn in s.GetHeroEquipment(EquipmentManager.MimicId).Equipment.Values.ToList()) s.Unequip(EquipmentManager.MimicId, worn);

            var run = MimicTestData.NewRun(data, meta, 3);
            run.Feedback.Enabled = false;
            run.NewRun(0, false);
            float maxHp = run.MaxHp, hp = run.Hp, atk = run.Talents.Atk;
            int cells = run.Talents.Cells, rerolls = run.Rerolls;

            var plate = s.CreateItem(s.AllItems.First(i => i.Type == TypeEquipment.Shirt && i.Rarity == TypeRarity.Epic));
            var bow = s.CreateItem(s.AllItems.First(i => i.Type == TypeEquipment.SubWeapon && i.Rarity == TypeRarity.Epic));
            s.AddToBag(plate); s.Equip(EquipmentManager.MimicId, plate);
            s.AddToBag(bow); s.Equip(EquipmentManager.MimicId, bow);
            float gainHp = meta.Equipment.Apply(meta.Talents.Effects()).Hp - meta.Talents.Effects().Hp;
            Assert.Greater(gainHp, 0f);

            var on = MimicTestData.NewRun(data, meta, 4);
            on.Feedback.Enabled = false;
            Assert.IsTrue(on.ResumeRun());
            Assert.AreEqual(maxHp + gainHp, on.MaxHp, "max HP takes the gear");
            Assert.AreEqual(hp + gainHp, on.Hp, "HP moves with it");
            Assert.Greater(on.Talents.Atk, atk, "Attack takes the gear");
            Assert.AreEqual(cells, on.Talents.Cells);
            Assert.AreEqual(rerolls, on.Rerolls);

            s.Unequip(EquipmentManager.MimicId, plate);
            s.Unequip(EquipmentManager.MimicId, bow);
            var off = MimicTestData.NewRun(data, meta, 5);
            off.Feedback.Enabled = false;
            Assert.IsTrue(off.ResumeRun());
            Assert.AreEqual(maxHp, off.MaxHp, "taken off again: back to where it started");
            Assert.AreEqual(atk, off.Talents.Atk, 1e-5f);
        }

        // Attack is a flat bonus: every item hit deals exactly that much more, whatever the item and its star.
        [Test]
        public void AttackAddsToEveryHit()
        {
            var data = MimicTestData.Load();
            var run = MimicTestData.NewRun(data, 9, out var meta);
            run.Feedback.Enabled = false;
            run.NewRun(0, false);
            // The start kit waits in the tray (an empty belly since 2026-11-13): one item is put in.
            var it = run.MakeItem("dagger", 1);
            Assert.IsTrue(run.AutoPlace(it), "no room in the belly");
            float before = run.Combat.Items.ItemDamage(it);
            float own = run.Combat.Items.OwnDamage(it);
            run.Talents.Atk += 3f;
            Assert.AreEqual(before + 3f, run.Combat.Items.ItemDamage(it), 1e-4f);
            Assert.AreEqual(own, run.Combat.Items.OwnDamage(it), 1e-4f, "the info card shows the item's own damage");
        }

        [Test]
        public void WornItemsReachTheRun()
        {
            var meta = MimicTestData.NewMeta();
            var bare = meta.Equipment.Apply(meta.Talents.Effects());
            Assert.AreEqual(0f, bare.Hp);
            Assert.AreEqual(0f, bare.Atk);

            var rare = MergedRare(meta);
            var s = meta.Equipment.Service;
            s.Equip(EquipmentManager.MimicId, rare);
            var hat = Item(s, TypeEquipment.Hat, TypeRarity.Rare);
            s.AddToBag(hat);
            s.Equip(EquipmentManager.MimicId, hat);
            var fx = meta.Equipment.Apply(meta.Talents.Effects());
            Assert.AreEqual(s.GetHeroHP(EquipmentManager.MimicId) - meta.Equipment.GetBaseHP(EquipmentManager.MimicId), fx.Hp);
            Assert.Greater(fx.Hp, 0f);
            Assert.AreEqual(s.GetHeroDamage(EquipmentManager.MimicId), fx.Atk, "Attack on the screen = damage a hit gets");
            Assert.Greater(fx.Atk, 0f);
        }

        private static EquipmentItemData Item(EquipmentService s, TypeEquipment type, TypeRarity rarity) =>
            s.CreateItem(s.AllItems.First(i => i.Type == type && i.Rarity == rarity));

        private static void Strip(EquipmentService s)
        {
            foreach (var worn in s.GetHeroEquipment(EquipmentManager.MimicId).Equipment.Values.ToList())
                s.Unequip(EquipmentManager.MimicId, worn);
        }

        // A dropped item is new until its info is opened (its card's dot); opening the screen only takes it off the
        // menu tab's dot. Merging, equipping or taking it off makes nothing new, and both marks live in the save. (A
        // reload replaces EquipmentService.Instance, so the service is fetched again after each.)
        [Test]
        public void DropsAreNewUntilTheScreenTakesThem()
        {
            var meta = MimicTestData.NewMeta();
            var s = meta.Equipment.Service;
            foreach (var item in s.Bag.ToList()) s.MarkSeen(item);
            Assert.IsFalse(s.HasNew, "the starter items were seen");

            var bow = Item(s, TypeEquipment.SubWeapon, TypeRarity.Rare);
            s.AddToBag(bow);
            Assert.IsTrue(s.HasNew);
            Assert.IsTrue(meta.Equipment.HasNews);
            Assert.IsTrue(MimicTestData.NewMeta(meta.Save.File).Equipment.Service.HasNew, "the save keeps the new mark");

            meta = MimicTestData.NewMeta(meta.Save.File);
            s = meta.Equipment.Service;
            bow = s.Bag.Single(i => i.New);
            s.NoticeNew();
            Assert.IsFalse(s.HasNew, "the screen opened: off the tab's dot");
            Assert.IsTrue(bow.New, "its card keeps its dot");
            var noticed = MimicTestData.NewMeta(meta.Save.File).Equipment.Service;
            Assert.IsFalse(noticed.HasNew, "noticed: saved");
            Assert.IsTrue(noticed.Bag.Single(i => i.Id == bow.Id).New, "still new in the save");
            var copy = s.CreateItem(s.GetInfo(bow.Id));
            s.AddToBag(copy);
            s.MarkSeen(bow);
            Assert.IsFalse(bow.New, "its info opened: not new");
            Assert.IsFalse(copy.New, "nor its copy");
            s.Equip(EquipmentManager.MimicId, copy);
            Assert.IsFalse(MimicTestData.NewMeta(meta.Save.File).Equipment.Service.Bag.Any(i => i.New), "seen: saved");

            meta = MimicTestData.NewMeta(meta.Save.File);
            s = meta.Equipment.Service;
            bow = s.Bag.First(i => i.Id == bow.Id);

            s.Equip(EquipmentManager.MimicId, bow);
            s.Unequip(EquipmentManager.MimicId, bow);
            Assert.IsFalse(s.HasNew, "taken off: not a new item");

            var rare = MergedRare(meta);
            Assert.IsFalse(rare.New, "a merge result is not new");
            // A starter copy may have gone into the merge in place of a new one: the screen opening clears the rest.
            s.NoticeNew();
            Assert.AreEqual(s.CanMergeAny(), meta.Equipment.HasNews, "no new item: the dot is the merge one alone");
        }

        // Leaving the equipment screen takes the dot off every new card it showed, saved; an item that came in while
        // the screen was open keeps its dot.
        [Test]
        public void LeavingTheScreenSeesWhatItShowed()
        {
            var meta = MimicTestData.NewMeta();
            var s = meta.Equipment.Service;
            foreach (var item in s.Bag.ToList()) s.MarkSeen(item);

            var bow = Item(s, TypeEquipment.SubWeapon, TypeRarity.Rare);
            s.AddToBag(bow);
            s.NoticeNew();
            var hat = Item(s, TypeEquipment.Hat, TypeRarity.Rare);
            s.AddToBag(hat);
            s.MarkNoticedSeen();
            Assert.IsFalse(bow.New, "shown on the screen: seen when it closes");
            Assert.IsTrue(hat.New, "came in while it was open: still new");
            Assert.IsTrue(s.HasNew, "and still on the tab's dot");
            var saved = MimicTestData.NewMeta(meta.Save.File).Equipment.Service;
            Assert.AreEqual(1, saved.Bag.Count(i => i.New), "seen: saved");
        }

        // Auto equip: every empty slot takes its best item, a worn one gives way only to a stronger one, and what
        // comes off goes back to the bag.
        [Test]
        public void AutoEquipWearsTheStrongest()
        {
            var meta = MimicTestData.NewMeta();
            var s = meta.Equipment.Service;
            const string mimic = EquipmentManager.MimicId;
            Strip(s);

            var weak = Item(s, TypeEquipment.SubWeapon, TypeRarity.Common);
            var strong = Item(s, TypeEquipment.SubWeapon, TypeRarity.Legendary);
            var hat = Item(s, TypeEquipment.Hat, TypeRarity.Epic);
            s.AddToBag(weak); s.AddToBag(strong); s.AddToBag(hat);
            Assert.IsTrue(s.CanAutoEquip(mimic));

            int put = s.AutoEquip(mimic);
            Assert.AreSame(strong, s.GetEquipped(mimic, TypeEquipment.SubWeapon));
            Assert.Greater(put, 1);
            foreach (TypeEquipment slot in System.Enum.GetValues(typeof(TypeEquipment)))
            {
                var on = s.GetEquipped(mimic, slot);
                foreach (var left in s.Bag.Where(i => s.GetEquipmentType(i.Id) == slot))
                    Assert.LessOrEqual(EquipmentService.CompareStrength(left, on), 0, slot + ": a stronger item stayed in the bag");
            }
            Assert.IsFalse(s.CanAutoEquip(mimic));
            Assert.AreEqual(0, s.AutoEquip(mimic), "nothing better: nothing changes");
            Assert.IsTrue(s.Bag.Contains(weak));

            var better = Item(s, TypeEquipment.SubWeapon, TypeRarity.Immortal);
            s.AddToBag(better);
            Assert.AreEqual(1, s.AutoEquip(mimic));
            Assert.AreSame(better, s.GetEquipped(mimic, TypeEquipment.SubWeapon));
            Assert.IsTrue(s.Bag.Contains(strong), "the one it replaced is back in the bag");
            Assert.IsFalse(better.New);

            var reloaded = MimicTestData.NewMeta(meta.Save.File).Equipment.Service;
            Assert.AreEqual(better.Id, reloaded.GetEquipped(mimic, TypeEquipment.SubWeapon)?.Id, "saved");
        }
    }
}
