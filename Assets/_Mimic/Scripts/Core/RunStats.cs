using System;
using System.Collections.Generic;

[Serializable]
public class RunStats
{
    public int Kills;
    public float Dmg;
    public int Taken;
    public int Spits;
    public int Merges;
    public int Evolves;
    public int Bosses;
    public int Stolen;
    public int Lost;
    public int Stunned;
    public int Eaten;
    // Kills per foe type.
    public Dictionary<string, int> Foes = new Dictionary<string, int>();
    // Foe types met this run.
    public HashSet<string> Met = new HashSet<string>();
}
