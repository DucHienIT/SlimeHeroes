using UnityEngine;

// One hex warned on the belly (demo: R.drawTeleCells): a pulsing fill with a dashed border, cast as one
// block when the cells make a rectangle and cell by cell otherwise, a turning rune ring, the countdown arc
// and the hex icon. Drawn under the items, like the demo, on the belly as BellyFrame draws it (the tiles are baked
// for an ItemView.BakedCell cell). In a fight the cells have gone out with their items (BellyFrame.Spot*): the warning is
// cell by cell on them, and on the slime when it covers none.
// Not in the demo, so the cast reads from start to end: the warning stamps in (fades up, its icon pops), and in its
// last ReleaseTime the spell flies from the caster to the warning's centre as an orb carrying the hex icon
// (Fly), landing as the sim lands the hex. View only: the timing is the sim's own T / Dur.
public class HexView : MonoBehaviour
{
    // The last seconds of a hex, in which its spell is on its way. FoeView's caster ring flares out over the same span.
    public const float ReleaseTime = 0.4f;

    private const float ArcRadius = 30f;
    private const float ArcWidth = 7f;
    private const int ArcSegments = 32;
    private const float RuneSpriteRadius = 50f;
    private const float IconSize = 30f;
    private const float IconFontSize = 108f;
    private const float GlowSpriteRadius = 64f;

    [SerializeField] private BellyArt _art;
    [SerializeField] private SpriteRenderer _fill;
    [SerializeField] private SpriteRenderer _border;
    [SerializeField] private SpriteRenderer[] _cellFills;
    [SerializeField] private SpriteRenderer[] _cellBorders;
    [SerializeField] private SpriteRenderer _rune;
    [SerializeField] private SpriteRenderer _icon;
    [SerializeField] private LineRenderer _arc;
    [SerializeField] private Color _plain;

    [Header("Stamp in (s)")]
    // The warning fades up over this long; its icon pops from IconPop x its size back to 1 over IconPopTime.
    [SerializeField] private float _appearTime;
    [SerializeField] private float _iconPop;
    [SerializeField] private float _iconPopTime;

    [Header("The spell in flight")]
    [SerializeField] private SpriteRenderer _orb;
    [SerializeField] private SpriteRenderer _orbIcon;
    // Glow radius and icon size (logical px) as it leaves the caster and as it lands.
    [SerializeField] private float _orbFromR;
    [SerializeField] private float _orbToR;
    [SerializeField] private float _orbFromIcon;
    [SerializeField] private float _orbToIcon;
    [Range(0f, 1f)] [SerializeField] private float _orbAlpha;

    private Hex _hex;
    private BellyArt.TeleLayers _tele;
    private int _boundFrame;
    private float _lastT;
    private bool _block;
    private int _cells;
    private float _cx, _cy;
    private bool _warned;
    private bool _flying;

    // The warning's centre on the belly (logical px): its rune, icon and arc, and where the spell lands.
    public Vector2 Centre => new Vector2(_cx, _cy);

    public void Hide()
    {
        _hex = null;
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }

    public void Render(Hex h, BellyFrame fr, Color teleColor, float time)
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        // Hexes are pooled by the sim: a recycled one starts again from T = 0.
        if (h != _hex || h.T < _lastT) Bind(h, fr);
        else if (fr.SpotsVersion != _boundFrame) Place(h, fr);
        _lastT = h.T;

        float p = Mathf.Clamp01(h.T / h.Dur);
        float appear = _appearTime > 0f ? Mathf.Clamp01(h.T / _appearTime) : 1f;
        var fill = _plain;
        fill.a *= Mathf.Clamp01(0.22f + 0.18f * Mathf.Sin(time * (8f + p * 22f)) + p * 0.3f + Released(h) * 0.3f) * appear;
        var solid = _plain;
        solid.a *= appear;
        if (_block)
        {
            _fill.color = fill;
            _border.color = solid;
        }
        else for (int i = 0; i < _cells; i++)
        {
            _cellFills[i].color = fill;
            _cellBorders[i].color = solid;
        }
        _rune.color = solid;
        _icon.color = solid;
        float pop = _iconPopTime > 0f ? 1f - Mathf.Clamp01(h.T / _iconPopTime) : 0f;
        float ic = IconSize / IconFontSize * (1f + (_iconPop - 1f) * pop * pop);
        _icon.transform.localScale = new Vector3(ic, ic, 1f);

        _rune.transform.localRotation = Quaternion.Euler(0f, 0f, -time * 1.5f * Mathf.Rad2Deg);
        var arcColor = teleColor;
        arcColor.a *= appear;
        _arc.startColor = _arc.endColor = arcColor;
        float left = 1f - p;
        int n = Mathf.Max(1, Mathf.CeilToInt(left * ArcSegments));
        _arc.positionCount = n + 1;
        for (int i = 0; i <= n; i++)
        {
            float an = -Mathf.PI / 2f + Mathf.Min(i / (float)ArcSegments, left) * Mathf.PI * 2f;
            _arc.SetPosition(i, LogicalFrame.ToWorld(_cx + Mathf.Cos(an) * ArcRadius, _cy + Mathf.Sin(an) * ArcRadius));
        }
    }

    // Share of the release run (0 until the last ReleaseTime of the hex, 1 as it lands).
    public static float Released(Hex h) => Mathf.Clamp01(1f - (h.Dur - h.T) / ReleaseTime);

    // The spell on its way down the tele line (from the caster, bowing through control, to Centre), speeding up
    // as it falls. Returns how far along the line it is (0 before the release): the line is only drawn ahead of it.
    // Call after Render, every frame the caster stands; NoFlight when it does not.
    public float Fly(Hex h, Vector2 from, Vector2 control, Color teleColor)
    {
        float u = Released(h);
        if (u <= 0f)
        {
            NoFlight();
            return 0f;
        }
        float s = u * u;
        var at = Bezier(from, control, Centre, s);
        var pos = LogicalFrame.ToWorld(at.x, at.y);
        if (!_flying)
        {
            _flying = true;
            _orb.enabled = true;
            _orbIcon.enabled = true;
            _orbIcon.sprite = _icon.sprite;
        }
        float r = Mathf.Lerp(_orbFromR, _orbToR, s) / GlowSpriteRadius;
        _orb.transform.localPosition = pos;
        _orb.transform.localScale = new Vector3(r, r, 1f);
        var glow = teleColor;
        glow.a *= _orbAlpha;
        _orb.color = glow;
        float ic = Mathf.Lerp(_orbFromIcon, _orbToIcon, s) / IconFontSize;
        _orbIcon.transform.localPosition = pos;
        _orbIcon.transform.localScale = new Vector3(ic, ic, 1f);
        return s;
    }

    public void NoFlight()
    {
        if (!_flying) return;
        _flying = false;
        _orb.enabled = false;
        _orbIcon.enabled = false;
    }

    public static Vector2 Bezier(Vector2 a, Vector2 c, Vector2 b, float t)
    {
        float u = 1f - t;
        return u * u * a + 2f * u * t * c + t * t * b;
    }

    // A new hex (or the same one again from its start): its art, then its place.
    private void Bind(Hex h, BellyFrame fr)
    {
        _hex = h;
        _tele = _art.Tele(h.Tele.Id);
        Place(h, fr);
        // Its orb, if any, picks the new icon up.
        NoFlight();
    }

    // Where its cells are drawn now: one block on the grid between waves, cell by cell on the items out in a fight.
    private void Place(Hex h, BellyFrame fr)
    {
        _boundFrame = fr.SpotsVersion;
        var art = _tele;
        float cs = fr.Cell;
        var scale = new Vector3(fr.ArtScale, fr.ArtScale, 1f);
        int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
        for (int i = 0; i < h.Cells.Count; i++)
        {
            var c = h.Cells[i];
            minX = Mathf.Min(minX, c.X); minY = Mathf.Min(minY, c.Y);
            maxX = Mathf.Max(maxX, c.X); maxY = Mathf.Max(maxY, c.Y);
        }
        int w = maxX - minX + 1, hh = maxY - minY + 1;
        float ax = fr.CellX(minX), ay = fr.CellY(minY);
        bool onGrid = fr.Fight <= 0f;
        var rect = onGrid && h.Cells.Count == w * hh ? art.Rect(w, hh) : null;
        _block = rect != null;
        _fill.enabled = _block;
        _border.enabled = _block;
        if (_block)
        {
            _fill.sprite = rect.Fill;
            _border.sprite = rect.Border;
            _fill.transform.localPosition = LogicalFrame.ToWorld(ax, ay);
            _border.transform.localPosition = LogicalFrame.ToWorld(ax, ay);
            _fill.transform.localScale = scale;
            _border.transform.localScale = scale;
        }
        _cells = _block ? 0 : Mathf.Min(h.Cells.Count, _cellFills.Length);
        if (!_block && h.Cells.Count > _cellFills.Length && !_warned)
        {
            _warned = true;
            Debug.LogWarning("[HexView] a hex covers " + h.Cells.Count + " cells, more than the view's " + _cellFills.Length);
        }
        // The centre: the block's, or the middle of the cells that show (in a fight, on the items); none, the slime's.
        float sx = 0f, sy = 0f, sc = 0f;
        int shown = 0;
        for (int i = 0; i < _cellFills.Length; i++)
        {
            bool on = i < _cells;
            var c = on ? h.Cells[i] : default;
            on = on && fr.InGrid(c.X, c.Y) && fr.SpotOn(c.X, c.Y);
            _cellFills[i].enabled = on;
            _cellBorders[i].enabled = on;
            if (!on) continue;
            float x = fr.SpotX(c.X, c.Y), y = fr.SpotY(c.X, c.Y), cell = fr.SpotCell(c.X, c.Y);
            var at = LogicalFrame.ToWorld(x, y);
            var size = new Vector3(cell / ItemView.BakedCell, cell / ItemView.BakedCell, 1f);
            _cellFills[i].sprite = art.CellFill;
            _cellBorders[i].sprite = art.CellBorder;
            _cellFills[i].transform.localPosition = at;
            _cellBorders[i].transform.localPosition = at;
            _cellFills[i].transform.localScale = size;
            _cellBorders[i].transform.localScale = size;
            sx += x + cell / 2f;
            sy += y + cell / 2f;
            sc += cell;
            shown++;
        }

        if (_block || onGrid)
        {
            _cx = ax + w * cs / 2f;
            _cy = ay + hh * cs / 2f;
        }
        else if (shown > 0)
        {
            _cx = sx / shown;
            _cy = sy / shown;
            cs = sc / shown;
        }
        else
        {
            _cx = fr.HeroX;
            _cy = fr.HeroMidY;
        }
        var centre = LogicalFrame.ToWorld(_cx, _cy);
        float rr = Mathf.Min(w * cs, hh * cs, cs * 2f) * 0.32f / RuneSpriteRadius;
        _rune.sprite = art.Rune;
        _rune.transform.localPosition = centre;
        _rune.transform.localScale = new Vector3(rr, rr, 1f);
        _icon.sprite = art.Icon;
        _icon.transform.localPosition = centre;
        _arc.widthMultiplier = LogicalFrame.Units(ArcWidth);
    }
}
