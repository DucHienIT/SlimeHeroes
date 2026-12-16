using UnityEngine;

// A fire pool on the floor: a component on the zone prefab, next to the ZoneView that draws it. Pooled by
// BattleManager.
public class Zone : MonoBehaviour
{
    [SerializeField] private ZoneView _view;

    public float X;
    public float Y;
    public float R;
    public float Dps;
    public float T;
    public float Max;
    // The belly item whose fire pool it is: its burning is counted on it (ItemInstance.Dealt). Null: none.
    [System.NonSerialized] public ItemInstance By;

    public ZoneView View => _view;
}
