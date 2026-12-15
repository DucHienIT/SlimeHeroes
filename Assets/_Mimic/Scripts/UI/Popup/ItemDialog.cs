using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

// Collection entry (demo Menu.showItem), laid out from the user's reference (2026-12-03, an item card from another
// game; on the pack's chest info popup): the item big over the panel's top edge on a glow, its name, its tags as pills
// in their colours and its best stars, what it does, its key numbers as boxes, its evolutions, the chapter it drops in.
// The numbers are the item's own at one star, before talents and mutations (no "x1.85 damage" a star: the user's call).
// Not owned yet: the shadow, the name and the rest hidden. Its own Dim over the dialogs' backdrop hides the menu (the
// user's call, 2026-12-03: the shared one let the menu show through).
public class ItemDialog : UiDialog
{
    private static readonly string[] RarityNames = { "Starter", "Common", "Rare", "Epic" };

    [SerializeField] private ItemArt _art;
    // The light behind the item: only once it is owned (a shadow does not shine).
    [SerializeField] private GameObject _glow;
    [SerializeField] private TMP_Text _title;
    // The row under the name (the tags, the rarity, the best stars): hidden while the item is not owned.
    [SerializeField] private GameObject _subRow;
    // One pill a tag, in ItemTags order (the first is the type); an item with more tags shows the first ones.
    [SerializeField] private Image[] _tagPills;
    [SerializeField] private TMP_Text[] _tagTexts;
    [SerializeField] private TMP_Text _sub;
    [SerializeField] private StarRow _best;
    [SerializeField] private TMP_Text _desc;
    // Left to right: what one action does, how often, the armor it adds, the coins it makes a wave (FillStats).
    [SerializeField] private GameObject _stats;
    [SerializeField] private ItemStatBox[] _statBoxes;
    // One row an evolution, in ItemDef.Evos order; a star not reached yet is dimmed.
    [FormerlySerializedAs("_tiers")] [SerializeField] private GameObject _evos;
    [FormerlySerializedAs("_tierRows")] [SerializeField] private TierRow[] _evoRows;
    [SerializeField] private TMP_Text _foot;

    [Header("Stat icons")]
    [SerializeField] private Sprite _attackIcon;
    [SerializeField] private Sprite _healIcon;
    [SerializeField] private Sprite _shieldIcon;
    [SerializeField] private Sprite _cooldownIcon;
    [SerializeField] private Sprite _armorIcon;
    [SerializeField] private Sprite _coinIcon;
    [SerializeField] private Sprite _damageBoostIcon;
    [SerializeField] private Sprite _speedBoostIcon;
    [SerializeField] private Sprite _blastIcon;

    [Header("Look")]
    // A tag's name on a dark pill, and on a light one (MimicPalette.DarkTextAbove).
    [SerializeField] private Color _tagTextLight;
    [SerializeField] private Color _tagTextDark;

    public void Show(MenuData menuData, string id, bool showRarity)
    {
        var def = Ctx.Data.Item(id);
        var r = Ctx.Data.Rules;
        int top = Ctx.Collection.ItemBest(id);
        bool known = top > 0;
        _art.Set(Ctx, def, known);
        _glow.SetActive(known);
        _title.text = known ? def.Name : "???";
        _subRow.SetActive(known);
        if (known) FillTags(def.Tags);
        _sub.gameObject.SetActive(showRarity);
        if (showRarity) _sub.text = def.Rarity >= 0 && def.Rarity < RarityNames.Length ? RarityNames[def.Rarity] : RarityNames[0];
        _best.Set(top);
        _desc.text = known ? def.Desc : "Gobble it once to see more.";

        _stats.SetActive(known && FillStats(def, r) > 0);
        _evos.SetActive(known && def.Evos.Count > 0);
        if (known) FillEvos(def, top);

        _foot.text = def.Rarity == 0 ? "Starting kit" : "Drops in " + UiFormat.Hi(UiFormat.ChapterLabel(def.Chapter));
        Ctx.Dialogs.Open(this);
    }

    // As the in-run info card counts them (ItemInfoCard.FillChips), at one star with nothing round it: what one action
    // does (damage, or heal / shield), how often, the armor it adds, the coins it makes a wave; a booster, what it gives
    // its neighbours. An item with none of these (the Bomb) shows the blast it makes when spat.
    private int FillStats(ItemDef def, Rules r)
    {
        int n = 0;
        var a = def.ActAt(1);
        if (a.IsActive)
        {
            if (a.HitsFoes)
            {
                float dmg = def.At(ItemStat.Dmg, 1, r);
                if (dmg > 0f) Stat(ref n, _attackIcon, Whole(dmg), "Damage");
            }
            else
            {
                float amount = def.At(ItemStat.Amount, 1, r);
                bool heal = a.Type == ActType.Heal;
                if (amount > 0f) Stat(ref n, heal ? _healIcon : _shieldIcon, Whole(amount), heal ? "Heal" : "Shield");
            }
            Stat(ref n, _cooldownIcon, def.At(ItemStat.Cd, 1, r).ToString("0.#", CultureInfo.InvariantCulture) + "s", "Cooldown");
        }
        var pv = def.Passive;
        if (pv.IsPassive)
        {
            bool dmg = pv.Stat == StatKind.Dmg;
            string buff = "+" + JsMath.Round(def.At(ItemStat.Buff, 1, r) * 100f).ToString(CultureInfo.InvariantCulture) + "%";
            Stat(ref n, dmg ? _damageBoostIcon : _speedBoostIcon, buff, dmg ? "Damage boost" : "Speed boost");
        }
        float armor = def.At(ItemStat.Armor, 1, r);
        if (armor > 0f) Stat(ref n, _armorIcon, armor.ToString("0.#", CultureInfo.InvariantCulture), "Armor");
        int coins = JsMath.Round(def.At(ItemStat.Coins, 1, r));
        if (coins > 0) Stat(ref n, _coinIcon, "+" + coins.ToString(CultureInfo.InvariantCulture), "Coins per wave");
        if (n == 0)
        {
            float blast = def.At(ItemStat.Spit, 1, r);
            if (blast > 0f) Stat(ref n, _blastIcon, Whole(blast), "Blast damage");
        }
        for (int i = n; i < _statBoxes.Length; i++) _statBoxes[i].Hide();
        return n;
    }

    private void Stat(ref int n, Sprite icon, string value, string label)
    {
        if (n >= _statBoxes.Length) return;
        _statBoxes[n++].Set(icon, value, label);
    }

    private static string Whole(float v) => JsMath.Round(v).ToString(CultureInfo.InvariantCulture);

    // A row an evolution: the stars it comes at, its name and what it does; lit once the best star has reached it, locked
    // before (TierRow).
    private void FillEvos(ItemDef def, int top)
    {
        for (int i = 0; i < _evoRows.Length; i++)
        {
            bool used = i < def.Evos.Count;
            _evoRows[i].gameObject.SetActive(used);
            if (!used) continue;
            var evo = def.Evos[i];
            _evoRows[i].Set(evo.Star, "Evolves: " + evo.Name, evo.Desc, evo.Star <= top);
        }
    }

    // A pill a tag, lowest bit first, in the tag's colour with its name on it; the row's layout sizes and centres them.
    private void FillTags(ItemTags tags)
    {
        int n = 0;
        for (int bits = (int)tags; bits != 0 && n < _tagPills.Length; bits &= bits - 1)
        {
            var tag = (ItemTags)(bits & -bits);
            var c = Ctx.Palette.ItemType(tag);
            _tagPills[n].color = c;
            _tagTexts[n].color = MimicPalette.Luminance(c) > MimicPalette.DarkTextAbove ? _tagTextDark : _tagTextLight;
            _tagTexts[n].text = tag.ToString();
            n++;
        }
        for (int i = 0; i < _tagPills.Length; i++) _tagPills[i].gameObject.SetActive(i < n);
    }
}
