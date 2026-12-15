using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mimic.Tests
{
    // Every scene in the build hears through exactly one AudioListener, the camera's. The shared
    // AudioManager prefab used to carry a second one.
    public class SceneIntegrityTests
    {
        [Test]
        public void BuildScenesHaveExactlyOneAudioListener()
        {
            var problems = new List<string>();
            foreach (var entry in EditorBuildSettings.scenes)
            {
                if (!entry.enabled) continue;
                var scene = SceneManager.GetSceneByPath(entry.path);
                bool opened = !scene.isLoaded;
                if (opened) scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Additive);
                try
                {
                    int n = 0;
                    foreach (var root in scene.GetRootGameObjects()) n += root.GetComponentsInChildren<AudioListener>(true).Length;
                    if (n != 1) problems.Add(entry.path + " has " + n + " AudioListeners");
                }
                finally
                {
                    if (opened) EditorSceneManager.CloseScene(scene, true);
                }
            }
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }
    }
}
