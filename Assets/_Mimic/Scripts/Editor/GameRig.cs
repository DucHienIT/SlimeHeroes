using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// The run as it sits in Gameplay.unity (a Game object with RunManager, a Battle child with BattleManager
// and its six systems), wired the same way and initialised: for the EditMode tests and the editor
// preview harnesses, which run a fight without the scene.
public static class GameRig
{
    private const string PartsDir = "Assets/_Mimic/Prefabs/Battle/Parts/";

    // field: a field view whose layers the pooled foes, shots, fire pools and floor loot stand on (when the
    // fight is rendered); null = plain parents in the rig.
    public static RunManager Build(Scene scene, GameData data, UIManager meta, Rng rng, FieldView field = null)
    {
        var game = new GameObject("Game");
        SceneManager.MoveGameObjectToScene(game, scene);
        var battleGo = new GameObject("Battle");
        battleGo.transform.SetParent(game.transform, false);
        var foes = battleGo.AddComponent<EnemyManager>();
        Wire(foes, "_prefab", Part<Enemy>("FoeView"), "_root", Layer<FoeLayer>(field, game, "Foes"));
        SetInt(foes, "_prewarm", 72);
        var loot = battleGo.AddComponent<LootManager>();
        Wire(loot, "_prefab", Part<FloorLoot>("LootView"), "_root", Layer<LootLayer>(field, game, "Loot"));
        SetInt(loot, "_prewarm", 24);
        var battle = battleGo.AddComponent<BattleManager>();
        Wire(battle,
            "_foes", foes,
            "_damage", battleGo.AddComponent<DamageSystem>(),
            "_items", battleGo.AddComponent<ItemFiring>(),
            "_projectiles", battleGo.AddComponent<ProjectileManager>(),
            "_hexes", battleGo.AddComponent<HexManager>(),
            "_loot", loot,
            "_shotPrefab", Part<Projectile>("ShotView"), "_shotRoot", Layer<ShotLayer>(field, game, "Shots"),
            "_zonePrefab", Part<Zone>("ZoneView"), "_zoneRoot", Layer<ZoneLayer>(field, game, "Zones"));
        var bellyGo = new GameObject("Belly");
        bellyGo.transform.SetParent(game.transform, false);
        var run = game.AddComponent<RunManager>();
        Wire(run, "_battle", battle, "_bag", bellyGo.AddComponent<Bag>());
        run.Init(data, meta, rng);
        return run;
    }

    private static T Part<T>(string name) where T : Component =>
        AssetDatabase.LoadAssetAtPath<T>(PartsDir + name + ".prefab");

    private static Transform Layer<T>(FieldView field, GameObject game, string name) where T : Component
    {
        if (field != null) return field.GetComponentInChildren<T>(true).transform;
        var t = new GameObject(name).transform;
        t.SetParent(game.transform, false);
        return t;
    }

    private static void SetInt(Object target, string field, int value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).intValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Wire(Object target, params object[] kv)
    {
        var so = new SerializedObject(target);
        for (int i = 0; i < kv.Length; i += 2)
        {
            var p = so.FindProperty((string)kv[i]);
            if (p == null)
            {
                Debug.LogError("[GameRig] " + target.GetType().Name + " has no field " + kv[i]);
                continue;
            }
            p.objectReferenceValue = (Object)kv[i + 1];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
