using System.Collections.Generic;

// Dropped items on the floor, in the floor list's order, above the fire pools and under every foe (demo:
// drawFloorLootFP). The items are prefabs pooled by LootManager (FloorLoot + LootView). The Mimic's tongue that
// reached for them went with the Mimic (2026-12-15); loot waits for the wave's end and the finger since 2026-12-14.
public class LootLayer : UnityEngine.MonoBehaviour
{
    private FieldIcons _icons;

    public void Init(FieldIcons icons) => _icons = icons;

    // first: the floor band's first slot left free by the fire pools. shelved: the first floor items, shown on the
    // belly's shelf instead between waves (ShelfView), are hidden here, as is one held by a finger.
    public void Tick(in FieldFrame f, IReadOnlyList<FloorLoot> floor, int first, int shelved)
    {
        int band = SortingBand.Field - SortingBand.FloorFx - first;
        for (int i = 0; i < floor.Count; i++)
        {
            var fl = floor[i];
            var v = fl.View;
            if (i < shelved || fl.State == FloorState.Held) { v.Hide(); continue; }
            v.Show(f, fl, _icons);
            v.SetOrder(FieldSpace.Order(SortingBand.FloorFx + first, i, band));
        }
    }
}
