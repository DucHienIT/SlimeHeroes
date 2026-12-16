using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

// One adventurer walking up the corridor at the slime (demo: render.js drawEnemy + drawStatus, scenery.js mound / bonePile /
// wings). The root stands on the projected feet point at sprite scale k (withProj); every part is placed in the
// foe's own world px from there. On the foe prefab next to its Enemy (pooled by EnemyManager).
// Not in the demo: while a hex it cast waits on the belly, its rune ring turns behind it in a glow of the hex's
// colour (opening as the cast starts, pulsing faster as it runs out), and flares out in the hex's last
// HexView.ReleaseTime, as the spell leaves it for the belly.
public class FoeView : MonoBehaviour
{
    // Base sizes the Fx sprites were baked at (tools/mimic/bake/MANIFEST.md).
    private const float RingSpriteR = 50f;
    private const float RuneSpriteR = 50f;
    private const float GlowSpriteR = 64f;
    private const float StarSpriteR = 12f;
    private const float PillSpriteH = 16f;
    // drawEnemy geometry, which the baked body sprites follow.
    private const float FeetBelowCentre = 0.95f;
    private const float ShadowBelowCentre = 0.9f;
    private const float GlowReach = 2.4f;
    private const float ArcAboveCentre = 0.2f;

    [SerializeField] private SortingGroup _group;
    [SerializeField] private SpriteRenderer _shadow;
    [SerializeField] private SpriteRenderer _auraRing;
    [SerializeField] private SpriteRenderer _glow;
    [SerializeField] private SpriteRenderer _auraArc;
    [SerializeField] private SpriteRenderer _wingLeft;
    [SerializeField] private SpriteRenderer _wingRight;
    [SerializeField] private SpriteRenderer _body;
    [SerializeField] private SpriteRenderer _slowRing;
    // Burn: a small flame bobbing up its side (Fire).
    [FormerlySerializedAs("_bleed")]
    [SerializeField] private SpriteRenderer _burn;
    // Poison: a drop rising up its other side, in _poisonColor (Toxic).
    [SerializeField] private SpriteRenderer _poison;
    [SerializeField] private SpriteRenderer[] _stunStars;
    [SerializeField] private SpriteRenderer _carryGlow;
    [SerializeField] private SpriteRenderer _carryIcon;
    [SerializeField] private TextMeshPro _fleeMark;
    [SerializeField] private SpriteRenderer _hpBack;
    [SerializeField] private SpriteRenderer _hpFill;
    [SerializeField] private SpriteRenderer _castGlow;
    [SerializeField] private SpriteRenderer _castRune;

    [Header("Size")]
    // Every part is drawn this much bigger than the demo, about the feet point. View only: the sim's hit radius
    // (Def.R) is unchanged, and the aura ring is divided back so it still shows the aura's true reach.
    [SerializeField] private float _size;

    [Header("Aura ring sprites and the radius each was baked for")]
    [SerializeField] private Sprite _auraRingSmall;
    [SerializeField] private float _auraRingSmallR;
    [SerializeField] private Sprite _auraRingLarge;
    [SerializeField] private float _auraRingLargeR;

    [Header("Colours")]
    // Sprites whose colour is baked: only their alpha changes.
    [SerializeField] private Color _bakedTint;
    [SerializeField] private Color _auraArmor;
    [SerializeField] private Color _auraHaste;
    [SerializeField] private Color _enrageGlow;
    [SerializeField] private Color _carryGlowColor;
    [SerializeField] private Color _hpBackColor;
    [SerializeField] private Color _hpFillColor;
    [SerializeField] private Color _fleeColor;
    // The body while frozen (Ice), and the flicker while shocked (Storm). The poison drop's colour.
    [SerializeField] private Color _frozenTint;
    [SerializeField] private Color _shockTint;
    [SerializeField] private Color _poisonColor;

    [Header("Walk")]
    [SerializeField] private float _walkFreq;
    [SerializeField] private float _walkBob;
    // |sin(walkT * walkFreq)| above this shows a stride frame, below it the idle legs.
    [SerializeField] private float _stepThreshold;
    [SerializeField] private float _lungeDrop;
    [SerializeField] private float _hoverFreq;

    [Header("Phased ghost")]
    [SerializeField] private float _phasedAlpha;
    [SerializeField] private float _phasedFlicker;
    [SerializeField] private float _phasedFreq;

    [Header("Shadow and glow")]
    [SerializeField] private float _flyerShadowAlpha;
    [SerializeField] private float _flyerShadowWidth;
    [SerializeField] private float _bossGlowAlpha;
    [SerializeField] private float _enrageGlowAlpha;

    [Header("Aura ring")]
    [SerializeField] private float _auraAlpha;
    [SerializeField] private float _auraPulse;
    [SerializeField] private float _auraFreq;

    [Header("Status")]
    [FormerlySerializedAs("_bleedFreq")]
    [SerializeField] private float _burnFreq;
    [FormerlySerializedAs("_bleedStagger")]
    [SerializeField] private float _burnStagger;
    [FormerlySerializedAs("_bleedSide")]
    [SerializeField] private float _burnSide;
    // Flickers a second the body of a shocked foe makes.
    [SerializeField] private float _shockFreq;
    [SerializeField] private float _stunFreq;
    [SerializeField] private float _stunSpacing;
    [SerializeField] private float _stunOrbitX;
    [SerializeField] private float _stunOrbitY;
    [SerializeField] private float _stunRise;
    [SerializeField] private float _stunStarR;

    [Header("Carried item")]
    [SerializeField] private float _carryRise;
    [SerializeField] private float _carryGlowR;
    [SerializeField] private float _carryIconSize;
    [SerializeField] private float _fleeRise;
    // When the item taken from the belly lands in the hand (ItemFlight.StealTime): it swells by _carryPop and back
    // over _carryPopTime s. Then its glow throbs up to x(1 + _carryPulse), _carryPulseFreq rad/s, while it is held.
    [SerializeField] private float _carryPop;
    [SerializeField] private float _carryPopTime;
    [SerializeField] private float _carryPulse;
    [SerializeField] private float _carryPulseFreq;

    [Header("HP bar")]
    [SerializeField] private float _hpWidth;
    [SerializeField] private float _hpRise;
    [SerializeField] private float _hpHeight;
    [SerializeField] private float _hpPad;
    [SerializeField] private float _hpMinFill;

    [Header("Casting a hex")]
    // Rune ring radius and glow reach, as shares of the body radius; the ring's turn (rad/s).
    [SerializeField] private float _castRuneSize;
    [SerializeField] private float _castGlowReach;
    [SerializeField] private float _castSpin;
    [SerializeField] private float _castGlowAlpha;
    // The glow pulses at castPulseFreq rad/s, up to castPulseRamp more as the hex runs out.
    [SerializeField] private float _castPulse;
    [SerializeField] private float _castPulseFreq;
    [SerializeField] private float _castPulseRamp;
    // The ring opens from nothing over this long (s), overshooting a little.
    [SerializeField] private float _castOpen;
    // At the release the ring grows to this size as it fades.
    [SerializeField] private float _castFlare;

    [Header("Bone pile, mound, wings")]
    [SerializeField] private float _bonesShake;
    [SerializeField] private float _bonesShakeLate;
    [SerializeField] private float _bonesShakeFreq;
    [SerializeField] private float _bonesLateBelow;
    [SerializeField] private float _burrowFreq;
    [SerializeField] private float _wingSide;
    [SerializeField] private float _wingRise;
    [SerializeField] private float _wingRest;
    [SerializeField] private float _wingFlap;
    [SerializeField] private float _wingFreq;

    private Enemy _e;
    private int _boundUid;
    private FoeArt _art;
    private FieldIcons _icons;
    private ItemDef _carryDef;
    private Vector2 _castAt;
    // Holding an item since _carryFrom (Run.Time); the carried picture's offset over the feet (demo px, y down) and
    // its size, as ShowCarry last placed them, and where that is on the screen.
    private bool _carrying;
    private float _carryFrom;
    private float _carryY;
    private float _carrySize;
    private Vector2 _carryAt;
    private float _carryBox;

    public Enemy Enemy => _e;
    public int BoundUid => _boundUid;
    // Where its spells leave from, a screen point (logical px) like the belly's: the body's centre, as last drawn.
    public Vector2 CastPoint => _castAt;
    // Where it holds what it took from the belly, a screen point (logical px), and how big that picture is there: a
    // stolen item flies up to this (BellyView, ItemFlight.Steal).
    public Vector2 CarryPoint => _carryAt;
    public float CarryBox => _carryBox;

    public void Bind(Enemy e, FoeArt art, FieldIcons icons)
    {
        _e = e;
        _boundUid = e.Uid;
        _art = art;
        _icons = icons;
        _carryDef = null;
        _carrying = false;
    }

    public void SetOrder(int order) => _group.sortingOrder = order;

    // cast: the hex this foe cast that is still to land (null: none), with its rune ring and colour.
    public void Show(in FieldFrame f, Hex cast, Sprite castRune, Color castColor)
    {
        var e = _e;
        float r = e.Def.R * f.R.Layout.EnemyDraw;
        float feet = r * FeetBelowCentre;
        var p = FieldSpace.Stand(transform, f, e.X, e.Y, false, _size);
        float cy = -feet;
        if (e.Under) ShowMound(e);
        else if (e.ReviveT > 0f) ShowBones(e, f.T);
        else cy = ShowFigure(e, f.T, r, feet, cast, castRune, castColor);
        _castAt = new Vector2(p.X, p.Y + cy * p.K * _size);
        _carryAt = new Vector2(p.X, p.Y + _carryY * p.K * _size);
        _carryBox = _carrySize * p.K * _size;
    }

    private void ShowMound(Enemy e)
    {
        HideAll();
        var frames = _art.Burrow;
        float period = 2f * Mathf.PI / _burrowFreq;
        int i = Mathf.Clamp((int)(Mathf.Repeat(e.WalkT, period) / period * frames.Length), 0, frames.Length - 1);
        ShowBody(frames[i], FieldSpace.Local(0f, 0f), 1f);
    }

    private void ShowBones(Enemy e, float t)
    {
        HideAll();
        float shake = Mathf.Sin(t * _bonesShakeFreq) * (e.ReviveT < _bonesLateBelow ? _bonesShakeLate : _bonesShake);
        ShowBody(_art.Bones, FieldSpace.Local(shake, 0f), 1f);
    }

    // Returns the body centre's offset from the feet point (demo y down).
    private float ShowFigure(Enemy e, float t, float r, float feet, Hex cast, Sprite castRune, Color castColor)
    {
        var d = e.Def;
        var art = _art;
        bool walking = e.State == EnemyState.Walk || e.State == EnemyState.Flee;
        // The look's gait; it changes with the look (the golem's shell breaking), so the jump in step phase is
        // hidden by the new picture.
        var frames = e.Enraged && art.Enraged.Has ? art.Enraged : art.Normal;
        float wave = Mathf.Sin(e.WalkT * _walkFreq * frames.Cadence);
        float bob = walking ? Mathf.Abs(wave) * _walkBob * frames.Bob : 0f;
        float air = d.Fly ? art.Hover + Mathf.Sin(t * _hoverFreq + e.Uid) * art.HoverWobble : 0f;
        // body centre, demo y-down offset from the feet point the root stands on
        float cy = e.Lunge * _lungeDrop - bob - air - feet;
        float alpha = e.Phased ? _phasedAlpha + _phasedFlicker * Mathf.Sin(t * _phasedFreq) : 1f;
        float ground = r * ShadowBelowCentre - feet;

        _shadow.transform.localPosition = FieldSpace.Local(0f, ground);
        _shadow.transform.localScale = new Vector3(r / RingSpriteR * (d.Fly ? _flyerShadowWidth : 1f), r / RingSpriteR, 1f);
        FieldSpace.Show(_shadow, true);
        FieldSpace.Tint(_shadow, _bakedTint, (d.Fly ? _flyerShadowAlpha : 1f) * alpha);

        bool aura = d.AuraR > 0f && !e.Phased;
        FieldSpace.Show(_auraRing, aura);
        if (aura)
        {
            bool small = Mathf.Abs(d.AuraR - _auraRingSmallR) <= Mathf.Abs(d.AuraR - _auraRingLargeR);
            FieldSpace.Use(_auraRing, small ? _auraRingSmall : _auraRingLarge);
            _auraRing.transform.localPosition = FieldSpace.Local(0f, ground);
            _auraRing.transform.localScale = FieldSpace.Scale(d.AuraR / (small ? _auraRingSmallR : _auraRingLargeR) / _size);
            FieldSpace.Tint(_auraRing, d.AuraArmor > 0f ? _auraArmor : _auraHaste, _auraAlpha + _auraPulse * Mathf.Sin(t * _auraFreq));
        }

        bool glow = d.Boss || e.Enraged;
        FieldSpace.Show(_glow, glow);
        if (glow)
        {
            _glow.transform.localPosition = FieldSpace.Local(0f, cy);
            _glow.transform.localScale = FieldSpace.Scale(r * GlowReach / GlowSpriteR);
            if (e.Enraged) FieldSpace.Tint(_glow, _enrageGlow, _enrageGlowAlpha * alpha);
            else FieldSpace.Tint(_glow, art.Glow, _bossGlowAlpha * alpha);
        }

        ShowCast(cast, castRune, castColor, t, r, cy, alpha);

        bool arc = e.AuraArmor > 0f && !e.Phased;
        FieldSpace.Show(_auraArc, arc);
        if (arc)
        {
            _auraArc.transform.localPosition = FieldSpace.Local(0f, cy - r * ArcAboveCentre);
            _auraArc.transform.localScale = FieldSpace.Scale(r / RingSpriteR);
            FieldSpace.Tint(_auraArc, _bakedTint, alpha);
        }

        bool flash = e.Flash > 0f;
        ShowWings(e, t, r, cy, flash, alpha);

        Sprite body = frames.Idle;
        if (flash && frames.Flash != null) body = frames.Flash;
        else if (walking && wave > _stepThreshold && frames.StepA != null) body = frames.StepA;
        else if (walking && wave < -_stepThreshold && frames.StepB != null) body = frames.StepB;
        float bodyDy = e.Lunge * _lungeDrop - bob - air + art.Hover + Mathf.Sin(t * _hoverFreq + e.Uid) * art.BodyWobble;
        ShowBody(body, FieldSpace.Local(0f, bodyDy), alpha, BodyTint(e, t));

        ShowStatus(e, t, r, cy, ground, alpha);
        ShowCarry(e, t, r, cy, alpha);
        ShowHp(e, r, cy, alpha);
        return cy;
    }

    private void ShowCast(Hex h, Sprite rune, Color color, float t, float r, float cy, float alpha)
    {
        bool on = h != null && rune != null;
        FieldSpace.Show(_castGlow, on);
        FieldSpace.Show(_castRune, on);
        if (!on) return;
        float p = Mathf.Clamp01(h.T / h.Dur);
        float open = _castOpen > 0f ? Mathf.Clamp01(h.T / _castOpen) : 1f;
        float fire = HexView.Released(h);
        // easeOutBack: a little past full size, then settling.
        float o = open - 1f;
        float grow = 1f + 2.70158f * o * o * o + 1.70158f * o * o;
        var at = FieldSpace.Local(0f, cy);

        FieldSpace.Use(_castRune, rune);
        _castRune.transform.localPosition = at;
        _castRune.transform.localRotation = FieldSpace.Turn(t * _castSpin);
        _castRune.transform.localScale = FieldSpace.Scale(r * _castRuneSize / RuneSpriteR * grow * (1f + fire * (_castFlare - 1f)));
        FieldSpace.Tint(_castRune, _bakedTint, alpha * open * (1f - fire));

        float pulse = 1f - _castPulse * (0.5f + 0.5f * Mathf.Sin(t * (_castPulseFreq + p * _castPulseRamp)));
        _castGlow.transform.localPosition = at;
        _castGlow.transform.localScale = FieldSpace.Scale(r * _castGlowReach / GlowSpriteR * (1f + fire * 0.5f));
        FieldSpace.Tint(_castGlow, color, _castGlowAlpha * alpha * open * pulse * (1f - fire * fire));
    }

    private void ShowWings(Enemy e, float t, float r, float cy, bool flash, float alpha)
    {
        bool wings = _art.Wing != null;
        FieldSpace.Show(_wingLeft, wings);
        FieldSpace.Show(_wingRight, wings);
        if (!wings) return;
        float amp = _art.WingFlap > 0f ? _art.WingFlap : _wingFlap;
        float freq = _art.WingFreq > 0f ? _art.WingFreq : _wingFreq;
        float flap = amp * Mathf.Sin((t + e.Uid) * freq);
        var sprite = flash && _art.WingFlash != null ? _art.WingFlash : _art.Wing;
        Wing(_wingLeft, -1f, sprite, r, cy, flap, alpha);
        Wing(_wingRight, 1f, sprite, r, cy, flap, alpha);
    }

    private void Wing(SpriteRenderer w, float side, Sprite sprite, float r, float cy, float flap, float alpha)
    {
        FieldSpace.Use(w, sprite);
        w.transform.localPosition = FieldSpace.Local(side * r * _wingSide, cy - r * _wingRise);
        w.transform.localRotation = FieldSpace.Turn(side * (_wingRest + flap));
        w.transform.localScale = new Vector3(side, 1f, 1f);
        FieldSpace.Tint(w, _bakedTint, alpha);
    }

    private void ShowBody(Sprite s, Vector3 at, float alpha) => ShowBody(s, at, alpha, _bakedTint);

    private void ShowBody(Sprite s, Vector3 at, float alpha, Color tint)
    {
        FieldSpace.Use(_body, s);
        FieldSpace.Show(_body, true);
        _body.transform.localPosition = at;
        FieldSpace.Tint(_body, tint, alpha);
    }

    // Icy while frozen; flickering while shocked.
    private Color BodyTint(Enemy e, float t)
    {
        if (e.FrozenT > 0f) return _frozenTint;
        if (e.ShockT > 0f && Mathf.Repeat(t * _shockFreq + e.Uid * 0.37f, 1f) < 0.5f) return _shockTint;
        return _bakedTint;
    }

    private void ShowStatus(Enemy e, float t, float r, float cy, float ground, float alpha)
    {
        bool slow = e.SlowT > 0f;
        FieldSpace.Show(_slowRing, slow);
        if (slow)
        {
            _slowRing.transform.localPosition = FieldSpace.Local(0f, ground);
            _slowRing.transform.localScale = FieldSpace.Scale(r / RingSpriteR);
            FieldSpace.Tint(_slowRing, _bakedTint, alpha);
        }

        bool burn = e.BurnT > 0f;
        FieldSpace.Show(_burn, burn);
        if (burn)
        {
            float p = Mathf.Repeat(t * _burnFreq + e.Uid * _burnStagger, 1f);
            _burn.transform.localPosition = FieldSpace.Local(r * _burnSide, cy - p * r);
            FieldSpace.Tint(_burn, _bakedTint, alpha * (1f - p * 0.5f));
        }

        bool poison = e.PoisonT > 0f && e.PoisonN > 0;
        FieldSpace.Show(_poison, poison);
        if (poison)
        {
            float p = Mathf.Repeat(t * _burnFreq + e.Uid * _burnStagger + 0.5f, 1f);
            _poison.transform.localPosition = FieldSpace.Local(-r * _burnSide, cy - p * r);
            FieldSpace.Tint(_poison, _poisonColor, alpha * (1f - p * 0.5f));
        }

        bool stun = e.StunT > 0f;
        float hr = _art.HeadR * r;
        float hy = cy - _art.HeadY * r;
        for (int i = 0; i < _stunStars.Length; i++)
        {
            var s = _stunStars[i];
            FieldSpace.Show(s, stun);
            if (!stun) continue;
            float an = t * _stunFreq + i * _stunSpacing;
            s.transform.localPosition = FieldSpace.Local(Mathf.Cos(an) * hr * _stunOrbitX, hy - hr * _stunRise + Mathf.Sin(an) * hr * _stunOrbitY);
            s.transform.localScale = FieldSpace.Scale(_stunStarR / StarSpriteR);
            FieldSpace.Tint(s, _bakedTint, alpha);
        }
    }

    // What it took from the belly, over its head. The item flies up there from the belly first (BellyView,
    // ItemFlight.StealTime), so it shows only once it has landed, with a pop; then its glow throbs while it is held.
    private void ShowCarry(Enemy e, float t, float r, float cy, float alpha)
    {
        bool carry = e.Carry.Count > 0;
        if (carry && !_carrying) _carryFrom = t;
        _carrying = carry;
        float y = cy - _art.Top * r - _carryRise * r;
        _carryY = y;
        _carrySize = r * _carryIconSize;
        float age = t - _carryFrom - ItemFlight.StealTime;
        bool shown = carry && age >= 0f;
        FieldSpace.Show(_carryGlow, shown);
        FieldSpace.Show(_carryIcon, shown);
        bool flee = carry && e.State == EnemyState.Flee;
        if (_fleeMark.enabled != flee) _fleeMark.enabled = flee;
        if (flee)
        {
            _fleeMark.transform.localPosition = FieldSpace.Local(r, y - r * _fleeRise);
            var c = _fleeColor;
            c.a *= alpha;
            _fleeMark.color = c;
        }
        if (!shown) return;
        var def = e.Carry[0].Def;
        if (def != _carryDef)
        {
            _carryDef = def;
            _carryIcon.sprite = _icons.Item(def);
        }
        float pop = age < _carryPopTime ? 1f + _carryPop * Mathf.Sin(Mathf.PI * age / _carryPopTime) : 1f;
        float throb = 1f + _carryPulse * (0.5f + 0.5f * Mathf.Sin(t * _carryPulseFreq));
        _carryGlow.transform.localPosition = FieldSpace.Local(0f, y);
        _carryGlow.transform.localScale = FieldSpace.Scale(r * _carryGlowR * pop * throb / GlowSpriteR);
        FieldSpace.Tint(_carryGlow, _carryGlowColor, alpha);
        _carryIcon.transform.localPosition = FieldSpace.Local(0f, y);
        _carryIcon.transform.localScale = FieldSpace.Scale(FieldIcons.Scale(_carrySize * pop));
        FieldSpace.Tint(_carryIcon, _bakedTint, alpha);
    }

    private void ShowHp(Enemy e, float r, float cy, float alpha)
    {
        bool bar = e.Hp < e.MaxHp && !e.Def.Boss;
        FieldSpace.Show(_hpBack, bar);
        FieldSpace.Show(_hpFill, bar);
        if (!bar) return;
        float w = r * _hpWidth;
        float mid = cy - r * (_hpRise + _art.HpLift) + _hpHeight / 2f;
        Bar(_hpBack, 0f, mid, w + 2f * _hpPad, _hpHeight + 2f * _hpPad);
        float fill = Mathf.Max(_hpMinFill, w * e.Hp / e.MaxHp);
        Bar(_hpFill, (fill - w) / 2f, mid, fill, _hpHeight);
        FieldSpace.Tint(_hpBack, _hpBackColor, alpha);
        FieldSpace.Tint(_hpFill, _hpFillColor, alpha);
    }

    // A capsule of the demo's roundRect(w, h, h / 2): the 9-sliced pill at scale h / 16, so the caps stay round.
    private static void Bar(SpriteRenderer r, float cx, float cy, float w, float h)
    {
        float s = h / PillSpriteH;
        r.transform.localPosition = FieldSpace.Local(cx, cy);
        r.transform.localScale = FieldSpace.Scale(s);
        var size = new Vector2(w / s / LogicalFrame.PixelsPerUnit, PillSpriteH / LogicalFrame.PixelsPerUnit);
        if (r.size != size) r.size = size;
    }

    private void HideAll()
    {
        FieldSpace.Show(_shadow, false);
        FieldSpace.Show(_auraRing, false);
        FieldSpace.Show(_glow, false);
        FieldSpace.Show(_auraArc, false);
        FieldSpace.Show(_wingLeft, false);
        FieldSpace.Show(_wingRight, false);
        FieldSpace.Show(_slowRing, false);
        FieldSpace.Show(_burn, false);
        FieldSpace.Show(_poison, false);
        foreach (var s in _stunStars) FieldSpace.Show(s, false);
        FieldSpace.Show(_carryGlow, false);
        FieldSpace.Show(_carryIcon, false);
        if (_fleeMark.enabled) _fleeMark.enabled = false;
        FieldSpace.Show(_hpBack, false);
        FieldSpace.Show(_hpFill, false);
        FieldSpace.Show(_castGlow, false);
        FieldSpace.Show(_castRune, false);
    }
}
