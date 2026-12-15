using System.Collections.Generic;

// The run counters as last banked into the meta save, so each bank adds only the difference.
public class StatSnapshot
{
    public int Kills;
    public int Merges;
    public int Evolves;
    public int Spits;
    public int Eaten;
    public int Bosses;
    public readonly Dictionary<string, int> Foes = new Dictionary<string, int>();

    public void Take(RunStats s)
    {
        Kills = s.Kills; Merges = s.Merges; Evolves = s.Evolves;
        Spits = s.Spits; Eaten = s.Eaten; Bosses = s.Bosses;
        Foes.Clear();
        foreach (var kv in s.Foes) Foes[kv.Key] = kv.Value;
    }
}
