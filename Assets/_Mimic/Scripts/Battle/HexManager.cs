using System;
using System.Collections.Generic;

// Hexes cast on the belly: aimed at the most valuable spot, warned, then landing
// (demo: combat.js castOnBelly / updateTele).
public class HexManager : UnityEngine.MonoBehaviour
{
    private BattleManager _c;
    private readonly List<Cell> _cand = new List<Cell>(32);
    private readonly List<Cell> _best = new List<Cell>(32);
    private readonly List<Cell> _full = new List<Cell>(30);
    private readonly List<Cell> _empty = new List<Cell>(30);
    private readonly List<ItemInstance> _seen = new List<ItemInstance>(16);

    // Called by BattleManager.Init before the first fight.
    public void Init(BattleManager c) => _c = c;

    // Worth of a candidate: items still working, weighted by star, plus a little noise; -1 = no open cell.
    private float Value(List<Cell> cells)
    {
        var bag = _c.Run.Bag;
        float v = _c.Rng.Next() * _c.T.CastJitter;
        int open = 0;
        _seen.Clear();
        foreach (var c in cells)
        {
            if (bag.IsOpen(c.X, c.Y)) open++;
            var it = bag.At(c.X, c.Y);
            if (it == null || it.Stun > 0 || _seen.Contains(it)) continue;
            _seen.Add(it);
            v += 1 + it.Star;
        }
        return open > 0 ? v : -1f;
    }

    private float _bestValue;

    private void Consider()
    {
        float v = Value(_cand);
        if (v <= _bestValue) return;
        _bestValue = v;
        _best.Clear();
        _best.AddRange(_cand);
    }

    private void Rects(int w, int h)
    {
        var bag = _c.Run.Bag;
        for (int y = 0; y + h <= bag.Rows; y++)
            for (int x = 0; x + w <= bag.Cols; x++)
            {
                _cand.Clear();
                for (int yy = y; yy < y + h; yy++) for (int xx = x; xx < x + w; xx++) _cand.Add(new Cell(xx, yy));
                Consider();
            }
    }

    private void Crosses()
    {
        var bag = _c.Run.Bag;
        for (int y = 0; y < bag.Rows; y++)
            for (int x = 0; x < bag.Cols; x++)
            {
                _cand.Clear();
                AddIfInside(x, y); AddIfInside(x - 1, y); AddIfInside(x + 1, y); AddIfInside(x, y - 1); AddIfInside(x, y + 1);
                Consider();
            }
    }

    private void AddIfInside(int x, int y)
    {
        if (_c.Run.Bag.Inside(x, y)) _cand.Add(new Cell(x, y));
    }

    // n scattered cells, cells holding items first.
    private bool Scatter(int n)
    {
        var bag = _c.Run.Bag;
        _full.Clear();
        _empty.Clear();
        for (int y = 0; y < bag.Rows; y++)
            for (int x = 0; x < bag.Cols; x++)
                if (bag.IsOpen(x, y)) (bag.At(x, y) != null ? _full : _empty).Add(new Cell(x, y));
        _c.Rng.Shuffle(_full);
        _c.Rng.Shuffle(_empty);
        _best.Clear();
        foreach (var c in _full) if (_best.Count < n) _best.Add(c);
        foreach (var c in _empty) if (_best.Count < n) _best.Add(c);
        return _best.Count > 0;
    }

    public void CastOnBelly(Enemy e, SkillDef s)
    {
        var bag = _c.Run.Bag;
        _bestValue = -1f;
        _best.Clear();
        switch (s.Shape)
        {
            case CastShape.Row: Rects(bag.Cols, 1); break;
            case CastShape.Col: Rects(1, bag.Rows); break;
            case CastShape.Cross: Crosses(); break;
            case CastShape.Scatter:
                if (!Scatter(s.N > 0 ? s.N : 4)) return;
                _bestValue = 0f;
                break;
            default: Rects(s.W, s.H); break;
        }
        if (_best.Count == 0 || _bestValue < 0) return;

        var hexRules = _c.R.Hex;
        float durationReduction = _c.Run.Mut(MutationId.Owl) * _c.R.MutVal.Owl;
        var h = _c.NewHex();
        var data = _c.Run.Data;
        h.Tele = data.TeleOf(s.Tele);
        h.TeleIndex = data.Tele.IndexOf(h.Tele);
        h.Cells.AddRange(_best);
        h.T = 0f;
        h.Dur = s.Warn > 0 ? s.Warn : hexRules.Warn;
        float duration = s.Stun > 0 ? s.Stun : hexRules.Stun;
        h.Stun = Math.Max(0f, duration - durationReduction);
        h.Caster = e;
        h.Breakable = !e.Def.Boss;
        h.Burn = s.Burn > 0 ? s.Burn * e.DmgK : 0f;
        _c.Fb.Sound(Sfx.Hex, 0.2f);
    }

    public void Tick(float dt)
    {
        var list = _c.HexList;
        for (int i = 0; i < list.Count; i++)
        {
            var t = list[i];
            t.T += dt;
            if (t.Breakable && t.Caster.Dead)
            {
                t.Done = true;
                _c.Fb.Float(FloatKind.SpellBroken, t.Caster.X, t.Caster.Y - 30f, 0f, Tint.SpellBroken);
                _c.Fb.PushCells(FxKind.HexBroken, t.Cells, Tint.SpellBroken, -1);
                _c.Fb.Sound(Sfx.Shield, 0.1f);
                continue;
            }
            if (t.T >= t.Dur) Land(t);
        }
        for (int i = list.Count - 1; i >= 0; i--)
        {
            if (!list[i].Done) continue;
            _c.FreeHex(list[i]);
            list.RemoveAt(i);
        }
    }

    private void Land(Hex t)
    {
        var run = _c.Run;
        t.Done = true;
        _seen.Clear();
        foreach (var c in t.Cells)
        {
            var it = run.Bag.At(c.X, c.Y);
            if (it != null && !_seen.Contains(it)) _seen.Add(it);
        }
        int burned = 0;
        foreach (var it in _seen)
        {
            if (it.Warded) { _c.Fb.ItemFx(FxKind.Sparkle, it); continue; }
            if (t.Tele.Eff == TeleEffect.Sick)
            {
                it.Sick = Math.Max(it.Sick, t.Stun);
                it.SickLook = t.Tele.Look;
                continue;
            }
            it.Stun = Math.Max(it.Stun, t.Stun);
            it.StunLook = t.Tele.Look;
            run.Stats.Stunned++;
            if (t.Tele.Eff == TeleEffect.Burn) burned++;
        }
        if (burned > 0 && t.Burn > 0) _c.Damage.HurtMimic(t.Burn * burned, null);
        _c.Fb.PushCells(FxKind.StoneBurst, t.Cells, Tint.Tele, t.TeleIndex);
        if (_seen.Count == 0) return;
        _c.Fb.Sound(Sfx.Stone);
        run.Shake = Math.Max(run.Shake, 4f);
    }
}
