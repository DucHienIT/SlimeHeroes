using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Mimic.Tests
{
    // The first-launch intro is hand-edited in UIRoot.prefab: every layout has a slot and a shot per panel, every
    // panel and bit has its picture, and the parts IntroComic drives are wired.
    public class IntroPrefabTests
    {
        private const string PrefabPath = "Assets/_Mimic/Prefabs/UI/UIRoot.prefab";

        [Test]
        public void IntroIsWired()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var problems = new List<string>();
            var intro = root.GetComponentInChildren<IntroComic>(true);
            Assert.That(intro, Is.Not.Null, "UIRoot has no IntroComic");
            if (new SerializedObject(root.GetComponent<UIManager>()).FindProperty("_intro").objectReferenceValue != intro)
                problems.Add("UIManager._intro is not the intro");

            var so = new SerializedObject(intro);
            foreach (var name in new[] { "_group", "_stage", "_view", "_camera", "_content", "_flash", "_tap", "_skip", "_dive", "_music" })
                if (so.FindProperty(name).objectReferenceValue == null) problems.Add("IntroComic." + name + " is empty");
            for (int i = 0; i < 2; i++)
            {
                if (so.FindProperty("_backs").GetArrayElementAtIndex(i).objectReferenceValue == null) problems.Add("IntroComic._backs[" + i + "] is empty");
                if (so.FindProperty("_backFits").GetArrayElementAtIndex(i).objectReferenceValue == null) problems.Add("IntroComic._backFits[" + i + "] is empty");
            }

            var panels = so.FindProperty("_panels");
            int count = panels.arraySize;
            Assert.That(count, Is.GreaterThan(0), "no panels");
            for (int i = 0; i < count; i++)
            {
                var panel = (IntroPanel)panels.GetArrayElementAtIndex(i).objectReferenceValue;
                if (panel == null)
                {
                    problems.Add("panel " + i + " is empty");
                    continue;
                }
                if (panel.GetComponent<Image>().sprite == null) problems.Add(panel.name + " has no picture");
                if (panel.Blur == null) problems.Add(panel.name + " has no blur");
                foreach (var bit in panel.GetComponentsInChildren<IntroBit>(true))
                    if (bit.GetComponent<Image>().sprite == null) problems.Add(panel.name + "/" + bit.name + " has no picture");
            }

            var layouts = so.FindProperty("_layouts");
            if (layouts.arraySize != System.Enum.GetValues(typeof(IntroComic.Layout)).Length) problems.Add("one IntroLayout per IntroComic.Layout");
            for (int i = 0; i < layouts.arraySize; i++)
            {
                var layout = (IntroLayout)layouts.GetArrayElementAtIndex(i).objectReferenceValue;
                if (layout == null)
                {
                    problems.Add("layout " + i + " is empty");
                    continue;
                }
                if (layout.Count != count) problems.Add(layout.name + " has " + layout.Count + " slots for " + count + " panels");
                for (int p = 0; p < Mathf.Min(layout.Count, count); p++)
                {
                    if (layout.Slot(p) == null) problems.Add(layout.name + " slot " + p + " is empty");
                    if (layout.Shot(p) == null) problems.Add(layout.name + " shot " + p + " is empty");
                }
                if (layout.End == null) problems.Add(layout.name + " has no End");
            }
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }
    }
}
