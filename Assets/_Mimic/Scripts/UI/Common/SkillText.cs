using System;

// What a skill of the skill tree is worth on screen (SkillTreePage).
public static class SkillText
{
    // The value of `level` levels: "+4%", "+16", "+1".
    public static string Value(TreeSkillDef s, int level) => "+" + Number(s, level);

    // The skill's line for a node's levels: "Take 4% less damage", "Start with 1 extra belly cell".
    public static string Describe(TreeSkillDef s, int levels)
    {
        float v = s.Per * levels;
        return (s.Desc ?? "").Replace("{v}", Number(s, levels)).Replace("{s}", Math.Abs(v - 1f) < 0.001f ? "" : "s");
    }

    private static string Number(TreeSkillDef s, int level)
    {
        float v = s.Per * level;
        return s.Pct ? UiFormat.Num(v * 100f) + "%" : UiFormat.Num(v);
    }
}
