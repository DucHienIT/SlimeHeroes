using System;
using System.Collections.Generic;

[Serializable]
public class ChapterDef
{
    public string Id;
    public string Name;
    public string Horde;
    public string Blurb;
    public string Theme;
    public float HpMul;
    public float DmgMul;
    public float Reward;
    // Empty = open from the start; else open once UnlockWave waves of that chapter are cleared.
    public string UnlockChapter;
    public int UnlockWave;
    // The waves played on the chapter's first round on Normal, 0 = all of them; its Nightmare and its loops play them
    // all (the user's calls, 2026-11-12: chapter 1 is 5 waves, so a new player wins it sooner; 2026-11-23: its
    // Nightmare is ten, as every other chapter's). MimicDatabase cuts the list (Uncut, Played).
    public int FirstWaves;
    // The chapter's own start kit in place of Rules.Mimic's, on Normal only (the user's calls, 2026-11-13: chapter 1
    // starts with an empty belly and three items in the tray, docs/Tutorial.png, on the shelf since the tray went on
    // 2026-12-15; the others keep the rules' kit;
    // 2026-11-23: its Nightmare starts with the rules' kit set out in the belly, as every other chapter's).
    // Off: Rules.Mimic.Starter / StarterTray. A loop chapter never
    // has it (MimicDatabase.AddLoops).
    public bool OwnKit;
    public List<StarterItem> Starter = new List<StarterItem>();
    public List<string> StarterTray = new List<string>();
    public List<WaveDef> Waves = new List<WaveDef>();
    // The item every run of this chapter is given at its start (RunManager.GiveChapterGift; the user's call,
    // 2026-11-20), one per round: [0] its authored round, [1] its first loop (II), and so on. Past the end the list
    // starts over; an empty id gives nothing that round.
    public List<string> Gifts = new List<string>();

    // This round's gift (Loop picks it from Gifts), or null.
    public string Gift
    {
        get
        {
            if (Gifts == null || Gifts.Count == 0) return null;
            string id = Gifts[Loop % Gifts.Count];
            return string.IsNullOrEmpty(id) ? null : id;
        }
    }

    // The start kit a run of this chapter in this mode gets: its own on Normal, else the rules'. KitTray: the kit's loose
    // items, which wait on the shelf (RunManager.Setup).
    public List<StarterItem> KitBelly(MimicRules rules, bool hard) => OwnKit && !hard ? Starter : rules.Starter;
    public List<string> KitTray(MimicRules rules, bool hard) => OwnKit && !hard ? StarterTray : rules.StarterTray;

    // Set by MimicDatabase on the chapters it builds: the loop (0 = the authored round, Rules.Loop) and the
    // authored chapter a loop replays (its pictures).
    [NonSerialized] public int Loop;
    [NonSerialized] public string Source;
    // Set by MimicDatabase on a chapter it cut to FirstWaves: the chapter with all its waves (the asset's own), the
    // one a Nightmare run plays. Null: both modes play this one.
    [NonSerialized] public ChapterDef Uncut;

    // The chapter a run in this mode plays: the same id, name and numbers, but Nightmare is never cut.
    public ChapterDef Played(bool hard) => hard && Uncut != null ? Uncut : this;

    // The pictures' id (menu scene, dive): a loop chapter shows the chapter it replays.
    public string ArtId => string.IsNullOrEmpty(Source) ? Id : Source;

    // A copy sharing the waves (their list too, until the copy is given its own).
    public ChapterDef Copy() => (ChapterDef)MemberwiseClone();
}
