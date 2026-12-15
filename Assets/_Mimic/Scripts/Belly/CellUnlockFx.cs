using System;
using DG.Tweening;
using UnityEngine;

// A closed cell coming open, in the belly (ChestView: the belly growing) or the tray (TrayView: Second Stomach): its
// lock rattles while a glow builds, the shackle springs open on its right leg with a flash, a ring and a sound, the
// cell opens under it, then the lock hops off and fades. Until the click the cell's renderer shows the plank without
// its lock, and the lock is two sprites of its own (lock_shackle, lock_body), each pivoted on its point in the cell, so
// together they redraw cell_locked. The parts are placed from the cell's own transform, whatever scales it (the tray
// scales each cell, the chest its whole board); this object and its parent stay unscaled at the origin, as the
// belly's other fx (RingBurst draws in the logical frame). One slot per cell that can open at once.
public class CellUnlockFx : MonoBehaviour
{
    [Header("Parts, one per slot")]
    [SerializeField] private SpriteRenderer[] _shackles;
    [SerializeField] private SpriteRenderer[] _bodies;
    // cell_glow over the cell, placed as the cell is.
    [SerializeField] private SpriteRenderer[] _glows;
    [SerializeField] private RingBurst[] _rings;
    [SerializeField] private Sprite _plankSprite;

    [Header("Lock geometry (px of an ItemView.BakedCell cell, from its top-left, y down)")]
    // The foot of the shackle's right leg (lock_shackle's pivot) and the body's centre (lock_body's).
    [SerializeField] private Vector2 _hingeAt;
    [SerializeField] private Vector2 _bodyAt;

    [Header("Timing (s)")]
    // From the call to the first rattle, so the eye is back on the belly; each further cell starts this much later.
    [SerializeField] private float _delay;
    [SerializeField] private float _stagger;
    [SerializeField] private float _rattleTime;
    [SerializeField] private float _clickTime;
    // The open lock stays this long before it goes.
    [SerializeField] private float _openHold;
    [SerializeField] private float _flyTime;
    [SerializeField] private float _flashTime;
    [SerializeField] private float _ringTime;

    [Header("Motion (logical px of a baked cell, degrees)")]
    [SerializeField] private float _rattleAmp;
    // Shakes a second.
    [SerializeField] private float _rattleRate;
    // Counter-clockwise is positive: a negative angle lifts the left leg.
    [SerializeField] private float _shackleAngle;
    [SerializeField] private float _shackleLift;
    [SerializeField] private float _flyRise;
    [SerializeField] private float _flyScale;

    [Header("Look")]
    // The glow's share of its full alpha (_glowColor's) at the end of the rattle; the click flashes it to full.
    [SerializeField] private float _glowBuild;
    [SerializeField] private Color _glowColor;
    [SerializeField] private Color _ringColor;
    [SerializeField] private int _ringOrder;
    [SerializeField] private string _clickSfx;

    private Sequence[] _plays;
    private SpriteRenderer[] _cells;
    private Sprite[] _restore;
    private Action[] _onOpen;

    private void Awake()
    {
        int n = _shackles.Length;
        _plays = new Sequence[n];
        _cells = new SpriteRenderer[n];
        _restore = new Sprite[n];
        _onOpen = new Action[n];
        Stop();
    }

    // cell: the closed cell's renderer, laid out (pivot on its top-left); it shows the plank until the click, then its
    // own sprite again, and onOpen runs (the caller opens the cell there). order: the cell's place in this batch, for
    // the stagger. With every slot busy the cell just opens.
    public void Play(SpriteRenderer cell, int order, Action onOpen)
    {
        int i = Free();
        if (i < 0)
        {
            onOpen?.Invoke();
            return;
        }
        _cells[i] = cell;
        _restore[i] = cell.sprite;
        _onOpen[i] = onOpen;
        cell.sprite = _plankSprite;

        var shackle = _shackles[i];
        var body = _bodies[i];
        var glow = _glows[i];
        var ring = _rings[i];
        var ct = cell.transform;
        // a baked cell's px at the cell's scale, in this object's space
        float k = ct.lossyScale.x / transform.lossyScale.x;
        Vector3 at = transform.InverseTransformPoint(ct.position);
        Vector3 hinge = transform.InverseTransformPoint(ct.TransformPoint(CellPoint(_hingeAt)));
        Vector3 bodyAt = transform.InverseTransformPoint(ct.TransformPoint(CellPoint(_bodyAt)));
        var scale = new Vector3(k, k, 1f);
        // the parts wear the cell's tint (the tray is shaded darker than the belly in the prefab)
        Show(shackle, hinge, scale, cell.color);
        Show(body, bodyAt, scale, cell.color);
        Show(glow, at, scale, Fade(_glowColor, 0f));
        Vector2 ringAt = LogicalFrame.ToLogical(bodyAt);
        float start = _delay + order * _stagger;

        var s = DOTween.Sequence().SetLink(gameObject);
        s.AppendInterval(start);

        // the rattle: both parts jitter side to side, dying down, while the glow builds
        float wave = _rattleTime * _rattleRate * Mathf.PI * 2f;
        s.Append(DOTween.To(() => 0f, t =>
        {
            Vector3 dx = new Vector3(LogicalFrame.Units(Mathf.Sin(t * wave) * _rattleAmp * k * (1f - t)), 0f, 0f);
            shackle.transform.localPosition = hinge + dx;
            body.transform.localPosition = bodyAt + dx;
            glow.color = Fade(_glowColor, _glowColor.a * t * _glowBuild);
        }, 1f, _rattleTime).SetEase(Ease.Linear));

        // the click: the shackle springs open, the cell opens, a flash and a ring
        s.AppendCallback(() =>
        {
            shackle.transform.localPosition = hinge;
            body.transform.localPosition = bodyAt;
            Open(i);
            UiSfx.Play(_clickSfx);
        });
        s.Append(shackle.transform.DOLocalRotate(new Vector3(0f, 0f, _shackleAngle), _clickTime).SetEase(Ease.OutBack));
        s.Join(shackle.transform.DOLocalMoveY(hinge.y + LogicalFrame.Units(_shackleLift * k), _clickTime).SetEase(Ease.OutBack));
        s.Join(DOTween.To(() => 1f, a => glow.color = Fade(_glowColor, _glowColor.a * a), 0f, _flashTime).SetEase(Ease.OutQuad));
        s.Join(DOTween.To(() => 1f, a => ring.Draw(ringAt.x, ringAt.y, a, _ringColor, _ringOrder), 0f, _ringTime)
            .SetEase(Ease.OutQuad).OnComplete(ring.Hide));

        // the open lock hops off and fades
        s.Insert(start + _rattleTime + _clickTime + _openHold, Fly(shackle, body, k));
        s.OnComplete(() =>
        {
            _plays[i] = null;
            Hide(i);
        });
        _plays[i] = s;
    }

    private Sequence Fly(SpriteRenderer shackle, SpriteRenderer body, float k)
    {
        var f = DOTween.Sequence();
        float rise = LogicalFrame.Units(_flyRise * k);
        FlyPart(f, shackle, rise);
        FlyPart(f, body, rise);
        return f;
    }

    // From wherever the click left it: the rise is relative, read when the flight starts.
    private void FlyPart(Sequence f, SpriteRenderer part, float rise)
    {
        var t = part.transform;
        f.Join(t.DOLocalMoveY(rise, _flyTime).SetRelative().SetEase(Ease.OutQuad));
        f.Join(t.DOScale(t.localScale.x * _flyScale, _flyTime).SetEase(Ease.OutQuad));
        f.Join(part.DOFade(0f, _flyTime).SetEase(Ease.InQuad));
    }

    // Ends every unlock at once: the cells open, the parts go (a run left, the cells re-laid).
    public void Stop()
    {
        if (_plays == null) return;
        for (int i = 0; i < _plays.Length; i++)
        {
            _plays[i]?.Kill();
            _plays[i] = null;
            Hide(i);
        }
    }

    // The cell gets its own sprite back and its owner opens it.
    private void Open(int i)
    {
        var cell = _cells[i];
        if (cell == null) return;
        _cells[i] = null;
        cell.sprite = _restore[i];
        var open = _onOpen[i];
        _onOpen[i] = null;
        open?.Invoke();
    }

    private void Hide(int i)
    {
        Open(i);
        _shackles[i].enabled = false;
        _bodies[i].enabled = false;
        _glows[i].enabled = false;
        _rings[i].Hide();
    }

    private int Free()
    {
        for (int i = 0; i < _plays.Length; i++) if (_plays[i] == null) return i;
        return -1;
    }

    private static void Show(SpriteRenderer sr, Vector3 at, Vector3 scale, Color color)
    {
        sr.enabled = true;
        sr.color = color;
        var t = sr.transform;
        t.localPosition = at;
        t.localRotation = Quaternion.identity;
        t.localScale = scale;
    }

    // A point px of a baked cell from its top-left (y down), in the cell's own space (y up).
    private static Vector3 CellPoint(Vector2 px) => new Vector3(LogicalFrame.Units(px.x), -LogicalFrame.Units(px.y), 0f);

    private static Color Fade(Color c, float a)
    {
        c.a = a;
        return c;
    }
}
