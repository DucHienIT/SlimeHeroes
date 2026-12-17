using TMPro;
using UnityEngine;

// The slime's card under it in a fight (the user's call, 2026-12-16, with a reference's hero panel: "put the character's
// info in the empty space under the slime"): its HP bar (a HudHp; the one on the stats strip goes away with the strip, HudView), its
// three numbers (attack, DEF, heal: RunManager.BellyStats, what the stats strip over the board shows between waves; the
// strip shrinks away with the board) and the damage ranking: the belly's items that hit foes (and any other that dealt
// damage), by the damage they have dealt this wave (ItemInstance.Dealt), best first, one HudRankRow card each: left to
// right, _perLine a line, each line centred (2026-12-17: standing cards with a big icon in place of the rows' bars).
// It fades in as the slime lands (BellyFrame.Fight from _inFrom to 1) and out as the items fly home, rising _rise px into
// place; its top hangs _gap under the slime's feet in the fight (BellyFrame.FightFeetY). It shows as many lines of cards
// as there is room for down to the screen's bottom (1 on 9:16, 2 on a taller screen), at most its cards', and is as tall
// as the lines it shows. Nothing in it takes a touch. HudView ticks it.
public class HudFightPanel : MonoBehaviour
{
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private HudHp _hp;
    [SerializeField] private TMP_Text _attack;
    [SerializeField] private TMP_Text _armor;
    [SerializeField] private TMP_Text _heal;
    // The ranking's title line, off while no row shows.
    [SerializeField] private GameObject _title;
    // The cards, best first (pivot top-left): _perLine a line, _cardWidth apart, the first line's top _rowsTop under the
    // panel's, the lines _lineHeight apart.
    [SerializeField] private HudRankRow[] _rows;
    [SerializeField] private int _perLine;
    [SerializeField] private float _cardWidth;
    [SerializeField] private float _rowsTop;
    [SerializeField] private float _lineHeight;
    // The first three places': gold, silver, bronze.
    [SerializeField] private Sprite[] _medals;
    // Logical px: under the slime's feet, the way it rises in, and kept free over the screen's bottom.
    [SerializeField] private float _gap;
    [SerializeField] private float _rise;
    [SerializeField] private float _bottomMargin;
    // The panel's height with no card (its rims, the HP line, the title) and with the title off.
    [SerializeField] private float _baseHeight;
    [SerializeField] private float _bareHeight;
    // How far the fight has come in (BellyFrame.Fight) when it starts fading in.
    [SerializeField] private float _inFrom;

    private IconCatalog _icons;
    private MimicPalette _palette;
    private int _maxStar;
    // The ranked items, best first (more than a belly holds).
    private readonly ItemInstance[] _order = new ItemInstance[64];
    private int _shownAttack = -1, _shownArmor = -1, _shownHeal = -1, _shownRows = -1;
    private float _shownY = float.NaN;

    public void Bind(IconCatalog icons, MimicPalette palette, int maxStar)
    {
        _icons = icons;
        _palette = palette;
        _maxStar = maxStar;
    }

    // How far in it is now (0: hidden .. 1). dt: screen time (the HP's ghost).
    public float Tick(RunManager run, BellyFrame fr, float dt)
    {
        float t = fr != null ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_inFrom, 1f, fr.Fight)) : 0f;
        bool on = t > 0f && _icons != null;
        if (gameObject.activeSelf != on) gameObject.SetActive(on);
        if (!on) return 0f;
        _group.alpha = t;
        float top = fr.FightFeetY + _gap;
        int maxLines = (_rows.Length + _perLine - 1) / _perLine;
        int lines = Mathf.Clamp(Mathf.FloorToInt((fr.Bottom - _bottomMargin - top - _baseHeight) / _lineHeight), 1, maxLines);
        int rows = Rank(run, Mathf.Min(lines * _perLine, _rows.Length));
        Lay(top + (1f - t) * _rise, rows);
        _hp.Tick(run, dt);
        Stats(run);
        return t;
    }

    // The ranked items into _order, the first `room` into the rows; how many rows show.
    private int Rank(RunManager run, int room)
    {
        var items = run.Bag.ItemList;
        int n = 0;
        for (int i = 0; i < items.Count && n < _order.Length; i++)
        {
            var it = items[i];
            if (!it.InBag || !(it.Dealt > 0f || it.Act.HitsFoes)) continue;
            // Best first; a tie keeps the belly's order.
            int j = n++;
            while (j > 0 && _order[j - 1].Dealt < it.Dealt)
            {
                _order[j] = _order[j - 1];
                j--;
            }
            _order[j] = it;
        }
        int rows = Mathf.Min(n, room);
        for (int i = 0; i < _rows.Length; i++)
        {
            bool shown = i < rows;
            if (_rows[i].gameObject.activeSelf != shown) _rows[i].gameObject.SetActive(shown);
            if (shown) _rows[i].Show(_order[i], i, _medals, _icons, _palette, _maxStar);
        }
        for (int i = 0; i < n; i++) _order[i] = null;
        return rows;
    }

    // The panel's top at logical y (the frame's, y down), as tall as `rows` cards need; the cards in their lines.
    private void Lay(float y, int rows)
    {
        var rt = (RectTransform)transform;
        if (rows != _shownRows)
        {
            _shownRows = rows;
            _title.SetActive(rows > 0);
            int lines = (rows + _perLine - 1) / _perLine;
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, rows > 0 ? _baseHeight + lines * _lineHeight : _bareHeight);
            for (int i = 0; i < rows; i++)
            {
                int line = i / _perLine, col = i % _perLine;
                int inLine = Mathf.Min(_perLine, rows - line * _perLine);
                float x = (rt.sizeDelta.x - inLine * _cardWidth) / 2f + col * _cardWidth;
                ((RectTransform)_rows[i].transform).anchoredPosition = new Vector2(x, -(_rowsTop + line * _lineHeight));
            }
        }
        if (y == _shownY) return;
        _shownY = y;
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -y);
    }

    // Attack and heal whole, DEF in tenths (an item gives 1.5 a star), as the stats strip shows them.
    private void Stats(RunManager run)
    {
        run.BellyStats(out float attack, out float armor, out float heal);
        int a = JsMath.Round(attack), d = JsMath.Round(armor * 10f), h = JsMath.Round(heal);
        if (a != _shownAttack)
        {
            _shownAttack = a;
            _attack.SetText("{0}", a);
        }
        if (d != _shownArmor)
        {
            _shownArmor = d;
            if (d % 10 == 0) _armor.SetText("{0}", d / 10);
            else _armor.SetText("{0:1}", d / 10f);
        }
        if (h != _shownHeal)
        {
            _shownHeal = h;
            _heal.SetText("{0}", h);
        }
    }
}
