using System.Collections.Generic;
using UnityEngine;

// The first-run guide (docs/Tutorial.png, 2026-11-13): which step the player is on, what it waits for, what the overlay
// points at, and when the fight is frozen behind it. It sits on the UIRoot root beside the meta managers; the overlay
// and the menu pieces it points at are in the same prefab, the belly and the HUD are scene references (wired on the
// scene instance, like UIManager._game).
//
// The ladder (TutorialStepId, one number in MetaSave.Tutorial). The first run, laid out by the guide's script below
// (its loot and its first draft): the hand drags the start kit from the tray into the belly (DragItem), the tray it came
// from is lit with what it is for (LootTray), and the hand taps FIGHT (StartFight); after wave 1 the draft is picked
// (RoguelikeSkill) and the hand walks a bow off the shelf onto its belly twin (MergeItem), then the bow's other pairs (MergeMaxItem; the other items' merges are the player's); after
// wave 2 the same, then a copy of the best bow is found on the shelf for one last merge to the top star (still
// MergeMaxItem); the next fight freezes and the hand throws a weapon put into the tray at an enemy (ThrowItem); the run
// is played out (FinishRun). On the menu: Equipment
// tab, then its Auto Equip (EquipmentMenu, AutoEquip), PLAY once the player is back on the Play tab, the rest
// of the menu shut (NextMatch; the menu is theirs until then), that run played out
// (FinishSecondRun), then, once the menu's Nightmare reveal it held till then has played, the Talents tab, revealed
// first (TalentMenu), and DRAW (TalentLearn).
//
// Every step is resolved each frame from the game's state, never scripted: it names its goal, and the hand points at
// whatever has to be done next to reach it from where the game actually is. It passes on the frame its goal is met, and
// a step with nothing to point at once its moment has come (no loot fits, no twins, no gear) is passed, never waited on.
// A run step seen from the menu (the app killed mid-run, the run lost or left before the lesson) points back at PLAY,
// and the next run is laid out the same way until MergeMaxItem is passed.
//
// The fight is held, not paused, for ThrowItem: MimicGameManager stops stepping the run while the belly's touches stay
// live, and gameplay asks which touch through TutorialRuntime. The steps are passed through the save at once and
// reported on the way out (TutorialRuntime.StepPassed, sent by MimicAnalytics).
public class TutorialManager : MonoBehaviour
{
    [System.Serializable]
    public struct StepPresentation
    {
        public TutorialStepId id;
        // The step name analytics gets when it is passed; blank: the step is not reported.
        public string analyticsName;
        [TextArea] public string caption;
        // Design px between the cutout and the caption plate: above the cutout, below it when negative (the plate
        // flips side when the screen has no room there).
        public float captionGap;
        // Where the fingertip sits from the centre of a tapped button, design px (x right, y up).
        public Vector2 handOffset;
    }

    // A wave of the guided run (RunManager wave index `wave`): its foes' HP and damage times `hp` / `dmg` (bosses and
    // summons too), and its spawn times (so its gaps too) times `pace` (0.7: they come 30% sooner and closer together).
    [System.Serializable]
    public struct WaveTuning
    {
        public int wave;
        public float hp;
        public float dmg;
        public float pace;
    }

    // `count` copies of `item` at `star` among what a wave's normal foes drop (RunManager wave index `wave`).
    [System.Serializable]
    public struct ScriptedLoot
    {
        public int wave;
        public string item;
        public int star;
        public int count;
    }

    [Header("Parts")]
    [SerializeField] private TutorialOverlay _overlay;
    [SerializeField] private UIManager _ui;
    [SerializeField] private MenuScreen _menu;
    [SerializeField] private PlayPage _playPage;
    [SerializeField] private TalentPage _talentPage;
    [SerializeField] private TalentReveal _reveal;
    [SerializeField] private UiDialogs _dialogs;
    [SerializeField] private IntroComic _intro;
    [SerializeField] private DiveCurtain _dive;
    [SerializeField] private RewardOverlay _reward;
    [Header("Equipment (the module's screen on the Equipment page)")]
    [SerializeField] private MenuPage _equipmentPage;
    // The screen's Auto Equip (EquipmentUI.autoEquipButton): every slot takes the best gear in the bag in one tap.
    [SerializeField] private UnityEngine.UI.Button _autoEquip;
    [Header("Scene (wired on the scene instance)")]
    [SerializeField] private BellyView _belly;
    [SerializeField] private HudView _hud;
    [Header("Steps")]
    [SerializeField] private StepPresentation[] _steps;
    [Header("The guided run (until MergeMaxItem is passed)")]
    // What the first waves' normal foes drop between them, instead of the rolled loot.
    [SerializeField] private ScriptedLoot[] _waveLoot;
    // RoguelikeSkill's draft: these mutation cards, then new items (one star) up to the draft's size.
    [SerializeField] private string[] _draftMutations;
    // The merges walk this item's pairs alone (any other pair is the player's to merge or not); from wave index
    // _giftWave's prep, once no pair of it is left, a copy of the best of it is handed over in a gift box that the hand
    // taps open over the middle of the shelf, where the copy then lies (the box takes MergeMaxItem's words, caption gap
    // and fingertip).
    [SerializeField] private string _giftItem;
    [SerializeField] private int _giftWave;
    // Seconds the copy lies on the shelf in full light, once the box has burst, before the hand walks it.
    [SerializeField] private float _giftBeat;
    // ThrowItem: put into the tray (when it has room) to be thrown.
    [SerializeField] private string _throwItem;
    // The guided run's foes, wave by wave (the user's call, 2026-11-13: the scripted loot makes the bow star 5 by wave
    // 3, and the run was won without a scratch). Measured with the greedy bot on the guided loadouts, see tutorial.md.
    [SerializeField] private WaveTuning[] _waveTuning;
    [Header("Belly lessons")]
    // Seconds after the field has walked out of the dark before the dim comes over it (the Mimic's first line shows).
    [SerializeField] private float _boardDelay;
    // Logical px of clear space above the stats bar (the belly cutout) or the shelf (the shelf cutout).
    [SerializeField] private float _boardPad;
    // DragItem's words while the hand walks a booster (the War Crown) next to an item it buffs (the designer's flow,
    // 2026-11-26: the bow first, then the crown).
    [SerializeField] private string _buffCaption;
    [Header("Loot tray")]
    // LootTray (the tester's feedback, 2026-11-20: the belly and the loot tray read as one): once the kit is in, the
    // tray is lit with its words, no hand. The dim comes _lootDelay s after the last kit item has landed; a tap anywhere
    // passes it once it has been up _lootRead s, and it passes by itself after _lootTime s up. Unscaled seconds.
    [SerializeField] private float _lootDelay;
    [SerializeField] private float _lootRead;
    [SerializeField] private float _lootTime;
    // Logical px the tray's LOOT plaque rises above the board's frame top (TrayView), and of clear space round the
    // board and the plaque.
    [SerializeField] private float _lootRise;
    [SerializeField] private float _lootPad;
    [Header("Reward")]
    // Seconds after the cards are dealt before the dim comes; design px of clear space round them.
    [SerializeField] private float _rewardDelay;
    [SerializeField] private float _rewardPad;
    [Header("Throw")]
    // Seconds of fight with a foe in reach before the fight freezes for the lesson.
    [SerializeField] private float _spitDelay;
    // Logical px of clear space round the column from the loot up to the foe, which is at least _spitMinWidth wide.
    [SerializeField] private float _spitPad;
    [SerializeField] private float _spitMinWidth;
    // How far above a foe's feet the column reaches, in logical px at its sprite scale (its body).
    [SerializeField] private float _spitFoeRise;
    // The hand lets go this far above the spit line, so the drop is a spit even when the foe stands close.
    [SerializeField] private float _spitLineGap;
    // The weapon put into the tray is seen arriving before the hand throws it (the user's call, 2026-11-14: it was just
    // there, the hand already on it): the hole comes round its tray cells alone with _throwCaption, it pops in there
    // _throwDelay s later over _throwPop s (TrayView.PopIn, a ring and a chime), and _throwLook s after the pop began
    // the hole opens up to the enemy and the hand throws it. Unscaled seconds (the fight is held).
    [SerializeField] private string _throwCaption;
    [SerializeField] private float _throwDelay;
    [SerializeField] private float _throwPop;
    [SerializeField] private float _throwLook;
    [Header("Menu")]
    // Design px of clear space round a pointed button.
    [SerializeField] private float _uiPad;
    // Where the fingertip sits from the centre of a tab-bar tab (any step's), design px.
    [SerializeField] private Vector2 _tabHandOffset;

    private readonly List<ItemInstance> _owned = new List<ItemInstance>(40);
    // Merge candidates (belly, tray, then shelf) and their shelf places (null off the shelf).
    private readonly List<ItemInstance> _cands = new List<ItemInstance>(48);
    private readonly List<FloorLoot> _candFloor = new List<FloorLoot>(48);
    private TutorialProgress _progress;
    private RunPhase _phase = RunPhase.Menu;
    // The ladder step the cached targets below belong to.
    private TutorialStepId _entered = TutorialStepId.None;
    private float _boardWait, _spitWait, _rewardWait, _giftWait;
    // LootTray: unscaled seconds since the kit was all in (the dim comes at _lootDelay).
    private float _lootT;
    // What the overlay shows while the gift box is up (its _shownTarget).
    private static readonly object GiftBox = new object();
    // FIGHT waits for this prep's lesson (TickPrep sets it each frame).
    private bool _fightShut;
    // What the belly takes this frame (AllowsPick / AllowsDrop): anything, nothing, or the lesson's one move.
    private enum Guide { None, Block, Drag, Merge, Throw }
    private Guide _guide;
    // What the overlay shows, and for what (a RectTransform or an item), so a frame that changes nothing costs nothing.
    private TutorialStepId _shown = TutorialStepId.None;
    private object _shownTarget;
    private Rect _lastHole;
    private Vector2 _lastFrom, _lastTo;
    // DragItem: the tray item and the belly cell the hand walks it to (a hint: any free spot is taken); whether it is a
    // booster going next to an item it buffs (_buffCaption).
    private ItemInstance _dragItem;
    private int _dragGx, _dragGy;
    private bool _dragBuffs;
    // The merges: the twin that is dragged and the one it lands on (their shelf places, or null); the run's merges
    // when MergeItem was first seen.
    private ItemInstance _pairFrom, _pairTo;
    private FloorLoot _pairFromFloor, _pairToFloor;
    private RunStats _mergeRun;
    private int _mergeBase;
    // ThrowItem: the hold, the tray item and the foe it is aimed at, the run's spits when the hold began; the weapon
    // put into the tray this fight.
    private bool _holding;
    private ItemInstance _spitItem;
    private Enemy _spitFoe;
    private RunStats _spitRun;
    private int _spitBase;
    private bool _throwGiven;
    // Seconds into the weapon's arrival in the tray (see _throwCaption); below 0: none, the hand throws.
    private float _throwT = -1f;
    // TalentLearn: the draw path's step when the menu steps opened, and whether the wallet was topped up for it.
    private int _drawStep;
    private bool _topped;

    // For the cheats (reset / skip).
    public TutorialProgress Progress => _progress;
    public bool IsHolding => _holding;

    // A lesson takes only what its hand shows (the user's call, 2026-11-13: "100%", nothing else): the one item it
    // points at, let go only where the hand goes, no turn. Set every frame from the step's state, not from the dim, so
    // the lesson holds while the dim waits (the field arriving, an evolution up in its banner) too.
    public bool AllowsPick(ItemInstance item)
    {
        switch (_guide)
        {
            case Guide.Block: return false;
            case Guide.Drag: return item == _dragItem;
            case Guide.Merge: return item == _pairFrom;
            case Guide.Throw: return item == _spitItem;
            default: return true;
        }
    }

    // DragItem: into any free belly spot (the hand's spot is a hint only: the designer's feedback, 2026-11-14); a merge:
    // onto its twin; the throw: a throw. Anything else goes back.
    public bool AllowsDrop(ItemInstance item, DropZone zone, int gx, int gy, ItemInstance merge, ItemInstance swap, bool valid)
    {
        switch (_guide)
        {
            case Guide.Block: return false;
            case Guide.Drag:
                return item == _dragItem && zone == DropZone.Bag && valid && merge == null && swap == null;
            case Guide.Merge: return item == _pairFrom && merge == _pairTo;
            case Guide.Throw: return item == _spitItem && zone == DropZone.Spit;
            default: return true;
        }
    }

    public bool AllowsMerge(ItemInstance item, ItemInstance into) =>
        _guide == Guide.None || (_guide == Guide.Merge && item == _pairFrom && into == _pairTo);

    public bool AllowsTurn => _guide == Guide.None;

    public bool TalentsShut => _progress != null && _progress.TalentsShut;

    public bool EquipmentShut => _progress != null && _progress.EquipmentShut;

    public bool EncyclopediaShut => _progress != null && _progress.EncyclopediaShut;

    public bool HoldsNightmare => _progress != null && _progress.NightmareHeld;

    public bool LocksRunButtons => InGuidedRun(_ui.Game != null ? _ui.Game.Run : null);

    // The first-run guide's run: chapter 1 until the first run ends (FinishRun), whichever try it is.
    private bool InGuidedRun(RunManager run) =>
        _progress != null && run != null && run.Phase != RunPhase.Menu && run.ChapterIndex == 0 && !_progress.Passed(TutorialStepId.FinishRun);

    // No Resource item in the guided run (TutorialRuntime.KeepsItemOff). Asked while the run is set up too (the Gift
    // talent's tray items, before its prep), so the run's phase is not asked.
    public bool KeepsItemOff(RunManager run, ItemDef item) =>
        _progress != null && run != null && run.ChapterIndex == 0 && !_progress.Passed(TutorialStepId.FinishRun)
        && item.HasTag(ItemTags.Resource);

    public bool Tuning(RunManager run, out float hp, out float dmg, out float pace)
    {
        hp = dmg = pace = 1f;
        if (_waveTuning == null || !InGuidedRun(run)) return false;
        for (int i = 0; i < _waveTuning.Length; i++)
        {
            var t = _waveTuning[i];
            if (t.wave != run.Wave) continue;
            if (t.hp > 0f) hp = t.hp;
            if (t.dmg > 0f) dmg = t.dmg;
            if (t.pace > 0f) pace = t.pace;
            return true;
        }
        return false;
    }

    // Not while the start kit is walked into the belly: an item put on the shelf would be sold at FIGHT. A merge may
    // land on a shelf twin.
    public bool AllowsShelf => _guide != Guide.Drag;

    // The guided run throws nothing before its throw lesson.
    public bool AllowsSpit => _progress == null || _progress.Passed(TutorialStepId.MergeMaxItem);

    public bool AllowsFight => !_fightShut;

    public bool WaveLoot(int wave, List<string> ids, List<int> stars)
    {
        ids.Clear();
        stars.Clear();
        if (_progress == null || _progress.Passed(TutorialStepId.MergeMaxItem) || _waveLoot == null) return false;
        var data = _ui.Game != null ? _ui.Game.Data : null;
        if (data == null) return false;
        foreach (var l in _waveLoot)
        {
            if (l.wave != wave || !data.HasItem(l.item)) continue;
            for (int i = 0; i < l.count; i++)
            {
                ids.Add(l.item);
                stars.Add(Mathf.Clamp(l.star, 1, data.Rules.Star.Max));
            }
        }
        return ids.Count > 0;
    }

    public bool Draft(List<string> mutations)
    {
        mutations.Clear();
        if (_progress == null || _progress.Current != TutorialStepId.RoguelikeSkill || _draftMutations == null || _draftMutations.Length == 0)
            return false;
        mutations.AddRange(_draftMutations);
        return true;
    }

    private void Awake()
    {
        if (_overlay == null || _ui == null || _menu == null || _playPage == null || _talentPage == null ||
            _reveal == null || _dialogs == null || _intro == null || _dive == null || _reward == null ||
            _equipmentPage == null || _autoEquip == null)
        {
            Debug.LogError("[TutorialManager] wire its parts on UIRoot; the guide stays off", this);
            enabled = false;
            return;
        }
        _progress = new TutorialProgress(_ui.Save);
        _progress.Migrate();
        TutorialRuntime.Bind(this);
    }

    private void OnDestroy() => TutorialRuntime.Unbind(this);

    private void Update()
    {
        var game = _ui.Game;
        if (game == null || game.Run == null) return;
        var run = game.Run;
        if (run.Phase != _phase) OnPhase(run.Phase);
        var step = _progress.Current;
        if (step != _entered) Enter(step);
        // The belly is free unless this frame's lesson says otherwise (the ticks below); a hold keeps its throw.
        _guide = _holding ? Guide.Throw : Guide.None;
        // The pause panel sits under this overlay: the dim comes off until it is closed. A hold stays on.
        if (game.IsPaused) { Hide(); return; }
        // The menu's lessons dim lighter than the run's (TutorialOverlay._menuDimColor).
        _overlay.SetMenuDim(run.Phase == RunPhase.Menu);
        switch (run.Phase)
        {
            case RunPhase.Menu: TickMenu(step); break;
            case RunPhase.Prep: TickPrep(game, run, step); break;
            case RunPhase.Reward: TickReward(step); break;
            case RunPhase.Fight: TickFight(run, step); break;
            default: Hide(); break;
        }
    }

    // ---- the ladder ----

    private void OnPhase(RunPhase now)
    {
        var was = _phase;
        _phase = now;
        // Out of the fight (back to the menu from the pause panel): never a hold over the next screen.
        ResetMoment();
        var step = _progress.Current;
        if (was == RunPhase.Menu && now == RunPhase.Prep)
        {
            // A fresh run finds MergeMaxItem's copy again; a resumed one has it in its save.
            if (!_ui.Game.Run.Resumed) _progress.Forget(TutorialProgress.GiftKey);
            if (_progress.Completed == 0 && _progress.MarkSeen(TutorialProgress.BeganKey)) TutorialRuntime.RaiseBegan();
            if (step == TutorialStepId.NextMatch) Pass(step);
        }
        // (On LootTray too, should the wave start some other way: StartFight banks it.)
        else if (now == RunPhase.Fight && (step == TutorialStepId.StartFight || step == TutorialStepId.LootTray)) Pass(TutorialStepId.StartFight);
        // The draft was picked.
        else if (was == RunPhase.Reward && now == RunPhase.Prep && step == TutorialStepId.RoguelikeSkill) Pass(step);
        // Won, lost or left for the menu: the run is over either way.
        else if ((now == RunPhase.Over || now == RunPhase.Menu) &&
                 (step == TutorialStepId.FinishRun || step == TutorialStepId.FinishSecondRun)) Pass(step);
    }

    // A new moment (a phase change, a cheat's jump): no hold, nothing shown, FIGHT open, every wait from its start.
    private void ResetMoment()
    {
        if (_holding) ReleaseHold();
        Hide();
        _fightShut = false;
        _throwGiven = false;
        _boardWait = _boardDelay;
        _spitWait = _spitDelay;
        _rewardWait = _reward.DealTime + _rewardDelay;
        _giftWait = 0f;
        _lootT = 0f;
    }

    // Tools > Mimic > Cheats > Tutorial: the guide is put on `step` (None: every lesson taken), backwards too, as a save
    // on that step has it (TutorialProgress.JumpTo). Nothing is reported to analytics. Whatever the old step showed or
    // held is let go; the next frame finds the new step's moment in the game's state, as for any step.
    public void CheatJump(TutorialStepId step)
    {
        ResetMoment();
        _entered = (TutorialStepId)(-1);
        _progress.JumpTo(step);
    }

    private void Enter(TutorialStepId step)
    {
        _entered = step;
        _dragItem = null;
        ClearPair();
        _mergeRun = null;
        _lootT = 0f;
        _topped = false;
        _drawStep = _ui.Talents.NextDraw().Step;
    }

    private void Pass(TutorialStepId step)
    {
        if (!_progress.MarkCompleted(step)) return;
        string name = Presentation(step).analyticsName;
        if (!string.IsNullOrEmpty(name)) TutorialRuntime.RaiseStepPassed(step, name);
    }

    // ---- prep: the start kit, FIGHT, the merges ----

    private void TickPrep(MimicGameManager game, RunManager run, TutorialStepId step)
    {
        switch (step)
        {
            case TutorialStepId.DragItem:
                if (Gestures == null)
                {
                    // No belly to point at is no reason to hold FIGHT back for ever.
                    Debug.LogWarning("[Tutorial] No BellyView to point at - DragItem is passed.", this);
                    Pass(TutorialStepId.DragItem);
                    return;
                }
                if (!WalkKit(game, run)) Pass(TutorialStepId.DragItem);
                return;
            // The kit back in the tray (see StartFight) is walked in again first.
            case TutorialStepId.LootTray:
                if (Gestures == null)
                {
                    Debug.LogWarning("[Tutorial] No BellyView to point at - LootTray is passed.", this);
                    Pass(TutorialStepId.LootTray);
                    return;
                }
                if (!WalkKit(game, run)) TickLootTray(game, run);
                return;
            // The kit can be back in the tray with DragItem passed: the app was killed after it was laid out (the run
            // save is the prep's start), or the run was left and played again. FIGHT alone would send an empty belly
            // into the fight with every move refused, so the hand walks the kit in again first (DragItem's words).
            case TutorialStepId.StartFight:
                if (!WalkKit(game, run)) TickFightButton();
                return;
            case TutorialStepId.MergeItem:
            case TutorialStepId.MergeMaxItem: TickMerge(game, run, step); return;
            // ThrowItem's prep (the copy merged in _giftWave's prep, or an earlier prep of a guided run played again) is
            // the player's: the items left are theirs to merge or not (the designer's feedback, 2026-11-14).
            default: _fightShut = false; Hide(); return;
        }
    }

    private BellyGestures Gestures => _belly != null ? _belly.Gestures : null;

    // The field walks out of the dark first, then a breath for the Mimic's first line.
    private bool BoardReady(MimicGameManager game, RunManager run)
    {
        if (game.Arriving || run.CurrentWave == null) { _boardWait = _boardDelay; Hide(); return false; }
        if (_boardWait > 0f) { _boardWait -= Time.unscaledDeltaTime; Hide(); return false; }
        return true;
    }

    // The start kit, one tray item after another (the bow, the crown next to it, the dagger: PickDragIn), each to its
    // spot in the belly. False once nothing left in the tray fits the belly (or there is no belly to point at): the kit
    // is in.
    private bool WalkKit(MimicGameManager game, RunManager run)
    {
        var g = Gestures;
        if (g == null) return false;
        _guide = Guide.Block;
        bool pressed = g.Pressed;
        if (!pressed && !DragInHolds(run)) PickDragIn(run);
        if (_dragItem == null)
        {
            // The finger's own item may still land; once it has, nothing left in the tray fits.
            if (pressed) { Hide(); return true; }
            _fightShut = false;
            return false;
        }
        _fightShut = true;
        _guide = Guide.Drag;
        if (!BoardReady(game, run)) return true;
        // The player's own finger is doing it: the hand steps aside, the dim stays as it was.
        _overlay.SetHandVisible(!pressed);
        if (pressed && _shown == TutorialStepId.DragItem) return true;
        var f = g.Frame;
        string caption = _dragBuffs && !string.IsNullOrEmpty(_buffCaption) ? _buffCaption : Presentation(TutorialStepId.DragItem).caption;
        PointDrag(TutorialStepId.DragItem, _dragItem, BellyHole(f, false), PressPoint(f, run, _dragItem), BellyDropPoint(f, _dragItem, _dragGx, _dragGy), caption: caption);
        _overlay.SetHandVisible(!pressed);
        return true;
    }

    // The tray lit with its words (the tester's feedback, 2026-11-20: a short lesson on what the loot tray is for, after
    // the kit is in and before FIGHT). Nothing moves and FIGHT waits; a breath first, as the last kit item lands in full
    // light. A tap anywhere passes it once it has been read (OnLootTapped), or it passes by itself.
    private void TickLootTray(MimicGameManager game, RunManager run)
    {
        _fightShut = true;
        _guide = Guide.Block;
        if (!BoardReady(game, run)) return;
        _lootT += Time.unscaledDeltaTime;
        if (_lootT < _lootDelay) { Hide(); return; }
        if (_lootT >= _lootDelay + _lootTime)
        {
            _fightShut = false;
            Pass(TutorialStepId.LootTray);
            return;
        }
        var f = Gestures.Frame;
        f.TrayFrame(run.Tray, out float w, out float h);
        float x0 = LogicalFrame.Width / 2f - w / 2f;
        PointHole(TutorialStepId.LootTray, run.Tray, HoleOf(x0 - _lootPad, f.TrayY - _lootRise - _lootPad, x0 + w + _lootPad, f.TrayY + h + _lootPad),
                  Presentation(TutorialStepId.LootTray).caption, OnLootTapped);
    }

    private void OnLootTapped()
    {
        if (_progress.Current != TutorialStepId.LootTray || _lootT < _lootDelay + _lootRead) return;
        _fightShut = false;
        Pass(TutorialStepId.LootTray);
    }

    // FIGHT, and nothing else (no item moves).
    private void TickFightButton()
    {
        _fightShut = false;
        _guide = Guide.Block;
        // No HUD wired: no hand, but the step still passes on the FIGHT press.
        if (_hud == null || !_hud.FightShown) { Hide(); return; }
        PointUi(TutorialStepId.StartFight, _hud.FightButton);
    }

    private bool DragInHolds(RunManager run) =>
        _dragItem != null && _dragItem.InTray && _dragItem.Stun <= 0f && run.Bag.CanPlace(_dragItem, _dragGx, _dragGy);

    // The next kit item that fits the belly as it lies (the designer's flow, 2026-11-26: the bow, then the crown with
    // "Some gear can buff items next to it"): a booster that can land next to an item it buffs first, else the tray's
    // order with the boosters last. Its spot is one where a buff touches (a booster next to an item it buffs, an item
    // next to a booster that buffs it) when there is one, the one nearest the belly's middle among them.
    private void PickDragIn(RunManager run)
    {
        _dragItem = null;
        _dragBuffs = false;
        var tray = run.Tray.ItemList;
        for (int i = 0; i < tray.Count && _dragItem == null; i++)
            if (tray[i].Def.Passive.IsPassive) TryDragIn(run.Bag, tray[i], true);
        for (int i = 0; i < tray.Count && _dragItem == null; i++)
            if (!tray[i].Def.Passive.IsPassive) TryDragIn(run.Bag, tray[i], false);
        for (int i = 0; i < tray.Count && _dragItem == null; i++)
            if (tray[i].Def.Passive.IsPassive) TryDragIn(run.Bag, tray[i], false);
        _dragBuffs = _dragItem != null && _dragBuffs && _dragItem.Def.Passive.IsPassive;
    }

    // `it` as the item walked in, at its best spot (see PickDragIn); with `buffOnly`, only a spot where a buff touches.
    private void TryDragIn(Bag bag, ItemInstance it, bool buffOnly)
    {
        if (it.Stun > 0f) return;
        ShapeMath.Bounds(it.Cells, out int bw, out int bh);
        float best = float.MaxValue;
        bool bestBuffs = false;
        for (int y = 0; y < bag.Rows; y++)
            for (int x = 0; x < bag.Cols; x++)
            {
                if (!bag.CanPlace(it, x, y)) continue;
                bool buffs = BuffTouches(bag, it, x, y);
                if ((buffOnly || bestBuffs) && !buffs) continue;
                float dx = x + bw / 2f - bag.Cols / 2f, dy = y + bh / 2f - bag.Rows / 2f;
                float d = dx * dx + dy * dy;
                if (buffs == bestBuffs && d >= best) continue;
                best = d;
                bestBuffs = buffs;
                _dragItem = it;
                _dragGx = x;
                _dragGy = y;
                _dragBuffs = buffs;
            }
    }

    // Whether `it` on (gx, gy) would give a belly item its buff or take one from it, as Bag.Recompute counts it.
    private static bool BuffTouches(Bag bag, ItemInstance it, int gx, int gy)
    {
        var items = bag.ItemList;
        for (int i = 0; i < items.Count; i++)
        {
            var n = items[i];
            if (n == it) continue;
            if (Bag.PassesTo(it.Def, n) && Bag.Touches(it.Cells, gx, gy, n, it.Fx.Diag)) return true;
            if (Bag.PassesTo(n.Def, it) && Bag.Touches(it.Cells, gx, gy, n, n.Fx.Diag)) return true;
        }
        return false;
    }

    // From the first wave's loot on (wave index 1's prep): MergeItem walks one _giftItem pair together and is passed on
    // the first merge; MergeMaxItem walks every _giftItem pair left (FIGHT waits), and from _giftWave's prep, with none
    // left, finds the copy of the best _giftItem on the shelf and walks it onto it. Passed when no pair is left after
    // that. Other items' pairs are never walked (the designer's feedback, 2026-11-14: the lesson forced a crown onto a
    // crown, which the guide does not teach); once the bow's pairs are done, the rest of the prep is the player's.
    private void TickMerge(MimicGameManager game, RunManager run, TutorialStepId step)
    {
        // Not its moment in the run's first prep (no loot yet): FIGHT is open.
        if (run.Wave < 1) { _fightShut = false; Hide(); return; }
        var g = Gestures;
        if (g == null)
        {
            Debug.LogWarning("[Tutorial] No BellyView to point at - " + step + " is passed.", this);
            _fightShut = false;
            Pass(step);
            return;
        }
        _fightShut = true;
        _guide = Guide.Block;
        // An evolution owns the screen (the star 4 banner, the top star's showcase): nothing to point at meanwhile.
        if (Celebrating(run)) { ClearPair(); Hide(); return; }
        if (_mergeRun != run.Stats) { _mergeRun = run.Stats; _mergeBase = run.Stats.Merges; }
        if (step == TutorialStepId.MergeItem && run.Stats.Merges > _mergeBase) { Pass(step); return; }
        bool pressed = g.Pressed;
        if (!pressed && !PairHolds(run)) PickPair(run);
        bool gifted = _progress.Seen(TutorialProgress.GiftKey);
        if (_pairFrom == null)
        {
            if (step == TutorialStepId.MergeItem)
            {
                if (pressed) { Hide(); return; }
                Debug.Log("[Tutorial] No two " + _giftItem + " can merge - MergeItem is passed.");
                Pass(step);
                return;
            }
            // Every bow pair is merged: the copy's merge was the last one.
            if (gifted) { _fightShut = false; Pass(step); return; }
            // Before the copy's wave every bow pair is merged: the rest of the prep is the player's (moves, the other
            // items' merges, FIGHT). Checked before the finger: an item the player holds now was taken up freely.
            if (run.Wave < _giftWave) { _fightShut = false; _guide = Guide.None; Hide(); return; }
            if (pressed) { Hide(); return; }
            // The copy is a gift (the designer's feedback, 2026-11-14: a bow that just lay on the shelf read as fallen
            // from the sky): a box the hand taps open, and the copy lies where it burst (OnGiftOpened).
            if (GiftStar(run) == 0) { _fightShut = false; Pass(step); return; }
            if (!BoardReady(game, run)) return;
            PointGift();
            return;
        }
        _guide = Guide.Merge;
        if (!BoardReady(game, run)) return;
        // The box bursting, then a breath with the copy on the shelf in full light before the hand walks it.
        if (_overlay.GiftShowing) { _giftWait = _giftBeat; return; }
        if (_giftWait > 0f) { _giftWait -= Time.unscaledDeltaTime; return; }
        _overlay.SetHandVisible(!pressed);
        // MergeItem's words for every pair, the copy's too (MergeMaxItem's are the gift box's).
        if (pressed && _shown == TutorialStepId.MergeItem) return;
        var f = g.Frame;
        bool shelf = _pairFromFloor != null || _pairToFloor != null;
        PointDrag(TutorialStepId.MergeItem, _pairFrom, BellyHole(f, shelf), PlacePoint(f, run, _pairFrom, _pairFromFloor), PlacePoint(f, run, _pairTo, _pairToFloor));
        _overlay.SetHandVisible(!pressed);
    }

    // The belly and the tray, from the stats bar down (or from the shelf down).
    private Rect BellyHole(BellyFrame f, bool shelf)
    {
        float top = shelf ? BellyLayout.ShelfTop - _boardPad : f.StatsY - BellyFrame.StatsH / 2f - _boardPad;
        return HoleOf(-LogicalFrame.Width, top, 2f * LogicalFrame.Width, f.Bottom + LogicalFrame.Width);
    }

    // An evolution up in its banner or the showcase, or on its way down from there.
    private static bool Celebrating(RunManager run)
    {
        if (run.Showcase != null) return true;
        run.CollectOwned(Scratch);
        for (int i = 0; i < Scratch.Count; i++) if (Scratch[i].InBanner || (Scratch[i].FromBanner && Scratch[i].Fly > 0f)) return true;
        return false;
    }

    private static readonly List<ItemInstance> Scratch = new List<ItemInstance>(40);

    private void ClearPair()
    {
        _pairFrom = _pairTo = null;
        _pairFromFloor = _pairToFloor = null;
    }

    private bool PairHolds(RunManager run) =>
        _pairFrom != null && _pairTo != null && StillAt(run, _pairFrom, _pairFromFloor) && StillAt(run, _pairTo, _pairToFloor) &&
        _pairFrom.Stun <= 0f && !_pairFrom.InBanner && run.CanMerge(_pairFrom, _pairTo);

    private static bool StillAt(RunManager run, ItemInstance it, FloorLoot floor)
    {
        if (floor == null) return it.InBag || it.InTray;
        return floor.Item == it && floor.State == FloorState.Floor && run.Combat.FloorList.Contains(floor);
    }

    // The _giftItem pair to walk together next: onto a belly twin first, a shelf item taken first. Belly, tray and the
    // shelf's items (not the leftovers past it). Other items' pairs are the player's.
    private void PickPair(RunManager run)
    {
        ClearPair();
        _cands.Clear();
        _candFloor.Clear();
        run.CollectOwned(_owned);
        for (int i = 0; i < _owned.Count; i++) { _cands.Add(_owned[i]); _candFloor.Add(null); }
        var floor = run.Combat.FloorList;
        int shelved = BellyLayout.Shelved(floor.Count);
        for (int i = 0; i < shelved; i++)
        {
            if (floor[i].State != FloorState.Floor || floor[i].Item == null) continue;
            _cands.Add(floor[i].Item);
            _candFloor.Add(floor[i]);
        }
        int best = int.MaxValue;
        for (int a = 0; a < _cands.Count; a++)
        {
            var from = _cands[a];
            if (from.Stun > 0f || from.InBanner || from.Id != _giftItem) continue;
            for (int b = 0; b < _cands.Count; b++)
            {
                var to = _cands[b];
                if (a == b || !run.CanMerge(from, to)) continue;
                int score = (to.InBag ? 0 : 10) + (_candFloor[a] != null ? 0 : 1);
                if (score >= best) continue;
                best = score;
                _pairFrom = from;
                _pairTo = to;
                _pairFromFloor = _candFloor[a];
                _pairToFloor = _candFloor[b];
            }
        }
    }

    // Where the gift box opens and the copy lies: the middle of the shelf's well (logical px).
    private const float GiftX = LogicalFrame.Width / 2f;
    private const float GiftY = BellyLayout.ShelfTop + BellyLayout.ShelfHeight / 2f;

    // The copy's star: the best _giftItem the player keeps. 0 when there is none, or it is at the top star already
    // (nothing to merge it with).
    private int GiftStar(RunManager run)
    {
        if (string.IsNullOrEmpty(_giftItem) || !run.Data.HasItem(_giftItem)) return 0;
        int best = 0;
        run.CollectOwned(_owned);
        for (int i = 0; i < _owned.Count; i++)
            if (_owned[i].Id == _giftItem && _owned[i].Star > best) best = _owned[i].Star;
        return best >= run.Data.Rules.Star.Max ? 0 : best;
    }

    // The gift box over the whole dim, where the copy will lie, the hand tapping it; MergeMaxItem's words.
    private void PointGift()
    {
        if (_overlay.IsShowing && _shown == TutorialStepId.MergeMaxItem && _shownTarget == GiftBox) return;
        var p = Presentation(TutorialStepId.MergeMaxItem);
        _overlay.ShowGift(Local(GiftX, GiftY), p.handOffset, p.caption, p.captionGap, OnGiftOpened);
        _shown = TutorialStepId.MergeMaxItem;
        _shownTarget = GiftBox;
    }

    // The box bursts: the copy lies on the shelf where it was, and the hand walks it once the overlay has faded and
    // _giftBeat has passed (TickMerge).
    private void OnGiftOpened()
    {
        var run = _ui.Game != null ? _ui.Game.Run : null;
        var g = Gestures;
        if (run == null || g == null || run.Phase != RunPhase.Prep || _progress.Current != TutorialStepId.MergeMaxItem) return;
        int star = GiftStar(run);
        if (star == 0) return;
        var it = run.MakeItem(_giftItem, star);
        ShapeMath.Bounds(it.Cells, out int bw, out int bh);
        run.GiftToShelf(it, BellyLayout.ShelfDropAt(g.Frame.Cell, bw, bh, 0f, GiftX, GiftY).Place);
        _progress.MarkSeen(TutorialProgress.GiftKey);
        _giftWait = _giftBeat;
    }

    // ---- the reward draft ----

    private void TickReward(TutorialStepId step)
    {
        if (step != TutorialStepId.RoguelikeSkill || !_reward.Visible) { Hide(); return; }
        // The cards are dealt first.
        if (_rewardWait > 0f) { _rewardWait -= Time.unscaledDeltaTime; Hide(); return; }
        bool any = false;
        Rect hole = default;
        for (int i = 0; i < _reward.CardSlots; i++)
        {
            var card = _reward.Card(i);
            if (!card.gameObject.activeInHierarchy) continue;
            var r = _overlay.LocalRectOf(card);
            hole = any ? Rect.MinMaxRect(Mathf.Min(hole.xMin, r.xMin), Mathf.Min(hole.yMin, r.yMin), Mathf.Max(hole.xMax, r.xMax), Mathf.Max(hole.yMax, r.yMax)) : r;
            any = true;
        }
        if (!any) { Hide(); return; }
        hole = Rect.MinMaxRect(hole.xMin - _rewardPad, hole.yMin - _rewardPad, hole.xMax + _rewardPad, hole.yMax + _rewardPad);
        // Words only: a hand on the middle card read as the one to take.
        PointHole(step, _reward, hole);
    }

    // ---- the fight: the throw lesson ----

    private void TickFight(RunManager run, TutorialStepId step)
    {
        if (_holding) { TickThrowHold(run); return; }
        Hide();
        if (step != TutorialStepId.ThrowItem) return;
        var g = Gestures;
        if (g == null)
        {
            Debug.LogWarning("[Tutorial] No BellyView to point at - ThrowItem is passed.", this);
            Pass(step);
            return;
        }
        // Not on the walk to the next tunnel, nor while a finger is busy or the run stands still.
        if (g.Pressed || run.WalkT > 0f || run.StandsStill) { _spitWait = _spitDelay; return; }
        var foe = PickFoe(run);
        if (foe == null) { _spitWait = _spitDelay; return; }
        if ((_spitWait -= Time.unscaledDeltaTime) > 0f) return;
        var item = ThrowGift(run, out bool given);
        if (item == null) { _spitWait = _spitDelay; return; }
        _holding = true;
        _spitItem = item;
        _spitFoe = foe;
        _spitRun = run.Stats;
        _spitBase = run.Stats.Spits;
        // One put into the tray now is seen arriving first (hidden from this frame on); one the player already had is
        // thrown at once.
        _throwT = given ? 0f : -1f;
        if (given) TickThrowArrival(run);
    }

    // The weapon the lesson throws: _throwItem put into the tray (once a fight, when the tray has room; `given`), so that
    // nothing the player kept is thrown away; else the cheapest tray item.
    private ItemInstance ThrowGift(RunManager run, out bool given)
    {
        given = false;
        if (!_throwGiven && !string.IsNullOrEmpty(_throwItem) && run.Data.HasItem(_throwItem))
        {
            _throwGiven = true;
            var it = run.MakeItem(_throwItem, 1);
            if (run.AddToTray(it)) { given = true; return it; }
        }
        return PickSpitItem(run);
    }

    // The weapon arriving (see _throwCaption): the hole round its tray cells, the item hidden, then popping in with the
    // merge's ring and chime. Nothing can be taken meanwhile. True while it is shown; then the throw's hand comes.
    private bool TickThrowArrival(RunManager run)
    {
        if (!_spitItem.InTray) { _throwT = -1f; return false; }
        _guide = Guide.Block;
        float was = _throwT;
        _throwT += Time.unscaledDeltaTime;
        if (_throwT >= _throwDelay + _throwLook) { _throwT = -1f; return false; }
        if (was < _throwDelay && _throwT >= _throwDelay)
        {
            run.Feedback.ItemFx(FxKind.MergeFx, _spitItem);
            run.Feedback.Sound(Sfx.Merge);
        }
        _belly.PopInTray(_spitItem, (_throwT - _throwDelay) / Mathf.Max(0.01f, _throwPop));
        var f = _belly.Gestures.Frame;
        ShapeMath.Bounds(_spitItem.Cells, out int bw, out int bh);
        float x0 = f.TrayX0(run.Tray) + _spitItem.Tx * f.Cell, y0 = f.TrayTop + _spitItem.Ty * f.Cell;
        Rect hole = HoleOf(x0 - _spitPad, y0 - _spitPad, x0 + bw * f.Cell + _spitPad, y0 + bh * f.Cell + _spitPad);
        // The tray as its target, so the throw's hand on the weapon is a new show.
        PointHole(TutorialStepId.ThrowItem, run.Tray, hole, _throwCaption);
        return true;
    }

    private void TickThrowHold(RunManager run)
    {
        if (_progress.Passed(TutorialStepId.ThrowItem) || run.Stats != _spitRun) { ReleaseHold(); return; }
        if (run.Stats.Spits > _spitBase)
        {
            // Released before the step is saved, so the throw flies on a live clock.
            ReleaseHold();
            Pass(TutorialStepId.ThrowItem);
            return;
        }
        if (_throwT >= 0f && TickThrowArrival(run)) return;
        var g = _belly.Gestures;
        bool pressed = g.Pressed;
        _overlay.SetHandVisible(!pressed);
        if (pressed && _shown == TutorialStepId.ThrowItem) return;
        // The weapon went into the belly instead: the next one in the tray, or no lesson this time.
        if (!_spitItem.InTray || _spitItem.Stun > 0f) _spitItem = PickSpitItem(run);
        if (_spitFoe == null || !_spitFoe.CanBeHit) _spitFoe = PickFoe(run);
        if (_spitItem == null || _spitFoe == null)
        {
            ReleaseHold();
            _spitWait = _spitDelay;
            return;
        }
        var f = g.Frame;
        var r = run.Data.Rules;
        var eye = _belly.Eye;
        var p = FpvProjection.Project(r, _spitFoe.X, _spitFoe.Y, eye.CamX, eye.Bob);
        PressCell(f, run, _spitItem, out float ix, out float iy);
        float left = Mathf.Min(ix, p.X) - _spitPad, right = Mathf.Max(ix, p.X) + _spitPad;
        float grow = Mathf.Max(0f, _spitMinWidth - (right - left)) / 2f;
        Rect hole = HoleOf(left - grow, p.Y - _spitFoeRise * p.K - _spitPad, right + grow, f.Bottom + LogicalFrame.Width);
        // Onto the foe itself (see BellyDropPoint), kept above the spit line so a hand that is copied is a throw. The hole
        // opens out from the weapon's tray cells up to the enemy rather than jumping there.
        PointDrag(TutorialStepId.ThrowItem, _spitItem, hole, Local(ix, iy), Local(p.X, Mathf.Min(p.Y, r.Layout.SpitLineY - _spitLineGap)), true);
        _overlay.SetHandVisible(!pressed);
    }

    private void ReleaseHold()
    {
        _holding = false;
        _throwT = -1f;
        _spitItem = null;
        _spitFoe = null;
        Hide();
    }

    // The cheapest tray item (lowest star) that can be picked up.
    private static ItemInstance PickSpitItem(RunManager run)
    {
        var tray = run.Tray.ItemList;
        ItemInstance best = null;
        for (int i = 0; i < tray.Count; i++)
        {
            var it = tray[i];
            if (it.Stun > 0f || (best != null && it.Star >= best.Star)) continue;
            best = it;
        }
        return best;
    }

    // The nearest foe that can be hit and stands on screen above the spit line.
    private Enemy PickFoe(RunManager run)
    {
        var r = run.Data.Rules;
        var eye = _belly.Eye;
        var foes = run.Combat.EnemyList;
        Enemy best = null;
        float bestY = float.MinValue;
        for (int i = 0; i < foes.Count; i++)
        {
            var e = foes[i];
            if (!e.CanBeHit) continue;
            var p = FpvProjection.Project(r, e.X, e.Y, eye.CamX, eye.Bob);
            if (p.Y <= bestY || p.Y > r.Layout.SpitLineY - _spitLineGap || p.X < 0f || p.X > LogicalFrame.Width) continue;
            best = e;
            bestY = p.Y;
        }
        return best;
    }

    // ---- the menu ----

    private void TickMenu(TutorialStepId step)
    {
        if (!MenuReady()) { Hide(); return; }
        switch (step)
        {
            case TutorialStepId.DragItem:
            case TutorialStepId.LootTray:
            case TutorialStepId.StartFight:
            case TutorialStepId.RoguelikeSkill:
            case TutorialStepId.MergeItem:
            case TutorialStepId.MergeMaxItem:
            case TutorialStepId.ThrowItem:
            case TutorialStepId.FinishRun:
            case TutorialStepId.FinishSecondRun:
                // A run step on the menu: back into a run.
                PointPlay(TutorialStepId.FinishRun);
                return;
            case TutorialStepId.EquipmentMenu:
                if (!GearToPutOn()) { PassGear(); return; }
                if (OnTab(MenuScreen.Tab.Equipment, _equipmentPage)) { Pass(step); return; }
                // The tab opens first: its icon flies onto it ("Equipment unlocked!"), then the hand comes (MenuReady
                // waits for the reveal).
                if (_progress.EquipmentShut)
                {
                    Hide();
                    _menu.RevealTab(MenuScreen.Tab.Equipment, () => _progress.MarkSeen(TutorialProgress.EquipmentKey));
                    return;
                }
                PointTab(step, MenuScreen.Tab.Equipment);
                return;
            // One tap puts the best gear on every slot (the user's call, 2026-12-03: a gear card, then its popup's Equip,
            // was one step too many). Passed once nothing in the bag beats what is on: Auto Equip was pressed (or the
            // gear went on some other way). Off the Equipment page: its tab first.
            case TutorialStepId.AutoEquip:
                if (!GearToPutOn()) { Pass(step); return; }
                if (OnTab(MenuScreen.Tab.Equipment, _equipmentPage)) PointUi(step, (RectTransform)_autoEquip.transform);
                else PointTab(step, MenuScreen.Tab.Equipment);
                return;
            case TutorialStepId.NextMatch:
                // The menu is the player's (more gear to look at: the designer's feedback, 2026-11-14) until they come
                // back to the Play tab on their own; there, the dim and the hand on PLAY, and nothing else answers: the
                // second run is not to be put off (the user's call, 2026-12-10; it was a hand alone, every tab live).
                // No hand drags them off the Equipment page.
                if (OnTab(MenuScreen.Tab.Play, _playPage)) PointUi(step, _playPage.StartButton);
                else Hide();
                return;
            case TutorialStepId.TalentMenu:
                if (OnTab(MenuScreen.Tab.Talents, _talentPage)) { Pass(step); return; }
                if (!EnsureTalentDraw())
                {
                    Debug.LogWarning("[Tutorial] No talent left to draw - the talent steps are passed.", this);
                    Pass(TutorialStepId.TalentMenu);
                    Pass(TutorialStepId.TalentLearn);
                    return;
                }
                // The Encyclopedia opens with the Talents (the unlock table, 2026-12-04): its reveal first, then the
                // Talents', so the hand follows the reveal of the tab it points at.
                if (_progress.EncyclopediaShut)
                {
                    Hide();
                    _menu.RevealTab(MenuScreen.Tab.Encyclopedia, () => _progress.MarkSeen(TutorialProgress.EncyclopediaKey));
                    return;
                }
                // The tab opens first: its icon flies onto it, then the hand comes (MenuReady waits for the reveal).
                if (_progress.TalentsShut)
                {
                    Hide();
                    _menu.RevealTab(MenuScreen.Tab.Talents, () => _progress.MarkSeen(TutorialProgress.TalentsKey));
                    return;
                }
                PointTab(step, MenuScreen.Tab.Talents);
                return;
            case TutorialStepId.TalentLearn:
                var next = _ui.Talents.NextDraw();
                // Drawn (the reveal has played and closed), or nothing left to draw.
                if (!next.IsValid || next.Step != _drawStep || !EnsureTalentDraw()) { Pass(step); return; }
                if (OnTab(MenuScreen.Tab.Talents, _talentPage)) PointUi(step, _talentPage.DrawButton);
                else PointTab(step, MenuScreen.Tab.Talents);
                return;
            default:
                Hide();
                return;
        }
    }

    // Nothing else on the menu wants the player: no intro, no bite into a run, no popup, no saved run still to offer, no
    // popup the menu is still to offer as it opens (Greeting: the Daily Login may come mid-guide since it opens on the
    // second launch), no talent reveal, no unlock news still to play or playing (the news come first; their reveal sits
    // under this overlay). A Nightmare's news is held until the second run is played (TutorialRuntime.HoldsNightmare),
    // so it is not one of them before that; after it, it plays first (the Play tab) and the Talents' reveal waits for it.
    private bool MenuReady() =>
        _menu.IsOpen && !_intro.Playing && !_dive.Playing && !_dialogs.IsOpen && !_menu.ResumePending && !_menu.Greeting &&
        !_reveal.Playing && !_menu.Revealing && !_menu.NewsWaiting;

    private bool OnTab(MenuScreen.Tab tab, MenuPage page) => _menu.CurrentTab == tab && page.IsSettled;

    // The Play tab, then PLAY.
    private void PointPlay(TutorialStepId id)
    {
        if (OnTab(MenuScreen.Tab.Play, _playPage)) PointUi(id, _playPage.StartButton);
        else PointTab(id, MenuScreen.Tab.Play);
    }

    // A tab-bar tab, with `id`'s words and the tabs' fingertip.
    private void PointTab(TutorialStepId id, MenuScreen.Tab tab) => PointUi(id, _menu.TabRect(tab), _tabHandOffset);

    // Some slot of the Mimic would take a better item from the gear bag (or an empty one any): what Auto Equip does.
    // With none (no gear at all), the Equipment steps have nothing to show.
    private bool GearToPutOn() => _ui.Equipment.Service.CanAutoEquip(EquipmentManager.MimicId);

    private void PassGear()
    {
        Debug.Log("[Tutorial] No gear to put on - the Equipment steps are passed.");
        Pass(TutorialStepId.EquipmentMenu);
        Pass(TutorialStepId.AutoEquip);
    }

    // The guided draw must be affordable: a hand on a DRAW that refuses would teach that the button is broken, so the
    // wallet is topped up to the first draw's price once if it is short. False only when the path is used up.
    private bool EnsureTalentDraw()
    {
        var next = _ui.Talents.NextDraw();
        if (!next.IsValid) return false;
        int missing = next.Cost - _ui.Coins.Coins;
        if (!_topped && missing > 0)
        {
            _ui.Coins.Add(missing);
            _ui.Save.Write();
            Debug.Log("[Tutorial] Topped the wallet up by " + missing + " coins for the guided talent draw.");
        }
        _topped = true;
        return true;
    }

    // ---- pointing ----

    private void PointUi(TutorialStepId id, RectTransform target) => PointUi(id, target, Presentation(id).handOffset);

    private void PointUi(TutorialStepId id, RectTransform target, Vector2 handOffset)
    {
        if (target == null || !target.gameObject.activeInHierarchy) { Hide(); return; }
        Rect hole = _overlay.LocalRectOf(target);
        hole = Rect.MinMaxRect(hole.xMin - _uiPad, hole.yMin - _uiPad, hole.xMax + _uiPad, hole.yMax + _uiPad);
        PointTap(id, target, hole, handOffset);
    }

    // A tap in `hole` (the fingertip at its centre plus handOffset), for `target`.
    private void PointTap(TutorialStepId id, object target, Rect hole, Vector2 handOffset)
    {
        Vector2 point = hole.center + handOffset;
        if (!_overlay.IsShowing || _shown != id || _shownTarget != target)
        {
            _overlay.ShowTap(hole, point, Presentation(id).caption, Presentation(id).captionGap);
            _shown = id;
            _shownTarget = target;
            _lastHole = hole;
            return;
        }
        // The same button somewhere else (the tab bar rising, a page settling): followed, the loop not restarted.
        if (hole == _lastHole) return;
        _overlay.Move(hole, point);
        _lastHole = hole;
    }

    // The hole and the caption with no hand, for `target`.
    private void PointHole(TutorialStepId id, object target, Rect hole) => PointHole(id, target, hole, Presentation(id).caption);

    // The same with other words than the step's (at the step's caption gap). With `tapped`, a tap anywhere runs it.
    private void PointHole(TutorialStepId id, object target, Rect hole, string caption, System.Action tapped = null)
    {
        if (!_overlay.IsShowing || _shown != id || _shownTarget != target)
        {
            _overlay.ShowHole(hole, caption, Presentation(id).captionGap, tapped);
            _shown = id;
            _shownTarget = target;
            _lastHole = hole;
            return;
        }
        if (hole == _lastHole) return;
        _overlay.Move(hole, hole.center);
        _lastHole = hole;
    }

    // easeHole: a hole already up for something else moves there over TutorialOverlay._holeMoveTime. caption: other
    // words than the step's (at the step's caption gap).
    private void PointDrag(TutorialStepId id, object target, Rect hole, Vector2 from, Vector2 to, bool easeHole = false, string caption = null)
    {
        if (!_overlay.IsShowing || _shown != id || _shownTarget != target)
        {
            _overlay.ShowDrag(hole, from, to, caption ?? Presentation(id).caption, Presentation(id).captionGap, easeHole);
            _shown = id;
            _shownTarget = target;
        }
        else if (hole != _lastHole || from != _lastFrom || to != _lastTo) _overlay.MoveDrag(hole, from, to);
        _lastHole = hole;
        _lastFrom = from;
        _lastTo = to;
    }

    private void Hide()
    {
        _shown = TutorialStepId.None;
        _shownTarget = null;
        _overlay.Hide();
    }

    // ---- belly geometry (logical px, y down, as BellyFrame draws it), into the overlay's space ----

    private Vector2 Local(float x, float y) => _overlay.LocalPointOf(LogicalFrame.ToWorld(x, y), _belly.Camera);

    private Rect HoleOf(float x0, float y0, float x1, float y1)
    {
        Vector2 a = Local(x0, y0), b = Local(x1, y1);
        return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }

    // Where a finger takes the item up: the middle of its cell nearest the middle of its box (the box's middle may be
    // an empty corner of an L), in the belly or the tray.
    private static void PressCell(BellyFrame f, RunManager run, ItemInstance it, out float x, out float y)
    {
        ShapeMath.Bounds(it.Cells, out int bw, out int bh);
        var cells = it.Cells;
        float cx = 0.5f, cy = 0.5f, best = float.MaxValue;
        for (int i = 0; i < cells.Count; i++)
        {
            float dx = cells[i].X + 0.5f - bw / 2f, dy = cells[i].Y + 0.5f - bh / 2f;
            float d = dx * dx + dy * dy;
            if (d >= best) continue;
            best = d;
            cx = cells[i].X + 0.5f;
            cy = cells[i].Y + 0.5f;
        }
        if (it.InBag)
        {
            x = f.X0 + (it.Gx + cx) * f.Cell;
            y = f.Top + (it.Gy + cy) * f.Cell;
        }
        else
        {
            x = f.TrayX0(run.Tray) + (it.Tx + cx) * f.Cell;
            y = f.TrayTop + (it.Ty + cy) * f.Cell;
        }
    }

    private Vector2 PressPoint(BellyFrame f, RunManager run, ItemInstance it)
    {
        PressCell(f, run, it, out float x, out float y);
        return Local(x, y);
    }

    // An item where it lies: its shelf place, else where a finger takes it up. A merge's hand goes from one twin to the
    // other, not to where the finger will be: a held item is drawn DragLift above the finger (BellyGestures.EvalDrop),
    // but a hand stopping there read as pointing at the wrong cell (the user's call, 2026-11-04: "drag from this tooth
    // to that tooth"). The player drops by the lifted item and its drop highlight, as in any drag.
    private Vector2 PlacePoint(BellyFrame f, RunManager run, ItemInstance it, FloorLoot floor) =>
        floor != null ? Local(floor.ShelfX, floor.ShelfY) : PressPoint(f, run, it);

    // A belly spot: the middle of the item's box at (gx, gy).
    private Vector2 BellyDropPoint(BellyFrame f, ItemInstance it, int gx, int gy)
    {
        ShapeMath.Bounds(it.Cells, out int bw, out int bh);
        return Local(f.X0 + (gx + bw / 2f) * f.Cell, f.Top + (gy + bh / 2f) * f.Cell);
    }

    // ---- presentation ----

    private StepPresentation Presentation(TutorialStepId id)
    {
        if (_steps != null)
            for (int i = 0; i < _steps.Length; i++)
                if (_steps[i].id == id) return _steps[i];
        return new StepPresentation { id = id };
    }
}
