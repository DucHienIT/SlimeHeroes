using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One day of the Daily Login popup, the FantasyHero pack's RewardFrame: "DAY N" (or TODAY) over the frame and the day's
// reward in it. Today's wears the pack's yellow focus border; a claimed one is dimmed under a check. A small card shows
// one reward: its icon and amount (coins, the gear's rarity, or the blueprints' count). The last day is the wide card:
// a tile per reward side by side, the amount on each tile's foot (2026-12-14, the user's call, after a reference shot).
public class DailyLoginCard : MonoBehaviour
{
    public enum State { Later, Today, Claimed }

    [SerializeField] private Button _button;
    [SerializeField] private TMP_Text _day;
    // A small card's reward (none on the wide card).
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _amount;
    // The wide card's tiles in their order on it (none on a small card): the coins, the gear, the blueprints. One the day
    // does not give is off, and the row closes up.
    [SerializeField] private GainChip _coinsTile;
    [SerializeField] private GainChip _gearTile;
    [SerializeField] private GainChip _sheetsTile;
    [SerializeField] private GameObject _focus;
    [SerializeField] private GameObject _claimed;
    [SerializeField] private RectTransform _check;
    [SerializeField] private UiLoop _pulse;
    [Header("Look")]
    [SerializeField] private Color _dayColor;
    [SerializeField] private Color _todayColor;

    public Button Button => _button;
    public RectTransform Icon => _icon.rectTransform;
    public RectTransform Check => _check;
    public GainChip CoinsTile => _coinsTile;
    public GainChip GearTile => _gearTile;
    public GainChip SheetsTile => _sheetsTile;

    // A small card: its one reward.
    public void Set(int day, State state, Sprite icon, string amount)
    {
        SetState(day, state);
        _icon.sprite = icon;
        _amount.text = amount;
    }

    // The day and its state. The wide card's tiles are the dialog's to fill (DailyLoginDialog.SetWide).
    public void SetState(int day, State state)
    {
        bool today = state == State.Today;
        _day.text = today ? "TODAY" : "DAY " + (day + 1);
        _day.color = today ? _todayColor : _dayColor;
        _focus.SetActive(today);
        _claimed.SetActive(state == State.Claimed);
        _button.interactable = today;
        if (_pulse != null) _pulse.Play(today);
    }

    // The item a claim gave takes the gear's place on a small card.
    public void ShowIcon(Sprite icon)
    {
        if (icon != null) _icon.sprite = icon;
    }
}
