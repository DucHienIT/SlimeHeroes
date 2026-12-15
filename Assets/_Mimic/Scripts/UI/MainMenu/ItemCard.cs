using System;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

// One card of the Encyclopedia's Items page (the old menu's UnitCard): name ribbon on top, the item, its best
// stars and a tag line (rarity or evolution; none for an empty tag), a red "!" while it has coins waiting. Not gobbled yet: the
// shadow under a lock, and where it drops. A tap collects the coins waiting, else opens the item's details.
public class ItemCard : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private Image _frame;
    [SerializeField] private TMP_Text _name;
    [SerializeField] private ItemArt _art;
    [SerializeField] private StarRow _stars;
    [SerializeField] private GameObject _tagBox;
    [SerializeField] private TMP_Text _tag;
    [SerializeField] private GameObject _lock;
    [SerializeField] private TMP_Text _lockText;
    [FormerlySerializedAs("_newBadge")]
    [SerializeField] private GameObject _reward;
    [Header("Look")]
    [SerializeField] private Color _framePlain;
    [SerializeField] private Color _frameRare;
    [SerializeField] private Color _frameEpic;
    [SerializeField] private Color _frameLocked;

    private Action _onClick;

    public ItemArt Art => _art;

    private void Awake() => _button.onClick.AddListener(() => _onClick?.Invoke());

    // The caller fills Art itself. rarity: ItemDef.Rarity (2 rare, 3 epic, else plain).
    // unpaid: coins wait to be collected (the red "!").
    public void Set(string name, int stars, string tag, bool owned, int rarity, string lockText, bool unpaid, Action onClick)
    {
        _name.text = name;
        _stars.gameObject.SetActive(owned);
        _stars.Set(stars);
        _tagBox.SetActive(owned && !string.IsNullOrEmpty(tag));
        _tag.text = tag;
        _lock.SetActive(!owned);
        _lockText.text = lockText;
        _reward.SetActive(unpaid);
        _frame.color = !owned ? _frameLocked : rarity == 3 ? _frameEpic : rarity == 2 ? _frameRare : _framePlain;
        _onClick = onClick;
    }
}
