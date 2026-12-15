using System;
using UnityEngine;

// Daily Login (2026-12-01, the user's call, after the FantasyHero pack's Daily_Bonus_7Day): a 7-day week of rewards
// (DailyLoginTable), one claim per UTC day, the same day the daily quests turn (QuestManager.DayOf). A missed day
// costs nothing: the next claim is simply the next day of the week, and after the last day the week starts over.
// MetaSave.LoginClaims counts every claim ever made (the day of the week is that count mod the week's length);
// MetaSave.LoginLast is the UTC day of the latest one.
public class DailyLoginManager : MonoBehaviour
{
    [SerializeField] private bool _enabled = true;
    [SerializeField] private SaveManager _save;
    [SerializeField] private WalletManager _coins;
    [SerializeField] private EquipmentManager _equipment;
    [SerializeField] private DailyLoginTable _table;

    // The UTC day the popup last opened by itself (-1: not this launch).
    private int _greetedDay = -1;
    // The UTC day the menu last saw (-1: none yet), so a day turning with the menu up redraws it.
    private int _seenDay = -1;
    private float _nextCheck;

    public event Action Changed;

    public DailyLoginTable Table => _table;
    // The UTC clock the days follow (tests set it).
    public Func<DateTime> Clock { get; set; } = () => DateTime.UtcNow;

    private MetaSave Meta => _save.Meta;
    private int Length => _table != null ? _table.Count : 0;
    private int Today => QuestManager.DayOf(Clock());

    // When the app went to the background (the UTC clock), else null.
    private DateTime? _awaySince;

    // A play session starts with an app launch: counted as the UI root wakes (play only; edit mode runs no Awake). A
    // save from before sessions were counted that has played (a run, a lesson) is past its first.
    private void Awake()
    {
        if (Meta.Sessions == 0 && (_save.File.Runs > 0 || Meta.Tutorial > 0)) Meta.Sessions = 1;
        NewSession();
    }

    // ... or with a return from the background after the table's SessionGapMinutes away, as analytics count a session
    // (the user's call, 2026-12-04: "the second session, not the next day"; a phone keeps the app alive, so the next
    // launch alone often comes the next day). The open menu redraws: the Play page's button shows.
    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            _awaySince = Clock();
            return;
        }
        if (_awaySince == null) return;
        var away = Clock() - _awaySince.Value;
        _awaySince = null;
        if (_table != null && away.TotalMinutes >= _table.SessionGapMinutes) NewSession();
    }

    private void NewSession()
    {
        Meta.Sessions++;
        _save.Write();
        Changed?.Invoke();
    }

    // The feature is open: from the table's FromSession-th play session on (the unlock table, 2026-12-04: the second;
    // it waited for the first-run guide's end before). Shut, the popup does not open and the Play page has no button.
    // _enabled off (UIRoot, 2026-12-15, the user's call with the slime stage menu): shut for good. The tests' rigs keep it on.
    public bool IsOpen => _enabled && _table != null && Meta.Sessions >= _table.FromSession;

    // Today's claim is made.
    public bool ClaimedToday => Meta.LoginClaims > 0 && Meta.LoginLast == Today;

    public bool CanClaim => Length > 0 && !ClaimedToday;

    // The popup opens by itself once a UTC day as the menu opens (MenuScreen.Greet), while it is open and today's claim
    // is: closed unclaimed, it waits for the Play page's button, not for the next menu.
    public bool ShouldGreet => IsOpen && CanClaim && _greetedDay != Today;
    public void MarkGreeted() => _greetedDay = Today;

    // The day of the week the popup marks TODAY, 0-based: the one to claim, or the one claimed today.
    public int CurrentDay
    {
        get
        {
            if (Length == 0) return 0;
            int n = ClaimedToday ? Meta.LoginClaims - 1 : Meta.LoginClaims;
            return n % Length;
        }
    }

    // A day of this week already taken: every day before today's, and today's once claimed.
    public bool Claimed(int day) => day < CurrentDay || (day == CurrentDay && ClaimedToday);

    // Until the next 0h UTC, when the next day can be claimed.
    public TimeSpan UntilNext
    {
        get
        {
            var now = Clock();
            return new DateTime((long)(Today + 1) * TimeSpan.TicksPerDay, DateTimeKind.Utc) - now;
        }
    }

    // The menu stays open across midnight: a new day redraws it (checked once a second).
    private void Update()
    {
        if (Time.unscaledTime < _nextCheck) return;
        _nextCheck = Time.unscaledTime + 1f;
        int today = Today;
        if (_seenDay == today) return;
        bool first = _seenDay < 0;
        _seenDay = today;
        if (!first) Changed?.Invoke();
    }

    // Pays today's day (coins into the wallet, the items into the Equipment bag, each rolled on its own, the blueprints
    // into the Equipment's store) and saves. Null when it was claimed already today.
    public DailyLoginClaim TryClaim(Rng rng)
    {
        if (!CanClaim) return null;
        int day = CurrentDay;
        var def = _table.Days[day];
        var claim = new DailyLoginClaim { Day = day, Coins = def.Coins };
        Meta.LoginClaims++;
        Meta.LoginLast = Today;
        if (def.Coins > 0) _coins.Add(def.Coins);
        for (int i = 0; i < def.Gear; i++)
        {
            string id = _equipment.RollItem(def.GearRarity, rng);
            if (id != null && _equipment.Give(id)) claim.Gear.Add(id);
        }
        if (def.Blueprints > 0)
        {
            claim.Blueprints = def.Blueprints;
            claim.BlueprintType = EquipmentManager.RollBlueprintType(rng);
            _equipment.GiveBlueprints(new[] { new BlueprintGain { Type = claim.BlueprintType, Count = def.Blueprints } });
        }
        _save.Write();
        Changed?.Invoke();
        return claim;
    }

    // Cheats: the next day comes now (the latest claim moves back a day), or the week starts over unclaimed.
    public void CheatNextDay()
    {
        if (Meta.LoginClaims > 0) Meta.LoginLast = Today - 1;
        _save.Write();
        Changed?.Invoke();
    }

    // Cheat: open now, as on the FromSession-th launch.
    public void CheatOpen()
    {
        if (_table != null) Meta.Sessions = Math.Max(Meta.Sessions, _table.FromSession);
        _save.Write();
        Changed?.Invoke();
    }

    public void CheatReset()
    {
        Meta.LoginClaims = 0;
        Meta.LoginLast = 0;
        _save.Write();
        Changed?.Invoke();
    }
}
