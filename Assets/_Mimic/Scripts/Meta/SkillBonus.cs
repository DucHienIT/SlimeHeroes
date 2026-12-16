using System;

// What the skill tree's unlocked nodes add to a run (SkillTreeManager.Bonus): shares (0.03 = +3%), Health in HP, and
// counts. Taken as the run starts and kept in its save (RunSave.Skills), as the runes are (RuneBonus).
[Serializable]
public class SkillBonus
{
    public float Damage;
    public float Haste;
    public float Defense;
    public float Coins;
    public float CritChance;
    public float CritDamage;
    public float Dodge;
    public float Lifesteal;
    public float ExtraStar;
    public float Health;
    public int BellyCells;
    public int StartItems;

    public void Add(SkillStat stat, float value)
    {
        switch (stat)
        {
            case SkillStat.Damage: Damage += value; break;
            case SkillStat.Haste: Haste += value; break;
            case SkillStat.Defense: Defense += value; break;
            case SkillStat.Coins: Coins += value; break;
            case SkillStat.CritChance: CritChance += value; break;
            case SkillStat.CritDamage: CritDamage += value; break;
            case SkillStat.Dodge: Dodge += value; break;
            case SkillStat.Lifesteal: Lifesteal += value; break;
            case SkillStat.ExtraStar: ExtraStar += value; break;
            case SkillStat.Health: Health += value; break;
            case SkillStat.BellyCells: BellyCells += (int)Math.Round(value); break;
            case SkillStat.StartItems: StartItems += (int)Math.Round(value); break;
        }
    }
}
