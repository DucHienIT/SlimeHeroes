using UnityEngine;
using UnityEngine.Rendering;

// One projectile in flight (demo: render.js drawProjs inside drawProjsFP's withProj, lifted 40 px off the floor).
// An item's shot leaves from the item where it floats over the slime (FromItem; the fight since 2026-12-15). The
// spat item's curve went with the spit the same day. Holds no state of its own: ShotLayer hands it whichever shot sorts into its slot this frame.
public class ShotView : MonoBehaviour
{
    private const float DotSpriteR = 16f;
    private const float PillSpriteH = 16f;
    private const float QuarterTurn = Mathf.PI / 2f;
    // The trail is baked for the demo's 32 px throw icon; it grows with the icon size.
    private const float BakedThrowSize = 32f;

    [SerializeField] private SortingGroup _group;
    [SerializeField] private SpriteRenderer _trail;
    [SerializeField] private SpriteRenderer _body;
    [SerializeField] private SpriteRenderer _icon;
    [SerializeField] private SpriteRenderer _fuse;
    // Fx/pill, 9-sliced: the pierce streak.
    [SerializeField] private SpriteRenderer _streak;

    [Header("Sprites")]
    [SerializeField] private Sprite _arrow;
    [SerializeField] private Sprite _enemyArrow;
    [SerializeField] private Sprite _enemyBolt;
    [SerializeField] private Sprite _fireball;
    [SerializeField] private Sprite _throwTrail;

    [Header("Colours")]
    [SerializeField] private Color _bakedTint;
    [SerializeField] private Color _fuseColor;
    [SerializeField] private Color _pierceColor;

    [Header("Shape")]
    // Height above the floor point every shot is drawn at (drawProjsFP withProj yOff).
    [SerializeField] private float _lift;
    [SerializeField] private float _throwIconSize;
    [SerializeField] private float _lobIconSize;
    [SerializeField] private float _pierceIconSize;
    [SerializeField] private float _lobArcHeight;
    [SerializeField] private float _lobArcSpan;
    [SerializeField] private float _fuseRise;
    [SerializeField] private float _fuseJitter;
    [SerializeField] private float _fuseR;
    // Seconds of flight the pierce streak trails behind.
    [SerializeField] private float _pierceTrailTime;

    [Header("From the item (an item's shot)")]
    // Over its first this many floor px a shot is drawn eased from the item that fired it (Projectile.From, where
    // BellyView drew it: ItemInstance.ShowX) to where the sim has it; the item's own picture (a throw, a pierce, a
    // lobbed bomb) starts at the item's size there, _fromItemBox of its grid's longer side.
    [SerializeField] private float _fromItemReach = 150f;
    [SerializeField] private float _fromItemBox = 0.9f;

    [Header("A cleave (the Sword, the Thorn Whip)")]
    // It flies blade first instead of spinning like a thrown star (the user's call, 2026-12-16: better melee attacks):
    // pointed along its way, cocked _slashFrom degrees back to one side as it leaves, swinging through to _slashTo the
    // other way, faster and faster, as it reaches the foe (the slash lands with the hit); BellyView turns it on home.
    [SerializeField] private float _slashFrom = 75f;
    [SerializeField] private float _slashTo = 55f;

    public void SetOrder(int order) => _group.sortingOrder = order;

    public void Show(in FieldFrame f, Projectile p, FieldIcons icons)
    {
        float heading = p.Ang;
        var stood = FieldSpace.Stand(transform, f, p.X, p.Y);
        // Still leaving the item that fired it: the streak waits until it is on its own way.
        float fromItem = p.From == null ? 1f : FromItemShare(p);
        var at = FieldSpace.Local(0f, -_lift);
        var turn = FieldSpace.Turn(heading);
        bool trail = false, body = false, icon = false, fuse = false, streak = false;
        switch (p.Kind)
        {
            case ProjKind.Throw:
                trail = true;
                Place(_trail, _throwTrail, at, turn);
                _trail.transform.localScale = FieldSpace.Scale(_throwIconSize / BakedThrowSize);
                icon = true;
                Place(_icon, icons.Shot(p.Look), at, FieldSpace.Turn(Cleaves(p) ? Slash(p) : p.Spin));
                _icon.transform.localScale = FieldSpace.Scale(FieldIcons.Scale(_throwIconSize));
                break;
            case ProjKind.Arrow:
            case ProjKind.EnemyArrow:
                body = true;
                Place(_body, p.Kind == ProjKind.Arrow ? _arrow : _enemyArrow, at, turn);
                break;
            case ProjKind.EnemyBolt:
                body = true;
                Place(_body, _enemyBolt, at, Quaternion.identity);
                break;
            case ProjKind.Fireball:
                body = true;
                Place(_body, _fireball, at, turn);
                break;
            case ProjKind.Lob:
                float dx = p.X - p.Tx, dy = p.Y - p.Ty;
                float arc = Mathf.Sin(Mathf.Min(1f, Mathf.Sqrt(dx * dx + dy * dy) / _lobArcSpan) * Mathf.PI) * _lobArcHeight;
                icon = true;
                // The item that threw it (the Dynamite flies as a stick, not the demo's bomb emoji).
                var lob = icons.Item(p.Look);
                Place(_icon, lob != null ? lob : icons.Bomb, FieldSpace.Local(0f, -arc - _lift), FieldSpace.Turn(p.Spin));
                _icon.transform.localScale = FieldSpace.Scale(FieldIcons.Scale(_lobIconSize));
                fuse = true;
                // the demo's spark stays at the shot, not on the arc
                _fuse.transform.localPosition = FieldSpace.Local(Random.Range(-_fuseJitter, _fuseJitter), Random.Range(-_fuseJitter, _fuseJitter) - _fuseRise - _lift);
                _fuse.transform.localScale = FieldSpace.Scale(_fuseR / DotSpriteR);
                FieldSpace.Tint(_fuse, _fuseColor, 1f);
                break;
            case ProjKind.Pierce:
                streak = fromItem >= 1f;
                if (streak) ShowStreak(p);
                icon = true;
                Place(_icon, icons.Item(p.Look), at, FieldSpace.Turn(p.Ang + QuarterTurn));
                _icon.transform.localScale = FieldSpace.Scale(FieldIcons.Scale(_pierceIconSize));
                break;
        }
        if (fromItem < 1f) FromItem(f, p, stood, fromItem, IconSize(p.Kind));
        FieldSpace.Show(_trail, trail);
        FieldSpace.Show(_body, body);
        FieldSpace.Show(_icon, icon);
        FieldSpace.Show(_fuse, fuse);
        FieldSpace.Show(_streak, streak);
        if (trail) FieldSpace.Tint(_trail, _bakedTint, 1f);
        if (icon) FieldSpace.Tint(_icon, _bakedTint, 1f);
        if (body) FieldSpace.Tint(_body, _bakedTint, 1f);
    }

    private static bool Cleaves(Projectile p) => p.From != null && p.From.Act.Type == ActType.Cleave;

    // A cleave's angle now (canvas radians; its icon points up): along its way, swung from cocked back to through, by
    // how far it is from where it set off to its foe; clockwise when the foe is to the right.
    private float Slash(Projectile p)
    {
        float gone = BattleManager.Dist(p.StartX, p.StartY, p.X, p.Y), left = BattleManager.Dist(p.X, p.Y, p.Tx, p.Ty);
        float u = gone + left > 0f ? gone / (gone + left) : 1f;
        float side = p.Tx >= p.StartX ? 1f : -1f;
        return p.Ang + QuarterTurn + side * Mathf.Lerp(-_slashFrom, _slashTo, u * u) * Mathf.Deg2Rad;
    }

    // How far an item's shot is on its way out of the item, 0..1 (1: on its own, drawn where the sim has it).
    private float FromItemShare(Projectile p)
    {
        if (p.From.ShowCell <= 0f || _fromItemReach <= 0f) return 1f;
        return Mathf.Clamp01(BattleManager.Dist(p.StartX, p.StartY, p.X, p.Y) / _fromItemReach);
    }

    // The size the item's own picture flies at (0: a shot that is not the item's picture: an arrow, a fireball).
    private float IconSize(ProjKind kind) =>
        kind == ProjKind.Throw ? _throwIconSize : kind == ProjKind.Lob ? _lobIconSize : kind == ProjKind.Pierce ? _pierceIconSize : 0f;

    // Moves the root (stood on the sim's point `at`) so the shot shows eased from the item's centre over the slime, u of
    // the way (smoothstep), to where the sim will have it once it is on its own (_fromItemReach along its way from its
    // start, under the slime: straight from the item, never dipping under it); the item's own picture also shrinks from
    // the item's size to its size in the corridor. The parts hang _lift over the root, as they do there.
    private void FromItem(in FieldFrame f, Projectile p, FpvProjection.Point at, float u, float iconSize)
    {
        var it = p.From;
        float e = u * u * (3f - 2f * u);
        float dx = p.X - p.StartX, dy = p.Y - p.StartY, d = Mathf.Sqrt(dx * dx + dy * dy);
        if (d < 1f)
        {
            dx = p.Vx;
            dy = p.Vy;
            d = Mathf.Sqrt(dx * dx + dy * dy);
        }
        var to = d > 0f ? f.Project(p.StartX + dx / d * _fromItemReach, p.StartY + dy / d * _fromItemReach) : at;
        float k = to.K, s = k;
        if (iconSize > 0f)
        {
            ShapeMath.Bounds(it.Cells, out int bw, out int bh);
            s = Mathf.Lerp(it.ShowCell * Mathf.Max(bw, bh) * _fromItemBox / iconSize, k, e);
        }
        float x = Mathf.Lerp(it.ShowX, to.X, e);
        float y = Mathf.Lerp(it.ShowY, to.Y - _lift * k, e) + _lift * s;
        transform.localPosition = FieldSpace.Screen(x, y);
        transform.localScale = new Vector3(s, s, 1f);
    }

    // A round-capped line from the shot back along its velocity, p.Width wide (the demo's lineCap 'round').
    private void ShowStreak(Projectile p)
    {
        float bx = -p.Vx * _pierceTrailTime, by = -p.Vy * _pierceTrailTime;
        float len = Mathf.Sqrt(bx * bx + by * by);
        float w = Mathf.Max(1f, p.Width);
        float s = w / PillSpriteH;
        var t = _streak.transform;
        t.localPosition = FieldSpace.Local(bx / 2f, by / 2f - _lift);
        t.localRotation = FieldSpace.Turn(Mathf.Atan2(p.Vy, p.Vx));
        t.localScale = FieldSpace.Scale(s);
        _streak.size = new Vector2((len + w) / s / LogicalFrame.PixelsPerUnit, PillSpriteH / LogicalFrame.PixelsPerUnit);
        FieldSpace.Tint(_streak, _pierceColor, 1f);
    }

    private static void Place(SpriteRenderer r, Sprite s, Vector3 at, Quaternion turn)
    {
        FieldSpace.Use(r, s);
        r.transform.localPosition = at;
        r.transform.localRotation = turn;
    }
}
