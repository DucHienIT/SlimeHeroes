using System;
using System.Collections.Generic;

// One run: chapter, mode, the wave ladder, the slime's body and belly, the reward draft and
// the bookkeeping into the meta save (demo: G + game.js). Sits on the Game object; MimicGameManager inits
// and ticks it. The fight itself is the BattleManager wired in _battle.
public class RunManager : UnityEngine.MonoBehaviour
{
    private static readonly MutationId[] AllMutations = (MutationId[])Enum.GetValues(typeof(MutationId));

    [UnityEngine.SerializeField] private BattleManager _battle;
    [UnityEngine.SerializeField] private Bag _bag;

    // The meta managers on the UI root: the run reads bests, and pays coins, XP and stats in.
    private UIManager _ui;
    private readonly List<RewardCard> _rewards = new List<RewardCard>(4);
    private readonly int[] _mut = new int[AllMutations.Length];
    private readonly Dictionary<string, int> _mutView = new Dictionary<string, int>();
    private readonly StatSnapshot _banked = new StatSnapshot();
    private readonly List<ItemInstance> _owned = new List<ItemInstance>(40);
    private readonly List<string> _pool = new List<string>(32);
    private readonly List<float> _weights = new List<float>(32);
    private readonly List<ChapterDef> _unlockedBefore = new List<ChapterDef>(8);
    private readonly List<Cell> _grown = new List<Cell>(8);
    private readonly List<ItemInstance> _twins = new List<ItemInstance>(8);
    // The guided run's draft mutations (TutorialRuntime.Draft).
    private readonly List<string> _scripted = new List<string>(4);

    // A merge gives the screen a light knock (Shake). An evolution's merge shakes nothing (the user's calls, 2026-11-12:
    // the shakes were unpleasant); its item landing in its place gives a light shake (the user's call, later that day:
    // half the 16 it once had).
    private const float MergeShake = 6f;
    public const float EvolveLandShake = 8f;

    internal readonly List<SpawnEntry> SpawnQueue = new List<SpawnEntry>(64);
    internal int SpawnNext;

    public GameData Data { get; private set; }
    public Rng Rng { get; private set; }
    public readonly Feedback Feedback = new Feedback();
    public BattleManager Combat => _battle;

    // Called once by MimicGameManager.Awake (tests and previews call it on their own rigs).
    public void Init(GameData data, UIManager ui, Rng rng)
    {
        Data = data;
        _ui = ui;
        Rng = rng;
        _battle.Init(this);
    }

    public RunPhase Phase { get; private set; } = RunPhase.Menu;
    public ChapterDef Chapter { get; private set; }
    public int ChapterIndex { get; private set; }
    public bool Hard { get; private set; }
    // Waves cleared so far = index of the wave being prepared or fought.
    // Waves cleared; the belly's PerWave buffs follow it (Bag.Waves).
    public int Wave
    {
        get => _wave;
        private set
        {
            _wave = value;
            if (_bag == null) return;
            _bag.Waves = value;
            _bag.Dirty = true;
        }
    }
    private int _wave;
    public int WaveCount => Chapter == null ? 0 : Chapter.Waves.Count;
    // The wave being prepared or fought is the run's last: winning it wins the run.
    public bool LastWave => Chapter != null && Wave == WaveCount - 1;
    public WaveDef CurrentWave => Chapter == null || Wave >= WaveCount ? null : Chapter.Waves[Wave];
    public float Hp { get; internal set; }
    public float MaxHp { get; private set; }
    // Every item hit's chance to crit (DamageSystem.Hit): none of its own, only the Bullseye mutation (the GD's sheet,
    // 2026-12-07: weapons start at 0%).
    // Luck runes and the Crit Chance skill add to it (Runes, Skills).
    public float CritChance => Runes.CritChance + Skills.CritChance + Mut(MutationId.CritRate) * R.MutVal.CritRate;
    // A crit deals this x the hit: Combat.CritBase (x2), plus Fury runes, the Crit Damage skill and Razor Gel.
    public float CritMul => R.Combat.CritBase + Runes.CritDamage + Skills.CritDamage + Mut(MutationId.CritDmg) * R.MutVal.CritDmg;
    // What the slotted runes give this run (RuneManager.Bonus): taken as it starts, kept in its save.
    public RuneBonus Runes { get; private set; } = new RuneBonus();
    // What the skill tree gives this run (SkillTreeManager.Bonus): taken as it starts, kept in its save.
    public SkillBonus Skills { get; private set; } = new SkillBonus();
    public float Shield { get; internal set; }
    public Bag Bag => _bag;
    public IReadOnlyList<RewardCard> Rewards => _rewards;
    // Bumped by every set of cards dealt, so the reward screen deals each one once.
    public int DealCount { get; private set; }
    public IReadOnlyDictionary<string, int> Mutations => _mutView;
    // Bumped whenever a mutation level changes, so views rebuild only then.
    public int MutationVersion { get; private set; }
    public RunStats Stats { get; private set; } = new RunStats();
    public RunEarnings Earned { get; private set; } = new RunEarnings();
    public bool Win { get; private set; }
    // This win opened Nightmare (chapter 5's: on every chapter) and says so: the result panel's NEW tile, and a reveal
    // queued for the menu. Only the first Nightmare a save opens, and any opened while the first-run guide holds that
    // reveal (GameOver); a later one opens unsaid.
    public bool AnnouncesHard { get; private set; }
    public float Time { get; private set; }
    // Left of the slime's way into the fight at FIGHT (the board goes, the slime comes down the screen and its items fly
    // out round it: BellyView, FieldView), then of the walk to the next tunnel that opens every wave after the first
    // (the field view plays it), one after the other (the user's call, 2026-12-16: both at once read as a glitch). The
    // wave waits for both: no foe comes and no item charges until the slime is there.
    public float DeployT { get; private set; }
    public float WalkT { get; private set; }
    // How far the way into the fight has come, 0..1 (1: done, or no wave started).
    public float Deployed => R.Combat.DeployTime > 0f ? 1f - DeployT / R.Combat.DeployTime : 1f;
    public float WaveT { get; internal set; }
    public bool PhoenixUsed { get; internal set; }
    // A merge took this item to the top star, or it is a new chapter's gift (ShowChapterGift): the run stands still
    // while the showcase shows it (HudShowcase), until
    // it closes (by itself once played; no tap skips it; CloseShowcase) and the item flies down into its place. Not saved:
    // a resumed run has it in place. With no showcase to close it (a bot run, a test) it closes itself when the
    // item's BannerHold runs out.
    public ItemInstance Showcase { get; private set; }
    // A chapter's gift being introduced (GiveChapterGift): in its place already but unseen there, until the HUD
    // shows it once the run has walked into its tunnel (ShowChapterGift). Not saved: a run continued from the save has it
    // in place.
    public ItemInstance ChapterGift { get; private set; }
    // No chapter's gift but the cheat's: the Bot Lab measures the runs as the tables make them, the same every batch.
    public bool ChapterGiftsOff { get; set; }
    // Longest the gift waits for the HUD (the walk in takes FieldView._arriveTime, 1.1 s): with no HUD to show it (a bot
    // run, a test) it comes down into its place then.
    private const float GiftWait = 5f;
    // The showcase is up: MimicGameManager steps nothing.
    public bool StandsStill => Showcase != null;
    public Enemy Boss { get; internal set; }

    // Presentation pulses the sim raises and decays (demo: G.shake / G.hurtFlash / G.mouthOpen).
    public float Shake;
    public float HurtFlash;
    public float MouthOpen;

    Rules R => Data.Rules;

    // The phase changed, or the run state the overlays show did (demo: G.emit('state')).
    public event Action StateChanged;
    // The save document changed and should be written.
    public event Action PersistRequested;
    // This run was continued from the save (an app closed mid-run), not started fresh.
    public bool Resumed { get; private set; }
    // This run's FIGHT press has already warned that the shelf's loot is sold with it (WarnShelf): once a run.
    public bool ShelfWarned { get; private set; }

    // The foes this wave sends (summons not counted), for the top bar's wave progress.
    public int WaveFoes => SpawnQueue.Count;

    // Foes still to come this wave plus those alive on the field (the HUD's "N left").
    public int FoesLeft
    {
        get
        {
            int n = SpawnQueue.Count - SpawnNext;
            foreach (var e in Combat.EnemyList) if (!e.Dead) n++;
            return n;
        }
    }

    private bool HoldsTreasureBuff()
    {
        foreach (var item in _bag.ItemList)
            if (item.Def.HasTag(ItemTags.Treasure) && item.Def.Passive.Val > 0f) return true;
        return false;
    }

    // A passive in the belly that gives crit chance (the Lucky Clover): Razor Gel has something to do.
    private bool HoldsCrit()
    {
        var bag = _bag.ItemList;
        for (int i = 0; i < bag.Count; i++) if (bag[i].Def.Passive.Stat == StatKind.Crit && bag[i].Def.Passive.Val > 0) return true;
        return false;
    }

    // A booster of one type only (its passive's ToTag, not ToAll: the Spellbook's Magic, the Bullseye's Ranged, the
    // Anvil's Melee) is not handed out while the belly holds no item it would buff: no Spellbook before a
    // Magic item (the user's call, 2026-11-12). New-item cards, foe drops and the starting gift ask it; an owned copy
    // never does. It allocates nothing (a drop rolls in a fight).
    internal bool BoostsNothing(ItemDef d)
    {
        var pv = d.Passive;
        if (!pv.IsPassive || pv.ToAll) return false;
        var bag = _bag.ItemList;
        for (int i = 0; i < bag.Count; i++) if (Bag.PassesTo(d, bag[i])) return false;
        return true;
    }

    // What a foe drops when none of its loot table may drop (LootManager.Roll): the items the chapter unlocks, less a
    // booster with nothing to boost. It allocates nothing.
    internal void Droppable(List<string> into)
    {
        into.Clear();
        var items = Data.Items;
        for (int i = 0; i < items.Count; i++)
        {
            var d = items[i];
            if (Offered(d)) into.Add(d.Id);
        }
    }

    // An item this run may bring in at random (a new-item card, a foe's fallback drop): one the chapter
    // unlocks (rarity > 0), not a booster with nothing to boost, not one the guided run keeps off (the Coin Pouch,
    // TutorialRuntime.KeepsItemOff). It allocates nothing.
    private bool Offered(ItemDef d) =>
        d.Rarity > 0 && Reached(d) && !BoostsNothing(d) && !TutorialRuntime.KeepsItemOff(this, d);

    // An item this run's chapter has brought in (ItemDef.Chapter <= ItemChapter). A foe's loot table holds the items of
    // every chapter it walks in (2026-12-17); it drops only these (LootManager.Roll).
    internal bool Reached(ItemDef d) => d.Chapter <= ItemChapter;

    // The chapter whose items (ItemDef.Chapter) this run brings in: its own, but chapter 1's Nightmare takes chapter 5's,
    // its first loop (the user's call, 2026-11-25: chapter 1's Nightmare has the items chapter 5's Nightmare has).
    private int ItemChapter => Hard && ChapterIndex == 0 && Data.Authored < Data.Chapters.Count ? Data.Authored : ChapterIndex;

    public int Mut(MutationId id) => _mut[(int)id];
    public int MutationLevel(string id) => _mutView.TryGetValue(id, out int lv) ? lv : 0;

    // ---- setup ----
    private void Setup(int chapterIndex, bool hard, RuneBonus runes, SkillBonus skills)
    {
        ChapterIndex = chapterIndex;
        // Nightmare plays the chapter uncut (chapter 1: all ten waves, Normal its first five).
        Chapter = Data.Chapters[chapterIndex].Played(hard);
        Hard = hard;
        Wave = 0;
        Runes = runes ?? new RuneBonus();
        Skills = skills ?? new SkillBonus();
        // The Max HP skill adds its points (SkillBonus.Health), then Life runes a share more (RuneBonus.Health).
        MaxHp = JsMath.Round((R.Mimic.Hp + Skills.Health) * (1f + Runes.Health));
        Hp = MaxHp;
        Shield = 0f;
        Bag.Prepare(R);
        Combat.ClearField();
        PhoenixUsed = false;
        Showcase = null;
        ChapterGift = null;
        Array.Clear(_mut, 0, _mut.Length);
        _mutView.Clear();
        MutationVersion++;
        SpawnQueue.Clear();
        SpawnNext = 0;
        DeployT = 0f;
        WalkT = 0f;
        WaveT = 0f;
        Combat.ClearT = 0f;
        Combat.BurpT = 0f;
        Boss = null;
        Shake = HurtFlash = MouthOpen = 0f;
        Stats = new RunStats();
        Earned = new RunEarnings();
        _rewards.Clear();
        Time = 0f;
        Win = false;
        Resumed = false;
        ShelfWarned = false;
        AnnouncesHard = false;
        _banked.Take(Stats);
        // The chapter's own start kit on Normal, else the rules' (ChapterDef.OwnKit: chapter 1's, 2026-11-13; its
        // Nightmare has the rules', 2026-11-23).
        foreach (var s in Chapter.KitBelly(R.Mimic, Hard)) Bag.Place(MakeItem(s.Id, 1), s.X, s.Y);
        // The Belly Slot skill: more of the belly open from the start, in the order the belly grows.
        if (Skills.BellyCells > 0) Bag.Grow(Skills.BellyCells, null);
        // The kit's loose items (StarterTray: the loot tray's until it went, 2026-12-15) wait on the shelf for the finger,
        // as a wave's loot does.
        var kitShelf = Chapter.KitTray(R.Mimic, Hard);
        for (int i = 0; i < kitShelf.Count; i++) Combat.Loot.Leave(MakeItem(kitShelf[i], 1), true);
        // The Start Items skill: a random common item (rarity 1) the run may bring in, each on the shelf.
        for (int i = 0; i < Skills.StartItems; i++)
        {
            _pool.Clear();
            foreach (var d in Data.Items) if (d.Rarity == 1 && Offered(d)) _pool.Add(d.Id);
            if (_pool.Count > 0) Combat.Loot.Leave(MakeItem(Rng.Pick(_pool), 1), true);
        }
    }

    public ItemInstance MakeItem(string id, int star) =>
        new ItemInstance(Data.Item(id), star, Rng.Next() * R.Combat.StartChargeMax);

    public void NewRun(int chapterIndex, bool hard)
    {
        // No rune manager or skill tree (the Bot Lab's rig): none of theirs.
        Setup(chapterIndex, hard, _ui.Runes != null ? _ui.Runes.Bonus() : null, _ui.Skills != null ? _ui.Skills.Bonus() : null);
        _ui.Chapters.CountRun();
        _ui.Chapters.Remember(chapterIndex, hard);
        GiveChapterGift(false);
        Phase = RunPhase.Prep;
        SaveRun();
        StateChanged?.Invoke();
        Feedback.Toast(ToastKind.RunStart, chapter: Chapter, value: hard ? 1 : 0);
        Feedback.Say(_ui.Chapters.Runs <= 1 ? SpeechKind.FirstRun : SpeechKind.RunStart);
    }

    // ---- the in-progress run save (written at the start of a prep phase) ----
    public void SaveRun()
    {
        if (Phase != RunPhase.Prep) return;
        _ui.Save.File.Run = PackRun(Chapter.Id, Wave);
        PersistRequested?.Invoke();
    }

    // The run as a save: its body, belly and shelf as they are, at `chapterId` and `wave`.
    private RunSave PackRun(string chapterId, int wave)
    {
        var r = new RunSave
        {
            Chapter = chapterId, Hard = Hard, Wave = wave, Hp = Hp, MaxHp = MaxHp,
            GrowIdx = Bag.GrowIdx, Stats = Stats, Earned = Earned,
            Runes = Runes, Skills = Skills,
        };
        foreach (var kv in _mutView) r.Mutations[kv.Key] = kv.Value;
        foreach (var it in Bag.ItemList) r.Items.Add(Pack(it));
        foreach (var f in Combat.FloorList)
        {
            var o = Pack(f.Item);
            if (o != null) o.Own = f.Own;
            r.Floor.Add(o);
        }
        Bag.SaveOpen(r.Open);
        return r;
    }

    private static ItemSave Pack(ItemInstance it) =>
        it == null ? null : new ItemSave { Id = it.Id, Star = it.Star, Rot = it.Rot, Gx = it.Gx, Gy = it.Gy };

    private ItemInstance Unpack(ItemSave o)
    {
        if (o == null) return null;
        var it = MakeItem(o.Id, o.Star);
        it.SetRot(o.Rot);
        return it;
    }

    public bool ResumeRun() => LoadRun(_ui.Save.File.Run);

    // Puts the saved run (SaveFile.Run) back, in its prep.
    private bool LoadRun(RunSave r)
    {
        if (r == null) return false;
        // A run its chapter cannot hold any more (a chapter 1 Normal run past wave 5, saved before chapter 1 was cut
        // to 5 waves) is dropped: the menu says so and offers PLAY.
        int chapter = Data.ChapterIndex(r.Chapter);
        if (Data.Chapters[chapter].Id != r.Chapter || r.Wave >= Data.Chapters[chapter].Played(r.Hard).Waves.Count)
        {
            _ui.Save.File.Run = null;
            PersistRequested?.Invoke();
            return false;
        }
        Setup(chapter, r.Hard, r.Runes, r.Skills);
        Resumed = true;
        Bag.Prepare(R);
        // Setup's kit lies on the shelf: the save says what is there.
        Combat.Loot.ClearFloor();
        Bag.LoadOpen(r.Open, r.GrowIdx);
        // An item on the 6x5 belly's fifth row (a save from before 2026-11-03) goes to the shelf, below.
        var spilled = new List<ItemInstance>();
        foreach (var o in r.Items)
        {
            var it = Unpack(o);
            if (it == null) continue;
            if (Bag.CanPlace(it, o.Gx, o.Gy)) Bag.Place(it, o.Gx, o.Gy);
            else spilled.Add(it);
        }
        Wave = r.Wave;
        Hp = r.Hp;
        MaxHp = r.MaxHp;
        foreach (var kv in r.Mutations) SetMutation(kv.Key, kv.Value);
        Stats = r.Stats ?? new RunStats();
        Earned = r.Earned ?? new RunEarnings();
        // A save from before the loot tray went (2026-12-15) may hold tray items: they wait on the shelf with the rest.
        foreach (var o in r.Tray)
        {
            var it = Unpack(o);
            if (it != null) Combat.Loot.Leave(it, true);
        }
        foreach (var it in spilled) Combat.Loot.Leave(it, true);
        foreach (var o in r.Floor) if (o != null) Combat.Loot.Leave(Unpack(o), o.Own);
        _banked.Take(Stats);
        Phase = RunPhase.Prep;
        StateChanged?.Invoke();
        Feedback.Toast(ToastKind.RunResumed, chapter: Chapter, value: Wave + 1);
        return true;
    }

    // Back to the menu (Home on the pause or the game-over panel): the run is dropped, not kept to continue (the
    // user's call, 2026-11-05). Coins and XP were paid as they came; only an app closed mid-run leaves a run to continue
    // (offered by the menu's resume popup).
    public void Quit()
    {
        Bank();
        Showcase = null;
        ChapterGift = null;
        Phase = RunPhase.Menu;
        _ui.Save.File.Run = null;
        PersistRequested?.Invoke();
        StateChanged?.Invoke();
    }

    // ---- waves ----
    public void StartWave()
    {
        if (Phase != RunPhase.Prep) return;
        var w = CurrentWave;
        Combat.Foes.Recycle();
        // The last wave's leftovers (the shelf) are sold with the FIGHT press.
        SellFloor();
        Combat.Loot.ClearFloor();
        SpawnQueue.Clear();
        SpawnNext = 0;
        int seq = 0;
        // The first-run guide's run comes at its own pace (TutorialRuntime.WaveTuning): every spawn time, so every gap, x pace.
        TutorialRuntime.WaveTuning(this, out _, out _, out float pace);
        foreach (var s in w.Spawns)
            for (int i = 0; i < s.N; i++)
                SpawnQueue.Add(new SpawnEntry { T = (s.T + i * s.Gap) * pace, Type = s.Type, HpMul = s.HpMul, Seq = seq++ });
        SpawnQueue.Sort((a, b) => a.T != b.T ? a.T.CompareTo(b.T) : a.Seq.CompareTo(b.Seq));
        Combat.Loot.BeginWave();
        DeployT = R.Combat.DeployTime;
        WalkT = Wave > 0 ? R.Combat.WalkTime : 0f;
        WaveT = 0f;
        Combat.ClearT = 0f;
        PhoenixUsed = false;
        Phase = RunPhase.Fight;
        foreach (var it in Bag.ItemList)
        {
            it.Charge = Math.Min(it.Charge, R.Combat.ChargeCapAtWaveStart);
            // The fight's damage ranking counts this wave's alone.
            it.Dealt = 0f;
        }
        // No "Wave n - name" toast (the user's call, 2026-11-16): the prep preview already showed the name.
        // ToastKind.WaveStart stays in the enum, the palette and HudMessages index by it.
        Feedback.Sound(Sfx.Wave);
        StateChanged?.Invoke();
    }

    // The FIGHT button's first press in a run while loot still lies on the shelf (it is sold with the press: SellFloor)
    // starts nothing; it warns (the user's call, 2026-12-17, in place of the button's "Recycle & Fight" flip): a toast
    // (ToastKind.ShelfSold), and the shelf's items hop straight up the screen (a merge's bounce, ShelfWarnHop high), left
    // to right over ShelfWarnRipple seconds. Once a run (Setup clears it, a continued run too): any later press starts
    // the wave. False when it did not warn.
    public const float ShelfWarnHop = 1f;
    public const float ShelfWarnRipple = 0.12f;

    public bool WarnShelf()
    {
        var floor = Combat.FloorList;
        if (Phase != RunPhase.Prep || ShelfWarned || floor.Count == 0) return false;
        ShelfWarned = true;
        int shown = BellyLayout.Shelved(floor.Count);
        for (int i = 0; i < shown; i++)
        {
            var it = floor[i].Item;
            if (it == null || it.InBanner || it.FromBanner) continue;
            float across = Math.Max(0f, Math.Min(1f, floor[i].ShelfX / LogicalFrame.Width));
            it.StartHop(across * ShelfWarnRipple, ShelfWarnHop, false);
        }
        Feedback.Toast(ToastKind.ShelfSold);
        return true;
    }

    // Each floor item still lying there at the FIGHT press turns into Loot.ShelfPrice(star) coins (the user's call,
    // 2026-11-04: the demo lost them). The ones the shelf showed fly their coins up from where they lay (FxKind.Sold,
    // HudCoinFly). The prep save forgets them and is written with the coins, so leaving mid-fight cannot sell them twice.
    private void SellFloor()
    {
        var floor = Combat.FloorList;
        int total = 0, shown = BellyLayout.Shelved(floor.Count);
        for (int i = 0; i < floor.Count; i++)
        {
            var it = floor[i].Item;
            if (it == null) continue;
            int coins = R.Loot.ShelfPrice(it.Star);
            if (coins <= 0) continue;
            total += coins;
            if (i < shown) Feedback.Sold(floor[i].ShelfX, floor[i].ShelfY, coins);
        }
        if (total <= 0) return;
        _ui.Coins.Add(total);
        Earned.Coins += total;
        _ui.Save.File.Run?.Floor.Clear();
        PersistRequested?.Invoke();
    }

    // A cleared wave's coins from the belly's Resource items (ItemStat.Coins: the Coin Pouch makes 1 / 2 / 4 / 8 / 16 by
    // star; the GD's sheet, 2026-11-19): to the wallet and the run, each item's flying up from it (FxKind.Paid,
    // HudCoinFly). Paid as the draft is taken (PickReward), when the reward overlay goes and the belly shows, or with
    // the win after the last wave, which has no draft; the save written with the pick or the win holds them, so a
    // run continued at its draft pays them once. The shelf's items make none.
    private void PayResources()
    {
        int total = 0;
        var bag = Bag.ItemList;
        for (int i = 0; i < bag.Count; i++)
        {
            var it = bag[i];
            int coins = JsMath.Round(it.Def.At(ItemStat.Coins, it.Star, R));
            if (coins <= 0) continue;
            total += coins;
            Feedback.Paid(it, coins);
        }
        if (total <= 0) return;
        _ui.Coins.Add(total);
        Earned.Coins += total;
    }

    // ---- banking run counters into the meta save (only the difference since the last bank) ----
    public void Bank()
    {
        var s = Stats;
        var b = _banked;
        foreach (var t in s.Met) _ui.Collection.SeeFoe(t);
        foreach (var kv in s.Foes)
        {
            int n = kv.Value - (b.Foes.TryGetValue(kv.Key, out int was) ? was : 0);
            if (n > 0) _ui.Collection.KillFoe(kv.Key, n);
        }
        foreach (var it in Bag.ItemList) _ui.Collection.NoteItem(it.Id, it.Star);
        _banked.Take(Stats);
    }

    // A kind the player has never had: not in the Encyclopedia (which notes the belly at each wave's end, Bank) and no
    // copy in the belly now. Its shelf items wear a "NEW" tag (ShelfView; the user's call, 2026-11-13), which goes once
    // one of them is taken into the belly.
    public bool IsNewItem(string id)
    {
        if (_ui.Collection.ItemBest(id) > 0) return false;
        var bag = Bag.ItemList;
        for (int i = 0; i < bag.Count; i++) if (bag[i].Id == id) return false;
        return true;
    }

    // A wave's or a win's pay with the Gold runes and the Gold Rush skill on it (RuneBonus.Coins, SkillBonus.Coins).
    private Reward Boost(Reward r) => new Reward(JsMath.Round(r.Coins * (1f + Runes.Coins + Skills.Coins)));

    private void Earn(Reward r)
    {
        _ui.Coins.Add(r.Coins);
        Earned.Coins += r.Coins;
    }

    internal void WaveClear()
    {
        if (Phase != RunPhase.Fight) return;
        Combat.ClearShots();
        foreach (var it in Bag.ItemList) { it.Stun = 0f; it.Sick = 0f; it.StopDash(); }
        Combat.Loot.SweepFloor();
        bool wasBoss = Chapter.Waves[Wave].IsBoss;
        Wave++;
        var r = Boost(_ui.Chapters.WaveReward(Chapter, Hard, Wave, wasBoss));
        Earn(r);
        Feedback.Float(FloatKind.Coins, R.Layout.W / 2f, 300f, r.Coins, Tint.Coins, true);

        var rec = _ui.Chapters.Best(Chapter, Hard);
        _unlockedBefore.Clear();
        foreach (var c in Data.Chapters) if (_ui.Chapters.Unlocked(c)) _unlockedBefore.Add(c);
        _ui.Chapters.SetBest(Chapter, Hard, Math.Max(rec.Wave, Wave), rec.Wins);
        foreach (var c in Data.Chapters)
        {
            if (_unlockedBefore.Contains(c) || !_ui.Chapters.Unlocked(c)) continue;
            Earned.Chapters.Add(c.Id);
            Feedback.Toast(ToastKind.ChapterUnlocked, chapter: c, value: Data.ChapterIndex(c.Id) + 1);
        }
        Bank();
        if (Wave >= WaveCount)
        {
            PayResources();
            GameOver(true);
            return;
        }

        _grown.Clear();
        Bag.Grow(R.Mimic.GrowPerWave, _grown);
        if (_grown.Count > 0) Feedback.PushCells(FxKind.Grow, _grown, Tint.Plain, 0);
        Hp = Math.Min(MaxHp, Hp + JsMath.Round(MaxHp * R.Combat.WaveHealFrac));
        RollReward();
        Phase = RunPhase.Reward;
        PersistRequested?.Invoke();
        StateChanged?.Invoke();
    }

    // ---- the reward draft: item cards + mutation cards ----
    private void RollReward()
    {
        DealCount++;
        _rewards.Clear();
        if (TutorialRuntime.Draft(_scripted)) { ScriptedDraft(); return; }
        var loot = R.Loot;
        for (int i = 0; i < R.Reward.ItemCards; i++)
        {
            // Starters (rarity 0) count too: a copy is the only way to merge them past the two a run starts with.
            // A copy is of an item at or under the star cap, at its own star, so it always has a twin to merge with (bug
            // 54, 2026-11-12: the copy of the best star was lowered to the cap, and a MERGE card merged with nothing).
            CollectOwned(_owned);
            int cap = loot.OwnedStarCap(Wave);
            for (int k = _owned.Count - 1; k >= 0; k--)
                if (_owned[k].Star >= R.Star.Max || _owned[k].Star > cap) _owned.RemoveAt(k);
            if (_owned.Count > 0 && Rng.Chance(loot.OwnedChance))
            {
                int top = 0;
                foreach (var it in _owned) top = Math.Max(top, it.Star);
                for (int k = _owned.Count - 1; k >= 0; k--) if (_owned[k].Star != top) _owned.RemoveAt(k);
                var pick = Rng.Pick(_owned);
                _rewards.Add(new RewardCard { Kind = RewardKind.Item, Id = pick.Id, Star = pick.Star, Owned = true });
                continue;
            }
            // A new-item card: any item the chapter unlocks, never a booster with nothing to boost (BoostsNothing).
            _pool.Clear();
            foreach (var d in Data.Items) if (Offered(d)) _pool.Add(d.Id);
            _weights.Clear();
            foreach (var x in _pool) _weights.Add(loot.RarityWeight(Data.Item(x).Rarity, Wave + 1));
            string id = _pool[Rng.WeightedIndex(_weights)];
            int star = Rng.Chance(loot.Star2Chance(Wave + 2)) ? 2 : 1;
            // A new item that happens to twin one owned merges too, so it is a MERGE card.
            _rewards.Add(new RewardCard { Kind = RewardKind.Item, Id = id, Star = star, Owned = OwnsTwin(id, star) });
        }
        _pool.Clear();
        foreach (var m in Data.Mutations)
        {
            if (m.Chapter > ChapterIndex) continue;
            if (MutationLevel(m.Id) >= m.Max) continue;
            if (m.NeedHurt > 0 && Hp / MaxHp > m.NeedHurt) continue;
            if (m.Id == "grow" && Bag.Full) continue;
            if (m.Id == "greed" && !HoldsTreasureBuff()) continue;
            // Gel Hammer boosts the War Hammer alone, which a chapter 1 Normal run starts without (ChapterDef.OwnKit, 2026-11-13).
            if (m.Id == "shark" && !Holds(ItemFiring.FistId, false)) continue;
            // Razor Gel does nothing while no hit can crit (no Bullseye and no Lucky Clover yet).
            if (m.Id == "critdmg" && CritChance <= 0f && !HoldsCrit()) continue;
            _pool.Add(m.Id);
        }
        Rng.Shuffle(_pool);
        while (_rewards.Count < R.Reward.Cards && _pool.Count > 0)
        {
            _rewards.Add(new RewardCard { Kind = RewardKind.Mutation, Id = _pool[_pool.Count - 1] });
            _pool.RemoveAt(_pool.Count - 1);
        }
        Rng.Shuffle(_rewards);
    }

    // The guided run's draft (TutorialRuntime.Draft), in its order: the guide's mutation cards (one at its top level
    // or unknown is left out), then new items up to Reward.Cards: items the chapter unlocks that the belly and the shelf
    // hold none of, at one star, by rarity as any new-item card.
    private void ScriptedDraft()
    {
        foreach (var id in _scripted)
        {
            if (_rewards.Count >= R.Reward.Cards) break;
            int k = Data.MutationIndex(id);
            if (k < 0 || MutationLevel(id) >= Data.Mutations[k].Max) continue;
            _rewards.Add(new RewardCard { Kind = RewardKind.Mutation, Id = id });
        }
        _pool.Clear();
        foreach (var d in Data.Items)
            if (Offered(d) && !Holds(d.Id, true))
                _pool.Add(d.Id);
        while (_rewards.Count < R.Reward.Cards && _pool.Count > 0)
        {
            _weights.Clear();
            foreach (var x in _pool) _weights.Add(Math.Max(0.01f, R.Loot.RarityWeight(Data.Item(x).Rarity, Wave + 1)));
            int pick = Rng.WeightedIndex(_weights);
            _rewards.Add(new RewardCard { Kind = RewardKind.Item, Id = _pool[pick], Star = 1 });
            _pool.RemoveAt(pick);
        }
    }

    // An item of this kind in the belly, and on the floor (the shelf) too if `floor`.
    private bool Holds(string id, bool floor)
    {
        var bag = Bag.ItemList;
        for (int i = 0; i < bag.Count; i++) if (bag[i].Id == id) return true;
        if (!floor) return false;
        var list = Combat.FloorList;
        for (int i = 0; i < list.Count; i++) if (list[i].Item != null && list[i].Item.Id == id) return true;
        return false;
    }

    public void PickReward(int index) => PickReward(index, 0f, 0f, 0f);

    // From the reward overlay: an item card's item flies onto the shelf out of the card's picture, centred at
    // (fromX, fromY) and fromBox px on its longer side, logical px (ItemInstance.StartFromCard); fromBox 0 puts it
    // there at once (bots, tests). On the shelf it waits for the finger like the wave's loot (the loot tray it went
    // into until 2026-12-15 is gone).
    public void PickReward(int index, float fromX, float fromY, float fromBox)
    {
        if (Phase != RunPhase.Reward || index < 0 || index >= _rewards.Count) return;
        // The wave's coins from the belly first, so an item this card brings makes none for a wave it missed.
        PayResources();
        var c = _rewards[index];
        if (c.Kind != RewardKind.Item) ApplyMutation(c.Id);
        else
        {
            var it = MakeItem(c.Id, c.Star);
            Combat.Loot.Leave(it, true);
            if (fromBox > 0f) it.StartFromCard(fromX, fromY, fromBox);
        }
        _rewards.Clear();
        Phase = RunPhase.Prep;
        SaveRun();
        StateChanged?.Invoke();
    }

    private void ApplyMutation(string id)
    {
        SetMutation(id, MutationLevel(id) + 1);
        var v = R.MutVal;
        switch (ParseMutation(id))
        {
            case MutationId.Grow:
                _grown.Clear();
                Bag.Grow(v.GrowCells, _grown);
                Feedback.PushCells(FxKind.Grow, _grown, Tint.Plain, 0);
                break;
            case MutationId.Hide: MaxHp += v.HideHp; Hp += v.HideHp; break;
            case MutationId.Nap: Hp = MaxHp; break;
        }
        Bag.Dirty = true;
    }

    private void SetMutation(string id, int level)
    {
        MutationVersion++;
        _mutView[id] = level;
        _mut[(int)ParseMutation(id)] = level;
    }

    private static MutationId ParseMutation(string id) => (MutationId)Enum.Parse(typeof(MutationId), id, true);

    // Takes the item out of the belly, if it is there.
    public void Detach(ItemInstance it)
    {
        if (it.InBag) Bag.Remove(it);
    }

    // First free spot that fits, trying all four rotations (bots, a chapter's gift, a thief's loot given back).
    public bool AutoPlace(ItemInstance it)
    {
        for (int r = 0; r < 4; r++)
        {
            for (int y = 0; y < Bag.Rows; y++)
                for (int x = 0; x < Bag.Cols; x++)
                    if (Bag.CanPlace(it, x, y)) { Bag.Place(it, x, y); return true; }
            if (!it.Def.Turns) break;
            it.SetRot(it.Rot + 1);
        }
        return false;
    }

    // ---- merging ----
    // Nothing merges into an item up in the evolve banner (its cells show empty meanwhile).
    public bool CanMerge(ItemInstance a, ItemInstance b) =>
        a != null && b != null && a != b && a.Id == b.Id && a.Star == b.Star && a.Star < R.Star.Max && b.Stun <= 0 && !b.InBanner;

    // Let go on another item, a held item trades places with it where both fit (BellyGestures.Swap; not in the demo, the
    // user's calls: 2026-11-05 a copy of itself, any star; 2026-11-11 any item). Twins that can merge merge instead
    // (checked first). A stoned item stays put, as a stoned twin takes no merge, and one up in the evolve banner.
    public bool CanSwap(ItemInstance held, ItemInstance other) =>
        held != null && other != null && held != other && other.Stun <= 0 && !other.InBanner;

    // Drop src onto dst: src is consumed, dst gains a star (evolving at EvolveAt).
    public bool TryMerge(ItemInstance src, ItemInstance dst)
    {
        if (!CanMerge(src, dst)) return false;
        Detach(src);
        Merge(dst);
        return true;
    }

    private void Merge(ItemInstance dst)
    {
        dst.SetStar(dst.Star + 1);
        dst.Charge = 1f;
        dst.Pop = 1.5f;
        Stats.Merges++;
        Bag.Dirty = true;
        // An evolution: the item goes up into the evolve banner (star 4) or the top star's showcase and comes down into
        // its place from there, where it lands with the evolution's rings and a boom (Land; the user's calls,
        // 2026-11-12: the banner's flight was the top star's, then went to star 4 when the top star got the showcase).
        bool evolve = dst.Star >= R.Star.EvolveAt, max = dst.Star == R.Star.Max;
        if (evolve) dst.StartFromBanner(max);
        // A booster a star up in the belly plays its boosts again, with what it gives now (the user's call, 2026-11-06);
        // an evolved one once it lands.
        else if (dst.InBag && dst.Def.Passive.IsPassive) Feedback.Boost(dst, true);
        // A light knock, and with a twin to merge with next, both bounce (the user's calls, 2026-11-06). An evolution
        // shakes nothing (the user's call, 2026-11-12).
        if (!evolve) Shake = Math.Max(Shake, MergeShake);
        CollectTwins(dst, _twins);
        if (_twins.Count > 0)
        {
            dst.StartHop(ItemInstance.HopDelay, 1f, false);
            for (int i = 0; i < _twins.Count; i++) _twins[i].StartHop(ItemInstance.HopDelay, 1f, false);
        }
        if (evolve)
        {
            Stats.Evolves++;
            Feedback.Banner(max ? BannerKind.EvolveMax : BannerKind.Evolve, dst);
            Feedback.Sound(Sfx.Evolve);
            Feedback.Say(max ? SpeechKind.EvolveMax : SpeechKind.Evolve);
            if (max)
            {
                Showcase = dst;
                StateChanged?.Invoke();
            }
            return;
        }
        Feedback.ItemFx(FxKind.MergeFx, dst);
        Feedback.Sound(Sfx.Merge);
        Feedback.Say(dst.Star == 3 ? SpeechKind.MergeStar3 : SpeechKind.Merge);
    }

    // What `it` could merge with right now (not in the demo): its twins (same item and star, neither stoned) that a
    // finger could bring together with it, in the belly, and in prep on the shelf; the shelf not while a
    // lesson keeps it shut (TutorialRuntime.AllowsShelf); while a lesson walks a merge, its twin alone
    // (TutorialRuntime.AllowsMerge). For the held item's merge lines (DragView) and a merge's bounce.
    public void CollectTwins(ItemInstance it, List<ItemInstance> into)
    {
        into.Clear();
        if (it == null || it.Stun > 0f) return;
        AddTwins(it, Bag.ItemList, into);
        if (Phase != RunPhase.Prep || !TutorialRuntime.AllowsShelf) return;
        var floor = Combat.FloorList;
        int n = BellyLayout.Shelved(floor.Count);
        for (int i = 0; i < n; i++)
            if (floor[i].State == FloorState.Floor && CanMerge(it, floor[i].Item) && TutorialRuntime.AllowsMerge(it, floor[i].Item))
                into.Add(floor[i].Item);
    }

    private void AddTwins(ItemInstance it, List<ItemInstance> items, List<ItemInstance> into)
    {
        for (int i = 0; i < items.Count; i++) if (CanMerge(it, items[i]) && TutorialRuntime.AllowsMerge(it, items[i])) into.Add(items[i]);
    }

    // ---- the stats bar's numbers (MimicStatsView; not in the demo) ----
    // What the belly's items add to the Mimic: their damage per shot and their DEF.
    public void BellyStats(out float attack, out float armor, out float heal)
    {
        attack = Combat.Items.BellyDamage();
        armor = Bag.Armor();
        heal = Combat.Items.BellyHeal();
    }

    // The same with `held` let go on the belly, for the bar while it is dragged (BellyGestures.BellyLanding): the held
    // item placed as `drop` says, a merge's twin a star up, and / or a swap's other item out of its belly cells and
    // perhaps on the held item's old ones. The drop is made, the buffs worked out and the numbers read, then all of it
    // is undone: the numbers are the ones the drop gives (the buffs its neighbours give and take included) and the belly
    // is left as it was, its items in their order. The held item's own DmgMul / SpdMul (none: it is out of the belly) are
    // put back too. False, with the numbers as they are, when it no longer lands there.
    public bool BellyStatsIf(ItemInstance held, in BellyDrop drop, out float attack, out float armor, out float heal) =>
        DropIf(held, drop, out attack, out armor, out heal, out _, out _);

    // The buffs the held item gets from its neighbours if let go now, worked out as BellyStatsIf does, for its info card
    // during the drag (BellyView.DrawInfo): where it lands, or, for a merge, the belly twin's a star up. 1 and 1 (no
    // buff) when it lands nowhere in the belly.
    public bool HeldBuffsIf(ItemInstance held, in BellyDrop drop, out float dmgMul, out float spdMul) =>
        DropIf(held, drop, out _, out _, out _, out dmgMul, out spdMul);

    private bool DropIf(ItemInstance held, in BellyDrop drop, out float attack, out float armor, out float heal, out float heldDmg, out float heldSpd)
    {
        var bag = Bag;
        var into = drop.Into;
        var other = drop.Other;
        heldDmg = heldSpd = 1f;
        if ((into == null && !drop.Lands && !drop.OtherLands) || (into != null && (!into.InBag || into == held)) ||
            (drop.Lands && held.InBag) || other == held || (drop.OtherLands && other == null))
        {
            BellyStats(out attack, out armor, out heal);
            return false;
        }
        bool dirty = bag.Dirty;
        int greed = Mut(MutationId.Greed), intoWas = into != null ? into.Star : 0;
        int rotWas = held.Rot, starWas = held.Star;
        float dmgMul = held.DmgMul, spdMul = held.SpdMul;
        // A swap's other item leaves its belly cells; the undo puts it back at its place in the belly's list.
        int otherRot = other != null ? other.Rot : 0, otherGx = -1, otherGy = -1, otherAt = -1;
        if (other != null && other.InBag)
        {
            otherGx = other.Gx;
            otherGy = other.Gy;
            otherAt = bag.IndexOf(other);
            bag.Remove(other);
        }
        bool lands = true;
        if (drop.Lands)
        {
            held.SetRot(drop.Rot);
            lands = bag.CanPlace(held, drop.Gx, drop.Gy);
            if (lands)
            {
                held.SetStar(drop.Star);
                bag.Place(held, drop.Gx, drop.Gy);
            }
        }
        if (lands && drop.OtherLands)
        {
            other.SetRot(drop.OtherRot);
            lands = bag.CanPlace(other, drop.OtherGx, drop.OtherGy);
            if (lands) bag.Place(other, drop.OtherGx, drop.OtherGy);
        }
        attack = armor = heal = 0f;
        if (lands)
        {
            if (into != null) into.SetStar(drop.IntoStar);
            bag.Recompute(greed);
            BellyStats(out attack, out armor, out heal);
            var got = into ?? (drop.Lands ? held : null);
            if (got != null)
            {
                heldDmg = got.DmgMul;
                heldSpd = got.SpdMul;
            }
            if (into != null) into.SetStar(intoWas);
        }
        if (drop.Lands && held.InBag) bag.Remove(held);
        held.SetRot(rotWas);
        held.SetStar(starWas);
        if (other != null)
        {
            if (other.InBag) bag.Remove(other);
            other.SetRot(otherRot);
            if (otherAt >= 0) bag.PlaceAt(other, otherGx, otherGy, otherAt);
        }
        bag.Recompute(greed);
        if (!lands) BellyStats(out attack, out armor, out heal);
        bag.Dirty = dirty;
        held.DmgMul = dmgMul;
        held.SpdMul = spdMul;
        return lands;
    }

    // ---- test hooks (editor cheats, tests) ----
    // Jump a prep phase to wave index `wave`, opening the cells the skipped waves would have grown.
    public void CheatJumpToWave(int wave)
    {
        if (Phase != RunPhase.Prep || wave <= Wave || wave >= WaveCount) return;
        Bag.Grow((wave - Wave) * R.Mimic.GrowPerWave, null);
        Wave = wave;
        SaveRun();
        StateChanged?.Invoke();
    }

    public void CheatHeal() => Hp = MaxHp;

    // The belly grows as a wave's end grows it (its unlock plays), without ending the wave.
    public void CheatGrow()
    {
        if (Phase != RunPhase.Prep || Bag.Full) return;
        _grown.Clear();
        Bag.Grow(R.Mimic.GrowPerWave, _grown);
        if (_grown.Count > 0) Feedback.PushCells(FxKind.Grow, _grown, Tint.Plain, 0);
        Bag.Dirty = true;
        SaveRun();
    }

    // Tools > Mimic > Cheats, the Designer: an item given by hand: onto the shelf in prep (it waits for the finger),
    // else into the belly's first free spot. False when the belly has no room.
    public bool CheatGive(ItemInstance it)
    {
        if (Phase != RunPhase.Prep) return AutoPlace(it);
        Combat.Loot.Leave(it, true);
        SaveRun();
        return true;
    }

    // ---- the top star's showcase ----
    // It closed (HudShowcase, through MimicGameManager): its item flies down into its place now, and the run goes on.
    public void CloseShowcase()
    {
        var it = Showcase;
        if (it == null) return;
        Showcase = null;
        it.BannerHold = 0f;
        StateChanged?.Invoke();
    }

    // ---- a chapter's gift (the user's calls, 2026-11-19 and 2026-11-20, from a reference video's "New Gear!" screen) ----
    // Every run of a chapter from chapter 2 on, either mode, is given the item its round names (ChapterDef.Gift: one
    // per round, the authored round, then each loop, from the chapter asset's Gifts), at star 1, into the belly's first
    // free spot (else the shelf) at once, so the prep save holds it. The first time an item is given
    // that way it is introduced (MetaSave.GiftsShown, kept at once): it waits up unseen (ItemInstance.InBanner) until
    // the run has walked into its tunnel, the HUD then shows it (ShowChapterGift, HudNewItem) and it comes down into
    // its place as a top star's item does (CloseShowcase, Land); with no HUD it comes down by itself once GiftWait runs
    // out (Settle). Every later gift of it comes in silently, already in its place. Chapter 1 (the tutorial's) never
    // gives one. cheat: any chapter, any time in prep, introduced again (this round's gift, else any item the run could
    // find). ChapterGiftsOff (the Bot Lab): none but the cheat's.
    private bool GiveChapterGift(bool cheat)
    {
        if ((ChapterIndex < 1 || ChapterGiftsOff) && !cheat) return false;
        string id = Chapter.Gift;
        if (id != null && !Data.HasItem(id)) id = null;
        if (id == null && cheat)
        {
            _pool.Clear();
            foreach (var d in Data.Items) if (d.Rarity > 0 && Reached(d)) _pool.Add(d.Id);
            if (_pool.Count > 0) id = Rng.Pick(_pool);
        }
        if (id == null) return false;
        var it = MakeItem(id, 1);
        _ui.Collection.NoteItem(it.Id, it.Star);
        if (!AutoPlace(it)) Combat.Loot.Leave(it, true);
        bool introduce = cheat || _ui.Save.Meta.GiftsShown.Add(id);
        if (!introduce) return true;
        it.StartFromBanner(true);
        it.BannerHold = GiftWait;
        ChapterGift = it;
        return true;
    }

    // Tools > Mimic > Cheats: this round's gift (else any item) now, introduced (the HUD shows it at once) without being
    // marked as introduced, to see its screen again.
    public void CheatChapterGift()
    {
        if (Phase != RunPhase.Prep || ChapterGift != null || Showcase != null) return;
        if (GiveChapterGift(true)) SaveRun();
    }

    // Tools > Mimic > Cheats: any item at random (every item in the data, whatever the chapter) taken to the top star as
    // a merge takes it there: a star below it into the belly's first free spot, then the top star's
    // evolution (Merge: the showcase, its flight down, its stomp). Null when there is no room, or in a showcase.
    public ItemInstance CheatTopStar()
    {
        if (Phase != RunPhase.Prep || ChapterGift != null || Showcase != null) return null;
        _pool.Clear();
        foreach (var d in Data.Items) _pool.Add(d.Id);
        if (_pool.Count == 0) return null;
        var it = MakeItem(Rng.Pick(_pool), R.Star.Max - 1);
        if (!AutoPlace(it)) return null;
        Merge(it);
        SaveRun();
        return it;
    }

    // The run has walked in (HudView, through MimicGameManager): the gift's own screen opens on it (HudNewItem, "NEW
    // ITEM!", with its own sounds) as Showcase, and the run stands still until it closes. A gift whose wait ran out, or a
    // run that has left its prep, shows nothing.
    public void ShowChapterGift()
    {
        var it = ChapterGift;
        ChapterGift = null;
        if (it == null || !it.InBanner || Phase != RunPhase.Prep) return;
        Showcase = it;
        Feedback.Banner(BannerKind.NewItem, it);
        StateChanged?.Invoke();
    }

    // ---- the fall ----
    // The Mimic's HP hit 0 in a fight (no Phoenix Tear left to save it): the run ends.
    internal void Fall()
    {
        Hp = 0f;
        GameOver(false);
    }

    // Tools > Mimic > Cheats: the run is won at once, as its last wave's end wins it (the waves left pay nothing): a full
    // result panel. False when there is no run to win.
    public bool CheatWin()
    {
        if (Phase != RunPhase.Prep && Phase != RunPhase.Fight && Phase != RunPhase.Reward) return false;
        Wave = WaveCount;
        PayResources();
        GameOver(true);
        return true;
    }

    // ---- the end ----
    internal void GameOver(bool win)
    {
        if (Phase == RunPhase.Over) return;
        Phase = RunPhase.Over;
        Win = win;
        AnnouncesHard = false;
        if (win)
        {
            var rec = _ui.Chapters.Best(Chapter, Hard);
            // A first Normal win of chapter 5 opens Nightmare on every chapter (ChapterManager.HardGate; chapter 4 from
            // 2026-11-20, 5 since the unlock table, 2026-12-04; with no gate, each chapter's first Normal win opens its
            // own). Said once (the user's call,
            // 2026-11-16: the reveal plays once): the save's first Nightmare, or, with no gate, one opened while the
            // first-run guide still holds the reveal (its second run winning chapter 2 too). Read before SetBest below
            // opens it.
            if (!Hard && rec.Wins == 0 && _ui.Chapters.OpensHard(Chapter)
                && (!_ui.Chapters.AnyHardOpen || TutorialRuntime.HoldsNightmare)) AnnouncesHard = true;
            // The menu reveals it: the skull flies onto the chapter's Nightmare toggle (MenuScreen.NextNews; several
            // waiting play as one, the furthest chapter's).
            if (AnnouncesHard) _ui.Account.AddNews(new NewsItem { Kind = NewsKind.Hard, Id = Chapter.Id });
            _ui.Chapters.SetBest(Chapter, Hard, Math.Max(rec.Wave, Wave), rec.Wins + 1);
            Earn(Boost(_ui.Chapters.WinReward(Chapter, Hard)));
            _ui.Chapters.SelectAfterWin(ChapterIndex, Hard);
            Feedback.Sound(Sfx.Win);
        }
        else Feedback.Sound(Sfx.Lose);
        Bank();
        _ui.Save.File.Run = null;
        PersistRequested?.Invoke();
        StateChanged?.Invoke();
    }

    // ---- the step ----
    public void Tick(float dt)
    {
        Time += dt;
        bool walking = DeployT > 0f || WalkT > 0f;
        if (DeployT > 0f) DeployT = Math.Max(0f, DeployT - dt);
        else if (WalkT > 0f) WalkT = Math.Max(0f, WalkT - dt);
        bool fighting = Phase == RunPhase.Fight && !walking;
        if (fighting) Combat.Tick(dt);
        else if (Bag != null && Bag.Dirty) Bag.Recompute(Mut(MutationId.Greed));
        if (Bag == null) return;
        // A merge's pop settles in every phase. ItemFiring settles it only for belly items while fighting (as the
        // demo); the demo's pop swelled a half-cell emoji, ours swells a picture that fills its tiles, so a pop
        // held through prep spills over the cells around it. A shelf twin merged into in prep too.
        // A merge's bounce and a swap's flight run out everywhere, in every phase.
        Settle(Bag.ItemList, dt, !fighting);
        var floor = Combat.FloorList;
        for (int i = 0; i < floor.Count; i++) Settle(floor[i].Item, dt, true);
        Shake = Math.Max(0f, Shake - dt * 30f);
        HurtFlash = Math.Max(0f, HurtFlash - dt);
        MouthOpen = Math.Max(0f, MouthOpen - dt * 4f);
    }

    private void Settle(List<ItemInstance> items, float dt, bool pop)
    {
        for (int i = 0; i < items.Count; i++) Settle(items[i], dt, pop);
    }

    // pop: its swell settles here too (ItemFiring settles a belly item's while fighting).
    private void Settle(ItemInstance it, float dt, bool pop)
    {
        if (it == null) return;
        if (pop && it.Pop > 0f) it.Pop = Math.Max(0f, it.Pop - dt * 3f);
        if (it.Hop > 0f) it.Hop = Math.Max(0f, it.Hop - dt);
        if (it.Stomp > 0f) it.Stomp = Math.Max(0f, it.Stomp - dt);
        // Up in the evolve banner its flight waits. The showcase's item waits there only in a run nobody plays: in the
        // game the run stands still until the player closes it.
        if (it.BannerHold > 0f)
        {
            it.BannerHold = Math.Max(0f, it.BannerHold - dt);
            if (it.BannerHold <= 0f && it == Showcase) CloseShowcase();
            else if (it.BannerHold <= 0f && it == ChapterGift) ChapterGift = null;
        }
        else if (it.Fly > 0f)
        {
            it.Fly = Math.Max(0f, it.Fly - dt);
            if (it.Fly > 0f) return;
            if (it.FromBanner) Land(it);
            else if (it.FromCard) Catch(it);
        }
    }

    // A reward card's item lands in its place: its picture pops (CardLandPop, as a shot's; a merge's is 1.5) with the
    // sound of an item put down.
    public const float CardLandPop = 1f;

    private void Catch(ItemInstance it)
    {
        it.FlyBox = 0f;
        it.Pop = CardLandPop;
        Feedback.Sound(Sfx.Place);
    }

    // An evolved item down from the evolve banner or the showcase drops into its place: the evolution's rings burst on
    // it, a boom, a light shake (EvolveLandShake); a booster in the belly plays its boosts again. A top-star item
    // stomps in and quakes the items round it (Quake).
    private void Land(ItemInstance it)
    {
        it.FromBanner = false;
        it.FromShowcase = false;
        if (!it.InBag && Phase != RunPhase.Prep) return;
        Shake = Math.Max(Shake, EvolveLandShake);
        Feedback.ItemFx(FxKind.Evolve, it);
        Feedback.Sound(Sfx.Boom);
        if (it.InBag && it.Def.Passive.IsPassive) Feedback.Boost(it, true);
        if (it.Star >= R.Star.Max) Quake(it);
    }

    // The top star's stomp (the user's call, 2026-12-07: "like an earthquake, it stomps down and the other items
    // bounce"): it is pressed into its cells and springs back (ItemInstance.Stomp), and every other item in the belly
    // bounces toward the camera, the nearest first and highest, the wave running out QuakeRipple a cell. Landed outside
    // the belly (the shelf), every belly item is QuakeFar cells off. A bounce, no shake.
    public const float QuakeDelay = 0.04f;
    public const float QuakeRipple = 0.05f;
    public const float QuakeHigh = 1.6f;
    public const float QuakeFalloff = 0.2f;
    public const float QuakeLow = 0.6f;
    public const float QuakeFar = 5f;

    private void Quake(ItemInstance it)
    {
        it.Stomp = ItemInstance.StompTime;
        it.Hop = 0f;
        var items = Bag.ItemList;
        for (int i = 0; i < items.Count; i++)
        {
            var o = items[i];
            if (o == it || o.InBanner || o.FromBanner) continue;
            float d = it.InBag ? Gap(it, o) : QuakeFar;
            o.StartHop(QuakeDelay + d * QuakeRipple, Math.Max(QuakeLow, QuakeHigh - d * QuakeFalloff), true);
        }
    }

    // Cells between two belly items: 0 side by side, 1 with one cell between (nearest cells, straight line).
    private static float Gap(ItemInstance a, ItemInstance b)
    {
        float best = float.MaxValue;
        for (int i = 0; i < a.Cells.Count; i++)
            for (int j = 0; j < b.Cells.Count; j++)
            {
                float dx = a.Gx + a.Cells[i].X - b.Gx - b.Cells[j].X, dy = a.Gy + a.Cells[i].Y - b.Gy - b.Cells[j].Y;
                best = Math.Min(best, dx * dx + dy * dy);
            }
        return Math.Max(0f, (float)Math.Sqrt(best) - 1f);
    }

    internal void CollectOwned(List<ItemInstance> into)
    {
        into.Clear();
        foreach (var it in Bag.ItemList) into.Add(it);
    }

    // An item of this id and star in the belly that a copy could merge into (a reward card's MERGE).
    private bool OwnsTwin(string id, int star)
    {
        if (star >= R.Star.Max) return false;
        var bag = Bag.ItemList;
        for (int i = 0; i < bag.Count; i++) if (bag[i].Id == id && bag[i].Star == star) return true;
        return false;
    }
}
