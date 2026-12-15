using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// The bubble over a locked daily chest (DailyTrack.ShowHolds; 2026-12-11, the user's call: a tap shows what the chest
// holds as tiles in a bubble with an arrow to it, as a reference game's milestone bubbles, not a line of text): coins,
// one Equipment item of the chest's rarity (the random-gear card of that rarity, the rarity as its label), blueprints. It stands on
// the chest's top, kept inside the track's width with its arrow still on the chest, and closes by itself after _hold, or
// when the page scrolls, redraws its points or shows again. The root is a Canvas that overrides sorting: the bubble rises
// above the scroll view's top edge (the track is the first thing in it), which would clip it, and over the rows below.
public class RewardBubble : MonoBehaviour
{
    [SerializeField] private RectTransform _bubble;
    // The arrow and its shadow, anchored at the bubble's foot.
    [SerializeField] private RectTransform[] _tails;
    [SerializeField] private GainChip _tileTemplate;
    // The generic gear picture, on the Equipment colour tile: for a rarity with no card (EquipmentManager.RandomGearCard).
    [SerializeField] private Sprite _gearIcon;
    [Header("Motion")]
    [SerializeField] private float _popTime;
    [SerializeField] private float _hold;
    [Header("Place")]
    // From the chest's top to the bubble's foot (the arrow's length), the least gap to the track's sides, and the least
    // from the arrow to the bubble's corners.
    [SerializeField] private float _gap;
    [SerializeField] private float _edge;
    [SerializeField] private float _tailEdge;

    private UiRows<GainChip> _tiles;
    private float[] _tailX;
    private Tween _life;
    private readonly Vector3[] _corners = new Vector3[4];

    public void Show(UiContext ctx, DailyChestDef def, RectTransform chestTop, RectTransform bounds)
    {
        if (_tiles == null)
        {
            _tiles = new UiRows<GainChip>(_tileTemplate);
            _tailX = new float[_tails.Length];
            for (int i = 0; i < _tails.Length; i++) _tailX[i] = _tails[i].anchoredPosition.x;
        }
        int n = 0;
        if (def.Coins > 0)
            _tiles.Get(n++).Set(ctx.Icons.Get("ui", "coin"), "x" + UiFormat.N(def.Coins), GainChip.Look.Coins, null);
        if (def.Gear)
        {
            var chip = _tiles.Get(n++);
            var card = ctx.Equipment.RandomGearCard(def.GearRarity);
            if (card != null) chip.SetCard(card, def.GearRarity.ToString());
            else chip.Set(_gearIcon, def.GearRarity.ToString(), GainChip.Look.Equipment, null);
        }
        if (def.Blueprints > 0)
            _tiles.Get(n++).Set(ctx.Equipment.GenericBlueprintIcon, "x" + UiFormat.N(def.Blueprints), GainChip.Look.Equipment, null);
        _tiles.Trim(n);

        _life?.Kill();
        _bubble.gameObject.SetActive(true);
        LayoutRebuilder.ForceRebuildLayoutImmediate(_bubble);
        Place(chestTop, bounds);
        UiTween.Pop(_bubble, _popTime);
        _life = DOVirtual.DelayedCall(_hold, Hide).SetUpdate(true).SetLink(gameObject);
    }

    public void Hide()
    {
        _life?.Kill();
        DOTween.Kill(_bubble);
        _bubble.gameObject.SetActive(false);
    }

    // On the chest's top, clamped inside `bounds`' sides; the arrow slides to stay over the chest.
    private void Place(RectTransform chestTop, RectTransform bounds)
    {
        float scale = transform.lossyScale.x;
        float half = _bubble.rect.width * 0.5f;
        bounds.GetWorldCorners(_corners);
        float min = _corners[0].x + (_edge + half) * scale, max = _corners[2].x - (_edge + half) * scale;
        float at = chestTop.position.x;
        float x = min < max ? Mathf.Clamp(at, min, max) : (_corners[0].x + _corners[2].x) * 0.5f;
        _bubble.position = new Vector3(x, chestTop.position.y + _gap * scale, chestTop.position.z);
        float tail = Mathf.Clamp((at - x) / scale, -half + _tailEdge, half - _tailEdge);
        for (int i = 0; i < _tails.Length; i++)
            _tails[i].anchoredPosition = new Vector2(_tailX[i] + tail, _tails[i].anchoredPosition.y);
    }
}
