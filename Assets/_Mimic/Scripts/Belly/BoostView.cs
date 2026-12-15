using System.Collections.Generic;
using TMPro;
using UnityEngine;

// The passive items' boosts in the belly (the user's calls, 2026-11-06; not in the demo, whose drag drew a dashed gold
// ring and a star on each item a drop would team up with):
// - A booster (an item with a passive) held in the belly, or dragged to where it would land in it (BellyGestures.
//   BellySpot: a good place, a belly twin it merges into, an item it swaps with), shows its zone: every open cell it
//   reaches (Bag.ZoneCells) as a gold square, over the items. An up arrow bobs on each belly item it would boost there.
//   Held anywhere else (in the tray, on the shelf, dragged where it would not land in the belly) it shows its whole
//   reach (Bag.ReachCells) round it as it shows, turned with it on the shelf, over the tray and the shelf (the user's
//   call, 2026-11-09). Not while it aims a spit.
// - An active item dragged to where a belly booster would boost it carries the arrow itself, on the ghost.
// - Let go in the belly (a drop, a swap: FxKind.Boost from BellyGestures), or a star up from a merge (RunManager.Merge:
//   only what it gives), motes fly from each booster to each item it boosts; where they land a ring flashes and the
//   boost pops up over the item: "+27%" and its stat's icon (sword: damage, timer: speed), a second row for an
//   evolution's extra stat on the other one.
// Positions follow the items as they lie; a boost whose booster or target leaves the belly stops. Ticked by BellyView
// after DragView (the ghost's pose). Every sprite and text is a pool in the prefab; a boost has slot s: motes
// s * MotesPerBoost.., ring s, pop-up rows s * 2 and s * 2 + 1.
public class BoostView : MonoBehaviour
{
    // The zone and the arrows come in after the press like the merge lines (DragView), so a tap hardly shows them.
    private const float ShowDelay = 0.1f;
    private const float ShowFade = 0.15f;
    // A zone square: the cell's glow (Fx/cell_glow), its alpha dipping by up to ZonePulse, and a frame ZoneInset inside
    // the cell (Ui/box_frame, sliced).
    private const float ZoneInset = 6f;
    private const float ZonePulse = 0.35f;
    private const float ZonePulseSpeed = 5f;
    // Off the belly the zone (fill, its frame one over) goes over the tray and the shelf and their items, under the
    // merge lines and the held item; in the belly it keeps the prefab's order, over the belly items.
    private const int LooseZoneOrder = SortingBand.Drag - 20;
    // The arrow (Ui/stat_arrow): ArrowScale at a baked cell, its centre ArrowIn of a cell in from the top-right corner
    // of the item's top row, bobbing ArrowBob px.
    private const float ArrowScale = 1.5f;
    private const float ArrowIn = 0.24f;
    private const float ArrowBob = 3f;
    private const float ArrowBobSpeed = 7f;
    // The motes of a boost: MotesPerBoost, MoteGap apart, each MoteFlight long on a bow MoteBow of the way out to one
    // side (the next boost's to the other), fanned MoteFan apart and lifted MoteLift. A drop's set off DropDelay after
    // it, a merge's MergeDelay (after its pop).
    public const int MotesPerBoost = 5;
    private const float MoteGap = 0.06f;
    private const float MoteFlight = 0.42f;
    private const float MoteBow = 0.28f;
    private const float MoteFan = 0.09f;
    private const float MoteLift = 0.2f;
    private const float MoteRadius = 7f;
    private const float MoteGlow = 2.8f;
    private const float DropDelay = 0.05f;
    private const float MergeDelay = 0.3f;
    // Where the first mote lands: a ring widening from RingFrom to RingTo px over RingLife.
    private const float RingLife = 0.35f;
    private const float RingFrom = 22f;
    private const float RingTo = 58f;
    // The pop-up, from the first mote's landing, PopLife long: it swells to PopSwell over PopIn and settles over PopSettle,
    // rises PopRise from PopAbove of a cell over the item's middle, and fades over its last PopFade. A row RowStep over
    // the one before on the same item, RowDelay later. Its icon IconSize, IconGap before the number.
    private const float PopLife = 1.1f;
    private const float PopIn = 0.12f;
    private const float PopSettle = 0.1f;
    private const float PopSwell = 1.2f;
    private const float PopRise = 34f;
    private const float PopAbove = 0.3f;
    private const float PopFade = 0.3f;
    private const float RowStep = 32f;
    private const float RowDelay = 0.12f;
    private const float IconSize = 30f;
    private const float IconGap = 4f;
    // As baked: Fx/dot radius 16, Fx/glow_linear 64, Fx/ring_glow 50; the pack's icons are 128 px.
    private const float DotSpriteRadius = 16f;
    private const float GlowSpriteRadius = 64f;
    private const float RingSpriteRadius = 50f;
    private const float IconSpriteSize = 128f;

    private struct Boost
    {
        public bool Live;
        // Drawn last frame: a slot that dies is hidden once.
        public bool Shown;
        public ItemInstance From;
        public ItemInstance To;
        // Seconds since the motes set off (below 0 while it waits).
        public float T;
        // The motes' bow, signed by side; the pop-up's first row among those on its item, and its rows (0..2).
        public float Bow;
        public int Row;
        public int Rows;
    }

    [Header("Zone: a cell a slot")]
    [SerializeField] private SpriteRenderer[] _zoneFills;
    [SerializeField] private SpriteRenderer[] _zoneFrames;
    [Header("Arrows: on belly items, and over the drag ghost")]
    [SerializeField] private SpriteRenderer[] _arrows;
    [SerializeField] private SpriteRenderer _ghostArrow;
    [Header("Boost slots (a ring each)")]
    [SerializeField] private SpriteRenderer[] _motes;
    [SerializeField] private SpriteRenderer[] _moteGlows;
    [SerializeField] private SpriteRenderer[] _rings;
    [SerializeField] private TMP_Text[] _texts;
    [SerializeField] private SpriteRenderer[] _icons;
    [SerializeField] private Sprite _damageIcon;
    [SerializeField] private Sprite _speedIcon;

    [Header("Colours")]
    [SerializeField] private Color _zoneFill;
    [SerializeField] private Color _zoneFrame;
    [SerializeField] private Color _arrow;
    [SerializeField] private Color _mote;
    [SerializeField] private Color _moteGlow;
    [SerializeField] private Color _ring;
    [SerializeField] private Color _text;
    [SerializeField] private Color _icon;

    private readonly List<Cell> _zone = new List<Cell>(16);
    private readonly List<ItemInstance> _items = new List<ItemInstance>(8);
    // The shelf as laid this frame, to find a pressed shelf item's spot.
    private readonly ShelfSpot[] _shelf = new ShelfSpot[BellyLayout.ShelfCapacity];
    private Boost[] _boosts;
    // Each pop-up row's text and icon x from the row's middle (logical px at scale 1), set with its number.
    private float[] _textDx;
    private float[] _iconDx;
    private int _zoneShown;
    private int _arrowsShown;
    // The zone's orders in the belly (the prefab's), and whether it is drawn off the belly (LooseZoneOrder) now.
    private int _fillOrder;
    private int _frameOrder;
    private bool _zoneLoose;

    private void Init()
    {
        if (_boosts != null) return;
        _boosts = new Boost[_rings.Length];
        _textDx = new float[_texts.Length];
        _iconDx = new float[_texts.Length];
        _fillOrder = _zoneFills[0].sortingOrder;
        _frameOrder = _zoneFrames[0].sortingOrder;
    }

    // Every boost stops (the run left).
    public void Clear()
    {
        Init();
        for (int i = 0; i < _boosts.Length; i++)
        {
            _boosts[i].Live = false;
            _boosts[i].From = _boosts[i].To = null;
            if (_boosts[i].Shown) Hide(i);
            _boosts[i].Shown = false;
        }
    }

    // `it` landed in the belly, or a merge raised it (merged: only what it gives): its boosts set off.
    public void Play(RunManager run, ItemInstance it, bool merged)
    {
        Init();
        if (it == null || !it.InBag) return;
        var bag = run.Bag;
        float delay = merged ? MergeDelay : DropDelay;
        bag.CollectBoosted(it, it.Star, it.Cells, it.Gx, it.Gy, null, _items);
        for (int i = 0; i < _items.Count; i++) Launch(run, it, _items[i], delay);
        if (merged) return;
        bag.CollectBoosters(it, it.Cells, it.Gx, it.Gy, null, _items);
        for (int i = 0; i < _items.Count; i++) Launch(run, _items[i], it, delay);
    }

    public void Tick(RunManager run, BellyGestures g, DragView drag, float time, float dt)
    {
        if (g == null) return;
        Init();
        var fr = g.Frame;
        DrawHeld(run, g, drag, fr, time);
        for (int i = 0; i < _boosts.Length; i++)
        {
            ref var b = ref _boosts[i];
            if (b.Live)
            {
                b.T += dt;
                if (!b.From.InBag || !b.To.InBag || b.T > End(b))
                {
                    b.Live = false;
                    b.From = b.To = null;
                }
            }
            if (b.Live)
            {
                DrawBoost(fr, b, i);
                b.Shown = true;
            }
            else if (b.Shown)
            {
                Hide(i);
                b.Shown = false;
            }
        }
    }

    // ---- held: the zone and the arrows ----

    private void DrawHeld(RunManager run, BellyGestures g, DragView drag, BellyFrame fr, float time)
    {
        int zone = 0, arrows = 0;
        bool ghost = false;
        var it = g.Item;
        float a = g.Pressed && it != null ? Mathf.Clamp01((g.HeldFor - ShowDelay) / ShowFade) : 0f;
        bool booster = a > 0f && it.Def.Passive.IsPassive;
        if (a > 0f && Spot(g, out int gx, out int gy, out var cells, out int star, out var replaces))
        {
            var bag = run.Bag;
            if (booster)
            {
                bag.ZoneCells(cells, gx, gy, Bag.ReachesDiagonally(it.Def, star), _zone);
                SetZoneOrder(false);
                zone = DrawZone(fr.X0, fr.Top, fr.Cell, 0f, 0f, 0f, a, time);
                bag.CollectBoosted(it, star, cells, gx, gy, replaces, _items);
                for (int i = 0; i < _items.Count && arrows < _arrows.Length; i++, arrows++)
                {
                    var n = _items[i];
                    PlaceArrow(_arrows[arrows], n.Cells, fr.CellX(n.Gx), fr.CellY(n.Gy), fr.Cell, a, time, arrows);
                }
            }
            else if (g.Dragging && drag.GhostLifted)
            {
                bag.CollectBoosters(it, cells, gx, gy, replaces, _items);
                ghost = _items.Count > 0;
                if (ghost)
                {
                    var p = drag.GhostPose;
                    PlaceArrow(_ghostArrow, it.Cells, p.X, p.Y, p.Cell, a, time, 0);
                }
            }
        }
        else if (booster && LoosePose(run, g, drag, out var pose))
        {
            // Not landing in the belly: its whole reach round it as it shows, nothing to boost.
            Bag.ReachCells(it.Cells, Bag.ReachesDiagonally(it.Def, it.Star), _zone);
            ShapeMath.Bounds(it.Cells, out int bw, out int bh);
            SetZoneOrder(true);
            zone = DrawZone(pose.X, pose.Y, pose.Cell, pose.Tilt, pose.X + bw * pose.Cell / 2f, pose.Y + bh * pose.Cell / 2f, a, time);
        }
        for (int i = zone; i < _zoneShown; i++)
        {
            _zoneFills[i].enabled = false;
            _zoneFrames[i].enabled = false;
        }
        _zoneShown = zone;
        for (int i = arrows; i < _arrowsShown; i++) _arrows[i].enabled = false;
        _arrowsShown = arrows;
        if (!ghost && _ghostArrow.enabled) _ghostArrow.enabled = false;
    }

    // Where the held item is in the belly until the drag begins, then where it would land in it.
    private static bool Spot(BellyGestures g, out int gx, out int gy, out IReadOnlyList<Cell> cells, out int star, out ItemInstance replaces)
    {
        if (g.Dragging) return g.BellySpot(out gx, out gy, out cells, out star, out replaces);
        var it = g.Item;
        gx = it.Gx;
        gy = it.Gy;
        cells = it.Cells;
        star = it.Star;
        replaces = null;
        return it.InBag;
    }

    // Where a held item that would not land in the belly shows (its grid's top-left, cell and tilt): where it lies in
    // the tray or on the shelf until the drag begins, then the ghost, lifted under the finger or lying on the shelf.
    // False while it aims a spit and for loot on the floor past the shelf.
    private bool LoosePose(RunManager run, BellyGestures g, DragView drag, out ItemPose pose)
    {
        pose = default;
        var it = g.Item;
        var fr = g.Frame;
        if (g.Dragging)
        {
            if (g.Zone == DropZone.Spit) return false;
            if (drag.GhostLifted)
            {
                pose = drag.GhostPose;
                return true;
            }
            // Not lifted: it lies on the shelf where it would land (DragView).
            if (g.Zone != DropZone.Shelf || !g.Valid) return false;
            pose = ShelfPose(g.ShelfDrop);
            return true;
        }
        if (it.InTray)
        {
            pose.X = fr.TrayX0(run.Tray) + it.Tx * fr.Cell;
            pose.Y = fr.TrayTop + it.Ty * fr.Cell;
            pose.Cell = fr.Cell;
            return true;
        }
        if (g.From != DragSource.Floor || run.Phase != RunPhase.Prep) return false;
        var floor = run.Combat.Floor;
        int n = BellyLayout.LayShelf(fr.Cell, floor, _shelf);
        for (int i = 0; i < n; i++)
        {
            if (floor[i].Item != it || floor[i].State != FloorState.Floor) continue;
            pose = ShelfPose(_shelf[i]);
            return true;
        }
        return false;
    }

    private static ItemPose ShelfPose(in ShelfSpot s) =>
        new ItemPose { X = s.X - s.Bw * s.Cell / 2f, Y = s.Y - s.Bh * s.Cell / 2f, Cell = s.Cell, Tilt = s.Tilt };

    // The zone in the belly's band, or off the belly over the tray and the shelf.
    private void SetZoneOrder(bool loose)
    {
        if (loose == _zoneLoose) return;
        _zoneLoose = loose;
        int fill = loose ? LooseZoneOrder : _fillOrder, frame = loose ? LooseZoneOrder + 1 : _frameOrder;
        for (int i = 0; i < _zoneFills.Length; i++) _zoneFills[i].sortingOrder = fill;
        for (int i = 0; i < _zoneFrames.Length; i++) _zoneFrames[i].sortingOrder = frame;
    }

    // A square on each _zone cell of a grid with its top-left on (x0, y0), cs a cell, turned `tilt` degrees clockwise
    // about (cx, cy) as ItemView turns a shelf item.
    private int DrawZone(float x0, float y0, float cs, float tilt, float cx, float cy, float a, float time)
    {
        int n = Mathf.Min(_zone.Count, Mathf.Min(_zoneFills.Length, _zoneFrames.Length));
        float k = cs / ItemView.BakedCell, inset = ZoneInset * k;
        var fill = _zoneFill;
        fill.a *= a * (1f - ZonePulse * (0.5f + 0.5f * Mathf.Sin(time * ZonePulseSpeed)));
        var frame = _zoneFrame;
        frame.a *= a;
        var scale = new Vector3(k, k, 1f);
        var turn = Quaternion.Euler(0f, 0f, -tilt);
        var pivot = LogicalFrame.ToWorld(cx, cy);
        bool turned = tilt != 0f;
        for (int i = 0; i < n; i++)
        {
            float x = x0 + _zone[i].X * cs, y = y0 + _zone[i].Y * cs;
            // Fx/cell_glow has its pivot on the cell's top-left corner, as the drop cells (DragView).
            var f = _zoneFills[i];
            f.enabled = true;
            f.color = fill;
            f.transform.localScale = scale;
            f.transform.localPosition = LogicalFrame.ToWorld(x, y);
            var e = _zoneFrames[i];
            e.enabled = true;
            e.color = frame;
            SpriteFit.ContentRect(e, x + inset, y + inset, cs - 2f * inset, cs - 2f * inset);
            Turn(f.transform, turn, pivot, turned);
            Turn(e.transform, turn, pivot, turned);
        }
        return n;
    }

    // Swings a square placed square round `pivot` by `turn`.
    private static void Turn(Transform t, Quaternion turn, Vector3 pivot, bool turned)
    {
        t.localRotation = turn;
        if (turned) t.localPosition = pivot + turn * (t.localPosition - pivot);
    }

    // On the right end of the item's top row (cells with their origin on x0, y0, cs a cell), bobbing.
    private void PlaceArrow(SpriteRenderer sr, IReadOnlyList<Cell> cells, float x0, float y0, float cs, float a, float time, int index)
    {
        int top = int.MaxValue, right = int.MinValue;
        for (int i = 0; i < cells.Count; i++)
        {
            var c = cells[i];
            if (c.Y < top || (c.Y == top && c.X > right))
            {
                top = c.Y;
                right = c.X;
            }
        }
        float k = cs / ItemView.BakedCell;
        float bob = Mathf.Sin(time * ArrowBobSpeed + index * 0.9f) * ArrowBob * k;
        float x = x0 + (right + 1f - ArrowIn) * cs, y = y0 + (top + ArrowIn) * cs - bob;
        Put(sr, LogicalFrame.ToWorld(x, y), ArrowScale * k, _arrow, a);
    }

    // ---- let go: motes, ring, pop-up ----

    private void Launch(RunManager run, ItemInstance from, ItemInstance to, float delay)
    {
        int s = Slot(from, to);
        int row = RowsOn(to, s);
        ref var b = ref _boosts[s];
        b.Live = true;
        b.From = from;
        b.To = to;
        b.T = -delay;
        b.Bow = (s % 2 == 0 ? 1f : -1f) * MoteBow;
        b.Row = row;
        // What it gives, as Bag.Recompute adds it: the buff, and an evolution's extra stat (one row when the same stat).
        var stat = from.Def.Passive.Stat;
        var fx = from.Fx;
        float main = run.Bag.BuffValue(from.Def, from.Star, run.Mut(MutationId.Greed)), extra = fx.ExtraVal;
        if (extra > 0f && fx.ExtraStat == stat)
        {
            main += extra;
            extra = 0f;
        }
        int rows = 0;
        if (main > 0f) SetRow(s, rows++, stat, main);
        if (extra > 0f) SetRow(s, rows++, fx.ExtraStat, extra);
        b.Rows = rows;
    }

    // The pair's own slot while it still plays (it starts over), else a free one, else the one furthest along.
    private int Slot(ItemInstance from, ItemInstance to)
    {
        int free = -1, furthest = 0;
        for (int i = 0; i < _boosts.Length; i++)
        {
            var b = _boosts[i];
            if (b.Live && b.From == from && b.To == to) return i;
            if (!b.Live && free < 0) free = i;
            if (b.T > _boosts[furthest].T) furthest = i;
        }
        return free >= 0 ? free : furthest;
    }

    // The rows the other boosts playing on `to` take: a new pop-up goes over them.
    private int RowsOn(ItemInstance to, int self)
    {
        int rows = 0;
        for (int i = 0; i < _boosts.Length; i++)
        {
            var b = _boosts[i];
            if (i != self && b.Live && b.To == to) rows = Mathf.Max(rows, b.Row + b.Rows);
        }
        return rows;
    }

    // "+27%" and the stat's icon before it, centred on the row's middle.
    private void SetRow(int slot, int row, StatKind stat, float val)
    {
        int j = slot * 2 + row;
        if (j >= _texts.Length) return;
        var t = _texts[j];
        t.color = _text;
        t.SetText("+{0}%", JsMath.Round(val * 100f));
        float tw = t.GetPreferredValues().x * LogicalFrame.PixelsPerUnit, w = IconSize + IconGap + tw;
        _iconDx[j] = (IconSize - w) / 2f;
        _textDx[j] = (w - tw) / 2f;
        _icons[j].sprite = stat == StatKind.Dmg ? _damageIcon : _speedIcon;
    }

    private static float End(in Boost b)
    {
        float end = Mathf.Max((MotesPerBoost - 1) * MoteGap + MoteFlight, MoteFlight + RingLife);
        if (b.Rows > 0) end = Mathf.Max(end, MoteFlight + (b.Row + b.Rows - 1) * RowDelay + PopLife);
        return end;
    }

    private void DrawBoost(BellyFrame fr, in Boost b, int s)
    {
        fr.ItemCenter(b.From, out float fx, out float fy);
        fr.ItemCenter(b.To, out float tx, out float ty);
        float k = fr.ArtScale;
        var from = new Vector2(fx, fy);
        var to = new Vector2(tx, ty);
        var d = to - from;
        float dist = d.magnitude;
        var side = dist > 0f ? new Vector2(-d.y, d.x) / dist : Vector2.zero;
        var mid = (from + to) * 0.5f;
        for (int m = 0; m < MotesPerBoost; m++)
        {
            int j = s * MotesPerBoost + m;
            if (j >= _motes.Length) break;
            float u = (b.T - m * MoteGap) / MoteFlight;
            bool on = u > 0f && u < 1f;
            if (!on)
            {
                _motes[j].enabled = false;
                _moteGlows[j].enabled = false;
                continue;
            }
            // A quadratic bow from the booster to the item, eased in and out.
            float bow = (b.Bow + (m - (MotesPerBoost - 1) / 2f) * MoteFan) * dist;
            var ctrl = mid + side * bow + new Vector2(0f, -MoteLift * dist);
            float e = u * u * (3f - 2f * u), ie = 1f - e;
            var p = ie * ie * from + 2f * ie * e * ctrl + e * e * to;
            var at = LogicalFrame.ToWorld(p.x, p.y);
            float r = MoteRadius * k * (0.6f + 0.4f * Mathf.Sin(Mathf.PI * u)), a = Mathf.Clamp01(u / 0.1f);
            Put(_motes[j], at, r / DotSpriteRadius, _mote, a);
            Put(_moteGlows[j], at, r * MoteGlow / GlowSpriteRadius, _moteGlow, a);
        }
        float landed = b.T - MoteFlight;
        var ring = _rings[s];
        if (landed >= 0f && landed < RingLife)
        {
            float v = landed / RingLife, grow = 1f - (1f - v) * (1f - v);
            Put(ring, LogicalFrame.ToWorld(tx, ty), Mathf.Lerp(RingFrom, RingTo, grow) * k / RingSpriteRadius, _ring, 1f - v);
        }
        else ring.enabled = false;
        for (int row = 0; row < 2; row++)
        {
            int j = s * 2 + row;
            if (j >= _texts.Length) break;
            float pt = landed - (b.Row + row) * RowDelay;
            bool on = row < b.Rows && pt >= 0f && pt < PopLife;
            var t = _texts[j];
            if (t.enabled != on) t.enabled = on;
            if (!on)
            {
                _icons[j].enabled = false;
                continue;
            }
            float sc = pt < PopIn ? Mathf.Lerp(0.4f, PopSwell, pt / PopIn) : Mathf.Lerp(PopSwell, 1f, (pt - PopIn) / PopSettle);
            float v = pt / PopLife, rise = PopRise * (1f - (1f - v) * (1f - v) * (1f - v));
            float a = Mathf.Clamp01((PopLife - pt) / PopFade);
            float y = ty - PopAbove * fr.Cell - rise - (b.Row + row) * RowStep;
            t.transform.localPosition = LogicalFrame.ToWorld(tx + _textDx[j] * sc, y);
            t.transform.localScale = new Vector3(sc, sc, 1f);
            t.alpha = a;
            Put(_icons[j], LogicalFrame.ToWorld(tx + _iconDx[j] * sc, y), IconSize / IconSpriteSize * sc, _icon, a);
        }
    }

    private void Hide(int s)
    {
        for (int m = 0; m < MotesPerBoost; m++)
        {
            int j = s * MotesPerBoost + m;
            if (j >= _motes.Length) break;
            _motes[j].enabled = false;
            _moteGlows[j].enabled = false;
        }
        _rings[s].enabled = false;
        for (int row = 0; row < 2; row++)
        {
            int j = s * 2 + row;
            if (j >= _texts.Length) break;
            _texts[j].enabled = false;
            _icons[j].enabled = false;
        }
    }

    private static void Put(SpriteRenderer sr, Vector3 at, float scale, Color c, float a)
    {
        sr.enabled = true;
        sr.transform.localPosition = at;
        sr.transform.localScale = new Vector3(scale, scale, 1f);
        c.a *= a;
        sr.color = c;
    }
}
