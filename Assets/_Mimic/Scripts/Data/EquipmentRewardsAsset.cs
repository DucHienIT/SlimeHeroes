using System.Collections.Generic;
using Imba.Equipment;
using UnityEngine;

// Where Equipment items come from (ButtonClash's sources, docs/Mimic/REWARD_SOURCES.md): a won run drops a few items,
// the first win of a chapter and mode adds one, and the first perfect win of it (no HP lost on the last wave) adds a
// better one. A lost run pays coins only, as it always did. Each item is uniform among the config rows of its rarity,
// any slot. A win also drops blueprints, the items' upgrade material.
[CreateAssetMenu(menuName = "Mimic/Equipment Rewards", fileName = "EquipmentRewards")]
public class EquipmentRewardsAsset : ScriptableObject
{
    // A win's item count: the weight of 1 item, of 2 items, ...
    [SerializeField] private List<float> _winCountWeights;
    // Each of those items' rarity: weights by rarity, Common first.
    [SerializeField] private List<float> _winRarityWeights;
    [SerializeField] private TypeRarity _firstWinRarity;
    [SerializeField] private TypeRarity _perfectWinRarity;
    // A win's blueprints at a chapter reward multiplier of 1 (x the chapter's and Nightmare's, rounded), each of a
    // slot type at random (2026-12-04, temporary numbers).
    [SerializeField] private float _winBlueprints;

    public List<float> WinCountWeights => _winCountWeights;
    public List<float> WinRarityWeights => _winRarityWeights;
    public TypeRarity FirstWinRarity => _firstWinRarity;
    public TypeRarity PerfectWinRarity => _perfectWinRarity;
    public float WinBlueprints => _winBlueprints;
}
