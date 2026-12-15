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
            Assert.That(p.Current, Is.EqualTo(TutorialStepId.DragItem));
            Assert.That(p.MarkCompleted(TutorialStepId.DragItem), Is.True);
            Assert.That(p.Current, Is.EqualTo(TutorialStepId.LootTray), "the loot tray's words come before FIGHT");
            Assert.That(p.MarkCompleted(TutorialStepId.LootTray), Is.True);
            Assert.That(p.Current, Is.EqualTo(TutorialStepId.StartFight));
            Assert.That(p.MarkCompleted(TutorialStepId.DragItem), Is.False, "a replayed step takes nothing back");
            Assert.That(p.MarkCompleted(TutorialStepId.FinishRun), Is.True);
            Assert.That(p.Current, Is.EqualTo(TutorialStepId.EquipmentMenu), "a later step banks the ones before it");
            Assert.That(p.Passed(TutorialStepId.MergeMaxItem), Is.True);
            Assert.That(p.MarkCompleted(TutorialStepId.MergeItem), Is.False);
            Assert.That(p.MarkCompleted(TutorialStepId.TalentLearn), Is.True);
            Assert.That(p.IsComplete, Is.True);
            Assert.That(p.Current, Is.EqualTo(TutorialStepId.None));
        }

        [Test]
        public void KeysStandBesideTheLadder()
        {
            var p = Progress();
            Assert.That(p.MarkSeen(TutorialProgress.GiftKey), Is.True);
            Assert.That(p.MarkSeen(TutorialProgress.GiftKey), Is.False);
            Assert.That(p.Seen(TutorialProgress.GiftKey), Is.True);
            Assert.That(p.Completed, Is.EqualTo(0), "a key moves no ladder step");
            p.Forget(TutorialProgress.GiftKey);
            Assert.That(p.Seen(TutorialProgress.GiftKey), Is.False);

            p.MarkSeen(TutorialProgress.BeganKey);
            p.SkipAll();
            Assert.That(p.IsComplete, Is.True);
            p.Reset();
            Assert.That(p.Current, Is.EqualTo(TutorialStepId.DragItem));
            Assert.That(p.Seen(TutorialProgress.BeganKey), Is.False);
        }

        // The Talents tab is shut until the guide reveals it before its lesson; a save past the lesson has it open.
        [Test]
        public void TalentsTabOpensWithItsReveal()
        {
            var p = Progress();
            Assert.That(p.TalentsShut, Is.True, "a fresh save");
            p.MarkCompleted(TutorialStepId.FinishSecondRun);
            Assert.That(p.TalentsShut, Is.True, "on the lesson, before the reveal");
            p.MarkSeen(TutorialProgress.TalentsKey);
            Assert.That(p.TalentsShut, Is.False, "revealed");

            p.Reset();
            p.MarkCompleted(TutorialStepId.TalentMenu);
            Assert.That(p.TalentsShut, Is.False, "a save already past the lesson");
            p.Reset();
            p.SkipAll();
            Assert.That(p.TalentsShut, Is.False, "skipped");
        }

        // The Equipment tab the same way, until its own lesson (the guide reveals it instead of the Enemies' news).
        [Test]
        public void EquipmentTabOpensWithItsReveal()
        {
            var p = Progress();
            Assert.That(p.EquipmentShut, Is.True, "a fresh save");
            p.MarkCompleted(TutorialStepId.FinishRun);
            Assert.That(p.EquipmentShut, Is.True, "on the lesson, before the reveal");
            p.MarkSeen(TutorialProgress.EquipmentKey);
            Assert.That(p.EquipmentShut, Is.False, "revealed");
            Assert.That(p.TalentsShut, Is.True, "the Talents wait for theirs");

            p.Reset();
            p.MarkCompleted(TutorialStepId.EquipmentMenu);
            Assert.That(p.EquipmentShut, Is.False, "a save already past the lesson");
            p.Reset();
            p.SkipAll();
            Assert.That(p.EquipmentShut, Is.False, "skipped");
        }

        // The Encyclopedia tab opens with the Talents (the unlock table, 2026-12-04): shut until TalentMenu reveals it,
        // its own key, just before the Talents' reveal.
        [Test]
        public void EncyclopediaTabOpensWithTheTalents()
        {
            var p = Progress();
            Assert.That(p.EncyclopediaShut, Is.True, "a fresh save");
            p.MarkCompleted(TutorialStepId.EquipmentMenu);
            p.MarkSeen(TutorialProgress.EquipmentKey);
            Assert.That(p.EncyclopediaShut, Is.True, "the Equipment's reveal does not open it");
            p.MarkCompleted(TutorialStepId.FinishSecondRun);
            Assert.That(p.EncyclopediaShut, Is.True, "on the Talents' lesson, before the reveal");
            p.MarkSeen(TutorialProgress.EncyclopediaKey);
            Assert.That(p.EncyclopediaShut, Is.False, "revealed");
            Assert.That(p.TalentsShut, Is.True, "the Talents' reveal comes after it");

            p.Reset();
            p.MarkCompleted(TutorialStepId.TalentMenu);
            Assert.That(p.EncyclopediaShut, Is.False, "a save already past the lesson");
            p.Reset();
            p.SkipAll();
            Assert.That(p.EncyclopediaShut, Is.False, "skipped");
        }

        // A Nightmare's reveal is held until the second run is played, then plays before the Talents' reveal and lesson
        // (the user's call, 2026-11-14), not after the whole guide.
        [Test]
        public void NightmareRevealWaitsForTheSecondRun()
        {
            var p = Progress();
            Assert.That(p.NightmareHeld, Is.True, "a fresh save");
            p.MarkCompleted(TutorialStepId.NextMatch);
            Assert.That(p.NightmareHeld, Is.True, "in the second run");
            p.MarkCompleted(TutorialStepId.FinishSecondRun);
            Assert.That(p.NightmareHeld, Is.False, "back on the menu after the second run");
            Assert.That(p.TalentsShut, Is.True, "the Talents' reveal comes after it");
            p.Reset();
            p.SkipAll();
            Assert.That(p.NightmareHeld, Is.False, "skipped");
        }

        // The cheat's jump (Tools > Mimic > Cheats > Tutorial) puts the guide on any step, back or forth, with the keys a
        // save that got there has: a tab's reveal plays again on its lesson and the tab shuts again before it.
        [Test]
        public void JumpGoesBothWaysWithItsKeys()
        {
            var p = Progress();
            p.JumpTo(TutorialStepId.TalentMenu);
            Assert.That(p.Current, Is.EqualTo(TutorialStepId.TalentMenu));
            Assert.That(p.EquipmentShut, Is.False, "past the Equipment lesson");
            Assert.That(p.Seen(TutorialProgress.EquipmentKey), Is.True);
            Assert.That(p.TalentsShut, Is.True, "on the Talents' lesson: its reveal plays");
            Assert.That(p.EncyclopediaShut, Is.True);

            p.JumpTo(TutorialStepId.None);
            Assert.That(p.IsComplete, Is.True);
            Assert.That(p.TalentsShut || p.EncyclopediaShut || p.EquipmentShut, Is.False, "every tab open");

            p.JumpTo(TutorialStepId.EquipmentMenu);
            Assert.That(p.Current, Is.EqualTo(TutorialStepId.EquipmentMenu), "back from the end");
            Assert.That(p.EquipmentShut, Is.True, "on the Equipment lesson: its reveal plays again");
            Assert.That(p.TalentsShut, Is.True, "shut again");
            Assert.That(p.EncyclopediaShut, Is.True, "shut again");

            p.MarkSeen(TutorialProgress.GiftKey);
            p.JumpTo(TutorialStepId.MergeMaxItem);
            Assert.That(p.Seen(TutorialProgress.GiftKey), Is.False, "the gift box comes again");
            Assert.That(p.Seen(TutorialProgress.BeganKey), Is.True);

            p.JumpTo(TutorialStepId.DragItem);
            Assert.That(p.Completed, Is.EqualTo(0), "a jump to the first step is a reset");
            Assert.That(p.Seen(TutorialProgress.BeganKey), Is.False, "tutorial_begin goes again");
        }

        // The enum values are the save: the ladder is 1..StepCount without a gap, in docs/Tutorial.png's order.
        [Test]
        public void LadderEndsOnItsLastStep()
        {
            Assert.That(TutorialProgress.StepCount, Is.EqualTo((int)TutorialStepId.TalentLearn));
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
            Assert.That(p.Current, Is.EqualTo(TutorialStepId.DragItem));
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
            Assert.That(p.TalentsShut, Is.False);
        }

        // A save on this ladder before LootTray went in (version 2, 2026-11-13 to 11-20): every step from StartFight on is
        // one number up now. One past DragItem moves up with it (LootTray banked), one on LootTray's place meets it.
        [Test]
        public void SecondLadderSaveMovesPastTheLootTray()
        {
            var on = Progress(Newtonsoft.Json.JsonConvert.DeserializeObject<SaveFile>("{\"Meta\":{\"Tutorial\":1,\"TutorialVersion\":2}}"));
            Assert.That(on.Migrate(), Is.True);
            Assert.That(on.Current, Is.EqualTo(TutorialStepId.LootTray), "DragItem passed: the loot tray's words next");
            Object.DestroyImmediate(_go);

            // Version 2's 7 was FinishRun (passed): the player is on the Equipment lesson, keys kept.
            var past = Progress(Newtonsoft.Json.JsonConvert.DeserializeObject<SaveFile>("{\"Meta\":{\"Tutorial\":7,\"TutorialVersion\":2,\"TutorialSeen\":[\"begin\",\"equipment\"]}}"));
            Assert.That(past.Migrate(), Is.True);
            Assert.That(past.Passed(TutorialStepId.FinishRun), Is.True);
            Assert.That(past.Current, Is.EqualTo(TutorialStepId.EquipmentMenu));
            Assert.That(past.Seen(TutorialProgress.EquipmentKey), Is.True, "the keys stay");
            Assert.That(past.Migrate(), Is.False, "once");
            Object.DestroyImmediate(_go);

            // Version 2's 10 was EquipItem (passed): through version 3's numbers (11), AutoEquip is passed.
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
        // 11) where AutoEquip (10) is now: every step from EquipItem on is one number down.
        [Test]
        public void ThirdLadderSaveMeetsAutoEquip()
        {
            // Version 3's 9: EquipmentMenu passed, no change.
            var tab = Progress(Newtonsoft.Json.JsonConvert.DeserializeObject<SaveFile>("{\"Meta\":{\"Tutorial\":9,\"TutorialVersion\":3}}"));
            Assert.That(tab.Migrate(), Is.True);
            Assert.That(tab.Current, Is.EqualTo(TutorialStepId.AutoEquip));
            Assert.That(tab.Migrate(), Is.False, "once");
            Object.DestroyImmediate(_go);

            // Version 3's 10: a gear card was opened, Equip not pressed: on AutoEquip.
            var card = Progress(Newtonsoft.Json.JsonConvert.DeserializeObject<SaveFile>("{\"Meta\":{\"Tutorial\":10,\"TutorialVersion\":3}}"));
            Assert.That(card.Migrate(), Is.True);
            Assert.That(card.Current, Is.EqualTo(TutorialStepId.AutoEquip));
            Object.DestroyImmediate(_go);

            // Version 3's 11: Equip pressed: AutoEquip passed, the hand on PLAY next.
            var equipped = Progress(Newtonsoft.Json.JsonConvert.DeserializeObject<SaveFile>("{\"Meta\":{\"Tutorial\":11,\"TutorialVersion\":3,\"TutorialSeen\":[\"begin\",\"equipment\"]}}"));
            Assert.That(equipped.Migrate(), Is.True);
            Assert.That(equipped.Current, Is.EqualTo(TutorialStepId.NextMatch));
            Assert.That(equipped.Seen(TutorialProgress.EquipmentKey), Is.True, "the keys stay");
            Object.DestroyImmediate(_go);

            // Version 3's 13 (FinishSecondRun passed): on TalentMenu.
            var talents = Progress(Newtonsoft.Json.JsonConvert.DeserializeObject<SaveFile>("{\"Meta\":{\"Tutorial\":13,\"TutorialVersion\":3}}"));
            Assert.That(talents.Migrate(), Is.True);
            Assert.That(talents.Current, Is.EqualTo(TutorialStepId.TalentMenu));
            Object.DestroyImmediate(_go);

            // Version 3's last step (15, TalentLearn): done.
            var done = Progress(Newtonsoft.Json.JsonConvert.DeserializeObject<SaveFile>("{\"Meta\":{\"Tutorial\":15,\"TutorialVersion\":3}}"));
            Assert.That(done.Migrate(), Is.True);
            Assert.That(done.IsComplete, Is.True);
        }

        // No manager bound (tests, previews, bots): nothing is gated or laid out.
        [Test]
        public void NothingIsGatedWithoutAManager()
        {
            Assert.That(TutorialRuntime.IsHolding, Is.False);
            Assert.That(TutorialRuntime.AllowsFight, Is.True);
            Assert.That(TutorialRuntime.AllowsShelf, Is.True);
            Assert.That(TutorialRuntime.AllowsSpit, Is.True);
            Assert.That(TutorialRuntime.AllowsPick(null), Is.True);
            Assert.That(TutorialRuntime.AllowsDrop(null, DropZone.Tray, 0, 0, null, null, false), Is.True);
            Assert.That(TutorialRuntime.AllowsMerge(null, null), Is.True);
            Assert.That(TutorialRuntime.AllowsTurn, Is.True);
            Assert.That(TutorialRuntime.EquipmentShut || TutorialRuntime.TalentsShut || TutorialRuntime.EncyclopediaShut, Is.False);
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
            foreach (var name in new[] { "_overlay", "_ui", "_menu", "_playPage", "_talentPage", "_reveal", "_dialogs", "_intro", "_dive",
                         "_reward", "_equipmentPage", "_autoEquip" })
                if (so.FindProperty(name).objectReferenceValue == null) problems.Add("TutorialManager." + name + " is empty");

            var overlay = (TutorialOverlay)so.FindProperty("_overlay").objectReferenceValue;
            if (overlay != null)
            {
                var ov = new SerializedObject(overlay);
                foreach (var name in new[] { "_group", "_dimTop", "_dimBottom", "_dimLeft", "_dimRight", "_feather", "_featherImage", "_hand", "_handGroup", "_caption", "_captionText",
                             "_gift", "_giftRays", "_giftGlow", "_giftBox", "_giftButton" })
                    if (ov.FindProperty(name).objectReferenceValue == null) problems.Add("TutorialOverlay." + name + " is empty");
                // The gift box opens with the tap: a Button that tints (its disabled colour as it bursts) would grey it.
                var giftButton = (UnityEngine.UI.Button)ov.FindProperty("_giftButton").objectReferenceValue;
                if (giftButton != null && giftButton.transition != UnityEngine.UI.Selectable.Transition.None)
                    problems.Add("the gift box's Button must not tint (Transition None)");
                // A Button under a CanvasGroup that is not interactable ignores every tap: the gift box would never open.
                var group = (CanvasGroup)ov.FindProperty("_group").objectReferenceValue;
                if (group != null && !group.interactable) problems.Add("the overlay's CanvasGroup must be interactable (the gift box's Button)");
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
            }

            // Every step that shows words has one presentation with an ASCII caption (FinishSecondRun shows none: a run
            // step on the menu has FinishRun's), and the reported ones carry docs/Tutorial.png's analytics names.
            var names = new Dictionary<TutorialStepId, string>
            {
                { TutorialStepId.DragItem, "drag_item" }, { TutorialStepId.LootTray, "loot_tray" },
                { TutorialStepId.StartFight, "start_fight" },
                { TutorialStepId.RoguelikeSkill, "roguelike_skill" }, { TutorialStepId.MergeItem, "merge_item" },
                { TutorialStepId.MergeMaxItem, "merge_max_item" }, { TutorialStepId.ThrowItem, "throw_item" },
                { TutorialStepId.FinishRun, "" }, { TutorialStepId.EquipmentMenu, "equipment_menu" },
                { TutorialStepId.AutoEquip, "auto_equip" },
                { TutorialStepId.NextMatch, "next_match" }, { TutorialStepId.TalentMenu, "talent_menu" },
                { TutorialStepId.TalentLearn, "talent_learn" },
            };
            var steps = so.FindProperty("_steps");
            foreach (TutorialStepId id in System.Enum.GetValues(typeof(TutorialStepId)))
            {
                if (id == TutorialStepId.None || id == TutorialStepId.FinishSecondRun) continue;
                int found = 0;
                for (int i = 0; i < steps.arraySize; i++)
                {
                    var e = steps.GetArrayElementAtIndex(i);
                    if (e.FindPropertyRelative("id").intValue != (int)id) continue;
                    found++;
                    string caption = e.FindPropertyRelative("caption").stringValue;
                    if (string.IsNullOrEmpty(caption)) problems.Add(id + " has no caption");
                    foreach (char c in caption ?? "")
                        if (c > 126) { problems.Add(id + "'s caption is not ASCII"); break; }
                    string name = e.FindPropertyRelative("analyticsName").stringValue ?? "";
                    if (names.TryGetValue(id, out var want) && name != want) problems.Add(id + " reports '" + name + "', the spec says '" + want + "'");
                }
                if (found != 1) problems.Add(id + " has " + found + " presentations");
            }

            // The guided run's script names real items and mutations.
            var data = AssetDatabase.LoadAssetAtPath<MimicDatabase>("Assets/_Mimic/Data/MimicDatabase.asset").Data;
            foreach (var name in new[] { "_giftItem", "_throwItem" })
                if (!data.HasItem(so.FindProperty(name).stringValue)) problems.Add("TutorialManager." + name + " is no item");
            // The loot tray's words can be read before a tap passes them, and pass by themselves later.
            float read = so.FindProperty("_lootRead").floatValue, time = so.FindProperty("_lootTime").floatValue;
            if (read <= 0f || time <= read) problems.Add("TutorialManager._lootTime (" + time + ") must be above _lootRead (" + read + "), above 0");
            // The throw's weapon arriving, and the crown walked next to the bow, have their own words.
            foreach (var name in new[] { "_throwCaption", "_buffCaption" })
            {
                string words = so.FindProperty(name).stringValue;
                if (string.IsNullOrEmpty(words)) problems.Add("TutorialManager." + name + " is empty");
                foreach (char c in words ?? "")
                    if (c > 126) { problems.Add("TutorialManager." + name + " is not ASCII"); break; }
            }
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

        // docs/Tutorial.png: the start kit and the guided waves' loot merge the gift item up to one star under the top,
        // so the copy found after them makes the top star (the showcase). Every bow pair merged, as the hand walks them.
        [Test]
        public void GuidedLootEndsOneStarUnderTheTop()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var so = new SerializedObject(root.GetComponent<TutorialManager>());
            var data = AssetDatabase.LoadAssetAtPath<MimicDatabase>("Assets/_Mimic/Data/MimicDatabase.asset").Data;
            string gift = so.FindProperty("_giftItem").stringValue;
            int giftWave = so.FindProperty("_giftWave").intValue;
            int max = data.Rules.Star.Max;
            var count = new int[max + 2];
            // The guided run is chapter 1's on Normal (the intro starts it), with chapter 1's kit.
            foreach (var s in data.Chapters[0].KitBelly(data.Rules.Mimic, false)) if (s.Id == gift) count[1]++;
            foreach (var id in data.Chapters[0].KitTray(data.Rules.Mimic, false)) if (id == gift) count[1]++;
            var loot = so.FindProperty("_waveLoot");
            for (int i = 0; i < loot.arraySize; i++)
            {
                var e = loot.GetArrayElementAtIndex(i);
                if (e.FindPropertyRelative("item").stringValue != gift || e.FindPropertyRelative("wave").intValue >= giftWave) continue;
                count[e.FindPropertyRelative("star").intValue] += e.FindPropertyRelative("count").intValue;
            }
            for (int s = 1; s < max; s++)
            {
                count[s + 1] += count[s] / 2;
                count[s] %= 2;
            }
            int best = 0;
            for (int s = 1; s <= max; s++) if (count[s] > 0) best = s;
            Assert.That(best, Is.EqualTo(max - 1), "the best " + gift + " before the copy");
        }

        // The guided run with the prefab's _waveTuning, on the loadouts its script gives (the kit at star 1, then the bow
        // at 3, then the bow at 5), the greedy bot playing: every seed is won. The dagger and the crown stay at star 1:
        // their merges are the player's (2026-11-14), so the weakest player may leave them. The tuning was measured this
        // way (tutorial.md); a retune that loses the tutorial run fails here.
        [Test]
        public void GuidedRunStaysWinnable()
        {
            const System.Reflection.BindingFlags Inst = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            const System.Reflection.BindingFlags Stat = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
            var data = MimicTestData.Load();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<TutorialManager>();
            var tuning = typeof(TutorialManager).GetField("_waveTuning", Inst).GetValue(prefab);
            var bind = typeof(TutorialRuntime).GetMethod("Bind", Stat);
            var unbind = typeof(TutorialRuntime).GetMethod("Unbind", Stat);
            var lost = new List<string>();
            for (int s = 0; s < 8; s++)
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
                        int[] stars = w == 0 ? new[] { 1, 1, 1 } : w == 1 ? new[] { 3, 1, 1 } : w == 2 ? new[] { 5, 1, 1 } : null;
                        if (stars != null)
                        {
                            var had = new List<ItemInstance>(run.Bag.Items);
                            had.AddRange(run.Tray.Items);
                            foreach (var it in had) run.Detach(it);
                            string[] ids = { "bow", "dagger", "coin" };
                            for (int i = 0; i < ids.Length; i++) Assert.IsTrue(run.AutoPlace(run.MakeItem(ids[i], stars[i])));
                        }
                        else
                        {
                            bot.TakeShelf();
                            bot.ManageBag();
                        }
                        run.StartWave();
                        for (int steps = 0; run.Phase == RunPhase.Fight && steps < 30 * 600; steps++)
                        {
                            run.Tick(GreedyBot.Step);
                            if (run.ReviveOpen) run.DeclineRevive();
                        }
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

        // The merge lessons walk the gift item's pairs alone (the tester's report, 2026-11-14): a crown pair is the
        // player's and is never pointed at; a bow pair is.
        [Test]
        public void MergesWalkTheGiftItemAlone()
        {
            const System.Reflection.BindingFlags Inst = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var data = MimicTestData.Load();
            var run = MimicTestData.NewRun(data, 1234, out var meta);
            run.Feedback.Enabled = false;
            var go = new GameObject("Guide") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var guide = go.AddComponent<TutorialManager>();
                typeof(TutorialManager).GetField("_giftItem", Inst).SetValue(guide, "bow");
                var pick = typeof(TutorialManager).GetMethod("PickPair", Inst);
                var from = typeof(TutorialManager).GetField("_pairFrom", Inst);
                run.NewRun(0, false);
                // Chapter 1's kit (a bow, a dagger, a crown, all star 1) and a second crown: a pair, not the bow's.
                Assert.IsTrue(run.AutoPlace(run.MakeItem("coin", 1)));
                pick.Invoke(guide, new object[] { run });
                Assert.IsNull(from.GetValue(guide), "the crown pair was walked");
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
