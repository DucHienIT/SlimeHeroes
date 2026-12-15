using System;
using System.Collections.Generic;

[Serializable]
public class StarRules
{
    public int Max;
    public int EvolveAt;
    // Indexed by star (index 0 unused).
    public List<float> Power = new List<float>();
    public List<float> Buff = new List<float>();
}
