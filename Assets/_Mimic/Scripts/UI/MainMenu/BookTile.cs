using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One card of the Enemies page (demo .ec): a collectible card (2026-12-16), slate for an enemy and gold for a boss:
// the portrait in its window, a BOSS tag, the name on its banner, a red "!" while its coins wait (as the Items page's
// cards). Not met yet: the card face down. The kill count lives on the big card's back (FoeDialog).
public class BookTile : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private Image _frame;
    [SerializeField] private Image _window;
    [SerializeField] private GameObject _face;
    [SerializeField] private GameObject _back;
    [SerializeField] private Image _portrait;
    [SerializeField] private TMP_Text _name;
    [SerializeField] private GameObject _reward;
    [SerializeField] private GameObject _bossTag;
    [Header("Look")]
    // The art window: the card's colour washed toward _windowWash by _windowMix, so the picture stands out on it.
    [SerializeField] private Color _windowWash;
    [SerializeField] private float _windowMix;
    [SerializeField] private Color _plainTint;
    [SerializeField] private Color _bossTint;

    private Action _onClick;

    private void Awake() => _button.onClick.AddListener(() => _onClick?.Invoke());

    // unpaid: coins wait to be collected (the red "!").
    public void SetFoe(Sprite portrait, string name, bool known, bool boss, bool unpaid, Action onClick)
    {
        _face.SetActive(known);
        _back.SetActive(!known);
        _portrait.sprite = portrait;
        _name.text = name;
        _reward.SetActive(unpaid);
        _bossTag.SetActive(boss && known);
        var tint = boss ? _bossTint : _plainTint;
        _frame.color = tint;
        _window.color = Color.Lerp(tint, _windowWash, _windowMix);
        _onClick = onClick;
    }
}
