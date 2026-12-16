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
    public float WaveHealFrac;
    public float ChewDelay;
    public float ChargeCapAtWaveStart;
    public float StartChargeMax;
    // Not the demo's: seconds of the slime's way into the fight at FIGHT (its board goes, it comes down the screen, its
    // items fly out round it), then of the walk to the next tunnel that opens every wave after the first, before its foes
    // come (RunManager.DeployT, WalkT).
    public float DeployTime;
    public float WalkTime;
    // Not the demo's: an item hit that crits deals this x its damage (x2, the GD's sheet, 2026-12-07), plus the Brutal
    // Crits mutation (RunManager.CritMul).
    public float CritBase;

    // The item set of 2026-12-15 (types and their statuses, see OnHitDef and docs/Mimic/belly-and-input.md):
    // Chills in a row (each within the last one's slow) that freeze a foe, and for how long (a boss: BossStunMul of it).
    public int ChillToFreeze;
    public float FreezeTime;
    // A shocked foe takes this much more from every hit (0.25 = +25%).
    public float ShockMul;
    // Poison stacks a foe can carry.
    public int PoisonMaxStacks;
    // How far the burn of a foe that dies burning jumps to the nearest foe (0 = never).
    public float BurnSpreadR;
    // Damage an item gains for each touching item of its type (0.1 = +10% each).
    public float Resonance;
    // Seconds of burn the Lava Shell gives a melee attacker.
    public float ScorchDur;
    // How far from the slime's feet a shield burst (EvoFxDef.ShieldBurst) reaches.
    public float ShieldBurstReach;
}
