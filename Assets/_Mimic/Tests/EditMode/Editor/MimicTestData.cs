using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Mimic.Tests
{
    // The shipped content, built the way MimicGame builds it, and runs on a save that only lives in memory.
    public static class MimicTestData
    {
        public const string DatabasePath = "Assets/_Mimic/Data/MimicDatabase.asset";

        // Same settings as Save/SaveStore.
        public static readonly JsonSerializerSettings SaveSettings = new JsonSerializerSettings
        {
            Converters = { new StringEnumConverter() },
            NullValueHandling = NullValueHandling.Include,
        };

        // The meta rigs live in one preview scene, so no test touches the open scene; MimicTestRigs closes it.
        private static Scene _rigScene;

        public static MimicDatabase Database()
        {
            var db = AssetDatabase.LoadAssetAtPath<MimicDatabase>(DatabasePath);
            Assert.IsNotNull(db, "no MimicDatabase at " + DatabasePath);
            return db;
        }

        public static GameData Load() => Database().Data;

        // The meta managers as they sit on the UI root (Editor/MetaRig), on an in-memory save.
        public static UIManager NewMeta(SaveFile save = null)
        {
            if (!_rigScene.IsValid()) _rigScene = EditorSceneManager.NewPreviewScene();
            return MetaRig.Build(_rigScene, save);
        }

        public static RunManager NewRun(GameData data, int seed, out UIManager meta)
        {
            meta = NewMeta();
            return NewRun(data, meta, seed);
        }

        // A run (Editor/GameRig) on the given meta, in the rig scene.
        public static RunManager NewRun(GameData data, UIManager meta, int seed)
        {
            if (!_rigScene.IsValid()) _rigScene = EditorSceneManager.NewPreviewScene();
            return GameRig.Build(_rigScene, data, meta, new Rng(seed));
        }

        // Every free open tray cell gets a 1x1 `id`.
        public static void FillTray(RunManager run, string id)
        {
            var t = run.Tray;
            for (int x = 0; x < t.Cols; x++)
                for (int y = 0; y < t.Rows; y++)
                    if (t.IsOpen(x, y) && t.At(x, y) == null) run.PlaceInTray(run.MakeItem(id, 1), x, y);
        }

        public static void EmptyTray(RunManager run)
        {
            foreach (var it in new System.Collections.Generic.List<ItemInstance>(run.Tray.Items)) run.Tray.Remove(it);
        }

        public static void CloseRigs()
        {
            if (_rigScene.IsValid()) EditorSceneManager.ClosePreviewScene(_rigScene);
            _rigScene = default;
        }
    }

    [SetUpFixture]
    public class MimicTestRigs
    {
        [OneTimeTearDown]
        public void Close() => MimicTestData.CloseRigs();
    }
}
