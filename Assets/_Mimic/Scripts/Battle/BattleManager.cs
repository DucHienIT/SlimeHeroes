using System;
using System.Collections.Generic;

// The fight, one step at a time (demo: combat.js Combat.update). Sits on the Battle object with its six
// systems (EnemyManager, DamageSystem, ItemFiring, ProjectileManager, HexManager, LootManager, wired in the
// Inspector); RunManager inits and ticks it. Owns the field lists; each system owns one part of the
// behaviour and reaches the others through here.
public class BattleManager : UnityEngine.MonoBehaviour
{
    internal readonly List<Enemy> EnemyList = new List<Enemy>(64);
    internal readonly List<Projectile> ProjList = new List<Projectile>(64);
    internal readonly List<Zone> ZoneList = new List<Zone>(8);
    internal readonly List<Hex> HexList = new List<Hex>(8);
    internal readonly List<FloorLoot> FloorList = new List<FloorLoot>(16);
    // The win's Equipment items lying on the field as the last wave ends (LootManager.DropGear): shown, never picked up.
    internal readonly List<FloorLoot> GearList = new List<FloorLoot>(6);

    // Shots and fire pools are prefabs (Projectile + ShotView, Zone + ZoneView) standing on the field's layers.
    [UnityEngine.SerializeField] private Projectile _shotPrefab;
    [UnityEngine.SerializeField] private UnityEngine.Transform _shotRoot;
    [UnityEngine.SerializeField] private Zone _zonePrefab;
    [UnityEngine.SerializeField] private UnityEngine.Transform _zoneRoot;

    private ViewPool<Projectile> _shotPool;
    private ViewPool<Zone> _zonePool;
    private readonly Stack<Hex> _freeHexes = new Stack<Hex>(8);

    [UnityEngine.SerializeField] private EnemyManager _foes;
    [UnityEngine.SerializeField] private DamageSystem _damage;
    [UnityEngine.SerializeField] private ItemFiring _items;
    [UnityEngine.SerializeField] private ProjectileManager _projectiles;
    [UnityEngine.SerializeField] private HexManager _hexes;
    [UnityEngine.SerializeField] private LootManager _loot;

    public RunManager Run { get; private set; }
    public EnemyManager Foes => _foes;
    public DamageSystem Damage => _damage;
    public ItemFiring Items => _items;
    public ProjectileManager Projectiles => _projectiles;
    public HexManager Hexes => _hexes;
    public LootManager Loot => _loot;

    internal float ClearT;
    internal float BurpT;

    // Pools are filled up front so a fight never grows them (CODE_RULES 5.3); FightAllocationTests guards the sizes.
    private const int PrewarmShots = 96;
    private const int PrewarmZones = 12;
    private const int PrewarmHexes = 12;

    private bool _prewarmed;

    // Called once by RunManager.Init.
    public void Init(RunManager run)
    {
        Run = run;
        if (!_prewarmed)
        {
            _shotPool = new ViewPool<Projectile>(_shotPrefab, _shotRoot, PrewarmShots);
            _zonePool = new ViewPool<Zone>(_zonePrefab, _zoneRoot, PrewarmZones);
            for (int i = 0; i < PrewarmHexes; i++) _freeHexes.Push(new Hex());
            _prewarmed = true;
        }
        _foes.Init(this);
        _damage.Init(this);
        _items.Init(this);
        _projectiles.Init(this);
        _hexes.Init(this);
        _loot.Init(this);
    }

    public IReadOnlyList<Enemy> Enemies => EnemyList;
    public IReadOnlyList<Projectile> Shots => ProjList;
    public IReadOnlyList<Zone> Zones => ZoneList;
    public IReadOnlyList<Hex> HexesOnBelly => HexList;
    public IReadOnlyList<FloorLoot> Floor => FloorList;
    public IReadOnlyList<FloorLoot> Gear => GearList;

    // A foe left the field (killed, escaped, blew up). Raised once, when it is dropped from the list.
    public event Action<Enemy> EnemyRemoved;

    internal Rules R => Run.Data.Rules;
    internal LayoutRules L => Run.Data.Rules.Layout;
    internal CombatTuning T => Run.Data.Rules.Combat;
    internal Feedback Fb => Run.Feedback;
    internal Rng Rng => Run.Rng;
    internal float BellyX0 => L.BellyX0;

    public void Tick(float dt)
    {
        var run = Run;
        run.WaveT += dt;
        var q = run.SpawnQueue;
        while (run.SpawnNext < q.Count && q[run.SpawnNext].T <= run.WaveT)
        {
            var s = q[run.SpawnNext++];
            Foes.Spawn(s.Type, hpMul: s.HpMul);
        }
        if (run.Bag.Dirty) run.Bag.Recompute(run.Mut(MutationId.Greed));
        Foes.Tick(dt);
        Items.Tick(dt);
        Projectiles.Tick(dt);
        Hexes.Tick(dt);
        Loot.TickFloor(dt);
        Items.TickBurp(dt);
        Projectiles.TickZones(dt);

        for (int i = EnemyList.Count - 1; i >= 0; i--)
        {
            var e = EnemyList[i];
            if (!e.Dead) continue;
            EnemyList.RemoveAt(i);
            EnemyRemoved?.Invoke(e);
            _foes.Bury(e);
        }
        bool fieldEmpty = run.SpawnNext >= q.Count && EnemyList.Count == 0;
        if (run.Phase == RunPhase.Fight && fieldEmpty)
        {
            // The last wave won: its Equipment drops (RunManager.DropWinGear) and stays in view a while longer.
            bool last = run.LastWave;
            if (last) run.DropWinGear();
            ClearT += dt;
            if (ClearT > (last ? T.WinClearDelay : T.ClearDelay)) run.WaveClear();
        }
        else ClearT = 0f;
    }

    // ---- queries ----
    // Foes that can be hit and have come through the gate (demo: Combat.live). Into a caller-owned list.
    public void FillLive(List<Enemy> into)
    {
        into.Clear();
        float minY = L.GateY + T.LiveMargin;
        foreach (var e in EnemyList) if (e.CanBeHit && e.Y > minY) into.Add(e);
    }

    // A foe carrying one of the Mimic's items is always shot first.
    public static Enemy Robber(List<Enemy> list)
    {
        Enemy b = null;
        foreach (var e in list) if (e.Carry.Count > 0 && (b == null || e.Y > b.Y)) b = e;
        return b;
    }

    public static Enemy Front(List<Enemy> list)
    {
        Enemy b = null;
        foreach (var e in list) if (b == null || e.Y > b.Y) b = e;
        return b;
    }

    // The middle of a belly item's cells in the logic's belly (not where it is drawn: BellyFrame.ItemCenter).
    public void ItemCenter(ItemInstance it, out float x, out float y)
    {
        float sx = 0f, sy = 0f;
        foreach (var c in it.Cells) { sx += c.X + 0.5f; sy += c.Y + 0.5f; }
        int n = it.Cells.Count;
        x = BellyX0 + (it.Gx + sx / n) * L.CellSize;
        y = L.BellyTop + (it.Gy + sy / n) * L.CellSize;
    }

    internal static float Dist(float ax, float ay, float bx, float by)
    {
        float dx = ax - bx, dy = ay - by;
        return (float)Math.Sqrt(dx * dx + dy * dy);
    }

    internal static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;

    // ---- pools ----
    internal Projectile NewProj(ProjKind kind)
    {
        var p = _shotPool.Get();
        p.Prepare(kind);
        ProjList.Add(p);
        return p;
    }

    internal void FreeProj(Projectile p) => _shotPool.Release(p);

    internal Zone NewZone()
    {
        var z = _zonePool.Get();
        ZoneList.Add(z);
        return z;
    }

    internal void FreeZone(Zone z) => _zonePool.Release(z);

    internal Hex NewHex()
    {
        var h = _freeHexes.Count > 0 ? _freeHexes.Pop() : new Hex();
        h.Cells.Clear();
        h.Done = false;
        HexList.Add(h);
        return h;
    }

    internal void FreeHex(Hex h) => _freeHexes.Push(h);

    // End of a wave: shots, hexes and fire pools vanish (demo: waveClear).
    internal void ClearShots()
    {
        foreach (var p in ProjList) FreeProj(p);
        ProjList.Clear();
        foreach (var h in HexList) FreeHex(h);
        HexList.Clear();
        foreach (var z in ZoneList) FreeZone(z);
        ZoneList.Clear();
    }

    // A new run: the whole field is emptied.
    internal void ClearField()
    {
        ClearShots();
        foreach (var e in EnemyList)
        {
            EnemyRemoved?.Invoke(e);
            _foes.Bury(e);
        }
        EnemyList.Clear();
        _foes.Recycle();
        Loot.ClearFloor();
        ClearT = 0f;
        BurpT = 0f;
    }
}
