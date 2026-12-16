using System;
using System.Collections.Generic;

// One kind of rune (RuneTableAsset): the stat it raises and by how much at each tier. Its glyph is UiArt's
// "rune_{Id}", its stone the tier's ("runestone_{tier}").
[Serializable]
public class RuneDef
{
    public string Id;
    public string Name;
    public RuneStat Stat;
    // What it does, one short line, "{v}" standing for the tier's value as a percent ("+{v} item damage").
    public string Effect;
    // The value at each tier, Tier 1 first: a share (0.05 = 5%), RuneTableAsset.Tiers of them.
    public List<float> Values = new List<float>();

    public float Value(int tier) => Values.Count == 0 ? 0f : Values[Math.Max(0, Math.Min(tier, Values.Count - 1))];
}
