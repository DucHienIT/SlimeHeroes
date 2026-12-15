using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

// What a claim outside a run paid (the user's call, 2026-12-02: the AFK Claim closed at once and left the player unsure
// what came in; laid out after the pack's PopupDimmed_RewardItems; 2026-12-07 every claim outside a run: AFK, Daily
// Login, the chapter chests, the daily quests' chests): a "Congratulations" ribbon, the REWARDS divider and one tile
// per gain (coins, XP, each Equipment item, each blueprint stack), popping in one by one. Nothing takes a tap until the last tile has landed;
// then a tap anywhere closes it, and it closes itself after _hold (no TAP TO CONTINUE: the user's
// celebrations close themselves).
public class RewardsDialog : UiDialog
{
    [SerializeField] private RectTransform _ribbon;
    [SerializeField] private GainChip _tileTemplate;
    [Header("Motion")]
    [SerializeField] private float _ribbonTime;
    [SerializeField] private float _popTime;
    [SerializeField] private float _tileDelay;
    [SerializeField] private float _tileStep;
    // How long it stays up once the tiles are in, before it closes itself.
    [SerializeField] private float _hold;

    private UiRows<GainChip> _tiles;
    private bool _landed;
    // The tiles filled for the coming show.
    private int _count;
    // ShowOver's one claim, as lists.
    private readonly List<string> _gear = new List<string>(1);
    private readonly List<BlueprintGain> _blueprints = new List<BlueprintGain>(1);

    // Taps go nowhere while the tiles come in.
    public override bool Modal => !_landed;

    protected override void OnInit() => _tiles = new UiRows<GainChip>(_tileTemplate);

    // Over the popup that paid them (Daily Login, the chapter chests), which is back once these close; with no popup
    // up (the Quests page's chests), on its own. gearId and blueprints may be null.
    public void ShowOver(int coins, string gearId = null, BlueprintGain blueprints = null)
    {
        _gear.Clear();
        _blueprints.Clear();
        if (gearId != null) _gear.Add(gearId);
        if (blueprints != null && blueprints.Count > 0) _blueprints.Add(blueprints);
        Fill(coins, 0, _gear, _blueprints);
        Ctx.Dialogs.OpenOver(this);
        Play();
    }

    // The same, for a claim that gave several items and blueprint stacks (the daily quests' chests, opened together;
    // the Auto-Patrol's Claim and a Quick Patrol, with their XP).
    public void ShowOver(int coins, IReadOnlyList<string> gear, IReadOnlyList<BlueprintGain> blueprints, int xp = 0)
    {
        Fill(coins, xp, gear, blueprints);
        Ctx.Dialogs.OpenOver(this);
        Play();
    }

    private void Fill(int coins, int xp, IReadOnlyList<string> gear, IReadOnlyList<BlueprintGain> blueprints)
    {
        DOTween.Kill(this);
        _landed = false;
        int n = 0;
        if (coins > 0) _tiles.Get(n++).Set(Ctx.Icons.Get("ui", "coin"), "+" + UiFormat.N(coins), GainChip.Look.Coins, null);
        if (xp > 0) _tiles.Get(n++).Set(Ctx.Icons.Get("ui", "xp"), "+" + UiFormat.N(xp), GainChip.Look.Xp, null);
        var equipment = Ctx.Equipment.Service;
        for (int i = 0; i < gear.Count; i++)
        {
            var info = equipment.GetInfo(gear[i]);
            var chip = _tiles.Get(n++);
            string rarity = info != null ? info.Rarity.ToString() : "";
            equipment.LoadIcon(gear[i], icon => chip.Set(icon, rarity, GainChip.Look.Equipment, null));
        }
        for (int i = 0; i < blueprints.Count; i++)
            _tiles.Get(n++).Set(Ctx.Equipment.BlueprintIcon(blueprints[i].Type), "+" + UiFormat.N(blueprints[i].Count),
                GainChip.Look.Equipment, null);
        _tiles.Trim(n);
        _count = n;
    }

    // The ribbon drops in, then the tiles pop one by one; the panel itself has no pop.
    private void Play()
    {
        UiSfx.Play(UiSfx.Coins);
        int n = _count;
        var s = DOTween.Sequence().SetId(this).SetUpdate(true).SetLink(gameObject);
        Panel.localScale = Vector3.one;
        _ribbon.localScale = Vector3.zero;
        s.Insert(0f, _ribbon.DOScale(1f, _ribbonTime).SetEase(Ease.OutBack));
        for (int i = 0; i < n; i++)
        {
            var t = _tiles.Get(i).transform;
            t.localScale = Vector3.zero;
            s.Insert(_tileDelay + i * _tileStep, t.DOScale(1f, _popTime).SetEase(Ease.OutBack));
        }
        s.AppendCallback(() => _landed = true);
        s.AppendInterval(_hold);
        s.OnComplete(() => { if (isActiveAndEnabled) Ctx.Dialogs.Close(); });
    }

    private void OnDisable() => DOTween.Kill(this);
}
