using System;
using System.Collections.Generic;

// Items in the belly charging and firing out of the mouth, plus the Fire Burp mutation
// (demo: combat.js updateItems / itemDmg / hitOpts / pickTargets / fire / updateBurp).
public class ItemFiring : UnityEngine.MonoBehaviour
{
    private BattleManager _c;
    private readonly List<Enemy> _live = new List<Enemy>(64);
    private readonly List<Enemy> _targets = new List<Enemy>(8);
    private readonly HashSet<Enemy> _chained = new HashSet<Enemy>();
    private readonly OnHitDef _onHit = new OnHitDef();
    private readonly float[] _score = new float[128];

    // The War Hammer, the item Mighty Swing (MutationId.Shark) boosts.
    public const string FistId = "hammer";

    // Called by BattleManager.Init before the first fight.
    public void Init(BattleManager c) => _c = c;

    public void Tick(float dt)
    {
        var run = _c.Run;
        // Gut Growth and the Haste runes: items charge that share faster.
        float gut = 1f + run.Mut(MutationId.Gut) * _c.R.MutVal.Gut + run.Runes.Haste + run.Skills.Haste;
        var items = run.Bag.Items;
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            it.Flash = Math.Max(0f, it.Flash - dt);
            it.Pop = Math.Max(0f, it.Pop - dt * 3f);
            if (it.Dash > 0f) it.Dash = Math.Max(0f, it.Dash - dt);
            if (it.Stun > 0) { it.Stun -= dt; continue; }
            float sick = 1f;
            if (it.Sick > 0) { it.Sick -= dt; sick = _c.R.Hex.SickSlow; }
            var a = it.Act;
            if (!a.IsActive) continue;
            float cd = Stat(it, ItemStat.Cd) / (it.SpdMul * gut * sick);
            if (it.Charge < 1f) it.Charge = Math.Min(1f, it.Charge + dt / cd);
            if (it.Charge >= 1f && Fire(it)) { it.Charge = 0f; it.Flash = 0.18f; it.Pop = 1f; }
        }
    }

    // An item's number at its star (typed per star, or its formula), before mutations and buffs.
    private float Stat(ItemInstance it, ItemStat s) => it.Def.At(s, it.Star, _c.R);

    // An item's act range at its star.
    private float Reach(ItemInstance it) => Stat(it, ItemStat.Range);

    // The farthest a shot item (throw, cleave, snipe, pierce, fireball, bomb) aims: foes within its Range of the mouth.
    // Range 0 = the whole corridor, as in the demo (the user's call, 2026-11-10: shots reach 90% of it).
    private float ShotMinY(ItemInstance it)
    {
        float r = Reach(it);
        return r > 0f ? _c.L.MouthY - r : float.NegativeInfinity;
    }

    // Leaves in _live only the foes at minY or nearer the mouth, in their order, without allocating.
    private void KeepNear(float minY)
    {
        int n = 0;
        for (int i = 0; i < _live.Count; i++) if (_live[i].Y >= minY) _live[n++] = _live[i];
        _live.RemoveRange(n, _live.Count - n);
    }

    // An item's damage per hit, with its neighbours' buff.
    public float ItemDamage(ItemInstance it) => OwnDamage(it, it.DmgMul);

    // The same with dmgMul for its neighbours' buff: its info card, for a dragged item, shows the buff where it lands.
    public float OwnDamage(ItemInstance it, float dmgMul)
    {
        var run = _c.Run;
        // Power runes: a share more on every item (RuneBonus.Damage).
        float d = Stat(it, ItemStat.Dmg) * dmgMul * (1f + run.Runes.Damage + run.Skills.Damage);
        if (it.Id == FistId) d *= 1f + run.Mut(MutationId.Shark) * _c.R.MutVal.SharkDmg;
        return d;
    }

    // The belly's attack on the stats bar (MimicStatsView): every firing item's damage per shot, as its info card shows
    // it, petrified ones left out (as Bag.Armor leaves them out).
    public float BellyDamage()
    {
        float d = 0f;
        var items = _c.Run.Bag.ItemList;
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            if (it.Stun > 0 || !it.Act.HitsFoes) continue;
            d += ItemDamage(it);
        }
        return d;
    }

    // HP the belly's healers give back each time they go off (the stats bar's heart): items only, nothing from outside.
    public float BellyHeal()
    {
        float h = 0f;
        var items = _c.Run.Bag.ItemList;
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            if (it.Stun > 0 || !it.Act.IsActive || it.Act.Type != ActType.Heal) continue;
            h += Stat(it, ItemStat.Amount);
        }
        return h;
    }

    // Seconds between shots right now.
    public float ItemCooldown(ItemInstance it) => ItemCooldown(it, it.SpdMul);

    // The same with spdMul for its neighbours' buff (the info card, as OwnDamage).
    public float ItemCooldown(ItemInstance it, float spdMul)
    {
        var run = _c.Run;
        float gut = 1f + run.Mut(MutationId.Gut) * _c.R.MutVal.Gut + run.Runes.Haste + run.Skills.Haste;
        return Stat(it, ItemStat.Cd) / (spdMul * gut);
    }

    // On-hit = the item's own act (with its numbers typed per star, then its evolution's: later wins) + the statuses the
    // cores touching it infuse (Bag.Recompute; the stronger of a kind wins). A Healer's hit is holy.
    private HitOpts HitOptsOf(ItemInstance it)
    {
        var a = it.Act;
        var fx = it.Fx;
        _onHit.Clear();
        _onHit.OverlayWith(a.OnHit);
        it.Def.PerStarOnHit(it.Star, _onHit);
        _onHit.OverlayWith(fx.OnHit);
        if (it.HasGrant) _onHit.MergeWith(it.GrantOnHit);
        var o = new HitOpts
        {
            PierceArmor = a.ArmorBreak || fx.PierceArmor || (it.HasGrant && it.GrantPierce),
            Execute = fx.Execute,
            Item = true,
            Holy = it.Def.HasTag(ItemTags.Healer),
            From = it.Def,
            By = it,
            Shatter = fx.Shatter,
            CritAdd = it.CritAdd,
            CritDmgAdd = it.CritDmgAdd,
        };
        o.SetOnHit(_onHit);
        return o;
    }

    // Targets per charge: the act's own, or its evolution's when that is more.
    private static int Shots(ActDef a, EvoFxDef fx) => Math.Max(1, Math.Max(a.Shots, fx.Shots));

    // Up to n distinct targets; the foe carrying loot always first. frontFirst: nearest the mouth first.
    private void PickTargets(int n, bool frontFirst)
    {
        _targets.Clear();
        var rob = BattleManager.Robber(_live);
        if (rob != null) _targets.Add(rob);
        while (_targets.Count < n)
        {
            Enemy best = null;
            foreach (var e in _live)
            {
                if (_targets.Contains(e)) continue;
                if (best == null || (frontFirst ? e.Y > best.Y : e.Y < best.Y)) best = e;
            }
            if (best == null) break;
            _targets.Add(best);
        }
    }

    private bool Fire(ItemInstance it)
    {
        var run = _c.Run;
        var a = it.Act;
        var fx = it.Fx;
        var ho = HitOptsOf(it);
        _c.FillLive(_live);
        _c.ItemCenter(it, out float ix, out _);
        var L = _c.L;
        var T = _c.T;
        float ox = BattleManager.Clamp(ix, _c.BellyX0 + T.MouthMargin, L.W - _c.BellyX0 - T.MouthMargin);
        float oy = L.MouthGapY;
        bool evo = it.Star >= _c.R.Star.EvolveAt;
        switch (a.Type)
        {
            case ActType.Bite: return Bite(it, a, fx, ho, ox, evo);
            case ActType.Throw:
            case ActType.Cleave:
            {
                KeepNear(ShotMinY(it));
                PickTargets(Shots(a, fx), true);
                if (_targets.Count == 0) return false;
                float splash = Stat(it, ItemStat.Splash), splashR = Stat(it, ItemStat.Radius);
                for (int i = 0; i < _targets.Count; i++)
                {
                    var e = _targets[i];
                    var p = _c.NewProj(ProjKind.Throw);
                    p.X = ox + i * T.ThrowStep; p.Y = oy; p.Target = e; p.Tx = e.X; p.Ty = e.Y;
                    p.Spd = T.ThrowSpeed; p.Dmg = ItemDamage(it); p.Look = it.Def; p.Spin = i;
                    p.Splash = splash; p.R = splashR; p.Hit = ho; p.Evo = evo; p.Knock = fx.Knock;
                    Away(p, it);
                }
                run.MouthOpen = 0.6f;
                _c.Fb.Sound(Sfx.Throw, 0.05f);
                return true;
            }
            case ActType.Snipe:
            {
                KeepNear(ShotMinY(it));
                PickTargets(Shots(a, fx), false);
                if (_targets.Count == 0) return false;
                for (int i = 0; i < _targets.Count; i++)
                {
                    var e = _targets[i];
                    var p = _c.NewProj(ProjKind.Arrow);
                    p.X = ox + (i - (_targets.Count - 1) / 2f) * T.ArrowStep; p.Y = oy; p.Target = e; p.Tx = e.X; p.Ty = e.Y;
                    p.Spd = T.ArrowSpeed; p.Dmg = ItemDamage(it); p.Hit = ho; p.Evo = evo; p.Look = it.Def;
                    From(p, it);
                }
                it.Kick(_targets[0].X, _targets[0].Y);
                run.MouthOpen = 0.5f;
                _c.Fb.Sound(Sfx.Arrow, 0.05f);
                return true;
            }
            case ActType.Pierce:
            {
                KeepNear(ShotMinY(it));
                var e = BattleManager.Front(_live);
                if (e == null) return false;
                float baseAng = (float)Math.Atan2(e.Y - oy, e.X - ox);
                int n = Math.Max(1, fx.Fan);
                float width = Stat(it, ItemStat.Width);
                for (int i = 0; i < n; i++)
                {
                    float ang = baseAng + (i - (n - 1) / 2f) * T.FanSpread;
                    var p = _c.NewProj(ProjKind.Pierce);
                    p.X = ox; p.Y = oy;
                    p.Vx = (float)Math.Cos(ang) * T.PierceSpeed; p.Vy = (float)Math.Sin(ang) * T.PierceSpeed;
                    p.Dmg = ItemDamage(it); p.Width = width; p.Look = it.Def; p.Ang = ang; p.Life = T.PierceLife;
                    p.Hit = ho; p.Knock = fx.Knock; p.Evo = evo;
                    Away(p, it);
                }
                run.MouthOpen = 0.7f;
                _c.Fb.Sound(Sfx.Throw, 0.05f);
                return true;
            }
            case ActType.Fireball:
            case ActType.Bomb:
                return Lob(it, a, fx, ho, ox, oy, evo);
            case ActType.Chain: return Chain(it, a, fx, ho, ox, oy, evo);
            case ActType.Heal: return Heal(it, a, fx);
            case ActType.Shield: return Shield(it, fx);
            case ActType.Ring: return Ring(it, a, fx, ho);
        }
        return false;
    }

    // An item's shot leaves from the item where it floats behind the slime (ShotView blends its first stretch from
    // there): it remembers its item and where on the floor it set off.
    private static void From(Projectile p, ItemInstance it)
    {
        p.From = it;
        p.StartX = p.X;
        p.StartY = p.Y;
    }

    // A shot that is the item's own picture (a throw, a pierce, a lobbed bomb): the item is away until it is back
    // (ItemInstance.Thrown; ProjectileManager brings it back from where the shot ends).
    private static void Away(Projectile p, ItemInstance it)
    {
        From(p, it);
        p.Away = true;
        it.Thrown++;
    }

    private bool Bite(ItemInstance it, ActDef a, EvoFxDef fx, HitOpts ho, float ox, bool evo)
    {
        var run = _c.Run;
        float range = Reach(it) + run.Mut(MutationId.Shark) * _c.R.MutVal.SharkRange;
        float minY = _c.L.MouthY - range;
        _targets.Clear();
        foreach (var e in _live) if (e.Y >= minY && !e.Def.Fly) _targets.Add(e);
        if (_targets.Count == 0) return false;
        // Nearest to the fang's own column first.
        if (!fx.BiteAll)
        {
            Enemy best = _targets[0];
            foreach (var e in _targets) if (Math.Abs(e.X - ox) < Math.Abs(best.X - ox)) best = e;
            _targets.Clear();
            _targets.Add(best);
        }
        float dealt = 0f;
        float dmg = ItemDamage(it);
        // The item strikes out at the (first) foe and back (BellyView draws the dash).
        it.StartDash(_targets[0].X, _targets[0].Y, ItemInstance.BiteDashTime, false);
        foreach (var e in _targets)
        {
            dealt += _c.Damage.Hit(e, dmg, ho);
            _c.Damage.Knock(e, fx.Knock);
            _c.Fb.Fx(FxKind.Chomp, e.X, e.Y, 0f, Tint.Plain, evo);
        }
        Lifesteal(fx, dealt);
        run.MouthOpen = 1f;
        _c.Fb.Sound(Sfx.Chomp, 0.06f);
        return true;
    }

    // Heals the slime fx.Lifesteal of the damage dealt (whole points, never over its max HP).
    private void Lifesteal(EvoFxDef fx, float dealt)
    {
        if (fx.Lifesteal <= 0 || dealt <= 0) return;
        var run = _c.Run;
        float h = Math.Min(run.MaxHp - run.Hp, dealt * fx.Lifesteal);
        if (h < 1f) return;
        run.Hp += h;
        _c.Fb.Float(FloatKind.Lifesteal, _c.L.W / 2f + _c.Rng.Range(-80f, 80f), _c.L.LidTop + 16f, JsMath.Round(h), Tint.Lifesteal);
    }

    // Fireball / bomb: aim at the thickest crowd within reach (the crowd round a target counts every foe, in reach or not).
    private bool Lob(ItemInstance it, ActDef a, EvoFxDef fx, HitOpts ho, float ox, float oy, bool evo)
    {
        if (_live.Count == 0) return false;
        var run = _c.Run;
        var T = _c.T;
        int count = Math.Min(_live.Count, _score.Length);
        float minY = ShotMinY(it);
        // The crowd is counted in the act's own R (a fireball's blast grows with stars, its aim does not), or in the
        // radius typed for this star.
        float blast = Stat(it, ItemStat.Radius);
        float crowd = it.Def.ByHand(ItemStat.Radius, it.Star, out float typed) ? typed : a.R;
        int near = 0;
        for (int i = 0; i < count; i++)
        {
            var e = _live[i];
            // Out of reach: never aimed at (every score in reach is 0 or more).
            if (e.Y < minY) { _score[i] = -1f; continue; }
            near++;
            int s = 0;
            foreach (var o in _live) if (BattleManager.Dist(e.X, e.Y, o.X, o.Y) < crowd) s++;
            _score[i] = s + e.Y / 1000f;
        }
        if (near == 0) return false;
        int n = Math.Min(Shots(a, fx), near);
        _targets.Clear();
        for (int k = 0; k < n; k++)
        {
            int bi = -1;
            for (int i = 0; i < count; i++)
                if (_score[i] >= 0f && !_targets.Contains(_live[i]) && (bi < 0 || _score[i] > _score[bi])) bi = i;
            _targets.Add(_live[bi]);
        }
        bool bomb = a.Type == ActType.Bomb;
        foreach (var t in _targets)
        {
            var p = _c.NewProj(bomb ? ProjKind.Lob : ProjKind.Fireball);
            p.X = ox; p.Y = oy; p.Target = t; p.Tx = t.X; p.Ty = t.Y; p.Dmg = ItemDamage(it);
            p.ZoneDps = fx.ZoneDps; p.ZoneDur = fx.ZoneDur; p.Evo = evo; p.Hit = ho; p.Knock = fx.Knock;
            p.R = blast;
            if (bomb) { p.Spd = T.LobSpeed; p.Look = it.Def; Away(p, it); }
            else { p.Spd = T.FireballSpeed; From(p, it); }
        }
        if (!bomb) it.Kick(_targets[0].X, _targets[0].Y);
        run.MouthOpen = 0.8f;
        _c.Fb.Sound(bomb ? Sfx.Throw : Sfx.Fire, 0.08f);
        return true;
    }

    private bool Chain(ItemInstance it, ActDef a, EvoFxDef fx, HitOpts ho, float ox, float oy, bool evo)
    {
        var e = BattleManager.Front(_live);
        if (e == null) return false;
        var run = _c.Run;
        it.Kick(e.X, e.Y);
        _chained.Clear();
        float px = ox, py = oy;
        float dmg = ItemDamage(it);
        // 99 jumps or more = every foe on the field, however far.
        int jumps = (int)Math.Round(Stat(it, ItemStat.Jumps));
        bool all = jumps >= 99;
        float reach = Reach(it);
        var opt = ho;
        opt.PierceArmor = true;
        opt.Tint = Tint.Lightning;
        for (int j = 0; j < jumps && e != null; j++)
        {
            _chained.Add(e);
            // The first jump leaves from the item itself (FieldFx: where it floats behind the slime).
            _c.Fb.Line(FxKind.Bolt, px, py, e.X, e.Y, evo, Tint.Plain, j == 0 ? it : null);
            _c.Damage.Hit(e, dmg, opt);
            px = e.X; py = e.Y;
            Enemy next = null;
            float nd = all ? 99999f : reach;
            foreach (var o in _live)
            {
                if (_chained.Contains(o) || o.Dead) continue;
                float dd = BattleManager.Dist(px, py, o.X, o.Y);
                if (dd < nd) { nd = dd; next = o; }
            }
            e = next;
        }
        run.MouthOpen = 0.6f;
        _c.Fb.Sound(Sfx.Zap, 0.06f);
        if (all) run.Shake = Math.Max(run.Shake, 5f);
        return true;
    }

    // Cures stone and plague on the items next to it (the whole belly with CleanseAll). True if it cured any.
    private bool Cleanse(ItemInstance it, ActDef a, EvoFxDef fx)
    {
        if (!fx.CleanseAll && !a.Cleanse) return false;
        var bag = _c.Run.Bag;
        var pool = fx.CleanseAll ? bag.Items : bag.Neighbors(it, false);
        bool did = false;
        for (int i = 0; i < pool.Count; i++)
        {
            var n = pool[i];
            if (n.Stun <= 0 && n.Sick <= 0) continue;
            n.Stun = 0f;
            n.Sick = 0f;
            did = true;
            _c.Fb.ItemFx(FxKind.Sparkle, n);
        }
        return did;
    }

    // A ring (the War Drum's shockwave, the Snow Globe's cold wave): hits every foe within Range of the feet, fliers too,
    // with its statuses, and cleanses like a heal. Holds its charge while there is no foe in reach and nothing to cure.
    // Its evolution's knockback pushes them back and its lifesteal heals from the damage dealt.
    private bool Ring(ItemInstance it, ActDef a, EvoFxDef fx, HitOpts ho)
    {
        var run = _c.Run;
        float minY = _c.L.MouthY - Reach(it);
        _targets.Clear();
        foreach (var e in _live) if (e.Y >= minY) _targets.Add(e);
        bool cured = Cleanse(it, a, fx);
        if (_targets.Count == 0 && !cured) return false;
        float dmg = ItemDamage(it);
        float dealt = 0f;
        foreach (var e in _targets)
        {
            dealt += _c.Damage.Hit(e, dmg, ho);
            _c.Damage.Knock(e, fx.Knock);
        }
        Lifesteal(fx, dealt);
        // A chilling ring (the Snow Globe) flashes icy, any other gold.
        _c.Fb.Fx(FxKind.Blast, _c.L.W / 2f, _c.L.MouthY, Stat(it, ItemStat.Range), a.OnHit.SlowDur > 0 ? Tint.Freeze : Tint.Gold);
        _c.Fb.ItemFx(FxKind.Sparkle, it);
        run.MouthOpen = Math.Max(run.MouthOpen, 0.8f);
        run.Shake = Math.Max(run.Shake, 3f);
        _c.Fb.Sound(Sfx.Bell, 0.1f);
        return true;
    }

    private bool Heal(ItemInstance it, ActDef a, EvoFxDef fx)
    {
        var run = _c.Run;
        bool did = Cleanse(it, a, fx);
        float amount = Stat(it, ItemStat.Amount);
        if (run.Hp < run.MaxHp)
        {
            float h = Math.Min(run.MaxHp - run.Hp, amount);
            run.Hp += h;
            amount -= h;
            did = true;
            _c.Fb.Float(FloatKind.MimicHeal, _c.L.W / 2f + _c.Rng.Range(-60f, 60f), _c.L.LidTop + 20f, JsMath.Round(h), Tint.MimicHeal);
        }
        // Sunrise Tonic: what heals past max HP becomes shield (up to the usual cap), in a fight only.
        if (fx.Overheal && amount > 0 && _live.Count > 0)
        {
            float cap = run.MaxHp * 0.5f;
            if (run.Shield < cap)
            {
                run.Shield = Math.Min(cap, run.Shield + amount);
                did = true;
            }
        }
        if (!did) return false;
        _c.Fb.ItemFx(FxKind.Sparkle, it);
        _c.Fb.Sound(Sfx.Heal, 0.1f);
        return true;
    }

    private bool Shield(ItemInstance it, EvoFxDef fx)
    {
        var run = _c.Run;
        float cap = run.MaxHp * (fx.ShieldCap > 0 ? fx.ShieldCap : 0.5f);
        if (run.Shield >= cap || _live.Count == 0) return false;
        run.Shield = Math.Min(cap, run.Shield + Stat(it, ItemStat.Amount));
        _c.Fb.ItemFx(FxKind.Sparkle, it);
        _c.Fb.Sound(Sfx.Shield, 0.1f);
        return true;
    }

    // Fire Burp: every BurpCd seconds, scorch every foe near the mouth.
    public void TickBurp(float dt)
    {
        var run = _c.Run;
        int lv = run.Mut(MutationId.Burp);
        if (lv <= 0) return;
        var v = _c.R.MutVal;
        _c.BurpT += dt;
        if (_c.BurpT < v.BurpCd) return;
        _c.FillLive(_live);
        float minY = _c.L.MouthY - v.BurpReach;
        _targets.Clear();
        foreach (var e in _live) if (e.Y >= minY) _targets.Add(e);
        if (_targets.Count == 0) return;
        _c.BurpT = 0f;
        var opt = HitOpts.Pierce(Tint.Burp);
        foreach (var e in _targets) _c.Damage.Hit(e, lv * v.BurpDmg, opt);
        _c.Fb.Fx(FxKind.Burp, 0f, 0f);
        run.MouthOpen = 1.5f;
        _c.Fb.Sound(Sfx.Burp);
    }
}
