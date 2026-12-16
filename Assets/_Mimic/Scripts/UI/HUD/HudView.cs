using UnityEngine;
using UnityEngine.UI;

// The in-run HUD (demo: R.drawHud, toasts, banner, speech bubble, drawPreview, the hurt flash).
// One LateUpdate drives every part; the toasts, lines and banners arrive through the FeedbackRouter.
// Runs after the views (100) that set what the HUD steps aside for: BellyView's ItemHeld, FieldView's Arriving.
[DefaultExecutionOrder(110)]
public class HudView : MonoBehaviour
{
    [SerializeField] private MimicGameManager _game;
    [SerializeField] private FeedbackRouter _router;
    [SerializeField] private MimicPalette _palette;
    [SerializeField] private IconCatalog _icons;
    [SerializeField] private HudMessages _messages;

    [SerializeField] private CanvasGroup _group;
    [SerializeField] private HudTopBar _top;
    // The slime's HP between waves: on the left half of the stats strip under the slime (BellyFrame.StatsY; on the top
    // bar's second row until 2026-12-16), the same line the fight panel starts with. _hpRoot sits on the strip's middle
    // and grows and shrinks with it (BellyFrame.Board), so the HP goes away with the strip at FIGHT and the fight panel's
    // takes over; _hpGroup fades with it.
    [SerializeField] private HudHp _hp;
    [SerializeField] private RectTransform _hpRoot;
    [SerializeField] private CanvasGroup _hpGroup;
    // The slime's card under it in a fight: HP, attack / DEF / heal, the damage ranking (2026-12-16).
    [SerializeField] private HudFightPanel _fightPanel;
    [SerializeField] private HudBossBar _boss;
    [SerializeField] private HudWavePreview _preview;
    [SerializeField] private HudToasts _toasts;
    [SerializeField] private HudBanner _banner;
    // The top star's showcase, in place of the banner (the user's call, 2026-11-12).
    [SerializeField] private HudShowcase _showcase;
    // A new chapter's gift's own screen (RunManager.ChapterGift; the user's call, 2026-11-20: not the showcase).
    [SerializeField] private HudNewItem _newItem;
    [SerializeField] private HudSpeech _speech;
    [SerializeField] private HudCoinFly _coinFly;
    [SerializeField] private Image _hurtFlash;
    // Hurt flash alpha = Run.HurtFlash x this (the demo's 1.4).
    [SerializeField] private float _hurtAlpha;
    // No click gets through while an evolution plays out (star 4 and the top star), from the merge until its item has
    // landed in its place (the user's call, 2026-11-12): HudCanvas/BlockTouches, an invisible raycast target over the
    // whole canvas (culled while transparent), under the showcase so its tap still closes it.
    [SerializeField] private GameObject _blocker;

    // At most this much screen time (paused or under the showcase it does not run), should the item never come down.
    private const float BlockMax = ItemInstance.EvolveHold + ItemInstance.EvolveFlyTime + 0.5f;

    private FxHandler _onToast, _onSpeech, _onBanner, _onSold, _onPaid;
    private ItemInstance _evolving;
    private float _blockLeft;

    // For the first-run guide's hand on FIGHT.
    public RectTransform FightButton => _preview.Fight;
    public bool FightShown => _group.alpha > 0f && _preview.FightShown;

    private void Awake()
    {
        _onToast = OnToast;
        _onSpeech = OnSpeech;
        _onBanner = OnBanner;
        _onSold = _coinFly.Add;
        _onPaid = OnPaid;
    }

    private void Start()
    {
        _top.Bind(_game, _messages);
        _fightPanel.Bind(_icons, _palette, _game.Data.Rules.Star.Max);
        _preview.Bind(_game, _messages, _icons);
        _showcase.Bind(_game);
        _newItem.Bind(_game);
    }

    private void OnEnable()
    {
        _router.Subscribe(FxKind.Toast, _onToast);
        _router.Subscribe(FxKind.Speech, _onSpeech);
        _router.Subscribe(FxKind.Banner, _onBanner);
        _router.Subscribe(FxKind.Sold, _onSold);
        _router.Subscribe(FxKind.Paid, _onPaid);
    }

    private void OnDisable()
    {
        _router.Unsubscribe(FxKind.Toast, _onToast);
        _router.Unsubscribe(FxKind.Speech, _onSpeech);
        _router.Unsubscribe(FxKind.Banner, _onBanner);
        _router.Unsubscribe(FxKind.Sold, _onSold);
        _router.Unsubscribe(FxKind.Paid, _onPaid);
    }

    private void LateUpdate()
    {
        var run = _game.Run;
        bool show = run != null && run.Phase != RunPhase.Menu;
        _group.alpha = show ? 1f : 0f;
        _group.blocksRaycasts = show;
        _showcase.Tick(run);
        _newItem.Tick(run);
        if (!show)
        {
            _coinFly.Stop();
            _evolving = null;
            Block(false);
            return;
        }
        // A new chapter's gift waits until the run has walked into its tunnel (RunManager.ChapterGift).
        if (run.ChapterGift != null && !_game.Arriving && !_game.IsPaused) _game.ShowChapterGift();
        float dt = Time.deltaTime;
        TickBlocker(dt);
        _coinFly.Tick();
        _top.Tick(run, _coinFly.Flying, dt);
        // The damage ghost drains on screen time, not the fight's x2.
        var fr = _game.BellyFrame;
        _fightPanel.Tick(run, fr, dt);
        TickHp(run, fr, dt);
        _boss.Tick(run);
        _preview.Tick(run, _game.ItemHeld, _game.Arriving);
        _toasts.Tick(dt, _boss.Visible);
        _banner.Tick(dt);
        _speech.Tick(dt, _banner.Active || _showcase.Active || _newItem.Active, fr != null ? fr.HeroTopDrop : 0f);
        var c = _hurtFlash.color;
        c.a = Mathf.Clamp01(run.HurtFlash * _hurtAlpha);
        _hurtFlash.color = c;
    }

    private void TickHp(RunManager run, BellyFrame fr, float dt)
    {
        float size = fr != null ? fr.Board : 0f;
        _hpGroup.alpha = size;
        if (size <= 0f) return;
        var pos = _hpRoot.anchoredPosition;
        pos.y = -fr.StatsY;
        _hpRoot.anchoredPosition = pos;
        _hpRoot.localScale = new Vector3(size, size, 1f);
        _hp.Tick(run, dt);
    }

    private void OnToast(in FxEvent e) =>
        _toasts.Show(_messages.Toast(e, _game.Run.ChapterIndex + 1), _palette.Toast((ToastKind)e.Code));

    // A belly item's coins after a wave fly up from its picture (where it is drawn: still out over the slime as the
    // fight ends), as the shelf's sold leftovers do.
    private void OnPaid(in FxEvent e)
    {
        var fr = _game.BellyFrame;
        if (fr == null) return;
        float x = fr.X0 + e.X * fr.Cell, y = fr.Top + e.Y * fr.Cell;
        if (e.Item != null && e.Item.InBag) fr.ItemCenter(e.Item, out x, out y);
        _coinFly.Add(new Vector2(x, y), (int)e.Value);
    }

    private void OnSpeech(in FxEvent e) => _speech.Say(_messages.Speech((SpeechKind)e.Code));

    private void OnBanner(in FxEvent e)
    {
        var star = _game.Data.Rules.Star;
        var kind = (BannerKind)e.Code;
        // The top star (the showcase) has its own picture.
        var icon = _icons.Item(e.ItemDef.Id, e.Item != null ? e.Item.Star : 0, star.Max);
        if (kind != BannerKind.Phoenix && e.Item != null && e.Item.InBanner)
        {
            _evolving = e.Item;
            _blockLeft = BlockMax;
            Block(true);
        }
        bool showcase = e.Item != null && e.Item == _game.Run.Showcase;
        if (kind == BannerKind.EvolveMax && showcase)
        {
            _showcase.Show(_messages.BannerTitle(kind), e.Item, icon);
            return;
        }
        // A new chapter's gift: its own screen, with its top evolution locked.
        if (kind == BannerKind.NewItem)
        {
            if (showcase) _newItem.Show(_messages.BannerTitle(kind), e.Item, icon, _icons.Item(e.ItemDef.Id, star.Max, star.Max), e.ItemDef.EvoAt(star.Max), _game.Run);
            return;
        }
        _banner.Show(kind, _messages.BannerTitle(kind), e.Item, icon, star.EvolveAt, star.Max);
    }

    // The evolving item up in the banner or the showcase (InBanner), then on its way down (FromBanner, until it lands).
    private void TickBlocker(float dt)
    {
        if (_evolving == null) return;
        _blockLeft -= dt;
        if (_blockLeft > 0f && (_evolving.InBanner || _evolving.FromBanner)) return;
        _evolving = null;
        Block(false);
    }

    private void Block(bool on)
    {
        if (_blocker.activeSelf != on) _blocker.SetActive(on);
    }
}
