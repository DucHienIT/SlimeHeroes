using System;

// Effects an evolved item (star 4/5) gains. Zero / false = not present.
[Serializable]
public class EvoFxDef
{
    public float Lifesteal;
    public bool BiteAll;
    public int Shots;
    public int Fan;
    public float Knock;
    public OnHitDef OnHit = new OnHitDef();
    public float Execute;
    public bool PierceArmor;
    public float ZoneDps;
    public float ZoneDur;
    // 99 = every foe on the field.
    public int Jumps;
    public bool CleanseAll;
    public float Phoenix;
    public bool Ward;
    public float Reflect;
    public float ShieldCap;
    public bool Diag;
    public StatKind ExtraStat;
    public float ExtraVal;
    public float Magnet;
    public OnHitDef GrantOnHit = new OnHitDef();
    public bool GrantPierce;
    // Its hits deal this much more to a dazed or frozen foe (1 = double: Shatter).
    public float Shatter;
    // Its shield bursts when an enemy breaks it: every foe near you takes this x the shield's size (Quartz Shell).
    public float ShieldBurst;
    // Healing past your max HP becomes shield (Sun Potion).
    public bool Overheal;

    public bool HasZone => ZoneDur > 0;
    public bool Grants => GrantOnHit.Any || GrantPierce;
}
