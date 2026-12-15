using System.Collections.Generic;
using UnityEngine;

// Every adventurer type's field art, by enemy id. Built by Tools > Mimic > Field from Art/Enemies and the
// demo's config (glow colours, body forms); tune here.
[CreateAssetMenu(menuName = "Mimic/Field/Foe Art", fileName = "FoeArt")]
public class FoeArtTable : ScriptableObject
{
    [SerializeField] private List<FoeArt> _foes = new List<FoeArt>();

    private Dictionary<string, FoeArt> _map;

    public FoeArt Get(string id)
    {
        if (_map == null)
        {
            _map = new Dictionary<string, FoeArt>(_foes.Count);
            foreach (var f in _foes) _map[f.Id] = f;
        }
        if (_map.TryGetValue(id, out var art)) return art;
        Debug.LogWarning("[Field] no foe art for " + id);
        return _foes[0];
    }

#if UNITY_EDITOR
    public void Fill(List<FoeArt> foes)
    {
        _foes = foes;
        _map = null;
    }
#endif
}
