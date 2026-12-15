using System;
using System.Collections.Generic;

// What dead foes drop (demo: combat.js kill drops / rollLoot / dropLoot / updateFloor). Unlike the demo, no tongue
// carries it into the tray and it never expires: it lies on the floor until the wave ends, then waits through the prep
// phase on the shelf (ShelfView) for the finger (BellyGestures). What is still there when FIGHT is pressed is given up
// (RunManager.StartWave).
public class LootManager : UnityEngine.MonoBehaviour
{
    // Leftovers wait in one row in front of the mouth, at most this far apart, across at most this width.
    private const float RowGap = 80f;
    private const float RowWidth = 560f;

    // Dropped items are prefabs (FloorLoot + LootView) standing on the field's loot layer.
    [UnityEngine.SerializeField] private FloorLoot _prefab;
    [UnityEngine.SerializeField] private int _prewarm;
    [UnityEngine.SerializeField] private UnityEngine.Transform _root;

    private BattleManager _c;
    private ViewPool<FloorLoot> _pool;
    private readonly List<ItemInstance> _owned = new List<ItemInstance>(40);
    private readonly List<float> _weights = new List<float>(8);
    private readonly List<string> _table = new List<string>(16);
    // Seeds for the shelf's tosses (FloorLoot.Shelf), one per drop.
    private int _tosses;
    // This wave's drop budget (Rules.Loot.WaveDrops) still to come from normal foes, and the last one that died with
    // its loot table and place (what is left of the budget when the wave ends drops there).
    private int _dropsLeft;
    private EnemyDef _lastKill;
    private float _lastX, _lastY;
    // Where the wave's last foe fell, boss or not (in front of the mouth while none has): the win's Equipment items
    // come out there (DropGear). The run's last wave drops no item at all (_noDrops).
    private float _killX, _killY;
    private bool _noDrops;
    // The guided run's loot for this wave (TutorialRuntime.WaveLoot), in the order normal foes drop it, and how much
    // of it has dropped. Empty for a wave that rolls its own.
    private readonly List<string> _scriptIds = new List<string>(8);
    private readonly List<int> _scriptStars = new List<int>(8);
    private int _scriptNext;

    // Called by BattleManager.Init before the first fight.
    public void Init(BattleManager c)
    {
        _c = c;
        if (_pool == null) _pool = new ViewPool<FloorLoot>(_prefab, _root, _prewarm);
    }

    // Event for the view: a dropped item appeared / went (picked up or lost).
    public event Action<FloorLoot> Dropped;
    public event Action<FloorLoot> Gone;

    // A wave starts (RunManager.StartWave, its spawn queue built): it rolls how many items its foes drop between them
    // (Rules.Loot.WaveDrops). A boss's own BossDrops come out of it; normal foes share the rest. In the guided run the
    // first-run guide may lay the wave's loot out instead (TutorialRuntime.WaveLoot): normal foes share exactly that.
    // The run's last wave drops nothing (the user's call, 2026-12-09: the run ends with it, so an item could only be
    // lost); the win's Equipment items come out instead as it is won (DropGear).
    internal void BeginWave()
    {
        var run = _c.Run;
        var loot = _c.R.Loot;
        _scriptNext = 0;
        _lastKill = null;
        _killX = _c.L.W / 2f;
        _killY = _c.L.MouthY - _c.T.FloorMouthGap;
        _noDrops = run.LastWave;
        // No budget to spend: the run's last wave drops nothing, and a Tower floor's foes drop coins, not items (TowerRules.DropItems).
        if (_noDrops || run.IsTower && !_c.R.Tower.DropItems)
        {
            _scriptIds.Clear();
            _scriptStars.Clear();
            _dropsLeft = 0;
            return;
        }
        if (TutorialRuntime.WaveLoot(run.Wave, _scriptIds, _scriptStars))
        {
            _dropsLeft = _scriptIds.Count;
            return;
        }
        _scriptIds.Clear();
        _scriptStars.Clear();
        loot.WaveDropRange(run.Wave, out int min, out int max);
        int n = _c.Rng.RangeInt(min, max);
        var q = run.SpawnQueue;
        for (int i = 0; i < q.Count; i++) if (run.Data.Enemy(q[i].Type).Boss) n -= loot.BossDrops;
        _dropsLeft = Math.Max(0, n);
        _lastKill = null;
    }

    internal void RollDrops(Enemy e)
    {
        var d = e.Def;
        _killX = e.X;
        _killY = e.Y;
        if (_noDrops) return;
        if (_c.Run.IsTower && !_c.R.Tower.DropItems)
        {
            _c.Run.TowerFoeCoins(e);
            return;
        }
        int n;
        if (d.Boss) n = _c.R.Loot.BossDrops;
        else
        {
            n = BudgetShare(e);
            _lastKill = d;
            _lastX = e.X;
            _lastY = e.Y;
        }
        float j = _c.T.DropJitter;
        for (int i = 0; i < n; i++) Drop(Roll(d.Loot, d.Boss), e.X + _c.Rng.Range(-j, j), e.Y);
    }

    // A normal foe's share of the budget as it dies: the drops left spread over the normal foes still to die (still to
    // come, and on the field, this one included), each by its own Drop weight (Enemies.asset). Never less than the
    // others could still make up, one each, so the budget is spent when the last of them dies.
    private int BudgetShare(Enemy e)
    {
        if (_dropsLeft <= 0) return 0;
        var run = _c.Run;
        int foes = 0;
        float weight = 0f;
        var q = run.SpawnQueue;
        for (int i = run.SpawnNext; i < q.Count; i++)
        {
            var d = run.Data.Enemy(q[i].Type);
            if (d.Boss) continue;
            foes++;
            weight += d.Drop;
        }
        var es = _c.EnemyList;
        for (int i = 0; i < es.Count; i++)
        {
            var o = es[i];
            if (o.Def.Boss || (o.Dead && o != e)) continue;
            foes++;
            weight += o.Def.Drop;
        }
        int n = Math.Max(0, _dropsLeft - (foes - 1));
        if (n == 0 && weight > 0f && _c.Rng.Chance(_dropsLeft * e.Def.Drop / weight)) n = 1;
        n = Math.Min(n, _dropsLeft);
        _dropsLeft -= n;
        return n;
    }

    private ItemInstance Roll(List<string> table, bool boss)
    {
        var run = _c.Run;
        var loot = _c.R.Loot;
        var data = run.Data;
        int w = run.Wave;
        // The guided run's loot, as laid out (no Magnet, no owned copy).
        if (!boss && _scriptNext < _scriptIds.Count)
        {
            var scripted = run.MakeItem(_scriptIds[_scriptNext], _scriptStars[_scriptNext]);
            _scriptNext++;
            return scripted;
        }
        // The foe's table, less a booster with nothing to boost (RunManager.BoostsNothing, 2026-11-12: no Anvil before a
        // Melee item); a foe with nothing left drops one of the chapter's other items instead.
        _table.Clear();
        foreach (var x in table) if (!run.BoostsNothing(data.Item(x))) _table.Add(x);
        if (_table.Count == 0) run.Droppable(_table);
        if (_table.Count == 0) _table.AddRange(table);
        _weights.Clear();
        float sum = 0f;
        foreach (var x in _table)
        {
            int r = data.Item(x).Rarity;
            float wt = loot.RarityWeight(r, w) * (boss && r >= 2 ? 3f : 1f);
            _weights.Add(wt);
            sum += wt;
        }
        // An Epic alone at wave 0 weighs 0: it still drops.
        if (sum <= 0f) for (int k = 0; k < _weights.Count; k++) _weights[k] = 1f;
        string id = _table[_c.Rng.WeightedIndex(_weights)];
        int star = boss ? loot.BossDropStar(w)
            : _c.Rng.Chance(loot.Star3Chance(w)) ? 3
            : _c.Rng.Chance(loot.Star2Chance(w)) ? 2 : 1;
        // Magnet: a chance of one star more, up to MagnetMaxStar. It never adds drops (the user's call, 2026-11-09).
        if (star < loot.MagnetMaxStar)
        {
            float magnet = Magnet();
            if (magnet > 0f && _c.Rng.Chance(magnet)) star++;
        }
        if (!boss && _c.Rng.Chance(loot.DropOwned))
        {
            run.CollectOwned(_owned);
            for (int k = _owned.Count - 1; k >= 0; k--)
            {
                var o = _owned[k];
                // starters (rarity 0) included, as in the reward draft's owned cards
                if (o.Star != star || o.Star > loot.DropOwnedMaxStar) _owned.RemoveAt(k);
            }
            if (_owned.Count > 0) return run.MakeItem(_c.Rng.Pick(_owned).Id, star);
        }
        return run.MakeItem(id, star);
    }

    // Magnet's chance: the mutation, the talents (gear included) and the belly's items.
    private float Magnet()
    {
        var run = _c.Run;
        float m = run.Mut(MutationId.Magnet) * _c.R.MutVal.Magnet + run.Talents.Magnet;
        foreach (var it in run.Bag.ItemList) m += it.Fx.Magnet;
        return m;
    }

    public FloorLoot Drop(ItemInstance it, float x, float y)
    {
        // Out of the belly, stone and plague are gone (as in the tray): a thief's stoned item would otherwise lie on the
        // shelf stoned, its clock stopped (it only runs in the belly) and no finger able to lift it.
        it.Stun = 0f;
        it.Sick = 0f;
        // Nor is it on its way anywhere (a thief took it on its way down from the evolve banner).
        it.StopFly();
        var f = _pool.Get();
        f.Item = it;
        f.X = x;
        f.Y = Math.Min(y, _c.L.MouthY - _c.T.FloorMouthGap);
        f.Age = 0f;
        f.State = FloorState.Floor;
        f.P = 0f;
        f.Bounce = 0f;
        f.Own = false;
        f.Shelf = new ShelfPlace { Seed = ++_tosses };
        _c.FloorList.Add(f);
        Dropped?.Invoke(f);
        return f;
    }

    // A killed foe lets go of what it carried (a thief's loot, a boss's robbery; DamageSystem.Kill): it drops. On the
    // run's last wave nothing lies on the floor (BeginWave; the user's call, 2026-12-09): the item goes straight back
    // into the Mimic through the mouth, onto a free belly spot (it fights again) or else into the tray. Only with no
    // room anywhere does it fall.
    internal void DropCarried(ItemInstance it, float x, float y)
    {
        if (!_noDrops || !GiveBack(it)) Drop(it, x, y);
    }

    private bool GiveBack(ItemInstance it)
    {
        var run = _c.Run;
        it.StopFly();
        if (!run.AutoPlace(it) && !run.AddToTray(it)) return false;
        it.Stun = 0f;
        it.Sick = 0f;
        it.StartFly(_c.L.W / 2f, _c.L.MouthGapY, ItemInstance.SwapFlyTime, ItemInstance.SwapFlyArc, 0f);
        if (it.InBag) _c.Fb.Boost(it, false);
        _c.Fb.Sound(Sfx.Gulp, 0.08f);
        run.MouthOpen = 1f;
        return true;
    }

    // The last wave won (RunManager.DropWinGear): the win's Equipment items come out where its last foe fell, each
    // thrown to its place in a row there (LootView.ShowGear), and lie there until the run's end panel. They are only
    // shown: nothing picks them up, and the win gives them.
    internal void DropGear(List<EquipmentGain> gear)
    {
        int n = gear.Count;
        if (n == 0) return;
        var L = _c.L;
        float y = Math.Min(_killY, L.MouthY - _c.T.FloorMouthGap);
        float gap = n > 1 ? Math.Min(RowGap, RowWidth / (n - 1)) : 0f;
        float half = (n - 1) * gap / 2f;
        float x = BattleManager.Clamp(_killX, (L.W - RowWidth) / 2f + half, (L.W + RowWidth) / 2f - half);
        for (int i = 0; i < n; i++)
        {
            var f = _pool.Get();
            f.Item = null;
            f.Gear = gear[i];
            f.Sx = _killX;
            f.Sy = y;
            f.X = x + (i - (n - 1) / 2f) * gap;
            f.Y = y;
            f.Age = 0f;
            f.Bounce = 0f;
            f.State = FloorState.Floor;
            f.P = 0f;
            _c.GearList.Add(f);
        }
    }

    // In a fight the tongue takes no loot (not in the demo, whose tongue pulled each drop into the tray): it lies where
    // it fell until the wave ends (SweepFloor). Here it only ages and bounces.
    public void TickFloor(float dt)
    {
        var list = _c.FloorList;
        for (int i = 0; i < list.Count; i++)
        {
            list[i].Age += dt;
            list[i].Bounce += dt;
        }
        var gear = _c.GearList;
        for (int i = 0; i < gear.Count; i++) gear[i].Age += dt;
    }

    // End of a wave: everything dropped goes on the shelf (none into the tray), lined up on the floor, and the shelf
    // shows it through the prep phase for the finger to place. Budget left over (foes that blew up at the mouth or got
    // away) drops first, from the last normal foe killed. The guided run's loot all drops, in front of the mouth if no
    // normal foe was killed.
    internal void SweepFloor()
    {
        if (_lastKill != null)
            for (; _dropsLeft > 0; _dropsLeft--) Drop(Roll(_lastKill.Loot, false), _lastX, _lastY);
        for (; _scriptNext < _scriptIds.Count; _dropsLeft--) Drop(Roll(null, false), _c.L.W / 2f, _c.L.MouthY);
        _dropsLeft = 0;
        _lastKill = null;
        LineUp();
    }

    // Between waves, an item with no room anywhere (a reward, a resumed save) joins the leftovers on the floor.
    internal void Leave(ItemInstance it)
    {
        Drop(it, _c.L.W / 2f, _c.L.MouthY);
        LineUp();
    }

    // A belly or tray item a finger let go on the shelf between waves (BellyGestures): it lies on top of the pile, at
    // `place` (BellyLayout.ShelfDropAt: where it was let go), until a finger takes it again or FIGHT gives it up.
    public void Shelve(ItemInstance it, ShelfPlace place)
    {
        var f = Drop(it, _c.L.W / 2f, _c.L.MouthY);
        f.Own = true;
        place.Seed = f.Shelf.Seed;
        f.Shelf = place;
    }

    // A shelf item a finger moved on the shelf (BellyGestures): it lies at `place`, on top of the pile (the last shelf
    // place in the floor list, so the leftovers past the shelf stay past it).
    public void Reshelve(FloorLoot f, ShelfPlace place)
    {
        var list = _c.FloorList;
        if (!list.Remove(f)) return;
        list.Insert(Math.Min(list.Count, BellyLayout.ShelfCapacity - 1), f);
        place.Seed = f.Shelf.Seed;
        f.Shelf = place;
        f.State = FloorState.Floor;
    }

    // A finger lifts a waiting item off the shelf (BellyGestures); it keeps its place until the drop. False if it
    // is gone or on its way to the tray.
    public bool Hold(FloorLoot f)
    {
        if (f.State != FloorState.Floor || !_c.FloorList.Contains(f)) return false;
        f.State = FloorState.Held;
        return true;
    }

    // The held place takes an item back: the one lifted off it, let go with no place for it, or a tray item a shelf
    // item traded with.
    public void PutBack(FloorLoot f, ItemInstance it)
    {
        f.Item = it;
        f.State = FloorState.Floor;
    }

    // The held item went into the belly, the tray or a merge: its place goes. A dropped item a finger takes counts as
    // eaten (2026-12-12: loot waits for the wave's end and the finger takes it all, so the "Pick up dropped items"
    // quest stood still); the player's own item put down on the shelf and taken back is no pick-up (FloorLoot.Own).
    public void Take(FloorLoot f)
    {
        if (!_c.FloorList.Remove(f)) return;
        if (!f.Own) _c.Run.Stats.Eaten++;
        Release(f);
    }

    // Leftovers stand in one row in front of the mouth: seen there behind the reward draft, and past the shelf's
    // slots in the prep phase.
    private void LineUp()
    {
        var list = _c.FloorList;
        int n = list.Count;
        float gap = n > 1 ? Math.Min(RowGap, RowWidth / (n - 1)) : 0f;
        for (int i = 0; i < n; i++)
        {
            var f = list[i];
            f.X = _c.L.W / 2f + (i - (n - 1) / 2f) * gap;
            f.Y = _c.L.MouthY - _c.T.FloorMouthGap;
            f.State = FloorState.Floor;
            f.P = 0f;
            f.Age = 0f;
        }
    }

    internal void ClearFloor()
    {
        _dropsLeft = 0;
        _lastKill = null;
        _noDrops = false;
        foreach (var f in _c.FloorList) Release(f);
        _c.FloorList.Clear();
        foreach (var f in _c.GearList) Release(f);
        _c.GearList.Clear();
    }

    private void Release(FloorLoot f)
    {
        Gone?.Invoke(f);
        f.Item = null;
        f.Gear = null;
        _pool.Release(f);
    }
}
