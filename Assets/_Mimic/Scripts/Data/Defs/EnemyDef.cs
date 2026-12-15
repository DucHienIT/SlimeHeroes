using System;
using System.Collections.Generic;

[Serializable]
public class EnemyDef
{
    public string Id;
    public string Name;
    public string Intro;
    public float Hp;
    public float Spd;
    public float Armor;
    public float R;
    // true = walks up to the mouth; false = stops at StopY.
    public bool StopAtMouth;
    public float StopY;
    public AttackDef Atk = new AttackDef();
    public float Drop;
    public List<string> Loot = new List<string>();
    public bool Boss;
    public bool Ranged;
    public bool Thief;

    // Fraction of the walk spent underground (0 = never burrows).
    public float Burrow;
    public bool Sapper;
    public float SapperBlast;
    public float SapperR;
    // On its death (after any revive), SplitN foes of SplitType spring up where it fell, spread like a summon's
    // (DamageSystem.Split; not in the demo: the Bloated Toad's 2 Froglets, 2026-12-08). 0 or no type = none.
    public string SplitType;
    public int SplitN;
    // Share of item hits it dodges (DamageSystem.Hit; not in the demo: chapter 7's elves, 2026-12-08). A blast (bomb,
    // fireball, spat item) is not dodged, nor the Mimic's own hits (burp, thorns, the phoenix blast). 0 = never.
    public float Dodge;
    // Share of the damage it deals the Mimic that it heals back (DamageSystem.HurtMimic; not in the demo: chapter 9's
    // vampires, 2026-12-10). Never over its max HP. 0 = none.
    public float Lifesteal;
    // HP fraction on the one revive (0 = no revive).
    public float Revive;
    // Visible / invisible seconds (0 = never phases).
    public float PhaseShow;
    public float PhaseHide;
    public bool Fly;
    public float AuraR;
    public float AuraArmor;
    public float AuraHaste;
    // HP fraction that triggers enrage (0 = never).
    public float EnrageAt;
    public float EnrageSpd;
    public float EnrageAtk;
    // Armor after enrage; negative = unchanged.
    public float EnrageArmor;

    public List<SkillDef> Skills = new List<SkillDef>();
}
