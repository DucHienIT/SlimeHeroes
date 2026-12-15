using System;
using UnityEngine;

// Chapter chests (demo Meta.chest*): each chapter and mode has MetaRules.ChestAt.Count chests that open
// once the best wave reaches their threshold (ChestWave), and pay ChestCoins x the chapter's reward multiplier.
public class ChestManager : MonoBehaviour
{
    [SerializeField] private MimicDatabase _database;
    [SerializeField] private SaveManager _save;
    [SerializeField] private WalletManager _coins;
    [SerializeField] private ChapterManager _chapters;

    public event Action Changed;

    private MetaRules M => _database.Data.Rules.Meta;

    private static string Key(ChapterDef ch, bool hard, int i) => ChapterManager.ModeKey(ch, hard) + ":" + i;

    public int Count => M.ChestAt.Count;

    public int ChestCoins(ChapterDef ch, bool hard, int i) => JsMath.Round(M.ChestCoins[i] * _chapters.RewardMul(ch, hard));

    // The wave chest i opens at in a chapter and mode. The rules' waves are a full chapter's (the last chest on its last
    // wave): a shorter one (chapter 1's first round on Normal, 5 waves) has its chests at the same shares of its own
    // waves (1, 3, 5). Its Nightmare is ten waves, so 3, 6, 10.
    public int ChestWave(ChapterDef ch, bool hard, int i)
    {
        int full = M.ChestAt[M.ChestAt.Count - 1];
        int waves = ch.Played(hard).Waves.Count;
        if (waves <= 0 || waves >= full) return M.ChestAt[i];
        return Math.Max(1, M.ChestAt[i] * waves / full);
    }

    public ChestState StateOf(ChapterDef ch, bool hard, int i)
    {
        if (_save.Meta.Chests.Contains(Key(ch, hard, i))) return ChestState.Opened;
        return _chapters.Best(ch, hard).Wave >= ChestWave(ch, hard, i) ? ChestState.Ready : ChestState.Locked;
    }

    // Chests ready in one chapter and mode (the Play page's arrows and mode toggle badges).
    public int ReadyCount(ChapterDef ch, bool hard)
    {
        int n = 0;
        for (int i = 0; i < Count; i++)
            if (StateOf(ch, hard, i) == ChestState.Ready) n++;
        return n;
    }

    // Pays and saves; returns the coins paid (0 = was not ready).
    public int TryOpen(ChapterDef ch, bool hard, int i)
    {
        if (StateOf(ch, hard, i) != ChestState.Ready) return 0;
        _save.Meta.Chests.Add(Key(ch, hard, i));
        int c = ChestCoins(ch, hard, i);
        _coins.Add(c);
        _save.Write();
        Changed?.Invoke();
        return c;
    }

    // The chest popup's OPEN (2026-11-26, the user's call, as Route Raid's TryClaimAll): every ready chest of a chapter
    // and mode at once, paid and saved together. Returns the coins paid (0 = none was ready).
    public int TryOpenAll(ChapterDef ch, bool hard)
    {
        int c = 0;
        for (int i = 0; i < Count; i++)
        {
            if (StateOf(ch, hard, i) != ChestState.Ready) continue;
            _save.Meta.Chests.Add(Key(ch, hard, i));
            c += ChestCoins(ch, hard, i);
        }
        if (c <= 0) return 0;
        _coins.Add(c);
        _save.Write();
        Changed?.Invoke();
        return c;
    }

    // The Play tab's badge: the chests the Play page can lead to, an open chapter's Normal ones and its Nightmare ones
    // while that is open (an old save's Nightmare chests on a Nightmare shut again by the chapter 4 gate wait).
    public int ReadyCount()
    {
        int n = 0;
        var chapters = _database.Data.Chapters;
        for (int c = 0; c < chapters.Count; c++)
        {
            var ch = chapters[c];
            if (!_chapters.Unlocked(ch)) continue;
            n += ReadyCount(ch, false);
            if (_chapters.HardOpen(ch)) n += ReadyCount(ch, true);
        }
        return n;
    }
}
