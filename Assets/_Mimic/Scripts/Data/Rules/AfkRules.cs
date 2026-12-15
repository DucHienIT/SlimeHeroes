using System;

// AFK rewards (the user's call, 2026-12-01, after the pack's PopupDimmed_Offline; AfkManager): coins, XP, Equipment
// items and blueprints pile up from the last claim, up to CapMinutes. Coins and XP scale with the furthest open chapter's reward
// multiplier (Normal). Not the demo's.
[Serializable]
public class AfkRules
{
    // 1-based: the feature opens once this chapter is won on Normal (its clock starts then; the unlock table, 2026-12-04:
    // 3). 0 = from the start. Until then FromChapter, "opens once chapter N is open" (2).
    public int AfterChapter;
    // The most time that piles up: 720 = 12 h.
    public int CapMinutes;
    // At a chapter reward multiplier of 1.
    public float CoinsPerHour;
    public float XpPerHour;
    // One Equipment item for every this many minutes (its rarity by the win drop's weights).
    public int ItemMinutes;
    // One blueprint (of a slot type at random) for every this many minutes; 0 = none (2026-12-04).
    public int BlueprintMinutes;
    // Claim takes from here (the Play page's button shows its "!" too); less, the Claim is grey.
    public int ReadyMinutes;
    // The menu opens the popup by itself after this much, once an app launch.
    public int GreetMinutes;
    // Quick Patrol (the user's Figma, 2026-12-14): a rewarded ad pays this many minutes of the pile at once (coins, XP,
    // items and blueprints rolled fresh; the pile itself goes on), up to QuickPerDay times a UTC day.
    public int QuickMinutes;
    public int QuickPerDay;
}
