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
// A road map (a theme with props, 2026-12-16, the user's call: "like an adventure: the road and what is far away stay,
// only the scenery on both sides changes, as if walking on"): the picture is the road and its landmark with nothing by
// the sides and never zooms or mirrors; the theme's props stand along both sides of the road in perspective, picked
// and spaced by a hash of their place on an endless road, and each walk moves the eyes _walkLength further along it,
// so the props come toward the slime, slide out past the screen's sides, and new ones fade in far away.
public class CorridorView : MonoBehaviour
{
    // Base sizes the Fx sprites were baked at (tools/mimic/bake/MANIFEST.md).
    private const float DotSpriteRadius = 16f;
    private const float TwinkleSpriteSize = 2f;
    // Fx/enemy_shadow's width at scale 1 (logical px; 202 px at PPU 200).
    private const float ShadowSpriteWidth = 101f;

    private static readonly int PanId = Shader.PropertyToID("_Pan");
    private static readonly int BobId = Shader.PropertyToID("_Bob");
    private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
    private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
    private static readonly int ZoomId = Shader.PropertyToID("_Zoom");
    private static readonly int FlipId = Shader.PropertyToID("_Flip");
    private static readonly int EdgeId = Shader.PropertyToID("_Edge");
    private static readonly int ShadeId = Shader.PropertyToID("_Shade");
    private static readonly int RoadTexId = Shader.PropertyToID("_RoadTex");
    private static readonly int SideTexId = Shader.PropertyToID("_SideTex");
    private static readonly int RectId = Shader.PropertyToID("_Rect");
    private static readonly int HorizonId = Shader.PropertyToID("_Horizon");
    private static readonly int CrestId = Shader.PropertyToID("_Crest");
    private static readonly int CrestSoftId = Shader.PropertyToID("_CrestSoft");
    private static readonly int HcId = Shader.PropertyToID("_Hc");
    private static readonly int DepthId = Shader.PropertyToID("_Depth");
    private static readonly int CamXId = Shader.PropertyToID("_CamX");
    private static readonly int RoadId = Shader.PropertyToID("_Road");
    private static readonly int RoadHalfId = Shader.PropertyToID("_RoadHalf");
    private static readonly int EdgeSoftId = Shader.PropertyToID("_EdgeSoft");
    private static readonly int EdgeDarkId = Shader.PropertyToID("_EdgeDark");
    private static readonly int RoadTileId = Shader.PropertyToID("_RoadTile");
    private static readonly int SideTileId = Shader.PropertyToID("_SideTile");
    private static readonly int VignetteId = Shader.PropertyToID("_Vignette");
    private static readonly int TintId = Shader.PropertyToID("_Tint");
    private static readonly int HazeId = Shader.PropertyToID("_Haze");
    private static readonly int HazeFromId = Shader.PropertyToID("_HazeFrom");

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

    [Header("Road maps: the roadside props (CorridorTheme.Props)")]
    // A pool: one renderer per prop on screen, and its shadow.
    [SerializeField] private SpriteRenderer[] _props;
    [SerializeField] private SpriteRenderer[] _propShadows;
    // How far one walk goes along the road (ground depth units), and the share of the walk it speeds up over at the
    // start and slows down over at the end: in between it walks at an even pace, like the reference.
    [SerializeField] private float _walkLength;
    [SerializeField] private float _walkRamp;
    // The gap between two props of a lane on one side (ground depth units): x by the road, y the tree line.
    [SerializeField] private Vector2 _laneGap;
    // A share of the gap each prop is moved by at random, either way.
    [SerializeField] private float _propJitter;
    // Nearer than this depth a prop is dropped (it has slid out past the screen's side long before).
    [SerializeField] private float _propNear;
    // Beyond the crest (the road's far end) a prop rises from behind it over this much depth: hidden under the ground
    // at the far end of it, its base on the crest at the near end. No fade.
    [SerializeField] private float _riseDepth;
    // Its shadow on the ground: as wide as this share of the prop, this much of the shadow sprite's alpha.
    [SerializeField] private float _propShadowWidth;
    [SerializeField] private float _propShadowAlpha;

    [Header("Road maps: the floor (Mimic/RoadGround)")]
    // A quad over _groundRect (logical px: x min, y min, x max, y max), from over the crest past any screen's bottom.
    [SerializeField] private MeshRenderer _ground;
    [SerializeField] private Vector4 _groundRect;
    // How much deeper than the sim's the ground's depth runs (z = this * F * Hgt / (Y - horizon)): the floor near the
    // bottom of the screen less stretched.
    [SerializeField] private float _groundDepth;
    // The crest's blend into the picture (logical px), the road edge's blend (sim units) and how dark its line is.
    [SerializeField] private float _crestSoft;
    [SerializeField] private float _edgeSoft;
    [SerializeField] private float _edgeDark;
    // Darker toward the bottom (from y, full at y, amount) and toward the sides (amount), like the near floors.
    [SerializeField] private Vector4 _groundVignette;
    // The haze toward the crest starts at this share of the crest's depth.
    [SerializeField] private float _hazeFrom;

    private MaterialPropertyBlock _pictureBlock;
    private MaterialPropertyBlock _nextBlock;
    private MaterialPropertyBlock _lavaBlock;
    private MaterialPropertyBlock _groundBlock;
    private CorridorTheme _theme;
    // The theme's props of each lane (indices into Props), so a lane picks among its own.
    private readonly int[][] _lane = { new int[16], new int[16] };
    private readonly int[] _laneCount = new int[2];
    private Mote[] _moteState;
    private float _width;

    public void Init(float frameWidth)
    {
        _pictureBlock = new MaterialPropertyBlock();
        _nextBlock = new MaterialPropertyBlock();
        _lavaBlock = new MaterialPropertyBlock();
        _groundBlock = new MaterialPropertyBlock();
        _width = frameWidth;
        var g = _groundRect;
        _ground.transform.localPosition = FieldSpace.Screen((g.x + g.z) / 2f, (g.y + g.w) / 2f);
        _ground.transform.localScale = new Vector3((g.z - g.x) / LogicalFrame.PixelsPerUnit, (g.w - g.y) / LogicalFrame.PixelsPerUnit, 1f);
        _groundBlock.SetVector(RectId, g);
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
        ShowFirst(_props, 0);
        ShowFirst(_propShadows, 0);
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
        _laneCount[0] = _laneCount[1] = 0;
        var props = theme.Props;
        for (int i = 0; i < props.Length; i++)
        {
            int lane = Mathf.Clamp(props[i].Lane, 0, 1);
            if (_laneCount[lane] < _lane[lane].Length) _lane[lane][_laneCount[lane]++] = i;
        }
        bool road = props.Length > 0 && theme.GroundRoad != null;
        _ground.enabled = road;
        if (road)
        {
            _groundBlock.SetTexture(RoadTexId, theme.GroundRoad);
            _groundBlock.SetTexture(SideTexId, theme.GroundSide != null ? theme.GroundSide : theme.GroundRoad);
            _groundBlock.SetFloat(RoadTileId, theme.RoadTile);
            _groundBlock.SetFloat(SideTileId, theme.SideTile);
            _groundBlock.SetColor(TintId, theme.GroundTint);
            _groundBlock.SetColor(HazeId, theme.GroundHaze);
        }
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
        bool road = th.Props.Length > 0;
        float ease = Mathf.SmoothStep(0f, 1f, walk);
        // A road map's walk is all in its props: one picture, never zoomed or mirrored, out of the dark at a run's start.
        bool twoTunnels = walking && !road;
        // Exponential, so the speed into the gate feels even; eased at both ends.
        float zoom = twoTunnels ? Mathf.Pow(_walkZoom, ease) : 1f;
        float cross = twoTunnels ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_walkCross.x, _walkCross.y, walk)) : 1f;
        float settle = twoTunnels ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_walkCross.x, 1f, walk)) : 1f;
        float shade = !dark ? 1f : road ? ease : 0f;
        var here = new Pose { Flip = !road && Mirrored(walking ? from : to), Zoom = zoom, Alpha = 1f, Shade = shade };
        var next = new Pose { Flip = Mirrored(to), Zoom = Mathf.Lerp(_walkFrom, 1f, settle), Alpha = cross, Shade = 1f };
        // Each zooms about its own gate (the next one is at its own size when the walk ends).
        var gate = th.Gate;
        if (here.Flip) gate.x = LogicalFrame.Width - gate.x;
        var nextGate = th.Gate;
        if (next.Flip) nextGate.x = LogicalFrame.Width - nextGate.x;
        // The sprites over the pictures (flames, the near floor's own order aside) fade out as the next tunnel comes in.
        var hereSprites = here;
        hereSprites.Alpha = 1f - cross;
        if (!twoTunnels) hereSprites.Alpha = shade;

        Picture(_picture, _pictureBlock, here, gate, pan, f.Bob, Vector2.zero);
        if (_next.enabled != twoTunnels) _next.enabled = twoTunnels;
        if (twoTunnels) Picture(_next, _nextBlock, next, nextGate, pan, f.Bob, Vector2.zero);
        // A road map's own floor (RoadGround) covers the picture's from the crest down, near floor and all.
        if (road && _ground.enabled) FieldSpace.Show(_near, false);
        else Near(_near, here, gate, pan, f.Bob, _bakedTint);
        FieldSpace.Show(_nearNext, twoTunnels && _nearNext.sprite != null);
        if (twoTunnels) Near(_nearNext, next, nextGate, pan, f.Bob, _bakedTint);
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
            bool ours = (!dark || road) && i < n, theirs = twoTunnels && i >= n && i < 2 * n;
            FieldSpace.Show(_flames[i], ours || theirs);
            if (ours) DrawFlame(th, th.Torches[i], _flames[i], hereSprites, gate, t, pan, f.Bob);
            else if (theirs) DrawFlame(th, th.Torches[i - n], _flames[i], next, nextGate, t, pan, f.Bob);
        }

        // Twinkles and embers go with the tunnel being left, then from halfway with the next one, faded across.
        bool late = twoTunnels && walk >= 0.5f;
        var deco = late ? next : here;
        var decoGate = late ? nextGate : gate;
        deco.Alpha = !twoTunnels ? shade : dark && walk < 0.5f ? 0f : Mathf.Abs(1f - 2f * walk);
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
        // On a road map the eyes stand _walkLength further along the road each tunnel (a run's first walk comes from -1).
        if (road)
        {
            var cam = RoadCamera(f);
            float walked = Mathf.LerpUnclamped(from, to, walking ? Even(walk, _walkRamp) : 1f) * _walkLength;
            if (_ground.enabled) DrawGround(f, cam, walked, shade);
            DrawProps(th, f, cam, walked, shade);
        }
        else DrawProps(th, f, default, 0f, shade);
        DrawMotes(th, f);
    }

    // The road maps' ground camera, shared by the floor (RoadGround) and the props so they move as one: the sim floor's
    // vanishing point (360, H0 + bob) and its lines across (x = (X - 360) * Hc / (Y - horizon) + 360 + camX), so the
    // road lies where the painted one did; depth z = Depth / (Y - horizon), _groundDepth times the sim's (less stretch
    // near the screen's bottom). The crest is the gate line: the road's far end, where the ground starts.
    private struct RoadCam
    {
        public float Horizon;
        public float Crest;
        public float Hc;
        public float Depth;
        public float CrestZ;
    }

    private RoadCam RoadCamera(in FieldFrame f)
    {
        var p = f.R.Fpv;
        var l = f.R.Layout;
        float gateS = p.F / (l.MouthY + p.Near - l.GateY + p.D0);
        var c = new RoadCam { Horizon = p.H0 + f.Bob, Hc = p.Hgt / p.Kx, Depth = _groundDepth * p.F * p.Hgt };
        c.Crest = c.Horizon + p.Hgt * gateS;
        c.CrestZ = c.Depth / (p.Hgt * gateS);
        return c;
    }

    // The floor of a road map, `walked` sim units along the road (the shader does the rest per pixel).
    private void DrawGround(in FieldFrame f, in RoadCam c, float walked, float shade)
    {
        var b = _groundBlock;
        b.SetFloat(HorizonId, c.Horizon);
        b.SetFloat(CrestId, c.Crest);
        b.SetFloat(CrestSoftId, _crestSoft);
        b.SetFloat(HcId, c.Hc);
        b.SetFloat(DepthId, c.Depth);
        b.SetFloat(CamXId, f.CamX);
        b.SetFloat(RoadId, walked);
        b.SetFloat(RoadHalfId, RoadHalf(f));
        b.SetFloat(EdgeSoftId, _edgeSoft);
        b.SetFloat(EdgeDarkId, _edgeDark);
        b.SetVector(VignetteId, _groundVignette);
        b.SetFloat(HazeFromId, _hazeFrom);
        b.SetFloat(ShadeId, shade);
        _ground.SetPropertyBlock(b);
    }

    // Half the road's width (sim units): the theme's, or the whole floor's.
    private float RoadHalf(in FieldFrame f) => _theme.RoadHalf > 0f ? _theme.RoadHalf : f.R.Layout.W / 2f;

    // A walk's share 0..1 -> the share of the way walked: speeding up over `ramp`, an even pace, slowing down over `ramp`.
    private static float Even(float t, float ramp)
    {
        if (ramp <= 0f) return t;
        float v = 1f / (1f - ramp);
        if (t < ramp) return 0.5f * v * t * t / ramp;
        if (t > 1f - ramp) return 1f - 0.5f * v * (1f - t) * (1f - t) / ramp;
        return v * (t - ramp / 2f);
    }

    // The roadside props of a road map, `walked` along the road, in two lanes a side: the things right by the road
    // (lane 0) and the tall ones further out (lane 1, the tree line), each lane with its own gap. Prop k of a lane and
    // side stands (k + jitter) * gap along the road, so at depth (that - walked); which of the lane's props, how far out
    // from the road's edge it stands and whether it is mirrored come from a hash of (k, side, lane), so a tunnel always
    // shows the same ones and a resumed run needs nothing saved. They stand on the floor in the ground's camera, so they
    // go past with it; beyond the crest one rises from behind it (drawn under the floor, Corridor + 10..39), nearer it
    // stands on the floor over its shadow (CorridorAnimated + 11..49, far to near: always under the foes). No fade.
    private void DrawProps(CorridorTheme th, in FieldFrame f, in RoadCam c, float walked, float shade)
    {
        var props = th.Props;
        int used = 0;
        if (props.Length > 0)
        {
            float far = c.CrestZ + _riseDepth;
            float w = f.R.Layout.W;
            float kx = f.R.Fpv.Kx;
            float edge = RoadHalf(f);
            var tint = _bakedTint;
            tint.r *= shade;
            tint.g *= shade;
            tint.b *= shade;
            for (int lane = 0; lane < 2; lane++)
            {
                int count = _laneCount[lane];
                if (count == 0) continue;
                float gap = lane == 0 ? _laneGap.x : _laneGap.y;
                int k0 = Mathf.FloorToInt((walked + _propNear) / gap) - 1;
                int k1 = Mathf.CeilToInt((walked + far) / gap) + 1;
                for (int side = 0; side < 2; side++)
                {
                    for (int k = k0; k <= k1 && used < _props.Length; k++)
                    {
                        uint h = Hash(k, side + 2 * lane);
                        float z = (k + (Unit(h, 0) - 0.5f) * 2f * _propJitter) * gap - walked;
                        if (z < _propNear || z >= far) continue;
                        var prop = props[_lane[lane][(int)(h % (uint)count)]];
                        if (prop.Sprite == null) continue;
                        float away = edge + Mathf.Lerp(prop.Out.x, prop.Out.y, Unit(h, 1));
                        // Logical px a sim unit across at that depth (the sim's s * Kx where the floor is at that row).
                        float across = c.Depth / (z * c.Hc);
                        float k2 = prop.Height * across / kx / prop.Sprite.rect.height;
                        float x = w / 2f + ((side == 0 ? -away : away) - f.CamX) * across;
                        float half = prop.Sprite.rect.width * k2 / 2f;
                        if (x + half < -40f || x - half > w + 40f) continue;
                        bool beyond = z > c.CrestZ;
                        float y = beyond ? c.Crest + (z - c.CrestZ) / _riseDepth * prop.Sprite.rect.height * k2 : c.Horizon + c.Depth / z;
                        var r = _props[used];
                        FieldSpace.Show(r, true);
                        FieldSpace.Use(r, prop.Sprite);
                        bool flip = ((h >> 16) & 1u) == 1u;
                        if (r.flipX != flip) r.flipX = flip;
                        r.sortingOrder = beyond
                            ? FieldSpace.Order(SortingBand.Corridor + 10, Mathf.RoundToInt((far - z) / _riseDepth * 29f), 30)
                            : FieldSpace.Order(SortingBand.CorridorAnimated + 11, Mathf.RoundToInt((c.CrestZ - z) / (c.CrestZ - _propNear) * 38f), 39);
                        r.transform.localPosition = FieldSpace.Screen(x, y);
                        r.transform.localScale = FieldSpace.Scale(k2);
                        FieldSpace.Tint(r, tint, 1f);
                        var sh = _propShadows[used];
                        FieldSpace.Show(sh, !beyond);
                        if (!beyond)
                        {
                            sh.transform.localPosition = FieldSpace.Screen(x, y);
                            sh.transform.localScale = FieldSpace.Scale(prop.Sprite.rect.width * k2 * _propShadowWidth / ShadowSpriteWidth);
                            FieldSpace.Tint(sh, tint, _propShadowAlpha);
                        }
                        used++;
                    }
                }
            }
        }
        for (int i = used; i < _props.Length; i++)
        {
            FieldSpace.Show(_props[i], false);
            FieldSpace.Show(_propShadows[i], false);
        }
    }

    // Integer hash of a prop's place (k along the road, side 0 left / 1 right).
    private static uint Hash(int k, int side)
    {
        unchecked
        {
            uint h = (uint)k * 0x9E3779B1u ^ (uint)(side + 1) * 0x85EBCA77u;
            h ^= h >> 15;
            h *= 0x2C1B3C6Du;
            h ^= h >> 12;
            h *= 0x297A2D39u;
            h ^= h >> 15;
            return h;
        }
    }

    // Byte i of the hash as 0..1.
    private static float Unit(uint h, int i) => ((h >> (i * 8)) & 0xFFu) / 255f;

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
