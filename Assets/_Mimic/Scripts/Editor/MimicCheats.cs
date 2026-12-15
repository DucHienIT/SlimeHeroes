using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// The cheats behind Tools > Mimic > Cheats (MimicCheatsWindow, which says where each one works): shortcuts for testing
// the game in Play mode, and for designers checking a chapter's later waves. Each returns the line the window shows and
// logs: what it did, or why it did nothing. The meta cheats write the real save. The tutorial's also work outside Play
// mode, straight in the saved document.
public static class MimicCheats
{
    private static MimicGameManager _game;
    private static TutorialManager _tutorial;

    // The running game; null outside Play mode or in a scene without it.
    public static MimicGameManager Game
    {
        get
        {
            if (!Application.isPlaying) return null;
            if (_game == null) _game = Object.FindFirstObjectByType<MimicGameManager>();
            return _game;
        }
    }

    public static bool InPlay => Game != null && Game.Run != null;
    public static RunPhase Phase => InPlay ? Game.Phase : RunPhase.Menu;
    // Prep, fight or reward: a run is being played (not its result).
    public static bool InRun => InPlay && (Phase == RunPhase.Prep || Phase == RunPhase.Fight || Phase == RunPhase.Reward);

    private static TutorialManager Tutorial
    {
        get
        {
            if (!Application.isPlaying) return null;
            if (_tutorial == null) _tutorial = Object.FindFirstObjectByType<TutorialManager>();
            return _tutorial;
        }
    }

    // ---- the run ----

    // A run of `chapter` (index) from the menu, as PLAY starts it, without the dive. A saved run is dropped.
    public static string StartRun(int chapter, bool hard)
    {
        var g = Game;
        if (g.Phase != RunPhase.Menu) return "Start a run from the menu";
        if (chapter < 0 || chapter >= g.Data.Chapters.Count) return "No chapter " + (chapter + 1);
        g.StartRun(chapter, hard);
        return "Run started: " + ChapterLabel(chapter, hard);
    }

    public static string ContinueRun()
    {
        var g = Game;
        if (g.Phase != RunPhase.Menu || !g.HasSavedRun) return "No saved run to continue";
        return g.ContinueRun() ? "Saved run continued" : "The saved run could not be continued";
    }

    public static string QuitToMenu()
    {
        if (Game.Phase == RunPhase.Menu) return "Already on the menu";
        Game.QuitToMenu();
        return "Back to the menu (the run is dropped)";
    }

    // The run is won now (prep, fight or reward), with `extraGear` Equipment items more than a win drops (12: the result
    // panel's tiles run past two rows and scroll). The items and the win go into the real save.
    public static string WinNow(int extraGear)
    {
        return Game.Run.CheatWin(Mathf.Max(0, extraGear)) ? "Won (+" + extraGear + " Equipment)"
            : "Win Now: start a chapter run first (not the Tower)";
    }

    public static string Heal()
    {
        Game.Run.CheatHeal();
        return "Mimic healed to " + Mathf.RoundToInt(Game.Run.MaxHp) + " HP";
    }

    // The run's Rapid Fire booster is offered again (it shows in the next fight, chapter 2 on).
    public static string RapidFireAgain()
    {
        Game.Run.CheatHasteAgain();
        return "Rapid Fire offered again (next fight, chapter 2 on)";
    }

    // ---- prep ----

    // A prep phase jumps to wave `number` (1-based), opening the cells the skipped waves would have grown.
    public static string JumpToWave(int number)
    {
        var run = Game.Run;
        int index = number - 1;
        if (index <= run.Wave) return "Already at wave " + (run.Wave + 1) + ": jump forward only";
        if (index >= run.WaveCount) return "This chapter has " + run.WaveCount + " waves";
        run.CheatJumpToWave(index);
        return "Jumped to wave " + number + " / " + run.WaveCount;
    }

    // The cells' unlock (CellUnlockFx): the belly's at a wave's end, the tray's with Second Stomach.
    public static string GrowBelly()
    {
        if (Game.Run.Bag.Full) return "The belly is fully open";
        Game.Run.CheatGrow();
        return "The belly grew";
    }

    public static string OpenTrayColumn()
    {
        Game.Run.CheatOpenTray();
        return "One more tray column (if any was shut)";
    }

    // The FREE SLOTS button beside FIGHT (RunManager.SlotAdOffered), whatever the chapter and wave.
    public static string OfferFreeSlots()
    {
        if (Game.Run.Bag.ClosedCount() == 0) return "No shut cell left to offer";
        Game.Run.CheatSlotAd();
        return "FREE SLOTS offered";
    }

    // The running chapter's gift (else any item), introduced at once ("NEW ITEM!"; RunManager.ChapterGift).
    public static string ShowChapterGift()
    {
        Game.Run.CheatChapterGift();
        return "Chapter gift given (shown as the run walks in)";
    }

    // Any item at random at the top star, through its evolution (the showcase, the flight down, the stomp).
    public static string RandomTopStar()
    {
        var it = Game.Run.CheatTopStar();
        return it == null ? "No star-5 item: no room in the belly or the tray (or a showcase is up)"
            : "Star-5 item: " + it.Name + " (" + it.Id + ")";
    }

    // ---- items ----

    // Any item of the data at `star` into the tray (prep, fight or reward).
    public static string GiveItem(string id, int star)
    {
        var run = Game.Run;
        if (!run.Data.HasItem(id)) return "No item " + id;
        star = Mathf.Clamp(star, 1, run.Data.Rules.Star.Max);
        var it = run.MakeItem(id, star);
        return run.AddToTray(it) ? it.Name + " star " + star + " into the tray" : "The tray is full";
    }

    // Two copies of each item at star 3 into the tray (merge one pair to see the star-4 evolution).
    public static string GiveEvolutionPair()
    {
        var run = Game.Run;
        int given = 0;
        foreach (var id in new[] { "bow", "bow", "sword", "sword" })
        {
            if (!run.AddToTray(run.MakeItem(id, 3))) break;
            given++;
        }
        return given == 4 ? "Bow x2 and Sword x2 at star 3 into the tray" : "The tray took " + given + " of 4";
    }

    // ---- meta ----

    public static string AddCoins(int amount)
    {
        var ui = Game.UI;
        ui.Coins.Add(amount);
        ui.Save.Write();
        return (amount >= 0 ? "+" : "") + amount + " coins (now " + ui.Coins.Coins + ")";
    }

    // The XP the account's next level needs (its coins paid, as a level-up pays them).
    public static string AddLevel()
    {
        var ui = Game.UI;
        var a = ui.Account;
        a.AddXp(Mathf.Max(1, a.XpNeeded(a.Level) - a.Xp));
        ui.Save.Write();
        return "Account level " + a.Level;
    }

    // Every chapter won on Normal: all open, and Nightmare.
    public static string UnlockAllChapters()
    {
        var g = Game;
        foreach (var ch in g.Data.Chapters)
        {
            var b = g.UI.Chapters.Best(ch, false);
            g.UI.Chapters.SetBest(ch, false, Mathf.Max(b.Wave, ch.Waves.Count), Mathf.Max(1, b.Wins));
        }
        g.UI.Save.Write();
        return "Every chapter open, Nightmare too";
    }

    // The next `count` locked chapters open (the loops' too; Normal only, no win, so no Nightmare): the chapter before
    // each is given the waves that open it (ChapterDef.UnlockWave).
    public static string UnlockNextChapters(int count)
    {
        var g = Game;
        var chapters = g.Data.Chapters;
        int opened = 0, last = -1;
        for (int i = 1; i < chapters.Count && opened < count; i++)
        {
            var ch = chapters[i];
            if (g.UI.Chapters.Unlocked(ch)) continue;
            var prev = chapters[g.Data.ChapterIndex(ch.UnlockChapter)];
            var b = g.UI.Chapters.Best(prev, false);
            g.UI.Chapters.SetBest(prev, false, Mathf.Max(b.Wave, ch.UnlockWave), b.Wins);
            opened++;
            last = i;
        }
        g.UI.Save.Write();
        return opened == 0 ? "Every chapter is open already"
            : "Opened " + opened + " chapters, up to Chapter " + (last + 1) + " " + chapters[last].Name;
    }

    // Every chapter gift is introduced again the next time it is given (MetaSave.GiftsShown).
    public static string ChapterGiftsAgain()
    {
        Game.UI.Save.Meta.GiftsShown.Clear();
        Game.UI.Save.Write();
        return "Chapter gifts: each one is introduced again";
    }

    // Talents are snapshotted when a run starts: set them in the menu, then start a run.
    public static string Talents(bool max)
    {
        Game.UI.Talents.CheatSetAll(max);
        return max ? "Every talent at max (from the next run)" : "Every talent at 0 (from the next run)";
    }

    // x2 speed shut again (its 60 minutes over), so the speed button asks for its ad (MimicGameManager.SpeedLocked).
    public static string ShutSpeed()
    {
        Game.UI.Save.File.Meta.SpeedUntil = 0;
        Game.UI.Save.Write();
        return "x2 speed shut: the button asks for its ad again";
    }

    // ---- Equipment (the Equipment tab): items go into the bag, the set into the Mimic's slots. What it wears reaches a
    // run when the run starts, like talents; Log Bonuses prints what the next run would get and what this one has. ----

    public static string GiveEachEquipment()
    {
        var s = Game.UI.Equipment.Service;
        var items = new List<Imba.Equipment.EquipmentInfData>();
        foreach (var info in s.AllItems) if (info.Rarity == 0) items.Add(info);
        s.AddToBag(items);
        return "Equipment: " + items.Count + " items into the bag";
    }

    // Three of one common item: the Merge button lights up.
    public static string GiveEquipmentTriple()
    {
        var s = Game.UI.Equipment.Service;
        var commons = new List<Imba.Equipment.EquipmentInfData>();
        foreach (var info in s.AllItems) if (info.Rarity == 0) commons.Add(info);
        if (commons.Count == 0) return "Equipment: no common item in the data";
        var pick = commons[UnityEngine.Random.Range(0, commons.Count)];
        s.AddToBag(new[] { pick, pick, pick });
        return "Equipment: 3 x " + pick.Name + " (" + pick.ID + ")";
    }

    // The highest rarity of the first item of every slot, worn: every bonus line is active.
    public static string WearMaxEquipment()
    {
        var s = Game.UI.Equipment.Service;
        var best = new Dictionary<Imba.Equipment.TypeEquipment, Imba.Equipment.EquipmentInfData>();
        foreach (var info in s.AllItems)
        {
            Imba.Equipment.EquipmentInfData had;
            if (!best.TryGetValue(info.Type, out had) || (info.Name == had.Name && info.Rarity > had.Rarity)) best[info.Type] = info;
        }
        foreach (var info in best.Values)
        {
            var item = s.CreateItem(info);
            s.AddToBag(item);
            s.Equip(EquipmentManager.MimicId, item);
        }
        Debug.Log("[Mimic] " + EquipmentBonuses());
        return "Equipment: max rarity set worn (" + best.Count + " slots)";
    }

    public static string ClearEquipment()
    {
        Game.UI.Equipment.CheatClear();
        return "Equipment: bag and slots cleared";
    }

    // Blueprints, the level-up material: `each` of every slot's type.
    public static string GiveBlueprints(int each)
    {
        Game.UI.Equipment.CheatBlueprints(each);
        return "Equipment: +" + each + " blueprints of each slot";
    }

    public static string EquipmentBonuses()
    {
        var g = Game;
        var talents = g.UI.Talents.Effects();
        var next = g.UI.Equipment.Apply(g.UI.Talents.Effects());
        return "Equipment adds to the next run: " + Diff(talents, next) +
               (g.Phase == RunPhase.Menu ? "" : "\nThis run has: " + JsonUtility.ToJson(g.Run.Talents));
    }

    private static string Diff(TalentEffects a, TalentEffects b) =>
        "HP +" + (b.Hp - a.Hp) + ", attack +" + (b.Atk - a.Atk) + " a hit, damage +" + Pct(b.Dmg - a.Dmg) + ", charge speed +" + Pct(b.Spd - a.Spd) +
        ", range +" + Pct(b.Range - a.Range) + ", crit chance +" + Pct(b.CritRate - a.CritRate) +
        ", crit damage +" + Pct(b.CritDmg - a.CritDmg) + ", loot +" + Pct(b.Magnet - a.Magnet) +
        ", shot speed +" + Pct(b.ShotSpd - a.ShotSpd) + ", defense +" + Pct(b.Defense - a.Defense) +
        ", coins +" + Pct(b.Purse - a.Purse);

    private static string Pct(float v) => (v * 100f).ToString("0.#") + "%";

    // ---- Daily Login: the next day can be claimed now (the latest claim moves back a day), or the week starts over,
    // or it opens now, as on the second app launch (DailyLoginTable.FromSession). ----

    public static string DailyLoginNextDay()
    {
        Game.UI.DailyLogin.CheatNextDay();
        return "Daily Login: the next day can be claimed";
    }

    public static string DailyLoginReset()
    {
        Game.UI.DailyLogin.CheatReset();
        return "Daily Login: the week starts over";
    }

    public static string DailyLoginOpen()
    {
        Game.UI.DailyLogin.CheatOpen();
        return "Daily Login: open (as on the second launch)";
    }

    // ---- Daily quests (the Quests tab): every quest of the day done and ready to claim (CLAIM then fills the track), or
    // the day starts over with the same quests at no progress, nothing claimed, every chest shut. ----

    public static string QuestsCompleteAll()
    {
        Game.UI.Quests.CheatCompleteAll();
        return "Daily Quests: every quest done, ready to claim";
    }

    public static string QuestsResetDay()
    {
        Game.UI.Quests.CheatResetDay();
        return "Daily Quests: today starts over";
    }

    // ---- AFK rewards: the pile's start moves back (the feature must be open: chapter Rules.Afk.AfterChapter beaten) ----

    public static string AfkAddMinutes(int minutes)
    {
        if (!Game.UI.Afk.IsOpen) return AfkShut();
        Game.UI.Afk.CheatAddMinutes(minutes);
        return "AFK: +" + (minutes % 60 == 0 ? minutes / 60 + " h" : minutes + " min") + " of rewards";
    }

    public static string AfkGreetAgain()
    {
        Game.UI.Afk.CheatGreetAgain();
        return "AFK: the menu offers the pile again on its next opening";
    }

    // Their unlock reveal is queued again (the AFK button locks); it plays as the Play tab comes up next.
    public static string AfkRevealAgain()
    {
        var ui = Game.UI;
        if (!ui.Afk.IsOpen) return AfkShut();
        if (!ui.Account.HasNews(NewsKind.Feature, AfkManager.NewsId))
            ui.Account.AddNews(new NewsItem { Kind = NewsKind.Feature, Id = AfkManager.NewsId });
        ui.Save.Write();
        return "AFK unlock queued: open another tab, then Play";
    }

    public static string AfkQuickRefill()
    {
        if (!Game.UI.Afk.IsOpen) return AfkShut();
        Game.UI.Afk.CheatQuickRefill();
        return "AFK: today's Quick Patrols are back";
    }

    private static string AfkShut() => "AFK rewards open after beating chapter " + Game.Data.Rules.Afk.AfterChapter;

    // ---- the Tower: tickets, the floor the next climb starts on, opening it (the gate chapters won on Normal), a climb
    // from the menu (a ticket paid) and, on a won floor's result, on to the next ----

    public static string TowerFillTickets()
    {
        Game.UI.Tower.CheatAddTickets(Game.UI.Tower.MaxTickets);
        return "Tower: tickets full (" + Game.UI.Tower.Tickets + ")";
    }

    public static string TowerSetFloor(int floor)
    {
        Game.UI.Tower.CheatSetFloor(floor);
        return "Tower: the next climb starts on floor " + Game.UI.Tower.Floor;
    }

    public static string TowerAddHours(int hours)
    {
        Game.UI.Tower.CheatAddHours(hours);
        return "Tower: +" + hours + " h on the ticket clock (tickets " + Game.UI.Tower.Tickets + ")";
    }

    public static string TowerResetAds()
    {
        Game.UI.Tower.CheatResetAds();
        return "Tower: the day's Free Ticket videos are all there again (" + Game.UI.Tower.AdsLeft + ")";
    }

    public static string TowerForgetClimb()
    {
        Game.UI.Tower.CheatForgetClimb();
        return "Tower: the living climb is forgotten";
    }

    public static string TowerOpen()
    {
        var g = Game;
        int gate = Mathf.Max(1, g.Data.Rules.Tower.AfterChapter);
        for (int i = 0; i < gate && i < g.Data.Chapters.Count; i++)
        {
            var ch = g.Data.Chapters[i];
            var b = g.UI.Chapters.Best(ch, false);
            g.UI.Chapters.SetBest(ch, false, Mathf.Max(b.Wave, ch.Waves.Count), Mathf.Max(1, b.Wins));
        }
        g.UI.Save.Write();
        return "Tower open (chapters 1-" + gate + " won on Normal)";
    }

    // The Modes' unlock reveal is queued again (the Modes button locks until the Tower opens); it plays as the Play tab comes up next.
    public static string TowerRevealAgain()
    {
        var ui = Game.UI;
        if (!ui.Tower.ModesOpen) return "The Modes are shut (Tower: Open Now first)";
        if (!ui.Account.HasNews(NewsKind.Feature, NewsItem.ModesId))
            ui.Account.AddNews(new NewsItem { Kind = NewsKind.Feature, Id = NewsItem.ModesId });
        ui.Save.Write();
        return "Modes unlock queued: open another tab, then Play";
    }

    public static string TowerStartClimb()
    {
        var g = Game;
        if (g.Phase != RunPhase.Menu) return "Start a Tower climb from the menu";
        return g.StartTowerRun() ? "Tower climb started on floor " + g.Run.Floor
            : "The Tower is shut (Open Now) or has no ticket (Fill Tickets)";
    }

    public static string TowerProceed() =>
        Game.TowerProceed() ? "On to floor " + Game.Run.Floor : "Not on a won floor's result, or no ticket";

    // Open or not, the floor the next climb starts on, the tickets and the wait; the climb's state if in one.
    public static string TowerState()
    {
        var t = Game.UI.Tower;
        var run = Game.Run;
        return "Tower " + (t.IsOpen ? "OPEN" : "SHUT (win chapter " + Game.Data.Rules.Tower.AfterChapter + " on Normal, or Open Now)")
            + ": next floor " + t.Floor + ", best " + t.Best + ", tickets " + t.Tickets + "/" + t.MaxTickets
            + (t.Tickets < t.MaxTickets ? ", next ticket in " + t.UntilNext.ToString(@"hh\:mm\:ss") : "")
            + (run.IsTower ? "\nIn a climb: floor " + run.Floor + ", " + run.Phase + ", picks left " + run.PicksLeft
                + ", foes x" + run.FloorHp.ToString("0.00") + " HP / x" + run.FloorDmg.ToString("0.00") + " damage" : "");
    }

    // ---- the first-run guide (MetaSave.Tutorial / TutorialSeen) ----

    // The save the guide reads: the running game's in Play mode, else a fresh read of the saved document.
    public static MetaSave TutorialSave() => InPlay ? Game.UI.Save.Meta : SaveStore.Load().Meta;

    // The step the guide is on in `meta` (None: every lesson taken).
    public static TutorialStepId CurrentStep(MetaSave meta)
    {
        int passed = Mathf.Clamp(meta.Tutorial, 0, TutorialProgress.StepCount);
        return passed >= TutorialProgress.StepCount ? TutorialStepId.None : (TutorialStepId)(passed + 1);
    }

    // The guide put on `step` (None: every lesson taken; DragItem: a fresh start), backwards too
    // (TutorialProgress.JumpTo). In Play mode through the running guide, which lets go of whatever it showed or held
    // and finds the new step's moment from the game's state; outside it, straight in the saved document.
    public static string TutorialJump(TutorialStepId step)
    {
        string what = step == TutorialStepId.None ? "every lesson taken"
            : step == TutorialStepId.DragItem ? "reset: it starts again on the next run's first prep"
            : "on step " + (int)step + " " + step;
        if (Application.isPlaying && InPlay)
        {
            var guide = Tutorial;
            if (guide != null && guide.Progress != null) guide.CheatJump(step);
            else new TutorialProgress(Game.UI.Save).JumpTo(step);
            return "Tutorial " + what;
        }
        var go = new GameObject("TutorialCheat") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            var save = go.AddComponent<SaveManager>();
            save.UseInMemory(SaveStore.Load());
            var progress = new TutorialProgress(save);
            progress.Migrate();
            progress.JumpTo(step);
            SaveStore.Write(save.File);
            return "Tutorial " + what + " (saved)";
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    // Whether the Equipment lessons have something to show: some slot would take a better item from the gear bag.
    // Without, the guide passes them at once.
    public static bool GearToPutOn() => InPlay && Game.UI.Equipment.Service.CanAutoEquip(EquipmentManager.MimicId);

    public static string ChapterLabel(int chapter, bool hard)
    {
        var chapters = InPlay ? Game.Data.Chapters : null;
        string name = chapters != null && chapter >= 0 && chapter < chapters.Count ? " " + chapters[chapter].Name : "";
        return "Chapter " + (chapter + 1) + name + (hard ? " (Nightmare)" : "");
    }
}
