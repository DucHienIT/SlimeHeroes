// Where the first-run guide is up to, in the save document (MetaSave). One integer, the number of ladder steps
// passed: the steps are a fixed order, so that one number says which step comes next and whether the guide is done.
// Beside it, a few keys (MetaSave.TutorialSeen) for what happened once inside a step.
public class TutorialProgress
{
    // The guide's first step was shown (analytics' tutorial_begin goes once).
    public const string BeganKey = "begin";
    // The Equipment / Talents tab's unlock reveal has played (it opens the tab before the EquipmentMenu / TalentMenu
    // lesson).
    public const string EquipmentKey = "equipment";
    public const string TalentsKey = "talents";
    // The Encyclopedia tab's unlock reveal has played (TalentMenu plays it before the Talents' one).
    public const string EncyclopediaKey = "encyclopedia";
    // MergeMaxItem's copy was put on the shelf in this run (a resumed run does not find a second one).
    public const string GiftKey = "gift";

    // The last value of the ladder: a step added to it moves this on its own.
    public const int StepCount = (int)TutorialStepId.TalentLearn;
    // The ladder the save's numbers belong to (MetaSave.TutorialVersion). 0: the first one (DragIn, Merge, Fight,
    // FinishRun, TalentMenu, TalentDraw, 2026-11-04 to 11-13), whose numbers mean other steps. 2: this one without
    // LootTray (2026-11-13 to 11-20), every step from StartFight on one number lower. 3: with SelectEquipment (10) and
    // EquipItem (11) where AutoEquip (10) is now (2026-11-20 to 12-03), every step from EquipItem on one number higher.
    public const int Version = 4;

    // Version 3's SelectEquipment: from it on, a version 3 number is one higher than this ladder's.
    private const int V3SelectEquipment = 10;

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

    // The Talents tab stays shut until the guide reaches its lesson and has revealed it. A save already past the lesson
    // (or skipped) has it open.
    public bool TalentsShut => Completed < (int)TutorialStepId.TalentMenu && !Seen(TalentsKey);

    // The Equipment tab the same way, until the EquipmentMenu lesson.
    public bool EquipmentShut => Completed < (int)TutorialStepId.EquipmentMenu && !Seen(EquipmentKey);

    // The Encyclopedia tab opens with the Talents (the unlock table, 2026-12-04: it was always open): shut until the
    // TalentMenu lesson has revealed it, just before the Talents.
    public bool EncyclopediaShut => Completed < (int)TutorialStepId.TalentMenu && !Seen(EncyclopediaKey);

    // A Nightmare's unlock reveal waits until the guide's second run is played (FinishSecondRun): the guided run's win
    // opens chapter 1's, and its reveal would land in the Equipment lesson and put the second run in Nightmare. Back on
    // the menu after the second run it plays first, then the Talents' reveal and lesson (the user's call, 2026-11-14).
    public bool NightmareHeld => !Passed(TutorialStepId.FinishSecondRun);

    // A save from an older ladder. The first one: a player who had started that guide has played, and is not walked
    // through this one (its numbers would land on the wrong steps); a fresh one starts this ladder. Version 2 had no
    // LootTray: a save past DragItem moves one number up (LootTray banked with the steps it passed), one on LootTray
    // meets it. Version 3 had two Equipment steps where AutoEquip is: a save past SelectEquipment moves one number down
    // (one on EquipItem meets AutoEquip, one past it has AutoEquip passed). A version 2 save goes through both. False if
    // nothing changed.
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
            if (passed >= V3SelectEquipment) passed--;
        }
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
    // Tutorial). The one-shot keys are set as a save that got there has them: a tab's reveal key only past its lesson
    // (a jump onto EquipmentMenu or TalentMenu plays the reveal again, and a jump before it shuts the tab again), the
    // gift's dropped before MergeMaxItem is passed (the copy comes again), the begin key only once DragItem is passed.
    public void JumpTo(TutorialStepId step)
    {
        int passed = step == TutorialStepId.None ? StepCount : System.Math.Max(0, System.Math.Min(StepCount, (int)step - 1));
        Meta.Tutorial = passed;
        Meta.TutorialVersion = Version;
        KeepSeen(BeganKey, passed >= (int)TutorialStepId.DragItem);
        KeepSeen(EquipmentKey, passed >= (int)TutorialStepId.EquipmentMenu);
        KeepSeen(EncyclopediaKey, passed >= (int)TutorialStepId.TalentMenu);
        KeepSeen(TalentsKey, passed >= (int)TutorialStepId.TalentMenu);
        if (passed < (int)TutorialStepId.MergeMaxItem) Meta.TutorialSeen.Remove(GiftKey);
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
