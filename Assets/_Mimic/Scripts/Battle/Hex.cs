using System.Collections.Generic;

// A hex warned on the belly that lands when T reaches Dur (demo: an entry of G.tele). Pooled.
public class Hex
{
    public readonly List<Cell> Cells = new List<Cell>(30);

    public TeleDef Tele;
    public int TeleIndex;
    public float T;
    public float Dur;
    public float Stun;
    public Enemy Caster;
    // A normal foe's hex breaks if the caster dies first; a boss's does not.
    public bool Breakable;
    // Damage to the Mimic per item burned (Burn hexes).
    public float Burn;
    public bool Done;
}
