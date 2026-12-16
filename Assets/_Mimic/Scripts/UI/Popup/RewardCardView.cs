using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One reward card (demo ui.js renderReward), a wide row since 2026-12-16 (the user's call: new UI, new UX; it was the
// pack's skill flag, three side by side): the icon on a jelly slot at the left with an item's stars or a mutation's
// level gems on the slot's foot, the name and what it does on the dark face at the right, the kind's pill on the
// top edge (no shape cells: the user's call, they read as noise). Coloured by kind (the user's call, 2026-11-11): item
// green, mutation blue, a copy of an item you own orange (MERGE): the card's rim, the slot and the pill. A tap takes it.
public class RewardCardView : MonoBehaviour
{
    [Serializable]
    private class Look
    {
        public Sprite Card;
        public Sprite Slot;
        public Sprite Tag;
    }

    [SerializeField] private Button _button;
    // Everything drawn (the root keeps the slot and the tap): it pops in when the card is dealt.
    [SerializeField] private RectTransform _body;
    [SerializeField] private Image _card;
    [SerializeField] private Image _slot;
    [SerializeField] private Image _tagBg;
    [SerializeField] private TMP_Text _tag;
    [SerializeField] private TMP_Text _name;
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _desc;
    [SerializeField] private StarRow _stars;
    // level gems: a slot per level up to the mutation's max, filled up to the level it would reach
    [SerializeField] private GameObject _gems;
    [SerializeField] private GameObject[] _gemSlots;
    [SerializeField] private GameObject[] _gemFills;
    // a mutation with more levels than slots says "Lv N" instead
    [SerializeField] private TMP_Text _level;
    [Header("Look")]
    [SerializeField] private Look _item;
    [SerializeField] private Look _mutation;
    // an item card for a copy of an item you own (it merges)
    [SerializeField] private Look _owned;

    private Action _onTap;

    public RectTransform Body => _body;
    // The picture: a picked item flies into the belly out of it (RewardOverlay).
    public RectTransform Icon => _icon.rectTransform;

    private void Awake() => _button.onClick.AddListener(() => _onTap?.Invoke());

    public void Set(UiContext ctx, RewardCard c, Action onTap)
    {
        _onTap = onTap;
        var data = ctx.Data;
        if (c.Kind == RewardKind.Item)
        {
            var def = data.Item(c.Id);
            EvoDef evo = null;
            if (c.Star >= data.Rules.Star.EvolveAt)
                foreach (var e in def.Evos) if (e.Star == c.Star) evo = e;
            Apply(c.Owned ? _owned : _item, c.Owned ? "MERGE" : "ITEM");
            _icon.sprite = ctx.Icons.Item(c.Id, c.Star, data.Rules.Star.Max);
            _name.text = evo != null ? evo.Name : def.Name;
            _desc.text = evo != null ? evo.Desc : def.Desc;
            _stars.gameObject.SetActive(true);
            _stars.Set(c.Star);
            _gems.SetActive(false);
            _level.gameObject.SetActive(false);
        }
        else
        {
            var m = data.Mutations[data.MutationIndex(c.Id)];
            int next = ctx.Run.MutationLevel(c.Id) + 1;
            Apply(_mutation, "MUTATION");
            _icon.sprite = ctx.Icons.Get("mut", c.Id);
            _name.text = m.Name;
            _desc.text = m.Desc;
            _stars.gameObject.SetActive(false);
            bool gems = m.Max > 1 && m.Max <= _gemSlots.Length;
            _gems.SetActive(gems);
            if (gems)
                for (int i = 0; i < _gemSlots.Length; i++)
                {
                    _gemSlots[i].SetActive(i < m.Max);
                    _gemFills[i].SetActive(i < next);
                }
            _level.gameObject.SetActive(!gems && next > 1);
            if (!gems) _level.text = "Lv " + next;
        }
    }

    private void Apply(Look look, string tag)
    {
        _card.sprite = look.Card;
        _slot.sprite = look.Slot;
        _tagBg.sprite = look.Tag;
        _tag.text = tag;
    }
}
