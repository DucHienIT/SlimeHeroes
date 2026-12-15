using System;
using System.Collections.Generic;

// Adventurers: spawning, walking, auras, generic flags (burrow, phase, enrage ...), attacks, skills,
// thieves and robbers (demo: combat.js make / spawn / updateEnemies / runSkills / enemyAttack / steal / rob).
public class EnemyManager : UnityEngine.MonoBehaviour
{
    // The foe prefab (Enemy + FoeView), how many to make up front, and where they stand (the field's foe layer).
    [UnityEngine.SerializeField] private Enemy _prefab;
    [UnityEngine.SerializeField] private int _prewarm;
    [UnityEngine.SerializeField] private UnityEngine.Transform _root;

    private BattleManager _c;
    private readonly List<ItemInstance> _pick = new List<ItemInstance>(16);
    private readonly Stack<Enemy> _free = new Stack<Enemy>(64);
    // Foes that died this wave. Shots and hexes may still point at them, so they only go back to the pool
    // when the field is cleared (Recycle): a dead foe is never reused inside the wave it died in.
    private readonly List<Enemy> _fallen = new List<Enemy>(64);
    private bool _prewarmed;

    // Called by BattleManager.Init before the first fight.
    public void Init(BattleManager c)
    {
        _c = c;
        if (_prewarmed) return;
        for (int i = 0; i < _prewarm; i++) _free.Push(Make());
        _prewarmed = true;
    }

    private Enemy Make()
    {
        var e = Instantiate(_prefab, _root);
        e.gameObject.SetActive(false);
        return e;
    }

    private Enemy Take()
    {
        if (_free.Count > 0) return _free.Pop();
        UnityEngine.Debug.LogWarning("[Battle] foe pool ran dry, raise EnemyManager's prewarm count");
        return Make();
    }

    // A foe left the field: hidden now, back in the pool at the next Recycle.
    public void Bury(Enemy e)
    {
        e.gameObject.SetActive(false);
        _fallen.Add(e);
    }

    // The field is clear (a wave starts, a run starts): every fallen foe goes back to the pool.
    public void Recycle()
    {
        for (int i = 0; i < _fallen.Count; i++) _free.Push(_fallen[i]);
        _fallen.Clear();
    }

    // Difficulty of this run for one foe: wave, chapter, Nightmare (bosses ignore wave and chapter); in the first-run
    // guide's run, its own tuning of the wave on top, bosses included (TutorialRuntime.WaveTuning).
    public void ScaleOf(EnemyDef d, out float hpK, out float dmgK)
    {
        var run = _c.Run;
        var hard = _c.R.Hard;
        // The Tower's foes, bosses too, are as tough as the floor says, whatever their chapter or wave.
        if (run.IsTower)
        {
            hpK = run.FloorHp;
            dmgK = run.FloorDmg;
            // a boss has the floor's HP whichever boss it is (TowerRules.BossHpRef), their own running from 750 to 4800
            if (d.Boss && run.BossHpRef > 0f && d.Hp > 0f) hpK *= run.BossHpRef / d.Hp;
        }
        else if (d.Boss)
        {
            hpK = run.Hard ? hard.Boss : 1f;
            dmgK = run.Hard ? hard.Atk : 1f;
        }
        else
        {
            var ch = run.Chapter;
            var sc = _c.R.Scale;
            hpK = sc.Hp(run.Wave) * ch.HpMul * (run.Hard ? hard.Hp : 1f);
            dmgK = sc.Dmg(run.Wave) * ch.DmgMul * (run.Hard ? hard.Atk : 1f);
        }
        if (TutorialRuntime.WaveTuning(run, out float tHp, out float tDmg, out _))
        {
            hpK *= tHp;
            dmgK *= tDmg;
        }
    }

    private float SkillCd(SkillDef s) => s.CdMin == s.CdMax ? s.CdMin : _c.Rng.Range(s.CdMin, s.CdMax);

    // x/y NaN = the default spawn point at the gate. hpMul: the wave's spawn line (SpawnDef.HpMul); summons get 1.
    public Enemy Spawn(string type, float x = float.NaN, float y = float.NaN, float hpMul = 1f)
    {
        var L = _c.L;
        var T = _c.T;
        var rng = _c.Rng;
        var d = _c.Run.Data.Enemy(type);
        ScaleOf(d, out float hpK, out float dmgK);
        var e = Take();
        e.Prepare(d);
        e.gameObject.SetActive(true);
        e.X = float.IsNaN(x) ? rng.Range(L.W / 2f - T.SpawnSpread, L.W / 2f + T.SpawnSpread) : x;
        e.Y = float.IsNaN(y) ? L.GateY : y;
        e.Tx = rng.Range(_c.BellyX0 + T.TargetMargin, L.W - _c.BellyX0 - T.TargetMargin);
        e.Hp = e.MaxHp = JsMath.Round(d.Hp * hpK * hpMul);
        e.Dmg = d.Atk.Dmg * dmgK;
        e.DmgK = dmgK;
        e.Armor = d.Armor;
        e.Spd = d.Spd * rng.Range(1f - T.SpdJitter, 1f + T.SpdJitter);
        e.StopY = d.StopAtMouth ? L.MouthY - d.R * T.MouthStopRatio : d.StopY + rng.Range(-T.StopJitter, T.StopJitter);
        e.AtkT = rng.Range(0f, d.Atk.Cd * 0.5f);
        e.WalkT = rng.Next() * 10f;
        e.PhaseT = d.PhaseShow > 0 ? rng.Range(0f, d.PhaseShow) : 0f;
        e.Skills.Clear();
        foreach (var s in d.Skills) e.Skills.Add(new SkillTimer { Def = s, T = SkillCd(s) * s.First });
        if (d.Ranged || d.Atk.Kind == AttackKind.Arrow) e.Tx = rng.Range(T.RangedTargetMargin, L.W - T.RangedTargetMargin);
        if (d.Burrow > 0)
        {
            e.BurrowY = L.GateY + (e.StopY - L.GateY) * d.Burrow;
            e.Under = true;
        }
        _c.EnemyList.Add(e);
        _c.Run.Stats.Met.Add(type);
        if (d.Boss)
        {
            _c.Run.Boss = e;
            _c.Run.Shake = 12f;
            _c.Fb.Push(new FxEvent { Kind = FxKind.BossSpawned, EnemyDef = d });
            _c.Fb.Toast(ToastKind.BossAppears, enemy: d);
        }
        return e;
    }

    public void Tick(float dt)
    {
        var es = _c.EnemyList;
        var run = _c.Run;
        var L = _c.L;
        var T = _c.T;
        var fb = _c.Fb;
        Separate(es);
        Auras(es);
        bool reveal = false;
        foreach (var it in run.Bag.ItemList) if (it.Def.Reveal && it.Stun <= 0) reveal = true;

        for (int i = 0; i < es.Count; i++)
        {
            var e = es[i];
            if (e.Dead) continue;
            var d = e.Def;
            e.WalkT += dt;
            e.Flash -= dt;
            e.Lunge = Math.Max(0f, e.Lunge - dt * 4f);
            e.X = BattleManager.Clamp(e.X, T.ClampX, L.W - T.ClampX);
            if (e.ReviveT > 0) { e.ReviveT -= dt; continue; }
            if (d.PhaseShow > 0)
            {
                e.PhaseT += dt;
                e.Phased = !reveal && (e.PhaseT % (d.PhaseShow + d.PhaseHide)) > d.PhaseShow;
            }
            if (e.Under && e.Y >= e.BurrowY)
            {
                e.Under = false;
                fb.Burst(e.X, e.Y, Tint.Dirt, 10);
                run.Shake = Math.Max(run.Shake, 3f);
                fb.Float(FloatKind.Surfaced, e.X, e.Y - 30f, 0f, Tint.Surface);
            }
            if (d.EnrageAt > 0 && !e.Enraged && e.Hp / e.MaxHp <= d.EnrageAt) Enrage(e);
            if (e.BleedT > 0)
            {
                e.BleedT -= dt;
                _c.Damage.Dot(e, e.BleedDps * dt, Tint.Bleed, dt);
                if (e.Dead) continue;
            }
            if (e.SlowT > 0) e.SlowT -= dt;
            if (e.StunT > 0) { e.StunT -= dt; continue; }
            float hs = 1f + e.Haste;
            float spd = e.Spd * hs * (e.SlowT > 0 ? 1f - e.SlowP : 1f);
            if (e.State == EnemyState.Walk)
            {
                e.Y += spd * dt;
                float dx = e.Tx - e.X;
                e.X += BattleManager.Clamp(dx, -1f, 1f) * Math.Min(Math.Abs(dx), spd * 0.6f * dt);
                if (e.Y >= e.StopY) { e.Y = e.StopY; e.State = EnemyState.Act; e.Under = false; }
            }
            else if (e.State == EnemyState.Act)
            {
                if (d.Sapper) { SapperBlow(e); continue; }
                if (e.IsThief && e.Carry.Count == 0) { Steal(e); continue; }
                if (!e.Phased)
                {
                    e.AtkT += dt * hs * e.AtkMul;
                    if (e.AtkT >= d.Atk.Cd) { e.AtkT = 0f; Attack(e); }
                }
            }
            else
            {
                e.Y -= spd * _c.R.Thief.FleeSpd * dt;
                if (e.Y < _c.R.Thief.ExitY) Escape(e);
            }
            if (e.Skills.Count > 0 && e.Y > T.SkillMinY && e.CanBeHit) RunSkills(e, dt);
        }
    }

    // Push overlapping foes apart sideways (burrowed ones walk through).
    private void Separate(List<Enemy> es)
    {
        float k = _c.T.Separation;
        for (int i = 0; i < es.Count; i++)
            for (int j = i + 1; j < es.Count; j++)
            {
                var a = es[i];
                var b = es[j];
                if (a.Under || b.Under) continue;
                float dx = b.X - a.X, dy = b.Y - a.Y, min = (a.Def.R + b.Def.R) * k;
                if (Math.Abs(dx) >= min || Math.Abs(dy) >= min) continue;
                float sign = dx != 0f ? Math.Sign(dx) : Math.Sign(_c.Rng.Next() - 0.5f);
                float push = (min - Math.Abs(dx)) * 0.5f * sign;
                a.X -= push * 0.5f;
                b.X += push * 0.5f;
            }
    }

    // Shieldbearer armor / bard haste for allies in range (the strongest applies, they do not stack).
    private void Auras(List<Enemy> es)
    {
        foreach (var e in es) { e.AuraArmor = 0f; e.Haste = 0f; }
        float minY = _c.L.GateY + _c.T.AuraMinY;
        foreach (var s in es)
        {
            var d = s.Def;
            if (d.AuraR <= 0 || !s.CanBeHit || s.Y < minY) continue;
            foreach (var o in es)
            {
                if (o == s || o.Dead || BattleManager.Dist(o.X, o.Y, s.X, s.Y) >= d.AuraR) continue;
                if (d.AuraArmor > 0) o.AuraArmor = Math.Max(o.AuraArmor, d.AuraArmor);
                if (d.AuraHaste > 0) o.Haste = Math.Max(o.Haste, d.AuraHaste);
            }
        }
    }

    private void Enrage(Enemy e)
    {
        var d = e.Def;
        e.Enraged = true;
        e.Spd *= d.EnrageSpd;
        e.AtkMul = d.EnrageAtk;
        if (d.EnrageArmor >= 0) e.Armor = Math.Min(e.Armor, d.EnrageArmor);
        _c.Fb.Float(FloatKind.Enraged, e.X, e.Y - d.R - 30f, 0f, Tint.Enrage, d.Boss);
        if (!d.Boss) return;
        _c.Run.Shake = 12f;
        _c.Fb.Toast(ToastKind.BossEnraged, enemy: d);
    }

    // A thief that made it back through the gate: whatever it carries is gone.
    private void Escape(Enemy e)
    {
        e.Dead = true;
        foreach (var it in e.Carry)
        {
            _c.Run.Stats.Lost++;
            _c.Fb.Toast(ToastKind.ItemLost, item: it.Def);
        }
        e.Carry.Clear();
    }

    private void RunSkills(Enemy e, float dt)
    {
        var d = e.Def;
        var fb = _c.Fb;
        var L = _c.L;
        var T = _c.T;
        foreach (var k in e.Skills)
        {
            var s = k.Def;
            if (s.Kind == SkillKind.Party)
            {
                while (k.Idx < s.At.Count && e.Hp / e.MaxHp <= s.At[k.Idx])
                {
                    k.Idx++;
                    foreach (var t in s.Types) Spawn(t);
                    // No "calls his guards" / "calls for help" toast (the user's call, 2026-12-09).
                    // ToastKind.Reinforcements / SkillMessage stay in the enum, the palette and HudMessages index by it.
                    _c.Run.Shake = 10f;
                }
                continue;
            }
            if (s.Kind == SkillKind.Rob && e.State != EnemyState.Act) continue;
            k.T -= dt;
            if (k.T > 0) continue;
            k.T = SkillCd(s);
            switch (s.Kind)
            {
                case SkillKind.Cast:
                    _c.Hexes.CastOnBelly(e, s);
                    break;
                case SkillKind.Summon:
                    for (int i = 0; i < s.N; i++)
                    {
                        float sx = BattleManager.Clamp(e.X + (i - (s.N - 1) / 2f) * T.SummonSpread, T.SummonClamp, L.W - T.SummonClamp);
                        Spawn(s.SummonType, sx, Math.Max(L.GateY, e.Y - T.SummonBack));
                    }
                    fb.Fx(FxKind.Blast, e.X, e.Y, 70f, Tint.Toxic);
                    break;
                case SkillKind.Rob:
                    Rob(e);
                    break;
                case SkillKind.Volley:
                    Volley(e, s);
                    break;
            }
        }
    }

    private void Volley(Enemy e, SkillDef s)
    {
        var L = _c.L;
        var T = _c.T;
        float x0 = _c.BellyX0 + T.VolleyMargin;
        float span = L.W - 2f * _c.BellyX0 - 2f * T.VolleyMargin;
        for (int i = 0; i < s.N; i++)
        {
            var p = _c.NewProj(ProjKind.EnemyArrow);
            p.X = e.X + (i - s.N / 2f) * T.VolleyStep;
            p.Y = e.Y + 10f;
            p.Tx = x0 + i * span / Math.Max(1, s.N - 1);
            p.Ty = L.LidTop + 30f;
            p.Spd = T.VolleySpeed + i * T.VolleySpeedStep;
            p.Dmg = s.Dmg * e.DmgK;
            p.Src = e;
        }
        _c.Fb.Float(FloatKind.Volley, e.X, e.Y - e.Def.R - 30f, 0f, Tint.Volley, true);
        _c.Fb.Sound(Sfx.Arrow);
    }

    // A bomb goblin at the mouth lights its charge: no drop, not counted as a kill.
    private void SapperBlow(Enemy e)
    {
        var run = _c.Run;
        e.Dead = true;
        _c.Fb.Fx(FxKind.Blast, e.X, e.Y, 90f, Tint.Gold);
        _c.Fb.Float(FloatKind.BigBoom, e.X, e.Y - 40f, 0f, Tint.Gold, true);
        run.Shake = Math.Max(run.Shake, 12f);
        _c.Fb.Sound(Sfx.Boom);
        _c.Damage.HurtMimic(e.Dmg, null);
    }

    private void Attack(Enemy e)
    {
        var atk = e.Def.Atk;
        switch (atk.Kind)
        {
            case AttackKind.Melee:
                e.Lunge = 1f;
                _c.Damage.HurtMimic(e.Dmg, e);
                break;
            case AttackKind.Arrow:
            case AttackKind.Bolt:
            {
                var L = _c.L;
                var T = _c.T;
                var p = _c.NewProj(atk.Kind == AttackKind.Arrow ? ProjKind.EnemyArrow : ProjKind.EnemyBolt);
                p.X = e.X;
                p.Y = e.Y + 10f;
                p.Tx = BattleManager.Clamp(e.X + _c.Rng.Range(-T.EnemyShotSpread, T.EnemyShotSpread),
                    _c.BellyX0 + T.EnemyShotMargin, L.W - _c.BellyX0 - T.EnemyShotMargin);
                p.Ty = L.LidTop + 30f;
                p.Spd = T.EnemyShotSpeed;
                p.Dmg = e.Dmg;
                p.Src = e;
                break;
            }
            case AttackKind.Heal:
                HealAlly(e);
                break;
        }
    }

    private void HealAlly(Enemy e)
    {
        Enemy best = null;
        foreach (var o in _c.EnemyList)
        {
            if (o.Dead || o == e || o.Hp >= o.MaxHp || BattleManager.Dist(o.X, o.Y, e.X, e.Y) >= e.Def.Atk.Range) continue;
            if (best == null || o.Hp / o.MaxHp < best.Hp / best.MaxHp) best = o;
        }
        if (best == null) return;
        ScaleOf(e.Def, out float hpK, out _);
        float h = Math.Min(best.MaxHp - best.Hp, e.Def.Atk.Heal * hpK);
        best.Hp += h;
        _c.Fb.Line(FxKind.Beam, e.X, e.Y, best.X, best.Y, false, Tint.HealBeam);
        _c.Fb.Float(FloatKind.EnemyHeal, best.X, best.Y - best.Def.R - 10f, JsMath.Round(h), Tint.EnemyHeal);
    }

    // A thief reaches into the mouth: bait first, then anything small, then anything.
    private void Steal(Enemy e)
    {
        var run = _c.Run;
        var items = run.Bag.ItemList;
        if (items.Count == 0) { e.IsThief = false; return; }
        _pick.Clear();
        foreach (var it in items) if (it.Def.Bait || it.Def.Booby) _pick.Add(it);
        if (_pick.Count == 0) foreach (var it in items) if (it.Cells.Count <= _c.R.Thief.SmallCells) _pick.Add(it);
        if (_pick.Count == 0) foreach (var it in items) _pick.Add(it);
        var item = _c.Rng.Pick(_pick);
        int gx = item.Gx, gy = item.Gy;
        run.Bag.Remove(item);
        _c.Fb.Stolen(item, gx, gy);
        _c.Fb.Sound(Sfx.Steal);
        run.Stats.Stolen++;
        if (item.Def.Booby)
        {
            _c.Fb.Toast(ToastKind.ThiefTookBomb, item: item.Def);
            _c.Damage.Explode(e.X, e.Y, item.Def.At(ItemStat.Booby, item.Star, _c.R), item.Def.At(ItemStat.SpitR, item.Star, _c.R), null);
            return;
        }
        e.Carry.Add(item);
        e.State = EnemyState.Flee;
        _c.Fb.Toast(ToastKind.Stolen, item: item.Def, enemy: e.Def);
    }

    // A boss grabs the best working item (stars first, then size) and keeps fighting.
    private void Rob(Enemy e)
    {
        var run = _c.Run;
        ItemInstance best = null;
        int bestScore = int.MinValue;
        foreach (var it in run.Bag.ItemList)
        {
            if (it.Stun > 0) continue;
            int score = it.Star * 10 + it.Cells.Count;
            if (score > bestScore) { best = it; bestScore = score; }
        }
        if (best == null) return;
        int gx = best.Gx, gy = best.Gy;
        run.Bag.Remove(best);
        _c.Fb.Stolen(best, gx, gy);
        e.Carry.Add(best);
        _c.Fb.Sound(Sfx.Steal);
        run.Stats.Stolen++;
        _c.Fb.Toast(ToastKind.Robbed, item: best.Def, enemy: e.Def, value: best.Star);
    }
}
