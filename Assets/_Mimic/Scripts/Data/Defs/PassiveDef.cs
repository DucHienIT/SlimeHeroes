using System;

// Buff a passive item gives to the ACTIVE items touching it. Val 0 = not a passive.
[Serializable]
public class PassiveDef
{
    public StatKind Stat;
    public float Val;
    public bool ToAll;
    public ItemTags ToTag;

    public bool IsPassive => Val > 0;
}
