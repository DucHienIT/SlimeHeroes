using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;

// The info card of a held or dragged item, laid out from the user's UX sketch (2026-11-04; it was the demo's
// R.drawInfo text lines): the item in a slot on the left; on its right the name and stars, the numbers as icon chips
// (attack, heal or shield, cooldown, armor, coins a wave, spit; only those the item has; a number a buff from its
// neighbours changes in green, the buff after it) and what it does. Under them, on a darker band, what a booster gives its neighbours. It sits
// just over the slime, near the belly the finger is on, and goes down over the belly while a dragged item reaches
// up to it. Let go, it fades out where it was. The card itself keeps one look for every item (a neutral frame on the
// dark panel; the GD's feedback, 2026-11-10: a card tinted whole by type read badly); only the slot with the item, its
// picture alone, takes the item's type colour (ItemDef.Type, the colour of its block in the belly). Its tags
// (2026-11-06, the GD's mock-up) are pills in their own colours at the bottom right of the top part.
public class ItemInfoCard : MonoBehaviour
{
    // Once nothing holds it up, the card fades out over this long (s, screen time: not the fight's x2, and on through a
    // pause; the user's call, 2026-11-05: it went at once).
    private const float FadeTime = 0.25f;
    private const float Left = 28f;
    private const float Width = 664f;
    // Its bottom this far over Fpv.ViewBot, clear of the slime standing on that line (about 95 px tall, SlimeView).
    private const float OverHero = 100f;
    private const float TopLow = 924f;
    private const float ShadowDrop = 8f;
    // The top part: the slot on the left; the name, the chips and the description on the right. It is as tall as the
    // slot needs, or as the description's lines (DescLine each) need, whichever is taller.
    private const float HeadMin = 148f;
    private const float DescLine = 30f;
    private const float DescPad = 14f;
    private const float Pad = 16f;
    private const float SlotSize = 112f;
    private const float SlotInset = 14f;
    private const float ItemMaxCell = 80f;
    private const float TextLeft = Pad + SlotSize + 18f;
    private const float NameY = 32f;
    private const float ChipsY = 70f;
    private const float DescTop = 92f;
    private const float StarGap = 16f;
    private const float StarStep = 24f;
    private const float StarRadius = 11f;
    private const float StarSpriteRadius = 12f;
    // A chip: its icon (the GUI pack's 128-px icons) this big, its number after it, the next chip a gap further.
    private const float ChipIcon = 36f;
    private const float IconSpriteSize = 128f;
    private const float ChipIconGap = 5f;
    private const float ChipGap = 24f;
    // A chip that would run past the card's right padding starts a row this much lower, and the description goes down
    // with it (buffed numbers and the crit chip do not fit one row).
    private const float ChipRowStep = 40f;
    // A buff's "(+15%)" after a chip's number is this % of the number's size.
    private const int BuffNoteSize = 75;
    // The band under the head, inset in the card: a line for what the item gives its neighbours.
    private const float BandInset = 10f;
    private const float BandPadY = 7f;
    private const float BandLine = 30f;
    private const float BandTextLeft = 14f;
    // The tag pills, right-aligned at the top part's bottom: this tall, the name this far in from each end, this far
    // apart, their bottom this far over the top part's. A description line that would run under them puts them under
    // the description, this far below its last line.
    private const float PillHeight = 30f;
    private const float PillPadX = 12f;
    private const float PillGap = 8f;
    private const float PillBottom = 10f;
    private const float PillUnderDesc = 6f;

    [SerializeField] private SpriteRenderer _shadow;
    [SerializeField] private SpriteRenderer _fill;
    [SerializeField] private SpriteRenderer _frame;
    [SerializeField] private SpriteRenderer _slot;
    [SerializeField] private SpriteRenderer _slotBorder;
    [SerializeField] private ItemView _item;
    [SerializeField] private TMP_Text _name;
    [SerializeField] private SpriteRenderer[] _stars;
    [SerializeField] private TMP_Text _desc;
    [SerializeField] private SpriteRenderer[] _chipIcons;
    [SerializeField] private TMP_Text[] _chipValues;
    [SerializeField] private SpriteRenderer _band;
    [SerializeField] private TMP_Text _bandText;
    // One pill a tag (Ui/box_fill, sliced, placed by its content rect like the band; Fx/pill has no middle row to stretch)
    // and its name, in ItemTags order; an item with more tags shows the first ones.
    [SerializeField] private SpriteRenderer[] _tagPills;
    [SerializeField] private TMP_Text[] _tagTexts;
    [SerializeField] private MimicPalette _palette;

    [Header("Chip icons")]
    [SerializeField] private Sprite _attackIcon;
    [SerializeField] private Sprite _healIcon;
    [SerializeField] private Sprite _shieldIcon;
    [SerializeField] private Sprite _cooldownIcon;
    [SerializeField] private Sprite _armorIcon;
    // The coins a Resource item makes after each wave.
    [SerializeField] private Sprite _coinIcon;
    // The crit chance of an item's hits (the Lucky Hits icon).
    [SerializeField] private Sprite _critIcon;

    [Header("Colours")]
    [SerializeField] private Color _plain;
    [SerializeField] private Color _nameColor;
    // A gain: the "+xx%" on the band, a buff after a chip's number.
    [SerializeField] private Color _gainColor;
    // The card's frame, the same for every item (the evolve aura from star 4 instead).
    [SerializeField] private Color _frameColor;
    // The slot under the item: this dark colour, mixed this far toward the type colour; its border in the type colour.
    [SerializeField] private Color _slotColor;
    [Range(0f, 1f)] [SerializeField] private float _slotTypeMix;
    // A tag's name on a dark pill, and on a light one (MimicPalette.DarkTextAbove).
    [SerializeField] private Color _tagTextLight;
    [SerializeField] private Color _tagTextDark;
    // A tag named in the text is at least this light (relative luminance; TagWordColor).
    [Range(0f, 1f)] [SerializeField] private float _tagWordMinLuminance;

    private readonly StringBuilder _sb = new StringBuilder(128);
    private ItemInstance _shown;
    // The shown item's type colour, and its slot's colour.
    private Color _type;
    private Color _slotTint;
    private int _shownStar = -1;
    // The neighbours' buffs the chips show (ItemInstance.DmgMul / SpdMul, or where a dragged item would land).
    private float _dmgMul = 1f;
    private float _spdMul = 1f;
    private float _top = -1f;
    private float _height;
    private float _head = HeadMin;
    private float _nameWidth;
    // The chip rows (ChipRows); the description starts under the last.
    private int _chipRows = 1;
    private int _bandLines;
    // The shown tags: how many have a pill, each pill's width and colours, and the row's width.
    private int _tagCount;
    private float[] _pillWidth;
    private Color[] _pillColor;
    private Color[] _pillTextColor;
    private float _tagsWidth;
    private float _heldTop = -1f;
    // 1 while the card is held up, down to 0 as it fades out; and the alpha the prefab-coloured parts were last given.
    private float _alpha = 1f;
    private float _tinted = 1f;
    // The prefab's own colours of the parts the code does not colour, read at the first fade.
    private SpriteRenderer[] _fadeSprites;
    private Color[] _spriteColors;
    private TMP_Text[] _fadeTexts;
    private Color[] _textColors;

    // Up, or fading out.
    public bool IsUp => _shown != null;

    public void Hide()
    {
        _shown = null;
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }

    // dmgMul / spdMul: the buffs its neighbours give it (1: none). heldTop: the dragged item's top edge as drawn
    // (DragView.GhostTop), or below 0 when the card is up from a hold.
    public void Show(RunManager run, ItemInstance it, float dmgMul, float spdMul, float heldTop, float time)
    {
        _alpha = 1f;
        _heldTop = heldTop;
        Draw(run, it, dmgMul, spdMul, time);
    }

    // Nothing holds the card up: it fades out where it was, the last item on it, then hides. dt: screen time.
    public void Fade(RunManager run, float time, float dt)
    {
        if (_shown == null) { Hide(); return; }
        _alpha -= dt / FadeTime;
        if (_alpha <= 0f) { Hide(); return; }
        Draw(run, _shown, _dmgMul, _spdMul, time);
    }

    private void Draw(RunManager run, ItemInstance it, float dmgMul, float spdMul, float time)
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        var stars = run.Data.Rules.Star;
        bool buffs = dmgMul != _dmgMul || spdMul != _spdMul;
        _dmgMul = dmgMul;
        _spdMul = spdMul;
        if (it != _shown || it.Star != _shownStar) Fill(run, it);
        else if (buffs)
        {
            // A dragged item over another spot: only the chips change, laid out again (a second chip row makes the card
            // taller).
            FillChips(run, it);
            _head = HeadHeight();
            _top = -1f;
        }
        float height = _head + (_bandLines > 0 ? _bandLines * BandLine + 2f * BandPadY + BandInset : 0f);
        float top = run.Data.Rules.Fpv.ViewBot - OverHero - height;
        if (_heldTop >= 0f && _heldTop < top + height + ShadowDrop) top = TopLow;
        if (top != _top || height != _height) Layout(top, height);

        float a = _alpha;
        if (a != _tinted) Tint(a);
        bool evo = it.Star >= stars.EvolveAt;
        var aura = _item.AuraColor(it.Star, stars.Max, time);
        var frame = evo ? aura : _frameColor;
        frame.a *= a;
        _frame.color = frame;
        var border = evo ? aura : _type;
        border.a *= a;
        _slotBorder.color = border;
        var slot = _slotTint;
        slot.a *= a;
        _slot.color = slot;
        var name = evo ? aura : _nameColor;
        name.a *= a;
        _name.color = name;
        var star = _plain;
        star.a *= a;
        for (int i = 0; i < _stars.Length; i++) _stars[i].color = star;
        for (int i = 0; i < _tagCount; i++)
        {
            var pill = _pillColor[i];
            pill.a *= a;
            _tagPills[i].color = pill;
            var text = _pillTextColor[i];
            text.a *= a;
            _tagTexts[i].color = text;
        }

        // The item's picture alone (Bare: no block in the slot; the user's call, 2026-11-06), as big as the slot holds it.
        ShapeMath.Bounds(it.Cells, out int bw, out int bh);
        float room = SlotSize - 2f * SlotInset;
        float cs = Mathf.Min(ItemMaxCell, room / Mathf.Max(bw, bh));
        float slotTop = top + (_head - SlotSize) / 2f;
        var pose = new ItemPose
        {
            X = Left + Pad + (SlotSize - bw * cs) / 2f, Y = slotTop + (SlotSize - bh * cs) / 2f, Cell = cs, Alpha = a, Charge = -1f,
            Bare = true, NoStars = true,
        };
        _item.Render(it, stars, time, pose);
    }

    // The parts the prefab colours (the card, the band, the chips and the texts), at the fade's alpha.
    private void Tint(float a)
    {
        if (_fadeSprites == null) ReadColors();
        for (int i = 0; i < _fadeSprites.Length; i++)
        {
            var c = _spriteColors[i];
            c.a *= a;
            _fadeSprites[i].color = c;
        }
        for (int i = 0; i < _fadeTexts.Length; i++)
        {
            var c = _textColors[i];
            c.a *= a;
            _fadeTexts[i].color = c;
        }
        _tinted = a;
    }

    private void ReadColors()
    {
        _fadeSprites = new SpriteRenderer[3 + _chipIcons.Length];
        _fadeSprites[0] = _shadow;
        _fadeSprites[1] = _fill;
        _fadeSprites[2] = _band;
        _chipIcons.CopyTo(_fadeSprites, 3);
        _spriteColors = new Color[_fadeSprites.Length];
        for (int i = 0; i < _fadeSprites.Length; i++) _spriteColors[i] = _fadeSprites[i].color;
        _fadeTexts = new TMP_Text[2 + _chipValues.Length];
        _fadeTexts[0] = _desc;
        _fadeTexts[1] = _bandText;
        _chipValues.CopyTo(_fadeTexts, 2);
        _textColors = new Color[_fadeTexts.Length];
        for (int i = 0; i < _fadeTexts.Length; i++) _textColors[i] = _fadeTexts[i].color;
    }

    private void Layout(float top, float height)
    {
        _top = top;
        _height = height;
        SpriteFit.ContentRect(_fill, Left, top, Width, height);
        SpriteFit.ContentRect(_frame, Left, top, Width, height);
        SpriteFit.ContentRect(_shadow, Left, top + ShadowDrop, Width, height);
        float slotTop = top + (_head - SlotSize) / 2f;
        SpriteFit.ContentRect(_slot, Left + Pad, slotTop, SlotSize, SlotSize);
        SpriteFit.ContentRect(_slotBorder, Left + Pad, slotTop, SlotSize, SlotSize);
        _name.transform.localPosition = LogicalFrame.ToWorld(Left + TextLeft, top + NameY);
        _desc.transform.localPosition = LogicalFrame.ToWorld(Left + TextLeft, top + DescY);
        PlaceStars();
        PlaceChips();
        PlaceTags();
        bool band = _bandLines > 0;
        _band.enabled = band;
        _bandText.enabled = band;
        if (!band) return;
        float bandTop = top + _head, bandHeight = _bandLines * BandLine + 2f * BandPadY;
        SpriteFit.ContentRect(_band, Left + BandInset, bandTop, Width - 2f * BandInset, bandHeight);
        _bandText.transform.localPosition = LogicalFrame.ToWorld(Left + BandInset + BandTextLeft, bandTop + bandHeight / 2f);
    }

    private void Fill(RunManager run, ItemInstance it)
    {
        _shown = it;
        _shownStar = it.Star;
        var r = run.Data.Rules;
        bool evo = it.Star >= r.Star.EvolveAt;
        _type = _palette.ItemType(it.Def.Type);
        _slotTint = Color.Lerp(_slotColor, _type, _slotTypeMix);
        _name.text = it.Name;
        _nameWidth = _name.GetPreferredValues(it.Name).x * LogicalFrame.PixelsPerUnit;
        _desc.text = BuffedTagWords(evo && it.Evo != null ? it.Evo.Desc : it.Def.Desc, it.Def.Passive);
        _desc.ForceMeshUpdate();
        FillTags(it.Def.Tags);
        FillChips(run, it);
        _head = HeadHeight();
        for (int i = 0; i < _stars.Length; i++) _stars[i].enabled = i < it.Star;
        FillBand(r, it);
        // A new item may change the card's height: lay it out again.
        _top = -1f;
    }

    // A pill a tag, lowest bit first (ItemTags order: the first is the type), in the tag's colour with its name on it.
    private void FillTags(ItemTags tags)
    {
        if (_pillWidth == null)
        {
            _pillWidth = new float[_tagPills.Length];
            _pillColor = new Color[_tagPills.Length];
            _pillTextColor = new Color[_tagPills.Length];
        }
        int n = 0;
        _tagsWidth = 0f;
        for (int bits = (int)tags; bits != 0 && n < _tagPills.Length; bits &= bits - 1)
        {
            var tag = (ItemTags)(bits & -bits);
            string name = tag.ToString();
            var c = _palette.ItemType(tag);
            _pillColor[n] = c;
            _pillTextColor[n] = MimicPalette.Luminance(c) > MimicPalette.DarkTextAbove ? _tagTextDark : _tagTextLight;
            _tagTexts[n].text = name;
            _pillWidth[n] = _tagTexts[n].GetPreferredValues(name).x * LogicalFrame.PixelsPerUnit + 2f * PillPadX;
            _tagsWidth += (n > 0 ? PillGap : 0f) + _pillWidth[n];
            n++;
        }
        _tagCount = n;
        for (int i = 0; i < _tagPills.Length; i++)
        {
            _tagPills[i].enabled = i < n;
            _tagTexts[i].enabled = i < n;
        }
    }

    // The description's top, under the last chip row.
    private float DescY => DescTop + (_chipRows - 1) * ChipRowStep;

    // The top part: as tall as the slot needs, or as the description's lines need, whichever is taller; taller still
    // when a description line would run under the tag pills (at its bottom right), which then go under the description.
    private float HeadHeight()
    {
        var info = _desc.textInfo;
        int lines = Mathf.Max(1, info.lineCount);
        float descY = DescY;
        float head = Mathf.Max(HeadMin, descY + lines * DescLine + DescPad);
        if (_tagCount == 0) return head;
        float pillTop = head - PillBottom - PillHeight;
        // The pills' left end, from the description's left edge.
        float pillsLeft = Width - Pad - _tagsWidth - TextLeft;
        for (int i = 0; i < info.lineCount; i++)
        {
            if (descY + (i + 1) * DescLine <= pillTop) continue;
            if (info.lineInfo[i].lineExtents.max.x * LogicalFrame.PixelsPerUnit <= pillsLeft - PillGap) continue;
            return descY + lines * DescLine + PillUnderDesc + PillHeight + PillBottom;
        }
        return head;
    }

    // Left to right, the row's right end on the card's right padding.
    private void PlaceTags()
    {
        float x = Left + Width - Pad - _tagsWidth, y = _top + _head - PillBottom - PillHeight;
        for (int i = 0; i < _tagCount; i++)
        {
            float w = _pillWidth[i];
            SpriteFit.ContentRect(_tagPills[i], x, y, w, PillHeight);
            _tagTexts[i].transform.localPosition = LogicalFrame.ToWorld(x + w / 2f, y + PillHeight / 2f);
            x += w + PillGap;
        }
    }

    // demo R.statLine as icons: what one action does, how often, the armor it adds, and the spit. A number a buff from
    // the neighbours (_dmgMul, _spdMul) changes is the one it gives, as the hits and the stats bar count it, in the gain
    // colour, the buff after it, smaller, in brackets (the user's calls, 2026-11-13: a "Buff +15% Damage" line on the
    // band read as the item's description; the number without the buff and "+15%" made the player work it out):
    // "16 (+15%)", and the cooldown with how much shorter it makes it, "1.9s (-15%)" for +18% speed. Last, for an item
    // that hits, the crit chance of its hits (the user's call, 2026-12-14).
    private void FillChips(RunManager run, ItemInstance it)
    {
        var r = run.Data.Rules;
        var items = run.Combat.Items;
        string gain = "<color=#" + ColorUtility.ToHtmlStringRGBA(_gainColor) + ">";
        int n = 0;
        var a = it.Act;
        bool hits = false;
        if (a.IsActive)
        {
            float dmg = a.HitsFoes ? items.OwnDamage(it, _dmgMul) : 0f;
            hits = dmg > 0f;
            if (hits)
            {
                // The item's own damage with its buff.
                int pct = JsMath.Round((_dmgMul - 1f) * 100f);
                _sb.Clear();
                if (pct > 0) Buffed(JsMath.Round(dmg).ToString(CultureInfo.InvariantCulture), '+', pct, gain);
                else _sb.Append(JsMath.Round(dmg));
                SetChip(n++, _attackIcon, _sb.ToString());
            }
            float amount = a.HitsFoes ? 0f : it.Def.At(ItemStat.Amount, it.Star, r);
            if (amount > 0f) SetChip(n++, a.Type == ActType.Heal ? _healIcon : _shieldIcon, JsMath.Round(amount).ToString(CultureInfo.InvariantCulture));
            string cd = items.ItemCooldown(it, _spdMul).ToString("0.#", CultureInfo.InvariantCulture) + "s";
            int faster = JsMath.Round((1f - 1f / _spdMul) * 100f);
            _sb.Clear();
            if (faster > 0) Buffed(cd, '-', faster, gain);
            else _sb.Append(cd);
            SetChip(n++, _cooldownIcon, _sb.ToString());
        }
        // As Bag.Armor counts it.
        float armor = it.Def.At(ItemStat.Armor, it.Star, r);
        if (armor > 0f) SetChip(n++, _armorIcon, armor.ToString("0.#", CultureInfo.InvariantCulture));
        // As RunManager.PayResources pays it after each wave.
        int coins = JsMath.Round(it.Def.At(ItemStat.Coins, it.Star, r));
        if (coins > 0) SetChip(n++, _coinIcon, "+" + coins.ToString(CultureInfo.InvariantCulture));
        // RunManager.CritChance, as DamageSystem.Hit rolls it on every item hit (Lucky Hits), plus a Lucky Clover's next to
        // it: 0% too.
        if (hits) SetChip(n++, _critIcon, ((run.CritChance + it.CritAdd) * 100f).ToString("0.#", CultureInfo.InvariantCulture) + "%");
        for (int i = n; i < _chipIcons.Length; i++)
        {
            _chipIcons[i].enabled = false;
            _chipValues[i].enabled = false;
        }
        _chipRows = ChipRows(false);
    }

    // A buffed number on _sb: "16 (+15%)", all in the gain colour, the bracket BuffNoteSize of the number's size.
    private void Buffed(string value, char sign, int pct, string gain)
    {
        _sb.Append(gain).Append(value).Append(" <size=").Append(BuffNoteSize).Append("%>(").Append(sign).Append(pct)
            .Append("%)</size></color>");
    }

    private void SetChip(int i, Sprite icon, string value)
    {
        if (i >= _chipIcons.Length) return;
        _chipIcons[i].enabled = true;
        _chipIcons[i].sprite = icon;
        _chipValues[i].enabled = true;
        _chipValues[i].text = value;
    }

    // What a passive gives its neighbours: a buff ("Adjacent +27% Damage", "Adjacent +10% Crit", the Golden Seed's
    // "Adjacent +2% Damage a wave"), or a core's status ("Adjacent hits Burn"). The buff an item gets from its own is on
    // its chips (FillChips).
    private void FillBand(Rules r, ItemInstance it)
    {
        _sb.Clear();
        _bandLines = 0;
        var pv = it.Def.Passive;
        if (pv.IsPassive)
        {
            _sb.Append("Adjacent ");
            if (!pv.ToAll)
                for (int bits = (int)pv.ToTag; bits != 0; bits &= bits - 1)
                {
                    var tag = (ItemTags)(bits & -bits);
                    _sb.Append(TagColorOpen(tag)).Append(tag.ToString()).Append("</color> ");
                }
            string gain = "<color=#" + ColorUtility.ToHtmlStringRGBA(_gainColor) + ">";
            if (pv.Val > 0f)
            {
                _sb.Append(gain).Append("+").Append(JsMath.Round(it.Def.At(ItemStat.Buff, it.Star, r) * 100f)).Append("%</color> ")
                    .Append(StatName(pv.Stat));
                if (pv.PerWave) _sb.Append(" a wave");
            }
            else if (pv.Infuse.Any) _sb.Append("hits ").Append(gain).Append(StatusName(pv.Infuse)).Append("</color>");
            _bandLines++;
        }
        _bandText.text = _sb.ToString();
    }

    private static string StatName(StatKind stat)
    {
        switch (stat)
        {
            case StatKind.Spd: return "Speed";
            case StatKind.Crit: return "Crit";
            case StatKind.CritDmg: return "Crit Damage";
            default: return "Damage";
        }
    }

    // A core's status by its type's word (OnHitDef).
    private static string StatusName(OnHitDef o)
    {
        if (o.BurnDur > 0) return "Burn";
        if (o.SlowDur > 0) return "Chill";
        if (o.Shock > 0) return "Shock";
        if (o.PoisonDur > 0) return "Poison";
        if (o.Stun > 0) return "Daze";
        return "Crack";
    }

    // A buff item's text names the tags it buffs (PassiveDef.ToTag) in their own colour, the colour of their pill and of
    // those items' blocks: "Melee items next to it hit harder." with Melee in the Melee blue (the user's call, 2026-11-11).
    // Whole words, any case; an item that buffs every item (ToAll) names no tag.
    private string BuffedTagWords(string text, PassiveDef pv)
    {
        if (string.IsNullOrEmpty(text) || !pv.IsPassive || pv.ToAll) return text;
        for (int bits = (int)pv.ToTag; bits != 0; bits &= bits - 1)
        {
            var tag = (ItemTags)(bits & -bits);
            text = ColorWord(text, tag.ToString(), TagColorOpen(tag));
        }
        return text;
    }

    private string TagColorOpen(ItemTags tag) => "<color=#" + ColorUtility.ToHtmlStringRGBA(TagWordColor(tag)) + ">";

    // A tag named in the text (description, band) sits on the dark card, not on its pill: its colour brightened, hue and
    // saturation kept, just far enough to reach _tagWordMinLuminance; one still too dark at full brightness gives up
    // only the saturation it must (the user's calls, 2026-11-11: Melee's blue read badly there, and mixed toward white
    // it looked washed out). A tag already that light keeps its own colour.
    private Color TagWordColor(ItemTags tag)
    {
        var c = _palette.ItemType(tag);
        float min = _tagWordMinLuminance;
        if (Luminance(c) >= min) return c;
        Color.RGBToHSV(c, out float h, out float s, out float v);
        if (Luminance(Color.HSVToRGB(h, s, 1f)) >= min)
        {
            // The lowest brightness that is light enough.
            float lo = v, hi = 1f;
            for (int i = 0; i < 12; i++)
            {
                float t = (lo + hi) / 2f;
                if (Luminance(Color.HSVToRGB(h, s, t)) < min) lo = t;
                else hi = t;
            }
            v = hi;
        }
        else
        {
            // Full brightness, the highest saturation that is light enough.
            float lo = 0f, hi = s;
            for (int i = 0; i < 12; i++)
            {
                float t = (lo + hi) / 2f;
                if (Luminance(Color.HSVToRGB(h, t, 1f)) < min) hi = t;
                else lo = t;
            }
            s = lo;
            v = 1f;
        }
        var lifted = Color.HSVToRGB(h, s, v);
        lifted.a = c.a;
        return lifted;
    }

    private static float Luminance(Color c) => MimicPalette.Luminance(c);

    private static string ColorWord(string text, string word, string open)
    {
        int i = text.IndexOf(word, System.StringComparison.OrdinalIgnoreCase);
        if (i < 0) return text;
        var sb = new StringBuilder(text.Length + 32);
        int from = 0;
        for (; i >= 0; i = text.IndexOf(word, i + word.Length, System.StringComparison.OrdinalIgnoreCase))
        {
            int end = i + word.Length;
            if ((i > 0 && char.IsLetter(text[i - 1])) || (end < text.Length && char.IsLetter(text[end]))) continue;
            sb.Append(text, from, i - from).Append(open).Append(text, i, word.Length).Append("</color>");
            from = end;
        }
        sb.Append(text, from, text.Length - from);
        return sb.ToString();
    }

    private void PlaceStars()
    {
        float s = StarRadius / StarSpriteRadius;
        for (int i = 0; i < _stars.Length; i++)
        {
            _stars[i].transform.localPosition = LogicalFrame.ToWorld(Left + TextLeft + _nameWidth + StarGap + i * StarStep, _top + NameY - 1f);
            _stars[i].transform.localScale = new Vector3(s, s, 1f);
        }
    }

    private void PlaceChips() => ChipRows(true);

    // Left to right after the name's column: icon, number, gap; a chip that would run past the card's right padding
    // starts the next row, ChipRowStep lower. Returns the rows; place: put them there, under the card's top (_top).
    private int ChipRows(bool place)
    {
        float x = Left + TextLeft, right = Left + Width - Pad, k = ChipIcon / IconSpriteSize;
        int rows = 1;
        bool first = true;
        for (int i = 0; i < _chipIcons.Length; i++)
        {
            if (!_chipIcons[i].enabled) continue;
            float value = _chipValues[i].GetPreferredValues(_chipValues[i].text).x * LogicalFrame.PixelsPerUnit;
            if (!first && x + ChipIcon + ChipIconGap + value > right)
            {
                x = Left + TextLeft;
                rows++;
            }
            first = false;
            if (place)
            {
                float y = _top + ChipsY + (rows - 1) * ChipRowStep;
                _chipIcons[i].transform.localPosition = LogicalFrame.ToWorld(x + ChipIcon / 2f, y);
                _chipIcons[i].transform.localScale = new Vector3(k, k, 1f);
                _chipValues[i].transform.localPosition = LogicalFrame.ToWorld(x + ChipIcon + ChipIconGap, y);
            }
            x += ChipIcon + ChipIconGap + value + ChipGap;
        }
        return rows;
    }
}
