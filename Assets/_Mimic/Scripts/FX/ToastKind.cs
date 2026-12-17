public enum ToastKind
{
    RunStart, RunResumed, WaveStart, LevelUp, ChapterUnlocked, BossRises, BossEnraged, ItemLost,
    SkillMessage, Reinforcements, ThiefTookBomb, Stolen, Robbed,
    BossAppears, BossDefeated,
    // The run's first FIGHT press with loot still on the shelf, which is sold when the wave starts (RunManager.WarnShelf).
    ShelfSold,
}
