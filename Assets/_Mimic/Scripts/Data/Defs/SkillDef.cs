using System;
using System.Collections.Generic;

[Serializable]
public class SkillDef
{
    public SkillKind Kind;
    public float CdMin;
    public float CdMax;
    // First use comes after cd x First.
    public float First;
    public string Msg;

    // Cast
    public string Tele;
    public CastShape Shape;
    public int W;
    public int H;
    // 0 = Rules.Hex default.
    public float Warn;
    public float Stun;
    public float Burn;

    // Summon / Scatter / Volley count
    public int N;
    public string SummonType;

    // Party
    public List<float> At = new List<float>();
    public List<string> Types = new List<string>();

    // Volley
    public float Dmg;
}
