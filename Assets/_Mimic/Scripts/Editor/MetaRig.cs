using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// The meta managers as they sit on the UI root, wired the same way, on a save that only lives in memory:
// for the EditMode tests and the editor preview harnesses, which run a Run without the UI prefab.
public static class MetaRig
{
    public const string DatabasePath = "Assets/_Mimic/Data/MimicDatabase.asset";
    public const string RunesPath = "Assets/_Mimic/Data/Runes.asset";
    public const string SkillTreePath = "Assets/_Mimic/Data/SkillTree.asset";

    public static UIManager Build(Scene scene, SaveFile save)
    {
        var db = AssetDatabase.LoadAssetAtPath<MimicDatabase>(DatabasePath);
        var go = new GameObject("MetaRig");
        SceneManager.MoveGameObjectToScene(go, scene);
        var file = go.AddComponent<SaveManager>();
        file.UseInMemory(save ?? new SaveFile());
        var coins = go.AddComponent<WalletManager>();
        Wire(coins, "_save", file);
        var account = go.AddComponent<AccountManager>();
        Wire(account, "_database", db, "_save", file, "_coins", coins);
        var chapters = go.AddComponent<ChapterManager>();
        Wire(chapters, "_database", db, "_save", file);
        var collection = go.AddComponent<CollectionManager>();
        Wire(collection, "_database", db, "_save", file, "_coins", coins);
        var chests = go.AddComponent<ChestManager>();
        Wire(chests, "_database", db, "_save", file, "_coins", coins, "_chapters", chapters);
        var runes = go.AddComponent<RuneManager>();
        Wire(runes, "_table", AssetDatabase.LoadAssetAtPath<RuneTableAsset>(RunesPath), "_database", db, "_save", file,
            "_coins", coins, "_account", account, "_chapters", chapters);
        var skills = go.AddComponent<SkillTreeManager>();
        Wire(skills, "_table", AssetDatabase.LoadAssetAtPath<SkillTreeAsset>(SkillTreePath), "_save", file, "_coins", coins);
        var ui = go.AddComponent<UIManager>();
        Wire(ui, "_save", file, "_coins", coins, "_account", account, "_chapters", chapters,
            "_chests", chests, "_collection", collection, "_runes", runes, "_skills", skills);
        return ui;
    }

    private static void Wire(Object target, params object[] kv)
    {
        var so = new SerializedObject(target);
        for (int i = 0; i < kv.Length; i += 2)
        {
            var p = so.FindProperty((string)kv[i]);
            if (p == null)
            {
                Debug.LogError("[MetaRig] " + target.GetType().Name + " has no field " + kv[i]);
                continue;
            }
            p.objectReferenceValue = (Object)kv[i + 1];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
