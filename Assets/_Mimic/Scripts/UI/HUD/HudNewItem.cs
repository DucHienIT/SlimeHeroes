using System.Globalization;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A new chapter's gift (RunManager.ChapterGift, shown by RunManager.ShowChapterGift; the user's call, 2026-11-19). Since
// 2026-12-17 (the user's call: "sửa lại UX cho popup này, để không giống game cũ") a basic popup the player answers, not
// a screen that closes itself: the title band "New item!", the item big on its jelly slot with its tag pills on the
// slot's foot, its name, what it does, its numbers now as dark pills, its top evolution locked in a dark well, and the
// lime "Take it!" under them. The popup plays in (no tap skips it: the button only takes a press once it is in); the
// press sends the picture flying down into its place (ItemFlight from Icon's centre and box: keep ItemFlight.ShowcaseX /
// ShowcaseY / ShowcaseBox in step) while the rest fades out.
// Everything runs on screen time (SetUpdate(true)): the run, and Time.timeScale with it, stands still under it.
public class HudNewItem : MonoBehaviour
{
    [Header("Rig")]
    [SerializeField] private GameObject _root;
    [SerializeField] private CanvasGroup _group;
    // Full screen and a raycast target: no click gets past it while it is up.
    [SerializeField] private CanvasGroup _dim;
    [SerializeField] private CanvasGroup _panel;
    [SerializeField] private TMP_Text _titleText;
    // The soft light behind the slot, breathing once it is in.
    [SerializeField] private CanvasGroup _glow;
    [SerializeField] private Image _icon;
    // One pill a tag, in ItemTags order (the first is the type); an item with more tags shows the first ones.
    [SerializeField] private Image[] _tagPills;
    [SerializeField] private TMP_Text[] _tagTexts;
    [SerializeField] private CanvasGroup _name;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private CanvasGroup _about;
    [SerializeField] private TMP_Text _desc;
    // Its numbers now, left to right on dark pills (a layout row lays them out): what one action does (or its armor,
    // or its coins a wave), then how often.
    [SerializeField] private GameObject[] _chips;
    [SerializeField] private Image[] _chipIcons;
    [SerializeField] private TMP_Text[] _chipValues;
    [SerializeField] private CanvasGroup _evo;
    [SerializeField] private Image _evoIcon;
    [SerializeField] private TMP_Text _evoName;
    [SerializeField] private TMP_Text _evoDesc;
    [SerializeField] private Button _take;
    [SerializeField] private CanvasGroup _takeGroup;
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

    [Header("Sound (sfx_<name>)")]
    [SerializeField] private string _openSfx = "reward_appear";
    [SerializeField] private string _itemSfx = "card_revealed";
    [SerializeField] private string _takeSfx = "place";

    [Header("1 - open: the dim, the popup pops in")]
    [SerializeField] private float _dimIn = 0.2f;
    [SerializeField] private float _panelTime = 0.3f;
    [SerializeField] private float _panelFromScale = 0.85f;

    [Header("2 - the item drops onto its slot and floats")]
    [SerializeField] private float _itemAt = 0.15f;
    [SerializeField] private float _itemTime = 0.45f;
    [SerializeField] private float _itemFromScale = 0.4f;
    [SerializeField] private float _itemDrop = 60f;
    [SerializeField] private float _glowTime = 0.5f;
    [SerializeField] private float _glowBreathe = 1.4f;
    [SerializeField] private float _glowBreatheScale = 1.06f;
    // Up and down by this much, a full float this long.
    [SerializeField] private float _float = 6f;
    [SerializeField] private float _floatTime = 1.6f;

    [Header("3 - name and tags, what it does, its evolution")]
    [SerializeField] private float _nameAfter = 0.05f;
    [SerializeField] private float _rowTime = 0.3f;
    [SerializeField] private float _rowRise = 20f;
    [SerializeField] private float _rowStep = 0.15f;
    [SerializeField] private float _tagStep = 0.08f;
    [SerializeField] private float _tagTime = 0.25f;

    [Header("4 - the button")]
    [SerializeField] private float _takeAfter = 0.1f;
    [SerializeField] private float _takeTime = 0.3f;
    [SerializeField] private float _takeFromScale = 0.6f;
    [SerializeField] private float _fadeOut = 0.25f;

    private MimicGameManager _game;
    private ItemInstance _shown;
    private bool _closing;
    private Sequence _sequence;
    private Tween _glowTween, _floatTween, _fadeTween;
    private Vector2 _iconRest, _nameRest, _aboutRest, _evoRest;

    // Up, or fading out once closed.
    public bool Active => _shown != null;

    private void Awake()
    {
        _iconRest = _icon.rectTransform.anchoredPosition;
        _nameRest = Rect(_name).anchoredPosition;
        _aboutRest = Rect(_about).anchoredPosition;
        _evoRest = Rect(_evo).anchoredPosition;
        _take.onClick.AddListener(Take);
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
        float t = Item(s);
        t = Rows(s, t, top != null);
        Button(s, t);
        _sequence = s;
    }

    private void Fill(string title, ItemInstance it, Sprite icon, Sprite topIcon, EvoDef top, RunManager run)
    {
        _group.alpha = 1f;
        _group.blocksRaycasts = true;
        _dim.alpha = 0f;
        _panel.alpha = 0f;
        _panel.transform.localScale = Vector3.one * _panelFromScale;
        _titleText.text = title;
        _glow.alpha = 0f;
        _icon.sprite = icon;
        _icon.enabled = true;
        _icon.rectTransform.anchoredPosition = _iconRest + new Vector2(0f, _itemDrop);
        _icon.transform.localScale = Vector3.one * _itemFromScale;
        _icon.color = Clear(_icon.color, 0f);
        _nameText.text = it.Def.Name;
        Prime(_name, _nameRest);
        FillTags(it.Def.Tags);
        _desc.text = it.Def.Desc;
        FillChips(it, run);
        Prime(_about, _aboutRest);
        _evo.gameObject.SetActive(top != null);
        Prime(_evo, _evoRest);
        _evoIcon.sprite = topIcon;
        _evoName.text = top != null ? top.Name : "";
        _evoDesc.text = top != null ? top.Desc : "";
        _takeGroup.alpha = 0f;
        _takeGroup.interactable = false;
        _take.transform.localScale = Vector3.one * _takeFromScale;
    }

    // ---- 1: the dim comes over the run, the popup pops in
    private void Open(Sequence s)
    {
        s.InsertCallback(0f, () => Sfx(_openSfx));
        s.Insert(0f, _dim.DOFade(1f, _dimIn));
        s.Insert(0f, _panel.DOFade(1f, _panelTime * 0.5f));
        s.Insert(0f, _panel.transform.DOScale(1f, _panelTime).SetEase(Ease.OutBack));
    }

    // ---- 2: the item drops onto its slot out of small, the light swells behind it; then it floats and the light
    // breathes
    private float Item(Sequence s)
    {
        float t = _itemAt;
        s.InsertCallback(t, () => Sfx(_itemSfx));
        s.Insert(t, _icon.DOFade(1f, _itemTime * 0.4f));
        s.Insert(t, _icon.rectTransform.DOAnchorPos(_iconRest, _itemTime).SetEase(Ease.OutBack));
        s.Insert(t, _icon.transform.DOScale(1f, _itemTime).SetEase(Ease.OutBack));
        s.Insert(t, _glow.DOFade(1f, _glowTime));
        s.InsertCallback(t + _itemTime, Float);
        s.InsertCallback(t + _glowTime, Breathe);
        return t + _itemTime;
    }

    // ---- 3: the name rises and the tag pills pop on the slot's foot; then what it does and its numbers; then its
    // top evolution, locked
    private float Rows(Sequence s, float t, bool evo)
    {
        t += _nameAfter;
        Rise(s, _name, _nameRest, t);
        float at = t + _rowTime * 0.5f;
        for (int i = 0; i < _tagPills.Length; i++)
        {
            if (!_tagPills[i].gameObject.activeSelf) continue;
            s.Insert(at, _tagPills[i].transform.DOScale(1f, _tagTime).SetEase(Ease.OutBack, 2f));
            at += _tagStep;
        }
        t += _rowStep;
        Rise(s, _about, _aboutRest, t);
        if (!evo) return Mathf.Max(t + _rowTime, at);
        t += _rowStep;
        Rise(s, _evo, _evoRest, t);
        return Mathf.Max(t + _rowTime, at);
    }

    // ---- 4: "Take it!" pops in, and only then takes a press
    private void Button(Sequence s, float t)
    {
        t += _takeAfter;
        s.Insert(t, _takeGroup.DOFade(1f, _takeTime * 0.5f));
        s.Insert(t, _take.transform.DOScale(1f, _takeTime).SetEase(Ease.OutBack));
        s.InsertCallback(t + _takeTime * 0.5f, () => _takeGroup.interactable = true);
    }

    private void Rise(Sequence s, CanvasGroup g, Vector2 rest, float at)
    {
        s.Insert(at, g.DOFade(1f, _rowTime));
        s.Insert(at, Rect(g).DOAnchorPos(rest, _rowTime).SetEase(Ease.OutCubic));
    }

    private void Prime(CanvasGroup g, Vector2 rest)
    {
        g.alpha = 0f;
        Rect(g).anchoredPosition = rest - new Vector2(0f, _rowRise);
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
        for (int i = n; i < _chips.Length; i++) _chips[i].SetActive(false);
    }

    private void SetChip(int i, Sprite icon, string value)
    {
        if (i >= _chips.Length) return;
        _chips[i].SetActive(true);
        _chipIcons[i].sprite = icon;
        _chipValues[i].text = value;
    }

    private static string Num(float v) => JsMath.Round(v).ToString(CultureInfo.InvariantCulture);

    // A pill a tag, lowest bit first, in the tag's colour with its name on it, the row centred on the slot's foot.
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

    // "Take it!": the picture flies down into its place (ItemFlight), the rest fades out over the run going on.
    private void Take()
    {
        if (_shown == null || _closing || !_takeGroup.interactable) return;
        _closing = true;
        Sfx(_takeSfx);
        _sequence?.Kill();
        _sequence = null;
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
        if (_glow != null) _glow.transform.localScale = Vector3.one;
    }
}
