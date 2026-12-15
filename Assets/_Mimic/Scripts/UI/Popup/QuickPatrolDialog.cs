using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Quick Patrol (the user's Figma "Patrol (AFK Reward)", 2026-12-14; AfkManager.QuickPatrol): Rules.Afk.QuickMinutes of
// the patrol at once for a rewarded ad, QuickPerDay times a UTC day. The Figma's second button spends energy, which the
// game does not have, so the ad is the only way ("if there is no energy yet, use ads"). It opens over the Auto-Patrol
// popup, which is back as it closes. The possible rewards, as the Figma's: the gear as the random-gear card of each rarity
// the roll can give with its chance ("80%"), then the blueprints, the XP and the coins with their counts. A paid patrol
// shows the rewards popup over this one, which is back after it with one less left.
public class QuickPatrolDialog : UiDialog
{
    private const string Placement = "RV_QuickPatrol";

    // Its own dim over the shared backdrop (as the rewards popup's): the Auto-Patrol popup under it and the menu go
    // dark (2026-12-14, the user's call: the popup under read too bright). No raycast: a tap outside still closes it.
    [SerializeField] private Graphic _dim;
    [SerializeField] private float _dimFade;
    // "Get 6h of rewards at once".
    [SerializeField] private TMP_Text _info;
    [Header("Possible rewards")]
    [SerializeField] private GainChip _tileTemplate;
    // The generic gear picture on the Equipment tile: for a rarity with no random-gear card.
    [SerializeField] private Sprite _gearIcon;
    [Header("Watch")]
    // "Left today: 3/3".
    [SerializeField] private TMP_Text _left;
    [SerializeField] private Button _watch;
    [SerializeField] private CanvasGroup _watchGroup;
    [SerializeField] private Image _watchBg;
    [SerializeField] private TMP_Text _watchLabel;
    [SerializeField] private GameObject _watchBadge;
    [Header("Look")]
    // Watch: blue while one is left today, grey (none left: it says so) after.
    [SerializeField] private Sprite _watchOn;
    [SerializeField] private Sprite _watchOff;
    [SerializeField] private Color _watchLabelOn;
    [SerializeField] private Color _watchLabelOff;

    private UiRows<GainChip> _tiles;
    private bool _asking;
    private int _shownDay = -1;
    private float _tick;
    // What a paid patrol gave, for the rewards popup.
    private readonly List<string> _gotGear = new List<string>();
    private readonly List<BlueprintGain> _gotBlueprints = new List<BlueprintGain>();

    protected override void OnInit()
    {
        _tiles = new UiRows<GainChip>(_tileTemplate);
        _watch.onClick.AddListener(OnWatch);
    }

    // Over the Auto-Patrol popup, which is back as this closes.
    public void Show()
    {
        _asking = false;
        _watchGroup.interactable = true;
        Fill();
        Ctx.Dialogs.OpenOver(this);
        // OpenOver brings no entrance: the dim fades in rather than snapping dark
        _dim.canvasRenderer.SetAlpha(0f);
        _dim.CrossFadeAlpha(1f, _dimFade, true);
    }

    // A new UTC day while it is up gives the patrols back.
    private void Update()
    {
        _tick -= Time.unscaledDeltaTime;
        if (_tick > 0f) return;
        _tick = 1f;
        if (Ctx != null && QuestManager.DayOf(DateTime.UtcNow) != _shownDay) Fill();
    }

    private void Fill()
    {
        var afk = Ctx.Afk;
        _shownDay = QuestManager.DayOf(DateTime.UtcNow);
        _info.text = "Get " + UiFormat.Hi(Duration(afk.QuickMinutes)) + " of rewards at once";

        int n = 0;
        if (afk.QuickItems > 0) n = FillGear(n);
        int sheets = afk.QuickBlueprints;
        if (sheets > 0)
            _tiles.Get(n++).Set(Ctx.Equipment.GenericBlueprintIcon, "x" + UiFormat.N(sheets), GainChip.Look.Equipment, null);
        _tiles.Get(n++).Set(Ctx.Icons.Get("ui", "xp"), "x" + UiFormat.N(afk.QuickXp), GainChip.Look.Xp, null);
        _tiles.Get(n++).Set(Ctx.Icons.Get("ui", "coin"), "x" + UiFormat.N(afk.QuickCoins), GainChip.Look.Coins, null);
        _tiles.Trim(n);

        int left = afk.QuickLeft;
        _left.text = "Left today: " + UiFormat.Hi(left + "/" + afk.QuickPerDay);
        bool can = left > 0;
        _watchBg.sprite = can ? _watchOn : _watchOff;
        _watchLabel.color = can ? _watchLabelOn : _watchLabelOff;
        _watchBadge.SetActive(can);
    }

    // One tile per rarity the item roll can give, its chance under its card (rarities that share a card share a tile).
    private int FillGear(int n)
    {
        var weights = Ctx.Equipment.WinRarityWeights;
        float total = 0f;
        for (int i = 0; i < weights.Count; i++) total += Mathf.Max(0f, weights[i]);
        if (total <= 0f) return n;
        Sprite card = null;
        float chance = 0f;
        bool pending = false;
        for (int i = 0; i < weights.Count; i++)
        {
            if (weights[i] <= 0f) continue;
            var c = Ctx.Equipment.RandomGearCard((Imba.Equipment.TypeRarity)i);
            if (pending && c != null && c == card)
            {
                chance += weights[i] / total;
                continue;
            }
            if (pending) GearTile(n++, card, chance);
            card = c;
            chance = weights[i] / total;
            pending = true;
        }
        if (pending) GearTile(n++, card, chance);
        return n;
    }

    private void GearTile(int at, Sprite card, float chance)
    {
        string text = Mathf.RoundToInt(chance * 100f) + "%";
        var tile = _tiles.Get(at);
        if (card != null) tile.SetCard(card, text);
        else tile.Set(_gearIcon, text, GainChip.Look.Equipment, null);
    }

    // "45m", "6h", "6h 30m".
    private static string Duration(int minutes)
    {
        int h = minutes / 60, m = minutes % 60;
        if (h == 0) return m + "m";
        return m == 0 ? h + "h" : h + "h " + m + "m";
    }

    // The ad pays only once it was watched to its reward (as the Tower's Free Ticket). An ad that did not show or was
    // skipped leaves the popup as it was, with the toast.
    private void OnWatch()
    {
        if (_asking) return;
        if (Ctx.Afk.QuickLeft <= 0)
        {
            UiSfx.Play(UiSfx.Denied);
            Ctx.Toast.Show("No more today, come back tomorrow", true);
            return;
        }
        UiSfx.Play(UiSfx.Tap);
        var ads = AdsManager.Instance;
        if (ads == null)
        {
            NoAd();
            return;
        }
        _asking = true;
        _watchGroup.interactable = false;
        ads.ShowRewardedAd(OnEarned, OnRefused, Placement);
    }

    private void OnRefused()
    {
        _asking = false;
        _watchGroup.interactable = true;
        if (isActiveAndEnabled) NoAd();
    }

    private void NoAd() => Ctx.Toast.Show("No video right now, try again", true);

    private void OnEarned()
    {
        _asking = false;
        _watchGroup.interactable = true;
        var afk = Ctx.Afk;
        int coins = afk.QuickCoins, xp = afk.QuickXp;
        if (!afk.QuickPatrol(_gotGear, _gotBlueprints)) return;
        if (!isActiveAndEnabled) return;
        Fill();
        Ctx.Dialogs.Rewards.ShowOver(coins, _gotGear, _gotBlueprints, xp);
    }
}
