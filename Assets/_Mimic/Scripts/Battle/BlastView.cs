using UnityEngine;

// An explosion lying flat on the floor: a fading fill and a widening ring (demo: render.js drawFx 'blast').
public class BlastView : MonoBehaviour
{
    private const float FillSpriteR = 100f;
    private const float RingSpriteR = 50f;

    [SerializeField] private SpriteRenderer _fill;
    [SerializeField] private SpriteRenderer _ring;
    [SerializeField] private Color _bakedTint;

    [Header("Shape (radius = r * (from - a * shrink))")]
    [SerializeField] private float _fillFrom;
    [SerializeField] private float _fillShrink;
    [SerializeField] private float _ringFrom;
    [SerializeField] private float _ringShrink;

    // a = life left / life, 1 -> 0.
    public void Show(in FieldFrame f, float x, float y, float r, float a, Sprite fill, Color ring)
    {
        FieldSpace.Stand(transform, f, x, y, true);
        FieldSpace.Use(_fill, fill);
        _fill.transform.localScale = FieldSpace.Scale(r * (_fillFrom - a * _fillShrink) / FillSpriteR);
        FieldSpace.Tint(_fill, _bakedTint, a);
        _ring.transform.localScale = FieldSpace.Scale(r * (_ringFrom - a * _ringShrink) / RingSpriteR);
        FieldSpace.Tint(_ring, ring, a);
    }
}
