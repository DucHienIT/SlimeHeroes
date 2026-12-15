using System;

// Numbers the demo wrote inline in combat.js / game.js / bag.js, named here so they can be tuned.
[Serializable]
public class CombatTuning
{
    public float SpawnSpread;
    public float TargetMargin;
    public float RangedTargetMargin;
    public float StopJitter;
    public float SpdJitter;
    // Mouth-stoppers halt at MouthY - r x this.
    public float MouthStopRatio;
    public float Separation;
    public float ClampX;
    public float LiveMargin;
    public float AuraMinY;
    public float SkillMinY;
    public float ReviveLie;
    public float ReviveLieBoss;
    public float BossStunMul;
    public float MouthMargin;

    public float ThrowSpeed;
    public float ThrowStep;
    public float ArrowSpeed;
    public float ArrowStep;
    public float PierceSpeed;
    public float PierceLife;
    public float PierceOffscreen;
    public float FanSpread;
    public float LobSpeed;
    public float FireballSpeed;
    public float FireballStarGrow;
    public float ProjHitSlack;
    public float EnemyShotSpeed;
    public float EnemyShotSpread;
    public float EnemyShotMargin;
    public float VolleySpeed;
    public float VolleySpeedStep;
    public float VolleyStep;
    public float VolleyMargin;
    public float ZoneRadiusFireball;
    public float ZoneRadiusLob;
    // Foe body radius x this counts toward area and zone hits.
    public float AoeBodyK;
    public float ZoneBodyK;
    public float KnockMinY;

    public float PhoenixBlastDmg;
    public float PhoenixBlastReach;
    // The ad revive (RunManager.Revive) brings the Mimic back at this share of max HP.
    public float ReviveHp;
    public float SummonSpread;
    public float SummonClamp;
    public float SummonBack;
    public float CastJitter;

    public float DropJitter;
    public float CarryDropJitter;
    public float FloorMouthGap;
    public float TongueDelay;
    public float LootFlyTime;
    public float ClearDelay;
    // The last wave's ClearDelay: the win's Equipment items lie on the field this long (RunManager.DropWinGear).
    public float WinClearDelay;
    public float WaveHealFrac;
    public float ChewDelay;
    public float ChargeCapAtWaveStart;
    public float StartChargeMax;
    // Not the demo's: seconds of the walk to the next tunnel that opens every wave after the first, before its foes come.
    public float WalkTime;
    // Not the demo's: an item hit that crits deals this x its damage (x2, the GD's sheet, 2026-12-07), plus the critdmg
    // talent, the Equipment and the Brutal Crits mutation (RunManager.CritMul).
    public float CritBase;
}
