// A number of an item that the Designer can type per star (ItemDef.PerStar); without a row it follows its formula
// (ItemDef.Formula). Saved by value in Items.asset: add new ones at the end.
public enum ItemStat
{
    Cd,
    Dmg,
    Range,
    Radius,
    Splash,
    Width,
    Jumps,
    Amount,
    SlowPct,
    SlowDur,
    Stun,
    BurnDps,
    BurnDur,
    Shred,
    Buff,
    Armor,
    Spit,
    SpitR,
    Booby,
    // Coins made after each wave cleared (ItemDef.Coins).
    Coins,
    PoisonDps,
    PoisonDur,
    Shock,
    // Burn a melee attacker takes (ItemDef.Scorch, the Lava Shell).
    Scorch,
}
