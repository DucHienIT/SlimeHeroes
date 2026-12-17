using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A rune's popup (the Rune page): its picture, name and tier, what it gives, what the next tier gives, and what can be
// done with it. A rune in the bag: FUSE (three of it make one of the next tier; the count shows how many there are) and
// EQUIP (into the slot of its kind, else a free one). A rune in a slot: REMOVE (back to the bag). Opened on a tap, on a
// rune just bought ("New Rune!"), and again on what a fuse made ("Fused!").
public class RuneDialog : UiDialog
{
    public enum Opening { Tap, Bought, Fused }

    [SerializeField] private TMP_Text _title;
    [SerializeField] private RuneIcon _icon;
    [SerializeField] private TMP_Text _tierText;
    [SerializeField] private TMP_Text _effect;
    [SerializeField] private TMP_Text _next;
    [SerializeField] private Button _fuse;
    [SerializeField] private Image _fuseBg;
    [SerializeField] private TMP_Text _fuseLabel;
    [SerializeField] private Button _act;
    [SerializeField] private Image _actBg;
    [SerializeField] private TMP_Text _actLabel;
    [Header("Look")]
    // FUSE is grey until there are enough to fuse (a tap then says how many it takes).
    [SerializeField] private Sprite _fuseSprite;
    [SerializeField] private Sprite _fuseOffSprite;
    [SerializeField] private Sprite _equipSprite;
    [SerializeField] private Sprite _removeSprite;
    // The icon pops in on a rune just bought or fused.
    [SerializeField] private float _popTime;

    private RuneDef _def;
    private int _tier;
    // The slot shown, or -1: a bag rune.
    private int _slot = -1;

    protected override void OnInit()
    {
        _fuse.onClick.AddListener(Fuse);
        _act.onClick.AddListener(Act);
    }

    // EQUIP for a bag rune, REMOVE for a slotted one (the guide's Rune lesson points at EQUIP); null while a slotted one
    // shows.
    public RectTransform EquipButton => _slot < 0 ? (RectTransform)_act.transform : null;

    public void ShowBag(RuneDef def, int tier, Opening opening)
    {
        _slot = -1;
        Fill(def, tier, opening);
    }

    public void ShowSlot(int slot)
    {
        if (!Ctx.Runes.Slotted(slot, out var def, out int tier)) return;
        _slot = slot;
        Fill(def, tier, Opening.Tap);
    }

    private void Fill(RuneDef def, int tier, Opening opening)
    {
        _def = def;
        _tier = tier;
        var runes = Ctx.Runes;
        bool top = tier >= RuneTableAsset.Tiers - 1;
        _title.text = opening == Opening.Bought ? "New Rune!" : opening == Opening.Fused ? "Fused!" : def.Name;
        _icon.Set(Ctx, def, tier);
        _tierText.text = opening == Opening.Tap ? RuneText.Tier(tier) : def.Name + "  " + RuneText.Tier(tier);
        _tierText.color = Ctx.Palette.RuneTier(tier);
        _effect.text = RuneText.Effect(def, tier);
        _next.text = top ? "Top tier" : RuneText.Tier(tier + 1) + ": " + RuneText.Effect(def, tier + 1);

        bool bag = _slot < 0;
        _fuse.gameObject.SetActive(bag && !top);
        if (bag && !top)
        {
            _fuseBg.sprite = runes.CanFuse(def.Id, tier) ? _fuseSprite : _fuseOffSprite;
            _fuseLabel.text = "Fuse " + Mathf.Min(runes.Count(def.Id, tier), runes.FuseCount) + "/" + runes.FuseCount;
        }
        _actBg.sprite = bag ? _equipSprite : _removeSprite;
        _actLabel.text = bag ? "Equip" : "Remove";
        Ctx.Dialogs.Open(this);
        if (opening != Opening.Tap) UiTween.Pop(_icon.transform, _popTime);
    }

    private void Fuse()
    {
        if (_def == null) return;
        if (!Ctx.Runes.Fuse(_def.Id, _tier))
        {
            UiSfx.Play(UiSfx.Denied);
            Ctx.Toast.Show("Fusing takes " + Ctx.Runes.FuseCount + " of the same rune", true);
            return;
        }
        UiSfx.Play(UiSfx.Merge);
        Fill(_def, _tier + 1, Opening.Fused);
    }

    private void Act()
    {
        var runes = Ctx.Runes;
        if (_slot >= 0)
        {
            UiSfx.Play(UiSfx.Tap);
            runes.Unequip(_slot);
            Ctx.Dialogs.Close();
            return;
        }
        if (_def == null) return;
        if (!runes.TryEquip(_def.Id, _tier))
        {
            UiSfx.Play(UiSfx.Denied);
            Ctx.Toast.Show(runes.Count(_def.Id, _tier) > 0 ? "Every slot is full: remove a rune first" : "No rune left", true);
            return;
        }
        UiSfx.Play(UiSfx.Place);
        Ctx.Dialogs.Close();
    }
}
