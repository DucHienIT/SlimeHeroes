using System.Collections.Generic;
using UnityEngine;

// The daily quests (docs/Mimic/ui.md, "Daily quests"): the pool a UTC day draws from (one per counter, one per slot),
// and the chests of the day's point track, lowest first. Tuned here; not in config.json.
[CreateAssetMenu(menuName = "Mimic/Daily Quest Table", fileName = "DailyQuests")]
public class DailyQuestTable : ScriptableObject
{
    // One entry per quest of a day: the Points of the quest drawn for that slot, so every day adds up to the same total.
    [SerializeField] private List<int> _slots = new List<int>();
    [SerializeField] private List<DailyQuestDef> _quests = new List<DailyQuestDef>();
    [SerializeField] private List<DailyChestDef> _chests = new List<DailyChestDef>();

    public List<int> Slots => _slots;
    public int PerDay => _slots.Count;
    public List<DailyQuestDef> Quests => _quests;
    public List<DailyChestDef> Chests => _chests;
    // The track's end: the last chest's points.
    public int MaxPoints => _chests.Count > 0 ? _chests[_chests.Count - 1].Points : 0;

    public DailyQuestDef Find(string id)
    {
        for (int i = 0; i < _quests.Count; i++)
            if (_quests[i].Id == id) return _quests[i];
        return null;
    }
}
