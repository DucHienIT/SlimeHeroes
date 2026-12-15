using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Mimic/Item Table", fileName = "ItemTableAsset")]
public class ItemTableAsset : ScriptableObject
{
    [SerializeField] private List<ItemDef> _items = new List<ItemDef>();

    public List<ItemDef> Items => _items;
}
