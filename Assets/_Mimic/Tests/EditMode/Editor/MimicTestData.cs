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

        // The items waiting on the floor (the shelf's first BellyLayout.ShelfCapacity, then the ones past it), in order:
        // a wave's loot, a reward card's item, the kit's loose items at a run's start.
        public static System.Collections.Generic.List<ItemInstance> FloorItems(RunManager run)
        {
            var list = new System.Collections.Generic.List<ItemInstance>();
            var floor = run.Combat.Floor;
            for (int i = 0; i < floor.Count; i++) if (floor[i].Item != null) list.Add(floor[i].Item);
            return list;
        }

        // Everything waiting on the floor goes (a run starts with the kit's loose items on the shelf), as if a finger
        // took each, with Stats.Eaten left as it was.
        public static void EmptyShelf(RunManager run)
        {
            var floor = run.Combat.Floor;
            int eaten = run.Stats.Eaten;
            while (floor.Count > 0) run.Combat.Loot.Take(floor[floor.Count - 1]);
            run.Stats.Eaten = eaten;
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
