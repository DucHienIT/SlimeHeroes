using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Bestiary entry (demo Menu.showFoe). A foe not met yet shows its shadow and the chapters it appears
// in; a met one shows its numbers, its traits and its drops.
public class FoeDialog : UiDialog
{
    [SerializeField] private Image _portrait;
    [SerializeField] private GameObject _unknownMark;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _sub;
    [SerializeField] private GameObject _stats;
    [SerializeField] private TMP_Text _hp;
    [SerializeField] private TMP_Text _atk;
    [SerializeField] private TMP_Text _atkLabel;
    [SerializeField] private TMP_Text _speed;
    [SerializeField] private TMP_Text _armor;
    [SerializeField] private TextRow _traitTemplate;
    [SerializeField] private TMP_Text _where;
    [SerializeField] private TMP_Text _foot;
    [Header("Look")]
    [SerializeField] private Color _knownTint;
    [SerializeField] private Color _shadowTint;

    private UiRows<TextRow> _traits;
    private readonly List<string> _lines = new List<string>(12);

    protected override void OnInit() => _traits = new UiRows<TextRow>(_traitTemplate);

    public void Show(MenuData menuData, string type)
    {
        var data = Ctx.Data;
        var e = data.Enemy(type);
        bool met = Ctx.Collection.FoeSeen(type);
        _portrait.sprite = Ctx.Icons.Get("enemy", type);
        _portrait.color = met ? _knownTint : _shadowTint;
        _unknownMark.SetActive(!met);

        if (!met)
        {
            _title.text = "???";
            _sub.text = e.Boss ? "BOSS" : "Not met yet";
            _stats.SetActive(false);
            _traits.Trim(0);
            _where.gameObject.SetActive(true);
            _where.text = "Appears in " + UiFormat.Hi(menuData.Where(type));
            _foot.gameObject.SetActive(false);
            Ctx.Dialogs.Open(this);
            return;
        }

        _title.text = e.Name;
        _sub.text = e.Boss ? "BOSS - " + e.Intro : "Killed " + UiFormat.N(Ctx.Collection.FoeKills(type));
        _stats.SetActive(true);
        _hp.text = UiFormat.N(e.Hp);
        bool heal = e.Atk.Kind == AttackKind.Heal;
        _atk.text = heal ? "+" + UiFormat.Num(e.Atk.Heal) : UiFormat.Num(e.Atk.Dmg);
        _atkLabel.text = FoeNotes.AttackKindName(e.Atk.Kind) + " / " + UiFormat.Num(e.Atk.Cd) + "s";
        _speed.text = UiFormat.Num(e.Spd);
        _armor.text = UiFormat.Num(e.Armor);

        FoeNotes.Traits(data, e, _lines);
        if (_lines.Count == 0) _lines.Add("Nothing special - just bite it");
        for (int i = 0; i < _lines.Count; i++) _traits.Get(i).Set(_lines[i]);
        _traits.Trim(_lines.Count);

        _where.gameObject.SetActive(false);
        _foot.gameObject.SetActive(e.Loot.Count > 0);
        var sb = new StringBuilder("Drops: ");
        for (int i = 0; i < e.Loot.Count; i++)
        {
            if (i > 0) sb.Append(", ");
            sb.Append(data.Item(e.Loot[i]).Name);
        }
        _foot.text = sb.ToString();
        Ctx.Dialogs.Open(this);
    }
}
