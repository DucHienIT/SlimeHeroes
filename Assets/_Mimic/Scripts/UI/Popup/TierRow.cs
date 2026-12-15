using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One evolution of the item popup (ItemDialog): the stars it comes at, its name and what it does. Two looks that tell
// apart at a glance (the user's call, 2026-12-03: a row only dimmed read as the same row): reached, a lit row with a
// gold border, gold stars, the name in the evo colour and a check; not reached yet, a dark row, grey stars, grey text
// and a lock.
public class TierRow : MonoBehaviour
{
    [SerializeField] private StarRow _stars;
    // The StarRow's star Images, to swap their sprite.
    [SerializeField] private Image[] _starIcons;
    [SerializeField] private TMP_Text _text;
    [SerializeField] private Image _fill;
    // Shown only once reached: the border and the check; the lock only before.
    [SerializeField] private GameObject _border;
    [SerializeField] private GameObject _check;
    [SerializeField] private GameObject _lock;

    [Header("Look")]
    [SerializeField] private Sprite _starOn;
    [SerializeField] private Sprite _starOff;
    [SerializeField] private Color _fillOn;
    [SerializeField] private Color _fillOff;
    // The line under the name; the name itself is in the evo style once reached, in _nameOff before.
    [SerializeField] private Color _descOn;
    [SerializeField] private Color _descOff;
    [SerializeField] private Color _nameOff;

    public void Set(int star, string name, string desc, bool reached)
    {
        _stars.Set(star);
        for (int i = 0; i < _starIcons.Length; i++) _starIcons[i].sprite = reached ? _starOn : _starOff;
        _fill.color = reached ? _fillOn : _fillOff;
        _border.SetActive(reached);
        _check.SetActive(reached);
        _lock.SetActive(!reached);
        _text.color = reached ? _descOn : _descOff;
        _text.text = (reached ? UiFormat.Evo(name) : "<color=#" + ColorUtility.ToHtmlStringRGBA(_nameOff) + ">" + name + "</color>")
            + "\n" + desc;
    }
}
