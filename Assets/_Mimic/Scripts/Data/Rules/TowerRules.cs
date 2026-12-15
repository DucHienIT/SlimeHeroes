using System;
using System.Collections.Generic;

// The Tower (the user's call, 2026-12-07; TowerManager, RunManager.Tower): one wave a floor, floor after floor. A climb is
// a run on a fresh kit of strong attack items (Kit; a star 5 item the aim) and three draft picks; the floor reached is kept,
// the build is not (a loss ends the climb, a win may go on to the next floor). A floor is ONE boss and Foes other foes, about
// what the last wave of chapters 3 and 4 sends. Its foes are the chapters' (floors 1-10 chapter 1's, 11-20 chapter 2's ... up
// to chapter 4, then round again); how tough they are is the floor's alone: HP x Hp(floor) and damage x Dmg(floor) of what
// Enemies.asset says, bosses too, starting below chapter 1's (the Tower opens after chapter 4) and growing every floor. A
// ticket pays for a NEW climb (the floors of a going climb are free, ContinueTickets); one comes every TicketMinutes, up to
// MaxTickets. After a win the player takes the next battle (the fight starts at once, FightAtOnce) or goes home and carries on
// later (Next Dungeon). A win pays coins that grow with the floor and a random Equipment item (the upgrade material), no XP.
// A draft's owned-copy cards go up to PickStarCap, so a star 3 item can be offered another star 3 copy.
// Not the demo's: config.json has none (Import Config is gone, the assets are the source of truth). The asset has no Tower
// block until it is saved from the Inspector; until then these are the numbers.
[Serializable]
public class TowerRules
{
    // 1-based: the Tower opens once this chapter is won on Normal (4, the user's call, 2026-12-14: its Modes button shows locked with
    // "Unlocks after beating Chapter 4" until then; 3 until then, with Quests and AFK). 0 = from the start.
    public int AfterChapter = 4;
    // A ticket every this many minutes (8 h), up to MaxTickets stored. A new save starts with them all. A new climb costs one.
    public int TicketMinutes = 480;
    public int MaxTickets = 3;
    // Free tickets a player can take by watching a rewarded video, a UTC day (the user's call, 2026-12-14); the number still
    // to take shows on the Free Ticket button. 0 = none.
    public int AdTicketsPerDay = 2;
    // The chapters the floors take their waves from (1 to this many, then round again) and the floors each one gives
    // (its own waves: ten, bosses at 5 and 10).
    public int Chapters = 4;
    public int FloorsPerChapter = 10;
    // Draft picks a climb opens with, each a set of the Reward rules' cards (one of them an item).
    public int Picks = 3;
    // A foe's HP and damage (a boss's too) on floor f, as multiples of Enemies.asset's own: Base + PerFloor x (floor - 1). They
    // replace the chapter's HpMul / DmgMul and its wave-by-wave growth. Chapter 1's own foes are x0.5 HP and x0.6 damage at its
    // first wave and about x1.7 / x1.2 at its tenth, chapter 4's last waves x2.0 / x1.6: floor 1 is easier than chapter 1, and
    // about floor 5 meets chapter 4's last waves in HP and floor 6 in damage. The user's call, 2026-12-09: the Tower opens late, to
    // a build far past chapter 1's, so the first curve (0.3 + 0.08 a floor HP, 0.35 + 0.04 damage) was too easy; the rates were
    // raised so that floor 5 had the old floor 10 (0.3 / 0.18, 0.35 / 0.09), and then, still too easy, HP and damage were doubled
    // again: floor 5 is x2.04 HP / x1.42 damage, a boss of 2448.
    public float HpBase = 0.6f;
    public float HpPerFloor = 0.36f;
    public float DmgBase = 0.7f;
    public float DmgPerFloor = 0.18f;
    // A won floor's coins and XP: Base + PerFloor x (floor - 1), x the Purse talent as a wave's. Coins are the same on a boss floor (every 5th)
    // as on any other (the user's call, 2026-12-14: they were x BossMul, and the floor after a 5th paid less than it); XP, which the Tower
    // does not pay, is x BossMul there.
    // 120 + 30 per floor (the user's call, 2026-12-14; it was 60 + 10).
    public float CoinsBase = 120f;
    public float CoinsPerFloor = 30f;
    // 0: the Tower pays no XP (the user's call, 2026-12-09: coins that grow and a random material).
    public float XpBase = 0f;
    public float XpPerFloor = 0f;
    // The boss floor's XP multiplier: XP only, not coins.
    public float BossMul = 2f;
    // Equipment items a won floor gives (the upgrade material: three merge into the next rarity), each by these weights over
    // the rarities, Common first.
    public int Items = 1;
    public int BossItems = 2;
    public List<float> RarityWeights = new List<float> { 80f, 20f };
    public List<float> BossRarityWeights = new List<float> { 0f, 70f, 30f };
    // Upgrade material (the user's call, 2026-12-14): blueprints, what levelling an Equipment item up costs besides coins, every
    // BlueprintEvery floors (2: floors 2, 4, 6, ...; 0: none), each blueprint of a slot's type at random, as a won chapter run's. The n-th
    // such floor (n = floor / BlueprintEvery, from 1) pays Blueprints[n - 1]: 1, 1, then 2 x3, 4 x3, 6 x3, 8 x3, 10 x3 (floors 2 to 34).
    // Past the list's end the last count goes on growing, BlueprintStep more every BlueprintStepEvery paying floors (the user's call,
    // 2026-12-14: +2 every 3, so 12 x3 from floor 36, 14 x3, 16 x3, ...); a step of 0 holds the last count instead.
    public int BlueprintEvery = 2;
    public List<int> Blueprints = new List<int> { 1, 1, 2, 2, 2, 4, 4, 4, 6, 6, 6, 8, 8, 8, 10, 10, 10 };
    public int BlueprintStep = 2;
    public int BlueprintStepEvery = 3;
    // What a dead foe leaves (the user's call, 2026-12-09: no items on a Tower floor, a foe that would have dropped something drops
    // coins). With DropItems off a normal foe pays FoeCoinBase + FoeCoinPerFloor x (floor - 1) coins the moment it dies, a boss
    // x BossCoinMul of that, x the Purse talent as a won floor's coins; they count into the floor's coins (the result shows them) and
    // float up from where the foe fell. A thief's carried item still drops: it is the player's own. On: the chapter's item drops, as a
    // chapter run's (the shelf, sold at FIGHT).
    public bool DropItems = false;
    public float FoeCoinBase = 1f;
    public float FoeCoinPerFloor = 0.1f;
    public float BossCoinMul = 10f;
    // The game-over x2 coins (a rewarded video) and the Rapid Fire booster are off in the Tower for now (the user's call, 2026-12-09);
    // a chapter's own gate (DoubleFromChapter, Haste.FromChapter) would have offered them from floor 11. On: they follow that gate by
    // the floor's chapter.
    public bool DoubleCoins = false;
    public bool RapidFire = false;
    // GET ALL on a Tower draft (Reward.AdTakeAllFrom by the floor's chapter): off, as the other ads above (2026-12-11).
    public bool TakeAll = false;
    // The other foes a floor sends: the chapter wave's normal lines (its mix of foes, a different one for each of a chapter's ten
    // floors) scaled to this many in all (every line keeps at least one), their times and gaps divided by SpawnSpeed so they
    // come that many times as fast as the chapter's wave sends them (the user's call, 2026-12-09: more foes, faster, on every
    // floor; the first had 16 at the chapter's pace, and was thin; then 30, and, 2026-12-09, 45: half as many again). The same on every
    // floor (not grown with it), give or take the rounding of each line, which keeps at least one. The foe pool holds
    // EnemyManager's prewarm count, a dead foe stays in it until the next wave starts, and summons and the boss come on top: keep
    // Foes well under it.
    public int Foes = 45;
    public float SpawnSpeed = 2f;
    // Tickets a floor costs once a climb is going, from Next Battle on the result and Next Dungeon in the Tower popup alike (the user's
    // call, 2026-12-09: free; only a new climb, Play, costs a ticket). 1 would charge every floor again. Both paths read it, so Home
    // and then Next Dungeon is never a way round a charge.
    public int ContinueTickets = 0;
    // After a win, "Next Battle" starts the next floor's fight at once (the walk to its tunnel, then its foes). Off: it goes to
    // that floor's prep first, to place loot and merge before FIGHT.
    public bool FightAtOnce = true;
    // The floor's boss comes BossDelay seconds after the last of the other foes. The bosses rotate (the user's call, 2026-12-14; it was
    // 2026-12-09 a pool that grew a chapter every ten floors): those of chapters 1..AfterChapter, chapter by chapter and each in wave
    // order (3: Paladin, Hero, Golem, Drill King, Lich, Death Knight; 4 adds the Dragon Huntress and the Dragonslayer), FloorsPerBoss
    // floors each, round and round. BossPool names the bosses (an unknown id or a foe that is not a boss is left out) and their
    // order instead; with none to choose from, the chapter's own boss for the wave stands in.
    public float BossDelay = 4f;
    public List<string> BossPool = new List<string>();
    public int FloorsPerBoss = 2;
    // A boss's HP on floor f is BossHpRef x Hp(f), whichever boss it is: their own HP runs from 750 to 4800, and a boss that
    // changes every floor would make the curve a saw. 0: each boss's own HP x Hp(f). 1200: floor 1 is about the Paladin's 750 (720),
    // floor 5 more than the Death Knight's 2200 (2448), floor 10 a little under the Dragonslayer's 4800 (4608).
    public float BossHpRef = 1200f;
    // The draft's owned-copy cards offer a copy up to this star at least (the waves' own cap is 1 at the start).
    public int PickStarCap = 3;
    // The kit of every climb, a slot to each weapon: Belly copies of it, all at Star, set out in the belly and Tray copies in the
    // tray. Merging two of a star makes the next (4 x star 3 = a star 5): the aim is a star 5 item. A star over the evolution's
    // (4) is held to the one before it. A slot with no Id gets a weapon drawn at random from KitPool at the start of every new
    // climb (the user's call, 2026-12-09), a different one for each slot; an Id fixes that slot's weapon.
    public List<TowerKitItem> Kit = new List<TowerKitItem>
    {
        new TowerKitItem { Star = 3, Belly = 2, Tray = 2 },
        new TowerKitItem { Star = 3, Belly = 1, Tray = 1 },
        new TowerKitItem { Star = 2, Belly = 2, Tray = 2 },
    };
    // The weapons a random slot draws from: those the player has actually collected (the user's call, 2026-12-09: the Encyclopedia's
    // Items, CollectionManager.ItemBest > 0, so the pool grows as they find more weapons, and a weapon added to the game joins
    // once found): every collected attack item of rarity 1 to KitMaxRarity (the starter Fang is rarity 0, the Holy Bell epic).
    // With fewer collected than the kit has slots, the first chapter's weapons are in the pool too. A list here replaces the
    // choice: only those ids, still only once collected.
    public List<string> KitPool = new List<string>();
    public int KitMaxRarity = 2;
    // The draw is made again (up to 24 times) while the kit's cells (an item's cells x its copies, all slots) pass this: the belly
    // holds 24 and the tray 12, and four Tridents alone are 16. Keeps the kit on the boards, not on the shelf.
    public int KitMaxCells = 28;

    // 0-based chapter and wave a floor (1-based) plays.
    public int ChapterOf(int floor) => (Math.Max(1, floor) - 1) / Math.Max(1, FloorsPerChapter) % Math.Max(1, Chapters);
    public int WaveOf(int floor) => (Math.Max(1, floor) - 1) % Math.Max(1, FloorsPerChapter);

    // What a floor's foes' HP and damage are multiplied by.
    public float Hp(int floor) => HpBase + HpPerFloor * (Math.Max(1, floor) - 1);
    public float Dmg(int floor) => DmgBase + DmgPerFloor * (Math.Max(1, floor) - 1);

    // The blueprints winning `floor` pays: 0 off the every-other floors.
    public int BlueprintsOf(int floor)
    {
        if (BlueprintEvery <= 0 || Blueprints == null || Blueprints.Count == 0 || floor < BlueprintEvery || floor % BlueprintEvery != 0) return 0;
        int n = floor / BlueprintEvery;
        if (n <= Blueprints.Count) return Math.Max(0, Blueprints[n - 1]);
        int groups = (n - Blueprints.Count + Math.Max(1, BlueprintStepEvery) - 1) / Math.Max(1, BlueprintStepEvery);
        return Math.Max(0, Blueprints[Blueprints.Count - 1] + BlueprintStep * groups);
    }

    public float Coins(int floor) => CoinsBase + CoinsPerFloor * (Math.Max(1, floor) - 1);
    // A dead foe's coins on a floor (before the Purse talent): at least 1.
    public int FoeCoins(int floor, bool boss)
    {
        float c = FoeCoinBase + FoeCoinPerFloor * (Math.Max(1, floor) - 1);
        return Math.Max(1, JsMath.Round(c * (boss ? BossCoinMul : 1f)));
    }
    public float Xp(int floor, bool boss) => (XpBase + XpPerFloor * (Math.Max(1, floor) - 1)) * (boss ? BossMul : 1f);
}

// Copies of one item a climb starts with.
[Serializable]
public class TowerKitItem
{
    // Empty: a weapon drawn at random for each new climb (TowerRules.KitPool).
    public string Id;
    public int Star = 1;
    public int Belly;
    public int Tray;
}
