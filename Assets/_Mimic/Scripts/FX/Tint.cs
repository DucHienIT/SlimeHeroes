// A colour role the sim asks for; the view maps each to an authored colour (no colour in the sim).
// Append only: the view palette is indexed by this.
public enum Tint
{
    Plain, ArmorPierce, HitSpark, HitSparkPierce, Execute, Burn, Hurt, ReviveBurst, ReviveText,
    EnemyBody, Gold, Toxic, FireBlast, SpitBlast, SpitBurst, EnemyHeal, MimicHeal, Block, Lifesteal,
    ZoneFire, Burp, Lightning, Lost, SpellBroken, Surface, Dirt, Enrage, Volley, HealBeam, Tele, Coins,
    Muted, Jammed,
    // The item set of 2026-12-15: poison and shock numbers, a frozen foe.
    Poison, Shock, Freeze,
    // An item's damage number (2026-12-16, the user's call): the colour of the item's type, through the event's item
    // (MimicPalette.ItemTypeText), like EnemyBody through its foe.
    ItemType,
}
