using System;
using System.Collections.Generic;
using UnityEngine;

// AFK rewards, on screen "Patrol" (the user's call, 2026-12-01, after the pack's PopupDimmed_Offline; the Figma
// "Patrol (AFK Reward)", 2026-12-14): from the last claim (MetaSave.AfkSince) coins, XP, Equipment items and blueprints
// pile up, up to Rules.Afk.CapMinutes. Coins and XP go by the furthest open chapter's reward multiplier (Normal); one
// item comes every ItemMinutes, its rarity by the win drop's weights, and one blueprint every BlueprintMinutes
// (2026-12-04). The items and blueprints are rolled from the pile's start, so the popup shows the same ones until they
// are claimed. Quick Patrol pays QuickMinutes of the pile at once for a rewarded ad, QuickPerDay times a UTC day. The
// feature opens once chapter AfterChapter is beaten: its clock starts the first time it is asked about while open.
public class AfkManager : MonoBehaviour
{
    // The unlock news the win that opens the feature queues (NewsItem.Id, NewsKind.Feature): the menu plays its reveal
    // onto the Play page's Patrol button (MenuScreen.RevealAfk).
    public const string NewsId = "afk";

    [SerializeField] private bool _enabled = true;
    [SerializeField] private MimicDatabase _database;
    [SerializeField] private SaveManager _save;
    [SerializeField] private WalletManager _coins;
    [SerializeField] private AccountManager _account;
    [SerializeField] private ChapterManager _chapters;
    [SerializeField] private EquipmentManager _equipment;

    // The items of the pile shown, rolled once per pile start and count.
    private readonly List<string> _items = new List<string>();
    private long _itemsSince = -1;
    // The blueprints of the pile shown (stacks by slot type), rolled once per pile start and count.
    private readonly List<BlueprintGain> _blueprints = new List<BlueprintGain>();
    private long _blueprintsSince = -1;
    private int _blueprintsCount = -1;
    // The menu has offered the popup on its own this launch.
    private bool _greeted;

    public event Action Changed;

    // Tests set it.
    public Func<DateTime> Clock { get; set; } = () => DateTime.UtcNow;

    private AfkRules R => _database.Data.Rules.Afk;
    private MetaSave P => _save.Meta;

    // The chapter whose Normal win opens the feature, or null (open from the start).
    public ChapterDef Gate
    {
        get
        {
            var chapters = _database.Data.Chapters;
            int i = R.AfterChapter - 1;
            return i >= 0 && i < chapters.Count ? chapters[i] : null;
        }
    }

    // Off (UIRoot, 2026-12-15, the user's call with the slime stage menu): no button, no pile, no popup, no unlock news.
    // The tests' rigs keep it on.
    public bool Enabled => _enabled;

    public bool IsOpen => _enabled && _chapters.Beaten(R.AfterChapter);

    public int CapMinutes => R.CapMinutes;

    // Minutes piled up (0 while shut), up to the cap. Starts the clock the first time it is open, and again when the
    // device clock went back past the pile's start (nothing is paid for that).
    public int Minutes => (int)(Elapsed.Ticks / TimeSpan.TicksPerMinute);

    // The pile's age to the second (the popup's patrol time), up to the cap; zero while shut.
    public TimeSpan Elapsed
    {
        get
        {
            if (!IsOpen) return TimeSpan.Zero;
            long now = Clock().Ticks, since = Since(now);
            return new TimeSpan(Math.Min(R.CapMinutes * TimeSpan.TicksPerMinute, now - since));
        }
    }

    public bool Ready => Minutes >= Math.Max(1, R.ReadyMinutes);
    public bool Full => Minutes >= R.CapMinutes;

    private long Since(long now)
    {
        if (P.AfkSince <= 0 || P.AfkSince > now)
        {
            P.AfkSince = now;
            _save.Write();
        }
        return P.AfkSince;
    }

    private float Mul => _chapters.RewardMul(_database.Data.Chapters[Furthest()], false);

    private int Furthest()
    {
        var chapters = _database.Data.Chapters;
        int last = 0;
        for (int i = 0; i < chapters.Count; i++) if (_chapters.Unlocked(chapters[i])) last = i;
        return last;
    }

    public int Coins => CoinsFor(Minutes);
    public int Xp => XpFor(Minutes);
    // The popup's rate: coins an hour at the furthest open chapter.
    public int CoinsPerHour => JsMath.Round(R.CoinsPerHour * Mul);

    private int CoinsFor(int minutes) => JsMath.Round(R.CoinsPerHour * Mul * minutes / 60f);
    private int XpFor(int minutes) => JsMath.Round(R.XpPerHour * Mul * minutes / 60f);
    private int ItemCount(int minutes) => Math.Min(R.CapMinutes, minutes) / Math.Max(1, R.ItemMinutes);
    private int BlueprintCount(int minutes) => R.BlueprintMinutes > 0 ? Math.Min(R.CapMinutes, minutes) / R.BlueprintMinutes : 0;

    // The rolls of a pile (its start's ticks) or a Quick Patrol (its own ticks): item k and blueprint k depend on the
    // seed and k alone, so a longer pile keeps the first ones.
    private static int Seed(long ticks) => unchecked((int)(ticks ^ (ticks >> 32)) * 31);

    private string RollItem(int seed, int k)
    {
        var rng = new Rng(unchecked(seed + k));
        return _equipment.RollItem(_equipment.RollWinRarity(rng), rng);
    }

    private static void RollBlueprints(int seed, int count, List<BlueprintGain> into)
    {
        into.Clear();
        var counts = new int[Enum.GetValues(typeof(Imba.Equipment.TypeEquipment)).Length];
        for (int k = 0; k < count; k++)
            counts[(int)EquipmentManager.RollBlueprintType(new Rng(unchecked(seed + 7919 * (k + 1))))]++;
        EquipmentManager.Stack(counts, into);
    }

    // The blueprints piled up, one stack per slot type in slot order (the same ones until claimed).
    public IReadOnlyList<BlueprintGain> Blueprints
    {
        get
        {
            int count = BlueprintCount(Minutes);
            if (_blueprintsSince == P.AfkSince && _blueprintsCount == count) return _blueprints;
            _blueprintsSince = P.AfkSince;
            _blueprintsCount = count;
            RollBlueprints(Seed(P.AfkSince), count, _blueprints);
            return _blueprints;
        }
    }

    // The Equipment items piled up, by config id (the same ones until claimed: rolled from the pile's start).
    public IReadOnlyList<string> Items
    {
        get
        {
            int count = ItemCount(Minutes);
            if (_itemsSince != P.AfkSince || _items.Count > count)
            {
                _items.Clear();
                _itemsSince = P.AfkSince;
            }
            for (int k = _items.Count; k < count; k++)
            {
                string id = RollItem(Seed(P.AfkSince), k);
                if (id == null) break;
                _items.Add(id);
            }
            return _items;
        }
    }

    // The menu offers the popup on its own once a launch: after GreetMinutes, once the first-run guide is over.
    public bool ShouldGreet => !_greeted && Ready && Minutes >= R.GreetMinutes && new TutorialProgress(_save).IsComplete;

    public void MarkGreeted() => _greeted = true;

    // Pays the pile (coins, XP, the items and blueprints) and starts a new one. Saves. Returns false when nothing is
    // ready.
    public bool Claim()
    {
        if (!Ready) return false;
        int minutes = Minutes;
        var items = Items;
        _coins.Add(CoinsFor(minutes));
        _account.AddXp(XpFor(minutes));
        for (int i = 0; i < items.Count; i++) _equipment.Give(items[i]);
        _equipment.GiveBlueprints(Blueprints);
        P.AfkSince = Clock().Ticks;
        _items.Clear();
        _itemsSince = P.AfkSince;
        _blueprints.Clear();
        _blueprintsSince = -1;
        _save.Write();
        Changed?.Invoke();
        return true;
    }

    // ---- Quick Patrol: QuickMinutes of the pile at once, for a rewarded ad (the dialog shows it), a few times a day ----

    private int Today => QuestManager.DayOf(Clock());

    public int QuickPerDay => R.QuickPerDay;
    public int QuickMinutes => R.QuickMinutes;

    // Left today (0 while shut): a new UTC day gives QuickPerDay again.
    public int QuickLeft
    {
        get
        {
            if (!IsOpen) return 0;
            return P.AfkQuickDay == Today ? Math.Max(0, R.QuickPerDay - P.AfkQuickUsed) : R.QuickPerDay;
        }
    }

    // What one pays (the popup's possible rewards): the coins and XP, how many items and blueprints it rolls.
    public int QuickCoins => CoinsFor(R.QuickMinutes);
    public int QuickXp => XpFor(R.QuickMinutes);
    public int QuickItems => ItemCount(R.QuickMinutes);
    public int QuickBlueprints => BlueprintCount(R.QuickMinutes);

    // Pays one Quick Patrol: its coins and XP, items and blueprints rolled now (handed back in `items` and `blueprints`
    // for the rewards popup). The pile goes on as it was. Saves. False (nothing paid) with none left today.
    public bool QuickPatrol(List<string> items, List<BlueprintGain> blueprints)
    {
        items.Clear();
        blueprints.Clear();
        if (QuickLeft <= 0) return false;
        int today = Today;
        if (P.AfkQuickDay != today)
        {
            P.AfkQuickDay = today;
            P.AfkQuickUsed = 0;
        }
        P.AfkQuickUsed++;
        int seed = Seed(Clock().Ticks);
        for (int k = 0; k < QuickItems; k++)
        {
            string id = RollItem(seed, k);
            if (id != null) items.Add(id);
        }
        RollBlueprints(seed, QuickBlueprints, blueprints);
        _coins.Add(QuickCoins);
        _account.AddXp(QuickXp);
        for (int i = 0; i < items.Count; i++) _equipment.Give(items[i]);
        _equipment.GiveBlueprints(blueprints);
        _save.Write();
        Changed?.Invoke();
        return true;
    }

    // Cheats (Tools > Mimic > Cheats): the pile's start moves back, as if that much time had passed; the menu's own
    // offer comes again on its next opening; today's Quick Patrols come back.
    public void CheatAddMinutes(int minutes)
    {
        if (!IsOpen) { Debug.Log("[Mimic] AFK rewards open after beating chapter " + R.AfterChapter); return; }
        long since = Since(Clock().Ticks);
        P.AfkSince = since - minutes * TimeSpan.TicksPerMinute;
        _save.Write();
        Changed?.Invoke();
    }

    public void CheatGreetAgain() => _greeted = false;

    public void CheatQuickRefill()
    {
        P.AfkQuickDay = 0;
        P.AfkQuickUsed = 0;
        _save.Write();
        Changed?.Invoke();
    }
}
