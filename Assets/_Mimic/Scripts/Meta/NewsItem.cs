using System;

// One "you unlocked X" reveal waiting to be shown on the menu: a new feature (a tab, or the Play tab's Modes button), or a chapter's Nightmare.
[Serializable]
public class NewsItem
{
    public NewsKind Kind;
    // Feature: "foe" | "quest" (the tab) | ModesId. Hard: the chapter id. Chapter: a chapter id, only in older saves (dropped unshown).
    public string Id;
    // The Modes button's news (2026-12-14, the user's call: the unlock reveal, once the Modes appear): RunManager.GameOver queues it
    // with the win that opens them, MenuScreen plays it on the Play tab.
    public const string ModesId = "modes";
}
