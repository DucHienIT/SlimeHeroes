using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One card of the Encyclopedia's Items page: a collectible card (2026-12-16; the old menu's UnitCard before) in the
// item's type colour: the item in its window, its best stars at the top, an EVOLVED tag over its name banner, a red "!"
// while it has coins waiting. Not gobbled yet: the card face down, the chapter it drops in on its banner. A tap
// collects the coins waiting, else opens the big card (ItemDialog).
public class ItemCard : MonoBehaviour
{
    [SerializeField] private Button _button;
    // The face-up card's rim and window, tinted in the item's type colour.
    [SerializeField] private Image _frame;
    [SerializeField] private Image _window;
    [SerializeField] private GameObject _face;
    [SerializeField] private TMP_Text _name;
    [SerializeField] private ItemArt _art;
    [SerializeField] private StarRow _stars;
    [SerializeField] private GameObject _tagBox;
    [SerializeField] private TMP_Text _tag;
    // The card face down, and the chapter on its banner.
    [SerializeField] private GameObject _lock;
    [SerializeField] private TMP_Text _lockText;
    [SerializeField] private GameObject _reward;
    [Header("Look")]
    // The art window: the card's colour washed toward _windowWash by _windowMix, so the picture stands out on it.
    [SerializeField] private Color _windowWash;
    [SerializeField] private float _windowMix;

    private Action _onClick;

    public ItemArt Art => _art;

    private void Awake() => _button.onClick.AddListener(() => _onClick?.Invoke());

    // The caller fills Art itself. tint: the item's type colour. unpaid: coins wait to be collected (the red "!").
    public void Set(string name, int stars, string tag, bool owned, Color tint, string lockText, bool unpaid, Action onClick)
    {
        _face.SetActive(owned);
        _lock.SetActive(!owned);
        _name.text = name;
        _stars.Set(stars);
        _tagBox.SetActive(owned && !string.IsNullOrEmpty(tag));
        _tag.text = tag;
        _lockText.text = lockText;
        _reward.SetActive(unpaid);
        _frame.color = tint;
        _window.color = Color.Lerp(tint, _windowWash, _windowMix);
        _onClick = onClick;
    }
}
