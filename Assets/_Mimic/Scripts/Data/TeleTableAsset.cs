using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Mimic/Hex Table", fileName = "TeleTableAsset")]
public class TeleTableAsset : ScriptableObject
{
    [SerializeField] private List<TeleDef> _tele = new List<TeleDef>();

    public List<TeleDef> Tele => _tele;
}
