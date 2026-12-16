using System.Collections.Generic;

// The Mimic's belly: a Bag Fight grid of polyomino items. Passive items buff the active items
// sharing an edge with them (demo: bag.js). A component on the Game's Belly object; RunManager clears it
// for every run (Prepare).
public class Bag : UnityEngine.MonoBehaviour
{
    private static readonly Cell[] Orth = { new Cell(1, 0), new Cell(-1, 0), new Cell(0, 1), new Cell(0, -1) };

    private Rules _rules;
    private bool[,] _open;
    private ItemInstance[,] _grid;
    private readonly List<ItemInstance> _items = new List<ItemInstance>(32);
    private readonly List<ItemInstance> _near = new List<ItemInstance>(16);
    private readonly List<Cell> _rotated = new List<Cell>(4);
    private readonly List<Cell> _nudges = new List<Cell>(24);

    public int Cols { get; private set; }
    public int Rows { get; private set; }
    public int GrowIdx { get; private set; }
    // False until Prepare: the bag is a scene component now, so RunManager.Tick sees it from the first
    // menu frame, before any run has given it Rules.
    [System.NonSerialized] public bool Dirty;

    // A new run: an empty belly with only the starting cells open.
    public void Prepare(Rules rules)
    {
        _rules = rules;
        if (_open == null || Cols != rules.Layout.Cols || Rows != rules.Layout.Rows)
        {
            Cols = rules.Layout.Cols;
            Rows = rules.Layout.Rows;
            _open = new bool[Rows, Cols];
            _grid = new ItemInstance[Rows, Cols];
        }
        System.Array.Clear(_open, 0, _open.Length);
        System.Array.Clear(_grid, 0, _grid.Length);
        _items.Clear();
        GrowIdx = 0;
        Dirty = true;
        foreach (var c in rules.Mimic.StartCells) _open[c.Y, c.X] = true;
    }

    public IReadOnlyList<ItemInstance> Items => _items;
    // The same list for the sim's own foreach loops: List<T>'s enumerator is a struct, the interface's is boxed.
    internal List<ItemInstance> ItemList => _items;

    public bool Inside(int x, int y) => x >= 0 && y >= 0 && x < Cols && y < Rows;
    public bool IsOpen(int x, int y) => Inside(x, y) && _open[y, x];
    public ItemInstance At(int x, int y) => Inside(x, y) ? _grid[y, x] : null;
    // Every cell open. Not GrowIdx at the end alone: a save from before 2026-12-15 may hold cells the free slots for an
    // ad opened out of GrowOrder.
    public bool Full => ClosedCount() == 0;

    public int OpenCount()
    {
        int n = 0;
        for (int y = 0; y < Rows; y++) for (int x = 0; x < Cols; x++) if (_open[y, x]) n++;
        return n;
    }

    // Opens up to n more cells in GrowOrder; the opened cells are appended to `opened`.
    public void Grow(int n, List<Cell> opened)
    {
        var order = _rules.Mimic.GrowOrder;
        while (n > 0 && GrowIdx < order.Count)
        {
            var c = order[GrowIdx++];
            if (_open[c.Y, c.X]) continue;
            _open[c.Y, c.X] = true;
            opened?.Add(c);
            n--;
        }
    }

    // Closed cells GrowOrder still has to open (none: Full).
    public int ClosedCount()
    {
        var order = _rules.Mimic.GrowOrder;
        int n = 0;
        for (int i = GrowIdx; i < order.Count; i++) if (!_open[order[i].Y, order[i].X]) n++;
        return n;
    }

    public bool CanPlace(ItemInstance it, int gx, int gy) => CanPlace(it, it.Cells, gx, gy);

    private bool CanPlace(ItemInstance it, List<Cell> cells, int gx, int gy)
    {
        foreach (var c in cells)
        {
            int x = gx + c.X, y = gy + c.Y;
            if (!IsOpen(x, y)) return false;
            var o = _grid[y, x];
            if (o != null && o != it) return false;
        }
        return true;
    }

    public void Place(ItemInstance it, int gx, int gy)
    {
        Remove(it);
        it.Gx = gx;
        it.Gy = gy;
        foreach (var c in it.Cells) _grid[gy + c.Y, gx + c.X] = it;
        _items.Add(it);
        Dirty = true;
    }

    // Where the item is in the belly's list (its draw and buff order), -1 if it is not in the belly.
    public int IndexOf(ItemInstance it) => _items.IndexOf(it);

    // Place, at index `at` of the list instead of its end: puts back an item a preview took out, in its own order
    // (RunManager.BellyStatsIf).
    public void PlaceAt(ItemInstance it, int gx, int gy, int at)
    {
        Place(it, gx, gy);
        _items.RemoveAt(_items.Count - 1);
        _items.Insert(System.Math.Min(at, _items.Count), it);
    }

    // Out of the belly an item has no neighbours, so it keeps none of their buffs (its info card showed a stale "+15%"
    // on an item dragged out, or put in the tray).
    public void Remove(ItemInstance it)
    {
        int i = _items.IndexOf(it);
        if (i < 0) return;
        _items.RemoveAt(i);
        for (int y = 0; y < Rows; y++) for (int x = 0; x < Cols; x++) if (_grid[y, x] == it) _grid[y, x] = null;
        it.Gx = it.Gy = -1;
        it.ClearBuffs();
        Dirty = true;
    }

    // Rotate in place; if it no longer fits, try nudging it around (demo: Bag.tryRotate, ShapeMath.TurnNudges).
    public bool TryRotate(ItemInstance it)
    {
        ShapeMath.Rotate(it.Def.Shape, it.Rot + 1, _rotated);
        ShapeMath.TurnNudges(it.Cells, _rotated, _nudges);
        int gx = it.Gx, gy = it.Gy;
        for (int i = 0; i < _nudges.Count; i++)
        {
            var d = _nudges[i];
            if (!CanPlace(it, _rotated, gx + d.X, gy + d.Y)) continue;
            Remove(it);
            it.SetRot(it.Rot + 1);
            Place(it, gx + d.X, gy + d.Y);
            return true;
        }
        return false;
    }

    // Items sharing an edge (or, with diagonal, any of the 8 surrounding cells), in first-seen order.
    // The returned list is reused: copy it before calling again.
    public List<ItemInstance> Neighbors(ItemInstance it, bool diagonal)
    {
        _near.Clear();
        foreach (var c in it.Cells)
        {
            int x = it.Gx + c.X, y = it.Gy + c.Y;
            if (diagonal)
            {
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) AddNear(it, At(x + dx, y + dy));
            }
            else
            {
                foreach (var d in Orth) AddNear(it, At(x + d.X, y + d.Y));
            }
        }
        return _near;
    }

    private void AddNear(ItemInstance self, ItemInstance o)
    {
        if (o != null && o != self && !_near.Contains(o)) _near.Add(o);
    }

    // Waves cleared this run (RunManager.Wave keeps it): a PerWave passive's buff (the Golden Seed) grows with it.
    [System.NonSerialized] public int Waves;
    private readonly OnHitDef _infuse = new OnHitDef();

    // Recompute every adjacency buff (demo: Bag.recompute). Called when Dirty. Resonance (the item set of 2026-12-15):
    // an active item gains Combat.Resonance damage for each touching item of its role (type). A passive buffs the active items
    // it reaches (PassesTo) and infuses its status into their hits (PassiveDef.Infuse, or its evolution's GrantOnHit);
    // several cores add up, the stronger of a kind wins.
    public void Recompute(int greedLevel)
    {
        Dirty = false;
        foreach (var it in _items) it.ClearBuffs();
        float res = _rules.Combat.Resonance;
        foreach (var p in _items)
        {
            if (p.Fx.Ward)
            {
                p.Warded = true;
                foreach (var n in Neighbors(p, false)) n.Warded = true;
            }
            if (res <= 0 || !p.IsActive) continue;
            var type = p.Def.Type;
            if (type == ItemTags.None) continue;
            int k = 0;
            foreach (var n in Neighbors(p, false)) if (n.Def.Type == type) k++;
            p.Resonance = k;
            p.DmgMul += k * res;
        }
        foreach (var p in _items)
        {
            var fx = p.Fx;
            var pv = p.Def.Passive;
            if (!pv.IsPassive) continue;
            float val = BuffValue(p.Def, p.Star, greedLevel);
            _infuse.Clear();
            _infuse.OverlayWith(pv.Infuse);
            _infuse.OverlayWith(fx.GrantOnHit);
            // A core's burn and poison grow with its stars as a buff does (Star.Buff); its times and chill do not.
            var buff = _rules.Star.Buff;
            float k = p.Star >= 0 && p.Star < buff.Count ? buff[p.Star] : 1f;
            _infuse.BurnDps *= k;
            _infuse.PoisonDps *= k;
            bool infuse = _infuse.Any || fx.GrantPierce;
            foreach (var n in Neighbors(p, fx.Diag))
            {
                if (!PassesTo(p.Def, n)) continue;
                if (val > 0) AddStat(n, pv.Stat, val);
                if (fx.ExtraVal > 0) AddStat(n, fx.ExtraStat, fx.ExtraVal);
                if (infuse)
                {
                    n.HasGrant = true;
                    n.GrantOnHit.MergeWith(_infuse);
                    n.GrantPierce |= fx.GrantPierce;
                }
                n.Buffs.Add(p);
            }
        }
    }

    private static void AddStat(ItemInstance n, StatKind stat, float val)
    {
        switch (stat)
        {
            case StatKind.Dmg: n.DmgMul += val; break;
            case StatKind.Spd: n.SpdMul += val; break;
            case StatKind.Crit: n.CritAdd += val; break;
            case StatKind.CritDmg: n.CritDmgAdd += val; break;
        }
    }

    // ---- boosts from a spot (not in the demo): the boost zone, its arrows and its motes (BoostView) ----

    // The buff a passive of `def` gives every item it reaches at `star`: x waves cleared for a PerWave one (the Golden
    // Seed), and a Treasure item's grows with Super Boost (Greed).
    public float BuffValue(ItemDef def, int star, int greedLevel)
    {
        float val = def.At(ItemStat.Buff, star, _rules);
        if (def.Passive.PerWave) val *= Waves;
        if (def.HasTag(ItemTags.Treasure)) val *= 1f + greedLevel * _rules.MutVal.Greed;
        return val;
    }

    // Whether a passive of `def` gives its buff to `t` when they touch: only active items take one, of its tag.
    public static bool PassesTo(ItemDef def, ItemInstance t)
    {
        var pv = def.Passive;
        return pv.IsPassive && t.IsActive && (pv.ToAll || t.Def.HasTag(pv.ToTag));
    }

    // Whether a booster of `def` at `star` reaches the 8 cells round each of its cells (an evolution's Diag), not only
    // the 4 sharing an edge.
    public static bool ReachesDiagonally(ItemDef def, int star)
    {
        var evo = def.EvoAt(star);
        return evo != null && evo.Fx.Diag;
    }

    // Whether a shape with `cells` on (gx, gy) touches belly item `n` where it lies (as Neighbors counts it).
    public static bool Touches(IReadOnlyList<Cell> cells, int gx, int gy, ItemInstance n, bool diagonal)
    {
        var other = n.Cells;
        for (int i = 0; i < cells.Count; i++)
        {
            int ax = gx + cells[i].X, ay = gy + cells[i].Y;
            for (int j = 0; j < other.Count; j++)
            {
                int dx = System.Math.Abs(n.Gx + other[j].X - ax), dy = System.Math.Abs(n.Gy + other[j].Y - ay);
                if (diagonal ? dx <= 1 && dy <= 1 && dx + dy > 0 : dx + dy == 1) return true;
            }
        }
        return false;
    }

    // The open cells a booster with `cells` on (gx, gy) reaches, its boost zone: its reach (ReachCells) on that spot,
    // in the belly and open, an item on them or not.
    public void ZoneCells(IReadOnlyList<Cell> cells, int gx, int gy, bool diagonal, List<Cell> into)
    {
        ReachCells(cells, diagonal, into);
        int n = 0;
        for (int i = 0; i < into.Count; i++)
        {
            int x = gx + into[i].X, y = gy + into[i].Y;
            if (IsOpen(x, y)) into[n++] = new Cell(x, y);
        }
        into.RemoveRange(n, into.Count - n);
    }

    // The cells a booster shaped `cells` reaches, on its own grid: the cells round its own (diagonal: the 8 round
    // each), not its own. Off the belly (the tray, the shelf, under the finger) BoostView draws them all round it.
    public static void ReachCells(IReadOnlyList<Cell> cells, bool diagonal, List<Cell> into)
    {
        into.Clear();
        for (int i = 0; i < cells.Count; i++)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if ((dx == 0 && dy == 0) || (!diagonal && dx != 0 && dy != 0)) continue;
                    int x = cells[i].X + dx, y = cells[i].Y + dy;
                    if (Has(cells, x, y) || Has(into, x, y)) continue;
                    into.Add(new Cell(x, y));
                }
        }
    }

    private static bool Has(IReadOnlyList<Cell> cells, int x, int y)
    {
        for (int i = 0; i < cells.Count; i++) if (cells[i].X == x && cells[i].Y == y) return true;
        return false;
    }

    // The belly items booster `p` would buff as a `star` item with `cells` on (gx, gy). `skip`: the item that would
    // leave that place (a merge's twin, a swap's copy). Belly order.
    public void CollectBoosted(ItemInstance p, int star, IReadOnlyList<Cell> cells, int gx, int gy, ItemInstance skip, List<ItemInstance> into)
    {
        into.Clear();
        if (!p.Def.Passive.IsPassive) return;
        bool diagonal = ReachesDiagonally(p.Def, star);
        for (int i = 0; i < _items.Count; i++)
        {
            var n = _items[i];
            if (n != p && n != skip && PassesTo(p.Def, n) && Touches(cells, gx, gy, n, diagonal)) into.Add(n);
        }
    }

    // The belly's boosters that would buff `t` with `cells` on (gx, gy), each with its own reach. `skip` as above.
    public void CollectBoosters(ItemInstance t, IReadOnlyList<Cell> cells, int gx, int gy, ItemInstance skip, List<ItemInstance> into)
    {
        into.Clear();
        if (!t.IsActive) return;
        for (int i = 0; i < _items.Count; i++)
        {
            var p = _items[i];
            if (p != t && p != skip && PassesTo(p.Def, t) && Touches(cells, gx, gy, p, p.Fx.Diag)) into.Add(p);
        }
    }

    public float Armor()
    {
        float a = 0f;
        foreach (var it in _items)
        {
            if (it.Stun > 0) continue;
            float v = it.Def.At(ItemStat.Armor, it.Star, _rules);
            if (v > 0) a += v;
        }
        return a;
    }

    // A save from the 6x5 belly (before 2026-11-03) has a fifth row: it is dropped, and its grow index may count cells
    // of that row, so it goes back to the first cell of GrowOrder still closed.
    public void LoadOpen(List<bool> open, int growIdx)
    {
        for (int y = 0; y < Rows; y++) for (int x = 0; x < Cols; x++) _open[y, x] = open[y * Cols + x];
        var order = _rules.Mimic.GrowOrder;
        int shut = 0;
        while (shut < order.Count && _open[order[shut].Y, order[shut].X]) shut++;
        GrowIdx = System.Math.Min(growIdx, shut);
    }

    public void SaveOpen(List<bool> into)
    {
        into.Clear();
        for (int y = 0; y < Rows; y++) for (int x = 0; x < Cols; x++) into.Add(_open[y, x]);
    }
}
