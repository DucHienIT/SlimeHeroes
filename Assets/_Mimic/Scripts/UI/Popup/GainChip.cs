using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One reward tile on the game-over panel (demo .gain span), the pack's ItemFrame_Square_02: coins, XP,
// a level up, an unlock, an Equipment item. The tile takes its colours by kind; a level up, an unlock or a first /
// perfect win's item wears a corner tag. SetCard shows a baked picture that is a whole tile of its own instead (the
// random-gear card of a rarity, 2026-12-14), with no colour tile under it. A tile can name itself on a tap (Named; the result
// panel's gear and blueprints, 2026-12-14, the user's call).
public class GainChip : MonoBehaviour
{
    public enum Look { Coins, Xp, LevelUp, Unlock, Equipment }

    [SerializeField] private Image _bg;
    [SerializeField] private Image _gradient;
    [SerializeField] private Image _glow;
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _text;
    [SerializeField] private GameObject _tag;
    [SerializeField] private TMP_Text _tagText;
    // The tile's border, hidden with the colour tile (_bg, its gradient and glow below it) while a card shows (SetCard).
    // Left empty on a chip that never shows one.
    [SerializeField] private GameObject _border;
    // The tile as a button: a see-through Image on its root takes the tap (the tile's own pictures are not raycast targets).
    // Left empty on a chip that never names itself.
    [SerializeField] private Button _tap;
    [Header("Look")]
    // By Look: the pack's Yellow, Blue, Green, Purple and Red tiles.
    [SerializeField] private Color[] _bgs;
    [SerializeField] private Color[] _gradients;
    [SerializeField] private Color[] _glows;

    // The icon's authored place, kept when a card stretches it over the tile, and whether one does now.
    private Vector2 _iconMin, _iconMax, _iconPos, _iconSize;
    private bool _card;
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
        if (_card) SetFrame(false);
        int i = (int)look;
        _icon.sprite = icon;
        _text.text = text;
        _bg.color = _bgs[i];
        _gradient.color = _gradients[i];
        _glow.color = _glows[i];
        _tag.SetActive(tag != null);
        if (tag != null) _tagText.text = tag;
    }

    // A baked card (its own frame, colour and shadow) fills the tile, over no colour tile; the text stays under it.
    public void SetCard(Sprite card, string text)
    {
        if (!_card) SetFrame(true);
        _icon.sprite = card;
        _text.text = text;
        _tag.SetActive(false);
    }

    // card: the colour tile goes and the icon stretches over the whole tile; else both come back as authored.
    private void SetFrame(bool card)
    {
        var rt = _icon.rectTransform;
        if (card)
        {
            _iconMin = rt.anchorMin;
            _iconMax = rt.anchorMax;
            _iconPos = rt.anchoredPosition;
            _iconSize = rt.sizeDelta;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
        else
        {
            rt.anchorMin = _iconMin;
            rt.anchorMax = _iconMax;
            rt.anchoredPosition = _iconPos;
            rt.sizeDelta = _iconSize;
        }
        _bg.gameObject.SetActive(!card);
        if (_border != null) _border.SetActive(!card);
        _card = card;
    }
}
