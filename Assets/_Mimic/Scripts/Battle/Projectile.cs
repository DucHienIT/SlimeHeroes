using System;
using System.Collections.Generic;
using UnityEngine;

// Anything in flight: item shots, spat items, foe arrows and bolts. A component on the shot prefab, next to
// the ShotView that draws it; BattleManager pools it (Prepare before reuse).
public class Projectile : MonoBehaviour
{
    [SerializeField] private ShotView _view;

    [NonSerialized] public readonly HashSet<Enemy> HitSet = new HashSet<Enemy>();

    public ProjKind Kind;
    public float X;
    public float Y;
    public float Tx;
    public float Ty;
    // Where a spat item set off (under the jaws): ShotView flies its curve by the share of the way it has come.
    public float StartX;
    public float StartY;
    // Homing target (null = fly to Tx/Ty).
    [NonSerialized] public Enemy Target;
    public float Spd;
    public float Dmg;
    // The foe that fired it (foe shots).
    [NonSerialized] public Enemy Src;
    // Item drawn in flight / spat.
    [NonSerialized] public ItemDef Look;
    [NonSerialized] public ItemInstance SpatItem;
    public float Spin;
    public float Splash;
    public float R;
    public HitOpts Hit;
    public bool Evo;
    public float Vx;
    public float Vy;
    public float Width;
    public float Ang;
    public float Life;
    public float Knock;
    public float ZoneDps;
    public float ZoneDur;
    public bool Done;

    public ShotView View => _view;
    public bool IsEnemyShot => Kind == ProjKind.EnemyArrow || Kind == ProjKind.EnemyBolt;

    public void Prepare(ProjKind kind)
    {
        Kind = kind;
        HitSet.Clear();
        Target = null;
        Src = null;
        Look = null;
        SpatItem = null;
        Spin = Splash = R = Vx = Vy = Width = Ang = Life = Knock = ZoneDps = ZoneDur = StartX = StartY = 0f;
        Hit = default;
        Evo = false;
        Done = false;
    }
}
