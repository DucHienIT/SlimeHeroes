using UnityEngine;
using UnityEngine.Rendering;

// One projectile in flight (demo: render.js drawProjs inside drawProjsFP's withProj, lifted 40 px off the floor).
// A spat item instead flies the curve it was aimed along (SpitMouth / SpitControl; not in the demo, which flew it
// straight along the floor). Holds no state of its own: ShotLayer hands it whichever shot sorts into its slot this frame.
public class ShotView : MonoBehaviour
{
    private const float DotSpriteR = 16f;
    private const float PillSpriteH = 16f;
    private const float QuarterTurn = Mathf.PI / 2f;
    // The trails are baked for the demo's 32 px throw / 48 px spit icon; they grow with the icon size.
    private const float BakedThrowSize = 32f;
    private const float BakedSpitSize = 48f;
    // How far over its landing point the spit's curve is pulled up (screen px).
    private const float SpitArcLift = 120f;

    // The spit's curve on screen (logical px, y down): a quadratic from the middle of the jaws, pulled up over the
    // landing point. DragView draws it while the item is aimed, and the spat item flies it (the user's call, 2026-11-09).
    public static Vector2 SpitMouth(Rules r) => new Vector2(r.Layout.W / 2f, r.Fpv.ViewBot);
    public static Vector2 SpitControl(Vector2 mouth, Vector2 land) => new Vector2((mouth.x + land.x) / 2f, land.y - SpitArcLift);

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
    [SerializeField] private Sprite _spitTrail;

    [Header("Colours")]
    [SerializeField] private Color _bakedTint;
    [SerializeField] private Color _fuseColor;
    [SerializeField] private Color _pierceColor;

    [Header("Shape")]
    // Height above the floor point every shot is drawn at (drawProjsFP withProj yOff).
    [SerializeField] private float _lift;
    [SerializeField] private float _throwIconSize;
    [SerializeField] private float _spitIconSize;
    [SerializeField] private float _lobIconSize;
    [SerializeField] private float _pierceIconSize;
    [SerializeField] private float _lobArcHeight;
    [SerializeField] private float _lobArcSpan;
    [SerializeField] private float _fuseRise;
    [SerializeField] private float _fuseJitter;
    [SerializeField] private float _fuseR;
    // Seconds of flight the pierce streak trails behind.
    [SerializeField] private float _pierceTrailTime;

    public void SetOrder(int order) => _group.sortingOrder = order;

    public void Show(in FieldFrame f, Projectile p, FieldIcons icons)
    {
        bool spit = p.Kind == ProjKind.Spit;
        float heading = p.Ang;
        if (spit) heading = FlySpitCurve(f, p);
        else FieldSpace.Stand(transform, f, p.X, p.Y);
        // A spat item is drawn on its curve, which already runs above the floor.
        var at = spit ? Vector3.zero : FieldSpace.Local(0f, -_lift);
        var turn = FieldSpace.Turn(heading);
        bool trail = false, body = false, icon = false, fuse = false, streak = false;
        switch (p.Kind)
        {
            case ProjKind.Throw:
            case ProjKind.Spit:
                float size = spit ? _spitIconSize : _throwIconSize;
                trail = true;
                Place(_trail, spit ? _spitTrail : _throwTrail, at, turn);
                _trail.transform.localScale = FieldSpace.Scale(size / (spit ? BakedSpitSize : BakedThrowSize));
                icon = true;
                Place(_icon, icons.Item(p.Look), at, FieldSpace.Turn(p.Spin));
                _icon.transform.localScale = FieldSpace.Scale(FieldIcons.Scale(size));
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
                streak = true;
                ShowStreak(p);
                icon = true;
                Place(_icon, icons.Item(p.Look), at, FieldSpace.Turn(p.Ang + QuarterTurn));
                _icon.transform.localScale = FieldSpace.Scale(FieldIcons.Scale(_pierceIconSize));
                break;
        }
        FieldSpace.Show(_trail, trail);
        FieldSpace.Show(_body, body);
        FieldSpace.Show(_icon, icon);
        FieldSpace.Show(_fuse, fuse);
        FieldSpace.Show(_streak, streak);
        if (trail) FieldSpace.Tint(_trail, _bakedTint, 1f);
        if (icon) FieldSpace.Tint(_icon, _bakedTint, 1f);
        if (body) FieldSpace.Tint(_body, _bakedTint, 1f);
    }

    // Stands the root on the spit's curve and returns the curve's heading there (canvas radians). The sim's shot flies
    // straight along the floor from under the jaws; the share of that way it has come is how far along the curve it is
    // (from the jaws at once, rising, then dropping onto where it lands). Its size is its floor spot's, held at the
    // mouth line's while it is still under the jaws (where the floor's scale runs huge).
    private float FlySpitCurve(in FieldFrame f, Projectile p)
    {
        var mouth = SpitMouth(f.R);
        var landing = f.Project(p.Tx, p.Ty);
        var land = new Vector2(landing.X, landing.Y);
        var c = SpitControl(mouth, land);
        float total = BattleManager.Dist(p.StartX, p.StartY, p.Tx, p.Ty);
        float u = total > 0f ? Mathf.Clamp01(1f - BattleManager.Dist(p.X, p.Y, p.Tx, p.Ty) / total) : 1f, v = 1f - u;
        var at = v * v * mouth + 2f * u * v * c + u * u * land;
        var dir = 2f * v * (c - mouth) + 2f * u * (land - c);
        float k = f.Project(p.X, Mathf.Min(p.Y, f.R.Layout.MouthY)).K;
        transform.localPosition = FieldSpace.Screen(at.x, at.y);
        transform.localScale = new Vector3(k, k, 1f);
        return Mathf.Atan2(dir.y, dir.x);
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
