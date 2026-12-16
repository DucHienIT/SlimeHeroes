using System;

// Status a hit leaves on a foe. Zero = not applied. The item set of 2026-12-15 gave each type its own:
// Chill (Ice: the slow; ChillToFreeze chills in a row freeze it), Burn (Fire: damage over time that spreads to the
// nearest foe when a burning one dies), Poison (Toxic: stacks up to PoisonMaxStacks, each stack its own damage), Shock
// (Storm: the foe takes ShockMul more from every hit), Daze (Crystal / Light: the stun) and Crack (armor stripped).
// The numbers of those rules are in Rules > Combat.
[Serializable]
public class OnHitDef
{
    public float SlowPct;
    public float SlowDur;
    public float Stun;
    public float BurnDps;
    public float BurnDur;
    public float Shred;
    public float PoisonDps;
    public float PoisonDur;
    // Seconds a hit leaves the foe shocked.
    public float Shock;

    public bool Any => SlowDur > 0 || Stun > 0 || BurnDur > 0 || Shred > 0 || PoisonDur > 0 || Shock > 0;

    // Later sources override earlier ones field by field, like Object.assign in the demo.
    public void OverlayWith(OnHitDef o)
    {
        if (o == null) return;
        if (o.SlowDur > 0) { SlowPct = o.SlowPct; SlowDur = o.SlowDur; }
        if (o.Stun > 0) Stun = o.Stun;
        if (o.BurnDur > 0) { BurnDps = o.BurnDps; BurnDur = o.BurnDur; }
        if (o.Shred > 0) Shred = o.Shred;
        if (o.PoisonDur > 0) { PoisonDps = o.PoisonDps; PoisonDur = o.PoisonDur; }
        if (o.Shock > 0) Shock = o.Shock;
    }

    // Adds what o carries on top, keeping the stronger of two of a kind: a core's status joins the item's own.
    public void MergeWith(OnHitDef o)
    {
        if (o == null) return;
        if (o.SlowDur > 0) { SlowPct = Math.Max(SlowPct, o.SlowPct); SlowDur = Math.Max(SlowDur, o.SlowDur); }
        Stun = Math.Max(Stun, o.Stun);
        if (o.BurnDur > 0) { BurnDps = Math.Max(BurnDps, o.BurnDps); BurnDur = Math.Max(BurnDur, o.BurnDur); }
        Shred = Math.Max(Shred, o.Shred);
        if (o.PoisonDur > 0) { PoisonDps = Math.Max(PoisonDps, o.PoisonDps); PoisonDur = Math.Max(PoisonDur, o.PoisonDur); }
        Shock = Math.Max(Shock, o.Shock);
    }

    public void Clear() { SlowPct = SlowDur = Stun = BurnDps = BurnDur = Shred = PoisonDps = PoisonDur = Shock = 0; }
}
