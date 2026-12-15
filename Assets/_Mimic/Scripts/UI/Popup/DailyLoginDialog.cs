using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The Daily Login popup (2026-12-01, the user's call, laid out after the FantasyHero pack's Daily_Bonus_7Day): the
// week's days as the pack's reward frames, days 1-6 in a 3x2 grid and the last day as the wide card under them, its
// rewards each on a tile of its own. Claimed days are dimmed under a check, today's wears the yellow focus border. CLAIM
// (or a tap on today's card) pays it: the rewards popup shows what came in over this one, a gear's or blueprints' card
// (or tile) shows what it gave, and CLAIM gives way to the time until the next day. It opens by itself once a day as the
// menu opens (MenuScreen.Greet) and from the Play page's button.
public class DailyLoginDialog : UiDialog
{
    // Day 1 first; the last one is the wide card.
    [SerializeField] private DailyLoginCard[] _cards;
    [SerializeField] private Button _claim;
    [SerializeField] private UiLoop _claimPulse;
    // "Next reward: 5h 12m", in CLAIM's place once today's is claimed.
    [SerializeField] private GameObject _next;
    [SerializeField] private TMP_Text _nextText;
    [Header("Look")]
    [SerializeField] private Sprite _coinIcon;
    // A gear day's picture; on the wide card only for a rarity with no random-gear card.
    [SerializeField] private Sprite _gearIcon;
    [Header("Motion")]
    [SerializeField] private float _checkPop;
    [SerializeField] private float _iconPunch;
    [SerializeField] private float _iconPunchTime;

    // The countdown's shown second (-1: none), so the text is only rebuilt when it changes.
    private int _shownSeconds = -1;

    protected override void OnInit()
    {
        _claim.onClick.AddListener(Claim);
        for (int i = 0; i < _cards.Length; i++) _cards[i].Button.onClick.AddListener(Claim);
    }

    // onClosed runs once it closes, any way (the menu's greeting goes on to the news).
    public void Show(Action onClosed = null)
    {
        Fill();
        Ctx.Dialogs.Open(this, onClosed);
    }

    private void Fill()
    {
        var daily = Ctx.DailyLogin;
        var days = daily.Table.Days;
        int today = daily.CurrentDay;
        for (int i = 0; i < _cards.Length; i++)
        {
            var card = _cards[i];
            bool there = i < days.Count;
            card.gameObject.SetActive(there);
            if (!there) continue;
            var state = daily.Claimed(i) ? DailyLoginCard.State.Claimed
                : i == today ? DailyLoginCard.State.Today : DailyLoginCard.State.Later;
            var d = days[i];
            if (i == _cards.Length - 1) SetWide(card, i, state, d);
            // a small card shows one reward: the gear ("Rare", "Rare x2"), else a blueprint day's generic blueprint
            // (one slot type, rolled at the claim) and the count, else the coins
            else if (d.Gear > 0) card.Set(i, state, _gearIcon, GearText(d));
            else if (d.Blueprints > 0) card.Set(i, state, Ctx.Equipment.GenericBlueprintIcon, UiFormat.N(d.Blueprints));
            else card.Set(i, state, _coinIcon, UiFormat.N(d.Coins));
        }
        bool can = daily.CanClaim;
        _claim.gameObject.SetActive(can);
        _claimPulse.Play(can);
        _next.SetActive(!can);
        _shownSeconds = -1;
        Tick();
    }

    // "Rare", two items "Rare x2".
    private static string GearText(DailyLoginDay d) => d.Gear > 1 ? d.GearRarity + " x" + d.Gear : d.GearRarity.ToString();

    // The wide card: a tile per reward, as the daily chests' bubble shows them (the designer's sheet, 2026-12-14: 800
    // coins, an Epic and 30 blueprints): the coins, the gear as the random-gear card of its rarity, the blueprints as the
    // generic sheet. A reward the day does not give has no tile.
    private void SetWide(DailyLoginCard card, int day, DailyLoginCard.State state, DailyLoginDay d)
    {
        card.SetState(day, state);
        var coins = card.CoinsTile;
        coins.gameObject.SetActive(d.Coins > 0);
        if (d.Coins > 0) coins.Set(_coinIcon, "x" + UiFormat.N(d.Coins), GainChip.Look.Coins, null);
        var gear = card.GearTile;
        gear.gameObject.SetActive(d.Gear > 0);
        if (d.Gear > 0)
        {
            var gearCard = Ctx.Equipment.RandomGearCard(d.GearRarity);
            if (gearCard != null) gear.SetCard(gearCard, GearText(d));
            else gear.Set(_gearIcon, GearText(d), GainChip.Look.Equipment, null);
        }
        var sheets = card.SheetsTile;
        sheets.gameObject.SetActive(d.Blueprints > 0);
        if (d.Blueprints > 0)
            sheets.Set(Ctx.Equipment.GenericBlueprintIcon, "x" + UiFormat.N(d.Blueprints), GainChip.Look.Equipment, null);
    }

    private void Update() => Tick();

    // The countdown to the next day; at 0 the next day is ready and the popup redraws with it.
    private void Tick()
    {
        if (Ctx == null || !_next.activeSelf) return;
        var left = Ctx.DailyLogin.UntilNext;
        int secs = (int)Math.Ceiling(left.TotalSeconds);
        if (secs <= 0 || Ctx.DailyLogin.CanClaim)
        {
            Fill();
            return;
        }
        if (secs == _shownSeconds) return;
        _shownSeconds = secs;
        _nextText.text = "Next reward: " + UiFormat.Hi(Countdown(left));
    }

    // "11h 59m", under an hour "59m 30s" (the popup's footer, the Play page's button).
    public static string Countdown(TimeSpan left)
    {
        int secs = Math.Max(0, (int)Math.Ceiling(left.TotalSeconds));
        int h = secs / 3600, m = secs / 60 % 60, s = secs % 60;
        return h > 0 ? h + "h " + m + "m" : m + "m " + s + "s";
    }

    // Pays today's, marks its card, and the rewards popup shows what came in over this one (2026-12-07, the user's call).
    private void Claim()
    {
        var claim = Ctx.DailyLogin.TryClaim(new Rng());
        if (claim == null) return;
        Fill();
        int at = Mathf.Min(claim.Day, _cards.Length - 1);
        var card = _cards[at];
        UiTween.Pop(card.Check, _checkPop);
        // the (first) item the claim gave takes the card's picture, with a punch, else the blueprints' type; the wide
        // card's tiles punch (RevealTiles)
        var sheet = claim.Blueprints > 0 ? Ctx.Equipment.BlueprintIcon(claim.BlueprintType) : null;
        if (at == _cards.Length - 1) RevealTiles(card, claim, sheet);
        else if (claim.Gear.Count > 0) Ctx.Equipment.Service.LoadIcon(claim.Gear[0], icon => Reveal(card, icon));
        else if (sheet != null) Reveal(card, sheet);
        var blueprints = claim.Blueprints > 0
            ? new[] { new BlueprintGain { Type = claim.BlueprintType, Count = claim.Blueprints } }
            : Array.Empty<BlueprintGain>();
        Ctx.Dialogs.Rewards.ShowOver(claim.Coins, claim.Gear, blueprints);
    }

    private void Reveal(DailyLoginCard card, Sprite icon)
    {
        card.ShowIcon(icon);
        Punch(card.Icon);
    }

    // The wide card: the blueprints' tile shows the type they came as; the gear keeps its rarity's card (the Equipment
    // tile's red is Immortal's colour, the user's call of 2026-12-14 on the bubble), and the rewards popup over this one
    // shows the item. Both punch.
    private void RevealTiles(DailyLoginCard card, DailyLoginClaim claim, Sprite sheet)
    {
        if (claim.Gear.Count > 0) Punch((RectTransform)card.GearTile.transform);
        if (sheet != null)
        {
            card.SheetsTile.Set(sheet, "x" + UiFormat.N(claim.Blueprints), GainChip.Look.Equipment, null);
            Punch((RectTransform)card.SheetsTile.transform);
        }
    }

    private void Punch(RectTransform t)
    {
        DOTween.Kill(t);
        t.localScale = Vector3.one;
        t.DOPunchScale(Vector3.one * _iconPunch, _iconPunchTime, 6, 0.6f).SetUpdate(true).SetLink(t.gameObject);
    }
}
