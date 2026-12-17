using UnityEngine;

// The small jelly bite snapping shut on its target (demo: render.js drawFx 'chomp', lifted 26 px by drawFxFP; the
// Mimic's wooden lid until 2026-12-17, now the slime's blue).
public class ChompView : MonoBehaviour
{
    private const float DotSpriteR = 16f;

    [SerializeField] private Transform _pivot;
    [SerializeField] private SpriteRenderer _upper;
    [SerializeField] private SpriteRenderer _lower;
    [SerializeField] private SpriteRenderer[] _dots;
    [SerializeField] private Color _bakedTint;
    [SerializeField] private Color _dotColor;

    [Header("Shape")]
    [SerializeField] private float _lift;
    // Share of its life the bite spends closing; the rest it is shut and throws crumbs.
    [SerializeField] private float _closing;
    [SerializeField] private float _gapShut;
    [SerializeField] private float _gapOpen;
    [SerializeField] private float _grow;
    [SerializeField] private float _fadeRate;
    [SerializeField] private float _dotSpreadX;
    [SerializeField] private float _dotSpreadY;
    [SerializeField] private float _dotFlyFrom;
    [SerializeField] private float _dotAngleStep;
    [SerializeField] private float _dotR;

    // a = life left / life, 1 -> 0.
    public void Show(in FieldFrame f, float x, float y, float a)
    {
        FieldSpace.Stand(transform, f, x, y);
        float t = 1f - a;
        float open = t < _closing ? 1f - t / _closing : 0f;
        float fade = Mathf.Min(1f, a * _fadeRate);
        _pivot.localPosition = FieldSpace.Local(0f, -_lift);
        _pivot.localScale = FieldSpace.Scale(1f + (1f - a) * _grow);
        float gap = _gapShut + open * _gapOpen;
        _upper.transform.localPosition = FieldSpace.Local(0f, -gap);
        _lower.transform.localPosition = FieldSpace.Local(0f, gap);
        FieldSpace.Tint(_upper, _bakedTint, fade);
        FieldSpace.Tint(_lower, _bakedTint, fade);
        bool shut = open <= 0f;
        float spread = _dotFlyFrom - a;
        for (int i = 0; i < _dots.Length; i++)
        {
            var d = _dots[i];
            FieldSpace.Show(d, shut);
            if (!shut) continue;
            float an = i * _dotAngleStep;
            d.transform.localPosition = FieldSpace.Local(Mathf.Cos(an) * _dotSpreadX * spread, Mathf.Sin(an) * _dotSpreadY * spread);
            d.transform.localScale = FieldSpace.Scale(_dotR / DotSpriteR);
            FieldSpace.Tint(d, _dotColor, a * fade);
        }
    }
}
