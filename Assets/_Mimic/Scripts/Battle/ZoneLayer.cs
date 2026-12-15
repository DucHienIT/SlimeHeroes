using System.Collections.Generic;
using UnityEngine;

// Fire pools on the floor, under everything that stands (demo: drawZonesFP, first after the corridor). The pools
// are prefabs pooled by BattleManager (Zone + ZoneView); this only orders and draws them.
public class ZoneLayer : MonoBehaviour
{
    // Sorting slots inside the floor band; floor loot sorts above them.
    [SerializeField] private int _band;

    public int Band => _band;

    public void Tick(in FieldFrame f, IReadOnlyList<Zone> zones)
    {
        for (int i = 0; i < zones.Count; i++)
        {
            var z = zones[i];
            z.View.Show(f, z);
            z.View.SetOrder(FieldSpace.Order(SortingBand.FloorFx, i, _band));
        }
    }
}
