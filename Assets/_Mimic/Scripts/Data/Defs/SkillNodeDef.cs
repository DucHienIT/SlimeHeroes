using System;

// One node of the skill tree: it raises its skill by Levels for good, once paid for. The tree is one line from the bottom
// up, each node opened by the one under it (SkillTreeAsset).
[Serializable]
public class SkillNodeDef
{
    // TreeSkillDef.Id.
    public string Skill;
    public int Levels;
    public int Cost;
}
