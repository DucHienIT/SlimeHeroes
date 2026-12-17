using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One reward tile on the game-over panel (demo .gain span), the pack's ItemFrame_Square_02: coins or an unlock (XP and a
// level up went with the account level, 2026-12-16). The tile takes its colours by kind; an unlock wears a corner tag. A
// tile can name itself on a tap (Named; 2026-12-14, the user's call).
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
    // The tile as a button: a see-through Image on its root takes the tap (the tile's own pictures are not raycast targets).
    // Left empty on a chip that never names itself.
    [SerializeField] private Button _tap;
    [Header("Look")]
    // By Look: the pack's Yellow and Purple tiles.
    [SerializeField] private Color[] _bgs;
    [SerializeField] private Color[] _gradients;
    [SerializeField] private Color[] _glows;

    // What a tap says, and who hears it; no name leaves the tile quiet.
    private string _name;
    private Action<GainChip> _onTap;

    public string Name => _name;

    private void Awake()
    {
        if (_tap != null) _tap.onClick.AddListener(Tapped);
    }

    // The tile says `name` when tapped, through `onTap`; null makes it quiet again. Set by whoever fills the tile, every time (a
    // pooled tile keeps what it was given).
    public void Named(string name, Action<GainChip> onTap)
    {
        _name = name;
        _onTap = onTap;
    }

    private void Tapped()
    {
        if (_name != null && _onTap != null) _onTap(this);
    }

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
