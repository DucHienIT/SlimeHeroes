using System.Collections.Generic;
using DG.Tweening;
using Imba.Equipment;
using Imba.Equipment.UI;
using UnityEngine;
using UnityEngine.UI;

// The Equipment screen's equip effect (the user's call, 2026-12-07: a little animation of the item going into its
// slot; slowed down the same day, and a swap redone: the old item used to vanish as the new one took off; then started
// on the bag card, as from the popup's card it seemed to come from nowhere once the popup closed). When an item is
// equipped (the info popup's Equip, or Auto Equip; EquipmentUIEvents.ItemEquipped), its icon lifts off its card in the
// bag (the card leaves the bag the same frame), flies on a low arc into its slot and snaps in: the slot's card
// comes back a size up and settles, a ring of light spreads from it, sfx place. The slot's own card is hidden while the
// icon flies; when the slot held an item, a stand-in card of that item (one of _olds, the module's ItemEquipment card)
// stays in its place until the new one hits it, then is knocked out: it hops, drops towards the bag and fades. Auto
// Equip sends one icon per slot it filled, one after another. The power up / down effect waits for the last landing
// (LandsIn). A new equip into a slot still in flight lands the old one at once; leaving the page puts every slot back
// and hides the rig.
// The bag closes up behind the icon (2026-12-10, the user's call: the bag re-sorting at once made the effect look
// clumsy). The module rebuilds the bag's cards, sorted, in the frame of the equip; the cards' places are taken at the
// first equip of that frame (still in place), and in LateUpdate each new card that moved starts from its old place and
// slides to its new one once the last icon has lifted off; a replaced item's card pops into the bag as its stand-in
// falls out of the slot. Only the cards' children move: the bag's GridLayoutGroup owns the cards themselves.
public class EquipmentEquipFx : MonoBehaviour
{
    [Header("Rig (above the page's screen)")]
    // One of each per slot that can fill at once (Auto Equip: all six): the stand-in of the replaced item (its
    // CanvasGroup takes no taps), the ring at the slot, the flying icon.
    [SerializeField] private ItemEquipmentUI[] _olds;
    [SerializeField] private CanvasGroup[] _oldGroups;
    [SerializeField] private Image[] _rings;
    [SerializeField] private Image[] _icons;
    [SerializeField] private Color _ringTint;

    [Header("Flight")]
    // the icon's size, a share of its card's and of its slot's box
    [SerializeField] private float _iconFrac = 0.8f;
    [SerializeField] private float _liftScale = 1.25f;
    [SerializeField] private float _liftTime = 0.25f;
    [SerializeField] private float _flyTime = 0.55f;
    // how far the path bows up at its middle, in canvas units
    [SerializeField] private float _arc = 90f;
    // Auto Equip's icons leave this far apart
    [SerializeField] private float _stagger = 0.12f;
    // with no card to leave from, the icon drops in from this far above its slot
    [SerializeField] private float _dropFrom = 140f;

    [Header("Landing")]
    [SerializeField] private float _landScale = 1.25f;
    [SerializeField] private float _settleTime = 0.4f;
    [SerializeField] private float _ringFrom = 0.6f;
    [SerializeField] private float _ringTo = 1.8f;
    [SerializeField] private float _ringTime = 0.55f;

    [Header("The replaced item")]
    // it hops this high, then drops this far below the slot, shrinking and fading, in _knockTime
    [SerializeField] private float _knockHop = 30f;
    [SerializeField] private float _knockDrop = 160f;
    [SerializeField] private float _knockScale = 0.6f;
    [SerializeField] private float _knockTime = 0.45f;

    [Header("The bag")]
    // the cards slide to their new places in _reflowTime; a replaced item's card pops in, in _popTime, this far into
    // its stand-in's fall (a share of _knockTime)
    [SerializeField] private float _reflowTime = 0.35f;
    [SerializeField] private float _popTime = 0.3f;
    [SerializeField] private float _popAt = 0.5f;

    private readonly Vector3[] _corners = new Vector3[4];
    // The bag as it was before the equip's redraw: its cards, their places in order, each item's place.
    private Transform _bag;
    private readonly HashSet<Transform> _bagCards = new HashSet<Transform>();
    private readonly List<Vector3> _bagPlaces = new List<Vector3>();
    private readonly Dictionary<EquipmentItemData, int> _bagWas = new Dictionary<EquipmentItemData, int>();
    // the items going back to the bag, and when their cards pop in (unscaled time)
    private readonly Dictionary<EquipmentItemData, float> _bagReturns = new Dictionary<EquipmentItemData, float>();
    // unscaled time the bag starts closing up
    private float _reflowAt;
    private bool _bagPending;
    private RectTransform[] _slots;
    private Vector3[] _slotScale;
    private Sequence[] _flights;
    private int _burstFrame = -1, _burstCount;
    // unscaled time of the last landing still to come
    private float _lastLand;

    // Seconds until the last icon in flight lands (0: none flying). EquipmentPowerFx waits this long.
    public float LandsIn => isActiveAndEnabled ? Mathf.Max(0f, _lastLand - Time.unscaledTime) : 0f;

    private void Awake()
    {
        _slots = new RectTransform[_icons.Length];
        _slotScale = new Vector3[_icons.Length];
        _flights = new Sequence[_icons.Length];
    }

    private void OnEnable()
    {
        EquipmentUIEvents.ItemEquipped += Play;
        Hide();
    }

    private void OnDisable()
    {
        EquipmentUIEvents.ItemEquipped -= Play;
        for (int k = 0; k < _flights.Length; k++) Land(k);
        _lastLand = 0f;
        Hide();
        // the bag's cards at their places
        _bagPending = false;
        _bag = null;
        _bagCards.Clear();
        _bagWas.Clear();
        _bagReturns.Clear();
        DOTween.Complete(this);
    }

    private void Play(ItemEquip e)
    {
        if (e.Slot == null || e.Item == null) return;
        int k = Free(e.Slot);
        // the n-th equip of the same frame (Auto Equip) leaves n staggers later
        if (Time.frameCount != _burstFrame) { _burstFrame = Time.frameCount; _burstCount = 0; }
        float at = _burstCount++ * _stagger;

        Box(e.Slot, out var to, out var slotSize);
        // the replaced item stays in the slot, drawn by its stand-in, until the new one hits it
        if (e.Previous != null) ShowOld(k, e.Previous, e.Slot);
        _slots[k] = e.Slot;
        _slotScale[k] = e.Slot.localScale;
        e.Slot.localScale = Vector3.zero;

        Vector2 from, fromSize;
        if (e.From != null) Box(e.From, out from, out fromSize);
        else { from = to + Vector2.up * _dropFrom; fromSize = slotSize; }

        var icon = _icons[k];
        var rt = icon.rectTransform;
        icon.sprite = null;
        EquipmentService.Instance?.LoadIcon(e.Item.Id, s => { if (icon != null) icon.sprite = s; });
        icon.color = Color.white;
        rt.localPosition = from;
        rt.sizeDelta = Square(fromSize);
        rt.localScale = Vector3.one;
        // every icon shows at once in its card's place (its card is gone this frame) and waits there for its turn:
        // the bag holds still until the last one has lifted off
        icon.gameObject.SetActive(true);

        var path = new Vector3[] { (from + to) * 0.5f + Vector2.up * _arc, to };
        float land = at + _liftTime + _flyTime;
        var seq = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        seq.Insert(at, rt.DOScale(_liftScale, _liftTime).SetEase(Ease.OutBack));
        seq.Insert(at + _liftTime, rt.DOLocalPath(path, _flyTime, PathType.CatmullRom).SetEase(Ease.InQuad));
        seq.Insert(at + _liftTime, rt.DOSizeDelta(Square(slotSize), _flyTime).SetEase(Ease.InQuad));
        seq.Insert(at + _liftTime, rt.DOScale(1f, _flyTime).SetEase(Ease.InQuad));
        seq.InsertCallback(land, () => Snap(k, to, slotSize));
        seq.AppendInterval(Mathf.Max(_settleTime, Mathf.Max(_ringTime, _knockTime)));
        seq.OnComplete(() =>
        {
            _flights[k] = null;
            _olds[k].gameObject.SetActive(false);
        });
        _flights[k] = seq;
        _lastLand = Mathf.Max(_lastLand, Time.unscaledTime + land);

        // the bag closes up once this icon has lifted off; the replaced item goes back into it as it falls out
        if (!_bagPending && e.From != null) TakeBag(e.From.parent);
        if (_bagPending)
        {
            _reflowAt = Mathf.Max(_reflowAt, Time.unscaledTime + at + _liftTime);
            if (e.Previous != null) _bagReturns[e.Previous] = Time.unscaledTime + land + _knockTime * _popAt;
        }
    }

    // The module has rebuilt the bag by now (it redraws right after raising ItemEquipped, from a tap).
    private void LateUpdate()
    {
        if (!_bagPending) return;
        _bagPending = false;
        Reflow();
    }

    // The bag's cards and their places, before the redraw.
    private void TakeBag(Transform bag)
    {
        _bag = bag;
        _bagCards.Clear();
        _bagPlaces.Clear();
        _bagWas.Clear();
        _bagReturns.Clear();
        _reflowAt = 0f;
        _bagPending = true;
        for (int i = 0; i < bag.childCount; i++)
        {
            var c = bag.GetChild(i);
            var item = BagItem(c);
            if (item == null) continue;
            _bagCards.Add(c);
            _bagWas[item] = _bagPlaces.Count;
            _bagPlaces.Add(c.localPosition);
        }
    }

    // The new cards, in the order the grid lays them out: one still in the bag starts from its old place, one coming
    // back pops in. The grid lays the new cards out only later this frame, so the n-th card's place is the n-th
    // old card's (an equip never makes the bag longer).
    private void Reflow()
    {
        float now = Time.unscaledTime;
        int n = 0;
        for (int i = 0; _bag != null && i < _bag.childCount; i++)
        {
            var c = _bag.GetChild(i);
            if (_bagCards.Contains(c)) continue; // an old card, destroyed at the end of the frame
            var item = BagItem(c);
            if (item == null) continue;
            int place = n++;
            if (_bagWas.TryGetValue(item, out int was))
            {
                if (was != place && place < _bagPlaces.Count)
                    Slide(c, _bagPlaces[was] - _bagPlaces[place], _reflowAt - now);
            }
            else if (_bagReturns.TryGetValue(item, out float at)) Pop(c, at - now);
        }
        _bag = null;
        _bagCards.Clear();
        _bagWas.Clear();
        _bagReturns.Clear();
    }

    // A bag card's item (null: not a card shown in the bag, as the module's inactive template).
    private static EquipmentItemData BagItem(Transform c)
    {
        if (!c.gameObject.activeSelf) return null;
        var card = c.GetComponent<ItemEquipmentUI>();
        return card != null ? card.ItemEquipmentData : null;
    }

    // The card's look starts `by` off its place and slides home after `delay`.
    private void Slide(Transform card, Vector3 by, float delay)
    {
        var scale = card.localScale;
        if (scale.x == 0f || scale.y == 0f) return;
        by = new Vector3(by.x / scale.x, by.y / scale.y, 0f);
        for (int i = 0; i < card.childCount; i++)
        {
            var child = card.GetChild(i);
            var home = child.localPosition;
            child.localPosition = home + by;
            child.DOLocalMove(home, _reflowTime).SetDelay(Mathf.Max(0f, delay)).SetEase(Ease.InOutCubic)
                .SetUpdate(true).SetLink(child.gameObject).SetId(this);
        }
    }

    // The card of an item back from its slot grows in after `delay`.
    private void Pop(Transform card, float delay)
    {
        var size = card.localScale;
        card.localScale = Vector3.zero;
        card.DOScale(size, _popTime).SetDelay(Mathf.Max(0f, delay)).SetEase(Ease.OutBack)
            .SetUpdate(true).SetLink(card.gameObject).SetId(this);
    }

    // The stand-in drawn as the replaced item, over the slot, at the slot's size on screen.
    private void ShowOld(int k, EquipmentItemData item, RectTransform slot)
    {
        var card = _olds[k];
        var rt = (RectTransform)card.transform;
        DOTween.Kill(rt);
        DOTween.Kill(_oldGroups[k]);
        card.SetItem(item, true, null);
        _oldGroups[k].alpha = 1f;
        rt.sizeDelta = slot.rect.size;
        rt.position = slot.TransformPoint(slot.rect.center);
        float k0 = rt.parent.lossyScale.x;
        rt.localScale = Vector3.one * (k0 > 0f ? slot.lossyScale.x / k0 : 1f);
        rt.localRotation = Quaternion.identity;
    }

    // The icon goes into the slot: the slot's card comes back a size up and settles, the ring spreads, sfx place; the
    // replaced item, if any, is knocked out.
    private void Snap(int k, Vector2 at, Vector2 size)
    {
        _icons[k].gameObject.SetActive(false);
        var slot = _slots[k];
        if (slot != null)
        {
            slot.localScale = _slotScale[k] * _landScale;
            slot.DOScale(_slotScale[k], _settleTime).SetEase(Ease.OutBack).SetUpdate(true).SetLink(slot.gameObject);
        }
        var ring = _rings[k];
        var rt = ring.rectTransform;
        DOTween.Kill(rt);
        DOTween.Kill(ring);
        ring.gameObject.SetActive(true);
        ring.color = _ringTint;
        rt.localPosition = at;
        rt.sizeDelta = Square(size);
        rt.localScale = Vector3.one * _ringFrom;
        rt.DOScale(_ringTo, _ringTime).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(ring.gameObject);
        ring.DOFade(0f, _ringTime).SetEase(Ease.InQuad).SetUpdate(true).SetLink(ring.gameObject)
            .OnComplete(() => ring.gameObject.SetActive(false));
        if (_olds[k].gameObject.activeSelf) KnockOut(k);
        UiSfx.Play(UiSfx.Place);
    }

    // The replaced item hops off the slot and drops towards the bag, shrinking and fading.
    private void KnockOut(int k)
    {
        var rt = (RectTransform)_olds[k].transform;
        var group = _oldGroups[k];
        float y = rt.localPosition.y, scale = rt.localScale.x, hop = _knockTime * 0.3f;
        var s = DOTween.Sequence().SetUpdate(true).SetLink(rt.gameObject);
        s.Insert(0f, rt.DOLocalMoveY(y + _knockHop, hop).SetEase(Ease.OutQuad));
        s.Insert(hop, rt.DOLocalMoveY(y - _knockDrop, _knockTime - hop).SetEase(Ease.InQuad));
        s.Insert(0f, rt.DOScale(scale * _knockScale, _knockTime).SetEase(Ease.InQuad));
        s.Insert(hop, group.DOFade(0f, _knockTime - hop).SetEase(Ease.InQuad));
        s.SetTarget(rt);
        s.OnComplete(() => rt.gameObject.SetActive(false));
    }

    // Ends flight k at once, without the landing: its slot back at its size, its icon, stand-in and ring hidden.
    private void Land(int k)
    {
        var s = _flights[k];
        _flights[k] = null;
        s?.Kill();
        var slot = _slots[k];
        _slots[k] = null;
        if (slot != null)
        {
            DOTween.Kill(slot.transform);
            slot.localScale = _slotScale[k];
        }
        _icons[k].gameObject.SetActive(false);
        DOTween.Kill(_olds[k].transform);
        DOTween.Kill(_oldGroups[k]);
        _olds[k].gameObject.SetActive(false);
        DOTween.Kill(_rings[k].transform);
        DOTween.Kill(_rings[k]);
        _rings[k].gameObject.SetActive(false);
    }

    // The flight to use: the slot's own if it is still in flight (ended at once), else a free one, else the first.
    private int Free(RectTransform slot)
    {
        for (int k = 0; k < _flights.Length; k++)
            if (_slots[k] == slot) { Land(k); return k; }
        for (int k = 0; k < _flights.Length; k++)
            if (_flights[k] == null) { Land(k); return k; }
        Land(0);
        return 0;
    }

    // A rect's centre and size in this rect's space.
    private void Box(RectTransform r, out Vector2 centre, out Vector2 size)
    {
        r.GetWorldCorners(_corners);
        Vector2 a = transform.InverseTransformPoint(_corners[0]), b = transform.InverseTransformPoint(_corners[2]);
        centre = (a + b) * 0.5f;
        size = new Vector2(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y));
    }

    private Vector2 Square(Vector2 box) => Vector2.one * (Mathf.Min(box.x, box.y) * _iconFrac);

    private void Hide()
    {
        foreach (var o in _olds) o.gameObject.SetActive(false);
        foreach (var r in _rings) r.gameObject.SetActive(false);
        foreach (var i in _icons) i.gameObject.SetActive(false);
    }
}
