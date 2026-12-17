using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One card of the fight's damage ranking (HudFightPanel), standing up: the item's picture big on a tile in its role's
// colour (MimicPalette.ItemType, the belly's block colour), its place on the tile's top-left corner (a medal for the
// first three, else its number), the boosters buffing it from the belly down the tile's right edge (ItemInstance.Buffs,
// the BuffOnly ones: their pictures on round discs, as the ring's badges) and under the tile its damage this wave, as
// text only (the user's call, 2026-12-17: "the icon bigger, only the text"). Laid out in the prefab; it rewrites only
// what changed.
public class HudRankRow : MonoBehaviour
{
    [SerializeField] private Image _medal;
    [SerializeField] private TMP_Text _place;
    [SerializeField] private Image _tile;
    [SerializeField] private Image _picture;
    [SerializeField] private TMP_Text _damage;
    // The boosters' discs, top to bottom, and the picture on each.
    [SerializeField] private GameObject[] _badges;
    [SerializeField] private Image[] _badgeIcons;

    private int _shownPlace = -1, _shownDamage = -1, _shownStar = -1;
    private ItemDef _shownDef;
    // Each disc's booster and its star as shown (its top star has its own picture).
    private ItemInstance[] _shownBuffs;
    private int[] _shownBuffStars;

    // place: 0 for the best. medals: gold, silver, bronze.
    public void Show(ItemInstance it, int place, Sprite[] medals, IconCatalog icons, MimicPalette palette, int maxStar)
    {
        if (place != _shownPlace)
        {
            _shownPlace = place;
            bool medal = place < medals.Length;
            _medal.gameObject.SetActive(medal);
            _place.gameObject.SetActive(!medal);
            if (medal) _medal.sprite = medals[place];
            else _place.SetText("{0}", place + 1);
        }
        if (it.Def != _shownDef || it.Star != _shownStar)
        {
            _shownDef = it.Def;
            _shownStar = it.Star;
            _tile.color = palette.ItemType(it.Def.Type);
            _picture.sprite = icons.Item(it.Def.Id, it.Star, maxStar);
        }
        ShowDamage(it.Dealt);
        ShowBuffs(it, icons, maxStar);
    }

    // Under 10 000 in full, then 12.3K, then 4.56M (one key a step, so the text is set only when it reads differently).
    private void ShowDamage(float v)
    {
        int key = v < 10000f ? Mathf.RoundToInt(v)
            : v < 1000000f ? 10000 + Mathf.RoundToInt(v / 100f)
            : 2000000 + Mathf.RoundToInt(v / 10000f);
        if (key == _shownDamage) return;
        _shownDamage = key;
        if (v < 10000f) _damage.SetText("{0}", Mathf.Round(v));
        else if (v < 1000000f) _damage.SetText("{0:1}K", v / 1000f);
        else _damage.SetText("{0:2}M", v / 1000000f);
    }

    private void ShowBuffs(ItemInstance it, IconCatalog icons, int maxStar)
    {
        int n = _badges.Length;
        if (_shownBuffs == null)
        {
            _shownBuffs = new ItemInstance[n];
            _shownBuffStars = new int[n];
        }
        // The boosters that stay in the belly (BuffOnly), as the ring's badges (ItemView.DrawBuffs).
        var buffs = it.Buffs;
        int next = 0;
        for (int i = 0; i < n; i++)
        {
            ItemInstance b = null;
            while (b == null && next < buffs.Count)
            {
                var from = buffs[next++];
                if (from.BuffOnly && from.InBag) b = from;
            }
            int star = b != null ? b.Star : 0;
            if (b == _shownBuffs[i] && star == _shownBuffStars[i]) continue;
            _shownBuffs[i] = b;
            _shownBuffStars[i] = star;
            _badges[i].SetActive(b != null);
            if (b != null) _badgeIcons[i].sprite = icons.Item(b.Def.Id, b.Star, maxStar);
        }
    }
}
