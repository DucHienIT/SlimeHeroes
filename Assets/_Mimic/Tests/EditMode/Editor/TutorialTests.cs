using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mimic.Tests
{
    // The first-run guide's save (one number for the ladder, a few keys) and its runtime door.
    public class TutorialTests
    {
        private GameObject _go;

        [TearDown]
        public void TearDown()
        {
            if (_go != null) Object.DestroyImmediate(_go);
        }

        private TutorialProgress Progress(SaveFile file = null)
        {
            _go = new GameObject("Save");
            var save = _go.AddComponent<SaveManager>();
            save.UseInMemory(file ?? new SaveFile());
            return new TutorialProgress(save);
        }

        [Test]
        public void LadderOnlyMovesForward()
        {
            var p = Progress();
            Assert.That(p.Current, Is.EqualTo(TutorialStepId.Welcome));
            Assert.That(p.MarkCompleted(TutorialStepId.Welcome), Is.True);
            Assert.That(p.Current, Is.EqualTo(TutorialStepId.DragItem), "the hello comes before the kit");
            Assert.That(p.MarkCompleted(TutorialStepId.DragItem), Is.True);
            Assert.That(p.Current, Is.EqualTo(TutorialStepId.StartFight));
            Assert.That(p.MarkCompleted(TutorialStepId.DragItem), Is.False, "a replayed step takes nothing back");
            Assert.That(p.MarkCompleted(TutorialStepId.FinishRun), Is.True);
            Assert.That(p.Current, Is.EqualTo(TutorialStepId.NextMatch), "a later step banks the ones before it");
            Assert.That(p.Passed(TutorialStepId.Shelf), Is.True);
            Assert.That(p.MarkCompleted(TutorialStepId.MergeItem), Is.False);
            Assert.That(p.MarkCompleted(TutorialStepId.EncyclopediaMenu), Is.True);
            Assert.That(p.IsComplete, Is.True);
            Assert.That(p.Current, Is.EqualTo(TutorialStepId.None));
        }

        [Test]
        public void KeysStandBesideTheLadder()
        {
            var p = Progress();
            Assert.That(p.MarkSeen(TutorialProgress.SkillTreeKey), Is.True);
            Assert.That(p.MarkSeen(TutorialProgress.SkillTreeKey), Is.False);
            Assert.That(p.Seen(TutorialProgress.SkillTreeKey), Is.True);
            Assert.That(p.Completed, Is.EqualTo(0), "a key moves no ladder step");
            p.Forget(TutorialProgress.SkillTreeKey);
            Assert.That(p.Seen(TutorialProgress.SkillTreeKey), Is.False);

            // The feature lessons' keys stand outside the ladder: a skip leaves them, the cheat forgets them.
            p.MarkSeen(TutorialProgress.SkillTreeKey);
            p.MarkSeen(TutorialProgress.RuneKey);
            p.SkipAll();
            Assert.That(p.IsComplete, Is.True);
            Assert.That(p.Seen(TutorialProgress.RuneKey), Is.True);
            p.ForgetLessons();
            Assert.That(p.Seen(TutorialProgress.SkillTreeKey) || p.Seen(TutorialProgress.RuneKey), Is.False);
            Assert.That(p.IsComplete, Is.True, "forgetting the lessons moves no ladder step");
            p.MarkSeen(TutorialProgress.RuneKey);
            p.Reset();
            Assert.That(p.Current, Is.EqualTo(TutorialStepId.Welcome));
            Assert.That(p.Seen(TutorialProgress.RuneKey), Is.False);
        }

        // The Encyclopedia tab opens after the second run (the unlock table, 2026-12-04): shut until EncyclopediaMenu
        // reveals it; a save past the step has it open.
        [Test]
        public void EncyclopediaTabOpensWithItsReveal()
        {
            var p = Progress();
            Assert.That(p.EncyclopediaShut, Is.True, "a fresh save");
            p.MarkCompleted(TutorialStepId.FinishRun);
            Assert.That(p.EncyclopediaShut, Is.True, "after the first run");
            p.MarkCompleted(TutorialStepId.FinishSecondRun);
            Assert.That(p.EncyclopediaShut, Is.True, "on its step, before the reveal");
            p.MarkSeen(TutorialProgress.EncyclopediaKey);
            Assert.That(p.EncyclopediaShut, Is.False, "revealed");

            p.Reset();
            p.MarkCompleted(TutorialStepId.EncyclopediaMenu);
            Assert.That(p.EncyclopediaShut, Is.False, "a save already past the step");
            p.Reset();
            p.SkipAll();
            Assert.That(p.EncyclopediaShut, Is.False, "skipped");
        }

        // A Nightmare's reveal is held until the second run is played, then plays before the Encyclopedia's reveal (the
        // user's call, 2026-11-14), not after the whole guide.
        [Test]
        public void NightmareRevealWaitsForTheSecondRun()
        {
            var p = Progress();
            Assert.That(p.NightmareHeld, Is.True, "a fresh save");
            p.MarkCompleted(TutorialStepId.NextMatch);
            Assert.That(p.NightmareHeld, Is.True, "in the second run");
            p.MarkCompleted(TutorialStepId.FinishSecondRun);
            Assert.That(p.NightmareHeld, Is.False, "back on the menu after the second run");
            Assert.That(p.EncyclopediaShut, Is.True, "the Encyclopedia's reveal comes after it");
            p.Reset();
            p.SkipAll();
            Assert.That(p.NightmareHeld, Is.False, "skipped");
        }

        // The cheat's jump (Tools > Mimic > Cheats > Tutorial) puts the guide on any step, back or forth, with the keys a
        // save that got there has: the Encyclopedia's reveal plays again on its step and the tab shuts again before it.
        [Test]
        public void JumpGoesBothWaysWithItsKeys()
        {
            var p = Progress();
            p.JumpTo(TutorialStepId.EncyclopediaMenu);
            Assert.That(p.Current, Is.EqualTo(TutorialStepId.EncyclopediaMenu));
            Assert.That(p.EncyclopediaShut, Is.True, "on its step: its reveal plays");

            p.JumpTo(TutorialStepId.None);
            Assert.That(p.IsComplete, Is.True);
            Assert.That(p.EncyclopediaShut, Is.False, "every tab open");

            p.JumpTo(TutorialStepId.NextMatch);
            Assert.That(p.Current, Is.EqualTo(TutorialStepId.NextMatch), "back from the end");
            Assert.That(p.EncyclopediaShut, Is.True, "shut again");

            p.JumpTo(TutorialStepId.Welcome);
            Assert.That(p.Completed, Is.EqualTo(0), "a jump to the first step is a reset");
        }

        // The enum values are the save: the ladder is 1..StepCount without a gap, in docs/Tutorial.png's order.
        [Test]
        public void LadderEndsOnItsLastStep()
        {
            Assert.That(TutorialProgress.StepCount, Is.EqualTo((int)TutorialStepId.EncyclopediaMenu));
            for (int v = 1; v <= TutorialProgress.StepCount; v++)
                Assert.That(System.Enum.IsDefined(typeof(TutorialStepId), v), "no step " + v);
            Assert.That(System.Enum.GetValues(typeof(TutorialStepId)).Length, Is.EqualTo(TutorialProgress.StepCount + 1), "a value past the ladder");
        }

        // A save written before the guide existed loads on the guide's first step.
        [Test]
        public void OldSaveStartsTheGuide()
        {
            var file = Newtonsoft.Json.JsonConvert.DeserializeObject<SaveFile>("{\"Runs\":3,\"Meta\":{\"Lv\":2}}");
            Assert.That(file.Meta.Tutorial, Is.EqualTo(0));
            Assert.That(file.Meta.TutorialSeen, Is.Not.Null);
            var p = Progress(file);
            Assert.That(p.Migrate(), Is.True);
            Assert.That(p.Current, Is.EqualTo(TutorialStepId.Welcome));
            Assert.That(p.Migrate(), Is.False, "once");
        }

        // A save on the first ladder (2026-11-04 to 11-13) that had started it has played: this ladder is done for it.
        [Test]
        public void FirstLadderSaveSkipsThisOne()
        {
            var file = Newtonsoft.Json.JsonConvert.DeserializeObject<SaveFile>("{\"Meta\":{\"Tutorial\":3,\"TutorialSeen\":[\"spit\",\"talents\"]}}");
            var p = Progress(file);
            Assert.That(p.Migrate(), Is.True);
            Assert.That(p.IsComplete, Is.True);
            Assert.That(p.Seen("spit"), Is.False, "its one-shot keys are dropped");
            Assert.That(p.Seen("talents"), Is.False, "the Talents' key is dropped");
            Assert.That(p.EncyclopediaShut, Is.False);
        }

        // A save on the ladder before LootTray went in (version 2, 2026-11-13 to 11-20): every step from StartFight on is
        // one number up, then goes through the later ladders' moves. One inside its guided run starts this one's again.
        [Test]
        public void SecondLadderSaveMovesPastTheLootTray()
        {
            var on = Progress(Newtonsoft.Json.JsonConvert.DeserializeObject<SaveFile>("{\"Meta\":{\"Tutorial\":1,\"TutorialVersion\":2}}"));
            Assert.That(on.Migrate(), Is.True);
            Assert.That(on.Current, Is.EqualTo(TutorialStepId.Welcome), "inside the old guided run: this one's again");
            Object.DestroyImmediate(_go);

            // Version 2's 7 was FinishRun (passed): the player is on NextMatch (the Equipment lesson is gone), the
            // Equipment's key dropped.
            var past = Progress(Newtonsoft.Json.JsonConvert.DeserializeObject<SaveFile>("{\"Meta\":{\"Tutorial\":7,\"TutorialVersion\":2,\"TutorialSeen\":[\"begin\",\"equipment\"]}}"));
            Assert.That(past.Migrate(), Is.True);
            Assert.That(past.Passed(TutorialStepId.FinishRun), Is.True);
            Assert.That(past.Current, Is.EqualTo(TutorialStepId.NextMatch));
            Assert.That(past.Seen("begin"), Is.True, "the keys stay");
            Assert.That(past.Seen("equipment"), Is.False, "the Equipment's key is dropped");
            Assert.That(past.Migrate(), Is.False, "once");
            Object.DestroyImmediate(_go);

            // Version 2's 10 was EquipItem (passed): on NextMatch.
            var equipped = Progress(Newtonsoft.Json.JsonConvert.DeserializeObject<SaveFile>("{\"Meta\":{\"Tutorial\":10,\"TutorialVersion\":2}}"));
            Assert.That(equipped.Migrate(), Is.True);
            Assert.That(equipped.Current, Is.EqualTo(TutorialStepId.NextMatch));
            Object.DestroyImmediate(_go);

            // Version 2's last step (14, TalentLearn): done.
            var done = Progress(Newtonsoft.Json.JsonConvert.DeserializeObject<SaveFile>("{\"Meta\":{\"Tutorial\":14,\"TutorialVersion\":2}}"));
            Assert.That(done.Migrate(), Is.True);
            Assert.That(done.IsComplete, Is.True);
        }

        // A save on the ladder with two Equipment steps (version 3, 2026-11-20 to 12-03: SelectEquipment 10, EquipItem
        // 11): every step from EquipItem on one number down, then version 4's moves.
        [Test]
        public void ThirdLadderSaveMovesAsTheFourth()
        {
            // Version 3's 9, 10, 11: somewhere in the Equipment lesson, or past it: on NextMatch.
            foreach (int passed in new[] { 9, 10, 11 })
            {
                var p = Progress(Newtonsoft.Json.JsonConvert.DeserializeObject<SaveFile>("{\"Meta\":{\"Tutorial\":" + passed + ",\"TutorialVersion\":3}}"));
                Assert.That(p.Migrate(), Is.True);
                Assert.That(p.Current, Is.EqualTo(TutorialStepId.NextMatch), "version 3's " + passed);
                Assert.That(p.Migrate(), Is.False, "once");
                Object.DestroyImmediate(_go);
            }

            // Version 3's 13 (FinishSecondRun passed): on EncyclopediaMenu.
            var talents = Progress(Newtonsoft.Json.JsonConvert.DeserializeObject<SaveFile>("{\"Meta\":{\"Tutorial\":13,\"TutorialVersion\":3}}"));
            Assert.That(talents.Migrate(), Is.True);
            Assert.That(talents.Current, Is.EqualTo(TutorialStepId.EncyclopediaMenu));
            Object.DestroyImmediate(_go);

            // Version 3's last step (15, TalentLearn): done.
            var done = Progress(Newtonsoft.Json.JsonConvert.DeserializeObject<SaveFile>("{\"Meta\":{\"Tutorial\":15,\"TutorialVersion\":3}}"));
            Assert.That(done.Migrate(), Is.True);
            Assert.That(done.IsComplete, Is.True);
        }

        // A save on the ladder with the Equipment and Talents lessons (version 4, 2026-12-03 to 12-15: EquipmentMenu 9,
        // AutoEquip 10, NextMatch 11, FinishSecondRun 12, TalentMenu 13, TalentLearn 14): on or past the Equipment steps
        // it meets NextMatch, past them it moves two numbers down, on or past TalentMenu the guide is done.
        [TestCase(8, TutorialStepId.NextMatch)]
        [TestCase(9, TutorialStepId.NextMatch)]
        [TestCase(10, TutorialStepId.NextMatch)]
        [TestCase(11, TutorialStepId.FinishSecondRun)]
        [TestCase(12, TutorialStepId.EncyclopediaMenu)]
        [TestCase(13, TutorialStepId.None)]
        [TestCase(14, TutorialStepId.None)]
        public void FourthLadderSaveDropsTheEquipmentAndTalents(int passed, TutorialStepId next)
        {
            var p = Progress(Newtonsoft.Json.JsonConvert.DeserializeObject<SaveFile>(
                "{\"Meta\":{\"Tutorial\":" + passed + ",\"TutorialVersion\":4,\"TutorialSeen\":[\"begin\",\"equipment\",\"talents\",\"encyclopedia\"]}}"));
            Assert.That(p.Migrate(), Is.True);
            Assert.That(p.Current, Is.EqualTo(next));
            Assert.That(p.Seen(TutorialProgress.EncyclopediaKey), Is.True, "the Encyclopedia's key stays");
            Assert.That(p.Seen("equipment") || p.Seen("talents"), Is.False, "the gone lessons' keys are dropped");
            Assert.That(p.Migrate(), Is.False, "once");
        }

        // A save on the ladder whose guided run walked the bow up to the top star (version 5, 2026-12-15 to 12-16: DragItem
        // 1 to ThrowItem 7, then FinishRun 8 on as now): inside that run it starts this one's again (the basics), past it
        // the numbers stay; the gift box's key is dropped.
        [TestCase(0, TutorialStepId.Welcome)]
        [TestCase(3, TutorialStepId.Welcome)]
        [TestCase(7, TutorialStepId.Welcome)]
        [TestCase(8, TutorialStepId.NextMatch)]
        [TestCase(9, TutorialStepId.FinishSecondRun)]
        [TestCase(10, TutorialStepId.EncyclopediaMenu)]
        [TestCase(11, TutorialStepId.None)]
        public void FifthLadderSaveStartsTheBasicsAgain(int passed, TutorialStepId next)
        {
            var p = Progress(Newtonsoft.Json.JsonConvert.DeserializeObject<SaveFile>(
                "{\"Meta\":{\"Tutorial\":" + passed + ",\"TutorialVersion\":5,\"TutorialSeen\":[\"gift\",\"encyclopedia\"]}}"));
            Assert.That(p.Migrate(), Is.True);
            Assert.That(p.Current, Is.EqualTo(next));
            Assert.That(p.Seen("gift"), Is.False, "the gift box's key is dropped");
            Assert.That(p.Seen(TutorialProgress.EncyclopediaKey), Is.True, "the Encyclopedia's key stays");
            Assert.That(p.Migrate(), Is.False, "once");
        }

        // No manager bound (tests, previews, bots): nothing is gated or laid out.
        [Test]
        public void NothingIsGatedWithoutAManager()
        {
            Assert.That(TutorialRuntime.AllowsFight, Is.True);
            Assert.That(TutorialRuntime.AllowsShelf, Is.True);
            Assert.That(TutorialRuntime.AllowsPick(null), Is.True);
            Assert.That(TutorialRuntime.AllowsDrop(null, DropZone.Shelf, 0, 0, null, null, false), Is.True);
            Assert.That(TutorialRuntime.AllowsDrop(null, DropZone.Bag, 0, 0, null, null, true), Is.True);
            Assert.That(TutorialRuntime.AllowsMerge(null, null), Is.True);
            Assert.That(TutorialRuntime.AllowsTurn, Is.True);
            Assert.That(TutorialRuntime.EncyclopediaShut, Is.False);
            Assert.That(TutorialRuntime.LocksRunButtons, Is.False);
            Assert.That(TutorialRuntime.HoldsNightmare, Is.False);
            Assert.That(TutorialRuntime.WaveTuning(null, out float hp, out float dmg, out float pace), Is.False);
            Assert.That(hp == 1f && dmg == 1f && pace == 1f, Is.True, "no tuning is all 1");
            var ids = new List<string>();
            var stars = new List<int>();
            Assert.That(TutorialRuntime.WaveLoot(0, ids, stars), Is.False);
            Assert.That(TutorialRuntime.Draft(ids), Is.False);
        }
    }

    // The guide is hand-edited in UIRoot.prefab (UIRoot/Tutorial + TutorialManager on the root) and takes the belly and
    // the HUD from the scene.
    public class TutorialPrefabTests
    {
        private const string PrefabPath = "Assets/_Mimic/Prefabs/UI/UIRoot.prefab";
        private const string ScenePath = "Assets/_Mimic/Scene/Gameplay.unity";

        [Test]
        public void TutorialIsWired()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var tm = root.GetComponent<TutorialManager>();
            Assert.That(tm, Is.Not.Null, "UIRoot has no TutorialManager");
            var problems = new List<string>();
            var so = new SerializedObject(tm);
            foreach (var name in new[] { "_overlay", "_ui", "_menu", "_playPage", "_dialogs", "_intro", "_dive", "_reward" })
                if (so.FindProperty(name).objectReferenceValue == null) problems.Add("TutorialManager." + name + " is empty");

            var overlay = (TutorialOverlay)so.FindProperty("_overlay").objectReferenceValue;
            if (overlay != null)
            {
                var ov = new SerializedObject(overlay);
                foreach (var name in new[] { "_group", "_dimTop", "_dimBottom", "_dimLeft", "_dimRight", "_feather", "_featherImage", "_hand", "_handGroup",
                             "_dialog", "_dialogGroup", "_box", "_text", "_next" })
                    if (ov.FindProperty(name).objectReferenceValue == null) problems.Add("TutorialOverlay." + name + " is empty");
                var canvas = overlay.GetComponent<Canvas>();
                if (canvas == null || !canvas.overrideSorting || canvas.sortingOrder <= root.GetComponent<Canvas>().sortingOrder)
                    problems.Add("the overlay needs its own canvas sorted above UIRoot's popups");
                if (overlay.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null) problems.Add("the overlay's dim needs a GraphicRaycaster to block taps");
                // Each dim panel is an Image the overlay tints; the menu's dim is there, and lighter than the run's.
                foreach (var name in new[] { "_dimTop", "_dimBottom", "_dimLeft", "_dimRight" })
                {
                    var panel = ov.FindProperty(name).objectReferenceValue as RectTransform;
                    if (panel != null && panel.GetComponent<UnityEngine.UI.Image>() == null) problems.Add("TutorialOverlay." + name + " has no Image");
                }
                float runAlpha = ov.FindProperty("_dimColor").colorValue.a, menuAlpha = ov.FindProperty("_menuDimColor").colorValue.a;
                if (runAlpha <= 0f || menuAlpha <= 0f || menuAlpha >= runAlpha)
                    problems.Add("TutorialOverlay's dim colours: the run's and the menu's both seen, the menu's lighter");
                // A tap on the dialog moves a talk on: the box takes it (and passes it up to the overlay); the hand, over
                // the hole, must let it through to what it points at.
                var box = ov.FindProperty("_box").objectReferenceValue as RectTransform;
                var boxImage = box != null ? box.GetComponent<UnityEngine.UI.Image>() : null;
                if (boxImage == null || !boxImage.raycastTarget) problems.Add("the dialog's box must be an Image that takes taps");
                var hand = ov.FindProperty("_hand").objectReferenceValue as RectTransform;
                if (hand != null)
                    foreach (var g in hand.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                        if (g.raycastTarget) problems.Add("the hand's " + g.name + " takes taps: the hole under it would not");
                var text = ov.FindProperty("_text").objectReferenceValue as TMPro.TMP_Text;
                if (text != null && text.raycastTarget) problems.Add("the dialog's words must not take taps (the box does)");
            }

            // Every step that shows words has one presentation with ASCII lines (FinishRun and FinishSecondRun show none: a
            // run step on the menu has _backToRun's; nor does EncyclopediaMenu, a reveal with no hand). Every moment of its
            // own too.
            var steps = so.FindProperty("_steps");
            foreach (TutorialStepId id in System.Enum.GetValues(typeof(TutorialStepId)))
            {
                if (id == TutorialStepId.None || id == TutorialStepId.FinishRun || id == TutorialStepId.FinishSecondRun ||
                    id == TutorialStepId.EncyclopediaMenu) continue;
                int found = 0;
                for (int i = 0; i < steps.arraySize; i++)
                {
                    var e = steps.GetArrayElementAtIndex(i);
                    if (e.FindPropertyRelative("id").intValue != (int)id) continue;
                    found++;
                    CheckLines(e, id.ToString(), problems);
                }
                if (found != 1) problems.Add(id + " has " + found + " presentations");
            }
            foreach (var name in new[] { "_buff", "_backToRun", "_skillTab", "_skillUnlock", "_skillShort", "_runeTab", "_runeCell", "_runeEquip" })
                CheckLines(so.FindProperty(name), "TutorialManager." + name, problems);

            // The guided run's script names real items and mutations.
            var data = AssetDatabase.LoadAssetAtPath<MimicDatabase>("Assets/_Mimic/Data/MimicDatabase.asset").Data;
            if (!data.HasItem(so.FindProperty("_mergeItem").stringValue)) problems.Add("TutorialManager._mergeItem is no item");
            var loot = so.FindProperty("_waveLoot");
            if (loot.arraySize == 0) problems.Add("the guided run has no loot");
            for (int i = 0; i < loot.arraySize; i++)
            {
                var e = loot.GetArrayElementAtIndex(i);
                if (!data.HasItem(e.FindPropertyRelative("item").stringValue)) problems.Add("_waveLoot[" + i + "] is no item");
                if (e.FindPropertyRelative("count").intValue < 1) problems.Add("_waveLoot[" + i + "] drops nothing");
            }
            var tuning = so.FindProperty("_waveTuning");
            var tuned = new HashSet<int>();
            for (int i = 0; i < tuning.arraySize; i++)
            {
                var e = tuning.GetArrayElementAtIndex(i);
                int wave = e.FindPropertyRelative("wave").intValue;
                if (wave < 0 || wave >= data.Chapters[0].Waves.Count) problems.Add("_waveTuning[" + i + "] is no wave of chapter 1");
                if (!tuned.Add(wave)) problems.Add("_waveTuning tunes wave " + wave + " twice");
                foreach (var f in new[] { "hp", "dmg", "pace" })
                    if (e.FindPropertyRelative(f).floatValue <= 0f) problems.Add("_waveTuning[" + i + "]." + f + " is not above 0");
            }
            var draft = so.FindProperty("_draftMutations");
            if (draft.arraySize == 0) problems.Add("the guided draft has no mutation");
            for (int i = 0; i < draft.arraySize; i++)
                if (data.MutationIndex(draft.GetArrayElementAtIndex(i).stringValue) < 0) problems.Add("_draftMutations[" + i + "] is no mutation");
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        // A Say's lines: at least one, none empty, ASCII only (one missing glyph blanks a TMP text).
        private static void CheckLines(SerializedProperty say, string what, List<string> problems)
        {
            var lines = say != null ? say.FindPropertyRelative("lines") : null;
            if (lines == null || lines.arraySize == 0) { problems.Add(what + " has no words"); return; }
            for (int i = 0; i < lines.arraySize; i++)
            {
                string line = lines.GetArrayElementAtIndex(i).stringValue;
                if (string.IsNullOrEmpty(line)) problems.Add(what + "'s line " + (i + 1) + " is empty");
                foreach (char c in line ?? "")
                    if (c > 126) { problems.Add(what + "'s line " + (i + 1) + " is not ASCII"); break; }
            }
        }

        // MergeItem has a pair to walk: the first wave's scripted loot holds a twin of a start-kit _mergeItem (chapter 1's
        // kit on Normal, the guided run's), both at star 1.
        [Test]
        public void GuidedLootGivesTheMergeAPair()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var so = new SerializedObject(root.GetComponent<TutorialManager>());
            var data = AssetDatabase.LoadAssetAtPath<MimicDatabase>("Assets/_Mimic/Data/MimicDatabase.asset").Data;
            string item = so.FindProperty("_mergeItem").stringValue;
            int kit = 0;
            foreach (var s in data.Chapters[0].KitBelly(data.Rules.Mimic, false)) if (s.Id == item) kit++;
            foreach (var id in data.Chapters[0].KitTray(data.Rules.Mimic, false)) if (id == item) kit++;
            Assert.That(kit, Is.GreaterThan(0), "no " + item + " in chapter 1's kit");
            int dropped = 0;
            var loot = so.FindProperty("_waveLoot");
            for (int i = 0; i < loot.arraySize; i++)
            {
                var e = loot.GetArrayElementAtIndex(i);
                if (e.FindPropertyRelative("item").stringValue == item && e.FindPropertyRelative("wave").intValue == 0 &&
                    e.FindPropertyRelative("star").intValue == 1) dropped += e.FindPropertyRelative("count").intValue;
            }
            Assert.That(dropped, Is.GreaterThan(0), "wave 1 drops no star-1 " + item + " for the merge");
        }

        // The guided run with the prefab's _waveTuning, the greedy bot picking the drafts: every seed is won. The start kit
        // at star 1 for wave 1; then the bot takes the shelf as the lessons teach (each item onto a belly twin, else into
        // the belly): from wave 2 on (taught), or, lazy, only from wave 3 on (after wave 1 nothing but the lesson's merge,
        // the bow at star 2). Measured this way on 48 seeds (tutorial.md); a retune that loses the tutorial run fails here.
        [TestCase(true)]
        [TestCase(false)]
        public void GuidedRunStaysWinnable(bool lazy)
        {
            const System.Reflection.BindingFlags Inst = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            const System.Reflection.BindingFlags Stat = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
            var data = MimicTestData.Load();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<TutorialManager>();
            var tuning = typeof(TutorialManager).GetField("_waveTuning", Inst).GetValue(prefab);
            var bind = typeof(TutorialRuntime).GetMethod("Bind", Stat);
            var unbind = typeof(TutorialRuntime).GetMethod("Unbind", Stat);
            var lost = new List<string>();
            for (int s = 0; s < 12; s++)
            {
                var run = MimicTestData.NewRun(data, 1000 + s * 7919, out var meta);
                run.Feedback.Enabled = false;
                var go = new GameObject("Guide") { hideFlags = HideFlags.HideAndDontSave };
                var guide = go.AddComponent<TutorialManager>();
                typeof(TutorialManager).GetField("_waveTuning", Inst).SetValue(guide, tuning);
                typeof(TutorialManager).GetField("_progress", Inst).SetValue(guide, new TutorialProgress(meta.Save));
                typeof(TutorialManager).GetField("_ui", Inst).SetValue(guide, meta);
                bind.Invoke(null, new object[] { guide });
                try
                {
                    var bot = new GreedyBot(run);
                    run.NewRun(0, false);
                    for (int w = 0; w < data.Chapters[0].Waves.Count && run.Phase == RunPhase.Prep; w++)
                    {
                        // The kit's star in the belly: all 1 for wave 1, the bow merged once (the lesson) after it.
                        int[] stars = w == 0 ? new[] { 1, 1, 1 } : w == 1 ? new[] { 2, 1, 1 } : null;
                        if (stars != null && (w == 0 || lazy))
                        {
                            // The belly's go (the shelf's, the kit's loose items at first, is sold with the FIGHT press).
                            var had = new List<ItemInstance>(run.Bag.Items);
                            foreach (var it in had) run.Detach(it);
                            string[] ids = { "bow", "froststar", "clover" };
                            for (int i = 0; i < ids.Length; i++) Assert.IsTrue(run.AutoPlace(run.MakeItem(ids[i], stars[i])));
                        }
                        else
                        {
                            bot.TakeShelf();
                            bot.ManageBag();
                        }
                        run.StartWave();
                        for (int steps = 0; run.Phase == RunPhase.Fight && steps < 30 * 600; steps++)
                            run.Tick(GreedyBot.Step);
                        if (run.Phase == RunPhase.Reward) bot.PickReward();
                    }
                    if (!(run.Phase == RunPhase.Over && run.Win)) lost.Add("seed " + s + ": " + run.Phase + " at wave " + (run.Wave + 1));
                }
                finally
                {
                    unbind.Invoke(null, new object[] { guide });
                    Object.DestroyImmediate(go);
                }
            }
            Assert.That(lost, Is.Empty, string.Join("\n", lost));
        }

        // The merge lesson walks a _mergeItem pair alone (the tester's report, 2026-11-14): a clover pair is the
        // player's and is never pointed at; a bow pair is.
        [Test]
        public void MergeWalksTheMergeItemAlone()
        {
            const System.Reflection.BindingFlags Inst = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var data = MimicTestData.Load();
            var run = MimicTestData.NewRun(data, 1234, out var meta);
            run.Feedback.Enabled = false;
            var go = new GameObject("Guide") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var guide = go.AddComponent<TutorialManager>();
                typeof(TutorialManager).GetField("_mergeItem", Inst).SetValue(guide, "bow");
                var pick = typeof(TutorialManager).GetMethod("PickPair", Inst);
                var from = typeof(TutorialManager).GetField("_pairFrom", Inst);
                run.NewRun(0, false);
                // Chapter 1's kit (a bow, a frost star, a clover, all star 1) and a second clover: a pair, not the bow's.
                Assert.IsTrue(run.AutoPlace(run.MakeItem("clover", 1)));
                pick.Invoke(guide, new object[] { run });
                Assert.IsNull(from.GetValue(guide), "the clover pair was walked");
                Assert.IsTrue(run.AutoPlace(run.MakeItem("bow", 1)));
                pick.Invoke(guide, new object[] { run });
                var it = (ItemInstance)from.GetValue(guide);
                Assert.IsNotNull(it, "the bow pair was not walked");
                Assert.AreEqual("bow", it.Id);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void SceneWiresTheBellyAndTheHud()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                TutorialManager tm = null;
                foreach (var go in scene.GetRootGameObjects())
                    if (tm == null) tm = go.GetComponentInChildren<TutorialManager>(true);
                Assert.That(tm, Is.Not.Null, "no TutorialManager in " + ScenePath);
                var so = new SerializedObject(tm);
                Assert.That(so.FindProperty("_belly").objectReferenceValue, Is.Not.Null, "TutorialManager._belly is not wired on the scene instance");
                Assert.That(so.FindProperty("_hud").objectReferenceValue, Is.Not.Null, "TutorialManager._hud is not wired on the scene instance");
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
