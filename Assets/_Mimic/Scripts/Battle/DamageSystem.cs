using System;

// Hits on foes, status effects, damage over time, deaths and their drops, and hits on the Mimic
// (demo: combat.js damage / applyOnHit / dot / kill / hurtMimic / aoe / explode).
public class DamageSystem : UnityEngine.MonoBehaviour
{
    private BattleManager _c;
    // Lifesteal talent healing not yet shown: it heals and floats in whole points.
    private float _leech;

    // Called by BattleManager.Init before the first fight.
    public void Init(BattleManager c) => _c = c;

    // Returns the damage dealt (0 = could not be hit, or dodged).
    public float Hit(Enemy e, float amount, in HitOpts opt)
    {
        if (!e.CanBeHit) return 0f;
        var run = _c.Run;
        var fb = _c.Fb;
        var tal = run.Talents;
        // an elf's dodge (EnemyDef.Dodge): rolled only for a foe that dodges, so the other foes draw the same numbers
        if (opt.Item && !opt.Blast && e.Def.Dodge > 0 && _c.Rng.Chance(e.Def.Dodge))
        {
            fb.Float(FloatKind.Dodged, e.X, e.Y - e.Def.R - 8f, 0f, Tint.Block);
            return 0f;
        }
        // the roll only happens with some crit chance, so a run without it draws the same numbers as before
        float critChance = opt.Item ? run.CritChance : 0f;
        bool crit = critChance > 0 && _c.Rng.Chance(critChance);
        if (crit) amount *= run.CritMul;
        float v = opt.PierceArmor ? amount : Math.Max(1f, amount - e.Armor - e.AuraArmor);
        v = JsMath.Round(v);
        e.Hp -= v;
        e.Flash = 0.12f;
        fb.Burst(e.X, e.Y - 6f, opt.PierceArmor ? Tint.HitSparkPierce : Tint.HitSpark, 3);
        run.Stats.Dmg += v;
        var tint = opt.Tint != Tint.Plain ? opt.Tint : opt.PierceArmor && e.Armor > 0 ? Tint.ArmorPierce : Tint.Plain;
        fb.Float(crit ? FloatKind.Crit : FloatKind.Damage, e.X + _c.Rng.Range(-8f, 8f), e.Y - e.Def.R - 8f, v, crit ? Tint.Gold : tint, crit);
        if (opt.Item && tal.Lifesteal > 0) Leech(v * tal.Lifesteal);
        if (e.Hp <= 0) { Kill(e, opt.Holy); return v; }
        if (opt.HasOnHit) ApplyOnHit(e, opt);
        if (opt.Execute > 0 && !e.Def.Boss && e.Hp / e.MaxHp < opt.Execute)
        {
            fb.Float(FloatKind.Execute, e.X, e.Y - e.Def.R - 34f, 0f, Tint.Execute, true);
            fb.Fx(FxKind.Slash, e.X, e.Y, 50f);
            Kill(e, opt.Holy);
        }
        return v;
    }

    public float Hit(Enemy e, float amount) => Hit(e, amount, default);

    // The lifesteal talent: heals in whole points as they add up, never over max HP.
    private void Leech(float amount)
    {
        var run = _c.Run;
        _leech += amount;
        if (_leech < 1f) return;
        float h = Math.Min(run.MaxHp - run.Hp, (float)Math.Floor(_leech));
        _leech -= (float)Math.Floor(_leech);
        if (h < 1f) return;
        run.Hp += h;
        _c.Fb.Float(FloatKind.Lifesteal, _c.L.W / 2f + _c.Rng.Range(-80f, 80f), _c.L.LidTop + 16f, h, Tint.Lifesteal);
    }

    // Slow / stun / bleed / shred. Bosses take 30% of a stun.
    private void ApplyOnHit(Enemy e, in HitOpts o)
    {
        if (o.SlowDur > 0)
        {
            e.SlowP = Math.Max(e.SlowT > 0 ? e.SlowP : 0f, o.SlowPct);
            e.SlowT = Math.Max(e.SlowT, o.SlowDur);
        }
        if (o.Stun > 0) e.StunT = Math.Max(e.StunT, o.Stun * (e.Def.Boss ? _c.T.BossStunMul : 1f));
        if (o.BleedDur > 0)
        {
            e.BleedDps = Math.Max(e.BleedT > 0 ? e.BleedDps : 0f, o.BleedDps);
            e.BleedT = Math.Max(e.BleedT, o.BleedDur);
        }
        if (o.Shred > 0 && e.Armor > 0)
        {
            e.Armor = Math.Max(0f, e.Armor - o.Shred);
            _c.Fb.Float(FloatKind.ArmorShred, e.X + 20f, e.Y - e.Def.R, 0f, Tint.ArmorPierce);
        }
    }

    // Damage over time: taken quietly, shown as one number every 0.5 s.
    public void Dot(Enemy e, float amount, Tint tint, float dt)
    {
        if (!e.CanBeHit) return;
        e.Hp -= amount;
        e.DotAcc += amount;
        _c.Run.Stats.Dmg += amount;
        e.DotTxt -= dt;
        if (e.DotTxt <= 0 && e.DotAcc >= 1f)
        {
            _c.Fb.Float(FloatKind.DotDamage, e.X + _c.Rng.Range(-10f, 10f), e.Y - e.Def.R, JsMath.Round(e.DotAcc), tint);
            e.DotAcc = 0f;
            e.DotTxt = 0.5f;
        }
        if (e.Hp <= 0) Kill(e);
    }

    // holy: the killing hit was a Holy item's, so a foe that would rise again stays down.
    public void Kill(Enemy e, bool holy = false)
    {
        var d = e.Def;
        var run = _c.Run;
        var fb = _c.Fb;
        if (d.Revive > 0 && !e.Revived && holy)
            fb.Float(FloatKind.Purified, e.X, e.Y - d.R - 20f, 0f, Tint.Gold, d.Boss);
        else if (d.Revive > 0 && !e.Revived)
        {
            e.Revived = true;
            e.Hp = JsMath.Round(e.MaxHp * d.Revive);
            e.ReviveT = d.Boss ? _c.T.ReviveLieBoss : _c.T.ReviveLie;
            e.BleedT = e.SlowT = e.StunT = 0f;
            if (e.State != EnemyState.Flee) e.State = EnemyState.Walk;
            fb.Burst(e.X, e.Y, Tint.ReviveBurst, 10);
            fb.Float(d.Boss ? FloatKind.ReviveBoss : FloatKind.Revive, e.X, e.Y - d.R - 20f, 0f, Tint.ReviveText, d.Boss);
            if (d.Boss)
            {
                run.Shake = 12f;
                fb.Toast(ToastKind.BossRises, enemy: d);
            }
            fb.Sound(Sfx.Hex, 0.1f);
            return;
        }
        e.Dead = true;
        e.Hp = 0f;
        run.Stats.Kills++;
        run.Stats.Foes[e.Def.Id] = (run.Stats.Foes.TryGetValue(e.Def.Id, out int k) ? k : 0) + 1;
        fb.Burst(e.X, e.Y, Tint.EnemyBody, d.Boss ? 40 : 12, d);
        fb.Sound(Sfx.Kill, 0.04f);
        if (d.Boss)
        {
            run.Stats.Bosses++;
            run.Shake = 18f;
            run.Boss = null;
            fb.Push(new FxEvent { Kind = FxKind.BossDown, EnemyDef = d, X = e.X, Y = e.Y });
            // No "{enemy} defeated!" toast (the user's call, 2026-12-09); BossDown still plays the fall.
            fb.Sound(Sfx.Boom);
        }
        if (d.Sapper) SapperChain(e);
        if (d.SplitN > 0 && !string.IsNullOrEmpty(d.SplitType)) Split(e);
        foreach (var it in e.Carry) _c.Loot.DropCarried(it, e.X + _c.Rng.Range(-_c.T.CarryDropJitter, _c.T.CarryDropJitter), e.Y);
        e.Carry.Clear();
        _c.Loot.RollDrops(e);
    }

    // A foe that splits (EnemyDef.SplitType / SplitN): its young spring up where it fell, spread across the lane like a
    // summon's, scaled by the wave like any spawn (a spawn line's HpMul does not reach them). Appended to the foe list
    // mid-step, as summons are, so the wave goes on until they are dead too.
    private void Split(Enemy e)
    {
        var d = e.Def;
        var T = _c.T;
        float w = _c.L.W;
        for (int i = 0; i < d.SplitN; i++)
        {
            float x = BattleManager.Clamp(e.X + (i - (d.SplitN - 1) / 2f) * T.SummonSpread, T.SummonClamp, w - T.SummonClamp);
            _c.Foes.Spawn(d.SplitType, x, Math.Max(_c.L.GateY, e.Y));
        }
    }

    // A bomb goblin killed on the way in: its charge goes off among its own.
    private void SapperChain(Enemy e)
    {
        var d = e.Def;
        float k = _c.Run.IsTower ? _c.Run.FloorDmg : _c.R.Scale.Dmg(_c.Run.Wave);
        _c.Fb.Fx(FxKind.Blast, e.X, e.Y, d.SapperR, Tint.Gold);
        _c.Fb.Float(FloatKind.Boom, e.X, e.Y - 30f, 0f, Tint.Gold, true);
        var opt = HitOpts.Pierce(Tint.Gold);
        var es = _c.EnemyList;
        for (int i = 0; i < es.Count; i++)
        {
            var o = es[i];
            if (o != e && BattleManager.Dist(o.X, o.Y, e.X, e.Y) < d.SapperR + o.Def.R * 0.5f) Hit(o, d.SapperBlast * k, opt);
        }
        _c.Fb.Sound(Sfx.Boom, 0.1f);
    }

    // src = the foe that struck (null for shots and blasts it no longer owns).
    public void HurtMimic(float dmg, Enemy src)
    {
        var run = _c.Run;
        if (run.Phase != RunPhase.Fight) return;
        var L = _c.L;
        var fb = _c.Fb;
        float fx = src != null ? src.X : L.W / 2f;
        var tal = run.Talents;
        if (tal.Dodge > 0 && _c.Rng.Chance(tal.Dodge))
        {
            fb.Float(FloatKind.Dodged, fx, L.LidTop + 10f, 0f, Tint.Block);
            return;
        }
        float d = Math.Max(1f, (dmg - run.Bag.Armor()) * (1f - tal.Defense));
        if (run.Shield > 0)
        {
            float s = Math.Min(run.Shield, d);
            run.Shield -= s;
            d -= s;
            fb.Float(FloatKind.Blocked, fx, L.LidTop + 10f, 0f, Tint.Block);
        }
        if (d <= 0) return;
        d = JsMath.Round(d);
        run.Hp -= d;
        run.Stats.Taken += (int)d;
        run.HurtFlash = 0.25f;
        run.Shake = Math.Max(run.Shake, 6f);
        fb.Float(FloatKind.MimicHurt, fx, L.LidTop + 30f, d, Tint.Hurt, true);
        fb.Sound(Sfx.Hurt, 0.08f);
        if (src != null && !src.Dead && src.Def.Lifesteal > 0) Drain(src, d);
        bool meleeAlive = src != null && src.Def.Atk.Kind == AttackKind.Melee && !src.Dead;
        int thorns = run.Mut(MutationId.Thorns);
        if (meleeAlive && thorns > 0) Hit(src, thorns * _c.R.MutVal.Thorns, HitOpts.Pierce(Tint.Toxic));
        if (src != null && src.Def.Atk.Kind == AttackKind.Melee && !src.Dead)
        {
            float refl = 0f;
            foreach (var it in run.Bag.ItemList) if (it.Stun <= 0) refl = Math.Max(refl, it.Fx.Reflect);
            if (refl > 0) Hit(src, dmg * refl, HitOpts.Pierce(Tint.Block));
        }
        if (run.Hp <= 0 && !run.PhoenixUsed) TryPhoenix();
        if (run.Hp <= 0) run.Fall();
    }

    // A vampire's bite (EnemyDef.Lifesteal): it heals that share of the damage it just dealt, in whole points, never
    // over its max HP.
    private void Drain(Enemy e, float dealt)
    {
        float h = Math.Min(e.MaxHp - e.Hp, JsMath.Round(dealt * e.Def.Lifesteal));
        if (h < 1f) return;
        e.Hp += h;
        _c.Fb.Float(FloatKind.EnemyHeal, e.X, e.Y - e.Def.R - 10f, h, Tint.EnemyHeal);
    }

    // Phoenix Tear: once per wave, rise at half HP and scorch everything near the mouth.
    private void TryPhoenix()
    {
        var run = _c.Run;
        ItemInstance ph = null;
        foreach (var it in run.Bag.ItemList) if (it.Stun <= 0 && it.Fx.Phoenix > 0) { ph = it; break; }
        if (ph == null) return;
        run.PhoenixUsed = true;
        run.Hp = JsMath.Round(run.MaxHp * ph.Fx.Phoenix);
        _c.Fb.ItemFx(FxKind.Evolve, ph);
        _c.Fb.Banner(BannerKind.Phoenix, ph);
        MouthBlast();
    }

    // The Phoenix Tear's rise and the ad revive both scorch everything near the mouth.
    internal void MouthBlast()
    {
        var run = _c.Run;
        run.Shake = 14f;
        _c.Fb.Sound(Sfx.Evolve);
        var opt = HitOpts.Pierce(Tint.Burp);
        float reachY = _c.L.MouthY - _c.T.PhoenixBlastReach;
        var es = _c.EnemyList;
        for (int i = 0; i < es.Count; i++)
            if (!es[i].Dead && es[i].Y > reachY) Hit(es[i], _c.T.PhoenixBlastDmg, opt);
    }

    // Only items' blasts land here (fireball, bomb, spat item, a thief's stolen bomb). holy: a Holy item's.
    public void Aoe(float x, float y, float r, float dmg, bool pierce, bool holy = false)
    {
        var opt = new HitOpts { PierceArmor = pierce, Item = true, Blast = true, Holy = holy };
        float k = _c.T.AoeBodyK;
        var es = _c.EnemyList;
        for (int i = 0; i < es.Count; i++)
        {
            var e = es[i];
            if (!e.Dead && BattleManager.Dist(e.X, e.Y, x, y) < r + e.Def.R * k) Hit(e, dmg, opt);
        }
    }

    // look: the item that blew up (null = a thief's stolen bomb). holy: a Holy item's blast.
    public void Explode(float x, float y, float dmg, float r, ItemDef look, bool holy = false)
    {
        var run = _c.Run;
        bool bomb = look != null && look.Id == "bomb";
        Aoe(x, y, r, dmg, true, holy);
        _c.Fb.Fx(FxKind.Blast, x, y, r, bomb ? Tint.Gold : Tint.SpitBlast);
        _c.Fb.Burst(x, y, Tint.SpitBurst, 14);
        run.Shake = Math.Max(run.Shake, bomb ? 14f : 7f);
        _c.Fb.Sound(look != null && !bomb ? Sfx.Hit : Sfx.Boom);
    }
}
