// How a hit lands (demo: the opt object of Combat.damage). A struct so firing allocates nothing.
public struct HitOpts
{
    public bool HasOnHit;
    public float SlowPct;
    public float SlowDur;
    public float Stun;
    public float BleedDps;
    public float BleedDur;
    public float Shred;
    public bool PierceArmor;
    public float Execute;
    public Tint Tint;
    // An item's hit: the crit and lifesteal talents apply, and a foe with Dodge may dodge it.
    public bool Item;
    // A blast (DamageSystem.Aoe): an item's, but never dodged.
    public bool Blast;
    // A Holy item's hit (bell, candle, holy water...): a foe it finishes does not rise again (EnemyDef.Revive;
    // not in the demo: chapter 8's undead, 2026-12-09).
    public bool Holy;

    public static HitOpts Pierce(Tint tint) => new HitOpts { PierceArmor = true, Tint = tint };

    public void SetOnHit(OnHitDef o)
    {
        SlowPct = o.SlowPct; SlowDur = o.SlowDur; Stun = o.Stun;
        BleedDps = o.BleedDps; BleedDur = o.BleedDur; Shred = o.Shred;
        HasOnHit = o.Any;
    }
}
