// What a rune adds to every run it is slotted for (RuneBonus). Each kind of rune raises one of these.
public enum RuneStat
{
    // Items deal more damage (ItemFiring.OwnDamage).
    Damage,
    // More max HP (RunManager.Setup).
    Health,
    // Every item hit's crit chance (RunManager.CritChance).
    CritChance,
    // What a crit adds to the hit (RunManager.CritMul).
    CritDamage,
    // Items charge faster (ItemFiring).
    Haste,
    // Less damage taken (DamageSystem.HurtMimic).
    Armor,
    // More coins from the run's waves and win (RunManager.Boost).
    Coins,
    // (Xp, the Wisdom rune's, went with the account level on 2026-12-16.)
}
