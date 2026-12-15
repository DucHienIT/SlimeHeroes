public enum FxKind
{
    Burst, Chomp, Slash, Blast, Bolt, Beam, Sparkle, StoneBurst, Grow, Evolve, MergeFx, Burp,
    Float, Toast, Speech, Banner, Sound, BossSpawned, BossDown,
    // A shelf item sold at the FIGHT press: X, Y where it lay (a screen point), Value its coins (HudCoinFly).
    Sold,
    // A belly item that landed (a drop, a swap), or a booster a merge raised (Code 1): BoostView flies its boosts.
    Boost,
    // Tray columns that opened (the Second Stomach mutation): their cells, in tray coordinates (CellStart / CellCount). TrayView unlocks them.
    TrayOpen,
    // A hex whose caster died before it landed: its belly cells (CellStart / CellCount). BellyFxView flashes them out.
    HexBroken,
    // A belly item a foe took (a thief, a boss's rob): Item, X / Y its grid place (Gx, Gy) before it was taken, and the
    // cells it left (CellStart / CellCount). BellyFxView flashes the cells, BellyView flies it up to the foe's hand.
    Stolen,
    // A belly item's coins after a wave (a Resource item, RunManager.PayResources): Item, X / Y its picture's centre in
    // belly cells, Value its coins. HudCoinFly flies them up from there.
    Paid,
}
