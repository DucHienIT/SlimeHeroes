using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEditor;

namespace Mimic.Tests
{
    // The skill tree (SkillTreeManager, 2026-12-15): one line of nodes, each opened by the one under it and paid for with
    // coins; every skill's nodes add up to its Max; the unlocked nodes go into a run and stay with its save.
    public class SkillTreeTests
    {
        private const int Seed = 7;

        private GameData _data;
        private SkillTreeAsset _table;

        [OneTimeSetUp]
        public void Load()
        {
            _data = MimicTestData.Load();
            _table = AssetDatabase.LoadAssetAtPath<SkillTreeAsset>(MetaRig.SkillTreePath);
            Assert.IsNotNull(_table, "no skill tree at " + MetaRig.SkillTreePath);
        }

        [Test]
        public void EverySkillAddsUpToItsMaxAndHasItsArt()
        {
            var art = AssetDatabase.LoadAssetAtPath<UiArt>("Assets/_Mimic/Prefabs/UI/UiArt.asset");
            Assert.AreEqual(61, _table.Count, "the mockup's line holds 61 nodes");
            var ids = new HashSet<string>();
            foreach (var s in _table.Skills)
            {
                Assert.IsTrue(ids.Add(s.Id), "skill id twice: " + s.Id);
                int sum = 0;
                foreach (var n in _table.Nodes) if (n.Skill == s.Id) sum += n.Levels;
                Assert.AreEqual(s.Max, sum, s.Id + ": its nodes add up to its Max");
                Assert.IsNotEmpty(s.Name, s.Id + " name");
                Assert.IsNotEmpty(s.Total, s.Id + " total");
                StringAssert.Contains("{v}", s.Desc, s.Id + " desc");
                Assert.IsNotNull(art.Skill(s.Id), s.Id + " icon");
            }
            // The thirteen old talents less Tray Column, which went with the loot tray (2026-12-15).
            Assert.AreEqual(12, ids.Count, "the old talents but the tray's");
            for (int i = 0; i < _table.Count; i++)
            {
                Assert.IsNotNull(_table.SkillOf(i), "node " + i + " names an unknown skill");
                if (i > 0) Assert.GreaterOrEqual(_table.Nodes[i].Cost, _table.Nodes[i - 1].Cost, "node " + i + " is cheaper than the one under it");
            }
            Assert.AreEqual("Belly Slot I", _table.NodeName(0));
            Assert.AreEqual(20, _table.Nodes[0].Cost);
            Assert.AreEqual("Damage I", _table.NodeName(1));
        }

        [Test]
        public void NodesOpenOneByOneForCoins()
        {
            var meta = MimicTestData.NewMeta();
            var tree = meta.Skills;
            meta.Save.Meta.Coins = _table.Nodes[0].Cost + _table.Nodes[1].Cost - 1;
            Assert.AreEqual(SkillTreeManager.State.Open, tree.StateOf(0));
            Assert.AreEqual(SkillTreeManager.State.Locked, tree.StateOf(1));
            Assert.IsFalse(tree.TryUnlock(1), "a node opened before the one under it");
            Assert.IsTrue(tree.TryUnlock(0));
            Assert.AreEqual(1, tree.Unlocked);
            Assert.AreEqual(SkillTreeManager.State.Done, tree.StateOf(0));
            Assert.AreEqual(SkillTreeManager.State.Open, tree.StateOf(1));
            Assert.IsFalse(tree.TryUnlock(0), "a node unlocked twice");
            int left = meta.Coins.Coins;
            Assert.AreEqual(_table.Nodes[1].Cost - 1, left);
            Assert.IsFalse(tree.TryUnlock(1), "a node bought on credit");
            Assert.AreEqual(left, meta.Coins.Coins, "a refused unlock spent coins");
            Assert.AreEqual(1, tree.LevelOf(_table.Find("cells")));
        }

        [Test]
        // The tab opens with chapter 1's first win (the user's call, 2026-12-16), either mode, with its reveal.
        public void TheTabOpensWithChapterOnesWinAndRevealsOnce()
        {
            var meta = MimicTestData.NewMeta();
            var tree = meta.Skills;
            Assert.AreEqual(1, _table.OpenChapter, "the table's chapter");
            Assert.IsFalse(tree.Open, "open on a fresh save");
            Assert.IsFalse(tree.RevealDue, "a reveal before chapter 1 is won");
            var ch = _data.Chapters[0];
            meta.Chapters.SetBest(ch, false, ch.Waves.Count - 1, 0);
            Assert.IsFalse(tree.Open, "open before chapter 1 is won");
            meta.Chapters.SetBest(ch, false, ch.Waves.Count, 1);
            Assert.IsTrue(tree.Open, "not open after chapter 1's win");
            Assert.IsTrue(tree.RevealDue);
            tree.MarkShown();
            Assert.IsFalse(tree.RevealDue);
            // A save revealed when the tab opened after the second run keeps it.
            var old = MimicTestData.NewMeta();
            old.Save.Meta.SkillTreeShown = true;
            Assert.IsTrue(old.Skills.Open);
        }

        [Test]
        public void TheTabRevealsOnceAndItsDotWantsTheCoins()
        {
            var meta = MimicTestData.NewMeta();
            var tree = meta.Skills;
            meta.Chapters.SetBest(_data.Chapters[0], false, _data.Chapters[0].Waves.Count, 1);
            Assert.IsTrue(tree.RevealDue);
            Assert.IsFalse(tree.HasNews, "a dot before the tab opened");
            tree.MarkShown();
            Assert.IsFalse(tree.RevealDue);
            Assert.IsFalse(tree.HasNews, "a dot with no coins");
            meta.Save.Meta.Coins = _table.Nodes[0].Cost;
            Assert.IsTrue(tree.HasNews);
            meta.Save.Meta.SkillNodes = _table.Count;
            Assert.IsFalse(tree.HasNews, "a dot with the whole line unlocked");
        }

        [Test]
        public void TheUnlockedNodesGoIntoTheRunAndStayWithItsSave()
        {
            var plainMeta = MimicTestData.NewMeta();
            var plain = MimicTestData.NewRun(_data, plainMeta, Seed);
            plain.Feedback.Enabled = false;
            plain.NewRun(0, false);

            var meta = MimicTestData.NewMeta();
            meta.Save.Meta.SkillNodes = _table.Count;
            var run = MimicTestData.NewRun(_data, meta, Seed);
            run.Feedback.Enabled = false;
            run.NewRun(0, false);
            var s = run.Skills;
            Assert.AreEqual(0.3f, s.Damage, 1e-5f, "damage");
            Assert.AreEqual(0.25f, s.Haste, 1e-5f, "charge speed");
            Assert.AreEqual(0.2f, s.Defense, 1e-5f, "defense");
            Assert.AreEqual(0.15f, s.Dodge, 1e-5f, "dodge");
            Assert.AreEqual(0.05f, s.Lifesteal, 1e-5f, "lifesteal");
            Assert.AreEqual(0.15f, s.ExtraStar, 1e-5f, "extra star");
            Assert.AreEqual(0.6f, s.Coins, 1e-5f, "gold rush");
            Assert.AreEqual(_data.Rules.Mimic.Hp + 80f, run.MaxHp, "max HP");
            Assert.AreEqual(0.15f, run.CritChance, 1e-5f, "crit chance");
            Assert.AreEqual(_data.Rules.Combat.CritBase + 1f, run.CritMul, 1e-5f, "crit damage");
            // Belly Slot took Tray Column's two nodes when the loot tray went (2026-12-15): 6 -> 8.
            Assert.AreEqual(8, s.BellyCells, "belly slots");
            Assert.AreEqual(Math.Min(8, plain.Bag.ClosedCount()), plain.Bag.ClosedCount() - run.Bag.ClosedCount(), "belly cells");
            // The Start Items skill's items wait on the shelf with the kit's loose items, the player's own.
            Assert.AreEqual(plain.Combat.Floor.Count + 3, run.Combat.Floor.Count, "start items");
            Assert.AreEqual(plain.Bag.Items.Count, run.Bag.Items.Count, "a start item went into the belly");
            for (int i = 0; i < run.Combat.Floor.Count; i++) Assert.IsTrue(run.Combat.Floor[i].Own, "shelf item " + i + " is not the player's own");
            var def = _data.Items.Find(d => d.At(ItemStat.Dmg, 1, _data.Rules) > 0f);
            var item = run.MakeItem(def.Id, 1);
            float own = def.At(ItemStat.Dmg, 1, _data.Rules) * item.DmgMul;
            Assert.AreEqual(own * 1.3f, run.Combat.Items.ItemDamage(item), 1e-3f, "item damage");

            // a run continued keeps what it began with, whatever the tree holds now
            meta.Save.Meta.SkillNodes = 0;
            string json = JsonConvert.SerializeObject(meta.Save.File, MimicTestData.SaveSettings);
            var loaded = JsonConvert.DeserializeObject<SaveFile>(json, MimicTestData.SaveSettings);
            var copy = MimicTestData.NewRun(_data, MimicTestData.NewMeta(loaded), Seed + 1);
            copy.Feedback.Enabled = false;
            Assert.IsTrue(copy.ResumeRun());
            Assert.AreEqual(0.3f, copy.Skills.Damage, 1e-5f, "the resumed run lost its skills");
            Assert.AreEqual(run.MaxHp, copy.MaxHp);
            Assert.AreEqual(run.Combat.Floor.Count, copy.Combat.Floor.Count, "the resumed run lost its start items");
            Assert.AreEqual(run.Bag.ClosedCount(), copy.Bag.ClosedCount());
        }

        [Test]
        public void DefenseAndDodgeSoftenTheHits()
        {
            Assert.Less(Taken(_table.Count), Taken(0) * 0.8f + 0.5f, "defense and dodge took less than their share off");
        }

        // What 8 hits of 5 take off the slime in a fight, with the first `nodes` nodes unlocked.
        private float Taken(int nodes)
        {
            var meta = MimicTestData.NewMeta();
            meta.Save.Meta.SkillNodes = nodes;
            var run = MimicTestData.NewRun(_data, meta, Seed);
            run.Feedback.Enabled = false;
            run.NewRun(0, false);
            run.StartWave();
            float hp = run.Hp;
            for (int i = 0; i < 8; i++) run.Combat.Damage.HurtMimic(5f, null);
            Assert.Greater(run.Hp, 0f, "the slime fell");
            return hp - run.Hp;
        }
    }
}
