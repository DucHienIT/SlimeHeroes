using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One card of the Bestiary grid (demo .ec): portrait, name (none while unknown), a BOSS tag, a red "!" while its
// coins wait (as the Items page's cards), a frame coloured by boss / unknown. The kill count lives in the foe's dialog.
public class BookTile : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private Image _fill;
    [SerializeField] private Image _frame;
    [SerializeField] private Image _portrait;
    [SerializeField] private GameObject _unknownMark;
    [SerializeField] private TMP_Text _name;
    [SerializeField] private GameObject _reward;
    [SerializeField] private GameObject _bossTag;
    [Header("Look")]
    [SerializeField] private Color _fillPlain;
    [SerializeField] private Color _fillBoss;
    [SerializeField] private Color _fillUnknown;
    [SerializeField] private Color _framePlain;
    [SerializeField] private Color _frameBoss;
    [SerializeField] private Color _frameUnknown;
    [SerializeField] private Color _nameKnown;
    [SerializeField] private Color _nameUnknown;
    [SerializeField] private Color _portraitKnown;
    [SerializeField] private Color _portraitShadow;

    private Action _onClick;

    private void Awake() => _button.onClick.AddListener(() => _onClick?.Invoke());

    // unpaid: coins wait to be collected (the red "!").
    public void SetFoe(Sprite portrait, string name, bool known, bool boss, bool unpaid, Action onClick)
    {
        _portrait.sprite = portrait;
        _portrait.color = known ? _portraitKnown : _portraitShadow;
        _unknownMark.SetActive(!known);
        _name.text = name;
        _name.color = known ? _nameKnown : _nameUnknown;
        _reward.SetActive(unpaid);
        _bossTag.SetActive(boss);
        _fill.color = boss ? _fillBoss : known ? _fillPlain : _fillUnknown;
        _frame.color = boss ? _frameBoss : known ? _framePlain : _frameUnknown;
        _onClick = onClick;
    }
}
