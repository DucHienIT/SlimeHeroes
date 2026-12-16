using System;

// What the slotted runes add to a run (RuneManager.Bonus), each a share (0.05 = +5%). Taken as the run starts and kept in
// its save (RunSave.Runes), so a run continued plays with the runes it began with, whatever the Rune page did since.
[Serializable]
public class RuneBonus
{
    public float Damage;
    public float Health;
    public float CritChance;
    public float CritDamage;
    public float Haste;
    public float Armor;
    public float Coins;
    public float Xp;

    public void Add(RuneStat stat, float value)
    {
        switch (stat)
        {
            case RuneStat.Damage: Damage += value; break;
            case RuneStat.Health: Health += value; break;
            case RuneStat.CritChance: CritChance += value; break;
            case RuneStat.CritDamage: CritDamage += value; break;
            case RuneStat.Haste: Haste += value; break;
            case RuneStat.Armor: Armor += value; break;
            case RuneStat.Coins: Coins += value; break;
            case RuneStat.Xp: Xp += value; break;
        }
    }

    public float Of(RuneStat stat)
    {
        switch (stat)
        {
            case RuneStat.Damage: return Damage;
            case RuneStat.Health: return Health;
            case RuneStat.CritChance: return CritChance;
            case RuneStat.CritDamage: return CritDamage;
            case RuneStat.Haste: return Haste;
            case RuneStat.Armor: return Armor;
            case RuneStat.Coins: return Coins;
            case RuneStat.Xp: return Xp;
            default: return 0f;
        }
    }
}
