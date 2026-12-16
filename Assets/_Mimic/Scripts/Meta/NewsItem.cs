using System;

// One "you unlocked X" reveal waiting to be shown on the menu: a chapter's Nightmare. (Feature news, the Quests', the AFK
// rewards' and the Modes', went with those features on 2026-12-15: an older save's are dropped unshown, MenuScreen.Kept.)
[Serializable]
public class NewsItem
{
    public NewsKind Kind;
    // Hard: the chapter id. Feature, Chapter: only in older saves (dropped unshown).
    public string Id;
}
