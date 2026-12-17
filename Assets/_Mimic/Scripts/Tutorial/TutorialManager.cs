using System;
using System.Collections.Generic;
using UnityEngine;

// The first-run guide: which step the player is on, what it waits for, what the overlay points at and what the guide's
// speaker says (since 2026-12-16 in a dialog box, TutorialOverlay). It sits on the UIRoot root beside the meta managers;
// the overlay and the menu pieces it points at are in the same prefab, the belly and the HUD are scene references (wired
// on the scene instance, like UIManager._game).
//
// The ladder (TutorialStepId, one number in MetaSave.Tutorial), rewritten on 2026-12-16 to teach the basics only (the
// user's call: the guided run before walked the bow up to the top star). The first run: the speaker says hello
// (Welcome), the hand drags the start kit from the shelf into the belly (DragItem) and taps FIGHT (StartFight); after
// wave 1 the draft is picked (PickPower); in the next prep the shelf is shown with the loot on it (Loot), the hand walks
// one twin onto its belly twin (MergeItem), and a last talk says a tap turns an item and what is left on the shelf is
// sold at FIGHT (Shelf). The rest of the run is the player's (FinishRun). On the menu: PLAY once the player is on the
// Play tab (NextMatch), that run played out (FinishSecondRun), then the Encyclopedia tab's reveal (EncyclopediaMenu).
//
// Beside the ladder, a lesson for each feature tab as it opens (keys in MetaSave.TutorialSeen), after the tab's own
// reveal: the Skill Tree's (it opens with chapter 1's first win): the tab, then UNLOCK on its first node; the Rune tab's
// (it opens after the second run): the tab, the gift rune in the bag, then EQUIP.
//
// Every step is resolved each frame from the game's state, never scripted: it names its goal, and the hand points at
// whatever has to be done next to reach it from where the game actually is. It passes on the frame its goal is met, and
// a step with nothing to point at once its moment has come (no twins) is passed, never waited on. A run step seen from
// the menu (the app killed mid-run, the run lost or left before the lesson) points back at PLAY, and the next run is the
// guided one again until the first run is played out.
//
// Gameplay asks which touch a lesson takes through TutorialRuntime. The steps are passed through the save at once.
public class TutorialManager : MonoBehaviour
{
    // What the speaker says for a step or a moment, and where the fingertip sits on a tapped button.
    [Serializable]
    public class Say
    {
        // The ladder step these words are for (in _steps); None for a moment of its own (the manager's other fields).
        public TutorialStepId id;
        // A lesson that shows a move says them all at once, a line each; a talk says them one after another, a tap each.
        [TextArea] public string[] lines;
        // From the centre of a tapped button, design px (x right, y up).
        public Vector2 handOffset;

        public string Words => lines == null || lines.Length == 0 ? "" : string.Join("\n", lines);
    }

    // A wave of the guided run (RunManager wave index `wave`): its foes' HP and damage times `hp` / `dmg` (bosses and
    // summons too), and its spawn times (so its gaps too) times `pace` (0.7: they come 30% sooner and closer together).
    [Serializable]
    public struct WaveTuning
    {
        public int wave;
        public float hp;
        public float dmg;
        public float pace;
    }

    // `count` copies of `item` at `star` among what a wave's normal foes drop (RunManager wave index `wave`).
    [Serializable]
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
    [SerializeField] private UiDialogs _dialogs;
    [SerializeField] private IntroComic _intro;
    [SerializeField] private DiveCurtain _dive;
    [SerializeField] private RewardOverlay _reward;
    [Header("Scene (wired on the scene instance)")]
    [SerializeField] private BellyView _belly;
    [SerializeField] private HudView _hud;
    [Header("Words")]
    // One per ladder step that shows anything (FinishSecondRun and EncyclopediaMenu show none).
    [SerializeField] private Say[] _steps;
    // DragItem's words while the hand walks a booster next to an item it buffs (the kit's clover next to the bow).
    [SerializeField] private Say _buff;
    // A run step seen on the menu: the Play tab, then PLAY.
    [SerializeField] private Say _backToRun;
    [Header("Feature lessons")]
    // The Skill Tree's: its tab, then UNLOCK on the first node; a talk instead when the wallet is short.
    [SerializeField] private Say _skillTab;
    [SerializeField] private Say _skillUnlock;
    [SerializeField] private Say _skillShort;
    // The Rune tab's: its tab, the gift rune in the bag, EQUIP in its popup.
    [SerializeField] private Say _runeTab;
    [SerializeField] private Say _runeCell;
    [SerializeField] private Say _runeEquip;
    [Header("The guided run (chapter 1 until FinishRun is passed)")]
    // What the first wave's normal foes drop between them instead of the rolled loot (until MergeItem is passed): a twin
    // of a kit item, for MergeItem.
    [SerializeField] private ScriptedLoot[] _waveLoot;
    // PickPower's draft: these mutation cards, then new items (one star) up to the draft's size.
    [SerializeField] private string[] _draftMutations;
    // MergeItem walks a pair of this item alone (the kit's and the one wave 1 dropped); any other pair is the player's.
    [SerializeField] private string _mergeItem;
    // The guided run's foes, wave by wave (empty: chapter 1 as it is). Measured with the greedy bot, see tutorial.md.
    [SerializeField] private WaveTuning[] _waveTuning;
    [Header("Belly lessons")]
    // Seconds after the field has walked out of the dark before the dim comes over it (the slime's first line shows).
    [SerializeField] private float _boardDelay;
    // Logical px of clear space above the stats bar (the belly cutout) or round the shelf (the shelf cutout).
    [SerializeField] private float _boardPad;
    [Header("Reward")]
    // Seconds after the cards are dealt before the dim comes; design px of clear space round them.
    [SerializeField] private float _rewardDelay;
    [SerializeField] private float _rewardPad;
    [Header("Menu")]
    // Design px of clear space round a pointed button.
    [SerializeField] private float _uiPad;
    // Where the fingertip sits from the centre of a tab-bar tab (any step's), design px.
    [SerializeField] private Vector2 _tabHandOffset;

    private static readonly Say Silent = new Say { lines = new string[0] };

    private readonly List<ItemInstance> _owned = new List<ItemInstance>(40);
    // Merge candidates (belly, then shelf) and their shelf places (null off the shelf).
    private readonly List<ItemInstance> _cands = new List<ItemInstance>(48);
    private readonly List<FloorLoot> _candFloor = new List<FloorLoot>(48);
    private TutorialProgress _progress;
    private RunPhase _phase = RunPhase.Menu;
    // The ladder step the cached targets below belong to.
    private TutorialStepId _entered = TutorialStepId.None;
    private float _boardWait, _rewardWait;
    // FIGHT waits for this prep's lesson (TickPrep sets it each frame).
    private bool _fightShut;
    // What the belly takes this frame (AllowsPick / AllowsDrop): anything, nothing, or the lesson's one move.
    private enum Guide { None, Block, Drag, Merge }
    private Guide _guide;
    // What the overlay shows (the words), and for what (a RectTransform, an item; null for a talk), so a frame that
    // changes nothing costs nothing.
    private Say _shown;
    private object _shownTarget;
    private Rect _lastHole;
    private Vector2 _lastFrom, _lastTo;
    // DragItem: the kit item on the shelf (and its place there) and the belly cell the hand walks it to (a hint: any free
    // spot is taken); whether it is a booster going next to an item it buffs (_buff's words).
    private ItemInstance _dragItem;
    private FloorLoot _dragFloor;
    private int _dragGx, _dragGy;
    private bool _dragBuffs;
    // MergeItem: the twin that is dragged and the one it lands on (their shelf places, or null); the run's merges when
    // the step was first seen.
    private ItemInstance _pairFrom, _pairTo;
    private FloorLoot _pairFromFloor, _pairToFloor;
    private RunStats _mergeRun;
    private int _mergeBase;
    // A feature lesson ended on its tab: NextMatch points back at the Play tab (else it waits for the player there).
    private bool _backToPlay;
    // What a talk's last tap does, made once (a talk is asked for every frame it is up).
    private Action _passWelcome, _passLoot, _passShelf, _endSkillLesson;
    // For the cheats (reset / skip).
    public TutorialProgress Progress => _progress;

    // A lesson takes only what its hand shows (the user's call, 2026-11-13: "100%", nothing else): the one item it
    // points at, let go only where the hand goes, no turn. Set every frame from the step's state, not from the dim, so
    // the lesson holds while the dim waits (the field arriving) too.
    public bool AllowsPick(ItemInstance item)
    {
        switch (_guide)
        {
            case Guide.Block: return false;
            case Guide.Drag: return item == _dragItem;
            case Guide.Merge: return item == _pairFrom;
            default: return true;
        }
    }

    // DragItem: into any free belly spot (the hand's spot is a hint only: the designer's feedback, 2026-11-14); a merge:
    // onto its twin. Anything else goes back.
    public bool AllowsDrop(ItemInstance item, DropZone zone, int gx, int gy, ItemInstance merge, ItemInstance swap, bool valid)
    {
        switch (_guide)
        {
            case Guide.Block: return false;
            case Guide.Drag:
                return item == _dragItem && zone == DropZone.Bag && valid && merge == null && swap == null;
            case Guide.Merge: return item == _pairFrom && merge == _pairTo;
            default: return true;
        }
    }

    public bool AllowsMerge(ItemInstance item, ItemInstance into) =>
        _guide == Guide.None || (_guide == Guide.Merge && item == _pairFrom && into == _pairTo);

    public bool AllowsTurn => _guide == Guide.None;

    public bool EncyclopediaShut => _progress != null && _progress.EncyclopediaShut;

    public bool HoldsNightmare => _progress != null && _progress.NightmareHeld;

    public bool LocksRunButtons => InGuidedRun(_ui.Game != null ? _ui.Game.Run : null);

    // The first-run guide's run: chapter 1 until the first run ends (FinishRun), whichever try it is.
    private bool InGuidedRun(RunManager run) =>
        _progress != null && run != null && run.Phase != RunPhase.Menu && run.ChapterIndex == 0 && !_progress.Passed(TutorialStepId.FinishRun);

    // No item that makes coins (the Coin Pouch) in the guided run (TutorialRuntime.KeepsItemOff). Asked while the run is
    // set up too, so the run's phase is not asked.
    public bool KeepsItemOff(RunManager run, ItemDef item) =>
        _progress != null && run != null && run.ChapterIndex == 0 && !_progress.Passed(TutorialStepId.FinishRun)
        && item.Coins > 0f;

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

    public bool AllowsFight => !_fightShut;

    public bool WaveLoot(int wave, List<string> ids, List<int> stars)
    {
        ids.Clear();
        stars.Clear();
        if (_progress == null || _progress.Passed(TutorialStepId.MergeItem) || _waveLoot == null) return false;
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
        if (_progress == null || _progress.Current != TutorialStepId.PickPower || _draftMutations == null || _draftMutations.Length == 0)
            return false;
        mutations.AddRange(_draftMutations);
        return true;
    }

    private void Awake()
    {
        if (_overlay == null || _ui == null || _menu == null || _playPage == null || _dialogs == null || _intro == null ||
            _dive == null || _reward == null)
        {
            Debug.LogError("[TutorialManager] wire its parts on UIRoot; the guide stays off", this);
            enabled = false;
            return;
        }
        _progress = new TutorialProgress(_ui.Save);
        _progress.Migrate();
        _passWelcome = () => Pass(TutorialStepId.Welcome);
        _passLoot = () => Pass(TutorialStepId.Loot);
        _passShelf = () => Pass(TutorialStepId.Shelf);
        _endSkillLesson = () => EndLesson(TutorialProgress.SkillTreeKey);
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
        // The belly is free unless this frame's lesson says otherwise (the ticks below).
        _guide = Guide.None;
        // The pause panel sits under this overlay: the dim comes off until it is closed.
        if (game.IsPaused) { Hide(); return; }
        // The menu's lessons dim lighter than the run's (TutorialOverlay._menuDimColor).
        _overlay.SetMenuDim(run.Phase == RunPhase.Menu);
        switch (run.Phase)
        {
            case RunPhase.Menu: TickMenu(step); break;
            case RunPhase.Prep: TickPrep(game, run, step); break;
            case RunPhase.Reward: TickReward(step); break;
            default: Hide(); break;
        }
    }

    // ---- the ladder ----

    private void OnPhase(RunPhase now)
    {
        var was = _phase;
        _phase = now;
        ResetMoment();
        var step = _progress.Current;
        if (was == RunPhase.Menu && now == RunPhase.Prep)
        {
            _backToPlay = false;
            if (step == TutorialStepId.NextMatch) Pass(step);
        }
        else if (now == RunPhase.Fight && step == TutorialStepId.StartFight) Pass(step);
        // The draft was picked.
        else if (was == RunPhase.Reward && now == RunPhase.Prep && step == TutorialStepId.PickPower) Pass(step);
        // Won, lost or left for the menu: the run is over either way.
        else if ((now == RunPhase.Over || now == RunPhase.Menu) &&
                 (step == TutorialStepId.FinishRun || step == TutorialStepId.FinishSecondRun)) Pass(step);
    }

    // A new moment (a phase change, a cheat's jump): nothing shown, FIGHT open, every wait from its start.
    private void ResetMoment()
    {
        Hide();
        _fightShut = false;
        _boardWait = _boardDelay;
        _rewardWait = _reward.DealTime + _rewardDelay;
    }

    // Tools > Mimic > Cheats > Tutorial: the guide is put on `step` (None: every lesson taken), backwards too, as a save
    // on that step has it (TutorialProgress.JumpTo). Whatever the old step showed is let go; the next frame finds the new
    // step's moment in the game's state, as for any step.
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
        _dragFloor = null;
        ClearPair();
        _mergeRun = null;
    }

    private void Pass(TutorialStepId step) => _progress.MarkCompleted(step);

    // ---- prep: hello, the start kit, FIGHT, the loot, a merge, the shelf ----

    private void TickPrep(MimicGameManager game, RunManager run, TutorialStepId step)
    {
        var g = Gestures;
        switch (step)
        {
            case TutorialStepId.Welcome:
                TalkInRun(game, run, null, Presentation(step), _passWelcome);
                return;
            case TutorialStepId.DragItem:
                if (g == null)
                {
                    // No belly to point at is no reason to hold FIGHT back for ever.
                    Debug.LogWarning("[Tutorial] No BellyView to point at - DragItem is passed.", this);
                    Pass(step);
                    return;
                }
                if (!WalkKit(game, run)) Pass(step);
                return;
            // The kit can be back on the shelf with DragItem passed: the app was killed after it was laid out (the run
            // save is the prep's start), or the run was left and played again. FIGHT alone would send an empty belly
            // into the fight with every move refused, so the hand walks the kit in again first (DragItem's words).
            case TutorialStepId.StartFight:
                if (!WalkKit(game, run)) TickFightButton();
                return;
            // From wave index 1's prep (the first loot on the shelf); before it (a cheat's jump) the prep is the player's.
            case TutorialStepId.Loot:
                if (run.Wave < 1 || g == null) { Free(); return; }
                TalkInRun(game, run, ShelfHole(g.Frame), Presentation(step), _passLoot);
                return;
            case TutorialStepId.MergeItem:
                TickMerge(game, run);
                return;
            case TutorialStepId.Shelf:
                if (run.Wave < 1 || g == null) { Free(); return; }
                TalkInRun(game, run, BellyHole(g.Frame), Presentation(step), _passShelf);
                return;
            // Every later prep is the player's.
            default:
                Free();
                return;
        }
    }

    private BellyGestures Gestures => _belly != null ? _belly.Gestures : null;

    // Nothing shown, every move and FIGHT open.
    private void Free()
    {
        _fightShut = false;
        _guide = Guide.None;
        Hide();
    }

    // The field walks out of the dark first, then a breath for the slime's first line.
    private bool BoardReady(MimicGameManager game, RunManager run)
    {
        if (game.Arriving || run.CurrentWave == null) { _boardWait = _boardDelay; Hide(); return false; }
        if (_boardWait > 0f) { _boardWait -= Time.unscaledDeltaTime; Hide(); return false; }
        return true;
    }

    // A talk in a prep: nothing moves and FIGHT waits until its last line is tapped away (`done` passes the step).
    private void TalkInRun(MimicGameManager game, RunManager run, Rect? hole, Say say, Action done)
    {
        _fightShut = true;
        _guide = Guide.Block;
        if (!BoardReady(game, run)) return;
        if (Celebrating(run)) { Hide(); return; }
        Talk(say, hole, done);
    }

    // The start kit, one shelf item after another (the bow, the clover next to it, the star: PickDragIn), each to its
    // spot in the belly. False once nothing left on the shelf fits the belly (or there is no belly to point at): the kit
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
            // The finger's own item may still land; once it has, nothing left on the shelf fits.
            if (pressed) { Hide(); return true; }
            _fightShut = false;
            return false;
        }
        _fightShut = true;
        _guide = Guide.Drag;
        if (!BoardReady(game, run)) return true;
        var say = _dragBuffs && _buff != null && _buff.lines != null && _buff.lines.Length > 0 ? _buff : Presentation(TutorialStepId.DragItem);
        // The player's own finger is doing it: the hand steps aside, the dim stays as it was.
        _overlay.SetHandVisible(!pressed);
        if (pressed && _shown == say) return true;
        var f = g.Frame;
        PointDrag(say, _dragItem, BellyHole(f), PlacePoint(f, run, _dragItem, _dragFloor), BellyDropPoint(f, _dragItem, _dragGx, _dragGy));
        _overlay.SetHandVisible(!pressed);
        return true;
    }

    // FIGHT, and nothing else (no item moves).
    private void TickFightButton()
    {
        _fightShut = false;
        _guide = Guide.Block;
        // No HUD wired: no hand, but the step still passes on the FIGHT press.
        if (_hud == null || !_hud.FightShown) { Hide(); return; }
        PointUi(Presentation(TutorialStepId.StartFight), _hud.FightButton);
    }

    private bool DragInHolds(RunManager run) =>
        _dragItem != null && StillAt(run, _dragItem, _dragFloor) && !_dragItem.InBag && _dragItem.Stun <= 0f &&
        run.Bag.CanPlace(_dragItem, _dragGx, _dragGy);

    // The next kit item that fits the belly as it lies (the designer's flow, 2026-11-26: the bow, then the booster with
    // _buff's words): a booster that can land next to an item it buffs first, else the shelf's order with the boosters
    // last. Its spot is one where a buff touches (a booster next to an item it buffs, an item next to a booster that
    // buffs it) when there is one, the one nearest the belly's middle among them.
    private void PickDragIn(RunManager run)
    {
        _dragItem = null;
        _dragFloor = null;
        _dragBuffs = false;
        var floor = run.Combat.FloorList;
        int n = BellyLayout.Shelved(floor.Count);
        for (int i = 0; i < n && _dragItem == null; i++)
            if (Loose(floor[i]) && floor[i].Item.Def.Passive.IsPassive) TryDragIn(run.Bag, floor[i], true);
        for (int i = 0; i < n && _dragItem == null; i++)
            if (Loose(floor[i]) && !floor[i].Item.Def.Passive.IsPassive) TryDragIn(run.Bag, floor[i], false);
        for (int i = 0; i < n && _dragItem == null; i++)
            if (Loose(floor[i]) && floor[i].Item.Def.Passive.IsPassive) TryDragIn(run.Bag, floor[i], false);
        _dragBuffs = _dragItem != null && _dragBuffs && _dragItem.Def.Passive.IsPassive;
    }

    private static bool Loose(FloorLoot f) => f.State == FloorState.Floor && f.Item != null;

    // The shelf item `f` as the item walked in, at its best spot (see PickDragIn); with `buffOnly`, only a spot where a
    // buff touches.
    private void TryDragIn(Bag bag, FloorLoot f, bool buffOnly)
    {
        var it = f.Item;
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
                _dragFloor = f;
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

    // From wave index 1's prep (the loot on the shelf): the hand walks one _mergeItem pair together, a shelf twin onto
    // the belly's; passed on the first merge, or at once with no pair to walk. Other pairs are the player's (the
    // designer's feedback, 2026-11-14: the guide does not teach them one by one).
    private void TickMerge(MimicGameManager game, RunManager run)
    {
        // Not its moment in the run's first prep (no loot yet): the prep is the player's.
        if (run.Wave < 1) { Free(); return; }
        var g = Gestures;
        if (g == null)
        {
            Debug.LogWarning("[Tutorial] No BellyView to point at - MergeItem is passed.", this);
            Pass(TutorialStepId.MergeItem);
            return;
        }
        _fightShut = true;
        _guide = Guide.Block;
        // An evolution owns the screen (its banner): nothing to point at meanwhile.
        if (Celebrating(run)) { ClearPair(); Hide(); return; }
        if (_mergeRun != run.Stats) { _mergeRun = run.Stats; _mergeBase = run.Stats.Merges; }
        if (run.Stats.Merges > _mergeBase) { Pass(TutorialStepId.MergeItem); return; }
        bool pressed = g.Pressed;
        if (!pressed && !PairHolds(run)) PickPair(run);
        if (_pairFrom == null)
        {
            if (pressed) { Hide(); return; }
            Debug.Log("[Tutorial] No two " + _mergeItem + " can merge - MergeItem is passed.");
            Pass(TutorialStepId.MergeItem);
            return;
        }
        _guide = Guide.Merge;
        if (!BoardReady(game, run)) return;
        var say = Presentation(TutorialStepId.MergeItem);
        _overlay.SetHandVisible(!pressed);
        if (pressed && _shown == say) return;
        var f = g.Frame;
        PointDrag(say, _pairFrom, BellyHole(f), PlacePoint(f, run, _pairFrom, _pairFromFloor), PlacePoint(f, run, _pairTo, _pairToFloor));
        _overlay.SetHandVisible(!pressed);
    }

    // The belly and the shelf under it, from the stats bar down.
    private Rect BellyHole(BellyFrame f)
    {
        float top = f.StatsY - BellyFrame.StatsH / 2f - _boardPad;
        return HoleOf(-LogicalFrame.Width, top, 2f * LogicalFrame.Width, f.Bottom + LogicalFrame.Width);
    }

    // The shelf, from its well's top down.
    private Rect ShelfHole(BellyFrame f) =>
        HoleOf(-LogicalFrame.Width, f.ShelfY - _boardPad, 2f * LogicalFrame.Width, f.Bottom + LogicalFrame.Width);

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
        if (floor == null) return it.InBag;
        return floor.Item == it && floor.State == FloorState.Floor && run.Combat.FloorList.Contains(floor);
    }

    // The _mergeItem pair to walk together: onto a belly twin first, a shelf item taken first. Belly and the shelf's
    // items (not the leftovers past it).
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
            if (from.Stun > 0f || from.InBanner || from.Id != _mergeItem) continue;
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

    // ---- the reward draft ----

    private void TickReward(TutorialStepId step)
    {
        if (step != TutorialStepId.PickPower || !_reward.Visible) { Hide(); return; }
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
        PointHole(Presentation(step), _reward, hole);
    }

    // ---- the menu ----

    private void TickMenu(TutorialStepId step)
    {
        if (!MenuQuiet()) { Hide(); return; }
        // A feature's lesson, as soon as its tab has been revealed, comes before the ladder's next ask.
        if (TickSkillLesson() || TickRuneLesson()) return;
        if (_dialogs.IsOpen) { Hide(); return; }
        switch (step)
        {
            case TutorialStepId.Welcome:
            case TutorialStepId.DragItem:
            case TutorialStepId.StartFight:
            case TutorialStepId.PickPower:
            case TutorialStepId.Loot:
            case TutorialStepId.MergeItem:
            case TutorialStepId.Shelf:
            case TutorialStepId.FinishRun:
            case TutorialStepId.FinishSecondRun:
                // A run step on the menu: back into a run.
                PointPlay(_backToRun);
                return;
            case TutorialStepId.NextMatch:
                // The menu is the player's until they come back to the Play tab on their own (or right after a feature's
                // lesson, the hand shows the way back); there, the dim and the hand on PLAY, and nothing else answers: the
                // second run is not to be put off (the user's call, 2026-12-10).
                if (OnTab(MenuScreen.Tab.Play, _playPage)) PointUi(Presentation(step), _playPage.StartButton);
                else if (_backToPlay) PointTab(Presentation(step), MenuScreen.Tab.Play);
                else Hide();
                return;
            case TutorialStepId.EncyclopediaMenu:
                // The Encyclopedia opens after the second run (the unlock table, 2026-12-04): its icon flies onto its tab
                // ("Encyclopedia unlocked!"), and the step is passed once it has landed. No hand.
                if (!_progress.EncyclopediaShut) { Pass(step); return; }
                Hide();
                _menu.RevealTab(MenuScreen.Tab.Encyclopedia, () => _progress.MarkSeen(TutorialProgress.EncyclopediaKey));
                return;
            default:
                Hide();
                return;
        }
    }

    // Nothing else on the menu wants the player: no intro, no dive into a run, no saved run still to offer, no popup the
    // menu is still to offer as it opens (Greeting), no unlock news still to play or playing (the news come first; their
    // reveal sits under this overlay). A Nightmare's news is held until the second run is played
    // (TutorialRuntime.HoldsNightmare), so it is not one of them before that. A popup up is each lesson's to judge.
    private bool MenuQuiet() =>
        _menu.IsOpen && !_intro.Playing && !_dive.Playing && !_menu.ResumePending && !_menu.Greeting &&
        !_menu.Revealing && !_menu.NewsWaiting;

    private bool OnTab(MenuScreen.Tab tab, MenuPage page) => page != null && _menu.CurrentTab == tab && page.IsSettled;

    // The Play tab, then PLAY.
    private void PointPlay(Say say)
    {
        if (OnTab(MenuScreen.Tab.Play, _playPage)) PointUi(say, _playPage.StartButton);
        else PointTab(say, MenuScreen.Tab.Play);
    }

    // A tab-bar tab, with the tabs' fingertip.
    private void PointTab(Say say, MenuScreen.Tab tab) => PointUi(say, _menu.TabRect(tab), _tabHandOffset);

    // ---- the feature lessons ----

    // The Skill Tree's, once its tab is open and revealed (chapter 1 won): the tab, then UNLOCK on the first node (the
    // wallet short: a talk instead). Done once a node is unlocked; a tree with one already (a save from before the
    // lesson) needs none.
    private bool TickSkillLesson()
    {
        var tree = _ui.Skills;
        if (tree == null || !tree.Open || tree.RevealDue || _progress.Seen(TutorialProgress.SkillTreeKey)) return false;
        var page = _menu.PageOf(MenuScreen.Tab.SkillTree) as SkillTreePage;
        if (page == null || tree.Unlocked > 0 || tree.Next < 0) { EndLesson(TutorialProgress.SkillTreeKey); return false; }
        if (_dialogs.IsOpen) { Hide(); return true; }
        if (!OnTab(MenuScreen.Tab.SkillTree, page)) { PointTab(_skillTab, MenuScreen.Tab.SkillTree); return true; }
        if (!tree.CanAfford(tree.Next))
        {
            Talk(_skillShort, null, _endSkillLesson);
            return true;
        }
        page.PickNext();
        PointUi(_skillUnlock, page.UnlockButton);
        return true;
    }

    // The Rune tab's, once it is open and revealed (the second run played; its reveal gave a rune): the tab, the rune in
    // the bag, then EQUIP in its popup. Done once a rune is slotted.
    private bool TickRuneLesson()
    {
        var runes = _ui.Runes;
        if (runes == null || !runes.Open || runes.RevealDue || _progress.Seen(TutorialProgress.RuneKey)) return false;
        var page = _menu.PageOf(MenuScreen.Tab.Rune) as RunePage;
        if (page == null || AnySlotted(runes)) { EndLesson(TutorialProgress.RuneKey); return false; }
        var popup = _dialogs.Rune;
        if (_dialogs.Shows(popup))
        {
            var equip = popup.EquipButton;
            if (equip == null) { Hide(); return true; }
            PointUi(_runeEquip, equip);
            return true;
        }
        if (_dialogs.IsOpen) { Hide(); return true; }
        if (!OnTab(MenuScreen.Tab.Rune, page)) { PointTab(_runeTab, MenuScreen.Tab.Rune); return true; }
        var cell = page.FirstCell;
        if (cell == null) { EndLesson(TutorialProgress.RuneKey); return false; }
        PointUi(_runeCell, cell);
        return true;
    }

    private static bool AnySlotted(RuneManager runes)
    {
        for (int i = 0; i < runes.SlotCount; i++) if (runes.Slotted(i, out _, out _)) return true;
        return false;
    }

    // The lesson is done: the next ask on the menu (PLAY) shows the way back to the Play tab.
    private void EndLesson(string key)
    {
        _progress.MarkSeen(key);
        _backToPlay = true;
        Hide();
    }

    // ---- pointing ----

    private void PointUi(Say say, RectTransform target) => PointUi(say, target, say.handOffset);

    private void PointUi(Say say, RectTransform target, Vector2 handOffset)
    {
        if (target == null || !target.gameObject.activeInHierarchy) { Hide(); return; }
        Rect hole = _overlay.LocalRectOf(target);
        hole = Rect.MinMaxRect(hole.xMin - _uiPad, hole.yMin - _uiPad, hole.xMax + _uiPad, hole.yMax + _uiPad);
        PointTap(say, target, hole, handOffset);
    }

    // A tap in `hole` (the fingertip at its centre plus handOffset), for `target`.
    private void PointTap(Say say, object target, Rect hole, Vector2 handOffset)
    {
        Vector2 point = hole.center + handOffset;
        if (!_overlay.IsShowing || _overlay.Talking || _shown != say || _shownTarget != target)
        {
            _overlay.ShowTap(hole, point, say.Words);
            _shown = say;
            _shownTarget = target;
            _lastHole = hole;
            return;
        }
        // The same button somewhere else (the tab bar rising, a page settling): followed, the loop not restarted.
        if (hole == _lastHole) return;
        _overlay.Move(hole, point);
        _lastHole = hole;
    }

    // The hole and the words with no hand, for `target`.
    private void PointHole(Say say, object target, Rect hole)
    {
        if (!_overlay.IsShowing || _overlay.Talking || _shown != say || _shownTarget != target)
        {
            _overlay.ShowHole(hole, say.Words);
            _shown = say;
            _shownTarget = target;
            _lastHole = hole;
            return;
        }
        if (hole == _lastHole) return;
        _overlay.Move(hole, hole.center);
        _lastHole = hole;
    }

    // easeHole: a hole already up for something else moves there over TutorialOverlay._holeMoveTime.
    private void PointDrag(Say say, object target, Rect hole, Vector2 from, Vector2 to, bool easeHole = false)
    {
        if (!_overlay.IsShowing || _overlay.Talking || _shown != say || _shownTarget != target)
        {
            _overlay.ShowDrag(hole, from, to, say.Words, easeHole);
            _shown = say;
            _shownTarget = target;
        }
        else if (hole != _lastHole || from != _lastFrom || to != _lastTo) _overlay.MoveDrag(hole, from, to);
        _lastHole = hole;
        _lastFrom = from;
        _lastTo = to;
    }

    // A talk (its lines one by one, a tap each), shown once: `done` runs as its last line is tapped away. hole null: the
    // whole screen dimmed.
    private void Talk(Say say, Rect? hole, Action done)
    {
        if (_overlay.Talking && _shown == say) return;
        _overlay.ShowTalk(hole, say.lines, done);
        _shown = say;
        _shownTarget = null;
    }

    private void Hide()
    {
        _shown = null;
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
    // an empty corner of an L), in the belly.
    private static void PressCell(BellyFrame f, ItemInstance it, out float x, out float y)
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
        x = f.X0 + (it.Gx + cx) * f.Cell;
        y = f.Top + (it.Gy + cy) * f.Cell;
    }

    private Vector2 PressPoint(BellyFrame f, ItemInstance it)
    {
        PressCell(f, it, out float x, out float y);
        return Local(x, y);
    }

    // An item where it lies: its shelf place, else where a finger takes it up. A merge's hand goes from one twin to the
    // other, not to where the finger will be: a held item is drawn DragLift above the finger (BellyGestures.EvalDrop),
    // but a hand stopping there read as pointing at the wrong cell (the user's call, 2026-11-04: "drag from this tooth
    // to that tooth"). The player drops by the lifted item and its drop highlight, as in any drag.
    private Vector2 PlacePoint(BellyFrame f, RunManager run, ItemInstance it, FloorLoot floor) =>
        floor != null ? Local(floor.ShelfX, floor.ShelfY) : PressPoint(f, it);

    // A belly spot: the middle of the item's box at (gx, gy).
    private Vector2 BellyDropPoint(BellyFrame f, ItemInstance it, int gx, int gy)
    {
        ShapeMath.Bounds(it.Cells, out int bw, out int bh);
        return Local(f.X0 + (gx + bw / 2f) * f.Cell, f.Top + (gy + bh / 2f) * f.Cell);
    }

    // ---- presentation ----

    private Say Presentation(TutorialStepId id)
    {
        if (_steps != null)
            for (int i = 0; i < _steps.Length; i++)
                if (_steps[i] != null && _steps[i].id == id) return _steps[i];
        return Silent;
    }
}
