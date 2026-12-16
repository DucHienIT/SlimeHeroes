// How a hit lands (demo: the opt object of Combat.damage). A struct so firing allocates nothing.
public struct HitOpts
{
    public bool HasOnHit;
    public float SlowPct;
    public float SlowDur;
    public float Stun;
    public float BurnDps;
    public float BurnDur;
    public float Shred;
    public float PoisonDps;
    public float PoisonDur;
    public float Shock;
    // This much more damage to a dazed or frozen foe (EvoFxDef.Shatter).
    public float Shatter;
    // Crit chance and crit damage on top of the run's (a Lucky Clover next to the item).
    public float CritAdd;
    public float CritDmgAdd;
    public bool PierceArmor;
    public float Execute;
    public Tint Tint;
    // An item's hit: it may crit (RunManager.CritChance), and a foe with Dodge may dodge it.
    public bool Item;
    // A blast (DamageSystem.Aoe): an item's, but never dodged.
    public bool Blast;
    // A Healer's hit: a foe it finishes does not rise again (EnemyDef.Revive; not in the demo: chapter 8's undead,
    // 2026-12-09).
    public bool Holy;
    // The item whose hit it is: its number shows in the colour of the item's type (Tint.ItemType). Null: no item's.
    public ItemDef From;
    // The belly item that dealt it: the damage is counted on it (ItemInstance.Dealt, the fight's damage ranking), and so
    // is the burn or poison it leaves (Enemy.BurnBy / PoisonBy). Null: no belly item's.
    public ItemInstance By;

    public static HitOpts Pierce(Tint tint) => new HitOpts { PierceArmor = true, Tint = tint };

    public void SetOnHit(OnHitDef o)
    {
        SlowPct = o.SlowPct; SlowDur = o.SlowDur; Stun = o.Stun;
        BurnDps = o.BurnDps; BurnDur = o.BurnDur; Shred = o.Shred;
        PoisonDps = o.PoisonDps; PoisonDur = o.PoisonDur; Shock = o.Shock;
        HasOnHit = o.Any;
    }
}
