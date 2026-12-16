using System;
using System.Collections.Generic;
using UnityEngine;

// The battle's short-lived effects in front of the foes (demo: G.fx drawn by drawFxFP): hit sparks, chomps,
// slashes, blasts, lightning bolts and heal beams. Each lives for the demo's life on the sim clock.
public class FieldFx : MonoBehaviour
{
    private const float DotSpriteR = 16f;
    private const float SlashSpriteR = 100f;
    private const float BoltSpriteLength = 200f;
    private const float BeamSpriteLength = 100f;

    [Serializable]
    private struct BlastLook
    {
        public Tint Tint;
        public Sprite Fill;
        public float Life;
    }

    private struct Live<T>
    {
        public T View;
        public float Life;
        public float Max;
        public float X;
        public float Y;
        public float X2;
        public float Y2;
        public float R;
        public float Vx;
        public float Vy;
        public Color Color;
        public Sprite Sprite;
        // A bolt's first jump leaves from this belly item where it floats behind the slime (ItemInstance.ShowX).
        public ItemInstance From;
    }

    [SerializeField] private SpriteRenderer _sparkPrefab;
    [SerializeField] private int _sparkPrewarm;
    [SerializeField] private ChompView _chompPrefab;
    [SerializeField] private int _chompPrewarm;
    [SerializeField] private BlastView _blastPrefab;
    [SerializeField] private int _blastPrewarm;
    [SerializeField] private SpriteRenderer _slashPrefab;
    [SerializeField] private int _slashPrewarm;
    [SerializeField] private SpriteRenderer _boltPrefab;
    [SerializeField] private SpriteRenderer _beamPrefab;
    [SerializeField] private int _linePrewarm;
    [SerializeField] private Sprite[] _boltVariants;
    // Blast fill per tint and the demo's life for it; unknown tints use the first row.
    [SerializeField] private BlastLook[] _blasts;
    [SerializeField] private Color _bakedTint;

    [Header("Sparks (G.burst)")]
    [SerializeField] private float _sparkSpeedMin;
    [SerializeField] private float _sparkSpeedMax;
    [SerializeField] private float _sparkKick;
    [SerializeField] private float _sparkGravity;
    [SerializeField] private float _sparkLifeMin;
    [SerializeField] private float _sparkLifeMax;
    [SerializeField] private float _sparkRadius;
    [SerializeField] private float _sparkGrow;
    [SerializeField] private float _sparkLift;

    [Header("Lives (s)")]
    [SerializeField] private float _chompLife;
    [SerializeField] private float _slashLife;
    [SerializeField] private float _boltLife;
    [SerializeField] private float _beamLife;

    [Header("Lift off the floor (drawFxFP)")]
    [SerializeField] private float _slashLift;
    [SerializeField] private float _lineLift;

    private readonly List<Live<SpriteRenderer>> _sparks = new List<Live<SpriteRenderer>>(256);
    private readonly List<Live<ChompView>> _chomps = new List<Live<ChompView>>(16);
    private readonly List<Live<BlastView>> _blastsLive = new List<Live<BlastView>>(16);
    private readonly List<Live<SpriteRenderer>> _slashes = new List<Live<SpriteRenderer>>(16);
    private readonly List<Live<SpriteRenderer>> _bolts = new List<Live<SpriteRenderer>>(16);
    private readonly List<Live<SpriteRenderer>> _beams = new List<Live<SpriteRenderer>>(16);
    private ViewPool<SpriteRenderer> _sparkPool;
    private ViewPool<ChompView> _chompPool;
    private ViewPool<BlastView> _blastPool;
    private ViewPool<SpriteRenderer> _slashPool;
    private ViewPool<SpriteRenderer> _boltPool;
    private ViewPool<SpriteRenderer> _beamPool;
    // The lines' own orders (their prefabs'): a bolt leaving an item goes over the slime instead (SortingBand.ItemShots).
    private int _boltOrder, _beamOrder;

    public void Init()
    {
        _boltOrder = _boltPrefab.sortingOrder;
        _beamOrder = _beamPrefab.sortingOrder;
        _sparkPool = new ViewPool<SpriteRenderer>(_sparkPrefab, transform, _sparkPrewarm);
        _chompPool = new ViewPool<ChompView>(_chompPrefab, transform, _chompPrewarm);
        _blastPool = new ViewPool<BlastView>(_blastPrefab, transform, _blastPrewarm);
        _slashPool = new ViewPool<SpriteRenderer>(_slashPrefab, transform, _slashPrewarm);
        _boltPool = new ViewPool<SpriteRenderer>(_boltPrefab, transform, _linePrewarm);
        _beamPool = new ViewPool<SpriteRenderer>(_beamPrefab, transform, _linePrewarm);
    }

    // The strongest bite landing now, 0..1 (demo: R.jawClose, which snapped the jaws shut): the slime squashes with it.
    public float Bite()
    {
        float c = 0f;
        foreach (var ch in _chomps) c = Mathf.Max(c, Mathf.Sin(Mathf.PI * (1f - ch.Life / ch.Max)));
        return c;
    }

    public void Burst(in FxEvent e, Color c)
    {
        int n = (int)e.Value;
        for (int i = 0; i < n; i++)
        {
            float a = UnityEngine.Random.value * Mathf.PI * 2f, s = UnityEngine.Random.Range(_sparkSpeedMin, _sparkSpeedMax);
            _sparks.Add(new Live<SpriteRenderer>
            {
                View = _sparkPool.Get(), Life = UnityEngine.Random.Range(_sparkLifeMin, _sparkLifeMax), Max = _sparkLifeMax,
                X = e.X, Y = e.Y, Vx = Mathf.Cos(a) * s, Vy = Mathf.Sin(a) * s - _sparkKick, Color = c,
            });
        }
    }

    public void Chomp(in FxEvent e) =>
        _chomps.Add(new Live<ChompView> { View = _chompPool.Get(), Life = _chompLife, Max = _chompLife, X = e.X, Y = e.Y });

    public void Slash(in FxEvent e) =>
        _slashes.Add(new Live<SpriteRenderer> { View = _slashPool.Get(), Life = _slashLife, Max = _slashLife, X = e.X, Y = e.Y, R = e.R });

    public void Blast(in FxEvent e, Color ring)
    {
        var look = _blasts[0];
        foreach (var b in _blasts) if (b.Tint == e.Tint) look = b;
        _blastsLive.Add(new Live<BlastView>
        {
            View = _blastPool.Get(), Life = look.Life, Max = look.Life, X = e.X, Y = e.Y, R = e.R, Color = ring, Sprite = look.Fill,
        });
    }

    public void Bolt(in FxEvent e) =>
        _bolts.Add(new Live<SpriteRenderer> { View = _boltPool.Get(), Life = _boltLife, Max = _boltLife, X = e.X, Y = e.Y, X2 = e.X2, Y2 = e.Y2, From = e.Item });

    public void Beam(in FxEvent e, Color c) =>
        _beams.Add(new Live<SpriteRenderer> { View = _beamPool.Get(), Life = _beamLife, Max = _beamLife, X = e.X, Y = e.Y, X2 = e.X2, Y2 = e.Y2, Color = c });

    public void Tick(in FieldFrame f)
    {
        float dt = f.SimDt;
        for (int i = _sparks.Count - 1; i >= 0; i--)
        {
            var s = _sparks[i];
            s.Life -= dt;
            if (s.Life <= 0f) { _sparkPool.Release(s.View); _sparks.RemoveAt(i); continue; }
            s.X += s.Vx * dt;
            s.Y += s.Vy * dt;
            s.Vy += _sparkGravity * dt;
            _sparks[i] = s;
            float a = s.Life / s.Max;
            var p = f.Project(s.X, s.Y);
            s.View.transform.localPosition = FieldSpace.Screen(p.X, p.Y - _sparkLift * p.K);
            s.View.transform.localScale = FieldSpace.Scale((_sparkRadius + _sparkGrow * a) * p.K / DotSpriteR);
            FieldSpace.Tint(s.View, s.Color, a);
        }
        for (int i = _chomps.Count - 1; i >= 0; i--)
        {
            var c = _chomps[i];
            if (!Age(ref c, dt)) { _chompPool.Release(c.View); _chomps.RemoveAt(i); continue; }
            _chomps[i] = c;
            c.View.Show(f, c.X, c.Y, c.Life / c.Max);
        }
        for (int i = _blastsLive.Count - 1; i >= 0; i--)
        {
            var b = _blastsLive[i];
            if (!Age(ref b, dt)) { _blastPool.Release(b.View); _blastsLive.RemoveAt(i); continue; }
            _blastsLive[i] = b;
            b.View.Show(f, b.X, b.Y, b.R, b.Life / b.Max, b.Sprite, b.Color);
        }
        for (int i = _slashes.Count - 1; i >= 0; i--)
        {
            var s = _slashes[i];
            if (!Age(ref s, dt)) { _slashPool.Release(s.View); _slashes.RemoveAt(i); continue; }
            _slashes[i] = s;
            float a = s.Life / s.Max;
            var p = f.Project(s.X, s.Y);
            var t = s.View.transform;
            t.localPosition = FieldSpace.Screen(p.X, p.Y - _slashLift * p.K);
            t.localRotation = FieldSpace.Turn(1f - a);
            t.localScale = FieldSpace.Scale(p.K * s.R / SlashSpriteR);
            FieldSpace.Tint(s.View, _bakedTint, a);
        }
        TickLines(_bolts, _boltPool, f, dt, true);
        TickLines(_beams, _beamPool, f, dt, false);
    }

    // Bolts and beams are drawn between the two projected ends, in screen px (drawFxFP).
    private void TickLines(List<Live<SpriteRenderer>> list, ViewPool<SpriteRenderer> pool, in FieldFrame f, float dt, bool bolt)
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var l = list[i];
            if (!Age(ref l, dt)) { pool.Release(l.View); list.RemoveAt(i); continue; }
            list[i] = l;
            var a = f.Project(l.X, l.Y);
            var b = f.Project(l.X2, l.Y2);
            float ax = a.X, ay = a.Y - _lineLift * a.K, bx = b.X, by = b.Y - _lineLift * b.K;
            bool fromItem = l.From != null && l.From.ShowCell > 0f;
            if (fromItem) { ax = l.From.ShowX; ay = l.From.ShowY; }
            float dx = bx - ax, dy = by - ay;
            float len = Mathf.Sqrt(dx * dx + dy * dy);
            var r = l.View;
            int order = fromItem ? SortingBand.Chest - 1 : bolt ? _boltOrder : _beamOrder;
            if (r.sortingOrder != order) r.sortingOrder = order;
            if (bolt) FieldSpace.Use(r, _boltVariants[UnityEngine.Random.Range(0, _boltVariants.Length)]);
            r.transform.localPosition = FieldSpace.Screen(ax, ay);
            r.transform.localRotation = FieldSpace.Turn(Mathf.Atan2(dy, dx));
            r.transform.localScale = new Vector3(len / (bolt ? BoltSpriteLength : BeamSpriteLength), 1f, 1f);
            FieldSpace.Tint(r, bolt ? _bakedTint : l.Color, l.Life / l.Max);
        }
    }

    private static bool Age<T>(ref Live<T> l, float dt)
    {
        l.Life -= dt;
        return l.Life > 0f;
    }
}
