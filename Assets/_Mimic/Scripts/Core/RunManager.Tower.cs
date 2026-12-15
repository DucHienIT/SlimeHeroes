using System;
using System.Collections.Generic;

// The Tower's side of a run (the user's call, 2026-12-07; docs/Mimic/tower.md). A climb is one run: the belly and the tray open
// all the way with TowerRules.Kit in them (strong attack items, a star 5 the aim), then Picks sets of draft cards (one an
// item), then a prep, and a fight of ONE wave: the floor's, one boss and Foes other foes. Win it and the coins, the XP and the
// Equipment items it gives are paid and the floor is kept (TowerManager.Cleared); the run stands on the result panel (Phase
// Over, Win), from where the player goes on to the next floor with this build (TowerProceed, "Next Battle", free) or goes
// home (the climb is kept, saved as the next floor's prep, for "Next Dungeon", ContinueTowerRun). Only a NEW climb costs a
// ticket (NewTowerRun). A loss ends the climb; the floor stays what it was. The run's Chapter is the floor's own chapter (the authored one,
// all ten waves) and Wave the floor's wave in it, so the foes' mix, the drop bands, the draft's rarities and the wave's name
// read as in that chapter; how tough the foes are is the floor's alone (FloorHp / FloorDmg, in EnemyManager.ScaleOf).
public partial class RunManager
{
    // The Tower floor this run stands on (1-based), 0 in a chapter run.
    public int Floor { get; private set; }
    public bool IsTower => Floor > 0;
    // The opening draft's picks still to make, this one included (0 once it is over, and in a chapter run).
    public int PicksLeft { get; private set; }
    public int Picks => IsTower ? R.Tower.Picks : 0;
    // The floor was won and its result is up (Phase Over, Win): the climb can go on, or end.
    public bool TowerCleared { get; private set; }
    // A foe's HP and damage x these on this floor (EnemyManager.ScaleOf); 1 off the Tower.
    public float FloorHp => IsTower ? R.Tower.Hp(Floor) : 1f;
    public float FloorDmg => IsTower ? R.Tower.Dmg(Floor) : 1f;
    // A boss's HP on this floor is this x FloorHp, whichever boss it is (0: its own HP x FloorHp).
    public float BossHpRef => IsTower ? R.Tower.BossHpRef : 0f;
    // This floor's wave brings a boss.
    public bool FloorIsBoss => IsTower && Chapter != null && Wave < Chapter.Waves.Count && Chapter.Waves[Wave].IsBoss;
    // The floor's result is up and the next floor can be started (free, unless the rules charge a continue and there is no ticket).
    public bool CanProceed => TowerCleared && Phase == RunPhase.Over && Win && CanPayContinue;

    // A floor of a climb that is going costs TowerRules.ContinueTickets (0: free), whether it starts from Next Battle or from the
    // Tower popup's Next Dungeon.
    public bool CanPayContinue => R.Tower.ContinueTickets <= 0 || _ui.Tower.Tickets >= R.Tower.ContinueTickets;
    private bool PayContinue() => R.Tower.ContinueTickets <= 0 || _ui.Tower.TrySpend(R.Tower.ContinueTickets);

    // Next Dungeon is on offer: a climb lives, and it is either in a saved prep (nothing to pay: that floor was paid for) or at a
    // floor's result with the continue payable. What it costs is ContinueCost.
    public bool CanContinueClimb => _ui.Tower.HasClimb && (_ui.Tower.ClimbAtPrep || CanPayContinue);
    public int ContinueCost => _ui.Tower.ClimbAtPrep ? 0 : R.Tower.ContinueTickets;
    // The coins the climb had earned when the floor began: the game-over x2 doubles what is earned past it, and the result shows
    // only that (FloorCoins). 0 in a chapter run.
    public int DoubleMark { get; private set; }
    // What the climb held when this floor began (MarkFloor), so the result shows the floor's own pay and stats and not the climb's
    // whole total: a gear tile for every floor would add a row to the result's grid every five floors and push its buttons off
    // the screen, and "Floor 8 cleared!" over the stats of floors 1 to 8 reads wrong.
    private int _floorGear;
    private int _floorBlueprints;
    private int _floorXp;
    private readonly RunStats _floorStats = new RunStats();

    // This floor's coins: what it paid and what its shelf sold for (a chapter run: all it has earned).
    public int FloorCoins => Earned.Coins - DoubleMark;
    // This floor's XP (0 unless TowerRules.XpBase / XpPerFloor are raised).
    public int FloorXp => Earned.Xp - _floorXp;
    // Earned.Equipment from this index on came from this floor (0 in a chapter run).
    public int FloorGearFrom => _floorGear;
    // Earned.Blueprints from this index on came from this floor (every other floor pays them).
    public int FloorBlueprintsFrom => _floorBlueprints;

    // A floor begins (a new climb, a floor going on, a climb carried on): what the climb has earned and done so far is the mark.
    private void MarkFloor()
    {
        DoubleMark = Earned.Coins;
        _floorGear = Earned.Equipment.Count;
        _floorBlueprints = Earned.Blueprints.Count;
        _floorXp = Earned.Xp;
        var s = Stats;
        var m = _floorStats;
        m.Kills = s.Kills;
        m.Eaten = s.Eaten;
        m.Spits = s.Spits;
        m.Bosses = s.Bosses;
        m.Merges = s.Merges;
        m.Evolves = s.Evolves;
        m.Stolen = s.Stolen;
        m.Lost = s.Lost;
    }

    // The counters the result panel shows: a Tower floor's own, a chapter run's whole. A new object on a Tower floor: asked for when
    // the result is drawn, never in a fight step.
    public RunStats ResultStats()
    {
        if (!IsTower) return Stats;
        var s = Stats;
        var m = _floorStats;
        return new RunStats
        {
            Kills = s.Kills - m.Kills,
            Eaten = s.Eaten - m.Eaten,
            Spits = s.Spits - m.Spits,
            Bosses = s.Bosses - m.Bosses,
            Merges = s.Merges - m.Merges,
            Evolves = s.Evolves - m.Evolves,
            Stolen = s.Stolen - m.Stolen,
            Lost = s.Lost - m.Lost,
        };
    }

    // The wave this floor sends, built when the floor is set (CurrentWave).
    private WaveDef _towerWave;
    // The next fight follows a "Next Battle": the Mimic walks to its tunnel even on a chapter's first wave (StartWave).
    private bool _towerWalk;

    // The authored chapter's whole round: the Tower plays all ten waves of chapter 1, not the five of its first round.
    private ChapterDef TowerChapter(int chapterIndex)
    {
        var ch = Data.Chapters[chapterIndex];
        return ch.Uncut ?? ch;
    }

    // What a floor sends: the chapter wave's normal lines scaled to TowerRules.Foes foes in all (each line keeps at least one;
    // times and gaps divided by SpawnSpeed, so the wave comes that much faster than the chapter's), and ONE boss, the chapter's next one from this wave on
    // (the wave's own on a boss wave), BossDelay seconds after the last of them comes. A new WaveDef; the chapter's is
    // not touched.
    private WaveDef BuildFloorWave(WaveDef src)
    {
        var t = R.Tower;
        int normal = 0;
        foreach (var s in src.Spawns) if (!Data.Enemy(s.Type).Boss) normal += s.N;
        float k = normal <= 0 ? 1f : t.Foes / (float)normal;
        string boss = PickBoss(Floor, src, Chapter, Wave);
        float speed = Math.Max(0.1f, t.SpawnSpeed);
        // A chapter's boss wave is named for its own boss ("BOSS: Paladin of Light"); the floor's boss is whichever the rotation deals,
        // so the name follows it.
        string name = src.IsBoss && boss != null && boss != src.Boss ? "BOSS: " + Data.Enemy(boss).Name : src.Name;
        var w = new WaveDef { Name = name, Boss = boss };
        float end = 0f;
        foreach (var s in src.Spawns)
        {
            if (Data.Enemy(s.Type).Boss) continue;
            int n = Math.Max(1, JsMath.Round(s.N * k));
            float gap = (n <= 1 ? 0f : s.N > 1 ? s.Gap * (s.N - 1) / (n - 1) : 1f) / speed;
            w.Spawns.Add(new SpawnDef { T = s.T / speed, Type = s.Type, N = n, Gap = gap, HpMul = 1f });
            end = Math.Max(end, s.T / speed + (n - 1) * gap);
        }
        if (boss != null) w.Spawns.Add(new SpawnDef { T = end + t.BossDelay, Type = boss, N = 1, Gap = 0f, HpMul = 1f });
        return w;
    }

    private readonly List<string> _bossPool = new List<string>(8);

    // The floor's boss (the user's call, 2026-12-14: they rotate early, two floors apiece, not a chapter's ten floors at a time): the
    // bosses of the chapters the Tower opens after (TowerRules.AfterChapter, 4: the Paladin of Light, the Legendary Hero, the
    // Crystal Golem, the Drill King, the Ancient Lich, the Death Knight, the Dragon Huntress and the Dragonslayer; after chapter 3
    // the last two are not there), chapter by chapter, each chapter's in wave order, take FloorsPerBoss floors each, round and
    // round: floors 1-2 the Paladin, 3-4 the Hero, 5-6 the Golem, ... 13-14 the Huntress, 15-16 the Dragonslayer, 17-18 the
    // Paladin again. Every one is a boss of a
    // chapter the player has won, so the Bestiary is not asked (chapter 1's Hero is its wave 10, which Normal never plays: asking
    // dealt a player who opened the Tower on Normal the Paladin on every floor of 1-10). TowerRules.BossPool names the bosses, and
    // their order, instead. With none to choose from, the chapter's own boss for this wave stands in.
    private string PickBoss(int floorNo, WaveDef src, ChapterDef chapterOfFloor, int waveOfFloor)
    {
        var t = R.Tower;
        int floor = Math.Max(1, floorNo);
        _bossPool.Clear();
        if (t.BossPool.Count > 0)
        {
            for (int i = 0; i < t.BossPool.Count; i++)
            {
                string id = t.BossPool[i];
                if (IsBossId(id) && !_bossPool.Contains(id)) _bossPool.Add(id);
            }
        }
        else
        {
            int open = Math.Min(Math.Max(1, t.AfterChapter), Data.Chapters.Count);
            for (int c = 0; c < open; c++)
            {
                var chapter = Data.Chapters[c];
                var waves = (chapter.Uncut ?? chapter).Waves;
                for (int w = 0; w < waves.Count; w++)
                {
                    string id = waves[w].Boss;
                    if (!string.IsNullOrEmpty(id) && !_bossPool.Contains(id)) _bossPool.Add(id);
                }
            }
        }
        if (_bossPool.Count == 0) return src.IsBoss ? src.Boss : NextBoss(chapterOfFloor, waveOfFloor);
        return _bossPool[(floor - 1) / Math.Max(1, t.FloorsPerBoss) % _bossPool.Count];
    }

    private bool IsBossId(string id)
    {
        var enemies = Data.Enemies;
        for (int i = 0; i < enemies.Count; i++) if (enemies[i].Id == id) return enemies[i].Boss;
        return false;
    }

    // The boss floor `floor` will have, with no climb going (the Tower popup shows it): what the floor's wave will send.
    public string BossOfFloor(int floor)
    {
        var chapter = TowerChapter(R.Tower.ChapterOf(floor));
        int wave = TowerWave(floor, chapter);
        return PickBoss(floor, chapter.Waves[wave], chapter, wave);
    }

    // Floor `floor` is one of the chapter's own boss waves (every 5th): the floors that pay BossItems, their own rarity weights and BossMul of XP (which the Tower does not pay); coins are the same.
    public bool IsBossFloor(int floor)
    {
        var chapter = TowerChapter(R.Tower.ChapterOf(floor));
        return chapter.Waves[TowerWave(floor, chapter)].IsBoss;
    }

    // The boss of the chapter's next boss wave from wave `from` on (else the last one before it), or null.
    private static string NextBoss(ChapterDef ch, int from)
    {
        for (int i = from; i < ch.Waves.Count; i++) if (ch.Waves[i].IsBoss) return ch.Waves[i].Boss;
        for (int i = Math.Min(from, ch.Waves.Count - 1); i >= 0; i--) if (ch.Waves[i].IsBoss) return ch.Waves[i].Boss;
        return null;
    }

    private int TowerWave(int floor, ChapterDef chapter) => Math.Min(R.Tower.WaveOf(floor), Math.Max(0, chapter.Waves.Count - 1));

    // A new climb from the floor the save stands on: pays a ticket (false, nothing done, with none or while the Tower is
    // shut), lays the kit out and opens the draft.
    public bool NewTowerRun()
    {
        var tower = _ui.Tower;
        // A living climb is not overwritten: it carries on (ContinueTowerRun) until it dies.
        if (!tower.IsOpen || tower.HasClimb || !tower.TrySpend()) return false;
        int floor = tower.Floor;
        Setup(R.Tower.ChapterOf(floor), false, _ui.Equipment.Apply(_ui.Talents.Effects()), floor);
        _ui.Chapters.CountRun();
        _ui.Quests.Bump("runs", 1);
        PicksLeft = R.Tower.Picks;
        if (PicksLeft > 0)
        {
            RollReward();
            Phase = RunPhase.Reward;
        }
        else
        {
            Phase = RunPhase.Prep;
            SaveRun();
        }
        StateChanged?.Invoke();
        Feedback.Say(SpeechKind.RunStart);
        return true;
    }

    // A kit item's star: 1 to the star before the evolution's (a star that evolves is made by a merge, which plays it).
    private int KitStar(TowerKitItem k) => Math.Max(1, Math.Min(k.Star, R.Star.EvolveAt - 1));

    private readonly List<string> _kitPool = new List<string>(16);

    // The weapons a kit slot may be dealt now: the attack items the player has collected in the Encyclopedia (CollectionManager.
    // ItemBest > 0), those KitPool names or, with no list, every one of rarity 1 to KitMaxRarity. With fewer than the kit has
    // slots, the first chapter's weapons are in the pool too, so a kit is always a full one.
    private void FillKitPool()
    {
        var t = R.Tower;
        var collection = _ui.Collection;
        _kitPool.Clear();
        if (t.KitPool.Count > 0)
        {
            foreach (var id in t.KitPool)
                if (Data.HasItem(id) && KitWeapon(Data.Item(id), t) && collection.ItemBest(id) > 0 && !_kitPool.Contains(id)) _kitPool.Add(id);
        }
        else
        {
            foreach (var d in Data.Items) if (KitWeapon(d, t) && collection.ItemBest(d.Id) > 0) _kitPool.Add(d.Id);
        }
        if (_kitPool.Count >= Math.Max(1, t.Kit.Count)) return;
        foreach (var d in Data.Items) if (d.Chapter <= 0 && KitWeapon(d, t) && !_kitPool.Contains(d.Id)) _kitPool.Add(d.Id);
    }

    // An attack item of the kit's rarities (not the starter Fang, not the epic Holy Bell).
    private static bool KitWeapon(ItemDef d, TowerRules t) => d.Act.HitsFoes && d.Rarity >= 1 && d.Rarity <= t.KitMaxRarity;

    // The weapon of each kit slot for a new climb: a slot's own Id, else the next of the pool (FillKitPool) in a shuffled order that
    // no other slot has, the draw made again (up to 24 times) while the kit's cells pass KitMaxCells. A pool with fewer weapons
    // than slots repeats them. `ids` is parallel to the kit; nothing is drawn for a slot whose item does not exist.
    private string[] DrawKit(List<TowerKitItem> kit)
    {
        var t = R.Tower;
        FillKitPool();
        var ids = new string[kit.Count];
        for (int attempt = 0; attempt < 24; attempt++)
        {
            Rng.Shuffle(_kitPool);
            int next = 0, cells = 0;
            for (int i = 0; i < kit.Count; i++) ids[i] = Data.HasItem(kit[i].Id) ? kit[i].Id : null;
            for (int i = 0; i < kit.Count; i++)
            {
                if (ids[i] == null && !string.IsNullOrEmpty(kit[i].Id)) continue;
                if (ids[i] == null && _kitPool.Count > 0)
                {
                    // the next weapon of the pool no slot has yet
                    for (int tries = 0; tries < _kitPool.Count; tries++)
                    {
                        string pick = _kitPool[next++ % _kitPool.Count];
                        if (Array.IndexOf(ids, pick) < 0 || tries == _kitPool.Count - 1) { ids[i] = pick; break; }
                    }
                }
                if (ids[i] != null) cells += Data.Item(ids[i]).Shape.Count * (kit[i].Belly + kit[i].Tray);
            }
            if (cells <= t.KitMaxCells) break;
        }
        return ids;
    }

    // The kit: each slot's weapon (DrawKit), its Belly copies in the belly's first free spots, its Tray copies in the tray; a
    // copy with no room waits on the floor, where prep's shelf shows it.
    private void GiveTowerKit()
    {
        var kit = R.Tower.Kit;
        var ids = DrawKit(kit);
        for (int i = 0; i < kit.Count; i++)
        {
            var k = kit[i];
            string id = ids[i];
            if (id == null) continue;
            for (int n = 0; n < k.Belly; n++)
            {
                var it = MakeItem(id, KitStar(k));
                if (!AutoPlace(it) && !AddToTray(it)) Combat.Loot.Leave(it);
            }
            for (int n = 0; n < k.Tray; n++)
            {
                var it = MakeItem(id, KitStar(k));
                if (!AddToTray(it) && !AutoPlace(it)) Combat.Loot.Leave(it);
            }
        }
    }

    // A Tower floor's foe died (LootManager.RollDrops): it drops coins and no items (TowerRules.DropItems off, the user's call,
    // 2026-12-09). Paid at once, into the wallet and the floor's coins (FloorCoins, so the result and the top bar count them), and
    // the number floats up from where the foe fell. Nothing is saved here: the climb's save is dropped from the fight on, and a
    // wave's end banks them.
    internal void TowerFoeCoins(Enemy e)
    {
        int coins = JsMath.Round(R.Tower.FoeCoins(Floor, e.Def.Boss) * (1f + Talents.Purse));
        if (coins <= 0) return;
        _ui.Coins.Add(coins);
        Earned.Coins += coins;
        Feedback.Float(FloatKind.Coins, e.X, e.Y - e.Def.R - 8f, coins, Tint.Coins, e.Def.Boss);
    }

    // The floor's wave is cleared (WaveClear): its pay, the floor kept, and the result up.
    private void TowerWon()
    {
        var t = R.Tower;
        bool boss = FloorIsBoss;
        int coins = JsMath.Round(t.Coins(Floor) * (1f + Talents.Purse));
        int xp = JsMath.Round(t.Xp(Floor, boss));
        var ups = Earn(new Reward(coins, xp));
        Feedback.Float(FloatKind.Coins, R.Layout.W / 2f, 300f, coins, Tint.Coins, true);
        if (ups.Count > 0) Feedback.Toast(ToastKind.LevelUp, value: ups[ups.Count - 1]);
        _ui.Equipment.GrantTower(boss, Rng, Earned.Equipment);
        _ui.Equipment.GrantBlueprints(t.BlueprintsOf(Floor), Rng, Earned.Blueprints);
        _ui.Tower.Cleared(Floor);
        _ui.Quests.Bump("waves", 1);
        PayResources();
        Bank();
        Phase = RunPhase.Over;
        Win = true;
        TowerCleared = true;
        AnnouncesHard = false;
        Doubled = false;
        Feedback.Sound(Sfx.Win);
        // The climb lives on (the user's call, 2026-12-09: the build stays until death): saved as the next floor's prep, so Home
        // here and the Tower popup's Next Dungeon, or the app closed, carry on with it.
        SaveClimb();
        PersistRequested?.Invoke();
        StateChanged?.Invoke();
    }

    // The climb at a floor's result, as the prep of the next floor, in its own slot.
    private void SaveClimb()
    {
        int next = Floor + 1;
        int chapterIndex = R.Tower.ChapterOf(next);
        var chapter = TowerChapter(chapterIndex);
        var save = PackRun(chapter.Id, TowerWave(next, chapter), next);
        save.TowerResult = true;
        _ui.Save.File.Tower = save;
    }

    // On from the result to the next floor, with the build as it is ("Next Battle"): free, or ContinueTickets if the rules charge
    // it (false, nothing done, with too few). It heals as a wave's end does, the field is cleared at the FIGHT press as any
    // wave's is, and the fight starts at once (FightAtOnce).
    public bool TowerProceed()
    {
        if (!TowerCleared || Phase != RunPhase.Over || !Win) return false;
        if (!PayContinue()) return false;
        int floor = Floor + 1;
        ChapterIndex = R.Tower.ChapterOf(floor);
        Floor = floor;
        Chapter = TowerChapter(ChapterIndex);
        Wave = TowerWave(floor, Chapter);
        _towerWave = BuildFloorWave(Chapter.Waves[Wave]);
        TowerCleared = false;
        Win = false;
        Doubled = false;
        MarkFloor();
        Boss = null;
        Hp = Math.Min(MaxHp, Hp + JsMath.Round(MaxHp * R.Combat.WaveHealFrac));
        BeginFloor();
        return true;
    }

    // The Tower popup's "Next Dungeon" (the user's call, 2026-12-09): the living climb in SaveFile.Tower carries on with its
    // build: false, nothing done, with none, with the Tower shut, or (a climb at a floor's result) with too few tickets if the
    // rules charge a continue.
    //  - Saved at a floor's RESULT (SaveClimb, TowerResult): the next floor is started as Next Battle would have: paid for
    //    (ContinueTickets, free by default), healed as a floor's end heals, and fought at once with FightAtOnce.
    //  - Saved in a PREP (after the picks, or a floor going on with FightAtOnce off): that floor was paid and healed already,
    //    and its prep is still to be played (the kit, the shelf, FIGHT): it is put back as it was, and nothing more happens.
    public bool ContinueTowerRun()
    {
        var r = _ui.Save.File.Tower;
        if (r == null || !r.Tower || !_ui.Tower.IsOpen) return false;
        bool onward = r.TowerResult;
        if (onward && !CanPayContinue) return false;
        if (!LoadRun(r)) return false;
        if (!onward) return true;
        PayContinue();
        Hp = Math.Min(MaxHp, Hp + JsMath.Round(MaxHp * R.Combat.WaveHealFrac));
        BeginFloor();
        return true;
    }

    // A floor of a going climb begins: the fight at once, the Mimic walking to its tunnel first (FightAtOnce), or its prep.
    private void BeginFloor()
    {
        Phase = RunPhase.Prep;
        _towerWalk = true;
        if (R.Tower.FightAtOnce)
        {
            StartWave();
            return;
        }
        SaveRun();
        StateChanged?.Invoke();
    }
}
