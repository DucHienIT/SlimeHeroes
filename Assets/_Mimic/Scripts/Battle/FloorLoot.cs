using System;
using UnityEngine;

// A dropped item waiting for the tongue (demo: an entry of G.floor): a component on the loot prefab, next to the
// LootView that draws it. Pooled by LootManager.
public class FloorLoot : MonoBehaviour
{
    [SerializeField] private LootView _view;

    [NonSerialized] public ItemInstance Item;
    // Or, with no Item: one of the win's Equipment items, out on the field as the last wave ends (LootManager.DropGear).
    // X, Y: its place; Sx, Sy: where it is thrown from; Age: since then.
    [NonSerialized] public EquipmentGain Gear;
    public float X;
    public float Y;
    public float Age;
    public FloorState State;
    // Progress of the current tongue / fly leg, 0..1.
    public float P;
    public float Bounce;
    public float Sx;
    public float Sy;
    // Where it lies in the shelf's pile between waves (BellyLayout.LayShelf tosses it).
    [NonSerialized] public ShelfPlace Shelf;
    // Its centre as the shelf last laid it (BellyLayout.LayShelf; screen px): where its coins fly from when it is sold.
    [NonSerialized] public float ShelfX;
    [NonSerialized] public float ShelfY;
    // The player's own item: a belly or tray item a finger put down on the shelf (LootManager.Shelve). Taking it again is
    // no pick-up of loot (RunStats.Eaten, the daily quest's counter).
    [NonSerialized] public bool Own;

    public LootView View => _view;
}
