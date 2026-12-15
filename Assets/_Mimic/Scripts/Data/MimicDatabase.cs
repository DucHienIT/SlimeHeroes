using System.Collections.Generic;
using UnityEngine;

// The content book: every table the sim reads, and the chapter order (the authored chapters, then their loops).
[CreateAssetMenu(menuName = "Mimic/Database", fileName = "MimicDatabase")]
public class MimicDatabase : ScriptableObject
{
    [SerializeField] private RulesAsset _rules;
    [SerializeField] private ItemTableAsset _items;
    [SerializeField] private EnemyTableAsset _enemies;
    [SerializeField] private TeleTableAsset _tele;
    [SerializeField] private MutationTableAsset _mutations;
    [SerializeField] private TalentTableAsset _talents;
    [SerializeField] private QuestTableAsset _quests;
    [SerializeField] private List<ChapterAsset> _chapters = new List<ChapterAsset>();

    // Built once and shared by MimicGame and every meta manager. Rebuilt after an Inspector edit, and on
    // every domain reload (the cache is not serialized).
    [System.NonSerialized] private GameData _data;

    public GameData Data => _data ?? (_data = Build());

    private void OnValidate() => _data = null;

    // The game reads the assets' own objects (but for the chapters it cuts or loops: copies sharing the waves);
    // nothing writes to its data.
    public GameData Build()
    {
        var data = new GameData
        {
            Rules = _rules.Rules,
            Items = _items.Items,
            Enemies = _enemies.Enemies,
            Tele = _tele.Tele,
            Mutations = _mutations.Mutations,
            Talents = _talents.Talents,
            TalentPath = _talents.DrawPath,
            Quests = _quests.Quests,
            Chapters = new List<ChapterDef>(_chapters.Count),
        };
        foreach (var c in _chapters) data.Chapters.Add(FirstRound(c.Chapter));
        data.AuthoredCount = _chapters.Count;
        AddLoops(data);
        data.Index();
        return data;
    }

    // An authored chapter as played the first time: its own object, or a copy cut to its FirstWaves that keeps the
    // whole one for Nightmare (ChapterDef.Played).
    private static ChapterDef FirstRound(ChapterDef ch)
    {
        if (ch.FirstWaves <= 0 || ch.FirstWaves >= ch.Waves.Count) return ch;
        var first = ch.Copy();
        first.Waves = ch.Waves.GetRange(0, ch.FirstWaves);
        first.Uncut = ch;
        return first;
    }

    // Rules.Loop: every authored chapter again, Count times, with all its waves, foes and pay up by the loop's
    // multipliers (compounding), each opened by clearing UnlockWave waves of the chapter before it.
    private void AddLoops(GameData data)
    {
        var loop = data.Rules.Loop;
        if (loop == null || _chapters.Count == 0) return;
        for (int k = 1; k <= loop.Count; k++)
            foreach (var asset in _chapters)
            {
                var src = asset.Chapter;
                var c = src.Copy();
                c.Loop = k;
                c.Source = src.Id;
                // A loop is a late chapter: the rules' start kit, whatever the chapter it replays starts with.
                c.OwnKit = false;
                c.Id = src.Id + "_" + (k + 1);
                c.Name = src.Name + " " + Roman(k + 1);
                c.HpMul = src.HpMul * Mathf.Pow(loop.Hp, k);
                c.DmgMul = src.DmgMul * Mathf.Pow(loop.Dmg, k);
                c.Reward = src.Reward * Mathf.Pow(loop.Reward, k);
                c.UnlockChapter = data.Chapters[data.Chapters.Count - 1].Id;
                c.UnlockWave = loop.UnlockWave;
                c.FirstWaves = 0;
                data.Chapters.Add(c);
            }
    }

    // 2 -> "II": a loop chapter's name ends with its round.
    public static string Roman(int n)
    {
        var s = new System.Text.StringBuilder();
        string[] sym = { "X", "IX", "V", "IV", "I" };
        int[] val = { 10, 9, 5, 4, 1 };
        for (int i = 0; i < val.Length; i++)
            while (n >= val[i]) { s.Append(sym[i]); n -= val[i]; }
        return s.ToString();
    }
}
