using System;

// What an active item does each time its charge fills. Type None = passive item.
[Serializable]
public class ActDef
{
    public ActType Type;
    public float Cd;
    public float Dmg;
    public float Range;
    public float Splash;
    public float R;
    public bool ArmorBreak;
    public float Width;
    public int Jumps;
    public bool Magic;
    public float Amount;
    public bool Cleanse;
    public OnHitDef OnHit = new OnHitDef();

    public bool IsActive => Type != ActType.None;
    // Deals damage (every act but heal and shield).
    public bool HitsFoes => IsActive && Type != ActType.Heal && Type != ActType.Shield;
}
