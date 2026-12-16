using UnityEngine;
using UnityEngine.Rendering;

// A dropped item waiting for the tongue, or flying into the mouth (demo: render.js drawFloorLoot inside
// drawFloorLootFP's withProj, 20 px off the floor).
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

    public void SetOrder(int order) => _group.sortingOrder = order;

    public void Hide()
    {
        FieldSpace.Show(_glow, false);
        FieldSpace.Show(_rays, false);
        FieldSpace.Show(_icon, false);
        for (int i = 0; i < _stars.Length; i++) FieldSpace.Show(_stars[i], false);
    }

    public void Show(in FieldFrame f, FloorLoot fl, FieldIcons icons)
    {
        FieldSpace.Stand(transform, f, fl.X, fl.Y, false, _size);
        FieldSpace.Show(_glow, true);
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
