using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mimic.Tests
{
    // Every sound the game asks for by name is on the AudioManager prefab (a missing one only logs "Clip not found"
    // when it should play), and every clip there has a level in the mix (without one it plays at full scale).
    public class SoundTests
    {
        private const string AudioManagerPath = "Assets/Prefabs/Shared/AudioManager.prefab";
        private const string PrefabFolder = "Assets/_Mimic/Prefabs";

        private static AudioManager Manager()
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(AudioManagerPath);
            Assert.That(go, Is.Not.Null, AudioManagerPath + " is missing");
            return go.GetComponent<AudioManager>();
        }

        private static HashSet<string> ClipNames()
        {
            var names = new HashSet<string>();
            foreach (var clip in Manager().audioClips)
                if (clip != null) names.Add(clip.name);
            return names;
        }

        [Test]
        public void EverySimSoundHasAClip()
        {
            var clips = ClipNames();
            var missing = new List<string>();
            foreach (var name in Enum.GetNames(typeof(Sfx)))
            {
                string clip = "sfx_" + name.ToLowerInvariant();
                if (!clips.Contains(clip)) missing.Add(clip);
            }
            Assert.That(missing, Is.Empty, string.Join(", ", missing));
        }

        [Test]
        public void EveryUiSoundHasAClip()
        {
            var clips = ClipNames();
            var missing = new List<string>();
            foreach (var f in typeof(UiSfx).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (!f.IsLiteral || f.FieldType != typeof(string)) continue;
                string clip = "sfx_" + (string)f.GetRawConstantValue();
                if (!clips.Contains(clip)) missing.Add("UiSfx." + f.Name + " (" + clip + ")");
            }
            Assert.That(missing, Is.Empty, string.Join(", ", missing));
        }

        // The sounds set in the Inspector: every string field of the game's own components named ...Sfx.
        [Test]
        public void EverySoundNamedInAPrefabHasAClip()
        {
            var clips = ClipNames();
            var game = typeof(UiSfx).Assembly;
            var missing = new List<string>();
            int seen = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (mb == null || mb.GetType().Assembly != game) continue;
                    var it = new SerializedObject(mb).GetIterator();
                    while (it.Next(true))
                    {
                        if (it.propertyType != SerializedPropertyType.String) continue;
                        if (!it.name.EndsWith("Sfx", StringComparison.OrdinalIgnoreCase)) continue;
                        seen++;
                        if (string.IsNullOrEmpty(it.stringValue)) continue;
                        if (!clips.Contains("sfx_" + it.stringValue))
                            missing.Add(path + ": " + mb.name + "." + mb.GetType().Name + "." + it.propertyPath + " = " + it.stringValue);
                    }
                }
            }
            Assert.That(seen, Is.GreaterThan(0), "no ...Sfx field found: did they get renamed?");
            Assert.That(missing, Is.Empty, string.Join("\n", missing));
        }

        [Test]
        public void EveryClipHasALevel()
        {
            var manager = Manager();
            var mix = new SerializedObject(manager).FindProperty("_mix").objectReferenceValue as SfxMix;
            Assert.That(mix, Is.Not.Null, "AudioManager._mix is empty");
            var missing = new List<string>();
            foreach (var clip in manager.audioClips)
            {
                if (clip == null) continue;
                SfxMix.Row row;
                if (!mix.TryGet(clip, out row)) missing.Add(clip.name);
            }
            Assert.That(missing, Is.Empty, string.Join(", ", missing));
        }
    }
}
