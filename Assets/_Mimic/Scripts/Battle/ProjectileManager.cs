using System;

// Everything in flight, its impact, and the fire pools impacts leave (demo: combat.js updateProjectiles / hitProj /
// updateZones; its spit went with every touch in a fight, 2026-12-15).
public class ProjectileManager : UnityEngine.MonoBehaviour
{
    private BattleManager _c;

    // Called by BattleManager.Init before the first fight.
    public void Init(BattleManager c) => _c = c;

    public void Tick(float dt)
    {
        var list = _c.ProjList;
        var T = _c.T;
        for (int i = 0; i < list.Count; i++)
        {
            var p = list[i];
            if (p.Done) continue;
            if (p.Kind == ProjKind.Pierce) { UpdatePierce(p, dt); continue; }
            if (p.Target != null && !p.Target.Dead) { p.Tx = p.Target.X; p.Ty = p.Target.Y; }
            float dx = p.Tx - p.X, dy = p.Ty - p.Y;
            float d = (float)Math.Sqrt(dx * dx + dy * dy);
            float step = p.Spd * dt;
            p.Spin += dt * 18f;
            if (d <= step + T.ProjHitSlack)
            {
                p.X = p.Tx;
                p.Y = p.Ty;
                Impact(p);
                p.Done = true;
            }
            else
            {
                p.X += dx / d * step;
                p.Y += dy / d * step;
                p.Ang = (float)Math.Atan2(dy, dx);
            }
        }
        for (int i = list.Count - 1; i >= 0; i--)
        {
            if (!list[i].Done) continue;
            ComeBack(list[i]);
            _c.FreeProj(list[i]);
            list.RemoveAt(i);
        }
    }

    // A thrown item's picture ended (hit, or flew off): with none of its copies left in flight, the item flies back
    // from there to its place behind the slime (ItemInstance.StartDash, the way back only).
    private static void ComeBack(Projectile p)
    {
        var it = p.From;
        if (!p.Away || it == null || it.Thrown <= 0) return;
        if (--it.Thrown == 0) it.StartDash(p.X, p.Y, ItemInstance.ThrowBackTime, true);
    }

    // Flies straight, hitting each foe on its line once; may knock them back.
    private void UpdatePierce(Projectile p, float dt)
    {
        var L = _c.L;
        var T = _c.T;
        p.X += p.Vx * dt;
        p.Y += p.Vy * dt;
        p.Life -= dt;
        var es = _c.EnemyList;
        for (int i = 0; i < es.Count; i++)
        {
            var e = es[i];
            if (p.HitSet.Contains(e) || !e.CanBeHit) continue;
            if (BattleManager.Dist(p.X, p.Y, e.X, e.Y) >= e.Def.R + p.Width * 0.5f) continue;
            p.HitSet.Add(e);
            _c.Damage.Hit(e, p.Dmg, p.Hit);
            _c.Damage.Knock(e, p.Knock);
        }
        float off = T.PierceOffscreen;
        if (p.Life <= 0 || p.Y < L.FieldTop - off || p.X < -off || p.X > L.W + off) p.Done = true;
    }

    private void Impact(Projectile p)
    {
        var dmg = _c.Damage;
        var fb = _c.Fb;
        var T = _c.T;
        switch (p.Kind)
        {
            case ProjKind.EnemyArrow:
            case ProjKind.EnemyBolt:
                dmg.HurtMimic(p.Dmg, p.Src != null && !p.Src.Dead ? p.Src : null);
                break;
            case ProjKind.Throw:
                if (p.Target == null || p.Target.Dead) break;
                dmg.Hit(p.Target, p.Dmg, p.Hit);
                dmg.Knock(p.Target, p.Knock);
                if (p.Splash > 0)
                {
                    var es = _c.EnemyList;
                    for (int i = 0; i < es.Count; i++)
                    {
                        var e = es[i];
                        if (e.Dead || e == p.Target || BattleManager.Dist(e.X, e.Y, p.Tx, p.Ty) >= p.R) continue;
                        dmg.Hit(e, p.Dmg * p.Splash, p.Hit);
                        dmg.Knock(e, p.Knock);
                    }
                    fb.Fx(FxKind.Slash, p.Tx, p.Ty, p.R);
                }
                fb.Sound(Sfx.Hit, 0.04f);
                break;
            case ProjKind.Arrow:
                if (p.Target == null || p.Target.Dead) break;
                dmg.Hit(p.Target, p.Dmg, p.Hit);
                fb.Sound(Sfx.Hit, 0.04f);
                break;
            case ProjKind.Fireball:
                dmg.Aoe(p.Tx, p.Ty, p.R, p.Dmg, p.Hit, p.Knock);
                fb.Fx(FxKind.Blast, p.Tx, p.Ty, p.R, Tint.FireBlast);
                if (p.ZoneDur > 0) AddZone(p.Tx, p.Ty, p.R * T.ZoneRadiusFireball, p.ZoneDps, p.ZoneDur, p.Hit.By);
                break;
            case ProjKind.Lob:
                dmg.Explode(p.Tx, p.Ty, p.Dmg, p.R, p.Look, p.Hit, true, p.Knock);
                if (p.ZoneDur > 0) AddZone(p.Tx, p.Ty, p.R * T.ZoneRadiusLob, p.ZoneDps, p.ZoneDur, p.Hit.By);
                break;
        }
    }

    private void AddZone(float x, float y, float r, float dps, float dur, ItemInstance by)
    {
        var z = _c.NewZone();
        z.X = x; z.Y = y; z.R = r; z.Dps = dps; z.T = dur; z.Max = dur; z.By = by;
    }

    public void TickZones(float dt)
    {
        var zones = _c.ZoneList;
        var es = _c.EnemyList;
        float k = _c.T.ZoneBodyK;
        for (int i = 0; i < zones.Count; i++)
        {
            var z = zones[i];
            z.T -= dt;
            for (int j = 0; j < es.Count; j++)
            {
                var e = es[j];
                if (!e.Dead && !e.Def.Fly && BattleManager.Dist(e.X, e.Y, z.X, z.Y) < z.R + e.Def.R * k)
                    _c.Damage.Dot(e, z.Dps * dt, Tint.ZoneFire, dt, z.By);
            }
        }
        for (int i = zones.Count - 1; i >= 0; i--)
        {
            if (zones[i].T > 0) continue;
            _c.FreeZone(zones[i]);
            zones.RemoveAt(i);
        }
    }
}
