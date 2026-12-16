using System;

// An item's type: its role, as in a fantasy party (the item set of 2026-12-15, the user's calls: familiar fantasy gear in
// six roles, in place of the old Melee / Ranged / Magic / Defense / Boost / Explosion / Heal / Holy / Resource tags).
// Every item has exactly one; it picks the colour it is drawn in (MimicPalette.ItemType, the belly block) and which
// touching items resonate with it (Bag.Recompute: an item of the same role next to it). A Healer's hits are holy, a
// Treasure passive grows with Super Boost. The status an item leaves (burn, chill, ...) is its act's own on-hit.
// Flags, so a passive can still be limited to several roles (PassiveDef.ToTag). Serialized as int in assets
// (Items.asset: Tags, Passive.ToTag): append only, or remap those ints.
[Flags]
public enum ItemTags { None = 0, Warrior = 1, Ranger = 2, Mage = 4, Guardian = 8, Healer = 16, Treasure = 32 }
