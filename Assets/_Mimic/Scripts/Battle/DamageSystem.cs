using System;

// Hits on foes, status effects, damage over time, deaths and their drops, and hits on the Mimic
// (demo: combat.js damage / applyOnHit / dot / kill / hurtMimic / aoe / explode).
public class DamageSystem : UnityEngine.MonoBehaviour
{
    private BattleManager _c;
    // The Lifesteal skill's healing not paid out yet (it heals in whole points).
    private float _leech;

    // Called by BattleManager.Init before the first fight.
    public void Init(BattleManager c) => _c = c;

    // Returns the damage dealt (0 = could not be hit, or dodged).
    public float Hit(Enemy e, float amount, in HitOpts opt)
    {
        if (!e.CanBeHit) return 0f;
        var run = _c.Run;
        var fb = _c.Fb;
        // an elf's dodge (EnemyDef.Dodge): rolled only for a foe that dodges, so the other foes draw the same numbers
        if (opt.Item && !opt.Blast && e.Def.Dodge > 0 && _c.Rng.Chance(e.Def.Dodge))
        {
            fb.Float(FloatKind.Dodged, e.X, e.Y - e.Def.R - 8f, 0f, Tint.Block);
            return 0f;
        }
        // the roll only happens with some crit chance, so a run without it draws the same numbers as before
        float critChance = opt.Item ? run.CritChance + opt.CritAdd : 0f;
        bool crit = critChance > 0 && _c.Rng.Chance(critChance);
        if (crit) amount *= run.CritMul + opt.CritDmgAdd;
        // Shock (Storm): more from every hit; Shatter: more on a dazed or frozen foe.
        if (e.ShockT > 0) amount *= 1f + _c.T.ShockMul;
        if (opt.Shatter > 0 && e.StunT > 0) amount *= 1f + opt.Shatter;
        float v = opt.PierceArmor ? amount : Math.Max(1f, amount - e.Armor - e.AuraArmor);
        v = JsMath.Round(v);
        e.Hp -= v;
        e.Flash = 0.12f;
        fb.Burst(e.X, e.Y - 6f, opt.PierceArmor ? Tint.HitSparkPierce : Tint.HitSpark, 3);
        run.Stats.Dmg += v;
        if (opt.By != null) opt.By.Dealt += v;
        // An item's number is in its type's colour, a crit's too (bigger); any other in its tint as before.
        var tint = opt.From != null ? Tint.ItemType
            : opt.Tint != Tint.Plain ? opt.Tint : opt.PierceArmor && e.Armor > 0 ? Tint.ArmorPierce : Tint.Plain;
        if (crit && opt.From == null) tint = Tint.Gold;
        fb.Float(crit ? FloatKind.Crit : FloatKind.Damage, e.X + _c.Rng.Range(-8f, 8f), e.Y - e.Def.R - 8f, v, tint, crit, opt.From);
        if (opt.Item && run.Skills.Lifesteal > 0) Leech(v * run.Skills.Lifesteal);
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

    // The Lifesteal skill: heals in whole points as they add up, never over max HP.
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

    // The statuses a hit leaves (OnHitDef). Bosses take BossStunMul of a daze or a freeze.
    private void ApplyOnHit(Enemy e, in HitOpts o)
    {
        var T = _c.T;
        float stunK = e.Def.Boss ? T.BossStunMul : 1f;
        if (o.SlowDur > 0)
        {
            // Chill: each chill within the last one's slow counts; ChillToFreeze of them freeze the foe.
            e.ChillN = e.SlowT > 0 ? e.ChillN + 1 : 1;
            e.SlowP = Math.Max(e.SlowT > 0 ? e.SlowP : 0f, o.SlowPct);
            e.SlowT = Math.Max(e.SlowT, o.SlowDur);
            if (T.ChillToFreeze > 0 && e.ChillN >= T.ChillToFreeze)
            {
                e.ChillN = 0;
                float f = T.FreezeTime * stunK;
                e.StunT = Math.Max(e.StunT, f);
                e.FrozenT = Math.Max(e.FrozenT, f);
                _c.Fb.Float(FloatKind.Frozen, e.X, e.Y - e.Def.R - 34f, 0f, Tint.Freeze);
            }
        }
        if (o.Stun > 0) e.StunT = Math.Max(e.StunT, o.Stun * stunK);
        if (o.BurnDur > 0) Burn(e, o.BurnDps, o.BurnDur, o.By);
        if (o.PoisonDur > 0)
        {
            if (e.PoisonT <= 0) e.PoisonN = 0;
            if (e.PoisonT <= 0 || o.PoisonDps >= e.PoisonDps) e.PoisonBy = o.By;
            e.PoisonN = Math.Min(Math.Max(1, T.PoisonMaxStacks), e.PoisonN + 1);
            e.PoisonDps = Math.Max(e.PoisonT > 0 ? e.PoisonDps : 0f, o.PoisonDps);
            e.PoisonT = Math.Max(e.PoisonT, o.PoisonDur);
        }
        if (o.Shock > 0) e.ShockT = Math.Max(e.ShockT, o.Shock);
        if (o.Shred > 0 && e.Armor > 0)
        {
            e.Armor = Math.Max(0f, e.Armor - o.Shred);
            _c.Fb.Float(FloatKind.ArmorShred, e.X + 20f, e.Y - e.Def.R, 0f, Tint.ArmorPierce);
        }
    }

    // Sets a foe burning: the stronger burn and the longer time win. by: the belly item it is counted on (the stronger
    // burn's).
    private static void Burn(Enemy e, float dps, float dur, ItemInstance by)
    {
        if (e.BurnT <= 0 || dps >= e.BurnDps) e.BurnBy = by;
        e.BurnDps = Math.Max(e.BurnT > 0 ? e.BurnDps : 0f, dps);
        e.BurnT = Math.Max(e.BurnT, dur);
    }

    // A foe that dies burning hands its burn to the nearest live foe within BurnSpreadR (Fire, 2026-12-15).
    private void SpreadBurn(Enemy e)
    {
        float r = _c.T.BurnSpreadR;
        if (r <= 0 || e.BurnT <= 0 || e.BurnDps <= 0) return;
        Enemy best = null;
        float bd = r;
        var es = _c.EnemyList;
        for (int i = 0; i < es.Count; i++)
        {
            var o = es[i];
            if (o == e || !o.CanBeHit) continue;
            float d = BattleManager.Dist(o.X, o.Y, e.X, e.Y);
            if (d < bd) { bd = d; best = o; }
        }
        if (best == null) return;
        Burn(best, e.BurnDps, e.BurnT, e.BurnBy);
        _c.Fb.Line(FxKind.Beam, e.X, e.Y, best.X, best.Y, false, Tint.Burn);
    }

    // Damage over time: taken quietly, shown as one number every 0.5 s. by: the belly item it is counted on (null: none).
    public void Dot(Enemy e, float amount, Tint tint, float dt, ItemInstance by)
    {
        if (!e.CanBeHit) return;
        e.Hp -= amount;
        e.DotAcc += amount;
        _c.Run.Stats.Dmg += amount;
        if (by != null) by.Dealt += amount;
        e.DotTxt -= dt;
        if (e.DotTxt <= 0 && e.DotAcc >= 1f)
        {
            _c.Fb.Float(FloatKind.DotDamage, e.X + _c.Rng.Range(-10f, 10f), e.Y - e.Def.R, JsMath.Round(e.DotAcc), tint);
            e.DotAcc = 0f;
            e.DotTxt = 0.5f;
        }
        if (e.Hp <= 0) Kill(e);
    }

    // holy: the killing hit was a Healer's, so a foe that would rise again stays down.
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
            e.ClearStatus();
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
        SpreadBurn(e);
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
        float k = _c.R.Scale.Dmg(_c.Run.Wave);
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
        // The Dodge skill: the hit misses altogether (rolled only with some, so a run without it draws the same numbers).
        if (run.Skills.Dodge > 0 && _c.Rng.Chance(run.Skills.Dodge))
        {
            fb.Float(FloatKind.Dodged, fx, L.LidTop + 10f, 0f, Tint.Block);
            return;
        }
        // The belly's armor first, then the Guard runes and the Defense skill take their share off (at most 90%).
        float d = Math.Max(1f, (dmg - run.Bag.Armor()) * (1f - Math.Min(0.9f, run.Runes.Armor + run.Skills.Defense)));
        if (run.Shield > 0)
        {
            float s = Math.Min(run.Shield, d);
            run.Shield -= s;
            d -= s;
            fb.Float(FloatKind.Blocked, fx, L.LidTop + 10f, 0f, Tint.Block);
            if (run.Shield <= 0f) ShieldBurst();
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
        if (meleeAlive) Scorch(src);
        int thorns = run.Mut(MutationId.Thorns);
        if (meleeAlive && thorns > 0) Hit(src, thorns * _c.R.MutVal.Thorns, HitOpts.Pierce(Tint.Toxic));
        if (src != null && src.Def.Atk.Kind == AttackKind.Melee && !src.Dead)
        {
            float refl = 0f;
            ItemInstance by = null;
            foreach (var it in run.Bag.ItemList) if (it.Stun <= 0 && it.Fx.Reflect > refl) { refl = it.Fx.Reflect; by = it; }
            var ro = HitOpts.Pierce(Tint.Block);
            ro.By = by;
            if (refl > 0) Hit(src, dmg * refl, ro);
        }
        if (run.Hp <= 0 && !run.PhoenixUsed) TryPhoenix();
        if (run.Hp <= 0) run.Fall();
    }

    // The Lava Shell: a melee attacker catches fire (the strongest Scorch in the belly, ItemDef.Scorch).
    private void Scorch(Enemy src)
    {
        float dps = 0f;
        ItemInstance by = null;
        var items = _c.Run.Bag.ItemList;
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            if (it.Stun > 0 || it.Def.Scorch <= 0) continue;
            float d = it.Def.At(ItemStat.Scorch, it.Star, _c.R);
            if (d > dps) { dps = d; by = it; }
        }
        if (dps > 0) Burn(src, dps, _c.T.ScorchDur, by);
    }

    // The Quartz Shell's shield breaks with a burst: every foe within ShieldBurstReach of the feet takes the item's
    // ShieldBurst x its shield size, with its evolution's on-hit (a crack at star 5).
    private void ShieldBurst()
    {
        var items = _c.Run.Bag.ItemList;
        ItemInstance src = null;
        for (int i = 0; i < items.Count; i++)
            if (items[i].Stun <= 0 && items[i].Fx.ShieldBurst > 0) { src = items[i]; break; }
        if (src == null) return;
        float dmg = src.Def.At(ItemStat.Amount, src.Star, _c.R) * src.Fx.ShieldBurst;
        var opt = HitOpts.Pierce(Tint.ArmorPierce);
        opt.Item = true;
        opt.Blast = true;
        opt.From = src.Def;
        opt.By = src;
        opt.SetOnHit(src.Fx.OnHit);
        float reachY = _c.L.MouthY - _c.T.ShieldBurstReach;
        var es = _c.EnemyList;
        for (int i = 0; i < es.Count; i++)
            if (!es[i].Dead && es[i].Y > reachY) Hit(es[i], dmg, opt);
        _c.Fb.Fx(FxKind.Blast, _c.L.W / 2f, _c.L.MouthY, _c.T.ShieldBurstReach, Tint.ArmorPierce);
        _c.Fb.ItemFx(FxKind.Sparkle, src);
        _c.Fb.Sound(Sfx.Boom, 0.1f);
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
        MouthBlast(ph);
    }

    // The Phoenix Tear's rise scorches everything near the mouth.
    private void MouthBlast(ItemInstance ph)
    {
        var run = _c.Run;
        run.Shake = 14f;
        _c.Fb.Sound(Sfx.Evolve);
        var opt = HitOpts.Pierce(Tint.Burp);
        opt.From = ph.Def;
        opt.By = ph;
        float reachY = _c.L.MouthY - _c.T.PhoenixBlastReach;
        var es = _c.EnemyList;
        for (int i = 0; i < es.Count; i++)
            if (!es[i].Dead && es[i].Y > reachY) Hit(es[i], _c.T.PhoenixBlastDmg, opt);
    }

    // Only items' blasts land here (fireball, bomb, spat item, a thief's stolen bomb): opt is the item's hit (its
    // statuses, a Healer's holy, ...), always through armor and never dodged. knock: foes it pushes back.
    public void Aoe(float x, float y, float r, float dmg, HitOpts opt, float knock = 0f)
    {
        opt.PierceArmor = true;
        opt.Item = true;
        opt.Blast = true;
        float k = _c.T.AoeBodyK;
        var es = _c.EnemyList;
        for (int i = 0; i < es.Count; i++)
        {
            var e = es[i];
            if (e.Dead || BattleManager.Dist(e.X, e.Y, x, y) >= r + e.Def.R * k) continue;
            Hit(e, dmg, opt);
            if (knock > 0) Knock(e, knock);
        }
    }

    // Pushes a live foe back up the corridor (never past the gate), and out of its attack.
    public void Knock(Enemy e, float by)
    {
        if (by <= 0 || e.Dead || e.State == EnemyState.Flee) return;
        e.Y = Math.Max(_c.L.GateY + _c.T.KnockMinY, e.Y - by);
        if (e.State == EnemyState.Act) e.State = EnemyState.Walk;
    }

    // look: the item that blew up (null = a thief's stolen bomb); big: the Goo Bomb's own blast (gold, a big shake).
    public void Explode(float x, float y, float dmg, float r, ItemDef look, in HitOpts opt, bool big, float knock = 0f)
    {
        var run = _c.Run;
        Aoe(x, y, r, dmg, opt, knock);
        _c.Fb.Fx(FxKind.Blast, x, y, r, big ? Tint.Gold : Tint.SpitBlast);
        _c.Fb.Burst(x, y, Tint.SpitBurst, 14);
        run.Shake = Math.Max(run.Shake, big ? 14f : 7f);
        _c.Fb.Sound(look != null && !big ? Sfx.Hit : Sfx.Boom);
    }
}
