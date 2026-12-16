using UnityEngine;

// The corridor and everything in it (demo: render.js draw() between clipView and drawJaws, plus drawTexts): the
// corridor, fire pools, floor loot, foes, shots, field fx, the slime hero at its near end, and the floating texts.
// One LateUpdate draws every layer in the demo's order. It also decides where the eyes look (camX, bob) and
// writes it to FpvEye for everything else that projects into the corridor.
// Runs after FeedbackRouter so the fx it dispatched this frame are drawn this frame.
[DefaultExecutionOrder(100)]
public class FieldView : MonoBehaviour
{
    [SerializeField] private MimicGameManager _game;
    [SerializeField] private FeedbackRouter _router;
    [SerializeField] private FpvEye _eye;
    [SerializeField] private MimicPalette _palette;
    [SerializeField] private IconCatalog _icons;

    [Header("Layers, in draw order")]
    [SerializeField] private CorridorView _corridor;
    [SerializeField] private ZoneLayer _zones;
    [SerializeField] private LootLayer _loot;
    [SerializeField] private FoeLayer _foes;
    [SerializeField] private ShotLayer _shots;
    [SerializeField] private FieldFx _fx;
    [SerializeField] private SlimeView _hero;
    [SerializeField] private FloatTextLayer _texts;

    [Header("Icons (IconCatalog keys)")]
    [SerializeField] private string _bombIcon;
    [SerializeField] private string _coinIcon;

    [Header("Eyes (demo R.tick)")]
    // The eyes follow the nearest foe that is through the gate by this much.
    [SerializeField] private float _gateMargin;
    [SerializeField] private float _glanceClamp;
    [SerializeField] private float _glanceRate;
    [SerializeField] private float _idleSway;
    [SerializeField] private float _idleSwayFreq;
    [SerializeField] private float _bobAmp;
    [SerializeField] private float _bobFreq;
    // On the walk to the next tunnel the eyes look ahead, and the view dips this far (logical px) at each hop.
    [SerializeField] private int _walkHops;
    [SerializeField] private float _walkDip;

    [Header("Arrival (a run starts with a walk out of the dark)")]
    [SerializeField] private float _arriveTime;

    // The corridor's view (HudH down to the screen's bottom), world space, for the Mimic/FieldSprite shader (it follows
    // the screen shake).
    private static readonly int FieldClipId = Shader.PropertyToID("_FieldClip");

    private static readonly FxKind[] Kinds =
    {
        FxKind.Burst, FxKind.Chomp, FxKind.Slash, FxKind.Blast, FxKind.Bolt, FxKind.Beam, FxKind.Burp, FxKind.Float,
    };

    private FxHandler _onFeedback;
    private RunManager _run;
    private ChapterDef _chapter;
    private float _lastTime;
    private float _camX;
    private float _bob;
    private RunPhase _phase;
    // Share of the arrival done (1: none playing).
    private float _arrive = 1f;

    private void Awake()
    {
        if (_game == null || _router == null || _eye == null)
        {
            Debug.LogError("[Field] FieldView needs MimicGameManager, FeedbackRouter and FpvEye wired on the scene instance");
            enabled = false;
            return;
        }
        _onFeedback = OnFeedback;
        Init();
    }

    private void Init()
    {
        var icons = new FieldIcons(_icons, _bombIcon, _coinIcon);
        _corridor.Init(LogicalFrame.Width);
        _loot.Init(icons);
        _foes.Init(icons, _palette);
        _shots.Init(icons);
        _fx.Init();
        _texts.Init(icons);
    }

    private void OnEnable()
    {
        if (_router == null) return;
        foreach (var k in Kinds) _router.Subscribe(k, _onFeedback);
    }

    private void OnDisable()
    {
        if (_router == null) return;
        foreach (var k in Kinds) _router.Unsubscribe(k, _onFeedback);
    }

    private void Start() => Bind(_game.Run);

    private void Bind(RunManager run)
    {
        _run = run;
        _lastTime = run.Time;
    }

    private void LateUpdate()
    {
        if (_run != null) Draw(Time.deltaTime);
    }

    private void Draw(float dt)
    {
        var run = _run;
        var rules = run.Data.Rules;
        float simDt = Mathf.Max(0f, run.Time - _lastTime);
        _lastTime = run.Time;
        var combat = run.Combat;
        Arrive(run.Phase, dt);
        // The walk waits for the slime's way into the fight (RunManager.DeployT): the tunnel left stays whole until then.
        bool walkOn = run.Phase == RunPhase.Fight && run.WalkT > 0f;
        float walk = walkOn ? 1f - run.WalkT / rules.Combat.WalkTime : _arrive;
        bool deploying = run.Phase == RunPhase.Fight && run.DeployT > 0f;
        int to = Tunnel(run), from = walkOn ? to - 1 : -1;
        var frame = _game.BellyFrame;
        Clip(rules, frame != null ? frame.Bottom : rules.Layout.H);
        // The slime comes down the screen for the fight as the items fly out (BellyView, BellyFrame.Fight), in a hop,
        // growing, and the floor is drawn longer with it (FpvProjection.Project).
        float fight = frame != null ? frame.Fight : 0f;
        float drop = frame != null ? frame.HeroDrop : 0f;
        float grow = frame != null ? frame.HeroScale : 1f;
        Look(rules, combat, run.Time, dt, walk, drop);
        var f = new FieldFrame(rules, run.Time, simDt, dt, _camX, _bob, drop);

        if (run.Chapter != _chapter)
        {
            _chapter = run.Chapter;
            _corridor.SetTheme(_chapter?.Theme);
        }
        _corridor.Tick(f, from, to, walk);
        _zones.Tick(f, combat.Zones);
        _loot.Tick(f, combat.Floor, _zones.Band, run.Phase == RunPhase.Prep ? BellyLayout.Shelved(combat.Floor.Count) : 0);
        _foes.Tick(f, combat.Enemies, combat.HexesOnBelly);
        _shots.Tick(f, combat.Shots);
        _fx.Tick(f);
        _hero.Tick(f, _fx.Bite(), run.MouthOpen, run.HurtFlash, deploying ? 1f : walk, _walkHops, Mathf.Sin(fight * Mathf.PI), grow);
        _texts.Tick(f);
    }

    // Down to the screen's bottom (2026-12-15: the corridor's floor goes on under the slime, where the items float in a
    // fight; Fpv.ViewBot before), so the near floor and the shots leaving the items show there.
    private void Clip(Rules rules, float bottom)
    {
        var lo = transform.TransformPoint(LogicalFrame.ToWorld(0f, bottom));
        var hi = transform.TransformPoint(LogicalFrame.ToWorld(rules.Layout.W, rules.Layout.HudH));
        Shader.SetGlobalVector(FieldClipId, new Vector4(lo.x, lo.y, hi.x, hi.y));
    }

    // A run starting (from the menu, or Play again) hops into its tunnel out of the dark, the PLAY dive's other
    // half (DiveCurtain). Leaving the prep phase before it ends (a quick FIGHT) cuts it short.
    private void Arrive(RunPhase phase, float dt)
    {
        if (phase == RunPhase.Prep && (_phase == RunPhase.Menu || _phase == RunPhase.Over)) _arrive = 0f;
        else if (phase != RunPhase.Prep) _arrive = 1f;
        _phase = phase;
        if (_arrive < 1f) _arrive = Mathf.Min(1f, _arrive + dt / _arriveTime);
        _game.Arriving = _arrive < 1f;
    }

    // The tunnel the slime stands in: the first, then one more at the FIGHT press of every later wave
    // (RunManager.WalkT). After a won wave it is still the one the wave was fought in.
    private static int Tunnel(RunManager run)
    {
        // A won chapter wave has been counted already (Wave is the next one).
        bool fought = run.Phase == RunPhase.Fight || run.Phase == RunPhase.Over && !run.Win;
        return Mathf.Max(0, fought ? run.Wave : run.Wave - 1);
    }

    // The sideways glance follows the nearest foe through the gate; with none, the eyes drift. Plus the head bob,
    // and the hops of a walk to the next tunnel (walk below 1), strongest halfway. The floor's drop goes with them.
    private void Look(Rules rules, BattleManager combat, float t, float dt, float walk, float drop)
    {
        Enemy near = null;
        float minY = rules.Layout.GateY + _gateMargin;
        var es = combat.Enemies;
        for (int i = 0; i < es.Count; i++)
        {
            var e = es[i];
            if (!e.Dead && e.Y > minY && (near == null || e.Y > near.Y)) near = e;
        }
        bool walking = walk < 1f;
        float target = walking ? 0f
            : near != null ? Mathf.Clamp((near.X - rules.Layout.W / 2f) * rules.Fpv.CamFollow, -_glanceClamp, _glanceClamp)
            : Mathf.Sin(t * _idleSwayFreq) * _idleSway;
        _camX = Mathf.Lerp(_camX, target, Mathf.Min(1f, dt * _glanceRate));
        _bob = Mathf.Sin(t * _bobFreq) * _bobAmp;
        if (walking) _bob -= Mathf.Abs(Mathf.Sin(walk * _walkHops * Mathf.PI)) * Mathf.Sin(walk * Mathf.PI) * _walkDip;
        _eye.Set(_camX, _bob, drop);
    }

    private void OnFeedback(in FxEvent e)
    {
        switch (e.Kind)
        {
            case FxKind.Burst: _fx.Burst(e, Colour(e)); break;
            case FxKind.Chomp: _fx.Chomp(e); break;
            case FxKind.Slash: _fx.Slash(e); break;
            case FxKind.Blast: _fx.Blast(e, Colour(e)); break;
            case FxKind.Bolt: _fx.Bolt(e); break;
            case FxKind.Beam: _fx.Beam(e, Colour(e)); break;
            case FxKind.Burp: _hero.Burp(); break;
            case FxKind.Float: _texts.Spawn(e, Colour(e)); break;
        }
    }

    private Color Colour(in FxEvent e) => _palette.Resolve(e, _run.Data.Tele);

}
