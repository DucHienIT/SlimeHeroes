using UnityEngine;

// The Encyclopedia tab: Items and Enemies in one page. The switch at its top (two MenuTabs: a red count each,
// Enemies locked until AccountManager.EnemiesOpen) picks which page shows under it (CollectionPage,
// BestiaryPage); a switch slides the new one in from its side, as the menu's tabs do. The menu's tab wears a "!"
// while coins wait inside (an item or a foe not collected yet).
public class EncyclopediaPage : MenuPage
{
    public enum Sub { Items, Enemies }

    // In Sub order.
    [SerializeField] private MenuTab[] _tabs;
    [SerializeField] private MenuPage[] _subs;
    [SerializeField] private float _slide;
    [SerializeField] private float _slideTime;

    private Sub _sub;

    public static bool HasNews(UiContext ctx) => Badge(ctx, Sub.Items) > 0 || Badge(ctx, Sub.Enemies) > 0;

    protected override void OnInit()
    {
        for (int i = 0; i < _tabs.Length; i++)
        {
            var s = (Sub)i;
            _tabs[i].Button.onClick.AddListener(() => Pick(s));
        }
        foreach (var p in _subs) { p.Init(Ctx, Menu); p.gameObject.SetActive(false); }
    }

    // On Enemies when only it has news, else where it was left.
    protected override void OnShown()
    {
        var s = Badge(Ctx, Sub.Items) == 0 && Badge(Ctx, Sub.Enemies) > 0 ? Sub.Enemies : _sub;
        if (Locked(Ctx, s)) s = Sub.Items;
        ShowSub(s, false);
    }

    protected override void OnEnter() => _subs[(int)_sub].Enter();

    private void Pick(Sub s)
    {
        if (Locked(Ctx, s))
        {
            UiSfx.Play(UiSfx.Denied);
            Ctx.Toast.Show(_tabs[(int)s].Name + " opens at " + UiFormat.Hi("Level " + Ctx.Account.EnemiesLevel), true);
            return;
        }
        if (_sub == s) return;
        UiSfx.Play(UiSfx.Tab);
        ShowSub(s, true);
        Refresh();
        _subs[(int)s].Enter();
    }

    // slide: the new page fades in from the old half's side; the tab opening shows it at once.
    private void ShowSub(Sub s, bool slide)
    {
        int from = (int)_sub;
        _sub = s;
        for (int i = 0; i < _subs.Length; i++)
            if (i != (int)s) _subs[i].gameObject.SetActive(false);
        _subs[(int)s].Show(slide, slide ? Mathf.Sign((int)s - from) * _slide : 0f, _slideTime);
    }

    public override void Refresh()
    {
        _subs[(int)_sub].Refresh();
        for (int i = 0; i < _tabs.Length; i++)
        {
            var s = (Sub)i;
            bool locked = Locked(Ctx, s);
            _tabs[i].Set(s == _sub, locked, locked ? Ctx.Account.EnemiesLevel : 0, Badge(Ctx, s));
        }
    }

    private static bool Locked(UiContext ctx, Sub s) => s == Sub.Enemies && !ctx.Account.EnemiesOpen;

    // Items: items with coins waiting; Enemies: foes with coins waiting (none while the half is locked).
    private static int Badge(UiContext ctx, Sub s) =>
        s == Sub.Items ? ctx.Collection.UnpaidItems : Locked(ctx, s) ? 0 : ctx.Collection.UnpaidFoes;
}
