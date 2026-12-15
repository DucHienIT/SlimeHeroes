using System;

// Talent (and Equipment) values a run plays with: taken when it starts, and the numbers taken again when a saved run
// is continued (RunManager.ResyncMeta), so the menu and the run agree.
[Serializable]
public class TalentEffects
{
    public float Hp;
    public float Dmg;
    public float Spd;
    public int Cells;
    public int Tray;
    public int Gift;
    public int Reroll;
    public float Magnet;
    public float Purse;
    // Share of every foe hit taken off (after armor).
    public float Defense;
    // Chance a foe hit misses the Mimic altogether.
    public float Dodge;
    // Chance an item hit crits, and what a crit adds on top of CombatTuning.CritBase.
    public float CritRate;
    public float CritDmg;
    // Share of item damage dealt that heals the Mimic.
    public float Lifesteal;
    // No talent of their own (the Equipment bonuses only): share added to item act ranges (bite reach, chain
    // jumps, bell reach, how far shots aim) and to item shot speeds.
    public float Range;
    public float ShotSpd;
    // Damage added to every hit of every item (Equipment's Attack), after the item's own multipliers.
    public float Atk;

    public void Set(string talentId, float value)
    {
        switch (talentId)
        {
            case "hp": Hp = value; break;
            case "dmg": Dmg = value; break;
            case "spd": Spd = value; break;
            case "cells": Cells = (int)Math.Round(value); break;
            case "tray": Tray = (int)Math.Round(value); break;
            case "gift": Gift = (int)Math.Round(value); break;
            case "reroll": Reroll = (int)Math.Round(value); break;
            case "magnet": Magnet = value; break;
            case "purse": Purse = value; break;
            case "defense": Defense = value; break;
            case "dodge": Dodge = value; break;
            case "critrate": CritRate = value; break;
            case "critdmg": CritDmg = value; break;
            case "lifesteal": Lifesteal = value; break;
        }
    }
}
