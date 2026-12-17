using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One chest on a chapter's track in the chest popup (2026-12-17: the chest itself is the button, no OPEN button under
// it). Ready: the gold chest bobs on a glow and its label says "Open!"; locked: the wooden chest and the wave that opens
// it; opened: the open chest, faded, with a check. The popup decides what a tap does (ChestDialog.Tapped).
public class ChestNode : MonoBehaviour
{
    // the whole column (chest and label) takes the tap
    [SerializeField] private Button _button;
    [SerializeField] private Image _art;
    [SerializeField] private UiLoop _artBob;
    [SerializeField] private GameObject _glow;
    [SerializeField] private GameObject _check;
    [SerializeField] private TMP_Text _label;
    [Header("Words")]
    [SerializeField] private string _readyWord = "Open!";
    [Header("Look")]
    [SerializeField] private Sprite _lockArt;
    [SerializeField] private Sprite _readyArt;
    [SerializeField] private Sprite _openArt;
    [SerializeField] private Color _artTint;
    [SerializeField] private Color _openTint;
    [SerializeField] private Color _readyLabel;
    [SerializeField] private Color _idleLabel;

    public Button Button => _button;
    public RectTransform Art => _art.rectTransform;
    public ChestState State { get; private set; }
    public int Wave { get; private set; }
    public int Coins { get; private set; }

    public void Set(ChestState state, int wave, int coins)
    {
        State = state;
        Wave = wave;
        Coins = coins;
        bool ready = state == ChestState.Ready;
        bool opened = state == ChestState.Opened;
        _art.sprite = ready ? _readyArt : opened ? _openArt : _lockArt;
        _art.color = opened ? _openTint : _artTint;
        _glow.SetActive(ready);
        _check.SetActive(opened);
        _label.text = ready ? _readyWord : "Wave " + wave;
        _label.color = ready ? _readyLabel : _idleLabel;
        _artBob.Play(ready);
    }
}
