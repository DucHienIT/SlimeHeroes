using System.Collections.Generic;
using System.Globalization;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A new chapter's gift (RunManager.ChapterGift, shown by RunManager.ShowChapterGift; the user's call, 2026-11-19, from a
// reference video's "New Gear!" screen). Its own screen, not the top star's showcase (the user's call, 2026-11-20: the
// two looked the same): a calm introduction, not a burst. A cool glow, no rays, no flash, no ring, no sparks, no stars;
// the item rises in and floats, the title pops up, its name and tags come up, then a panel rises with what it is: on
// the left its shape on a few belly cells (the cells a booster gives its buff to lit), on the right what it does and its
// numbers now, and under them its top evolution, locked ("UNLOCK AT 5 STARS"). It stays _readHold to be read, then
// closes itself as the showcase does (no tap skips it): the picture flies down into its place (ItemFlight from Icon's
// centre and box: keep ItemFlight.ShowcaseX / ShowcaseY / ShowcaseBox in step), the rest fades out.
// Everything runs on screen time (SetUpdate(true)): the run, and Time.timeScale with it, stands still under it.
public class HudNewItem : MonoBehaviour
{
    [Header("Rig")]
    [SerializeField] private GameObject _root;
    [SerializeField] private CanvasGroup _group;
    // Full screen and a raycast target: no click gets past it while it is up.
    [SerializeField] private CanvasGroup _dim;
    [SerializeField] private CanvasGroup _glow;
    [SerializeField] private CanvasGroup _glowCore;
    [SerializeField] private Image _icon;
    [SerializeField] private CanvasGroup _title;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private CanvasGroup _name;
    [SerializeField] private TMP_Text _nameText;
    // One pill a tag, in ItemTags order (the first is the type); an item with more tags shows the first ones.
    [SerializeField] private Image[] _tagPills;
    [SerializeField] private TMP_Text[] _tagTexts;
    [SerializeField] private CanvasGroup _panel;
    // The shape box: the item's cells and one cell all round, as big as Grid's rect holds them, centred in it.
    [SerializeField] private RectTransform _grid;
    // Enough for the widest shape and its ring (5 x 4); the rest hide.
    [SerializeField] private Image[] _cells;
    [SerializeField] private ItemArt _art;
    [SerializeField] private CanvasGroup _artGroup;
    [SerializeField] private TMP_Text _desc;
    // Its numbers now, left to right: what one action does (or its armor, or its coins a wave), then how often.
    [SerializeField] private Image[] _chipIcons;
    [SerializeField] private TMP_Text[] _chipValues;
    [SerializeField] private CanvasGroup _evo;
    [SerializeField] private Image _evoIcon;
    [SerializeField] private TMP_Text _evoName;
    [SerializeField] private TMP_Text _evoDesc;
    [SerializeField] private UiArt _uiArt;
    [SerializeField] private MimicPalette _palette;

    [Header("Chip icons")]
    [SerializeField] private Sprite _attackIcon;
    [SerializeField] private Sprite _healIcon;
    [SerializeField] private Sprite _shieldIcon;
    [SerializeField] private Sprite _cooldownIcon;
    [SerializeField] private Sprite _armorIcon;
    [SerializeField] private Sprite _coinIcon;

    [Header("Look")]
    // A tag's name on a dark pill, and on a light one (MimicPalette.DarkTextAbove).
    [SerializeField] private Color _tagTextLight;
    [SerializeField] private Color _tagTextDark;
    [SerializeField] private float _pillPadX = 16f;
    [SerializeField] private float _pillGap = 10f;
    // A belly cell round the item, and one a booster gives its buff to.
    [SerializeField] private Color _cellPlain;
    [SerializeField] private Color _cellLit;
    [SerializeField] private float _cellGap = 4f;
    [SerializeField] private float _chipIconGap = 6f;
    [SerializeField] private float _chipGap = 26f;

    [Header("Sound (sfx_<name>)")]
    [SerializeField] private string _openSfx = "reward_appear";
    [SerializeField] private string _panelSfx = "card_revealed";
    [SerializeField] private string _placeSfx = "place";

    [Header("1 - open: the dim, the glow, the item rises in and floats")]
    [SerializeField] private float _dimIn = 0.2f;
    [SerializeField] private float _glowIn = 0.6f;
    [SerializeField] private float _glowFromScale = 0.6f;
    [SerializeField] private float _glowBreathe = 1.4f;
    [SerializeField] private float _glowBreatheScale = 1.06f;
    [SerializeField] private float _iconTime = 0.55f;
    [SerializeField] private float _iconRise = 80f;
    [SerializeField] private float _iconFromScale = 0.5f;
    // Up and down by this much, a full float this long.
    [SerializeField] private float _float = 8f;
    [SerializeField] private float _floatTime = 1.6f;

    [Header("2 - the title pops up")]
    [SerializeField] private float _titleAt = 0.2f;
    [SerializeField] private float _titleTime = 0.35f;
    [SerializeField] private float _titleFromScale = 0.6f;

    [Header("3 - name, tags")]
    [SerializeField] private float _nameAt = 0.55f;
    [SerializeField] private float _nameTime = 0.3f;
    [SerializeField] private float _nameRise = 24f;
    [SerializeField] private float _tagStep = 0.08f;
    [SerializeField] private float _tagTime = 0.25f;

    [Header("4 - the panel: the cells, the item on them, the locked evolution")]
    [SerializeField] private float _panelAfter = 0.1f;
    [SerializeField] private float _panelTime = 0.35f;
    [SerializeField] private float _panelRise = 50f;
    [SerializeField] private float _cellStep = 0.025f;
    [SerializeField] private float _cellTime = 0.18f;
    [SerializeField] private float _artAfter = 0.1f;
    [SerializeField] private float _artTime = 0.2f;
    [SerializeField] private float _artFromScale = 1.5f;
    [SerializeField] private float _evoAfter = 0.15f;
    [SerializeField] private float _evoTime = 0.3f;
    [SerializeField] private float _evoRise = 30f;

    [Header("5 - it closes itself")]
    // Once it has played it stays this long, to be read, then the item flies down.
    [SerializeField] private float _readHold = 2.5f;
    [SerializeField] private float _fadeOut = 0.25f;

    private readonly List<Cell> _shape = new List<Cell>(8);
    private MimicGameManager _game;
    private ItemInstance _shown;
    private bool _closing;
    private int _cellCount;
    private Sequence _sequence;
    private Tween _glowTween, _floatTween, _fadeTween;
    private Vector2 _iconRest, _nameRest, _panelRest, _evoRest;

    // Up, or fading out once closed.
    public bool Active => _shown != null;

    private void Awake()
    {
        _iconRest = _icon.rectTransform.anchoredPosition;
        _nameRest = Rect(_name).anchoredPosition;
        _panelRest = Rect(_panel).anchoredPosition;
        _evoRest = Rect(_evo).anchoredPosition;
        _root.SetActive(false);
    }

    public void Bind(MimicGameManager game) => _game = game;

    // Closed under it some other way (the run was left from the pause): gone at once.
    public void Tick(RunManager run)
    {
        if (_shown != null && !_closing && (run == null || run.Showcase != _shown)) Hide();
    }

    // top: its top evolution, shown locked; none, no evolution row.
    // topIcon: the top evolution's own picture (the item's when it has none).
    public void Show(string title, ItemInstance it, Sprite icon, Sprite topIcon, EvoDef top, RunManager run)
    {
        KillTweens();
        _shown = it;
        _closing = false;
        _root.SetActive(true);
        Fill(title, it, icon, topIcon, top, run);

        var s = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        Open(s);
        float t = Title(s);
        t = NameAndTags(s, t);
        Panel(s, t, top != null);
        s.AppendInterval(_readHold);
        s.OnComplete(Finished);
        _sequence = s;
    }

    private void Fill(string title, ItemInstance it, Sprite icon, Sprite topIcon, EvoDef top, RunManager run)
    {
        _group.alpha = 1f;
        _group.blocksRaycasts = true;
        _dim.alpha = 0f;
        Prime(_glow, _glowFromScale);
        Prime(_glowCore, _glowFromScale);
        _icon.sprite = icon;
        _icon.enabled = true;
        _icon.rectTransform.anchoredPosition = _iconRest - new Vector2(0f, _iconRise);
        _icon.transform.localScale = Vector3.one * _iconFromScale;
        _icon.color = Clear(_icon.color, 0f);
        _titleText.text = title;
        Prime(_title, _titleFromScale);
        _nameText.text = it.Def.Name;
        _name.alpha = 0f;
        Rect(_name).anchoredPosition = _nameRest - new Vector2(0f, _nameRise);
        FillTags(it.Def.Tags);
        _panel.alpha = 0f;
        Rect(_panel).anchoredPosition = _panelRest - new Vector2(0f, _panelRise);
        FillGrid(it.Def);
        _desc.text = it.Def.Desc;
        FillChips(it, run);
        _evo.gameObject.SetActive(top != null);
        _evo.alpha = 0f;
        Rect(_evo).anchoredPosition = _evoRest - new Vector2(0f, _evoRise);
        _evoIcon.sprite = topIcon;
        _evoName.text = top != null ? top.Name : "";
        _evoDesc.text = top != null ? top.Desc : "";
    }

    // ---- 1: the dim comes over the run, the glow swells in, the item rises into the light and floats there
    private void Open(Sequence s)
    {
        s.InsertCallback(0f, () => Sfx(_openSfx));
        s.Insert(0f, _dim.DOFade(1f, _dimIn));
        s.Insert(0f, _glow.DOFade(1f, _glowIn * 0.6f));
        s.Insert(0f, _glow.transform.DOScale(1f, _glowIn).SetEase(Ease.OutCubic));
        s.Insert(0f, _glowCore.DOFade(1f, _glowIn * 0.6f));
        s.Insert(0f, _glowCore.transform.DOScale(1f, _glowIn).SetEase(Ease.OutCubic));
        s.InsertCallback(_glowIn, Breathe);
        s.Insert(0f, _icon.DOFade(1f, _iconTime * 0.5f));
        s.Insert(0f, _icon.rectTransform.DOAnchorPos(_iconRest, _iconTime).SetEase(Ease.OutBack));
        s.Insert(0f, _icon.transform.DOScale(1f, _iconTime).SetEase(Ease.OutBack));
        s.InsertCallback(_iconTime, Float);
    }

    // ---- 2: the title pops up out of small
    private float Title(Sequence s)
    {
        float t = _titleAt;
        s.Insert(t, _title.DOFade(1f, _titleTime * 0.5f));
        s.Insert(t, _title.transform.DOScale(1f, _titleTime).SetEase(Ease.OutBack, 2f));
        return t + _titleTime;
    }

    // ---- 3: the name comes up, the tags pop one by one
    private float NameAndTags(Sequence s, float t)
    {
        t = Mathf.Max(t, _nameAt);
        s.Insert(t, _name.DOFade(1f, _nameTime));
        s.Insert(t, Rect(_name).DOAnchorPos(_nameRest, _nameTime).SetEase(Ease.OutCubic));
        float at = t + _nameTime * 0.5f;
        for (int i = 0; i < _tagPills.Length; i++)
        {
            if (!_tagPills[i].gameObject.activeSelf) continue;
            s.Insert(at, _tagPills[i].transform.DOScale(1f, _tagTime).SetEase(Ease.OutBack, 2f));
            at += _tagStep;
        }
        return Mathf.Max(t + _nameTime, at);
    }

    // ---- 4: the panel rises; its cells pop in, the item drops onto them; then its top evolution comes up, locked
    private float Panel(Sequence s, float t, bool evo)
    {
        t += _panelAfter;
        s.InsertCallback(t, () => Sfx(_panelSfx));
        s.Insert(t, _panel.DOFade(1f, _panelTime));
        s.Insert(t, Rect(_panel).DOAnchorPos(_panelRest, _panelTime).SetEase(Ease.OutCubic));
        float at = t + _panelTime * 0.5f;
        for (int i = 0; i < _cellCount; i++)
            s.Insert(at + i * _cellStep, _cells[i].transform.DOScale(1f, _cellTime).SetEase(Ease.OutBack, 2f));
        at += _cellCount * _cellStep + _cellTime + _artAfter;
        s.Insert(at, _artGroup.DOFade(1f, _artTime * 0.5f));
        s.Insert(at, _art.transform.DOScale(1f, _artTime).SetEase(Ease.InQuad));
        at += _artTime;
        s.InsertCallback(at, () => Sfx(_placeSfx));
        if (!evo) return at;
        at += _evoAfter;
        s.Insert(at, _evo.DOFade(1f, _evoTime));
        s.Insert(at, Rect(_evo).DOAnchorPos(_evoRest, _evoTime).SetEase(Ease.OutCubic));
        return at + _evoTime;
    }

    // Its shape wide side up (as ItemArt draws it) on the belly's cells, with one cell all round; a booster's ring is lit
    // (the cells it gives its buff to). The cells are as big as the box holds them, centred in it.
    private void FillGrid(ItemDef def)
    {
        ShapeMath.Bounds(def.Shape, out int w, out int h);
        ShapeMath.Rotate(def.Shape, h > w ? 1 : 0, _shape);
        ShapeMath.Bounds(_shape, out w, out h);
        int cols = w + 2, rows = h + 2;
        var box = _grid.rect.size;
        float cell = Mathf.Min(box.x / cols, box.y / rows);
        float x0 = -cols * cell / 2f, y0 = rows * cell / 2f;
        bool lit = def.Passive.IsPassive;
        int n = 0;
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < cols; x++)
            {
                if (n >= _cells.Length) break;
                var c = _cells[n++];
                c.gameObject.SetActive(true);
                var rt = c.rectTransform;
                rt.anchoredPosition = new Vector2(x0 + (x + 0.5f) * cell, y0 - (y + 0.5f) * cell);
                rt.sizeDelta = Vector2.one * (cell - _cellGap);
                rt.localScale = Vector3.zero;
                c.color = lit && Touches(x - 1, y - 1) ? _cellLit : _cellPlain;
            }
        _cellCount = n;
        for (int i = n; i < _cells.Length; i++) _cells[i].gameObject.SetActive(false);

        var art = (RectTransform)_art.transform;
        art.sizeDelta = new Vector2(w * cell, h * cell);
        art.anchoredPosition = new Vector2(x0 + (1f + w / 2f) * cell, y0 - (1f + h / 2f) * cell);
        art.localScale = Vector3.one * _artFromScale;
        _artGroup.alpha = 0f;
        _art.Set(_uiArt, def, true);
    }

    // A cell next to the shape (shape coordinates), not under it.
    private bool Touches(int x, int y)
    {
        if (Has(x, y)) return false;
        return Has(x - 1, y) || Has(x + 1, y) || Has(x, y - 1) || Has(x, y + 1);
    }

    private bool Has(int x, int y)
    {
        for (int i = 0; i < _shape.Count; i++) if (_shape[i].X == x && _shape[i].Y == y) return true;
        return false;
    }

    // As its info card counts them (ItemInfoCard.FillChips), with no neighbours yet: what one action does, or the armor
    // it adds, or the coins it makes a wave; then how often it acts.
    private void FillChips(ItemInstance it, RunManager run)
    {
        var r = run.Data.Rules;
        var items = run.Combat.Items;
        var a = it.Act;
        int n = 0;
        if (a.IsActive)
        {
            float dmg = a.HitsFoes ? items.OwnDamage(it, 1f) : 0f;
            if (dmg > 0f) SetChip(n++, _attackIcon, Num(dmg));
            float amount = a.HitsFoes ? 0f : it.Def.At(ItemStat.Amount, it.Star, r);
            if (amount > 0f) SetChip(n++, a.Type == ActType.Heal ? _healIcon : _shieldIcon, Num(amount));
        }
        float armor = it.Def.At(ItemStat.Armor, it.Star, r);
        if (armor > 0f) SetChip(n++, _armorIcon, armor.ToString("0.#", CultureInfo.InvariantCulture));
        int coins = JsMath.Round(it.Def.At(ItemStat.Coins, it.Star, r));
        if (coins > 0) SetChip(n++, _coinIcon, "+" + coins.ToString(CultureInfo.InvariantCulture));
        if (a.IsActive) SetChip(n++, _cooldownIcon, items.ItemCooldown(it, 1f).ToString("0.#", CultureInfo.InvariantCulture) + "s");
        for (int i = n; i < _chipIcons.Length; i++)
        {
            _chipIcons[i].gameObject.SetActive(false);
            _chipValues[i].gameObject.SetActive(false);
        }
        // Left to right from the first chip's place: icon, number, gap.
        float x = _chipIcons[0].rectTransform.anchoredPosition.x - _chipIcons[0].rectTransform.sizeDelta.x / 2f;
        for (int i = 0; i < n && i < _chipIcons.Length; i++)
        {
            var icon = _chipIcons[i].rectTransform;
            float iw = icon.sizeDelta.x;
            icon.anchoredPosition = new Vector2(x + iw / 2f, icon.anchoredPosition.y);
            x += iw + _chipIconGap;
            var value = _chipValues[i].rectTransform;
            value.anchoredPosition = new Vector2(x, value.anchoredPosition.y);
            x += _chipValues[i].GetPreferredValues(_chipValues[i].text).x + _chipGap;
        }
    }

    private void SetChip(int i, Sprite icon, string value)
    {
        if (i >= _chipIcons.Length) return;
        _chipIcons[i].gameObject.SetActive(true);
        _chipIcons[i].sprite = icon;
        _chipValues[i].gameObject.SetActive(true);
        _chipValues[i].text = value;
    }

    private static string Num(float v) => JsMath.Round(v).ToString(CultureInfo.InvariantCulture);

    // A pill a tag, lowest bit first, in the tag's colour with its name on it, the row centred.
    private void FillTags(ItemTags tags)
    {
        int n = 0;
        float total = 0f;
        for (int bits = (int)tags; bits != 0 && n < _tagPills.Length; bits &= bits - 1)
        {
            var tag = (ItemTags)(bits & -bits);
            string name = tag.ToString();
            var c = _palette.ItemType(tag);
            _tagPills[n].color = c;
            _tagTexts[n].color = MimicPalette.Luminance(c) > MimicPalette.DarkTextAbove ? _tagTextDark : _tagTextLight;
            _tagTexts[n].text = name;
            float w = _tagTexts[n].GetPreferredValues(name).x + 2f * _pillPadX;
            var rt = _tagPills[n].rectTransform;
            rt.sizeDelta = new Vector2(w, rt.sizeDelta.y);
            total += (n > 0 ? _pillGap : 0f) + w;
            n++;
        }
        float x = -total / 2f;
        for (int i = 0; i < _tagPills.Length; i++)
        {
            var pill = _tagPills[i];
            pill.gameObject.SetActive(i < n);
            if (i >= n) continue;
            var rt = pill.rectTransform;
            rt.anchoredPosition = new Vector2(x + rt.sizeDelta.x / 2f, 0f);
            rt.localScale = Vector3.zero;
            x += rt.sizeDelta.x + _pillGap;
        }
    }

    // Played and read: it closes itself.
    private void Finished()
    {
        _sequence = null;
        Close();
    }

    private void Close()
    {
        if (_shown == null || _closing) return;
        _closing = true;
        // The item flies down from the icon's rest now, drawn where it lies (ItemFlight); the rest fades out over the run
        // going on.
        _floatTween?.Kill();
        _icon.enabled = false;
        _group.blocksRaycasts = false;
        if (_game != null) _game.CloseShowcase();
        _fadeTween = _group.DOFade(0f, _fadeOut).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject).OnComplete(Hide);
    }

    private void Hide()
    {
        KillTweens();
        _shown = null;
        _closing = false;
        _root.SetActive(false);
    }

    private void Breathe()
    {
        _glowTween?.Kill();
        _glowTween = _glow.transform.DOScale(_glowBreatheScale, _glowBreathe).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true).SetLink(gameObject);
    }

    // The float runs outside the sequence: a tween inside it would stop the moment it ends.
    private void Float()
    {
        _floatTween?.Kill();
        _floatTween = _icon.rectTransform.DOAnchorPosY(_iconRest.y + _float, _floatTime / 2f).SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);
    }

    private static void Sfx(string name)
    {
        if (!string.IsNullOrEmpty(name)) UiSfx.Play(name);
    }

    private static void Prime(CanvasGroup g, float scale)
    {
        g.alpha = 0f;
        g.transform.localScale = Vector3.one * scale;
    }

    private static Color Clear(Color c, float a)
    {
        c.a = a;
        return c;
    }

    private static RectTransform Rect(Component c) => (RectTransform)c.transform;

    private void OnDisable() => KillTweens();

    private void KillTweens()
    {
        _sequence?.Kill();
        _sequence = null;
        _glowTween?.Kill();
        _floatTween?.Kill();
        _fadeTween?.Kill();
        _glowTween = _floatTween = _fadeTween = null;
    }
}
