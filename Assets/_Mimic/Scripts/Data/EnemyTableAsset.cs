using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Mimic/Enemy Table", fileName = "EnemyTableAsset")]
public class EnemyTableAsset : ScriptableObject
{
    [SerializeField] private List<EnemyDef> _enemies = new List<EnemyDef>();

    public List<EnemyDef> Enemies => _enemies;
}
