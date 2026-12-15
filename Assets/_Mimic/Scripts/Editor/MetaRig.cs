using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// The meta managers as they sit on the UI root, wired the same way, on a save that only lives in memory:
// for the EditMode tests and the editor preview harnesses, which run a Run without the UI prefab.
public static class MetaRig
{
    public const string DatabasePath = "Assets/_Mimic/Data/MimicDatabase.asset";
    public const string EquipmentPath = "Assets/Modules/Equipment/Configs/EquipmentDatabase.asset";
    public const string EquipmentRewardsPath = "Assets/_Mimic/Data/EquipmentRewards.asset";
    public const string DailyLoginPath = "Assets/_Mimic/Data/DailyLogin.asset";
    public const string DailyQuestsPath = "Assets/_Mimic/Data/DailyQuests.asset";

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
        var talents = go.AddComponent<TalentManager>();
        Wire(talents, "_database", db, "_save", file, "_coins", coins);
        var chapters = go.AddComponent<ChapterManager>();
        Wire(chapters, "_database", db, "_save", file);
        var collection = go.AddComponent<CollectionManager>();
        Wire(collection, "_database", db, "_save", file, "_coins", coins);
        var chests = go.AddComponent<ChestManager>();
        Wire(chests, "_database", db, "_save", file, "_coins", coins, "_chapters", chapters);
        var equipment = go.AddComponent<EquipmentManager>();
        Wire(equipment, "_equipment", AssetDatabase.LoadAssetAtPath<Imba.Equipment.EquipmentDatabase>(EquipmentPath),
            "_database", db, "_save", file, "_coins", coins, "_talents", talents,
            "_rewards", AssetDatabase.LoadAssetAtPath<EquipmentRewardsAsset>(EquipmentRewardsPath));
        var quests = go.AddComponent<QuestManager>();
        Wire(quests, "_save", file, "_coins", coins, "_account", account, "_collection", collection,
            "_equipment", equipment, "_daily", AssetDatabase.LoadAssetAtPath<DailyQuestTable>(DailyQuestsPath));
        var dailyLogin = go.AddComponent<DailyLoginManager>();
        Wire(dailyLogin, "_save", file, "_coins", coins, "_equipment", equipment,
            "_table", AssetDatabase.LoadAssetAtPath<DailyLoginTable>(DailyLoginPath));
        var afk = go.AddComponent<AfkManager>();
        Wire(afk, "_database", db, "_save", file, "_coins", coins, "_account", account, "_chapters", chapters,
            "_equipment", equipment);
        var tower = go.AddComponent<TowerManager>();
        Wire(tower, "_database", db, "_save", file, "_chapters", chapters);
        var ui = go.AddComponent<UIManager>();
        Wire(ui, "_save", file, "_coins", coins, "_account", account, "_talents", talents, "_chapters", chapters,
            "_chests", chests, "_quests", quests, "_collection", collection, "_equipment", equipment,
            "_dailyLogin", dailyLogin, "_afk", afk, "_tower", tower);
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
