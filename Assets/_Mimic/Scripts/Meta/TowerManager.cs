using System;
using UnityEngine;

// The Tower's meta side (the user's call, 2026-12-07): the floor the player has reached and the tickets that pay for a new
// climb (the floors of a going climb are free, TowerRules.ContinueTickets). A ticket comes every Rules.Tower.TicketMinutes (8 h) up to MaxTickets; a new save starts with them all.
// The count and its clock are the save's TowerTickets and TowerSince: the tickets in store as of TowerSince, which is where
// the next ticket's clock started (0 while none runs, the store being full). The device clock going back pays nothing and
// refunds nothing. The Tower opens once chapter Rules.Tower.AfterChapter is won on Normal. The run itself is RunManager.Tower.
public class TowerManager : MonoBehaviour
{
    [SerializeField] private bool _enabled = true;
    [SerializeField] private MimicDatabase _database;
    [SerializeField] private SaveManager _save;
    [SerializeField] private ChapterManager _chapters;

    public event Action Changed;

    // Tests set it.
    public Func<DateTime> Clock { get; set; } = () => DateTime.UtcNow;

    private TowerRules R => _database.Data.Rules.Tower;
    private MetaSave P => _save.Meta;

    // The chapter whose Normal win opens the Tower, or null (open from the start).
    public ChapterDef Gate
    {
        get
        {
            var chapters = _database.Data.Chapters;
            int i = R.AfterChapter - 1;
            return i >= 0 && i < chapters.Count ? chapters[i] : null;
        }
    }

    // Off (UIRoot, 2026-12-15, the user's call with the slime stage menu): no Modes button, so no way into the Tower, and no
    // unlock news. The tests' rigs keep it on.
    public bool Enabled => _enabled;

    public bool IsOpen => _enabled && _chapters.Beaten(R.AfterChapter);

    // The Play tab's Modes button and its list open with the Tower, the one mode there is (the user's call, 2026-12-14: they appear with
    // the unlock reveal): one place to change when another mode comes.
    public bool ModesOpen => IsOpen;

    // The floor the next climb starts on (1 for a player who has never won one) and the highest floor cleared.
    public int Floor => Math.Max(1, P.TowerFloor);
    public int Best => Floor - 1;
    public int MaxTickets => R.MaxTickets;

    // The floor a climb at `floor` has won: the next one is the one the player stands on from now on.
    public void Cleared(int floor)
    {
        if (floor + 1 <= P.TowerFloor) return;
        P.TowerFloor = floor + 1;
        _save.Write();
        Changed?.Invoke();
    }

    // ---- tickets
    // Tickets in store now. Settling first: the ones that came since the clock started are counted in.
    public int Tickets
    {
        get
        {
            Settle(Clock().Ticks);
            return P.TowerTickets;
        }
    }

    public bool HasTicket => Tickets > 0;

    // Until the next ticket comes (zero while the store is full).
    public TimeSpan UntilNext
    {
        get
        {
            long now = Clock().Ticks;
            Settle(now);
            if (P.TowerTickets >= R.MaxTickets) return TimeSpan.Zero;
            long left = P.TowerSince + Interval - now;
            return new TimeSpan(Math.Max(0L, left));
        }
    }

    private long Interval => Math.Max(1, R.TicketMinutes) * TimeSpan.TicksPerMinute;

    // Brings the store up to `now`. Written only when it changed, so asking is free.
    private void Settle(long now)
    {
        int max = Math.Max(0, R.MaxTickets);
        int was = P.TowerTickets;
        long since = P.TowerSince;
        if (P.TowerTickets < 0 || P.TowerTickets >= max)
        {
            P.TowerTickets = max;
            P.TowerSince = 0;
        }
        else
        {
            // No clock running (the store was raised past what it held) or the device clock went back: the next ticket's
            // wait starts over from now, paid and refunded nothing.
            if (P.TowerSince <= 0 || P.TowerSince > now) P.TowerSince = now;
            long gained = (now - P.TowerSince) / Interval;
            if (gained > 0)
            {
                P.TowerTickets = (int)Math.Min(max, P.TowerTickets + gained);
                P.TowerSince = P.TowerTickets >= max ? 0 : P.TowerSince + gained * Interval;
            }
        }
        if (P.TowerTickets != was || P.TowerSince != since) _save.Write();
    }

    // Pays n tickets. False (nothing spent) with fewer in store. The first one spent from a full store starts the clock.
    public bool TrySpend(int n = 1)
    {
        long now = Clock().Ticks;
        Settle(now);
        if (n <= 0) return true;
        if (P.TowerTickets < n) return false;
        if (P.TowerTickets >= R.MaxTickets) P.TowerSince = now;
        P.TowerTickets -= n;
        _save.Write();
        Changed?.Invoke();
        return true;
    }

    // The Free Ticket videos (the user's call, 2026-12-14): Rules.Tower.AdTicketsPerDay a UTC day, the number left on the button. A new
    // day brings them all back; the device clock going back refunds none (the day only moves forward).
    public int AdLimit => Math.Max(0, R.AdTicketsPerDay);

    public int AdsLeft
    {
        get
        {
            int today = QuestManager.DayOf(Clock());
            int used = today > P.TowerAdDay ? 0 : P.TowerAdCount;
            return Math.Max(0, AdLimit - used);
        }
    }

    // A rewarded video's ticket (the Tower popup's Free Ticket): one more, up to the store, and one of the day's videos. False, nothing
    // given and none used, when the store is full or the day's are used.
    public bool AddTicket()
    {
        Settle(Clock().Ticks);
        if (P.TowerTickets >= R.MaxTickets || AdsLeft <= 0) return false;
        int today = QuestManager.DayOf(Clock());
        if (today > P.TowerAdDay)
        {
            P.TowerAdDay = today;
            P.TowerAdCount = 0;
        }
        P.TowerAdCount++;
        P.TowerTickets++;
        if (P.TowerTickets >= R.MaxTickets) P.TowerSince = 0;
        _save.Write();
        Changed?.Invoke();
        return true;
    }

    // A living climb is saved (SaveFile.Tower): the build stays until it dies, and the floor it carries on at is Floor.
    public bool HasClimb => _save.File.Tower != null && _save.File.Tower.Tower;

    // The living climb stands in a prep that was saved (its floor already paid for), not at a floor's result: Next Dungeon only
    // puts that prep back, free of any charge.
    public bool ClimbAtPrep => HasClimb && !_save.File.Tower.TowerResult;

    // Cheats (Tools > Mimic > Cheats): tickets at once (up to the store), or the next one's clock set back.
    public void CheatAddTickets(int n)
    {
        Settle(Clock().Ticks);
        P.TowerTickets = Math.Max(0, Math.Min(R.MaxTickets, P.TowerTickets + n));
        if (P.TowerTickets >= R.MaxTickets) P.TowerSince = 0;
        _save.Write();
        Changed?.Invoke();
    }

    // The running ticket clock moves back, as if that many hours had passed (nothing while the store is full).
    public void CheatAddHours(int hours)
    {
        Settle(Clock().Ticks);
        if (P.TowerTickets >= R.MaxTickets || P.TowerSince <= 0) return;
        P.TowerSince -= hours * TimeSpan.TicksPerHour;
        Settle(Clock().Ticks);
        _save.Write();
        Changed?.Invoke();
    }

    // Cheat: the day's Free Ticket videos are all there again.
    public void CheatResetAds()
    {
        P.TowerAdDay = 0;
        P.TowerAdCount = 0;
        _save.Write();
        Changed?.Invoke();
    }

    // Cheat: the living climb is forgotten, so a new one can start.
    public void CheatForgetClimb()
    {
        _save.File.Tower = null;
        _save.Write();
        Changed?.Invoke();
    }

    public void CheatSetFloor(int floor)
    {
        P.TowerFloor = Math.Max(1, floor);
        _save.Write();
        Changed?.Invoke();
    }
}
