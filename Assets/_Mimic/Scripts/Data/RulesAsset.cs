using UnityEngine;

// Every balance number that is not a per-content table: layout, the Mimic, stars, scaling, loot, economy.
[CreateAssetMenu(menuName = "Mimic/Rules", fileName = "Rules")]
public class RulesAsset : ScriptableObject
{
    [SerializeField] private Rules _rules = new Rules();

    public Rules Rules => _rules;
}
