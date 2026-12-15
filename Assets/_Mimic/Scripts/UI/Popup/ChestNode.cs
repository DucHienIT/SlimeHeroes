using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One chest column of the chest popup: art by state, "Wave N", and under it the yellow OPEN button
// when ready, else a framed pill that reads the coins (locked) or Claimed (opened).
public class ChestNode : MonoBehaviour
{
    [SerializeField] private Image _art;
    [SerializeField] private UiLoop _artBob;
    [SerializeField] private TMP_Text _wave;
    [SerializeField] private Button _button;
    // the yellow button art and its side notches, shown only while the chest can be opened
    [SerializeField] private Image _buttonBg;
    [SerializeField] private GameObject _readyDeco;
    // the pill drawn instead while it cannot
    [SerializeField] private GameObject _idleFrame;
    [SerializeField] private TMP_Text _buttonLabel;
    [SerializeField] private Image _buttonCoin;
    [SerializeField] private Image _buttonCheck;
    [SerializeField] private UiLoop _buttonPulse;
    [Header("Look")]
    [SerializeField] private Sprite _lockArt;
    [SerializeField] private Sprite _readyArt;
    [SerializeField] private Sprite _openArt;
    [SerializeField] private Color _readyLabel;
    [SerializeField] private Color _idleLabel;
    [SerializeField] private Color _openLabel;

    public Button Button => _button;
    public RectTransform Art => _art.rectTransform;

    public void Set(ChestState state, int wave, int coins)
    {
        _art.sprite = state == ChestState.Ready ? _readyArt : state == ChestState.Opened ? _openArt : _lockArt;
        _wave.text = "Wave " + wave;
        bool ready = state == ChestState.Ready;
        _button.interactable = ready;
        _buttonBg.enabled = ready;
        _readyDeco.SetActive(ready);
        _idleFrame.SetActive(!ready);
        _buttonLabel.text = state == ChestState.Opened ? "Claimed" : ready ? "OPEN" : UiFormat.N(coins);
        _buttonLabel.color = state == ChestState.Opened ? _openLabel : ready ? _readyLabel : _idleLabel;
        _buttonCoin.gameObject.SetActive(state == ChestState.Locked);
        _buttonCheck.gameObject.SetActive(state == ChestState.Opened);
        _artBob.Play(ready);
        _buttonPulse.Play(ready);
    }
}
