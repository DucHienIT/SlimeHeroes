using UnityEngine;
using UnityEngine.Rendering;

// A fire pool lying flat on the floor, with its flame licks (demo: render.js drawZones inside drawZonesFP).
public class ZoneView : MonoBehaviour
{
    private const float BaseSpriteR = 100f;
    private const float FlameSpriteH = 18f;

    [SerializeField] private SortingGroup _group;
    [SerializeField] private SpriteRenderer _pool;
    [SerializeField] private SpriteRenderer[] _flames;
    [SerializeField] private Color _bakedTint;

    [Header("Fade")]
    [SerializeField] private float _fadeIn;
    [SerializeField] private float _fadeOutRate;

    [Header("Flame licks")]
    [SerializeField] private float _lickAngleStep;
    [SerializeField] private float _lickSpreadX;
    [SerializeField] private float _lickSpreadY;
    [SerializeField] private float _lickHeight;
    [SerializeField] private float _lickSway;
    [SerializeField] private float _lickFreq;
    [SerializeField] private float _lickStagger;

    public void SetOrder(int order) => _group.sortingOrder = order;

    public void Show(in FieldFrame f, Zone z)
    {
        FieldSpace.Stand(transform, f, z.X, z.Y, true);
        float a = Mathf.Min(1f, Mathf.Min(z.T / _fadeIn, (z.Max - z.T) * _fadeOutRate));
        _pool.transform.localScale = FieldSpace.Scale(z.R / BaseSpriteR);
        FieldSpace.Tint(_pool, _bakedTint, a);
        for (int i = 0; i < _flames.Length; i++)
        {
            var r = _flames[i];
            float an = i * _lickAngleStep;
            float h = _lickHeight + _lickSway * Mathf.Sin(f.T * _lickFreq + i * _lickStagger);
            r.transform.localPosition = FieldSpace.Local(Mathf.Cos(an) * z.R * _lickSpreadX, Mathf.Sin(an) * z.R * _lickSpreadY);
            r.transform.localScale = new Vector3(1f, h / FlameSpriteH, 1f);
            FieldSpace.Tint(r, _bakedTint, a);
        }
    }
}
