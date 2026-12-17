using UnityEngine;
using UnityEngine.UI;
using TMPro;

// One reward tile on the rewards popup (RewardsDialog), the pack's ItemFrame_Square_02: coins or an unlock (XP and a
// level up went with the account level, 2026-12-16). The tile takes its colours by kind; an unlock wears a corner tag.
// (The game-over panel's tiles, which named themselves on a tap, went on 2026-12-17: its rewards are labelled rows.)
public class GainChip : MonoBehaviour
{
    public enum Look { Coins, Unlock }

    [SerializeField] private Image _bg;
    [SerializeField] private Image _gradient;
    [SerializeField] private Image _glow;
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _text;
    [SerializeField] private GameObject _tag;
    [SerializeField] private TMP_Text _tagText;
    [Header("Look")]
    // By Look: the pack's Yellow and Purple tiles.
    [SerializeField] private Color[] _bgs;
    [SerializeField] private Color[] _gradients;
    [SerializeField] private Color[] _glows;

    public void Set(Sprite icon, string text, Look look, string tag)
    {
        int i = (int)look;
        _icon.sprite = icon;
        _text.text = text;
        _bg.color = _bgs[i];
        _gradient.color = _gradients[i];
        _glow.color = _glows[i];
        _tag.SetActive(tag != null);
        if (tag != null) _tagText.text = tag;
    }
}
