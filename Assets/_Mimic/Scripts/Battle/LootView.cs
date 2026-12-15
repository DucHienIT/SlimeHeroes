using UnityEngine;
using UnityEngine.Rendering;

// A dropped item waiting for the tongue, or flying into the mouth (demo: render.js drawFloorLoot inside
// drawFloorLootFP's withProj, 20 px off the floor). Also one of the win's Equipment items, out on the field as the last
// wave ends (ShowGear).
public class LootView : MonoBehaviour
{
    private const float StarSpriteR = 12f;

    [SerializeField] private SortingGroup _group;
    [SerializeField] private SpriteRenderer _glow;
    [SerializeField] private SpriteRenderer _rays;
    [SerializeField] private SpriteRenderer _icon;
    [SerializeField] private SpriteRenderer[] _stars;
    [SerializeField] private Color _bakedTint;

    [Header("Size")]
    // Every part (glow, rays, picture, stars, lift, bob) is drawn this much bigger than the demo, about the floor point
    // (the user's call, 2026-11-10: dropped items read too small). View only: the tongue's reach is unchanged.
    [SerializeField] private float _size;

    [Header("Shape")]
    [SerializeField] private float _lift;
    [SerializeField] private float _iconSize;
    [SerializeField] private float _bounceAmp;
    [SerializeField] private float _bounceFreq;
    [SerializeField] private float _raysSpin;
    [SerializeField] private float _starR;
    [SerializeField] private float _starGap;
    [SerializeField] private float _starRise;

    [Header("Equipment (the win's, LootManager.DropGear)")]
    // In place of the gold glow, tinted by the item's rarity (its size is its own scale here).
    [SerializeField] private SpriteRenderer _rarityGlow;
    // The picture's width, demo px (an item's picture is _iconSize, a font size).
    [SerializeField] private float _gearIconSize;
    // Each is thrown from where the last foe fell to its place: seconds in the air, the arc's height (demo px), and
    // the next one's throw after the one before.
    [SerializeField] private float _gearThrowTime;
    [SerializeField] private float _gearThrowArc;
    [SerializeField] private float _gearThrowStep;

    public void SetOrder(int order) => _group.sortingOrder = order;

    public void Hide()
    {
        FieldSpace.Show(_glow, false);
        FieldSpace.Show(_rarityGlow, false);
        FieldSpace.Show(_rays, false);
        FieldSpace.Show(_icon, false);
        for (int i = 0; i < _stars.Length; i++) FieldSpace.Show(_stars[i], false);
    }

    public void Show(in FieldFrame f, FloorLoot fl, FieldIcons icons)
    {
        FieldSpace.Stand(transform, f, fl.X, fl.Y, false, _size);
        FieldSpace.Show(_glow, true);
        FieldSpace.Show(_rarityGlow, false);
        FieldSpace.Show(_rays, true);
        FieldSpace.Show(_icon, true);
        bool onFloor = fl.State == FloorState.Floor;
        float bob = onFloor ? Mathf.Sin(fl.Bounce * _bounceFreq) * _bounceAmp : 0f;
        var at = FieldSpace.Local(0f, bob - _lift);

        _glow.transform.localPosition = at;
        FieldSpace.Tint(_glow, _bakedTint, 1f);
        _rays.transform.localPosition = at;
        _rays.transform.localRotation = FieldSpace.Turn(f.T * _raysSpin);
        FieldSpace.Tint(_rays, _bakedTint, 1f);
        FieldSpace.Use(_icon, icons.Item(fl.Item.Def));
        _icon.transform.localPosition = at;
        _icon.transform.localScale = FieldSpace.Scale(FieldIcons.Scale(_iconSize));
        FieldSpace.Tint(_icon, _bakedTint, 1f);

        int star = fl.Item.Star;
        Stars(star > 1 ? star : 0, bob - _lift);
    }

    // The index-th of the win's Equipment items (FloorLoot.Gear): thrown in its turn from where the last foe fell to
    // its place, then bobbing there as loot does. icon: its picture; rarity: its rarity's colour; stars: its sub-tier.
    public void ShowGear(in FieldFrame f, FloorLoot fl, int index, Sprite icon, Color rarity, int stars)
    {
        float age = fl.Age - index * _gearThrowStep;
        if (age < 0f || icon == null)
        {
            Hide();
            return;
        }
        float t = Mathf.Clamp01(age / _gearThrowTime);
        float ease = 1f - (1f - t) * (1f - t);
        float arc = Mathf.Sin(t * Mathf.PI) * _gearThrowArc;
        FieldSpace.Stand(transform, f, Mathf.Lerp(fl.Sx, fl.X, ease), Mathf.Lerp(fl.Sy, fl.Y, ease), false, _size);
        FieldSpace.Show(_glow, false);
        FieldSpace.Show(_rarityGlow, true);
        FieldSpace.Show(_rays, true);
        FieldSpace.Show(_icon, true);
        float bob = t >= 1f ? Mathf.Sin((age - _gearThrowTime) * _bounceFreq) * _bounceAmp : 0f;
        float dy = bob - _lift - arc;
        var at = FieldSpace.Local(0f, dy);

        _rarityGlow.transform.localPosition = at;
        FieldSpace.Tint(_rarityGlow, rarity, t);
        _rays.transform.localPosition = at;
        _rays.transform.localRotation = FieldSpace.Turn(f.T * _raysSpin);
        FieldSpace.Tint(_rays, _bakedTint, t);
        FieldSpace.Use(_icon, icon);
        _icon.transform.localPosition = at;
        _icon.transform.localScale = FieldSpace.Scale(_gearIconSize / (icon.bounds.size.x * LogicalFrame.PixelsPerUnit));
        FieldSpace.Tint(_icon, _bakedTint, 1f);
        Stars(stars, dy);
    }

    // n stars in a row over the picture, whose middle is dy below the feet point (demo px, y down).
    private void Stars(int n, float dy)
    {
        n = Mathf.Min(n, _stars.Length);
        for (int i = 0; i < _stars.Length; i++)
        {
            var s = _stars[i];
            FieldSpace.Show(s, i < n);
            if (i >= n) continue;
            s.transform.localPosition = FieldSpace.Local(-(n - 1) * _starGap / 2f + i * _starGap, dy - _starRise);
            s.transform.localScale = FieldSpace.Scale(_starR / StarSpriteR);
        }
    }
}
