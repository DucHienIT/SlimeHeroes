using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Mimic/Mutation Table", fileName = "MutationTableAsset")]
public class MutationTableAsset : ScriptableObject
{
    [SerializeField] private List<MutationDef> _mutations = new List<MutationDef>();

    public List<MutationDef> Mutations => _mutations;
}
