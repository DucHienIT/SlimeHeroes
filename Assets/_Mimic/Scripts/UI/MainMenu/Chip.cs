using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One filter chip: optional icon + label, gold when selected.
public class Chip : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private Image _bg;
    [SerializeField] private Image _frame;
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _label;
    [Header("Look")]
    [SerializeField] private Color _bgOn;
    [SerializeField] private Color _bgOff;
    [SerializeField] private Color _frameOn;
    [SerializeField] private Color _frameOff;
    [SerializeField] private Color _labelOn;
    [SerializeField] private Color _labelOff;

    private Action _onClick;

    private void Awake() => _button.onClick.AddListener(() => _onClick?.Invoke());

    public void Set(Sprite icon, string label, bool on, Action onClick)
    {
        _icon.gameObject.SetActive(icon != null);
        _icon.sprite = icon;
        _label.text = label;
        _bg.color = on ? _bgOn : _bgOff;
        _frame.color = on ? _frameOn : _frameOff;
        _label.color = on ? _labelOn : _labelOff;
        _onClick = onClick;
    }
}
