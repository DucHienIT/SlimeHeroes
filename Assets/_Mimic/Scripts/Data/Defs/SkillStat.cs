// What a skill of the skill tree raises in a run (SkillBonus). The thirteen talents the game had until 2026-12-15, the
// same numbers (TalentTableAsset then), now raised node by node on the skill tree.
public enum SkillStat
{
    // Shares (0.03 = +3%).
    Damage,
    Haste,
    Defense,
    Coins,
    CritChance,
    CritDamage,
    Dodge,
    Lifesteal,
    ExtraStar,
    // Points and counts.
    Health,
    BellyCells,
    // Retired with the loot tray (2026-12-15): no skill gives it; kept so the values after it keep their numbers.
    TrayColumns,
    StartItems,
}
