using System;
using System.Collections.Generic;

// One number of an item typed for every star (ItemDef.PerStar).
[Serializable]
public class StarValuesDef
{
    public ItemStat Stat;
    // Index = star - 1.
    public List<float> Values = new List<float>();
}
