using System.Collections.Generic;
using UnityEngine;

// Dropped items on the floor and the tongue reaching for them, in the floor list's order, above the fire pools
// and under every foe (demo: drawFloorLootFP), then the win's Equipment items as the last wave ends. The items are
// prefabs pooled by LootManager (FloorLoot + LootView); the tongues are this layer's own views.
public class LootLayer : MonoBehaviour
{
    [SerializeField] private TongueView _tonguePrefab;
    [SerializeField] private int _tonguePrewarm;

    private ViewSlots<TongueView> _tongues;
    private FieldIcons _icons;
    private EquipmentManager _equipment;
    // The Equipment items' pictures by config id, as the module hands them over (EquipmentService.LoadIcon).
    private readonly Dictionary<string, Sprite> _gearIcons = new Dictionary<string, Sprite>(8);

    public void Init(FieldIcons icons, EquipmentManager equipment)
    {
        _icons = icons;
        _equipment = equipment;
        _tongues = new ViewSlots<TongueView>(_tonguePrefab, transform, _tonguePrewarm);
    }

    // first: the floor band's first slot left free by the fire pools. shelved: the first floor items, shown on the
    // belly's shelf instead between waves (ShelfView), are hidden here, as is one held by a finger.
    public void Tick(in FieldFrame f, IReadOnlyList<FloorLoot> floor, IReadOnlyList<FloorLoot> gear, int first, int shelved)
    {
        int reaching = 0;
        for (int i = 0; i < floor.Count; i++) if (floor[i].State == FloorState.Tongue) reaching++;
        _tongues.Resize(reaching);
        int band = SortingBand.Field - SortingBand.FloorFx - first;
        int tongue = 0;
        for (int i = 0; i < floor.Count; i++)
        {
            var fl = floor[i];
            if (fl.State == FloorState.Tongue)
            {
                var t = _tongues[tongue++];
                t.Show(f, fl);
                t.SetOrder(FieldSpace.Order(SortingBand.FloorFx + first, 2 * i, band));
            }
            var v = fl.View;
            if (i < shelved || fl.State == FloorState.Held) { v.Hide(); continue; }
            v.Show(f, fl, _icons);
            v.SetOrder(FieldSpace.Order(SortingBand.FloorFx + first, 2 * i + 1, band));
        }
        for (int i = 0; i < gear.Count; i++)
        {
            var g = gear[i];
            var v = g.View;
            string id = g.Gear.Id;
            if (_equipment == null || !_equipment.Look(id, out var rarity, out int stars))
            {
                v.Hide();
                continue;
            }
            v.ShowGear(f, g, i, GearIcon(id), rarity, stars);
            v.SetOrder(FieldSpace.Order(SortingBand.FloorFx + first, 2 * (floor.Count + i) + 1, band));
        }
    }

    private Sprite GearIcon(string id)
    {
        if (_gearIcons.TryGetValue(id, out var icon)) return icon;
        _gearIcons[id] = null;
        _equipment.Service.LoadIcon(id, s => _gearIcons[id] = s);
        return _gearIcons[id];
    }
}
