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

    // The run is won now (prep, fight or reward). The win goes into the real save.
    public static string WinNow() => Game.Run.CheatWin() ? "Won" : "Win Now: start a run first";

    public static string Heal()
    {
        Game.Run.CheatHeal();
        return "Mimic healed to " + Mathf.RoundToInt(Game.Run.MaxHp) + " HP";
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

    // The cells' unlock (CellUnlockFx), as a wave's end grows the belly.
    public static string GrowBelly()
    {
        if (Game.Run.Bag.Full) return "The belly is fully open";
        Game.Run.CheatGrow();
        return "The belly grew";
    }

    // The running chapter's gift (else any item), introduced at once ("New item!"; RunManager.ChapterGift).
    public static string ShowChapterGift()
    {
        Game.Run.CheatChapterGift();
        return "Chapter gift given (shown as the run walks in)";
    }

    // Any item at random at the top star, through its evolution (the showcase, the flight down, the stomp).
    public static string RandomTopStar()
    {
        var it = Game.Run.CheatTopStar();
        return it == null ? "No star-5 item: no room in the belly (or a showcase is up)"
            : "Star-5 item: " + it.Name + " (" + it.Id + ")";
    }

    // ---- items ----

    // Any item of the data at `star`: onto the shelf in prep, else into the belly (RunManager.CheatGive).
    public static string GiveItem(string id, int star)
    {
        var run = Game.Run;
        if (!run.Data.HasItem(id)) return "No item " + id;
        star = Mathf.Clamp(star, 1, run.Data.Rules.Star.Max);
        var it = run.MakeItem(id, star);
        return run.CheatGive(it) ? it.Name + " star " + star + " given" : "No room in the belly";
    }

    // Two copies of each item at star 3 (merge one pair to see the star-4 evolution), as GiveItem gives them.
    public static string GiveEvolutionPair()
    {
        var run = Game.Run;
        int given = 0;
        foreach (var id in new[] { "bow", "bow", "sword", "sword" })
        {
            if (!run.CheatGive(run.MakeItem(id, 3))) break;
            given++;
        }
        return given == 4 ? "Bow x2 and Sword x2 at star 3 given" : "Room for " + given + " of 4";
    }

    // ---- meta ----

    public static string AddCoins(int amount)
    {
        var ui = Game.UI;
        ui.Coins.Add(amount);
        ui.Save.Write();
        return (amount >= 0 ? "+" : "") + amount + " coins (now " + ui.Coins.Coins + ")";
    }

    // Every node of the skill tree unlocked (nothing paid), or none (nothing refunded).
    public static string SkillTreeAll(bool all)
    {
        var tree = Game.UI.Skills;
        if (tree == null) return "No skill tree on this UI";
        tree.CheatSetAll(all);
        return all ? "Skill tree: all " + tree.Count + " nodes unlocked" : "Skill tree: reset";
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

    // ---- the first-run guide (MetaSave.Tutorial / TutorialSeen) ----

    // The save the guide reads: the running game's in Play mode, else a fresh read of the saved document.
    public static MetaSave TutorialSave() => InPlay ? Game.UI.Save.Meta : SaveStore.Load().Meta;

    // The step the guide is on in `meta` (None: every lesson taken).
    public static TutorialStepId CurrentStep(MetaSave meta)
    {
        int passed = Mathf.Clamp(meta.Tutorial, 0, TutorialProgress.StepCount);
        return passed >= TutorialProgress.StepCount ? TutorialStepId.None : (TutorialStepId)(passed + 1);
    }

    // The guide put on `step` (None: every lesson taken; Welcome: a fresh start), backwards too
    // (TutorialProgress.JumpTo). In Play mode through the running guide, which lets go of whatever it showed or held
    // and finds the new step's moment from the game's state; outside it, straight in the saved document.
    public static string TutorialJump(TutorialStepId step)
    {
        string what = step == TutorialStepId.None ? "every lesson taken"
            : step == TutorialStepId.Welcome ? "reset: it starts again on the next run's first prep"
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

    // The Skill Tree's and the Rune tab's lessons play again (TutorialProgress.ForgetLessons), in the running game or in
    // the saved document.
    public static string TutorialForgetLessons()
    {
        if (Application.isPlaying && InPlay)
        {
            new TutorialProgress(Game.UI.Save).ForgetLessons();
            return "Feature lessons: they play again";
        }
        var go = new GameObject("TutorialCheat") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            var save = go.AddComponent<SaveManager>();
            save.UseInMemory(SaveStore.Load());
            new TutorialProgress(save).ForgetLessons();
            SaveStore.Write(save.File);
            return "Feature lessons: they play again (saved)";
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    public static string ChapterLabel(int chapter, bool hard)
    {
        var chapters = InPlay ? Game.Data.Chapters : null;
        string name = chapters != null && chapter >= 0 && chapter < chapters.Count ? " " + chapters[chapter].Name : "";
        return "Chapter " + (chapter + 1) + name + (hard ? " (Nightmare)" : "");
    }
}
