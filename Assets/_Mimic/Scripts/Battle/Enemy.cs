using System;
using System.Collections.Generic;
using UnityEngine;

// One adventurer on the field (demo: the object Combat.make builds): a component on the foe prefab, next to
// the FoeView that draws it. EnemyManager pools it: Prepare before reuse. Its numbers show in the Inspector
// while a fight runs.
public class Enemy : MonoBehaviour
{
    private static int _nextUid = 1;

    [SerializeField] private FoeView _view;

    [NonSerialized] public readonly List<ItemInstance> Carry = new List<ItemInstance>(2);
    [NonSerialized] public readonly List<SkillTimer> Skills = new List<SkillTimer>(4);

    public int Uid;
    [NonSerialized] public EnemyDef Def;
    public float X;
    public float Y;
    // Lateral target it drifts toward while walking.
    public float Tx;
    public float Hp;
    public float MaxHp;
    public float Dmg;
    // Damage scale of this foe (wave, chapter, Nightmare): skill burns and volleys use it too.
    public float DmgK;
    public float Armor;
    public float Spd;
    public float StopY;
    public EnemyState State;
    public float AtkT;
    public float Flash;
    public float Lunge;
    public float WalkT;
    public bool Dead;
    public float AuraArmor;
    public float Haste;
    public float AtkMul;
    public float PhaseT;
    public bool Phased;
    public float BurrowY;
    public bool Under;
    public float ReviveT;
    public bool Revived;
    public bool Enraged;
    // Chill (the slow) and the chills in a row that freeze it (OnHitDef: Ice).
    public float SlowP;
    public float SlowT;
    public int ChillN;
    public float StunT;
    // Seconds left of a freeze (a stun from chills): drawn icy.
    public float FrozenT;
    public float BurnDps;
    public float BurnT;
    // Poison stacks, each PoisonDps a second while PoisonT runs.
    public int PoisonN;
    public float PoisonDps;
    public float PoisonT;
    // The belly items its burn and its poison are counted on (ItemInstance.Dealt; the stronger one's). Null: none.
    [System.NonSerialized] public ItemInstance BurnBy;
    [System.NonSerialized] public ItemInstance PoisonBy;
    // Takes Combat.ShockMul more from every hit while it runs.
    public float ShockT;
    public float DotAcc;
    public float DotTxt;
    // Cleared once a thief finds the belly empty: from then on it just fights.
    public bool IsThief;

    public FoeView View => _view;

    public void ClearStatus()
    {
        SlowP = SlowT = StunT = FrozenT = BurnDps = BurnT = PoisonDps = PoisonT = ShockT = 0f;
        ChillN = PoisonN = 0;
        BurnBy = PoisonBy = null;
    }
    public bool CanBeHit => !Dead && !Under && !Phased && !(ReviveT > 0);

    public void Prepare(EnemyDef def)
    {
        Uid = _nextUid++;
        Def = def;
        Carry.Clear();
        State = EnemyState.Walk;
        Dead = false;
        Flash = Lunge = WalkT = AtkT = 0f;
        AuraArmor = Haste = 0f;
        AtkMul = 1f;
        PhaseT = 0f;
        Phased = false;
        BurrowY = 0f;
        Under = false;
        ReviveT = 0f;
        Revived = false;
        Enraged = false;
        ClearStatus();
        DotAcc = DotTxt = 0f;
        IsThief = def.Thief;
    }
}
