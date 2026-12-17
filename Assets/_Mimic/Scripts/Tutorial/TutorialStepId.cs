// The first-run guide's steps, in the order they are passed. The values are the save: a step is stored as its number
// (MetaSave.Tutorial = steps passed), and its place in the order is its number. A step added at the end takes the next
// number; a ladder changed inside (2026-12-16: the guided run's lessons rewritten to teach the basics only, by the
// guide's speaker in a dialog box) takes a new TutorialProgress.Version and a Migrate rule that moves old saves.
public enum TutorialStepId
{
    None = 0,
    // The run's first prep: the speaker says hello (a talk: tap on through its lines).
    Welcome = 1,
    // The hand drags the start kit waiting on the shelf into the belly, one item after another.
    DragItem = 2,
    // The hand on FIGHT; passed when the wave starts.
    StartFight = 3,
    // The first reward draft (its cards come from the guide's script): pick one.
    PickPower = 4,
    // The prep after wave 1: the shelf lit, the loot the enemies dropped on it (a talk).
    Loot = 5,
    // Then the hand drags a twin off the shelf onto its belly twin; passed on the first merge.
    MergeItem = 6,
    // Then a talk: a tap turns an item, what is left on the shelf is sold at FIGHT. The rest of the run is the player's.
    Shelf = 7,
    // Play the first run out (no hand): passed when it ends, won, lost or left for the menu.
    FinishRun = 8,
    // Back on the menu: nothing until the player is on the Play tab, then the hand on PLAY; passed when the next run
    // starts.
    NextMatch = 9,
    // Play that run out (no hand).
    FinishSecondRun = 10,
    // On the menu: the Encyclopedia tab, shut until then, is revealed; passed as its icon lands. The last step.
    EncyclopediaMenu = 11,
}
