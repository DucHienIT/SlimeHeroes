using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The Modes list (the user's call, 2026-12-09, after a reference's "Dungeon" screen): the Play tab's Modes button opens it, a card
// for each mode beside the chapters; today the Tower alone. A card shows the mode's name, where its climb stands (the floor), the
// tickets, the next boss's picture, a red "!" while it can be played, and a lock with the way to open it until it is open (the
// Tower: after chapter 4, TowerRules.AfterChapter; the Play tab's Modes button is locked the same way). A tap on an open card opens
// its popup over the list (TowerDialog).
public class ModesDialog : UiDialog
{
    [Header("Tower")]
    [SerializeField] private Button _tower;
    [SerializeField] private Image _towerArt;
    [SerializeField] private TMP_Text _towerFloor;
    [SerializeField] private TMP_Text _towerTickets;
    [SerializeField] private GameObject _towerBadge;
    // On the card while the mode is shut: the lock and what opens it.
    [SerializeField] private GameObject _towerLock;
    [SerializeField] private TMP_Text _towerLockText;
    // The art and the texts dimmed while it is shut.
    [SerializeField] private CanvasGroup _towerBody;
    [SerializeField] private float _shutAlpha;

    private float _tick;

    protected override void OnInit() => _tower.onClick.AddListener(OnTower);

    public void Show()
    {
        Refresh();
        Ctx.Dialogs.Open(this);
    }

    // The tickets come back with the clock: a check a second while it is up (and back from its popup).
    private void Update()
    {
        _tick -= Time.unscaledDeltaTime;
        if (_tick > 0f) return;
        _tick = 1f;
        if (Ctx != null) Refresh();
    }

    private void Refresh()
    {
        var tower = Ctx.Tower;
        bool open = tower.IsOpen;
        _towerLock.SetActive(!open);
        _towerBody.alpha = open ? 1f : _shutAlpha;
        if (!open) _towerLockText.text = TowerShut();
        int floor = tower.Floor;
        _towerFloor.text = "Floor " + floor;
        _towerArt.sprite = Ctx.Icons.Get("enemy", Ctx.Run.BossOfFloor(floor));
        _towerTickets.text = tower.Tickets + "/" + tower.MaxTickets;
        _towerBadge.SetActive(open && (tower.HasClimb || tower.HasTicket));
    }

    private string TowerShut() => ShutText(Ctx.Tower.Gate, Ctx.Data);

    // How the Modes open, for the Play tab's locked button and the Tower's card (the user's call, 2026-12-14): "Unlocks after beating
    // Chapter 4", the gate chapter (TowerManager.Gate), as AFK's lock says it. ("Unlocks at Chapter 5" was the first wording: chapter 5
    // opens at wave 5 of chapter 4, before the Tower does.)
    public static string ShutText(ChapterDef gate, GameData data) => gate == null ? "Coming soon"
        : "Unlocks after beating " + UiFormat.Hi(UiFormat.ChapterLabel(data.ChapterIndex(gate.Id)));

    private void OnTower()
    {
        if (!Ctx.Tower.IsOpen)
        {
            UiSfx.Play(UiSfx.Denied);
            Ctx.Toast.Show(TowerShut(), true);
            return;
        }
        UiSfx.Play(UiSfx.Tap);
        Ctx.Dialogs.Tower.Show();
    }
}
