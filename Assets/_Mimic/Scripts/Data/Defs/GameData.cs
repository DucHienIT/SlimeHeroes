using System;
using System.Collections.Generic;

// Everything the sim reads. Built from the ScriptableObjects in the game, from config.json in tools.
// Call Index() once after filling it.
[Serializable]
public class GameData
{
    public Rules Rules = new Rules();
    public List<ItemDef> Items = new List<ItemDef>();
    public List<EnemyDef> Enemies = new List<EnemyDef>();
    // In play order: the authored chapters (their first round), then their loops (MimicDatabase, Rules.Loop).
    public List<ChapterDef> Chapters = new List<ChapterDef>();
    public List<TeleDef> Tele = new List<TeleDef>();
    public List<MutationDef> Mutations = new List<MutationDef>();
    public List<TalentDef> Talents = new List<TalentDef>();
    // The order talent cards are drawn in (the Talents page): one talent id per step, each talent
    // exactly Max times. Step k raises that talent to its count of appearances up to k.
    public List<string> TalentPath = new List<string>();
    public List<QuestDef> Quests = new List<QuestDef>();

    // The authored chapters at the head of Chapters (0 = all of them: data that has no loops). The Encyclopedia
    // lists only these.
    [NonSerialized] public int AuthoredCount;

    public int Authored => AuthoredCount > 0 ? Math.Min(AuthoredCount, Chapters.Count) : Chapters.Count;

    [NonSerialized] private Dictionary<string, ItemDef> _items;
    [NonSerialized] private Dictionary<string, EnemyDef> _enemies;
    [NonSerialized] private Dictionary<string, TeleDef> _tele;

    public void Index()
    {
        _items = new Dictionary<string, ItemDef>(Items.Count);
        foreach (var d in Items) _items[d.Id] = d;
        _enemies = new Dictionary<string, EnemyDef>(Enemies.Count);
        foreach (var d in Enemies) _enemies[d.Id] = d;
        _tele = new Dictionary<string, TeleDef>(Tele.Count);
        foreach (var d in Tele) _tele[d.Id] = d;
    }

    public ItemDef Item(string id) => _items[id];
    public EnemyDef Enemy(string id) => _enemies[id];
    public bool HasItem(string id) => id != null && _items.ContainsKey(id);
    public TeleDef TeleOf(string id) => _tele.TryGetValue(id, out var t) ? t : _tele["hex"];

    public int ChapterIndex(string id)
    {
        for (int i = 0; i < Chapters.Count; i++) if (Chapters[i].Id == id) return i;
        return 0;
    }

    public int MutationIndex(string id)
    {
        for (int i = 0; i < Mutations.Count; i++) if (Mutations[i].Id == id) return i;
        return -1;
    }

    public int TalentIndex(string id)
    {
        for (int i = 0; i < Talents.Count; i++) if (Talents[i].Id == id) return i;
        return -1;
    }
}
