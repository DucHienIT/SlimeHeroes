using DG.Tweening;
using UnityEngine;

// What a claim outside a run paid (the user's call, 2026-12-02; laid out after the pack's PopupDimmed_RewardItems; the
// chapter chests): a "Congratulations" ribbon, the REWARDS divider and one tile per gain (coins, XP), popping in one by one.
// Nothing takes a tap until the last tile has landed; then a tap anywhere closes it, and it closes itself after _hold (no
// TAP TO CONTINUE: the user's celebrations close themselves).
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

    // Taps go nowhere while the tiles come in.
    public override bool Modal => !_landed;

    protected override void OnInit() => _tiles = new UiRows<GainChip>(_tileTemplate);

    // Over the popup that paid them (the chapter chests), which is back once these close; with no popup up, on its own.
    public void ShowOver(int coins, int xp = 0)
    {
        DOTween.Kill(this);
        _landed = false;
        int n = 0;
        if (coins > 0) _tiles.Get(n++).Set(Ctx.Icons.Get("ui", "coin"), "+" + UiFormat.N(coins), GainChip.Look.Coins, null);
        if (xp > 0) _tiles.Get(n++).Set(Ctx.Icons.Get("ui", "xp"), "+" + UiFormat.N(xp), GainChip.Look.Xp, null);
        _tiles.Trim(n);
        _count = n;
        Ctx.Dialogs.OpenOver(this);
        Play();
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
