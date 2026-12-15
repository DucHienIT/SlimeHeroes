using System;
using System.Collections.Generic;

// The one door gameplay asks the first-run guide through. Gameplay never holds a TutorialManager: it asks here, and
// with no manager bound (tests, previews, a scene without UIRoot) every answer is "allowed" and nothing is scripted, so
// nothing is ever gated or rigged by accident.
public static class TutorialRuntime
{
    private static TutorialManager _active;

    internal static void Bind(TutorialManager manager) => _active = manager;

    internal static void Unbind(TutorialManager manager)
    {
        if (_active == manager) _active = null;
    }

    // True while a lesson holds the fight frozen behind the overlay: MimicGameManager stops stepping the run, the
    // belly's touches stay live (a hold is not a pause).
    public static bool IsHolding => _active != null && _active.IsHolding;

    // Whether a finger may take this item up (belly, tray or shelf). While a lesson points at items, only those
    // answer; any other gets the refusal sound.
    public static bool AllowsPick(ItemInstance item) => _active == null || _active.AllowsPick(item);

    // Whether a held item may be let go where BellyGestures found for it (the zone, the belly spot, the twin it merges
    // into, the item it swaps with). While a lesson shows one move, only that drop is taken: any other goes back, with
    // the refusal sound (the user's call, 2026-11-13: the lessons take nothing but what the hand shows).
    public static bool AllowsDrop(ItemInstance item, DropZone zone, int gx, int gy, ItemInstance merge, ItemInstance swap, bool valid) =>
        _active == null || _active.AllowsDrop(item, zone, gx, gy, merge, swap, valid);

    // Whether `item` merging into `into` is on offer (the held item's merge lines): while a lesson walks a merge, only
    // its own pair; while it shows another move, none.
    public static bool AllowsMerge(ItemInstance item, ItemInstance into) => _active == null || _active.AllowsMerge(item, into);

    // Whether a tap may turn an item (or R the held one). Not while a lesson shows a move.
    public static bool AllowsTurn => _active == null || _active.AllowsTurn;

    // Whether a held item may go onto the shelf (the prep's scratch space over the field). Not while a lesson walks
    // an item into the belly or onto its twin: an item put on the shelf would be sold at the next FIGHT.
    public static bool AllowsShelf => _active == null || _active.AllowsShelf;

    // Whether a held item may be thrown in a fight. Not in the guided run before its throw lesson: an item thrown away
    // would break the merges the lessons walk through (docs/Tutorial.png's note).
    public static bool AllowsSpit => _active == null || _active.AllowsSpit;

    // Whether the wave may start (the FIGHT button, the Space key). Not while a prep lesson waits to be taken.
    public static bool AllowsFight => _active == null || _active.AllowsFight;

    // Whether the run's x2 and pause buttons are off (HudTopBar hides them, Esc pauses nothing): in the guided run, chapter
    // 1 until the first run ends (the user's call, 2026-11-13). Leaving the app still pauses the fight.
    public static bool LocksRunButtons => _active != null && _active.LocksRunButtons;

    // Whether the menu's Talents tab is still shut: until the guide's Talents lesson, which opens it with a reveal.
    public static bool TalentsShut => _active != null && _active.TalentsShut;

    // Whether the menu's Equipment tab is still shut: until the guide's Equipment lesson, which opens it with a reveal.
    public static bool EquipmentShut => _active != null && _active.EquipmentShut;

    // Whether the menu's Encyclopedia tab is still shut: it opens with the Talents, its reveal just before theirs.
    public static bool EncyclopediaShut => _active != null && _active.EncyclopediaShut;

    // Whether the menu holds a Nightmare's unlock reveal: until the guide's second run is played. The guided run's win
    // opens chapter 1's, and its reveal would land in the Equipment lesson and put the second run in Nightmare. After
    // the second run it plays first, then the Talents' reveal and lesson.
    public static bool HoldsNightmare => _active != null && _active.HoldsNightmare;

    // The guided run's loot (RunManager wave index `wave`, its foes' drops between them): true with the items in
    // `ids` / `stars` when the guide lays them out, false for a wave that rolls its own.
    public static bool WaveLoot(int wave, List<string> ids, List<int> stars) => _active != null && _active.WaveLoot(wave, ids, stars);

    // Whether the guided run keeps this item off every card and drop it rolls (RunManager.Offered): a Resource item (the
    // Coin Pouch, a basic item since 2026-11-20) never attacks, and the guided run teaches the fight; it stays as it was
    // measured (GuidedRunStaysWinnable). False outside it.
    public static bool KeepsItemOff(RunManager run, ItemDef item) => _active != null && _active.KeepsItemOff(run, item);

    // The guided run's reward draft: true with its mutation cards in `mutations` (the item cards after them are new
    // items, one star) when the guide lays it out, false for a draft that rolls its own.
    public static bool Draft(List<string> mutations) => _active != null && _active.Draft(mutations);

    // The guided run's foes this wave (`run.Wave`): HP and damage times `hp` / `dmg`, spawn times times `pace`. False, all
    // 1, outside the guided run or for a wave it leaves as it is.
    public static bool WaveTuning(RunManager run, out float hp, out float dmg, out float pace)
    {
        if (_active != null) return _active.Tuning(run, out hp, out dmg, out pace);
        hp = dmg = pace = 1f;
        return false;
    }

    // The guide's first step showed (analytics' tutorial_begin). Raised once per save.
    public static event Action Began;

    // A step was passed, with its analytics name (MimicAnalytics sends it). Raised on the way out of a step, never on
    // the way in: a step shown but never passed is what the funnel is there to find. A step with no analytics name
    // (FinishRun, FinishSecondRun) is not raised.
    public static event Action<TutorialStepId, string> StepPassed;

    internal static void RaiseBegan() => Began?.Invoke();
    internal static void RaiseStepPassed(TutorialStepId step, string name) => StepPassed?.Invoke(step, name);
}
