// Where the first-run guide is up to, in the save document (MetaSave). One integer, the number of ladder steps
// passed: the steps are a fixed order, so that one number says which step comes next and whether the guide is done.
// Beside it, a few keys (MetaSave.TutorialSeen) for what happened once: inside a step, or a lesson of its own outside the
// ladder (a feature's, as its tab opens).
public class TutorialProgress
{
    // The Encyclopedia tab's unlock reveal has played (EncyclopediaMenu).
    public const string EncyclopediaKey = "encyclopedia";
    // The Skill Tree's lesson (its tab, then its first node) is done: after the tab's reveal, whenever chapter 1 is won.
    public const string SkillTreeKey = "skilltree";
    // The Rune tab's lesson (its tab, the gift rune, EQUIP) is done: after the tab's reveal, after the second run.
    public const string RuneKey = "rune";

    // The last value of the ladder: a step added to it moves this on its own.
    public const int StepCount = (int)TutorialStepId.EncyclopediaMenu;
    // The ladder the save's numbers belong to (MetaSave.TutorialVersion). 0: the first one (DragIn, Merge, Fight,
    // FinishRun, TalentMenu, TalentDraw, 2026-11-04 to 11-13), whose numbers mean other steps. 2: this one without
    // LootTray (2026-11-13 to 11-20), every step from StartFight on one number lower. 3: with SelectEquipment (10) and
    // EquipItem (11) where AutoEquip (10) was (2026-11-20 to 12-03), every step from EquipItem on one number higher. 4:
    // with EquipmentMenu (9), AutoEquip (10), then TalentMenu (13) and TalentLearn (14) where EncyclopediaMenu (11) is now
    // (2026-12-03 to 12-15). 5: the guided run walking the bow up to the top star (DragItem 1, LootTray 2, StartFight 3,
    // RoguelikeSkill 4, MergeItem 5, MergeMaxItem 6 with its gift box, ThrowItem 7), 2026-12-15 to 12-16; from FinishRun
    // (8) on the numbers are this ladder's.
    public const int Version = 6;

    // Version 3's SelectEquipment: from it on, a version 3 number is one higher than version 4's.
    private const int V3SelectEquipment = 10;
    // Version 4's EquipmentMenu, NextMatch and TalentMenu.
    private const int V4EquipmentMenu = 9;
    private const int V4NextMatch = 11;
    private const int V4TalentMenu = 13;
    // Version 5's last step of the guided run: from FinishRun on, version 5's numbers are this ladder's.
    private const int V5FinishRun = 8;

    private readonly SaveManager _save;

    public TutorialProgress(SaveManager save) => _save = save;

    private MetaSave Meta => _save.Meta;

    // Ladder steps passed so far, 0 for a fresh save.
    public int Completed => System.Math.Max(0, System.Math.Min(StepCount, Meta.Tutorial));

    public bool IsComplete => Completed >= StepCount;

    // The step the guide is on, None once the ladder is done.
    public TutorialStepId Current => IsComplete ? TutorialStepId.None : (TutorialStepId)(Completed + 1);

    // Whether `step` is passed.
    public bool Passed(TutorialStepId step) => Completed >= (int)step;

    public bool Seen(string key) => Meta.TutorialSeen.Contains(key);

    // The Encyclopedia tab opens after the second run (the unlock table, 2026-12-04: it was always open): shut until the
    // EncyclopediaMenu step has revealed it. A save already past the step (or skipped) has it open.
    public bool EncyclopediaShut => Completed < (int)TutorialStepId.EncyclopediaMenu && !Seen(EncyclopediaKey);

    // A Nightmare's unlock reveal waits until the guide's second run is played (FinishSecondRun): the guided run's win
    // opens chapter 1's, and its reveal would put the second run in Nightmare. Back on the menu after the second run it
    // plays first, then the Encyclopedia's reveal (the user's call, 2026-11-14).
    public bool NightmareHeld => !Passed(TutorialStepId.FinishSecondRun);

    // A save from an older ladder. The first one: a player who had started that guide has played, and is not walked
    // through this one (its numbers would land on the wrong steps); a fresh one starts this ladder. Version 2 had no
    // LootTray: a save past DragItem moves one number up (LootTray banked with the steps it passed), one on LootTray
    // meets it. Version 3 had two Equipment steps where AutoEquip is: a save past SelectEquipment moves one number down
    // (one on EquipItem meets AutoEquip, one past it has AutoEquip passed). Version 4 had the Equipment steps before
    // NextMatch and the Talents steps where EncyclopediaMenu is: a save on them meets NextMatch, one past them moves two
    // numbers down, one on or past TalentMenu has the guide done (its Encyclopedia was revealed with it). Version 5 walked
    // the bow up to the top star in its guided run: a save inside that run starts this one's again, one past it keeps
    // its number. An older save goes through each in turn. False if nothing changed.
    public bool Migrate()
    {
        if (Meta.TutorialVersion >= Version) return false;
        int passed = Meta.Tutorial;
        if (Meta.TutorialVersion < 2)
        {
            if (passed > 0) passed = StepCount;
            Meta.TutorialSeen.Remove("spit");
            Meta.TutorialSeen.Remove("shelf");
        }
        else
        {
            if (Meta.TutorialVersion < 3 && passed > (int)TutorialStepId.DragItem) passed++;
            if (Meta.TutorialVersion < 4 && passed >= V3SelectEquipment) passed--;
            if (Meta.TutorialVersion < 5)
            {
                if (passed >= V4TalentMenu) passed = StepCount;
                else if (passed >= V4NextMatch) passed -= 2;
                else if (passed >= V4EquipmentMenu) passed = (int)TutorialStepId.FinishRun;
            }
            if (passed < V5FinishRun) passed = 0;
        }
        Meta.TutorialSeen.Remove("equipment");
        Meta.TutorialSeen.Remove("talents");
        Meta.TutorialSeen.Remove("gift");
        Meta.Tutorial = System.Math.Max(0, System.Math.Min(StepCount, passed));
        Meta.TutorialVersion = Version;
        _save.Write();
        return true;
    }

    // Records a ladder step as passed. Only ever moves forward: a run that replays an earlier step cannot take a
    // later one back. False if nothing changed.
    public bool MarkCompleted(TutorialStepId step)
    {
        int value = (int)step;
        if (value > StepCount || value <= Completed) return false;
        Meta.Tutorial = value;
        _save.Write();
        return true;
    }

    // False if it was already taken.
    public bool MarkSeen(string key)
    {
        if (!Meta.TutorialSeen.Add(key)) return false;
        _save.Write();
        return true;
    }

    public void Forget(string key)
    {
        if (Meta.TutorialSeen.Remove(key)) _save.Write();
    }

    // Every lesson marked as done (the cheat; a CPI take or a bot that must not stop on a hand).
    public void SkipAll()
    {
        Meta.Tutorial = StepCount;
        Meta.TutorialVersion = Version;
        _save.Write();
    }

    // The guide put on `step` (None: every lesson taken), backwards too (the cheat's jump, Tools > Mimic > Cheats >
    // Tutorial). The Encyclopedia's reveal key is set as a save that got there has it: only past its step (a jump onto
    // EncyclopediaMenu plays the reveal again, and a jump before it shuts the tab again). The feature lessons' keys are not
    // the ladder's: ForgetLessons plays them again.
    public void JumpTo(TutorialStepId step)
    {
        int passed = step == TutorialStepId.None ? StepCount : System.Math.Max(0, System.Math.Min(StepCount, (int)step - 1));
        Meta.Tutorial = passed;
        Meta.TutorialVersion = Version;
        KeepSeen(EncyclopediaKey, passed >= (int)TutorialStepId.EncyclopediaMenu);
        _save.Write();
    }

    // The Skill Tree's and the Rune tab's lessons play again as their tabs are next seen open (the cheat).
    public void ForgetLessons()
    {
        Meta.TutorialSeen.Remove(SkillTreeKey);
        Meta.TutorialSeen.Remove(RuneKey);
        _save.Write();
    }

    private void KeepSeen(string key, bool seen)
    {
        if (seen) Meta.TutorialSeen.Add(key);
        else Meta.TutorialSeen.Remove(key);
    }

    public void Reset()
    {
        Meta.Tutorial = 0;
        Meta.TutorialVersion = Version;
        Meta.TutorialSeen.Clear();
        _save.Write();
    }
}
