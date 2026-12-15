using System;
using UnityEngine;

// Chapter progress (the bests of demo game.js + meta.js): best wave and wins per chapter and mode, which
// chapters and Nightmare modes are open, what a wave or a win pays, the chapter the Play tab shows, and the
// lifetime run count.
public class ChapterManager : MonoBehaviour
{
    private const string HardSuffix = "_hard";
    // The order a save made before chapters 5 and 6 came in (2026-12-08) numbered the chapters in: these four, then
    // every loop replaying them. Such a save holds its Play tab's chapter as an index in that order
    // (MetaSave.SelectedChapter); LegacyId reads it.
    private static readonly string[] LegacyOrder = { "crypt", "mine", "tomb", "lair" };

    [SerializeField] private MimicDatabase _database;
    [SerializeField] private SaveManager _save;

    public event Action Changed;

    private GameData Data => _database.Data;
    private MetaRules M => Data.Rules.Meta;

    public int Runs => _save.File.Runs;
    // The Play tab's chapter, an index into Data.Chapters, saved by id (MetaSave.SelectedChapterId): new chapters may
    // come in before the loops and move every index after them. A save from before keeps only the old index.
    public int Selected
    {
        get
        {
            var m = _save.Meta;
            if (string.IsNullOrEmpty(m.SelectedChapterId)) m.SelectedChapterId = LegacyId(m.SelectedChapter);
            return Data.ChapterIndex(m.SelectedChapterId);
        }
    }

    public bool SelectedHard => _save.Meta.SelectedHard;

    // The chapter id an index saved before 2026-12-08 meant (LegacyOrder): 4 is crypt_2, 7 lair_2, 8 crypt_3.
    public static string LegacyId(int index)
    {
        int n = LegacyOrder.Length;
        if (index < n) return LegacyOrder[Math.Max(0, index)];
        return LegacyOrder[(index - n) % n] + "_" + ((index - n) / n + 2);
    }

    public static string ModeKey(ChapterDef ch, bool hard) => hard ? ch.Id + HardSuffix : ch.Id;

    public BestRecord Best(ChapterDef ch, bool hard) =>
        _save.File.Bests.TryGetValue(ModeKey(ch, hard), out var b) ? b : new BestRecord();

    public void SetBest(ChapterDef ch, bool hard, int wave, int wins)
    {
        _save.File.Bests[ModeKey(ch, hard)] = new BestRecord { Wave = wave, Wins = wins };
        Changed?.Invoke();
    }

    public bool Unlocked(ChapterDef ch)
    {
        if (string.IsNullOrEmpty(ch.UnlockChapter)) return true;
        // A chapter the save has played stays open: chapters 5 and 6 came in before the loops (2026-12-08), so a loop
        // chapter played before then now follows one the save may not have reached.
        if (Played(ch)) return true;
        var prev = Data.Chapters[Data.ChapterIndex(ch.UnlockChapter)];
        return Math.Max(Best(prev, false).Wave, Best(prev, true).Wave) >= ch.UnlockWave;
    }

    // Chapter `chapter` (1-based) won on Normal at least once: "after beating chapter N" in the features' unlock table
    // (2026-12-04: Daily Quests and AFK rewards after chapter 3). 0 or less: open from the start; past the last chapter:
    // never.
    public bool Beaten(int chapter)
    {
        if (chapter <= 0) return true;
        if (chapter > Data.Chapters.Count) return false;
        return Best(Data.Chapters[chapter - 1], false).Wins > 0;
    }

    // The Quests tab (the daily quests) is open: chapter Rules.Meta.QuestChapter beaten.
    public bool QuestsOpen => Beaten(M.QuestChapter);

    // The chapter whose first Normal win opens Nightmare on every chapter (Rules.Meta.HardChapter, a chapter number:
    // chapter 5), or null (0, or past the last chapter): each chapter's own first Normal win opens its Nightmare.
    public ChapterDef HardGate
    {
        get
        {
            int n = M.HardChapter;
            return n >= 1 && n <= Data.Chapters.Count ? Data.Chapters[n - 1] : null;
        }
    }

    // A chapter has a record once a wave of it was cleared (RunManager).
    private bool Played(ChapterDef ch) =>
        _save.File.Bests.ContainsKey(ModeKey(ch, false)) || _save.File.Bests.ContainsKey(ModeKey(ch, true));

    // With a gate: a Normal win of the gate or of any chapter after it, or any Nightmare played, opens every chapter's
    // Nightmare. A save keeps the Nightmare it had when other chapters come in before the loops (2026-12-08: chapters 5
    // and 6 made the crypt_2 it beat as chapter 5 chapter 7). With none: each chapter's own first Normal win.
    public bool HardOpen(ChapterDef ch)
    {
        var gate = HardGate;
        if (gate == null) return Best(ch, false).Wins > 0;
        if (Best(gate, false).Wins > 0) return true;
        int at = M.HardChapter - 1;
        foreach (var kv in _save.File.Bests)
        {
            if (kv.Key.EndsWith(HardSuffix, StringComparison.Ordinal)) return true;
            if (kv.Value.Wins > 0 && IndexOf(kv.Key) >= at) return true;
        }
        return false;
    }

    // This chapter's first Normal win opens a Nightmare: with a gate, the gate's or a later chapter's opens every
    // chapter's (once: RunManager.GameOver asks AnyHardOpen first), else each its own.
    public bool OpensHard(ChapterDef ch)
    {
        return HardGate == null || IndexOf(ch.Id) >= M.HardChapter - 1;
    }

    // -1 for an id no chapter has (GameData.ChapterIndex gives 0).
    private int IndexOf(string id)
    {
        var chapters = Data.Chapters;
        for (int i = 0; i < chapters.Count; i++) if (chapters[i].Id == id) return i;
        return -1;
    }

    // Some chapter's Nightmare is open: the save's one Nightmare reveal was queued already (RunManager.GameOver).
    public bool AnyHardOpen
    {
        get
        {
            var gate = HardGate;
            if (gate != null) return HardOpen(gate);
            var chapters = Data.Chapters;
            for (int i = 0; i < chapters.Count; i++) if (HardOpen(chapters[i])) return true;
            return false;
        }
    }

    public float RewardMul(ChapterDef ch, bool hard) => ch.Reward * (hard ? M.HardMul : 1f);

    public Reward WaveReward(ChapterDef ch, bool hard, int wave, bool boss, TalentEffects tal)
    {
        float k = RewardMul(ch, hard);
        int coins = JsMath.Round((M.WaveCoins(wave) + (boss ? M.BossCoins : 0f)) * k * (1f + tal.Purse));
        int xp = JsMath.Round((M.WaveXp(wave) + (boss ? M.BossXp : 0f)) * k);
        return new Reward(coins, xp);
    }

    public Reward WinReward(ChapterDef ch, bool hard, TalentEffects tal)
    {
        float k = RewardMul(ch, hard);
        return new Reward(JsMath.Round(M.WinCoins * k * (1f + tal.Purse)), JsMath.Round(M.WinXp * k));
    }

    // The Play tab's chapter and mode, saved so the menu reopens on it.
    public void Select(int chapterIndex, bool hard)
    {
        Remember(chapterIndex, hard);
        _save.Write();
    }

    // The same, saved with the next write (a run's start saves the run).
    public void Remember(int chapterIndex, bool hard)
    {
        _save.Meta.SelectedChapterId = Data.Chapters[chapterIndex].Id;
        _save.Meta.SelectedHard = hard;
    }

    // A won chapter hands the Play tab to the next one (the user's call, 2026-11-10): a Nightmare win goes on to the
    // next Nightmare when that one is open, else to the next Normal. The last chapter stays put. The run's game-over
    // save writes it.
    public void SelectAfterWin(int chapterIndex, bool hard)
    {
        int next = chapterIndex + 1;
        if (next >= Data.Chapters.Count) return;
        var ch = Data.Chapters[next];
        if (!Unlocked(ch)) return;
        Remember(next, hard && HardOpen(ch));
    }

    public void CountRun() => _save.File.Runs++;
}
