using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Mimic/Quest Table", fileName = "QuestTableAsset")]
public class QuestTableAsset : ScriptableObject
{
    [SerializeField] private List<QuestDef> _quests = new List<QuestDef>();

    public List<QuestDef> Quests => _quests;
}
