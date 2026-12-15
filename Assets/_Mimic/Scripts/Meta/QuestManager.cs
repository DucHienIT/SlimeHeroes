using System;
using System.Collections.Generic;
using UnityEngine;

// Lifetime counters (demo Meta.stat) and the daily quests that read them (2026-12-01, the user's call: they replaced the
// demo's lifetime quests on the Quests tab). Counters: kills, merges, evolves, spits, eaten, bosses, waves, runs, wins,
// hardWins, win:<chapter>, coins (earned in runs), picks (reward cards), turns and stored (RunManager.NoteTurn /
// NoteStored), upgrades and gearMerges (Equipment levels and merges, EquipmentManager.Upgraded / Merged); "items" and
// "lv" are read live.
// Each UTC day draws one quest per DailyQuestTable slot from the pool (the slot's Points, one per counter, MinLevel met),
// so a day always adds up to the same points. A quest's progress is its counter's rise since the draw; claiming it adds
// its points to the day's track, whose chests pay coins.
public class QuestManager : MonoBehaviour
{
    [SerializeField] private SaveManager _save;
    [SerializeField] private WalletManager _coins;
    [SerializeField] private AccountManager _account;
    [SerializeField] private CollectionManager _collection;
    [SerializeField] private EquipmentManager _equipment;
    [SerializeField] private DailyQuestTable _daily;
    // Off = the feature is hidden: the Quests tab stays locked at any level, no unlock popup, no row in the Level popup.
    // The counters still count. On since the daily quests (2026-12-01).
    [SerializeField] private bool _shown;

    private readonly List<int> _pick = new List<int>();
    private readonly List<int> _chosen = new List<int>();
    private readonly HashSet<string> _stats = new HashSet<string>();
    private float _nextCheck;

    public event Action Changed;

    public bool Shown => _shown;
    public DailyQuestTable Daily => _daily;
    // The UTC clock the days follow (tests set it).
    public Func<DateTime> Clock { get; set; } = () => DateTime.UtcNow;

    private MetaSave Meta => _save.Meta;

    // Equipment (2026-12-12): each level an item gains counts as "upgrades", each merge of three as "gearMerges" (not
    // "merges": that is the run's item merges).
    private void OnEnable()
    {
        if (_equipment == null) return;
        _equipment.Upgraded += NoteUpgrade;
        _equipment.Merged += NoteGearMerge;
    }

    private void OnDisable()
    {
        if (_equipment == null) return;
        _equipment.Upgraded -= NoteUpgrade;
        _equipment.Merged -= NoteGearMerge;
    }

    private void NoteUpgrade() => Bump("upgrades", 1);
    private void NoteGearMerge() => Bump("gearMerges", 1);

    // Days since 0001-01-01 of a UTC time: a new one starts at 0h UTC.
    public static int DayOf(DateTime utc) => (int)(utc.Ticks / TimeSpan.TicksPerDay);

    // Until the next 0h UTC, when the next quests are drawn.
    public TimeSpan UntilReset
    {
        get
        {
            var now = Clock();
            return new DateTime((long)(DayOf(now) + 1) * TimeSpan.TicksPerDay, DateTimeKind.Utc) - now;
        }
    }

    // The menu stays open across midnight: a new day draws and redraws it (checked once a second).
    private void Update()
    {
        if (Time.unscaledTime < _nextCheck) return;
        _nextCheck = Time.unscaledTime + 1f;
        if (Meta.DailyDay == DayOf(Clock())) return;
        Today();
        Changed?.Invoke();
    }

    public int Stat(string key)
    {
        if (key == "items") return _collection.ItemKinds;
        if (key == "lv") return _account.Level;
        return Meta.Stats.TryGetValue(key, out int v) ? v : 0;
    }

    public void Bump(string key, int n)
    {
        if (n == 0) return;
        // A run crossing midnight: the new day is drawn before this counts, so it counts for the new day.
        Today();
        Meta.Stats[key] = Stat(key) + n;
        Changed?.Invoke();
    }

    // ---- the day's quests

    public int TodayCount
    {
        get { Today(); return Meta.Daily.Count; }
    }

    // Null if the pool lost that quest since the draw.
    public DailyQuestDef TodayAt(int i)
    {
        Today();
        return _daily.Find(Meta.Daily[i]);
    }

    public int Progress(DailyQuestDef q)
    {
        Today();
        int since = Meta.DailyBase.TryGetValue(q.Stat, out int b) ? b : 0;
        return Mathf.Clamp(Stat(q.Stat) - since, 0, q.Goal);
    }

    public QuestState StateOf(DailyQuestDef q)
    {
        Today();
        if (Meta.DailyClaimed.Contains(q.Id)) return QuestState.Done;
        return Progress(q) >= q.Goal ? QuestState.Ready : QuestState.Running;
    }

    // Adds the quest's points, pays its coins and saves; returns the points (0 = was not ready).
    public int TryClaim(DailyQuestDef q)
    {
        if (StateOf(q) != QuestState.Ready) return 0;
        Meta.DailyClaimed.Add(q.Id);
        _coins.Add(q.Coins);
        _save.Write();
        Changed?.Invoke();
        return q.Points;
    }

    // Every ready quest at once (a CLAIM tap claims them all, 2026-12-03, the user's call); their coins paid and saved
    // together. Returns the points (0 = none was ready) and the coins paid.
    public int ClaimAll(out int coins)
    {
        int points = 0;
        coins = 0;
        for (int i = 0; i < TodayCount; i++)
        {
            var q = TodayAt(i);
            if (q == null || StateOf(q) != QuestState.Ready) continue;
            Meta.DailyClaimed.Add(q.Id);
            points += q.Points;
            coins += q.Coins;
        }
        if (points <= 0) return 0;
        _coins.Add(coins);
        _save.Write();
        Changed?.Invoke();
        return points;
    }

    // The day's points: the claimed quests'.
    public int Points
    {
        get
        {
            Today();
            int p = 0;
            foreach (var id in Meta.Daily)
            {
                if (!Meta.DailyClaimed.Contains(id)) continue;
                var q = _daily.Find(id);
                if (q != null) p += q.Points;
            }
            return p;
        }
    }

    public ChestState ChestStateOf(int i)
    {
        Today();
        if (Meta.DailyChests.Contains(i)) return ChestState.Opened;
        return Points >= _daily.Chests[i].Points ? ChestState.Ready : ChestState.Locked;
    }

    // Pays and saves; what the chest gave is added to `into`. False = was not ready.
    public bool TryOpenChest(int i, Rng rng, DailyChestPay into)
    {
        if (ChestStateOf(i) != ChestState.Ready) return false;
        Pay(i, rng, into);
        _save.Write();
        Changed?.Invoke();
        return true;
    }

    // Every ready chest at once (a tap on one opens them all, 2026-12-03, the user's call, as the chapter chests'
    // TryOpenAll); paid and saved together, what they gave added to `into`. False = none was ready.
    public bool OpenAllChests(Rng rng, DailyChestPay into)
    {
        bool any = false;
        for (int i = 0; i < _daily.Chests.Count; i++)
        {
            if (ChestStateOf(i) != ChestState.Ready) continue;
            Pay(i, rng, into);
            any = true;
        }
        if (!any) return false;
        _save.Write();
        Changed?.Invoke();
        return true;
    }

    // Marks chest i opened and pays it: coins into the wallet, the item into the Equipment bag, the blueprints into the
    // Equipment's store. The caller saves.
    private void Pay(int i, Rng rng, DailyChestPay into)
    {
        Meta.DailyChests.Add(i);
        var def = _daily.Chests[i];
        if (def.Coins > 0)
        {
            _coins.Add(def.Coins);
            into.Coins += def.Coins;
        }
        if (def.Gear)
        {
            string id = _equipment.RollItem(def.GearRarity, rng);
            if (id != null && _equipment.Give(id)) into.Gear.Add(id);
        }
        if (def.Blueprints > 0)
        {
            int from = into.Blueprints.Count;
            EquipmentManager.RollBlueprints(def.Blueprints, rng, into.Blueprints);
            _equipment.GiveBlueprints(into.Blueprints, from);
        }
    }

    // Cheat: every quest of the day is done and waits to be claimed (each counter rises to its note + its goal; nothing is
    // claimed, so CLAIM adds the points and fills the track). "items" and "lv" are read live and left as they are.
    public void CheatCompleteAll()
    {
        Today();
        for (int i = 0; i < Meta.Daily.Count; i++)
        {
            var q = _daily.Find(Meta.Daily[i]);
            if (q == null || q.Stat == "items" || q.Stat == "lv") continue;
            int need = (Meta.DailyBase.TryGetValue(q.Stat, out int b) ? b : 0) + q.Goal;
            if (Stat(q.Stat) < need) Meta.Stats[q.Stat] = need;
        }
        _save.Write();
        Changed?.Invoke();
    }

    // Cheat: today starts over, as at 0h UTC: the same quests (they are seeded by the day) at no progress, nothing claimed,
    // every chest shut.
    public void CheatResetDay()
    {
        Meta.DailyDay = 0;
        Today();
        _save.Write();
        Changed?.Invoke();
    }

    // The tab's badge: quests to claim and chests to open.
    public int ReadyCount()
    {
        int n = 0;
        for (int i = 0; i < TodayCount; i++)
        {
            var q = TodayAt(i);
            if (q != null && StateOf(q) == QuestState.Ready) n++;
        }
        for (int i = 0; i < _daily.Chests.Count; i++)
            if (ChestStateOf(i) == ChestState.Ready) n++;
        return n;
    }

    // Draws today's quests if the save holds another day's. Changes the document only: a draw read off the menu is
    // saved with the next write, and drawing the same day again before it gives the same quests (seeded by the day).
    private void Today()
    {
        int day = DayOf(Clock());
        if (Meta.DailyDay == day) return;
        var m = Meta;
        m.DailyDay = day;
        m.Daily.Clear();
        m.DailyBase.Clear();
        m.DailyClaimed.Clear();
        m.DailyChests.Clear();

        var pool = _daily.Quests;
        _pick.Clear();
        for (int i = 0; i < pool.Count; i++)
            if (pool[i].MinLevel <= _account.Level) _pick.Add(i);
        var rng = new System.Random(day);
        for (int i = _pick.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            int t = _pick[i];
            _pick[i] = _pick[j];
            _pick[j] = t;
        }
        _chosen.Clear();
        _stats.Clear();
        var slots = _daily.Slots;
        for (int s = 0; s < slots.Count; s++)
        {
            // A tier the level leaves short is filled from any other, so a day never has fewer quests.
            int at = DrawFor(pool, slots[s]);
            if (at < 0) at = DrawFor(pool, 0);
            if (at < 0) break;
            _stats.Add(pool[at].Stat);
            _chosen.Add(at);
        }
        _chosen.Sort();
        foreach (int i in _chosen)
        {
            var q = pool[i];
            m.Daily.Add(q.Id);
            m.DailyBase[q.Stat] = Stat(q.Stat);
        }
    }

    // The first quest of the day's shuffle worth `points` (0 = any) whose counter no quest of the day has yet.
    private int DrawFor(List<DailyQuestDef> pool, int points)
    {
        for (int k = 0; k < _pick.Count; k++)
        {
            var q = pool[_pick[k]];
            if ((points == 0 || q.Points == points) && !_stats.Contains(q.Stat)) return _pick[k];
        }
        return -1;
    }
}
