using System;
using System.Collections.Generic;

// Everything that survives between runs (demo: Meta.p).
[Serializable]
public class MetaSave
{
    public int Xp;
    public int Lv = 1;
    public int Coins;
    public Dictionary<string, int> Talents = new Dictionary<string, int>();
    public HashSet<string> Chests = new HashSet<string>();
    // The demo's lifetime quests claimed. Nothing reads it since the daily quests replaced them (2026-12-01).
    public HashSet<string> Claimed = new HashSet<string>();
    // Daily quests (QuestManager): the UTC day they were drawn for (QuestManager.DayOf, 0 = never), their ids in pool
    // order, the counters as they were drawn (progress = counter - this), the ids claimed and the track's chests opened
    // (by index). A new day draws again and forgets the rest.
    public int DailyDay;
    public List<string> Daily = new List<string>();
    public Dictionary<string, int> DailyBase = new Dictionary<string, int>();
    public HashSet<string> DailyClaimed = new HashSet<string>();
    public HashSet<int> DailyChests = new HashSet<int>();
    // Bestiary: foe id -> kills. Present = seen.
    public Dictionary<string, int> Foes = new Dictionary<string, int>();
    // Collection: item id -> best star ever owned.
    public Dictionary<string, int> Items = new Dictionary<string, int>();
    // Encyclopedia rewards: item id -> stars whose coins were collected (up to Items[id]).
    public Dictionary<string, int> ItemsPaid = new Dictionary<string, int>();
    // Encyclopedia rewards: foes whose coins were collected (a foe in Foes and not here has coins waiting).
    public HashSet<string> FoesPaid = new HashSet<string>();
    // Lifetime counters: kills, merges, evolves, spits, eaten, bosses, waves, runs, hardWins, win:<chapter>.
    public Dictionary<string, int> Stats = new Dictionary<string, int>();
    // (The "NEW" marks, Fresh, went on 2026-12-10, when foes began to pay coins too: a foe's red "!" is its coins
    // waiting, as an item's is. An older save's marks are skipped as it loads.)
    public List<NewsItem> News = new List<NewsItem>();
    // The first-run guide (TutorialProgress): ladder steps passed (TutorialStepId values), the ladder those numbers
    // belong to (0: the first one, retired; TutorialProgress.Migrate), and what happened once inside a step ("begin",
    // "talents", "gift").
    public int Tutorial;
    public int TutorialVersion;
    public HashSet<string> TutorialSeen = new HashSet<string>();
    // The Equipment module's bag and slots: its save key -> its JSON (EquipmentManager).
    public Dictionary<string, string> Equipment = new Dictionary<string, string>();
    // Chapter modes (ChapterManager.ModeKey) whose first perfect win already gave its Equipment item.
    public HashSet<string> EquipmentPerfect = new HashSet<string>();
    // Items whose chapter gift was introduced ("NEW ITEM!", HudNewItem): once each, later gifts of it come in silently
    // (RunManager.GiveChapterGift).
    public HashSet<string> GiftsShown = new HashSet<string>();
    // The Play tab's chapter by id (ChapterManager.Selected; 2026-12-08). Empty: a save from before, whose
    // SelectedChapter is an index in the chapter order of then (ChapterManager.LegacyId). Nothing writes the index any more.
    public string SelectedChapterId;
    public int SelectedChapter;
    public bool SelectedHard;
    // AFK rewards (AfkManager): UTC ticks of the last claim, where the pile starts. 0 = its clock has not started (the
    // feature is not open yet).
    public long AfkSince;
    // Quick Patrol (AfkManager.QuickPatrol): the UTC day (QuestManager.DayOf) of the latest one and how many that day.
    public int AfkQuickDay;
    public int AfkQuickUsed;
    // Daily Login (DailyLoginManager): claims made ever (the week's day is this mod the week's length), and the UTC day
    // (QuestManager.DayOf) of the latest one.
    public int LoginClaims;
    public int LoginLast;
    // Play sessions this save has seen (DailyLoginManager): an app launch, or a return from the background after
    // DailyLoginTable.SessionGapMinutes (30). The Daily Login opens from DailyLoginTable.FromSession (2). 0 = a save from
    // before they were counted.
    public int Sessions;
    // The Tower (TowerManager): the next floor to fight (0 = a save from before it: floor 1), the tickets in store as of
    // TowerSince (-1 = never asked: a full set), and the UTC ticks the next ticket's clock started at (0 = none running).
    public int TowerFloor;
    public int TowerTickets = -1;
    public long TowerSince;
    // The Free Ticket videos watched (TowerManager.AddTicket): how many on the UTC day (QuestManager.DayOf) of the latest one.
    public int TowerAdDay;
    public int TowerAdCount;
    // x2 speed (MimicGameManager.UnlockSpeed): UTC ticks until which its rewarded ad keeps it open. 0 = never watched.
    public long SpeedUntil;
}
