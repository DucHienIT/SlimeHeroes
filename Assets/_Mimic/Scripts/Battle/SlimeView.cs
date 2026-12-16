using UnityEngine;

// The slime hero, seen from behind at the near end of the corridor (third person: the user's call, 2026-12-15; it
// replaced the Mimic's jaws framing a first-person view). Foes walk up to it and its belly's items fire out of it.
// For the fight it hops down the screen (the floor's drop, FieldFrame.Drop: the user's call, 2026-12-16), its items
// floating in a half ring over it (BellyView).
// It breathes, pops up with every shot (run.MouthOpen), squashes flat and flashes when it is hit (run.HurtFlash) or a
// bite lands (FieldFx.Bite), hops on the walk to the next tunnel and on a run's arrival, and belches fire over its top
// (FxKind.Burp). Drawn over the field in its own band (SortingBand.Hero) and not clipped by the view: its feet stand on
// the view's bottom edge. Every squash is about its feet (_pivot), so it never slides off the floor.
public class SlimeView : MonoBehaviour
{
    // The body's sprite has its pivot on its feet (bottom centre); the shadow's is its middle.
    [SerializeField] private Transform _pivot;
    [SerializeField] private SpriteRenderer _body;
    [SerializeField] private SpriteRenderer _shadow;
    [SerializeField] private SpriteRenderer _burp;
    [SerializeField] private Color _plain;
    [SerializeField] private Color _hurt;
    [SerializeField] private Color _shadowTint;

    [Header("Place (logical px)")]
    // Its feet on the screen, and its scale (the body sprite is drawn at its baked size x this).
    [SerializeField] private Vector2 _feet;
    [SerializeField] private float _size;

    [Header("Breathing (sim clock)")]
    // Share of its height it swells and sinks by, and how fast (rad / s).
    [SerializeField] private float _breathe;
    [SerializeField] private float _breatheFreq;

    [Header("Shots and hits")]
    // Stretch up per unit of run.MouthOpen (a shot leaving, a swallow); capped at _popMax.
    [SerializeField] private float _popStretch;
    [SerializeField] private float _popMax;
    // Squash flat at a hit's peak (run.HurtFlash over _hurtTime, the length DamageSystem gives it), and at a bite's.
    [SerializeField] private float _hurtTime;
    [SerializeField] private float _hitSquash;
    [SerializeField] private float _biteSquash;
    // How much of a stretch goes into its width the other way (1: none, the jelly keeps its volume at 0.5-0.7).
    [SerializeField] private float _widthGive;

    [Header("Hops (the walk to the next tunnel, a run's arrival)")]
    // Its feet rise this far at the top of a hop, it stretches by _airStretch there, and lands squashed by _landSquash.
    [SerializeField] private float _hopHeight;
    [SerializeField] private float _airStretch;
    [SerializeField] private float _landSquash;
    // The shadow at the top of a hop: its scale and alpha shares.
    [SerializeField] private float _airShadow;

    [Header("Fire belch")]
    [SerializeField] private float _burpLife;
    // Over its feet (logical px, up).
    [SerializeField] private float _burpRise;

    private float _burpLeft;

    public void Burp() => _burpLeft = _burpLife;

    // bite: the strongest bite landing now (0..1). walk: the share of a walk or an arrival done (1: none), in hops.
    // jump: how high it is in the hop down to its place for the fight, or back up (0..1). grow: its size there, x its
    // own (BellyFrame.HeroScale: it grows on the way down, nearer the camera).
    public void Tick(in FieldFrame f, float bite, float mouthOpen, float hurtFlash, float walk, int hops, float jump, float grow)
    {
        _burpLeft = Mathf.Max(0f, _burpLeft - f.SimDt);
        float hurt = _hurtTime > 0f ? Mathf.Clamp01(hurtFlash / _hurtTime) : 0f;

        // A hop: 0 on the floor, 1 at the top. Landing is the moment the hop curve comes back to 0.
        float air = 0f, land = 0f;
        if (walk < 1f && hops > 0)
        {
            air = Mathf.Abs(Mathf.Sin(walk * hops * Mathf.PI));
            land = Mathf.Pow(1f - air, 4f);
        }
        air = Mathf.Max(air, jump);

        float stretch = Mathf.Sin(f.T * _breatheFreq) * _breathe
                        + Mathf.Min(mouthOpen * _popStretch, _popMax)
                        + air * _airStretch
                        - hurt * _hitSquash - bite * _biteSquash - land * _landSquash;
        float size = _size * grow;
        float sy = size * (1f + stretch), sx = size * (1f - stretch * _widthGive);

        transform.localPosition = FieldSpace.Screen(_feet.x, _feet.y + f.Drop);
        _pivot.localPosition = FieldSpace.Local(0f, -air * _hopHeight * grow);
        _pivot.localScale = new Vector3(sx, sy, 1f);
        _body.color = Color.Lerp(_plain, _hurt, hurt);

        float shadow = Mathf.Lerp(1f, _airShadow, air);
        _shadow.transform.localScale = FieldSpace.Scale(size * shadow);
        FieldSpace.Tint(_shadow, _shadowTint, shadow);

        bool burp = _burpLeft > 0f;
        FieldSpace.Show(_burp, burp);
        if (burp)
        {
            _burp.transform.localPosition = FieldSpace.Local(0f, (-_burpRise - air * _hopHeight) * grow);
            FieldSpace.Tint(_burp, _plain, _burpLeft / _burpLife);
        }
    }
}
