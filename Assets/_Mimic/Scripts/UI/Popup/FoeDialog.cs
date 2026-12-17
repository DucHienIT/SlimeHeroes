using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Bestiary entry (demo Menu.showFoe) as a collectible card (CardDialog, 2026-12-16). The card is slate for an enemy and
// gold for a boss. Its front: the enemy big in the card's window, a BOSS tag top left, its name on the banner. Its back:
// the name, how many were killed, its numbers as icon boxes, its traits (FoeNotes), its drops as their pictures. Not
// met yet: the card face down, the chapters it appears in on its banner.
public class FoeDialog : CardDialog
{
    // Both faces' rims, and the front's window: tinted _plainTint, or _bossTint for a boss.
    [SerializeField] private Image[] _frames;
    [SerializeField] private Image _window;
    [SerializeField] private GameObject _face;
    [SerializeField] private GameObject _hidden;
    [SerializeField] private Image _portrait;
    [SerializeField] private GameObject _bossTag;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _backTitle;
    [SerializeField] private TMP_Text _sub;
    [SerializeField] private TMP_Text _hp;
    [SerializeField] private Image _atkIcon;
    [SerializeField] private TMP_Text _atk;
    [SerializeField] private TMP_Text _atkLabel;
    [SerializeField] private TMP_Text _speed;
    [SerializeField] private TMP_Text _armor;
    [SerializeField] private TextRow _traitTemplate;
    // On the face-down card's banner: "Appears in Chapter N".
    [SerializeField] private TMP_Text _where;
    // "Drops" over a row of the items' pictures (the shadow of one not found yet).
    [SerializeField] private GameObject _drops;
    [SerializeField] private ItemArt _dropTemplate;
    [Header("Stat icons")]
    [SerializeField] private Sprite _attackIcon;
    [SerializeField] private Sprite _healIcon;
    [Header("Look")]
    // The art window: the card's colour washed toward _windowWash by _windowMix, so the picture stands out on it.
    [SerializeField] private Color _windowWash;
    [SerializeField] private float _windowMix;
    [SerializeField] private Color _plainTint;
    [SerializeField] private Color _bossTint;

    private UiRows<TextRow> _traits;
    private UiRows<ItemArt> _dropArts;
    private readonly List<string> _lines = new List<string>(12);
    private MenuData _lists;

    protected override void OnInit()
    {
        base.OnInit();
        _traits = new UiRows<TextRow>(_traitTemplate);
        _dropArts = new UiRows<ItemArt>(_dropTemplate);
    }

    // ids: the Enemies page's tiles in order (under its chapter filter); index: the one tapped; from: its tile.
    public void Show(MenuData lists, IReadOnlyList<string> ids, int index, RectTransform from)
    {
        _lists = lists;
        Browse(ids, index, from);
    }

    protected override bool Fill(string type)
    {
        var data = Ctx.Data;
        var e = data.Enemy(type);
        bool met = Ctx.Collection.FoeSeen(type);
        _face.SetActive(met);
        _hidden.SetActive(!met);
        if (!met)
        {
            _where.text = "Appears in " + UiFormat.Hi(_lists.Where(type));
            return false;
        }

        var tint = e.Boss ? _bossTint : _plainTint;
        for (int i = 0; i < _frames.Length; i++) _frames[i].color = tint;
        _window.color = Color.Lerp(tint, _windowWash, _windowMix);
        _portrait.sprite = Ctx.Icons.Get("enemy", type);
        _bossTag.SetActive(e.Boss);
        _title.text = e.Name;
        _backTitle.text = e.Name;
        _sub.text = "Killed " + UiFormat.Hi(UiFormat.N(Ctx.Collection.FoeKills(type)));
        _hp.text = UiFormat.N(e.Hp);
        bool heal = e.Atk.Kind == AttackKind.Heal;
        _atkIcon.sprite = heal ? _healIcon : _attackIcon;
        _atk.text = heal ? "+" + UiFormat.Num(e.Atk.Heal) : UiFormat.Num(e.Atk.Dmg);
        _atkLabel.text = FoeNotes.AttackKindName(e.Atk.Kind) + " / " + UiFormat.Num(e.Atk.Cd) + "s";
        _speed.text = UiFormat.Num(e.Spd);
        _armor.text = UiFormat.Num(e.Armor);

        FoeNotes.Traits(data, e, _lines);
        if (_lines.Count == 0) _lines.Add("Nothing special - just squash it");
        for (int i = 0; i < _lines.Count; i++) _traits.Get(i).Set(_lines[i]);
        _traits.Trim(_lines.Count);

        _drops.SetActive(e.Loot.Count > 0);
        for (int i = 0; i < e.Loot.Count; i++)
        {
            string id = e.Loot[i];
            _dropArts.Get(i).Set(Ctx, data.Item(id), Ctx.Collection.ItemBest(id) > 0);
        }
        _dropArts.Trim(e.Loot.Count);
        return true;
    }
}
