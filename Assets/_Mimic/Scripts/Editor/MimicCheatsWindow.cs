using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Tools > Mimic > Cheats: every cheat on one window (MimicCheats does the work), for testing the game. Tabs Run, Meta,
// Features, Tutorial, Save; the search box finds a cheat across them. A button greys out where its cheat does nothing
// (its tooltip says where it works). The header shows the game as it stands, live in Play mode; each cheat's result
// shows as a notification and in the Console. The Tutorial tab shows the first-run guide's ladder: any step can be
// jumped to, back or forth, in or out of Play mode (TutorialManager.CheatJump, TutorialProgress.JumpTo).
public class MimicCheatsWindow : EditorWindow
{
    // Where a cheat works. Anytime: in or out of Play mode (the tutorial, the save). Result: in a run or on
    // its result screen, not on the menu.
    private enum Need { Anytime, Play, Menu, Run, Prep, Result }

    private sealed class Cheat
    {
        public string Tab, Group, Label, Tip;
        public Need Need;
        public Func<string> Act;
        // Drawn after the button on its own row: the cheat's numbers (an amount, a chapter, an item).
        public Action Field;
        // Why it cannot run now beyond its Need (null: it can).
        public Func<string> Block;
    }

    private static readonly string[] Tabs = { "Run", "Meta", "Features", "Tutorial", "Save" };
    private const string TutorialTab = "Tutorial";

    // What each step waits for, and the tooltip's longer word (index = the step's number; 0 = the guide done).
    private static readonly string[] StepHints =
    {
        "Every lesson taken",
        "First prep: kit from the tray into the belly",
        "Kit in: the loot tray lit, a tap goes on",
        "Hand on FIGHT",
        "Wave 1's draft (scripted cards)",
        "Prep of wave 2: a shelf bow onto its twin",
        "Every bow pair; wave 3's prep: the gift box",
        "A fight with an enemy in reach: throw",
        "Play the first run out (no hand)",
        "Menu: Equipment tab reveal, then the tab",
        "Equipment page: Auto Equip",
        "Back on the Play tab: PLAY",
        "Play the second run out (no hand)",
        "Menu: Encyclopedia + Talents reveals, the tab",
        "Talents page: DRAW",
    };

    private static readonly string[] StepTips =
    {
        "The guide is done: no lesson, every tab open, normal loot.",
        "The guided run's first prep (chapter 1, Normal): the hand drags the start kit from the tray into the belly, one item after another. Jumping here is a reset.",
        "Once the kit is in: the loot tray is lit with its words, no hand. A tap moves on after a moment, or it goes on by itself.",
        "The hand on FIGHT; passed when the wave starts.",
        "The first reward draft after wave 1: Iron Skin, Hiccups, then new items. Pick one.",
        "Waits for wave index 1's prep of the guided run (from the menu: PLAY chapter 1; wave 1 drops the scripted bows).",
        "Walks every bow pair; in wave 3's prep with no pair left, the gift box (a copy of the best bow) for the last merge.",
        "Waits for a fight with an enemy in reach: the fight freezes, a dagger arrives in the tray, the hand throws it.",
        "No hand: passed when the run ends (won, lost or left for the menu).",
        "On the menu: the Equipment tab's unlock reveal, then the hand on it. Needs gear in the bag that beats what is worn, else the Equipment steps are passed at once.",
        "On the Equipment page: the hand on Auto Equip, passed once nothing in the bag beats what is worn.",
        "Nothing until the player is back on the Play tab; then the dim and the hand on PLAY. Passed when a run starts.",
        "No hand: passed when the second run ends.",
        "On the menu: the Encyclopedia's then the Talents' unlock reveals, then the hand on the Talents tab.",
        "On the Talents page: the hand on DRAW (the wallet is topped up once). The last step.",
    };

    [SerializeField] private int _tab;
    [SerializeField] private string _search = "";
    [SerializeField] private Vector2 _scroll;
    [SerializeField] private string _last = "";
    [SerializeField] private int _chapter;
    [SerializeField] private bool _hard;
    [SerializeField] private int _wave = 5;
    [SerializeField] private string _itemId = "bow";
    [SerializeField] private int _star = 3;
    [SerializeField] private int _coins = 1000;
    [SerializeField] private int _unlockCount = 10;
    [SerializeField] private int _winGear = 12;
    [SerializeField] private int _blueprints = 50;
    [SerializeField] private int _afkHours = 1;
    [SerializeField] private int _towerFloor = 1;
    [SerializeField] private int _towerHours = 8;

    private List<Cheat> _cheats;
    private readonly List<Cheat> _shown = new List<Cheat>();
    // The saved document's guide state outside Play mode (read again on focus, after a cheat and on a Play mode change).
    private MetaSave _fileMeta;
    private GameData _listsOf;
    private string[] _itemIds = new string[0], _itemNames = new string[0], _chapterNames = new string[0];
    private GUIStyle _wrapMini, _rowLabel, _stepName, _stepHere, _fieldLabel;

    [MenuItem("Tools/Mimic/Cheats", false, 101)]
    public static void Open()
    {
        var w = GetWindow<MimicCheatsWindow>();
        w.minSize = new Vector2(400f, 460f);
        w.Show();
    }

    private void OnEnable()
    {
        titleContent = new GUIContent("Mimic Cheats", EditorGUIUtility.IconContent(EditorGUIUtility.isProSkin ? "d_PlayButton" : "PlayButton").image);
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        Build();
    }

    private void OnDisable() => EditorApplication.playModeStateChanged -= OnPlayModeChanged;

    private void OnFocus() => _fileMeta = null;

    private void OnPlayModeChanged(PlayModeStateChange s)
    {
        _fileMeta = null;
        _listsOf = null;
        Repaint();
    }

    // Live while playing: the header and the buttons follow the run.
    private void OnInspectorUpdate()
    {
        if (Application.isPlaying) Repaint();
    }

    // ---- the cheats ----

    private void Build()
    {
        _cheats = new List<Cheat>();
        string tab = "Run", group = "Run";
        Add(tab, group, "Start Run", Need.Menu, "A run of this chapter and mode, as PLAY starts it (no dive). A saved run is dropped.",
            () => MimicCheats.StartRun(_chapter, _hard), DrawChapterField);
        Add(tab, group, "Continue Saved Run", Need.Menu, "The run saved when the app closed mid-run, as the resume popup's Continue.",
            MimicCheats.ContinueRun).Block = () => MimicCheats.Game.HasSavedRun ? null : "No saved run.";
        Add(tab, group, "Quit To Menu", Need.Result, "Back to the menu; the run is dropped.", MimicCheats.QuitToMenu);
        Add(tab, group, "Heal Mimic", Need.Run, "Back to full HP.", MimicCheats.Heal);
        Add(tab, group, "Win Now", Need.Run, "The run is won at once, as its last wave's end wins it (the waves left pay nothing), with this many " +
            "Equipment items more than a win drops (12: the result panel's tiles scroll past two rows). Not in the Tower. Writes the save.",
            () => MimicCheats.WinNow(_winGear), () => _winGear = Count("+ Equipment", _winGear, 0, 60));
        Add(tab, group, "Rapid Fire: Offer Again", Need.Run, "The run's Rapid Fire booster is offered again (it shows in the next fight, chapter 2 on).",
            MimicCheats.RapidFireAgain);

        group = "Prep";
        Add(tab, group, "Jump To Wave", Need.Prep, "The prep jumps forward to this wave, opening the cells the skipped waves would have grown.",
            () => MimicCheats.JumpToWave(_wave), DrawWaveField);
        Add(tab, group, "Jump To Boss Wave 5", Need.Prep, "The prep jumps to wave 5 (a boss).", () => MimicCheats.JumpToWave(5));
        Add(tab, group, "Jump To Final Boss Wave 10", Need.Prep, "The prep jumps to wave 10 (the final boss).", () => MimicCheats.JumpToWave(10));
        Add(tab, group, "Grow The Belly", Need.Prep, "The belly grows as a wave's end grows it (its unlock plays).", MimicCheats.GrowBelly);
        Add(tab, group, "Open A Tray Column", Need.Prep, "One more loot tray column, as Second Stomach opens it (its unlock plays).", MimicCheats.OpenTrayColumn);
        Add(tab, group, "Offer Free Slots", Need.Prep, "The FREE SLOTS button beside FIGHT, whatever the chapter and wave.", MimicCheats.OfferFreeSlots);
        Add(tab, group, "Show A Chapter Gift", Need.Prep, "This round's chapter gift (else any item) given now and introduced (NEW ITEM!).", MimicCheats.ShowChapterGift);
        Add(tab, group, "Give A Random Star-5 Item", Need.Prep, "Any item at random taken to the top star through its evolution " +
            "(the showcase, the flight down, the stomp). Counts as a merge.", MimicCheats.RandomTopStar);

        group = "Items";
        Add(tab, group, "Give Item", Need.Run, "This item at this star into the loot tray (prep, fight or reward).",
            () => MimicCheats.GiveItem(_itemId, _star), DrawItemField);
        Add(tab, group, "Give Evolution Pair (Bow, Sword)", Need.Run, "Two bows and two swords at star 3 into the tray: merge a pair to see the star-4 evolution.",
            MimicCheats.GiveEvolutionPair);

        tab = "Meta";
        group = "Wallet And Level";
        Add(tab, group, "Add Coins", Need.Play, "Coins into the wallet. Writes the save.",
            () => MimicCheats.AddCoins(_coins), () => _coins = Count("coins", _coins, 1, 10000000));
        Add(tab, group, "+1 Account Level", Need.Play, "The XP the next level needs (its coins paid, as a level-up pays them).", MimicCheats.AddLevel);

        group = "Chapters";
        Add(tab, group, "Unlock All Chapters + Nightmare", Need.Play, "Every chapter won on Normal: all open, Nightmare too.", MimicCheats.UnlockAllChapters);
        Add(tab, group, "Unlock Next Chapters", Need.Play, "The next locked chapters open (the loops' too; Normal only, no win, so no Nightmare).",
            () => MimicCheats.UnlockNextChapters(_unlockCount), () => _unlockCount = Count("chapters", _unlockCount, 1, 90));
        Add(tab, group, "Chapter Gifts: Introduce Again", Need.Play, "Every chapter gift is introduced again the next time it is given.", MimicCheats.ChapterGiftsAgain);

        group = "Talents";
        Add(tab, group, "Talents: Max All", Need.Play, "Every talent at max. Talents reach a run when it starts: set them on the menu.", () => MimicCheats.Talents(true));
        Add(tab, group, "Talents: Reset All", Need.Play, "Every talent at 0, from the next run.", () => MimicCheats.Talents(false));
        Add(tab, group, "x2 Speed: Shut Again", Need.Play, "x2 speed's 60 minutes over: the speed button asks for its ad again.", MimicCheats.ShutSpeed);

        group = "Equipment";
        Add(tab, group, "Give One Of Each Item", Need.Play, "One common of every Equipment item into the gear bag.", MimicCheats.GiveEachEquipment);
        Add(tab, group, "Give 3 Copies (Merge)", Need.Play, "Three of one common item: the Merge button lights up.", MimicCheats.GiveEquipmentTriple);
        Add(tab, group, "Wear Max Rarity Set", Need.Play, "The highest rarity of the first item of every slot, worn: every bonus line is active.", MimicCheats.WearMaxEquipment);
        Add(tab, group, "Clear Bag And Slots", Need.Play, "The gear bag and the Mimic's slots emptied.", MimicCheats.ClearEquipment);
        Add(tab, group, "Log Bonuses", Need.Play, "What the worn set adds to the next run (and what this run has), in the Console.", MimicCheats.EquipmentBonuses);
        Add(tab, group, "Add Blueprints Each", Need.Play, "Blueprints, the level-up material, of every slot's type.",
            () => MimicCheats.GiveBlueprints(_blueprints), () => _blueprints = Count("each", _blueprints, 1, 10000));

        tab = "Features";
        group = "Daily Login";
        Add(tab, group, "Daily Login: Next Day", Need.Play, "The next day can be claimed now (the latest claim moves back a day).", MimicCheats.DailyLoginNextDay);
        Add(tab, group, "Daily Login: Reset Week", Need.Play, "The week starts over, unclaimed.", MimicCheats.DailyLoginReset);
        Add(tab, group, "Daily Login: Open Now", Need.Play, "Open now, as on the second app launch.", MimicCheats.DailyLoginOpen);

        group = "Daily Quests";
        Add(tab, group, "Daily Quests: Complete All", Need.Play, "Every quest of the day done and ready to claim (CLAIM then fills the track).", MimicCheats.QuestsCompleteAll);
        Add(tab, group, "Daily Quests: Reset Today", Need.Play, "Today starts over: the same quests at no progress, nothing claimed, every chest shut.", MimicCheats.QuestsResetDay);

        group = "AFK";
        Add(tab, group, "AFK: +1 Hour", Need.Play, "The pile's start moves back an hour (open after its chapter is beaten).", () => MimicCheats.AfkAddMinutes(60));
        Add(tab, group, "AFK: Fill To The Cap", Need.Play, "The pile's start moves back 24 hours.", () => MimicCheats.AfkAddMinutes(24 * 60));
        Add(tab, group, "AFK: Greet Again", Need.Play, "The menu offers the pile again on its next opening.", MimicCheats.AfkGreetAgain);
        Add(tab, group, "AFK: Refill Quick Patrol", Need.Play, "Today's Quick Patrols come back.", MimicCheats.AfkQuickRefill);
        Add(tab, group, "AFK: Show Unlock Again", Need.Play, "The unlock reveal is queued again; it plays as the Play tab comes up next.", MimicCheats.AfkRevealAgain);
        Add(tab, group, "AFK: Add Hours", Need.Play, "The pile's start moves back this many hours.",
            () => MimicCheats.AfkAddMinutes(_afkHours * 60), () => _afkHours = Count("hours", _afkHours, 1, 240));

        group = "Tower";
        Add(tab, group, "Tower: Open Now", Need.Play, "The gate chapters won on Normal: the Tower opens.", MimicCheats.TowerOpen);
        Add(tab, group, "Tower: Show Modes Unlock Again", Need.Play, "The Modes button's unlock reveal is queued again; it plays as the Play tab comes up next.", MimicCheats.TowerRevealAgain);
        Add(tab, group, "Tower: Reset Ticket Videos", Need.Play, "The day's Free Ticket videos are all there again.", MimicCheats.TowerResetAds);
        Add(tab, group, "Tower: Fill Tickets", Need.Play, "A full set of tickets.", MimicCheats.TowerFillTickets);
        Add(tab, group, "Tower: Start Climb", Need.Menu, "A climb from the floor the save stands on (a ticket paid).", MimicCheats.TowerStartClimb);
        Add(tab, group, "Tower: Proceed To Next Floor", Need.Result, "On a won floor's result: on to the next floor.", MimicCheats.TowerProceed);
        Add(tab, group, "Tower: Next Floor +1", Need.Play, "The next climb starts one floor higher.", () => MimicCheats.TowerSetFloor(MimicCheats.Game.UI.Tower.Floor + 1));
        Add(tab, group, "Tower: Next Floor +10", Need.Play, "The next climb starts ten floors higher.", () => MimicCheats.TowerSetFloor(MimicCheats.Game.UI.Tower.Floor + 10));
        Add(tab, group, "Tower: Back To Floor 1", Need.Play, "The next climb starts on floor 1.", () => MimicCheats.TowerSetFloor(1));
        Add(tab, group, "Tower: Forget Climb", Need.Play, "The living climb is forgotten, so a new one can start.", MimicCheats.TowerForgetClimb);
        Add(tab, group, "Tower: Log State", Need.Play, "Open or not, the next floor, the tickets and the wait (and the climb's state), in the Console.", MimicCheats.TowerState);
        Add(tab, group, "Tower: Set Next Floor", Need.Play, "The floor the next climb starts on.",
            () => MimicCheats.TowerSetFloor(_towerFloor), () => _towerFloor = Count("floor", _towerFloor, 1, 9999));
        Add(tab, group, "Tower: Add Hours To Ticket Clock", Need.Play, "The running ticket clock moves back this many hours (nothing while the store is full).",
            () => MimicCheats.TowerAddHours(_towerHours), () => _towerHours = Count("hours", _towerHours, 1, 240));

        tab = TutorialTab;
        group = "Tutorial";
        Add(tab, group, "Skip This Step", Need.Anytime, "The step the guide is on is taken; the next one comes.",
            () => MimicCheats.TutorialJump(Next(Current()))).Block = () => Current() == TutorialStepId.None ? "Every lesson is taken." : null;
        Add(tab, group, "Back One Step", Need.Anytime, "The step before comes again.",
            () => MimicCheats.TutorialJump(Previous(Current()))).Block = () => Current() == TutorialStepId.DragItem ? "On the first step already." : null;
        Add(tab, group, "Tutorial: Skip All", Need.Anytime, "Every lesson taken: no hand, every tab open, normal loot.", () => MimicCheats.TutorialJump(TutorialStepId.None));
        Add(tab, group, "Tutorial: Reset", Need.Anytime, "A fresh guide: it starts again on the next run's first prep (the tabs shut again).",
            () => MimicCheats.TutorialJump(TutorialStepId.DragItem));
        Add(tab, group, "Skip The First Run", Need.Anytime, "The guided run's lessons taken: the Equipment lesson is next, on the menu.",
            () => MimicCheats.TutorialJump(TutorialStepId.EquipmentMenu));
        Add(tab, group, "Skip To The Talents Lesson", Need.Anytime, "Everything before the Talents lesson taken: its reveals and DRAW are next, on the menu.",
            () => MimicCheats.TutorialJump(TutorialStepId.TalentMenu));

        tab = "Save";
        group = "Save";
        Add(tab, group, "Clear All PlayerPrefs (Fresh Install)", Need.Anytime, "The saved game and every other PlayerPrefs key deleted, as a fresh install has it " +
            "(Edit > Clear All PlayerPrefs). Asks first.", ClearSave).Block = () => Application.isPlaying ? "Leave Play mode first: the running game writes its save back." : null;
    }

    private Cheat Add(string tab, string group, string label, Need need, string tip, Func<string> act, Action field = null)
    {
        var c = new Cheat { Tab = tab, Group = group, Label = label, Need = need, Tip = tip, Act = act, Field = field };
        _cheats.Add(c);
        return c;
    }

    private static string ClearSave()
    {
        if (!EditorUtility.DisplayDialog("Clear All PlayerPrefs", "Delete the saved game and every other PlayerPrefs key, as a fresh install?", "Delete", "Cancel"))
            return null;
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        return "Every PlayerPrefs key deleted: the next Play starts as a fresh install";
    }

    // ---- GUI ----

    private void OnGUI()
    {
        if (_cheats == null) Build();
        Styles();
        DrawHeader();
        DrawToolbar();
        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        if (!string.IsNullOrEmpty(_search)) DrawSearch();
        else
        {
            _tab = Mathf.Clamp(_tab, 0, Tabs.Length - 1);
            if (Tabs[_tab] == TutorialTab) DrawTutorial();
            _shown.Clear();
            foreach (var c in _cheats) if (c.Tab == Tabs[_tab]) _shown.Add(c);
            DrawGroups(_shown, false);
        }
        GUILayout.Space(6f);
        EditorGUILayout.EndScrollView();
        DrawFooter();
    }

    private void Styles()
    {
        if (_wrapMini != null) return;
        _wrapMini = new GUIStyle(EditorStyles.wordWrappedMiniLabel);
        _rowLabel = new GUIStyle(EditorStyles.miniLabel) { clipping = TextClipping.Clip, alignment = TextAnchor.MiddleLeft };
        _stepName = new GUIStyle(EditorStyles.label) { clipping = TextClipping.Clip, alignment = TextAnchor.MiddleLeft };
        _stepHere = new GUIStyle(EditorStyles.boldLabel) { clipping = TextClipping.Clip, alignment = TextAnchor.MiddleLeft };
        _fieldLabel = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleLeft };
    }

    private void DrawHeader()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            if (!Application.isPlaying)
            {
                GUILayout.Label("Not in Play mode", EditorStyles.boldLabel);
                GUILayout.Label("Tutorial and Rules work on the saved game now; the other cheats wait for Play mode.", _wrapMini);
                if (GUILayout.Button("Enter Play Mode", GUILayout.Height(22f))) EditorApplication.EnterPlaymode();
                return;
            }
            if (!MimicCheats.InPlay)
            {
                GUILayout.Label("Play mode, but no game", EditorStyles.boldLabel);
                GUILayout.Label("No MimicGameManager in the open scene: play Gameplay.unity.", _wrapMini);
                return;
            }
            var g = MimicCheats.Game;
            var run = g.Run;
            var ui = g.UI;
            GUILayout.Label(Where(g, run), EditorStyles.boldLabel);
            string stats = "Coins " + ui.Coins.Coins + "   Lv " + ui.Account.Level;
            if (g.Phase != RunPhase.Menu) stats += "   HP " + Mathf.CeilToInt(run.Hp) + " / " + Mathf.RoundToInt(run.MaxHp);
            stats += "   x" + g.Speed + (g.SpeedLocked ? " (x2 shut)" : "") + (g.IsPaused ? "   PAUSED" : "");
            GUILayout.Label(stats, EditorStyles.label);
            var step = Current();
            GUILayout.Label("Tutorial: " + (step == TutorialStepId.None ? "done" : (int)step + " " + step + " (" + StepHints[(int)step] + ")"), _wrapMini);
        }
    }

    private static string Where(MimicGameManager g, RunManager run)
    {
        if (g.Phase == RunPhase.Menu) return "Menu" + (g.HasSavedRun ? "   (a saved run waits)" : "");
        string phase = g.Phase == RunPhase.Over ? (run.Win ? "Won" : "Lost") : g.Phase.ToString();
        if (run.IsTower) return phase + "   Tower floor " + run.Floor;
        return phase + "   " + MimicCheats.ChapterLabel(run.ChapterIndex, run.Hard) + "   Wave " + Mathf.Min(run.Wave + 1, run.WaveCount) + " / " + run.WaveCount;
    }

    private void DrawToolbar()
    {
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            GUI.SetNextControlName("CheatSearch");
            _search = GUILayout.TextField(_search, EditorStyles.toolbarSearchField, GUILayout.ExpandWidth(true));
            if (!string.IsNullOrEmpty(_search) && GUILayout.Button("Clear", EditorStyles.toolbarButton, GUILayout.Width(44f)))
            {
                _search = "";
                GUI.FocusControl(null);
            }
        }
        if (string.IsNullOrEmpty(_search)) _tab = GUILayout.Toolbar(Mathf.Clamp(_tab, 0, Tabs.Length - 1), Tabs, GUILayout.Height(24f));
    }

    private void DrawSearch()
    {
        _shown.Clear();
        foreach (var c in _cheats)
            if (Has(c.Label, _search) || Has(c.Group, _search) || Has(c.Tab, _search) || Has(c.Tip, _search)) _shown.Add(c);
        if (_shown.Count == 0) EditorGUILayout.HelpBox("No cheat matches \"" + _search + "\".", MessageType.None);
        DrawGroups(_shown, true);
    }

    private static bool Has(string text, string term) => text != null && text.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;

    private void DrawFooter()
    {
        if (string.IsNullOrEmpty(_last)) return;
        using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
        {
            GUILayout.Label(new GUIContent(_last, _last), _rowLabel, GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true));
            if (GUILayout.Button("x", EditorStyles.miniButton, GUILayout.Width(20f))) _last = "";
        }
    }

    // Each run of cheats of one group in a box: plain buttons in columns, a cheat with numbers or a switch on its own row.
    private void DrawGroups(List<Cheat> list, bool showTab)
    {
        int i = 0;
        while (i < list.Count)
        {
            int end = i + 1;
            while (end < list.Count && list[end].Group == list[i].Group && list[end].Tab == list[i].Tab) end++;
            DrawGroup(list, i, end, showTab);
            i = end;
        }
    }

    private void DrawGroup(List<Cheat> list, int from, int to, bool showTab)
    {
        GUILayout.Space(4f);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            GUILayout.Label(showTab ? list[from].Group + "   (" + list[from].Tab + ")" : list[from].Group, EditorStyles.boldLabel);
            float inner = position.width - 44f;
            int cols = inner >= 560f ? 3 : 2;
            float colW = Mathf.Floor((inner - (cols - 1) * 4f) / cols);
            int k = from;
            while (k < to)
            {
                var c = list[k];
                if (c.Field != null)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        DrawButton(c, colW);
                        c.Field();
                    }
                    k++;
                    continue;
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    for (int n = 0; n < cols && k < to && list[k].Field == null; n++, k++) DrawButton(list[k], colW);
                    GUILayout.FlexibleSpace();
                }
            }
        }
    }

    private void DrawButton(Cheat c, float width)
    {
        string why = WhyNot(c);
        using (new EditorGUI.DisabledScope(why != null))
        {
            var content = new GUIContent(c.Label, why == null ? c.Tip : c.Tip + "\n\n" + why);
            if (GUILayout.Button(content, GUILayout.Width(width), GUILayout.Height(22f))) Run(c);
        }
    }

    private static string WhyNot(Cheat c)
    {
        string need = NeedWhy(c.Need);
        if (need != null) return need;
        return c.Block != null ? c.Block() : null;
    }

    private static string NeedWhy(Need need)
    {
        if (need == Need.Anytime) return null;
        if (!MimicCheats.InPlay) return "Works in Play mode.";
        var p = MimicCheats.Phase;
        switch (need)
        {
            case Need.Menu: return p == RunPhase.Menu ? null : "Works on the menu.";
            case Need.Run: return MimicCheats.InRun ? null : "Works in a run (prep, fight or reward).";
            case Need.Prep: return p == RunPhase.Prep ? null : "Works in a prep phase.";
            case Need.Result: return p != RunPhase.Menu ? null : "Works in a run or on its result.";
            default: return null;
        }
    }

    private void Run(Cheat c)
    {
        string msg;
        try { msg = c.Act(); }
        catch (Exception e)
        {
            Debug.LogException(e);
            msg = c.Label + " failed: " + e.Message;
        }
        Report(msg);
        // The game moved under this event (a phase, a step): nothing more is drawn from it.
        GUIUtility.ExitGUI();
    }

    private void Report(string msg)
    {
        _fileMeta = null;
        if (string.IsNullOrEmpty(msg)) return;
        _last = msg;
        Debug.Log("[Mimic] " + msg);
        int nl = msg.IndexOf('\n');
        ShowNotification(new GUIContent(nl < 0 ? msg : msg.Substring(0, nl)), 1.5);
    }

    // ---- the cheats' numbers ----

    private int Count(string label, int value, int min, int max)
    {
        GUILayout.Label(label, _fieldLabel, GUILayout.ExpandWidth(false), GUILayout.Height(18f));
        return Mathf.Clamp(EditorGUILayout.IntField(value, GUILayout.MinWidth(50f)), min, max);
    }

    private void Lists()
    {
        var data = MimicCheats.InPlay ? MimicCheats.Game.Data : null;
        if (data == _listsOf) return;
        _listsOf = data;
        if (data == null)
        {
            _itemIds = _itemNames = _chapterNames = new string[0];
            return;
        }
        var items = new List<ItemDef>(data.Items);
        items.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        _itemIds = new string[items.Count];
        _itemNames = new string[items.Count];
        for (int i = 0; i < items.Count; i++)
        {
            _itemIds[i] = items[i].Id;
            _itemNames[i] = items[i].Name + "  (" + items[i].Id + ")";
        }
        _chapterNames = new string[data.Chapters.Count];
        for (int i = 0; i < data.Chapters.Count; i++) _chapterNames[i] = (i + 1) + "  " + data.Chapters[i].Name;
    }

    private void DrawChapterField()
    {
        Lists();
        if (_chapterNames.Length == 0) Placeholder();
        else _chapter = EditorGUILayout.Popup(Mathf.Clamp(_chapter, 0, _chapterNames.Length - 1), _chapterNames, GUILayout.MinWidth(80f));
        _hard = GUILayout.Toggle(_hard, "Nightmare", EditorStyles.miniButton, GUILayout.Width(76f));
    }

    private void DrawWaveField()
    {
        var run = MimicCheats.InPlay ? MimicCheats.Game.Run : null;
        int max = run != null && run.WaveCount > 0 ? run.WaveCount : 10;
        _wave = EditorGUILayout.IntSlider(_wave, 1, max, GUILayout.MinWidth(80f));
    }

    private void DrawItemField()
    {
        Lists();
        if (_itemIds.Length == 0)
        {
            Placeholder();
            return;
        }
        int at = Mathf.Max(0, Array.IndexOf(_itemIds, _itemId));
        at = EditorGUILayout.Popup(at, _itemNames, GUILayout.MinWidth(80f));
        _itemId = _itemIds[at];
        GUILayout.Label("star", _fieldLabel, GUILayout.ExpandWidth(false), GUILayout.Height(18f));
        _star = EditorGUILayout.IntSlider(_star, 1, Mathf.Max(1, _listsOf.Rules.Star.Max), GUILayout.MinWidth(80f));
    }

    private static void Placeholder()
    {
        using (new EditorGUI.DisabledScope(true)) EditorGUILayout.Popup(0, new[] { "(Play mode)" }, GUILayout.MinWidth(80f));
    }

    // ---- the tutorial's ladder ----

    // The guide's save: the running game's, else the saved document's (read once, then again after a change).
    private MetaSave TutorialMeta()
    {
        if (MimicCheats.InPlay) return MimicCheats.Game.UI.Save.Meta;
        if (_fileMeta == null) _fileMeta = SaveStore.Load().Meta;
        return _fileMeta;
    }

    private TutorialStepId Current() => MimicCheats.CurrentStep(TutorialMeta());

    private static TutorialStepId Next(TutorialStepId step) =>
        step == TutorialStepId.None || (int)step >= TutorialProgress.StepCount ? TutorialStepId.None : step + 1;

    private static TutorialStepId Previous(TutorialStepId step) =>
        step == TutorialStepId.None ? (TutorialStepId)TutorialProgress.StepCount : (TutorialStepId)Mathf.Max(1, (int)step - 1);

    private void DrawTutorial()
    {
        var meta = TutorialMeta();
        var current = MimicCheats.CurrentStep(meta);
        int passed = Mathf.Clamp(meta.Tutorial, 0, TutorialProgress.StepCount);
        GUILayout.Space(4f);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            GUILayout.Label(current == TutorialStepId.None ? "Guide done: every lesson taken" : "On step " + (int)current + ": " + current, EditorStyles.boldLabel);
            string seen = meta.TutorialSeen != null && meta.TutorialSeen.Count > 0 ? string.Join(", ", meta.TutorialSeen) : "none";
            GUILayout.Label(passed + " / " + TutorialProgress.StepCount + " passed   Seen: " + seen
                            + (Application.isPlaying ? "" : "   (the saved game)"), _wrapMini);
            if (meta.TutorialVersion < TutorialProgress.Version && meta.Tutorial > 0)
                EditorGUILayout.HelpBox("The save counts an older ladder (version " + meta.TutorialVersion + "): it moves on the next Play, or with a jump.", MessageType.Warning);
            DrawTutorialHint(current);
        }
        GUILayout.Space(4f);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            GUILayout.Label("Steps (Jump: the guide is put there, back or forth; no analytics)", EditorStyles.boldLabel);
            Section("First run (guided, chapter 1 Normal)");
            for (int s = (int)TutorialStepId.DragItem; s <= (int)TutorialStepId.FinishRun; s++) StepRow((TutorialStepId)s, current, passed);
            Section("Menu");
            for (int s = (int)TutorialStepId.EquipmentMenu; s <= (int)TutorialStepId.NextMatch; s++) StepRow((TutorialStepId)s, current, passed);
            Section("Second run");
            StepRow(TutorialStepId.FinishSecondRun, current, passed);
            Section("Menu");
            for (int s = (int)TutorialStepId.TalentMenu; s <= (int)TutorialStepId.TalentLearn; s++) StepRow((TutorialStepId)s, current, passed);
            Section("");
            StepRow(TutorialStepId.None, current, passed);
        }
    }

    private static void Section(string title)
    {
        GUILayout.Space(3f);
        if (title.Length > 0) GUILayout.Label(title, EditorStyles.miniBoldLabel);
    }

    private void StepRow(TutorialStepId step, TutorialStepId current, int passed)
    {
        int n = (int)step;
        bool here = step == current;
        bool done = step == TutorialStepId.None ? current == TutorialStepId.None : n <= passed;
        Rect row = EditorGUILayout.BeginHorizontal(GUILayout.Height(20f));
        if (here && Event.current.type == EventType.Repaint) EditorGUI.DrawRect(row, DesignerStyle.Selection);
        string icon = here ? (EditorGUIUtility.isProSkin ? "d_PlayButton" : "PlayButton") : done ? "TestPassed" : "TestNormal";
        GUILayout.Label(EditorGUIUtility.IconContent(icon), GUILayout.Width(18f), GUILayout.Height(18f));
        var tip = StepTips[n];
        GUILayout.Label(new GUIContent(step == TutorialStepId.None ? "" : n.ToString(), tip), _rowLabel, GUILayout.Width(16f), GUILayout.Height(18f));
        GUILayout.Label(new GUIContent(step == TutorialStepId.None ? "Done" : step.ToString(), tip), here ? _stepHere : _stepName, GUILayout.Width(118f), GUILayout.Height(18f));
        GUILayout.Label(new GUIContent(StepHints[n], tip), _rowLabel, GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true), GUILayout.Height(18f));
        using (new EditorGUI.DisabledScope(here))
        {
            if (GUILayout.Button(new GUIContent(here ? "Here" : "Jump", "The guide put on this step: " + tip), EditorStyles.miniButton, GUILayout.Width(46f)))
            {
                Report(MimicCheats.TutorialJump(step));
                GUIUtility.ExitGUI();
            }
        }
        EditorGUILayout.EndHorizontal();
    }

    // Where the step's moment is, when the game is not there: a way to get there in one press.
    private void DrawTutorialHint(TutorialStepId step)
    {
        if (!Application.isPlaying)
        {
            GUILayout.Label("A jump edits the saved game; the guide picks it up on the next Play.", _wrapMini);
            return;
        }
        if (!MimicCheats.InPlay || step == TutorialStepId.None) return;
        var g = MimicCheats.Game;
        bool runStep = step <= TutorialStepId.FinishRun || step == TutorialStepId.FinishSecondRun;
        bool guided = step <= TutorialStepId.FinishRun;
        if (runStep && g.Phase == RunPhase.Menu)
        {
            Hint("This step plays in a run" + (guided ? " (the guided run: chapter 1 Normal). The guide points at PLAY." : "."), MessageType.Info,
                "Start Chapter 1 Run", () => MimicCheats.StartRun(0, false));
        }
        else if (!runStep && g.Phase != RunPhase.Menu)
        {
            Hint("This step plays on the menu.", MessageType.Info, "Quit To Menu", MimicCheats.QuitToMenu);
        }
        else if (guided && g.Run.ChapterIndex != 0)
        {
            Hint("The guided run is chapter 1 (Normal): its start kit and enemy tuning are chapter 1's.", MessageType.Info, null, null);
        }
        if ((step == TutorialStepId.EquipmentMenu || step == TutorialStepId.AutoEquip) && !MimicCheats.GearToPutOn())
        {
            Hint("Nothing in the gear bag beats what is worn: the guide passes the Equipment steps at once.", MessageType.Warning,
                "Give One Of Each Item", MimicCheats.GiveEachEquipment);
        }
    }

    private void Hint(string text, MessageType type, string button, Func<string> act)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.HelpBox(text, type);
            if (button != null && GUILayout.Button(button, GUILayout.Width(150f), GUILayout.Height(38f)))
            {
                Report(act());
                GUIUtility.ExitGUI();
            }
        }
    }
}
