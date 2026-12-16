using System;

// What a passive item gives the ACTIVE items touching it: a buff (Stat / Val) and / or its status on their hits
// (Infuse: the cores, 2026-12-15). Neither = not a passive.
[Serializable]
public class PassiveDef
{
    public StatKind Stat;
    public float Val;
    public bool ToAll;
    public ItemTags ToTag;
    // The buff is Val for every wave cleared this run (the Golden Seed): 0 in wave 1.
    public bool PerWave;
    // The status the items it reaches leave with every hit, on top of their own.
    public OnHitDef Infuse = new OnHitDef();

    public bool IsPassive => Val > 0 || Infuse.Any;
}
