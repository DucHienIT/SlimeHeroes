using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Mimic.Tests
{
    // The first-launch intro is hand-edited in UIRoot.prefab: the layout has a slot and a shot per panel, every panel
    // (its Art), bit and light has its picture, and the parts IntroComic drives are wired.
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
            foreach (var name in new[] { "_layout", "_group", "_stage", "_view", "_content", "_flash", "_tap", "_skip", "_dive", "_music" })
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
                // its picture: the Art child, a Mask over the panel's lights
                var art = panel.GetComponentInChildren<Mask>(true);
                if (art == null || art.GetComponent<Image>().sprite == null) problems.Add(panel.name + " has no picture (Art with a Mask)");
                if (panel.Blur == null) problems.Add(panel.name + " has no blur");
                var pso = new SerializedObject(panel);
                foreach (var list in new[] { "_bits", "_lights" })
                    for (int b = 0; b < pso.FindProperty(list).arraySize; b++)
                        if (pso.FindProperty(list).GetArrayElementAtIndex(b).objectReferenceValue == null) problems.Add(panel.name + "." + list + "[" + b + "] is empty");
                foreach (var bit in panel.GetComponentsInChildren<IntroBit>(true))
                {
                    var graphic = new SerializedObject(bit).FindProperty("_graphic").objectReferenceValue as Image;
                    if (graphic == null || graphic.sprite == null) problems.Add(panel.name + "/" + bit.name + " has no picture");
                }
                foreach (var light in panel.GetComponentsInChildren<IntroLight>(true))
                {
                    var image = new SerializedObject(light).FindProperty("_image").objectReferenceValue as Image;
                    if (image == null || image.sprite == null) problems.Add(panel.name + "/" + light.name + " has no picture");
                }
            }

            var layout = (IntroLayout)so.FindProperty("_layout").objectReferenceValue;
            if (layout != null)
            {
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
