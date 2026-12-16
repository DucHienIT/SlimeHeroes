using UnityEngine;

// The corridor the slime stands at the near end of (demo: render.js drawCorridor + scenery.js). The static picture is a mesh of
// the demo's own quads, re-projected for the eye pan by the CorridorPan shader; the torch flames, gold twinkles,
// skull embers and dust motes are sprites moved here with the demo's time formulas. The demo's torch halos and
// crystal glows were dropped (too bright over the picture), and so was its gate mist.
// Every wave after the first starts with a walk to the next tunnel (the chapter's picture, every other one
// mirrored): a zoom cross-fade since 2026-12-16 (the user's call: the next tunnel growing out of the gate as a framed
// room read as cut and overlapping once the whole screen was corridor): the tunnel left pushes in toward its gate, and
// the next one fades in over it a little smaller than its size and goes on pushing in to it as the walk ends; both
// cover the screen all the way. A run starts with the same walk out of the dark (tunnel -1).
// Under the picture the floor goes on down to the screen's bottom (the theme's Near sprite; 2026-12-15, the third-person
// fight: the items float there round the slime), lit as painted in every phase (dimmed between waves until
// 2026-12-16). It zooms, mirrors and fades with its tunnel.
public class CorridorView : MonoBehaviour
{
    // Base sizes the Fx sprites were baked at (tools/mimic/bake/MANIFEST.md).
    private const float DotSpriteRadius = 16f;
    private const float TwinkleSpriteSize = 2f;

    private static readonly int PanId = Shader.PropertyToID("_Pan");
    private static readonly int BobId = Shader.PropertyToID("_Bob");
    private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
    private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
    private static readonly int ZoomId = Shader.PropertyToID("_Zoom");
    private static readonly int FlipId = Shader.PropertyToID("_Flip");
    private static readonly int EdgeId = Shader.PropertyToID("_Edge");
    private static readonly int ShadeId = Shader.PropertyToID("_Shade");

    private struct Mote
    {
        public float X;
        public float Y;
        public float R;
        public float Rise;
        public float P;
    }

    // One tunnel as drawn this frame: mirrored or not, zoomed about the gate, faded, darkened (0 = black).
    private struct Pose
    {
        public bool Flip;
        public float Zoom;
        public float Alpha;
        public float Shade;
    }

    [SerializeField] private CorridorTheme[] _themes;
    [SerializeField] private MeshRenderer _picture;
    // The next tunnel, over the picture while the Mimic walks there.
    [SerializeField] private MeshRenderer _next;
    // The near floor of the tunnel and of the next one (CorridorTheme.Near), over its picture.
    [SerializeField] private SpriteRenderer _near;
    [SerializeField] private SpriteRenderer _nearNext;
    [SerializeField] private MeshRenderer _lava;
    // One per torch of the tunnel, then one per torch of the next tunnel.
    [SerializeField] private SpriteRenderer[] _flames;
    [SerializeField] private SpriteRenderer[] _twinkles;
    [SerializeField] private SpriteRenderer[] _embers;
    [SerializeField] private SpriteRenderer[] _motes;
    // Tint for sprites whose colour is baked (flames, twinkles): only their alpha changes.
    [SerializeField] private Color _bakedTint;

    [Header("Torch flame (drawCorridor torches, R.torch)")]
    [SerializeField] private float _flameAmpA;
    [SerializeField] private float _flameFreqA;
    [SerializeField] private float _flameAmpB;
    [SerializeField] private float _flameFreqB;
    // Flicker value of flame frame 0 and the step between frames.
    [SerializeField] private float _flameFirst;
    [SerializeField] private float _flameStep;

    [Header("Lair lava (scenery.js lair)")]
    [SerializeField] private float _lavaAlphaBase;
    [SerializeField] private float _lavaAlphaAmp;
    [SerializeField] private float _lavaGlowBase;
    [SerializeField] private float _lavaGlowAmp;
    [SerializeField] private float _lavaGlowFreq;

    [Header("Dust motes (drawCorridor motes)")]
    [SerializeField] private float _moteAlpha;
    [SerializeField] private float _moteAlphaBase;
    [SerializeField] private float _moteAlphaAmp;
    [SerializeField] private float _moteRadiusMin;
    [SerializeField] private float _moteRadiusMax;
    [SerializeField] private float _moteRadiusMul;
    [SerializeField] private float _moteRiseMin;
    [SerializeField] private float _moteRiseMax;
    [SerializeField] private float _moteTop;
    [SerializeField] private float _moteBottom;
    [SerializeField] private float _moteSway;
    // Share of the eye pan the motes follow (they float right in front of the eyes).
    [SerializeField] private float _motePan;

    [Header("Near floor")]
    // Logical y of the near floor's top edge (its sprite's pivot): its feather lies over the picture's bottom.
    [SerializeField] private float _nearTop = 600f;
    // Its perspective factor for the eye pan: the picture's bottom row's (CorridorMesh uv1 there), so the seam holds.
    [SerializeField] private float _nearPan = 2.318f;

    [Header("Walk to the next tunnel")]
    // How far the tunnel left pushes in toward its gate by the walk's end.
    [SerializeField] private float _walkZoom = 1.8f;
    // The next tunnel fades in over it between these shares of the walk, at _walkFrom times its size, and pushes in
    // to its own size from there to the walk's end, so the way only ever goes forward (it settled down from 1.6 x for
    // a day: the room drew away and the slime read as walking backward). At most 6% under its size: the pictures and
    // the near floors have about 16 px to spare round the view then (40 at their own size).
    [SerializeField] private Vector2 _walkCross = new Vector2(0.4f, 0.6f);
    [SerializeField] private float _walkFrom = 0.94f;

    private MaterialPropertyBlock _pictureBlock;
    private MaterialPropertyBlock _nextBlock;
    private MaterialPropertyBlock _lavaBlock;
    private CorridorTheme _theme;
    private Mote[] _moteState;
    private float _width;

    public void Init(float frameWidth)
    {
        _pictureBlock = new MaterialPropertyBlock();
        _nextBlock = new MaterialPropertyBlock();
        _lavaBlock = new MaterialPropertyBlock();
        _width = frameWidth;
        _moteState = new Mote[_motes.Length];
        for (int i = 0; i < _moteState.Length; i++)
        {
            _moteState[i] = new Mote
            {
                X = Random.value * _width,
                Y = _moteTop + Random.value * (_moteBottom - _moteTop),
                R = Random.Range(_moteRadiusMin, _moteRadiusMax) * _moteRadiusMul,
                Rise = Random.Range(_moteRiseMin, _moteRiseMax),
                P = Random.value * 7f,
            };
        }
        ShowFirst(_motes, _motes.Length);
        _next.enabled = false;
        _nearNext.enabled = false;
        SetTheme(null);
    }

    // A chapter theme id ("dungeon", "mine", "tomb", "lair"); unknown ids fall back to the first theme.
    public void SetTheme(string id)
    {
        var theme = _themes[0];
        foreach (var t in _themes) if (t.Id == id) theme = t;
        if (theme == _theme) return;
        _theme = theme;
        _pictureBlock.SetTexture(MainTexId, theme.Corridor);
        _nextBlock.SetTexture(MainTexId, theme.Corridor);
        _near.sprite = theme.Near;
        _nearNext.sprite = theme.Near;
        bool lava = theme.Lava != null;
        _lava.enabled = lava;
        if (lava) _lavaBlock.SetTexture(MainTexId, theme.Lava);
        ShowFirst(_embers, theme.Embers.Length);
        ShowFirst(_twinkles, 0);
    }

    // to: the tunnel the slime stands in (the run's first is 0). walk below 1: how far it is on its way there from
    // the tunnel `from` (below 0: the dark outside, at the start of a run).
    public void Tick(in FieldFrame f, int from, int to, float walk)
    {
        var th = _theme;
        float t = f.T;
        float pan = -f.CamX * f.R.Fpv.Kx;
        bool walking = walk < 1f;
        bool dark = walking && from < 0;
        // Exponential, so the speed into the gate feels even; eased at both ends.
        float zoom = walking ? Mathf.Pow(_walkZoom, Mathf.SmoothStep(0f, 1f, walk)) : 1f;
        float cross = walking ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_walkCross.x, _walkCross.y, walk)) : 1f;
        float settle = walking ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_walkCross.x, 1f, walk)) : 1f;
        var here = new Pose { Flip = Mirrored(walking ? from : to), Zoom = zoom, Alpha = 1f, Shade = dark ? 0f : 1f };
        var next = new Pose { Flip = Mirrored(to), Zoom = Mathf.Lerp(_walkFrom, 1f, settle), Alpha = cross, Shade = 1f };
        // Each zooms about its own gate (the next one is at its own size when the walk ends).
        var gate = th.Gate;
        if (here.Flip) gate.x = LogicalFrame.Width - gate.x;
        var nextGate = th.Gate;
        if (next.Flip) nextGate.x = LogicalFrame.Width - nextGate.x;
        // The sprites over the pictures (flames, the near floor's own order aside) fade out as the next tunnel comes in.
        var hereSprites = here;
        hereSprites.Alpha = 1f - cross;
        if (!walking) hereSprites.Alpha = 1f;

        Picture(_picture, _pictureBlock, here, gate, pan, f.Bob, Vector2.zero);
        if (_next.enabled != walking) _next.enabled = walking;
        if (walking) Picture(_next, _nextBlock, next, nextGate, pan, f.Bob, Vector2.zero);
        Near(_near, here, gate, pan, f.Bob, _bakedTint);
        FieldSpace.Show(_nearNext, walking && _nearNext.sprite != null);
        if (walking) Near(_nearNext, next, nextGate, pan, f.Bob, _bakedTint);
        if (_lava.enabled)
        {
            float glow = _lavaGlowBase + _lavaGlowAmp * Mathf.Sin(t * _lavaGlowFreq);
            var lava = here;
            lava.Alpha = _lavaAlphaBase + _lavaAlphaAmp * glow;
            Picture(_lava, _lavaBlock, lava, gate, pan, f.Bob, Vector2.zero);
        }

        int n = th.Torches.Length;
        for (int i = 0; i < _flames.Length; i++)
        {
            bool ours = !dark && i < n, theirs = walking && i >= n && i < 2 * n;
            FieldSpace.Show(_flames[i], ours || theirs);
            if (ours) DrawFlame(th, th.Torches[i], _flames[i], hereSprites, gate, t, pan, f.Bob);
            else if (theirs) DrawFlame(th, th.Torches[i - n], _flames[i], next, nextGate, t, pan, f.Bob);
        }

        // Twinkles and embers go with the tunnel being left, then from halfway with the next one, faded across.
        bool late = walking && walk >= 0.5f;
        var deco = late ? next : here;
        var decoGate = late ? nextGate : gate;
        deco.Alpha = !walking ? 1f : dark && walk < 0.5f ? 0f : Mathf.Abs(1f - 2f * walk);
        for (int i = 0; i < _twinkles.Length; i++)
        {
            var r = _twinkles[i];
            bool on = i < th.Twinkles.Length && Mathf.Sin(t * th.Twinkles[i].Freq + th.Twinkles[i].Phase) > th.Twinkles[i].Threshold;
            FieldSpace.Show(r, on);
            if (!on) continue;
            var w = th.Twinkles[i];
            r.transform.localPosition = Place(deco, decoGate, w.At.x, w.At.y, w.S, pan, f.Bob);
            r.transform.localScale = FieldSpace.Scale(w.S / TwinkleSpriteSize * deco.Zoom);
            FieldSpace.Tint(r, _bakedTint, (1f - w.Fog) * deco.Alpha);
        }
        for (int i = 0; i < th.Embers.Length && i < _embers.Length; i++)
        {
            var e = th.Embers[i];
            var r = _embers[i];
            r.transform.localPosition = Place(deco, decoGate, e.At.x, e.At.y, e.S, pan, f.Bob);
            r.transform.localScale = FieldSpace.Scale(e.R / DotSpriteRadius * deco.Zoom);
            FieldSpace.Tint(r, th.EmberColor, (e.AlphaBase + e.AlphaAmp * Mathf.Sin(t * e.Freq + e.Phase)) * (1f - e.Fog) * deco.Alpha);
        }
        DrawMotes(th, f);
    }

    private static bool Mirrored(int tunnel) => tunnel > 0 && (tunnel & 1) == 1;

    // A spot of a tunnel picture (logical px at camX = 0, s its perspective factor) as drawn in the pose: mirrored,
    // zoomed about the gate, then panned and bobbed like the picture in CorridorPan.
    private static Vector3 Place(in Pose p, Vector2 gate, float x, float y, float s, float pan, float bob)
    {
        if (p.Flip) x = LogicalFrame.Width - x;
        return FieldSpace.Screen(gate.x + (x - gate.x) * p.Zoom + pan * s, gate.y + (y - gate.y) * p.Zoom + bob);
    }

    private static void Picture(MeshRenderer r, MaterialPropertyBlock b, in Pose p, Vector2 gate, float pan, float bob, Vector2 edge)
    {
        var at = FieldSpace.Screen(gate.x, gate.y);
        b.SetVector(ZoomId, new Vector4(p.Zoom, at.x, at.y, 0f));
        b.SetFloat(FlipId, p.Flip ? 1f : 0f);
        b.SetVector(EdgeId, edge);
        b.SetFloat(PanId, pan / LogicalFrame.PixelsPerUnit);
        b.SetFloat(BobId, -bob / LogicalFrame.PixelsPerUnit);
        b.SetFloat(AlphaId, p.Alpha);
        b.SetFloat(ShadeId, p.Shade);
        r.SetPropertyBlock(b);
    }

    // The near floor in a tunnel's pose: its top on _nearTop, zoomed about the gate with the picture, mirrored with it,
    // panned as the picture's bottom row, faded and darkened with it.
    private void Near(SpriteRenderer r, in Pose p, Vector2 gate, float pan, float bob, Color tint)
    {
        if (r.sprite == null) { FieldSpace.Show(r, false); return; }
        FieldSpace.Show(r, true);
        r.transform.localPosition = Place(p, gate, LogicalFrame.Width / 2f, _nearTop, _nearPan, pan, bob);
        r.transform.localScale = FieldSpace.Scale(p.Zoom);
        if (r.flipX != p.Flip) r.flipX = p.Flip;
        tint.r *= p.Shade;
        tint.g *= p.Shade;
        tint.b *= p.Shade;
        FieldSpace.Tint(r, tint, p.Alpha);
    }

    private void DrawFlame(CorridorTheme th, in CorridorTheme.Torch tc, SpriteRenderer flame, in Pose p, Vector2 gate, float t, float pan, float bob)
    {
        float fl = _flameAmpA * Mathf.Sin(t * _flameFreqA + tc.FlamePhaseX + tc.FlamePhaseY) + _flameAmpB * Mathf.Sin(t * _flameFreqB + tc.FlamePhaseY);
        int frame = Mathf.Clamp(Mathf.RoundToInt((fl - _flameFirst) / _flameStep), 0, th.Flames.Length - 1);
        FieldSpace.Use(flame, th.Flames[frame]);
        if (flame.flipX != p.Flip) flame.flipX = p.Flip;
        flame.transform.localPosition = Place(p, gate, tc.At.x, tc.FlameY, tc.S, pan, bob);
        flame.transform.localScale = FieldSpace.Scale(tc.Scale * p.Zoom);
        FieldSpace.Tint(flame, _bakedTint, p.Alpha);
    }

    private void DrawMotes(CorridorTheme th, in FieldFrame f)
    {
        float dt = f.Dt;
        for (int i = 0; i < _moteState.Length; i++)
        {
            ref var m = ref _moteState[i];
            m.Y -= m.Rise * dt;
            m.P += dt;
            if (m.Y < _moteTop)
            {
                m.Y = _moteBottom;
                m.X = Random.value * _width;
            }
            var r = _motes[i];
            r.transform.localPosition = FieldSpace.Screen(m.X + Mathf.Sin(m.P) * _moteSway - f.CamX * _motePan, m.Y);
            r.transform.localScale = FieldSpace.Scale(m.R / DotSpriteRadius);
            FieldSpace.Tint(r, th.MoteColor, _moteAlpha * Mathf.Max(0f, _moteAlphaBase + _moteAlphaAmp * Mathf.Sin(m.P * 2f)));
        }
    }

    private static void ShowFirst(SpriteRenderer[] rs, int n)
    {
        for (int i = 0; i < rs.Length; i++) FieldSpace.Show(rs[i], i < n);
    }
}
