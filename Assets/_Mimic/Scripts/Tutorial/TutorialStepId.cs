// The first-run guide's steps, in the order they are passed (docs/Tutorial.png, 2026-11-13). The values are the save:
// a step is stored as its number (MetaSave.Tutorial = steps passed), and its place in the order is its number. A step
// added at the end takes the next number; one put inside the ladder (LootTray, 2026-11-20) moves the ones after it up,
// one taken out (SelectEquipment + EquipItem became AutoEquip, 2026-12-03) moves them down, each with a new
// TutorialProgress.Version and a Migrate rule that moves old saves the same way.
public enum TutorialStepId
{
    None = 0,
    // The run's first prep: the hand drags the start kit waiting in the tray into the belly, one item after another.
    DragItem = 1,
    // The kit is in: the loot tray it came from is lit with what it is for (the tester's feedback, 2026-11-20: the belly
    // and the loot tray read as one). No hand; passed on a tap once it has been read, or by itself.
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
    // The next fight: it freezes, a weapon is put into the tray and the hand throws it at an enemy.
    ThrowItem = 7,
    // Play the first run out (no hand, not reported): passed when it ends, won, lost or left for the menu.
    FinishRun = 8,
    // Back on the menu: the hand on the Equipment tab.
    EquipmentMenu = 9,
    // The hand on the Equipment page's Auto Equip; passed once the gear bag has nothing better to put on (pressed).
    // Until 2026-12-03 two steps: a gear card (SelectEquipment), then its popup's Equip (EquipItem).
    AutoEquip = 10,
    // Nothing until the player is back on the Play tab on their own (more gear may be looked at first), then the hand
    // on PLAY; passed when the next run starts.
    NextMatch = 11,
    // Play that run out (no hand, not reported).
    FinishSecondRun = 12,
    // On the menu: the Talents tab, shut until then, is revealed and the hand is on it.
    TalentMenu = 13,
    // On the Talents page: the hand on DRAW, passed when a talent is drawn. The last step.
    TalentLearn = 14,
}
