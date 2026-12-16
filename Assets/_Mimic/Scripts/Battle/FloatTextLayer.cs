using System.Collections.Generic;
using UnityEngine;

// Damage numbers and shouts over the battle (demo: G.text + R.drawTexts): they pop, rise and fade on the sim clock,
// placed through FpvProjection.TextPos (over a foe in the corridor, in the mouth band for the Mimic's own numbers)
// or as they are on the belly. Drawn over everything, unclipped, like the demo.
public class FloatTextLayer : MonoBehaviour
{
    private struct Live
    {
        public FloatText View;
        public float Life;
        public float X;
        public float Y;
        public bool OnBelly;
    }

    [SerializeField] private FloatText _prefab;
    [SerializeField] private int _prewarm;
    [SerializeField] private FieldLabels _labels;

    [Header("Motion")]
    [SerializeField] private float _life;
    [SerializeField] private float _rise;
    [SerializeField] private float _popFor;
    [SerializeField] private float _popFrom;
    [SerializeField] private float _popRate;
    [SerializeField] private float _fadeRate;
    // Sorting slots in the floating-text band.
    [SerializeField] private int _band;

    private readonly List<Live> _live = new List<Live>(48);
    private ViewPool<FloatText> _pool;
    private FieldIcons _icons;

    public void Init(FieldIcons icons)
    {
        _icons = icons;
        _pool = new ViewPool<FloatText>(_prefab, transform, _prewarm);
    }

    public void Spawn(in FxEvent e, Color c)
    {
        if (e.Code >= _labels.Count)
        {
            Debug.LogWarning("[Field] no label for FloatKind " + e.Code);
            return;
        }
        var label = _labels.Get((FloatKind)e.Code);
        if (label.Hidden) return;
        var v = _pool.Get();
        v.Set(label, e.Value, e.Big, c, _icons.Coin);
        _live.Add(new Live { View = v, Life = _life, X = e.X, Y = e.Y, OnBelly = e.OnBelly });
    }

    public void Tick(in FieldFrame f)
    {
        float dt = f.SimDt;
        for (int i = 0; i < _live.Count; i++)
        {
            var t = _live[i];
            t.Life -= dt;
            if (t.Life <= 0f)
            {
                _pool.Release(t.View);
                _live.RemoveAt(i--);
                continue;
            }
            t.Y -= _rise * dt;
            _live[i] = t;
            float age = _life - t.Life;
            float pop = age < _popFor ? _popFrom - age * _popRate : 1f;
            float sx = t.X, sy = t.Y, k = 1f;
            if (!t.OnBelly) FpvProjection.TextPos(f.R, t.X, t.Y, f.CamX, f.Bob, f.Drop, out sx, out sy, out k);
            t.View.Place(sx, sy, pop * k, Mathf.Min(1f, t.Life / _life * _fadeRate), FieldSpace.Order(SortingBand.FloatingText, 2 * i, _band));
        }
    }
}
