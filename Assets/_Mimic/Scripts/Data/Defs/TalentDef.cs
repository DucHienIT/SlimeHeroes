using System;

[Serializable]
public class TalentDef
{
    public string Id;
    public string Name;
    // "{v}" is replaced by Per x level, "{s}" by "s" unless that value is 1 (UiFormat.Talent).
    public string Desc;
    public float Per;
    public int Max;
    public bool Pct;
    public TalentGrade Grade;
}
