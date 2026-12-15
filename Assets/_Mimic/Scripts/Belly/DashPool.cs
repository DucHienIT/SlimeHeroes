using UnityEngine;

// Dashed strokes made of short pill sprites (demo: setLineDash + lineDashOffset). Call Begin, stroke any
// number of curves, then End once a frame: the dashes not used this frame are hidden.
public class DashPool : MonoBehaviour
{
    public struct Style
    {
        public float Dash;
        public float Gap;
        // The canvas lineDashOffset: a negative, growing offset walks the dashes forward along the path.
        public float Offset;
        public float Width;
        public Color Color;
    }

    private const int Samples = 48;

    [SerializeField] private SpriteRenderer[] _dashes;
    // Size of the pill sprite in logical px; a dash scales it to its own length and width.
    [SerializeField] private Vector2 _pillSize;

    private readonly Vector2[] _pts = new Vector2[Samples + 1];
    private readonly float[] _dist = new float[Samples + 1];
    private int _used;
    private int _shown;
    private bool _warned;

    public void Begin() => _used = 0;

    public void End()
    {
        for (int i = _used; i < _shown; i++) _dashes[i].enabled = false;
        _shown = _used;
    }

    // Points in logical px (y down), like the demo's quadraticCurveTo.
    public void Quadratic(Vector2 from, Vector2 control, Vector2 to, in Style s)
    {
        for (int i = 0; i <= Samples; i++)
        {
            float t = i / (float)Samples, u = 1f - t;
            _pts[i] = u * u * from + 2f * u * t * control + t * t * to;
        }
        Stroke(s);
    }

    // A straight line; a walking Offset runs its dashes from `from` to `to`.
    public void Line(Vector2 from, Vector2 to, in Style s)
    {
        for (int i = 0; i <= Samples; i++) _pts[i] = Vector2.Lerp(from, to, i / (float)Samples);
        Stroke(s);
    }

    // Starts at angle 0 and runs clockwise on screen, like ctx.ellipse.
    public void Ellipse(Vector2 centre, float rx, float ry, in Style s)
    {
        for (int i = 0; i <= Samples; i++)
        {
            float a = i * Mathf.PI * 2f / Samples;
            _pts[i] = new Vector2(centre.x + Mathf.Cos(a) * rx, centre.y + Mathf.Sin(a) * ry);
        }
        Stroke(s);
    }

    private void Stroke(in Style s)
    {
        _dist[0] = 0f;
        for (int i = 1; i <= Samples; i++) _dist[i] = _dist[i - 1] + Vector2.Distance(_pts[i - 1], _pts[i]);
        float total = _dist[Samples], period = s.Dash + s.Gap;
        if (total <= 0f || period <= 0f) return;
        int seg = 1;
        for (float start = -Mathf.Repeat(s.Offset, period); start < total; start += period)
        {
            float d0 = Mathf.Max(0f, start), d1 = Mathf.Min(total, start + s.Dash);
            if (d1 - d0 < 0.5f) continue;
            var a = At(d0, ref seg);
            var b = At(d1, ref seg);
            if (!Place(a, b, s)) return;
        }
    }

    private Vector2 At(float d, ref int seg)
    {
        while (seg < Samples && _dist[seg] < d) seg++;
        float len = _dist[seg] - _dist[seg - 1];
        float t = len > 0f ? (d - _dist[seg - 1]) / len : 0f;
        return Vector2.Lerp(_pts[seg - 1], _pts[seg], t);
    }

    private bool Place(Vector2 a, Vector2 b, in Style s)
    {
        if (_used >= _dashes.Length)
        {
            if (!_warned) Debug.LogWarning("[DashPool] " + name + " ran out of dashes; raise the pool size");
            _warned = true;
            return false;
        }
        var sr = _dashes[_used];
        if (_used >= _shown) sr.enabled = true;
        _used++;
        if (_used > _shown) _shown = _used;
        var d = b - a;
        float len = d.magnitude;
        var t = sr.transform;
        t.localPosition = LogicalFrame.ToWorld((a.x + b.x) / 2f, (a.y + b.y) / 2f);
        t.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg);
        t.localScale = new Vector3(Mathf.Max(len, s.Width) / _pillSize.x, s.Width / _pillSize.y, 1f);
        sr.color = s.Color;
        return true;
    }
}
