using System;

// The GD's item types (the tag sheet, 2026-11-06), in the sheet's order: the info card shows them as tags, and the
// first one is the item's type colour (MimicPalette.ItemType). The demo's beast and blade are both Melee, guard is
// Defense, gold Boost, boom Explosion. Boost (the sheet's Resource until 2026-11-09, the user's call: the War Crown and
// the Golden Pocket Watch boost every item next to them, they are no resource) keeps its bit. Resource is the items that
// make coins after each wave (the Coin Pouch, the GD's sheet 2026-11-19; ItemDef.Coins).
// Serialized as int in assets (Items.asset: Tags, Passive.ToTag): append only, or remap those ints.
[Flags]
public enum ItemTags { None = 0, Melee = 1, Ranged = 2, Magic = 4, Defense = 8, Boost = 16, Explosion = 32, Heal = 64, Holy = 128, Resource = 256 }
