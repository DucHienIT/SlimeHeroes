using System;
using System.Collections.Generic;

// Everything that survives between runs (demo: Meta.p).
[Serializable]
public class MetaSave
{
    // (Xp and Lv, the account level, went on 2026-12-16: an older save's are skipped as it loads.)
    public int Coins;
    // Chapter chests opened (ChestManager).
    public HashSet<string> Chests = new HashSet<string>();
    // Bestiary: foe id -> kills. Present = seen.
    public Dictionary<string, int> Foes = new Dictionary<string, int>();
    // Collection: item id -> best star ever owned.
    public Dictionary<string, int> Items = new Dictionary<string, int>();
    // Encyclopedia rewards: item id -> stars whose coins were collected (up to Items[id]).
    public Dictionary<string, int> ItemsPaid = new Dictionary<string, int>();
    // Encyclopedia rewards: foes whose coins were collected (a foe in Foes and not here has coins waiting).
    public HashSet<string> FoesPaid = new HashSet<string>();
    // (The "NEW" marks, Fresh, went on 2026-12-10, when foes began to pay coins too: a foe's red "!" is its coins
    // waiting, as an item's is. An older save's marks are skipped as it loads.)
    public List<NewsItem> News = new List<NewsItem>();
    // The first-run guide (TutorialProgress): ladder steps passed (TutorialStepId values), the ladder those numbers
    // belong to (0: the first one, retired; TutorialProgress.Migrate), and what happened once inside a step
    // ("gift").
    public int Tutorial;
    public int TutorialVersion;
    public HashSet<string> TutorialSeen = new HashSet<string>();
    // Items whose chapter gift was introduced ("NEW ITEM!", HudNewItem): once each, later gifts of it come in silently
    // (RunManager.GiveChapterGift).
    public HashSet<string> GiftsShown = new HashSet<string>();
    // The Play tab's chapter by id (ChapterManager.Selected; 2026-12-08). Empty: a save from before, whose
    // SelectedChapter is an index in the chapter order of then (ChapterManager.LegacyId). Nothing writes the index any more.
    public string SelectedChapterId;
    public int SelectedChapter;
    public bool SelectedHard;
    // Runes (RuneManager, 2026-12-15): how many of each rune and tier wait in the bag, the slotted ones not counted,
    // by RuneManager.Key ("power:0", tier 0-based).
    public Dictionary<string, int> Runes = new Dictionary<string, int>();
    // The rune in each slot, by RuneManager.Key, in slot order ("" = empty). As long as the slots ever filled.
    public List<string> RuneSlots = new List<string>();
    // Runes bought so far: the price climbs with it (RuneTableAsset.Price).
    public int RunesBought;
    // The Rune tab's unlock reveal has landed, and its gift rune was given.
    public bool RunesShown;
    // Skill tree nodes unlocked, from the bottom of its one line (SkillTreeManager, 2026-12-15).
    public int SkillNodes;
    // The Skill Tree tab's unlock reveal has landed.
    public bool SkillTreeShown;
}
