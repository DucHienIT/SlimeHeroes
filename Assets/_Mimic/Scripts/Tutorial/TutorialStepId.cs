// The first-run guide's steps, in the order they are passed (docs/Tutorial.png, 2026-11-13). The values are the save:
// a step is stored as its number (MetaSave.Tutorial = steps passed), and its place in the order is its number. A step
// added at the end takes the next number; one put inside the ladder (LootTray, 2026-11-20) moves the ones after it up,
// one taken out (SelectEquipment + EquipItem became AutoEquip, 2026-12-03; the Equipment and Talents lessons went,
// 2026-12-15) moves them down, each with a new TutorialProgress.Version and a Migrate rule that moves old saves the
// same way.
public enum TutorialStepId
{
    None = 0,
    // The run's first prep: the hand drags the start kit waiting on the shelf into the belly, one item after another.
    DragItem = 1,
    // The kit is in: the loot tray lit with what it was for (2026-11-20). Passed at once since the tray went (2026-12-15);
    // kept for the save's numbers.
    LootTray = 2,
    // The hand on FIGHT; passed when the wave starts.
    StartFight = 3,
    // The first reward draft (its cards come from the guide's script): pick one.
    RoguelikeSkill = 4,
    // The prep after wave 1: the hand drags a twin off the shelf onto its belly twin; passed on the first merge.
    MergeItem = 5,
    // From there, the hand walks every twin pair together (FIGHT waits), and after wave 2 a gift box is tapped open
    // into a copy of the best kept item on the shelf for one last merge; passed when that merge is made.
    MergeMaxItem = 6,
    // The next fight: it froze and the hand threw a weapon at an enemy. Passed as its fight comes since nothing is touched
    // in a fight (2026-12-15); kept for the save's numbers.
    ThrowItem = 7,
    // Play the first run out (no hand, not reported): passed when it ends, won, lost or left for the menu.
    FinishRun = 8,
    // Back on the menu: nothing until the player is on the Play tab, then the hand on PLAY; passed when the next run
    // starts. (Until 2026-12-15 two Equipment steps came first, EquipmentMenu 9 and AutoEquip 10.)
    NextMatch = 9,
    // Play that run out (no hand, not reported).
    FinishSecondRun = 10,
    // On the menu: the Encyclopedia tab, shut until then, is revealed; passed as its icon lands. The last step. (Until
    // 2026-12-15 the reveal came with the Talents lesson, TalentMenu 13 and TalentLearn 14.)
    EncyclopediaMenu = 11,
}
