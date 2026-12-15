using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mimic.Tests
{
    // The resume popup (a run an app closed mid-run left, offered as the menu opens) is hand-edited in UIRoot.prefab,
    // under Dialogs; it replaced the Play page's CONTINUE and Restart.
    public class ResumePopupTests
    {
        private const string PrefabPath = "Assets/_Mimic/Prefabs/UI/UIRoot.prefab";

        [Test]
        public void ResumePopupIsWired()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var dialogs = root.GetComponentInChildren<UiDialogs>(true);
            Assert.That(dialogs, Is.Not.Null, "UIRoot has no UiDialogs");
            var resume = (ResumeDialog)new SerializedObject(dialogs).FindProperty("_resume").objectReferenceValue;
            Assert.That(resume, Is.Not.Null, "UiDialogs._resume is empty");
            Assert.That(resume.transform.parent, Is.EqualTo(dialogs.transform), "the resume popup is not under Dialogs");
            Assert.That(resume.Modal, Is.True, "a tap outside must not close the resume popup");

            var problems = new List<string>();
            var so = new SerializedObject(resume);
            foreach (var name in new[] { "_panel", "_text", "_abandon", "_continue" })
                if (so.FindProperty(name).objectReferenceValue == null) problems.Add("ResumeDialog." + name + " is empty");
            if (so.FindProperty("_close").objectReferenceValue != null) problems.Add("the resume popup has an X: it must be answered");
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        [Test]
        public void PlayPageHasNoContinueLeft()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var page = root.GetComponentInChildren<PlayPage>(true);
            Assert.That(page, Is.Not.Null, "UIRoot has no PlayPage");
            var action = page.transform.Find("Lower/Action");
            Assert.That(action, Is.Not.Null, "PlayPage/Lower/Action is gone");
            Assert.That(action.Find("Restart"), Is.Null, "the Restart square is back beside PLAY");
        }
    }
}
