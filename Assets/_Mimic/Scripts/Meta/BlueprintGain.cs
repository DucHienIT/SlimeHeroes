using System;
using Imba.Equipment;

// Blueprints of one slot's type a reward gave or holds (a won run's RunEarnings.Blueprints, the AFK pile, a Daily Login
// day): the upgrade material of the Equipment items of that slot (2026-12-04). EquipmentManager.RollBlueprints makes
// them, one stack per type, in slot order.
[Serializable]
public class BlueprintGain
{
    public TypeEquipment Type;
    public int Count;
}
