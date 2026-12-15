using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One "Level N - opens X" line of the level dialog: green with a check once reached.
public class UnlockRow : MonoBehaviour
{
    [SerializeField] private TMP_Text _label;
    [SerializeField] private Image _check;
    [SerializeField] private Color _doneColor;
    [SerializeField] private Color _todoColor;

    public void Set(string text, bool done)
    {
        _label.text = text;
        _label.color = done ? _doneColor : _todoColor;
        _check.enabled = done;
    }
}
