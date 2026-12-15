using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The Endless Dungeon popup (the Tower's name on screen since 2026-12-09, the user's call; the code keeps "Tower"; after a reference's dungeon popup; TowerManager, RunManager.Tower): the floor the
// player stands on, the boss it brings, what it pays (coins, random gear, and blueprints every other floor), the tickets, and the way in: PLAY, a new climb for
// 1 ticket, or NEXT DUNGEON while a climb lives (its build was kept, TowerManager.HasClimb), which carries on free (the rules'
// ContinueTickets). FREE TICKET next to it gives a ticket for a rewarded video while the store is not full and the day has a video left (grey otherwise). It opens over the
// Modes list (ModesDialog) and PLAY dives into the climb as the Play tab's does.
public class TowerDialog : UiDialog
{
    private const string Placement = "RV_TowerTicket";

    [Header("The floor")]
    [SerializeField] private TMP_Text _floor;
    [SerializeField] private Image _bossArt;
    [SerializeField] private TMP_Text _bossName;
    [Header("Pays")]
    [SerializeField] private TMP_Text _coins;
    [SerializeField] private TMP_Text _gear;
    // The gear tile's card (equip_card, as an Equipment item card), tinted the colour of the best rarity the floor can pay.
    [SerializeField] private Image _gearFrame;
    // The two tiles as buttons (their frames take the tap) and the bubble that names the one tapped (2026-12-14, the user's call:
    // a tap on a reward says what it is; the name only, for now).
    [SerializeField] private Button _coinsTile;
    [SerializeField] private Button _gearTile;
    [SerializeField] private TipBubble _tip;
    // The blueprints tile (2026-12-14, the user's call: upgrade material every other floor): shown only on a floor that pays them,
    // with the picture of a blueprint of a slot not rolled yet (EquipmentManager.GenericBlueprintIcon) and "x2" under it.
    [SerializeField] private Button _blueprintsTile;
    [SerializeField] private Image _blueprintsIcon;
    [SerializeField] private TMP_Text _blueprints;
    [Header("Tickets")]
    [SerializeField] private TMP_Text _tickets;
    // "Next ticket in 5h 12m"; hidden while the store is full.
    [SerializeField] private TMP_Text _timer;
    [Header("Buttons")]
    [SerializeField] private Button _play;
    [SerializeField] private Image _playBg;
    [SerializeField] private TMP_Text _playLabel;
    // The pill under PLAY's label: the ticket and "x1"; on a free NEXT DUNGEON the ticket goes and the pill says "Free".
    [SerializeField] private GameObject _playCostIcon;
    [SerializeField] private TMP_Text _playCostText;
    [SerializeField] private Button _ad;
    [SerializeField] private CanvasGroup _adGroup;
    // The Free Ticket videos are limited a day (2026-12-14, the user's call: Rules.Tower.AdTicketsPerDay): the number left sits on a green
    // badge (`Ad/Badge`, with the button) at its top right, and with none left the button goes grey as PLAY does without a ticket (still tappable: it says why).
    [SerializeField] private Image _adBg;
    [SerializeField] private TMP_Text _adLabel;
    [SerializeField] private TMP_Text _adBadgeText;
    // PLAY goes into the run through it (on UIRoot, as the Play tab's).
    [SerializeField] private DiveCurtain _dive;
    [Header("Look")]
    // PLAY: yellow while it can go, grey (still tappable: it says why not) without a ticket.
    [SerializeField] private Sprite _playOn;
    [SerializeField] private Sprite _playOff;
    [SerializeField] private Color _playLabelOn;
    [SerializeField] private Color _playLabelOff;

    private bool _asking;
    private float _tick;
    // The Free Ticket button as authored (its grey look is PLAY's, _playOff).
    private Sprite _adOn;
    private Color _adLabelOn;
    // What a tap on the gear tile says: the rarities this floor can pay (GearName), set as the popup refreshes.
    private string _gearName = "Random Gear";

    protected override void OnInit()
    {
        _adOn = _adBg.sprite;
        _adLabelOn = _adLabel.color;
        _play.onClick.AddListener(OnPlay);
        _ad.onClick.AddListener(OnAd);
        _coinsTile.onClick.AddListener(() => NameTile(_coinsTile, "Coins"));
        _gearTile.onClick.AddListener(() => NameTile(_gearTile, _gearName));
        _blueprintsTile.onClick.AddListener(() => NameTile(_blueprintsTile, "Random Blueprints"));
    }

    // A tap on a reward tile: its name in a bubble over it (a second tap on it closes the bubble).
    private void NameTile(Button tile, string what)
    {
        UiSfx.Play(UiSfx.Tap);
        _tip.Show(what, (RectTransform)tile.transform, Panel);
    }

    // Over the Modes list when it is up; on its own otherwise.
    public void Show()
    {
        _asking = false;
        _adGroup.interactable = true;
        _tip.Hide();
        Refresh();
        Ctx.Dialogs.OpenOver(this);
    }

    // The tickets come back with the clock: a check a second while it is up.
    private void Update()
    {
        _tick -= Time.unscaledDeltaTime;
        if (_tick > 0f) return;
        _tick = 1f;
        if (Ctx != null) RefreshTickets();
    }

    private void Refresh()
    {
        var tower = Ctx.Tower;
        var rules = Ctx.Data.Rules.Tower;
        int floor = tower.Floor;
        bool bossFloor = Ctx.Run.IsBossFloor(floor);
        string boss = Ctx.Run.BossOfFloor(floor);
        _floor.text = "Floor " + floor;
        _bossArt.sprite = Ctx.Icons.Get("enemy", boss);
        _bossName.text = Ctx.Data.Enemy(boss).Name;

        // what a win pays: coins as the run pays them (the Purse of the talents and the gear), and the gear pieces
        var fx = Ctx.Equipment.Apply(Ctx.Talents.Effects());
        int coins = JsMath.Round(rules.Coins(floor) * (1f + fx.Purse));
        // each under its framed tile in the Reward section: "x138" and "x1" (the reference's "x4800")
        _coins.text = "x" + UiFormat.N(coins);
        int items = bossFloor ? rules.BossItems : rules.Items;
        _gear.text = "x" + items;
        _gearFrame.color = Ctx.Equipment.Service.GetRarityColor(BestRarity(bossFloor));
        _gearName = GearName(RarityWeights(bossFloor));
        // the upgrade material of every other floor: its own tile, only where it is paid
        int blueprints = rules.BlueprintsOf(floor);
        _blueprintsTile.gameObject.SetActive(blueprints > 0);
        if (blueprints > 0)
        {
            _blueprints.text = "x" + blueprints;
            var icon = Ctx.Equipment.GenericBlueprintIcon;
            if (icon != null) _blueprintsIcon.sprite = icon;
        }
        RefreshTickets();
    }

    // The rarity weights a won floor rolls each piece by (EquipmentManager.GrantTower's).
    private List<float> RarityWeights(bool bossFloor)
    {
        var t = Ctx.Data.Rules.Tower;
        return bossFloor && t.BossRarityWeights.Count > 0 ? t.BossRarityWeights : t.RarityWeights;
    }

    // The highest rarity a won floor can pay (the last one with a weight): the colour of the gear tile.
    private Imba.Equipment.TypeRarity BestRarity(bool bossFloor)
    {
        var weights = RarityWeights(bossFloor);
        int best = 0;
        for (int i = 0; i < weights.Count; i++)
            if (weights[i] > 0f) best = i;
        return (Imba.Equipment.TypeRarity)best;
    }

    // The gear tile's name (2026-12-14, the user's call: "Random Gear" hid the rarity). The slot is random and so is the rarity, piece by
    // piece, among those with a weight: "Random Common or Rare Gear" on a floor, "Random Rare or Epic Gear" on a boss floor, "Random Epic Gear"
    // when only one can come. The tile's colour is the best of them, so a name with just that rarity would promise more than it pays.
    public static string GearName(IReadOnlyList<float> weights)
    {
        var names = new List<string>();
        for (int i = 0; i < weights.Count; i++)
            if (weights[i] > 0f) names.Add(((Imba.Equipment.TypeRarity)i).ToString());
        if (names.Count == 0) return "Random Gear";
        string list = names[0];
        for (int i = 1; i < names.Count; i++) list += (i == names.Count - 1 ? " or " : ", ") + names[i];
        return "Random " + list + " Gear";
    }

    // The tickets, their clock and the buttons that depend on them.
    private void RefreshTickets()
    {
        var tower = Ctx.Tower;
        int tickets = tower.Tickets;
        bool full = tickets >= tower.MaxTickets;
        // on its pill beside the ticket's picture (the reference's ticket count)
        _tickets.text = tickets + "/" + tower.MaxTickets;
        _timer.gameObject.SetActive(!full);
        if (!full) _timer.text = "Next ticket in " + UiFormat.Hi(DailyLoginDialog.Countdown(tower.UntilNext));

        bool climb = tower.HasClimb;
        bool can = climb ? Ctx.Run.CanContinueClimb : tickets >= 1;
        _playLabel.text = climb ? "Next Dungeon" : "Play";
        int cost = climb ? Ctx.Run.ContinueCost : 1;
        _playCostIcon.SetActive(cost > 0);
        _playCostText.text = cost > 0 ? "x" + cost : "Free";
        _playBg.sprite = can ? _playOn : _playOff;
        _playLabel.color = can ? _playLabelOn : _playLabelOff;
        // The Free Ticket button stays (2026-12-14, the user's call: it vanished when the last video filled the store): it goes grey, as PLAY does
        // without a ticket, with the store full or the day's videos used, and a tap says which.
        int left = tower.AdsLeft;
        bool canWatch = !full && left > 0;
        _adBadgeText.text = left.ToString();
        _adBg.sprite = canWatch ? _adOn : _playOff;
        _adLabel.color = canWatch ? _adLabelOn : _playLabelOff;
    }

    private void OnPlay()
    {
        if (_dive.Playing) return;
        var tower = Ctx.Tower;
        bool climb = tower.HasClimb;
        if (!(climb ? Ctx.Run.CanContinueClimb : tower.HasTicket))
        {
            UiSfx.Play(UiSfx.Denied);
            // the video is the way out of an empty store only while the day has one left
            Ctx.Toast.Show(tower.AdsLeft > 0 && !climb ? "No ticket: watch a video for one" : "No ticket right now", true);
            return;
        }
        UiSfx.Play(UiSfx.Tap);
        var chapter = Ctx.Data.Chapters[Ctx.Data.Rules.Tower.ChapterOf(tower.Floor)];
        // the popups go, the dive bites on the floor's chapter, and the climb starts once the screen is dark
        Ctx.Dialogs.CloseSilently();
        _dive.Play(Ctx.Art.Scene(chapter.ArtId), () =>
        {
            bool ok = climb ? Ctx.Game.ContinueTowerRun() : Ctx.Game.StartTowerRun();
            if (!ok) Ctx.Toast.Show("The Endless Dungeon could not be entered", true);
        });
    }

    // Watch Ads shows a rewarded ad and pays its ticket only once it was watched to its reward (AfkDialog's x2). An ad that did not
    // show or was skipped leaves the popup as it was, with the toast.
    private void OnAd()
    {
        if (_asking) return;
        var tower = Ctx.Tower;
        if (tower.Tickets >= tower.MaxTickets || tower.AdsLeft <= 0)
        {
            UiSfx.Play(UiSfx.Denied);
            Ctx.Toast.Show(tower.Tickets >= tower.MaxTickets ? "Your tickets are full" : "No more free tickets today", true);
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
        _adGroup.interactable = false;
        ads.ShowRewardedAd(OnAdEarned, OnAdRefused, Placement);
    }

    private void OnAdRefused()
    {
        _asking = false;
        _adGroup.interactable = true;
        if (isActiveAndEnabled) NoAd();
    }

    private void NoAd() => Ctx.Toast.Show("No video right now, try again", true);

    private void OnAdEarned()
    {
        _asking = false;
        _adGroup.interactable = true;
        if (!Ctx.Tower.AddTicket())
        {
            // the store filled while the video played (or the day's videos are used): say so, the ticket has nowhere to go
            Ctx.Toast.Show(Ctx.Tower.AdsLeft <= 0 ? "No more free tickets today" : "Your tickets are full", false);
            return;
        }
        UiSfx.Play(UiSfx.Coins);
        Ctx.Toast.Show("+1 ticket", false);
        if (isActiveAndEnabled) RefreshTickets();
    }
}
